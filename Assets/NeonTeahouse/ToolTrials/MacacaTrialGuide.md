# Macaca 试用适配组件

`MacacaTrialPresenter` 继承真实包中的 `ViewControllerBase`，复用其 `MicroCoroutine` 调度。两个页面根节点均装配真实 `ViewElement` 与 `CanvasGroupAlpha` 过渡，切换调用包的 `OnShow(manual:true)` 和 `OnLeave(NeedPool:false)`；离场时禁用而不销毁试用页。淡入为 0.22 秒、淡出为 0.18 秒。

主场景完整构建两页 UI 后，在持续激活的宿主上添加组件并调用：

```csharp
var presenter = host.AddComponent<MacacaTrialPresenter>();
presenter.Configure(dialogueRoot, forumRoot);
dialogueButton.onClick.AddListener(presenter.ShowDialogue);
forumButton.onClick.AddListener(presenter.ShowForum);
```

页面根节点需有 `RectTransform`，并放在持续激活的父节点中。初始化会在同一帧内触发一次页面的 `Awake`，随后交由 Macaca 负责显隐；先完成子树构建，避免包缓存尚不存在的图形元素。不要把组件挂在它会隐藏的任一页面上。

`CurrentPageIndex` 为 0（对白）或 1（论坛），`IsSwitching` 表示切换中。`BeforeShowCount`、`StartShowCount`、`BeforeLeaveCount`、`StartLeaveCount` 由包实际触发的 `IViewElementLifeCycle` 累加，`CompletedTransitions` 为完成次数，`RecoveredTransitions` 应为 0；后者非零代表超时恢复，不能报告为正常通过。通过 `PageReady` 可获取页面已可交互时机。

切换期间两页阻止输入，完成后仅当前页面可交互；重复请求保留最后目标。上层菜单按钮应位于两页外。该适配仅试用 ViewElement 生命周期与过渡，未装配完整可视化 `ViewController` 页面数据资产，也未迁移正式 `Day1View`、业务状态和存档。

实际采用的包源码为 `Packages/com.macacagames.viewsystem/Runtime/Components/ViewElement.cs` 和 `Runtime/ViewController/ViewControllerBase.cs`。本组件使用包自有时间设置，不改全局时间缩放；正式暂停菜单迁移前仍需独立确认非缩放时间契约。

## Unity 6000.5 兼容修复

首次 Unity 实际编译发现 Macaca Utility 的旧 `GetInstanceID()` 在 Unity 6000.5 被标为禁止使用的旧 API，错误为 CS0619。两个嵌入包统一调用新增 `MacacaGames.MacacaObjectIdentity.InstanceId(Object)`，当前 Unity 分支使用 `EntityId.ToULong(value.GetEntityId())` 的低 32 位保持已有 `int` 字典与池键格式，较旧 Unity 保留原 API。此做法沿用本工程 `Packages/com.farlocus.locus/Editor/LocusObjectIdentity.cs` 的兼容策略，键仅限当前会话，不作为持久化 ID。

修改覆盖 Utility 的 `ObjectPoolManager`、`nObjectPool`、`PaletteControl`，以及 ViewSystem 的 `ViewElement`、`ViewElementRuntimePool`、`ViewRuntimeOverride`、`ViewElementRequestedPool`、`ViewStateBehaviour`、`ViewController`、编辑器 `ViewSystemObjectGraphDiagnostics`。编辑器 `ViewSystemVisualEditor.OnOpenAsset` 在 Unity 6000.5+ 改用 `EditorUtility.EntityIdToObject`，旧分支仍用 `InstanceIDToObject`。实例标识的反向转换沿用本机 Unity XML 明确记载的 `int` 到 `EntityId` 隐式转换。

本修复未改变池回收、页面业务或素材内容，也未处理其他包的报错。父任务需再次实际编译确认；仅静态替换不计为构建通过。

第三次实际编译进一步发现 Macaca 编辑器使用的非泛型 `TreeView`、`TreeViewItem`、`TreeViewState` 在 Unity 6000.5 被标为 CS0619。`HierarchyTreeView`、`ComponentTreeView`、`OverridePropertyDrawer`、`OverridePopupWindow` 已在当前 Unity 分支通过 using 别名改用对应 `<int>` 类型，旧 Unity 分支不变。此处节点 ID 是库生成的逻辑编号，继续使用 `int`，不将节点编号误改成 Unity 对象标识。
