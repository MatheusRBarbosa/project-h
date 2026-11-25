namespace ProjectH.Scripting.Tests;

/// <summary>
/// One failing program of spec 001 with what its criterion states about it.
/// A null <see cref="Prints"/>, <see cref="Kind"/>, <see cref="Line"/> or <see cref="Column"/> means the
/// criterion does not state it, so it is not asserted.
/// </summary>
public sealed record FailingProgram(string Id, string Source)
{
    /// <summary>The exact WriteLine calls before the failure. Empty: "prints nothing".</summary>
    public string[]? Prints { get; init; }

    public ScriptErrorKind? Kind { get; init; }
    public int? Line { get; init; }
    public int? Column { get; init; }

    /// <summary>"message contains": each part must be in Error.Message, ignoring case.</summary>
    public string[] MessageContains { get; init; } = [];

    /// <summary>"message does not contain": no part may be in Error.Message, ignoring case.</summary>
    public string[] MessageDoesNotContain { get; init; } = [];

    /// <summary>Null: default options.</summary>
    public int? MaxSteps { get; init; }

    public RunOutcome Run()
        => Script.Run(Source, MaxSteps is int steps ? new ScriptOptions(MaxSteps: steps) : null, Id);

    /// <summary>Runs the program and asserts what the criterion states, nothing more.</summary>
    public RunOutcome RunAndCheck()
        => Run().ShouldFail(Kind, Line, Column, MessageContains, Prints, messageDoesNotContain: MessageDoesNotContain);
}

/// <summary>
/// Every failing program of spec 001, in the order of the spec. The tests of each criterion take their
/// programs from here by id, and AC-7 and AC-40 ("for every failing program in this spec") run all of them.
///
/// Listing(…) is a source listing of the spec (every line ends with "\n"); Joined(…) is a table row whose
/// lines the spec separates with "/" (no line ending after the last line). Sources the spec gives as a
/// C# string literal are written here as that literal.
/// </summary>
public static class FailingPrograms
{
    // Declared in this class so the short names can never be taken for a namespace of the implementation.
    private const ScriptErrorKind Lex = ScriptErrorKind.Lex;
    private const ScriptErrorKind Parse = ScriptErrorKind.Parse;
    private const ScriptErrorKind Runtime = ScriptErrorKind.Runtime;

    /// <summary>"Parse or Runtime; do not assert the kind".</summary>
    private static readonly ScriptErrorKind? AnyKind = null;

    /// <summary>The criterion gives no line.</summary>
    private static readonly int? AnyLine = null;

    /// <summary>"Prints nothing": zero WriteLine calls.</summary>
    private static readonly string[] Nothing = [];

    /// <summary>The criterion says nothing about the output, so it is not asserted.</summary>
    private static readonly string[]? NotStated = null;

    public static IReadOnlyList<FailingProgram> All { get; } =
    [
        // AC-6 Runs do not share anything. This is the second call; the first one ran `var a = 1`.
        Fails("AC-6 second run: print(a)", "print(a)", NotStated, Runtime, line: 1),

        // AC-19 A block can use and change outer variables; its own variables end with it.
        Fails("AC-19",
            Script.Listing(
                "var x = 1",
                "if true:",
                "    var y = 2",
                "    x = x + y",
                "    print(x, y)",
                "print(x)",
                "print(y)"),
            Printed("3 2", "3"), Runtime, line: 7, column: 7, message: ["y"]),

        // AC-22 Variable errors.
        Fails("AC-22 row 1: var x", "var x", Nothing, Parse, line: 1),
        Fails("AC-22 row 2: var x twice in one block",
            Script.Joined("""print("a")""", "var x = 1", "var x = 2"),
            Printed("a"), Runtime, line: 3, message: ["x"]),
        Fails("AC-22 row 3: x = 5", "x = 5", Nothing, Runtime, line: 1, message: ["x"]),
        Fails("AC-22 row 4: print(total)", "print(total)", Nothing, Runtime, line: 1, column: 7, message: ["total"]),
        Fails("AC-22 row 5: print(x) before var x", Script.Joined("print(x)", "var x = 1"), Nothing, Runtime, line: 1),
        Fails("AC-22 row 6: print(A)", Script.Joined("var a = 1", "print(A)"), Nothing, Runtime, line: 2, message: ["A"]),
        Fails("AC-22 row 7: var ok = True", "var ok = True", Nothing, Runtime, line: 1, message: ["True"]),

        // AC-23 Error columns count from 1, a tab is one column.
        Fails("AC-23 four spaces: column 11", "if true:\n    print(missing)", NotStated, Runtime, line: 2, column: 11),
        Fails("AC-23 one tab: column 8", "if true:\n\tprint(missing)", NotStated, Runtime, line: 2, column: 8),

        // AC-27 for … in range, second table: fails at line 1 and prints nothing. The body is `    print(i)`.
        Fails("AC-27 error row 1: range of a string",
            Script.Listing("""for i in range("3"):""", "    print(i)"), Nothing, Runtime, line: 1),
        Fails("AC-27 error row 2: range(1.5)",
            Script.Listing("for i in range(1.5):", "    print(i)"), Nothing, Runtime, line: 1),
        Fails("AC-27 error row 3: range()",
            Script.Listing("for i in range():", "    print(i)"), Nothing, Runtime, line: 1),
        Fails("AC-27 error row 4: range(1, 2, 3)",
            Script.Listing("for i in range(1, 2, 3):", "    print(i)"), Nothing, Runtime, line: 1),
        Fails("AC-27 error row 5: for i in 5:",
            Script.Listing("for i in 5:", "    print(i)"), Nothing, AnyKind, line: 1),
        Fails("AC-27 error row 6: for i range(3):",
            Script.Listing("for i range(3):", "    print(i)"), Nothing, Parse, line: 1),
        // AC-27, last sentence: the one-line program.
        Fails("AC-27 var r = range(3)", "var r = range(3)", NotStated, AnyKind, line: 1),

        // AC-28 The range bounds are read once; the loop variable ends with the loop.
        Fails("AC-28",
            Script.Listing(
                "var n = 3",
                "var total = 0",
                "for i in range(n):",
                "    n = 10",
                "    total = total + i",
                "print(total, n)",
                "print(i)"),
            Printed("3 10"), Runtime, line: 7, message: ["i"]),

        // AC-31 A Runtime error stops the program and keeps what was printed.
        Fails("AC-31 print(1 / 0)",
            Script.Listing("""print("before")""", "print(1 / 0)", """print("after")"""),
            Printed("before"), Runtime, line: 2, message: ["zero"]),
        Fails("AC-31 print(5 % 0)",
            Script.Listing("""print("before")""", "print(5 % 0)", """print("after")"""),
            Printed("before"), Runtime, line: 2, message: ["zero"]),

        // AC-32 A Runtime error inside a loop reports the line of the statement.
        Fails("AC-32",
            Script.Listing(
                "var i = 0",
                "while i < 3:",
                "    print(10 / (2 - i))",
                "    i = i + 1"),
            Printed("5", "10"), Runtime, line: 3),

        // AC-33 A Lex or Parse error means nothing runs.
        Fails("AC-33 parse error: var x =",
            Script.Listing("""print("before")""", "var x =", """print("after")"""),
            Nothing, Parse, line: 2),
        Fails("AC-33 lex error: var x = 1 @ 2",
            Script.Listing("""print("before")""", "var x = 1 @ 2"),
            Nothing, Lex, line: 2, column: 11),

        // AC-34 Operators reject the wrong kinds of value: one-line programs.
        Fails("AC-34 row 1: string - number", """print("a" - 1)""", Nothing, Runtime, line: 1),
        Fails("AC-34 row 2: string * number", """print("ab" * 2)""", Nothing, Runtime, line: 1),
        Fails("AC-34 row 3: true + 1", "print(true + 1)", Nothing, Runtime, line: 1),
        Fails("AC-34 row 4: null + 1", "print(null + 1)", Nothing, Runtime, line: 1),
        Fails("AC-34 row 5: true / 2", "print(true / 2)", Nothing, Runtime, line: 1),
        Fails("AC-34 row 6: minus a string", """print(-"a")""", Nothing, Runtime, line: 1),
        Fails("AC-34 row 7: number < string", """print(1 < "2")""", Nothing, Runtime, line: 1),
        Fails("AC-34 row 8: string < string", """print("a" < "b")""", Nothing, Runtime, line: 1),
        // AC-34 "And the line is the line of the operation".
        Fails("AC-34 line of the operation",
            Script.Listing("var a = \"5\"", "var b = 2", "print(a * b)"),
            NotStated, Runtime, line: 3),

        // AC-35 Lex errors.
        Fails("AC-35 row 1: semicolon", "var x = 1;", Nothing, Lex, line: 1, column: 10),
        Fails("AC-35 row 2: parentheses and a brace", "if (1 < 2) {", Nothing, Lex, line: 1, column: 12),
        Fails("AC-35 row 3: &&", "if true && false:", Nothing, Lex, line: 1, column: 9),
        Fails("AC-35 row 4: string never closed", """print("abc)""", Nothing, Lex, line: 1, column: 7),
        Fails("AC-35 row 5: closed with the other quote", """print('abc")""", Nothing, Lex, line: 1, column: 7),
        Fails("AC-35 row 6: unknown escape", """print("a\qb")""", Nothing, Lex, line: 1),
        Fails("AC-35 row 7: string split over two lines",
            Script.Joined("""print("abc""", """def")"""), Nothing, Lex, line: 1, column: 7),

        // AC-36 Parse errors.
        Fails("AC-36 row 1: missing colon",
            Script.Joined("var x = 2", "if x > 1", "    print(x)"), Nothing, Parse, line: 2),
        Fails("AC-36 row 2: body on the header line", "if true: print(1)", Nothing, Parse, line: 1),
        Fails("AC-36 row 3: parenthesis never closed", "var x = (1 + 2", Nothing, Parse, line: 1),
        Fails("AC-36 row 4: missing right operand", "var x = 1 +", Nothing, Parse, line: 1),
        Fails("AC-36 row 5: x += 1", Script.Joined("var x = 1", "x += 1"), Nothing, Parse, line: 2),
        Fails("AC-36 row 6: if x = 1:",
            Script.Joined("var x = 1", "if x = 1:", "    print(x)"), Nothing, Parse, line: 2),
        Fails("AC-36 row 7: else without if", Script.Joined("else:", "    print(1)"), Nothing, Parse, line: 1),
        Fails("AC-36 row 8: elif without if", Script.Joined("elif true:", "    print(1)"), Nothing, Parse, line: 1),
        Fails("AC-36 row 9: else if",
            Script.Joined("if false:", "    print(1)", "else if true:", "    print(2)"), Nothing, Parse, line: 3),
        Fails("AC-36 row 10: 1 < 2 < 3", "print(1 < 2 < 3)", Nothing, Parse, line: 1),
        Fails("AC-36 row 11: two strings side by side", """print("a" "b")""", Nothing, Parse, line: 1),
        Fails("AC-36 row 12: print without parentheses", "print \"hi\"", Nothing, Parse, line: 1),
        Fails("AC-36 row 13: while without a condition",
            Script.Joined("while:", "    print(1)"), Nothing, Parse, line: 1),

        // AC-37 Reserved words say "not supported yet".
        // Rows 1 (`function foo(a, b):`) and 3 (`return 1`) are replaced by spec 004 F11: `function` and
        // `return` are working keywords now. Row 1 is a valid definition (FunctionRulesTests, F11) and row 3
        // is spec 004 AC-28 row 1 (FunctionFailingPrograms). The ids of the remaining rows are unchanged.
        // Row 2 is replaced by spec 005 AC-16 (C11): `class` works now, so in main.ai it is still a Parse error
        // at line 1, column 1 whose message contains "class", but the message no longer says "not supported yet".
        Fails("AC-37 row 2: class",
            Script.Joined("class Person:", "    var name = 'x'"),
            Nothing, Parse, line: 1, column: 1, message: ["class"]) with { MessageDoesNotContain = ["not supported yet"] },
        Fails("AC-37 row 4: break",
            Script.Joined("""print("a")""", "while true:", "    break"),
            Nothing, Parse, line: 3, column: 5, message: ["break", "not supported yet"]),
        Fails("AC-37 row 5: continue",
            Script.Joined("for i in range(3):", "    continue"),
            Nothing, Parse, line: 2, column: 5, message: ["continue", "not supported yet"]),

        // AC-38 Keywords and reserved words cannot be variable names.
        Fails("AC-38 var class = 1", "var class = 1", NotStated, Parse, line: 1),
        Fails("AC-38 var function = 1", "var function = 1", NotStated, Parse, line: 1),
        Fails("AC-38 var if = 1", "var if = 1", NotStated, Parse, line: 1),
        Fails("AC-38 var true = 1", "var true = 1", NotStated, Parse, line: 1),
        Fails("AC-38 var in = 1", "var in = 1", NotStated, Parse, line: 1),

        // AC-39 Unknown function.
        Fails("AC-39 pritn", """pritn("x")""", NotStated, Runtime, line: 1, message: ["pritn"]),
        Fails("AC-39 Print", """Print("x")""", NotStated, Runtime, line: 1, message: ["Print"]),

        // AC-43 A header needs an indented block.
        Fails("AC-43 row 1: body not indented",
            Script.Joined("if true:", """print("x")"""), Nothing, Parse, line: 1),
        Fails("AC-43 row 2: header ends the program", "while true:", Nothing, Parse, line: 1),
        Fails("AC-43 row 3: only a comment in the block",
            Script.Joined("if true:", "    # only a comment", """print("x")"""), Nothing, Parse, line: 1),
        Fails("AC-43 row 4: else without a block",
            Script.Joined("if true:", """    print("a")""", "else:", """print("b")"""), Nothing, Parse, line: 3),

        // AC-44 Unexpected indentation.
        Fails("AC-44 row 1: first line indented", """    print("a")""", Nothing, Parse, line: 1),
        Fails("AC-44 row 2: indented without a header",
            Script.Joined("""print("a")""", """    print("b")"""), Nothing, Parse, line: 2),
        Fails("AC-44 row 3: 4 spaces then 6",
            Script.Joined("if true:", """    print("a")""", """      print("b")"""), Nothing, Parse, line: 3),

        // AC-45 Going back to an indentation that matches no open block (8 spaces, then 4).
        Fails("AC-45", "if true:\n        print(\"a\")\n    print(\"b\")", Nothing, Parse, line: 3),

        // AC-46 Tabs and spaces cannot be mixed in one file.
        Fails("AC-46 tab block then space block",
            "if true:\n\tprint(\"a\")\nif true:\n    print(\"b\")", Nothing, Parse, line: 4),
        Fails("AC-46 a space then a tab",
            "if true:\n \tprint(\"a\")", Nothing, Parse, line: 2),

        // AC-48 An endless loop ends with an error instead of hanging. MaxSteps 1000.
        // Line (1 or 2) and the printed lines (1 to 1000, all "tick") are asserted by the AC-48 test itself.
        Fails("AC-48",
            Script.Listing("while true:", """    print("tick")"""),
            NotStated, Runtime, AnyLine, message: ["step limit"], maxSteps: 1000),

        // AC-49 The limit counts work, not source length: range(1000) with MaxSteps 100.
        Fails("AC-49 range(1000)",
            Script.Listing(
                "var total = 0",
                "for i in range(1000):",
                "    total = total + i",
                "print(total)"),
            Nothing, Runtime, AnyLine, message: ["step limit"], maxSteps: 100),

        // AC-50 Defaults: an endless loop under the default limit (options not passed).
        Fails("AC-50 endless loop",
            Script.Listing("while true:", "    var x = 1"),
            NotStated, Runtime, AnyLine, message: ["step limit"]),
    ];

    private static readonly Dictionary<string, FailingProgram> ById = All.ToDictionary(program => program.Id);

    public static FailingProgram Get(string id)
        => ById.TryGetValue(id, out var program)
            ? program
            : throw new ArgumentException($"There is no failing program with the id \"{id}\".", nameof(id));

    /// <summary>Runs the program with this id and asserts what its criterion states.</summary>
    public static RunOutcome Check(string id) => Get(id).RunAndCheck();

    /// <summary>
    /// Theory rows: the ids of the programs of one criterion ("AC-22") or of one of its tables ("AC-34 row").
    /// </summary>
    public static IEnumerable<object[]> Rows(string prefix)
    {
        var ids = All
            .Select(program => program.Id)
            .Where(id => id == prefix || id.StartsWith(prefix + " ", StringComparison.Ordinal))
            .ToArray();

        if (ids.Length == 0)
        {
            throw new ArgumentException($"No failing program has an id starting with \"{prefix}\".", nameof(prefix));
        }

        return ids.Select(id => new object[] { id });
    }

    /// <summary>Theory rows: the id of every failing program of the spec.</summary>
    public static IEnumerable<object[]> AllRows() => All.Select(program => new object[] { program.Id });

    private static string[] Printed(params string[] lines) => lines;

    private static FailingProgram Fails(
        string id,
        string source,
        string[]? prints,
        ScriptErrorKind? kind,
        int? line,
        int? column = null,
        string[]? message = null,
        int? maxSteps = null)
        => new(id, source)
        {
            Prints = prints,
            Kind = kind,
            Line = line,
            Column = column,
            MessageContains = message ?? [],
            MaxSteps = maxSteps,
        };
}
