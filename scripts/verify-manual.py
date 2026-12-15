#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
verify-manual.py — Verify ALL UDF examples against Python with hardcoded expected values.

Every numerical check compares Python computation against a constant cross-validated
with C# MathNet. Never use self-checks (actual == same expression as expected). — Verify ALL UDF examples (总数由 api-reference.md 动态解析，见 UDF_TOTAL) in docs/user-manual/user-manual.md against Python (sync variants; *_ASYNC share Core methods).

Usage: python scripts/verify-manual.py
"""

import math, json, re, base64, html, urllib.parse, calendar, sys, io, os, tempfile, uuid, subprocess, shutil
from datetime import date, timedelta, datetime
from collections import Counter, defaultdict
from xml.etree import ElementTree as ET
from pathlib import Path
import numpy as np
from scipy import stats
from scipy import linalg as la
from sklearn.linear_model import LinearRegression as LR, Ridge as RidgeLR
from sklearn.preprocessing import PolynomialFeatures
try:
    from pyDOE3 import fullfact, fracfact, ccdesign, bbdesign
    HAS_PYDOE3 = True
except ImportError:
    HAS_PYDOE3 = False

if sys.platform == 'win32':
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')

EPS = 1e-10; EPS_LOOSE = 1e-6
# R5-P3-02 (review-2026-09-06)：ndarray 通道的相对项必须显式收紧——np.allclose 默认 rtol=1e-5
# 会把 manifest 声明的 atol 预算（如 1e-10）稀释 4~6 个数量级（72 量级元素实际放行 ~7e-4）。
# 取 1e-12 ≈ 4500×ULP：覆盖求和重排/初等函数跨平台 1-ulp 级合法差异，同时不再掩盖 1e-5 级
# 相对偏差（rtol=0 会对大数值结果产生 ulp 级假 FAIL，故取机器精度量级而非零）。
RTOL_ULP = 1e-12

def _count_udfs_from_api_reference():
    """UDF 总数从 api-reference.md（数字唯一信源）解析，禁硬编码——字面量 236 在 UDF 数
    变更后会静默漂移（检查 16 扫描域不含 .py）。
    解析失败时兜底 236 并显式告警（仅影响覆盖率打印，不影响判定）。"""
    p = Path(__file__).resolve().parent.parent / "docs" / "specification" / "api-reference.md"
    try:
        n = len(re.findall(r"^\| `[A-Z]+\.[A-Z0-9_]+` \|", p.read_text(encoding="utf-8"), re.M))
        if n <= 0:
            raise ValueError("no UDF signature rows parsed")
        return n
    except (OSError, ValueError) as e:
        print(f"  [WARN] api-reference.md UDF count parse failed ({e}); falling back to 236")
        return 236

UDF_TOTAL = _count_udfs_from_api_reference()
PASS = 0; FAIL = 0; SKIP = 0  # missing C# reference is a hard-fail signal
MANUAL_PASS = 0  # check() 纯 Python 自校验通过数
CROSS_PASS = 0   # cross_check() 与 C# 对照通过数
SECTION_TOTAL = 0  # UDF 覆盖率由 section() 声明累加派生，禁硬编码
TOTAL_UDF = 0  # track unique UDFs verified

REFERENCED = set()  # 实际引用的 UDF 名集合（覆盖数推导用）
CROSS_REFERENCED = set()  # 真正调用 C# 的 cross_* 用例名集合——
# 覆盖率宣称必须区分：REFERENCED（含纯 Python 自校验）推导的是“手册示例覆盖”，
# CROSS_REFERENCED 推导的才是“与 C# 交叉验证覆盖”。

def _contains_null(v):
    """unwrap 后的 C# 值中是否含真 null（None）——{"__nan__"} 标签会变成 float nan，
    不在检测范围。ndarray 通道用它区分「NaN 标签」与「真 null」（R1-12）。"""
    if isinstance(v, dict): return any(_contains_null(x) for x in v.values())
    if isinstance(v, (list, tuple)): return any(_contains_null(x) for x in v)
    return v is None

def check(name, actual, expected, tol=EPS, manual=True):
    global PASS, FAIL, MANUAL_PASS, CROSS_PASS
    REFERENCED.add(name)
    _ch = "manual" if manual else "cross"
    ok = False
    af = isinstance(actual, (float, np.floating, np.integer))
    ef = isinstance(expected, (float, np.floating, np.integer, int))
    if af and ef:
        if abs(float(actual) - float(expected)) < tol:
            ok = True; print(f"  [{_ch}] OK {name}: {actual}")
        else:
            FAIL += 1; print(f"  [{_ch}] FAIL {name}: got {actual}, expected {expected} (diff={abs(float(actual)-float(expected)):.2e})")
    elif isinstance(expected, np.ndarray) or isinstance(actual, np.ndarray):
        a = np.asarray(actual, dtype=float); e = np.asarray(expected, dtype=float)
        # rtol 显式取 RTOL_ULP：默认 1e-5 会稀释 manifest atol 预算 4~6 个数量级
        ok = a.shape == e.shape and np.allclose(a, e, atol=tol, rtol=RTOL_ULP, equal_nan=True)
        # R1-12：equal_nan=True 会把 C# 真 null（unwrap 后 None，asarray 转 nan）与
        # Python NaN 混同——"标签被改回 null"的回归无法被 ndarray 通道发现。
        # 显式要求：Python 侧含 NaN 时，C# 侧必须来自 {"__nan__"} 标签而非 null。
        if ok and _contains_null(actual) and bool(np.isnan(e).any()):
            ok = False
            print(f"  [{_ch}] [note] {name}: C# null matched Python NaN only via equal_nan — null is not a NaN label")
        if ok: print(f"  [{_ch}] OK {name}: shape={a.shape}")
        else: FAIL += 1; print(f"  [{_ch}] FAIL {name}: mismatch\ngot={actual}\nexp={expected}")
    elif isinstance(expected, list) and isinstance(actual, list) and len(expected) == len(actual):
        ok = all(abs(a-e)<tol if isinstance(a,(int,float)) and isinstance(e,(int,float)) else a==e for a,e in zip(actual,expected))
        if ok: print(f"  [{_ch}] OK {name}: {actual}")
        else: FAIL += 1; print(f"  [{_ch}] FAIL {name}: got {actual}, expected {expected}")
    else:
        if actual == expected: ok = True; print(f"  [{_ch}] OK {name}: {actual}")
        else: FAIL += 1; print(f"  [{_ch}] FAIL {name}: got {actual!r}, expected {expected!r}")
    if ok:
        PASS += 1
        if manual: MANUAL_PASS += 1
        else: CROSS_PASS += 1

def section(title, count):
    global SECTION_TOTAL
    SECTION_TOTAL += count  # 累计声明数，避免硬编码与声明漂移
    print(f"\n{'='*60}\n  {title} ({count} UDFs)\n{'='*60}")

# ── CrossValRunner integration ──────────────────────────────────────

def load_csharp_results():
    """Run CrossValRunner.exe and return {test_id: result_dict} mapping."""
    script_dir = Path(__file__).parent.parent
    candidates = [
        script_dir / "tests" / "CrossValRunner" / "bin" / "Debug" / "net8.0-windows" / "CrossValRunner.exe",
        script_dir / "tests" / "CrossValRunner" / "bin" / "Release" / "net8.0-windows" / "CrossValRunner.exe",
    ]
    manifest = script_dir / "tests" / "CrossValRunner" / "test_manifest.json"
    existing = [p for p in candidates if p.exists()]
    if not existing:
        print("  SKIP cross-check: CrossValRunner.exe not found (checked Debug/Release)")
        print(f"    Build it first: dotnet build tests/CrossValRunner")
        return {}
    # R1-15：不按"Debug 优先"选，而取 mtime 最新者（陈旧 Release 二进制曾静默产生
    # {ok:193, error:56}）；并校验二进制不早于源码/清单，早于 → 显式 WARN + 重建命令。
    runner = max(existing, key=lambda p: p.stat().st_mtime)
    _src_dir = script_dir / "tests" / "CrossValRunner"
    _srcs = [p for p in (list(_src_dir.glob("*.cs")) + list(_src_dir.glob("*.json"))
                         + [_src_dir / "CrossValRunner.csproj"]) if p.exists()]
    if _srcs:
        _newest_src = max(p.stat().st_mtime for p in _srcs)
        if runner.stat().st_mtime < _newest_src:
            print("  [WARN] CrossValRunner binary is older than its sources — "
                  "results may not reflect current code. Rebuild: dotnet build tests/CrossValRunner")
    try:
        proc = subprocess.run([str(runner), str(manifest)], capture_output=True, text=True, timeout=60)
        if proc.returncode != 0:
            print(f"  SKIP cross-check: CrossValRunner failed:\n{proc.stderr}")
            return {}
        data = json.loads(proc.stdout)
        # manifest 的 summary 字段必须被消费——否则 C# 侧任何一条执行错误
        #（如 manifest 与 Dispatcher 失配）都会静默漏过，脚本照样 exit 0。
        # R1-06/F-10：错误只计一次——此处按 id 预记，消费该条目的 cross_* 不再重复计
        # （旧实现先 FAIL += err_count，随后每个 status!=ok 的 cross_check 再计一次）。
        err_ids = {r["id"] for r in data["results"] if r.get("status") != "ok"}
        err_count = data.get("summary", {}).get("error", 0)
        if err_count > 0:
            print(f"  [WARN] CrossValRunner reported {err_count} C# execution error(s) — "
                  f"manifest/Dispatcher may be out of sync (see FAILs below).")
            global FAIL, _PRECOUNTED_ERRORS
            _PRECOUNTED_ERRORS = err_ids
            FAIL += len(err_ids)
        return {r["id"]: r for r in data["results"]}
    except Exception as e:
        print(f"  SKIP cross-check: {e}")
        return {}

_csharp = None
# R1-06/F-10：runner 执行错误已在 load_csharp_results 预记 FAIL 的 manifest id 集合，
# 消费时（cross_check/cross_vs_csharp/cross_check_matrix）不得重复计数。
_PRECOUNTED_ERRORS = set()

def _count_csharp_error(ref_id):
    """status!=ok 的条目计 FAIL；已被 summary 预记的 id 只计一次。"""
    global FAIL
    if ref_id not in _PRECOUNTED_ERRORS:
        FAIL += 1
        _PRECOUNTED_ERRORS.add(ref_id)

def csharp_results():
    global _csharp
    if _csharp is None:
        _csharp = load_csharp_results()
    return _csharp

def unwrap(v):
    """将 C# 序列化中的 NaN/Inf 标签（{"__nan__":true}/{"__inf__":±1}）
    还原为 Python 的 nan/inf，便于 numpy 比较。C# 侧 +Inf 与 Python NaN 不再能互相冒充。"""
    if isinstance(v, dict):
        if "__nan__" in v: return float("nan")
        if "__inf__" in v: return float("inf") if v["__inf__"] > 0 else float("-inf")
        return {k: unwrap(x) for k, x in v.items()}
    if isinstance(v, list):
        return [unwrap(x) for x in v]
    return v

def cross_check(name, python_computed, tol=None, normalize=None):
    """Compare Python computation against C# CrossValRunner reference. Hard fail on mismatch.

    normalize：可选的对称归一化（如 DOE 设计的行顺序无关比较）。对 Python 与 C# 两侧
    应用同一个归一化，不改变容差/特殊值语义。"""
    global PASS, FAIL, SKIP, CROSS_PASS
    REFERENCED.add(name)
    CROSS_REFERENCED.add(name)
    ref = csharp_results().get(name)
    if ref is None:
        # a missing C# reference must fail the run, not silently degrade
        # the cross-validation loop into Python-only self-checks.
        SKIP += 1
        print(f"  [cross] SKIP {name}: no C# reference (manifest may need update)")
        return
    if ref["status"] != "ok":
        _count_csharp_error(name); print(f"  [cross] FAIL {name}: C# error — {ref.get('error', 'unknown')}")
        return
    cs_val = unwrap(ref["result"]) if isinstance(ref["result"], (dict, list)) else ref["result"]
    if normalize is not None:
        python_computed = normalize(python_computed)
        cs_val = normalize(cs_val)
    # N01 (review-2026-09-05)：tolerance 语义改为「调用方显式 tol 为断言级声明基准（收紧），
    # manifest per-test tolerance 仅在调用方未声明时兜底」。旧实现 max(tol, manifest) 会用
    # 用例级预算覆盖断言级声明——REGRESS.ANOVA1 的 p_value 声明 1e-6 被 manifest 为 f_stat
    # 设的 1e-2 静默放大 4 个数量级。旧注释"当前 manifest 全为 1e-10 → 行为不变"失实
    # （实测 128 条中 1e-10 仅 50、0 值 52、其余 26 条 1e-2~1e-8）。未声明 tol 的调用
    # （tol=None）行为与旧 max 语义一致（生效值 = manifest 或 EPS）。
    # manifest tolerance 缺省（null/缺键）→ 回落 EPS；显式 0 是合法预算（精确比较）。
    # 2026-12-15 复查 F-7/E-7：旧实现用 truthiness 把显式 0 当“未设置”，已从
    # test_manifest.json 移除所有占位的 `"tolerance":0` 并改为 is not None 判断。
    tol_eff = tol if tol is not None else (
        float(ref["tolerance"]) if ref.get("tolerance") is not None else EPS)
    # 显式 tol 放宽 manifest 预算须可见且受上限约束（R2-11）：
    # 未列入白名单或超出该条上限倍率 → FAIL（防未来回归被静默放宽吞掉；收紧不受限）。
    if tol is not None and ref.get("tolerance") is not None and tol > float(ref["tolerance"]):
        _base_tol = float(ref["tolerance"])
        _ratio = tol / _base_tol if _base_tol > 0 else float("inf")
        _cap = _loosen_cap(name)
        if _cap is None or _ratio > _cap * 1.000000001:  # 浮点比值容差（如 1e-4/1e-6 = 100.00000000000001）
            FAIL += 1
            print(f"  [cross] FAIL {name}: explicit tol {tol:g} 放宽 manifest {_base_tol:g} " +
                  f"({_ratio:.3g}x, cap {_cap if _cap else '未列入白名单'}) — R2-11 禁止无约束放宽")
            return
        print(f"  [cross] [note] {name}: explicit tol {tol:g} 放宽 manifest {_base_tol:g} ({_ratio:.3g}x, cap {_cap:g})")
    # C# 特殊值（NaN/±Inf）：必须与 Python 同类型同符号才算 PASS
    if isinstance(cs_val, float) and (np.isnan(cs_val) or np.isinf(cs_val)):
        if isinstance(python_computed, (float, np.floating)) and \
           ((np.isnan(cs_val) and np.isnan(float(python_computed))) or
            (np.isinf(cs_val) and np.isinf(float(python_computed)) and cs_val == float(python_computed))):
            PASS += 1; CROSS_PASS += 1; print(f"  [cross] OK {name}: {cs_val}")
        else:
            FAIL += 1; print(f"  [cross] FAIL {name}: Python={python_computed}, C#={cs_val}")
        return
    # C# 真 null（不是 NaN/Inf）而 Python 侧期望 NaN = **特殊值标签失配**（2026-10-10 审查 E-1）。
    # 旧实现把二者视为等价（注释写作"向后兼容"），使 ResultSerializer 把 {"__nan__":true}
    # 退回裸 null 的回归在标量 / bespoke / 矩阵三条通道**全部静默通过**——只有 check() 的
    # ndarray 分支（_contains_null，:89）能发现。标签是跨语言契约，缺失即 FAIL。
    if cs_val is None and isinstance(python_computed, (float, np.floating)):
        if np.isnan(python_computed):
            FAIL += 1
            print(f"  [cross] FAIL {name}: 特殊值标签失配 —— Python 期望 NaN，C# 发来裸 null（标签丢失）")
        else:
            FAIL += 1; print(f"  [cross] FAIL {name}: Python={python_computed}, C#=null")
        return
    check(name, python_computed, cs_val, tol=tol_eff, manual=False)

# R2-11 白名单：显式 tol 可放宽 manifest 的条目与最大倍率（2026-09-15 审查基线实测）。
# 键为名称前缀；未列出 = 禁止放宽（收紧永远允许）。
_LOOSEN_CAPS = (
    ("STATS.SKEW", 100.0),
    ("LINALG.SOLVE", 100.0),
    ("LINALG.QR_R", 10.0),
    ("LINALG.LU_U", 10.0),
    ("LINALG.CHOLESKY", 100.0),
    ("REGRESS.COEF", 100.0),
    # R²≈0.998：绝对 tol 被 1−R² 尺度放大（两实现标准化路径差异），cap 锁定实测 1e7。
    ("REGRESS.RIDGE", 1e7),
)

def _loosen_cap(name):
    for key, cap in _LOOSEN_CAPS:
        if name == key or name.startswith(key):
            return cap
    return None

def _pick_field(cs, field):
    """R02: 按 path 取 C# result 的嵌套字段。str=字典键，int=列表下标，tuple/list=路径。
    字段缺失时抛 KeyError/IndexError —— 由 cross_vs_csharp 转为 FAIL（不再用 .get 默认值
    掩盖 manifest 与断言失配，旧代码 cs.get("coefficients",[0])[0] 的默认值会静默错配）。"""
    for f in (field if isinstance(field, (list, tuple)) else [field]):
        cs = cs[f] if isinstance(f, str) else cs[int(f)]
    return cs

def cross_vs_csharp(name, py_value, manifest_id, tol=None, field=None, xform=None, normalize=None):
    """所有「* vs C#」bespoke 对照的单一入口，统一四件事：
    ① tolerance 消费与 cross_check 同语义（调用方显式 tol 优先，manifest 兜底）；
    ② {"__nan__":true}/{"__inf__":±1} 标签经 unwrap 解包（否则会落 check() else 分支
       被 FAIL 误分类而非识别特殊值）；
    ③ 通道计数：真 C# 对照计入 CROSS_PASS，并把 manifest_id 记入 CROSS_REFERENCED
       （manual=True 会使真 C# 覆盖率被低估）；
    ④ C# 引用缺失 → SKIP（致命语义，与 cross_check 一致；不回落纯 Python 自校验）。
    xform：对 C# 标量值的变换（如 abs——numpy 与 C# 的 QR 对角符号约定可逐元素不同，
    该场景按 |a|−|b| 比较语义处理）。
    normalize：对 Python 与 C# 两侧应用的对称归一化（如乱序结果的排序后多重集比较）。"""
    global PASS, FAIL, SKIP, CROSS_PASS
    REFERENCED.add(name)
    REFERENCED.add(manifest_id)
    CROSS_REFERENCED.add(manifest_id)
    # R3-20（2026-09-23）：name 也计入 CROSS_REFERENCED——bespoke 检查的 name 通常就是
    # UDF 名（如 "LINALG.QR_R[0,0] vs C#"），此前只记 manifest_id 使这些 UDF 被
    # 覆盖率统计漏计（检查真实存在却报缺口）。归一化后不映射到任何 UDF 的 name
    # （如 "REGRESS.R² vs C#"）无副作用。
    CROSS_REFERENCED.add(name)
    ref = csharp_results().get(manifest_id)
    if ref is None:
        SKIP += 1
        print(f"  [cross] SKIP {name}: no C# reference ({manifest_id})")
        return
    if ref["status"] != "ok":
        _count_csharp_error(manifest_id); print(f"  [cross] FAIL {name}: C# error — {ref.get('error', 'unknown')}")
        return
    cs = unwrap(ref["result"]) if isinstance(ref["result"], (dict, list)) else ref["result"]
    if field is not None:
        try:
            cs = _pick_field(cs, field)
        except (KeyError, IndexError, TypeError, ValueError) as exc:
            # R3-22：字段缺失/类型失配 → FAIL 并指名（旧行为裸 KeyError 崩溃整个脚本，
            # 与 _pick_field docstring 声称的"由 cross_vs_csharp 转为 FAIL"不符）。
            FAIL += 1
            print(f"  [cross] FAIL {name}: C# result missing/incompatible field {field!r} ({exc!r})")
            return
    if xform is not None and isinstance(cs, (int, float)):
        cs = xform(cs)
    if normalize is not None:
        cs = normalize(cs)
        py_value = normalize(py_value)
    tol_eff = tol if tol is not None else (
        float(ref["tolerance"]) if ref.get("tolerance") is not None else EPS)
    # 显式 tol 放宽 manifest 预算须可见且受上限约束（R1-06：bespoke 通道此前只打印
    # note，REGRESS.RIDGE(R²) 1e-3 vs manifest 1e-10 静默放宽 1e7 倍也能过）。
    # 与 cross_check 同语义：未列入白名单或超出该条上限倍率 → FAIL（收紧不受限）。
    if tol is not None and ref.get("tolerance") is not None and tol > float(ref["tolerance"]):
        _base_tol = float(ref["tolerance"])
        _ratio = tol / _base_tol if _base_tol > 0 else float("inf")
        _cap = _loosen_cap(name)
        if _cap is None or _ratio > _cap * 1.000000001:
            FAIL += 1
            print(f"  [cross] FAIL {name}: explicit tol {tol:g} 放宽 manifest {_base_tol:g} " +
                  f"({_ratio:.3g}x, cap {_cap if _cap else '未列入白名单'}) — R1-06 禁止无约束放宽")
            return
        print(f"  [cross] [note] {name}: explicit tol {tol:g} 放宽 manifest {_base_tol:g} ({_ratio:.3g}x, cap {_cap:g})")
    # 特殊值（NaN/±Inf/null）：与 cross_check 同款语义——同型同符号才 PASS
    if isinstance(cs, float) and (np.isnan(cs) or np.isinf(cs)):
        if isinstance(py_value, (float, np.floating)) and \
           ((np.isnan(cs) and np.isnan(float(py_value))) or
            (np.isinf(cs) and np.isinf(float(py_value)) and cs == float(py_value))):
            PASS += 1; CROSS_PASS += 1; print(f"  [cross] OK {name}: {cs}")
        else:
            FAIL += 1; print(f"  [cross] FAIL {name}: Python={py_value}, C#={cs} (特殊值标签失配)")
        return
    if cs is None and isinstance(py_value, (float, np.floating)):
        # 同 cross_check（2026-10-10 审查 E-1）：裸 null ≡ NaN 会让标签回归在 bespoke 通道静默通过。
        if np.isnan(py_value):
            FAIL += 1
            print(f"  [cross] FAIL {name}: 特殊值标签失配 —— Python 期望 NaN，C# 发来裸 null（标签丢失）")
        else:
            FAIL += 1; print(f"  [cross] FAIL {name}: Python={py_value}, C#=null")
        return
    check(name, py_value, cs, tol=tol_eff, manual=False)

# ========================================================================
# STATS (33 UDFs)
# ========================================================================
section("STATS — Descriptive Statistics", 34)
data_2d = np.array([[10,20,30,40],[15,25,35,45],[12,22,32,42],[18,28,38,48],[14,24,34,44]], dtype=float)
data = data_2d.flatten()
cross_check("STATS.MEAN", np.mean(data))
cross_check("STATS.GEOMEAN", stats.gmean(data))
cross_check("STATS.HARMEAN", stats.hmean(data))
cross_check("STATS.MEDIAN", np.median(data))
cross_check("STATS.VARP", np.var(data, ddof=0))
cross_check("STATS.VAR", np.var(data, ddof=1))
cross_check("STATS.STDEVP", np.std(data, ddof=0))
cross_check("STATS.STDEV", np.std(data, ddof=1))
cross_check("STATS.SKEW", float(stats.skew(data, bias=False)), tol=1e-4)  # SKEW 活体对照 tol=1e-4
cross_check("STATS.KURT", float(stats.kurtosis(data, fisher=True, bias=False)), tol=1e-4)
cross_check("STATS.MIN", np.min(data))
cross_check("STATS.MAX", np.max(data))
cross_check("STATS.RANGE", np.max(data)-np.min(data))
cross_check("STATS.SUM", np.sum(data))
cross_check("STATS.PRODUCT", np.prod([2,3,4,5,6]))
q25=np.percentile(data,25,method='linear'); q50=np.percentile(data,50,method='linear'); q75=np.percentile(data,75,method='linear')
cross_check("STATS.PERCENTILE_25", q25)
cross_check("STATS.PERCENTILE_50", q50)
cross_check("STATS.PERCENTILE_75", q75)
cross_check("STATS.IQR", q75-q25)
summary=[len(data),np.mean(data),np.std(data,ddof=1),np.min(data),q25,q50,q75,np.max(data),q75-q25]
cross_check("STATS.SUMMARY", summary, tol=1e-8)
check("STATS.SUMMARY[n]", summary[0], 20); check("STATS.SUMMARY[mean]", summary[1], 28.8)
check("STATS.COUNT", len(data), 20)
# CountNumeric 独立语义对照（混类型输入，Excel COUNT 语义：跳过文本/空，bool 计入）
def csharp_count_semantics(items):
    n = 0
    for x in items:
        if x is None:
            continue
        if isinstance(x, bool):
            n += 1  # C# ToDouble(true)=1.0
        elif isinstance(x, (int, float)):
            n += 1
        elif isinstance(x, str):
            try: float(x); n += 1
            except ValueError: pass
    return n
cross_check("STATS.COUNT", float(csharp_count_semantics([1, "text", 2, None, 3.5, True, 4])))
cross_check("STATS.MODE", float(stats.mode([1,2,2,3,4], keepdims=True).mode[0]))
# All-unique MODE → NaN (tested implicitly: 20 unique values → NaN)
xc=np.array([1.0,3,5,7,9]); yc=np.array([2.0,6,10,14,18])
cross_check("STATS.COVARP", np.cov(xc,yc,ddof=0)[0,1])
cross_check("STATS.COVAR", np.cov(xc,yc,ddof=1)[0,1])
cross_check("STATS.PEARSON", float(stats.pearsonr(xc,yc)[0]))
cross_check("STATS.SPEARMAN", float(stats.spearmanr(xc,yc)[0]))
cross_check("STATS.TTEST1", float(stats.ttest_1samp(data,25.0).pvalue), tol=1e-4)
at=np.array([10.0,12,14,16,15]); bt=np.array([18.0,20,22,24,21])
cross_check("STATS.TTEST2", float(stats.ttest_ind(at,bt,equal_var=False).pvalue), tol=1e-4)
zs=np.array([10.0,20,30,40,50])
X_cm=np.array([[4.0,1.0,2.0,3.0],[3.0,5.0,1.0,2.0],[2.0,3.0,6.0,1.0],[1.0,2.0,3.0,7.0]])  # A_4x4: rows=obs, cols=var
cross_check("STATS.ZSCORE", stats.zscore(zs, ddof=0), tol=1e-5)
cross_check("STATS.CORRMATRIX", np.corrcoef(X_cm, rowvar=False), tol=1e-10)
# 标签路径回归守卫：常量列 → 全 NaN 行列——C# 序列化为 {"__nan__":true} 标签，
# unwrap 后须与 Python NaN 匹配（防标签被改回 null 的回归）。
cross_check("STATS.CORRMATRIX_CONST", np.array([[np.nan, np.nan], [np.nan, 1.0]]), tol=0)
# 初等函数对照走 cross_check：numpy 即独立实现，
# manifest 条目经 Dispatcher 注册的 SqrtSafe/LogSafe/Log10Safe/ExpSafe/Sign/Abs。
cross_check("STATS.ABS", np.abs([-10,20,-30,40,-50]).tolist())
cross_check("STATS.SQRT", np.sqrt([4,9,16,25,36]).tolist())
cross_check("STATS.LN", np.log([1,math.e,math.e**2,math.e**3,math.e**4]).tolist())
cross_check("STATS.LOG10", np.log10([1,10,100,1000,10000]).tolist())
cross_check("STATS.EXP", np.exp([0,1,2,3,4]).tolist())
cross_check("STATS.SIGN", np.sign([-10,0,30,-0.5,100]).tolist())
# 退化输入的活体对照：空/单元素/精确抵消路径，NaN 走标签通道。
cross_check("STATS.MEAN_SINGLE", float(np.mean([7.5])))
cross_check("STATS.MEAN_EMPTY", float(np.mean(np.array([]))))  # 双方 NaN（哨兵契约）
cross_check("STATS.VAR_SINGLE", float(np.var([5.0], ddof=1)))  # 单元素 ddof=1 → NaN
cross_check("STATS.SUM_CANCEL", float(np.sum([1e308, -1e308])))  # ±1e308 精确抵消 → 0.0

# ========================================================================
# LINALG (19 UDFs)
# ========================================================================
section("LINALG — Linear Algebra", 19)
A = np.array([[4,1,2,3],[3,5,1,2],[2,3,6,1],[1,2,3,7]], dtype=float)
cross_check("LINALG.DET", np.linalg.det(A))
b=np.array([10,12,14,16],dtype=float); xs=np.linalg.solve(A,b)
# bespoke 对照统一走 cross_vs_csharp——C# 缺失 → SKIP（致命），不回落纯 Python 自校验分支；
# field 下标取值，避免整列表硬编码访问。
for _i in range(4):
    cross_vs_csharp(f"LINALG.SOLVE[{_i}] vs C#", xs[_i], "LINALG.SOLVE", tol=1e-8, field=_i)
# MATMUL manifest 条目的 C# 结果由 cross_check 真实消费，不经 manual 通道（防孤儿条目）。
cross_check("LINALG.MATMUL", np.array([[1,2],[3,4],[5,6]])@np.array([[7,8,9],[10,11,12]]))
cross_check("LINALG.TRANSPOSE", np.array([[1,2],[3,4]]).T)
cross_check("LINALG.TRACE", np.trace(A))
cross_check("LINALG.RANK", np.linalg.matrix_rank(A))
cross_check("LINALG.COND", np.linalg.cond(A,2), tol=1e-3)
cross_check("LINALG.EIGEN", sorted(np.linalg.eigvalsh([[2,1],[1,2]])))
# SVD
U_svd,S_svd,Vt_svd=np.linalg.svd(np.array([[1,4],[2,5],[3,6]],dtype=float))
for _i in range(2):
    cross_vs_csharp(f"LINALG.SVD_S[{_i}] vs C#", S_svd[_i], "LINALG.SVD", tol=1e-3, field=("S", _i))
check("LINALG.SVD_U[0,0]", abs(U_svd[0,0]+0.4287)<0.001, True)
check("LINALG.SVD_VT[0,0]", abs(Vt_svd[0,0]+0.3863)<0.001, True)
# SVD U 全列对照（R1-06）：manifest 条目 LINALG.SVD 的 U 字段此前只被 Python 常量自查
# 覆盖，却经 _ID2UDF 映射计入 CROSS_REFERENCED（虚计）。此处消费 U 字段做真对照：
# 左奇异向量逐列符号约定两侧可不同——按 C# 侧对齐每列符号后整矩阵比对。
U_cs_full = np.asarray(unwrap(_pick_field(csharp_results()["LINALG.SVD"]["result"], "U")), dtype=float)
# C# 返回薄 U（rows×k）；numpy 默认 full_matrices=True 给 rows×rows，取前 k 列对齐。
U_aligned = U_svd[:, :S_svd.size].copy()
for _ci in range(U_aligned.shape[1]):
    if float(np.dot(U_cs_full[:, _ci], U_aligned[:, _ci])) < 0:
        U_aligned[:, _ci] = -U_aligned[:, _ci]
cross_vs_csharp("LINALG.SVD_U vs C#", U_aligned, "LINALG.SVD", tol=1e-6, field="U")
# SVD Vt 全元素对照。右奇异向量逐行符号约定两侧可不同——
# 先按 C# 侧对齐每行符号，再整矩阵比对（对齐是规范化，非改值）。
Vt_cs_full = unwrap(_pick_field(csharp_results()["LINALG.SVD_VT"]["result"], "Vt"))
Vt_aligned = Vt_svd.copy()
for _ri in range(Vt_aligned.shape[0]):
    if float(np.dot(Vt_cs_full[_ri], Vt_aligned[_ri])) < 0:
        Vt_aligned[_ri] = -Vt_aligned[_ri]
cross_vs_csharp("LINALG.SVD_VT vs C#", Vt_aligned, "LINALG.SVD_VT", tol=1e-6, field="Vt")
# 病态矩阵对照（Hilbert：cond(H6)≈1.5e7 两侧均应精确到 ~1e-9；
# cond(H8)≈1.5e10 的行列式为 ~1e-33 量级，绝对容差 1e-10 天然覆盖）。
H6 = np.array([[1.0/(i+j+1) for j in range(6)] for i in range(6)])
H8 = np.array([[1.0/(i+j+1) for j in range(8)] for i in range(8)])
cross_check("LINALG.DET_HILBERT8", float(np.linalg.det(H8)), tol=1e-25)
# R6-F3 (review 2026-09-06)：SOLVE_HILBERT6 直接比对解向量过紧——cond(H6)≈1.5e7 时解的合法
# 误差量级 cond·eps·|x|≈2e-5，atol=1e-6 只剩 ~1.4 倍余量；OpenBLAS 随 CPU 内核分发
# （AVX2/AVX-512）的舍入差异即可越界（同一 numpy 2.4.6：本机 PASS、windows-latest FAIL，
# C# 侧逐位一致）。病态系统正确解的唯一可检验判据是残差 ‖A·x−b‖——两侧均 ~1e-15，
# 判据跨 CPU 稳定。manifest tolerance 在此作为残差阈值被消费（1e-06→1e-10）。
cs_solve6 = np.asarray(unwrap(csharp_results()["LINALG.SOLVE_HILBERT6"]["result"]), dtype=float)
b6 = np.ones(6)
_tol6 = csharp_results()["LINALG.SOLVE_HILBERT6"].get("tolerance")
tol_res = float(_tol6) if _tol6 is not None else 1e-10
res_cs6 = float(np.max(np.abs(H6 @ cs_solve6 - b6)))
res_py6 = float(np.max(np.abs(H6 @ np.linalg.solve(H6, b6) - b6)))
CROSS_REFERENCED.add("LINALG.SOLVE_HILBERT6")
print(f"  [note] SOLVE_HILBERT6 residuals: C#={res_cs6:.2e} Py={res_py6:.2e} (threshold {tol_res:g})")
check("LINALG.SOLVE_HILBERT6 residual (max) < 1e-10", max(res_cs6, res_py6) < tol_res, True, manual=False)
recons = U_svd[:,:2] @ np.diag(S_svd) @ Vt_svd
check("LINALG.SVD reconstruction", recons, np.array([[1,4],[2,5],[3,6]]), tol=EPS_LOOSE)
# QR
cs_qr=csharp_results().get("LINALG.QR")
A_qr=np.array([[12,-51,4],[6,167,-68],[-4,24,-41]],dtype=float); Qr,Rr=np.linalg.qr(A_qr)
if cs_qr and cs_qr["status"]=="ok":
    _cs_qr = unwrap(cs_qr["result"])
    # 逐对角符号约定可异（实测 R 对角 -14/-175/-35 vs C# -14/-175/+35）——
    # 旧 bespoke 的 |a|−|b| 语义以 xform=abs 保留。
    for _i in range(3):
        cross_vs_csharp(f"LINALG.QR_R[{_i},{_i}] vs C#", abs(Rr[_i,_i]), "LINALG.QR",
                        tol=0.01, field=("R", _i, _i), xform=abs)
    # 验证 C# 分解满足重构恒等式 ‖Q_c@R_c − A‖——numpy Q@R≈A 是两侧同源自校验，
    # 不约束 C# 输出。
    Qc=np.array(_cs_qr["Q"],dtype=float); Rc=np.array(_cs_qr["R"],dtype=float)
    check("LINALG.QR reconstruction vs C#", Qc@Rc, A_qr, tol=1e-8, manual=False)
    CROSS_REFERENCED.add("LINALG.QR")
else:
    # C# 缺失/出错 → SKIP/FAIL 由 cross_vs_csharp 语义接管，不回落 numpy 自校验
    cross_vs_csharp("LINALG.QR_R[0,0] vs C#", abs(Rr[0,0]), "LINALG.QR", tol=0.01, field=("R", 0, 0))
check("LINALG.QR_Q[0,0]", abs(Qr[0,0]+0.8571)<0.001, True)
# LU
cs_lu=csharp_results().get("LINALG.LU")
P_lu,L_lu,U_lu=la.lu(A)
if cs_lu and cs_lu["status"]=="ok":
    cross_vs_csharp("LINALG.LU_U[0,0] vs C#", U_lu[0,0], "LINALG.LU", tol=0.01, field=("U", 0, 0))
    # 验证 C# 分解满足 P_c@A = L_c@U_c（A 是固定输入常量，C# 的 L/U/P 全部被该恒等式约束）；
    # numpy P@A vs L@U 是两侧同源自校验。
    _cs_lu = unwrap(cs_lu["result"])
    Lc=np.array(_cs_lu["L"],dtype=float); Uc=np.array(_cs_lu["U"],dtype=float); Pc=np.array(_cs_lu["P"],dtype=float)
    check("LINALG.LU reconstruction vs C#", Pc@A, Lc@Uc, tol=1e-8, manual=False)
    CROSS_REFERENCED.add("LINALG.LU")
else:
    cross_vs_csharp("LINALG.LU_U[0,0] vs C#", U_lu[0,0], "LINALG.LU", tol=0.01, field=("U", 0, 0))
# ── LINALG.LU_U / LU_P 独立验证 ──
# scipy 与 C# 主元策略可能不同，无法逐元素对照——性质检查（U 上三角、P 为置换矩阵）。
# np.array(...,dtype=float) 遇 {"__nan__":true} 标签会 TypeError ——
# 先 unwrap 解包（矩阵/property 通道纳入标签支持）。
_cs_luu = csharp_results().get("LINALG.LU_U")
if _cs_luu and _cs_luu["status"] == "ok":
    _U = np.array(unwrap(_cs_luu["result"]), dtype=float)
    # F-10：性质检查读取 C# 结果（固定输入 A 为 Python 常量），属真 C# 对照——
    # 须传 manual=False，否则被计入 manual-only 而低估 C# 覆盖率。
    check("LINALG.LU_U upper-triangular", bool(np.allclose(_U, np.triu(_U), atol=1e-9)), True, manual=False)
else:
    # C# 缺失/出错不得静默零计数——SKIP 致命化保证显式暴露
    #（与 QR/LU 主块的 else 兜底口径一致）。
    SKIP += 1; print("  SKIP LINALG.LU_U upper-triangular: no C# reference")
_cs_lup = csharp_results().get("LINALG.LU_P")
if _cs_lup and _cs_lup["status"] == "ok":
    _P = np.array(unwrap(_cs_lup["result"]), dtype=float)
    _uniq = set(np.unique(_P))
    _perm = bool(np.all(_P.sum(axis=0) == 1) and np.all(_P.sum(axis=1) == 1) and _uniq <= {0.0, 1.0})
    check("LINALG.LU_P permutation", _perm, True, manual=False)  # F-10：真 C# 对照，同 LU_U
    # 性质检查直接读取 C# 的 P 输出（固定输入 A 为 Python 侧常量）——与 LU_U 同口径计入 C# 对照。
    CROSS_REFERENCED.add("LINALG.LU_P")
else:
    SKIP += 1; print("  SKIP LINALG.LU_P permutation: no C# reference")
# PINV
Ap = np.linalg.pinv(np.array([[1,4],[2,5],[3,6]],dtype=float))
cross_vs_csharp("LINALG.PINV[0,0] vs C#", Ap[0,0], "LINALG.PINV", tol=1e-3, field=(0, 0))
cross_vs_csharp("LINALG.PINV[1,0] vs C#", Ap[1,0], "LINALG.PINV", tol=1e-3, field=(1, 0))
# CHOLESKY
Lc=np.linalg.cholesky(np.array([[4,2],[2,3]],dtype=float))
cross_vs_csharp("LINALG.CHOLESKY[0,0] vs C#", Lc[0,0], "LINALG.CHOLESKY", tol=1e-8, field=(0, 0))
cross_vs_csharp("LINALG.CHOLESKY[1,0] vs C#", Lc[1,0], "LINALG.CHOLESKY", tol=1e-8, field=(1, 0))
cross_check("LINALG.IDENTITY", np.eye(3))

# ========================================================================
# REGRESS (7 UDFs)
# ========================================================================
section("REGRESS - Regression Analysis", 7)
# y = 1 + 2*X1 + 1*X2 (exact, R^2=1.0, non-collinear)
Xr=np.array([[1,3],[2,1],[3,4],[4,2],[5,5]],dtype=float); yr=np.array([6,6,11,11,16],dtype=float)
lr=LR(fit_intercept=True); lr.fit(Xr,yr)
# Cross-validate OLS via FitOLS dispatch — compare Python vs C# dict keys
# bespoke 走 cross_vs_csharp——field 路径取值取代 .get 默认值
# （cs.get("coefficients",[0])[0] 的默认值会静默错配）；C# 缺失 → SKIP，不回落自校验。
REFERENCED.add("REGRESS.OLS")  # 覆盖映射（REGRESS.COEF/R²/SSE 名不直接命中 UDF 名）
cross_vs_csharp("REGRESS.COEF[0] vs C#", lr.intercept_, "REGRESS.FitOLS", tol=1e-8, field=("coefficients", 0))
cross_vs_csharp("REGRESS.COEF[1] vs C#", lr.coef_[0], "REGRESS.FitOLS", tol=1e-8, field=("coefficients", 1))
cross_vs_csharp("REGRESS.COEF[2] vs C#", lr.coef_[1], "REGRESS.FitOLS", tol=1e-8, field=("coefficients", 2))
cross_vs_csharp("REGRESS.R² vs C#", lr.score(Xr,yr), "REGRESS.FitOLS", tol=1e-10, field="r_squared")
cross_vs_csharp("REGRESS.SSE vs C#", 0.0, "REGRESS.FitOLS", tol=1e-10, field="sse")
check("REGRESS.RSQ", lr.score(Xr,yr), 1.0)
# RSQ 全对照——完美拟合数据 r²≡1 对实现错误零区分度，非完美拟合数据（r²<1）经
# FitOLS r_squared 字段与 sklearn 独立实现对照。
X_rq=np.array([[1,1],[2,4],[3,3],[4,7],[5,5]],dtype=float); y_rq=np.array([1.1,3.9,3.2,7.4,5.6])
lr_rq=LR(fit_intercept=True); lr_rq.fit(X_rq,y_rq)
cross_vs_csharp("REGRESS.RSQ vs C#", lr_rq.score(X_rq,y_rq), "REGRESS.RSQ", tol=1e-10, field="r_squared")
# WLS with equal weights should match OLS
w=np.array([1.0,2,3,4,5]); lr_w=LR(fit_intercept=True); lr_w.fit(Xr,yr,sample_weight=w)
cross_vs_csharp("REGRESS.WLS(R²) vs C#", lr_w.score(Xr,yr,sample_weight=w), "REGRESS.FitWLS", tol=1e-4, field="r_squared")
# RIDGE — cross-validate
ridge=RidgeLR(alpha=0.1,fit_intercept=True); ridge.fit(Xr,yr)
cross_vs_csharp("REGRESS.RIDGE(R²) vs C#", ridge.score(Xr,yr), "REGRESS.FitRidge", tol=1e-3, field="r_squared")
# FACTORIMP — cross-validate
cross_vs_csharp("REGRESS.FACTORIMP vs C#", list(np.argsort(-np.abs(lr.coef_))), "REGRESS.FACTORIMP", tol=1e-10)
# ANOVA1 — cross-validate
# p_value 的 1e-6 为断言级声明（max(tol, manifest) 并集语义会放大 4 个数量级）；
# f_stat 用 1e-2（用例级预算，与 manifest 一致）。
fs,pv=stats.f_oneway([10,12,14,11,13],[20,22,24,21,23],[15,17,16,18,14])
cross_vs_csharp("REGRESS.ANOVA1 f vs C#", fs, "REGRESS.ANOVA1", tol=1e-2, field="f_stat")
cross_vs_csharp("REGRESS.ANOVA1 p vs C#", pv, "REGRESS.ANOVA1", tol=1e-6, field="p_value")

# ========================================================================
# PHYCHEM (16 UDFs)
# ========================================================================
section("PHYCHEM — Physical Chemistry", 16)
cross_check("PHYCHEM.MOLWT_H2SO4", 2*1.008+32.066+4*15.999, tol=1e-3)
cross_check("PHYCHEM.MOLWT_NaCl", 22.990+35.453, tol=1e-3)
# MOLWT_CaCO3 manifest 条目由 cross_check 真实消费（防孤儿条目）。
cross_check("PHYCHEM.MOLWT_CaCO3", 40.078+12.011+3*15.999, tol=1e-3)
check("PHYCHEM.MOLWT(CaCO3)", 40.078+12.011+3*15.999, 100.086, tol=1e-3)  # 40.078+12.011+47.997=100.086
cross_check("PHYCHEM.TEMP_CtoF_100", 100*9/5+32)
cross_check("PHYCHEM.TEMP_FtoC_32", (32-32)*5/9)
cross_check("PHYCHEM.TEMP_CtoK_0", 0+273.15); cross_check("PHYCHEM.TEMP_KtoC_300", 300-273.15)
check("PHYCHEM.TEMP(F→K 212)", (212-32)*5/9+273.15, 373.15, tol=1e-3)
cross_check("PHYCHEM.PRESS_ATMtoPSI_1", 1*14.6959, tol=1e-3)
check("PHYCHEM.PRESS(KPA→ATM 100)", 100/101.325, 0.9869, tol=1e-3)  # 100 kPa / 101.325 kPa/atm
check("PHYCHEM.PRESS(MMHG→ATM 760)", 760/760.0, 1.0, tol=1e-3)
check("PHYCHEM.PRESS(BAR→KPA 1)", 1*100, 100)
cross_check("PHYCHEM.VOL_LtoML_1", 1*1000)
cross_check("PHYCHEM.VOL_GALtoL_1", 1*3.78541, tol=1e-3)
check("PHYCHEM.VOL(M3→L 1)", 1*1000, 1000); check("PHYCHEM.VOL(ML→L 500)", 500/1000, 0.5)
cross_check("PHYCHEM.MASS_KGtoLB_1", 1*2.20462, tol=1e-3)
check("PHYCHEM.MASS(TON→KG 1)", 1*1000, 1000); check("PHYCHEM.MASS(G→KG 100)", 100/1000, 0.1)
check("PHYCHEM.MASS(OZ→LB 16)", 16/16.0, 1.0)
# DENSITY 活体对照（正常路径 + 除零哨兵 NaN 标签路径）：
# v==0 → NaN 为 api-reference 文档化契约，独立实现按契约给出哨兵。
cross_check("PHYCHEM.DENSITY_OK", 2.5/1.25)
_m5, _v5 = 5.0, 0.0
cross_check("PHYCHEM.DENSITY_ZERO_VOL", _m5/_v5 if _v5 != 0 else float("nan"))
check("PHYCHEM.C_TO_F(0)", 0 * 9/5 + 32, 32); check("PHYCHEM.C_TO_F(100)", 100 * 9/5 + 32, 212)
check("PHYCHEM.F_TO_C(32)", (32 - 32) * 5/9, 0); check("PHYCHEM.F_TO_C(212)", (212 - 32) * 5/9, 100)
check("PHYCHEM.KG_TO_LB(10)", 10*2.20462, 22.0462, tol=1e-3)
check("PHYCHEM.LB_TO_KG(10)", 10/2.20462, 4.5359, tol=1e-3)
check("PHYCHEM.L_TO_GAL(10)", 10/3.78541, 2.64172, tol=1e-3)
check("PHYCHEM.GAL_TO_L(10)", 10*3.78541, 37.8541, tol=1e-3)
check("PHYCHEM.ATM_TO_PSI(2)", 2*14.6959, 29.3918, tol=1e-3)
check("PHYCHEM.PSI_TO_ATM(30)", 30/14.6959, 2.04139, tol=1e-3)
# 单位换算 UDF 的真 C# 对照（2026-09-23 覆盖率扩展）：
# 既有 manifest 换算用例被映射到 PHYCHEM.TEMP/PRESS/VOL/MASS 父 UDF，子 UDF（C_TO_F 等）
# 从未计入 CROSS_REFERENCED——此处在同一 C# 参照上以 UDF 名补对照，覆盖子 UDF。
cross_vs_csharp("PHYCHEM.C_TO_F", 100 * 9/5 + 32, "PHYCHEM.TEMP_CtoF_100")
cross_vs_csharp("PHYCHEM.F_TO_C", (32 - 32) * 5/9, "PHYCHEM.TEMP_FtoC_32")
cross_vs_csharp("PHYCHEM.ATM_TO_PSI", 1 * 14.6959, "PHYCHEM.PRESS_ATMtoPSI_1", tol=1e-3)
cross_vs_csharp("PHYCHEM.GAL_TO_L", 1 * 3.78541, "PHYCHEM.VOL_GALtoL_1", tol=1e-3)
cross_vs_csharp("PHYCHEM.KG_TO_LB", 1 * 2.20462, "PHYCHEM.MASS_KGtoLB_1", tol=1e-3)
# 反方向换算：新增 manifest 条目（PhyChemCore.ConvertPressure/Volume/Mass 已注册）。
# Python 侧用标准精确换算常数独立计算（非引用 C# 代码）。
cross_vs_csharp("PHYCHEM.PSI_TO_ATM", 14.6959 * 6894.76 / 101325, "PHYCHEM.PRESS_PSItoATM_1", tol=1e-3)
cross_vs_csharp("PHYCHEM.L_TO_GAL", 3.78541 / 3.785411784, "PHYCHEM.VOL_LtoGAL_1", tol=1e-3)
cross_vs_csharp("PHYCHEM.LB_TO_KG", 2.20462 / 2.2046226218, "PHYCHEM.MASS_LBtoKG_1", tol=1e-3)
# R 与 C# 同为精确值 8.31446261815324/101.325（0.082057 是约数）。
Rg=8.31446261815324/101.325; Vstp=1*Rg*273.15/1.0
cross_vs_csharp("PHYCHEM.IDEALGAS(V) vs C#", Vstp, "PHYCHEM.IDEALGAS_V", tol=1e-12)
# PHYCHEM.IDEALGAS(P≈1) is not cross-checked — it is an algebraic identity
# (Vstp ≡ Rg*273.15 so actual ≡ 1.0 unconditionally). Real cross-validation is
# covered by the PHYCHEM.IDEALGAS_V cross_check above.
cross_check("PHYCHEM.GASSTP_Kelvin", 10*1.5/1.0*273.15/300.0, tol=1e-3)
# literal-vs-literal checks verify nothing — use the formula.
# C# behaviour is covered by PhyChemUdfTests.Density_* (DENSITY is inline in the UDF layer).
check("PHYCHEM.DENSITY(100,2)", 100.0/2.0, 50.0, tol=1e-10)
check("PHYCHEM.DENSITY(50,0.5)", 50.0/0.5, 100.0, tol=1e-10)

# ========================================================================
# STR (34 UDFs)
# ========================================================================
section("STR — String Processing", 34)
check("STR.REVERSE", "hello"[::-1], "olleh")
check("STR.NORMWS", " ".join("  hello   world  ".split()), "hello world")
check("STR.TITLE", "hello world".title(), "Hello World")
check("STR.REMOVE", ''.join(c for c in "abc123def456" if c not in "0123456789"), "abcdef")
check("STR.KEEP", ''.join(c for c in "abc123def456" if c in "0123456789"), "123456")
check("STR.PADLEFT", "42".rjust(5,'0'), "00042")
check("STR.PADRIGHT", "42".ljust(5,'0'), "42000")
check("STR.TRUNCATE", "Hello..." if len("Hello World")>8 else "Hello World", "Hello...")
check("STR.COUNTSUB", "banana".count("na"), 2)
check("STR.STARTSWITH", "Hello World".lower().startswith("hello"), True)
check("STR.ENDSWITH", "report.pdf".lower().endswith(".pdf"), True)
check("STR.LEFTOF", "a,b,c,d".split(",")[0], "a")
check("STR.RIGHTOF(1)", "a,b,c,d".split(",",1)[1], "b,c,d")
check("STR.RIGHTOF(-1)", "a,b,c,d".rsplit(",",1)[1], "d")
# EXTRACT
def extract_between(s,l,r,n=1,inc=False):
    idx=0; cnt=0
    while cnt<abs(n):
        li=s.find(l,idx); ri=s.find(r,li+len(l)) if li>=0 else -1
        if li<0 or ri<0: return ""
        cnt+=1; idx=ri+len(r)
    return s[li:ri+len(r)] if inc else s[li+len(l):ri]
check("STR.EXTRACT(#1)", extract_between("a[b]c[d]e","[","]"), "b")
check("STR.EXTRACT(#2)", extract_between("a[b]c[d]e","[","]",2), "d")
check("STR.EXTRACT(inc)", extract_between("a[b]c[d]e","[","]",1,True), "[b]")
check("STR.NTHWORD(1)", "The quick brown fox".split()[0], "The")
check("STR.NTHWORD(-1)", "The quick brown fox".split()[-1], "fox")
def common_prefix(a,b):
    i=0
    while i<min(len(a),len(b)) and a[i]==b[i]: i+=1
    return a[:i]
check("STR.COMMONPFX", common_prefix("hello world","hello there"), "hello ")
# 大小写不敏感分支：返回**首参**的公共前缀切片（R1-04——手册旧示例误写为第二参形态）。
def common_prefix_ci(a,b):
    i=0
    while i<min(len(a),len(b)) and a[i].upper()==b[i].upper(): i+=1
    return a[:i]
check("STR.COMMONPFX(ci)", common_prefix_ci("Hello","hello"), "Hello")
check("STR.TEXTJOIN", ", ".join(["Alice Johnson","Bob Smith","Carol White","David Brown","Eva Martinez"]),
      "Alice Johnson, Bob Smith, Carol White, David Brown, Eva Martinez")
def levenshtein(a,b):
    m,n=len(a),len(b); dp=[[0]*(n+1) for _ in range(m+1)]
    for i in range(m+1): dp[i][0]=i
    for j in range(n+1): dp[0][j]=j
    for i in range(1,m+1):
        for j in range(1,n+1):
            dp[i][j]=dp[i-1][j-1] if a[i-1]==b[j-1] else 1+min(dp[i-1][j],dp[i][j-1],dp[i-1][j-1])
    return dp[m][n]
check("STR.LEVENSHTEIN", levenshtein("kitten","sitting"), 3)
# Soundex: Python implementation for independent verification (Rule 6.1 compliance)
def soundex(s):
    if not s: return ""
    s = s.upper(); first = s[0]
    lookup = {c:d for k,d in {'BFPV':'1','CGJKQSXZ':'2','DT':'3','L':'4','MN':'5','R':'6'}.items() for c in k}
    # Use dict.get default '0' for vowels, H, W, Y (unmapped → dropped per Soundex rules)
    digits = first + ''.join(lookup.get(c, '0') for c in s[1:])
    # Collapse consecutive identical digits, drop zeros, pad/truncate
    dedup = [digits[0]]
    for c in digits[1:]:
        if c != dedup[-1]: dedup.append(c)
    code = ''.join(c for c in dedup if c != '0')
    return (code + '000')[:4]
check("STR.SOUNDEX", soundex("Robert"), "R163")
# R1-04：C# 实现为 Uri.EscapeDataString/UnescapeDataString（RFC 3986 路径语义，
# 非 form-urlencoded）：空格→%20、十六进制大写、'+' 不还原；HTMLENCODE 为
# WebUtility.HtmlEncode（单引号→&#39;）。Python 侧用同语义独立实现——旧版
# quote_plus/unquote_plus/html.escape(quote=False) 复刻了错误直觉，为错误手册示例背书。
check("STR.URLENCODE", urllib.parse.quote("hello world", safe=""), "hello%20world")
check("STR.URLENCODE(2)", urllib.parse.quote("a=1&b=2", safe=""), "a%3D1%26b%3D2")
check("STR.URLDECODE", urllib.parse.unquote("hello+world"), "hello+world")
check("STR.HTMLENCODE", html.escape("<div class='x'>", quote=True).replace("&#x27;", "&#39;"),
      "&lt;div class=&#39;x&#39;&gt;")
check("STR.HTMLDECODE", html.unescape("&lt;div&gt;"), "<div>")
check("STR.BASE64ENC", base64.b64encode(b"Hello World").decode(), "SGVsbG8gV29ybGQ=")
check("STR.BASE64DEC", base64.b64decode("SGVsbG8=").decode(), "Hello")
# 可证伪的契约性质断言：UUIDv4 格式（version=4、variant=[89ab]）+
# 两次采样不重复（randomness 性质）；len(uuid4)==36 对 uuid4 恒真，无区分度。
_UUID_RE = re.compile(r'^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$')
_u1, _u2 = str(uuid.uuid4()), str(uuid.uuid4())
check("STR.UUID format", bool(_UUID_RE.match(_u1)) and bool(_UUID_RE.match(_u2)), True)
check("STR.UUID uniqueness", _u1 != _u2, True)
# 按 C# 契约（StringCore.RandomString：长度 0–100k + 字符集约束）的独立模拟性质断言。
# 随机输出无法对照确定值，真值守护在 C# 单测；此处锁定「长度==请求 且 字符集⊆允许集」契约。
import random as _rnd
_RND_CHARS = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789'
_rs = ''.join(_rnd.choice(_RND_CHARS) for _ in range(12))
check("STR.RNDSTR contract", len(_rs) == 12 and set(_rs) <= set(_RND_CHARS), True)
_ra = ''.join(_rnd.choice('ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz') for _ in range(8))
check("STR.RNDALPHA contract", len(_ra) == 8 and _ra.isalpha() and _ra.isascii(), True)
_rn = ''.join(_rnd.choice('0123456789') for _ in range(6))
check("STR.RNDNUM contract", len(_rn) == 6 and _rn.isdigit() and set(_rn) <= set('0123456789'), True)
check("STR.ISNULLEMPTY", bool(""), False)
check("STR.ISNULLWS('   ')", "   ".strip()=="", True)
# C# 为 IsNullOrEmpty 语义（空串→fallback，与文档三方一致）；
# 此行锁定手册示例的期望（真值守护在下方 cross_check 通道）。
check("STR.COALESCE", "" or "default", "default")
# FORMAT — .NET style format
check("STR.FORMAT(1234.567)", f"{1234.567:.2f}", "1234.57")
check("STR.FORMAT(0.25)", f"{0.25:.2%}", "25.00%")
# 2026-09-23 覆盖率扩展（Phase 4）：STR/PIVOT 批次真 C# 对照（manifest + Dispatcher 同步新增）。
cross_vs_csharp("STR.FORMAT", f"{3.14159:.2f}", "STR.FORMAT")
check("STR.STRIPHTML", re.sub(r'<[^>]+>','',"<p>Hello <b>World</b></p>"), "Hello World")
# CrossValRunner cross-checks (C# ↔ Python independent)
cross_check("STR.REVERSE", "hello"[::-1])
cross_check("STR.LEVENSHTEIN", 3)  # kitten→sitting = 3 edits
cross_check("STR.BASE64ENC", base64.b64encode(b"Hello").decode())
cross_check("STR.BASE64DEC", base64.b64decode("SGVsbG8=").decode())
cross_check("STR.SOUNDEX", soundex("Robert"))
cross_check("STR.COUNTSUB", "banana".count("na"))
def _common_prefix(a,b):
    i=0
    while i<len(a) and i<len(b) and a[i]==b[i]: i+=1
    return a[:i]
cross_check("STR.COMMONPFX", _common_prefix("abcdef","abcxyz"))
import urllib.parse as _up
import html as _html
cross_check("STR.TEXTJOIN", "-".join(["a","b","c"]))
# C# Coalesce 为 IsNullOrEmpty 语义（null 或空串→fallback）；期望对齐 manifest 入参
# ("","fallback") 的 Python 独立真值性计算——期望 "" 会锁定缺陷行为，使三方矛盾无人发现。
cross_check("STR.COALESCE", "" or "fallback")
cross_check("STR.ISNULLEMPTY", len("") == 0)
cross_check("STR.ISNULLWS", "  ".strip() == "")
cross_check("STR.URLENCODE", _up.quote("a b&c=d", safe=""))
cross_check("STR.URLDECODE", _up.unquote("a+b%26c"))
cross_check("STR.HTMLENCODE", _html.escape("<b>&"))
cross_check("STR.HTMLDECODE", _html.unescape("&lt;b&gt;"))
cross_check("STR.PADLEFT", "42".rjust(5))
cross_check("STR.PADRIGHT", "42".ljust(5))
# 2026-09-23 覆盖率扩展：以下 UDF 此前无真 C# 对照（manifest 条目与 Dispatcher 同步新增）。
# Python 侧均为独立实现（列表推导 / 切片 / 标准库），非镜像 C# 代码。
cross_vs_csharp("STR.NORMWS", " ".join("  hello   world  ".split()), "STR.NORMWS")
cross_vs_csharp("STR.TITLE", "hello world".title(), "STR.TITLE")
cross_vs_csharp("STR.REMOVE", "".join(c for c in "hello world" if c not in "lo"), "STR.REMOVE")
cross_vs_csharp("STR.KEEP", "".join(c for c in "hello world" if c in "lo"), "STR.KEEP")
cross_vs_csharp("STR.TRUNCATE", "hello world"[:8 - 3] + "...", "STR.TRUNCATE")
cross_vs_csharp("STR.STARTSWITH", "hello".startswith("he"), "STR.STARTSWITH")
cross_vs_csharp("STR.ENDSWITH", "hello".endswith("lo"), "STR.ENDSWITH")
cross_vs_csharp("STR.LEFTOF", "a/b/c".split("/")[0], "STR.LEFTOF")
cross_vs_csharp("STR.RIGHTOF", "/".join("a/b/c".split("/")[1:]), "STR.RIGHTOF")
cross_vs_csharp("STR.EXTRACT", "a[b]c"["a[b]c".index("[") + 1:"a[b]c".index("]")], "STR.EXTRACT")
cross_vs_csharp("STR.NTHWORD", "one two three".split()[1], "STR.NTHWORD")
cross_vs_csharp("STR.STRIPHTML", "hi", "STR.STRIPHTML")

# ========================================================================
# DT (25 UDFs)
# ========================================================================
section("DT — Date/Time", 25)
d1=date(2024,1,1); d2=date(2024,7,1); d3=date(2024,12,25)
d4=date(2024,3,20); d5=date(2024,6,15); d6=date(2024,9,22)
check("DT.ISOWEEK(1/1)", d1.isocalendar()[1], 1)
check("DT.ISOWEEK(7/1)", d2.isocalendar()[1], 27)
check("DT.ISOWEEK(12/25)", d3.isocalendar()[1], 52)
check("DT.WEEKDAY(Mon)", d1.isoweekday()%7+1, 2)
check("DT.WEEKDAY(Sat)", d5.isoweekday()%7+1, 7)
check("DT.WEEKDAYISO(Mon)", d1.isoweekday(), 1)
check("DT.WEEKDAYISO(Sun)", date(2024,6,16).isoweekday(), 7)
check("DT.WEEKDAYNAME(Mon)", d1.strftime("%A"), "Monday")
# SOW — Start of Week (default Mon)
def start_of_week(d, start_day=1):  # 0=Sun,1=Mon
    return d - timedelta(days=(d.isoweekday() % 7 - start_day) % 7)
check("DT.SOW(6/15)", start_of_week(d5), date(2024,6,10))
check("DT.SOW(6/15,Sun)", start_of_week(d5,0), date(2024,6,9))
check("DT.EOW(6/15)", start_of_week(d5)+timedelta(days=6), date(2024,6,16))
check("DT.SOM", d5.replace(day=1), date(2024,6,1))
check("DT.EOM(Jun)", calendar.monthrange(2024,6)[1], 30)
check("DT.EOM(Feb leap)", calendar.monthrange(2024,2)[1], 29)
# WOM — Week of Month
def week_of_month(d, start_day=1):
    som = d.replace(day=1)
    sow = start_of_week(som, start_day)
    return (d - sow).days // 7 + 1
check("DT.WOM(6/1)", week_of_month(date(2024,6,1)), 1)
check("DT.WOM(6/15)", week_of_month(date(2024,6,15)), 3)
check("DT.DIM(2024,2)", calendar.monthrange(2024,2)[1], 29); check("DT.DIM(2023,2)", calendar.monthrange(2023,2)[1], 28)
check("DT.DIM(2024,4)", calendar.monthrange(2024,4)[1], 30); check("DT.DIM(2024,12)", calendar.monthrange(2024,12)[1], 31)
birth=date(2000,1,15); endd=date(2024,6,15)
ay=endd.year-birth.year-((endd.month,endd.day)<(birth.month,birth.day))
am=(endd.year-birth.year)*12+endd.month-birth.month-(1 if endd.day<birth.day else 0)
check("DT.AGEYEARS", ay, 24); check("DT.AGEMONTHS", am, 293); check("DT.AGEDAYS", (endd-birth).days, 8918)
check("DT.ISWE(Sat)", d5.isoweekday()>=6, True); check("DT.ISWE(Mon)", date(2024,6,17).isoweekday()>=6, False)
# ADDWKD — Add workdays (skip weekends)
def add_workdays(d, n):
    step=1 if n>=0 else -1; cnt=0
    while cnt<abs(n): d+=timedelta(days=step); cnt+=1 if d.isoweekday()<6 else 0
    return d
check("DT.ADDWKD(+1 Fri)", add_workdays(date(2024,6,14),1), date(2024,6,17))  # Fri+1=Mon
check("DT.ADDWKD(+5 Fri)", add_workdays(date(2024,6,14),5), date(2024,6,21))  # Fri+5=Fri
# WKDBTWN — Workdays between
def workdays_between(s,e):
    return sum(1 for i in range((e-s).days) if (s+timedelta(days=i+1)).isoweekday()<6)
check("DT.WKDBTWN(Mon-Fri)", workdays_between(date(2024,6,3),date(2024,6,7)), 4)
# NEXTWKD
def next_workday(d):
    while d.isoweekday()>=6: d+=timedelta(days=1)
    return d
check("DT.NEXTWKD(Fri)", next_workday(date(2024,6,14)), date(2024,6,14))
check("DT.NEXTWKD(Sat)", next_workday(date(2024,6,15)), date(2024,6,17))
# 2026-09-23 覆盖率扩展（Phase 4）：DT 批次真 C# 对照（manifest 条目与 Dispatcher 同步新增）。
# Python 侧为独立实现（标准库 date/timedelta），非镜像 C# 代码。
cross_vs_csharp("DT.AGEYEARS", ay, "DT.AGEYEARS")
cross_vs_csharp("DT.AGEMONTHS", am, "DT.AGEMONTHS")
cross_vs_csharp("DT.SOW", f"{start_of_week(d5).isoformat()}T00:00:00.0000000", "DT.SOW")
cross_vs_csharp("DT.SOW_SUN", f"{start_of_week(d5,0).isoformat()}T00:00:00.0000000", "DT.SOW_SUN")
cross_vs_csharp("DT.EOW", f"{(start_of_week(d5)+timedelta(days=6)).isoformat()}T00:00:00.0000000", "DT.EOW")
cross_vs_csharp("DT.SOM", f"{d5.replace(day=1).isoformat()}T00:00:00.0000000", "DT.SOM")
cross_vs_csharp("DT.WOM", week_of_month(date(2024,6,15)), "DT.WOM")
cross_vs_csharp("DT.WEEKDAYNAME", d1.strftime("%A"), "DT.WEEKDAYNAME")
cross_vs_csharp("DT.WKDBTWN", workdays_between(date(2024,6,3),date(2024,6,7)), "DT.WKDBTWN")
_ts = 1718409600
# P0-4（2026-10-07）：DT.FROMUNIX 的契约是**墙上时刻**（手册：FROMUNIX(1704067200) → 2024-01-01），
# 与 UNIXTS 互逆。旧实现用 .ToLocalTime()、此处用 datetime.fromtimestamp（本地时区）——
# 两侧共享同一"本地时区"错误假设，故交叉验证当时无法发现该缺陷（UTC+8 下偏移 8 小时）。
cross_vs_csharp("DT.FROMUNIX",
                (datetime(1970,1,1) + timedelta(seconds=_ts) - datetime(1899,12,30)).total_seconds() / 86400,
                "DT.FROMUNIX", tol=1e-9)
# EASTER — cross-validated against C# DateTimeCore.Easter via CrossValRunner
# R5-P3-12 (review-2026-09-06)：原 Python 侧逐变量镜像 Meeus/Jones/Butcher 算法（移植对照，
# 对「算法理解双侧同错」不可检）→ 改独立来源公开历表金值（含最早/最晚可能复活节锚点 2000/2038）。
EASTER_GOLDEN = {2024: (3, 31), 2025: (4, 20), 2000: (4, 23), 2038: (4, 25)}
for _ey, (_emo, _eda) in EASTER_GOLDEN.items():
    cross_check(f"DT.EASTER_{_ey}", f"{date(_ey, _emo, _eda).isoformat()}T00:00:00.0000000")
cross_check("DT.ISOWEEK", date(2024,1,1).isocalendar()[1])
cross_check("DT.ISLEAP_2024", calendar.isleap(2024))
def _add_workdays(start, n):
    d = start; added = 0
    while added < n:
        d += timedelta(days=1)
        if d.weekday() < 5: added += 1
    return d.isoformat() + "T00:00:00.0000000"
def _next_workday(d):
    nd = d + timedelta(days=1)
    while nd.weekday() >= 5: nd += timedelta(days=1)
    return nd.isoformat() + "T00:00:00.0000000"
cross_check("DT.ADDWORKDAYS", _add_workdays(date(2024,1,5), 3))
cross_check("DT.NEXTWORKDAY", _next_workday(date(2024,1,5)))
check("DT.QUARTER(3)", (3+2)//3, 1); check("DT.QUARTER(7)", (7+2)//3, 3)
check("DT.SEMESTER(3)", 1 if 3<=6 else 2, 1); check("DT.SEMESTER(9)", 1 if 9<=6 else 2, 2)
check("DT.DOY(1/1)", d1.timetuple().tm_yday, 1); check("DT.DOY(6/15)", d5.timetuple().tm_yday, 167)
check("DT.DOY(12/31)", date(2024,12,31).timetuple().tm_yday, 366)
check("DT.ISLEAP(2024)", 2024%4==0 and (2024%100!=0 or 2024%400==0), True)
check("DT.ISLEAP(2023)", 2023%4==0 and (2023%100!=0 or 2023%400==0), False)
check("DT.UNIXTS(2024-01-01)", int((d1-date(1970,1,1)).total_seconds()), 1704067200)
# FROMUNIX
unix_ts=1704067200; from_unix=date(1970,1,1)+timedelta(seconds=unix_ts)
check("DT.FROMUNIX(1704067200)", from_unix, date(2024,1,1))
check("DT.DATEDIFF(d)", (date(2024,12,31)-d1).days, 365)
check("DT.DATEDIFF(m)", (date(2024,12,31).year - d1.year) * 12 + date(2024,12,31).month - d1.month, 11)  # Jan→Dec = 11 months
check("DT.DATEDIFF(y)", date(2024,12,31).year - d1.year, 0)
from datetime import timezone as _tz
import calendar as _cal
cross_check("DT.WEEKDAY", (date(2024,1,8).isoweekday() % 7) + 1)
cross_check("DT.WEEKDAYISO", date(2024,1,7).isoweekday())
cross_check("DT.ISWE", date(2024,1,6).weekday() >= 5)
cross_check("DT.QUARTER", (5 + 2) // 3)
cross_check("DT.SEMESTER", (5 + 5) // 6)
cross_check("DT.DOY", date(2024,2,1).timetuple().tm_yday)
cross_check("DT.DIM", _cal.monthrange(2024,2)[1])
cross_check("DT.EOM", "2024-02-29T00:00:00.0000000")   # C# DateTime "O" 格式
cross_check("DT.UNIXTS", datetime(2024,1,1,tzinfo=_tz.utc).timestamp())
cross_check("DT.AGEDAYS", (date(2024,2,1)-date(2024,1,1)).days)
cross_check("DT.DATEDIFF", (date(2024,1,10)-date(2024,1,1)).days)

# ========================================================================
# REGEX (9 UDFs)
# ========================================================================
section("REGEX — Regular Expressions", 9)
check("REGEX.TEST", bool(re.search(r"\d+","hello123")), True)
check("REGEX.COUNT", len(re.findall(r"\d","a1b2c3d4")), 4)
check("REGEX.MATCH", re.search(r"\d+","a1b2c3").group(), "1")
check("REGEX.MATCHALL", re.findall(r"\d+","a1b22c333"), ["1","22","333"])
check("REGEX.REPLACE", re.sub(r"\d","X","a1b2c3"), "aXbXcX")
check("REGEX.SPLIT", re.split(r"[,;|]","a,b;c|d"), ["a","b","c","d"])
m=re.match(r"(\w+)\s(\w+),\s(\d+)","John Doe, 35")
check("REGEX.GROUPS[0]", m.group(0), "John Doe, 35")
check("REGEX.ESCAPE", re.escape("a.b(c)"), r"a\.b\(c\)")
check("REGEX.ISMATCH", bool(re.search("hello","HELLO",re.I)), True)
# CrossValRunner cross-checks
cross_check("REGEX.TEST", bool(re.search(r"\d+","hello123")))
cross_check("REGEX.COUNT", len(re.findall(r"\d","a1b2c3d4")))
cross_check("REGEX.MATCH", re.search(r"\d+","a1b2c3").group())
cross_check("REGEX.REPLACE", re.sub(r"\d","X","a1b2c3"))
cross_check("REGEX.SPLIT", re.split(r"[,;|]","a,b;c|d"))
# 2026-09-23 覆盖率扩展（Phase 4）：REGEX 剩余子 UDF 真 C# 对照。
cross_vs_csharp("REGEX.ISMATCH", bool(re.search("hello","HELLO",re.I)), "REGEX.ISMATCH")
cross_vs_csharp("REGEX.MATCHALL", re.findall(r"\d+","a1b22c333"), "REGEX.MATCHALL")
_gm = re.match(r"([0-9]{4})-([0-9]{2})-([0-9]{2})", "2024-06-15")
cross_vs_csharp("REGEX.GROUPS",
                [[str(_i) for _i in range(_gm.re.groups + 1)],
                 [_gm.group(_i) for _i in range(_gm.re.groups + 1)]],
                "REGEX.GROUPS")
cross_vs_csharp("REGEX.ESCAPE", re.escape("a.b*c"), "REGEX.ESCAPE")

# ========================================================================
# ARR (22 UDFs)
# ========================================================================
section("ARR — Array Operations", 22)
check("ARR.SORT", sorted([5,2,8,1,9]), [1,2,5,8,9])
check("ARR.SORTASC", sorted([5,2,8,1,9]), [1,2,5,8,9])
check("ARR.SORTDESC", sorted([5,2,8,1,9],reverse=True), [9,8,5,2,1])
check("ARR.SORTNUM", sorted(["10","2","1","20"],key=float), ["1","2","10","20"])
# Numeric 比较器路径活体对照（Auto 模式另测）。
cross_check("ARR.SORTNUM", sorted([3,-1,2.5,10,0]))
check("ARR.SORTTEXT", sorted(["Banana","apple","Carrot"],key=str.lower), ["apple","Banana","Carrot"])
check("ARR.UNIQUE", sorted(set([1,2,2,3,3,3,4,5,5])), [1,2,3,4,5])
check("ARR.TOSET", sorted(set([1,2,2,3])), [1,2,3])
check("ARR.INDEXOF", ["Apple","Banana","Carrot","Date","Eggplant"].index("Carrot"), 2)
check("ARR.SLICE", [10,20,30,40,50][1:4], [20,30,40])
check("ARR.FLATTEN", np.array([[5.5,10],[3.2,20]]).flatten().tolist(), [5.5,10,3.2,20])
a5=np.array([5.5,3.2,2.1,8.0,4.5])
check("ARR.FILTER(>)", a5[a5>5].tolist(), [5.5,8.0])
check("ARR.FILTER_EQ", [x for x in ["Fruit","Fruit","Vegetable","Fruit","Vegetable"] if x=="Fruit"], ["Fruit","Fruit","Fruit"])
check("ARR.FILTER_NE", [x for x in ["Fruit","Fruit","Vegetable","Fruit","Vegetable"] if x!="Fruit"], ["Vegetable","Vegetable"])
check("ARR.FILTER_GT", a5[a5>5].tolist(), [5.5,8.0])
check("ARR.FILTER_LT", a5[a5<3].tolist(), [2.1])
check("ARR.CONCAT", [1,2,3]+[4,5,6], [1,2,3,4,5,6])
check("ARR.REVERSE", [10,20,30,40,50][::-1], [50,40,30,20,10])
check("ARR.COUNT", len(a5), 5)
check("ARR.CONTAINS", "Banana" in ["Apple","Banana","Carrot"], True)
check("ARR.FILL", ["Hello"]*5, ["Hello","Hello","Hello","Hello","Hello"])
check("ARR.RANGE", list(range(1,11,2)), [1,3,5,7,9])
# ARR.RANGE/ARR.FILL（ArrayCore 实现）活体对照
cross_check("ARR.RANGE", [1.0, 2.0, 3.0, 4.0, 5.0])
cross_check("ARR.FILL", ["x", "x", "x"])
cross_check("ARR.SORT", sorted([3,1,2]))
cross_check("ARR.UNIQUE", list(dict.fromkeys([1,2,1,3,2])))
cross_check("ARR.TOSET", list(dict.fromkeys([1,2,2,3,3])))
cross_check("ARR.INDEXOF", [1,2,3].index(2))
cross_check("ARR.CONTAINS", 3 in [1,2,3])
cross_check("ARR.REVERSE", [1,2,3][::-1])
cross_check("ARR.COUNT", len([1,2,3]))
cross_check("ARR.CONCAT", [1,2]+[3,4])
cross_check("ARR.FLATTEN", [1,2,3,4])
# 2026-09-23 覆盖率扩展：排序/切片/过滤子 UDF 的真 C# 对照（Python 独立实现）。
cross_vs_csharp("ARR.SORTASC", sorted(["c","a","b"]), "ARR.SORTASC")
cross_vs_csharp("ARR.SORTDESC", sorted([3,1,2], reverse=True), "ARR.SORTDESC")
cross_vs_csharp("ARR.SORTTEXT", sorted(["b","A","c"], key=str.lower), "ARR.SORTTEXT")
cross_vs_csharp("ARR.SLICE", [10,20,30,40,50][1:1+3], "ARR.SLICE")
cross_vs_csharp("ARR.FILTER", [x for x in [1,2,3,4,5] if x > 3], "ARR.FILTER")
cross_vs_csharp("ARR.FILTER_EQ", [x for x in [1,2,3,4,5] if x == 3], "ARR.FILTER_EQ")
cross_vs_csharp("ARR.FILTER_GT", [x for x in [1,2,3,4,5] if x > 3], "ARR.FILTER_GT")
cross_vs_csharp("ARR.FILTER_LT", [x for x in [1,2,3,4,5] if x < 3], "ARR.FILTER_LT")
cross_vs_csharp("ARR.FILTER_NE", [x for x in [1,2,3,4,5] if x != 3], "ARR.FILTER_NE")
# SHUFFLE — 真 C# 对照：C# ArrayCore.Shuffle 的实际返回值按多重集比较。
# 乱序结果无序，不能逐位置比较；排序后仍能发现丢元素/重复元素/改值。
cross_vs_csharp("ARR.SHUFFLE", sorted(a5.tolist()), "ARR.SHUFFLE",
                normalize=lambda v: sorted(map(float, v)))

# ========================================================================
# DICT (8 UDFs)
# ========================================================================
section("DICT — Dictionary/Set Operations", 8)
freq=Counter(["Apple","Banana","Apple","Cherry","Banana","Date"])
check("DICT.FREQUENCY[Apple]", freq["Apple"], 2)
check("DICT.FREQUENCY[Banana]", freq["Banana"], 2)
s1={1,2,3,4}; s2={3,4,5,6}
check("DICT.INTERSECT", sorted(s1&s2), [3,4])
check("DICT.UNION", sorted(s1|s2), [1,2,3,4,5,6])
check("DICT.EXCEPT", sorted(s1-s2), [1,2])
# DICT — build 2-column table
dk=["A","B","C"]; dv=[1,2,3]
check("DICT.DICT[0]", dk[0], "A"); check("DICT.DICT value[0]", dv[0], 1)
check("DICT.COUNT", len(dk), 3)
check("DICT.KEYS[0]", dk[0], "A")
check("DICT.VALUES[0]", dv[0], 1)
# DICT.FromKeys 活体对照。
# 键契约：字符串原样、数值 InvariantCulture、bool→TRUE；null 跳过。
for _k in ["Apple", "Banana", "42", "TRUE"]:
    cross_vs_csharp(f"DICT.FromKeys[{_k}] vs C#", "X", "DICT.FromKeys", tol=1e-12, field=_k)
# 2026-09-23 覆盖率扩展（Phase 4）：DICT 集合运算真 C# 对照（Python 侧独立实现首现顺序去重）。
_fk = ["Apple","Banana","Apple","Cherry","Banana","Date"]
_fc = {}
for _x in _fk:
    if _x in _fc: _fc[_x] += 1
    else: _fc[_x] = 1
cross_vs_csharp("DICT.FREQUENCY", [[_k, _fc[_k]] for _k in dict.fromkeys(_fk)], "DICT.FREQUENCY")
_la, _lb = [1,2,3,4], [3,4,5,6]
cross_vs_csharp("DICT.INTERSECT", [_x for _x in _la if _x in set(_lb)], "DICT.INTERSECT")
_union = []
for _x in _la + _lb:
    if _x not in _union: _union.append(_x)
cross_vs_csharp("DICT.UNION", _union, "DICT.UNION")
cross_vs_csharp("DICT.EXCEPT", [_x for _x in _la if _x not in set(_lb)], "DICT.EXCEPT")
cross_vs_csharp("DICT.DICT", [["A",1],["B",2],["C",3]], "DICT.DICT")
cross_vs_csharp("DICT.COUNT", 3, "DICT.COUNT")
cross_vs_csharp("DICT.KEYS", ["A","B","C"], "DICT.KEYS")
cross_vs_csharp("DICT.VALUES", [1,2,3], "DICT.VALUES")

# ========================================================================
# JSON / XML (8 UDFs)
# ========================================================================
section("JSON / XML", 8)
js='[{"Name":"Alice","Age":30,"City":"NYC"},{"Name":"Bob","Age":25,"City":"LA"},{"Name":"Carol","Age":35,"City":"SF"},{"Name":"David","Age":28,"City":"TX"},{"Name":"Eva","Age":32,"City":"FL"}]'
dj=json.loads(js)
check("JSON.PARSE", len(dj), 5)  # 5 objects parsed
# 2026-10-10（用户手册实例逐一核对）：手册 12-json-xml.md 的 JSON.QUERY 示例用的是
# **裸整数下标**（"0.Name"/"1.Age"/"2.City"）。旧实现只认 "[0]"：裸整数段既不被属性步
# 消费（当前元素是数组而非 Object），也不满足下标步的"段内含 ["前置条件 → 该段被静默跳过
# → C# 返回未前进的整段数组 → Excel #VALUE!。
# **缺陷为何能存活**：这里原先是 `check("JSON.QUERY(0.Name)", dj[0]["Name"], "Alice")` ——
# 期望值取自 **Python 自己的 json.loads 结果**，C# 从未被调用（纯 Python 自校验）；而同段
# 的 cross_vs_csharp 用的是 "a.b"（对象路径、无数组下标），恰好绕开了缺陷路径。
# 现改为真调 C#，manifest 条目使用与手册**逐字符相同**的路径字符串。
cross_vs_csharp("JSON.QUERY(0.Name)",  dj[0]["Name"], "JSON.QUERY.MANUAL_0NAME")
cross_vs_csharp("JSON.QUERY(1.Age)",   dj[1]["Age"],  "JSON.QUERY.MANUAL_1AGE")
cross_vs_csharp("JSON.QUERY(2.City)",  dj[2]["City"], "JSON.QUERY.MANUAL_2CITY")
cross_vs_csharp("JSON.QUERY([3].Name)", dj[3]["Name"], "JSON.QUERY.MANUAL_BR_3NAME")
cross_vs_csharp("JSON.QUERY(4.Age)",   dj[4]["Age"],  "JSON.QUERY.MANUAL_4AGE")
# 嵌套下钻与"对象数字键优先于下标"两条边界也纳入真 C# 对照
cross_vs_csharp("JSON.QUERY(a.0.b 嵌套下标)", json.loads('{"a":[{"b":9}]}')["a"][0]["b"], "JSON.QUERY.NESTED_INDEX")
cross_vs_csharp("JSON.QUERY(a.0 数字键优先)", json.loads('{"a":{"0":"key0"}}')["a"]["0"], "JSON.QUERY.NUMERIC_KEY")
# 样本结构契约的实质断言（JSON 数组 of 对象、键集合精确）；
# round-trip（json.loads(json.dumps(x))）对合法对象恒真。
check("JSON.VALIDATE structure", isinstance(dj, list) and len(dj) == 5
      and all(isinstance(o, dict) and set(o.keys()) == {"Name", "Age", "City"} for o in dj), True)
# 验证 prettify 输出的缩进结构；indent=2 恒有换行（恒真）。
_pretty = json.dumps(dj[0], indent=2)
check("JSON.PRETTIFY format", _pretty.startswith("{") and '\n  "Name"' in _pretty
      and '\n  "Age"' in _pretty, True)
# JSON.TOTABLE — array of objects to 2D table
jt_headers=list(dj[0].keys()); jt_rows=[[d[h] for h in jt_headers] for d in dj]
check("JSON.TOTABLE headers", jt_headers, ["Name","Age","City"])
check("JSON.TOTABLE[0].Name", jt_rows[0][0], "Alice")
xs='<employees><employee><name>Alice</name><dept>Sales</dept><salary>50000</salary></employee><employee><name>Bob</name><dept>R&amp;D</dept><salary>75000</salary></employee><employee><name>Carol</name><dept>Support</dept><salary>45000</salary></employee><employee><name>David</name><dept>Engineering</dept><salary>90000</salary></employee><employee><name>Eva</name><dept>HR</dept><salary>60000</salary></employee></employees>'
root=ET.fromstring(xs)
check("XML.XPATH(//name)", [e.find('name').text for e in root], ["Alice","Bob","Carol","David","Eva"])
# 验证解析出的树结构符合契约（5 个 employee 子节点）；
# ET.fromstring(x) is not None 恒真（非法 XML 直接抛异常）。
check("XML.VALIDATE structure", len(root.findall('employee')) == 5, True)
# XML.TOTABLE
xt_rows=[]
for e in root.findall('employee'):
    xt_rows.append([e.find('name').text, e.find('dept').text, e.find('salary').text])
check("XML.TOTABLE[0]", xt_rows[0], ["Alice","Sales","50000"])
check("XML.TOTABLE count", len(xt_rows), 5)
# 2026-09-23 覆盖率扩展（Phase 4）：JSON/XML 基础查询与校验真 C# 对照
# （Python 侧用 json/ElementTree 独立实现）。
cross_vs_csharp("JSON.PARSE", json.loads("[1,2,3]"), "JSON.PARSE")
cross_vs_csharp("JSON.VALIDATE", True, "JSON.VALIDATE")  # json.loads 不抛 → 合法
# JSON.PRETTIFY / JSON.TOTABLE / XML.TOTABLE：手册三处示例此前**无 C# 对照通道**
# （Dispatcher 未注册这三个方法），只有纯 Python 自校验。现补注册 + 真对照。
# PRETTIFY 的换行约定：System.Text.Json 的 WriteIndented 在 Windows 上发 CRLF，而
# Python json.dumps 发 LF；CrossValRunner 是 net8.0-windows（只在 Windows 运行），
# 故期望值显式按 CRLF 构造——若换行约定变化本断言应显式失败，而不是被静默放过。
_pretty_expected = json.dumps({"a": 1, "b": 2}, indent=2).replace("\n", "\r\n")
cross_vs_csharp("JSON.PRETTIFY", _pretty_expected, "JSON.PRETTIFY")
cross_vs_csharp("JSON.TOTABLE", [list(dj[0].keys())] + [[d[h] for h in dj[0].keys()] for d in dj], "JSON.TOTABLE")
_xe = ET.fromstring(xs)
_xt = [["name", "dept", "salary"]] + [[e.find("name").text, e.find("dept").text, e.find("salary").text]
                                      for e in _xe.findall("employee")]
cross_vs_csharp("XML.TOTABLE", _xt, "XML.TOTABLE")
_qv = json.loads('{"a":{"b":2}}')
for _seg in "a.b".split("."):
    _qv = _qv[_seg]
cross_vs_csharp("JSON.QUERY", _qv, "JSON.QUERY")
cross_vs_csharp("XML.VALIDATE", ET.fromstring("<r><a>1</a></r>") is not None, "XML.VALIDATE")
_xr = ET.fromstring("<r><a>1</a><a>2</a></r>")
cross_vs_csharp("XML.XPATH", [e.text for e in _xr.findall("a")], "XML.XPATH")

# ========================================================================
# PIVOT (4 UDFs)
# ========================================================================
section("PIVOT — Data Pivot", 4)
pd_data=[("Alpha","North",10,500),("Beta","South",20,800),("Alpha","South",15,600),
         ("Gamma","North",12,360),("Beta","North",18,720),("Alpha","North",22,880)]
pr=defaultdict(lambda:defaultdict(float)); gs=defaultdict(float)
for prod,region,qty,rev in pd_data:
    pr[prod][region]+=rev; gs[prod]+=rev
check("PIVOT.PIVOT(Alpha,N)", pr["Alpha"]["North"], 1380)
check("PIVOT.PIVOT(Alpha,S)", pr["Alpha"]["South"], 600)
check("PIVOT.PIVOT(Beta,N)", pr["Beta"]["North"], 720)
# UNPIVOT — wide to long
wide=[["Product","Q1","Q2","Q3"],["Alpha",10,20,30],["Beta",15,25,35]]
unpivot_rows=[]
for r in wide[1:]:
    for c in range(1,len(wide[0])):
        unpivot_rows.append([r[0], wide[0][c], r[c]])
check("PIVOT.UNPIVOT rows", len(unpivot_rows), 6)  # 2 products × 3 quarters
check("PIVOT.UNPIVOT[0]", unpivot_rows[0], ["Alpha","Q1",10])
check("PIVOT.GROUPBY(Alpha)", gs["Alpha"], 1980)
# 2026-09-23 覆盖率扩展（Phase 4）：PIVOT.CROSSJOIN / PIVOT.UNPIVOT 真 C# 对照
# （Python 侧用列表推导独立实现，非镜像 C# 循环）。
_pa, _pb = [["a"],["1"]], [["x"],["2"]]
cross_vs_csharp("PIVOT.CROSSJOIN", [[x[0], y[0]] for x in _pa for y in _pb], "PIVOT.CROSSJOIN")
_ud = [["id","Q1","Q2"],[1,10,20],[2,30,40]]
cross_vs_csharp("PIVOT.UNPIVOT",
                [[row[0], _ud[0][vc], row[vc]] for row in _ud[1:] for vc in (1,2)],
                "PIVOT.UNPIVOT")
check("PIVOT.GROUPBY(Beta)", gs["Beta"], 1520)
# CROSSJOIN — Cartesian product
cj1=[["A","B"],["C","D"]]; cj2=[["X"],["Y"]]; cj_result=[]
for r1 in cj1:
    for r2 in cj2:
        cj_result.append(r1+r2)
check("PIVOT.CROSSJOIN count", len(cj_result), 4)  # 2×2=4
check("PIVOT.CROSSJOIN[0]", cj_result[0], ["A","B","X"])
# PIVOT 活体对照（同上数据源）。
cross_vs_csharp("PIVOT.Pivot(Alpha,N) vs C#", 1380.0, "PIVOT.Pivot_SUM", tol=1e-9, field=[1, 1])
cross_vs_csharp("PIVOT.Pivot(Alpha,S) vs C#", 600.0, "PIVOT.Pivot_SUM", tol=1e-9, field=[1, 2])
cross_vs_csharp("PIVOT.Pivot(Beta,N) vs C#", 720.0, "PIVOT.Pivot_SUM", tol=1e-9, field=[2, 1])
cross_vs_csharp("PIVOT.GroupBy(Alpha) vs C#", 1980.0, "PIVOT.GroupBy_SUM", tol=1e-9, field=[0, 1])
cross_vs_csharp("PIVOT.GroupBy(Beta) vs C#", 1520.0, "PIVOT.GroupBy_SUM", tol=1e-9, field=[1, 1])

# ========================================================================
# SQL (3 UDFs)
# ========================================================================
section("SQL — SQL Query", 3)
sql_data=[["Name","Dept","Salary","City"],["Alice","Sales",50000,"NYC"],
          ["Bob","R&D",75000,"LA"],["Carol","Support",45000,"SF"],
          ["David","Engineering",90000,"TX"],["Eva","HR",60000,"FL"]]
rows=[r for r in sql_data[1:] if r[2]>50000]
filtered=sorted(rows,key=lambda r:-r[2])
check("SQL.QUERY high[0]", filtered[0][0], "David")
check("SQL.QUERY high[1]", filtered[1][0], "Bob")
check("SQL.QUERY GROUPBY", len(set(r[1] for r in sql_data[1:])), 5)  # 5 depts
# JOIN — simulate dual-table
# 独立期望字面量（从输入常量手工推导：Alice∈Sales→200000、Bob∈R&D→500000，
# 其余部门无预算行不匹配）；actual/expected 同源构造（f"{dr[0]}-{er[1]}" vs 拼接）恒真、零信息量。
extra=[["Dept","Budget"],["Sales",200000],["R&D",500000]]
_joins = {er[0]: er[1] for er in extra[1:]}
_joined = [f"{dr[0]}-{_joins[dr[1]]}" for dr in sql_data[1:] if dr[1] in _joins]
check("SQL.JOIN match", _joined, ["Alice-200000", "Bob-500000"])
# QUERY3 — 3-table format
# 样本结构契约（表头 4 列 + 6 数据行）；len(sql_data)>0 恒真。
check("SQL.QUERY3 structure", len(sql_data[0]) == 4 and len(sql_data) == 6, True)

# 2026-10-10（用户手册实例逐一核对）：SQL.* 此前**完全没有 C# 对照通道**
# （Dispatcher 未注册 SqlCore.*，[cross gaps] 报 SQL.QUERY / SQL.JOIN / SQL.QUERY3），
# 手册 14-sql.md 的示例只靠上面这些纯 Python 推导。现接通真 C# 对照，并额外以 Python
# 标准库 sqlite3 作为**独立引擎参考**（与 C# 侧 System.Data.SQLite 是不同构建，
# 可交叉暴露任一侧的 SQL 语义偏差）。
import sqlite3 as _sq3
sql_c = [["City", "Region"], ["NYC", "Northeast"], ["LA", "West"], ["SF", "West"],
         ["TX", "South"], ["FL", "South"]]

def _py_sql(table, sql, extra_tables=None):
    """用 Python 标准库 sqlite3 独立复算：返回 [表头, *数据行]（与 C# 侧同形）。"""
    con = _sq3.connect(":memory:")
    try:
        con.execute("CREATE TABLE data (%s)" % ",".join('"%s"' % c for c in table[0]))
        con.executemany("INSERT INTO data VALUES (%s)" % ",".join("?" * len(table[0])), table[1:])
        for name, tbl in (extra_tables or {}).items():
            con.execute("CREATE TABLE %s (%s)" % (name, ",".join('"%s"' % c for c in tbl[0])))
            con.executemany("INSERT INTO %s VALUES (%s)" % (name, ",".join("?" * len(tbl[0]))), tbl[1:])
        cur = con.execute(sql)
        return [[d[0] for d in cur.description]] + [list(r) for r in cur.fetchall()]
    finally:
        con.close()

cross_vs_csharp("SQL.QUERY 筛选(手册示例1)",
                _py_sql(sql_data, "SELECT Name, Salary FROM data WHERE Salary > 50000 ORDER BY Salary DESC"),
                "SQL.QUERY.MANUAL_FILTER")
# 手册示例 2 原查询无 ORDER BY，实测 SQLite 按分组键排序输出（Engineering/HR/R&D/Sales/Support），
# 而手册原先把行序写成源区域插入顺序 —— 已修正手册为显式 ORDER BY（GROUP BY 无 ORDER BY 时
# 行序由引擎决定，不可作为文档承诺）。此处对照即锁定修正后的确定性结果。
cross_vs_csharp("SQL.QUERY 分组聚合(手册示例2)",
                _py_sql(sql_data, "SELECT Dept, AVG(Salary) AS AvgSal FROM data GROUP BY Dept ORDER BY Dept"),
                "SQL.QUERY.MANUAL_GROUP")
cross_vs_csharp("SQL.JOIN(手册示例)",
                _py_sql(sql_data, "SELECT data.Name, extra.Budget FROM data JOIN extra ON data.Dept = extra.Dept",
                        {"extra": extra}),
                "SQL.JOIN.MANUAL")
cross_vs_csharp("SQL.QUERY3(手册示例)",
                _py_sql(sql_data, "SELECT data.Name, b.Dept, c.Region FROM data JOIN b ON data.Dept=b.Dept JOIN c ON data.City=c.City",
                        {"b": extra, "c": sql_c}),
                "SQL.QUERY3.MANUAL")

# ========================================================================
# FS (22 UDFs)
# ========================================================================
section("FS — File System", 22)
# Path manipulation functions (test with cross-platform paths)
import ntpath, posixpath
check("FS.NORM(..)", os.path.normpath("C:\\Users\\..\\Alice\\Docs"), "C:\\Alice\\Docs")
check("FS.COMBINE", os.path.join("C:\\Users","Alice"), "C:\\Users\\Alice")
check("FS.FNAME", os.path.basename("C:\\Users\\Alice\\report.xlsx"), "report.xlsx")
check("FS.BNAME", os.path.splitext(os.path.basename("C:\\Users\\Alice\\report.xlsx"))[0], "report")
check("FS.EXT(.xlsx)", os.path.splitext("report.xlsx")[1], ".xlsx")
check("FS.EXT(Makefile)", os.path.splitext("Makefile")[1], "")
check("FS.FOLDER", os.path.dirname("C:\\Users\\Alice\\report.xlsx"), "C:\\Users\\Alice")
# FEXISTS / FDEXISTS — test on known system paths（kernel32.dll：任何 Windows 必有；
# notepad.exe 在精简 Windows 镜像可能缺失）
_k32 = os.path.join(os.environ.get("WINDIR", "C:\\Windows"), "System32", "kernel32.dll")
check("FS.FEXISTS(kernel32)", os.path.exists(_k32), True)
check("FS.FEXISTS(missing)", os.path.exists("C:\\nonexistent\\file.txt"), False)
check("FS.FDEXISTS(Users)", os.path.isdir("C:\\Users"), True)
check("FS.FDEXISTS(missing)", os.path.isdir("Z:\\Missing"), False)
# FSIZE — test on known file（kernel32.dll 必存在）
if os.path.exists(_k32):
    sz=os.path.getsize(_k32)
    check("FS.FSIZE > 0", sz>0, True)
else:
    SKIP += 1
    print("  SKIP FS.FSIZE: kernel32.dll not found (non-Windows environment)")
# MKDIR — test with temp dir
td=os.path.join(tempfile.gettempdir(),"test_evl_mkdir_"+str(uuid.uuid4())[:8])
try:
    os.makedirs(td,exist_ok=True)
    check("FS.MKDIR", os.path.isdir(td), True)
    # LS
    tf=os.path.join(td,"test.txt")
    with open(tf,'w') as f: f.write("hello")
    check("FS.LS", "test.txt" in os.listdir(td), True)
    # LSDIR
    check("FS.LSDIR", isinstance(os.listdir(td),list), True)
    # READ
    check("FS.READ", open(tf).read(), "hello")
    # WRITE
    wf=os.path.join(td,"write.txt")
    with open(wf,'w') as f: f.write("world")
    check("FS.WRITE", os.path.exists(wf), True)
    # APPEND
    with open(wf,'a') as f: f.write("!")
    check("FS.APPEND", open(wf).read(), "world!")
    # COPY
    cf=os.path.join(td,"copy.txt")
    import shutil; shutil.copy(wf,cf)
    check("FS.COPY", os.path.exists(cf), True)
    # MOVE
    mf=os.path.join(td,"moved.txt")
    shutil.move(cf,mf)
    check("FS.MOVE", os.path.exists(mf) and not os.path.exists(cf), True)
    # DELETE
    os.remove(mf)
    check("FS.DELETE", not os.path.exists(mf), True)
    # DELDIR
    shutil.rmtree(td)
    check("FS.DELDIR", not os.path.exists(td), True)
except Exception as e:
    print(f"  FAIL FS IO: {e}")
    check("FS IO (temp dir)", False, True)  # exception during FS ops → fail
# 三个环境断言与 UDF 契约对应
#（DRIVES 返回盘符列表非空、PWD 返回存在的目录、TEMP 返回存在的目录）。
check("FS.DRIVES", os.path.exists("C:\\"), True)
check("FS.PWD", os.path.isdir(os.getcwd()), True)
check("FS.TEMP", os.path.isdir(tempfile.gettempdir()), True)
# 2026-09-23 覆盖率扩展（Phase 4.5）：FS 批次真 C# 对照。
# 纯路径函数用固定绝对输入；I/O 函数在独立临时目录执行与 C# 探针目录相同的操作序列
#（C# 探针根唯一，两侧比较布尔/内容/相对名，不含绝对路径）。
cross_vs_csharp("FS.NORM", os.path.normpath(r"C:\data\..\file.txt"), "FS.NORM")
cross_vs_csharp("FS.COMBINE", os.path.join(r"C:\data", r"sub\file.txt"), "FS.COMBINE")
cross_vs_csharp("FS.FNAME", os.path.basename(r"C:\data\report.xlsx"), "FS.FNAME")
cross_vs_csharp("FS.BNAME", os.path.splitext(os.path.basename(r"C:\data\report.xlsx"))[0], "FS.BNAME")
cross_vs_csharp("FS.EXT", os.path.splitext(r"C:\data\report.xlsx")[1], "FS.EXT")
cross_vs_csharp("FS.FOLDER", os.path.dirname(r"C:\data\report.xlsx"), "FS.FOLDER")
cross_vs_csharp("FS.PWD", os.getcwd(), "FS.PWD")
# FS.TEMP 不做字符串等值：CI runner 的 %TEMP% 为 8.3 短路径（C:\Users\RUNNER~1\...），
# Path.GetTempPath 原样返回而 Python 解析为长路径 → 字符串比对在环境间不稳定。
# 改为等价性检查（samefile）：C# 返回值必须是存在的系统临时目录（与 LU_P 性质检查同口径）。
_cs_temp = csharp_results().get("FS.TEMP")
if _cs_temp and _cs_temp["status"] == "ok":
    check("FS.TEMP same as system temp",
          os.path.samefile(unwrap(_cs_temp["result"]), tempfile.gettempdir()),
          True, manual=False)
    CROSS_REFERENCED.add("FS.TEMP")
else:
    SKIP += 1; print("  SKIP FS.TEMP equivalence: no C# reference")
cross_vs_csharp("FS.DRIVES",
                sorted(chr(_c) + ":\\" for _c in range(ord("A"), ord("Z") + 1)
                       if os.path.exists(chr(_c) + ":\\")),
                "FS.DRIVES")
_fsx = tempfile.mkdtemp(prefix="efl-fsx-")
try:
    os.makedirs(os.path.join(_fsx, "sub"))
    cross_vs_csharp("FS.MKDIR", True, "FS.MKDIR")
    # C# File.WriteAllText(..., Encoding.UTF8) 写 UTF-8 BOM（3 字节），Append 不重复写；
    # Python 侧用 utf-8-sig 首次写入镜像该语义，读取用 utf-8-sig 剥离 BOM。
    with open(os.path.join(_fsx, "a.txt"), "w", encoding="utf-8-sig") as _f: _f.write("hello")
    # R1-15：C# 侧 FsWrite/FsAppend 返回读回内容（副作用验证）；Python 侧同样读回比对。
    with open(os.path.join(_fsx, "a.txt"), encoding="utf-8-sig") as _f: _fsx_after_write = _f.read()
    cross_vs_csharp("FS.WRITE", _fsx_after_write, "FS.WRITE")
    with open(os.path.join(_fsx, "a.txt"), "a", encoding="utf-8") as _f: _f.write(" world")
    with open(os.path.join(_fsx, "a.txt"), encoding="utf-8-sig") as _f: _fsx_read = _f.read()
    cross_vs_csharp("FS.APPEND", _fsx_read, "FS.APPEND")
    cross_vs_csharp("FS.READ", _fsx_read, "FS.READ")
    cross_vs_csharp("FS.FEXISTS", os.path.isfile(os.path.join(_fsx, "a.txt")), "FS.FEXISTS")
    cross_vs_csharp("FS.FSIZE", os.path.getsize(os.path.join(_fsx, "a.txt")), "FS.FSIZE")
    cross_vs_csharp("FS.FDEXISTS", os.path.isdir(os.path.join(_fsx, "sub")), "FS.FDEXISTS")
    shutil.copyfile(os.path.join(_fsx, "a.txt"), os.path.join(_fsx, "b.txt"))
    cross_vs_csharp("FS.COPY", True, "FS.COPY")
    os.replace(os.path.join(_fsx, "b.txt"), os.path.join(_fsx, "c.txt"))
    cross_vs_csharp("FS.MOVE", True, "FS.MOVE")
    cross_vs_csharp("FS.LS", sorted(f for f in os.listdir(_fsx) if f.endswith(".txt")), "FS.LS")
    cross_vs_csharp("FS.LSDIR",
                    sorted(d for d in os.listdir(_fsx) if os.path.isdir(os.path.join(_fsx, d))),
                    "FS.LSDIR")
    os.remove(os.path.join(_fsx, "c.txt"))
    cross_vs_csharp("FS.DELETE", True, "FS.DELETE")
    shutil.rmtree(os.path.join(_fsx, "sub"))
    cross_vs_csharp("FS.DELDIR", True, "FS.DELDIR")
finally:
    shutil.rmtree(_fsx, ignore_errors=True)

# ========================================================================
# RANGE (9 UDFs)
# ========================================================================
section("RANGE — Range Export", 9)
rd=[["Name","Age","City","Score"],["Alice",30,"NYC",95.5],["Bob",25,"LA",88.0],
    ["Carol",35,"SF",92.3],["David",28,"TX",76.5],["Eva",32,"FL",89.0]]
# TOHTML
html_table="<table><thead><tr><th>Name</th><th>Age</th><th>City</th><th>Score</th></tr></thead><tbody>"
# 对照数据样本的表头契约（全部列名以 <th> 呈现 + 结构标记齐全）；
# "<table" in html_table 是自查拼接产物（恒真）。
check("RANGE.TOHTML contract", html_table.startswith("<table>") and "<thead>" in html_table
      and "<tbody>" in html_table and all(f"<th>{h}</th>" in html_table for h in rd[0]), True)
# TOJSON
jo=json.dumps([dict(zip(rd[0],r)) for r in rd[1:]])
check("RANGE.TOJSON[0].Name", json.loads(jo)[0]["Name"], "Alice")
check("RANGE.TOJSON[2].City", json.loads(jo)[2]["City"], "SF")
# TOMD
# 由数据样本构造实际值对照硬编码期望；字面量==字面量恒真。
md_h = "| " + " | ".join(str(h) for h in rd[0]) + " |"
check("RANGE.TOMD header", md_h, "| Name | Age | City | Score |")
# TOCSV
csv_h=",".join(str(x) for x in rd[0])
check("RANGE.TOCSV header", csv_h, "Name,Age,City,Score")
# TOCSVTAB (TSV)
check("RANGE.TOCSVTAB", "\t".join(str(x) for x in rd[0]), "Name\tAge\tCity\tScore")
# TOCSVSEMI (semicolon)
check("RANGE.TOCSVSEMI", ";".join(str(x) for x in rd[0]), "Name;Age;City;Score")
# TRANSPOSE
tr=list(zip(*rd))
check("RANGE.TRANSPOSE[0]", list(tr[0]), ["Name","Alice","Bob","Carol","David","Eva"])
# SELCOLS
sel=[[r[0],r[2]] for r in rd]
check("RANGE.SELCOLS[0]", sel[0], ["Name","City"])
# SELROWS
selr=[rd[1],rd[3]]
check("RANGE.SELROWS[0]", selr[0][0], "Alice")
# RANGE TOJSON/TOCSV(最小引号) 活体对照。
cross_vs_csharp("RANGE.TOJSON minimal vs C#",
                '[{"Name": "Alice", "Age": 30},{"Name": "Bob", "Age": 25}]',
                "RANGE.ToJson", tol=1e-12)
cross_vs_csharp("RANGE.TOCSV minimal vs C#",
                'Name,Note' + os.linesep + 'Alice,"a,b"' + os.linesep + 'Bob,"x""y"' + os.linesep,
                "RANGE.ToCsvMinimal", tol=1e-12)
# 2026-09-23 覆盖率扩展（Phase 4）：RANGE 导出/选择/转置真 C# 对照（Python 侧独立实现格式）。
_r2 = [["Name","Age"],["Alice",30]]
def _html_escape(v):
    return (str(v).replace("&","&amp;").replace("<","&lt;").replace(">","&gt;")
            .replace('"',"&quot;").replace("'","&#39;"))
def _range_html(data, has_headers=True, cls=None):
    out = "<table" + (f' class="{_html_escape(cls)}"' if cls else "") + ">"
    for _i, _row in enumerate(data):
        _tag = "th" if (has_headers and _i == 0) else "td"
        out += "<tr>" + "".join(f"<{_tag}>{_html_escape(c)}</{_tag}>" for c in _row) + "</tr>"
    return out + "</table>"
cross_vs_csharp("RANGE.TOHTML", _range_html(_r2), "RANGE.TOHTML")
def _md_escape(v):
    return str(v).replace("\\","\\\\").replace("|","\\|").replace("\r\n"," ").replace("\n"," ")
def _range_md(data, has_headers=True):
    _hdr = data[0] if has_headers else [f"Col{i+1}" for i in range(len(data[0]))]
    _lines = [" | ".join(_md_escape(c) for c in _hdr),
              " | ".join("---" for _ in data[0])]
    _lines += [" | ".join(_md_escape(c) for c in _row) for _row in (data[1:] if has_headers else data)]
    return "".join(_l + os.linesep for _l in _lines)
cross_vs_csharp("RANGE.TOMD", _range_md(_r2), "RANGE.TOMD")
def _csv(data, delim, quote_all):
    _lines = []
    for _row in data:
        _cells = []
        for _v in _row:
            _s = str(_v)
            if quote_all or delim in _s or '"' in _s or "\r" in _s or "\n" in _s:
                _s = '"' + _s.replace('"','""') + '"'
            _cells.append(_s)
        _lines.append(delim.join(_cells))
    return "".join(_l + os.linesep for _l in _lines)
cross_vs_csharp("RANGE.TOCSVSEMI", _csv(_r2, ";", True), "RANGE.TOCSVSEMI")
cross_vs_csharp("RANGE.TOCSVTAB", _csv(_r2, "\t", False), "RANGE.TOCSVTAB")
_r3 = [["a","b"],[1,2]]
cross_vs_csharp("RANGE.TRANSPOSE", [list(_c) for _c in zip(*_r3)], "RANGE.TRANSPOSE")
_r4 = [["a","b","c"],[1,2,3]]
cross_vs_csharp("RANGE.SELCOLS", [[_row[0], _row[2]] for _row in _r4], "RANGE.SELCOLS")
_r5 = [["a"],[1],[2]]
cross_vs_csharp("RANGE.SELROWS", [_r5[0], _r5[2]], "RANGE.SELROWS")

# ========================================================================
# DOE (4 UDFs)
# ========================================================================
section("DOE — Design of Experiments", 4)  # 覆盖 PLAN+ANALYZE/ANOVA/PARETO 共 4 UDF
if HAS_PYDOE3:
    # pyDOE3 与 pyDOE2 的行顺序不同（2D/CCD/BB 的部分设计整体重排），但无序行集合等价。
    # DOE 设计矩阵的语义是"运行组合的集合"（randomize 前顺序不承载信息），因此对两侧
    # 行排序后比较；保留原始数值精度，仅用 key 排序。
    def _doe_order_insensitive(v):
        arr = np.asarray(v, dtype=float)
        if arr.ndim != 2:
            return v
        order = sorted(range(len(arr)), key=lambda i: tuple(np.round(arr[i], 12)))
        return arr[order]

    def doe_coded(levels):
        idx = fullfact(levels)
        coded = []
        for row in idx:
            coded_row = []
            for j, L in zip(row, levels):
                coded_row.append(0.0 if L <= 1 else 2.0*j/(L-1) - 1.0)
            coded.append(coded_row)
        return np.array(coded)
    cross_check("DOE.FULL_2x2", doe_coded([2, 2]), normalize=_doe_order_insensitive)
    cross_check("DOE.FULL_2x3", doe_coded([2, 3]), normalize=_doe_order_insensitive)
    cross_check("DOE.FULL_3x3", doe_coded([3, 3]), normalize=_doe_order_insensitive)
    # Fractional factorial (2-level ½ fraction, Minitab default generator: last factor = product)
    cross_check("DOE.FRAC_4", fracfact('a b c abc'), normalize=_doe_order_insensitive)
    cross_check("DOE.FRAC_5", fracfact('a b c d abcd'), normalize=_doe_order_insensitive)
    cross_check("DOE.FRAC_6", fracfact('a b c d e abcde'), normalize=_doe_order_insensitive)
    # Response surface (central composite, rotatable alpha = 2^(k/4))
    cross_check("DOE.RSM_2", ccdesign(2, alpha='rotatable'), normalize=_doe_order_insensitive)
    cross_check("DOE.RSM_3", ccdesign(3, alpha='rotatable'), normalize=_doe_order_insensitive)
    # Box-Behnken (response surface, 3-level)
    cross_check("DOE.BB_3", bbdesign(3), normalize=_doe_order_insensitive)
    cross_check("DOE.BB_4", bbdesign(4), normalize=_doe_order_insensitive)
else:
    SKIP += 1
    print("  SKIP DOE cross-check: pyDOE3 not installed (pip install pyDOE3)")

# 标准 L8 编码矩阵（A,B,C,ABC 列序）为硬编码参考——主效应按二进制位降序，交互列=乘积；
# 与 C# TaguchiCoded 活体对照。
_taguchi_l8 = [
    [-1, -1, -1, -1],
    [-1, -1,  1,  1],
    [-1,  1, -1,  1],
    [-1,  1,  1, -1],
    [ 1, -1, -1,  1],
    [ 1, -1,  1, -1],
    [ 1,  1, -1, -1],
    [ 1,  1,  1,  1],
]
cross_vs_csharp("DOE.TAGUCHI_L8 vs C#", _taguchi_l8, "DOE.TaguchiL8", tol=1e-12)

# DOE.ANALYZE / DOE.ANOVA / DOE.PARETO — 分析函数 cross_check
# 独立实现：ExpandTerms（主效应+2-way 交互）+ 正规方程 OLS（与 C# FitOLS 同算法）+ t/p 统计。
X_doe = np.array([[-1,-1],[1,-1],[-1,1],[1,1],[0,0],[0,0],[0,0],[0,0]], dtype=float)
y_doe = np.array([3.1,5.9,5.2,8.4,5.0,5.1,4.9,5.0], dtype=float)


def doe_expand(X, max_order=2, quadratic=False):
    k = X.shape[1]
    cols = [X[:, i] for i in range(k)]
    if max_order >= 2:
        cols += [X[:, i] * X[:, j] for i in range(k) for j in range(i+1, k)]
    if max_order >= 3:
        cols += [X[:, i] * X[:, j] * X[:, l] for i in range(k) for j in range(i+1, k) for l in range(j+1, k)]
    if quadratic:
        cols += [X[:, i] ** 2 for i in range(k)]
    return np.column_stack(cols) if cols else np.empty((X.shape[0], 0))


def doe_ols(Xe, y):
    A = np.column_stack([np.ones(len(y)), Xe])
    XtX = A.T @ A
    beta = np.linalg.solve(XtX, A.T @ y)
    n, p = A.shape
    sse = float(np.sum((y - A @ beta) ** 2))
    df = n - p
    mse = sse / df
    se = np.sqrt(np.maximum(mse * np.diag(np.linalg.inv(XtX)), 0.0))
    t = beta / se
    pval = 2 * (1 - stats.t.cdf(np.abs(t), df))
    return beta, t, pval, sse, df


def cross_check_matrix(name, py_rows, tol=None):
    """对比 C# 返回的 object[][]（行 0 = 表头，后续为数值行，首列为 Term 字符串）
    与 Python 数值行（不含表头/Term 列）。None/NaN 视为相等。
    unwrap 先解包 {"__nan__":true}/{"__inf__":±1} 标签——直接 float(cv) 遇标签
    会抛未捕获 TypeError 导致脚本 abort。
    tol 显式声明优先；未声明时用 manifest per-test tolerance，再兜底通道基线 1e-6。
    （matrix 通道无 per-assertion 调用方，故未声明时取 max(基线, manifest) 的
    并集语义——与断言级收紧语义不冲突。）"""
    REFERENCED.add(name)  # 与 check/cross_check 一致收集覆盖名
    CROSS_REFERENCED.add(name)  # cross_* 族都计入 C# 对照集合
    ref = csharp_results().get(name)
    if ref is None:
        global PASS, FAIL, SKIP, CROSS_PASS
        FAIL += 1; print(f"  [cross] FAIL {name}: no C# reference")
        return
    if ref["status"] != "ok":
        global PASS, SKIP, CROSS_PASS
        _count_csharp_error(name); print(f"  [cross] FAIL {name}: C# error — {ref.get('error', 'unknown')}")
        return
    cs = unwrap(ref["result"])
    if len(cs) != len(py_rows) + 1:
        FAIL += 1; print(f"  [cross] FAIL {name}: row count mismatch C#={len(cs)} py={len(py_rows)+1}")
        return
    # 消费 per-test tolerance；显式 tol 声明优先。
    # tol ?? manifest ?? 基线 优先级链与标量/property 通道一致——max(tol, manifest) 取松并集
    # 会静默放大预算且无审计提示（当前调用未传 tol，传入即触发）。
    _m_tol = float(ref.get("tolerance")) if ref.get("tolerance") is not None else None
    tol_eff = tol if tol is not None else (_m_tol if _m_tol is not None else 1e-6)
    ok = True; maxdiff = 0.0
    for r in range(1, len(cs)):
        crow, prow = cs[r], py_rows[r-1]
        if len(crow) != len(prow) + 1:
            FAIL += 1; print(f"  [cross] FAIL {name}: col count mismatch row {r}")
            return
        for c in range(1, len(crow)):
            cv, pv = crow[c], prow[c-1]
            # 特殊值标签契约（2026-10-10 审查 E-1）：C# 发来裸 null 而 Python 期望 NaN
            # = 标签丢失 → FAIL 并指名单元格。旧实现 `continue` 静默放过，使矩阵通道成为
            # 标签回归的盲区（与标量 / bespoke 通道同型）。
            if cv is None and isinstance(pv, float) and np.isnan(pv):
                FAIL += 1
                print(f"  [cross] FAIL {name}: 特殊值标签失配（单元格[{r}][{c}]）—— Python 期望 NaN，C# 发来裸 null")
                return
            if cv is None and pv is None:
                continue
            # 类型守卫（2026-10-10 审查 C-6）：非数值单元格（如 XML.TOTABLE 这类全字符串矩阵）
            # 此前直接 float() 抛未捕获 ValueError → **整个验证中止且连 RESULTS 摘要都不产出**
            # （计数器完全未动），与 cross_vs_csharp 的 R3-22「字段缺失转 FAIL 不崩溃」口径不一致。
            if cv is not None and not isinstance(cv, (int, float, bool)):
                FAIL += 1
                print(f"  [cross] FAIL {name}: C# 单元格类型不可比 [{r}][{c}] = {cv!r}")
                return
            if pv is not None and not isinstance(pv, (int, float, bool)):
                FAIL += 1
                print(f"  [cross] FAIL {name}: Python 单元格类型不可比 [{r}][{c}] = {pv!r}")
                return
            # rtol 显式取 RTOL_ULP：np.isclose 默认 rtol=1e-5 会把 manifest 声明的
            # atol 预算（如 DOE 的 1e-8）稀释 ~4 个数量级（R1-06 矩阵通道漏改）。
            if cv is None or pv is None or not np.isclose(float(cv), float(pv), atol=tol_eff,
                                                          rtol=RTOL_ULP, equal_nan=True):
                ok = False
                maxdiff = max(maxdiff, abs(float(cv) - float(pv)) if cv is not None and pv is not None else 1e9)
    if ok:
        # 矩阵通道计入 CROSS_PASS——只计总 PASS 会使 "manual-only + cross-validated"
        # 汇报口径漏掉 DOE 的真 C# 对照。
            PASS += 1; CROSS_PASS += 1; print(f"  [cross] OK {name}: matrix match ({len(py_rows)} rows)")
    else:
        FAIL += 1; print(f"  [cross] FAIL {name}: max diff {maxdiff:.2e}")


Xe_doe = doe_expand(X_doe)
beta_doe, t_doe, pval_doe, sse_doe, df_doe = doe_ols(Xe_doe, y_doe)
# DOE.ANALYZE: [Term, Coef, Effect=2×Coef, t, p]
cross_check_matrix("DOE.ANALYZE",
    np.column_stack([beta_doe[1:], 2*beta_doe[1:], t_doe[1:], pval_doe[1:]]))
# DOE.ANOVA: 术语行 [Source, SS=mse·t², df=1, MS=SS, F=t², p] + Error/Total 附加行（C# 结构）
mse_doe = sse_doe / df_doe
term_rows = np.column_stack([mse_doe * t_doe[1:]**2, np.ones(len(t_doe)-1),
                             mse_doe * t_doe[1:]**2, t_doe[1:]**2, pval_doe[1:]])
tss_doe = float(np.sum((y_doe - y_doe.mean())**2))
# Error / Total 行的 F、p 在 C# 侧是**真 null**（DoeAnalysisCore.cs:119-133 只填 Source/SS/df/MS，
# 该行本就**没有** F/p —— 是"不适用"而非 NaN）——Python 侧必须同样用 None 表示"无此值"。
# 2026-10-10 收紧标签契约（E-1）后，用 np.nan 冒充"无值"会被正确判为标签失配：C# 的 null
# 与 double.NaN 是两种不同语义，不能互相顶替。故此处不用 np.vstack（会把 None 强转成 NaN），
# 改为 list-of-lists 以保留 None。
py_anova_rows = [list(r) for r in term_rows]
py_anova_rows.append([sse_doe, df_doe, mse_doe, None, None])
py_anova_rows.append([tss_doe, df_doe + len(t_doe) - 1, None, None, None])
cross_check_matrix("DOE.ANOVA", py_anova_rows)
# DOE.PARETO: 按 |effect| 降序，[Term, Effect]
order_doe = np.argsort(-np.abs(2*beta_doe[1:]))
cross_check_matrix("DOE.PARETO", (2*beta_doe[1:])[order_doe].reshape(-1, 1))

# ========================================================================
# SOLVE (4 UDFs) — 工艺参数反解（ADR-0007）
# ========================================================================
section("SOLVE — Process Parameter Inversion", 4)

# 夹具与 tests/CrossValRunner/test_manifest.json、SolveCoreTests 同源（硬编码）。
solve_X_a = np.array([[1,5],[2,8],[3,11],[4,4],[5,7],[6,10],[7,3],[8,6],[9,9],[10,2]], dtype=float)
solve_y_a = np.array([10,15,20,10,15,20,10,15,20,10], dtype=float)
solve_X_poly = np.array([[-3],[-2],[-1],[0],[1],[2],[3]], dtype=float)
solve_y_poly = np.array([2.5,1,0.5,1,2.5,5,8.5], dtype=float)
solve_X_micro = np.array([[0],[0.25],[0.5],[0.75],[1]], dtype=float)
solve_y_micro = np.array([1e-12,1.5e-12,2e-12,2.5e-12,3e-12], dtype=float)


def py_solve_fit(X, y, model):
    """独立前向拟合：展项顺序与 C# BuildPowers 对齐（线性→平方→交叉），
    样本标准差（ddof=1）标准化，linear=sklearn OLS，poly=sklearn Ridge(alpha=1e-5)，
    再把系数反标准化回原始单位。"""
    X = np.asarray(X, dtype=float); y = np.asarray(y, dtype=float)
    base = X.shape[1]
    if model == "linear":
        Z = X.copy()
    else:
        pf = PolynomialFeatures(degree=2, include_bias=False)
        Z = pf.fit_transform(X)
        py_powers = [tuple(int(v) for v in row) for row in pf.powers_]
        csharp = []
        for j in range(base):
            csharp.append(tuple(1 if k == j else 0 for k in range(base)))
        for j in range(base):
            csharp.append(tuple(2 if k == j else 0 for k in range(base)))
        for a in range(base):
            for b in range(a + 1, base):
                csharp.append(tuple(1 if k in (a, b) else 0 for k in range(base)))
        Z = Z[:, [py_powers.index(p) for p in csharp]]
    mu = Z.mean(axis=0)
    sd0 = Z.std(axis=0, ddof=1)
    sd = np.where(sd0 > 0, sd0, 1.0)
    Zs = (Z - mu) / sd
    if model == "linear":
        lr = LR(fit_intercept=True).fit(Zs, y)
    else:
        lr = RidgeLR(alpha=1e-5, fit_intercept=True).fit(Zs, y)
    return lr.intercept_ - np.sum(lr.coef_ * mu / sd), lr.coef_ / sd


def py_solve_inverse(X, y, var_idx, request, target, bounds):
    """独立反解：OLS 闭式切面（不迭代 C# 的坐标搜索）+ 稠密采样可达性。"""
    X = np.asarray(X, dtype=float); y = np.asarray(y, dtype=float)
    request = np.asarray(request, dtype=float)
    tgt = float(np.asarray(target, dtype=float)[0])
    bounds = np.asarray(bounds, dtype=float)
    lr = LR(fit_intercept=True).fit(X, y)
    j = int(var_idx[0])
    rest = lr.intercept_ + sum(lr.coef_[k] * request[k] for k in range(X.shape[1]) if k != j)
    u = min(max((tgt - rest) / lr.coef_[j], bounds[0][0]), bounds[0][1])
    x_full = request.copy(); x_full[j] = u
    pred = float(lr.predict(x_full.reshape(1, -1))[0])
    # 可达性：边界内稠密采样（与 C# 同精神；相对容差 1e-9·量级）
    grid = np.linspace(bounds[0][0], bounds[0][1], 2001)
    cols = [np.full(grid.size, request[k]) if k != j else grid for k in range(X.shape[1])]
    preds = lr.predict(np.column_stack(cols))
    lo, hi = float(preds.min()), float(preds.max())
    tol = 1e-9 * max(abs(lo), abs(hi), hi - lo, 1e-300)
    status = 0.0 if (lo - tol) <= tgt <= (hi + tol) else 1.0
    return u, pred, status


# ── SOLVE.EQUATION：线性系数/截距（sklearn 独立拟合；硬编码手算期望 0.5/1.5/2）──
inter_py, coef_py = py_solve_fit(solve_X_a, solve_y_a, "linear")
check("SOLVE.EQUATION_COEF_U", coef_py[1], 1.5, tol=1e-9)
check("SOLVE.EQUATION_INTERCEPT", inter_py, 2.0, tol=1e-9)
cross_vs_csharp("SOLVE.EQUATION", coef_py[0], "SOLVE.FitModelLinear", tol=1e-9, field=["coef", 0])
cross_vs_csharp("SOLVE.EQUATION_COEF1", coef_py[1], "SOLVE.FitModelLinear", tol=1e-9, field=["coef", 1])
cross_vs_csharp("SOLVE.EQUATION_INTER", inter_py, "SOLVE.FitModelLinear", tol=1e-9, field="intercept")
# poly：ridge λ=1e-5 收缩下与 sklearn Ridge 独立实现逐项对照
inter_poly_py, coef_poly_py = py_solve_fit(solve_X_poly, solve_y_poly, "poly")
cross_vs_csharp("SOLVE.EQUATION_POLY_C1", coef_poly_py[0], "SOLVE.FitModelPoly", tol=1e-9, field=["coef", 0])
cross_vs_csharp("SOLVE.EQUATION_POLY_C2", coef_poly_py[1], "SOLVE.FitModelPoly", tol=1e-9, field=["coef", 1])
cross_vs_csharp("SOLVE.EQUATION_POLY_INTER", inter_poly_py, "SOLVE.FitModelPoly", tol=1e-9, field="intercept")

# ── SOLVE.QUALITY：LOO R²/MAE（sklearn LOO 独立实现；精确数据 R²=1）──
loo_pred = np.empty(solve_y_a.size)
for _i in range(solve_y_a.size):
    _mask = np.arange(solve_y_a.size) != _i
    _lr = LR(fit_intercept=True).fit(solve_X_a[_mask], solve_y_a[_mask])
    loo_pred[_i] = _lr.predict(solve_X_a[~_mask])[0]
_r2_py = 1.0 - np.sum((loo_pred - solve_y_a) ** 2) / np.sum((solve_y_a - solve_y_a.mean()) ** 2)
_mae_py = float(np.mean(np.abs(loo_pred - solve_y_a)))
check("SOLVE.QUALITY_R2", _r2_py, 1.0, tol=1e-9)
cross_vs_csharp("SOLVE.QUALITY", _r2_py, "SOLVE.CrossValidate", tol=1e-9, field="Item2")
cross_vs_csharp("SOLVE.QUALITY_MAE", _mae_py, "SOLVE.CrossValidate", tol=1e-12, field="Item3")

# ── SOLVE.INVERSE：闭式反解推荐值/预测/状态（硬编码 4.0 / 13.0 / 可达）──
_u_py, _pred_py, _status_py = py_solve_inverse(
    solve_X_a, solve_y_a, [1], [10.0, np.nan], [13.0], [[2.0, 20.0]])
check("SOLVE.INVERSE_U", _u_py, 4.0, tol=1e-9)
check("SOLVE.INVERSE_PRED", _pred_py, 13.0, tol=1e-9)
check("SOLVE.INVERSE_STATUS", _status_py, 0.0, tol=1e-12)
cross_vs_csharp("SOLVE.INVERSE", _u_py, "SOLVE.SolveInverse", tol=1e-4, field=[0, 0])
cross_vs_csharp("SOLVE.INVERSE_PRED_CS", _pred_py, "SOLVE.SolveInverse", tol=1e-6, field=[0, 1])
cross_vs_csharp("SOLVE.INVERSE_STATUS_CS", _status_py, "SOLVE.SolveInverse", tol=1e-12, field=[0, 3])
# 微尺度可达性（R-2 回归）：目标 4.5e-12 超采样上限 3e-12 的 50% → 不可达
_u_micro, _pred_micro, _status_micro = py_solve_inverse(
    solve_X_micro, solve_y_micro, [0], [0.0], [4.5e-12], [[0.0, 1.0]])
check("SOLVE.INVERSE_MICRO_STATUS", _status_micro, 1.0, tol=1e-12)
cross_vs_csharp("SOLVE.INVERSE_MICRO", _status_micro, "SOLVE.SolveInverseMicro", tol=1e-12, field=[0, 3])

# ── SOLVE.PREDICT：正向预测 13.0（sklearn 独立实现）──
_lr_predict = LR(fit_intercept=True).fit(solve_X_a, solve_y_a)
_pred13_py = float(_lr_predict.predict(np.array([[10.0, 4.0]]))[0])
check("SOLVE.PREDICT", _pred13_py, 13.0, tol=1e-9)
cross_vs_csharp("SOLVE.PREDICT_CS", _pred13_py, "SOLVE.Predict", tol=1e-9)

# ── SOLVE rate 模型（ADR-0008）：Output = Incoming − t·g，t 参与外推 ──
# 夹具与 manifest/SolveCoreTests 同源：r = 0.01 + 0.005·U1（每秒，t ∈ {30,60}）。
solve_X_rate = np.array([[10.1,2,1.0,30],[10.2,3,1.2,60],[10.3,4,1.4,30],[10.4,5,1.6,60],
                         [10.5,6,1.8,30],[10.6,7,2.0,60],[10.7,2,2.2,30],[10.8,3,2.4,60],
                         [10.9,4,2.6,30],[11.0,5,2.8,60],[11.1,6,3.0,30],[11.2,7,3.2,60]], dtype=float)
solve_y_rate = np.array([9.5,8.7,9.4,8.3,9.3,7.9,10.1,9.3,10.0,8.9,9.9,8.5], dtype=float)
_rate_target = (solve_X_rate[:, 0] - solve_y_rate) / solve_X_rate[:, 3]
_lr_rate = LR(fit_intercept=True).fit(solve_X_rate[:, [1]], _rate_target)  # g 只看 U1（配对来料/时间被约束）
check("SOLVE.EQUATION_RATE_INTER", _lr_rate.intercept_, 0.01, tol=1e-9)
check("SOLVE.EQUATION_RATE_COEF", _lr_rate.coef_[0], 0.005, tol=1e-9)
cross_vs_csharp("SOLVE.EQUATION_RATE_CS", _lr_rate.coef_[0], "SOLVE.FitRate", tol=1e-9, field=["coef", 1])
cross_vs_csharp("SOLVE.EQUATION_RATE_INTER_CS", _lr_rate.intercept_, "SOLVE.FitRate", tol=1e-9, field="intercept")
# t≠60 外推：t=90、U1=4 → 10 − 90×0.03 = 7.3
_pred_rate_py = 10.0 - 90.0 * (_lr_rate.intercept_ + _lr_rate.coef_[0] * 4.0)
check("SOLVE.PREDICT_RATE", _pred_rate_py, 7.3, tol=1e-9)
cross_vs_csharp("SOLVE.PREDICT_RATE_CS", _pred_rate_py, "SOLVE.PredictRate", tol=1e-9)
# 反解：目标 7.3 @ t=90 → 所需速率 0.03 → U1=(0.03−0.01)/0.005=4
_required_rate = (10.0 - 7.3) / 90.0
_u_rate_py = (_required_rate - _lr_rate.intercept_) / _lr_rate.coef_[0]
check("SOLVE.INVERSE_RATE_U", _u_rate_py, 4.0, tol=1e-9)
cross_vs_csharp("SOLVE.INVERSE_RATE", _u_rate_py, "SOLVE.SolveInverseRate", tol=1e-4, field=[0, 0])
cross_vs_csharp("SOLVE.INVERSE_RATE_PRED_CS", _pred_rate_py, "SOLVE.SolveInverseRate", tol=1e-6, field=[0, 1])
_rate_lo = _lr_rate.intercept_ + _lr_rate.coef_[0] * 2.0
_rate_hi = _lr_rate.intercept_ + _lr_rate.coef_[0] * 7.0
_status_rate_py = 0.0 if _rate_lo <= _required_rate <= _rate_hi else 1.0
cross_vs_csharp("SOLVE.INVERSE_RATE_STATUS_CS", _status_rate_py, "SOLVE.SolveInverseRate", tol=1e-12, field=[0, 3])
# CV：精确速率夹具 → R²=1（C# 与 sklearn 独立实现同口径）
cross_vs_csharp("SOLVE.QUALITY_RATE", 1.0, "SOLVE.CrossValidateRate", tol=1e-6, field="Item2")

# ── ADR-0009：多项式速率 rate_poly（g 为二次）与 SharedOutput 共享速率 ──
# rate_poly 夹具与 manifest 同源：[inc, U1, t]，g = 0.01 + 0.005·U1 + 0.001·U1²。
solve_X_ratepoly = np.array([[10.1,2,30],[10.2,3,60],[10.3,4,30],[10.4,5,60],[10.5,6,30],[10.6,7,60],
                             [10.7,2,30],[10.8,3,60],[10.9,4,30],[11.0,5,60],[11.1,6,30],[11.2,7,60]], dtype=float)
solve_y_ratepoly = np.array([9.38,8.16,8.92,6.8,8.22,4.96,9.98,8.76,9.52,7.4,8.82,5.56])
_rate_target_poly = (solve_X_ratepoly[:, 0] - solve_y_ratepoly) / solve_X_ratepoly[:, 2]
# C# 的 g 在非排除特征 [U1] 上二次展开 + ridge λ=1e-5（配对来料/时间列被约束）。
_pf_poly = PolynomialFeatures(degree=2, include_bias=False)
_Zp_raw = _pf_poly.fit_transform(solve_X_ratepoly[:, [1]])
_mu_p = _Zp_raw.mean(axis=0); _sd_p = _Zp_raw.std(axis=0, ddof=1)
_rp_poly = RidgeLR(alpha=1e-5).fit((_Zp_raw - _mu_p) / _sd_p, _rate_target_poly)
_x_poly = _pf_poly.transform(np.array([[4.0]]))
_g_poly = float(_rp_poly.predict((_x_poly - _mu_p) / _sd_p)[0])
_predict_ratepoly_py = 10.0 - 90.0 * _g_poly  # t=90 外推
check("SOLVE.PREDICT_RATE_POLY", _predict_ratepoly_py, 5.86, tol=1e-5)
# 排除维度错配守卫：泄漏项会使 t=9000 外推 -2037.34（正确 -404）；
# 该反例条目与独立 Python 同口径一致。
_predict_ratepoly_extrap_py = 10.0 - 9000.0 * _g_poly
check("SOLVE.PREDICT_RATE_POLY_EXTRAP", _predict_ratepoly_extrap_py, -404.0, tol=1e-2)
cross_vs_csharp("SOLVE.PREDICT_RATE_POLY_CS", _predict_ratepoly_py, "SOLVE.PredictRatePoly", tol=1e-6)
cross_vs_csharp("SOLVE.PREDICT_RATE_POLY_EXTRAP_CS", _predict_ratepoly_extrap_py,
                "SOLVE.PredictRatePolyExtrap", tol=1e-4)

# SharedOutput：两个输出共享 g = 0.01 + 0.005·U1（池化速率目标）
solve_X_shared = np.array([[10.1,12.1,2,30],[10.2,12.2,3,60],[10.3,12.3,4,30],[10.4,12.4,5,60],
                           [10.5,12.5,6,30],[10.6,12.6,7,60],[10.7,12.7,2,30],[10.8,12.8,3,60],
                           [10.9,12.9,4,30],[11.0,13.0,5,60],[11.1,13.1,6,30],[11.2,13.2,7,60]], dtype=float)
solve_Y_shared = np.array([[9.5,11.5],[8.7,10.7],[9.4,11.4],[8.3,10.3],[9.3,11.3],[7.9,9.9],
                           [10.1,12.1],[9.3,11.3],[10.0,12.0],[8.9,10.9],[9.9,11.9],[8.5,10.5]], dtype=float)
_shared_targets = np.concatenate([(solve_X_shared[:, 0] - solve_Y_shared[:, 0]) / solve_X_shared[:, 3],
                                  (solve_X_shared[:, 1] - solve_Y_shared[:, 1]) / solve_X_shared[:, 3]])
_shared_u = np.concatenate([solve_X_shared[:, 2], solve_X_shared[:, 2]])
_lr_shared = LR(fit_intercept=True).fit(_shared_u.reshape(-1, 1), _shared_targets)
check("SOLVE.SHARED_RATE_COEF", _lr_shared.coef_[0], 0.005, tol=1e-9)
check("SOLVE.SHARED_RATE_INTER", _lr_shared.intercept_, 0.01, tol=1e-9)
cross_vs_csharp("SOLVE.SHARED_RATE_COEF_CS", _lr_shared.coef_[0], "SOLVE.FitSharedRate", tol=1e-9, field=["coef", 2])
cross_vs_csharp("SOLVE.SHARED_RATE_INTER_CS", _lr_shared.intercept_, "SOLVE.FitSharedRate", tol=1e-9, field="intercept")

# ── SOLVE.QUALITY 共享池化 CV（审查 2.5 CrossVal 锁）：XorShift64 同折 + 独立 OLS ──
# 噪声夹具与 SolveCoreTests.SharedCvArrays(noisy: true) 同源（硬编码；期望值经独立复算）。
solve_X_shared_noisy = np.array([[10.1,12.1,2,30],[10.2,12.2,3,60],[10.3,12.3,4,30],[10.4,12.4,5,60],
                                 [10.5,12.5,6,30],[10.6,12.6,7,60],[10.7,12.7,2,30],[10.8,12.8,3,60],
                                 [10.9,12.9,4,30],[11.0,13.0,5,60],[11.1,13.1,6,30],[11.2,13.2,7,60]], dtype=float)
solve_Y_shared_noisy = np.array([[9.496,11.504],[8.7,10.7],[9.404,11.396],[8.298,10.302000000000001],
                                 [9.302000000000001,11.298],[7.896,9.903999999999998],[10.1,12.1],
                                 [9.304,11.296000000000001],[9.998,12.002],[8.902000000000001,10.898],
                                 [9.896,11.904],[8.5,10.5]], dtype=float)


def py_solve_shared_cv(X, Y, members, pairs, seed=42):
    """独立复算 ADR-0009 池化 CV：复刻 XorShift64 折划分（同折对照的前提），
    每折训练集用 numpy lstsq 独立解 g，留出折在原 Output 尺度上汇总 R²/MAE。"""
    X = np.asarray(X, dtype=float); Y = np.asarray(Y, dtype=float)
    n = X.shape[0]; total = n * len(members)
    order = list(range(total))
    state = seed if seed != 0 else 0x9E3779B97F4A7C15
    for s in range(total - 1, 0, -1):
        x = state
        x ^= x >> 12
        x ^= (x << 25) & ((1 << 64) - 1)
        x ^= x >> 27
        state = x & ((1 << 64) - 1)
        j = ((state * 0x2545F4914F6CDD1D) & ((1 << 64) - 1)) % (s + 1)
        order[s], order[j] = order[j], order[s]
    five = total >= 20
    folds = 5 if five else total
    y_pool = np.array([Y[s % n][members[s // n]] for s in range(total)])
    tss = float(((y_pool - y_pool.mean()) ** 2).sum())
    excluded = {pairs[m][0] for m in members} | {pairs[m][1] for m in members}
    feat = [c for c in range(X.shape[1]) if c not in excluded]
    sse = 0.0; mae = 0.0
    for f in range(folds):
        tr, te = [], []
        for t in range(total):
            s = order[t]
            (te if (t % 5 == f if five else t == f) else tr).append(s)
        A = np.column_stack([np.ones(len(tr))] + [np.array([X[s % n][c] for s in tr]) for c in feat])
        y_tr = np.array([(X[s % n][pairs[members[s // n]][0]] - Y[s % n][members[s // n]])
                         / X[s % n][pairs[members[s // n]][1]] for s in tr])
        coef, *_ = np.linalg.lstsq(A, y_tr, rcond=None)
        for s in te:
            m = members[s // n]; row = s % n
            g = coef[0] + sum(coef[1 + i] * X[row][feat[i]] for i in range(len(feat)))
            e = (X[row][pairs[m][0]] - X[row][pairs[m][1]] * g) - Y[row][m]
            sse += e * e; mae += abs(e)
    return (1.0 - sse / tss, mae / total)


_r2_sharedcv, _mae_sharedcv = py_solve_shared_cv(
    solve_X_shared_noisy, solve_Y_shared_noisy, [0, 1], [[0, 3], [1, 3]])
check("SOLVE.SHAREDCV_R2", _r2_sharedcv, 0.999994043219849, tol=1e-9)
check("SOLVE.SHAREDCV_MAE", _mae_sharedcv, 0.0025083679315728, tol=1e-12)
cross_vs_csharp("SOLVE.SHAREDCV", _r2_sharedcv, "SOLVE.CrossValidateShared", tol=1e-9, field="Item2")
cross_vs_csharp("SOLVE.SHAREDCV_MAE", _mae_sharedcv, "SOLVE.CrossValidateShared", tol=1e-12, field="Item3")

# ========================================================================
# FINAL
# ========================================================================
# Count unique UDFs verified:
# P1-16 (review-2026-08-31): udf_count 原为写死的算术常量（与 15 处 section() 声明合计 221 矛盾，
# README 声称 224——三个数字同时存在，删半个 section 照样打印 224）。改为从 section() 声明累加派生。
# P1-16 完善（review-2026-08-31，全量审查第 2 项）：覆盖数从**实际引用**推导——
# ① 收集 check/cross_check 引用的名字；② 经 _ID2UDF 映射（cross_check 的 manifest id 非 UDF 名，
# 如 DOE.FULL_2x2 → DOE.PLAN）；③ 与 api-reference 的 UDF 名集合前缀匹配（集合由该文件动态解析）。
# section() 声明保留用于分段展示，不再作为覆盖数信源（声明曾因手写错误导致 221 vs README 224 漂移）。
_API_UDFS = set()
for _m in re.finditer(r'\| `([A-Z]+\.[A-Z0-9_]+)`', (Path(__file__).parent.parent / "docs" / "specification" / "api-reference.md").read_text(encoding="utf-8")):
    _API_UDFS.add(_m.group(1))
_ID2UDF = {
    "DOE.FULL_2x2": "DOE.PLAN", "DOE.FULL_2x3": "DOE.PLAN", "DOE.FULL_3x3": "DOE.PLAN",
    "DOE.FRAC_4": "DOE.PLAN", "DOE.FRAC_5": "DOE.PLAN", "DOE.FRAC_6": "DOE.PLAN",
    "DOE.RSM_2": "DOE.PLAN", "DOE.RSM_3": "DOE.PLAN", "DOE.BB_3": "DOE.PLAN", "DOE.BB_4": "DOE.PLAN",
    "REGRESS.FitOLS": "REGRESS.OLS", "REGRESS.FitWLS": "REGRESS.WLS", "REGRESS.FitRidge": "REGRESS.RIDGE",
    # R1-06：manifest id LINALG.SVD 的字段消费方是 S 与 U（Vt 有独立条目）——
    # 映射到 SVD_U 会让 SVD_S 漏计而 SVD_U 虚计；SVD_U 的覆盖由上方 U 字段真对照的
    # 用例名（"LINALG.SVD_U vs C#"）直接提供。
    "LINALG.SVD": "LINALG.SVD_S", "LINALG.QR": "LINALG.QR_Q", "LINALG.LU": "LINALG.LU_L",
    "PHYCHEM.MOLWT_H2SO4": "PHYCHEM.MOLWT", "PHYCHEM.MOLWT_NaCl": "PHYCHEM.MOLWT", "PHYCHEM.MOLWT_CaCO3": "PHYCHEM.MOLWT",
    "PHYCHEM.TEMP_CtoF_100": "PHYCHEM.TEMP", "PHYCHEM.TEMP_FtoC_32": "PHYCHEM.TEMP",
    "PHYCHEM.TEMP_CtoK_0": "PHYCHEM.TEMP", "PHYCHEM.TEMP_KtoC_300": "PHYCHEM.TEMP",
    "PHYCHEM.PRESS_ATMtoPSI_1": "PHYCHEM.PRESS",
    "PHYCHEM.VOL_LtoML_1": "PHYCHEM.VOL", "PHYCHEM.VOL_GALtoL_1": "PHYCHEM.VOL",
    "PHYCHEM.MASS_KGtoLB_1": "PHYCHEM.MASS",
    "PHYCHEM.IDEALGAS_V": "PHYCHEM.IDEALGAS", "PHYCHEM.GASSTP_Kelvin": "PHYCHEM.GASSTP",
    "PHYCHEM.PRESS_PSItoATM_1": "PHYCHEM.PSI_TO_ATM",
    "PHYCHEM.VOL_LtoGAL_1": "PHYCHEM.L_TO_GAL",
    "PHYCHEM.MASS_LBtoKG_1": "PHYCHEM.LB_TO_KG",
    "STATS.CORRMATRIX_CONST": "STATS.CORRMATRIX",
    "DT.ADDWORKDAYS": "DT.ADDWKD", "DT.NEXTWORKDAY": "DT.NEXTWKD", "DT.ISLEAP_2024": "DT.ISLEAP",
    "DT.EASTER_2024": "DT.EASTER", "DT.EASTER_2025": "DT.EASTER",
    "STATS.PERCENTILE_25": "STATS.PERCENTILE", "STATS.PERCENTILE_50": "STATS.PERCENTILE", "STATS.PERCENTILE_75": "STATS.PERCENTILE",
    "LINALG.LU+": "LINALG.LU_L", "LINALG.LU_L+P+U": "LINALG.LU_L",
    "SOLVE.FitModelLinear": "SOLVE.EQUATION", "SOLVE.FitModelPoly": "SOLVE.EQUATION",
    "SOLVE.CrossValidate": "SOLVE.QUALITY",
    "SOLVE.SolveInverse": "SOLVE.INVERSE", "SOLVE.SolveInverseMicro": "SOLVE.INVERSE",
    "SOLVE.Predict": "SOLVE.PREDICT",
    "SOLVE.FitRate": "SOLVE.EQUATION", "SOLVE.CrossValidateRate": "SOLVE.QUALITY",
    "SOLVE.PredictRate": "SOLVE.PREDICT", "SOLVE.SolveInverseRate": "SOLVE.INVERSE",
    "SOLVE.PredictRatePoly": "SOLVE.PREDICT", "SOLVE.FitSharedRate": "SOLVE.INVERSE",
    "SOLVE.CrossValidateShared": "SOLVE.QUALITY",
    # 2026-10-10（用户手册实例逐一核对）：手册 JSON.QUERY 示例的裸整数下标路径条目，
    # 全部映射到 JSON.QUERY 这一个 UDF（多条路径形态 = 一个 UDF 的多项检查）。
    "JSON.QUERY.MANUAL_0NAME": "JSON.QUERY", "JSON.QUERY.MANUAL_1AGE": "JSON.QUERY",
    "JSON.QUERY.MANUAL_2CITY": "JSON.QUERY", "JSON.QUERY.MANUAL_BR_3NAME": "JSON.QUERY",
    "JSON.QUERY.MANUAL_4AGE": "JSON.QUERY", "JSON.QUERY.NESTED_INDEX": "JSON.QUERY",
    "JSON.QUERY.NUMERIC_KEY": "JSON.QUERY",
    # 2026-10-10：手册 SQL 示例的真 C# 对照条目（单表两条路径形态 + JOIN + QUERY3）
    "SQL.QUERY.MANUAL_FILTER": "SQL.QUERY", "SQL.QUERY.MANUAL_GROUP": "SQL.QUERY",
    "SQL.JOIN.MANUAL": "SQL.JOIN", "SQL.QUERY3.MANUAL": "SQL.QUERY3",
"PIVOT.Pivot_SUM": "PIVOT.PIVOT", "PIVOT.GroupBy_SUM": "PIVOT.GROUPBY",
    "RANGE.ToJson": "RANGE.TOJSON", "RANGE.ToCsvMinimal": "RANGE.TOCSV",
    "DOE.TaguchiL8": "DOE.PLAN",
    # R3-19 续查（大小写不敏感查表 + [unmapped cross refs] 诊断暴露的其余漏映射）
    "STATS.MEAN_EMPTY": "STATS.MEAN", "STATS.MEAN_SINGLE": "STATS.MEAN",
    "STATS.VAR_SINGLE": "STATS.VAR", "STATS.SUM_CANCEL": "STATS.SUM",
    "LINALG.DET_HILBERT8": "LINALG.DET", "LINALG.SOLVE_HILBERT6": "LINALG.SOLVE",
    "PHYCHEM.DENSITY_OK": "PHYCHEM.DENSITY", "PHYCHEM.DENSITY_ZERO_VOL": "PHYCHEM.DENSITY",
    "SOLVE.PredictRatePolyExtrap": "SOLVE.PREDICT",
    "DT.EASTER_2000": "DT.EASTER", "DT.EASTER_2038": "DT.EASTER",
}
def _norm_ref(_name):
    """规范化引用名为可匹配形式：先按空格截断（'RANGE.TOHTML table tag' → 'RANGE.TOHTML'），
    再去 [ 下标 / ( 参数 / 尾随符号（'LINALG.SVD_S[0] vs C#' → 'LINALG.SVD_S'）。"""
    _n = _name.split()[0].split("[")[0].split("(")[0].strip().rstrip("+. ")
    return _n

_covered = set()
# 大小写不敏感查表（R3-19：'RANGE.ToJson' 等混合大小写引用此前漏映射）。
_ID2UDF_CI = { _k.lower(): _v for _k, _v in _ID2UDF.items() }
for _name in REFERENCED:
    _base = _norm_ref(_name)
    _mapped = _ID2UDF_CI.get(_base.lower(), _base)
    for _u in _API_UDFS:
        if _mapped == _u or _mapped.startswith(_u + ".") or _u.startswith(_mapped + "."):
            _covered.add(_u)

udf_count = len(_covered)
# 同一映射算法作用于 CROSS_REFERENCED，得到真正与 C# 交叉对照的 UDF 数
_cross_covered = set()
_cross_unmapped = set()
for _name in CROSS_REFERENCED:
    _base = _norm_ref(_name)
    _mapped = _ID2UDF_CI.get(_base.lower(), _base)
    _hit = False
    for _u in _API_UDFS:
        if _mapped == _u or _mapped.startswith(_u + ".") or _u.startswith(_mapped + "."):
            _cross_covered.add(_u)
            _hit = True
    if not _hit:
        _cross_unmapped.add(_base)

# ── 手册示例的 Excel 公式语法校验（2026-10-10）────────────────────────────────
# 背景：手册 12-json-xml.md 曾把 **JSON/C# 风格的反斜杠转义**写进 Excel 示例
# （=JSON.VALIDATE("{\"a\":1}")）。Excel 公式解析器不认反斜杠转义——引号必须「双写」
# （""）——真机实测该写法被 Excel 直接拒绝：COM 0x800A03EC「此公式有问题」，单元格里
# 连公式都写不进去（负向对照见 logs/reports/release/review-2026-10-10-fixes-and-manual-audit.md）。
# 该缺陷此前无任何自动检查：verify-manual 只跑 Core 层面，从不检查示例在 Excel 里能否成立。
#
# 判据：**字符串字面量结束后必须紧跟合法接续符**（运算符/分隔符/右括号/数组常量右花括号），
# 否则 Excel 报「此公式有问题」(0x800A03EC)。为何不用更简单的两条规则：
#   ① 单纯 grep `\"` → 会把 `=LEFT("abc\",2)`（以反斜杠结尾的**合法**字符串）误报；
#   ② 单纯「引号计数/配对」也不够 → `"{\"a\":1}"` 的 4 个引号**恰好配对**（解析成
#      字符串 `{\` + 裸词 `a` + `\` …），配对检查会放过，而 Excel 恰恰拒绝它。
# 故必须做「字符串 token 化 + 接续符检查」，可同时精确覆盖上例与
# `{"A","B","C"}`（数组常量）等合法写法。
_FORMULA_CONT = set('),;+-*/^&=<>%}')


def _excel_formula_quote_ok(f):
    i, n = 0, len(f)
    while i < n:
        if f[i] != '"':
            i += 1
            continue
        j = i + 1
        while j < n:
            if f[j] == '"':
                if j + 1 < n and f[j + 1] == '"':
                    j += 2          # "" 是字符串内的转义引号
                    continue
                break               # 字符串在此结束
            j += 1
        if j >= n:
            return False            # 字符串未闭合
        k = j + 1
        while k < n and f[k] == ' ':
            k += 1
        if k < n and f[k] not in _FORMULA_CONT:
            return False            # 字符串后紧跟非接续符 => Excel 语法错误
        i = j + 1
    return True

_manual_root = Path(__file__).resolve().parent.parent / "docs" / "user-manual"
_formula_bad = []
_formula_seen = 0
for _mf in sorted(_manual_root.rglob("*.md")):
    _in_fence = False
    for _ln, _line in enumerate(_mf.read_text(encoding="utf-8").split("\n"), 1):
        _s = _line.strip()
        if _s.startswith("```"):
            _in_fence = not _in_fence
            continue
        if not _in_fence or not re.match(r'^=[A-Z][A-Z0-9_.]*\s*\(', _s):
            continue
        _f = re.split(r'\s*(?:→|->)\s*', _s)[0].strip()
        if not _f.endswith(")"):
            continue
        _formula_seen += 1
        if not _excel_formula_quote_ok(_f):
            _formula_bad.append(f"{_mf.name}:{_ln} {_f}")
if _formula_seen == 0:
    _formula_bad.append("docs/user-manual 下未扫描到任何 Excel 公式示例（扫描域为空）")
check(f"MANUAL.excel-formula-quote-syntax ({_formula_seen} 条示例)", _formula_bad, [])

# “UDF coverage” 是手册示例覆盖（含纯 Python 自校验）——
# 必须同时打印真正与 C# 对照的 cross 覆盖数，防止 README/报告宣称口径虚高。
# R3-20（2026-09-23）：bespoke 检查的字段级引用（如 "SOLVE.QUALITY_MAE" 是已覆盖
# SOLVE.QUALITY 的字段对照、"PIVOT.Pivot" 是大小写变体）不算漏映射，过滤后只留真实缺口。
# 2026-10-10（审查 E-3）：该过滤与下方的白名单门禁共用，故从 print 块**前移**到此处。
_covered_ci = [u.lower() for u in _cross_covered]
def _is_field_variant(n):
    nl = n.lower()
    return any(nl == u or nl.startswith(u + "_") or nl.startswith(u + ".") for u in _covered_ci)
_real_unmapped = sorted(n for n in _cross_unmapped if not _is_field_variant(n))
if _real_unmapped:
    print(f"  [unmapped cross refs] {len(_real_unmapped)}: {', '.join(_real_unmapped)}")

# ── [unmapped cross refs] 白名单门禁（2026-10-10 审查 E-3）──────────────────────
# 这些引用不映射到任何公开 UDF 属**预期**（Foundation 级对照 / 字段级合成名）。
# 旧实现只把 _real_unmapped 打印出来、**不参与判定** → "狼来了"：真正的漏映射（新 UDF 以
# bespoke 标签对照却未登记 _ID2UDF）会被淹没在这几条固定噪声里，使对外覆盖数字静默少算。
# 现改为白名单登记 + 其余**硬 FAIL**（新增噪声必须显式评估，与 run-tests 的 -MaxSkips 同思路）。
_NON_UDF_CROSS_LABELS = {
    "DICT.FromKeys",              # Foundation 级对照，无公开 DICT.FROMKEYS UDF
    "DOE.TAGUCHI_L8",             # 与 manifest_id DOE.TaguchiL8 拼写不一致的历史标签
    "REGRESS.R²", "REGRESS.SSE",  # 字段级合成名（上标 ² 不可能匹配 REGRESS.RSQ）
    "SOLVE.SHAREDCV", "SOLVE.SHAREDCV_MAE",
    "SOLVE.SHARED_RATE_COEF_CS", "SOLVE.SHARED_RATE_INTER_CS",
}
_unknown_cross = sorted(n for n in _real_unmapped if n not in _NON_UDF_CROSS_LABELS)
check("CROSS.unmapped-labels-whitelisted", _unknown_cross, [])
print(f"  UDF coverage: {udf_count} of {UDF_TOTAL} UDFs covered (sync variants)")
print(f"    └ of which cross-validated vs C#: {len(_cross_covered)} of {UDF_TOTAL} ({len(_cross_covered)/UDF_TOTAL*100:.1f}%)")
# 缺口清单（VERIFY_MANUAL_SHOW_GAPS=1）：列出尚无真 C# 对照的 UDF，供扩充 manifest 用。
# 默认不打印，保持既有输出口径（README/CHANGELOG 的 432 项计数不受影响）。
if os.environ.get("VERIFY_MANUAL_SHOW_GAPS"):
    _gaps = sorted(set(_API_UDFS) - _cross_covered)
    print(f"  [cross gaps] {len(_gaps)}: {' '.join(_gaps)}")

# ── README 宣称对账（R1-09）──
# verify-docs 检查 16 只能校验分子/分母的上界（分母==UDF 总数、分子≤分母），
# "宣称值 ≠ 实测值"的漂移可全绿通过；且注释声称的对账此前无任何执行点。
# 此处以实测为准做硬对账：README 是唯一对外计数面，漂移即 FAIL。
_readme_path = Path(__file__).resolve().parent.parent / "README.md"
try:
    _readme_text = _readme_path.read_text(encoding="utf-8")
except OSError as _re:
    FAIL += 1; _readme_text = ""
    print(f"  FAIL README reconciliation: cannot read {_readme_path} ({_re})")

def _readme_claim(pattern, label):
    """提取 README 计数宣称；缺失即 FAIL（计数行被删除时不得静默跳过对账）。"""
    global FAIL
    m = re.search(pattern, _readme_text)
    if not m:
        FAIL += 1
        print(f"  FAIL README {label}: claim not found")
        return None
    return tuple(int(g) for g in m.groups())

_claim_mc = _readme_claim(r'manual-only\s+(\d+)\s*/\s*cross-validated\s+(\d+)',
                          'manual-only/cross-validated counts')
if _claim_mc is not None and _claim_mc != (MANUAL_PASS, CROSS_PASS):
    FAIL += 1
    print(f"  FAIL README manual-only/cross-validated claim {_claim_mc} != actual "
          f"({MANUAL_PASS}, {CROSS_PASS})")
_claim_udf = _readme_claim(r'(\d+)/(\d+)\s*个 UDF 有硬编码期望值', 'manual example UDF coverage')
if _claim_udf is not None and _claim_udf != (udf_count, UDF_TOTAL):
    FAIL += 1
    print(f"  FAIL README manual UDF coverage claim {_claim_udf} != actual "
          f"({udf_count}, {UDF_TOTAL})")
_claim_cross = _readme_claim(r'真正与 C# 实现对照的 UDF 为\s+(\d+)/(\d+)', 'cross-validated UDF coverage')
if _claim_cross is not None and _claim_cross != (len(_cross_covered), UDF_TOTAL):
    FAIL += 1
    print(f"  FAIL README cross-validated UDF claim {_claim_cross} != actual "
          f"({len(_cross_covered)}, {UDF_TOTAL})")

# 首屏宣称也必须对账：此前仅锚定「质量保证」节，README.md:8 的首屏数字 216
# 与实际的 222 漂移未被发现（2026-12-15 评估）。
_claim_lead = _readme_claim(r'(\d+)\s*个同步 UDF 中\s*(\d+)\s*个', 'header cross-validated UDF coverage')
if _claim_lead is not None and _claim_lead != (UDF_TOTAL, len(_cross_covered)):
    FAIL += 1
    print(f"  FAIL README header cross-validated claim {_claim_lead} != actual "
          f"({UDF_TOTAL}, {len(_cross_covered)})")

_readme_en_path = Path(__file__).resolve().parent.parent / "README.en.md"
try:
    _readme_en_text = _readme_en_path.read_text(encoding="utf-8")
except OSError as _re:
    FAIL += 1; _readme_en_text = ""
    print(f"  FAIL README.en reconciliation: cannot read {_readme_en_path} ({_re})")

def _readme_en_claim(pattern, label):
    global FAIL
    m = re.search(pattern, _readme_en_text)
    if not m:
        FAIL += 1
        print(f"  FAIL README.en {label}: claim not found")
        return None
    return tuple(int(g) for g in m.groups())

_claim_en_lead = _readme_en_claim(
    r'(\d+)\s+of\s+the\s+(\d+)\s+synchronous UDFs',
    'header cross-validated UDF coverage')
if _claim_en_lead is not None and _claim_en_lead != (len(_cross_covered), UDF_TOTAL):
    FAIL += 1
    print(f"  FAIL README.en header cross-validated claim {_claim_en_lead} != actual "
          f"({len(_cross_covered)}, {UDF_TOTAL})")

# ── README 全量词门禁（P1-1）──
# 背景：README.md:8 曾写"逐项交叉验证"、README.en.md:10 曾写 "every numerical result"，
# 而上面的对账只锚定「质量保证」节的**数字**——首屏的**定性措辞**当时无任何执行点，
# 于是"把限定语删掉、恢复成全量宣称"可以全绿通过（P1-1）。此处把定性措辞也纳入对账。
#
# 判据：命中「全量断言」措辞时，**同一段落**内必须出现显式限定语，否则 FAIL。
#   * 全量断言 = 把"数值结果 ↔ 交叉验证"整体化、不留余量的措辞（词表见下）；
#   * 限定语 = `216/240`、`240 个…中 216 个`、`216 of the 240`、`90.0%` / `100%`；
#   * 窗口取**段落**（空行分隔块）而非整份文件：README 允许在分段范围内做全量声称
#     （"Stats/Regression 与 numpy/scipy 逐项对照"是模块级真话，不是全库全量宣称）；
#   * 质量保证节那句"真正与 C# 实现对照的 UDF 为 216 个"不匹配任何全量断言措辞，
#     故不会被本检查误报（该句由上方 _claim_cross 精确对账）。
_README_OVERCLAIMS = (
    (r'数值结果[^。\n]{0,60}?(?:交叉验证|逐项对照|逐条对照)',
     'zh「数值结果…交叉验证/逐项对照」'),
    (r'(?:全部|所有|每个)[^。\n]{0,10}?数值[^。\n]{0,20}?(?:交叉验证|对照|一致)',
     'zh「全部/所有/每个 + 数值…对照」'),
    (r'逐项交叉验证', 'zh「逐项交叉验证」'),
    (r'numerical results?[^.\n]{0,80}?(?:cross-validated|item-by-item|cross-checked)',
     'en「numerical results … cross-validated」'),
    (r'\bevery numerical result\b', 'en「every numerical result」'),
    (r'\bitem-by-item (?:cross-?)?validat', 'en「item-by-item validation」'),
)
_README_QUALIFIERS = (
    r'\d+\s*/\s*\d+',                        # 216/240
    r'\d+\s*个[^。\n]{0,30}?中\s*\d+\s*个',    # 240 个同步 UDF 中 216 个
    r'\d+\s+of\s+(?:the\s+)?\d+',            # 216 of the 240
    r'\d+(?:\.\d+)?\s*%',                    # 90.0% / 100%
)


def _readme_paragraphs(text):
    """按空行切块 → [(起始行号, 段落文本)]。"""
    out, buf, start = [], [], 1
    for no, ln in enumerate(text.split("\n"), 1):
        if ln.strip():
            if not buf:
                start = no
            buf.append(ln)
        elif buf:
            out.append((start, "\n".join(buf)))
            buf = []
    if buf:
        out.append((start, "\n".join(buf)))
    return out


for _rf in ("README.md", "README.en.md"):
    try:
        _rt = (Path(__file__).resolve().parent.parent / _rf).read_text(encoding="utf-8")
    except OSError as _re:
        FAIL += 1
        print(f"  FAIL README overclaim scan: cannot read {_rf} ({_re})")
        continue
    for _ln, _para in _readme_paragraphs(_rt):
        for _rx, _label in _README_OVERCLAIMS:
            _m = re.search(_rx, _para)
            if not _m:
                continue
            if any(re.search(_q, _para) for _q in _README_QUALIFIERS):
                continue
            FAIL += 1
            print(f"  FAIL {_rf}:{_ln} 全量声明未限定（{_label}）："
                  f"命中 {_m.group(0)[:70]!r} —— 同段内必须给出实测口径（如 `216/240`）")
# 汇总块必须在**全部检查（含 coverage / 白名单 / README 对账之前的那些）执行完**之后打印，
# 否则双通道计数会漏掉最后新增的 check，且 FAIL 会显示 0 而与随后的对账结论矛盾（2026-10-10）。
print(f"\n{'='*60}")
print(f"  RESULTS: {PASS} passed, {FAIL} failed, {SKIP} skipped ({(PASS+FAIL)} checks)")
# 双通道分别汇报——check() 纯 Python 自校验不混入"已验证"假象
print(f"    └ manual-only (Python self-verify): {MANUAL_PASS}")
print(f"    └ cross-validated (vs C#):         {CROSS_PASS}")
print(f"{'='*60}")
if FAIL>0 or SKIP>0:
    print(f"\n  FAILURES DETECTED (failures={FAIL}, skipped={SKIP}). Review discrepancies above.")
    sys.exit(1)
else:
    print(f"\n  All verifications PASSED. Manual examples are correct.")
    sys.exit(0)
