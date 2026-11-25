using System.Text;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// One failing project of spec 005 with what its criterion states about it. A null <see cref="Prints"/>,
/// <see cref="Kind"/>, <see cref="File"/>, <see cref="Line"/> or <see cref="Column"/> means the criterion does
/// not state it, so it is not asserted.
/// </summary>
public sealed record FailingProject(string Id, IReadOnlyList<(string Name, string Text)> Files)
{
    /// <summary>The exact WriteLine calls before the failure. Empty: "prints nothing".</summary>
    public string[]? Prints { get; init; }

    public ScriptErrorKind? Kind { get; init; }

    /// <summary>The file the error is in: "Fails with K in F".</summary>
    public string? File { get; init; }

    public int? Line { get; init; }
    public int? Column { get; init; }

    /// <summary>"message contains": each part must be in Error.Message, ignoring case.</summary>
    public string[] MessageContains { get; init; } = [];

    /// <summary>"message does not contain": no part may be in Error.Message, ignoring case.</summary>
    public string[] MessageDoesNotContain { get; init; } = [];

    /// <summary>Null: default options.</summary>
    public int? MaxSteps { get; init; }

    /// <summary>The project is main.ai alone, so it can also go through <see cref="AiScript.Run"/>.</summary>
    public bool IsMainOnly => Files.Count == 1 && Files[0].Name == "main.ai";

    public ScriptOptions? Options => MaxSteps is int steps ? new ScriptOptions(MaxSteps: steps) : null;

    public RunOutcome Run() => Project.Run(Files, Options, Id);

    /// <summary>Runs the project and asserts what the criterion states, nothing more.</summary>
    public RunOutcome RunAndCheck()
        => Run().ShouldFail(Kind, Line, Column, MessageContains, Prints, File, MessageDoesNotContain);
}

/// <summary>
/// Every failing project of spec 005, in the order of the spec. The tests of each criterion take their projects
/// from here by id, and AC-24 ("for every failing project in this spec") runs all of them. Ids start with
/// "005 " so a report can never be mistaken for a criterion of spec 001 or 004.
///
/// Listing(…) is a source listing of the spec (every line ends with "\n"); Joined(…) is a table row whose lines
/// the spec separates with "/" (no line ending after the last line).
///
/// "Unless a criterion says otherwise, a project that fails with a Lex or Parse error prints nothing": for those
/// rows the output is asserted to be empty unless the row says otherwise.
/// </summary>
public static class ClassFailingProjects
{
    public const string NotSupportedYet = "not supported yet";

    private const ScriptErrorKind Lex = ScriptErrorKind.Lex;
    private const ScriptErrorKind Parse = ScriptErrorKind.Parse;
    private const ScriptErrorKind Runtime = ScriptErrorKind.Runtime;

    private const string MainAi = "main.ai";

    /// <summary>"Prints nothing": zero WriteLine calls.</summary>
    private static readonly string[] Nothing = [];

    /// <summary>The criterion says nothing about the output (and it is not a Lex or Parse error).</summary>
    private static readonly string[]? NotStated = null;

    private static readonly int? AnyLine = null;

    private static readonly (string Name, string Text) Traffic = SpecFiles.Traffic;
    private static readonly (string Name, string Text) Bank = SpecFiles.Bank;

    public static IReadOnlyList<FailingProject> All { get; } = Build();

    private static (string Name, string Text) F(string name, string text) => Project.File(name, text);

    private static (string Name, string Text) MainFile(string text) => Project.MainFile(text);

    /// <summary>AC-20's shorthand: "X.ai: import Y" is `import Y` / `class X:` / `    var x = 1`.</summary>
    private static (string Name, string Text) Importing(string name, string imported)
        => F(name + ".ai", Script.Joined($"import {imported}", $"class {name}:", "    var x = 1"));

    private static List<FailingProject> Build()
    {
        var all = new List<FailingProject>();

        void Fails(
            string id,
            (string Name, string Text)[] files,
            string[]? prints,
            ScriptErrorKind? kind,
            string? file,
            int? line,
            int? column = null,
            string[]? message = null,
            string[]? messageNot = null,
            int? maxSteps = null)
        {
            all.Add(new FailingProject(id, files)
            {
                // Lex and Parse errors print nothing unless the criterion says otherwise.
                Prints = prints ?? (kind is Lex or Parse ? Nothing : null),
                Kind = kind,
                File = file,
                Line = line,
                Column = column,
                MessageContains = message ?? [],
                MessageDoesNotContain = messageNot ?? [],
                MaxSteps = maxSteps,
            });
        }

        // ---- Classes, attributes, methods ----

        // AC-5, second project: reading an attribute that has not been set yet.
        Fails("005 AC-5 Early",
            [
                F("Early.ai", Script.Listing("class Early:", "    var a = this.b", "    var b = 1")),
                MainFile(Script.Joined("import Early", """print("main")""")),
            ],
            Nothing, Runtime, "Early.ai", line: 2, column: 18, message: ["b"]);

        // AC-9 private members cannot be reached from other files.
        void PrivateRow(string id, string line3, int column, string word)
            => Fails(id, [Bank, MainFile(Script.Joined("import Bank", """print("a")""", line3))],
                ["a"], Runtime, MainAi, line: 3, column, message: ["private", word]);

        PrivateRow("005 AC-9 row 1: print(Bank.balance)", "print(Bank.balance)", 12, "balance");
        PrivateRow("005 AC-9 row 2: Bank.balance = 0", "Bank.balance = 0", 6, "balance");
        PrivateRow("005 AC-9 row 3: Bank.fee()", "Bank.fee()", 6, "fee");
        Fails("005 AC-9 from another class",
            [
                Bank,
                F("Thief.ai", Script.Listing("import Bank", "class Thief:", "    function steal():", "        return Bank.balance")),
                MainFile(Script.Joined("import Thief", "Thief.steal()")),
            ],
            NotStated, Runtime, "Thief.ai", line: 4, column: 21, message: ["private"]);

        // AC-10 Misplaced public / private.
        Fails("005 AC-10 row 1: private var in main.ai", [MainFile("private var x = 1")],
            Nothing, Parse, MainAi, line: 1, column: 1);
        Fails("005 AC-10 row 2: public function in main.ai", [MainFile(Script.Joined("public function f():", "    return 1"))],
            Nothing, Parse, MainAi, line: 1, column: 1);

        void MisplacedInTraffic(string id, string trafficText, int line)
            => Fails(id, [MainFile("import Traffic"), F("Traffic.ai", trafficText)], Nothing, Parse, "Traffic.ai", line);

        MisplacedInTraffic("005 AC-10 row 3: private public var",
            Script.Joined("class Traffic:", "    private public var x = 1"), 2);
        MisplacedInTraffic("005 AC-10 row 4: private print(1)",
            Script.Joined("class Traffic:", "    private print(1)"), 2);
        MisplacedInTraffic("005 AC-10 row 5: private alone",
            Script.Joined("class Traffic:", "    var x = 1", "    private"), 3);
        MisplacedInTraffic("005 AC-10 row 6: private inside a method",
            Script.Joined("class Traffic:", "    function f():", "        private var x = 1", "        return x"), 3);

        // ---- this ----

        // AC-11 Misusing this.
        Fails("005 AC-11 row 1: this in main.ai", [MainFile("print(this.x)")],
            Nothing, Parse, MainAi, line: 1, column: 7);
        Fails("005 AC-11 row 2: this in a function of main.ai", [MainFile(Script.Joined("function f():", "    return this.x"))],
            Nothing, Parse, MainAi, line: 2, column: 12);

        void ThisInT(string id, string tText, ScriptErrorKind kind, int line, int column, string? word)
            => Fails(id, [MainFile(Script.Joined("import T", "print(T.f())")), F("T.ai", tText)],
                kind == Parse ? Nothing : NotStated, kind, "T.ai", line, column, message: word is null ? null : [word]);

        ThisInT("005 AC-11 row 3: return this",
            Script.Joined("class T:", "    function f():", "        return this"), Parse, 3, 16, null);
        ThisInT("005 AC-11 row 4: return this.nope",
            Script.Joined("class T:", "    function f():", "        return this.nope"), Runtime, 3, 21, "nope");
        ThisInT("005 AC-11 row 5: this.nope = 1",
            Script.Joined("class T:", "    function f():", "        this.nope = 1"), Runtime, 3, 14, "nope");
        ThisInT("005 AC-11 row 6: update() without this",
            Script.Joined("class T:", "    function update():", "        return 1", "    function f():", "        return update()"),
            Runtime, 5, 16, "update");

        // AC-12 A method does not see main.ai.
        Fails("005 AC-12 secret",
            [
                F("Peek.ai", Script.Listing("class Peek:", "    function read():", "        return secret")),
                MainFile(Script.Joined("import Peek", "var secret = 1", "print(Peek.read())")),
            ],
            NotStated, Runtime, "Peek.ai", line: 3, column: 16, message: ["secret"]);
        Fails("005 AC-12 helper",
            [
                F("Help.ai", Script.Listing("class Help:", "    function run():", "        return helper()")),
                MainFile(Script.Joined("import Help", "function helper():", "    return 1", "print(Help.run())")),
            ],
            NotStated, Runtime, "Help.ai", line: 3, column: 16, message: ["helper"]);

        // ---- Member access ----

        // AC-13 Member access errors.
        void AccessRow(string id, string line2, int column, string word)
            => Fails(id, [Traffic, MainFile(Script.Joined("import Traffic", line2))],
                Nothing, Runtime, MainAi, line: 2, column, message: [word]);

        AccessRow("005 AC-13 row 1: print(Traffic.nope)", "print(Traffic.nope)", 15, "nope");
        AccessRow("005 AC-13 row 2: Traffic.nope = 1", "Traffic.nope = 1", 9, "nope");
        AccessRow("005 AC-13 row 3: Traffic.nope()", "Traffic.nope()", 9, "nope");
        AccessRow("005 AC-13 row 4: Traffic.speed()", "Traffic.speed()", 9, "speed");
        AccessRow("005 AC-13 row 5: var f = Traffic.describe", "var f = Traffic.describe", 17, "describe");
        AccessRow("005 AC-13 row 6: Traffic.describe = 1", "Traffic.describe = 1", 9, "describe");
        AccessRow("005 AC-13 row 7: Traffic.describe(1)", "Traffic.describe(1)", 9, "describe");
        AccessRow("005 AC-13 row 8: var t = Traffic", "var t = Traffic", 9, "Traffic");
        Fails("005 AC-13 no import", [Traffic, MainFile("print(Traffic.speed)")],
            NotStated, Runtime, MainAi, line: 1, column: 7, message: ["Traffic", "import"]);
        Fails("005 AC-13 x.y on a variable", [Traffic, MainFile(Script.Joined("var x = 5", "print(x.y)"))],
            NotStated, Runtime, MainAi, line: 2, column: 7, message: ["x"]);

        // AC-14 Malformed member access.
        void MalformedAccess(string id, string line2, int? column)
            => Fails(id, [Traffic, MainFile(Script.Joined("import Traffic", line2))], Nothing, Parse, MainAi, line: 2, column);

        MalformedAccess("005 AC-14 row 1: Traffic.speed.x", "print(Traffic.speed.x)", 20);
        MalformedAccess("005 AC-14 row 2: Traffic.", "print(Traffic.)", null);
        MalformedAccess("005 AC-14 row 3: Traffic..speed", "print(Traffic..speed)", null);
        MalformedAccess("005 AC-14 row 4: .speed", "print(.speed)", null);
        MalformedAccess("005 AC-14 row 5: Traffic.describe().x", "print(Traffic.describe().x)", null);

        // ---- Class files ----

        // AC-15 Malformed class files.
        void MalformedClass(string id, string trafficText, int line, int? column = null, string[]? message = null, (string, string)[]? extra = null)
            => Fails(id, [MainFile("import Traffic"), F("Traffic.ai", trafficText), .. extra ?? []],
                Nothing, Parse, "Traffic.ai", line, column, message);

        MalformedClass("005 AC-15 row 1: empty file", "", 1, 1);
        MalformedClass("005 AC-15 row 2: no header", "var speed = 3", 1, 1);
        MalformedClass("005 AC-15 row 3: header without colon", Script.Joined("class Traffic", "    var x = 1"), 1);
        MalformedClass("005 AC-15 row 4: header ends the file", "class Traffic:", 1);
        MalformedClass("005 AC-15 row 5: only a comment in the block", Script.Joined("class Traffic:", "    # only a comment"), 1);
        MalformedClass("005 AC-15 row 6: class Road in Traffic.ai", Script.Joined("class Road:", "    var x = 1"), 1, 7, ["Road", "Traffic"]);
        MalformedClass("005 AC-15 row 7: class traffic", Script.Joined("class traffic:", "    var x = 1"), 1, 7);
        MalformedClass("005 AC-15 row 8: a second class",
            Script.Joined("class Traffic:", "    var x = 1", "class Other:", "    var y = 1"), 3, 1);
        MalformedClass("005 AC-15 row 9: a statement after the class", Script.Joined("class Traffic:", "    var x = 1", "print(1)"), 3, 1);
        MalformedClass("005 AC-15 row 10: a statement before the header", Script.Joined("print(1)", "class Traffic:", "    var x = 1"), 1, 1);
        MalformedClass("005 AC-15 row 11: a function before the header",
            Script.Joined("function f():", "    return 1", "class Traffic:", "    var x = 1"), 1, 1);
        MalformedClass("005 AC-15 row 12: an import after the class",
            Script.Joined("class Traffic:", "    var x = 1", "import Other"), 3, 1,
            extra: [F("Other.ai", Script.Joined("class Other:", "    var y = 1"))]);
        MalformedClass("005 AC-15 row 13: print in the class block", Script.Joined("class Traffic:", "    print(1)"), 2, 5);
        MalformedClass("005 AC-15 row 14: if in the class block", Script.Joined("class Traffic:", "    if true:", "        var x = 1"), 2, 5);
        MalformedClass("005 AC-15 row 15: an assignment in the class block", Script.Joined("class Traffic:", "    x = 1"), 2, 5);
        MalformedClass("005 AC-15 row 16: attribute without a value", Script.Joined("class Traffic:", "    var x"), 2);
        MalformedClass("005 AC-15 row 17: attribute twice",
            Script.Joined("class Traffic:", "    var x = 1", "    var x = 2"), 3, 9, ["x"]);
        MalformedClass("005 AC-15 row 18: attribute and method with one name",
            Script.Joined("class Traffic:", "    var go = 1", "    function go():", "        return 1"), 3, 14, ["go"]);
        MalformedClass("005 AC-15 row 19: method named print",
            Script.Joined("class Traffic:", "    function print():", "        return 1"), 2, 14, ["print"]);
        MalformedClass("005 AC-15 row 20: function inside a method",
            Script.Joined("class Traffic:", "    function f():", "        function g():", "            return 1", "        return 1"), 3, 9);

        // AC-16 No class in main.ai. Replaces spec 001 AC-37 row 2 and spec 004 AC-29 row 1.
        Fails("005 AC-16", [MainFile(Script.Joined("class Person:", "    var name = 'x'"))],
            Nothing, Parse, MainAi, line: 1, column: 1, message: ["class"], messageNot: [NotSupportedYet]);

        // ---- Imports ----

        // AC-18 Malformed imports. Traffic.ai is in every project.
        void MalformedImport(string id, string mainText, int line, int? column = null, string? word = null)
            => Fails(id, [Traffic, MainFile(mainText)], Nothing, Parse, MainAi, line, column, message: word is null ? null : [word]);

        MalformedImport("005 AC-18 row 1: import alone", "import", 1);
        MalformedImport("005 AC-18 row 2: two names", "import Traffic, Road", 1);
        MalformedImport("005 AC-18 row 3: a string", "import \"Traffic\"", 1, 8);
        MalformedImport("005 AC-18 row 4: a file name", "import Traffic.ai", 1);
        MalformedImport("005 AC-18 row 5: after another line", Script.Joined("print(1)", "import Traffic"), 2, 1);
        MalformedImport("005 AC-18 row 6: inside if", Script.Joined("if true:", "    import Traffic"), 2, 5);
        MalformedImport("005 AC-18 row 7: inside a function", Script.Joined("function f():", "    import Traffic", "    return 1"), 2, 5);
        MalformedImport("005 AC-18 row 8: twice", Script.Joined("import Traffic", "import Traffic"), 2, 8, "Traffic");

        // AC-19 Unknown imports. Traffic.ai is in every project; each prints nothing.
        Fails("005 AC-19 row 1: Trafic", [Traffic, MainFile(Script.Joined("import Trafic", "print(1)"))],
            Nothing, Parse, MainAi, line: 1, column: 8, message: ["Trafic"]);
        Fails("005 AC-19 row 2: traffic", [Traffic, MainFile("import traffic")],
            Nothing, Parse, MainAi, line: 1, column: 8, message: ["traffic"]);
        Fails("005 AC-19 row 3: main", [Traffic, MainFile("import main")],
            Nothing, Parse, MainAi, line: 1, column: 8, message: ["main"]);
        // Row 4 was `import Population`. Spec 006 AC-21 replaces it: `import Population` now succeeds (tested in
        // WordsErrorsAndRefinementsTests.AC21_… and ModulesLikeClassesTests.AC14_…), and `import Populaton` is the
        // unknown import.
        Fails("005 AC-19 row 4: Populaton", [Traffic, MainFile("import Populaton")],
            Nothing, Parse, MainAi, line: 1, column: 8, message: ["Populaton"]);
        Fails("005 AC-19 row 5: Road from Traffic.ai",
            [MainFile("import Traffic"), F("Traffic.ai", Script.Joined("import Road", "class Traffic:", "    var x = 1"))],
            Nothing, Parse, "Traffic.ai", line: 1, column: 8, message: ["Road"]);

        // AC-20 Circular imports. Each prints nothing.
        Fails("005 AC-20 row 1: A and B",
            [MainFile(Script.Joined("import A", """print("start")""")), Importing("A", "B"), Importing("B", "A")],
            Nothing, Parse, "B.ai", line: 1, column: 8, message: ["circular"]);
        Fails("005 AC-20 row 2: A imports itself",
            [MainFile("import A"), Importing("A", "A")],
            Nothing, Parse, "A.ai", line: 1, column: 8, message: ["circular"]);
        Fails("005 AC-20 row 3: A, B, C",
            [MainFile("import A"), Importing("A", "B"), Importing("B", "C"), Importing("C", "A")],
            Nothing, Parse, "C.ai", line: 1, column: 8, message: ["circular"]);

        // AC-21 Imports are not passed on.
        Fails("005 AC-21",
            [
                F("Inner.ai", Script.Joined("class Inner:", "    var x = 1")),
                F("Outer.ai", Script.Joined("import Inner", "class Outer:", "    var y = Inner.x")),
                MainFile(Script.Joined("import Outer", "print(Outer.y)", "print(Inner.x)")),
            ],
            ["1"], Runtime, MainAi, line: 3, column: 7, message: ["Inner"]);

        // AC-22 An imported name cannot be reused in its file.
        void Reused(string id, string mainText, int line, int column)
            => Fails(id, [Traffic, MainFile(mainText)], Nothing, Parse, MainAi, line, column, message: ["Traffic"]);

        Reused("005 AC-22 row 1: var Traffic", Script.Joined("import Traffic", "var Traffic = 1"), 2, 5);
        Reused("005 AC-22 row 2: function Traffic", Script.Joined("import Traffic", "function Traffic():", "    return 1"), 2, 10);
        Reused("005 AC-22 row 3: parameter Traffic", Script.Joined("import Traffic", "function f(Traffic):", "    return 1"), 2, 12);

        // ---- Errors, limits, words ----

        // AC-23 Errors inside a method are reported in its file.
        Fails("005 AC-23",
            [
                F("Calc.ai", Script.Listing("class Calc:", "    function divide(a, b):", "        return a / b")),
                MainFile(Script.Joined("import Calc", """print("a")""", "print(Calc.divide(1, 0))")),
            ],
            ["a"], Runtime, "Calc.ai", line: 3, column: 18, message: ["zero"]);

        // AC-26 A circle of 1,000. Prints nothing (Parse).
        Fails("005 AC-26 a circle of 1,000", ImportChain(1000, closeTheCircle: true),
            Nothing, Parse, "D999.ai", line: 1, message: ["circular"]);

        // AC-26 Endless recursion through this.
        Fails("005 AC-26 endless recursion through this",
            [
                F("Loop.ai", Script.Joined("class Loop:", "    function forever(n):", "        return this.forever(n + 1)")),
                MainFile(Script.Joined("import Loop", "Loop.forever(0)")),
            ],
            NotStated, Runtime, "Loop.ai", line: 3, message: ["calls"]);

        // AC-27 Set-up counts toward the step limit. Error.Line (4 or 5) is asserted by the AC-27 test itself.
        Fails("005 AC-27",
            [
                F("Spin.ai", Script.Listing("class Spin:", "    var x = this.spin()", "    function spin():", "        while true:", "            var y = 1")),
                MainFile(Script.Joined("import Spin", """print("never")""")),
            ],
            Nothing, Runtime, "Spin.ai", AnyLine, message: ["step limit"], maxSteps: 1000);

        // AC-28 The new words cannot be variable names.
        foreach (var word in new[] { "import", "public", "private", "this" })
        {
            Fails($"005 AC-28 var {word} = 1", [MainFile($"var {word} = 1")], Nothing, Parse, MainAi, line: 1);
        }

        // AC-28 break in a method still says "not supported yet".
        Fails("005 AC-28 break in a method",
            [
                MainFile("import T"),
                F("T.ai", Script.Listing("class T:", "    function f():", "        while true:", "            break")),
            ],
            Nothing, Parse, "T.ai", line: 4, column: 13, message: ["break", NotSupportedYet]);

        // ---- Added after RED (answers to the qa-agent) ----

        // AC-29 Member errors through this. (C6). T.ai is `class T:` / `    var speed = 1` / `    function f():`
        // and the given line 4; main.ai is `import T` / `print(T.f())`. Each prints nothing.
        void ThisMemberRow(string id, string line4, int column, string word)
            => Fails(id,
                [
                    MainFile(Script.Joined("import T", "print(T.f())")),
                    F("T.ai", Script.Joined("class T:", "    var speed = 1", "    function f():", line4)),
                ],
                Nothing, Runtime, "T.ai", line: 4, column, message: [word]);

        ThisMemberRow("005 AC-29 row 1: this.speed()", "        return this.speed()", 21, "speed");
        ThisMemberRow("005 AC-29 row 2: var g = this.f", "        var g = this.f", 22, "f");
        ThisMemberRow("005 AC-29 row 3: this.f = 1", "        this.f = 1", 14, "f");
        ThisMemberRow("005 AC-29 row 4: this.f(1)", "        return this.f(1)", 21, "f");

        // AC-31 An imported name cannot be given to a member or a loop variable (C8). Traffic.ai is in every project.
        Fails("005 AC-31 row 1: attribute named Traffic",
            [Traffic, MainFile("import Holder"), F("Holder.ai", Script.Joined("import Traffic", "class Holder:", "    var Traffic = 1"))],
            Nothing, Parse, "Holder.ai", line: 3, column: 9, message: ["Traffic"]);
        Fails("005 AC-31 row 2: method named Traffic",
            [Traffic, MainFile("import Holder"), F("Holder.ai", Script.Joined("import Traffic", "class Holder:", "    function Traffic():", "        return 1"))],
            Nothing, Parse, "Holder.ai", line: 3, column: 14, message: ["Traffic"]);
        Fails("005 AC-31 row 3: loop variable named Traffic",
            [Traffic, MainFile(Script.Joined("import Traffic", "for Traffic in range(2):", "    print(1)"))],
            Nothing, Parse, MainAi, line: 2, column: 5, message: ["Traffic"]);

        // AC-32 What set-up printed before a Runtime error stays (C4).
        Fails("005 AC-32",
            [
                F("Half.ai", Script.Listing(
                    "class Half:",
                    "    var a = this.say()",
                    "    var b = 1 / 0",
                    "    function say():",
                    "        print(\"a set\")",
                    "        return 1")),
                MainFile(Script.Joined("import Half", """print("main")""")),
            ],
            ["a set"], Runtime, "Half.ai", line: 3, message: ["zero"]);

        return all;
    }

    /// <summary>
    /// AC-26: D0.ai … D{count-1}.ai, each importing the next, the last importing nothing (or D0 when
    /// <paramref name="closeTheCircle"/>); main.ai is `import D0` / `print(D0.n)`.
    /// </summary>
    public static (string Name, string Text)[] ImportChain(int count, bool closeTheCircle)
    {
        var files = new List<(string Name, string Text)> { Project.MainFile(Script.Joined("import D0", "print(D0.n)")) };
        for (var k = 0; k < count; k++)
        {
            var last = k == count - 1;
            var text = new StringBuilder();
            if (!last)
            {
                text.Append("import D").Append(k + 1).Append('\n');
            }
            else if (closeTheCircle)
            {
                text.Append("import D0\n");
            }

            text.Append("class D").Append(k).Append(":\n").Append("    var n = 1");
            files.Add(Project.File($"D{k}.ai", text.ToString()));
        }

        return [.. files];
    }

    private static readonly Dictionary<string, FailingProject> ById = All.ToDictionary(project => project.Id);

    public static FailingProject Get(string id)
        => ById.TryGetValue(id, out var project)
            ? project
            : throw new ArgumentException($"There is no spec 005 failing project with the id \"{id}\".", nameof(id));

    /// <summary>Runs the project with this id and asserts what its criterion states.</summary>
    public static RunOutcome Check(string id) => Get(id).RunAndCheck();

    /// <summary>Theory rows: the ids of the projects of one criterion ("005 AC-13") or one of its parts.</summary>
    public static IEnumerable<object[]> Rows(string prefix)
    {
        var ids = All
            .Select(project => project.Id)
            .Where(id => id == prefix || id.StartsWith(prefix + " ", StringComparison.Ordinal))
            .ToArray();

        if (ids.Length == 0)
        {
            throw new ArgumentException($"No spec 005 failing project has an id starting with \"{prefix}\".", nameof(prefix));
        }

        return ids.Select(id => new object[] { id });
    }

    /// <summary>Theory rows: the id of every failing project of spec 005.</summary>
    public static IEnumerable<object[]> AllRows() => All.Select(project => new object[] { project.Id });

    /// <summary>Theory rows: the failing projects of spec 005 that are main.ai alone.</summary>
    public static IEnumerable<object[]> MainOnlyRows() => All.Where(project => project.IsMainOnly).Select(project => new object[] { project.Id });
}
