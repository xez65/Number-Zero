# Humanize 全部 agent 技能安装与使用记录

日期为 2026 年 10 月 19 日。本次按用户要求安装 [PolyArch/humanize](https://github.com/PolyArch/humanize)，并对《霓虹茶舍》当前 Unity 工作树进行独立审查。

## 来源与版本

- 上游版本为 **1.16.0**，固定提交为 `4eeb392cd2450c3df99cb898bd6b24839967bbc3`。
- 安装前读取上游 README、Codex／Claude／Kimi 安装说明、技能正文、安装脚本与审查脚本；原始仓库副本位于 `Work/HumanizeReview20261019/humanize-source/`。
- 先用 Codex 自带 `skill-installer` 的 GitHub 下载脚本取得该固定提交的六个技能，再复制上游安装说明要求的运行组件并完成路径替换；使用 `skills 1.7.2` 分发至全部支持的目标。

六个技能为 `humanize`、`humanize-gen-plan`、`humanize-refine-plan`、`humanize-rlcr`、`ask-codex`、`ask-gemini`。`humanize` 中包含 `scripts`、`hooks`、`prompt-template`、`templates`、`config`、`agents` 六组运行组件。技能文件中的运行路径已替换为本机绝对路径。

## 安装范围与核验

本次覆盖安装器登记的 **79 类 agent 目标**：77 类使用用户全局位置，Eve 与 PromptScript 使用当前项目位置。部分客户端共用标准 `.agents/skills`，实际涉及 **57 个技能根目录**。79 个目标乘以六个技能，共完成 **474 项路径与内容核验**，没有缺失项；Eve 的六项由安装器移除不支持的元数据并重排 YAML，已另外验证保留的元数据与完整正文一致。

常用入口如下。

- Codex 等使用的共享位置为 `C:/Users/Administrator/.agents/skills/`。
- Claude Code 使用 `C:/Users/Administrator/.claude/skills/`。
- 当前项目中的 PromptScript 使用 `.agents/skills/`，Eve 使用 `agent/skills/`。
- 所有已安装技能引用本机统一的运行入口 `C:/Users/Administrator/.agents/skills/humanize`，并保留各技能目录中的运行文件副本。

初次按 `--global --all` 安装时，安装器因 Eve 不支持全局安装返回失败；该结果原样保留。随后明确拆为 77 类全局目标与两类项目目标，两次安装均返回成功，再逐项核验真实文件。没有把第一次失败结果当作全部成功。

安装文件可由后续新会话加载；当前审查已显式读取并使用它们。其他 agent 客户端没有在本次逐个启动，未把目录安装核验写成各客户端的运行验收。

安装证据：

- [474 项安装核验及目标路径](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/Work/HumanizeReview20261019/installation-verification.json>)。
- [77 类全局安装结果](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/Work/HumanizeReview20261019/global-agent-install.json>)。
- [两类项目安装结果](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/Work/HumanizeReview20261019/project-agent-install.json>)。
- [安装器目标列表](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/Work/HumanizeReview20261019/agent-targets.json>)。
- [首次全局安装失败原始结果](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/Work/HumanizeReview20261019/all-agent-install.json>)。

## Windows 运行依赖与本机兼容修改

为实际调用上游审查入口，本次补齐以下用户目录依赖，没有修改系统 PATH。

| 依赖 | 版本 | 安装位置 |
| --- | --- | --- |
| Git for Windows Portable | 2.56.0.2，所含 GNU Bash 为 5.3.15 | `C:/Users/Administrator/.local/share/humanize-runtime/git-2.56.0.2/` |
| jq | 1.8.2 | `C:/Users/Administrator/.local/share/humanize-runtime/bin/jq.exe` |

两个安装包均来自各自官方 GitHub 发布，下载后按发布元数据的 SHA-256 校验，通过后才执行提取或复制。下载地址、摘要和实际路径保存在 `dependencies.json`。

本机 Codex CLI 为 `0.163.0-alpha.10.2`。上游 1.16.0 的一次咨询脚本使用 `--full-auto`，该参数在本机 CLI 中已被移除；第一次真实调用以退出码 2 返回此错误。为完成只读审查，安装后的 `ask-codex.sh` 明确改用 `--sandbox=read-only`，并采用 LF 换行。这是已记录的本机兼容修改，未把修改后的文件冒称为上游原样文件。

另添加 `scripts/ask-codex-windows.ps1`，用固定的 Git Bash 与 jq 路径执行上游一次咨询脚本。它从文件读取完整问题，保持问题文本为单个参数；临时继承本机 Codex 已配置的模型，恢复调用前的环境变量，并关闭该入口的沙箱绕过环境开关。凭据与其他配置没有输出。Windows 说明及兼容运行文件已同步至安装目标。

可执行入口为：

```powershell
& 'C:/Users/Administrator/.agents/skills/humanize/scripts/ask-codex-windows.ps1' -InputFile '<审查问题文件的绝对路径>' -ProjectRoot '<项目绝对路径>' -TimeoutSeconds 900
```

上游安装器检查的 `codex_hooks` 开关没有在本机 CLI 功能列表中列出。本次**没有验证或启用自动停止钩子及完整 RLCR 循环**，也没有修改 Codex 全局停止钩子配置。一次咨询的成功不构成自动循环通过验收。

证据包括 `dependencies.json`、`windows-adaptations.json`、`ask-codex-upstream-1.16.0.sh`、`ask-codex-help.txt`、`codex-exec-help.txt`、`codex-features.txt` 及两次上游调用输出，均在本任务 Work 目录。Windows 启动脚本已作语法解析检查，未发现语法错误。

## 本轮实际使用

先依据 Humanize 的独立复核方式，由三名内部审查 agent 分别检查流程与存档、剧情编译、角色与界面。三份原始报告由父任务逐份读取、核查文件与行号，并合并其中重复的分支角色发现。

父任务另外在 Unity 6000.5.8f1 运行七项临时需求断言和 65 项已有检查，结果为 65 通过、七项需求断言失败、零跳过；Python 原有检查两项通过。临时测试随后移出 Assets，保留源码和 XML，并确认清理后的 Unity 编译正常退出。具体发现与验证边界见总审查报告。

补齐依赖和本机兼容修改后，又实际调用 Humanize 的 `scripts/ask-codex.sh`，把审查目标、三份报告和需求断言证据交给另一个 Codex 执行过程只读复核。

- 采用本机已配置的 `gpt-6.1-sol`，推理设置为 `high`。
- 上游脚本退出码为 **0**，运行 **289 秒**，输出与元数据实际落盘。
- 第二次复核确认七项问题成立，保留 **一项 P1、六项 P2**。
- 复核者只读代码和已保存证据，没有再次运行 Unity，也没有修改游戏文件。
- 其意见已用于收窄报告：不把第二日 C 级中合法的乐奈引路段误报；不把构建入口问题归因为本轮新增；不要求回顾直接复制含制作备注的原始 `context`；不把首个断言失败后未执行的后续断言写成已执行。

- [一次咨询的实际问题文件](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/Work/HumanizeReview20261019/humanize-review-question.md>)。
- [Humanize 第二次复核全文](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/Work/HumanizeReview20261019/humanize-final-review.md>)。
- [上游成功运行元数据](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/Work/HumanizeReview20261019/humanize-final-review-metadata.md>)。
- [原始参数不兼容结果](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/Work/HumanizeReview20261019/upstream-review-invocation.txt>)。
- [兼容入口真实调用结果](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/Work/HumanizeReview20261019/upstream-review-compatible-invocation.txt>)。

[总审查报告](<C:/Users/Administrator/My project (2)/.worktrees/neon-teahouse-unity-day1/docs/review/霓虹茶舍_最终预期对照代码与脚本审查_2026-10-19.md>) 列出七项发现、源码位置、复现、修复方向及最终预期对照。

## 后续使用边界

本次已完成技能与运行文件部署，以及 Codex 一次独立审查的实际运行。自动 RLCR 循环、其他五种技能工作流和其他客户端的实际运行未在本次执行。新会话应以安装后的 Windows 说明选择入口，升级时需要复核上游 CLI 参数、路径和本机兼容修改。

本次没有改动 `长安夜话demo`、论文或游戏生产代码，没有清理玩家存档，没有重置既有工作树。内部审查 agent 已完成；它们不是侧边栏聊天，没有可归档的聊天编号。
