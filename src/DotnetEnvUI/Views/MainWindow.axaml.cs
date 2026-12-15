using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using DotnetEnvUI.Models;
using DotnetEnvUI.ViewModels;

namespace DotnetEnvUI.Views;

public partial class MainWindow : Window
{
    private bool _initialized;

    public MainWindow()
    {
        InitializeComponent();
    }

    private MainWindowViewModel? ViewModel => DataContext as MainWindowViewModel;

    protected override async void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (_initialized || ViewModel is not { } vm)
        {
            return;
        }

        _initialized = true;
        vm.ConfirmRemoval = ShowRemovalDialogAsync;
        await vm.InitializeAsync();
    }

    private Task<bool> ShowRemovalDialogAsync(RemovalPlan plan) =>
        new RemovalDialog(plan).ShowDialog<bool>(this);

    private async void BrowseFolder_OnClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm && await PickFolderAsync("Pick a project folder", vm.FolderPath) is { } path)
        {
            vm.FolderPath = path;
            await vm.CheckFolderCommand.ExecuteAsync(null);
        }
    }

    private async void BrowseRoot_OnClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm && await PickFolderAsync("Pick the folder that holds your repositories", vm.ProjectRoot) is { } path)
        {
            vm.ProjectRoot = path;
            await vm.ScanCommand.ExecuteAsync(null);
        }
    }

    private async Task<string?> PickFolderAsync(string title, string? current)
    {
        var options = new FolderPickerOpenOptions { Title = title, AllowMultiple = false };
        if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
        {
            options.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(current);
        }

        var folders = await StorageProvider.OpenFolderPickerAsync(options);
        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }

    private void Exit_OnClick(object? sender, RoutedEventArgs e) => Close();
}
