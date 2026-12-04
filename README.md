# 霓虹茶舍／灯火长安 (`Number-Zero`)

基于 **Unity 6000.5.8f1 (URP 17.5.0)** 构建的四日像素互动叙事游戏工程，包含正式场景 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`、Scheme B 640×360 整数像素 UI 全页流程（主菜单、设置、营业前堂、调茶工作区、调茶手记、茶后反馈、独立后室、手账、茶柜、手机街巷论坛、剧情回顾与结局汇总）及完整自动化测试工具链。

- **项目主页（GitHub Pages）**: https://xez65.github.io/Number-Zero/ （由独立 `gh-pages` 分支托管展示页与实机截图）
- **Windows x64 最新可玩版本**: 查看 [GitHub Releases (`v2026.12.04`)](https://github.com/xez65/Number-Zero/releases/tag/v2026.12.04)

## 玩家直接运行（Windows x64）

1. 前往 [v2026.12.04 发布页](https://github.com/xez65/Number-Zero/releases/tag/v2026.12.04) 下载 `NeonTeahouse-Windows-x64-20261204.zip`。
2. **解压完整压缩包**（请保留 `NeonTeahouse.exe` 同目录下的 `NeonTeahouse_Data/`、`UnityPlayer.dll`、`MonoBleedingEdge/`、`D3D12/` 与 `dstorage*.dll`）。
3. 双击 `NeonTeahouse/NeonTeahouse.exe` 即可游玩，无需安装 Unity。

## 克隆工程与在 Unity 中打开

本仓库使用 **Git LFS** 管理 `.png`、`.moc3`、`.wav`、`.mp4`、`.ttf` 等二进制资源（`docs/assets/*.png` 已在 `.gitattributes` 中豁免 LFS，以便 GitHub Pages 直接渲染）。

```bash
git lfs install
git clone https://github.com/xez65/Number-Zero.git
cd Number-Zero
git lfs pull
```

1. 安装 **Unity 6000.5.8f1**。
2. 在 Unity Hub 中以工程根目录打开仓库（UPM 将自动解析 `PrimeTween 1.4.0` 与标准 Unity 包；本地专用编辑器插件 `unity-mcp` / `locus`、未引用原始源素材与 `Haru` 技术占位模型已按可移植边界剥离）。
3. 正式构建入口场景为 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`。

## v2026.12.04 主要更新

- **正式美术与静态 CG 替换补全**：接入 Pureza 精修背景/立绘/物件与 4 张终局静态 CG（共 19 张静态 CG，覆盖 38 处过场与 36 条旁白提示）。
- **七段过场动画实机接入**：接入 `film-02-A/B/C`、`film-03-A/B/C`、`film-04` 共 7 段 MP4 过场视频并绑定 8 个过场节点，补充退出过场渐入过渡与实机解码/跳过控制。
- **四首定制背景音乐接入**：创作并接入《灯火未熄》《壶烟细火》《檐下微雨》《余温与夜风》4 首背景音乐（共 31 条音频提示），贯通主菜单、营业调茶、第二日叙事与四日结局。
- **GUI 透明度协调与交互动效润色**：统一线性色彩空间下的深靛青面板不透明度，修复多处界面遮挡、按钮重叠与文字裁切，并补充悬停微光、按压微沉、面板渐显、选项错峰显现及泡茶热气/温控反馈（支持在设置中切换“减少界面动效”）。

## 工程验证与构建摘要（2026-12-04）

- **主开发工作树回归验证**：
  - EditMode（剔除 2 项需 `DAY1_EVIDENCE_DIR` 的 `[Explicit]` 人工预置用例）：`1346 / 1346` 通过（0 真实失败）。
  - 图形界面 PlayMode（全 18 个正式 GUI、动效、转场、过场影音与音频测试类）：`76 / 76` 通过（0 失败）。
- **可移植交付仓库独立构建与验证**：
  - Windows x64 Player 独立构建（Unity `6000.5.8f1`）：`Succeeded`、25 条嵌入式第三方 UPM 包弃用 API 警告、0 错误、`1,867,239,048` 字节。
  - 可移植仓库定向图形 PlayMode（7 类核心 UI/动效/过场视频/音频用例）：`32 / 32` 通过（0 失败、0 跳过）。
  - Release 压缩包 `NeonTeahouse-Windows-x64-20261204.zip`：`219` 个条目、`391,357,024` 字节（约 `0.3645 GiB`）、ZIP CRC 校验通过，SHA-256 为 `fa85ffb8855cdd132749dbaa80e07babd0d6fdddf82d8527be72bb47f1324930`（与 `SHA256SUMS.txt` 一致）。

## 第三方许可

所有第三方 SDK、字体、音频与 UPM 包版权声明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
