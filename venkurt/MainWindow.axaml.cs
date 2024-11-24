using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LibGit2Sharp;

namespace venkurt;

public partial class MainWindow : Window
{
    private readonly string vencordDir = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.MyDocuments), "vencord");

    public MainWindow()
    {
        InitializeComponent();

        if (Directory.Exists(vencordDir))
            InstallBtn.IsEnabled = false;
    }

    private async void Button_OnClick(object? sender, RoutedEventArgs e)
    {
        InstallBtn.IsEnabled = false;

        var client = new HttpClient();
        await Task.Run(async () =>
        {
            var proc = new ProcessStartInfo
            {
                FileName = "powershell",
                Arguments = "\"winget install --id=pnpm.pnpm -e  ; winget install --id=OpenJS.NodeJS -e\"",
                CreateNoWindow = false,
            };
            
            // task 1 (prepare/download)
            UpdateValue(25);
            await Process.Start(proc)!.WaitForExitAsync();
            Repository.Clone("https://github.com/Vendicated/Vencord.git", vencordDir);
            client.Dispose();
            proc.FileName = "pnpm";
            proc.Arguments = "i --frozen-lockfile";
            proc.WorkingDirectory = vencordDir;
            await Process.Start(proc)!.WaitForExitAsync();

            var repo = new Repository(vencordDir);

            // task 2 (apply)
            repo.ApplyPatch(ReadResource("plugins.patch"));
            repo.Dispose();
            UpdateValue(50);

            // task 3 (build)
            proc.Arguments = "build";
            await Process.Start(proc)!.WaitForExitAsync();
            UpdateValue(75);

            // task 4 (inject)
            proc.Arguments = "inject";
            Process.Start(proc);
            UpdateValue(100);
        });
    }

    private void UpdateValue(int value)
    {
        for (var i = 0; i < value; i++)
        {
            Thread.Sleep(10);
            Dispatcher.UIThread.Invoke(() => WoahProgressMen.Value += 1);
        }
    }

    // https://stackoverflow.com/a/3314213
    private static string ReadResource(string name)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourcePath = assembly.GetManifestResourceNames().Single(str => str.EndsWith(name));
        using var stream = assembly.GetManifestResourceStream(resourcePath);
        using var reader = new StreamReader(stream!);
        return reader.ReadToEnd();
    }
}