using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Transport;

// Spec 045 - Transport: bus and metro lines built stop by stop on the grid corners, whose stops give the houses around them
// a little happiness.
// The Scripting criteria of "Module and enum" (AC-1 to AC-3), "Lines and stops" (AC-4 to AC-13), the descriptions (AC-31)
// and the constants (AC-32) are here. Paths, reach and coverage (AC-14 to AC-19, B5, B6, B8) are in
// TransportCoverageTests.cs, the month step (AC-20 to AC-24, section C) in TransportMonthStepTests.cs, code assistance
// (AC-30) in CodeAssistance/TransportCodeAssistTests.cs and the game (AC-25 to AC-29, AC-33 to AC-36, section D, the
// models) in Game/TransportGameTests.cs.
//
// As the spec says: "Script examples start with import Transport (and the other modules they use) and run on a new
// CityState() unless said otherwise." Every run here starts with import Transport and import Economy (TransportScript.Run),
// so the first line of an example is line 3. "20 houses" means Housing.BuildingCount 20, set by the host. BUS and METRO
// stand for TransportMode.BUS and TransportMode.METRO. Message parts are compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (a fourteenth module, a sixth enum, and happiness 5 points lower in a city without a
// line, C2 / D-096):
// - spec 006/007: ModuleDescriptionTests (M1 gains Transport; 118 variables, 56 methods);
// - spec 009: DescriptionsTests.TableD (the E4 rows), Assist.ModuleNames, SuggestionsTests' module and enum sets;
// - spec 020: BuiltinEnumsListTests (TransportMode sixth, its E4 texts);
// - spec 021: EnumCodeAssistTests (import-line sets, enum-name sets);
// - the module lists of AdministrationModuleAndEnumTests, UtilitiesModuleAndEnumTests, TelecomModuleTests, OfficesModuleTests,
//   SecurityModuleTests, EmergencyModuleTests, EducationModuleTests and StreetsTests.AC15, and the import-line and enum-name
//   sets of every module's code-assist tests;
// - happiness 5 lower: HealthQueueTests, PopulationGrowthTests, TelecomMonthStepTests (its C3 growth test gets a bus line
//   on (0, 0) and (1, 0) in both cities, as the spec's note asks), SecurityMonthStepTests and EducatedSecurityTests (and the
//   crime that follows), EmergencyMonthStepTests and EmergencyClockHappinessTests;
// - the Godot checks listed in Game/TransportGameTests.cs.
// Support/Utility.cs is not changed: no existing month-step test builds a stop, so the utility it orders is still the
// consumption (C4 adds nothing with no stop).

/// <summary>Helpers shared by the spec 045 tests.</summary>
internal static class TransportScript
{
    /// <summary>"Script examples start with import Transport (and the other modules they use)": Transport and Economy, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Transport", "import Economy", .. lines]), Tests.City.Options(city), $"045 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables =
    [
        "line_count", "stop_count", "bus_stop_cost", "metro_station_cost", "bus_stop_radius", "metro_station_radius", "covered_houses",
        "coverage", "happiness_bonus",
    ];

    /// <summary>The methods of AC-1, in order, with their parameters.</summary>
    public static readonly string[] Methods =
    [
        "create_line(name, mode)", "remove_line(name)", "add_stop(name, x, z)", "remove_stop(name, x, z)", "line_name(index)",
        "line_mode(name)", "line_stop_count(name)", "stop_x(name, index)", "stop_z(name, index)",
        "houses_in_range(mode, x, z)", // restated by spec 056 (C1, AC-19)
    ];

    /// <summary>The names of the methods of AC-1, in order.</summary>
    public static string[] MethodNames => Methods.Select(method => method[..method.IndexOf('(')]).ToArray();

    /// <summary>B6: what a message about a wrong mode lists.</summary>
    public const string ModeOptions = "TransportMode.BUS or TransportMode.METRO";

    /// <summary>Table F, written here from the spec so the tests do not read the values under test.</summary>
    public const double BusStopCost = 200;
    public const double BusStopUpkeep = 5;
    public const double MetroStationCost = 2000;
    public const double MetroStationUpkeep = 40;
    public const int BusStopRadius = 3;
    public const int MetroStationRadius = 6;
    public const double UtilityPerBusStop = 1;
    public const double UtilityPerMetroStation = 5;
    public const double MaxBonus = 10; // changed by spec 055 (table F, D-112): was 5

    /// <summary>"20 houses ... which the grid places on the first 20 cells of the fill order", as the criteria list them.</summary>
    public static readonly GridCell[] TwentyHouses =
    [
        new(0, 0),
        new(0, -1), new(-1, 0), new(1, 0), new(0, 1),
        new(-1, -1), new(1, -1), new(-1, 1), new(1, 1),
        new(0, -2), new(-2, 0), new(2, 0), new(0, 2),
        new(-1, -2), new(1, -2), new(-2, -1), new(2, -1), new(-2, 1), new(2, 1), new(-1, 2),
    ];

    /// <summary>A new CityState() with <paramref name="houses"/> houses and <paramref name="budget"/>, set by the host.</summary>
    public static CityState City(int houses = 0, double budget = 0, Action<CityState>? more = null)
        => Tests.City.Make(city =>
        {
            city.Housing.BuildingCount = houses;
            city.Economy.Budget = budget;
            more?.Invoke(city);
        });

    /// <summary>
    /// Creates the line by script and adds its stops one call each, every call expected to return true. The corners are
    /// (x, z) pairs.
    /// </summary>
    public static void Line(CityState city, string name, string mode, params (int X, int Z)[] stops)
        => Run(city, $"setup: line {name}",
                [
                    $"print(Transport.create_line(\"{name}\", TransportMode.{mode}))",
                    .. stops.Select(stop => $"print(Transport.add_stop(\"{name}\", {stop.X}, {stop.Z}))"),
                ])
            .ShouldSucceedPrinting(Enumerable.Repeat("true", stops.Length + 1).ToArray());

    /// <summary>A value read through the contract, or the exception a stub throws, so a mismatch is listed rather than thrown.</summary>
    public static string Safe<T>(Func<T> read)
    {
        try
        {
            return Convert.ToString(read(), CultureInfo.InvariantCulture) ?? "null";
        }
        catch (Exception exception)
        {
            return $"<{exception.GetType().Name}>";
        }
    }

    /// <summary>What a script reads: CityModules.ReadText(city, "Transport", name), or the exception.</summary>
    public static string Reads(CityState city, string name) => Safe(() => CityModules.ReadText(city, "Transport", name));

    /// <summary>The corners as the criteria write them: "[(-10, 0), (0, 0), (8, 5)]".</summary>
    public static string Corners(IEnumerable<GridCorner> corners)
        => "[" + string.Join(", ", corners.Select(corner => $"({corner.X}, {corner.Z})")) + "]";

    /// <summary>The line's stops in route order, through the contract, or the exception.</summary>
    public static string Stops(CityState city, string name)
        => Safe(() => Corners(city.Transport.Lines.Single(line => line.Name == name).Stops));

    /// <summary>The line's path (A2), through the contract, or the exception.</summary>
    public static string Path(CityState city, string name)
        => Safe(() => Corners(city.Transport.Lines.Single(line => line.Name == name).Path));

    /// <summary>
    /// Everything a Transport method may change, in one line, so "changes nothing" compares the whole: every line with its
    /// mode and stops, line_count, stop_count, covered_houses, coverage and the budget.
    /// </summary>
    public static string Values(CityState city)
    {
        var lines = Safe(() => string.Join(" ", city.Transport.Lines.Select(line => $"{line.Name}/{line.Mode}{Corners(line.Stops)}")));
        return string.Create(CultureInfo.InvariantCulture,
            $"lines [{lines}] line_count {Reads(city, "line_count")} stop_count {Reads(city, "stop_count")} covered_houses {Reads(city, "covered_houses")} coverage {Reads(city, "coverage")} budget {city.Economy.Budget}");
    }

    /// <summary>
    /// What a script prints for these Transport expressions on the city, in one line ("2 5"), or the error. Runs only queries
    /// unless the expressions call a method that changes the city.
    /// </summary>
    public static string Calls(CityState city, params string[] expressions)
    {
        var outcome = Script.Run(
            Script.Listing("import Transport", "print(" + string.Join(", ", expressions.Select(expression => "Transport." + expression)) + ")"),
            Tests.City.Options(city));
        return outcome.Result is { Success: true } && outcome.Printed.Count == 1
            ? outcome.Printed[0]
            : $"<{outcome.Result?.Error?.Kind}: {outcome.Result?.Error?.Message}>";
    }
}

/// <summary>Spec 045 AC-1 to AC-3: the module, the enum and the variables.</summary>
public class TransportModuleTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_CityModules_All_lists_the_thirteen_modules_as_before_then_Transport()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 046 (B1): Leisure fifteenth; restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_Transport_has_the_nine_variables_in_order()
    {
        var transport = CityModules.All.SingleOrDefault(module => module.Name == "Transport");
        Assert.True(transport is not null, "CityModules.All has no module Transport.");

        // Changed by spec 055 (AC-5): its variables as before, followed by needed.
        Assert.Equal([.. TransportScript.Variables, "needed"], transport.Variables.ToArray());
    }

    [Fact]
    public void AC1_Transport_has_the_ten_methods_in_order_with_their_parameters()
    {
        var transport = CityModules.All.SingleOrDefault(module => module.Name == "Transport");
        Assert.True(transport is not null, "CityModules.All has no module Transport.");

        Assert.Equal(
            TransportScript.Methods,
            transport.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    /// <summary>B1 / spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_B1_NameNewFile_refuses_Transport_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("transport", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"transport\") accepted the name of the built-in module Transport.");
        Assert.Contains("Transport", result.Problem ?? "", StringComparison.Ordinal);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_BuiltinEnums_All_lists_the_enums_as_before_then_TransportMode_with_BUS_and_METRO()
    {
        var all = BuiltinEnums.All;

        Assert.Equal(["TaxType", "ServiceType", "ZoneType", "SurplusMode", "EducationLevel", "TransportMode", "LeisureType", "IndustryTier", "WorldEconomy"], all.Select(info => info.Name).ToArray()); // restated by spec 050 (A1, Contract): IndustryTier last; // restated by spec 046 (B2): LeisureType seventh; restated by spec 051 (A2): and WorldEconomy
        Assert.Equal(["BUS", "METRO"], all[5].Members.ToArray());
    }

    [Fact]
    public void AC2_print_TransportMode_METRO_without_any_import_prints_TransportMode_METRO()
        => Script.Run(Script.Listing("print(TransportMode.METRO)"), label: "045 AC-2 print")
            .ShouldSucceedPrinting("TransportMode.METRO");

    /// <summary>B2 "equals only itself": not another member, not another enum's member, not a number, not its own text.</summary>
    [Fact]
    public void AC2_B2_a_TransportMode_value_equals_only_itself()
        => Script.Run(Script.Listing(
                    "print(TransportMode.BUS == TransportMode.BUS)",
                    "print(TransportMode.BUS == TransportMode.METRO)",
                    "print(TransportMode.BUS == TaxType.HOUSING)",
                    "print(TransportMode.BUS == 0)",
                    "print(TransportMode.METRO == \"TransportMode.METRO\")",
                    "print(TransportMode.BUS != TransportMode.METRO)"),
                label: "045 B2 equality")
            .ShouldSucceedPrinting("true", "false", "false", "false", "false", "true");

    /// <summary>B2 "There are no string forms": "bus" and "BUS" are not TransportMode.BUS.</summary>
    [Fact]
    public void AC2_B2_the_texts_bus_and_BUS_are_not_TransportMode_BUS()
        => Script.Run(Script.Listing("print(TransportMode.BUS == \"bus\", TransportMode.BUS == \"BUS\", \"TransportMode.BUS\" == TransportMode.BUS)"), label: "045 B2 no string form")
            .ShouldSucceedPrinting("false false false");

    /// <summary>B2 "usable in every file without import", "prints as written": both members, in a class file, with a city.</summary>
    [Fact]
    public void AC2_B2_both_members_print_as_written_in_a_class_file_too()
        => Project.Run(
                [
                    Project.MainFile(Script.Listing("import Plan", "Plan.show()")),
                    Project.File("Plan.ai", Script.Listing(
                        "class Plan:",
                        "    function show():",
                        "        print(TransportMode.BUS, TransportMode.METRO)")),
                ],
                City.Options(City.Make()),
                "045 B2 class file")
            .ShouldSucceedPrinting("TransportMode.BUS TransportMode.METRO");

    [Fact]
    public void AC2_TransportMode_TRAM_gives_the_same_kind_of_error_as_TaxType_HOUSE_listing_the_two_members()
    {
        var tax = Script.Run(Script.Listing("print(TaxType.HOUSE)"), label: "045 AC-2 TaxType.HOUSE");
        Assert.False(tax.Result?.Success ?? true, "Setup: print(TaxType.HOUSE) succeeded.");

        // The error points at the member, which starts 6 columns later after "TransportMode." than after "TaxType.".
        var outcome = Script.Run(Script.Listing("print(TransportMode.TRAM)"), label: "045 AC-2 TransportMode.TRAM")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: tax.Result.Error.Column + ("TransportMode".Length - "TaxType".Length),
                ["TransportMode.BUS", "TransportMode.METRO"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    [Fact]
    public void AC2_import_TransportMode_is_a_parse_error_like_import_TaxType()
    {
        var tax = Script.Run(Script.Listing("import TaxType"), label: "045 AC-2 import TaxType");
        Assert.Equal(ScriptErrorKind.Parse, tax.Result?.Error?.Kind);

        Script.Run(Script.Listing("import TransportMode"), label: "045 AC-2 import TransportMode")
            .ShouldFail(ScriptErrorKind.Parse, line: 1, column: tax.Result!.Error!.Column, ["TransportMode", "needs no import"], prints: []);
    }

    [Fact]
    public void AC2_var_TransportMode_gives_the_same_kind_of_error_as_var_TaxType()
    {
        var tax = Script.Run(Script.Listing("var TaxType = 1"), label: "045 AC-2 var TaxType");
        Assert.False(tax.Result?.Success ?? true, "Setup: var TaxType = 1 succeeded.");

        Script.Run(Script.Listing("var TransportMode = 1"), label: "045 AC-2 var TransportMode")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: tax.Result.Error.Column, ["TransportMode", "built-in"], prints: []);
    }

    /// <summary>B2 "the name is reserved, and a project file TransportMode.ai is never read", with spec 020 N5: no new file of that name.</summary>
    [Theory]
    [InlineData("TransportMode")]
    [InlineData("transport mode")]
    [InlineData("transportmode.ai")]
    public void AC2_B2_NameNewFile_refuses_TransportMode_in_any_case_as_built_in(string typed)
    {
        var result = ProjectFiles.NameNewFile(typed, ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, $"NameNewFile(\"{typed}\") accepted the name of the built-in enum TransportMode.");
        Assert.Contains("TransportMode", result.Problem ?? "", StringComparison.Ordinal);
        Assert.Contains("built-in", result.Problem ?? "", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>B2 "a project file TransportMode.ai is never read": the built-in enum is used, not the class in that file.</summary>
    [Fact]
    public void AC2_B2_a_project_file_TransportMode_ai_is_never_read()
        => Project.Run(
                [
                    Project.MainFile(Script.Listing("print(TransportMode.BUS)")),
                    Project.File("TransportMode.ai", Script.Listing("class TransportMode:", "    var BUS = 1")),
                ],
                City.Options(City.Make()),
                "045 B2 TransportMode.ai")
            .ShouldSucceedPrinting("TransportMode.BUS");

    /// <summary>Contract: the C# enum the host uses has Bus then Metro.</summary>
    [Fact]
    public void AC2_Contract_the_TransportMode_enum_has_Bus_and_Metro()
        => Assert.Equal(["Bus", "Metro"], Enum.GetNames<TransportMode>());

    // ---- AC-3 ----

    [Fact]
    public void AC3_on_a_new_city_the_nine_variables_print_0_0_200_2000_3_6_0_0_0()
        => TransportScript.Run(new CityState(), "AC-3",
                "print(" + string.Join(", ", TransportScript.Variables.Select(name => "Transport." + name)) + ")")
            .ShouldSucceedPrinting("0 0 200 2000 3 6 0 0 0");

    /// <summary>B4: "All are 0 in a new CityState except the four constants", through ReadText as hosts read them.</summary>
    [Fact]
    public void AC3_B4_ReadText_of_every_variable_of_a_new_city()
    {
        var city = new CityState();
        string[] expected = ["0", "0", "200", "2000", "3", "6", "0", "0", "0"];
        var problems = TransportScript.Variables
            .Select((name, index) => (name, expected: expected[index], actual: TransportScript.Reads(city, name)))
            .Where(read => read.actual != read.expected)
            .Select(read => $"ReadText(new CityState(), \"Transport\", \"{read.name}\"): expected \"{read.expected}\", got \"{read.actual}\".")
            .ToList();

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Contract: a new CityState has a TransportState with no line and every value 0 (B7: each launch starts with none).</summary>
    [Fact]
    public void AC3_Contract_a_new_CityState_has_no_line_and_every_Transport_value_0()
    {
        var transport = new CityState().Transport;

        Assert.NotNull(transport);
        Assert.Equal(
            "lines 0 line_count 0 stop_count 0 bus_stops 0 metro_stations 0 covered_houses 0 coverage 0 happiness_bonus 0",
            $"lines {TransportScript.Safe(() => transport.Lines.Count)} line_count {TransportScript.Safe(() => transport.LineCount)} stop_count {TransportScript.Safe(() => transport.StopCount)} bus_stops {TransportScript.Safe(() => transport.BusStopCount)} metro_stations {TransportScript.Safe(() => transport.MetroStationCount)} covered_houses {TransportScript.Safe(() => transport.CoveredHouses)} coverage {TransportScript.Safe(() => transport.Coverage)} happiness_bonus {TransportScript.Safe(() => transport.HappinessBonus)}");
    }

    [Fact]
    public void AC3_assigning_coverage_is_a_runtime_error_naming_it_read_only()
    {
        var city = TransportScript.City(houses: 20, budget: 1000);
        var before = TransportScript.Values(city);

        var outcome = TransportScript.Run(city, "AC-3 coverage = 5", "Transport.coverage = 5")
            .ShouldFail(ScriptErrorKind.Runtime, line: TransportScript.Line(1), messageContains: ["coverage", "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(before, TransportScript.Values(city));
    }

    /// <summary>B4: "read-only like every module variable", every one of the nine.</summary>
    [Theory]
    [InlineData("line_count")]
    [InlineData("stop_count")]
    [InlineData("bus_stop_cost")]
    [InlineData("metro_station_cost")]
    [InlineData("bus_stop_radius")]
    [InlineData("metro_station_radius")]
    [InlineData("covered_houses")]
    [InlineData("happiness_bonus")]
    public void AC3_B4_assigning_any_variable_is_a_runtime_error_naming_it_read_only(string name)
    {
        var line = $"Transport.{name} = 1";
        var city = TransportScript.City(houses: 20, budget: 1000);
        var before = TransportScript.Values(city);

        TransportScript.Run(city, $"B4 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: TransportScript.Line(1), messageContains: [name, "read-only"], prints: []);

        Assert.Equal(before, TransportScript.Values(city));
    }

    [Fact]
    public void AC3_without_import_Transport_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "045 AC-3 Housing");
        var transport = Script.Run(Script.Listing("print(Transport.line_count)"), City.Options(City.Make()), "045 AC-3 Transport");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(transport.Result?.Success ?? true, "Transport without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = transport.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Transport", StringComparison.Ordinal), actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC3_with_import_Transport_the_module_is_read()
        => Script.Run(Script.Listing("import Transport", "print(Transport.line_count)"), City.Options(City.Make()), "045 AC-3 with import")
            .ShouldSucceedPrinting("0");
}

/// <summary>Spec 045 AC-4 to AC-13: lines and stops, and the city across runs.</summary>
public class TransportLinesAndStopsTests
{
    // ---- AC-4: create_line ----

    [Fact]
    public void AC4_create_line_Azul_BUS_returns_true_costs_nothing_and_the_queries_read_it()
    {
        var city = TransportScript.City(budget: 1000);

        TransportScript.Run(city, "AC-4",
                "print(Transport.create_line(\"Azul\", TransportMode.BUS))",
                "print(Transport.line_count, Transport.stop_count, Economy.budget)",
                "print(Transport.line_name(0))",
                "print(Transport.line_mode(\"Azul\"))",
                "print(Transport.line_stop_count(\"Azul\"))")
            .ShouldSucceedPrinting("true", "1 0 1000", "Azul", "TransportMode.BUS", "0");

        Assert.Equal(1000, city.Economy.Budget);
    }

    [Fact]
    public void AC4_a_taken_name_returns_false_whatever_the_mode_and_changes_nothing()
    {
        var city = TransportScript.City(budget: 1000);
        TransportScript.Line(city, "Azul", "BUS");
        var before = TransportScript.Values(city);

        TransportScript.Run(city, "AC-4 taken", "print(Transport.create_line(\"Azul\", TransportMode.METRO))", "print(Transport.line_mode(\"Azul\"))")
            .ShouldSucceedPrinting("false", "TransportMode.BUS");

        Assert.Equal(before, TransportScript.Values(city));
    }

    /// <summary>AC-4 and B6: names are compared exactly, as written, spaces included: "Azul", "azul" and " Azul" are three lines.</summary>
    [Fact]
    public void AC4_B6_names_are_compared_exactly_so_azul_and_space_Azul_are_other_lines()
    {
        var city = TransportScript.City(budget: 1000);
        TransportScript.Line(city, "Azul", "BUS");

        TransportScript.Run(city, "AC-4 azul",
                "print(Transport.create_line(\"azul\", TransportMode.METRO))",
                "print(Transport.create_line(\" Azul\", TransportMode.BUS))",
                "print(Transport.line_count, Transport.line_name(1), Transport.line_mode(\"azul\"))",
                "print(Transport.line_name(2) == \" Azul\")")
            .ShouldSucceedPrinting("true", "true", "3 azul TransportMode.METRO", "true");
    }

    /// <summary>B6: there is no length limit on a name.</summary>
    [Fact]
    public void AC4_B6_a_long_name_is_a_line_name()
    {
        var name = new string('L', 300);
        var city = TransportScript.City(budget: 1000);

        TransportScript.Run(city, "B6 long name",
                $"print(Transport.create_line(\"{name}\", TransportMode.BUS))",
                $"print(Transport.line_name(0) == \"{name}\")")
            .ShouldSucceedPrinting("true", "true");
    }

    // ---- AC-5: add_stop and the queries ----

    /// <summary>AC-5's city: budget 1000 and line Azul (bus) with stops (-10, 0), (0, 0) and (8, 5), each add_stop true.</summary>
    private static CityState Ac5City()
    {
        var city = TransportScript.City(budget: 1000);
        TransportScript.Line(city, "Azul", "BUS");
        TransportScript.Run(city, "AC-5",
                "print(Transport.add_stop(\"Azul\", -10, 0))",
                "print(Transport.add_stop(\"Azul\", 0, 0))",
                "print(Transport.add_stop(\"Azul\", 8, 5))")
            .ShouldSucceedPrinting("true", "true", "true");
        return city;
    }

    [Fact]
    public void AC5_three_bus_stops_return_true_cost_600_and_are_the_lines_Stops_in_order()
    {
        var city = Ac5City();

        TransportScript.Run(city, "AC-5 read",
                "print(Transport.stop_count, Economy.budget, Transport.line_stop_count(\"Azul\"))",
                "print(Transport.stop_x(\"Azul\", 2), Transport.stop_z(\"Azul\", 2))",
                "print(Transport.stop_x(\"Azul\", 0), Transport.stop_z(\"Azul\", 0))")
            .ShouldSucceedPrinting("3 400 3", "8 5", "-10 0");

        Assert.Equal(400, city.Economy.Budget);
        Assert.Equal("[(-10, 0), (0, 0), (8, 5)]", TransportScript.Stops(city, "Azul"));
    }

    [Fact]
    public void AC5_queries_of_nothing_there_are_null_and_line_stop_count_of_no_line_is_0()
        => TransportScript.Run(Ac5City(), "AC-5 null",
                "print(Transport.stop_x(\"Azul\", 3))",
                "print(Transport.stop_x(\"Nada\", 0))",
                "print(Transport.line_mode(\"Nada\"))",
                "print(Transport.line_name(1))",
                "print(Transport.stop_z(\"Azul\", 3), Transport.stop_z(\"Nada\", 0))",
                "print(Transport.line_stop_count(\"Nada\"))")
            .ShouldSucceedPrinting("null", "null", "null", "null", "null null", "0");

    /// <summary>B6: "No other call does": the queries change nothing (not even the figures, B8).</summary>
    [Fact]
    public void AC5_B6_the_queries_change_nothing()
    {
        var city = Ac5City();
        var before = TransportScript.Values(city);

        TransportScript.Run(city, "B6 queries",
                "print(Transport.line_name(0), Transport.line_mode(\"Azul\"), Transport.line_stop_count(\"Azul\"), Transport.stop_x(\"Azul\", 1), Transport.stop_z(\"Azul\", 1))")
            .ShouldSucceedPrinting("Azul TransportMode.BUS 3 0 0");

        Assert.Equal(before, TransportScript.Values(city));
    }

    /// <summary>B3: a metro line's stops are metro stations; line_mode reads METRO.</summary>
    [Fact]
    public void AC5_B3_a_metro_lines_stops_cost_metro_station_cost_each()
    {
        var city = TransportScript.City(budget: 5000);
        TransportScript.Line(city, "Verde", "METRO", (-15, -15), (15, 15));

        TransportScript.Run(city, "B3 metro", "print(Transport.line_mode(\"Verde\"), Transport.stop_count, Economy.budget)")
            .ShouldSucceedPrinting("TransportMode.METRO 2 1000");
        Assert.Equal("Bus 0 Metro 2", $"Bus {TransportScript.Safe(() => city.Transport.BusStopCount)} Metro {TransportScript.Safe(() => city.Transport.MetroStationCount)}");
    }

    // ---- AC-6: false, nothing changes ----

    [Fact]
    public void AC6_a_stop_already_on_the_line_or_an_unknown_line_returns_false_and_changes_nothing()
    {
        var city = Ac5City();
        var before = TransportScript.Values(city);

        TransportScript.Run(city, "AC-6",
                "print(Transport.add_stop(\"Azul\", 0, 0))",
                "print(Transport.add_stop(\"Nada\", 1, 1))")
            .ShouldSucceedPrinting("false", "false");

        Assert.Equal(before, TransportScript.Values(city));
    }

    [Fact]
    public void AC6_with_budget_199_a_bus_stop_returns_false_and_changes_nothing()
    {
        var city = Ac5City();
        city.Economy.Budget = 199;
        var before = TransportScript.Values(city);

        TransportScript.Run(city, "AC-6 budget 199", "print(Transport.add_stop(\"Azul\", 1, 1))")
            .ShouldSucceedPrinting("false");

        Assert.Equal(before, TransportScript.Values(city));
    }

    [Theory]
    [InlineData(1999, "false 1999 0")]
    [InlineData(2000, "true 0 1")]
    public void AC6_a_metro_station_needs_a_budget_of_2000(double budget, string printed)
    {
        var city = TransportScript.City(budget: budget);
        TransportScript.Line(city, "Verde", "METRO");

        TransportScript.Run(city, $"AC-6 metro at {budget}", "print(Transport.add_stop(\"Verde\", 1, 1), Economy.budget, Transport.stop_count)")
            .ShouldSucceedPrinting(printed);
    }

    /// <summary>B6: "Economy.budget is below the cost": exactly the cost is enough for a bus stop too.</summary>
    [Fact]
    public void AC6_B6_a_budget_of_exactly_200_buys_a_bus_stop()
    {
        var city = TransportScript.City(budget: 200);
        TransportScript.Line(city, "Azul", "BUS");

        TransportScript.Run(city, "B6 200", "print(Transport.add_stop(\"Azul\", 1, 1), Economy.budget)")
            .ShouldSucceedPrinting("true 0");
    }

    // ---- AC-7: two lines share a corner ----

    [Fact]
    public void AC7_two_lines_may_each_have_a_stop_on_the_same_corner()
    {
        var city = TransportScript.City(budget: 1000);
        TransportScript.Line(city, "Azul", "BUS");
        TransportScript.Line(city, "Rosa", "BUS");

        TransportScript.Run(city, "AC-7",
                "print(Transport.add_stop(\"Azul\", 4, 0))",
                "print(Transport.add_stop(\"Rosa\", 4, 0))",
                "print(Transport.stop_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "true", "2 600");
    }

    // ---- AC-8: the border ----

    [Fact]
    public void AC8_the_corners_at_the_border_are_allowed()
    {
        var city = TransportScript.City(budget: 1000);
        TransportScript.Line(city, "Azul", "BUS");

        TransportScript.Run(city, "AC-8",
                "print(Transport.add_stop(\"Azul\", -20, -20))",
                "print(Transport.add_stop(\"Azul\", 21, 21))")
            .ShouldSucceedPrinting("true", "true");
        Assert.Equal("[(-20, -20), (21, 21)]", TransportScript.Stops(city, "Azul"));
    }

    /// <summary>A1: x and z are each from -20 to 21, so the two other corners of the border are allowed too.</summary>
    [Fact]
    public void AC8_A1_corners_minus20_21_and_21_minus20_are_allowed()
    {
        var city = TransportScript.City(budget: 1000);
        TransportScript.Line(city, "Azul", "BUS");

        TransportScript.Run(city, "A1 border",
                "print(Transport.add_stop(\"Azul\", -20, 21), Transport.add_stop(\"Azul\", 21, -20))")
            .ShouldSucceedPrinting("true true");
    }

    // ---- AC-9: Runtime errors ----

    /// <summary>
    /// AC-9: each call is a Runtime error at its line, whose message contains the part given, and line_count, stop_count
    /// and the budget are unchanged afterwards. The city has budget 1000 and an empty bus line Azul. B6: arguments are
    /// checked from left to right, so an unknown line or a taken name does not turn a bad argument into false.
    /// </summary>
    [Theory]
    [InlineData("Transport.create_line(\"\", TransportMode.BUS)", "line name")]
    [InlineData("Transport.create_line(\"   \", TransportMode.BUS)", "line name")]
    [InlineData("Transport.create_line(5, TransportMode.BUS)", "line name")]
    [InlineData("Transport.create_line(null, TransportMode.BUS)", "line name")]
    [InlineData("Transport.create_line(\"X\", \"bus\")", TransportScript.ModeOptions)]
    [InlineData("Transport.create_line(\"X\", ZoneType.HOUSING)", TransportScript.ModeOptions)]
    [InlineData("Transport.create_line(\"X\", 1)", TransportScript.ModeOptions)]
    [InlineData("Transport.add_stop(\"Azul\", 22, 0)", "from -20 to 21")]
    [InlineData("Transport.add_stop(\"Azul\", 0, -21)", "from -20 to 21")]
    [InlineData("Transport.add_stop(\"Azul\", 2.5, 0)", "from -20 to 21")]
    [InlineData("Transport.add_stop(\"Azul\", \"3\", 0)", "from -20 to 21")]
    [InlineData("Transport.add_stop(\"Azul\", null, 0)", "from -20 to 21")]
    [InlineData("Transport.remove_stop(\"Azul\", 22, 0)", "from -20 to 21")]
    [InlineData("Transport.remove_stop(\"Azul\", 0, -21)", "from -20 to 21")]
    [InlineData("Transport.remove_stop(\"Azul\", 2.5, 0)", "from -20 to 21")]
    [InlineData("Transport.remove_stop(\"Azul\", \"3\", 0)", "from -20 to 21")]
    [InlineData("Transport.remove_stop(\"Azul\", null, 0)", "from -20 to 21")]
    [InlineData("Transport.stop_x(\"Azul\", -1)", "index")]
    [InlineData("Transport.stop_z(\"Azul\", 1.5)", "index")]
    [InlineData("Transport.line_name(-1)", "index")]
    [InlineData("Transport.add_stop(\"Nada\", 22, 0)", "from -20 to 21")]
    [InlineData("Transport.create_line(\"Azul\", \"bus\")", TransportScript.ModeOptions)]
    public void AC9_a_bad_argument_is_a_runtime_error_at_the_call_and_changes_nothing(string call, string messagePart)
    {
        var city = TransportScript.City(budget: 1000);
        TransportScript.Line(city, "Azul", "BUS");
        var before = TransportScript.Values(city);

        var outcome = TransportScript.Run(city, $"AC-9 {call}", $"print({call})")
            .ShouldFail(ScriptErrorKind.Runtime, line: TransportScript.Line(1), messageContains: [messagePart], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(before, TransportScript.Values(city));
    }

    /// <summary>B6: the other methods check their name and corner too: line_mode, line_stop_count, remove_line and stop_x.</summary>
    [Theory]
    [InlineData("Transport.remove_line(\"\")", "line name")]
    [InlineData("Transport.line_mode(7)", "line name")]
    [InlineData("Transport.line_stop_count(\"  \")", "line name")]
    [InlineData("Transport.stop_x(null, 0)", "line name")]
    [InlineData("Transport.add_stop(true, 0, 0)", "line name")]
    [InlineData("Transport.remove_stop(\"Azul\", 21.5, 0)", "from -20 to 21")]
    [InlineData("Transport.add_stop(\"Azul\", 0, 22)", "from -20 to 21")]
    [InlineData("Transport.line_name(\"0\")", "index")]
    [InlineData("Transport.stop_z(\"Azul\", null)", "index")]
    public void AC9_B6_the_other_methods_check_their_arguments_the_same_way(string call, string messagePart)
    {
        var city = TransportScript.City(budget: 1000);
        TransportScript.Line(city, "Azul", "BUS", (1, 1), (2, 1));
        var before = TransportScript.Values(city);

        TransportScript.Run(city, $"B6 {call}", $"print({call})")
            .ShouldFail(ScriptErrorKind.Runtime, line: TransportScript.Line(1), messageContains: [messagePart], prints: []);

        Assert.Equal(before, TransportScript.Values(city));
    }

    /// <summary>B6: "Arguments are checked from left to right": a bad name is reported before a bad corner.</summary>
    [Fact]
    public void AC9_B6_arguments_are_checked_from_left_to_right()
        => TransportScript.Run(TransportScript.City(budget: 1000), "B6 left to right", "print(Transport.add_stop(\"\", 99, 0))")
            .ShouldFail(ScriptErrorKind.Runtime, line: TransportScript.Line(1), messageContains: ["line name"], prints: [],
                messageDoesNotContain: ["from -20 to 21"]);

    /// <summary>
    /// "the error any module method gives for a wrong number of arguments" (D-031): the message Utilities.buy() gives, with
    /// the method's name, its number of parameters, its parameters and the number given in place of buy's. Transport is as
    /// long as Utilities, so the error points at the same column.
    /// </summary>
    [Theory]
    [InlineData("Transport.create_line(\"X\")", "create_line", "2 values", "(name, mode)", 1)]
    [InlineData("Transport.add_stop(\"Azul\", 1)", "add_stop", "3 values", "(name, x, z)", 2)]
    [InlineData("Transport.remove_line()", "remove_line", "1 value", "(name)", 0)]
    [InlineData("Transport.line_name()", "line_name", "1 value", "(index)", 0)]
    public void AC9_a_wrong_number_of_arguments_gives_the_error_any_module_method_gives_and_changes_nothing(
        string call, string method, string values, string parameters, int given)
    {
        var earlier = Script.Run(
            Script.Listing("import Utilities", "import Economy", "Utilities.buy()"),
            City.Options(City.Make(city => { city.Economy.Budget = 10000; city.Economy.UtilityImportPrice = 1; })),
            "045 AC-9 Utilities.buy()");
        Assert.False(earlier.Result?.Success ?? true, "Setup: Utilities.buy() succeeded.");
        var expected = earlier.Result!.Error!;
        Assert.Equal(TransportScript.Line(1), expected.Line);
        foreach (var part in new[] { "'buy'", "1 value", "(amount)", "given 0" })
        {
            Assert.Contains(part, expected.Message, StringComparison.Ordinal);
        }

        var expectedMessage = expected.Message
            .Replace("'buy'", $"'{method}'", StringComparison.Ordinal)
            .Replace("1 value", values, StringComparison.Ordinal)
            .Replace("(amount)", parameters, StringComparison.Ordinal)
            .Replace("given 0", $"given {given}", StringComparison.Ordinal);

        var city = TransportScript.City(budget: 1000);
        TransportScript.Line(city, "Azul", "BUS");
        var before = TransportScript.Values(city);

        var outcome = TransportScript.Run(city, $"AC-9 {call}", call).ShouldFail(expected.Kind, line: expected.Line, prints: []);
        var actual = outcome.Result!.Error!;
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expectedMessage, actual.Message);

        Assert.Equal(before, TransportScript.Values(city));
    }

    // ---- AC-10: remove_stop ----

    [Fact]
    public void AC10_remove_stop_joins_the_stops_before_and_after_with_no_money_back()
    {
        var city = Ac5City();

        TransportScript.Run(city, "AC-10",
                "print(Transport.remove_stop(\"Azul\", 0, 0))",
                "print(Transport.stop_count, Economy.budget, Transport.stop_x(\"Azul\", 1), Transport.stop_z(\"Azul\", 1))",
                "print(Transport.remove_stop(\"Azul\", 0, 0))",
                "print(Transport.remove_stop(\"Nada\", 0, 0))")
            .ShouldSucceedPrinting("true", "2 400 8 5", "false", "false");

        Assert.Equal("[(-10, 0), (8, 5)]", TransportScript.Stops(city, "Azul"));
    }

    [Fact]
    public void AC10_B6_a_remove_stop_that_returns_false_changes_nothing()
    {
        var city = Ac5City();
        var before = TransportScript.Values(city);

        TransportScript.Run(city, "B6 remove_stop false", "print(Transport.remove_stop(\"Azul\", 1, 1), Transport.remove_stop(\"Nada\", 0, 0))")
            .ShouldSucceedPrinting("false false");

        Assert.Equal(before, TransportScript.Values(city));
    }

    /// <summary>B6: "the others keep their order": removing the first stop leaves the rest in route order.</summary>
    [Fact]
    public void AC10_B6_removing_the_first_stop_keeps_the_others_in_order()
    {
        var city = Ac5City();

        TransportScript.Run(city, "B6 remove first", "print(Transport.remove_stop(\"Azul\", -10, 0))")
            .ShouldSucceedPrinting("true");

        Assert.Equal("[(0, 0), (8, 5)]", TransportScript.Stops(city, "Azul"));
    }

    /// <summary>B3: a stop removed from a line can be added again; it goes to the end of the route.</summary>
    [Fact]
    public void AC10_B3_a_removed_stop_added_again_goes_to_the_end_of_the_route()
    {
        var city = Ac5City();

        TransportScript.Run(city, "B3 again",
                "print(Transport.remove_stop(\"Azul\", 0, 0), Transport.add_stop(\"Azul\", 0, 0), Economy.budget)")
            .ShouldSucceedPrinting("true true 200");

        Assert.Equal("[(-10, 0), (8, 5), (0, 0)]", TransportScript.Stops(city, "Azul"));
    }

    // ---- AC-11: remove_line ----

    [Fact]
    public void AC11_remove_line_removes_its_stops_gives_no_money_back_and_frees_the_name()
    {
        var city = Ac5City();
        TransportScript.Run(city, "AC-10 setup", "print(Transport.remove_stop(\"Azul\", 0, 0))").ShouldSucceedPrinting("true");

        TransportScript.Run(city, "AC-11",
                "print(Transport.remove_line(\"Azul\"))",
                "print(Transport.line_count, Transport.stop_count, Economy.budget)",
                "print(Transport.remove_line(\"Azul\"))",
                "print(Transport.create_line(\"Azul\", TransportMode.METRO))",
                "print(Transport.line_mode(\"Azul\"), Transport.line_stop_count(\"Azul\"))")
            .ShouldSucceedPrinting("true", "0 0 400", "false", "true", "TransportMode.METRO 0");
    }

    /// <summary>B6: line_name follows creation order; a removed line leaves no gap.</summary>
    [Fact]
    public void AC11_B6_line_name_follows_creation_order_without_the_removed_line()
    {
        var city = TransportScript.City(budget: 1000);
        TransportScript.Line(city, "A", "BUS");
        TransportScript.Line(city, "B", "METRO");
        TransportScript.Line(city, "C", "BUS");

        TransportScript.Run(city, "B6 line_name",
                "print(Transport.remove_line(\"B\"))",
                "print(Transport.line_name(0), Transport.line_name(1), Transport.line_name(2), Transport.line_count)")
            .ShouldSucceedPrinting("true", "A C null 2");

        Assert.Equal("A C", TransportScript.Safe(() => string.Join(" ", city.Transport.Lines.Select(line => line.Name))));
    }

    // ---- AC-12: lines belong to the city ----

    [Fact]
    public void AC12_lines_belong_to_the_city_and_a_second_run_sees_them()
    {
        var city = TransportScript.City(budget: 1000);
        TransportScript.Run(city, "AC-12 first run",
                "Transport.create_line(\"Azul\", TransportMode.BUS)",
                "Transport.add_stop(\"Azul\", 1, 1)")
            .ShouldSucceedPrinting();

        TransportScript.Run(city, "AC-12 second run",
                "print(Transport.line_count)",
                "print(Transport.create_line(\"Azul\", TransportMode.BUS))",
                "print(Transport.add_stop(\"Azul\", 1, 1))")
            .ShouldSucceedPrinting("1", "false", "false");
    }

    /// <summary>B7: "Each stage's city has its own": two CityStates do not share their lines.</summary>
    [Fact]
    public void AC12_B7_each_CityState_has_its_own_lines()
    {
        var first = TransportScript.City(budget: 1000);
        var second = TransportScript.City(budget: 1000);
        TransportScript.Line(first, "Azul", "BUS", (1, 1));

        TransportScript.Run(second, "B7 second city", "print(Transport.line_count, Transport.create_line(\"Azul\", TransportMode.BUS))")
            .ShouldSucceedPrinting("0 true");
    }

    /// <summary>B7: lines are in every file of a run: a class file sees and changes the same lines.</summary>
    [Fact]
    public void AC12_B7_every_file_sees_the_same_lines()
        => Project.Run(
                [
                    Project.MainFile(Script.Listing("import Transport", "import Plan", "Transport.create_line(\"Azul\", TransportMode.BUS)", "Plan.grow()", "print(Transport.stop_count)")),
                    Project.File("Plan.ai", Script.Listing(
                        "import Transport",
                        "class Plan:",
                        "    function grow():",
                        "        print(Transport.line_count, Transport.add_stop(\"Azul\", 2, 2))")),
                ],
                City.Options(TransportScript.City(budget: 1000)),
                "045 B7 class file")
            .ShouldSucceedPrinting("1 true", "1");

    // ---- AC-13: stops take no cell and ignore districts ----

    /// <summary>The cells of the placed houses, in the grid's order.</summary>
    private static string Houses(CityState city)
        => string.Join(" ", city.Grid.Buildings.Where(building => building.Type == BuildingType.Housing).Select(building => $"({building.Cell.X}, {building.Cell.Z})"));

    private static CityState HomesCity()
    {
        var city = TransportScript.City(houses: 20, budget: 1000);
        Script.Run(
                Script.Listing("import Administration", "print(Administration.create_district(\"Homes\", -1, -1, 1, 1, ZoneType.HOUSING))"),
                City.Options(city),
                "045 AC-13 district")
            .ShouldSucceedPrinting("true");
        city.Grid.Sync(city);
        return city;
    }

    [Fact]
    public void AC13_stops_take_no_cell_and_ignore_districts()
    {
        var with = HomesCity();
        var without = HomesCity();
        var before = Houses(with);
        Assert.Equal(before, Houses(without));

        TransportScript.Line(with, "Azul", "BUS", (0, 0), (1, 1));
        with.Grid.Sync(with);
        Assert.Equal(before, Houses(with));

        with.Housing.BuildingCount = 21;
        without.Housing.BuildingCount = 21;
        with.Grid.Sync(with);
        without.Grid.Sync(without);

        Assert.Equal(Houses(without), Houses(with));
        Assert.Equal(21, with.Grid.Buildings.Count(building => building.Type == BuildingType.Housing));
    }

    /// <summary>A3: "a building never blocks a stop": a corner surrounded by houses takes a stop.</summary>
    [Fact]
    public void AC13_A3_a_corner_between_four_houses_takes_a_stop()
    {
        var city = TransportScript.City(houses: 20, budget: 1000);
        city.Grid.Sync(city);
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 1), (0, 1));

        Assert.Equal(20, city.Grid.Buildings.Count(building => building.Type == BuildingType.Housing));
    }
}

/// <summary>Spec 045 AC-31: the texts of table E4.</summary>
public class TransportDescriptionsTests
{
    public static readonly (string Member, string Text)[] TableE4 =
    [
        ("", "Bus and metro lines. Houses near a stop of a line with two or more stops are served, making people a little happier."),
        ("line_count", "Number of transport lines."),
        ("stop_count", "Number of stops of every line, bus stops and metro stations together."),
        ("bus_stop_cost", "What one bus stop costs to build."),
        ("metro_station_cost", "What one metro station costs to build."),
        ("bus_stop_radius", "How far a bus stop reaches, in grid cells, in every direction."),
        ("metro_station_radius", "How far a metro station reaches, in grid cells, in every direction."),
        ("covered_houses", "Houses near a stop of a line with at least two stops."),
        ("coverage", "Percentage of the city's houses served by transport, from 0 to 100."),
        ("happiness_bonus", "Happiness points transit added this month; below 0 when houses lack it. 0 until people expect transit."), // changed by spec 055 (E4)
        ("needed", "True once people expect transit: from 500 inhabitants. Then houses near a stop raise happiness, the others lower it."), // spec 055 (E4)
        ("create_line", "Creates an empty line called name, for TransportMode.BUS or TransportMode.METRO. Returns false if the name is taken."),
        ("remove_line", "Removes the line called name and all its stops. Returns false if there is no such line."),
        ("add_stop", "Adds a stop on grid corner (x, z), from -20 to 21, at the line's end. Returns false if already there or money is short."),
        ("remove_stop", "Removes the line's stop on the grid corner (x, z). Returns false if there is none."),
        ("line_name", "The name of a line, by its place in creation order, starting at 0. Null if there is none."),
        ("line_mode", "Whether the line is a bus or a metro line. Null if there is no such line."),
        ("line_stop_count", "How many stops the line has."),
        ("stop_x", "The x of a line's stop, by its place in the route, starting at 0. Null if there is none."),
        ("stop_z", "The z of a line's stop, by its place in the route, starting at 0. Null if there is none."),
        // Restated by spec 056 (D2).
        ("houses_in_range", "How many houses without transit a stop of the given mode on the grid corner (x, z) would reach. Builds nothing."),
    ];

    public static readonly (string Member, string Text)[] EnumTexts =
    [
        ("", "The kinds of transport line. Use them with Transport.create_line."),
        ("BUS", "Buses: cheap stops that reach the houses close by."),
        ("METRO", "The metro: costly underground stations that reach much farther."),
    ];

    public static TheoryData<string, string> Rows()
    {
        var data = new TheoryData<string, string>();
        foreach (var (member, text) in TableE4)
        {
            data.Add(member, text);
        }

        return data;
    }

    public static TheoryData<string, string> EnumRows()
    {
        var data = new TheoryData<string, string>();
        foreach (var (member, text) in EnumTexts)
        {
            data.Add(member, text);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Rows))]
    public void AC31_CityModules_Describe_returns_the_E4_text(string member, string text)
        => Assert.Equal(text, member == "" ? CityModules.Describe("Transport") : CityModules.Describe("Transport", member));

    [Theory]
    [MemberData(nameof(EnumRows))]
    public void AC31_BuiltinEnums_Describe_returns_the_E4_text(string member, string text)
        => Assert.Equal(text, member == "" ? BuiltinEnums.Describe("TransportMode") : BuiltinEnums.Describe("TransportMode", member));

    /// <summary>Every member the module lists has a row of table E4, and no row names a member it does not list.</summary>
    [Fact]
    public void AC31_table_E4_has_a_row_for_every_member_of_the_module()
    {
        var transport = CityModules.All.SingleOrDefault(module => module.Name == "Transport");
        Assert.True(transport is not null, "CityModules.All has no module Transport.");

        Assert.Equal(
            transport.Variables.Concat(transport.Methods.Select(method => method.Name)).Order(StringComparer.Ordinal),
            TableE4.Where(row => row.Member != "").Select(row => row.Member).Order(StringComparer.Ordinal));
    }

    /// <summary>Spec 009's limit, on the texts the implementation returns: one line, at most 120 characters, plain text.</summary>
    [Fact]
    public void AC31_every_E4_text_returned_is_one_line_of_at_most_120_characters()
    {
        var texts = TableE4
            .Select(row => ($"Transport.{row.Member}", row.Member == "" ? CityModules.Describe("Transport") : CityModules.Describe("Transport", row.Member)))
            .Concat(EnumTexts.Select(row => ($"TransportMode.{row.Member}", row.Member == "" ? BuiltinEnums.Describe("TransportMode") : BuiltinEnums.Describe("TransportMode", row.Member))));
        var problems = texts
            .Where(row => row.Item2.Length > 120 || row.Item2.Contains('\n') || row.Item2.Contains('\r') || row.Item2.Contains('`') || row.Item2.Contains('\\'))
            .Select(row => $"{row.Item1}: {row.Item2.Length} characters: {row.Item2}")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData("lines")]
    [InlineData("COVERAGE")]
    [InlineData("build_cost")]
    public void AC31_an_unknown_member_of_Transport_throws_ArgumentException(string member)
    {
        // Only meaningful once Transport exists: CityModules.Describe("Transport") must not throw.
        Assert.Equal(TableE4[0].Text, CityModules.Describe("Transport"));
        Assert.ThrowsAny<ArgumentException>(() => CityModules.Describe("Transport", member));
    }

    [Fact]
    public void AC31_an_unknown_member_of_TransportMode_throws_ArgumentException()
    {
        Assert.Equal(EnumTexts[0].Text, BuiltinEnums.Describe("TransportMode"));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("TransportMode", "TRAM"));
    }
}

/// <summary>Spec 045 AC-32: Tuning has the constants of table F.</summary>
public class TransportTuningTests
{
    public static TheoryData<string, double> TableF() => new()
    {
        { "BusStopCost", 200 },
        { "BusStopUpkeep", 5 },
        { "MetroStationCost", 2000 },
        { "MetroStationUpkeep", 40 },
        { "BusStopRadius", 3 },
        { "MetroStationRadius", 6 },
        { "UtilityPerBusStop", 1 },
        { "UtilityPerMetroStation", 5 },
        { "TransportMaxBonus", 10 }, // changed by spec 055 (table F, D-112): was 5
    };

    /// <summary>Read by name, so the test compiles before the constants exist and names the missing ones.</summary>
    [Theory]
    [MemberData(nameof(TableF))]
    public void AC32_Tuning_has_the_constant_with_the_value_of_table_F(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 045 table F: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 045 table F gives {value}.");
    }
}
