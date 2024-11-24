using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using craftersmine.Asar.Net;
using Serilog;
using venkurt.Forms;

namespace venkurt;

public static class Installer
{
    /// <summary>
    /// First bool is if it is Vencord, Second bool is if it is venkurt
    /// </summary>
    /// <param name="appAsar"></param>
    /// <returns></returns>
    private static async Task<List<bool>> IsVencord(string appAsar)
    {
        var list = new List<bool>();
        if (Directory.Exists(appAsar) &&
            File.ReadLines(Path.Combine(appAsar, "index.js")).First().Contains("patcher.js"))
        {
            var index = File.ReadLines(Path.Combine(appAsar, "index.js")).First();
            list.Add(true);
            if (index.Contains(Constants.Directory.Main.Replace(@"\", @"\\")))
                list.Add(true);
            return list;
        }
        if (!File.Exists(appAsar)) return list;
        
        using var archive = new AsarArchive(appAsar);
        var unpacker = new AsarArchiveUnpacker(archive);
        var file = Path.Combine(Constants.Directory.Work, "index.js");
                                
        try
        {
            await unpacker.UnpackFileAsync("index.js", file);
            var content = await File.ReadAllTextAsync(file);
            if (!content.Contains("patcher.js"))
            {
                File.Delete(file);
                return list;
            }
            
            list.Add(true);
            
            if (content.Contains(Constants.Directory.Main.Replace(@"\", @"\\")))
            {
                list.Add(true);
                //if (list.Count is 2)
                //    list[0] = false;
            }
        }
        catch
        {
            // ignored
        }
                                
        File.Delete(file);

        return list;
    }
    
    public static async Task FindAvailableInstallations(Grid availableInstallations, SplitButton installBtn,
        TextBlock brandText, StackPanel progressPanel)
    {
        var output = await Runner.RunCommand(Constants.CliInstaller.FilePath, "-debug -version");
        var i = 0;
        var rowDef = new RowDefinitions();
        foreach (var outp in output.Where(outp => outp != null && outp.Contains("Found Discord install at")))
        {
            var line = outp?[(outp.IndexOf(':') - 1)..]?.ReplaceLineEndings(string.Empty);
            if (line != null)
            {
                    Log.Information(line);
                    if (!Path.Exists(line))
                        continue;
                    await Dispatcher.UIThread.Invoke(async Task() =>
                    {
                        var radioBtn = new RadioInstallButton();
                        if (line.EndsWith("DiscordPTB"))
                            radioBtn.BuildChannel.Text = "PTB";
                        if (line.EndsWith("DiscordCanary"))
                        {
                            radioBtn.BuildChannel.Text = "CANARY";
                            radioBtn.BuildChannelBorder.Background = Brush.Parse("#fbab24");
                        }

                        if (line.EndsWith("DiscordDevelopment"))
                        {
                            radioBtn.BuildChannel.Text = "DEVELOPMENT";
                            radioBtn.BuildChannelBorder.Background = Brush.Parse("#32373b");
                        }

                        radioBtn.Path.Content = line;
                        radioBtn.SetValue(Grid.RowProperty, i);

                        var resourcesPath = GetResourcesPath(line);
                        if (Directory.Exists(resourcesPath))
                        {
                            var appAsar = Path.Combine(resourcesPath, "app.asar");
                            var vencord = await IsVencord(appAsar);
                            Log.Information(vencord.Count.ToString());
                            switch (vencord.Count)
                            {
                                case 0:
                                    // ignored?
                                    break;
                                // todo: change color on the background for if vencord? or VC icon (with tooltip) but still PATCHED?
                                case 1:
                                    if (vencord[0])
                                    {
                                        radioBtn.PatchedText.Text = "VC";
                                        radioBtn.Status.IsVisible = true;
                                    }
                                    break;
                                case 2:
                                    if (vencord[1])
                                    {
                                        radioBtn.PatchedText.Text = "PATCHED";
                                        radioBtn.Status.IsVisible = true;
                                    }
                                    break;
                            }
                        }

                        if (i is 0)
                        {
                            radioBtn.Path.IsChecked = true;
                            if (radioBtn.Status.IsVisible)
                                installBtn.Content = "Uninstall";
                        }

                        availableInstallations.Children.Add(radioBtn);
                    });
            }

            i++;
        }

        Dispatcher.UIThread.Invoke(() =>
        {
            for (var j = 0; j < i; j++)
                rowDef.Add(new RowDefinition());
                
            availableInstallations.RowDefinitions = rowDef;

            installBtn.IsVisible = true;
            brandText.FontSize = 72;
            progressPanel.IsVisible = false;
        });
    }
    
    public static async Task Install(Grid availableInstallations, SplitButton installBtn)
    {
        foreach (var radioInstall in availableInstallations.Children
                     .Cast<RadioInstallButton>().Where(radioInstall => (bool)radioInstall.Path.IsChecked!))
            if (ReferenceEquals(installBtn.Content, "Uninstall"))
                await RunInstallTask("Install", radioInstall, installBtn);
            else
                await RunInstallTask("Uninstall", radioInstall, installBtn);
    }

    private static async Task RunInstallTask(string word, RadioInstallButton radioInstall, ContentControl installBtn)
    {
        var reverseWord = "install";
        if (word is not "Uninstall")
            reverseWord = "uninstall";
        
        await Runner.RunCommand(Constants.CliInstaller.FilePath, 
            $"-debug -{reverseWord} -location \"{radioInstall.Path.Content}\"");
        if (!IsOpenAsar(GetResourcesPath(radioInstall.Path.Content?.ToString())))
            await Runner.RunCommand(Constants.CliInstaller.FilePath, 
                $"-debug -{reverseWord}-openasar -location \"{radioInstall.Path.Content}\"");

        installBtn.Content = word;
        radioInstall.Status.IsVisible = word is "Uninstall";
    }

    private static string? GetResourcesPath(string? discordPath)
    {
        if (discordPath == null) return null;
        var versionList = (from dir in new DirectoryInfo(discordPath).EnumerateDirectories()
            where dir.Name.StartsWith("app-") select dir.Name.Replace("app-", string.Empty)).ToList();

        var latestVersion = versionList.OrderByDescending(v => new Version(v)).First();
        return Path.Combine(discordPath, $"app-{latestVersion}", "resources");
    }

    private static bool IsOpenAsar(string? resourcesPath)
    {
        if (resourcesPath == null) return false;
        var asarPath = Path.Combine(resourcesPath, "app.asar");
        if (File.Exists(asarPath) || File.Exists(asarPath.Replace("app.asar", "_app.asar")))
            return File.ReadLines(asarPath).TakeWhile(line => line.Contains("OpenAsar")).Any();

        return false;
    }
}