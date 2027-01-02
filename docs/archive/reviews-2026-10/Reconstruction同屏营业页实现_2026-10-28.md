# Reconstruction 同屏营业页实现

日期：2026-10-28。工程：`.worktrees/neon-teahouse-unity-day1`，Unity 6000.5.8f1，Windows，Direct3D 11。

## 已实现内容

正式页面仍由 `Day1Flow`、`Day1View` 和现有存档服务负责；`Runtime/Reconstruction` 的参考代码没有另起一套剧情状态。正式营业页采用人物、对白和茶台同屏的参考组织方式：左侧角色与对白，右侧茶台，底部操作；观察、交谈完成后才能开始制作，调茶时对白停留，奉茶后由正式茶规则生成反馈。

新增 `Runtime/UI/Day1View.ServiceWorkspace.cs` 与 `Runtime/UI/Day1View.TeaPreparation.cs`。茶台在观察、交谈、调茶和茶后反馈期间保留同屏布局；回忆、尾声和需要完整画面的过场继续使用原有全宽演出。茶台根区域按 1920×1080 设计坐标为 `1060,160,800×650`，角色区域为 `48,206,980×564`，长中文对白保留独立阅读和继续按钮区域。

新增 `Runtime/Tea/TeaPreparationSession.cs`，提供可序列化的临时备茶状态：`Preparing → WaterAdded → Lidded → Steeping → Ready → Served`。玩家拖动茶叶进入茶盏，辅料沿用正式选择；水温使用滑条。加水后茶叶、水温和清空操作锁定，盖盖子后点击浸泡，进度条用约 4 秒短动画表现，按回车或“出汤”进入 `Ready`，再点击奉茶才调用 `Day1Flow.Brew`。进度位置映射到正式规则的 30–90 秒浸泡值，走满不自动提交。隐藏的回忆度、共情度和执念值只在奉茶成功的正式流程中变化。

`Day1Snapshot.teaPreparation` 以追加字段保存临时状态；旧存档缺少该字段时按空对象迁移，版本0带有实际数据则拒绝载入。`Day1SavePolicy` 对不可逆步骤保存，对每帧进度更新不重复写盘。`Day1View.TeaWorkspaceDrag.cs` 只负责拖动预览，茶底、辅料、温度和奉茶的合法性仍由 Flow/TeaEvaluator 判断。

## 验证结果

| 检查 | 结果 |
| --- | --- |
| `TeaPreparationSessionTests`、`TeaPreparationFlowTests` | 43 通过，0 失败，0 跳过 |
| 同屏相关 `Day1ViewTests` 与 `CharacterStageRoutingTests` | 42 通过，0 失败，0 跳过 |
| 本轮相关 EditMode 合计 | 254 通过，0 失败，0 跳过 |
| `TeaWorkspaceIntegrationTests` | 2 通过，0 失败，0 跳过；真实拖放、错误落点、加水锁定、盖盖子、浸泡、出汤、奉茶和三视口截图 |
| Windows 构建 | 成功，0 警告，0 错误，976,067,194 字节 |
| 正常 Windows Player | 1280×720，菜单→序章→第一日营业→观察特写，前台窗口和 Direct3D 11 核对通过，无运行时错误 |

实机截图和结果位于 `Work/ServiceWorkspace20261028/player-review/`；构建入口位于 `https://github.com/xez65/-/releases/download/windows-20261029/NeonTeahouse-Windows-x64-20261029.zip`。本轮没有进行完整四日的人工 Windows 游玩，也没有引入参考视频中的酒类配方、价格、经济系统或绝对音乐时间点。

## 可审阅的改造边界

茶台是正式 UGUI 临时状态的呈现层；正式剧情、反馈、隐藏数值、过场、Live2D 和存档身份继续沿用已有入口。完整正式影片、四路专用 CG 和配音素材仍按原媒体清单独立接入，不因本次页面改造而被标为已完成。
