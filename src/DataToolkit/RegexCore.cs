using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ExcelFormulaLabs.Foundation;

namespace ExcelFormulaLabs.DataToolkit
{
    /// <summary>Regex operations: match, replace, split, capture groups. Ported from RegexUtils.bas.</summary>
    internal static class RegexCore
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
        /// <summary>Maximum allowed regex pattern length to guard against extreme-input resource exhaustion.</summary>
        internal const int MaxPatternLength = 10000;

        /// <summary>有效超时 = min(单次 5s, 调用级剩余预算)（R1-4）；预算耗尽立即抛出，
        /// 数组后续格子不再各耗 5s。无 UDF 预算作用域时（直接 Core 调用）等价原 5s。</summary>
        private static TimeSpan BudgetedTimeout()
        {
            return RegexBudget.ClampedTimeout(Timeout);
        }

        /// <summary>单次引擎 Timeout 只约束每次 Match；多匹配枚举须在每步之间检查调用级预算。</summary>
        private static IEnumerable<Match> MatchesBudgeted(string input, string pattern, RegexOptions options)
        {
            foreach (Match m in Regex.Matches(input, pattern, options, BudgetedTimeout()))
            {
                RegexBudget.ThrowIfExhausted("Regex operation");
                yield return m;
            }
        }

        /// <summary>Throw if pattern exceeds <see cref="MaxPatternLength"/>.</summary>
        internal static void ValidatePattern(string p)
        {
            if (p != null && p.Length > MaxPatternLength)
                throw new ArgumentException(ErrorMsg.Get("REGEX_PatternTooLong", MaxPatternLength));
        }

        internal static bool RegexTest(string i, string p, bool ic=true)
        { ValidatePattern(p); return Regex.IsMatch(i, p, F(ic), BudgetedTimeout()); }
        internal static long RegexCount(string i, string p, bool ic=true)
        {
            ValidatePattern(p);
            long count = 0;
            foreach (Match _ in MatchesBudgeted(i, p, F(ic))) count++;
            return count;
        }
        internal static string RegexMatch(string i, string p, bool ic=true)
            => RegexMatch(i, p, 1, ic);

        /// <summary>
        /// Nth regex match. n=1 (default) = first match, n=-1 = last match.
        /// Returns "" if |n| exceeds match count or n is out of range.
        /// n=1 uses Regex.Match (single-scan) for the common fast path;
        /// other n values use Regex.Matches to locate the target index.
        /// </summary>
        internal static string RegexMatch(string i, string p, long n, bool ic=true)
        {
            ValidatePattern(p);
            if (n == 0) n = 1;
            // Fast path: first match — Regex.Match scans only until the first hit
            if (n == 1) { var m = Regex.Match(i, p, F(ic), BudgetedTimeout()); return m.Success ? m.Value : ""; }
            // General path: need a specific index → compute all matches
            var matches = new List<Match>();
            foreach (Match m in MatchesBudgeted(i, p, F(ic))) matches.Add(m);
            if (matches.Count == 0) return "";
            if (n > int.MaxValue || n < int.MinValue) return ""; // out of int range → no match possible
            int idx = n > 0 ? (int)n - 1 : matches.Count + (int)n;
            if (idx < 0 || idx >= matches.Count) return "";
            return matches[idx].Value;
        }
        internal static string[] RegexMatchAll(string i, string p, bool ic=true)
        { ValidatePattern(p); // F-02：兄弟方法均走 BudgetedTimeout + 预算耗尽抛错；
            // 此处曾直接用固定 Timeout，数组级预算对它无效（嵌套/直调 Core 可再耗 5s）。
            var matches = new List<Match>();
            foreach (Match m in MatchesBudgeted(i, p, F(ic))) matches.Add(m);
            var r = new string[matches.Count];
            for (int j = 0; j < matches.Count; j++) r[j] = matches[j].Value;
            return r;
        }
        internal static string RegexReplace(string i, string p, string r, bool ic=true)
            => RegexReplace(i, p, r, 0, ic);

        /// <summary>
        /// Replace the nth regex match. n=0 (default) = replace all.
        /// n=1 = first match, n=-1 = last match.
        /// Returns original string unchanged if |n| exceeds match count.
        /// The replacement string is inserted LITERALLY for every n value —
        /// '$1'/'$&amp;' substitution patterns are NOT interpreted (consistent
        /// semantics across the n=0 / n=1 / general paths).
        /// n=1 uses Regex.Match (single-scan) for the common fast path.
        /// </summary>
        internal static string RegexReplace(string i, string p, string r, long n, bool ic=true)
        {
            ValidatePattern(p);
            // Literal evaluator keeps the single-scan Regex.Replace fast path
            // while disabling '$' group substitution (matches n≠0 behaviour).
            if (n == 0)
                return Regex.Replace(i, p, _ => { RegexBudget.ThrowIfExhausted("Regex replace"); return r; },
                    FC(ic), BudgetedTimeout());
            // Fast path: replace first match only
            if (n == 1) { var m = Regex.Match(i, p, FC(ic), BudgetedTimeout()); return m.Success ? i.Substring(0, m.Index) + r + i.Substring(m.Index + m.Length) : i; }
            // General path: need a specific index → compute all matches
            var matches = new List<Match>();
            foreach (Match m in MatchesBudgeted(i, p, F(ic))) matches.Add(m);
            if (matches.Count == 0) return i;
            if (n > int.MaxValue || n < int.MinValue) return i; // out of int range → no replace
            int idx = n > 0 ? (int)n - 1 : matches.Count + (int)n;
            if (idx < 0 || idx >= matches.Count) return i;
            var match = matches[idx];
            return i.Substring(0, match.Index) + r + i.Substring(match.Index + match.Length);
        }

        internal static string[] RegexSplit(string i, string p, bool ic=true)
            => RegexSplit(i, p, 0, ic);

        /// <summary>
        /// Split by regex with optional max-split limit.
        /// n=0 (default) = split at all matches (unlimited).
        /// n>0 = split at most n times (yields at most n+1 parts).
        /// n saturates at 100,000 (project allocation discipline): n > 100,000
        /// is clamped — for any input within that cap this equals a full split.
        /// Negative n falls back to the n≤0 unlimited path.
        /// Uses lazy foreach over MatchCollection — early exit avoids scanning beyond n splits.
        /// </summary>
        internal static string[] RegexSplit(string i, string p, long n, bool ic=true)
        {
            ValidatePattern(p);
            if (n <= 0)
            {
                // 复刻 Regex.Split 的捕获组语义，同时在逐匹配枚举间检查调用级预算。
                var all = new List<string>();
                int splitPos = 0;
                foreach (Match m in MatchesBudgeted(i, p, F(ic)))
                {
                    all.Add(i.Substring(splitPos, m.Index - splitPos));
                    for (int g = 1; g < m.Groups.Count; g++)
                        if (m.Groups[g].Success) all.Add(m.Groups[g].Value);
                    splitPos = m.Index + m.Length;
                }
                all.Add(i.Substring(splitPos));
                return all.ToArray();
            }
            // 容量预分配在任何 regex 求值前执行：n∈(2³⁰,2³¹) 会预分配 8.6–17.2GB
            // （OOM 不可捕获，ExceptionFilters 排除 OOM → Excel 崩溃）；
            // n=2³¹-1/2³¹ 时 (int) 回绕为负容量 → ArgumentOutOfRangeException。
            // 语义镜像 RegexMatch/RegexReplace 的越界友好（不抛）+ 项目 100k 上限纪律
            // （StringCore Pad/RandomString 0–100k）：n 超上限饱和到 100_000（对纪律内输入等价于全拆分），
            // 容量提示随之 ≤ 100_001（约 800KB）。容量须先饱和再 +1：字面 `(int)Math.Min(n + 1, 上限+1)`
            // 在 n=long.MaxValue 时 n+1 回绕为负，仍会抛。
            const long MaxSplitCount = 100_000;
            if (n > MaxSplitCount) n = MaxSplitCount;
            var result = new System.Collections.Generic.List<string>((int)n + 1);
            int pos = 0, splitCount = 0;
            foreach (Match m in MatchesBudgeted(i, p, F(ic)))
            {
                if (splitCount >= n) break;
                result.Add(i.Substring(pos, m.Index - pos));
                pos = m.Index + m.Length;
                splitCount++;
            }
            result.Add(i.Substring(pos));
            return result.ToArray();
        }
        /// <summary>
        /// Capture groups from first regex match.
        /// Returns object[2,n]: row0 = group names (integer strings for unnamed groups,
        /// or actual names for named groups like (?&lt;year&gt;\d{4})), row1 = captured values.
        /// [0] = full match. Returns empty 0×0 array on no match.
        /// </summary>
        internal static object[,] RegexCaptureGroups(string i, string p, bool ic=true)
        {
            ValidatePattern(p);
            var m = Regex.Match(i, p, FC(ic), BudgetedTimeout());
            if (!m.Success) return new object[0, 0];
            var r = new object[2, m.Groups.Count];
            for (int j = 0; j < m.Groups.Count; j++)
            {
                r[0, j] = m.Groups[j].Name;
                r[1, j] = m.Groups[j].Value;
            }
            return r;
        }
        internal static string RegexEscape(string l) => Regex.Escape(l);
        private static RegexOptions F(bool ic) =>
            (ic ? RegexOptions.IgnoreCase : RegexOptions.None) | RegexOptions.CultureInvariant;
            // 无 ExplicitCapture：它会使无名组 (\w)\1 的反向引用全函数 #VALUE!（REPLACE n=1 却成功，
            // 内部不一致）；F 保持正常捕获组语义，GROUPS 用 FC，不受影响。
            // Compiled omitted: one-shot UDF calls benefit from interpretation + timeout,
            // and the 5s Timeout already prevents ReDoS.

        /// <summary>Regex options WITH capture groups — only for RegexCaptureGroups.</summary>
        private static RegexOptions FC(bool ic) =>
            (ic ? RegexOptions.IgnoreCase : RegexOptions.None) | RegexOptions.CultureInvariant;
    }
}
