namespace venkurt;

public static class Constants
{
    public const string VencordInstallerUrl =
        "https://github.com/Vencord/Installer/releases/latest/download/VencordInstallerCli.exe";
    
    public const string VencordGit = "https://github.com/Vendicated/Vencord.git";
    public static readonly string PhilGit = VencordGit.Replace("Vendicated", "philhk");

    public const string NodeCheckVersionUrl = "https://nodejs.org/dist/latest/";

    public static readonly string InstallationDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Vencord");
    public static readonly string WorkingDirectory = Path.Combine(InstallationDirectory, "WORK");

    public static string[] OtherPlugins =
    {
        "https://codeberg.org/Lunaa/bannersEverywhere.git",
        "https://github.com/Syncxv/vc-gif-collections.git",
        "https://github.com/Syncxv/vc-message-logger-enhanced.git"
    };

    public static readonly string[] PhilPluginNames =
    {
        "betterMicrophone.desktop",
        "betterScreenshare.desktop",
        "philsPluginLibrary"
    };
    
    public enum Dependencies {
        Pnpm = 0,
        Nodejs = 1,
        VencordInstaller = 2
    }

    /// <summary>
    /// Versions are ordered by the Dependencies enum. The dots in the versions are removed.
    /// </summary>
    public static readonly int[] MinimumDependencyVersions =
    {
        871,
        18171,
        131
    };
}