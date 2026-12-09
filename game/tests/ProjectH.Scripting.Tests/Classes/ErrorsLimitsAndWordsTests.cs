namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 005 (classes, files and imports), "Errors, limits, words": AC-23 to AC-28. "Returns within 10 seconds"
/// is enforced by <see cref="Project"/> (and <see cref="Script.Run"/>), which fail a test whose run has not
/// returned after <see cref="Script.ReturnDeadline"/>. A stack overflow ends the whole test run, which is the
/// failure the deep-chain tests exist to catch. They run on the same kind of thread as every other language
/// test (default stack size), as the spec 004 verify pass found the depth guarantee depends on it.
/// </summary>
public class ErrorsLimitsAndWordsTests
{
    [Fact]
    public void AC23_an_error_inside_a_method_is_reported_in_the_method_file()
    {
        // Prints "a". Fails with Runtime in Calc.ai at line 3, column 18, message contains "zero".
        ClassFailingProjects.Check("005 AC-23");
    }

    // ---- AC-24 Error fields ----

    [Theory]
    [MemberData(nameof(ClassFailingProjects.AllRows), MemberType = typeof(ClassFailingProjects))]
    public void AC24_error_fields_of_every_failing_project(string project)
    {
        var outcome = ClassFailingProjects.Get(project).Run();

        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    public static IEnumerable<object[]> ProgramsRunThroughRun()
    {
        foreach (var program in FailingPrograms.All)
        {
            yield return ["001", program.Id];
        }

        foreach (var program in FunctionFailingPrograms.All)
        {
            yield return ["004", program.Id];
        }

        foreach (var project in ClassFailingProjects.All.Where(project => project.IsMainOnly))
        {
            yield return ["005", project.Id];
        }
    }

    [Theory]
    [MemberData(nameof(ProgramsRunThroughRun))]
    public void AC24_every_failing_program_run_through_Run_reports_main_ai_as_its_file(string spec, string program)
    {
        var outcome = spec switch
        {
            "001" => FailingPrograms.Get(program).Run(),
            "004" => FunctionFailingPrograms.Get(program).Run(),
            _ => RunThroughRun(ClassFailingProjects.Get(program)),
        };

        var error = outcome.Result?.Error;
        outcome.Verify(error is null
            ? ["Expected a non-null Error."]
            : error.File == "main.ai"
                ? []
                : [$"Expected Error.File == \"main.ai\", but it is \"{error.File}\"."]);
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.MainOnlyRows), MemberType = typeof(ClassFailingProjects))]
    public void AC25_a_failing_main_ai_alone_fails_the_same_way_through_Run(string project)
    {
        // Contract: Run(source, …) is the same as RunProject with the single file "main.ai" -> source.
        var failing = ClassFailingProjects.Get(project);

        RunThroughRun(failing).ShouldFail(
            failing.Kind, failing.Line, failing.Column, failing.MessageContains, failing.Prints, "main.ai", failing.MessageDoesNotContain);
    }

    private static RunOutcome RunThroughRun(FailingProject project)
        => Script.Run(project.Files.Single().Text, project.Options, project.Id + " (through Run)");

    // ---- AC-25 RunProject arguments ----

    [Fact]
    public void AC25_null_files_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => AiScript.RunProject(null!, new RecordingOutput()));
    }

    [Fact]
    public void AC25_null_output_throws_ArgumentNullException()
    {
        var files = new Dictionary<string, string> { ["main.ai"] = "print(1)" };

        Assert.Throws<ArgumentNullException>(() => AiScript.RunProject(files, null!));
    }

    [Fact]
    public void AC25_files_without_main_ai_throw_ArgumentException()
    {
        var files = new Dictionary<string, string> { ["Traffic.ai"] = SpecFiles.Traffic.Text };

        Assert.Throws<ArgumentException>(() => AiScript.RunProject(files, new RecordingOutput()));
    }

    [Fact]
    public void AC25_no_files_at_all_throw_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => AiScript.RunProject(new Dictionary<string, string>(), new RecordingOutput()));
    }

    [Fact]
    public void AC25_a_null_main_ai_text_throws_an_ArgumentException()
    {
        // ArgumentNullException is an ArgumentException, so either is accepted.
        var files = new Dictionary<string, string> { ["main.ai"] = null! };

        Assert.ThrowsAny<ArgumentException>(() => AiScript.RunProject(files, new RecordingOutput()));
    }

    [Fact]
    public void AC25_a_null_text_in_any_file_throws_an_ArgumentException_even_if_no_file_imports_it()
    {
        var files = new Dictionary<string, string> { ["main.ai"] = "print(1)", ["Other.ai"] = null! };
        var output = new RecordingOutput();

        Assert.ThrowsAny<ArgumentException>(() => AiScript.RunProject(files, output));
    }

    [Fact]
    public void AC25_RunProject_with_only_main_ai_prints_hello_world_the_same_as_Run()
    {
        const string source = "print(\"Hello, world!\")";

        Project.Run(Project.MainFile(source)).ShouldSucceedPrinting("Hello, world!");
        Script.Run(source).ShouldSucceedPrinting("Hello, world!");
    }

    // ---- AC-26 Deep chains ----

    [Fact]
    public void AC26_100_classes_calling_down()
    {
        var files = new List<(string Name, string Text)> { Project.MainFile(Script.Joined("import C0", "print(C0.depth())")) };
        for (var k = 0; k <= 98; k++)
        {
            files.Add(Project.File($"C{k}.ai", Script.Joined(
                $"import C{k + 1}",
                $"class C{k}:",
                "    function depth():",
                $"        return 1 + C{k + 1}.depth()")));
        }

        files.Add(Project.File("C99.ai", Script.Joined("class C99:", "    function depth():", "        return 1")));

        Project.Run(files, options: null, "005 AC-26 100 classes calling down").ShouldSucceedPrinting("100");
    }

    [Fact]
    public void AC26_1000_classes_importing_the_next()
    {
        Project.Run(ClassFailingProjects.ImportChain(1000, closeTheCircle: false), options: null, "005 AC-26 1,000 classes")
            .ShouldSucceedPrinting("1");
    }

    [Fact]
    public void AC26_a_circle_of_1000_is_a_parse_error_in_the_last_file()
    {
        ClassFailingProjects.Check("005 AC-26 a circle of 1,000");
    }

    [Fact]
    public void AC26_endless_recursion_through_this_stops_with_the_call_limit()
    {
        ClassFailingProjects.Check("005 AC-26 endless recursion through this");
    }

    // ---- AC-27 ----

    [Fact]
    public void AC27_set_up_counts_toward_the_step_limit()
    {
        // MaxSteps 1000. Prints nothing. Fails with Runtime in Spin.ai, message contains "step limit".
        var outcome = ClassFailingProjects.Check("005 AC-27");

        var line = outcome.Result!.Error!.Line;
        outcome.Verify(line is 4 or 5 ? [] : [$"Expected Error.Line to be 4 or 5, but it is {line}."]);
    }

    // ---- AC-28 Words ----

    // Changed by spec 070 (rule 1, AC-1): run_once joins the 22 words of AC-28, 23 in all.
    private static readonly string[] The23Words =
    [
        "var", "if", "elif", "else", "while", "for", "in", "and", "or", "not", "true", "false", "null",
        "function", "class", "return", "break", "continue", "import", "public", "private", "this",
        "run_once",
    ];

    [Fact]
    public void AC28_keywords_are_exactly_the_22_words_and_run_once_of_spec_070_each_once_in_any_order()
    {
        var keywords = AiScript.Keywords;

        Assert.NotNull(keywords);
        Assert.Equal(
            The23Words.OrderBy(word => word, StringComparer.Ordinal),
            keywords.OrderBy(word => word, StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-28 var", MemberType = typeof(ClassFailingProjects))]
    public void AC28_the_new_words_cannot_be_variable_names(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Fact]
    public void AC28_break_in_a_method_still_says_not_supported_yet()
    {
        ClassFailingProjects.Check("005 AC-28 break in a method");
    }
}
