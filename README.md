# 代号零 长安茶忆录 (`Number-Zero`)

> 原名《霓虹茶舍／灯火长安》。基于 **Unity 6000.5.8f1 (URP 17.5.0)** 构建的四日像素互动叙事游戏工程，包含正式场景 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`、`640×360` 整数像素 UI 全页流程（主菜单、设置、雨夜启灯开场仪式、营业前堂、场景热点排查、功夫茶四阶段注水与控温调茶、调茶手记、茶后反馈、独立后室短波示波器与红线推理板、手账、茶柜、手机街巷论坛、剧情回顾、画廊鉴赏、演职员表、全屏过场视频与结局汇总），同时发布 **Windows x64** 与 **Android ARM64** 双端安装包。

- **项目主页（GitHub Pages）**: https://xez65.github.io/Number-Zero/ （由独立 `gh-pages` 分支托管展示页与实机截图）
- **最新版本下载（`v2.1`）**: 查看 [GitHub Releases (`v2.1`)](https://github.com/xez65/Number-Zero/releases/tag/v2.1) ｜ 完整发布与验证记录见 [docs/releases/v2.1.md](docs/releases/v2.1.md)

## 玩家直接下载安装（`v2.1`）

> 大体积玩家安装包与绿色便携压缩包**仅托管在 GitHub Releases**，不进入 Git 仓库历史，保持源码仓库轻量整洁。

| 平台 | 文件名 | 说明 | SHA-256 |
| --- | --- | --- | --- |
| Windows x64 安装版 | [`NeonTeahouse-Windows-x64-v2.1-Setup.exe`](https://github.com/xez65/Number-Zero/releases/download/v2.1/NeonTeahouse-Windows-x64-v2.1-Setup.exe) | 双击安装后自动创建桌面快捷方式「代号零 长安茶忆录」、开始菜单项及卸载程序（`538,891,112` 字节） | `024b7cc52ca457bdee23a0db5c8d57293ccf5546edfb1f91071fcb13d133106d` |
| Windows x64 便携版 | [`NeonTeahouse-Windows-x64-v2.1.zip`](https://github.com/xez65/Number-Zero/releases/download/v2.1/NeonTeahouse-Windows-x64-v2.1.zip) | 解压完整压缩包后运行 `NeonTeahouse.exe`（`614,556,535` 字节，`220` 文件） | `0b60f8e7e5b12bb1669158dc0af116b5bc320785136049b4dfda9d9ee25aa78e` |
| Android ARM64 安装包 | [`NeonTeahouse-Android-arm64-v2.1.apk`](https://github.com/xez65/Number-Zero/releases/download/v2.1/NeonTeahouse-Android-arm64-v2.1.apk) | 包名 `com.neonteahouse.codenamezero`，`versionCode=5`，要求 Android 8.0+（`minSdk 26` / `targetSdk 34`），含自适应应用图标与 ARM64 `libLive2DCubismCore.so`（`506,464,463` 字节） | `eff06269f88e91514f31e3365ddb5210f0cbd318ca9e0278b16e81da11f68cac` |

### 安装提示

- **Windows 安装版**：下载 `NeonTeahouse-Windows-x64-v2.1-Setup.exe` 双击运行，勾选创建桌面快捷方式即可像常规桌面应用一样从桌面启动。
- **Android 安装包**：传输 `NeonTeahouse-Android-arm64-v2.1.apk` 至 ARM64 架构手机/平板，允许当前来源安装未知应用后即可安装到桌面主屏（横屏运行）。
- 完整校验值与构建摘要见发布附件 [`SHA256SUMS.txt`](https://github.com/xez65/Number-Zero/releases/download/v2.1/SHA256SUMS.txt)、[`build-summary-windows.json`](https://github.com/xez65/Number-Zero/releases/download/v2.1/build-summary-windows.json) 与 [`build-summary-android.json`](https://github.com/xez65/Number-Zero/releases/download/v2.1/build-summary-android.json)。

## 仓库资源分类与目录管理

仓库根目录严格保持精简（仅保留 Unity 标准工程目录、工具脚本、必要清单与分类文档）；全部文档索引见 [docs/README.md](docs/README.md)。

| 目录 / 文件 | 分类职责 | 管理约定 |
| --- | --- | --- |
| `Assets/NeonTeahouse/` | 游戏核心脚本、场景、过场、配音与 UI 素材 | 按域分放：`Runtime/`、`Editor/`、`Resources/`、`Cinematics/`、`ProductionCharacters/`、`PixelCharacters/`、`Audio/`、`Scenes/`、`Tests/`；严禁提交未引用源素材、本机插件或签名密钥 |
| `Packages/`、`ProjectSettings/` | Unity UPM 依赖与工程构建配置 | 保留可移植标准 UPM 依赖（含 `PrimeTween 1.4.0`）；`ProjectSettings.asset` 始终清空本机 Android 密钥字段 |
| `Tools/` | 叙事编译检查与发行打包脚本 | `Tools/narrative/`（叙事编译与单测）、`Tools/release/`（Inno Setup 安装脚本与图标）、`Tools/unity/`（编辑器辅助脚本） |
| `Work/` | 编辑器与测试所需的静态资源清单 | 仅保留运行时/测试引用的 2 份 JSON 清单，不存放临时导出或中间产物 |
| `docs/architecture/` | 工程架构与上下文基线 | [docs/architecture/project-context.md](docs/architecture/project-context.md) |
| `docs/releases/` | 版本发布说明与校验台账 | 按版本号独立建档（如 [docs/releases/v2.1.md](docs/releases/v2.1.md)） |
| `docs/narrative/` | 主线交互剧本与提示词资产 | 顶层保留脚本直接引用的正式源/导出稿，其余按 `scripts/`、`prompts/`、`specs/`、`archive/` 分层存放 |
| `docs/assets/` | 轻量实机预览截图 | 豁免 Git LFS，仅保留展示页使用的少量精简截图 |
| `docs/archive/` | 历史阶段编年史与评审归档 | 统一收纳早期阶段记录（`project-history-2026.md`、`reviews-2026-10/`） |
| GitHub Releases | 大体积双端成包（`.exe` / `.apk` / `.zip`） | 仅在 Release 附件分发，已在 `.gitignore` 中排除 `deliverables/` 与 `*.apk` |

## 克隆工程与在 Unity 中打开

本仓库使用 **Git LFS** 管理 `.png`、`.moc3`、`.wav`、`.mp4`、`.ogg`、`.ttf` 等二进制资源（`docs/assets/*.png` 已在 `.gitattributes` 中豁免 LFS，以便展示页直接渲染）。

```bash
git lfs install
git clone https://github.com/xez65/Number-Zero.git
cd Number-Zero
git lfs pull
```

1. 安装 **Unity 6000.5.8f1**（如需构建 Android APK，另需 Android Build Support、OpenJDK 17、SDK 34 与 NDK）。
2. 在 Unity Hub 中以工程根目录打开仓库（本地专用编辑器插件 `unity-mcp` / `locus`、未引用旧角色源素材与本机签名密钥均已剥离，不入库）。
3. 正式构建入口场景为 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`。

## v2.1 主要更新（对比 v2.0）

- **16-bit 像素循环动效覆盖全部互动工坊**：前堂热点、功夫茶台、后室短波示波器与红线推理板接入 60fps 像素循环动画（摇摆像素贝塞尔红/金推理线、脉冲珠、黄铜图钉微光，完整支持「减少画面动效」）。
- **短波示波器实时波形对齐**：「长安暗频 · 短波示波器」双通道波形实时追踪目标载波与调频相位。
- **不透明瓷杯与 16-bit 唐式紫砂壶四阶段注水重制**：`TeaCupFluid.shader` 严格裁切于 `32×10` 椭圆杯口内部，正面瓷壁 `0.0000%` 透水；唐式紫砂壶呈现入画、倾倒、水位渐升与收壶四阶段完整演出。
- **四茶底 × 四茶品茶汤色泽校准与投料动画**：16 种茶底与辅料组合呈现鲜明茶汤色泽与注水即刻析色，并保留蜂蜜倾注与 7 种固体茶料入杯动画。
- **仓库资源分类管理**：清理孤立 `.meta` 与过期占位脚本，完成 `docs/` 分层归档与 `.gitignore` 安全加固。

## 历史版本摘要（v2.0 / v1.3）

- **v2.0**：新增开场「雨夜启灯 · 生炭启炉」仪式、自动阅读倒计时与快进、前堂 5 处场景热点与视线追踪、后室短波示波器与红线推理板、225 条日语配音（含 189 条 GPT-SoVITS v4 扩容）与实时口型波形，以及动态漫画替换与边界防重读机制。
- **v1.3**：精简设置页与三档桌面显示模式、新增 70 张像素静态差分立绘切换，并重制 6 套角色单层眼眉/眨眼/嘴部差分。

## 工程验证与构建摘要（v2.1 / 2027-01-02）

- **自动化回归（Windows 11、Unity 6000.5.8f1、Direct3D 11）**：
  - Unity EditMode 5 组定向套件：`40 / 40` 通过（`0` 错误、`0` 警告）。
  - Direct3D 11 图形模式 PlayMode 4 组核心套件：`16 / 16` 通过（`0` `Shader error`、`0` `NullReferenceException`、`0` `MissingReferenceException`）。
  - 像素定量验收：PC `1920×1080` 与移动端 `2400×1080` 不透明瓷壁透水 `0.0000%`，四色茶汤与四阶段倒茶单调清晰。
- **双端正式构建**：
  - **Windows x64**：Unity 独立构建 `Succeeded`、`0` 警告、`0` 错误（`2,117,675,014` 字节）；Inno Setup `6.7.3` 生成 `Setup.exe`（`538,891,112` 字节）与绿色便携 `ZIP`（`614,556,535` 字节，`220` 文件）。
  - **Android ARM64 IL2CPP**：构建 `Succeeded`、`0` 错误（`3` 条警告），通过 `aapt2` 清单/自适应图标/`arm64-v8a` 原生库（含 `libLive2DCubismCore.so`、`libil2cpp.so`）核验及 `apksigner` v2 正式签名校验（注：本机未连接物理安卓真机实测运行）。

## 第三方许可

所有第三方 SDK、字体、音频与 UPM 包授权声明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
