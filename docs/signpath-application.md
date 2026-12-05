# SignPath Foundation 申请材料

## 项目信息

- **项目名称**：Starward-N
- **仓库**：https://github.com/CaiBai-Fish/Starward
- **上游项目**：https://github.com/Scighost/Starward
- **许可证**：MIT
- **项目类型**：Windows 桌面应用（WinUI 3 / .NET 11）
- **项目说明**：Starward-N 是基于 Starward 的第三方游戏启动器，集中管理米哈游、鹰角、蛮啾与 Yostar 渠道游戏的安装、启动、更新与账号记录。项目完全开源，无广告、无内购。

## 需要签名的产物

| 文件 | 说明 | 签名类型 |
| --- | --- | --- |
| `Starward-N.exe` | 主程序 | Authenticode |
| `Starward_x64.exe` | 启动器 | Authenticode |
| `Starward.Setup_x64.exe` | 更新引导程序 | Authenticode |
| `Starward_Setup_<version>_x64.exe` | 安装器 | Authenticode |
| `Starward.Package.msix` | MSIX 稀疏包 | MSIX / AppX |

## 构建方式

- 主程序与 MSIX：`dotnet run publish.cs -- compile --version <version> --arch x64`
- 引导资源：`dotnet run publish.cs -- res`
- 安装器：`dotnet run publish.cs -- pack --version <version> --arch x64`
- CI：GitHub Actions，Windows runner，构建脚本位于仓库根目录 `publish.cs` 与 `build.ps1`。

## 签名政策

- 仅签名由公开仓库 `CaiBai-Fish/Starward` 的 GitHub Actions 构建的产物。
- 不签名第三方二进制或从其他源码树构建的文件。
- 正式发布使用 release 签名策略；测试构建使用 test-signing 策略，不对外分发。

## 申请入口

https://signpath.io/open-source
