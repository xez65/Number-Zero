# 《代号零 长安茶忆录》主工程上下文（v2.1）

更新日期：2027-01-02（反映 `v2.1` 16-bit 像素循环动效、短波实时波形对齐与功夫茶瓷杯注水/调色交互升级与双端正式成包状态）。完整 2026-10–12 阶段编年史已归档至 [docs/archive/project-history-2026.md](../archive/project-history-2026.md)。

## 1. 工程与环境

- **引擎与版本**：Unity `6000.5.8f1`（URP，`640×360` 逻辑画布，桌面端 3× 整数缩放至 `1920×1080`）；`bundleVersion=2.1`、`AndroidBundleVersionCode=5`、`productName=代号零 长安茶忆录`、Android 包名 `com.neonteahouse.codenamezero`。
- **正式场景**：`Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`（已绑定四日流程、开场启灯炉火仪式、全部尾声、通关演职员表与防剧透画廊）。

## 2. 现行故事正典与内容源

- **玩家与流程**：玩家以椎名立希身份接待素世、乐奈（内部兼容编号 `eri`）、高松灯、祥子四日来访，含每日接待、功夫茶控温调茶、回忆、前堂场景热点排查、夜间后室短波示波器与红线推理板、手机、街巷论坛与手账。
- **尾声与去向**：先由回忆度 + 共情度决定高松灯四路烈火尾声（`partner` 伙伴、`sheltered` 获救收留、`fox` 救狐未归、`ashes` 烈火身亡），再由隐藏执念值唯一决定立希去向（`静灯` 离店 / `留灯` 留店 / `旧香` 追查过去准备营救爱音）；三项数字仅在 `CampaignComplete` 全流程结束后显示。
- **内容数据入口**：
  - 主线正文：`Assets/NeonTeahouse/Data/four-day-narrative.json`（46 序列、1,268 节点，兼容版本 `rana-four-days-20261019-v1`）。
  - Unity 侧手记/开场精修：`Assets/NeonTeahouse/Resources/Data/day-prose-overlay.json`（`DayProseOverlay.cs` 应用）。
  - 街巷论坛：`Assets/NeonTeahouse/Data/street-forum.json`（本地只读，16 主帖、54 回复）。
  - 背景切图与角色表演：`Assets/NeonTeahouse/Resources/NarrativeBackgroundMap.json`、`Assets/NeonTeahouse/Data/character-presentation.json`。

## 3. 核心架构与正式功能（v2.1）

- **过场与动态漫画替换**：`CinematicCatalog.asset` 全部 `38` 个槽位已绑定 `18` 支正式视频（覆盖全部 `19/19` 个视频/边界槽位，含 `film-01` 序章 77s 正式无角标版、`film-epilogue-partner` 82s 打戏 CG 及 9 支渐入渐出换日/尾声过场）与 `19/19` 张静态 CG。
  - `film-01`、`film-02-A/B/C`、`film-03-A/B/C` 及旧档兼容槽 `film-04` 均为 `boundaryMode = "replace"`：播放或跳过后直接跳过已演出的纯台词段落进入下一场，不重读已演出文本；完成 `film-03-A/B/C` 时同步解锁对应 `cg-04-A/B/C` 画廊条目。
- **v2.1 像素循环动效与功夫茶交互重制（叠加 v2.0 全部互动模块）**：
  1. **16-bit 像素循环动效覆盖全部互动工坊**：前堂热点、功夫茶台、后室短波示波器与红线推理板全面接入 60fps 像素循环动画（含柔和摇摆的像素贝塞尔红/金推理线、脉冲珠与黄铜图钉微光，遵循 `GuiMotionPreferences.ReducedMotion` 减动效开关）。
  2. **短波示波器实时波形对齐**：「长安暗频 · 短波示波器」双通道波形实时对齐调频相位与目标载波，保留 CRT 开机动画、监听源常驻说明与程序化静电/载波音效。
  3. **不透明瓷杯与 16-bit 紫砂壶四阶段注水重制**：`TeaCupFluid.shader`（全 `float` 兼容 Android GLES3/Vulkan）严格裁切于 `32×10` 椭圆杯口内部，正面瓷壁 `0.0000%` 透水；`GongfuTeaOverlayGraphic` 与 `GongfuTeaThermalController` 驱动唐式紫砂壶四阶段入画、倾倒、水位渐升与收壶动画。
  4. **四茶底 × 四茶品茶汤色泽校准与投料动画**：`ResolveLiquorColor` 为白茶、龙井、乌龙、红茶与桂花、薄荷、陈皮、蜂蜜全部组合提供可区分的实时茶汤色泽与即刻析色效果（并保留蜂蜜倾注与 7 种固体茶料入杯动画）。
  5. **v2.0 既有核心互动与 225 条配音**：保留自动阅读倒计时与快进、开场「雨夜启灯 · 生炭启炉」仪式、前堂 5 处透明菱形场景热点与视线追踪、225 条日语配音（36 条 48kHz WAV + 189 条 GPT-SoVITS v4 44.1kHz Ogg Vorbis）与实时 RMS 口型/5 柱音频波形。
- **界面、设置与双端适配**：16-bit 像素化墨漆嵌铜阶梯边框、三种显示模式与动态/像素静态立绘切换、70 张像素静态差分立绘、Android ARM64 IL2CPP 安全区与触控热区适配、通关演职员表与跨周目防剧透画廊。

## 4. 常用校验与构建入口

```powershell
# 叙事与数据只读校验
python -X utf8 Tools/narrative/compile-four-day-narrative.py --check
python -X utf8 Tools/narrative/build-cinematic-bindings.py --check
python -X utf8 Tools/narrative/export-tagged-script.py --check
python -X utf8 Tools/narrative/export-street-forum.py --check
python -X utf8 -m unittest discover -s Tools/narrative -p 'test_*.py' -v
```

- 音频/过场/扩展装配：`ProductionAudioBuilder.Install`、`ProductionExtrasInstaller.Install`、`ProductionVideoInstaller.Install`、`ProductionVoiceInstaller.Install`、`ProductionVoiceExpansionInstaller.Install`、`CinematicCatalogInstaller.Install`。
- 双端构建脚本：`Assets/NeonTeahouse/Editor/ProductionMobileBuildTools.cs`、Inno Setup `Tools/release/NeonTeahouse-Setup.iss`。

## 5. v2.1 成包与验证基线（2027-01-02）

- **环境**：Windows 11、Unity `6000.5.8f1`、Direct3D 11、Python `3.12`、Inno Setup `6.7.3`、Android SDK `34` / build-tools `36.0.0` / NDK。
- **测试结果**：Unity EditMode 5 组定向套件 `40/40` 通过（`0` 错误 `0` 警告）；Direct3D 11 图形模式 PlayMode 4 组核心套件 `16/16` 通过（含 `TeaBaseAndAddonLiquorColorsDifferentiateAndDarkenProperly` 与 `ShadersCompileWithoutErrorOrMagenta`，`0` `Shader error` / `0` `NullReferenceException` / `0` `MissingReferenceException`）；`1920×1080` 与移动端 `2400×1080` 像素定量验收确认正面瓷壁 `0.0000%` 透水且四色茶汤与四阶段注水单调清晰。
- **交付包**（详见 [docs/releases/v2.1.md](../releases/v2.1.md) 与 GitHub Release `v2.1`）：
  - `NeonTeahouse-Windows-x64-v2.1-Setup.exe`：`538,891,112` 字节，SHA-256 `024b7cc52ca457bdee23a0db5c8d57293ccf5546edfb1f91071fcb13d133106d`（Unity 独立构建 `Succeeded`、`0` 警告 `0` 错误）
  - `NeonTeahouse-Android-arm64-v2.1.apk`：`506,464,463` 字节，SHA-256 `eff06269f88e91514f31e3365ddb5210f0cbd318ca9e0278b16e81da11f68cac`（`errors: 0`、`warnings: 3`、`versionCode=5`、`aapt2` 与 `apksigner` v2 通过，含 `libLive2DCubismCore.so` 与 `libil2cpp.so`）
  - `NeonTeahouse-Windows-x64-v2.1.zip`：`614,556,535` 字节，SHA-256 `0b60f8e7e5b12bb1669158dc0af116b5bc320785136049b4dfda9d9ee25aa78e`（`220` 文件）

## 6. 当前真实边界

- 本机未连接物理安卓真机或模拟器，未在实体手机上实测安装与硬件视频解码体验。
- 街巷论坛为本地只读内容，不含联网、回帖、点赞或跨设备同步；独立旧版 `Reconstruction` 经济系统未接入主流程。
