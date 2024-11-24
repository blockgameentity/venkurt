using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;
// ReSharper disable UnusedParameter.Local

namespace venkurt.Forms;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void InstallBtn_OnClick(object? sender, RoutedEventArgs e)
    {
        InstallBtn.IsEnabled = false;
        await Installer.Install(AvailableInstallations, InstallBtn);
        InstallBtn.IsEnabled = true;
    }

    private async void Control_OnLoaded(object? sender, RoutedEventArgs e)
    {
        Global.InstallButton = InstallBtn;
        Global.ProgressText = ProgressText;
        Global.MainWindow = this;
        Global.InitClient();
        
        await Task.Run(async () =>
        {
            if (!Constants.DontBuild) 
                await Deps.Find();
            await Installer.FindAvailableInstallations(AvailableInstallations, InstallBtn, BrandText, ProgressPanel);
        });
    }

    private void AdvancedItem_OnClick(object? sender, RoutedEventArgs e)
    {
        var window = new AdvancedWindow();
        window.ShowDialog(this);
    }

    private async void RepairItem_OnClick(object? sender, RoutedEventArgs e)
    {
        await Task.Run(async () =>
        {
            ToggleInstallBtn();
            await Deps.Find(true);
            ToggleInstallBtn();
            return;

            void ToggleInstallBtn() => Dispatcher.UIThread.Invoke(() =>
            {
                InstallBtn.IsVisible ^= true;
                BrandText.FontSize = InstallBtn.IsVisible ? 72 : 48;
                AvailableInstallations.IsVisible ^= true;
                ProgressPanel.IsVisible ^= true;
                //return InstallBtn.IsEnabled ^= true;
            });
        });
    }

    private void Window_OnClosing(object? sender, WindowClosingEventArgs e) => Global.Client.Dispose();

    private void ProgressBar_OnValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (ProgressText.Text == null) return;
        
        if (ProgressText.Text.Contains("downloading", StringComparison.CurrentCultureIgnoreCase))
        {
            // TODO: change the speed or size thing here
            ProgressText.Text =
                $"Downloading {ProgressText.Text.Substring(ProgressText.Text.IndexOf(' ') + 1, 
                    ProgressText.Text.LastIndexOf(' ') - (ProgressText.Text.IndexOf(' ') + 1))} (34mb/s)";
        }
    }
    private void ProgressText_OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property.Name is not "Text") return;
        if (ProgressText.Text == null) return;
        
        if (ProgressText.Text.Contains("extracting", StringComparison.CurrentCultureIgnoreCase) ||
            ProgressText.Text.Contains("looking", StringComparison.CurrentCultureIgnoreCase) ||
            ProgressText.Text.Contains("cloning", StringComparison.CurrentCultureIgnoreCase) ||
            ProgressText.Text.Contains("resolving", StringComparison.CurrentCultureIgnoreCase))
            ProgressBar.IsIndeterminate = true;
        else
            ProgressBar.IsIndeterminate = false;
        
        if (ProgressText.Text.Contains("downloading", StringComparison.CurrentCultureIgnoreCase))
        {
            ProgressBar.Maximum = Global.BroadcastedDownloadProperties.TotalBytes;
            ProgressBar.Value = Global.BroadcastedDownloadProperties.BytesTransferred;
        }
    }
}