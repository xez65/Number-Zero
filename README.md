# 代号零 长安茶忆录 (`Number-Zero`)

> 原名《霓虹茶舍／灯火长安》。基于 **Unity 6000.5.8f1 (URP 17.5.0)** 构建的四日像素互动叙事游戏工程，包含正式场景 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`、Scheme B 640×360 整数像素 UI 全页流程（主菜单、设置、营业前堂、调茶工作区、调茶手记、茶后反馈、独立后室、手账、茶柜、手机街巷论坛、剧情回顾、全屏过场视频与结局汇总）及完整自动化测试工具链。

- **项目主页（GitHub Pages）**: https://xez65.github.io/Number-Zero/ （由独立 `gh-pages` 分支托管展示页与实机截图）
- **Windows x64 最新可玩版本**: 查看 [GitHub Releases (`v1.1`)](https://github.com/xez65/Number-Zero/releases/tag/v1.1)

## 玩家直接运行（Windows x64）

1. 前往 [v1.1 发布页](https://github.com/xez65/Number-Zero/releases/tag/v1.1) 下载 `NeonTeahouse-Windows-x64-v1.1.zip`。
2. **解压完整压缩包**（请保留 `NeonTeahouse.exe` 同目录下的 `NeonTeahouse_Data/`、`UnityPlayer.dll`、`MonoBleedingEdge/`、`D3D12/` 与 `dstorage*.dll`）。
3. 双击 `NeonTeahouse/NeonTeahouse.exe` 即可游玩，无需安装 Unity。
4. 发布包 `SHA-256`：`197df9068023dc73e75ca8a3c79392af271abd48afc34545c73683a4f9dade63`（与附件 `SHA256SUMS.txt` 一致）。

## 克隆工程与在 Unity 中打开

本仓库使用 **Git LFS** 管理 `.png`、`.moc3`、`.wav`、`.mp4`、`.ttf` 等二进制资源（`docs/assets/*.png` 已在 `.gitattributes` 中豁免 LFS，以便 GitHub Pages 直接渲染）。

```bash
git lfs install
git clone https://github.com/xez65/Number-Zero.git
cd Number-Zero
git lfs pull
```

1. 安装 **Unity 6000.5.8f1**。
2. 在 Unity Hub 中以工程根目录打开仓库（UPM 将自动解析 `PrimeTween 1.4.0` 等标准 Unity 包；本地专用编辑器插件 `unity-mcp` / `locus`、未引用原始源素材与 `Haru` 技术占位模型已按可移植边界剥离）。
3. 正式构建入口场景为 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`。

## v1.1 主要更新（对比 v2026.12.04）

- **像素 UI 全面重制与主标题定名**：正式主标题更新为 `代号零  长安茶忆录`；全页换装 16-bit 像素化墨漆嵌铜阶梯边框、统一单行标题字号与留白防顶框，移除多余印章与扫描线。
- **前后堂与后室环境循环动效**：主菜单与营业前堂新增茶炉火光闪烁、茶壶茶烟、窗外细雨薄雾与人物呼吸待机循环动效；独立后室新增夜间/黎明赛博长安窗景、窗外车流雨滴与灯影动态层。
- **全剧本与衍生文本 1,520 条文学精修**：修订并编译四日主线与结局 `four-day-narrative.json`（46 段序列、1,261 条正文与对白节点，保持 `rana-four-days-20261019-v1` 存档兼容）、`NarrativeBackgroundMap.json`（含 11 处句中切图 UTF-16 偏移）、`CinematicCatalog.asset` 12 段过场字幕、`day-prose-overlay.json`（158 条四日手记与开场覆写）及 `street-forum.json`（16 主帖、54 回复）。
- **八支 1080p 过场动画台词配音同步与满屏播控重制**：导入校验 `film-01`、`film-02-A/B/C`、`film-03-A/B/C`、`film-04` 共 8 支 `1920×1080` 视频并绑定 9 个过场槽位（保留 19 张静态 CG），对 4 支含对白视频共 10 句变动台词重新合成日语配音、混音与字幕重渲；过场视频全面改为无黑窗边满屏播放，顶部标题框起播自动渐入停留后渐出，底部三按钮紧凑贴底分置左下（`保存进度`）、正中（`暂停`）、右下（`跳过动画`），新增**空格键暂停/继续**并屏蔽 `Submit` 误触。

## 工程验证与构建摘要（v1.1 / 2026-12-06）

- **主开发工作树统一回归**：
  - Python 叙事四项一致性检查与单元测试：`19 / 19` 通过。
  - Unity EditMode（`-assemblyNames NeonTeahouse.Tests.EditMode`，剔除 2 项依赖外部 `DAY1_EVIDENCE_DIR` 的 `[Explicit]` 辅助预置用例）：`1,318 / 1,318` 常规用例通过（`0` 真实失败）。
  - 图形模式 PlayMode（23 个核心回归套件，含全 9 槽过场视频与播控、排版防裁切、像素 UI、前后堂/后室动效、CG 与音频）：`84 / 84` 通过（`0` 失败、`0` 跳过）。
- **可移植交付仓库独立构建与实机验收**：
  - 可移植仓库定向图形 PlayMode（12 类核心套件）：`44 / 44` 通过（`0` 失败、`0` 跳过）。
  - Windows x64 Player 独立构建（Unity `6000.5.8f1`，`bundleVersion=1.1`）：`Succeeded`、`0` 错误、项目代码与预制体 `0` 警告（冷编译嵌入式第三方 `Packages/com.macacagames.*` 弃用 API 警告 `25` 条）、输出总大小 `1,880,535,416` 字节。
  - 实机 `1920×1080` 多会话验证（9 组会话覆盖主菜单、`film-01` 标题渐隐与空格键暂停、`film-02-A`、第一日开场、第四日 84 字最长行、前堂营业/调茶/反馈、独立后室、手机街巷论坛与结局汇总）：`player.log` 累计 `0` 错误，全部种子存档正常恢复，13 张实机截屏逐张人工/视觉核验无异常。
  - Release 压缩包 `NeonTeahouse-Windows-x64-v1.1.zip`：`219` 个条目、`403,270,038` 字节（约 `0.3756 GiB`）、ZIP CRC 校验通过，SHA-256 为 `197df9068023dc73e75ca8a3c79392af271abd48afc34545c73683a4f9dade63`。

## 第三方许可

所有第三方 SDK、字体、音频与 UPM 包授权声明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
