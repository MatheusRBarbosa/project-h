namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 006 (built-in city modules), "Words", "Change to spec 005" and the two criteria carried over from the
/// spec 005 verify pass: AC-19 to AC-23.
/// </summary>
public class WordsErrorsAndRefinementsTests
{
    private static readonly string[] ModuleNames = ["Population", "Economy", "Housing", "Commercial", "Industry", "Health"];

    // Changed by spec 070 (rule 1, AC-1): run_once is a 23rd keyword. What AC-19 still asks is that this spec adds no
    // keyword: the words are the 22 of spec 005 plus run_once, and nothing else.
    private static readonly string[] The22WordsAndRunOnce =
    [
        "var", "if", "elif", "else", "while", "for", "in", "and", "or", "not", "true", "false", "null",
        "function", "class", "return", "break", "continue", "import", "public", "private", "this",
        "run_once",
    ];

    // ---- AC-19 ----

    [Fact]
    public void AC19_keywords_are_still_the_22_words_of_spec_005_plus_run_once_of_spec_070()
    {
        Assert.Equal(
            The22WordsAndRunOnce.OrderBy(word => word, StringComparer.Ordinal),
            AiScript.Keywords.OrderBy(word => word, StringComparer.Ordinal));
    }

    [Fact]
    public void AC19_no_module_name_is_a_keyword()
    {
        foreach (var name in ModuleNames)
        {
            Assert.DoesNotContain(name, AiScript.Keywords);
        }
    }

    // ---- AC-20 ----

    [Theory]
    [MemberData(nameof(CityFailingPrograms.AllRows), MemberType = typeof(CityFailingPrograms))]
    public void AC20_error_fields_of_every_failing_program(string program)
    {
        // Spec 005 AC-24: Error.File is one of the files, Error.Line within it, Error.Column >= 1, the message is
        // not empty and does not contain its own position; a main.ai program run through Run reports "main.ai".
        var failing = CityFailingPrograms.Get(program);
        var (outcome, _, _) = failing.Run();

        outcome.Verify(Project.ErrorFieldProblems(outcome));
        if (failing.IsMainOnly && outcome.Result?.Error is { } error && error.File != "main.ai")
        {
            outcome.Verify([$"Expected Error.File == \"main.ai\", but it is \"{error.File}\"."]);
        }
    }

    // ---- AC-21 ----

    [Fact]
    public void AC21_import_Population_is_no_longer_unknown_next_to_a_player_class()
    {
        // Spec 005 AC-19's old row 4 was this project (Traffic.ai and main.ai `import Population`), expected to be a
        // Parse error. It now succeeds and prints nothing. The replacement unknown-import row ("import Populaton")
        // is in ClassFailingProjects as "005 AC-19 row 4: Populaton", and in this spec as an AC-14 row.
        Project.Run(SpecFiles.Traffic, Project.MainFile("import Population")).ShouldSucceedPrinting();
    }

    // ---- AC-22 ----

    [Fact]
    public void AC22_writing_an_attribute_before_its_var_line_has_run_is_a_runtime_error()
    {
        // Prints nothing. Fails with Runtime in Late.ai at line 5, column 14, message contains "b".
        CityFailingPrograms.Check("006 AC-22 Late");
    }

    // ---- AC-23 ----

    [Fact]
    public void AC23_a_class_own_name_inside_its_file_points_to_this_and_not_to_import()
    {
        // Fails with Runtime in Bank.ai at line 4, column 16, message contains "this." and not "import Bank".
        CityFailingPrograms.Check("006 AC-23 Bank");
    }

    [Fact]
    public void AC23_elsewhere_a_class_used_without_import_still_says_import()
    {
        // "Elsewhere, C9's message with import is unchanged": Peek.ai uses Bank without importing it.
        CityFailingPrograms.Check("006 rule AC-23 elsewhere");
    }
}
