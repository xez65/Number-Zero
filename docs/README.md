# 文档与资源分类索引 (`docs/`)

本目录按职责分层存放项目文档、版本发布记录与精简展示素材，避免文档与历史评审日志堆积在根目录或同一层级；大体积玩家安装包与便携压缩包统一托管在 [GitHub Releases](https://github.com/xez65/Number-Zero/releases)，不进入 Git 仓库历史。

## 目录结构

| 目录 / 文件 | 用途说明 |
| --- | --- |
| [architecture/project-context.md](architecture/project-context.md) | 工程上下文、故事正典、核心模块与构建校验入口（`v2.1` 基线） |
| [releases/v2.1.md](releases/v2.1.md) | `v2.1` 双端发布说明、自动化回归验证记录与 SHA-256 校验清单 |
| [assets/](assets/) | 轻量实机展示截图（豁免 Git LFS，供 [index.html](index.html) 展示页直接引用） |
| [narrative/](narrative/) | 主线交互剧本与叙事资产（顶层保留被 `Tools/narrative/*.py` 直接引用的正式源/导出稿与参考目录） |
| `narrative/scripts/` | 确认版大纲、四尾声与组合叙事改稿说明 |
| `narrative/prompts/` | 前端素材需求清单与过场/CG 提示词 |
| `narrative/specs/` | 文本修改规范、Live2D 行为标签与前端美术指南 |
| `narrative/archive/` | 2026-10 剧本审核稿与早期审查记录 |
| [archive/project-history-2026.md](archive/project-history-2026.md) | 2026-10–12 阶段工程编年史归档 |
| [archive/reviews-2026-10/](archive/reviews-2026-10/) | 2026-10 历史阶段评审与工具试用记录归档（19 篇） |
| [index.html](index.html) | 展示页源码（独立 `gh-pages` 分支同步发布） |

## 新增资源归位约定（`v2.1+`）

- **Unity 运行时代码**：`Assets/NeonTeahouse/Runtime/<Domain>/`（生产级界面放 `Runtime/UI/Production/`）
- **Unity 编辑器工具**：`Assets/NeonTeahouse/Editor/`
- **着色器与运行时像素 UI 素材**：`Assets/NeonTeahouse/Resources/UI/`
- **构建与打包脚本**：`Tools/release/`、`Tools/narrative/`
- **版本发布说明与轻量预览图**：`docs/releases/v<版本>.md`、`docs/assets/`
- **大体积成包产物（`.exe` / `.apk` / `.zip`）**：仅上传至 GitHub Releases，禁止提交至 Git
