using System.Runtime.InteropServices;

namespace venkurt;

public class Vencord
{
    // requires absolute path because nativeaot will cry
    private static readonly string VencordInstallerCli = Path.Combine(Constants.WorkingDirectory, "VencordInstallerCli.exe");
    private static readonly string CrossPlatformShit = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
        ? VencordInstallerCli
        : VencordInstallerCli.Replace(".exe", string.Empty);
    private readonly List<string> _input = Dependencies.GetCommandOutput(CrossPlatformShit, "");

    public class DiscordInstall
    {
        public string Dir;
        public bool IsPatched;
        public bool HasOpenAsar;
    }
    
    public IEnumerable<DiscordInstall> GetInstalls()
    {
        var discordInstalls = new List<DiscordInstall>(); // Create a list to store DiscordInstall objects
        
        foreach (var line in _input)
        {
            if (!line.StartsWith("Using ") &&
                !(line.StartsWith("Checking if") &&
                  line.Replace("Yes", string.Empty).Replace("No", string.Empty).EndsWith("dist exists: ")) &&
                !line.StartsWith("Is Dev ") &&
                !line.StartsWith("Fetching") &&
                !line.StartsWith("Found existing Vencord") &&
                !line.StartsWith("Existing hash is") &&
                !line.StartsWith("Vencord Installer cli"))
            {
                var discordInstall = new DiscordInstall();

                if (line.EndsWith("app.asar is directory: Yes"))
                {
                    discordInstall.IsPatched = true;
                }
                else if (line.EndsWith("app.asar is directory: No"))
                {
                    discordInstall.IsPatched = false;
                }

                if (line.StartsWith("Found Discord install at  "))
                {
                    discordInstall.Dir = line["Found Discord install at  ".Length..];
                }

                if (discordInstall.Dir is not null)
                    discordInstalls.Add(discordInstall); // Add the DiscordInstall object to the list
            }
        }

        return discordInstalls;
    }
}