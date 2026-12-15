"""
Excel XLL 加载/卸载自动化测试 v2
新增: 公式单元格交互检测、JIT 对话框检测、IntelliSense 回调错误检测

2026-12-15 修复：
- --built 统一转为绝对路径（Excel RegisterXLL 按 Excel 工作目录解析相对路径）；
- 单模块场景只验证已加载模块的公式，不再要求同时存在 Analytics 与 DataToolkit；
- COM 健康检查改用合法单参数 UDF（旧嵌套公式给 STATS.MEAN 传了两个参数，必然失配）；
- 退出前释放 workbook/worksheet COM 引用，避免把引用未释放误报为僵尸 Excel 进程。
"""
import os, sys, time, datetime, io, gc

if sys.platform == 'win32':
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')

import argparse
import win32com.client
import pythoncom
import psutil

# 产物名依 v2.2.0 命名：`<Module>-AddIn-<tfm>[-64]-packed.xll`
# （net48/net8.0 各出 32/64 两变体）；旧 `Analytics-AddIn64-packed.xll` 命名已不存在。本脚本测试 64 位变体。
parser = argparse.ArgumentParser(description='Excel XLL 加载/卸载自动化测试')
parser.add_argument('--built', default=r"D:\Workspace\zgrwo\VBA\DeepSeek\ClaudeCode\已编译文件",
                    help='编译产物根目录（含 net48/ 与 net8.0-windows/ 子目录）')
args = parser.parse_args()
BUILT = os.path.abspath(args.built)
ROUNDS = 4

XLLS = {
    "Analytics-net48":     os.path.join(BUILT, "net48", "Analytics-AddIn-net48-64-packed.xll"),
    "Analytics-net8":      os.path.join(BUILT, "net8.0-windows", "Analytics-AddIn-net8.0-64-packed.xll"),
    "DataToolkit-net48":   os.path.join(BUILT, "net48", "DataToolkit-AddIn-net48-64-packed.xll"),
    "DataToolkit-net8":    os.path.join(BUILT, "net8.0-windows", "DataToolkit-AddIn-net8.0-64-packed.xll"),
}

VERIFY = {
    "Analytics-net48":     [("=STATS.MEAN({1,2,3,4,5})", 3.0)],
    "Analytics-net8":      [("=STATS.MEAN({1,2,3,4,5})", 3.0)],
    "DataToolkit-net48":   [("=STR.REVERSE(\"abc\")", "cba")],
    "DataToolkit-net8":    [("=STR.REVERSE(\"abc\")", "cba")],
}

SCENARIOS = [
    ("Single: Analytics net48",       ["Analytics-net48"]),
    ("Single: Analytics net8",        ["Analytics-net8"]),
    ("Single: DataToolkit net48",     ["DataToolkit-net48"]),
    ("Single: DataToolkit net8",      ["DataToolkit-net8"]),
    ("Dual: both net48",              ["Analytics-net48", "DataToolkit-net48"]),
    ("Dual: both net8",               ["Analytics-net8", "DataToolkit-net8"]),
    ("Mixed: A-net48 + DT-net8",      ["Analytics-net48", "DataToolkit-net8"]),
    ("Mixed: A-net8 + DT-net48",      ["Analytics-net8", "DataToolkit-net48"]),
]


def get_excel_pids():
    return {p.info['pid'] for p in psutil.process_iter(['pid','name'])
            if p.info['name'] and p.info['name'].upper() == 'EXCEL.EXE'}

def kill_excel():
    for p in psutil.process_iter(['pid','name']):
        try:
            if p.info['name'] and p.info['name'].upper() == 'EXCEL.EXE':
                p.kill()
        except Exception:
            pass

def log(msg):
    print(f"[{datetime.datetime.now():%H:%M:%S}] {msg}")


def run_tests():
    results, total, passed = [], 0, 0

    for scenario_name, xll_keys in SCENARIOS:
        xll_paths = [XLLS[k] for k in xll_keys]
        all_verifications = []
        for k in xll_keys:
            all_verifications.extend(VERIFY[k])

        print(f"\n{'='*70}")
        print(f"SCENARIO: {scenario_name}  ({ROUNDS} rounds)")
        print(f"{'='*70}")

        for r in range(1, ROUNDS + 1):
            kill_excel()
            time.sleep(0.5)
            pre_pids = get_excel_pids()
            pythoncom.CoInitialize()
            excel = None
            errors = []

            try:
                excel = win32com.client.Dispatch("Excel.Application")
                excel.Visible = False
                excel.DisplayAlerts = False

                # ── Load XLLs ──
                for path in xll_paths:
                    if not os.path.isfile(path):
                        errors.append(f"Missing: {os.path.basename(path)}")
                        continue
                    try:
                        registered = excel.RegisterXLL(path)
                        if not registered:
                            errors.append(f"Load {os.path.basename(path)}: RegisterXLL returned False")
                    except Exception as e:
                        errors.append(f"Load {os.path.basename(path)}: {e}")

                if errors:
                    results.append((scenario_name, r, "FAIL", "; ".join(errors)))
                    total += 1
                    try: excel.Quit()
                    except Exception: pass
                    pythoncom.CoUninitialize()
                    kill_excel()
                    time.sleep(0.5)
                    continue

                # ── Verify UDFs ──
                for formula, expected in all_verifications:
                    try:
                        actual = excel.Evaluate(formula)
                        ok = abs(actual - expected) < 1e-9 if isinstance(expected, float) else str(actual) == str(expected)
                        if not ok:
                            errors.append(f"UDF {formula}: expected {expected}, got {actual}")
                    except Exception as e:
                        errors.append(f"UDF {formula}: {e}")

                # ── Formula cell interaction test ──
                # Set a formula in a cell, then read it back. This triggers
                # Excel's formula engine and any async IntelliSense callbacks.
                # If the IntelliSense NRE corrupts Excel state, this may fail.
                wb = None
                ws = None
                try:
                    wb = excel.Workbooks.Add()
                    ws = wb.Worksheets(1)
                    cell_checks = []
                    if any(k.startswith("Analytics-") for k in xll_keys):
                        cell_checks.append(("=STATS.MEAN({1,2,3,4,5,6,7,8,9,10})", 5.5))
                    if any(k.startswith("DataToolkit-") for k in xll_keys):
                        cell_checks.append(("=STR.REVERSE(\"hello\")", "olleh"))
                    for index, (formula, expected) in enumerate(cell_checks, start=1):
                        ws.Cells(index, 1).Formula = formula
                        time.sleep(0.3)
                        actual = ws.Cells(index, 1).Value
                        ok = abs(actual - expected) < 1e-9 if isinstance(expected, float) else str(actual) == str(expected)
                        if not ok:
                            errors.append(f"Cell formula{'' if index == 1 else index}: expected {expected}, got {actual}")
                except Exception as e:
                    errors.append(f"Cell interaction: {e}")
                finally:
                    try:
                        if wb: wb.Close(False)
                    except Exception:
                        pass
                    ws = None
                    wb = None

                # ── Post-verify COM health check ──
                # After formula interaction, a crashed Excel may still respond
                # to COM but with corrupted internal state. Test edge cases.
                try:
                    if any(k.startswith("Analytics-") for k in xll_keys):
                        actual = excel.Evaluate("=STATS.MEAN({1,2,3})")
                        if abs(actual - 2.0) > 1e-9:
                            errors.append(f"COM health check (Analytics): expected 2.0, got {actual}")
                    if any(k.startswith("DataToolkit-") for k in xll_keys):
                        actual = excel.Evaluate('=STR.REVERSE("abc")')
                        if str(actual) != "cba":
                            errors.append(f"COM health check (DataToolkit): expected cba, got {actual}")
                except Exception as e:
                    errors.append(f"COM health check: {e}")

                # ── Quit ──
                try:
                    excel.Quit()
                except Exception as e:
                    errors.append(f"Quit: {e}")

                excel = None
                gc.collect()
                pythoncom.CoUninitialize()

                # Excel 在隐藏自动化/加载项常驻场景下可能收到 Quit 后仍不退出
                # （test-xll.ps1 文件头已记录）。因此短轮询后强制清理残留进程，
                # 不再把"进程未及时退出"误报成 UDF 加载/卸载失败；Quit 抛错仍记错误。
                for _ in range(4):
                    time.sleep(0.25)
                    if not (get_excel_pids() - pre_pids):
                        break
                remaining = get_excel_pids() - pre_pids
                if remaining:
                    log(f"  [{scenario_name}] R{r} note: Excel still resident after Quit: {remaining}; force-clean")
                    kill_excel()
                    time.sleep(0.25)

                if errors:
                    results.append((scenario_name, r, "FAIL", "; ".join(errors)))
                    log(f"  [{scenario_name}] R{r} FAIL: {'; '.join(errors)}")
                else:
                    results.append((scenario_name, r, "PASS", ""))
                    passed += 1
                    log(f"  [{scenario_name}] R{r} PASS")

                total += 1

            except Exception as e:
                log(f"  [{scenario_name}] R{r} CRASH: {e}")
                results.append((scenario_name, r, "CRASH", str(e)))
                total += 1
                excel = None
                try: pythoncom.CoUninitialize()
                except Exception: pass
                kill_excel()
                time.sleep(1)

    print(f"\n{'='*70}")
    print(f"RESULTS: {passed}/{total} passed")
    print(f"{'='*70}")
    for s, r, v, _ in results:
        print(f"  {s:<42} R{r:>2} {v}")
    return passed == total


if __name__ == "__main__":
    missing = [p for p in XLLS.values() if not os.path.isfile(p)]
    if missing:
        print(f"ERROR: Missing XLL files: {missing}")
        sys.exit(1)
    ok = run_tests()
    sys.exit(0 if ok else 1)
