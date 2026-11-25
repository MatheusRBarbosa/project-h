using System.Diagnostics;
using System.Text;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>Spec 009 AC-19 (broken code, S14) and AC-20 (positions and arguments, S1 and the contract).</summary>
public class RobustnessAndPositionsTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(120);

    /// <summary>The main.ai texts of AC-19, by name (the long line is built, and some hold tabs).</summary>
    private static readonly Dictionary<string, string> BrokenTexts = new(StringComparer.Ordinal)
    {
        ["empty"] = "",
        ["only spaces"] = "     ",
        ["unterminated string"] = "print(\"abc",
        ["tabs and spaces mixed"] = "if x\n\tprint(1)\n    print(2)",
        ["unknown characters after a statement"] = "var x = 1;@$",
        ["class line in main"] = "class A:",
        ["this alone"] = "this",
        ["brackets"] = ")))((",
        ["a 10,000-character line"] = LongLine(),
    };

    /// <summary>More texts for S14 ("never throw for any file text"): characters outside ASCII, a lone \r, misplaced keywords.</summary>
    private static readonly Dictionary<string, string> MoreBrokenTexts = new(StringComparer.Ordinal)
    {
        ["characters outside ASCII"] = "print(\"\U0001F600\") \u6F22\u5B57 \u00E9\n\u0000\u00A0\u00A7 Housing.\u00E9|x",
        ["lone carriage returns"] = "var a = 1\rprint(a)\r\n\r\n\rimport Housing\r",
        ["misplaced keywords"] = "elif else:\n  return in for\n\t\tclass import this.this.\nfunction function(:\n    public private var",
        ["only dots and quotes"] = "....\n'\"'\"\n\\\\\"\n#\"'",
        ["deep indentation"] = string.Concat(Enumerable.Range(0, 60).Select(depth => new string(' ', depth * 4) + "if x:\n")),
    };

    public static TheoryData<string> BrokenTextNames() => new(BrokenTexts.Keys);

    public static TheoryData<string> MoreBrokenTextNames() => new(MoreBrokenTexts.Keys);

    // ---- AC-19 ----

    [Theory]
    [MemberData(nameof(BrokenTextNames))]
    public void AC19_neither_Suggest_nor_Describe_throws_at_any_position_of_broken_main_ai(string name)
        => EveryPosition(Main, Files((Main, BrokenTexts[name])), $"main.ai = {name}");

    [Theory]
    [MemberData(nameof(BrokenTextNames))]
    public void AC19_S14_the_same_texts_as_a_class_file_do_not_throw_either(string name)
        => EveryPosition("Traffic.ai", Files((Main, "import Traffic"), ("Traffic.ai", BrokenTexts[name])), $"Traffic.ai = {name}");

    /// <summary>S6: "A player's class members are read from its file even when that file has errors elsewhere."</summary>
    [Theory]
    [MemberData(nameof(BrokenTextNames))]
    public void AC19_S14_importing_a_class_file_holding_that_text_does_not_throw(string name)
        => EveryPosition(Main, Files((Main, "import Traffic\nTraffic.\nprint(Traffic.speed)\nthis."), ("Traffic.ai", BrokenTexts[name])), $"main.ai importing Traffic.ai = {name}");

    [Theory]
    [MemberData(nameof(MoreBrokenTextNames))]
    public void AC19_S14_other_hostile_texts_do_not_throw(string name)
    {
        EveryPosition(Main, Files((Main, MoreBrokenTexts[name])), $"main.ai = {name}");
        EveryPosition("Traffic.ai", Files(("Traffic.ai", MoreBrokenTexts[name])), $"Traffic.ai = {name}");
    }

    [Fact]
    public void AC19_after_a_Lex_error_the_members_of_Housing_are_still_suggested()
        => Suggests("Attribute: demand capacity building_count availability build_cost; Method: expand contract", "import Housing\nvar x = 1;\nHousing.|");

    // ---- AC-20 ----

    [Fact]
    public void AC20_a_tab_is_one_column()
    {
        var files = Files((Main, "import Housing\nif true:\n\tHousing."));

        Same("Attribute: demand capacity building_count availability build_cost; Method: expand contract", CodeAssist.Suggest(files, Main, 3, 10), "Suggest at line 3, column 10 of \"import Housing / if true: / \\tHousing.\"");
    }

    [Fact]
    public void AC20_a_tab_works_the_same_as_spaces()
    {
        var withTab = Show(Suggest("import Housing\nif true:\n\tHousing.|"));
        var withSpaces = Show(Suggest("import Housing\nif true:\n    Housing.|"));

        Assert.Equal(withSpaces, withTab);
    }

    [Fact]
    public void AC20_crlf_line_ends_give_the_same_suggestions_as_lf_for_every_example()
    {
        var problems = new List<string>();
        foreach (var example in Examples.All)
        {
            var lf = Show(SuggestIn(example.FileName, example.Marked, example.Others));
            var crlf = Show(SuggestIn(
                example.FileName,
                example.Marked.Replace("\n", "\r\n"),
                example.Others.Select(file => (file.Name, file.Text.Replace("\n", "\r\n"))).ToArray()));
            if (lf != crlf)
            {
                problems.Add($"{example}:\n    with \\n:   {lf}\n    with \\r\\n: {crlf}");
            }
        }

        Assert.True(problems.Count == 0, "Results that change with \\r\\n line ends:\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void AC20_crlf_line_ends_give_the_same_descriptions_as_lf()
    {
        const string text = "import Housing\nprint(Housing.demand, Housing.size)\nprint(\"Housing.demand\") # Housing.demand";
        var lf = Files((Main, text));
        var crlf = Files((Main, text.Replace("\n", "\r\n")));
        var lines = text.Split('\n');

        for (var line = 1; line <= lines.Length; line++)
        {
            for (var column = 1; column <= lines[line - 1].Length + 1; column++)
            {
                Assert.True(
                    CodeAssist.Describe(lf, Main, line, column) == CodeAssist.Describe(crlf, Main, line, column),
                    $"Describe at line {line}, column {column} differs between \\n and \\r\\n line ends.");
            }
        }
    }

    public static TheoryData<string> Operations() => new("Suggest", "Describe");

    [Theory]
    [MemberData(nameof(Operations))]
    public void AC20_null_files_fileName_or_text_throws_ArgumentNullException(string operation)
    {
        Assert.Throws<ArgumentNullException>(() => Call(operation, null!, Main, 1, 1));
        Assert.Throws<ArgumentNullException>(() => Call(operation, Files((Main, "")), null!, 1, 1));
        Assert.Throws<ArgumentNullException>(() => Call(operation, new Dictionary<string, string> { [Main] = null! }, Main, 1, 1));
        Assert.Throws<ArgumentNullException>(() => Call(operation, new Dictionary<string, string> { [Main] = "import Bank\n", ["Bank.ai"] = null! }, Main, 2, 1));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public void AC20_a_fileName_not_in_files_throws_ArgumentException(string operation)
    {
        Assert.Throws<ArgumentException>(() => Call(operation, Files((Main, "")), "Bank.ai", 1, 1));
        Assert.Throws<ArgumentException>(() => Call(operation, Files(("Bank.ai", Assist.Bank)), Main, 1, 1));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public void AC20_a_line_or_column_outside_the_file_throws_ArgumentOutOfRangeException(string operation)
    {
        var files = Files((Main, "var x = 1\nprint(x)"));

        Assert.Throws<ArgumentOutOfRangeException>(() => Call(operation, files, Main, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Call(operation, files, Main, -1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Call(operation, files, Main, 3, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Call(operation, files, Main, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Call(operation, files, Main, 1, 11));
        Assert.Throws<ArgumentOutOfRangeException>(() => Call(operation, files, Main, 2, 10));
    }

    /// <summary>S1: column = line length + 1 is the end of the line; an empty file has one empty line; a text ending in \n has an empty last line.</summary>
    [Theory]
    [MemberData(nameof(Operations))]
    public void AC20_S1_the_ends_of_lines_are_positions(string operation)
    {
        Call(operation, Files((Main, "var x = 1\nprint(x)")), Main, 1, 10);
        Call(operation, Files((Main, "var x = 1\nprint(x)")), Main, 2, 9);
        Call(operation, Files((Main, "")), Main, 1, 1);
        Call(operation, Files((Main, "var x = 1\n")), Main, 2, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => Call(operation, Files((Main, "")), Main, 1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => Call(operation, Files((Main, "var x = 1\n")), Main, 2, 2));
    }

    /// <summary>S1: "a \r just before [\n] is not part of the line", so it is not a column either.</summary>
    [Theory]
    [MemberData(nameof(Operations))]
    public void AC20_S1_a_carriage_return_before_a_line_end_is_not_a_column(string operation)
    {
        var files = Files((Main, "ab\r\ncd"));

        Call(operation, files, Main, 1, 3);
        Assert.Throws<ArgumentOutOfRangeException>(() => Call(operation, files, Main, 1, 4));
    }

    /// <summary>Contract: "main.ai need not be present".</summary>
    [Fact]
    public void AC20_main_ai_need_not_be_present()
        => Same("Keyword: import class", CodeAssist.Suggest(Files(("Traffic.ai", "")), "Traffic.ai", 1, 1), "Suggest in an empty Traffic.ai with no main.ai in the project");

    private static object? Call(string operation, IReadOnlyDictionary<string, string> files, string fileName, int line, int column)
        => operation == "Suggest" ? CodeAssist.Suggest(files, fileName, line, column) : CodeAssist.Describe(files, fileName, line, column);

    /// <summary>Calls Suggest and Describe at every line and column of the file (S1), and fails on the first exception.</summary>
    private static void EveryPosition(string fileName, Dictionary<string, string> files, string what)
    {
        var lines = files[fileName].Split('\n').Select(line => line.EndsWith('\r') ? line[..^1] : line).ToArray();
        var calls = 0;
        WithinDeadline(Deadline, $"Suggest and Describe at every position of {what}", () =>
        {
            for (var line = 1; line <= lines.Length; line++)
            {
                for (var column = 1; column <= lines[line - 1].Length + 1; column++)
                {
                    try
                    {
                        Assert.NotNull(CodeAssist.Suggest(files, fileName, line, column));
                        _ = CodeAssist.Describe(files, fileName, line, column);
                        calls++;
                    }
                    catch (Exception exception) when (exception is not Xunit.Sdk.XunitException)
                    {
                        throw new Xunit.Sdk.XunitException(
                            $"{what}: at line {line}, column {column}, {exception.GetType().Name} was thrown: {exception.Message}\n{exception}");
                    }
                }
            }
        });

        Assert.True(calls > 0);
    }

    /// <summary>One line of exactly 10,000 characters: names, dots, strings with escapes and #, numbers, brackets, operators.</summary>
    internal static string LongLine()
    {
        const string piece = "Housing.demand + \"a#b\\\"c\" * this.x - 3.5 / (y, 'it\\'s') and not z.w.v or ";
        var text = new StringBuilder("print(");
        while (text.Length < 10_000)
        {
            text.Append(piece);
        }

        return text.ToString(0, 10_000);
    }
}

/// <summary>Timing tests run on their own, so the rest of the suite running in parallel does not slow them down.</summary>
[CollectionDefinition("Timing", DisableParallelization = true)]
public class TimingCollection;

/// <summary>Spec 009 AC-21 (quick, S14).</summary>
[Collection("Timing")]
public class QuickTests
{
    private const int Calls = 20;
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(50);

    /// <summary>The first example program of docs/ai-language.md ("A program"), 9 lines.</summary>
    private static readonly string[] FirstExample =
    [
        "# Greets and counts.",
        "var name = 'world'",
        "print(\"Hello, \" + name + \"!\")",
        "",
        "for i in range(1, 4):",
        "    if i % 2 == 0:",
        "        print(i, \"is even\")",
        "    else:",
        "        print(i, \"is odd\")",
    ];

    /// <summary>import Housing, then the 9 lines repeated, 2,000 lines in all.</summary>
    private static readonly string[] Lines = BuildLines();

    private static readonly Dictionary<string, string> Files = Assist.Files((Assist.Main, string.Join('\n', Lines)));

    /// <summary>Line 1,999 right after <c>print(</c> (column 15): an expression position that needs the whole file's variables.</summary>
    [Fact]
    public void AC21_Suggest_after_print_on_line_1999_of_a_2000_line_main_ai_takes_under_50_ms_on_average()
    {
        Assert.Equal(2000, Lines.Length);
        Assert.Equal("        print(i, \"is odd\")", Lines[1998]);

        var average = Average(() => CodeAssist.Suggest(Files, Assist.Main, 1999, 15));

        Assert.True(average < Limit, $"Suggest after print( on line 1999 took {average.TotalMilliseconds:0.0} ms on average over {Calls} calls; the limit is {Limit.TotalMilliseconds} ms.");
    }

    /// <summary>"The same holds for Describe at the H of import Housing on line 1" (column 8).</summary>
    [Fact]
    public void AC21_Describe_at_the_H_of_import_Housing_on_the_same_file_takes_under_50_ms_on_average()
    {
        Assert.Equal("import Housing", Lines[0]);

        var average = Average(() => CodeAssist.Describe(Files, Assist.Main, 1, 8));

        Assert.True(average < Limit, $"Describe at the H of import Housing took {average.TotalMilliseconds:0.0} ms on average over {Calls} calls; the limit is {Limit.TotalMilliseconds} ms.");
    }

    private static TimeSpan Average(Func<object?> call)
    {
        var total = TimeSpan.Zero;
        Assist.WithinDeadline(TimeSpan.FromSeconds(60), "The timed calls", () =>
        {
            _ = call();
            var watch = Stopwatch.StartNew();
            for (var index = 0; index < Calls; index++)
            {
                _ = call();
            }

            total = watch.Elapsed;
        });

        return total / Calls;
    }

    private static string[] BuildLines()
    {
        var lines = new List<string> { "import Housing" };
        while (lines.Count < 2000)
        {
            lines.Add(FirstExample[(lines.Count - 1) % FirstExample.Length]);
        }

        return [.. lines];
    }
}
