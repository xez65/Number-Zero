# 素世像素胸像候选

2026-11-13，方案 B 的 V2 视觉样板。尚未获用户选定，不是全角色最终资产。

- 角色外观依据：`Assets/NeonTeahouse/ProductionCharacters/soyo-casual/fallback.png`，沿用当前正式角色的铜红头发、侧辫、琥珀眼、墨绿米白服装和金色饰物。
- 基图由本机 `gpt-image-2` Mode A 的 `edit.js` 生成，实际返回模型 `gpt-image-2.6-sunburst`，实际 PNG 为 1307×1203。生成提示和未改原图保存在 `Work/ReleaseReadiness20261113/soyo-pixel-*`。
- `prepare-pixel-portrait.py` 将图规整至 256×224，主体230×220，透明边缘只保留0/255；基图48色，Unity用Point、无压缩、无mipmap。对照页按逻辑像素1:1再整体整数放大。
- `neutral`为中性微笑；`blink`为不透明闭眼眼睑；`talk`为局部嘴形；`hurt-soft`仅收住笑意。后三张由同一规整基图作局部像素修改，保持轮廓/衣服/手部不动。
- 四帧仅支持本次风格、眨眼和口型样板。点头以整体少量整数位移表现；没有新绘托杯、落泪、拥抱或其他关键手势，不宣称覆盖完整正式演出。
- 图中不烘焙姓名、对白或按钮文字。用户选择视觉方向后，按真实标签逐项补齐动作和表情，再替换正式角色路径。

V1保留真实Live2D低分辨率渲染，V2使用本目录差分，两者均由同一Unity对照场景展示。
