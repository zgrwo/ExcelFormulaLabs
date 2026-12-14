# Governance

ExcelFormulaLabs 目前是**单维护者主导**的早期开源项目。本文件如实记录当前的决策方式、
维护责任与改善方向，避免贡献者对项目治理产生误判。

## 维护者

- 当前维护者、主要作者与发布负责人：`@zgrwo`。
- 维护者负责：代码与文档质量、Issue/PR 分流、CI 与发布基础设施、安全响应、发版与回滚。
- 项目以 MIT License 发布；贡献者保留其贡献的版权，提交即表示同意以 MIT License 授权。

## 决策方式

1. 影响用户可见 UDF 签名、错误语义、架构边界或发布流程的变更，必须先有 Issue 或 ADR。
2. 架构与长期约束记录在 [docs/adr/](docs/adr/adr-template.md)；重大决策需在 PR 中链接对应 ADR。
3. 代码变更以 PR 形式提交，需符合 [CONTRIBUTING.md](CONTRIBUTING.md) 与 [AGENTS.md](AGENTS.md)
   中的质量门禁；不能以"门禁全绿"替代语义正确性审查。
4. 维护者保留最终合并与发版权，但应在 PR 中说明不同意见的处理方式。

## 安全与发布

- 安全问题通过 [SECURITY.md](SECURITY.md) 的私密渠道报告，不在公开 Issue 中披露细节。
- 发版通过 release-please + `release.yml` 自动化；无法自动化的真机 Excel E2E 仍属于发版前检查单。
- 发布资产提供 SHA256SUMS；已配置 `actions/attest` 的 SLSA provenance attestation。
- XLL 代码签名、SBOM 与 NuGet.org 发布属于当前进行中的信任建设项；以仓库内实际工作流与
  [ROADMAP.md](ROADMAP.md) 为准，不以本文件替代实现状态。

## 如何成为维护者

欢迎持续、质量稳定地贡献以下任一方向：

- 修复数值/安全/兼容性缺陷并补充回归测试；
- 改进用户手册、英文文档或可复现的示例；
- 参与代码审查、CI/发布基础设施与安全响应。

表现持续且理解项目约束的贡献者可被邀请为 reviewer 或 co-maintainer；权限提升需维护者明确同意。

## Bus factor 缓解

- 所有关键流程尽量脚本化并进入 CI/文档（构建、验证、发布、审查模板、ADR）；
- 不依赖未入库的本地知识：决策、陷阱与修复经验写入 `docs/` 与 `skills/`；
- 目标是在外部贡献者中培养至少一位 co-maintainer，减少单点维护风险。
