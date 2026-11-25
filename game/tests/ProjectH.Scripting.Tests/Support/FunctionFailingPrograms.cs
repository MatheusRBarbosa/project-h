using System.Text;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Every failing program of spec 004 (ai language: functions), in the order of the spec. The tests of each
/// criterion take their programs from here by id, and AC-32 ("for every failing program in this spec") runs
/// all of them. Ids start with "004 " so a failure report can never be mistaken for a criterion of spec 001.
///
/// Listing(…) is a source listing of the spec (every line ends with "\n"); Joined(…) is a table row whose
/// lines the spec separates with "/" (no line ending after the last line).
///
/// Programs marked <c>notSupportedYetGone</c> are Parse errors caused by <c>function</c> or <c>return</c>.
/// Spec 004 ("In scope", F7, F11) says these words stop giving the "not supported yet" error, so for them the
/// message must not contain that phrase. Without this check those rows would already pass against the
/// spec 001 implementation, which rejects every <c>function</c> line at line 1 with "not supported yet".
/// </summary>
public static class FunctionFailingPrograms
{
    public const string NotSupportedYet = "not supported yet";

    private const ScriptErrorKind Parse = ScriptErrorKind.Parse;
    private const ScriptErrorKind Runtime = ScriptErrorKind.Runtime;

    /// <summary>The criterion gives no line (or gives a choice the test itself checks).</summary>
    private static readonly int? AnyLine = null;

    /// <summary>"Prints nothing": zero WriteLine calls.</summary>
    private static readonly string[] Nothing = [];

    /// <summary>The criterion says nothing about the output, so it is not asserted.</summary>
    private static readonly string[]? NotStated = null;

    private static readonly HashSet<string> MustNotSayNotSupportedYet = [];

    public static IReadOnlyList<FailingProgram> All { get; } = Build();

    private static List<FailingProgram> Build()
    {
        var all = new List<FailingProgram>();

        void Fails(
            string id,
            string source,
            string[]? prints,
            ScriptErrorKind? kind,
            int? line,
            int? column = null,
            string[]? message = null,
            int? maxSteps = null,
            bool notSupportedYetGone = false)
        {
            all.Add(new FailingProgram(id, source)
            {
                Prints = prints,
                Kind = kind,
                Line = line,
                Column = column,
                MessageContains = message ?? [],
                MaxSteps = maxSteps,
            });

            if (notSupportedYetGone)
            {
                MustNotSayNotSupportedYet.Add(id);
            }
        }

        // AC-11 Variables of a call end with it; every call starts fresh.
        Fails("004 AC-11",
            Script.Listing(
                "function counter():",
                "    var count = 0",
                "    count = count + 1",
                "    return count",
                "print(counter(), counter())",
                "print(count)"),
            ["1 1"], Runtime, line: 6, message: ["count"]);

        // AC-14 A function does not see its caller's variables.
        Fails("004 AC-14",
            Script.Listing(
                "function peek():",
                "    return secret",
                "function caller():",
                "    var secret = 1",
                "    return peek()",
                "print(caller())"),
            Nothing, Runtime, line: 2, column: 12, message: ["secret"]);

        // AC-15 A function does not see variables inside top-level blocks.
        Fails("004 AC-15",
            Script.Listing(
                "function read_hidden():",
                "    return hidden",
                "if true:",
                "    var hidden = 1",
                "    print(read_hidden())"),
            Nothing, Runtime, line: 2, message: ["hidden"]);

        // AC-16, second program: a top-level variable must exist when the line runs.
        Fails("004 AC-16 limit created after the call",
            Script.Listing(
                "print(get_limit())",
                "var limit = 5",
                "function get_limit():",
                "    return limit"),
            Nothing, Runtime, line: 4, message: ["limit"]);

        // AC-17 `var` with a parameter's name in the body's own block is an error.
        Fails("004 AC-17",
            Script.Listing(
                "function f(a):",
                "    var a = 2",
                "    return a",
                "print(f(1))"),
            Nothing, Runtime, line: 2);

        // AC-19 Endless recursion stops with an error.
        Fails("004 AC-19 forever",
            Script.Listing(
                """print("before")""",
                "function forever(n):",
                "    return forever(n + 1)",
                "forever(0)"),
            ["before"], Runtime, line: 3, message: ["function calls"]);
        // Error.Line is 2 or 4: asserted by the AC-19 test itself.
        Fails("004 AC-19 ping pong",
            Script.Listing(
                "function ping():",
                "    return pong()",
                "function pong():",
                "    return ping()",
                "ping()"),
            Nothing, Runtime, AnyLine, message: ["function calls"]);

        // AC-20 Function bodies count toward the step limit.
        // The printed lines (1 to 1000, all "tick") are asserted by the AC-20 test itself.
        Fails("004 AC-20 tick",
            Script.Listing(
                "function tick():",
                """    print("tick")""",
                "while true:",
                "    tick()"),
            NotStated, Runtime, AnyLine, message: ["step limit"], maxSteps: 1000);
        // Default options. Error.Line is 2 or 3: asserted by the AC-20 test itself.
        Fails("004 AC-20 spin",
            Script.Listing(
                "function spin():",
                "    while true:",
                "        var x = 1",
                "spin()"),
            NotStated, Runtime, AnyLine, message: ["step limit"]);

        // AC-21 An error inside a function points into the function.
        Fails("004 AC-21 divide",
            Script.Listing(
                "function divide(a, b):",
                "    return a / b",
                "print(divide(6, 3))",
                "print(divide(1, 0))"),
            ["2"], Runtime, line: 2, column: 14, message: ["zero"]);
        Fails("004 AC-21 inner and outer",
            Script.Listing(
                "function inner():",
                "    return missing",
                "function outer():",
                "    return inner()",
                """print("a")""",
                "print(outer())"),
            ["a"], Runtime, line: 2, column: 12, message: ["missing"]);

        // AC-22 Wrong number of arguments.
        Fails("004 AC-22 row 1: area(2)",
            Script.Joined("function area(w, h):", "    return w * h", "print(area(2))"),
            Nothing, Runtime, line: 3, column: 7, message: ["area"]);
        Fails("004 AC-22 row 2: area(1, 2, 3)",
            Script.Joined("function area(w, h):", "    return w * h", "print(area(1, 2, 3))"),
            Nothing, Runtime, line: 3, column: 7, message: ["area"]);
        Fails("004 AC-22 row 3: now(5)",
            Script.Joined("function now():", "    return 1", "now(5)"),
            Nothing, Runtime, line: 3, column: 1, message: ["now"]);

        // AC-23 A function's name is not a value.
        Fails("004 AC-23",
            Script.Listing(
                "function area(w, h):",
                "    return w * h",
                "var a = area"),
            Nothing, Runtime, line: 3, column: 9, message: ["area"]);

        // AC-24 Unknown and miscased function names.
        Fails("004 AC-24",
            Script.Listing(
                "function Greet():",
                """    print("hi")""",
                "greet()"),
            Nothing, Runtime, line: 3, column: 1, message: ["greet"]);

        // AC-25 Definition mistakes are Parse errors at line 1.
        Fails("004 AC-25 row 1: no colon",
            Script.Joined("function greet(name)", "    print(name)"),
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        Fails("004 AC-25 row 2: no parentheses",
            Script.Joined("function greet:", "    print(1)"),
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        Fails("004 AC-25 row 3: no name",
            Script.Joined("function (a):", "    print(a)"),
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        Fails("004 AC-25 row 4: missing comma",
            Script.Joined("function greet(a b):", "    print(a)"),
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        Fails("004 AC-25 row 5: extra comma",
            Script.Joined("function greet(a,):", "    print(a)"),
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        Fails("004 AC-25 row 6: number as a parameter",
            Script.Joined("function greet(1):", "    print(1)"),
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        Fails("004 AC-25 row 7: string as a parameter",
            Script.Joined("function greet(\"a\"):", "    print(1)"),
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        Fails("004 AC-25 row 8: no block",
            Script.Joined("function greet(a):", "print(a)"),
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        Fails("004 AC-25 row 9: header ends the program",
            "function greet(a):",
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        Fails("004 AC-25 row 10: body on the header line",
            "function greet(a): return a",
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        Fails("004 AC-25 row 11: keyword as the name",
            Script.Joined("function if(a):", "    return a"),
            Nothing, Parse, line: 1, notSupportedYetGone: true);
        // The error here is about `class` (reserved in spec 004 F11, a keyword since spec 005 C11): no message check.
        Fails("004 AC-25 row 12: reserved word as a parameter",
            Script.Joined("function greet(class):", "    return 1"),
            Nothing, Parse, line: 1);
        Fails("004 AC-25 row 13: same parameter twice",
            Script.Joined("function greet(a, a):", "    return a"),
            Nothing, Parse, line: 1, notSupportedYetGone: true);

        // AC-26 Names a function cannot have.
        Fails("004 AC-26 row 1: tax defined twice",
            Script.Joined("""print("before")""", "function tax():", "    return 1", "function tax():", "    return 2"),
            Nothing, Parse, line: 4, column: 10, message: ["tax"], notSupportedYetGone: true);
        Fails("004 AC-26 row 2: named print",
            Script.Joined("function print(a):", "    return a"),
            Nothing, Parse, line: 1, column: 10, message: ["print"], notSupportedYetGone: true);
        Fails("004 AC-26 row 3: named range",
            Script.Joined("function range(a):", "    return a"),
            Nothing, Parse, line: 1, column: 10, message: ["range"], notSupportedYetGone: true);

        // AC-27 Functions only at the top level: Parse at line 2, column 5.
        Fails("004 AC-27 row 1: inside if",
            Script.Joined("if true:", "    function f():", "        return 1"),
            Nothing, Parse, line: 2, column: 5, notSupportedYetGone: true);
        Fails("004 AC-27 row 2: inside a function",
            Script.Joined("function outer():", "    function inner():", "        return 1", "    return inner()"),
            Nothing, Parse, line: 2, column: 5, notSupportedYetGone: true);
        Fails("004 AC-27 row 3: inside for",
            Script.Joined("for i in range(2):", "    function f():", "        return i"),
            Nothing, Parse, line: 2, column: 5, notSupportedYetGone: true);

        // AC-28 `return` outside a function. The message does not contain "not supported yet".
        Fails("004 AC-28 row 1: return 1", "return 1",
            Nothing, Parse, line: 1, column: 1, notSupportedYetGone: true);
        Fails("004 AC-28 row 2: return", "return",
            Nothing, Parse, line: 1, column: 1, notSupportedYetGone: true);
        Fails("004 AC-28 row 3: inside a top-level if",
            Script.Joined("if true:", "    return"),
            Nothing, Parse, line: 2, column: 5, notSupportedYetGone: true);
        Fails("004 AC-28 row 4: after a function",
            Script.Joined("function f():", "    return 1", "return 2"),
            Nothing, Parse, line: 3, column: 1, notSupportedYetGone: true);

        // AC-29 `class`, `break` and `continue` are still reserved, also inside functions.
        // Row 1 is replaced by spec 005 AC-16 (C11): `class` works now, so in main.ai it is still a Parse error at
        // line 1, column 1 whose message contains "class", but the message no longer says "not supported yet".
        Fails("004 AC-29 row 1: class",
            Script.Joined("class Person:", "    var name = 'x'"),
            Nothing, Parse, line: 1, column: 1, message: ["class"], notSupportedYetGone: true);
        Fails("004 AC-29 row 2: break inside a function",
            Script.Joined("function f():", "    while true:", "        break"),
            Nothing, Parse, line: 3, column: 9, message: ["break", NotSupportedYet]);
        Fails("004 AC-29 row 3: continue inside a function",
            Script.Joined("function f():", "    for i in range(3):", "        continue"),
            Nothing, Parse, line: 3, column: 9, message: ["continue", NotSupportedYet]);

        // AC-30 Large and hostile programs return a result (rows that fail).
        Fails("004 AC-30 row 2: 200,000 arguments",
            Script.Joined("function f(a):", "    return a", "print(f(1" + Repeat(", 1", 199_999) + "))"),
            NotStated, Runtime, line: 3);
        Fails("004 AC-30 row 3: nested expression around endless recursion",
            Script.Joined("function f(n):", "    return 1 + (1 + (1 + (1 + f(n + 1))))", "f(0)"),
            NotStated, Runtime, AnyLine);

        // AC-31 Runs do not share functions. This is the second call; the first one defined `stored`.
        Fails("004 AC-31 second run: print(stored())", "print(stored())",
            NotStated, Runtime, line: 1, message: ["stored"]);

        // ---- Added after RED (answers to the qa-agent) ----

        // AC-34 Arguments are evaluated before the argument count is checked (F5).
        Fails("004 AC-34",
            Script.Listing(
                "function show(label):",
                "    print(label)",
                "    return 1",
                "function pair(a, b):",
                "    return a + b",
                """print(pair(show("x")))"""),
            ["x"], Runtime, line: 6, column: 7, message: ["pair"]);

        // AC-35 A function cannot see the loop variable of the `for` it is called from (F6).
        Fails("004 AC-35",
            Script.Listing(
                "function show():",
                "    return i",
                "for i in range(2):",
                "    print(show())"),
            Nothing, Runtime, line: 2, column: 12, message: ["i"]);

        // AC-36 `return` in the middle of a line points at `return` (F7).
        Fails("004 AC-36 row 1: var x = return", "var x = return",
            Nothing, Parse, line: 1, column: 9, notSupportedYetGone: true);
        Fails("004 AC-36 row 2: if true: return", "if true: return",
            Nothing, Parse, line: 1, column: 10, notSupportedYetGone: true);
        Fails("004 AC-36 row 3: var x = (1 return)", "var x = (1 return)",
            Nothing, Parse, line: 1, column: 12, notSupportedYetGone: true);
        Fails("004 AC-36 row 4: else return",
            Script.Joined("if false:", "    print(1)", "else return"),
            Nothing, Parse, line: 3, column: 6, notSupportedYetGone: true);
        Fails("004 AC-36 row 5: var x = return inside a function",
            Script.Joined("function f():", "    var x = return"),
            Nothing, Parse, line: 2, column: 13, notSupportedYetGone: true);

        // AC-37 `function` in the middle of a line points at `function` (F2).
        Fails("004 AC-37 row 1: x = function",
            Script.Joined("var x = 1", "x = function"),
            Nothing, Parse, line: 2, column: 5, notSupportedYetGone: true);
        Fails("004 AC-37 row 2: while function:",
            Script.Joined("while function:", "    print(1)"),
            Nothing, Parse, line: 1, column: 7, notSupportedYetGone: true);
        Fails("004 AC-37 row 3: print(function)", "print(function)",
            Nothing, Parse, line: 1, column: 7, notSupportedYetGone: true);
        // AC-37, last sentence: a line that starts with `function` is a definition; only Parse at line 1 (F1).
        Fails("004 AC-37 function(1)", "function(1)",
            NotStated, Parse, line: 1, notSupportedYetGone: true);

        return all;
    }

    private static string Repeat(string text, int count) => new StringBuilder(text.Length * count).Insert(0, text, count).ToString();

    private static readonly Dictionary<string, FailingProgram> ById = All.ToDictionary(program => program.Id);

    public static FailingProgram Get(string id)
        => ById.TryGetValue(id, out var program)
            ? program
            : throw new ArgumentException($"There is no spec 004 failing program with the id \"{id}\".", nameof(id));

    /// <summary>
    /// Runs the program with this id and asserts what its criterion states and, for the programs marked so,
    /// that the message no longer says "not supported yet".
    /// </summary>
    public static RunOutcome Check(string id)
    {
        var outcome = Get(id).RunAndCheck();
        return MustNotSayNotSupportedYet.Contains(id) ? ShouldNotSayNotSupportedYet(outcome) : outcome;
    }

    /// <summary>The run's error message does not contain "not supported yet" (ignoring case).</summary>
    public static RunOutcome ShouldNotSayNotSupportedYet(RunOutcome outcome)
    {
        var message = outcome.Result?.Error?.Message;
        return message is not null && message.Contains(NotSupportedYet, StringComparison.OrdinalIgnoreCase)
            ? outcome.Verify([$"Expected Error.Message not to contain \"{NotSupportedYet}\": spec 004 makes `function` and `return` working keywords, and spec 005 `class`."])
            : outcome;
    }

    /// <summary>Theory rows: the ids of the programs of one criterion ("004 AC-22") or one of its parts.</summary>
    public static IEnumerable<object[]> Rows(string prefix)
    {
        var ids = All
            .Select(program => program.Id)
            .Where(id => id == prefix || id.StartsWith(prefix + " ", StringComparison.Ordinal))
            .ToArray();

        if (ids.Length == 0)
        {
            throw new ArgumentException($"No spec 004 failing program has an id starting with \"{prefix}\".", nameof(prefix));
        }

        return ids.Select(id => new object[] { id });
    }

    /// <summary>Theory rows: the id of every failing program of spec 004.</summary>
    public static IEnumerable<object[]> AllRows() => All.Select(program => new object[] { program.Id });
}
