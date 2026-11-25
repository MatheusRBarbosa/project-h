namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 001, "Language rules" R1 to R11. The acceptance criteria are examples of these rules; the programs
/// here are other examples of the same rules, written during VERIFY to reach what the criteria do not:
/// the other side of a rule, the same rule in another position, two rules meeting in one program.
/// Each test is named after the rule it reads from. Nothing here covers what the spec lists under
/// "Not defined by this spec".
/// </summary>
public class LanguageRulesTests
{
    private const ScriptErrorKind Lex = ScriptErrorKind.Lex;
    private const ScriptErrorKind Parse = ScriptErrorKind.Parse;
    private const ScriptErrorKind Runtime = ScriptErrorKind.Runtime;

    /// <summary>"Parse or Runtime": the rule says it is an error but not which kind.</summary>
    private static readonly ScriptErrorKind? AnyKind = null;

    private static readonly string[] Nothing = [];

    private static RunOutcome Prints(string source, params string[] expected)
        => Script.Run(source).ShouldSucceedPrinting(expected);

    /// <summary>
    /// The run fails as stated and, as R10 asks of every error, Line and Column are 1 or more and Message
    /// is a non-empty text without the file name.
    /// </summary>
    private static RunOutcome Fails(
        string source,
        ScriptErrorKind? kind,
        int? line,
        int? column = null,
        string[]? message = null,
        string[]? prints = null,
        ScriptOptions? options = null)
    {
        var outcome = Script.Run(source, options).ShouldFail(kind, line, column, message, prints);

        var problems = new List<string>();
        var error = outcome.Result!.Error!;
        if (error.Column < 1)
        {
            problems.Add($"Expected Error.Column >= 1, but it is {error.Column}.");
        }

        if (string.IsNullOrEmpty(error.Message))
        {
            problems.Add("Expected Error.Message not to be empty.");
        }
        else if (error.Message.Contains("main.ai", StringComparison.Ordinal))
        {
            problems.Add("Expected Error.Message not to contain \"main.ai\".");
        }

        return outcome.Verify(problems);
    }

    private static string Words(params string[] words) => string.Join(" ", words);

    // ---- R1. Source text ----

    [Theory]
    [InlineData("print(1,\n2)")]
    [InlineData("var x = (1 +\n2)")]
    [InlineData("var x = 1 +\n    2")]
    [InlineData("print(\n1)")]
    public void R1_a_statement_cannot_continue_on_the_next_line_not_even_inside_parentheses(string source)
    {
        Fails(source, Parse, line: 1, prints: Nothing);
    }

    [Fact]
    public void R1_blank_space_only_and_comment_lines_are_ignored_with_windows_line_endings_too()
    {
        const string source =
            "print(1)\r\n\r\n   \r\n\t\r\n# c\r\nif true:\r\n\r\n    # c\r\n    print(2)\r\n\r\nprint(3)\r\n";

        Prints(source, "1", "2", "3");
    }

    [Fact]
    public void R1_trailing_spaces_and_tabs_are_ignored()
    {
        const string source = "var x = 1 \t \nif x == 1:  \t\n    print(x)\t\nprint(\"end\")   ";

        Prints(source, "1", "end");
    }

    [Fact]
    public void R1_a_comment_may_end_any_line_and_a_hash_inside_a_string_is_text()
    {
        var source = Script.Listing(
            "var x = 1# no space before the comment",
            "if x == 2:  # after a header",
            "    print(x)#c",
            "else:# after else",
            "    print('else')",
            "while x < 2:     # after while",
            "    x = x + 1    # after an assignment",
            "for i in range(1): # after for",
            """    print('#', "#")   # '#' "#" in a comment""");

        Prints(source, "else", "# #");
    }

    [Fact]
    public void R1_spaces_between_tokens_are_not_needed_and_tabs_work_like_spaces()
    {
        const string source =
            "var x=1+2*3\nprint(x,x==7,-x,(x)%4)\nif(x>=7):\n    print('ok')\nvar\ty\t=\t2\nprint(  y  ,\ty )";

        Prints(source, "7 true -7 3", "ok", "2 2");
    }

    [Fact]
    public void R1_names_and_keywords_are_case_sensitive()
    {
        var source = Script.Listing(
            "var value = 1",
            "var Value = 2",
            "var VALUE = 3",
            "var If = 4",
            "var TRUE = 5",
            "var Null = 6",
            "var Var = 7",
            "var _ = 8",
            "var __a_1 = 9",
            "print(value, Value, VALUE, If, TRUE, Null, Var, _, __a_1)");

        Prints(source, "1 2 3 4 5 6 7 8 9");
    }

    [Fact]
    public void R1_error_lines_count_every_line_of_the_text()
    {
        const string source = "\r\n# c\r\n\r\n   \r\nprint(1)\r\n\r\n  # c\r\nprint(missing)\r\n";

        Fails(source, Runtime, line: 8, column: 7, message: ["missing"], prints: ["1"]);
    }

    // ---- R2. Words ----

    // The `function` and `return` rows of this theory moved to spec 004's tests (FunctionRulesTests F11, and
    // AC-28, AC-36 and AC-37 in FunctionFailingPrograms): spec 004 makes those two words working keywords,
    // so they no longer say "not supported yet".
    // The `class` rows moved to spec 005's tests (ClassRulesTests, C11), at the same positions: spec 005 makes
    // `class` a working keyword, so in main.ai it is still a Parse error at `class` but no longer says
    // "not supported yet".
    [Theory]
    [InlineData("print(break)", "break", 1, 7)]
    [InlineData("if continue:\n    print(1)", "continue", 1, 4)]
    [InlineData("for i in range(3):\n    print(i)\nbreak", "break", 3, 1)]
    [InlineData("if true:\n    print(1)\nelse:\n    continue", "continue", 4, 5)]
    [InlineData("break", "break", 1, 1)]
    [InlineData("continue", "continue", 1, 1)]
    [InlineData("var break = 1", "break", 1, 5)]
    [InlineData("var continue = 1", "continue", 1, 5)]
    [InlineData("for break in range(3):\n    print(1)", "break", 1, 5)]
    [InlineData("continue = 1", "continue", 1, 1)]
    [InlineData("var x = 1\nx = 1 break", "break", 2, 7)]
    [InlineData("while true break:\n    print(1)", "break", 1, 12)]
    public void R2_a_reserved_word_anywhere_is_a_parse_error_that_says_not_supported_yet(
        string source, string word, int line, int column)
    {
        Fails(source, Parse, line, column, message: [word, "not supported yet"], prints: Nothing);
    }

    [Theory]
    [InlineData("if = 1")]
    [InlineData("true = 1")]
    [InlineData("null = 1")]
    [InlineData("not = 1")]
    [InlineData("in = 1")]
    [InlineData("var = 1")]
    [InlineData("and = 1")]
    [InlineData("while = 1")]
    [InlineData("for = 1")]
    [InlineData("else = 1")]
    [InlineData("var var = 1")]
    [InlineData("var null = 1")]
    [InlineData("var not = 1")]
    [InlineData("var and = 1")]
    [InlineData("var or = 1")]
    [InlineData("var elif = 1")]
    [InlineData("var else = 1")]
    [InlineData("var while = 1")]
    [InlineData("var for = 1")]
    [InlineData("var false = 1")]
    [InlineData("for if in range(3):\n    print(1)")]
    [InlineData("for true in range(3):\n    print(1)")]
    [InlineData("for in in range(3):\n    print(1)")]
    [InlineData("for var in range(3):\n    print(1)")]
    public void R2_a_keyword_cannot_be_a_variable_name(string source)
    {
        Fails(source, Parse, line: 1, prints: Nothing);
    }

    [Fact]
    public void R2_words_inside_strings_and_comments_are_plain_text()
    {
        var source = Script.Listing(
            """print("class return break", 'function continue')  # function class return""",
            "# break",
            """print("var if else")""");

        Prints(source, "class return break function continue", "var if else");
    }

    [Fact]
    public void R2_only_the_whole_word_is_a_keyword()
    {
        var names = new[]
        {
            "variable", "iff", "elif_", "elsewhere", "whiled", "forest", "index", "android", "orange", "nothing",
            "trueish", "falsey", "nullable", "functional", "classy", "returned", "breaker", "continued",
            "printer", "ranger", "in2", "_if",
        };

        var lines = names.Select((name, i) => $"var {name} = {i + 1}").ToList();
        lines.Add($"print({string.Join(" + ", names)})");

        Prints(Script.Listing([.. lines]), "253"); // 1 + 2 + … + 22
    }

    // ---- R3. Values ----

    [Fact]
    public void R3_every_escape_works_in_both_quote_styles()
    {
        // The program text holds the escapes: \" inside single quotes, \' inside double quotes, \t, \n and \\.
        var source = Script.Listing(
            """print('say \"hi\"', "it\'s")""",
            """print('a\tb', "a\tb")""",
            """print('a\nb' == "a\nb", 'a\\b' == "a\\b", '\'' == "'", "\"" == '"')""");

        Prints(source, "say \"hi\" it's", "a\tb a\tb", "true true true true");
    }

    [Fact]
    public void R3_an_escaped_backslash_does_not_start_another_escape()
    {
        var source = Script.Listing(
            """print("C:\\new\\table")""",
            """print("\\\\", "\\", "a\\")""",
            """print('\\\'', "\\\"")""",
            """print("\\n" == "\n", "\\" + "n" == "\\n")""");

        Prints(source, @"C:\new\table", @"\\ \ a\", @"\' \""", "false true");
    }

    [Fact]
    public void R3_empty_strings()
    {
        var source = Script.Listing(
            """print("", '')""",
            """print("" == '', "" + "", not "")""",
            """print("" + "a" + '')""");

        Prints(source, " ", "true  true", "a");
    }

    [Theory]
    [InlineData("""print("\a")""")]
    [InlineData("""print("\0")""")]
    [InlineData("""print("\r")""")]
    [InlineData("""print("\u0041")""")]
    [InlineData("""print("\x41")""")]
    [InlineData("""print("\ ")""")]
    [InlineData("""print("\N")""")]
    [InlineData("""print("\T")""")]
    [InlineData("""print('\q')""")]
    [InlineData("""print("ok", "\(")""")]
    public void R3_any_other_escape_is_a_lex_error(string line)
    {
        Fails(Script.Joined("""print("before")""", line), Lex, line: 2, prints: Nothing);
    }

    [Theory]
    [InlineData("""print("abc\")""")]
    [InlineData("""print('abc\')""")]
    [InlineData("print(\"abc\r\nprint(1)")]
    [InlineData("var s = 'abc")]
    public void R3_a_string_must_be_closed_on_its_line(string source)
    {
        // An escaped quote does not close the string, so the first two are still open at the end of the line.
        var column = source.IndexOfAny(['"', '\'']) + 1;

        Fails(source, Lex, line: 1, column, prints: Nothing);
    }

    [Fact]
    public void R3_a_backslash_at_the_end_of_the_line_does_not_carry_the_string_to_the_next_line()
    {
        Fails("print(\"abc\\\ndef\")", Lex, line: 1, prints: Nothing);
    }

    [Fact]
    public void R3_a_string_keeps_its_characters_as_they_are()
    {
        var source = Script.Listing(
            """print("ação ✓ 😀", '{};@&|$?')""",
            "print(\"tab\there\", '  two  spaces  ')");

        Prints(source, "ação ✓ 😀 {};@&|$?", "tab\there   two  spaces  ");
    }

    // ---- R4. Text form of a value ----

    [Fact]
    public void R4_negative_zero_prints_0()
    {
        var source = Script.Listing(
            "print(-0, -0.0, 0 / -5, -0 * 3)",
            "print(-6 % 3, 6 % -3, 0 % -3)",
            """print("z" + -0, "" + 0 * -1)""");

        Prints(source, "0 0 0 0", "0 0 0", "z0 0");
    }

    [Fact]
    public void R4_whole_results_print_without_a_decimal_part()
    {
        Prints(
            Script.Listing("print(0.5 + 0.5, 1.5 * 2, 7.5 / 2.5, 4.0, -8 / 2, 1000000 * 1000, 123456789012345)"),
            "1 3 3 4 -4 1000000000 123456789012345");
    }

    [Fact]
    public void R4_other_values_print_in_the_shortest_form_that_reads_back_as_the_same_number()
    {
        var source = Script.Listing(
            "print(1 / 3, 2 / 3, 1 / 8, 100 / 3)",
            "print(0.1 * 3, 1.1 * 1.1, -1 / 3, 123456.789)",
            "print(0.1 + 0.7, 4.35 * 100, 1 - 0.9)");

        Prints(
            source,
            "0.3333333333333333 0.6666666666666666 0.125 33.333333333333336",
            "0.30000000000000004 1.2100000000000002 -0.3333333333333333 123456.789",
            "0.7999999999999999 434.99999999999994 0.09999999999999998");
    }

    [Fact]
    public void R4_small_numbers_print_with_digits_only_the_way_a_number_is_written_in_a_program()
    {
        // R3: a number is digits with an optional fraction, so "1E-05" would not read back as a number.
        var source = Script.Listing(
            "print(0.00001, 1 / 1000000, 0.000012345, -0.00001)",
            "print(0.00001 == 1 / 100000, 1 / 1000000 == 0.000001)");

        Prints(source, "0.00001 0.000001 0.000012345 -0.00001", "true true");
    }

    [Fact]
    public void R4_plus_with_a_string_uses_the_same_text_form_as_print()
    {
        var source = Script.Listing(
            """print("" + 3.0, "" + 7 / 2, "" + true, "" + null, "" + -4, "" + (0.1 + 0.2), 2.50 + "")""",
            """print(3.0, 7 / 2, true, null, -4, 0.1 + 0.2, 2.50)""");

        const string line = "3 3.5 true null -4 0.30000000000000004 2.5";
        Prints(source, line, line);
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("sv-SE")]
    [InlineData("tr-TR")]
    [InlineData("ar-SA")]
    [InlineData("fr-FR")]
    public void R4_numbers_are_written_the_same_in_every_language_of_the_computer(string culture)
    {
        // sv-SE writes the minus sign as another character, fr-FR groups thousands with a space,
        // tr-TR changes the case of i, ar-SA has its own digits: none of it may reach the output.
        var source = Script.Listing(
            """print(-4, 1 - 1.5, "" + -0.5, 1234567.5, 2.50, 1 / 8)""",
            "var i = 2.5",
            "if i == 5 / 2:",
            "    print(\"in\", i)");

        Script.RunWithCulture(culture, source)
            .ShouldSucceedPrinting("-4 -0.5 -0.5 1234567.5 2.5 0.125", "in 2.5");
    }

    // ---- R5. Operators ----

    [Fact]
    public void R5_or_binds_looser_than_and()
    {
        Prints(
            Script.Listing("print(false and false or true, true or true and false, 1 or 2 and 3, 0 and 1 or 2, 0 or 1 and 2)"),
            "true true 1 2 2");
    }

    [Fact]
    public void R5_not_binds_looser_than_comparison_and_tighter_than_and()
    {
        var source = Script.Listing(
            """print(not 1 < 2, not "a" == "b", not 1 != 1)""",
            "print(not true or true, not false and false, not true and false)",
            """print(not not 1, not not "", not not not 0)""");

        Prints(source, "false true true", "true false false", "true false true");
    }

    [Fact]
    public void R5_comparison_binds_looser_than_arithmetic()
    {
        Prints(
            Script.Listing("print(1 + 2 < 2 * 2, 2 * 3 == 6, 10 - 4 >= 3 + 3, 7 % 4 != 3, 1 < 2 and 2 < 3, -1 < 0)"),
            "true true true false true true");
    }

    [Fact]
    public void R5_unary_minus_binds_tighter_than_every_binary_operator()
    {
        Prints(
            Script.Listing("print(-2 * -3, --2, - 2, 2 * -3, 10 - -2 * 3, -2 + 5, -(-2), 2--2, -2 / 4, ---1)"),
            "6 2 -2 -6 16 3 2 4 -0.5 -1");
    }

    [Fact]
    public void R5_binary_operators_group_left_to_right()
    {
        Prints(
            Script.Listing("print(2 - 3 + 4, 8 / 4 * 2, 7 % 4 % 2, 100 / 10 / 5, 10 % 4 * 2, 2 * 10 % 4, 1 - 2 - 3 - 4, 2 * 3 / 4 * 2)"),
            "3 4 1 2 4 0 -8 3");
    }

    [Fact]
    public void R5_parentheses_group()
    {
        Prints(
            Script.Listing("print((1 + 2) * (3 + 4), ((2)), (1 < 2) == true, not (true or true), -(1 + 2) * 2, (1 < 2) and (2 < 3), 2 * (3 + (4 - 1)), 10 - (4 - 3))"),
            "21 2 true false -6 true 12 9");
    }

    [Fact]
    public void R5_equality_compares_values_of_the_same_kind_only()
    {
        var source = Script.Listing(
            "print(true == true, false == false, true == false, true != false, true != true)",
            """print(null != null, null != 0, null == "", null == 0, 0 == "", false == "", true == 1, "1" == 1, "true" == true, "null" == null)""",
            """print(1 != "1", "a" != "a", "a" != "b", 2 != 2, 2 != 3, 0.5 == 1 / 2, 0 == -0, "" == '')""",
            """print("abc" == "abc", "abc" == "abd", "abc" == "ab", "a" == " a", "é" == "e", "A" != "a")""");

        Prints(
            source,
            "true true false true false",
            "false true false false false false false false false false",
            "true false true false true true true true",
            "true false false false false true");
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("pt-BR")]
    [InlineData("tr-TR")]
    public void R5_strings_compare_character_by_character_whatever_the_language_of_the_computer(string culture)
    {
        // "é" as one character and as "e" followed by an accent look the same but are not the same characters;
        // neither are "ß" and "ss", nor a text with an invisible character at its end.
        const string source =
            "print(\"é\" == \"é\", \"ß\" == \"ss\", \"a\" == \"a​\", \"I\" == \"i\", \"é\" == \"é\", \"é\" != \"é\")";

        Script.RunWithCulture(culture, source).ShouldSucceedPrinting("false false false false true true");
    }

    [Theory]
    [InlineData("print(1 == 1 == true)")]
    [InlineData("print(1 < 2 == true)")]
    [InlineData("print(1 != 2 != 3)")]
    [InlineData("print(3 > 2 > 1)")]
    [InlineData("print(1 <= 2 >= 1)")]
    [InlineData("print(1 == 2 < 3)")]
    [InlineData("var x = 1 < 2 < 3")]
    [InlineData("if 1 < 2 < 3:\n    print(1)")]
    [InlineData("print(not 1 < 2 < 3)")]
    public void R5_level_4_operators_do_not_chain(string source)
    {
        Fails(source, Parse, line: 1, prints: Nothing);
    }

    [Theory]
    [InlineData("print(true < false)")]
    [InlineData("print(null < 1)")]
    [InlineData("""print(1 >= "1")""")]
    [InlineData("""print("a" <= "a")""")]
    [InlineData("""print("a" > 1)""")]
    [InlineData("print(1 > null)")]
    [InlineData("print(true >= 1)")]
    [InlineData("print((1 < 2) < 3)")]
    [InlineData("print(null <= null)")]
    [InlineData("""print("10" > "9")""")]
    public void R5_ordering_needs_two_numbers(string line)
    {
        Fails(Script.Joined("""print("before")""", line), Runtime, line: 2, prints: ["before"]);
    }

    [Theory]
    [InlineData("print(1 - null)")]
    [InlineData("""print("a" / "b")""")]
    [InlineData("""print("a" % 2)""")]
    [InlineData("print(true * true)")]
    [InlineData("print(null - null)")]
    [InlineData("print(true + false)")]
    [InlineData("print(null + null)")]
    [InlineData("print(true + null)")]
    [InlineData("print(1 + true)")]
    [InlineData("print(1 + null)")]
    [InlineData("print(-true)")]
    [InlineData("print(-null)")]
    [InlineData("""print(2 * "3")""")]
    [InlineData("""print(1 - "1")""")]
    [InlineData("""print(10 / "2")""")]
    [InlineData("""print("a" - "a")""")]
    [InlineData("print(-(1 < 2))")]
    [InlineData("""print(- "5")""")]
    public void R5_arithmetic_needs_two_numbers(string line)
    {
        Fails(Script.Joined("""print("before")""", line), Runtime, line: 2, prints: ["before"]);
    }

    [Fact]
    public void R5_plus_joins_text_when_either_side_is_a_string()
    {
        Prints(
            Script.Listing("""print(1 + "x", "x" + 1, true + "x", "x" + false, null + "x", "x" + null, "a" + "b", 1.5 + "", "x" + -1)"""),
            "1x x1 truex xfalse nullx xnull ab 1.5 x-1");
    }

    [Theory]
    [InlineData("print(1 / (2 - 2))")]
    [InlineData("print(1 % (0 * 5))")]
    [InlineData("print(0 / 0)")]
    [InlineData("print(0 % 0)")]
    [InlineData("print(1 / -0)")]
    [InlineData("print(5 % -0)")]
    [InlineData("print(1 / 0.0)")]
    [InlineData("var x = 0\nvar y = 5 / x")]
    public void R5_a_right_operand_of_zero_for_division_or_remainder_is_a_runtime_error(string source)
    {
        var lastLine = source.Count(c => c == '\n') + 1;

        Fails(source, Runtime, lastLine, prints: Nothing);
    }

    [Fact]
    public void R5_the_remainder_takes_the_sign_of_the_right_operand()
    {
        var source = Script.Listing(
            "print(-7 % -3, 7.5 % -2, -7.5 % 2, 6 % 3, -6 % 3, 6 % -3)",
            "print(-1 % 5, 1 % -5, 5 % 5, 3 % 5, 0 % 5, -0.5 % 1, 3 % -5, -3 % 5)");

        Prints(source, "-1 -0.5 0.5 0 0 0", "4 -4 0 3 0 0.5 -2 2");
    }

    [Fact]
    public void R5_and_and_or_give_back_one_of_their_operands()
    {
        var source = Script.Listing(
            """print("" or "default", "a" and "b", null and 1, "" and 1, false or null, 0 or false, 1 or 2)""",
            """print("x" or 0, 0 and "x", null or false or 0 or "", 1 and 2 and 3, 1 and 0 and 3, "" or 0 or "last")""");

        Prints(
            source,
            Words("default", "b", "null", "", "null", "false", "1"),
            Words("x", "0", "", "3", "0", "last"));
    }

    [Fact]
    public void R5_the_right_side_is_not_evaluated_at_all_when_the_left_side_decides()
    {
        // What is skipped would each be a Runtime error: unknown names, an unknown function, wrong operands.
        Prints(
            Script.Listing("""print(true or missing, false and missing, 1 or nothere(1), 0 and 1 / 0, "" and -"a", "x" or "a" < "b")"""),
            Words("true", "false", "1", "0", "", "x"));
    }

    [Theory]
    [InlineData("print(false or missing)")]
    [InlineData("print(true and missing)")]
    [InlineData("print(0 or 1 / 0)")]
    [InlineData("print(1 and 1 / 0)")]
    [InlineData("""print("" or nothere(1))""")]
    public void R5_the_right_side_is_evaluated_when_the_left_side_does_not_decide(string source)
    {
        Fails(source, Runtime, line: 1, prints: Nothing);
    }

    [Fact]
    public void R5_truthiness_of_every_kind_of_value()
    {
        var source = Script.Listing(
            """print(not -1, not " ", not "0", not 0.0, not 0.5, not false, not (0 * -1), not "false", not null, not 0.0001)""",
            "var n = 3",
            "while n:",
            "    print(n)",
            "    n = n - 1",
            """var s = "x" """,
            "if s and not n:",
            "    print(\"done\")",
            "elif true:",
            "    print(\"not reached\")");

        Prints(source, "false false false true false true true false true false", "3", "2", "1", "done");
    }

    // ---- R6. Variables ----

    [Fact]
    public void R6_a_name_means_the_outer_variable_until_the_var_line_of_the_inner_one()
    {
        var source = Script.Listing(
            "var x = 1",
            "if true:",
            "    print(x)",
            "    x = 5",
            "    var x = 2",
            "    x = 3",
            "    print(x)",
            "print(x)");

        Prints(source, "1", "3", "5");
    }

    [Fact]
    public void R6_var_for_a_name_of_the_same_nested_block_is_a_runtime_error()
    {
        var source = Script.Listing(
            "var y = 0",
            "if true:",
            "    var y = 1",
            "    print(y)",
            "    var y = 2");

        Fails(source, Runtime, line: 5, message: ["y"], prints: ["1"]);
    }

    [Fact]
    public void R6_blocks_next_to_each_other_do_not_share_variables()
    {
        var source = Script.Listing(
            "if true:",
            "    var t = 1",
            "    print(t)",
            "if true:",
            "    var t = 2",
            "    print(t)",
            "if false:",
            "    var u = 1",
            "else:",
            "    var u = 2",
            "    print(u)");

        Prints(source, "1", "2", "2");
    }

    [Fact]
    public void R6_a_variable_of_one_branch_does_not_exist_in_another_branch()
    {
        var source = Script.Listing(
            "var n = 0",
            "while n < 2:",
            "    if n == 0:",
            "        var first = \"set\"",
            "    else:",
            "        print(first)",
            "    n = n + 1");

        Fails(source, Runtime, line: 6, column: 15, message: ["first"], prints: Nothing);
    }

    [Theory]
    [InlineData("var i = 0\nwhile i < 2:\n    if i == 1:\n        print(leftover)\n    var leftover = i\n    i = i + 1", 4)]
    [InlineData("for i in range(2):\n    if i == 1:\n        print(leftover)\n    var leftover = i", 3)]
    public void R6_a_variable_of_one_iteration_is_gone_in_the_next(string source, int line)
    {
        Fails(source, Runtime, line, message: ["leftover"], prints: Nothing);
    }

    [Fact]
    public void R6_var_in_a_loop_body_creates_the_variable_again_on_every_iteration()
    {
        var source = Script.Listing(
            "for i in range(3):",
            "    var square = i * i",
            "    print(square)",
            "    square = 100");

        Prints(source, "0", "1", "4");
    }

    [Fact]
    public void R6_an_assignment_changes_the_variable_through_any_number_of_blocks()
    {
        var source = Script.Listing(
            "var total = 0",
            "for i in range(3):",
            "    if i > 0:",
            "        while total < i * 10:",
            "            total = total + 5",
            "print(total)");

        Prints(source, "20");
    }

    [Theory]
    [InlineData("if true:\n    var y = 1\ny = 2", 3, "y")]
    [InlineData("var i = 0\nwhile i < 1:\n    var inside = 1\n    i = i + 1\nprint(inside)", 5, "inside")]
    [InlineData("x = 1\nvar x = 2", 1, "x")]
    [InlineData("var a = 1\nif a == 1:\n    b = 2", 3, "b")]
    public void R6_a_name_that_does_not_exist_at_that_point_cannot_be_read_or_assigned(string source, int line, string name)
    {
        Fails(source, Runtime, line, message: [name], prints: Nothing);
    }

    [Theory]
    [InlineData("var")]
    [InlineData("var = 1")]
    [InlineData("var x 1")]
    [InlineData("var x == 1")]
    [InlineData("var 1 = 2")]
    [InlineData("""var "x" = 1""")]
    [InlineData("var x, y = 1")]
    [InlineData("var (x) = 1")]
    [InlineData("var x = 1 2")]
    [InlineData("var x = 1\nx = 2 3")]
    [InlineData("var x = 1\nx = ")]
    public void R6_var_and_assignment_need_one_name_and_one_value(string source)
    {
        var lastLine = source.Count(c => c == '\n') + 1;

        Fails(source, Parse, lastLine, prints: Nothing);
    }

    [Fact]
    public void R6_a_variable_created_in_a_loop_body_does_not_change_the_one_the_loop_condition_reads()
    {
        // The body's own `go` hides the outer one inside the body only, so the loop never ends by itself.
        var source = Script.Listing(
            "var go = true",
            "while go:",
            "    var go = false");

        Fails(source, Runtime, line: null, message: ["step limit"], prints: Nothing, options: new ScriptOptions(MaxSteps: 1000));
    }

    // ---- R7. Blocks and indentation ----

    [Fact]
    public void R7_one_line_can_end_several_blocks()
    {
        var source = Script.Listing(
            "if true:",
            "    if true:",
            "        if true:",
            "            print(\"a\")",
            "    print(\"b\")",
            "print(\"c\")");

        Prints(source, "a", "b", "c");
        Prints("if true:\n  if true:\n    print(1)", "1"); // The end of the text ends every block.
    }

    [Theory]
    [InlineData("if true:\n    if true:\n        print(1)\n  print(2)")]
    [InlineData("if true:\n    if true:\n        print(1)\n      print(2)")]
    [InlineData("if true:\n\t\tif true:\n\t\t\t\tprint(1)\n\t\t\tprint(2)")]
    public void R7_a_line_that_ends_a_block_must_line_up_with_an_enclosing_block(string source)
    {
        Fails(source, Parse, line: 4, prints: Nothing);
    }

    [Fact]
    public void R7_elif_and_else_belong_to_the_if_they_line_up_with()
    {
        var source = Script.Listing(
            "var a = 1",
            "if a == 2:",
            "    if true:",
            "        print(\"inner\")",
            "else:",
            "    print(\"outer else\")",
            "if a == 1:",
            "    if a == 2:",
            "        print(\"x\")",
            "    elif a == 1:",
            "        print(\"inner elif\")",
            "    else:",
            "        print(\"inner else\")",
            "elif true:",
            "    print(\"outer elif\")");

        Prints(source, "outer else", "inner elif");
    }

    [Theory]
    [InlineData("if false:\n    print(1)\n    else:\n    print(2)", 3)]
    [InlineData("if true:\n    print(1)\nprint(2)\nelse:\n    print(3)", 4)]
    [InlineData("if true:\n    print(1)\nelse:\n    print(2)\nelse:\n    print(3)", 5)]
    [InlineData("if true:\n    print(1)\nelse:\n    print(2)\nelif true:\n    print(3)", 5)]
    [InlineData("while false:\n    print(1)\nelse:\n    print(2)", 3)]
    [InlineData("for i in range(1):\n    print(1)\nelif true:\n    print(2)", 3)]
    [InlineData("if false:\n    print(1)\nelse true:\n    print(2)", 3)]
    [InlineData("if false:\n    print(1)\nelif:\n    print(2)", 3)]
    [InlineData("if:\n    print(1)", 1)]
    public void R7_elif_and_else_only_follow_the_block_of_an_if(string source, int line)
    {
        Fails(source, Parse, line, prints: Nothing);
    }

    [Theory]
    [InlineData("if true:\n    while false:\n    print(1)", 2)]
    [InlineData("for i in range(3):\nprint(i)", 1)]
    [InlineData("if false:\n    print(1)\nelif true:\nprint(2)", 3)]
    [InlineData("if true:\n    print(1)\nelse:", 3)]
    [InlineData("for i in range(3):", 1)]
    [InlineData("if true:\n\n\n# c\n", 1)]
    [InlineData("var a = 1\nwhile a < 1:\n\n    # nothing\n\nprint(a)", 2)]
    [InlineData("if true:\n    if true:\nprint(1)", 2)]
    [InlineData("print(1)\nif true:\r\n\r\nprint(2)\r\n", 2)]
    public void R7_a_missing_block_is_reported_on_the_line_of_its_header(string source, int line)
    {
        Fails(source, Parse, line, prints: Nothing);
    }

    [Theory]
    [InlineData("while true: x = 1", 1)]
    [InlineData("if false:\n    print(1)\nelse: print(2)", 3)]
    [InlineData("for i in range(3): print(i)", 1)]
    [InlineData("if false:\n    print(1)\nelif true: print(2)", 3)]
    [InlineData("if true::\n    print(1)", 1)]
    [InlineData("while true\n    print(1)", 1)]
    [InlineData("for i in range(3)\n    print(i)", 1)]
    [InlineData("if false:\n    print(1)\nelse\n    print(2)", 3)]
    [InlineData("if false:\n    print(1)\nelif true\n    print(2)", 3)]
    [InlineData("print(1):", 1)]
    [InlineData("var x = 1:", 1)]
    [InlineData("var x = 1\nx = 2:", 2)]
    public void R7_a_header_ends_with_one_colon_and_only_a_header_has_one(string source, int line)
    {
        Fails(source, Parse, line, prints: Nothing);
    }

    [Fact]
    public void R7_the_width_of_the_indentation_may_differ_from_block_to_block()
    {
        const string spaces =
            "if true:\n  print(\"a\")\nif true:\n        print(\"b\")\nif false:\n   print(\"c\")\nelse:\n      print(\"d\")";
        const string tabs = "if true:\n\t\tprint(1)\n\t\tif true:\n\t\t\tprint(2)\nprint(3)";

        Prints(spaces, "a", "b", "d");
        Prints(tabs, "1", "2", "3");
    }

    [Theory]
    [InlineData("if true:\n    print(\"a\")\nif true:\n\tprint(\"b\")", 4)]
    [InlineData("if true:\n\t print(1)", 2)]
    [InlineData("if true:\n    if true:\n    \tprint(1)", 3)]
    [InlineData("if true:\n\tif true:\n\t    print(1)", 3)]
    [InlineData("if true:\n    print(1)\nwhile false:\n    print(2)\nfor i in range(1):\n\t\t\t\tprint(3)", 6)]
    public void R7_spaces_and_tabs_cannot_both_indent_one_file_whichever_comes_first(string source, int line)
    {
        Fails(source, Parse, line, prints: Nothing);
    }

    [Fact]
    public void R7_a_comment_line_does_not_decide_between_spaces_and_tabs()
    {
        // The first indented line is a comment indented with a tab; the statements are indented with spaces.
        const string source = "if true:\n\t# a comment indented with a tab\n    print(1)\nif true:\n \t \n    print(2)";

        Prints(source, "1", "2");
    }

    // ---- R8. Control flow ----

    [Fact]
    public void R8_conditions_after_the_first_truthy_one_are_not_checked()
    {
        var source = Script.Listing(
            "if true:",
            "    print(\"a\")",
            "elif 1 / 0:",
            "    print(\"b\")",
            "elif missing:",
            "    print(\"c\")",
            "else:",
            "    print(\"d\")",
            "if 0:",
            "    print(\"e\")",
            "elif \"yes\":",
            "    print(\"f\")",
            "elif nothere():",
            "    print(\"g\")");

        Prints(source, "a", "f");
    }

    [Fact]
    public void R8_conditions_are_checked_in_order_until_one_is_truthy()
    {
        var source = Script.Listing(
            "print(\"start\")",
            "if false:",
            "    print(\"a\")",
            "elif 1 / 0:",
            "    print(\"b\")",
            "else:",
            "    print(\"c\")");

        Fails(source, Runtime, line: 4, prints: ["start"]);
    }

    [Fact]
    public void R8_no_block_runs_when_no_condition_is_truthy_and_there_is_no_else()
    {
        var source = Script.Listing(
            "if false:",
            "    print(1)",
            "elif 0:",
            "    print(2)",
            "elif \"\":",
            "    print(3)",
            "elif null:",
            "    print(4)",
            "print(\"end\")");

        Prints(source, "end");
    }

    [Fact]
    public void R8_while_checks_its_condition_before_every_iteration()
    {
        var source = Script.Listing(
            "var n = 2",
            "while 10 / n > 0:",
            "    print(n)",
            "    n = n - 1",
            "print(\"not reached\")");

        Fails(source, Runtime, line: 2, prints: ["2", "1"]);
    }

    [Theory]
    [InlineData("for i in range(-3, -1):", new[] { "-3", "-2" })]
    [InlineData("for i in range(4 / 2):", new[] { "0", "1" })]
    [InlineData("for i in range(3.0):", new[] { "0", "1", "2" })]
    [InlineData("for i in range(0.5 + 0.5, 1.5 * 2):", new[] { "1", "2" })]
    [InlineData("for i in range(-2, 0):", new[] { "-2", "-1" })]
    [InlineData("for i in range(0, 0):", new string[0])]
    [InlineData("for i in range(-5, -5):", new string[0])]
    [InlineData("for i in range(1, -1):", new string[0])]
    [InlineData("for i in range(-0):", new string[0])]
    [InlineData("for i in range(7 % 4, 10 - 5):", new[] { "3", "4" })]
    public void R8_range_counts_whole_numbers_from_any_expression(string header, string[] prints)
    {
        Prints(Script.Listing(header, "    print(i)"), prints);
    }

    [Fact]
    public void R8_range_takes_its_bounds_from_variables_and_the_loop_variable_is_a_number()
    {
        var source = Script.Listing(
            "var a = 2",
            "var b = 4",
            "for i in range(a, b):",
            "    print(i + 0.5, i == a, \"n\" + i)");

        Prints(source, "2.5 true n2", "3.5 false n3");
    }

    [Theory]
    [InlineData("for i in range(1, 2.5):")]
    [InlineData("for i in range(null):")]
    [InlineData("for i in range(true):")]
    [InlineData("""for i in range("a", 2):""")]
    [InlineData("""for i in range(1, "b"):""")]
    [InlineData("for i in range(0.5, 3):")]
    [InlineData("for i in range(1 / 3):")]
    [InlineData("for i in range(1, 2, 3, 4):")]
    [InlineData("for i in range(false, 3):")]
    [InlineData("for i in range(1, null):")]
    public void R8_range_arguments_that_are_not_one_or_two_whole_numbers_are_a_runtime_error(string header)
    {
        var source = Script.Listing("""print("before")""", header, "    print(i)");

        Fails(source, Runtime, line: 2, prints: ["before"]);
    }

    [Fact]
    public void R8_the_loop_variable_does_not_exist_after_a_loop_that_did_not_run()
    {
        Fails(Script.Listing("for k in range(0):", "    print(k)", "print(k)"), Runtime, line: 3, message: ["k"], prints: Nothing);
    }

    [Fact]
    public void R8_a_loop_inside_a_loop_may_reuse_the_name_of_the_outer_loop_variable()
    {
        var source = Script.Listing(
            "for i in range(2):",
            "    for i in range(3):",
            "        print(\"in\", i)",
            "    print(\"out\", i)");

        Prints(source, "in 0", "in 1", "in 2", "out 0", "in 0", "in 1", "in 2", "out 1");
    }

    [Theory]
    [InlineData("print(range(3))", 1)]
    [InlineData("range(3)", 1)]
    [InlineData("var x = 1 + range(2)", 1)]
    [InlineData("if range(3):\n    print(1)", 1)]
    [InlineData("while range(1):\n    print(1)", 1)]
    [InlineData("var x = range", 1)]
    [InlineData("print(range)", 1)]
    [InlineData("var x = 0\nx = range(1, 2)", 2)]
    [InlineData("for i in range(range(2)):\n    print(i)", 1)]
    public void R8_range_anywhere_but_in_a_for_header_is_an_error(string source, int line)
    {
        Fails(source, AnyKind, line, prints: Nothing);
    }

    [Theory]
    [InlineData("for i in range:")]
    [InlineData("for i in range 3:")]
    [InlineData("""for i in "abc":""")]
    [InlineData("for i in (range(3)):")]
    [InlineData("for i in range(3) + 1:")]
    [InlineData("for i in 3 + range(3):")]
    [InlineData("for i in true:")]
    [InlineData("for i in null:")]
    [InlineData("for i in -range(3):")]
    [InlineData("for i in not range(3):")]
    [InlineData("for i in 3, 4:")]
    [InlineData("for i in:")]
    [InlineData("for i in in range(3):")]
    public void R8_for_in_followed_by_something_that_is_not_a_range_call_is_an_error(string header)
    {
        Fails(Script.Listing(header, "    print(i)"), AnyKind, line: 1, prints: Nothing);
    }

    [Theory]
    [InlineData("for in range(3):")]
    [InlineData("for i, j in range(3):")]
    [InlineData("for:")]
    [InlineData("for i:")]
    [InlineData("for 1 in range(3):")]
    [InlineData("for i = 0 in range(3):")]
    [InlineData("for (i) in range(3):")]
    public void R8_a_for_header_is_for_NAME_in_range(string header)
    {
        Fails(Script.Listing(header, "    print(1)"), Parse, line: 1, prints: Nothing);
    }

    [Fact]
    public void R8_whole_programs_fizz_buzz()
    {
        var source = Script.Listing(
            "for n in range(1, 16):",
            "    if n % 15 == 0:",
            "        print(\"FizzBuzz\")",
            "    elif n % 3 == 0:",
            "        print(\"Fizz\")",
            "    elif n % 5 == 0:",
            "        print(\"Buzz\")",
            "    else:",
            "        print(n)");

        Prints(
            source,
            "1", "2", "Fizz", "4", "Buzz", "Fizz", "7", "8", "Fizz", "Buzz", "11", "Fizz", "13", "14", "FizzBuzz");
    }

    [Fact]
    public void R8_whole_programs_fibonacci_collatz_and_text_building()
    {
        var source = Script.Listing(
            "var a = 0",
            "var b = 1",
            "var line = \"\"",
            "for i in range(10):",
            "    line = line + a",
            "    if i < 9:",
            "        line = line + \",\"",
            "    var next = a + b",
            "    a = b",
            "    b = next",
            "print(line)",
            "",
            "var n = 6",
            "var steps = 0",
            "while n != 1:",
            "    if n % 2 == 0:",
            "        n = n / 2",
            "    else:",
            "        n = 3 * n + 1",
            "    steps = steps + 1",
            "print(steps, n)",
            "",
            "for row in range(1, 4):",
            "    var stars = ''",
            "    for col in range(row):",
            "        stars = stars + '*'",
            "    print(stars)");

        Prints(source, "0,1,1,2,3,5,8,13,21,34", "8 1", "*", "**", "***");
    }

    // ---- R9. Builtin functions ----

    [Fact]
    public void R9_each_print_is_one_WriteLine_call_whatever_its_text()
    {
        // The program text holds the escape \n; the strings passed to WriteLine hold a real line feed.
        var source = Script.Listing(
            """print("a\nb", "c\n")""",
            """print("")""",
            """print(" ")""",
            """print("\n")""");

        Prints(source, "a\nb c\n", "", " ", "\n");
    }

    [Theory]
    [InlineData("var f = 1\nf(2)", 2, 1, "f")]
    [InlineData("var x = 1 + compute(2)", 1, 13, "compute")]
    [InlineData("if check(1):\n    print(1)", 1, 4, "check")]
    [InlineData("print(len(\"abc\"))", 1, 7, "len")]
    [InlineData("if true:\n    pritn(1)", 2, 5, "pritn")]
    [InlineData("PRINT(1)", 1, 1, "PRINT")]
    [InlineData("for i in range(1):\n    Range(3)", 2, 5, "Range")]
    public void R9_calling_a_name_that_is_not_a_builtin_is_a_runtime_error_with_the_name(
        string source, int line, int column, string name)
    {
        Fails(source, Runtime, line, column, message: [name], prints: Nothing);
    }

    [Fact]
    public void R9_what_was_printed_before_an_unknown_function_stays()
    {
        Fails(Script.Listing("""print("a")""", "print(str(1))"), Runtime, line: 2, column: 7, message: ["str"], prints: ["a"]);
    }

    [Fact]
    public void R9_a_line_that_is_never_reached_cannot_fail_at_run_time()
    {
        var source = Script.Listing(
            "if false:",
            "    nothere(1)",
            "    print(missing)",
            "    var x = 1 / 0",
            "    for i in range(\"a\"):",
            "        missing = 1",
            "while false:",
            "    print(-\"a\")",
            "print(\"ok\")");

        Prints(source, "ok");
    }

    [Theory]
    [InlineData("print(1,, 2)")]
    [InlineData("print(,1)")]
    [InlineData("print(1 2)")]
    [InlineData("print(1")]
    [InlineData("print 1")]
    [InlineData("print)")]
    [InlineData("print(1))")]
    [InlineData("print((1)")]
    [InlineData("print(1) print(2)")]
    [InlineData("var x = ()")]
    [InlineData("print(1)(2)")]
    public void R9_a_call_is_a_name_and_its_values_in_one_pair_of_parentheses(string source)
    {
        Fails(source, Parse, line: 1, prints: Nothing);
    }

    // ---- R10. Errors ----

    [Theory]
    [InlineData("var x = 1 $ 2", 11)]
    [InlineData("print(1) ?", 10)]
    [InlineData("var a = [1]", 9)]
    [InlineData("var x = 1 ^ 2", 11)]
    [InlineData("var x = ~1", 9)]
    [InlineData("print(1 | 2)", 9)]
    [InlineData("var x = 1 & 2", 11)]
    [InlineData("var x = `a`", 9)]
    [InlineData("var x = 1 \\ 2", 11)]
    [InlineData("x = {}", 5)]
    [InlineData("print(“hi”)", 7)]
    [InlineData("print(1) ;", 10)]
    [InlineData("var x = 1 § 2", 11)]
    [InlineData("print(1)}", 9)]
    public void R10_a_character_the_language_does_not_use_is_a_lex_error_at_that_character(string line, int column)
    {
        Fails(Script.Joined("""print("before")""", line), Lex, line: 2, column, prints: Nothing);
    }

    [Fact]
    public void R10_those_characters_are_text_inside_strings_and_comments()
    {
        Prints(
            Script.Listing("""print("; { } & | @ $ ? [ ] ^ ~ !", '`')  # ; { } & | @ $ ? ! \ " ' [ ]"""),
            "; { } & | @ $ ? [ ] ^ ~ ! `");
    }

    [Fact]
    public void R10_a_lex_error_stops_everything_even_in_a_block_that_would_not_run()
    {
        var source = Script.Listing(
            "print(\"before\")",
            "if false:",
            "    var x = 1 @ 2",
            "print(\"after\")");

        Fails(source, Lex, line: 3, column: 15, prints: Nothing);
    }

    [Theory]
    [InlineData("print(\"a\")\nprint(1 / 0)\nvar x =", ScriptErrorKind.Parse, 3)]
    [InlineData("print(\"a\")\nprint(1 / 0)\nbreak", ScriptErrorKind.Parse, 3)]
    [InlineData("print(\"a\")\nprint(missing)\n    print(2)", ScriptErrorKind.Parse, 3)]
    [InlineData("print(\"a\")\nprint(1 / 0)\nprint(\"abc)", ScriptErrorKind.Lex, 3)]
    [InlineData("print(\"a\")\nnothere()\nvar x = 1 ; 2", ScriptErrorKind.Lex, 3)]
    public void R10_with_a_lex_or_parse_error_nothing_runs_not_even_the_lines_before_it(
        string source, ScriptErrorKind kind, int line)
    {
        Fails(source, kind, line, prints: Nothing);
    }

    [Theory]
    [InlineData("print(missing1)\nprint(missing2)", ScriptErrorKind.Runtime, 1, 7, "missing1")]
    [InlineData("var x = 1 @ 2\nvar y = 1 $ 2", ScriptErrorKind.Lex, 1, 11, null)]
    [InlineData("print(1)\nvar x =\nvar y =", ScriptErrorKind.Parse, 2, null, null)]
    public void R10_only_the_first_error_is_reported(string source, ScriptErrorKind kind, int line, int? column, string? message)
    {
        Fails(source, kind, line, column, message is null ? null : [message]);
    }

    // ---- R11. Step limit ----

    [Fact]
    public void R11_statements_count_as_steps_without_any_loop()
    {
        var twentyPrints = Script.Listing([.. Enumerable.Repeat("""print("x")""", 20)]);

        Script.Run(twentyPrints, new ScriptOptions(MaxSteps: 100))
            .ShouldSucceedPrinting([.. Enumerable.Repeat("x", 20)]);

        var outcome = Script.Run(twentyPrints, new ScriptOptions(MaxSteps: 4))
            .ShouldFail(Runtime, line: null, messageContains: ["step limit"]);

        var problems = new List<string>();
        if (outcome.Printed.Count is < 1 or > 4)
        {
            problems.Add($"Expected between 1 and 4 printed lines with a limit of 4 steps, but there were {outcome.Printed.Count}.");
        }

        if (outcome.Printed.Any(printed => printed != "x"))
        {
            problems.Add("Expected every printed line to be \"x\".");
        }

        outcome.Verify(problems);
    }

    [Fact]
    public void R11_the_steps_of_the_whole_run_are_counted_not_those_of_one_loop()
    {
        // Ten loops of about 200 steps each: every loop alone is 5 times under a limit of 1000, all of them
        // together are 2 times over it.
        var lines = new List<string> { "var x = 0" };
        for (var loop = 0; loop < 10; loop++)
        {
            lines.Add("for i in range(100):");
            lines.Add("    x = x + 1");
            lines.Add("print(\"loop done\")");
        }

        var source = Script.Listing([.. lines]);

        Script.Run(source, new ScriptOptions(MaxSteps: 10_100))
            .ShouldSucceedPrinting([.. Enumerable.Repeat("loop done", 10)]);

        var outcome = Script.Run(source, new ScriptOptions(MaxSteps: 1000))
            .ShouldFail(Runtime, line: null, messageContains: ["step limit"]);

        var problems = new List<string>();
        if (outcome.Printed.Count is < 1 or > 9)
        {
            problems.Add($"Expected between 1 and 9 finished loops before the limit, but there were {outcome.Printed.Count}.");
        }

        outcome.Verify(problems);
    }

    [Fact]
    public void R11_iterations_of_nested_loops_all_count()
    {
        // About 20,000 steps.
        var source = Script.Listing(
            "var x = 0",
            "for i in range(100):",
            "    for j in range(100):",
            "        x = x + 1",
            "print(x)");

        Script.Run(source, new ScriptOptions(MaxSteps: 200_000)).ShouldSucceedPrinting("10000");
        Script.Run(source, new ScriptOptions(MaxSteps: 2000))
            .ShouldFail(Runtime, line: null, messageContains: ["step limit"], prints: Nothing);
    }

    [Fact]
    public void R11_a_loop_that_starts_no_iteration_costs_almost_nothing()
    {
        var source = Script.Listing(
            "for i in range(0):",
            "    print(i)",
            "while false:",
            "    print(1)",
            "for i in range(1000000, 5):",
            "    print(i)",
            "print(\"end\")");

        Script.Run(source, new ScriptOptions(MaxSteps: 20)).ShouldSucceedPrinting("end");
    }
}
