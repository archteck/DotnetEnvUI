# DotnetEnvUI

> [!IMPORTANT]
> **DotnetEnvUI is now part of [DevToolsHub](https://github.com/archteck/DevToolsHub)**, as the *.NET SDKs and runtimes* tool, and this repository is archived.
> The releases below still work, but new features and fixes only go to DevToolsHub. DevToolsHub reads your DotnetEnvUI settings the first time you open the tool.

Desktop app (Avalonia, .NET 11) to see the .NET SDKs and runtimes installed on this machine, check which SDK a folder's `global.json` picks, and clean up old versions.

![Installed SDKs and runtimes](docs/images/installed.png)

## What it does

- **Installed**: every SDK and runtime from `dotnet --list-sdks` and `dotnet --list-runtimes`, with the default SDK, the feature band of each SDK, and the folder it lives in.
- **Superseded versions**: an SDK with a newer patch in the same feature band (8.0.404 next to 8.0.412), or a runtime with a newer patch in the same channel (10.0.10 next to 10.0.16). *Select superseded* picks those, leaving out the default SDK and any SDK a scanned `global.json` resolves to.
- **Which SDK does a folder use?**: finds the `global.json` that applies (in the folder or a parent), shows what it asks for (`version`, `rollForward`, `allowPrerelease`, `paths`, `errorMessage`, `test.runner`), explains the roll-forward rule, and compares it with what `dotnet --version` answers in that folder.
- **Which SDKs do my projects need?**: scans a folder of repositories for `global.json` files (skipping `bin`, `obj`, `node_modules` and hidden folders) and shows what each resolves to, in red when no installed SDK fits.

![global.json resolution](docs/images/global-json.png)

## Removing versions

*Remove selected* first asks the system how each version was installed, then shows what will happen to it. It only offers what works on this machine:

- **Windows**: versions installed by the .NET installers are listed in *Settings > Apps*; the app finds that entry in the registry and its *Run uninstaller* button starts Microsoft's own uninstaller (which asks for admin rights). Versions that came with Visual Studio and have no entry point you to the Visual Studio Installer. No extra tools are needed.
- **Linux**: it asks `dpkg`, `rpm` or `pacman` which package owns the folder and gives the remove command for the package manager that is installed (`apt`, `dnf`, `zypper`, `pacman`, …). Folders no package owns get `sudo rm -rf`.
- **macOS**: `sudo rm -rf` on the version folder, as Microsoft documents.
- Folders your user owns and no installer claims (for example `~/.dotnet`, from `dotnet-install`) are deleted by the app, after you confirm.

The app never asks for admin rights itself. It warns before you remove every SDK, or an SDK that a scanned `global.json` uses today.

![Removal plan](docs/images/remove.png)

## Install

Download the zip for your OS from [Releases](https://github.com/archteck/DotnetEnvUI/releases), unzip and run `DotnetEnvUI`. The builds are self-contained: no .NET runtime needed to run the app itself. *Help > Check for updates* updates it in place.

## Build

```bash
git clone --recurse-submodules https://github.com/archteck/DotnetEnvUI.git
cd DotnetEnvUI
dotnet test
dotnet run --project src/DotnetEnvUI
```

The updater and GitHub release code come from [AppKit](https://github.com/archteck/AppKit), a git submodule in `external/AppKit`.

## Release

Set `<Version>` in `src/DotnetEnvUI/DotnetEnvUI.csproj`, then push a `v*` tag (e.g. `v1.0.0`). The release workflow builds Windows, Linux and macOS zips and publishes them, even if one OS fails.

## License

MIT, see [LICENSE](LICENSE).
