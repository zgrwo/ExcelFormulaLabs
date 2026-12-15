using System;
using System.Collections.Generic;
using System.Linq;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Factorization;
using ExcelFormulaLabs.Foundation;

namespace ExcelFormulaLabs.Analytics
{
    /// <summary>
    /// Regression: OLS, WLS, Ridge, ANOVA, factor importance.
    /// Ported from RegressUtils.bas. Backed by MathNet.Numerics.
    /// </summary>
    internal static class RegressionCore
    {
        // TSS 的 yMean 用增量式（mean += (x-mean)/++m，与 MathNet ArrayStatistics.Mean /
        // StatsCore.Mean 同式）：常量 y≈1e308 时 Sum()/n 溢出 +Inf，tss=Σ(y-ȳ)² 含 NaN 项 →
        // 误报 "numerically unstable"；增量均值下常量 y 的 dev 精确为 0，tss=0 正确命中
        // constant-response 守卫（诊断准确，数值语义不变）。
        private static double IncrementalMean(IEnumerable<double> v)
        {
            double m = 0; int k = 0;
            foreach (double x in v) m += (x - m) / ++k;
            return m;
        }

        /// <summary>响应量纲极端（max|y| &lt; 1e-150 或 &gt; 1e150）时按 max|y| 归一化；
        /// 返回 true 时 work 为缩放后的 y，scale 为原量纲因子。常规量纲返回原始数组不变
        /// （与 FitOLSCore 的 D-4 策略一致，避免常规结果逐位变化）。</summary>
        private static bool TryNormalizeResponse(double[] y, out double[] work, out double scale)
        {
            scale = 0;
            foreach (double v in y)
            {
                double a = Math.Abs(v);
                if (a > scale) scale = a;
            }
            if (!(scale > 0 && !double.IsInfinity(scale) && (scale < 1e-150 || scale > 1e150)))
            {
                scale = 1.0;
                work = y;
                return false;
            }
            work = new double[y.Length];
            for (int i = 0; i < y.Length; i++) work[i] = y[i] / scale;
            return true;
        }

        /// <summary>把归一化域的平方和回缩到原 y 量纲；真值不可表示（上溢/下溢到 0）→ NaN。</summary>
        private static double RestoreSquaredScale(double normalized, double scale)
        {
            if (normalized == 0.0) return 0.0;
            double r = normalized * scale * scale;
            return double.IsNaN(r) || double.IsInfinity(r) || r == 0.0 ? double.NaN : r;
        }

        /// <summary>列 2-范数（maxAbs 归一化平方和，防止 1e154+ 列 Σx² 上溢为 Inf）。</summary>
        private static double StableColumnNorm(Matrix<double> m, int col, int rows)
        {
            double max = 0;
            for (int i = 0; i < rows; i++)
            {
                double a = Math.Abs(m[i, col]);
                if (a > max) max = a;
            }
            if (max == 0) return 0;
            double s = 0;
            for (int i = 0; i < rows; i++)
            {
                double t = m[i, col] / max;
                s += t * t;
            }
            double norm = max * Math.Sqrt(s);
            // 真范数超出 double 表示 → 退回 max（相对判据仍有意义，避免 Inf 传播）。
            return double.IsInfinity(norm) ? max : norm;
        }

        /// <summary>
        /// Ordinary Least Squares regression. Minimizes sum of squared residuals.
        /// Used by REGRESS.OLS.
        /// </summary>
        /// <param name="X">Design matrix (n observations × p predictors).</param>
        /// <param name="y">Response vector (length n).</param>
        /// <param name="addIntercept">If true (default), prepends a column of 1s to X
        /// so the model includes an intercept (y = b0 + b1*X1 + ...).
        /// Set false when design matrix already contains an intercept column.</param>
        internal static Dictionary<string, object> FitOLS(double[,] X, double[] y, bool addIntercept = true)
        {
            NumericGuard.AgainstNonFinite(X, y);
            int n = X.GetLength(0), origP = X.GetLength(1);
            if (n == 0 || y.Length == 0)
                throw new ArgumentException(
                    "Input data is empty. Regression requires at least one observation.");
            if (y.Length != n)
                throw new ArgumentException(
                    $"Y length ({y.Length}) must equal X row count ({n}).");
            int p; double[,] Xaug;
            if (addIntercept) { p = origP + 1; Xaug = PrependIntercept(X); }
            else { p = origP; Xaug = X; }
            var matX = Matrix<double>.Build.DenseOfArray(Xaug);
            var vecY = Vector<double>.Build.Dense(y);
            return FitOLSCore(matX, vecY, n, p, "OLS", addIntercept);
        }

        /// <summary>
        /// Shared OLS solver called by FitOLS (from double[,]) and FitWLS
        /// (from pre-weighted MathNet matrices). Avoids a double allocation
        /// in the WLS path: FitWLS builds MathNet matrices directly instead of
        /// going through an intermediate managed array.
        /// </summary>
        private static Dictionary<string, object> FitOLSCore(
            Matrix<double> matX, Vector<double> vecY, int n, int p, string op = "OLS",
            bool addIntercept = true)
        {
            // df 检查提前到 QR 之前：Thin QR 需要 n ≥ p（MathNet 对宽矩阵抛 NotSupportedException）。
            int df = n - p;
            if (df <= 0)
                throw new ArgumentException(
                    $"Cannot compute standard errors: degrees of freedom is {df} (n={n}, p={p}). Need n > p.");
            // 极端量纲响应归一（2026-10-10 审查 D-4）：回归对 y 的公共正缩放**完全等变**——
            // β→β/c、sse→sse/c²、se→se/c、residuals/fitted→/c，而 r²/adjR²/t/p 不变。
            // 缺陷：y ≲ 1e-162 时 Σ(y−ȳ)² 下溢为**精确 0**，与"真常量响应"数值上不可区分
            // → 误报 "constant response variable y" 拒绝拟合（真值 β=1e-200、r²=1 完全可表示）；
            // y ≳ 1e154 时 TSS 上溢。仅在极端量纲下归一化，常规量纲保持原路径的逐位结果
            // （与 StatsCore 的 maxAbs 回退同策略：只在主路径失效时启用）。
            double yScale = 0;
            foreach (double v in vecY) { double a = Math.Abs(v); if (a > yScale) yScale = a; }
            bool normalizeY = yScale > 0 && !double.IsInfinity(yScale)
                              && (yScale < 1e-150 || yScale > 1e150);
            if (normalizeY) vecY = vecY / yScale;
            // 用 Thin QR 求解而非正规方程 X'X：正规方程把设计矩阵条件数**平方**，
            // cond(X) > 1e8 时在 double 精度下静默返回错误系数（Hilbert 12×8 实测
            // ‖β−βtrue‖≈10.9 而 r²=1.000000000000，报表看似完美）。QR 是后向稳定分解，
            // 精度只随 cond(X)（非 cond(X)²）退化；(X'X)⁻¹ 对角线由 R⁻¹ 求（R 良态，避免二次平方）。
            QR<double> qr;
            Vector<double> beta;
            try
            {
                qr = matX.QR(QRMethod.Thin);
                beta = qr.Solve(vecY);
            }
            catch (Exception ex) when (ExceptionFilters.IsCatchable(ex))
            { throw new ArgumentException(ErrorMsg.Get("REGRESS_RankDeficient"), ex); }

            var fitted = matX * beta;
            var residuals = vecY - fitted;
            double sse = residuals.DotProduct(residuals);
            // TSS 定义随模型形式切换（P0-3，对齐 statsmodels/R 口径）：
            //   含截距 → 中心化 TSS = Σ(y−ȳ)²（标准 R² 定义）；
            //   无截距 → 非中心化 TSS = Σy²（无截距模型不含"被解释的均值"，用中心化形式会
            //   与生态口径不一致，且可为负）。实测 X=[1;2;3], y=[1,2,4]：
            //   中心化 → 0.923469387755102（旧实现），非中心化 → 0.9829931972789115（statsmodels）。
            double tss;
            if (addIntercept)
            {
                // 单遍中心化形式 Σ(y−ȳ)²：两遍公式 y'y−(Σy)²/n 在大均值 y（量级/散布比
                // ≥1e12）时灾难性抵消，R² 静默错误（DoeAnalysisCore 同用稳定形式）。
                double yMean = IncrementalMean(vecY);
                tss = 0;
                for (int i = 0; i < n; i++) { double d = vecY[i] - yMean; tss += d * d; }
            }
            else
            {
                tss = 0;
                for (int i = 0; i < n; i++) tss += vecY[i] * vecY[i];
            }
            if (double.IsNaN(tss) || double.IsInfinity(tss))
                throw new ArgumentException(
                    $"Cannot fit {op}: total sum of squares is numerically unstable " +
                    "(response values too large for double precision).");
            if (tss == 0)  // 判据须精确零：Math.Abs(tss) < 1e-15 绝对阈值会把 1e-9 量纲 y 的 tss=2e-18 误判为常量响应抛错。TSS 是平方和（非负），真常量时精确为 0
                throw new ArgumentException(addIntercept
                    ? $"Cannot fit {op}: total sum of squares is zero (constant response variable y)."
                    : $"Cannot fit {op}: uncentered total sum of squares is zero (response variable y is identically zero).");
            double r2 = 1.0 - sse / tss;
            double adjR2 = 1.0 - (1.0 - r2) * (n - 1) / (double)df;
            double sigma2 = sse / df;
            // (X'X)⁻¹ = R⁻¹ R⁻ᵀ（X = QR ⇒ X'X = R'R）。对角线 = Σ_k R⁻¹[j,k]²。
            // 逐列相对守卫（R2-1）：|R[j,j]| 与本列范数比较，而非全列最大对角。全局
            // maxDiag 会把小尺度但合法的列误判共线——混合量纲设计（截距 norm=√n≈71 与
            // 预测列 norm≈1e14）中 maxDiag 由大列决定，阈值反把截距列判为秩亏
            // （OLS amp=1e13 整表被拒，而 cond=1.155e13 在 1e14 政策内）。
            // 判据：列 j 的正交剩余范数 ≤ max(n,p)·eps·‖Aⱼ‖ ⇒ 与前序列数值线性相关。
            var R = qr.R;
            double diagTolFactor = Math.Max(n, p) * 2.220446049250313e-16;
            for (int j = 0; j < p; j++)
            {
                double colNorm = StableColumnNorm(matX, j, n);
                if (Math.Abs(R[j, j]) <= Math.Max(colNorm, 1e-300) * diagTolFactor)
                    throw new ArgumentException(
                        $"Cannot fit {op}: design matrix X is near-singular (highly collinear columns). " +
                        "Consider removing redundant predictors or using ridge regression (REGRESS.RIDGE).");
            }
            // cond(R)=cond(X) > 1e14 必须拒绝（对齐 LINALG.SOLVE 的 1e14 政策）：对角守卫
            // 只能捕获列精确共线；Hilbert 16×14（cond=1.9e17，rank=12<14）R 对角均高于阈值
            // 但系数最大误差 8.8 而 r²=1。QR 正交变换不改变奇异值，cond>1e14 时解的有效
            // 位数不足 2 位，须显式拒绝而非静默返回错误系数。
            // 条件数估计必须与 QR 求解同处一个异常包装内（2026-10-10 审查 D-5）：
            // R.ConditionNumber() 内部走托管 SVD，列量级 ≥1e160 时不收敛并抛
            // MathNet NonConvergenceException——它**不是** ArgumentException，会绕过下方所有
            // 参数化拒绝路径，用户只得到裸 #VALUE!。同族 LinalgCore.ConditionNumber/Solve/Rank
            // 均先按 MaxAbs 归一化再分解；此处**保持不归一化**（归一化会改变既有 cond 数值与
            // 1e14 拒绝阈值），仅把异常类型对齐，使用户拿到与同族一致的诊断。
            double condEst;
            try { condEst = R.ConditionNumber(); }
            catch (Exception ex) when (ExceptionFilters.IsCatchable(ex))
            {
                throw new ArgumentException(
                    $"Cannot fit {op}: condition number estimation failed to converge " +
                    "(design matrix columns are too extreme in magnitude). Standardize the columns " +
                    "or use ridge regression (REGRESS.RIDGE).", ex);
            }
            if (double.IsNaN(condEst) || double.IsInfinity(condEst) || condEst > 1e14)
                throw new ArgumentException(
                    $"Cannot fit {op}: design matrix X is too ill-conditioned for a reliable solution " +
                    $"(condition number = {condEst.ToString("E3", System.Globalization.CultureInfo.InvariantCulture)}; " +
                    "guard threshold 1e14). Remove collinear predictors, standardize the columns, " +
                    "or use ridge regression (REGRESS.RIDGE).");
            var Rinv = R.Inverse();
            var xtxInvDiag = new double[p];
            for (int j = 0; j < p; j++)
            {
                double s = 0.0;
                for (int k = j; k < p; k++) { double v = Rinv[j, k]; s += v * v; }
                xtxInvDiag[j] = s;
            }
            // defence-in-depth — residual squares can still overflow for extreme
            // y values even when X is stable (guard placed after the near-singular
            // check so the more specific X diagnosis wins).
            if (double.IsNaN(sse) || double.IsInfinity(sse))
                throw new ArgumentException(
                    $"Cannot fit {op}: residual sum of squares is numerically unstable " +
                    "(response values too large for double precision).");
            var se = new double[p];
            var tStat = new double[p];
            var pVal = new double[p];
            for (int j = 0; j < p; j++)
            {
                // Clamp tiny negative diagonal values from numerical noise before sqrt —
                // otherwise NaN would silently leak into t_stats/p_values.
                double varJ = sigma2 * xtxInvDiag[j];
                se[j] = Math.Sqrt(varJ > 0.0 ? varJ : 0.0);
                tStat[j] = beta[j] / se[j];
                // L4 output sentinel: se==0 (perfect fit / degenerate diagonal) yields
                // ±Inf or 0/0 — normalise to NaN so no non-finite value leaks out.
                if (double.IsNaN(tStat[j]) || double.IsInfinity(tStat[j])) tStat[j] = double.NaN;
                pVal[j] = StatsCore.TStatPValue(Math.Abs(tStat[j]), df);
            }

            // 回缩到原始响应量纲（仅在归一化路径）：逐次乘 c 而非一次乘 c²——c² 自身可能
            // 下溢为 0（y≈1e-200）或上溢为 Inf（y≈1e200），那会把可表示的量错算成 0/NaN。
            if (normalizeY)
            {
                for (int j = 0; j < beta.Count; j++) { beta[j] *= yScale; se[j] *= yScale; }
                for (int i = 0; i < n; i++) { residuals[i] *= yScale; fitted[i] *= yScale; }
                sse = RestoreSquaredScale(sse, yScale);
            }

            return new Dictionary<string, object>
            {
                ["coefficients"] = beta.ToArray(),
                ["sse"] = sse, ["r_squared"] = r2, ["adj_r_squared"] = adjR2,
                ["residuals"] = residuals.ToArray(), ["fitted_values"] = fitted.ToArray(),
                ["standard_errors"] = se, ["t_stats"] = tStat, ["p_values"] = pVal,
                ["n"] = (long)n, ["df"] = (long)df,
            };
        }

        /// <summary>
        /// Weighted Least Squares regression. Minimises Σ wᵢ(yᵢ - xᵢβ)².
        /// Computes coefficients via sqrt(w)-transformed OLS (standard approach).
        /// SSE/R²/adj-R² 与 SE/t/p 统一为**加权（sqrt(w) 变换）尺度**（与 statsmodels WLS 的
        /// ssr/rsquared 一致）；仅 residuals/fitted_values 保留原始尺度，便于与输入 y 直接比较。
        /// Used by REGRESS.WLS.
        /// </summary>
        /// <param name="X">Design matrix (n observations × p predictors).</param>
        /// <param name="y">Response vector (length n).</param>
        /// <param name="w">Weight vector (length n); must be non-negative.</param>
        /// <param name="addIntercept">If true (default), prepends a column of 1s
        /// before applying weights. The intercept column is weighted along with
        /// the data columns, producing correct WLS estimates.</param>
        internal static Dictionary<string, object> FitWLS(double[,] X, double[] y, double[] w, bool addIntercept = true)
        {
            NumericGuard.AgainstNonFinite(X, y);
            int n = X.GetLength(0), origP = X.GetLength(1);
            int p; double[,] Xaug;
            if (addIntercept) { p = origP + 1; Xaug = PrependIntercept(X); }
            else { p = origP; Xaug = X; }
            // Dimension validation
            if (y.Length != n)
                throw new ArgumentException(ErrorMsg.Get("REGRESS_YLengthMismatch", y.Length, n));
            if (w.Length != n)
                throw new ArgumentException(ErrorMsg.Get("REGRESS_WeightLengthMismatch", w.Length, n));
            // Reject negative/NaN/Infinity weights
            for (int i = 0; i < w.Length; i++)
                if (w[i] < 0 || double.IsNaN(w[i]) || double.IsInfinity(w[i]))
                    throw new ArgumentException(ErrorMsg.Get("REGRESS_InvalidWeight", i, w[i]));
            // 全零权重时加权响应恒为零 → FitOLSCore 会误报 "constant response y"（且消息
            // 冠 OLS）；须显式给出权重诊断，不让"无数据"伪装成"常量响应"。
            bool anyPositive = false;
            foreach (double wi in w) if (wi > 0) { anyPositive = true; break; }
            if (!anyPositive)
                throw new ArgumentException(
                    "Cannot fit WLS: all weights are zero — the weighted model is undefined.");
            bool normalizeY = TryNormalizeResponse(y, out double[] yWork, out double yScale);
            var matXw = Matrix<double>.Build.Dense(n, p);
            var vecYw = Vector<double>.Build.Dense(n);
            // 权重归一化（R2-4）：WLS 解/加权 TSS/R² 对 w→c·w 不变，但直接用原始权重的
            // √w 会量纲失衡——1e-300 权重的加权响应被压到 1e-250（tss 下溢 → 假
            // "constant response"），1e308 权重把平方和推过 DBL_MAX（假 "unstable"）。
            // 先除 wMax 再开方（anyPositive 已保证 wMax>0）。
            double wMax = 0;
            for (int i = 0; i < n; i++) if (w[i] > wMax) wMax = w[i];
            var wN = new double[n];
            for (int i = 0; i < n; i++) wN[i] = w[i] / wMax;
            for (int i = 0; i < n; i++)
            {
                double sw = Math.Sqrt(wN[i]);
                for (int j = 0; j < p; j++) matXw[i, j] = Xaug[i, j] * sw;
                vecYw[i] = yWork[i] * sw;
            }
            var result = FitOLSCore(matXw, vecYw, n, p, "WLS", addIntercept); // Xw already has intercept column
            // Override residuals and fitted_values to ORIGINAL scale (coefficients are
            // identical on both scales; only the residual display scale differs).
            var beta = (double[])result["coefficients"];
            double[] fittedOrig = new double[n];
            double[] residualsOrig = new double[n];
            for (int i = 0; i < n; i++)
            {
                double fit = 0;
                for (int j = 0; j < p; j++) fit += Xaug[i, j] * beta[j];
                fittedOrig[i] = fit;
                residualsOrig[i] = yWork[i] - fit;
            }
            result["fitted_values"] = fittedOrig;
            result["residuals"] = residualsOrig;
            // FitOLSCore 的 sse 已是加权尺度（Σw·resid²），但其 TSS/R² 基于变换后序列的
            // 普通均值——WLS 的加权均值不是 sqrt(w)y 的算术均值。此处按 statsmodels 口径
            // 重算加权 TSS/R²（sse 复用原尺度残差的加权平方和）。
            double wSum = 0, wySum = 0;
            for (int i = 0; i < n; i++) { wSum += wN[i]; wySum += wN[i] * yWork[i]; }
            double yMeanW = wySum / wSum;
            double sseW = 0, tssW = 0;
            for (int i = 0; i < n; i++)
            {
                sseW += wN[i] * residualsOrig[i] * residualsOrig[i];
                // TSS 定义同 FitOLSCore（P0-3）：无截距用非中心化加权 Σw·y²。
                double dev = addIntercept ? yWork[i] - yMeanW : yWork[i];
                tssW += wN[i] * dev * dev;
            }
            if (double.IsNaN(tssW) || double.IsInfinity(tssW) ||
                double.IsNaN(sseW) || double.IsInfinity(sseW))
                throw new ArgumentException(
                    "Cannot fit WLS: weighted residual/total sum of squares is numerically unstable " +
                    "(response/weight values too large for double precision).");
            if (tssW == 0)
                throw new ArgumentException(addIntercept
                    ? "Cannot fit WLS: weighted total sum of squares is zero (constant weighted response)."
                    : "Cannot fit WLS: uncentered weighted total sum of squares is zero (weighted response is identically zero).");
            double r2W = 1.0 - sseW / tssW;
            // sse 对外契约 = Σw·resid²（原始权重）：归一化域结果乘回 wMax；真值不可表示
            // （wMax=1e308 且 sseW·wMax 溢出）→ NaN 封顶（模块约定）。
            if (normalizeY)
            {
                // 同时回缩 y 量纲（系数/标准误/残差/拟合值 ×scale）与权重（sse ×wMax）。
                for (int j = 0; j < p; j++) beta[j] *= yScale;
                var se = (double[])result["standard_errors"];
                for (int j = 0; j < se.Length; j++) se[j] *= yScale;
                for (int i = 0; i < n; i++) { fittedOrig[i] *= yScale; residualsOrig[i] *= yScale; }
            }
            double sseOut = normalizeY
                ? StatsCore.Product(new[] { sseW, wMax, yScale, yScale })
                : sseW * wMax;
            result["sse"] = double.IsNaN(sseOut) || double.IsInfinity(sseOut)
                            || (sseW > 0.0 && sseOut == 0.0) ? double.NaN : sseOut;
            result["r_squared"] = r2W;
            result["adj_r_squared"] = 1.0 - (1.0 - r2W) * (n - 1) / (double)(n - p);
            return result;
        }

        /// <summary>
        /// Ridge regression with L2 regularization: solves the augmented least-squares
        /// problem min‖y−Xβ‖²+λ‖β_pen‖² via Thin QR on [X; √λ·I] (numerically stable for
        /// ill-conditioned X; λ=0 degrades to plain OLS). The intercept is not penalised.
        /// Shrinks coefficients to reduce overfitting. No standard errors or p-values
        /// (inferential statistics are not valid under regularization).
        /// Used by REGRESS.RIDGE.
        /// </summary>
        /// <param name="X">Design matrix (n observations × p predictors).</param>
        /// <param name="y">Response vector (length n).</param>
        /// <param name="lambda">L2 regularisation strength (must be finite, ≥ 0).</param>
        /// <param name="addIntercept">If true (default), prepends a column of 1s and
        /// sets I[0,0]=0 so the intercept is not penalised by the L2 regularisation.</param>
        internal static Dictionary<string, object> FitRidge(double[,] X, double[] y, double lambda = 1.0, bool addIntercept = true)
        {
            NumericGuard.AgainstNonFinite(X, y);
            if (double.IsNaN(lambda) || double.IsInfinity(lambda))
                throw new ArgumentException(ErrorMsg.Get("REGRESS_LambdaNotFinite", lambda));
            // negative lambda makes XtX+λI non-positive-definite and silently returns wrong
            // coefficients; documented contract is lambda >= 0.
            if (lambda < 0)
                throw new ArgumentException(
                    $"Cannot fit Ridge: lambda must be non-negative (got {lambda}).");
            int n = X.GetLength(0), origP = X.GetLength(1);
            // Ridge 须有 y/X 维度与空输入校验（同 FitOLS/FitWLS 口径）：缺校验时失配落 MathNet 裸异常（信息不可读）。
            if (n == 0 || y.Length == 0)
                throw new ArgumentException(
                    "Input data is empty. Regression requires at least one observation.");
            if (y.Length != n)
                throw new ArgumentException(
                    $"Y length ({y.Length}) must equal X row count ({n}).");
            int p; double[,] Xaug;
            if (addIntercept) { p = origP + 1; Xaug = PrependIntercept(X); }
            else { p = origP; Xaug = X; }
            bool normalizeY = TryNormalizeResponse(y, out double[] yWork, out double yScale);
            var matX = Matrix<double>.Build.DenseOfArray(Xaug);
            var vecY = Vector<double>.Build.Dense(yWork);
            // 用**增广 Thin QR** 而非显式正规方程（X'X+λI）：cond(X'X) = cond(X)²，λ 相对
            // 数据尺度较小时（λ=0 合法）病态矩阵的系数错得离谱但全部有限，NaN/Inf 守卫
            // 形同虚设（静默错误结果）。把惩罚项作为额外的 √λ·I 行拼进设计矩阵后对
            // [X;√λI] 做 Thin QR：Ridge 的最小二乘问题 min‖y−Xβ‖²+λ‖β_pen‖² 等价于对
            // 增广矩阵的 OLS，QR 是后向稳定分解（精度只随 cond(X_aug) 而非其平方退化，且
            // cond(X_aug) ≤ sqrt(cond(X'X+λI))）。addIntercept 时截距列不惩罚（增广行该列
            // 为 0），λ=0 时退化为与 FitOLSCore 相同的纯 QR 路径。
            int penCount = addIntercept ? p - 1 : p; // 被 L2 惩罚的列数（截距除外）
            var Xa = Matrix<double>.Build.Dense(n + penCount, p);
            var ya = Vector<double>.Build.Dense(n + penCount);
            for (int i = 0; i < n; i++)
            {
                ya[i] = vecY[i];
                for (int j = 0; j < p; j++) Xa[i, j] = matX[i, j];
            }
            double sqrtL = Math.Sqrt(lambda);
            for (int t = 0; t < penCount; t++)
                Xa[n + t, addIntercept ? t + 1 : t] = sqrtL; // 增广行：√λ·β_pen = 0
            QR<double> qr;
            Vector<double> beta;
            try
            {
                qr = Xa.QR(QRMethod.Thin);
                beta = qr.Solve(ya);
            }
            catch (Exception ex) when (ExceptionFilters.IsCatchable(ex))
            {
                throw new ArgumentException(
                    "Cannot fit Ridge: augmented design is rank-deficient. " +
                    "Increase lambda or remove collinear predictors.", ex);
            }
            // 相对 R 对角守卫（同 FitOLSCore）：增广矩阵奇异值 ≥ √λ，只有当 λ 低于数据尺度的
            // 双精度噪声（λ ≈ eps²·‖X‖²）时才会数值秩亏。λ 太小 → 显式报错而非静默错误系数；
            // λ 足够大（含 λ=0 且 X 满秩）→ 正常求解。
            var R = qr.R;
            // 逐列相对守卫（R2-1，同 FitOLSCore）：与本列（增广后）范数比较。原先的
            // dataScale（全表 max）会把截距列（norm≈√n≈10）与 1e16 量级预测列同阈比较，
            // 大尺度且良态的 Ridge 输入（λ=1..1e300）整表被拒。
            double diagTolFactor = Math.Max(n + penCount, p) * 2.220446049250313e-16;
            for (int j = 0; j < p; j++)
            {
                double colNorm = StableColumnNorm(Xa, j, n + penCount);
                if (Math.Abs(R[j, j]) <= Math.Max(colNorm, 1e-300) * diagTolFactor)
                    throw new ArgumentException(
                        "Cannot fit Ridge: design matrix X is near-singular and lambda is too small " +
                        "to regularize at the data scale. Try increasing lambda (e.g. lambda=10 or larger).");
            }
            // 纵深防御（保留）：极端数据下仍可能溢出为 NaN/Inf。
            for (int j = 0; j < p; j++)
                if (double.IsNaN(beta[j]) || double.IsInfinity(beta[j]))
                    throw new ArgumentException(
                        "Cannot fit Ridge: coefficients contain NaN/Infinity. " +
                        "The design matrix may be near-singular and lambda is too small to regularize effectively. " +
                        "Try increasing lambda (e.g. lambda=10 or larger).");
            var fitted = matX * beta;
            var residuals = vecY - fitted;
            double sse = residuals.DotProduct(residuals);
            // TSS 定义随模型形式切换（同 FitOLSCore/FitWLS）：含截距中心化，无截距非中心化。
            double tss;
            if (addIntercept)
            {
                double yMean = IncrementalMean(vecY);
                tss = 0;
                for (int i = 0; i < n; i++) { double d = vecY[i] - yMean; tss += d * d; }
            }
            else
            {
                tss = 0;
                for (int i = 0; i < n; i++) tss += vecY[i] * vecY[i];
            }
            // same numerical-stability guard as FitOLSCore (Inf−Inf=NaN silent leak).
            if (double.IsNaN(sse) || double.IsInfinity(sse))
                throw new ArgumentException(
                    "Cannot fit Ridge: residual sum of squares is numerically unstable " +
                    "(response values too large for double precision).");
            if (double.IsNaN(tss) || double.IsInfinity(tss))
                throw new ArgumentException(
                    "Cannot fit Ridge: total sum of squares is numerically unstable " +
                    "(response values too large for double precision).");
            if (tss == 0)  // 判据须精确零：Math.Abs(tss) < 1e-15 绝对阈值会把 1e-9 量纲 y 的 tss=2e-18 误判为常量响应抛错。TSS 是平方和（非负），真常量时精确为 0
                throw new ArgumentException(addIntercept
                    ? "Cannot fit Ridge: total sum of squares is zero (constant response variable y)."
                    : "Cannot fit Ridge: uncentered total sum of squares is zero (response variable y is identically zero).");

            // r² 在归一化尺度计算；随后回缩 sse/系数/残差到原始 y 量纲。
            double r2 = 1.0 - sse / tss;
            if (normalizeY)
            {
                for (int j = 0; j < p; j++) beta[j] *= yScale;
                for (int i = 0; i < n; i++) { residuals[i] *= yScale; fitted[i] *= yScale; }
                sse = RestoreSquaredScale(sse, yScale);
            }

            return new Dictionary<string, object>
            {
                ["coefficients"] = beta.ToArray(),
                ["sse"] = sse,
                ["r_squared"] = r2,
                ["residuals"] = residuals.ToArray(),
                ["fitted_values"] = fitted.ToArray(),
                ["lambda"] = lambda,
                // P0-2：df 必须与 FitOLS/FitWLS 同语义（残差自由度 n−p），否则同一张
                // REGRESS 报表里两个 df 含义相反（实测 n=5 含截距 p=3：OLS df=2 / Ridge df=3），
                // 而 user-manual「REGRESS 报表字段」表把 RIDGE 的 df 明确列为"自由度
                // （n − 变量数）"——旧实现（返回 p）与自家手册相悖。
                // n ≤ p（岭回归的合法用法）时 df ≤ 0，如实给出以表明"无残差自由度"。
                ["n"] = (long)n, ["df"] = (long)(n - p),
            };
        }

        /// <summary>
        /// One-way Analysis of Variance. Tests whether group means differ significantly.
        /// Groups passed as a jagged array (one array per group column).
        /// Used by REGRESS.ANOVA1.
        /// </summary>
        /// <returns>
        /// Dictionary: ss_between, ss_within, ss_total, df_between, df_within,
        /// df_total, ms_between, ms_within, f_stat, p_value, group_means, group_counts.
        /// p&lt;0.05 = at least one group mean differs significantly from the others.
        /// </returns>
        internal static Dictionary<string, object> AnovaOneWay(double[][] groups)
        {
            int k = groups.Length;
            if (k < 2)
                throw new ArgumentException(
                    "ANOVA requires at least 2 groups.");
            // Reject NaN/Inf in group data (防错原则1: avoid silent NaN propagation in means/SS)
            for (int i = 0; i < k; i++)
            {
                if (groups[i].Length == 0)
                    throw new ArgumentException(
                        $"Group {i} is empty. All groups must have at least one observation.");
                for (int j = 0; j < groups[i].Length; j++)
                    if (double.IsNaN(groups[i][j]) || double.IsInfinity(groups[i][j]))
                        throw new ArgumentException(
                            $"Group {i} contains {(double.IsNaN(groups[i][j]) ? "NaN" : "Infinity")} at index {j}. ANOVA requires finite values.");
            }
            // 公共尺度预归一（P1-3）：ANOVA 的 F/p 对全体数据的公共正缩放不变，但朴素均值
            // （LINQ Average 左折叠）在 1e308 量级溢出 → `means` 变 Inf → `(x−Inf)²` 变 Inf →
            // 抛"输入过大"，而真值有限（scipy.stats.f_oneway 在同一输入下同样返回 NaN）。
            // 库内 StatsCore.Mean/Sum 早已有缩放/补偿回退，此处口径分裂。
            // 做法：全体先除 c=maxAbs 再算——缩放域内不溢出，F/p 无需还原；SS/MS 与
            // group_means 按 c²/c 还原，不可表示则 NaN 封顶（与 Sum/Variance 同约定）。
            double c = 0;
            for (int i = 0; i < k; i++)
                for (int j = 0; j < groups[i].Length; j++)
                {
                    double a = Math.Abs(groups[i][j]);
                    if (a > c) c = a;
                }
            double invC = c > 0 ? 1.0 / c : 1.0;
            var scaled = new double[k][];
            var flatScaled = new List<double>();
            for (int i = 0; i < k; i++)
            {
                scaled[i] = new double[groups[i].Length];
                for (int j = 0; j < groups[i].Length; j++)
                {
                    scaled[i][j] = groups[i][j] * invC;
                    flatScaled.Add(scaled[i][j]);
                }
            }
            var meansScaled = scaled.Select(g => StatsCore.Mean(g)).ToArray();
            var counts = groups.Select(g => (long)g.Length).ToArray();
            double grand = StatsCore.Mean(flatScaled.ToArray());
            int totalN = groups.Sum(g => g.Length);

            double ssB = 0;
            for (int i = 0; i < k; i++) ssB += counts[i] * Math.Pow(meansScaled[i] - grand, 2);
            double ssW = 0;
            for (int i = 0; i < k; i++) ssW += scaled[i].Sum(x => Math.Pow(x - meansScaled[i], 2));

            double dfB = k - 1, dfW = totalN - k;
            if (dfW <= 0)
                throw new ArgumentException(
                    $"ANOVA requires at least 2 observations per group (df_within={dfW}).");

            // 有限极大值平方后仍可溢出（输入已拒绝 NaN/Inf 仍需守卫）；缩放域下不应到达。
            // P3-3：非有限和中**不必然**来自"输入过大"——c 为次正规量纲（|x| ≲ 5.6e-309）时
            // `1.0/c` 自身溢出 +Inf，缩放域内全是 ±Inf/NaN，和同样非有限（实测 c=1e-310）。
            // 旧文案只断言"too large in magnitude"，对**最小**量纲输入说"过大"是误导；
            // 此处文案须同时覆盖两个方向（数值逻辑不变，仍为显式拒绝而非返回错值）。
            if (double.IsNaN(ssB) || double.IsInfinity(ssB) || double.IsNaN(ssW) || double.IsInfinity(ssW))
                throw new ArgumentException(
                    "ANOVA failed: sums of squares are non-finite. The input scale is outside the range " +
                    "representable by the internal 1/max|x| pre-scaling — values are either too large in " +
                    "magnitude, or subnormal (|x| ≲ 5.6e-309, where that reciprocal overflows). " +
                    "Rescale the data to a moderate range and retry.");

            // Guard against degenerate data where all observations are identical
            // (within-group variance = 0 → F = 0/0 = NaN with no diagnostic message).
            // ssW 判据必须是精确零：`Math.Abs(ssW) < 1e-15` 绝对阈值把小量纲数据（ppm/ppb/nm
            // 级）误判为"组内完全一致"并抛错（{1e-9,2e-9,3e-9} 的 ssW=2e-18 < 1e-15）。
            // 方差平方和是尺度相关量，真常量组精确为 0，非有限值已在上方显式守卫。
            if (ssW == 0)
                throw new ArgumentException(
                    "ANOVA failed: within-group sum of squares is zero. " +
                    "All observations within each group are effectively identical.");
            double msB = ssB / dfB, msW = ssW / dfW;
            double f = msB / msW;
            double p = FDistPValue(f, dfB, dfW);

            // 还原到原始量纲：SS/MS × c²（c² 不可表示 → SS/MS 一律 NaN 封顶，F/p 仍有效）。
            // 下溢镜像（2026-10-10 审查 D-3）：c < √DBL_MIN ≈ 1.5e-162 时 c² 下溢为**精确 0**，
            // 此前走 else 分支把 SS/MS 静默乘成 0——与同一行的 F/p（由尺度化量算出，仍正确）
            // 自相矛盾（F=1.2 却 SS=0）。现与上溢侧同口径封顶 NaN。
            // 可达性：:516 的 ssW == 0 守卫已排除全零数据，故此处 c > 0，c2 == 0 必为下溢。
            double c2 = c * c;
            if (double.IsInfinity(c2) || c2 == 0.0)
            {
                ssB = double.NaN; ssW = double.NaN; msB = double.NaN; msW = double.NaN;
            }
            else
            {
                ssB *= c2; ssW *= c2; msB *= c2; msW *= c2;
            }
            var means = new double[k];
            for (int i = 0; i < k; i++) means[i] = meansScaled[i] * c;
            // ssB/ssW 各自有限但之和可溢出 ±Inf → NaN 封顶（f_stat/p_value 已守卫；
            // 模块约定不向 Excel 泄漏 ±Inf）。
            double ssTotal = ssB + ssW;
            if (double.IsInfinity(ssTotal)) ssTotal = double.NaN;

            return new Dictionary<string, object>
            {
                ["ss_between"] = ssB, ["ss_within"] = ssW, ["ss_total"] = ssTotal,
                ["df_between"] = dfB, ["df_within"] = dfW, ["df_total"] = totalN - 1,
                ["ms_between"] = msB, ["ms_within"] = msW,
                ["f_stat"] = f, ["p_value"] = p,
                ["group_means"] = means, ["group_counts"] = counts,
            };
        }

        /// <summary>
        /// Rank predictors by absolute t-statistic after standardizing columns.
        /// Standardizes X, fits OLS, then orders indices 0..p-1 by descending |t|.
        /// Higher rank = greater predictive importance.
        /// Used by REGRESS.FACTORIMP.
        /// </summary>
        /// <returns>Column indices sorted most-to-least important.</returns>
        internal static int[] FactorImportance(double[,] X, double[] y)
        {
            NumericGuard.AgainstNonFinite(X, y);
            int n = X.GetLength(0), p = X.GetLength(1);
            if (n < 2)
                throw new ArgumentException(
                    "Factor importance requires at least 2 observations.");
            // First pass: compute means and standard deviations; flag constant columns
            var means = new double[p];
            var sds = new double[p];
            var constCols = new bool[p];
            int activeCols = 0;
            for (int j = 0; j < p; j++)
            {
                // 增量均值 + maxAbs 归一化：`mean += X[i,j]` 对 1e308 级列求和溢出 +Inf →
                // sd=Inf → 被误判为常量列并排到最后（静默错序）。① 增量均值（同
                // IncrementalMean 公式）避免和溢出；② 偏差平方和仍可能溢出（(2e307)²=4e614）
                // 时，按列 maxAbs 归一化后再算 sd 并乘回尺度（同 SolveCore.FitExpanded 的
                // 既有回退模式）。
                double mean = 0, sd = 0;
                for (int i = 0; i < n; i++) mean += (X[i, j] - mean) / (i + 1);
                double maxAbs = 0;
                for (int i = 0; i < n; i++) { double a = Math.Abs(X[i, j]); if (a > maxAbs) maxAbs = a; }
                double ss = 0;
                if (!double.IsNaN(mean) && !double.IsInfinity(mean))
                    for (int i = 0; i < n; i++) { double d = X[i, j] - mean; ss += d * d; }
                // ss 上溢/下溢（1e154+ 平方 Inf；1e-170 平方下溢 0）时按列 maxAbs 归一化
                // 回退（R1-7）：`ss == 0 && maxAbs > 0` 不是常量列而是小量纲下溢，
                // 直接判常量会把有效因子排到最后（镜像 SolveCore.FitExpanded 的模式）。
                if (ss > 0 && !double.IsInfinity(ss) && maxAbs > 0)
                {
                    sd = n > 1 ? Math.Sqrt(ss / (n - 1)) : 0.0;
                }
                else if (maxAbs > 0)
                {
                    double muScaled = 0;
                    for (int i = 0; i < n; i++) muScaled += (X[i, j] / maxAbs - muScaled) / (i + 1);
                    double ssScaled = 0;
                    for (int i = 0; i < n; i++) { double d = X[i, j] / maxAbs - muScaled; ssScaled += d * d; }
                    mean = muScaled * maxAbs;
                    sd = n > 1 ? Math.Sqrt(ssScaled / (n - 1)) * maxAbs : 0.0;
                }
                means[j] = mean;
                sds[j] = sd;
                // sd 判据为精确零：`sd < 1e-12` 绝对阈值在 1e-9 量级数据（sd~1e-9）下
                // 误判常数列。标准差与数据同尺度，真常量列精确为 0；sd=NaN/Inf（防御性）
                // 同样视为常量列跳过标准化。
                if (!(sd > 0) || double.IsInfinity(sd))
                {
                    constCols[j] = true;
                    System.Diagnostics.Debug.WriteLine(
                        $"[FactorImportance] Column {j} has zero variance (constant); ranked least important.");
                }
                else activeCols++;
            }
            // All columns constant → no meaningful ranking
            if (activeCols == 0)
                return Enumerable.Range(0, p).ToArray();
            // Build reduced design matrix excluding constant columns
            var Xs = new double[n, activeCols];
            var colMap = new int[activeCols];
            int aj = 0;
            for (int j = 0; j < p; j++)
            {
                if (constCols[j]) continue;
                colMap[aj] = j;
                for (int i = 0; i < n; i++) Xs[i, aj] = (X[i, j] - means[j]) / sds[j];
                aj++;
            }
            // Fit OLS to reduced model (standardized columns already centered — no intercept needed)
            // y 的 TSS 平方和对 1e308 级响应溢出会误抛 "unstable"——t 统计量对 y 的正缩放
            // 不变，先按 maxAbs 缩放响应再拟合。
            double yMax = 0;
            for (int i = 0; i < y.Length; i++) { double a = Math.Abs(y[i]); if (a > yMax) yMax = a; }
            double[] yFit = y;
            if (yMax > 0 && !double.IsInfinity(yMax))
            {
                yFit = new double[y.Length];
                for (int i = 0; i < y.Length; i++) yFit[i] = y[i] / yMax;
            }
            var result = FitOLS(Xs, yFit, addIntercept: false);
            var tReduced = (double[])result["t_stats"];
            var tFull = new double[p]; // constCols entries remain 0.0
            for (int rj = 0; rj < activeCols; rj++)
                tFull[colMap[rj]] = tReduced[rj];
            return Enumerable.Range(0, p).OrderByDescending(j => Math.Abs(tFull[j])).ToArray();
        }

        /// <summary>
        /// Prepend a column of 1.0 to the design matrix as the intercept term.
        /// Returns a new array; does not mutate the input.
        /// </summary>
        private static double[,] PrependIntercept(double[,] X)
        {
            int n = X.GetLength(0), p = X.GetLength(1);
            var Xaug = new double[n, p + 1];
            for (int i = 0; i < n; i++)
            {
                Xaug[i, 0] = 1.0;
                for (int j = 0; j < p; j++) Xaug[i, j + 1] = X[i, j];
            }
            return Xaug;
        }

        private static double FDistPValue(double f, double df1, double df2)
        {
            double x = df2 / (df2 + df1 * f);
            // BetaRegularized(df2/2, df1/2, x) = P(F > f) — the upper-tail p-value directly.
            // Do NOT add 1.0- here; StatsCore.TStatPValue uses a different
            // parameterisation that returns the two-tailed p-value directly.
            return MathNet.Numerics.SpecialFunctions.BetaRegularized(df2 / 2.0, df1 / 2.0, x);
        }
    }
}
