using System.Reflection;
using System.Text;

namespace venkurt;

public static class Parser
{
    private static byte[] GetBytes(string resourceName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(resourceName);
        using var reader = new BinaryReader(stream!);
        return reader.ReadBytes((int)stream.Length);
    }
    public static string Extract(string resourceName) => Encoding.ASCII.GetString(GetBytes(resourceName));

    public static void WriteFileToDisk(string filePath, string resourceName) => File.WriteAllBytes(filePath, GetBytes(resourceName));

    public static string ParseHtml(string resourceName) =>
        Extract(resourceName)
            .Replace("<script type=\"module\" crossorigin src=\"/assets/index.js\"></script>",
                $"<script type=\"module\" crossorigin>{Extract("venkurt.wwwroot.assets.index.js")}</script>")
            .Replace("<link rel=\"stylesheet\" href=\"/assets/index.css\">",
                $"<style>{Extract("venkurt.wwwroot.assets.index.css")}</style>");
}