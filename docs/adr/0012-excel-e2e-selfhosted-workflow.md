# ADR-0012: Excel COM E2E 采用 opt-in self-hosted 工作流

**日期**: 2026-12-15
**状态**: 已接受（替代 [ADR-0010](0010-excel-com-e2e-scheduling.md)）
**关系**: 真机 Excel 端到端验证；P0 改善项

## 上下文

ADR-0010 在 2026-09-23 基于"无 Office 托管 runner + self-hosted 运维成本未知"决定把 Excel COM
E2E 留作发版前手工步骤。2026-12-15 的全方位评估把"真机 Excel E2E 未进入自动化"列为 P0 缺口：
单测、CrossVal、打包检查均在进程内运行，曾出现 5 个 JSON UDF 只在真实 Excel 中报错、
而所有进程内门禁全绿的事故（`scripts/test-xll.ps1` 文件头记录）。

## 决策

新增 `.github/workflows/excel-e2e.yml`，仅以 **`workflow_dispatch`** 触发，仅在
`[self-hosted, windows, excel]` runner 上执行，且 job 只接受 `main` 或 `v*` tag 引用（不响应 PR/fork）。
工作流执行：

1. Release 构建；
2. `scripts/test-xll.ps1 -Configuration Release -Rounds <input>`（真实 Excel 加载 4 个 XLL 并逐条断言）；
3. 将 64 位 Release XLL 暂存为 `test-load-unload.py` 所需布局并执行加载/卸载场景。

## 约束与安全

- runner 必须预装桌面版 64 位 Excel、Office 已激活、支持交互式桌面会话；服务会话无 GUI 不能运行。
- 该 runner 是**专用、非共享**的：两个脚本会结束本机全部 `EXCEL.EXE`，不得执行 PR/fork 代码。
- 工作流权限仅 `contents: read`，不暴露部署密钥；不设置 schedule，避免无 runner 时周期性排队。
- 若没有该类 runner，工作流不会被调用，发版检查单中的手工 E2E 仍须执行。

## 影响

- 正面：真机 Excel 加载/断言/加载卸载回归可由维护者一键触发；填补进程内门禁看不到的宿主缺陷。
- 负面：需要常驻 Windows + Office 的基础设施并承担补丁/授权维护；未配置 runner 时仍依赖手工。
- ADR-0010 的其余结论（不把 Excel 放入 GitHub-hosted runner、发版检查单保留手工步骤）仍有效。

## 演进

- **2026-12-15**：初版；由 P0 真机 E2E 改善项驱动，替代 ADR-0010 的"暂不纳入 CI"决策。
