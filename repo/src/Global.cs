using System.Net.Http;
using System.Net.Http.Handlers;
using Avalonia.Controls;
using Avalonia.Threading;

namespace venkurt;

internal static class Global
{
#pragma warning disable CA2211
    public static SplitButton? InstallButton;
    public static HttpClient Client = null!;
    public static Window? MainWindow;
    public static TextBlock? ProgressText;
#pragma warning restore CA2211
    
    /// <summary>
    /// Initializes the HttpClient.
    /// </summary>
    public static void InitClient()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true
        };
        var progressHandler = new ProgressMessageHandler(handler);
        progressHandler.HttpReceiveProgress += (_, args) => Dispatcher.UIThread.Invoke(() =>
        {
            BroadcastedDownloadProperties.BytesTransferred = args.BytesTransferred;
            BroadcastedDownloadProperties.TotalBytes = (double)args.TotalBytes!;
            BroadcastedDownloadProperties.ProgressPercentage = args.ProgressPercentage;
        });
        Client = new HttpClient(progressHandler);
    }

    public static class BroadcastedDownloadProperties
    {
        public static int ProgressPercentage;
        public static double BytesTransferred;
        public static double TotalBytes;
    }
}