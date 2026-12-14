using System;
using ExcelFormulaLabs.Analytics;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.Analytics.Tests
{
    public class RegressionCoreTests
    {
        // addIntercept=true (default) prepends a 1-column → design = [1, X]
        private static readonly double[,] X = {{1},{2},{3}};
        private static readonly double[] y = {5,8,11};
        [Fact] public void FitOLS_keys() => RegressionCore.FitOLS(X,y).Should().ContainKeys("coefficients","sse","r_squared","t_stats","p_values");
        [Fact] public void FitOLS_r2() => ((double)RegressionCore.FitOLS(X,y)["r_squared"]).Should().BeApproximately(1.0,1e-10);
        [Fact] public void FitOLS_coef() { var c=(double[])RegressionCore.FitOLS(X,y)["coefficients"]; c[0].Should().BeApproximately(2.0,1e-8); c[1].Should().BeApproximately(3.0,1e-8); }
        [Fact] public void FitOLS_perfect_fit_tstats_finite_or_NaN()
        {
            // Perfect fit → sse=0 → se=0; t_stats must never leak Infinity (L4 sentinel).
            var t = (double[])RegressionCore.FitOLS(X, y)["t_stats"];
            foreach (var v in t) double.IsInfinity(v).Should().BeFalse();
        }

        // negative lambda must be rejected (documented as >= 0);
        // otherwise it would silently produce a non-positive-definite ridge matrix.
        [Fact] public void FitRidge_negative_lambda_throws()
        {
            var act = () => RegressionCore.FitRidge(X, y, -1000.0);
            act.Should().Throw<ArgumentException>().WithMessage("*lambda*");
        }
        // Ridge y/X 维度校验：显式 ArgumentException 替代 MathNet 裸异常。
        [Fact] public void FitRidge_y_length_mismatch_throws()
        {
            var act = () => RegressionCore.FitRidge(X, new[] { 1.0, 2.0 });
            act.Should().Throw<ArgumentException>().WithMessage("*must equal*");
        }
        [Fact] public void FitRidge_keys() => RegressionCore.FitRidge(X,y,0.1).Should().ContainKeys("coefficients","sse","r_squared","lambda");
        [Fact] public void AnovaOneWay_keys() => RegressionCore.AnovaOneWay(new[]{new[]{5.0,6,7},new[]{8.0,9,10}}).Should().ContainKeys("ss_between","f_stat","p_value");
        [Fact] public void FactorImportance() { var r=RegressionCore.FactorImportance(new double[,]{{1},{2},{3}},y); r.Length.Should().Be(1); }
        [Fact] public void FitWLS_equal_weights() { var o=RegressionCore.FitOLS(X,y); var w=RegressionCore.FitWLS(X,y,new[]{1.0,1,1}); var oc=(double[])o["coefficients"]; var wc=(double[])w["coefficients"]; oc[0].Should().BeApproximately(wc[0],1e-10); oc[1].Should().BeApproximately(wc[1],1e-10); }
        // WLS with unequal weights: verify keys exist and coefficients are finite
        [Fact] public void FitWLS_unequal_weights() { var w=RegressionCore.FitWLS(X,y,new[]{1.0,5,1}); w.Should().ContainKeys("coefficients","sse","r_squared"); var c=(double[])w["coefficients"]; c[0].Should().NotBe(double.NaN); c[1].Should().NotBe(double.NaN); }
        // WLS residuals must be on the ORIGINAL scale (comparable to input y), not the weighted scale.
        // Verify: fitted_values + residuals = original y (element-wise).
        [Fact] public void FitWLS_residuals_on_original_scale()
        {
            var Xwls = new double[,] { { 1 }, { 2 }, { 3 }, { 4 }, { 5 } };
            var ywls = new double[] { 2.1, 3.8, 5.2, 7.1, 8.9 };
            var wwls = new double[] { 1.0, 2.0, 1.0, 0.5, 3.0 };
            var r = RegressionCore.FitWLS(Xwls, ywls, wwls);
            var fitted = (double[])r["fitted_values"];
            var resid = (double[])r["residuals"];
            // y = fitted + residual (element-wise, on original scale)
            for (int i = 0; i < ywls.Length; i++)
                (fitted[i] + resid[i]).Should().BeApproximately(ywls[i], 1e-10);
        }
        // FactorImportance returns |t-stat| sorted indices; test with 2 meaningful features
        private static readonly double[,] Xf = {{1,3},{2,1},{3,4},{4,1},{5,6}};
        private static readonly double[] yf = {4,5,10,11,16};
        [Fact] public void FactorImportance_ranking() { var r=RegressionCore.FactorImportance(Xf,yf); r.Length.Should().Be(2); r.Should().OnlyHaveUniqueItems(); }
        // Python statsmodels cross-validation: X=[1..10], y≈2x
        private static readonly double[,] Xcv = {{1},{2},{3},{4},{5},{6},{7},{8},{9},{10}};
        private static readonly double[] ycv = {2.1,3.8,5.2,7.1,8.9,10.8,13.1,14.9,16.8,18.9};
        [Fact] public void OLS_crossval_coef() { var c=(double[])RegressionCore.FitOLS(Xcv,ycv)["coefficients"]; c[0].Should().BeApproximately(-0.193333333333334,1e-8); c[1].Should().BeApproximately(1.882424242424243,1e-8); }
        [Fact] public void OLS_crossval_r2() => ((double)RegressionCore.FitOLS(Xcv,ycv)["r_squared"]).Should().BeApproximately(0.997871700442665,1e-10);
        [Fact] public void OLS_crossval_sse() => ((double)RegressionCore.FitOLS(Xcv,ycv)["sse"]).Should().BeApproximately(0.62351515151515,1e-10);
        [Fact] public void OLS_crossval_se() { var se=(double[])RegressionCore.FitOLS(Xcv,ycv)["standard_errors"]; se[0].Should().BeApproximately(0.190713704729673,1e-8); se[1].Should().BeApproximately(0.030736296565105,1e-8); }
        [Fact] public void OLS_crossval_tstat() { var t=(double[])RegressionCore.FitOLS(Xcv,ycv)["t_stats"]; t[0].Should().BeApproximately(-1.013735922163402,1e-6); t[1].Should().BeApproximately(61.244341472204,1e-6); }
        [Fact] public void OLS_crossval_pval() { var p=(double[])RegressionCore.FitOLS(Xcv,ycv)["p_values"]; p[0].Should().BeApproximately(0.340383606094307,1e-6); p[1].Should().BeApproximately(5.6151214e-12,1e-4); }
        // ANOVA cross-validation with scipy.stats.f_oneway
        [Fact] public void ANOVA_crossval() { var a=RegressionCore.AnovaOneWay(new[]{new[]{5.0,6,7,8},new[]{7.0,8,9,10},new[]{9.0,10,11,12}}); ((double)a["f_stat"]).Should().BeApproximately(9.6,1e-8); ((double)a["p_value"]).Should().BeApproximately(0.00586098088586,1e-8); }

        // =====================================================================
        // CROSS-VALIDATION: WLS & Ridge vs Python statsmodels/sklearn
        // =====================================================================
        // statsmodels.WLS（加权尺度）: coef=[0.34075, 1.70377], ssr=0.078415094339623
        // r2=0.998473285807803（SSE/R² 按加权尺度计算）。
        private static readonly double[,] Xwls = {{1},{2},{3},{4},{5}};
        private static readonly double[] ywls_cv = {2.1,3.8,5.2,7.1,8.9};
        private static readonly double[] wwls_cv = {1.0,2.0,1.0,0.5,3.0};
        [Fact] public void CrossVal_WLS_Py_coef() { var c=(double[])RegressionCore.FitWLS(Xwls,ywls_cv,wwls_cv)["coefficients"]; c[0].Should().BeApproximately(0.340754716981135,1e-8); c[1].Should().BeApproximately(1.703773584905660,1e-8); }
        [Fact] public void CrossVal_WLS_Py_sse() => ((double)RegressionCore.FitWLS(Xwls,ywls_cv,wwls_cv)["sse"]).Should().BeApproximately(0.078415094339623,1e-10);
        [Fact] public void CrossVal_WLS_Py_r2() => ((double)RegressionCore.FitWLS(Xwls,ywls_cv,wwls_cv)["r_squared"]).Should().BeApproximately(0.998473285807803,1e-10);
        // sklearn.linear_model.Ridge(alpha=1.0) 参考实现下逐位吻合的闭式解金值（下方断言值）。
        private static readonly double[,] Xridge = {{1},{2},{3},{4},{5},{6},{7},{8},{9},{10}};
        private static readonly double[] yridge = {2.1,3.8,5.2,7.1,8.9,10.8,13.1,14.9,16.8,18.9};
        [Fact] public void CrossVal_Ridge_sklearn_coef() { var c=(double[])RegressionCore.FitRidge(Xridge,yridge,1.0)["coefficients"]; c[0].Should().BeApproximately(-0.069341317365270,1e-8); c[1].Should().BeApproximately(1.859880239520958,1e-8); }

        // =====================================================================
        // EDGE CASE & INPUT VALIDATION TESTS
        // =====================================================================

        [Fact] public void FitWLS_negative_weight_throws()
        {
            // Guard rejects negative/NaN weights
            var act = () => RegressionCore.FitWLS(X, y, new[] { 1.0, -0.5, 2.0 });
            act.Should().Throw<ArgumentException>().WithMessage("*invalid*");
        }

        [Fact] public void FitWLS_nan_weight_throws()
        {
            var act = () => RegressionCore.FitWLS(X, y, new[] { 1.0, double.NaN, 2.0 });
            act.Should().Throw<ArgumentException>().WithMessage("*invalid*");
        }

        [Fact] public void FitRidge_lambda_zero_approximates_OLS()
        {
            // Ridge with λ=0 should give coefficients very close to OLS
            var ridge = RegressionCore.FitRidge(Xcv, ycv, 0.0);
            var ols = RegressionCore.FitOLS(Xcv, ycv);
            var rc = (double[])ridge["coefficients"];
            var oc = (double[])ols["coefficients"];
            rc[0].Should().BeApproximately(oc[0], 1e-8);
            rc[1].Should().BeApproximately(oc[1], 1e-8);
        }

        [Fact] public void FitRidge_large_lambda_shrinks_coefficients()
        {
            // Large λ shrinks slope coefficients toward zero; intercept at [0] is not penalised.
            var ridge = RegressionCore.FitRidge(Xcv, ycv, 1e6);
            var coef = (double[])ridge["coefficients"];
            // Slope (non-intercept) should be near zero (heavily penalized)
            Math.Abs(coef[1]).Should().BeLessThan(0.01);
        }

        [Fact] public void AnovaOneWay_single_group()
        {
            // Single group → df_between=0 → throws
            var act = () => RegressionCore.AnovaOneWay(new[] { new[] { 1.0, 2, 3, 4 } });
            act.Should().Throw<ArgumentException>().WithMessage("*at least 2 groups*");
        }


        // 2026-10-10 审查 D-4 修正：旧断言要求极端量纲 y 抛 "numerically unstable"。
        // 但回归对 y 的公共正缩放**完全等变**——{1e200,1e200,2e200} 的 TSS=6.67e399 本身虽
        // 不可表示，归一化到单位尺度后各中间量全部有限，真解完全可表示：
        // 独立参考（Python fractions 精确有理数解）slope=5e199、intercept=1e200/3、r²=3/4。
        // 旧行为属"拒绝可表示的合法输入"，与 StatsCore 的 maxAbs 回退口径分裂，故改为断言结果。
        [Fact] public void FitOLS_extreme_y_normalized_instead_of_rejected()
        {
            var extX = new double[3, 1] { { 1.0 }, { 2.0 }, { 3.0 } };
            var extY = new double[] { 1e200, 1e200, 2e200 };
            var r = RegressionCore.FitOLS(extX, extY);
            var beta = (double[])r["coefficients"];
            beta[0].Should().BeApproximately(1e200 / 3.0, 1e189);
            beta[1].Should().BeApproximately(5e199, 1e189);
            ((double)r["r_squared"]).Should().BeApproximately(0.75, 1e-12);
        }

        // 非有限输入仍须显式拒绝——归一化路径不得吞掉 NumericGuard / tss 守卫的拒绝语义。
        [Fact] public void FitOLS_non_finite_y_still_rejected()
        {
            var extX = new double[3, 1] { { 1.0 }, { 2.0 }, { 3.0 } };
            var act = () => RegressionCore.FitOLS(extX, new[] { 1.0, double.PositiveInfinity, 2.0 });
            act.Should().Throw<ArgumentException>();
        }
        [Fact] public void FitOLS_constant_y_throws()
        {
            // tss=0 → constant response → R² undefined
            var constY = new double[] { 5, 5, 5 };
            var act = () => RegressionCore.FitOLS(X, constY);
            act.Should().Throw<ArgumentException>().WithMessage("*constant*");
        }
        // 常量 y≈1e308 时 Sum()/n 溢出 +Inf → tss 含 NaN → 误报 "unstable"；
        // 增量均值下 dev 精确为 0 → 正确报 "constant"。
        [Fact] public void FitOLS_constant_huge_y_reports_constant_not_unstable()
        {
            var hugeX = new double[3, 1] { { 1.0 }, { 2.0 }, { 3.0 } };
            var hugeConstY = new double[] { 1e308, 1e308, 1e308 };
            var act = () => RegressionCore.FitOLS(hugeX, hugeConstY);
            act.Should().Throw<ArgumentException>().WithMessage("*constant*");
        }

        [Fact] public void FitOLS_saturated_throws()
        {
            // n=p → df=0 → SE undefined
            var satX = new double[,] { { 1, 2 }, { 3, 4 } };
            var satY = new double[] { 5, 6 };
            var act = () => RegressionCore.FitOLS(satX, satY);
            act.Should().Throw<ArgumentException>().WithMessage("*degrees of freedom*");
        }

        [Fact] public void AnovaOneWay_single_obs_per_group_throws()
        {
            // dfW=0 when each group has exactly 1 observation
            var act = () => RegressionCore.AnovaOneWay(new[] { new[] { 1.0 }, new[] { 2.0 } });
            act.Should().Throw<ArgumentException>().WithMessage("*observations per group*");
        }

        [Fact] public void FitRidge_constant_y_throws()
        {
            // tss=0 → constant response
            var constY = new double[] { 5, 5, 5 };
            var act = () => RegressionCore.FitRidge(X, constY, 0.1);
            act.Should().Throw<ArgumentException>().WithMessage("*constant*");
        }

        [Fact] public void FactorImportance_single_observation_throws()
        {
            // n=1 → sd undefined → can't standardize
            var singleX = new double[,] { { 1, 5 } };
            var singleY = new double[] { 7 };
            var act = () => RegressionCore.FactorImportance(singleX, singleY);
            act.Should().Throw<ArgumentException>().WithMessage("*at least 2 observations*");
        }

        [Fact] public void FactorImportance_constant_column()
        {
            // Column 0 = constant (all 5s), column 1 varies — ranking should handle constant col
            var constX = new double[,] { { 5, 1 }, { 5, 2 }, { 5, 3 }, { 5, 4 }, { 5, 6 } };
            var r = RegressionCore.FactorImportance(constX, yf);
            r.Length.Should().Be(2);
            r.Should().OnlyHaveUniqueItems();
        }

        // ═══════════════════ NaN/Inf guard tests (防错原则1) ═══════════════════

        private static readonly double[,] NaNX = { { double.NaN, 1 }, { 1, 2 }, { 1, 3 } };
        private static readonly double[,] InfX = { { double.PositiveInfinity, 1 }, { 1, 2 }, { 1, 3 } };
        private static readonly double[] NaNy = { double.NaN, 2, 3 };
        private static readonly double[] Infy = { double.PositiveInfinity, 2, 3 };

        [Fact] public void FitOLS_NaN_X_throws() { var a = () => RegressionCore.FitOLS(NaNX, y); a.Should().Throw<ArgumentException>().WithMessage("*NaN*"); }
        [Fact] public void FitOLS_Inf_X_throws() { var a = () => RegressionCore.FitOLS(InfX, y); a.Should().Throw<ArgumentException>().WithMessage("*Infinity*"); }
        [Fact] public void FitOLS_NaN_y_throws() { var a = () => RegressionCore.FitOLS(X, NaNy); a.Should().Throw<ArgumentException>().WithMessage("*NaN*"); }
        [Fact] public void FitWLS_NaN_X_throws() { var a = () => RegressionCore.FitWLS(NaNX, y, new[] { 1.0, 1, 1 }); a.Should().Throw<ArgumentException>().WithMessage("*NaN*"); }
        [Fact] public void FitWLS_Infinity_weight_throws() { var a = () => RegressionCore.FitWLS(X, y, new[] { 1.0, double.PositiveInfinity, 1 }); a.Should().Throw<ArgumentException>().WithMessage("*invalid*"); }
        [Fact] public void FitRidge_NaN_X_throws() { var a = () => RegressionCore.FitRidge(NaNX, y); a.Should().Throw<ArgumentException>().WithMessage("*NaN*"); }
        [Fact] public void FitRidge_NaN_lambda_throws() { var a = () => RegressionCore.FitRidge(X, y, double.NaN); a.Should().Throw<ArgumentException>().WithMessage("*Lambda*"); }
        [Fact] public void FitRidge_Infinity_lambda_throws() { var a = () => RegressionCore.FitRidge(X, y, double.PositiveInfinity); a.Should().Throw<ArgumentException>().WithMessage("*Lambda*"); }
        [Fact] public void AnovaOneWay_NaN_group_throws() { var a = () => RegressionCore.AnovaOneWay(new[] { new[] { double.NaN, 2.0, 3.0 }, new[] { 4.0, 5.0 } }); a.Should().Throw<ArgumentException>().WithMessage("*NaN*"); }
        [Fact] public void AnovaOneWay_Inf_group_throws() { var a = () => RegressionCore.AnovaOneWay(new[] { new[] { 1.0, double.PositiveInfinity }, new[] { 4.0, 5.0 } }); a.Should().Throw<ArgumentException>().WithMessage("*Infinity*"); }
        [Fact] public void FactorImportance_NaN_X_throws() { var a = () => RegressionCore.FactorImportance(NaNX, y); a.Should().Throw<ArgumentException>().WithMessage("*NaN*"); }
        [Fact] public void FactorImportance_NaN_y_throws() { var a = () => RegressionCore.FactorImportance(X, NaNy); a.Should().Throw<ArgumentException>().WithMessage("*NaN*"); }

        // ═══════════════ Near-singular guard tests (防错原则1: NaN/Inf diagonal) ═══════════════

        [Fact] public void FitOLS_near_singular_XtX_guard_throws()
        {
            // Highly collinear columns (correlation ≈ 1.0) → XtX nearly singular
            // → LU decomposition in Inverse() produces NaN/Inf for ill-conditioned matrices
            // → NaN/Inf diagonal guard throws "near-singular"
            // Use p=3 with columns 2&3 near-identical at ~1e-13 epsilon;
            // condition number ≈ 1e26 exhausts double precision in Inverse().
            var singX = new double[,] {
                { 1.0, 1.0000000000001 },
                { 2.0, 2.0000000000002 },
                { 3.0, 3.0000000000003 },
                { 4.0, 4.0000000000004 },
                { 5.0, 5.0000000000005 }
            };
            var singY = new double[] { 2.1, 3.8, 5.2, 7.1, 8.9 };
            var a = () => RegressionCore.FitOLS(singX, singY);
            a.Should().Throw<ArgumentException>().WithMessage("*near-singular*");
        }
        [Fact]
        public void FitWLS_all_zero_weights_throws()
        {
            // 全零权重须显式报"权重全零"，而非误报 constant y。
            var a = () => RegressionCore.FitWLS(X, y, new[] { 0.0, 0.0, 0.0 });
            a.Should().Throw<ArgumentException>().WithMessage("*all weights are zero*");
        }

        // 1e308 级列求和溢出不得误判为常量并排最后。
        [Fact]
        public void FactorImportance_huge_scale_column_not_treated_as_constant()
        {
            var Xbig = new double[,] { { 1e308, 1 }, { 1.5e308, 2 }, { 1.2e308, 3 } };
            var yBig = new[] { 1e308, 1.5e308, 1.2e308 }; // y 与 col0 完全线性
            var ranking = RegressionCore.FactorImportance(Xbig, yBig);
            ranking[0].Should().Be(0, "col0 与 y 完全线性，必须排第一而非被当常量列");
        }

        [Fact] public void AnovaOneWay_zero_within_variance()
        {
            // Groups with zero within-group variance → now throws (defense-in-depth guard
            // prevents silent NaN/Infinity from 0/0 division).
            var act = () => RegressionCore.AnovaOneWay(new[] { new[] { 5.0, 5, 5 }, new[] { 10.0, 10, 10 } });
            act.Should().Throw<ArgumentException>().WithMessage("*within-group sum of squares*");
        }

        // 有限极大值输入（1e200 量级）：平方和会溢出，但 ANOVA 的 F/p 对公共正缩放不变，
        // 故正确行为是**算出正确的 F**并把不可表示的 SS/MS 列按模块约定 NaN 封顶（P1-3）。
        // 旧实现直接抛 "non-finite"（把合法的有限输入当非法，且与库内 StatsCore 的
        // 缩放回退口径分裂）。参考值：scipy.stats.f_oneway([1,2],[3,4]) → F=8.0, p=0.10557280900008413
        [Fact] public void AnovaOneWay_extreme_scale_keepsF_andCapsSs()
        {
            var r = RegressionCore.AnovaOneWay(new[] { new[] { 1e200, 2e200 }, new[] { 3e200, 4e200 } });
            ((double)r["f_stat"]).Should().BeApproximately(8.0, 1e-12);
            ((double)r["p_value"]).Should().BeApproximately(0.10557280900008413, 1e-12);
            double.IsNaN((double)r["ss_within"]).Should().BeTrue("真值 1e400 不可表示 → NaN 封顶");
            double.IsNaN((double)r["ss_between"]).Should().BeTrue("真值 4e400 不可表示 → NaN 封顶");
            var means = (double[])r["group_means"];
            means[0].Should().BeApproximately(1.5e200, 1e186);
            means[1].Should().BeApproximately(3.5e200, 1e186);
        }

        // 有限极小值输入（次正规量纲）：预归一 `invC = 1/max|x|` 自身溢出 +Inf（1e-310 的倒数为
        // +Inf），缩放域内全是 ±Inf/NaN → 平方和非有限 → 抛错。行为本身正确（显式拒绝而非
        // 返回错值），但旧文案只说"输入过大"，对**最小**量纲是误导（P3-3）。
        // 本测试硬编码该行为与文案：既钉住"仍抛 ArgumentException"，也钉住新文案同时给出两个方向。
        [Fact] public void AnovaOneWay_subnormal_scale_throws_scale_neutral_message()
        {
            // 自证前提：1e-310 是次正规数，且其倒数溢出（这是夹具成立的根据，非实现回读）
            (Math.Abs(1e-310) < 2.2250738585072014e-308).Should().BeTrue("1e-310 必须是次正规数");
            double.IsInfinity(1.0 / 1e-310).Should().BeTrue("1/1e-310 必须溢出为 +Inf");

            var act = () => RegressionCore.AnovaOneWay(new[]
            {
                new[] { 1e-310, 2e-310, 3e-310 },
                new[] { 5e-310, 6e-310, 7e-310 },
            });
            act.Should().Throw<ArgumentException>()
                .WithMessage("*ANOVA failed: sums of squares are non-finite*")
                .WithMessage("*too large in magnitude*")   // 过大方向仍如实提及
                .WithMessage("*subnormal*");               // 过小/次正规方向必须提及（旧文案缺失）
        }

        // 同一夹具放大到正规区（1e-300）即不再触发预归一溢出：F 对公共尺度不变，
        // 期望值手算：组均值 2/6、总均值 4（n=6）→ ssB=24、ssW=4、df 1/4 → F=msB/msW=24。
        [Fact] public void AnovaOneWay_normal_small_scale_keeps_f_scale_invariant()
        {
            var small = RegressionCore.AnovaOneWay(new[]
            {
                new[] { 1e-300, 2e-300, 3e-300 },
                new[] { 5e-300, 6e-300, 7e-300 },
            });
            ((double)small["f_stat"]).Should().BeApproximately(24.0, 1e-9);

            var unit = RegressionCore.AnovaOneWay(new[] { new[] { 1.0, 2, 3 }, new[] { 5.0, 6, 7 } });
            ((double)unit["f_stat"]).Should().BeApproximately(24.0, 1e-9);
        }

        // =====================================================================
        // CROSS-VALIDATION: WLS & RIDGE (Python statsmodels/sklearn reference)
        //
        // OLS and ANOVA cross-validation exists above.
        // These add WLS and Ridge verification using the same Xcv/ycv dataset.
        // =====================================================================

        private static readonly double[] Wcv = { 1, 2, 1, 2, 1, 2, 1, 2, 1, 2 };

        // WLS coefficients computed analytically:
        //   XᵀWX = [[Σw, Σwx], [Σwx, Σwx²]] = [[15, 85], [85, 605]]
        //   XᵀWy = [157.1, 1123.1]
        //   det = 15·605 - 85² = 1850
        //   β₀ = (605·157.1 - 85·1123.1) / 1850 ≈ -0.225946
        //   β₁ = (15·1123.1 - 85·157.1) / 1850 ≈ 1.888108
        [Fact] public void CrossVal_WLS_coef()
        {
            var r = RegressionCore.FitWLS(Xcv, ycv, Wcv);
            var c = (double[])r["coefficients"];
            c[0].Should().BeApproximately(-0.225945945945946, 1e-6);
            c[1].Should().BeApproximately(1.888108108108108, 1e-6);
        }
        // WLS with alternativing weights on near-linear data: R² ≈ 0.998
        [Fact] public void CrossVal_WLS_r2()
        {
            var r = RegressionCore.FitWLS(Xcv, ycv, Wcv);
            ((double)r["r_squared"]).Should().BeGreaterThan(0.99);
        }

        // Ridge λ=0.5: coefficients should be close to OLS (~[-0.193, 1.882])
        [Fact] public void CrossVal_Ridge_coef()
        {
            var r = RegressionCore.FitRidge(Xcv, ycv, 0.5);
            var c = (double[])r["coefficients"];
            c[0].Should().BeApproximately(-0.19, 0.1);
            c[1].Should().BeApproximately(1.88, 0.1);
        }
        // Ridge with small λ on near-linear data: R² ≈ 0.997
        [Fact] public void CrossVal_Ridge_r2()
        {
            var r = RegressionCore.FitRidge(Xcv, ycv, 0.5);
            ((double)r["r_squared"]).Should().BeGreaterThan(0.99);
        }

    [Fact] public void FitOLS_Hilbert_nGtP_coefficients_accurate()
    {
        // Hilbert 10×8（cond≈1.6e13）：正规方程（X'X 条件数平方）下系数误差 ~1e2+ 且报表
        // r²≈1 看似完美（静默错误）；QR 求解后误差 ~1e-3 量级。
        const int n = 10, p = 8;
        var X = new double[n, p];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < p; j++) X[i, j] = 1.0 / (i + j + 1);
        var y = new double[n];
        for (int i = 0; i < n; i++) { double s = 0; for (int j = 0; j < p; j++) s += X[i, j]; y[i] = s; }
        var r = RegressionCore.FitOLS(X, y, addIntercept: false);
        var beta = (double[])r["coefficients"];
        double err = 0; for (int j = 0; j < beta.Length; j++) err = Math.Max(err, Math.Abs(beta[j] - 1.0));
        err.Should().BeLessThan(0.05);
        ((double)r["r_squared"]).Should().BeApproximately(1.0, 1e-9);
    }
    [Fact]
    public void FitOLS_n_equals_p_throws_df_guard()
    {
        // Hilbert 8×8（n=p）→ df=0，必须显式抛 "Need n > p"（而非静默返回错误系数）。
        const int n = 8, p = 8;
        var X = new double[n, p];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < p; j++) X[i, j] = 1.0 / (i + j + 1);
        var y = new double[n];
        for (int i = 0; i < n; i++) { double s = 0; for (int j = 0; j < p; j++) s += X[i, j]; y[i] = s; }
        new Action(() => RegressionCore.FitOLS(X, y, addIntercept: false))
            .Should().Throw<ArgumentException>().WithMessage("*Need n > p*");
    }

    // ── 共线漏检 / 条件数 / 大 λ 三守卫 ──
    private static readonly double[,] CollinearX = { { 1, 2 }, { 2, 4 }, { 3, 6 }, { 4, 8 }, { 5, 10 } };
    private static readonly double[] CollinearY = { 1, 2, 3, 4, 5 };

    [Fact]
    public void FitOLS_exact_collinear_with_intercept_throws()
    {
        // 修复前 Rdiag 尾项 -8.88e-16 > 旧阈值 7.02e-16（仅高 27%）→ 返回 β=[1.59e-15,0.5,0.25]、
        // r²=1、SE/t/p 有限垃圾。补 max(n,p) 因子后必须显式 near-singular。
        var act = () => RegressionCore.FitOLS(CollinearX, CollinearY);
        act.Should().Throw<ArgumentException>().WithMessage("*near-singular*");
    }

    [Fact]
    public void FitWLS_exact_collinear_with_intercept_throws()
    {
        var w = new[] { 1.0, 2, 1, 2, 1 };
        var act = () => RegressionCore.FitWLS(CollinearX, CollinearY, w);
        act.Should().Throw<ArgumentException>().WithMessage("*near-singular*");
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1e-300)]
    public void FitRidge_exact_collinear_tiny_lambda_throws(double lambda)
    {
        var act = () => RegressionCore.FitRidge(CollinearX, CollinearY, lambda);
        act.Should().Throw<ArgumentException>()
            .Which.Message.Should().Match(m => m.Contains("near-singular") || m.Contains("rank-deficient"));
    }

    [Fact]
    public void FitOLS_exact_collinear_no_intercept_still_throws()
    {
        // addIntercept:false 在修复前即正确抛错——冻结此契约，防止修复引入回归。
        var act = () => RegressionCore.FitOLS(CollinearX, CollinearY, addIntercept: false);
        act.Should().Throw<ArgumentException>().WithMessage("*near-singular*");
    }

    [Fact]
    public void FitOLS_hilbert16_condition_guard_throws()
    {
        // Hilbert 16×14（numpy cond≈1.89e17，rank=12<14）：修复前 β 最大误差 8.8 而 r²=1.000000。
        // 条件数/对角守卫必须显式拒绝，不得静默返回错误系数。
        const int n = 16, p = 14;
        var X = new double[n, p];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < p; j++) X[i, j] = 1.0 / (i + j + 1);
        var y = new double[n];
        for (int i = 0; i < n; i++) { double s = 0; for (int j = 0; j < p; j++) s += X[i, j]; y[i] = s; }
        var act = () => RegressionCore.FitOLS(X, y, addIntercept: false);
        act.Should().Throw<ArgumentException>()
            .Which.Message.Should().Match(m => m.Contains("near-singular") || m.Contains("ill-conditioned"));
    }

    [Theory]
    [InlineData(1e31)]
    [InlineData(1e32)]
    [InlineData(1e64)]
    [InlineData(1e100)]
    [InlineData(1e300)]
    public void FitRidge_large_lambda_is_accepted(double lambda)
    {
        // 修复前 λ≳6.1e31 被反向误拒（"λ 太小"，阈值被增广 √λ 行污染）。
        var r = RegressionCore.FitRidge(Xcv, ycv, lambda);
        foreach (double c in (double[])r["coefficients"])
            double.IsNaN(c).Should().BeFalse();
    }

    // ── TSS 绝对阈值误判小量纲 y ──
    [Fact] public void FitOLS_small_scale_y_not_constant()
    {
        // 原 Math.Abs(tss) < 1e-15 把 y={1e-9,2e-9,3e-9}（tss=2e-18）误判为常量响应抛错。
        // t 检验等已改精确零判据，回归三处 TSS 守卫同样必须精确零（tss==0）。
        var X = new double[,] { { 1.0 }, { 2.0 }, { 3.0 } };
        var y = new[] { 1e-9, 2e-9, 3e-9 };
        var r = RegressionCore.FitOLS(X, y, addIntercept: true);
        double r2 = (double)r["r_squared"];
        r2.Should().BeApproximately(1.0, 1e-6);   // 线性关系 r²≈1
    }

    [Fact] public void FitRidge_small_scale_y_not_constant()
    {
        var X = new double[,] { { 1.0 }, { 2.0 }, { 3.0 } };
        var y = new[] { 1e-9, 2e-9, 3e-9 };
        var r = RegressionCore.FitRidge(X, y, 0.1);
        ((double)r["r_squared"]).Should().BeGreaterThan(0.9);
    }

    [Fact] public void FitWLS_small_scale_y_not_constant()
    {
        var X = new double[,] { { 1.0 }, { 2.0 }, { 3.0 } };
        var y = new[] { 1e-9, 2e-9, 3e-9 };
        var r = RegressionCore.FitWLS(X, y, new[] { 1.0, 1.0, 1.0 }, true);
        ((double)r["r_squared"]).Should().BeApproximately(1.0, 1e-6);
    }

    // ── Ridge 增广 Thin QR ──
    // 近共线设计 cond(X)=8.8e6：正规方程 cond(X'X)=8.2e13 下系数相对误差 ~2e-3
    // （结果全部有限，NaN/Inf 守卫无法察觉 = 静默错误结果）；Thin QR 后误差 < 1e-9。
    // 期望系数由 Python lstsq 硬编码（λ=0 时 Ridge == OLS，两路都精确解）。
    [Fact] public void FitRidge_lambda0_on_ill_conditioned_matches_exact()
    {
        int n = 24;
        var x = new double[n];
        for (int i = 0; i < n; i++) x[i] = -1.0 + 2.0 * i / (n - 1); // linspace(-1,1,24)
        var X = new double[n, 3];
        var y = new double[n];
        for (int i = 0; i < n; i++)
        {
            X[i, 0] = x[i];
            X[i, 1] = x[i] + 1e-6 * x[i] * x[i];
            X[i, 2] = x[i] - 1e-6 * x[i] * x[i] * x[i];
            y[i] = 1.5 - 2.0 * x[i] + 0.8 * X[i, 1] + 1.2 * X[i, 2];
        }
        var c = (double[])RegressionCore.FitRidge(X, y, 0.0)["coefficients"];
        c[0].Should().BeApproximately(1.5, 1e-6);
        c[1].Should().BeApproximately(-2.0, 1e-6);
        c[2].Should().BeApproximately(0.8, 1e-6);
        c[3].Should().BeApproximately(1.2, 1e-6);
    }

    [Fact] public void FitRidge_lambda_near_zero_on_singular_X_throws_explicit_error()
    {
        // 完全共线列 + λ≈0（λ=0 合法）：旧实现 ridge.Solve 返回有限垃圾系数（静默），
        // 新实现 R 对角守卫显式报错（提示增大 λ），而非返回错误数字。
        var X = new double[,] { { 1.0, 1.0 }, { 2.0, 2.0 }, { 3.0, 3.0 }, { 4.0, 4.0 } };
        var act = () => RegressionCore.FitRidge(X, new[] { 2.0, 4.0, 6.0, 8.0 }, 1e-300);
        act.Should().Throw<ArgumentException>().WithMessage("*near-singular*");
    }

    [Fact] public void FitRidge_singular_X_with_enough_lambda_succeeds()
    {
        // 完全共线列但 λ 足够（增广矩阵满秩）→ 正常返回有限系数（不误伤 Ridge 用武之地）。
        var X = new double[,] { { 1.0, 1.0 }, { 2.0, 2.0 }, { 3.0, 3.0 }, { 4.0, 4.0 } };
        var r = RegressionCore.FitRidge(X, new[] { 2.0, 4.0, 6.0, 8.0 }, 1.0);
        var c = (double[])r["coefficients"];
        foreach (var v in c)
            (double.IsNaN(v) || double.IsInfinity(v)).Should().BeFalse();
    }
}

// 2026-09-15 发版审查 R2-1/R2-4/R1-7 回归守卫。
public class RegressionMixedScaleTests
{
    [Fact]
    public void FitOLS_mixed_scale_passes()
    {
        // R2-1：n=5000, x=1e13·i/(n-1), y=1+x。numpy cond(X)=1.155e13（政策 1e14 内）。
        // 修复前全局 maxDiag 由大列决定 → 截距列 R 对角 70.7 ≤ 阈值被误判共线整表 #VALUE!。
        int n = 5000;
        var X = new double[n, 1];
        var y = new double[n];
        for (int i = 0; i < n; i++) { X[i, 0] = 1e13 * i / (n - 1.0); y[i] = 1.0 + X[i, 0]; }
        var c = (double[])RegressionCore.FitOLS(X, y)["coefficients"];
        c[1].Should().BeApproximately(1.0, 1e-3);
        ((double)RegressionCore.FitOLS(X, y)["r_squared"]).Should().BeApproximately(1.0, 1e-12);
    }

    [Fact]
    public void FitRidge_mixed_scale_passes()
    {
        // R2-1：n=100, x=1e16·i/(n-1), λ=1。修复前截距列被 dataScale=1e16 同阈误判。
        int n = 100;
        var X = new double[n, 1];
        var y = new double[n];
        for (int i = 0; i < n; i++) { X[i, 0] = 1e16 * i / (n - 1.0); y[i] = 1.0 + X[i, 0]; }
        var c = (double[])RegressionCore.FitRidge(X, y, 1.0)["coefficients"];
        c[1].Should().BeApproximately(1.0, 1e-3);
    }

    [Fact]
    public void FitRidge_extreme_lambda_still_rejected_on_singular()
    {
        // 完全共线列 + λ≈0 → 逐列判据仍须显式拒绝（防"修复放宽守卫"回归）。
        var X = new double[,] { { 1.0, 1.0 }, { 2.0, 2.0 }, { 3.0, 3.0 }, { 4.0, 4.0 } };
        var act = () => RegressionCore.FitRidge(X, new[] { 2.0, 4.0, 6.0, 8.0 }, 1e-300);
        act.Should().Throw<ArgumentException>().WithMessage("*near-singular*");
    }

    [Fact]
    public void FitWLS_weight_scale_invariant()
    {
        // R2-4：WLS 解对 w→c·w 不变。修复前 w=1e308 平方和上溢 → 假 "unstable"；
        // w=1e-300 + y~1e-100 时加权响应下溢 → 假 "constant response"。
        var X = new double[,] { { 1 }, { 2 }, { 3 }, { 4 }, { 5 } };
        var y = new double[] { 1.1, 2.0, 2.9, 4.2, 5.1 };
        var c1 = (double[])RegressionCore.FitWLS(X, y, new[] { 1.0, 1, 1, 1, 1 })["coefficients"];
        var cTiny = (double[])RegressionCore.FitWLS(X, y, new[] { 1e-300, 1e-300, 1e-300, 1e-300, 1e-300 })["coefficients"];
        var cHuge = (double[])RegressionCore.FitWLS(X, y, new[] { 1e308, 1e308, 1e308, 1e308, 1e308 })["coefficients"];
        for (int j = 0; j < c1.Length; j++)
        {
            cTiny[j].Should().BeApproximately(c1[j], Math.Abs(c1[j]) * 1e-12 + 1e-12);
            cHuge[j].Should().BeApproximately(c1[j], Math.Abs(c1[j]) * 1e-12 + 1e-12);
        }
        // y ~ 1e-100 的小量纲响应（此前 tss_w 下溢 → 误报 constant response）。
        var Xs = new double[,] { { 1 }, { 2 }, { 3 } };
        var ys = new double[] { 1e-100, 2e-100, 3e-100 };
        var cs = (double[])RegressionCore.FitWLS(Xs, ys, new[] { 1e-300, 1e-300, 1e-300 })["coefficients"];
        cs[1].Should().BeApproximately(1e-100, 1e-112);
    }

    [Fact]
    public void FactorImportance_tiny_column_not_constant()
    {
        // R1-7：1e-170 列偏差平方和下溢为 ss=0 → 修复前误判常量列排最后（[1,0]）；
        // numpy 参考 [0,1]（小列完美解释 y，|t| 最大）。
        var X = new double[,] { { 1e-170, 9 }, { 2e-170, 1 }, { 3e-170, 5 } };
        RegressionCore.FactorImportance(X, new[] { 1.0, 2, 3 }).Should().Equal(0, 1);
    }

    // ── 2026-10-10 Max level 审查修复回归守卫（D-3 ANOVA1 下溢镜像 / D-4 TSS 误报）──

    [Fact]
    public void AnovaOneWay_underflow_scale_caps_Ss_as_NaN_not_zero()
    {
        // D-3：c = max|x| < √DBL_MIN ≈ 1.5e-162 时 c² 下溢为**精确 0**，旧实现把 SS/MS
        // 静默乘成 0，与同一报表里仍正确的 F/p 自相矛盾（F=1.2 却 SS=0）。
        // 现与上溢侧同口径：真值不可表示 → NaN。
        var r = RegressionCore.AnovaOneWay(new[]
        {
            new[] { 1e-170, 2e-170, 3e-170, 4e-170 },
            new[] { 2e-170, 3e-170, 4e-170, 5e-170 },
        });
        double.IsNaN((double)r["ss_between"]).Should().BeTrue("真值 2e-340 不可表示 → NaN");
        double.IsNaN((double)r["ss_within"]).Should().BeTrue();
        double.IsNaN((double)r["ss_total"]).Should().BeTrue();
        double.IsNaN((double)r["ms_between"]).Should().BeTrue();
        // F/p 由尺度化量算出，与量纲无关，必须保持正确（与 c=1 时逐位一致）。
        var unit = RegressionCore.AnovaOneWay(new[]
        {
            new[] { 1.0, 2, 3, 4 }, new[] { 2.0, 3, 4, 5 },
        });
        ((double)r["f_stat"]).Should().BeApproximately((double)unit["f_stat"], 1e-12);
        ((double)r["p_value"]).Should().BeApproximately((double)unit["p_value"], 1e-12);
        // 相邻可信量纲仍须给出有限 SS（不得因新守卫而误封顶）。
        var mid = RegressionCore.AnovaOneWay(new[]
        {
            new[] { 1e-150, 2e-150, 3e-150, 4e-150 },
            new[] { 2e-150, 3e-150, 4e-150, 5e-150 },
        });
        double.IsNaN((double)mid["ss_within"]).Should().BeFalse();
        ((double)mid["ss_within"]).Should().BeGreaterThan(0.0);
    }

    [Fact]
    public void FitOLS_tiny_response_scale_fits_instead_of_reporting_constant()
    {
        // D-4：y ≲ 1e-162 时 Σ(y−ȳ)² 下溢为精确 0，与"真常量响应"数值上不可区分，
        // 旧实现误报 "total sum of squares is zero (constant response variable y)" 并拒绝拟合。
        // 回归对 y 的公共正缩放完全等变，故按 max|y| 归一后同一份数据本可正常拟合。
        // 真值：y = 1e-200·[1..5]、X = [1..5] → β = [0, 1e-200]、r² = 1。
        var X = new double[,] { { 1 }, { 2 }, { 3 }, { 4 }, { 5 } };
        var y = new[] { 1e-200, 2e-200, 3e-200, 4e-200, 5e-200 };
        var r = RegressionCore.FitOLS(X, y);
        var beta = (double[])r["coefficients"];
        beta[0].Should().BeApproximately(0.0, 1e-210);
        beta[1].Should().BeApproximately(1e-200, 1e-210);
        ((double)r["r_squared"]).Should().BeApproximately(1.0, 1e-12);
        // 常规量纲与中等小量纲路径不得改变（1e-100 在归一化阈值之上，仍走原路径）
        var mid = RegressionCore.FitOLS(X, new[] { 1e-100, 2e-100, 3e-100, 4e-100, 5e-100 });
        ((double[])mid["coefficients"])[1].Should().BeApproximately(1e-100, 1e-110);
    }

    [Fact]
    public void FitOLS_huge_response_scale_stays_finite_coefficients()
    {
        // D-4 上溢侧：y ≈ 1e300 时 TSS 上溢，归一化后系数/r² 仍须正确（sse 真值不可表示 → NaN）。
        var X = new double[,] { { 1 }, { 2 }, { 3 }, { 4 }, { 5 } };
        var r = RegressionCore.FitOLS(X, new[] { 1e300, 2e300, 3e300, 4e300, 5e300 });
        var beta = (double[])r["coefficients"];
        beta[1].Should().BeApproximately(1e300, 1e290);
        ((double)r["r_squared"]).Should().BeApproximately(1.0, 1e-12);
    }

    [Fact]
    public void FitWLS_tiny_and_huge_response_scale_restores_coefficients()
    {
        // 2026-12-15 复查 F-2：FitOLSCore 已做 y 归一化，但 FitWLS 随后用原始 y
        // 重算加权 TSS/SSE，导致极端 y 被误报为权重响应为常量/数值不稳定。
        var X = new double[,] { { 1 }, { 2 }, { 3 }, { 4 }, { 5 } };
        var weights = new[] { 1.0, 1, 1, 1, 1 };
        foreach (double scale in new[] { 1e-200, 1e300 })
        {
            var y = new[] { 1 * scale, 2 * scale, 3 * scale, 4 * scale, 5 * scale };
            var r = RegressionCore.FitWLS(X, y, weights);
            var beta = (double[])r["coefficients"];
            beta[0].Should().BeApproximately(0.0, Math.Abs(scale) * 1e-12);
            beta[1].Should().BeApproximately(scale, Math.Abs(scale) * 1e-10);
            ((double)r["r_squared"]).Should().BeApproximately(1.0, 1e-10);
        }
    }

    [Fact]
    public void FitRidge_tiny_and_huge_response_scale_restores_coefficients()
    {
        // 2026-12-15 复查 F-2：FitRidge 独立于 FitOLSCore，没有 y 归一化；
        // 同组 X/y/λ 在微小与巨大 y 量纲下都应得到预缩放等价的有限系数。
        var X = new double[,] { { 1 }, { 2 }, { 3 }, { 4 }, { 5 } };
        var normalR2 = (double)RegressionCore.FitRidge(X, new[] { 1.0, 2, 3, 4, 5 }, 1.0)["r_squared"];
        foreach (double scale in new[] { 1e-200, 1e300 })
        {
            var y = new[] { 1 * scale, 2 * scale, 3 * scale, 4 * scale, 5 * scale };
            var r = RegressionCore.FitRidge(X, y, 1.0);
            var beta = (double[])r["coefficients"];
            beta[0].Should().BeApproximately(3.0 / 11.0 * scale, Math.Abs(scale) * 1e-10);
            beta[1].Should().BeApproximately(10.0 / 11.0 * scale, Math.Abs(scale) * 1e-10);
            ((double)r["r_squared"]).Should().BeApproximately(normalR2, 1e-10);
        }
    }

    [Fact]
    public void FitOLS_nonperfect_tiny_response_sse_underflow_is_nan()
    {
        // 2026-12-15 复查 F-3：归一化后的 sse 回缩为 0 时不得静默报告 0；
        // 真值 1.666...e-361 无法表示，同批 VAR/ANOVA 对不可表示下溢统一封顶 NaN。
        var X = new double[,] { { 1 }, { 2 }, { 3 } };
        var r = RegressionCore.FitOLS(X, new[] { 1e-180, 2e-180, 4e-180 });
        double.IsNaN((double)r["sse"]).Should().BeTrue();
        ((double[])r["residuals"]).Should().Contain(v => v != 0.0);
    }

    // 2026-10-10 审查 D-5：R.ConditionNumber() 曾落在既有 try/catch **之外**——
    // 列量级 ≥1e160 时它内部的托管 SVD 不收敛并抛 MathNet NonConvergenceException
    // （**不是** ArgumentException），用户只拿到裸 #VALUE!，而同族其它拒绝路径都给
    // cond 实测值与修复建议。修复后必须统一为 ArgumentException。
    [Fact]
    public void FitOLS_condition_number_nonconvergence_wrapped_as_ArgumentException()
    {
        var X = new double[5, 1] { { 1e160 }, { 2e160 }, { 3e160 }, { 4e160 }, { 5e160 } };
        var y = new[] { 1.0, 2, 3, 4, 5 };
        var act = () => RegressionCore.FitOLS(X, y);
        act.Should().Throw<ArgumentException>().WithMessage("*condition number*");
    }
}
}
