# 《霓虹茶舍》四日篇完整互动剧本 · Live2D 动作与表情标签版

剧情版本：`rana-four-days-20261019-v1`。本文件从正式运行剧情与六名角色的模型配置直接导出，保留当前正文、选择、分支条件及节点编号。

## 阅读说明

每条【Live2D】指令列出正文节点的基础行为及正式便装模型中的动作、表情映射。运行时还会叠加 character-presentation.json 的换装与逐节点演出，本阅读稿不展开该层覆盖，也不把基础行为当作最终播放结果。空表情标签表示没有独立表情映射，表情仍可能由动作曲线控制。

未列【Live2D】的节点没有显式行为指令，其表现由运行时默认规则决定。本文件不为这些节点补造表情。目标不在画面时，标签不会让该角色强行登场；节点资料中的在场来客仅为当前舞台配置，不表示未确认身份已经揭晓。

本文件列出所有路线，实际游玩只显示条件成立的节点。同一节点的多项条件须同时满足；A、B、C 是当日调茶评级，BC 表示 B 或 C。选择之后按对应选项阅读，已作出的选择不会再次弹出。

本稿包含 2026-11-13 人物关系与城市氛围修订。四日按开场、观察、交谈、调茶前、茶后、离店、手账前后阅读。当前新存档的结局顺序是 epilogue.fire → partner、sheltered、fox、ashes 其中一种 → decision → ending；回忆度与共情度决定尾声，执念值决定去留，不弹出最终选择菜单。旧版 common、rescued、missing 和旧结局段落保留给兼容存档，不能与新版本连续阅读。

保留正文中的 {{base}}、{{addon}} 等模板占位符，由游戏在运行时按实际调茶材料替换。乐奈使用内部编号 eri。回忆以节点的时间、地点为准；单次回忆并不自动成为客观证据。

## 正文

### 第一日 杯沿留着一点甜 · 开场（第一日含序章）

序列：`day1.opening`

#### 第一场 灯下没有人

时空：当下 · 黎明前 · 终南山旧路；在场来客：无（舞台只保留立希）。

<!-- node:day1.opening.3bfd5318e4ce.1 -->
节点：`day1.opening.3bfd5318e4ce.1`

**旁白**：夜雨漫过子午道残碑，顺着剥落的唐楷刻痕淌进深泥。碑背那截早与坊网断开的旧线缆裸在雨里，几缕铜丝已被凉水沤得发乌。

<!-- node:day1.opening.82c8c83926cd.1 -->
节点：`day1.opening.82c8c83926cd.1`

**旁白**：立希按住湿冷的碑石，等眼前翻涌的暗斑慢慢退开。她的右手仍死死扣在腰侧，掌下却空无一物。终南山雾之外，龙首原悬着的冷青城光隔着雨幕碎成几截。

<!-- node:day1.opening.71a084f1bdaf.1 -->
节点：`day1.opening.71a084f1bdaf.1`

**旁白**：她踏着碎瓦朝旧支线走了两步，左手竟先于念头向身后探去，五指微弯，掌心朝上，像是早惯了去接谁的衣袖。

<!-- node:day1.opening.2ff445c202ec.1 -->
节点：`day1.opening.2ff445c202ec.1`

**旁白**：只有冷雨落进掌纹。身后空荡荡的，没有人握住。

<!-- node:day1.opening.89ebc8a6417a.1 -->
节点：`day1.opening.89ebc8a6417a.1`

**旁白**：她回过头，死盯着山道尽头那片沉寂的雾林。凉雨在空掌心里积成一汪浅水，顺着发僵的指缝一点点漏回泥地。

<!-- node:day1.opening.92f20d4ffa01.1 -->
节点：`day1.opening.92f20d4ffa01.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“……走岔了？”

<!-- node:day1.opening.d49489601f72.1 -->
节点：`day1.opening.d49489601f72.1`

**旁白**：松影深处漏出一晕暖黄，将湿暗的山雾撕开一小口。低檐下悬着盏旧纸灯，罩面留着细密修补过的裂纹；灯下木门虚掩，山风穿廊而过，门扇却稳稳停在原处。

<!-- node:day1.opening.27eb0b58a99c.1 -->
节点：`day1.opening.27eb0b58a99c.1`

**旁白**：她走近檐下，借着那点发暖的灯晕抬起手，想先看清灯罩究竟是新点上的，还是早在此处燃了许久。

<!-- node:day1.opening.3a57821952ca.1 -->
节点：`day1.opening.3a57821952ca.1`

**旁白**：铜框底沿翘着一根松脱的铁刺。她的指腹极自然地绕过那半寸锋口，稳稳托住灯座，直到指尖传来纸罩的微热，她才发觉自己早已熟知这处暗伤。

<!-- node:day1.opening.dec17b696bf7.1 -->
节点：`day1.opening.dec17b696bf7.1`

**旁白**：她收回手，垂眼打量灯下那道被雨脚浸暗的旧木门槛，靴尖往前试探着迈出半步。

<!-- node:day1.opening.06dcb32ccdc3.1 -->
节点：`day1.opening.06dcb32ccdc3.1`

**旁白**：门槛内侧比外缘磨低了半寸，边角早被潮气顶得微微翘起。她还没来得及低头看清，右脚已先一步抬高跨过，靴底连一星木刺也没蹭着。

<!-- node:day1.opening.ebee0f3ccec4.1 -->
节点：`day1.opening.ebee0f3ccec4.1`

**旁白**：湿透的外衣紧贴肩背，裹着山雾的寒气。她低头扯开沉重的衣襟，顺手摸进翻折的领口内侧。

<!-- node:day1.opening.c121a93d68df.1 -->
节点：`day1.opening.c121a93d68df.1`

**旁白**：洗白的布签上端正写着“椎名立希”，她用拇指狠擦了两下，沉墨纹丝不动。一阵穿堂冷风掠过，颈后那枚旧金属接口遇寒骤缩，她反手死死按住后颈，呼吸猛地窒了半拍。

<!-- node:day1.opening.7811cfd18b84.1 -->
节点：`day1.opening.7811cfd18b84.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“椎名……立希么。”

<!-- node:day1.opening.20588af57eaa.1 -->
节点：`day1.opening.20588af57eaa.1`

**旁白**：她咬着齿关把这四个字完整念了一遍。空荡的旧木厅堂里无人接腔，只有檐外雨珠砸在青瓦上，一声压过一声。

<!-- node:day1.opening.choice-1 -->
节点：`day1.opening.choice-1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**玩家选择：请选择立希的回应**

- `a` 先关门（作用范围：`local`）
  【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】
- `b` 先检查出口（作用范围：`local`）
  【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

<!-- node:day1.opening.094ae99bfde5.1 -->
节点：`day1.opening.094ae99bfde5.1`

**出现条件：在 `day1.opening.choice-1` 选择 `a`。**

**旁白**：她侧身闪进前堂，反手将沉重的木门掩合，却偏在门沿留出一线望得见山路的窄缝。粗木门闩推到最后一寸时腕间骤停，她终究只将门闩虚虚搭上，没彻底落死。

<!-- node:day1.opening.a6f339f04ada.1 -->
节点：`day1.opening.a6f339f04ada.1`

**出现条件：在 `day1.opening.choice-1` 选择 `a`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“……等天亮再说。”

<!-- node:day1.opening.2c0f8e3ea2e5.1 -->
节点：`day1.opening.2c0f8e3ea2e5.1`

**出现条件：在 `day1.opening.choice-1` 选择 `b`。**

**旁白**：她紧贴斑驳漆墙绕过前堂，先验了后门插销，又逐一扣试窗栓。糊纸木窗外横着淋透的柴架，架侧斜斜辟出一条泥泞窄径，直没进漆黑松林深处。

<!-- node:day1.opening.44804770531e.1 -->
节点：`day1.opening.44804770531e.1`

**出现条件：在 `day1.opening.choice-1` 选择 `b`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“后头还有条退路。”

<!-- node:day1.opening.2f21587ac50f.1 -->
节点：`day1.opening.2f21587ac50f.1`

**旁白**：退回灶台边，冷黑的炉膛里连一星余烬也没有。她刚松开死攥了一路的衣摆，僵冷的手指便止不住轻颤，指节磕在陶灶沿上，发出两声干涩轻响。

#### 第二场 多盛的一杯水

时空：当下 · 茶馆灶间；在场来客：无（舞台只保留立希）。

<!-- node:day1.opening.451d4a6ab442.1 -->
节点：`day1.opening.451d4a6ab442.1`

**旁白**：受潮的头一根火柴擦到一半便折断在指间。第二根好不容易蹿起一豆橘焰，她忙用掌心严严拢住，俯下身，屏气贴近灶膛里的干松针与引火草。

<!-- node:day1.opening.e7b39d08ab82.1 -->
节点：`day1.opening.e7b39d08ab82.1`

**旁白**：没等细想，她伸手掀开灶右侧第二块松动地板，熟稔地摸出一截裹着油纸的干银炭。乌炭刚入手，她动作陡然定住，低眼死盯着那块平平无奇的旧木板。

<!-- node:day1.opening.1c9e0831e055.1 -->
节点：`day1.opening.1c9e0831e055.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“这炭……谁藏这儿的？”

<!-- node:day1.opening.ed17d5f03d0d.1 -->
节点：`day1.opening.ed17d5f03d0d.1`

**旁白**：灶肚里橘红火舌蹿起，噼啪舔上熏黑的铜壶底，屋里沉滞的湿寒一点点退了开去。

<!-- node:day1.opening.1373456e83da.1 -->
节点：`day1.opening.1373456e83da.1`

**旁白**：她凭直觉掀开陶缸舀水、从木架取盏，一只稳稳搁在手边，另一只顺手摆到案对面。待她猛然回神，竹水瓢已悬在那只多出来的空杯正上方，水珠欲坠不坠。

<!-- node:day1.opening.95ea6b8cdced.1 -->
节点：`day1.opening.95ea6b8cdced.1`

**旁白**：铜壶渐渐起蟹眼，薄铁壶盖被水汽顶得微跳半寸，发出一声清脆磕响。

<!-- node:day1.opening.23614d59be22.1 -->
节点：`day1.opening.23614d59be22.1`

**旁白**：翻涌的白雾对面忽然探来一只手，不轻不重挡在铜壶柄前。那截微湿的袖口擦过漆案边缘，带起一阵刚浆洗过、还沾着山风潮气的清爽皂角味。

<!-- node:day1.opening.69dd713d44d8.1 -->
节点：`day1.opening.69dd713d44d8.1`

**模糊的声音**：“慢点呀，杯子……”

<!-- node:day1.opening.939b9d925704.1 -->
节点：`day1.opening.939b9d925704.1`

**旁白**：立希喉头一紧，猛地抬眼看向白雾之后。

<!-- node:day1.opening.71529a2bd8da.1 -->
节点：`day1.opening.71529a2bd8da.1`

**旁白**：水汽漫散开去，案对面除了空荡的竹椅便再无一人。她的掌心仍死压在炙热铜壶把上，指节已被烫得通红，却半点没察觉松手。

<!-- node:day1.opening.335dc0203343.1 -->
节点：`day1.opening.335dc0203343.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“……谁在那儿？”

<!-- node:day1.opening.9d6f98dfeba4.1 -->
节点：`day1.opening.9d6f98dfeba4.1`

**旁白**：灶膛里的银炭轻爆出一星火星。她沉着脸搁下铜壶，脊背重重抵住微凉土墙，只盯着杯里晃动的水纹一圈圈停稳。

<!-- node:prologue.cup -->
节点：`prologue.cup`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**玩家选择：请选择立希的回应**

- `a` 收起第二只杯子（作用范围：`local`）
  【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】
- `b` 把第二只杯子倒扣留着（作用范围：`local`）
  【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

<!-- node:day1.opening.37e7f210de8e.1 -->
节点：`day1.opening.37e7f210de8e.1`

**出现条件：在 `prologue.cup` 选择 `a`。**

**旁白**：立希将那只多余的粗陶杯放回原架。杯底离开暗漆案面时，留下一道浅浅水圈；她低头用袖口来回拭了两遍，待木纹干透，才把竹水瓢搁上去。

<!-- node:day1.opening.0d73ded8ee57.1 -->
节点：`day1.opening.0d73ded8ee57.1`

**出现条件：在 `prologue.cup` 选择 `b`。**

**旁白**：她终究没把杯子撤走，只将它稳稳倒扣在干茶巾上。指腹沿着微糙陶底缓缓摩挲了一整圈，直到自己面前那盏热汤渐渐温了，她才端起凑到唇边。

<!-- node:day1.opening.4bd050a6e6b8.1 -->
节点：`day1.opening.4bd050a6e6b8.1`

**旁白**：头一口开水实在烫口，她微微一缩舌尖，掌心却仍贪暖似的紧捧着陶壁不放。糊纸格子窗渐透青白晨光，漏瓦处积下的雨珠坠进门边破碗里，嗒嗒作响。

#### 第三场 空柜与第一声敲门

时空：当下 · 白天至傍晚 · 茶馆；在场来客：无（舞台只保留立希）。

<!-- node:day1.opening.61273a7d19f2.1 -->
节点：`day1.opening.61273a7d19f2.1`

**旁白**：拉开落灰的旧杉木茶柜，隔板上只余成排曾被厚册久压出的浅色木印。立希顺着柜壁摸过，指腹竟在角落勾到一星干脆发白的陈年浆糊。

<!-- node:day1.opening.b50d6e51a475.1 -->
节点：`day1.opening.b50d6e51a475.1`

**旁白**：她将尚能入口的茶包逐一凑近细闻，按味性排在灶边。壁钩悬着柄旧鞘短刀，握柄落进虎口分毫不差，她便移到抬手可取处；待要记账，翻遍三个抽屉却空无一纸。

<!-- node:day1.opening.efa70c040955.1 -->
节点：`day1.opening.efa70c040955.1`

**旁白**：她裁了数张素净的包茶粗纸对折齐整，从柴架抽来麻绳穿钉成薄册。扉页落笔写下“椎名立希”，轮到年月栏却悬腕良久，终究只在底下添了三个字，第一日。

<!-- node:day1.opening.72ffd79da804.1 -->
节点：`day1.opening.72ffd79da804.1`

**旁白**：寡淡的天光缓缓移过空案，从左沿爬到右角。她扫净前堂尘灰，啃了几口硬干粮，不知不觉枕着臂弯在案边小憩片刻；睁眼时，手掌仍牢牢压着那本新钉薄册。

<!-- node:day1.opening.e66e7114c27a.1 -->
节点：`day1.opening.e66e7114c27a.1`

**旁白**：暮色漫上山坡，远处长安城南各坊门的冷青光带依序亮起，隔着残雾明灭不定。门板外忽地传来三声轻叩，停了停，又极克制地补了一下。

<!-- node:day1.opening.0b377d239d83.1 -->
节点：`day1.opening.0b377d239d83.1`

**旁白**：立希闻声起身，下意识先将自己用过的粗陶杯往暗处桌角推了推，腾出半张案面。

<!-- node:day1.opening.32841ff788d5.1 -->
节点：`day1.opening.32841ff788d5.1`

**旁白**：门扉拉开，檐下站着位披素色薄氅的女子，怀里紧抱着方正的靛蓝布包。她没急着抬脚，先在廊石上细细蹭净鞋底泥水，才抬眼望向屋里亮着的炭炉。

#### 第三场 空柜与第一声敲门

时空：当下 · 白天至傍晚 · 茶馆；在场来客：长崎素世。

<!-- node:day1.opening.58e15774255d.1 -->
节点：`day1.opening.58e15774255d.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“打扰了……这个时辰，还能讨杯茶喝么？”

<!-- node:day1.opening.582e429769af.1 -->
节点：`day1.opening.582e429769af.1`

**旁白**：立希偏头瞥了眼灶膛里烧得正稳的暗红炭火，手从门框上放了下来。

<!-- node:day1.opening.b1b88d391afb.1 -->
节点：`day1.opening.b1b88d391afb.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“炉火正旺。先进屋避避风吧。”

#### 第一场 她点的总是那种茶

时空：当下 · 傍晚 · 前堂；在场来客：长崎素世。

<!-- node:day1.opening.a29044fda9d1.1 -->
节点：`day1.opening.a29044fda9d1.1`

**旁白**：素世站在两张椅子之间，双手护着怀里靛蓝布包，目光在两张空座间迟疑掠过，站了半晌也没贸然落座，像是正等谁替她拉开一张。

<!-- node:day1.opening.604e8f956eb0.1 -->
节点：`day1.opening.604e8f956eb0.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“随便挑一张坐吧。”

<!-- node:day1.opening.c224a2858edb.1 -->
节点：`day1.opening.c224a2858edb.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“要温热些、带点清甜的。香气不必太烈，淡淡散着就好。”

<!-- node:day1.opening.7e6d9d4cf557.1 -->
节点：`day1.opening.7e6d9d4cf557.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“想用什么茶底？”

<!-- node:day1.opening.9dca744d1cfd.1 -->
节点：`day1.opening.9dca744d1cfd.1`

**旁白**：素世唇瓣微启，到嘴边的话却又生生咽了回去。她将布包端正搁在膝头，先用左手顺着布纹细细抚平，停了一瞬，又换右手从头理过一遍。

<!-- node:day1.opening.960c44a4e75e.1 -->
节点：`day1.opening.960c44a4e75e.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“从前过来时……总有人替我定好茶底。”

<!-- node:day1.opening.69f730a4037d.1 -->
节点：`day1.opening.69f730a4037d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“这铺子今天才重新开张。”

<!-- node:day1.opening.f3b28ed8eddf.1 -->
节点：`day1.opening.f3b28ed8eddf.1`

**旁白**：素世闻言微怔，静静抬眼望过来。立希错开那道探究的视线，只伸手将案上的粗陶糖罐往她手边推了半寸。

<!-- node:day1.opening.252b802a3abf.1 -->
节点：`day1.opening.252b802a3abf.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“加不加糖？”

<!-- node:day1.opening.f7d3a15a64a8.1 -->
节点：`day1.opening.f7d3a15a64a8.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“不必劳烦。老身近日戒甜。”

<!-- node:day1.opening.98670e62639a.1 -->
节点：`day1.opening.98670e62639a.1`

**旁白**：那声线低沉缓重，竟带着垂暮女子的枯涩沙哑。可话音才落，她自己的手指却像不听使唤似的，已顺势将那只陶糖罐拉回了手边。

<!-- node:day1.opening.ba3c52f93e57.1 -->
节点：`day1.opening.ba3c52f93e57.1`

**旁白**：素世死盯着自己搭在糖罐上的手背，暖黄灯影映在颊边，血色却一点点褪得发白。

<!-- node:day1.opening.7256d60c9f27.1 -->
节点：`day1.opening.7256d60c9f27.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“……抱歉，失态了。”

<!-- node:day1.opening.4b7c605b3181.1 -->
节点：`day1.opening.4b7c605b3181.1`

**旁白**：立希抬眼瞥了她一下，神色未动，也没伸手去把糖罐收回来。

<!-- node:day1.opening.35fe912d18c4.1 -->
节点：`day1.opening.35fe912d18c4.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“罐子先留你手边。想放的时候自己放。”

<!-- node:day1.opening.9906e7195a7c.1 -->
节点：`day1.opening.9906e7195a7c.1`

**旁白**：素世低头避开视线，怀中布包一角散开，飘出一片发暗的旧黄纸边。她慌忙俯身去按，膝上厚册随之滑落；立希探手稳稳接住册页，却避开了她死死压住边料的手背。

<!-- node:day1.opening.f861ce617b97.1 -->
节点：`day1.opening.f861ce617b97.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“那只是废边，没什么用。”

<!-- node:day1.opening.b96c219bf204.1 -->
节点：`day1.opening.b96c219bf204.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“真没用，你按得指节发白干什么？”

<!-- node:day1.opening.c40bbe1260a2.1 -->
节点：`day1.opening.c40bbe1260a2.1`

**旁白**：素世犹豫片刻，才缓缓松开手。灯影下，那方暗黄边料断面细密扎实，两排微微错开的旧针孔正顺着发毛折痕一路延展。

<!-- node:day1.opening.7f67ed3966db.1 -->
节点：`day1.opening.7f67ed3966db.1`

**旁白**：立希伸出指尖轻触其中一处针眼，指腹竟顺着习惯朝外侧空滑了半寸，像在摸索一截早就不在的书脊。

<!-- node:day1.opening.9a8637ea61b9.1 -->
节点：`day1.opening.9a8637ea61b9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“这块原本……要更厚实些？”

<!-- node:day1.opening.ae5d9ca8e0ac.1 -->
节点：`day1.opening.ae5d9ca8e0ac.1`

**旁白**：素世微不可察地一怔，目光顺着那根停在半寸外的手指，缓缓移向立希的脸。

<!-- node:day1.opening.5bf5455121ba.1 -->
节点：`day1.opening.5bf5455121ba.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“光靠指腹……你竟摸得出来？”

### 第一日 杯沿留着一点甜 · 观察旧物

序列：`day1.observation`

#### 第二场 一笔不能修齐的字

时空：当下 · 茶馆桌边；在场来客：长崎素世。

<!-- node:day1.observation.c8e5642e98c0.1 -->
节点：`day1.observation.c8e5642e98c0.1`

**旁白**：素世解开靛蓝包袱，将三份薄厚不一的修复稿在灯下逐一铺开，压纸指法竟一份一变。头一份裁边端正，第二份行间遍布涂改，末一份字迹却急促斜倾，几乎冲出栏线。

<!-- node:day1.observation.e23da32a3f4c.1 -->
节点：`day1.observation.e23da32a3f4c.1`

**旁白**：立希微倾过身，借着暖黄灯影凑近这三卷摊开的旧册，目光先落在了抬头夹签上。

<!-- node:day1.observation.47c9859f6d29.1 -->
节点：`day1.observation.47c9859f6d29.1`

**旁白**：素白夹签上端写着“慈恩寺塔唱和”。三份传本记的是同一回登高，可落到宣纸上，卷里写的风势、长安城郭，还有那位没留姓名的同行人，却篇篇各执一词。

<!-- node:day1.observation.4cef9f7d42b5.1 -->
节点：`day1.observation.4cef9f7d42b5.1`

**旁白**：她的视线滑向册页外侧那道细密托裱接缝，指尖轻碰过微微鼓起的补纸边缘。

<!-- node:day1.observation.0bd9fe9af7e9.1 -->
节点：`day1.observation.0bd9fe9af7e9.1`

**旁白**：同一股细丝线穿过薄厚迥异的旧纸，每一枚针眼都透着刻意迁就的痕迹。立希将两份传本并拢比对，书口边沿严丝合缝，内里行距与字迹却错得南辕北辙。

<!-- node:day1.observation.55a946142386.1 -->
节点：`day1.observation.55a946142386.1`

**旁白**：立希抬起视线，没有再看纸页，转而落在素世悬在册面上方的那双手。

<!-- node:day1.observation.10f37bcb4533.1 -->
节点：`day1.observation.10f37bcb4533.1`

**旁白**：素世瘦削的指节上沾着洗不净的陈年浅墨。指尖点向第三稿时，她手腕猛地一沉一悬，摆出极利落的运笔架势，可笔锋未落，整条小臂却骤然轻颤起来。

<!-- node:day1.observation.f116a615f3d8.1 -->
节点：`day1.observation.f116a615f3d8.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“大慈恩寺藏本院催着要校定稿。异文能归离线库存档，展台上却只准留一份定本。”

<!-- node:day1.observation.0783d1e0342a.1 -->
节点：`day1.observation.0783d1e0342a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你下不去手删？”

<!-- node:day1.observation.d2564eb7cb76.1 -->
节点：`day1.observation.d2564eb7cb76.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“那天登上雁塔的人，各自都真切看见了。”

<!-- node:day1.observation.5d356d539d03.1 -->
节点：`day1.observation.5d356d539d03.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“千把年前的事，你怎么断定？”

<!-- node:day1.observation.65b02ca95019.1 -->
节点：`day1.observation.65b02ca95019.1`

**旁白**：素世指尖停在发黄宣纸上方半寸，既没落下去，也没收回来，在灯影里僵持了许久。

<!-- node:day1.observation.cd30e9bfc8e5.1 -->
节点：`day1.observation.cd30e9bfc8e5.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“我记得那日塔顶风大得吹乱衣袖。可我也记得万里无风，连云都不动。两种记法……全在我脑子里。”

<!-- node:day1.observation.8689a3581b2f.1 -->
节点：`day1.observation.8689a3581b2f.1`

**旁白**：她垂着眼低笑了一声，气息单薄，落进寂静茶堂里，听不出半分暖意。

<!-- node:day1.observation.e016de8f1d34.1 -->
节点：`day1.observation.e016de8f1d34.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“今早我在藏本院里，替一位早已不在的故人握了大半日笔。等放下狼毫，落款时连长崎素世四个字都写歪了。”

<!-- node:day1.observation.f63802f024a0.1 -->
节点：`day1.observation.f63802f024a0.1`

**旁白**：立希没接话，只探手从素世发紧的掌沿底下，将那截已被压卷的脆纸角稳稳抽了回来。

### 第一日 杯沿留着一点甜 · 桌边交谈

序列：`day1.conversation`

#### 桌边交谈

时空：当下 · 茶舍；在场来客：长崎素世。

<!-- node:day1.conversation.choice-3 -->
节点：`day1.conversation.choice-3`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**玩家选择：请选择立希的回应**

- `preserve_variants` 把不同记载分别留下（作用范围：`conversation`）
  【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】
- `ask_witnesses` 先留下还不能替作者回答的地方（作用范围：`conversation`）
  【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

<!-- node:day1.conversation.67e6ca9cf774.1 -->
节点：`day1.conversation.67e6ca9cf774.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `preserve_variants`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“别叠成一摞，压花了字。一张一张摊开。”

<!-- node:day1.conversation.e72e3e5f5729.1 -->
节点：`day1.conversation.e72e3e5f5729.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `preserve_variants`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“要是前后对不上呢？”

<!-- node:day1.conversation.a5f04ab0fd0c.1 -->
节点：`day1.conversation.a5f04ab0fd0c.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `preserve_variants`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“哪两行打架，指出来我看。”

<!-- node:day1.conversation.b3b315371340.1 -->
节点：`day1.conversation.b3b315371340.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `preserve_variants`。**

**旁白**：素世从布包里取出三枚磨圆了边角的旧铜镇纸，顺着纸纹轻轻压平毛边。最末一页的卷角仍翘着，立希没出声，顺手将自己温热的空茶盏搁了上去。

<!-- node:day1.conversation.4099e8569193.1 -->
节点：`day1.conversation.4099e8569193.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `preserve_variants`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“这一行异文……我想替它留着。”

<!-- node:day1.conversation.58495083c236.1 -->
节点：`day1.conversation.58495083c236.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `ask_witnesses`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“行间这一小段，谁后来添上去的？”

<!-- node:day1.conversation.a9aeabe28450.1 -->
节点：`day1.conversation.a9aeabe28450.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `ask_witnesses`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“查不出来。批注写得急，没留落款。”

<!-- node:day1.conversation.7a3a031dd2ed.1 -->
节点：`day1.conversation.7a3a031dd2ed.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `ask_witnesses`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“那就空着。没见着本人点头，谁也没资格替她落笔。”

<!-- node:day1.conversation.25139fe6c887.1 -->
节点：`day1.conversation.25139fe6c887.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `ask_witnesses`。**

**旁白**：素世抽出一枚未署名的素白纸签，笔锋刚落下半画便骤然收住。她取过干净宣条将那点墨痕轻轻掩了，炭笔悬在灯影下良久，终究搁回笔山。

<!-- node:day1.conversation.646ccb777791.1 -->
节点：`day1.conversation.646ccb777791.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `ask_witnesses`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“明早我回院里商量一下，看这份留白的本子能不能先照样交上去。”

<!-- node:day1.conversation.707b6feafcf0.1 -->
节点：`day1.conversation.707b6feafcf0.1`

**旁白**：立希把搭在案沿的手慢慢撤回。低头一瞥，才发觉方才翻挪册页时，自己每回落指都极小心地避开了纸边那排细密旧针孔。

#### 第三场 你想坐哪边

时空：当下 · 茶舍；在场来客：长崎素世。

<!-- node:day1.conversation.3a99080130d5.1 -->
节点：`day1.conversation.3a99080130d5.1`

**旁白**：穿堂山风从门缝钻进来，吹得案上宣纸角哗然一掀。素世本能抬手按住纸边，口中却脱口吐出一句古音苍老、立希全然听不懂的旧谚。

<!-- node:day1.conversation.911e984266be.1 -->
节点：`day1.conversation.911e984266be.1`

**旁白**：那句话的余音散在暖灯下，素世整个人骤然僵住，按在纸上的指节绷紧，好半晌才缓缓抬起眼。

<!-- node:day1.conversation.e1b60a316c80.1 -->
节点：`day1.conversation.e1b60a316c80.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“……在你眼里，我原本该是什么样的人？”

<!-- node:day1.conversation.48cfada9d653.1 -->
节点：`day1.conversation.48cfada9d653.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我头一回见你，怎么知道。”

<!-- node:day1.conversation.09f439cfa0d2.1 -->
节点：`day1.conversation.09f439cfa0d2.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“没关系，你可以猜一猜。”

<!-- node:day1.conversation.3401c345ebb3.1 -->
节点：`day1.conversation.3401c345ebb3.1`

**旁白**：立希没有立刻接话，视线只落回素世手背。第三份稿纸早被镇纸压得服帖平展，她的拇指却仍在那处卷角上一遍遍来回轻摩。

<!-- node:day1.conversation.7abb4f7e25e8.1 -->
节点：`day1.conversation.7abb4f7e25e8.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“你平时大概……”

<!-- node:day1.conversation.ae33255c8a46.1 -->
节点：`day1.conversation.ae33255c8a46.1`

**旁白**：听见开口，素世微驼的脊背蓦地挺直半分，像在等旁人替她画下定论。立希扫过她紧绷的肩线，舌尖一顿，硬生生把后半句吞了回去。

<!-- node:day1.conversation.12ab103b1749.1 -->
节点：`day1.conversation.12ab103b1749.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“坐炉边，还是坐窗边？”

<!-- node:day1.conversation.2cc63a654798.1 -->
节点：`day1.conversation.2cc63a654798.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“……你说什么？”

<!-- node:day1.conversation.5b601447d798.1 -->
节点：`day1.conversation.5b601447d798.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“窗缝漏山风。这两张椅子，你自己挑。”

<!-- node:day1.conversation.40bee33f23b4.1 -->
节点：`day1.conversation.40bee33f23b4.1`

**旁白**：素世看看炭火温热的灶炉，又转眸打量神色平静的立希。立希一左一右将两张旧木椅都稍稍拉开些许，只负手站在一旁，不催也不代她定夺。

<!-- node:day1.conversation.b149ad74c2c6.1 -->
节点：`day1.conversation.b149ad74c2c6.1`

**旁白**：檐外冷风再次掠过窗棂，凉气顺着裙摆漫上来，素世下意识收紧手臂，将靛蓝布包贴紧怀口。

<!-- node:day1.conversation.196ec77143a1.1 -->
节点：`day1.conversation.196ec77143a1.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“坐炉边吧。”

<!-- node:day1.conversation.255aa2ccf77d.1 -->
节点：`day1.conversation.255aa2ccf77d.1`

**旁白**：立希微微颔首，顺手将摊在案外的几卷修复稿往里挪了半尺，好给炭炉腾出暖气。

<!-- node:day1.conversation.75f7146b25b4.1 -->
节点：`day1.conversation.75f7146b25b4.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“坐这头……不会挡你添炭倒水么？”

<!-- node:day1.conversation.d48b60dffab7.1 -->
节点：`day1.conversation.d48b60dffab7.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“地方宽敞，我绕得开。”

<!-- node:day1.conversation.5457cbf611c9.1 -->
节点：`day1.conversation.5457cbf611c9.1`

**旁白**：落座以后，暖意漫上膝头。素世略一迟疑，指尖抵着方才那片发暗的旧黄边料，慢慢推到暖黄灯晕正中。

<!-- node:day1.conversation.abef2c4abfac.1 -->
节点：`day1.conversation.abef2c4abfac.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“这是从前替人修手账时换下来的废边，不算什么古籍，就是寻常本子。内衬特意留得绵薄，因为用本子的人总爱随手对折塞进衣袋。”

<!-- node:day1.conversation.5d6a2057f392.1 -->
节点：`day1.conversation.5d6a2057f392.1`

**旁白**：素世并起食指与中指，在灯下轻巧比划了一记折页手势。漆案阴影里，立希垂在膝侧的手竟也跟着微微一折，顿了顿，才默不作声地松开。

### 第一日 杯沿留着一点甜 · 调茶前

序列：`day1.pre-brew`

#### 第四场 桂花落进白茶

时空：当下 · 灶间与桌边；在场来客：长崎素世。

<!-- node:day1.pre-brew.76d5eea721a4.1 -->
节点：`day1.pre-brew.76d5eea721a4.1`

**旁白**：素世静静望着立希在灶柜间翻拣茶材，待那只装满干桂花的粗纸包露出来时，她的视线头一回定住，迟迟没有挪开。

<!-- node:day1.pre-brew.1f2c84b57dcb.1 -->
节点：`day1.pre-brew.1f2c84b57dcb.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“先闻闻这味行不行。”

<!-- node:day1.pre-brew.aa699e9a079b.1 -->
节点：`day1.pre-brew.aa699e9a079b.1`

**旁白**：立希解开麻绳，将散着淡金碎瓣的纸包推到桌角。素世微微俯身凑近，清甜秋桂香漫过鼻尖；她合眼停了半晌，再睁开时眉心已松了许多。

<!-- node:day1.pre-brew.3a3bf3c80855.1 -->
节点：`day1.pre-brew.3a3bf3c80855.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“……这个香气刚好。”

<!-- node:day1.pre-brew.30002e762948.1 -->
节点：`day1.pre-brew.30002e762948.1`

**旁白**：立希转身取茶，银灰铜匙不慎轻磕在粗陶杯沿，寂静茶堂里顿时荡开一声清脆叮响。

<!-- node:day1.pre-brew.b3d958c97b01.1 -->
节点：`day1.pre-brew.b3d958c97b01.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“慢点呀，杯子都要被你敲醒啦。”

<!-- node:day1.pre-brew.5b125671d896.1 -->
节点：`day1.pre-brew.5b125671d896.1`

**旁白**：那句明快俏皮的尾音落在案上，连素世自己都蓦地僵住了神色。立希腕间猛地一抖，刚提起的铜壶骤然偏斜，几滴沸水登时溅上她的手背。

<!-- node:day1.pre-brew.985de01dd983.1 -->
节点：`day1.pre-brew.985de01dd983.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你方才那句话……”

<!-- node:day1.pre-brew.5811d06f61f8.1 -->
节点：`day1.pre-brew.5811d06f61f8.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“实在抱歉……脑子里太杂，有时会忍不住带出旁人的腔调。”

<!-- node:day1.pre-brew.a99b12db1649.1 -->
节点：`day1.pre-brew.a99b12db1649.1`

**旁白**：立希没再追问，默默将发红的手背浸进陶缸旁凉水盆里。素世也不再多言，悄声将一条叠得方正的素布展开，端正搁在她抬手便能触及的案边。

### 第一日 杯沿留着一点甜 · 茶后与回忆

序列：`day1.post-tea`

#### 茶后的回应

时空：当下 · 茶舍；在场来客：长崎素世。

<!-- node:day1.post-tea.e54aca1bcd19.1 -->
节点：`day1.post-tea.e54aca1bcd19.1`

**出现条件：当日调茶评级为 A。**

**旁白**：白茶映着零星桂瓣在盏里舒展。素世浅啜一小口，紧扣杯沿的指尖缓缓松了力道；再端起细品时，她低眉垂目，不再像进门时那样处处探看立希的脸色。

<!-- node:day1.post-tea.4064d9bc536a.1 -->
节点：`day1.post-tea.4064d9bc536a.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“这一盏……我想自己加一点糖。”

<!-- node:day1.post-tea.4d46ce998178.1 -->
节点：`day1.post-tea.4d46ce998178.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“糖罐就在你手边，随你放。”

<!-- node:day1.post-tea.c4a3a3927592.1 -->
节点：`day1.post-tea.c4a3a3927592.1`

**出现条件：当日调茶评级为 A。**

**旁白**：素世挑起小半匙霜糖落进茶汤，握着竹匙轻搅两圈，沉心抿了一口，细细辨过回甘。

<!-- node:day1.post-tea.c7dcf2a68a14.1 -->
节点：`day1.post-tea.c7dcf2a68a14.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“嗯……这样就很好。”

<!-- node:day1.post-tea.77ec23f5bcc7.1 -->
节点：`day1.post-tea.77ec23f5bcc7.1`

**出现条件：当日调茶评级为 A。**

**旁白**：清甜的桂花暖雾自盏口袅袅浮起，灯光忽地一晃。立希眼前的漆案像是陡然挨近了半尺，一只带着温热气息的手从旁伸出，顺手把她搁在手边的茶匙抢了去。

<!-- node:day1.post-tea.344206456d2e.1 -->
节点：`day1.post-tea.344206456d2e.1`

**出现条件：当日调茶评级为 B。**

**旁白**：素世连着啜了两口茶汤，眉尖微拢，舌尖细细含着那点余韵，像在茫茫雾气里搜寻一缕似曾相识的旧香。

<!-- node:day1.post-tea.91503c483ddf.1 -->
节点：`day1.post-tea.91503c483ddf.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“好像还差了一点儿火候……具体差在哪，我也说不上来。”

<!-- node:day1.post-tea.e4434a74c7e7.1 -->
节点：`day1.post-tea.e4434a74c7e7.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“先凑合喝吧，今天炭火就剩这点劲。”

<!-- node:day1.post-tea.0d3fa8decec5.1 -->
节点：`day1.post-tea.0d3fa8decec5.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“从前那位姑娘……也常说还差一点。”

<!-- node:day1.post-tea.335dc0203343.1 -->
节点：`day1.post-tea.335dc0203343.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“你说谁？”

<!-- node:day1.post-tea.6e3b7c8d859d.1 -->
节点：`day1.post-tea.6e3b7c8d859d.1`

**出现条件：当日调茶评级为 B。**

**旁白**：素世微微摇了摇头，答不出来。茶雾缭绕间，立希耳畔却猛地掠过另一串轻快低笑，近得仿佛就贴在肩侧。

<!-- node:day1.post-tea.28d5556715bf.1 -->
节点：`day1.post-tea.28d5556715bf.1`

**出现条件：当日调茶评级为 C。**

**旁白**：素世双手捧起微温的粗陶杯，唇沿刚沾到一点茶汤，神色便微微一滞，很快又退了开去。

<!-- node:day1.post-tea.ea5f4b0c2962.1 -->
节点：`day1.post-tea.ea5f4b0c2962.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“对不住，我实在辨不清了……今日入口的每一味，都像是替旁人喝过的。”

<!-- node:day1.post-tea.46231544f626.1 -->
节点：`day1.post-tea.46231544f626.1`

**出现条件：当日调茶评级为 C。**

**旁白**：立希眉峰一蹙，话已到了嘴边，探出去的手却在半途拐了弯，转而拎起灶边的白水铜壶。

<!-- node:day1.post-tea.d9840ace1510.1 -->
节点：`day1.post-tea.d9840ace1510.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“先换杯白水润润口。茶搁这儿就行，不必勉强喝完。”

<!-- node:day1.post-tea.32df4c4c77f3.1 -->
节点：`day1.post-tea.32df4c4c77f3.1`

**出现条件：当日调茶评级为 C。**

**旁白**：听见这话，素世一直紧绷着的肩头终于缓缓塌下去半分，低低呼出一口气。

<!-- node:day1.post-tea.30b547294655.1 -->
节点：`day1.post-tea.30b547294655.1`

**出现条件：当日调茶评级为 C。**

**旁白**：将温水推过漆案那一刹，立希腕侧忽然一沉，仿佛被一只并无实形的温热掌心虚虚按住，转瞬便将她拽进发雾旧影里。

#### 第五场 两次都没泡好的茶

时空：过去 · 茶馆灶间；在场来客：千早爱音。

<!-- node:day1.post-tea.3ccd62ed8058.1 -->
节点：`day1.post-tea.3ccd62ed8058.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：山雨初歇，晴光照进半敞格子窗，残珠还顺着瓦檐稀稀落落往下滴。千早爱音咬着笔杆趴在旧漆案上，半个身子几乎严严实实盖住了整张配方草纸。

<!-- node:day1.post-tea.4a404aa5ca64.1 -->
节点：`day1.post-tea.4a404aa5ca64.1`

**出现条件：当日调茶评级为 A。**

**旁白**：灶间炭火烧得噼啪作响，壶嘴顶出一缕白雾。立希拎着刚滚开的铜壶走近，站在案边盯了半晌，手腕悬着却找不着落壶的空当。

<!-- node:day1.post-tea.c75a4d95e9b6.1 -->
节点：`day1.post-tea.c75a4d95e9b6.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“写了半宿，落款落完了没？”

<!-- node:day1.post-tea.27c9025b493a.1 -->
节点：`day1.post-tea.27c9025b493a.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“手拿开，别偷瞄。等我念完再评价。”

<!-- node:day1.post-tea.a4b3fe10c82b.1 -->
节点：`day1.post-tea.a4b3fe10c82b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“谁偷看了，腾地方放壶。”

<!-- node:day1.post-tea.b02d2ec03392.1 -->
节点：`day1.post-tea.b02d2ec03392.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音拿胳膊肘护着薄册，只吝啬地腾出个刚好容下壶底的圆圈，顺势把墨迹未干的纸往怀里一缩。立希眼尖，还是瞥见那行极长的字一路挤到了纸边。

<!-- node:day1.post-tea.6c702c4b5527.1 -->
节点：`day1.post-tea.6c702c4b5527.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“起这么长，你明天自己背得下来？”

<!-- node:day1.post-tea.6d14e28fef1e.1 -->
节点：`day1.post-tea.6d14e28fef1e.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“喂，你连念都没念过一遍好不好！”

<!-- node:day1.post-tea.28ec4f22ade4.1 -->
节点：`day1.post-tea.28ec4f22ade4.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“字太多，嫌长。”

<!-- node:day1.post-tea.3a923934ae73.1 -->
节点：`day1.post-tea.3a923934ae73.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“某人背城南十几个坊门换班表的时候，可没嫌字多。”

<!-- node:day1.post-tea.1d9f557a797a.1 -->
节点：`day1.post-tea.1d9f557a797a.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希刚伸手去拿粗陶杯，茶匙已被爱音抢了先。热汤注满盏沿，茶香混着蜜意浮起；爱音没立刻递过去，反倒捧在唇边轻轻吹散浮沫，眉眼弯着，偏要等她自己伸手讨。

<!-- node:day1.post-tea.e5ec2ec4c36f.1 -->
节点：`day1.post-tea.e5ec2ec4c36f.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“慢点呀，杯子都要被你敲醒啦。”

<!-- node:day1.post-tea.f084c6f0fa14.1 -->
节点：`day1.post-tea.f084c6f0fa14.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希哼了一声，还是伸手接过温热陶杯，低头实实在在灌了一大口。

<!-- node:day1.post-tea.c06d520b9691.1 -->
节点：`day1.post-tea.c06d520b9691.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音双手托着下巴趴到案沿，亮晶晶的眼睛一眨不眨，专等着听她夸。

<!-- node:day1.post-tea.aa4ad8b87d28.1 -->
节点：`day1.post-tea.aa4ad8b87d28.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希咽下茶汤，喉结微动，面无表情地将陶杯稳稳搁回案面，眉梢却没压住地挑了一下。

<!-- node:day1.post-tea.6e45ac3de4ae.1 -->
节点：`day1.post-tea.6e45ac3de4ae.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“怎么样怎么样，够香吧？”

<!-- node:day1.post-tea.cb55476f0f0e.1 -->
节点：`day1.post-tea.cb55476f0f0e.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“你自己尝一口试试。”

<!-- node:day1.post-tea.474c337495e0.1 -->
节点：`day1.post-tea.474c337495e0.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音将信将疑凑过去抿了一小口，唇边得意的笑弧登时定格。她默默把陶杯放回漆案，难得一声没吭，灶间静得只剩炭火噼啪响。

<!-- node:day1.post-tea.1fdb86ce6ebb.1 -->
节点：`day1.post-tea.1fdb86ce6ebb.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“……今天这水，是不是烧少了半瓢？”

<!-- node:day1.post-tea.cc89b2ea6dbd.1 -->
节点：`day1.post-tea.cc89b2ea6dbd.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希懒得拆穿，只拎起案角玻璃量杯慢悠悠转过去。清水留下的水位线明明白白卡在刻痕上，半分没差。

<!-- node:day1.post-tea.7a73594b3064.1 -->
节点：`day1.post-tea.7a73594b3064.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音盯着那道铁证般的刻线看了两秒，心虚地挪开视线，顺手把旁边装干茶的粗纸包飞快又折严实了一层。

<!-- node:day1.post-tea.250453cd0aa0.1 -->
节点：`day1.post-tea.250453cd0aa0.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“我这不是怕白茶味太淡，压不住头一炮嘛。”

<!-- node:day1.post-tea.64750bca1404.1 -->
节点：`day1.post-tea.64750bca1404.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“老实交代，多抓了多少？”

<!-- node:day1.post-tea.96a066cc1aea.1 -->
节点：`day1.post-tea.96a066cc1aea.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“就……一点点。”

<!-- node:day1.post-tea.19cb0468b5c3.1 -->
节点：`day1.post-tea.19cb0468b5c3.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希抱起双臂，一动不动，只拿眼静静盯着她。

<!-- node:day1.post-tea.1a0acd8bde9d.1 -->
节点：`day1.post-tea.1a0acd8bde9d.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“……好吧，两小撮。就两小撮！”

<!-- node:day1.post-tea.1639f0633275.1 -->
节点：`day1.post-tea.1639f0633275.1`

**出现条件：当日调茶评级为 A。**

**旁白**：两人隔着茶雾大眼瞪小眼，爱音终究先绷不住噗嗤笑出声，笑着便要伸手去抽那张工整配方纸毁尸灭迹。立希眼疾手快，一掌按住了纸角。

<!-- node:day1.post-tea.b0d68b998dcc.1 -->
节点：`day1.post-tea.b0d68b998dcc.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“照实记账。下次手痒再多抓，你自己喝完。”

<!-- node:day1.post-tea.b66d95d4ed19.1 -->
节点：`day1.post-tea.b66d95d4ed19.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“不行，我辛辛苦苦起的好名字，可不能配这么苦的汤！”

<!-- node:day1.post-tea.2ee8128effb6.1 -->
节点：`day1.post-tea.2ee8128effb6.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“那就先欠着，名字留给下一壶。”

<!-- node:day1.post-tea.a871af955d5c.1 -->
节点：`day1.post-tea.a871af955d5c.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希嘴上嫌麻烦，身子却已利落转身，往灶膛添了两块炭，重新坐上第二壶山泉。爱音扒着高凳边沿探过半个脑袋，目光黏在火光上。

<!-- node:day1.post-tea.265d1f8cc5e8.1 -->
节点：`day1.post-tea.265d1f8cc5e8.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“炉里的银炭还够烧吗？”

<!-- node:day1.post-tea.786478da501e.1 -->
节点：`day1.post-tea.786478da501e.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“省着点用，正好再够一壶。”

<!-- node:day1.post-tea.7129cfb18e25.1 -->
节点：`day1.post-tea.7129cfb18e25.1`

**出现条件：当日调茶评级为 A。**

**旁白**：第二回两人各守半张草纸，爱音盯茶称，立希控水温。笔锋一路写到中缝撞了车，爱音拿手肘往旁一挤；正闹着，铜壶盖猛震，白雾斜扑上案，墨迹未干的茶名顿时洇开一团。

<!-- node:day1.post-tea.2cd59a9c53b8.1 -->
节点：`day1.post-tea.2cd59a9c53b8.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“完蛋，全糊啦！”

<!-- node:day1.post-tea.b9b58a36c18f.1 -->
节点：`day1.post-tea.b9b58a36c18f.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“墨都没干透，谁让你紧挨壶嘴摆的。”

<!-- node:day1.post-tea.1e03e840b41b.1 -->
节点：`day1.post-tea.1e03e840b41b.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音哭笑不得地捏住纸沿，屏气把洇湿草纸小心托离湿案。立希嘴上还念叨着，手下却已扯来一块干爽素布，稳稳垫进她掌下。

<!-- node:day1.post-tea.921382ad3ea8.1 -->
节点：`day1.post-tea.921382ad3ea8.1`

**出现条件：当日调茶评级为 A。**

**旁白**：第二壶总算不苦了，可茶汤又偏淡半分，桂香仍不及爱音心里盼的那样饱满。她托着粗陶杯漫不经心转了两圈，眼里的亮光悄悄暗了一点。

<!-- node:day1.post-tea.92960c558335.1 -->
节点：`day1.post-tea.92960c558335.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“立希，你说以后真开张了，客人喝完只来这一回怎么办？”

<!-- node:day1.post-tea.e5d2e74e14b3.1 -->
节点：`day1.post-tea.e5d2e74e14b3.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“怕什么，明天我照样喝。”

<!-- node:day1.post-tea.93c2d8900f43.1 -->
节点：`day1.post-tea.93c2d8900f43.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“少赖皮，你本来就住这儿！”

<!-- node:day1.post-tea.4bfb28e8daa5.1 -->
节点：`day1.post-tea.4bfb28e8daa5.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希懒得辩驳，只垂眼就着粗陶杯沿又实诚地抿了一大口，喉间滚过淡淡的桂花暖意。

<!-- node:day1.post-tea.4b57c120e7b2.1 -->
节点：`day1.post-tea.4b57c120e7b2.1`

**出现条件：当日调茶评级为 A。**

**旁白**：看着她这副模样，爱音唇角又慢慢翘起来。她放下茶盏，伸手挪开占地的竹茶篓，拍了拍身旁空出的半截长凳。

<!-- node:day1.post-tea.89b6eca2f41d.1 -->
节点：`day1.post-tea.89b6eca2f41d.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“行吧，那明天试茶时，你可不许再皱眉了。”

<!-- node:day1.post-tea.6879cee705f5.1 -->
节点：`day1.post-tea.6879cee705f5.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希顺势挨着坐过去。爱音顺手替她捋平挽乱的袖口，指尖冷不防磕上藏在里衬的冷铁应急刀，她呼吸微滞一拍，却什么也没说，只把暗色布边仔细折妥。

<!-- node:day1.post-tea.ddc543183c11.1 -->
节点：`day1.post-tea.ddc543183c11.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“藏在袖里……不硌手腕吗？”

<!-- node:day1.post-tea.224472d521bc.1 -->
节点：`day1.post-tea.224472d521bc.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“早习惯了，不碍事。”

<!-- node:day1.post-tea.971b8e37de6c.1 -->
节点：`day1.post-tea.971b8e37de6c.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“睡前记得解下来，别又带着睡觉。”

<!-- node:day1.post-tea.b4321b994b16.1 -->
节点：`day1.post-tea.b4321b994b16.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希低声应了个嗯字，转身去拨炉炭。爱音瞅准空当，飞快把自己完好的陶盏推到她手边，顺手把她那只杯口磕过浅缺的旧杯调了过来。

<!-- node:day1.post-tea.bef0a9d23671.1 -->
节点：`day1.post-tea.bef0a9d23671.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希回过身，视线一眼扫过案上两只陶杯，什么也不问，只利落地一左一右又给换了回来。

<!-- node:day1.post-tea.8b8a441e3b69.1 -->
节点：`day1.post-tea.8b8a441e3b69.1`

**出现条件：当日调茶评级为 A。**

**旁白**：长凳下，爱音没好气地拿膝盖不轻不重撞了她一下。

<!-- node:day1.post-tea.1f258e2edbe0.1 -->
节点：`day1.post-tea.1f258e2edbe0.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“喂，我都亲眼看见你换回去了！”

<!-- node:day1.post-tea.63e159634517.1 -->
节点：`day1.post-tea.63e159634517.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“你偷偷换杯那一下，我也看见了。”

<!-- node:day1.post-tea.c11216555a31.1 -->
节点：`day1.post-tea.c11216555a31.1`

**出现条件：当日调茶评级为 A。**

**旁白**：檐角悬了许久的末一滴雨终于坠落青石。两人谁也没再争那只缺口陶杯，只肩挨着肩在暖炉前静坐片刻；案上被水汽打湿的配方纸渐渐晾干，晕墨处微微起了一道波浪。

<!-- node:day1.post-tea.9a5b2ea94bcd.1 -->
节点：`day1.post-tea.9a5b2ea94bcd.1`

**出现条件：当日调茶评级为 B。**

**旁白**：一张濡湿边角的草纸压在干素布上，满纸密匝字迹一路挤出了栏线。窗边晴光太盛，背光坐着的女孩轮廓发虚，唯独眉眼间的笑影晃得真切。

<!-- node:day1.post-tea.b66d95d4ed19.2 -->
节点：`day1.post-tea.b66d95d4ed19.2`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“不行呀，这个好名字可不能配这么苦的茶。”

<!-- node:day1.post-tea.0fc066ce8bfa.1 -->
节点：`day1.post-tea.0fc066ce8bfa.1`

**出现条件：当日调茶评级为 B。**

**旁白**：立希低头端起陶杯又搁下，画面便骤然跳了一截。再听见那道嗓音时，声源已挪到了身侧，女孩正挨着她同坐一条长凳，膝盖似有若无地贴碰着。

<!-- node:day1.post-tea.89b6eca2f41d.2 -->
节点：`day1.post-tea.89b6eca2f41d.2`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“那说好了，明天试茶你少皱点眉。”

<!-- node:day1.post-tea.90589b4598a8.1 -->
节点：`day1.post-tea.90589b4598a8.1`

**出现条件：当日调茶评级为 B。**

**旁白**：一双温热的手指正低头替她捋平挽乱袖口。立希急着抬眼去辨那张面孔，光影却骤然凝滞，只定格在漆案上两只悄悄换过位置的粗陶杯上。

#### 第五场 两次都没泡好的茶

时空：过去 · 茶馆灶间；在场来客：无（舞台只保留立希）。

<!-- node:day1.post-tea.c9a6d40e2dcd.1 -->
节点：`day1.post-tea.c9a6d40e2dcd.1`

**出现条件：当日调茶评级为 C。**

**旁白**：指节正按在微烫粗陶杯沿，身侧忽地探来一只陌生的手。替她整理袖口时，对方指尖无意磕上布里暗藏的冷铁刀柄，动作顿时微微一滞。

<!-- node:day1.post-tea.8d1485825dba.1 -->
节点：`day1.post-tea.8d1485825dba.1`

**出现条件：当日调茶评级为 C。**

**旁白**：翻涌的桂香白雾里浮着一串含糊轻笑。她看不清对面眉眼，却偏偏记得两人那时挨得极近，近到在长凳上稍一偏身便会撞着对方肩头。

<!-- node:day1.post-tea.dd28e0f1630e.1 -->
节点：`day1.post-tea.dd28e0f1630e.1`

**出现条件：当日调茶评级为 C。**

**旁白**：她下意识抬手去捉那道声影，暖雾骤碎，笑声也在指尖散得无影无踪。

#### 第五场 两次都没泡好的茶

时空：当下 · 茶舍；在场来客：长崎素世。

<!-- node:day1.post-tea.4f811533295a.1 -->
节点：`day1.post-tea.4f811533295a.1`

**旁白**：眼前的晴光与长凳倏然褪去，屋里仍是暮色沉沉。素世仍安静坐在炭炉边，陶盏盖子微微歪着，一缕白汽正顺着隙缝笔直往上冒。

<!-- node:day1.post-tea.8efbf4d23274.1 -->
节点：`day1.post-tea.8efbf4d23274.1`

**旁白**：立希伸手将那枚歪斜陶盖合正，指腹沾上盖钮的一点余热，竟不由自主多停了半拍。

<!-- node:day1.post-tea.25f5e5310729.1 -->
节点：`day1.post-tea.25f5e5310729.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“方才你说的……”

<!-- node:day1.post-tea.2584309d0308.1 -->
节点：`day1.post-tea.2584309d0308.1`

**旁白**：素世听见动静，停下收拾册页的手，静静抬起视线看她。

<!-- node:day1.post-tea.008d1abe660d.1 -->
节点：`day1.post-tea.008d1abe660d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“……算了，没什么。案上那几卷稿纸还没收呢。”

#### 第六场 能修的地方

时空：当下 · 茶馆前堂；在场来客：长崎素世。

<!-- node:day1.post-tea.05b96d17068d.1 -->
节点：`day1.post-tea.05b96d17068d.1`

**旁白**：素世没急着起身，从布包夹层拈出一枚细针与素线，替案上那方毛边散开的旧粗布杯垫补起针脚。纤细棉线绕指两转，线结便被她服帖藏进细密织纹里。

<!-- node:day1.post-tea.d59be1b0f8af.1 -->
节点：`day1.post-tea.d59be1b0f8af.1`

**旁白**：暖黄灯影斜落下来，立希的目光一直静静跟着那两根翻飞起落的瘦削手指。

<!-- node:day1.post-tea.06015a68adc6.1 -->
节点：`day1.post-tea.06015a68adc6.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你方才说的那本手账，也是照这手艺藏线的？”

<!-- node:day1.post-tea.c408e37e3a60.1 -->
节点：`day1.post-tea.c408e37e3a60.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“那本脊背里还衬了一层暗线。我原本想替她裱厚实些，可她说揣在怀里鼓囊囊的不方便。”

<!-- node:day1.post-tea.1ba7725c43b4.1 -->
节点：`day1.post-tea.1ba7725c43b4.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“那个人……叫什么名字？”

<!-- node:day1.post-tea.76f0d2f71cec.1 -->
节点：`day1.post-tea.76f0d2f71cec.1`

**旁白**：素世指尖一挑，将穿过布背的最后一截棉线稳稳拉直绷紧。

<!-- node:day1.post-tea.92051fc27e81.1 -->
节点：`day1.post-tea.92051fc27e81.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“叫千早爱音。”

<!-- node:day1.post-tea.884aa9c4266e.1 -->
节点：`day1.post-tea.884aa9c4266e.1`

**旁白**：四个字落下，整间前堂仿佛一下子静透了，只剩细线擦过粗布经纬时那几声极轻的沙沙响。

<!-- node:day1.post-tea.cb29e1e73750.1 -->
节点：`day1.post-tea.cb29e1e73750.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“听你的神色……你认识她么？”

<!-- node:day1.post-tea.4ffa1790ab63.1 -->
节点：`day1.post-tea.4ffa1790ab63.1`

**旁白**：立希没有立刻答复，目光缓缓越过素世肩头，落在了漆案对面那张空荡荡的旧椅上。

<!-- node:day1.post-tea.8905aca9bef5.1 -->
节点：`day1.post-tea.8905aca9bef5.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“我想认识她。”

<!-- node:day1.post-tea.ddfc43216226.1 -->
节点：`day1.post-tea.ddfc43216226.1`

**旁白**：素世闻言没再深问，只将细针端正搁平在布角上，把那句悬在半空的话无声接住又放下了。

<!-- node:day1.post-tea.02445f9d9538.1 -->
节点：`day1.post-tea.02445f9d9538.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“她前前后后来藏本院修过几回本子，张口闭口都是自己那一位，嘴上怨她闷声不爱讲话，转头又夸她顶顶可靠。絮叨得多了，后来连素不相识的同僚都会顺嘴问上一句。”

<!-- node:day1.post-tea.a73f6549595c.1 -->
节点：`day1.post-tea.a73f6549595c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“她说的……那一位？”

<!-- node:day1.post-tea.2c6b4eb2271d.1 -->
节点：`day1.post-tea.2c6b4eb2271d.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“是她的护卫。也是她喜欢的人。”

<!-- node:day1.post-tea.d7d594ed44a1.1 -->
节点：`day1.post-tea.d7d594ed44a1.1`

**旁白**：立希正伸向陶杯的手骤然定在半空，指尖离温热杯壁只差半寸，却久久没落下去。

<!-- node:day1.post-tea.907c4e75ffa5.1 -->
节点：`day1.post-tea.907c4e75ffa5.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“可惜我没亲眼见过。她每次抱手账来院里，都是独身一人。”

<!-- node:day1.post-tea.5d5eb080e2e6.1 -->
节点：`day1.post-tea.5d5eb080e2e6.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“那本手账，现在落在哪儿了？”

<!-- node:day1.post-tea.757bf40511d4.1 -->
节点：`day1.post-tea.757bf40511d4.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“我不清楚。这片边料是早先换下留着试针脚的，后来她便再没送来修过。”

<!-- node:day1.post-tea.2a03c3d7c39a.1 -->
节点：`day1.post-tea.2a03c3d7c39a.1`

**旁白**：素世咬断余线，指腹细细摩挲过补得平整服帖的粗布杯垫，灯影将她低垂的侧脸映得温和了些。

<!-- node:day1.post-tea.dfefeed89437.1 -->
节点：`day1.post-tea.dfefeed89437.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“若是不嫌打扰，明天我还能再来么？”

<!-- node:day1.post-tea.cc8cf8612838.1 -->
节点：`day1.post-tea.cc8cf8612838.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“想喝茶就推门进来，炉子一直烧着。”

<!-- node:day1.post-tea.119fadebf637.1 -->
节点：`day1.post-tea.119fadebf637.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“那明儿我织块新杯垫带过来。这块边角磨得厉害……实在太旧了。”

<!-- node:day1.post-tea.ba05dadca1e6.1 -->
节点：`day1.post-tea.ba05dadca1e6.1`

**旁白**：嘴上虽嫌太旧，她却并没将那块补好的旧杯垫随手弃下，反倒顺着线脚方方正正叠妥，小心收进了靛蓝布包最里层。

### 第一日 杯沿留着一点甜 · 来客离店

序列：`day1.departure`

#### 第七场 她走后还热着

时空：当下 · 入夜 · 茶馆门前；在场来客：长崎素世。

<!-- node:day1.departure.01daf32a9cae.1 -->
节点：`day1.departure.01daf32a9cae.1`

**旁白**：素世数出茶钱，工整码在案上干爽无水的一角。趁立希低头找零，她又将手探进布包轻触片刻，像想留下什么物件，终究只拈出那把系着旧穗的铜小剪。

<!-- node:day1.departure.926ef4f6c480.1 -->
节点：`day1.departure.926ef4f6c480.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“这把小剪趁手，明天院里修书还要用。”

<!-- node:day1.departure.c08588345b93.1 -->
节点：`day1.departure.c08588345b93.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“嗯，收好吧。”

<!-- node:day1.departure.2407953950d2.1 -->
节点：`day1.departure.2407953950d2.1`

**旁白**：推门入夜，山风骤然掀起素世怀里抱着的修复稿，立希先一步抬臂替她压稳纸角。子午道下方冷不防扫过一道坊卫巡查青光，惨白地刮过湿松梢头，旋即转向另一侧山梁。

<!-- node:day1.departure.c2f812237114.1 -->
节点：`day1.departure.c2f812237114.1`

**旁白**：素世静静立在湿滑石阶下，直到那束冷青光柱彻底没进雾霭深处，才重新抱紧怀里的靛蓝包袱，迈步踏入夜路。

<!-- node:day1.departure.39dd0ae9dcd4.1 -->
节点：`day1.departure.39dd0ae9dcd4.1`

**旁白**：立希抬手已触到了檐下那盏旧纸灯，原本要熄灯关门。见素世的背影在岔路口微微顿了顿，她指尖一转，只将铜灯罩沿略微压低，让一脉暖黄斜斜淌过门前那段坑洼山石。

<!-- node:day1.departure.13f0c1c665a9.1 -->
节点：`day1.departure.13f0c1c665a9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“靠左走半步，右前头雨水冲了个暗坑。”

<!-- node:day1.departure.bac19bbcb5b3.1 -->
节点：`day1.departure.bac19bbcb5b3.1`

**旁白**：雾里的身影回过头，借着那缕暖黄灯影轻轻应了一声，才慢慢隐进松林暗处。

### 第一日 杯沿留着一点甜 · 写手账前

序列：`day1.before-journal`

#### 第八场 两个人写过的位置

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:day1.before-journal.d8a636a7a112.1 -->
节点：`day1.before-journal.d8a636a7a112.1`

**旁白**：后室灯下，那本麻绳穿起的薄册还只寥寥几页。立希端正记下长崎素世，将听来的旧事另起一行；落笔写到“千早爱音”四字时，腕下力道不觉过沉，粗糙纸背竟透出一点深黑墨印。

<!-- node:day1.before-journal.d03da4cd1cc2.1 -->
节点：`day1.before-journal.d03da4cd1cc2.1`

**旁白**：墨迹未干的纸页像在无声发问，今日茶堂里发生的种种，哪些是你亲眼所见，哪些又只是骨肉先一步认出的熟悉？

### 第一日 杯沿留着一点甜 · 写手账后

序列：`day1.after-journal`

#### 今日手记

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:day1.after-journal.424970f02313.1 -->
节点：`day1.after-journal.424970f02313.1`

**旁白**：立希搁下炭笔，重新拉开了那扇空荡的旧杉木茶柜。在成排浅色木印边缘，竟凝着一星极淡旧墨，乍看像被人反复拭过的残留字迹，细瞧又似旧宣纸脱落的纤维。

<!-- node:day1.after-journal.8f716a323eca.1 -->
节点：`day1.after-journal.8f716a323eca.1`

**旁白**：她托着纸灯凑近细辨，勉强认出白茶与桂花几笔残画，其余配比早已漫漶难寻。她提笔把今日试过的方子另抄在新纸上，平整放进柜里，特意让开旁边旧墨痕，也没替谁落款。

<!-- node:day1.after-journal.2237fd0a098f.1 -->
节点：`day1.after-journal.2237fd0a098f.1`

**旁白**：吹灯歇下之前，她的目光又一次停在了那只多出来的粗陶杯上。

<!-- node:day1.after-journal.7850ab9ad8a1.1 -->
节点：`day1.after-journal.7850ab9ad8a1.1`

**出现条件：在 `prologue.cup` 选择 `a`。**

**旁白**：她走过去将它从木架上取下，用茶巾细细拭去杯底落的一层薄灰，稳稳摆回了案角灯影里。

<!-- node:day1.after-journal.2c2f36d11211.1 -->
节点：`day1.after-journal.2c2f36d11211.1`

**出现条件：在 `prologue.cup` 选择 `b`。**

**旁白**：她顺手翻起那只倒扣的粗陶杯，拭净素布上积下的一圈淡水印，仍照原样稳稳搁回原处。

<!-- node:day1.after-journal.9ae22d5211d7.1 -->
节点：`day1.after-journal.9ae22d5211d7.1`

**旁白**：提壶斟水时，这一次，她只给自己面前那只杯子倒了半盏。

<!-- node:day1.after-journal.87bc1e34c3a5.1 -->
节点：`day1.after-journal.87bc1e34c3a5.1`

**旁白**：沉入睡意前，恍惚有根温热手指悄然勾住她的袖边，仿佛连睡熟了也没舍得放开。她怕惊醒旁人，连翻身都放得极轻；待黎明微亮睁眼时，指尖攥着的却只有微凉粗布枕角。

<!-- node:day1.after-journal.065b0b760cd1.1 -->
节点：`day1.after-journal.065b0b760cd1.1`

**旁白**：糊纸窗外，淅沥了一整夜的终南山雨，不知何时停了。

### 第二日 没有签收的回信 · 开场（第一日含序章）

序列：`day2.opening`

#### 第一场 杯垫做歪了

时空：当下 · 第二日傍晚 · 前堂；在场来客：长崎素世。

<!-- node:day2.opening.32b44846d354.1 -->
节点：`day2.opening.32b44846d354.1`

**旁白**：暮色漫进前堂，素世将一块新缝的麻布杯垫平整搁在漆案上，针脚行到半边换过线色。立希拎着茶水走近，垂眼扫了两下。

<!-- node:day2.opening.ffa055300908.1 -->
节点：`day2.opening.ffa055300908.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“左边多出一指。”

<!-- node:day2.opening.32e4d811b5e7.1 -->
节点：`day2.opening.32e4d811b5e7.1`

**旁白**：素世指尖一动，当即探过半张案面，想把那块针脚略歪的布垫收进袖底。

<!-- node:day2.opening.742c6580070f.1 -->
节点：`day2.opening.742c6580070f.1`

**旁白**：粗陶水杯却先一步落了下来，沉甸甸压住杯垫正中，茶水面荡起细纹。

<!-- node:day2.opening.be4f1744e938.1 -->
节点：`day2.opening.be4f1744e938.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“杯底放得稳，水也没漾出去。”

<!-- node:day2.opening.c6b642e45045.1 -->
节点：`day2.opening.c6b642e45045.1`

**旁白**：素世的手悬在温热的陶壁外半寸，停了一息，才沿着布纹缓缓收回膝头。

<!-- node:day2.opening.827c1aa67096.1 -->
节点：`day2.opening.827c1aa67096.1`

**出现条件：状态 `day1_preservation` = `variants`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“手边只剩两股杂色余线。按旧规矩，早该拆净一股重起针的。”

<!-- node:day2.opening.ec25c388ca50.1 -->
节点：`day2.opening.ec25c388ca50.1`

**出现条件：状态 `day1_preservation` = `variants`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“拆了重缝，今儿傍晚赶得及拿来？”

<!-- node:day2.opening.b26eb46fd43b.1 -->
节点：`day2.opening.b26eb46fd43b.1`

**出现条件：状态 `day1_preservation` = `variants`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“那怕是要等到明晚了。”

<!-- node:day2.opening.821c2b61104e.1 -->
节点：`day2.opening.821c2b61104e.1`

**出现条件：状态 `day1_preservation` = `variants`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“今天正缺垫子，将就能用。”

<!-- node:day2.opening.3334be4557dc.1 -->
节点：`day2.opening.3334be4557dc.1`

**出现条件：状态 `day1_preservation` = `consent`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“你若嫌针脚杂乱，我现在带回去拆改，不强留。”

<!-- node:day2.opening.370f64403a03.1 -->
节点：`day2.opening.370f64403a03.1`

**出现条件：状态 `day1_preservation` = `consent`。**

**旁白**：立希没接话，单手捏着陶杯沿往自己跟前拖近两寸，杯底连同麻布垫一块稳稳贴在案上。

<!-- node:day2.opening.e4a9eade1b06.1 -->
节点：`day2.opening.e4a9eade1b06.1`

**出现条件：状态 `day1_preservation` = `consent`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“杯子都压上了，还改什么。”

<!-- node:day2.opening.8adf4d429446.1 -->
节点：`day2.opening.8adf4d429446.1`

**出现条件：状态 `day1_preservation` = `consent`。**

**旁白**：素世凝眸看她片刻，唇角极轻地牵起一点弧度，复又垂手抚平桌边露出的线头。

<!-- node:day2.opening.3695a1c47fcf.1 -->
节点：`day2.opening.3695a1c47fcf.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“今儿还是老位子？”

<!-- node:day2.opening.abf098a0bf9e.1 -->
节点：`day2.opening.abf098a0bf9e.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“借你窗边一角。旧纸都收进油布包了，不占台面。”

<!-- node:day2.opening.414ed89be681.1 -->
节点：`day2.opening.414ed89be681.1`

**旁白**：素世挪去窗畔侧桌，取出绕得齐整的麻线卷。立希顺手揩净主案上的水渍，终南山脚外，长安第一通暮鼓的沉闷回响已顺着夜雾漫了上来。

#### 第二场 收件人不在

时空：当下 · 第二日傍晚 · 前堂；在场来客：长崎素世。

<!-- node:day2.opening.564b50bbb223.1 -->
节点：`day2.opening.564b50bbb223.1`

**旁白**：木门哗啦撞开半扇，山风裹着雨气直灌进堂内，一只水迹淋漓的硬壳防水箱先一步横卡在了门框间。

#### 第二场 收件人不在

时空：当下 · 第二日傍晚 · 前堂；在场来客：乐奈。

<!-- node:day2.opening.50932a40babc.1 -->
节点：`day2.opening.50932a40babc.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“借过一下……别搭手，我自己搬得动。”

<!-- node:day2.opening.4cfb6089ec5c.1 -->
节点：`day2.opening.4cfb6089ec5c.1`

**旁白**：乐奈拧身把沉甸甸的防水储物箱拖过门槛，磨损的助跑义足磕在青砖上发出一声闷响。液态金属雨衣领口下闪过一缕冷蓝路线纹身，她反手一按，利落切断了投影。

<!-- node:day2.opening.b3115d6abf3b.1 -->
节点：`day2.opening.b3115d6abf3b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“那边有空凳，先歇脚。”

<!-- node:day2.opening.6f63b93b0ae0.1 -->
节点：`day2.opening.6f63b93b0ae0.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“不坐了，赶着交件。千早爱音在不在？”

<!-- node:day2.opening.ca26ce510660.1 -->
节点：`day2.opening.ca26ce510660.1`

**旁白**：立希揩拭茶盘的手陡地定在半空，湿麻布贴着木沿，一滴水珠慢慢坠落下来。

<!-- node:day2.opening.e28412374351.1 -->
节点：`day2.opening.e28412374351.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“西市发过来的急件，单子上写死本人亲收。”

<!-- node:day2.opening.2c2d85fea9e0.1 -->
节点：`day2.opening.2c2d85fea9e0.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“人不在店里。”

<!-- node:day2.opening.fe2d9ff5e972.1 -->
节点：`day2.opening.fe2d9ff5e972.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“那她几时回来？单子快逾期了。”

<!-- node:day2.opening.66d3a151e070.1 -->
节点：`day2.opening.66d3a151e070.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“说不准。”

<!-- node:day2.opening.fd794b74eb79.1 -->
节点：`day2.opening.fd794b74eb79.1`

**旁白**：乐奈眉头一拧，视线越过立希肩头扫向幽暗的后室帘幕，又缓缓落回主案对面那只空着的粗陶茶杯。

<!-- node:day2.opening.03555aa88e1c.1 -->
节点：`day2.opening.03555aa88e1c.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我上回跑这条线，看店的不是你。”

<!-- node:day2.opening.5e813b240451.1 -->
节点：`day2.opening.5e813b240451.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我也在找她下落。”

<!-- node:day2.opening.90aa1710d45f.1 -->
节点：`day2.opening.90aa1710d45f.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“行，那你先替我捎句话。就说西市神行客驿的乐奈来过，旧件一直没退驿。她一听就懂。”

<!-- node:day2.opening.7a5a548ebaa3.1 -->
节点：`day2.opening.7a5a548ebaa3.1`

**旁白**：立希站在灯影里没有应声，也没有伸手。乐奈扣着防水箱提带，指节在冷湿雨气中越攥越白。

<!-- node:day2.opening.4a67251595ff.1 -->
节点：`day2.opening.4a67251595ff.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我躲着城南巡检绕了三条暗道上来，连一句口信都不肯代传？”

<!-- node:day2.opening.667acde5bce7.1 -->
节点：`day2.opening.667acde5bce7.1`

**旁白**：立希没辩驳，只走上前，把正对着大门的那张旧木椅往旁侧挪开半步，空出靠墙避风的一角，恰好能将防水箱顺手贴在脚边。

<!-- node:day2.opening.ff18ffa7c554.1 -->
节点：`day2.opening.ff18ffa7c554.1`

**旁白**：乐奈盯住那个分毫不差的空位，原本冲到嘴边的硬话陡然卡在喉间，连呼吸都轻了一拍。

<!-- node:day2.opening.74e6762e6cd6.1 -->
节点：`day2.opening.74e6762e6cd6.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“……你叫什么名字？”

<!-- node:day2.opening.8d15b883671a.1 -->
节点：`day2.opening.8d15b883671a.1`

**旁白**：立希手指没经思索便按上衣领内侧，指腹隔着粗布压住那截发硬的布签。

<!-- node:day2.opening.cbbe0cef1313.1 -->
节点：`day2.opening.cbbe0cef1313.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“……椎名立希。”

<!-- node:day2.opening.df9a2f4c5a15.1 -->
节点：`day2.opening.df9a2f4c5a15.1`

**旁白**：乐奈嘴唇微张，方才在门口那股带刺的利落劲头一下泄得干干净净，再开口时声线发哑。

<!-- node:day2.opening.9532eb73ed3c.1 -->
节点：`day2.opening.9532eb73ed3c.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“你再念一遍。”

<!-- node:day2.opening.6b9740888296.1 -->
节点：`day2.opening.6b9740888296.1`

**旁白**：立希把那四个字又平平淡淡复述一遍，见她脸色发白，停了半息又补出一句。

<!-- node:day2.opening.547b3c156b87.1 -->
节点：`day2.opening.547b3c156b87.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“名字还认得。别的旧事，我记不清了。”

<!-- node:day2.opening.b37f7d0a66e6.1 -->
节点：`day2.opening.b37f7d0a66e6.1`

**旁白**：乐奈眼底晃了晃，这才顺着立希让出的位置慢慢落座。可她仍没松开那只滴水的硬箱，反倒抱上膝头，双臂死死环住。

### 第二日 没有签收的回信 · 观察旧物

序列：`day2.observation`

#### 第三场 哪一回走过这里

时空：当下 · 茶馆桌边；在场来客：乐奈。

<!-- node:day2.observation.6f92554e43e2.1 -->
节点：`day2.observation.6f92554e43e2.1`

**旁白**：立希收回茶布，目光顺着暖黄灯影落向乐奈抱在怀里的那枚旧铜箱扣。

<!-- node:day2.observation.371e80cf3875.1 -->
节点：`day2.observation.371e80cf3875.1`

**旁白**：铜扣常年经手，边缘早磨出一层暗亮包浆。扣环内侧藏着枚手工缝死的旧绳结，丝线虽已水洗褪色，收尾处的针脚却密实工整，一丝未散。

<!-- node:day2.observation.cd5c1dcc78f2.1 -->
节点：`day2.observation.cd5c1dcc78f2.1`

**旁白**：视线再往下挪，乐奈垂在椅侧的那条腿始终虚悬半分，连脚掌都不敢实打实落平。

<!-- node:day2.observation.e79ffb3cd14a.1 -->
节点：`day2.observation.e79ffb3cd14a.1`

**旁白**：助跑义足膝侧的合金卡箍已磨出白痕，乐奈不动声色把重心压去另一条腿。一察觉立希的目光扫过来，她手腕一抖，慌忙把湿裤脚往下扯直盖住。

<!-- node:day2.observation.a7aa732c6003.1 -->
节点：`day2.observation.a7aa732c6003.1`

**旁白**：乐奈拧开防水箱半边锁舌，盒盖掀开一条窄缝，灯色倾进暗漆箱腹，照出分置上下的两层纸件。

<!-- node:day2.observation.211ebf028c5d.1 -->
节点：`day2.observation.211ebf028c5d.1`

**旁白**：上层横着一封新缄的私信，下层隔板压着份泛黄的旧家书副本。副本旁夹着未来展馆的送达说明，信末私人姓名被冷冰冰归进无从核验一栏。

### 第二日 没有签收的回信 · 桌边交谈

序列：`day2.conversation`

#### 桌边交谈

时空：当下 · 茶舍；在场来客：乐奈。

<!-- node:day2.conversation.b68a50b129ae.1 -->
节点：`day2.conversation.b68a50b129ae.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“底下那份旧抄本，也是要送的件？”

<!-- node:day2.conversation.d954b20ede84.1 -->
节点：`day2.conversation.d954b20ede84.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“西市有人塞我的急件，从体验馆夹出来的。756 年那会儿的旧家书，写信的人没等来回音，展馆导览倒省事，三句话就翻篇成‘秩序恢复’。”

<!-- node:day2.conversation.5c510fba029a.1 -->
节点：`day2.conversation.5c510fba029a.1`

**旁白**：她摘掉沾满水珠的半指手套，用掌根把那张浸了湿气的旧抄件压在温热的漆案上，指节蹭过发脆的折痕，力道竟比平时轻了半分。

<!-- node:day2.conversation.c3c2602c23a2.1 -->
节点：`day2.conversation.c3c2602c23a2.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“先搁外侧，别跟我要交的那封混串了。”

<!-- node:day2.conversation.77e664eeef39.1 -->
节点：`day2.conversation.77e664eeef39.1`

**旁白**：乐奈拉开液态金属雨衣内袋，抽出一张折得起毛的防水路线图摊上漆案。立希刚垂眼扫过纸面，视线便钉死在一处被炭笔狠狠涂黑的岔口。

<!-- node:day2.conversation.58bd144f4449.1 -->
节点：`day2.conversation.58bd144f4449.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“这岔口不能钻。再往里走全是维护槽，积水深，卡腿。”

<!-- node:day2.conversation.7ff7ba0259b9.1 -->
节点：`day2.conversation.7ff7ba0259b9.1`

**旁白**：乐奈动作一顿，骤然抬眼看向立希。雨衣领口滴落的水珠顺着发光路线纹身滑进衣襟，她眉梢微挑，像在掂量眼前人究竟是谁。

<!-- node:day2.conversation.828068370957.1 -->
节点：`day2.conversation.828068370957.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“怎么，我说岔了？”

<!-- node:day2.conversation.7bccdfc8674e.1 -->
节点：`day2.conversation.7bccdfc8674e.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“现在早铺平能走车了。槽顶没封死、只能趟水钻进去那是几年前的旧路况，你倒记得比驿站老图还细。”

<!-- node:day2.conversation.d4b5113bf0a2.1 -->
节点：`day2.conversation.d4b5113bf0a2.1`

**旁白**：乐奈并起两根沾着雨气的指节，沿着纸上交错的红黑墨痕，利落地划开前后两条旧线。

<!-- node:day2.conversation.56b0ff208044.1 -->
节点：`day2.conversation.56b0ff208044.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“最早出城那截我没赶上，只听她提过一嘴。图上画的是后来那回，你们在西市外围又遭人咬尾，是我贴着暗渠领的路。”

<!-- node:day2.conversation.2c63a061952f.1 -->
节点：`day2.conversation.2c63a061952f.1`

**旁白**：立希垂首凝望纸面，干燥指腹无意识抵住那个涂黑岔口，像隔着油纸去按一块早被抹平的旧疤。

<!-- node:day2.conversation.c9edd1013b56.1 -->
节点：`day2.conversation.c9edd1013b56.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“当初怎么会找上你带路？”

<!-- node:day2.conversation.2a07e5148a39.1 -->
节点：`day2.conversation.2a07e5148a39.1`

**旁白**：乐奈没急着答话，转手探进箱扣内侧。那枚褪色旧结缠得极紧，她绕着铜环耐心地解了三四圈，才小心捧进掌心。

<!-- node:day2.conversation.c778b0ab2a98.1 -->
节点：`day2.conversation.c778b0ab2a98.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“我娘早年撞见过常辉暗里押人。没过两天他们就摸上门，嘴上说替她稳神治病。等‘治’完，她连自家坊门都不认得，半夜光着脚总往外闯。”

<!-- node:day2.conversation.8e2044bb9228.1 -->
节点：`day2.conversation.8e2044bb9228.1`

**旁白**：乐奈垂下头去拨弄旧结垂下的细流苏，潮湿的丝缕偏粘着指肚，越理越缠成一团，她只好停了手。

<!-- node:day2.conversation.cad171565653.1 -->
节点：`day2.conversation.cad171565653.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“我扛着她连夜跑出西市。撞见你们那晚，她连冷热都分不清。爱音没嫌烦，按着她坐下，冷茶热水一样样试，后来我娘居然能安稳睡整宿了。”

<!-- node:day2.conversation.6fb99be8bc57.1 -->
节点：`day2.conversation.6fb99be8bc57.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“那她的旧事，后来全记起来了？”

<!-- node:day2.conversation.13b72dd5eb1e.1 -->
节点：`day2.conversation.13b72dd5eb1e.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“没。”

<!-- node:day2.conversation.0d523ec5c077.1 -->
节点：`day2.conversation.0d523ec5c077.1`

**旁白**：这一个字吐得极快，仿佛早背熟了应付盘问的口供；话音落定，她的语速才一点点沉缓下来。

<!-- node:day2.conversation.00efbbd0ef8f.1 -->
节点：`day2.conversation.00efbbd0ef8f.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“缺掉的那截，怎么复述都像在讲外人的事。不过她如今能捏针缝活了。这枚护身结拆了重编三回，才收得这么紧实。”

<!-- node:day2.conversation.05a60deca6da.1 -->
节点：`day2.conversation.05a60deca6da.1`

**旁白**：立希只盯着那枚磨褪了色的绳结，双臂平搁案沿，没有贸然伸手去碰。

<!-- node:day2.conversation.30234ff68eb9.1 -->
节点：`day2.conversation.30234ff68eb9.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“后来替你们领道，纯粹是西市往南那些破沟我跑熟了，刚好顺脚。哪有外头传得那么玄乎。”

<!-- node:day2.conversation.983b7df29394.1 -->
节点：`day2.conversation.983b7df29394.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“长安暗道再多，追兵压在后头还肯领人走，这就已经够难了。”

<!-- node:day2.conversation.767462c96f29.1 -->
节点：`day2.conversation.767462c96f29.1`

**旁白**：话音刚落，乐奈指头猛地攥紧防水箱背带，从碎发掩着的耳廓到后颈，热意不受控地一点点染红。

<!-- node:day2.conversation.b2d682d38819.1 -->
节点：`day2.conversation.b2d682d38819.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“少夸人……那晚涵洞塌了两段，我只是提前自己趟过一趟。”

<!-- node:day2.conversation.74014b28d126.1 -->
节点：`day2.conversation.74014b28d126.1`

**旁白**：说完她索性低下头去抠防水箱的铜扣，声音压得又低又快，顺着雨衣领口咕哝出后半句。

<!-- node:day2.conversation.c9db947e9c36.1 -->
节点：`day2.conversation.c9db947e9c36.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“心里有底，才敢领你们钻。”

### 第二日 没有签收的回信 · 调茶前

序列：`day2.pre-brew`

#### 第四场 先喝一点再拆箱

时空：当下 · 灶间与桌边；在场来客：乐奈。

<!-- node:day2.pre-brew.6c58f37003a5.1 -->
节点：`day2.pre-brew.6c58f37003a5.1`

**旁白**：立希抬眼瞥过案下，乐奈那条装了义足的腿正硬顶着几十斤防水箱，膝侧卡箍微微发颤。

<!-- node:day2.pre-brew.eb3546f172cc.1 -->
节点：`day2.pre-brew.eb3546f172cc.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“箱子卸地上。义足压麻了待会儿怎么下山。”

<!-- node:day2.pre-brew.51464eda8831.1 -->
节点：`day2.pre-brew.51464eda8831.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“不用麻烦，歇两口我就得赶路。”

<!-- node:day2.pre-brew.e518be259e4b.1 -->
节点：`day2.pre-brew.e518be259e4b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“喝口热的再走，不差这点时间。想喝什么味？”

<!-- node:day2.pre-brew.efae2d5185b8.1 -->
节点：`day2.pre-brew.efae2d5185b8.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“甜一点的。”

<!-- node:day2.pre-brew.7876f371ca45.1 -->
节点：`day2.pre-brew.7876f371ca45.1`

**旁白**：话刚出口，乐奈瞄见炭灶上铜壶正咕嘟冒汽、茶具码得满满当当，耳根一热又忙改口。

<!-- node:day2.pre-brew.c74dc2aa8572.1 -->
节点：`day2.pre-brew.c74dc2aa8572.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“其实随便泡点什么都行，能暖胃就行。”

<!-- node:day2.pre-brew.3b98c69c7d5e.1 -->
节点：`day2.pre-brew.3b98c69c7d5e.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“就按你头一句说的来。”

<!-- node:day2.pre-brew.96b2592e9ea6.1 -->
节点：`day2.pre-brew.96b2592e9ea6.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“……那就甜一点。别泡太烫，我赶着喝。”

<!-- node:day2.pre-brew.3f8b4641bcfa.1 -->
节点：`day2.pre-brew.3f8b4641bcfa.1`

**旁白**：立希把琥珀色蜂蜜陶罐推到乐奈视野正中，木匙舀起稠厚一勺悬在碗沿，见乐奈颔首，才松腕落进热汤。

### 第二日 没有签收的回信 · 茶后与回忆

序列：`day2.post-tea`

#### 茶后的回应

时空：当下 · 茶舍；在场来客：乐奈。

<!-- node:day2.post-tea.12342979a9c2.1 -->
节点：`day2.post-tea.12342979a9c2.1`

**出现条件：当日调茶评级为 A。**

**旁白**：温甜的红茶刚润过喉咙，乐奈绷紧的肩线微微一松，往椅背靠去半分。她终于肯将沉重的防水箱卸落脚边，雨衣胸口还留着两道深压出的折痕。

<!-- node:day2.post-tea.ed1265696142.1 -->
节点：`day2.post-tea.ed1265696142.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“说来丢人，我以前挺怵见她的。跑单路上在心里打好一肚子腹稿，真站到茶馆门口，嘴里只剩一句‘签哪儿’。”

<!-- node:day2.post-tea.c5cd781f1663.1 -->
节点：`day2.post-tea.c5cd781f1663.1`

**出现条件：当日调茶评级为 A。**

**旁白**：乐奈自嘲似地扯了扯嘴角，笑意却没撑过一息，很快低眼盯着盏中摇晃的琥珀茶色。

<!-- node:day2.post-tea.9fa421f7c226.1 -->
节点：`day2.post-tea.9fa421f7c226.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“这回我全落纸上了。纸又不长嘴，不会盯着我催下一单。”

<!-- node:day2.post-tea.bd487465d57b.1 -->
节点：`day2.post-tea.bd487465d57b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“你自己写了信？”

<!-- node:day2.post-tea.4d4e852c6a74.1 -->
节点：`day2.post-tea.4d4e852c6a74.1`

**出现条件：当日调茶评级为 A。**

**旁白**：乐奈闷声点头，粗粝的大拇指却下意识按在信封左下角，将自己那一笔一划写下的署名遮得严严实实。

<!-- node:day2.post-tea.d988042d9ae0.1 -->
节点：`day2.post-tea.d988042d9ae0.1`

**出现条件：当日调茶评级为 B。**

**旁白**：乐奈双手拢着温热的粗陶盏，还是没彻底松劲，只把防水箱贴着膝侧挪近几分，小指仍勾着铜扣。

<!-- node:day2.post-tea.a072020ec76f.1 -->
节点：`day2.post-tea.a072020ec76f.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我娘反复叮嘱，这枚护身结一定要亲手递过去。她腿脚不稳出不了西市，托我代她道声谢。”

<!-- node:day2.post-tea.f083cdd90825.1 -->
节点：`day2.post-tea.f083cdd90825.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“里头还带了你自己的话？”

<!-- node:day2.post-tea.f0f5d26deebd.1 -->
节点：`day2.post-tea.f0f5d26deebd.1`

**出现条件：当日调茶评级为 B。**

**旁白**：乐奈闻言飞快抬眼瞥了立希一下，耳尖微热，转瞬又把目光别向窗外黑沉沉的山雾。

<!-- node:day2.post-tea.173563e564e5.1 -->
节点：`day2.post-tea.173563e564e5.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“都在封口里头。规矩懂吧，不准私拆。”

<!-- node:day2.post-tea.55cce56d7720.1 -->
节点：`day2.post-tea.55cce56d7720.1`

**出现条件：当日调茶评级为 B。**

**旁白**：立希颔首应下，指腹无意擦过杯柄上凝着的一点冷湿水汽。刹那间，远比檐外更密的暴雨声轰然压进耳膜。

<!-- node:day2.post-tea.68283ccf7a4f.1 -->
节点：`day2.post-tea.68283ccf7a4f.1`

**出现条件：当日调茶评级为 C。**

**旁白**：乐奈浅抿一口，喉结倏地一僵，眼底掠过一丝发涩的迟疑，可她还是硬着头皮要再端杯。立希看在眼里，抬指轻叩两下漆案。

<!-- node:day2.post-tea.2b6d415deb28.1 -->
节点：`day2.post-tea.2b6d415deb28.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“难喝就搁下，不必硬咽。”

<!-- node:day2.post-tea.859b58cc201f.1 -->
节点：`day2.post-tea.859b58cc201f.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“你费工夫泡都泡好了……”

<!-- node:day2.post-tea.dd7bde4ab8de.1 -->
节点：`day2.post-tea.dd7bde4ab8de.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“你咬牙替我喝干，我也摸不清哪一步泡砸了。”

<!-- node:day2.post-tea.d94130f71f8d.1 -->
节点：`day2.post-tea.d94130f71f8d.1`

**出现条件：当日调茶评级为 C。**

**旁白**：乐奈愣了愣，到底松开抿紧的唇角，迟疑着将那只陶杯轻轻放回杯垫。

<!-- node:day2.post-tea.0886166dcd91.1 -->
节点：`day2.post-tea.0886166dcd91.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“确实过火了……甜得发腻，我现在满嘴都是这股重味儿。”

<!-- node:day2.post-tea.3d17278a6ca9.1 -->
节点：`day2.post-tea.3d17278a6ca9.1`

**出现条件：当日调茶评级为 C。**

**旁白**：立希转身换来一盏清温白水推到她手边。乐奈低头小口漱去涩意，紧绷的肩膀总算松了下来。

<!-- node:day2.post-tea.0aae2eb26b4e.1 -->
节点：`day2.post-tea.0aae2eb26b4e.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“其实这封信是我私下想送的。她压根没派单让我跑这一趟。”

<!-- node:day2.post-tea.ca0636b4ae9f.1 -->
节点：`day2.post-tea.ca0636b4ae9f.1`

**出现条件：当日调茶评级为 C。**

**旁白**：液态雨衣下摆淌落的冷水一滴滴砸进檐下接水陶碗，清脆敲击声渐次拉长、重叠，与另一场旧年暴雨严丝合缝地并在一处。

#### 第五场 窄檐下不用报时

时空：过去 · 西市至城南旧路；在场来客：千早爱音。

<!-- node:day2.post-tea.ca8055f8b505.1 -->
节点：`day2.post-tea.ca8055f8b505.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**旁白**：冷雨冲刷着西市闭户的湿木门板，泛出青灰水光。立希贴墙急行，几步便回头确认爱音的身影；远处坊门高处，一圈宵禁冷灯正次第熄灭。

<!-- node:day2.post-tea.db39a95e731e.1 -->
节点：`day2.post-tea.db39a95e731e.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“坊禁只剩半刻。撑到前头巷口就能换暗道。”

<!-- node:day2.post-tea.0386e023c637.1 -->
节点：`day2.post-tea.0386e023c637.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“骗人，三步前你才报过还有整整一刻。”

<!-- node:day2.post-tea.db44cc9ef80e.1 -->
节点：`day2.post-tea.db44cc9ef80e.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“别停，跟紧。”

<!-- node:day2.post-tea.586aa36ebd35.1 -->
节点：`day2.post-tea.586aa36ebd35.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音却偏偏刹住步子钻进窄檐，顺手卸下肩上布包，指尖一绕，故意将两根湿漉漉的扣带绞成了死结。

<!-- node:day2.post-tea.7a3abc764659.1 -->
节点：`day2.post-tea.7a3abc764659.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“等等嘛，雨泼进包缝了，里头茶叶全要受潮。”

<!-- node:day2.post-tea.71bd368fc46e.1 -->
节点：`day2.post-tea.71bd368fc46e.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希皱眉折返去帮她拆结，指尖刚触到铜扣便微颤落空。爱音借着坊巷残灯看清她手背渗出的热汗，眼波一沉，顺势把布包往门里一推。

<!-- node:day2.post-tea.5aeb510edddc.1 -->
节点：`day2.post-tea.5aeb510edddc.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“包放里头就行。你靠过来，先坐下喘口气。”

<!-- node:day2.post-tea.b408805769be.1 -->
节点：`day2.post-tea.b408805769be.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“这檐口太浅，巡灯一扫就露。”

<!-- node:day2.post-tea.506a60f195a9.1 -->
节点：`day2.post-tea.506a60f195a9.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“你撑着腿直挺挺站外头，才更容易招眼。”

<!-- node:day2.post-tea.3e55dfd24676.1 -->
节点：`day2.post-tea.3e55dfd24676.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音利落翻出一块干爽细布按进立希掌心。立希横臂想将她往门板深处护去，脚下刚挪动一步，身形却控制不住地猛然一晃。

<!-- node:day2.post-tea.d8eff391966f.1 -->
节点：`day2.post-tea.d8eff391966f.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音眼疾手快揽住她微倾的臂膀，唇角方才故意装出的几分轻松瞬间褪得一干二净。

<!-- node:day2.post-tea.ac1fd0949bf9.1 -->
节点：`day2.post-tea.ac1fd0949bf9.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“烧得这么厉害，什么时候开始的？”

<!-- node:day2.post-tea.1e9d91183d1d.1 -->
节点：`day2.post-tea.1e9d91183d1d.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“……出西市坊门之前。”

<!-- node:day2.post-tea.576a77bef000.1 -->
节点：`day2.post-tea.576a77bef000.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“出西市之前？那你方才一路上还嘴硬说没事。”

<!-- node:day2.post-tea.c9e33dd2bd1f.1 -->
节点：`day2.post-tea.c9e33dd2bd1f.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“撑得住，还能走。”

<!-- node:day2.post-tea.3f7fe8af31e0.1 -->
节点：`day2.post-tea.3f7fe8af31e0.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音没跟她争，踮脚拿干布仔仔细细揩去她额角淌下的冷汗，再拧开行军水壶塞进她发紧的掌心。

<!-- node:day2.post-tea.cfdb4742ce25.1 -->
节点：`day2.post-tea.cfdb4742ce25.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**千早爱音**：“老实喝两口。巷口我替你盯着。”

<!-- node:day2.post-tea.ede0c7109289.1 -->
节点：`day2.post-tea.ede0c7109289.1`

**出现条件：当日调茶评级为 A。**

**旁白**：远处坊门落锁的嗡鸣顺着雨幕碾过，爱音双肩猛地一缩，指尖死死攥住立希湿透的袖口。立希只抬眼望她，既不催促也不抽手，直待她稳住呼吸自行松开。

<!-- node:day2.post-tea.eb728e40be2b.1 -->
节点：`day2.post-tea.eb728e40be2b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**千早爱音**：“你看积水全往北斜。那条低巷刚有人趟过，这么急的雨都没把泥脚印冲净。”

<!-- node:day2.post-tea.5eed7e71ed4b.1 -->
节点：`day2.post-tea.5eed7e71ed4b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“前面连着排水维护口。想避开他们，得绕城南旧线。”

<!-- node:day2.post-tea.be0eab6f2f90.1 -->
节点：`day2.post-tea.be0eab6f2f90.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“行，听你的，我们绕。”

<!-- node:day2.post-tea.0b173b00e6d5.1 -->
节点：`day2.post-tea.0b173b00e6d5.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音接过沉甸甸的铜水壶晃了晃，旋紧塞子前只浅浅润了半口，把余下的仍留给立希。

<!-- node:day2.post-tea.816eaf348473.1 -->
节点：`day2.post-tea.816eaf348473.1`

**出现条件：当日调茶评级为 A。**

**旁白**：旧铺屋檐实在太窄，两人并肩避雨，湿布裤脚下的膝盖微微抵在一起。立希目光紧锁巷口暗影，爱音望了片刻雨帘，忽而伸指比画起门板内侧那方干爽空地。

<!-- node:day2.post-tea.2d72bd1d6640.1 -->
节点：`day2.post-tea.2d72bd1d6640.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“雨下成这样，你在比画什么？”

<!-- node:day2.post-tea.843993cea05b.1 -->
节点：`day2.post-tea.843993cea05b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“茶案摆在这个进深正好，坐着能听檐前落雨，斜风又泼不到客人袖口。”

<!-- node:day2.post-tea.88022b5db1bd.1 -->
节点：`day2.post-tea.88022b5db1bd.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“这间商铺早有主家了。”

<!-- node:day2.post-tea.5b24fa5930bb.1 -->
节点：`day2.post-tea.5b24fa5930bb.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“我哪会抢人铺子。我是说以后，等熬出城去。”

<!-- node:day2.post-tea.dcd29044d60a.1 -->
节点：`day2.post-tea.dcd29044d60a.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希垂下眼睫，手指绕着水壶颈间湿透的麻绳，慢慢绞紧又松开；爱音领口那枚细绳系着的青玉小坠在暗雨里微微晃了一下。

<!-- node:day2.post-tea.c20c712c9c9a.1 -->
节点：`day2.post-tea.c20c712c9c9a.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“天天绷着神经盯门外，脖子不发僵、眼不累么？”

<!-- node:day2.post-tea.19aff51d57cf.1 -->
节点：`day2.post-tea.19aff51d57cf.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“真能闭眼睡实了再说。”

<!-- node:day2.post-tea.83a0acc7f426.1 -->
节点：`day2.post-tea.83a0acc7f426.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“那往后给你留一张背靠实墙的位子。炭炉挪近半尺，省得你总顾着望风，捧一手的冷茶。”

<!-- node:day2.post-tea.16e47f4ba572.1 -->
节点：`day2.post-tea.16e47f4ba572.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希心头微动，抬眼看去。爱音迎着她沉沉的视线，方才眉飞色舞的劲头忽然收住，嗓音轻得几乎要融进雨声。

<!-- node:day2.post-tea.0b756fa3eca8.1 -->
节点：`day2.post-tea.0b756fa3eca8.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“立希，你愿意跟我一起去吗？”

<!-- node:day2.post-tea.c1e9d09ee8a4.1 -->
节点：`day2.post-tea.c1e9d09ee8a4.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“职责所在，我会护送你直到……”

<!-- node:day2.post-tea.13a2eea8bdb9.1 -->
节点：`day2.post-tea.13a2eea8bdb9.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音探向她手背的指尖僵在半空，旋即一点点蜷拢，无声收回了膝头。

<!-- node:day2.post-tea.60e2618441b3.1 -->
节点：`day2.post-tea.60e2618441b3.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“别念任务条文。我问的是，你自己愿不愿意。”

<!-- node:day2.post-tea.2d7031200300.1 -->
节点：`day2.post-tea.2d7031200300.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希嘴唇微动，漫天骤雨哗哗涌进两人之间的沉默。她低头握紧湿冷的壶身，泛白的指节松了又死死扣实。

<!-- node:day2.post-tea.7f9758145c31.1 -->
节点：`day2.post-tea.7f9758145c31.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我护着你，早就不再是因为命令。”

<!-- node:day2.post-tea.77b0f0029d04.1 -->
节点：`day2.post-tea.77b0f0029d04.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音屏住气望进她眼底，眸色先是猝然一亮，随即又定定盯着她不眨眼，生怕方才那句是雨声里错听的幻觉。

<!-- node:day2.post-tea.effd1b734b69.1 -->
节点：`day2.post-tea.effd1b734b69.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“说定了啊。那以后我端新茶试味，你不喜欢就得直说，不准客气。”

<!-- node:day2.post-tea.87ea3b560fd7.1 -->
节点：`day2.post-tea.87ea3b560fd7.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我说难喝，你真会听？”

<!-- node:day2.post-tea.cdd0c436596b.1 -->
节点：`day2.post-tea.cdd0c436596b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“听啊。听完记在小本上，下次换方子重泡给你喝。”

<!-- node:day2.post-tea.1a25e813f29f.1 -->
节点：`day2.post-tea.1a25e813f29f.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希嘴角极短促地弯了一下。那点笑意还没散尽，爱音已顺势倾身把肩膀靠了过来；没挨过两息，她又坐直，拿微凉的手背贴上立希额头。

<!-- node:day2.post-tea.b8d6019b67b7.1 -->
节点：`day2.post-tea.b8d6019b67b7.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“烧得还是烫手。别想拿一句好听话蒙混过去。”

<!-- node:day2.post-tea.a908f5e0ac7a.1 -->
节点：`day2.post-tea.a908f5e0ac7a.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音低头重新绞干那块冷湿帕子。立希看着她被雨打湿的发梢，终究安安静静靠在门板边，没再强撑着起身。

#### 第五场 窄檐下不用报时

时空：过去 · 子午道旧支线；在场来客：乐奈。

<!-- node:day2.post-tea.b3e0e3c27db4.1 -->
节点：`day2.post-tea.b3e0e3c27db4.1`

**出现条件：当日调茶评级为 A。**

**旁白**：雨幕忽地换了色泽，记忆被冷风扯向另一场子午道旧支线的深夜。

<!-- node:day2.post-tea.a2a2e6f2a183.1 -->
节点：`day2.post-tea.a2a2e6f2a183.1`

**出现条件：当日调茶评级为 A。**

**旁白**：荒草掩住维护槽畔，乐奈将手臂上发光路线纹身调到最暗，单手护箱，用义足脚尖一步一探前方松动铁盖板。

<!-- node:day2.post-tea.f495ad171bfc.1 -->
节点：`day2.post-tea.f495ad171bfc.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：乐奈 `eri`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**乐奈**：“踩我留的脚印，别照旧图走。前段暗槽昨儿刚塌半截。”

<!-- node:day2.post-tea.86917a68d934.1 -->
节点：`day2.post-tea.86917a68d934.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音贴着湿滑槽沿挪步，立希一手去稳她手腕，另一臂还不忘伸出去替乐奈托住歪斜的防水箱。爱音反手握住她冰凉指节，搭上自己肩头。

#### 第五场 窄檐下不用报时

时空：过去 · 子午道旧支线；在场来客：千早爱音。

<!-- node:day2.post-tea.cfce17ee5e5a.1 -->
节点：`day2.post-tea.cfce17ee5e5a.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“别一个人硬扛，你也可以借我一点力。”

<!-- node:day2.post-tea.12e153b10c21.1 -->
节点：`day2.post-tea.12e153b10c21.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希紧绷的臂肌僵了一息，听着槽下湍急暗流，到底缓缓松劲，将几分重量交到她肩头。

<!-- node:day2.post-tea.f8020038408d.1 -->
节点：`day2.post-tea.f8020038408d.1`

**出现条件：当日调茶评级为 A。**

**旁白**：前方的乐奈回头扫了一眼，雨帘里见两人互相撑稳了重心，才迈步继续探向黑漆漆的暗渠。

#### 第五场 窄檐下不用报时

时空：过去 · 子午道旧支线；在场来客：乐奈。

<!-- node:day2.post-tea.b3f7dee215de.1 -->
节点：`day2.post-tea.b3f7dee215de.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：乐奈 `eri`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**乐奈**：“别慌，这条线我前后趟过两遍，准能绕出山脚。”

#### 第五场 窄檐下不用报时

时空：过去 · 西市至城南旧路；在场来客：千早爱音。

<!-- node:day2.post-tea.7e94f23b71ab.1 -->
节点：`day2.post-tea.7e94f23b71ab.1`

**出现条件：当日调茶评级为 B。**

**旁白**：冷雨封住巷口，窄檐暗影里，爱音绞干一块湿凉帕子，轻手贴上立希发烫的额角。

<!-- node:day2.post-tea.60e2618441b3.2 -->
节点：`day2.post-tea.60e2618441b3.2`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“听清了，我问的是你愿不愿意。”

<!-- node:day2.post-tea.b24a8030508d.1 -->
节点：`day2.post-tea.b24a8030508d.1`

**出现条件：当日调茶评级为 B。**

**旁白**：立希喉头一紧，卡在齿间的回答到底断在雨声里。画面再亮已是另一场暗夜，低矮维护槽雾气浓重，乐奈那只硬箱正擦着眼前晃过。

#### 第五场 窄檐下不用报时

时空：过去 · 西市至城南旧路；在场来客：乐奈。

<!-- node:day2.post-tea.ef66222085bd.1 -->
节点：`day2.post-tea.ef66222085bd.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：乐奈 `eri`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**乐奈**：“踩稳，跟我脚步走。”

<!-- node:day2.post-tea.97728d81958f.1 -->
节点：`day2.post-tea.97728d81958f.1`

**出现条件：当日调茶评级为 B。**

**旁白**：泥水声里，爱音反手把立希的手掌按在自己肩头。立希下意识想往回撤，疲乏的身子却先一步靠了过去。

#### 第五场 窄檐下不用报时

时空：过去 · 西市至城南旧路；在场来客：无（舞台只保留立希）。

<!-- node:day2.post-tea.0d0de93819cc.1 -->
节点：`day2.post-tea.0d0de93819cc.1`

**出现条件：当日调茶评级为 C。**

**旁白**：冷雨顺着窄檐斜扑进暗巷，一块拧干的温热布巾覆上发烫的额头。立希想撑身站起，手腕却被一只微凉的手牢牢按住。

<!-- node:day2.post-tea.1f7acb1eaddd.1 -->
节点：`day2.post-tea.1f7acb1eaddd.1`

**出现条件：当日调茶评级为 C。**

**旁白**：眼前陷入短暂昏黑，随即有一缕蓝白路线光影自积水面掠过。她隐约记得自己曾追着那道光涉水前行，而搭在肩头的那只手，一路从未松开。

#### 第五场 窄檐下不用报时

时空：当下 · 茶舍；在场来客：乐奈。

<!-- node:day2.post-tea.3bdb56f4f03e.1 -->
节点：`day2.post-tea.3bdb56f4f03e.1`

**旁白**：暴雨声轰然退散。立希回过神将粗陶杯放落漆案，手腕一沉，杯底竟偏出麻布杯垫一指。

<!-- node:day2.post-tea.45b9c42a7be5.1 -->
节点：`day2.post-tea.45b9c42a7be5.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“……爱音。”

<!-- node:day2.post-tea.0ad91b14d0a4.1 -->
节点：`day2.post-tea.0ad91b14d0a4.1`

**旁白**：乐奈指尖一颤，原本低垂的视线一点点抬起来，直直撞上立希的目光。

<!-- node:day2.post-tea.8c94a4791083.1 -->
节点：`day2.post-tea.8c94a4791083.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“子午道支线那条塌了半截的维护槽，当年你真自己先趟过两遍？”

<!-- node:day2.post-tea.4ecc56dad124.1 -->
节点：`day2.post-tea.4ecc56dad124.1`

**旁白**：乐奈整个人倏地怔在木椅上，握着茶杯的指节微微发抖，眼眶毫无征兆地泛起一层潮红。

<!-- node:day2.post-tea.f356d185d802.1 -->
节点：`day2.post-tea.f356d185d802.1`

【Live2D｜目标：乐奈 `eri`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**乐奈**：“嗯……头一回半夜踩空崴了义足，第二回摸清暗坑才敢带你们绕过去。”

#### 第六场 这封信写给谁

时空：当下 · 茶馆桌边；在场来客：乐奈。

<!-- node:day2.post-tea.92f1ee74f450.1 -->
节点：`day2.post-tea.92f1ee74f450.1`

**旁白**：乐奈深吸一口气，终于从防水箱上层取出那封信。封口压得严丝合缝，没沾半点潮气，右上角一笔一划写着给千早爱音。

<!-- node:day2.post-tea.8601941b2c28.1 -->
节点：`day2.post-tea.8601941b2c28.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“你跟我说实话……她是不是已经死了？”

<!-- node:day2.post-tea.0a26b38a6f64.1 -->
节点：`day2.post-tea.0a26b38a6f64.1`

**旁白**：暖黄灯焰微跳一下，立希唇线绷紧，咽喉滚动半下，却吐不出半个确凿字眼。

<!-- node:day2.post-tea.4f354319a8d8.1 -->
节点：`day2.post-tea.4f354319a8d8.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我真不知道。”

<!-- node:day2.post-tea.40b220d75531.1 -->
节点：`day2.post-tea.40b220d75531.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“可连你都回到这间茶馆了。”

<!-- node:day2.post-tea.8ff2b8533d7a.1 -->
节点：`day2.post-tea.8ff2b8533d7a.1`

**旁白**：话一出口，乐奈仿佛被自己的声音烫着一般猛然垂首。她死死攥住冰凉的铜扣，指节泛青，过了一息又慌忙松开。

<!-- node:day2.post-tea.e1c8b89f8330.1 -->
节点：`day2.post-tea.e1c8b89f8330.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“抱歉，我不是要怪你……”

<!-- node:day2.post-tea.133a1761f154.1 -->
节点：`day2.post-tea.133a1761f154.1`

**旁白**：后面的字句哽在喉间再吐不出来。立希静静坐在灯影里，没有敷衍地替她打圆场。

<!-- node:day2.post-tea.cd378d2fbd99.1 -->
节点：`day2.post-tea.cd378d2fbd99.1`

**旁白**：前堂一时静得只剩檐外雨脚。窗畔侧桌传来铁剪轻磕木线轴的一声脆响，素世的手便停在原处，再未发出半分声息。

<!-- node:day2.post-tea.b3cd4add020a.1 -->
节点：`day2.post-tea.b3cd4add020a.1`

**旁白**：乐奈偏过脸，拿粗糙的手背狠狠抹过眼角，另一只手仍小心翼翼把那封素白信笺护在干燥处。

<!-- node:day2.post-tea.dc7df2e3b7bb.1 -->
节点：`day2.post-tea.dc7df2e3b7bb.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我娘每回摸着这枚结，都要问我几时给恩人送去。我总拿城南路远搪塞她。后来维护槽都修平能走车了，我还是说路远。”

<!-- node:day2.post-tea.e70a43b37b4e.1 -->
节点：`day2.post-tea.e70a43b37b4e.1`

**旁白**：她垂眼望向信封上工整的字迹，嘴角牵出一抹极淡、几乎转瞬即散的苦笑。

<!-- node:day2.post-tea.e06135ef8cab.1 -->
节点：`day2.post-tea.e06135ef8cab.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“拖来拖去，从前是怕她拆开笑话我词不达意。到了今天，倒怕她再也读不着了。”

<!-- node:day2.post-tea.e47ea9d2dd46.1 -->
节点：`day2.post-tea.e47ea9d2dd46.1`

**旁白**：立希扯过干茶布，仔细将漆案正中那一小片反光水渍揩拭干净。

<!-- node:day2.post-tea.fcc9da5a6a1b.1 -->
节点：`day2.post-tea.fcc9da5a6a1b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“先放这块干地方。别让雨衣边角洇湿了封口。”

<!-- node:day2.post-tea.4f41638c6b36.1 -->
节点：`day2.post-tea.4f41638c6b36.1`

**旁白**：乐奈依言将信纸放上漆面。信封离了掌心，她的五指仍虚悬在纸边，迟迟没敢撤回。

<!-- node:day2.post-tea.09aa89f7e173.1 -->
节点：`day2.post-tea.09aa89f7e173.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“规矩我懂。这封信，我不能替她签收。”

<!-- node:day2.post-tea.209e1e51bb95.1 -->
节点：`day2.post-tea.209e1e51bb95.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我知道的。”

<!-- node:day2.post-tea.33a6ece4dc0c.1 -->
节点：`day2.post-tea.33a6ece4dc0c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“也不会动你的封口。”

<!-- node:day2.post-tea.f4cb770de7f1.1 -->
节点：`day2.post-tea.f4cb770de7f1.1`

**旁白**：乐奈用力点了一下头，忍了半宿的眼泪终究砸下来，在液态金属雨衣冷暗的袖口溅开一点湿痕。

<!-- node:day2.post-tea.choice-4 -->
节点：`day2.post-tea.choice-4`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**玩家选择：请选择立希的回应**

- `keep_without_signing` 由我保管，等她自己决定收不收（作用范围：`conversation`）
  【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】
- `wait_under_lamp` 先放在灯下，你想取回随时来（作用范围：`conversation`）
  【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

<!-- node:day2.post-tea.afe05f99c149.1 -->
节点：`day2.post-tea.afe05f99c149.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“你若信得过，信跟护身结先交我离线保管。回执上收件人那一栏，空着等她。”

<!-- node:day2.post-tea.854054eb8f08.1 -->
节点：`day2.post-tea.854054eb8f08.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

**旁白**：乐奈盯住漆案上的信封看了良久，才将母亲反复缝了三遍的那枚旧绳结，轻轻摆到信笺身侧。

<!-- node:day2.post-tea.27bd92221e7f.1 -->
节点：`day2.post-tea.27bd92221e7f.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“行。往后她要是问起，你就说神行客驿的乐奈来过。后头那些丢人的话，可千万别替我学舌。”

<!-- node:day2.post-tea.26574516bf92.1 -->
节点：`day2.post-tea.26574516bf92.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“具体指哪几句？”

<!-- node:day2.post-tea.c20283b244fc.1 -->
节点：`day2.post-tea.c20283b244fc.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

**旁白**：乐奈被这句实打实的反问逼得耳根一热，慌忙抬头去看，见立希眉目沉静并无半点打趣，心口才略略一松。

<!-- node:day2.post-tea.e01668efe45a.1 -->
节点：`day2.post-tea.e01668efe45a.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“少打听，等她自己拆信看。”

<!-- node:day2.post-tea.90471658b5f1.1 -->
节点：`day2.post-tea.90471658b5f1.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

**旁白**：立希抽出一张素白包茶纸，落笔写明保管人与件数，推去桌对面核验。乐奈俯身签下名字，唯独按住笔锋，没让她添上收件日期。

<!-- node:day2.post-tea.8dd07309cd07.1 -->
节点：`day2.post-tea.8dd07309cd07.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“先搁灯下放着也行，哪天想取回随时来拿。犯不着为了跑这么一趟雨路，今天就硬把信交出去。”

<!-- node:day2.post-tea.17f4be2f6918.1 -->
节点：`day2.post-tea.17f4be2f6918.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

**旁白**：乐奈指尖贴着信纸落上桌面，下一刻却又抱回胸前。隔了漫长几息，她才松开臂弯，重新将信平搁在干麻布上。

<!-- node:day2.post-tea.3e8bae9fb1c4.1 -->
节点：`day2.post-tea.3e8bae9fb1c4.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“那就按暂存算。说不定过两天我会回来重写。”

<!-- node:day2.post-tea.a5ab1abe6ef9.1 -->
节点：`day2.post-tea.a5ab1abe6ef9.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“随你。格子给你留着。”

<!-- node:day2.post-tea.c715d0f77ee7.1 -->
节点：`day2.post-tea.c715d0f77ee7.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我是说改信里的词儿，可没想反悔……算了，当我没说。”

<!-- node:day2.post-tea.d5ea3bc0f8e3.1 -->
节点：`day2.post-tea.d5ea3bc0f8e3.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

**旁白**：立希清出茶柜里一只未落锁的旧木格，退开半步由乐奈自行摆置。褪色护身结静静压在信面，两缕细绳特意绕开了封口。

<!-- node:day2.post-tea.05634244f8d2.1 -->
节点：`day2.post-tea.05634244f8d2.1`

**旁白**：乐奈俯身将那份旧家书副本折齐，单另塞进防水箱底层的隔袋，与方才留下的私信彻底分出界线。

<!-- node:day2.post-tea.f68687a6ffed.1 -->
节点：`day2.post-tea.f68687a6ffed.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“这份抄本我还得连夜送去大慈恩寺离线保全区。只要还有人肯收，当年写信那人的名字就不算白落一回墨。”

### 第二日 没有签收的回信 · 来客离店

序列：`day2.departure`

#### 第七场 还要回去看母亲

时空：当下 · 夜 · 茶馆门前；在场来客：乐奈。

<!-- node:day2.departure.ada8f5df98bf.1 -->
节点：`day2.departure.ada8f5df98bf.1`

**旁白**：廊下风凉，乐奈低头去按磨损严重的助跑义足卡扣。冷金属发出两声干涩的轻响，第一次没扣进槽口，第二次指尖发僵，竟又按偏在原处。

<!-- node:day2.departure.c099380d4055.1 -->
节点：`day2.departure.c099380d4055.1`

**旁白**：立希转身从柜底摸出把磨亮手柄的小扳手，屈膝蹲在廊灯影里，掌心向上托着，静静等乐奈自己来接。

<!-- node:day2.departure.79942a03c507.1 -->
节点：`day2.departure.79942a03c507.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“……谢了。别看我，就是卡扣泡水发涩。”

<!-- node:day2.departure.73ab8ffcc224.1 -->
节点：`day2.departure.73ab8ffcc224.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“外侧这颗限位栓也松了半扣。”

<!-- node:day2.departure.bba35bd2cca3.1 -->
节点：`day2.departure.bba35bd2cca3.1`

**旁白**：乐奈顺着她指的位置卡稳扳手，咬着唇将另一枚固定件旋死。再次撑地站起试了两步，她向来微斜的左肩终于端平了。

<!-- node:day2.departure.8f1e7cea1118.1 -->
节点：`day2.departure.8f1e7cea1118.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“得趁西市铺子没彻底上板，绕路买包糖。我娘在家还等着呢。”

<!-- node:day2.departure.1a3fb68502a9.1 -->
节点：`day2.departure.1a3fb68502a9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“神行客驿现在连零嘴也包送？”

<!-- node:day2.departure.b12e6862633b.1 -->
节点：`day2.departure.b12e6862633b.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“答应我娘的。驿站发的甜块全是合成糖精，糊弄不了她，一尝就抓包。”

<!-- node:day2.departure.e2c031f69616.1 -->
节点：`day2.departure.e2c031f69616.1`

**旁白**：乐奈从路线图边缘利落撕下一溜白纸，蘸着柜台残墨写下城南废弃旧驿的收件时段，末尾添了一枚不需实名的行者暗记。

<!-- node:day2.departure.a5159489b431.1 -->
节点：`day2.departure.a5159489b431.1`

**旁白**：她又从腰间工具袋摸出一只掌心见方的旧铁壳收讯盒，盒背还粘着半张发黄的驿站检验纸，连同路线副本一并摆上廊案。

<!-- node:day2.departure.540c45f7b5f2.1 -->
节点：`day2.departure.540c45f7b5f2.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“这盒子先放你这儿。有纸信就压去旧驿，认准暗记。碰上急事切单向频道听口讯，山里只听不回，不用报位置。”

<!-- node:day2.departure.8d5fa17da7e1.1 -->
节点：`day2.departure.8d5fa17da7e1.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“公频口讯，旁人扫频也能截到？”

<!-- node:day2.departure.bd8fc41307a7.1 -->
节点：`day2.departure.bd8fc41307a7.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“所以耳朵听见的先打个折，别急着全信。真假去旧驿核手写回执，寻常联络还是托纸信稳妥。”

<!-- node:day2.departure.741df50eaef6.1 -->
节点：`day2.departure.741df50eaef6.1`

**旁白**：乐奈将折好的路线副本压在收讯盒底，反手扣紧雨衣帽兜，利落拎起脚边的防水储物箱。

<!-- node:day2.departure.065d16a14890.1 -->
节点：`day2.departure.065d16a14890.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“……椎名立希。”

<!-- node:day2.departure.231279991b0e.1 -->
节点：`day2.departure.231279991b0e.1`

**旁白**：立希抬起头，在廊下旧纸灯暖昏昏的光圈里迎上她的视线。

<!-- node:day2.departure.b44bcbcf3703.1 -->
节点：`day2.departure.b44bcbcf3703.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“往后不管记起什么，先抓笔落到纸上。省得你哪天又记丢了，我再来好歹有字据跟你对账。”

<!-- node:day2.departure.ff6101410c7a.1 -->
节点：`day2.departure.ff6101410c7a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“行。你也少一个人摸黑去趟塌路。”

<!-- node:day2.departure.f8d9f44a1412.1 -->
节点：`day2.departure.f8d9f44a1412.1`

**旁白**：乐奈闷声应了句，转身迈下湿滑石阶。走出几步又停脚回望，嘴唇动了半下，终究什么也没再说，只抬手把铜箱扣啪地拍实。

<!-- node:day2.departure.7a48770cf790.1 -->
节点：`day2.departure.7a48770cf790.1`

**旁白**：雨影吞没那道步履渐稳的背影。立希回身关门，瞥见窗畔侧桌的素世正静静望过来，手里那股麻线不知何时早已缝到了头。

<!-- node:day2.departure.07faf35aa6cb.1 -->
节点：`day2.departure.07faf35aa6cb.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“看我做什么？”

#### 第七场 还要回去看母亲

时空：当下 · 夜 · 茶馆门前；在场来客：长崎素世。

<!-- node:day2.departure.3dcdb4c618c6.1 -->
节点：`day2.departure.3dcdb4c618c6.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“她以前反复念过很多遍这个名字。我糊涂，从前总记不牢。”

<!-- node:day2.departure.ee1c272c1853.1 -->
节点：`day2.departure.ee1c272c1853.1`

**旁白**：立希垂下眼睫，一言不发端起案上冷透的空茶盘，贴身收进臂弯。

<!-- node:day2.departure.bc025623646c.1 -->
节点：`day2.departure.bc025623646c.1`

**旁白**：素世没有追问，也未请她多讲半句，只低眉将今天裁剩的杂色线头一圈一圈绕回木轴。

### 第二日 没有签收的回信 · 写手账前

序列：`day2.before-journal`

#### 第八场 护卫没有下班

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:day2.before-journal.fd7dd4d4f3e4.1 -->
节点：`day2.before-journal.fd7dd4d4f3e4.1`

**旁白**：后室灯下，立希铺纸画下两条旧路。亲身记起的那截落墨成实线，乐奈转述的暗渠则以小字另注在旁；丹凤门与西市间仍空着一大段白纸，她收住笔尖，没有擅自补连。

<!-- node:day2.before-journal.604c8830154a.1 -->
节点：`day2.before-journal.604c8830154a.1`

**旁白**：摊开的薄册泛着淡淡茶香，页角空白仿佛在无声发问，今夜你想替谁许下一句担保，而那件事，眼下当真保得住么？

### 第二日 没有签收的回信 · 写手账后

序列：`day2.after-journal`

#### 今日手记

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:day2.after-journal.2ae2001d8b4e.1 -->
节点：`day2.after-journal.2ae2001d8b4e.1`

**旁白**：立希将墨迹刚干的蜂蜜红茶单子夹进旧茶柜，转身走向前堂，目光又落回那封素白信笺上。

<!-- node:day2.after-journal.6d666e1968e1.1 -->
节点：`day2.after-journal.6d666e1968e1.1`

**出现条件：状态 `letter_status` = `kept`。**

**旁白**：她依约将信与褪色护身结齐齐请进离线保管格，旁边压着双方署名的字据，收件与已送达两处依旧干净留白。

<!-- node:day2.after-journal.a82f8a105d71.1 -->
节点：`day2.after-journal.a82f8a105d71.1`

**出现条件：状态 `letter_status` = `waiting`。**

**旁白**：她将未落锁的木格挪到乐奈进门便够得着的高度，另压一纸短笺，写明离店也可托神行客驿代取，无需交代缘由。

<!-- node:day2.after-journal.e1fa81e6abee.1 -->
节点：`day2.after-journal.e1fa81e6abee.1`

**旁白**：立希独坐回寂静的前堂。她选的木椅仍紧紧抵着实墙，而漆案对面那只空茶杯，照旧摆在离门最远、最稳妥的一侧。

<!-- node:day2.after-journal.b1a371ca037f.1 -->
节点：`day2.after-journal.b1a371ca037f.1`

**旁白**：她试着把椅脚往斜里挪开一掌宽，逼自己别总盯住门缝。才坐定片刻，肩颈竟又不由自主转了回去。

<!-- node:day2.after-journal.086048607ee8.1 -->
节点：`day2.after-journal.086048607ee8.1`

**旁白**：山外长安平板的广播声又将坊间巡查时段复述了一遍。立希抬手掐断积灰的旧网络收讯器，堂内霎时归于沉寂；低檐外那盏修补过的纸灯却轻轻晃了一晃，今夜山风并不大。

<!-- node:day2.after-journal.0433ca65ea3e.1 -->
节点：`day2.after-journal.0433ca65ea3e.1`

**旁白**：她在灯影里又静候了片刻，听门外再无脚步，才起身将明日要用的茶材逐份称量归置妥当。

<!-- node:day2.after-journal.51f560344933.1 -->
节点：`day2.after-journal.51f560344933.1`

【Live2D｜目标：椎名立希 `taki`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**椎名立希**：“……再多记起一点。”

<!-- node:day2.after-journal.51d1c29bb2c5.1 -->
节点：`day2.after-journal.51d1c29bb2c5.1`

**旁白**：她对着冷下来的空炭灶极轻地念出这句，声音混进残余茶香，连门槛外都没传到。

### 第三日 明天不必这么苦 · 开场（第一日含序章）

序列：`day3.opening`

#### 第一场 今天不要那种气味

时空：当下 · 第三日傍晚 · 前堂；在场来客：长崎素世。

<!-- node:day3.opening.52df1f69c300.1 -->
节点：`day3.opening.52df1f69c300.1`

**旁白**：暮色压低旧木窗棂，素世在窗边站了片刻，终究将竹椅往里挪了半尺。昨日那只素木线轴还攥在掌心，指腹反复摩挲绕线槽，把理顺的麻线又捻松了些。

<!-- node:day3.opening.07faf35aa6cb.1 -->
节点：`day3.opening.07faf35aa6cb.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“外头有什么动静？”

<!-- node:day3.opening.ae81327f69c1.1 -->
节点：`day3.opening.ae81327f69c1.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“……窗外飘进来一点味儿。”

<!-- node:day3.opening.faade83c87d0.1 -->
节点：`day3.opening.faade83c87d0.1`

**旁白**：立希推开半扇木窗。终南山旧路那头浮来一缕冷冽消毒水味，连湿杉木与炭火茶气都压不住。她按在旧铜窗闩上的手停了一瞬。

<!-- node:day3.opening.51dc849b252c.1 -->
节点：`day3.opening.51dc849b252c.1`

**旁白**：素世刚在临窗矮凳坐稳，肩背便微微一紧，旋即起身往屋里退开两步。

<!-- node:day3.opening.5bfd2a0f6830.1 -->
节点：`day3.opening.5bfd2a0f6830.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“今夜……我能挪去里侧坐么？”

<!-- node:day3.opening.959c1068f278.1 -->
节点：`day3.opening.959c1068f278.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“行，坐里头。”

<!-- node:day3.opening.722b4700f663.1 -->
节点：`day3.opening.722b4700f663.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“不是嫌山风凉。我只是……受不住那个味。”

<!-- node:day3.opening.7c4635004f61.1 -->
节点：`day3.opening.7c4635004f61.1`

**旁白**：话落，素世抬眼望向立希，手还扶在只挪出半步的椅背上，迟迟没有落座，神色静得近乎拘谨。

<!-- node:day3.opening.f23ae2f0ed7c.1 -->
节点：`day3.opening.f23ae2f0ed7c.1`

**旁白**：立希没多问，径直将炭炉旁旧木椅拉到她身前，又反手掩小气窗。余下一指宽风缝斜斜朝向灶口，不再迎着素世吹来。

<!-- node:day3.opening.0a154c38be03.1 -->
节点：`day3.opening.0a154c38be03.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“手里那轴线，够用么？”

<!-- node:day3.opening.bf3af9869bce.1 -->
节点：`day3.opening.bf3af9869bce.1`

**旁白**：素世垂眸看了一眼掌心磨亮的木线轴，顺手量了量残余麻线。

<!-- node:day3.opening.9247ed098e26.1 -->
节点：`day3.opening.9247ed098e26.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“够收完最后一圈针脚。”

<!-- node:day3.opening.d1735e8e4d00.1 -->
节点：`day3.opening.d1735e8e4d00.1`

**旁白**：她稳稳落座，借着旧灯温光将线头引过细针眼。檐外石阶忽地传来克制均匀的脚步声，停在门扇之外，却迟迟没有落叩。

#### 第二场 先证明我没有害人

时空：当下 · 茶馆前堂；在场来客：高松灯。

<!-- node:day3.opening.44f2354eb268.1 -->
节点：`day3.opening.44f2354eb268.1`

**旁白**：山雾贴着门框涌入一丝凉意。高松灯立在檐影里，垂手抚平青灰医袍胸前拆去徽记的方寸布面；那处织纹比周遭略新，细密空针眼整齐排着。

<!-- node:day3.opening.9893190519b4.1 -->
节点：`day3.opening.9893190519b4.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“打扰。请问现在方便入内吗？”

<!-- node:day3.opening.3ec8855a0289.1 -->
节点：`day3.opening.3ec8855a0289.1`

**旁白**：立希侧身让开过道，目光却锁死在袖侧那条幽蓝诊断光带上。高松灯顺着视线垂眼，按熄光带，又在开关上复核了一遍。

<!-- node:day3.opening.cda8a43f3317.1 -->
节点：`day3.opening.cda8a43f3317.1`

**旁白**：她在茶桌前落座，脊背端直，取出一只空旧茶盒稳稳搁在桌角。暗漆盒沿磨出一道深痕，不知被掌心反复摩挲过多少回。

<!-- node:day3.opening.b0c2f9dfda9b.1 -->
节点：`day3.opening.b0c2f9dfda9b.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“冒昧请教，您见过这种形制的茶盒吗？”

<!-- node:day3.opening.6cab686dd28a.1 -->
节点：`day3.opening.6cab686dd28a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“说不准。茶舍旧盒子多得很。”

<!-- node:day3.opening.a967a22ea45a.1 -->
节点：`day3.opening.a967a22ea45a.1`

**旁白**：高松灯没有追问这句含糊推托，只从怀里取出几页折得方正的记录纸，按顺序在茶灯下逐张抹平。

<!-- node:day3.opening.5c20b3bef743.1 -->
节点：`day3.opening.5c20b3bef743.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我需要核实几项记录。核对过日期，我的记忆缺失了整整十九天。恢复清醒时，手边只有这只空盒。”

<!-- node:day3.opening.bed41b4d3f61.1 -->
节点：`day3.opening.bed41b4d3f61.1`

**旁白**：她略一扯开素白袖口，手背绷带边缘露出一行挤得很紧的刻字姓名。再往里的警告被白布严实遮着，她的手停在布沿，没有继续掀开。

<!-- node:day3.opening.2cc8b1c32331.1 -->
节点：`day3.opening.2cc8b1c32331.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“布底下还刻着一行字。说那里不是医院，叫我立刻离开。”

<!-- node:day3.opening.d5b4e21faf82.1 -->
节点：`day3.opening.d5b4e21faf82.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你自己留下的？”

<!-- node:day3.opening.171aead35b10.1 -->
节点：`day3.opening.171aead35b10.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“笔顺与顿笔习惯与我本人一致。但我无法确认写下时是否清醒。”

<!-- node:day3.opening.3d6521d1c186.1 -->
节点：`day3.opening.3d6521d1c186.1`

**旁白**：她将那叠按编号齐平的纸页朝立希轻推过去，发间那支离线神经探针发簪在灯光里掠过一线清冷金属光。

<!-- node:day3.opening.b4eb3f52ce5e.1 -->
节点：`day3.opening.b4eb3f52ce5e.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我在福仙制药任校忆师。最后一段记忆是术后有人向我注药。批准书和术前指标都在这儿，我全程按合规流程施治，现在他们却在追查我。”

<!-- node:day3.opening.17eae154a901.1 -->
节点：`day3.opening.17eae154a901.1`

**旁白**：立希没有伸手接纸，视线死死钉在她袖口那枚细长铜扣上。高松灯略一抬臂，冷铜扣便轻轻叩上暗漆茶盒。

<!-- node:day3.opening.11d0bc65b71c.1 -->
节点：`day3.opening.11d0bc65b71c.1`

**旁白**：笃的一声脆响。立希后颈筋骨骤然绷紧，寒意直窜耳后。

<!-- node:day3.opening.d0430597d2cc.1 -->
节点：`day3.opening.d0430597d2cc.1`

**旁白**：她五指猛地抠住漆案边缘，茶盏在掌侧微震。极近的黑暗里恍惚浮出一道平直嗓音，命令她放松，仿佛另一只手正从背后收紧冰凉束缚带。

<!-- node:day3.opening.09b9e1896527.1 -->
节点：`day3.opening.09b9e1896527.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“您呼吸急促，出现应激反应了？”

<!-- node:day3.opening.d3a8b1c352f1.1 -->
节点：`day3.opening.d3a8b1c352f1.1`

**旁白**：沾着消毒水味的白袖刚探过茶案，立希整个人便像撞见冷刃般猛地向后撤开。

<!-- node:day3.opening.4ec0bf928ea4.1 -->
节点：`day3.opening.4ec0bf928ea4.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“手拿开，别碰我。”

<!-- node:day3.opening.98006093e179.1 -->
节点：`day3.opening.98006093e179.1`

**旁白**：高松灯立刻规矩收手，腕间再不敢多动半分。立希立在灶影里，背脊绷得笔直，只听炭火噼啪，等耳畔那道冷硬命令一寸寸散尽。

<!-- node:day3.opening.03caec182463.1 -->
节点：`day3.opening.03caec182463.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我的记录里从未接触过您。”

<!-- node:day3.opening.23f2e962cf3b.1 -->
节点：`day3.opening.23f2e962cf3b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我知道。可我又拿不准。”

<!-- node:day3.opening.f27182ce4f0e.1 -->
节点：`day3.opening.f27182ce4f0e.1`

**旁白**：两句话在冷寂前堂里硬生生撞在一起。立希闭了闭眼，压下喉间燥意，重新将目光落回案上那叠白纸。

### 第三日 明天不必这么苦 · 观察旧物

序列：`day3.observation`

#### 第三场 纸上的手比人安稳

时空：当下 · 茶馆桌边；在场来客：高松灯。

<!-- node:day3.observation.07684b6eacb9.1 -->
节点：`day3.observation.07684b6eacb9.1`

**旁白**：签批日期落在那失落的十九日之前。工整结案意见占去半幅，底下挤着患者亲笔添上的附注，红印盖着‘情绪波动’，还被红笔斜划一道，凑近暖灯仍认得出‘不要继续’。

<!-- node:day3.observation.f0f409dbb406.1 -->
节点：`day3.observation.f0f409dbb406.1`

**旁白**：空茶盒里既无残存药粉，也不见可供回放的储存片。立希翻过盒底细看，高松灯削瘦的手指在桌面轻叩两下，到底按捺着收回袖里，没有催促。

### 第三日 明天不必这么苦 · 桌边交谈

序列：`day3.conversation`

#### 桌边交谈

时空：当下 · 茶舍；在场来客：高松灯。

<!-- node:day3.conversation.choice-5 -->
节点：`day3.conversation.choice-5`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**玩家选择：请选择立希的回应**

- `separate_fact_inference` 先看你签过的决定（作用范围：`conversation`）
  【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】
- `ask_for_consent` 先看她拒绝了什么（作用范围：`conversation`）
  【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

<!-- node:day3.conversation.f8ece680485c.1 -->
节点：`day3.conversation.f8ece680485c.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“批准栏底下的名字，谁签的？”

<!-- node:day3.conversation.b44f0b42e18d.1 -->
节点：`day3.conversation.b44f0b42e18d.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“我。合规签批。”

<!-- node:day3.conversation.329fe1389a34.1 -->
节点：`day3.conversation.329fe1389a34.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“就在你忘掉那十九天之前？”

<!-- node:day3.conversation.3074d0c26aa3.1 -->
节点：`day3.conversation.3074d0c26aa3.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“是的。日期吻合。”

<!-- node:day3.conversation.622219afd390.1 -->
节点：`day3.conversation.622219afd390.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

**旁白**：立希没有碰其余附件，只将那张墨迹工整的签批单单独抽出，推到灯晕最亮处。

<!-- node:day3.conversation.eed0bcdca880.1 -->
节点：`day3.conversation.eed0bcdca880.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“别急着讲后头。先看这一张。”

<!-- node:day3.conversation.a3ee04c973c2.1 -->
节点：`day3.conversation.a3ee04c973c2.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

**旁白**：高松灯苍白的指尖顺着那枚工整签名滑到末笔，青灰外袍袖口沾着若有似无的冷冽消毒水味。墨迹干脆利落，没有半分犹疑，她看清以后便静静将手收进袖中。

<!-- node:day3.conversation.47973677e613.1 -->
节点：`day3.conversation.47973677e613.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“夜间惊醒频次降了七成，能整夜入睡，也不再抵触病房门禁。按临床指标，继续疗程有效。”

<!-- node:day3.conversation.b241fdb7ad16.1 -->
节点：`day3.conversation.b241fdb7ad16.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“底下红印压着的这句，你看过？”

<!-- node:day3.conversation.2dd4e9a470c4.1 -->
节点：`day3.conversation.2dd4e9a470c4.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

**旁白**：高松灯的视线缓缓落回那行被红笔划掉的附注，发间那支离线神经探针在暖黄灯影里泛着一点冷银。她没有立刻作答，喉间微不可察地停了一拍。

<!-- node:day3.conversation.a002a0e85812.1 -->
节点：`day3.conversation.a002a0e85812.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“看过。我当时归类为……治疗期抵抗症状。”

<!-- node:day3.conversation.7ecd9407788b.1 -->
节点：`day3.conversation.7ecd9407788b.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“患者自己写的这句，被你们拿红章压死了。”

<!-- node:day3.conversation.039cea444585.1 -->
节点：`day3.conversation.039cea444585.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

**旁白**：高松灯微微倾身，发间探针划出一缕清光。茶灯斜照纸页底端，她终于看清了红印下那四个挤成一团的字。

<!-- node:day3.conversation.129ea19b30d9.1 -->
节点：`day3.conversation.129ea19b30d9.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“她当时情绪失稳，我按治疗期抵触反应归了档。照当时的评估标准……”

<!-- node:day3.conversation.08293a93ff1b.1 -->
节点：`day3.conversation.08293a93ff1b.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“她拼着写下来，究竟想留住什么？”

<!-- node:day3.conversation.aa3e05b0a4ba.1 -->
节点：`day3.conversation.aa3e05b0a4ba.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

**旁白**：高松灯手指微滞，向后翻过两页归档表，从夹层里抽出一张从未录入结案报告的薄便笺。

<!-- node:day3.conversation.76daf2ae7c8b.1 -->
节点：`day3.conversation.76daf2ae7c8b.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“她妹妹的声音。削弱创伤关联反应以后，她不必再一听见就崩溃，只是……也可能再想不起那把声音了。”

<!-- node:day3.conversation.adb0ab26432e.1 -->
节点：`day3.conversation.adb0ab26432e.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“白纸黑字写着，利害她全明白。她还是写了不要。”

<!-- node:day3.conversation.22d4f488200b.1 -->
节点：`day3.conversation.22d4f488200b.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

**旁白**：昏暖茶灯映着薄纸边缘，高松灯垂眼盯住那几行细字，手悬在卷宗外良久，到底没再将便笺夹回原处。

<!-- node:day3.conversation.cbd6c731b2ec.1 -->
节点：`day3.conversation.cbd6c731b2ec.1`

**旁白**：炭炉铜壶忽地滚沸，壶盖笃笃跳着，将僵冷沉默顶开一道缝。立希上前提壶，高松灯瞥见她手背第一日留下的浅红烫印，刚藏回袖中的手又下意识探了过去。

<!-- node:day3.conversation.9b28f1202ed3.1 -->
节点：`day3.conversation.9b28f1202ed3.1`

**旁白**：立希手臂猛地一撤，壶柄在指间擦出半声轻响。

<!-- node:day3.conversation.94293370b652.1 -->
节点：`day3.conversation.94293370b652.1`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“创面尚未愈合，这只是常规清创。”

<!-- node:day3.conversation.8cec20af022f.1 -->
节点：`day3.conversation.8cec20af022f.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你伸手之前，问过我一句么？”

<!-- node:day3.conversation.6b888b08858f.1 -->
节点：`day3.conversation.6b888b08858f.1`

**旁白**：高松灯探在半空的手瞬间定住，距茶雾不过寸许。

<!-- node:day3.conversation.6fdda7f2c9ac.1 -->
节点：`day3.conversation.6fdda7f2c9ac.1`

**旁白**：里侧桌边，素世手里的细针无声落进粗布。她抬眼朝灯下望了一瞬，不动声色把扎痛的手指藏入掌心，待呼吸平复，才重新拈起针尾。

<!-- node:day3.conversation.f29f855df07e.1 -->
节点：`day3.conversation.f29f855df07e.1`

**旁白**：立希转身从灶沿扯过粗麻干布，一圈圈慢而稳地裹住壶柄。掌心合拢，铁壶沉实份量与沸水闷响重新落回手里，总算把晃在眼前的惨白隔开些许。

#### 第四场 关门以后还要说话

时空：过去 · 茶馆门前与灶间；在场来客：千早爱音。

<!-- node:day3.conversation.dcfb1f06b913.1 -->
节点：`day3.conversation.dcfb1f06b913.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：那年暮色尚未落透，爱音背着空竹篓跑回茶舍前，拉了拉落闩的木门。她在门板上清脆敲了两下，还没见人影，眉眼先笑弯起来。

<!-- node:day3.conversation.333d6f68de7f.1 -->
节点：`day3.conversation.333d6f68de7f.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“忘带钥匙啦！这才什么时辰，你不会已经锁门睡死了吧？”

<!-- node:day3.conversation.676685534ca6.1 -->
节点：`day3.conversation.676685534ca6.1`

**旁白**：木闩一拉，立希顺手就去接她肩头空篓。爱音却灵巧侧身让开，麻布背带擦着立希手背滑落；她的目光已越过肩头，盯住桌上那口封扣换过位置的物资箱。

<!-- node:day3.conversation.232f20dc3ad0.1 -->
节点：`day3.conversation.232f20dc3ad0.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“这箱东西，怎么还搁在屋里？”

<!-- node:day3.conversation.86adc58a1cdb.1 -->
节点：`day3.conversation.86adc58a1cdb.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“今晚这趟取消，不送了。”

<!-- node:day3.conversation.66bc468a61f4.1 -->
节点：`day3.conversation.66bc468a61f4.1`

**旁白**：爱音脸上笑意一点点收住，站在门里直直看着立希，没有立刻出声。

<!-- node:day3.conversation.6b4ab1097b09.1 -->
节点：`day3.conversation.6b4ab1097b09.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“谁拍的板？”

<!-- node:day3.conversation.ff3a2cfff3f9.1 -->
节点：`day3.conversation.ff3a2cfff3f9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“坊口有人在暗查，接应口全得换。”

<!-- node:day3.conversation.747201cc0251.1 -->
节点：`day3.conversation.747201cc0251.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“你什么时候收到的风声？”

<!-- node:day3.conversation.3c3456a7e500.1 -->
节点：`day3.conversation.3c3456a7e500.1`

**旁白**：立希回身带上木门，掌心仍压在冰凉门闩上，没立刻转回来看她。

<!-- node:day3.conversation.a374c356e6ab.1 -->
节点：`day3.conversation.a374c356e6ab.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“下午申时前后。”

<!-- node:day3.conversation.ac9017570b3e.1 -->
节点：`day3.conversation.ac9017570b3e.1`

**旁白**：爱音把空篓往地上一搁，上前掀开箱盖。原先照收件次序码好的药包已被按轻重压实，几页手写说明齐齐抽到顶层，新绕麻绳还打着立希习惯的死结。

<!-- node:day3.conversation.40fd92dce7cd.1 -->
节点：`day3.conversation.40fd92dce7cd.1`

**旁白**：她收紧手指，从最上面捏起其中一页发脆的药单。

<!-- node:day3.conversation.9e1faaad5283.1 -->
节点：`day3.conversation.9e1faaad5283.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“这张说明必须跟底下那包扎在一块儿。你全抽出来码齐，人家拿到药连剂量都对不上！”

<!-- node:day3.conversation.47aeafb38760.1 -->
节点：`day3.conversation.47aeafb38760.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“顺序我都记在脑子里了。”

<!-- node:day3.conversation.00b2b486b6bd.1 -->
节点：`day3.conversation.00b2b486b6bd.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“所以明天这趟，你打算自己一个人去？”

<!-- node:day3.conversation.d0e4640c3ce4.1 -->
节点：`day3.conversation.d0e4640c3ce4.1`

**旁白**：立希抿紧唇没有答腔。爱音低头将药单塞回箱里，掌心来回按了两遍，翘起折角却怎么也压不平，眼尾跟着一点点泛起红意。

<!-- node:day3.conversation.9b86aaac0132.1 -->
节点：`day3.conversation.9b86aaac0132.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“我刚还在巷口跟人拍胸脯说今晚能送到。人家问赶不赶得上暮鼓，我还说肯定来得及。”

<!-- node:day3.conversation.e679f4eb5995.1 -->
节点：`day3.conversation.e679f4eb5995.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“那边我会托熟识的跑腿带话。”

<!-- node:day3.conversation.0810ad0dc745.1 -->
节点：`day3.conversation.0810ad0dc745.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“那我呢？我也得排在后头，等你托人给我带个口信？”

<!-- node:day3.conversation.12eded88dc2d.1 -->
节点：`day3.conversation.12eded88dc2d.1`

**旁白**：立希上前一步，啪地扣死木箱铜搭扣，语调跟着沉硬下来。

<!-- node:day3.conversation.e7c3e927d203.1 -->
节点：`day3.conversation.e7c3e927d203.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你明知道那条坊道正在收网抓人。”

<!-- node:day3.conversation.615f504e1b67.1 -->
节点：`day3.conversation.615f504e1b67.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“我知道！可我也知道里头的人今晚就等着这批药用！”

<!-- node:day3.conversation.ab4d58b4d897.1 -->
节点：`day3.conversation.ab4d58b4d897.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“那你凭什么非要自己往里……”

<!-- node:day3.conversation.8cf8a9431423.1 -->
节点：`day3.conversation.8cf8a9431423.1`

**旁白**：话冲到齿间，正撞上爱音直直迎来的眼神。立希喉头一哽，后半句到底生生咽了回去。

<!-- node:day3.conversation.671b94af0ab3.1 -->
节点：`day3.conversation.671b94af0ab3.1`

**旁白**：灶间一时只剩炭火轻爆。爱音没再提高嗓门，只慢条斯理将箱扣重新扳开，绕去长案另一侧坐下。

<!-- node:day3.conversation.844b8dd4588a.1 -->
节点：`day3.conversation.844b8dd4588a.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“有危险你直说，嫌我准备得粗糙尽管骂，路线不对我们一块儿改。可我人还没进门，你连我那一份决定都替我打包收好了。”

<!-- node:day3.conversation.d58e1b7ebb0a.1 -->
节点：`day3.conversation.d58e1b7ebb0a.1`

**旁白**：立希僵立在门影与灯晕交界处，双手垂在身侧，一步也没敢贸然挪过去。

<!-- node:day3.conversation.0745a62a94fd.1 -->
节点：`day3.conversation.0745a62a94fd.1`

**旁白**：陶壶里还闷着爱音白日试配的新茶。她径自倾了半盏仰头抿下一口，苦得眉头紧蹙却不肯撒手；立希伸手想夺，她立刻把杯往怀里一护，杯底磕得案面笃的一响。

<!-- node:day3.conversation.20d4372d866c.1 -->
节点：`day3.conversation.20d4372d866c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“闷过头了，早就涩了。”

<!-- node:day3.conversation.2f2452c32feb.1 -->
节点：`day3.conversation.2f2452c32feb.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“苦不苦我自己有舌头，喝得出。”

<!-- node:day3.conversation.7cd53af7230f.1 -->
节点：`day3.conversation.7cd53af7230f.1`

**旁白**：立希转身另斟了盏温水，轻轻搁在爱音手边。爱音眼皮都没抬，先将三张药单逐一塞回原包，直到翻过第四页才端起温水抿了一口，指间仍夹着发翘纸角。

<!-- node:day3.conversation.8b3922ac334c.1 -->
节点：`day3.conversation.8b3922ac334c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“……刚才那半句，算我混账，收回。”

<!-- node:day3.conversation.171cf0604bec.1 -->
节点：`day3.conversation.171cf0604bec.1`

**旁白**：爱音抬眼望过来，神色清亮却不肯顺坡下驴替她说没关系。立希没再辩白，她手里那张药单也仍扣着没递过去。

<!-- node:day3.conversation.cd8aad20be36.1 -->
节点：`day3.conversation.cd8aad20be36.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“嗯，这话我记下了。”

<!-- node:day3.conversation.0e33e96f6625.1 -->
节点：`day3.conversation.0e33e96f6625.1`

**旁白**：立希低应一声，在案边落座，提笔抄出坊巡换班表。爱音看罢拿指甲划掉一格，指明过鼓后那道坊门不认旧许可；立希重算时辰，在撤离口画了个实圈。

<!-- node:day3.conversation.d6586bb99d8d.1 -->
节点：`day3.conversation.d6586bb99d8d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“这处没见着接应暗号绝不进巷。撤离口必须由我先踩一遍。”

<!-- node:day3.conversation.626a75fcf98b.1 -->
节点：`day3.conversation.626a75fcf98b.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“成交。那我拆箱配药的时候，门外动静全归你盯着。”

<!-- node:day3.conversation.dd944ccc66c8.1 -->
节点：`day3.conversation.dd944ccc66c8.1`

**旁白**：今晚交接改了期，先补齐外围接应再动身。爱音埋头重新装箱，立希逐张递还药单，每逢摸不准的分包便老实开口问；听爱音细细讲完用法，她才穿绳打结。

<!-- node:day3.conversation.acef1fc639a0.1 -->
节点：`day3.conversation.acef1fc639a0.1`

**旁白**：木箱终于严丝合缝扣拢。爱音拍拍手，朝立希张开双臂；立希微怔一瞬，先把腰侧沉甸甸的短刀解下搁在漆案上，才迈步走近。

<!-- node:day3.conversation.ca1f7c8cd3fe.1 -->
节点：`day3.conversation.ca1f7c8cd3fe.1`

**旁白**：爱音一头撞进她怀里，额头闷闷抵住肩窝，指间还攥着半截没剪断的装箱麻绳。立希脊背僵了片刻，温热掌心才试探着轻轻贴上她的后背。

<!-- node:day3.conversation.e5ba5edfef45.1 -->
节点：`day3.conversation.e5ba5edfef45.1`

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“下回再要关门改主意，先跟我打一声招呼。”

<!-- node:day3.conversation.a5ab1abe6ef9.1 -->
节点：`day3.conversation.a5ab1abe6ef9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**椎名立希**：“记住了。”

<!-- node:day3.conversation.82d0b43f2475.1 -->
节点：`day3.conversation.82d0b43f2475.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“先说好，我这会儿气还没消呢。”

<!-- node:day3.conversation.2d49e0e01684.1 -->
节点：`day3.conversation.2d49e0e01684.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“嗯，该你生。”

<!-- node:day3.conversation.19cd2a7c25f1.1 -->
节点：`day3.conversation.19cd2a7c25f1.1`

**旁白**：爱音却往怀里又靠紧半分，胳膊丝毫没松。立希垂首时下颌擦过她带着夜风凉意的发顶，便安稳停在原处，等她自己把攥紧的麻绳松开。

<!-- node:day3.conversation.aaa3180455c3.1 -->
节点：`day3.conversation.aaa3180455c3.1`

**旁白**：夜色渐沉，两人重新试泡那壶古怪的龙井桂花。沸水在公道杯里慢慢泄去火气，爱音拿指腹试着壶壁温凉，立希则在茶笺一角工整写下七十度、三十秒。

<!-- node:day3.conversation.11a283a65620.1 -->
节点：`day3.conversation.11a283a65620.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“这方子先藏着，别给客人上。我自己再调几回。”

<!-- node:day3.conversation.8d1f6badd191.1 -->
节点：`day3.conversation.8d1f6badd191.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“这泡还发苦？”

<!-- node:day3.conversation.a3691576c249.1 -->
节点：`day3.conversation.a3691576c249.1`

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“嗯……勉强凑合吧。”

<!-- node:day3.conversation.58814af0b95e.1 -->
节点：`day3.conversation.58814af0b95e.1`

**旁白**：立希靠在灶案旁，目光没从她微微鼓起的颊边移开。

<!-- node:day3.conversation.254b791006a2.1 -->
节点：`day3.conversation.254b791006a2.1`

**旁白**：爱音被盯得弯起唇角，灯火映在眼底，笑意里带着奔波一整夜的倦怠。

<!-- node:day3.conversation.31775075fab3.1 -->
节点：`day3.conversation.31775075fab3.1`

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“少盯着我瞧，你自己抿一口不就知道了？”

<!-- node:day3.conversation.7d979e46b740.1 -->
节点：`day3.conversation.7d979e46b740.1`

**旁白**：两张脸在暖雾里凑近同一只粗陶茶盏。爱音笑着替立希拭去唇角沾着的一点茶渍，指腹还没来得及抽回，立希已微微低头，极轻地吻过她的指尖。

<!-- node:day3.conversation.00f0feef3d61.1 -->
节点：`day3.conversation.00f0feef3d61.1`

**旁白**：爱音轻怔半拍，耳朵尖泛起暖红，先将手里茶盏稳稳搁回案角，才仰起脸吻了上去。热气袅袅浮散，桌边那叠药单干干爽爽，没再沾上一滴水渍。

#### 第四场 关门以后还要说话

时空：当下 · 茶馆桌边；在场来客：高松灯。

<!-- node:day3.conversation.ff18836269a0.1 -->
节点：`day3.conversation.ff18836269a0.1`

**旁白**：灶上水雾忽地散开，暖意退潮，前堂冷灯重新落回眼底。

<!-- node:day3.conversation.1b2c186bffb6.1 -->
节点：`day3.conversation.1b2c186bffb6.1`

**旁白**：立希垂眸，才惊觉自己掌根一直死死压着高松灯那张签批单，薄纸一角早被汗意按得发卷。

<!-- node:day3.conversation.8253f42e7c6c.1 -->
节点：`day3.conversation.8253f42e7c6c.1`

**旁白**：她松开压紧的掌根，将手撤回案沿。

<!-- node:day3.conversation.32e8ed0e365d.1 -->
节点：`day3.conversation.32e8ed0e365d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“想往下翻，我就陪你接着看。要是看累了想停，纸先搁这儿也行。”

<!-- node:day3.conversation.c99701371516.1 -->
节点：`day3.conversation.c99701371516.1`

**旁白**：高松灯盯着那枚被掌心捂得略微翘起的纸角，呼吸轻沉下去，随后才慢慢坐回竹椅原位。

### 第三日 明天不必这么苦 · 调茶前

序列：`day3.pre-brew`

#### 第五场 陈皮还没泡开

时空：当下 · 茶馆灶间；在场来客：高松灯。

<!-- node:day3.pre-brew.e1334fd4ef83.1 -->
节点：`day3.pre-brew.e1334fd4ef83.1`

**旁白**：高松灯的视线锁在尚未拨动的计时器上，食指在木案上极有节律地轻点。炭炉水声渐沸，她抬眼望向立希，对方却依旧稳坐未起，不见提壶的意思。

<!-- node:day3.pre-brew.458e5e57a434.1 -->
节点：`day3.pre-brew.458e5e57a434.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“提高水温可以加快析出，缩短等待耗时。”

<!-- node:day3.pre-brew.ea4bf438f9d1.1 -->
节点：`day3.pre-brew.ea4bf438f9d1.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“火候急了，茶味就毁了。”

<!-- node:day3.pre-brew.9844b3b31014.1 -->
节点：`day3.pre-brew.9844b3b31014.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“您需要照标准参数逐项核对吗？”

<!-- node:day3.pre-brew.79189dd50f38.1 -->
节点：`day3.pre-brew.79189dd50f38.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“不急着卡表。先等水气落稳，陈皮舒开再说。”

<!-- node:day3.pre-brew.61ae5b328646.1 -->
节点：`day3.pre-brew.61ae5b328646.1`

**旁白**：檐外城光隔雨一晃，素世食指被针尖轻刺，猛地攥紧粗布缩手。高松灯本能撑身欲起，一句‘放松’刚滑出唇齿，见素世退得更紧，扶着椅背生生收声。

<!-- node:day3.pre-brew.b39f3499de13.1 -->
节点：`day3.pre-brew.b39f3499de13.1`

**旁白**：素世将刺痛的指腹裹进粗布里，定定望着她，没有挪步，也没有松手。

<!-- node:day3.pre-brew.3f725f991514.1 -->
节点：`day3.pre-brew.3f725f991514.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“抱歉。……方便让我检查一下创口吗？”

<!-- node:day3.pre-brew.802eb4d8d0ca.1 -->
节点：`day3.pre-brew.802eb4d8d0ca.1`

**旁白**：素世极轻地摇了摇头，视线重新垂回未收口的布边。

<!-- node:day3.pre-brew.c43a3fe9eab5.1 -->
节点：`day3.pre-brew.c43a3fe9eab5.1`

**旁白**：高松灯沉默半息，双手扶稳椅框往后退开半步，特意空出素世通往窗边与门口的过道。

<!-- node:day3.pre-brew.f78552f81596.1 -->
节点：`day3.pre-brew.f78552f81596.1`

**旁白**：她重新落座，将两只手规矩平摊在膝面。炉上水壶嘶嘶轻鸣，她抬眸扫过那座仍未启动的计时器，向来精准的指节一时竟不知该落在何处。

### 第三日 明天不必这么苦 · 茶后与回忆

序列：`day3.post-tea`

#### 茶后的回应

时空：当下 · 茶舍；在场来客：高松灯。

<!-- node:day3.post-tea.c016f083a0a1.1 -->
节点：`day3.post-tea.c016f083a0a1.1`

**出现条件：当日调茶评级为 A。**

**旁白**：盏中陈皮微苦药香伴着暖雾徐徐散开。高松灯浅尝一口便搁下粗陶盏，没有续饮，反倒伸手把那页墨迹工整的签批单抽到了整叠文件最上方。

<!-- node:day3.post-tea.84b5badd593c.1 -->
节点：`day3.post-tea.84b5badd593c.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“这张便笺应该与签批单并档。以前报上去的卷宗里，从来只有我的结论。”

<!-- node:day3.post-tea.4d5853571bbf.1 -->
节点：`day3.post-tea.4d5853571bbf.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“那你现在打算怎么改？”

<!-- node:day3.post-tea.8796759b1301.1 -->
节点：`day3.post-tea.8796759b1301.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“从这份签字查起。其他经手过的病人……我得把姓名一个个找出来。”

<!-- node:day3.post-tea.30324accc531.1 -->
节点：`day3.post-tea.30324accc531.1`

**出现条件：当日调茶评级为 A。**

**旁白**：她终于放开那叠反复对齐的纸页，衣袖微滑，发白手背下浮起一阵难以掩饰的细颤。

<!-- node:day3.post-tea.ad0b5ff9c338.1 -->
节点：`day3.post-tea.ad0b5ff9c338.1`

**出现条件：当日调茶评级为 B。**

**旁白**：暖雾漫过盏沿，高松灯托着温热的茶杯转了半圈，浅抿一口，喉间咽得极慢。

<!-- node:day3.post-tea.6011c5825b93.1 -->
节点：`day3.post-tea.6011c5825b93.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“签字是我本人落笔，这一点不必拿失落的十九天开脱。但那十九天究竟发生了什么，我必须回去核清。”

<!-- node:day3.post-tea.5aaf202afd31.1 -->
节点：`day3.post-tea.5aaf202afd31.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“查清楚以后呢？你打算怎么收场？”

<!-- node:day3.post-tea.37539cc32a38.1 -->
节点：`day3.post-tea.37539cc32a38.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“先取证核实。然后把那处设施彻底处理掉。”

<!-- node:day3.post-tea.98038a95abbd.1 -->
节点：`day3.post-tea.98038a95abbd.1`

**出现条件：当日调茶评级为 B。**

**旁白**：‘处理掉’三个字吐得轻平无波，她的视线避开了茶舍里所有人。话音未落她便伸手去合茶盒，盒盖却抵着露出的纸角，怎么也扣不严实。

<!-- node:day3.post-tea.a1697ceed1b5.1 -->
节点：`day3.post-tea.a1697ceed1b5.1`

**出现条件：当日调茶评级为 C。**

**旁白**：陈皮涩苦顶上舌根，高松灯喉头轻动两下才勉强咽下。她扶着杯沿缓过一口气，试着将茶盏端离桌面几分，还是稳稳落回原处。

<!-- node:day3.post-tea.299bc3ebf8cc.1 -->
节点：`day3.post-tea.299bc3ebf8cc.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“抱歉。这会儿我实在咽不下去。”

<!-- node:day3.post-tea.02d5d2bd9651.1 -->
节点：`day3.post-tea.02d5d2bd9651.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“喝不下就放着，别硬撑。”

<!-- node:day3.post-tea.f6f330509615.1 -->
节点：`day3.post-tea.f6f330509615.1`

**出现条件：当日调茶评级为 C。**

**旁白**：立希起身替她换来一盏清温白水。高松灯唇瓣微动，道谢的话却悬在半途，先吐出了另一句冷问。

<!-- node:day3.post-tea.f2fd35a07886.1 -->
节点：`day3.post-tea.f2fd35a07886.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“也就是说，您给不出我无罪的结论。”

<!-- node:day3.post-tea.e1af5326b561.1 -->
节点：`day3.post-tea.e1af5326b561.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“光凭你摊在桌上的这几张纸，给不了。”

<!-- node:day3.post-tea.da91c755cd0c.1 -->
节点：`day3.post-tea.da91c755cd0c.1`

**出现条件：当日调茶评级为 C。**

**旁白**：高松灯抵住杯身向外推开一指远，仿佛把那句答复原样留在两人之间。旁侧温水还浮着细薄水汽，她看也没看，更没有伸手去碰。

<!-- node:day3.post-tea.7bf36215a9f2.1 -->
节点：`day3.post-tea.7bf36215a9f2.1`

**旁白**：高松灯垂手重新扣严青灰医袍袖口，腕边冷铜扣又一次轻轻磕上茶盒边缘。

<!-- node:day3.post-tea.2c5a9f25fef4.1 -->
节点：`day3.post-tea.2c5a9f25fef4.1`

**旁白**：清脆一响。立希视野里那片刺目惨白倏地压近，旧茶灯瞬间被吞得发灰。

#### 第六场 没有把名字交出去

时空：过去 · 白灯下；在场来客：无（舞台只保留立希）。

<!-- node:day3.post-tea.ce5716f1b359.1 -->
节点：`day3.post-tea.ce5716f1b359.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：冷白无影灯直贴眼皮压下来。立希本能偏头躲避，颈后金属卡环立刻收紧；薄薄面罩后有人平声问她听见没有，等不到应答，又用同一语调重复了一遍。

<!-- node:day3.post-tea.ad41f1000c28.1 -->
节点：`day3.post-tea.ad41f1000c28.1`

**出现条件：当日调茶评级为 A。**

**旁白**：她死死咬住牙关不肯应声，干裂唇瓣却在冷光下极快地翕动。

<!-- node:day3.post-tea.b1477999e4ef.1 -->
节点：`day3.post-tea.b1477999e4ef.1`

**出现条件：当日调茶评级为 A。**

**过去的椎名立希**：“龙井……配桂花……”

<!-- node:day3.post-tea.29a5622d52de.1 -->
节点：`day3.post-tea.29a5622d52de.1`

**出现条件：当日调茶评级为 A。**

**旁白**：仪器单调提示音陡然拔高，试图盖过她的低语。束缚带下，她的手指死命扣着台面按出两拍，嘴唇赶着往下默念，气息却越压越轻。

<!-- node:day3.post-tea.e146ae4bf614.1 -->
节点：`day3.post-tea.e146ae4bf614.1`

**出现条件：当日调茶评级为 A。**

**旁白**：惨白光幕深处竟浮出一页被茶雾熏暖的薄纸，爱音俯身笑着叮嘱先别端给客人。

<!-- node:day3.post-tea.f0b1b0b0d3cc.1 -->
节点：`day3.post-tea.f0b1b0b0d3cc.1`

**出现条件：当日调茶评级为 A。**

**过去的椎名立希**：“七十度……三十秒。”

<!-- node:day3.post-tea.58498c5cd277.1 -->
节点：`day3.post-tea.58498c5cd277.1`

**出现条件：当日调茶评级为 A。**

**旁白**：尾音刚落，她立刻逼自己从‘龙井’重头再念。白灯亮得眼前人影涣散成一片虚白，她却寸步不让，死死攥着那一小段水温节拍不留半点空隙。

<!-- node:day3.post-tea.741fdfa1abad.1 -->
节点：`day3.post-tea.741fdfa1abad.1`

**出现条件：当日调茶评级为 B。**

**旁白**：冷光里只剩束缚带反光的铜扣。五指在紧绷皮带下硬按出两道断开节拍，唇缝间艰难挤出一个‘七’字，再往后，一切声响便被仪器长鸣彻底吞没。

<!-- node:day3.post-tea.031c1a063fb6.1 -->
节点：`day3.post-tea.031c1a063fb6.1`

**出现条件：当日调茶评级为 C。**

**旁白**：颈后冷环骤然收紧。她死活不肯顺从抬头，肩颈却被固定架锁死在无法低垂的角度；青灰医袍脚步近身一瞬，她藏在台下的双拳猛地攥死。

#### 第六场 没有把名字交出去

时空：当下 · 茶舍；在场来客：高松灯。

<!-- node:day3.post-tea.da3fe1329056.1 -->
节点：`day3.post-tea.da3fe1329056.1`

**旁白**：冷灯退回茶舍暖影，立希喘息未定，目光仍牢牢钉在高松灯袖口那点铜色上。

<!-- node:day3.post-tea.798ed3a5538e.1 -->
节点：`day3.post-tea.798ed3a5538e.1`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“如果这枚铜扣触发了您的应激，我可以解下来放远些。”

<!-- node:day3.post-tea.6230877930ed.1 -->
节点：`day3.post-tea.6230877930ed.1`

**旁白**：立希略一颔首。高松灯动作克制地解开腕侧袖扣，轻手搁到茶盒最远那一端，再没发出一丝金属磕碰声。

<!-- node:day3.post-tea.47d18423e24d.1 -->
节点：`day3.post-tea.47d18423e24d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“面罩后头那个人，一直叫我放松。”

<!-- node:day3.post-tea.96aeca4644af.1 -->
节点：`day3.post-tea.96aeca4644af.1`

**旁白**：高松灯没有插话打断，只垂着眼睑安稳候在案前。

<!-- node:day3.post-tea.34304ee7309a.1 -->
节点：`day3.post-tea.34304ee7309a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“可我一松，记得的东西就全没了。我不敢松。”

<!-- node:day3.post-tea.bab0515e6064.1 -->
节点：`day3.post-tea.bab0515e6064.1`

**旁白**：立希垂眼看向自己僵硬五指，掌心一时竟舒展不开。案对面，高松灯将患者那张薄便笺拉近灯下，原本压在那个‘怕’字上的拇指，一寸寸挪开了。

<!-- node:day3.post-tea.1de4145eb28d.1 -->
节点：`day3.post-tea.1de4145eb28d.1`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“她也跟我说过怕。我核查了心悸时长，录了心率曲线……她再提起妹妹时，我只叫她先配合。”

<!-- node:day3.post-tea.856ed6df152d.1 -->
节点：`day3.post-tea.856ed6df152d.1`

**旁白**：炭炉深处忽地轻爆一声余火星。茶雾无声散开，立希端坐不动，没有递出半句宽慰。

#### 第七场 下一杯不拿来证明什么

时空：当下 · 茶馆前堂；在场来客：高松灯。

<!-- node:day3.post-tea.b54397735d46.1 -->
节点：`day3.post-tea.b54397735d46.1`

**旁白**：高松灯伸手将案上纸页逐一归拢成厚薄均等的两叠，把写着自己姓名的签批单稳稳夹在了最顶层。

<!-- node:day3.post-tea.3e4aedb1f006.1 -->
节点：`day3.post-tea.3e4aedb1f006.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我要回曲江。茶盒是从水循环地下层带出来的，重复编号加上管壁水声，已经够我连起一段路径。”

<!-- node:day3.post-tea.9a2cbeb0639b.1 -->
节点：`day3.post-tea.9a2cbeb0639b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“就你一个人下去？”

<!-- node:day3.post-tea.5c7039362d5f.1 -->
节点：`day3.post-tea.5c7039362d5f.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我的门禁工作凭证尚未全部吊销，外人跟去只会暴露。”

<!-- node:day3.post-tea.4dc55166d1aa.1 -->
节点：`day3.post-tea.4dc55166d1aa.1`

**旁白**：她试着把工作凭证搁在文件顶角，纸边服帖压平，动作平静得近乎冷淡。立希冷眼看着她把全套档案分装妥当，却独独没给自己留下任何副本。

<!-- node:day3.post-tea.fb459f92da33.1 -->
节点：`day3.post-tea.fb459f92da33.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你打算顺手把底下全烧了？”

<!-- node:day3.post-tea.fda511a2d6ad.1 -->
节点：`day3.post-tea.fda511a2d6ad.1`

**旁白**：高松灯合拢盒盖的手陡然僵在半空，昏灯在她袖口凝成一片冷灰。

<!-- node:day3.post-tea.aa69505686d3.1 -->
节点：`day3.post-tea.aa69505686d3.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“只要地下那套设备还在运转，就还会有下一批人……”

<!-- node:day3.post-tea.950bdf41d61c.1 -->
节点：`day3.post-tea.950bdf41d61c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“地面上的人怎么办？曲江水系染了毒或断了循环怎么办？里头要是有不肯跟你走的人，你也一把火替人决定了？”

<!-- node:day3.post-tea.0d48fe22bd4f.1 -->
节点：`day3.post-tea.0d48fe22bd4f.1`

**旁白**：高松灯霍然抬眼，发间探针微晃，撞进立希毫不退让的目光里。

<!-- node:day3.post-tea.af22410f1efd.1 -->
节点：`day3.post-tea.af22410f1efd.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“关停机器、销毁样本你门儿清。可里头活生生的人往哪儿去，你问过半句没有？”

<!-- node:day3.post-tea.d6c2d742a9c2.1 -->
节点：`day3.post-tea.d6c2d742a9c2.1`

**旁白**：前堂沉寂了许久，只有炭火轻叹。高松灯从袖袋抽出一页空白记录纸，在顶栏工整写下‘转移’二字，笔锋下移，先填上了自己的姓名。

<!-- node:day3.post-tea.a30df35c5bd5.1 -->
节点：`day3.post-tea.a30df35c5bd5.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“证据先送出外围，联系曲江地表疏散，切断水循环闸口。地下关着的人……我会逐个确认，她们不点头，我绝不再代签同意。”

<!-- node:day3.post-tea.e55731de7383.1 -->
节点：`day3.post-tea.e55731de7383.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“清单末尾，别漏了你自己。”

<!-- node:day3.post-tea.42b7b16126f2.1 -->
节点：`day3.post-tea.42b7b16126f2.1`

**出现条件：当日调茶评级为 A。**

**旁白**：细笔夹在高松灯指间，瘦削指节微不可察地抖了一下，笔尖悬在白纸上方寸许。

<!-- node:day3.post-tea.184ab96ae0b3.1 -->
节点：`day3.post-tea.184ab96ae0b3.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“如果一起留在设施里，明天就不用再算怎么面对她们了。有时候……我能推演到的终点，只有这一步。”

<!-- node:day3.post-tea.a444d3f9aa0c.1 -->
节点：`day3.post-tea.a444d3f9aa0c.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“可你亲笔签过的那些人，明天还得来找你问话。那几张批准单，你不活下来答，指望谁替你答？”

<!-- node:day3.post-tea.b168d3e0bc62.1 -->
节点：`day3.post-tea.b168d3e0bc62.1`

**出现条件：当日调茶评级为 A。**

**旁白**：高松灯视线低落，停回案边那张未被归档的薄便笺上。

<!-- node:day3.post-tea.d22b03588c08.1 -->
节点：`day3.post-tea.d22b03588c08.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“要是她们……根本不想再看见我呢？”

<!-- node:day3.post-tea.93d6009e9e77.1 -->
节点：`day3.post-tea.93d6009e9e77.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“那就把名单和证据老老实实交出去，站在原地等着。”

<!-- node:day3.post-tea.b9f6bdb9d723.1 -->
节点：`day3.post-tea.b9f6bdb9d723.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希伸指抵着‘高松灯’三个字，将那页转移清单稳稳推回她身前。纸张滑定，立希的手却在空出来的暗漆案面上又停了半息。

<!-- node:day3.post-tea.77c52d44480f.1 -->
节点：`day3.post-tea.77c52d44480f.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“别让活着的人回过头，又只能去找一个已经不在的人。”

<!-- node:day3.post-tea.c82c164cc4cd.1 -->
节点：`day3.post-tea.c82c164cc4cd.1`

**出现条件：当日调茶评级为 A。**

**旁白**：笔锋重重压上宣纸，洇开一粒极小黑墨。静默数息，高松灯在自己姓名后写下‘待询问’三字，抬眼望了立希一瞬，再低头将纸方正折起。

<!-- node:day3.post-tea.963a29a938a1.1 -->
节点：`day3.post-tea.963a29a938a1.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“清完那边的事，我会回来。”

<!-- node:day3.post-tea.2c5a54f4a8ea.1 -->
节点：`day3.post-tea.2c5a54f4a8ea.1`

**出现条件：当日调茶评级为 B 或 C。**

**旁白**：高松灯轻轻咔哒一声合拢笔帽，自己姓名后头那截去向栏，终究空着没落一字。

<!-- node:day3.post-tea.4c03adb97829.1 -->
节点：`day3.post-tea.4c03adb97829.1`

**出现条件：当日调茶评级为 B 或 C。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“你说的疏散、水系和证据，我会一件件先办妥。”

<!-- node:day3.post-tea.d33deb8696af.1 -->
节点：`day3.post-tea.d33deb8696af.1`

**出现条件：当日调茶评级为 B 或 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我问的是，你自己会不会走出来。”

<!-- node:day3.post-tea.7442dd4cf9ac.1 -->
节点：`day3.post-tea.7442dd4cf9ac.1`

**出现条件：当日调茶评级为 B 或 C。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“眼下我给不出这项保证。”

<!-- node:day3.post-tea.12edc2ea887c.1 -->
节点：`day3.post-tea.12edc2ea887c.1`

**出现条件：当日调茶评级为 B 或 C。**

**旁白**：立希没有越界代笔，只把细管钢笔放回空白栏旁。高松灯没伸手去拾，笔杆便那样孤零零横在纸边。

<!-- node:day3.post-tea.a85d75057398.1 -->
节点：`day3.post-tea.a85d75057398.1`

**旁白**：高松灯低头看了一眼粗陶茶盏，暗琥珀茶面早已散尽热气，静得映出头顶一晕旧灯。

<!-- node:day3.post-tea.bff4bb2fcb76.1 -->
节点：`day3.post-tea.bff4bb2fcb76.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“下回再来，茶能泡得淡一点吗？”

<!-- node:day3.post-tea.231279991b0e.1 -->
节点：`day3.post-tea.231279991b0e.1`

**旁白**：立希抬起眼，隔着微凉茶案望向她。

<!-- node:day3.post-tea.e875c1b6744e.1 -->
节点：`day3.post-tea.e875c1b6744e.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“不为核对记录，也不为记起什么。我只是……想喝一杯淡一点的茶。”

<!-- node:day3.post-tea.668d0d93c561.1 -->
节点：`day3.post-tea.668d0d93c561.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“行。到时候你坐着慢慢喝。”

<!-- node:day3.post-tea.0884121b86cb.1 -->
节点：`day3.post-tea.0884121b86cb.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“嗯，好。”

<!-- node:day3.post-tea.9cbc04f8230b.1 -->
节点：`day3.post-tea.9cbc04f8230b.1`

**出现条件：当日调茶评级为 B 或 C。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“如果……到时候还来得了。”

<!-- node:day3.post-tea.506089bff8f1.1 -->
节点：`day3.post-tea.506089bff8f1.1`

**出现条件：当日调茶评级为 B 或 C。**

**旁白**：立希指节轻推，将搁在茶盒远端的那枚袖口铜扣送回高松灯手边。茶舍灯火静燃，她没有再多说一句催促送客的话。

### 第三日 明天不必这么苦 · 来客离店

序列：`day3.departure`

#### 第八场 留在桌上的名字

时空：当下 · 入夜 · 茶馆门前；在场来客：高松灯。

<!-- node:day3.departure.9e173694caa8.1 -->
节点：`day3.departure.9e173694caa8.1`

**旁白**：夜雾更浓。高松灯将一份文件副本郑重留在茶案上，收好原始工作凭证起身欲走。里侧桌旁，素世悄然立起，伸手朝她衣摆轻点了一下。

#### 第八场 留在桌上的名字

时空：当下 · 入夜 · 茶馆门前；在场来客：长崎素世。

<!-- node:day3.departure.0c2f26278ec8.1 -->
节点：`day3.departure.0c2f26278ec8.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“衣角线脚散了。”

#### 第八场 留在桌上的名字

时空：当下 · 入夜 · 茶馆门前；在场来客：高松灯。

<!-- node:day3.departure.f8b3eb435418.1 -->
节点：`day3.departure.f8b3eb435418.1`

【Live2D｜目标：高松灯 `tomori`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**高松灯**：“不妨碍行动，不必费心。”

<!-- node:day3.departure.ddf4842adde5.1 -->
节点：`day3.departure.ddf4842adde5.1`

**旁白**：素世闻言停在两步之外，指间细针仍捻着麻线，既未上前，也未收回。

<!-- node:day3.departure.8be11906795c.1 -->
节点：`day3.departure.8be11906795c.1`

**旁白**：高松灯垂眸望向垂在青灰袍角的一小截散线，又抬眼看向素世安静沉稳的眉目。

<!-- node:day3.departure.7ef470a0ab65.1 -->
节点：`day3.departure.7ef470a0ab65.1`

【Live2D｜目标：高松灯 `tomori`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**高松灯**：“……如果您这会儿方便。”

<!-- node:day3.departure.51b6b902e35f.1 -->
节点：`day3.departure.51b6b902e35f.1`

**旁白**：素世轻颔首，在门边矮凳坐下替她密密补了几针。青灰医袍残余的消毒水味让她微微偏开脸，手中针脚却依旧匀稳无偏；高松灯起初立得笔直，渐渐松了重心，安静没催。

#### 第八场 留在桌上的名字

时空：当下 · 入夜 · 茶馆门前；在场来客：长崎素世。

<!-- node:day3.departure.50ac82792e45.1 -->
节点：`day3.departure.50ac82792e45.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“收口打的是暗扣结，指腹摸得着棱。路上要是走松了，你自己一拉就能收紧。”

<!-- node:day3.departure.4f150a513e04.1 -->
节点：`day3.departure.4f150a513e04.1`

**旁白**：高松灯听罢垂手，指腹依言在那枚温热结实的线结上轻按了一次。

#### 第八场 留在桌上的名字

时空：当下 · 入夜 · 茶馆门前；在场来客：高松灯。

<!-- node:day3.departure.01026c29cfc1.1 -->
节点：`day3.departure.01026c29cfc1.1`

【Live2D｜目标：高松灯 `tomori`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**高松灯**：“多谢您。”

<!-- node:day3.departure.b8e970d49281.1 -->
节点：`day3.departure.b8e970d49281.1`

**旁白**：立希取出乐奈留下的驿站暗记，待高松灯抄清，便用指腹遮住指向茶馆的一段。外围交件、单向核回执、急讯只收不回，高松灯望了一眼被盖住的墨痕，默然合上笔帽。

<!-- node:day3.departure.a82873e50a9b.1 -->
节点：`day3.departure.a82873e50a9b.1`

**旁白**：推门步入夜雨薄雾，高松灯一只手仍按在那处新补好的青灰袍角上。走下湿滑石阶，她忽地停步回首。

<!-- node:day3.departure.0d2ba062fc4b.1 -->
节点：`day3.departure.0d2ba062fc4b.1`

**旁白**：檐下旧灯晕开微暖，立希已将茶盏浸入木盆，一只接一只低头慢洗。察觉门外视线，她微一抬眸，高松灯便放下衣角，隔着夜色朝她极轻地点了点头。

### 第三日 明天不必这么苦 · 写手账前

序列：`day3.before-journal`

#### 第九场 不要替她写完

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:day3.before-journal.2edf35ab34dd.1 -->
节点：`day3.before-journal.2edf35ab34dd.1`

**旁白**：后室灯影沉静。立希把签批副本夹进茶纸薄册，逐项记清高松灯亲口认下的事；翻过一页，笔锋落在‘铜扣’与‘放松’两词上却忽断忽续，划去一道墨痕，终究又重落了一遍。

<!-- node:day3.before-journal.5afacea4e49f.1 -->
节点：`day3.before-journal.5afacea4e49f.1`

**旁白**：手账页边浮起一问，那声逼人松手的‘放松’你还辨得出几分，今夜坐在灯下的客人，又有哪些账只能由她自己亲口作答？

### 第三日 明天不必这么苦 · 写手账后

序列：`day3.after-journal`

#### 今日手记

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:day3.after-journal.e5e0e572f0c4.1 -->
节点：`day3.after-journal.e5e0e572f0c4.1`

**出现条件：状态 `tomori_resolved` = `true`。**

**旁白**：系紧薄册麻绳时，立希指节竟自发按出一段熟稔锁扣节拍。她垂眸一顿，记起后室柴架深处还藏着块能掀开的暗板，方位仍旧模糊，板下那副冷铁份量却沉得真切。

<!-- node:day3.after-journal.c248b3889698.1 -->
节点：`day3.after-journal.c248b3889698.1`

**出现条件：状态 `tomori_resolved` = `true`。**

**旁白**：她提笔在册页角落勾出柴架轮廓，笔锋滑到暗板底下却戛然而止，没有急着把尚未看清的那片空处涂成实墨。

<!-- node:day3.after-journal.932c2dc9bf5f.1 -->
节点：`day3.after-journal.932c2dc9bf5f.1`

**出现条件：当日调茶评级为 B 或 C。**

**旁白**：系紧册绳时她的手忽地一滞，掌心仿佛凭空压上一块沉甸甸的冷铁。她提灯沿后室墙根细搜一遍，却找不到足以指认的暗口，只在页边草草记下‘扣带’二字。

<!-- node:day3.after-journal.ce4bb2661e99.1 -->
节点：`day3.after-journal.ce4bb2661e99.1`

**旁白**：入夜浅眠，她梦见爱音站在灶台边洗盏。爱音背对着灯火，发丝松松拢在脑后，一侧衣袖胡乱卷得老高，水花在陶盆里轻溅。

#### 今日手记

时空：当下 · 茶舍；在场来客：千早爱音。

<!-- node:day3.after-journal.b191fc95da03.1 -->
节点：`day3.after-journal.b191fc95da03.1`

【Live2D｜目标：千早爱音 `anon`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**千早爱音**：“喂，你自个儿那只杯底还贴着半片茶叶呢。”

<!-- node:day3.after-journal.7e60a5972927.1 -->
节点：`day3.after-journal.7e60a5972927.1`

**旁白**：立希顺手探身去扯挂在架上的干麻布，五指才伸到半空，掌心却撞上一整面透骨冰凉的泥墙。

<!-- node:day3.after-journal.a54326c09e5b.1 -->
节点：`day3.after-journal.a54326c09e5b.1`

**旁白**：梦倏地断了，她半撑身子醒在暗室里，掌心仍贴着凉墙。床畔没有水声，只有终南山风低咽。她静坐着等指尖褪去寒意，良久才将那只手慢慢收回被底。

<!-- node:day3.after-journal.9639eecaf823.1 -->
节点：`day3.after-journal.9639eecaf823.1`

**旁白**：遥遥望向城南，曲江池畔游赏的冷青霓灯仍连成一片水光，窗纸上尚未映出半分火色。立希隔着夜雨盯着那道亮线，迟迟没有合眼。

### 第四日 门开以后 · 开场（第一日含序章）

序列：`day4.opening`

#### 第一场 今天摆三只杯子

时空：当下 · 第四日傍晚 · 前堂；在场来客：长崎素世。

<!-- node:day4.opening.87255a628b8c.1 -->
节点：`day4.opening.87255a628b8c.1`

**旁白**：暮色漫过檐角，素世端来第三只粗陶盏，衬上自己密针缝就的旧布杯垫。杯口略偏，她指尖刚要扶正，停了半息，只把自己的茶盏往手边挪近半寸。

<!-- node:day4.opening.8e1f51908d7a.1 -->
节点：`day4.opening.8e1f51908d7a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“今晚还等人？”

<!-- node:day4.opening.15ff14a0a876.1 -->
节点：`day4.opening.15ff14a0a876.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“没等谁。今天顺手，想多摆一只。”

<!-- node:day4.opening.ef759b0e481d.1 -->
节点：`day4.opening.ef759b0e481d.1`

**旁白**：立希垂眼扫过那只空盏，没再多问，转身拎起灶上微沸的铜壶，替她把将凉的茶汤续满。

<!-- node:day4.opening.909d75cb3852.1 -->
节点：`day4.opening.909d75cb3852.1`

**旁白**：山雾压得低，檐下接雨的豁口粗碗早已蓄满，碗底还沉着昨夜未干的旧泥。立希端出去倾在石阶外，素世跟到门框旁，伸手拢住雨棚被风扯松的一截油布。

<!-- node:day4.opening.7530cb019a0f.1 -->
节点：`day4.opening.7530cb019a0f.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“这处针脚松了。明儿雨歇了，我踩上去重新缝紧。”

<!-- node:day4.opening.f3f97c1bd55d.1 -->
节点：`day4.opening.f3f97c1bd55d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“檐口高，得搬木梯。”

<!-- node:day4.opening.fc267f2589d9.1 -->
节点：`day4.opening.fc267f2589d9.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“你在底下替我扶稳就好。”

<!-- node:day4.opening.3e9269c3195c.1 -->
节点：`day4.opening.3e9269c3195c.1`

**旁白**：立希低声应下，顺手拂落肩头水汽，记着等会儿把靠在后室旧木柜旁的长梯挪到廊下。

<!-- node:day4.opening.8e6527133ace.1 -->
节点：`day4.opening.8e6527133ace.1`

**旁白**：茶柜虚掩着一道缝，前三日留下的物件静静排在里面。乐奈那封火漆完好的信仍未拆封，诊疗签字副本压着细碎便笺，旁侧三张茶方上满是立希自己添改的墨痕。

<!-- node:day4.opening.9b480f7911de.1 -->
节点：`day4.opening.9b480f7911de.1`

**旁白**：子午道旧支线传来断续脚步，走近檐灯又停住。来客摘下玄色金属头盔，湿发贴在颊边。她关断腰间虎首权限器，俯身核过两遍，才妥帖装进屏蔽封套。

<!-- node:day4.opening.af80e0edd2a4.1 -->
节点：`day4.opening.af80e0edd2a4.1`

**旁白**：直到封套缝隙里最后一点冷青联网光彻底熄灭，她才整了整湿透的袖口，抬指轻叩木门。

#### 第二场 那一下开门声

时空：当下 · 茶馆前堂；在场来客：丰川祥子。

<!-- node:day4.opening.fdf6d76fc047.1 -->
节点：`day4.opening.fdf6d76fc047.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“冒昧打扰。我想向店家打听一只旧茶盏的来历。”

<!-- node:day4.opening.2eadb866aad0.1 -->
节点：`day4.opening.2eadb866aad0.1`

**旁白**：她嗓音温润平稳。立希侧身让开桌前，只见她先铺平一方素白干布，旧茶盏压住信封居中，日志与展陈抄件分列左右。纸边刚齐，她见手背蹭湿半星水渍，又细细拭了一遍。

<!-- node:day4.opening.c83147efbca4.1 -->
节点：`day4.opening.c83147efbca4.1`

**旁白**：祥子微微仰起脸，望向低檐下那盏补过裂纹的旧纸灯。暖灯映亮她微湿的眉睫，将带进屋的一身山雨寒气冲淡半分。

<!-- node:day4.opening.677e4b379ac9.1 -->
节点：`day4.opening.677e4b379ac9.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“这盏灯，还有这间茶舍，我找了许久。”

<!-- node:day4.opening.3a702119a3b3.1 -->
节点：`day4.opening.3a702119a3b3.1`

**旁白**：屏蔽封套的挂环勾住了腰带，她低手轻拨液态金属虎首外壳想理顺卡口。两枚玄色金属片错开，在静夜前堂迸出一声极短的机括脆响。

<!-- node:day4.opening.d22bd8da8ce4.1 -->
节点：`day4.opening.d22bd8da8ce4.1`

**旁白**：那声轻响落进耳底的刹那，立希霍然起身，木椅在青砖地上拖出一道刺耳钝声。

<!-- node:day4.opening.58b1384fd707.1 -->
节点：`day4.opening.58b1384fd707.1`

**旁白**：桌上粗陶杯应声倾倒，余温尚存的茶汤漫过干布，浸湿纸角。灶畔那柄窄刀几乎同时滑入立希右掌，寒刃横越桌面，尖端稳稳定在桌前半寸。

<!-- node:day4.opening.6d3e32f15ad6.1 -->
节点：`day4.opening.6d3e32f15ad6.1`

**旁白**：素世呼吸一紧，脚步无声退至侧门木框边，双手仍紧紧攥着那把尚未搁下的铜水壶。

<!-- node:day4.opening.c9e26c208729.1 -->
节点：`day4.opening.c9e26c208729.1`

**旁白**：祥子半分没去碰腰间虎首。她垂肩退开半寸，缓缓抬起空荡的双手，掌心朝外停在灯影之下，让立希将每一根指节都看得真切。

<!-- node:day4.opening.176c0c3fc6e6.1 -->
节点：`day4.opening.176c0c3fc6e6.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“丹凤门那道闸，是你开的。”

<!-- node:day4.opening.8b765e9d2552.1 -->
节点：`day4.opening.8b765e9d2552.1`

**旁白**：祥子的目光顺着寒刃一路滑向立希紧绷的虎口与握刀旧姿。她唇瓣轻动了一下，方才维持的端正仪态蓦地裂开一隙，摊平的十指微微蜷起。

<!-- node:day4.opening.c7e76db16583.1 -->
节点：`day4.opening.c7e76db16583.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“你……你是……”

<!-- node:day4.opening.fc4b2fff9c80.1 -->
节点：`day4.opening.fc4b2fff9c80.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“别看刀。看着我。”

<!-- node:day4.opening.bf2653ab0f23.1 -->
节点：`day4.opening.bf2653ab0f23.1`

**旁白**：祥子慢慢挪开视线，穿过摇晃的灯影，定定落回立希眉眼间。她喉间动了两回，像是早已认出旧人，却连那一个姓氏也不敢贸然唤出口。

<!-- node:day4.opening.21dde207c83b.1 -->
节点：`day4.opening.21dde207c83b.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“丹凤门外层节点确以我的身份开启。但落闸那一刻，我的意识已被外部接管。”

<!-- node:day4.opening.ffef391d99af.1 -->
节点：`day4.opening.ffef391d99af.1`

**旁白**：立希腕骨纹丝不动，寒刃的尖端连半分也不曾垂低，冷光映在翻倒的茶渍里。

<!-- node:day4.opening.4695417c76ca.1 -->
节点：`day4.opening.4695417c76ca.1`

**旁白**：檐外夜风扑打纸窗，祥子脊背挺得更直，只克制地吸进一口发凉的短气。

<!-- node:day4.opening.5dd89b184d6e.1 -->
节点：`day4.opening.5dd89b184d6e.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“后来我清醒了。我亲眼看着你们被带走，站在原地，没有阻拦。”

<!-- node:day4.opening.93b3573ed2fe.1 -->
节点：`day4.opening.93b3573ed2fe.1`

**旁白**：话音落定，她指尖已止不住地细颤。祥子非但没收回手，反倒将双掌按得更平，连湿润袖口也规矩地往后褪开半寸，任凉茶浸过指沿。

### 第四日 门开以后 · 观察旧物

序列：`day4.observation`

#### 第四场 不属于她的指令

时空：当下 · 茶馆桌边；在场来客：丰川祥子。

<!-- node:day4.observation.55e08ff5cdd0.1 -->
节点：`day4.observation.55e08ff5cdd0.1`

**旁白**：冷白打印纸上，丹凤门权限日志赫然嵌着一段外部注入的通道轨迹。系统已放行开门指令，可祥子本人的神经自主反馈却停在离线断开状态。

<!-- node:day4.observation.8966e6a8d44f.1 -->
节点：`day4.observation.8966e6a8d44f.1`

**旁白**：立希指腹停在那串灰黑代码上。颈后旧接口猛地针扎般一痛，记忆深处恍惚掠过战甲目镜角落闪出的同款异源标记，可再往前追，画面便碎成黑雾。

<!-- node:day4.observation.95a8d241c9c0.1 -->
节点：`day4.observation.95a8d241c9c0.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“这串外部通道号，当晚在门下也跳过。”

<!-- node:day4.observation.24cfbcd0d013.1 -->
节点：`day4.observation.24cfbcd0d013.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**丰川祥子**：“近卫战甲的本地诊断会截留残片。节点用我的身份放行，你目镜里最先跳出的就是我的签章。”

<!-- node:day4.observation.844250f40052.1 -->
节点：`day4.observation.844250f40052.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“权限源头，清清楚楚标着你的名字。”

<!-- node:day4.observation.bcc7af44c870.1 -->
节点：`day4.observation.bcc7af44c870.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**丰川祥子**：“是。签章归我名下。”

<!-- node:day4.observation.ec8a004272f6.1 -->
节点：`day4.observation.ec8a004272f6.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“可你名字后头，紧跟着另一条外接通道。”

<!-- node:day4.observation.e7edb19c676d.1 -->
节点：`day4.observation.e7edb19c676d.1`

**旁白**：祥子颔首，从节点转向讲到暮鼓骤断、廊闸落锁。立希在吻合处轻点纸面，错位处便冷声摇头；祥子依言停住重述，素世则悄悄添上白纸，把对不上的缺口分列两旁。

<!-- node:day4.observation.6edc4e9c51e9.1 -->
节点：`day4.observation.6edc4e9c51e9.1`

**旁白**：常辉展陈抄件印着堂皇的复城颂词，页边夹注着 757 年香积寺近郊激战的地理考释。立希指尖一拨将它推开，底下赫然露出丹凤门节点的冰冷日志标题。

<!-- node:day4.observation.b54d50f81353.1 -->
节点：`day4.observation.b54d50f81353.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“两码事。香积寺和丹凤门隔着半座城。”

<!-- node:day4.observation.8ba3b7efed39.1 -->
节点：`day4.observation.8ba3b7efed39.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**丰川祥子**：“757 年那场收复战在城南香积寺，旧朱雀大街原也不通丹凤门。常辉把后来的权限记录拼进同一场展陈，翻过页去，只剩一句‘长安复归如常’。”

<!-- node:day4.observation.a705ab536584.1 -->
节点：`day4.observation.a705ab536584.1`

**旁白**：话音渐低，祥子的视线落回桌面那只釉色暗哑的旧茶盏，指节在干布边缘无声收拢。

<!-- node:day4.observation.b3cb049671a1.1 -->
节点：`day4.observation.b3cb049671a1.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**丰川祥子**：“至于那晚的人丢在何处，展馆一字未提。”

<!-- node:day4.observation.6161bbf45d9e.1 -->
节点：`day4.observation.6161bbf45d9e.1`

**旁白**：另页押送转接单签着别处机构的调档编号。千早爱音的旧籍旁列着带离时刻与裂隙设施接触告警，立希指腹顺横线滑过‘处置状态’，再往右，只余大片苍白空纸。

<!-- node:day4.observation.1ba974e157f8.1 -->
节点：`day4.observation.1ba974e157f8.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你亲眼看见她被推下去了？”

<!-- node:day4.observation.5716bbd037e6.1 -->
节点：`day4.observation.5716bbd037e6.1`

**旁白**：祥子缓缓摇头，湿发垂过肩侧，在暖灯下投出一道发冷的斜影。

<!-- node:day4.observation.5caf7aaf9375.1 -->
节点：`day4.observation.5caf7aaf9375.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**丰川祥子**：“我亲眼见到的只有扣押与拆散。这张转接单是我后来另寻的档案，经手过谁、有没有遭人删改，我不敢替它作保。”

<!-- node:day4.observation.21c4de6c18b4.1 -->
节点：`day4.observation.21c4de6c18b4.1`

**旁白**：立希翻开包茶纸订成的手账，与转接页并置灯下。押离时的袖口、朝前探出的手势，零散残片一一咬合；唯独那栏空白横在眼底，两人都再难添下半字。

<!-- node:day4.observation.83bde266b1a2.1 -->
节点：`day4.observation.83bde266b1a2.1`

**旁白**：沉默漫过木案，立希终于抬手，将横在桌前的窄刀往自己身侧撤回了半寸。

<!-- node:day4.observation.36b1dd7631d8.1 -->
节点：`day4.observation.36b1dd7631d8.1`

**旁白**：祥子紧绷的肩线略微沉下，可右手却不自觉拾起干布，一遍又一遍去拭早已干燥的盏沿。不存在的水痕被来回摩挲，素白布角很快捻出了细皱。

<!-- node:day4.observation.8bcfa159363c.1 -->
节点：`day4.observation.8bcfa159363c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你恢复意识以后，场子里站着谁？”

<!-- node:day4.observation.d0fbc76cef74.1 -->
节点：`day4.observation.d0fbc76cef74.1`

**旁白**：祥子擦拭的动作陡然凝住，指腹僵在微凉的釉口，再没能往下挪动半分。

### 第四日 门开以后 · 桌边交谈

序列：`day4.conversation`

#### 第三场 先把刀放到够得到的地方

时空：当下 · 茶舍；在场来客：丰川祥子。

<!-- node:day4.conversation.e7c119ca7158.1 -->
节点：`day4.conversation.e7c119ca7158.1`

**旁白**：立希左手死死抠进漆木桌沿，指节泛白，胸口压着一阵发闷的急喘。檐外暮鼓的余振似乎又顺着朱雀主轴压了过来，将屋里的茶香逼得发寒。

<!-- node:day4.conversation.a4692b0092b6.1 -->
节点：`day4.conversation.a4692b0092b6.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“刀不必急着入鞘。丹凤门节点的权限日志全在这里，请你一页一页核对。”

<!-- node:day4.conversation.fb5a68e773ba.1 -->
节点：`day4.conversation.fb5a68e773ba.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你打算核到哪一行才肯收场？”

<!-- node:day4.conversation.9a0bdf3d07c7.1 -->
节点：`day4.conversation.9a0bdf3d07c7.1`

**旁白**：祥子眼帘微垂，右手极其克制地抚过腰间液态金属虎首，确认锁扣仍严丝合缝，才重新抬起目光迎向立希。她的脊背挺得笔直，呼吸却比方才更轻。

<!-- node:day4.conversation.b997a1a87c06.1 -->
节点：`day4.conversation.b997a1a87c06.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“我恢复意识以后、站着没动的那几分钟，也一并留着。一页没少。”

<!-- node:day4.conversation.a3c5b2bd6f0e.1 -->
节点：`day4.conversation.a3c5b2bd6f0e.1`

**旁白**：立希盯着她看了一息，才将窄刀横搁在自己右手触手可及的案边。刀未入鞘，冷刃仍映着檐外微弱的青雨。

<!-- node:day4.conversation.ebe68f38e8a3.1 -->
节点：`day4.conversation.ebe68f38e8a3.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“往后退半步。”

<!-- node:day4.conversation.85ddd5cb96eb.1 -->
节点：`day4.conversation.85ddd5cb96eb.1`

**旁白**：祥子依言后撤半步，靴跟轻磕砖缝。余光瞥见侧门边素世掌中铜壶微晃，她下意识抬步想去接，立希搁在桌畔的右指立时绷起。

<!-- node:day4.conversation.b5c68f75fcde.1 -->
节点：`day4.conversation.b5c68f75fcde.1`

**旁白**：祥子伸到半空的手骤然定住，离壶柄只差寸许。她极其规矩地收回指尖，顺手将桌角那枚早已摆正的茶托又转齐了半分，不再越雷池一步。

<!-- node:day4.conversation.e928e909f8f6.1 -->
节点：`day4.conversation.e928e909f8f6.1`

**旁白**：素世稳住手腕，独自将铜壶稳妥搁回侧桌。过了半晌，她才捧来几枚磨圆边角的旧铜镇纸摆在桌沿外侧，静候立希颔首，方肯再近一步。

<!-- node:day4.conversation.choice-6 -->
节点：`day4.conversation.choice-6`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**玩家选择：请选择立希的回应**

- `triangulate_evidence` 先核日志、诊断和你的口述（作用范围：`conversation`）
  【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】
- `harm_before_control` 先把我看见的留下，再核对控制（作用范围：`conversation`）
  【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

<!-- node:day4.conversation.17bd26fff4ad.1 -->
节点：`day4.conversation.17bd26fff4ad.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `triangulate_evidence`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“哪条指令先下，你哪一秒恢复意识。拆成两笔说。”

<!-- node:day4.conversation.ae797525427b.1 -->
节点：`day4.conversation.ae797525427b.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `triangulate_evidence`。**

**旁白**：祥子双手扶住纸角，端端正正将权限日志转向立希。她指尖虚停在原始时序表旁，与墨字隔开一线礼貌空隙，半字不先提自己的惊惧。

<!-- node:day4.conversation.9c88a4185a3b.1 -->
节点：`day4.conversation.9c88a4185a3b.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `triangulate_evidence`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“前半段密钥由外部通道强行写入，与我意识断连。往后第三行，才是我恢复自主感知的时间戳。”

<!-- node:day4.conversation.a567d842abd5.1 -->
节点：`day4.conversation.a567d842abd5.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `harm_before_control`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你当时躲开眼神低下头。别急着拿系统日志把这茬盖过去。”

<!-- node:day4.conversation.fa57031a4460.1 -->
节点：`day4.conversation.fa57031a4460.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `harm_before_control`。**

**旁白**：祥子垂下眼睑，目光落在桌案那滩早已转凉的茶水上。冷茶映着纸灯淡黄的轮廓，连一丝涟漪也没有。

<!-- node:day4.conversation.0879b9adedb1.1 -->
节点：`day4.conversation.0879b9adedb1.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `harm_before_control`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“我记得。她当时还在看着我，是我先挪开了眼。我怕多看一秒，就再没法假装自己动弹不得。”

<!-- node:day4.conversation.c2122ded0245.1 -->
节点：`day4.conversation.c2122ded0245.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `harm_before_control`。**

**旁白**：堂内静得能听见炭火轻爆。立希搁在刀柄旁侧的五指一寸寸收拢，指节压得木漆微微作响。

<!-- node:day4.conversation.ca0bbcf3e9df.1 -->
节点：`day4.conversation.ca0bbcf3e9df.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `harm_before_control`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“行了。现在翻出来，看你那段外接指令。”

<!-- node:day4.conversation.957984477a3a.1 -->
节点：`day4.conversation.957984477a3a.1`

**旁白**：祥子依言将几份档案逐页摊开，纸角参差不齐地错落灯下。她指尖下意识抬起半寸想抚齐边线，瞥见立希手仍停在刀旁，便规矩地收手落回膝头。

### 第四日 门开以后 · 调茶前

序列：`day4.pre-brew`

#### 第五场 还没有凉的桂花

时空：当下 · 灶间与桌边；在场来客：丰川祥子。

<!-- node:day4.pre-brew.143a6fa65531.1 -->
节点：`day4.pre-brew.143a6fa65531.1`

**旁白**：立希起身走回灶间，拨旺几近暗淡的炭火。她顺手收走案上倾倒的粗陶杯，唯独将祥子带来的那只旧茶盏留在灯影正中。

<!-- node:day4.pre-brew.24e1149c722d.1 -->
节点：`day4.pre-brew.24e1149c722d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“喝不喝茶？”

<!-- node:day4.pre-brew.463d632e0d2f.1 -->
节点：`day4.pre-brew.463d632e0d2f.1`

**旁白**：祥子先望向灶间跃起的红炭，停顿两息才转眸看向立希，掌心里那方揉皱的干布始终攥得死紧。

<!-- node:day4.pre-brew.f674df8c9c8b.1 -->
节点：`day4.pre-brew.f674df8c9c8b.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“要。劳烦你……若你还愿意为我沏上一盏。”

<!-- node:day4.pre-brew.29f6979e60d6.1 -->
节点：`day4.pre-brew.29f6979e60d6.1`

**旁白**：立希推开茶柜取乌龙，动作干脆，指尖触到桂花瓷罐时却缓了下来。第一日抄的白茶茶方就在一旁，她顺手将两页隔开不循旧例，罐沿沾着的一粒干花屑，连拭两回才蹭净。

<!-- node:day4.pre-brew.77910f1f7127.1 -->
节点：`day4.pre-brew.77910f1f7127.1`

**旁白**：祥子双手扶住案上空盏，将釉面慢慢转正，指腹在杯壁停顿良久，终究没敢把杯耳旋到自己平素最顺手的朝向。

<!-- node:day4.pre-brew.ae4e58fcbeef.1 -->
节点：`day4.pre-brew.ae4e58fcbeef.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“我恢复意识时，死源在场主导清剿，霓克斯负责接管我们的意识。除这两个代号外，更上层的调令我未曾见过，不敢妄加揣测。”

<!-- node:day4.pre-brew.e95f179a5fff.1 -->
节点：`day4.pre-brew.e95f179a5fff.1`

**旁白**：她垂眸想去端那只空茶盏，指节一僵，竟没能将瓷壁提离干布半寸。

<!-- node:day4.pre-brew.c604255d2d6d.1 -->
节点：`day4.pre-brew.c604255d2d6d.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“那时你还在死撑，她的咒光已断断续续接不上了。我其实……已经能迈开步子。”

<!-- node:day4.pre-brew.deaa6c32ffd7.1 -->
节点：`day4.pre-brew.deaa6c32ffd7.1`

**旁白**：灶上铜壶开始低低鸣响，立希静立在桌案对面，目光冷峻，没有伸手替她把那只略歪的茶盏扶正。

### 第四日 门开以后 · 茶后与回忆

序列：`day4.post-tea`

#### 茶后的回应

时空：当下 · 茶舍；在场来客：丰川祥子。

<!-- node:day4.post-tea.3808cfbe9ffe.1 -->
节点：`day4.post-tea.3808cfbe9ffe.1`

**出现条件：当日调茶评级为 A。**

**旁白**：乌龙茶汤裹着桂花清气落喉，竟与旧茶盏沉淀的余韵严丝合缝。门闸轻响、战甲目镜闪过的异源标记、祥子恢复神智后低垂的眼，终于在灯下排清了先后。

<!-- node:day4.post-tea.33b14ea09572.1 -->
节点：`day4.post-tea.33b14ea09572.1`

**出现条件：当日调茶评级为 B。**

**旁白**：桂花茶香近在唇齿，可那声落闸脆响却像隔了一重冷水，忽远忽近。亮处立着祥子，开门前究竟谁下过令仍模糊一片；立希只将日志拽近杯旁，逐字按在眼底核看。

<!-- node:day4.post-tea.101c3933223b.1 -->
节点：`day4.post-tea.101c3933223b.1`

**出现条件：当日调茶评级为 C。**

**旁白**：茶汤刚沾舌尖，立希胸口猛地像被铁箍勒紧，呼吸骤乱。祥子一眼瞥见她右手本能往桌畔摸索刀柄，当即放下掌中所有抄件，连坐姿也一并定住。

<!-- node:day4.post-tea.24c8e46c2a63.1 -->
节点：`day4.post-tea.24c8e46c2a63.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**丰川祥子**：“我先停口。记录原样留在这里，一页不动。”

<!-- node:day4.post-tea.6bf576bc7d93.1 -->
节点：`day4.post-tea.6bf576bc7d93.1`

**出现条件：当日调茶评级为 C。**

**旁白**：立希沉沉颔首，反手扣住身旁木椅靠背借了半分力，终于不再挺着肩颈硬撑。

#### 第六场 她伸手时还想回来

时空：过去 · 丹凤门外层；在场来客：千早爱音。

<!-- node:day4.post-tea.64b06d297136.1 -->
节点：`day4.post-tea.64b06d297136.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：临出长安内坊前，暖灯照着狭窄备装间。爱音踮起半寸替立希扣紧护腕，又顺手把那枚系着旧绳的青玉吊坠塞进她领口里衬，指腹轻轻按平一截磨毛的缝线。

<!-- node:day4.post-tea.b86cc8b98f08.1 -->
节点：`day4.post-tea.b86cc8b98f08.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“回茶舍就换根粗线。别拿‘还能凑合’糊弄我，你一拔刀准先磨断这儿。”

<!-- node:day4.post-tea.d4fbae1d9c48.1 -->
节点：`day4.post-tea.d4fbae1d9c48.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“还牢着呢，没断。”

<!-- node:day4.post-tea.e2e4464303e0.1 -->
节点：`day4.post-tea.e2e4464303e0.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“等你磨散架了才麻烦。快答应，收队以后乖乖把袖子交给我。”

<!-- node:day4.post-tea.4f4ac6627af6.1 -->
节点：`day4.post-tea.4f4ac6627af6.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音把翘起的短线头仔细掖回袖内，顺势在立希手背轻拍一记。立希掌心微翻，短暂地扣住她温热的指尖，旋即松开。

<!-- node:day4.post-tea.394f34f89a29.1 -->
节点：`day4.post-tea.394f34f89a29.1`

**出现条件：当日调茶评级为 A。**

**旁白**：丹凤门外层的权限灯逐盏翻绿。高墙深处没有山风，唯有送风口吐出均匀刺骨的冷气；立希先跨入半步，自然侧身将爱音护进自己内侧。

<!-- node:day4.post-tea.a2bb71fcf460.1 -->
节点：`day4.post-tea.a2bb71fcf460.1`

**出现条件：当日调茶评级为 A。**

**旁白**：前方接应通路却没按约定亮灯。战甲目镜右角猛地掠过一条异源通道告警，太快太刺眼，立希只来得及辨清权限签章上浮着祥子的名字。

<!-- node:day4.post-tea.2b090fb85c3b.1 -->
节点：`day4.post-tea.2b090fb85c3b.1`

**出现条件：当日调茶评级为 A。**

**旁白**：沉重合金闸门轰然封死退路，冷青应急灯下，成列黑甲死士无声涌出两侧暗口。

<!-- node:day4.post-tea.9dcf392c2db1.1 -->
节点：`day4.post-tea.9dcf392c2db1.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希反手拔刀，顺势将爱音护向身后。爱音却扶住她肩侧稳住脚步，一道清亮咒光越过立希肩头直顶坠落的闸板，硬生生撑住片刻，目光已转向别处寻路。

<!-- node:day4.post-tea.307e4af8f13b.1 -->
节点：`day4.post-tea.307e4af8f13b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：惊讶 `surprised`｜动作：`Behavior_surprised`｜表情：无独立表情标签】

**千早爱音**：“走左侧暗廊！”

<!-- node:day4.post-tea.e3996d0f8ea4.1 -->
节点：`day4.post-tea.e3996d0f8ea4.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希旋身突入，左侧通道的防爆闸却已严丝合缝落底。她猛然回眸寻向高台灯下的祥子，那人挺直立在冷青光柱里，双臂僵直，宛如提线尚未接通的偶人。

<!-- node:day4.post-tea.4283cc0eaad2.1 -->
节点：`day4.post-tea.4283cc0eaad2.1`

**出现条件：当日调茶评级为 A。**

**旁白**：一道尖锐压制指令拦腰截断城楼暮鼓。战甲右肩驱动陡然失灵，破损的灰白甲片擦出乱星，立希被震得单膝砸地，仅凭长刀撑住倾颓的重心。

<!-- node:day4.post-tea.1d3c0459cc98.1 -->
节点：`day4.post-tea.1d3c0459cc98.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音跌撞冲回身侧死拽住她臂弯，原本澄明的咒光已紊乱发颤，沿着颤抖的指缝明灭不定。

<!-- node:day4.post-tea.a823b2394bb0.1 -->
节点：`day4.post-tea.a823b2394bb0.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**千早爱音**：“快起来！我还能撑住！”

<!-- node:day4.post-tea.1771dd306b5b.1 -->
节点：`day4.post-tea.1771dd306b5b.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音声音发哑，掌心抖得厉害却死不松劲。立希借那股力道撑身跃起，反手将她护到背后，以半边失灵的肩甲硬扛下第二轮猛撞。

<!-- node:day4.post-tea.89879f74eb1e.1 -->
节点：`day4.post-tea.89879f74eb1e.1`

**出现条件：当日调茶评级为 A。**

**旁白**：就在这时，灯下的祥子终于动了。她视线先撞上喘息失控的立希，又滑向围拢的持械死士，垂在身侧的十指慢慢攥死；立希等着她抬手，那五指却一寸寸松了开去。

<!-- node:day4.post-tea.b93df40de07f.1 -->
节点：`day4.post-tea.b93df40de07f.1`

**出现条件：当日调茶评级为 A。**

**旁白**：穿过紊乱跳动的咒光与尘烟，立希一动不动，直直望进她的眼底。

<!-- node:day4.post-tea.cb32e3b11588.1 -->
节点：`day4.post-tea.cb32e3b11588.1`

**出现条件：当日调茶评级为 A。**

**旁白**：高台冷光之下，祥子避开视线，缓缓低下了头。

<!-- node:day4.post-tea.be5e27b501f0.1 -->
节点：`day4.post-tea.be5e27b501f0.1`

**出现条件：当日调茶评级为 A。**

**旁白**：战甲胸侧主扣带崩然弹断。爱音急促的呼唤近在耳畔，紧接着脚下地砖天旋地转，掌中窄刀被硬生生缴走，一道刺目惨白强光迎面吞没了全部视野。

#### 第六场 她伸手时还想回来

时空：过去 · 被捕后的分离处；在场来客：千早爱音。

<!-- node:day4.post-tea.cc10f4a51b0b.1 -->
节点：`day4.post-tea.cc10f4a51b0b.1`

**出现条件：当日调茶评级为 A。**

**旁白**：冰冷的束缚锁环死扣住立希双腕，她拼命弓背也只能往前探出半尺。爱音正被架往相反通道，硬拧过肩头，伸直手臂朝她拼力够来。

<!-- node:day4.post-tea.343f96537f02.1 -->
节点：`day4.post-tea.343f96537f02.1`

**出现条件：当日调茶评级为 A。**

**旁白**：指尖堪堪擦过爱音的袖边，甚至勾住了那截尚未拆换的松线。只攥牢了一刹，腕间拘束带咔哒收紧一格，布料与体温终究被强行扯离指缝。

<!-- node:day4.post-tea.304eead0df87.1 -->
节点：`day4.post-tea.304eead0df87.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“爱音！抓紧！”

<!-- node:day4.post-tea.c1ecf8541a1b.1 -->
节点：`day4.post-tea.c1ecf8541a1b.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音唇形急促开合，话音却被合拢的厚重隔离门彻底截死。门缝合严前的最后一瞬，只余她仍拼命向前探着的手。

#### 第六场 她伸手时还想回来

时空：过去 · 裂隙设施；在场来客：无（舞台只保留立希）。

<!-- node:day4.post-tea.8241f182d093.1 -->
节点：`day4.post-tea.8241f182d093.1`

**出现条件：当日调茶评级为 A。**

**旁白**：大明宫中枢深处的冷光不像长安坊灯，有一侧悬在半空永不落地。立希被铁扣压在低处，视野昏沉模糊，连抬头也做不到。

<!-- node:day4.post-tea.c955a1fa26b7.1 -->
节点：`day4.post-tea.c955a1fa26b7.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音在那片深不见底的裂隙冷光前剧烈挣扎了一下。背后黑影伸手一推，她踉跄旋过半身，慌乱目光仍穿透光晕，急切搜寻立希所在的方向。

<!-- node:day4.post-tea.ed6ccc3bcf84.1 -->
节点：`day4.post-tea.ed6ccc3bcf84.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音胸口剧烈起伏，张着口急促喘息，半空里的五指接连抓空，却仍倔强地朝立希这边探伸，似想拽住哪怕半寸衣角。

<!-- node:day4.post-tea.90096dda50ce.1 -->
节点：`day4.post-tea.90096dda50ce.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希咬紧牙关拼尽全身气力前扑，合金束缚带随之发出冷响，将她肩背勒得更死。

<!-- node:day4.post-tea.9a80f37ce3db.1 -->
节点：`day4.post-tea.9a80f37ce3db.1`

**出现条件：当日调茶评级为 A。**

**旁白**：那只朝她伸来的手越过裂隙冷光的边缘，悄无声息地没入空处，不见了。

<!-- node:day4.post-tea.928067db3078.1 -->
节点：`day4.post-tea.928067db3078.1`

**出现条件：当日调茶评级为 A。**

**旁白**：中枢仪器的平稳提示音照旧回荡，无人宣告光幕彼端究竟发生了什么。立希睁大眼等那只手再探出来，眼前却只剩一片冷青。

#### 第六场 她伸手时还想回来

时空：过去 · 丹凤门外层；在场来客：千早爱音。

<!-- node:day4.post-tea.79a3aca48983.1 -->
节点：`day4.post-tea.79a3aca48983.1`

**出现条件：当日调茶评级为 B。**

**旁白**：权限门亮了灯，转瞬落锁。爱音死死拉住她手腕，掌心烧得发烫；再挣扎抬眼时，高台灯下的祥子分明已回过神看过来，却缓缓低下了头。

<!-- node:day4.post-tea.84be29f4b701.1 -->
节点：`day4.post-tea.84be29f4b701.1`

**出现条件：当日调茶评级为 B。**

**旁白**：记忆断开，只残存被生生拆散时一截磨松的袖口。遥远冷光前，有只手拼命向她探来，指尖尚未触及便隐没无踪。

<!-- node:day4.post-tea.b7e9dbfc7cd3.1 -->
节点：`day4.post-tea.b7e9dbfc7cd3.1`

**出现条件：当日调茶评级为 B。**

**旁白**：再往前便是一片白噪。立希看不真切开门那一刻究竟谁动了权限，只好从耳畔残余的机括响退回灯下日志，逐行核查战甲诊断的异常。

#### 第六场 她伸手时还想回来

时空：过去 · 丹凤门外层；在场来客：无（舞台只保留立希）。

<!-- node:day4.post-tea.47dfc0f62dfd.1 -->
节点：`day4.post-tea.47dfc0f62dfd.1`

**出现条件：当日调茶评级为 C。**

**旁白**：沉重战甲紧压着肩骨，她的掌心却一直拼命向前探去。奇异冷光每跳闪一回，腕上铜扣便收紧一格，直到五指彻底脱力垂落。

<!-- node:day4.post-tea.8de7d3990b91.1 -->
节点：`day4.post-tea.8de7d3990b91.1`

**出现条件：当日调茶评级为 C。**

**旁白**：她分明记得自己苦等过谁出手相救，也记得对面那人移开了目光。面容在雾中聚了又散，即便纸上姓名墨迹清晰，她也没有勉强将字句拼成虚假画面。

#### 第六场 她伸手时还想回来

时空：当下 · 茶舍；在场来客：丰川祥子。

<!-- node:day4.post-tea.6101e79edd47.1 -->
节点：`day4.post-tea.6101e79edd47.1`

**旁白**：暖黄灯火重新映回眼底。立希低头看着自己死攥着的茶舍旧袖口，拇指在布料内侧反复摩挲，那里平整空荡，早已被握出一团凌乱皱痕。

<!-- node:day4.post-tea.943d9d9e3ed4.1 -->
节点：`day4.post-tea.943d9d9e3ed4.1`

**旁白**：呼吸在静默里放慢，她垂着眼，一根接一根，将僵硬的五指从布料里松开。

<!-- node:day4.post-tea.14a0cd075043.1 -->
节点：`day4.post-tea.14a0cd075043.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你恢复意识以后，朝我这边看过一眼。”

<!-- node:day4.post-tea.4b7565c4392a.1 -->
节点：`day4.post-tea.4b7565c4392a.1`

**旁白**：祥子将原本抵在桌边的十指收回膝上，指尖紧紧扣住深色衣摆，背脊却丝毫不曾弓弯。

<!-- node:day4.post-tea.bcc7af44c870.1 -->
节点：`day4.post-tea.bcc7af44c870.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“……是。我醒着，看得一清二楚。”

<!-- node:day4.post-tea.3ff01c44fd7a.1 -->
节点：`day4.post-tea.3ff01c44fd7a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你也知道，我当时在等你出手。”

<!-- node:day4.post-tea.666999116175.1 -->
节点：`day4.post-tea.666999116175.1`

**旁白**：檐外夜风穿过竹帘，炭火低低爆了一声。过了许久，祥子才沉沉颔首。

<!-- node:day4.post-tea.99fb494ac1e9.1 -->
节点：`day4.post-tea.99fb494ac1e9.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“我知道。我怕得动弹不得，心里只盼着只要不抬头，她们就还没点到我。我那时……一直在等你别再看我。”

<!-- node:day4.post-tea.9793ce8be3ea.1 -->
节点：`day4.post-tea.9793ce8be3ea.1`

**旁白**：立希垂眸重新扫过那叠冷白权限日志，指腹在外部通道那行划过，随后将整份档案推到一旁。

<!-- node:day4.post-tea.eecfb0b2bb2f.1 -->
节点：`day4.post-tea.eecfb0b2bb2f.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“是谁开的丹凤门，那笔账我改掉。”

<!-- node:day4.post-tea.ed53c78a0c92.1 -->
节点：`day4.post-tea.ed53c78a0c92.1`

**旁白**：祥子肩背微微一震，原本压得发浅的呼吸猝然滞了半拍。

<!-- node:day4.post-tea.cfc9fb8441d1.1 -->
节点：`day4.post-tea.cfc9fb8441d1.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“可你清醒后低下头那几分钟，我原样留着。”

<!-- node:day4.post-tea.79c0e6d7a9df.1 -->
节点：`day4.post-tea.79c0e6d7a9df.1`

**旁白**：灯影摇曳在旧瓷釉面，这一回，祥子没有再去碰那方干布，也没有再伸手校准桌角略偏的茶盏。

#### 第七场 信还封着

时空：当下 · 茶馆桌边；在场来客：丰川祥子。

<!-- node:day4.post-tea.choice-7 -->
节点：`day4.post-tea.choice-7`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**玩家选择：请选择立希的回应**

- `not_yet_forgiven` 承认控制的事实，暂时不原谅（作用范围：`post-tea`）
  【Live2D｜目标：丰川祥子 `sakiko`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】
- `try_to_forgive` 愿意尝试原谅，责任仍需继续（作用范围：`post-tea`）
  【Live2D｜目标：丰川祥子 `sakiko`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

<!-- node:day4.post-tea.b04018eadee8.1 -->
节点：`day4.post-tea.b04018eadee8.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `not_yet_forgiven`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“落闸的账，我不会再冤到你头上。可只要你坐在这盏灯下，我眼前还是那晚她被拖走的样子。”

<!-- node:day4.post-tea.79d12f2469f2.1 -->
节点：`day4.post-tea.79d12f2469f2.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `not_yet_forgiven`。**

**旁白**：祥子顺着灯影回望向方才自己退立过的半步之外，指尖轻轻抚过腰间屏蔽封套冰凉的边缘。

<!-- node:day4.post-tea.3e0e10c5e678.1 -->
节点：`day4.post-tea.3e0e10c5e678.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `not_yet_forgiven`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我现在原谅不了你。”

<!-- node:day4.post-tea.c75467a93142.1 -->
节点：`day4.post-tea.c75467a93142.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `not_yet_forgiven`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“我听清了。那我坐得再远些。”

<!-- node:day4.post-tea.bc0347330b7d.1 -->
节点：`day4.post-tea.bc0347330b7d.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `not_yet_forgiven`。**

**旁白**：她礼数周全地离席起身，一步步退到靠门更远的那张冷木凳落座。那盏桂花乌龙仍留在原处，她看了一眼，没开口讨着端走。

<!-- node:day4.post-tea.f79a22b87549.1 -->
节点：`day4.post-tea.f79a22b87549.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

**旁白**：沉默良久，立希弯身抓住那张空置的旧木椅，往桌沿稍稍拽近了两寸。

<!-- node:day4.post-tea.2180d2cd7cad.1 -->
节点：`day4.post-tea.2180d2cd7cad.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“坐吧。我肯接着听你讲完，但哪天听不下去了，我会直接让你走。”

<!-- node:day4.post-tea.e0cd44d045bb.1 -->
节点：`day4.post-tea.e0cd44d045bb.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“届时请你直说。我绝不逗留。”

<!-- node:day4.post-tea.ce5befce09f1.1 -->
节点：`day4.post-tea.ce5befce09f1.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“还有，缺了的那几段档案，别停手。”

<!-- node:day4.post-tea.2c46c3d1671d.1 -->
节点：`day4.post-tea.2c46c3d1671d.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“我会接着查下去。”

<!-- node:day4.post-tea.b355e15b4837.1 -->
节点：`day4.post-tea.b355e15b4837.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

**旁白**：祥子欠身坐回椅边，双手捧起早已转凉的茶盏，慢慢啜了一口。立希的手在铜壶旁顿了一瞬，终究没替她续热汤，却也没有起身离席，只坐回茶案对端。

<!-- node:day4.post-tea.0bd841b1e36f.1 -->
节点：`day4.post-tea.0bd841b1e36f.1`

**旁白**：屋里安静了片刻，祥子微抬指尖，点向压在旧茶盏底下的那只素白信封。

<!-- node:day4.post-tea.8ba4932504ba.1 -->
节点：`day4.post-tea.8ba4932504ba.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“还剩这最后一件。你现在……愿意拆开看看吗？”

<!-- node:day4.post-tea.568fe77eee28.1 -->
节点：`day4.post-tea.568fe77eee28.1`

**旁白**：立希视线落在完好的旧封口上，停了一瞬，无声颔首。祥子先将那只旧茶盏翻扣掌中，露出圈足底下被经年摩挲得发浅的刻字。

<!-- node:day4.post-tea.8acf9f2d1a34.1 -->
节点：`day4.post-tea.8acf9f2d1a34.1`

**旁白**：泛白的刻痕斜映着暖灯，一行小字仍依稀可辨，“灯亮着，就还有能回来的人。”

<!-- node:day4.post-tea.fdf420fb0f2f.1 -->
节点：`day4.post-tea.fdf420fb0f2f.1`

**旁白**：立希伸出拇指，顺着粗糙的旧釉圈足慢慢抚过一圈，指尖停在刻痕尽头，迟迟没去触碰旁边的信纸。

<!-- node:day4.post-tea.a546d424338f.1 -->
节点：`day4.post-tea.a546d424338f.1`

**旁白**：祥子将封套微倾，指尖点在角落一枚褪色的旧寄存签上。印章日期分明早于丹凤门那夜，编号也与另册留存的寄存底单严丝合缝。

<!-- node:day4.post-tea.ac01425ce815.1 -->
节点：`day4.post-tea.ac01425ce815.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“我寻到它时，信便压在盏下，寄存签和编号都在出事之前。我曾奢望过这是她脱险后寄出的……可凭据摆在这里，我不能骗你。”

<!-- node:day4.post-tea.45ec6c0e30ae.1 -->
节点：`day4.post-tea.45ec6c0e30ae.1`

**旁白**：祥子轻手抽出信笺，沿着早已被反复展平的旧折痕，在案头暖灯下铺开。

<!-- node:day4.post-tea.82ebd7f8d484.1 -->
节点：`day4.post-tea.82ebd7f8d484.1`

**旁白**：宣纸边缘已微微泛黄，墨迹却仍飞扬明朗。寄存签上那个日期，偏偏停在丹凤门伏击以前。

<!-- node:day4.post-tea.5879f5370803.1 -->
节点：`day4.post-tea.5879f5370803.1`

**旁白**：祥子，展信如晤。

<!-- node:day4.post-tea.85391e15ec50.1 -->
节点：`day4.post-tea.85391e15ec50.1`

**旁白**：这只茶盏若辗转到了你手里，先帮我瞧瞧盏底有没有磕豁。立希那脾气总说缺一角照样能用，劝她换新比催债还难。别跟她拧着来，悄悄收好，省得她拿去垫桌脚。

<!-- node:day4.post-tea.7605480916af.1 -->
节点：`day4.post-tea.7605480916af.1`

**旁白**：有些事不敢全写进同一本手账，我拆了些留在茶汤与旧物里。往后你若遇见令百花重新于长安绽放之人，把这些日子编成歌，唱给茶馆里肯听的人。唱跑调也无妨，别把吵架那几段删了。

<!-- node:day4.post-tea.98569b2720a6.1 -->
节点：`day4.post-tea.98569b2720a6.1`

**旁白**：只是别急着替她认下这个名号。她那性子，一听见有人在等，准顾不上自己面前那杯茶。先让她坐稳当、喝完自己的茶，问清她真愿不愿意留灯，再把那盏旧灯交给她。

<!-- node:day4.post-tea.9a5a72e83234.1 -->
节点：`day4.post-tea.9a5a72e83234.1`

**旁白**：祥子，我还是把这桩事托给你。有些话当面总说岔，这回落了墨，别又收得太规整舍不得拿出来。往后不管遇上什么，别让一句‘已经这样了’把你钉在原地，有难处便来敲门坐坐。

<!-- node:day4.post-tea.8f3f1ad6c872.1 -->
节点：`day4.post-tea.8f3f1ad6c872.1`

**旁白**：千早爱音，旧灯下留字。

<!-- node:day4.post-tea.38f1f2e46ec7.1 -->
节点：`day4.post-tea.38f1f2e46ec7.1`

**旁白**：立希视线停在末尾署名，静默半晌又倒回去，重读了一遍‘别把吵架那几段删了’与‘喝完自己的茶’。她唇角微不可察地扯动一下，终究没能笑出来。

<!-- node:day4.post-tea.0c12d6095772.1 -->
节点：`day4.post-tea.0c12d6095772.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“我寻了整整数年，总以为信里写的是另一个人。直到方才你拔刀那一瞬，我才不敢再往深处想。”

<!-- node:day4.post-tea.3844687ff91e.1 -->
节点：`day4.post-tea.3844687ff91e.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“现在凭什么就认定了？”

<!-- node:day4.post-tea.9117b8bba86a.1 -->
节点：`day4.post-tea.9117b8bba86a.1`

**旁白**：祥子抬眼扫过侧桌上素世手缝的布杯垫，目光又缓缓落向茶柜缝隙里乐奈未拆的急件，以及压着患者便笺的诊疗签字页。

<!-- node:day4.post-tea.80aa07993db9.1 -->
节点：`day4.post-tea.80aa07993db9.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“她总先抱怨你不肯换破物件，转头又急着替你找补。你的名字、关门前先看旁人站位的习惯，还有你今夜肯放下刀……她讲过那么多，是我认得太迟。”

<!-- node:day4.post-tea.a50c10d9fa34.1 -->
节点：`day4.post-tea.a50c10d9fa34.1`

**旁白**：祥子用两指抵住纸缘，克制地将信笺往立希面前推近两寸，停在木案中央，不强行塞进她掌心。

<!-- node:day4.post-tea.7d40b89d6ff7.1 -->
节点：`day4.post-tea.7d40b89d6ff7.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“她托我寻的人就是你。旧灯在这里，接与不接，我既没资格替你定夺，也没别的话可拿来相劝。”

<!-- node:day4.post-tea.417cff507515.1 -->
节点：`day4.post-tea.417cff507515.1`

**旁白**：立希低头从头重读。字句鲜活得仿佛爱音就在隔壁灶间等着她顶嘴，可翻过封套背面，那行冰冷的寄存日期仍死死钉在伏击之前，给不出半句生死凭据。

<!-- node:day4.post-tea.59e04b16fb82.1 -->
节点：`day4.post-tea.59e04b16fb82.1`

**旁白**：立希沿着旧折痕将宣纸一折一折收拢，稳妥搁回那只旧茶盏旁侧。

<!-- node:day4.post-tea.e16b71ee027b.1 -->
节点：`day4.post-tea.e16b71ee027b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“这封信，我先收着。”

### 第四日 门开以后 · 来客离店

序列：`day4.departure`

#### 第八场 这一次让她把门关上

时空：当下 · 夜 · 茶馆门前；在场来客：丰川祥子。

<!-- node:day4.departure.9be7f0793c6d.1 -->
节点：`day4.departure.9be7f0793c6d.1`

**旁白**：廊下风寒，祥子将原始权限日志与离线读取说明全数留于案头，自己只带走抄本。扣上玄色头盔前，她右手又反复按过两次腰间屏蔽封套，确认那枚虎首仍彻底静默。

<!-- node:day4.departure.b7b196062724.1 -->
节点：`day4.departure.b7b196062724.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**丰川祥子**：“往后寻到新证，我只交城南驿站转递，封皮署你的名，绝不上山叨扰。”

<!-- node:day4.departure.b1e36df0f1a6.1 -->
节点：`day4.departure.b1e36df0f1a6.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“调档出处、经手人全写清，别只落你自己的名。我得顺着往下查。”

<!-- node:day4.departure.bb64d580b35a.1 -->
节点：`day4.departure.bb64d580b35a.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**丰川祥子**：“好。每一条来源我都注清。”

<!-- node:day4.departure.55913a215824.1 -->
节点：`day4.departure.55913a215824.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**丰川祥子**：“若往后查出新的卷宗，我还方便再上山来吗？”

<!-- node:day4.departure.c2f4cd76d78d.1 -->
节点：`day4.departure.c2f4cd76d78d.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

**旁白**：檐下旧纸灯随风轻晃，立希立在门内，借着昏黄灯火审视她片刻。

<!-- node:day4.departure.f4083494dfac.1 -->
节点：`day4.departure.f4083494dfac.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“先托驿站递信。我有些日子不想见客。”

<!-- node:day4.departure.fe219cc55891.1 -->
节点：`day4.departure.fe219cc55891.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**丰川祥子**：“明白。我候你回讯。”

<!-- node:day4.departure.aae9c88e31a7.1 -->
节点：`day4.departure.aae9c88e31a7.1`

**旁白**：祥子迈出旧木门槛，融进终南山渐浓的湿雾里。她手指搭在门沿却没擅自拉合，转身静等了一息；直到立希隔灯点头，她才将门扇轻轻带严。

<!-- node:day4.departure.2037c9e3bf86.1 -->
节点：`day4.departure.2037c9e3bf86.1`

**旁白**：窄刀早已归回灶畔原位。立希独自立在空荡前堂良久，目光掠过刀鞘，右手垂在身侧，始终没再去碰。

<!-- node:day4.departure.59a81bacf8df.1 -->
节点：`day4.departure.59a81bacf8df.1`

**旁白**：侧门轻响，素世悄步走回桌旁，端起方才收去沥干的那只粗陶茶杯。

#### 第八场 这一次让她把门关上

时空：当下 · 夜 · 茶馆门前；在场来客：长崎素世。

<!-- node:day4.departure.53923bd3f71b.1 -->
节点：`day4.departure.53923bd3f71b.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“方才拔刀那一刻，我心里其实怕得很。”

<!-- node:day4.departure.21f59e9d41ff.1 -->
节点：`day4.departure.21f59e9d41ff.1`

**旁白**：立希循声低头看去，素世托着瓷壁的十指却纹丝不颤，握得比前几日都要沉稳。

<!-- node:day4.departure.100be4aa8178.1 -->
节点：`day4.departure.100be4aa8178.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“我知道。你刚才站得很稳。”

<!-- node:day4.departure.d0b4350b630a.1 -->
节点：`day4.departure.d0b4350b630a.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“只是吓成那样的时候，我竟没再想着躲进别人的声音里。”

<!-- node:day4.departure.f37b05d7b1f7.1 -->
节点：`day4.departure.f37b05d7b1f7.1`

**旁白**：素世将粗陶杯稳稳搁回旧木托盘，垂眸轻抚掌心被壶柄压出的淡红印痕。她试着再度扣住杯耳，这一次，稳稳端了起来。

### 第四日 门开以后 · 写手账前

序列：`day4.before-journal`

#### 第九场 先写今天，再写明天

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:day4.before-journal.c15450565337.1 -->
节点：`day4.before-journal.c15450565337.1`

**旁白**：后室灯下，立希在手账新页将‘芯片强控开门’与‘清醒后低头退缩’分列两行，逐一注清凭据出处。翻至爱音那页，记到裂隙设施接触告警便收笔，余下大片留空。

<!-- node:day4.before-journal.60dbbd36dc34.1 -->
节点：`day4.before-journal.60dbbd36dc34.1`

**旁白**：她把旧信封套上的寄存日期端正抄在页边，抬眼再核一次原件。同样的墨字与年月，核过两遍，依旧停在丹凤门伏击以前。

<!-- node:day4.before-journal.4034ba0cc8b2.1 -->
节点：`day4.before-journal.4034ba0cc8b2.1`

**旁白**：笔锋悬在粗纸上方，墨意渐凝。四夜风声过耳，今宵灯下我确证了哪几笔旧账，又该把哪些空白留待来日？

### 第四日 门开以后 · 写手账后

序列：`day4.after-journal`

#### 今日手记

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:day4.after-journal.d9cac716f568.1 -->
节点：`day4.after-journal.d9cac716f568.1`

**旁白**：四张亲手抄录的茶方在木柜里排成一列，纸面仍留着大片空白。立希指尖轻抚平一处翘起的纸角，悬停片息，便干脆合上了柜门，不再苦等下一个字凭空浮现。

<!-- node:day4.after-journal.1165d77e953b.1 -->
节点：`day4.after-journal.1165d77e953b.1`

**旁白**：静夜被一声急促短鸣打破，门框旁沉寂已久的单向收讯器亮起红点。先跳出城南神行客驿的暗记频率，紧接着电流沙沙作响，泄出断续加密口讯。

<!-- node:day4.after-journal.3f3971d28b5e.1 -->
节点：`day4.after-journal.3f3971d28b5e.1`

**外围驿站口讯**：“曲江卷宗已收妥，地下设施仍在急撤，校忆医师的签批页一并在手。回执压在城南驿站暗柜，切勿向本信道回讯。”

<!-- node:day4.after-journal.c70313f31bb1.1 -->
节点：`day4.after-journal.c70313f31bb1.1`

**旁白**：电流声戛然而止，收讯灯灭入黑暗。立希一把抓起乐奈手绘的曲江检修维护图，指尖飞快滑过纵横暗渠，精准钉死在与高松灯所提地下冷却水路交汇的豁口。

<!-- node:day4.after-journal.22b401d1fd52.1 -->
节点：`day4.after-journal.22b401d1fd52.1`

**旁白**：素世不知何时已静立后室门畔。她看清案上摊开的水路图，只字不问立希今夜是否要孤身入城，只默默递过一卷刚烘干的粗织布带。

#### 今日手记

时空：当下 · 茶舍；在场来客：长崎素世。

<!-- node:day4.after-journal.34d4aca56cde.1 -->
节点：`day4.after-journal.34d4aca56cde.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**长崎素世**：“留着绑紧松脱的甲扣。我照旧式针法缝过几根，结实。”

<!-- node:day4.after-journal.e6c8fe104652.1 -->
节点：`day4.after-journal.e6c8fe104652.1`

**旁白**：立希伸手接过布带，织物上还留着炭火烘烤后的淡淡暖意，被她紧紧攥进掌心。

<!-- node:day4.after-journal.a8efea7f232c.1 -->
节点：`day4.after-journal.a8efea7f232c.1`

**旁白**：蓄了整夜的山雨终于倾盆砸落旧瓦，将终南山与远处长安的冷青城光尽数淋成一片昏茫。立希静立在床榻边，听着雨声灌满檐沟，始终没有躺下。

### 当前尾声 · 火警

序列：`epilogue.fire`

#### 火警响起以后

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.fire.001 -->
节点：`epilogue.fire.001`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：曲江冷雨漫过隔离带，芙蓉园外的夜乐骤歇。值守人拦下折返索要押金的散客，水系隔断回执刚递进接应处，地底深处已炸开第一声尖啸火警。

#### 火警响起以后

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.fire.002 -->
节点：`epilogue.fire.002`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：茶馆后室，联络器骤然泛起冷青灯色。先到的回执报称罪证副本已抵驿站，住院者与守序妖族俱已撤离处置区；新口讯却被电流切碎，只余冷却层与有人未出几字。

<!-- node:epilogue.fire.003 -->
节点：`epilogue.fire.003`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“方位再报一遍。几号口？”

<!-- node:epilogue.fire.004 -->
节点：`epilogue.fire.004`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希抓起炭笔，将杂音里挤出的几组编号疾书在糙纸上。听筒只余滋滋盲音，第二次口讯终究没能接通，纸行末尾悬着半截刺眼的空白。

<!-- node:epilogue.fire.005 -->
节点：`epilogue.fire.005`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：素世悄无声息将水囊与干布搁在门侧，指腹压住被穿堂风掀起的旧路线纸。立希用朱笔圈实听清的两处接点，余下半行空白摊在灯下，两人都没替那头擅自补全。

<!-- node:epilogue.fire.006 -->
节点：`epilogue.fire.006`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“若有新回话，我即刻抄了往驿站送。”

<!-- node:epilogue.fire.007 -->
节点：`epilogue.fire.007`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希将仍在发凉的联络器揣进贴身暗袋，把路线纸按旧折印收拢。纸窗外终南山雨声如瀑，半点未歇，门槛边早齐整备好了涉水用的干布。

#### 火警响起以后

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.fire.008 -->
节点：`epilogue.fire.008`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：隔离门内，实验核心已然停机，橘红火光跃上成排空病房的湿墙。最后一批撤离者沿维护暗廊奔向地表，拒随高松灯者也已由别路接应引走，岔口还悬着引路暗灯。

### 当前尾声 · 并肩归来

序列：`epilogue.partner`

#### 一起回到茶馆

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.partner.001 -->
节点：`epilogue.partner.001`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：柴架底层的暗板被一把掀开，尘灰落进暖黄灯影，露出半副泛着冷灰光泽的旧战甲。立希凭骨肉记忆逐一扣紧接口，电流轻鸣刚起，右肩深处的旧伤已先一步扯着发疼。

<!-- node:epilogue.partner.002 -->
节点：`epilogue.partner.002`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“肩扣锈死了，别硬扯。停一下，我替你绑牢。”

<!-- node:epilogue.partner.003 -->
节点：`epilogue.partner.003`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：素世取过素麻布带，手法熟稔地绕过那枚合不拢的冷铁肩扣，拉紧打成死结。立希试着沉肘抬臂，顺手调正腰间刀鞘的角度，不再去硬拽那侧旧伤。

<!-- node:epilogue.partner.004 -->
节点：`epilogue.partner.004`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“口讯只报了冷却层。先摸到那边的维护暗口。”

<!-- node:epilogue.partner.005 -->
节点：`epilogue.partner.005`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：灯影里，乐奈先前留下的水渠草图与撤离路线在旧驿站处严丝合缝。立希一眼认出那条曾涉水走过的维护暗道，顺手将几条拿不准的支线折进纸背。

#### 一起回到茶馆

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.partner.006 -->
节点：`epilogue.partner.006`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：异兽倒下后，残破旧甲随热浪逐片化作冷灰。立希扶着湿墙稳住呼吸，应急红灯在浓烟窄廊里断续明灭，浸水门框尽头，那抹沾灰的青灰外袍仍未肯退步。

#### 一起回到茶馆

时空：当下 · 深夜 · 曲江地下；在场来客：高松灯。

<!-- node:epilogue.partner.007 -->
节点：`epilogue.partner.007`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“高松灯。抬头看我。”

<!-- node:epilogue.partner.008 -->
节点：`epilogue.partner.008`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯缓慢抬眼，先越过她确认身后出口未封，目光才落回立希肩侧被火熏黑的素麻布带。她牵紧脚边小妖狐，掌心抵着冷凝水湿壁，却仍未挪脚。

<!-- node:epilogue.partner.009 -->
节点：`epilogue.partner.009`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“守序的都撤出去了。名单、样本记录，也全交出去了。”

<!-- node:epilogue.partner.010 -->
节点：`epilogue.partner.010`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“听见了。少废话，抓住我，跟我出去。”

<!-- node:epilogue.partner.011 -->
节点：`epilogue.partner.011`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯垂在身侧的手纹丝未动。头顶火警凄厉鸣响，将她头一句低语吞得支离破碎；立希伏低肩背凑近半尺，才在热浪轰鸣里辨出那句还差最后一点。

<!-- node:epilogue.partner.012 -->
节点：`epilogue.partner.012`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“我留在这里，至少能把这一层……彻底封死。”

<!-- node:epilogue.partner.013 -->
节点：`epilogue.partner.013`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你那天也是这套说辞。指标好转就替人签字继续，今夜倒干脆，连她们往后的账都替人一并勾销了？”

<!-- node:epilogue.partner.014 -->
节点：`epilogue.partner.014`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯苍白的指节瞬间缩回青灰袖底。立希五指死扣着腰间断了一半的旧刀鞘，骨节发白，灼人热风裹着烟气在两人之间呼啸卷过，她却半步未退。

<!-- node:epilogue.partner.015 -->
节点：`epilogue.partner.015`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“……她们亲口说不要继续治疗。可我在病历栏填的，是……症状加重。”

<!-- node:epilogue.partner.016 -->
节点：`epilogue.partner.016`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“那就活着出去听。她们还想说什么，你亲耳听完再算账。”

<!-- node:epilogue.partner.017 -->
节点：`epilogue.partner.017`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希放低手腕，将掌心摊在高松灯抬手可及的红光里。掌纹间蹭满铁门黑灰，五指稳稳停在半空，既不撤回，也不催促。

<!-- node:epilogue.partner.018 -->
节点：`epilogue.partner.018`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“你的甲已经碎尽了……肩头还在抖，别硬撑。”

<!-- node:epilogue.partner.019 -->
节点：`epilogue.partner.019`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“死不了。少废话，把路看清——前头哪条暗廊没塌，直接指给我。”

<!-- node:epilogue.partner.020 -->
节点：`epilogue.partner.020`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：高松灯极轻地颔首，上前一步稳稳托住立希失力的左臂，将她半身重量架上自己肩头；右肩旧伤牵动锁骨，立希咬牙稳住下盘，小妖狐已跃到前头探路。

<!-- node:epilogue.partner.021 -->
节点：`epilogue.partner.021`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：前方岔口横着坍落的锈铁架，退路半封。高松灯抬指点向偏侧残亮的维护灯，一手护稳立希重心，和小妖狐前后引路，两人踩着积水从低隙一齐穿了过去。

<!-- node:epilogue.partner.022 -->
节点：`epilogue.partner.022`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：冰凉夜雨砸在沾满甲灰的肩头，冲开一道道焦痕。外围接应人急忙撑伞迎上前，高松灯仍稳稳扶着立希手臂，直待两人都踏进廊棚干地才敢喘过一口气。

<!-- node:epilogue.partner.023 -->
节点：`epilogue.partner.023`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：破晓前，高松灯被安置在临时救治棚的窄床上。立希留好茶馆山路地址，又将问询日期一笔笔抄进手账，折纸压在滴水的袖口下，渐渐洇出一块暗湿水痕。

#### 一起回到茶馆

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:epilogue.partner.024 -->
节点：`epilogue.partner.024`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“……你还肯让我回茶馆？”

<!-- node:epilogue.partner.025 -->
节点：`epilogue.partner.025`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“先把伤养住。到时候有人上门问询，一个不许躲。”

#### 一起回到茶馆

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:epilogue.partner.026 -->
节点：`epilogue.partner.026`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：茶馆木门从里拉开，屋中炭火暖意扑面而来。素世先默默接过滴水的湿外衣，又顺手把靠灶那把木椅往外挪开半尺，替高松灯腾出刚好能伸直双腿的空当。

#### 一起回到茶馆

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:epilogue.partner.027 -->
节点：`epilogue.partner.027`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：高松灯双手拢住温热的粗陶茶盏，僵直的指节在水汽里一寸寸放缓。立希在对面落座，肩侧固定旧伤的素麻布带早已被雨水烟灰浸透，袖口仍往下渗着凉意。

<!-- node:epilogue.partner.028 -->
节点：`epilogue.partner.028`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**高松灯**：“下回核补证词材料，我能在场么？有几名住院者的情况，我当年漏记了。”

<!-- node:epilogue.partner.029 -->
节点：`epilogue.partner.029`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“先问过本人愿不愿见你。记不清的格就空着，不准再替谁下笔补全。”

<!-- node:epilogue.partner.030 -->
节点：`epilogue.partner.030`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：高松灯抽过一张素纸，端正落笔先签下自己姓名。写及当年批复栏时，笔锋骤然滞重；立希并未出声催促，只把抄着问询日期的纸条往前推了半寸。

<!-- node:epilogue.partner.031 -->
节点：`epilogue.partner.031`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：立希反手去解右肩勒紧的素麻布带，旧伤一扯，小臂僵在半空。高松灯看在眼里，轻轻搁下炭笔走近，站定等立希微不可察地一点头，才伸指替她解开外侧死结。

<!-- node:epilogue.partner.032 -->
节点：`epilogue.partner.032`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**高松灯**：“外侧这个结反手够不到，我替你解。”

<!-- node:epilogue.partner.033 -->
节点：`epilogue.partner.033`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：化灰的旧甲早已留在曲江火场，墙角只靠着那截熏黑断鞘与微潮干布。高松灯试着写下致往昔住院者的字句，删改数回，末了只留己名夹入问询袋，起身去收空盏。

<!-- node:epilogue.partner.034 -->
节点：`epilogue.partner.034`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“铜壶要开了。顺手递两只客杯过来。”

<!-- node:epilogue.partner.035 -->
节点：`epilogue.partner.035`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：高松灯扶稳椅背起身，指尖极有分寸地绕过架上那只常空着的旧杯，另取出两只素陶客盏。立希离火提壶，侧身让开半步；待两只杯稳稳落案，她才伸手接过茶布。

### 当前尾声 · 后室养伤

序列：`epilogue.sheltered`

#### 后室留一盏灯

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.sheltered.001 -->
节点：`epilogue.sheltered.001`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：后室暗影里，立希摸出旧战甲半截灰白扣带，试着对接卡槽，指示灯却死寂不亮。盯着陌生接口顿了一息，她将铁件压回干布，不再拿珍贵的口讯空档赌运气。

#### 后室留一盏灯

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.sheltered.002 -->
节点：`epilogue.sheltered.002`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她把那段嘶哑口讯反复重放，终于从爆裂电流声里抠出高松灯一句门边两道白漆。立希提笔将这六字重重写在掌心，抓起水囊与干布直奔曲江外围接应处。

<!-- node:epilogue.sheltered.003 -->
节点：`epilogue.sheltered.003`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“门框刷着两道白漆的入口，谁见过？人一定守在那儿。”

<!-- node:epilogue.sheltered.004 -->
节点：`epilogue.sheltered.004`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：一名满脸烟灰的撤离工匠辨认半晌，抬手点向尚可通行的低矮维护口。立希飞快核问清楚封堵区段，记死对方在湿地上划出的拐角，低头扎进浓烟。

<!-- node:epilogue.sheltered.005 -->
节点：`epilogue.sheltered.005`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：地下管廊四壁已被浓烟熏成焦黑，应急红灯在雾里忽明忽暗。第一处白漆标记下空无一人，立希抹去眉骨水珠，循着工匠所指贴墙绕过漫踝积水。

<!-- node:epilogue.sheltered.006 -->
节点：`epilogue.sheltered.006`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“高松灯！还清醒就出声！”

#### 后室留一盏灯

时空：当下 · 深夜 · 曲江地下；在场来客：高松灯。

<!-- node:epilogue.sheltered.007 -->
节点：`epilogue.sheltered.007`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：虚掩铁门后忽然响起两下极轻的叩击。立希撞开门扇，见高松灯蜷靠在湿冷水泥墙根，青灰外袍沾满水渍，掌心仍死攥着屏幕早已熄暗的联络器。

<!-- node:epilogue.sheltered.008 -->
节点：`epilogue.sheltered.008`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“我按了两次重发……后来机子就没反应了。”

<!-- node:epilogue.sheltered.009 -->
节点：`epilogue.sheltered.009`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“前头那半句我听见了。腿还能撑住站起来么？”

<!-- node:epilogue.sheltered.010 -->
节点：`epilogue.sheltered.010`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯扶墙试着撑起身，双膝刚离地便猛地一软，重又跌坐回水洼边缘。立希把水囊塞进她指缝，毫不迟疑地转过身，屈膝蹲低在她面前。

<!-- node:epilogue.sheltered.011 -->
节点：`epilogue.sheltered.011`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“抓牢领口，别松手。我背你出去。”

<!-- node:epilogue.sheltered.012 -->
节点：`epilogue.sheltered.012`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“可是你右肩……”

<!-- node:epilogue.sheltered.013 -->
节点：`epilogue.sheltered.013`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“少管右边。重心往我左肩靠，左边扛得住。”

<!-- node:epilogue.sheltered.014 -->
节点：`epilogue.sheltered.014`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯试探着虚虚环住她左肩。立希单掌撑着湿滑墙砖吃力站直，待靴底在积水里钉实，才一鼓作气将背上分量稳稳托高。

<!-- node:epilogue.sheltered.015 -->
节点：`epilogue.sheltered.015`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：浓烟已将原路转角吞得不见边界。立希喘息着停在一盏残灯底下，扬声朝外廊喊了半句暗号，直到远处隐约荡回接应人的呼应，才重新迈步。

<!-- node:epilogue.sheltered.016 -->
节点：`epilogue.sheltered.016`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“前头三步有一级暗阶。靠左沿矮半寸，好落脚。”

<!-- node:epilogue.sheltered.017 -->
节点：`epilogue.sheltered.017`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希依言探足贴左迈下。两人外袍早已被烟水洇透，步子挪得极慢，闷暗长廊里，连靴底扯开积水时细碎的黏响都听得一清二楚。

<!-- node:epilogue.sheltered.018 -->
节点：`epilogue.sheltered.018`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：维护出口处终于探进几双接应的手。立希先托着高松灯稳稳送上高阶，自己扶紧冰冷铁栏伏身喘过两口冷雨，才撑着膝盖翻出地井。

<!-- node:epilogue.sheltered.019 -->
节点：`epilogue.sheltered.019`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：雨棚灯下，救治人逐项验过伤情，提笔询问同行住处。立希报出终南山茶馆的旧路方位，又把那台浸了水汽的联络器轻搁在登记簿旁作凭。

<!-- node:epilogue.sheltered.020 -->
节点：`epilogue.sheltered.020`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“茶馆后头……还腾得出落脚处么？”

<!-- node:epilogue.sheltered.021 -->
节点：`epilogue.sheltered.021`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“有。别乱动腿，老实待着。”

#### 后室留一盏灯

时空：当下 · 茶馆后室；在场来客：高松灯。

<!-- node:epilogue.sheltered.022 -->
节点：`epilogue.sheltered.022`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：回到茶馆时，素世已把一张旧木窄榻挪进暖和的后室。她弯腰塞紧垫平榻脚的薄木片，立希扶着高松灯缓慢落座，直到榻身不再微晃才双双撤手。

#### 后室留一盏灯

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.sheltered.023 -->
节点：`epilogue.sheltered.023`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“温水就搁在榻沿。缺什么只管唤一声，别撑着自己探身够。”

#### 后室留一盏灯

时空：当下 · 茶馆后室；在场来客：高松灯。

<!-- node:epilogue.sheltered.024 -->
节点：`epilogue.sheltered.024`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：高松灯轻声应下。立希靠门槛坐定，湿透的衣摆仍在青砖上滴答落水；她低头拧出一股凉水，掌心酸胀起来，才惊觉一路上五指竟攥得死紧。

<!-- node:epilogue.sheltered.025 -->
节点：`epilogue.sheltered.025`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“能借我一张白纸和炭笔么？”

<!-- node:epilogue.sheltered.026 -->
节点：`epilogue.sheltered.026`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“现在写什么？”

<!-- node:epilogue.sheltered.027 -->
节点：`epilogue.sheltered.027`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“趁还记得，把住院者和病房编号写下来。等来问询的人上门，我怕自己又只会答记不清。”

<!-- node:epilogue.sheltered.028 -->
节点：`epilogue.sheltered.028`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：立希起身将素纸与笔墨挪到榻边小几上。高松灯伏案写一行便歇一息，笔行至某间病房号时人名陡然断片，炭尖悬在纸面寸许，久久没有落下。

<!-- node:epilogue.sheltered.029 -->
节点：`epilogue.sheltered.029`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“想不起就留白。能核的对账慢慢查，别硬凑。”

<!-- node:epilogue.sheltered.030 -->
节点：`epilogue.sheltered.030`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：写满的几页纸依次装进麻布材料袋，袋口醒目贴着问询日期。案头换药单滑近过来，高松灯伸指轻轻将它拨开半寸，不让药方盖住那行日子。

<!-- node:epilogue.sheltered.031 -->
节点：`epilogue.sheltered.031`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：立希侧身绕过窄榻取干布，衣袖不慎带歪案边茶盏。高松灯探手一扶，粗陶杯底磕回木几，在静夜里发出一声短促轻响。

<!-- node:epilogue.sheltered.032 -->
节点：`epilogue.sheltered.032`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“往里挪了半寸，你经过时顺手些。”

<!-- node:epilogue.sheltered.033 -->
节点：`epilogue.sheltered.033`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：高松灯暂留后室养伤。旁人来换药时，她总默默将写至半途的证词纸反扣桌面，待脚步走远才又翻回续写；立希收走凉透的茶盏，无声替她换了杯温水。

<!-- node:epilogue.sheltered.034 -->
节点：`epilogue.sheltered.034`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“这盏小灯留着不灭。你先合眼歇会儿。”

<!-- node:epilogue.sheltered.035 -->
节点：`epilogue.sheltered.035`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：木门掩到一半，暖黄灯影里传来一声极轻的道谢。立希没应声，只俯身把廊下的铜水盆挪靠墙根，替明早登门换药的人腾清了过道。

### 当前尾声 · 只救回小狐狸，灯下落未明

序列：`epilogue.fox`

#### 带回来的旧布

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.fox.001 -->
节点：`epilogue.fox.001`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：旧战甲在立希指下发出低沉电流轻鸣，重新亮起残灯。她凭记忆理清肩扣损坏的次序，将那道再合不严的铁缝转给素世，由她取粗麻布带一圈圈扎牢。

<!-- node:epilogue.fox.002 -->
节点：`epilogue.fox.002`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“光凭那半截编号，找得到她人在哪层么？”

<!-- node:epilogue.fox.003 -->
节点：`epilogue.fox.003`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“外围维护道我认得。进了冷却层，还得沿路问。”

#### 带回来的旧布

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.fox.004 -->
节点：`epilogue.fox.004`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：乐奈所绘水渠草图恰与立希记忆中的旧维护道拼合。她冒雨疾行至曲江外围，向值守人核清撤离方位，记稳接应灯号，孤身潜入红光交错的地底长廊。

<!-- node:epilogue.fox.005 -->
节点：`epilogue.fox.005`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：隔离门外第一间冷却室空荡无人，只剩冷管嗡鸣。第二间铁门虚掩半扇，空病床底下拖出一截揉皱的旧白布，布角浸在走廊漫进的积水里。

<!-- node:epilogue.fox.006 -->
节点：`epilogue.fox.006`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“高松灯！你在里头吗！”

<!-- node:epilogue.fox.007 -->
节点：`epilogue.fox.007`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：回应她的只有一缕极细的幼兽呜咽。一只皮毛湿结的小妖狐蜷缩在门框暗影里，前爪死死压住那截白布，见立希走近便浑身一抖，惊惶后退。

<!-- node:epilogue.fox.008 -->
节点：`epilogue.fox.008`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：刚撤出的一名护工一眼认出白布，急言高松灯先把这小狐狸送出隔离门，转身又折返深处。立希俯身凑近，认出布结处缠着素世前些日子补衣用的细麻线。

<!-- node:epilogue.fox.009 -->
节点：`epilogue.fox.009`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“是她先把你送过这道门的？”

<!-- node:epilogue.fox.010 -->
节点：`epilogue.fox.010`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：小妖狐浑身簌簌打颤，一双湿润竖瞳死盯着冷灰战甲不敢挪开。立希放缓呼吸，将腰侧长刀鞘拨到身后，缓缓摊开空无一物的左手。

<!-- node:epilogue.fox.011 -->
节点：`epilogue.fox.011`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：远廊陡然传来重物砸地的闷响，火警红光跟着一颤。小狐狸惊得蜷成一团，立希没再逼近，只把带来的干布轻轻摊在脚前，自己往后退开半步。

<!-- node:epilogue.fox.012 -->
节点：`epilogue.fox.012`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“过来。顺这边走，能带你出去。”

<!-- node:epilogue.fox.013 -->
节点：`epilogue.fox.013`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：它探出鼻尖细细嗅过布沿，犹豫片刻，终于把沾水的细爪搭了上去。立希松松拢起干布四角，绝不勒紧，直等怀中细小身躯不再挣动才稳稳托起。

<!-- node:epilogue.fox.014 -->
节点：`epilogue.fox.014`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她单臂护着小妖狐，沿尚未封死的暗廊又深寻了一程。每掠过一扇敞开的铁门便高声唤一次高松灯，烟雾尽头答她的却只有警笛长鸣与管壁泄水声。

<!-- node:epilogue.fox.015 -->
节点：`epilogue.fox.015`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“高松灯！小狐狸在我这儿！你人往哪边去了？”

<!-- node:epilogue.fox.016 -->
节点：`epilogue.fox.016`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：厚重防火隔离门发出齿轮嘶鸣缓缓下坠。外侧接应人连声急喝撤退，立希贴着门缝将沿途查过的房间编号一口气报尽，急追问另一端是否尚有暗口可入。

<!-- node:epilogue.fox.017 -->
节点：`epilogue.fox.017`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：话筒那头只回眼下尚无法确认。立希盯着沉降铁闸守到最后半尺缝隙，终究抽身撤出；怀中小狐狸似觉出寒意，细爪死死勾住了她胸前衣布。

<!-- node:epilogue.fox.018 -->
节点：`epilogue.fox.018`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：维护出口雨雾弥漫，值守人正逐一核点脱险名单。立希报出高松灯仍未现身，指着路线纸划清自己搜过的长廊，把余下未及踏足的盲区圈交给了搜救队。

<!-- node:epilogue.fox.019 -->
节点：`epilogue.fox.019`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：小妖狐被抱进避雨棚验看外伤，立希寸步未离地守在案旁。有人顺口问起这小东西的名号，她沉默摇头，弯腰把那截浸过烟水的旧白布一并垫进竹篮。

<!-- node:epilogue.fox.020 -->
节点：`epilogue.fox.020`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“那块旧布别收走。一路上它爪子就没松开过。”

#### 带回来的旧布

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.fox.021 -->
节点：`epilogue.fox.021`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：天色将明未明，立希拎着遮雨竹篮推开茶馆木门。素世迎上前来，视线却先越过她沾灰的冷甲肩头，投向檐外雨雾中空无一人的青石小路。

<!-- node:epilogue.fox.022 -->
节点：`epilogue.fox.022`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“人呢？……没跟着出来？”

<!-- node:epilogue.fox.023 -->
节点：`epilogue.fox.023`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“没找着人。外围接应处还在逐一核对撤离名单。”

<!-- node:epilogue.fox.024 -->
节点：`epilogue.fox.024`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：素世搭在木门闩上的手指陡然定住。竹篮底下传出极轻的窸窣声，她垂眼揭开篮盖一角，一眼便认出白布结里那截自己手缝的细线。

<!-- node:epilogue.fox.025 -->
节点：`epilogue.fox.025`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希选了处远离炭灶火光的清静墙角安置小妖狐，旁边搁下一只素瓷浅水碟。小东西把下巴埋进旧白布里一动不动，对着近在咫尺的清水迟迟不肯抬头。

<!-- node:epilogue.fox.026 -->
节点：`epilogue.fox.026`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“先让它静一静吧。炉边我顺带照看着。”

<!-- node:epilogue.fox.027 -->
节点：`epilogue.fox.027`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：手账落笔写到高松灯三字，立希腕间骤停，良久才在名后添上未归二字。炭尖用力过重戳破了纸纤维，她用拇指腹轻轻垫住破口，翻去下一页。

<!-- node:epilogue.fox.028 -->
节点：`epilogue.fox.028`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“眼下只带回了它，没见着人。谁也别替她提前定论，先记未归。”

<!-- node:epilogue.fox.029 -->
节点：`epilogue.fox.029`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：素世将寻人抄纸与路图拢到门边易取处。桌角另压着一叠待核的问询材料，她翻页瞥见高松灯那行工整旧签，指尖顿了顿，仍按原样覆平归位。

<!-- node:epilogue.fox.030 -->
节点：`epilogue.fox.030`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：墙角里，小狐狸终于试探着探出湿凉鼻尖，轻触瓷碟边沿。立希抬臂挪开茶盏，腕骨一阵发酸，低头才瞧见胸前布衣已被细爪勾出几处毛边小洞。

<!-- node:epilogue.fox.031 -->
节点：`epilogue.fox.031`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“先把战甲卸下来吧。衣襟破处，我替你顺手补好。”

<!-- node:epilogue.fox.032 -->
节点：`epilogue.fox.032`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希扶住漆案边缘，任素世逐一解开缠紧的布结与冷铁肩扣。沉重旧甲落地闷响，双肩骤然卸去压迫，门槛边空出的那块席位却仍旧寂寂无声。

<!-- node:epilogue.fox.033 -->
节点：`epilogue.fox.033`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：当日首份协查回执送进茶馆，纸上只确认带回幼狐一只。立希匆匆翻过纸背，同样一片空白；她搁下回执，提笔在旧图旁圈出下一处要去打听的名字。

<!-- node:epilogue.fox.034 -->
节点：`epilogue.fox.034`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“驿站若有新口讯立刻喊我。我去给那碟水换温些。”

<!-- node:epilogue.fox.035 -->
节点：`epilogue.fox.035`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：她端起浅瓷碟，小心避开竹篮边拖出的旧白布角。小妖狐竖起湿耳静静望着她来去，直到温水重新落定砖面，才从旧布堆里缓缓挪出半身。

### 当前尾声 · 灯死亡

序列：`epilogue.ashes`

#### 没有接过的下一杯

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.ashes.001 -->
节点：`epilogue.ashes.001`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：后室暗箱里翻出半截冷铁扣带，立希对着断口摩挲片刻，却怎么也忆不起它该卡在何处。联络器死寂无音，她只得抓起几页尚能辨认的旧图，冒雨直奔外围。

#### 没有接过的下一杯

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.ashes.002 -->
节点：`epilogue.ashes.002`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：曲江外围接应处的铁门刚换过一轮漆牌编号。立希急问有无穿青灰医袍的医师脱险，值守人指了指雨布下那沓转移名单，密密麻麻几页纸上，独缺高松灯的去向。

<!-- node:epilogue.ashes.003 -->
节点：`epilogue.ashes.003`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“再帮我核一遍。高松灯，究竟有没有人见过她出井口？”

<!-- node:epilogue.ashes.004 -->
节点：`epilogue.ashes.004`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：雨声盖过人群嘈杂，无人能递出半句确讯。立希将高松灯的姓名重重写在值守板上，转身踏进尚未完全封堵的最后一段暗廊。

#### 没有接过的下一杯

时空：当下 · 深夜 · 曲江地下；在场来客：高松灯。

<!-- node:epilogue.ashes.005 -->
节点：`epilogue.ashes.005`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：处置区深处已无半个人影。高松灯将记录器端正摆在膝侧，头顶应急红灯一遍遍扫过门楣剥落的旧编号牌，她独自留在空荡走廊原处，未再挪步。

<!-- node:epilogue.ashes.006 -->
节点：`epilogue.ashes.006`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“人都在外面了。……还剩下这些。”

<!-- node:epilogue.ashes.007 -->
节点：`epilogue.ashes.007`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她抬手将处置区最后一柄焚毁拉闸狠狠推到底。炽烈高热瞬间顺着通风管廊狂涌蔓延，散落的病历纸页、空铁床架与控制台顷刻被火浪吞没。

<!-- node:epilogue.ashes.008 -->
节点：`epilogue.ashes.008`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯松开拉闸，掌心抵地朝出口方向勉强挪过半尺。火警鸣啸震耳欲聋，她把联络器紧贴耳畔，唇瓣无声翕动两次，膝下残纸被压得皱成一团，终究没能站起。

#### 没有接过的下一杯

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.ashes.009 -->
节点：`epilogue.ashes.009`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：拐角处扑面撞来一堵灼人热浪，硬生生将立希逼退两步。她拿湿布死捂口鼻，抬拳猛砸发烫的防火隔离门；铁壁彼端杳无人声，只剩沉闷骇人的烈焰呼啸。

<!-- node:epilogue.ashes.010 -->
节点：`epilogue.ashes.010`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“门后还有人没出来！另一侧暗门能不能强开？”

<!-- node:epilogue.ashes.011 -->
节点：`epilogue.ashes.011`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：两名救援人架住她的臂弯，厉声催她先撤回尚能喘息的通风段。立希踉跄退开两步，双眼仍死死钉在那扇封死的铁门上，哑着嗓子一遍遍重复那个名字。

<!-- node:epilogue.ashes.012 -->
节点：`epilogue.ashes.012`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：待水雾终于压灭明火，地底处置区已辨不出原本的房间格局。立希跟在救援灯影之后，一脚脚踩过被冷水浸透的黑湿灰烬，喉头发紧，再未开口喊过一声。

<!-- node:epilogue.ashes.013 -->
节点：`epilogue.ashes.013`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯被找到时已确认身故。救援人核验体征归零，取一张素白干布严实覆好，才转过身低声询问立希能否上前辨认。

<!-- node:epilogue.ashes.014 -->
节点：`epilogue.ashes.014`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“……是她。不会认错。”

<!-- node:epilogue.ashes.015 -->
节点：`epilogue.ashes.015`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她屈膝蹲在湿冷担架旁，目光落在白布底沿露出的那一小截青灰袍旧衣角，上面还留着素世整齐细密的针脚。指尖探出又骤然停在半空，最终只把滑落的盖布轻轻掖平。

<!-- node:epilogue.ashes.016 -->
节点：`epilogue.ashes.016`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：那台焦黑熄屏的联络器被封进透明证物袋。立希隔着冰凉袋膜在掌中默握了片刻，终究松开五指，平平静静交还给身旁的登记员。

<!-- node:epilogue.ashes.017 -->
节点：`epilogue.ashes.017`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“时间和房间号全给我写实了。别拿‘失联’两个字糊弄过去。”

<!-- node:epilogue.ashes.018 -->
节点：`epilogue.ashes.018`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她在辨认栏提笔落款。沾了冷雨的指尖忽地一滑，笔杆差点脱手；旁人默不作声替她按住翻卷的纸角，她重新攒紧力道，一横一竖写完末笔。

<!-- node:epilogue.ashes.019 -->
节点：`epilogue.ashes.019`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：地底器具与未及转移的原始档案悉数化作黑灰。登记员捧着外部先期收到的副本清单，逐行核问缺失页码，立希无从作答，只抬手指向那扇烧塌变形的铁门。

#### 没有接过的下一杯

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.ashes.020 -->
节点：`epilogue.ashes.020`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希揣着那纸死亡确认推开茶馆木门。炉暖灯黄，素世正提着铜壶往粗陶杯里注水；抬头见门槛外只站着立希孤身一人，悬在半空的壶嘴倏然停住。

<!-- node:epilogue.ashes.021 -->
节点：`epilogue.ashes.021`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“……接到人了么？”

<!-- node:epilogue.ashes.022 -->
节点：`epilogue.ashes.022`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“我去晚了。门封死之前，没赶上。”

<!-- node:epilogue.ashes.023 -->
节点：`epilogue.ashes.023`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：素世一声不响将铜壶稳稳放回炭炉。立希抽出折得方正的确认纸轻搁在干木案头，两人隔着漆桌对立半晌，谁也没先伸手去揭。

<!-- node:epilogue.ashes.024 -->
节点：`epilogue.ashes.024`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：铜壶里的热水很快重新翻沸，壶盖笃笃轻撞。立希伸手去拨炭炉风门，指节发僵头一回竟没推开，素世绕过桌角，不动声色替她拨开了卡住的木片。

<!-- node:epilogue.ashes.025 -->
节点：`epilogue.ashes.025`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“先坐着缓口气。灶上我来。”

<!-- node:epilogue.ashes.026 -->
节点：`epilogue.ashes.026`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希拖着沉重步子在门边凳上坐下，湿冷衣摆抖落几粒黑湿火灰。她下意识俯身去拾，指尖刚触及冰凉青砖，神思却陡然一空，忘了自己究竟要捡什么。

<!-- node:epilogue.ashes.027 -->
节点：`epilogue.ashes.027`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：素世端来一盏温白水，轻轻塞进她发凉的掌心。立希两手合拢握实粗陶杯壁，盏中水面却仍在细细颤晃，她垂眸盯了许久，才终于咽下第一口。

<!-- node:epilogue.ashes.028 -->
节点：`epilogue.ashes.028`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“之前调淡些的那张茶方……还留着吗？”

<!-- node:epilogue.ashes.029 -->
节点：`epilogue.ashes.029`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：素世转身从木柜深处取出那张旧茶方。纸页四角微卷，立希伸掌细细按平，这才猛然想起，最后改淡的这一版，高松灯其实一口也没喝过。

<!-- node:epilogue.ashes.030 -->
节点：`epilogue.ashes.030`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希将茶方夹回厚实手账。案上另放着死亡确认书与尚缺本人答复的问询卷宗，她把三份纸页边角逐一理齐，分头压好，没将它们收进同一个麻布袋。

<!-- node:epilogue.ashes.031 -->
节点：`epilogue.ashes.031`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“把这身带灰的外衣换下吧。我去后院搓洗干净。”

<!-- node:epilogue.ashes.032 -->
节点：`epilogue.ashes.032`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希默默颔首，发僵的指尖拨了两次才扯开襟前盘扣。素世接过湿衣在木盆上方轻轻一抖，细碎烟灰纷纷沉底，一盆清水顷刻浑成了铁灰。

<!-- node:epilogue.ashes.033 -->
节点：`epilogue.ashes.033`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：稍后雨势转细，立希赴西市驿站补交回执。值守人顺口问起高松灯临终可有遗言，她攥紧炭笔沉默摇头，只把终南山茶馆的联络方位工整重抄了一遍。

<!-- node:epilogue.ashes.034 -->
节点：`epilogue.ashes.034`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“把高松灯的名字写全。该记在账上的，一笔也别删。”

<!-- node:epilogue.ashes.035 -->
节点：`epilogue.ashes.035`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：回屋后，立希洗净那只空陶杯倒扣上架。山外天光已白，檐下有来客唤水，她低声应了；漆案上旧茶方犹敞着，栏边陈皮的分量只改到了半行。

### 去留决定 · 留灯（现行流程由执念值确定）

序列：`decision.keep-light`

#### 天亮后的决定 留灯

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:decision.keep-light.b2d67dd451fa.1 -->
节点：`decision.keep-light.b2d67dd451fa.1`

【Live2D｜目标：椎名立希 `taki`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**椎名立希**：“我留下来守店。明晚再有人冒雨寻着灯过来，灶上总得有滚水。”

<!-- node:decision.keep-light.ebe5fadac919.1 -->
节点：`decision.keep-light.ebe5fadac919.1`

**旁白**：立希将理了一半的行囊塞回旧木柜底，扯过一条晒干的细麻布。架上那只属于另一人的旧茶杯仍留在原处，她看了一眼，转身先把今晨要待客的粗陶盏逐一拭净。

### 去留决定 · 旧香（现行流程由执念值确定）

序列：`decision.old-aroma`

#### 天亮后的决定 旧香

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:decision.old-aroma.6b4db625a449.1 -->
节点：`decision.old-aroma.6b4db625a449.1`

【Live2D｜目标：椎名立希 `taki`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**椎名立希**：“我得亲自去找爱音。城南那条旧线还没断死，先从能问着人的地方查起。”

<!-- node:decision.old-aroma.8c6fe50e6823.1 -->
节点：`decision.old-aroma.8c6fe50e6823.1`

**旁白**：立希在漆案上抚平泛潮的城南路线图，指腹在尚未接通的断口处停了一瞬，随即利落折进纸背。她取过粗布行囊，腾出最妥帖的夹层，专放已核实过的线索抄件。

### 去留决定 · 静灯（现行流程由执念值确定）

序列：`decision.quiet-light`

#### 天亮后的决定 静灯

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:decision.quiet-light.d9fab0e23b9d.1 -->
节点：`decision.quiet-light.d9fab0e23b9d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**椎名立希**：“我想离开这间茶舍住上一阵。店里的活计和外头的联络，都交代妥帖了再走。”

<!-- node:decision.quiet-light.d31b36469f9b.1 -->
节点：`decision.quiet-light.d31b36469f9b.1`

**旁白**：立希合起包茶纸订成的旧手账，又翻开末页空白，头一回落笔写下自己的去向。字迹没往远了去，只记着子午道口第一处能歇脚的旧驿。

### 结局正文 · 留灯（仅选定此结局后阅读）

序列：`ending.keep-light`

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：无（舞台只保留立希）。

<!-- node:ending.keep-light.cd14e372368a.1 -->
节点：`ending.keep-light.cd14e372368a.1`

**旁白**：柜门合拢前，立希将丹凤门权限日志、押送底录与自己拼出的零碎记忆分作三叠。她抽出夹在最上的查询单，目光掠过千早爱音三字，去向那一格依旧留空。

<!-- node:ending.keep-light.9b0cfdbecd62.1 -->
节点：`ending.keep-light.9b0cfdbecd62.1`

**旁白**：乐奈画的城南暗路被妥帖装进干燥油纸套。立希在封皮上添清西市托信的驿口，摆上茶柜最趁手的一格，抬手便能取用。

<!-- node:ending.keep-light.a5a515f1895b.1 -->
节点：`ending.keep-light.a5a515f1895b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“往后有消息都送茶馆来。我就在这儿守着。”

<!-- node:ending.keep-light.781165ae1c0a.1 -->
节点：`ending.keep-light.781165ae1c0a.1`

**旁白**：晨光漫进堂屋，素世正拖着旧竹梯跨过门槛，梯脚恰好磕在翘起的木楞上。立希搁下油纸套，几步上前稳稳兜住另一头。

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.keep-light.5237fecd7183.1 -->
节点：`ending.keep-light.5237fecd7183.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**长崎素世**：“昨夜理出来打算带走的行李呢？”

<!-- node:ending.keep-light.4a220dbc95db.1 -->
节点：`ending.keep-light.4a220dbc95db.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“全塞回柜底了。先趁天晴把漏雨的檐棚补牢。”

<!-- node:ending.keep-light.4573461220e9.1 -->
节点：`ending.keep-light.4573461220e9.1`

**旁白**：立希双掌牢牢扶住竹梯，素世踏上第二级横档，把雨棚边被夜风掀卷的厚油布压回椽木。铁针吃不住厚布卡住了，她不急不躁退回半寸，另择了处松些的经纬落针。

<!-- node:ending.keep-light.f78cb24aad6e.1 -->
节点：`ending.keep-light.f78cb24aad6e.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**长崎素世**：“万一过两天山里又落暴雨，这儿再漏水怎么办？”

<!-- node:ending.keep-light.78a31ac1a48d.1 -->
节点：`ending.keep-light.78a31ac1a48d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“漏了就再补。别分神，先盯紧手底下的针。”

<!-- node:ending.keep-light.841c1fa51f4c.1 -->
节点：`ending.keep-light.841c1fa51f4c.1`

**旁白**：素世垂睫轻笑了一声，指间穿针引线愈发稳当。立希低头瞧见青砖湿滑，顺势将梯脚往干处挪了半寸，等她脚下踏实才收回手劲。

<!-- node:ending.keep-light.987782d3c84c.1 -->
节点：`ending.keep-light.987782d3c84c.1`

**出现条件：状态 `letter_status` = `kept`。**

**旁白**：乐奈托付的信与护身结沾了山雾潮气。立希换上新防潮纸，指腹擦过原封口时骤然收手未动分毫；写清保管日期后，她望着空着的归期一行，把笔搁回了砚边。

<!-- node:ending.keep-light.796877acf76e.1 -->
节点：`ending.keep-light.796877acf76e.1`

**出现条件：状态 `letter_status` = `kept`。**

**旁白**：给乐奈的短笺只落了两行字，写明自己仍守在茶舍，信与物原封未动，何时要取或改约保管办法，托神行客带个口信便好。写罢，她将纸条压在了驿使最易瞧见的案角。

<!-- node:ending.keep-light.53e469fd6182.1 -->
节点：`ending.keep-light.53e469fd6182.1`

**出现条件：状态 `letter_status` = `waiting`。**

**旁白**：那格能从外拉开的可撤回木格依旧留着。立希换了张干爽的取回凭条放回信旁，好让乐奈路过时随时自取；一旁敞着口的私匣空空如也，她顺手合上了铜扣。

<!-- node:ending.keep-light.95ef6c37dbab.1 -->
节点：`ending.keep-light.95ef6c37dbab.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

**旁白**：寄往丰川祥子的书信仍经城南驿站转递。立希另纸细列了签字、发令与执行时序等待核问项，临到浆糊封口前顿了顿笔，又补写一句勿要来店外空等。

<!-- node:ending.keep-light.2cd09730b398.1 -->
节点：`ending.keep-light.2cd09730b398.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

**旁白**：立希翻过来信背面落了几行简字，允她继续递送核查材料，见面却另待时机，过往抉择与亏欠仍须逐件交代。折纸时，指腹摸到一道力道过重划透纸背的墨痕。

<!-- node:ending.keep-light.e4965bb51678.1 -->
节点：`ending.keep-light.e4965bb51678.1`

**出现条件：高松灯尾声状态为 旧版获救；且 尾声流程版本至多为 2。**

**旁白**：城南接应处差人送来公函回执，写明高松灯已正式接受问询。折页角落另挤着一行略显歪斜的小字，叮嘱那只借来的粗陶杯千万记得按名归还。

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:ending.keep-light.e4965bb51678.1.v3-partner -->
节点：`ending.keep-light.e4965bb51678.1.v3-partner`

**出现条件：高松灯尾声状态为 并肩归来；且 尾声流程版本至少为 3。**

**旁白**：新的问询日期送到门前时，高松灯正垂眼擦拭漆案。她叠好茶布，提笔把时辰抄入随身薄册，旁注回来同核的缺名页码；晨风掠过，立希顺手替她压住翻卷纸角。

<!-- node:ending.keep-light.e4965bb51678.1.v3-sheltered -->
节点：`ending.keep-light.e4965bb51678.1.v3-sheltered`

**出现条件：高松灯尾声状态为 后室养伤；且 尾声流程版本至少为 3。**

**旁白**：晨间来换药的医者顺道捎来下回问询的日期。高松灯看清便条，静静将那日的草药包往旁一挪，在日历上细细圈出时辰；立希没多语，把炭笔搁回她抬手便能够到的案边。

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.keep-light.76edde72a66f.1 -->
节点：`ending.keep-light.76edde72a66f.1`

**出现条件：高松灯尾声状态为 旧版获救；且 尾声流程版本至多为 2。**

**旁白**：立希翻出接应处登记的借杯人名，工整写就归还字条，又把那张减了陈皮的淡茶方子压在铜镇纸下，留待下回托驿使一并带去。

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:ending.keep-light.76edde72a66f.1.v3-partner -->
节点：`ending.keep-light.76edde72a66f.1.v3-partner`

**出现条件：高松灯尾声状态为 并肩归来；且 尾声流程版本至少为 3。**

**旁白**：立希提壶替她留了一盏温水。先前从接应处借来的旧杯早已按名归还，茶架第二层如今另添了一只素白新盏，专留作她日后常用。

<!-- node:ending.keep-light.76edde72a66f.1.v3-sheltered -->
节点：`ending.keep-light.76edde72a66f.1.v3-sheltered`

**出现条件：高松灯尾声状态为 后室养伤；且 尾声流程版本至少为 3。**

**旁白**：抄好的淡茶方子压在后室榻边。高松灯捧盏喝得极慢，立希便将温着的铜壶又往里挪了半寸，静听窗外松涛，绝不催她赶在水凉前把话说完。

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.keep-light.60f58bf46c76.1 -->
节点：`ending.keep-light.60f58bf46c76.1`

**出现条件：高松灯尾声状态为 旧版失联；且 尾声流程版本至多为 2。**

**旁白**：外围节点仍在替高松灯挂着失联协查。立希将茶舍稳妥的联络暗码重抄送出，回望手账里那段断在半途的末语，始终没有替它写下句点。

<!-- node:ending.keep-light.60f58bf46c76.1.v3-fox -->
节点：`ending.keep-light.60f58bf46c76.1.v3-fox`

**出现条件：高松灯尾声状态为 只救回小狐狸，灯下落未明；且 尾声流程版本至少为 3。**

**旁白**：城南接应处至今未查实高松灯的下落。立希把那张协查回执折齐收进档案匣，另托神行客转告驿站，往后凡有新风声，照旧送来终南茶舍。

<!-- node:ending.keep-light.60f58bf46c76.1.v3-ashes -->
节点：`ending.keep-light.60f58bf46c76.1.v3-ashes`

**出现条件：高松灯尾声状态为 灯死亡；且 尾声流程版本至少为 3。**

**旁白**：高松灯的死亡确认单另封了一页收在柜底。立希把残存卷宗送交问询处，收件人翻见焚毁后的空缺页，抬头问还能找谁对证；立希在案前立了片刻，半晌没答上来。

<!-- node:ending.keep-light.fb9e6a8e2b23.1 -->
节点：`ending.keep-light.fb9e6a8e2b23.1`

**出现条件：高松灯尾声状态为 旧版失联；且 尾声流程版本至多为 2。**

**旁白**：柜中那纸淡茶方子换了干净宣纸包好。她把那只空茶盏挪进不落浮灰的里格，细布拭过发凉的釉沿时，指尖不由自主停了一拍。

<!-- node:ending.keep-light.fb9e6a8e2b23.1.v3-fox -->
节点：`ending.keep-light.fb9e6a8e2b23.1.v3-fox`

**出现条件：高松灯尾声状态为 只救回小狐狸，灯下落未明；且 尾声流程版本至少为 3。**

**旁白**：小狐狸蜷在灶边烘暖的旧布团上，一听见铜壶注水声便警觉地仰起耳朵。立希轻手换去浅陶碟里的隔夜冷水，由着它一点点熟悉这间茶舍的烟火动静。

<!-- node:ending.keep-light.fb9e6a8e2b23.1.v3-ashes -->
节点：`ending.keep-light.fb9e6a8e2b23.1.v3-ashes`

**出现条件：高松灯尾声状态为 灯死亡；且 尾声流程版本至少为 3。**

**旁白**：写着淡茶配方的纸笺归回柜角。立希慢手擦拭完那只再无人来取的素杯，垂首将干抹布四边叠齐，静默一息，才转身去取今晨待客的茶盏。

<!-- node:ending.keep-light.e5ddb4ff6d82.1 -->
节点：`ending.keep-light.e5ddb4ff6d82.1`

**旁白**：修完雨棚，竹梯靠回廊壁。立希将爱音旧日惯用的那只陶杯稳稳摆回高架，另取两只客盏温烫；铜壶倾出的头股水柱偏急，她轻吸一口气，缓缓收稳了手腕。

<!-- node:ending.keep-light.6d4152e28402.1 -->
节点：`ending.keep-light.6d4152e28402.1`

**旁白**：清冽热汤缓缓漫过釉底，白气袅袅升向低梁。她静听了一会儿炭火轻爆的声响，提壶替自己也斟了小半盏。

<!-- node:ending.keep-light.bf5d1ff26e01.1 -->
节点：`ending.keep-light.bf5d1ff26e01.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**长崎素世**：“今早开炉，打算试哪一罐新茶？”

<!-- node:ending.keep-light.9cbf63be8943.1 -->
节点：`ending.keep-light.9cbf63be8943.1`

**旁白**：立希翻过发黄的旧茶方，纸背行间还挤着当年爱音涂改过的一个歪字。她拿指腹细细抚平旧折痕，留出那行原墨不动，提笔往下另起了一行。

<!-- node:ending.keep-light.27e2129fecb8.1 -->
节点：`ending.keep-light.27e2129fecb8.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“今天归你挑。少抓两撮，别一口气闷得太浓。”

<!-- node:ending.keep-light.012de739f080.1 -->
节点：`ending.keep-light.012de739f080.1`

**旁白**：素世凑近茶柜，一罐罐细嗅叶香挑选。立希将沾墨的细笔递进她掌心，安静等她落定主意，才转身去拎炭炉上将沸的铜壶。

<!-- node:ending.keep-light.b3f64a008b2b.1 -->
节点：`ending.keep-light.b3f64a008b2b.1`

**旁白**：山雾间有人在门外轻叩询问还开不开门。立希朗声应下，顺手撑住门扇；檐下旧纸灯暖光未熄，既照着在门槛蹭去泥水的来客，也映亮她转身回到灶边提壶的路。

### 结局正文 · 旧香（仅选定此结局后阅读）

序列：`ending.old-aroma`

#### 结局 旧香

时空：当下 · 天亮以后 · 茶馆；在场来客：无（舞台只保留立希）。

<!-- node:ending.old-aroma.0f33066b1488.1 -->
节点：`ending.old-aroma.0f33066b1488.1`

**旁白**：立希把押送底录与权限日志的核对抄件装进行囊，原件仍留暗匣封存。自己拼凑出的记忆则另用油纸裹好，封皮注明尚待查证；落笔写到千早爱音三字时，笔尖久久停住。

<!-- node:ending.old-aroma.262c5e81b5fe.1 -->
节点：`ending.old-aroma.262c5e81b5fe.1`

**出现条件：状态 `day1_preservation` = `variants`。**

**旁白**：两份抄件记下时辰彼此打架，早些那份明摆着更近她心底所盼。立希没偏心取舍，只提朱笔重重圈出矛盾处，把两份卷纸一并收进行囊。

<!-- node:ending.old-aroma.4ceb5d5772ec.1 -->
节点：`ending.old-aroma.4ceb5d5772ec.1`

**出现条件：状态 `day1_preservation` = `consent`。**

**旁白**：卷宗首页附着原主的使用约定，有几人只允私下查访。立希依约裁纸遮去未获准的姓名，把能出示的另誊一页；墨迹写过半幅，窗外终南山雾已渐渐透白。

<!-- node:ending.old-aroma.13509dbc7f15.1 -->
节点：`ending.old-aroma.13509dbc7f15.1`

**旁白**：素世就着晨光替她加固了磨薄的行囊底布。立希塞进灌满热茶的水囊，背带刚搭上肩头，素世眼尖，又一把扯住侧缝处刚绽开半寸的线角。

#### 结局 旧香

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.old-aroma.fded3a76119c.1 -->
节点：`ending.old-aroma.fded3a76119c.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“这一趟出去，头封平安信往哪儿递？”

<!-- node:ending.old-aroma.5f569926c578.1 -->
节点：`ending.old-aroma.5f569926c578.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“先落脚城南旧驿。再挪窝前，准会托神行客带话回来。”

<!-- node:ending.old-aroma.2330132bfa98.1 -->
节点：`ending.old-aroma.2330132bfa98.1`

**旁白**：素世拇指轻轻一抿，收紧最后一道回针，将细密的线结巧妙藏进粗布夹层。立希安静站着，直等她剪断余线松了手，才重新把行囊甩上肩头。

<!-- node:ending.old-aroma.e453c6a5bcca.1 -->
节点：`ending.old-aroma.e453c6a5bcca.1`

**出现条件：状态 `letter_status` = `kept`。**

**旁白**：乐奈相托的封信贴身藏在胸口内袋，与外囊里示人的查询材料隔着厚厚衣料。立希另纸写清取回法子托驿站转交；背起行囊前，她先隔着衣襟按了按那道妥帖的硬角。

<!-- node:ending.old-aroma.8761eb605c43.1 -->
节点：`ending.old-aroma.8761eb605c43.1`

**出现条件：状态 `letter_status` = `waiting`。**

**旁白**：那封供乐奈自取的信仍搁在茶柜木格里。立希逐一指给素世核对凭条暗记，写明只许原样交还绝不代拆；素世轻试着拉了回木门，封信安然停在原处。

<!-- node:ending.old-aroma.e076efaa48e7.1 -->
节点：`ending.old-aroma.e076efaa48e7.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

**旁白**：寄给祥子的待核问项仍经外围节点转递，立希没因急着赶路省去任何一问。写至末行时笔锋太重划破宣纸，她干脆抽出新纸，一字不差重新誊了一遍。

<!-- node:ending.old-aroma.076e9cd3ac98.1 -->
节点：`ending.old-aroma.076e9cd3ac98.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

**旁白**：留给祥子的信笺添上城南首处联络点，另夹着未答清的旧账；过往创痛与眼前补救各记一笔，互不抵消。临封信套前，立希略顿片刻，折出足以再塞回信的宽裕空当。

<!-- node:ending.old-aroma.dc3010e2fab5.1 -->
节点：`ending.old-aroma.dc3010e2fab5.1`

**出现条件：高松灯尾声状态为 旧版获救；且 尾声流程版本至多为 2。**

**旁白**：高松灯的证词核问仍在城南接应处继续。立希将淡茶方子与自己沿途的落脚驿口一并寄出，好叫问询处日后需要补证时，总能寻着她的去向。

#### 结局 旧香

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:ending.old-aroma.dc3010e2fab5.1.v3-partner -->
节点：`ending.old-aroma.dc3010e2fab5.1.v3-partner`

**出现条件：高松灯尾声状态为 并肩归来；且 尾声流程版本至少为 3。**

**旁白**：高松灯替她工整誊出便于随身携带的核对单，一旁另注了自己的问询日期。两人只约好先结伴行至城南旧驿，至于再往后的长路，等应下的旧事了清再议。

<!-- node:ending.old-aroma.dc3010e2fab5.1.v3-sheltered -->
节点：`ending.old-aroma.dc3010e2fab5.1.v3-sheltered`

**出现条件：高松灯尾声状态为 后室养伤；且 尾声流程版本至少为 3。**

**旁白**：后室晨影清幽，仍在静养的高松灯轻问下封信该往何处寄。立希将驿站名号写清递过，又把换药时辰与问询日期逐件交代给素世，这才弯腰提起门边行囊。

#### 结局 旧香

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.old-aroma.3d99ec9f4fa2.1 -->
节点：`ending.old-aroma.3d99ec9f4fa2.1`

**出现条件：高松灯尾声状态为 旧版失联；且 尾声流程版本至多为 2。**

**旁白**：高松灯依旧音讯杳然。立希把失联协查的暗码抄页一并装袋，确认沿途风声能及时传回接应处；踏上寻找爱音的旧路，她也没有撤下另一份守候的协查。

<!-- node:ending.old-aroma.3d99ec9f4fa2.1.v3-fox -->
节点：`ending.old-aroma.3d99ec9f4fa2.1.v3-fox`

**出现条件：高松灯尾声状态为 只救回小狐狸，灯下落未明；且 尾声流程版本至少为 3。**

**旁白**：小狐狸留在茶舍干爽的暖角，交由素世照料。立希随身带走高松灯那份协查联络页，往后追查爱音去向的沿途但凡听见一点风声，照旧能转回城南接应处。

<!-- node:ending.old-aroma.3d99ec9f4fa2.1.v3-ashes -->
节点：`ending.old-aroma.3d99ec9f4fa2.1.v3-ashes`

**出现条件：高松灯尾声状态为 灯死亡；且 尾声流程版本至少为 3。**

**旁白**：高松灯的死亡确认单业已送达。劫后余卷里，有几张只剩被火吞没的孤单编号；立希抄到此处没敢凭空臆补，只郑重标上缺失，翻过空页继续誊写下一张。

<!-- node:ending.old-aroma.eccc634aeedb.1 -->
节点：`ending.old-aroma.eccc634aeedb.1`

**旁白**：山风穿廊，檐下旧纸灯随之微晃。立希扯下薄外衣将行囊裹严，把核实过的城南路线压在最外夹层；纸上墨线眼下只够领她走到那处旧驿，更远的路还得亲脚去问。

<!-- node:ending.old-aroma.c1366f422ed5.1 -->
节点：`ending.old-aroma.c1366f422ed5.1`

**旁白**：素世顺手往行囊侧袋塞进一小包粗茶。当年爱音每回喝到它总要皱眉嫌苦，立希指尖触见纸包四角熟悉的老折法，动作顿了一瞬。

<!-- node:ending.old-aroma.d64ae990ca95.1 -->
节点：`ending.old-aroma.d64ae990ca95.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“若是真找到她了，往后怎么打算？”

<!-- node:ending.old-aroma.0e9fc32891d7.1 -->
节点：`ending.old-aroma.0e9fc32891d7.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“先问清她想去哪儿。要是还被困着，就想办法把她带出来。她要骂我擅自插手……也由她骂。”

<!-- node:ending.old-aroma.7a6044abf2f4.1 -->
节点：`ending.old-aroma.7a6044abf2f4.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“那你也要记得回来。别只顾着往深处走。”

<!-- node:ending.old-aroma.1753d5def435.1 -->
节点：`ending.old-aroma.1753d5def435.1`

**旁白**：立希把沉重包带避开隐隐作痛的旧伤肩侧，默然颔首。她将茶舍那枚磨得发亮的铜制备用钥匙落进素世掌心，直等对方五指合拢才松开。

<!-- node:ending.old-aroma.4771d794fd04.1 -->
节点：`ending.old-aroma.4771d794fd04.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“这间茶馆暂且托付给你。有人寻来问起，便说我下山核一条旧路去了。”

<!-- node:ending.old-aroma.7a5fd8c54d29.1 -->
节点：`ending.old-aroma.7a5fd8c54d29.1`

**旁白**：她跨过翘起的旧门槛，在湿润山风里重新勒紧行囊束带。侧袋那包苦茶抵着肋间，晨雾浮着湿茶香，爱音当年嫌苦的抱怨似犹在耳；她收稳步子，沿子午道往城南旧驿走去。

### 结局正文 · 静灯（仅选定此结局后阅读）

序列：`ending.quiet-light`

#### 结局 静灯

时空：当下 · 天亮以后 · 茶馆；在场来客：无（舞台只保留立希）。

<!-- node:ending.quiet-light.8a37568e37d9.1 -->
节点：`ending.quiet-light.8a37568e37d9.1`

**旁白**：轻便行囊立在门边，里头只装着换洗衣衫、薄手账与水囊。立希把炭灶上最后一壶温水提离炉口，将火石与引柴细细收进干燥木屉。

<!-- node:ending.quiet-light.fac1eceee331.1 -->
节点：`ending.quiet-light.fac1eceee331.1`

**旁白**：素世伏在漆案旁，照着交接单逐项试手。临风那扇木窗的铁闩年久生涩，立希走过去单手拨演示范了一回，随即退开半步，留由她自己重新扣严。

<!-- node:ending.quiet-light.45eba1bce0ec.1 -->
节点：`ending.quiet-light.45eba1bce0ec.1`

**出现条件：状态 `letter_status` = `kept`。**

**旁白**：乐奈相托的封信与护身结装进贴身封袋，随自己带走，绝不因离店便擅交他人。立希另纸写明新的托信驿口留给乐奈，折纸时特意绕开了原封口。

<!-- node:ending.quiet-light.33eff2369f2f.1 -->
节点：`ending.quiet-light.33eff2369f2f.1`

**出现条件：状态 `letter_status` = `waiting`。**

**旁白**：供乐奈随时自取的那封信仍留在茶柜木格。立希将凭条暗记与交还规矩细细说与素世，嘱她只核记号、原封退还，等对方一一记清才轻手合拢柜门。

<!-- node:ending.quiet-light.7aacd9324f2e.1 -->
节点：`ending.quiet-light.7aacd9324f2e.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

**旁白**：丰川祥子送来的卷宗已另匣妥存，那页等着逐项作答的清单依旧压在最上。立希只留下新驿站转递地址，没约临行相见，也没撤回任何一条追问。

<!-- node:ending.quiet-light.a63ae7b1f20f.1 -->
节点：`ending.quiet-light.a63ae7b1f20f.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

**旁白**：立希提笔给祥子留了落脚驿站的托信地址。签完落款，素纸下方仍空着宽宽半页；她悬笔思忖片刻，还是没添上重逢的日期，往来与旧责且容各自慢慢理清。

<!-- node:ending.quiet-light.f3bdaf63bcf2.1 -->
节点：`ending.quiet-light.f3bdaf63bcf2.1`

**出现条件：高松灯尾声状态为 旧版获救；且 尾声流程版本至多为 2。**

**旁白**：城南接应处来信确认高松灯已交出首份证词。立希回笺报备自己将离店一阵，写清落脚驿口，先前应承过的补证仍按约照常送达。

#### 结局 静灯

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:ending.quiet-light.f3bdaf63bcf2.1.v3-partner -->
节点：`ending.quiet-light.f3bdaf63bcf2.1.v3-partner`

**出现条件：高松灯尾声状态为 并肩归来；且 尾声流程版本至少为 3。**

**旁白**：高松灯在灶边替她灌满温水囊，递过来时又轻声核了一遍落脚驿站的名号。立希清晰复述了一遍，顺手把问询处联络纸留在她案边，约定后续补证照旧互通。

<!-- node:ending.quiet-light.f3bdaf63bcf2.1.v3-sheltered -->
节点：`ending.quiet-light.f3bdaf63bcf2.1.v3-sheltered`

**出现条件：高松灯尾声状态为 后室养伤；且 尾声流程版本至少为 3。**

**旁白**：后室静养的窄榻依旧留着。立希与素世细细对过每日换药的时辰，将自己新落脚的地址压在高松灯榻边，叮嘱往后凡有问询来函，只管照此转寄，她自会应约。

#### 结局 静灯

时空：当下 · 天亮以后 · 茶馆；在场来客：无（舞台只保留立希）。

<!-- node:ending.quiet-light.00884b7ee48b.1 -->
节点：`ending.quiet-light.00884b7ee48b.1`

**出现条件：高松灯尾声状态为 旧版失联；且 尾声流程版本至多为 2。**

**旁白**：高松灯依旧处于失联名录。立希将协查回执妥帖收妥，向外围节点报备了新联络处；那只素茶杯照旧留在架上，底签仍空着，她没替它写下末次相见的日期。

<!-- node:ending.quiet-light.00884b7ee48b.1.v3-fox -->
节点：`ending.quiet-light.00884b7ee48b.1.v3-fox`

**出现条件：高松灯尾声状态为 只救回小狐狸，灯下落未明；且 尾声流程版本至少为 3。**

**旁白**：小狐狸如今已肯贴在素世裙边低头饮水。立希仔细指明旧布窝与浅水碟的摆位，又将新地址填进高松灯那页协查单；纸末的生死去向一栏，依旧空白。

<!-- node:ending.quiet-light.00884b7ee48b.1.v3-ashes -->
节点：`ending.quiet-light.00884b7ee48b.1.v3-ashes`

**出现条件：高松灯尾声状态为 灯死亡；且 尾声流程版本至少为 3。**

**旁白**：空杯静静留在茶架原位。立希收妥高松灯的死亡确认单，将新地址寄往问询处备查；封笺时失手抽错了那张淡茶方子，展开看了两眼，才默默换了素纸重封。

<!-- node:ending.quiet-light.87b1a14975f9.1 -->
节点：`ending.quiet-light.87b1a14975f9.1`

**旁白**：铜镇纸压着案头交接清册，缺口旧盏的摆位与雨棚松动处皆有细注。立希翻开手账新页，蘸墨写下一行简字，记下今日从终南茶舍出发。

#### 结局 静灯

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.quiet-light.c1caa727c7b8.1 -->
节点：`ending.quiet-light.c1caa727c7b8.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“门闩、茶柜，要不要再一起核最后一遍？”

<!-- node:ending.quiet-light.da64ea2d7d82.1 -->
节点：`ending.quiet-light.da64ea2d7d82.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“不用再查了。你刚才每样都试过一遍，稳当。”

<!-- node:ending.quiet-light.0f57e1e86d56.1 -->
节点：`ending.quiet-light.0f57e1e86d56.1`

**旁白**：素世将那枚微温的备用钥匙仔细纳入衣袋，转身递来搭在椅背的外衣。立希披上扣好领扣，临行前又回头望了眼炭灶，里头灰白沉寂，余火确实熄透了。

<!-- node:ending.quiet-light.b5827cf6c132.1 -->
节点：`ending.quiet-light.b5827cf6c132.1`

**旁白**：子午道清晨响起早行脚夫零落的步履声。立希弯腰提起行囊，粗布包底轻擦过陈旧木门框；她顺势微微侧身，从那道窄缝间平稳将行囊带了出来。

<!-- node:ending.quiet-light.7011accf65b8.1 -->
节点：`ending.quiet-light.7011accf65b8.1`

**旁白**：素世自案边端来半盏温白水。立希双手接过，就在门槛内侧慢慢饮尽，随后走到水缸旁涮净陶杯，反扣在叠齐的干麻布上。

<!-- node:ending.quiet-light.5d9e1e063fee.1 -->
节点：`ending.quiet-light.5d9e1e063fee.1`

**旁白**：木门闩咔哒拨开，一股清冽山风卷入堂屋，吹得案上交接纸角簌簌翻飞。素世忙按住纸页，立希顺手替她合紧了迎风的另一扇花格木窗。

<!-- node:ending.quiet-light.609beb9554a7.1 -->
节点：`ending.quiet-light.609beb9554a7.1`

**旁白**：她把随身那枚铜钥匙搁上桌沿，掌心在木纹边略停了一拍。衣襟内袋隔着布料顶出封袋的硬角，她垂手按定它，静候素世上前将钥匙收妥。

<!-- node:ending.quiet-light.b99d51382bc9.1 -->
节点：`ending.quiet-light.b99d51382bc9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我先动身了。安顿下来，头一时间给你写信。”

<!-- node:ending.quiet-light.b45ee0bf9ba4.1 -->
节点：`ending.quiet-light.b45ee0bf9ba4.1`

**旁白**：素世立在檐下相送。立希踏完最后一级青石阶，耳畔隐约传来屋里收盏的清脆轻响；她驻足片刻，将水囊换到左手，不等旧灯淡出山雾，便沿晨路大步向前走去。

### 旧存档兼容尾声 · 共同段

序列：`epilogue.common`

#### 共同演出 火起来以前

时空：当下 · 深夜 · 曲江地下；在场来客：高松灯。

<!-- node:epilogue.common.110d7722d31a.1 -->
节点：`epilogue.common.110d7722d31a.1`

**旁白**：曲江岸边的游赏光屏仍幽幽发青，购票码却已熄灭。冷雨抽打隔离带，疏散广播压过池畔丝竹，有游人攥着未用的票追问明日开不开园；地层深处，惨白的诊疗灯依旧长明。

<!-- node:epilogue.common.fbec9964efe8.1 -->
节点：`epilogue.common.fbec9964efe8.1`

**旁白**：高松灯顺着凝满水珠的冷却层廊道下行，脚步极轻。她经过两扇挂着同一编号的冷铁门，前室一片死寂，第二扇门后却传来病床铁轮擦过地面的细微声响。

<!-- node:epilogue.common.7dad70f21f6b.1 -->
节点：`epilogue.common.7dad70f21f6b.1`

**旁白**：她停在廊灯青白的晕影里，掀开随身带出的旧台账逐行核对。密密麻麻的格子里，这个编号下只登记了一间病房。

<!-- node:epilogue.common.d57bd2dc0d95.1 -->
节点：`epilogue.common.d57bd2dc0d95.1`

**旁白**：门楣冷屏仍亮着治疗中字样。她将工牌贴向读卡口，门锁咔嗒弹开一线；屋里人本能往床角退去，惊疑的视线却先锁在她胸口拆去徽记后空出的暗痕。

<!-- node:epilogue.common.0f53574ec54d.1 -->
节点：`epilogue.common.0f53574ec54d.1`

**旁白**：高松灯没往里迈半步，顺手将凭证收回袖袋，只立在门槛外侧那片廊影里。

<!-- node:epilogue.common.0e5f75738151.1 -->
节点：`epilogue.common.0e5f75738151.1`

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“门由我来开。愿意撤离的现在出门，外廊有接应。”

<!-- node:epilogue.common.6834b4024a11.1 -->
节点：`epilogue.common.6834b4024a11.1`

**旁白**：病房里静得只剩冷却管低沉的水流声，没人立刻起身。高松灯也不催促，只静静候在门外，一双空手垂在廊灯照得清的地方。

<!-- node:epilogue.common.f73189dddbba.1 -->
节点：`epilogue.common.f73189dddbba.1`

**旁白**：白昼里，核查人一把抽走她递上的签字页与设备录，指尖重重点住末尾姓名。高松灯只颔首认下，由对方翻过纸背隔开病历；入夜后，她又沿着同一段湿冷管道往下走。

<!-- node:epilogue.common.816f5fd9af72.1 -->
节点：`epilogue.common.816f5fd9af72.1`

**旁白**：末批卷宗传至外围离线节点，绿灯回执亮起。高松灯逐项核过疏散与水系隔离，在原表末尾亲手补写两行无籍人名；广播仍播报着旧数，她却一笔没划。

<!-- node:epilogue.common.e57e4eb5738a.1 -->
节点：`epilogue.common.e57e4eb5738a.1`

**旁白**：最深一间冷寂病房里，瘦小妖狐缩在铁床底阴影处，两爪紧抱一块洗得发白的旧布。高松灯隔着一臂蹲下身，双手按在膝上，没有贸然探手。

<!-- node:epilogue.common.a7a38d0d0eef.1 -->
节点：`epilogue.common.a7a38d0d0eef.1`

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“地上在下雨。去接应处吧，那边备了干衣服。”

<!-- node:epilogue.common.095856b3b447.1 -->
节点：`epilogue.common.095856b3b447.1`

**旁白**：小妖狐喉间压着极轻的呜咽，圆眼死死盯着她身上那袭沾着消毒水味的青灰医袍，半寸未挪。

<!-- node:epilogue.common.ea5be2426d7e.1 -->
节点：`epilogue.common.ea5be2426d7e.1`

**旁白**：高松灯神色不动，慢条斯理地将两截白袖卷至小臂，摊开光洁苍白的掌心，让它看清里头空无器械。

<!-- node:epilogue.common.d08e87a16830.1 -->
节点：`epilogue.common.d08e87a16830.1`

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“不必放下，可以抱着那块布一起走。”

<!-- node:epilogue.common.36ba39eed92a.1 -->
节点：`epilogue.common.36ba39eed92a.1`

**旁白**：僵持良久，床底阴影里才试探着探出一只颤抖的小爪。高松灯悄然退开两步让出空当，它这才钻出床下，怀里仍护着旧布，擦过她身侧时特意绕了好大一个圈。

<!-- node:epilogue.common.7c221b578c90.1 -->
节点：`epilogue.common.7c221b578c90.1`

**旁白**：冷铁门沿廊一扇扇敞开。有人见了她的青灰医袍便惊退回床角，高松灯便避去拐角，换另一路接应者推入担架；直到人影全数清出处置区，她才继续核查余室。

<!-- node:epilogue.common.600427697b29.1 -->
节点：`epilogue.common.600427697b29.1`

**旁白**：耳侧联络器传来一阵细碎电流，外围简讯逐条确认，曲江地表已清空，水系闸门闭锁，全部转移回执也已签收。

<!-- node:epilogue.common.6443febe8edc.1 -->
节点：`epilogue.common.6443febe8edc.1`

**旁白**：高松灯下意识去摸衣襟内袋，指尖却按了个空。那只旧茶盒早留在山中茶舍，衣衬上只剩一处被盒角日久磨熟的薄痕，她隔着青灰外袍轻轻按了一下。

<!-- node:epilogue.common.03a25b1d6a32.1 -->
节点：`epilogue.common.03a25b1d6a32.1`

**旁白**：长廊尽头骤然响起急促靴声，守卫喝令止步，顶灯由青翻红。高松灯扫过回执，果断截断核心并锁死销毁程序；刺耳火警霎时压过第二声喝止。

<!-- node:epilogue.common.80ed7cbdc6e2.1 -->
节点：`epilogue.common.80ed7cbdc6e2.1`

**旁白**：控制侧门在警报声中滑开，失控邪妖撞得铁板闷响连连。守卫仓皇退往掩体，高松灯反手将小妖狐推向维护出口，只身挡住那道扑来的狂乱黑影。

<!-- node:epilogue.common.1f5ada39587c.1 -->
节点：`epilogue.common.1f5ada39587c.1`

**旁白**：急促枪声在窄廊激荡，顶灯骤黑一瞬。红光复亮时，守卫倒在门边，高松灯单手撑墙站着，夺来的短枪垂在身侧；一枚弹壳滚至鞋尖停住。

<!-- node:epilogue.common.bac70d5c9c14.1 -->
节点：`epilogue.common.bac70d5c9c14.1`

**旁白**：小妖狐已奔至维护口风道前，听见身后乱响，又抱着旧布惊惶地回过头来。

<!-- node:epilogue.common.f648c6b26343.1 -->
节点：`epilogue.common.f648c6b26343.1`

**旁白**：高松灯倚着冰冷墙面抬起另一只手，径直指向风道外那点接应暗灯的方向。

<!-- node:epilogue.common.5a76b8fc2b9e.1 -->
节点：`epilogue.common.5a76b8fc2b9e.1`

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“顺着那盏灯出去。不要回头，也不要回来找我。”

<!-- node:epilogue.common.37642627ce0a.1 -->
节点：`epilogue.common.37642627ce0a.1`

**旁白**：那团小小身影终究奔进了风道。高松灯将武器轻轻搁在脚边，顺着冰凉门框缓缓坐下；炽烈火光自隔间漫来，青灰袍摆刮开一道豁口，露出素世替她补过的那截浅线。

<!-- node:epilogue.common.6f3ed2aa38f0.1 -->
节点：`epilogue.common.6f3ed2aa38f0.1`

**旁白**：她低头把那截浅色新线仔细拢回袖口，指腹隔着烟灰轻轻压了两遍，细密的针脚在火影里仍显得干净。

### 旧存档兼容尾声 · 获救路线

序列：`epilogue.rescued`

#### 营救版本 说好了下一杯淡一点

时空：同一夜 · 茶馆后室与维护出口；在场来客：长崎素世。

<!-- node:epilogue.rescued.8d84b9f0103a.1 -->
节点：`epilogue.rescued.8d84b9f0103a.1`

**旁白**：茶舍后室灯影摇曳，立希一把掀开柴架暗板。第三日残存方位终于与第四日苏醒的扣带手感合榫，半副沉重旧战甲落满浮灰，静卧在尘暗里。

<!-- node:epilogue.rescued.4e3b2894e1a8.1 -->
节点：`epilogue.rescued.4e3b2894e1a8.1`

**旁白**：她指腹先蹭过右肩那道旧裂口，再逐节扣紧神经接口。最外侧一枚锁扣早被撞变形，素世递来粗麻布带，就着暖灯一圈圈替她绕紧固定。

<!-- node:epilogue.rescued.ca471f968179.1 -->
节点：`epilogue.rescued.ca471f968179.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“这节别再勒紧了，肩骨会吃不住。”

<!-- node:epilogue.rescued.dd079b3ed905.1 -->
节点：`epilogue.rescued.dd079b3ed905.1`

**旁白**：立希试着屈肘抬臂，旧甲关节发出一声干涩轻响，终究差了半寸没到位。她干脆收力，顺手把腰间横刀换了个更顺手拔出的挂法。

<!-- node:epilogue.rescued.c5707e485cdb.1 -->
节点：`epilogue.rescued.c5707e485cdb.1`

**旁白**：漆案摊开两张受潮图卷。乐奈绘出的城南维护路与外围撤离图恰好接在旧驿站一角，往地下延伸处却只剩几个潦草标注的暗口。

<!-- node:epilogue.rescued.4a72f529c29a.1 -->
节点：`epilogue.rescued.4a72f529c29a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我走这处暗口下去。到了外围再核接应灯号。”

<!-- node:epilogue.rescued.4f41804ddba5.1 -->
节点：`epilogue.rescued.4f41804ddba5.1`

**旁白**：素世垂手立在灯影里，目光安静落在她肩侧，看着她将最后一道皮扣按进卡槽。

<!-- node:epilogue.rescued.3c8599d360e7.1 -->
节点：`epilogue.rescued.3c8599d360e7.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“檐下这盏灯我替你看着。回来时直接敲门。”

<!-- node:epilogue.rescued.c8fbfaff7509.1 -->
节点：`epilogue.rescued.c8fbfaff7509.1`

**旁白**：立希低声应了，反手推开虚掩的旧木门，战甲冷灰的轮廓转眼没入终南山漫天冷雨。

<!-- node:epilogue.rescued.00aca186fd54.1 -->
节点：`epilogue.rescued.00aca186fd54.1`

**旁白**：幽暗维护通路尽头闪着接应灯号。立希贴墙让过疾行的担架，逆着撤离人流往浓烟深处挤；熏黑的岔口没凭旧甲记忆盲闯，她只拦住撤退者简短问清，再奔向下一盏灯。

<!-- node:epilogue.rescued.050cab512f1e.1 -->
节点：`epilogue.rescued.050cab512f1e.1`

**旁白**：火雾翻涌的走廊拐角，高松灯依旧靠着冷铁门框席地而坐。立希穿过浓烟寻到她时，红光下最先撞入眼帘的，竟是青灰袍角那道浅色新线。

<!-- node:epilogue.rescued.529ec8e1e9dd.1 -->
节点：`epilogue.rescued.529ec8e1e9dd.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“高松灯，抬头看我。”

<!-- node:epilogue.rescued.47dcfaed9d38.1 -->
节点：`epilogue.rescued.47dcfaed9d38.1`

**旁白**：听见呼唤，高松灯极慢地抬起眼睫，目光穿过滚滚热烟落在立希面上，竟带出一丝意料之外的迟钝。

#### 营救版本 说好了下一杯淡一点

时空：同一夜 · 茶馆后室与维护出口；在场来客：高松灯。

<!-- node:epilogue.rescued.62d42f68546d.1 -->
节点：`epilogue.rescued.62d42f68546d.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“外面撤出去的人……”

<!-- node:epilogue.rescued.8e900036a11c.1 -->
节点：`epilogue.rescued.8e900036a11c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“全接应上了，签字名单也没丢。少废话，先起来。”

<!-- node:epilogue.rescued.6094bceb819f.1 -->
节点：`epilogue.rescued.6094bceb819f.1`

**旁白**：高松灯苍白的五指按在发烫的金属地板上，指节微微发僵，却没有借力起身。

<!-- node:epilogue.rescued.653293e3462a.1 -->
节点：`epilogue.rescued.653293e3462a.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我签过的字、做过的事，全都在卷宗里交出去了。”

<!-- node:epilogue.rescued.e2fcf00ac952.1 -->
节点：`epilogue.rescued.e2fcf00ac952.1`

**旁白**：立希单膝落定在她面前，冷灰甲片压出轻响，逼着她不得不平视自己的眼睛。

<!-- node:epilogue.rescued.1e8491b6212b.1 -->
节点：`epilogue.rescued.1e8491b6212b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“还有人等着当面问你。光靠几页纸，答不了。”

<!-- node:epilogue.rescued.0ebd10f4c217.1 -->
节点：`epilogue.rescued.0ebd10f4c217.1`

**旁白**：高松灯偏头望向隔间翻卷的赤焰，眼底焦距短暂地散开了一瞬。火影明灭跳动在瞳仁深处，反将她神色映得愈发沉重。

<!-- node:epilogue.rescued.dd2fec986f25.1 -->
节点：`epilogue.rescued.dd2fec986f25.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我原以为……把人送出去，走到这一步就够了。”

<!-- node:epilogue.rescued.f99a6abdab0f.1 -->
节点：`epilogue.rescued.f99a6abdab0f.1`

**旁白**：立希没去拽她衣领，只把套着旧护手的右掌平稳递出，悬在两人之间的热浪里。

<!-- node:epilogue.rescued.3d3b535bb07a.1 -->
节点：`epilogue.rescued.3d3b535bb07a.1`

**出现条件：状态 `tomori_accountability` = `true`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“那纸签名你认下了，明天的问询也得你自己去答。我不替你顶。”

<!-- node:epilogue.rescued.1d2e5154101a.1 -->
节点：`epilogue.rescued.1d2e5154101a.1`

**出现条件：状态 `tomori_consent_focus` = `true`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你没替她们选去向，现在轮到你自己。跟我走不走，你开口。”

<!-- node:epilogue.rescued.5e9f1e4c3573.1 -->
节点：`epilogue.rescued.5e9f1e4c3573.1`

**旁白**：高松灯的手掌缓缓离开灼热铁板，抬到半空时力气骤然一泄。她喘了口气，目光定定锁住立希始终未收回的掌心。

<!-- node:epilogue.rescued.a18c394e8f3f.1 -->
节点：`epilogue.rescued.a18c394e8f3f.1`

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“……我愿意走。”

<!-- node:epilogue.rescued.39b4cb8ae455.1 -->
节点：`epilogue.rescued.39b4cb8ae455.1`

**旁白**：立希反手扣紧她冰凉的手腕往起一带，高松灯身形却猛地一歪，左腿竟全然使不上承重的力气。

<!-- node:epilogue.rescued.82404c68ec2e.1 -->
节点：`epilogue.rescued.82404c68ec2e.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“抓稳了，我抱你出去。”

<!-- node:epilogue.rescued.3632c2b2c1c8.1 -->
节点：`epilogue.rescued.3632c2b2c1c8.1`

**旁白**：高松灯轻点了一下头。立希曲臂将她一把抄起，旧战甲右肩顿时发出不堪重负的尖锐嘶鸣；她微沉下盘调准重心，双臂箍得更紧，半寸没松。

<!-- node:epilogue.rescued.7ea5fcb08b37.1 -->
节点：`epilogue.rescued.7ea5fcb08b37.1`

**旁白**：将近低窗，一团扭曲黑影从浓烟里扑压下来。立希旋身护住高松灯，榨干旧甲残余推力悍然挥刀；失控邪妖嘶鸣退开，门侧出口灯在刀风里急闪两下。

<!-- node:epilogue.rescued.bd430773affb.1 -->
节点：`epilogue.rescued.bd430773affb.1`

**旁白**：轰鸣雨声扑面灌入。立希抱着高松灯纵身跃出低窗，重重落进标有接应记号的泄洪道；急湍猛冲得她单膝跪进冷水，她拿横刀鞘死死拄定石壁，咬牙重新撑起身。

<!-- node:epilogue.rescued.e02d9b3226a8.1 -->
节点：`epilogue.rescued.e02d9b3226a8.1`

**旁白**：高松灯手指死死攥紧立希胸前那圈粗麻布带，额角抵在雨打透的生冷甲面上。立希顶着浊水每迈出一步，她指节便跟着收紧一分。

<!-- node:epilogue.rescued.7568b0d30a28.1 -->
节点：`epilogue.rescued.7568b0d30a28.1`

**旁白**：到接应处廊棚下，立希才将怀里人轻轻放稳。接应员忙递来干毛巾裹住湿透的青灰外袍，一人提笔登记姓名，另一人低头录存她亲口核认的证词。

<!-- node:epilogue.rescued.7614950b31d6.1 -->
节点：`epilogue.rescued.7614950b31d6.1`

**旁白**：天边刚透出一线淡青，炭炉上的铁壶咕嘟烧开。立希借来接应处一只磕了釉的粗陶杯，少撮了几片茶叶，冲出一盏颜色极浅的淡茶。

<!-- node:epilogue.rescued.e5246c5ef00a.1 -->
节点：`epilogue.rescued.e5246c5ef00a.1`

**旁白**：高松灯微抬起手，唇边轻动，像是又犯了老毛病想问水温与闷泡时辰，话到齿间却悄然咽了回去。

<!-- node:epilogue.rescued.9a36c1a41f3e.1 -->
节点：`epilogue.rescued.9a36c1a41f3e.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“别算水温了，先尝。”

<!-- node:epilogue.rescued.9afc3d288462.1 -->
节点：`epilogue.rescued.9afc3d288462.1`

**旁白**：热气拂过睫毛，她低头抿了一口。陶杯在发虚的指间轻轻打颤，立希伸掌托住杯底，直到她五指握定才悄然撤手。

<!-- node:epilogue.rescued.cdcb5a21006a.1 -->
节点：`epilogue.rescued.cdcb5a21006a.1`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**高松灯**：“这杯……确实淡了。”

<!-- node:epilogue.rescued.710c340cb7af.1 -->
节点：`epilogue.rescued.710c340cb7af.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“前两天你自己要的，说浓了苦。”

<!-- node:epilogue.rescued.c29a44b439be.1 -->
节点：`epilogue.rescued.c29a44b439be.1`

**旁白**：高松灯低低嗯了一声，紧绷了一整夜的嘴角难得向上弯出极浅的弧度，终究因筋疲力尽没笑出声来。

<!-- node:epilogue.rescued.8d24d0a269b8.1 -->
节点：`epilogue.rescued.8d24d0a269b8.1`

**旁白**：棚外响起核查员唤她姓名的声音。高松灯小心将陶杯搁在案边，轻声嘱托等她片刻；立希没多言，顺手取只碟子覆住杯口，把那股茶香与热气留在了里头。

### 旧存档兼容尾声 · 失联路线

序列：`epilogue.missing`

#### 失联版本 没有喝到的下一杯

时空：同一夜 · 曲江地下与茶馆；在场来客：高松灯。

<!-- node:epilogue.missing.5345a718f91f.1 -->
节点：`epilogue.missing.5345a718f91f.1`

**出现条件：以下至少一项未满足：记忆进度不足 `memory`。**

**旁白**：脑中浮出的战甲接口与维护暗路仍有几处死活咬不上榫。立希在灯下迅速重核一遍，拎起外衣，果断换了另一条城南接应线。

<!-- node:epilogue.missing.2f242ab65f5b.1 -->
节点：`epilogue.missing.2f242ab65f5b.1`

**出现条件：以下至少一项未满足：对高松灯的独立理解度不足 `understanding`、未取得高松灯的明确约定 `agreement`。**

**旁白**：高松灯传出的那批卷宗条理分明，唯独没给本人留足撤离接应。立希锁好后门，决定先循外围离线节点一路摸过去。

<!-- node:epilogue.missing.30c196d2c257.1 -->
节点：`epilogue.missing.30c196d2c257.1`

**旁白**：桌前茶水早已凉透，立希没再落座，抓起乐奈画的路线便冲进雨夜。赶到旧路暗口时铁闸已经封死，值守者挥臂拦人，单向耳麦里只剩刺耳断续的电流杂音。

<!-- node:epilogue.missing.ecadf3f8ca33.1 -->
节点：`epilogue.missing.ecadf3f8ca33.1`

**旁白**：她转道奔向下一处接应棚，逢着浑身湿透的撤离者便急问可见过穿青灰医袍的人。夜雨浇透了掌中路线纸，反复摩挲的折痕渐渐发软透光。

<!-- node:epilogue.missing.b42e9d332598.1 -->
节点：`epilogue.missing.b42e9d332598.1`

**旁白**：曲江地层深处，浓烟已漫过冷却管道，红灯在暗廊尽头明灭不定。

<!-- node:epilogue.missing.89fe80c48e2e.1 -->
节点：`epilogue.missing.89fe80c48e2e.1`

**旁白**：高松灯按下发送，将最后一份人员转移回执传出地底。她的指尖缓缓离开冰凉的确认键，垂落回膝头，许久未再挪动分毫。

<!-- node:epilogue.missing.2ed13d043530.1 -->
节点：`epilogue.missing.2ed13d043530.1`

**旁白**：长廊深处的应急灯随断电一盏接一盏熄灭。她凝望那扇尚可通往地表的铁门，肩背向前微倾了半寸，终究又缓缓倚回冷墙。

<!-- node:epilogue.missing.960da03a5ac1.1 -->
节点：`epilogue.missing.960da03a5ac1.1`

**旁白**：膝头压着那沓落满她亲笔签名的清册，摇曳火光将脆薄纸边镀上一圈暗红。她翻至末页，目光停在自己名字后空着的那一格去向。

<!-- node:epilogue.missing.29eff10b4405.1 -->
节点：`epilogue.missing.29eff10b4405.1`

【Live2D｜目标：高松灯 `tomori`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**高松灯**：“就到这里了吧……”

<!-- node:epilogue.missing.a43b177fc48b.1 -->
节点：`epilogue.missing.a43b177fc48b.1`

**旁白**：余音散在热风呼啸的廊道里，她闭了闭眼，没将后半句念完。

<!-- node:epilogue.missing.41af08983511.1 -->
节点：`epilogue.missing.41af08983511.1`

**旁白**：衣角那截新线轻轻硌过手背。她下意识扯了扯线头，脑中竟掠过茶舍暖灯下的一幕，立希正垂眼洗盏、炭炉余水轻响，素世低头收针，谁也没追问她归期。

<!-- node:epilogue.missing.7eea92280c9f.1 -->
节点：`epilogue.missing.7eea92280c9f.1`

**旁白**：高松灯极其缓慢地仰起头，视线再次投向那道渐暗的维护出口。掌中紧攥的清册微微一松，滑落至膝侧。

<!-- node:epilogue.missing.41a3ca5b0f9d.1 -->
节点：`epilogue.missing.41a3ca5b0f9d.1`

**旁白**：她从袖袋摸出蒙灰的联络器，再拨一次外围离线频段。一颗绿灯在浓烟里急促跳闪两下，终于稳稳亮起。

<!-- node:epilogue.missing.531b5cd36639.1 -->
节点：`epilogue.missing.531b5cd36639.1`

【Live2D｜目标：高松灯 `tomori`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**高松灯**：“最后一批人员已全部转移，拒绝随行者也交由外围接应。我的签字清单在第一份附件……”

<!-- node:epilogue.missing.a5353fc78351.1 -->
节点：`epilogue.missing.a5353fc78351.1`

**出现条件：状态 `tomori_accountability` = `true`。**

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“归档时请勿删去我的署名。那些签批，我都认得。”

<!-- node:epilogue.missing.a86fc8db755a.1 -->
节点：`epilogue.missing.a86fc8db755a.1`

**出现条件：状态 `tomori_consent_focus` = `true`。**

【Live2D｜目标：高松灯 `tomori`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**高松灯**：“去向全按她们本人意愿登记。有一页明确写着不愿治疗……我从前归进了抵抗症状。那一页，必须改回来。”

<!-- node:epilogue.missing.368b63a3a68d.1 -->
节点：`epilogue.missing.368b63a3a68d.1`

**旁白**：她将听筒抵近唇边，隔着噼啪噪点，清晰听见地面接应员高声回复全数签收。

<!-- node:epilogue.missing.909c329d6d14.1 -->
节点：`epilogue.missing.909c329d6d14.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“还有……如果方便，替我问茶馆一句，下一杯能不能少放一点陈皮？”

<!-- node:epilogue.missing.fa6f215fb3d7.1 -->
节点：`epilogue.missing.fa6f215fb3d7.1`

**旁白**：头顶那盏出口灯骤然熄灭，火影瞬间吞没窄廊。高松灯反手扣紧铁框想撑起身体，青灰袍角在烟尘里骤然绷紧，唯有那截浅色新线擦过冰冷地面。

<!-- node:epilogue.missing.1eea70c08ae1.1 -->
节点：`epilogue.missing.1eea70c08ae1.1`

**旁白**：频道里发出一声短促蜂鸣，旋即归于漫长死寂，连接彻底中断。

<!-- node:epilogue.missing.962bec56ce6e.1 -->
节点：`epilogue.missing.962bec56ce6e.1`

**旁白**：雨势渐歇时，城南接应棚的炭火烧得极弱，凉水顺着油布檐角一滴滴垂落。

<!-- node:epilogue.missing.e6ef89cdbd2e.1 -->
节点：`epilogue.missing.e6ef89cdbd2e.1`

**旁白**：小妖狐蜷在干毡上，怀里死守着那块旧布，见有人靠近便警惕地缩起爪子。立希在旁静静蹲了片刻，终究没开口求它再带路回那片火场。

<!-- node:epilogue.missing.b0aca0d0e9ad.1 -->
节点：`epilogue.missing.b0aca0d0e9ad.1`

**旁白**：接应员递来转移回执与一小片焦痕斑驳的青灰袍边料，素世补过的浅线已然残缺，只余半截嵌在布纹间。火场未见遗体，也无任何足资确认高松灯下落的记录。

<!-- node:epilogue.missing.295c9a840610.1 -->
节点：`epilogue.missing.295c9a840610.1`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“她断联前留的最后那段语音，还在不在？”

<!-- node:epilogue.missing.016e6c58bfba.1 -->
节点：`epilogue.missing.016e6c58bfba.1`

**旁白**：接应员默默点头递过录声匣。立希垂首听了一遍，又倒回再听一遍；等到第三遍响起那句下一杯时，她拇指一压，亲手截断了电声。

<!-- node:epilogue.missing.3997d68e551d.1 -->
节点：`epilogue.missing.3997d68e551d.1`

**旁白**：她翻开湿潮的手账，在高松灯名字后一笔一划落下了失联二字。笔尖悬在墨迹上方凝滞片刻，再未涂改成别的定论。

<!-- node:epilogue.missing.bc9a42929408.1 -->
节点：`epilogue.missing.bc9a42929408.1`

**旁白**：子午道晨雾微凉，旧纸灯仍亮在茶舍低檐，屋里飘着淡淡烟火气。

<!-- node:epilogue.missing.dadb7e5af349.1 -->
节点：`epilogue.missing.dadb7e5af349.1`

**旁白**：灯下漆案静寂，素世轻捧起那片带焦味的白布边料，指腹摩挲过残存针脚，在自己当日收口的线结处久久停住。

#### 失联版本 没有喝到的下一杯

时空：同一夜 · 曲江地下与茶馆；在场来客：长崎素世。

<!-- node:epilogue.missing.9109d12be034.1 -->
节点：`epilogue.missing.9109d12be034.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“这处针脚绷歪了……走之前，她自己还用力拉过一回。”

<!-- node:epilogue.missing.6009d0a1815c.1 -->
节点：`epilogue.missing.6009d0a1815c.1`

**旁白**：立希没有接话，只挪步坐回炭灶旁。她裁了张干净茶纸，将原有方子里的陈皮用量减了小半，工整写在新行。

<!-- node:epilogue.missing.4e271c5df43a.1 -->
节点：`epilogue.missing.4e271c5df43a.1`

**旁白**：铁壶鸣沸，白雾升腾在微亮晨色里。立希将滚水提离炭口，案上那只预留给下一杯的粗陶盏，依然干干净净空在那里。

## 附录一：六名角色的动作与表情映射

### 椎名立希 `taki`

| 行为 | 行为标签 | 动作标签 | 表情标签 |
| --- | --- | --- | --- |
| 待机 | `idle` | `Idle` | 无独立表情标签 |
| 倾听 | `listen` | `Behavior_listen` | 无独立表情标签 |
| 思考 | `think` | `Behavior_think` | 无独立表情标签 |
| 迟疑 | `hesitate` | `Behavior_hesitate` | 无独立表情标签 |
| 紧张 | `tense` | `Behavior_tense` | 无独立表情标签 |
| 坚定 | `resolve` | `Behavior_resolve` | 无独立表情标签 |
| 温和 | `warm` | `Behavior_warm` | 无独立表情标签 |
| 难过 | `sad` | `Behavior_sad` | 无独立表情标签 |
| 惊讶 | `surprised` | `Behavior_surprised` | 无独立表情标签 |
| 告别 | `farewell` | `Behavior_farewell` | 无独立表情标签 |

### 千早爱音 `anon`

| 行为 | 行为标签 | 动作标签 | 表情标签 |
| --- | --- | --- | --- |
| 待机 | `idle` | `Idle` | 无独立表情标签 |
| 倾听 | `listen` | `Behavior_listen` | 无独立表情标签 |
| 思考 | `think` | `Behavior_think` | 无独立表情标签 |
| 迟疑 | `hesitate` | `Behavior_hesitate` | 无独立表情标签 |
| 紧张 | `tense` | `Behavior_tense` | 无独立表情标签 |
| 坚定 | `resolve` | `Behavior_resolve` | 无独立表情标签 |
| 温和 | `warm` | `Behavior_warm` | 无独立表情标签 |
| 难过 | `sad` | `Behavior_sad` | 无独立表情标签 |
| 惊讶 | `surprised` | `Behavior_surprised` | 无独立表情标签 |
| 告别 | `farewell` | `Behavior_farewell` | 无独立表情标签 |

### 长崎素世 `suyo`

| 行为 | 行为标签 | 动作标签 | 表情标签 |
| --- | --- | --- | --- |
| 待机 | `idle` | `Idle` | 无独立表情标签 |
| 倾听 | `listen` | `Behavior_listen` | 无独立表情标签 |
| 思考 | `think` | `Behavior_think` | 无独立表情标签 |
| 迟疑 | `hesitate` | `Behavior_hesitate` | 无独立表情标签 |
| 紧张 | `tense` | `Behavior_tense` | 无独立表情标签 |
| 坚定 | `resolve` | `Behavior_resolve` | 无独立表情标签 |
| 温和 | `warm` | `Behavior_warm` | 无独立表情标签 |
| 难过 | `sad` | `Behavior_sad` | 无独立表情标签 |
| 惊讶 | `surprised` | `Behavior_surprised` | 无独立表情标签 |
| 告别 | `farewell` | `Behavior_farewell` | 无独立表情标签 |

### 乐奈 `eri`

| 行为 | 行为标签 | 动作标签 | 表情标签 |
| --- | --- | --- | --- |
| 待机 | `idle` | `Idle` | 无独立表情标签 |
| 倾听 | `listen` | `Behavior_listen` | 无独立表情标签 |
| 思考 | `think` | `Behavior_think` | 无独立表情标签 |
| 迟疑 | `hesitate` | `Behavior_hesitate` | 无独立表情标签 |
| 紧张 | `tense` | `Behavior_tense` | 无独立表情标签 |
| 坚定 | `resolve` | `Behavior_resolve` | 无独立表情标签 |
| 温和 | `warm` | `Behavior_warm` | 无独立表情标签 |
| 难过 | `sad` | `Behavior_sad` | 无独立表情标签 |
| 惊讶 | `surprised` | `Behavior_surprised` | 无独立表情标签 |
| 告别 | `farewell` | `Behavior_farewell` | 无独立表情标签 |

### 高松灯 `tomori`

| 行为 | 行为标签 | 动作标签 | 表情标签 |
| --- | --- | --- | --- |
| 待机 | `idle` | `Idle` | 无独立表情标签 |
| 倾听 | `listen` | `Behavior_listen` | 无独立表情标签 |
| 思考 | `think` | `Behavior_think` | 无独立表情标签 |
| 迟疑 | `hesitate` | `Behavior_hesitate` | 无独立表情标签 |
| 紧张 | `tense` | `Behavior_tense` | 无独立表情标签 |
| 坚定 | `resolve` | `Behavior_resolve` | 无独立表情标签 |
| 温和 | `warm` | `Behavior_warm` | 无独立表情标签 |
| 难过 | `sad` | `Behavior_sad` | 无独立表情标签 |
| 惊讶 | `surprised` | `Behavior_surprised` | 无独立表情标签 |
| 告别 | `farewell` | `Behavior_farewell` | 无独立表情标签 |

### 丰川祥子 `sakiko`

| 行为 | 行为标签 | 动作标签 | 表情标签 |
| --- | --- | --- | --- |
| 待机 | `idle` | `Idle` | 无独立表情标签 |
| 倾听 | `listen` | `Behavior_listen` | 无独立表情标签 |
| 思考 | `think` | `Behavior_think` | 无独立表情标签 |
| 迟疑 | `hesitate` | `Behavior_hesitate` | 无独立表情标签 |
| 紧张 | `tense` | `Behavior_tense` | 无独立表情标签 |
| 坚定 | `resolve` | `Behavior_resolve` | 无独立表情标签 |
| 温和 | `warm` | `Behavior_warm` | 无独立表情标签 |
| 难过 | `sad` | `Behavior_sad` | 无独立表情标签 |
| 惊讶 | `surprised` | `Behavior_surprised` | 无独立表情标签 |
| 告别 | `farewell` | `Behavior_farewell` | 无独立表情标签 |

## 附录二：玩家操作后的行为反馈

下列是运行时操作反馈，与正文节点指令分开列出；只在操作被接受后发生。

| 玩家操作 | 反馈目标 | 行为标签 |
| --- | --- | --- |
| 观察旧物 | 椎名立希 | `think` |
| 选择剧情选项 | 以该选项的显式标签为准 | 见正文选项 |
| 调茶 A 级 | 当日在场来客 | `warm` |
| 调茶 B 级 | 当日在场来客 | `think` |
| 调茶 C 级 | 当日在场来客 | `hesitate` |
| 保存手账 | 椎名立希 | `resolve` |
| 兼容旧版交谈或茶后选择 | 当日在场来客 | `listen` |

操作反馈优先于该角色当前节点的表现，最多持续 2.5 秒游戏时间；结束后恢复当前对白或默认表现。表情按角色配置可能先恢复中性。继续阅读、修改设置不额外触发反馈，读档也不会重放之前的操作反馈。

## 导出来源与完整性

- 正式剧情：`Assets/NeonTeahouse/Data/four-day-narrative.json`。
- 行为编辑源：`Tools/narrative/four-day-behaviors.json`。
- 本轮正文修订源：`Tools/narrative/revisions/relationship-*.json`，按稳定编号覆盖正文；旧剧本和尾声增补继续提供节点身份与演出条件。
- 基础行为映射：`Assets/NeonTeahouse/ProductionCharacters/<角色>-casual/CharacterModelProfile.asset`；运行时额外覆盖见 `Assets/NeonTeahouse/Data/character-presentation.json`。
- 导出命令：`python -X utf8 Tools/narrative/export-tagged-script.py`。
- 共 46 个序列、1268 个节点、14 个选项；正文与选项共展开 651 条显式行为指令。
