using System.Diagnostics;
using System.Text;

namespace venkurt;

public static class OpenAsar
{
    public static FileStream FindAsarFile(string dir) {
        string[] files = { "app.asar", "_app.asar" };
        foreach (var file in files) {
            var path = Path.Combine(dir, file);
            try {
                var f = new FileStream(path, FileMode.Open);
                if (!f.CanRead) {
                    continue;
                }
                var stats = new FileInfo(path);
                if (!stats.Attributes.HasFlag(FileAttributes.Directory)) {
                    return f;
                }
                f.Close();
            } catch (IOException) {
            }
        }
        throw new FileNotFoundException($"Install at {dir} has no asar file");
    }
    
    public static bool IsOpenAsar(string appPath) {
        FileStream asarFile;
        try {
            asarFile = FindAsarFile(Path.Combine(appPath, ".."));
        } catch (FileNotFoundException e) {
            Debug.WriteLine(e.Message);
            return false;
        }

        byte[] b;
        try {
            b = new BinaryReader(asarFile).ReadBytes((int)asarFile.Length);
            asarFile.Close();
        } catch (IOException e) {
            Debug.WriteLine(e.Message);
            return false;
        }

        var searchBytes = "OpenAsar"u8.ToArray();
        var byteArrayEnumerable = new List<byte[]> { b };

        return byteArrayEnumerable.Contains(searchBytes);
    }
}