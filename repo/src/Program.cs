using Avalonia;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using Serilog;
using Serilog.Exceptions;
using Tomlyn.Model;
using venkurt.Forms;

namespace venkurt;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        using var mutex = new Mutex(false, $@"Global\{Constants.AppGuid}");
        if (!mutex.WaitOne(0, false)) return;

        var logs = Path.Combine(Constants.Directory.Work, "logs");
        if (!Directory.Exists(logs))
            Directory.CreateDirectory(logs);
        
        var config = new Config();

        if (config.Model["plugins"] is TomlArray plugins)
            foreach (var url in plugins)
            {
                var strUrl = url?.ToString();
                if (strUrl is null) continue;
                var plugs = Constants.Plugins.UrlCollection.Plugins;
                if (!plugs.Contains(strUrl))
                    plugs.Add(strUrl);
            }
        
        if (config.Model["sparse"] is TomlTable sparse)
            foreach (var kvp in sparse)
            {
                if (kvp.Value is not string value) return;
                var spars = Constants.Plugins.UrlCollection.PluginsSparse;
                spars.TryAdd(kvp.Key, value);
            }

        var time = DateTime.Now.ToString("s").Replace(":", "_");
        Log.Logger = new LoggerConfiguration()
            .Enrich.WithExceptionDetails()
            .WriteTo.Console()
            .WriteTo.File(Path.Combine(logs, $"{time}.log"))
            .CreateLogger();

        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    private static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}