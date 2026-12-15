using System;
using System.Diagnostics;
using System.Reflection;
using ExcelFormulaLabs.DataToolkit;
using ExcelFormulaLabs.Foundation;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.DataToolkit.Tests
{
    /// <summary>
    /// Release-preparation review regression (2026-12-15): a UDF call's regex budget
    /// must cover multi-match enumeration, not only a single engine timeout.
    /// Each operation starts with a fresh budget and a carefully sized input.
    /// </summary>
    public class RegexBudgetAggregateTests
    {
        private static void AssertBudgetExpiresDuring(Action action, int budgetMs)
        {
            using (RegexBudget.Begin())
            {
                var deadline = typeof(RegexBudget).GetField("_deadline",
                    BindingFlags.NonPublic | BindingFlags.Static)!;
                deadline.SetValue(null, Stopwatch.GetTimestamp()
                    + (long)(Stopwatch.Frequency * budgetMs / 1000.0));
                action.Should().Throw<TimeoutException>();
            }
        }

        [Fact]
        public void Count_checks_budget_during_match_enumeration()
        {
            var input = new string('a', 1_000_000);
            AssertBudgetExpiresDuring(
                () => RegexCore.RegexCount(input, "a"), 50);
        }

        [Fact]
        public void Match_nth_checks_budget_during_match_enumeration()
        {
            var input = new string('a', 1_000_000);
            AssertBudgetExpiresDuring(
                () => RegexCore.RegexMatch(input, "a", 2), 50);
        }

        [Fact]
        public void MatchAll_checks_budget_during_match_enumeration()
        {
            var input = new string('a', 1_000_000);
            AssertBudgetExpiresDuring(
                () => RegexCore.RegexMatchAll(input, "a"), 50);
        }

        [Fact]
        public void Replace_all_checks_budget_during_match_enumeration()
        {
            var input = new string('a', 1_000_000);
            AssertBudgetExpiresDuring(
                () => RegexCore.RegexReplace(input, "a", "b"), 50);
        }

        [Fact]
        public void Split_all_checks_budget_during_match_enumeration()
        {
            var input = new string('a', 1_000_000);
            AssertBudgetExpiresDuring(
                () => RegexCore.RegexSplit(input, "a"), 50);
        }
    }
}
