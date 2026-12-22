# 运行架构

本文描述 2026-12-22 快照的代码组织与数据流。具体实现细节和验证记录见 [../HANDOFF.md](../HANDOFF.md)；像素素材规格见 [pixel-animation/README.md](pixel-animation/README.md)。

## 1. 分层与职责

```text
DesktopPet.Core (net8.0, 无 WPF)
  ├─ 宠物行为：PetController / AnimationTiming / WalkMotion / StrollSchedule
  ├─ 几何定位：PetGeometry / ScreenPlacement / DipTransform
  ├─ 偏好：PetPreferences / PreferencesStore
  ├─ 聊天：ChatSettings / DeepSeekChatClient / ChatSession / ChatRuntime 用到的纯模型
  ├─ 记忆：ChatMemory / MemoryDigest / MemoryDocument / MemoryRecallStore / MemoryBackup
  ├─ 情绪：EmotionState / EmotionStore
  └─ 像素动画：PixelAnimationManifest / PixelPetAnimator
        │
        ▼
DesktopPet (net8.0-windows, WPF/WinForms托盘)
  ├─ App、PetWindow：透明置顶窗口、消息循环/菜单、拖动、位置保存、后端切换
  ├─ PetVisual + VideoPlayback + SpriteAnimator：视频画面/回退
  ├─ PixelPetVisual：嵌入帧渲染
  ├─ IPetVisual：PetWindow 只依赖的共同动画接口
  ├─ ChatRuntime + 气泡/完整聊天/设置/记忆窗口
  └─ TrayController：通知区图标与菜单
```

Core 不引用 WPF，所以状态机、计时、放置、聊天解析、记忆、情绪和像素时钟可在普通 xUnit 测试中直接运行。`PetWindow` 持有 WPF 资源与交互，并把可计算的规则尽量留在 Core。Windows 测试通过 `InternalsVisibleTo` 查看内部成员并做真实 STA/RenderTargetBitmap/窗口集成验证。

## 2. 宠物主循环与状态

1. `PetController` 是行为状态机：`Idle / WalkingLeft / WalkingRight / Responding / Sleeping / Dragging / Sighing / TurningLeft / WalkStarting / WalkStopping / TurningBack / TurningRight / StandingRight`，另有 `StrollPhase` 描述一段散步处于转身/起步/行进/收步/回头哪一步。
2. `PetController` 决定何时待机、何时散步、点击/拖动/暂停/自动睡眠的转换；`AnimationTiming`、`WalkMotion`、`StrollSchedule` 计算每帧时长、位移和左右速度。
3. `PetWindow` 用渲染计时推进状态，将 `PetState` 交给当前 `IPetVisual` 并绘制；同时处理鼠标热区、右键/托盘菜单、置顶/透明窗口和屏幕工作区定位。
4. `PetGeometry`/`ScreenPlacement` 负责底边对齐、水平夹边、监控器解析和 DPI 转换。持久化位置只有显示器ID与水平 `x`，竖直方向始终贴在当前工作区底部。

### 动画后端选择

`IPetVisual` 暴露 `State`、`DisplayWidth/DisplayHeight`、`SourceLabel`、`Advance(seconds)` 等最小接口。`PetWindow` 同时拥有：

- `PetVisual`：视频后端。`VideoPlayback` 调用 FFmpeg 解码透明 `.mov` 为缓存帧；`VideoClipCatalog` 把 `PetState` 映射到片段、跳帧/最大帧数。素材或 FFmpeg 不可用时没有可绘制帧、状态标签显示“动画源：视频不可用”，不阻塞像素后端；旧的逐帧PNG/矢量回退已移除。
- `PixelPetVisual`：像素后端。从程序集嵌入资源 `DesktopPet.Pixel.animations.json` 与 `character.png` 加载，不访问磁盘素材、网络或 FFmpeg。

偏好 `UsePixelAnimation` 决定启动选哪个后端（缺省 false=视频）。`TrySetAnimationBackend(pixel, keepAnchor)`：

- 像素开启前先 `TryActivate()`；嵌入清单/图片/视口校验失败就保持原后端；
- 切换时以旧窗口底边中点为锚调整 `Left/Top` 与新 `Width/Height`，避免瞬间跳位；重置于监视器工作区范围内；
- 视频尺寸 180×210 DIP，像素尺寸由清单 `display` 决定（当前80×124 DIP）；
- 运行时切换立即生效，选择在正常退出保存偏好时写入 `UsePixelAnimation`；像素模式下 `PetWindow` 禁止自动散步，其余状态也映射 `idle`，所以画面保持原地的待机呼吸。

进入时视频模式会请求外部动画 `appear.mov`，退出请求 `disappear.mov`；像素后端没有这些片段，`BeginExternalAnimation` 直接排入完成回调，让退出流程仍能结束。

## 3. 视频动画数据流

```text
.manifest path? 无清单：VideoClipCatalog(state)
  → VideoAssetResolver 找本地素材（发布目录/源工作副本）与 ffmpeg.exe
  → FFmpeg 解码为帧序列（保留alpha） → VideoFrameCache（冻结BitmapSource）
  → PetVisual 按动画时钟选帧 → OnRender
```

- 视频使用完整画布映射与源alpha；实际编码参数、文件名、左右分组见 `VideoClipCatalog` 和 [../src/DesktopPet/Assets/Video/README.md](../src/DesktopPet/Assets/Video/README.md)。
- FFmpeg 查找可通过环境变量 `DESKTOPPET_FFMPEG` 覆盖，并在发布/工作目录的常见位置查找 `Assets/Video/ffmpeg.exe`、`tools/ffmpeg.exe` 等（以 `VideoAssetResolver` 为准）。
- 视频素材和 FFmpeg 是本地大文件，不随源码仓库提交；缺少它们时像素后端仍可独立工作。

## 4. 像素动画数据流

```text
Program.cs/App启动
  → PetWindow.OnLoaded: 根据偏好选 PixelPetVisual
  → PixelPetVisual.TryActivate → LoadAssets
      读嵌入 animations.json → PixelAnimationManifest.Parse 校验
      读嵌入 character.png → Bgra32冻结图源
      对每个 clip 每个 frame: 从 sheet 的 frameRect+viewport 裁出160×248视口位图
  → PixelPetAnimator(manifest): 逐帧300ms累加、8帧循环、状态映射
  → OnRender: 将160×248源视口画到80×124 DIP目标矩形
      display小于viewport → BitmapScalingMode.HighQuality
      否则 → NearestNeighbor（保持整像素放大）
```

### 清单契约（version 1）

- 必填：`canvas {width,height,scale}`、`animations{name:{sheet,loop,frames[]}}`、`stateMap`覆盖全部 `PetState`。
- 每个 `frame` 的 `width/height` 必须等于 `canvas`；`sheet` 必须是纯PNG文件名；`durationMs>0`。
- 可选扩展（本次高分辨率显示新增）：`viewport {x,y,width,height}` 必须为源画布内正矩形；`display {width,height}` 为屏幕显示DIP。省略时退回“整张canvas×整数scale”，兼容旧测试清单。
- `next` 必须指向已有片段；`blink` 的片段必须存在且延迟范围合法；`clickGesture` 必须存在。当前清单没有 blink/clickGesture，固定仅 `idle`，但 `PixelPetAnimator` 的叠加层、单次动作、状态切换逻辑仍由Core测试覆盖。
- 当前数值：canvas=256×256，viewport=`(48,0,160,248)`，display=80×124，scale=1；`idle` 8帧，每帧 `256×256` 源区域、300ms、loop=true；全部状态映射 `idle`。

### 素材与显示分辨率

- 嵌入的 `character.png` 是 **2048×256 RGBA**：8列256×256。F1..F4来自PixelLab seed505原始帧（清理脸颊后）；其余四张由相邻关键帧以预乘Alpha 50%插值，256原始分辨率上合成。
- WPF只显示源帧可见视口，目标80×124 DIP。100% DPI时最终物理像素只有80×124；200%时为160×248，可直接利用源视口细节。高DPI和重采样测试在 `PixelAnimationVisualTests`。
- 改素材/清单后必须更新对应测试断言：帧数、时长、尺寸/视口/显示、清理坐标、窗口切换及实际WPF渲染；详见 [pixel-animation/README.md](pixel-animation/README.md)。

## 5. 持久化与本地数据

`PreferencesStore` 以原子方式读写 `%LocalAppData%\DesktopPet\preferences.json`；旧文件缺少新字段使用默认值。其他用户数据不随发布覆盖：

```text
%LocalAppData%\DesktopPet\
  preferences.json                    普通偏好（位置/速度/暂停/睡眠/像素后端）
  ai-settings.bin                     DPAPI(CurrentUser)加密的聊天设置（含API Key）
  memory.md                           长期记忆UTF-8 Markdown（可在记忆面板编辑）
  memory.md.pending.json              尚未成功总结的会话队列
  memory-backups\                     每次记忆重写前备份
  memory-recall.json                  最后一次回复的召回解释信息
  emotion.json                        当前情绪/强度
  emotion.json.chat-diagnostics.jsonl 失败诊断（不含正文/密钥）
```

- `ChatSettingsStore` 默认定位 `%LocalAppData%\DesktopPet\ai-settings.bin`，并派生同目录的 memory/emotion 相关路径；测试用临时路径隔离。
- `memory-recall.json` 只是便利的解释记录，缺失或损坏不会影响长期记忆。`memory.md.pending.json` 是待整理队列，不是完整聊天存档。
- 原始参考照片、AI候选、`art-source` 备份仅本机开发目录，不参与运行。

## 6. 聊天、情绪与记忆

```text
用户输入
  → ChatRuntime.SendAsync
  → DeepSeekChatClient: POST https://api.deepseek.com/chat/completions
      带人设、近期上下文、长期记忆摘要/召回、当前情绪；thinking disabled
  → 解析回复与情绪信号 → ChatSession更新消息/情绪 → UI刷新（气泡或完整窗口共用）
  → EmotionStore 持久化成功回复后的情绪

对话结束/新对话/退出
  → ChatMemoryStore 把成功对话写入 pending 队列
  → MemoryDigest 生成/合并到 memory.md → MemoryRecallStore 记录召回解释
  → 每轮失败保留 pending，下次重试；重写前备份
```

- `ChatSession` 保存当前会话上下文；气泡与完整聊天窗口只是展示方式，不各自维护独立会话。新建对话/退出清除短期上下文，长期记忆仍在磁盘。
- `ChatRuntime` 是UI与网络/存储之间的门面：发送/取消、清空会话、保存设置、结束会话并触发记忆、读写记忆文档、暂停自动记录、报告最后召回报告。
- 记忆面板允许搜索、按主题查看、编辑/重分类/增删单条、手动保存。手动保存会丢弃未总结对话，以免旧摘要把用户刚删除的内容重新写回。
- 情绪是渐变量，有基线、衰减/空闲恢复与聊天后持久化；两个聊天视图共享同一个 `ChatRuntime` 情绪状态。
- 网络请求失败、空回复、截断、内容过滤等由客户端/运行时转换为用户可见错误或重试；情绪结构化回复失败有普通文本回退并保持当前情绪。具体重试/预算规则以源码与 `HANDOFF.md` 为准。

## 7. 不变量与常见改动入口

1. **只改像素外观不改行为**：优先改 `Assets/Pixel/*` + 清单；尺寸来自 `display`，`PetWindow` 不需要硬编码80×124。不要重新引入旧 `Assets/Character/*.png` 依赖。
2. **保持视频完整**：像素模式是新增后端；改像素不得破坏 `PetVisual`/`VideoPlayback` 或视频模式下的散步状态机。
3. **不把用户数据/私密素材带进包**：发布复制白名单由 `publish.ps1` 控制；`art-source`、真实偏好、API Key、源照片不进入仓库或EXE。
4. **改素材后跑全量测试并实际发布验证**：测试通过不等于发布EXE已更新；先退出运行中的EXE再 `publish.ps1`，核对哈希/PID/窗口并在 `HANDOFF.md` 留记录。
5. **文档随实现更新**：总览在 `README.md`，细节规格在对应文档，工作日志在 `HANDOFF.md`，索引约定见 [README.md](README.md)。
