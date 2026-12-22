# 视频模式素材

视频后端用 FFmpeg 把透明 `.mov` 解码成帧缓存，再由 `PetVisual` 绘制到180×210 DIP透明窗口。它不读取旧 `Assets/Character/*.png`；没有“PNG回退”。若当前状态的素材或 FFmpeg 不可用，`PetVisual.SourceLabel` 报“动画源：视频不可用”，该状态没有帧可画；像素后端独立，不依赖此目录或 FFmpeg。

## 文件放哪

- **开发/运行**：本目录的 `LeftWalk/`、`RightWalk/` 是本地工作副本；`VideoAssetResolver` 还会从程序集所在目录逐级向上最多8层查找 `Assets/Video`、其 `LeftWalk`/`RightWalk`、`videos` 等目录。因此从 `bin/...` 或仓库运行时可找到根目录 `videos/*.mov` 和本目录的行走片段。
- **发布**：根 `publish.ps1` 从仓库根的 `videos/` 复制四个顶层运行片段到输出 `Assets/Video/`，再把本目录 `LeftWalk/`、`RightWalk/` 的 `*.mov` 复制到输出对应子目录；若存在仓库根 `tools/ffmpeg.exe`，复制到输出 `Assets/Video/ffmpeg.exe`。
- `.mov` 和 `ffmpeg.exe` 被 `.gitignore` 忽略（体积大/本机素材），源码提交里只有本README；完整可用性由发布目录或本机工作副本保证。缺文件时发布脚本对缺失的顶层片段直接抛错。

## 当前片段（`VideoClipCatalog`）

| 用途 / `PetState` | 文件 | 备注 |
| --- | --- | --- |
| 进入 / 退出外部动画 | `appear.mov` / `disappear.mov` | `PetWindow` 加载与关闭时请求；像素后端忽略片段名直接完成回调 |
| `Idle` | `idle-blink.mov` | 待机呼吸/眨眼源 |
| `Sighing` | `sigh.mov` | 点击叹气回应 |
| `TurningLeft`、`WalkingLeft`、`TurningBack` | `LeftWalk/left-walk-1.mov`、`left-walk-2.mov`、`left-walk-3.mov` | 解码分别跳首帧/限制帧数：`(SkipFrames:1,MaxFrames:29)`、`(1,175)`、`(0,94)`；只有 `WalkingLeft` 行进时平移 |
| `TurningRight`、`WalkingRight`、`StandingRight` | `RightWalk/right-walk-1.mov`、`right-walk-2.mov`、`right-walk-3.mov` | 各按源播放一次；只有 `WalkingRight` 行进时平移 |

`videos/` 还存在一些历史动作源（如 `turn.mov`、`walk-loop.mov`、`stand-right.mov`、`turn-right.mov`、`walk-right.mov`、`walk-start.mov`、`walk-stop.mov`）。它们不参与当前视频模式，`publish.ps1` 会清理输出中的旧顶层片段，不要把它们误认为运行时必需。目录清单与来历见 [根 videos/README.md](../../../../videos/README.md)。

## FFmpeg 查找顺序

`VideoPlayback.VideoAssetResolver.FindFfmpeg()`：

1. 环境变量 `DESKTOPPET_FFMPEG` 指向的现存文件；
2. 从应用目录向上8层，每层按 `ffmpeg.exe`、`Assets/Video/ffmpeg.exe`、`tools/ffmpeg.exe` 查找；
3. 都未找到时返回 `"ffmpeg.exe"`，交给 PATH 解析。

视频素材只在存在的候选路径查找，不自动下载。`tools/ffmpeg.exe` 是本机工作副本的二进制，是否随发布目录再分发需确认其许可条款。换素材后运行 `tests/DesktopPet.Windows.Tests/VideoPlaybackTests.cs` 及全量测试，实看透明通道与脚步基线；不要提交私密源照片。
