using LibGit2Sharp;

namespace venkurt;

public static class Setup
{
    public static void Vencord()
    {
        Repository.Clone(Constants.VencordGit, Constants.InstallationDirectory);
        Dependencies.GetCommandOutput("pnpm", "install --frozen-lockfile");
    }

    public static void PhilsPlugins()
    {
        var philDirectory = Path.Combine(Constants.InstallationDirectory, "phil");
        Repository.Clone(Constants.PhilGit, philDirectory);
        foreach (var plugin in Constants.PhilPluginNames)
        {
            Directory.Move(Path.Combine(philDirectory, "src", "plugins", plugin),
                Path.Combine(Constants.InstallationDirectory, "src", "plugins"));
        }
        Directory.Delete(philDirectory, true);
    }

    public static void Plugins()
    {
        // todo: do the thing thing also ples move to the plugins folder instead of userplugins
    }
    
    
}