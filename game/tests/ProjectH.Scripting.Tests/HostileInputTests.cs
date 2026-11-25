using System.Text;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 001, AC-7 and the Contract: whatever text it is given, <see cref="AiScript.Run"/> returns a result
/// (it never throws for a script problem, and it returns), with Success and Error telling the same story and,
/// when it fails, the error fields R10 asks for.
///
/// The texts here are the ones most likely to break that: very deep nesting, very long lines, a very long
/// program, characters no program should contain, and token soup. Whether such a text is a valid program is
/// NOT asserted: the spec does not say how deep or how long a program may be. A text that makes the process
/// die (a stack overflow) takes the whole test run with it, which is the failure this class exists to catch.
/// </summary>
public class HostileInputTests
{
    private static string Repeat(string text, int count) => new StringBuilder(text.Length * count).Insert(0, text, count).ToString();

    private static string NestedBlocks(string header, int depth, string? body)
    {
        var source = new StringBuilder();
        for (var level = 0; level < depth; level++)
        {
            source.Append(' ', level).Append(header).Append('\n');
        }

        if (body is not null)
        {
            source.Append(' ', depth).Append(body).Append('\n');
        }

        return source.ToString();
    }

    private static readonly (string Name, Func<string> Source)[] Table =
    [
        // Deep nesting: every level is one more call inside a recursive parser or interpreter.
        ("100,000 opening and closing parentheses", () => "print(" + Repeat("(", 100_000) + "1" + Repeat(")", 100_000) + ")"),
        ("300,000 opening parentheses, none closed", () => "print(" + Repeat("(", 300_000)),
        ("300,000 minus signs in a row", () => "print(" + Repeat("-", 300_000) + "1)"),
        ("300,000 'not' in a row", () => "print(" + Repeat("not ", 300_000) + "1)"),
        ("100,000 calls inside each other", () => Repeat("print(", 100_000) + Repeat(")", 100_000)),
        ("5,000 blocks inside each other", () => NestedBlocks("if true:", 5000, "print(1)")),
        ("5,000 headers inside each other, no body", () => NestedBlocks("while true:", 5000, body: null)),
        ("5,000 for loops inside each other", () => NestedBlocks("for i in range(2):", 5000, "var x = 1")),

        // Long chains: a left-to-right chain is as deep as it is long once it is a tree.
        ("200,000 additions on one line", () => "print(1" + Repeat(" + 1", 200_000) + ")"),
        ("200,000 'or' on one line", () => "print(0" + Repeat(" or 0", 200_000) + ")"),
        ("200,000 'and' on one line", () => "var x = 1" + Repeat(" and 1", 200_000)),
        ("200,000 arguments in one call", () => "print(1" + Repeat(", 1", 200_000) + ")"),
        ("100,000 elif branches", () => "if false:\n    print(1)\n" + Repeat("elif false:\n    print(1)\n", 100_000) + "else:\n    print(2)\n"),

        // Long texts.
        ("a string of 2,000,000 characters", () => "print(\"" + Repeat("a", 2_000_000) + "\")"),
        ("a comment of 2,000,000 characters", () => "# " + Repeat("c", 2_000_000) + "\nprint(1)"),
        ("a name of 2,000,000 characters", () => "print(" + Repeat("a", 2_000_000) + ")"),
        ("2,000,000 spaces before a statement", () => Repeat(" ", 2_000_000) + "print(1)"),
        ("2,000,000 tabs before a statement in a block", () => "if true:\n" + Repeat("\t", 2_000_000) + "print(1)"),
        ("2,000,000 empty lines", () => Repeat("\n", 2_000_000) + "print(1)"),
        ("100,000 statements", () => Repeat("print(1)\n", 100_000)),
        ("1,000,000 unused characters", () => Repeat("@", 1_000_000)),
        ("1,000,001 double quotes", () => Repeat("\"", 1_000_001)),
        ("1,000,000 closing parentheses", () => Repeat(")", 1_000_000)),
        ("1,000,000 colons", () => Repeat(":", 1_000_000)),
        ("200,000 'var' in a row", () => Repeat("var ", 200_000)),
        ("200,000 'if' in a row", () => Repeat("if ", 200_000)),
        ("1,000,000 escaped backslashes in a string", () => "print(\"" + Repeat("\\\\", 1_000_000) + "\")"),

        // Characters a program should not contain.
        ("a lone carriage return at the end", () => "print(1)\r"),
        ("a lone carriage return between statements", () => "print(1)\rprint(2)"),
        ("a lone carriage return after a header", () => "if true:\r    print(1)"),
        ("a lone carriage return inside a string", () => "print(\"a\rb\")"),
        ("a lone carriage return inside a comment", () => "print(1) # c\rprint(2)"),
        ("carriage return, carriage return, line feed", () => "print(1)\r\r\nprint(2)"),
        ("line feed, carriage return", () => "print(1)\n\r"),
        ("only a carriage return", () => "\r"),
        ("100,000 carriage returns", () => Repeat("\r", 100_000)),
        ("only a null character", () => "\0"),
        ("a null character after a statement", () => "print(1)\0"),
        ("a null character inside a string", () => "print(\"a\0b\")"),
        ("a null character inside a comment", () => "print(1) # \0\0"),
        ("a null character inside a name", () => "var x\0y = 1"),
        ("a null character as the whole indentation", () => "if true:\n\0print(1)"),
        ("1,000,000 null characters", () => Repeat("\0", 1_000_000)),
        ("half of a character pair on its own", () => "var x = \uD83D"),
        ("the other half on its own", () => "var x = \uDE00"),
        ("half of a character pair inside a string", () => "print(\"\uD83D\")"),
        ("half of a character pair after a backslash", () => "print(\"\\\uD83D\")"),
        ("a character pair after a backslash", () => "print(\"\\\uD83D\uDE00\")"),
        ("a character pair as a name", () => "var \uD83D\uDE00 = 1"),
        ("a byte order mark first", () => "\uFEFFprint(1)"),
        ("a no-break space between words", () => "var x\u00A0= 1"),
        ("a zero width space inside a word", () => "pr\u200Bint(1)"),
        ("a line separator character", () => "print(1)\u2028print(2)"),
        ("a form feed and a vertical tab", () => "print(1)\f\vprint(2)"),
        ("a backslash at the very end inside a string", () => "print(\"a\\"),
        ("a backslash at the very end", () => "print(1)\\"),
        ("right-to-left and other invisible characters in a string", () => "print(\"\u202E\uFFFF\uFFFE\u0001\")"),
        ("letters of other alphabets and digits of other scripts", () => "var \u00E7\u00E3o = \u0663\nprint(\uFF11)"),
    ];

    /// <summary>
    /// Theory rows. A row carries only the name of its text: a row of millions of characters would drown
    /// the test report, and each text is built only when its own test runs.
    /// </summary>
    public static IEnumerable<object[]> Texts() => Table.Select(text => new object[] { text.Name });

    [Theory]
    [MemberData(nameof(Texts))]
    public void AC7_run_returns_a_result_for_any_text(string name)
    {
        var source = Build(name);

        // Script.Run fails the test if Run throws or has not returned after 10 seconds.
        var outcome = Script.Run(source, label: name);

        outcome.Verify(ResultProblems(outcome));
    }

    [Fact]
    public void AC7_run_returns_a_result_for_token_soup()
    {
        // 20,000 short texts made of the words and symbols of the language in a fixed pseudo-random order.
        string[] pieces =
        [
            "var", "if", "elif", "else", "while", "for", "in", "and", "or", "not", "true", "false", "null",
            "function", "class", "return", "break", "continue", "print", "range", "x", "y",
            "(", ")", ":", ",", "+", "-", "*", "/", "%", "=", "==", "!=", "<", "<=", ">", ">=", "!",
            "\"", "'", "#", "\\", "\n", "\n", "\n", "\n\t", "\n    ", "1", "2.5", "0", "@", ";", "\r", "\0",
            "\u00E9", "\uD83D\uDE00", "\"a\"", "'b'", "print(x)", "x = 1", "\r\n",
        ];

        var random = new Random(20261110);
        var options = new ScriptOptions(MaxSteps: 10_000);
        var problems = new List<string>();

        for (var i = 0; i < 20_000 && problems.Count < 5; i++)
        {
            var text = new StringBuilder();
            var length = random.Next(1, 40);
            for (var j = 0; j < length; j++)
            {
                text.Append(pieces[random.Next(pieces.Length)]);
                if (random.Next(3) > 0)
                {
                    text.Append(' ');
                }
            }

            var source = text.ToString();
            try
            {
                var result = AiScript.Run(source, new RecordingOutput(), options);
                problems.AddRange(ResultProblems(result, lineCount: source.Count(c => c == '\n') + 1)
                    .Select(problem => $"{problem} Source: {Show(source)}"));
            }
            catch (Exception exception)
            {
                problems.Add($"Run threw {exception.GetType().Name} ({exception.Message}). Source: {Show(source)}");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static string Build(string name)
        => Table.Single(text => text.Name == name).Source();

    private static List<string> ResultProblems(RunOutcome outcome)
        => outcome.Result is null
            ? ["AiScript.Run returned null."]
            : ResultProblems(outcome.Result, outcome.Source.Count(c => c == '\n') + 1);

    private static List<string> ResultProblems(ScriptResult? result, int lineCount)
    {
        var problems = new List<string>();
        if (result is null)
        {
            problems.Add("AiScript.Run returned null.");
            return problems;
        }

        if (result.Success != (result.Error is null))
        {
            problems.Add($"Success is {result.Success} but Error is {(result.Error is null ? "null" : "not null")}.");
        }

        if (result.Error is { } error)
        {
            if (error.Line < 1 || error.Line > lineCount)
            {
                problems.Add($"Error.Line is {error.Line}, but the text has lines 1 to {lineCount}.");
            }

            if (error.Column < 1)
            {
                problems.Add($"Error.Column is {error.Column}.");
            }

            if (string.IsNullOrEmpty(error.Message))
            {
                problems.Add("Error.Message is empty.");
            }
        }

        return problems;
    }

    private static string Show(string source)
        => "\"" + source.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t").Replace("\0", "\\0") + "\"";
}
