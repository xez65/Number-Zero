# 五项工具的 Unity 试用

打开本目录的 `UguiToolTrial.unity`，按 Play。它在运行时用正式素材和正文创建两个试用页面，未改正式场景的游戏流程，不读写玩家进度。

- **茶舍对白**：TMPEffects 逐字显示真实中文。点击“显示全文”先补全；再次点击换下一段。空格同样可用。“最长对白”显示真实 91 字样本。
- **街巷论坛**：Macaca 控制页面淡入淡出，切换中阻止页面操作。滚动左列或用“滚至末尾／回到顶部”，LoopScrollRect 实际复用单元；点击真实帖子，在右侧滚动阅读正文及回复。
- **继续按钮**：PrimeTween 执行压下后的缩放恢复，禁用泡茶按钮保留真实 disabled 状态。
- **论坛页底部**：Auto9Slicer 对正式按钮副本的九宫格结果与原图直接拉伸并排对照。

需要重建时执行编辑器菜单 `Neon Teahouse > Tool Trials > Open Five Tool Trial`。`Editor/AutoSliceTrialBuilder.Generate()` 实际调用包，只写入本目录 Generated，不覆盖正式 PNG。

Windows 试用程序和截图、动态预览位于 `Work/UGUIToolTrial20261026/`。详细安装、兼容修复和验证边界见 `docs/review/五项UGUI工具接入试用_2026-10-26.md`。Macaca 采用组件生命周期与过渡，未迁移完整可视化页面资产。角色为审核立绘的静态显示，未新增模型动作。
