using System.Runtime.InteropServices;
using DotnetEnvUI.Models;

namespace DotnetEnvUI.Services;

/// <summary>
/// Decides how each SDK or runtime can be removed on this OS. Folders the user owns are deleted by the app;
/// anything an installer or a package manager owns gets the command that removes it properly.
/// </summary>
public sealed class RemovalPlanner(OSPlatform os, Func<string, bool> canWrite)
{
    // Ubuntu, Fedora and other distros install their .NET packages in /usr/lib*/dotnet; Microsoft's package feed
    // uses /usr/share/dotnet.
    private static readonly string[] s_packageRoots = ["/usr/lib/dotnet/", "/usr/lib64/dotnet/", "/usr/share/dotnet/"];

    public static RemovalPlanner ForCurrentMachine() => new(CurrentOs(), FileSystemProbe.CanWriteTo);

    public RemovalPlan Plan(IEnumerable<RemovalTarget> targets, IEnumerable<InstalledSdk> installedSdks,
        IReadOnlyDictionary<DotnetVersion, IReadOnlyList<string>>? sdkUsage = null)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(installedSdks);
        var list = targets.ToList();
        var steps = list.Select(PlanOne).ToList();

        var warnings = new List<string>();
        var sdks = installedSdks.Select(s => s.Version).ToHashSet();
        var removedSdks = list.Where(t => t.Kind == ComponentKind.Sdk).Select(t => t.Version).ToHashSet();
        if (sdks.Count > 0 && sdks.All(removedSdks.Contains))
        {
            warnings.Add("This removes every installed SDK: dotnet build, run and test will stop working.");
        }

        if (sdkUsage is not null)
        {
            foreach (var version in removedSdks.Where(sdkUsage.ContainsKey).Order())
            {
                var files = sdkUsage[version];
                warnings.Add($"SDK {version} is what {files.Count} scanned global.json file(s) resolve to today, e.g. {files[0]}. " +
                             "They will roll forward to another SDK or fail.");
            }
        }

        return new RemovalPlan(steps, warnings);
    }

    private RemovalStep PlanOne(RemovalTarget target)
    {
        var dir = target.Directory;
        var packageInstall = os == OSPlatform.Linux && IsPackageInstall(dir);
        if (!packageInstall && os != OSPlatform.Windows && canWrite(target.BasePath))
        {
            return new RemovalStep(target, true, null, "Your user owns this folder: the app deletes it.");
        }

        if (os == OSPlatform.Windows)
        {
            if (canWrite(target.BasePath) && !IsUnderProgramFiles(dir))
            {
                return new RemovalStep(target, true, null,
                    "Installed in a folder you own (not by the Windows installer): the app deletes it.");
            }

            var option = WindowsUninstallOption(target);
            return option is null
                ? new RemovalStep(target, false, null,
                    "Remove it in Settings > Apps > Installed apps, where it is listed with its version.")
                : new RemovalStep(target, false, $"dotnet-core-uninstall remove {option} {target.Version}",
                    "Installed by the Windows installer: remove it in Settings > Apps > Installed apps, or with " +
                    "Microsoft's dotnet-core-uninstall tool, from an elevated terminal. Deleting the folder would " +
                    "leave a broken entry in Installed apps.");
        }

        if (packageInstall)
        {
            var package = LinuxPackageName(target);
            return package is null
                ? new RemovalStep(target, false, $"sudo rm -rf {Quote(dir)}", "Installed under the system folder: needs sudo.")
                : new RemovalStep(target, false, $"sudo apt remove {package}   # or: sudo dnf remove {package}",
                    $"Installed under a system folder, normally by the package {package} (from your distribution or " +
                    "Microsoft's feed): remove the package, not the folder. Packages keep one version per channel. " +
                    $"If you copied it there by hand instead, run: sudo rm -rf {Quote(dir)}");
        }

        var mac = os == OSPlatform.OSX;
        return new RemovalStep(target, false, $"sudo rm -rf {Quote(dir)}",
            mac
                ? "Installed for all users: deleting the folder with sudo is how Microsoft documents removal on macOS."
                : "Installed for all users: needs sudo.");
    }

    internal static bool IsPackageInstall(string dir) =>
        s_packageRoots.Any(root => dir.StartsWith(root, StringComparison.Ordinal));

    private static bool IsUnderProgramFiles(string dir) =>
        dir.Contains(@"\Program Files", StringComparison.OrdinalIgnoreCase);

    private static string? WindowsUninstallOption(RemovalTarget target) => target.Kind == ComponentKind.Sdk
        ? "--sdk"
        : target.Name switch
        {
            "Microsoft.NETCore.App" => "--runtime",
            "Microsoft.AspNetCore.App" => "--aspnet-runtime",
            _ => null,
        };

    // Names used by Ubuntu, Fedora and Microsoft's own feed: dotnet-sdk-10.0, dotnet-runtime-10.0, aspnetcore-runtime-10.0.
    internal static string? LinuxPackageName(RemovalTarget target) => target.Kind == ComponentKind.Sdk
        ? $"dotnet-sdk-{target.Version.Channel}"
        : target.Name switch
        {
            "Microsoft.NETCore.App" => $"dotnet-runtime-{target.Version.Channel}",
            "Microsoft.AspNetCore.App" => $"aspnetcore-runtime-{target.Version.Channel}",
            _ => null,
        };

    private static string Quote(string path) => "'" + path.Replace("'", "'\\''", StringComparison.Ordinal) + "'";

    private static OSPlatform CurrentOs() =>
        OperatingSystem.IsWindows() ? OSPlatform.Windows
        : OperatingSystem.IsMacOS() ? OSPlatform.OSX
        : OSPlatform.Linux;
}
