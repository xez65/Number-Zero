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

**旁白**：雨沿废弃里程碑淌下来。碑背的线缆断在泥里，露出的铜丝被雨打得发黑。

<!-- node:day1.opening.82c8c83926cd.1 -->
节点：`day1.opening.82c8c83926cd.1`

**旁白**：立希扶着碑，等眼前的黑影退去。右手还按在腰侧，那里空着。山雾外，长安的冷光在雨里断成几截。

<!-- node:day1.opening.71a084f1bdaf.1 -->
节点：`day1.opening.71a084f1bdaf.1`

**旁白**：她朝岔路走了两步，左手忽然伸向身后，掌心朝上。

<!-- node:day1.opening.2ff445c202ec.1 -->
节点：`day1.opening.2ff445c202ec.1`

**旁白**：没有人握住。

<!-- node:day1.opening.89ebc8a6417a.1 -->
节点：`day1.opening.89ebc8a6417a.1`

**旁白**：她回头看了很久。雨落满掌心，顺着指缝漏下去。

<!-- node:day1.opening.92f20d4ffa01.1 -->
节点：`day1.opening.92f20d4ffa01.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“……走错了？”

<!-- node:day1.opening.d49489601f72.1 -->
节点：`day1.opening.d49489601f72.1`

**旁白**：树影后漏出一点光。旧灯挂在低檐，罩面有一道补过的裂纹。灯下的门虚掩着，风吹来时也没有合上。

<!-- node:day1.opening.27eb0b58a99c.1 -->
节点：`day1.opening.27eb0b58a99c.1`

**旁白**：检查旧灯。

<!-- node:day1.opening.3a57821952ca.1 -->
节点：`day1.opening.3a57821952ca.1`

**旁白**：罩沿有根松动的铁刺。她的手绕开它才碰到灯，等觉察时，指尖已经停在那里。

<!-- node:day1.opening.dec17b696bf7.1 -->
节点：`day1.opening.dec17b696bf7.1`

**旁白**：检查门槛。

<!-- node:day1.opening.06dcb32ccdc3.1 -->
节点：`day1.opening.06dcb32ccdc3.1`

**旁白**：门槛内侧比外侧磨得低。她下意识抬高右脚，没碰到那道微微翘起的木边。

<!-- node:day1.opening.ebee0f3ccec4.1 -->
节点：`day1.opening.ebee0f3ccec4.1`

**旁白**：检查衣物。

<!-- node:day1.opening.c121a93d68df.1 -->
节点：`day1.opening.c121a93d68df.1`

**旁白**：外衣内签写着椎名立希。她用拇指擦了两次，墨迹还在。颈后的金属接口遇冷一缩，她猛地按住，连呼吸也停了。

<!-- node:day1.opening.7811cfd18b84.1 -->
节点：`day1.opening.7811cfd18b84.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“椎名……立希。”

<!-- node:day1.opening.20588af57eaa.1 -->
节点：`day1.opening.20588af57eaa.1`

**旁白**：她试着念完整。屋里无人应答。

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

**旁白**：她侧身进屋，掩上门，留下一条能看见来路的缝。门闩推到最后一寸，她停了停，只把它轻轻搭住。

<!-- node:day1.opening.a6f339f04ada.1 -->
节点：`day1.opening.a6f339f04ada.1`

**出现条件：在 `day1.opening.choice-1` 选择 `a`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“天亮再说。”

<!-- node:day1.opening.2c0f8e3ea2e5.1 -->
节点：`day1.opening.2c0f8e3ea2e5.1`

**出现条件：在 `day1.opening.choice-1` 选择 `b`。**

**旁白**：她贴着墙走过前堂，先看后门，再试窗栓。窗外的柴架湿透了，旁边有条小路，通向林子深处。

<!-- node:day1.opening.44804770531e.1 -->
节点：`day1.opening.44804770531e.1`

**出现条件：在 `day1.opening.choice-1` 选择 `b`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“还有路。”

<!-- node:day1.opening.2f21587ac50f.1 -->
节点：`day1.opening.2f21587ac50f.1`

**旁白**：回到灶边，她才松开攥紧的衣角。炉膛里没有火，手指却抖得碰了两次灶沿。

#### 第二场 多盛的一杯水

时空：当下 · 茶馆灶间；在场来客：无（舞台只保留立希）。

<!-- node:day1.opening.451d4a6ab442.1 -->
节点：`day1.opening.451d4a6ab442.1`

**旁白**：第一根火柴折在指间。第二根燃起来，她用两只手拢住火，俯身送进引火草。

<!-- node:day1.opening.e7b39d08ab82.1 -->
节点：`day1.opening.e7b39d08ab82.1`

**旁白**：她从右边第二块木板下摸出一截干炭。炭握在手里，她愣了一下，又低头看那块板。

<!-- node:day1.opening.1c9e0831e055.1 -->
节点：`day1.opening.1c9e0831e055.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“谁放的……”

<!-- node:day1.opening.ed17d5f03d0d.1 -->
节点：`day1.opening.ed17d5f03d0d.1`

**旁白**：炉中火苗舔上壶底。

<!-- node:day1.opening.1373456e83da.1 -->
节点：`day1.opening.1373456e83da.1`

**旁白**：她舀水，取杯。一只放在自己手边，一只放到对面。等她察觉，水瓢已经悬在第二只杯上。

<!-- node:day1.opening.95ea6b8cdced.1 -->
节点：`day1.opening.95ea6b8cdced.1`

**旁白**：壶盖轻响。

<!-- node:day1.opening.23614d59be22.1 -->
节点：`day1.opening.23614d59be22.1`

**旁白**：热气那边伸来一只手，挡住壶把。袖口擦过桌沿，带着衣物洗过、还没晒透的气味。

<!-- node:day1.opening.69dd713d44d8.1 -->
节点：`day1.opening.69dd713d44d8.1`

**模糊的声音**：“慢点，杯……”

<!-- node:day1.opening.939b9d925704.1 -->
节点：`day1.opening.939b9d925704.1`

**旁白**：立希猛地抬头。

<!-- node:day1.opening.71529a2bd8da.1 -->
节点：`day1.opening.71529a2bd8da.1`

**旁白**：热气散开，桌对面空着。她的手仍压着壶把，指节烫红了也没有松。

<!-- node:day1.opening.335dc0203343.1 -->
节点：`day1.opening.335dc0203343.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“谁？”

<!-- node:day1.opening.9d6f98dfeba4.1 -->
节点：`day1.opening.9d6f98dfeba4.1`

**旁白**：炉膛轻爆一声。她放下壶，背抵着墙，直到水面的波纹慢慢平了。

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

**旁白**：她把杯子送回架上。桌面留下一圈湿印，她用袖口擦了两次，才把水瓢放过去。

<!-- node:day1.opening.0d73ded8ee57.1 -->
节点：`day1.opening.0d73ded8ee57.1`

**出现条件：在 `prologue.cup` 选择 `b`。**

**旁白**：她将杯子倒扣在干布上，指尖沿杯底摸了一圈。自己的水已经凉了一点，她才端起来。

<!-- node:day1.opening.4bd050a6e6b8.1 -->
节点：`day1.opening.4bd050a6e6b8.1`

**旁白**：第一口水太热。她缩了一下舌头，还是把杯子捧在手里。窗纸渐渐亮了，屋顶有一处落雨，滴在门边的破碗里。

#### 第三场 空柜与第一声敲门

时空：当下 · 白天至傍晚 · 茶馆；在场来客：无（舞台只保留立希）。

<!-- node:day1.opening.61273a7d19f2.1 -->
节点：`day1.opening.61273a7d19f2.1`

**旁白**：柜门打开，里面只剩成排浅色压痕。立希伸手摸过，指尖勾到一丝旧浆糊。

<!-- node:day1.opening.b50d6e51a475.1 -->
节点：`day1.opening.b50d6e51a475.1`

**旁白**：她逐包闻过能用的茶材，排在灶边。灶侧有柄带鞘短刀，刀柄落进手里十分合适，她把它留在伸手能及的地方。想记茶材数目时，她翻遍三个抽屉，里面空空的。

<!-- node:day1.opening.efa70c040955.1 -->
节点：`day1.opening.efa70c040955.1`

**旁白**：她折了几张未用过的包茶纸，从柴架取细绳，穿成薄册。第一页写下自己的名字。日期那一栏空了很久，她最后只写第一日。

<!-- node:day1.opening.72ffd79da804.1 -->
节点：`day1.opening.72ffd79da804.1`

**旁白**：白天的光从桌子一端慢慢移到另一端。她打扫，吃了一点干粮，伏在桌边睡了一会儿。醒来时手还压着册子。

<!-- node:day1.opening.e66e7114c27a.1 -->
节点：`day1.opening.e66e7114c27a.1`

**旁白**：暮色里，城南坊门的光带一段段亮起。敲门声响了三下，隔一会儿，又响一下。

<!-- node:day1.opening.0b377d239d83.1 -->
节点：`day1.opening.0b377d239d83.1`

**旁白**：她站起来，将自己的杯子推向桌角。

<!-- node:day1.opening.32841ff788d5.1 -->
节点：`day1.opening.32841ff788d5.1`

**旁白**：门外的女人披着薄外衣，怀中抱一个布包。她进门前先擦了鞋底，再看炉膛。

#### 第三场 空柜与第一声敲门

时空：当下 · 白天至傍晚 · 茶馆；在场来客：长崎素世。

<!-- node:day1.opening.58e15774255d.1 -->
节点：`day1.opening.58e15774255d.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“还可以点茶吗？”

<!-- node:day1.opening.582e429769af.1 -->
节点：`day1.opening.582e429769af.1`

**旁白**：立希看一眼已经亮起的炉火。

<!-- node:day1.opening.b1b88d391afb.1 -->
节点：`day1.opening.b1b88d391afb.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“可以。先进来。”

#### 第一场 她点的总是那种茶

时空：当下 · 傍晚 · 前堂；在场来客：长崎素世。

<!-- node:day1.opening.a29044fda9d1.1 -->
节点：`day1.opening.a29044fda9d1.1`

**旁白**：素世站在两张椅子之间，手扶着布包，等了片刻也没坐。

<!-- node:day1.opening.604e8f956eb0.1 -->
节点：`day1.opening.604e8f956eb0.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“坐吧。”

<!-- node:day1.opening.c224a2858edb.1 -->
节点：`day1.opening.c224a2858edb.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“甜一些，温暖一些。香气淡一点就好。”

<!-- node:day1.opening.7e6d9d4cf557.1 -->
节点：`day1.opening.7e6d9d4cf557.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“什么茶底？”

<!-- node:day1.opening.9dca744d1cfd.1 -->
节点：`day1.opening.9dca744d1cfd.1`

**旁白**：素世张了张口，又把话咽回去。布包在膝上皱了，她用左手拍平，换右手重新理过一遍。

<!-- node:day1.opening.960c44a4e75e.1 -->
节点：`day1.opening.960c44a4e75e.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“从前在这里，有人替我选。”

<!-- node:day1.opening.69f730a4037d.1 -->
节点：`day1.opening.69f730a4037d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我今天才开门。”

<!-- node:day1.opening.f3b28ed8eddf.1 -->
节点：`day1.opening.f3b28ed8eddf.1`

**旁白**：素世抬起眼。立希避开那目光，把糖罐推到她手边。

<!-- node:day1.opening.252b802a3abf.1 -->
节点：`day1.opening.252b802a3abf.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“要加糖吗？”

<!-- node:day1.opening.f7d3a15a64a8.1 -->
节点：`day1.opening.f7d3a15a64a8.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“不必。老妇近日戒甜。”

<!-- node:day1.opening.98670e62639a.1 -->
节点：`day1.opening.98670e62639a.1`

**旁白**：那声音低缓，带着老年女子的沙哑。话音刚落，她的手却已把糖罐拉到身边。

<!-- node:day1.opening.ba3c52f93e57.1 -->
节点：`day1.opening.ba3c52f93e57.1`

**旁白**：素世盯着自己的手，脸色一点点白下去。

<!-- node:day1.opening.7256d60c9f27.1 -->
节点：`day1.opening.7256d60c9f27.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“抱歉。”

<!-- node:day1.opening.4b7c605b3181.1 -->
节点：`day1.opening.4b7c605b3181.1`

**旁白**：立希看了看她，没有伸手拿回糖罐。

<!-- node:day1.opening.35fe912d18c4.1 -->
节点：`day1.opening.35fe912d18c4.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“先放你那儿。想加再加。”

<!-- node:day1.opening.9906e7195a7c.1 -->
节点：`day1.opening.9906e7195a7c.1`

**旁白**：素世低下头，布包里一片暗黄边料滑落。她弯腰去捡，膝上的册页也往下掉。立希托住册页，没碰那只压住边料的手。

<!-- node:day1.opening.f861ce617b97.1 -->
节点：`day1.opening.f861ce617b97.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“那个没用。”

<!-- node:day1.opening.b96c219bf204.1 -->
节点：`day1.opening.b96c219bf204.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“没用的东西，你怎么抓这么紧？”

<!-- node:day1.opening.c40bbe1260a2.1 -->
节点：`day1.opening.c40bbe1260a2.1`

**旁白**：素世慢慢抬起手。边料断面细密，错开的两排针孔沿着旧折痕延伸。

<!-- node:day1.opening.7f67ed3966db.1 -->
节点：`day1.opening.7f67ed3966db.1`

**旁白**：立希碰到一个针孔，指尖又朝旁边空落了半寸。

<!-- node:day1.opening.9a8637ea61b9.1 -->
节点：`day1.opening.9a8637ea61b9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“这里原来更厚？”

<!-- node:day1.opening.ae5d9ca8e0ac.1 -->
节点：`day1.opening.ae5d9ca8e0ac.1`

**旁白**：素世望着她。

<!-- node:day1.opening.5bf5455121ba.1 -->
节点：`day1.opening.5bf5455121ba.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“你摸得出来？”

### 第一日 杯沿留着一点甜 · 观察旧物

序列：`day1.observation`

#### 第二场 一笔不能修齐的字

时空：当下 · 茶馆桌边；在场来客：长崎素世。

<!-- node:day1.observation.c8e5642e98c0.1 -->
节点：`day1.observation.c8e5642e98c0.1`

**旁白**：素世摊开三份修复稿，分别压住纸角。第一份边缘齐整，第二份有改写的痕迹，第三份的字斜得厉害。

<!-- node:day1.observation.e23da32a3f4c.1 -->
节点：`day1.observation.e23da32a3f4c.1`

**旁白**：观察册页。

<!-- node:day1.observation.47c9859f6d29.1 -->
节点：`day1.observation.47c9859f6d29.1`

**旁白**：夹签写着慈恩寺塔唱和。三份传本都记了一次登临，纸上留下的风、城郭和未署名的同行人却各不相同。

<!-- node:day1.observation.4cef9f7d42b5.1 -->
节点：`day1.observation.4cef9f7d42b5.1`

**旁白**：观察修补边。

<!-- node:day1.observation.0bd9fe9af7e9.1 -->
节点：`day1.observation.0bd9fe9af7e9.1`

**旁白**：同一色线穿过薄厚不同的纸，针孔各有迁就。立希把两份纸靠近，边沿对上了，字却对不上。

<!-- node:day1.observation.55a946142386.1 -->
节点：`day1.observation.55a946142386.1`

**旁白**：观察素世的手。

<!-- node:day1.observation.10f37bcb4533.1 -->
节点：`day1.observation.10f37bcb4533.1`

**旁白**：素世指节留着浅墨。指到第三稿时，她忽然悬起手腕，像要落笔，手却颤了一下。

<!-- node:day1.observation.f116a615f3d8.1 -->
节点：`day1.observation.f116a615f3d8.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“院里要交一份校定稿。异文可以存档，展示时只能选一份。”

<!-- node:day1.observation.0783d1e0342a.1 -->
节点：`day1.observation.0783d1e0342a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你不想删？”

<!-- node:day1.observation.d2564eb7cb76.1 -->
节点：`day1.observation.d2564eb7cb76.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“那日登塔的人，都留下过话。”

<!-- node:day1.observation.5d356d539d03.1 -->
节点：`day1.observation.5d356d539d03.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你怎么知道？”

<!-- node:day1.observation.65b02ca95019.1 -->
节点：`day1.observation.65b02ca95019.1`

**旁白**：素世指着纸，停了很久。

<!-- node:day1.observation.cd30e9bfc8e5.1 -->
节点：`day1.observation.cd30e9bfc8e5.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“我记得风很大。又记得一点风也没有。”她看着纸，“两种都在。”

<!-- node:day1.observation.8689a3581b2f.1 -->
节点：`day1.observation.8689a3581b2f.1`

**旁白**：她轻轻笑了一声，听不出高兴。

<!-- node:day1.observation.e016de8f1d34.1 -->
节点：`day1.observation.e016de8f1d34.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“今天在院里，我替一个早已不在的人握了很久的笔。放下以后，连自己的名字也写错了。”

<!-- node:day1.observation.f63802f024a0.1 -->
节点：`day1.observation.f63802f024a0.1`

**旁白**：立希将被她压弯的纸角抽出来。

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

**椎名立希**：“先别压一起。一张一张来。”

<!-- node:day1.conversation.e72e3e5f5729.1 -->
节点：`day1.conversation.e72e3e5f5729.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `preserve_variants`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“如果互相矛盾呢？”

<!-- node:day1.conversation.a5f04ab0fd0c.1 -->
节点：`day1.conversation.a5f04ab0fd0c.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `preserve_variants`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“指给我看。哪两处？”

<!-- node:day1.conversation.b3b315371340.1 -->
节点：`day1.conversation.b3b315371340.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `preserve_variants`。**

**旁白**：素世找出三块镇纸，分开压住纸页。最后一块太轻，立希便把自己的空杯搁上去。

<!-- node:day1.conversation.4099e8569193.1 -->
节点：`day1.conversation.4099e8569193.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `preserve_variants`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“这一句，我想留下。”

<!-- node:day1.conversation.58495083c236.1 -->
节点：`day1.conversation.58495083c236.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `ask_witnesses`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“这一段是谁后来添的？”

<!-- node:day1.conversation.a9aeabe28450.1 -->
节点：`day1.conversation.a9aeabe28450.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `ask_witnesses`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“不知道。边注没有署名。”

<!-- node:day1.conversation.7a3a031dd2ed.1 -->
节点：`day1.conversation.7a3a031dd2ed.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `ask_witnesses`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“那就留空。她有没有同意，不能替她写。”

<!-- node:day1.conversation.25139fe6c887.1 -->
节点：`day1.conversation.25139fe6c887.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `ask_witnesses`。**

**旁白**：素世拿出一张新签，写了半个字，用干净纸条盖住。笔在旁边停了很久，没有接着写。

<!-- node:day1.conversation.646ccb777791.1 -->
节点：`day1.conversation.646ccb777791.1`

**出现条件：在 `day1.conversation.choice-3` 选择 `ask_witnesses`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“我可以问问院里，能不能先这样交。”

<!-- node:day1.conversation.707b6feafcf0.1 -->
节点：`day1.conversation.707b6feafcf0.1`

**旁白**：立希收回手，这才发现自己一直绕开纸上的针孔。

#### 第三场 你想坐哪边

时空：当下 · 茶舍；在场来客：长崎素世。

<!-- node:day1.conversation.3a99080130d5.1 -->
节点：`day1.conversation.3a99080130d5.1`

**旁白**：门缝漏进风，纸角一抖。素世抬手去压，脱口说了句立希听不懂的旧话。

<!-- node:day1.conversation.911e984266be.1 -->
节点：`day1.conversation.911e984266be.1`

**旁白**：她僵住，慢慢抬头。

<!-- node:day1.conversation.e1b60a316c80.1 -->
节点：`day1.conversation.e1b60a316c80.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“你看，我从前会是什么样的人？”

<!-- node:day1.conversation.48cfada9d653.1 -->
节点：`day1.conversation.48cfada9d653.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我今天才见你。”

<!-- node:day1.conversation.09f439cfa0d2.1 -->
节点：`day1.conversation.09f439cfa0d2.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“你可以猜。”

<!-- node:day1.conversation.3401c345ebb3.1 -->
节点：`day1.conversation.3401c345ebb3.1`

**旁白**：立希看着她的手。第三份纸已经整好，素世还在抚平那一角。

<!-- node:day1.conversation.7abb4f7e25e8.1 -->
节点：`day1.conversation.7abb4f7e25e8.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“你大概……”

<!-- node:day1.conversation.ae33255c8a46.1 -->
节点：`day1.conversation.ae33255c8a46.1`

**旁白**：素世的背微微挺直。立希看了她一眼，把话停住。

<!-- node:day1.conversation.12ab103b1749.1 -->
节点：`day1.conversation.12ab103b1749.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“炉边还是窗边？”

<!-- node:day1.conversation.2cc63a654798.1 -->
节点：`day1.conversation.2cc63a654798.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“什么？”

<!-- node:day1.conversation.5b601447d798.1 -->
节点：`day1.conversation.5b601447d798.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“窗边漏风。你挑一个。”

<!-- node:day1.conversation.40bee33f23b4.1 -->
节点：`day1.conversation.40bee33f23b4.1`

**旁白**：素世看看炉子，又看看她。立希将两张椅子拉开，没有催。

<!-- node:day1.conversation.b149ad74c2c6.1 -->
节点：`day1.conversation.b149ad74c2c6.1`

**旁白**：又一阵风来，素世抱住布包。

<!-- node:day1.conversation.196ec77143a1.1 -->
节点：`day1.conversation.196ec77143a1.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“炉边。”

<!-- node:day1.conversation.255aa2ccf77d.1 -->
节点：`day1.conversation.255aa2ccf77d.1`

**旁白**：立希将册页往里面移。

<!-- node:day1.conversation.75f7146b25b4.1 -->
节点：`day1.conversation.75f7146b25b4.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“会碍着你吗？”

<!-- node:day1.conversation.d48b60dffab7.1 -->
节点：`day1.conversation.d48b60dffab7.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我能绕过去。”

<!-- node:day1.conversation.5457cbf611c9.1 -->
节点：`day1.conversation.5457cbf611c9.1`

**旁白**：坐定后，素世把那片边料推到灯下。

<!-- node:day1.conversation.abef2c4abfac.1 -->
节点：`day1.conversation.abef2c4abfac.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“这片料是我修手账时换下来的。纸要留软些，写的人总爱把它折起来。”

<!-- node:day1.conversation.5d6a2057f392.1 -->
节点：`day1.conversation.5d6a2057f392.1`

**旁白**：素世用两根手指比了个折页的动作。桌下，立希的手跟着合拢，又慢慢松开。

### 第一日 杯沿留着一点甜 · 调茶前

序列：`day1.pre-brew`

#### 第四场 桂花落进白茶

时空：当下 · 灶间与桌边；在场来客：长崎素世。

<!-- node:day1.pre-brew.76d5eea721a4.1 -->
节点：`day1.pre-brew.76d5eea721a4.1`

**旁白**：素世看着立希取茶，目光落在桂花上，这次停得久一些。

<!-- node:day1.pre-brew.1f2c84b57dcb.1 -->
节点：`day1.pre-brew.1f2c84b57dcb.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“闻一下。”

<!-- node:day1.pre-brew.aa699e9a079b.1 -->
节点：`day1.pre-brew.aa699e9a079b.1`

**旁白**：立希把纸包放在桌角。素世凑近闻了闻，闭上眼，片刻后又睁开。

<!-- node:day1.pre-brew.3a3bf3c80855.1 -->
节点：`day1.pre-brew.3a3bf3c80855.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“这个可以。”

<!-- node:day1.pre-brew.30002e762948.1 -->
节点：`day1.pre-brew.30002e762948.1`

**旁白**：茶匙碰上杯沿，一声脆响。

<!-- node:day1.pre-brew.b3d958c97b01.1 -->
节点：`day1.pre-brew.b3d958c97b01.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“慢点，杯子都要被你敲醒了。”

<!-- node:day1.pre-brew.5b125671d896.1 -->
节点：`day1.pre-brew.5b125671d896.1`

**旁白**：轻快的尾音落下，素世自己也怔住。立希手一偏，热水溅上手背。

<!-- node:day1.pre-brew.985de01dd983.1 -->
节点：`day1.pre-brew.985de01dd983.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你刚才……”

<!-- node:day1.pre-brew.5811d06f61f8.1 -->
节点：`day1.pre-brew.5811d06f61f8.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“对不起。我有时会这样。”

<!-- node:day1.pre-brew.a99b12db1649.1 -->
节点：`day1.pre-brew.a99b12db1649.1`

**旁白**：立希把手伸到凉水下。素世展开干布，搁在她伸手就能够到的地方。

### 第一日 杯沿留着一点甜 · 茶后与回忆

序列：`day1.post-tea`

#### 茶后的回应

时空：当下 · 茶舍；在场来客：长崎素世。

<!-- node:day1.post-tea.e54aca1bcd19.1 -->
节点：`day1.post-tea.e54aca1bcd19.1`

**出现条件：当日调茶评级为 A。**

**旁白**：素世喝一小口，手指慢慢离开杯沿。她再喝时，没有去看立希的脸。

<!-- node:day1.post-tea.4064d9bc536a.1 -->
节点：`day1.post-tea.4064d9bc536a.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“我想加一点糖。”

<!-- node:day1.post-tea.4d46ce998178.1 -->
节点：`day1.post-tea.4d46ce998178.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“罐子在你手边。”

<!-- node:day1.post-tea.c4a3a3927592.1 -->
节点：`day1.post-tea.c4a3a3927592.1`

**出现条件：当日调茶评级为 A。**

**旁白**：素世只放小半匙，搅了两下，自己尝过。

<!-- node:day1.post-tea.c7dcf2a68a14.1 -->
节点：`day1.post-tea.c7dcf2a68a14.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“这样就好。”

<!-- node:day1.post-tea.77ec23f5bcc7.1 -->
节点：`day1.post-tea.77ec23f5bcc7.1`

**出现条件：当日调茶评级为 A。**

**旁白**：暖香从杯口升起。立希眼前的桌面忽然挨近了一截，另一只手把她的茶匙拿走了。

<!-- node:day1.post-tea.344206456d2e.1 -->
节点：`day1.post-tea.344206456d2e.1`

**出现条件：当日调茶评级为 B。**

**旁白**：素世喝了两次，像要找一种认识的香气。

<!-- node:day1.post-tea.91503c483ddf.1 -->
节点：`day1.post-tea.91503c483ddf.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“还差一点。我说不上来。”

<!-- node:day1.post-tea.e4434a74c7e7.1 -->
节点：`day1.post-tea.e4434a74c7e7.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“今天可以先这样。”

<!-- node:day1.post-tea.0d3fa8decec5.1 -->
节点：`day1.post-tea.0d3fa8decec5.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“她也说过差一点。”

<!-- node:day1.post-tea.335dc0203343.1 -->
节点：`day1.post-tea.335dc0203343.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“谁？”

<!-- node:day1.post-tea.6e3b7c8d859d.1 -->
节点：`day1.post-tea.6e3b7c8d859d.1`

**出现条件：当日调茶评级为 B。**

**旁白**：素世摇头。立希听到另一声笑，来自比桌子更近的地方。

<!-- node:day1.post-tea.28d5556715bf.1 -->
节点：`day1.post-tea.28d5556715bf.1`

**出现条件：当日调茶评级为 C。**

**旁白**：素世捧住杯子，唇碰到茶，又退开。

<!-- node:day1.post-tea.ea5f4b0c2962.1 -->
节点：`day1.post-tea.ea5f4b0c2962.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“我分不出来。今天什么都像以前喝过的。”

<!-- node:day1.post-tea.46231544f626.1 -->
节点：`day1.post-tea.46231544f626.1`

**出现条件：当日调茶评级为 C。**

**旁白**：立希原本还要追问，伸出去的手转而取了水壶。

<!-- node:day1.post-tea.d9840ace1510.1 -->
节点：`day1.post-tea.d9840ace1510.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“先换温水。茶放这儿，你不用喝完。”

<!-- node:day1.post-tea.32df4c4c77f3.1 -->
节点：`day1.post-tea.32df4c4c77f3.1`

**出现条件：当日调茶评级为 C。**

**旁白**：素世的肩缓缓松下一点。

<!-- node:day1.post-tea.30b547294655.1 -->
节点：`day1.post-tea.30b547294655.1`

**出现条件：当日调茶评级为 C。**

**旁白**：杯子推到桌对面的一瞬，立希的手腕被一阵并不存在的重量轻轻压住。

#### 第五场 两次都没泡好的茶

时空：过去 · 茶馆灶间；在场来客：千早爱音。

<!-- node:day1.post-tea.3ccd62ed8058.1 -->
节点：`day1.post-tea.3ccd62ed8058.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：窗外放晴了，雨还挂在檐边。千早爱音拿笔伏在桌上，几乎挡住整张配方纸。

<!-- node:day1.post-tea.4a404aa5ca64.1 -->
节点：`day1.post-tea.4a404aa5ca64.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希端来水，站了片刻。

<!-- node:day1.post-tea.c75a4d95e9b6.1 -->
节点：`day1.post-tea.c75a4d95e9b6.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“你写完没有？”

<!-- node:day1.post-tea.27c9025b493a.1 -->
节点：`day1.post-tea.27c9025b493a.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“你先别看。等我念。”

<!-- node:day1.post-tea.a4b3fe10c82b.1 -->
节点：`day1.post-tea.a4b3fe10c82b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“我放壶。”

<!-- node:day1.post-tea.b02d2ec03392.1 -->
节点：`day1.post-tea.b02d2ec03392.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音只让开一个壶底那么大的位置，又把纸往怀里收。立希看见一行写得很满的字，尾巴一直挤到纸边。

<!-- node:day1.post-tea.6c702c4b5527.1 -->
节点：`day1.post-tea.6c702c4b5527.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“这名字能记到明天？”

<!-- node:day1.post-tea.6d14e28fef1e.1 -->
节点：`day1.post-tea.6d14e28fef1e.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“你连念都没念。”

<!-- node:day1.post-tea.28ec4f22ade4.1 -->
节点：`day1.post-tea.28ec4f22ade4.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“太长。”

<!-- node:day1.post-tea.3a923934ae73.1 -->
节点：`day1.post-tea.3a923934ae73.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“你记路的时候，十几个坊门都不嫌长。”

<!-- node:day1.post-tea.1d9f557a797a.1 -->
节点：`day1.post-tea.1d9f557a797a.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希伸手取杯。爱音把她的茶匙抢过来，先替她盛好，又怕她喝得太快，将杯子捧在自己面前吹。

<!-- node:day1.post-tea.e5ec2ec4c36f.1 -->
节点：`day1.post-tea.e5ec2ec4c36f.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“慢点，杯子都要被你敲醒了。”

<!-- node:day1.post-tea.f084c6f0fa14.1 -->
节点：`day1.post-tea.f084c6f0fa14.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希接过，喝了一口。

<!-- node:day1.post-tea.c06d520b9691.1 -->
节点：`day1.post-tea.c06d520b9691.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音撑着下巴等。

<!-- node:day1.post-tea.aa4ad8b87d28.1 -->
节点：`day1.post-tea.aa4ad8b87d28.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希把杯子放下。

<!-- node:day1.post-tea.6e45ac3de4ae.1 -->
节点：`day1.post-tea.6e45ac3de4ae.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“怎么样？”

<!-- node:day1.post-tea.cb55476f0f0e.1 -->
节点：`day1.post-tea.cb55476f0f0e.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“你也喝。”

<!-- node:day1.post-tea.474c337495e0.1 -->
节点：`day1.post-tea.474c337495e0.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音凑过去尝了一小口，脸上的笑停住。她把茶放回桌上，安静了一瞬。

<!-- node:day1.post-tea.1fdb86ce6ebb.1 -->
节点：`day1.post-tea.1fdb86ce6ebb.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“水是不是少了？”

<!-- node:day1.post-tea.cc89b2ea6dbd.1 -->
节点：`day1.post-tea.cc89b2ea6dbd.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希将量杯转向她。刻线很清楚。

<!-- node:day1.post-tea.7a73594b3064.1 -->
节点：`day1.post-tea.7a73594b3064.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音盯着看了一会儿，把装茶叶的纸包又折紧一层。

<!-- node:day1.post-tea.250453cd0aa0.1 -->
节点：`day1.post-tea.250453cd0aa0.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“我怕香气不够。”

<!-- node:day1.post-tea.64750bca1404.1 -->
节点：`day1.post-tea.64750bca1404.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“多抓了多少？”

<!-- node:day1.post-tea.96a066cc1aea.1 -->
节点：`day1.post-tea.96a066cc1aea.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“一点。”

<!-- node:day1.post-tea.19cb0468b5c3.1 -->
节点：`day1.post-tea.19cb0468b5c3.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希没动。

<!-- node:day1.post-tea.1a0acd8bde9d.1 -->
节点：`day1.post-tea.1a0acd8bde9d.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“……两点。”

<!-- node:day1.post-tea.1639f0633275.1 -->
节点：`day1.post-tea.1639f0633275.1`

**出现条件：当日调茶评级为 A。**

**旁白**：她们对看着，爱音先忍不住笑出来，笑到一半又去收那张漂亮配方纸。立希按住纸角。

<!-- node:day1.post-tea.b0d68b998dcc.1 -->
节点：`day1.post-tea.b0d68b998dcc.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“写下来。下次别再抓。”

<!-- node:day1.post-tea.b66d95d4ed19.1 -->
节点：`day1.post-tea.b66d95d4ed19.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“这个名字不能配这么苦的茶。”

<!-- node:day1.post-tea.2ee8128effb6.1 -->
节点：`day1.post-tea.2ee8128effb6.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“那先放着。”

<!-- node:day1.post-tea.a871af955d5c.1 -->
节点：`day1.post-tea.a871af955d5c.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希转身坐上第二壶水。爱音从凳子上探头。

<!-- node:day1.post-tea.265d1f8cc5e8.1 -->
节点：`day1.post-tea.265d1f8cc5e8.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“炭够吗？”

<!-- node:day1.post-tea.786478da501e.1 -->
节点：`day1.post-tea.786478da501e.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“还够一壶。”

<!-- node:day1.post-tea.7129cfb18e25.1 -->
节点：`day1.post-tea.7129cfb18e25.1`

**出现条件：当日调茶评级为 A。**

**旁白**：第二次，爱音盯着茶叶数量，立希看水。两个人各占一半纸，记录写到中间碰上，爱音把手臂横过去，让她往旁边一点。壶盖一震，热气扑来，纸角湿透，刚写的名字糊开了。

<!-- node:day1.post-tea.2cd59a9c53b8.1 -->
节点：`day1.post-tea.2cd59a9c53b8.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“完了。”

<!-- node:day1.post-tea.b9b58a36c18f.1 -->
节点：`day1.post-tea.b9b58a36c18f.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“墨还没干，你就放这儿。”

<!-- node:day1.post-tea.1e03e840b41b.1 -->
节点：`day1.post-tea.1e03e840b41b.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音捏着那片湿纸，小心托起来。立希取来干布，铺在她手下。

<!-- node:day1.post-tea.921382ad3ea8.1 -->
节点：`day1.post-tea.921382ad3ea8.1`

**出现条件：当日调茶评级为 A。**

**旁白**：第二壶淡了一点，香气仍不如爱音想的那样。她把杯子转了几圈。

<!-- node:day1.post-tea.92960c558335.1 -->
节点：`day1.post-tea.92960c558335.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“要是开了门，别人只来一次怎么办？”

<!-- node:day1.post-tea.e5d2e74e14b3.1 -->
节点：`day1.post-tea.e5d2e74e14b3.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“我明天还喝。”

<!-- node:day1.post-tea.93c2d8900f43.1 -->
节点：`day1.post-tea.93c2d8900f43.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“你就住这儿。”

<!-- node:day1.post-tea.4bfb28e8daa5.1 -->
节点：`day1.post-tea.4bfb28e8daa5.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希没接话，又喝了一口。

<!-- node:day1.post-tea.4b57c120e7b2.1 -->
节点：`day1.post-tea.4b57c120e7b2.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音慢慢将杯子放下，挪开身边的茶篓，让出半张凳子。

<!-- node:day1.post-tea.89b6eca2f41d.1 -->
节点：`day1.post-tea.89b6eca2f41d.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“那明天你少皱一点眉。”

<!-- node:day1.post-tea.6879cee705f5.1 -->
节点：`day1.post-tea.6879cee705f5.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希坐过去。爱音替她翻平卷起的袖口，指尖碰到里面的应急刀，停了一下，仍只把布边整理好。

<!-- node:day1.post-tea.ddc543183c11.1 -->
节点：`day1.post-tea.ddc543183c11.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“硌不硌？”

<!-- node:day1.post-tea.224472d521bc.1 -->
节点：`day1.post-tea.224472d521bc.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“习惯了。”

<!-- node:day1.post-tea.971b8e37de6c.1 -->
节点：`day1.post-tea.971b8e37de6c.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“晚上记得取下来。”

<!-- node:day1.post-tea.b4321b994b16.1 -->
节点：`day1.post-tea.b4321b994b16.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希嗯了一声。爱音将自己的杯子放到她手边，借看炉火的空隙，悄悄换走她那只杯沿有浅缺口的旧杯。

<!-- node:day1.post-tea.bef0a9d23671.1 -->
节点：`day1.post-tea.bef0a9d23671.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希回来，目光落在两个杯子上。她伸手，又换回来。

<!-- node:day1.post-tea.8b8a441e3b69.1 -->
节点：`day1.post-tea.8b8a441e3b69.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音碰了一下她的膝盖。

<!-- node:day1.post-tea.1f258e2edbe0.1 -->
节点：`day1.post-tea.1f258e2edbe0.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“我都看见了。”

<!-- node:day1.post-tea.63e159634517.1 -->
节点：`day1.post-tea.63e159634517.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“我也看见了。”

<!-- node:day1.post-tea.c11216555a31.1 -->
节点：`day1.post-tea.c11216555a31.1`

**出现条件：当日调茶评级为 A。**

**旁白**：檐边一滴雨落下。她们没再争谁用哪只杯子，靠着坐了一会儿。桌上那张纸慢慢干了，湿过的地方起了一点皱。

<!-- node:day1.post-tea.9a5b2ea94bcd.1 -->
节点：`day1.post-tea.9a5b2ea94bcd.1`

**出现条件：当日调茶评级为 B。**

**旁白**：一张湿了纸角的配方压在布上。女孩背着光坐着，字写得太满，挤过边线。

<!-- node:day1.post-tea.b66d95d4ed19.2 -->
节点：`day1.post-tea.b66d95d4ed19.2`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“这个名字不能配这么苦的茶。”

<!-- node:day1.post-tea.0fc066ce8bfa.1 -->
节点：`day1.post-tea.0fc066ce8bfa.1`

**出现条件：当日调茶评级为 B。**

**旁白**：立希端起杯子，再放下。下一次响起的声音已经换了位置，女孩坐得很近，膝盖轻轻碰着她。

<!-- node:day1.post-tea.89b6eca2f41d.2 -->
节点：`day1.post-tea.89b6eca2f41d.2`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“那明天你少皱一点眉。”

<!-- node:day1.post-tea.90589b4598a8.1 -->
节点：`day1.post-tea.90589b4598a8.1`

**出现条件：当日调茶评级为 B。**

**旁白**：手指替她翻平袖口。她想抬头看清脸，画面却停在两只被交换的杯子上。

#### 第五场 两次都没泡好的茶

时空：过去 · 茶馆灶间；在场来客：无（舞台只保留立希）。

<!-- node:day1.post-tea.c9a6d40e2dcd.1 -->
节点：`day1.post-tea.c9a6d40e2dcd.1`

**出现条件：当日调茶评级为 C。**

**旁白**：她的手压在杯沿，另一只手从旁边伸来，碰到她袖口里的刀，轻轻顿住。

<!-- node:day1.post-tea.8d1485825dba.1 -->
节点：`day1.post-tea.8d1485825dba.1`

**出现条件：当日调茶评级为 C。**

**旁白**：热气里有笑声。她知道自己当时坐得很近，近到挪开凳子会碰到对方。

<!-- node:day1.post-tea.dd28e0f1630e.1 -->
节点：`day1.post-tea.dd28e0f1630e.1`

**出现条件：当日调茶评级为 C。**

**旁白**：她抬起手，笑声就散了。

#### 第五场 两次都没泡好的茶

时空：当下 · 茶舍；在场来客：长崎素世。

<!-- node:day1.post-tea.4f811533295a.1 -->
节点：`day1.post-tea.4f811533295a.1`

**旁白**：素世还在炉边，杯盖歪着，水汽正从缝里往外跑。

<!-- node:day1.post-tea.8efbf4d23274.1 -->
节点：`day1.post-tea.8efbf4d23274.1`

**旁白**：立希将杯盖盖正，指尖在上面停了停。

<!-- node:day1.post-tea.25f5e5310729.1 -->
节点：`day1.post-tea.25f5e5310729.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“刚才……”

<!-- node:day1.post-tea.2584309d0308.1 -->
节点：`day1.post-tea.2584309d0308.1`

**旁白**：素世抬眼。

<!-- node:day1.post-tea.008d1abe660d.1 -->
节点：`day1.post-tea.008d1abe660d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“没什么。你的纸还没收。”

#### 第六场 能修的地方

时空：当下 · 茶馆前堂；在场来客：长崎素世。

<!-- node:day1.post-tea.05b96d17068d.1 -->
节点：`day1.post-tea.05b96d17068d.1`

**旁白**：素世取出细线，给一块边角松开的杯垫补针。她将线头绕在指上，两次便藏进织纹。

<!-- node:day1.post-tea.d59be1b0f8af.1 -->
节点：`day1.post-tea.d59be1b0f8af.1`

**旁白**：立希看着她的手。

<!-- node:day1.post-tea.06015a68adc6.1 -->
节点：`day1.post-tea.06015a68adc6.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“那本手账也是这样收线？”

<!-- node:day1.post-tea.c408e37e3a60.1 -->
节点：`day1.post-tea.c408e37e3a60.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“里面还有一层。我原先想做厚一些，她说放怀里不方便。”

<!-- node:day1.post-tea.1ba7725c43b4.1 -->
节点：`day1.post-tea.1ba7725c43b4.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“她叫什么？”

<!-- node:day1.post-tea.76f0d2f71cec.1 -->
节点：`day1.post-tea.76f0d2f71cec.1`

**旁白**：素世把线拉紧。

<!-- node:day1.post-tea.92051fc27e81.1 -->
节点：`day1.post-tea.92051fc27e81.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“千早爱音。”

<!-- node:day1.post-tea.884aa9c4266e.1 -->
节点：`day1.post-tea.884aa9c4266e.1`

**旁白**：屋里只剩细线滑过布面的声音。

<!-- node:day1.post-tea.cb29e1e73750.1 -->
节点：`day1.post-tea.cb29e1e73750.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“你认识她？”

<!-- node:day1.post-tea.4ffa1790ab63.1 -->
节点：`day1.post-tea.4ffa1790ab63.1`

**旁白**：立希的目光越过素世，落到桌对面。

<!-- node:day1.post-tea.8905aca9bef5.1 -->
节点：`day1.post-tea.8905aca9bef5.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“我想认识。”

<!-- node:day1.post-tea.ddfc43216226.1 -->
节点：`day1.post-tea.ddfc43216226.1`

**旁白**：素世将针放平，没有去追这句话。

<!-- node:day1.post-tea.02445f9d9538.1 -->
节点：`day1.post-tea.02445f9d9538.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“她来院里修过几次。总说自己的那一位不爱说话，又总说她很可靠。说得太多了，后来连不认识的人也会问。”

<!-- node:day1.post-tea.a73f6549595c.1 -->
节点：`day1.post-tea.a73f6549595c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“那一位？”

<!-- node:day1.post-tea.2c6b4eb2271d.1 -->
节点：`day1.post-tea.2c6b4eb2271d.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“护卫。她喜欢的人。”

<!-- node:day1.post-tea.d7d594ed44a1.1 -->
节点：`day1.post-tea.d7d594ed44a1.1`

**旁白**：立希取杯子的手停在半空。

<!-- node:day1.post-tea.907c4e75ffa5.1 -->
节点：`day1.post-tea.907c4e75ffa5.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“我没见过。她来的时候，都是自己来。”

<!-- node:day1.post-tea.5d5eb080e2e6.1 -->
节点：`day1.post-tea.5d5eb080e2e6.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“手账现在在哪？”

<!-- node:day1.post-tea.757bf40511d4.1 -->
节点：`day1.post-tea.757bf40511d4.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“不知道。边料是以前换下来的，我留着试线。她后来没有再送来。”

<!-- node:day1.post-tea.2a03c3d7c39a.1 -->
节点：`day1.post-tea.2a03c3d7c39a.1`

**旁白**：素世摸了摸缝好的杯垫。

<!-- node:day1.post-tea.dfefeed89437.1 -->
节点：`day1.post-tea.dfefeed89437.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“我明天能再来吗？”

<!-- node:day1.post-tea.cc8cf8612838.1 -->
节点：`day1.post-tea.cc8cf8612838.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你要喝茶就来。”

<!-- node:day1.post-tea.119fadebf637.1 -->
节点：`day1.post-tea.119fadebf637.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“那我带一块新的。这个……太旧了。”

<!-- node:day1.post-tea.ba05dadca1e6.1 -->
节点：`day1.post-tea.ba05dadca1e6.1`

**旁白**：她说完，没把旧杯垫丢掉，叠好收进包里。

### 第一日 杯沿留着一点甜 · 来客离店

序列：`day1.departure`

#### 第七场 她走后还热着

时空：当下 · 入夜 · 茶馆门前；在场来客：长崎素世。

<!-- node:day1.departure.01daf32a9cae.1 -->
节点：`day1.departure.01daf32a9cae.1`

**旁白**：素世把茶钱放在桌上干燥的一角。立希找零时，她伸手进布包，指尖碰了碰里面的东西，最后只取出小剪刀。

<!-- node:day1.departure.926ef4f6c480.1 -->
节点：`day1.departure.926ef4f6c480.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“明天还要用。”

<!-- node:day1.departure.c08588345b93.1 -->
节点：`day1.departure.c08588345b93.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“知道。”

<!-- node:day1.departure.2407953950d2.1 -->
节点：`day1.departure.2407953950d2.1`

**旁白**：风掀起纸页，立希伸手替她挡住。山路下方扫过一束巡查光，掠过树梢，又往别处去了。

<!-- node:day1.departure.c2f812237114.1 -->
节点：`day1.departure.c2f812237114.1`

**旁白**：素世站在台阶下，等那束光移远，才抱紧纸包往前走。

<!-- node:day1.departure.39dd0ae9dcd4.1 -->
节点：`day1.departure.39dd0ae9dcd4.1`

**旁白**：立希的手已经摸到灯罩。素世在路口停了一次，她压低罩沿，让灯还照得见门前那段不平的路。

<!-- node:day1.departure.13f0c1c665a9.1 -->
节点：`day1.departure.13f0c1c665a9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“往左一点。那边有坑。”

<!-- node:day1.departure.bac19bbcb5b3.1 -->
节点：`day1.departure.bac19bbcb5b3.1`

**旁白**：素世回头，轻轻应了。

### 第一日 杯沿留着一点甜 · 写手账前

序列：`day1.before-journal`

#### 第八场 两个人写过的位置

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:day1.before-journal.d8a636a7a112.1 -->
节点：`day1.before-journal.d8a636a7a112.1`

**旁白**：新册子只有几页。立希写下素世的名字，将听来的事另起一段。写到千早爱音时，她握笔太用力，纸背透出一个小点。

<!-- node:day1.before-journal.d03da4cd1cc2.1 -->
节点：`day1.before-journal.d03da4cd1cc2.1`

**旁白**：手账提示，今天有哪些事是你亲眼看见的？哪些只是熟悉？

### 第一日 杯沿留着一点甜 · 写手账后

序列：`day1.after-journal`

#### 今日手记

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:day1.after-journal.424970f02313.1 -->
节点：`day1.after-journal.424970f02313.1`

**旁白**：立希搁下笔，打开茶柜。浅色压痕边缘留着一点墨，像擦不尽的字，又像纸上脱落的纤维。

<!-- node:day1.after-journal.8f716a323eca.1 -->
节点：`day1.after-journal.8f716a323eca.1`

**旁白**：她挪近灯，辨出白茶和桂花几笔，其余仍模糊。她把今天用过的配方抄在新纸上放进去，没有盖住旁边的旧痕。

<!-- node:day1.after-journal.2237fd0a098f.1 -->
节点：`day1.after-journal.2237fd0a098f.1`

**旁白**：睡前，她又看了那只多出来的杯子。

<!-- node:day1.after-journal.7850ab9ad8a1.1 -->
节点：`day1.after-journal.7850ab9ad8a1.1`

**出现条件：在 `prologue.cup` 选择 `a`。**

**旁白**：她从架上拿下来，擦掉杯底一点灰，放在桌角。

<!-- node:day1.after-journal.2c2f36d11211.1 -->
节点：`day1.after-journal.2c2f36d11211.1`

**出现条件：在 `prologue.cup` 选择 `b`。**

**旁白**：她翻过杯子，擦干布上留下的水印，仍放在原处。

<!-- node:day1.after-journal.9ae22d5211d7.1 -->
节点：`day1.after-journal.9ae22d5211d7.1`

**旁白**：她只给自己倒了水。

<!-- node:day1.after-journal.87bc1e34c3a5.1 -->
节点：`day1.after-journal.87bc1e34c3a5.1`

**旁白**：合眼时，像有人勾住她的衣袖，睡着也没松。她翻身放轻了动作，醒来摸到的却只有枕角。

<!-- node:day1.after-journal.065b0b760cd1.1 -->
节点：`day1.after-journal.065b0b760cd1.1`

**旁白**：窗外的雨停了。

### 第二日 没有签收的回信 · 开场（第一日含序章）

序列：`day2.opening`

#### 第一场 杯垫做歪了

时空：当下 · 第二日傍晚 · 前堂；在场来客：长崎素世。

<!-- node:day2.opening.32b44846d354.1 -->
节点：`day2.opening.32b44846d354.1`

**旁白**：素世把新杯垫摆在桌上，一侧换过线色。立希端水过来，低头看了两眼。

<!-- node:day2.opening.ffa055300908.1 -->
节点：`day2.opening.ffa055300908.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“这边长。”

<!-- node:day2.opening.32e4d811b5e7.1 -->
节点：`day2.opening.32e4d811b5e7.1`

**旁白**：素世立刻伸手，想把杯垫收回去。

<!-- node:day2.opening.742c6580070f.1 -->
节点：`day2.opening.742c6580070f.1`

**旁白**：立希已经把杯子放了上去。

<!-- node:day2.opening.be4f1744e938.1 -->
节点：`day2.opening.be4f1744e938.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“杯子放得稳，水也没漏。”

<!-- node:day2.opening.c6b642e45045.1 -->
节点：`day2.opening.c6b642e45045.1`

**旁白**：素世的手停在杯旁，慢慢收回膝上。

<!-- node:day2.opening.827c1aa67096.1 -->
节点：`day2.opening.827c1aa67096.1`

**出现条件：状态 `day1_preservation` = `variants`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“用了两种剩线。原先该拆掉一种。”

<!-- node:day2.opening.ec25c388ca50.1 -->
节点：`day2.opening.ec25c388ca50.1`

**出现条件：状态 `day1_preservation` = `variants`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“拆了今天还能送来？”

<!-- node:day2.opening.b26eb46fd43b.1 -->
节点：`day2.opening.b26eb46fd43b.1`

**出现条件：状态 `day1_preservation` = `variants`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“那要明天。”

<!-- node:day2.opening.821c2b61104e.1 -->
节点：`day2.opening.821c2b61104e.1`

**出现条件：状态 `day1_preservation` = `variants`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“今天也能用。”

<!-- node:day2.opening.3334be4557dc.1 -->
节点：`day2.opening.3334be4557dc.1`

**出现条件：状态 `day1_preservation` = `consent`。**

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“你愿意收吗？不合适，我带回去改。”

<!-- node:day2.opening.370f64403a03.1 -->
节点：`day2.opening.370f64403a03.1`

**出现条件：状态 `day1_preservation` = `consent`。**

**旁白**：立希把杯子朝自己拉近一点，杯底仍稳稳压在垫上。

<!-- node:day2.opening.e4a9eade1b06.1 -->
节点：`day2.opening.e4a9eade1b06.1`

**出现条件：状态 `day1_preservation` = `consent`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“已经用了。”

<!-- node:day2.opening.8adf4d429446.1 -->
节点：`day2.opening.8adf4d429446.1`

**出现条件：状态 `day1_preservation` = `consent`。**

**旁白**：素世看着她，嘴角动了一下，又低头拨了拨线头。

<!-- node:day2.opening.3695a1c47fcf.1 -->
节点：`day2.opening.3695a1c47fcf.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“今天坐哪边？”

<!-- node:day2.opening.abf098a0bf9e.1 -->
节点：`day2.opening.abf098a0bf9e.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“窗边。纸已经收好了。”

<!-- node:day2.opening.414ed89be681.1 -->
节点：`day2.opening.414ed89be681.1`

**旁白**：她坐到侧桌，取出线卷。立希擦干主桌，山下传来暮鼓的第一段提示音。

#### 第二场 收件人不在

时空：当下 · 第二日傍晚 · 前堂；在场来客：长崎素世。

<!-- node:day2.opening.564b50bbb223.1 -->
节点：`day2.opening.564b50bbb223.1`

**旁白**：门推开一条缝，防水箱先卡进门框。

#### 第二场 收件人不在

时空：当下 · 第二日傍晚 · 前堂；在场来客：乐奈。

<!-- node:day2.opening.50932a40babc.1 -->
节点：`day2.opening.50932a40babc.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“让一下……不用，我自己能。”

<!-- node:day2.opening.4cfb6089ec5c.1 -->
节点：`day2.opening.4cfb6089ec5c.1`

**旁白**：乐奈侧身把箱子搬进来，义足磕了一声。雨衣底下路线纹身一闪，她按住衣角，关掉显示。

<!-- node:day2.opening.b3115d6abf3b.1 -->
节点：`day2.opening.b3115d6abf3b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“有凳子。”

<!-- node:day2.opening.6f63b93b0ae0.1 -->
节点：`day2.opening.6f63b93b0ae0.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我不坐。千早爱音在吗？”

<!-- node:day2.opening.ca26ce510660.1 -->
节点：`day2.opening.ca26ce510660.1`

**旁白**：立希手里的布停在杯沿。

<!-- node:day2.opening.e28412374351.1 -->
节点：`day2.opening.e28412374351.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“送件给她。要她亲收。”

<!-- node:day2.opening.2c2d85fea9e0.1 -->
节点：`day2.opening.2c2d85fea9e0.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“她不在。”

<!-- node:day2.opening.fe2d9ff5e972.1 -->
节点：`day2.opening.fe2d9ff5e972.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“什么时候回来？”

<!-- node:day2.opening.66d3a151e070.1 -->
节点：`day2.opening.66d3a151e070.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“不知道。”

<!-- node:day2.opening.fd794b74eb79.1 -->
节点：`day2.opening.fd794b74eb79.1`

**旁白**：乐奈看向后室，又看了看桌上的第二只杯子。

<!-- node:day2.opening.03555aa88e1c.1 -->
节点：`day2.opening.03555aa88e1c.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我上次来，这儿不是你。”

<!-- node:day2.opening.5e813b240451.1 -->
节点：`day2.opening.5e813b240451.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我也在找她。”

<!-- node:day2.opening.90aa1710d45f.1 -->
节点：`day2.opening.90aa1710d45f.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“那你帮我带句话。神行客驿的乐奈来过，旧件没退。她听得懂。”

<!-- node:day2.opening.7a5a548ebaa3.1 -->
节点：`day2.opening.7a5a548ebaa3.1`

**旁白**：立希没有答话。乐奈扣着箱带，指节一点点发白。

<!-- node:day2.opening.4a67251595ff.1 -->
节点：`day2.opening.4a67251595ff.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我绕了好几条路。连一句话也带不到？”

<!-- node:day2.opening.667acde5bce7.1 -->
节点：`day2.opening.667acde5bce7.1`

**旁白**：立希把正对门的椅子挪开，露出靠墙的位置，脚边恰好放得下一只箱子。

<!-- node:day2.opening.ff18ffa7c554.1 -->
节点：`day2.opening.ff18ffa7c554.1`

**旁白**：乐奈看着椅子，剩下的话停在嘴边。

<!-- node:day2.opening.74e6762e6cd6.1 -->
节点：`day2.opening.74e6762e6cd6.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“你叫什么？”

<!-- node:day2.opening.8d15b883671a.1 -->
节点：`day2.opening.8d15b883671a.1`

**旁白**：立希下意识摸向外衣内签，指腹压住那行字。

<!-- node:day2.opening.cbbe0cef1313.1 -->
节点：`day2.opening.cbbe0cef1313.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“椎名立希。”

<!-- node:day2.opening.df9a2f4c5a15.1 -->
节点：`day2.opening.df9a2f4c5a15.1`

**旁白**：乐奈张了张嘴，声音比刚才轻得多。

<!-- node:day2.opening.9532eb73ed3c.1 -->
节点：`day2.opening.9532eb73ed3c.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“你再说一次。”

<!-- node:day2.opening.6b9740888296.1 -->
节点：`day2.opening.6b9740888296.1`

**旁白**：立希念完，又补一句。

<!-- node:day2.opening.547b3c156b87.1 -->
节点：`day2.opening.547b3c156b87.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“名字还记得。别的……不大清楚。”

<!-- node:day2.opening.b37f7d0a66e6.1 -->
节点：`day2.opening.b37f7d0a66e6.1`

**旁白**：乐奈坐下，把箱子抱在膝上，双臂仍扣得很紧。

### 第二日 没有签收的回信 · 观察旧物

序列：`day2.observation`

#### 第三场 哪一回走过这里

时空：当下 · 茶馆桌边；在场来客：乐奈。

<!-- node:day2.observation.6f92554e43e2.1 -->
节点：`day2.observation.6f92554e43e2.1`

**旁白**：观察箱扣。

<!-- node:day2.observation.371e80cf3875.1 -->
节点：`day2.observation.371e80cf3875.1`

**旁白**：铜扣磨得发亮，内侧缝着旧结。线色褪了，结却收得牢，翻过来还能看见针脚。

<!-- node:day2.observation.cd5c1dcc78f2.1 -->
节点：`day2.observation.cd5c1dcc78f2.1`

**旁白**：观察义足。

<!-- node:day2.observation.e79ffb3cd14a.1 -->
节点：`day2.observation.e79ffb3cd14a.1`

**旁白**：义足膝侧的固定件磨损得厉害。乐奈将重量挪到另一条腿，发现立希在看，立即拉平裤边。

<!-- node:day2.observation.a7aa732c6003.1 -->
节点：`day2.observation.a7aa732c6003.1`

**旁白**：观察纸件。

<!-- node:day2.observation.211ebf028c5d.1 -->
节点：`day2.observation.211ebf028c5d.1`

**旁白**：新信与旧家书副本分放在箱子两层。副本夹着未来展陈的送达说明，私人姓名被归入无从核验的一栏。

### 第二日 没有签收的回信 · 桌边交谈

序列：`day2.conversation`

#### 桌边交谈

时空：当下 · 茶舍；在场来客：乐奈。

<!-- node:day2.conversation.b68a50b129ae.1 -->
节点：`day2.conversation.b68a50b129ae.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“这份也要送？”

<!-- node:day2.conversation.d954b20ede84.1 -->
节点：`day2.conversation.d954b20ede84.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“有人托我带出体验馆。长安陷落的家书，写的人等不到回信，后来讲解只剩秩序恢复了。”

<!-- node:day2.conversation.5c510fba029a.1 -->
节点：`day2.conversation.5c510fba029a.1`

**旁白**：她把纸按平。

<!-- node:day2.conversation.c3c2602c23a2.1 -->
节点：`day2.conversation.c3c2602c23a2.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“先放这边。别跟我的混在一起。”

<!-- node:day2.conversation.77e664eeef39.1 -->
节点：`day2.conversation.77e664eeef39.1`

**旁白**：乐奈从雨衣里抽出路线纸，摊到主桌。立希的目光停在一个被涂黑的路口。

<!-- node:day2.conversation.58bd144f4449.1 -->
节点：`day2.conversation.58bd144f4449.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“这个口不能走。往下有维护槽。”

<!-- node:day2.conversation.7ff7ba0259b9.1 -->
节点：`day2.conversation.7ff7ba0259b9.1`

**旁白**：乐奈抬眼。

<!-- node:day2.conversation.828068370957.1 -->
节点：`day2.conversation.828068370957.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“我说错了？”

<!-- node:day2.conversation.7bccdfc8674e.1 -->
节点：`day2.conversation.7bccdfc8674e.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“后来能走。最早那次还是排水渠，槽顶都没装好。”

<!-- node:day2.conversation.d4b5113bf0a2.1 -->
节点：`day2.conversation.d4b5113bf0a2.1`

**旁白**：她用手指分出两条线。

<!-- node:day2.conversation.56b0ff208044.1 -->
节点：`day2.conversation.56b0ff208044.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“最早从城里出来那一段，我只听她提过。这张是后来的。你们又被追，我领的路。”

<!-- node:day2.conversation.2c63a061952f.1 -->
节点：`day2.conversation.2c63a061952f.1`

**旁白**：立希盯着纸，指尖在岔口停住。

<!-- node:day2.conversation.c9edd1013b56.1 -->
节点：`day2.conversation.c9edd1013b56.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“怎么会找你？”

<!-- node:day2.conversation.2a07e5148a39.1 -->
节点：`day2.conversation.2a07e5148a39.1`

**旁白**：乐奈把内层的小结取出来，线从箱扣上绕了几圈才解开。

<!-- node:day2.conversation.c778b0ab2a98.1 -->
节点：`day2.conversation.c778b0ab2a98.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“我娘见过常辉带人走。后来她们上门，说要替她治。治完她不认识路，半夜总往外走。”

<!-- node:day2.conversation.8e2044bb9228.1 -->
节点：`day2.conversation.8e2044bb9228.1`

**旁白**：乐奈低头理护身结的流苏，越理越乱，索性停下。

<!-- node:day2.conversation.cad171565653.1 -->
节点：`day2.conversation.cad171565653.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“我带她跑。碰见你们时，她连冷不冷都说不清。爱音让她坐下，一样一样试。后来她能睡整晚了。”

<!-- node:day2.conversation.6fb99be8bc57.1 -->
节点：`day2.conversation.6fb99be8bc57.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“她记起来了？”

<!-- node:day2.conversation.13b72dd5eb1e.1 -->
节点：`day2.conversation.13b72dd5eb1e.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“没有。”

<!-- node:day2.conversation.0d523ec5c077.1 -->
节点：`day2.conversation.0d523ec5c077.1`

**旁白**：她回答得很快，随后放慢。

<!-- node:day2.conversation.00efbbd0ef8f.1 -->
节点：`day2.conversation.00efbbd0ef8f.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“有些事，讲给她听也像别人的。现在她还能缝东西。这结她做了三次，才收稳。”

<!-- node:day2.conversation.05a60deca6da.1 -->
节点：`day2.conversation.05a60deca6da.1`

**旁白**：立希没有伸手去接。

<!-- node:day2.conversation.30234ff68eb9.1 -->
节点：`day2.conversation.30234ff68eb9.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“后来那条路我熟。你们要走，我就带。”

<!-- node:day2.conversation.983b7df29394.1 -->
节点：`day2.conversation.983b7df29394.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“那么多路，你肯领人走，已经不容易。”

<!-- node:day2.conversation.767462c96f29.1 -->
节点：`day2.conversation.767462c96f29.1`

**旁白**：乐奈攥住箱带，耳根一点点红了。

<!-- node:day2.conversation.b2d682d38819.1 -->
节点：`day2.conversation.b2d682d38819.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“那晚塌了两处。我先过去看过。”

<!-- node:day2.conversation.74014b28d126.1 -->
节点：`day2.conversation.74014b28d126.1`

**旁白**：她说完又低头，小声补了一句。

<!-- node:day2.conversation.c9db947e9c36.1 -->
节点：`day2.conversation.c9db947e9c36.1`

【Live2D｜目标：乐奈 `eri`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**乐奈**：“所以才敢带你们。”

### 第二日 没有签收的回信 · 调茶前

序列：`day2.pre-brew`

#### 第四场 先喝一点再拆箱

时空：当下 · 灶间与桌边；在场来客：乐奈。

<!-- node:day2.pre-brew.6c58f37003a5.1 -->
节点：`day2.pre-brew.6c58f37003a5.1`

**旁白**：立希看了一眼乐奈压在箱子下面的腿。

<!-- node:day2.pre-brew.eb3546f172cc.1 -->
节点：`day2.pre-brew.eb3546f172cc.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“先把箱子放下。腿压麻了。”

<!-- node:day2.pre-brew.51464eda8831.1 -->
节点：`day2.pre-brew.51464eda8831.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我待会儿就走。”

<!-- node:day2.pre-brew.e518be259e4b.1 -->
节点：`day2.pre-brew.e518be259e4b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“喝完再走。想喝什么味？”

<!-- node:day2.pre-brew.efae2d5185b8.1 -->
节点：`day2.pre-brew.efae2d5185b8.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“甜一点。”

<!-- node:day2.pre-brew.7876f371ca45.1 -->
节点：`day2.pre-brew.7876f371ca45.1`

**旁白**：乐奈望了眼灶台，话出口又想收回。

<!-- node:day2.pre-brew.c74dc2aa8572.1 -->
节点：`day2.pre-brew.c74dc2aa8572.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“随便也行。”

<!-- node:day2.pre-brew.3b98c69c7d5e.1 -->
节点：`day2.pre-brew.3b98c69c7d5e.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“就照你刚才说的。”

<!-- node:day2.pre-brew.96b2592e9ea6.1 -->
节点：`day2.pre-brew.96b2592e9ea6.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“……甜一点。别太烫。”

<!-- node:day2.pre-brew.3f8b4641bcfa.1 -->
节点：`day2.pre-brew.3f8b4641bcfa.1`

**旁白**：立希将蜂蜜罐推到她能看见的地方。乐奈看了一眼，轻轻点头。

### 第二日 没有签收的回信 · 茶后与回忆

序列：`day2.post-tea`

#### 茶后的回应

时空：当下 · 茶舍；在场来客：乐奈。

<!-- node:day2.post-tea.12342979a9c2.1 -->
节点：`day2.post-tea.12342979a9c2.1`

**出现条件：当日调茶评级为 A。**

**旁白**：乐奈喝了第一口，肩膀靠向椅背。她终于放下箱子，衣服上留了两道抱出来的褶。

<!-- node:day2.post-tea.ed1265696142.1 -->
节点：`day2.post-tea.ed1265696142.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我以前怕见她。路上想好一堆话，到了门口，嘴里就只剩一句签哪儿。”

<!-- node:day2.post-tea.c5cd781f1663.1 -->
节点：`day2.post-tea.c5cd781f1663.1`

**出现条件：当日调茶评级为 A。**

**旁白**：她笑了一下，又低头看杯。

<!-- node:day2.post-tea.9fa421f7c226.1 -->
节点：`day2.post-tea.9fa421f7c226.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“这次写在信里。纸不会催我。”

<!-- node:day2.post-tea.bd487465d57b.1 -->
节点：`day2.post-tea.bd487465d57b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“信？”

<!-- node:day2.post-tea.4d4e852c6a74.1 -->
节点：`day2.post-tea.4d4e852c6a74.1`

**出现条件：当日调茶评级为 A。**

**旁白**：乐奈点头。她用拇指盖住信封上自己的名字。

<!-- node:day2.post-tea.d988042d9ae0.1 -->
节点：`day2.post-tea.d988042d9ae0.1`

**出现条件：当日调茶评级为 B。**

**旁白**：乐奈捧着茶，箱子挪到了腿边，手还搭在扣上。

<!-- node:day2.post-tea.a072020ec76f.1 -->
节点：`day2.post-tea.a072020ec76f.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我娘说，结得亲手交。她来不了，托我道谢。”

<!-- node:day2.post-tea.f083cdd90825.1 -->
节点：`day2.post-tea.f083cdd90825.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“还有你的话？”

<!-- node:day2.post-tea.f0f5d26deebd.1 -->
节点：`day2.post-tea.f0f5d26deebd.1`

**出现条件：当日调茶评级为 B。**

**旁白**：乐奈看她一眼，很快移开。

<!-- node:day2.post-tea.173563e564e5.1 -->
节点：`day2.post-tea.173563e564e5.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“都写在里面了。你别拆。”

<!-- node:day2.post-tea.55cce56d7720.1 -->
节点：`day2.post-tea.55cce56d7720.1`

**出现条件：当日调茶评级为 B。**

**旁白**：立希点头。指尖碰上湿冷的杯柄，耳边忽然压过一阵雨声。

<!-- node:day2.post-tea.68283ccf7a4f.1 -->
节点：`day2.post-tea.68283ccf7a4f.1`

**出现条件：当日调茶评级为 C。**

**旁白**：乐奈喝了一口，喉间顿住，仍要再端。立希伸手指了指桌面。

<!-- node:day2.post-tea.2b6d415deb28.1 -->
节点：`day2.post-tea.2b6d415deb28.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“可以放着。”

<!-- node:day2.post-tea.859b58cc201f.1 -->
节点：`day2.post-tea.859b58cc201f.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“你做都做了。”

<!-- node:day2.post-tea.dd7bde4ab8de.1 -->
节点：`day2.post-tea.dd7bde4ab8de.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“你勉强喝，我也不知道哪里泡坏了。”

<!-- node:day2.post-tea.d94130f71f8d.1 -->
节点：`day2.post-tea.d94130f71f8d.1`

**出现条件：当日调茶评级为 C。**

**旁白**：乐奈迟疑着放下杯子。

<!-- node:day2.post-tea.0886166dcd91.1 -->
节点：`day2.post-tea.0886166dcd91.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“味儿太重了。我现在嘴里都是它。”

<!-- node:day2.post-tea.3d17278a6ca9.1 -->
节点：`day2.post-tea.3d17278a6ca9.1`

**出现条件：当日调茶评级为 C。**

**旁白**：立希添来温水。乐奈小口喝着，终于把那杯茶放远了些。

<!-- node:day2.post-tea.0aae2eb26b4e.1 -->
节点：`day2.post-tea.0aae2eb26b4e.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“信是我自己想送。她没让我替她办这个。”

<!-- node:day2.post-tea.ca0636b4ae9f.1 -->
节点：`day2.post-tea.ca0636b4ae9f.1`

**出现条件：当日调茶评级为 C。**

**旁白**：雨沿她的衣角落进接水碗，声音一点点连成另一场雨。

#### 第五场 窄檐下不用报时

时空：过去 · 西市至城南旧路；在场来客：千早爱音。

<!-- node:day2.post-tea.ca8055f8b505.1 -->
节点：`day2.post-tea.ca8055f8b505.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**旁白**：雨把关门的木板冲得发亮。立希贴墙前行，回头数了一遍爱音的脚步。远处坊门的灯正一圈圈熄灭。

<!-- node:day2.post-tea.db39a95e731e.1 -->
节点：`day2.post-tea.db39a95e731e.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“还剩半刻。到前面能换路。”

<!-- node:day2.post-tea.0386e023c637.1 -->
节点：`day2.post-tea.0386e023c637.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“你刚才说还有一刻。”

<!-- node:day2.post-tea.db44cc9ef80e.1 -->
节点：`day2.post-tea.db44cc9ef80e.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“走了。”

<!-- node:day2.post-tea.586aa36ebd35.1 -->
节点：`day2.post-tea.586aa36ebd35.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音停在窄檐下，把包从肩上卸下来，故意让扣带缠在一起。

<!-- node:day2.post-tea.7a3abc764659.1 -->
节点：`day2.post-tea.7a3abc764659.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“等一下，茶都要湿了。”

<!-- node:day2.post-tea.71bd368fc46e.1 -->
节点：`day2.post-tea.71bd368fc46e.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希过来解扣，试了一次没解开。爱音看见她手背的汗，把包往檐里挪。

<!-- node:day2.post-tea.5aeb510edddc.1 -->
节点：`day2.post-tea.5aeb510edddc.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“先放这儿。你坐下。”

<!-- node:day2.post-tea.b408805769be.1 -->
节点：`day2.post-tea.b408805769be.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“这儿挡不住。”

<!-- node:day2.post-tea.506a60f195a9.1 -->
节点：`day2.post-tea.506a60f195a9.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“你站着也挡不住。”

<!-- node:day2.post-tea.3e55dfd24676.1 -->
节点：`day2.post-tea.3e55dfd24676.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音从包里抽出干布，塞进立希掌心。立希仍想把她护进檐下，脚一动，身子却晃了。

<!-- node:day2.post-tea.d8eff391966f.1 -->
节点：`day2.post-tea.d8eff391966f.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音一把扶住她，脸上的笑收了。

<!-- node:day2.post-tea.ac1fd0949bf9.1 -->
节点：`day2.post-tea.ac1fd0949bf9.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“什么时候开始的？”

<!-- node:day2.post-tea.1e9d91183d1d.1 -->
节点：`day2.post-tea.1e9d91183d1d.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“过西市之前。”

<!-- node:day2.post-tea.576a77bef000.1 -->
节点：`day2.post-tea.576a77bef000.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“过西市之前？你刚才还说没事。”

<!-- node:day2.post-tea.c9e33dd2bd1f.1 -->
节点：`day2.post-tea.c9e33dd2bd1f.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“能走。”

<!-- node:day2.post-tea.3f7fe8af31e0.1 -->
节点：`day2.post-tea.3f7fe8af31e0.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音替她擦去额前的汗，把水壶塞进她手里。

<!-- node:day2.post-tea.cfdb4742ce25.1 -->
节点：`day2.post-tea.cfdb4742ce25.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**千早爱音**：“喝。我替你看着。”

<!-- node:day2.post-tea.ede0c7109289.1 -->
节点：`day2.post-tea.ede0c7109289.1`

**出现条件：当日调茶评级为 A。**

**旁白**：坊门提示声响起，爱音肩膀一缩，攥紧立希的袖子。立希抬头看她，等她自己松开。爱音放了手，仍望向巷口。

<!-- node:day2.post-tea.eb728e40be2b.1 -->
节点：`day2.post-tea.eb728e40be2b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**千早爱音**：“水都往那边流。那条巷子低，外面有人走过，雨也没把脚印全冲掉。”

<!-- node:day2.post-tea.5eed7e71ed4b.1 -->
节点：`day2.post-tea.5eed7e71ed4b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“通维护口。再过去就要绕南边。”

<!-- node:day2.post-tea.be0eab6f2f90.1 -->
节点：`day2.post-tea.be0eab6f2f90.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“好。我们绕。”

<!-- node:day2.post-tea.0b173b00e6d5.1 -->
节点：`day2.post-tea.0b173b00e6d5.1`

**出现条件：当日调茶评级为 A。**

**旁白**：她将水壶接回，给自己留下一口。

<!-- node:day2.post-tea.816eaf348473.1 -->
节点：`day2.post-tea.816eaf348473.1`

**出现条件：当日调茶评级为 A。**

**旁白**：屋檐窄，两人的膝盖碰在一起。立希盯着前方，爱音却用手指量起门板后那块干地。

<!-- node:day2.post-tea.2d72bd1d6640.1 -->
节点：`day2.post-tea.2d72bd1d6640.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你找什么？”

<!-- node:day2.post-tea.843993cea05b.1 -->
节点：`day2.post-tea.843993cea05b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“桌子摆这儿，客人能听雨，也不会淋湿。”

<!-- node:day2.post-tea.88022b5db1bd.1 -->
节点：`day2.post-tea.88022b5db1bd.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“这家有人。”

<!-- node:day2.post-tea.5b24fa5930bb.1 -->
节点：`day2.post-tea.5b24fa5930bb.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“我知道。我说以后。”

<!-- node:day2.post-tea.dcd29044d60a.1 -->
节点：`day2.post-tea.dcd29044d60a.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希低头看水壶上湿透的绳结，手指拧了一下。

<!-- node:day2.post-tea.c20c712c9c9a.1 -->
节点：`day2.post-tea.c20c712c9c9a.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“你总这么看门外，会不会累？”

<!-- node:day2.post-tea.19aff51d57cf.1 -->
节点：`day2.post-tea.19aff51d57cf.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“睡着再说。”

<!-- node:day2.post-tea.83a0acc7f426.1 -->
节点：`day2.post-tea.83a0acc7f426.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“那我给你留个背靠墙的位置。炉子近一点，省得你总喝凉茶。”

<!-- node:day2.post-tea.16e47f4ba572.1 -->
节点：`day2.post-tea.16e47f4ba572.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希抬眼。爱音迎着她的目光，声音轻了些。

<!-- node:day2.post-tea.0b756fa3eca8.1 -->
节点：`day2.post-tea.0b756fa3eca8.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“你愿意一起吗？”

<!-- node:day2.post-tea.c1e9d09ee8a4.1 -->
节点：`day2.post-tea.c1e9d09ee8a4.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我会护送你到……”

<!-- node:day2.post-tea.13a2eea8bdb9.1 -->
节点：`day2.post-tea.13a2eea8bdb9.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音伸到一半的手停住，慢慢收回膝上。

<!-- node:day2.post-tea.60e2618441b3.1 -->
节点：`day2.post-tea.60e2618441b3.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“我问的是你愿不愿意。”

<!-- node:day2.post-tea.2d7031200300.1 -->
节点：`day2.post-tea.2d7031200300.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希张了口，雨声落在两人之间。她握着水壶，指节松开，又收紧。

<!-- node:day2.post-tea.7f9758145c31.1 -->
节点：`day2.post-tea.7f9758145c31.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我护你，不再是因为命令。”

<!-- node:day2.post-tea.77b0f0029d04.1 -->
节点：`day2.post-tea.77b0f0029d04.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音眼里先亮了一下，接着仍看着她，等她把话说完似的。

<!-- node:day2.post-tea.effd1b734b69.1 -->
节点：`day2.post-tea.effd1b734b69.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“那以后我问你茶好不好，你得说真话。”

<!-- node:day2.post-tea.87ea3b560fd7.1 -->
节点：`day2.post-tea.87ea3b560fd7.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你会听？”

<!-- node:day2.post-tea.cdd0c436596b.1 -->
节点：`day2.post-tea.cdd0c436596b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“听。听完再泡一遍。”

<!-- node:day2.post-tea.1a25e813f29f.1 -->
节点：`day2.post-tea.1a25e813f29f.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希笑了一下。爱音立刻靠过去，肩贴着她。过了片刻，她坐直，伸手试立希额头的温度。

<!-- node:day2.post-tea.b8d6019b67b7.1 -->
节点：`day2.post-tea.b8d6019b67b7.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“还烫着。别想拿一句好听的蒙混过去。”

<!-- node:day2.post-tea.a908f5e0ac7a.1 -->
节点：`day2.post-tea.a908f5e0ac7a.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音重新拧布。立希看她一眼，留在檐下没有起身。

#### 第五场 窄檐下不用报时

时空：过去 · 子午道旧支线；在场来客：乐奈。

<!-- node:day2.post-tea.b3e0e3c27db4.1 -->
节点：`day2.post-tea.b3e0e3c27db4.1`

**出现条件：当日调茶评级为 A。**

**旁白**：另一场雨夜的记忆。

<!-- node:day2.post-tea.a2a2e6f2a183.1 -->
节点：`day2.post-tea.a2a2e6f2a183.1`

**出现条件：当日调茶评级为 A。**

**旁白**：维护槽边，乐奈压低路线纹身的光，先用脚尖试了试松动的盖板。

<!-- node:day2.post-tea.f495ad171bfc.1 -->
节点：`day2.post-tea.f495ad171bfc.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：乐奈 `eri`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**乐奈**：“跟我踩。别看原来那条线，前面塌了。”

<!-- node:day2.post-tea.86917a68d934.1 -->
节点：`day2.post-tea.86917a68d934.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音扶着槽沿。立希一手接她，一手还去挡乐奈摇晃的箱子。爱音抓住她的手，放到自己肩上。

#### 第五场 窄檐下不用报时

时空：过去 · 子午道旧支线；在场来客：千早爱音。

<!-- node:day2.post-tea.cfce17ee5e5a.1 -->
节点：`day2.post-tea.cfce17ee5e5a.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“你也可以靠我一下。”

<!-- node:day2.post-tea.12e153b10c21.1 -->
节点：`day2.post-tea.12e153b10c21.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希停了片刻，才把一点重量交给她。

<!-- node:day2.post-tea.f8020038408d.1 -->
节点：`day2.post-tea.f8020038408d.1`

**出现条件：当日调茶评级为 A。**

**旁白**：乐奈回头看见她们站稳，才继续往前。

#### 第五场 窄檐下不用报时

时空：过去 · 子午道旧支线；在场来客：乐奈。

<!-- node:day2.post-tea.b3f7dee215de.1 -->
节点：`day2.post-tea.b3f7dee215de.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：乐奈 `eri`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**乐奈**：“我走过两遍了。这里能出去。”

#### 第五场 窄檐下不用报时

时空：过去 · 西市至城南旧路；在场来客：千早爱音。

<!-- node:day2.post-tea.7e94f23b71ab.1 -->
节点：`day2.post-tea.7e94f23b71ab.1`

**出现条件：当日调茶评级为 B。**

**旁白**：窄檐下，爱音握着一块湿布，贴在立希额上。

<!-- node:day2.post-tea.60e2618441b3.2 -->
节点：`day2.post-tea.60e2618441b3.2`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“我问你愿不愿意。”

<!-- node:day2.post-tea.b24a8030508d.1 -->
节点：`day2.post-tea.b24a8030508d.1`

**出现条件：当日调茶评级为 B。**

**旁白**：立希喉间一紧，回答没能接上。画面再亮起已是另一夜，低矮维护槽里，乐奈的箱子擦过眼前。

#### 第五场 窄檐下不用报时

时空：过去 · 西市至城南旧路；在场来客：乐奈。

<!-- node:day2.post-tea.ef66222085bd.1 -->
节点：`day2.post-tea.ef66222085bd.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：乐奈 `eri`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**乐奈**：“跟我踩。”

<!-- node:day2.post-tea.97728d81958f.1 -->
节点：`day2.post-tea.97728d81958f.1`

**出现条件：当日调茶评级为 B。**

**旁白**：爱音把立希的手放到自己肩上。立希想抽回来，身子却已经靠了过去。

#### 第五场 窄檐下不用报时

时空：过去 · 西市至城南旧路；在场来客：无（舞台只保留立希）。

<!-- node:day2.post-tea.0d0de93819cc.1 -->
节点：`day2.post-tea.0d0de93819cc.1`

**出现条件：当日调茶评级为 C。**

**旁白**：雨从窄处落下来，一块温热的布压在额上。立希想站，手腕被人轻轻扶住。

<!-- node:day2.post-tea.1f7acb1eaddd.1 -->
节点：`day2.post-tea.1f7acb1eaddd.1`

**出现条件：当日调茶评级为 C。**

**旁白**：画面暗了一下，一道路线的光掠过水面。她记得自己跟在后面，肩上那只手一直没有松。

#### 第五场 窄檐下不用报时

时空：当下 · 茶舍；在场来客：乐奈。

<!-- node:day2.post-tea.3bdb56f4f03e.1 -->
节点：`day2.post-tea.3bdb56f4f03e.1`

**旁白**：立希将水杯放回桌上，杯底没对准杯垫。

<!-- node:day2.post-tea.45b9c42a7be5.1 -->
节点：`day2.post-tea.45b9c42a7be5.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“爱音。”

<!-- node:day2.post-tea.0ad91b14d0a4.1 -->
节点：`day2.post-tea.0ad91b14d0a4.1`

**旁白**：乐奈慢慢抬头。

<!-- node:day2.post-tea.8c94a4791083.1 -->
节点：`day2.post-tea.8c94a4791083.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“后来那条维护槽，你自己先走过？”

<!-- node:day2.post-tea.4ecc56dad124.1 -->
节点：`day2.post-tea.4ecc56dad124.1`

**旁白**：乐奈怔在那里，眼眶慢慢红了。

<!-- node:day2.post-tea.f356d185d802.1 -->
节点：`day2.post-tea.f356d185d802.1`

【Live2D｜目标：乐奈 `eri`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**乐奈**：“嗯。第一次踩空，第二次才知道绕。”

#### 第六场 这封信写给谁

时空：当下 · 茶馆桌边；在场来客：乐奈。

<!-- node:day2.post-tea.92f1ee74f450.1 -->
节点：`day2.post-tea.92f1ee74f450.1`

**旁白**：乐奈从箱里取出信。封口压得平整，角上写着千早爱音的名字。

<!-- node:day2.post-tea.8601941b2c28.1 -->
节点：`day2.post-tea.8601941b2c28.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“她是不是死了？”

<!-- node:day2.post-tea.0a26b38a6f64.1 -->
节点：`day2.post-tea.0a26b38a6f64.1`

**旁白**：立希嘴唇动了一下。

<!-- node:day2.post-tea.4f354319a8d8.1 -->
节点：`day2.post-tea.4f354319a8d8.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我不知道。”

<!-- node:day2.post-tea.40b220d75531.1 -->
节点：`day2.post-tea.40b220d75531.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“你都回来了。”

<!-- node:day2.post-tea.8ff2b8533d7a.1 -->
节点：`day2.post-tea.8ff2b8533d7a.1`

**旁白**：话一出口，乐奈就低下头。她攥紧箱扣，又把手松开。

<!-- node:day2.post-tea.e1c8b89f8330.1 -->
节点：`day2.post-tea.e1c8b89f8330.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我不是想……”

<!-- node:day2.post-tea.133a1761f154.1 -->
节点：`day2.post-tea.133a1761f154.1`

**旁白**：她说不下去。立希也没有替她接。

<!-- node:day2.post-tea.cd378d2fbd99.1 -->
节点：`day2.post-tea.cd378d2fbd99.1`

**旁白**：侧桌的剪刀碰了线轴一下。素世停住手，屋里只剩雨声。

<!-- node:day2.post-tea.b3cd4add020a.1 -->
节点：`day2.post-tea.b3cd4add020a.1`

**旁白**：乐奈用手背擦了一次眼睛，另一只手还护着信。

<!-- node:day2.post-tea.dc7df2e3b7bb.1 -->
节点：`day2.post-tea.dc7df2e3b7bb.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我娘每次看见这结，都问送到了没有。我说路远。后来路修好了，我还这么说。”

<!-- node:day2.post-tea.e70a43b37b4e.1 -->
节点：`day2.post-tea.e70a43b37b4e.1`

**旁白**：乐奈看着信封，笑了一下，笑得很勉强。

<!-- node:day2.post-tea.e06135ef8cab.1 -->
节点：`day2.post-tea.e06135ef8cab.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我怕她读。现在又怕她再也读不到。”

<!-- node:day2.post-tea.e47ea9d2dd46.1 -->
节点：`day2.post-tea.e47ea9d2dd46.1`

**旁白**：立希拿布擦干桌上一小片水。

<!-- node:day2.post-tea.fcc9da5a6a1b.1 -->
节点：`day2.post-tea.fcc9da5a6a1b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“先放这儿。别沾湿。”

<!-- node:day2.post-tea.4f41638c6b36.1 -->
节点：`day2.post-tea.4f41638c6b36.1`

**旁白**：乐奈把信放上去，手离开后仍悬在旁边，没有立刻收回。

<!-- node:day2.post-tea.09aa89f7e173.1 -->
节点：`day2.post-tea.09aa89f7e173.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我不能替她签收。”

<!-- node:day2.post-tea.209e1e51bb95.1 -->
节点：`day2.post-tea.209e1e51bb95.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“我知道。”

<!-- node:day2.post-tea.33a6ece4dc0c.1 -->
节点：`day2.post-tea.33a6ece4dc0c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“也不会拆。”

<!-- node:day2.post-tea.f4cb770de7f1.1 -->
节点：`day2.post-tea.f4cb770de7f1.1`

**旁白**：乐奈点头，一滴眼泪落在自己的袖口上。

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

**椎名立希**：“如果你愿意，我替你保管。结也一起。收件那栏空着。”

<!-- node:day2.post-tea.854054eb8f08.1 -->
节点：`day2.post-tea.854054eb8f08.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

**旁白**：乐奈看了很久，才将母亲缝的结放在信旁。

<!-- node:day2.post-tea.27bd92221e7f.1 -->
节点：`day2.post-tea.27bd92221e7f.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“好。她问起来，你就说我来过。别把后面那些说了。”

<!-- node:day2.post-tea.26574516bf92.1 -->
节点：`day2.post-tea.26574516bf92.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“哪些？”

<!-- node:day2.post-tea.c20283b244fc.1 -->
节点：`day2.post-tea.c20283b244fc.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

**旁白**：乐奈被问得一慌，抬头见立希没有笑，才低下头。

<!-- node:day2.post-tea.e01668efe45a.1 -->
节点：`day2.post-tea.e01668efe45a.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“等她看信。”

<!-- node:day2.post-tea.90471658b5f1.1 -->
节点：`day2.post-tea.90471658b5f1.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `keep_without_signing`。**

**旁白**：立希取新纸写下保管人和物件，递给乐奈看。乐奈签了名，收件日期仍空着。

<!-- node:day2.post-tea.8dd07309cd07.1 -->
节点：`day2.post-tea.8dd07309cd07.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“你也可以先放一晚。想带走，就来拿。别因为走了这么远，就非得今天交出去。”

<!-- node:day2.post-tea.17f4be2f6918.1 -->
节点：`day2.post-tea.17f4be2f6918.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

**旁白**：乐奈放下信，又抱回胸前。过了一会儿，她再次把信放到干布上。

<!-- node:day2.post-tea.3e8bae9fb1c4.1 -->
节点：`day2.post-tea.3e8bae9fb1c4.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“那暂放。我可能会回来改。”

<!-- node:day2.post-tea.a5ab1abe6ef9.1 -->
节点：`day2.post-tea.a5ab1abe6ef9.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“好。”

<!-- node:day2.post-tea.c715d0f77ee7.1 -->
节点：`day2.post-tea.c715d0f77ee7.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“改信。不是改……算了。”

<!-- node:day2.post-tea.d5ea3bc0f8e3.1 -->
节点：`day2.post-tea.d5ea3bc0f8e3.1`

**出现条件：在 `day2.post-tea.choice-4` 选择 `wait_under_lamp`。**

**旁白**：立希找出一只没上锁的木格，让乐奈自己挑位置。护身结放在信上，细绳避开了封口。

<!-- node:day2.post-tea.05634244f8d2.1 -->
节点：`day2.post-tea.05634244f8d2.1`

**旁白**：乐奈把旧家书副本收进另一层，没与那封信放在一起。

<!-- node:day2.post-tea.f68687a6ffed.1 -->
节点：`day2.post-tea.f68687a6ffed.1`

【Live2D｜目标：乐奈 `eri`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**乐奈**：“这份还得送去保全区。有人收，名字就能留下。”

### 第二日 没有签收的回信 · 来客离店

序列：`day2.departure`

#### 第七场 还要回去看母亲

时空：当下 · 夜 · 茶馆门前；在场来客：乐奈。

<!-- node:day2.departure.ada8f5df98bf.1 -->
节点：`day2.departure.ada8f5df98bf.1`

**旁白**：乐奈弯腰扣义足，第一次扣偏了，第二次又按在同一处。

<!-- node:day2.departure.c099380d4055.1 -->
节点：`day2.departure.c099380d4055.1`

**旁白**：立希拿来小工具，蹲在旁边，等乐奈伸手来取。

<!-- node:day2.departure.79942a03c507.1 -->
节点：`day2.departure.79942a03c507.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“谢谢。”

<!-- node:day2.departure.73ab8ffcc224.1 -->
节点：`day2.departure.73ab8ffcc224.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“这边也松了。”

<!-- node:day2.departure.bba35bd2cca3.1 -->
节点：`day2.departure.bba35bd2cca3.1`

**旁白**：乐奈试过，把另一个固定件拧紧。她站起来走了一步，肩膀终于平了。

<!-- node:day2.departure.8f1e7cea1118.1 -->
节点：`day2.departure.8f1e7cea1118.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“得去买点糖。我娘还等着。”

<!-- node:day2.departure.1a3fb68502a9.1 -->
节点：`day2.departure.1a3fb68502a9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“你送件还管买糖？”

<!-- node:day2.departure.b12e6862633b.1 -->
节点：`day2.departure.b12e6862633b.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“答应的。驿站那包不行，她一尝就知道我偷懒。”

<!-- node:day2.departure.e2c031f69616.1 -->
节点：`day2.departure.e2c031f69616.1`

**旁白**：她从路线纸上撕下一条空白边，写下城南废驿站的收件时段，画了个不用报姓名的记号。

<!-- node:day2.departure.a5159489b431.1 -->
节点：`day2.departure.a5159489b431.1`

**旁白**：乐奈从工具袋取出一只掌心大的旧收讯盒，背后贴着驿站检验纸，与路线副本放在一起。

<!-- node:day2.departure.540c45f7b5f2.1 -->
节点：`day2.departure.540c45f7b5f2.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“这个先给你。纸信送那里，认这个记号。急事听驿站的单向口讯，山里不用报位置。”

<!-- node:day2.departure.8d5fa17da7e1.1 -->
节点：`day2.departure.8d5fa17da7e1.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“别人也能听见？”

<!-- node:day2.departure.bd8fc41307a7.1 -->
节点：`day2.departure.bd8fc41307a7.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“所以听见也别急着信。驿站能核回执。平常还是托纸信。”

<!-- node:day2.departure.741df50eaef6.1 -->
节点：`day2.departure.741df50eaef6.1`

**旁白**：她把路线副本留下，抬起箱子。

<!-- node:day2.departure.065d16a14890.1 -->
节点：`day2.departure.065d16a14890.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“椎名立希。”

<!-- node:day2.departure.231279991b0e.1 -->
节点：`day2.departure.231279991b0e.1`

**旁白**：立希看她。

<!-- node:day2.departure.b44bcbcf3703.1 -->
节点：`day2.departure.b44bcbcf3703.1`

【Live2D｜目标：乐奈 `eri`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**乐奈**：“想起什么先写下来。你要是又忘了，我还能拿出来跟你对。”

<!-- node:day2.departure.ff6101410c7a.1 -->
节点：`day2.departure.ff6101410c7a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“你也别总一个人去试塌路。”

<!-- node:day2.departure.f8d9f44a1412.1 -->
节点：`day2.departure.f8d9f44a1412.1`

**旁白**：乐奈应了一声走下台阶。走出几步，她回头看了看，最终只把箱扣拍紧。

<!-- node:day2.departure.7a48770cf790.1 -->
节点：`day2.departure.7a48770cf790.1`

**旁白**：素世在侧桌望着立希，手里的线早已缝到了头。

<!-- node:day2.departure.07faf35aa6cb.1 -->
节点：`day2.departure.07faf35aa6cb.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“怎么了？”

#### 第七场 还要回去看母亲

时空：当下 · 夜 · 茶馆门前；在场来客：长崎素世。

<!-- node:day2.departure.3dcdb4c618c6.1 -->
节点：`day2.departure.3dcdb4c618c6.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“她以前提过很多次这个名字。我总记不牢。”

<!-- node:day2.departure.ee1c272c1853.1 -->
节点：`day2.departure.ee1c272c1853.1`

**旁白**：立希垂下眼，把空茶盘收到臂弯。

<!-- node:day2.departure.bc025623646c.1 -->
节点：`day2.departure.bc025623646c.1`

**旁白**：素世没有再问，只把剩下的线一圈圈收好。

### 第二日 没有签收的回信 · 写手账前

序列：`day2.before-journal`

#### 第八场 护卫没有下班

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:day2.before-journal.fd7dd4d4f3e4.1 -->
节点：`day2.before-journal.fd7dd4d4f3e4.1`

**旁白**：立希在纸上画下两条路。自己记起的用实线，乐奈说的另注在旁。路线图上还空着一截，她没有擅自连上。

<!-- node:day2.before-journal.604c8830154a.1 -->
节点：`day2.before-journal.604c8830154a.1`

**旁白**：手账提示，你想替谁作出一个保证？那件事现在真的能保证吗？

### 第二日 没有签收的回信 · 写手账后

序列：`day2.after-journal`

#### 今日手记

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:day2.after-journal.2ae2001d8b4e.1 -->
节点：`day2.after-journal.2ae2001d8b4e.1`

**旁白**：她把新抄的蜂蜜红茶配方放回柜里，才去看信。

<!-- node:day2.after-journal.6d666e1968e1.1 -->
节点：`day2.after-journal.6d666e1968e1.1`

**出现条件：状态 `letter_status` = `kept`。**

**旁白**：她依约将信与结放进离线保管格，压上双方确认的纸，收件一栏仍空着。

<!-- node:day2.after-journal.a82f8a105d71.1 -->
节点：`day2.after-journal.a82f8a105d71.1`

**出现条件：状态 `letter_status` = `waiting`。**

**旁白**：她把木格留在乐奈够得着的地方，添一张说明。乐奈可以亲自来取，也能托驿站带回。

<!-- node:day2.after-journal.e1fa81e6abee.1 -->
节点：`day2.after-journal.e1fa81e6abee.1`

**旁白**：立希坐回前堂，椅背靠着墙。桌对面的杯子放在远离门的一侧。

<!-- node:day2.after-journal.b1a371ca037f.1 -->
节点：`day2.after-journal.b1a371ca037f.1`

**旁白**：她把椅子挪开一点，试着不看门。坐了一会儿，仍转了回去。

<!-- node:day2.after-journal.086048607ee8.1 -->
节点：`day2.after-journal.086048607ee8.1`

**旁白**：远处广播又念一遍巡查时段。她关掉积灰的收讯器，屋里静下来。门外旧灯轻晃了一下，风并不大。

<!-- node:day2.after-journal.0433ca65ea3e.1 -->
节点：`day2.after-journal.0433ca65ea3e.1`

**旁白**：她等了一会儿，起身把明日的茶材分好。

<!-- node:day2.after-journal.51f560344933.1 -->
节点：`day2.after-journal.51f560344933.1`

【Live2D｜目标：椎名立希 `taki`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**椎名立希**：“再记起一点。”

<!-- node:day2.after-journal.51d1c29bb2c5.1 -->
节点：`day2.after-journal.51d1c29bb2c5.1`

**旁白**：她对空灶台说得很轻，声音没到门外。

### 第三日 明天不必这么苦 · 开场（第一日含序章）

序列：`day3.opening`

#### 第一场 今天不要那种气味

时空：当下 · 第三日傍晚 · 前堂；在场来客：长崎素世。

<!-- node:day3.opening.52df1f69c300.1 -->
节点：`day3.opening.52df1f69c300.1`

**旁白**：素世在窗边停了一会儿，把椅子往里挪。线轴还攥在手里，已经绕好的线被她捻松了一圈。

<!-- node:day3.opening.07faf35aa6cb.1 -->
节点：`day3.opening.07faf35aa6cb.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“怎么了？”

<!-- node:day3.opening.ae81327f69c1.1 -->
节点：`day3.opening.ae81327f69c1.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“外面有一点味道。”

<!-- node:day3.opening.faade83c87d0.1 -->
节点：`day3.opening.faade83c87d0.1`

**旁白**：立希推开窗。旧路那头飘来一丝消毒剂的气味，湿木头也压不住。她搭在窗闩上的手停了停。

<!-- node:day3.opening.51dc849b252c.1 -->
节点：`day3.opening.51dc849b252c.1`

**旁白**：素世已经坐下，又站起来。

<!-- node:day3.opening.5bfd2a0f6830.1 -->
节点：`day3.opening.5bfd2a0f6830.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“今天能坐里面吗？”

<!-- node:day3.opening.959c1068f278.1 -->
节点：`day3.opening.959c1068f278.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“能。”

<!-- node:day3.opening.722b4700f663.1 -->
节点：`day3.opening.722b4700f663.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“不是风。我不喜欢那个味。”

<!-- node:day3.opening.7c4635004f61.1 -->
节点：`day3.opening.7c4635004f61.1`

**旁白**：她说完，又看了立希一眼。椅子只挪出半步，她还没有坐。

<!-- node:day3.opening.f23ae2f0ed7c.1 -->
节点：`day3.opening.f23ae2f0ed7c.1`

**旁白**：立希把炉边的椅子拉到她面前，关小通风窗。剩下的缝朝着灶，不再对着素世。

<!-- node:day3.opening.0a154c38be03.1 -->
节点：`day3.opening.0a154c38be03.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“线够不够？”

<!-- node:day3.opening.bf3af9869bce.1 -->
节点：`day3.opening.bf3af9869bce.1`

**旁白**：素世低头看线轴。

<!-- node:day3.opening.9247ed098e26.1 -->
节点：`day3.opening.9247ed098e26.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“够最后一圈。”

<!-- node:day3.opening.d1735e8e4d00.1 -->
节点：`day3.opening.d1735e8e4d00.1`

**旁白**：她坐下，慢慢把线穿过针眼。门外响起脚步，到了门前却没有立即敲。

#### 第二场 先证明我没有害人

时空：当下 · 茶馆前堂；在场来客：高松灯。

<!-- node:day3.opening.44f2354eb268.1 -->
节点：`day3.opening.44f2354eb268.1`

**旁白**：高松灯站在门外，把白袍上拆去徽记的那一块抚平。布料比四周白，针眼一排排露着。

<!-- node:day3.opening.9893190519b4.1 -->
节点：`day3.opening.9893190519b4.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“现在可以进入吗？”

<!-- node:day3.opening.3ec8855a0289.1 -->
节点：`day3.opening.3ec8855a0289.1`

**旁白**：立希侧身让路，盯着白袍上的诊断光带。高松灯顺着她的目光低头，按灭光带，又确认了一遍开关。

<!-- node:day3.opening.cda8a43f3317.1 -->
节点：`day3.opening.cda8a43f3317.1`

**旁白**：她坐下，取出一个空茶盒，放在桌角。盒沿有一道被反复摩挲的暗痕。

<!-- node:day3.opening.b0c2f9dfda9b.1 -->
节点：`day3.opening.b0c2f9dfda9b.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我想问，您是否见过这种茶盒。”

<!-- node:day3.opening.6cab686dd28a.1 -->
节点：`day3.opening.6cab686dd28a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“可能。盒子很多。”

<!-- node:day3.opening.a967a22ea45a.1 -->
节点：`day3.opening.a967a22ea45a.1`

**旁白**：高松灯没有接这个模糊回答，又将几张纸取出来，逐一抚平。

<!-- node:day3.opening.5c20b3bef743.1 -->
节点：`day3.opening.5c20b3bef743.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“十九天。我查过日期，前后少了十九天。醒来时，这个盒子在身边。”

<!-- node:day3.opening.bed41b4d3f61.1 -->
节点：`day3.opening.bed41b4d3f61.1`

**旁白**：她拉起袖口，露出绷带旁挤在一起的姓名。再往里的字被遮住了，她的手停在布边，没有继续掀。

<!-- node:day3.opening.2cc8b1c32331.1 -->
节点：`day3.opening.2cc8b1c32331.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“里面还有一句话。说那里不是医院，让我离开。”

<!-- node:day3.opening.d5b4e21faf82.1 -->
节点：`day3.opening.d5b4e21faf82.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你写的？”

<!-- node:day3.opening.171aead35b10.1 -->
节点：`day3.opening.171aead35b10.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“笔画习惯相符。我无法确认写的时候是否清醒。”

<!-- node:day3.opening.3d6521d1c186.1 -->
节点：`day3.opening.3d6521d1c186.1`

**旁白**：她将纸又向立希推了一点。

<!-- node:day3.opening.b4eb3f52ce5e.1 -->
节点：`day3.opening.b4eb3f52ce5e.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“福仙制药。我在那里做校忆。最后记得的是手术结束，有人往我手臂里注药。批准书、术前记录都在这里……请您先看完。我不是擅自做的。”

<!-- node:day3.opening.17eae154a901.1 -->
节点：`day3.opening.17eae154a901.1`

**旁白**：立希没有接纸，目光落到她腕边的铜扣。高松灯移动手臂，扣子敲上茶盒。

<!-- node:day3.opening.11d0bc65b71c.1 -->
节点：`day3.opening.11d0bc65b71c.1`

**旁白**：一声轻响，立希的后颈猛地收紧。

<!-- node:day3.opening.d0430597d2cc.1 -->
节点：`day3.opening.d0430597d2cc.1`

**旁白**：她按住桌沿，听到有人在极近处命令她放松。另一只手似乎从背后拉住束缚带。

<!-- node:day3.opening.09b9e1896527.1 -->
节点：`day3.opening.09b9e1896527.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“您不舒服？”

<!-- node:day3.opening.d3a8b1c352f1.1 -->
节点：`day3.opening.d3a8b1c352f1.1`

**旁白**：她的手越过桌面，立希一下退开。

<!-- node:day3.opening.4ec0bf928ea4.1 -->
节点：`day3.opening.4ec0bf928ea4.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“别碰。”

<!-- node:day3.opening.98006093e179.1 -->
节点：`day3.opening.98006093e179.1`

**旁白**：高松灯立刻收手。立希站着，背脊绷得笔直，等那道声音散去。

<!-- node:day3.opening.03caec182463.1 -->
节点：`day3.opening.03caec182463.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我没有见过您。”

<!-- node:day3.opening.23f2e962cf3b.1 -->
节点：`day3.opening.23f2e962cf3b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我知道。我还不知道。”

<!-- node:day3.opening.f27182ce4f0e.1 -->
节点：`day3.opening.f27182ce4f0e.1`

**旁白**：两句话撞在一起。她闭了闭眼，重新看桌上的纸。

### 第三日 明天不必这么苦 · 观察旧物

序列：`day3.observation`

#### 第三场 纸上的手比人安稳

时空：当下 · 茶馆桌边；在场来客：高松灯。

<!-- node:day3.observation.07684b6eacb9.1 -->
节点：`day3.observation.07684b6eacb9.1`

**旁白**：签字日期在缺失的十九天之前。治疗结束意见占了半页，患者补写的字挤在下面，旁边盖着‘情绪波动’的章。立希把纸移近灯，辨出了被红印压住的‘不要继续’。

<!-- node:day3.observation.f0f409dbb406.1 -->
节点：`day3.observation.f0f409dbb406.1`

**旁白**：空茶盒没有药粉，也没有储存片。高松灯看着立希翻过盒底，指尖在桌上点了两下，忽然收回去。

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

**椎名立希**：“这张是谁签的？”

<!-- node:day3.conversation.b44f0b42e18d.1 -->
节点：`day3.conversation.b44f0b42e18d.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“我。”

<!-- node:day3.conversation.329fe1389a34.1 -->
节点：`day3.conversation.329fe1389a34.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“在你忘掉那十九天之前？”

<!-- node:day3.conversation.3074d0c26aa3.1 -->
节点：`day3.conversation.3074d0c26aa3.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“是。”

<!-- node:day3.conversation.622219afd390.1 -->
节点：`day3.conversation.622219afd390.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

**旁白**：立希把签字页单独抽出来，放到她面前。

<!-- node:day3.conversation.eed0bcdca880.1 -->
节点：`day3.conversation.eed0bcdca880.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“那先看这一张。”

<!-- node:day3.conversation.a3ee04c973c2.1 -->
节点：`day3.conversation.a3ee04c973c2.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

**旁白**：高松灯的指尖沿签名走到最后一笔。墨线没有断，她把手收回袖里。

<!-- node:day3.conversation.47973677e613.1 -->
节点：`day3.conversation.47973677e613.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“她已经能睡整夜，惊醒的次数也少了。以前连病房的门都不肯进。我判断继续治疗会有效。”

<!-- node:day3.conversation.b241fdb7ad16.1 -->
节点：`day3.conversation.b241fdb7ad16.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“她这句你看过？”

<!-- node:day3.conversation.2dd4e9a470c4.1 -->
节点：`day3.conversation.2dd4e9a470c4.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

**旁白**：高松灯垂下眼。

<!-- node:day3.conversation.a002a0e85812.1 -->
节点：`day3.conversation.a002a0e85812.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `separate_fact_inference`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“看过。”

<!-- node:day3.conversation.7ecd9407788b.1 -->
节点：`day3.conversation.7ecd9407788b.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“这个字被你们压住了。”

<!-- node:day3.conversation.039cea444585.1 -->
节点：`day3.conversation.039cea444585.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

**旁白**：高松灯俯身，看清那行字。

<!-- node:day3.conversation.129ea19b30d9.1 -->
节点：`day3.conversation.129ea19b30d9.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“她当时很激动。我按抵触反应处理了。按照当时的评估……”

<!-- node:day3.conversation.08293a93ff1b.1 -->
节点：`day3.conversation.08293a93ff1b.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“她想保留什么？”

<!-- node:day3.conversation.aa3e05b0a4ba.1 -->
节点：`day3.conversation.aa3e05b0a4ba.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

**旁白**：高松灯向后翻了两页，找到一张没有纳入结论的便笺。

<!-- node:day3.conversation.76daf2ae7c8b.1 -->
节点：`day3.conversation.76daf2ae7c8b.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“妹妹的声音。削弱关联反应以后，她可能不再一听见就哭，也可能再想不起那声音。”

<!-- node:day3.conversation.adb0ab26432e.1 -->
节点：`day3.conversation.adb0ab26432e.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“她知道。这里写了。她还是不要。”

<!-- node:day3.conversation.22d4f488200b.1 -->
节点：`day3.conversation.22d4f488200b.1`

**出现条件：在 `day3.conversation.choice-5` 选择 `ask_for_consent`。**

**旁白**：高松灯看着那张便笺，没再把它夹回去。

<!-- node:day3.conversation.cbd6c731b2ec.1 -->
节点：`day3.conversation.cbd6c731b2ec.1`

**旁白**：壶盖响了。立希去提水，高松灯看见她手上第一日留下的烫痕，刚收回袖里的手又伸了出去。

<!-- node:day3.conversation.9b28f1202ed3.1 -->
节点：`day3.conversation.9b28f1202ed3.1`

**旁白**：立希缩回手。

<!-- node:day3.conversation.94293370b652.1 -->
节点：`day3.conversation.94293370b652.1`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“这只是处理伤口。”

<!-- node:day3.conversation.8cec20af022f.1 -->
节点：`day3.conversation.8cec20af022f.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你问了吗？”

<!-- node:day3.conversation.6b888b08858f.1 -->
节点：`day3.conversation.6b888b08858f.1`

**旁白**：高松灯停住。

<!-- node:day3.conversation.6fdda7f2c9ac.1 -->
节点：`day3.conversation.6fdda7f2c9ac.1`

**旁白**：素世的针落在布上。她把扎过针的手指藏进掌心，等了一会儿，才重新拈起针。

<!-- node:day3.conversation.f29f855df07e.1 -->
节点：`day3.conversation.f29f855df07e.1`

**旁白**：立希取来干布，裹住壶把。手掌合拢时，眼前的白袍晃了一下，壶里的水声却还在。

#### 第四场 关门以后还要说话

时空：过去 · 茶馆门前与灶间；在场来客：千早爱音。

<!-- node:day3.conversation.dcfb1f06b913.1 -->
节点：`day3.conversation.dcfb1f06b913.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：爱音背着空篓回来，门锁着。她敲了两下，先笑。

<!-- node:day3.conversation.333d6f68de7f.1 -->
节点：`day3.conversation.333d6f68de7f.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“我没带钥匙。你不会已经睡了吧？”

<!-- node:day3.conversation.676685534ca6.1 -->
节点：`day3.conversation.676685534ca6.1`

**旁白**：立希开门，伸手去拿她肩上的篓。爱音侧过身，篓带从她指尖擦过去。桌上那箱物资还在，封扣已经换了位置。

<!-- node:day3.conversation.232f20dc3ad0.1 -->
节点：`day3.conversation.232f20dc3ad0.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“怎么还在？”

<!-- node:day3.conversation.86adc58a1cdb.1 -->
节点：`day3.conversation.86adc58a1cdb.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“今天不去了。”

<!-- node:day3.conversation.66bc468a61f4.1 -->
节点：`day3.conversation.66bc468a61f4.1`

**旁白**：爱音看了她一会儿。

<!-- node:day3.conversation.6b4ab1097b09.1 -->
节点：`day3.conversation.6b4ab1097b09.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“谁说的？”

<!-- node:day3.conversation.ff3a2cfff3f9.1 -->
节点：`day3.conversation.ff3a2cfff3f9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“有人在查。接应得改。”

<!-- node:day3.conversation.747201cc0251.1 -->
节点：`day3.conversation.747201cc0251.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“你什么时候知道的？”

<!-- node:day3.conversation.3c3456a7e500.1 -->
节点：`day3.conversation.3c3456a7e500.1`

**旁白**：立希将门关上，手停在门闩。

<!-- node:day3.conversation.a374c356e6ab.1 -->
节点：`day3.conversation.a374c356e6ab.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“下午。”

<!-- node:day3.conversation.ac9017570b3e.1 -->
节点：`day3.conversation.ac9017570b3e.1`

**旁白**：爱音把篓搁下，掀开箱盖。她按收件次序分好的材料被重新压成几层，处理说明叠在最上面，露出立希绑过的新绳。

<!-- node:day3.conversation.40fd92dce7cd.1 -->
节点：`day3.conversation.40fd92dce7cd.1`

**旁白**：她捏住其中一张。

<!-- node:day3.conversation.9e1faaad5283.1 -->
节点：`day3.conversation.9e1faaad5283.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“这张跟那包一起给。你把纸拿走，人家收到药也不知道怎么用。”

<!-- node:day3.conversation.47aeafb38760.1 -->
节点：`day3.conversation.47aeafb38760.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“我记着。”

<!-- node:day3.conversation.00b2b486b6bd.1 -->
节点：`day3.conversation.00b2b486b6bd.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“你明天自己去？”

<!-- node:day3.conversation.d0e4640c3ce4.1 -->
节点：`day3.conversation.d0e4640c3ce4.1`

**旁白**：立希不答。爱音把纸放回去，压了两次，还是没能压平折角。

<!-- node:day3.conversation.9b86aaac0132.1 -->
节点：`day3.conversation.9b86aaac0132.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“我刚跟她们说今晚能送到。人家问我赶不赶得上暮鼓，我还说，来得及。”

<!-- node:day3.conversation.e679f4eb5995.1 -->
节点：`day3.conversation.e679f4eb5995.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“我会托人传话。”

<!-- node:day3.conversation.0810ad0dc745.1 -->
节点：`day3.conversation.0810ad0dc745.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“那我呢？我也等你托人告诉我？”

<!-- node:day3.conversation.12eded88dc2d.1 -->
节点：`day3.conversation.12eded88dc2d.1`

**旁白**：立希把箱扣合上，声音硬了。

<!-- node:day3.conversation.e7c3e927d203.1 -->
节点：`day3.conversation.e7c3e927d203.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你知道那边在抓人。”

<!-- node:day3.conversation.615f504e1b67.1 -->
节点：`day3.conversation.615f504e1b67.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“我知道。我还知道她们等着用。”

<!-- node:day3.conversation.ab4d58b4d897.1 -->
节点：`day3.conversation.ab4d58b4d897.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“那你为什么非要……”

<!-- node:day3.conversation.8cf8a9431423.1 -->
节点：`day3.conversation.8cf8a9431423.1`

**旁白**：她说到这里，看见爱音的表情，后半句咽住。

<!-- node:day3.conversation.671b94af0ab3.1 -->
节点：`day3.conversation.671b94af0ab3.1`

**旁白**：爱音慢慢将扣子重新打开，坐到另一侧。

<!-- node:day3.conversation.844b8dd4588a.1 -->
节点：`day3.conversation.844b8dd4588a.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“路线不行，我们就一起改。我漏了什么，你告诉我。可我人还没回来，你连我的那份都替我收好了。”

<!-- node:day3.conversation.d58e1b7ebb0a.1 -->
节点：`day3.conversation.d58e1b7ebb0a.1`

**旁白**：立希站着，没有靠过去。

<!-- node:day3.conversation.0745a62a94fd.1 -->
节点：`day3.conversation.0745a62a94fd.1`

**旁白**：试的新茶还闷在壶里。爱音倒了一杯，喝得眉头皱起来。立希伸手，她把杯子往自己这边挪，杯底磕响桌面。

<!-- node:day3.conversation.20d4372d866c.1 -->
节点：`day3.conversation.20d4372d866c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“泡久了。”

<!-- node:day3.conversation.2f2452c32feb.1 -->
节点：`day3.conversation.2f2452c32feb.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“我喝得出来。”

<!-- node:day3.conversation.7cd53af7230f.1 -->
节点：`day3.conversation.7cd53af7230f.1`

**旁白**：立希把温水放到她身边。爱音不看，先把三张说明各自塞回原来的药包。翻到第四张，才拿起那杯水，手指仍夹着纸角。

<!-- node:day3.conversation.8b3922ac334c.1 -->
节点：`day3.conversation.8b3922ac334c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“刚才那句话，我收回。”

<!-- node:day3.conversation.171cf0604bec.1 -->
节点：`day3.conversation.171cf0604bec.1`

**旁白**：爱音抬起头，等着。立希没有再往下说，她也没有把那张纸递过去。

<!-- node:day3.conversation.cd8aad20be36.1 -->
节点：`day3.conversation.cd8aad20be36.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“我听见了。”

<!-- node:day3.conversation.0e33e96f6625.1 -->
节点：`day3.conversation.0e33e96f6625.1`

**旁白**：立希坐下，把巡查时段写给她。爱音用指甲划掉一处，说那道坊门过鼓就不认旧许可了。立希重新算了时间，在撤离口画了圈。

<!-- node:day3.conversation.d6586bb99d8d.1 -->
节点：`day3.conversation.d6586bb99d8d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“这里没有接应就不进。我要先看过出口。”

<!-- node:day3.conversation.626a75fcf98b.1 -->
节点：`day3.conversation.626a75fcf98b.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“好。处理的时候，你替我留意门外。”

<!-- node:day3.conversation.dd944ccc66c8.1 -->
节点：`day3.conversation.dd944ccc66c8.1`

**旁白**：今晚的交接改了期。爱音装箱，立希递说明，递到分开的那包时停住。爱音把用法再说了一遍，立希听完，才把绳穿过去。

<!-- node:day3.conversation.acef1fc639a0.1 -->
节点：`day3.conversation.acef1fc639a0.1`

**旁白**：合上箱盖时，爱音向她伸手。立希先把腰侧的刀搁到桌上，才走过去。

<!-- node:day3.conversation.ca1f7c8cd3fe.1 -->
节点：`day3.conversation.ca1f7c8cd3fe.1`

**旁白**：爱音抱住她，额头抵在肩上，手还抓着一小截装箱的绳。立希站得很僵，过了一会儿，掌心才贴住她的背。

<!-- node:day3.conversation.e5ba5edfef45.1 -->
节点：`day3.conversation.e5ba5edfef45.1`

【Live2D｜目标：千早爱音 `anon`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**千早爱音**：“下次关门前，先跟我说。”

<!-- node:day3.conversation.a5ab1abe6ef9.1 -->
节点：`day3.conversation.a5ab1abe6ef9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**椎名立希**：“好。”

<!-- node:day3.conversation.82d0b43f2475.1 -->
节点：`day3.conversation.82d0b43f2475.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“我还是生气。”

<!-- node:day3.conversation.2d49e0e01684.1 -->
节点：`day3.conversation.2d49e0e01684.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“嗯。”

<!-- node:day3.conversation.19cd2a7c25f1.1 -->
节点：`day3.conversation.19cd2a7c25f1.1`

**旁白**：爱音没松手。立希低头时碰到了她的头发，停在那里，等她自己把攥着的绳放开。

<!-- node:day3.conversation.aaa3180455c3.1 -->
节点：`day3.conversation.aaa3180455c3.1`

**旁白**：后来她们重泡了那壶奇怪的龙井桂花。水温降下来，爱音摸着壶边等，立希在纸上写七十度、三十秒。

<!-- node:day3.conversation.11a283a65620.1 -->
节点：`day3.conversation.11a283a65620.1`

【Live2D｜目标：千早爱音 `anon`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**千早爱音**：“先别给客人。我自己再试几回。”

<!-- node:day3.conversation.8d1f6badd191.1 -->
节点：`day3.conversation.8d1f6badd191.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“这次也苦？”

<!-- node:day3.conversation.a3691576c249.1 -->
节点：`day3.conversation.a3691576c249.1`

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“还行。”

<!-- node:day3.conversation.58814af0b95e.1 -->
节点：`day3.conversation.58814af0b95e.1`

**旁白**：立希看着她。

<!-- node:day3.conversation.254b791006a2.1 -->
节点：`day3.conversation.254b791006a2.1`

**旁白**：爱音笑了，笑得有一点累。

<!-- node:day3.conversation.31775075fab3.1 -->
节点：`day3.conversation.31775075fab3.1`

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“你喝一口就知道了。”

<!-- node:day3.conversation.7d979e46b740.1 -->
节点：`day3.conversation.7d979e46b740.1`

**旁白**：她们凑在同一只杯子边。爱音擦去立希唇边一点茶，手还没收回，立希低头亲了亲她的指尖。

<!-- node:day3.conversation.00f0feef3d61.1 -->
节点：`day3.conversation.00f0feef3d61.1`

**旁白**：爱音愣了一下，终于将杯子稳稳放好，抬头吻她。桌上的纸没有再被碰湿。

#### 第四场 关门以后还要说话

时空：当下 · 茶馆桌边；在场来客：高松灯。

<!-- node:day3.conversation.ff18836269a0.1 -->
节点：`day3.conversation.ff18836269a0.1`

**旁白**：回到当下。

<!-- node:day3.conversation.1b2c186bffb6.1 -->
节点：`day3.conversation.1b2c186bffb6.1`

**旁白**：立希发现自己一直按着高松灯那张签字页。纸角已经卷起来。

<!-- node:day3.conversation.8253f42e7c6c.1 -->
节点：`day3.conversation.8253f42e7c6c.1`

**旁白**：她把手移开。

<!-- node:day3.conversation.32e8ed0e365d.1 -->
节点：`day3.conversation.32e8ed0e365d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“你愿意继续看，我们就看。你要停，纸先留下也可以。”

<!-- node:day3.conversation.c99701371516.1 -->
节点：`day3.conversation.c99701371516.1`

**旁白**：高松灯望着压平的纸角，慢慢坐回原位。

### 第三日 明天不必这么苦 · 调茶前

序列：`day3.pre-brew`

#### 第五场 陈皮还没泡开

时空：当下 · 茶馆灶间；在场来客：高松灯。

<!-- node:day3.pre-brew.e1334fd4ef83.1 -->
节点：`day3.pre-brew.e1334fd4ef83.1`

**旁白**：高松灯盯着还未启动的计时器，指尖轻敲桌面。炉上的水声渐响，她看了看立希，没有见她去提壶。

<!-- node:day3.pre-brew.458e5e57a434.1 -->
节点：`day3.pre-brew.458e5e57a434.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“温度再高一点，等待可以缩短。”

<!-- node:day3.pre-brew.ea4bf438f9d1.1 -->
节点：`day3.pre-brew.ea4bf438f9d1.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“味道会变。”

<!-- node:day3.pre-brew.9844b3b31014.1 -->
节点：`day3.pre-brew.9844b3b31014.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“您需要按参数核对吗？”

<!-- node:day3.pre-brew.79189dd50f38.1 -->
节点：`day3.pre-brew.79189dd50f38.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“先让我看一看水温。”

<!-- node:day3.pre-brew.61ae5b328646.1 -->
节点：`day3.pre-brew.61ae5b328646.1`

**旁白**：窗外光一晃，素世被针尖扎到，攥紧了布。高松灯已经站起半身，说了声‘放松’。素世的手缩得更紧，她扶着椅背停住。

<!-- node:day3.pre-brew.b39f3499de13.1 -->
节点：`day3.pre-brew.b39f3499de13.1`

**旁白**：素世望着她，手里攥着布。

<!-- node:day3.pre-brew.3f725f991514.1 -->
节点：`day3.pre-brew.3f725f991514.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“需要我看一下吗？”

<!-- node:day3.pre-brew.802eb4d8d0ca.1 -->
节点：`day3.pre-brew.802eb4d8d0ca.1`

**旁白**：素世摇头。

<!-- node:day3.pre-brew.c43a3fe9eab5.1 -->
节点：`day3.pre-brew.c43a3fe9eab5.1`

**旁白**：高松灯将自己的椅子往后移，不再挡住素世到窗边的路。

<!-- node:day3.pre-brew.f78552f81596.1 -->
节点：`day3.pre-brew.f78552f81596.1`

**旁白**：高松灯坐回去，把两只手平放在膝上。水壶轻响，她又看了一眼仍未启动的计时器。

### 第三日 明天不必这么苦 · 茶后与回忆

序列：`day3.post-tea`

#### 茶后的回应

时空：当下 · 茶舍；在场来客：高松灯。

<!-- node:day3.post-tea.c016f083a0a1.1 -->
节点：`day3.post-tea.c016f083a0a1.1`

**出现条件：当日调茶评级为 A。**

**旁白**：茶里陈皮的苦香慢慢出来。高松灯没有立即喝第二口，先将那张签字页抽到最上方。

<!-- node:day3.post-tea.84b5badd593c.1 -->
节点：`day3.post-tea.84b5badd593c.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“把她这张也放进去。以前交上去的只有我的结论。”

<!-- node:day3.post-tea.4d5853571bbf.1 -->
节点：`day3.post-tea.4d5853571bbf.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“现在呢？”

<!-- node:day3.post-tea.8796759b1301.1 -->
节点：`day3.post-tea.8796759b1301.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“先查这份签字。还有别的病人……我得把姓名找出来。”

<!-- node:day3.post-tea.30324accc531.1 -->
节点：`day3.post-tea.30324accc531.1`

**出现条件：当日调茶评级为 A。**

**旁白**：她终于把一直整理的纸放下，手背露出细小的颤抖。

<!-- node:day3.post-tea.ad0b5ff9c338.1 -->
节点：`day3.post-tea.ad0b5ff9c338.1`

**出现条件：当日调茶评级为 B。**

**旁白**：高松灯将杯子转了半圈，喝得很慢。

<!-- node:day3.post-tea.6011c5825b93.1 -->
节点：`day3.post-tea.6011c5825b93.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“签字是我的。这一点不需要那十九天替我解释。可那些天去了哪里，我还得回去找。”

<!-- node:day3.post-tea.5aaf202afd31.1 -->
节点：`day3.post-tea.5aaf202afd31.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“你回去打算做什么？”

<!-- node:day3.post-tea.37539cc32a38.1 -->
节点：`day3.post-tea.37539cc32a38.1`

**出现条件：当日调茶评级为 B。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“先查。之后把那里处理掉。”

<!-- node:day3.post-tea.98038a95abbd.1 -->
节点：`day3.post-tea.98038a95abbd.1`

**出现条件：当日调茶评级为 B。**

**旁白**：她把‘处理掉’说得很轻，随即去合茶盒。盒盖碰着纸，没有合上。

<!-- node:day3.post-tea.a1697ceed1b5.1 -->
节点：`day3.post-tea.a1697ceed1b5.1`

**出现条件：当日调茶评级为 C。**

**旁白**：高松灯咽了两次，才把那口茶咽下。她扶着杯沿缓过气，端起来一点，又放回原处。

<!-- node:day3.post-tea.299bc3ebf8cc.1 -->
节点：`day3.post-tea.299bc3ebf8cc.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“我现在喝不下。”

<!-- node:day3.post-tea.02d5d2bd9651.1 -->
节点：`day3.post-tea.02d5d2bd9651.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“那就先停。”

<!-- node:day3.post-tea.f6f330509615.1 -->
节点：`day3.post-tea.f6f330509615.1`

**出现条件：当日调茶评级为 C。**

**旁白**：立希换来温水，高松灯想说谢谢，最终先问。

<!-- node:day3.post-tea.f2fd35a07886.1 -->
节点：`day3.post-tea.f2fd35a07886.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“您不能证明我无罪。”

<!-- node:day3.post-tea.e1af5326b561.1 -->
节点：`day3.post-tea.e1af5326b561.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“这几张纸，证明不了。”

<!-- node:day3.post-tea.da91c755cd0c.1 -->
节点：`day3.post-tea.da91c755cd0c.1`

**出现条件：当日调茶评级为 C。**

**旁白**：高松灯把杯子推开半寸。手边的温水还热着，她没有去碰。

<!-- node:day3.post-tea.7bf36215a9f2.1 -->
节点：`day3.post-tea.7bf36215a9f2.1`

**旁白**：她重新扣好袖口，铜扣轻碰木盒。

<!-- node:day3.post-tea.2c5a9f25fef4.1 -->
节点：`day3.post-tea.2c5a9f25fef4.1`

**旁白**：立希眼前那片白色又近了一点。

#### 第六场 没有把名字交出去

时空：过去 · 白灯下；在场来客：无（舞台只保留立希）。

<!-- node:day3.post-tea.ce5716f1b359.1 -->
节点：`day3.post-tea.ce5716f1b359.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：白灯贴着眼皮亮。立希想偏头，颈后的扣环立刻收紧。面罩后有人问她听见没有，等不到回答，又用同样的语调问了一次。

<!-- node:day3.post-tea.ad41f1000c28.1 -->
节点：`day3.post-tea.ad41f1000c28.1`

**出现条件：当日调茶评级为 A。**

**旁白**：她没有回答，唇在动。

<!-- node:day3.post-tea.b1477999e4ef.1 -->
节点：`day3.post-tea.b1477999e4ef.1`

**出现条件：当日调茶评级为 A。**

**过去的椎名立希**：“龙井……桂花……”

<!-- node:day3.post-tea.29a5622d52de.1 -->
节点：`day3.post-tea.29a5622d52de.1`

**出现条件：当日调茶评级为 A。**

**旁白**：提示声响起。她的手指在束缚带下按了两次，嘴唇赶着往下念，声音却比刚才更轻。

<!-- node:day3.post-tea.e146ae4bf614.1 -->
节点：`day3.post-tea.e146ae4bf614.1`

**出现条件：当日调茶评级为 A。**

**旁白**：一张纸在热气中摊开，爱音说先别给客人。

<!-- node:day3.post-tea.f0b1b0b0d3cc.1 -->
节点：`day3.post-tea.f0b1b0b0d3cc.1`

**出现条件：当日调茶评级为 A。**

**过去的椎名立希**：“七十度。三十秒。”

<!-- node:day3.post-tea.58498c5cd277.1 -->
节点：`day3.post-tea.58498c5cd277.1`

**出现条件：当日调茶评级为 A。**

**旁白**：念完，她又从‘龙井’开始。灯下的脸越来越模糊，她急着把下一句接上，不敢留出空当。

<!-- node:day3.post-tea.741fdfa1abad.1 -->
节点：`day3.post-tea.741fdfa1abad.1`

**出现条件：当日调茶评级为 B。**

**旁白**：只有束缚带的铜扣。手指在下面按出两个断开的节拍，唇间挤出一个七字。再往后，声音被机器的长鸣盖掉。

<!-- node:day3.post-tea.031c1a063fb6.1 -->
节点：`day3.post-tea.031c1a063fb6.1`

**出现条件：当日调茶评级为 C。**

**旁白**：颈后紧缩。她拒绝把头抬起来，身体却被固定在不能低头的位置。有人靠近时，她的手在桌下猛地握紧。

#### 第六场 没有把名字交出去

时空：当下 · 茶舍；在场来客：高松灯。

<!-- node:day3.post-tea.da3fe1329056.1 -->
节点：`day3.post-tea.da3fe1329056.1`

**旁白**：立希盯着高松灯的袖口。

<!-- node:day3.post-tea.798ed3a5538e.1 -->
节点：`day3.post-tea.798ed3a5538e.1`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“我可以把它解开，放远一点。”

<!-- node:day3.post-tea.6230877930ed.1 -->
节点：`day3.post-tea.6230877930ed.1`

**旁白**：立希点了头。高松灯解下铜扣，放到茶盒另一端。

<!-- node:day3.post-tea.47d18423e24d.1 -->
节点：`day3.post-tea.47d18423e24d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“那个人让我放松。”

<!-- node:day3.post-tea.96aeca4644af.1 -->
节点：`day3.post-tea.96aeca4644af.1`

**旁白**：高松灯等着。

<!-- node:day3.post-tea.34304ee7309a.1 -->
节点：`day3.post-tea.34304ee7309a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“我一松，就什么都没了。我不敢。”

<!-- node:day3.post-tea.bab0515e6064.1 -->
节点：`day3.post-tea.bab0515e6064.1`

**旁白**：立希低头看自己的手，五指一时分不开。高松灯把患者的便笺拉近，拇指原本压着那个‘怕’字，慢慢移开了。

<!-- node:day3.post-tea.1de4145eb28d.1 -->
节点：`day3.post-tea.1de4145eb28d.1`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“她也说过怕。我问了心悸多久，记了心率。她又提起妹妹，我让她先配合。”

<!-- node:day3.post-tea.856ed6df152d.1 -->
节点：`day3.post-tea.856ed6df152d.1`

**旁白**：炉火轻轻响了一声。立希没去安慰她。

#### 第七场 下一杯不拿来证明什么

时空：当下 · 茶馆前堂；在场来客：高松灯。

<!-- node:day3.post-tea.b54397735d46.1 -->
节点：`day3.post-tea.b54397735d46.1`

**旁白**：高松灯把文件整理成两份，自己的签字夹在最前面。

<!-- node:day3.post-tea.3e4aedb1f006.1 -->
节点：`day3.post-tea.3e4aedb1f006.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我要回曲江。茶盒是从地下带出来的。那些重复编号，还有水流声，我已经能连起一段路。”

<!-- node:day3.post-tea.9a2cbeb0639b.1 -->
节点：`day3.post-tea.9a2cbeb0639b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你一个人？”

<!-- node:day3.post-tea.5c7039362d5f.1 -->
节点：`day3.post-tea.5c7039362d5f.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我的工作凭证还没全失效。”

<!-- node:day3.post-tea.4dc55166d1aa.1 -->
节点：`day3.post-tea.4dc55166d1aa.1`

**旁白**：她把凭证放到纸上试了试，边角还能压住。立希看见她整理完所有文件，却没给自己留一份。

<!-- node:day3.post-tea.fb459f92da33.1 -->
节点：`day3.post-tea.fb459f92da33.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你要把那里烧了？”

<!-- node:day3.post-tea.fda511a2d6ad.1 -->
节点：`day3.post-tea.fda511a2d6ad.1`

**旁白**：高松灯的手停住。

<!-- node:day3.post-tea.aa69505686d3.1 -->
节点：`day3.post-tea.aa69505686d3.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“有些设备继续工作，就还会有人……”

<!-- node:day3.post-tea.950bdf41d61c.1 -->
节点：`day3.post-tea.950bdf41d61c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“上面的人呢？水怎么办？里面要是有人不肯跟你走？”

<!-- node:day3.post-tea.0d48fe22bd4f.1 -->
节点：`day3.post-tea.0d48fe22bd4f.1`

**旁白**：高松灯抬眼。

<!-- node:day3.post-tea.af22410f1efd.1 -->
节点：`day3.post-tea.af22410f1efd.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你知道该怎么处理机器。人要去哪，你问过没有？”

<!-- node:day3.post-tea.d6c2d742a9c2.1 -->
节点：`day3.post-tea.d6c2d742a9c2.1`

**旁白**：高松灯很久没回答。她拿出一张空白纸，在顶端写了转移，下面先填自己的姓名。

<!-- node:day3.post-tea.a30df35c5bd5.1 -->
节点：`day3.post-tea.a30df35c5bd5.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“证据先送出去，地表的人先撤，水系必须隔开。地下那些人……我会逐个问。她们不愿走，我不能替她们填同意。”

<!-- node:day3.post-tea.e55731de7383.1 -->
节点：`day3.post-tea.e55731de7383.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“还有你自己。”

<!-- node:day3.post-tea.42b7b16126f2.1 -->
节点：`day3.post-tea.42b7b16126f2.1`

**出现条件：当日调茶评级为 A。**

**旁白**：高松灯握笔的手轻轻抖了一下。

<!-- node:day3.post-tea.184ab96ae0b3.1 -->
节点：`day3.post-tea.184ab96ae0b3.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“如果我留在那里，就不用再想明天怎么见她们。有时候，我只想得到这里。”

<!-- node:day3.post-tea.a444d3f9aa0c.1 -->
节点：`day3.post-tea.a444d3f9aa0c.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“可她们明天还得找你。那几张签字，你不回答谁回答？”

<!-- node:day3.post-tea.b168d3e0bc62.1 -->
节点：`day3.post-tea.b168d3e0bc62.1`

**出现条件：当日调茶评级为 A。**

**旁白**：高松灯看向桌上的便笺。

<!-- node:day3.post-tea.d22b03588c08.1 -->
节点：`day3.post-tea.d22b03588c08.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“如果她们不想见我呢？”

<!-- node:day3.post-tea.93d6009e9e77.1 -->
节点：`day3.post-tea.93d6009e9e77.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你就把能交的交出来，等着。”

<!-- node:day3.post-tea.b9f6bdb9d723.1 -->
节点：`day3.post-tea.b9f6bdb9d723.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希把清单推回去，指尖抵着高松灯的姓名。纸移过去，她的手又在空出来的桌面上停了一会儿。

<!-- node:day3.post-tea.77c52d44480f.1 -->
节点：`day3.post-tea.77c52d44480f.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“别让她们又去找一个不在的人。”

<!-- node:day3.post-tea.c82c164cc4cd.1 -->
节点：`day3.post-tea.c82c164cc4cd.1`

**出现条件：当日调茶评级为 A。**

**旁白**：笔尖洇出墨点。高松灯在自己名字后补上‘待询问’，写完抬头看了立希一眼，又低头把纸折好。

<!-- node:day3.post-tea.963a29a938a1.1 -->
节点：`day3.post-tea.963a29a938a1.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我会回来。”

<!-- node:day3.post-tea.2c5a54f4a8ea.1 -->
节点：`day3.post-tea.2c5a54f4a8ea.1`

**出现条件：当日调茶评级为 B 或 C。**

**旁白**：高松灯将笔合上，没在自己名字后写去向。

<!-- node:day3.post-tea.4c03adb97829.1 -->
节点：`day3.post-tea.4c03adb97829.1`

**出现条件：当日调茶评级为 B 或 C。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我会先把你说的事情做完。”

<!-- node:day3.post-tea.d33deb8696af.1 -->
节点：`day3.post-tea.d33deb8696af.1`

**出现条件：当日调茶评级为 B 或 C。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我是问你会不会出来。”

<!-- node:day3.post-tea.7442dd4cf9ac.1 -->
节点：`day3.post-tea.7442dd4cf9ac.1`

**出现条件：当日调茶评级为 B 或 C。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我现在无法给这个保证。”

<!-- node:day3.post-tea.12edc2ea887c.1 -->
节点：`day3.post-tea.12edc2ea887c.1`

**出现条件：当日调茶评级为 B 或 C。**

**旁白**：立希把笔放回那处空白旁。高松灯没拿，笔便一直横在那里。

<!-- node:day3.post-tea.a85d75057398.1 -->
节点：`day3.post-tea.a85d75057398.1`

**旁白**：高松灯往杯里看，茶面已经不冒热气。

<!-- node:day3.post-tea.bff4bb2fcb76.1 -->
节点：`day3.post-tea.bff4bb2fcb76.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“下次能淡一点吗？”

<!-- node:day3.post-tea.231279991b0e.1 -->
节点：`day3.post-tea.231279991b0e.1`

**旁白**：立希看她。

<!-- node:day3.post-tea.e875c1b6744e.1 -->
节点：`day3.post-tea.e875c1b6744e.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“不为记起什么。我只是……想喝淡一点的。”

<!-- node:day3.post-tea.668d0d93c561.1 -->
节点：`day3.post-tea.668d0d93c561.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“可以。你坐着喝。”

<!-- node:day3.post-tea.0884121b86cb.1 -->
节点：`day3.post-tea.0884121b86cb.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“好。”

<!-- node:day3.post-tea.9cbc04f8230b.1 -->
节点：`day3.post-tea.9cbc04f8230b.1`

**出现条件：当日调茶评级为 B 或 C。**

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“如果还来得了。”

<!-- node:day3.post-tea.506089bff8f1.1 -->
节点：`day3.post-tea.506089bff8f1.1`

**出现条件：当日调茶评级为 B 或 C。**

**旁白**：立希把茶盒旁那枚铜扣推回她手边。她没有伸手催人离开。

### 第三日 明天不必这么苦 · 来客离店

序列：`day3.departure`

#### 第八场 留在桌上的名字

时空：当下 · 入夜 · 茶馆门前；在场来客：高松灯。

<!-- node:day3.departure.9e173694caa8.1 -->
节点：`day3.departure.9e173694caa8.1`

**旁白**：高松灯把一份复制件留给立希，取回原始工作凭证。素世从侧桌起身，指了指她衣角。

#### 第八场 留在桌上的名字

时空：当下 · 入夜 · 茶馆门前；在场来客：长崎素世。

<!-- node:day3.departure.0c2f26278ec8.1 -->
节点：`day3.departure.0c2f26278ec8.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“线开了。”

#### 第八场 留在桌上的名字

时空：当下 · 入夜 · 茶馆门前；在场来客：高松灯。

<!-- node:day3.departure.f8b3eb435418.1 -->
节点：`day3.departure.f8b3eb435418.1`

【Live2D｜目标：高松灯 `tomori`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**高松灯**：“不影响。”

<!-- node:day3.departure.ddf4842adde5.1 -->
节点：`day3.departure.ddf4842adde5.1`

**旁白**：素世停住，手里握着针。

<!-- node:day3.departure.8be11906795c.1 -->
节点：`day3.departure.8be11906795c.1`

**旁白**：高松灯看看那根线，又看看她。

<!-- node:day3.departure.7ef470a0ab65.1 -->
节点：`day3.departure.7ef470a0ab65.1`

【Live2D｜目标：高松灯 `tomori`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**高松灯**：“如果你方便。”

<!-- node:day3.departure.51b6b902e35f.1 -->
节点：`day3.departure.51b6b902e35f.1`

**旁白**：素世在门边坐下，补了几针。白袍上残留的气味让她偏了偏头，线仍一针接一针穿过去。高松灯站着，没催她。

#### 第八场 留在桌上的名字

时空：当下 · 入夜 · 茶馆门前；在场来客：长崎素世。

<!-- node:day3.departure.50ac82792e45.1 -->
节点：`day3.departure.50ac82792e45.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“这个结摸得到。你走的时候要是松了，可以自己拉紧。”

<!-- node:day3.departure.4f150a513e04.1 -->
节点：`day3.departure.4f150a513e04.1`

**旁白**：高松灯照她说的摸了一次。

#### 第八场 留在桌上的名字

时空：当下 · 入夜 · 茶馆门前；在场来客：高松灯。

<!-- node:day3.departure.01026c29cfc1.1 -->
节点：`day3.departure.01026c29cfc1.1`

【Live2D｜目标：高松灯 `tomori`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**高松灯**：“谢谢。”

<!-- node:day3.departure.b8e970d49281.1 -->
节点：`day3.departure.b8e970d49281.1`

**旁白**：立希递来乐奈的驿站记号，等高松灯抄完，用手指遮住茶馆这一段。她们约好在外围交纸件、核回执；紧急警讯只收不回。高松灯看了一眼被遮住的位置，把笔合上。

<!-- node:day3.departure.a82873e50a9b.1 -->
节点：`day3.departure.a82873e50a9b.1`

**旁白**：高松灯出门时，手还按在那处新补的衣角。走下台阶，她回头。

<!-- node:day3.departure.0d2ba062fc4b.1 -->
节点：`day3.departure.0d2ba062fc4b.1`

**旁白**：立希已经把杯子放入水里，一只一只洗。她抬头，高松灯就将手放下，轻轻点了一下头。

### 第三日 明天不必这么苦 · 写手账前

序列：`day3.before-journal`

#### 第九场 不要替她写完

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:day3.before-journal.2edf35ab34dd.1 -->
节点：`day3.before-journal.2edf35ab34dd.1`

**旁白**：立希把签字副本夹进薄册，记下高松灯承认的事。翻到下一页，她写铜扣，写‘放松’，最后把这个词划了一道，又写了一遍。

<!-- node:day3.before-journal.5afacea4e49f.1 -->
节点：`day3.before-journal.5afacea4e49f.1`

**旁白**：手账提示，那句‘放松’，你还记得多少？今天坐在桌前的人，有哪些事必须自己回答？

### 第三日 明天不必这么苦 · 写手账后

序列：`day3.after-journal`

#### 今日手记

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:day3.after-journal.e5e0e572f0c4.1 -->
节点：`day3.after-journal.e5e0e572f0c4.1`

**出现条件：状态 `tomori_resolved` = `true`。**

**旁白**：立希系紧册绳时，手指忽然按出一段熟悉的扣带节奏。她低头，记起后室柴架更深处还有一块能掀开的隔板。位置尚模糊，隔板下面的重量却很清楚。

<!-- node:day3.after-journal.c248b3889698.1 -->
节点：`day3.after-journal.c248b3889698.1`

**出现条件：状态 `tomori_resolved` = `true`。**

**旁白**：她画下柴架，笔尖移到隔板下面，停住了。那一块没有画完。

<!-- node:day3.after-journal.932c2dc9bf5f.1 -->
节点：`day3.after-journal.932c2dc9bf5f.1`

**出现条件：当日调茶评级为 B 或 C。**

**旁白**：她系绳时停住，掌心像压着一块沉重的冷金属。她沿后室找了一遍，没有找到足以认定的位置，只在纸边写下扣带二字。

<!-- node:day3.after-journal.ce4bb2661e99.1 -->
节点：`day3.after-journal.ce4bb2661e99.1`

**旁白**：夜里，她梦到爱音洗杯。爱音背对着她，头发松松束起，一侧袖子卷得太高。

#### 今日手记

时空：当下 · 茶舍；在场来客：千早爱音。

<!-- node:day3.after-journal.b191fc95da03.1 -->
节点：`day3.after-journal.b191fc95da03.1`

【Live2D｜目标：千早爱音 `anon`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**千早爱音**：“你那只杯底还有茶叶。”

<!-- node:day3.after-journal.7e60a5972927.1 -->
节点：`day3.after-journal.7e60a5972927.1`

**旁白**：立希要去拿另一块布，手伸出去，碰到冰凉的墙。

<!-- node:day3.after-journal.a54326c09e5b.1 -->
节点：`day3.after-journal.a54326c09e5b.1`

**旁白**：她醒来，手还贴着墙。床边没有水声。立希坐到指尖不再发冷，才把那只手收进被里。

<!-- node:day3.after-journal.9639eecaf823.1 -->
节点：`day3.after-journal.9639eecaf823.1`

**旁白**：远处曲江仍亮着游赏的灯，水上的光连成一片。立希望着那一片亮处，迟迟没有闭眼。

### 第四日 门开以后 · 开场（第一日含序章）

序列：`day4.opening`

#### 第一场 今天摆三只杯子

时空：当下 · 第四日傍晚 · 前堂；在场来客：长崎素世。

<!-- node:day4.opening.87255a628b8c.1 -->
节点：`day4.opening.87255a628b8c.1`

**旁白**：素世端来第三只杯子，摆上亲手做的杯垫。杯口偏了些，她伸手想转正，最后只把自己的杯子挪近。

<!-- node:day4.opening.8e1f51908d7a.1 -->
节点：`day4.opening.8e1f51908d7a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“等人？”

<!-- node:day4.opening.15ff14a0a876.1 -->
节点：`day4.opening.15ff14a0a876.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“没有。今天想这样摆。”

<!-- node:day4.opening.ef759b0e481d.1 -->
节点：`day4.opening.ef759b0e481d.1`

**旁白**：立希看了一眼，去给她添水。

<!-- node:day4.opening.909d75cb3852.1 -->
节点：`day4.opening.909d75cb3852.1`

**旁白**：檐边破碗积满了水，碗底那圈旧泥还没干。立希端出去倒，素世跟到门边，拽住雨棚松开的布角。

<!-- node:day4.opening.7530cb019a0f.1 -->
节点：`day4.opening.7530cb019a0f.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“那里松了。天气好一点，我可以补。”

<!-- node:day4.opening.f3f97c1bd55d.1 -->
节点：`day4.opening.f3f97c1bd55d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“得搬梯子。”

<!-- node:day4.opening.fc267f2589d9.1 -->
节点：`day4.opening.fc267f2589d9.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“你扶一下就好。”

<!-- node:day4.opening.3e9269c3195c.1 -->
节点：`day4.opening.3e9269c3195c.1`

**旁白**：立希答应，记着把梯子从后室移出来。

<!-- node:day4.opening.8e6527133ace.1 -->
节点：`day4.opening.8e6527133ace.1`

**旁白**：柜里仍放着前三日留下的物件：乐奈未拆的信，附着患者便笺的签字副本，还有三张新配方。立希从各不相同的字迹上看过去，把柜门留了一道缝。

<!-- node:day4.opening.9b480f7911de.1 -->
节点：`day4.opening.9b480f7911de.1`

**旁白**：子午道旧支线上响起脚步，近了又停。来客在灯下摘掉黑金属头盔，湿发贴在颊边。她关断腰间的虎首权限器，确认一次，再确认一次，才装进屏蔽封套。

<!-- node:day4.opening.af80e0edd2a4.1 -->
节点：`day4.opening.af80e0edd2a4.1`

**旁白**：等最后一点联网光灭了，她才抬手敲门。

#### 第二场 那一下开门声

时空：当下 · 茶馆前堂；在场来客：丰川祥子。

<!-- node:day4.opening.fdf6d76fc047.1 -->
节点：`day4.opening.fdf6d76fc047.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“打扰了。我想问一只旧茶盏。”

<!-- node:day4.opening.2eadb866aad0.1 -->
节点：`day4.opening.2eadb866aad0.1`

**旁白**：立希让她进来。她垫好干布，把茶盏放在信上，又将日志和展陈抄件分到两侧。纸边才齐，她手背带过一点水，又重新擦了一遍。

<!-- node:day4.opening.c83147efbca4.1 -->
节点：`day4.opening.c83147efbca4.1`

**旁白**：祥子抬头看灯。

<!-- node:day4.opening.677e4b379ac9.1 -->
节点：`day4.opening.677e4b379ac9.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“我找这个地方，找了很久。”

<!-- node:day4.opening.3a702119a3b3.1 -->
节点：`day4.opening.3a702119a3b3.1`

**旁白**：她为取下腰间被封套卡住的扣环，轻轻拉动虎首外壳。金属片错开，一声极短的响。

<!-- node:day4.opening.d22bd8da8ce4.1 -->
节点：`day4.opening.d22bd8da8ce4.1`

**旁白**：立希忽然站起。

<!-- node:day4.opening.58b1384fd707.1 -->
节点：`day4.opening.58b1384fd707.1`

**旁白**：桌上的杯子翻倒，茶水漫过干布。刀从灶台边滑入她手里，刃尖停在桌前。

<!-- node:day4.opening.6d3e32f15ad6.1 -->
节点：`day4.opening.6d3e32f15ad6.1`

**旁白**：素世退到侧门，手里还拿着尚未放下的水壶。

<!-- node:day4.opening.c9e26c208729.1 -->
节点：`day4.opening.c9e26c208729.1`

**旁白**：祥子没有去碰虎首。她慢慢抬起双手，放到立希看得见的地方。

<!-- node:day4.opening.176c0c3fc6e6.1 -->
节点：`day4.opening.176c0c3fc6e6.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“门是你开的。”

<!-- node:day4.opening.8b765e9d2552.1 -->
节点：`day4.opening.8b765e9d2552.1`

**旁白**：祥子的视线从刀移到立希握刀的手。嘴唇动了一下，原本摊开的手指忽然蜷起。

<!-- node:day4.opening.c7e76db16583.1 -->
节点：`day4.opening.c7e76db16583.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“你……”

<!-- node:day4.opening.fc4b2fff9c80.1 -->
节点：`day4.opening.fc4b2fff9c80.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“看着我。”

<!-- node:day4.opening.bf2653ab0f23.1 -->
节点：`day4.opening.bf2653ab0f23.1`

**旁白**：祥子抬眼，仔细看她的脸。她几次要开口，都停在那一个字上。

<!-- node:day4.opening.21dde207c83b.1 -->
节点：`day4.opening.21dde207c83b.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“那扇门用我的身份开启。开启时，我的意识被夺走了。”

<!-- node:day4.opening.ffef391d99af.1 -->
节点：`day4.opening.ffef391d99af.1`

**旁白**：立希刀尖没有放低。

<!-- node:day4.opening.4695417c76ca.1 -->
节点：`day4.opening.4695417c76ca.1`

**旁白**：祥子吸了很浅的一口气。

<!-- node:day4.opening.5dd89b184d6e.1 -->
节点：`day4.opening.5dd89b184d6e.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“后来我醒着。我看见她们被带走，没有阻止。”

<!-- node:day4.opening.93b3573ed2fe.1 -->
节点：`day4.opening.93b3573ed2fe.1`

**旁白**：手指开始发颤。祥子将手摊得更平，连袖口也往后退了一点。

### 第四日 门开以后 · 观察旧物

序列：`day4.observation`

#### 第四场 不属于她的指令

时空：当下 · 茶馆桌边；在场来客：丰川祥子。

<!-- node:day4.observation.55e08ff5cdd0.1 -->
节点：`day4.observation.55e08ff5cdd0.1`

**旁白**：权限日志保留一段外部注入的通道痕迹。指令已被系统接受，祥子的自主反馈仍处于断开状态。

<!-- node:day4.observation.8966e6a8d44f.1 -->
节点：`day4.observation.8966e6a8d44f.1`

**旁白**：立希指尖停在那一行。颈后接口像被什么刺了一下，她记起战甲诊断在视野角落跳过的同类标记，却想不起完整画面。

<!-- node:day4.observation.95a8d241c9c0.1 -->
节点：`day4.observation.95a8d241c9c0.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“这行，现场也出现过。”

<!-- node:day4.observation.24cfbcd0d013.1 -->
节点：`day4.observation.24cfbcd0d013.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**丰川祥子**：“护卫诊断会留本地残片。我的身份打开门，你那边会先收到来源。”

<!-- node:day4.observation.844250f40052.1 -->
节点：`day4.observation.844250f40052.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“上面写着你的名字。”

<!-- node:day4.observation.bcc7af44c870.1 -->
节点：`day4.observation.bcc7af44c870.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**丰川祥子**：“是。”

<!-- node:day4.observation.ec8a004272f6.1 -->
节点：`day4.observation.ec8a004272f6.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“可后面还有一条通道。”

<!-- node:day4.observation.e7edb19c676d.1 -->
节点：`day4.observation.e7edb19c676d.1`

**旁白**：祥子从装置转向说起，接着是暮鼓中断、通路关闭。立希在记得的地方按一下纸，在另一处摇头。祥子停下重说，素世添来一张空纸，把对不上的两段记在两边。

<!-- node:day4.observation.6edc4e9c51e9.1 -->
节点：`day4.observation.6edc4e9c51e9.1`

**旁白**：展陈抄件上的复城文字，旁边夹着香积寺附近战斗的地点说明。立希将它移开，露出丹凤门日志的标题。

<!-- node:day4.observation.b54d50f81353.1 -->
节点：`day4.observation.b54d50f81353.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“这两张不是一回事。”

<!-- node:day4.observation.8ba3b7efed39.1 -->
节点：`day4.observation.8ba3b7efed39.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**丰川祥子**：“香积寺那场古战在城南。丹凤门这份，是后来的权限记录。展陈把它们排在一起，翻过这一页，就写‘长安恢复如常’。”

<!-- node:day4.observation.a705ab536584.1 -->
节点：`day4.observation.a705ab536584.1`

**旁白**：她看着旧茶盏。

<!-- node:day4.observation.b3cb049671a1.1 -->
节点：`day4.observation.b3cb049671a1.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**丰川祥子**：“人丢在哪里，没有写。”

<!-- node:day4.observation.6161bbf45d9e.1 -->
节点：`day4.observation.6161bbf45d9e.1`

**旁白**：转接页另签着机构档案的来源。爱音的旧身份旁，列着带离时段和裂隙设施接触告警。立希顺着那一行看到‘处置状态’，指尖再往右，只碰到空白的纸。

<!-- node:day4.observation.1ba974e157f8.1 -->
节点：`day4.observation.1ba974e157f8.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你看见她被推进去？”

<!-- node:day4.observation.5716bbd037e6.1 -->
节点：`day4.observation.5716bbd037e6.1`

**旁白**：祥子摇头。

<!-- node:day4.observation.5caf7aaf9375.1 -->
节点：`day4.observation.5caf7aaf9375.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**丰川祥子**：“我只看见她们把你们分开。这张是后来从档案里找到的。到我手里以前，经了谁的手，我还没查全。”

<!-- node:day4.observation.21c4de6c18b4.1 -->
节点：`day4.observation.21c4de6c18b4.1`

**旁白**：立希摊开记事本，把分开时的衣袖和手的位置指给她看。几个残片能接上，到了那一行空白，两个人都没有继续。

<!-- node:day4.observation.83bde266b1a2.1 -->
节点：`day4.observation.83bde266b1a2.1`

**旁白**：她把刀往后移了一点。

<!-- node:day4.observation.36b1dd7631d8.1 -->
节点：`day4.observation.36b1dd7631d8.1`

**旁白**：祥子缓缓呼出气，拾起布又擦杯沿。已经干了的地方被她擦过两次，布角开始发皱。

<!-- node:day4.observation.8bcfa159363c.1 -->
节点：`day4.observation.8bcfa159363c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“你醒来以后，看见谁？”

<!-- node:day4.observation.d0fbc76cef74.1 -->
节点：`day4.observation.d0fbc76cef74.1`

**旁白**：祥子的指尖停在杯上。

### 第四日 门开以后 · 桌边交谈

序列：`day4.conversation`

#### 第三场 先把刀放到够得到的地方

时空：当下 · 茶舍；在场来客：丰川祥子。

<!-- node:day4.conversation.e7c119ca7158.1 -->
节点：`day4.conversation.e7c119ca7158.1`

**旁白**：立希的左手按住桌沿，胸口起伏得厉害。

<!-- node:day4.conversation.a4692b0092b6.1 -->
节点：`day4.conversation.a4692b0092b6.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“请先别收刀。记录在这里，你可以一页一页看。”

<!-- node:day4.conversation.fb5a68e773ba.1 -->
节点：`day4.conversation.fb5a68e773ba.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你想对到哪句才停？”

<!-- node:day4.conversation.9a0bdf3d07c7.1 -->
节点：`day4.conversation.9a0bdf3d07c7.1`

**旁白**：祥子垂了一下眼，又抬起来。

<!-- node:day4.conversation.b997a1a87c06.1 -->
节点：`day4.conversation.b997a1a87c06.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“醒来以后那段，也在里面。我不会把它抽走。”

<!-- node:day4.conversation.a3c5b2bd6f0e.1 -->
节点：`day4.conversation.a3c5b2bd6f0e.1`

**旁白**：立希将刀放到自己右手边，没收进鞘。

<!-- node:day4.conversation.ebe68f38e8a3.1 -->
节点：`day4.conversation.ebe68f38e8a3.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你退半步。”

<!-- node:day4.conversation.85ddd5cb96eb.1 -->
节点：`day4.conversation.85ddd5cb96eb.1`

**旁白**：祥子照做。她看见素世手里的壶快握不住，想去接，立希的手立即动了。

<!-- node:day4.conversation.b5c68f75fcde.1 -->
节点：`day4.conversation.b5c68f75fcde.1`

**旁白**：祥子停住。

<!-- node:day4.conversation.e928e909f8f6.1 -->
节点：`day4.conversation.e928e909f8f6.1`

**旁白**：素世自己把壶放到侧桌。过了一会儿，她取来几块镇纸，只放在桌边，等立希示意才走近。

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

**椎名立希**：“谁发的指令，你什么时候醒。分开说。”

<!-- node:day4.conversation.ae797525427b.1 -->
节点：`day4.conversation.ae797525427b.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `triangulate_evidence`。**

**旁白**：祥子转过日志，指尖按在原始时序旁，离纸上的字留着一线空隙。

<!-- node:day4.conversation.9c88a4185a3b.1 -->
节点：`day4.conversation.9c88a4185a3b.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `triangulate_evidence`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“这段从外部通道进来。再下一段，才是我恢复的记录。”

<!-- node:day4.conversation.a567d842abd5.1 -->
节点：`day4.conversation.a567d842abd5.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `harm_before_control`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“我看见你低头。你别先拿别的把它盖过去。”

<!-- node:day4.conversation.fa57031a4460.1 -->
节点：`day4.conversation.fa57031a4460.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `harm_before_control`。**

**旁白**：祥子看向桌上的茶水。

<!-- node:day4.conversation.0879b9adedb1.1 -->
节点：`day4.conversation.0879b9adedb1.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `harm_before_control`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“我记得。她还在看我，我先把眼睛移开了。我怕再看一眼，就不能装作没看见。”

<!-- node:day4.conversation.c2122ded0245.1 -->
节点：`day4.conversation.c2122ded0245.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `harm_before_control`。**

**旁白**：立希手指在刀柄旁缩紧。

<!-- node:day4.conversation.ca0bbcf3e9df.1 -->
节点：`day4.conversation.ca0bbcf3e9df.1`

**出现条件：在 `day4.conversation.choice-6` 选择 `harm_before_control`。**

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“现在看你那段指令。”

<!-- node:day4.conversation.957984477a3a.1 -->
节点：`day4.conversation.957984477a3a.1`

**旁白**：祥子把材料摊开，纸角参差着。她抬起手想整理，看见立希的手仍在刀边，便把手放回膝上。

### 第四日 门开以后 · 调茶前

序列：`day4.pre-brew`

#### 第五场 还没有凉的桂花

时空：当下 · 灶间与桌边；在场来客：丰川祥子。

<!-- node:day4.pre-brew.143a6fa65531.1 -->
节点：`day4.pre-brew.143a6fa65531.1`

**旁白**：立希重新起火。她将翻倒的杯子取走，把旧茶盏留在桌上。

<!-- node:day4.pre-brew.24e1149c722d.1 -->
节点：`day4.pre-brew.24e1149c722d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“要喝吗？”

<!-- node:day4.pre-brew.463d632e0d2f.1 -->
节点：`day4.pre-brew.463d632e0d2f.1`

**旁白**：祥子看向炉火，过了一会儿才转回立希。手中的布仍攥着。

<!-- node:day4.pre-brew.f674df8c9c8b.1 -->
节点：`day4.pre-brew.f674df8c9c8b.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“要。劳烦你……若你还愿意。”

<!-- node:day4.pre-brew.29f6979e60d6.1 -->
节点：`day4.pre-brew.29f6979e60d6.1`

**旁白**：立希打开茶柜，手在桂花罐边停了一会儿。第一日那张白茶配方就在旁边，她将纸角压平，腾出投茶的地方。罐口沾着一点花屑，擦了两次才掉。

<!-- node:day4.pre-brew.77910f1f7127.1 -->
节点：`day4.pre-brew.77910f1f7127.1`

**旁白**：祥子把桌上的空茶盏转正，却始终没将它转到自己习惯的角度。

<!-- node:day4.pre-brew.ae4e58fcbeef.1 -->
节点：`day4.pre-brew.ae4e58fcbeef.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“死源在场，负责清剿。霓克斯控制我们的意识。这两个代号我听见了，再往上的指令，我没有见过。”

<!-- node:day4.pre-brew.e95f179a5fff.1 -->
节点：`day4.pre-brew.e95f179a5fff.1`

**旁白**：她试着端杯，第一次没端起来。

<!-- node:day4.pre-brew.c604255d2d6d.1 -->
节点：`day4.pre-brew.c604255d2d6d.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“你还在打。她的咒光已经接不上了。我那时……已经能动了。”

<!-- node:day4.pre-brew.deaa6c32ffd7.1 -->
节点：`day4.pre-brew.deaa6c32ffd7.1`

**旁白**：立希站在桌对面，没替她把杯子扶正。

### 第四日 门开以后 · 茶后与回忆

序列：`day4.post-tea`

#### 茶后的回应

时空：当下 · 茶舍；在场来客：丰川祥子。

<!-- node:day4.post-tea.3808cfbe9ffe.1 -->
节点：`day4.post-tea.3808cfbe9ffe.1`

**出现条件：当日调茶评级为 A。**

**旁白**：桂花香从茶里浮出来，与旧盏里的余味重叠。立希听见门响，眼前掠过诊断异常的字样。她伸手按住日志，指尖停在祥子恢复意识的那一行。

<!-- node:day4.post-tea.33b14ea09572.1 -->
节点：`day4.post-tea.33b14ea09572.1`

**出现条件：当日调茶评级为 B。**

**旁白**：茶香很近，门响却忽远忽近。祥子站在亮处，开门前发生了什么，立希怎么也看不清。她将日志拉到杯旁，一行一行看。

<!-- node:day4.post-tea.101c3933223b.1 -->
节点：`day4.post-tea.101c3933223b.1`

**出现条件：当日调茶评级为 C。**

**旁白**：立希尝到茶，胸口忽然发紧。祥子看见她的手在桌边找刀，立即放下自己手中的材料。

<!-- node:day4.post-tea.24c8e46c2a63.1 -->
节点：`day4.post-tea.24c8e46c2a63.1`

**出现条件：当日调茶评级为 C。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**丰川祥子**：“我先停。纸都在这里。”

<!-- node:day4.post-tea.6bf576bc7d93.1 -->
节点：`day4.post-tea.6bf576bc7d93.1`

**出现条件：当日调茶评级为 C。**

**旁白**：立希点一下头，握住椅背，没有再站着强撑。

#### 第六场 她伸手时还想回来

时空：过去 · 丹凤门外层；在场来客：千早爱音。

<!-- node:day4.post-tea.64b06d297136.1 -->
节点：`day4.post-tea.64b06d297136.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：出发前，爱音替立希扣好袖口。线有一点松，她用指尖压了压。

<!-- node:day4.post-tea.b86cc8b98f08.1 -->
节点：`day4.post-tea.b86cc8b98f08.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“回去换根线。这次你别说能用，磨坏了还得我拆。”

<!-- node:day4.post-tea.d4fbae1d9c48.1 -->
节点：`day4.post-tea.d4fbae1d9c48.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“还没断。”

<!-- node:day4.post-tea.e2e4464303e0.1 -->
节点：`day4.post-tea.e2e4464303e0.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**千早爱音**：“就是等它断了才麻烦。先答应，回来把袖子给我。”

<!-- node:day4.post-tea.4f4ac6627af6.1 -->
节点：`day4.post-tea.4f4ac6627af6.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音把线头藏进袖口，在她手背拍了一下。立希的手翻过来，短短碰住她的指尖，才松开。

<!-- node:day4.post-tea.394f34f89a29.1 -->
节点：`day4.post-tea.394f34f89a29.1`

**出现条件：当日调茶评级为 A。**

**旁白**：丹凤门外层的权限灯逐盏转绿。门里没有风，只有送风口均匀的冷气。立希跨过去，让爱音走在自己内侧。

<!-- node:day4.post-tea.a2bb71fcf460.1 -->
节点：`day4.post-tea.a2bb71fcf460.1`

**出现条件：当日调茶评级为 A。**

**旁白**：下一段通路没有照约定亮起。战甲视野角落划过一条外部通道标记，太快，她只看见权限源写着祥子的名字。

<!-- node:day4.post-tea.2b090fb85c3b.1 -->
节点：`day4.post-tea.2b090fb85c3b.1`

**出现条件：当日调茶评级为 A。**

**旁白**：死士从封闭出口两侧出现。

<!-- node:day4.post-tea.9dcf392c2db1.1 -->
节点：`day4.post-tea.9dcf392c2db1.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希拔刀，将爱音向后推。爱音扶住她的肩侧站稳，咒光随即越过去，抵住正在落下的门板。门只停了片刻，她已转头去找另一条路。

<!-- node:day4.post-tea.307e4af8f13b.1 -->
节点：`day4.post-tea.307e4af8f13b.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：惊讶 `surprised`｜动作：`Behavior_surprised`｜表情：无独立表情标签】

**千早爱音**：“往左！”

<!-- node:day4.post-tea.e3996d0f8ea4.1 -->
节点：`day4.post-tea.e3996d0f8ea4.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希转过去，左侧通路却已经封死。她回头找祥子，祥子站在灯下，身体僵得像还没收到自己的动作。

<!-- node:day4.post-tea.4283cc0eaad2.1 -->
节点：`day4.post-tea.4283cc0eaad2.1`

**出现条件：当日调茶评级为 A。**

**旁白**：一声指令截断暮鼓。战甲的肩侧失去回应，立希被撞得跪下，刀撑住地面。

<!-- node:day4.post-tea.1d3c0459cc98.1 -->
节点：`day4.post-tea.1d3c0459cc98.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音拉她，咒光沿指间断续闪烁。

<!-- node:day4.post-tea.a823b2394bb0.1 -->
节点：`day4.post-tea.a823b2394bb0.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：千早爱音 `anon`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**千早爱音**：“起来。我能撑。”

<!-- node:day4.post-tea.1771dd306b5b.1 -->
节点：`day4.post-tea.1771dd306b5b.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音的手在抖，仍拽着她往上拉。立希借力站起，挡住迎来的冲击。爱音贴在她背后，两个人都没能站直。

<!-- node:day4.post-tea.89879f74eb1e.1 -->
节点：`day4.post-tea.89879f74eb1e.1`

**出现条件：当日调茶评级为 A。**

**旁白**：祥子的手动了。她看向立希，又看向持械者，掌心攥紧。立希等她抬起来，那只手却慢慢松开，垂回身侧。

<!-- node:day4.post-tea.b93df40de07f.1 -->
节点：`day4.post-tea.b93df40de07f.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希直直望着她。

<!-- node:day4.post-tea.cb32e3b11588.1 -->
节点：`day4.post-tea.cb32e3b11588.1`

**出现条件：当日调茶评级为 A。**

**旁白**：祥子低下了头。

<!-- node:day4.post-tea.be5e27b501f0.1 -->
节点：`day4.post-tea.be5e27b501f0.1`

**出现条件：当日调茶评级为 A。**

**旁白**：战甲一处扣带崩开。爱音的声音很近，喊了立希的名字。随后是失去平衡的地面，被收走的刀，以及一道挡住她视线的白光。

#### 第六场 她伸手时还想回来

时空：过去 · 被捕后的分离处；在场来客：千早爱音。

<!-- node:day4.post-tea.cc10f4a51b0b.1 -->
节点：`day4.post-tea.cc10f4a51b0b.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希的手被扣住，只能往前探一点。爱音被拉向另一边，转过身，伸手来够她。

<!-- node:day4.post-tea.343f96537f02.1 -->
节点：`day4.post-tea.343f96537f02.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希的指尖擦过爱音的袖口。布从指缝里滑开，她把手伸得更远，腕上的扣带却又紧了一格。

<!-- node:day4.post-tea.304eead0df87.1 -->
节点：`day4.post-tea.304eead0df87.1`

**出现条件：当日调茶评级为 A。**

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“爱音！”

<!-- node:day4.post-tea.c1ecf8541a1b.1 -->
节点：`day4.post-tea.c1ecf8541a1b.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音的嘴动了。声音被门压住，只剩她用力往前伸的手。

#### 第六场 她伸手时还想回来

时空：过去 · 裂隙设施；在场来客：无（舞台只保留立希）。

<!-- node:day4.post-tea.8241f182d093.1 -->
节点：`day4.post-tea.8241f182d093.1`

**出现条件：当日调茶评级为 A。**

**旁白**：冷光不像城里的灯，有一侧始终不落在地上。立希视线低而模糊，身体被固定，抬不起头。

<!-- node:day4.post-tea.c955a1fa26b7.1 -->
节点：`day4.post-tea.c955a1fa26b7.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音在那片光前挣了一下。有人推她，她转身，目光向立希的方向找来。

<!-- node:day4.post-tea.ed6ccc3bcf84.1 -->
节点：`day4.post-tea.ed6ccc3bcf84.1`

**出现条件：当日调茶评级为 A。**

**旁白**：爱音张着嘴急促地喘气，伸出的手几次抓空，仍向立希这边够。

<!-- node:day4.post-tea.90096dda50ce.1 -->
节点：`day4.post-tea.90096dda50ce.1`

**出现条件：当日调茶评级为 A。**

**旁白**：立希用尽力气往前，束缚带收得更紧。

<!-- node:day4.post-tea.9a80f37ce3db.1 -->
节点：`day4.post-tea.9a80f37ce3db.1`

**出现条件：当日调茶评级为 A。**

**旁白**：那只手越过光的边缘，消失了。

<!-- node:day4.post-tea.928067db3078.1 -->
节点：`day4.post-tea.928067db3078.1`

**出现条件：当日调茶评级为 A。**

**旁白**：设备的提示音照旧响起。立希等着那只手再伸出来，眼前却只剩冷光。

#### 第六场 她伸手时还想回来

时空：过去 · 丹凤门外层；在场来客：千早爱音。

<!-- node:day4.post-tea.79a3aca48983.1 -->
节点：`day4.post-tea.79a3aca48983.1`

**出现条件：当日调茶评级为 B。**

**旁白**：权限门亮起来，随后关闭。爱音拉住她，手很烫。再抬眼时，祥子已经能看过来，却慢慢低下了头。

<!-- node:day4.post-tea.84be29f4b701.1 -->
节点：`day4.post-tea.84be29f4b701.1`

**出现条件：当日调茶评级为 B。**

**旁白**：画面断开，只有被分开时一截松掉的袖口。冷光前，一只手向她伸，来不及握住便不见。

<!-- node:day4.post-tea.b7e9dbfc7cd3.1 -->
节点：`day4.post-tea.b7e9dbfc7cd3.1`

**出现条件：当日调茶评级为 B。**

**旁白**：再往前就断了。立希看不见谁发过开门的指令，只好从记住的响声退回那几行日志，重新找诊断中的异常。

#### 第六场 她伸手时还想回来

时空：过去 · 丹凤门外层；在场来客：无（舞台只保留立希）。

<!-- node:day4.post-tea.47dfc0f62dfd.1 -->
节点：`day4.post-tea.47dfc0f62dfd.1`

**出现条件：当日调茶评级为 C。**

**旁白**：她的肩上压着沉重的战甲，掌心一直在向前伸。光亮一次，铜扣收紧，手指便失去力气。

<!-- node:day4.post-tea.8de7d3990b91.1 -->
节点：`day4.post-tea.8de7d3990b91.1`

**出现条件：当日调茶评级为 C。**

**旁白**：她记得自己一直在等，等到对面的人移开眼。那张脸近了又散，纸上的名字再清楚，眼前也没有多出一个画面。

#### 第六场 她伸手时还想回来

时空：当下 · 茶舍；在场来客：丰川祥子。

<!-- node:day4.post-tea.6101e79edd47.1 -->
节点：`day4.post-tea.6101e79edd47.1`

**旁白**：立希攥着现在的袖口，拇指在内侧来回摩挲，直到布皱成一团。

<!-- node:day4.post-tea.943d9d9e3ed4.1 -->
节点：`day4.post-tea.943d9d9e3ed4.1`

**旁白**：她一根一根松开手指。

<!-- node:day4.post-tea.14a0cd075043.1 -->
节点：`day4.post-tea.14a0cd075043.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你醒着看过来。”

<!-- node:day4.post-tea.4b7565c4392a.1 -->
节点：`day4.post-tea.4b7565c4392a.1`

**旁白**：祥子将手放回膝上。

<!-- node:day4.post-tea.bcc7af44c870.1 -->
节点：`day4.post-tea.bcc7af44c870.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“是。”

<!-- node:day4.post-tea.3ff01c44fd7a.1 -->
节点：`day4.post-tea.3ff01c44fd7a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你知道我在等。”

<!-- node:day4.post-tea.666999116175.1 -->
节点：`day4.post-tea.666999116175.1`

**旁白**：祥子过了很久才点头。

<!-- node:day4.post-tea.99fb494ac1e9.1 -->
节点：`day4.post-tea.99fb494ac1e9.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**丰川祥子**：“我知道。只要不抬头，她们就还没叫到我。我那时一直在等你别再看我。”

<!-- node:day4.post-tea.9793ce8be3ea.1 -->
节点：`day4.post-tea.9793ce8be3ea.1`

**旁白**：立希垂眼看日志，随后把它放到一边。

<!-- node:day4.post-tea.eecfb0b2bb2f.1 -->
节点：`day4.post-tea.eecfb0b2bb2f.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“开门那一段，我改。”

<!-- node:day4.post-tea.ed53c78a0c92.1 -->
节点：`day4.post-tea.ed53c78a0c92.1`

**旁白**：祥子的呼吸轻轻一滞。

<!-- node:day4.post-tea.cfc9fb8441d1.1 -->
节点：`day4.post-tea.cfc9fb8441d1.1`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你低头那一段，我留着。”

<!-- node:day4.post-tea.79c0e6d7a9df.1 -->
节点：`day4.post-tea.79c0e6d7a9df.1`

**旁白**：祥子没有再伸手整理茶盏。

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

**椎名立希**：“开门的事，我不会再冤你。可你一坐在这里，我就想起她被带走的时候。”

<!-- node:day4.post-tea.79d12f2469f2.1 -->
节点：`day4.post-tea.79d12f2469f2.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `not_yet_forgiven`。**

**旁白**：祥子看向刚才自己站过的半步之外。

<!-- node:day4.post-tea.3e0e10c5e678.1 -->
节点：`day4.post-tea.3e0e10c5e678.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `not_yet_forgiven`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我不能原谅。”

<!-- node:day4.post-tea.c75467a93142.1 -->
节点：`day4.post-tea.c75467a93142.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `not_yet_forgiven`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“好。我坐远些。”

<!-- node:day4.post-tea.bc0347330b7d.1 -->
节点：`day4.post-tea.bc0347330b7d.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `not_yet_forgiven`。**

**旁白**：她从椅子上起身，坐到更远一点的位置。茶还留在原处，她没要求端过去。

<!-- node:day4.post-tea.f79a22b87549.1 -->
节点：`day4.post-tea.f79a22b87549.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

**旁白**：立希将空着的椅子往桌边拉了一点。

<!-- node:day4.post-tea.2180d2cd7cad.1 -->
节点：`day4.post-tea.2180d2cd7cad.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你先坐。我愿意再听。哪天听不下去，我会让你走。”

<!-- node:day4.post-tea.e0cd44d045bb.1 -->
节点：`day4.post-tea.e0cd44d045bb.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“到时候请直说。我会走。”

<!-- node:day4.post-tea.ce5befce09f1.1 -->
节点：`day4.post-tea.ce5befce09f1.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“那些没找到的，别停。”

<!-- node:day4.post-tea.2c46c3d1671d.1 -->
节点：`day4.post-tea.2c46c3d1671d.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“我会找。”

<!-- node:day4.post-tea.b355e15b4837.1 -->
节点：`day4.post-tea.b355e15b4837.1`

**出现条件：在 `day4.post-tea.choice-7` 选择 `try_to_forgive`。**

**旁白**：祥子坐回椅边，捧起凉茶，喝得很慢。立希的手在热水壶旁停了一下，还是收回来，坐在了桌子的另一端。

<!-- node:day4.post-tea.0bd841b1e36f.1 -->
节点：`day4.post-tea.0bd841b1e36f.1`

**旁白**：祥子指向旧盏下那封信。

<!-- node:day4.post-tea.8ba4932504ba.1 -->
节点：`day4.post-tea.8ba4932504ba.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“还有这个。你愿意看吗？”

<!-- node:day4.post-tea.568fe77eee28.1 -->
节点：`day4.post-tea.568fe77eee28.1`

**旁白**：立希望着封口，点头。祥子先将旧盏翻过来，盏底的字已被摩擦磨浅。

<!-- node:day4.post-tea.8acf9f2d1a34.1 -->
节点：`day4.post-tea.8acf9f2d1a34.1`

**旁白**：灯亮着，就还有回来的人。

<!-- node:day4.post-tea.fdf420fb0f2f.1 -->
节点：`day4.post-tea.fdf420fb0f2f.1`

**旁白**：立希的拇指沿盏底走了一圈，没去摸信。

<!-- node:day4.post-tea.a546d424338f.1 -->
节点：`day4.post-tea.a546d424338f.1`

**旁白**：祥子指给她看封套上的旧寄存签，日期早于那次行动，与另外保存的寄存编号能够对照。

<!-- node:day4.post-tea.ac01425ce815.1 -->
节点：`day4.post-tea.ac01425ce815.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“看这个日期。寄存编号也对得上，在出事以前。我曾以为是她后来送来的……这张签让我又查了一遍。”

<!-- node:day4.post-tea.45ec6c0e30ae.1 -->
节点：`day4.post-tea.45ec6c0e30ae.1`

**旁白**：她将信铺到桌面。

<!-- node:day4.post-tea.82ebd7f8d484.1 -->
节点：`day4.post-tea.82ebd7f8d484.1`

**旁白**：纸展开时带着旧折痕。寄存签上的日期，是伏击以前。

<!-- node:day4.post-tea.5879f5370803.1 -->
节点：`day4.post-tea.5879f5370803.1`

**旁白**：祥子。

<!-- node:day4.post-tea.85391e15ec50.1 -->
节点：`day4.post-tea.85391e15ec50.1`

**旁白**：杯子若到了你那里，替我看看盏底。她总说缺一点也能用，叫她换一只，比跟人讨债还难。你先替我收好，别让她拿去垫桌脚。

<!-- node:day4.post-tea.7605480916af.1 -->
节点：`day4.post-tea.7605480916af.1`

**旁白**：有些事不敢全写进一本手账。我在茶里、在用过的旧物上留了一些，能留下多少，自己也没把握。你若遇见令百花重新于长安绽放之人，就把这些日子编成歌，唱给茶馆里愿意听的人。唱不好也没关系，别把吵架的地方都删了。

<!-- node:day4.post-tea.98569b2720a6.1 -->
节点：`day4.post-tea.98569b2720a6.1`

**旁白**：不过，先别急着把名字往她身上套。她这个人，一听见有人等，就顾不上自己的那杯茶。让她坐稳喝完，问过她愿不愿意，再交那盏灯。

<!-- node:day4.post-tea.9a5a72e83234.1 -->
节点：`day4.post-tea.9a5a72e83234.1`

**旁白**：祥子，我还是把这件事托给你。有些话，当面总是说岔。这回写在这里，你别又收得太整齐，舍不得拿出来。往后若有难处，来坐一坐，先敲门也行。

<!-- node:day4.post-tea.8f3f1ad6c872.1 -->
节点：`day4.post-tea.8f3f1ad6c872.1`

**旁白**：千早爱音。

<!-- node:day4.post-tea.38f1f2e46ec7.1 -->
节点：`day4.post-tea.38f1f2e46ec7.1`

**旁白**：立希读到署名，把信翻回去，又看了一遍‘别把吵架的地方都删了’。嘴角动了一下，没能笑出来。

<!-- node:day4.post-tea.0c12d6095772.1 -->
节点：`day4.post-tea.0c12d6095772.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“我找了数年，总以为还差一个人。你拔刀时，我才开始不敢往下想。”

<!-- node:day4.post-tea.3844687ff91e.1 -->
节点：`day4.post-tea.3844687ff91e.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“你现在怎么知道？”

<!-- node:day4.post-tea.9117b8bba86a.1 -->
节点：`day4.post-tea.9117b8bba86a.1`

**旁白**：祥子看看侧桌上的杯垫，再看乐奈的信和压着便笺的签字页。

<!-- node:day4.post-tea.80aa07993db9.1 -->
节点：`day4.post-tea.80aa07993db9.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“她说你总不肯换坏了的东西，说完又补一句，怕我以为你吝啬。你的名字、握刀的手，还有关门前先看别人站在哪里……我记得她讲过那么多，却没有早认出来。”

<!-- node:day4.post-tea.a50c10d9fa34.1 -->
节点：`day4.post-tea.a50c10d9fa34.1`

**旁白**：她将信往立希那边推近，没有放进她手里。

<!-- node:day4.post-tea.7d40b89d6ff7.1 -->
节点：`day4.post-tea.7d40b89d6ff7.1`

【Live2D｜目标：丰川祥子 `sakiko`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**丰川祥子**：“她托我找的就是你。灯在这里。你若不接，我也没有别的话能拿来劝。”

<!-- node:day4.post-tea.417cff507515.1 -->
节点：`day4.post-tea.417cff507515.1`

**旁白**：立希从头又读了一遍。字句还是那种口气，仿佛爱音只在隔壁，正等着她回嘴。她翻过封套，日期仍停在那一夜以前。

<!-- node:day4.post-tea.59e04b16fb82.1 -->
节点：`day4.post-tea.59e04b16fb82.1`

**旁白**：她把信折好，放回盏旁。

<!-- node:day4.post-tea.e16b71ee027b.1 -->
节点：`day4.post-tea.e16b71ee027b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我先收着。”

### 第四日 门开以后 · 来客离店

序列：`day4.departure`

#### 第八场 这一次让她把门关上

时空：当下 · 夜 · 茶馆门前；在场来客：丰川祥子。

<!-- node:day4.departure.9be7f0793c6d.1 -->
节点：`day4.departure.9be7f0793c6d.1`

**旁白**：祥子交出原始日志及读取说明，只带走副本。她戴头盔时，几次碰到腰间封套，确认它仍关着。

<!-- node:day4.departure.b7b196062724.1 -->
节点：`day4.departure.b7b196062724.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**丰川祥子**：“新证据交到驿站，写你的名字。我不来打扰。”

<!-- node:day4.departure.b1e36df0f1a6.1 -->
节点：`day4.departure.b1e36df0f1a6.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“从哪拿的，谁给的，都写上。我得接着找。”

<!-- node:day4.departure.bb64d580b35a.1 -->
节点：`day4.departure.bb64d580b35a.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**丰川祥子**：“好。”

<!-- node:day4.departure.55913a215824.1 -->
节点：`day4.departure.55913a215824.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**丰川祥子**：“找到新材料，我还能过来吗？”

<!-- node:day4.departure.c2f4cd76d78d.1 -->
节点：`day4.departure.c2f4cd76d78d.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

**旁白**：立希看了她片刻。

<!-- node:day4.departure.f4083494dfac.1 -->
节点：`day4.departure.f4083494dfac.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“先托信。我有时候不想见人。”

<!-- node:day4.departure.fe219cc55891.1 -->
节点：`day4.departure.fe219cc55891.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

【Live2D｜目标：丰川祥子 `sakiko`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**丰川祥子**：“我等回复。”

<!-- node:day4.departure.aae9c88e31a7.1 -->
节点：`day4.departure.aae9c88e31a7.1`

**旁白**：祥子从门里往外走，手搭到门沿，回头等了一下。立希点头，她才将门轻轻带上。

<!-- node:day4.departure.2037c9e3bf86.1 -->
节点：`day4.departure.2037c9e3bf86.1`

**旁白**：刀已经回到原处。立希站了好一会儿，没有去摸它。

<!-- node:day4.departure.59a81bacf8df.1 -->
节点：`day4.departure.59a81bacf8df.1`

**旁白**：素世取过先前收走的杯子。

#### 第八场 这一次让她把门关上

时空：当下 · 夜 · 茶馆门前；在场来客：长崎素世。

<!-- node:day4.departure.53923bd3f71b.1 -->
节点：`day4.departure.53923bd3f71b.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“我刚才害怕。”

<!-- node:day4.departure.21f59e9d41ff.1 -->
节点：`day4.departure.21f59e9d41ff.1`

**旁白**：立希看她的手，握得很稳。

<!-- node:day4.departure.100be4aa8178.1 -->
节点：`day4.departure.100be4aa8178.1`

【Live2D｜目标：椎名立希 `taki`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**椎名立希**：“我知道。”

<!-- node:day4.departure.d0b4350b630a.1 -->
节点：`day4.departure.d0b4350b630a.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：告别 `farewell`｜动作：`Behavior_farewell`｜表情：无独立表情标签】

**长崎素世**：“但那时候，我没有想换成别人的声音。”

<!-- node:day4.departure.f37b05d7b1f7.1 -->
节点：`day4.departure.f37b05d7b1f7.1`

**旁白**：素世把杯子放回托盘，摸了摸掌心压出的印子。她试着再握一下杯柄，随后端稳了它。

### 第四日 门开以后 · 写手账前

序列：`day4.before-journal`

#### 第九场 先写今天，再写明天

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:day4.before-journal.c15450565337.1 -->
节点：`day4.before-journal.c15450565337.1`

**旁白**：立希把开门和低头分成两行，旁边记下各自的来源。爱音那一页，她把能对上的残片与转接记录分开写；写到裂隙告警，后面的去向仍空着。

<!-- node:day4.before-journal.60dbbd36dc34.1 -->
节点：`day4.before-journal.60dbbd36dc34.1`

**旁白**：她把旧信的日期抄在页边，又抬头看了一次封套。相同的数字，核过第二遍还是一样。

<!-- node:day4.before-journal.4034ba0cc8b2.1 -->
节点：`day4.before-journal.4034ba0cc8b2.1`

**旁白**：手账提示，你确认了什么？又准备把哪些事留到以后？

### 第四日 门开以后 · 写手账后

序列：`day4.after-journal`

#### 今日手记

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:day4.after-journal.d9cac716f568.1 -->
节点：`day4.after-journal.d9cac716f568.1`

**旁白**：四张新纸排在柜里。立希将翘起的纸角抚平，指尖在空着的位置停了一会儿，合上柜门。

<!-- node:day4.after-journal.1165d77e953b.1 -->
节点：`day4.after-journal.1165d77e953b.1`

**旁白**：门边响起单向收讯器的短鸣。城南驿站的约定记号先到，随后是分段口讯。

<!-- node:day4.after-journal.3f3971d28b5e.1 -->
节点：`day4.after-journal.3f3971d28b5e.1`

**外围驿站口讯**：“曲江的纸收到了。人还在撤。医师的签字也在。回执留在南站，勿回报本处。”

<!-- node:day4.after-journal.c70313f31bb1.1 -->
节点：`day4.after-journal.c70313f31bb1.1`

**旁白**：声音中断。立希拿起乐奈留下的维护路，找到与高松灯说过的水路相接的一段。

<!-- node:day4.after-journal.22b401d1fd52.1 -->
节点：`day4.after-journal.22b401d1fd52.1`

**旁白**：素世站在门边，没问她是不是要走，只把刚晾干的布带递过来。

#### 今日手记

时空：当下 · 茶舍；在场来客：长崎素世。

<!-- node:day4.after-journal.34d4aca56cde.1 -->
节点：`day4.after-journal.34d4aca56cde.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**长崎素世**：“可以固定扣带。我做过同样的。”

<!-- node:day4.after-journal.e6c8fe104652.1 -->
节点：`day4.after-journal.e6c8fe104652.1`

**旁白**：立希接住。

<!-- node:day4.after-journal.a8efea7f232c.1 -->
节点：`day4.after-journal.a8efea7f232c.1`

**旁白**：夜雨终于落下来。她站在床边，没有躺下。

### 当前尾声 · 火警

序列：`epilogue.fire`

#### 火警响起以后

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.fire.001 -->
节点：`epilogue.fire.001`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：曲江的游赏乐声停了。游客已撤到隔离带外，值守者拦住想折回取押金的人。水系隔断的回执送到接应处，地下随后传来火警。

#### 火警响起以后

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.fire.002 -->
节点：`epilogue.fire.002`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：茶馆后室，联络器亮起。起火前的回执确认：驿站已收到一批罪证副本，住院者与守序妖族已撤出处置区。新口讯却只剩几段可辨的字：冷却层、还有人没出来。

<!-- node:epilogue.fire.003 -->
节点：`epilogue.fire.003`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“再发一次位置。”

<!-- node:epilogue.fire.004 -->
节点：`epilogue.fire.004`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希把听见的编号写下。第二次口讯没有接上，纸上留着半行空白。

<!-- node:epilogue.fire.005 -->
节点：`epilogue.fire.005`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：素世将水和干布放到门边，伸手按住路线纸。立希圈出听清的两个接点，另半行空着，谁也没替她填。

<!-- node:epilogue.fire.006 -->
节点：`epilogue.fire.006`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“有回话，我往驿站送。”

<!-- node:epilogue.fire.007 -->
节点：`epilogue.fire.007`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希将联络器放进贴身的衣袋，把纸上的路线折好。窗外的雨势没有减，门边已经放着出门要用的干布。

#### 火警响起以后

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.fire.008 -->
节点：`epilogue.fire.008`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：隔离门内，实验核心已经停机，空病房映着火光。门外最后一批撤离者沿维护通道走向地面。拒绝跟随高松灯的人，也由别的接应者带出；岔口亮着引路的灯。

### 当前尾声 · 并肩归来

序列：`epilogue.partner`

#### 一起回到茶馆

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.partner.001 -->
节点：`epilogue.partner.001`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：柴架下的隔板被掀开，旧战甲露出灰白的肩扣。立希按记起的顺序接上接口，右肩的旧伤先疼了起来。

<!-- node:epilogue.partner.002 -->
节点：`epilogue.partner.002`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“这里别硬拉。我替你系住。”

<!-- node:epilogue.partner.003 -->
节点：`epilogue.partner.003`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：素世将布带绕过闭不牢的扣。立希试着抬臂，重新调整刀鞘，没有再去拽受伤的肩。

<!-- node:epilogue.partner.004 -->
节点：`epilogue.partner.004`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“口讯说的是冷却层。先找那边的维护出口。”

<!-- node:epilogue.partner.005 -->
节点：`epilogue.partner.005`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：乐奈留下的路线与撤离图在旧驿站处接上。立希认出一段曾经走过的维护路，把不确定的支线折到背面。

#### 一起回到茶馆

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.partner.006 -->
节点：`epilogue.partner.006`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她在接应处核过灯号，沿撤离的人让出的窄路往里走。门框下有一道湿脚印，末端停着一角白袍。

#### 一起回到茶馆

时空：当下 · 深夜 · 曲江地下；在场来客：高松灯。

<!-- node:epilogue.partner.007 -->
节点：`epilogue.partner.007`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“高松灯。抬头。”

<!-- node:epilogue.partner.008 -->
节点：`epilogue.partner.008`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯抬眼，先看她身后的出口，又看见立希肩侧那条布带。她压住地面，试着往旁边挪。

<!-- node:epilogue.partner.009 -->
节点：`epilogue.partner.009`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“人都送出去了。名单也交了。”

<!-- node:epilogue.partner.010 -->
节点：`epilogue.partner.010`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“听见了。你跟我走。”

<!-- node:epilogue.partner.011 -->
节点：`epilogue.partner.011`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯没有伸手。火警盖过她第一次开口，立希蹲低些，听见她说还差最后一点。

<!-- node:epilogue.partner.012 -->
节点：`epilogue.partner.012`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“我留下，至少能把这里……”

<!-- node:epilogue.partner.013 -->
节点：`epilogue.partner.013`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“你那天也这样。说指标好了，就替人答应。现在连以后都替她们省了？”

<!-- node:epilogue.partner.014 -->
节点：`epilogue.partner.014`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯的手缩回袖里。立希握住膝侧的甲片，指节压得发白。地下的热风掠过两人之间，她仍没有起身离开。

<!-- node:epilogue.partner.015 -->
节点：`epilogue.partner.015`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“她们说不要继续。我写的是……症状加重。”

<!-- node:epilogue.partner.016 -->
节点：`epilogue.partner.016`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“那就回去听。她们要说什么，你活着听。”

<!-- node:epilogue.partner.017 -->
节点：`epilogue.partner.017`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她把手放到高松灯能碰到的地方。掌心沾着门上的灰，手指没有催促地动。

<!-- node:epilogue.partner.018 -->
节点：`epilogue.partner.018`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“我腿使不上力。”

<!-- node:epilogue.partner.019 -->
节点：`epilogue.partner.019`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“我抱你。你看着出口，告诉我哪边还能走。”

<!-- node:epilogue.partner.020 -->
节点：`epilogue.partner.020`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：高松灯点了头。立希抱起她，肩扣尖锐地响了一声。她稳住重心，等那阵疼过去，才迈出第一步。

<!-- node:epilogue.partner.021 -->
节点：`epilogue.partner.021`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：岔口有落下的铁架。高松灯伸手指向另一盏维护灯，立希借短暂的动力挪开挡路的架脚，抱着她从低处穿过。

<!-- node:epilogue.partner.022 -->
节点：`epilogue.partner.022`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：雨落到战甲上。接应者接住高松灯的手臂，立希仍托着她的膝弯，等担架放稳才松手。

<!-- node:epilogue.partner.023 -->
节点：`epilogue.partner.023`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：天亮前，高松灯躺上救治处的窄床。立希留下茶馆地址，把问询日期抄好，纸压在湿袖口下面，透出一块水痕。

#### 一起回到茶馆

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:epilogue.partner.024 -->
节点：`epilogue.partner.024`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“你还肯让我回去？”

<!-- node:epilogue.partner.025 -->
节点：`epilogue.partner.025`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“伤先养着。有人来问，你得见。”

#### 一起回到茶馆

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:epilogue.partner.026 -->
节点：`epilogue.partner.026`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：茶馆的门从里面打开。素世先接湿外衣，再把靠灶的椅子移远一点，给高松灯留出伸腿的位置。

#### 一起回到茶馆

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:epilogue.partner.027 -->
节点：`epilogue.partner.027`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：高松灯抱住暖水杯，指尖一点点松开。立希坐到对面，肩上的布带还没拆，袖子也湿着。

<!-- node:epilogue.partner.028 -->
节点：`epilogue.partner.028`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**高松灯**：“下一次补材料，我可以在场吗？有几个人，我漏记了。”

<!-- node:epilogue.partner.029 -->
节点：`epilogue.partner.029`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“问她们。想不起来的就空着。你别又替人填。”

<!-- node:epilogue.partner.030 -->
节点：`epilogue.partner.030`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：高松灯拿过新纸，先写自己的名字。写到当年的签字，她的笔慢下来。立希没有催，只把问询日期移到她看得见的地方。

<!-- node:epilogue.partner.031 -->
节点：`epilogue.partner.031`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：立希伸手去解肩扣，手臂停在半途。高松灯看见了，放下笔，等她点头，才替她松开外侧的布结。

<!-- node:epilogue.partner.032 -->
节点：`epilogue.partner.032`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**高松灯**：“这一段，我帮你。”

<!-- node:epilogue.partner.033 -->
节点：`epilogue.partner.033`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：旧甲靠在墙边，湿布搭了两把椅子。高松灯试着把要对病人说的话写下来，开头改了几次，末了只剩自己的名字。她把这一页夹进问询材料，伸手去收桌上的空杯。

<!-- node:epilogue.partner.034 -->
节点：`epilogue.partner.034`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“水要沸了。帮我拿两只杯子。”

<!-- node:epilogue.partner.035 -->
节点：`epilogue.partner.035`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**旁白**：高松灯扶着椅背站起，伸手时绕过了那只旧杯，取出两只客杯。立希将壶移开，给她让了半步。她把杯子放稳，才去接立希手里的茶布。

### 当前尾声 · 后室养伤

序列：`epilogue.sheltered`

#### 后室留一盏灯

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.sheltered.001 -->
节点：`epilogue.sheltered.001`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希在后室摸到旧甲的一段扣带，接上时却没有亮。她看着陌生的接口，把它放回干布，没有再耗去下一次口讯的时间。

#### 后室留一盏灯

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.sheltered.002 -->
节点：`epilogue.sheltered.002`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希重听那段断续的口讯，终于辨出高松灯说门边有两道白漆。她把这几个字写在掌心，带着水和布赶到外围接应处。

<!-- node:epilogue.sheltered.003 -->
节点：`epilogue.sheltered.003`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“有人见过这道门吗？她会在那里等人。”

<!-- node:epilogue.sheltered.004 -->
节点：`epilogue.sheltered.004`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：一名撤出来的工人辨认片刻，指向仍能通行的维护口。立希先核问哪段已经封闭，跟着对方画下的转角往里走。

<!-- node:epilogue.sheltered.005 -->
节点：`epilogue.sheltered.005`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：地下的墙面都被烟熏暗。第一道白漆前没有人，她又照着那人的指示，绕过一段积水。

<!-- node:epilogue.sheltered.006 -->
节点：`epilogue.sheltered.006`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“高松灯！听见就应一声。”

#### 后室留一盏灯

时空：当下 · 深夜 · 曲江地下；在场来客：高松灯。

<!-- node:epilogue.sheltered.007 -->
节点：`epilogue.sheltered.007`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：门后传来很轻的敲击。立希循声找到靠墙坐着的高松灯，她的联络器攥在掌心，已经不亮了。

<!-- node:epilogue.sheltered.008 -->
节点：`epilogue.sheltered.008`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“我按过了。后来没有声音。”

<!-- node:epilogue.sheltered.009 -->
节点：`epilogue.sheltered.009`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“我听到前面的了。还能站吗？”

<!-- node:epilogue.sheltered.010 -->
节点：`epilogue.sheltered.010`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯试着撑起身体，膝盖一软，重新坐下。立希把水放到她手边，蹲低背过身。

<!-- node:epilogue.sheltered.011 -->
节点：`epilogue.sheltered.011`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“手搭这里。我背你。”

<!-- node:epilogue.sheltered.012 -->
节点：`epilogue.sheltered.012`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“你的肩……”

<!-- node:epilogue.sheltered.013 -->
节点：`epilogue.sheltered.013`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“别抓右边。左边能借力。”

<!-- node:epilogue.sheltered.014 -->
节点：`epilogue.sheltered.014`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯小心地搭住她。立希扶着墙起身，等脚下站稳，才将人的重量往背上挪。

<!-- node:epilogue.sheltered.015 -->
节点：`epilogue.sheltered.015`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：来时的转角被烟遮住。立希停在还能看清的灯下，向外喊了一声，得到接应者的回应才继续走。

<!-- node:epilogue.sheltered.016 -->
节点：`epilogue.sheltered.016`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“前面有一级台阶。左边矮一点。”

<!-- node:epilogue.sheltered.017 -->
节点：`epilogue.sheltered.017`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希按她说的落脚。两人的衣服都蹭湿了，脚步慢得能听见每一次鞋底离开地面的声响。

<!-- node:epilogue.sheltered.018 -->
节点：`epilogue.sheltered.018`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：出口有人伸来手。立希先将高松灯送上台阶，自己扶住栏杆缓了一口气，跟着爬出来。

<!-- node:epilogue.sheltered.019 -->
节点：`epilogue.sheltered.019`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：救治人员检查高松灯的伤情，询问同行者的地址。立希说出茶馆的位置，将联络器放在登记纸旁。

<!-- node:epilogue.sheltered.020 -->
节点：`epilogue.sheltered.020`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“那里还有地方吗？”

<!-- node:epilogue.sheltered.021 -->
节点：`epilogue.sheltered.021`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“有。你先别挪腿。”

#### 后室留一盏灯

时空：当下 · 茶馆后室；在场来客：高松灯。

<!-- node:epilogue.sheltered.022 -->
节点：`epilogue.sheltered.022`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：回茶馆时，素世已经把一张窄榻移到后室。她压住榻脚晃动的木片，立希扶高松灯坐下，等两边都稳住才撤手。

#### 后室留一盏灯

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.sheltered.023 -->
节点：`epilogue.sheltered.023`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“水在旁边。要什么就叫，别自己够。”

#### 后室留一盏灯

时空：当下 · 茶馆后室；在场来客：高松灯。

<!-- node:epilogue.sheltered.024 -->
节点：`epilogue.sheltered.024`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：高松灯低低应了一声。立希坐在门边，外衣下摆还在滴水，她拧出一股水，才发现自己一直抓得很紧。

<!-- node:epilogue.sheltered.025 -->
节点：`epilogue.sheltered.025`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“我想借一张纸。”

<!-- node:epilogue.sheltered.026 -->
节点：`epilogue.sheltered.026`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“写什么？”

<!-- node:epilogue.sheltered.027 -->
节点：`epilogue.sheltered.027`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“还记得的人和房间。别人问到时，我怕又只会说不记得。”

<!-- node:epilogue.sheltered.028 -->
节点：`epilogue.sheltered.028`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：立希把纸与笔放近一点。高松灯写一行停一行，有一处名字想不起来，笔尖悬着，没有落下。

<!-- node:epilogue.sheltered.029 -->
节点：`epilogue.sheltered.029`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“空着吧。能查的慢慢查。”

<!-- node:epilogue.sheltered.030 -->
节点：`epilogue.sheltered.030`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：写过的页装进材料袋，袋口贴着问询日期。换药的纸放在床边，高松灯将它挪开一点，免得压住那一天。

<!-- node:epilogue.sheltered.031 -->
节点：`epilogue.sheltered.031`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：立希绕过窄榻去拿干布，高松灯伸手替她扶住将倒的水杯。杯底碰到桌面，清脆地响了一下。

<!-- node:epilogue.sheltered.032 -->
节点：`epilogue.sheltered.032`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**高松灯**：“放这里，你好拿。”

<!-- node:epilogue.sheltered.033 -->
节点：`epilogue.sheltered.033`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：高松灯暂住后室。换药时，她把写了一半的纸扣过去；等人离开，又翻回来。立希端走冷水，换了一杯温的。

<!-- node:epilogue.sheltered.034 -->
节点：`epilogue.sheltered.034`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“灯先不关。你睡吧。”

<!-- node:epilogue.sheltered.035 -->
节点：`epilogue.sheltered.035`

【Live2D｜目标：高松灯 `tomori`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**旁白**：门掩到一半，里面轻轻道了谢。立希没接话，把走廊的盆移到墙边。明早有人来换药，还得从这里过。

### 当前尾声 · 只救回小狐狸，灯下落未明

序列：`epilogue.fox`

#### 带回来的旧布

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.fox.001 -->
节点：`epilogue.fox.001`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：旧甲在立希手中重新接通。她记起肩扣受损的次序，把不能闭合的一处交给素世，用布带绕牢。

<!-- node:epilogue.fox.002 -->
节点：`epilogue.fox.002`

【Live2D｜目标：长崎素世 `suyo`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**长崎素世**：“能找到她在哪里吗？”

<!-- node:epilogue.fox.003 -->
节点：`epilogue.fox.003`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“能认出一段路。到了里面还得问。”

#### 带回来的旧布

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.fox.004 -->
节点：`epilogue.fox.004`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：乐奈的路线与立希记起的维护通路接上。她赶到外围，问过撤离的位置，带着接应者的灯号往里走。

<!-- node:epilogue.fox.005 -->
节点：`epilogue.fox.005`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：隔离门外的第一间冷却室是空的。第二间门开了一半，床下拖出一条旧布，布角沾着水。

<!-- node:epilogue.fox.006 -->
节点：`epilogue.fox.006`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“高松灯！”

<!-- node:epilogue.fox.007 -->
节点：`epilogue.fox.007`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：回答她的是一声很细的叫声。一只小狐狸缩在门边，前爪压着布，见她靠近便向后退。

<!-- node:epilogue.fox.008 -->
节点：`epilogue.fox.008`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：撤出的护工认出那块白布，说高松灯先把小狐狸送过了隔离门，自己又折回里面。立希蹲低些，看见结上挂着素世补衣时用过的线。

<!-- node:epilogue.fox.009 -->
节点：`epilogue.fox.009`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“是她带你出来的？”

<!-- node:epilogue.fox.010 -->
节点：`epilogue.fox.010`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：小狐狸没有回答，盯着她的战甲发抖。立希把刀鞘移到另一侧，摊开没有拿东西的手。

<!-- node:epilogue.fox.011 -->
节点：`epilogue.fox.011`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：走廊传来金属落地的声音。小狐狸猛地缩起身，立希将干布铺在地上，向后让出一点空隙。

<!-- node:epilogue.fox.012 -->
节点：`epilogue.fox.012`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“先过来。这边能出去。”

<!-- node:epilogue.fox.013 -->
节点：`epilogue.fox.013`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：它嗅了嗅布沿，终于把前爪搭上去。立希拢住布的两侧，没有勒紧，等它停住挣动才托起来。

<!-- node:epilogue.fox.014 -->
节点：`epilogue.fox.014`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她抱着小狐狸沿剩下的通路找了一段。每到门口都喊高松灯的名字，回应只有报警与水声。

<!-- node:epilogue.fox.015 -->
节点：`epilogue.fox.015`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“高松灯！我找到它了。你在哪边？”

<!-- node:epilogue.fox.016 -->
节点：`epilogue.fox.016`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：一道隔离门开始下降。外侧接应者反复叫她撤回，立希把看见的房间编号报出去，又问能否从另一边进入。

<!-- node:epilogue.fox.017 -->
节点：`epilogue.fox.017`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：对方说目前不能确认。她站到门边最后一刻，终于退出来，小狐狸的爪子紧紧勾住她胸前的布。

<!-- node:epilogue.fox.018 -->
节点：`epilogue.fox.018`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：维护出口有人点名。立希说高松灯没有出来，指着路线纸上自己走过的地方，留下尚未查完的区域。

<!-- node:epilogue.fox.019 -->
节点：`epilogue.fox.019`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：小狐狸被带到干燥处检查，立希一直站在旁边。有人问它的名字，她摇头，将旧布一并放进带盖的篮子。

<!-- node:epilogue.fox.020 -->
节点：`epilogue.fox.020`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“别拿走那块布。它一直抱着。”

#### 带回来的旧布

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.fox.021 -->
节点：`epilogue.fox.021`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：天亮前，她带着篮子回到茶馆。素世迎到门边，目光越过她的肩，看向后面空着的路。

<!-- node:epilogue.fox.022 -->
节点：`epilogue.fox.022`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“她呢？”

<!-- node:epilogue.fox.023 -->
节点：`epilogue.fox.023`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“没找到。接应处还在核名单。”

<!-- node:epilogue.fox.024 -->
节点：`epilogue.fox.024`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：素世的手停在门闩上。篮子里轻轻动了一下，她低头，认出系在白布里的那段线。

<!-- node:epilogue.fox.025 -->
节点：`epilogue.fox.025`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希将小狐狸安置在远离灶火的角落，放了浅水碟。它伏在旧布上，迟迟没有去喝。

<!-- node:epilogue.fox.026 -->
节点：`epilogue.fox.026`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“给它留一点安静。我看着。”

<!-- node:epilogue.fox.027 -->
节点：`epilogue.fox.027`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：手账写到高松灯，立希将笔停住，随后写了未归。笔尖压破一点纸，她用拇指垫着，翻到下一页。

<!-- node:epilogue.fox.028 -->
节点：`epilogue.fox.028`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“还没找到。先这么写。”

<!-- node:epilogue.fox.029 -->
节点：`epilogue.fox.029`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：素世把寻人的纸放近门边。另一份问询材料压在桌角，她翻过一页，看见高松灯的签名，便按原样放回。

<!-- node:epilogue.fox.030 -->
节点：`epilogue.fox.030`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：小狐狸伸出鼻尖，碰到浅碟的边缘。立希把杯子往旁边移开，手腕发酸，这时才看见衣料上勾出的细洞。

<!-- node:epilogue.fox.031 -->
节点：`epilogue.fox.031`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“我替你缝。先把甲卸了。”

<!-- node:epilogue.fox.032 -->
节点：`epilogue.fox.032`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：她扶住桌沿，让素世解开肩扣。旧甲落地后，身体轻了一些，门口空着的位置却没有变。

<!-- node:epilogue.fox.033 -->
节点：`epilogue.fox.033`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：协查回执送到时，立希先翻过背面，那里也没有新消息。她把纸放下，在路线旁圈出下一个要问的名字。

<!-- node:epilogue.fox.034 -->
节点：`epilogue.fox.034`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“有消息就叫我。我去把水换温一点。”

<!-- node:epilogue.fox.035 -->
节点：`epilogue.fox.035`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：她端起浅碟，绕开篮子旁的布角。小狐狸抬头望着她，等水重新放下，才从旧布里慢慢挪出来。

### 当前尾声 · 灯死亡

序列：`epilogue.ashes`

#### 没有接过的下一杯

时空：当下 · 茶馆后室；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.ashes.001 -->
节点：`epilogue.ashes.001`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希在后室翻到半截扣带，记不起它该接在哪里。联络器也没有新的位置，她只得带上能用的路线，赶往外围。

#### 没有接过的下一杯

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.ashes.002 -->
节点：`epilogue.ashes.002`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：接应处的门换过一次编号。立希问见没见过白袍，有人指向转移名单，名单上尚没有高松灯的去向。

<!-- node:epilogue.ashes.003 -->
节点：`epilogue.ashes.003`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“我再问一遍。高松灯，有人见过她出来吗？”

<!-- node:epilogue.ashes.004 -->
节点：`epilogue.ashes.004`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：没有人能给她确切的回答。她将名字留在值守处，跟着最后能通行的一段路向里走。

#### 没有接过的下一杯

时空：当下 · 深夜 · 曲江地下；在场来客：高松灯。

<!-- node:epilogue.ashes.005 -->
节点：`epilogue.ashes.005`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：地下，高松灯把记录器放在膝边。身旁的人已经撤走，火警照着门上的旧编号，她仍留在原处。

<!-- node:epilogue.ashes.006 -->
节点：`epilogue.ashes.006`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**高松灯**：“还剩下这些。”

<!-- node:epilogue.ashes.007 -->
节点：`epilogue.ashes.007`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她将设施内最后一处焚毁开关推到底。高热沿处置区内的管廊延伸，纸页、床架和控制台一并陷进火里。

<!-- node:epilogue.ashes.008 -->
节点：`epilogue.ashes.008`

【Live2D｜目标：高松灯 `tomori`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯把手从开关上拿开，扶地向出口挪了一点。火警太响，她贴着联络器听，嘴唇动了两次。膝下的纸被推皱了，她没能站起来。

#### 没有接过的下一杯

时空：当下 · 深夜 · 曲江地下；在场来客：无（舞台只保留立希）。

<!-- node:epilogue.ashes.009 -->
节点：`epilogue.ashes.009`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：立希在转角被热浪逼退。她用湿布捂住口鼻，敲打隔离门，另一侧只剩很重的燃烧声。

<!-- node:epilogue.ashes.010 -->
节点：`epilogue.ashes.010`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“里面还有人！能不能从另一边开？”

<!-- node:epilogue.ashes.011 -->
节点：`epilogue.ashes.011`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：救援者拉住她，告诉她先退到能呼吸的地方。她后退两步，仍盯着门，反复报那个名字。

<!-- node:epilogue.ashes.012 -->
节点：`epilogue.ashes.012`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：火势压下去时，地下已经认不出原来的房间。立希跟在救援者身后，跨过被水浸透的灰，一直没有再喊。

<!-- node:epilogue.ashes.013 -->
节点：`epilogue.ashes.013`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：高松灯被找到时已经死亡。救援者完成确认，用干布盖好，轻声询问立希能否辨认。

<!-- node:epilogue.ashes.014 -->
节点：`epilogue.ashes.014`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“是她。”

<!-- node:epilogue.ashes.015 -->
节点：`epilogue.ashes.015`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她蹲到担架旁，看见布边露出素世补过的那一小截衣角。手伸过去，停在上方，最终只将滑下的盖布拉平。

<!-- node:epilogue.ashes.016 -->
节点：`epilogue.ashes.016`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：联络器被装入物品袋，镜面已经暗了。立希隔着袋子握了一会儿，交回登记者手里。

<!-- node:epilogue.ashes.017 -->
节点：`epilogue.ashes.017`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**椎名立希**：“时间和地方都记清楚。别只写一个失联。”

<!-- node:epilogue.ashes.018 -->
节点：`epilogue.ashes.018`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：她在辨认栏签下名字。笔在指间滑了一次，旁人替她压住纸，她重新握紧，写完最后一笔。

<!-- node:epilogue.ashes.019 -->
节点：`epilogue.ashes.019`

【Live2D｜目标：椎名立希 `taki`｜行为：紧张 `tense`｜动作：`Behavior_tense`｜表情：无独立表情标签】

**旁白**：器具和留在设施内的原始记录都烧毁了。登记者拿着外部已收到的清单，一项项问起缺页。立希只能指给她看烧塌的门。

#### 没有接过的下一杯

时空：当下 · 茶馆后室；在场来客：长崎素世。

<!-- node:epilogue.ashes.020 -->
节点：`epilogue.ashes.020`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希带着死亡确认回到茶馆。推开门时，素世正往杯子里倒水，见她一人回来，停住了壶。

<!-- node:epilogue.ashes.021 -->
节点：`epilogue.ashes.021`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“接到了吗？”

<!-- node:epilogue.ashes.022 -->
节点：`epilogue.ashes.022`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“我到的时候，已经晚了。”

<!-- node:epilogue.ashes.023 -->
节点：`epilogue.ashes.023`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：素世将壶慢慢放下。立希把确认纸放在干燥的桌面，两人隔着桌沿站着，谁也没有马上去拿。

<!-- node:epilogue.ashes.024 -->
节点：`epilogue.ashes.024`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：炉上的水重新沸起来。立希伸手去关火，第一次没拨动，素世绕过来替她拨开了挡住的木片。

<!-- node:epilogue.ashes.025 -->
节点：`epilogue.ashes.025`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“坐一会儿。我来。”

<!-- node:epilogue.ashes.026 -->
节点：`epilogue.ashes.026`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希坐到门边，衣摆下落出几粒湿灰。她弯腰想捡，手指碰到地面，却忘了要拿什么。

<!-- node:epilogue.ashes.027 -->
节点：`epilogue.ashes.027`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：素世把盛温水的杯子放到她手里。立希握住杯壁，水面仍在晃，她很久才喝下一口。

<!-- node:epilogue.ashes.028 -->
节点：`epilogue.ashes.028`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“那张淡一点的配方，还在吗？”

<!-- node:epilogue.ashes.029 -->
节点：`epilogue.ashes.029`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：素世从柜里拿出纸。页角卷着，立希压平，记起高松灯还没有喝过其中这一次修改。

<!-- node:epilogue.ashes.030 -->
节点：`epilogue.ashes.030`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希把配方夹回手账。死亡确认压在旁边，问询材料还缺一个回答。她把桌上的三份纸慢慢理齐，没有收进同一个袋子。

<!-- node:epilogue.ashes.031 -->
节点：`epilogue.ashes.031`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“衣服先换下来。我把外面洗干净。”

<!-- node:epilogue.ashes.032 -->
节点：`epilogue.ashes.032`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希点头，解了两次才解开外衣的结。素世接过去抖开，灰落进盆中，水很快变暗。

<!-- node:epilogue.ashes.033 -->
节点：`epilogue.ashes.033`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：稍后，立希到驿站补交回执。办事的人问高松灯最后说过什么，她握着笔，摇了摇头，把茶馆地址重新写清。

<!-- node:epilogue.ashes.034 -->
节点：`epilogue.ashes.034`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“写她的名字。该留的都留下。”

<!-- node:epilogue.ashes.035 -->
节点：`epilogue.ashes.035`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**旁白**：立希洗好那只空杯，放上架。门外有人催水，她应了。配方还摊在桌上，那一处陈皮的分量只改到一半。

### 去留决定 · 留灯（现行流程由执念值确定）

序列：`decision.keep-light`

#### 天亮后的决定 留灯

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:decision.keep-light.b2d67dd451fa.1 -->
节点：`decision.keep-light.b2d67dd451fa.1`

【Live2D｜目标：椎名立希 `taki`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**椎名立希**：“我留下。明天有人来，总得有热水。”

<!-- node:decision.keep-light.ebe5fadac919.1 -->
节点：`decision.keep-light.ebe5fadac919.1`

**旁白**：立希把出门的包放回柜底，抽出干布。第二只旧杯还在架上，她先擦干了今天要用的客杯。

### 去留决定 · 旧香（现行流程由执念值确定）

序列：`decision.old-aroma`

#### 天亮后的决定 旧香

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:decision.old-aroma.6b4db625a449.1 -->
节点：`decision.old-aroma.6b4db625a449.1`

【Live2D｜目标：椎名立希 `taki`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**椎名立希**：“我去找爱音。城南那条线，还能问。”

<!-- node:decision.old-aroma.8c6fe50e6823.1 -->
节点：`decision.old-aroma.8c6fe50e6823.1`

**旁白**：立希铺开路线纸，指尖停在没有接上的地方。她把这一段折进背面，取来行囊，给能带走的材料空出一层。

### 去留决定 · 静灯（现行流程由执念值确定）

序列：`decision.quiet-light`

#### 天亮后的决定 静灯

时空：当下 · 茶舍；在场来客：无（舞台只保留立希）。

<!-- node:decision.quiet-light.d9fab0e23b9d.1 -->
节点：`decision.quiet-light.d9fab0e23b9d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**椎名立希**：“我想出去住一阵。店里的事，交代完就走。”

<!-- node:decision.quiet-light.d31b36469f9b.1 -->
节点：`decision.quiet-light.d31b36469f9b.1`

**旁白**：立希合上手账，第一次把自己的去处写在空页上。没有写很远，只写了第一处能落脚的驿站。

### 结局正文 · 留灯（仅选定此结局后阅读）

序列：`ending.keep-light`

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：无（舞台只保留立希）。

<!-- node:ending.keep-light.cd14e372368a.1 -->
节点：`ending.keep-light.cd14e372368a.1`

**旁白**：柜里分放着权限日志、押送记录和她自己的回忆。立希抽出查询单，看了一遍爱音的名字，仍把去向那格空着。

<!-- node:ending.keep-light.9b0cfdbecd62.1 -->
节点：`ending.keep-light.9b0cfdbecd62.1`

**旁白**：乐奈的路线收进干燥的纸套。立希在封面写下托信的地方，把它放到随手能取的位置。

<!-- node:ending.keep-light.a5a515f1895b.1 -->
节点：`ending.keep-light.a5a515f1895b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“消息送来这里。我在。”

<!-- node:ending.keep-light.781165ae1c0a.1 -->
节点：`ending.keep-light.781165ae1c0a.1`

**旁白**：素世拖着梯子经过门槛，梯脚卡了一下。立希放下纸套，走过去抬住另一端。

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.keep-light.5237fecd7183.1 -->
节点：`ending.keep-light.5237fecd7183.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**长崎素世**：“原来准备走的东西呢？”

<!-- node:ending.keep-light.4a220dbc95db.1 -->
节点：`ending.keep-light.4a220dbc95db.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“收起来了。先把棚补好。”

<!-- node:ending.keep-light.4573461220e9.1 -->
节点：`ending.keep-light.4573461220e9.1`

**旁白**：她扶稳梯子，素世踩上第二级，将雨棚边卷起的布扣回木条。针被厚布拦住，素世退出来，重新找落针的地方。

<!-- node:ending.keep-light.f78cb24aad6e.1 -->
节点：`ending.keep-light.f78cb24aad6e.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**长崎素世**：“过两天要是又漏呢？”

<!-- node:ending.keep-light.78a31ac1a48d.1 -->
节点：`ending.keep-light.78a31ac1a48d.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“再补。你先看着针。”

<!-- node:ending.keep-light.841c1fa51f4c.1 -->
节点：`ending.keep-light.841c1fa51f4c.1`

**旁白**：素世低头笑了一下。立希把梯子往干地上挪了半寸，等她重新站稳。

<!-- node:ending.keep-light.987782d3c84c.1 -->
节点：`ending.keep-light.987782d3c84c.1`

**出现条件：状态 `letter_status` = `kept`。**

**旁白**：信封受了潮。立希换掉外纸，碰到封口时收住手，将护身结放回原处。保管日期写好了，她又看了一眼空着的下一行。

<!-- node:ending.keep-light.796877acf76e.1 -->
节点：`ending.keep-light.796877acf76e.1`

**出现条件：状态 `letter_status` = `kept`。**

**旁白**：给乐奈的纸条只写了两行：信还在我这里。想取，托话来。写完，她把纸留在送信人能看见的地方。

<!-- node:ending.keep-light.53e469fd6182.1 -->
节点：`ending.keep-light.53e469fd6182.1`

**出现条件：状态 `letter_status` = `waiting`。**

**旁白**：木格的门能从外面拉开。立希换了张干燥的取回凭条，把信放回原位。旁边的私匣开着，她顺手将匣盖合上。

<!-- node:ending.keep-light.95ef6c37dbab.1 -->
节点：`ending.keep-light.95ef6c37dbab.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

**旁白**：寄给祥子的信仍写驿站收。立希把签字、命令和执行的先后列在另页，临到封口，又添了一句：不要来店里等。

<!-- node:ending.keep-light.2cd09730b398.1 -->
节点：`ending.keep-light.2cd09730b398.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

**旁白**：立希在祥子的来信背面写：材料可以再送，见面以后说。她把纸折好，摸到自己划得过深的那道笔痕。

<!-- node:ending.keep-light.e4965bb51678.1 -->
节点：`ending.keep-light.e4965bb51678.1`

**出现条件：高松灯尾声状态为 旧版获救；且 尾声流程版本至多为 2。**

**旁白**：接应处送来回执，高松灯开始接受询问。附页上有一行歪斜的小字，借来的杯子请记得归还。

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:ending.keep-light.e4965bb51678.1.v3-partner -->
节点：`ending.keep-light.e4965bb51678.1.v3-partner`

**出现条件：高松灯尾声状态为 并肩归来；且 尾声流程版本至少为 3。**

**旁白**：新的问询日期送到时，高松灯正擦桌。她把茶布放下，抄好日期，在旁边写了回来再核的页数。立希替她按住被风掀起的纸角。

<!-- node:ending.keep-light.e4965bb51678.1.v3-sheltered -->
节点：`ending.keep-light.e4965bb51678.1.v3-sheltered`

**出现条件：高松灯尾声状态为 后室养伤；且 尾声流程版本至少为 3。**

**旁白**：换药的人带来问询日期。高松灯看过，把那天的药包挪开，在纸上圈了时辰。立希把笔放回她够得到的地方。

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.keep-light.76edde72a66f.1 -->
节点：`ending.keep-light.76edde72a66f.1`

**出现条件：高松灯尾声状态为 旧版获救；且 尾声流程版本至多为 2。**

**旁白**：立希找到借杯处的名字，写好归还说明。淡茶配方压在旁边，等下一次托信一起带去。

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:ending.keep-light.76edde72a66f.1.v3-partner -->
节点：`ending.keep-light.76edde72a66f.1.v3-partner`

**出现条件：高松灯尾声状态为 并肩归来；且 尾声流程版本至少为 3。**

**旁白**：立希给她留了一杯温水。借来的杯子已经按名归还，架上另外添了一只供她日常使用。

<!-- node:ending.keep-light.76edde72a66f.1.v3-sheltered -->
节点：`ending.keep-light.76edde72a66f.1.v3-sheltered`

**出现条件：高松灯尾声状态为 后室养伤；且 尾声流程版本至少为 3。**

**旁白**：淡茶配方留在床边。高松灯喝得慢，立希把壶移近一点，没有催她在水凉以前说完。

#### 结局 留灯

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.keep-light.60f58bf46c76.1 -->
节点：`ending.keep-light.60f58bf46c76.1`

**出现条件：高松灯尾声状态为 旧版失联；且 尾声流程版本至多为 2。**

**旁白**：高松灯的失联协查仍由外围节点继续。立希将新的联络方式抄过去，没有给那条未完的信息补上结尾。

<!-- node:ending.keep-light.60f58bf46c76.1.v3-fox -->
节点：`ending.keep-light.60f58bf46c76.1.v3-fox`

**出现条件：高松灯尾声状态为 只救回小狐狸，灯下落未明；且 尾声流程版本至少为 3。**

**旁白**：接应处仍没有高松灯的确切去向。立希保存协查回执，告诉驿站消息照旧送来茶馆。

<!-- node:ending.keep-light.60f58bf46c76.1.v3-ashes -->
节点：`ending.keep-light.60f58bf46c76.1.v3-ashes`

**出现条件：高松灯尾声状态为 灯死亡；且 尾声流程版本至少为 3。**

**旁白**：高松灯的死亡确认留在柜里。立希将尚存的材料送出去，收件人翻到一张空缺页，问还能找谁。她站了一会儿，没答上来。

<!-- node:ending.keep-light.fb9e6a8e2b23.1 -->
节点：`ending.keep-light.fb9e6a8e2b23.1`

**出现条件：高松灯尾声状态为 旧版失联；且 尾声流程版本至多为 2。**

**旁白**：柜里那张淡茶配方重新包好。她把空杯移到不落灰的地方，抹布经过杯沿时，停了一会儿。

<!-- node:ending.keep-light.fb9e6a8e2b23.1.v3-fox -->
节点：`ending.keep-light.fb9e6a8e2b23.1.v3-fox`

**出现条件：高松灯尾声状态为 只救回小狐狸，灯下落未明；且 尾声流程版本至少为 3。**

**旁白**：小狐狸伏在旧布上，听见水声便抬起头。立希换掉浅碟里的冷水，让它慢慢习惯茶馆的动静。

<!-- node:ending.keep-light.fb9e6a8e2b23.1.v3-ashes -->
节点：`ending.keep-light.fb9e6a8e2b23.1.v3-ashes`

**出现条件：高松灯尾声状态为 灯死亡；且 尾声流程版本至少为 3。**

**旁白**：淡茶的纸放回柜中。立希擦过那只再无人来接的杯子，低头将干布叠好，才转身去拿今天的客杯。

<!-- node:ending.keep-light.e5ddb4ff6d82.1 -->
节点：`ending.keep-light.e5ddb4ff6d82.1`

**旁白**：梯子收回墙边。立希把爱音用过的杯子放回架上，又取出两只客杯。壶嘴落下的第一股水有些急，她慢慢收住手腕。

<!-- node:ending.keep-light.6d4152e28402.1 -->
节点：`ending.keep-light.6d4152e28402.1`

**旁白**：温水漫过杯底。她听了一会儿炉声，给自己也倒了一点。

<!-- node:ending.keep-light.bf5d1ff26e01.1 -->
节点：`ending.keep-light.bf5d1ff26e01.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**长崎素世**：“今天试什么？”

<!-- node:ending.keep-light.9cbf63be8943.1 -->
节点：`ending.keep-light.9cbf63be8943.1`

**旁白**：配方背面，爱音改过的字还挤在行间。立希给那行字让出一点位置，往下另起一行。

<!-- node:ending.keep-light.27e2129fecb8.1 -->
节点：`ending.keep-light.27e2129fecb8.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“你挑。别一口气放太多。”

<!-- node:ending.keep-light.012de739f080.1 -->
节点：`ending.keep-light.012de739f080.1`

**旁白**：素世认真看起茶柜。立希把笔递过去，等她选好，才去拎灶上的水。

<!-- node:ending.keep-light.b3f64a008b2b.1 -->
节点：`ending.keep-light.b3f64a008b2b.1`

**旁白**：门外有人问还开不开。立希应了一声，把门撑住。来客在门槛上擦去泥水，她回到灶边，重新提起壶。

### 结局正文 · 旧香（仅选定此结局后阅读）

序列：`ending.old-aroma`

#### 结局 旧香

时空：当下 · 天亮以后 · 茶馆；在场来客：无（舞台只保留立希）。

<!-- node:ending.old-aroma.0f33066b1488.1 -->
节点：`ending.old-aroma.0f33066b1488.1`

**旁白**：押送记录与权限日志的核对件放进行囊，原件留下封存。她把回忆另包一份，写上尚待查证。笔尖到了爱音的名字，停了一会儿。

<!-- node:ending.old-aroma.262c5e81b5fe.1 -->
节点：`ending.old-aroma.262c5e81b5fe.1`

**出现条件：状态 `day1_preservation` = `variants`。**

**旁白**：两份记载的时辰对不上。立希把矛盾处圈出。那份早一点的离她盼望的答案更近，她翻回去，仍把两份都带上。

<!-- node:ending.old-aroma.4ceb5d5772ec.1 -->
节点：`ending.old-aroma.4ceb5d5772ec.1`

**出现条件：状态 `day1_preservation` = `consent`。**

**旁白**：有几个人只许私下问。立希照约定遮好名字，把能出示的另抄一页。抄到一半，窗外的天已经发白。

<!-- node:ending.old-aroma.13509dbc7f15.1 -->
节点：`ending.old-aroma.13509dbc7f15.1`

**旁白**：素世替她重新缝好包底。立希将水囊放进去，包带刚落到肩上，素世便伸手拉住了开线的一角。

#### 结局 旧香

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.old-aroma.fded3a76119c.1 -->
节点：`ending.old-aroma.fded3a76119c.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“这次到哪里回信？”

<!-- node:ending.old-aroma.5f569926c578.1 -->
节点：`ending.old-aroma.5f569926c578.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“先到城南驿站。换地方之前，我会留话。”

<!-- node:ending.old-aroma.2330132bfa98.1 -->
节点：`ending.old-aroma.2330132bfa98.1`

**旁白**：素世收紧最后一针，把线结藏进布里。立希等她松手，才将行囊重新背起。

<!-- node:ending.old-aroma.e453c6a5bcca.1 -->
节点：`ending.old-aroma.e453c6a5bcca.1`

**出现条件：状态 `letter_status` = `kept`。**

**旁白**：乐奈的信贴在胸前，和查询材料隔着一层衣料。立希另写了取回的去处，托驿站转交。背起包时，她先摸了摸封袋。

<!-- node:ending.old-aroma.8761eb605c43.1 -->
节点：`ending.old-aroma.8761eb605c43.1`

**出现条件：状态 `letter_status` = `waiting`。**

**旁白**：那封可以取回的信还在木格。立希指给素世看，交代凭条的记号。素世将柜门试开一次，信仍照原样放着。

<!-- node:ending.old-aroma.e076efaa48e7.1 -->
节点：`ending.old-aroma.e076efaa48e7.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

**旁白**：立希把要问祥子的话封好，仍托外围节点转交。她写到最后一行时划破了纸，换了一张，照旧写了一遍。

<!-- node:ending.old-aroma.076e9cd3ac98.1 -->
节点：`ending.old-aroma.076e9cd3ac98.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

**旁白**：祥子的信封上多了第一个联络点。立希把未答的问题夹进去，封口前停了一下，留了足够再装回信的空处。

<!-- node:ending.old-aroma.dc3010e2fab5.1 -->
节点：`ending.old-aroma.dc3010e2fab5.1`

**出现条件：高松灯尾声状态为 旧版获救；且 尾声流程版本至多为 2。**

**旁白**：高松灯的证词核问留在接应处继续。立希寄出淡茶配方与自己的去向，让问询者需要补证时能找到她。

#### 结局 旧香

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:ending.old-aroma.dc3010e2fab5.1.v3-partner -->
节点：`ending.old-aroma.dc3010e2fab5.1.v3-partner`

**出现条件：高松灯尾声状态为 并肩归来；且 尾声流程版本至少为 3。**

**旁白**：高松灯抄好可以带走的核对单，把自己的问询日期写在旁边。她们只约到驿站；下一段路，等这边答应的事情做完再商量。

<!-- node:ending.old-aroma.dc3010e2fab5.1.v3-sheltered -->
节点：`ending.old-aroma.dc3010e2fab5.1.v3-sheltered`

**出现条件：高松灯尾声状态为 后室养伤；且 尾声流程版本至少为 3。**

**旁白**：后室里，高松灯问下一封信往哪里寄。立希把地点写给她，又把换药和问询的日子念给素世听，才去提门边的行囊。

#### 结局 旧香

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.old-aroma.3d99ec9f4fa2.1 -->
节点：`ending.old-aroma.3d99ec9f4fa2.1`

**出现条件：高松灯尾声状态为 旧版失联；且 尾声流程版本至多为 2。**

**旁白**：高松灯仍未找到。立希把失联协查的联络一并带上，确认消息能转回接应处，寻找爱音的行程没有撤掉另一份协查。

<!-- node:ending.old-aroma.3d99ec9f4fa2.1.v3-fox -->
节点：`ending.old-aroma.3d99ec9f4fa2.1.v3-fox`

**出现条件：高松灯尾声状态为 只救回小狐狸，灯下落未明；且 尾声流程版本至少为 3。**

**旁白**：小狐狸留在素世照看的干燥角落。立希带走高松灯协查的联络页，寻找爱音的路上若收到新消息，仍会转回接应处。

<!-- node:ending.old-aroma.3d99ec9f4fa2.1.v3-ashes -->
节点：`ending.old-aroma.3d99ec9f4fa2.1.v3-ashes`

**出现条件：高松灯尾声状态为 灯死亡；且 尾声流程版本至少为 3。**

**旁白**：高松灯的死亡确认已经送达。剩下的材料里，有几页只留下烧毁的编号。立希抄到那里，翻过空页，接着抄下一张。

<!-- node:ending.old-aroma.eccc634aeedb.1 -->
节点：`ending.old-aroma.eccc634aeedb.1`

**旁白**：门边的旧灯晃了一下。立希用薄外衣裹住行囊，将路线放在最外层。纸上的线只够她走到那处驿站。

<!-- node:ending.old-aroma.c1366f422ed5.1 -->
节点：`ending.old-aroma.c1366f422ed5.1`

**旁白**：素世把一小包茶塞进侧袋。爱音当年嫌它太苦，立希认出纸包上的折法，手指停了一下。

<!-- node:ending.old-aroma.d64ae990ca95.1 -->
节点：`ending.old-aroma.d64ae990ca95.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“找到她以后呢？”

<!-- node:ending.old-aroma.0e9fc32891d7.1 -->
节点：`ending.old-aroma.0e9fc32891d7.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“先问她想去哪。还困着，就带她出来。她要骂我……也让她骂。”

<!-- node:ending.old-aroma.7a6044abf2f4.1 -->
节点：`ending.old-aroma.7a6044abf2f4.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**长崎素世**：“那你也要回来。别只顾着往里走。”

<!-- node:ending.old-aroma.1753d5def435.1 -->
节点：`ending.old-aroma.1753d5def435.1`

**旁白**：立希将包带从受伤的肩侧挪开，点了点头。她把备用钥匙放到素世掌心，等对方握住才松手。

<!-- node:ending.old-aroma.4771d794fd04.1 -->
节点：`ending.old-aroma.4771d794fd04.1`

【Live2D｜目标：椎名立希 `taki`｜行为：思考 `think`｜动作：`Behavior_think`｜表情：无独立表情标签】

**椎名立希**：“店拜托你。我去问那条旧路。”

<!-- node:ending.old-aroma.7a5fd8c54d29.1 -->
节点：`ending.old-aroma.7a5fd8c54d29.1`

**旁白**：立希跨过门槛，在檐外重新系紧包带。那包苦茶抵着她的肋侧。爱音从前嫌苦时的声音，她还能想起一点；她沿山路往驿站走去。

### 结局正文 · 静灯（仅选定此结局后阅读）

序列：`ending.quiet-light`

#### 结局 静灯

时空：当下 · 天亮以后 · 茶馆；在场来客：无（舞台只保留立希）。

<!-- node:ending.quiet-light.8a37568e37d9.1 -->
节点：`ending.quiet-light.8a37568e37d9.1`

**旁白**：行囊放在门边，里面只有换洗衣物、手账和水。立希把灶上最后一壶水移开，将引火的东西收回干燥的抽屉。

<!-- node:ending.quiet-light.fac1eceee331.1 -->
节点：`ending.quiet-light.fac1eceee331.1`

**旁白**：素世坐在桌边，照着立希留下的纸一项项试。窗闩有些紧，立希过去示范一次，再退开让她自己合上。

<!-- node:ending.quiet-light.45eba1bce0ec.1 -->
节点：`ending.quiet-light.45eba1bce0ec.1`

**出现条件：状态 `letter_status` = `kept`。**

**旁白**：乐奈的信和护身结放进贴身封袋。立希把新的托信处写给她，折纸时绕开了封口。信还由自己带着。

<!-- node:ending.quiet-light.33eff2369f2f.1 -->
节点：`ending.quiet-light.33eff2369f2f.1`

**出现条件：状态 `letter_status` = `waiting`。**

**旁白**：木格里那封信照旧能取。立希将凭条记号指给素世，等她记清，才把柜门合上。

<!-- node:ending.quiet-light.7aacd9324f2e.1 -->
节点：`ending.quiet-light.7aacd9324f2e.1`

**出现条件：状态 `sakiko_stance` = `not_yet`。**

**旁白**：祥子的材料另放在柜里，等回答的问题压在上面。立希留下驿站地址，没有写临走前见一面。

<!-- node:ending.quiet-light.a63ae7b1f20f.1 -->
节点：`ending.quiet-light.a63ae7b1f20f.1`

**出现条件：状态 `sakiko_stance` = `trying`。**

**旁白**：立希给祥子写了托信地址。落款以后，还有半页空着。她想了想，没添见面的日子。

<!-- node:ending.quiet-light.f3bdaf63bcf2.1 -->
节点：`ending.quiet-light.f3bdaf63bcf2.1`

**出现条件：高松灯尾声状态为 旧版获救；且 尾声流程版本至多为 2。**

**旁白**：接应处确认高松灯已经交出第一份证词。立希告知自己即将离店，留下能找到她的地址，答应过的补证照常送达。

#### 结局 静灯

时空：当下 · 天亮以后 · 茶馆；在场来客：高松灯。

<!-- node:ending.quiet-light.f3bdaf63bcf2.1.v3-partner -->
节点：`ending.quiet-light.f3bdaf63bcf2.1.v3-partner`

**出现条件：高松灯尾声状态为 并肩归来；且 尾声流程版本至少为 3。**

**旁白**：高松灯装满水囊，递过来时问了一遍驿站名字。立希又说了一遍，把问询处的联络纸留在她手边。

<!-- node:ending.quiet-light.f3bdaf63bcf2.1.v3-sheltered -->
节点：`ending.quiet-light.f3bdaf63bcf2.1.v3-sheltered`

**出现条件：高松灯尾声状态为 后室养伤；且 尾声流程版本至少为 3。**

**旁白**：后室的窄榻没有收走。立希和素世对过换药的时辰，将自己的新地址放到高松灯床边。问询的信到了，也照这个地址转。

#### 结局 静灯

时空：当下 · 天亮以后 · 茶馆；在场来客：无（舞台只保留立希）。

<!-- node:ending.quiet-light.00884b7ee48b.1 -->
节点：`ending.quiet-light.00884b7ee48b.1`

**出现条件：高松灯尾声状态为 旧版失联；且 尾声流程版本至多为 2。**

**旁白**：高松灯仍是失联。立希将协查的回执存好，告诉外围节点新的联络处；杯子留在茶馆，她没有给它写下最后一次的日期。

<!-- node:ending.quiet-light.00884b7ee48b.1.v3-fox -->
节点：`ending.quiet-light.00884b7ee48b.1.v3-fox`

**出现条件：高松灯尾声状态为 只救回小狐狸，灯下落未明；且 尾声流程版本至少为 3。**

**旁白**：小狐狸肯在素世脚边喝水了。立希指给她看浅碟和旧布的位置，将新地址填进高松灯的协查页。去向一栏仍旧空着。

<!-- node:ending.quiet-light.00884b7ee48b.1.v3-ashes -->
节点：`ending.quiet-light.00884b7ee48b.1.v3-ashes`

**出现条件：高松灯尾声状态为 灯死亡；且 尾声流程版本至少为 3。**

**旁白**：空杯留在架上。立希收好高松灯的死亡确认，把新地址寄给问询处。封信时，她拿错了原先留给配方的那张纸，展开看了看，又换了一张。

<!-- node:ending.quiet-light.87b1a14975f9.1 -->
节点：`ending.quiet-light.87b1a14975f9.1`

**旁白**：茶柜旁的交接纸压在镇纸下，缺口杯的放处、雨棚松动的地方都记着。立希翻到手账的新页，写下今日从茶馆出发。

#### 结局 静灯

时空：当下 · 天亮以后 · 茶馆；在场来客：长崎素世。

<!-- node:ending.quiet-light.c1caa727c7b8.1 -->
节点：`ending.quiet-light.c1caa727c7b8.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**长崎素世**：“还要再检查一遍吗？”

<!-- node:ending.quiet-light.da64ea2d7d82.1 -->
节点：`ending.quiet-light.da64ea2d7d82.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“不用了。你刚才都做过了。”

<!-- node:ending.quiet-light.0f57e1e86d56.1 -->
节点：`ending.quiet-light.0f57e1e86d56.1`

**旁白**：素世将备用钥匙收进衣袋，把立希的外衣递给她。立希穿好，回头看了看灶口，火确实熄了。

<!-- node:ending.quiet-light.b5827cf6c132.1 -->
节点：`ending.quiet-light.b5827cf6c132.1`

**旁白**：早行人的脚步经过山路。立希提起包，包底碰到门框。她侧过身，把它从那道窄缝里带出来。

<!-- node:ending.quiet-light.7011accf65b8.1 -->
节点：`ending.quiet-light.7011accf65b8.1`

**旁白**：素世端来一杯温水。立希接过，在门槛内慢慢喝完，把杯子洗净，倒扣在干布上。

<!-- node:ending.quiet-light.5d9e1e063fee.1 -->
节点：`ending.quiet-light.5d9e1e063fee.1`

**旁白**：门闩被拨开，晨风吹起桌上的纸角。素世伸手压住，立希替她关好另一扇窗。

<!-- node:ending.quiet-light.609beb9554a7.1 -->
节点：`ending.quiet-light.609beb9554a7.1`

**旁白**：钥匙放到桌沿，立希的手在旁边停了一下。衣袋里还有封袋的硬角，她按住它，等素世收起钥匙。

<!-- node:ending.quiet-light.b99d51382bc9.1 -->
节点：`ending.quiet-light.b99d51382bc9.1`

【Live2D｜目标：椎名立希 `taki`｜行为：倾听 `listen`｜动作：`Behavior_listen`｜表情：无独立表情标签】

**椎名立希**：“我走了。到了给你信。”

<!-- node:ending.quiet-light.b45ee0bf9ba4.1 -->
节点：`ending.quiet-light.b45ee0bf9ba4.1`

**旁白**：素世送到门口。立希走下最后一级台阶，听见屋里收杯的声音。她站了一会儿，把水囊换到左手，往前走了。

### 旧存档兼容尾声 · 共同段

序列：`epilogue.common`

#### 共同演出 火起来以前

时空：当下 · 深夜 · 曲江地下；在场来客：高松灯。

<!-- node:epilogue.common.110d7722d31a.1 -->
节点：`epilogue.common.110d7722d31a.1`

**旁白**：岸边的游赏屏还亮着，购票码已经熄了。雨打在隔离带上，广播请游客有序离场；有人拿着未用的票，问明日还能不能进。地下的诊疗灯没有停。

<!-- node:epilogue.common.fbec9964efe8.1 -->
节点：`epilogue.common.fbec9964efe8.1`

**旁白**：高松灯沿冷却层往下，经过两扇编号相同的门。第一扇后面空着，第二扇传来床轮轻轻移动的声音。

<!-- node:epilogue.common.7dad70f21f6b.1 -->
节点：`epilogue.common.7dad70f21f6b.1`

**旁白**：她停住，翻看自己带出的旧表。表中只登记了一间。

<!-- node:epilogue.common.d57bd2dc0d95.1 -->
节点：`epilogue.common.d57bd2dc0d95.1`

**旁白**：门上的显示仍写着治疗中。她把工作凭证放到读口，门开了一线。里面的人先往后退，目光停在她拆去徽记的位置。

<!-- node:epilogue.common.0f53574ec54d.1 -->
节点：`epilogue.common.0f53574ec54d.1`

**旁白**：高松灯将凭证收起，留在门外。

<!-- node:epilogue.common.0e5f75738151.1 -->
节点：`epilogue.common.0e5f75738151.1`

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“我来开门。愿意走的，门外有接应。”

<!-- node:epilogue.common.6834b4024a11.1 -->
节点：`epilogue.common.6834b4024a11.1`

**旁白**：没有人立即动。她等着，双手垂在能看见的地方。

<!-- node:epilogue.common.f73189dddbba.1 -->
节点：`epilogue.common.f73189dddbba.1`

**旁白**：白日里，有人从她手里抽走签字页，指着末尾的名字。高松灯点头。那人把纸翻过去，没让她碰背面的病历。到了夜里，她沿同一段冷却管往下走。

<!-- node:epilogue.common.816f5fd9af72.1 -->
节点：`epilogue.common.816f5fd9af72.1`

**旁白**：最后一批资料送出，回执亮起。高松灯逐个核对转移人数，在原表末尾补了两行。广播仍报原来的数字，她没有划掉那两行。

<!-- node:epilogue.common.e57e4eb5738a.1 -->
节点：`epilogue.common.e57e4eb5738a.1`

**旁白**：一只小妖狐缩在病床底下，抱着一块旧布。高松灯蹲下，没有伸手抓。

<!-- node:epilogue.common.a7a38d0d0eef.1 -->
节点：`epilogue.common.a7a38d0d0eef.1`

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“外面有雨。接应处有干衣服。”

<!-- node:epilogue.common.095856b3b447.1 -->
节点：`epilogue.common.095856b3b447.1`

**旁白**：小妖狐盯着她的白袍，不动。

<!-- node:epilogue.common.ea5be2426d7e.1 -->
节点：`epilogue.common.ea5be2426d7e.1`

**旁白**：高松灯将自己的袖口卷起，露出没有器械的手。

<!-- node:epilogue.common.d08e87a16830.1 -->
节点：`epilogue.common.d08e87a16830.1`

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“可以抱着那块布走。”

<!-- node:epilogue.common.36ba39eed92a.1 -->
节点：`epilogue.common.36ba39eed92a.1`

**旁白**：过了很久，小妖狐先探出一只脚。高松灯向后让开，它才走出床下。它仍抱着旧布，经过她时绕了很远。

<!-- node:epilogue.common.7c221b578c90.1 -->
节点：`epilogue.common.7c221b578c90.1`

**旁白**：门一扇扇留开。有人见到她便退回床边，她只好走远，叫另一队接应者进去。等那副担架从身旁过去，她才继续核对清场的房间。

<!-- node:epilogue.common.600427697b29.1 -->
节点：`epilogue.common.600427697b29.1`

**旁白**：外围口讯传来，地表清空，水系隔离，人员转移回执已到。

<!-- node:epilogue.common.6443febe8edc.1 -->
节点：`epilogue.common.6443febe8edc.1`

**旁白**：高松灯摸向内袋。茶盒留在茶馆，那里只有一处被盒角磨软的布。她隔着衣料按了一下。

<!-- node:epilogue.common.03a25b1d6a32.1 -->
节点：`epilogue.common.03a25b1d6a32.1`

**旁白**：走廊尽头传来靴声。士兵令她停下，权限灯转红。高松灯看了一眼已经发出的回执，关断实验核心，将残余装置锁进不可重启的处置程序。火警盖住了第二声喝令。

<!-- node:epilogue.common.80ed7cbdc6e2.1 -->
节点：`epilogue.common.80ed7cbdc6e2.1`

**旁白**：控制侧门忽然打开，里面传出失控邪妖撞击金属的声音。士兵退向掩体，高松灯把小妖狐推向已经确认的维护出口，只挡住扑向它的影子。

<!-- node:epilogue.common.1f5ada39587c.1 -->
节点：`epilogue.common.1f5ada39587c.1`

**旁白**：枪声撞回走廊。灯灭了一次。再亮时，士兵倒在门边，高松灯扶着墙，夺来的武器垂在身侧。一枚弹壳滚到她鞋边，停住了。

<!-- node:epilogue.common.bac70d5c9c14.1 -->
节点：`epilogue.common.bac70d5c9c14.1`

**旁白**：小妖狐站在出口，惊惶地回头。

<!-- node:epilogue.common.f648c6b26343.1 -->
节点：`epilogue.common.f648c6b26343.1`

**旁白**：高松灯指着外侧有接应灯的方向。

<!-- node:epilogue.common.5a76b8fc2b9e.1 -->
节点：`epilogue.common.5a76b8fc2b9e.1`

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“去那里。不要回来找我。”

<!-- node:epilogue.common.37642627ce0a.1 -->
节点：`epilogue.common.37642627ce0a.1`

**旁白**：它跑出去了。高松灯把武器放到脚边，沿门框慢慢坐下。火光从另一侧映来，衣角被刮开，素世补过的线露出一截。

<!-- node:epilogue.common.6f3ed2aa38f0.1 -->
节点：`epilogue.common.6f3ed2aa38f0.1`

**旁白**：她将露出的线头夹回袖口，压了两次。那一小段新线还是浅色的。

### 旧存档兼容尾声 · 获救路线

序列：`epilogue.rescued`

#### 营救版本 说好了下一杯淡一点

时空：同一夜 · 茶馆后室与维护出口；在场来客：长崎素世。

<!-- node:epilogue.rescued.8d84b9f0103a.1 -->
节点：`epilogue.rescued.8d84b9f0103a.1`

**旁白**：立希掀起柴架下的隔板。第三日留下的模糊位置与第四日恢复的扣带记忆终于对上，沉重旧战甲躺在灰里。

<!-- node:epilogue.rescued.4e3b2894e1a8.1 -->
节点：`epilogue.rescued.4e3b2894e1a8.1`

**旁白**：她先摸肩侧的旧损伤，再一段段核对接口。素世递过布带，替她绕住无法完全闭合的一处扣。

<!-- node:epilogue.rescued.ca471f968179.1 -->
节点：`epilogue.rescued.ca471f968179.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“这里不能再拉了。”

<!-- node:epilogue.rescued.dd079b3ed905.1 -->
节点：`epilogue.rescued.dd079b3ed905.1`

**旁白**：立希试着抬臂，动作没有完全到位。她不再用力，调整了刀的挂法。

<!-- node:epilogue.rescued.c5707e485cdb.1 -->
节点：`epilogue.rescued.c5707e485cdb.1`

**旁白**：她把乐奈的城南维护路与外围节点送来的撤离图并排。两张纸在旧驿站处接上，地下部分只认得标出的入口。

<!-- node:epilogue.rescued.4a72f529c29a.1 -->
节点：`epilogue.rescued.4a72f529c29a.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我从这里进。到外面再核灯。”

<!-- node:epilogue.rescued.4f41804ddba5.1 -->
节点：`epilogue.rescued.4f41804ddba5.1`

**旁白**：素世看她穿好最后一段扣带。

<!-- node:epilogue.rescued.3c8599d360e7.1 -->
节点：`epilogue.rescued.3c8599d360e7.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**长崎素世**：“灯我看着。你回来敲门。”

<!-- node:epilogue.rescued.c8fbfaff7509.1 -->
节点：`epilogue.rescued.c8fbfaff7509.1`

**旁白**：立希点头，推门走入雨中。

<!-- node:epilogue.rescued.00aca186fd54.1 -->
节点：`epilogue.rescued.00aca186fd54.1`

**旁白**：接应灯在维护通路尽头闪。立希侧身让过担架，沿撤离的人让出的窄路往里走。岔口都被烟熏成了黑色，她停下问路，再往下一盏灯走。

<!-- node:epilogue.rescued.050cab512f1e.1 -->
节点：`epilogue.rescued.050cab512f1e.1`

**旁白**：高松灯仍坐在门框下。立希找到她时，先看见白袍衣角那道新线。

<!-- node:epilogue.rescued.529ec8e1e9dd.1 -->
节点：`epilogue.rescued.529ec8e1e9dd.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“高松灯。”

<!-- node:epilogue.rescued.47dcfaed9d38.1 -->
节点：`epilogue.rescued.47dcfaed9d38.1`

**旁白**：她抬起头，像已经把回头这件事等得太迟。

#### 营救版本 说好了下一杯淡一点

时空：同一夜 · 茶馆后室与维护出口；在场来客：高松灯。

<!-- node:epilogue.rescued.62d42f68546d.1 -->
节点：`epilogue.rescued.62d42f68546d.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“外面的人……”

<!-- node:epilogue.rescued.8e900036a11c.1 -->
节点：`epilogue.rescued.8e900036a11c.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“接到了。名单也在。先起来。”

<!-- node:epilogue.rescued.6094bceb819f.1 -->
节点：`epilogue.rescued.6094bceb819f.1`

**旁白**：高松灯手指压住地面，没有站。

<!-- node:epilogue.rescued.653293e3462a.1 -->
节点：`epilogue.rescued.653293e3462a.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我做过的，已经交出去了。”

<!-- node:epilogue.rescued.e2fcf00ac952.1 -->
节点：`epilogue.rescued.e2fcf00ac952.1`

**旁白**：立希蹲下来，让她能看见自己的脸。

<!-- node:epilogue.rescued.1e8491b6212b.1 -->
节点：`epilogue.rescued.1e8491b6212b.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“还有人等你回话。”

<!-- node:epilogue.rescued.0ebd10f4c217.1 -->
节点：`epilogue.rescued.0ebd10f4c217.1`

**旁白**：高松灯看向火光，眼神短暂地散了。火映在她眼里，却没有让她显得轻松。

<!-- node:epilogue.rescued.dd2fec986f25.1 -->
节点：`epilogue.rescued.dd2fec986f25.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“我原来以为，走到这里就够了。”

<!-- node:epilogue.rescued.f99a6abdab0f.1 -->
节点：`epilogue.rescued.f99a6abdab0f.1`

**旁白**：立希没有去拉她。她把手伸到两人之间。

<!-- node:epilogue.rescued.3d3b535bb07a.1 -->
节点：`epilogue.rescued.3d3b535bb07a.1`

**出现条件：状态 `tomori_accountability` = `true`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“明天她们问起来，你自己答。我不替你说。”

<!-- node:epilogue.rescued.1d2e5154101a.1 -->
节点：`epilogue.rescued.1d2e5154101a.1`

**出现条件：状态 `tomori_consent_focus` = `true`。**

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“手给我。要不要走，你说。”

<!-- node:epilogue.rescued.5e9f1e4c3573.1 -->
节点：`epilogue.rescued.5e9f1e4c3573.1`

**旁白**：高松灯的手慢慢离开地面。伸到一半，力气又卸了，她盯着立希没有收回的手。

<!-- node:epilogue.rescued.a18c394e8f3f.1 -->
节点：`epilogue.rescued.a18c394e8f3f.1`

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“愿意。”

<!-- node:epilogue.rescued.39b4cb8ae455.1 -->
节点：`epilogue.rescued.39b4cb8ae455.1`

**旁白**：立希握住她，试着扶起，才发现她一侧腿无法承重。

<!-- node:epilogue.rescued.82404c68ec2e.1 -->
节点：`epilogue.rescued.82404c68ec2e.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“我抱你。”

<!-- node:epilogue.rescued.3632c2b2c1c8.1 -->
节点：`epilogue.rescued.3632c2b2c1c8.1`

**旁白**：高松灯点头。立希将她抱起，旧战甲肩侧发出刺耳的负荷声。她调整重心，没有把手松开。

<!-- node:epilogue.rescued.7ea5fcb08b37.1 -->
节点：`epilogue.rescued.7ea5fcb08b37.1`

**旁白**：维护出口前，一道影子压了下来。立希侧身护住高松灯，借旧甲最后一阵推力挥刀。堵住低窗的失控邪妖退开，门边的出口灯在刀光里闪了两下。

<!-- node:epilogue.rescued.bd430773affb.1 -->
节点：`epilogue.rescued.bd430773affb.1`

**旁白**：雨声猛地大起来。她抱着高松灯越过低窗，落进有接应标记的泄洪通路。水推得她跪下一次，她靠刀鞘撑住，重新站起来。

<!-- node:epilogue.rescued.e02d9b3226a8.1 -->
节点：`epilogue.rescued.e02d9b3226a8.1`

**旁白**：高松灯攥着她胸前的布带，脸贴在战甲冰冷的表面。立希向前走一步，她的手便跟着紧一下。

<!-- node:epilogue.rescued.7568b0d30a28.1 -->
节点：`epilogue.rescued.7568b0d30a28.1`

**旁白**：到接应处，立希才把她放下。有人拿来干布，登记她的名字，另一人保存她亲口确认的证词。

<!-- node:epilogue.rescued.7614950b31d6.1 -->
节点：`epilogue.rescued.7614950b31d6.1`

**旁白**：天将亮时，小炉上烧起一壶水。立希用接应处借来的杯子，泡了一杯很淡的茶。

<!-- node:epilogue.rescued.e5246c5ef00a.1 -->
节点：`epilogue.rescued.e5246c5ef00a.1`

**旁白**：高松灯抬手，像要问水温与时间，话到嘴边又停了。

<!-- node:epilogue.rescued.9a36c1a41f3e.1 -->
节点：`epilogue.rescued.9a36c1a41f3e.1`

【Live2D｜目标：椎名立希 `taki`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**椎名立希**：“先尝。”

<!-- node:epilogue.rescued.9afc3d288462.1 -->
节点：`epilogue.rescued.9afc3d288462.1`

**旁白**：她喝下一口。杯子在手里晃，立希伸手稳住杯底，等她握好才撤开。

<!-- node:epilogue.rescued.cdcb5a21006a.1 -->
节点：`epilogue.rescued.cdcb5a21006a.1`

【Live2D｜目标：高松灯 `tomori`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**高松灯**：“这个淡了。”

<!-- node:epilogue.rescued.710c340cb7af.1 -->
节点：`epilogue.rescued.710c340cb7af.1`

【Live2D｜目标：椎名立希 `taki`｜行为：温和 `warm`｜动作：`Behavior_warm`｜表情：无独立表情标签】

**椎名立希**：“你自己要的。”

<!-- node:epilogue.rescued.c29a44b439be.1 -->
节点：`epilogue.rescued.c29a44b439be.1`

**旁白**：高松灯低低应了一声，竟然有一点想笑，又因为疲惫没笑出来。

<!-- node:epilogue.rescued.8d24d0a269b8.1 -->
节点：`epilogue.rescued.8d24d0a269b8.1`

**旁白**：登记的人在外面叫她的名字。她把杯子放好，说等我一下。立希把杯口盖上，留下热气。

### 旧存档兼容尾声 · 失联路线

序列：`epilogue.missing`

#### 失联版本 没有喝到的下一杯

时空：同一夜 · 曲江地下与茶馆；在场来客：高松灯。

<!-- node:epilogue.missing.5345a718f91f.1 -->
节点：`epilogue.missing.5345a718f91f.1`

**出现条件：以下至少一项未满足：记忆进度不足 `memory`。**

**旁白**：记起的接口和路线仍有几处对不上。立希核过一遍，又换了一条接应路。

<!-- node:epilogue.missing.2f242ab65f5b.1 -->
节点：`epilogue.missing.2f242ab65f5b.1`

**出现条件：以下至少一项未满足：对高松灯的独立理解度不足 `understanding`、未取得高松灯的明确约定 `agreement`。**

**旁白**：高松灯外发的材料里没有充分的本人撤离约定。立希先沿外围节点追查。

<!-- node:epilogue.missing.30c196d2c257.1 -->
节点：`epilogue.missing.30c196d2c257.1`

**旁白**：立希没有重新坐回桌边。她抓起乐奈留下的路线，先往外围接应处赶。旧路上的一个入口已被封，值守者让她退后，里面的单向口讯只剩断续电声。

<!-- node:epilogue.missing.ecadf3f8ca33.1 -->
节点：`epilogue.missing.ecadf3f8ca33.1`

**旁白**：她换了另一个接点，沿途问见过白袍没有。雨打湿路线纸，折痕处渐渐透光。

<!-- node:epilogue.missing.b42e9d332598.1 -->
节点：`epilogue.missing.b42e9d332598.1`

**旁白**：地下。

<!-- node:epilogue.missing.89fe80c48e2e.1 -->
节点：`epilogue.missing.89fe80c48e2e.1`

**旁白**：高松灯把最后一份转移回执发出去，手从确认键移开，长久地留在膝上。

<!-- node:epilogue.missing.2ed13d043530.1 -->
节点：`epilogue.missing.2ed13d043530.1`

**旁白**：远处灯一盏盏暗下。她望向能走出去的门，身体向前动了半寸，又慢慢坐回。

<!-- node:epilogue.missing.960da03a5ac1.1 -->
节点：`epilogue.missing.960da03a5ac1.1`

**旁白**：她手里压着自己签过的名单。纸的边缘被火光照亮，她翻到最后一页，看到自己尚未填的去向。

<!-- node:epilogue.missing.29eff10b4405.1 -->
节点：`epilogue.missing.29eff10b4405.1`

【Live2D｜目标：高松灯 `tomori`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**高松灯**：“到这里……”

<!-- node:epilogue.missing.a43b177fc48b.1 -->
节点：`epilogue.missing.a43b177fc48b.1`

**旁白**：她没有把那句话说完。

<!-- node:epilogue.missing.41af08983511.1 -->
节点：`epilogue.missing.41af08983511.1`

**旁白**：衣角的线硌到手背。她把它拉紧，忽然想起离店时立希在洗杯。那时灶上还有水，素世低着头收针，没人问她会不会回来。

<!-- node:epilogue.missing.7eea92280c9f.1 -->
节点：`epilogue.missing.7eea92280c9f.1`

**旁白**：她缓慢抬头，望向出口。手里的纸落到膝边。

<!-- node:epilogue.missing.41a3ca5b0f9d.1 -->
节点：`epilogue.missing.41a3ca5b0f9d.1`

**旁白**：她取出联络器，再试一次外部节点。连接灯闪了两下，亮起。

<!-- node:epilogue.missing.531b5cd36639.1 -->
节点：`epilogue.missing.531b5cd36639.1`

【Live2D｜目标：高松灯 `tomori`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**高松灯**：“最后一批已经转移。拒绝跟随的人，也有接应。签字清单在第一份附件……”

<!-- node:epilogue.missing.a5353fc78351.1 -->
节点：`epilogue.missing.a5353fc78351.1`

**出现条件：状态 `tomori_accountability` = `true`。**

【Live2D｜目标：高松灯 `tomori`｜行为：坚定 `resolve`｜动作：`Behavior_resolve`｜表情：无独立表情标签】

**高松灯**：“不要把我的名字删掉。那些决定，我认得。”

<!-- node:epilogue.missing.a86fc8db755a.1 -->
节点：`epilogue.missing.a86fc8db755a.1`

**出现条件：状态 `tomori_consent_focus` = `true`。**

【Live2D｜目标：高松灯 `tomori`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**高松灯**：“去向照她们说的写。有一页说不愿意……我以前写成了症状。那一页要改。”

<!-- node:epilogue.missing.368b63a3a68d.1 -->
节点：`epilogue.missing.368b63a3a68d.1`

**旁白**：她压住联络器，听见外面有人确认收到。

<!-- node:epilogue.missing.909c329d6d14.1 -->
节点：`epilogue.missing.909c329d6d14.1`

【Live2D｜目标：高松灯 `tomori`｜行为：迟疑 `hesitate`｜动作：`Behavior_hesitate`｜表情：无独立表情标签】

**高松灯**：“还有……茶馆那边，下一杯能不能少放一点陈皮？”

<!-- node:epilogue.missing.fa6f215fb3d7.1 -->
节点：`epilogue.missing.fa6f215fb3d7.1`

**旁白**：出口灯骤然灭了。高松灯攥住门框，试着把身体撑起来。衣角被绷紧，那一截浅线擦过地面。

<!-- node:epilogue.missing.1eea70c08ae1.1 -->
节点：`epilogue.missing.1eea70c08ae1.1`

**旁白**：连接中断。

<!-- node:epilogue.missing.962bec56ce6e.1 -->
节点：`epilogue.missing.962bec56ce6e.1`

**旁白**：城南接应处。稍后。

<!-- node:epilogue.missing.e6ef89cdbd2e.1 -->
节点：`epilogue.missing.e6ef89cdbd2e.1`

**旁白**：小妖狐坐在干布上，怀里仍抱着旧布，谁过来便把脚往里缩。立希在旁边蹲了一会儿，没有问它能不能带自己回去。

<!-- node:epilogue.missing.b0aca0d0e9ad.1 -->
节点：`epilogue.missing.b0aca0d0e9ad.1`

**旁白**：接应的人拿来转移回执和一小片烧损的外套边料。素世补过的线不完整，剩下一截藏在布里。没有遗体，也没有足以确认高松灯去向的记录。

<!-- node:epilogue.missing.295c9a840610.1 -->
节点：`epilogue.missing.295c9a840610.1`

【Live2D｜目标：椎名立希 `taki`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**椎名立希**：“最后那句话，还留着吗？”

<!-- node:epilogue.missing.016e6c58bfba.1 -->
节点：`epilogue.missing.016e6c58bfba.1`

**旁白**：对方点头。立希听了一遍，又听一遍，第三次播放到下一杯时，自己把声音停了。

<!-- node:epilogue.missing.3997d68e551d.1 -->
节点：`epilogue.missing.3997d68e551d.1`

**旁白**：她在手账上写失联，笔尖悬了片刻，没有改成别的。

<!-- node:epilogue.missing.bc9a42929408.1 -->
节点：`epilogue.missing.bc9a42929408.1`

**旁白**：稍后。茶馆。

<!-- node:epilogue.missing.dadb7e5af349.1 -->
节点：`epilogue.missing.dadb7e5af349.1`

**旁白**：素世摸着那块边料，指尖在自己打过的结上停住。

#### 失联版本 没有喝到的下一杯

时空：同一夜 · 曲江地下与茶馆；在场来客：长崎素世。

<!-- node:epilogue.missing.9109d12be034.1 -->
节点：`epilogue.missing.9109d12be034.1`

【Live2D｜目标：长崎素世 `suyo`｜行为：难过 `sad`｜动作：`Behavior_sad`｜表情：无独立表情标签】

**长崎素世**：“她还拉过一次。”

<!-- node:epilogue.missing.6009d0a1815c.1 -->
节点：`epilogue.missing.6009d0a1815c.1`

**旁白**：立希没有回答。她坐到灶边，将陈皮用量减去一点，记在一张新纸上。

<!-- node:epilogue.missing.4e271c5df43a.1 -->
节点：`epilogue.missing.4e271c5df43a.1`

**旁白**：水烧开，她先把壶移下来。那只留给下一杯的杯子，仍然空着。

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
