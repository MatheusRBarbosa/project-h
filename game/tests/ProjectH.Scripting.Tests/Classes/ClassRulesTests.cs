namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 005 (classes, files and imports), "Language rules" C1 to C11. The acceptance criteria are examples of
/// these rules; the projects here are other examples the rules state directly: the same rule in another file
/// or block, the other side of a rule. Each test is named after the rule it reads from. Nothing here covers what
/// the spec lists under "Not defined by this spec", and every failing project has exactly one mistake.
///
/// This class also holds what replaces the `class` rows of spec 001's R2 theory
/// (<see cref="LanguageRulesTests"/>) that expected "not supported yet": spec 005 C11 makes `class` a working
/// keyword, so in main.ai it is still a Parse error at `class`, but the message no longer says that.
/// </summary>
public class ClassRulesTests
{
    private const ScriptErrorKind Lex = ScriptErrorKind.Lex;
    private const ScriptErrorKind Parse = ScriptErrorKind.Parse;
    private const ScriptErrorKind Runtime = ScriptErrorKind.Runtime;

    private const string NotSupportedYet = ClassFailingProjects.NotSupportedYet;

    private static readonly (string Name, string Text) Traffic = SpecFiles.Traffic;
    private static readonly (string Name, string Text) Counter = SpecFiles.Counter;
    private static readonly (string Name, string Text) Bank = SpecFiles.Bank;

    private static (string Name, string Text) F(string name, string text) => Project.File(name, text);

    private static (string Name, string Text) MainFile(string text) => Project.MainFile(text);

    private static RunOutcome Prints((string Name, string Text)[] files, params string[] expected)
        => Project.Run(files).ShouldSucceedPrinting(expected);

    /// <summary>
    /// The run fails as stated (a Lex or Parse error prints nothing unless <paramref name="prints"/> says
    /// otherwise) and its error fields are as AC-24 asks of every error.
    /// </summary>
    private static RunOutcome Fails(
        (string Name, string Text)[] files,
        ScriptErrorKind kind,
        string file,
        int? line,
        int? column = null,
        string[]? message = null,
        string[]? prints = null,
        string[]? messageNot = null)
    {
        prints ??= kind is Lex or Parse ? [] : null;
        var outcome = Project.Run(files).ShouldFail(kind, line, column, message, prints, file, messageNot);
        return outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    // ---- C1. Files ----

    [Fact]
    public void C1_a_broken_file_nobody_imports_does_not_stop_a_project_that_imports_another_class()
    {
        Prints(
            [Traffic, F("Broken.ai", "@@@ ; { not code"), MainFile(Script.Listing("import Traffic", "print(Traffic.speed)"))],
            "3");
    }

    [Fact]
    public void C1_main_ai_cannot_be_imported_from_a_class_file()
    {
        Fails(
            [MainFile("import Traffic"), F("Traffic.ai", Script.Joined("import main", "class Traffic:", "    var x = 1"))],
            Parse, "Traffic.ai", line: 1, column: 8, message: ["main"]);
    }

    // ---- C2. Layout of a class file ----

    [Fact]
    public void C2_comments_and_blank_lines_are_allowed_anywhere_in_a_class_file()
    {
        var traffic = F("Traffic.ai", Script.Listing(
            "# Traffic rules",
            "",
            "import Counter",
            "# the class",
            "",
            "class Traffic:  # header",
            "",
            "    # speed",
            "    var speed = 3   # start",
            "",
            "    function f():",
            "        # body",
            "        return this.speed + Counter.count",
            "# the end",
            ""));

        Prints([Counter, traffic, MainFile(Script.Listing("import Traffic", "print(Traffic.f())"))], "3");
    }

    [Fact]
    public void C2_a_class_file_may_indent_with_tabs()
    {
        var traffic = F("Traffic.ai", "class Traffic:\n\tvar speed = 3\n\tfunction f():\n\t\treturn this.speed\n");

        Prints([traffic, MainFile(Script.Listing("import Traffic", "print(Traffic.f())"))], "3");
    }

    [Fact]
    public void C2_the_class_block_cannot_be_on_the_header_line()
    {
        Fails([MainFile("import Traffic"), F("Traffic.ai", "class Traffic: var x = 1")], Parse, "Traffic.ai", line: 1);
    }

    [Theory]
    [InlineData("    while true:\n        var x = 1")]
    [InlineData("    for i in range(3):\n        var x = 1")]
    [InlineData("    return 1")]
    [InlineData("    import Counter")]
    [InlineData("    class Other:\n        var y = 1")]
    [InlineData("    this.x = 1")]
    [InlineData("    Counter.bump(1)")]
    public void C2_anything_but_a_member_definition_in_the_class_block_is_a_parse_error_at_its_first_token(string block)
    {
        // Counter.ai is in the project so the only mistake is the line in the block.
        Fails([MainFile("import Traffic"), Counter, F("Traffic.ai", "class Traffic:\n" + block)], Parse, "Traffic.ai", line: 2, column: 5);
    }

    // ---- C3. Member names ----

    [Theory]
    [InlineData("class Traffic:\n    var range = 1", 2, 9, "range")]
    [InlineData("class Traffic:\n    var print = 1", 2, 9, "print")]
    [InlineData("class Traffic:\n    function range():\n        return 1", 2, 14, "range")]
    [InlineData("class Traffic:\n    function f():\n        return 1\n    function f():\n        return 2", 4, 14, "f")]
    [InlineData("class Traffic:\n    function go():\n        return 1\n    var go = 1", 4, 9, "go")]
    [InlineData("class Traffic:\n    private var x = 1\n    public var x = 2", 3, 16, "x")]
    [InlineData("class Traffic:\n    var x = 1\n    private function x():\n        return 1", 3, 22, "x")]
    public void C3_print_range_and_a_second_member_with_one_name_are_parse_errors_at_the_name(
        string trafficText, int line, int column, string name)
    {
        Fails([MainFile("import Traffic"), F("Traffic.ai", trafficText)], Parse, "Traffic.ai", line, column, message: [name]);
    }

    [Theory]
    [InlineData("class Traffic:\n    var if = 1")]
    [InlineData("class Traffic:\n    var import = 1")]
    [InlineData("class Traffic:\n    var this = 1")]
    [InlineData("class Traffic:\n    function while():\n        return 1")]
    [InlineData("class Traffic:\n    function public():\n        return 1")]
    [InlineData("class Traffic:\n    function f(private):\n        return 1")]
    public void C3_a_member_or_parameter_cannot_be_named_with_a_keyword(string trafficText)
    {
        Fails([MainFile("import Traffic"), F("Traffic.ai", trafficText)], Parse, "Traffic.ai", line: 2);
    }

    // ---- C4. Set-up ----

    private static (string Name, string Text) Announcing(string name, string? imports, string message)
        => F($"{name}.ai", Script.Listing(
            [
                .. imports is null ? Array.Empty<string>() : [$"import {imports}"],
                $"class {name}:",
                "    var ready = this.announce()",
                "    function announce():",
                $"        print(\"{message}\")",
                "        return true",
            ]));

    [Fact]
    public void C4_imports_are_followed_depth_first_in_the_order_they_are_written()
    {
        // As AC-6, but main.ai imports B before A: C (imported by B) first, then B, then A.
        var files = new[]
        {
            Announcing("C", null, "C set up"),
            Announcing("A", "C", "A set up"),
            Announcing("B", "C", "B set up"),
            MainFile(Script.Listing("import B", "import A", "print(\"main starts\")")),
        };

        Prints(files, "C set up", "B set up", "A set up", "main starts");
    }

    [Fact]
    public void C4_a_runtime_error_during_set_up_stops_the_run_and_what_was_printed_stays()
    {
        var files = new[]
        {
            Announcing("A", null, "A set up"),
            F("B.ai", Script.Listing("class B:", "    var x = 1 / 0")),
            MainFile(Script.Listing("import A", "import B", "print(\"main\")")),
        };

        Fails(files, Runtime, "B.ai", line: 2, message: ["zero"], prints: ["A set up"]);
    }

    [Fact]
    public void C4_reading_an_attribute_not_set_yet_through_a_method_fails_at_the_member_name()
    {
        var early = F("Early.ai", Script.Listing(
            "class Early:",
            "    var a = this.read_b()",
            "    var b = 1",
            "    function read_b():",
            "        return this.b"));

        Fails([early, MainFile(Script.Listing("import Early", "print(\"main\")"))],
            Runtime, "Early.ai", line: 5, column: 21, message: ["b"], prints: []);
    }

    // ---- C5. public and private ----

    [Fact]
    public void C5_a_method_marked_public_is_called_from_another_file()
    {
        var traffic = F("Traffic.ai", Script.Listing("class Traffic:", "    public function f():", "        return 7"));

        Prints([traffic, MainFile(Script.Listing("import Traffic", "print(Traffic.f())"))], "7");
    }

    [Theory]
    [InlineData("        return Bank.fee()", 21, "fee")]
    [InlineData("        Bank.balance = 0", 14, "balance")]
    public void C5_a_private_member_cannot_be_called_or_changed_from_another_class(string line4, int column, string member)
    {
        var thief = F("Thief.ai", Script.Listing("import Bank", "class Thief:", "    function steal():", line4));

        Fails([Bank, thief, MainFile(Script.Listing("import Thief", "Thief.steal()"))],
            Runtime, "Thief.ai", line: 4, column, message: ["private", member]);
    }

    [Theory]
    [InlineData("print(private)", 1)]
    [InlineData("var x = public", 1)]
    [InlineData("function f():\n    private var x = 1\n    return x", 2)]
    [InlineData("if true:\n    public var x = 1", 2)]
    public void C5_public_and_private_anywhere_in_main_ai_are_parse_errors(string source, int line)
    {
        Fails([MainFile(source)], Parse, "main.ai", line);
    }

    [Theory]
    [InlineData("private class Traffic:\n    var x = 1", 1)]
    [InlineData("public import Counter\nclass Traffic:\n    var x = 1", 1)]
    [InlineData("class Traffic:\n    var x = 1\n    private\n    var y = 2", 3)]
    public void C5_public_and_private_before_anything_but_a_member_are_parse_errors(string trafficText, int line)
    {
        Fails([MainFile("import Traffic"), Counter, F("Traffic.ai", trafficText)], Parse, "Traffic.ai", line);
    }

    // ---- C6. this ----

    [Theory]
    [InlineData("class Traffic:\n    var x = this", 2, 13)]
    [InlineData("class Traffic:\n    function f():\n        var this = 1\n        return 1", 3, 13)]
    [InlineData("class Traffic:\n    function f():\n        return this + 1", 3, 16)]
    public void C6_this_not_followed_by_a_dot_is_a_parse_error_at_this(string trafficText, int line, int column)
    {
        Fails([MainFile("import Traffic"), F("Traffic.ai", trafficText)], Parse, "Traffic.ai", line, column);
    }

    [Theory]
    [InlineData("function f(this):\n    return 1", 1, 12)]
    [InlineData("var x = 1\nthis.x = 2", 2, 1)]
    [InlineData("for i in range(2):\n    print(this.x)", 2, 11)]
    public void C6_this_in_main_ai_is_a_parse_error_at_this(string source, int line, int column)
    {
        Fails([MainFile(source)], Parse, "main.ai", line, column);
    }

    [Fact]
    public void C6_this_changes_an_attribute_and_the_change_is_seen_from_main_ai()
    {
        var traffic = F("Traffic.ai", Script.Listing(
            "class Traffic:",
            "    var speed = 3",
            "    function faster():",
            "        this.speed = this.speed + 1"));

        Prints([traffic, MainFile(Script.Listing("import Traffic", "Traffic.faster()", "Traffic.faster()", "print(Traffic.speed)"))], "5");
    }

    // ---- C7. What a method can see ----

    [Fact]
    public void C7_a_method_variable_is_fresh_on_every_call()
    {
        var fresh = F("Fresh.ai", Script.Listing(
            "class Fresh:",
            "    function count():",
            "        var n = 0",
            "        n = n + 1",
            "        return n"));

        Prints([fresh, MainFile(Script.Listing("import Fresh", "print(Fresh.count(), Fresh.count())"))], "1 1");
    }

    [Fact]
    public void C7_a_method_does_not_see_the_variables_of_a_method_of_another_class_that_called_it()
    {
        var a = F("A.ai", Script.Listing("import B", "class A:", "    function f():", "        var local = 7", "        return B.peek()"));
        var b = F("B.ai", Script.Listing("class B:", "    function peek():", "        return local"));

        Fails([a, b, MainFile(Script.Listing("import A", "print(A.f())"))], Runtime, "B.ai", line: 3, column: 16, message: ["local"]);
    }

    [Fact]
    public void C7_a_method_does_not_see_the_variables_of_a_method_of_its_own_class_that_called_it()
    {
        var t = F("T.ai", Script.Listing(
            "class T:",
            "    function f():",
            "        var local = 7",
            "        return this.g()",
            "    function g():",
            "        return local"));

        Fails([t, MainFile(Script.Listing("import T", "print(T.f())"))], Runtime, "T.ai", line: 6, column: 16, message: ["local"]);
    }

    [Fact]
    public void C7_a_method_does_not_see_a_class_its_own_file_did_not_import()
    {
        // main.ai imports both, A.ai imports nothing. B.ai exists, so the message also says "import" (C9).
        var a = F("A.ai", Script.Listing("class A:", "    function f():", "        return B.x"));
        var b = F("B.ai", Script.Listing("class B:", "    var x = 1"));

        Fails([a, b, MainFile(Script.Listing("import A", "import B", "print(A.f())"))],
            Runtime, "A.ai", line: 3, column: 16, message: ["B", "import"]);
    }

    // ---- C8. import ----

    [Fact]
    public void C8_comments_and_blank_lines_may_come_before_the_imports_of_main_ai()
    {
        Prints([Traffic, MainFile(Script.Listing("# start", "", "import Traffic  # the class", "print(Traffic.speed)"))], "3");
    }

    [Theory]
    [InlineData("import Counter\nimport Counter\nclass Traffic:\n    var x = 1", 2, 8)]
    [InlineData("import Counter\nclass Traffic:\n    function f(Counter):\n        return 1", 3, 16)]
    [InlineData("import Counter\nclass Traffic:\n    function f():\n        var Counter = 1\n        return 1", 4, 13)]
    [InlineData("import Counter\nclass Traffic:\n    function f():\n        for Counter in range(2):\n            print(1)\n        return 1", 4, 13)]
    public void C8_in_a_class_file_an_imported_name_cannot_be_imported_twice_or_reused(string trafficText, int line, int column)
    {
        Fails([MainFile("import Traffic"), Counter, F("Traffic.ai", trafficText)], Parse, "Traffic.ai", line, column, message: ["Counter"]);
    }

    [Fact]
    public void C8_an_import_inside_a_method_is_a_parse_error()
    {
        var traffic = F("Traffic.ai", Script.Joined("class Traffic:", "    function f():", "        import Counter", "        return 1"));

        Fails([MainFile("import Traffic"), Counter, traffic], Parse, "Traffic.ai", line: 3, column: 9);
    }

    // ---- C9. Member access ----

    [Theory]
    [InlineData("print((Traffic).speed)")]
    [InlineData("Traffic.speed.x = 1")]
    [InlineData("Traffic.describe().x = 1")]
    [InlineData("var x = Traffic.")]
    public void C9_only_a_name_or_this_before_the_dot_and_only_one_dot_after(string line2)
    {
        Fails([Traffic, MainFile(Script.Joined("import Traffic", line2))], Parse, "main.ai", line: 2);
    }

    [Theory]
    [InlineData("print(Nope.x)", 1, 7, "Nope")]
    [InlineData("function f(p):\n    return p.x\nprint(f(1))", 2, 12, "p")]
    [InlineData("function g():\n    return 1\nprint(g.x)", 3, 7, "g")]
    [InlineData("import Traffic\nprint(Traffic)", 2, 7, "Traffic")]
    public void C9_a_name_that_is_not_an_imported_class_before_the_dot_fails_at_the_name(string source, int line, int column, string name)
    {
        Fails([Traffic, MainFile(source)], Runtime, "main.ai", line, column, message: [name]);
    }

    [Fact]
    public void C9_method_arguments_are_evaluated_before_the_argument_count_is_checked()
    {
        var main = MainFile(Script.Listing(
            "import Traffic",
            "function show():",
            "    print(\"x\")",
            "    return 1",
            "Traffic.describe(show())"));

        Fails([Traffic, main], Runtime, "main.ai", line: 5, column: 9, message: ["describe"], prints: ["x"]);
    }

    [Fact]
    public void C9_a_public_attribute_changed_by_another_class_is_seen_by_main_ai()
    {
        var setter = F("Setter.ai", Script.Listing("import Traffic", "class Setter:", "    function set():", "        Traffic.speed = 9"));

        Prints([Traffic, setter, MainFile(Script.Listing("import Setter", "import Traffic", "Setter.set()", "print(Traffic.speed)"))], "9");
    }

    [Fact]
    public void C9_member_access_works_in_conditions_loops_and_operators()
    {
        var main = MainFile(Script.Listing(
            "import Counter",
            "while Counter.count < 3:",
            "    Counter.bump(1)",
            "if Counter.count == 3:",
            "    print(\"three\")",
            "var total = 0",
            "for i in range(Counter.count):",
            "    total = total + Counter.bump(0)",
            "print(total, -Counter.count, not Counter.count)"));

        Prints([Counter, main], "three", "9 -3 false");
    }

    // ---- C10. Errors, steps and depth ----

    [Fact]
    public void C10_with_a_lex_error_in_a_class_file_nothing_runs_not_even_set_up()
    {
        var files = new[]
        {
            Announcing("A", null, "A set up"),
            F("B.ai", Script.Listing("class B:", "    var x = 1 ; 2")),
            MainFile(Script.Listing("import A", "import B", "print(\"main\")")),
        };

        Fails(files, Lex, "B.ai", line: 2, column: 15, prints: []);
    }

    [Fact]
    public void C10_with_a_parse_error_in_main_ai_no_class_is_set_up()
    {
        var files = new[]
        {
            Announcing("A", null, "A set up"),
            MainFile(Script.Listing("import A", "print(1)", "var x =")),
        };

        Fails(files, Parse, "main.ai", line: 3, prints: []);
    }

    [Fact]
    public void C10_an_error_two_classes_deep_is_reported_in_the_innermost_file()
    {
        var calc = F("Calc.ai", Script.Listing("class Calc:", "    function divide(a, b):", "        return a / b"));
        var a = F("A.ai", Script.Listing("import Calc", "class A:", "    function f():", "        return Calc.divide(1, 0)"));

        Fails([calc, a, MainFile(Script.Listing("import A", "print(A.f())"))], Runtime, "Calc.ai", line: 3, column: 18, message: ["zero"]);
    }

    private static readonly (string Name, string Text) Deep = F("Deep.ai", Script.Listing(
        "class Deep:",
        "    function down(n):",
        "        if n == 0:",
        "            return 0",
        "        return this.down(n - 1)"));

    private static (string Name, string Text) MainGoingDown(int functionDepth, int methodDepth)
        => MainFile(Script.Listing(
            "import Deep",
            "function down(n):",
            "    if n == 0:",
            $"        return Deep.down({methodDepth})",
            "    return down(n - 1)",
            $"print(down({functionDepth}))"));

    [Fact]
    public void C10_a_chain_of_50_function_calls_then_50_method_calls_succeeds()
    {
        // down(49) … down(0) are 50 calls, Deep.down(49) … Deep.down(0) 50 more: 100 in progress at once.
        Prints([Deep, MainGoingDown(49, 49)], "0");
    }

    [Fact]
    public void C10_the_call_limit_counts_functions_and_methods_together()
    {
        // 121 function calls, then 121 method calls: each kind alone stays under 200, together they do not.
        var outcome = Project.Run(Deep, MainGoingDown(120, 120))
            .ShouldFail(Runtime, line: null, messageContains: ["calls"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    [Fact]
    public void C10_endless_recursion_between_two_methods_of_a_class_stops_with_the_call_limit()
    {
        var pong = F("Pong.ai", Script.Listing(
            "class Pong:",
            "    function ping(n):",
            "        return this.pong(n + 1)",
            "    function pong(n):",
            "        return this.ping(n + 1)"));

        Fails([pong, MainFile(Script.Listing("import Pong", "Pong.ping(0)"))], Runtime, "Pong.ai", line: null, message: ["calls"], prints: []);
    }

    [Fact]
    public void C10_endless_recursion_during_set_up_stops_with_the_call_limit_and_main_never_starts()
    {
        var loop = F("Loop.ai", Script.Listing(
            "class Loop:",
            "    var x = this.forever(0)",
            "    function forever(n):",
            "        return this.forever(n + 1)"));

        Fails([loop, MainFile(Script.Listing("import Loop", "print(\"never\")"))], Runtime, "Loop.ai", line: null, message: ["calls"], prints: []);
    }

    // ---- C11. Words ----

    // The `class` rows of spec 001's R2 theory (LanguageRulesTests), at the same positions. Spec 005 C11:
    // `class` in main.ai is a Parse error at `class`, and the message does not contain "not supported yet".
    [Theory]
    [InlineData("var x = 1 + class", 1, 13)]
    [InlineData("print(1, class)", 1, 10)]
    [InlineData("class", 1, 1)]
    [InlineData("print(1 class 2)", 1, 9)]
    [InlineData("var x class", 1, 7)]
    [InlineData("for i class range(3):\n    print(1)", 1, 7)]
    [InlineData("function f():\n    class X:\n        var x = 1", 2, 5)]
    public void C11_class_anywhere_in_main_ai_is_a_parse_error_at_class_that_no_longer_says_not_supported_yet(
        string source, int line, int column)
    {
        Fails([MainFile(source)], Parse, "main.ai", line, column, messageNot: [NotSupportedYet]);
    }

    [Fact]
    public void C11_the_same_class_rows_through_Run_give_the_same_error()
    {
        Script.Run("print(1, class)").ShouldFail(Parse, line: 1, column: 10, prints: [], file: "main.ai", messageDoesNotContain: [NotSupportedYet]);
    }

    [Fact]
    public void C11_continue_in_a_method_still_says_not_supported_yet()
    {
        var t = F("T.ai", Script.Listing("class T:", "    function f():", "        for i in range(3):", "            continue"));

        Fails([MainFile("import T"), t], Parse, "T.ai", line: 4, column: 13, message: ["continue", NotSupportedYet]);
    }

    [Theory]
    [InlineData("function import():\n    return 1")]
    [InlineData("function f(private):\n    return 1")]
    [InlineData("for public in range(3):\n    print(1)")]
    [InlineData("import = 1")]
    public void C11_the_new_words_cannot_name_functions_parameters_or_loop_variables(string source)
    {
        Fails([MainFile(source)], Parse, "main.ai", line: 1);
    }

    [Fact]
    public void C11_number_literals_are_unchanged_next_to_member_access()
    {
        Prints([Traffic, MainFile(Script.Listing("import Traffic", "print(Traffic.speed + 0.5, 3.14, Traffic.speed * 1.5)"))], "3.5 3.14 4.5");
    }
}
