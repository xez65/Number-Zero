# 《霓虹茶舍》Live2D 行为标签接入说明

2026-10-27 正式更新：七套模型已接入，六个身份不变，立希增加轻甲衣装。当前每套 27 个行为及 40 处具体演出覆盖，衣装与新增指令在 `Assets/NeonTeahouse/Data/character-presentation.json` 维护；十个原有标签仍由下面的正文编译流程维护。资源位置、十七个新增标签、持久失焦、导入和验证以 [七套正式接入说明](../review/七套正式Live2D接入_2026-10-27.md) 为准。`motionControlsExpression=true` 的正式模型由动作自带脸部曲线，空 `expressionTag` 不再额外强制中性；下面十标签、两秒表情恢复等记录仅适用于此前配置。

本说明对应 Unity 四日场景 `Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity`。行为标签是剧情中可编辑的表演指令，由角色配置转换成已有动作和表情，再交给 Cubism 播放。它不参与茶叶评分、理解度、记忆进度、营救条件或结局判定。

当前正式内容包含 489 个带行为标注的正文节点，以及十四个选项反馈。正文仍为四十一段序列、1104 个节点；没有删改已审核的台词。

## 标签与模型配置

六个角色的 `Assets/NeonTeahouse/Characters/<角色编号>/CharacterModelProfile.asset` 新增 `behaviors`，每项含 `tag`、`motionTag`、`expressionTag`。这里的动作和表情名称引用同一配置已有的 `motions` 与 `expressions`，没有制作新动作。

| 标签 | 含义与用途 |
| --- | --- |
| `idle` | 待机，恢复中性表情 |
| `listen` | 倾听，保留思考动作但不强加情绪表情 |
| `think` | 思考，适用于核对线索和整理手账 |
| `hesitate` | 迟疑，适用于不安、难以回答或需要停顿 |
| `tense` | 紧张，以严肃动作表达压力 |
| `resolve` | 坚定，适用于作出决定和承担行动 |
| `warm` | 温和，适用于亲密日常或茶带来的舒缓 |
| `sad` | 难过，只表达人物感受，不证明死亡等未知事实 |
| `surprised` | 惊讶，适用于突发危险 |
| `farewell` | 告别，适用于离店 |

更换模型时，在 Inspector 中重新绑定这十项的动作、表情。`expressionTag` 留空表示中性。动作应有有效的 `AnimationClip` 和 `CubismFadeMotionData`，表情应有有效的 `CubismExpressionData`；只填写字符串不构成模型接入。角色内部编号保持 `taki`、`anon`、`suyo`、`eri`、`tomori`、`sakiko`；其中 `eri` 对应已审核剧本中的乐奈。

缺少行为映射时记录警告并尝试该角色的待机和中性表情；缺少具体资源时沿用现有播放器的回退机制。模型不可用时沿用同角色静态图回退，静态图不会产生 Live2D 动作。未在画面中的角色不会因为一次反馈被临时加入画面。

## 剧情标注与编译

编辑 `Tools/narrative/four-day-behaviors.json`，再运行：

```powershell
python -X utf8 Tools/narrative/compile-four-day-narrative.py
python -X utf8 Tools/narrative/compile-four-day-narrative.py --check
```

编译器将标签写入正式的 `Assets/NeonTeahouse/Data/four-day-narrative.json`，Unity 运行时直接读取该文件。它不会运行 Python，也不会根据对白关键词猜测情绪。

玩家可见的时空字幕与在场角色另由 `Tools/narrative/four-day-staging.json` 显式指定。该文件以源稿的完整转场标记为键，`context` 只填写玩家可见的时间、地点，不能复制制作备注；`guestId` 填角色内部编号，`$customer` 表示当日主客，空字符串表示只显示立希。`gradeGuests` 可分别指定 A、B、C 级回忆的人物，未看清对方的片段不显示清晰模型。切换等级时恢复共同入口，不能沿用另一等级末尾的人物或地点。第三日的“回到当下”也必须明确恢复现实和高松灯。新增或删除转场时同步维护该文件，未知或失效标记会使编译失败。

标注文件含以下项目：

- `sequences` 为四十一段序列分别设定对白默认标签。
- `scenes` 按“序列编号::场景标题”覆盖默认标签，例如第一日共同试茶以温和为主，第三日争执以紧张为主。
- `nodes` 按稳定的正文节点编号覆盖单句标签。例如爱音提出下一次关门前先告知时转为迟疑，立希回答“好”时转为坚定；伏击前扣袖口仍温和，危险发生后转为惊讶与坚定。
- `directions` 指定节点的目标角色与标签，用于四日主要回忆和第三日清除片段进入时立希的身体反应。普通旁白不会自动让未知身份的角色出现。
- `choices` 为七处选择的十四个选项分别指定反馈角色与标签。拒绝立即原谅和愿意尝试原谅都让祥子倾听，不通过表情奖励其中一条路线。
- `guests` 明确三个场景的在场来客，补足从独立序列开头或回忆返回现实后的角色显示信息，保证选择后能看见对方反馈。

编译后的节点示例：

```json
"behavior": { "targetId": "taki", "tag": "think" }
```

选项中的 `behavior` 使用相同格式。对白默认指向该句说话者；旁白需要显式指定目标。新增目标或标签要同时扩展 `CharacterBehaviorCue` 的校验与离线编译器，避免误拼写被默默忽略。

标签修改保持正文、节点编号与剧情版本 `rana-four-days-20261019-v1`，不要求旧存档重新开始。这里没有新增存档字段。

2026 年 10 月 19 日的七项问题修复保留全部 1104 个节点编号及顺序、481 句角色对白和剧情版本。仅将一条制作转场正文改为“另一场雨夜的记忆。”，并保留它原来的节点编号。新交谈恢复原有的信任增加 8、压力减少 5；读档不重放奖励，也不向历史选择追补数值。已读回顾加入安全的时空和场景标题，继续只显示存档实际读过的正文。修复与验证记录见 `docs/review/霓虹茶舍_七项问题修复与验证记录_2026-10-19.md`。

## 玩家操作反馈

`Day1Bootstrap.OnCommandRequested` 只在 `flow.Dispatch` 接受操作并显示结果后调用 `CharacterBehaviorFeedback`，被拒绝的操作不会触发反馈。

| 操作 | 表现结果 |
| --- | --- |
| 观察旧物 | 立希思考 |
| 选择剧情选项 | 播放该选项明确标注的角色反馈 |
| 调茶 A 级 | 当前来客温和回应 |
| 调茶 B 级 | 当前来客思考 |
| 调茶 C 级 | 当前来客迟疑；不使用愤怒或羞辱作为评分反馈 |
| 保存手账 | 立希坚定回应 |
| 兼容旧版交谈或茶后选择 | 当前来客倾听 |

继续阅读和修改设置不会另外制造操作反馈。三种结局仍由玩家选择，营救条件沿用现有剧情状态。

## 播放、中断与恢复

同一角色的优先顺序是操作结果反馈、当前节点标注、旧版逐句标签、阶段默认表现。另一名在场角色可以同时保留当前台词的表演。

操作反馈最多持续 2.5 秒游戏时间，动作和表情仍由现有 Cubism 播放器执行。表情沿用角色的 `expressionHoldSeconds`，可能先恢复中性；反馈结束后恢复当前对白表现或待机。相同页面每帧刷新不会重复请求同一动作、表情。

继续到下一句、切换页面或角色、切换模型模式、打开菜单、禁用舞台或读档强制刷新时，当前反馈被取消。读档恢复当前位置的对白表现，但不会重放读档前的点击反馈。快速点击采用最新结果，取消较早的指令；不排队播放过期反应。

## 验证边界

自动化结果、环境和命令记录在 `Work/Live2DBehavior20261019/`，并由同目录的验证汇总记录通过和失败数量。实际 SDK 播放检查动作记录、表情请求与参数值，区别于仅检查标签存在。

无图形模式测试不能证明镜头构图、表情是否美观或全部台词与动作的艺术匹配度；这些仍需在 Unity 图形模式下逐场审看。未生成新模型、动作、表情、美术或配音。

## 代码入口

- `Assets/NeonTeahouse/Runtime/Content/CharacterBehaviorCue.cs` 定义标签和角色目标，校验无效值，并兼容 Unity 将缺省对象读为空对象的情况。
- `Assets/NeonTeahouse/Runtime/Content/FourDayNarrativeContent.cs` 读取节点和选项标注。
- `Assets/NeonTeahouse/Runtime/UI/CharacterModelProfile.cs` 保存每个模型的语义标签与实际资源映射。
- `Assets/NeonTeahouse/Runtime/UI/CharacterBehaviorFeedback.cs` 将已接受的操作及实际结果转换成表现指令。
- `Assets/NeonTeahouse/Runtime/UI/CharacterStagePresenter.Behavior.cs` 管理临时反馈、中断、恢复；`CharacterStagePresenter.cs` 把正文指令和操作反馈交给现有 `CubismCharacterPresenter`。
- `Assets/NeonTeahouse/Runtime/Day1Bootstrap.cs` 在操作成功且结果界面已显示后发出反馈。
