# 像素角色母版规格（基于照片帧）

这是正式像素美术的第一步：先定角色母版，不先做动画。母版确定之前，不继续生成走路或挥手。

> **后续定稿（2026-12-22）**：实际采用的母版是用户生成的 **512×512** 成品
> （`art-source/pixel-pet/candidates/master/candidate-01-512.png`，透明抠图为
> `candidate-01-512-cutout.png`），显示用的一半尺寸副本为 `candidate-01-256-cutout.png`。
> **下面关于 90×105 逻辑画布、24 色和像素老式颗粒的描述是最初规格，已被 512 母版/256 显示方案取代，仅保留作图形象参考和提示词历史。**
> 当前运行规格见 [../pixel-animation/README.md](../pixel-animation/README.md)，完整美术决策见 [../pixel-animation/pixel-master-brief.md](../pixel-animation/pixel-master-brief.md)。

## 参考图

本地私有参考图由 `tools/prepare_pixel_master_references.py` 生成，位于被 git 忽略的
`art-source/pixel-pet/`：

| 文件 | 用途 |
| --- | --- |
| `reference-front.png` | 正脸正面站姿，透明底，**主参考** |
| `reference-side.png` | 面向左的侧身站姿，透明底，用于侧面/转身/行走的造型参考 |
| `reference-front-on-neutral.png` / `reference-side-on-neutral.png` | 不支持透明通道的图生图工具用 |
| `reference-front-checker.png` / `reference-side-checker.png` | 抠图边缘检查；彩色棋盘是预览背景，不属于角色 |
| `palette-proposal.png` | 从正脸不透明像素自动聚类出的 20 色草案，不是最终调色板 |

脚本只做抠绿幕、去绿边和裁切，不改 `照片帧/` 原图，也没有生成任何人物像素画。

## 必须保留的角色特征

- **整体**：Q 版大头小身，圆脸、短脖子、小四肢，站姿正面，双臂自然垂在身侧；气质温和、安静、略带微笑。
- **头发**：黑色/极深棕黑的长卷发，中分，头顶蓬松；两侧发丝沿脸颊垂下，后发到腰臀附近并带大的波浪。
  这是最大的轮廓识别点，不能画成短发、齐刘海或亮紫色头发。
- **脸**：暖白偏蜜桃肤色，柔和腮红；深棕近黑的眼睛，眼型圆润略长，细而自然的眉毛；
  小鼻子、淡玫瑰色嘴唇、闭嘴浅笑；不要夸张的大眼高光或浓妆。
- **上衣**：浅暖灰（燕麦灰）的长款毛呢大衣，到膝盖上方，开襟、翻领、有袖口和深色小扣子；
  内搭白色有领衬衫。大衣的宽松直筒轮廓是第二识别点，不要改成紫色裙子、连衣裙或短外套。
- **下装与鞋**：高腰蓝色直筒牛仔裤，裤脚略宽、有明暗水洗层次；黑色低帮帆布鞋，白色鞋头、鞋带和白色厚鞋底。
- **不要添加**：眼镜、帽子、包、首饰、耳机、尾巴、翅膀、宠物、武器或额外人物。

颜色只做像素画需要的概括，不要保留照片里的细密布料噪点、摄影景深或 3D 光滑渐变。

## 母版画布与像素语言

- 逻辑画布仍为 **90 × 105**，运行时 2× 最近邻显示为 180 × 210；透明背景，alpha 只用 0/255。
- 正面站姿建议实际角色高约 **90～94 逻辑像素**、含头发宽约 **52～58 逻辑像素**，脚底基线固定在
  **y ≈ 100**，水平居中于 x ≈ 45；头发最高点约 y ≈ 7～10。不要把角色缩成占画布一半的小人。
- 轮廓用 1 像素深暖黑/深紫黑描边，不用纯黑的粗描边。头发用 3～4 档深色成块表现波浪，避免逐根发丝杂点。
- 大衣用 2～3 档暖灰（亮面、主色、阴影）并保留翻领和口袋/扣子等少量可读细节；白衬衫用米白＋浅灰阴影。
- 牛仔裤用 3～4 档灰蓝，表现出裤腿直筒和裤脚转折即可；鞋只保留黑白两色块和一点灰阴影。
- 眼睛在 90×105 里只能占少量像素：深色眼形 + 1 个浅色高光点，靠眼神方向和眉形表达情绪，不要变成写实大眼。
- 不抖动脸部；渐变只在必要时用少量规则抖动。目标是“放大 2 倍后轮廓清楚、缩回 1 倍仍能认出她”，不是把照片缩小。

### 调色板草案

脚本按像素出现频率给出：`#020301 #070803 #F3C9A6 #0F0F08 #AFADA4 #181A14 #DBA986 #7E7D73
#EDEBDE #6F6A5E #2A281F #2B464F #C5C3B9 #95968D #182F36 #3F3B30 #B58261 #415D69 #5D5041 #617D89`。

正式母版可以在此基础上人工整理成约 24 色，按用途分组：

- 描边/头发：近黑、黑棕、冷灰黑高光；
- 皮肤：亮、主色、阴影、腮红、嘴唇；
- 大衣：亮暖灰、主灰、暗灰、深褶；
- 衬衫/鞋白：米白、浅灰阴影；
- 牛仔：亮蓝灰、中蓝、暗蓝、深阴影；
- 眼睛/鞋黑：深棕黑 + 单点浅色高光。

固定颜色后作为参考调色板传给生成工具，所有动作只使用这份调色板。

## 母版候选提示词（英文，给图生图工具）

正文本：

```text
PIXEL ART CHARACTER SPRITE, one full-body girl, huge chibi head and small body, standing front-facing,
long wavy near-black hair with a middle part falling past her waist, warm fair peach skin, soft blush,
small gentle closed-mouth smile, dark round brown eyes with natural thin brows,
light warm-grey knee-length wool overcoat with lapels, cuffs and small dark buttons, worn open over a
white collared button-up shirt, high-waisted blue straight-leg jeans, black low-top canvas sneakers
with white toe caps, white laces and thick white soles.
Keep the exact outfit colours and silhouette from the reference. Simplify into clean readable pixel
shapes with a limited fixed palette of about 24 colours, 1-pixel dark warm outline, crisp hard-edged
square pixels, no anti-aliasing, no gradients or noise. Centred, full body including both shoes,
feet on one baseline, transparent background, 90x105 logical pixel canvas, pixel-perfect.
```

反向提示词：

```text
3D render, photorealistic, smooth shading, airbrush, blurry, anti-aliased, soft semi-transparent edges,
high-resolution painting, noisy texture, purple hair, purple dress, short hair, bangs, glasses, hat,
bag, extra fingers, extra limbs, changed outfit, green background, cropped feet, text, logo, watermark,
multiple characters, dynamic pose, camera perspective, gradient background.
```

配套输入参数（按工具实际命名调整）：

- 输入图：正脸 `reference-front.png`；若工具会丢掉 alpha，改用 `reference-front-on-neutral.png`
  并打开 remove background。
- 目标输出尺寸：90×105（或 180×210 的 2× 版本，之后用最近邻缩回 90×105；不要用双线性缩小）。
- 提示词强度/重绘幅度：先用低～中档保留参考图的长相和衣服，再做 3～5 档强度扫描；每档至少 2～4 个 seed。
- 参考调色板：正式调色板确定后传入；候选阶段可先用 `palette-proposal.png`。
- 先生成 **3～4 个正脸母版候选**，选中后人工在 Aseprite 修干净，再输出侧脸/背面的造型参考
  （侧脸图只用于造型，不直接当动画帧）。

## 本步完成标准

1. 一张最终认可的正脸像素母版，透明底，90×105，固定调色板，无抗锯齿杂色。
2. 一张由母版决定的侧身造型参考（面向左）。
3. 把最终母版复制为 `art-source/pixel-pet/approved-master-front.png`，并记录最终调色板。

只有这三项确认后，才进入下一步：用母版生成 `idle` / `walk` / `wave` 的动画候选帧。
