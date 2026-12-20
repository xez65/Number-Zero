# 代号零 长安茶忆录 (`Number-Zero`)

> 原名《霓虹茶舍／灯火长安》。基于 **Unity 6000.5.8f1 (URP 17.5.0)** 构建的四日像素互动叙事游戏工程，包含正式场景 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`、Scheme B 640×360 整数像素 UI 全页流程（主菜单、设置、营业前堂、调茶工作区、调茶手记、茶后反馈、独立后室、手账、茶柜、手机街巷论坛、剧情回顾、画廊鉴赏、演职员表、全屏过场视频与结局汇总），同时发布 **Windows x64** 与 **Android ARM64** 双端安装包。

- **项目主页（GitHub Pages）**: https://xez65.github.io/Number-Zero/ （由独立 `gh-pages` 分支托管展示页与实机截图）
- **最新版本下载（`v1.2`）**: 查看 [GitHub Releases (`v1.2`)](https://github.com/xez65/Number-Zero/releases/tag/v1.2)

## 玩家直接下载安装（`v1.2`）

| 平台 | 文件名 | 说明 | SHA-256 |
| --- | --- | --- | --- |
| Windows x64 安装版 | [`NeonTeahouse-Windows-x64-v1.2-Setup.exe`](https://github.com/xez65/Number-Zero/releases/download/v1.2/NeonTeahouse-Windows-x64-v1.2-Setup.exe) | 双击安装后自动创建桌面快捷方式「代号零 长安茶忆录」、开始菜单项及卸载程序（`531,184,605` 字节） | `776c3f1f7d29c329e23ca6d06c40831f4a811a9c6112410e601a78ce3eee3bee` |
| Windows x64 便携版 | [`NeonTeahouse-Windows-x64-v1.2.zip`](https://github.com/xez65/Number-Zero/releases/download/v1.2/NeonTeahouse-Windows-x64-v1.2.zip) | 解压完整压缩包后运行 `NeonTeahouse.exe`（`572,326,201` 字节） | `4a8c517396b55df4bd60c0a729d3d21a988e7a402f8ce6f370f54ec2b5f3a74a` |
| Android ARM64 安装包 | [`NeonTeahouse-Android-arm64-v1.2.apk`](https://github.com/xez65/Number-Zero/releases/download/v1.2/NeonTeahouse-Android-arm64-v1.2.apk) | 包名 `com.neonteahouse.codenamezero`，`versionCode=2`，要求 Android 8.0+（`minSdk 26` / `targetSdk 34`），含自适应应用图标与 ARM64 `libLive2DCubismCore.so`（`498,405,624` 字节） | `dc887e6c255b6590e1bd44190aa68091cc57e6c854fa4e6e4df97d48b9475822` |

### 安装提示

- **Windows 安装版**：下载 `NeonTeahouse-Windows-x64-v1.2-Setup.exe` 双击运行，勾选创建桌面快捷方式即可像常规桌面应用一样从桌面启动。
- **Android 安装包**：传输 `NeonTeahouse-Android-arm64-v1.2.apk` 至 ARM64 架构手机/平板，允许当前来源安装未知应用后即可安装到桌面主屏（横屏运行）。
- 完整校验值见发布附件 [`SHA256SUMS.txt`](https://github.com/xez65/Number-Zero/releases/download/v1.2/SHA256SUMS.txt)。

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

## v1.2 主要更新（对比 v1.1）

- **尾声打戏 CG 与过场正式化**：接入尾声决战 1080p 成片并自动隐藏播放期间多余界面按钮，统一全部渐入渐出动画过场并移除非正式角标文字。
- **对白与过场配音补齐**：接入 `ProductionVoices20261217` 正式配音音频资源，同步更新正文及服设一致性微调。
- **通关演职员表与画廊鉴赏**：新增正式版 `FormalStaffRollPage`（含完整演职员与致谢名单）及 `FormalGalleryPage`（支持按全部分类/过场动画/事件插画回看已解锁条目）。
- **Android ARM64 双端适配与自定义像素风图标**：
  - 全分辨率自适应与安全区对称居中，手机/平板宽屏外延改用柔和虚化场景氛围延展边并紧贴 1 像素古铜细线（桌面端保持严格整数像素缩放与纯黑衬边）。
  - 移动端过场视频满高居中播放并将底部触控按钮抬离手势条安全区；调茶支持点击/拖入与移动端等比像素立绘显示。
  - 修复 `NarrativeBackground.shader` 在 OpenGL ES 3 / Vulkan 下的半精度类型编译报错、设置页旧版音量条溢出及画廊/演职员表按钮异常拉伸问题。
  - 定制 16-bit 像素风应用图标（Windows 多尺寸 `.ico` 与 Android 自适应图标）并配置 Inno Setup 安装程序自动创建桌面快捷方式与卸载入口。

## 工程验证与构建摘要（v1.2 / 2026-12-20）

- **内容与自动化回归（Windows 11、Unity 6000.5.8f1、Direct3D 11）**：
  - Python 叙事/过场/论坛 4 项一致性校验与 19 项单元测试：`19 / 19` 通过。
  - Unity EditMode（`-assemblyNames NeonTeahouse.Tests.EditMode`）：`1,329 / 1,329` 常规用例通过（其余 2 项为依赖外部 `DAY1_EVIDENCE_DIR` 的前置场景烘焙夹具）。
  - 图形模式 PlayMode（8 组核心套件，含多分辨率手机/平板/桌面适配、画廊与演职员表、过场播放、像素 UI 与动效）：`30 / 30` 通过（`0` 失败、`0` 跳过），实拍核验 13 张真实场景多分辨率截图。
- **双端正式构建**：
  - **Windows x64**：Unity 独立构建 `Succeeded`、`0` 警告、`0` 错误（输出总大小 `2,094,624,310` 字节）；`NeonTeahouse-Windows-x64-v1.2-Setup.exe` 经 Inno Setup 6.7.3 打包并实机完成静默安装、桌面快捷方式核验、`1920×1080` 启动截屏（`Player.log` `0` 错误）与静默卸载闭环。
  - **Android ARM64 IL2CPP**：构建 `Succeeded`、`0` 错误（`5` 条警告），通过 `aapt2` 清单/自适应图标/ARM64 原生库（含 `libLive2DCubismCore.so`、`libil2cpp.so`）核验及 `apksigner` v2 正式签名校验（注：未连接物理安卓真机实测运行）。

## 第三方许可

所有第三方 SDK、字体、音频与 UPM 包授权声明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
