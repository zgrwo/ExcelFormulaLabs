using System;
using System.Collections.Generic;
using System.Linq;
using ExcelFormulaLabs.DataToolkit;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.DataToolkit.Tests
{
    /// <summary>
    /// 5 个随机类 UDF 的 property tests。它们没有固定种子，因此不做精确 Python/C# 对照；
    /// 改断言在所有随机结果上恒成立的不变量（长度、字符集、UUID 结构/唯一性、洗牌置换性）。
    /// </summary>
    public class RandomUdfPropertyTests
    {
        private const string AlphaCharset = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        private const string NumCharset = "0123456789";
        private const string DefaultCharset = AlphaCharset + NumCharset;

        [Fact]
        public void RndAlpha_many_draws_have_requested_length_and_ascii_letters()
        {
            foreach (int len in new[] { 0, 1, 2, 7, 64, 257 })
            {
                for (int draw = 0; draw < 10; draw++)
                {
                    var value = StringUdf.UDF_STR_RNDA(len);
                    value.Should().BeOfType<string>();
                    var s = (string)value;
                    s.Should().HaveLength(len, $"draw {draw}, length {len}");
                    s.All(c => AlphaCharset.IndexOf(c) >= 0)
                        .Should().BeTrue($"draw {draw}, length {len}, value={s}");
                }
            }
        }

        [Fact]
        public void RndNum_many_draws_have_requested_length_and_digits()
        {
            foreach (int len in new[] { 0, 1, 2, 7, 64, 257 })
            {
                for (int draw = 0; draw < 10; draw++)
                {
                    var value = StringUdf.UDF_STR_RNDN(len);
                    value.Should().BeOfType<string>();
                    var s = (string)value;
                    s.Should().HaveLength(len, $"draw {draw}, length {len}");
                    s.All(c => NumCharset.IndexOf(c) >= 0)
                        .Should().BeTrue($"draw {draw}, length {len}, value={s}");
                }
            }
        }

        [Fact]
        public void RndStr_many_draws_honor_default_and_custom_charsets()
        {
            foreach (int len in new[] { 0, 1, 17, 128 })
            {
                for (int draw = 0; draw < 10; draw++)
                {
                    var defaultValue = StringUdf.UDF_STR_RND(len, "");
                    defaultValue.Should().BeOfType<string>();
                    var s = (string)defaultValue;
                    s.Should().HaveLength(len);
                    s.All(c => DefaultCharset.IndexOf(c) >= 0)
                        .Should().BeTrue($"default charset draw {draw}, value={s}");

                    var customValue = StringUdf.UDF_STR_RND(len, "ABC");
                    customValue.Should().BeOfType<string>();
                    var custom = (string)customValue;
                    custom.Should().HaveLength(len);
                    custom.All(c => "ABC".IndexOf(c) >= 0)
                        .Should().BeTrue($"custom charset draw {draw}, value={custom}");
                }
            }
        }

        [Fact]
        public void Uuid_many_draws_are_valid_unique_lowercase_guids()
        {
            const string allowed = "0123456789abcdef-";
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int draw = 0; draw < 512; draw++)
            {
                var value = StringUdf.UDF_STR_UUID();
                value.Should().BeOfType<string>();
                var s = (string)value;
                s.Should().HaveLength(36, $"draw {draw}");
                s.Should().Be(s.ToLowerInvariant(), $"draw {draw}");
                s.All(c => allowed.IndexOf(c) >= 0).Should().BeTrue($"draw {draw}, value={s}");
                Guid.TryParse(s, out var parsed).Should().BeTrue($"draw {draw}, value={s}");
                parsed.Should().NotBe(Guid.Empty);
                seen.Add(s).Should().BeTrue($"duplicate UUID at draw {draw}: {s}");
            }
        }

        [Fact]
        public void Shuffle_many_draws_preserve_multiset_and_leave_input_unchanged()
        {
            var input = new object[] { 1, "two", 3.5, null!, false, "x", 42, 8.25, 9, "ten" };
            var snapshot = input.ToArray();
            for (int draw = 0; draw < 100; draw++)
            {
                var result = ArrayUdf.UDF_ARR_SHUFFLE(input);
                result.Should().BeOfType<object[]>();
                ((object[])result).Should().BeEquivalentTo(snapshot);
                input.Should().BeEquivalentTo(snapshot, o => o.WithStrictOrdering(),
                    $"draw {draw} must not mutate its input");
            }
        }
    }
}
