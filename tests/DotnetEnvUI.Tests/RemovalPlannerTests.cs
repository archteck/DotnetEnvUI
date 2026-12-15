using System.Runtime.InteropServices;
using DotnetEnvUI.Models;
using DotnetEnvUI.Services;

namespace DotnetEnvUI.Tests;

public class RemovalPlannerTests
{
    private static RemovalTarget Sdk(string version, string basePath) =>
        new(ComponentKind.Sdk, "Microsoft.NET.Sdk", DotnetVersion.Parse(version), basePath);

    private static RemovalTarget Runtime(string name, string version, string basePath) =>
        new(ComponentKind.Runtime, name, DotnetVersion.Parse(version), basePath);

    [Fact]
    public void UserOwnedFoldersAreDeletedByTheApp()
    {
        var planner = new RemovalPlanner(OSPlatform.Linux, _ => true);
        var step = planner.Plan([Sdk("10.0.100", "/home/me/.dotnet/sdk")], []).Steps.Single();
        Assert.True(step.CanDeleteDirectly);
        Assert.Null(step.Command);
    }

    [Fact]
    public void LinuxPackagesAreRemovedWithThePackageManager()
    {
        // Even when root runs the app, a package's files are left to the package manager.
        var planner = new RemovalPlanner(OSPlatform.Linux, _ => true);
        var plan = planner.Plan(
        [
            Sdk("10.0.116", "/usr/lib/dotnet/sdk"),
            Runtime("Microsoft.AspNetCore.App", "10.0.16", "/usr/lib/dotnet/shared/Microsoft.AspNetCore.App"),
        ], []);

        Assert.All(plan.Steps, s => Assert.False(s.CanDeleteDirectly));
        Assert.StartsWith("sudo apt remove dotnet-sdk-10.0", plan.Steps[0].Command, StringComparison.Ordinal);
        Assert.StartsWith("sudo apt remove aspnetcore-runtime-10.0", plan.Steps[1].Command, StringComparison.Ordinal);
    }

    [Fact]
    public void LinuxSystemFolderOutsidePackagesNeedsSudo()
    {
        var planner = new RemovalPlanner(OSPlatform.Linux, _ => false);
        var step = planner.Plan([Sdk("8.0.404", "/opt/dot net/sdk")], []).Steps.Single();
        Assert.Equal("sudo rm -rf '/opt/dot net/sdk/8.0.404'", step.Command);
    }

    [Fact]
    public void MacSystemInstallUsesSudoRm()
    {
        var planner = new RemovalPlanner(OSPlatform.OSX, _ => false);
        var step = planner.Plan([Sdk("8.0.404", "/usr/local/share/dotnet/sdk")], []).Steps.Single();
        Assert.Equal("sudo rm -rf '/usr/local/share/dotnet/sdk/8.0.404'", step.Command);
    }

    [Fact]
    public void WindowsInstallerVersionsUseTheUninstallTool()
    {
        var planner = new RemovalPlanner(OSPlatform.Windows, _ => true);
        var plan = planner.Plan(
        [
            Sdk("8.0.404", @"C:\Program Files\dotnet\sdk"),
            Runtime("Microsoft.NETCore.App", "8.0.11", @"C:\Program Files\dotnet\shared\Microsoft.NETCore.App"),
            Runtime("Microsoft.WindowsDesktop.App", "8.0.11", @"C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App"),
        ], []);

        Assert.All(plan.Steps, s => Assert.False(s.CanDeleteDirectly));
        Assert.Equal("dotnet-core-uninstall remove --sdk 8.0.404", plan.Steps[0].Command);
        Assert.Equal("dotnet-core-uninstall remove --runtime 8.0.11", plan.Steps[1].Command);
        Assert.Null(plan.Steps[2].Command);
        Assert.Contains("Installed apps", plan.Steps[2].Note, StringComparison.Ordinal);
    }

    [Fact]
    public void WarnsWhenRemovingEverySdkOrOneInUse()
    {
        var planner = new RemovalPlanner(OSPlatform.Linux, _ => true);
        var installed = new[] { new InstalledSdk(DotnetVersion.Parse("10.0.100"), "/home/me/.dotnet/sdk") };
        var usage = new Dictionary<DotnetVersion, IReadOnlyList<string>>
        {
            [DotnetVersion.Parse("10.0.100")] = ["/src/app/global.json"],
        };

        var plan = planner.Plan([Sdk("10.0.100", "/home/me/.dotnet/sdk")], installed, usage);

        Assert.Equal(2, plan.Warnings.Count);
        Assert.Contains(plan.Warnings, w => w.Contains("every installed SDK", StringComparison.Ordinal));
        Assert.Contains(plan.Warnings, w => w.Contains("/src/app/global.json", StringComparison.Ordinal));
    }

    [Fact]
    public void ManualScriptListsEachCommandOnce()
    {
        var planner = new RemovalPlanner(OSPlatform.Linux, _ => false);
        var plan = planner.Plan(
        [
            Runtime("Microsoft.NETCore.App", "8.0.10", "/usr/lib/dotnet/shared/Microsoft.NETCore.App"),
            Runtime("Microsoft.NETCore.App", "8.0.11", "/usr/lib/dotnet/shared/Microsoft.NETCore.App"),
        ], []);

        Assert.Single(plan.ManualScript.Split(Environment.NewLine));
    }
}
