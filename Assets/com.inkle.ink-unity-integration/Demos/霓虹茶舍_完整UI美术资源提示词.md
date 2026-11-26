# 《霓虹茶舍》Demo 完整 UI 美术资源提示词

## 1. 文档用途

本文档为《霓虹茶舍》HTML Demo 和后续 Unity 版本准备一套可批量生产的 UI、背景和配套视觉资源提示词。

目标不是复制任何现有游戏的具体界面，而是借鉴叙事类酒吧/茶舍游戏的高层信息节奏：

```text
场景与角色
→ 角色状态
→ 当前对话
→ 玩家动作
→ 调茶制作
→ 反馈结果
→ 手账 / 茶柜 / 床
→ 下一日
```

当前文档遵循上下文中最新确定的视觉方向：

> **中式未来城市 + 夜雨水巷 + 赛博朋克茶舍 + 青蓝、暖金、绯红霓虹 + 原创玻璃质感 UI。**

此前 `UI美术风格与提示词.md` 中的胡桃木、宣纸和古典金边属于另一套传统茶楼风格。本套资源用于当前《霓虹茶舍》Demo 时，不要把两种风格混合到同一批素材中。

---

## 2. 目标资源清单

建议按照以下目录和文件名生成。文件名只是项目建议名，不需要让 AI 生成到图片中。

| 编号 | 建议文件 | 类型 | 推荐尺寸 | 用途 |
|---|---|---|---:|---|
| BG-01 | `assets/background/neon-city-panorama` | 背景 | 1920×1080 | 主场景：中式未来城市、水巷、桥、远景楼阁 |
| BG-02 | `assets/background/neon-teahouse-interior` | 背景 | 1920×1080 | 茶舍营业场景、角色对话背景 |
| BG-03 | `assets/background/teahouse-backroom-night` | 背景 | 1920×1080 | 打烊后的后室、手账、茶柜、床系统 |
| BG-04 | `assets/background/atmosphere-overlay` | 叠加层 | 1920×1080 | 雨丝、雾气、光晕、水面反光，可独立透明导出 |
| CH-01 | `assets/character/chun-neon` | 配套立绘 | 1000×1500 | 椿的透明立绘 |
| CH-02 | `assets/character/chun-avatar` | 头像 | 512×512 | 状态栏、对话栏、消息提示 |
| UI-01 | `assets/ui/neon-glass-panel` | 面板框 | 1000×600 | 通用半透明玻璃面板 |
| UI-02 | `assets/ui/neon-scene-frame` | 场景框 | 1920×1080 | 场景区域边框 |
| UI-03 | `assets/ui/neon-action-button` | 按钮 | 500×120 | 观察、交谈、调茶、确认等动作 |
| UI-04 | `assets/ui/neon-dialogue-option` | 按钮 | 700×110 | 对话选项 |
| UI-05 | `assets/ui/neon-slider-track` | 滑块轨道 | 1000×44 | 水温、冲泡时长 |
| UI-06 | `assets/ui/neon-slider-thumb` | 滑块滑块 | 80×80 | 水温、冲泡时长控制点 |
| UI-07 | `assets/ui/neon-status-bar` | 状态条 | 600×56 | 信任、压力、怀旧等状态 |
| UI-08 | `assets/ui/neon-topbar` | 顶栏 | 1600×100 | 标题、Day、保存、重置 |
| UI-09 | `assets/ui/neon-dialogue-box` | 对话框 | 1200×280 | 角色对白和当前叙事文本 |
| UI-10 | `assets/ui/neon-workshop-panel` | 调茶面板 | 1200×700 | 茶底、辅料、水温、时间选择 |
| UI-11 | `assets/ui/neon-feedback-card` | 反馈面板 | 1000×520 | 冲泡后的情绪反馈 |
| UI-12 | `assets/ui/neon-backroom-panel` | 后室面板 | 1400×800 | 手账、茶柜、床三个交互点 |
| UI-13 | `assets/ui/neon-journal-page` | 手账页面 | 1200×800 | 每日记录和历史归档 |
| UI-14 | `assets/ui/neon-cabinet-page` | 茶柜页面 | 1200×800 | 配方卡片和效果展示 |
| UI-15 | `assets/ui/neon-recipe-card` | 配方卡 | 520×300 | 桂花乌龙等配方展示 |
| UI-16 | `assets/ui/neon-hotspot-card` | 交互卡 | 420×180 | 手账、茶柜、床 |
| UI-17 | `assets/ui/neon-day-chip` | 日期标签 | 180×70 | DAY 1、DAY 2 |
| UI-18 | `assets/ui/neon-modal` | 弹窗 | 900×500 | 睡觉确认、重置确认、提示信息 |
| UI-19 | `assets/ui/neon-scrollbar` | 滚动条 | 24×400 | 手账归档、配方列表 |
| FX-01 | `assets/fx/neon-rain` | 特效 | 1920×1080 | 雨夜循环叠加层 |
| FX-02 | `assets/fx/tea-steam` | 特效 | 512×512 | 茶杯蒸汽、冲泡反馈 |
| ICON-01 | `assets/icons/tea-icons` | 图标组 | 256×256 | 茶底图标 |
| ICON-02 | `assets/icons/addon-icons` | 图标组 | 256×256 | 蜂蜜、桂花、薄荷、陈皮等辅料 |
| ICON-03 | `assets/icons/action-icons` | 图标组 | 128×128 | 观察、交谈、调茶、确认 |
| ICON-04 | `assets/icons/room-icons` | 图标组 | 160×160 | 手账、茶柜、床 |
| ICON-05 | `assets/icons/emotion-icons` | 图标组 | 128×128 | 信任、压力、怀旧、平静、温暖 |
| ICON-06 | `assets/icons/navigation-icons` | 图标组 | 96×96 | 返回、关闭、左右翻页、展开 |

---

## 3. 使用方法

每一个资源的最终提示词由四部分拼接：

```text
MASTER STYLE
+ ASSET PROMPT
+ TECHNICAL SUFFIX
+ NEGATIVE PROMPT
```

AI 生成器更容易理解英文提示词，因此下面的可复制提示词以英文为主；中文说明用于确定内容和检查结果。

### 3.1 生成顺序

1. 先生成 `STYLE-00` 风格母版。
2. 再生成主背景 `BG-01` 和通用面板 `UI-01`。
3. 使用母版图作为参考图，批量生成按钮、状态条、滑块和卡片。
4. 最后生成图标和状态变体。
5. 所有中文标题、按钮文字、Day 数字和配方名称在 Unity 或 HTML 中后期添加。

不要让 AI 直接生成中文文字，否则容易出现乱码、错字或不一致字形。

---

# 4. 全局风格锁定词

## 4.1 MASTER STYLE 中文版

```text
中式未来城市，赛博朋克茶舍，夜雨水巷，飞檐、重檐、牌楼、楼阁、拱桥，传统建筑与未来霓虹共存，两侧建筑形成框景，中央具有纵深感，深墨蓝和青灰蓝夜景，青蓝霓虹边缘光，暖金橙色窗光，少量绯红和橙红灯笼作为视觉强调，水面倒影，雾化空气透视，细密建筑线条，插画式轮廓，低饱和暗色背景，高亮局部光源，电影感宽幅构图，原创 2D 游戏美术，克制而高级，适合叙事游戏，清晰的视觉层级
```

## 4.2 MASTER STYLE 英文版

```text
original cyberpunk Chinese tea house game art, futuristic Chinese water-town city, rainy night canal, layered roofs, upturned eaves, pavilions, arch bridges, traditional architecture fused with restrained neon technology, strong central depth, side buildings forming a cinematic frame, deep ink navy and blue-gray night palette, cyan and teal neon rim light, warm amber window light, restrained crimson and orange-red lantern accents, wet water reflections, misty atmospheric perspective, intricate architectural linework, illustrated contours, low-saturation dark environment with concentrated luminous highlights, cinematic widescreen composition, premium original 2D narrative game art, calm but mysterious atmosphere, clear visual hierarchy
```

## 4.3 UI 专用风格锁定词

```text
dark translucent smoked glass interface, thin luminous cyan border, warm antique-gold accent line, restrained crimson highlight, subtle Chinese geometric motifs, abstract key-fret pattern, simplified cloud and tea-leaf symbols, elegant asymmetric corner details, soft bloom, controlled neon glow, readable negative space, premium narrative game UI, crisp 2D asset, no excessive decoration
```

## 4.4 图标专用风格锁定词

```text
cohesive 2D game icon set, simplified Chinese cyberpunk tea-house motifs, bold readable silhouette, limited color palette, cyan teal amber and crimson accents, dark navy inner shadow, clean vector-like contour, subtle neon rim light, consistent line weight, consistent perspective, consistent scale, transparent background
```

---

# 5. 推荐色板

| 色彩角色 | HEX | 用法 |
|---|---|---|
| 夜景主色 | `#071523` | 背景最深处、面板底色 |
| 青灰蓝 | `#153D4E` | 建筑、玻璃和雾气 |
| 深海蓝 | `#050A16` | 场景剪影、对话区底色 |
| 青蓝霓虹 | `#61D8D4` | 边框、状态、选中和交互高亮 |
| 亮青色 | `#8DE7E2` | 小范围高光、雨丝、文字强调 |
| 暖金橙 | `#E7B76D` | 标题线、日期、关键按钮边缘 |
| 琥珀光 | `#FFB94F` | 窗光、灯笼、正向反馈 |
| 绯红 | `#E85370` | 危险、压力、Hover、情绪转折 |
| 暗玫红 | `#6E2558` | 绯红渐变阴影 |
| 雾青灰 | `#93E5DF` | 远景雾气、水面反光 |
| 文字主色 | `#E8E2D7` | 对话正文、说明文字 |
| 文字次色 | `#9FB4B7` | 辅助说明、不可用状态 |

### 配色比例

```text
深色背景与透明面板：约 70%
青蓝和青绿色光：约 15%
暖金和橙色：约 10%
绯红：约 5%，只用于状态变化和关键强调
```

不要让整张图被霓虹光填满。霓虹必须集中在轮廓、交互对象和局部光源上。

---

# 6. 通用技术后缀与负面提示词

## 6.1 UI 技术后缀

```text
front view, straight-on composition, centered asset, transparent background outside the asset, clean complete edges, isolated UI element, large uncluttered content-safe area, no embedded text, no Chinese characters, no random letters, no logo, no watermark, no extra controls, no cropped corners, crisp readable silhouette, suitable for Unity UI, consistent proportions, high resolution
```

## 6.2 背景技术后缀

```text
1920x1080 widescreen game background, no interface overlay, no text, no logo, no watermark, no characters in the foreground, leave calm low-detail negative space for UI and dialogue, complete composition, cinematic depth, high resolution, original environment design
```

## 6.3 通用 UI 负面提示词

```text
modern corporate dashboard, sci-fi spaceship HUD, holographic military interface, glassmorphism web design, white clean mobile app, bright blue futuristic panel, excessive cyberpunk clutter, random Chinese text, fake characters, random letters, logo, watermark, brand mark, extra buttons, extra panels, complex center decoration, unreadable typography, perspective distortion, cropped edges, broken symmetry, low resolution, noisy texture, oversaturated colors, excessive bloom, photorealistic screenshot, copied game interface
```

## 6.4 背景负面提示词

```text
western medieval architecture, generic Tokyo street, modern skyscraper city with no Chinese elements, daylight, flat empty sky, excessive fog hiding the architecture, blown-out neon, unreadable signs, visible text, logos, watermarks, foreground UI, character close-up, random vehicles, cluttered composition, low-detail buildings, photorealistic advertisement, copied reference image
```

## 6.5 图标负面提示词

```text
photorealistic object, complex background, multiple unrelated objects, tiny unreadable details, inconsistent perspective, inconsistent line weight, text, labels, letters, logo, watermark, drop shadow detached from object, cropped object, dull silhouette, excessive glow, noisy texture, realistic interface screenshot
```

---

# 7. 风格母版提示词

## STYLE-00：UI 风格母版板

用途：先生成一张风格参考板，后续所有 UI 资源使用同一张图作为参考。

```text
an original visual style sheet for a cyberpunk Chinese tea house narrative game UI, showing a cohesive collection of empty interface components: one translucent glass panel, one long action button, one dialogue box, one status bar, one slider, one recipe card, one day badge, and a small set of abstract tea and cloud motifs, dark smoked glass, thin cyan neon lines, warm antique-gold accents, restrained crimson highlights, subtle Chinese geometric patterns, asymmetric but balanced corner details, controlled bloom, generous negative space, no text anywhere, no logos, no watermark, front-facing 2D game UI asset sheet, consistent proportions and lighting
```

检查要求：

- 所有组件是否属于同一套材质和光照。
- 青蓝、暖金、绯红是否保持比例克制。
- 中央区域是否足够空，可以放文字。
- 装饰是否集中于边缘、角落和端点。
- 是否没有生成乱码和多余按钮。

---

# 8. 背景资源提示词

## BG-01：中式赛博城市全景

```text
an original cinematic widescreen game background of a futuristic Chinese water-town city at night, a narrow canal leading toward a distant neon skyline, traditional pavilions and layered upturned roofs framing both sides, an elegant arch bridge in the middle distance, wet water reflecting cyan, amber and restrained crimson lights, distant towers softened by mist, warm windows behind dark architectural silhouettes, a few orange-red lanterns, fine illustrated roof and balcony linework, strong central perspective, quiet rainy atmosphere, leave the lower central area dark and low-detail for a dialogue and character overlay, no interface, no text, no logo, no watermark
```

## BG-02：茶舍营业场景

```text
an original cyberpunk Chinese tea house interior at night, a cozy narrow tea counter beside a rain-streaked canal window, layered wooden eaves and dark architectural beams, ceramic teaware, a small glowing tea kettle, cyan neon reflections on wet surfaces, warm amber light from paper-like lamps, restrained crimson accents, deep navy shadows, elegant Chinese geometric details, illustrated 2D narrative game background, leave a clear area on the left for a character and a dark calm lower area for dialogue UI, no text, no logo, no watermark, no foreground interface
```

## BG-03：打烊后的茶舍后室

```text
an original after-hours backroom of a cyberpunk Chinese tea house, quiet private room after closing, a tea table with a few cups and a steaming kettle, a tall tea cabinet with softly glowing shelves, a simple resting bed near a window, rain and distant neon Chinese water-town lights outside, dark ink-blue room, cyan edge light, warm amber practical light, subtle crimson reflected glow, intimate low-pressure atmosphere, clear visual separation between the tea table, tea cabinet and bed for three point-and-click interaction hotspots, wide 2D game background, no text, no interface, no logo, no watermark
```

## BG-04：远景低信息背景

```text
an atmospheric low-detail background plate for a cyberpunk Chinese tea house game, distant layered roofs, misty water-town skyline, soft moonlight, cyan haze, warm amber window clusters and sparse crimson lanterns, dark negative space across the lower half for readable interface panels, delicate illustrated contours, calm cinematic night, no foreground objects, no text, no logo, no watermark, designed to sit behind translucent UI
```

## BG-05：场景框景边缘图

```text
a wide decorative environment border for an original cyberpunk Chinese tea house game, dark transparent edges with traditional roof silhouettes and abstract cloud motifs on the left and right, thin cyan neon contour, small warm-gold and crimson signal lights, center completely transparent and empty, symmetrical widescreen frame, isolated asset, no text, no logo, no watermark
```

## BG-06：雨、雾与水面叠加层

```text
a set of separate transparent atmospheric overlays for a cyberpunk Chinese water-town game: fine diagonal rain streaks, soft cyan mist, tiny warm reflections, subtle ripples and broken neon reflections on water, sparse composition, no solid background, no buildings, no text, no logo, no watermark, clean layer-friendly 2D visual effect assets
```

---

# 9. 角色配套资源提示词

角色立绘不是 UI 本体，但当前 Demo 需要与 UI 共用同一套视觉语言。

## CH-01：椿的透明立绘

```text
an original full-body character portrait of Chun, a quiet young woman working in a futuristic Chinese tea house, elegant contemporary Chinese-inspired clothing with subtle tech details, dark hair with a restrained crimson reflection, calm observant expression, muted plum and deep navy clothing, cyan and warm amber rim lighting, soft crimson edge light, painterly 2D narrative game illustration, centered full body, isolated transparent background, readable silhouette, no props covering the face, no text, no logo, no watermark
```

## CH-02：椿的头像

```text
a square portrait icon of a quiet young woman from an original cyberpunk Chinese tea house narrative game, calm thoughtful expression, dark hair, muted plum and navy clothing, cyan and amber rim light, deep navy circular or softly geometric frame, clean readable face at small size, centered, transparent background outside the frame, no text, no logo, no watermark
```

## CH-03：椿的情绪状态组

```text
a consistent three-state character portrait sheet for the same young woman in a cyberpunk Chinese tea house game: neutral and guarded, quietly relieved, and emotionally unsettled, identical face proportions, hair, clothing and lighting direction, only expression and subtle accent glow change, three separate evenly spaced portraits, transparent background, no text, no logo, no watermark
```

---

# 10. 通用面板和框架提示词

## UI-01：通用霓虹玻璃面板

```text
an empty rectangular game UI panel for an original cyberpunk Chinese tea house narrative game, dark translucent smoked glass interior with a subtle blue-green tint, thin luminous cyan outer line, warm antique-gold secondary accent at selected corners, restrained crimson indicator points, elegant abstract Chinese key-fret and tea-leaf motifs only near the border, soft controlled bloom, slightly asymmetric corner geometry, large completely empty center for readable text, front view, isolated transparent background, no text, no logo, no watermark, no extra controls
```

## UI-02：主场景边框

```text
a wide empty scene frame for an original cyberpunk Chinese tea house game, transparent center, dark navy structural corners inspired by layered Chinese roof eaves, thin cyan and teal neon contour, small warm-gold corner joints, tiny crimson signal lights, clean complete rectangular edges, cinematic widescreen ratio, front view, isolated transparent background, no text, no logo, no watermark
```

## UI-03：顶部信息栏

```text
a long horizontal top information bar for an original cyberpunk Chinese tea house narrative game, dark translucent navy glass, thin cyan top edge, warm-gold divider line, subtle Chinese geometric corner marks, empty zones reserved for game title, day number, save and reset controls, readable low-height composition, front view, isolated transparent background, no text, no icons, no logo, no watermark
```

## UI-04：角色状态卡

```text
a compact empty status card for a cyberpunk Chinese tea house narrative game, dark smoked glass panel with a cyan upper edge, a reserved circular avatar area on the left, three clean horizontal status-bar slots on the right, subtle tea-leaf and cloud line motifs, calm technical elegance, clear negative space, front view, transparent background, no text, no numbers, no logo, no watermark
```

## UI-05：对话卡

```text
a medium empty dialogue card for an original cyberpunk Chinese tea house game, dark translucent glass with a thin warm-gold top line, small reserved name-tag area, large readable text-safe center, subtle cyan corner glow and one restrained crimson accent, elegant Chinese-inspired geometric details only on the outer edge, front view, isolated transparent background, no text, no character illustration, no logo, no watermark
```

## UI-06：底部三段式操作台框架

```text
a wide three-section bottom control dock for an original cyberpunk Chinese tea house narrative game, three connected but visually distinct empty glass cards for character status, current dialogue and player actions, cyan accent on the status section, warm-gold accent on dialogue, crimson accent on actions, consistent thin neon border, subtle Chinese geometric corner details, generous readable space, front view, transparent background outside the dock, no text, no logo, no watermark
```

## UI-07：调茶工作台面板

```text
a large empty brewing workshop panel for an original cyberpunk Chinese tea house game, dark translucent teal-black glass, thin cyan and warm-gold border, separate clean zones for tea base selection, ingredient selection, water temperature slider, steeping time slider, preview text and a confirm button, subtle tea-leaf pattern in the low-contrast background, central controls unobstructed, front view, isolated transparent background, no text, no numbers, no logo, no watermark
```

## UI-08：反馈结果面板

```text
an empty brewing feedback result card for a cyberpunk Chinese tea house narrative game, dark navy glass panel, soft amber tea-light glow in the center, subtle cyan border, restrained crimson edge for emotional tension, reserved areas for tea name, character reaction, effect tags and a follow-up button, calm readable composition, front view, transparent background, no text, no logo, no watermark
```

## UI-09：后室总面板

```text
a large empty after-hours backroom UI panel for an original cyberpunk Chinese tea house game, dark blue-green smoked glass with a subtle tea-leaf pattern, thin cyan border, warm-gold title divider, three clearly separated empty hotspot card zones for journal, tea cabinet and bed, quiet intimate atmosphere, readable layout, front view, transparent background, no text, no logo, no watermark
```

## UI-10：弹窗

```text
an empty confirmation modal for an original cyberpunk Chinese tea house narrative game, compact dark smoked-glass rectangle, cyan outer edge, warm-gold title line, two empty button slots at the bottom, subtle crimson warning indicator but no aggressive alarm style, centered front view, isolated transparent background, no text, no logo, no watermark, no extra windows
```

---

# 11. 按钮与交互状态提示词

所有状态必须保持相同外轮廓、尺寸、边角、装饰位置和文字安全区。只改变亮度、边框光、填充透明度和状态色。

## UI-11A：普通动作按钮

```text
one long horizontal empty action button for an original cyberpunk Chinese tea house game, dark translucent navy glass fill, thin cyan border, small warm-gold corner joints, one restrained tea-leaf or cloud motif at each end, empty center reserved for a label, straight-on front view, isolated transparent background, no text, no logo, no watermark, exact clean geometry for repeated UI states
```

## UI-11B：Hover 动作按钮

```text
the exact same cyberpunk Chinese tea house action button as the reference normal state, identical silhouette, dimensions and ornament placement, brighter cyan edge glow, slightly lifted glass surface, warm-gold highlight at the corners, very subtle crimson secondary reflection, empty center reserved for a label, transparent background, no text, no logo, no watermark, preserve the exact geometry
```

## UI-11C：Pressed / Selected 动作按钮

```text
the exact same cyberpunk Chinese tea house action button, pressed and selected state, identical silhouette and ornament placement, darker inset center, concentrated cyan inner glow, warm-gold active line, tiny crimson selection indicator, empty center reserved for a label, front view, transparent background, no text, no logo, no watermark, no shape change
```

## UI-11D：Disabled 动作按钮

```text
the exact same cyberpunk Chinese tea house action button, disabled state, identical silhouette and ornament placement, low-contrast desaturated navy glass, dim cyan border, almost no bloom, muted gray-blue highlights, empty center reserved for a label, transparent background, no text, no logo, no watermark, no shape change
```

## UI-12：主要确认按钮

```text
a wider primary confirmation button for an original cyberpunk Chinese tea house game, dark glass body with a warm amber-gold luminous edge and a restrained cyan secondary line, subtle Chinese geometric end caps, empty center for a short label, strong but controlled visual priority, straight-on, transparent background, no text, no logo, no watermark
```

## UI-13：对话选项按钮

```text
a long empty dialogue choice button for an original cyberpunk Chinese tea house narrative game, slightly narrower dark navy glass plaque, thin cyan outline, warm-gold small selection marker on the left, subtle crimson hover reflection, generous horizontal text-safe center, front view, transparent background, no text, no logo, no watermark
```

## UI-14：关闭按钮

```text
a small circular close button for an original cyberpunk Chinese tea house game UI, dark translucent glass disc, thin cyan ring, tiny warm-gold cross symbol in the center, restrained crimson highlight on one edge, clean readable silhouette at small size, isolated transparent background, no text, no logo, no watermark
```

## UI-15：返回按钮

```text
a small left-facing navigation button for an original cyberpunk Chinese tea house game UI, elegant angular arrow inspired by Chinese roof lines, cyan neon contour, warm-gold inner accent, dark navy translucent fill, front view, isolated transparent background, no text, no logo, no watermark
```

## UI-16：分页按钮组

```text
a pair of matching left and right pagination buttons for an original cyberpunk Chinese tea house UI, identical geometric construction, dark glass fill, thin cyan outline, warm-gold active edge and subtle crimson inactive indicator, clear arrow silhouettes, separate transparent assets, no text, no logo, no watermark
```

## UI-17：标签页

```text
a set of three matching empty tab buttons for an original cyberpunk Chinese tea house game UI, dark translucent glass tabs with subtle Chinese geometric end details, one active tab with cyan and warm-gold glow, two inactive tabs with dim cyan outline, identical dimensions, front view, transparent background, no text, no logo, no watermark
```

## UI-18：开关与勾选控件

```text
a compact set of matching toggle switch and checkbox controls for an original cyberpunk Chinese tea house game UI, dark navy glass, cyan active glow, muted gray-blue inactive state, tiny warm-gold confirmation spark, clean vector-like 2D shapes, transparent background, no text, no logo, no watermark
```

---

# 12. 滑块、状态条和信息控件提示词

## UI-19：滑块轨道

```text
a long horizontal slider track for water temperature and steeping time in an original cyberpunk Chinese tea house game, dark navy recessed track, thin gradient from cyan through warm amber to restrained crimson, soft controlled glow, small end markers, empty transparent background around the track, straight-on front view, no text, no numbers, no logo, no watermark
```

## UI-20：滑块控制点

```text
a matching slider thumb for an original cyberpunk Chinese tea house game, small rounded diamond or circular control point, dark glass center, bright cyan outer ring, tiny warm-gold core highlight, restrained crimson reflection, readable at small UI scale, isolated transparent background, no text, no logo, no watermark
```

## UI-21：信任状态条

```text
a horizontal trust relationship status bar for an original cyberpunk Chinese tea house game, dark navy recessed track, calm cyan fill with a subtle warm-gold highlight, small tea-leaf motif at the end, clean readable shape, isolated transparent background, no text, no numbers, no logo, no watermark
```

## UI-22：压力状态条

```text
a horizontal emotional pressure status bar for an original cyberpunk Chinese tea house game, dark navy recessed track, restrained crimson fill with a subtle magenta edge glow, controlled not aggressive, clean readable silhouette, isolated transparent background, no text, no numbers, no logo, no watermark
```

## UI-23：怀旧 / 记忆状态条

```text
a horizontal memory and nostalgia status bar for an original cyberpunk Chinese tea house game, dark navy recessed track, warm amber and muted violet fill, tiny mist-like glow, elegant quiet mood, isolated transparent background, no text, no numbers, no logo, no watermark
```

## UI-24：日期标签

```text
a compact empty day badge for an original cyberpunk Chinese tea house game, dark translucent glass capsule or small geometric plaque, warm-gold outline, cyan secondary line, tiny crimson status dot, empty center reserved for DAY and a number, front view, isolated transparent background, no text, no logo, no watermark
```

## UI-25：状态标签和效果标签

```text
a set of small empty effect tags for an original cyberpunk Chinese tea house brewing UI, dark glass capsules with three variants: cyan positive, warm-gold neutral, restrained crimson warning, thin luminous border, empty center for short effect text, consistent size and shape, transparent background, no text, no logo, no watermark
```

## UI-26：未读提示点

```text
a small set of notification indicators for an original cyberpunk Chinese tea house UI, cyan unread dot, warm-gold new-item dot, restrained crimson urgent dot, clean luminous circles and tiny ring variants, isolated transparent background, no text, no logo, no watermark
```

## UI-27：滚动条

```text
a narrow vertical scrollbar for an original cyberpunk Chinese tea house game UI, dark navy recessed rail, cyan track fill, small warm-gold thumb with subtle glass highlight, minimal Chinese geometric end caps, isolated transparent background, no text, no logo, no watermark
```

---

# 13. 茶底、辅料和制作图标提示词

## 13.1 茶底图标通用模板

```text
[SUBJECT], represented as a premium simplified 2D icon for an original cyberpunk Chinese tea house game, recognizable tea object or tea cup, dark navy inner shadow, cyan and warm amber rim light, restrained crimson reflection, subtle Chinese decorative detail, bold clean silhouette, centered, isolated transparent background, consistent icon scale, no text, no logo, no watermark
```

### 茶底实例

```text
an elegant celadon cup of green tea with fresh leaves, represented as a premium simplified 2D icon for an original cyberpunk Chinese tea house game, dark navy inner shadow, cyan rim light, warm amber tea glow, subtle Chinese decorative detail, centered, isolated transparent background, no text, no logo, no watermark
```

```text
a warm brown cup of oolong tea with delicate rising steam, represented as a premium simplified 2D icon for an original cyberpunk Chinese tea house game, dark navy inner shadow, cyan rim light, warm amber tea glow, restrained crimson reflection, centered, isolated transparent background, no text, no logo, no watermark
```

```text
a deep red-black cup of black tea, represented as a premium simplified 2D icon for an original cyberpunk Chinese tea house game, dark navy inner shadow, crimson tea glow, small warm-gold highlight, clean readable silhouette, centered, isolated transparent background, no text, no logo, no watermark
```

```text
a pale porcelain cup of white tea with soft steam, represented as a premium simplified 2D icon for an original cyberpunk Chinese tea house game, pale warm center, cyan rim light, muted amber highlight, clean readable silhouette, centered, isolated transparent background, no text, no logo, no watermark
```

## 13.2 辅料图标批量模板

```text
a cohesive batch of nine separate ingredient icons for an original cyberpunk Chinese tea house game: honey, osmanthus flowers, mint leaves, aged citrus peel, ginger, goji berries, rose petals, milk, and sugar, simplified rounded 2D forms, dark navy inner shadow, cyan and warm amber rim light, restrained crimson accent only where natural, identical perspective and canvas size, one object per cell, transparent background, no text, no labels, no logo, no watermark
```

## 13.3 单个辅料模板

```text
an isolated icon of [SUBJECT] for an original cyberpunk Chinese tea house game, simplified but recognizable shape, dark navy inner shadow, cyan edge light, warm amber highlight, restrained neon palette, subtle Chinese tea-culture motif, centered, transparent background, no text, no logo, no watermark
```

可替换内容：

```text
honey in a small glass vial
osmanthus flower cluster
fresh mint leaves
aged dried citrus peel
sliced ginger root
goji berries
rose petals
small milk bottle
crystal sugar pieces
```

## 13.4 茶壶、茶杯和冲泡器具

```text
a matching set of simplified tea-making equipment icons for an original cyberpunk Chinese tea house game: clay teapot, porcelain gaiwan, glass cup, kettle, tea tray, timer and water droplet, consistent rounded 2D silhouette, dark navy inner shadow, cyan rim light, warm amber tea glow, restrained crimson accent, transparent background, one icon per cell, no text, no logo, no watermark
```

## 13.5 水温和时间图标

```text
a matching pair of UI icons for water temperature and steeping time in an original cyberpunk Chinese tea house game, one luminous water droplet with a subtle heat wave and one elegant hourglass or brewing timer, clean geometric 2D shapes, cyan and warm-gold neon, dark navy inner shadow, transparent background, no text, no numbers, no logo, no watermark
```

---

# 14. 动作、导航和情绪图标提示词

## ICON-03：动作图标组

```text
a cohesive icon sheet of four action icons for an original cyberpunk Chinese tea house narrative game: observe represented by an eye and tea-leaf glint, talk represented by two simple speech shapes, brew represented by a teacup with steam, and confirm represented by a clean seal-like check mark, simplified Chinese cyberpunk 2D icon style, cyan, warm-gold and restrained crimson accents, consistent line weight, transparent background, no text, no letters, no logo, no watermark
```

## ICON-04：后室三个交互点

```text
a cohesive icon sheet of three room-interaction icons for an original cyberpunk Chinese tea house backroom: a personal journal notebook with a tea-leaf mark, a tall tea cabinet with glowing shelves, and a simple bed with a crescent light, clean readable silhouettes, dark navy fill, cyan outline, warm-gold secondary light, restrained crimson accent, identical visual weight, transparent background, no text, no logo, no watermark
```

## ICON-05：情绪图标组

```text
a cohesive icon sheet of five emotional state symbols for an original cyberpunk Chinese tea house game: trust represented by two linked tea leaves, pressure represented by a tight red knot, nostalgia represented by a fading moon and steam curl, calm represented by a still water ripple, and warmth represented by a small lantern-heart, abstract symbols only, no faces, no text, cyan amber and restrained crimson palette, transparent background, consistent line weight, no logo, no watermark
```

## ICON-06：导航图标组

```text
a cohesive icon sheet of navigation icons for an original cyberpunk Chinese tea house UI: back arrow, close mark, left arrow, right arrow, expand, collapse, save, reset and lock, simple geometric silhouettes inspired by Chinese roof lines and seal shapes, cyan and warm-gold neon, dark navy inner shadow, transparent background, one icon per cell, no text, no letters, no logo, no watermark
```

## ICON-07：热点高亮环

```text
a set of transparent interaction hotspot indicators for an original cyberpunk Chinese tea house point-and-click scene, soft cyan circular ring, warm-gold selected ring, restrained crimson unavailable ring, subtle tea-leaf and cloud notch details, clean 2D overlay shapes, no text, no logo, no watermark, transparent background
```

---

# 15. 调茶工作台资源提示词

## UI-28：茶底选择卡

```text
an empty selectable tea-base card for an original cyberpunk Chinese tea house brewing interface, compact dark smoked-glass card, small circular tea icon slot on the left, large empty text-safe area, thin cyan border, warm-gold selected accent, subtle crimson disabled accent, consistent repeated-card geometry, front view, transparent background, no text, no logo, no watermark
```

## UI-29：辅料选择卡

```text
an empty selectable ingredient card for an original cyberpunk Chinese tea house brewing interface, compact dark glass card, small ingredient icon slot, empty label area, thin cyan border, warm-gold selected line, clear disabled state space, clean repeated-card construction, transparent background, no text, no logo, no watermark
```

## UI-30：冲泡预览卡

```text
an empty tea brewing preview card for an original cyberpunk Chinese tea house game, dark translucent glass, centered tea cup silhouette area with a subtle amber glow, empty areas for tea name, temperature, steeping time and a one-line poetic description, thin cyan and warm-gold border, no text, no logo, no watermark
```

## UI-31：冲泡确认按钮

```text
a prominent empty brew confirmation button for an original cyberpunk Chinese tea house game, dark navy glass plaque, warm amber-gold outer glow shaped like rising tea steam, cyan secondary edge, restrained crimson warning state option, empty center reserved for a short label, isolated transparent background, no text, no logo, no watermark
```

## FX-02：茶蒸汽

```text
a small set of separate transparent tea steam effects for an original cyberpunk Chinese tea house game, elegant curling steam lines, pale cyan and warm ivory with a tiny amber glow, graceful organic motion shapes, clean 2D effect asset, no cup, no background, no text, no logo, no watermark
```

---

# 16. 冲泡反馈与叙事资源提示词

## UI-32：反馈情绪卡

```text
an empty emotional reaction card for an original cyberpunk Chinese tea house narrative game, dark translucent glass, reserved left portrait area, large right text-safe area, three small empty effect-tag slots, cyan calm accent, warm-gold comfort accent and restrained crimson tension accent, subtle steam motif along the edge, front view, no text, no logo, no watermark
```

## UI-33：正向反馈状态

```text
the same brewing feedback card in a positive emotional state, identical geometry, warm amber and cyan glow slightly brighter, soft tea-steam ornament, restrained warm-gold signal at the corner, calm and intimate rather than celebratory, empty center, no text, no logo, no watermark
```

## UI-34：负向反馈状态

```text
the same brewing feedback card in a tense emotional state, identical geometry, darker navy center, restrained crimson edge glow, faint broken reflection motif, readable and elegant rather than alarming, empty center, no text, no logo, no watermark
```

## UI-35：对话继续提示

```text
a small animated continue indicator for an original cyberpunk Chinese tea house dialogue UI, elegant cyan and warm-gold double chevron inspired by Chinese roof lines, subtle steam curl or tea-leaf point, readable at small size, isolated transparent background, no text, no logo, no watermark
```

## UI-36：线索条

```text
a narrow clue strip for an original cyberpunk Chinese tea house narrative UI, dark translucent navy glass, thin cyan baseline, tiny warm-gold clue markers and restrained crimson unresolved markers, abstract tea-leaf pattern at very low opacity, empty center for short clue text, front view, transparent background, no text, no logo, no watermark
```

---

# 17. 后室系统资源提示词

后室系统固定包含三个交互点：手账、茶柜、床。它是低压力的打烊后空间，不应像战斗 HUD 一样过度发光。

## UI-37：手账页面

```text
an empty personal journal interface for an original cyberpunk Chinese tea house game, dark blue-green glass frame with a warm parchment-like luminous writing surface, thin cyan outer edge, warm-gold page divider, subtle handwritten-line texture but no actual writing, a small tea-leaf seal motif in one corner, large empty writing area, separate archive area below, front view, transparent background outside the page, no text, no logo, no watermark
```

## UI-38：手账归档条目

```text
an empty archived journal entry card for an original cyberpunk Chinese tea house game, compact dark translucent card, cyan date marker on the left, warm-gold divider, large empty text-safe center for an unlimited-length journal preview, quiet intimate design, transparent background, no text, no logo, no watermark
```

## UI-39：茶柜页面

```text
an empty recipe cabinet interface for an original cyberpunk Chinese tea house game, dark teal smoked-glass frame with several clean recipe-card slots, faint glowing shelf lines, cyan outline, warm-gold selected recipe marker, subtle tea-leaf pattern, generous readable spacing, front view, transparent background outside the frame, no text, no logo, no watermark
```

## UI-40：配方卡

```text
an empty recipe card for an original cyberpunk Chinese tea house game, dark translucent glass card with a tea cup icon slot, empty recipe-name area, empty ingredient line, empty description area and several small effect-tag slots, cyan border with warm-gold selected corner, restrained crimson warning variant, front view, transparent background, no text, no logo, no watermark
```

## UI-41：当日自定义配方卡

```text
an empty highlighted daily custom recipe card for an original cyberpunk Chinese tea house game, same base geometry as a normal recipe card, brighter amber and cyan edge, small circular DAY marker slot, empty spaces for tea base, ingredient, water temperature, steeping time and calculated effects, premium but restrained, transparent background, no text, no logo, no watermark
```

## UI-42：后室交互热点卡

```text
an empty room hotspot card for an original cyberpunk Chinese tea house backroom UI, dark glass rectangular card, large icon slot on the left, empty title and description area, small status line at the bottom, three variants with cyan, warm-gold and crimson accent edges, identical geometry, transparent background, no text, no logo, no watermark
```

## UI-43：睡觉确认弹窗

```text
an empty quiet bedtime confirmation modal for an original cyberpunk Chinese tea house game, dark translucent navy glass, soft warm-gold crescent and tea-steam corner motif, cyan outline, two empty choice-button slots, low-pressure intimate mood, no alarm graphics, front view, transparent background, no text, no logo, no watermark
```

## UI-44：Day 2 占位面板

```text
an empty placeholder panel for DAY 2 of an original cyberpunk Chinese tea house narrative game, dark blue-green glass, subtle cyan border, warm-gold day marker area, a quiet misty tea-leaf motif suggesting an unfinished story, large empty center for future content, restrained crimson inactive indicator, front view, transparent background, no text, no logo, no watermark
```

---

# 18. 标题、牌匾和装饰资源提示词

## UI-45：茶舍牌匾底图

```text
a horizontal empty signboard for an original cyberpunk Chinese tea house, traditional Chinese plaque silhouette redesigned with dark translucent metal and smoked glass, thin cyan neon outline, warm-gold corner hardware, restrained crimson reflected light, large completely empty center for the title to be added later, front view, isolated transparent background, no text, no Chinese characters, no logo, no watermark
```

## UI-46：标题光效

```text
a transparent title backlight ornament for an original cyberpunk Chinese tea house game, soft cyan and warm amber halo with a restrained crimson edge, abstract mist, tea steam and roof-eave line shapes, centered horizontal composition, no text, no logo, no watermark, transparent background
```

## UI-47：中式霓虹纹样

```text
a seamless transparent decorative pattern for an original cyberpunk Chinese tea house game UI, abstract tea leaves, flowing steam, simplified auspicious cloud curves and restrained Chinese geometric lines, cyan low-opacity strokes with tiny warm-gold and crimson points, sparse pattern with plenty of empty space, no text, no logo, no watermark
```

## UI-48：角部装饰组件

```text
a set of four separate UI corner ornaments for an original cyberpunk Chinese tea house interface, inspired by layered Chinese roof eaves, cloud curves and tea leaves, thin cyan neon line, warm-gold joint, tiny crimson signal point, transparent background, matching corner geometry, no text, no logo, no watermark
```

---

# 19. 批量图标 Sprite Sheet 提示词

如果生成器支持网格出图，可以用下面的提示词生成一张参考图，再切成独立 Sprite。

## ICON-SHEET-01：完整功能图标表

```text
a clean 4 by 4 icon sheet for an original cyberpunk Chinese tea house narrative game, sixteen separate icons in equal square cells with generous spacing: observe eye, talk speech bubbles, brew teacup, confirm seal, journal notebook, tea cabinet, bed, tea kettle, green tea, oolong tea, black tea, white tea, honey, osmanthus, mint, aged citrus peel, cohesive simplified 2D icon style, dark navy inner shadow, cyan and warm amber rim light, restrained crimson accents, transparent background, no text, no labels, no letters, no logo, no watermark, no overlap between cells
```

## ICON-SHEET-02：状态图标表

```text
a clean 3 by 3 icon sheet for an original cyberpunk Chinese tea house game, nine separate emotional and system icons in equal square cells: trust, pressure, nostalgia, calm, warmth, focus, memory, notification, locked, abstract symbols only, cohesive cyan teal amber and restrained crimson palette, dark navy inner shadow, transparent background, no text, no letters, no logo, no watermark, no overlap between cells
```

生成 Sprite Sheet 后必须检查：

- 每个格子是否只有一个图标。
- 图标是否有足够透明留白。
- 所有图标是否同样大、同样粗细、同样视角。
- 是否需要用图像软件重新裁切和统一中心点。

---

# 20. 状态变体生产规范

## 20.1 交互状态表

| 状态 | 视觉处理 | 禁止改变 |
|---|---|---|
| Normal | 暗色玻璃、低亮青蓝边 | 外轮廓、尺寸、装饰位置 |
| Hover | 青蓝边缘光增强、表面略提亮 | 内容区和几何结构 |
| Pressed | 中心内凹、边框内发光 | 宽高和端点装饰 |
| Selected | 暖金线或小型金色标记 | 文字安全区 |
| Disabled | 降低饱和度和发光 | 轮廓和占位关系 |
| Locked | 暗化并加入小型锁形提示 | 面板结构 |
| Warning | 只增加少量绯红边缘 | 不使用大面积红色填充 |

## 20.2 多状态按钮组提示词

```text
a six-state UI button sheet for the same original cyberpunk Chinese tea house action button, six separate states arranged in an orderly row: normal, hover, pressed, selected, disabled and locked, exact same silhouette, exact same dimensions, exact same corner ornaments and empty text-safe center, only material brightness, edge glow and accent color change, dark smoked glass, cyan, warm gold and restrained crimson palette, transparent background, no text, no logo, no watermark, no overlap
```

## 20.3 滑块状态组提示词

```text
a matching state sheet for a cyberpunk Chinese tea house slider: inactive track, active track, hover thumb, pressed thumb, disabled track and warning range, exact same dimensions and alignment, dark navy recessed track, cyan to amber to restrained crimson gradient, transparent background, no text, no numbers, no logo, no watermark
```

---

# 21. 生成工具适配建议

## 21.1 文生图模型

适合：

- 主背景
- 角色立绘
- 茶杯、茶点、复杂氛围图
- 风格母版

要求：

- 使用参考图锁定色彩和材质。
- 使用固定 Seed 或同一风格模型。
- 生成后裁切透明背景。
- UI 文字和精确按钮尺寸不要交给模型完成。

## 21.2 矢量 / SVG 生成

适合：

- 面板边框
- 按钮边框
- 滑块轨道
- 简单图标
- 纹样
- 叠加效果

推荐在提示词中增加：

```text
clean vector geometry, flat transparent layers, editable path-like shapes, no raster noise, no texture overload, no text
```

## 21.3 Photoshop / Krita 后处理

必须后处理的内容：

- 中文文字
- 统一透明边缘
- 统一画布尺寸
- Sprite Sheet 切格
- 按钮状态对齐
- 九宫格安全区
- 统一图标中心点
- 去除 AI 生成的乱码、假字和多余装饰

---

# 22. Unity / HTML 接入规范

## 22.1 推荐格式

| 资源 | 推荐格式 | 说明 |
|---|---|---|
| 主背景 | PNG、JPG、SVG | HTML 可直接使用；Unity 视情况转换 |
| UI 面板 | PNG 或 SVG | 透明背景，保留完整边框 |
| 按钮 | PNG 或 SVG | 普通和状态变体单独导出 |
| 图标 | PNG | 透明背景，统一画布 |
| 纹样 | SVG、PNG | 可平铺、低透明度 |
| 雨和雾 | PNG、SVG | 建议透明叠加层 |
| 角色立绘 | PNG、SVG | 透明背景，统一锚点 |

## 22.2 九宫格切片要求

面板和按钮如果需要拉伸，生成时必须要求：

```text
simple low-detail center, ornamental details concentrated at corners and end caps, safe for nine-slice scaling, no important texture crossing the stretch area
```

建议切片范围：

- 按钮左右端装饰保留在边缘区域。
- 中央至少 60% 区域保持可重复或低细节。
- 对话框角部装饰不要跨过九宫格边界。
- 滑块轨道不使用复杂端点以外的独立纹理。

## 22.3 分层建议

```text
Background
├── distant city / mountain
├── water and reflection
├── rain and mist overlay
├── scene frame
├── character
├── bottom operation dock
├── dialogue and action cards
├── workshop / feedback panel
└── interaction highlight and notification
```

## 22.4 UI 编排建议

桌面端推荐：

```text
┌─────────────────────────────────────────────┐
│ 顶栏：标题 / Day / 保存 / 重置               │
├─────────────────────────────────────────────┤
│                                             │
│       中式赛博茶舍场景 + 椿                  │
│                                             │
├─────────────────────────────────────────────┤
│ [椿的状态] [当前对话] [观察 / 交谈 / 调茶]    │
├─────────────────────────────────────────────┤
│ 调茶面板 / 冲泡反馈 / 茶舍后室               │
└─────────────────────────────────────────────┘
```

后室推荐：

```text
┌─────────────────────────────────────────────┐
│ 打烊后的后室 / DAY 1                         │
├──────────────┬──────────────┬───────────────┤
│ 手账          │ 茶柜          │ 床             │
│ 今日见闻      │ 已解锁配方    │ 推进下一日     │
├─────────────────────────────────────────────┤
│ 当前打开的子面板：手账归档 / 配方 / Day 2     │
└─────────────────────────────────────────────┘
```

移动端将三段式操作台和三个后室热点改为纵向堆叠，不改变资源的视觉状态。

---

# 23. 资源命名和导出规则

建议统一使用小写英文、短横线和状态后缀：

```text
neon-glass-panel.png
neon-glass-panel-hover.png
neon-action-button-normal.png
neon-action-button-hover.png
neon-action-button-pressed.png
neon-action-button-disabled.png
neon-slider-track.png
neon-slider-thumb.png
neon-icon-journal.png
neon-icon-cabinet.png
neon-icon-bed.png
neon-recipe-card.png
neon-recipe-card-daily.png
neon-day-chip.png
neon-day-chip-active.png
```

不要让导出的图片文件名依赖 AI 自动生成的内容名称。资源 ID、中文显示名和剧情文本由项目数据控制。

---

# 24. 稳定批量产出的检查清单

## 24.1 风格一致性

- [ ] 所有资源都使用深墨蓝 / 青蓝 / 暖金 / 绯红的同一套配色。
- [ ] 霓虹只集中在边缘、交互点和局部光源。
- [ ] 中式元素使用飞檐、云纹、茶叶、回纹等抽象形态，不堆满古典花纹。
- [ ] 玻璃、金属线和雾气的材质表现一致。
- [ ] 背景低饱和，前景交互元素高识别度。

## 24.2 UI 可用性

- [ ] 所有面板中央都保留文字安全区。
- [ ] 生成图中没有中文、英文、数字或伪文字。
- [ ] 按钮各状态外轮廓完全一致。
- [ ] 图标在 64–128 px 的实际 UI 尺寸下仍能识别。
- [ ] 重要内容没有贴近裁切边缘。
- [ ] 面板边框适合九宫格切片或已经准备好固定比例版本。
- [ ] 透明区域没有黑色背景残留。

## 24.3 Demo 流程覆盖

- [ ] 顶栏：标题、Day、保存、重置。
- [ ] 场景：中式未来城市 / 茶舍 / 椿。
- [ ] 状态：信任、压力、怀旧或当前项目定义的情绪属性。
- [ ] 对话：名字牌、正文区域、继续提示。
- [ ] 动作：观察、交谈、调茶。
- [ ] 调茶：茶底、辅料、水温滑块、浸泡时间滑块、预览、确认。
- [ ] 反馈：角色反应、属性效果、继续按钮。
- [ ] 后室：手账、茶柜、床。
- [ ] 手账：输入、保存、归档、已完成状态。
- [ ] 茶柜：5 个普通配方和当日自定义配方。
- [ ] 床：睡觉确认和 Day 2 占位状态。
- [ ] 锁定、禁用、未读、错误或警告状态。

---

# 25. 新资源快速套用模板

## 25.1 新面板模板

```text
an empty [PANEL TYPE] for an original cyberpunk Chinese tea house narrative game, dark translucent smoked glass, thin luminous cyan border, warm antique-gold secondary accent, restrained crimson status detail, subtle abstract Chinese tea-leaf and cloud motifs near the border, large uncluttered center reserved for text and controls, front view, isolated transparent background, no text, no Chinese characters, no logo, no watermark, suitable for Unity UI and nine-slice scaling
```

## 25.2 新按钮模板

```text
an empty [BUTTON TYPE] for an original cyberpunk Chinese tea house game, dark navy smoked-glass body, thin cyan outline, small warm-gold corner joints, restrained crimson hover reflection, identical clean geometry for normal, hover, pressed and disabled states, empty center reserved for a label, front view, isolated transparent background, no text, no logo, no watermark
```

## 25.3 新图标模板

```text
a clean 2D game icon of [SUBJECT] for an original cyberpunk Chinese tea house, simplified readable silhouette, dark navy inner shadow, cyan rim light, warm amber highlight, restrained crimson accent, consistent icon perspective and scale, centered, isolated transparent background, no text, no logo, no watermark
```

## 25.4 新背景模板

```text
an original [SCENE TYPE] for a cyberpunk Chinese tea house narrative game, futuristic Chinese water-town architecture, layered roofs and upturned eaves, rainy night, deep ink navy and blue-gray palette, cyan neon reflections, warm amber windows, restrained crimson lantern accents, misty atmospheric perspective, illustrated cinematic 2D game background, leave clear low-detail space for UI, no text, no logo, no watermark
```

## 25.5 新后室热点模板

```text
an empty interactive hotspot card for an original cyberpunk Chinese tea house backroom, dark quiet smoked glass, one large [OBJECT] icon slot, empty title and description area, small status indicator, cyan and warm-gold border with a restrained crimson unavailable variant, clean repeated geometry, transparent background, no text, no logo, no watermark
```

---

# 26. 最终制作原则

1. **先统一风格，再批量生成内容。** 不要每个资源单独换风格词。
2. **背景负责氛围，UI 负责信息，图标负责识别。** 三者不要抢同一视觉焦点。
3. **中式元素要抽象、克制、未来化。** 不要把 UI 做成传统古董界面，也不要变成普通科幻 HUD。
4. **按钮和面板优先保证可读性。** 霓虹不能压过文字和交互状态。
5. **普通、Hover、Pressed、Selected、Disabled 必须共用几何结构。**
6. **所有文字后期添加。** AI 只生成空白文字区。
7. **茶、雨、水、蒸汽是贯穿全套资源的统一意象。**
8. **后室比营业场景更安静。** 手账、茶柜、床要有低压力的私人空间感。
9. **不在提示词中写入具体商业游戏名称，也不要求复制某个游戏的界面。** 只借鉴高层信息层级和叙事节奏，保持《霓虹茶舍》的原创视觉识别。
10. **每批生成后必须做透明边缘、尺寸、中心点和状态对齐检查。**

推荐的最终视觉结果：

> 上方是低饱和、具有中国建筑纵深的霓虹夜景；下方是青蓝玻璃、暖金信息线和少量绯红强调组成的茶舍操作台；茶杯、茶叶、蒸汽和手账纹样把未来城市与茶文化连接起来。
