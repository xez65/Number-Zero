## 2026-12-06（v1.1）：像素 UI 重制、全文本精修与过场动画播控整合

本日将三路已完成验证的工作整合为 `v1.1`（`ProjectSettings.asset` 中 `bundleVersion=1.1`）：

1. **像素 UI 重制与环境/角色循环动效**：正式主标题定名为 `代号零  长安茶忆录`；全页采用 16-bit 像素化墨漆嵌铜阶梯边框、统一标题行字号与留白边界；主菜单与前堂加入茶炉火光闪烁、茶烟、窗外雨雾与立绘呼吸待机循环，独立后室加入夜间/黎明窗景、窗外霓虹车流/流星与灯影动态层。
2. **全文本 1,520 条文学精修**：通过 `Tools/narrative/revisions/relationship-*.json` 编译 `Assets/NeonTeahouse/Data/four-day-narrative.json`（46 段序列、1,268 节点，保持 `rana-four-days-20261019-v1` 兼容版本不变），同步刷新 `Assets/NeonTeahouse/Resources/NarrativeBackgroundMap.json` 原文与 11 处句中切图 UTF-16 偏移、`CinematicCatalog.asset` 12 段过场字幕、`ProductionCG20261117/import-manifest.json` 锚点、`Assets/NeonTeahouse/Data/street-forum.json`（16 主帖、54 回复）及 Unity 专用 `Assets/NeonTeahouse/Resources/Data/day-prose-overlay.json`（158 条四日手记与开场覆写，不改写 `长安夜话demo`）。
3. **八支 1080p 过场动画接入、台词配音同步与满屏播控重制**：完成 `8` 支 `1920×1080` 过场视频（`film-01.mp4`、`film-02-A/B/C.mp4`、`film-03-A/B/C.mp4`、`film-04.mp4`）在 `Assets/NeonTeahouse/Cinematics/ProductionVideos20261129/` 的校验导入，绑定至 `CinematicCatalog.asset` 的 `9` 个演出槽位（`film-04.mp4` 共用于 `film-04` 与 `film-epilogue-fire`，保留 `19` 张正式静态 CG）；其中含对白的 `film-01`（3 句）、`film-02-A`（1 句）、`film-03-A`（3 句）、`film-04`（3 句）共 10 句变动台词已完成日语配音重配、混音与字幕重渲。同时通过 `CinematicPlayer.cs` 与 `FormalCinematicControls.cs` 将全部过场视频播放页改为全视口满屏无黑窗边展示，顶部标题框起播渐入 `0.30s` / 停留 `1.50s` / 渐出 `0.45s`，底部三按钮缩为 `60×16` 逻辑像素（字号 `8`）并贴底排布于最左（`保存进度`）、正中（`暂停`）、最右下角（`跳过动画`），新增空格键暂停/继续并屏蔽 `Submit` 误触。无源片的 10 个换日与尾声分支边界继续保留静图字幕降级，独立节点配音槽（`36` 槽）仍为空。

2026-12-06 在 Windows 11、Unity `6000.5.8f1`、Python `3.12` 下实测整合回归：`compile-four-day-narrative.py --check`、`build-cinematic-bindings.py --check`、`export-tagged-script.py --check`、`export-street-forum.py --check` 与 `Tools/narrative` 单元测试 `19/19` 全绿；Unity EditMode（`-assemblyNames NeonTeahouse.Tests.EditMode`）常规用例 `1,318/1,318` 通过（仅 2 项依赖外部 `DAY1_EVIDENCE_DIR` 的 `[Explicit]` 辅助预置用例未启用外部目录）；图形模式 PlayMode 23 个核心回归套件 `84/84` 全绿通过。正式可移植仓库已同步至 `xez65/Number-Zero` 并打包发布 Windows x64 `v1.1` 可执行版本。

## 2026-11-13：人物关系、城市氛围与论坛文本修订

当前正文叠加 `Tools/narrative/revisions/relationship-*.json` 中的改稿，按既有节点编号替换 `text`，并校验替换前原文。兼容版本 `rana-four-days-20261019-v1`、节点、分支和演出条件保持；正文校验值纳入本轮修订源。实际玩家正文由 `Assets/NeonTeahouse/Data/four-day-narrative.json` 提供，不能只看旧 Markdown 或历史尾声增补判断现行台词。

当前完整阅读稿、角色口吻、论坛改稿与本次验证边界见[组合叙事改稿说明](narrative/霓虹茶舍_组合叙事改稿说明_20261113.md)。本轮不改四日玩法和存档规则，也未重新制作 Windows 发布包；下方旧日期测试不能充作本轮验证。

## 2026-10-28：立希视角与过场流程修订

本日用户明确修正最终方向的含义和顺序，以下新要求优先于本文较早记录的“最终选择三项”“旧香封存”“静灯留门”。正式新版先读高松灯尾声，由回忆度与共情度决定伙伴、获救收留、救狐未归或烈火身亡；尾声读完后，执念值唯一决定静灯离店、留灯留店或旧香追查过去并准备营救爱音，不显示新的最终选择菜单。三项数字仅在 `CampaignComplete` 全流程结束后显示。初始参数与合法四日路线见 [隐藏数值规则](review/立希隐藏三维数值规则_2026-10-28.md)。已进入旧版尾声的存档保留原阅读顺序。

序章改为过场替换其旧逐句演出与两处local选择，三次换日及共通烈火尾声、四个尾声分支各有独立动画入口；新旧媒体合计十二个边界，新游戏只走对应新分支。未绑定完整正式影片时使用现有画面与字幕过渡，不把待审片段冒充完整序章。配置在 `Tools/narrative/cinematic-boundaries.json`，正式媒体清单34项，保留既有回忆CG与危机演出。旁白在显示层加括号，原始文字用于配音核对；观察节点显示对应物件裁切特写，缺少合适原画的节点保留普通演出。

三个方向的71个结局节点正文现以 [本日增补稿](narrative/霓虹茶舍_尾声与去留修订_2026-10-28.md) 和 `Tools/narrative/finale-revision.json` 为准；批准原稿保留。编译时合并增补，节点编号、条件、角色与行为保持一致，字幕修订单独记录。旧香与静灯已停用行为含义相反的原结局CG，暂用现有晨光背景，专用新CG仍需制作。

背景改用显式打包的无光照URP材质，避免依赖通用材质的背景贴图约定。验证入口为 `Work/FrameworkRevision20261028/`，功能测试、图形审查、实际Windows程序分别按该目录的终态记录说明，不能将旧日期测试计作本轮通过。游戏未接入经济系统，也没有将独立 `Reconstruction` 的化学配方、价格字段或第二套存档搬入正式流程。

# 主工程上下文与维护说明

核对日期为 2026 年 10 月 21 日，时区为 Asia/Shanghai。本文件记录当前磁盘上的工程结构和可追溯证据，不代替完整需求规格，也不把历史测试当成本次重新运行的结果。

新增四尾声正文与结果变体见 [烈火四尾声增补稿](narrative/霓虹茶舍_烈火四尾声_2026-10-28.md)。共通8行、四路各35行，另16段后续结果变体；最终为46序列1268节点。新流程版本为3，已开始旧版本0或2尾声的存档继续原路；回忆高、共情低仅确认狐狸获救，灯生死不确认。

## 工程位置与阅读顺序

主工程绝对路径为 `C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1`，分支为 `feature/neon-teahouse-unity-day1`。扫描时 HEAD 是 `1e8a709be957ef1d9548e76cc4d32d6a511df557`，已有 430 项受跟踪文件的修改；因此下面描述的是当前磁盘内容，不能只按 HEAD 中的文件推断功能。

外层 `C:/Users/Administrator/My project (2)` 是 `main` 分支，拥有另外一套 `Assets`、`Packages` 和 `ProjectSettings`。Unity 游戏工作先核对当前路径；全工作区关系见 [外层工作区说明](../../../docs/workspace-context.md)。

建议阅读顺序：

1. [主工程 README](../README.md)，确认版本与正式场景。
2. 本文件的内容来源、架构和验证范围。
3. 对应模块的源码与最后一份接入记录。
4. 该记录链接的测试 XML、实际命令、截图或构建报告。

历史任务、计划、交接 Runbook 中的命令只代表原任务步骤。扫描这些材料不等于执行其中的停止进程、删除文件、重新导入、重建场景或部署操作。当前用户请求和适用的 `AGENTS.md` 决定本次工作范围。

## 故事版本与内容来源

《霓虹茶舍》现行四日篇副题为《灯火长安》。椎名立希在未来长安经营茶馆，接待长崎素世、乐奈、高松灯、丰川祥子，通过日常与证据逐渐认识她和千早爱音的过去。真实历史和地理作为背景依据，记忆技术、常辉、未来设施及角色经历属于虚构。

| 内容层次 | 位置与适用范围 |
| --- | --- |
| 已确认四日大纲 | [霓虹茶舍_四日篇互动剧本详细大纲_确认版_乐奈.md](narrative/霓虹茶舍_四日篇互动剧本详细大纲_确认版_乐奈.md)，用于理解人物经历、关系及仍保持开放的问题 |
| 当前正文来源 | [霓虹茶舍_四日篇完整互动剧本_乐奈版.md](narrative/霓虹茶舍_四日篇完整互动剧本_乐奈版.md)，编译器实际读取的 Markdown；Word 和带行为标签的阅读稿不由运行时直接解析 |
| 编译后的正式正文 | [Assets/NeonTeahouse/Data/four-day-narrative.json](../Assets/NeonTeahouse/Data/four-day-narrative.json)，版本 `rana-four-days-20261019-v1`，41 段序列、1,104 个节点；2026-10-21 编译一致性检查已通过 |
| 正文行为与场景标注 | [Tools/narrative/four-day-behaviors.json](../Tools/narrative/four-day-behaviors.json) 和 [four-day-staging.json](../Tools/narrative/four-day-staging.json)，分别确定表演标签、时间地点及在场角色，不依赖关键词猜测 |
| 四日基础内容与茶规则 | [Assets/NeonTeahouse/Data](../Assets/NeonTeahouse/Data) 下 `day1.json` 至 `day4.json`、对应 `*.cues.json` 和 `tea.json`；源导出关系见下文 |
| 历史世界观与后室设计 | [Locus/knowledge/design/neon-teahouse-worldbuilding.md](../Locus/knowledge/design/neon-teahouse-worldbuilding.md)、[neon-teahouse-backroom-system.md](../Locus/knowledge/design/neon-teahouse-backroom-system.md)，需与后来的确认版大纲和实际接入记录配套阅读 |
| 浏览器原型 | 当前工程内 [长安夜话demo/README.md](../长安夜话demo/README.md) 与外层同名目录分别有副本；`Tools/unity/export-day1-content.cjs` 读取的是当前工程内的 `data/story.js` 和 `data/tea.json` |
| 新增街巷论坛 | [Assets/NeonTeahouse/Data/street-forum.json](../Assets/NeonTeahouse/Data/street-forum.json) 与 [论坛正文](narrative/霓虹茶舍_街巷论坛帖子与支线.md)，16 个主帖、54 条回复；本轮末次核验已读取随后完成的 [论坛接入记录](review/霓虹茶舍_街巷论坛接入_2026-10-21.md) 和终态验证 |

当前 Unity 第二日显示名为**乐奈**，内部兼容编号仍为 `eri`。其余角色编号为 `taki`、`anon`、`suyo`、`tomori`、`sakiko`；`suyo` 是现有实际拼写。`FourDayNarrativeContent` 与 `CharacterModelRegistry` 已包含旧名称和编号的兼容处理，不应仅为统一显示名而改掉存档或资源编号。

外层浏览器原型、旧世界观和历史稿中仍可能使用绘里。`1/` 下还有旧七日、旧人物与不同配方机制；这些不作为当前四日游戏的直接规格。原稿中的“尚未接入”描述按其创建日期理解，后续实现以正式代码和接入证据为准。

## 环境与正式入口

| 项目 | 核对依据 |
| --- | --- |
| Unity 6000.5.8f1 | [ProjectSettings/ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt) |
| Universal Render Pipeline 17.5.0 | [Packages/manifest.json](../Packages/manifest.json)；这是当前配置使用的通用渲染管线 |
| Input System 1.20.0、Unity Test Framework 1.1.33、uGUI 1.0.0 | 同一依赖清单，分别用于输入、自动化测试和 Unity 游戏界面 |
| 正式游戏场景 | [Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity](../Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity) |
| 构建场景列表 | [ProjectSettings/EditorBuildSettings.asset](../ProjectSettings/EditorBuildSettings.asset)，第一项是正式游戏场景，第二项是 `Assets/Scenes/SampleScene.unity` |
| 游戏组合入口 | [Assets/NeonTeahouse/Runtime/Day1Bootstrap.cs](../Assets/NeonTeahouse/Runtime/Day1Bootstrap.cs)，读取场景绑定的数据、创建流程与存档服务、连接视图及角色呈现 |

正式场景已序列化绑定四日基础 JSON、四日逐句标签、完整正文、角色目录和页面图片目录。仅有这些字段的源码声明不足以证明场景接入；本次同时读取了场景中的实际引用。

Ink 插件和 Live2D Cubism SDK 均存在。活动正文使用结构化 JSON 和 C# 流程；不能把插件安装写成 Ink 正文已运行。Live2D 的实际播放则有对应模型配置、运行时代码和既有播放测试，详见角色部分。

## 运行时架构

下面路径均相对主工程根目录。`Runtime` 中的 `Day1` 是保留的代码名称，不表示本工程只能运行第一日。

| 模块 | 主要文件 | 责任 |
| --- | --- | --- |
| 装配与事件连接 | [Runtime/Day1Bootstrap.cs](../Assets/NeonTeahouse/Runtime/Day1Bootstrap.cs) | 读取内容、恢复存档、连接页面事件、把已接受的操作反馈给角色系统 |
| 内容加载与契约 | [Runtime/Content](../Assets/NeonTeahouse/Runtime/Content) | `Day1ContentLoader`、`DayNightContentResolver`、`FourDayNarrativeContent`、`Day1CueTable` 负责内容结构、日程与逐句标注 |
| 流程命令与状态 | [Runtime/Flow/Day1Flow.cs](../Assets/NeonTeahouse/Runtime/Flow/Day1Flow.cs)、[Day1Flow.Narrative.cs](../Assets/NeonTeahouse/Runtime/Flow/Day1Flow.Narrative.cs)、[Day1Command.cs](../Assets/NeonTeahouse/Runtime/Flow/Day1Command.cs) | 校验操作是否合法，推进观察、交谈、调茶、叙事、后室、跨日及结局；页面通过命令请求改变状态 |
| 正文与最终收束 | [NarrativeSequencePlayer.cs](../Assets/NeonTeahouse/Runtime/Flow/NarrativeSequencePlayer.cs)、[CampaignFinale.cs](../Assets/NeonTeahouse/Runtime/Flow/CampaignFinale.cs) | 处理段落、选项、等级分支、结局与高松灯尾声；营救条件是总体记忆至少 80、高松灯本人理解度至少 6，且 `tomori_resolved=true` |
| 茶规则 | [Runtime/Tea](../Assets/NeonTeahouse/Runtime/Tea) | `TeaCatalog`、`TeaEvaluator`、`TeaEffects` 执行实际材料和参数评价；素材预览不替代判定 |
| 快照与日程记录 | [Day1Snapshot.cs](../Assets/NeonTeahouse/Runtime/Flow/Day1Snapshot.cs)、[Day1CompletedNight.cs](../Assets/NeonTeahouse/Runtime/Flow/Day1CompletedNight.cs) | 保存各角色理解度、事实和选择、已读正文、实际配方、完成日程与叙事位置 |
| 存档服务 | [Runtime/Save](../Assets/NeonTeahouse/Runtime/Save) | 路径选择、版本与内容校验、自动保存策略、原子替换与坏档处理 |
| 正式页面 | [Runtime/UI/Day1View.cs](../Assets/NeonTeahouse/Runtime/UI/Day1View.cs) 及 `Day1View.Narrative.cs`、`Day1View.PageArt.cs`、`Day1View.Backroom.cs` | 这些文件组成同一个 C# 部分类，即分文件维护的同一个组件；并非每页另挂一个脚本 |
| 后室装饰与手机 | [BackroomScenePresenter.cs](../Assets/NeonTeahouse/Runtime/UI/BackroomScenePresenter.cs)、[Day1View.Backroom.cs](../Assets/NeonTeahouse/Runtime/UI/Day1View.Backroom.cs) | 后室景观、手机、手账入口和收灯后茶馆往返，不建立第二套剧情存档 |
| 新增论坛 | [StreetForumContent.cs](../Assets/NeonTeahouse/Runtime/Content/StreetForumContent.cs)、[Day1View.Forum.cs](../Assets/NeonTeahouse/Runtime/UI/Day1View.Forum.cs) | 按游戏日筛选帖子及回复、生成只读列表与详情；已取得本地内容与正式页面的测试证据 |
| 角色舞台 | [CharacterStagePresenter.cs](../Assets/NeonTeahouse/Runtime/UI/CharacterStagePresenter.cs)、[CharacterStagePresenter.Behavior.cs](../Assets/NeonTeahouse/Runtime/UI/CharacterStagePresenter.Behavior.cs) | 决定人物在场、当前台词表现和短时操作反馈 |
| 编辑器装配 | [Editor/Day1SceneBuilder.cs](../Assets/NeonTeahouse/Editor/Day1SceneBuilder.cs)、[PageArtInstaller.cs](../Assets/NeonTeahouse/Editor/PageArtInstaller.cs) | 场景生成、图片导入设置和实际资源引用；运行这些步骤会写入项目资源，不属于只读检查 |
| 过场动画、CG与配音 | [CinematicCatalog.cs](../Assets/NeonTeahouse/Runtime/Content/CinematicCatalog.cs)、[CinematicPlayer.cs](../Assets/NeonTeahouse/Runtime/UI/CinematicPlayer.cs)、[Day1Bootstrap.Cinematics.cs](../Assets/NeonTeahouse/Runtime/Day1Bootstrap.Cinematics.cs) | 根据剧情位置和分支匹配素材，播放视频、图片与独立配音，处理暂停、跳过、待播放存档及错误回退；2026年10月24日已绑定15个CG位置及1张按旧信状态切换的图片，8个视频位置和36个配音绑定仍为空 |

实际流程在保留旧阶段的同时，已有 `Narrative`、`FinalChoice` 和 `CampaignComplete`。观察、交谈、调茶和选项奖励由流程控制，读档与回顾不应重放奖励。三项结局始终由玩家选择；营救／失联另按状态计算，不能据数值代替玩家锁定长期态度。

2026年10月21日新增演出模块不改写上述剧情数据。视频结束或跳过后仍逐句阅读原对白，CG叠加原节点文字，并显示该节点完整时间与地点。素材制作提示词、绑定步骤、准确测试命令和验证范围见[过场CG与配音接入记录](review/霓虹茶舍_过场CG与配音接入准备_2026-10-21.md)。测试单色图片、无声视频和空白音频只验证播放行为，不代表正式美术或配音已经完成。

2026年10月24日将用户提供的完整图集v2接入正式目录，原图与导入PNG逐个核对SHA256一致。获救新版为独立过渡画面，继续后保留原接应及喝茶正文；旧香结局按 `letter_status=kept/waiting` 切换保管或开放木格。未改剧情节点、剧情版本或存档结构。当前接入范围、分支画面与剩余制作事项见[正式CG接入记录](review/霓虹茶舍_正式CG接入与剩余素材清单_2026-10-24.md)，不再以10月21日空槽记录代表今天的CG状态。

## 九类页面与资源关系

目前有菜单、茶馆经营与对白、调茶、茶后反馈、独立后室、手账、茶柜、章节回顾、设置九类正式页面。八类页面是首次素材接入的历史数量；后室后续单独补接。

- [PageArt/import-manifest.json](../Assets/NeonTeahouse/PageArt/import-manifest.json) 当前记录 430 条页面图片引用、75 张去重图片；本轮读取清单核对了这两个数量。
- 布局与图片经 [Tools/unity/import-page-art.py](../Tools/unity/import-page-art.py) 和编辑器安装步骤进入正式资源；页面由 [PageArtCatalog.cs](../Assets/NeonTeahouse/Runtime/UI/PageArtCatalog.cs) 及其资源文件引用。
- 后室设计来自 [Design/PixelGuiNext/pages/backroom.json](../Design/PixelGuiNext/pages/backroom.json) 与 [backroom-unity-scene.cs](../Design/PixelGuiNext/source/backroom-unity-scene.cs)，正式运行使用 `PageArt/BackroomLayout.json` 及适配后的组件。
- 后室与手账是不同页面。手机默认熄屏；手账未保存前不允许换日。草稿在当前页面往返中保留，不因切页自动写入存档。茶柜、回顾与设置返回各自入口，收灯后茶馆不重开当天操作。
- 预览里的示例章节、示例解锁、独立标题输入、帧率／分辨率设置等，不因素材导入而自动成为正式功能。

2026-10-21 后室验证时，手机使用已读对白与已保存手账，论坛尚为空状态。随后新增本地论坛 16 个主帖、54 条回复；本轮末次核验读取了 16:46（Asia/Shanghai）生成的 [论坛验证汇总](../Work/ForumIntegration20261021/verification-summary.json)。帖子和回复按游戏日开放，旧帖按当前已开放回复的日期排序；没有联网、玩家回帖、点赞或阅读状态持久化。新的 [论坛图册](../Work/ForumIntegration20261021/gallery.html) 含对应运行画面，不能以旧空页面截图代替。

## 角色呈现与回退

2026-10-27 更新：正式 Registry 已切换至 `Assets/NeonTeahouse/ProductionCharacters/` 的七套批准 Live2D（六角色及立希轻甲变体），原 `Characters/` 下六套旧模型不再是当前 Registry 的默认配置。新配置每套 27 个行为，当前节点衣装与演出由 `Data/character-presentation.json` 指定；失焦状态可跨普通对白、菜单及换装持续到明确回神。当前接入、验证和范围以 [七套正式Live2D接入](review/七套正式Live2D接入_2026-10-27.md) 及其结果为准，下面旧日期与数量只描述历史版本。

六个角色配置位于 [Assets/NeonTeahouse/Characters](../Assets/NeonTeahouse/Characters)，各自通过 `CharacterModelProfile.asset` 关联模型、动作和表情。行为标签使用 `idle`、`listen`、`think`、`hesitate`、`tense`、`resolve`、`warm`、`sad`、`surprised`、`farewell`；详见 [行为标签说明](narrative/霓虹茶舍_Live2D行为标签接入说明.md)。

已有记录确认六个模型共 60 项行为映射、489 个正文节点标注与 14 个选项反馈。相同刷新不应反复重启动作；操作反馈会在继续阅读、切页、菜单、禁用和强制刷新时取消，再恢复当前对白或待机。

现有呈现方式包括实时 Cubism、烘焙序列帧和静态立绘。相关实现是 `CubismCharacterPresenter`、`FengFrameCharacterPresenter`、`StaticCharacterPresenter`、`Day1PresenterChain`、`CharacterPresenterRouter`，均位于 [Runtime/UI](../Assets/NeonTeahouse/Runtime/UI)。静态图不产生 Live2D 动作，序列帧也不等同实时模型参数驱动；不同角色和模式实际能用哪条路径，应以配置、资源和运行记录为准。

根目录 `凤川祥/_bake`、`Work`、`live2d` 中的原模型、训练、拆层与可编辑工程不能自动算作正式场景已使用。后室原设计中的专用角色占位也没有据此新增一个模型。

## 存档与兼容

- [Day1SaveSlots.cs](../Assets/NeonTeahouse/Runtime/Save/Day1SaveSlots.cs) 定义 `neon-teahouse-day1-save.json`、`neon-teahouse-changan-save.json` 和 `--neon-save-directory`。默认根目录来自 `Application.persistentDataPath`；测试覆盖目录必须是绝对路径。
- 四日基础内容的 `saveSchemaVersion` 当前为 2；另有 `CampaignSchemaVersion=1`。这是不同字段，不能把它们合并成同一个版本号。
- 战役存档与旧单日存档按实际文件存在情况选择；无法部署的日程与损坏内容采用不同处理路径。读取新稿还检查正文节点、选项及内容版本，不能靠改文件名绕过校验。
- 自动保存遵从设置开关，在选择、场景和阶段边界写入；长叙事每五个已读段落设检查点。手动保存记录精确阅读位置。
- [JsonDay1SaveStore.cs](../Assets/NeonTeahouse/Runtime/Save/JsonDay1SaveStore.cs) 使用临时文件替换，出现 I/O 异常时有限重试，既有记录中的间隔为 20、40、80 毫秒；失败后保留旧文件。历史运行确曾观察到文件占用时序问题，不能仅凭一次通过保证所有机器一致。
- 浏览器使用 `localStorage` 的 `neon-teahouse-changan-v1`，与 Unity JSON 文件是两个不同系统，不共享读写路径。

## 内容维护与检查命令

以下命令从主工程根目录执行。只核对现状时使用 `--check`，不要先重新生成文件再将“无差异”当作原有内容正确的证据。

```powershell
python -X utf8 Tools/narrative/compile-four-day-narrative.py --check
python -X utf8 -m unittest discover -s Tools/narrative -p 'test_*.py' -v
node --test Tools/unity/export-day1-content.test.cjs
```

修改已审核正文或标注后，生成命令是 `python -X utf8 Tools/narrative/compile-four-day-narrative.py`，随后再执行检查。正文语义或节点结构变化要同时考虑内容版本与旧档阅读位置；行为标注更新也要维护场景和人物映射。

[Tools/unity/export-day1-content.cjs](../Tools/unity/export-day1-content.cjs) 是另一路基础内容导出器，默认读取当前工程中的浏览器剧情并写 `day1.json`、`tea.json`；`--day 2` 至 `--day 4` 分别写后续日程。它会写入正式数据，不能当作只读检查，也不能替代完整正文编译器。

论坛另外使用 [Tools/narrative/export-street-forum.py](../Tools/narrative/export-street-forum.py) 维护正文与正式论坛 JSON 的对应关系，使用方法以 [论坛接入记录](review/霓虹茶舍_街巷论坛接入_2026-10-21.md) 为准；不将论坛帖子写进主线已读记录或剧情数值。

Unity 测试主要在 [Tests/EditMode](../Assets/NeonTeahouse/Tests/EditMode) 与 [Tests/PlayMode](../Assets/NeonTeahouse/Tests/PlayMode)。EditMode 是编辑器内测试，PlayMode 是启动运行模式的测试；加 `-nographics` 的 PlayMode 仍不构成画面验收。具体筛选、环境和存档隔离参数优先使用对应历史记录中的实际命令文件；本轮没有启动 Unity 或执行旧交接文档的进程清理步骤。

## 验证记录与适用范围

### 本次实际执行

2026-10-21，Windows 11 `10.0.26200`、Python 3.12.10、Node.js v24.19.0，工作目录为上述主工程绝对路径。

| 检查与命令 | 本次结果 | 能证明的内容 |
| --- | --- | --- |
| `python -X utf8 Tools/narrative/compile-four-day-narrative.py --check` | 通过，41 段序列、1,104 个节点，版本未变 | 正式正文 JSON 与当前源稿、编译规则一致 |
| `python -X utf8 -m unittest discover -s Tools/narrative -p 'test_*.py' -v` | 8 项通过、0 项失败、0 项跳过 | 既有正文完整性、场景与人物标注测试通过 |
| `node --test Tools/unity/export-day1-content.test.cjs` | 31 项通过、0 项失败、0 项取消、0 项跳过 | 基础四日导出器的既有契约与非法输入保护测试通过 |
| 解析下表 11 份测试 XML | 11 份均可解析，数量与对应已有记录一致，包含扫描期间新增的论坛结果 | 原始结果文件实际存在；没有重跑其 Unity 用例 |
| 核对后室最终截图 | 54 个文件均与记录中的 SHA-256 一致，PNG 尺寸均为 1920 × 1080 | 已有截图文件未改变；本轮未重新判断图片内容 |

本次这些快速检查没有观察到测试时序波动，但没有据此测量运行性能，也没有覆盖所有机器。与路径、数量和文件核验有关的记录见 [context-audit-20261021.json](context-audit-20261021.json)。

### 已有 Unity 验证，本次只读取原始结果

以下均来自 Windows、Unity 6000.5.8f1。记录按原日期与原范围使用，不相加成当前版本“全部通过”的总数。

| 日期与范围 | 通过／失败／跳过 | 原始结果及说明 |
| --- | --- | --- |
| 2026-10-19 正文 EditMode | 193／0／0 | [editmode-final.xml](../Work/NarrativeIntegration20261019/editmode-final.xml) |
| 同日正文 PlayMode | 2／0／0 | [playmode-verified.xml](../Work/NarrativeIntegration20261019/playmode-verified.xml)，无图形四日流程；实际命令见 [接入记录](narrative/霓虹茶舍_四日剧情代码接入与验证记录_2026-10-19.md) |
| 2026-10-19 行为标签 EditMode | 65／0／0 | [editmode-verified.xml](../Work/Live2DBehavior20261019/editmode-verified.xml) |
| 同日行为标签 PlayMode | 10／0／0 | [playmode-final.xml](../Work/Live2DBehavior20261019/playmode-final.xml)，无图形实际模型播放及参数检查；参数文件位于同目录 |
| 2026-10-19 图形验收 EditMode | 243／0／0 | [editmode.xml](../Work/VisualAcceptance20261019/editmode.xml) |
| 同日图形验收 PlayMode | 14／0／0 | [playmode.xml](../Work/VisualAcceptance20261019/playmode.xml)；其他路线、478 张截图及构建范围见 [verification-summary.json](../Work/VisualAcceptance20261019/verification-summary.json)，不自动覆盖后来页面改动 |
| 2026-10-21 后室 EditMode | 223／0／3 | [edit/results.xml](../Work/BackroomIntegration20261021/edit/results.xml)，3 项因专用 `persistentDataPath` 目录条件未满足而跳过，不能写成 226 项通过 |
| 同日九类页面图形 PlayMode | 1／0／0 | [play-final/results.xml](../Work/BackroomIntegration20261021/play-final/results.xml)，Direct3D 11、1920 × 1080、四日 A 级路线、一个结局、54 张截图 |
| 同日原四日流程回归 | 2／0／0 | [legacy-play/results.xml](../Work/BackroomIntegration20261021/legacy-play/results.xml)，无图形流程和保存验证 |
| 同日论坛 EditMode | 233／0／3 | [edit/results.xml](../Work/ForumIntegration20261021/edit/results.xml)，3 项同样因专用 `persistentDataPath` 条件未满足而跳过 |
| 同日论坛图形 PlayMode | 1／0／0 | [play/results.xml](../Work/ForumIntegration20261021/play/results.xml)，Direct3D 11、1920 × 1080，正式四日后室手机中的列表、主帖及回复 |

后室任务的实际启动参数见 [commands.json](../Work/BackroomIntegration20261021/commands.json)，构建结果、截图和限制见 [verification-summary.json](../Work/BackroomIntegration20261021/verification-summary.json)。其中 Windows 64 位构建记录为成功、0 个错误、0 条警告；本轮未重新构建或启动该独立程序。

论坛任务的 [verification-summary.json](../Work/ForumIntegration20261021/verification-summary.json) 同时保存实际命令、成功构建与 80 张运行截图的范围，其中 27 张涉及论坛。已有四个抽样画面的识图记录；本轮只核对这些记录和文件，未重新做图像语义检查。其验收不覆盖其他分辨率、移动端触摸或联网行为。

保留历史时序边界：曾出现玩家存档条件导致跳过、Unity 图形批处理没有取得终态、自动保存文件占用及模型表情需等待自然帧等情况。相关初次失败、重试与修复见各任务记录，不用当前摘要抹去过程，也不保证其他环境复现相同耗时。

## 待核验或仍未实现的事项

### 独立过场样片

2026-10-21 按用户指定新增 [Cinematics/first-tea](../Cinematics/first-tea/README.md)，使用 Remotion 4.0.537 制作第一日 A 级回忆“两次都没泡好的茶”的 56 秒独立样片。它包含 5 张依据现有人物茶舍便装设计生成的事件插画、六段镜头、原稿台词节选、镜头推移、茶汽、光影、环境音乐和器物音效；制作提示词、素材来源及验证记录均在该目录保存。

样片在 Remotion Studio 中连续预览，可分别查看四个镜头合成；随后按用户明确要求导出 [56 秒 MP4](../deliverables/霓虹茶舍_两次都没泡好的茶_样片_20261021.mp4)，1920 × 1080、30 帧／秒、H.264 视频及 AAC 双声道声音，完整解码检查通过。图片中的手势是专用插画，局部动画不等同角色骨骼或口型动画。当前样片不由 Unity 正式场景读取，游戏内播放、点击推进、跳过、读档和 B/C 分支隔离仍需后续接入及验证。此制作未修改游戏运行代码、活动数据、浏览器原型或论文。

### 游戏功能与验证范围

- 街巷论坛已有 1920 × 1080 的本地只读内容验证，其他分辨率、移动端触摸、联网、玩家回帖、点赞和阅读状态持久化不在现有证据覆盖范围内。
- 物证拼图、完整来源卡、私人试茶扩展、真实联网消息和发送功能，未在本轮找到作为正式玩法验收的证据。不能仅凭剧本中的说明或预览控件宣称实现。
- 独立后室专用角色模型、新服装、新配音、全部屏幕比例、全部选择排列，以及真实玩家研究和性能基准，本次均未验证。
- 旧 `.worktrees/tmp` 与 `.worktrees/tmp_probe` 导入、预览和探测副本已于 2026 年 10 月 25 日删除；`Design` 下的导入工程、预览项目、输出图片和 zip 仍不自动替代正式场景，文件存在与游戏引用应分别检查。清理详情见外层工作区的 [空间清理记录](../../../Work/WorkspaceCleanup20261025/阶段收尾记录.md)。
- 根目录 2026-09-20 的 Unity/Web 对照表和本工程 Locus 历史进度只代表原时间点。特别是“Unity 只有技术环境”“没有自研 C#”等旧结论已不适用于当前工程。

## 文档维护与论文边界

当前模块的实现结论应在这里给出简要入口，再链接具体接入记录和原始证据；避免在多份状态文件重复维护完整清单。Locus 的 [实现状态说明](../Locus/knowledge/memory/unity-project-understanding/neon-teahouse-implementation-status.md) 只保留简明结论和本文件入口。

本轮修改的是说明、导航和过期状态描述，没有修改游戏功能、流程、结构、存档、测试源码或实现边界，也没有改动 `长安夜话demo` 和论文。后续若变更触及适用 `AGENTS.md` 规定的论文同步范围，仍须按原规则处理指定 DOCX 第 7 页及之后和实现状态映射，并核验前六页不变。不要把本次读取到的 Unity 证据自动宣称为论文已经同步。

## 2026年10月24日：空间清理后的证据入口

本日清理保留主工程源码与资源、正式CG、最新 `Work/ProductionCGIntegration20261024/player/`、图形截图和精简验证结果。此前阶段的旧 `player/`、部分失败重跑截图和旧ZIP已删除；本文历史文件路径只代表当时记录，不再保证所有中间输出仍存在。可用入口以主工程README及 [本次清理记录](../../../Work/WorkspaceCleanup20261024/阶段收尾记录.md) 为准。当前场景、素材目录及剧情数据在清理中没有改写；本轮未重跑Unity图形验收。

## 2026年10月25日：第二次空间清理

本次继续保留主工程源码与资源、正式CG、当前构建、对白页审查成果和现行交付目录，删除 Unity 可重建缓存、工程临时导入目录及旧工作区包。当前场景、素材目录及剧情数据未改写；删除后正文编译和内容导出检查通过，未重跑 Unity 图形验收。完整保留入口、删除清单和验证结果见外层工作区的 [2026-10-25 空间清理记录](../../../Work/WorkspaceCleanup20261025/阶段收尾记录.md)。

## 2026年10月29日：空间清理与当前发布入口

本次清理删除了 Unity 可重建 `Library` 缓存和六份已被 `Work/UploadBuild20261028/player/` 替代的旧 Windows player 目录，保留旧阶段的测试、截图和构建摘要。当前玩家包通过 GitHub Releases 发布，源码与正式资产 ZIP 也在同一版本附件中。正文编译、9 项 Python 内容测试、31 项 Node.js 导出器测试和当前玩家包／源码包 CRC 检查已通过。清理具体文件数、字节数、前后磁盘可用空间与例外见 `../../../Work/WorkspaceCleanup20261029/`；本次未重新进行 Unity 图形回归或完整四日人工游玩。
