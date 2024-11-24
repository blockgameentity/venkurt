using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LibGit2Sharp;
using Serilog;

namespace venkurt;

internal static class Git
{
    public static Task<bool> IsGitRepo(string url)
    {
        var yes = false;
        var path = Path.Combine(Constants.Directory.Work, "check");
        var options = new CloneOptions
        {
            Checkout = false,
            FetchOptions =
            {
                Depth = 1
            }
        };
        Repository.Clone(url, path, options);
        if (Directory.Exists(Path.Combine(path, ".git")) && File.Exists(Path.Combine(path, ".git", "HEAD")))
            yes = true;
        
        Util.GitDelete(path);

        return Task.FromResult(yes);
    }

    private static void PluginSearch(DirectoryInfo di, ref int likelyhood)
    {
        if (File.Exists(Path.Combine(di.FullName, "package.json")))
        {
            likelyhood = -1;
            return;
        }
        
        foreach (var file in di.EnumerateFiles())
        {
            if (file.Extension is not (".ts" or ".tsx")) continue;
            var lines = File.ReadAllLines(file.FullName);
            likelyhood += lines.Count(line => line.Contains("definePlugin") && line.Contains("@utils/types"));
        }
        
        foreach (var di2 in di.EnumerateDirectories())
            PluginSearch(di2, ref likelyhood);
    }

    /// <summary>
    /// Determines if a repository is a plugin or a fork/plugin pack.
    /// </summary>
    /// <param name="url"></param>
    /// <returns>A boolean determining if the repository is a plugin (true) or a fork/plugin pack (false)</returns>
    public static async Task<bool> IsRepoPlugin(string url)
    {
        var likelyhood = 0;
        var pluginPath = Path.Combine(Constants.Directory.Work, "plugintest");
        var mainFile = Path.Combine(pluginPath, "index.tsx");

        Repository.Clone(url, pluginPath);

        if (!File.Exists(mainFile))
            mainFile = mainFile.Remove(mainFile.Length - 1, 1);
        
        if (File.Exists(mainFile))
        {
            likelyhood += 1;
            var lines = await File.ReadAllLinesAsync(mainFile);
            foreach (var line in lines)
            {
                if (line.Contains("definePluginSettings") && line.Contains("@api/Settings"))
                    likelyhood += 1;
                if (line.Contains("definePlugin") && line.Contains("@utils/types"))
                    likelyhood += 1;
            }
        }
        
        if (likelyhood is < 0 or 0)
            PluginSearch(new DirectoryInfo(pluginPath), ref likelyhood);
        
        if (likelyhood is 0)
            Log.Warning("likelyhood is still 0!");
        Log.Information($"likelyhood: {likelyhood}");
        
        Util.GitDelete(pluginPath);
        
        return likelyhood >= 2;
    }
}