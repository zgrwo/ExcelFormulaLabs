# ExcelFormulaLabs — 项目规格文档

> 版本：v2.5.4 | 最后更新：2026-09-16 | 状态：稳定发行中 <!-- x-release-please-version -->

## 1. 项目概述

**ExcelFormulaLabs** 是一个基于 C# / Excel-DNA 的 Excel 函数增强库，提供 240 个高性能 UDF（用户定义函数，数量以 [api-reference.md](api-reference.md) 为唯一信源），覆盖统计分析、线性代数、回归、工艺参数反解、物理化学、实验设计、字符串、日期时间、正则、数组、字典、JSON/XML、透视表、SQL、文件系统、范围导出等 16 个模块。

### 核心价值

- 在 Excel 中直接使用 `=STATS.MEAN()`、`=STR.REVERSE()`、`=JSON.PARSE()` 等函数
- C# 高性能实现，Python 级精度（与 scipy/numpy 交叉验证，容差 1e-10）
- 自带 IntelliSense 自动补全（net48）
- VBA 中可通过 `Application.Run` 直接调用
- 双 TFM 支持：net48（免安装）+ net8.0（性能更优）

### 目标用户

- 需要超越 Excel 原生函数能力的数据分析师
- 需要在 Excel 中进行统计/线性代数/回归计算的工程师
- 需要 JSON/SQL/正则等数据处理能力的开发者

## 2. 功能规格

### 2.1 模块清单

| 模块 | 前缀 | 函数数 | 产出 XLL | 说明 |
|------|------|--------|----------|------|
| 统计 | STATS.* | 34 | Analytics | 均值/方差/分位数/t检验/相关/ANOVA |
| 线性代数 | LINALG.* | 28 | Analytics | 行列式/求逆/特征值/SVD/QR/LU |
| 回归 | REGRESS.* | 10 | Analytics | OLS/WLS/岭回归/因子重要性 |
| 工艺反解 | SOLVE.* | 4 | Analytics | 参数反解/正向预测/模型诊断/方程输出/速率模型（时间外推） |
| 物理化学 | PHYCHEM.* | 16 | Analytics | 分子量/温度/压力/气体定律 |
| 实验设计 | DOE.* | 4 | Analytics | 实验设计矩阵 + 效应/ANOVA/Pareto 分析 |
| 字符串 | STR.* | 34 | DataToolkit | 反转/提取/编解码/编辑距离 |
| 日期时间 | DT.* | 25 | DataToolkit | ISO周/工作日/年龄/时间戳 |
| 正则 | REGEX.* | 9 | DataToolkit | 匹配/替换/捕获组（5秒超时） |
| 数组 | ARR.* | 22 | DataToolkit | 排序/筛选/去重/切片/打乱 |
| 字典 | DICT.* | 8 | DataToolkit | 频率/交集/并集/键值查找 |
| JSON/XML | JSON.*/XML.* | 8 | DataToolkit | 解析/XPath查询 |
| 透视表 | PIVOT.* | 4 | DataToolkit | 透视/逆透视/分组聚合/交叉连接 |
| SQL | SQL.* | 3 | DataToolkit | 对Excel区域写SQL查询 |
| 文件系统 | FS.* | 22 | DataToolkit | 读写文件/列目录（沙箱**默认关闭**，见 §4.2） |
| 范围导出 | RANGE.* | 9 | DataToolkit | 导出HTML/JSON/MD/CSV |

### 2.2 关键技术特性

- **数组公式支持**：所有函数支持数组输入，Excel 365 自动溢出
- **多参数广播**：标量参数自动广播到数组尺寸
- **MapOver 三变体**：MapOver（保持形状）/ MapOverFlat（强制1D）/ MapOverMulti（广播）
- **哨兵契约 L1-L5**：不可转换值返回类型零值，不抛异常
- **闭环验证**：Python ↔ C# ↔ 手册三方交叉验证

## 3. 架构规格

### 3.1 分层架构

```
UDF 层 (public static, [ExcelFunction])  ← 入口：仅分发与适配
  ↓ MapOver / MapOverMulti / V() 分发
Core 层 (internal static, 纯逻辑)       ← 零 Excel 依赖
  ↓ 依赖
Foundation (共享工具)                    ← InputNormalizer, ElementWiseMapper, OutputWrapper
```

### 3.2 产出物

| 产出 | 框架 | 说明 |
|------|------|------|
| Analytics-AddIn-net48-packed.xll | .NET Framework 4.8 | 免安装，Win10/11 直接可用 |
| Analytics-AddIn-net8.0-packed.xll | .NET 8 | 需安装运行时，性能更优 |
| DataToolkit-AddIn-net48-packed.xll | .NET Framework 4.8 | 同上 |
| DataToolkit-AddIn-net8.0-packed.xll | .NET 8 | 同上 |

### 3.3 依赖

- Excel-DNA 1.9.0
- MathNet.Numerics 5.0.0
- System.Data.SQLite (net48) / Microsoft.Data.Sqlite (net8.0)
- ExcelDna.IntelliSense (仅 net48)

## 4. 质量规格

### 4.1 测试体系

- 2,968 个 [Fact] 与 19 个 [Theory]（xUnit + FluentAssertions；实测回填：Foundation 461 + Analytics 945 + DataToolkit 1,562；含安全回归子集与审查缺陷复现回归、hasHeaders 表头契约行为用例（Foundation/Analytics/DataToolkit 三模块成对覆盖）、沙箱默认关闭文案守卫、[Theory] 哨兵参数化用例。verify-docs 检查 20 强制这些声明 == tests/**/*.cs 实测计数）
- Python 交叉验证（scipy/numpy 独立计算，容差 1e-10）
- 手册示例验证（verify-manual.py 全 UDF 覆盖）
- XLL 加载/卸载自动化测试

### 4.2 安全规格

- 文件系统沙箱（SandboxRoot + 重解析点逐段检查）——**出厂默认关闭**：`SandboxRoot` 为 `null`
  时 `ValidatePath` 不做任何沙箱校验，`FS.*` 不受路径限制（`..` 穿越与 junction/symlink 拦截同样
  不生效）。启用方式只有一条：在 `src/DataToolkit/AddIn.cs` 的 `AutoOpen()` 中调用
  `FileSystemCore.Initialize(new SandboxConfig("<沙箱根目录>"))` 并重新构建 XLL
  （`SandboxConfig` 进程内不可变，无运行时开关，见 ADR-0005）。该状态在每次加载时由
  `src/DataToolkit/SandboxStatus.cs` 写入 `%LOCALAPPDATA%\ExcelFormulaLabs\logs\sandbox-status.log`
  并在 Excel 状态栏一次性提示（非阻塞、无对话框）——文档承诺与出厂行为因此不会静默背离。
- SQL 参数化（列名消毒 + 参数绑定）
- 正则超时（5 秒防 ReDoS）
- 异常过滤器（排除 OOM/StackOverflow/AccessViolation）

### 4.3 已知限制

- IntelliSense 仅限 net48（Excel-DNA Issue #343）
- MathNet QR 不支持宽矩阵 m<n（宽矩阵输入显式抛 NotSupportedException 并引导 SVD/转置；零填充方案已废弃——会产生静默错误结果）
- 双加载项同时卸载需逐一操作
- `FS.*` 沙箱默认关闭且无运行时开关：以当前发行物直接使用时，路径校验（`ValidatePath`）为
  空转，安全边界由**用户自行在构建期启用**决定——详见 SECURITY.md § File System Sandbox (default OFF)

## 5. 历史演化摘要

| 阶段 | 时间 |  commits | 关键事件 |
|------|------|----------|----------|
| 初始版本 | 06-22 | 1 | 236 个函数 + 2,562 测试（初始版本计数） |
| 审查修复期 | 06-22 ~ 07-05 | ~60 | 多轮深度审查，NaN守卫/安全加固/文档体系 |
| 功能扩展期 | 07-05 ~ 07-15 | ~30 | CORRMATRIX/交叉验证/IntelliSense |
| 稳定发行期 | 07-15 ~ 07-23 | ~47 | v1.0.4→v1.0.7，审查修复+性能优化 |

**总计**：持续演进（2026-06-22 起；历史经多次深度审查迭代，提交数不在此硬编码——以 git 为准）
