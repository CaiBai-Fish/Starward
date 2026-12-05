# 上游分支用途说明

本文记录 `Scighost/Starward`（上游）远端分支的职责、数据流，以及本仓库（`CaiBai-Fish/Starward`，Starward-N）对分支的复用情况。内容以 2026-12-05 的远端状态为准。

## 1. 远端关系

| 远端 | 仓库 | 说明 |
|---|---|---|
| `origin` | `Scighost/Starward` | 上游，实际开发与发布仓库，`origin/HEAD → origin/main` |
| `fork` | `CaiBai-Fish/Starward` | 本仓库（Starward-N），保留上游历史并附加自有发布链路 |

上游当前仅存在三个分支：

| 分支 | 类型 | 用途 |
|---|---|---|
| `main` | 主开发分支 | 代码开发与发版的汇总点 |
| `release-metadata` | 孤儿分支 | 更新检查所用的发布元数据 |
| `l10n/main` | 翻译同步分支 | Crowdin 译文的中转站 |

## 2. `main`

- 所有功能开发经 `dev/<feature>` 分支提交 PR，以 **squash** 方式合入；仓库历史中不存在 merge commit，提交标题保留 PR 编号，例如 `hide quick clear image ... (#1945)`。
- `dev/*` 为开发分支命名约定，`build.yml` 对 `main` 与 `dev/*` 触发 Debug/Release × x64/arm64 构建；合并后分支即删除，因此远端通常不存在存活的 `dev/*`。
- 发版通过 **打 tag** 触发 `publish_preview*.yml`：构建 x64/arm64 × setup/portable 四个包，上传阿里云 OSS，并创建草稿 prerelease。
- 当前最新版本为 `0.19.3`。

## 3. `release-metadata`

独立历史的**孤儿分支**，与 `main` 没有共同祖先，仅存放数据与上传脚本，不包含源码：

```
.github/workflows/upload.yml   push 到本分支时同步 OSS
release/latest                 正式通道元数据
release/latest-preview         预览通道元数据
```

### 3.1 元数据内容

两个 JSON 结构一致，字段包括：

- `version`：最新版本号；
- `releases`：`x64-setup`、`x64-portable`、`arm64-setup`、`arm64-portable` 四套，各含 `package_url`、`package_size`、`package_hash`（SHA-256）、`manifest_url`；
- `setup`：安装引导程序 `Starward.Setup.exe` 的地址、大小与哈希；
- `diffs`：相对若干旧版本（0.19.2、0.19.1、0.19.0、0.18.2 等）的增量包大小与清单地址。

### 3.2 数据流

```mermaid
flowchart LR
    A[push tag] --> B[publish_preview_3.yml]
    B --> C[构建四包并上传 OSS]
    B --> D[生成 release_info 产物]
    D --> E[提交到 update-release-metadata]
    E --> F[PR 到 release-metadata]
    F -->|合并| G[push 触发 upload.yml]
    G --> H[OSS starward-static/release/latest-preview]
    I["workflow_dispatch: Convert Preview to Stable"] --> J[cp latest-preview latest]
    J --> K[OSS starward-static/release/latest]
```

- 发布工作流将 `release_info_<版本>` 写入 `release/latest-preview`，通过 `peter-evans/create-pull-request` 提出分支为 `update-release-metadata` 的 PR；
- PR 合并后触发分支内的 `upload.yml`，以 `ossutil cp` 同步至 `oss://starward-static/`，缓存策略为 `public, s-maxage=86400`；
- `convert_preview_to_stable.yml` 为手动触发，执行 `cp -f release/latest-preview release/latest`，即预览转正式；
- 历史上每轮稳定版均呈现 `update release metadata 0.19.x` 紧跟 `convert preview to stable` 的提交对。

### 3.3 消费方

`src/Starward.Setup.Core/ReleaseClient.cs` 依据是否预览，分别请求 `/release/latest` 与 `/release/latest-preview`。该分支不得作为开发基线。

## 4. `l10n/main`

- 由 Crowdin 集成维护，提交信息为平台默认格式：`New translations lang.resx (Japanese)`、`Update source file Lang.resx`。
- 变更仅涉及 `.resx` 文件：`Lang.resx`、各语言 `Lang.*.resx` 与 `CoreLang.zh-CN.resx`，不修改代码。
- 流程见 `docs/Localization.md`：Crowdin 上的修改约一小时内同步至 `l10n/main`，并自动创建 `New Crowdin updates` PR；合入 `main` 后表现为同名 squash 提交（如 `f4f938d9 New Crowdin updates (#1933)`）。
- 当前状态：最近同步于 2026-12-04；与 `main` 分叉为 38 条未合入、`main` 侧 8 条未包含，基线停在 `0.18.2`，因此缺少后续直接合入 `main` 的 `id-ID` 语言包等改动。
- 文档中「同步会触发自动构建」的描述已过时：现行 `build.yml` 仅对 `main` 与 `dev/*` 触发。

## 5. `dev/*`

- 功能开发分支的命名约定，例如 `dev/gs`。
- 由 `build.yml` 与 PR 事件触发构建，合并入 `main` 后删除。
- 上游当前无存活的 `dev/*` 分支。

## 6. 上游已废弃、fork 残留的分支

以下分支在上游已删除，fork 中也已清理，均不属于现行方案（保留记录仅作历史说明）：

| 分支 | 内容 | 原用途 |
|---|---|---|
| `metadata` | `v1/zzz/ZZZGachaInfo.nap_*.json`（18 个文件）、`upload_metadata.yml`、`publish_stable.yml` | 早期静态资源分支。`0.15.9` 的抽卡图鉴从 `starward.scighost.com/metadata/v1/zzz/...` 拉取；push 后同步至 `oss://starward-static/metadata/`；`publish_stable.yml` 将 `dev/release_preview_*.json` 覆盖为 stable，属更早的分文件元数据方案 |
| `static` | `release/history/release_info_*.json`、`upload_static.yml` | 分版本元数据清单（0.15.9–0.18.2 过渡期），后被单 JSON 的 `release-metadata` 取代 |
| `large-resource` | 静态资源（`assets 0.6.5`） | 资源分支 |
| `archive/release/0.13.6` | 旧版本归档 | 版本归档 |
| `dev/gs` | 开发分支 | 已合并 |
| `l10n/main`（fork） | 译文快照 | 停在 `0.18.2`（2026-08-30），已过期 |

`metadata` 分支的旧 OSS 路径目前仍可访问（HTTP 200），但不再更新；现行代码已改用 `https://starward-static.scighost.com/game-assets/zzz/gacha/...`。

## 7. Starward-N 的分支复用

Starward-N 重写了更新检查的元数据来源，将 `update-release-metadata` 作为常驻元数据分支，并单独使用 `changelog` 分支维护更新日志：

```csharp
public const string RepositoryOwner = "CaiBai-Fish";
private const string MetadataBranch = "update-release-metadata";
private const string ChangelogBranch = "changelog";
private const string MetadataRawPrefix =
    $"https://raw.githubusercontent.com/{Repository}/{MetadataBranch}/";
private static readonly string[] ChangelogUrls =
[
    $"https://raw.githubusercontent.com/{Repository}/{ChangelogBranch}/CHANGELOG.md",
    $"https://cdn.jsdelivr.net/gh/{Repository}@{ChangelogBranch}/CHANGELOG.md",
];
```

客户端读取的四类资源：

| 路径 | 用途 |
|---|---|
| `release/latest` | 正式通道元数据 |
| `release/latest-preview` | 预览通道元数据 |
| `release/version/<ver>` | 指定版本的更新信息（安装器使用） |
| `changelog/CHANGELOG.md` | 更新日志；失败时回落到内置默认日志 |

### 7.1 当前状态

1. **元数据已指向自有版本**：`release/latest` 与 `release/latest-preview` 为 0.1.1，`releases` 包含 `x64-setup` 与 `x64-portable` 的真实下载地址、大小与 SHA-256，不再回落到上游包。
2. **发布链路已走通**：本地执行 `publish.cs compile/pack/manifest`，把 `publish/release` 上传到 `resource.ax-server.top`，再把 `release_info_<版本>.json` 写入 `update-release-metadata` 的 `release/latest`、`latest-preview` 与 `version/<版本>`；不依赖 GitHub Actions 与 OSS。
3. **`release/version/<版本>` 已提供**：安装器与指定版本更新可读取对应版本的信息。
4. **更新日志已独立**：`CHANGELOG.md` 由 `changelog` 分支维护，该分支是只含 `CHANGELOG.md` 的孤儿分支；客户端优先请求 GitHub raw，jsdelivr 作为回退。
5. **发布后核对引导程序**：上传后需确认 `pub_res/Starward.Setup_x64.exe` 的 SHA-256 与 `release_info` 的 `setup.hash` 一致，否则客户端会反复下载引导程序。

### 7.2 分支归属对照

| 分支 | 上游 | Starward-N |
|---|---|---|
| `main` | 主开发 | 基于上游，附加本地改造 |
| `release-metadata` | 元数据正式分支，写 OSS | 不读取 |
| `update-release-metadata` | 发布 PR 临时分支，合并后删除 | 常驻元数据分支 |
| `changelog` | 无 | 孤儿分支，只含 `CHANGELOG.md` |
| `metadata` | 已删除 | 不使用，可清理 |
| `static` | 已删除 | 不使用，可清理 |
| `l10n/main` | 翻译同步 | 随上游合入译文 |

## 8. 核查命令

```powershell
# 远端分支清单
git ls-remote --heads origin

# 分支最近提交
git log --oneline -8 origin/main
git log --oneline -8 origin/release-metadata
git log --oneline -8 origin/l10n/main

# 元数据分支与主干的差异（孤儿分支无 merge base）
git rev-list --left-right --count origin/main...origin/l10n/main

# 查看元数据内容
git show origin/release-metadata:release/latest
git show origin/release-metadata:release/latest-preview

# 克隆后的远端跟踪分支
git branch -r
```
