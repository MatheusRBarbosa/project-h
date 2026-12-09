using ProjectH.Scripting.Editor;
using ProjectH.Scripting.Tests.Game;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 025 (code assistance for wait_month()): AC-1 to AC-3 on <see cref="CodeAssist.Suggest"/> and
/// <see cref="CodeAssist.Describe"/>, and the part of AC-7 [Review] a file search can see. The spec 009 and 021 sets that
/// gain Function wait_month are updated in SuggestionsTests and EnumCodeAssistTests; the editor side (AC-4) is in
/// Game/WaitMonthAssistanceTests.cs.
/// </summary>
public class WaitMonthAssistTests
{
    /// <summary>K2, the description of wait_month.</summary>
    public const string Description =
        "Pauses your code until next month, then goes on from here. Put it inside a loop to repeat once a month.";

    // ---- AC-1 Suggested with print (K1) ----

    [Fact]
    public void AC1_an_empty_main_ai_suggests_print_and_wait_month()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month", "|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    /// <summary>K1: wherever S12 suggests print, in every place a name can go: expressions, blocks, functions, class methods.</summary>
    [Theory]
    [InlineData(Main, "var x = |")]
    [InlineData(Main, "if true:\n    |")]
    [InlineData(Main, "function f(a):\n    |")]
    [InlineData(Main, "while true:\n    print(1)\n    wa|")]
    [InlineData("Traffic.ai", "class Traffic:\n    function go():\n        |")]
    [InlineData("Traffic.ai", "class Traffic:\n    var speed = |")]
    public void AC1_K1_wait_month_is_suggested_wherever_print_is(string fileName, string marked)
    {
        var result = fileName == Main ? Suggest(marked) : SuggestIn(fileName, marked, (Main, Examples.MainWithHelper));

        Assert.Contains(result, suggestion => suggestion is { Name: "print", Kind: SuggestionKind.Function });
        Assert.Contains(result, suggestion => suggestion is { Name: "wait_month", Kind: SuggestionKind.Function });
    }

    /// <summary>AC-1: "Where S12 names are not suggested (after a dot, on import lines, at A4 positions, after for), there is no wait_month."</summary>
    [Theory]
    [InlineData("import Housing\nHousing.|")]
    [InlineData("import |")]
    [InlineData("import Economy\nEconomy.set_tax_rate(|")]
    [InlineData("for |")]
    [InlineData("for i in |")]
    [InlineData("print(TaxType.|")]
    [InlineData("var |")]
    [InlineData("print(\"wa|")]
    [InlineData("# wa|")]
    public void AC1_no_wait_month_where_names_are_not_suggested(string marked)
    {
        var result = Suggest(marked);

        Assert.DoesNotContain(result, suggestion => suggestion.Name == "wait_month");
    }

    [Fact]
    public void AC1_this_dot_in_a_method_offers_no_wait_month()
        => Assert.DoesNotContain(
            SuggestIn("Traffic.ai", "class Traffic:\n    var speed = 1\n    function go():\n        this.|", (Main, "")),
            suggestion => suggestion.Name == "wait_month");

    // ---- AC-2 Parameters and description (K1, K2) ----

    [Fact]
    public void AC2_wait_month_has_no_parameters_and_the_K2_description()
    {
        var waitMonth = Assert.Single(Suggest("|"), suggestion => suggestion is { Name: "wait_month", Kind: SuggestionKind.Function });

        Assert.NotNull(waitMonth.Parameters);
        Assert.Empty(waitMonth.Parameters);
        Assert.Equal(Description, waitMonth.Description);
    }

    [Fact]
    public void AC2_print_and_range_still_have_no_description()
    {
        var print = Assert.Single(Suggest("|"), suggestion => suggestion is { Name: "print", Kind: SuggestionKind.Function });
        var range = Assert.Single(Suggest("for i in |"), suggestion => suggestion is { Name: "range", Kind: SuggestionKind.Function });

        Assert.Null(print.Description);
        Assert.Null(range.Description);
    }

    [Fact]
    public void AC2_K2_the_description_is_at_most_120_characters_on_one_line()
    {
        Assert.True(Description.Length <= 120);
        Assert.DoesNotContain('\n', Description);
    }

    // ---- AC-3 Hover (K3) ----

    private const string HoverText = "wait_month()\nprint(\"wait_month\") # wait_month";

    [Fact]
    public void AC3_every_character_of_wait_month_on_line_1_gives_the_K2_text()
    {
        var files = Files((Main, HoverText));
        for (var column = 1; column <= "wait_month".Length; column++)
        {
            Assert.True(CodeAssist.Describe(files, Main, 1, column) == Description, $"Describe at line 1, column {column} is not the K2 text.");
        }
    }

    [Fact]
    public void AC3_a_string_and_a_comment_give_null_everywhere()
    {
        var files = Files((Main, HoverText));
        var line2 = HoverText.Split('\n')[1];
        for (var column = 1; column <= line2.Length; column++)
        {
            Assert.True(CodeAssist.Describe(files, Main, 2, column) is null, $"Describe at line 2, column {column} is not null.");
        }
    }

    [Fact]
    public void AC3_Bank_dot_wait_month_gives_null()
    {
        var files = Files((Main, "import Bank\nBank.wait_month()"), ("Bank.ai", Assist.Bank));
        for (var column = 6; column <= 15; column++)
        {
            Assert.True(CodeAssist.Describe(files, Main, 2, column) is null, $"Describe at line 2, column {column} of Bank.wait_month() is not null.");
        }
    }

    /// <summary>K3: "this.wait_month" has none; inside a function, a method and an expression the bare word has it.</summary>
    [Fact]
    public void AC3_K3_this_dot_wait_month_gives_null_and_the_bare_word_anywhere_gives_the_text()
    {
        var files = Files((Main, "function f():\n    var x = 1 + wait_month()"),
            ("Traffic.ai", "class Traffic:\n    function go():\n        this.wait_month()\n        wait_month()"));

        Assert.Null(CodeAssist.Describe(files, "Traffic.ai", 3, 14));
        Assert.Equal(Description, CodeAssist.Describe(files, "Traffic.ai", 4, 9));
        Assert.Equal(Description, CodeAssist.Describe(files, Main, 2, 17));
    }

    /// <summary>K3: the word must be exactly wait_month: another case or a longer name has no description.</summary>
    [Theory]
    [InlineData("Wait_month()", 1)]
    [InlineData("wait_months()", 1)]
    [InlineData("var wait_month2 = 1", 5)]
    public void AC3_K3_other_words_give_null(string text, int column)
        => Assert.Null(CodeAssist.Describe(Files((Main, text)), Main, 1, column));

    // ---- AC-7 [Review], the part a file search can see (K4) ----

    [Fact]
    public void AC7_the_K2_text_is_written_once_in_game_Scripting()
    {
        string[] skipped = ["tests/", "tools/", ".godot/"];
        var found = GameFiles.FilesUnder(".")
            .Select(file => file.StartsWith("./", StringComparison.Ordinal) ? file[2..] : file)
            .Where(file => !skipped.Any(prefix => file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .Where(file => !file.Contains("/bin/", StringComparison.OrdinalIgnoreCase) && !file.Contains("/obj/", StringComparison.OrdinalIgnoreCase))
            .Where(file => Path.GetExtension(file).ToLowerInvariant() is ".cs" or ".tscn" or ".tres" or ".gd")
            .SelectMany(file => File.ReadAllLines(GameFiles.PathOf(file))
                .Select((line, index) => (line, index))
                .Where(pair => !pair.line.TrimStart().StartsWith("//", StringComparison.Ordinal) && pair.line.Contains("Pauses your code until next month", StringComparison.Ordinal))
                .Select(pair => $"game/{file}:{pair.index + 1}"))
            .ToArray();

        Assert.True(found.Length == 1 && found[0].StartsWith("game/Scripting/", StringComparison.Ordinal),
            $"The K2 text must be written exactly once, under game/Scripting/; found {(found.Length == 0 ? "nowhere" : string.Join(", ", found))}.");
    }
}
