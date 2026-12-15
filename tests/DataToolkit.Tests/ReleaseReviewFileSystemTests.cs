using System;
using System.IO;
using ExcelFormulaLabs.DataToolkit;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.DataToolkit.Tests
{
    /// <summary>
    /// Release-preparation review regression (2026-12-15): search patterns whose
    /// '..' segment has trailing spaces/dots must be rejected like NormalizePath does.
    /// </summary>
    [Collection("Sandbox")]
    [Trait("Category", "Security")]
    public class ReleaseReviewFileSystemTests
    {
        [Theory]
        [InlineData(".. \\*.txt")]
        [InlineData(".. .\\*.txt")]
        public void ListFiles_rejects_ambiguous_dotdot_pattern(string pattern)
        {
            Action act = () => FileSystemCore.ListFiles(Path.GetTempPath(), pattern);
            act.Should().Throw<ArgumentException>().WithMessage("*..*");
        }
    }
}
