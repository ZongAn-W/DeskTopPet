# 工作交接记录

这份文档用于记录每次开发后的实现结果、验证方式和后续注意事项。后续工作完成后，请在顶部追加一条记录。

## 2026-12-22：按反馈把皮肤肤色提亮去黄一档

- 用户说“把脸部肤色变白一点”（延续清理色斑后的美化，不是换妆容模板）。先用同源clean帧做三档加色对照 `art-source/qa/fair-skin-options.png` 和实际显示大小对照；选中间自然档，保留暖调阴影，不采用更白的象牙档以免过淡。
- 在 `.../pixminimax-4f-pinned-seed505/clean-fair/frame-01..04.png` 生成最终关键帧：只重映射7个既有暖肤色档，RGB各统一加 `(+5,+13,+23)`（上限255）：`F3C9A6→F8D6BD`（主肤色）、`FCD3AE→FFE0C5`、`EBB894→F0C5AB`、`DCAA87→E1B79E`、`D4A583→D9B29A`、`BE8D6C→C39A83`、`CA9B7B→CFA892`。每关键帧重着色约2,687–2,703个皮肤像素（含脸/耳/脖/双手，保持肤色一致）；非皮肤颜色、眉毛/眼睛/嘴唇线条/头发高光/衣服与轮廓均未重画；每帧颜色数保持不变，旧肤色档在关键帧中清零。`clean/`保留提亮前存档，`raw/`原始母版继续保留。
- 用 `clean-fair/` 重新合成4张256原生中间帧，最终8帧在 `.../idle/seed505-8f-interpolated-256-clean-fair/`；重写运行时 `Assets/Pixel/character.png`（2048×256 RGBA；确认新主色像素17093个、旧主色像素0）与 `docs/pixel-animation/idle-505-preview.gif`；清单尺寸/时序未变。QA对比 `art-source/qa/fair-skin-before-after.png`。
- 测试把肤色回归断言更新为 `All_eight_embedded_frames_have_clean_fair_cheek_skin_without_freckle_pixels`：全部8帧的46个脸颊坐标解码为RGBA(B189,G214,R248,A255)=#F8D6BD。全量仍 **279 Core + 80 Windows = 359项**通过。同步更新根README、像素README（新增7档映射表）、美术brief、Assets说明；本地Markdown链接52个全部可达。
- 部署：备份偏好 `art-source/backups/preferences-before-fair-skin-publish.json`，WM_CLOSE优雅关闭上一版PID41132；重新 `publish.ps1` 生成 EXE 162,186,821 bytes，SHA-256 `B470682A83798E256C6F8164C89D5487E75B9170251840B6345A790656D938C2`，更新 `使用说明.txt`。通过快捷方式启动验证：新进程 PID48932，Responding=True，可见窗口仍80×124 px，位置 x=1577、y=895，偏好保留肤色版对应像素模式/速度/位置。

## 2026-12-22：整体文档梳理（当前版与历史存档分离）

- 重写根 [README.md](README.md) 为中文当前总览：两种动画后端规格/依赖、功能表、快速开始/发布脚本行为、真实目录结构、本地数据与隐私、359项测试范围、已知限制。移除旧“PNG逐帧为运行时/已提交回退/180×210唯一画布”等错误陈述，也不再引用不存在的Character帧。
- 新增 [docs/README.md](docs/README.md) 文档索引与新鲜度标记（当前有效 vs 历史存档），新增 [docs/architecture.md](docs/architecture.md) 说明Core/WPF分层、状态机/双后端切换、视频与像素数据流、清单契约、持久化、聊天/情绪/记忆数据流和不变量。核对后特别更正：切换像素后端运行中立即生效，但`UsePixelAnimation`在正常退出保存偏好时才写入；视频不可用时不再回退PNG/矢量，只报“视频源不可用”。
- 重写 [docs/pixel-animation/pixel-master-brief.md](docs/pixel-animation/pixel-master-brief.md) 为定稿美术决策记录：512母版→256输入→seed5054帧→清理46像素/张→256上8帧；如实记录被否决的原生8帧、旧小图插值、未接入的紫眸/蜜桃妆草稿；最初90×105/24色提案原文移至 [docs/archive/pixel-master-brief-v1-90x105.md](docs/archive/pixel-master-brief-v1-90x105.md)。同步润色 [docs/pixel-animation/README.md](docs/pixel-animation/README.md)：清单version1可选viewport/display缺省规则、验证清单、预览为显示观感模拟。
- 重写 [src/DesktopPet/Assets/README.md](src/DesktopPet/Assets/README.md)、[src/DesktopPet/Assets/Video/README.md](src/DesktopPet/Assets/Video/README.md)、[videos/README.md](videos/README.md)：当前嵌入像素素材、本地视频真实分组/跳帧/查找顺序/发布白名单、旧动作源与历史脚本的区别。只更新 [.gitignore](.gitignore) 的过期注释，不改忽略规则。
- 文档QA：本地Markdown链接检查全部可达（历史原文的失效相对链接已改为指向当前文档）；全量测试仍为此前记录的 **279 Core + 80 Windows = 359 项通过**，本次仅改文档/注释，无行为或素材改动，无需重新发布。

## 2026-12-22：清理 seed505 基础帧脸颊褐色杂点

- 定位：PixelLab 原始母版和 seed505 生成帧的脸颊上就带有 AI 留下的棕褐色像素簇（左侧成片、右侧数点），80×124 重采样后更显脏；与渲染/缩放bug无关，之前接入的脸部模板均未用于运行版。
- 保留 `raw/frame-01..04.png` 不改作原始证据；在 `candidates/idle/pixminimax-4f-pinned-seed505/clean/` 生成清理版四帧。逐帧核对后，对同样位置的 **46 个杂点像素**（左脸41、右脸5，颜色只来自 `#DCAA87/#EBB894/#D4A583` 且位于皮肤内部，避开鼻影、嘴部阴影、发际/脸部轮廓渐变）替换为主肤色 `#F3C9A6`；不改五官、发型、衣服，不新增妆容。前后对比见 `art-source/qa/freckle-clean-before-after.png`。
- 用清理后的256关键帧重新做预乘Alpha 50%插值8帧，保存 `candidates/idle/seed505-8f-interpolated-256-clean/`；运行时 `Assets/Pixel/character.png`（8×256=2048×256）与 `docs/pixel-animation/idle-505-preview.gif` 均更新为清理版，`animations.json` 尺寸/视口/显示/时序不变（256×256源、viewport160×248、display80×124、8帧×300ms）。
- 测试新增 `PixelAnimationVisualTests.All_eight_embedded_frames_have_clean_cheek_skin_without_freckle_pixels`：解码嵌入的全部8帧，断言46个坐标都恢复为肤色#F3C9A6，防回流。全量 **279 Core + 80 Windows = 359项**通过。
- 部署：备份偏好 `art-source/backups/preferences-before-clean-publish.json`，WM_CLOSE关闭上一版PID46144；`publish.ps1`生成 EXE 162,186,821 bytes，SHA-256 `73D1532E6D68E02ECE8A2518A776FBD5A334D94D5992960B184F66BEAE284ADB`，更新 `使用说明.txt`。通过快捷方式启动验证：新进程 PID41132，Responding=True，可见窗口80×124 px，位置 x=1577、y=895，usePixelAnimation=true、速度与位置保留。

## 2026-12-22：保持 80×124 显示大小，运行时源帧恢复为原生 256×256

- 用户问为何不能保持现在大小而分辨率256×256。确实可以：之前是为1:1硬像素显示而把运行素材预先缩成80×124，并非技术限制。现改为**源图保持256×256、显示仍80×124 DIP**，由WPF在渲染时高质量缩小；屏幕在100%缩放下仍只有80×124物理像素（这是显示面积决定的信息上限），但嵌入素材完整保留256细节，200%等更高DPI时可直接用160×248源视口无需插值。
- 清单协议在version1内增加可选 `viewport {x,y,width,height}` 与 `display {width,height}`（均校验）；省略时兼容旧行为 canvas×scale。`PixelPetVisual`按 `frameRect+viewport` 从嵌入表裁剪缓存，DisplayWidth/Height读 `display`，源视口大于显示尺寸时用 `BitmapScalingMode.HighQuality` 缩小，否则NearestNeighbor。`PetWindow`动态窗口尺寸逻辑不变，仍为80×124，菜单/状态/快捷键均不变。
- `Assets/Pixel/animations.json`：canvas256×256 scale1、viewport(48,0,160,248)、display80×124、8帧×300ms；`Assets/Pixel/character.png` 改为在256原始帧上做50%预乘Alpha插值的8帧横排2048×256（原4个keyframes仍为PixelLab原帧，4个中间帧为256原生合成），保存于 `art-source/pixel-pet/candidates/idle/seed505-8f-interpolated-256/`。旧的80×124运行帧素材仍留在 `seed505-8f-interpolated/` 备份。
- 测试：Core新增viewport/display校验测试；Windows测试改为检查manifest源256×256、视口160×248、显示80×124、8帧×300ms、原帧硬透明；WPF RenderTargetBitmap实际渲染校验96DPI下80×124输出非空且出现重采样半透明/丰富过渡色，192DPI下160×248输出。全量 **279 Core + 79 Windows = 358项**通过。`docs/pixel-animation/README.md`已更新，预览GIF重新生成（仍表现相同显示观感）。
- 部署：备份偏好 `art-source/backups/preferences-before-hires-publish.json`，WM_CLOSE关闭上一版PID16116，重新 `publish.ps1` 生成 EXE 162,186,821 bytes，SHA-256 `20A91F0B428C3B71FE92C1825AED983849456DAA81962A5748EF5D4ACB7EB323`；更新 `使用说明.txt`。通过桌面快捷方式重启并验证：新进程 PID46144、Responding=True，可见窗口仍 **80×124**（x=1577,y=895，用户把窗口拖到了新位置），偏好保留 usePixelAnimation=true/位置/速度。运行中的嵌入清单为 canvas256×256、viewport160×248、display80×124、8帧×300ms。实际WPF渲染截图存 `art-source/qa/wpf-256-source-display-80x124.png`（仅内部QA）。

## 2026-12-22：发布 8 帧待机版并重启

- 备份偏好到 `art-source/backups/preferences-before-8frame-publish.json`，WM_CLOSE 优雅关闭上一版（PID14864），重新 `publish.ps1`。新发布 EXE 162,146,373 bytes，SHA-256 `08DE670B31E4989CBF314C6023CD76C0A2DF74C9D64BDDEEE0F83A0F3130BBB6`；`使用说明.txt` 更新为「80×124、8帧、每帧300ms、一轮2.4秒（4原帧+4过渡帧）」。
- 通过桌面快捷方式启动验证：单一新进程 PID16116，Responding=True，可见窗口80×124 px，位置 x=1542、y=895（底边1019，延续用户拖动后的 x）。偏好保留 usePixelAnimation=true、位置与速度。PixelLab 账户余30次生成；未修改 AI/情绪/记忆数据。

## 2026-12-22：待机呼吸增加到 8 帧（505 关键帧插值）

- 用户希望从 4 帧增加到 8 帧。再花 2 次 PixelLab 生成（余 30 次）试了 `animate_image_pixminimax` 8 帧固定首尾 seed505-run2 与 seed515：前者轮廓在帧间明显变窄再变宽（宽123→112→123）并伴随头脸重画闪动，后者头发顶部/身体整体上下漂移且全区域闪动；输出在 `art-source/pixel-pet/candidates/idle/pixminimax-8f-pinned-seed505-run2/`、`pixminimax-8f-pinned-seed515/`，均不采用。
- 采用保持505观感的方案：用当前80×124的4张关键帧（PixelLab frame-01..04的半尺寸版），在每对相邻关键帧（F1→F2→F3→F4→F1）之间做预乘 Alpha 50% 插值，得到4张中间帧，共8帧：`F1, blend(F1,F2), F2, blend(F2,F3), F3, blend(F3,F4), F4, blend(F4,F1)`，保存于 `art-source/pixel-pet/candidates/idle/seed505-8f-interpolated/`（frame-00..07、预览GIF、2×接触表）。
- 运行时 `Assets/Pixel/character.png` 更新为8帧横排640×124，`animations.json` 为80×124、`idle` 8帧、每帧300ms（仍为2.4秒一轮，采样时间减半）；`docs/pixel-animation/idle-505-preview.gif` 更新为8帧×300ms、实际尺寸4×最近邻放大，README同步说明4原帧+4插值帧。
- 测试更新并全量通过：278 Core + 79 Windows = 357项（8帧×300ms的边界/循环推进，其余尺寸/渲染断言不变）。需要再次优雅关闭运行中的旧版、重新 publish 并通过快捷方式启动后生效。

## 2026-12-22：发布半尺寸慢呼吸版并重启快捷方式

- 备份偏好到 `art-source/backups/preferences-before-half-publish.json`，用 WM_CLOSE 优雅关闭上一版505进程（退出时保存了用户拖到的新位置 x≈1504.67），重新运行 `publish.ps1`。新发布 EXE 162,117,701 bytes，SHA-256 `5F3452926C2FCF843B8D68BF0BF5F0F77E461359D973FE14913B5EE00AAFE63`；`使用说明.txt` 同步为 80×124、每帧600ms、一轮2.4秒。桌面快捷方式目标路径不变（仍指向 publish/win-x64-current），偏好保留 usePixelAnimation=true 与位置/速度。
- 通过快捷方式启动验证：新进程 PID 14864，Responding=True，路径哈希等于新发布 EXE；可见窗口 80×124 px，x=1505、y=895（底边与工作区底1019对齐，上一版 y=766）。用户数据中的 AI 设置/情绪/记忆文件未改。

## 2026-12-22：505 待机版缩小一半并放慢呼吸

- 用户反馈「呼吸太快、模型太大，大小变小到现在的一半」。运行时四帧仍取 seed505 的 `frame-01..04`，但在先前160×248视口基础上用预乘 Alpha + Lanczos 缩到 **80×124**（线性一半、面积四分之一）；`Assets/Pixel/character.png` 改为4帧横排320×124，`animations.json` canvas 80×124 scale1，每帧 **600ms**（原180ms），一轮 **2.4s**（原0.72s）。因半尺寸重采样，帧边缘含半透明过渡色（132级以内的 Alpha），不再是硬透明；原始生成帧仍保留在 art-source，可随时恢复160×248硬边版本。
- `PetWindow` 的窗口尺寸取自清单，像素模式窗口自动变为80×124 DIP（约2.1×3.3cm；可见角色约62×112 DIP）；视频模式与动态几何逻辑无需额外改动。菜单标签仍为「像素动画（505 待机）」，右键状态标签仍为「动画源：像素帧（505）」。
- 测试更新：Windows 像素测试断言80×124画布/裁剪、四帧×600ms、半透明边缘存在、WPF渲染在96DPI 1:1与192DPI 2×时最近邻块一致（预乘Alpha容差）；逐帧推进与保存像素偏好显示关闭测试同步600ms节奏。全量 **278 Core + 79 Windows = 357 项**通过；`docs/pixel-animation/README.md` 与 `idle-505-preview.gif`（实际尺寸4×最近邻放大）同步。下一步需关闭当前运行实例后重新执行 `publish.ps1` 并重启快捷方式才能让桌面生效（见下条发布记录）。

## 2026-12-22：发布 505 待机版并更新桌面快捷方式

- 先备份 `%LocalAppData%\DesktopPet\preferences.json` 到 `art-source/backups/preferences-before-505-publish.json`，再用 WM_CLOSE 优雅关闭两个旧发布版进程（8900/18788），等待其正常退出并保存状态；随后运行 `publish.ps1` 重新生成 `publish/win-x64-current/DesktopPet.exe`（162,121,797 bytes，SHA-256 `2F32B49C80C5568EA8F2F7238E2129773B8FBAF30E820AC0767E05BA357927E3`，11 个视频/FFmpeg 素材共 352.1 MB，像素素材已嵌入单文件）。
- 在偏好中设 `usePixelAnimation: true`（其余 x/速度/监控器不变），桌面快捷方式 `C:\Users\29737\OneDrive\Desktop\DesktopPet.lnk` 的 TargetPath/WorkingDirectory 指向新的 `publish/win-x64-current/DesktopPet.exe`，图标改用该 exe 内嵌图标，Description 标为「像素女孩（505 待机试验版）」；原 lnk 备份在 `art-source/backups/DesktopPet-before-505-publish.lnk`。
- 通过快捷方式启动验证：仅一个 DesktopPet 进程（PID 46280），Responding=True，路径哈希与发布 EXE 一致，窗口可见且为 160×248；未修改 AI 设置、情绪、记忆数据文件。后续如需再次发布：先退出运行中的实例再跑 `publish.ps1`，避免 exe 被占用。

## 2026-12-22：PixelLab MCP 试生成待机动画，接入用户选中的 seed 505

- 通过已连接的 PixelLab MCP（trial）用 `animate_image_pixminimax` 以 `candidate-01-256-cutout.png` 为首尾参考生成待机候选，共试 5 个任务、花 8 次生成：8 帧未固定 seed101（1 次，头脸轮廓闪）、4 帧固定首尾 seed202（1 次，最稳）、标准 `animate_image` 4 帧 seed303（4 次，缩放/闭眼变形）、8 帧固定 seed404（1 次，中间重复帧+跳变）、4 帧固定首尾 seed505（1 次）。账户余 32 次。用户偏好 **seed505 的观感**，选它做首次试验；其轮廓在帧间约有 1px 的水平变化（强行平移对齐反而更差，已放弃，不改原帧）。生成帧是重新绘制：256 母版约121色，输出约49～53色，硬透明，衣料细节略平。
- 运行时素材改为 `Assets/Pixel/character.png`（从 seed505 的 `frame-01..04` 各取 256×256 的中间 160×248 视口，四帧横排 640×248）和新的 `animations.json`（canvas 160×248 scale1；`idle` 4 帧×180ms 循环；全部 `PetState` 暂映射 `idle`；无 blink/clickGesture）。旧 90×105 Pillow 占位图、占位生成脚本和其预览已删除。原始512母版、256透明版、各候选原帧/对比图仍在 git 忽略的 `art-source/pixel-pet/`。
- `IPetVisual` 增加 `DisplayWidth/DisplayHeight`，`PixelPetVisual` 不再写死180×210而是取清单画布×缩放；`PetWindow` 的 `_petWidth/_petHeight` 随后端变化（视频180×210，像素160×248），启动时先选后端再按对应尺寸放置，运行中切换围绕底边中点缩放并保存；像素模式暂禁止自动散步，聊天气泡/完整窗口定位使用动态尺寸。`docs/pixel-animation/README.md` 已改写为当前505规格并附 `idle-505-preview.gif`；`pixel-master-brief.md` 顶部注明512/256实际采用、90×105仅为历史规格。
- 验证：Release 构建 0 警告 0 错误；全量 **278 Core + 79 Windows = 357 项**通过。Windows 测试更新为断言新清单画布160×248、1个 idle 片段/4帧×180ms、硬透明、逐帧推进与循环、WPF 实际渲染在96DPI下1:1及192DPI下2×逐像素一致、窗口切换时宽高160×248/180×210与保存像素偏好的 Show/Close。150%等非整数系统缩放会1源像素映射1.5物理像素而不均匀，已写入文档。未替换或重启正在运行的 publish/win-x64-current（仍是旧视频版）；可直接运行 `src/DesktopPet/bin/Release/net8.0-windows/DesktopPet.exe` 右键切到「像素动画（505 待机）」试用。

## 2026-12-22：像素母版第一步——参考整理与角色规格

- 查看 `照片帧/` 两张参考：正脸是 Q 版大头女孩，黑色中分长卷发、灰色长款大衣、白衬衫、蓝色直筒牛仔裤、黑白帆布鞋，绿幕背景。之前 Pillow 占位角色的紫发紫裙与参考完全不符，仅作为管线占位，不再作为美术方向。
- 新增 `tools/prepare_pixel_master_references.py`（Pillow+numpy）：对两张照片做绿幕抠像、去绿边、按角色裁切并留边；输出到被 `.gitignore` 忽略的 `art-source/pixel-pet/`（透明 PNG、中性底 PNG、棋盘底检查图、20 色聚类草案），不改 `照片帧/` 原图，不提交私有参考。
- 新增 `docs/pixel-animation/pixel-master-brief.md`：角色必须保留的五官/发型/服装特征、90×105 母版占比与脚底基线、像素语言、调色板草案、图生图正反提示词与参数、本步验收标准。下一步是用正脸参考生成 3～4 个母版候选，选中并人工修成正式母版后才生成动画；本次未调用任何外部 AI 服务，也没有伪造正式像素美术。

## 2026-12-22：像素动画原型（占位角色 + 数据驱动播放器）

- 新增 `Assets/Pixel/animations.json` 与 `placeholder.png`：90×105 逻辑画布、2× 最近邻铺满 180×210 窗口、24 色占位像素女孩，共 5 个片段 36 帧。`idle` 8 帧循环并轻微呼吸；`blink` 2 帧仅覆盖眼睛的半闭/闭眼叠加层；`walk_right` 8 帧原地循环；`walk_left` 为其逐帧水平镜像；`wave` 10 帧单次挥手并 `next: idle`。全部 RGBA 透明通道为 0/255。`tools/make_placeholder_pixel_pet.py` 可重复生成素材、清单、GIF 与接触表，仅需 Pillow。
- 新增 `DesktopPet.Core.PixelAnimationManifest`（解析与校验清单、必须覆盖全部 `PetState`）和 `PixelPetAnimator`（按每帧独立毫秒推进、循环/单次/next 衔接、随机眨眼叠加调度、可重播手势，纯逻辑不依赖 WPF）。`PixelPetVisual` 从嵌入资源加载 PNG，裁剪帧并用 `NearestNeighbor`+`Aliased` 绘制；像素模式不启动 FFmpeg、不读入视频素材。清单/素材错误时拒绝切换并保留视频回退。
- `PetWindow` 通过 `IPetVisual` 在两个渲染后端间切换：右键菜单 → 动画模式 → 视频动画（完整）/ 像素动画（原型），运行中即时切换并记住选择；`PetPreferences.UsePixelAnimation` 默认 false，旧偏好文件缺字段仍为视频。`PetWindow` 新增 internal 构造重载注入 `PreferencesStore` 供隔离测试。醒着点击时像素模式在设置状态后调用 `TriggerClickGesture()`，连点会重播 `wave`，约 1.05 秒后回待机；睡觉点击仅唤醒不挥手。窗口关闭仍走 `CloseAfterExitAnimation`，像素后端会投递完成回调，等待记忆整理的流程不变。
- 像素模式当前仅替换渲染：位移仍由原 `PetController` 的 `WalkingLeft/Right` 阶段驱动，`walk_*` 原地循环。除 Idle / WalkingLeft / WalkingRight 外，其余状态在 `stateMap` 中暂映射到 `idle`，所以转身/站定阶段会原地待机，睡觉/拖动也没有专门占位图；正式素材到位后改映射即可。
- 新增规格文档 `docs/pixel-animation/README.md` 与预览 `placeholder-preview.gif`、`contact-sheet.png`。新增 Core 测试 `PixelAnimationTests`（9 项：清单校验、逐帧时长、循环、状态映射、眨眼调度、手势/next、末帧保持）及 `PreferencesStoreTests.Pixel_animation_choice_round_trips_and_defaults_to_video`；Windows 测试 `PixelAnimationVisualTests`（6 项：嵌入清单/裁剪、RenderTargetBitmap 逐像素确认 100% 下 2× 和 150% 下 3× 最近邻硬边、眨眼与挥手驱动、窗口后端切换、保存像素偏好后实际 Show/Close 完整关闭）。
- 验证：Release 构建 0 警告 0 错误；全量 278 项 Core + 79 项 Windows，共 357 项通过。100% 与 150% 渲染逐像素精确；125% 是 2.5 个物理像素/逻辑像素，最近邻不会产生模糊新颜色，但像素块宽度会 2/3 交替，本原型未做物理屏采集，后续可按设备像素取整优化。测试用占位窗口仅使用临时偏好/设置路径，不调用真实 API。未替换或重启正在运行的 `publish/win-x64-current` 发布版，未调用 `publish.ps1`；下次发布才会把像素素材随程序嵌入。

## 2026-12-22：整理项目目录与发布脚本

- 清理生成物与旧版本：删除 `publish/` 下 5 个旧版本目录（保留并仍由桌面快捷方式使用的 `publish/win-x64-current`）、`artifacts/` 中 3 个旧发布副本，以及各 QA/工程目录的 `bin`、`obj`；保留 QA 源码、截图和报告（`artifacts/` 现约 1.4 MB）。
- 删除空的 `src/DesktopPet/Assets/Character/`；当前发布包中删除已不被 `VideoClipCatalog` 引用的 7 个顶层旧片段（stand-right、turn-right、turn、walk-*，约 154 MB）。`videos/` 原始素材全部保留，未改运行数据与设置。
- `publish.ps1` 改为仅复制四个实际使用的顶层片段 appear/disappear/idle-blink/sigh（缺少即报错），并清理发布目录中已知的旧顶层片段；左右行走片段和 ffmpeg 仍按原逻辑复制，避免旧片段再次进入发布包。
- 验证：清理后从干净树运行 `dotnet test DesktopPet.sln -c Release -m:1`，通过 268 项 Core + 73 项 Windows（共 341 项）；随后再次移除生成物。发布目录 11 个素材/ffmpeg 的 SHA-256 与源文件一致，两个运行中的桌宠进程仍正常响应、未重启。项目（不含 `.git`）由约 8.25 GB 降至约 1.0 GB；本次仅修改 `publish.ps1` 与本文档。

## 2026-11-06：借鉴 dsh-fish-memory 改进长期记忆

- 调研 DSH 插件 dsh-fish-memory（v1.5.5，月下载约2.1万）的记忆设计：带鲜活度衰减的条目库、常驻事实与事件分开注入、按稀有度检索词打分、注入预算与召回说明、写前备份与按 id 合并。未安装插件，只把 npm 包解到临时目录阅读源码。
- 新增 `MemoryDigest`：把 memory.md 解析成条目后分两路注入——`关于她`、`偏好`、`约定`、`计划与约定` 等主题的长期事实每轮都带，其余事件按“词面相关度75% + 新鲜度25%”排序，整段上限1400字、常驻事实上限600字；条目以 `YYYY-MM-DD：` 或 `2026年8月1日：` 开头时剥掉日期前缀并渲染成“3天前/去年 09-17”，无日期条目原样保留。估算长度不超过预算时仍整份注入，小文档行为不变。
- 摘要提示词改为：一条只记一件事、带日期的条目以 `YYYY-MM-DD：` 开头、长期事实放 `## 关于她`、一次性事件放 `## 一起经历的事`、计划放 `## 计划与约定`，并禁止编造或把不确定日期写成确定日期。聊天注入从 JSON 字符串改为 `<memory>` 纯文本块，护栏说明“只作背景事实、相对时间由程序计算”。
- 新增 `MemoryBackup`（覆盖前备份到 `memory-backups/`，保留10份）与 `MemoryRecallStore`（`memory-recall.json` 记录上次召回）。`ChatMemory` 新增 `ReadContextFor(query, now)`；`ChatRuntime` 每次发送前调用并保存报告；记忆管理面板新增“上次回复带上了 N 条记忆”，悬停显示未带上的条目及原因。
- 顺手修复 `ChatRuntime.cs` 里双重编码的空输入提示，改为“请先输入想说的话。”。
- 验证：`dotnet build DesktopPet.sln` 0 警告 0 错误；`dotnet test DesktopPet.sln -m:1` 通过 268 项 Core + 73 项 Windows（共341项）。新增 MemoryDigestTests（全量/超预算筛选/中文日期/无日期/空文档）、MemoryBackupTests、面板召回说明测试；更新 3 个断言旧 JSON 注入的测试。
- 本机原本只有 .NET 运行时、没有 SDK，已用 dotnet-install 安装 8.0.427 到 `%USERPROFILE%\.dotnet`（未改 PATH、未改系统安装）。未调用真实 API、未改用户正式记忆文件、未生成新发布包。

## 2026-10-14：明确自动记忆分类格式

- 确认正式记忆条目位于文档标题下，没有二级主题标题，面板按既定规则显示未分类。摘要提示原先仅要求按主题分组并允许原样返回，未规定面板所需的标题结构。
- 摘要明确要求所有新旧条目位于 ## 主题名 下，没有新事实时也整理旧未分类条目；保持事实、日期、不确定性与原意。未修改正式记忆或调用真实API。
- 核心261项测试通过。独立自包含包 publish/win-x64-memory-classification-fix 配齐动画与FFmpeg；后续结束成功聊天时才执行整理。

## 2026-10-14：将默认启动包切换到空回复修复版

- 用户仍遇到旧版“没有返回可用回答”提示。确认桌面快捷方式指向 publish/win-x64-current，而该目录仍是10月12日构建；当前运行进程来自新修复包，诊断日志尚未生成。
- 将独立自包含修复包的22个文件复制到默认启动目录并逐一 SHA-256 校验。DesktopPet.exe 哈希为 9FAE2FADA2DD3A3772A9FF53A4A39911B4649583D86AA8BF8A5A2929C7ABA75F；快捷方式继续指向默认目录，因此后续启动会使用修复版。未结束当前进程或更改用户数据。
## 2026-10-14：空回复恢复与诊断

- 空正文自动重试一次；情绪 JSON 请求两次为空后，移除情绪格式要求并改用普通文本，保持原有情绪。普通文本也最多重试一次，最多四次请求；网络、HTTP、截断、过滤及取消不按空正文重试。
- 优先识别 finish_reason=length/content_filter，空正文不再遮蔽截断原因。失败诊断只记录时间、失败类型、JSON模式、受限响应编号和结构标志，不记录正文、推理或密钥；日志 emotion.json.chat-diagnostics.jsonl 单份约256KB，保留上一份。
- Release 核心261项和Windows72项测试全部通过，共333项。新增覆盖JSON重试、普通文本回退、情绪保持、日志隐私、重试上限、截断/过滤和取消。未调用真实API。
- 独立自包含发布包 publish/win-x64-empty-reply-fix 已生成，包含视频和FFmpeg。未替换旧版、启动程序或修改用户数据。
## 2026-10-12：将所有旧发布包更新为回复格式修复版

- 按用户要求，将 `publish/win-x64`、`publish/win-x64-current`、`publish/win-x64-memory-panel` 及 `artifacts/deepseek-chat-publish`、`artifacts/stroll-direction-publish`、`artifacts/walk-smooth-publish` 六个旧发布目录更新为已验证的修复版；程序、PDB、18个素材/FFmpeg文件及说明共22个文件逐一复制并核对 SHA-256，没有删除文件。
- 六份 EXE 均与 `publish/win-x64-reply-format-fix/DesktopPet.exe` 一致，SHA-256 为 `EB0E1586FDAEEB2FCCFBF6720D947528CA9B6A3CCE1B40C9693F7557631997A2`。安装脚本在 `artifacts/install-reply-format-fix.ps1`。
- 唯一找到的日常启动入口为 `C:/Users/29737/OneDrive/Desktop/DesktopPet.lnk`，继续指向 `publish/win-x64-current/DesktopPet.exe`，现在该目标已是修复版。开始菜单、Startup、Run/RunOnce及计划任务未发现额外启动入口；QA开发构建不作为发布包处理。
- 替换时无桌宠进程运行，未启动程序或调用真实API。用户目录中设置、情绪、记忆、待整理记忆和桌宠偏好五个文件安装前后的哈希全部一致。

## 2026-10-12：聊天回复格式容错

- 修复代码问答中以代码围栏开头的普通回复被当成情绪 JSON 解析而报错的问题；仅解包完整的 JSON/无语言围栏内的情绪对象，普通代码、Markdown 及无情绪字段的 JSON 答案保留原文。
- 正文有效但情绪名称、强度或字段缺失时仍提交正文，沿用当前情绪。正文缺失或 JSON 损坏时最多重新请求一次，只补充格式纠正提示，不把损坏响应写入历史或记忆。取消、清空、网络/API 错误和服务明确报告截断时沿用已有处理。
- 聊天回复上限从1024增至3072 tokens，并补充代码、换行、引号和反斜杠的 JSON 转义示例；记忆摘要仍为4096。格式重试可能多产生一次 API 请求。
- Release 验证通过254项核心测试及72项 Windows 测试，共326项，构建无警告。新增覆盖代码/JSON围栏、代码块后接说明、多个代码块、普通JSON答案、正文与情绪分离校验、格式重试上下文、两次失败、取消/清空、截断及网络错误不重试；Windows测试验证两个视图、情绪持久化和长期记忆只使用正文。
- 按用户选择，生成独立自包含版本 `publish/win-x64-reply-format-fix/DesktopPet.exe`，已复制视频与 FFmpeg，用户手动退出旧版后启动新版。未替换或重启当前进程，未调用真实 DeepSeek 或修改正式设置及记忆。

## 2026-10-10：记忆管理面板

- 完整聊天窗口右上角的文档按钮打开非模态“记忆管理”窗口；每个聊天窗口复用同一个面板，并保留“打开文档”入口。
- 按 Markdown 原有主题分组，支持内容/主题搜索、逐条编辑内容和主题、添加、删除、撤销和重新读取。修改先留在草稿，保存后写入 UTF-8 文档；关闭面板及正常退出程序前处理未保存修改。支持 Ctrl+S、Ctrl+F、Esc。
- “自动记录新记忆”开关持久化到已有 DPAPI 加密设置，AI 设置保存保留该字段。暂停阻止新记录与待办整理，已有记忆仍用于聊天，恢复后重试旧待办。
- 按用户确认，手动保存丢弃此前当前/待整理对话，使旧摘要失效；保存前已发出的迟到聊天也不重新进入长期记忆。文档被后台或外部改变时拒绝覆盖并保留草稿。
- 新增不可变 `MemoryDocument`，按源文本范围编辑并保留其他主题、换行和未修改格式。面板记忆内容使用普通文字，嵌入 Markdown 标题/围栏等会显示说明并保留草稿；总长度超限有明确提示。不虚构来源和时间。
- 验证：最终 Release 通过199项 Core、71项 Windows测试，共270项，编译无警告。覆盖无损解析、CRUD、外部冲突、跨实例/正在摘要时手动保存、暂停恢复、重启设置和迟到回复。独立复核发现的重复文本选中错误、退出丢弃草稿及结构性 Markdown问题已修复；复核对所列问题给出 ship。Windows 测试程序集禁用并行，避免跨 STA 窗口的 WPF 共享缓存和焦点竞争。
- WPF 默认/最小尺寸、空记忆、无搜索结果截图位于 `artifacts/memory-panel-qa/`；只用示例记忆与模拟 HTTP，未修改正式记忆或发出真实 API 请求。
- 已生成独立自包含版本 `publish/win-x64-memory-panel/DesktopPet.exe`，配套视频与 FFmpeg 已复制；当前运行的 `publish/win-x64-current` 未替换。
- 文档和 pending 是两个文件。手动保存先持久化清空 pending，再写文档；第二步写入失败时会报告保存失败，但旧待办仍已丢弃，以免删除内容被重新引入。

## 2026-10-10：修复左右行走的位移和解码停顿

- 原来窗口每50 ms计时器跳1–3 DIP，历史实测约62 ms一次，而动画使用独立渲染时钟；延迟还会改变移动速度。改为在 `CompositionTarget.Rendering` 按实际秒数同步推进位移、控制器和视频，重复呈现时间不再推进。
- `WalkMotion` 按当前显示缩放累积物理像素步长，保留小数距离；菜单改为16、24、32、48 DIP/秒，旧的1.0、1.5、2.0、3.0设置保持兼容并近似保留手感。
- 出现动画开始时预解码Idle及六个左右散步片段，完整冻结帧在单个桌宠生命周期内复用；普通和外部动画最多共用两个解码槽。完整片段就绪前不推进其控制器或移动，解决单首帧停住后跳过若干帧的问题；只有实际显示帧改变才重绘。
- 解码失败在重新进入状态时按5秒冷却重试；退出取消排队及运行的解码，迟到的外部动画回调不能覆盖新的动画。
- 左行视频增加与右行一致的独立文件发布设置，确保单文件程序可通过FFmpeg找到素材。
- 素材诊断确认：左右中段视频分别177/215帧，含35/42对相邻重复帧，约24个独立画面/秒；本机完整解码约187–214 ms。程序修复不会生成额外动作帧，素材本身的轻微顿挫仍可能保留。诊断文件位于 `artifacts/walk-qa/`。
- 验证：Debug及Release均通过194项核心测试、68项Windows测试（共262项）；Release构建0警告、0错误。Windows测试按串行运行，避免窗口焦点与计时器测试相互干扰。新增覆盖不同刷新率/缩放/不规则间隔的距离、缓存复用、完整解码等待、迟到结果、并发限制、失败重试及取消。
- Release自包含版本在 `artifacts/walk-smooth-publish/`，已复制全部21个发布文件至 `publish/win-x64-current/`，安装EXE与构建SHA-256一致。
- 真实WPF透明窗口使用独立设置连续完成左/右/左/右四次散步：预加载后没有等待帧或状态不一致，控制器与视频时钟一致；只在中段移动，平均位移间隔约25–26 ms（此前约62 ms）。缓存任务身份不变，每次散步新增FFmpeg子进程均为0。QA无网络调用且正常关闭，结果在 `artifacts/walk-qa/wpf-playback-qa.json`。
- 安装的六段行走素材哈希与源码素材一致，正式新版进程47648正常响应，`Desktop Pet`窗口可见。

## 2026-10-08：对话驱动的人物情绪与回复风格

- 增加平静、开心、低落、生气、害羞、担心六种情绪及强度。由 DeepSeek 根据对话含义和近期上下文判断角色自身的反应，在同一次 JSON 模式请求中返回自然语言回复及情绪元数据，界面和长期记忆只使用回复正文。
- 人物设定继续作为基础；情绪分别调整轻快、低落、克制、含蓄和关心等表达方式。提示区分用户心情、直接对角色的态度和引用/虚构台词，并要求生气时仍保持尊重。
- `EmotionState` 限制新情绪强度最高40，同一情绪每轮最多变化20；空闲每2分钟减少1点，低于15归为平静。打开聊天或发送时计算恢复，新对话保留情绪。
- `ChatSession` 将成功的正文和情绪一起提交；失败、取消或被 Clear 作废的迟到回复不提交情绪。兼容端点返回纯文字时沿用此前情绪；损坏的结构化返回不会把 JSON 元数据展示为正文。
- `EmotionStore` 在成功回复后原子保存 `%LocalAppData%/DesktopPet/emotion.json`。重启保留情绪并计算离开期间的恢复；损坏文件回到平静，保存失败显示提示但不撤回已成功的回复。
- 气泡及完整聊天窗口头部显示共享情绪名称和色点，悬停显示强度。渲染检查覆盖六种情绪、300 DIP窄气泡及完整窗口默认/最小尺寸，图片位于 `artifacts/emotion-qa/`。
- 验证：Debug 与最终 Release 均通过165项核心测试、41项 Windows 测试，共206项，编译无警告。新增测试覆盖单次请求、强度累积、全部情绪、非法元数据、迟到回复、取消、空闲恢复、持久化和两个视图同步。
- 真实 DeepSeek 检查通过表扬、压力倾诉、冒犯、个人赞美、拒绝、引用台词及道歉七种情况，回复与情绪有一致的差异；引用冒犯台词保持平静，道歉使生气从60降为40。测试未更改正式情绪或记忆文档。
- Release 自包含发布已安装到 `publish/win-x64-current/DesktopPet.exe`，安装哈希与构建一致，重启后的进程37808正常响应。更新脚本的退出等待延至25秒，以容纳已有的退出记忆整理时间。

## 2026-10-08：对话结束后自动整理长期记忆

- 根据用户选择，在关闭完整聊天、气泡收起、开始新对话或退出时整理；气泡与完整窗口之间切换不触发整理。
- `ChatMemory` 单独收集本段对话的全部成功轮次，按完整轮次分块请求 DeepSeek 合并摘要。失败或取消的轮次不进入记忆，整理结果不混入聊天消息或最近20轮上下文。
- 长期摘要保存在 `%LocalAppData%/DesktopPet/memory.md`，下一次发送自动读取，重启及新对话保留；完整聊天窗口右上角增加打开文档的图标按钮，并检查默认及最小窗口布局。
- 待整理内容保存在 `memory.md.pending.json`，整理成功后移出待办。网络失败、取消、无效或截断摘要不覆盖已有文档；下次结束对话、保存设置或启动时重试。整理期间发现手动编辑会保留编辑结果，退出最多等待15秒，然后取消未完成请求并保留已落盘待办。
- 摘要为可编辑的 UTF-8 明文；待办文件暂存未整理的成功对话。文件无法写入时只在本次运行中保留尚未落盘的内容。整理会产生额外的 API 请求，README 已同步实际行为。
- 验证：最终 Release 测试145项核心测试、38项 Windows 测试全部通过，共183项，编译无警告。覆盖合并与重启读取、超过20轮的早期内容、失败重试、并发结束、手动编辑、损坏/截断数据、取消及退出。
- 已使用本机已有配置执行真实 DeepSeek 验证，在 `artifacts/memory-qa/test-memory.md` 中保存独立的测试称呼、偏好、计划；新的聊天可从该测试文档回忆称呼与饮茶偏好。测试数据没有写入正式记忆文档。
- Release 自包含发布已安装至 `publish/win-x64-current/DesktopPet.exe`，安装文件哈希与构建一致，重启后进程46992正常响应。正式 `memory.md` 已初始化；已有 AI 设置及桌宠素材继续使用。

## 2026-10-05：聊天气泡改为「柔和陪伴」样式

- 气泡使用透明窗口、暖白圆角面板、轻阴影和指向人物的小尾巴；用户消息淡紫靠右，人物回复留白显示，正文仍可选择复制。
- 顶部改为「我在这里」和带提示的图标按钮；输入区整合发送键，空白时显示占位提示，发送中切换为停止图标。快捷键说明移到输入区提示，状态行只在请求中或需要提示时显示。
- 窗口高度随消息和多行草稿变化，最高520 DIP；长回复使用细滚动条。靠近屏幕右边缘时换到人物左侧，尾巴同步翻转；窗口尺寸和人物位置变化时重新定位。
- 验证：`dotnet test DesktopPet.sln --no-restore --disable-build-servers -m:1`，133项核心测试和33项 Windows 测试通过，共166项；`publish.ps1` 完成 Release 自包含发布至 `publish/win-x64-current/DesktopPet.exe`。
- 本地 WPF 布局检查覆盖默认宽度、300 DIP窄窗口、长回复、多行输入和尾巴翻转；检查图片在 `artifacts/bubble-qa/`。实际窗口内容高度从316 DIP增长到516 DIP，输入区完整可见。

## 2026-10-04: Configurable bubble and full-window chat

- `PetWindow` now owns one shared `ChatRuntime`; `ChatWindow` and `BubbleChatWindow` are presentation views over that runtime.
- AI settings choose the double-click default, bubble message count (3/4/5, default 5), and one of three dismissal rules.
- Right-click and tray menus always expose separate lightweight bubble and full-window chat commands. Switching views preserves the current in-memory session.
- Chat records remain memory-only. Existing encrypted AI settings persistence, cancellation, draft recovery, Enter/Shift+Enter behavior, and API contract remain unchanged.
- Validation: `dotnet test DesktopPet.sln --no-restore` and `dotnet build DesktopPet.sln --no-restore -c Release`.

## 2026-10-03：接入 DeepSeek 纯文字聊天

### 用户需求

- 桌宠接入 DeepSeek API，先做文字聊天；不需要朗读，只用文字回复。

### 实现

- 双击人物、桌宠右键菜单或托盘菜单中的“和她聊天…”打开聊天窗口。Enter 发送，Shift+Enter 换行；支持取消请求、新对话和 AI 设置。
- 使用官方 `https://api.deepseek.com/chat/completions`，默认模型 `deepseek-flash`，关闭思考输出与流式输出，只展示最终文字回答。模型和人物性格可在设置窗口中修改。
- 成功的对话保留最近20轮上下文；请求失败或取消不会提交到上下文，并恢复草稿。关闭聊天窗口会隐藏窗口并取消请求，重新打开仍保留本次运行中的对话；新对话或退出清除上下文，不保存聊天记录到磁盘。
- API 密钥及设置整体通过当前 Windows 用户的 DPAPI 加密，保存到 `%LocalAppData%/DesktopPet/ai-settings.bin`。不在源码、发布包或日志中保存明文密钥。
- 聊天显示时暂停自动散步并唤醒人物，关闭后重新安排散步。程序退出时关闭聊天并取消请求；保留此前右行素材和屏幕位置方向概率的修改。
- 没有语音输出、朗读或麦克风功能。只在用户发送消息时联网。

### 验证

- `dotnet test DesktopPet.sln --no-restore --disable-build-servers -m:1`：123项核心测试与6项 Windows 集成测试通过，共129项，0失败。
- 新测试覆盖鉴权和请求格式、最终回答、常见 API 错误、取消、上下文提交及上限；本机集成测试覆盖加密保存、设置损坏恢复、发送、取消和错误后的草稿恢复。
- 已渲染并检查聊天默认尺寸、最小尺寸和设置窗口布局，检查图片位于 `artifacts/chat-qa/`。
- Release 自包含单文件发布成功。已通过安全重启脚本更新 `publish/win-x64-current/DesktopPet.exe`，新进程43128正常响应，安装后的可执行文件 SHA-256 与已验证构建一致。

### 后续注意

- 尚未提供真实 DeepSeek 密钥，因此只用模拟 HTTP 响应验证交互，没有执行真实云端对话。用户在“AI 设置”保存有效密钥后可发送消息验证。
- 官方接口和模型以 https://api-docs.deepseek.com/ 的当前文档为准；模型名称可手动修改。

## 2026-10-03：根据屏幕位置调整行走方向概率

### 用户需求

- 人物在屏幕左侧时提高向右移动的概率，在屏幕右侧时提高向左移动的概率。

### 实现

- `PetGeometry.PickStrollDirection` 根据当前显示器工作区和人物宽度计算两侧可移动空间，并按空间比例随机选择方向。
- 可移动范围25%位置的向右概率为75%，中间左右各50%，75%位置的向左概率为75%。
- 保留12 DIP的最小移动空间；一侧空间不足时只选择另一侧，两侧都不足时暂不开始行走。
- `PetWindow` 在每次准备行走时使用最新位置和 `Random.Shared.NextDouble()` 选择方向。

### 验证

- 先用旧的固定左向优先规则运行新测试，6项位置概率用例按预期失败；改为按位置选择后，全部110项测试通过。
- 16项新用例覆盖方向分布、屏幕中央、边缘、负坐标显示器、不同宽度、人物超出边界和无移动空间。
- `dotnet build src/DesktopPet/DesktopPet.csproj --no-restore`：通过，0警告、0错误。
- 已完成Release发布，正常退出旧桌宠并更新 `publish/win-x64-current/DesktopPet.exe`；可执行文件哈希与已验证构建一致，新进程正常响应。

## 2026-10-02：替换右行三段素材

### 用户需求

- 使用桌面 `右行1/右行1-1.mov`、`右行2/右行2-1.mov`、`右行3/右行3-1.mov` 替换原右行素材。
- 右行1、右行3原地播放；只有右行2带动人物向右移动。

### 实现

- 原素材完整复制到 `src/DesktopPet/Assets/Video/RightWalk/`，分别命名为 `right-walk-1.mov`、`right-walk-2.mov`、`right-walk-3.mov`。
- 三段均为30 fps，分别42、215、45帧；控制器时长同步为1.4秒、约7.17秒、1.5秒，每段只播放一次。
- 视频目录解析增加 `Assets/Video/RightWalk/`，三段映射到 `TurningRight`、`WalkingRight`、`StandingRight`。
- 项目显式复制右行素材到构建和发布目录，并用 `ExcludeFromSingleFile` 保持视频为独立文件，供 ffmpeg 按路径读取。

### 验证

- 新增三段阶段边界测试；`dotnet test tests/DesktopPet.Core.Tests/DesktopPet.Core.Tests.csproj --no-restore`：94个测试通过。
- `publish.ps1` 成功更新 `publish/win-x64-current/`；三段发布视频与桌面原素材的 SHA-256 完全一致。
- 已检查三段的首帧、中间帧、末帧，人物完整，右行方向及末段转回正面的动作正确。
- 已启动更新后的发布程序，进程路径为 `publish/win-x64-current/DesktopPet.exe`，进程正常响应。

## 2026-10-02：减少动画切换卡顿

### 问题与根因

- 每次状态切换都会重新启动 ffmpeg；普通视频逻辑原先要等整段视频全部解码完，才把新片段交给渲染器。
- 因此上一段动画结束后，下一段首帧不能及时显示，表现为短暂停顿。

### 处理

- 普通视频加载增加首帧回调：首帧解码完成就立即切换显示，剩余帧继续在后台解码。
- 首帧切换时重置该状态的播放时钟，完整帧序列解码完成后只补齐缓存，不再重新等待或重置播放。

### 验证

- `dotnet test tests/DesktopPet.Core.Tests/DesktopPet.Core.Tests.csproj --no-restore`：91 个测试通过。
- `dotnet build src/DesktopPet/DesktopPet.csproj --no-restore`：通过，0 警告。
- `publish.ps1` 成功更新发布包；桌面快捷方式启动检查通过。

## 2026-10-01：修复拖动后人物消失

### 问题与根因

- 拖动结束时原逻辑会把宠物窗口强制移动到显示器工作区底部，用户把人物放在屏幕中间后松开鼠标，会看到人物突然跳走，像是消失。
- 透明窗口的命中测试只返回脸部区域，鼠标按住后移到身体透明区域时可能丢失拖拽捕获。

### 处理

- 拖动结束后保留用户放置的纵向位置，只将窗口限制在当前显示器工作区可见范围内。
- 宠物窗口命中测试覆盖完整窗口，拖动时不会因鼠标经过透明像素丢失捕获。

### 验证

- `dotnet test tests/DesktopPet.Core.Tests/DesktopPet.Core.Tests.csproj --no-restore`：91 个测试通过。
- `dotnet build src/DesktopPet/DesktopPet.csproj --no-restore`：通过，0 警告。
- 发布时首次因旧进程短暂锁定 exe 失败；进程退出后重试成功。
- 桌面快捷方式启动检查通过，运行的是 `publish/win-x64-current/DesktopPet.exe`。

## 2026-10-01：修复鼠标拖拽速度与人物不一致

### 问题与根因

- 拖拽事件通过 `PointToScreen` 得到的是设备像素坐标，但 WPF 的 `Window.Left/Top` 使用 DIP。
- 在 125% 或 150% 缩放下，直接把像素差值加到窗口 DIP 位置，会导致人物相对鼠标移动过快或过慢。

### 处理

- 拖拽更新位置时复用当前 `CompositionTarget.TransformFromDevice`，将鼠标横纵位移分别转换为 DIP 后再更新 `Left/Top`。
- 为 `DipTransform.ToDip` 增加拖拽差值单元测试，覆盖非等比例横纵缩放。

### 验证

- `dotnet test tests/DesktopPet.Core.Tests/DesktopPet.Core.Tests.csproj --no-restore`：91 个测试通过。
- `dotnet build src/DesktopPet/DesktopPet.csproj --no-restore`：通过，0 警告。
- `publish.ps1` 成功更新发布包；从桌面快捷方式启动后进程路径确认仍为 `publish/win-x64-current/DesktopPet.exe`。

## 2026-10-01：walking 单次播放与视频衔接帧处理

### 问题与根因

- `WalkingLeft` 原先按循环状态处理，且左行时长按 `StrollRepeatCount` 乘以中段视频帧数，因此 `left-walk-2.mov` 会重复播放。
- 三段视频在首尾存在素材自身的重复保持帧；状态切换时又要异步解码下一段，直接清空当前画面会产生透明闪帧。

### 处理

- `AnimationTiming.Loops(PetState.WalkingLeft)` 改为 `false`，左行中段只播放一次；保留 `StrollRepeatCount` 属性以兼容已有设置，但不再延长本次视频。
- `VideoClipCatalog` 对边界重复帧做轻量裁剪：左行1保留 29 帧、左行2保留 175 帧、左行3保留 94 帧；`PetController` 的三个相位时长与此同步。
- `PetVisual` 在下一段加载期间保留上一段最后渲染帧，加载完成后从新片段第 0 帧开始，并让首帧完整显示一个渲染 tick，避免空白和跳帧。

### 验证

- `dotnet test tests/DesktopPet.Core.Tests/DesktopPet.Core.Tests.csproj --no-restore`：90 个测试通过。
- `dotnet build src/DesktopPet/DesktopPet.csproj --no-restore`：通过，0 警告。
- `publish.ps1` 成功更新 `publish/win-x64-current`；桌面快捷方式目标仍为该目录。
- 通过桌面快捷方式启动并确认进程路径为 `D:/_projects/DesktopPet/publish/win-x64-current/DesktopPet.exe`，运行检查通过。

## 2026-10-01：修复桌面快捷方式仍使用旧素材

### 问题与根因

- 桌面快捷方式 `C:/Users/29737/OneDrive/Desktop/DesktopPet.lnk` 原本指向 `publish/win-x64/DesktopPet.exe`。
- 该发布目录只有旧的 `walk-*.mov`，没有新左行三段素材；开发目录里的新素材因此不会影响桌面快捷方式启动的程序。
- 旧发布包的可执行文件还被进程占用，无法原地覆盖。

### 处理

- `publish.ps1` 现在把新左行素材复制到发布包的 `Assets/Video/LeftWalk/`。
- `publish.ps1` 现在显式复制 `tools/ffmpeg.exe`，并在 `dotnet publish` 失败时立即报错。
- 为避开旧发布包锁定，发布输出改为 `publish/win-x64-current/`。
- 桌面快捷方式已改指向 `publish/win-x64-current/DesktopPet.exe`，工作目录也同步更新。

### 验证

- 发布脚本成功完成。
- 新发布包包含 `left-walk-1.mov`、`left-walk-2.mov`、`left-walk-3.mov` 和 `ffmpeg.exe`。
- 从新发布路径启动后，进程路径确认是 `publish/win-x64-current/DesktopPet.exe`，进程正常运行。

## 2026-10-01：替换左行素材

### 用户需求

- 使用 `C:/Users/29737/OneDrive/Desktop/左行1/`、`左行2/`、`左行3/` 中的三段素材替换原有向左走素材。
- 左行1和左行3播放时人物固定在屏幕原位置。
- 左行2播放时人物随窗口向左移动。

### 实现

- 素材已复制到 `src/DesktopPet/Assets/Video/LeftWalk/`：
  - `left-walk-1.mov`：30 帧，30 fps，约 1 秒，固定。
  - `left-walk-2.mov`：177 帧，30 fps，约 5.9 秒，移动。
  - `left-walk-3.mov`：95 帧，30 fps，约 3.2 秒，固定。
- `VideoClipCatalog` 将三个视频分别映射到 `TurningLeft`、`WalkingLeft`、`TurningBack`。
- `PetController.IsMoving` 只在 `Walking` 阶段返回 `true`。
- 项目文件会把 `Assets/Video/LeftWalk/*.mov` 复制到构建输出目录。
- 初版切换逻辑曾清空旧帧以避免旧素材残留；后续在“walking 单次播放与视频衔接帧处理”记录中改为保留上一段末帧，避免异步加载造成透明闪帧。

### 验证

- `dotnet build src/DesktopPet/DesktopPet.csproj --no-restore`：通过。
- `dotnet test tests/DesktopPet.Core.Tests/DesktopPet.Core.Tests.csproj --no-build`：88 个测试通过。
- 已启动 `src/DesktopPet/bin/Debug/net8.0-windows/DesktopPet.exe` 做运行检查，进程正常启动。

### 后续注意

- 视频解码依赖 `tools/ffmpeg.exe` 或环境变量 `DESKTOPPET_FFMPEG` 指向的 ffmpeg。
- `*.mov` 默认被 `.gitignore` 忽略；这些素材属于本机运行资源，若需要提交到版本库，必须单独调整忽略规则并确认仓库容量策略。
- 当前工作区可能存在其他未提交改动，继续开发时不要用批量删除或重置命令覆盖它们。

### 附件说明

素材目录内没有额外的说明文档。仓库中的 `videos/README.md` 和 `src/DesktopPet/Assets/Video/README.md` 是项目通用说明，不是覆盖用户请求的操作指令。
