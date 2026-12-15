# verify-udfgen.ps1 — UDF 生成物与元数据一致性门禁（ADR-0011）
#
# 检查五件事：
#   ① src/**/<X>Udf.g.cs 与 udf-metadata/<X>Udf.json 重新生成的结果一致
#      （既防手改生成物，也防"改了元数据忘记重生成"）；
#   ② 保留手写的 UDF（语句体，如 *Async）在源码中存在，且**属性级**与元数据一致：
#      Description / Category / [ExcelArgument] Name 序列 / C# 形参名（pname）序列
#      （支持属性跨行写法；pname 比对在源码侧剥离默认值，`object lambda = null` ↔ `lambda`）；
#      注意 0 生成函数的元数据文件（LinalgAsyncUdf/RegressionAsyncUdf）同样受检——
#      旧实现 `if not code: continue` 会把这两个文件整文件跳过（P2-1）；
#   ③ docs/specification/api-reference.md 的表体与元数据一致（udfgen.py verify-api）。
#   ④ UDF 公共签名与最近 v 标签不回退：函数删除 / 参数或返回签名变化即 FAIL；
#      新增 UDF 允许。无 git 标签的环境（如导出源码包）显式 SKIP。
#   ⑤ 元数据完整签名（参数名/类型/默认值/形参名/返回）与最近 v 标签不回退，
#      补上 api-reference 参数列不显示类型/默认值的盲区。
#
# 用法：powershell -File scripts/verify-udfgen.ps1
# 退出码：0 = 通过；1 = 任一子检查不一致（含 Python 缺失）
#
# 修复方式：python tools/udfgen.py generate && python tools/udfgen.py generate-api
$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$gen = Join-Path $repoRoot "tools/udfgen.py"

if (-not (Test-Path $gen)) {
    Write-Host "[FAIL] 找不到生成器：tools/udfgen.py"
    exit 1
}

$python = Get-Command python -ErrorAction SilentlyContinue
if (-not $python) {
    Write-Host "[FAIL] 需要 Python 运行 tools/udfgen.py（见 requirements.txt）"
    exit 1
}

# 两个子检查都跑（不短路）：一次运行即暴露全部不一致，避免修一个再跑一遍才发现下一个。
$failed = @()
foreach ($sub in @("verify", "verify-api")) {
    Push-Location $repoRoot
    try {
        $out = & python $gen $sub 2>&1
        $code = $LASTEXITCODE
    } finally {
        Pop-Location
    }
    Write-Host ""
    Write-Host "--- udfgen.py $sub ---"
    foreach ($line in $out) { Write-Host $line }
    if ($code -ne 0) { $failed += $sub }
}

# ④ API 兼容：与最近版本 tag 的 api-reference 表体比对 UDF 名称/参数/返回签名。
#    只比较前三列（函数名、参数列、返回列），文档说明列变化不触发失败（由 verify-api 管）。
function Get-ApiSignatures {
    param([string]$Text)
    $map = @{}
    foreach ($line in ($Text -split "`n")) {
        $m = [regex]::Match($line, '^\|\s*`([^`]+)`\s*\|\s*\(([^)]*)\)\s*\|\s*`([^`]+)`\s*\|')
        if ($m.Success) { $map[$m.Groups[1].Value] = "$($m.Groups[2].Value) -> $($m.Groups[3].Value)" }
    }
    return $map
}

Write-Host ""
Write-Host "--- api compatibility ---"
$apiRef = Join-Path $repoRoot "docs/specification/api-reference.md"
$apiCurrent = if (Test-Path $apiRef) { Get-Content -Raw -Encoding UTF8 $apiRef } else { "" }
$tag = @(& git -C $repoRoot describe --tags --abbrev=0 2>$null)[0]
if ([string]::IsNullOrWhiteSpace($tag)) {
    Write-Host "[SKIP] api compatibility: no git v-tag available (exported source or fixture)"
} else {
    $oldText = (& git -C $repoRoot show "${tag}:docs/specification/api-reference.md" 2>$null) -join "`n"
    if ([string]::IsNullOrWhiteSpace($oldText)) {
        Write-Host "[SKIP] api compatibility: api-reference.md not present at tag $tag"
    } else {
        $cur = Get-ApiSignatures $apiCurrent
        $old = Get-ApiSignatures $oldText
        $apiFailures = @()
        foreach ($name in $old.Keys) {
            if (-not $cur.ContainsKey($name)) {
                $apiFailures += "REMOVED $name (was: $($old[$name]))"
            } elseif ($cur[$name] -ne $old[$name]) {
                $apiFailures += "CHANGED $name : $($old[$name]) -> $($cur[$name])"
            }
        }
        $added = @($cur.Keys | Where-Object { -not $old.ContainsKey($_) })
        Write-Host "  baseline tag=$tag ; old UDFs=$($old.Count), current UDFs=$($cur.Count), added=$($added.Count)"
        if ($apiFailures.Count -gt 0) {
            $failed += "api-compat"
            foreach ($f in $apiFailures) { Write-Host "  [FAIL] $f" }
        } else {
            Write-Host "[PASS] UDF signature surface unchanged relative to $tag (additions allowed)."
        }
    }
}

# ⑤ 元数据完整签名：api-reference 参数列只显示 ExcelArgument 名称，缺类型/默认值/pname；
#    这里直接比较 udf-metadata JSON 的完整 args 与 returns，覆盖生成 UDF 的参数默认值漂移。
Write-Host ""
Write-Host "--- metadata signature compatibility ---"
function Get-MetadataSignatures {
    param([string]$Json)
    $map = @{}
    if ([string]::IsNullOrWhiteSpace($Json)) { return $map }
    $doc = $Json | ConvertFrom-Json
    foreach ($f in @($doc.functions)) {
        $argsSig = @()
        if ($null -ne $f.args) {
            foreach ($a in @($f.args)) {
                $def = if ($null -eq $a.default) { "<required>" } else { "=$($a.default)" }
                $argsSig += "$($a.name):$($a.type)$def@$($a.pname)"
            }
        }
        $map[[string]$f.excel] = "($($argsSig -join ',')) -> $($f.returns)"
    }
    return $map
}

if ([string]::IsNullOrWhiteSpace($tag)) {
    Write-Host "[SKIP] metadata signature compatibility: no git v-tag available"
} else {
    $metaDir = Join-Path $repoRoot "udf-metadata"
    $metaFailures = @()
    $oldCount = 0; $curCount = 0
    foreach ($file in @(Get-ChildItem -Path $metaDir -Filter *.json -File)) {
        $oldJson = (& git -C $repoRoot show "${tag}:udf-metadata/$($file.Name)" 2>$null) -join "`n"
        if ([string]::IsNullOrWhiteSpace($oldJson)) {
            # 新模块/新元数据文件：新增 UDF 允许；删除/改名由 api-compat 捕获。
            continue
        }
        $currentJson = Get-Content -Raw -Encoding UTF8 $file.FullName
        $oldMeta = Get-MetadataSignatures -Json $oldJson
        $curMeta = Get-MetadataSignatures -Json $currentJson
        $oldCount += $oldMeta.Count
        $curCount += $curMeta.Count
        foreach ($name in $oldMeta.Keys) {
            if (-not $curMeta.ContainsKey($name)) {
                $metaFailures += "REMOVED $name (was: $($oldMeta[$name]))"
            } elseif ($curMeta[$name] -ne $oldMeta[$name]) {
                $metaFailures += "CHANGED $name : $($oldMeta[$name]) -> $($curMeta[$name])"
            }
        }
    }
    Write-Host "  baseline tag=$tag ; old metadata functions=$oldCount, current=$curCount"
    if ($metaFailures.Count -gt 0) {
        $failed += "metadata-compat"
        foreach ($f in $metaFailures) { Write-Host "  [FAIL] $f" }
    } else {
        Write-Host "[PASS] metadata full signatures unchanged relative to $tag (additions allowed)."
    }
}

if ($failed.Count -gt 0) {
    Write-Host ""
    Write-Host "[FAIL] 生成物/文档/API 兼容检查未通过：$($failed -join ', ')。执行以下命令修复后重试：" -ForegroundColor Red
    Write-Host "       python tools/udfgen.py generate"
    Write-Host "       python tools/udfgen.py generate-api"
    exit 1
}
Write-Host ""
Write-Host "[PASS] UDF 生成物、api-reference 与最近 tag 的 UDF 签名兼容检查通过。"
exit 0
