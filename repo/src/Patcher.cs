using System;
using System.IO;
using System.Threading.Tasks;
using LibGit2Sharp;
using Serilog;
using Tomlyn.Model;

namespace venkurt;

internal static class Patcher
{
    public static async Task PatchPlugins()
    {
        var patchDir = Path.Combine(Directory.GetCurrentDirectory(), "../../../../patches");
        
        var config = new Config();
        var customPatches = (TomlTable)config.Model["custom_patches"];

        if ((bool)customPatches["enabled"])
            patchDir = (string?)customPatches["directory"];
        
        Util.ChangeProgressText("Applying patches...");

        var repo = new Repository(Constants.Directory.Main);

        string currentPatchBeingApplied = null;
        try
        {
            foreach (var patch in new DirectoryInfo(patchDir)
                         .EnumerateFiles())
                if (patch.Extension is ".patch")
                {
                    currentPatchBeingApplied = patch.FullName;
                    repo.ApplyPatchFile(patch.FullName);
                }
        }
        catch (LibGit2SharpException e)
        {
            if (e.ToString().Contains("did not apply"))
            {
                var err = $"{e.Message} in patch file: {currentPatchBeingApplied}";
                Log.Error(err);
                throw new LibGit2SharpException(err);
            }
        }
    }
}