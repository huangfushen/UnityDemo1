# 《合成防线》项目美术规范

## 当前风格

项目统一采用「林地遗迹」明亮奇幻像素风。以石砌古庭、苔藓草地、木制徽记和阳光庭园为题材，呈现轻松亲和但仍有明确战斗压力的塔防棋盘。像素边缘清楚，轮廓和小尺寸下的单位识别优先于纹理细节。

风格参考图位于 [`Assets/Game/Art/Style/MeadowPixelReference.png`](../Assets/Game/Art/Style/MeadowPixelReference.png)，准确色值见同目录的 [`MeadowPixelPalette.png`](../Assets/Game/Art/Style/MeadowPixelPalette.png)，矢量原稿为 [`MeadowPixelPalette.svg`](../Assets/Game/Art/Style/MeadowPixelPalette.svg)。参考图只用于指导像素质感、气质、色彩关系、环境和装饰。游戏玩法、棋盘行列、信息层级和必要文案以 [`docs/game-design.md`](game-design.md) 及本模块规格为准。

## 核心视觉规则

- 采用清晰的 16-bit 奇幻像素美术。使用有意组织的像素簇、硬边轮廓和阶梯式曲线。避免抗锯齿、矢量平滑边、3D 渲染质感、照片纹理和网页仪表盘式圆角面板。
- 主场景使用浅色石路与石砌防线，边缘由草地、苔藓、矮墙、树叶或少量庭园花朵衬托。背景细节保持低对比，不进入敌我单位和战术提示的辨识区域。
- UI 采用石板、木牌、旗帜、雕刻符号和金属扣件等游戏内物件语言。外框用阶梯状像素边，避免大面积装饰抢占棋盘和状态信息。
- 塔与敌人采用紧凑、轮廓差异明显的像素精灵。塔型语义色保持稳定，弩偏钢蓝、火偏暖橙、雷偏亮蓝紫。敌人主要使用绿、棕、铁灰等自然色。类型不能只靠颜色区分。
- 生命、波次和回合状态使用简洁图标、清楚数字与分段指示。紧急突破使用高对比红珊瑚色。选中、可移动和可合成状态各自清楚，不能以环境装饰色代替状态色。
- 合成表现使用明亮金黄、暖白像素星屑和短促的阶梯式爆发。普通攻击、敌人推进和突破要能在棋盘实际显示尺寸下快速区分。

## 色板

色值以 [`Assets/Game/Art/Style/MeadowPixelPalette.png`](../Assets/Game/Art/Style/MeadowPixelPalette.png) 为准。HEX 值用于绘图和 Unity 颜色配置，不根据屏幕截图取样近似色。

| 令牌 | HEX | 用途 |
| --- | --- | --- |
| 天空蓝 | `#79C8EF` | 天空、远景冷色 |
| 叶片绿 | `#78A94B` | 树冠、庭园和草地 |
| 苔藓深绿 | `#526B3A` | 草地暗部、苔藓和次级轮廓 |
| 石灰岩 | `#D8C397` | 棋盘石路、浅色石材 |
| 暖高光 | `#F2E4BC` | 受光石面、主要文字和亮部 |
| 石材阴影 | `#8B765B` | 石板阴影、面板凹槽 |
| 木框棕 | `#79513A` | 木牌、把手和深木结构 |
| 陶土橙 | `#C87B4C` | 旗帜、装饰木件和辅助强调 |
| 向日葵黄 | `#E8B94F` | 选中状态、奖励、合成星光 |
| 炉火橙 | `#EA783C` | 火塔及热焰效果 |
| 弩钢蓝 | `#4C9BB8` | 弩塔识别色与冷色攻击 |
| 雷电蓝紫 | `#8175C5` | 雷塔识别色与电击效果 |
| 警报珊瑚 | `#D94F4B` | 突破、危险生命和高优先级警报 |
| 深色描边 | `#493E39` | 单位、交互物与面板外轮廓 |

环境可在主色板附近增加明暗层次。塔型识别色、警报珊瑚和深色描边的用途保持稳定。避免整体偏灰、荧光霓虹、暗紫哥特、军事橄榄或高饱和糖果色等与当前方向冲突的配色。

## 资源生成要求

每次生成新资源时都要：

1. 使用 `Assets/Game/Art/Style/MeadowPixelReference.png` 作为风格参考图，并按资产用途补充独立的构图、透明背景、尺寸和状态要求。
2. 在提示词中写明「林地遗迹明亮奇幻像素风」、硬边 16-bit 像素簇、深色像素描边、暖色石灰岩与草木庭园色板，以及本规范列出的禁止项。
3. 指定只生成本次资产需要的内容。精灵图保持轮廓简洁、单体清晰、像素尺度统一；UI 组件保留足够安全边距，避免装饰落入文字和点击区域。
4. 生成后检查颜色是否符合色板、像素边缘是否清楚、缩小到游戏显示尺寸是否可辨认，并检查透明边缘、裁切和留白。未达标时修订提示词并重生成或返修。

推荐提示词基础段：

> Style reference: the supplied Meadow Relics pixel-art reference for 合成防线. Bright friendly fantasy courtyard tower-defense setting, warm limestone paths, mossy grass and garden foliage, restrained wooden heraldic details, crisp hand-clustered 16-bit pixel art, stepped hard edges, dark readable pixel outlines. Follow the project palette. Keep silhouettes readable at small in-game size. No anti-aliasing, no smooth vector shapes, no 3D render, no photoreal textures, no neon cyberpunk, no gothic purple palette, no military UI, no web dashboard cards, no watermark.

基础段之后补充具体资产的主体、视角、动画或状态、文件比例和透明要求。若生成器允许图像参考，传入项目内的风格参考图，不用另一张未获批准的生成图替代。

## Unity 接入检查

像素纹理默认使用 Point (no filter)，关闭 mipmap，并使用与目标像素尺度匹配的 Pixels Per Unit。需要平滑缩放的少数资源须由程序说明原因并单独验证。确认 Sprite Mesh、透明边缘、压缩设置和 Canvas 缩放没有造成串色、边缘发糊或像素尺寸不一致。美术角色不擅自修改场景、脚本或项目级导入设置。

## 风格变更

用户已选择「林地遗迹」作为当前默认方向。模块美术不得因单次资产需求自行偏离。用户明确批准新的整体方向后，由项目经理更新本规范、色卡和风格参考，并同步美术角色说明。
