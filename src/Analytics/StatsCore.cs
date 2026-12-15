using System;
using System.Linq;
using MathNet.Numerics.Statistics;
using ExcelFormulaLabs.Foundation;

namespace ExcelFormulaLabs.Analytics
{
    /// <summary>
    /// Descriptive statistics, inference, distributions, and correlation.
    /// Ported from StatsUtils.bas. All methods are <c>internal static</c>.
    /// UDF wrappers in StatsUdf.cs call these via <see cref="ElementWiseMapper"/>.
    /// </summary>
    internal static class StatsCore
    {
        // 均值累加对 1e308 级输入可溢出 ±Inf → NaN 封顶（对齐 Sum/Range 的既有封顶约定）。
        // MathNet 增量均值在跨符号极值（{-1e308,1e308}）上中间差 2e308 → +Inf；
        // maxAbs 预缩放（缩放后 |x|≤1，求和永不溢出）再乘回尺度——与 numpy 真值 0 对齐。
        // 仅当主路径非有限时才走缩放路径，常规数据保持原路径以避免扰动既有逐位结果。
        internal static double Mean(double[] d)
        {
            if (d.Length == 0) return double.NaN;
            var r = Statistics.Mean(d);
            if (!double.IsNaN(r) && !double.IsInfinity(r)) return r;
            double max = 0;
            foreach (double x in d) { double a = Math.Abs(x); if (a > max) max = a; }
            if (max == 0) return double.NaN; // fallback 仅在主路径非有限时到达：max==0 即 NaN 污染
            double sum = 0;
            foreach (double x in d) sum += x / max;
            double scaled = sum / d.Length * max;
            return double.IsInfinity(scaled) ? double.NaN : scaled;
        }

        internal static double GeometricMean(double[] d) =>
            d.Length == 0 ? double.NaN : Statistics.GeometricMean(d);

        internal static double HarmonicMean(double[] d)
        {
            if (d.Length == 0) return double.NaN;
            // Harmonic mean is undefined for negative input (scipy → nan, Excel → #NUM!).
            // MathNet returns +Inf for [-1,1] (2/0) and a meaningless value for [1,-2,3].
            for (int i = 0; i < d.Length; i++)
                if (d[i] < 0) return double.NaN;
            var r = Statistics.HarmonicMean(d);
            if (double.IsInfinity(r) || double.IsNaN(r)) return double.NaN;  // output cap (file convention)
            if (r != 0.0) return r;
            // 次正规量纲的中间上溢（2026-10-10 审查 D-6）：|x| < 1/DBL_MAX ≈ 5.6e-309 时
            // Σ(1/x) 上溢 +Inf → n/Inf = 0（**有限值**，逃过上面的封顶）→ 静默返回 0，
            // 而真值完全可表示。调和均值对正缩放等变：HM(x) = c·HM(x/c)；取 c = max|x| 后
            // |x/c| ≤ 1 ⇒ 1/(x/c) ≥ 1 不再上溢。仅在结果退化为 0 时启用，常规量纲逐位不变。
            double c = 0;
            foreach (double x in d) { double a = Math.Abs(x); if (a > c) c = a; }
            if (c == 0.0) return 0.0;                      // 全零数组 → HM = 0
            var scaled = new double[d.Length];
            for (int i = 0; i < d.Length; i++) scaled[i] = d[i] / c;
            double rs = Statistics.HarmonicMean(scaled) * c;
            return double.IsNaN(rs) || double.IsInfinity(rs) ? double.NaN : rs;
        }

        internal static double Median(double[] d)
        {
            if (d.Length == 0) return double.NaN;
            var r = Statistics.Median(d);
            // MathNet 中位数为 (lo+hi)/2，1e308 级数据求和溢出 → +Inf（SUMMARY median 列
            // 会泄漏）。凸组合回退（≡R7 τ=0.5，与 R8 中位数同值）。
            return !double.IsNaN(r) && !double.IsInfinity(r) ? r : QuantileSafe(d, 0.5);
        }

        // 两遍平方和（Σx²）对 |x| > 1e154 级输入溢出 ±Inf → NaN 封顶（封顶语义保留）；
        // 但大规模常数数组真方差 = 0，溢出路径会误报 NaN → 用两遍中心化（先均值后
        // Σ(x−mean)²，与 numpy.var 同构、CrossVal 对照更贴）；真值不可表示的大尺度方差
        // 仍封顶 NaN。
        internal static double VarianceP(double[] d)
        {
            if (d.Length < 1) return double.NaN;
            if (d.Length == 1) return 0.0;
            return CenteredSS(d) / d.Length;
        }

        internal static double Variance(double[] d)
        {
            if (d.Length < 2) return double.NaN;
            return CenteredSS(d) / (d.Length - 1);
        }

        private static double CenteredSS(double[] d)
        {
            double m = Mean(d);
            if (double.IsNaN(m)) return double.NaN;
            double ss = 0;
            foreach (double x in d) { double dv = x - m; ss += dv * dv; }
            if (double.IsInfinity(ss)) return double.NaN;
            // 下溢镜像（2026-10-10 审查 D-2）：非常量数据的真 SS > 0，平方下溢归零属"真值不可
            // 表示"，与上溢侧同口径封顶 NaN——此前静默返回 0，使 VAR 在 1e-300 量级谎报"无变异"。
            // 常量数组（含超大/超小常数数组）dv 恒 0，仍返回 0（既有回归测试锁定该语义）。
            if (ss == 0.0 && !AllEqual(d)) return double.NaN;
            return ss;
        }

        /// <summary>全元素相等（length &lt; 2 亦为 true）。精确相等，不引入容差——
        /// 容差判据会与"数据同尺度"红线冲突（见 AGENTS.md 历史经验 P1-5）。</summary>
        private static bool AllEqual(double[] d)
        {
            for (int i = 1; i < d.Length; i++) if (d[i] != d[0]) return false;
            return true;
        }

        // R7 安全分位数回退。MathNet R7 插值 x_lo + f*(x_hi−x_lo) 在跨符号 1e308 级数据上
        // hi−lo 溢出 → PERCENTILE({-1e308,1e308},50) 会返回 +Inf（真值 0）。
        // lo*(1−f)+hi*f 数学等价且凸组合不超 [lo,hi]，有限输入必得有限结果。
        // 仅在主路径返回非有限时启用（见 QuantileCapped），常规量纲与 MathNet/scipy 逐位一致。
        private static double QuantileSafe(double[] d, double tau)
        {
            var s = (double[])d.Clone();
            Array.Sort(s);
            double h = (s.Length - 1) * tau;
            int lo = (int)Math.Floor(h), hi = (int)Math.Ceiling(h);
            if (lo == hi) return s[lo];
            double f = h - lo;
            return s[lo] * (1.0 - f) + s[hi] * f;
        }

        private static double QuantileCapped(double[] d, double tau, QuantileDefinition qd)
        {
            var r = Statistics.QuantileCustom(d, tau, qd);
            if (!double.IsNaN(r) && !double.IsInfinity(r)) return r;
            // 非 R7 定义无可移植凸组合等价式（各定义 h 公式不同，不凭记忆重实现），主路径非
            // 有限时按输出保洁约定（D5：结果无 Inf）封顶 NaN，不泄漏 ±Inf；R7 保留
            // QuantileSafe 凸组合回退（有限输入必得有限真值）。
            return qd == QuantileDefinition.R7 ? QuantileSafe(d, tau) : double.NaN;
        }

        internal static double StdevP(double[] d) =>
            d.Length < 1 ? double.NaN : StdevViaScaled(d, 0);

        internal static double Stdev(double[] d) =>
            d.Length < 2 ? double.NaN : StdevViaScaled(d, 1);

        /// <summary>标准差 = 主路径（原始尺度两遍中心化）非有限时，改走 maxAbs 尺度化回退。
        /// 标准差只差一次 Sqrt：原始尺度平方会把 1e300 抬成 ±Inf、把 1e-300 压成 0，
        /// 而 sqrt 之后两种真值都在 double 值域内（如 STDEV(1e300…5e300) 真值 1.5811e300）。
        /// 常规量纲主路径逐位不变（与 Mean/Skewness/Kurtosis/ZScore 的回退策略一致）。</summary>
        private static double StdevViaScaled(double[] d, int ddof)
        {
            double r = Math.Sqrt(CenteredSS(d) / (d.Length - ddof));
            return double.IsNaN(r) || double.IsInfinity(r) ? ScaledStdev(d, ddof) : r;
        }

        /// <summary>按 max|x| 归一化后求标准差：sd = c·sqrt(Σ((x/c)−ms)²/(n−ddof))，c = max|x|。
        /// 取 c 后 |x/c| ≤ 1，平方和不可能上溢；再乘回 c 使结果回到原尺度，故 1e300 与
        /// 1e-300 量级可表示的 sd 都能取回（原始尺度平方已丢失该可表示性）。</summary>
        private static double ScaledStdev(double[] d, int ddof)
        {
            double c = 0;
            // 三路径显式守卫：NaN/±Inf 判定必须先于 `a > c` 比较——NaN 与任何值比较恒 false，
            // 只写 `if (a > c)` 会让全 NaN 输入静默把 c 留在 0 → 返回 0（谎报零方差）。
            foreach (double x in d)
            {
                double a = Math.Abs(x);
                if (double.IsNaN(a) || double.IsInfinity(a)) return double.NaN;
                if (a > c) c = a;
            }
            if (c == 0.0) return 0.0;                     // 全零数组 → sd = 0
            double sum = 0;
            foreach (double x in d) sum += x / c;
            double ms = sum / d.Length;
            double ss = 0;
            foreach (double x in d) { double dv = x / c - ms; ss += dv * dv; }
            double sd = c * Math.Sqrt(ss / (d.Length - ddof));
            return double.IsNaN(sd) || double.IsInfinity(sd) ? double.NaN : sd;
        }

        internal static double Skewness(double[] d)
        {
            if (d.Length < 3) return double.NaN;
            // 无偏样本偏度（type 2，对应 Excel SKEW / scipy bias=False）。
            // 偏度对公共正缩放不变；MathNet 用原始矩 Σd³/Σd²，超出 ~1e77 上溢、
            // ~1e-162 下溢 → 主路径非有限时按 maxAbs 归一化重算（无需回缩）。
            var r = Statistics.Skewness(d);
            if (!double.IsNaN(r) && !double.IsInfinity(r)) return r;
            return Statistics.Skewness(PreScaled(d));
        }

        internal static double Kurtosis(double[] d)
        {
            if (d.Length < 4) return double.NaN;
            // 无偏样本超额峰度（type 2，对应 Excel KURT / scipy fisher=True, bias=False）。
            // 同 Skewness：主路径非有限时按 maxAbs 归一化重算。
            var r = Statistics.Kurtosis(d);
            if (!double.IsNaN(r) && !double.IsInfinity(r)) return r;
            return Statistics.Kurtosis(PreScaled(d));
        }

        internal static double SqrtSafe(double x) => x < 0 ? double.NaN : Math.Sqrt(x);
        internal static double LogSafe(double x) => x <= 0 ? double.NaN : Math.Log(x);
        internal static double Log10Safe(double x) => x <= 0 ? double.NaN : Math.Log10(x);
        internal static double ExpSafe(double x) { var r = Math.Exp(x); return double.IsInfinity(r) ? double.NaN : r; }

        internal static double Min(double[] d) =>
            d.Length == 0 ? double.NaN : Statistics.Minimum(d);

        internal static double Max(double[] d) =>
            d.Length == 0 ? double.NaN : Statistics.Maximum(d);

        internal static double Range(double[] d)
        {
            if (d.Length == 0) return double.NaN;
            var r = Max(d) - Min(d);
            return double.IsInfinity(r) ? double.NaN : r; // overflow guard: extreme Max-Min → NaN
        }

        /// <summary>
        /// Sum of array elements. NaN/Inf input is guarded upstream by <see cref="AnalyticsHelpers.PrepV"/>
        /// (the mandatory gateway for all STATS UDFs), so this method can rely on clean input.
        /// Infinity result is capped to NaN to avoid propagating ±∞ into Excel cells.
        /// </summary>
        internal static double Sum(double[] d)
        {
            if (d.Length == 0) return 0.0;
            // 主路径用 Neumaier 补偿求和（P1-4）：朴素左折叠在灾难性抵消下**静默丢精度**
            // （[1e16, 1, -1e16] 得 0.0，而 math.fsum 与 PIVOT.SUM 的 Neumaier 都得 1.0）——
            // 库内原本只有 PivotCore 有补偿求和，同一名义运算两套精度标准。
            // 溢出时（Neumaier 的补偿项会变成 Inf/NaN）仍走下方 maxAbs 归一化回退。
            var r = NeumaierSum(d);
            if (!double.IsInfinity(r) && !double.IsNaN(r)) return r;
            // 顺序依赖溢出（R3-6）：朴素左折叠 [1e308, 1e308, -1e308] → Inf → NaN，而
            // 真值 1e308 可表示（交换顺序即正确）。主路径非有限时按 maxAbs 归一化求和
            // 再乘回尺度；真值不可表示（如 [MaxValue,MaxValue] → 2e308）仍 NaN 封顶。
            double max = 0;
            foreach (double x in d) max = Math.Max(max, Math.Abs(x));
            if (max == 0 || double.IsInfinity(max) || double.IsNaN(max)) return double.NaN;
            double s = 0;
            for (int i = 0; i < d.Length; i++) s += d[i] / max;
            var scaled = s * max;
            return double.IsInfinity(scaled) ? double.NaN : scaled;
        }

        /// <summary>
        /// Neumaier 补偿求和（Kahan 的改进版，误差项双向补偿）：比朴素折叠多一次
        /// 比较与减法，结果对量级差异大的序列显著更准。
        /// 注：DataToolkit 的 PivotCore 用 (sum, comp) 累加器对实现同一算法，
        /// 形状不同（增量式 vs 批量）故未强行合并。
        /// </summary>
        private static double NeumaierSum(double[] d)
        {
            double sum = 0.0, comp = 0.0;
            for (int i = 0; i < d.Length; i++)
            {
                double x = d[i];
                double t = sum + x;
                if (Math.Abs(sum) >= Math.Abs(x)) comp += (sum - t) + x;
                else comp += (x - t) + sum;
                sum = t;
            }
            return sum + comp;
        }
        /// <summary>
        /// Product of array elements. NaN/Inf input is guarded upstream by <see cref="AnalyticsHelpers.PrepV"/>.
        /// 不可表示的乘积（上溢 ±Inf / 下溢为 0）一律封顶 NaN——与 <c>CapNaN</c> 及 <see cref="Sum"/> 同口径。
        /// 使用尾数/二进制指数分离累乘：任何中间积都不会溢出或落入次正规区间，
        /// 因此可表示的结果不会因乘法顺序被误判为不可表示（2026-12-15 复查 F-1；
        /// 旧的两端交替单累加器在 8 因子混合量纲下仍会下溢/失精）。
        /// </summary>
        internal static double Product(double[] d)
        {
            if (d.Length == 0) return 1.0;
            // 真零因子 → 精确 0（与符号、与其余因子无关）；先扫零，保持既有“0 优先”语义。
            foreach (double x in d)
                if (x == 0.0) return 0.0;

            int negatives = 0;
            double mantissa = 1.0;
            long exponent = 0;
            foreach (double x in d)
            {
                if (double.IsNaN(x) || double.IsInfinity(x)) return double.NaN;
                if (x < 0.0) negatives++;
                double m = DecomposeMagnitude(Math.Abs(x), out int e);
                mantissa *= m;
                // 两个 [1,2) 尾数之积落在 [1,4)；每步归一化使尾数始终保持 [1,2)，
                // 指数单独累计，避免中间乘积上溢/进入次正规区间。
                while (mantissa >= 2.0) { mantissa *= 0.5; exponent++; }
                exponent += e;
            }
            double magnitude = ScaleByBinaryExponent(mantissa, exponent);
            if (double.IsNaN(magnitude) || double.IsInfinity(magnitude)) return double.NaN;
            return negatives % 2 == 0 ? magnitude : -magnitude;
        }

        /// <summary>把有限正数拆为 m·2^e，m∈[1,2)；次正规数先放大 2^54 再拆（无精度损失）。</summary>
        private static double DecomposeMagnitude(double a, out int exponent)
        {
            int adjust = 0;
            if (a < 2.2250738585072014e-308) // 小于最小 normal（2^-1022）→ 次正规
            {
                a *= 18014398509481984.0; // 2^54
                adjust = -54;
            }
            long bits = BitConverter.DoubleToInt64Bits(a);
            int rawExp = (int)((bits >> 52) & 0x7FF);
            long frac = bits & 0x000FFFFFFFFFFFFFL;
            exponent = rawExp - 1023 + adjust;
            return BitConverter.Int64BitsToDouble(frac | (0x3FFL << 52));
        }

        /// <summary>m∈[1,2) 乘 2^exponent；真上溢/下溢到 0 返回 NaN（模块“不可表示”约定）。</summary>
        private static double ScaleByBinaryExponent(double mantissa, long exponent)
        {
            if (exponent > 1023) return double.NaN;
            if (exponent >= -1022)
            {
                long bits = BitConverter.DoubleToInt64Bits(mantissa);
                long frac = bits & 0x000FFFFFFFFFFFFFL;
                return BitConverter.Int64BitsToDouble(frac | ((exponent + 1023) << 52));
            }
            if (exponent < -1075) return double.NaN;
            // 次正规结果（exponent ∈ [-1075,-1023]）：先缩放到正常数，再乘 min normal=2^-1022；
            // 由 CLR 做一次最近偶数舍入，能正确决定是否进位到最小次正规数 2^-1074。
            double scale = BitConverter.Int64BitsToDouble((exponent + 2045) << 52);
            double minNormal = BitConverter.Int64BitsToDouble(0x0010000000000000L);
            double result = mantissa * scale * minNormal;
            return result == 0.0 ? double.NaN : result;
        }

        /// <summary>Sign of a numeric value. NaN → 0 (explicit guard; Math.Sign would throw for NaN).
        /// ±Infinity → ±1 (explicit guard; CLR behaviour made auditable per 防错原则1).</summary>
        internal static long Sign(double x) => double.IsNaN(x) ? 0 : double.IsPositiveInfinity(x) ? 1 : double.IsNegativeInfinity(x) ? -1 : Math.Sign(x);

        /// <summary>Most frequent value. Single-pass O(n) with Dictionary.
        /// Returns NaN for empty input or when all values are unique (matches Excel MODE #N/A).
        /// On ties, returns the smallest value (matches scipy.stats.mode and Excel MODE.SNGL).</summary>
        internal static double Mode(double[] d)
        {
            if (d.Length == 0) return double.NaN;
            var counts = new System.Collections.Generic.Dictionary<double, int>();
            foreach (double x in d)
                counts[x] = counts.TryGetValue(x, out int c) ? c + 1 : 1;
            int maxCount = 0; double mode = double.NaN;
            foreach (var kv in counts)
            {
                if (kv.Value > maxCount) { maxCount = kv.Value; mode = kv.Key; }
                else if (kv.Value == maxCount && kv.Key < mode) { mode = kv.Key; }
            }
            if (maxCount == 1 && d.Length > 1) return double.NaN;  // all unique → no mode
            return mode;
        }

        // 协方差与方差同族：两遍中心化（与 np.cov 同构），大规模常数数组真协方差 = 0
        // 不误报 NaN；真值不可表示仍封顶 NaN。
        internal static double CovarianceP(double[] a, double[] b)
        {
            if (a.Length != b.Length || a.Length < 1) return double.NaN;
            if (a.Length == 1) return 0.0; // single-point population covariance is 0 (MathNet sample form would yield 0/0=NaN)
            return CenteredCross(a, b) / a.Length;
        }

        internal static double Covariance(double[] a, double[] b)
        {
            if (a.Length != b.Length || a.Length < 2) return double.NaN;
            return CenteredCross(a, b) / (b.Length - 1);
        }

        private static double CenteredCross(double[] a, double[] b)
        {
            double ma = Mean(a), mb = Mean(b);
            if (double.IsNaN(ma) || double.IsNaN(mb)) return double.NaN;
            // 与 CenteredSS 同族的 D-2 下溢口径：先按最大中心化偏差缩放，累计后再回缩；
            // 若归一化交叉和为非零而回缩结果下溢为 0，则真值不可表示 → NaN，不能谎报“无协变”。
            double max = 0;
            for (int i = 0; i < a.Length; i++)
            {
                double da = a[i] - ma, db = b[i] - mb;
                if (double.IsNaN(da) || double.IsInfinity(da) ||
                    double.IsNaN(db) || double.IsInfinity(db)) return double.NaN;
                double ada = Math.Abs(da), adb = Math.Abs(db);
                if (ada > max) max = ada;
                if (adb > max) max = adb;
            }
            if (max <= 0) return 0;
            double sum = 0;
            for (int i = 0; i < a.Length; i++)
                sum += ((a[i] - ma) / max) * ((b[i] - mb) / max);
            if (double.IsInfinity(sum)) return double.NaN;
            double ss = sum * max * max;
            if (double.IsInfinity(ss)) return double.NaN;
            if ((sum > 0 || sum < 0) && ss <= 0) return double.NaN;
            return ss;
        }

        /// <summary>
        /// Default quantile definition for Percentile, IQR, and Summary.
        /// R7 matches Python numpy/scipy default ('linear' interpolation).
        /// Change to R8 (MathNet/Median), R6 (SPSS), R5 (Hydrology), etc. via QuantileDefinition enum.
        /// </summary>
        internal static readonly QuantileDefinition DefaultQuantileDefinition = QuantileDefinition.R7;

        /// <summary>Descriptive summary: [n, mean, stdev, min, q1, median, q3, max, iqr].
        /// Respects <see cref="DefaultQuantileDefinition"/>.</summary>
        internal static double[] Summary(double[] d, QuantileDefinition? def = null)
        {
            if (d.Length == 0) return Array.Empty<double>();
            if (d.Length == 1) return new[] { 1.0, d[0], double.NaN, d[0], d[0], d[0], d[0], d[0], 0.0 };
            var qd = def ?? DefaultQuantileDefinition;
            // q1/median/q3 经 QuantileCapped（非有限 → R7 凸组合回退），大尺度跨符号数据
            // 不泄漏 +Inf；iqr = q3−q1 均为有限时精确。
            double q1 = QuantileCapped(d, 0.25, qd);
            double q3 = QuantileCapped(d, 0.75, qd);
            double iqr = q3 - q1;
            // mean / sd 列须走 StatsCore.Mean / StatsCore.Stdev（均带 maxAbs 尺度化回退）：
            // 直调 Statistics.Mean 会绕过封顶 → {-1e308,1e308} 的 mean 列泄漏 +Inf；
            // 直调 Math.Sqrt(Variance(d)) 会让 sd 列在 1e300 / 1e-300 量级静默 NaN（2026-10-10 D-2）。
            return new[] { (double)d.Length, Mean(d), Stdev(d),
                Statistics.Minimum(d), q1, Median(d), q3,
                Statistics.Maximum(d), double.IsInfinity(iqr) ? double.NaN : iqr };
        }

        /// <summary>Percentile using configurable quantile definition.
        /// Default <see cref="DefaultQuantileDefinition"/> (R7) matches Python numpy/scipy 'linear'.</summary>
        internal static double Percentile(double[] d, double p, QuantileDefinition? def = null)
        {
            if (d.Length == 0 || p < 0 || p > 100 || double.IsNaN(p)) return double.NaN;
            // 非有限结果 → R7 凸组合安全回退（常规量纲逐位一致）。
            return QuantileCapped(d, p / 100.0, def ?? DefaultQuantileDefinition);
        }

        /// <summary>Inter-quartile range using configurable quantile definition.
        /// Default <see cref="DefaultQuantileDefinition"/> (R7) matches Python scipy.stats.iqr.</summary>
        internal static double IQR(double[] d, QuantileDefinition? def = null)
        {
            if (d.Length == 0) return double.NaN;
            var qd = def ?? DefaultQuantileDefinition;
            double r = QuantileCapped(d, 0.75, qd) - QuantileCapped(d, 0.25, qd);
            return double.IsInfinity(r) ? double.NaN : r;
        }

        // MathNet 两遍平方和（Σx²、Σxy）在序列量纲 > 1e154 时溢出 → 尺度不变量输出
        // NaN/Inf（真值有限）。相关系数对每条序列的正缩放不变 → 先按 1/maxAbs 预缩放
        // （逐序列，不改变 r）；maxAbs==0（全零序列）保持既有 NaN 路径。
        internal static double Pearson(double[] a, double[] b)
        {
            if (a.Length != b.Length || a.Length < 2) return double.NaN;
            return Correlation.Pearson(PreScaled(a), PreScaled(b));
        }

        /// <summary>复制型预缩放：v/maxAbs（不改输入数组）；全零序列原样返回。</summary>
        private static double[] PreScaled(double[] v)
        {
            double max = 0;
            foreach (double x in v) max = Math.Max(max, Math.Abs(x));
            if (max == 0) return v;
            var r = new double[v.Length];
            for (int i = 0; i < v.Length; i++) r[i] = v[i] / max;
            return r;
        }

        internal static double Spearman(double[] a, double[] b)
        {
            if (a.Length != b.Length || a.Length < 2) return double.NaN;
            return Correlation.Spearman(a, b);
        }

        internal static double[,] CorrelationMatrix(double[,] data)
        {
            NumericGuard.AgainstNonFinite(data);
            int rows = data.GetLength(0), cols = data.GetLength(1);
            // 均值/协方差两遍平方和在列量纲 > 1e154 时溢出 → 尺度不变量输出 NaN/Inf。
            // 相关系数对列的正缩放不变 → 先按各列 1/maxAbs 预缩放（写入新矩阵，不改输入）。
            // maxAbs==0（全零列）保持原值 → 既有常量列 NaN 路径不变；常量列 c>0 缩放后
            // 各元素 = c/c = 1.0（IEEE 精确）→ sd=0 精确 → 常量分支结果逐位一致
            // （verify-manual CORRMATRIX_CONST 用 tol=0）。
            var scaled = new double[rows, cols];
            for (int j = 0; j < cols; j++)
            {
                double max = 0;
                for (int i = 0; i < rows; i++) max = Math.Max(max, Math.Abs(data[i, j]));
                for (int i = 0; i < rows; i++) scaled[i, j] = max > 0 ? data[i, j] / max : data[i, j];
            }
            data = scaled;
            var r = new double[cols, cols];
            // Sample correlation requires at least 2 observations.  With 0 or 1 rows,
            // every entry is undefined — fill NaN and return early (avoids 0/0 → NaN
            // which then fails the sds < 1e-15 check because NaN comparisons are always
            // false in IEEE 754, producing a spurious 1.0 on the diagonal).
            if (rows < 2)
            {
                for (int i = 0; i < cols; i++)
                    for (int j = 0; j < cols; j++)
                        r[i, j] = double.NaN;
                return r;
            }
            // Pre-compute column means and stddevs (one pass per column).
            var means = new double[cols]; var sds = new double[cols];
            for (int j = 0; j < cols; j++)
            {
                double sum = 0;
                for (int i = 0; i < rows; i++) sum += data[i, j];
                means[j] = sum / rows;
                double ss = 0;
                for (int i = 0; i < rows; i++) { double d = data[i, j] - means[j]; ss += d * d; }
                sds[j] = Math.Sqrt(ss / (rows - 1));  // sample stddev
            }
            // 常量判据须为"非有限或非正"（NaN/Inf/0 都进常量分支）：`sds[i] < 1e-15` 绝对阈值
            // 在两个方向都错——① 溢出/NaN 路径：sd=Inf 或 NaN 时 `Inf < 1e-15`/`NaN < 1e-15` 恒为
            // false → 走 else 分支产生"对角线 1.0、非对角 NaN"的自相矛盾矩阵（{1e308,1} 列实测
            // r[0,0]=1 而 r[0,1]=NaN）；② 小量纲路径：相关系数是尺度不变量，列数据在 1e-16 量级时
            // sd 恒 < 1e-15 → 整行被误判常量。
            for (int i = 0; i < cols; i++)
            {
                if (double.IsNaN(sds[i]) || double.IsInfinity(sds[i]) || sds[i] <= 0)
                { for (int j = 0; j < cols; j++) r[i, j] = r[j, i] = double.NaN; }
                else r[i, i] = 1.0;
            }
            // Off-diagonal: Pearson r from pre-computed means/sds → O(cols²×rows)
            for (int i = 0; i < cols; i++)
            {
                if (double.IsNaN(r[i, i])) continue;
                for (int j = i + 1; j < cols; j++)
                {
                    if (double.IsNaN(r[j, j])) continue;
                    double cov = 0;
                    for (int k = 0; k < rows; k++)
                        cov += (data[k, i] - means[i]) * (data[k, j] - means[j]);
                    cov /= (rows - 1);
                    r[i, j] = r[j, i] = cov / (sds[i] * sds[j]);
                }
            }
            return r;
        }

        internal static double TTestOneSample(double[] d, double mu0 = 0)
        {
            var r = TTestOneSampleCore(d, mu0);
            if (!double.IsNaN(r) && !double.IsInfinity(r)) return r;
            // R1-2：t 检验对样本与假设均值的公共正缩放不变（镜像 TTestTwoSample）。
            // 直接路径在 ≲1e-162（dv² 下溢 → 假常量）与 ≳1e154（上溢 → NaN）非有限时，
            // 按 max(|d|,|mu0|) 预缩放重算；真退化（常量且 mean≠mu0）两路径同为 NaN。
            double max = 0;
            foreach (double x in d) max = Math.Max(max, Math.Abs(x));
            max = Math.Max(max, Math.Abs(mu0));
            if (max == 0 || double.IsInfinity(max) || double.IsNaN(max)) return double.NaN;
            var scaled = new double[d.Length];
            for (int i = 0; i < d.Length; i++) scaled[i] = d[i] / max;
            return TTestOneSampleCore(scaled, mu0 / max);
        }

        private static double TTestOneSampleCore(double[] d, double mu0)
        {
            if (d.Length < 2) return double.NaN;
            double va = Variance(d);
            // 常量判据须为精确零方差：`va < 1e-15` 绝对阈值把 1e-9 量纲样本（va~1e-18）
            // 误判为常量 → 返回 NaN（真值 t=0.866, p=0.478）。t 检验是尺度不变量；
            // NaN/Inf 防御性返回 NaN（哨兵）。
            if (double.IsNaN(va) || double.IsInfinity(va)) return double.NaN;
            if (va == 0)
            {
                // Zero variance: all values equal. If the mean is exactly mu0, no
                // evidence against H0 → p=1.0; otherwise undefined → NaN.
                // 零方差均值判据须精确相等（跨量纲一致）：`Abs(mean−mu0) < 1e-15` 绝对阈值
                // 会把小量纲均值差（{1e-16}×4 vs mu0=2e-16，差 1e-16）误判"均值相等"
                // → 错误 p=1。
                // Mirrors TTestTwoSample zero-variance guard.
                return Statistics.Mean(d) == mu0 ? 1.0 : double.NaN;
            }
            double se = Math.Sqrt(va) / Math.Sqrt(d.Length);
            double t = (Statistics.Mean(d) - mu0) / se;
            return TStatPValue(Math.Abs(t), d.Length - 1);
        }

        internal static double TTestTwoSample(double[] a, double[] b)
        {
            if (a.Length < 2 || b.Length < 2) return double.NaN;
            // Welch df 的中间量对 wᵢ² 求平方——跨符号/大量纲（1e150 级）平方溢出，小量纲
            // （1e-160 级）下溢为 0 → p=NaN。t 与 df 对两组数据的共同正缩放不变：
            // 先按 max(|a|,|b|) 预缩放（公共尺度）。
            double maxA = 0, maxB = 0;
            foreach (double x in a) { double t0 = Math.Abs(x); if (t0 > maxA) maxA = t0; }
            foreach (double x in b) { double t0 = Math.Abs(x); if (t0 > maxB) maxB = t0; }
            double scale = Math.Max(maxA, maxB);
            if (scale > 0 && !double.IsInfinity(scale))
            {
                var sa = new double[a.Length];
                var sb = new double[b.Length];
                for (int i = 0; i < a.Length; i++) sa[i] = a[i] / scale;
                for (int i = 0; i < b.Length; i++) sb[i] = b[i] / scale;
                a = sa; b = sb;
            }
            double ma = Statistics.Mean(a), mb = Statistics.Mean(b);
            double va = Variance(a), vb = Variance(b);
            // 须用精确零判据（同 TTestOneSample）：绝对阈值会误判小量纲方差。
            double vab = va + vb;
            if (double.IsNaN(vab) || double.IsInfinity(vab)) return double.NaN;
            // 零方差分支均值判据须精确相等（同 TTestOneSample）：`Abs(ma−mb) < 1e-15` 绝对
            // 阈值把小量纲均值差（如 {1e-16}×4 vs {2e-16}×4，差 1e-16）误判"相等"→ 错误 p=1；
            // {1}×4 vs {2}×4（差 1）反而 NaN，量纲不一致。
            if (vab == 0) return ma == mb ? 1.0 : double.NaN;
            double se = Math.Sqrt(va / a.Length + vb / b.Length);
            double t = (ma - mb) / se;
            double num = (va / a.Length + vb / b.Length);
            num *= num;
            double den = (va / a.Length) * (va / a.Length) / (a.Length - 1)
                       + (vb / b.Length) * (vb / b.Length) / (b.Length - 1);
            double df = num / den;
            // scipy 约定：df 未定义（方差为 0 但均值不等时）回退 df=1，而非泄漏 NaN 到 p。
            if (double.IsNaN(df)) df = 1.0;
            return TStatPValue(Math.Abs(t), df);
        }

        internal static double[] ZScore(double[] d)
        {
            if (d.Length == 0) return Array.Empty<double>();
            // 直接对原尺度算 mean/var 的两条失效路径：① 小量纲（1e-200 级）方差平方下溢
            // 为 0 → 误报"常量数据 #VALUE!"；② 跨符号极值（{-1e300,1e300}）均值中间量溢出
            // → NaN。Z-score 对正缩放不变：先按 maxAbs 预缩放（尺度归一化），再在缩放域
            // 计算并输出（与 scipy 真值一致）。
            double max = 0;
            foreach (double x in d) { double a = Math.Abs(x); if (a > max) max = a; }
            double[] s = d;
            if (max > 0)
            {
                s = new double[d.Length];
                for (int i = 0; i < d.Length; i++) s[i] = d[i] / max;
            }
            double m = Mean(s);
            double sd = Math.Sqrt(VarianceP(s));
            // 须用精确零判据：绝对阈值会误判小量纲数据（sd 与数据同尺度）。
            if (double.IsNaN(sd) || double.IsInfinity(sd) || sd == 0) throw new ArgumentException(ErrorMsg.Get("STATS_ZeroVariance"));
            return s.Select(x => (x - m) / sd).ToArray();
        }

        /// <summary>Two-tailed p-value from t-statistic using Beta regularised.
        /// Returns NaN for degenerate inputs (df ≤ 0, NaN, ±∞) as a defence-in-depth
        /// measure — current callers already guard these, but future callers may not.</summary>
        internal static double TStatPValue(double t, double df)
        {
            if (df <= 0 || double.IsNaN(t) || double.IsNaN(df) || double.IsInfinity(t) || double.IsInfinity(df))
                return double.NaN;
            double x = df / (df + t * t);
            return MathNet.Numerics.SpecialFunctions.BetaRegularized(df / 2.0, 0.5, x);
        }

        /// <summary>Count of numeric elements (Excel COUNT semantics): values convertible to
        /// a finite double are counted; text/empty/error cells are skipped, never thrown.
        /// 不能经 PrepV：遇 NaN/Inf 会抛异常，含文本区域返回 #VALUE! 而非文档所述的“元素个数”。</summary>
        internal static long CountNumeric(object data)
        {
            var raw = InputNormalizer.NormalizeTo1D(data);
            long n = 0;
            foreach (var x in raw)
            {
                double v = InputNormalizer.ToDouble(x);
                if (!double.IsNaN(v) && !double.IsInfinity(v)) n++;
            }
            return n;
        }
    }
}
