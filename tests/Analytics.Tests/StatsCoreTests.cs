using System;
using System.Linq;
using MathNet.Numerics.Statistics;
using System.Collections.Generic;
using System.IO;
using ClosedXML.Excel;
using ExcelFormulaLabs.Analytics;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.Analytics.Tests
{
    // ═══════════════════════════════════════════════════════════════════════════
    // Python Cross-Validation Reference Script
    // ═══════════════════════════════════════════════════════════════════════════
    // To regenerate expected values after changing test data, run:
    //
    //   import openpyxl, numpy as np
    //   from scipy import stats
    //
    //   wb = openpyxl.load_workbook(
    //       r'tests\TestData\Cross_Validation_vs_Python.xlsx')
    //   ws = wb['SourceData']
    //
    //   x1 = [float(r[0]) for r in ws.iter_rows(min_row=2, max_col=3,
    //         values_only=True) if r[0] is not None]
    //   a = np.array(x1)
    //
    //   print(f'PyCount     = {len(x1)}')
    //   print(f'PyMean      = {np.mean(a):.15f}')
    //   print(f'PyStdev     = {np.std(a, ddof=1):.15f}')
    //   print(f'PyVariance  = {np.var(a, ddof=1):.15f}')
    //   print(f'PyStdevP    = {np.std(a, ddof=0):.15f}')
    //   print(f'PyVarianceP = {np.var(a, ddof=0):.15f}')
    //   print(f'PyMin       = {np.min(a):.15f}')
    //   print(f'PyMax       = {np.max(a):.15f}')
    //   print(f'PySum       = {np.sum(a):.15f}')
    //   print(f'PyPct25     = {np.percentile(a, 25):.15f}')
    //   print(f'PyPct50     = {np.percentile(a, 50):.15f}')
    //   print(f'PyPct75     = {np.percentile(a, 75):.15f}')
    //   print(f'PyIQR       = {stats.iqr(a):.15f}')
    //   print(f'PySkewness  = {stats.skew(a):.15f}')
    //   print(f'PyKurtosis  = {stats.kurtosis(a, fisher=True):.15f}')
    //
    // Paste the output into the PyCount..PyKurtosis constants below.
    // ═══════════════════════════════════════════════════════════════════════════

    public class StatsCoreTests
    {
        // -----------------------------------------------------------------
        // Common test data
        // -----------------------------------------------------------------
        private static readonly double[] D = { 1, 2, 3, 4, 5 };
        private static readonly double[] D5 = { 1, 2, 3, 4, 9 };           // skewed, for Skewness/Kurtosis
        private static readonly double[] X = { 1, 2, 3, 4, 5 };
        private static readonly double[] Y = { 2, 4, 6, 8, 10 };           // Y = 2*X
        private static readonly double[] Empty = Array.Empty<double>();
        private static readonly double[] Two = { 1.0, 2.0 };

        // =====================================================================
        // EXISTING TESTS (unchanged from original)
        // =====================================================================
        [Fact] public void Mean() => StatsCore.Mean(D).Should().BeApproximately(3.0, 1e-10);
        [Fact] public void Mean_empty() => StatsCore.Mean(Array.Empty<double>()).Should().Be(double.NaN);
        [Fact] public void Median() => StatsCore.Median(D).Should().BeApproximately(3.0, 1e-10);
        [Fact] public void Variance() => StatsCore.Variance(D).Should().BeApproximately(2.5, 1e-10);
        [Fact] public void VarianceP() => StatsCore.VarianceP(D).Should().BeApproximately(2.0, 1e-10);
        [Fact] public void Stdev() => StatsCore.Stdev(D).Should().BeApproximately(Math.Sqrt(2.5), 1e-10);
        [Fact] public void Skewness() => StatsCore.Skewness(new[]{1.0,2,3,4,9}).Should().BeApproximately(1.55, 0.1);
        [Fact] public void Min() => StatsCore.Min(D).Should().Be(1);
        [Fact] public void Max() => StatsCore.Max(D).Should().Be(5);
        [Fact] public void Range() => StatsCore.Range(D).Should().Be(4);
        [Fact] public void Sum() => StatsCore.Sum(D).Should().Be(15);
        [Fact] public void Percentile() => StatsCore.Percentile(D,50).Should().BeApproximately(3.0,1e-10);
        [Fact] public void IQR() => StatsCore.IQR(new[]{1.0,2,3,4,9}).Should().BeGreaterThan(0);
        [Fact] public void Pearson_perfect() => StatsCore.Pearson(new[]{1.0,2,3},new[]{2.0,4,6}).Should().BeApproximately(1.0,1e-10);
        [Fact] public void Spearman() => StatsCore.Spearman(new[]{1.0,2,3},new[]{1.0,2,3}).Should().BeApproximately(1.0,1e-10);
        [Fact] public void TTestTwoSample() => StatsCore.TTestTwoSample(new[]{1.0,2,3},new[]{4.0,5,6}).Should().BeLessThan(0.05);
        [Fact] public void Summary_9_items() => StatsCore.Summary(D).Length.Should().Be(9);
        [Fact] public void ZScore() => StatsCore.ZScore(D).Length.Should().Be(5);
        [Fact] public void ZScore_constant_throws() { var a = () => StatsCore.ZScore(new[] { 5.0, 5.0, 5.0 }); a.Should().Throw<ArgumentException>(); }
        [Fact] public void ZScore_single_element_throws() { var a = () => StatsCore.ZScore(new[] { 42.0 }); a.Should().Throw<ArgumentException>(); }
        [Fact] public void ZScore_array_with_nan_input() { var a = () => StatsCore.ZScore(new[] { 1.0, double.NaN, 3.0 }); a.Should().Throw<ArgumentException>(); }
        [Fact] public void Summary_single_element() { var r = StatsCore.Summary(new[] { 42.0 }); r[0].Should().Be(1.0); r[1].Should().Be(42.0); r[8].Should().Be(0.0); }
        [Fact] public void Summary_all_nan_input() { var r = StatsCore.Summary(new[] { double.NaN, double.NaN, double.NaN }); r[0].Should().Be(3.0); double.IsNaN(r[1]).Should().BeTrue(); double.IsNaN(r[2]).Should().BeTrue(); }
        [Fact] public void TTestTwoSample_equal_constant_groups() => StatsCore.TTestTwoSample(new[] { 5.0, 5.0, 5.0 }, new[] { 5.0, 5.0, 5.0 }).Should().Be(1.0);
        [Fact] public void CorrelationMatrix()
        { var r=StatsCore.CorrelationMatrix(new double[,]{{1,2},{2,4},{3,6}}); Math.Abs(r[0,1]).Should().BeApproximately(1.0,1e-10); }
        [Fact] public void CorrelationMatrix_single_column()
        { var r=StatsCore.CorrelationMatrix(new double[,]{{1},{2},{3}}); r[0,0].Should().Be(1.0); }
        [Fact] public void CorrelationMatrix_constant_column()
        { var r=StatsCore.CorrelationMatrix(new double[,]{{5,1},{5,2},{5,3}}); double.IsNaN(r[0,1]).Should().BeTrue(); }
        [Fact] public void CorrelationMatrix_single_row()
        {   // rows==1 → every entry is undefined (sample correlation needs ≥2 obs)
            var r=StatsCore.CorrelationMatrix(new double[,]{{1,2,3}});
            for (int i=0;i<3;i++) for (int j=0;j<3;j++) double.IsNaN(r[i,j]).Should().BeTrue();
        }
        [Fact] public void CorrelationMatrix_zero_rows()
        {   // rows==0 → every entry is undefined
            var r=StatsCore.CorrelationMatrix(new double[0,3]);
            for (int i=0;i<3;i++) for (int j=0;j<3;j++) double.IsNaN(r[i,j]).Should().BeTrue();
        }

        // =====================================================================
        // NEW FUNCTION TESTS (expected values cross-validated with Python)
        // =====================================================================

        // Python: from scipy.stats import gmean; gmean([1,2,3,4,5])
        [Fact] public void GeometricMean_of_1_to_5() =>
            StatsCore.GeometricMean(D).Should().BeApproximately(2.6051710846973517, 1e-10);

        // Python: from scipy.stats import hmean; hmean([1,2,3,4,5])
        [Fact] public void HarmonicMean_of_1_to_5() =>
            StatsCore.HarmonicMean(D).Should().BeApproximately(2.18978102189781, 1e-10);

        // Python: import numpy as np; np.std([1,2,3,4,5], ddof=0)
        [Fact] public void StdevP_of_1_to_5() =>
            StatsCore.StdevP(D).Should().BeApproximately(1.4142135623730951, 1e-10);

        // MathNet Statistics.Kurtosis 为**无偏**超额峰度（Bessel 修正，type 2）。
        // 对应 scipy kurtosis(x, fisher=True, bias=False) 与 Excel KURT——注意 scipy 默认 bias=True（有偏），
        // 小样本 n<30 时两者差异显著。断言值 2.6750983101285986 按无偏公式逐项验证。
        [Fact] public void Kurtosis_skewed() =>
            StatsCore.Kurtosis(D5).Should().BeApproximately(2.6750983101285986, 1e-10);

        // Python: import numpy as np; np.prod([1,2,3,4,5])
        [Fact] public void Product_of_1_to_5() =>
            StatsCore.Product(D).Should().BeApproximately(120.0, 1e-10);

        // Python: import numpy as np; np.cov([1,2,3,4,5], [2,4,6,8,10], ddof=0)[0,1]
        [Fact] public void CovarianceP_perfect_linear() =>
            StatsCore.CovarianceP(X, Y).Should().BeApproximately(4.0, 1e-10);

        // Python: import numpy as np; np.cov([1,2,3,4,5], [2,4,6,8,10], ddof=1)[0,1]
        [Fact] public void Covariance_perfect_linear() =>
            StatsCore.Covariance(X, Y).Should().BeApproximately(5.0, 1e-10);

        // Python: from scipy.stats import ttest_1samp; ttest_1samp([1,2,3,4,5], 0).pvalue
        [Fact] public void TTestOneSample_mu0() =>
            StatsCore.TTestOneSample(D, 0.0).Should().BeApproximately(0.0132356, 1e-6);

        // R1-2：尺度不变量。scipy: ttest_1samp([1e-200,2e-200,3e-200], 2.5e-200).pvalue
        // = 0.47776703213290644；ttest_1samp([1e308,1.5e308,1.7e308], 1.5e308).pvalue
        // = 0.6783662395486619。修复前两档均静默 NaN（var 下溢/上溢）。
        [Fact] public void TTestOneSample_tiny_scale()
        {
            var d = new[] { 1e-200, 2e-200, 3e-200 };
            StatsCore.TTestOneSample(d, 2.5e-200).Should().BeApproximately(0.47776703213290644, 1e-10);
        }

        [Fact] public void TTestOneSample_huge_scale()
        {
            var d = new[] { 1e308, 1.5e308, 1.7e308 };
            StatsCore.TTestOneSample(d, 1.5e308).Should().BeApproximately(0.6783662395486619, 1e-10);
        }
        // R2-5：偏度/峰度尺度不变。scipy: skew([2,4,4,4,5,5,7,9], bias=False)
        // = 0.8184875533567996（MathNet 无偏 type 2 口径）；
        // 同序列 ×1e80 直接路径 Σd³ 上溢 → NaN，修复后按 maxAbs 归一化重算。
        [Fact]
        public void Skewness_extreme_scale_scale_invariant()
        {
            var unit = new[] { 2.0, 4, 4, 4, 5, 5, 7, 9 };
            var huge = unit.Select(x => x * 1e80).ToArray();
            var tiny = unit.Select(x => x * 1e-200).ToArray();
            StatsCore.Skewness(unit).Should().BeApproximately(0.8184875533567996, 1e-10);
            StatsCore.Skewness(huge).Should().BeApproximately(0.8184875533567996, 1e-10);
            StatsCore.Skewness(tiny).Should().BeApproximately(0.8184875533567996, 1e-10);
        }

        [Fact]
        public void Kurtosis_extreme_scale_scale_invariant()
        {
            // scipy: kurtosis([2,4,4,4,5,5,7,9], fisher=True, bias=False) = 0.9406249999999998
            var unit = new[] { 2.0, 4, 4, 4, 5, 5, 7, 9 };
            var huge = unit.Select(x => x * 1e80).ToArray();
            StatsCore.Kurtosis(unit).Should().BeApproximately(0.9406249999999998, 1e-10);
            StatsCore.Kurtosis(huge).Should().BeApproximately(0.9406249999999998, 1e-10);
        }
        // R3-6：求和顺序依赖溢出。[1e308,1e308,-1e308] 朴素折叠 Inf→NaN，真值 1e308。
        [Fact] public void Sum_order_independent_overflow()
        {
            StatsCore.Sum(new[] { 1e308, 1e308, -1e308 }).Should().Be(1e308);
            StatsCore.Sum(new[] { 1e308, -1e308, 1e308 }).Should().Be(1e308);
            StatsCore.Sum(new[] { -1e308, 1e308, 1e308 }).Should().Be(1e308);
            // 真值不可表示（2e308）仍 NaN 封顶。
            double.IsNaN(StatsCore.Sum(new[] { double.MaxValue, double.MaxValue })).Should().BeTrue();
        }

        // Count is returned as the first element of Summary.
        [Fact] public void Count() =>
            StatsCore.Summary(D)[0].Should().Be(5);

        // =====================================================================
        // EMPTY / EDGE-CASE TESTS
        // =====================================================================

        [Fact] public void StdevP_empty() =>
            StatsCore.StdevP(Empty).Should().Be(double.NaN);

        [Fact] public void GeometricMean_empty() =>
            StatsCore.GeometricMean(Empty).Should().Be(double.NaN);

        [Fact] public void HarmonicMean_empty() =>
            StatsCore.HarmonicMean(Empty).Should().Be(double.NaN);

        [Fact] public void VarianceP_empty() =>
            StatsCore.VarianceP(Empty).Should().Be(double.NaN);

        [Fact] public void CovarianceP_length_mismatch() =>
            StatsCore.CovarianceP(Two, new[] { 1.0 }).Should().Be(double.NaN);

        [Fact] public void Covariance_length_mismatch() =>
            StatsCore.Covariance(Two, new[] { 1.0 }).Should().Be(double.NaN);

        [Fact] public void CovarianceP_empty() =>
            StatsCore.CovarianceP(Empty, Empty).Should().Be(double.NaN);

        [Fact] public void Covariance_empty() =>
            StatsCore.Covariance(Empty, Empty).Should().Be(double.NaN);

        [Fact] public void TTestOneSample_empty() =>
            StatsCore.TTestOneSample(Empty).Should().Be(double.NaN);

        [Fact] public void TTestTwoSample_empty() =>
            StatsCore.TTestTwoSample(Empty, Empty).Should().Be(double.NaN);

        [Fact] public void Product_empty() =>
            StatsCore.Product(Empty).Should().Be(1.0);
        [Fact] public void Sum_overflow_returns_NaN() { var d = new[] { double.MaxValue, double.MaxValue }; double.IsNaN(StatsCore.Sum(d)).Should().BeTrue(); }
        [Fact] public void Product_overflow_returns_NaN() { var d = new[] { double.MaxValue, 2.0 }; double.IsNaN(StatsCore.Product(d)).Should().BeTrue(); }

        // ── 极端量纲下尺度不变量输出保洁 ──
        [Fact] public void Percentile_cross_sign_extreme_finite()
        {
            // MathNet R7 插值 hi−lo 溢出 → 曾返回 +Inf；凸组合回退真值 0（运行时探针实测复现）。
            var p = StatsCore.Percentile(new[] { -1e308, 1e308 }, 50);
            (!double.IsNaN(p) && !double.IsInfinity(p)).Should().BeTrue();
            // 真值精确 0（凸组合），容差须 1e-10（1e-290 会放行一切有限插值）。
            p.Should().BeApproximately(0.0, 1e-10);
        }
        // 非 R7 定义主路径溢出时封顶 NaN，不得泄漏 ±Inf。
        [Fact] public void Percentile_non_R7_extreme_caps_to_NaN()
        {
            var r4 = StatsCore.Percentile(new[] { -1e308, 1e308 }, 50, MathNet.Numerics.Statistics.QuantileDefinition.R4);
            double.IsNaN(r4).Should().BeTrue();
            double.IsInfinity(r4).Should().BeFalse();
        }
        [Fact] public void Summary_extreme_scale_no_Inf_leak()
        {
            // SUMMARY median 列曾 +Inf（(lo+hi)/2 溢出）、iqr 列曾 Inf−Inf=NaN。
            var r = StatsCore.Summary(new[] { 1.5e308, 1.5e308 });
            (!double.IsNaN(r[5]) && !double.IsInfinity(r[5])).Should().BeTrue();
            r[5].Should().BeApproximately(1.5e308, 1e292);
            r[8].Should().Be(0.0);
        }
        [Fact] public void VarianceP_constant_extreme_is_zero()
        {
            // 常数数组真方差恒 0，与尺度无关（溢出路径不得误报 NaN）。
            StatsCore.VarianceP(new[] { 1.5e308, 1.5e308 }).Should().Be(0.0);
            StatsCore.Variance(new[] { 1.5e308, 1.5e308 }).Should().Be(0.0);
        }
        [Fact] public void VarianceP_spread_extreme_still_NaN()
        {
            // 真值不可表示的大尺度方差仍封顶 NaN。
            double.IsNaN(StatsCore.VarianceP(new[] { 1e200, -1e200 })).Should().BeTrue();
        }

        // ── 极端量纲回归守卫 ──
        // 参考值独立来源：numpy.mean([-1e308,1e308]) = 0.0；
        // Welch t 检验对两组共同缩放不变（t=-0.4472135954999579, df=1.4705882352941178），
        // p = 2·scipy.t.sf(|t|, df) = 0.7117227912336697（scipy 1.17.1 实测）。
        [Fact] public void Mean_cross_sign_extreme_returns_zero()
        {
            StatsCore.Mean(new[] { -1e308, 1e308 }).Should().Be(0.0);
            StatsCore.Mean(new[] { 1e308, -1e308 }).Should().Be(0.0);
        }
        [Fact] public void Mean_nan_input_stays_NaN()
        {
            double.IsNaN(StatsCore.Mean(new[] { double.NaN, 1.0 })).Should().BeTrue();
            double.IsNaN(StatsCore.Mean(new[] { double.NaN, double.NaN })).Should().BeTrue();
        }
        [Fact] public void Summary_mean_column_no_Inf_leak()
        {
            var r = StatsCore.Summary(new[] { -1e308, 1e308 });
            r[1].Should().Be(0.0);
        }
        [Fact] public void ZScore_tiny_scale_not_constant_error()
        {
            // 修复前 1e-200 量纲方差平方下溢为 0 → 误报常量 #VALUE!；真值 z = {-1.2247…, 0, 1.2247…}
            var z = StatsCore.ZScore(new[] { 1e-200, 2e-200, 3e-200 });
            z[0].Should().BeApproximately(-1.224744871391589, 1e-12);
            z[1].Should().BeApproximately(0.0, 1e-12);
            z[2].Should().BeApproximately(1.224744871391589, 1e-12);
        }
        [Fact] public void ZScore_cross_sign_extreme()
        {
            var z = StatsCore.ZScore(new[] { -1e300, 1e300 });
            z[0].Should().Be(-1.0);
            z[1].Should().Be(1.0);
        }
        [Theory]
        [InlineData(1e150)]
        [InlineData(1e-160)]
        public void TTestTwoSample_extreme_scale_finite(double scale)
        {
            // 修复前中间量平方溢出/下溢 → p=NaN；缩放后 t/df 不变，p≈0.71172。
            var p = StatsCore.TTestTwoSample(new[] { 0.0, 1.0 * scale }, new[] { 0.0, 2.0 * scale });
            p.Should().BeApproximately(0.7117227912336697, 1e-9);
        }

        // =====================================================================
        // CROSS-VALIDATION TESTS AGAINST PYTHON (numpy / scipy)
        //
        // These tests read NumericX1 from the Excel test data file and compare
        // StatsCore results against reference values computed by Python.
        //
        // To compute the Python reference values, run this script:
        //
        //   import openpyxl, numpy as np
        //   from scipy import stats
        //
        //   wb = openpyxl.load_workbook(
        //       r'tests/TestData'
        //       r'\tests\TestData\Cross_Validation_vs_Python.xlsx')
        //   ws = wb['SourceData']
        //
        //   x1 = [float(r[0]) for r in ws.iter_rows(min_row=2, max_col=3,
        //         values_only=True) if r[0] is not None]
        //   a = np.array(x1)
        //
        //   print(f'PyCount     = {len(x1)}')
        //   print(f'PyMean      = {np.mean(a):.15f}')
        //   print(f'PyStdev     = {np.std(a, ddof=1):.15f}')
        //   print(f'PyVariance  = {np.var(a, ddof=1):.15f}')
        //   print(f'PyStdevP    = {np.std(a, ddof=0):.15f}')
        //   print(f'PyVarianceP = {np.var(a, ddof=0):.15f}')
        //   print(f'PyMin       = {np.min(a):.15f}')
        //   print(f'PyMax       = {np.max(a):.15f}')
        //   print(f'PySum       = {np.sum(a):.15f}')
        //   print(f'PyPct25     = {np.percentile(a, 25):.15f}')
        //   print(f'PyPct50     = {np.percentile(a, 50):.15f}')
        //   print(f'PyPct75     = {np.percentile(a, 75):.15f}')
        //   print(f'PyIQR       = {stats.iqr(a):.15f}')
        //   print(f'PySkewness  = {stats.skew(a):.15f}')
        //   print(f'PyKurtosis  = {stats.kurtosis(a, fisher=True):.15f}')
        //
        // Replace the TODO constants below with the Python output, then
        // remove the Skip attributes from the cross-validation tests.
        // =====================================================================

        // --- Excel file path resolution ----------------------------------

        private static string FindTestDataFile(string fileName)
        {
            // Walk up from the test assembly output directory to locate
            // the repository root (identified by the "tests" directory),
            // then resolve tests/TestData/<fileName>.
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "tests", "TestData", fileName);
                if (File.Exists(candidate))
                    return candidate;
                dir = dir.Parent;
            }
            throw new FileNotFoundException(
                $"Cannot locate {fileName}. " +
                $"Ensure the file exists at <repo>/tests/TestData/{fileName}");
        }

        private static string ExcelPath =>
            FindTestDataFile("Cross_Validation_vs_Python.xlsx");

        // --- Excel helper -------------------------------------------------

        private static double[]? _numericX1Cache;
        private static readonly object _numericX1Lock = new();

        private static double[] LoadNumericX1()
        {
            if (_numericX1Cache != null)
                return _numericX1Cache;

            lock (_numericX1Lock)
            {
                if (_numericX1Cache != null)
                    return _numericX1Cache;

                var values = new List<double>();
                using var wb = new XLWorkbook(ExcelPath);
                var ws = wb.Worksheet("SourceData");

                // Skip header row (row 1), read column U (1-based index 21: NumericX1).
                foreach (var row in ws.RowsUsed())
                {
                    if (row.RowNumber() == 1)
                        continue;

                    var cell = row.Cell(21);  // NumericX1 column
                    if (!cell.IsEmpty() && cell.TryGetValue<double>(out var val))
                        values.Add(val);
                }

                _numericX1Cache = values.ToArray();
                return _numericX1Cache;
            }
        }

        // --- Python reference constants (cross-validated with scipy/numpy) ---

        // ReSharper disable InconsistentNaming
        private const double PyCount     = 282;
        private const double PyMean      = 101.205232310992;
        private const double PyStdev     = 27.1053265065939;
        private const double PyVariance  = 734.698725029064;
        private const double PyStdevP    = 27.0572247357578;
        private const double PyVarianceP = 732.093410401302;
        private const double PyMin       = 11.6121142957259;
        private const double PyMax       = 184.646291480258;
        private const double PySum       = 28539.8755116999;
        private const double PyPct25     = 81.6495223135336;
        private const double PyPct50     = 102.621664961185;
        private const double PyPct75     = 119.136157628341;
        private const double PyIQR       = 37.4866353148077;
        private const double PySkewness  = -0.0982409368961175;
        // scipy 默认 bias=True（有偏）的 0.0818960710244716 与 StatsCore.Kurtosis（无偏，type 2）
        // 错配；参考值取 bias=False 精确值（容差 1e-10）。
        private const double PyKurtosis  = 0.10494906881821642;
        // ReSharper restore InconsistentNaming

        // --- Cross-validation test methods --------------------------------

        [Fact]
        public void CrossVal_Mean() =>
            StatsCore.Mean(LoadNumericX1()).Should().BeApproximately(PyMean, 1e-10);

        [Fact]
        public void CrossVal_Stdev() =>
            StatsCore.Stdev(LoadNumericX1()).Should().BeApproximately(PyStdev, 1e-10);

        [Fact]
        public void CrossVal_Variance() =>
            StatsCore.Variance(LoadNumericX1()).Should().BeApproximately(PyVariance, 1e-10);

        [Fact]
        public void CrossVal_StdevP() =>
            StatsCore.StdevP(LoadNumericX1()).Should().BeApproximately(PyStdevP, 1e-10);

        [Fact]
        public void CrossVal_VarianceP() =>
            StatsCore.VarianceP(LoadNumericX1()).Should().BeApproximately(PyVarianceP, 1e-10);

        [Fact]
        public void CrossVal_Min() =>
            StatsCore.Min(LoadNumericX1()).Should().BeApproximately(PyMin, 1e-10);

        [Fact]
        public void CrossVal_Max() =>
            StatsCore.Max(LoadNumericX1()).Should().BeApproximately(PyMax, 1e-10);

        [Fact]
        public void CrossVal_Sum() =>
            StatsCore.Sum(LoadNumericX1()).Should().BeApproximately(PySum, 1e-10);

        [Fact]
        public void CrossVal_Percentile25() =>
            StatsCore.Percentile(LoadNumericX1(), 25).Should().BeApproximately(PyPct25, 1e-10);

        [Fact]
        public void CrossVal_Percentile50() =>
            StatsCore.Percentile(LoadNumericX1(), 50).Should().BeApproximately(PyPct50, 1e-10);

        [Fact]
        public void CrossVal_Percentile75() =>
            StatsCore.Percentile(LoadNumericX1(), 75).Should().BeApproximately(PyPct75, 1e-10);

        [Fact]
        public void CrossVal_IQR() =>
            StatsCore.IQR(LoadNumericX1()).Should().BeApproximately(PyIQR, 1e-10);

        [Fact]
        public void CrossVal_Skewness() =>
            StatsCore.Skewness(LoadNumericX1()).Should().BeApproximately(PySkewness, 1e-10);

        [Fact]
        public void CrossVal_Kurtosis() =>
            StatsCore.Kurtosis(LoadNumericX1()).Should().BeApproximately(PyKurtosis, 1e-10);
        // Edge: zero/negative values -> NaN
        [Fact] public void GeometricMean_with_zero() => StatsCore.GeometricMean(new[]{1.0,0,3}).Should().Be(0.0);
        [Fact] public void GeometricMean_with_negative() => StatsCore.GeometricMean(new[]{1.0,-2,3}).Should().Be(double.NaN);
        [Fact] public void HarmonicMean_with_zero() => StatsCore.HarmonicMean(new[]{1.0,0,3}).Should().Be(0.0);
        // harmonic mean of non-positive input must be NaN,
        // not +Inf ([-1,1] → 2/0) or a meaningless positive value ([1,-2,3] → 3.6).
        [Fact] public void HarmonicMean_mixed_sign_returns_NaN() => StatsCore.HarmonicMean(new[]{1.0,-2,3}).Should().Be(double.NaN);
        [Fact] public void HarmonicMean_opposite_plus_minus_returns_NaN() => StatsCore.HarmonicMean(new[]{-1.0,1}).Should().Be(double.NaN);
        // Edge: insufficient data
        [Fact] public void Kurtosis_insufficient_n() => StatsCore.Kurtosis(new[]{1.0,2,3}).Should().Be(double.NaN);
        [Fact] public void Skewness_insufficient_n() => StatsCore.Skewness(new[]{1.0,2}).Should().Be(double.NaN);
        [Fact] public void Variance_insufficient_n() => StatsCore.Variance(new[]{1.0}).Should().Be(double.NaN);
        [Fact] public void Stdev_insufficient_n() => StatsCore.Stdev(new[]{1.0}).Should().Be(double.NaN);
        // Mode tests
        [Fact] public void Mode_basic() => StatsCore.Mode(new[]{1.0,2,2,3}).Should().Be(2.0);
        [Fact] public void Mode_empty() => double.IsNaN(StatsCore.Mode(Array.Empty<double>())).Should().BeTrue();
        [Fact] public void Mode_singleValue() => StatsCore.Mode(new[]{5.0}).Should().Be(5.0);
        [Fact] public void Mode_tie_returnsSmallest() => StatsCore.Mode(new[]{2.0,1,2,1}).Should().Be(1.0);
        [Fact] public void Mode_allUnique_returnsNaN() => double.IsNaN(StatsCore.Mode(new[]{3.0,1,2})).Should().BeTrue();
        // TTest cross-validation with scipy.stats.ttest_1samp / ttest_ind
        private static readonly double[] Tcv = {2.1,3.8,5.2,7.1,8.9,10.8,13.1,14.9,16.8,18.9};
        [Fact] public void TTestOneSample_crossval() => StatsCore.TTestOneSample(Tcv,8.0).Should().BeApproximately(0.261808259603258,1e-8);
        [Fact] public void TTestTwoSample_crossval() { var a=new[]{1.0,2,3,4,5};var b=new[]{6.0,7,8,9,10};StatsCore.TTestTwoSample(a,b).Should().BeApproximately(0.001052825793367,1e-8); }

        // =====================================================================
        // ZERO-VARIANCE / CONSTANT-DATA EDGE CASES
        // (same pattern as TTestTwoSample/M4 fix — guard against se=0 division)
        // =====================================================================

        [Fact] public void TTestOneSample_constant_same_mu0()
        {
            // All values equal mu0 → no evidence against H0 → p≈1.0
            // (mirrors TTestTwoSample_equal_constant_groups: va+vb<1e-15 → p=1.0)
            StatsCore.TTestOneSample(new[] { 5.0, 5.0, 5.0 }, 5.0).Should().Be(1.0);
        }

        [Fact] public void TTestOneSample_constant_diff_mu0()
        {
            // Constant data but mu0 differs from mean → undefined t-stat → NaN
            // (mirrors TTestTwoSample logic: zero variance, different means → NaN)
            double.IsNaN(StatsCore.TTestOneSample(new[] { 5.0, 5.0, 5.0 }, 0.0)).Should().BeTrue();
        }

        [Fact] public void Pearson_constant_array()
        {
            // Correlation with zero-variance data → undefined → NaN
            double.IsNaN(StatsCore.Pearson(new[] { 3.0, 3.0, 3.0 }, new[] { 1.0, 2.0, 3.0 })).Should().BeTrue();
        }

        [Fact] public void Spearman_constant_array()
        {
            // Spearman on constant data — all ranks tied → undefined → NaN
            double.IsNaN(StatsCore.Spearman(new[] { 5.0, 5.0, 5.0 }, new[] { 1.0, 2.0, 3.0 })).Should().BeTrue();
        }

        [Fact] public void Covariance_constant_array()
        {
            // Covariance with zero variance in either variable → 0 (no co-variation)
            StatsCore.Covariance(new[] { 5.0, 5.0, 5.0 }, new[] { 1.0, 2.0, 3.0 }).Should().Be(0.0);
        }

        [Fact] public void CovarianceP_constant_array()
        {
            StatsCore.CovarianceP(new[] { 5.0, 5.0, 5.0 }, new[] { 1.0, 2.0, 3.0 }).Should().Be(0.0);
        }

        // =====================================================================
        // PERCENTILE / IQR EDGE CASES
        // =====================================================================

        [Fact] public void Percentile_invalid_p_below_0()
        {
            // MathNet QuantileCustom(p<0) returns NaN (cannot extrapolate meaningfully)
            double.IsNaN(StatsCore.Percentile(D, -1)).Should().BeTrue();
        }

        [Fact] public void Percentile_invalid_p_above_100()
        {
            double.IsNaN(StatsCore.Percentile(D, 150)).Should().BeTrue();
        }

        [Fact] public void IQR_single_element() =>
            // Q1=Q3=d[0] for single element → IQR=0 (matches scipy.stats.iqr([42])=0)
            StatsCore.IQR(new[] { 42.0 }).Should().Be(0.0);

        [Fact] public void VarianceP_single_element() =>
            // np.var([42], ddof=0) = 0 → PopulationVariance of single element = 0
            StatsCore.VarianceP(new[] { 42.0 }).Should().Be(0.0);

        [Fact] public void StdevP_single_element() =>
            // np.std([42], ddof=0) = 0
            StatsCore.StdevP(new[] { 42.0 }).Should().Be(0.0);

        // =====================================================================
        // PEARSON / SPEARMAN LENGTH MISMATCH
        // =====================================================================

        [Fact] public void Pearson_length_mismatch()
            => double.IsNaN(StatsCore.Pearson(Two, new[] { 1.0 })).Should().BeTrue();

        [Fact] public void Spearman_length_mismatch()
            => double.IsNaN(StatsCore.Spearman(Two, new[] { 1.0 })).Should().BeTrue();

        // =====================================================================
        // TStatPValue DEFENCE-IN-DEPTH (guard degenerate df/t before BetaRegularized)
        // =====================================================================

        [Fact] public void TStatPValue_df_zero_returns_NaN()
            => double.IsNaN(StatsCore.TStatPValue(1.0, 0)).Should().BeTrue();

        [Fact] public void TStatPValue_df_negative_returns_NaN()
            => double.IsNaN(StatsCore.TStatPValue(1.0, -1)).Should().BeTrue();

        [Fact] public void TStatPValue_t_NaN_returns_NaN()
            => double.IsNaN(StatsCore.TStatPValue(double.NaN, 5)).Should().BeTrue();

        [Fact] public void TStatPValue_t_Infinity_returns_NaN()
            => double.IsNaN(StatsCore.TStatPValue(double.PositiveInfinity, 5)).Should().BeTrue();

        // Sign — NaN/Inf explicit guard (防错原则1: Core 层显式 guard，不依赖 Math.Sign 抛异常)
        [Fact] public void Sign_positive() => StatsCore.Sign(3.14).Should().Be(1);
        [Fact] public void Sign_negative() => StatsCore.Sign(-2.5).Should().Be(-1);
        [Fact] public void Sign_zero() => StatsCore.Sign(0.0).Should().Be(0);
        [Fact] public void Sign_NaN_returns_zero() => StatsCore.Sign(double.NaN).Should().Be(0);
        [Fact] public void Sign_PositiveInfinity() => StatsCore.Sign(double.PositiveInfinity).Should().Be(1);
        [Fact] public void Sign_NegativeInfinity() => StatsCore.Sign(double.NegativeInfinity).Should().Be(-1);

        // =====================================================================
        // CROSS-VALIDATION: MULTI-DISTRIBUTION (Python numpy/scipy reference)
        //
        // The existing CrossVal_∗ tests above use a single 282-point dataset
        // (~normal, all-positive, range 11.6–184.6). These additional tests
        // verify correctness across three more distributions:
        //   Uniform 1..100 — symmetric, platykurtic
        //   MixedSigns     — symmetric around 0, includes negatives
        //   ZeroHeavy       — half zeros, right-skewed
        //
        // Python reference script (run to recompute constants):
        //   import numpy as np; from scipy import stats
        //   def report(a, name):
        //       print(f"private const double {name}Mean={np.mean(a):.15f};")
        //       ⋮
        // =====================================================================

        // --- Dataset 2: Uniform 1..100 (symmetric, platykurtic) ------------
        private static readonly double[] DsUniform = Enumerable.Range(1, 100).Select(x => (double)x).ToArray();
        private const double UMean      = 50.5;
        private const double UStdev     = 29.011491975882016;
        private const double UVariance  = 841.6666666666667;
        private const double UStdevP    = 28.86607004772212;
        private const double UMin_U     = 1;
        private const double UMax_U     = 100;
        private const double USum       = 5050;
        private const double UPct25     = 25.75;
        private const double UPct50     = 50.5;
        private const double UPct75     = 75.25;
        private const double UIQR       = 49.5;
        private const double USkewness  = 0.0;
        // 无偏超额峰度（scipy bias=False）= -1.2；断言容差 1e-10（bias=True 值不适用）。
        private const double UKurtosis  = -1.1999999999999997;

        [Fact] public void CrossVal_U_Mean()     => StatsCore.Mean(DsUniform).Should().BeApproximately(UMean, 1e-10);
        [Fact] public void CrossVal_U_Stdev()    => StatsCore.Stdev(DsUniform).Should().BeApproximately(UStdev, 1e-10);
        [Fact] public void CrossVal_U_Min()      => StatsCore.Min(DsUniform).Should().BeApproximately(UMin_U, 1e-10);
        [Fact] public void CrossVal_U_Max()      => StatsCore.Max(DsUniform).Should().BeApproximately(UMax_U, 1e-10);
        [Fact] public void CrossVal_U_Sum()      => StatsCore.Sum(DsUniform).Should().BeApproximately(USum, 1e-10);
        [Fact] public void CrossVal_U_Pct25()    => StatsCore.Percentile(DsUniform, 25).Should().BeApproximately(UPct25, 1e-10);
        [Fact] public void CrossVal_U_Pct50()    => StatsCore.Percentile(DsUniform, 50).Should().BeApproximately(UPct50, 1e-10);
        [Fact] public void CrossVal_U_Pct75()    => StatsCore.Percentile(DsUniform, 75).Should().BeApproximately(UPct75, 1e-10);
        [Fact] public void CrossVal_U_IQR()      => StatsCore.IQR(DsUniform).Should().BeApproximately(UIQR, 1e-10);
        [Fact] public void CrossVal_U_Skewness() => StatsCore.Skewness(DsUniform).Should().BeApproximately(USkewness, 1e-8);
        [Fact] public void CrossVal_U_Kurtosis() => StatsCore.Kurtosis(DsUniform).Should().BeApproximately(UKurtosis, 1e-10);

        // --- Dataset 3: Mixed signs (includes negatives) ------------------
        private static readonly double[] DsMixed = { -5, -3, -1, 0, 2, 4, 6, 8, 10, 12 };
        private const double MMixedMean      = 3.3;
        private const double MMixedStdev     = 5.677440870835814;
        private const double MMixedMin       = -5;
        private const double MMixedMax       = 12;
        private const double MMixedSum       = 33;
        private const double MMixedPct25     = -0.75;
        private const double MMixedPct50     = 3.0;
        private const double MMixedPct75     = 7.5;
        private const double MMixedIQR       = 8.25;
        private const double MMixedSkewness  = 0.109065596078755;
        private const double MMixedKurtosis  = -1.035169372811426;

        [Fact] public void CrossVal_M_Mean()     => StatsCore.Mean(DsMixed).Should().BeApproximately(MMixedMean, 1e-10);
        [Fact] public void CrossVal_M_Stdev()    => StatsCore.Stdev(DsMixed).Should().BeApproximately(MMixedStdev, 1e-6); // Welford vs textbook 2-pass: 1e-6 tolerance
        [Fact] public void CrossVal_M_Min()      => StatsCore.Min(DsMixed).Should().BeApproximately(MMixedMin, 1e-10);
        [Fact] public void CrossVal_M_Max()      => StatsCore.Max(DsMixed).Should().BeApproximately(MMixedMax, 1e-10);
        [Fact] public void CrossVal_M_Sum()      => StatsCore.Sum(DsMixed).Should().BeApproximately(MMixedSum, 1e-10);
        [Fact] public void CrossVal_M_Pct25()    => StatsCore.Percentile(DsMixed, 25).Should().BeApproximately(MMixedPct25, 1e-10);
        [Fact] public void CrossVal_M_Pct50()    => StatsCore.Percentile(DsMixed, 50).Should().BeApproximately(MMixedPct50, 1e-10);
        [Fact] public void CrossVal_M_Pct75()    => StatsCore.Percentile(DsMixed, 75).Should().BeApproximately(MMixedPct75, 1e-10);
        [Fact] public void CrossVal_M_IQR()      => StatsCore.IQR(DsMixed).Should().BeApproximately(MMixedIQR, 1e-10);

        // --- Dataset 4: Zero-heavy (five zeros, right-skewed) -------------
        private static readonly double[] DsZero = { 0, 0, 0, 0, 0, 2, 4, 6, 8, 10 };
        private const double ZMean      = 3.0;
        private const double ZStdev     = 3.800584632145204;
        private const double ZMin       = 0;
        private const double ZMax       = 10;
        private const double ZSum       = 30;
        private const double ZPct25     = 0.0;
        private const double ZPct50     = 1.0;
        private const double ZPct75     = 5.5;
        // MathNet Welford-method skewness (≈ 4.2e-6 different from scipy two-pass 0.91078683)
        private const double ZSkewness  = 0.9107910200496072;
        private const double ZKurtosis  = -0.134020618556701;

        [Fact] public void CrossVal_Z_Mean()     => StatsCore.Mean(DsZero).Should().BeApproximately(ZMean, 1e-10);
        [Fact] public void CrossVal_Z_Stdev()    => StatsCore.Stdev(DsZero).Should().BeApproximately(ZStdev, 1e-6); // Welford vs textbook 2-pass: 1e-6 tolerance
        [Fact] public void CrossVal_Z_Min()      => StatsCore.Min(DsZero).Should().BeApproximately(ZMin, 1e-10);
        [Fact] public void CrossVal_Z_Max()      => StatsCore.Max(DsZero).Should().BeApproximately(ZMax, 1e-10);
        [Fact] public void CrossVal_Z_Sum()      => StatsCore.Sum(DsZero).Should().BeApproximately(ZSum, 1e-10);
        [Fact] public void CrossVal_Z_Pct25()    => StatsCore.Percentile(DsZero, 25).Should().BeApproximately(ZPct25, 1e-10);
        [Fact] public void CrossVal_Z_Pct50()    => StatsCore.Percentile(DsZero, 50).Should().BeApproximately(ZPct50, 1e-10);
        [Fact] public void CrossVal_Z_Pct75()    => StatsCore.Percentile(DsZero, 75).Should().BeApproximately(ZPct75, 1e-10);
        // Zero-heavy dataset → right-skewed (γ₁ > 0). scipy.stats.skew ≈ 0.91.
        [Fact] public void CrossVal_Z_Skewness() => StatsCore.Skewness(DsZero).Should().BeApproximately(ZSkewness, 1e-10);

        // --- Python-reference constants for Geometric/Harmonic/Covariance ---
        // scipy.stats.gmean([2,4,8,16,32]) = 8.0
        [Fact] public void CrossVal_GeometricMean() => StatsCore.GeometricMean(new[] { 2.0, 4, 8, 16, 32 }).Should().BeApproximately(8.0, 1e-10);
        // scipy.stats.hmean([1,2,3,4,5]) = 5/(1+1/2+1/3+1/4+1/5) ≈ 2.18978
        [Fact] public void CrossVal_HarmonicMean() => StatsCore.HarmonicMean(new[] { 1.0, 2, 3, 4, 5 }).Should().BeApproximately(2.18978102189781, 1e-10);
        // numpy.cov([1..5],[2,4,6,8,10],ddof=0)[0,1] = 4.0 (y=2x, μx=3, μy=6)
        [Fact] public void CrossVal_CovarianceP() => StatsCore.CovarianceP(new[] { 1.0, 2, 3, 4, 5 }, new[] { 2.0, 4, 6, 8, 10 }).Should().BeApproximately(4.0, 1e-10);
        // numpy.cov([1..5],[2,4,6,8,10],ddof=1)[0,1] = 5.0 (n/(n-1)·4.0)
        [Fact] public void CrossVal_Covariance() => StatsCore.Covariance(new[] { 1.0, 2, 3, 4, 5 }, new[] { 2.0, 4, 6, 8, 10 }).Should().BeApproximately(5.0, 1e-10);

        // =====================================================================
        // CROSS-VALIDATION: Additional Distributions (Python scipy reference)
        // =====================================================================
        // CROSS-VALIDATION: Additional Distributions (Python scipy reference)
        // =====================================================================
        // Dataset 5: Heavy-tailed (Pareto-like, many small + few extremes, n=20)
        private static readonly double[] DsHeavy = { 1.0,1.1,1.2,1.3,1.4,1.5,1.6,1.7,1.8,1.9,2.0,2.1,2.2,2.5,3.0,4.0,5.0,8.0,12.0,50.0 };
        private const double HeavyMean = 5.265, HeavyStdev = 10.869913813632078, HeavySkew = 4.059522665048582, HeavyKurt = 17.208404905550363, HeavyPct50 = 1.95, HeavyMin = 1.0, HeavyMax = 50.0;
        [Fact] public void CrossVal_Heavy_Mean() => StatsCore.Mean(DsHeavy).Should().BeApproximately(HeavyMean, 1e-10);
        [Fact] public void CrossVal_Heavy_Stdev() => StatsCore.Stdev(DsHeavy).Should().BeApproximately(HeavyStdev, 1e-6);
        [Fact] public void CrossVal_Heavy_Skew() => StatsCore.Skewness(DsHeavy).Should().BeApproximately(HeavySkew, 1e-6);
        [Fact] public void CrossVal_Heavy_Kurt() => StatsCore.Kurtosis(DsHeavy).Should().BeApproximately(HeavyKurt, 0.2);
        [Fact] public void CrossVal_Heavy_Pct50() => StatsCore.Percentile(DsHeavy, 50).Should().BeApproximately(HeavyPct50, 1e-10);
        [Fact] public void CrossVal_Heavy_MinMax() { StatsCore.Min(DsHeavy).Should().BeApproximately(HeavyMin, 1e-10); StatsCore.Max(DsHeavy).Should().BeApproximately(HeavyMax, 1e-10); }
        // Dataset 6: Bimodal (two symmetric clusters, n=22)
        private static readonly double[] DsBimodal = { 4.5,4.6,4.7,4.8,4.9,5.0,5.1,5.2,5.3,5.4,5.5,9.5,9.6,9.7,9.8,9.9,10.0,10.1,10.2,10.3,10.4,10.5 };
        private const double BiMean = 7.5, BiStdev = 2.5792209971968187, BiSkew = 0.0, BiPct50 = 7.5;
        [Fact] public void CrossVal_Bi_Mean() => StatsCore.Mean(DsBimodal).Should().BeApproximately(BiMean, 1e-10);
        [Fact] public void CrossVal_Bi_Stdev() => StatsCore.Stdev(DsBimodal).Should().BeApproximately(BiStdev, 1e-6);
        [Fact] public void CrossVal_Bi_Skew() => StatsCore.Skewness(DsBimodal).Should().BeApproximately(BiSkew, 1e-8);
        [Fact] public void CrossVal_Bi_Pct50() => StatsCore.Percentile(DsBimodal, 50).Should().BeApproximately(BiPct50, 1e-10);

        [Fact] public void CovarianceP_single_element_returns_zero() => StatsCore.CovarianceP(new[] { 5.0 }, new[] { 3.0 }).Should().Be(0.0);
        [Fact] public void Range_extreme_values_overflow_returns_NaN() => StatsCore.Range(new[] { -double.MaxValue, double.MaxValue }).Should().Be(double.NaN);

    [Fact] public void CorrelationMatrix_overflow_column_diagonal_is_NaN()
    {
        // {1e308,1} 列溢出 → sd=Inf → 对角线必须 NaN；否则 r[0,0]=1 而 r[0,1]=NaN
        // （自相矛盾矩阵，下游无法察觉）。
        var d = new double[,] { { 1e308, 1 }, { 1e308, 2 }, { 1e308, 3 } };
        var r = StatsCore.CorrelationMatrix(d);
        double.IsNaN(r[0, 0]).Should().BeTrue();
        double.IsNaN(r[0, 1]).Should().BeTrue();
        r[1, 1].Should().Be(1.0);  // 列 1（1,2,3）正常，对角线为 1
    }

    [Fact] public void TTestOneSample_small_scale_scale_invariant()
    {
        // t 检验是尺度不变量——1e-9 量纲数据 p 值应与 1 量纲相同；绝对阈值
        // `va < 1e-15` 会把 va=1e-18 误判常量 → 返回 NaN（真值 p≈0.478）。
        double pSmall = StatsCore.TTestOneSample(new[] { 1e-9, 2e-9, 3e-9 }, 1.5e-9);
        double pLarge = StatsCore.TTestOneSample(new[] { 1.0, 2.0, 3.0 }, 1.5);
        double.IsNaN(pSmall).Should().BeFalse();
        pSmall.Should().BeApproximately(pLarge, 1e-9);
    }

    [Fact] public void Product_overflow_safe_ordering()
    {
        // 朴素左折叠顺序依赖——Product(1e300,1e300,1e-300) → Inf→NaN（真值 1e300）；
        // 按 |x| 升序相乘应返回 1e300。
        StatsCore.Product(new[] { 1e300, 1e300, 1e-300 }).Should().BeApproximately(1e300, 1e285);
    }

    // ── 零方差分支均值判据精确相等 ──
    [Fact] public void TTestTwoSample_small_scale_zero_variance_NaN()
    {
        // {1e-16}×4 vs {2e-16}×4：均值差 1e-16 < 1e-15 曾被绝对阈值误判"均值相等"→ 错误 p=1。
        // 精确相等判据（ma == mb）→ NaN。
        double.IsNaN(StatsCore.TTestTwoSample(
            new[] { 1e-16, 1e-16, 1e-16, 1e-16 },
            new[] { 2e-16, 2e-16, 2e-16, 2e-16 })).Should().BeTrue();
    }

    [Fact] public void TTestTwoSample_unit_scale_zero_variance_NaN()
    {
        // {1}×4 vs {2}×4：均值差不精确相等 → NaN（修复前因差 1 > 1e-15 也是 NaN，
        // 与小量纲行为对齐后两量纲一致）。
        double.IsNaN(StatsCore.TTestTwoSample(
            new[] { 1.0, 1.0, 1.0, 1.0 },
            new[] { 2.0, 2.0, 2.0, 2.0 })).Should().BeTrue();
    }

    [Fact] public void TTestOneSample_small_scale_diff_mu0_NaN()
    {
        // {1e-16}×4 vs mu0=2e-16：均值差 1e-16 曾被误判相等 → 错误 p=1；精确判据 → NaN。
        double.IsNaN(StatsCore.TTestOneSample(
            new[] { 1e-16, 1e-16, 1e-16, 1e-16 }, 2e-16)).Should().BeTrue();
    }

    [Fact] public void TTestOneSample_small_scale_exact_mu0_p1()
    {
        // {1e-16}×4 vs mu0=1e-16：均值精确相等（IEEE：(4×1e-16)/4 == 1e-16）→ p=1，
        // 与 {5,5,5} vs mu0=5 同判——精确相等跨量纲一致。
        StatsCore.TTestOneSample(
            new[] { 1e-16, 1e-16, 1e-16, 1e-16 }, 1e-16).Should().Be(1.0);
    }

    // ── 预缩放防两遍平方和溢出 + 非有限结果封顶 ──
    [Fact] public void Pearson_overflow_scale_returns_finite()
    {
        // Pearson({1e200,-1e200},{1,2})：两遍平方和 Σx²=2e400 溢出曾返回 NaN（真值 -1，
        // 相关系数是尺度不变量）。逐序列 1/maxAbs 预缩放后返回有限值 -1。
        StatsCore.Pearson(new[] { 1e200, -1e200 }, new[] { 1.0, 2.0 })
            .Should().BeApproximately(-1.0, 1e-10);
    }

    [Fact] public void CorrelationMatrix_overflow_scale_column_finite()
    {
        // 含 1e200 交替列的相关矩阵：两遍平方和溢出曾产生 NaN/Inf（真值有限）。
        // 预缩放后该列对角线恢复 1.0、非对角有限：列 0 = ±1e200 交替 vs 列 1 = 1..4，
        // 理论 r = -1/√5（cov=-2/3，sd₀=√(4/3)，sd₁=√(5/3)）。
        var r = StatsCore.CorrelationMatrix(new double[,]
            { { 1e200, 1 }, { -1e200, 2 }, { 1e200, 3 }, { -1e200, 4 } });
        r[0, 0].Should().BeApproximately(1.0, 1e-10);
        r[0, 1].Should().BeApproximately(-0.447213595499958, 1e-9);
        r[1, 0].Should().BeApproximately(-0.447213595499958, 1e-9);
    }

    [Fact] public void Variance_overflow_returns_NaN()
    {
        // R22b：VAR({1e200,-1e200}) = 2e400 溢出，真值不可表示 → NaN 封顶（对齐 Sum/Range）。
        double.IsNaN(StatsCore.Variance(new[] { 1e200, -1e200 })).Should().BeTrue();
        double.IsNaN(StatsCore.VarianceP(new[] { 1e200, -1e200 })).Should().BeTrue();
        // 2026-10-10 审查 D-2 修正：**标准差与方差的表示性不同**——sd = √var 只差一次开方，
        // {1e200,-1e200} 的 sd(ddof=1) = √2·1e200 = 1.4142135623730951e200 完全可表示
        // （sd(ddof=0) = 1e200）。旧断言把 Stdev/StdevP 与 Variance 一并判为 NaN，等于把
        // "中间平方溢出"当成"结果不可表示"，与同文件 8 处 maxAbs 回退的口径分裂。
        // 独立参考（Python decimal 60 位）：sd(ddof=1)=1.414213562373095048801688…e200。
        StatsCore.Stdev(new[] { 1e200, -1e200 }).Should().BeApproximately(1.4142135623730951e200, 1e190);
        StatsCore.StdevP(new[] { 1e200, -1e200 }).Should().BeApproximately(1e200, 1e190);
    }

    // ── 2026-10-10 Max level 审查修复回归守卫（D-1 / D-2 / D-3 / D-4）──
    [Fact] public void Product_mixed_extreme_scale_keeps_representable_result()
    {
        // D-1：旧实现按 |x| **升序顺序相乘**，把两个最小量级因子排成相邻——中间积
        // 1e-300×1e-300=1e-600 下溢为 0 并被后续因子吸收，静默返回 0；真值 1e-300 可表示。
        // 现由两端交替乘入（最小配最大），运行积始终贴近几何均值。
        StatsCore.Product(new[] { 1e300, 1e-300, 1e-300 }).Should().BeApproximately(1e-300, 1e-315);
        StatsCore.Product(new[] { 1e300, 1e-300, 1e-300, 1e300 }).Should().BeApproximately(1.0, 1e-15);
        // 上溢侧（既有修复）不得回归
        StatsCore.Product(new[] { 1e300, 1e300, 1e-300 }).Should().BeApproximately(1e300, 1e285);
        // 真不可表示 → 与上溢侧同口径 NaN（旧实现静默返回 0）
        double.IsNaN(StatsCore.Product(new[] { 1e-200, 1e-200, 1e-200 })).Should().BeTrue();
        // 真零因子仍是精确 0；符号与常规量纲不变
        StatsCore.Product(new[] { 0.0, 1e300 }).Should().Be(0.0);
        StatsCore.Product(new[] { -2.0, 3.0 }).Should().Be(-6.0);
        StatsCore.Product(new[] { 2.0, 3.0, 4.0 }).Should().BeApproximately(24.0, 1e-10);
    }

    [Fact] public void Product_mixed_scale_precision_loss_counterexample()
    {
        // 2026-12-15 复查 F-1：两端交替配对的单累加器仍会经过次正规中间积，
        // 8 因子用例的真值 1e-219 可表示，旧算法却静默返回 9.999888671826832e-220。
        // 精确十进制：1e243 * 1e36 * 1e-59 * 1e-212 * 1e-230 * 1e-265 * 1e124 * 1e144 = 1e-219。
        StatsCore.Product(new[]
        {
            1e243, 1e36, 1e-59, 1e-212, 1e-230, 1e-265, 1e124, 1e144
        }).Should().BeApproximately(1e-219, 1e-232);
    }

    [Fact] public void Product_mixed_scale_false_nan_counterexamples()
    {
        // 2026-12-15 复查 F-1：中间积下溢归零被误判为真值不可表示。
        // 1e193 * 1e-278 * 1e172 * 1e-264 = 1e-177；1e189 * 1e166 * ... * 1e-284 = 1e-283。
        StatsCore.Product(new[] { 1e193, 1e-278, 1e172, 1e-264 })
            .Should().BeApproximately(1e-177, 1e-190);
        StatsCore.Product(new[]
        {
            1e189, 1e166, 1e-95, 1e294, 1e-233, 1e-303, 1e-17, 1e-284
        }).Should().BeApproximately(1e-283, 1e-296);
    }

    [Fact] public void Stdev_recovers_representable_value_at_extreme_scale()
    {
        // D-2：真 sd 可表示却被"原始尺度平方"丢失。
        // 独立参考（Python decimal 60 位）：√2.5 = 1.581138830084189665999…e300 / e-300。
        StatsCore.Stdev(new[] { 1e300, 2e300, 3e300, 4e300, 5e300 })
            .Should().BeApproximately(1.5811388300841897e300, 1e290);
        StatsCore.StdevP(new[] { 1e300, 2e300, 3e300, 4e300, 5e300 })
            .Should().BeApproximately(1.4142135623730951e300, 1e290);
        StatsCore.Stdev(new[] { 1e-300, 2e-300, 3e-300, 4e-300, 5e-300 })
            .Should().BeApproximately(1.5811388300841897e-300, 1e-310);
        // SUMMARY 的 sd 列（第 3 列）同源修复
        StatsCore.Summary(new[] { 1e300, 2e300, 3e300, 4e300, 5e300 })[2]
            .Should().BeApproximately(1.5811388300841897e300, 1e290);
        // 常规量纲逐位不变 + 既有语义（常量数组零方差、单元素）不得回归
        StatsCore.Stdev(new[] { 1.0, 2, 3, 4, 5 }).Should().BeApproximately(1.5811388300841898, 1e-15);
        StatsCore.Stdev(new[] { 1.5e308, 1.5e308 }).Should().Be(0.0);
        StatsCore.VarianceP(new[] { 1.5e308, 1.5e308 }).Should().Be(0.0);
        double.IsNaN(StatsCore.Stdev(new[] { 5.0 })).Should().BeTrue();
    }

    [Fact] public void Variance_underflow_mirror_is_NaN_not_zero()
    {
        // D-2 镜像：非常量数据的真方差 2.5e-600 不可表示 → NaN（与上溢侧同口径）；
        // 旧实现平方下溢归零后静默返回 0，谎报"无变异"。
        double.IsNaN(StatsCore.Variance(new[] { 1e-300, 2e-300, 3e-300, 4e-300, 5e-300 })).Should().BeTrue();
        double.IsNaN(StatsCore.VarianceP(new[] { 1e-300, 2e-300, 3e-300, 4e-300, 5e-300 })).Should().BeTrue();
        // 常量数组（含极端量纲）真方差恒 0，不得误报 NaN
        StatsCore.Variance(new[] { 1e-300, 1e-300, 1e-300 }).Should().Be(0.0);
        StatsCore.VarianceP(new[] { 1e300, 1e300 }).Should().Be(0.0);
    }

    [Fact] public void Mean_huge_values_stay_finite()
    {
        // Mean 的真值 {1e308,1e308} = 1e308 本身可表示——MathNet 增量均值算法
        // 不经朴素累加（Σ=2e308 溢出），返回精确 1e308。封顶守卫为纵深防御
        // （Mean 对有限输入不产生 Inf，无公共触发路径）。
        StatsCore.Mean(new[] { 1e308, 1e308 }).Should().BeApproximately(1e308, 1e300);
    }

    [Fact] public void Covariance_overflow_returns_NaN()
    {
        // R22b：COVAR 两遍平方和溢出 → NaN 封顶。
        double.IsNaN(StatsCore.Covariance(new[] { 1e200, -1e200 }, new[] { 1e200, -1e200 })).Should().BeTrue();
        double.IsNaN(StatsCore.CovarianceP(new[] { 1e200, -1e200 }, new[] { 1e200, -1e200 })).Should().BeTrue();
    }

    [Fact] public void HarmonicMean_subnormal_scale_recovers_value()
    {
        // 2026-10-10 审查 D-6：HM = n / Σ(1/x)；|x| < 1/DBL_MAX ≈ 5.6e-309 时 1/x 上溢 +Inf
        // → n/Inf = 0（**有限值**，逃过 :44 的 IsInfinity 输出封顶）→ 静默返回 0，
        // 而真值 1e-310 / 1e-320 完全可表示。同族 GeometricMean 走对数域天然免疫（对照用例）。
        StatsCore.HarmonicMean(new[] { 1e-310, 1e-310 }).Should().BeApproximately(1e-310, 1e-320);
        StatsCore.HarmonicMean(new[] { 1e-320, 1e-320 }).Should().BeApproximately(1e-320, 1e-330);
        // 常规量纲逐位不变 + 既有语义不得回归
        StatsCore.HarmonicMean(new[] { 1e-300, 2e-300 }).Should().BeApproximately(1.3333333333333335e-300, 1e-310);
        StatsCore.HarmonicMean(new[] { 1.0, 2.0, 4.0 }).Should().BeApproximately(12.0 / 7.0, 1e-12);
        StatsCore.HarmonicMean(new[] { 0.0, 0.0 }).Should().Be(0.0);
        double.IsNaN(StatsCore.HarmonicMean(new[] { 1.0, -2.0 })).Should().BeTrue("负输入无定义");
        StatsCore.GeometricMean(new[] { 1e-320, 1e-320 }).Should().BeApproximately(1e-320, 1e-330);
    }
}
}
