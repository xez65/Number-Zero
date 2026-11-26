# 视频驱动复现框架

这组脚本把用户提供的《VA-11 HALL-A》实机视频中可观察到的框架整理成独立 Unity 组件。它使用视频测得的 1920×1080 坐标作为默认参考，不声称恢复原作源码、隐藏状态或未录制的规则。

## 组件

- `ReconstructionLayout.cs`：Canvas 缩放和九个区域的参考坐标。`EnsureRegion` 会在 `layoutRoot` 下创建透明占位区域，方便先验证排版。
- `ReconstructionBusinessFlow.cs`：卧室、手机、酒吧、配方书、调制、对白、交付和总结的状态转移；5 种原料、冰、陈化、20 单位上限和视频清楚显示的 Fringe Weaver 示例配方。
- `ReconstructionPhone.cs`：手机首页、消息、便笺、配方书和音乐页的可复现导航状态。
- `ReconstructionMusicSystem.cs`：双 `AudioSource` 交叉淡化、暂停、恢复、音量和稳定曲目编号。
- `ReconstructionMusicTimeline.cs`：从全片音频响度与频谱统计得到的 17 个转场候选点；候选点只用于测试调度，不代表已经识别曲名或原作触发条件。
- `ReconstructionFramework.cs`：总控入口，可挂到独立 GameObject 上，连接布局、营业状态、手机和音乐。

## 最小接入

1. 新建一个 GameObject，添加 `ReconstructionFramework`。
2. 设置 `canvas` 和 `layoutRoot`。`layoutRoot` 可以是 Canvas 下的空 `RectTransform`。
3. 点击或脚本调用 `ApplyReferenceLayout()`，生成九个透明布局区域。
4. 在 `ReconstructionBusinessController` 的 `recipes` 中补充自己的订单；为空时会载入视频中读到的 Fringe Weaver 示例。
5. 在 `ReconstructionMusicSystem` 的 `cues` 中填入实际 `AudioClip` 和稳定的 `id`，再按 `bedroom`、`bar` 等编号调用 `Play`。

该组件没有写入 `Day1Flow`、`Day1View` 或正式场景，避免把视频推断直接变成现行《霓虹茶舍》剧情规则。要接入正式页面，应由现有 `Day1Bootstrap` 或页面控制器订阅 `PhaseChanged`、`Served` 和手机状态，并把存档策略明确接到现有 `Day1Snapshot`；当前这一步尚未执行。

## 验证

`Assets/NeonTeahouse/Tests/EditMode/ReconstructionFrameworkTests.cs` 覆盖布局、状态转移、配方匹配、容量限制、手机导航、音乐编号和 17 个音频候选点。2026-10-26 使用 Unity 6000.5.8f1 执行 `ReconstructionFrameworkTests`，8 项通过、0 项失败、0 项跳过。结果文件保存在工作区 `Work/VideoAssessment/BV1cJQ1BZEn1/full-analysis/reconstruction-editmode-results-v5.xml`。

视频证据位于工作区 `Work/VideoAssessment/BV1cJQ1BZEn1/full-analysis/`，其中 `frame-stats.csv` 记录 66,358 帧，`layout-reference.json` 记录区域坐标，`music-transition-candidates.json` 记录音频候选点。
