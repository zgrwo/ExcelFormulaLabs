using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Text.Json;
using ExcelFormulaLabs.DataToolkit;
using FluentAssertions;
using Xunit;

namespace ExcelFormulaLabs.DataToolkit.Tests
{
    /// <summary>
    /// 确定性 parser fuzz：固定种子的随机输入 + 已知恶意种子，检查解析/校验通道的
    /// fail-closed 契约与异常类型边界（不产生不可捕获崩溃/意外异常类型）。
    /// </summary>
    [Trait("Category", "Security")]
    public class ParserFuzzTests
    {
        private static uint Next(ref uint state, uint modulus)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return state % modulus;
        }

        private static string RandomText(ref uint state, string alphabet, int length)
        {
            var chars = new char[length];
            for (int i = 0; i < length; i++) chars[i] = alphabet[(int)Next(ref state, (uint)alphabet.Length)];
            return new string(chars);
        }

        private static List<string> Mutations(string[] seeds, ref uint state, string alphabet, int randomCount)
        {
            var inputs = new List<string>(seeds);
            for (int i = 0; i < randomCount; i++)
            {
                int length = (int)Next(ref state, 96);
                inputs.Add(RandomText(ref state, alphabet, length));
            }
            return inputs;
        }

        [Fact]
        public void Json_validate_and_parse_agree_on_deterministic_fuzz_inputs()
        {
            const string alphabet = "{}[]\":,0123456789.eE+-truefalsn \t\n\\";
            var seeds = new[]
            {
                "{}", "[]", "{\"a\":1}", "[1,2,3]", "true", "false", "null", "1e999",
                "{bad}", "{\"a\":", "\"unterminated", "{\"a\":1,\"a\":2}", "[[[[[[[[[[[[[[[["
            };
            uint state = 0x5EED1234u;
            foreach (var input in Mutations(seeds, ref state, alphabet, 600))
            {
                bool valid = false;
                Action validate = () => valid = JsonXmlCore.JsonValidate(input);
                validate.Should().NotThrow($"json input={input}");

                Action parse = () => JsonXmlCore.JsonParse(input);
                if (valid)
                {
                    parse.Should().NotThrow($"valid JSON must parse; input={input}");
                }
                else
                {
                    Exception? ex = Record.Exception(parse);
                    ex.Should().BeAssignableTo<JsonException>(
                        $"invalid JSON must fail with a parse exception; input={input}");
                }
            }
        }

        [Fact]
        public void Xml_validate_and_table_fail_closed_on_deterministic_fuzz_inputs()
        {
            const string alphabet = "<>/=\"'abc ?&;![]-0123456789\t\n";
            var seeds = new[]
            {
                "<a/>", "<r><a>1</a></r>", "<a><b>", "<!DOCTYPE x [<!ENTITY e \"x\">]><x>&e;</x>",
                "<a><!-- c --><b/></a>"
            };
            uint state = 0xBADC0DEu;
            foreach (var input in Mutations(seeds, ref state, alphabet, 600))
            {
                bool valid = false;
                Action validate = () => valid = JsonXmlCore.XmlValidate(input);
                validate.Should().NotThrow($"xml input={input}");

                if (valid)
                {
                    Action table = () => JsonXmlCore.XmlToTable(input);
                    table.Should().NotThrow($"valid short XML must not throw; input={input}");
                }
                else
                {
                    JsonXmlCore.XmlToTable(input).Should().BeNull($"invalid XML must fail closed; input={input}");
                    JsonXmlCore.XmlXPath(input, "//*").Should().BeEmpty($"invalid XML must not expose nodes; input={input}");
                }
            }
        }

        [Fact]
        public void Sql_random_mutations_raise_only_contract_exceptions()
        {
            var data = new object[,] { { "Name", "Age" }, { "Alice", 30.0 }, { "Bob", 41.0 } };
            var templates = new[]
            {
                "SELECT ", "SELECT * FROM data", "SELECT Name FROM data WHERE Age > ",
                "WITH x AS (SELECT 1) SELECT * FROM x"
            };
            var fragments = new[]
            {
                "*", " ", "1", "'x'", "FROM data", "WHERE Age > 30", "ORDER BY Name", "LIMIT 2",
                "--c\n", "/*c*/", ";", "DROP", "TABLE", "DELETE", "REPLACE", "INTO", "RECURSIVE",
                "PRAGMA", "ATTACH", "(", ")", ",", "Name", "Age", "NULL", "0x10", "||"
            };
            uint state = 0x51A1F00Du;
            for (int i = 0; i < 250; i++)
            {
                var parts = new List<string> { templates[(int)Next(ref state, (uint)templates.Length)] };
                int extra = (int)Next(ref state, 4);
                for (int j = 0; j < extra; j++)
                {
                    parts.Add(fragments[(int)Next(ref state, (uint)fragments.Length)]);
                }
                string sql = string.Join(" ", parts);

                Exception? ex = Record.Exception(() => SqlCore.SqlQuery(data, sql, budgetMs: 50));
                if (ex is not null)
                {
                    (ex is ArgumentException || ex is DbException)
                        .Should().BeTrue($"unexpected SQL exception {ex.GetType().Name}: {ex.Message}; sql={sql}");
                }
            }
        }
    }
}
