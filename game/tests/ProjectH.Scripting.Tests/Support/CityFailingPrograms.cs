using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// One failing program of spec 006 with what its criterion states about it. Null <see cref="Prints"/>,
/// <see cref="Kind"/>, <see cref="Line"/> or <see cref="Column"/>: the criterion does not state it, so it is not
/// asserted.
///
/// <see cref="City"/> null: the run gets default options (no city), unless <see cref="MaxSteps"/> is set.
/// <see cref="Afterwards"/> null: the criterion says nothing about the city afterwards. Otherwise every property
/// of the city must still hold its value from before the run, except the ones listed, which must hold the given
/// value (empty: "every property is unchanged").
/// </summary>
public sealed record CityFailingProgram(string Id, IReadOnlyList<(string Name, string Text)> Files)
{
    public string[]? Prints { get; init; }
    public ScriptErrorKind? Kind { get; init; }

    /// <summary>The file the error is in. Spec 006 rows are main.ai unless stated.</summary>
    public string File { get; init; } = "main.ai";

    public int? Line { get; init; }
    public int? Column { get; init; }
    public string[] MessageContains { get; init; } = [];
    public string[] MessageDoesNotContain { get; init; } = [];
    public int? MaxSteps { get; init; }
    public Action<CityState>? City { get; init; }
    public (string Property, double Value)[]? Afterwards { get; init; }

    /// <summary>main.ai alone: "A main.ai criterion runs with AiScript.Run(source, output, options)".</summary>
    public bool IsMainOnly => Files.Count == 1 && Files[0].Name == "main.ai";

    /// <summary>Runs the program as its criterion says (a fresh city each time), without asserting anything.</summary>
    public (RunOutcome Outcome, CityState? City, IReadOnlyDictionary<string, double>? Before) Run()
    {
        CityState? city = null;
        IReadOnlyDictionary<string, double>? before = null;
        ScriptOptions? options = null;
        if (City is not null)
        {
            city = Tests.City.Make(City);
            before = Tests.City.Snapshot(city);
            options = Tests.City.Options(city, MaxSteps);
        }
        else if (MaxSteps is int steps)
        {
            options = new ScriptOptions(MaxSteps: steps);
        }

        var outcome = IsMainOnly
            ? Script.Run(Files[0].Text, options, Id)
            : Project.Run(Files, options, Id);
        return (outcome, city, before);
    }

    /// <summary>Runs the program and asserts what the criterion states, nothing more.</summary>
    public RunOutcome RunAndCheck()
    {
        var (outcome, city, before) = Run();
        outcome.ShouldFail(Kind, Line, Column, MessageContains, Prints, File, MessageDoesNotContain);
        if (Afterwards is not null && city is not null && before is not null)
        {
            outcome.Verify(Tests.City.AfterwardsProblems(before, city, Afterwards));
        }

        return outcome;
    }
}

/// <summary>
/// Every failing program of spec 006, in the order of the spec. The tests of each criterion take their rows from
/// here by id, and AC-20 ("Spec 005 AC-24 holds for every failing program of this spec") runs all of them. Ids
/// start with "006 ". Rows whose id says "rule" are not table rows of a criterion: they are other examples a rule
/// of the spec states directly (M1, M5, M7), or AC-22 / AC-23 companions.
///
/// Lex and Parse errors print nothing unless the row says otherwise (spec 005's reading rule).
/// </summary>
public static class CityFailingPrograms
{
    private const ScriptErrorKind Lex = ScriptErrorKind.Lex;
    private const ScriptErrorKind Parse = ScriptErrorKind.Parse;
    private const ScriptErrorKind Runtime = ScriptErrorKind.Runtime;

    private static readonly string[] Nothing = [];
    private static readonly string[]? NotStated = null;

    /// <summary>"Afterwards … every property is unchanged".</summary>
    private static readonly (string, double)[] Unchanged = [];

    /// <summary>"The city" is a new CityState() with nothing set: every value 0.</summary>
    private static readonly Action<CityState> AllZero = _ => { };

    /// <summary>
    /// Spec 017 ("Changes to earlier specs"): a city whose expand() is meant to succeed needs the money. All zero except
    /// Economy.Budget 500, one house's build cost.
    /// </summary>
    private static readonly Action<CityState> EnoughForOneHouse = city => city.Economy.Budget = 500;

    /// <summary>No city: default options.</summary>
    private static readonly Action<CityState>? NoCity = null;

    public static IReadOnlyList<CityFailingProgram> All { get; } = Build();

    private static (string Name, string Text) MainAi(string text) => Project.MainFile(text);

    private static List<CityFailingProgram> Build()
    {
        var all = new List<CityFailingProgram>();

        void Fails(
            string id,
            (string Name, string Text)[] files,
            Action<CityState>? city,
            string[]? prints,
            ScriptErrorKind? kind,
            int? line,
            int? column = null,
            string[]? message = null,
            (string, double)[]? afterwards = null,
            int? maxSteps = null,
            string file = "main.ai",
            string[]? messageNot = null)
        {
            all.Add(new CityFailingProgram(id, files)
            {
                Prints = prints ?? (kind is Lex or Parse ? Nothing : null),
                Kind = kind,
                File = file,
                Line = line,
                Column = column,
                MessageContains = message ?? [],
                MessageDoesNotContain = messageNot ?? [],
                MaxSteps = maxSteps,
                City = city,
                Afterwards = afterwards,
            });
        }

        // ---- Reading ----

        // AC-5 Hidden inputs are not members. Import Health, then line 2. No city stated.
        foreach (var (line2, word) in new[] { ("print(Health.base_cost)", "base_cost"), ("print(Health.base_salary)", "base_salary") })
        {
            Fails($"006 AC-5 {line2}", [MainAi(Script.Joined("import Health", line2))],
                NoCity, NotStated, Runtime, line: 2, column: 14, message: [word]);
        }

        // M1 rule: "These are all the members." A member of another module is unknown here.
        void UnknownMember(string module, string line2, int column, string word)
            => Fails($"006 rule M1 {line2}", [MainAi(Script.Joined($"import {module}", line2))],
                AllZero, NotStated, Runtime, line: 2, column, message: [word], afterwards: Unchanged);

        UnknownMember("Population", "Population.expand()", 12, "expand");
        UnknownMember("Economy", "Economy.contract()", 9, "contract");
        UnknownMember("Housing", "Housing.hire_staff()", 9, "hire_staff");
        UnknownMember("Commercial", "print(Commercial.production)", 18, "production");
        // Spec 016 AC-17 made Industry.revenue a variable; stock is Commercial's only (docs/modules.md, specs 016 to 019).
        UnknownMember("Industry", "print(Industry.stock)", 16, "stock");
        UnknownMember("Health", "print(Health.jobs)", 14, "jobs");

        // ---- Read-only ----

        // AC-6 The city: Population Count 7, everything else 0.
        void ReadOnly(string module, string line2, int column, string member)
            => Fails($"006 AC-6 {line2}", [MainAi(Script.Joined($"import {module}", line2))],
                city => city.Population.Count = 7, NotStated, Runtime, line: 2, column,
                message: [member, "read-only"], afterwards: Unchanged);

        ReadOnly("Population", "Population.count = 5", 12, "count");
        ReadOnly("Economy", "Economy.profit = 1", 9, "profit");
        ReadOnly("Economy", "Economy.housing_tax_rate = 3", 9, "housing_tax_rate");
        ReadOnly("Housing", "Housing.building_count = 99", 9, "building_count");
        ReadOnly("Health", "Health.operational_cost = 0", 8, "operational_cost");
        ReadOnly("Health", "Health.budget = 10", 8, "budget");

        // ---- Methods ----

        // AC-10 set_tax_rate refuses typos. The city: all three tax rates 5. Import Economy, then line 2.
        string[] modules = ["housing", "commercial", "industry"];
        string[] range = ["0 to 100"];
        void TaxRow(string line2, string[] words)
            => Fails($"006 AC-10 {line2}", [MainAi(Script.Joined("import Economy", line2))],
                city =>
                {
                    city.Economy.HousingTaxRate = 5;
                    city.Economy.CommercialTaxRate = 5;
                    city.Economy.IndustryTaxRate = 5;
                },
                NotStated, Runtime, line: 2, column: 9, message: words, afterwards: Unchanged);

        TaxRow("Economy.set_tax_rate(\"health\", 5)", modules);
        TaxRow("Economy.set_tax_rate(\"Housing\", 5)", modules);
        TaxRow("Economy.set_tax_rate(\"commerce\", 5)", modules);
        TaxRow("Economy.set_tax_rate(5, 5)", modules);
        TaxRow("Economy.set_tax_rate(null, 5)", modules);
        TaxRow("Economy.set_tax_rate(\"health\", -1)", modules);
        TaxRow("Economy.set_tax_rate(\"housing\", -1)", range);
        TaxRow("Economy.set_tax_rate(\"housing\", 100.5)", range);
        TaxRow("Economy.set_tax_rate(\"housing\", \"10\")", range);
        TaxRow("Economy.set_tax_rate(\"housing\", true)", range);
        TaxRow("Economy.set_tax_rate(\"housing\", null)", range);
        TaxRow("Economy.set_tax_rate(\"housing\")", ["set_tax_rate"]);
        TaxRow("Economy.set_tax_rate()", ["set_tax_rate"]);

        // AC-11 set_budget errors. The city's Health Budget at 100. Import Economy, then line 2.
        void BudgetRow(string line2, string word)
            => Fails($"006 AC-11 {line2}", [MainAi(Script.Joined("import Economy", line2))],
                city => city.Health.Budget = 100, NotStated, Runtime, line: 2, column: 9, message: [word], afterwards: Unchanged);

        BudgetRow("Economy.set_budget(\"housing\", 10)", "health");
        BudgetRow("Economy.set_budget(\"Health\", 10)", "health");
        BudgetRow("Economy.set_budget(\"health\", -0.5)", "0 or more");
        BudgetRow("Economy.set_budget(\"health\", \"10\")", "0 or more");
        BudgetRow("Economy.set_budget(\"health\", 1, 2)", "set_budget");

        // AC-12 Methods without parameters refuse arguments. "Afterwards nothing changed"; no city values stated,
        // so the city is all zero. Spec 017: the expand() rows get the money for one house, so "nothing changed" also
        // means nothing was spent.
        Fails("006 AC-12 Housing.expand(1)", [MainAi(Script.Joined("import Housing", "Housing.expand(1)"))],
            EnoughForOneHouse, NotStated, Runtime, line: 2, column: 9, message: ["expand"], afterwards: Unchanged);
        Fails("006 AC-12 Health.hire_staff(true)", [MainAi(Script.Joined("import Health", "Health.hire_staff(true)"))],
            AllZero, NotStated, Runtime, line: 2, column: 8, message: ["hire_staff"], afterwards: Unchanged);

        // M5 rule: "A wrong number of arguments … arguments evaluated first."
        Fails("006 rule M5 arguments evaluated first", [MainAi(Script.Joined("import Housing", "Housing.expand(print(\"x\"))"))],
            EnoughForOneHouse, ["x"], Runtime, line: 2, column: 9, message: ["expand"], afterwards: Unchanged);

        // ---- Using modules like classes ----

        // AC-13 Member errors. Import Housing, then line 2. No city stated.
        void MemberRow(string line2, int column, string word)
            => Fails($"006 AC-13 {line2}", [MainAi(Script.Joined("import Housing", line2))],
                NoCity, NotStated, Runtime, line: 2, column, message: [word]);

        MemberRow("print(Housing.size)", 15, "size");
        MemberRow("Housing.demand()", 9, "demand");
        MemberRow("var e = Housing.expand", 17, "expand");
        MemberRow("Housing.expand = 1", 9, "expand");
        MemberRow("var h = Housing", 9, "Housing");
        Fails("006 AC-13 no import", [MainAi("print(Housing.demand)")],
            NoCity, NotStated, Runtime, line: 1, column: 7, message: ["Housing", "import"]);

        // AC-14 Import rules apply to modules (its first row, which succeeds, is a test of its own).
        Fails("006 AC-14 import Housing twice", [MainAi(Script.Joined("import Housing", "import Housing"))],
            NoCity, Nothing, Parse, line: 2, column: 8);
        Fails("006 AC-14 var Housing", [MainAi(Script.Joined("import Housing", "var Housing = 1"))],
            NoCity, Nothing, Parse, line: 2, column: 5, message: ["Housing"]);
        Fails("006 AC-14 import after a statement", [MainAi(Script.Joined("print(1)", "import Housing"))],
            NoCity, Nothing, Parse, line: 2, column: 1);
        Fails("006 AC-14 import housing", [MainAi("import housing")],
            NoCity, Nothing, Parse, line: 1, column: 8, message: ["housing"]);
        Fails("006 AC-14 import Populaton", [MainAi("import Populaton")],
            NoCity, Nothing, Parse, line: 1, column: 8, message: ["Populaton"]);

        // ---- The city across runs ----

        // AC-18 Each row starts from a new all-zero city. Spec 017: with the money for its one house (500), which the
        // rows that run spend.
        Fails("006 AC-18 division by zero",
            [MainAi(Script.Joined("import Housing", "Housing.expand()", "print(1 / 0)"))],
            EnoughForOneHouse, NotStated, Runtime, line: 3, afterwards: [("Housing.BuildingCount", 1), ("Economy.Budget", 0)]);
        Fails("006 AC-18 step limit",
            [MainAi(Script.Joined("import Housing", "Housing.expand()", "while true:", "    var x = 1"))],
            EnoughForOneHouse, NotStated, Runtime, line: null, message: ["step limit"],
            afterwards: [("Housing.BuildingCount", 1), ("Economy.Budget", 0)], maxSteps: 1000);
        Fails("006 AC-18 parse error",
            [MainAi(Script.Joined("import Housing", "Housing.expand()", "var x ="))],
            EnoughForOneHouse, Nothing, Parse, line: 3, afterwards: Unchanged);

        // M7 rule: "A run with a Lex or Parse error changes nothing." The Lex half.
        Fails("006 rule M7 lex error",
            [MainAi(Script.Joined("import Housing", "Housing.expand()", "print(@)"))],
            EnoughForOneHouse, Nothing, Lex, line: 3, afterwards: Unchanged);

        // ---- Carried over from spec 005's verify pass ----

        // AC-22 An attribute exists from its var line.
        Fails("006 AC-22 Late",
            [
                Project.File("Late.ai", Script.Listing(
                    "class Late:",
                    "    var a = this.set_b()",
                    "    var b = 1",
                    "    function set_b():",
                    "        this.b = 5",
                    "        return 0")),
                MainAi(Script.Joined("import Late", "print(Late.b)")),
            ],
            NoCity, Nothing, Runtime, line: 5, column: 14, message: ["b"], file: "Late.ai");

        // AC-23 A class's own name inside it points to this.
        Fails("006 AC-23 Bank",
            [
                Project.File("Bank.ai", Script.Listing(
                    "class Bank:",
                    "    var balance = 100",
                    "    function read():",
                    "        return Bank.balance")),
                MainAi(Script.Joined("import Bank", "print(Bank.read())")),
            ],
            NoCity, NotStated, Runtime, line: 4, column: 16, message: ["this."], file: "Bank.ai", messageNot: ["import Bank"]);

        // AC-23 rule: "Elsewhere, C9's message with import is unchanged": another class file that uses Bank
        // without importing it.
        Fails("006 rule AC-23 elsewhere",
            [
                Project.File("Bank.ai", Script.Listing("class Bank:", "    var balance = 100")),
                Project.File("Peek.ai", Script.Listing(
                    "class Peek:",
                    "    var x = 1",
                    "    function read():",
                    "        return Bank.balance")),
                MainAi(Script.Joined("import Peek", "import Bank", "print(Peek.read())")),
            ],
            NoCity, NotStated, Runtime, line: 4, column: 16, message: ["Bank", "import"], file: "Peek.ai");

        // ---- Added after RED (answers to the qa-agent) ----

        // AC-24 The right-hand side of a read-only assignment runs first. The city starts with Housing
        // BuildingCount 2. Prints nothing; afterwards BuildingCount is 3. Spec 017: the house is paid for.
        Fails("006 AC-24",
            [MainAi(Script.Listing("import Housing", "Housing.building_count = Housing.expand()"))],
            city =>
            {
                city.Housing.BuildingCount = 2;
                city.Economy.Budget = 500;
            },
            Nothing, Runtime, line: 2, column: 9,
            message: ["building_count", "read-only"], afterwards: [("Housing.BuildingCount", 3), ("Economy.Budget", 0)]);

        // AC-25 A module name is free in a file that does not import it: its failing row. No city stated.
        Fails("006 AC-25 var Housing then Housing.demand",
            [MainAi(Script.Joined("var Housing = 1", "print(Housing.demand)"))],
            NoCity, NotStated, Runtime, line: 2, column: 7, message: ["Housing"]);

        // AC-26 Class set-up can act on the city, and the change stays. The city starts all zero.
        Fails("006 AC-26",
            [
                Project.File("Builder.ai", Script.Listing(
                    "import Housing",
                    "class Builder:",
                    "    var first = Housing.expand()",
                    "    var second = 1 / 0")),
                MainAi(Script.Joined("import Builder", "print(\"never\")")),
            ],
            EnoughForOneHouse, Nothing, Runtime, line: 4, file: "Builder.ai", afterwards: [("Housing.BuildingCount", 1), ("Economy.Budget", 0)]);

        return all;
    }

    private static readonly Dictionary<string, CityFailingProgram> ById = All.ToDictionary(program => program.Id);

    public static CityFailingProgram Get(string id)
        => ById.TryGetValue(id, out var program)
            ? program
            : throw new ArgumentException($"There is no spec 006 failing program with the id \"{id}\".", nameof(id));

    /// <summary>Runs the program with this id and asserts what its criterion states.</summary>
    public static RunOutcome Check(string id) => Get(id).RunAndCheck();

    /// <summary>Theory rows: the ids of the programs of one criterion ("006 AC-10") or one of its parts.</summary>
    public static IEnumerable<object[]> Rows(string prefix)
    {
        var ids = All
            .Select(program => program.Id)
            .Where(id => id == prefix || id.StartsWith(prefix + " ", StringComparison.Ordinal))
            .ToArray();

        if (ids.Length == 0)
        {
            throw new ArgumentException($"No spec 006 failing program has an id starting with \"{prefix}\".", nameof(prefix));
        }

        return ids.Select(id => new object[] { id });
    }

    /// <summary>Theory rows: every failing program of spec 006.</summary>
    public static IEnumerable<object[]> AllRows() => All.Select(program => new object[] { program.Id });
}
