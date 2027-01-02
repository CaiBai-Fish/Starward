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

## 接入注意（2027-01-02，待审核通过后执行）

- 签名对象与顺序：`compile` 生成应用目录与 `Starward.Package.msix` 后，先签名 `Starward-N.exe`、`Starward_x64.exe`、`Starward.Setup_x64.exe` 与 `Starward.Package.msix`，再执行 `pack` 与 `manifest`，保证安装包、更新清单中的哈希对应已签名产物。
- MSIX 的 Publisher 必须与签名证书 Subject 一致；签名后检查 `Get-AuthenticodeSignature` 为 `Valid`。
- 原 `.github/workflows/sign-release.yml` 在 job 级 `if` 中引用 `secrets`，GitHub Actions 校验失败导致每次 push 报错邮件，且签名发生在 `pack` 之后。后续不要在 `push` 触发的默认工作流里引用 `secrets`；仅在申请通过并配置 `SIGNPATH_*` 凭据后，以手动触发或本地签名步骤执行，且不要恢复该已移除工作流。
- 各阶段实际产物（据 `publish.cs`）：
  - `res`：`publish/pub_res/Starward.Setup_x64_{tag}.exe`（已 UPX 压缩）、`publish/pub_res/Starward_x64_{tag}.exe`；应在压缩完成后再签名。
  - `compile`：`publish/x64/Starward/app-{version}/Starward-N.exe` 与同目录 `Starward.Package.msix`（应用目录内副本，`pack` 使用它）。
  - `pack`：生成 `publish/release/package/Starward_Setup_{version}_x64.exe`（最终安装器外壳，如需 SmartScreen 信任也需签名）与 `Starward_Portable_{version}_x64.7z`（压缩包本身不签名，包内文件需在压缩前签名）。
- 推荐流程：`res` → `compile` → 对 app 目录 exe、launcher/setup bootstrap exe、MSIX 先签名并替换回原路径 → `pack` →（若安装器外壳需签名）对最终 `Starward_Setup_*_x64.exe` 再签名 → `manifest`（确保清单哈希对应最终已签名文件）。签名前后保留哈希记录并核对 `Get-AuthenticodeSignature`。
