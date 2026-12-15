# Changelog

本文件记录 ExcelFormulaLabs 各版本的变更。

格式基于 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)，版本号遵循 [Semantic Versioning](https://semver.org/lang/zh-CN/)。

> 版本一致性：每个 `v*` git tag 必须在本文档有对应条目（`verify-docs.ps1` 强制检查，见规则 [documentation.md](docs/governance/documentation.md)）。

## [2.5.5](https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.5.4...v2.5.5) (2026-12-15)


### 修复

* **quality:** 消除本轮新增代码的 CodeQL 告警 ([2227f6c](https://github.com/zgrwo/ExcelFormulaLabs/commit/2227f6c47149d43dbed485311b338bc4573e9e52))
* 完成发行前全量审查修复与门禁加固 ([93b1865](https://github.com/zgrwo/ExcelFormulaLabs/commit/93b18656a108de485595ee5528dc6047934c5e76))

## [2.5.4](https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.5.3...v2.5.4) (2026-12-15)


### 修复

* **test:** 修正 Excel 加载卸载 E2E 的路径与清理逻辑 ([c262f48](https://github.com/zgrwo/ExcelFormulaLabs/commit/c262f48f1d1a8cf55089cef7b08adb55a3db2023))

## [2.5.3](https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.5.2...v2.5.3) (2026-12-14)


### 修复

* **ci:** 修复远端验证并按建议补齐属性与模糊测试 ([d533436](https://github.com/zgrwo/ExcelFormulaLabs/commit/d53343675f05e0f81d22a18a7bdf3b24b7bfdd08))
* 落地审查修复并强化验证与发布门禁 ([c19471d](https://github.com/zgrwo/ExcelFormulaLabs/commit/c19471de9da57140bd6e1f93b3d7eaec4e4bdaa5))

## [2.5.2](https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.5.1...v2.5.2) (2026-10-10)


### 修复

* **analytics:** 修正退化输入下的静默错误与未包装异常 ([6cfb03a](https://github.com/zgrwo/ExcelFormulaLabs/commit/6cfb03afd83fd6e45960e0368bc3be8cace152cd))
* **datatoolkit:** 支持 JSON 裸下标路径、修正 SQL 注释剥离与 XPath 结果上限 ([e1b8c59](https://github.com/zgrwo/ExcelFormulaLabs/commit/e1b8c59f601fff462124678c748ffc389baf79b9))
* **scripts:** 补齐门禁盲区并修正校验脚本自身缺陷 ([1d2de59](https://github.com/zgrwo/ExcelFormulaLabs/commit/1d2de59cd8876994e19c1e70d3b8aa48864c5aad))

## [2.5.1](https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.5.0...v2.5.1) (2026-10-07)


### 杂项

* 请求发布 2.5.1 ([e7de065](https://github.com/zgrwo/ExcelFormulaLabs/commit/e7de065cec1e0910f2399083b5e3934dbd9c5b2c))

## [2.5.0](https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.4.2...v2.5.0) (2026-10-07)


### 新功能

* **api-ref:** api-reference 表体由元数据生成 + 门禁强度整改（含一处自测回归修复） ([5275f7b](https://github.com/zgrwo/ExcelFormulaLabs/commit/5275f7b92188ffd150460e105ef1ccef26f3a2ec))
* **fs:** 让'沙箱默认关闭'可见（默认行为不变） ([ab85e61](https://github.com/zgrwo/ExcelFormulaLabs/commit/ab85e6100de9fccdfdc29f06dc8db42e44aaebc4))
* **udf:** UDF 元数据化与源生成（ADR-0011，含 Category 分类） ([a23813c](https://github.com/zgrwo/ExcelFormulaLabs/commit/a23813ca302668f0387218417cdeeedf6eeaae67))


### 修复

* **ci:** 修 CP1252 编码崩溃 + 4 个 .ps1 补 UTF-8 BOM + 加编码门禁；README 补开发流程 ([be8e2d0](https://github.com/zgrwo/ExcelFormulaLabs/commit/be8e2d0f145b3a4ec4c473c8b9e77ff9100067bd))
* **gate:** 按复核结论修复 6 项门禁诚信问题（声称 vs 实际不符） ([55bb505](https://github.com/zgrwo/ExcelFormulaLabs/commit/55bb505189a35f5dc40cd1ec14fc43778a587bd0))
* **pack:** 修复 net48 JSON.* 全部失效——补齐 XLL 打包依赖闭包 + 新增门禁 ([acd94b7](https://github.com/zgrwo/ExcelFormulaLabs/commit/acd94b7f5284ae3f3097e76f135639565d98d484))
* **review:** 2026-10-07 评审缺陷整改（P0 静默错值 6 项 + P1 数值守卫 5 项 + P2 口径收敛） ([2dd639a](https://github.com/zgrwo/ExcelFormulaLabs/commit/2dd639a062688813f64c24d5bde1473c493434ad))
* **udf:** 给 12 个手写 *_ASYNC UDF 补 Category，兑现'240 个函数按模块分类'的声称 ([a0b0d64](https://github.com/zgrwo/ExcelFormulaLabs/commit/a0b0d6430a333454cb2dc3c8ec23b09e640bc064))
* 处置复核结论剩余 5 项（覆盖率余量 / 沙箱判定 / ANOVA 文案 / 脚手架退出码 / SOLVE 死代码） ([6152afa](https://github.com/zgrwo/ExcelFormulaLabs/commit/6152afa027429aed459b850e87b360d25cf17726))

## [2.4.2](https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.4.1...v2.4.2) (2026-09-24)


### 修复

* **ci:** verify-docs 检查 10 豁免 Release PR 待发版版本（消除 tag 前时序性假红） ([0fc992d](https://github.com/zgrwo/ExcelFormulaLabs/commit/0fc992d5165cc098ff403fbdfc9fe3b4a3e1f10c))

## [2.4.1](https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.4.0...v2.4.1) (2026-09-24)


### 修复

* **release:** 发版自动化三缺口处置（文档版本头 / CHANGELOG 内联链接 / gh dispatch 上下文） ([ad05db0](https://github.com/zgrwo/ExcelFormulaLabs/commit/ad05db05622755750deee094b77e9adc99e2b2e1))

## [2.4.0](https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.3.1...v2.4.0) (2026-09-24)


### 新功能

* **docs:** 文档站、示例工作簿与一键安装脚本 ([59bae4f](https://github.com/zgrwo/ExcelFormulaLabs/commit/59bae4ff48633a9fadf08aa86fed732aa01b8e95))
* **samples:** 示例工作簿扩展（SOLVE 质量/方程 + DOE 效应分析） ([331a65e](https://github.com/zgrwo/ExcelFormulaLabs/commit/331a65e2b3e262099086a45e61d6fe886584211e))


### 修复

* **ci:** 8 个 PS1 脚本补 UTF-8 BOM（PS5.1 非中文系统解析失败） ([6ffd069](https://github.com/zgrwo/ExcelFormulaLabs/commit/6ffd06971bf58c7c6662dba12d711d7bd924a9bc))
* **ci:** test_coverage.ps1 补 UTF-8 BOM（PS5.1 非中文系统解析失败） ([13f3036](https://github.com/zgrwo/ExcelFormulaLabs/commit/13f30360308ddb8e19bb38be3b743eb123aeb7e7))
* **crossval:** FS.TEMP 改等价性检查（CI 8.3 短路径字符串比对不稳） ([1805b0f](https://github.com/zgrwo/ExcelFormulaLabs/commit/1805b0f3941efe15fa4567f78c2f668ecc2d2c5f))
* **dt:** DT.WOM 对齐文档契约（当月第几周 1-5） ([a295569](https://github.com/zgrwo/ExcelFormulaLabs/commit/a2955693dcaad18b6d0531ef7c97c7b19b06610b))
* **review:** 2026-09-24 两轮深度审查全量处置（R1-01…15 + F-01…13） ([23a8079](https://github.com/zgrwo/ExcelFormulaLabs/commit/23a8079668a6518fd5e8bcafc8c8bd9478eac162))

## [Unreleased]

<!-- release-please 在下一次 Release PR 中把本版本区间内容归位到新版本条目 -->

### Added（Excel E2E 真机门禁：`scripts/test-xll.ps1` 重写）

- 该脚本此前**不是门禁**：全文 52 行**没有任何 `exit` 语句**（恒返回 0），默认 `-BaseDir`
  指向一个私人目录 `D:\Workspace\...\已编译文件`——在别的机器上目录不存在时 4 个 XLL 全部 SKIP，
  **0 个测试执行却依然绿灯**。它本应是"同类缺陷还能不能再发一次"的唯一拦截点
  （net48 `JSON.*` 失效正是只有真机加载 XLL 才暴露）。
- 退出码三态：`0` 全部通过**且 executed == planned**；`1` 有断言失败；`2` 环境不可用
  （无 Excel / 缺产物 / executed < planned）。**缺产物在启动 Excel 之前就 exit 2** 并列出候选路径，
  "全 SKIP 仍绿灯"的路径已不存在。
- **一个 XLL 一个 Excel 进程**：net48 与 net8.0 变体导出同名函数，同进程注册会互相顶替，
  被顶替的变体等于没测——旧脚本把 4 个 XLL 塞进一个实例，正是假绿的结构性来源。
- 覆盖从每 XLL 1 个函数扩到 **Analytics 25 用例 / 76 断言、DataToolkit 36 用例 / 63 断言**，
  含 10 条错误路径（`#NUM!`/`#VALUE!`/`FALSE`/`-1`）与 **`JSON.QUERY`/`XML.XPATH`/`SQL.QUERY`**
  （本会话失效面）的回归守卫；期望值全部硬编码。
- 实测：默认 4 轮 `1112/1112` 断言通过 exit 0；负向注入（期望值改错）exit 1 并指名到
  `[Analytics-net48] R1 STATS.MEAN @A1`；`-BaseDir` 指向不存在目录 exit 2；跑完无残留 `EXCEL.EXE`。

### Fixed（`DT.UNIXTS` 文档与实现矛盾——P0-4 修复时漏更文档）

- `udf-metadata/DateTimeUdf.json` 的 `doc` 一直写着"按机器本地时区解释日期…跨时区同输入得不同值"，
  而 P0-4 早已把实现改为**墙上时刻语义**（`src/DataToolkit/DateTimeCore.cs` L83-108）：
  序列号无时区语义，直接当 UTC 解释，结果**与机器时区无关**（UTC+8 实测 `DATE(2024,1,1)` → 1704067200
  = `2024-01-01T00:00:00Z`；若按文档的本地时区语义应为 1704038400）。
- 元数据化让这条过时声称的后果放大：`doc` 是 api-reference"说明"列的真源，
  错误描述会被生成器写进"数字唯一信源"。现已改正并 `generate-api` 回写。
- 由真机门禁改造过程发现：新脚本按**实现**硬编码断言，若有人按旧文档"修"实现，门禁会红——
  这是应有的显式信号。

### Changed（2026-10-07 api-reference 由元数据生成 + 门禁强度整改）

- **api-reference.md 的表体改为由元数据生成**（ADR-0011 演进节落地）。元数据新增三个字段：
  `returns`（返回列）、`doc`（中文说明列）、`doc_section`（所属章节）——这三列此前只存在于文档，
  与元数据的 `desc`（英文 Excel 提示语）**240/240 全不相同**，故不能直接由 `desc` 生成，
  否则会把 240 条中文说明替换成英文短提示。改用已验证的"引导抽取 + 往返比对"方法：
  `udfgen.py extract-api`（一次性，带 `--force` 保护）抽入元数据，`generate-api` 渲染，
  `verify-api` 重渲染比对；已并入 `scripts/verify-udfgen.ps1`（一轮跑两项，不短路）。
  16 张表 / 240 个函数，块首尾带 `<!-- BEGIN:generated X -->` 标记；
  **剔除标记行后前后行多重集完全相同**——零文案改动，仅 4 节 17 行因排序规则移位。
  副作用：`verify-docs` 检查 1/2/17 保留（它们是对生成物的**独立对账**，
  能发现"生成器自身有 bug"这类同源校验发现不了的失效）。
- **`pre-commit-check.ps1` 检查 4 关闭作用域盲区**：原先只扫 `*Core.cs`（脚本注释自承
  "已知边界"），实测 `src/` 下 17 个 `*Core.cs` 在扫描范围内、另有 17 个同属 Core/工具层的
  文件完全不在。改为**白名单豁免 + 全量扫描**（豁免 UDF 声明 / `AddIn.cs` / `src/Foundation/**`），
  并在输出中打印扫描范围（`scanned 20/72 files`）。负向注入实测：往 `AnalyticsHelpers.cs`
  加一行 `ExcelDna` 引用——旧检查漏过，新检查 FAIL 并给出 `文件:行号`。
- **`verify-docs.ps1` 区分弱检查**：纯关键词存在性检查（`skill.md 含 MapOver` 之类）标记 `[弱]`，
  汇总单列条数（当前 3 条）。此前它们与"源码计数 == 文档计数"类检查在报告里同等显示 `[PASS]`。
- **`verify-all.ps1` 第 ⑤ 步并入治理脚本自测**（`tests/scripts/run-tests.ps1`）——它原先只在 CI 跑，
  本地"全量验证"不含它，导致"改了某个治理脚本、其自测已挂"能一路绿灯到 CI 才暴露（本次实测发生）。
- **`test_governance_tools.ps1` 无 bash 时改 SKIP 而非崩溃**：该场景调 `validate-commit-msg.sh`
  （POSIX shell），无 bash 的机器在 `$ErrorActionPreference="Stop"` 下把 "command not found"
  升级为终止异常，脚本连汇总行都不打印就 exit 1，看起来像测试失败而实为环境缺失。
  现加 `Skip-Scenario` 单列计数（与 `verify-docs` 的 `Check-Skip` 同语义）。

### Fixed（重写 scaffold-udf.ps1 引入的治理自测回归）

- 上一提交把 `scaffold-udf.ps1` 改为调用 `udfgen.py generate`，但治理自测的临时夹具只复制
  `scripts/` 与 `templates/`、不含 `tools/`，于是 `python tools/udfgen.py` 报 "can't open file"
  → `test_governance_tools.ps1` 失败（CI 会红）。修复：脚手架在 `tools/udfgen.py` 缺失时
  **只告警不失败**（模板落盘是其核心职责，生成是便利步骤）；同时给自测**补一个真正的端到端场景**
  （夹具补齐 `tools/udfgen.py`，断言生成出 `src/<Module>/<Name>Udf.g.cs`），使新流程本身也有回归守卫。
- 恢复被编辑工具误剥的 UTF-8 BOM：`scripts/verify-docs.ps1`、`scripts/pre-commit-check.ps1`
  （PS 5.1 在非 UTF-8 ACP 机器上读无 BOM 的 .ps1 会按 ANSI 解码中文）。`verify-all.ps1`
  与 `verify-pack.ps1` 在 HEAD 本就无 BOM，未动。

### Changed（2026-10-07 覆盖率门禁扩到分支 + async UDF 入口补测试）

- **覆盖率门禁从"只卡行"扩到"行 + 分支"**。实测基线（net8.0 + Include 过滤）：
  Foundation 行 95.80% / 分支 86.56%、Analytics 92.68% / **80.80%**、DataToolkit **87.50%** / 84.85%
  ——Analytics 的分支比宣传的 86 低 5 个点，只卡行会让"补测试刷行数"与真实分支质量脱钩。
  阈值定为 **行 92/86/86、分支 84/76/82**。
  > **修正（2026-10-07 复核，P2-2）**：本条目原写"新阈值留 ≥4 点余量"并把 DataToolkit 基线记作
  > 90.21%/86.04%，两项均与同脚本实测不符——该树实测为 87.50%/84.85%，**行余量仅 1.5 点**，
  > Foundation 分支余量 2.56 点（6 项指标里 4 项 < 4 点）。原因：`SandboxStatus.cs` 当时只有
  > 两个字符串构建器有测试，`TryAppend`/`RotateIfTooLarge` 零命中。补临时目录 I/O 测试后复测：
  > Foundation 95.80/86.56、Analytics 92.79/81.02、DataToolkit 89.34/85.41（最小余量 2.56 点）。
  > **阈值未调整**；"余量"不再表述为固定承诺，以 `scripts/coverage.ps1` 输出为准。
- **阈值收敛为单一实现**：`scripts/coverage.ps1` 成为唯一出处（`ci.yml` 的 coverage job
  改为只调用它）。此前 `ci.yml` 与脚本各硬编码一份 92/86/86 需人工同步，现消除。
  多阈值经 MSBuild 需转义为 `%2C`（`-p:Threshold=92%2C84`），已实测验证 branch 确实强制
  （branch 阈值 99 时构建报 "The total branch coverage is below the specified 99"）。
- **`verify-all.ps1` 新增 `-WithCoverage`**：追加第 7 步覆盖率门禁。默认不跑——它会把三个
  测试工程带插桩重跑（本机 2~4 分钟），而 CI 有独立 coverage job；需要"本地 = CI 同口径"时显式启用。
- **11 个 `*_ASYNC` UDF 入口补直接调用测试**（此前仅 `LINALG.SVD_U_ASYNC` 有）：
  新增 `[Theory]`（12 行 MemberData，逐一双调用全部 async 包装体）+ 非数值入参的
  参数准备路径 FACT。至此 12 个 async 入口的"参数准备 + WrapError 边界"都被真实执行，
  而不再只靠反射式契约测试（后者只查属性/参数名，不执行方法体）。
  Analytics 行覆盖率随之由 90.2% 升到 **92.68%**。

### Changed（2026-10-07 元数据化重构的流程债收尾）

- **脚手架改为生成元数据**（`scripts/scaffold-udf.ps1`）：原先产出**手写** `[ExcelFunction]`
  声明，与 ADR-0011"声明由元数据生成"直接冲突——会把新代码引向已废弃的做法。现改为：
  生成 `{Name}Core.cs` + `udf-metadata/{Name}Udf.json` + `{Name}CoreTests.cs`，随后自动调用
  `udfgen.py generate --only` 产出 `.g.cs`；元数据已存在时拒绝覆盖并提示直接编辑。
  端到端实测：scaffold → 生成 4 个文件 → `dotnet build` 编译通过（探针文件已清理）。
- **模板同步**：删除 `{Name}Udf.cs.template`（手写声明）与 `{Name}CrossVal.py.template`
  （原流程要求"生成后手工合并再删除"，属自相矛盾），新增 `{Name}Udf.json.template`；
  CrossVal 写法（manifest 条目 + `cross_check`/`check` 用法）并入 `templates/README.md`。
- **Skill 更新**：`skills/excel-dna-addins.md` 的"新 UDF 实现清单"与
  `skills/excel-dna-project.md` 的"UDF 声明规范"改为元数据形态（这两个 Skill 是改代码前
  必读项，若不改会把人和 AI 引向手写声明）。
- **文档对齐**：ADR-0011 决策 5 原先声称门禁"接入 `pre-commit` 与 CI"，实际只接了 CI——
  改为明确**不接入 pre-commit**（避免把"提交前红线 6 项"扩成 7 项引发连串文档同步），
  并补登本次遗漏的同步位置（templates / skills）；ADR-0003 的"同步位置"与演进节同步。

### Changed（2026-10-07 UDF 元数据化与源生成：ADR-0011）

- **UDF 声明改为元数据生成**：新增单一真源 `udf-metadata/*.json`（19 份，覆盖全部 240 个函数）
  与生成器 `tools/udfgen.py`；`src/**/<X>Udf.g.cs`（17 份）由元数据生成并入库，
  承接 **228/240** 个函数声明。余 12 个语句体 UDF（`*_ASYNC`）保留手写，其函数名/描述/参数
  仍由同一元数据校验。
- **行为零变更**：抽取阶段对每个候选做 **token 级往返校验**（删除全部空白后逐字符比对），
  228/228 通过——生成物与手写原码 token 等价，等价性由构造保证而非测试推断；
  双 TFM 测试用例数与迁移前完全一致（Foundation 438 / Analytics 972 / DataToolkit 1546）。
- **新增 `Category` 分类**：240 个函数此前全部落在 Excel 插入函数对话框的默认分组，
  现按模块分为 `Statistics` / `Linear Algebra` / `Regression` / `Solve` / `Physical Chemistry` /
  `DOE` / `String` / `Date & Time` / `Regex` / `Array` / `Dictionary & Set` / `JSON & XML` /
  `Pivot` / `SQL` / `File System` / `Range Export`。这是本次唯一的行为**新增**。
- **样板消除**：`Name = "` 与 `Name="` 的写法分裂消失（生成器统一）；UDF 声明的手工维护
  由"改 6–7 处"降为"改元数据 1 处 + 加 1 个 Core 方法"。
- **新门禁** `scripts/verify-udfgen.ps1`（接入 CI redline job）：重生成并比对入库生成物，
  手改生成物或"改元数据忘记重生成"均 FAIL；同时校验手写 UDF 的属性与元数据一致。
- **双树同步**：`AGENTS.md` 与 `project-structure.md` 新增 `tools/`、`udf-metadata/` 与
  17 个 `.g.cs` 登记；`CONTRIBUTING.md` 增加"新增/修改一个 UDF"流程。

### Fixed（net48 打包依赖缺失：`JSON.*`/`XML.*` 在真实 Excel 中全部失效）

- **net48 版 DataToolkit 的 `JSON.*` 全部返回 `#VALUE!`（已修复）**。真机隔离实验：同一公式
  `=JSON.QUERY("{""a"":{""b"":7}}","a.b")` 在修复前 net48 XLL 返回 `#VALUE!`、net8.0 XLL 返回 `7`；
  `JSON.PARSE`/`JSON.VALIDATE`/`JSON.PRETTIFY`/`JSON.TOTABLE` 同族同样失败。
  根因：`DataToolkit-AddIn-net48.dna.tpl` 只登记了 4 个程序集——**ExcelDnaPack 在 net48 下不会
  自动发现 CLR 引用闭包**，未登记的 `System.Text.Json.dll` 及其传递依赖（`System.Memory`、
  `System.Buffers`、`System.Text.Encodings.Web`、`System.Runtime.CompilerServices.Unsafe`、
  `Microsoft.Bcl.AsyncInterfaces`、`System.Threading.Tasks.Extensions`、`System.Numerics.Vectors`）
  只存在于输出目录、不在 XLL 内，运行时抛异常被 `WrapError` 兜成 `#VALUE!`。
- **修复**：net48 模板补登整条依赖闭包（8 个程序集）。真机复测：JSON/XML/SQL 全族 + 其他模块
  共 17 项断言在 net48 与 net8.0 上**各 17/17 通过**。
- **门禁补洞**（`scripts/verify-pack.ps1` 新增第 4 项，随 Release 构建强制）：从模块程序集的
  **传递引用闭包**推导"本应打包"的集合（不依赖模板声明，故能发现"需要却没登记"），
  凡存在于构建输出目录者必须出现在 XLL 内，否则**构建失败**并指名待补的 `<Reference>`。
  已做负向注入验证：移除声明 → 构建报
  `打包依赖缺失…System.Text.Json.dll 未打包进 DataToolkit-AddIn-net48-packed.xll`。
  该检查仅覆盖 net48——net8 走 deps.json 机制（XLL 内无 `ASSEMBLY_LZMA` 资源，名称扫描不适用）。
- **与元数据化重构无关**：未改动任何 `.csproj`/`.dna.tpl`，且 UDF 代码经 token 级往返校验与迁移前等价。
  单元测试在进程内运行（依赖 DLL 齐备）故一直全绿——只有真机加载 XLL 才暴露，
  正是"CI 从不加载 .xll"所掩盖的缺陷类型。

### Fixed（2026-10-07 评审缺陷整改：P0 静默错值 + P1 数值守卫 + P2 口径收敛）

- **P0-1 `LINALG.DET` 尺度归一化缺失（静默错值）**：`det(diag(1e300,1e300,1e-300,1e-300))` 真值为 1，
  旧实现返回 `NaN`（对角逆序返回 `0.0`——结果依赖行列顺序）。改为**逐行尺度归一 + 对数域累积**
  （`det(A) = (Π sᵢ)·det(A′)`），单一行列式归一在动态范围 > 1e308 时仍会下溢失效，故不采用。
  仅当最终真值不可表示时按模块约定 `NaN` 封顶。
- **P0-2 `REGRESS.RIDGE` 的 `df` 语义**：由"参数个数 p"改为**残差自由度 n−p**，与 `REGRESS.OLS`/`WLS`
  统一，并**兑现 user-manual 早已写明的「自由度（n − 变量数）」**（此前两份文档互相矛盾）。
  n ≤ p 时如实给出 ≤ 0。**行为变更**，api-reference 同步。
- **P0-3 `FitOLS/FitWLS(addIntercept:false)` 的 R² 定义**：无截距模型改用**非中心化 TSS = Σy²**
  （statsmodels/R 口径）。实测 `X=[1;2;3], y=[1,2,4]`：0.923469387755102 → **0.9829931972789115**。
  含截距路径不变（仍 0.9642857142857143）。
- **P0-4 `DT.UNIXTS`/`DT.FROMUNIX` 时区依赖（静默不一致）**：旧实现用 `ToUniversalTime()`，
  而输入来自 `DateTime.FromOADate`（Kind=Unspecified）→ .NET 按**本机时区**解释，同一 Excel 序列号
  在不同时区的机器上给出不同 Unix 时间戳（实测 UTC+8 下相差 28800 秒）。改为 **Kind 分派**：
  `Unspecified`（Excel 序列号）按**墙上时刻**；`Utc` 原样；`Local` 尊重其标记正常换算。
  **行为变更**（结果变为时区无关）。修复过程由交叉验证反向抓出一次中间回归——首版一律
  `SpecifyKind(Utc)` 会把 `Local` 的墙上时刻错误重贴标签（manifest 入参 `2024-01-01T00:00:00Z`
  经 Dispatcher 转 Local 后偏移 +8h）；同时 Python 侧 oracle 原本用 `datetime.fromtimestamp`
  （本地时区）**与 C# 共享同一错误假设**，故该缺陷当时对交叉验证不可见——两侧已一并改为
  UTC/墙上时刻口径。
- **P0-5 `SOLVE.INVERSE` 结果依赖请求行位置**：`rng` 建在请求行循环之外并跨行前进，两个**完全相同**的
  请求行给出不同推荐值（实测 3.999999996847408 vs 3.999999997003461），违背 ADR-0007 的确定性承诺。
  改为每请求行独立重建同种子 `rng`。
- **P0-6 省略必选参数显示 `#NUM!`**：`MapOver` 的 `ExcelMissing` 分支返回 `null`，顶层 null 经
  Excel-DNA 封送渲染为 `#NUM!`（"计算结果无定义"），而省略必选参数属**输入错误** → 改为 `#VALUE!`
  （真实 Excel 实测 `=STR.REVERSE()`）。显式 `null`/`DBNull` 仍按"空"透传，既有契约不变。
- **P1-1 `SOLVE` 可达性容差自身溢出**：`|maxOut − minOut|` 在 ±1e308 输出下变 `Inf` → `tol=Inf` →
  `inRange` 恒真 → 状态恒报"可达"。仅在真溢出时封顶，有限跨度场景逐位不变。
- **P1-2 `SolveCore.Median` 溢出**：偶数长度 `0.5*(lo+hi)` 在 ±1e308 下变 `Inf` → 下游抛
  "Optimization failed to evaluate any start point"（误导性根因）。改为复用 `StatsCore.Median`
  （已有凸组合回退），库内中位数口径归一。
- **P1-3 `REGRESS.ANOVA1` 极端量纲误拒**：`LINQ Average` 朴素左折叠在 1e308 量级溢出 → 抛
  "输入过大"，而 ANOVA 的 F/p 对公共缩放不变。改为**公共尺度预归一**后计算：F/p 正确，
  不可表示的 SS/MS 列按约定 `NaN` 封顶（实测 1e200 量级输入 F=8 与 scipy 一致）。
- **P1-4 `STATS.SUM` 补偿求和**：`[1e16, 1, -1e16]` 朴素折叠得 `0.0`（`math.fsum` 与 `PIVOT.SUM`
  的 Neumaier 都得 `1.0`）——同一名义运算库内两套精度标准。主路径改用 Neumaier 补偿求和，
  溢出时仍回退 maxAbs 归一化路径。
- **P1-5 `SOLVE` 目标函数非字典序**：ADR-0007 决策 4 声称 "target-first" 字典序，实现却是加权和
  `1e6·fTarget + 0.02·proximity`；proximity ≤ v ≤ 20，故 fTarget 相对差 < 4e-7 时 proximity 可反超，
  可能丢弃 σ 更小的"可达"点并把状态误报为"不可达"。改为**真字典序选点**（等价集内用 proximity）。
- **P2-4 空/省略判定收敛**：`SolveUdf` 手写的三态判定（漏 `DBNull`）统一走 `InputNormalizer.IsOmitted`；
  新增 `InputNormalizer.IsBlankOrErrorCell` 收敛 `AnalyticsHelpers`（2 处）与 `SqlCore`（1 处）
  各自手写的"跳过空白或错误单元格"判定。
- **P2-2 文档口径校正**：空白单元格作为必选数值参数实测为 `#VALUE!`（api-reference 此前记作 `#NUM!`）；
  元素级函数的"返回类型"列为**数组入参时**的逐元素类型（形状保持：标量入 → 标量出）。

### 实测推翻的两条评审结论（不改代码，避免过度修复）

- **SOLVE 同步 UI 冻结风险不成立**：ADR-0007 的触发条件是 "n=5000 同步基准 >3s"。实测
  （n=5000、3 变量、poly、200 请求行、`max_starts=50` 即文档上限）**358 ms**；auto 模型 1 请求行
  113 ms。远低于阈值，无需异步改造。
- **「236 个函数」非陈旧漂移**：该数字位于 `specification.md` 的**历史演化摘要**与 ADR-0003 的
  决策时点描述中，是准确的历史记录；同理 verify-docs 检查 16 的词表**不应**扩到「N 个函数」，
  否则会对历史文本误报。

## [2.3.1] - 2026-09-16

### Fixed（2026-09-14/15 两轮深度审计 + 发行前全量审查处置：R0/R1/R2/R3 + P3；报告归档 logs/reports/ 不入库）

**数值正确性 / 静默错值**

- **QR/SVD/LU 族极端量纲尺度守卫**：`LINALG.QR/SVD/PINV/COND/RANK/SOLVE/EIGEN`、`Cholesky`、`LU` 统一 maxAbs 预缩放 + 输出非有限 NaN 化（1e155/1e308 输入不再静默错值）；`TTestOneSample`、`SKEW`/`KURT` 非有限触发按 maxAbs 归一化重算；WLS 权重归一化（1e-300/1e308 与单位权重结果一致）
- **回归共线判据改逐列相对容差（`StableColumnNorm`）**：近共线（amp=1e13/1e16）不再误拒、精确共线仍拒绝；`FitExpanded` 常量列改位级判定（0.1 常量列不再整表 `#VALUE!`）、小量纲下溢丢列与 poly 最小样本差一修复（SOL-02/03）；合并池化 CV（`CrossValidateShared`）补非有限守卫；`FactorImportance` 首分支改 `ss>0`，退化输入走归一化回退
- **RANGE 端点吸附容差与 start 解耦**（1.7e9 大 start 不再误吸附、计数容差并入 start 的 ulp 粒度）；`Sum` 溢出回退；ANOVA 表头识别（首行文本列名按表头跳过）

**安全 / 资源预算**

- **SQL 墙钟执行预算**：首行返回前完成计算的失控查询（500³ 交叉连接 / 递归 CTE）按调用级预算中止——net8 `SQLitePCL.raw.sqlite3_progress_handler`（查询线程内每 1000 条 VM 指令检查、返回非 0 中止）、net48 `Progress` 事件 + `ReturnCode=Interrupt`；SQL 注释拆分绕过与文本巨值预算修复（SEC-01/02）
- **`Foundation.RegexBudget` 调用级 deadline**：RegexUdf 9 个入口与 `ARR.FILTER` 病态模式总耗时受控（旧 25s → <8s）；Regex 无名组反向引用恢复（SEC-03）
- **XML/JSON**：深度预扫防栈溢出、DTD 禁止；重复键统一「后者覆盖」（SEC-04/06）；NativeDllStore 内容寻址 + 逐次哈希 + 同目标并发串行化（SEC-05/07/08）；FS EndSession 守卫 / Append 累计上限（SEC-07/08/09）

**契约与错误传播**

- 可选参数 `ExcelEmpty` 统一回退文档默认值（UDF-01）；异步转换入 `WrapError`（UDF-03）；`MapOverMulti` 空输入返回 `ExcelEmpty`（R2-6）；`ToDateTime(char)` 哨兵化、`ToInt32` 超 int 范围显式抛错（R2-7/R2-8）；`ToLong`/int 域与 `Invariant` 文化修复；DICT.VALUES 形状校验（R3-10）

**构建 / 门禁 / 工程**

- **`.dna` 按 TFM 隔离**消除并发内建跨 TFM 污染（Release 构建竞态）；CI 提交信息失败原因进日志 + force-push 基线不可达守卫；dependabot numpy/scipy minor+major ignore（Python 3.12 双重阻断实证：pyDOE2 `imp` 移除 / numpy 2.5 `eigvals` 返回 complex128）
- **SQL 预算追加修复**：net8 看门狗 Timer 回调走线程池，CI 并行测试下调度延迟致 500³ 查询照常返回、门禁空转 → 改查询线程内进度回调（`c3e458f`）
- verify-docs 检查 16 词表与 `.cs` 扫描域扩展、tolerance 放宽白名单与上限（R2-9/R2-11/R2-15）；按审计剥离 review/审查 过程元数据 613 条；测试弱断言收紧与 CrossVal 对照补齐

### 验证

- verify-all 6/6 ALL PASS；双 TFM 2,866 用例 ×2 全绿（Foundation 393 / Analytics 947 / DataToolkit 1,526）；Release 构建 0 警告 0 错误
- CrossVal 432/432（manual 235 / cross 197，真 C# 对照 124/240 = 51.7%）；verify-docs 25 PASS / 0 FAIL / 1 SKIP；pre-commit 6/6
- 8 个 Release `.xll` FileVersion/ProductVersion 实测 = 2.3.1

## [2.3.0] - 2026-09-13

### Added（2026-09-12/13 SOLVE.* 模块 + rate 演进）

- **SOLVE.* 工艺参数反解模块（4 个函数，UDF 总数 236→240）**：`SOLVE.INVERSE`（有界多起点反解：推荐值 / 各输出预测 / 最大偏差σ / 可达状态）、`SOLVE.PREDICT`（前向预测）、`SOLVE.QUALITY`（逐输出候选模型 5 折 / LOO 交叉验证）、`SOLVE.EQUATION`（前向方程 + 单变量线性闭式反解公式）；决策见 ADR-0007
  - 表头前缀角色（`Incoming*/来料*`、`Variable*/可调*/变量*`、`Fixed*/固定*`、`Output*/输出*`、`SharedOutput*/共享输出*`）+ 请求行分类 + 边界表（按序/按名）+ 2000 点可达性采样（相对容差）+ 目标优先多起点坐标旋转模式搜索
  - **rate / rate_poly 速率模型（ADR-0008/0009）**：`Output(t)=Incoming−t·g`；配对来料列与全部时间列约束出 g；多时间列后缀配对（`FixedTimeZ1↔OutputZ1`，唯一时间列全局回落）；`SharedOutput*` 同组池化共享一条 g（池化 CV 在 rate/rate_poly 间选优）
  - 分配前规模上限（历史 5000 行 / 请求 200 / 特征 50 / 可调 20 / 输出 20 / poly 100 项 / max_starts 50 / 单起点 4000 次评估）→ 超限 `#VALUE!`；大尺度标准化溢出回退 + 项不可表示显式报错
  - 文档：ADR-0007/0008/0009、api-reference、user-manual（SOLVE 42 条示例复算）、context 术语表、README 双通道计数
- **验证覆盖**：manifest 146→159 条（SOLVE 13 条真对照，含共享池化 CV 数值锁；夹具覆盖微尺度 / 病态 / 退化输入）；Python 侧独立复算（含 XorShift64 同折复刻）
- **门禁增强**：verify-docs 新增检查 20（`[Fact]`/`[Theory]` 计数声明 ↔ 源码实测）；检查 16 区间链语义（历史区间不再强制等于当前计数，发版新增递增区间）

### Fixed（2026-09-13 两轮深度审查 + 发行前全量审查处置）

- **F1-F12（第一轮）**：大尺度标准化溢出静默丢列 → max 归一化回退 + 不可表示显式报错；auto 下请求时间非法回退 linear/poly（显式 rate 仍报错）；`PredictTable`/`Quality`/`Equation` 补齐规模守卫；共享池化 CV 时间正性守卫；auto 线性候选秩亏按跳过处理；`CrossValidateShared`/`FitSharedRate` 补矩形/有限校验
- **2.1-2.5（第二轮）**：共享 CV 时间正性守卫（QUALITY 与 INVERSE 行为对齐）；spec `[Fact]` 计数 2,562→2,649 回填 + 门禁；auto 秩亏全候选聚合报错；共享池化 CV 硬编码回归锁 + CrossVal 条目
- **R7-1~R7-5（发行前 max-level 全量审查）**：verify-docs 区间链改为按起点升序校验（修复新版本区间位于 CHANGELOG 顶部时被误判 FAIL）；`[Theory]` 纳入计数门禁；ExcelDnaPack 瞬时文件锁（Win32Exception 110）在 verify-all 与 CI Release 构建自动重试 1 次；verify-all 构建后对 4 个模块/TFM 运行 verify-pack（Debug 亦拦截跨 TFM 残留 / 坏产物）；verify-manual 注释陈旧计数清理

### 验证

- verify-all 6 步全绿；双 TFM 测试 2,649 用例 ×2（Foundation 359 / Analytics 847 / DataToolkit 1,443）；CrossVal 418/418（manual-only 234 / cross-validated 184，真 C# 对照 119/240）；覆盖率 Foundation 85.62% / Analytics 89.16% / DataToolkit 89.33%

## [2.2.6] - 2026-09-06

### Fixed（2026-09-06 第五轮发行前审查：P1×1 + P2×12 + P3 批量处置，报告归档 logs/reports/ 不入库）

**数值正确性 / 安全**
- **P1 STR.FMT 负对齐宽度绕过容量守卫**：守卫正则捕获组只匹配正宽度，`=STR.FMT(1,"{0,-9999999}{0,-9999999}…")` 多 spec 叠加可分配 ~1.66GB（32 位 Excel 不可捕获 OOM 崩溃）→ 捕获组改 `-?\d+` 且逗号前允许空白、逐 spec 检查绝对宽度、TryParse 失败（超 long 量级）同样拒绝；5 个边界测试（负宽/空格负宽/负宽+格式/正宽回归/超 long）。运行时探针复现记录见审查报告 R5-01
- **P3 SafeKey 数组键改长度前缀编码**（对齐 PivotCore.MakeCompoundKey）：裸 `|` 连接下字符串元素内嵌 `String:` 字面量可伪造分隔点（`["a","b|String:c"]` 与 `["a|String:b","c"]` 同键）——键空间恢复单射；碰撞回归测试
- **P3 QuantileCapped 非 R7 定义非有限结果封顶 NaN**（原泄漏 ±Inf，违反 D5 输出保洁；R7 保留凸组合回退）
- **P3 DT.AGE* 可选参数语义**：`ToDouble(r)>0` 曾把合法序列号 0（1899-12-30）与文本/区域输入都吞成"默认今天"→ 「未提供」只认 null/ExcelMissing/DBNull/ExcelEmpty，已提供但不可转换 → `#VALUE!`（与必选参数同语义）；3 个回归测试
- **P3 RegressionCore TSS 均值改增量式**：常量 y≈1e308 时 `Sum()/n` 溢出 → 误报 "numerically unstable"，增量均值下正确命中 constant-response 守卫
- **P3 DOE.ANOVA Total 行 tss 补 CapNaN**（N07 约定一致，纵深防御）；InputNormalizer rows*cols 改 long 域乘法 + 显式上限检查

**验证体系可信度**
- **P3 SOLVE_HILBERT6 对照改残差判据（R6-F3，发行后补丁）**：cond(H6)≈1.5e7 病态矩阵直接比对解向量过紧——atol=1e-6 距跨 CPU 内核舍入差（OpenBLAS 按 CPUID 分发 AVX2/AVX-512，同一 numpy 2.4.6 本机与 windows-latest 结果不同）仅 ~1.4 倍余量，首次发行 CI 的 cross-val job 偶发 FAIL（C# 侧逐位一致，纯环境差异）→ 改验残差 ‖A·x−b‖ < 1e-10（实测 2.3e-13，跨 CPU 稳定；病态系统正确解的唯一可检验判据）；manifest tolerance 1e-06→1e-10 被消费
- **P2 CrossVal ndarray 通道 rtol 显式收紧**：`np.allclose` 默认 rtol=1e-5 曾把 manifest 声明的 atol 预算（1e-10）稀释 4~6 个数量级 → `RTOL_ULP=1e-12`（ULP 级松弛保留、1e-5 级静默偏差可抓）；负向注入实测
- **P2 CrossVal 退化输入与覆盖缺口补齐**：manifest 128→146 条——空数组/单元素/±1e308 精确抵消/Hilbert 病态（DET_HILBERT8、SOLVE_HILBERT6）/初等函数 ABS/SQRT/LN/LOG10/EXP/SIGN（check 升级 cross）/ARR.SORTNUM（Numeric 比较器）/PHYCHEM.DENSITY（含除零哨兵标签）/REGRESS.RSQ（非完美拟合数据）/DT.EASTER_2038；LINALG.SVD_VT 由单点烟测升级为逐元素对照（符号对齐）；Dispatcher 补 8 个注册
- **P3 DT.EASTER Python 对照由算法镜像改独立历表金值**（2000/2024/2025/2038 公开历表日期，含最早/最晚锚点）；cross_check_matrix 的 `max(tol, manifest)` 取松死分支改为 N01 收紧语义；UDF 总数由 api-reference.md 动态解析（3 处硬编码 236 消除）；Percentile 跨符号断言容差 1e-290→1e-10

**工具健壮性（自测缺口补齐 = R5-07，新增 tests/scripts/test_governance_tools.ps1 13 场景）**
- **P3 patch-xll-version.ps1 瞬时文件锁重试（R6-F2，发行前补丁）**：EndUpdateResourceW 在 Defender 实时扫描刚写出的 .xll 时偶发 "file in use"（exit 5，亚秒级窗口，重试即过）→ ① `WriteVersionResource` 失败路径句柄泄漏修复（UpdateResourceW 失败 / EndUpdateResourceW(false) 失败均以 discard 模式释放 hUpdate，否则同进程重试因泄漏句柄共享冲突连败）；② 脚本层对 exit 5 做 3 次退避重试（500ms/1s/1.5s，幂等安全：失败时更新未提交、文件保持原状）；③ `-SimulateTransientLock` 测试开关 + 治理自测新增 [4b] 场景（首调模拟 exit 5 → 重试收敛 exit 0，需 Release 构建产物否则 SKIP）
- **P2 scaffold-udf.ps1 在 PS5.1 下必然失败（R5-N1，自测运行时发现）**：三参数 Join-Path（`-AdditionalChildPath`）为 pwsh6+ 专有——4 处全部改嵌套 Join-Path，双宿主兼容
- **P2 patch-xll-version.ps1 "Nothing patched" 分型**：VERSIONINFO 目标键全缺失（模板改名，发版元数据损坏）→ exit 6 阻断；已补丁幂等重跑仍 exit 0
- **P2 run-affected-tests.ps1 路由盲区**：src 文件仅认 4 类命名后缀 + 未跟踪新文件不可见 → 模块级兜底路由 + `git ls-files --others` 补入
- **P2 update_excel_arguments.py "迁移已完成"（全现代签名）不再误报 drift**（区分 `_signatures_seen==0` 的真漂移）
- **P2 validate-commit-msg.sh 计数 locale 固定**：`${#subject}` 在 `LC_ALL=C` 下按字节计数（中文标题误报）→ 显式 `LC_ALL=C.UTF-8`
- **P3 run-tests.ps1 目录扫描 test_*.ps1 + pwsh7/PS5.1 双宿主覆盖**（原硬编码 2 项清单 + 单宿主优选，头注"全部测试脚本"失实）
- **P3 裸 catch 检查跨行盲区**：`catch // 注释` 换行 `{` 为合法 C#——verify-docs 检查 6 与 pre-commit 检查 1 改全文正则（允许 catch 与 `{` 之间行注释），行号由偏移计算；负向注入实测 FAIL→恢复全绿
- **P3 pre-commit 其余**：自校验扫描词边界定位（`cross_check(` 不再误提取）+ 跳过 `#` 注释行；IntelliSense 检查改全文件条件编译状态机（超 10 行 NET48 块/#else 分支不再误判）；hasDivision 不再豁免 `/ 0` 字面零除法；检查 6 签名正则支持 `object[,,]`
- **P3 verify-docs 其余**：bin/obj 排除正则双分隔符化（Linux 正斜杠路径不再失效，12 处）；检查 11 计数扫描 -Recurse 化；AV/FV 支持 4 段版本 + 非 3 段显式 SKIP；检查 19 纳入 api-reference.md 版本头（该文件补 `> 版本：v2.2.5` 头）；检查 9/12/16 扫描域排除 BenchmarkDotNet.Artifacts
- **P3 update_excel_arguments / run-affected / commit-msg / scaffold / patch-xll 全部纳入治理自测**（修复复查闭环）

**CI / 发版链**
- **P2 release.yml nupkg push 空产出断言**：pack 产 0 包时原循环静默 exit 0（与 xll 侧 H1 精确计数同族的假绿）→ push 前断言 ≥1 包
- **P2 dependabot 补 System.Text.Json 全档 ignore**（8.0.5 硬钉与 Sqlite 治理模式对齐，防 bump PR 静默侵蚀）
- **P3 release.yml `cancel-in-progress: false`**（连打两 tag 时前一个发版 run 不再被中途取消）；`softprops/action-gh-release` 由 `@v3` 改 SHA 钉定（efb35369）
- **P3 ci.yml push main 直推提交规范检查**（原仅 PR 触发，直推完全绕过；`github.event.before..SHA` 区间逐提交校验）；`test` job 名 "net8.0"→"all TFMs" 名实相符

**文档**
- **P2 skills 6 步门残留**："5 步任一步失败不可提交"→6 步（a926ad0 同族漏改）；build/README.md 同步 6 步表述
- **P2 user-manual 补 `*_ASYNC` 家族说明节**（12 个异步变体此前零披露，README 单方面自认口径）
- **P3 README/README.en 验证安装步骤补 net8 无 IntelliSense 例外提示**；ai-review-prompt §G2 检查 16 词表表述与实际 `(?:个|项)?` 对齐；pre-commit 豁免名单注释按 9 项现状表述

## [2.2.5] - 2026-09-04

### Fixed（2026-09-04 reaudit：第二轮深度审查 7 项实证问题全部修复，每项带回归守卫）

**数值正确性（静默错误结果）**
- **P0 Ridge 正规方程 → 增广 Thin QR**：`FitRidge` 原构造 X'X 正规方程（`(X'X+λI).Solve`，cond²——P0-1 只改了 OLS 的同族漏改；λ=0 合法时纯退化）→ 对增广矩阵 `[X; √λ·I]` 做 Thin QR（截距不惩罚；λ=0 退化为与 OLS 相同的稳定 QR 路径）。λ 低于数据尺度双精度噪声时 R 对角守卫显式报错而非静默错误系数。回归测试：cond(X)=8.8e6 设计 λ=0 系数锁 1e-6（正规方程误差 2e-3 会被捕获）、完全共线 + λ≈0 显式抛错、共线 + λ 足够正常求解
- **P1 ARR.INDEXOF/CONTAINS 绝对容差 → 纯相对容差**：P1-3 修复激活的绝对 1e-12 容差对小量纲数据假阳性（{1e-16;2e-16;3e-16} 查 3e-16 返回 0；修前假阴性 -1 的镜像面）→ `|a−b| < 1e-12·max(|a|,|b|)` + 精确相等快路径；量纲 <1 数据（ppm/ppb/µA/nm…）退化为精确比较。回归测试锁小量纲三用例

**验证体系可信度**
- **P0 覆盖率宣称口径修正**：README「交叉验证覆盖 224/236」实际含 71% 纯 Python 自校验 → `verify-manual.py` 双通道分报（manual-only / cross-validated）并新增真正与 C# 对照的 UDF 数（CROSS_REFERENCED 推导）；README 措辞改为手册示例复算覆盖 + C# 交叉对照分开表述
- **P1 manifest tolerance 数据流终点打通**：TestManifest.cs → ResultSerializer → 结果 JSON 的 per-test `tolerance` 此前 0 次消费 → `verify-manual.py` cross_check/cross_check_matrix 现取「与调用方 tol 较松者」用于判定，per-test 可单独放宽/收紧

**正确性与可用性**
- **P1 DOE 展开守卫补二维（n·p）**：只守 p（>5000 项）漏 n——k=45、n=200,000 → 1.66 GB Xe 不可捕获 OOM → 加 `n·p ≤ 2e6`（分配前）；该守卫此前无任何回归测试，补 2 条
- **P1 田口 2 水平中间因子段分辨率 III → IV**：L16 6~8、L32 7~16 因子（≤ 2^{k-1} XOR-sum-free 容量）改分配含最高主效应的列集 → 无 ≤3 长定义字（分辨率 ≥IV，主效应不再与 2 阶交互别名）。超出容量（L16 9~15、L32 17~31）受 GF(2) sum-free 上限 8/16 约束数学上只能 III——保持原顺序并注释说明；回归测试锁 L32 16 因子 ≥IV、L8 4 因子保持、L32 31 因子正交性不变
- **P2 STR.FMT 空格式串/异常回退统一 InvariantCulture**：`value?.ToString()`（CurrentCulture）与主路径双文化（de-DE 下同函数 "1234,5" vs "1,234.50"）→ `Convert.ToString(value, InvariantCulture)`；回归测试 de-DE 下空格式串与回退路径

## [2.2.4] - 2026-08-31

### Fixed（2026-08-31 深度审查修复：61 项问题中 52 项实证、4 项部分属实、1 项建议值错误——全部按优先级修复并留回归守卫）

**数值正确性（静默错误结果）**
- **P0-1 OLS 正规方程 → Thin QR**：`X'X.Solve` 把设计矩阵条件数平方（Hilbert 12×8 系数误差 10.86 而 r²=1.000000000000 报表看似完美）→ QR 求解 + R⁻¹ 求标准误（误差降至 3e-11），R 对角线相对秩亏守卫；回归测试锁 Hilbert 10×8
- **P1-5 零方差绝对阈值 6 处 → 精确零/相对判据**：TTEST1/2、ZSCORE、ANOVA1、FACTORIMP、对称判定——ppm/ppb 量纲数据不再误判常量；**并补齐 RegressionCore 3 处 TSS 绝对阈值**（全量审查发现 P1-5 遗漏：1e-9 量纲 y 被误判"常量响应"）
- **P1-4 CorrMatrix**：溢出/NaN 列对角线不再假 1.0（`Inf < 1e-15` 恒 false 复活路径）
- **P1-6 LINALG.RANK 默认容差** 1e-10 → 0（相对，numpy 约定）；文档同步
- **P2-11 Product** 按 |x| 升序防中间溢出；**P2-35 NormFrobenius** 尺度化；**P2-36 RSM** total 守卫提前到分配前

**崩溃与可用性**
- **P0-2 SQL 三重防线**：RECURSIVE 拦截（含诊断消息补全）+ 行数/耗时双上限 + blob 尺寸守卫 + 直接写 object[,] 消除 2× 内存峰值——不可捕获 OOM → Excel 崩溃路径关闭；正式回归测试
- **P1-2 排序 3-way 分区**：全等值 200k 从 152s → 毫秒级（含 argsort）；边界测试（降序/等值/null/文本）
- **P1-7 Taguchi 2 水平主效应列优先** + 交互按阶数降序（L16 五因子 → 分辨率 V）；**P1-8 DOE 展开项数守卫**（5000 项上限）
- **P1-13 Levenshtein 2500 万字符对上限**；**P1-12 日期守卫**（DIM 月份校验/WORKDAYS 倒置负数/long.MinValue）
- **P1-9 .dna 构建**：通配删除恢复（残留自愈，配合 BuildInParallel=false 串行化）——pack 中断残留不再污染下次构建
- **P2-9 Foundation.ExcelEmpty（#NUM!）→ null（空单元格）** 7 处；**P2-10 Neumaier 补偿求和**；**P2-17 MapOverMulti 1×1 广播**（Excel 单元格×列区域）+ Rank≥2 展平 + null 标量广播

**验证体系可信度（交叉验证是项目核心卖点）**
- **P0-3(a) NaN/Inf 标签化**：`{"__nan__":true}`/`{"__inf__":±1}`——C#=+Inf vs Python=NaN 不再互相冒充（ResultSerializer + verify-manual unwrap）
- **P0-3(b) 双通道汇报**：check（manual 249）与 cross_check（C# 对照 112）分别计数，纯 Python 自校验不再混入"已验证"
- **P0-3(c)** manifest tolerance 消费 + summary.error 断言；**P1-16 覆盖数从 api-reference 推导**（实测 224/236 与 README 一致）
- **P0-4 中文计数正则**：`N 个 UDF` 漂移 236→999 不再全绿（负向注入验证）；**P1-14 版本头检查 19**；**P1-15 CHANGELOG 链接行成对断言**；**P1-17 verify-all 补 verify-docs 步骤**；**P1-18 hasHeaders 扩围**

**覆盖补齐（feat）**
- **Dispatcher 补注册 30 方法**（StringCore+10 / DateTimeCore+11 / ArrayCore+8 / LinalgCore LuU+LuP）——cross_check 覆盖 80 → 112；修复 JsonElement 标量未转 CLR（IndexOf/Contains）
- **覆盖数可验证性**：REFERENCED 运行时收集 + _ID2UDF 映射 + api-reference 236 集合前缀匹配（取代人工 section 声明）

**工程质量**
- 回归守卫 30+ 个（Hilbert QR/LU 约定/Taguchi 主效应/COUNT 非数值行/ToLong 2⁶³/de-DE FMT/Product 顺序/锯齿数组等）；删除审计临时件（_AUDIT_Verify 有 bug 已转正）
- CS8604 可空警告清零（双 TFM 构建 0 warning）；CodeQL 45 个 open 警报核实为误报/防御冗余后 dismiss
- 审查报告归档 `logs/reports/`（不入库）；逃逸模式 E1-E6 固化进 `skills/project-experience.md §八`

## [2.2.3] - 2026-08-29

### Fixed（v2.2.2 发布后 CI 事故修复与警告清理，不影响 xll 产物）
- verify-docs 检查 16/18 跨平台路径归一化（Linux 前导 `/` 致失配）→ 先 `-replace '\\','/'` 再 `TrimStart('/')`
- verify-docs 路径规范化 `GetFullPath`（GitHub Actions 8.3 短路径 `RUNNER~1` vs 长名差 3 字符致 Substring 错位）
- release H1 产物断言 pwsh7 兼容（.NET Core `FileInfo.ToString()` 返回全路径，对象比较恒 false）→ 纯字符串名 `-notin`
- Python 依赖上限约束（numpy<2.5 / scipy<1.18 / sklearn<2，新版需 Python≥3.12 与 CI 3.11 冲突）；scikit-learn ≥1.9.0（PR #20）
- **零警告收尾**：CrossValRunner 最后一处 CS8604（`ArrayCore.Fill` 参数可空性）→ 非空断言消除，双 TFM 构建 0 警告 0 错误

### Added（治理）
- `skills/project-experience.md` 经验库（版本臆测/pwsh7 差异/8.3 短路径/数值溢出等高频陷阱 + 证据链）；sync-qoder-skills 改动态发现技能

## [2.2.2] - 2026-08-29

### Security
- **B1（发行阻断）**：DataToolkit 原生 SQLite DLL 提取完整性失效（v2.2.1 引入的 no-op）——`Sha256Equals` 把资源流读到末尾不复位 → 写 0 字节；`File.Move` 无法覆写已存在文件 → 同尺寸篡改 DLL 仍被加载、升级换版本旧 DLL 永不替换。改为 NativeDllStore 内容寻址提取（路径由嵌入字节 SHA-256 派生）+ 每次调用重验盘上哈希 + 原子替换（File.Replace/Move 兼容 net48/net8），无法还原时 fail-safe 跳过加载
- **DOE 因子数上限（第三轮）**：`PlanFull`/`RsmCcd` 在 qty 巨大（如 `=DOE.PLAN(10亿,2,0,1,"FULL")`）时可分配数 GB → 32 位 Excel OOM 崩溃；新增 `MaxFactors=1000` 守卫（全部方法在分配数组前抛错），`qty1+qty2` 求和改 long
- **数值泄漏（第三轮）**：Pivot/GroupBy SUM/AVG 累加溢出 ±Inf 泄漏进输出单元格 → AggResult 返回 NaN；AnovaOneWay 非有限平方和显式抛错；ArrayCore.Sequence 补 ±Inf 守卫；PhyChemCore 水合物系数裸 int 回绕 → 显式溢出抛错
- **红线（第三轮）**：PhyChemCore `Regex.IsMatch` 补 5 秒超时

### Fixed
- **B2（版本漂移）**：`AssemblyVersion`/`FileVersion` 漂移 2.2.0.0（v2.2.1 漏改）→ 与 `<Version>` 同步为 2.2.1.0；verify-docs 新增 AV/FV 一致性门禁（G1）
- **B3（CHANGELOG 归位）**：第二轮内容归位 `[2.2.1]`；本条目替代原 `[Unreleased]`
- **H1**：release 产物收集精确 8 资产断言 + `fail_on_unmatched_files`；verify-pack 跨 TFM 污染检查 warning→error 且覆盖 -64 变体
- **H2**：NuGet push 加 `--no-symbols`（防连带推送 snupkg）；**H3**：verify-docs 最新 tag 语义化版本排序
- **H4**：`STATS.SUMMARY`/`STATS.MODE` 参数名与源码对齐；**H5**：user-manual 193 处标题锚点语法修复
- **H6**：Python 交叉验证依赖固定 `requirements.txt`（numpy/scipy/scikit-learn/pyDOE2），CI 与 CONTRIBUTING 统一引用
- **P2 文档一致性**：spec 测试数 2,290→2,444；project-structure CI 6→7 jobs、测试文件数 10/10/19→13/17/20、补 ADR-0006 与 NativeDllStore.cs 登记；ADR-0003 232→236；README(.en) `.xll` 表 4→8 行、手册验证覆盖声明→224/236；README.en 补统计空白单元格小节、架构图翻译、docs/ 误译修正；CONTRIBUTING 依赖清单补 pyDOE2；手册 `#15-错误参考` 锚点→#16；版本头 2.1.0→2.2.1（specification/user-manual/cross-validation）
- **P2 代码**：ErrorMessages.resx 4 个死键接线（FS_AlreadyInitialized/FS_SessionEnded/FS_PathOutsideSandbox/REGRESS_RankDeficient，消除硬编码消息）
- **P3 门禁**：verify-docs 新增检查 17（[ExcelArgument] ↔ api-reference 参数列自动比对）与检查 18（结构树反向检查：存在→声明）；散文计数扫描扩展为全仓 `*.md`；release tag 触发模式收紧为 semver glob `v[0-9]*.[0-9]*.[0-9]*`（GitHub Actions 过滤为 glob 语义，非正则）；CI setup-dotnet 启用缓存；ci.yml 分支列表对齐 `[main]`
- **工程**：.editorconfig 换行符与 .gitattributes 对齐（LF + *.ps1 CRLF）；.gitignore 补 CLAUDE.md；test-xll.ps1 / test-load-unload.py 文件名与路径参数化更新

### Tests
- NativeDllStore +5（首次提取字节精确、幂等、篡改还原、异尺寸篡改还原、版本升级新路径并存）
- 第三轮 +18（DOE 超因子 8、Pivot/GroupBy 溢出 4、Sequence 4、水合物系数溢出 1、Anova 溢出 1）

## [2.2.1] - 2026-08-29

### Changed
- docs: 新增 .xll 下载解除锁定（Unblock）指引（README 与 GitHub Release 正文均含操作说明）
- README.en：统计函数空白单元格语义与中文版对齐（按哨兵 NaN 传播，非跳过）；补 SyncMacro（Excel-DNA Issue #390）已知限制章节

### Fixed（2026-08-29 发行前 max level 深度审查修复）

- **安全（发行阻断修复）**：DOE 上限守卫绕过——`1L<<indep` 位移掩码（k≥64 回绕）与 cells 未守卫，单公式 `=DOE.PLAN(84,2,0,2,"FRAC")` 可分配 352MB+、`"BB"` 5.5GB → 32 位 Excel OOM 崩溃；新增 MaxCells（runs×factors）上限与位移防回绕、FullFactorialCoded 乘法溢出检测；Pivot/Unpivot/GroupBy 补输出 cell 上限守卫；LinalgCore.Identity 上限 10000→2000（800MB→32MB）
- **架构**：DICT.KEYS/VALUES 列提取下沉 DictSetCore（红线①）；STATS.SQRT/LN/LOG10/EXP、PHYCHEM.DENSITY 内联计算下沉 Core；ConvertValue<int> 统一委托 ToInt32（超 int 范围抛异常而非 clamp）；STR.PADLEFT/PADRIGHT/TRUNCATE 改用 ToInt32
- **数值正确性**：FitWLS 原尺度 SSE/TSS 补 NaN/Inf 守卫；FitOLSCore/FitRidge 的 TSS 改单遍中心化形式（防灾难性抵消）；PhyChemCore 分子式下标超长（>19 位数字）改显式抛错而非静默按 1 解析
- **测试与交叉验证**：verify-manual.py 12 处条件-回退分支区分「runner 缺失（SKIP 兜底）」与「C# 单测报错（FAIL）」——不再吞 C# 错误；STATS.SKEW 改活体 cross_check（原布尔阈值）；STATS.COUNT / ARR.RANGE / ARR.FILL 接入 C#↔Python 活体对照（含 CountNumeric 独立语义实现）；InputNormalizer.ToInt32 补 11 个单测；FS 段机器依赖 notepad.exe→kernel32.dll
- **文档/CI**：6 处「15 项」陈旧计数→16 项；context.md 表头豁免名单同步（8 项）；SECURITY.md 支持版本表补 2.2.x；cross-validation.md 补 DOE 小节（模块加总 232→236 对齐）；release.yml Release 正文 32 位文件表修正；沙箱警告注释诚实化（Trace 仅调试可见，用户警示由 README/SECURITY 承担）

### 计数与门禁（2026-08-29 审查修复延续，详见 git log 994a98f）
- 232→236 全部同步；verify-docs 检查 16（散文计数）；pre-commit check-5 动态化；ARR.FILL/RANGE 下沉；ToInt32；STATS.COUNT 语义；hasHeaders 可选化；DeleteFolderRecursive 迭代化；SQLite SHA-256；DOE 分析 cross_check；CodeQL PR 触发；打包硬错误

### 复审修复（2026-08-29 第二轮，详见 git log 2568bef；归位自原 [Unreleased]）
- verify-manual.py 11 处 elif 分支 f-string 双花括号输出字面量而非实际错误消息——改单花括号（错误诊断恢复）
- DoeCore cells 守卫改除法形式（`total > MaxCells/k` 防 `total×k` 乘法溢出，RsmBb 极端 k 下 edgePoints 逼近 long 溢出）
- PivotCore.GroupBy maxCells 守卫移到数组分配前（原先 `new object[keyNames.Count, nG+1]` 再检查，1M 行 × 100 列 ≈ 800MB 可先 OOM）
- 测试补强：DoeUdfTests +2（84 因子 FRAC / 700 因子 BB → #VALUE!）、PivotCoreTests +1（GroupBy 守卫前置）

## [2.2.0] - 2026-08-26

### Added
- **DOE.* 实验设计与分析模块**（4 个函数，UDF 总数 232→236）：
  - `DOE.PLAN`：生成实验设计矩阵，支持全因子（`full`）、田口正交表（`taguchi`，L4/L8/L9/L12/L16/L18/L27/L32）、2水平 ½ 部分因子（`fractional`）、响应面 CCD（`rsm`，可旋转 α=2^(k/4)）、Box-Behnken（`bb`）
  - `DOE.ANALYZE` / `DOE.ANOVA` / `DOE.PARETO`：效应估计、多因素 ANOVA、Pareto 排序（复用 `RegressionCore.FitOLS`，F=t²、SS=MSE×t²）
  - 与 pyDOE2（fullfact/fracfact/ccdesign/bbdesign）及 scipy 独立实现交叉验证；因子编码 -1/0/+1，自实现 `XorShift64` PRNG 保证双 TFM 随机化序列一致
  - 新增 ADR-0006 记录 DOE 类 UDF 的闭环验证信源

### Changed
- README：补充 SyncMacro 间歇性错误为 Excel-DNA 上游已知问题（[Issue #390](https://github.com/Excel-DNA/ExcelDna/issues/390)）的说明
- ci.yml / release.yml：交叉验证 job 增加 pyDOE2 依赖（DOE 交叉验证所需）
- verify-manual.py：pyDOE2 import 改用 try/except 保护（本地缺依赖时 SKIP 而非崩溃）

## [2.1.1] - 2026-08-22

### Changed（v2.1.0 发布后补全项）
- DataToolkit ExcelDna 1.8.0 → 1.9.0 补全（v2.1.0 发布时遗漏，现与 Analytics 一致）
- Microsoft.Data.Sqlite 8.0.30（适配 SQLitePCLRaw e_sqlite3 2.1.12 嵌入路径）
- coverlet.msbuild 统一 10.0.1（Foundation/DataToolkit 测试项目）

### Fixed
- **P0**：真实 Excel 错误单元格（#VALUE!/#DIV/0!/#N/A 等）此前被静默转换为枚举底层数值（15/7/42）参与计算——现按 L3 哨兵契约在 MapOver 层透传、转换器返回哨兵（发行前深度审查 P0-1）
- STATS.HARMEAN 非正输入返回 NaN（此前 -1,1 → +∞、混合符号 → 无意义值）
- REGRESS.OLS/RIDGE 对数值不稳定输入（平方溢出）显式抛错，不再静默泄漏 NaN/Inf 到 r_squared/sse
- LINALG.SOLVE 奇异矩阵显式抛错（此前静默返回 NaN/±Inf 向量）
- REGRESS.RIDGE 负 lambda 拒绝（文档契约 lambda ≥ 0）
- RANGE.TOCSV 分隔符按文档可选（缺省逗号），不再静默空分隔符拼接
- STR.FORMAT 对齐宽度与格式串长度上限（防 OOM 崩溃）；STR.PADLEFT/PADRIGHT 长度上限 0–100,000
- ARR/FS 排序 null 语义统一为 VBA 顺序（null 最前）
- FS.LS/LSDIR 搜索模式显式拒绝 .. 段（防未打补丁 net48 沙箱逃逸）
- FilterUtils.FilterPasses 空操作符显式抛错；ToDateTime 不再把 bool 当日期
- MapOver 支持 typed array 输入（double[] 等逐元素映射）
- DataToolkit net48 打包：SQLite.Interop.dll fallback 复制改为直接取自 NuGet 包路径（干净 Release 构建不再缺文件）
- patch-xll-version.ps1 重写：正确语言（0x0409）写回 + 多条目偏移重算——XLL 版本信息现可被标准读取器读取

### Added
- 12 个 *_ASYNC UDF 的注册契约测试 + DictToReport 测试（此前零覆盖）
- verify-manual.py：C# 交叉验证缺失引用时 SKIP 计失败（exit 1），不再静默降级
- verify-docs 自测新增 UDF 计数（检查 1）与 csproj 描述计数（检查 11）注入式 FAIL 场景

### Changed
- pre-commit-check.ps1 NaN 门禁扩展至 DataToolkit Core（PivotCore/JsonXmlCore）
- Analytics/DataToolkit 内层 TFM 构建串行化（BuildInParallel=false，消除 .dna 跨 TFM 竞态）
- 测试/基准项目补 EnableWindowsTargeting（修复 CodeQL ubuntu autobuild）
- release.yml 增加版本一致性校验（tag == Directory.Build.props）与 verify-docs 门禁
- ci.yml verify-docs checkout fetch-depth=0（版本一致性检查不再被跳过）；覆盖率门禁按模块隔离（Include 过滤）
- Foundation.Tests/DataToolkit.Tests Microsoft.NET.Test.Sdk 统一 18.9.0
- dependabot 忽略 Microsoft.Data.Sqlite 大/小版本升级（e_sqlite3 嵌入路径耦合）

## [2.1.0] - 2026-08-16

### Changed
- ExcelDna.AddIn / Integration / IntelliSense 升级 1.8.0 → 1.9.0（框架修复，重新打包 .xll）
- 测试栈升级：Microsoft.NET.Test.Sdk 18.9.0 / xunit 2.9.3 / xunit.runner.visualstudio 4.0.0 / FluentAssertions 8.10.0 / coverlet.msbuild 10.0.1 / ClosedXML 0.105.1 / BenchmarkDotNet 0.15.8
- GitHub Actions 升级：checkout v7 / setup-dotnet v6 / setup-python v7 / codeql-action v4 / action-gh-release v3 / stale v11

### Added
- CI 覆盖率门禁（coverlet，Foundation ≥75% / Analytics ≥50% / DataToolkit ≥42% 行覆盖）
- CodeQL 安全扫描（security.yml）、dependabot 依赖自动更新（nuget + github-actions）、stale 僵尸清理
- 结构化 Issue 模板（bug/feature/docs/refactor 四类 yml）

### Fixed
- System.Text.Json 8.0.4 → 8.0.5：**修复 CVE-2024-43485（DoS 漏洞）**（net48 兼容；10.x 不支持 netstandard2.0）
- CI 覆盖率门禁误判：显式 ThresholdStat=total（coverlet 默认 minimum 取最低模块）
- verify-docs 对不入库目录（logs/）的误报豁免
- CI 提交规范检查跳过 dependabot 自动提交

## [2.0.1] - 2026-08-06

### Added
- CI 接入红线检查门禁（pre-commit-check.ps1：裸 catch / 自校验 / IntelliSense 隔离 / Core 零依赖 / NaN 守卫 / hasHeaders 契约）
- Release 流水线补全 net48 测试覆盖；项目级 Skills 体系（skills/ 单一信源 + .qoder 本地镜像）

### Fixed
- Release 流水线 NuGet push 通配符在 pwsh 下不展开的问题
- verify-manual.py 交叉验证路径兼容 Debug/Release 构建，更新 RIDGE fallback 期望值
- 发版前全量审查修复（P1×3 / P2×4 / P3×9 + 三视角复审项）
- net48 构建限定支持项目 + ResultSerializer 补 string[] 序列化

## [2.0.0] - 2026-08-01

### Changed
- 主分支由 master 更名为 main，与 GitHub 保持一致
- LINALG.RANK UDF 描述更新，明确 tolerance 为绝对阈值语义
- README 架构图使用用户面向术语 MapOver 替代内部类名
- 用户手册和规格文档版本号升级至 2.0.0

### Added
- verify-docs.ps1 文档一致性验证脚本（PowerShell 版本，15 项检查）

### Fixed
- verify-docs.sh 中 skill 文件路径引用错误（skills/excel-dna-project/skill.md → skills/excel-dna-project.md）

## [1.0.8] - 2026-07-24

### Added
- SandboxConfig 不可变 record + 一次性初始化，消除 SandboxRoot 竞态
- ExceptionFilters.IsCatchable 集中式异常过滤器（25+ 处统一）
- ErrorMessages.resx + ErrorMsg.Get() 错误消息国际化基础设施
- scaffold-udf.ps1 UDF 代码生成器（4 文件模板展开）
- verify-all.ps1 一键 5 步验证门
- BenchmarkDotNet 性能基线项目（MapOver 基准）
- NuGet GitHub Packages 发布管线（release.yml pack+push）
- IsExternalInit polyfill（net48 record 支持）

### Changed
- 项目迁移至 ExcelAddin函数库/ SSOT 主目录
- DecompCache 审计确认线程安全（lock + double-check + LRU-32）
- 硬编码错误消息替换为 ErrorMsg.Get() 资源引用

## [1.0.7] - 2026-07-23

### Fixed
- 审查修复 17 项：安全竞态（SandboxRoot/DecompCache）+ 防御加固 + 文档一致性
- 审查修复 4 项：裸 catch 红线清零 + ANOVA1 分层设计 + CI Release 测试 + SandboxRoot 竞态
- 审查修复 10 项：Soundex NARA 标准 + 竞态防御 + 哨兵守卫 + 架构下沉

## [1.0.6] - 2026-07-12

### Fixed
- SQLite 原生 DLL 改为嵌入资源，消除外部文件依赖
- 打包验证流程加固
- CrossVal 竞态修复

## [1.0.5] - 2026-07-11

### Fixed
- 审查修复 12 项：正确性 + 安全加固 + 一致性
- CI cross-val job 补充 scikit-learn 依赖

## [1.0.4] - 2026-07-09

### Added
- 新增 XLL PowerShell 测试脚本（test-xll.ps1）

### Fixed
- 审查修复 12 项：安全加固 + 正确性 + 代码可读性 + 测试覆盖扩展
- ToBool 默认值哨兵与 Core 默认值失配 — 新增 ToBool(value, defaultValue) 重载

### Changed
- 调整负载测试轮数

## [1.0.3] - 2026-07-05

### Fixed
- 加固多 TFM Release 构建 — DNA 清理改用通配符消除增量污染
- 审查修复 3 项：FitWLS 原始尺度 R² + ToDateTime >=0 + CI net48
- 审查修复 13 项：QR 宽矩阵 + 代理对 + 安全加固 + CI + 验证脚本

## [1.0.2] - 2026-07-04

### Added
- STATS.CORRMATRIX UDF — 多列 Pearson 相关矩阵
- C#↔Python 交叉验证基础设施（CrossValRunner）
- 闭环验证覆盖扩展到 LINALG 模块

### Fixed
- 审查修复 4 项：CorrelationMatrix rows<2 + 自校验消除 + 文档修正
- 审查修复 6 项：net8.0 IntelliSense 排除 + 自校验 + ToDateTime 整数 + SQL 白名单 + Pivot COUNT 类型
- 审查修复 7 项：GasToSTP 守卫 + CSV 负数 + DecompCache 模板 + hasHeaders 统一
- REGRESS.FACTORIMP 返回值 long[] → double[] 修复 Excel-DNA 封送失败
- 全面代码审查修复 10 项 + 16 项

### Changed
- CorrelationMatrix 性能优化 O(N²×R) → O(N×R+N²)
- PivotCore 聚合验证与累积逻辑去重
- 闭环验证从检查清单升级为强制规则

## [1.0.1] - 2026-07-01

### Fixed
- PivotCore 聚合验证漏洞 + 测试加固 18 项
- 手册数值 14 处错误修正
- REGRESS 三函数添加 addIntercept 参数
- 2 处 Bug 修复 + 5 处文档/测试修正

### Changed
- 文档体系重构：明确分工、消除重复、统一格式
- .xll 文件名区分 TFM 和位数

## [1.0.0] - 2026-06-27

### Added
- 初始版本：220+ UDF，14 个模块
- 双 TFM 支持（net48 + net8.0-windows）
- 三层架构：UDF → Core → Foundation
- 1,299+ 单元测试 + Python 交叉验证
- 哨兵契约 L1-L5 系统化
- IntelliSense 自动补全（net48）
- MIT License

[2.2.2]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.2.1...v2.2.2
[2.2.4]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.2.3...v2.2.4
[2.2.3]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.2.2...v2.2.3
[2.2.5]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.2.4...v2.2.5
[2.3.1]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.3.0...v2.3.1
[2.3.0]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.2.6...v2.3.0
[2.2.6]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.2.5...v2.2.6
[Unreleased]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.3.1...HEAD
[2.2.1]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.2.0...v2.2.1
[2.2.0]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.1.1...v2.2.0
[2.1.1]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.1.0...v2.1.1
[2.1.0]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.0.1...v2.1.0
[2.0.1]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v2.0.0...v2.0.1
[2.0.0]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v1.0.8...v2.0.0
[1.0.8]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v1.0.7...v1.0.8
[1.0.7]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v1.0.6...v1.0.7
[1.0.6]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v1.0.5...v1.0.6
[1.0.5]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v1.0.4...v1.0.5
[1.0.4]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v1.0.3...v1.0.4
[1.0.3]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v1.0.2...v1.0.3
[1.0.2]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v1.0.1...v1.0.2
[1.0.1]: https://github.com/zgrwo/ExcelFormulaLabs/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/zgrwo/ExcelFormulaLabs/releases/tag/v1.0.0
