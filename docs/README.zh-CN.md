# Starward-N

> **Starward** 出自星穹铁道开服前的宣传语———愿此行，终抵群星 (May This Journey Lead Us **Starward**)。

Starward-N 是基于 [Scighost/Starward](https://github.com/Scighost/Starward) 的开源第三方游戏启动器，集中管理米哈游、鹰角、蛮啾与 Yostar 渠道游戏的安装、启动、更新与账号记录。除了启动器的基本功能外，还包含：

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

首先，感谢 [@Scighost](https://github.com/Scighost) 以及上游 Starward 的所有贡献者和翻译者。没有他们的工作，就不会有 Starward-N。

特别感谢 [@neon-nyan](https://github.com/neon-nyan)，本项目的灵感和设计来源于他的项目 [Collapse](https://github.com/neon-nyan/Collapse)。

感谢 [Snap Hutao](https://github.com/DGP-Studio/Snap.Hutao) 的主要开发者 [@Lightczx](https://github.com/Lightczx) 对上游项目的帮助。

感谢 [CloudFlare](https://www.cloudflare.com/) 提供免费的 CDN 服务，感谢 [SignPath Foundation](https://signpath.org/) 为开源项目提供免费的代码签名。

<img alt="cloudflare" height="72px" src="https://github.com/user-attachments/assets/c1fba88e-4cd1-45df-b681-bf5634215f41" />&nbsp;&nbsp;&nbsp;&nbsp;<img alt="signpath foundation" height="72px" src="https://github.com/user-attachments/assets/052c654a-13fa-4e7a-8f1d-9f57c83f438b" />

以及本项目使用的[第三方库](./ThirdParty.md)。


## 截图

<img width="1200" src="https://github.com/user-attachments/assets/d1704d44-fadd-4672-aade-c09584b7f16c" />
