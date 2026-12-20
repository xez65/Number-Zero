# 2026-12-18（收官扩展）：CG / 过场画廊鉴赏只读回看与跨周目解锁持久化

在不改动 `CinematicCatalog.asset` 既有 `38` 个演出槽位与 `36` 个配音绑定、且不改动 `Day1Snapshot` 存档结构的前提下，为全量正式过场动画与事件插画补齐防剧透画廊鉴赏入口：

- **跨周目解锁记录（`GalleryUnlockStore`）**：新增 `Assets/NeonTeahouse/Runtime/Save/GalleryUnlockStore.cs`，在存档目录（遵守 `--neon-save-directory`）独立写入 `neon-teahouse-gallery-unlocks.json`，自动聚合当前存档 `unlockedCinematics` / `completedCinematics` 及历史周目触发过的正式演出编号；新游戏不再清空已收集记录。
- **双入口防剧透画廊界面（`FormalGalleryPage`）**：由 `NeonTeahouse.Editor.ProductionExtrasInstaller.Install` 装配 `FormalGalleryPage.prefab` 与 `FormalGalleryCard.prefab` 并接入 `FormalMainMenuPage.prefab`（`画廊鉴赏` 按钮）及 `FormalCampaignSummary.prefab`（四按钮之一）。支持 `全部`、`过场动画`、`事件插画` 筛选；未解锁条目隐藏真实标题与缩略图并禁用点击。
- **只读安全预览模式（`CinematicPlayer.GalleryPreview.cs`）**：已解锁视频与事件插画复用既有 `CinematicPlayer`（视频继续启用实时 AMD FidelityFX CAS 锐化与播控自动隐藏），预览期间隐藏 `保存进度` 按钮、将退出按钮改为 `返回画廊`、支持 `Esc` 关闭，且不触发 `Started` / `VideoFinished` / `BoundaryFinished` 等任何剧情流程事件或存档写入。
- **实测验收（2026-12-18，Windows 11，Unity `6000.5.8f1`）**：EditMode `FormalExtrasTests` 全部通过（全量 EditMode 常规用例 `1,324 / 1,324` 通过）；Direct3D 11 图形模式 PlayMode `FormalExtrasPlayModeTests` 与 `ProductionVideoPlaybackTests` 等 8 个套件 `37 / 37` 通过，实机验证 `film-epilogue-partner` 在画廊只读预览下开启 GPU CAS 锐化解码且不改动快照数据，并完成 `1920×1080` 画廊列表与视频预览截图视觉核验。

---

# 2026-12-17（正式版精修）：正文对齐、服设统一、全量动画过场与 36 句本地配音接入

在同日接入伙伴尾声 82 秒打戏过场视频的基础上，完成正式版全链路精修：当前正式目录 `Assets/NeonTeahouse/Cinematics/CinematicCatalog.asset` 共 `38` 个演出槽位，已全部绑定为 **`18` 支 `1920×1080` H.264/AAC 正式视频（覆盖全部 `19` 个视频/边界槽位，彻底消除旧版静图字幕占位）与 `19` 张正式静态 CG**；全部 **`36 / 36` 个独立节点对白配音槽位**亦已通过本地 GPT-SoVITS v4 合成、逐条人工听审校验并完成绑定。

1. **正文对齐、青玉吊坠伏笔与服设文字统一**：
   - 在 `Tools/narrative/revisions/relationship-day1-day2.json`、`relationship-day3-day4.json`、`relationship-finales.json` 修订 `32` 个叙事节点，并同步 `Assets/NeonTeahouse/Resources/Data/day-prose-overlay.json` 内 `2` 处手记文本：
     - 将 `epilogue.partner` 尾声（`006`、`008`、`014`、`018–022`、`027`、`031–033`）与 82 秒打戏过场画面对齐为战甲化灰、长剑折断、清醒的高松灯与小狐狸搀扶立希步入雨幕返回茶馆，清除旧稿“横抱昏迷”与“回茶馆再卸战甲”矛盾；
     - 在第二日与第四日 A 级回忆（`day2.post-tea.dcd29044d60a.1`、`day4.post-tea.64b06d297136.1`）埋入两处青玉吊坠伏笔；
     - 将全剧本及手记中全部 `23` 处“白袍 / 素白诊袍”统一改写为与立绘一致的唐风“青灰医袍 / 青灰外袍”，全正文零残留“白袍 / 诊袍 / 白大褂”，单条字符长度不超过 `80` 字。
   - 已同步重新编译 `Assets/NeonTeahouse/Data/four-day-narrative.json`（保持兼容版本 `rana-four-days-20261019-v1` 不变），刷新 `Assets/NeonTeahouse/Resources/NarrativeBackgroundMap.json`（含全部 `10` 处句中切图 UTF-16 偏移）、`Assets/NeonTeahouse/Cinematics/ProductionCG20261117/import-manifest.json`、`Assets/NeonTeahouse/Cinematics/cinematic-bindings.json` 与 `Tools/narrative/cinematic-boundaries.json`。
2. **正式版视觉去角标与服设统一**：
   - `film-01.mp4`（`77.000s`，`1920×1080`）：在不修改 `effects/mygo交谈模板1/` 源码前提下，通过独立入口重渲正式无角标版并复接 2026-12-06 同步中文字幕与三句日语配音，彻底移除左上角“制作预览 · 非正式成片”字样；
   - `film-04.mp4`（`26.411s`，`1920×1080`，共用于 `film-04` 与 `film-epilogue-fire`）：将片中高松灯全部 `7` 个动作立绘由旧白大褂重绘为与游戏正式立绘 `tomori-casual/fallback.png` 一致的唐风青灰外袍并锁定原面部五官像素，同时清除门边受助人图层 `recipient-s1-edge.png` 的深灰底块，重新合成并通过 Remotion 导出 Level 4.1 正式成片。
3. **9 处换日与尾声边界全部升级为渐入渐出动画过场视频**：
   - 为原先使用静态占位图的全部 `9` 处边界（`film-day2-transition`、`film-day3-transition`、`film-day4-transition`、`film-epilogue-sheltered`、`film-epilogue-fox`、`film-epilogue-ashes`，以及旧档兼容槽 `film-epilogue-transition`、`film-epilogue-rescued`、`film-epilogue-missing`）生成 `1920×1080` / `30 fps` / `6.6s–7.2s` / H.264 High Level 4.1 + 48 kHz 立体声环境音渐入渐出过场视频，并导出对应解码失败回退卡片 `Assets/NeonTeahouse/Cinematics/ProductionVideos20261129/TransitionCards/<编号>.png`（不再复用旧茶馆/后室静态占位图）；清单见 `Assets/NeonTeahouse/Cinematics/ProductionVideos20261129/import-manifest.json`，由 `NeonTeahouse.Editor.ProductionVideoInstaller.Install` 校验导入。
4. **36 / 36 独立对白配音本地生成与绑定**：
   - 复用 2026-12-06 已听审的 `6` 条过场同源日语对白干声，另通过本地 `Tools/GPT-SoVITS-v2pro-20250604`（v4 模型，覆盖立希、爱音、高松灯、素世、乐奈、祥子全部 6 位角色模型）合成其余 `30` 条日语对白，全部 `30` 条新生成音频均经逐条人工听审复核（发现并修正 `5` 处日语汉字多音字或吞音后全部复听通过），统一规范为 `48 kHz` 单声道 16-bit PCM WAV 存入 `Assets/NeonTeahouse/Cinematics/ProductionVoices20261217/`，清单与 SHA-256 见 `import-manifest.json`，由 `NeonTeahouse.Editor.ProductionVoiceInstaller.Install` 导入并绑定全部 `36 / 36` 槽位。
5. **实测验收记录（2026-12-17，Windows 11，Unity `6000.5.8f1`，Python `3.12`）**：
   - Python 叙事检查 `compile-four-day-narrative.py --check`、`build-cinematic-bindings.py --check`、`export-tagged-script.py --check`、`export-street-forum.py --check` 全部通过，`Tools/narrative` 单元测试 `19 / 19` 通过；
   - `NeonTeahouse.Editor.ProductionVideoInstaller.Install` 与 `NeonTeahouse.Editor.ProductionVoiceInstaller.Install` 均退出码 `0`、编译 `0` 错误 `0` 警告，绑定终态为 `totalCues=38`、`boundVideos=19`、`illustratedCues=19`、`voices=36`、`boundVoices=36`；
   - 全量 Unity EditMode 测试（`-assemblyNames NeonTeahouse.Tests.EditMode`）常规用例 `1,320 / 1,320` 通过（仅 2 项依赖外部 `DAY1_EVIDENCE_DIR` 的既有预置夹具未启用外部目录）；
   - 图形模式 PlayMode（Direct3D 11、`1920×1080`、不加 `-nographics`、独立存档目录）全部 6 个过场与配音核心测试类 `21 / 21` 通过，含 `BoundDialogueVoicesPlayAutomaticallyOnMatchingNarrativeNode` 自动对白配音实机验证及 `12` 个视频槽位 `1920×1080` 实时截帧视觉复核（`film-01` 无预览角标、`film-04` 与 `film-epilogue-fire` 为唐风青灰袍高松灯、换日与尾声边界播放动画渐入渐出卡片、`film-epilogue-partner` 保持锐利清晰且控件自动隐藏）。

---

# 2026-12-17（早期同日记录）：伙伴尾声 82 秒打戏 CG 接入、实时 GPU 锐化与播控自动隐藏

在 2026-12-06 八支过场视频基础上，新增第 `9` 支正式过场视频 `film-epilogue-partner.mp4`（绑定至 `film-epilogue-partner`，至此 `38` 演出槽中已绑定 **`10` 个视频槽位**、保留 `19` 张正式静态 CG，无源片的静图字幕降级边界减至 `9` 处）：

- **位置与占位清理（方案 B）**：将 `film-epilogue-partner` 从原先重复复述首句的 `epilogue.partner.001` 移至 **`epilogue.partner.006`**（茶馆后室穿甲绑扣出发 5 句后切入曲江地下火场的首句），彻底消除 `epilogue.partner.001` 的后室静图字幕占位屏，并避免片尾战甲化灰后正文倒回后室穿甲的时间倒流；解码失败回退静图同步改为 `bg-qujiang-cooling-fire`。
- **高锐度精压入库 + 实时 GPU 锐化（方案 1 加强）**：保留原 `315.16 MB` 母版 [final_master_v5_fullmix_1080p24.mp4](../../../../effects/打戏一/2D成片制作_Flow/12_v5_flow_seamless_cut/07_deliverables_v5/final_master_v5_fullmix_1080p24.mp4) 不动，入库 [film-epilogue-partner.mp4](ProductionVideos20261129/film-epilogue-partner.mp4) 采用边缘保护时间域去噪（`atadenoise`）+ 两遍 `11 Mbps` H.264 High Level 4.1（`deblock=-1,-1`、`-movflags +faststart`）+ 无损直拷原始 48kHz AAC 音轨，体积压缩至 **`115.80 MB`（-63.3%）**；同时在 `CinematicPlayer.cs` 为 `CinematicVideo` 挂载实时 **AMD FidelityFX CAS** UI 着色器（`Assets/NeonTeahouse/Resources/UI/CinematicVideoCAS.shader`，`_Sharpness = 0.45`），在 H.264 解码后实时恢复 2D 线稿与细节锐度，且对高对比字幕与纯白/纯黑冲击帧自动衰减防白边。
- **CG 播放时底栏 UI 按钮自动隐藏**：`CinematicPlayer.cs` 与 `FormalCinematicControls.cs` 在全屏视频起播约 `1.80s` 后随标题条一并平滑淡出底部三按钮（`保存进度` / `暂停` / `跳过动画`）并关闭射线遮挡，保证全屏无干扰观影；移动鼠标、点击画面、按方向键/`Esc`/`Tab` 或按空格暂停时自动唤出按钮，暂停期间常亮、恢复播放约 `1.0s` 或无操作 `2.0s` 后再次自动隐藏；静态 CG 与降级字幕模式保持常亮不变。

---

# 2026-12-06：八支过场视频接入与台词配音同步

当前正式目录 `Assets/NeonTeahouse/Cinematics/CinematicCatalog.asset` 共含 `38` 个演出位置（含 `19` 张已绑定正式静态插画 CG）与 `36` 个独立配音槽位；已在 `Assets/NeonTeahouse/Cinematics/ProductionVideos20261129/` 导入并校验 `8` 支 `1920×1080` H.264/AAC MP4 过场视频，绑定至 `9` 个过场演出槽位（清单与 SHA-256 见 `Assets/NeonTeahouse/Cinematics/ProductionVideos20261129/import-manifest.json`，安装入口为 `NeonTeahouse.Editor.ProductionVideoInstaller.Install`）：

- **已绑定视频的 9 个槽位**：
  - `film-01` → `film-01.mp4`（序章场景 2–3，`77.000s`，保留 4 页静图字幕降级与 4 张回退背景；画面左上角保留原样片“制作预览 · 非正式成片”角标）
  - `film-02-A` / `film-02-B` / `film-02-C` → `film-02-A.mp4`（`36.011s`）/ `film-02-B.mp4`（`14.016s`）/ `film-02-C.mp4`（`9.003s`）（第三日茶后 A/B/C 级分别绑定，互相独立）
  - `film-03-A` / `film-03-B` / `film-03-C` → `film-03-A.mp4`（`28.011s`）/ `film-03-B.mp4`（`12.011s`）/ `film-03-C.mp4`（`4.011s`）（第四日茶后 A/B/C 级分别绑定，互相独立）
  - `film-04` 与 `film-epilogue-fire` → 共享 `film-04.mp4`（`26.411s`，尾声共通动作片；保留各自回退插画与降级字幕）
- **2026-12-06 台词与日语配音同步**：与同日全剧本精修稿（`Tools/narrative/revisions/relationship-*.json` 编译产物 `Assets/NeonTeahouse/Data/four-day-narrative.json`）逐句核对后，对含有对白字幕的 `4` 支视频（`film-01` 3 句、`film-02-A` 爱音 1 句、`film-03-A` 3 句、`film-04` 3 句，共 10 句变动台词）重新合成并逐条听审日语配音、重做混音与口型/字幕重渲；无对白/字幕的 `film-02-B/C`、`film-03-B/C` 保持原片字节不变。
- **仍保持静图字幕降级的 10 个边界槽位**（当前无对应视频源片）：`film-day2-transition`、`film-day3-transition`、`film-day4-transition`、`film-epilogue-partner`、`film-epilogue-sheltered`、`film-epilogue-fox`、`film-epilogue-ashes`，以及旧存档兼容槽 `film-epilogue-transition`、`film-epilogue-rescued`、`film-epilogue-missing`。
- **实测证据**（2026-12-06，Windows 11，Unity `6000.5.8f1`，输出目录 `Work/VideoIntegration20261206/`）：`ProductionVideoInstaller.Install` 退出码 `0`（`videos=8, boundCues=9, illustratedCues=19`）；EditMode 关联套件 `69/69` 通过；图形模式（不加 `-nographics`，带独立存档目录 `--neon-save-directory`）PlayMode 关联套件 `30/30` 通过，全部 9 个视频槽位完成 1920×1080 实机解码截帧核验且无绿屏/黑屏。独立节点配音槽位（`voices=0/36`）仍待后续单独补配；本次未重新打包 Windows 独立玩家包或推送 GitHub Release。

---

# 2026-10-28：序章、换日与尾声过场边界

当前目录共 34 个演出位置与 36 个配音绑定，包含为旧存档保留的演出位置。新增的流程规则优先于下文 2026-10-21/24 的历史播放说明；正式视频和配音引用仍未填充。

| 稳定编号 | 实际位置 | 完成或跳过之后 |
| --- | --- | --- |
| `film-01` | 新游戏后，覆盖序章至立希写下第一日并等待傍晚 | 直接进入第一日敲门段落 `day1.opening.e66e7114c27a.1`；不重播旧序章、不替玩家选择旧序章的两处局部分支 |
| `film-day2-transition` | 后室继续第二日后、第二日首段对白前 | 保留第二日首段对白，完成日程只记录一次 |
| `film-day3-transition` | 后室继续第三日后、第三日首段对白前 | 保留第三日首段对白 |
| `film-day4-transition` | 后室继续第四日后、第四日首段对白前 | 保留第四日首段对白 |
| `film-epilogue-fire` | 新游戏四日流程结束后、曲江共通尾声开始前 | 保留共通正文，之后进入本次唯一尾声分支 |
| `film-epilogue-partner` | 回忆度与共情度都达到条件的尾声首段前 | 入口以后室背景降级；清醒返回茶馆的新CG待制作，不使用横抱昏迷的旧图 |
| `film-epilogue-sheltered` | 仅共情度达到条件的尾声首段前 | 入口以后室背景降级；背负营救新CG待制作，不使用战甲横抱旧图，不补入旧事争吵 |
| `film-epilogue-fox` | 仅回忆度达到条件的尾声首段前 | 保留救回狐狸分支正文；高松灯生死未明，无正式狐狸CG |
| `film-epilogue-ashes` | 两项都未达到条件的尾声首段前 | 保留焚毁及死亡分支正文，无正式死亡CG |
| `film-epilogue-transition` | 仅旧版存档的共通尾声开始前 | 保留旧共通正文及原有 `film-04` 动作槽 |
| `film-epilogue-rescued` | 仅旧版存档的获救尾声首段前 | 显示获救CG降级演出并保留全部分支对白 |
| `film-epilogue-missing` | 仅旧版存档的失联尾声首段前 | 显示失联CG降级演出并保留全部分支对白 |

这些位置使用 `boundaryMode=replace/transition`。`replace` 仅允许序章前缀，可跳过被动画取代的旧局部选择，绝不自动产生选项记录或选择奖励。其他正式选择不能被过场范围覆盖。新版先完成尾声，再按执念唯一确定立希去留，不通过最终选择菜单改变方向。`transition` 只在一段正文之前播放，不消费正文。

新版使用 `epilogue.fire` 与 `partner/sheltered/fox/ashes` 四分支；旧 `common/rescued/missing` 仅由已进入旧尾声的存档继续。新版四分支入口首句均在茶馆后室，使用 `teahouse-backroom-night` 降级；共通尾声首句在曲江雨中外围，使用 `bg-qujiang-rain-missing`，不提前展示冷却层起火，也不使用大明宫裂隙背景。伙伴清醒返回与低回忆高共情的便装背负营救新图均待制作。旧获救横抱昏迷图只保留在旧存档已批准的独立过渡中，不绑到新版两个获救分支。狐狸与死亡路线不会显示活着的高松灯。

目前缺少覆盖这些完整位置的正式成片，实际采用已交付背景与独立字幕自动播放的降级呈现，支持暂停、逐页继续、跳过与保存。它不是已完成的正式动画；`deliverables` 中已有 20 秒雨夜归店待审片段只覆盖进门前，不能绑定到完整序章并省去其余剧情。以后将完整 VideoClip 拖入相同 cue 的 `video` 即可替换降级呈现；视频解码失败回到降级呈现，仍可继续，不出现无出口的黑屏。

边界开始写入 `pendingCinematic`；自然完成或跳过时，完成标记与正文目的位置一起更新再保存。未完成的边界读档后从头播放，不将它误记为看完。`completedCinematics` 在这些位置表示该位置的呈现完成，包括当前字幕降级，不是正式 VideoClip 已制作或播放的证据。自动保存关闭时仍需使用“保存进度”。

旧香与静灯旧CG分别表现封存和店内迎客，与新版携证出发、离店不符，现保留原资产但停用其绑定，以 `bg-teahouse-dawn-shared` 暂代；新CG仍需制作。重装 `CinematicCatalogInstaller` 或 `ProductionCGInstaller` 不会把旧构图重新绑定。

可选配音文本失配或个别媒体范围无效时，运行时逐项过滤并记录警告，保留其他有效过场，避免无关配音让序章回到旧逐句演出。编辑器完整校验仍报告这些错误供修复。

边界源配置为 `Tools/narrative/cinematic-boundaries.json`，由 `build-cinematic-bindings.py` 一并导出，防止重新生成时丢失新位置与序章消费范围。新增测试为 `CinematicBoundaryTests`、`FourOutcomeCinematicTests` 和 `CinematicBoundaryPlaybackTests`；是否通过以本次实际 Unity 测试结果为准，本说明不预先声明测试通过。

---

# 动画、CG与配音素材接入

2026年10月22日开始首批素材生产，交付暂存于主工程`deliverables/霓虹茶舍_素材生产首批_20261022/`。用户已经确认爱音、立希的两份既有日语试音与声线可以使用；新增台词和其他角色试听分别检查。首批未自动写入本目录的素材引用，以下绑定步骤和视频结束后继续原对白的行为仍适用；制作来源与实际生成状态以该交付目录的记录为准。

2026年10月24日更新：`ProductionCG20261024/`已导入用户提供的完整图集v2，15个静态CG位置绑定主图，旧香结局另绑定1张保管旧信差分，共16张。获救使用图集清单指定的v3图，不采用保留在包内的旧喝茶候选。视频与独立配音引用当前仍为空；早期“所有媒体槽为空”的描述只适用于10月21日。

本次接入记录与剩余制作事项见 `docs/review/霓虹茶舍_正式CG接入与剩余素材清单_2026-10-24.md`。正式CG为1920×1080平面PNG，不是可编辑分层或原生4K图。

## 在Unity中绑定

1. 导入正式图片、视频和音频到本目录的自选子目录。保留原有素材文件和编号。
2. 图片在Inspector中设为Sprite（2D and UI），按正式插画选择合适过滤方式，不必沿用像素按钮的Point设置。优先使用16:9图，检查字幕区域、手部和脸。
3. 视频使用Unity导入的VideoClip，推荐1920×1080、H.264编码MP4，避免依赖外部网址或本机绝对路径。音轨使用独立AudioSource并跟随游戏音量。当前不提供Timeline轨道绑定。
4. 音频导入为AudioClip。独立配音建议WAV单声道干声，保存模型原生母版，交付48kHz版本。
5. 使用菜单 `Neon Teahouse > Cinematics > Open Catalog`，在对应 `cues` 中拖入 `illustration` 或 `video`，在 `voices` 中拖入 `audio`。同一位置可以同时绑定视频和静态回退图。
6. 使用 `Neon Teahouse > Cinematics > Validate Bindings` 核对剧情版本、位置范围、等级、尾声分支和配音文本。空槽允许存在，校验通过不等于正式素材已制作完毕或验收。
7. 从对应剧情实际游玩，核对素材与文字是否一致，再构建程序。正式目录通过现有PageArtCatalog引用进入正式场景，无需新建游戏场景。

## 播放行为

图片出现在配置的起止节点范围内，覆盖原立绘，叠加该节点原有的说话人和正文。继续对白仍逐句执行现有剧情命令。文本区支持滚动，避免长段落被裁掉。范围不能覆盖选择节点，离开范围后恢复原界面和选择。

获救新版按用户确认采用独立过渡画面：在接应段落前显示“营救之后 · 茶馆门前 / 战后归来”，此时不显示原喝茶对白。点击“继续剧情”只关闭画面，随后仍从原接应段落阅读，未改动正文或奖励。本次会话内重绘不重复打开；在此处重新载入会再次显示该画面，继续后仍保留同一段原文。没有增加CG鉴赏或通关重播。

旧香结局使用既有存档的 `letter_status`：`kept`显示保管差分，`waiting`显示开放可取回木格。`illustrationVariants`记录条件与Sprite，不写入第二套玩家选择。CG出现范围已经对齐窄檐照料、拥抱、封存纸件及清晨洗杯；后续场景不继续覆盖上一处插画。

视频在起始节点进入前播放，或者在有待播放记录的同一范围恢复。播放期间挡住普通剧情控件，提供暂停、跳过和保存进度。自然结束或跳过后都保留原对白，跳过不会越过选择或增加调茶分数。已完成或已跳过的视频不会在同一存档当前位置反复自动播。

第一版视频建议只包含动作、环境声与配乐。完整剧情台词继续在原节点显示，已绑定的独立配音在节点显示时播放。这样不要求视频先读完长对白；如后续决定把台词烘焙进视频，需要另做明确的字幕与剧情消费规则，不能直接删节点或把选择剪进视频。

VideoPlayer准备或播放失败时回到所配图片；没有图片则回到原文字。失败的视频不会被记为已完成；同一会话不反复重试失败视频，重新载入时可以再尝试。十二秒准备超时与播放长度之外的超时提供继续路径。

## 存档

`Day1Snapshot`末尾追加 `unlockedCinematics`、`completedCinematics`、`skippedCinematics` 与 `pendingCinematic`。进入播放时只记待播放，结束或跳过才记完成；错误不记完成。读档后待播放视频从短片开头重播并允许跳过，不保存视频帧位置。

自动保存开启时，进入与离开视频会保存精确剧情位置；关闭时遵循该设置，演出里的“保存进度”按钮可明确手动保存。没有保存就退出仍可能回到旧进度，不能声称自动保存关闭后也会持久化所有播放进度。旧档缺少这些字段时按空列表恢复。换日保留，新游戏清空。尚未增加CG鉴赏或视频回看入口。

## 编辑绑定

`cinematic-bindings.json`保存位置与台词检查信息，`CinematicCatalog.asset`保存Unity素材引用。菜单安装时按稳定编号保留现有图片、视频和音频，不应手工覆盖有素材引用的asset。

剧情改稿后先重新运行：

```powershell
python -X utf8 Tools/narrative/build-cinematic-prompts.py
python -X utf8 Tools/narrative/build-cinematic-bindings.py
```

再在Unity使用 `Neon Teahouse > Install Generated Page Art` 更新引用与校验。正文散列节点变化会导致旧绑定失配，安装会报错而非静默播错；变更前备份绑定asset，逐项核对移除或新增的编号。正式剧情版本发生变化时，也需按现有规则处理存档迁移。

本轮图集可重复导入：先运行 `python -X utf8 Tools/unity/import-production-cg.py`，再执行菜单 `Neon Teahouse > Cinematics > Install Production CG 20261024`。前者只复制清单选中的16张图片并检查原图SHA256和尺寸，遇到已有不同图片会停止；后者设置Sprite导入参数并绑定目录。不会执行压缩包中的制作脚本。普通目录重装会保留同编号媒体及同条件的差分引用。

提示词文件在 `docs/narrative/过场与CG素材提示词_20261021/`。当前共23个演出位置、36个配音节点绑定，配音对应34句文本。等级版本、分离走廊与裂隙设施、获救与失联必须绑定各自素材，不把A级全图模糊后用于低等级，也不在失联版确认死亡。

测试用 `Assets/NeonTeahouse/Tests/Fixtures/cinematic-playback-test.mp4`仅为两秒单色无声视频。测试CG为运行时生成的单色纹理，测试音频为空白短音频；这些均不作为正式演出，不写入正式素材目录或绑定asset。
