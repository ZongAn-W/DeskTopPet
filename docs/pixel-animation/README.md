# 像素动画（505 待机试验版）

当前像素模式已经不再使用 90×105 的 Pillow 占位小人，而是使用你选中的 **PixelLab `animate_image_pixminimax` seed 505** 待机动画。
旧的 90×105 占位方案、生成脚本和预览已移除。

![505 待机呼吸 8 帧预览（当前显示观感的 4× 最近邻放大模拟）](idle-505-preview.gif)

当前版本按用户反馈调整：**窗口与角色显示大小保持为 80×124 DIP**，但运行时源帧保留完整的
**256×256 分辨率**，由 WPF 高质量缩小到当前窗口，不再把素材本身预先砍成小图。呼吸一轮
**2.4 秒**，`idle` 为 **8 帧、每帧 300 ms**：以 505 的四张 PixelLab 原帧为基础（清理脸颊后），
在每对相邻原帧（含末帧回到首帧）之间用预乘 Alpha 做 50% 插值，得到四张中间过渡帧。
之后对四张基础帧做了脸颊清理：左右脸颊共 46 个棕褐色杂点像素逐点替换为周围肤色 `#F3C9A6`，
不加其他妆容、不动五官/发型/衣服；随后把肤色整体**提亮去黄一档**（主肤色 `#F3C9A6 → #F8D6BD`，
7 个肤色档统一 `RGB(+5,+13,+23)`，详见下方调色映射），再由提亮后的关键帧重建全部 8 帧（源256版、预览与运行表均已更新）。轮廓、五官线条、头发、衣服完全没改。

## 当前资产

| 路径 | 内容 |
| --- | --- |
| `src/DesktopPet/Assets/Pixel/animations.json` | 运行清单：256×256 源画布、可见视口 `48,0,160×248`、显示尺寸 80×124、`idle` 8 帧、每帧 300 ms、全部状态暂映射 `idle` |
| `src/DesktopPet/Assets/Pixel/character.png` | 运行时精灵表：8 帧横排，每帧完整 256×256，共 **2048×256** RGBA；提亮肤色后的清理关键帧+4张插值中间帧（过渡帧带半透明边缘） |
| `src/DesktopPet.Core/PixelAnimationManifest.cs` | 清单解析与校验（源画布、可选视口/显示尺寸、帧矩形、时长、循环、next、stateMap、可选的 blink / clickGesture） |
| `src/DesktopPet.Core/PixelPetAnimator.cs` | 纯逻辑时钟：逐帧独立时长、循环、单次动作衔接、眨眼叠加、点击手势 |
| `src/DesktopPet/PixelPetVisual.cs` | WPF 渲染：嵌入资源、按源帧 256 裁剪、再取可见视口；源分辨率大于显示尺寸时用 `HighQuality` 缩小，否则用最近邻 |
| `src/DesktopPet/IPetVisual.cs` | 视频/像素两个后端的共同接口，包括 `DisplayWidth/DisplayHeight` |

原始 512×512 母版、256×256 透明显示母版、PixelLab 返回的全部原始帧与对比图都在
git 忽略的 `art-source/pixel-pet/` 下，不进入仓库、发布包或嵌入程序集。

## 从母版到运行时帧

1. 选中的母版输入是 `art-source/pixel-pet/candidates/master/candidate-01-256-cutout.png`
   （由你喜欢的 512×512 成品用预乘 Alpha + Lanczos 缩到一半，透明底）。
2. 用 PixelLab MCP `animate_image_pixminimax`，`frame_count=4`、`first_frame_url` 与
   `last_frame_url` 都指向同一张输入图、`no_background=true`、`seed=505`、`enhance_prompt=false`。
   返回 `frame-00`（输入原图，不播放）和 `frame-01..04`（生成帧）。
3. 生成帧保持 **256×256**。原始输出在 `.../pixminimax-4f-pinned-seed505/raw/`；清理过脸颊的
   四张基础帧在 `.../pixminimax-4f-pinned-seed505/clean/`；再把肤色整体提亮去黄，得到最终关键帧
   `.../pixminimax-4f-pinned-seed505/clean-fair/`。按 `F1 → blend(F1,F2) → F2 → blend(F2,F3) → F3 → blend(F3,F4) → F4 → blend(F4,F1)`
   在 256 提亮帧上生成 8 帧，横向拼成 `character.png`（2048×256）。最终提亮版8帧保存在
   `art-source/pixel-pet/candidates/idle/seed505-8f-interpolated-256-clean-fair/`（更早的 `...-clean/` 与未清理版 `seed505-8f-interpolated-256/` 保留作对照）；
   先前 80×124 的旧版中间帧仍留在 `seed505-8f-interpolated/` 作为历史。
4. 显示时，WPF 从每帧 256×256 中只取可见视口 **x=48..207、y=0..247 → 160×248**，再以
   `BitmapScalingMode.HighQuality` 缩小到 **80×124 DIP**。角色在视口内约 x=18..141、y=12..235；
   在 80×124 显示中约 62×112，四周约 6～10 px 透明缓冲。
5. 每帧停留 **300 ms**，8 帧循环 **2.4 秒**（更早的 4 帧×600 ms 也是 2.4 秒；最初的生成预览是 4 帧×180 ms / 0.72 秒）。
   此值在清单里逐帧填写，后续可直接调节奏。
6. PixelLab 原始生成帧是硬透明（0/255）、约 49～53 色（原始母版约 121 色），衣料轮廓略有简化。
   现在这些源帧完整保留在运行时精灵表里；屏幕上的 80×124 只是显示时的缩放结果。

原始候选与统计保存在
`art-source/pixel-pet/candidates/idle/pixminimax-4f-pinned-seed505/`。

## 肤色提亮映射（2026-12-22）

用户反馈“脸部肤色变白一点”。处理方式是只重映射皮肤像素的既有7个颜色档，对RGB统一加 `(+5,+13,+23)`（超255钳制），
保留各档之间的明暗梯度与暖调；混色只重算插值帧。为避免脸白手黄，脸、耳、脖子、双手的皮肤一起调整；眼睛/眉毛/
嘴唇/发丝高光/服装等非皮肤颜色不动。共约2,700个不透明皮肤像素/关键帧。

| 用途 | 原色 | 提亮后 |
| --- | --- | --- |
| 主肤色/大面积皮肤 | `#F3C9A6` | **`#F8D6BD`** |
| 皮肤高光 | `#FCD3AE` | `#FFE0C5` |
| 浅中间调 | `#EBB894` | `#F0C5AB` |
| 中间阴影 | `#DCAA87` | `#E1B79E` |
| 较深阴影 | `#D4A583` | `#D9B29A` |
| 深肤色边界 | `#BE8D6C` | `#C39A83` |
| 皮肤过渡深色 | `#CA9B7B` | `#CFA892` |

只改7个肤色档，颜色数不变；原色像素在其他对象上未命中则不受影响。提亮前后放大对比：`art-source/qa/fair-skin-before-after.png`
（本机QA，git忽略）；三档亮度对比草稿：`art-source/qa/fair-skin-options.png`（最终选中间档）。

## 清单格式（version 1；新增可选 viewport / display）

```jsonc
{
  "version": 1,
  "canvas": { "width": 256, "height": 256, "scale": 1 },
  "viewport": { "x": 48, "y": 0, "width": 160, "height": 248 },
  "display": { "width": 80, "height": 124 },
  "animations": {
    "idle": {
      "sheet": "character.png",
      "loop": true,
      "frames": [
        { "x": 0, "y": 0, "width": 256, "height": 256, "durationMs": 300 }
        // ... 8 帧，x = 0 / 256 / 512 / 768 / 1024 / 1280 / 1536 / 1792
      ]
    }
  },
  "stateMap": { "Idle": "idle" /* 所有 PetState 目前都暂指向 idle */ }
}
```

- `canvas` 是**源分辨率**（当前 256×256）；每个 `frame` 必须正好等于源画布。
  `viewport` 是每帧中可见的区域（缺省为整张源画布），`display` 是 WPF 元素显示尺寸（当前 80×124 DIP；缺省为 viewport×scale）。
  两者都省略时保留旧行为：整张 `canvas` 按整数 `scale` 放大显示（用于合成测试与早期 90×105 清单）。
  `viewport` 越界或非正尺寸、`display` 为 0/负数都会被 `PixelAnimationManifest.Parse` 拒绝。
- `stateMap` 必须覆盖全部 `PetState`。`animations` 里的每个 `sheet` 都是嵌入的 PNG 文件名。
- 可选字段：`loop`、`next`、`blink`（`{animation,minDelayMs,maxDelayMs}`，只在 Idle 且底帧为
  idle 时调度叠加层）、`clickGesture`。505 版清单当前**没有**眨眼叠加、点击手势、其它动作。
- 上一版 90×105 规格中的 `blink`/`clickGesture` 逻辑仍保留在 Core 中并用合成清单测试；
  以后画好真正的眨眼层、挥手段后只需在清单登记并在 `stateMap` 指定，不需要重写时钟。
- 清单解析不再要求画布填满 180×210；`PixelPetVisual.DisplayWidth/DisplayHeight` 由清单计算。

## 像素模式当前的窗口与交互

- 像素模式窗口 **80 × 124 DIP**（约 2.1 × 3.3 cm @96 DPI），角色可见区域约 62×112 DIP（约 1.6×3.0 cm），
  是上一版 160×248 窗口的线性一半、面积的四分之一。
  视频模式仍是完整的 180×210 DIP。
- 右键菜单 → 动画模式 → 像素动画（505 待机）/ 视频动画（完整）。运行中切换会保留窗口底边中点，
  不会突然跳动；选择继续存于 `PetPreferences.UsePixelAnimation`，默认仍是视频模式。
- **这是待机试验版**：像素模式下暂时禁止自动散步（否则会出现人物站着不动却平移的问题）；
  点击、睡眠、拖动等状态仍映射到 `idle`，因此没有专门的闭眼、挥手、行走帧。聊天、托盘、
  右键菜单、透明度、拖动位置限制照常工作。
- 当前渲染路径：256 源帧 → 裁出 160×248 可见视口 → WPF `HighQuality` 缩到 80×124 DIP。
  在 96 DPI（100%）下屏幕是 80×124 物理像素；192 DPI（200%）下是 160×248，正好可以 1:1
  使用源视口，细节发挥更充分。即使 100% 下屏幕只有 80×124 个点，嵌入的运行时素材仍完整保留 256×256。

## 下一步

1. 当前版本已按反馈完成：显示80×124、呼吸8帧×300ms（一轮2.4s）、源帧256×256、脸颊46杂点/张已清理、肤色整体提亮去黄一档（主肤色#F8D6BD）。后续节奏仍可只改 `animations.json` 的 `durationMs` 调整；大小改 `display` 并同步WPF渲染/测试。
2. 做眨眼叠加（闭眼/半闭）并用 `blink` 字段登记；做挥手单次动作并登记 `clickGesture: "wave"`。
3. 做原地行走左右循环，恢复像素模式的散步；之后扩展 sleep/drag 等专属帧。
4. 每个新动作的小候选和原始输出放 `art-source/pixel-pet/candidates/<动作>/`，只把整理通过的
   精灵表/清单放进 `src/DesktopPet/Assets/Pixel/`。更新对应清单断言后运行 `dotnet test DesktopPet.sln`。
5. 脸部妆容方向（紫眸/蜜桃妆）不是当前默认，草稿与取舍见 [pixel-master-brief.md](pixel-master-brief.md)；未获明确选择不要混入运行帧。

## 验证清单（当前快照）

- `dotnet test DesktopPet.sln -c Release -m:1`：**279 Core + 80 Windows = 359 项通过**。像素相关覆盖清单/视口校验、8帧独立时长与循环、实际 WPF 渲染输出、窗口切换、保存偏好显示关闭、全部运行时帧的脸颊清理坐标。
- 发布验证：`publish/win-x64-current/DesktopPet.exe` 已重新生成并通过快捷方式启动，窗口80×124、响应正常；具体日期、大小、SHA-256、PID与备份见 [HANDOFF.md](../../HANDOFF.md) 最新记录。
- 预览GIF仅用于文档展示（把256源模拟缩到80×124后4×最近邻放大）；实际 WPF 输出路径为源视口160×248→`HighQuality`到80×124。
