using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
#if !NET8_0_OR_GREATER
using System.Threading;
#endif
using ExcelFormulaLabs.Foundation;

namespace ExcelFormulaLabs.DataToolkit
{
    /// <summary>String manipulation: encoding, validation, distance, UUID, URL, formatting. Ported from StringUtils.bas.</summary>
    internal static class StringCore
    {
        private const string WhitespacePattern = @"\s+";
        private const string HtmlTagPattern = @"<[^>]+>";
        private const RegexOptions RegexOptionsInvariant = RegexOptions.CultureInvariant;
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(5);
        private static TimeSpan BudgetedTimeout() => RegexBudget.ClampedTimeout(RegexTimeout);
        // 捕获组必须含负号（-?\d+），且逗号前允许空白（{0 ,-8} 为
        // .NET 合法写法）——否则负对齐宽度经 [^}]* 吞掉、守卫放行，多 spec 叠加可放大到 ~GB 分配。
        private const string AlignmentWidthPattern = @"\{\d+\s*(?:,\s*(-?\d+))?[^}]*\}";

        internal static string ReverseString(string t)
        {
            t ??= "";
            // Use text-element enumeration to correctly handle surrogate pairs
            // (emoji, CJK Extension B+, etc.) — StringInfo works on both net48 and net8.0.
            var e = StringInfo.GetTextElementEnumerator(t);
            var elements = new System.Collections.Generic.List<string>();
            while (e.MoveNext()) elements.Add(e.GetTextElement());
            elements.Reverse();
            return string.Concat(elements);
        }
        internal static string NormalizeWhitespace(string t)
        {
            t ??= "";
            return Regex.Replace(t.Trim(), WhitespacePattern, " ", RegexOptionsInvariant, BudgetedTimeout());
        }
        internal static string StripHtml(string t)
        {
            t ??= "";
            return Regex.Replace(t, HtmlTagPattern, "", RegexOptionsInvariant, BudgetedTimeout());
        }
        internal static string ToTitleCase(string t) { t ??= ""; return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(t.ToLowerInvariant()); }
        internal static string RemoveChars(string t, string chars) { t ??= ""; chars ??= ""; var set = new System.Collections.Generic.HashSet<char>(chars); var sb = new System.Text.StringBuilder(t.Length); foreach (char c in t) if (!set.Contains(c)) sb.Append(c); return sb.ToString(); }
        internal static string KeepChars(string t, string keep) { t ??= ""; keep ??= ""; var set = new System.Collections.Generic.HashSet<char>(keep); var sb = new StringBuilder(t.Length); foreach (char c in t) if (set.Contains(c)) sb.Append(c); return sb.ToString(); }

        // Pad/Truncate/RandomString 统一按文本元素（StringInfo）计数与切分：
        // 按 UTF-16 单元（char）计数会使代理对（emoji、CJK Ext-B）被截半产出孤立代理项；
        // 长度 = 用户可见字符数。
        private static int TextElementCount(string s)
        {
            var e = StringInfo.GetTextElementEnumerator(s);
            int n = 0;
            while (e.MoveNext()) n++;
            return n;
        }

        private static System.Collections.Generic.List<string> TextElements(string s)
        {
            var e = StringInfo.GetTextElementEnumerator(s);
            var list = new System.Collections.Generic.List<string>();
            while (e.MoveNext()) list.Add(e.GetTextElement());
            return list;
        }

        internal static string PadLeft(string t, int len, char pad = ' ')
        {
            t ??= ""; GuardPadLength(len);
            int count = TextElementCount(t);
            if (count >= len) return t;
            return new string(pad, len - count) + t;
        }

        internal static string PadRight(string t, int len, char pad = ' ')
        {
            t ??= ""; GuardPadLength(len);
            int count = TextElementCount(t);
            if (count >= len) return t;
            return t + new string(pad, len - count);
        }

        /// <summary>Unbounded padding allocated ~GB → uncatchable OOM.
        /// Mirror RandomString's 0–100,000 contract.</summary>
        private static void GuardPadLength(int len)
        {
            if (len < 0 || len > 100_000)
                throw new ArgumentOutOfRangeException(nameof(len), $"Length must be 0–100,000 (got {len}).");
        }

        internal static string Truncate(string t, int max, string suffix = "...")
        {
            t ??= ""; suffix ??= "";
            if (max <= 0) return "";
            var elements = TextElements(t);
            if (elements.Count <= max) return t;
            // 后缀参与预算（按文本元素计）。
            int keep = max - TextElementCount(suffix);
            if (keep <= 0) return string.Concat(elements.Take(max));
            return string.Concat(elements.Take(keep)) + suffix;
        }

        internal static long CountSubstring(string t, string s, bool cs = true)
        {
            if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(t)) return 0;
            int count = 0, idx = 0;
            var comp = cs ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            while ((idx = t.IndexOf(s, idx, comp)) >= 0) { count++; idx += s.Length; }
            return count;
        }

        internal static bool StartsWithStr(string t, string p, bool cs = true)
        { t ??= ""; p ??= ""; return t.StartsWith(p, cs ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase); }

        internal static bool EndsWithStr(string t, string s, bool cs = true)
        { t ??= ""; s ??= ""; return t.EndsWith(s, cs ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase); }

        internal static string LeftOf(string t, string d, long n=1)
        { t ??= ""; int i=NthIdx(t,d,n); return i<0?t:t.Substring(0,i); }

        internal static string RightOf(string t, string d, long n=1)
        { t ??= ""; int i=NthIdx(t,d,n); return i<0?t:t.Substring(i+d.Length); }

        internal static string ExtractBetween(string t, string l, string r, long n=1, bool inc=false)
        { t ??= ""; int s=NthIdx(t,l,n); if(s<0)return""; int e=t.IndexOf(r,s+l.Length,StringComparison.Ordinal); if(e<0)return""; return inc?t.Substring(s,e-s+r.Length):t.Substring(s+l.Length,e-s-l.Length); }

        internal static string NthWord(string t, long n)
        {
            t ??= "";
            if (n == 0) n = 1;                            // default → first word
            var w = t.Split((char[])null!, StringSplitOptions.RemoveEmptyEntries);
            if (w.Length == 0) return "";
            if (n < 0)                                    // n=-1 → last word, n=-2 → second-to-last
            {
                long idx = w.Length + n;                  // -1 → Length-1
                return idx >= 0 ? w[idx] : "";
            }
            return n <= w.Length ? w[n - 1] : "";
        }

        internal static string CommonPrefix(string a, string b, bool cs=true)
        { a ??= ""; b ??= ""; int i=0; while(i<a.Length&&i<b.Length&&(cs?a[i]==b[i]:char.ToUpperInvariant(a[i])==char.ToUpperInvariant(b[i])))i++; return a.Substring(0,i); }

        internal static string TextJoin(string d, bool skip, string[] v)
        { return string.Join(d, skip?v.Where(x=>!string.IsNullOrEmpty(x)):v); }

        internal static long LevenshteinDistance(string a, string b)
        { a ??= ""; b ??= ""; // 无长度守卫时 32767×32767（Excel 单元格上限）≈ 1.07e9
            // 次内层循环 → 秒级冻结。上限 2500 万次字符对运算。
            if ((long)a.Length * b.Length > 25_000_000)
                throw new ArgumentException(
                    $"Levenshtein distance is limited to 25,000,000 character-pair operations (got {a.Length}×{b.Length}).");
            int na=a.Length,nb=b.Length; var d0=new int[nb+1]; var d1=new int[nb+1]; for(int j=0;j<=nb;j++)d0[j]=j;
          for(int i=1;i<=na;i++){ d1[0]=i; for(int j=1;j<=nb;j++)d1[j]=Math.Min(Math.Min(d0[j]+1,d1[j-1]+1),d0[j-1]+(a[i-1]==b[j-1]?0:1)); var t=d0;d0=d1;d1=t; } return d0[nb]; }

        internal static string Soundex(string t)
        { if(string.IsNullOrEmpty(t))return""; char f=char.ToUpperInvariant(t[0]); var sb=new StringBuilder();sb.Append(f);char pc=Sdx(f);
          for(int i=1;i<t.Length&&sb.Length<4;i++){char uc=char.ToUpperInvariant(t[i]);char c=Sdx(uc); if(c!='0'&&c!=pc){sb.Append(c);pc=c;}else if(c=='0'&&uc is not('H'or'W'))pc='0';} while(sb.Length<4)sb.Append('0'); return sb.ToString(); }
        // NARA Soundex encoding: BFPV→1, CGJKQSXZ→2, DT→3, L→4, MN→5, R→6, vowels+HWY→0
        private static char Sdx(char c)=>c switch{'B'or'F'or'P'or'V'=>'1','C'or'G'or'J'or'K'or'Q'or'S'or'X'or'Z'=>'2','D'or'T'=>'3','L'=>'4','M'or'N'=>'5','R'=>'6',_=>'0'};

        internal static string UrlEncode(string t)=>Uri.EscapeDataString(t??"");
        internal static string UrlDecode(string t)=>Uri.UnescapeDataString(t??"");
        internal static string HtmlEncode(string t)=>System.Net.WebUtility.HtmlEncode(t??"");
        internal static string HtmlDecode(string t)=>System.Net.WebUtility.HtmlDecode(t??"");
        internal static string Base64Encode(string t)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(t??""));
        internal static string Base64Decode(string t)=>Encoding.UTF8.GetString(Convert.FromBase64String(t??""));

        /// <summary>剥离 {{ / }} 转义对（R3-12）：它们输出字面花括号，不构成格式项，
        /// 对齐宽度扫描前移除可避免字面文本被误判为宽度规格。</summary>
        private static string StripEscapedBraces(string fmt)
        {
            var sb = new System.Text.StringBuilder(fmt.Length);
            for (int i = 0; i < fmt.Length; i++)
            {
                if (fmt[i] == '{' && i + 1 < fmt.Length && fmt[i + 1] == '{') { i++; continue; }
                if (fmt[i] == '}' && i + 1 < fmt.Length && fmt[i + 1] == '}') { i++; continue; }
                sb.Append(fmt[i]);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Format a value using a .NET format string or specifier.
        /// For numeric/DateTime values, standard format specifiers (e.g. "D4", "P0", "yyyy-MM-dd")
        /// are applied directly so they work correctly.
        /// If <paramref name="fmt"/> already contains '{' it is used as a composite format string verbatim;
        /// otherwise it is wrapped as "{0:fmt}".
        /// </summary>
        internal static string FormatValue(object? value, string fmt)
        {
            if (string.IsNullOrEmpty(fmt)) return RawInvariant(value);
            // alignment specifiers like {0,999999999} attempt
            // ~GB allocations → OutOfMemoryException (excluded by ExceptionFilters) → Excel
            // crash. Reject overlong format strings and huge alignment widths up front.
            if (fmt.Length > 1000)
                throw new ArgumentException("Format string too long (max 1000 chars).");
            // 逐 spec 检查对齐宽度（.NET 对 align 取绝对值填充，
            // 负宽度 -N 与 N 分配同量级；TryParse 失败 = 宽度超出 long 量级，同样拒绝）。
            // 先剥离转义花括号 {{ / }}（R3-12）：它们是字面量，不是格式项——
            // 否则 "{{0,-200000}}"（.NET 原生输出 11 字符字面量）被误杀成 #VALUE!。
            long totalWidth = 0;
            foreach (var m in Regex.Matches(StripEscapedBraces(fmt), AlignmentWidthPattern,
                         RegexOptionsInvariant, BudgetedTimeout()).Cast<System.Text.RegularExpressions.Match>())
            {
                var g = m.Groups[1];
                if (!g.Success) continue;
                if (!long.TryParse(g.Value, out var width) || width > 100_000 || width < -100_000)
                    throw new ArgumentException($"Alignment width {g.Value} exceeds the 100,000 limit.");
                totalWidth += Math.Abs(width);
                if (totalWidth > 100_000)
                    throw new ArgumentException(
                        $"Cumulative alignment width exceeds the 100,000 limit (got {totalWidth}).");
            }
            string fs = fmt.Contains('{') ? fmt : $"{{0:{fmt}}}";
            try
            {
                // 统一 InvariantCulture，UDF 输出必须可移植：若依赖 CurrentCulture，
                // de-DE 下 "N2"→"123,46"、"P0"→"25 %"，结果随机器 locale 漂移。
                if (value is double d) return string.Format(CultureInfo.InvariantCulture, fs, d);
                if (value is int i) return string.Format(CultureInfo.InvariantCulture, fs, i);
                if (value is long l) return string.Format(CultureInfo.InvariantCulture, fs, l);
                if (value is float f) return string.Format(CultureInfo.InvariantCulture, fs, f);
                if (value is decimal m) return string.Format(CultureInfo.InvariantCulture, fs, m);
                if (value is DateTime dt) return string.Format(CultureInfo.InvariantCulture, fs, dt);
                return string.Format(CultureInfo.InvariantCulture, fs, value);
            }
            catch (Exception ex) when (ExceptionFilters.IsCatchable(ex))
            {
                // Format specifier incompatible with the value's runtime type
                // (e.g. "D4" applied to a double from Excel). Return the raw value.
                System.Diagnostics.Debug.WriteLine(
                    $"[FormatValue] Failed to format '{value?.GetType().Name}' with '{fmt}': {ex.Message}");
                return RawInvariant(value);
            }
        }

        // 空格式串快路径与异常回退都统一 InvariantCulture：若走 CurrentCulture，
        // 同一函数会出现两种文化行为——de-DE 下 STR.FMT(1234.5,"") 输出 "1234,5" 而
        // STR.FMT(1234.5,"N2") 输出 "1,234.50"。null → ""（哨兵契约 L2）。
        private static string RawInvariant(object? value)
            => value == null ? ""
                : Convert.ToString(value, CultureInfo.InvariantCulture) ?? value.ToString() ?? "";

        internal static string UUID()=>Guid.NewGuid().ToString();
        private const string DefaultCharset = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

#if NET8_0_OR_GREATER
        internal static string RandomString(long len=8, string? cs=null)
        {
            if (len < 0 || len > 100_000) throw new ArgumentOutOfRangeException(nameof(len), $"Length must be 0–100,000 (got {len}).");
            string charset = string.IsNullOrEmpty(cs) ? DefaultCharset : cs!;
            int n = (int)len;
            // 按文本元素抽取，避免从字符集里单独选中高/低代理项产出孤立代理。
            var elements = TextElements(charset);
            if (elements.Count == 0) elements = TextElements(DefaultCharset);
            var sb = new StringBuilder(n);
            for (int i = 0; i < n; i++) sb.Append(elements[Random.Shared.Next(elements.Count)]);
            return sb.ToString();
        }
#else
        private static readonly ThreadLocal<Random> _rng = new(() => new Random());
        internal static string RandomString(long len=8, string? cs=null)
        {
            if (len < 0 || len > 100_000) throw new ArgumentOutOfRangeException(nameof(len), $"Length must be 0–100,000 (got {len}).");
            string charset = string.IsNullOrEmpty(cs) ? DefaultCharset : cs!;
            int n = (int)len;
            var elements = TextElements(charset);
            if (elements.Count == 0) elements = TextElements(DefaultCharset);
            var sb = new StringBuilder(n);
            var r = _rng.Value!;
            for (int i = 0; i < n; i++) sb.Append(elements[r.Next(elements.Count)]);
            return sb.ToString();
        }
#endif

        internal static bool IsNullOrEmptyStr(string? t)=>string.IsNullOrEmpty(t);
        internal static bool IsNullOrWhitespaceStr(string? t)=>string.IsNullOrWhiteSpace(t);
        // 空串也取 fallback：三处文档契约（StringUdf.cs:40 "not null or empty"、
        // docs/specification/api-reference.md:199、docs/user-manual/user-manual.md:1995）
        // 均声称空串兜底。
        internal static string Coalesce(string? p,string f)=>string.IsNullOrEmpty(p)?f:p;

        private static int NthIdx(string t, string s, long n)
        {
            // 定界符匹配一律序数（Ordinal）：与全库确定性纪律一致，
            // 避免 CurrentCulture 语言比较在 tr-TR 等 locale 下改变匹配位置。
            if (string.IsNullOrEmpty(t)) return -1;    // empty string → no match
            if (n == 0) n = 1;                         // default → first occurrence
            // 空分隔符 + n > len+1 时
            // `t.IndexOf("", idx+1)` 的 startIndex 超过 Length → ArgumentOutOfRangeException。
            // 空分隔符的第 n 次"出现"即位置 n−1（0-based），越界时饱和到末尾（不抛）。
            if (s.Length == 0)
                return n < 0 ? -1 : (int)Math.Min(n - 1, (long)t.Length);
            if (n == long.MinValue) return -1;         // -(-2^63) wraps to itself; treat as out of range
            if (n < 0)
            {                                          // n=-1 → last, n=-2 → second-to-last, etc.
                long absN = -n;
                int i = t.Length;
                for (long j = 0; j < absN; j++)
                {
                    if (i <= 0) return -1;             // |n| exceeds occurrences (guards LastIndexOf(startIndex=-1))
                    i = t.LastIndexOf(s, i - 1, StringComparison.Ordinal); // search backward
                    if (i < 0) return -1;
                }
                return i;
            }
            // n > 0: forward search (original logic preserved)
            int idx = -1;
            for (long j = 0; j < n; j++)
            {
                idx = t.IndexOf(s, idx + 1, StringComparison.Ordinal);
                if (idx < 0) return -1;
            }
            return idx;
        }
    }
}
