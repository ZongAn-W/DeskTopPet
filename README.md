# Desktop Pet 桌宠

一个用 **.NET 8 + WPF** 编写的原生 Windows 桌面宠物。她常驻屏幕底部，可以待机、叹气、左右散步、被拖动、自动/手动睡觉；还可以接入 DeepSeek 进行文字聊天，聊天会影响情绪并沉淀为本地长期记忆。

> 文档快照：2026-12-22。当前版本同时保留两套动画后端：**完整视频模式**（默认，功能齐全）与 **505 像素待机试验模式**（当前正在使用的外观）。最新变更、发布哈希和测试次数见 [HANDOFF.md](HANDOFF.md)；完整文档索引见 [docs/README.md](docs/README.md)。

## 当前两种动画模式

右键桌宠 → **动画模式** 可在两者间切换；切换保留窗口底边中点，选择在正常退出时随偏好保存。

| 模式 | 窗口显示尺寸 | 当前内容 | 依赖 |
| --- | --- | --- | --- |
| 视频动画（完整） | 180×210 DIP | 待机呼吸/眨眼、叹气；完整的左右转身、行走、站定；支持视频模式下的散步和方向/速度逻辑 | 发布目录中的透明 `.mov` 素材与 FFmpeg；素材不随源码仓库提交 |
| 像素动画（505 待机） | **80×124 DIP**（角色可见约 62×112） | **8 帧循环、每帧 300 ms、一轮 2.4 秒**；全部 `PetState` 暂映射到干净的待机帧 | **完全嵌入 EXE**：`animations.json` 与 `character.png`，运行时不联网、不需要 FFmpeg |

像素模式的要点：

- 形象来自你选定的 **PixelLab `animate_image_pixminimax` seed 505** 四张关键帧；另外四张是在 256 原始帧上以预乘 Alpha 50% 插值出的过渡帧，不是重新让 AI 画脸。
- **运行时源素材每帧为原生 256×256**，精灵表横排 8 帧共 **2048×256 RGBA**。显示时 WPF 只裁取视口 `(48,0,160×248)`，再用 `HighQuality` 缩小到 80×124 DIP，不再把磁盘/嵌入素材预先砍成 80×124。
- 100% DPI 下屏幕只有 80×124 个物理像素，这是可见面积决定的；200% 时 WPF 元素占 160×248 物理像素，可直接发挥源帧细节。
- 四张关键帧的脸颊褐色杂点已逐点清理（每张 46 像素，只替换为肤色，不改五官/发型/服装），再由清理并提亮后的关键帧重建全部 8 帧。
- 在清理后的肤色上整体**提亮去黄一档**：主肤色 `#F3C9A6 → #F8D6BD`，高光/阴影/边界共 7 个肤色档同步平移 `RGB(+5,+13,+23)`；脸、耳、脖子与双手一致提亮，头发、眼睛、眉毛、嘴唇、服装颜色和像素形状不变。
- 像素模式目前**禁止自动散步**，因为只有待机帧；没有眨眼叠加、点击手势、行走、睡眠、拖动专属帧。聊天、托盘、右键菜单、拖动窗口、透明度与定位仍正常。切回视频模式即可看到完整动作。
- 清单协议、生成记录、校验命令和已知限制见 [docs/pixel-animation/README.md](docs/pixel-animation/README.md)。

## 功能

| 模块 | 行为 |
| --- | --- |
| 待机与散步 | 视频模式在底边工作区待机和左右散步；每次散步由转身、行走、回头等片段衔接。左右速度分别可调，具体状态机见 `PetController`。像素模式仅待机呼吸。 |
| 互动 | 单击触发视频中的叹气回应（像素模式仍显示待机帧）；拖动超过阈值后移动，松手吸附到所在显示器的底边工作区；无操作约 5 分钟自动入睡。 |
| 菜单与托盘 | 右键/托盘提供气泡聊天、完整聊天窗口、暂停/继续散步、手动睡眠/唤醒、左右行走速度、动画模式切换和退出。 |
| 文字聊天 | 可选 DeepSeek 对话，支持**轻量气泡**与**完整聊天窗口**两种展示；二者共享同一会话上下文。纯文字，不含语音输入或 TTS。 |
| 情绪 | 对话可改变她的情绪与回复风格：平静、开心、难过、生气、害羞、担心；强度渐变，离线和重启后恢复，两个聊天视图共享。 |
| 长期记忆 | 对话结束/新对话/退出时把有价值的信息总结进本地 Markdown；回复时注入长期事实与相关/近期回忆。网络失败会保留待整理对话并在下次重试；可在记忆面板搜索、编辑、分类、增删、暂停记录并查看召回解释。 |
| 持久化 | 监控器、水平位置、暂停/睡眠状态、左右速度、动画后端选择保存在本地偏好；重启恢复并对屏幕变更重新夹边。 |
| 隐私 | 原参考照片、开发期的 AI 候选、提示词与对比图只在忽略的 `art-source/` 等工作目录中，不进入源码提交或发布包；运行时不读取照片。AI API Key 用当前 Windows 用户的 DPAPI 加密保存，记忆文档本身是本地明文。 |

## 快速开始

### 直接运行发布版

发布目录是 [publish/win-x64-current](publish/win-x64-current)（不纳入 git）。它是自包含的 win-x64 单文件 EXE（约 162 MB），最终用户无需安装 .NET；需要保留同目录的 `Assets/Video/`（视频模式素材及 FFmpeg）。当前机器的桌面快捷方式 `DesktopPet.lnk` 指向这个 EXE。像素模式素材已嵌入，不依赖旁置 PNG。

### 开发环境

- Windows 10 或更高版本（x64）；WPF 项目目标 `net8.0-windows`，Core 与 Core.Tests 目标 `net8.0`。
- .NET 8 SDK（本机验证版本 8.0.427）。若 `dotnet` 不在 PATH，本机可用 `%USERPROFILE%\.dotnet\dotnet.exe`。
- 像素模式无需额外运行时。视频模式运行/发布需要本机准备好的 `.mov` 素材和 `tools/ffmpeg.exe`。源码仓库不跟踪大视频和 FFmpeg 二进制。
- 运行测试需 Windows 会话（Windows 测试会创建不可见的 STA/WPF 窗口，不弹到用户桌面）。

```powershell
# 全量测试：当前 279 Core + 80 Windows = 359 项
dotnet test DesktopPet.sln -c Release -m:1 --disable-build-servers

# 只运行应用（Release 调试构建）
dotnet build src/DesktopPet/DesktopPet.csproj -c Release
dotnet run --project src/DesktopPet/DesktopPet.csproj -c Release

# 发布自包含单文件到 publish/win-x64-current
./publish.ps1
```

`publish.ps1` 的处理：

1. `dotnet publish -c Release -r win-x64 --self-contained true`，单文件自包含并携带原生库；
2. 从 `videos/` 复制视频模式实际引用的四个顶层片段：`appear.mov`（仅保留作进入/退出资源）、`disappear.mov`（同上）、`idle-blink.mov`、`sigh.mov`；缺失会直接报错，避免交付残包；
3. 复制 `src/DesktopPet/Assets/Video/LeftWalk` 与 `RightWalk` 的六个行走片段；
4. 若存在 `tools/ffmpeg.exe` 则复制到发布目录 `Assets/Video/ffmpeg.exe`，并清理旧版无用片段；
5. 像素素材通过 csproj `EmbeddedResource` 进入程序集，无需额外复制。

> 发布前先退出正在运行的 `DesktopPet.exe`，否则文件被占用会导致发布失败。更新后由快捷方式重新启动；`HANDOFF.md` 顶部有本机每次发布的哈希、PID 与偏好备份路径。

## 目录结构

```text
DesktopPet.sln                  Core + WPF 应用 + 两套测试
publish.ps1                     发布脚本
README.md                       本文件（当前总览）
HANDOFF.md                      按时间倒序的详细实现/验证/发布记录
docs/
  README.md                     文档索引与新鲜度标记
  architecture.md               运行架构、状态机、数据流
  pixel-animation/README.md     像素动画当前规格与开发指南
  pixel-animation/pixel-master-brief.md  505 母版、风格与美术决策记录
  pixel-animation/idle-505-preview.gif  当前8帧预览（显示观感的4×放大模拟）
  prompts/ superpowers/         历史提示词、早期设计/计划（非当前实现说明）
src/DesktopPet.Core/            无 WPF 依赖的纯逻辑，可独立单测
  PetController.cs              待机/散步/拖动/睡眠等状态机
  PetGeometry.cs, ScreenPlacement.cs, DipTransform.cs  底边对齐、夹边、DPI/多显示器
  PetPreferences.cs, PreferencesStore.cs  偏好与原子读写
  AnimationTiming.cs, WalkMotion.cs, StrollSchedule.cs  视频动作计时/位移
  ChatSettings.cs, DeepSeekChatClient.cs, ChatSession.cs  聊天设置、请求与上下文
  ChatMemory*.cs, MemoryDigest.cs, MemoryDocument.cs, MemoryRecallStore.cs, MemoryBackup.cs  长期记忆
  EmotionState.cs, EmotionStore.cs  情绪衰减与持久化
  PixelAnimationManifest.cs, PixelPetAnimator.cs  像素清单解析/校验与逐帧时钟
src/DesktopPet/                 WPF 前端
  App.xaml(.cs), PetWindow.xaml(.cs)  入口、透明置顶底边窗口、托盘、菜单、后端切换
  PetVisual.cs, VideoPlayback.cs  视频渲染/FFmpeg 解码与回退
  PixelPetVisual.cs, IPetVisual.cs  像素渲染（源裁剪、视口、高质量缩放）
  ChatRuntime.cs, BubbleChatWindow.*, ChatWindow.*, ChatSettingsWindow.*, MemoryWindow.*, TrayController.cs  聊天/记忆界面
  Assets/DesktopPet.ico         内嵌应用/快捷方式图标
  Assets/Pixel/                 animations.json + character.png（8帧256×256源，嵌入）
  Assets/Video/                 LeftWalk/RightWalk 的本地视频素材（git忽略，发布时复制）
  Assets/README.md, Assets/Video/README.md  素材说明
tests/DesktopPet.Core.Tests/    279 项核心逻辑/聊天/记忆/像素时钟测试
tests/DesktopPet.Windows.Tests/ 80 项 WPF 渲染、窗口、聊天集成、视频解码测试
tools/ffmpeg.exe                本机视频解码依赖（git忽略，不随源码分发）
tools/make_photo_pet.py         早期照片抠图脚本（历史，不参与像素管线）
tools/prepare_pixel_master_references.py  像素母版参考图准备/对照
videos/                         源视频工作目录（*.mov git忽略；README.md 跟踪）
art-source/                     本机美术草稿、原始照片/AI候选/备份/QA（git忽略，禁止发布）
publish/                        发布输出（git忽略）
```

## 配置、状态与数据位置

所有用户数据位于 `%LocalAppData%\DesktopPet\`，发布/更新程序不会覆盖这些文件。

| 文件 | 格式/内容 | 说明 |
| --- | --- | --- |
| `preferences.json` | JSON：`monitorId`、`x`、`isPaused`、`isManualSleeping`、`leftWalkSpeed`、`rightWalkSpeed`、`usePixelAnimation` | 普通偏好；无 `usePixelAnimation` 的旧文件按 `false`（视频模式）读取。当前本机为 `true`。 |
| `ai-settings.bin` | 当前 Windows 用户 DPAPI 加密的聊天设置 | 包括 API Key、模型、角色设定、默认展示/气泡条数/关闭方式、是否记录记忆。默认模型 `deepseek-flash`，默认气泡显示 5 条（范围 3–5）。 |
| `memory.md` | UTF-8 本地 Markdown | 长期记忆，可在记忆面板安全编辑；每次重写自动备份。 |
| `memory.md.pending.json` | JSON | 尚未成功总结的会话队列，网络失败或退出时保留，下次重试；不是永久聊天记录。 |
| `memory-backups/` | 备份文件 | 每次改写记忆前的版本。 |
| `memory-recall.json` | JSON | 记忆召回的索引/元数据；具体字段由 `MemoryRecallStore` 维护。 |
| `emotion.json` | JSON：当前情绪与强度 | 回复成功后保存，重启或闲置时随时间恢复。 |
| `emotion.json.chat-diagnostics.jsonl` | JSONL 诊断 | 最近请求失败原因等，不含正文或密钥，轮换保存。 |

聊天请求发往 `https://api.deepseek.com/chat/completions`，默认关闭 thinking；网络/API 费用由用户自己的 Key 决定。未配置 Key 时桌宠与像素动画仍完全离线可用。**不要提交或分享 `%LocalAppData%\DesktopPet\`、`art-source/`、`ai-settings.bin` 或源照片。**

## 测试与验证范围

- 最近一次全量：**279 Core + 80 Windows = 359 项全部通过**，Release 构建通过。
- Core 测试覆盖状态机/散步几何与定时、偏好原子读写、聊天 JSON/错误恢复、记忆解析/摘要/备份/召回、情绪衰减、像素清单与动画时钟等。
- Windows 测试覆盖 `PetWindow` 路由与尺寸、视频解码/透明度、聊天窗口/气泡/设置、聊天会话集成、记忆面板以及像素渲染。像素测试实际用 `RenderTargetBitmap` 验证 96/192 DPI 输出、8帧逐帧推进、窗口在像素/视频尺寸间切换、保存偏好与实际显示关闭；还会解码运行时全部8帧，检查已清理的脸颊坐标保持干净的白皙肤色 `#F8D6BD`。
- 单元/集成测试不访问真实用户偏好和记忆，不调用真实 DeepSeek API；实际发布后的桌面验证记录在 `HANDOFF.md`。

## 已知限制与注意事项

- **像素模式是待机外观试验版**：所有状态映射 `idle`，无自动散步、无眨眼/挥手/睡眠/拖动专属动画；当前只有505一套固定形象。若要替换为其它形象或真正表情动作，需重新制帧并通过嵌入资源/清单计时测试。
- **高分辨率不等于更大显示面积**：256×256 是嵌入源分辨率；80×124 DIP 的显示大小不变。100% 下仅80×124物理像素，非整数DPI由WPF高质量重采样，不再保证逐像素硬边。源视口之外的256画布透明边距不显示。
- **视频素材不在源码仓库里**：本机工作副本的 `videos/`、`src/DesktopPet/Assets/Video/LeftWalk|RightWalk/` 与 `tools/ffmpeg.exe` 被 `.gitignore` 忽略；`publish/win-x64-current` 才是可分发集合。新克隆缺少这些时 `publish.ps1` 会报缺素材，视频模式不可用，但像素模式不依赖它们。复制 FFmpeg 前需自行确认许可与再分发条款。
- **左右行走并不对称**：左侧有转身/起步/循环/收步，右侧三段各播放一次；只有实际行走段产生水平位移。这是现有素材和 `StrollSchedule` 的设计结果。
- **混合 DPI 多显示器**：单显示器任意缩放、同缩放多显示器已验证；混合缩放（如150%主屏+100%副屏）跨屏定位仍需真实硬件验证，可能偏移后重新夹边。
- **AI 输出不确定性**：回复可能超时/被过滤/为空（有空回复重试与情绪 JSON 回退），记忆总结依赖模型质量；情绪/记忆文件损坏时有容错但不保证恢复所有内容。PixelLab 仅是开发期制图服务，运行时不依赖 PixelLab，其额度/订阅与桌宠运行无关。
- **许可**：仓库目前未包含 LICENSE 文件，默认按全部权利保留处理；第三方素材（角色参考、视频、FFmpeg、PixelLab 输出）各有自身条款，公开分发前需逐一确认。

## 进一步阅读

- [HANDOFF.md](HANDOFF.md)：每条功能的实现细节、测试结果、发布哈希、备份位置与踩坑记录（最新在最上）。
- [docs/README.md](docs/README.md)：文档导航，分清“当前有效”与“历史存档”。
- [docs/pixel-animation/README.md](docs/pixel-animation/README.md)：清单字段、256源/80显示、8帧、清理记录、验证清单和后续动作扩展。
- [docs/architecture.md](docs/architecture.md)：核心与 WPF 分层、状态驱动渲染、聊天/记忆/情绪数据流及不变量。
