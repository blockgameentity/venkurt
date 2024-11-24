using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using Serilog;

namespace venkurt;

public static class Util
{
    // For whatever reason, C# has a move function but no copy function for directories in their huge standard library.
    // https://learn.microsoft.com/en-us/dotnet/standard/io/how-to-copy-directories
    internal static void CopyDirectory(string sourceDir, string destinationDir)
    {
        var dir = new DirectoryInfo(sourceDir);

        if (!dir.Exists)
            throw new DirectoryNotFoundException($"Source directory not found: {dir.FullName}");

        Directory.CreateDirectory(destinationDir);

        foreach (var file in dir.EnumerateFiles())
            file.CopyTo(Path.Combine(destinationDir, file.Name), true);

        foreach (var subDir in dir.EnumerateDirectories())
            CopyDirectory(subDir.FullName, Path.Combine(destinationDir, subDir.Name));
    }

    /// <summary>
    /// Used internally for the * mechanism
    /// </summary>
    // todo: blacklist .git, .md and such
    internal static void MoveContents(string sourceDir, string destDir)
    {
        if (!Directory.Exists(sourceDir))
            throw new Exception("Source directory does not exist.");

        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);

        var files = Directory.GetFiles(sourceDir);
        foreach (var file in files)
        {
            var destFile = Path.Combine(destDir, Path.GetFileName(file));
            File.Move(file, destFile, true);
        }

        var dirs = Directory.GetDirectories(sourceDir);
        foreach (var dir in dirs)
        {
            var destSubDir = Path.Combine(destDir, Path.GetFileName(dir));
            MoveContents(dir, destSubDir);
        }
    }
    
    /// <summary>
    /// This is used internally to delete directories with git repositories.
    /// </summary>
    /// <param name="dir">Directory to delete</param>
    // ReSharper disable once MemberCanBePrivate.Global
    internal static void GitDelete(string dir)
    {
        if (dir.EndsWith(".git"))
        {
            var di = new DirectoryInfo(dir);
            SetAttributesRecursively(di);
            di.Delete(true);
            return;
        }
        var gitDi = new DirectoryInfo(Path.Combine(dir, ".git"));
        if (gitDi.Exists)
            SetAttributesRecursively(gitDi);

        if (dir == Constants.Directory.Main || dir == Path.Combine(Constants.Directory.Main, "src", "userplugins"))
        {
            var di = new DirectoryInfo(Path.Combine(Constants.Directory.Main, "src", "userplugins"));
            SetAttributesRecursively(di);
        }

        var i = 0;
        
        a:
        i++;
        try
        {
            Directory.Delete(dir, true);
        }
        catch (Exception ex)
        {
            switch (ex)
            {
                case UnauthorizedAccessException when ex.Message.Contains("Access to the path"):
                {
                    Thread.Sleep(100);
                    if (i - 1 >= 5)
                        throw new Exception($"Could not access {dir}!");

                    Log.Error($"Could not access {dir}! Trying again...");
                    goto a;
                }
            }

            throw new Exception(ex.ToString());
        }
    }
    
    /// <summary>
    /// The .git directory have some files that have "odd" file attributes. I say "odd" as in C# can't understand jack shit.
    /// It will not delete any file that doesn't have normal file attributes e.g. no read only.
    /// </summary>
    /// <param name="di"></param>
    private static void SetAttributesRecursively(DirectoryInfo di)
    {
        foreach (var di2 in di.EnumerateDirectories())
            SetAttributesRecursively(di2);

        foreach (var fi in di.EnumerateFiles())
        {
            Log.Information($"Setting {fi.FullName}'s file attributes to normal");
            File.SetAttributes(fi.FullName, FileAttributes.Normal);
        }
    }
    
    /// <summary>
    /// If the file doesn't exist, it will download it from the specified URL.
    /// </summary>
    /// <param name="url">Direct URL to the file</param>
    /// <param name="filePath">The path and name of the file</param>
    internal static async Task DownloadFile(string url, string filePath)
    {
        if (!File.Exists(filePath))
        {
            await using var filestream = new FileStream(filePath, FileMode.Create);
            await using var netstream = await Global.Client.GetStreamAsync(url);
            await netstream.CopyToAsync(filestream);
        }
    }


    internal static void ChangeProgressText(string text)
    {
        Dispatcher.UIThread.Invoke(() =>
        {
            if (Global.ProgressText != null)
                Global.ProgressText.Text = text;
        });
    }
    
    // https://stackoverflow.com/a/11124118
    /// <summary>
    /// Converts bytes to a human readable file size.
    /// </summary>
    /// <param name="value">Bytes</param>
    /// <returns>A string, duh</returns>
    internal static string BytesToString(long value)
    {
        string suffix;
        double readable;
        switch (Math.Abs(value))
        {
            case >= 0x1000000000000000:
                suffix = "EiB";
                readable = value >> 50;
                break;
            case >= 0x4000000000000:
                suffix = "PiB";
                readable = value >> 40;
                break;
            case >= 0x10000000000:
                suffix = "TiB";
                readable = value >> 30;
                break;
            case >= 0x40000000:
                suffix = "GiB";
                readable = value >> 20;
                break;
            case >= 0x100000:
                suffix = "MiB";
                readable = value >> 10;
                break;
            case >= 0x400:
                suffix = "KiB";
                readable = value;
                break;
            default:
                return value.ToString("0 B");
        }

        return (readable / 1024).ToString("0.## ", CultureInfo.InvariantCulture) + suffix;
    }
}