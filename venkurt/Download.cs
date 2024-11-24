using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading.Tasks;

namespace venkurt;

public class Download
{
    public static async Task Node(HttpClient client)
    {
        // possibly cross-platform or future-proof later on? idk
        await File(client, "https://nodejs.org/dist/v18.16.1/node-v18.16.1-win-x64.zip", "node.zip");
        ZipFile.ExtractToDirectory("node.zip", Directory.GetCurrentDirectory());
        System.IO.File.Delete("node.zip");
        foreach (var di in new DirectoryInfo(Directory.GetCurrentDirectory()).EnumerateDirectories())
            if (di.Name.StartsWith("node-v") && di.Name.EndsWith("-win-x64"))
                di.MoveTo("node");
    }
    
    private static async Task File(HttpClient client, string url, string outputFileName)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var fileBytes = await response.Content.ReadAsByteArrayAsync();
        await System.IO.File.WriteAllBytesAsync(outputFileName, fileBytes);
    }
}