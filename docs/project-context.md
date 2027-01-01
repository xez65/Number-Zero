# 《代号零 长安茶忆录》主工程上下文（v2.0）

更新日期：2026-12-30（反映 `v2.0` 互动玩法/配音扩容/动态漫画替换与双端正式成包状态）。完整 2026-10–12 阶段编年史已归档至 [docs/archive/project-history-2026.md](archive/project-history-2026.md)。

## 1. 工程与环境

- **路径与分支**：`C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1`，分支 `feature/neon-teahouse-unity-day1`（外层根目录为 `main`，禁止混用）。
- **引擎与版本**：Unity `6000.5.8f1`（URP，`640×360` 逻辑画布，桌面端 3× 整数缩放至 `1920×1080`）；`bundleVersion=2.0`、`AndroidBundleVersionCode=4`、`productName=代号零 长安茶忆录`、Android 包名 `com.neonteahouse.codenamezero`。
- **正式场景**：`Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`（已绑定四日流程、开场启灯炉火仪式、全部尾声、通关演职员表与防剧透画廊）。

## 2. 现行故事正典与内容源

- **玩家与流程**：玩家以椎名立希身份接待素世、乐奈（内部兼容编号 `eri`）、高松灯、祥子四日来访，含每日接待、功夫茶控温调茶、回忆、前堂场景热点排查、夜间后室短波示波器与红线推理板、手机、街巷论坛与手账。
- **尾声与去向**：先由回忆度 + 共情度决定高松灯四路烈火尾声（`partner` 伙伴、`sheltered` 获救收留、`fox` 救狐未归、`ashes` 烈火身亡），再由隐藏执念值唯一决定立希去向（`静灯` 离店 / `留灯` 留店 / `旧香` 追查过去准备营救爱音）；三项数字仅在 `CampaignComplete` 全流程结束后显示。
- **内容数据入口**：
  - 主线正文：`Assets/NeonTeahouse/Data/four-day-narrative.json`（46 序列、1,268 节点，兼容版本 `rana-four-days-20261019-v1`）。
  - Unity 侧手记/开场精修：`Assets/NeonTeahouse/Resources/Data/day-prose-overlay.json`（`DayProseOverlay.cs` 应用，不改 `长安夜话demo`）。
  - 街巷论坛：`Assets/NeonTeahouse/Data/street-forum.json`（本地只读，16 主帖、54 回复）。
  - 背景切图与角色表演：`Assets/NeonTeahouse/Resources/NarrativeBackgroundMap.json`、`Assets/NeonTeahouse/Data/character-presentation.json`。

## 3. 核心架构与正式功能（v2.0）

- **过场与动态漫画替换**：`CinematicCatalog.asset` 全部 `38` 个槽位已绑定 `18` 支正式视频（覆盖全部 `19/19` 个视频/边界槽位，含 `film-01` 序章 77s 正式无角标版、`film-epilogue-partner` 82s 打戏 CG 及 9 支渐入渐出换日/尾声过场）与 `19/19` 张静态 CG。
  - `film-01`（序章 `[0..40]`）、`film-02-A/B/C`（第三日茶后清除设施回忆 `[19..25]`/`[26]`/`[27]`）、`film-03-A/B/C`（第四日茶后丹凤门伏击与分离 `[5..33]`/`[34..35]`/`[37]`）以及旧档兼容槽 `film-04`（`epilogue.common` `[0..25]`）均已配置为 `boundaryMode = "replace"`：播放或跳过后直接跳过已演出的纯台词段落进入下一场，不重读已演出文本；完成 `film-03-A/B/C` 时同步解锁对应 `cg-04-A/B/C` 画廊条目。新周目 `film-epilogue-fire` 保持 `transition` 以保留茶馆后室接警剧情。
  - 放宽 `CinematicCatalog` 与 `Day1Flow.Cinematics` 的 `replace` 约束为“无分支纯台词区间或仅含 `local` 选项的序章前缀”，严禁覆盖剧情选择。
- **v2.0 互动玩法与演出升级**：
  1. **自动阅读与快进**：自动阅读带实时倒计时进度条，默认启用快进（桌面端支持按住 `Ctrl` 快进）。
  2. **开场交互仪式「雨夜启灯 · 生炭启炉」**：`OpeningLanternLight.shader` 锚定真实悬纸灯笼与炭炉火口坐标，含多阶段循环动画（红炭脉动、三层火焰、鼓风气流、火星与铜壶盖/壶嘴蒸汽）；`OnNewGameRequested()` 在 `Render()` 前触发仪式，保证 `film-01` 待仪式完成后无缝启播。
  3. **功夫茶调茶台**：`TeaCupFluid.shader` 实时液面波纹与茶汤晕染、`炭火+ / 微晾-` 控温与三段香气提示。
  4. **前堂场景热点与视线追踪**：5 处透明菱形像素热点（可对话中途点击并自动暂停自动阅读，写入 `discoveredHotspotClues`）及实时角色视线跟随。
  5. **后室双工坊**：「长安暗频 · 短波示波器」（CRT 开机动画、监听源常驻说明、程序化静电/载波音效）与「记忆证物 · 红线推理板」（交错落针动画、每夜独立疑点、弧形红线连结与渐进错误反馈）。
  6. **225 条日语配音与口型波形**：原 `36` 条 48kHz WAV + 新增 `189` 条 GPT-SoVITS v4 44.1kHz Ogg Vorbis（`ProductionVoices20261229/`），配实时 RMS 口型驱动（`VoiceLipSyncEnvelope`）与 5 柱像素音频波形（`VoiceWaveformGraphic`）。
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

## 5. v2.0 成包与验证基线（2026-12-30）

- **环境**：Windows 11、Unity `6000.5.8f1`、Direct3D 11、Python `3.12`、Inno Setup `6.7.3`、Android SDK `34` / build-tools `36.0.0` / NDK。
- **测试结果**：Python 绑定检查（`38` 槽位、`225` 配音）与 `Tools/narrative` 单测 `19/19` 通过；Unity EditMode 定向 12 套件 `87/87` 通过；D3D11 图形模式 PlayMode 10 套件 `36/36` 通过（`0` `Shader error` / `0` `NullReferenceException` / `0` `MissingReferenceException` / `0` `error CS`）。
- **交付包**（`deliverables/v2.0-release/`）：
  - `NeonTeahouse-Windows-x64-v2.0-Setup.exe`：`538,872,447` 字节，SHA-256 `51a1be50d64c5e8195bb03154c1f80a2a987908c6ee6dea91836e751b5141d05`（`0` 警告 `0` 错误）
  - `NeonTeahouse-Android-arm64-v2.0.apk`：`506,409,923` 字节，SHA-256 `bacd6abfd5254310e8e2732c402d358ec597f3da0152d1ab97d1fae2af84eed4`（`errors: 0`、`warnings: 3`、`aapt2` 与 `apksigner` v2 通过，含 `libLive2DCubismCore.so` 与 `libil2cpp.so`）
  - `NeonTeahouse-Windows-x64-v2.0.zip`：`614,532,807` 字节，SHA-256 `cd2d17fcd35dce7a145d7ecdad032cac07853fc04ccc54b48e0b5609bad13684`

## 6. 当前真实边界

- 本机未连接物理安卓真机或模拟器，未在实体手机上实测安装与硬件视频解码体验。
- 街巷论坛为本地只读内容，不含联网、回帖、点赞或跨设备同步；独立旧版 `Reconstruction` 经济系统未接入主流程。
