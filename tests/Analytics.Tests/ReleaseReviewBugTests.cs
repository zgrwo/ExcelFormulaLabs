using System;
using ExcelFormulaLabs.Analytics;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.Analytics.Tests
{
    /// <summary>
    /// Release-preparation review regressions (2026-12-15). One test per audited
    /// contract violation, with the expected behavior written before the fix.
    /// </summary>
    public class ReleaseReviewBugTests
    {
        [Fact]
        public void Rank_explicit_tolerance_is_compared_in_original_matrix_scale()
        {
            var m = new double[,] { { 1000.0, 0.0 }, { 0.0, 1.0 } };
            LinalgCore.Rank(m, 2).Should().Be(1); // singular values 1000 and 1; only 1000 > 2
            LinalgCore.Rank(m).Should().Be(2);    // default relative tolerance unchanged
        }

        [Fact]
        public void Solve_subnormal_scale_matrix_returns_representable_solution()
        {
            var a = new double[,] { { 1e-320, 0.0 }, { 0.0, 1e-320 } };
            var x = LinalgCore.Solve(a, new[] { 1e-320, 1e-320 });
            x[0].Should().BeApproximately(1.0, 1e-12);
            x[1].Should().BeApproximately(1.0, 1e-12);
        }

        [Fact]
        public void CovarianceP_underflow_is_nan_not_silent_zero()
        {
            var a = new[] { 1e-200, 2e-200 };
            StatsCore.CovarianceP(a, a).Should().Be(double.NaN);
        }

        [Fact]
        public void FitRidge_zero_lambda_without_intercept_matches_OLS_uncentered_tss()
        {
            var x = new double[,] { { 1.0 }, { 2.0 }, { 3.0 } };
            var y = new[] { 1.0, 2.0, 4.0 };
            var ols = RegressionCore.FitOLS(x, y, addIntercept: false);
            var ridge = RegressionCore.FitRidge(x, y, lambda: 0.0, addIntercept: false);
            ((double)ridge["r_squared"]).Should()
                .BeApproximately((double)ols["r_squared"], 1e-12);
        }

        [Fact]
        public void Inverse_request_limit_is_enforced_before_rows_are_evaluated()
        {
            var history = new object[11, 3];
            history[0, 0] = "IncomingA"; history[0, 1] = "VariableU1"; history[0, 2] = "OutputY1";
            for (int i = 1; i <= 10; i++)
            {
                history[i, 0] = (double)i;
                history[i, 1] = (double)i;
                history[i, 2] = 2.0 * i + 1.0;
            }
            var request = new object[202, 3];
            request[0, 0] = "IncomingA"; request[0, 1] = "VariableU1"; request[0, 2] = "OutputY1";
            for (int i = 1; i <= 200; i++)
            {
                request[i, 0] = 10.0;
                request[i, 1] = null!;
                request[i, 2] = 13.0;
            }
            // The 201st request is deliberately invalid. Before the order fix the
            // evaluator reports this row's target error; the limit must win first.
            request[201, 0] = 10.0;
            request[201, 1] = null!;
            request[201, 2] = "bad";
            Action act = () => SolveCore.Inverse(history, request, null, "auto", 42L, 10);
            act.Should().Throw<ArgumentException>().WithMessage("*Too many request rows*");
        }

        [Fact]
        public void CrossValidateShared_checks_sse_after_accumulation()
        {
            var x = new double[12][];
            var y = new double[12][];
            for (int i = 0; i < x.Length; i++)
            {
                double a = 10 + 0.1 * (i + 1), b = 12 + 0.1 * (i + 1);
                double u = 2 + (i % 6), t = i % 2 == 0 ? 30.0 : 60.0;
                double g = 0.01 + 0.005 * u;
                x[i] = new[] { a, b, u, t };
                y[i] = new[] { a - t * g, b - t * g };
            }
            x[0][3] = 1e308; // huge held-out prediction error, but moderate Y/tss
            var pairs = new[] { new[] { 0, 3 }, new[] { 1, 3 } };
            Action act = () => SolveCore.CrossValidateShared(x, y, new[] { 0, 1 }, pairs, "rate", 42L);
            act.Should().Throw<ArgumentException>().WithMessage("*numerically unstable*");
        }

        [Fact]
        public void SolveInverse_skips_start_whose_final_objective_overflowed()
        {
            var x = new double[10][];
            var y = new double[10][];
            for (int i = 0; i < x.Length; i++)
            {
                x[i] = new[] { (double)(i + 1) };
                y[i] = new[] { 1e152 * (i + 1) };
            }
            // start 0 is pinned at the huge bound; its fTarget overflows. Later starts
            // inside the bounds can still land in the finite region and reach target 0.
            var r = SolveCore.SolveInverse(
                x, y, new[] { 0 },
                new[] { new[] { 1e156 } },
                new[] { new[] { 0.0 } },
                new[] { new[] { 0.0, 1e156 } },
                "linear", 42L, 50);
            r[0, 3].Should().Be(0.0);
            r[0, 0].Should().BeLessThan(1e154);
        }
    }
}
