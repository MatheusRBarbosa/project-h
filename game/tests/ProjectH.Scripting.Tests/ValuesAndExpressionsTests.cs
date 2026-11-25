using System.Globalization;

namespace ProjectH.Scripting.Tests;

/// <summary>Spec 001, "Values and expressions": AC-8 to AC-16.</summary>
public class ValuesAndExpressionsTests
{
    [Fact]
    public void AC8_strings_in_both_quote_styles_with_escaped_quotes_and_backslash()
    {
        // Raw literals: the program text holds the backslashes exactly as the spec shows them.
        var source = Script.Listing(
            """print('single', "double")""",
            """print("it's", 'say "hi"')""",
            """print('it\'s', "say \"hi\"")""",
            """print("back\\slash")""");

        Script.Run(source).ShouldSucceedPrinting(
            "single double",
            "it's say \"hi\"",
            "it's say \"hi\"",
            @"back\slash");
    }

    [Fact]
    public void AC8_tab_and_new_line_escapes_become_real_characters_in_one_WriteLine_call_each()
    {
        // The program text contains the escapes \t and \n, not a real tab or line feed.
        const string source = "print(\"a\\tb\")\nprint(\"line1\\nline2\")";

        Script.Run(source).ShouldSucceedPrinting("a\tb", "line1\nline2");
    }

    [Fact]
    public void AC9_number_text_form()
    {
        var source = Script.Listing(
            "print(3, 3.0, 2.50, 0.25)",
            "print(10 / 2, 7 / 2, 1 / 4)",
            "print(-4, 0 * -1, 1000000 * 1000000)",
            "print(0.1 + 0.2)");

        Script.Run(source).ShouldSucceedPrinting(
            "3 3 2.5 0.25",
            "5 3.5 0.25",
            "-4 0 1000000000000",
            "0.30000000000000004");
    }

    [Fact]
    public void AC10_numbers_do_not_depend_on_the_current_culture()
    {
        // The test is only meaningful if pt-BR really uses a decimal comma on this machine.
        Assert.Equal(",", CultureInfo.GetCultureInfo("pt-BR").NumberFormat.NumberDecimalSeparator);
        var cultureBefore = CultureInfo.CurrentCulture;

        // pt-BR is the current culture only on the thread Script creates for this run (see RunWithCulture),
        // so no other test can observe it.
        var outcome = Script.RunWithCulture("pt-BR", Script.Listing("print(7 / 2, 1.5 + 1)"));

        Assert.Equal(cultureBefore, CultureInfo.CurrentCulture);
        outcome.ShouldSucceedPrinting("3.5 2.5");
    }

    [Fact]
    public void AC11_arithmetic_and_precedence()
    {
        var source = Script.Listing(
            "print(1 + 2 * 3, (1 + 2) * 3)",
            "print(10 - 4 - 3, 8 / 2 / 2)",
            "print(2 * 3 % 4, 5.5 % 2)",
            "print(7 % 3, -7 % 3, 7 % -3)",
            "print(-2 * 3, 2 - -3, -(2 + 3))");

        Script.Run(source).ShouldSucceedPrinting(
            "7 9",
            "3 2",
            "2 1.5",
            "1 2 -2",
            "-6 5 -5");
    }

    [Fact]
    public void AC12_plus_with_a_string_joins_text()
    {
        var source = Script.Listing(
            "var name = 'Ana'",
            """print("Hello, " + name + "!")""",
            """print("n = " + 5)""",
            """print(1 + 2 + "x")""",
            """print("x" + 1 + 2)""",
            """print("v: " + true + " " + null)""",
            """print("half: " + 1 / 2)""");

        Script.Run(source).ShouldSucceedPrinting(
            "Hello, Ana!",
            "n = 5",
            "3x",
            "x12",
            "v: true null",
            "half: 0.5");
    }

    [Fact]
    public void AC13_comparison_and_equality()
    {
        var source = Script.Listing(
            "print(1 < 2, 2 <= 2, 3 > 4, 4 >= 5)",
            """print(1 == 1, 1 != 1, "a" == 'a', "a" == "A")""",
            """print(1 == "1", 0 == false, null == null, null == false)""",
            "print(1 + 1 == 2, 3 == 3.0)");

        Script.Run(source).ShouldSucceedPrinting(
            "true true false false",
            "true false true false",
            "false false true false",
            "true true");
    }

    [Fact]
    public void AC14_and_or_not()
    {
        var source = Script.Listing(
            "print(true and false, true or false, not true)",
            """print(not 0, not "", not "a", not null)""",
            """print(1 and 2, 0 and 2, 0 or "x", null or 0)""",
            "print(not 1 == 2)",
            "print(true or false and false)");

        Script.Run(source).ShouldSucceedPrinting(
            "false true false",
            "true true false true",
            "2 0 x 0",
            "true",
            "true");
    }

    [Fact]
    public void AC15_and_or_skip_the_right_side_when_the_left_side_decides()
    {
        Script.Run(Script.Listing("print(false and 1 / 0, true or 1 / 0)"))
            .ShouldSucceedPrinting("false true");
    }

    [Fact]
    public void AC16_truthiness_in_conditions()
    {
        var source = Script.Listing(
            "if 0:",
            """    print("zero")""",
            "if \"\":",
            """    print("empty")""",
            "if null:",
            """    print("null")""",
            "if \"0\":",
            """    print("text zero")""",
            "if -1:",
            """    print("minus one")""",
            "if \" \":",
            """    print("space")""");

        Script.Run(source).ShouldSucceedPrinting("text zero", "minus one", "space");
    }
}
