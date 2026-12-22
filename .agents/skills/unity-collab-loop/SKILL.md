---
name: unity-collab-loop
description: >-
  Orchestrates the end-to-end Antigravity (Gemini) + Codex + Unity MCP + Git
  development loop for the Link_Unity6 project: design & task breakdown (Gemini),
  coding/bugfix/optimization (Codex), Editor/Scene inspection & playmode verification
  (Unity MCP), independent code review (subagent), and gated Git commits.
  Use this skill for feature development, bug fixes, refactoring, or performance
  optimization in Link_Unity6.
---

# Unity 多 Agent 协同开发闭环（Antigravity + Gemini + Codex + Unity MCP + Git）

本技能将单次开发/修复/优化任务标准化为 6 个阶段，确保每次改动都可追踪、可回滚、经过 Unity 实机验证与独立审查。

> **路径约定**：本项目 Git 仓库根目录为 `Link_Unity6`。若当前工作目录在父目录（`五体投地`），所有相对路径均以 `Link_Unity6/` 为根；Git 可执行文件若未在沙箱 PATH 中，使用 `E:\Git\Git\cmd\git.exe`。

---

## 阶段 1 · Git 基线与分支隔离
1. 检查仓库状态：`git -C Link_Unity6 status --short`。
2. 若工作区存在未提交改动，先向用户确认是否暂存或先提交，避免把历史改动与本次任务混在一起。
3. 从当前稳定分支切出任务分支：
   - 新功能：`git -C Link_Unity6 checkout -b feat/<short-name>`
   - 修 Bug：`git -C Link_Unity6 checkout -b fix/<short-name>`
   - 性能优化：`git -C Link_Unity6 checkout -b perf/<short-name>`

---

## 阶段 2 · Gemini 方案设计与任务拆解（主控执行）
1. 阅读相关 C# 脚本，若 Unity Editor 已打开，通过 **Unity MCP** 读取当前 Scene 层级（`Assets/Scenes/LinkPlayground.unity`）与组件配置。
2. 明确以下内容并写入临时任务书 `Link_Unity6/.agent-tmp/task-brief.md`（UTF-8）：
   - **任务目标**：一句话明确要解决什么问题。
   - **背景与相关文件**：列出需修改/参考的精确文件路径。
   - **方案设计与约束**：关键数据结构、物理/生命周期约定、禁止修改范围。
   - **验收标准**：必须通过的编译与回归测试项。
3. 复杂需求或有设计歧义时，先向用户确认方案再派发 Codex。

---

## 阶段 3 · 派发 Codex 执行编码 / 修复 / 优化
调用本技能内置脚本（自动定位 Windows 桌面版最新版 `codex.exe`，支持 UTF-8 多行提示词）：

```powershell
powershell -ExecutionPolicy Bypass -File "Link_Unity6\.agents\skills\unity-collab-loop\scripts\run-codex.ps1" `
  -ProjectPath "Link_Unity6" `
  -Sandbox workspace-write `
  -PromptFile "Link_Unity6\.agent-tmp\task-brief.md" `
  -OutputFile "Link_Unity6\.agent-tmp\codex-last.md"
```

- 读取 `Link_Unity6\.agent-tmp\codex-last.md` 与 `git -C Link_Unity6 diff --stat`，确认 Codex 的改动范围符合任务书。
- 若需在**同一 Codex 会话上下文**继续补充修改或修复报错，把新反馈写入 `Link_Unity6\.agent-tmp\codex-feedback.md`，使用 `-ResumeLast` 续派：

```powershell
powershell -ExecutionPolicy Bypass -File "Link_Unity6\.agents\skills\unity-collab-loop\scripts\run-codex.ps1" `
  -ProjectPath "Link_Unity6" `
  -ResumeLast `
  -PromptFile "Link_Unity6\.agent-tmp\codex-feedback.md" `
  -OutputFile "Link_Unity6\.agent-tmp\codex-last.md"
```

---

## 阶段 4 · Unity MCP 编译与游戏测试验证
先检查 Unity MCP 工具是否已连上运行中的 Unity Editor（如未打开，请提示用户用 Unity `6000.3.10f1` 打开 `Link_Unity6`，不要跳过验证直接宣称通过）。

连通后按顺序验证（详细命令参见 `using-unity` 中的 `unity-pipeline` 技能）：
1. **触发重编译**：等待编译与域重载完成。
2. **Console 零报错检查**：确认 `compilationFailed == false` 且 `consoleErrors == 0`。
3. **按改动范围执行项目内置回归测试**（Play Mode 下通过 Unity MCP / `script eval` 调用菜单或静态入口）：
   - 角色视觉 / 动画 / 头部：`Tools/Link/Check Head Size` → 校验 `Link head PASS 16/16`
   - 序章与合体引导：`Tools/Link/Check Prologue` → 校验 `LINK PROLOGUE PASS 5/5 -> 1`
   - 关卡 / 机关 / 物理 / 移动：`Tools/Link/Run Eight Stages` → 校验 `LINK PASS 8/8`（或 `Tools/Link/Run Campaign`）
   - 若有界面/视觉表现改动，截取 Game View 截图核查渲染结果。
4. **失败回环**：若编译失败或任一测试不通过，提取完整错误日志写入 `Link_Unity6\.agent-tmp\codex-feedback.md`，用 `-ResumeLast` 退回给 Codex 修复，然后重跑本阶段（最多连续迭代 3 轮；超过 3 轮仍未通过则暂停并向用户汇报）。

---

## 阶段 5 · Gemini 独立代码审查（Subagent）
1. 导出当前完整改动：`git -C Link_Unity6 diff`（以及新增文件列表）。
2. 调用 `invoke_subagent`（`TypeName: "research"`，`Role: "Unity Code Reviewer"`），把任务目标、diff 路径、测试结果与 [review-checklist.md](./references/review-checklist.md) 交给独立审查 Subagent，要求只输出 **Critical / High / Medium / Low** 级别问题和结论（`PASS` 或 `CHANGES_REQUESTED`）。
3. 若存在 **Critical / High** 问题，写入 `codex-feedback.md` 派给 Codex（`-ResumeLast`）修复，并重新执行阶段 4。

---

## 阶段 6 · Git 提交与交付总结
1. 确认 `.agent-tmp/` 未被追踪（已被 `.gitignore` 忽略），确认无残留调试代码和多余 `.meta` 污染。
2. 审核 `git -C Link_Unity6 status` 与 `git -C Link_Unity6 diff --stat`。
3. 按约定提交：
   ```powershell
   git -C Link_Unity6 add -A
   git -C Link_Unity6 commit -m "<type>(<scope>): <concise summary>"
   ```
4. 向用户汇报：
   - 改动文件摘要与所在分支 / Commit Hash
   - Unity 编译与回归测试结果
   - 独立 Code Review 结论
   - 询问是否合并回 `main` 分支
