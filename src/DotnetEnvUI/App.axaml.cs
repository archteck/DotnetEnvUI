using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DotnetEnvUI.Services;
using DotnetEnvUI.ViewModels;
using DotnetEnvUI.Views;

namespace DotnetEnvUI;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var viewModel = new MainWindowViewModel(new DotnetCli(), new UpdateService(), new SettingsStore(),
                RemovalPlanner.ForCurrentMachine(), FileSystemProbe.DeleteTarget);
            desktop.MainWindow = new MainWindow { DataContext = viewModel };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
