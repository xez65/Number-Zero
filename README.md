# 霓虹茶舍／灯火长安 (`Number-Zero`)

基于 **Unity 6000.5.8f1 (URP 17.5.0)** 构建的四日像素互动叙事游戏工程，包含正式场景 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`、Scheme B 640×360 整数像素 UI 全页流程（营业、对白、调茶台、茶后反馈、独立后室、手账、茶柜、手机街巷论坛、结局汇总）及完整前后端测试工具链。

- **项目主页（GitHub Pages）**: https://xez65.github.io/Number-Zero/ （由独立 `gh-pages` 分支托管展示页与静态截图）
- **Windows x64 可玩版本**: 查看 [GitHub Releases (`v2026.11.23`)](https://github.com/xez65/Number-Zero/releases/tag/v2026.11.23)

## 克隆与在 Unity 中打开

本仓库使用 **Git LFS** 管理二进制资源（`.png`、`.moc3`、`.wav`、`.ttf`、`.dll` 等），共 `2,585` 个文件，总计约 `600.52 MiB`（`docs/assets/*.png` 已在 `.gitattributes` 中豁免 LFS，以便静态网页直接渲染）。

```bash
git lfs install
git clone https://github.com/xez65/Number-Zero.git
cd Number-Zero
git lfs pull
```

1. 安装 **Unity 6000.5.8f1**。
2. 在 Unity Hub 中以工程根目录打开仓库（UPM 将自动解析 `PrimeTween 1.4.0` 与标准 Unity 包；外部编辑器工具 `unity-mcp` / `locus`、未引用样本素材及 `Haru` 技术占位模型已按发布边界剥离）。
3. 正式构建入口场景为 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`。

## 工程验证与构建摘要（2026-11-23 至 2026-11-27）

- **工作树纹理压缩后全套回归（2026-11-27 复验）**：
  - 叙事编译检查：`python Tools/narrative/compile-four-day-narrative.py --check`（46 sequences、1268 nodes）通过；导出检查 `node --test Tools/unity/export-day1-content.test.cjs` 31/31 通过。
  - EditMode 全套（剔除 2 项 `[Explicit]` 人工预置后）：`1334 / 1334` 通过（0 失败、0 跳过）。
  - 非 `[Explicit]` 全套 PlayMode：`298` 项中 `279` 通过、`0` 失败、`19` 项为已标注 `[Ignore]` 的前 Scheme B 退役测试；另有 2 个 `[Explicit]` 人工预置类（共 3 项）未纳入自动回归。
  - `PixelCharacters` Standalone 纹理压缩（`BC7` 胸像 304 份、`DXT5` 常规/测试 1,842 份）已随 `.png.meta` 同步至本仓库；压缩后定向回归 `PixelBustStageIntegrationTests;NativePixelCharacterTests` 23/23 通过。
- **可移植交付仓库独立验证**：由独立可移植仓库执行 Unity `6000.5.8f1` 批处理检验：
  - EditMode 全套（`1335` 项，2026-11-27 移除占位模型与路径清理后复验）：`1291` 通过、`0` 失败、`44` 项因剥离外部私有产物显式跳过（`Day1CueCoverageTests` 11、`Day1FrameTagRouteTests` 8、`FengFrameNightPresenterTests` 18 因剥离 `凤川祥/_bake/out` 帧库；`CharacterSceneAcceptancePreparationTests` 2、`InteractionBPreparationTests` 1 因需本地 `DAY1_EVIDENCE_DIR` 人工预置；`UnityCompatibilityRegressionTests` 4 因剥离 `com.coplaydev.unity-mcp` 及改用 UPM `PrimeTween 1.4.0`）。
  - Windows x64 Player 构建（2026-11-26）：`Succeeded`、25 条嵌入式第三方 UPM 包弃用 API 警告、0 错误、`4,577,765,855` 字节；隔离存档 1920×1080 20 秒受保护冒烟正常存活（峰值私有内存 `1218.5 MiB`，`player.log` 零异常及零丢失脚本）。
  - Release 压缩包 `NeonTeahouse-Windows-x64-20261123.zip`（`221` 个条目、`438,114,541` 字节 / `0.408 GiB`、ZIP CRC 通过，SHA-256 为 `2a563fb47876206fdfcd8d28eb9b0dc046c98a73bc9f16f5851fc1ad7d1878b9`，与 `SHA256SUMS.txt` 一致）。

## 第三方许可

所有第三方 SDK、字体、音频与 UPM 包版权声明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
