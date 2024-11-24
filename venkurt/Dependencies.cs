using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using RestSharp;

namespace venkurt;

public static partial class Dependencies
{
    /// <summary>
    /// Runs a command and returns the standard output.
    /// </summary>
    /// <param name="command"></param>
    /// <param name="args"></param>
    /// <returns>A list of the standard output</returns>
    public static List<string> GetCommandOutput(string command, string args)
    {
        var output = new List<string>();   
        var psi = new ProcessStartInfo
        {
            FileName = command,
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            WorkingDirectory = Constants.WorkingDirectory
        };
        
        var proc = Process.Start(psi);

        while (!proc!.StandardOutput.EndOfStream)
            output.Add(proc.StandardOutput.ReadLine());

        return output;
    }
    
    public static string? GetResponseString(string url)
    {
        using var client = new RestClient();
        var request = new RestRequest(url);
        var response = client.Execute<string>(request);
        if (response.IsSuccessful)
        {
            return response.Content;
        }

        throw new Exception($"Failed to get response from {url}. Error: {response.ErrorMessage}");
    }
    
    public static void DownloadFile(string url, string filePath)
    {
        using var client = new RestClient();
        var request = new RestRequest(url);
        var fileBytes = client.DownloadData(request);
        File.WriteAllBytes(filePath, fileBytes!);
    }
    
    [GeneratedRegex(@"node-v([\\d.]+)-win-x64\\.zip")]
    private static partial Regex CheckNodeVersion();
    private static async Task<string?> GetLatestVersion(Constants.Dependencies dependency)
    {
        switch (dependency)
        {
            case Constants.Dependencies.Nodejs:
                var regex = CheckNodeVersion();
                var match = regex.Match(GetResponseString(Constants.NodeCheckVersionUrl)!);
                
                if (match.Success)
                {
                    return match.ToString().Replace("node-v", string.Empty)
                        .Replace("-win-x64.zip", string.Empty);
                }
                break;
            case Constants.Dependencies.Pnpm:
                var output = GetCommandOutput("npm", "view pnpm");

                foreach (var line in output.Where(line => line.Contains("https://registry.npmjs.org/pnpm/-/pnpm-")))
                {
                    return line.Replace(".tarball: https://registry.npmjs.org/pnpm/-/", string.Empty)
                        .Replace("pnpm-", string.Empty)
                        .Replace(".tgz", string.Empty);
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(dependency), dependency, null);
        }

        return null;
    }
    
    /// <summary>
    /// Gets if the specified dependency is available on the system and has a version higher than a certain version
    /// </summary>
    private static bool GetDependencyAvailability(Constants.Dependencies dependency)
    {
        switch (dependency)
        {
            case Constants.Dependencies.Nodejs:
            {
                try
                {
                    var version = int.Parse(GetCommandOutput("node", "-v")[0].Replace("v", string.Empty)
                        .Replace(".", string.Empty));
                    if (version >= Constants.MinimumDependencyVersions[(int)Constants.Dependencies.Nodejs])
                        return true;
                }
                catch
                {
                    return false;
                }
                break;
            }
            case Constants.Dependencies.Pnpm:
            {
                try
                {
                    var version = int.Parse(GetCommandOutput("pnpm", "-v")[0].Replace(".", string.Empty));
                    if (version >= Constants.MinimumDependencyVersions[(int)Constants.Dependencies.Pnpm])
                        return true;
                }
                catch
                {
                    return false;
                }
                break;
            }
            case Constants.Dependencies.VencordInstaller:
                try
                {
                    var run = GetCommandOutput("VencordInstallerCli", "");
                    // gods of regex n substring ples spare me
                    if ((from line in run where line.StartsWith("Vencord Installer cli v") select
                            line.Substring(line.IndexOf('v') + 1, line.IndexOf('(') - line.IndexOf('v') - 1)
                                .Replace(" ", string.Empty).Replace(".", string.Empty))
                        .Any(version => int.Parse(version) >= Constants.MinimumDependencyVersions[(int)Constants.Dependencies.VencordInstaller]))
                        return true;
                }
                catch
                {
                    return false;
                }
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(dependency), dependency, null);
        }

        return false;
    }

    public static void DeleteVencord()
    {
        if (Directory.Exists(Constants.InstallationDirectory))
            Directory.Delete(Constants.InstallationDirectory, true);
    }

    public static void DownloadInstallerCli()
    {
        var filePath = Path.Combine(Constants.WorkingDirectory, "VencordInstallerCli.exe");
        if (File.Exists(filePath)) return;
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            DownloadFile(Constants.VencordInstallerUrl, filePath);
    }

    public static async Task Install()
    {
        restartInstall:
        if (GetDependencyAvailability(Constants.Dependencies.Nodejs))
        {
            if (!GetDependencyAvailability(Constants.Dependencies.Pnpm))
                GetCommandOutput("npm", "install -g pnpm");
        }
        else
        {
            var ver = await GetLatestVersion(Constants.Dependencies.Nodejs);
            
            // todo: add more platforms
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                DownloadFile($"https://nodejs.org/dist/v{ver}/node-v{ver}-win-x64.zip", Constants.WorkingDirectory);
            }
            
            foreach (var dir in new DirectoryInfo(Constants.WorkingDirectory).EnumerateDirectories())
                if (dir.Name.StartsWith("node-v"))
                    dir.MoveTo(Constants.WorkingDirectory);
            
            goto restartInstall;
        }
    }
}