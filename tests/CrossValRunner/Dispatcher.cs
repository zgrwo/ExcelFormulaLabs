using System.Text.Json;
using ExcelFormulaLabs.Analytics;
using ExcelFormulaLabs.DataToolkit;
using ExcelFormulaLabs.Foundation;

namespace ExcelFormulaLabs.CrossValRunner;

public static class Dispatcher
{
    public delegate object? Invoker(object?[] args, Dictionary<string, object?>? kwargs);

    private static readonly Dictionary<string, Invoker> _map = new();

    static Dispatcher()
    {
        // ═══════════════════ StatsCore ═══════════════════
        Register("StatsCore", "Mean", (a, _) => StatsCore.Mean(ToDouble1D(a[0])));
        Register("StatsCore", "GeometricMean", (a, _) => StatsCore.GeometricMean(ToDouble1D(a[0])));
        Register("StatsCore", "HarmonicMean", (a, _) => StatsCore.HarmonicMean(ToDouble1D(a[0])));
        Register("StatsCore", "Median", (a, _) => StatsCore.Median(ToDouble1D(a[0])));
        Register("StatsCore", "VarianceP", (a, _) => StatsCore.VarianceP(ToDouble1D(a[0])));
        Register("StatsCore", "Variance", (a, _) => StatsCore.Variance(ToDouble1D(a[0])));
        Register("StatsCore", "StdevP", (a, _) => StatsCore.StdevP(ToDouble1D(a[0])));
        Register("StatsCore", "Stdev", (a, _) => StatsCore.Stdev(ToDouble1D(a[0])));
        Register("StatsCore", "Skewness", (a, _) => StatsCore.Skewness(ToDouble1D(a[0])));
        Register("StatsCore", "Kurtosis", (a, _) => StatsCore.Kurtosis(ToDouble1D(a[0])));
        Register("StatsCore", "Min", (a, _) => StatsCore.Min(ToDouble1D(a[0])));
        Register("StatsCore", "Max", (a, _) => StatsCore.Max(ToDouble1D(a[0])));
        Register("StatsCore", "Range", (a, _) => StatsCore.Range(ToDouble1D(a[0])));
        Register("StatsCore", "Sum", (a, _) => StatsCore.Sum(ToDouble1D(a[0])));
        Register("StatsCore", "Product", (a, _) => StatsCore.Product(ToDouble1D(a[0])));
        Register("StatsCore", "Mode", (a, _) => StatsCore.Mode(ToDouble1D(a[0])));
        Register("StatsCore", "CovarianceP", (a, _) => StatsCore.CovarianceP(ToDouble1D(a[0]), ToDouble1D(a[1])));
        Register("StatsCore", "Covariance", (a, _) => StatsCore.Covariance(ToDouble1D(a[0]), ToDouble1D(a[1])));
        Register("StatsCore", "Summary", (a, _) => StatsCore.Summary(ToDouble1D(a[0])));
        Register("StatsCore", "Percentile", (a, _) => StatsCore.Percentile(ToDouble1D(a[0]), ToDouble(a[1])));
        Register("StatsCore", "IQR", (a, _) => StatsCore.IQR(ToDouble1D(a[0])));
        Register("StatsCore", "Pearson", (a, _) => StatsCore.Pearson(ToDouble1D(a[0]), ToDouble1D(a[1])));
        Register("StatsCore", "Spearman", (a, _) => StatsCore.Spearman(ToDouble1D(a[0]), ToDouble1D(a[1])));
        Register("StatsCore", "CorrelationMatrix", (a, _) => StatsCore.CorrelationMatrix(ToDouble2D(a[0])));
        Register("StatsCore", "TTestOneSample", (a, _) => StatsCore.TTestOneSample(ToDouble1D(a[0]), ToDouble(a[1])));
        Register("StatsCore", "TTestTwoSample", (a, _) => StatsCore.TTestTwoSample(ToDouble1D(a[0]), ToDouble1D(a[1])));
        Register("StatsCore", "ZScore", (a, _) => StatsCore.ZScore(ToDouble1D(a[0])));
        // 初等函数接通活体对照（manifest 条目 STATS.ABS/SQRT/LN/LOG10/EXP/SIGN）。
        Register("StatsCore", "Abs", (a, _) => ToDouble1D(a[0]).Select(Math.Abs).ToArray());
        Register("StatsCore", "SqrtSafe", (a, _) => ToDouble1D(a[0]).Select(StatsCore.SqrtSafe).ToArray());
        Register("StatsCore", "LogSafe", (a, _) => ToDouble1D(a[0]).Select(StatsCore.LogSafe).ToArray());
        Register("StatsCore", "Log10Safe", (a, _) => ToDouble1D(a[0]).Select(StatsCore.Log10Safe).ToArray());
        Register("StatsCore", "ExpSafe", (a, _) => ToDouble1D(a[0]).Select(StatsCore.ExpSafe).ToArray());
        Register("StatsCore", "Sign", (a, _) => ToDouble1D(a[0]).Select(StatsCore.Sign).ToArray());

        // ═══════════════════ RegressionCore ═══════════════════
        Register("RegressionCore", "FitOLS", (a, k) =>
            RegressionCore.FitOLS(ToDouble2D(a[0]), ToDouble1D(a[1]),
                Kwarg(k, "addIntercept", true)));
        Register("RegressionCore", "FitWLS", (a, k) =>
            RegressionCore.FitWLS(ToDouble2D(a[0]), ToDouble1D(a[1]), ToDouble1D(a[2]),
                Kwarg(k, "addIntercept", true)));
        Register("RegressionCore", "FitRidge", (a, k) =>
            RegressionCore.FitRidge(ToDouble2D(a[0]), ToDouble1D(a[1]),
                Kwarg(k, "lambda", 1.0), Kwarg(k, "addIntercept", true)));
        Register("RegressionCore", "AnovaOneWay", (a, _) =>
            RegressionCore.AnovaOneWay(ToDoubleJagged(a[0])));
        Register("RegressionCore", "FactorImportance", (a, _) =>
            RegressionCore.FactorImportance(ToDouble2D(a[0]), ToDouble1D(a[1])));

        // ═══════════════════ SolveCore（ADR-0007：有界多起点反解）═══════════════════
        Register("SolveCore", "FitModel", (a, _) =>
        {
            var model = SolveCore.FitModel(ToDoubleJagged(a[0]), ToDouble1D(a[1]), ToString(a[2]));
            return new Dictionary<string, object>
            {
                ["kind"] = model.Kind,
                ["coef"] = model.Coef,
                ["intercept"] = model.Intercept,
                ["term_count"] = (long)model.Coef.Length,
            };
        });
        Register("SolveCore", "CrossValidate", (a, k) =>
            SolveCore.CrossValidate(ToDoubleJagged(a[0]), ToDouble1D(a[1]), ToString(a[2]),
                Kwarg(k, "seed", 42L)));
        Register("SolveCore", "SolveInverse", (a, k) =>
            SolveCore.SolveInverse(ToDoubleJagged(a[0]), ToDoubleJagged(a[1]), ToIntArray(a[2]),
                ToDoubleJagged(a[3]), ToDoubleJagged(a[4]), ToDoubleJagged(a[5]),
                ToString(a[6]), Kwarg(k, "seed", 42L), (int)ToLong(a[7])));
        Register("SolveCore", "PredictFit", (a, _) =>
        {
            var model = SolveCore.FitModel(ToDoubleJagged(a[0]), ToDouble1D(a[1]), ToString(a[2]));
            return SolveCore.Predict(model, ToDouble1D(a[3]));
        });
        // rate 模型（ADR-0008）：显式传入配对来料/时间特征位置
        Register("SolveCore", "FitRate", (a, _) =>
        {
            var model = SolveCore.FitModel(ToDoubleJagged(a[0]), ToDouble1D(a[1]), "rate",
                (int)ToLong(a[2]), (int)ToLong(a[3]));
            return new Dictionary<string, object>
            {
                ["kind"] = model.Kind,
                ["coef"] = model.Coef,
                ["intercept"] = model.Intercept,
                ["term_count"] = (long)model.Coef.Length,
                ["rate_incoming"] = (long)model.RateIncomingIndex,
                ["rate_time"] = (long)model.RateTimeIndex,
            };
        });
        Register("SolveCore", "CrossValidateRate", (a, k) =>
            SolveCore.CrossValidate(ToDoubleJagged(a[0]), ToDouble1D(a[1]), "rate",
                Kwarg(k, "seed", 42L), (int)ToLong(a[2]), (int)ToLong(a[3])));
        Register("SolveCore", "PredictRate", (a, _) =>
        {
            var model = SolveCore.FitModel(ToDoubleJagged(a[0]), ToDouble1D(a[1]), "rate",
                (int)ToLong(a[2]), (int)ToLong(a[3]));
            return SolveCore.Predict(model, ToDouble1D(a[4]));
        });
        Register("SolveCore", "SolveInverseRate", (a, k) =>
            SolveCore.SolveInverseFull(ToDoubleJagged(a[0]), ToDoubleJagged(a[1]), ToIntArray(a[2]),
                ToDoubleJagged(a[3]), ToDoubleJagged(a[4]), ToDoubleJagged(a[5]),
                "rate", Kwarg(k, "seed", 42L), (int)ToLong(a[6]),
                new[] { new[] { (int)ToLong(a[7]), (int)ToLong(a[8]) } }, out _));
        Register("SolveCore", "FitRatePolyPredict", (a, _) =>
        {
            var model = SolveCore.FitModel(ToDoubleJagged(a[0]), ToDouble1D(a[1]), "rate_poly",
                (int)ToLong(a[2]), (int)ToLong(a[3]));
            return SolveCore.Predict(model, ToDouble1D(a[4]));
        });
        // ADR-0009：SharedOutput 池化 g（成员共享同一速率函数）
        Register("SolveCore", "FitSharedRate", (a, _) =>
        {
            var members = ToIntArray(a[2]);
            int[][] pairs = ToDoubleJagged(a[3])
                .Select(r => r.Select(v => (int)v).ToArray()).ToArray();
            var model = SolveCore.FitSharedRate(ToDoubleJagged(a[0]), ToDoubleJagged(a[1]),
                members, pairs, ToString(a[4]), null);
            return new Dictionary<string, object>
            {
                ["kind"] = model.Kind,
                ["coef"] = model.Coef,
                ["intercept"] = model.Intercept,
                ["term_count"] = (long)model.Coef.Length,
            };
        });
        // 共享池化 CV 数值锁（QUALITY 共享组候选）
        Register("SolveCore", "CrossValidateShared", (a, k) =>
            SolveCore.CrossValidateShared(ToDoubleJagged(a[0]), ToDoubleJagged(a[1]), ToIntArray(a[2]),
                ToDoubleJagged(a[3]).Select(r => r.Select(v => (int)v).ToArray()).ToArray(),
                ToString(a[4]), Kwarg(k, "seed", 42L)));

        // ═══════════════════ PhyChemCore ═══════════════════
        Register("PhyChemCore", "MolecularWeight", (a, _) =>
            PhyChemCore.MolecularWeight(ToString(a[0])));
        Register("PhyChemCore", "ConvertTemperature", (a, _) =>
            PhyChemCore.ConvertTemperature(ToDouble(a[0]), ToString(a[1]), ToString(a[2])));
        Register("PhyChemCore", "ConvertPressure", (a, _) =>
            PhyChemCore.ConvertPressure(ToDouble(a[0]), ToString(a[1]), ToString(a[2])));
        Register("PhyChemCore", "ConvertVolume", (a, _) =>
            PhyChemCore.ConvertVolume(ToDouble(a[0]), ToString(a[1]), ToString(a[2])));
        Register("PhyChemCore", "ConvertMass", (a, _) =>
            PhyChemCore.ConvertMass(ToDouble(a[0]), ToString(a[1]), ToString(a[2])));
        Register("PhyChemCore", "IdealGasLaw", (a, k) =>
            PhyChemCore.IdealGasLaw(NullableDouble(a[0]), NullableDouble(a[1]),
                NullableDouble(a[2]), NullableDouble(a[3]),
                Kwarg(k, "r", 8.31446261815324 / 101.325)));
        Register("PhyChemCore", "GasToSTP", (a, k) =>
            PhyChemCore.GasToSTP(ToDouble(a[0]), ToDouble(a[1]), ToDouble(a[2]),
                Kwarg(k, "tUnit", "C"), Kwarg(k, "pUnit", "atm")));
        // Density 对照覆盖正常 + 除零哨兵标签路径（PHYCHEM.DENSITY_*）。
        Register("PhyChemCore", "Density", (a, _) => PhyChemCore.Density(ToDouble(a[0]), ToDouble(a[1])));

        // ═══════════════════ LinalgCore ═══════════════════
        Register("LinalgCore", "Determinant", (a, _) => LinalgCore.Determinant(ToDouble2D(a[0])));
        Register("LinalgCore", "Solve", (a, _) => LinalgCore.Solve(ToDouble2D(a[0]), ToDouble1D(a[1])));
        Register("LinalgCore", "MatMul", (a, _) => LinalgCore.MatMul(ToDouble2D(a[0]), ToDouble2D(a[1])));
        Register("LinalgCore", "Transpose", (a, _) => LinalgCore.Transpose(ToDouble2D(a[0])));
        Register("LinalgCore", "Trace", (a, _) => LinalgCore.Trace(ToDouble2D(a[0])));
        // tol 默认对齐 LinalgCore.Rank(:266)/LinalgUdf(:77)/api-reference（0 = 相对容差，
        // MATLAB/numpy 约定）：harness 独用 1e-10 绝对默认会漏掉 Excel 用户实际走的相对默认路径。
        Register("LinalgCore", "Rank", (a, k) => LinalgCore.Rank(ToDouble2D(a[0]), Kwarg(k, "tol", 0d)));
        Register("LinalgCore", "ConditionNumber", (a, _) => LinalgCore.ConditionNumber(ToDouble2D(a[0])));
        Register("LinalgCore", "Eigenvalues", (a, _) => LinalgCore.Eigenvalues(ToDouble2D(a[0])));
        Register("LinalgCore", "Cholesky", (a, _) => LinalgCore.Cholesky(ToDouble2D(a[0])));
        Register("LinalgCore", "Identity", (a, _) => LinalgCore.Identity((int)ToLong(a[0])));
        Register("LinalgCore", "Svd", (a, _) => { var (U,S,Vt)=LinalgCore.Svd(ToDouble2D(a[0])); return new Dictionary<string,object>{{"U",U},{"S",S},{"Vt",Vt}}; });
        Register("LinalgCore", "Qr", (a, _) => { var (Q,R)=LinalgCore.Qr(ToDouble2D(a[0])); return new Dictionary<string,object>{{"Q",Q},{"R",R}}; });
        Register("LinalgCore", "Lu", (a, _) => { var (L,U,P)=LinalgCore.Lu(ToDouble2D(a[0])); return new Dictionary<string,object>{{"L",L},{"U",U},{"P",P}}; });
        Register("LinalgCore", "LuU", (a, _) => LinalgCore.LuU(ToDouble2D(a[0])));
        Register("LinalgCore", "LuP", (a, _) => LinalgCore.LuP(ToDouble2D(a[0])));
        Register("LinalgCore", "PseudoInverse", (a, _) => LinalgCore.PseudoInverse(ToDouble2D(a[0])));

        // ═══════════════════ DoeCore ═══════════════════
        Register("DoeCore", "FullFactorialCoded", (a, _) =>
            DoeCore.FullFactorialCoded(ToIntArray(a[0])));
        Register("DoeCore", "FractionalCoded", (a, _) =>
            DoeCore.FractionalCoded((int)ToLong(a[0])));
        Register("DoeCore", "RsmCcd", (a, _) =>
            DoeCore.RsmCcd((int)ToLong(a[0])));
        Register("DoeCore", "RsmBb", (a, _) =>
            DoeCore.RsmBb((int)ToLong(a[0])));

        Register("DoeAnalysisCore", "Analyze", (a, k) =>
            DoeAnalysisCore.Analyze(ToDouble2D(a[0]), ToDouble1D(a[1]), (int)ToLong(a[2]), Kwarg(k, "quadratic", false)));
        Register("DoeAnalysisCore", "Anova", (a, k) =>
            DoeAnalysisCore.Anova(ToDouble2D(a[0]), ToDouble1D(a[1]), (int)ToLong(a[2]), Kwarg(k, "quadratic", false)));
        Register("DoeAnalysisCore", "Pareto", (a, k) =>
            DoeAnalysisCore.Pareto(ToDouble2D(a[0]), ToDouble1D(a[1]), (int)ToLong(a[2]), Kwarg(k, "quadratic", false)));

        Register("ArrayCore", "Fill", (a, _) => ArrayCore.Fill(a[0]!, ToLong(a[1])));
        Register("ArrayCore", "Sequence", (a, _) => ArrayCore.Sequence(ToDouble(a[0]), ToDouble(a[1]), ToDouble(a[2])));
        Register("StatsCore", "CountNumeric", (a, _) => StatsCore.CountNumeric(ToObjectArray(a[0])));

        Register("PivotCore", "Pivot", (a, _) =>
            PivotCore.Pivot(ToObject2D(a[0]), (int)ToLong(a[1]), (int)ToLong(a[2]), (int)ToLong(a[3]), ToString(a[4])));
        Register("PivotCore", "GroupBy", (a, _) =>
            PivotCore.GroupBy(ToObject2D(a[0]), ToIntArray(a[1]), (int)ToLong(a[2]), ToString(a[3])));
        Register("RangeExportCore", "RangeToJson", (a, _) =>
            RangeExportCore.RangeToJson(ToObject2D(a[0]), ToBool(a[1]), ToBool(a[2])));
        Register("RangeExportCore", "RangeToCsv", (a, _) =>
            RangeExportCore.RangeToCsv(ToObject2D(a[0]), ToString(a[1]), ToBool(a[2])));
        Register("DictOperations", "FromKeys", (a, _) =>
            DictOperations.FromKeys(ToObjectArray(a[0]), ToString(a[1]), StringComparison.OrdinalIgnoreCase)
                .OrderBy(kv => kv.Key, StringComparer.Ordinal)
                .ToDictionary(kv => kv.Key, kv => kv.Value));
        Register("DoeCore", "TaguchiCoded", (a, _) =>
            DoeCore.TaguchiCoded((int)ToLong(a[0]), (int)ToLong(a[1]), (int)ToLong(a[2]), (int)ToLong(a[3])));

        // ═══════════════════ StringCore ═══════════════════
        Register("StringCore", "ReverseString", (a, _) => StringCore.ReverseString(ToString(a[0])));
        Register("StringCore", "LevenshteinDistance", (a, _) => StringCore.LevenshteinDistance(ToString(a[0]), ToString(a[1])));
        Register("StringCore", "Base64Encode", (a, _) => StringCore.Base64Encode(ToString(a[0])));
        Register("StringCore", "Base64Decode", (a, _) => StringCore.Base64Decode(ToString(a[0])));
        Register("StringCore", "Soundex", (a, _) => StringCore.Soundex(ToString(a[0])));
        Register("StringCore", "CountSubstring", (a, k) => StringCore.CountSubstring(ToString(a[0]), ToString(a[1]), Kwarg(k, "cs", true)));
        Register("StringCore", "CommonPrefix", (a, k) => StringCore.CommonPrefix(ToString(a[0]), ToString(a[1]), Kwarg(k, "cs", true)));
        // 纯确定性字符串函数：接通 Python 独立实现对照
        Register("StringCore", "TextJoin", (a, k) => StringCore.TextJoin(ToString(a[0]), Kwarg(k, "skip", false), ToStringArray(a[1])));
        Register("StringCore", "Coalesce", (a, _) => StringCore.Coalesce(ToString(a[0]), ToString(a[1])));
        Register("StringCore", "IsNullOrEmptyStr", (a, _) => StringCore.IsNullOrEmptyStr(ToString(a[0])));
        Register("StringCore", "IsNullOrWhitespaceStr", (a, _) => StringCore.IsNullOrWhitespaceStr(ToString(a[0])));
        Register("StringCore", "UrlEncode", (a, _) => StringCore.UrlEncode(ToString(a[0])));
        Register("StringCore", "UrlDecode", (a, _) => StringCore.UrlDecode(ToString(a[0])));
        Register("StringCore", "HtmlEncode", (a, _) => StringCore.HtmlEncode(ToString(a[0])));
        Register("StringCore", "HtmlDecode", (a, _) => StringCore.HtmlDecode(ToString(a[0])));
        Register("StringCore", "PadLeft", (a, _) => StringCore.PadLeft(ToString(a[0]), (int)ToLong(a[1])));
        Register("StringCore", "PadRight", (a, _) => StringCore.PadRight(ToString(a[0]), (int)ToLong(a[1])));
        // 2026-09-23 覆盖率扩展：以下方法此前无 manifest 对照（UDF 缺口 12 项）
        Register("StringCore", "NormalizeWhitespace", (a, _) => StringCore.NormalizeWhitespace(ToString(a[0])));
        Register("StringCore", "ToTitleCase", (a, _) => StringCore.ToTitleCase(ToString(a[0])));
        Register("StringCore", "RemoveChars", (a, _) => StringCore.RemoveChars(ToString(a[0]), ToString(a[1])));
        Register("StringCore", "KeepChars", (a, _) => StringCore.KeepChars(ToString(a[0]), ToString(a[1])));
        Register("StringCore", "Truncate", (a, k) => StringCore.Truncate(ToString(a[0]), (int)ToLong(a[1]), Kwarg(k, "suffix", "...")));
        Register("StringCore", "StartsWithStr", (a, k) => StringCore.StartsWithStr(ToString(a[0]), ToString(a[1]), Kwarg(k, "cs", true)));
        Register("StringCore", "EndsWithStr", (a, k) => StringCore.EndsWithStr(ToString(a[0]), ToString(a[1]), Kwarg(k, "cs", true)));
        Register("StringCore", "LeftOf", (a, k) => StringCore.LeftOf(ToString(a[0]), ToString(a[1]), Kwarg(k, "n", 1L)));
        Register("StringCore", "RightOf", (a, k) => StringCore.RightOf(ToString(a[0]), ToString(a[1]), Kwarg(k, "n", 1L)));
        Register("StringCore", "ExtractBetween", (a, k) => StringCore.ExtractBetween(ToString(a[0]), ToString(a[1]), ToString(a[2]), Kwarg(k, "n", 1L), Kwarg(k, "inc", false)));
        Register("StringCore", "NthWord", (a, k) => StringCore.NthWord(ToString(a[0]), Kwarg(k, "n", 1L)));
        Register("StringCore", "StripHtml", (a, _) => StringCore.StripHtml(ToString(a[0])));

        // ═══════════════════ DateTimeCore ═══════════════════
        Register("DateTimeCore", "IsoWeekNum", (a, _) => DateTimeCore.IsoWeekNum(ToDateTime(a[0])));
        Register("DateTimeCore", "Easter", (a, _) => DateTimeCore.Easter(ToLong(a[0])));
        Register("DateTimeCore", "IsLeapYear", (a, _) => DateTimeCore.IsLeapYear(ToLong(a[0])));
        Register("DateTimeCore", "AddWorkdays", (a, _) => DateTimeCore.AddWorkdays(ToDateTime(a[0]), ToLong(a[1])));
        Register("DateTimeCore", "NextWorkday", (a, _) => DateTimeCore.NextWorkday(ToDateTime(a[0])));
        // 确定性日期函数：接入 CrossVal Python 对照
        Register("DateTimeCore", "Weekday", (a, _) => DateTimeCore.Weekday(ToDateTime(a[0])));
        Register("DateTimeCore", "WeekdayISO", (a, _) => DateTimeCore.WeekdayISO(ToDateTime(a[0])));
        Register("DateTimeCore", "IsWeekend", (a, _) => DateTimeCore.IsWeekend(ToDateTime(a[0])));
        Register("DateTimeCore", "Quarter", (a, _) => DateTimeCore.Quarter(ToDateTime(a[0])));
        Register("DateTimeCore", "Semester", (a, _) => DateTimeCore.Semester(ToDateTime(a[0])));
        Register("DateTimeCore", "DayOfYear", (a, _) => DateTimeCore.DayOfYear(ToDateTime(a[0])));
        Register("DateTimeCore", "DaysInMonth", (a, _) => DateTimeCore.DaysInMonth(ToLong(a[0]), ToLong(a[1])));
        Register("DateTimeCore", "EndOfMonth", (a, _) => DateTimeCore.EndOfMonth(ToDateTime(a[0])));
        Register("DateTimeCore", "UnixTimestamp", (a, _) => DateTimeCore.UnixTimestamp(ToDateTime(a[0])));
        Register("DateTimeCore", "AgeDays", (a, _) => DateTimeCore.AgeDays(ToDateTime(a[0]), ToDateTime(a[1])));
        Register("DateTimeCore", "AgeYears", (a, _) => DateTimeCore.AgeYears(ToDateTime(a[0]), ToDateTime(a[1])));
        Register("DateTimeCore", "AgeMonths", (a, _) => DateTimeCore.AgeMonths(ToDateTime(a[0]), ToDateTime(a[1])));
        Register("DateTimeCore", "StartOfWeek", (a, _) => DateTimeCore.StartOfWeek(ToDateTime(a[0]), ToDayOfWeek(a[1])));
        Register("DateTimeCore", "EndOfWeek", (a, _) => DateTimeCore.EndOfWeek(ToDateTime(a[0]), ToDayOfWeek(a[1])));
        Register("DateTimeCore", "StartOfMonth", (a, _) => DateTimeCore.StartOfMonth(ToDateTime(a[0])));
        Register("DateTimeCore", "WeekOfMonth", (a, _) => DateTimeCore.WeekOfMonth(ToDateTime(a[0]), ToDayOfWeek(a[1])));
        Register("DateTimeCore", "WeekdayName", (a, _) => DateTimeCore.WeekdayName(ToDateTime(a[0])));
        Register("DateTimeCore", "WorkdaysBetween", (a, _) => DateTimeCore.WorkdaysBetween(ToDateTime(a[0]), ToDateTime(a[1])));
        Register("DateTimeCore", "FromUnixTimestamp", (a, _) => DateTimeCore.FromUnixTimestamp(ToDouble(a[0])).ToOADate());
        Register("DateTimeCore", "DateDiff", (a, _) => DateTimeCore.DateDiff(ToString(a[0]), ToDateTime(a[1]), ToDateTime(a[2])));

        // ═══════════════════ ArrayCore 补注册 ═══════════════════
        Register("ArrayCore", "SortAsc", (a, _) => ArrayCore.Sort(ToObjectArray(a[0]), true, Foundation.ComparerMode.Auto));
        Register("ArrayCore", "SortNum", (a, _) => ArrayCore.Sort(ToObjectArray(a[0]), true, Foundation.ComparerMode.Numeric));
        Register("ArrayCore", "Unique", (a, _) => ArrayCore.Unique(ToObjectArray(a[0])));
        Register("ArrayCore", "IndexOf", (a, _) => ArrayCore.IndexOf(ToObjectArray(a[0]), ToClr(a[1])));
        Register("ArrayCore", "Contains", (a, _) => ArrayCore.Contains(ToObjectArray(a[0]), ToClr(a[1])));
        Register("ArrayCore", "Reverse", (a, _) => ArrayCore.Reverse(ToObjectArray(a[0])));
        Register("ArrayCore", "Count", (a, _) => ArrayCore.Count(ToObjectArray(a[0])));
        Register("ArrayCore", "Concat", (a, _) => ArrayCore.Concat(ToObjectArray(a[0]), ToObjectArray(a[1])));
        Register("ArrayCore", "Flatten2D", (a, _) => ArrayCore.Flatten2D(ToObject2D(a[0]), "R"));
        // 2026-09-23 覆盖率扩展：排序/切片/过滤子 UDF（ARR.SORTASC/SORTDESC/SORTTEXT/SLICE/FILTER*）
        Register("ArrayCore", "SortDesc", (a, _) => ArrayCore.Sort(ToObjectArray(a[0]), false, Foundation.ComparerMode.Auto));
        Register("ArrayCore", "SortText", (a, _) => ArrayCore.Sort(ToObjectArray(a[0]), true, Foundation.ComparerMode.Text));
        Register("ArrayCore", "Slice", (a, _) => ArrayCore.Slice(ToObjectArray(a[0]), ToLong(a[1]), ToLong(a[2])));
        Register("ArrayCore", "Filter", (a, _) => ArrayCore.Filter(ToObjectArray(a[0]), ToClr(a[1]), ToString(a[2])));
        Register("ArrayCore", "Shuffle", (a, _) => ArrayCore.Shuffle(ToObjectArray(a[0])));

        // ═══════════════════ RegexCore ═══════════════════
        Register("RegexCore", "RegexTest", (a, k) => RegexCore.RegexTest(ToString(a[0]), ToString(a[1]),
            Kwarg(k, "ignoreCase", true)));
        Register("RegexCore", "RegexCount", (a, k) => RegexCore.RegexCount(ToString(a[0]), ToString(a[1]),
            Kwarg(k, "ignoreCase", true)));
        Register("RegexCore", "RegexMatch", (a, k) => RegexCore.RegexMatch(ToString(a[0]), ToString(a[1]),
            Kwarg(k, "n", 1L), Kwarg(k, "ic", true)));
        Register("RegexCore", "RegexReplace", (a, k) => RegexCore.RegexReplace(ToString(a[0]), ToString(a[1]), ToString(a[2]),
            Kwarg(k, "n", 0L), Kwarg(k, "ic", true)));
        Register("RegexCore", "RegexSplit", (a, k) => RegexCore.RegexSplit(ToString(a[0]), ToString(a[1]),
            Kwarg(k, "n", 0L), Kwarg(k, "ic", true)));
        // 2026-09-23 覆盖率扩展（Phase 4）：REGEX 剩余子 UDF（ESCAPE/GROUPS/ISMATCH/MATCHALL）。
        Register("RegexCore", "RegexEscape", (a, _) => RegexCore.RegexEscape(ToString(a[0])));
        Register("RegexCore", "RegexCaptureGroups", (a, k) => RegexCore.RegexCaptureGroups(ToString(a[0]), ToString(a[1]),
            Kwarg(k, "ic", true)));
        Register("RegexCore", "RegexMatchAll", (a, k) => RegexCore.RegexMatchAll(ToString(a[0]), ToString(a[1]),
            Kwarg(k, "ic", true)));
        // STR.FORMAT（.NET 格式串，InvariantCulture）
        Register("StringCore", "FormatValue", (a, _) => StringCore.FormatValue(ToClr(a[0]), ToString(a[1])));
        // PIVOT.CROSSJOIN / PIVOT.UNPIVOT
        Register("PivotCore", "CrossJoin", (a, _) => PivotCore.CrossJoin(ToObject2D(a[0]), ToObject2D(a[1])));
        Register("PivotCore", "Unpivot", (a, k) => PivotCore.Unpivot(ToObject2D(a[0]), ToIntArray(a[1]), ToIntArray(a[2]),
            Kwarg(k, "hasHeaders", true)));
        // 2026-09-23 覆盖率扩展（Phase 4）：DICT 集合运算 + RANGE 导出/选择/转置。
        Register("DictSetCore", "Frequency", (a, _) => DictSetCore.Frequency(ToObjectArray(a[0])));
        Register("DictSetCore", "Keys", (a, _) => DictSetCore.Keys(ToObject2D(a[0])));
        Register("DictSetCore", "Values", (a, _) => DictSetCore.Values(ToObject2D(a[0])));
        Register("DictSetCore", "Intersect", (a, _) => DictSetCore.Intersect(ToObjectArray(a[0]), ToObjectArray(a[1])));
        Register("DictSetCore", "Union", (a, _) => DictSetCore.Union(ToObjectArray(a[0]), ToObjectArray(a[1])));
        Register("DictSetCore", "Except", (a, _) => DictSetCore.Except(ToObjectArray(a[0]), ToObjectArray(a[1])));
        Register("DictSetCore", "Dict", (a, _) => DictSetCore.Dict(ToObjectArray(a[0]), ToObjectArray(a[1])));
        Register("DictSetCore", "Count", (a, _) => DictSetCore.Count(ToObject2D(a[0])));
        Register("RangeExportCore", "RangeToHtml", (a, _) => RangeExportCore.RangeToHtml(ToObject2D(a[0]), ToBool(a[1]), NullableString(a[2])));
        Register("RangeExportCore", "RangeToMarkdown", (a, _) => RangeExportCore.RangeToMarkdown(ToObject2D(a[0]), ToBool(a[1])));
        Register("RangeExportCore", "SelectColumns", (a, _) => RangeExportCore.SelectColumns(ToObject2D(a[0]), ToIntArray(a[1])));
        Register("RangeExportCore", "SelectRows", (a, _) => RangeExportCore.SelectRows(ToObject2D(a[0]), ToIntArray(a[1])));
        Register("RangeExportCore", "Transpose", (a, _) => RangeExportCore.Transpose(ToObject2D(a[0])));
        // 2026-10-10（用户手册实例逐一核对）：SQL 此前**完全没有 CrossVal 通道**——Dispatcher
        // 从未注册 SqlCore.*，故手册 14-sql.md 的 SQL.* 示例只有 Python 侧手工复算，
        // 安全关键模块缺真 C# 对照（[cross gaps] 报 SQL.QUERY / SQL.JOIN / SQL.QUERY3）。
        // 单表路径直通；多表 extra 字典的键名与 UDF 层一致（"extra" / "b" / "c"）。
        Register("SqlCore", "SqlQuery", (a, k) => SqlCore.SqlQuery(
            ToObject2D(a[0]), ToString(a[1]), null, Kwarg(k, "hasHeaders", true)));
        Register("SqlCore", "SqlJoin", (a, k) => SqlCore.SqlQuery(
            ToObject2D(a[0]), ToString(a[2]),
            new Dictionary<string, object[,]> { ["extra"] = ToObject2D(a[1]) },
            Kwarg(k, "hasHeaders", true)));
        Register("SqlCore", "SqlQuery3", (a, k) => SqlCore.SqlQuery(
            ToObject2D(a[0]), ToString(a[3]),
            new Dictionary<string, object[,]> { ["b"] = ToObject2D(a[1]), ["c"] = ToObject2D(a[2]) },
            Kwarg(k, "hasHeaders", true)));
        // 2026-09-23 覆盖率扩展（Phase 4）：JSON / XML 基础查询与校验。
        Register("JsonXmlCore", "JsonParse", (a, _) => JsonXmlCore.JsonParse(ToString(a[0])));
        Register("JsonXmlCore", "JsonValidate", (a, _) => JsonXmlCore.JsonValidate(ToString(a[0])));
        Register("JsonXmlCore", "JsonQuery", (a, _) => JsonXmlCore.JsonQuery(ToString(a[0]), ToString(a[1])));
        Register("JsonXmlCore", "XmlValidate", (a, _) => JsonXmlCore.XmlValidate(ToString(a[0])));
        Register("JsonXmlCore", "XmlXPath", (a, _) => JsonXmlCore.XmlXPath(ToString(a[0]), ToString(a[1])));
        // 2026-10-10（用户手册实例逐一核对）：补齐 JSON/XML 的表格与美化入口。
        // 手册 12-json-xml.md 的 JSON.PRETTIFY / JSON.TOTABLE / XML.TOTABLE 示例此前
        // **没有任何 C# 对照通道**（Dispatcher 未注册），只由 verify-manual.py 的纯 Python
        // 自校验"验证"——属 E-6 覆盖缺口（Python 全绿而 C# 侧从未被调用）。
        Register("JsonXmlCore", "JsonPrettify", (a, _) => JsonXmlCore.JsonPrettify(ToString(a[0])));
        Register("JsonXmlCore", "JsonToTable", (a, _) => JsonXmlCore.JsonToTable(ToString(a[0])));
        Register("JsonXmlCore", "XmlToTable", (a, _) =>
            JsonXmlCore.XmlToTable(ToString(a[0]), a.Length > 1 ? ToString(a[1]) : null));
        // 2026-09-23 覆盖率扩展（Phase 4.5）：FS 批次——纯路径函数直通；I/O 在探针目录内以
        // 相对名操作（manifest 静态参数 + 运行时唯一根，避免绝对路径/环境耦合）。
        Register("FileSystemCore", "FsNorm", (a, _) => FileSystemCore.NormalizePath(ToString(a[0])));
        Register("FileSystemCore", "FsCombine", (a, _) => FileSystemCore.PathCombine(ToString(a[0]), ToString(a[1])));
        Register("FileSystemCore", "FsFileName", (a, _) => FileSystemCore.GetFileName(ToString(a[0])));
        Register("FileSystemCore", "FsBaseName", (a, _) => FileSystemCore.GetBaseName(ToString(a[0])));
        Register("FileSystemCore", "FsExtension", (a, _) => FileSystemCore.GetExtension(ToString(a[0])));
        Register("FileSystemCore", "FsFolder", (a, _) => FileSystemCore.GetFolderPath(ToString(a[0])));
        Register("FileSystemCore", "FsPwd", (a, _) => FileSystemCore.GetCurrentFolder());
        Register("FileSystemCore", "FsTemp", (a, _) => FileSystemCore.GetTempPath().TrimEnd(Path.DirectorySeparatorChar));
        Register("FileSystemCore", "FsDrives", (a, _) =>
            FileSystemCore.GetDrives().OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToArray());
        // R1-15：I/O 写操作返回**副作用验证**（读回内容/存在性）而非恒 true 布尔——
        // 旧实现只比对 True 回显，无法发现"返回成功但未落盘"的实现回归。
        Register("FileSystemCore", "FsMkdir", (a, _) =>
        {
            var p = FsProbe.P(ToString(a[0])); FileSystemCore.EnsureFolder(p); return Directory.Exists(p);
        });
        Register("FileSystemCore", "FsWrite", (a, _) =>
        {
            var p = FsProbe.P(ToString(a[0])); FileSystemCore.WriteTextFile(p, ToString(a[1]));
            return FileSystemCore.ReadTextFile(p);  // 读回 = "hello"（BOM 由 StreamReader 剥离）
        });
        Register("FileSystemCore", "FsAppend", (a, _) =>
        {
            var p = FsProbe.P(ToString(a[0])); FileSystemCore.AppendTextFile(p, ToString(a[1]));
            return FileSystemCore.ReadTextFile(p);  // 读回 = "hello world"
        });
        Register("FileSystemCore", "FsRead", (a, _) => FileSystemCore.ReadTextFile(FsProbe.P(ToString(a[0]))));
        Register("FileSystemCore", "FsFileExists", (a, _) => FileSystemCore.FileExists(FsProbe.P(ToString(a[0]))));
        Register("FileSystemCore", "FsFileSize", (a, _) => FileSystemCore.GetFileSize(FsProbe.P(ToString(a[0]))));
        Register("FileSystemCore", "FsFolderExists", (a, _) => FileSystemCore.FolderExists(FsProbe.P(ToString(a[0]))));
        Register("FileSystemCore", "FsCopy", (a, _) =>
        {
            var s = FsProbe.P(ToString(a[0])); var d = FsProbe.P(ToString(a[1]));
            FileSystemCore.CopyFile(s, d);
            return File.Exists(d) && File.ReadAllText(d) == File.ReadAllText(s);
        });
        Register("FileSystemCore", "FsMove", (a, _) =>
        {
            var s = FsProbe.P(ToString(a[0])); var d = FsProbe.P(ToString(a[1]));
            FileSystemCore.MoveFile(s, d);
            return File.Exists(d) && !File.Exists(s);
        });
        // LS/LSDIR 返回探针根的**相对文件名**并排序：目录枚举顺序无契约，绝对路径两侧不同根。
        Register("FileSystemCore", "FsList", (a, _) => FileSystemCore.ListFiles(FsProbe.P(ToString(a[0])), ToString(a[1]))
            .Select(f => Path.GetFileName(f)).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray());
        Register("FileSystemCore", "FsListDir", (a, _) => FileSystemCore.ListFolders(FsProbe.P(ToString(a[0])), ToString(a[1]))
            .Select(d => Path.GetFileName(d)).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray());
        Register("FileSystemCore", "FsDelete", (a, _) =>
        {
            var p = FsProbe.P(ToString(a[0])); FileSystemCore.DeleteFile(p); return !File.Exists(p);
        });
        Register("FileSystemCore", "FsDelDir", (a, _) =>
        {
            var p = FsProbe.P(ToString(a[0])); FileSystemCore.DeleteFolder(p, true); return !Directory.Exists(p);
        });
    }

    /// <summary>清理 FS 探针目录（Program 在测试执行后调用，尽力而为）。</summary>
    public static void CleanupFsProbe()
    {
        try { if (Directory.Exists(FsProbe.Root)) Directory.Delete(FsProbe.Root, true); }
        catch { /* best effort */ }
    }

    private static class FsProbe
    {
        public static readonly string Root = CreateRoot();

        private static string CreateRoot()
        {
            string root = Path.Combine(Path.GetTempPath(), "efl-crossval-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        public static string P(string rel) => Path.Combine(Root, rel);
    }

    public static (object? result, string? error) Invoke(string coreClass, string coreMethod,
        object?[] args, Dictionary<string, object?>? kwargs)
    {
        var key = $"{coreClass}.{coreMethod}";
        if (!_map.TryGetValue(key, out var invoker))
            return (null, $"'{coreMethod}' not registered for '{coreClass}'.");
        try { return (invoker(args, kwargs), null); }
        catch (Exception ex) when (ex is not OutOfMemoryException
            and not StackOverflowException and not AccessViolationException)
        { return (null, $"{ex.GetType().Name}: {ex.Message}"); }
    }

    private static void Register(string cls, string method, Invoker f) => _map[$"{cls}.{method}"] = f;
    private static double ToDouble(object? v) => v is double d ? d : v is JsonElement je ? je.GetDouble() : Convert.ToDouble(v);
    private static long ToLong(object? v) => v is long l ? l : v is JsonElement je ? je.GetInt64() : Convert.ToInt64(v);
    private static bool ToBool(object? v) => v is bool b ? b : v is JsonElement je ? je.GetBoolean() : Convert.ToBoolean(v);
    private static string ToString(object? v) => v is string s ? s : v?.ToString() ?? "";
    private static DateTime ToDateTime(object? v) => v is DateTime dt ? dt : DateTime.Parse(v?.ToString() ?? "");

    // manifest 的 start_day 用整数（0=Sunday..6=Saturday，与 DT.SOW/EOW/WOM 的 Excel 参数一致）。
    private static DayOfWeek ToDayOfWeek(object? v) => (DayOfWeek)(int)ToLong(v);

    private static double[] ToDouble1D(object? v)
    {
        if (v is double[] da) return da;
        if (v is JsonElement je)
            return je.EnumerateArray().Select(e => e.GetDouble()).ToArray();
        throw new ArgumentException($"Cannot convert to double[].");
    }

    /// <summary>Convert a manifest array (JsonElement) to object[] — for Core methods taking object (CountNumeric).</summary>
    private static string[] ToStringArray(object? v)
    {
        var oa = ToObjectArray(v);
        var r = new string[oa.Length];
        for (int i = 0; i < oa.Length; i++) r[i] = oa[i]?.ToString() ?? "";
        return r;
    }

    private static object[,] ToObject2D(object? v)
    {
        if (v is object[,] m) return m;
        if (v is JsonElement je && je.ValueKind == JsonValueKind.Array)
        {
            var rows = je.EnumerateArray().Select(e => e.EnumerateArray()
                .Select<JsonElement, object?>(x => x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetDouble()).ToArray()).ToArray();
            int h = rows.Length, w = rows.Length > 0 ? rows[0].Length : 0;
            var m2 = new object[h, w];
            // JSON 数组元素已解析为 string/double（ValueKind Null 走不到此处——GetDouble 会
            // 响亮抛出），元素不可能为 null，null-forgiving 消除 CS8601。
            for (int i = 0; i < h; i++) for (int j = 0; j < w; j++) m2[i, j] = rows[i][j]!;
            return m2;
        }
        throw new ArgumentException($"Cannot convert to object[,]: {v?.GetType().Name}");
    }

    /// <summary>Convert a raw JSON/CLR scalar to a CLR primitive — JsonElement numbers arrive
    /// as JsonElement from the manifest (ResolveArg only resolves refs). IndexOf/Contains 的
    /// 数值容差探测要求 value 是真实 CLR 数值类型（double/int/long）。</summary>
    private static object ToClr(object? v)
    {
        if (v is JsonElement je)
            return je.ValueKind switch
            {
                JsonValueKind.Number => je.TryGetInt64(out long l) ? l : je.GetDouble(),
                // ValueKind==String 时 GetString() 非 null（JSON 字符串节点），null-forgiving
                // 消除 CS8603；Null 节点落入 `_` 分支返回 GetRawText()。
                JsonValueKind.String => je.GetString()!,
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => je.GetRawText(),
            };
        return v!;
    }

    private static object[] ToObjectArray(object? v)
    {
        if (v is object[] oa) return oa;
        if (v is JsonElement je && je.ValueKind == JsonValueKind.Array)
            return je.EnumerateArray().Select<JsonElement, object?>(e => e.ValueKind switch
            {
                JsonValueKind.Number => e.GetDouble(),
                JsonValueKind.String => e.GetString(),
                JsonValueKind.True or JsonValueKind.False => e.GetBoolean(),
                JsonValueKind.Null => null,
                _ => e.ToString()
            }).ToArray()!;
        throw new ArgumentException($"Cannot convert to object[].");
    }

    private static int[] ToIntArray(object? v)
    {
        if (v is int[] ia) return ia;
        if (v is JsonElement je)
            return je.EnumerateArray().Select(e => e.GetInt32()).ToArray();
        throw new ArgumentException($"Cannot convert to int[].");
    }

    private static double[,] ToDouble2D(object? v)
    {
        if (v is double[,] d2) return d2;
        if (v is JsonElement je)
        {
            var rows = new List<double[]>();
            foreach (var row in je.EnumerateArray())
                rows.Add(row.EnumerateArray().Select(e => e.GetDouble()).ToArray());
            int r = rows.Count, c = rows[0].Length;
            var result = new double[r, c];
            for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) result[i, j] = rows[i][j];
            return result;
        }
        throw new ArgumentException($"Cannot convert to double[,].");
    }

    private static double[][] ToDoubleJagged(object? v)
    {
        if (v is double[][] dj) return dj;
        if (v is JsonElement je)
            return je.EnumerateArray().Select(row =>
                row.EnumerateArray().Select(e => e.GetDouble()).ToArray()).ToArray();
        throw new ArgumentException($"Cannot convert to double[][].");
    }

    private static double? NullableDouble(object? v) =>
        v == null || (v is JsonElement je && je.ValueKind == JsonValueKind.Null) ? null : ToDouble(v);

    private static string? NullableString(object? v) =>
        v == null || (v is JsonElement je && je.ValueKind == JsonValueKind.Null) ? null : ToString(v);

    private static T Kwarg<T>(Dictionary<string, object?>? kwargs, string key, T defaultValue)
    {
        if (kwargs == null || !kwargs.TryGetValue(key, out var val) || val == null) return defaultValue;
        if (val is T t) return t;
        if (val is JsonElement je)
        {
            if (typeof(T) == typeof(double)) return (T)(object)je.GetDouble();
            if (typeof(T) == typeof(long)) return (T)(object)je.GetInt64();
            if (typeof(T) == typeof(bool)) return (T)(object)je.GetBoolean();
            if (typeof(T) == typeof(string)) return (T)(object)(je.GetString() ?? "");
        }
        try { return (T)Convert.ChangeType(val, typeof(T)); }
        catch (Exception ex) when (ex is not OutOfMemoryException
            and not StackOverflowException and not AccessViolationException)
        { return defaultValue; }
    }
}
