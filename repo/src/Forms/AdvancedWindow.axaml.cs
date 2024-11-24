using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MsBox.Avalonia;
using MsBox.Avalonia.Dto;
using MsBox.Avalonia.Enums;
using MsBox.Avalonia.Models;
using Tomlyn.Model;
// ReSharper disable SuggestBaseTypeForParameter

// ReSharper disable UnusedParameter.Local

namespace venkurt.Forms;

public partial class AdvancedWindow : Window
{
    public AdvancedWindow()
    {
        InitializeComponent();
    }

    private void Control_OnLoaded(object? sender, RoutedEventArgs e)
    {
        foreach (var plug in Constants.Plugins.UrlCollection.Plugins)
            Plugins.Items.Add(plug);

        foreach (var kvp in Constants.Plugins.UrlCollection.PluginsSparse)
            Forks.Items.Add(kvp.Key);

        var config = new Config();
        var customPatches = (TomlTable)config.Model["custom_patches"];
        
        if ((bool)customPatches["enabled"])
            PatchesCheck.IsChecked = true;

        if (Directory.Exists((string?)customPatches["directory"]))
            PatchesDir.Text = (string?)customPatches["directory"];
    }
    
    private async void Button_OnClick(object? sender, RoutedEventArgs e)
    {
        if (UrlBox.Text is null) return;
        
        // https://stackoverflow.com/a/7581824
        var isValidUrl = Uri.TryCreate(UrlBox.Text, UriKind.Absolute, out var uriResult) &&
                         uriResult.Scheme == Uri.UriSchemeHttps;

        if (!isValidUrl)
        {
            await MessageBoxManager
                .GetMessageBoxStandard("venkurt", "Invalid URL!", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error)
                .ShowAsync();
            return;
        }

        if ((await File.ReadAllTextAsync(Constants.Config)).Contains(UrlBox.Text))
        {
            await MessageBoxManager.GetMessageBoxStandard("venkurt", $"The plugin has already been added!",
                ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error).ShowAsync();
            return;
        }

        if (!await Git.IsGitRepo(UrlBox.Text))
        {
            await MessageBoxManager.GetMessageBoxStandard("venkurt", "URL is not a Git repository!", ButtonEnum.Ok,
                MsBox.Avalonia.Enums.Icon.Error).ShowAsync();
            return;
        }
        
        var alreadyExists = false;
        foreach (var url in ((List<ListBox>)[Forks, Plugins]).SelectMany(listBox => listBox.Items))
        {
            if (url?.ToString() is null) continue;
            if (url.ToString() == UrlBox.Text)
                alreadyExists = true;
        }

        if (alreadyExists)
        {
            await MessageBoxManager.GetMessageBoxStandard("venkurt", $"{UrlBox.Text} is already listed!", ButtonEnum.Ok,
                MsBox.Avalonia.Enums.Icon.Error).ShowAsync();
            return;
        }

        var config = new Config();
        
        if (await Git.IsRepoPlugin(UrlBox.Text))
        {
            Plugins.Items.Add(UrlBox.Text);
            Constants.Plugins.UrlCollection.Plugins.Add(UrlBox.Text);
            ((TomlArray)config.Model["plugins"]).Add(UrlBox.Text);
        }
        else
        {
            // todo: test multiline stuff
            var msgbox = MessageBoxManager.GetMessageBoxCustom(new MessageBoxCustomParams
            {
                ButtonDefinitions = new List<ButtonDefinition>
                {
                    new() { Name = "Ok" }
                },
                Icon = MsBox.Avalonia.Enums.Icon.Info,
                ContentTitle = "Oops!",
                ContentMessage =
                    "It looks like you're trying to import a fork or plugin pack.\n" +
                    "That would require knowing where the path is to the plugin folder (or in another sense, what to overwrite).\n" +
                    "Please type in the path(s) to the plugin folder(s) below.\n" +
                    "If you're trying to import a plugin pack and you want everything then just type nothing but \"*\" in the text field.\n" +
                    "If the folder(s) is on another branch, use the prefix TREE: e.g. TREE:VoiceActivity_CustomVoiceChannelSection|src/plugins/userVoiceShow",
                InputParams = new InputParams
                {
                    DefaultValue = "./src/plugins/MyPlugin",
                    Multiline = true
                }
            });
            await msgbox.ShowAsync();

            var finalInput = msgbox.InputValue.Replace("\n", " ");
            
            
            Constants.Plugins.UrlCollection.PluginsSparse.Add(UrlBox.Text, finalInput);
            Forks.Items.Add(UrlBox.Text);
            ((TomlTable)config.Model["sparse"]).Add(UrlBox.Text, finalInput);
        }
        
        config.SaveToDisk();
        
        UrlBox.Text = "";
        await MessageBoxManager
            .GetMessageBoxStandard("venkurt", "Added!", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Success).ShowAsync();
    }

    private void UrlBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter)
            Button_OnClick(null, null!);
    }

    private void Plugins_OnTapped(object? sender, TappedEventArgs e) => DeletePlugin.IsVisible = true;
    private void Forks_OnTapped(object? sender, TappedEventArgs e) => DeleteFork.IsVisible = true;

    private void DeleteFork_OnClick(object? sender, RoutedEventArgs e) =>
        Delete(Forks, Constants.Plugins.UrlCollection.PluginsSparse, "sparse");

    private void DeletePlugin_OnClick(object? sender, RoutedEventArgs e) =>
        Delete(Plugins, Constants.Plugins.UrlCollection.Plugins, "plugins");

    private static void Delete(SelectingItemsControl box, List<string> pluginsList, string configPlugins)
    {
        var selectedItem = box.SelectedItem?.ToString();
        if (selectedItem == null) return;
        box.Items.Remove(selectedItem);
        pluginsList.Remove(selectedItem);
        var config = new Config();
        ((TomlArray)config.Model[configPlugins]).Remove(selectedItem);
        config.SaveToDisk();
    }
    
    private static void Delete(SelectingItemsControl box, Dictionary<string, string> pluginsList, string configPlugins)
    {
        var selectedItem = box.SelectedItem?.ToString();
        if (selectedItem == null) return;
        box.Items.Remove(selectedItem);
        pluginsList.Remove(selectedItem);
        var config = new Config();
        ((TomlTable)config.Model[configPlugins]).Remove(selectedItem);
        config.SaveToDisk();
    }

    private void PatchesCheck_OnIsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        var check = PatchesCheck.IsChecked;
        if (check is null) return;
        PatchesDir.IsVisible = (bool)check;
        BrowseBtn.IsVisible = (bool)check;
        var config = new Config();
        var customPatches = (TomlTable)config.Model["custom_patches"];
        customPatches["enabled"] = check;
        config.SaveToDisk();
    }

    private void PatchesDir_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (!Directory.Exists(PatchesDir.Text)) return;
        var config = new Config();
        var customPatches = (TomlTable)config.Model["custom_patches"];
        customPatches["directory"] = PatchesDir.Text;
        config.SaveToDisk();
    }

    private async void BrowseBtn_OnClick(object? sender, RoutedEventArgs e)
    {
        var options = new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Choose custom patches folder"
        };
        var dialog = await StorageProvider.OpenFolderPickerAsync(options);

        PatchesDir.Text = dialog[0].Path.LocalPath;
    }

    private void LogBtn_OnClick(object? sender, RoutedEventArgs e)
    {
        new Process
        {
            StartInfo = new ProcessStartInfo(Path.Combine(Constants.Directory.Work, "logs"))
            {
                UseShellExecute = true
            }
        }.Start();
    }
}