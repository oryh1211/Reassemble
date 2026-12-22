# Unity 6 (2D) 独立代码审查清单

审查角色（`Unity Code Reviewer` Subagent）在读取 `git diff` 与相关源文件后，按以下维度逐项核查，并按严重等级输出发现（`Critical` / `High` / `Medium` / `Low`）：

## 1. 需求对齐与范围控制
- 改动是否完整覆盖任务书中的所有验收标准？
- 是否修改了任务范围外的脚本、场景、Prefab 或 `.meta` 文件？
- 是否残留了 `Debug.Log`、临时测试分支、硬编码开关或注释掉的废代码？

## 2. Unity 生命周期与 2D 物理安全
- 刚体速度、施力、物理状态修改是否放在 `FixedUpdate` 而非 `Update`？
- `UnityEngine.Object` 判空是否安全，是否存在已销毁对象引用（MissingReferenceException 风险）或未取消的事件订阅（内存泄漏/重复触发）？
- 动态创建的 `GameObject` / `Material` / `Texture` / `Sprite` 是否有对应清理逻辑（`Destroy` / `Dispose`）？
- 序列化字段（`[SerializeField]` / `public`）重命名是否会破坏现有 Scene（`LinkPlayground.unity`）或 Prefab 的序列化引用？

## 3. 性能与 GC 分配（热路径检查）
- `Update` / `FixedUpdate` / `LateUpdate` / `OnGUI` 中是否引入了不必要的堆分配（LINQ、闭包捕获、`new List/Array`、字符串拼接、`FindFirstObjectByType` / `GetComponent` 反复调用）？
- 物理查询（Raycast / Overlap）是否滥用无缓存数组分配，或缺少合理的 LayerMask？

## 4. 边界条件与回归风险
- 对本项目的特殊状态机是否安全：完整体 / 横切（上下半身）/ 纵切（左右半身）/ 断肢投掷与回收 / 角色重置（`R`）/ 切换关卡？
- `.cs` 新增或删除时，对应 `.cs.meta` 是否同步正确处理？

## 5. 输出格式要求
- **审查结论**：`PASS` 或 `CHANGES_REQUESTED`
- **问题列表**：每条包含 `[等级] 文件:行号 — 问题描述与修复建议`
- **验证覆盖评价**：指出已跑测试是否足够覆盖改动点，若缺失关键测试明确指出。
