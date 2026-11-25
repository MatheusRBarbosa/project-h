namespace ProjectH.Scripting.Tests;

/// <summary>One example position of spec 009 AC-1 to AC-15: a file, its text with the caret marked, and the other files.</summary>
internal sealed record Example(int Criterion, string FileName, string Marked, (string Name, string Text)[] Others)
{
    public override string ToString() => $"AC-{Criterion}: {FileName} = {Assist.Show(Marked)}"
        + (Others.Length == 0 ? "" : " with " + string.Join(", ", Others.Select(file => file.Name)));
}

/// <summary>
/// The example positions of AC-1 to AC-15, for the criteria that speak about all of them at once:
/// AC-16 (no name twice per kind), AC-17 (descriptions), AC-18 (parameters) and AC-20 (\r\n line ends).
/// </summary>
internal static class Examples
{
    private static readonly (string Name, string Text)[] None = [];
    private static readonly (string Name, string Text)[] WithBank = [("Bank.ai", Assist.Bank)];
    private static readonly (string Name, string Text)[] WithBankAndTraffic = [("Bank.ai", Assist.Bank), ("Traffic.ai", Assist.Traffic)];

    /// <summary>main.ai as AC-15 uses it: a function and a variable that a class file must not see.</summary>
    public const string MainWithHelper = "function helper():\n    return 1\nvar top = 2";

    private static readonly (string Name, string Text)[] WithMainHelper = [(Assist.Main, MainWithHelper)];

    private const string Ac10Above = "import Economy\nvar rate = 5\nfunction f():\n    return 1\n";

    public static IReadOnlyList<Example> All { get; } = Build();

    public static IEnumerable<Example> From(int first, int last) => All.Where(example => example.Criterion >= first && example.Criterion <= last);

    private static Example[] Build()
    {
        var all = new List<Example>();
        void Main(int criterion, string marked, (string Name, string Text)[]? others = null) => all.Add(new Example(criterion, Assist.Main, marked, others ?? None));
        void In(int criterion, string file, string marked, (string Name, string Text)[]? others = null) => all.Add(new Example(criterion, file, marked, others ?? None));

        foreach (var module in Assist.ModuleNames)
        {
            Main(1, $"import {module}\n{module}.|");
        }

        Main(1, "import Housing\nHousing.dem|");

        Main(2, "Housing.|");
        Main(2, "import Housing\nhousing.|");
        Main(2, "var x = 1\nx.|");
        Main(2, "import Housing\nHousing.demand.|");
        Main(2, "print(3.|");
        Main(2, "this.|");

        Main(3, "import Bank\nBank.|", WithBank);
        Main(3, "import Bank\nBank.|", [("Bank.ai", Assist.Bank.Replace("    var name = \"city bank\"", "    var name = \"city bank\";"))]);
        Main(3, "import Bank\nBank.|", [("Bank.ai", "")]);
        Main(3, "Bank.|", WithBank);

        In(4, "Bank.ai", Assist.Bank + "\n        this.|", [(Assist.Main, "")]);
        In(4, "Bank.ai", Assist.Bank.Replace("class Bank:\n", "class Bank:\n    var total = this.|\n"), [(Assist.Main, "")]);

        Main(5, "import |", WithBankAndTraffic);
        Main(5, "import Housing\nimport |", WithBankAndTraffic);
        In(5, "Bank.ai", "import |\n" + Assist.Bank, [(Assist.Main, ""), ("Traffic.ai", Assist.Traffic)]);
        Main(5, "print(1)\nimport |", WithBankAndTraffic);
        Main(5, "    import |", WithBankAndTraffic);
        Main(5, "import Housing |", WithBankAndTraffic);

        Main(6, "|");
        Main(6, "import Housing\nvar total = 1\n|");
        Main(6, "import Housing\npr|");

        Main(7, "if true:\n    print(1)\n|");
        Main(7, "if true:\n    print(1)\nprint(2)\n|");
        Main(7, "while true:\n    print(1)\n|");
        Main(7, "if true:\n    if false:\n        print(1)\n    |");

        Main(8, "var top = 1\nfunction area(w, h):\n    var a = w * h\n    |\nvar later = 2");
        Main(8, "function area(w, h):\n    var a = 1\n|");

        Main(9, "var a = 1\nif a:\n    var b = 2\n    for i in range(3):\n        var c = 3\n    print(|)");
        Main(9, "var x = |");
        Main(9, "print(|)\nvar y = 1");

        foreach (var line in new[] { "if |", "while |", "var x = |", "rate = |", "print(|", "print(1, |", "var x = rate + |", "if rate == |", "if rate > 1 and |", "if not |", "elif |", "    return |" })
        {
            Main(10, Ac10Above + line);
        }

        foreach (var line in new[] { "if x |", "print(\"a\" |", "print(x) |", "if true |", "else |", "if x: |" })
        {
            Main(11, "var x = 1\n" + line);
        }

        Main(12, "for |");
        Main(12, "for i |");
        Main(12, "for i in |");
        Main(12, "var n = 3\nfor i in range(|");
        Main(12, "for i in range(3):\n    |");

        foreach (var marked in new[] { "var |", "var co|", "function |", "function f(|", "function f(a, |", "public |" })
        {
            Main(13, marked);
        }

        In(13, "Traffic.ai", "class |");

        foreach (var marked in new[] { "print(\"Hou|", "print('it\\'s Hou|", "# Hou|", "print(1) # Hou|", "var x = 1|", "var x = 1.5|", "print(\"a#b\", |", "print(\"say \\\"hi\\\"\", |" })
        {
            Main(14, marked);
        }

        In(15, "Traffic.ai", "|", WithMainHelper);
        In(15, "Traffic.ai", "import Housing\nclass Traffic:\n    |", WithMainHelper);
        In(15, "Traffic.ai", "class Traffic:\n    public |", WithMainHelper);
        In(15, "Traffic.ai", "class Traffic:\n    private |", WithMainHelper);
        In(15, "Traffic.ai", "import Housing\nclass Traffic:\n    var speed = 1\n    function update(dt):\n        var x = dt\n        |", WithMainHelper);
        In(15, "Traffic.ai", "import Housing\nclass Traffic:\n    var speed = |", WithMainHelper);
        In(15, "Traffic.ai", "class Traffic:\n    var speed = 1\n|", WithMainHelper);

        return [.. all];
    }
}
