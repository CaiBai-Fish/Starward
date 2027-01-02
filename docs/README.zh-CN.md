# Starward-N

> **Starward** 出自星穹铁道开服前的宣传语———愿此行，终抵群星 (May This Journey Lead Us **Starward**)。

Starward-N 是基于 [Scighost/Starward](https://github.com/Scighost/Starward) 的开源第三方游戏启动器，集中管理米哈游、鹰角、蛮啾、Yostar 与库洛游戏渠道游戏的安装、启动、更新与账号记录。除了启动器的基本功能外，还包含：

-  记录游戏时间
-  切换游戏账号
-  浏览游戏截图
-  保存抽卡记录
-  第三方游戏安装，支持断点续传、暂停与继续
-  崩坏：星穹铁道的差分宇宙与货币战争战绩
-  开机自启、静默启动与游戏启动后的窗口行为

更多功能留给您自行探索。


## 安装

首先，您的设备需要满足以下要求：

- Windows 10 1809 (17763) 及以上的版本
- 已安装 [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2)
- 已安装 [WebP 映像扩展](https://apps.microsoft.com/detail/9pg2dk419drg)
- 为了更好的使用体验，请在系统设置中开启**透明效果**和**动画效果**

>[WebP 映像扩展](https://apps.microsoft.com/detail/9pg2dk419drg) 一般情况下系统自带，如果程序无法正常显示背景图片请自行检查是否安装。

在[下载页](https://www.ax-server.top/starward-n)获取安装包或便携版：

- `Starward_Setup_<版本>_x64.exe`：安装包，支持自动更新。
- `Starward_Portable_<版本>_x64.7z`：便携版，解压后运行，无需安装。

以上均为 x64 构建。便携版解压后运行 `Starward.exe` 并按提示操作。


## 本地化

应用内文本继续使用上游 Starward 维护的语言资源。翻译与校对可以通过上游的 [Crowdin 项目](https://crowdin.com/project/starward)参与；本 fork 不单独维护翻译平台。

[本地化指南](./Localization.zh-CN.md)


## 开发

在本地编译应用，你需要：

- Visual Studio 2022，并选择以下负载：
  - .NET 桌面开发
  - 使用 C++ 的桌面开发
  - 通用 Windows 平台开发
- .NET SDK 11 与 Windows App SDK 1.8。

常用命令：

```powershell
# 构建主程序与启动器
pwsh -NoProfile -File .\build.ps1 -Architecture x64 -Version <版本>

# 构建 MSIX、安装器与便携包
dotnet run publish.cs -- compile --version <版本> --arch x64
dotnet run publish.cs -- pack --version <版本> --arch x64
dotnet run publish.cs -- manifest --version <版本> --arch x64
```


## 赞助

Starward-N 是基于上游的社区 fork。如果 Starward 对你有帮助，可以考虑在 https://donate.scighost.com 支持上游作者。


## 致谢

感谢 [@Scighost](https://github.com/Scighost) 创造了上游 Starward 项目。没有他的工作，就不会有 Starward-N。

鹰角游戏相关支持还参考了以下社区项目：

- [Hi3Helper.Plugin.Endfield](https://github.com/misaka10843/Hi3Helper.Plugin.Endfield) 与 [Hi3Helper.Plugin.Arknights](https://github.com/misaka10843/Hi3Helper.Plugin.Arknights)：鹰角游戏本地版本读取采用其 `config.ini` 的 AES-256-CBC 解密方案。
- [Hi3Helper.Plugin.Hypergryph](https://github.com/misaka10843/Hi3Helper.Plugin.Hypergryph)：终末地父进程伪装桥改编自其 `GameDecoyParentBridge`。
- [Xel-Launcher](https://github.com/lTinchl/Xel-Launcher) 与 [EndfieldNoLauncher](https://github.com/BlockyDeer/endfield-nolauncher)：终末地启动辅助进程参考了其使用 `PROC_THREAD_ATTRIBUTE_PARENT_PROCESS` 创建游戏进程的方式。

《白银之城》相关支持还参考了社区项目 [SilverPalaceQuickLaunch](https://github.com/WGecy/SilverPalaceQuickLaunch)（MIT）：启动时写入共享内存的 Ticket 载荷格式与进程启动参数沿用其逆向整理的结果。

终末地 DLSS 5 插件相关支持：

- [endfield-dlss5-vulkan-plugin](https://github.com/Yukikaze20170315/endfield-dlss5-vulkan-plugin)：Starward-N 为该社区 DLSS 5 Vulkan 插件提供状态检测、安装包校验、安装/更新与卸载入口；插件包通过其 GitHub Releases 分发，卸载交由包内附带的 `DLSS5-Clean-Recovery.ps1` 脚本执行。
- [ReShade](https://reshade.me)（[crosire/reshade](https://github.com/crosire/reshade)）：该 DLSS 5 Vulkan 插件依赖 ReShade 6.8.0 Addon；Starward-N 仅检测已安装版本并引导用户从官网下载安装，不内置也不静默安装 ReShade。

其他参考项目：

- [CollapseLauncher](https://github.com/CollapseLauncher/Collapse)：原神游戏设置中的 HDR 亮度与 UI 增益 gamma 校正公式参考了其 Genshin 游戏设置实现。
- 其他开源依赖库见 [docs/ThirdParty.md](./ThirdParty.md)。


## 截图

<img width="1200" src="./images/screenshot.png" />
