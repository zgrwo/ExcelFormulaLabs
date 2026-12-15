using System;
using System.Linq;
using ExcelFormulaLabs.DataToolkit;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.DataToolkit.Tests
{
    /// <summary>
    /// Release-preparation review regressions (2026-12-15). One test per audited
    /// contract violation, with the expected behavior written before the fix.
    /// </summary>
    public class ReleaseReviewBugTests
    {
        [Fact]
        public void SelectColumns_rejects_output_over_export_cell_limit()
        {
            var data = new object[1000, 1];
            var indices = new int[1001]; // 1000 * 1001 = 1,001,000 > 1,000,000
            Action act = () => RangeExportCore.SelectColumns(data, indices);
            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void SelectRows_rejects_output_over_export_cell_limit()
        {
            var data = new object[1, 1000];
            var indices = new int[1001]; // 1001 * 1000 = 1,001,000 > 1,000,000
            Action act = () => RangeExportCore.SelectRows(data, indices);
            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void SqlQuery_rejects_result_over_cell_limit()
        {
            var data = new object[100, 52];
            for (int c = 0; c < 52; c++) data[0, c] = "C" + c;
            for (int r = 1; r < 100; r++)
                for (int c = 0; c < 52; c++)
                    data[r, c] = (double)(r * 100 + c);
            Action act = () => SqlCore.SqlQuery(data, "SELECT a.*, b.* FROM data a, data b");
            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void FormatValue_rejects_cumulative_alignment_width_over_budget()
        {
            var fmt = string.Concat(Enumerable.Repeat("{0,2000}", 51));
            Action act = () => StringCore.FormatValue(1, fmt);
            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void StringCore_long_min_index_is_out_of_range_not_overflow()
        {
            StringCore.RightOf("aa", "a", long.MinValue).Should().Be("aa");
            StringCore.LeftOf("aa", "a", long.MinValue).Should().Be("aa");
            StringCore.ExtractBetween("[a]", "[", "]", long.MinValue).Should().Be("");
        }

        [Fact]
        public void XmlToTable_matches_namespaced_child_by_local_name()
        {
            var t = JsonXmlCore.XmlToTable(
                "<r xmlns=\"urn:x\"><row><a>1</a></row></r>",
                "//*[local-name()='row']");
            t.Should().NotBeNull();
            t!.GetLength(1).Should().Be(1);
            t[1, 0].Should().Be("1");
        }

        [Fact]
        public void ToHtml_omitted_css_class_has_no_empty_class_attribute()
        {
            var data = new object[,] { { "A", "B" }, { "1", "2" } };
            var html = (string)RangeExportUdf.UDF_RANGE_HTML(data, true, null!);
            html.Should().NotContain("class=\"\"");
        }
    }
}
