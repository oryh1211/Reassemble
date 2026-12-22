---
description: Antigravity 主控 + Gemini + Codex + Unity MCP + Git 协同开发规范（Link_Unity6）
---

# Link_Unity6 多 Agent 协同开发规范

本工程使用 **Unity 6 (`6000.3.10f1`)**、2D 物理与内置渲染管线，核心协作架构如下：

```text
Antigravity（主控 Agent / Gemini）
  ├── Gemini 职责：方案设计、任务拆解、独立代码审查（Subagent）
  ├── Codex  职责：代码开发、Bug 修复、性能优化（通过 run-codex.ps1 派发）
  └── Unity MCP  ：Unity Editor 控制、Scene 读取、重编译与游戏测试验证
        │
        ▼
    Git 仓库（Link_Unity6 / main） → 测试验证门禁 → 提交
```

## 1. 角色边界与分工
1. **Antigravity 主控（Gemini）**：
   - 负责理解需求、查看 Scene 与代码结构、制定方案并拆解为可执行子任务。
   - 对非微小的代码开发、Bug 修复和性能优化任务，优先使用技能 `unity-collab-loop` 派发给 **Codex** 执行。
   - 严禁“自己写完直接宣称通过”：代码改动后必须经过 **Unity MCP 验证** 与 **独立只读 Subagent 代码审查**。
2. **Codex（执行开发）**：
   - 通过 `.agents/skills/unity-collab-loop/scripts/run-codex.ps1` 调用 Windows 桌面版内置 `codex.exe`。
   - 严格只修改任务包指定的范围，不改动无关场景或资源，不留临时调试日志。
3. **Unity MCP / Unity Pipeline**：
   - 用于读取/操作 Scene 与组件、触发脚本重编译、读取 Console 报错、运行 Play Mode 回归测试及截图核验。
   - 若涉及 Unity 专有知识或操作，优先遵循内置 `using-unity` 技能体系（`unity-pipeline` / `unity-cli`）。

## 2. 项目关键路径与内置回归测试
- **主场景**：`Assets/Scenes/LinkPlayground.unity`
- **脚本结构**：
  - `Assets/Scripts/Player/`：角色移动、切体、绳索、输入、瞄准、流程与音效
  - `Assets/Scripts/Level/`：关卡机关、战役目录、教学、序章与关卡工坊
  - `Assets/Scripts/Visuals/`：图集动画、分屏相机、HUD/菜单与材质表现
  - `Assets/Editor/`：编辑器工具与自动化回归检查
- **内置回归检查入口（Play Mode 下触发）**：
  - `Tools/Link/Check Head Size` → 期望日志 `Link head PASS 16/16`
  - `Tools/Link/Check Prologue` → 期望日志 `LINK PROLOGUE PASS 5/5 -> 1`
  - `Tools/Link/Run Eight Stages` → 期望日志 `LINK PASS 8/8`
  - `Tools/Link/Run Campaign` → 完整战役路由检查
  - 批处理无头入口：`LinkBatchCheck.Run`

## 3. Git 与质量门禁
1. **仓库根目录**：`Link_Unity6`（默认主分支 `main`）。
2. **改前建安全点**：开始新功能或修 Bug 前，确认 `git status` 干净，并切出独立任务分支（`feat/<name>`、`fix/<name>`、`perf/<name>`）。
3. **禁止提交垃圾与临时产物**：`Library/`、`Temp/`、`Logs/`、`UserSettings/`、`Assets/_Recovery/`、`AgentScripts/`、`Screenshots/`、`.agent-tmp/` 均不入库。
4. **提交门禁**：
   - Unity 编译成功且 Console 错误数为 `0`。
   - 与改动相关的内置回归测试/验证已通过（若 Unity Editor 未打开，须明确告知用户并暂停提交）。
   - 独立代码审查无未解决的阻塞项（Critical / High）。
5. **不越权推送**：仅做本地 `git commit`，除非用户明确要求，否则不执行 `git push` 或破坏性 `git reset --hard`。
