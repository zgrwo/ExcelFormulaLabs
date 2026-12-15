using System;
using ExcelFormulaLabs.Foundation;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.Foundation.Tests;

public class MapOverTests
{
    [Fact] public void Scalar_to_scalar()
        => ElementWiseMapper.MapOver<string, string>("hello", s => s.ToUpper()).Should().Be("HELLO");

    [Fact] public void Scalar_int_mapped()
        => ElementWiseMapper.MapOver(5, (int x) => x * 2).Should().Be(10);

    [Fact] public void Array1D_preserves_shape()
    {
        var result = ElementWiseMapper.MapOver(
            new object[] { "a", "b", "c" }, (string s) => s.ToUpper());
        result.Should().BeEquivalentTo(new object[] { "A", "B", "C" }, o => o.WithStrictOrdering());
    }

    [Fact] public void Array2D_preserves_shape()
    {
        var input = new object[,] { { "a", "b" }, { "c", "d" } };
        var result = ElementWiseMapper.MapOver(input, (string s) => s.ToUpper());
        result.Should().BeOfType<object[,]>();
        var arr = (object[,])result;
        arr.GetLength(0).Should().Be(2);
        arr.GetLength(1).Should().Be(2);
        arr[0, 0].Should().Be("A");
        arr[1, 1].Should().Be("D");
    }

    [Fact] public void Error_passthrough()
    {
        var input = new object[] { "ok", ExcelError.Value, "also" };
        var result = (object[])ElementWiseMapper.MapOver(input, (string s) => s.ToUpper());
        result[1].Should().Be(ExcelError.Value);
        result[0].Should().Be("OK");
    }

    [Fact] public void Empty_passthrough()
        => ElementWiseMapper.MapOver(ExcelEmpty.Value, (string s) => s.ToUpper())
            .Should().Be(ExcelEmpty.Value);

    // P1-7 回归（93e1d20）：空单元格必须透传「原始哨兵对象」而非替换为 Foundation.ExcelEmpty——
    // 真实 Excel-DNA 的 ExcelEmpty 才能被渲染为空单元格；替换类型在真实 Excel 显示 #NUM!。
    [Fact] public void Empty_passthrough_preserves_original_excel_dna_sentinel()
    {
        object excelDnaEmpty = ExcelDna.Integration.ExcelEmpty.Value;
        var result = ElementWiseMapper.MapOver(excelDnaEmpty, (string s) => s.ToUpper());
        result.Should().BeSameAs(excelDnaEmpty);
    }

    [Fact] public void MapOverMulti_empty_passthrough_preserves_original_sentinel()
    {
        object excelDnaEmpty = ExcelDna.Integration.ExcelEmpty.Value;
        // 2 元素数组强制逐元素路径（1 元素会折叠为标量返回）。
        var result = (object[])ElementWiseMapper.MapOverMulti<string, string, string>(
            new object[] { excelDnaEmpty, "a" }, new object[] { "x", "y" },
            (a, b) => a + b);
        result[0].Should().BeSameAs(excelDnaEmpty);
        result[1].Should().Be("ay");
    }

    [Fact] public void Null_passthrough()
    {
        var input = new object?[] { null, "text" };
        var result = (object[])ElementWiseMapper.MapOver(
            input, (string s) => s?.ToUpper() ?? "");
        result[0].Should().BeNull();
        result[1].Should().Be("TEXT");
    }

    [Fact] public void MapOverFlat_2D_to_1D()
    {
        var input = new object[,] { { 1, 2 }, { 3, 4 } };
        ElementWiseMapper.MapOverFlat(input, (double x) => x * 10)
            .Should().BeEquivalentTo(new object[] { 10.0, 20.0, 30.0, 40.0 });
    }

    [Fact] public void Multi_broadcast_scalar_to_array()
    {
        var input = new object[] { "a", "b", "c" };
        var result = (object[])ElementWiseMapper.MapOverMulti(
            input, "!", (string s, string suffix) => s + suffix);
        result.Should().BeEquivalentTo(new object[] { "a!", "b!", "c!" });
    }

    [Fact] public void Multi_mismatched_sizes_error()
        => ElementWiseMapper.MapOverMulti(
            new object[] { 1, 2, 3 }, new object[] { 1, 2 }, (int a, int b) => a + b)
            .Should().Be(ExcelError.Value);

    [Fact] public void MapOver_large_1D_array()
    {
        var input = new object[10000];
        for (int i = 0; i < 10000; i++) input[i] = i;
        var result = (object[])ElementWiseMapper.MapOver(input, (int x) => x * 2);
        result.Length.Should().Be(10000);
    }

    [Fact] public void MapOverFlat_scalar_returns_1D_single()
    {
        var result = ElementWiseMapper.MapOverFlat(42, (int x) => x * 2);
        result.Should().BeAssignableTo<object[]>();
        result.Length.Should().Be(1);
    }

    // null 数组按 [null] 定形广播（长度=另一侧），但 null 作为单元格值走 L3 透传
    // （mapper 不被调用，每格 null）。断言形状 + 透传语义，替代零信息 NotBeNull。
    [Fact] public void MapOverMulti_first_null_array()
        {
            var valid = new object[] { "a", "b" };
            var result = (object[])ElementWiseMapper.MapOverMulti(null!, valid, (string? a, string? b) => (a ?? "x") + b)!;
            result.Should().HaveCount(2).And.OnlyContain(x => x == null);
        }
    [Fact] public void MapOverMulti_second_null_array()
        {
            var valid = new object[] { "a", "b" };
            var result = (object[])ElementWiseMapper.MapOverMulti(valid, null!, (string? a, string? b) => a + (b ?? "y"))!;
            result.Should().HaveCount(2).And.OnlyContain(x => x == null);
        }
        [Fact] public void MapOverMulti_both_null_elements()
    {
        var input = new object?[] { null, null };
        var result = (object[])ElementWiseMapper.MapOverMulti(
            input, input, (string? a, string? b) => (a ?? "") + (b ?? ""));
        result.Length.Should().Be(2);
    }

    [Fact] public void MapOverMulti_both_1x1_2D_keeps_shape()
    {
        var input1 = new object[,] { { "x" } };
        var input2 = new object[,] { { "y" } };
        var result = ElementWiseMapper.MapOverMulti(input1, input2, (string a, string b) => a + b);
        result.Should().BeOfType<object[,]>();
        var arr = (object[,])result;
        arr.GetLength(0).Should().Be(1);
        arr.GetLength(1).Should().Be(1);
        arr[0, 0].Should().Be("xy");
    }

    [Fact] public void MapOverMulti_one_1x1_2D_one_scalar_keeps_shape()
    {
        var input1 = new object[,] { { "x" } };
        var result = ElementWiseMapper.MapOverMulti(input1, "y", (string a, string b) => a + b);
        result.Should().BeOfType<object[,]>();
        var arr = (object[,])result;
        arr.GetLength(0).Should().Be(1);
        arr.GetLength(1).Should().Be(1);
        arr[0, 0].Should().Be("xy");
    }

    [Fact] public void MapOverMulti_broadcast_scalar_to_2D()
    {
        var input = new object[,] { { 1, 2 }, { 3, 4 } };
        var result = ElementWiseMapper.MapOverMulti(input, 10, (int a, int b) => a + b);
        result.Should().BeOfType<object[,]>();
        var arr = (object[,])result;
        arr.GetLength(0).Should().Be(2);
        arr.GetLength(1).Should().Be(2);
        arr[0, 0].Should().Be(11);
        arr[0, 1].Should().Be(12);
        arr[1, 0].Should().Be(13);
        arr[1, 1].Should().Be(14);
    }

    [Fact] public void MapOverMulti_same_length_2D()
    {
        var input1 = new object[,] { { 1, 2 }, { 3, 4 } };
        var input2 = new object[,] { { 5, 6 }, { 7, 8 } };
        var result = ElementWiseMapper.MapOverMulti(input1, input2, (int a, int b) => a + b);
        result.Should().BeOfType<object[,]>();
        var arr = (object[,])result;
        arr.GetLength(0).Should().Be(2);
        arr.GetLength(1).Should().Be(2);
        arr[0, 0].Should().Be(6);
        arr[1, 1].Should().Be(12);
    }

    [Fact] public void MapOverMulti_empty_input_returns_real_ExcelDna_ExcelEmpty()
        => ElementWiseMapper.MapOverMulti(
            System.Array.Empty<object>(), System.Array.Empty<object>(),
            (string a, string b) => a + b)
            .Should().BeSameAs(ExcelDna.Integration.ExcelEmpty.Value);

    [Fact] public void MapOverMulti_mismatched_length_returns_ExcelError()
        => ElementWiseMapper.MapOverMulti(
            new object[] { "a", "b", "c" }, new object[] { "x", "y" },
            (string a, string b) => a + b)
            .Should().Be(ExcelError.Value);

    // 等元素数但形状不同（[2,3] vs [3,2]）不得抛 InvalidOperationException；
    // 契约要求返回 ExcelError.Value。
    [Fact] public void MapOverMulti_same_length_mismatched_2D_shapes_returns_ExcelError()
        => ElementWiseMapper.MapOverMulti(
            new object[2, 3], new object[3, 2],
            (int a, int b) => a + b)
            .Should().Be(ExcelError.Value);

    // ExcelMissing（公式栏省略必选参数）= **输入错误** → #VALUE!（P0-6）。
    // 旧实现返回 null：CLR 层看不出问题，但 Excel 侧顶层 null 被渲染为 #NUM!
    // （"计算结果无定义"），与 api-reference 的错误语义相悖（真实 Excel 实测：
    // =STR.REVERSE() → #NUM!）。原测试意图"类型全名不得泄漏"依然成立——
    // ExcelError 不会把 ExcelDna.Integration.ExcelMissing 带进结果。
    [Fact] public void MapOver_excel_missing_is_input_error()
        => ElementWiseMapper.MapOver<object, string>(
            ExcelDna.Integration.ExcelMissing.Value, x => "mapped:" + x)
            .Should().Be(ExcelError.Value);

    [Fact] public void MapOverMulti_excel_missing_is_input_error()
        => ElementWiseMapper.MapOverMulti<object, object, string>(
            ExcelDna.Integration.ExcelMissing.Value, "b", (a, b) => "" + a + b)
            .Should().Be(ExcelError.Value);
}

public class MapOverMultiThreeArgTests
{
    [Fact] public void Three_scalars()
        => ElementWiseMapper.MapOverMulti("a", "b", "c",
            (string x, string y, string z) => x + y + z).Should().Be("abc");

    [Fact] public void Three_with_broadcasting()
    {
        var input = new object[] { "1", "2" };
        var result = (object[])ElementWiseMapper.MapOverMulti(
            input, "+", "0", (string n, string op, string suffix) => n + op + suffix);
        result.Should().BeEquivalentTo(new object[] { "1+0", "2+0" });
    }

    [Fact] public void Three_all_1x1_2D_keeps_shape()
    {
        var result = ElementWiseMapper.MapOverMulti(
            new object[,] { { "a" } }, new object[,] { { "b" } }, new object[,] { { "c" } },
            (string x, string y, string z) => x + y + z);
        result.Should().BeOfType<object[,]>();
        var arr = (object[,])result;
        arr.GetLength(0).Should().Be(1);
        arr.GetLength(1).Should().Be(1);
        arr[0, 0].Should().Be("abc");
    }

    [Fact] public void Three_mismatched_sizes_error()
        => ElementWiseMapper.MapOverMulti(
            new object[] { 1, 2, 3 }, new object[] { 1, 2 }, new object[] { 1 },
            (int a, int b, int c) => a + b + c)
            .Should().Be(ExcelError.Value);

    // typed arrays (double[]) treated as a scalar cell would produce a single NaN;
    // must map element-wise like NormalizeTo1D does.
    [Fact] public void MapOver_double_array_maps_elementwise()
    {
        var result = (object[])ElementWiseMapper.MapOver<double, double>(
            new double[] { 1.0, 2.0, 3.0 }, x => x * 10);
        result.Should().Equal(10.0, 20.0, 30.0);
    }
}

public class ElementWiseMapperGapTests
{
    [Fact] public void MapOver_mapper_exception_returns_Value_per_cell()
    {
        var r = (object[])ElementWiseMapper.MapOver<string, string>(
            new object[] { "a", "b" },
            _ => throw new InvalidOperationException("boom"));
        r.Should().Equal(ExcelError.Value, ExcelError.Value);
    }

    [Fact] public void MapOverMulti_mapper_exception_returns_Value_per_cell()
    {
        var r = (object[])ElementWiseMapper.MapOverMulti<string, string, string>(
            new object[] { "a", "b" }, new object[] { "c", "d" },
            (x, y) => throw new InvalidOperationException("boom"));
        r.Should().Equal(ExcelError.Value, ExcelError.Value);
    }

    [Fact] public void MapOverMulti_three_arg_mapper_exception_returns_Value_per_cell()
    {
        var r = (object[])ElementWiseMapper.MapOverMulti<string, string, string, string>(
            new object[] { "a", "b" }, new object[] { "c", "d" }, new object[] { "e", "f" },
            (x, y, z) => throw new InvalidOperationException("boom"));
        r.Should().Equal(ExcelError.Value, ExcelError.Value);
    }

    [Fact] public void MapOverMulti_three_arg_mismatched_2D_shapes_returns_ExcelError()
    {
        var a = new object[2, 3];
        var b = new object[3, 2];
        ElementWiseMapper.MapOverMulti<int, int, int, int>(a, b, 1, (x, y, z) => x + y + z)
            .Should().Be(ExcelError.Value);
    }

    [Fact] public void MapOverMulti_three_arg_empty_input_returns_real_ExcelDna_ExcelEmpty()
    {
        ElementWiseMapper.MapOverMulti<string, string, string, string>(
            new object[0], "a", "b", (x, y, z) => x + y + z)
            .Should().BeSameAs(ExcelDna.Integration.ExcelEmpty.Value);
    }

    [Fact] public void MapOverMulti_three_arg_2D_inputs_reshape_back_to_2D()
    {
        var a = new object[2, 2] { { 1, 2 }, { 3, 4 } };
        var b = new object[2, 2] { { 10, 20 }, { 30, 40 } };
        var r = (object[,])ElementWiseMapper.MapOverMulti<int, int, int, int>(
            a, b, 1, (x, y, z) => x + y + z);
        r.GetLength(0).Should().Be(2);
        r.GetLength(1).Should().Be(2);
        r[1, 1].Should().Be(45);
    }

    [Fact] public void ConvertValue_supported_scalar_targets()
    {
        ElementWiseMapper.MapOver<long, long>(5, x => x).Should().Be(5L);
        ElementWiseMapper.MapOver<int, int>(5.0, x => x).Should().Be(5);
        ((bool)ElementWiseMapper.MapOver<bool, bool>(1, x => x)).Should().BeTrue();
        ((DateTime)ElementWiseMapper.MapOver<DateTime, DateTime>(1, x => x))
            .Should().Be(new DateTime(1899, 12, 30).AddDays(1));
    }

    [Fact] public void ConvertValue_unsupported_target_returns_Value_cell()
    {
        var r = (object[])ElementWiseMapper.MapOver<Guid, string>(
            new object[] { "not-a-guid" }, g => g.ToString());
        r.Should().Equal(ExcelError.Value);
    }
}

// 三参 MapOverMulti 的逐格哨兵契约（MapSingleCell 3 参版）：错误/Null/DBNull/ExcelMissing/
// ExcelEmpty 出现在**任一**位置时都必须就地短路，且不调用 mapper。此前只覆盖到第 1 参的
// 部分情形（第 2/3 参的错误透传、Null、DBNull，以及 ExcelEmpty 位置透传均无用例）。
// 每格数组取 2 元素以强制逐元素路径（1 元素会折叠为标量）。
public class MapOverMultiThreeArgSentinelTests
{
    private static object[] Map3(object a, object b, object c)
        => (object[])ElementWiseMapper.MapOverMulti<string, string, string, string>(
            new object[] { a, "keep" }, new object[] { b, "keep" }, new object[] { c, "keep" },
            (x, y, z) => x + y + z);

    [Fact] public void Error_in_second_cell_passes_through()
        => Map3("a", ExcelError.NA, "c")[0].Should().Be(ExcelError.NA);

    [Fact] public void Error_in_third_cell_passes_through()
        => Map3("a", "b", ExcelError.NA)[0].Should().Be(ExcelError.NA);

    [Fact] public void Null_in_third_cell_passes_through()
        => Map3("a", "b", null!)[0].Should().BeNull();

    [Fact] public void DBNull_in_each_cell_maps_to_null()
    {
        Map3(DBNull.Value, "b", "c")[0].Should().BeNull();
        Map3("a", DBNull.Value, "c")[0].Should().BeNull();
        Map3("a", "b", DBNull.Value)[0].Should().BeNull();
    }

    // ExcelMissing（公式栏省略必选参数）= 输入错误 #VALUE!（P0-6），位置 2/3 同样成立。
    [Fact] public void ExcelMissing_in_second_or_third_cell_is_input_error()
    {
        Map3("a", ExcelDna.Integration.ExcelMissing.Value, "c")[0].Should().Be(ExcelError.Value);
        Map3("a", "b", ExcelDna.Integration.ExcelMissing.Value)[0].Should().Be(ExcelError.Value);
    }

    // 空单元格须透传**原始** Excel-DNA 哨兵（替换为 Foundation.ExcelEmpty 在真实 Excel 显示 #NUM!）。
    [Fact] public void ExcelEmpty_in_second_or_third_cell_preserves_original_sentinel()
    {
        object sentinel = ExcelDna.Integration.ExcelEmpty.Value;
        Map3("a", sentinel, "c")[0].Should().BeSameAs(sentinel);
        Map3("a", "b", sentinel)[0].Should().BeSameAs(sentinel);
    }

    // 短路须逐格生效：第 0 格命中哨兵时第 1 格仍须正常映射。
    [Fact] public void Sentinel_short_circuit_is_per_cell_not_per_range()
        => Map3(ExcelError.NA, "b", "c")[1].Should().Be("keepkeepkeep");
}
