using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia.Threading;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using Newtonsoft.Json;
using Serilog;
// ReSharper disable RedundantAssignment

namespace venkurt;

public static class Runner
{
    public static async Task<List<string?>> RunCommand(string command, string args, string? workingDirectory = null)
    {
        Log.Information($"{command} {args}");

        Dictionary<string, string>? envVars = null;
        var isInstaller = command == Constants.CliInstaller.FilePath;

        if (isInstaller)
            envVars = Constants.CliInstaller.EnvVars;

        using var proc = new Process();

        var extension = "";

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            extension = ".exe";
        
        foreach (var _ in Constants.Requirements.Where(req => command == req.Key))
            proc.StartInfo.FileName = command is "git" ? Path.Combine(Constants.Directory.Vendor, "cmd", command + extension)
                : Path.Combine(Constants.Directory.Vendor, command + extension);

        if (proc.StartInfo.FileName == string.Empty)
            proc.StartInfo.FileName = command;

        proc.StartInfo.Arguments = args;
        proc.StartInfo.UseShellExecute = false;
        proc.StartInfo.RedirectStandardOutput = true;
        proc.StartInfo.RedirectStandardError = true;
        proc.StartInfo.WindowStyle = ProcessWindowStyle.Hidden;
        if (workingDirectory is not null)
            proc.StartInfo.WorkingDirectory = workingDirectory;
        if (envVars != null)
            foreach (var env in envVars)
                proc.StartInfo.EnvironmentVariables.Add(env.Key, env.Value);
        
        proc.Start();
        var list = new List<string?>();
        
        while (!proc.StandardOutput.EndOfStream)
        {
            var line = await proc.StandardOutput.ReadLineAsync();
            list.Add(line);
            if (line == null) continue;
            Log.Information(line);
            // i was considering just hooking GetProcessConsoleList() but this works fine
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) &&
                (line.Contains("Success!") || line.Contains("Failed!")))
                proc.Kill();
        }

        list.AddRange(isInstaller
            ? (await proc.StandardError.ReadToEndAsync()).Split("DEBUG ")
            : (await proc.StandardError.ReadToEndAsync()).Split("\n"));

        foreach (var line in list.OfType<string>())
        {
            if ((line.Contains("ERROR") && !line.Contains("ERROR OpenAsar")) ||
                (line.Contains("error:") && !line.Contains("error: script \"generatePluginJson\" exited with code 1")
                                         && !line.Contains("Your local changes to the following files would be overwritten by merge")))
            {
                await Dispatcher.UIThread.Invoke(async () =>
                    await MessageBoxManager
                        .GetMessageBoxStandard("venkurt", $"{command} {args}\n{line}", ButtonEnum.Ok, Icon.Error)
                        .ShowAsync());
                Environment.Exit(-1);
            }

            Log.Information(line);
        }

        return list;
    }
}