using Avalonia.Controls;
using Avalonia.Interactivity;
// ReSharper disable UnusedParameter.Local

namespace venkurt.Forms;

public partial class RadioInstallButton : UserControl
{
    public RadioInstallButton() => InitializeComponent();

    private void Path_OnIsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        if (Path.IsChecked != null && Path.IsChecked.Value)
            Global.InstallButton!.Content = Status.IsVisible ? "Uninstall" : "Install";
    }
}