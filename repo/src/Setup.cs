using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using LibGit2Sharp;
using Serilog;

namespace venkurt;

internal static class Setup
{
    public static async Task Vencord(bool isRepair = false)
    {
        if (isRepair)
            Util.GitDelete(Constants.Directory.Main);
        
        Util.ChangeProgressText("Cloning Vencord...");
        await Runner.RunCommand("git", "clone https://github.com/Vendicated/Vencord main", Constants.Directory.Work);
        //Repository.Clone("https://github.com/Vendicated/Vencord", Constants.Directory.Main);
        Util.ChangeProgressText("Resolving packages...");
        await Runner.RunCommand("bun", "i", Constants.Directory.Main);
    }

    /// <summary>
    /// This function is for Vencord forks and plugin packs.
    /// </summary>
    /// <param name="url">Git repository URL</param>
    /// <param name="input">What to keep e.g. src/plugins/ToastNotifications</param>
    /// <param name="pluginNames">The plugins to install. This is only for when installing multiple plugins.</param>
    private static async Task SparseFork(string url, string? input, string[]? pluginNames = null)
    {
        Util.ChangeProgressText($"Cloning {url.Replace("https://", string.Empty)}");

        var dir = new Random().Next().ToString();
        var workDir = Path.Combine(Constants.Directory.Work, dir);
        var userplugs = Path.Combine(Constants.Directory.Main, "src", "userplugins");

        if (Directory.Exists(workDir))
            Util.GitDelete(workDir);

        if (input is "*")
            Repository.Clone(url, Path.Combine(Constants.Directory.Work, dir));
        else
        {
            var branch = string.Empty;
            if (input != null && input.StartsWith("TREE:"))
            {
                var actualBranch = input.Substring("TREE:".Length, input.IndexOf('|') - "TREE:".Length);
                branch = actualBranch;
                input = input.Replace($"TREE:{actualBranch}|", string.Empty);
                Log.Information(input);
            }

            var branchCloneOptions = new CloneOptions();
            if (branch != string.Empty)
                branchCloneOptions.BranchName = branch;

            Repository.Clone(url, Path.Combine(Constants.Directory.Work, dir), branchCloneOptions);

            if (pluginNames is not null)
            {
                foreach (var plugin in pluginNames)
                {
                    var pluginDir = Path.Combine(userplugs, plugin);
                    if (Directory.Exists(pluginDir))
                        Util.GitDelete(pluginDir);
                }
            }
        }

        if (pluginNames is not null)
        {
            foreach (var plugin in pluginNames)
                if (plugin.StartsWith("src/plugins/"))
                {
                    if (!Directory.Exists(Path.Combine(userplugs, plugin.Replace("src/plugins/", string.Empty))))
                    {
                        Directory.Move(Path.Combine(workDir, plugin),
                            Path.Combine(userplugs, plugin.Replace("src/plugins/", string.Empty)));   
                    }
                }
                else if (plugin.EndsWith(".ts"))
                {
                    File.Move(Path.Combine(workDir, plugin),
                        Path.Combine(Constants.Directory.Main, plugin), true);
                }
        }
        else if (input != null && input is not "*")
        {
            Log.Information(Directory.Exists(Path.Combine(Constants.Directory.Main, input)) + $" {input}");
            if (Directory.Exists(Path.Combine(Constants.Directory.Main, input)))
            {
                    Util.CopyDirectory(Path.Combine(workDir, input),
                        Path.Combine(Constants.Directory.Main, input));
            }
            else
            {
                // dirty fix for d3sox's stuff and potentially others
                var di2 = new DirectoryInfo(Path.Combine(workDir, input));
                var isPluginPack = false;

                if (!di2.EnumerateFiles().Any())
                {
                    foreach (var dii in di2.EnumerateDirectories())
                    {
                        if (!dii.EnumerateFiles().All(a => a.Name is "index.ts" or "index.tsx")) continue;
                        isPluginPack = true;
                    }
                }
                
                if (isPluginPack)
                    Util.MoveContents(di2.FullName, userplugs);
                
                if (!isPluginPack)
                    if (!Directory.Exists(Path.Combine(userplugs, input[(input.LastIndexOf('/') + 1)..])))
                        Directory.Move(Path.Combine(workDir, input),
                            Path.Combine(userplugs, input[(input.LastIndexOf('/') + 1)..]));      
            }
        }

        if (input is "*")
        {
            var pluginPackHasIndexManager = false;
            var index = Path.Combine(workDir, "index.ts");
            if (File.Exists(index))
            {
                var f = await File.ReadAllTextAsync(index);
                if (f.Contains("Set = new Proxy(Set, {"))
                    pluginPackHasIndexManager = true;
            }

            if (pluginPackHasIndexManager)
            {
                //Directory.Move(workDir, Path.Combine(userplugs, new Random().Next().ToString()));
                string[] files = ["index.ts", "README.md", ".eslintrc.json"];
                string[] dirs = [".git"];
                foreach (var file in files)
                    File.Delete(Path.Combine(workDir, file));
                foreach (var dire in dirs)
                    if (dire is ".git")
                        Util.GitDelete(Path.Combine(workDir, dire));
                    else
                        Directory.Delete(Path.Combine(workDir, dire));

                // TODO: move this over to a git patch or no? i want to keep it neutral but i cant do that without it not working...
                if (url.Contains("Kyuuhachi"))
                {
                    var expDir = Path.Combine(workDir, "experimental");
                    if (Directory.Exists(expDir))
                    {
                        Util.MoveContents(expDir, workDir);
                        Directory.Delete(expDir, true);
                    }
                }
            }
            
            Util.MoveContents(workDir, userplugs);
        }

        Util.GitDelete(workDir);
            
        foreach (var di in new DirectoryInfo(Constants.Directory.Work).EnumerateDirectories())
            if (di.Name.All(char.IsDigit))
            {
                try
                {
                    Util.GitDelete(di.FullName); //di.Delete(true);  
                }
                catch (DirectoryNotFoundException e)
                {
                }
            }
    }

    public static async Task AddDevToConstant(string username2)
    {
        var fix = username2.ReplaceLineEndings(string.Empty);
        var newConstants = new List<string>();
        var constFile = Path.Combine(Constants.Directory.Main, "src", "utils", "constants.ts");
        foreach (var line2 in await File.ReadAllLinesAsync(constFile))
        {
            if (line2.Contains("export const Devs = /* #__PURE__*/ Object.freeze({"))
            {
                if (!line2.Contains(fix))
                {
                    var modifiedLine = line2;
                    long? id = 0;
                    foreach (var knownDev in Constants.Plugins.KnownDevs.Where(knownDev => fix == knownDev.Key))
                        id = knownDev.Value;
                    modifiedLine += $"{fix}:{{name:\"{fix}\",id:{id}n}},";
                    newConstants.Add(modifiedLine);
                }
                else
                    newConstants.Add(line2);
            }
            else
                newConstants.Add(line2);
        }
        File.Delete(constFile);
        await File.WriteAllLinesAsync(constFile, newConstants);
    }

    public static async Task UserPlugins()
    {
        var userplugs = Path.Combine(Constants.Directory.Main, "src", "userplugins");
        
        if (Directory.Exists(userplugs))
            Util.GitDelete(userplugs);
        
        Directory.CreateDirectory(userplugs);
#if DEBUG
        foreach (var di in new DirectoryInfo("../../../../plugins").EnumerateDirectories()) 
            Util.CopyDirectory(di.FullName, Path.Combine(userplugs, di.Name));
#elif RELEASE
        await SparseFork(Constants.Plugins.MainRepository, "vencord-plugins");
#endif

        foreach (var plugin in Constants.Plugins.UrlCollection.Plugins)
            Repository.Clone(plugin, Path.Combine(userplugs, plugin[(plugin.LastIndexOf('/') + 1)..]
                .Replace(".git", string.Empty)));

        foreach (var plugin in Constants.Plugins.UrlCollection.PluginsSparse)
        {
            if (!plugin.Value.Contains("$PLUGIN"))
                await SparseFork(plugin.Key, plugin.Value);
            else
            {
                var noProtocol = plugin.Key[(plugin.Key.IndexOf('/') + 2)..];
                var noDomain = noProtocol[(noProtocol.IndexOf('/') + 1)..];
                var author = noDomain[..noDomain.IndexOf('/')];
                
                var type = typeof(Constants.Plugins.Names);
                var fields = type.GetFields(BindingFlags.Static | BindingFlags.Public);

                foreach (var field in fields)
                {
                    if (field.FieldType != typeof(string[])) continue;
                    if (author == field.Name)
                        await SparseFork(plugin.Key, null, (string[])field.GetValue(null)!);
                }
            }
        }
    }
}