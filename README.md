English | [简体中文](./docs/README.zh-CN.md)


# Starward-N

> **Starward** comes from the slogan of Star Rail: May This Journey Lead Us **Starward**. Starward-N keeps that name and continues the journey.

Starward-N is an open-source third-party game launcher based on [Scighost/Starward](https://github.com/Scighost/Starward). It manages installation, launching, updating, and account records for games from miHoYo, Hypergryph, Manjuu, and Yostar in a single window. In addition to the launcher basics, it includes:

-  Record game time
-  Switch game accounts
-  View game screenshots
-  Save gacha records
-  Third-party game installation with resumable, pausable downloads
-  Divergent Universe and Currency Wars records for Honkai: Star Rail
-  Start with Windows, silent start, and post-launch window behavior

More features are left for you to explore...


## Install

First, your device needs to meet the following requirements:

- Windows 10 1809 (17763) and above.
- [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2) installed.
- [WebP Image Extension](https://apps.microsoft.com/detail/9pg2dk419drg) installed.
- For better experience, please enable **Transparency effects** and **Animation effects** in the system settings.

>[WebP Imaging Extension](https://apps.microsoft.com/detail/9pg2dk419drg) is typically bundled with your system. If the application isn’t displaying background images correctly, please ensure it’s installed.

Download the installer or portable package from the [download page](https://www.ax-server.top/starward-n):

- `Starward_Setup_<version>_x64.exe` — installer with automatic updates.
- `Starward_Portable_<version>_x64.7z` — extract and run, no installation required.

Both are x64 builds. After extracting the portable package, run `Starward.exe` and follow the prompts.


## Localization

In-app text continues to use the language resources maintained by the upstream Starward project. Contributions to translations can be made through the upstream [Crowdin project](https://crowdin.com/project/starward); this fork does not maintain a separate translation platform.

[Localization Guide](./docs/Localization.md)


## Development

To compile the project locally, you need:

- Visual Studio 2022 with the following workloads:
  - .NET Desktop Development
  - C++ Desktop Development
  - Universal Windows Platform Development
- .NET SDK 11 and Windows App SDK 1.8.

Common commands:

```powershell
# Build the app and launcher
pwsh -NoProfile -File .\build.ps1 -Architecture x64 -Version <version>

# Build MSIX, installer, and portable package
dotnet run publish.cs -- compile --version <version> --arch x64
dotnet run publish.cs -- pack --version <version> --arch x64
dotnet run publish.cs -- manifest --version <version> --arch x64
```


## Donation

Starward-N is a community fork. If you find Starward useful, please consider supporting the upstream author at https://donate.scighost.com.


## Thanks

Thanks to [@Scighost](https://github.com/Scighost), who created the upstream Starward project. Starward-N would not exist without his work.

Hypergryph game support also references the following community projects:

- [Hi3Helper.Plugin.Endfield](https://github.com/misaka10843/Hi3Helper.Plugin.Endfield) and [Hi3Helper.Plugin.Arknights](https://github.com/misaka10843/Hi3Helper.Plugin.Arknights): local version reading of Hypergryph games follows their AES-256-CBC `config.ini` decryption.
- [Hi3Helper.Plugin.Hypergryph](https://github.com/misaka10843/Hi3Helper.Plugin.Hypergryph): the Endfield parent-process decoy bridge is adapted from its `GameDecoyParentBridge`.
- [Xel-Launcher](https://github.com/lTinchl/Xel-Launcher) and [EndfieldNoLauncher](https://github.com/BlockyDeer/endfield-nolauncher): the Endfield launch worker follows their approach of creating the game process with `PROC_THREAD_ATTRIBUTE_PARENT_PROCESS`.

Silver Palace support also references the community project [SilverPalaceQuickLaunch](https://github.com/WGecy/SilverPalaceQuickLaunch) (MIT): the shared-memory launch ticket payload format and process launch parameters follow its reverse-engineering notes.


## Screenshot

<img width="1200" src="./docs/images/screenshot.png" />
