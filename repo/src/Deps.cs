using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using LibGit2Sharp;
using LibGit2Sharp.Handlers;
using Serilog;
using Index = LibGit2Sharp.Index;

namespace venkurt;

internal static class Deps
{
    /// <summary>
    /// Downloads a dependency using Scoop.
    /// </summary>
    /// <param name="client"></param>
    /// <param name="jsonUrl">URL to Scoop's raw JSON content</param>
    /// <param name="filePath"></param>
    /// <param name="req"></param>
    private static async Task DownloadDep(this HttpClient client, string jsonUrl, string filePath, string req)
    {
        var node = (await client.GetAsync(jsonUrl)).Content;
        var json = JsonNode.Parse(await node.ReadAsStringAsync());
        const string extension = ".zip";
        var url = json?["architecture"]?["64bit"]?["url"];
        var downloadLink = url is JsonArray ? url[0]?.ToString() : url?.ToString();

        if (downloadLink is null)
            throw new InvalidOperationException("downloadLink is null");
        
        await Task.Run(() =>
        {
            Thread.Sleep(300);
            // TODO: show speed e.g. (34 mb/s) or size? (0 b out of 194 mb)
            Util.ChangeProgressText($"Downloading {downloadLink[(downloadLink.LastIndexOf('/')+1)..]} ");
        });
        await Util.DownloadFile(downloadLink, filePath + extension);
        
        /*await Dispatcher.UIThread.Invoke(async () =>
                await Dialogs.ShowDownloadDialog());

        while (Global.BroadcastedDownloadProperties.ProgressPercentage < 100)
        {
            Thread.Sleep(100);
            if (Global.BroadcastedDownloadProperties.ProgressPercentage is 100)
                break;
        }*/
        
        Util.ChangeProgressText($"Extracting {downloadLink[(downloadLink.LastIndexOf('/')+1)..]} ");
        ZipFile.ExtractToDirectory(filePath + extension, Constants.Directory.Vendor);
        
        File.Delete(filePath + extension);
        
        // folder structure
        foreach (var requirement in Constants.Requirements
                     .Where(requirement => requirement.Key == req))
            MoveFiles((requirement.Value is "zip name" ? downloadLink?[(downloadLink.LastIndexOf('/')+1)..]
                    .Replace(".zip", string.Empty) : requirement.Value) ?? throw new InvalidOperationException());
        return;

        void MoveFiles(string path)
        {
            foreach (var fi in new DirectoryInfo(Path.Combine(Constants.Directory.Vendor, path))
                         .EnumerateFiles())
                if (!File.Exists(Path.Combine(Constants.Directory.Vendor, fi.Name)))
                    fi.MoveTo(Path.Combine(Constants.Directory.Vendor, fi.Name));
        }
    }
    
    /// <summary>
    /// Checks if dependencies are installed, and if they aren't it will download them.
    /// </summary>
    /// <param name="isRepair">Delete the entire Vencord folder</param>
    public static async Task Find(bool isRepair = false)
    {
        if (isRepair)
            Directory.Delete(Constants.Directory.Vendor, true);

        var extension = "";
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            extension = ".exe";

        foreach (var req in Constants.Requirements.Where(req =>
                     !File.Exists(Path.Combine(Constants.Directory.Vendor, req.Key + extension))))
        {
            if (!File.Exists(Path.Combine(Constants.Directory.Vendor, "cmd", req.Key + extension)))
            {
                Log.Error($"{req.Key} is missing! Attempting download...");
                
                switch (req.Key)
                {
                    case "git":
                        await Global.Client.DownloadDep(Bucket($"min{req.Key}"), Constants.Directory.Vendor, req.Key);
                        break;
                    case "bun":
                        await Global.Client.DownloadDep(Bucket(req.Key), Constants.Directory.Vendor, req.Key);
                        break;
                }   
            }
        }
        
        if (!File.Exists(Linuxify(Constants.CliInstaller.FilePath)))
            await Util.DownloadFile(Linuxify(Constants.CliInstaller.Url), Linuxify(Constants.CliInstaller.FilePath));

        /*
                    case Win32Exception:
                        if (linux == 0)
                        {
                            var msgbox = await MessageBoxManager.GetMessageBoxStandard("venkurt", "nodejs, npm and git are required," +
                                " please accept the password prompt after pressing \"OK\" to begin package installation.", ButtonEnum.YesNo).ShowAsync();
                            if (msgbox == ButtonResult.Yes)
                                agreed = true;
                        }
                        linux++;

                        if (agreed)
                        {
                            // todo: work more on this, currently this id_like system doesn't work but should in theory
                            // if i fix the substring shit. also test on arch
                            var releaseSpecs = await Runner.RunCommand("cat", "/etc/os-release");
                            const string key = "ID_LIKE=";
                            string? value = null;
                            foreach (var str in releaseSpecs.Where(str => str != null && str.StartsWith(key)))
                                if (str != null)
                                    value = value.Substring(value.Length - key.Length);

                            switch (value)
                            {
                                case "debian":
                                    await Runner.RunCommand("sudo", "apt install nodejs pnpm git");
                                    break;
                            }
                        }

                        break;
                    default:
                        Log.Error(e.ToString());
                        break;
                }
            }*/
        
        await FirstSetup(isRepair);

        return;

        string Linuxify(string input)
        {
            return RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ?
                input.Remove(input.Length - 4).Insert(input.Length - 4, "-linux") : input;
        }

        string Bucket(string name) =>
            "https://raw.githubusercontent.com/ScoopInstaller/Main/master/bucket/" + name + ".json";
    }

    /// <summary>
    /// This sets everything up. It downloads Vencord, sets up the userplugins and patches it all.
    /// </summary>
    /// <param name="isRepair">If this is true, it will delete the Vencord folder regardless of installation or not.</param>
    private static async Task FirstSetup(bool isRepair = false)
    {
        if (isRepair)
            await Setup.Vencord(isRepair);
        else if (File.Exists(Path.Combine(Constants.Directory.Main, "package.json")))
        {
            /*var list = await Runner.RunCommand("git", "pull", Constants.Directory.Main);
            
            // currently no good way of handling this but yeah...
            if (list.Contains("Updating") &&
                list.Contains("error: Your local changes") &&
                list.Contains("src/utils/constants.ts"))
                await Setup.Vencord(true);*/
            Log.Information("Pulling updates...");
            using var repo = new Repository(Constants.Directory.Main);
            /*var checkOpt = new CheckoutOptions
            {
                CheckoutNotifyFlags = CheckoutNotifyFlags.Conflict
            };
            checkOpt.OnCheckoutNotify += OnCheckoutNotify;
            Commands.Fetch(repo, "origin", ["refs/heads/main"], new FetchOptions(), "");
            Commands.Checkout(repo, repo.Branches["main"], checkOpt);*/
            // TODO: test this out and make sure it works
            try
            {
                var mr = Commands.Pull(repo,
                    new Signature("venkurt", "nomailsorrrybutwhatever@isthisevena.domain", DateTimeOffset.Now),
                    new PullOptions());
                if (mr.Status == MergeStatus.Conflicts)
                {
                    Log.Debug(mr.Commit.Message);
                    foreach (var thing in mr.Commit.Tree)
                    {
                        Log.Debug(thing.Path);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Debug(e.Message);
                foreach (var dat in e.Data)
                {
                    Log.Debug(dat.ToString() ?? string.Empty);
                }
                Log.Debug(e.Source ?? string.Empty);
                Log.Debug(e.HelpLink ?? string.Empty);
            }
        }
        else
            await Setup.Vencord();
        
        Util.ChangeProgressText("Cloning plugins and patches...");
#if RELEASE
        Repository.Clone("https://github.com/blockgameentity/venkurt.git", Path.Combine(Constants.Directory.Work, "tmp"));
#endif
        
        await Setup.UserPlugins();
        await Patcher.PatchPlugins();
        foreach (var knownDev in Constants.Plugins.KnownDevs)
            await Setup.AddDevToConstant(knownDev.Key);

        Util.ChangeProgressText("Looking for unknown authors...");
        var msg = await Runner.RunCommand("bun", "generatePluginJson", Constants.Directory.Main);

        const string findLine = "couldn't look up author ";
        foreach (var line in msg.OfType<string>().Where(line => line.Contains("Error: Invalid plugin") && line.Contains(findLine)))
        {
            var author = line[(line.IndexOf(findLine, StringComparison.Ordinal) + findLine.Length)..];
            await Setup.AddDevToConstant(author);
        }
        
        // needs --standalone because we can't expect to have git installed
        // UPDATE: this fucks up the updater so maybe not... we need git and not libgit2sharp unless we implement libgit2 into vencord, which we can try at a later date
        await Runner.RunCommand("bun", "scripts/build/build.mjs", Constants.Directory.Main);
    }

    private static bool OnCheckoutNotify(string path, CheckoutNotifyFlags notifyflags)
    {
        Log.Information(path);
        if (path.Contains("constants.ts"))
        {
            Log.Information("Constants involved in conflict, triggering repair...");
            Setup.Vencord(true).GetAwaiter().GetResult();
        }
        else
        {
            throw new Exception($"Conflict with {path} occurred when pulling Vencord repository!");
        }

        return false;
    }
}