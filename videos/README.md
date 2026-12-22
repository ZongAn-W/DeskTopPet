# 本地源视频目录

本目录保存视频模式素材的本地工作副本。`.mov` 都被 `.gitignore` 排除（全局 `*.mov` 与 `videos/*.mov`），**不会随源码克隆**；本 README 跟踪。发布时由根目录 [publish.ps1](../publish.ps1) 复制到 `publish/win-x64-current/Assets/Video/`。素材/照片可能有私密性，未经确认不要推送到公开仓库。

## 当前会被发布的片段

下表文件位于本目录，由 `publish.ps1` 白名单复制到输出 `Assets/Video/`（缺失会抛错）：

| 文件 | 大小 | 引用/用途 |
| --- | ---: | --- |
| `appear.mov` | 17,531,704 bytes | 视频后端进入动画（`PetWindow` 启动请求 `appear.mov`） |
| `disappear.mov` | 40,201,177 bytes | 视频后端退出动画（关闭时请求 `disappear.mov` 完成回调） |
| `idle-blink.mov` | 26,011,290 bytes | `PetState.Idle`：待机呼吸/眨眼循环 |
| `sigh.mov` | 27,994,849 bytes | `PetState.Sighing`：点击叹气回应 |

右/左行走六段不在本目录发布，而是由 `publish.ps1` 从 `src/DesktopPet/Assets/Video/LeftWalk` 与 `RightWalk` 复制到输出同名子目录：

| 子目录 | 文件 | `VideoClipCatalog` 对应状态 |
| --- | --- | --- |
| `src/DesktopPet/Assets/Video/LeftWalk/` | `left-walk-1.mov`、`left-walk-2.mov`、`left-walk-3.mov` | `TurningLeft`、`WalkingLeft`、`TurningBack` |
| `src/DesktopPet/Assets/Video/RightWalk/` | `right-walk-1.mov`、`right-walk-2.mov`、`right-walk-3.mov` | `TurningRight`、`WalkingRight`、`StandingRight` |

这些行走 `.mov` 同样被 git 忽略，只存在于本机工作副本/发布目录。各状态跳帧/限帧规则、FFmpeg 查找、透明播放细节见 [Assets/Video/README.md](../src/DesktopPet/Assets/Video/README.md)。

## 本地保留但当前不发布的素材

目录里还留有早期动作实验/旧PNG管线/矢量回退阶段的源片段，例如：

- `turn.mov`、`walk-start.mov`、`walk-loop.mov`、`walk-stop.mov`：更早的转身、起步/循环/收步实验；
- `turn-right.mov`、`walk-right.mov`、`stand-right.mov`：旧右侧动作候选；当前右侧使用 `RightWalk/right-walk-1..3.mov` 三段方案；
- 其它未列入上表的文件。

它们**不是当前运行时的必需文件**。`publish.ps1` 只复制上述白名单并使用 `LeftWalk/RightWalk` 目录；还会从已有发布目录删除旧顶层片段以免交付膨胀。保留这些文件仅供追溯，换成新素材前先核对 `VideoClipCatalog`、`VideoPlaybackTests` 与实际播放。

## 环境依赖与限制

- 视频解码依赖 FFmpeg。本机工作副本的 `tools/ffmpeg.exe` 被git忽略；`publish.ps1` 仅复制 `tools/ffmpeg.exe` 到输出 `Assets/Video/ffmpeg.exe`。也可用 `DESKTOPPET_FFMPEG` 指定可执行文件或让 PATH 提供。再分发前检查FFmpeg许可。
- 视频在播放时由FFmpeg解码成180×210帧缓存，不需要预先提取PNG序列。旧 `Assets/Character/*.png`、旧 `tools/make_photo_pet.py` 生成的帧和旧矢量占位均已退出运行时；`tools/make_photo_pet.py` 只作历史脚本保留。
- 像素模式与这里完全独立：其256×256源帧嵌入EXE。删除/缺少上述视频素材不影响像素待机，只影响视频模式对应动画；`publish.ps1` 仍要求四个顶层片段存在，请保证交付完整。
- 早期动作视频的生成提示词仅作为历史放在 [docs/prompts](../docs/prompts/)；最终采用的剪辑/跳帧以当前代码和测试为准。
