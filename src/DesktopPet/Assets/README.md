# 桌宠素材目录

本目录只放程序会在运行时读取的素材。旧的 `Assets/Character/*.png` 逐帧文件夹和占位向量/PNG 流程已移除，不再被 csproj 嵌入；历史原因与旧美术尝试见根目录 [HANDOFF.md](../../../HANDOFF.md) 与 [docs/pixel-animation/README.md](../../../docs/pixel-animation/README.md)。

## 当前文件

| 路径 | 是否进发布 | 用途 |
| --- | --- | --- |
| `DesktopPet.ico` | 是，嵌入 EXE 资源 | 应用/任务栏/快捷方式图标；csproj `<ApplicationIcon>` |
| `Pixel/animations.json` | 是，`EmbeddedResource` 逻辑名 `DesktopPet.Pixel.animations.json` | 505像素模式清单：源画布256×256、viewport `(48,0,160,248)`、display 80×124、`idle` 8帧×300ms、全部状态映射idle |
| `Pixel/character.png` | 是，`EmbeddedResource` 逻辑名 `DesktopPet.Pixel.character.png` | 当前8帧横排精灵表 **2048×256 RGBA**，每格256×256；505基础帧经脸颊清理、肤色提亮去黄后+4张256原生预乘Alpha插值帧 |
| `Video/LeftWalk/*.mov` | 发布脚本复制到输出 `Assets/Video/LeftWalk/` | 视频模式左向行走三段（原地转身/行进/收步），本地忽略文件 |
| `Video/RightWalk/*.mov` | 发布脚本复制到输出 `Assets/Video/RightWalk/` | 视频模式右向三段（原地转向/行进/站定），本地忽略文件 |
| `Video/README.md` | 源码文档 | 视频素材查找、分组、发布规则 |

`Pixel/animations.json`、`Pixel/character.png` 是当前像素后端唯一运行时素材；`src/DesktopPet.Core/PixelAnimationManifest.cs` 校验尺寸/矩形/时长/状态映射，`PixelPetVisual.cs` 加载并渲染。具体生成流程、脸颊清理坐标、预览和测试见 [像素动画文档](../../../docs/pixel-animation/README.md)。

## 改素材时

- 像素清单与源帧必须同步测试：当前期望 `canvas=256×256`、8帧、每帧宽高256×256、每帧300ms、显示80×124；WPF实际渲染和清理后的脸颊回归坐标在 `tests/DesktopPet.Windows.Tests/PixelAnimationVisualTests.cs`。替换形象时要同时更新文档断言，不要只换图不改规格。
- 像素资源是 csproj 通配嵌入。替换后先 Release 构建并跑全量测试；若 IDE 仍显示旧画面，清理 `bin/obj` 后重建。发布前先退出运行中的 `DesktopPet.exe`，再运行根目录 `publish.ps1`。
- 视频 `.mov`、`tools/ffmpeg.exe` 与本机 `videos/*.mov` 不提交源码，详见 [Video/README.md](Video/README.md) 和 [videos/README.md](../../../videos/README.md)。只把有再分发权限的素材打进发布包。

## 私密资料

参考照片原图/抠图、`art-source/` 下的原始512母版、AI候选、失败8帧、脸部模板草稿、QA对比和偏好备份被 `.gitignore` 忽略，**不要复制到本目录或发布目录**。本目录及其 `Pixel/` 子目录会进入程序集或发布输出。
