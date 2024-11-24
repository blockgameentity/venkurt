using System.Threading.Tasks;
using Avalonia.Threading;
using FluentAvalonia.UI.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using Serilog;

namespace venkurt;

internal static class Dialogs
{
    public static async Task ShowDownloadDialog(Task downloadFile)
    {
        var td = new TaskDialog
        {
            Title = "venkurt",
            ShowProgressBar = true,
            IconSource = new SymbolIconSource { Symbol = Symbol.Download },
            SubHeader = "Downloading",
            Content = "..."
        };
        
        td.Opened += async (s, e) =>
        {
            await Task.Run(async () => await downloadFile);
            await Task.Run(async () =>
            {
                while (Global.BroadcastedDownloadProperties.ProgressPercentage < 100)
                {
                    await Task.Delay(100);

                    Dispatcher.UIThread.Post(() => td.Content =
                        $"{Util.BytesToString((long)Global.BroadcastedDownloadProperties.BytesTransferred)} of {Util.BytesToString((long)Global.BroadcastedDownloadProperties.TotalBytes)}");

                    td.SetProgressBarState(Global.BroadcastedDownloadProperties.ProgressPercentage, TaskDialogProgressState.Normal);
                }

                Dispatcher.UIThread.Post(() => { td.Hide(TaskDialogStandardResult.OK); });
            });
        };

        td.Closing += (sender, args) =>
        {
#if RELEASE
            if (Global.BroadcastedDownloadProperties.ProgressPercentage is not 100)
                args.Cancel = true;
#endif
        };

        td.XamlRoot = Global.MainWindow;
        await td.ShowAsync();
    }
    
    public static async Task ShowRunnerDialog(string processName)
    {
        var td = new TaskDialog
        {
            Title = "venkurt",
            ShowProgressBar = true,
            IconSource = new SymbolIconSource { Symbol = Symbol.Download },
            SubHeader = $"Running {processName}",
            Content = ""
        };
        
        td.Opened += async (s, e) =>
        {
            await Task.Run(async () =>
            {
                while (Global.BroadcastedDownloadProperties.ProgressPercentage < 100)
                {
                    await Task.Delay(100);

                    Dispatcher.UIThread.Post(() => { td.Content = $"{Util.BytesToString((long)Global.BroadcastedDownloadProperties.BytesTransferred)} of {Util.BytesToString((long)Global.BroadcastedDownloadProperties.TotalBytes)}"; });

                    td.SetProgressBarState(Global.BroadcastedDownloadProperties.ProgressPercentage, TaskDialogProgressState.Normal);
                }

                Dispatcher.UIThread.Post(() => { td.Hide(TaskDialogStandardResult.OK); });
            });
        };

        td.XamlRoot = Global.MainWindow;
        await td.ShowAsync();
    }
}