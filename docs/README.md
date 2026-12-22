# 文档索引

本目录记录桌宠的设计与使用说明。文档按“当前有效 / 历史存档”区分；如果细节冲突，以源码和最新 `HANDOFF.md` 记录为准。

## 当前有效

| 文档 | 读它了解什么 |
| --- | --- |
| [../README.md](../README.md) | 项目总览：当前两种动画模式、功能、快速开始、发布步骤、目录结构、本地数据位置、测试范围、已知限制 |
| [architecture.md](architecture.md) | 运行架构：Core/WPF 分层、状态机、两个渲染后端、切换与定位、聊天/记忆/情绪数据流及不变量 |
| [pixel-animation/README.md](pixel-animation/README.md) | 当前505像素试验版的唯一规格：256源帧/视口/80×124显示、8帧×300ms、脸颊清理、清单字段、WPF渲染与测试、调参和后续扩展步骤 |
| [pixel-animation/pixel-master-brief.md](pixel-animation/pixel-master-brief.md) | 母版美术决策：512/256实际规格、衣装/色彩/像素密度特征、seed505选择、被否决的候选与脸部尝试 |
| [pixel-animation/idle-505-preview.gif](pixel-animation/idle-505-preview.gif) | 当前清理后的8帧待机循环预览（显示观感的4×最近邻放大模拟，300ms/帧；不是运行时原始256源） |
| [../HANDOFF.md](../HANDOFF.md) | 按时间倒序的工作日志：每次改动的实现、验证、发布EXE的SHA-256/PID、偏好备份位置、踩坑与已知限制。新增工作后在最上方追加 |

## 历史存档（可能描述已不存在的实现）

这些文件保留用于追溯当时的决策与提示词，**不代表当前运行时**。当前代码已移除旧 Pillow 占位像素图和已抽取的 `Assets/Character/*.png` 序列帧；不要再按旧提示或旧文档生成/提交那些路径。

| 目录/文档 | 历史内容 |
| --- | --- |
| [superpowers/specs](superpowers/specs/) | 2026-09-30 初版桌宠设计规格（早期PNG/照片抠图阶段） |
| [superpowers/plans](superpowers/plans/) | 初版实现、DeepSeek聊天与聊天展示模式的实施计划 |
| [prompts](prompts/) | 生成早期动作视频素材的迭代提示词（中英文），属于视频管线历史 |
| [archive/pixel-master-brief-v1-90x105.md](archive/pixel-master-brief-v1-90x105.md) | 最初的90×105逻辑画布/24色像素母版提案原文，已被512母版方案取代 |
| [../videos/README.md](../videos/README.md) | 源视频工作目录说明；已按当前发布脚本更新，包含有效素材和旧素材区分 |
| [../src/DesktopPet/Assets/README.md](../src/DesktopPet/Assets/README.md) | 当前嵌入资源/本地视频素材入口说明（旧 Character PNG 表已删除） |
| [../src/DesktopPet/Assets/Video/README.md](../src/DesktopPet/Assets/Video/README.md) | 视频模式素材、查找顺序、发布复制规则 |
| `art-source/`（不在仓库） | 原始母版、参考照片衍生图、PixelLab候选/失败尝试、脸部模板草稿、QA对比与偏好备份。仅本机开发资料，永不发布 |

## 文档维护约定

1. 改行为或素材：更新相关当前文档，并在 `HANDOFF.md` 顶部追加日期、实现、验证、发布/回滚信息。
2. 改像素清单或素材：同步 `pixel-animation/README.md` 的规格、预览GIF、清单校验和测试断言；旧的失败候选只在美术brief/HANDOFF中保留结论与位置。
3. README只写稳定事实；具体某天用了哪个PID/哈希/备份文件名放HANDOFF，避免把临时状态写成长期契约。
4. 本目录的相对链接在移动文档时要同步更新；`art-source/`被git忽略，不应作为README中的必需链接。
