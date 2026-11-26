# UI 美术风格与素材生成提示词

## 1. 文档目的

本文档用于归纳项目 UI 素材的视觉特征，并提供适合批量生成新素材的提示词模板。

素材来源：`Assets/Art/UI`

## 2. UI 素材分类

### 2.1 按钮

位置：`Assets/Art/UI/Common/Buttons`

- `ui_btn_option_normal.png`
- `ui_btn_option_hover.png`

视觉特征：

- 横向长条木牌造型
- 深色胡桃木纹理
- 圆角轮廓与金色包边
- 两端对称花卉装饰
- 小型金色铆钉或边角细节
- 中央区域留空，用于显示文字
- Hover 状态提高亮度，并加入暖橙色强调

### 2.2 对话框

位置：`Assets/Art/UI/Common/DialogBox`

- `ui_dialogue_box.png`
- `ui_name_tag.png`
- `ui_continue_arrow.png`

视觉特征：

- 深棕色皮革或木质底材
- 不规则柔和圆角
- 细金色边框
- 角落带中式装饰
- 上方或侧边使用如意云纹
- 下方使用花枝、叶片或梅花装饰
- 对话框底部中央有金色尖形装饰
- 名字牌以朱砂红和仿古金为主
- 继续提示使用金色箭头或装饰性符号

### 2.3 配方书与卷轴面板

位置：`Assets/Art/UI/RecipeBook`

视觉特征：

- 深色雕刻胡桃木边框
- 金色传统纹样与角部五金
- 上下两根木质卷轴轴杆
- 中心为仿旧米白色宣纸
- 背景带淡墨山水
- 边缘有细致植物纹样
- 下方使用梅花枝装饰
- 中央内容区保持干净，方便放置文字和图标

### 2.4 茶杯、茶点与物品图标

位置：

- `Assets/Art/UI/Cups`
- `Assets/Art/UI/Ingredients`
- `Assets/Art/UI/TeaSelection`

项目中存在两种图标风格：

#### 精致手绘插画风

主要用于茶杯、茶点和部分茶类图标：

- 柔和渐变和绘画质感
- 瓷器、陶器、木器等材质明显
- 使用金色花纹或传统装饰
- 适度高光和蒸汽效果
- 透明背景
- 三分之四视角或轻微俯视角

#### 扁平彩色矢量风

主要用于部分原料、容器和功能图标：

- 大面积纯色块
- 圆润几何形状
- 简洁的软阴影
- 粗而清晰的深色轮廓
- 颜色明快、易于识别
- 透明背景

生成新图标时，应先选择其中一种风格，不要在同一批素材中混用两种表现方式。

## 3. 整体美术风格

推荐的核心定位：

> 中式古典茶楼游戏 UI、古朴木质器物、宣纸与卷轴、仿古金色传统纹样、温暖而高级的茶文化氛围。

### 3.1 风格关键词

```text
中式古典茶楼、宋式美学、深色胡桃木、仿旧宣纸、古典卷轴、仿古金边、中国回纹、如意云纹、梅花枝叶、暖色灯笼光、手绘 2D 游戏 UI、精致装饰、高级、温馨、低饱和
```

### 3.2 推荐配色

| 用途 | 颜色倾向 | 建议色值 |
|---|---|---|
| 深色木材 | 胡桃木棕 | `#3A1D12` |
| 木材高光 | 深咖啡色 | `#5A2D18` |
| 边框与装饰 | 仿古金 | `#C9973E` |
| 内容底色 | 宣纸米白 | `#F1D9A2` |
| 强调按钮 | 朱砂红 | `#A93226` |
| 茶叶与植物 | 茶绿色 | `#708B55` |
| Hover 高光 | 暖橙色 | `#D87924` |

## 4. 通用风格锁定词

所有传统中式 UI 素材建议固定加入以下提示词：

### 中文版

```text
中式古典茶楼游戏 UI，深色胡桃木，仿旧宣纸，低饱和朱砂红，仿古金装饰，中国回纹，如意云纹，梅花枝叶，宋式美学，温暖灯笼光，手工绘制的 2D 游戏界面素材，轮廓清晰，装饰精致，高级而温馨
```

### 英文版

```text
traditional Chinese tea house game UI, antique walnut wood, aged parchment, muted vermilion accents, antique gold ornaments, Chinese key-fret pattern, auspicious cloud motifs, plum blossom branches, elegant Song dynasty inspired aesthetics, warm lantern lighting, handcrafted 2D game interface asset, clean readable silhouette, refined ornamental border, premium cozy atmosphere
```

## 5. 按钮提示词

### 5.1 普通按钮

```text
a long horizontal selectable game UI button for a traditional Chinese tea house game, dark walnut wooden plaque, subtle natural wood grain, rounded rectangular silhouette, thin antique gold border, symmetrical decorative floral ornaments on both ends, small gold rivets, empty center reserved for text, front view, centered, isolated, transparent background, no text, no symbols, no logo, no watermark, clean 2D game asset, consistent geometry for nine-slice scaling, high detail
```

### 5.2 Hover / Selected 按钮

```text
the same long horizontal traditional Chinese tea house game UI button, identical shape and ornament placement, dark walnut wood plaque, brighter warm reddish-brown surface, stronger antique gold rim light, subtle orange-gold glow, selected state, empty center reserved for text, front view, centered, transparent background, no text, no logo, no watermark, preserve exactly the same proportions as the normal state
```

### 5.3 按钮负面提示词

```text
modern UI, sci-fi, glassmorphism, neon, plastic, blue interface, metallic futuristic panel, excessive glow, unreadable text, Chinese characters, random letters, extra buttons, asymmetrical ornaments, perspective view, background scene, watermark, logo, cropped edges, low resolution
```

### 5.4 按钮生成要求

- 普通、Hover、Pressed、Disabled 状态使用完全相同的几何结构。
- 两端装饰、边框厚度和中央文字区域的位置保持一致。
- 只改变亮度、材质、高光或强调色，不改变外轮廓。
- 中央区域不要生成文字。
- 要求适合 Unity 九宫格切片，中心区域尽量简单。

## 6. 对话框提示词

```text
a wide dialogue box panel for a traditional Chinese tea house story game, dark brown leather and aged wood texture, softly irregular rounded rectangle, thin antique gold outline, ornate Chinese decorative corners, auspicious cloud motif in the upper left, delicate plum blossom and branch ornament in the lower right, small gold triangular ornament centered below the panel, large empty dark center for dialogue text, front view, straight-on composition, centered, isolated, transparent background, no text, no characters, no logo, no watermark, clean 2D game UI asset
```

建议追加：

```text
keep the central area completely uncluttered, ornaments only around the border, preserve a clean text-safe area, horizontal wide composition
```

负面提示词：

```text
busy center, character illustration, speech bubble tail on the side, modern fantasy UI, neon, bright blue, white plastic, metallic sci-fi, random text, Chinese characters, watermark, background scenery, excessive ornament, perspective, cropped border
```

## 7. 名字牌提示词

```text
a small horizontal name tag for a traditional Chinese tea house dialogue UI, vermilion red lacquer surface, antique gold border, elegant Chinese ornamental corner detail, slightly rounded capsule shape, empty center for character name, front view, centered, isolated, transparent background, no text, no logo, no watermark, matching the dark walnut and antique gold dialogue box style
```

## 8. 继续箭头与分页箭头提示词

```text
a small decorative continue arrow for a traditional Chinese tea house game UI, antique gold layered chevron arrow, elegant symmetrical shape, subtle dark brown shadow, tiny plum blossom and cloud ornament details, readable at small size, front view, centered, isolated, transparent background, no text, no logo, no watermark
```

如果需要与主 UI 统一，应明确要求：

```text
antique gold color, dark brown shadow, traditional Chinese decorative arrow, not a plain black symbol
```

## 9. 配方书与卷轴面板提示词

```text
an ornate recipe book UI panel for a traditional Chinese tea house game, dark carved walnut wood frame, repeating Chinese key-fret pattern, antique gold corner hardware, two horizontal wooden scroll rods at the top and bottom, warm aged ivory parchment in the center, faint misty Chinese ink-wash mountains, delicate botanical border, plum blossom branches along the lower edge, large clean empty writing area, symmetrical front view, centered, isolated, transparent background outside the frame, no text, no logo, no watermark, detailed 2D game UI asset
```

## 10. 精致茶杯与茶点图标提示词

适用于茶杯、茶点和精致的茶文化物品图标。

```text
a polished hand-painted 2D game icon of [SUBJECT], traditional Chinese tea culture theme, elegant porcelain or ceramic material, soft painterly gradients, refined antique gold floral decoration, delicate highlights, gentle steam if appropriate, warm ivory and muted tea-color palette, slightly top-down three-quarter view, centered composition, isolated transparent background, clean readable silhouette, no text, no logo, no watermark, consistent icon scale and lighting
```

可替换 `[SUBJECT]`：

```text
a cup of jasmine tea with pale golden liquid and white jasmine flowers
```

```text
a celadon cup of green tea with fresh tea leaves
```

```text
a brown clay cup of pu-er tea with a small tea cake
```

```text
a porcelain plate of plum blossom pastries
```

```text
a bamboo steamer with delicate shrimp dumplings
```

```text
a carved wooden spoon filled with preserved fruits
```

## 11. 扁平物品图标提示词

适用于原料、容器和功能性小图标。

```text
a clean flat vector-style 2D game icon of [SUBJECT], simple rounded geometric shapes, solid color blocks, minimal soft shading, bold dark outline, friendly casual tea house game style, centered, isolated on transparent background, no text, no logo, no watermark, consistent line weight, consistent icon scale
```

示例：

```text
a clean flat vector-style 2D game icon of fresh ginger root, rounded simplified shape, warm orange and muted green palette, minimal soft shading, bold dark outline, centered, isolated on transparent background, no text, no logo, no watermark
```

这套提示词不要加入复杂的木雕、宣纸或金色边框，否则会破坏扁平图标风格。

## 12. 稳定批量产出的规则

每次生成 UI 素材时，建议固定加入：

```text
front view, centered composition, transparent background, isolated asset, consistent lighting, consistent scale, no text, no logo, no watermark, no extra objects
```

### 12.1 参考图与 Seed

1. 先生成一张满意的风格母版。
2. 后续素材使用同一张参考图、同一模型风格或相近 Seed。
3. 同一批素材固定视角、光照方向、描边粗细和留白比例。
4. 普通按钮与 Hover 按钮分别生成，但要求保留完全相同的几何结构。

### 12.2 文字与内容区域

1. 不让 AI 直接生成中文文字。
2. 所有文字在 Photoshop、Unity Text 或 TextMeshPro 中后期添加。
3. 面板中央保持干净，装饰主要集中在四角、上下边缘和两端。
4. 大面板要求边缘完整，避免四角被裁切。

### 12.3 Unity 使用建议

- 按钮和对话框优先制作成可九宫格切片的素材。
- 生成时避免中央区域出现复杂纹理。
- 独立图标保留透明背景。
- 同一图标系列使用统一画布尺寸和物体占比。
- 小尺寸图标优先保证轮廓识别度，不要堆叠过多细节。

## 13. 推荐的最终统一方向

- **按钮、对话框、配方书、结束面板**：中式古典木质卷轴 UI。
- **茶杯和茶点**：精致手绘茶文化插画。
- **原料和功能性小图标**：扁平彩色矢量风。

这样既能保持当前素材的连续性，也能避免把不同视觉语言强行混合。
