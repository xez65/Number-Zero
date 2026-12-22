# 代号零 长安茶忆录 (`Number-Zero`)

> 原名《霓虹茶舍／灯火长安》。基于 **Unity 6000.5.8f1 (URP 17.5.0)** 构建的四日像素互动叙事游戏工程，包含正式场景 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`、Scheme B 640×360 整数像素 UI 全页流程（主菜单、设置、营业前堂、调茶工作区、调茶手记、茶后反馈、独立后室、手账、茶柜、手机街巷论坛、剧情回顾、画廊鉴赏、演职员表、全屏过场视频与结局汇总），同时发布 **Windows x64** 与 **Android ARM64** 双端安装包。

- **项目主页（GitHub Pages）**: https://xez65.github.io/Number-Zero/ （由独立 `gh-pages` 分支托管展示页与实机截图）
- **最新版本下载（`v1.3`）**: 查看 [GitHub Releases (`v1.3`)](https://github.com/xez65/Number-Zero/releases/tag/v1.3)

## 玩家直接下载安装（`v1.3`）

| 平台 | 文件名 | 说明 | SHA-256 |
| --- | --- | --- | --- |
| Windows x64 安装版 | [`NeonTeahouse-Windows-x64-v1.3-Setup.exe`](https://github.com/xez65/Number-Zero/releases/download/v1.3/NeonTeahouse-Windows-x64-v1.3-Setup.exe) | 双击安装后自动创建桌面快捷方式「代号零 长安茶忆录」、开始菜单项及卸载程序（`532,470,669` 字节） | `1d4a74d4018588348cec8e876b80e5e328500ad3d6795045b1bea6cf55a8a326` |
| Windows x64 便携版 | [`NeonTeahouse-Windows-x64-v1.3.zip`](https://github.com/xez65/Number-Zero/releases/download/v1.3/NeonTeahouse-Windows-x64-v1.3.zip) | 解压完整压缩包后运行 `NeonTeahouse.exe`（`577,583,676` 字节） | `3208393074a4971e2a1fe890082a9fa07b124b9953c4286a7a7bb1dccae8fce6` |
| Android ARM64 安装包 | [`NeonTeahouse-Android-arm64-v1.3.apk`](https://github.com/xez65/Number-Zero/releases/download/v1.3/NeonTeahouse-Android-arm64-v1.3.apk) | 包名 `com.neonteahouse.codenamezero`，`versionCode=3`，要求 Android 8.0+（`minSdk 26` / `targetSdk 34`），含自适应应用图标与 ARM64 `libLive2DCubismCore.so`（`499,916,984` 字节） | `49336a901e3ede5208a24d41aaa7a3a4a05443d8cfb51543fe9da52ffef00133` |

### 安装提示

- **Windows 安装版**：下载 `NeonTeahouse-Windows-x64-v1.3-Setup.exe` 双击运行，勾选创建桌面快捷方式即可像常规桌面应用一样从桌面启动。
- **Android 安装包**：传输 `NeonTeahouse-Android-arm64-v1.3.apk` 至 ARM64 架构手机/平板，允许当前来源安装未知应用后即可安装到桌面主屏（横屏运行）。
- 完整校验值见发布附件 [`SHA256SUMS.txt`](https://github.com/xez65/Number-Zero/releases/download/v1.3/SHA256SUMS.txt)。

## 克隆工程与在 Unity 中打开

本仓库使用 **Git LFS** 管理 `.png`、`.moc3`、`.wav`、`.mp4`、`.ttf` 等二进制资源（`docs/assets/*.png` 已在 `.gitattributes` 中豁免 LFS，以便 GitHub Pages 直接渲染）。

```bash
git lfs install
git clone https://github.com/xez65/Number-Zero.git
cd Number-Zero
git lfs pull
```

1. 安装 **Unity 6000.5.8f1**（如需构建 Android APK，另需 Android Build Support、OpenJDK 17、SDK 34 与 NDK r27c）。
2. 在 Unity Hub 中以工程根目录打开仓库（UPM 将自动解析 `PrimeTween 1.4.0` 等标准 Unity 包；本地专用编辑器插件 `unity-mcp` / `locus`、未引用旧角色源素材与本机签名密钥均已剥离，不入库）。
3. 正式构建入口场景为 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`。

## v1.3 主要更新（对比 v1.2）

- **设置页精简与显示选项升级**：
  - 声音设置精简为 **4 项滑块**（`总音量`、`音乐`、`音效` 同步控制音效与环境音、`角色语音`），保留静音、后台静音与保存状态提示。
  - 阅读与显示保留自动保存、文字提示、文字速度与清除本地存档，`减少界面动效` 更名为 **`减少画面动效`**。
  - 桌面端显示模式拆分为 **3 个并列选项**（`全屏` / `全屏窗口` / `窗口`，移动端自动隐藏），画面缩放精简为 **2 项**（`铺满画面` / `原比例像素`，移动端自动隐藏）。
  - 角色显示提供 **`动态` / `静态`** 双模式切换：静态模式使用与动态角色同源的 `256×224` 像素差分立绘（`Assets/NeonTeahouse/Resources/StaticPortraits/`，共 7 套 × 10 种表情差分，`FilterMode.Point`、无压缩），不播放呼吸/眨眼/口型循环。
- **6 套非素世角色眼部、眉毛、眨眼与嘴部重制（静态 + 动态同步）**：
  - 修复 `taki-armored`、`taki-casual`、`anon-casual`、`rana-casual`、`tomori-casual`、`sakiko-casual` 旧版底图眉毛与叠加层眉毛重叠、眼眶与睫毛分离及额头多余横线问题，统一改为单层弯曲上睫毛与单层同步运动眉毛，随表情及半闭眼/全闭眼联动变形并保留原版刘海边缘。
  - 清理丰川祥子（`sakiko-casual`）嘴部 `y=8..9` 旧像素残留，重新打包 6 套 `512×256` 动态 `overlays.png` 并同步更新 266 份 `front/*/clip.json`（保留 `soyo-bust-candidate` 基准未改动）。

## 历史版本摘要（v1.2）

- 接入尾声决战 1080p 打戏 CG（播放期间自动隐藏按钮）、正式配音（`ProductionVoices20261217`）、通关演职员表（`FormalStaffRollPage`）与画廊鉴赏（`FormalGalleryPage`）。
- 完成 Android ARM64 双端多分辨率适配、自定义 16-bit 像素风应用图标与 `NarrativeBackground.shader` 移动端着色器兼容修复。

## 工程验证与构建摘要（v1.3 / 2026-12-22）

- **自动化回归（Windows 11、Unity 6000.5.8f1、Direct3D 11）**：
  - Unity EditMode（`AudioSettingsPanelTests`、`Stage12DisplayAndNarrativeTests`、`MobileAdaptationTests`）：`10 / 10` 通过（`0` 失败、`0` 跳过）。
  - 图形模式 PlayMode（6 组核心套件：`SettingsAndStaticPortraitPlayModeTests`、`FormalUtilityPagesPlayModeTests`、`MobileAdaptationPlayModeTests`、`CharacterStagePlaybackTests`、`FormalFrontHallAmbientAndBreathingPlayModeTests`、`TeaServingPerformancePlayModeTests`）：`19 / 19` 通过（`0` 失败、`0` 跳过）。
- **视觉核验**：通过 4 倍放大核验全部 7 套角色在 7 种眼眉/眨眼状态下的单层一致性，并在 PC `1920×1080` 与移动端 `2400×1080` 实机对照动态/静态模式渲染效果。
- **双端正式构建**：
  - **Windows x64**：Unity 独立构建 `Succeeded`、`0` 警告、`0` 错误（输出总大小 `2,111,106,806` 字节）；`NeonTeahouse-Windows-x64-v1.3-Setup.exe` 经 Inno Setup 6.7.3 打包（`532,470,669` 字节），便携包 `NeonTeahouse-Windows-x64-v1.3.zip`（`577,583,676` 字节，`220` 文件）。
  - **Android ARM64 IL2CPP**：构建 `Succeeded`、`0` 错误（`5` 条警告），通过 `aapt2` 清单/自适应图标/ARM64 原生库（含 `libLive2DCubismCore.so`、`libil2cpp.so`）核验及 `apksigner` v2 正式签名校验（注：未连接物理安卓真机实测运行）。

## 第三方许可

所有第三方 SDK、字体、音频与 UPM 包授权声明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
