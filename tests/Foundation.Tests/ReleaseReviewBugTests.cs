using System;
using System.Diagnostics;
using System.Reflection;
using ExcelFormulaLabs.Foundation;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.Foundation.Tests;

/// <summary>
/// Release-preparation review regressions (2026-12-15). Each test pins one
/// contract violation found in the read-only audit so the fix cannot silently
/// regress and the failure mode remains observable.
/// </summary>
public class ReleaseReviewBugTests
{
    [Fact]
    public void FilterUtils_regex_budget_exhaustion_propagates_timeout()
    {
        var deadline = typeof(RegexBudget).GetField("_deadline", BindingFlags.NonPublic | BindingFlags.Static)!;
        var depth = typeof(RegexBudget).GetField("_depth", BindingFlags.NonPublic | BindingFlags.Static)!;
        try
        {
            depth.SetValue(null, 1);
            deadline.SetValue(null, Stopwatch.GetTimestamp() - 1);
            Action act = () => FilterUtils.FilterPasses("abc", "a", "regex");
            act.Should().Throw<TimeoutException>();
        }
        finally
        {
            deadline.SetValue(null, 0L);
            depth.SetValue(null, 0);
        }
    }

    [Fact]
    public void ToBool_string_nan_is_false_like_double_nan()
        => InputNormalizer.ToBool("NaN").Should().BeFalse();

    [Fact]
    public void ToBool_string_overflow_is_false()
        => InputNormalizer.ToBool("1e400").Should().BeFalse();

    [Fact]
    public void IsNumericCell_string_nan_is_false()
        => InputNormalizer.IsNumericCell("NaN").Should().BeFalse();

    [Fact]
    public void IsNumericCell_string_overflow_is_false()
        => InputNormalizer.IsNumericCell("1e400").Should().BeFalse();
}
