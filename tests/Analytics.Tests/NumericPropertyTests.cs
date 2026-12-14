using System;
using System.Linq;
using ExcelFormulaLabs.Analytics;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.Analytics.Tests
{
    /// <summary>
    /// 数值 property tests：用确定性 LCG 生成量纲组合，验证不随实现路径漂移的代数不变量。
    /// </summary>
    public class NumericPropertyTests
    {
        private static uint Next(ref uint state, uint modulus)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return state % modulus;
        }

        [Fact]
        public void Product_matches_exact_power_of_two_across_wide_factor_scales()
        {
            uint state = 0xC0FFEEu;
            int accepted = 0;
            while (accepted < 200)
            {
                int n = 2 + (int)Next(ref state, 7); // 2..8 个因子
                var factors = new double[n];
                int exponentSum = 0;
                for (int i = 0; i < n; i++)
                {
                    int e = (int)Next(ref state, 2001) - 1000; // [-1000, 1000]
                    factors[i] = Math.Pow(2, e);
                    exponentSum += e;
                }
                // 单个因子均为正规数；总和落在可表示范围时，真值是精确的 2^sum。
                if (exponentSum < -900 || exponentSum > 900) continue;
                double expected = Math.Pow(2, exponentSum);
                StatsCore.Product(factors).Should().BeApproximately(expected, expected * 1e-12,
                    $"n={n}, exponentSum={exponentSum}");
                accepted++;
            }
        }

        [Fact]
        public void OLS_coefficients_and_r2_are_equivariant_to_wide_y_scale_factors()
        {
            var x = new double[,] { { 1 }, { 2 }, { 3 }, { 4 }, { 5 }, { 6 }, { 7 }, { 8 } };
            var y = new[] { 1.1, 2.2, 2.9, 4.1, 5.2, 5.8, 7.3, 8.1 };
            var baseFit = RegressionCore.FitOLS(x, y);
            var baseCoef = (double[])baseFit["coefficients"];
            var baseR2 = (double)baseFit["r_squared"];

            foreach (int exponent in new[] { -900, -400, 0, 400, 900 })
            {
                double scale = Math.Pow(2, exponent);
                var scaledY = y.Select(v => v * scale).ToArray();
                var fit = RegressionCore.FitOLS(x, scaledY);
                var coef = (double[])fit["coefficients"];
                coef.Should().HaveCount(baseCoef.Length);
                for (int j = 0; j < coef.Length; j++)
                {
                    (coef[j] / scale).Should().BeApproximately(baseCoef[j],
                        Math.Abs(baseCoef[j]) * 1e-10 + 1e-15, $"exponent {exponent}, coefficient {j}");
                }
                ((double)fit["r_squared"]).Should().BeApproximately(baseR2, 1e-12,
                    $"exponent {exponent}");
            }
        }
    }
}
