---
name: project-experience
description: 项目经验库 — 从 v2.0.0 至今全部 commit/审查/CI 事故提炼的高频陷阱与铁律。修改代码、写测试、改门禁、发版前先查本表（版本臆测、pwsh7 差异、8.3 短路径、原生 DLL 提取、数值溢出等）。Use when fixing bugs, adding gates, bumping dependencies, or preparing releases.
---

# SKILL.md — 项目经验库

> 从 v2.0.0 至今（66+ commits、4 轮 max level 深度审查、多起 CI 事故）凝练。
> **单一信源**：AGENTS.md 的「历史经验」表只留摘要，详细根因与证据链在本文件。
> 每条格式：**现象 → 根因 → 正确做法 → 证据**。

---

## 一、版本与依赖（最高频踩坑域）

### D1 版本下限臆测（CI 事故 #1，2026-08-29）
- **现象**：`requirements.txt` 写 `pyDOE2>=1.9`，CrossVal CI 依赖解析失败。
- **根因**：凭记忆写版本；PyPI 最新仅 **1.3.0**（可用 1.0.2→1.3.0）。
- **铁律**：任何依赖版本下限必须 `pip index versions <pkg>` 实测；新增/修改依赖后必须 `pip install --dry-run -r requirements.txt`。
- **证据**：`fix(ci): pyDOE2 版本下限修正`。

### D2 CI Python 版本兼容边界
- **现象**：dependabot 自动开 numpy 2.5.2 / scipy 1.18.1 PR，CI 失败。
- **根因**：numpy≥2.5 / scipy≥1.18 要求 Python≥3.12，CI 用 3.11。
- **铁律**：CI Python 版本是硬约束；依赖下限/上限必须 `pip index versions` + `pip install --dry-run` 实测，dependabot 的 minor/major PR 必须结合 CI Python 解析结果审核。
- **证据**：`fix(deps): Python 依赖上限约束`；PR #20-22。
- **2026-12-15 解决**：CI Python 升至 3.12，`pyDOE2` 换为 `pyDOE3`（3.12 可导入），numpy 2.5 的 `eigvals` 改 `eigvalsh`，DOE 设计改两侧行排序后对照（pyDOE3 行序不同但无序集合等价）；移除 numpy/scipy 的 dependabot ignore。验证：3.12 venv + numpy 2.5.5/scipy 1.17.1/sklearn 1.10.0/pyDOE3 1.6.2 下 `verify-manual.py` 全绿。

### D3 ExcelDna 升级铁律
- **1.8→1.9**：含 CVE-2024-43485 修复，升级必须做 net48 兼容回归。
- **IntelliSense**：net8.0 禁止安装（Excel-DNA Issue #343，8 次反复尝试教训）；仅 net48 `#if NET48` 启用。
- **证据**：`chore(deps): bump ExcelDna packages from 1.8.0 to 1.9.0`。

### D4 NuGet 版本耦合
- **Microsoft.Data.Sqlite ↔ SQLitePCLRaw**：e_sqlite3.dll 嵌入路径与 bundle 版本耦合，大版本升级需人工适配 → dependabot ignore semver-major/minor。
- **System.Text.Json**：10.x 不支持 netstandard2.0（net48 不可用）→ 停在 8.0.5（CVE-2024-43485 修复版）。
- **证据**：`fix(security): System.Text.Json 8.0.4→8.0.5`；dependabot.yml ignore 规则。

### D5 依赖升级破坏 API
- **FluentAssertions 8.10**：移除 `MatchRegex`/`OrEqualTo` 旧 API，升级后测试编译失败 → 升级依赖必须全量 `dotnet test`。
- **证据**：`chore(deps): FluentAssertions 升级 8.10.0`。

---

## 二、CI 与门禁（"本地通过 ≠ CI 通过"）

### C1 8.3 短路径破坏字符串前缀（CI 事故 #4）
- **现象**：test_verify_docs 场景 A 在 CI 全 FAIL，undeclared 路径是 `ure/src/...`。
- **根因**：GitHub Actions `$env:TEMP = C:\Users\RUNNER~1\...`（8.3 短名），`Get-ChildItem` 返回长名 `runneradmin`——长度差 3，`Substring($RepoRoot.Length)` 错位；本地路径无短名所以从未暴露。
- **铁律**：任何 `Substring(路径前缀长度)` 切片前，必须 `[IO.Path]::GetFullPath($RepoRoot)` 规范化（GetFullPath 会展开 8.3 短名）。
- **证据**：`fix(ci): verify-docs 路径规范化（GetFullPath 展开 8.3 短名）`。

### C2 pwsh7 vs PS5.1 行为差异（CI 事故 #3）
- **现象**：H1 产物断言在 CI 报「缺少 8 个产物」，但文件明明存在。
- **根因**：`$_.Name -eq $_`（字符串 vs FileInfo 对象比较）——.NET Framework 的 `FileInfo.ToString()` 返回**文件名**（PS 5.1 碰巧成立），.NET Core 返回**全路径**（pwsh 7 恒 false）。
- **铁律**：集合成员判断用纯字符串比较（`$_ -notin @($xlls | ForEach-Object { $_.Name })`），**绝不依赖对象隐式字符串化**；本地验证必须考虑 pwsh 7 语义。
- **证据**：`fix(ci): H1 产物断言 pwsh7 兼容`。

### C3 跨平台路径分隔符（CI 事故 #2）
- **现象**：verify-docs 检查 16/18 在 Linux（pwsh）全失配。
- **根因**：`TrimStart('\')` 只去反斜杠；Linux 路径前导 `/` 未被处理，豁免比较 `"docs\cross-validation.md"` 与 `"docs/cross-validation.md"` 不相等。
- **铁律**：路径相对化先 `-replace '\\','/'` 再 `TrimStart('/')`；文档/豁免比较一律用正斜杠形式；排除正则用 `'/(\.git|bin|obj|logs)/'`（归一化后匹配）。
- **证据**：`fix(ci): verify-docs 跨平台路径归一化`。

### C4 门禁代码必须执行测试（含负向）
- **现象**：H1 资产断言、检查 17/18 首次在 CI 执行即暴露 bug——本地"看起来对"。
- **铁律**：新门禁/检查必须：① 正向全绿；② **负向注入漂移 → FAIL 指名**（如改 STATS.MEAN 参数名、新增 FakeProbe.cs、README 注入错误计数如 999）；③ 加入 `tests/scripts/test_verify_docs.ps1` 场景防回归。
- **证据**：release-audit-2026-08-29/30；场景 B-G。

### C5 既有门禁教训
- **NuGet push**：`artifacts/nupkg/*.nupkg` 通配符在 pwsh 下不展开 → 用 `Get-ChildItem` 管道；加 `--no-symbols`（snupkg 存在）。
- **覆盖率门禁**：coverlet 默认 minimum 阈值误判 → 显式 `ThresholdStat=total`。
- **版本一致性校验**：必须在 pack-release job（build-test 里 `GITHUB_OUTPUT` 为空）；tag==`<Version>`==AV/FV 三值一致（verify-docs G1 检查）。
- **release tag 触发**：GitHub Actions 过滤是 **glob 语义非正则**——`+` 不可作量词，用 `v[0-9]*.[0-9]*.[0-9]*`。
- **证据**：`ci: 修复 Release 流水线 NuGet push 通配符`；`fix(ci): 版本一致性校验移至 pack-release job`。

---

## 三、安全与架构红线

### S1 原生 DLL 提取（B1：v2.2.1 失效 → v2.2.2 修复）
- **现象**：v2.2.1 的 SHA-256 完整性加固是空转——`Sha256Equals` 把资源流读到末尾**不复位** → 写 0 字节；`File.Move` 无法覆写已存在文件 → 同尺寸篡改 DLL 仍被加载、升级换版本永不替换。
- **正确做法**（NativeDllStore）：内容寻址（目标路径由嵌入字节 SHA-256 派生）+ **每次调用重验**盘上哈希 + `File.Replace`/`File.Move` 原子替换（双 TFM）+ 失败 fail-safe 跳过加载（外层 catch-all + ExceptionFilters）。
- **残余**：校验与 LoadLibrary 间 TOCTOU 窗口（本地攻击者威胁模型内接受，已文档化）。
- **证据**：`fix(review): 2.2.2 发行前深度审查修复实施`。

### S2 防错三原则（红线，零容忍）
- 静默传播阻断：显式守卫 NaN/Inf/null/default!，WrapError 不兜底。
- 防御完整性：ValidatePath / Regex 超时 / SQL 参数化覆盖所有方法。
- 异常过滤器：`catch when` 排除 OOM/StackOverflow/AccessViolation（`grep -rn "catch\s*{" src/` 必须为空）。
- Core 层零 Excel 依赖（`grep -rn "ExcelDna.Integration" src/*/*Core.cs` 必须为空）。

### S3 CodeQL 抑制注释
- codeql-action v4 下抑制注释**不生效**（实测）→ quality 警报走 GitHub dismiss 流程，不写无效注释。
- **证据**：`revert: 移除无效的 CodeQL 抑制注释`。

---

## 四、数值正确性（高频修复模式）

| 模式 | 出现次数 | 根因与正确做法 |
|---|---|---|
| NaN/Inf 守卫缺失 | 10+ | 除法/累加/平方/序列未考虑退化输入；除法路径必须守卫 |
| 累加溢出泄漏 | 4 | Pivot/GroupBy 的 SUM/AVG 累加溢出 ±Inf 直接进输出单元格 → AggResult 对非有限值返回 NaN |
| 平方溢出绕过守卫 | 1 | AnovaOneWay `Abs(Inf)<1e-15` 恒 false → 补非有限平方和显式抛错 |
| int 回绕 | 3 | `qty1+qty2` 求和、水合物系数逐位累积 → 改 long / 显式溢出抛错 |
| 灾难性抵消 | 2 | TSS 两遍减法 → 单遍中心化形式 |
| OOM 守卫 | 3 | DOE 因子数（MaxFactors=1000）、LINALG.IDENTITY（2000）、cells 上限（MaxCells=1e6）——**在分配数组前**检查，除法形式防乘法溢出 |
| 序列退化 | 1 | ArrayCore.Sequence 补 ±Inf 守卫；`(int)d` 对 d≥2³¹ 回绕 → 显式检查 |
| **绝对阈值误判小量纲**（2026-08-31 深度审查 P1-5，6 处） | 6 | `va < 1e-15`/`sd < 1e-12`/`Abs(ssW) < 1e-15`/`1e-8` 绝对对称阈——ppm/ppb/nm 量纲数据方差天然 < 1e-15 → 常量分支/误报。**判据必须与数据同尺度**：常量判据用精确零（`va == 0`），对称判据用相对（`> 1e-8 * scale`） |
| **正规方程条件数平方**（2026-08-31 深度审查 P0-1） | 1 | `X'X.Solve`/`X'X.Inverse` 把 cond(X) 平方——cond>1e8 时 r²≈1 但系数全错（静默）。**回归求解必须 QR/SVD**，标准误由 R⁻¹ 求 |
| **NaN 比较恒 false 的复活路径**（2026-08-31 深度审查 P1-4） | 1 | `sd < 1e-15` 对 sd=Inf/NaN 恒 false → 假 1.0 对角线。修了一个分支（rows<2）不修 NaN/Inf 路径 = 同类缺陷复活。**守卫必须同时覆盖 NaN/Inf/溢出三路径** |
| **2⁶³ 边界守卫漏洞**（2026-08-31 深度审查 P2-8） | 1 | `rd > long.MaxValue` 比较时 long.MaxValue 转 double = 2⁶³，`2⁶³ > 2⁶³` 恒 false → 守卫绕过 → (long) 得 long.MinValue。**边界守卫用 2⁶³ 字面量严格比较** |
| **排序全等值 O(n²)**（2026-08-31 深度审查 P1-2） | 1 | Lomuto 分区全等值输入每次只推进 1 个元素（20 万 = 152 秒）。**3-way（Dutch flag）分区跳过等值段** |
| **顺序依赖溢出**（2026-08-31 深度审查 P2-11） | 1 | `Product(1e300,1e300,1e-300)` 朴素左折叠 → Inf→NaN（真值 1e300）。2026-12-15 复查 F-1：升序/两端交替**单累加器**仍会在 8 因子混合量纲下进入次正规或归零——`Product` 现改为尾数/二进制指数分离累计；测试须覆盖最小/最大因子交替的 8 因子用例 |
| **同族修复遗漏**（2026-12-15 复查 F-2/F-3） | 1 | D-4 只给 `FitOLSCore` 加 y 归一化；`FitWLS` 重算 TSS/SSE、`FitRidge` 无归一化仍把 1e-200/1e300 量纲判成常量/不稳定，且回缩 SSE 下溢仍返回 0。**修复必须按调用族逐一枚举**（OLS/WLS/Ridge/异步/SOLVE）并测非完美拟合的 SSE |

- **哨兵契约（L1-L5）**：不可转换值返回类型零值哨兵不抛异常；double→NaN，其余未知类型 throw。
- **测试**：每个数值修复必须保留复现测试（回归守卫）。

---

## 五、文档 SSOT 与计数

- **数字唯一信源**：`docs/specification/api-reference.md`（240 UDF），一切计数从此推导。
- **散文计数**：verify-docs 检查 16 全仓扫描 `*.md` 的 `N UDF`（仅豁免 CHANGELOG 历史表述）——曾 232 陈旧漂移全绿通过；cross-validation 模块级豁免及 Total 检查已随 docs/cross-validation.md 归档 logs/reports/ 移除（2026-09-05）。
- **CHANGELOG 声称必须反映现实**（防幻觉铁律）：3 次发现「声称未兑现」（.editorconfig 对齐、脚本参数化、门禁 17/18）——写完条目对照 diff 逐条核实。
- **版本头同步**：specification / user-manual（含日期行）；docs/cross-validation.md 归档后不再参与版本头校验。
- **参数一致性**：api-reference 参数列 ↔ `[ExcelArgument(Name=...)]` 自动比对（检查 17，剥离 `[可选]` 标记）。

---

## 六、发版流程检查清单（按序执行）

1. `src/Directory.Build.props`：`<Version>` + AV/FV **三值同步** bump（G1 强制）。
2. CHANGELOG：`## [X.Y.Z] - 日期`（无占位符）+ 版本链接行。
3. verify-docs 全绿**除**「Version == latest tag」（预期，tag 未建）。
4. 提交 → 打 tag → push main + tag（release.yml 的 tag==Version 校验拦截不一致）。
5. Release 工作流：Build/Test → Verify Docs → CrossVal → Pack & Release（8 资产 H1 断言、--no-symbols、fail_on_unmatched_files）。
6. 发版后确认：GitHub Release 资产 8 个、NuGet Foundation 包推送、CHANGELOG 与 tag 一致。
7. **CI 事故复盘**：若 release 失败，查工作流 job 日志定位（CI 是唯一真实环境）。
8. **release-please 反递归**（2026-09-23 接入）：GITHUB_TOKEN 创建的 tag/Release **不触发** `push`/`release` 事件（GitHub 防递归规则）→ release-please.yml 在 `release_created` 后用 `gh workflow run release.yml --ref <tag>` 显式 dispatch（`workflow_dispatch` 是官方豁免事件，不构成递归）；dispatch 需 workflow 权限含 `actions: write`。仓库须启用 Settings → Actions → "Allow GitHub Actions to create and approve pull requests"（已启用）。
9. **版本锚点三处一致**：`version.txt`（release-please 版本文件）== `Directory.Build.props <Version>` == 最新 tag；AV/FV 已改为 `$(Version).0` 派生（消除手工三值同步），verify-docs 检查 10/10b 强制。

---

## 七、治理流程

- **max level 深度审查**：P0（发行阻塞）/P1（高危）/P2（应修复）/P3（门禁增强）分级；实证复现 + 负向测试 + 逐条声称对账；报告归档 `logs/release/release-audit-*.md`——**审查报告一律不入库**（logs/ 在 .gitignore），文档与代码层面的可复现结论（如逃逸模式 E1-E6）才提炼进 skill/AGENTS。
- **修复验证闭环**：复现测试 FAILS → 修复 → PASSES + 无回归 → **保留复现测试**。
- **审计"fix 是否带测试"不能只看单 commit diff**：修复与回归测试常分属相邻 commit
  （如 `c3e458f` 的预算测试在 `454760f`、`b61f468` 的并发测试在 `c45e5bb`）。须用
  `git log -S "<测试名>" -- <测试文件>` 交叉核对，否则把已覆盖项误报为缺口
  （2026-09-23 审计实测 3/4 误报）。
- **跨会话交接**：`✅ 已完成 / 🔜 下一步 / ⚠️ 待决策 / 📄 关键上下文` 四段式。
- **提交规范**：Conventional Commits；`fix(review)` 是审查修复专用 scope。

## 八、审查逃逸模式（2026-08-31 深度审查复盘）

> 为什么 61 项问题（4 P0 / 20 P1 / 37 P2）能逃过此前 4 轮审查。每条都是"下一轮审查必须主动扫描"的模式。

### E1 门禁正则盲区（漏检 P0-4 / P1-14 / P1-15 / P1-18）
- **现象**：verify-docs 检查 16 只匹配 `N UDF`（英文），中文「N 个 UDF」漏网；检查 10 只查 CHANGELOG 章节头不查链接行；无文档版本头检查；pre-commit 只扫 `*Core.cs`。
- **铁律**：门禁正则必须覆盖中英双语 + 全部变体（`(\d+)\s*(?:个)?\s*UDF` + 分数形式）；每新增一个"声称"（版本头/链接行/覆盖数）就加一条检查；扫描范围用"排除 bin/obj 的全部 .cs"而非文件名通配。
- **证据**：P0-4 负向注入（中文 999 全绿通过，英文被抓）。

### E2 绝对阈值被"数学直觉"接受（漏检 P1-5 六处 / P1-6）
- **现象**：`va < 1e-15`、`sd < 1e-12`、`Abs(ssW) < 1e-15`、`1e-8` 对称阈——"1e-15 ≈ 0"在纯数学成立，ppm/ppb 量纲数据（Excel 常态）下是错误判据。
- **铁律**：审查时 `grep -rn "< 1e-\|< 1e\|1e-1[0-9]" src/` 逐条核对是否相对判据；任何"与数据量级无关的常数"都是红旗。
- **证据**：TTEST1({1e-9,2e-9,3e-9}) 返回 NaN，真值 p=0.478。

### E3 审查用例设计盲区（漏检 P0-1 / P1-4）
- **现象**：P0-1 的 Hilbert 8×8（n=p）被 df=0 守卫拦截，审查者没试 n>p 用例；P1-4 修了 rows<2 分支，NaN/Inf 溢出路径（sd=Inf）漏检。
- **铁律**：数值缺陷的复现用例必须覆盖"守卫不触发的相邻区间"（n=p 旁边试 n=p+2；NaN 旁边试 Inf；有限旁边试溢出）；临时审计测试本身必须进正式测试文件并反向验证（_AUDIT_Verify 的 A1/A6 曾有 bug）。
- **证据**：Hilbert 12×8 实测系数误差 10.86 而 r²=1.000000000000。

### E4 交叉验证假阳性（漏检 P0-3 三类）
- **现象**：NaN/Inf 序列化压成 null（C#=+Inf vs Python=NaN 判 PASS）；77% 的 check() 是纯 Python 自校验；manifest tolerance/summary 死数据。
- **铁律**：交叉验证的"验证通道"必须与"自校验通道"分离汇报；特殊值必须带标签（`{"__nan__":true}`）；manifest 元数据必须被消费（tolerance 读入比较、summary.error==0 断言）。
- **证据**：把 C# 侧 STATS.LN 改坏，一条都不会 FAIL。

### E5 审查测试自身质量（漏检 P1-7 / P2-19 / 报告 5 处错误）
- **现象**：审计测试 A6 漏了 ±1 编码负号（假通过）；A1 用例不可达；P2-19 断言 expected 由被测实现生成；报告自身 P1-2 计时低估 30 倍、P2-32 数字错。
- **铁律**：审计测试也是代码——负向测试必须显式标注"应失败"且修复后删除/转正；测试期望必须硬编码（禁 `Be(Soundex(x))` 自校验）；报告的计时/计数数字必须复测而不是引用。
- **证据**：Taguchi 别名真实存在（col2 == -A×B）但 A6 假通过（缺负号）。

### E6 临时件 vs 回归守卫（漏检 P1-2 / P1-9）
- **现象**：审计的计时基准（5.3s）未含 ComparisonUtils 分发开销（实测 152s，差 30 倍）；构建竞态"50% 失败率"实为 bin 残留 .dna 污染（BuildInParallel=false 早已修复）。
- **铁律**：性能/概率声称必须用**与生产代码相同路径**的复刻测量（含全部分发层）；"间歇性失败"先查环境残留（bin/obj 陈旧产物）再归因代码。
- **证据**：清理 bin 残留 .dna 后 10 次并行构建 0 失败。
- **补充（2026-09-15 Release 构建竞态）**：`BuildInParallel=false` 只串行化**同一外层**的 inner dispatch——solution 级并行 / `ProjectReference` 直连会产生同一项目的并发内建（`-m:1` 复测可消、默认 `-m` 复现）。
- **补充（2026-09-23 Release 打包残留竞态）**：.dna 隔离修复后，默认 `-m` 的 Release 构建仍连续 3 次在 ExcelDnaPack 资源更新报 Win32Exception 5「拒绝访问」（独占打开测试确认无外部进程持锁、文件非只读）；`-m:1` 一次通过。CI / release.yml / verify-all 的 Release 构建已统一 `-m:1`，原 3 次重试仅兜底瞬时文件锁。`CreateExcelAddIn` 通过 evaluation 期的 `None/Content` 发现 `.dna`：并发下对方 TFM 的 `.dna` 被本 TFM 打包进自己的 publish（实测 net8.0 XLL 落入 net48 目录），通配 Delete 还会删掉对方正在用的 `.dna`（pack Win32Exception 110 / 回退默认模板 → 静默坏 XLL）。**正确设计（已实施）**：① evaluation 期 `None Remove` 对方 TFM 的 `.dna`（`FilesInProject` 只含本 TFM，不存在时走 ExcelDna 默认名回退）；② `GenerateDnaFromTemplate`/`CleanupDnaAfterBuild` 只删本 TFM 的 `.dna`。残留自愈保留：本 TFM 上次 pack 中断残留由本次 Generate 删除；对方残留被 None Remove 屏蔽，不再污染（旧"通配删除 + 串行化"假设已废弃）。
- **补充（2026-10-07 Debug 覆盖率链路 pack 失败 = MSBuild 工作节点复用）**：`scripts/coverage.ps1` 连跑三模块时，
  DataToolkit 步**裸跑 4/4 失败**于 `PackExcelAddIn` → `ResourceResolverWin.End` → `EndUpdateResource`
  报 `Win32Exception (110)`「系统无法打开指定的设备或文件」；同一命令**单独跑、或整套 Release 构建**均通过。
  两个独立规避**各自实测生效**：① 运行前 `$env:MSBUILDDISABLENODEREUSE='1'`（实测 2/2 通过）；
  ② 给脚本内 `dotnet test` 加 `-m:1`（实测 1/1 通过）。同一现象在"先跑一次完整 `-m:1` 构建"后仍复现，
  故不是"产物陈旧"，而是前置两次 `dotnet test` 留下的**工作节点复用持有文件句柄**。
  **判别**：pack 失败只出现在**同一 shell 连续多次 `dotnet` 调用**之后、且错误码是 110（ERROR_OPEN_FAILED）
  而非 5（ACCESS_DENIED）时，先试这两个开关，不要改 `.csproj`/`.dna` 逻辑。
  根因与规避已同步写入 `scripts/coverage.ps1` 头注与 `docs/governance/ai-review-prompt.md` §3.5。

---

## 九、环境归因（先在机器上找原因，再归因代码）

> 与 §八 E6「间歇性失败先查环境残留」同族：都是"归因代码之前必须先排除环境"，
> 但扫描对象不同——E6 查**仓库内残留**（bin/obj 陈旧 `.dna`），本节的 H1 查**机器资源**。
> 两者是并列候选、不是替代关系；证据不足时两条都要查。

### H1 内存耗尽（OOM）会伪装成一连串"看起来像代码缺陷"的现象
- **现象**（2026-10-07 同一台机器、同一次内存吃紧期间并发出现，全部为**假阳性**）：
  1. `verify-all.ps1` 整跑时 `SolveCoreTests.SolveInverse_SameSeed_IsDeterministic` 偶发失败，
     且 `CrossValRunner` **同时**失败；而单独跑 6/6 过、工程级连跑 3/3 过、机器空闲时
     解决方案级连跑 exit 0；
  2. `dotnet test` 报 `Failed to load the dll from hostfxr.dll, HRESULT: 0x800705AF`
     与 `Failed to create CoreCLR, HRESULT: 0x8007000E`，**但测试程序集仍报告全部通过、计数正确**；
  3. Release 构建的 ExcelDnaPack 需要重试 2~3 次才成功；
  4. 本次会话实测：`scripts/coverage.ps1` 连跑三个模块，Foundation/Analytics PASS 后
     DataToolkit 报 `[BLOCKED]`（报告未生成）；**单独重跑同一命令 exit 0（89.34/85.41 全绿）**。
     当时 `Get-Process` 可见 `Diablo III64` 3.4 GB + `D3Speed` 872 MB + `Memory Compression` 2.1 GB
     在跑——即"机器上有大内存进程"这一条直接成立。
- **根因**：CLR/hostfxr 在**提交内存（commit）不足**时无法启动或加载，失败发生在运行时宿主层，
  与业务代码无关；同一进程内的测试可能已完成并正确计数，于是"报错 + 全绿"并存。
- **识别信号（硬证据优先）**：
  | 信号 | 判读 |
  | :--- | :--- |
  | `HRESULT: 0x8007000E` | **硬证据** = `E_OUTOFMEMORY`（Win32 14 = ERROR_OUTOFMEMORY） |
  | `HRESULT: 0x800705AF` | **强信号** = Win32 1455 `ERROR_COMMITMENT_LIMIT`（页面文件/提交上限不足），同为内存类失败——但字面上没有 "memory" 字样，最容易被误读为环境损坏 |
  | `hostfxr.dll` 加载失败 / `Failed to create CoreCLR` | 伴随信号（宿主起不来） |
  | ExcelDnaPack 需重试 2~3 次才成功 | 伴随信号（见下方"不要误用"） |
  | 报错的同时测试计数正确、且单独重跑必过 | 伴随信号（"错误存在但结果对"是无法用代码缺陷解释的组合） |
- **处置顺序（不得跳步）**：
  1. `Get-CimInstance Win32_OperatingSystem` 看 `FreePhysicalMemory` / `FreeVirtualMemory`，
     `Get-Process | Sort-Object WorkingSet64 -Descending` 看谁在吃内存（浏览器、游戏、另一份 dotnet/VS）；
  2. **先**释放/关停大内存进程，或把整跑拆成分模块单独跑，**再**复跑同一条命令；
  3. 复跑通过 → 结论是**环境**，到此为止，**不要**再改代码；
  4. 复跑仍在**同一处**稳定失败 → 才转入代码排查（此时同时按 E6 查 bin/obj 残留与 `-m:1`）。
- **反面教训**：本次会话曾把上述第 1 项（`SolveInverse_SameSeed_IsDeterministic` + `CrossValRunner`
  同时偶发失败）当作求解器确定性缺陷来排查，翻实现、查随机种子、比对 ADR-0007 承诺——
  **浪费了多轮**；线索本来就在"两个不相关模块同时失败、单独跑必过"这个组合里。
- **不要误用**：`E6 补充（2026-09-23）` 已证明当年 ExcelDnaPack 的 `Win32Exception` 是**真实并发缺陷**
  （`.dna` 跨 TFM 污染），已由 `None Remove` + 只删本 TFM `.dna` 修复。**不要**因此把现在仍偶发的
  打包失败一律归为 OOM。判别：OOM 场景必然**伴随** 0x8007000E / 0x800705AF 或"其它无关步骤同时失败"；
  只有打包单独失败、且 `-m:1` 能稳定通过时，先按 E6 的构建竞态处理。

### H2 轮询外部服务必须给"连续失败即放弃"的出口
- **现象**（2026-10-07 会话）：写了一个等 GitHub Release 资产的 PowerShell 循环，**成功条件写了**
  （资产数达标 + workflow 完成），**失败条件没写**——`Invoke-RestMethod` 撞上**未认证 API 限流**
  （HTTP 403 rate limit）后没有终止条件，循环无限空转，刷出 **210 KB** 无用输出。
- **根因**：把"成功条件"当成了"终止条件"。异常路径（限流/网络/5xx）不改变状态量，
  成功条件永远不成立，循环就永不退出。
- **铁律（三要素缺一不可，写循环前先凑齐）**：
  1. **成功条件**（状态量达到目标）；
  2. **超时**（墙钟上限：`$deadline = (Get-Date).AddMinutes(N)`，循环内比较）；
  3. **连续 N 次失败即中止**（`$consecutiveFailures++`，成功则清零；到达 N 立即 `throw`，
     **不要**用 `continue` 吞掉）。
  三者之外，循环体内**必须**捕获请求异常（`try/catch`）并把异常计入计数器，否则
  `$ErrorActionPreference='Stop'` 之外的默认语义会让异常静默重复。
- **GitHub 专用附加规则**：查询 GitHub **优先用已认证的 `gh`**（`gh api` / `gh release view` /
  `gh run view`）——认证配额与未认证 raw API **是两套独立配额**，且 `gh` 自带分页与错误信息；
  未认证 `Invoke-RestMethod https://api.github.com/...` 有 60 次/小时的硬上限，
  在轮询场景下必然撞上（本仓 `.github/workflows/release-please.yml` 的 dispatch 步骤即用
  `gh workflow run` + 显式重试，可作正例）。
- **证据**：210 KB 空转输出；`.github/workflows/release-please.yml`（gh + 5 次重试）。

### H3 `codegraph status` 可能假报 up-to-date（2026-12-15 复查）
- **现象**：`codegraph status` 返回 `[OK] Index is up to date`，但 `codegraph node StatsCore.Product` 定位到旧行号
  （实际为另一个方法）；随后 `codegraph sync` 报告同步了 140 个变更文件，行号才恢复正确。
- **铁律**：影响面分析前**无条件执行 `codegraph sync`**（不要仅凭 `status` 判断新鲜度），并用一个已知符号的
  行号/源码抽查验证；报告需记录同步动作，否则 Blast radius 与行号会静默失真。

---

## 经验索引（按触发场景速查）

| 场景 | 必读条目 |
|---|---|
| 加/改依赖版本 | D1, D2, D4 |
| 写/改门禁或 CI 脚本 | C1, C2, C3, C4 |
| 处理数值/聚合 | 四、数值正确性 |
| 处理文件/IO/原生资源 | S1, S2 |
| 改文档/计数 | 五、文档 SSOT |
| 发版 | 六、发版流程 |
| 修 bug | 七、治理流程 + 对应域条目 |
| **偶发失败 / 报错但结果正确 / 长链整跑** | **八 E6（仓库残留）+ 九 H1（机器内存）** |
| **写轮询/等待外部服务的脚本** | **九 H2** |
| **使用 codegraph / 审查影响面** | **九 H3（无条件 sync，不依赖 status）** |
