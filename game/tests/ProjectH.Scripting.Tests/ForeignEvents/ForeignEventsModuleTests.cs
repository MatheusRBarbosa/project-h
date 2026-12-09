using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Game;
using ProjectH.Scripting.Tests.NaturalEvents;

namespace ProjectH.Scripting.Tests.ForeignEvents;

// Spec 051 - Foreign events: a world economy in boom, normal or recession, drawn once a year, moves trade prices, newcomers
// from abroad and tourists. The Scripting criteria of "Module" (AC-1, AC-2), ScheduleWorldEconomy's argument checks (AC-5's
// last sentence, B5), the descriptions (AC-16), the constants (AC-17), AC-21 and the Contract are here. The month step (AC-3
// to AC-11, AC-18 to AC-20 and the edges of section B) is in ForeignEventsMonthStepTests.cs, code assistance (AC-14) in
// CodeAssistance/ForeignEventsCodeAssistTests.cs and the game (AC-12, AC-13, AC-15, C4) in Game/ForeignEventsGameTests.cs.
//
// As the spec says: "Script examples start with import ForeignEvents (and the other modules they use) and run on a new
// CityState() unless said otherwise." Message parts are compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (a nineteenth module, ForeignEvents, and a ninth built-in enum, WorldEconomy; W1 sets
// the five foreign prices at every Step, D-178; W2 draws once more at Steps 11, 23, 35, ...):
// - spec 006/007: ModuleDescriptionTests (M1 gains ForeignEvents; 159 variables, still 70 methods);
// - spec 009: DescriptionsTests.TableD (the C5 rows), Assist.ModuleNames, SuggestionsTests' module and enum sets, and the
//   import-line and enum-name sets of every module's code-assist tests and of EnumCodeAssistTests;
// - spec 020: BuiltinEnumsListTests (WorldEconomy last);
// - the module and enum lists of AdministrationModuleAndEnumTests, UtilitiesModuleAndEnumTests, TelecomModuleTests,
//   OfficesModuleTests, SecurityModuleTests, EmergencyModuleTests, EducationModuleTests, TransportModuleTests,
//   LeisureModuleTests, EnvironmentModuleTests, TourismModuleTests, NaturalEventsModuleTests, IndustryTiersModuleTests and
//   StreetsTests.AC15;
// - prices set by hand before a Step (the note for the qa-agent, D-178): spec 035 AC-17 (export price 8) and its C1 test (a
//   Step leaves the prices), spec 035 AC-36 (a cover at import price 30), spec 050's A5 tests of host-set export prices
//   (400; 60, 100 and 400), now stated through a scheduled phase;
// - a bare CityState pays its utility cover at 15 from its first Step (AC-18): the money of spec 039 AC-11, spec 040 AC-21,
//   spec 041 AC-17 and spec 043 AC-18;
// - the Godot checks listed in Game/ForeignEventsGameTests.cs.

/// <summary>Helpers shared by the spec 051 tests.</summary>
internal static class World
{
    /// <summary>"Script examples start with import ForeignEvents".</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import ForeignEvents", .. lines]), Tests.City.Options(city), $"051 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the import.</summary>
    public static int Line(int n) => n + 1;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables = ["world_economy", "forecast", "price_factor", "immigrants", "tourism_factor"];

    /// <summary>Changed by spec 058 (A1): ForeignEvents' variables now end with energy_crisis and energy_crisis_forecast.</summary>
    public static readonly string[] AllVariables = [.. Variables, "energy_crisis", "energy_crisis_forecast"];

    /// <summary>AC-2's print line.</summary>
    public const string PrintAll =
        "print(ForeignEvents.world_economy, ForeignEvents.forecast, ForeignEvents.price_factor, ForeignEvents.immigrants, ForeignEvents.tourism_factor)";

    /// <summary>What AC-2's print gives in each phase, once W1 has applied it.</summary>
    public const string Normal = "WorldEconomy.NORMAL WorldEconomy.NORMAL 100 5 100";
    public const string Boom = "WorldEconomy.BOOM WorldEconomy.BOOM 130 4 130";
    public const string Recession = "WorldEconomy.RECESSION WorldEconomy.RECESSION 70 7 70";

    /// <summary>Table D, written here from the spec so the tests do not read the values under test.</summary>
    public const int WorldEconomySwing = 30;
    public const int WorldEconomyMonths = 12;
    public const int WorldEconomyBoomChance = 25;
    public const int WorldEconomyRecessionChance = 25;

    /// <summary>A value read through the contract, or the exception a stub throws, so a mismatch is listed rather than thrown.</summary>
    public static string Safe<T>(Func<T> read) => Quake.Safe(read);

    /// <summary>What a script reads: CityModules.ReadText(city, "ForeignEvents", name), or the exception.</summary>
    public static string Reads(CityState city, string name) => Safe(() => CityModules.ReadText(city, "ForeignEvents", name));

    /// <summary>AC-2's print, as the five values a script reads, in AC-1's order.</summary>
    public static string Printed(CityState city) => string.Join(" ", Variables.Select(name => Reads(city, name)));

    /// <summary>The phase and the forecast as a script reads them: "WorldEconomy.NORMAL WorldEconomy.BOOM".</summary>
    public static string PhaseAndForecast(CityState city) => $"{Reads(city, "world_economy")} {Reads(city, "forecast")}";

    /// <summary>"Schedule P": CitySimulation.ScheduleWorldEconomy(city, P) before the Step.</summary>
    public static CityState Schedule(CityState city, WorldEconomy phase)
    {
        CitySimulation.ScheduleWorldEconomy(city, phase);
        return city;
    }

    /// <summary>One Step with <paramref name="draws"/>, or a source answering every draw with its upper limit.</summary>
    public static CityState Step(CityState city, Draws? draws = null)
    {
        new CitySimulation(draws ?? new Draws()).Step(city);
        return city;
    }

    /// <summary>The five foreign prices on Economy, in table B1's order: import, export, basic, intermediate, high-tech.</summary>
    public static string Prices(CityState city)
    {
        var economy = city.Economy;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{economy.UtilityImportPrice} {economy.UtilityExportPrice} {economy.BasicExportPrice} {economy.IntermediateExportPrice} {economy.HighTechExportPrice}");
    }
}

/// <summary>Spec 051 AC-1, AC-2, AC-5 (the host's checks), AC-16, AC-17, AC-21, B5 and the Contract.</summary>
public class ForeignEventsModuleTests
{
    private static ModuleInfo? Module() => CityModules.All.SingleOrDefault(module => module.Name == "ForeignEvents");

    // ---- AC-1 ----

    [Fact]
    public void AC1_CityModules_All_lists_the_modules_as_before_in_the_same_order_then_ForeignEvents()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    /// <summary>Changed by spec 058 (A1): the five variables of spec 051, in order, then energy_crisis and energy_crisis_forecast.</summary>
    [Fact]
    public void AC1_ForeignEvents_has_the_five_variables_in_order_then_the_two_of_spec_058()
    {
        var events = Module();
        Assert.True(events is not null, "CityModules.All has no module ForeignEvents.");

        Assert.Equal(World.AllVariables, events.Variables.ToArray());
    }

    [Fact]
    public void AC1_ForeignEvents_has_no_methods()
    {
        var events = Module();
        Assert.True(events is not null, "CityModules.All has no module ForeignEvents.");

        Assert.Empty(events.Methods);
    }

    /// <summary>A1, spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_A1_NameNewFile_refuses_ForeignEvents_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("foreignevents", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"foreignevents\") accepted the name of the built-in module ForeignEvents.");
        Assert.Contains("ForeignEvents", result.Problem ?? "", StringComparison.Ordinal);
    }

    /// <summary>A2: WorldEconomy is a built-in enum, so its name is reserved for files too (spec 020).</summary>
    [Fact]
    public void AC1_A2_NameNewFile_refuses_WorldEconomy_as_an_enum_name()
    {
        var result = ProjectFiles.NameNewFile("worldeconomy", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"worldeconomy\") accepted the name of the built-in enum WorldEconomy.");
        Assert.Contains("WorldEconomy", result.Problem ?? "", StringComparison.Ordinal);
    }

    /// <summary>Contract: StepCount is hidden from scripts.</summary>
    [Theory]
    [InlineData("step_count")]
    [InlineData("phase")]
    public void AC1_hidden_values_are_not_script_variables(string name)
    {
        var events = Module();
        Assert.True(events is not null, "CityModules.All has no module ForeignEvents.");

        Assert.DoesNotContain(name, events.Variables);
        World.Run(new CityState(), $"hidden {name}", $"print(ForeignEvents.{name})")
            .ShouldFail(ScriptErrorKind.Runtime, line: World.Line(1), messageContains: [name]);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_on_a_new_city_the_print_gives_NORMAL_NORMAL_100_5_100()
        => World.Run(new CityState(), "AC-2 print", World.PrintAll).ShouldSucceedPrinting(World.Normal);

    [Fact]
    public void AC2_A2_a_phase_equals_only_itself()
        => World.Run(new CityState(), "AC-2 equality",
                "print(ForeignEvents.world_economy == WorldEconomy.NORMAL, WorldEconomy.BOOM == WorldEconomy.RECESSION)")
            .ShouldSucceedPrinting("true false");

    [Fact]
    public void AC2_A2_each_value_prints_as_WorldEconomy_dot_its_name_and_equals_itself()
        => World.Run(new CityState(), "A2 values",
                "print(WorldEconomy.BOOM, WorldEconomy.NORMAL, WorldEconomy.RECESSION)",
                "print(WorldEconomy.BOOM == WorldEconomy.BOOM, WorldEconomy.NORMAL == WorldEconomy.BOOM, ForeignEvents.forecast != WorldEconomy.RECESSION)")
            .ShouldSucceedPrinting("WorldEconomy.BOOM WorldEconomy.NORMAL WorldEconomy.RECESSION", "true false true");

    [Theory]
    [InlineData("ForeignEvents.price_factor = 1", "price_factor")]
    [InlineData("ForeignEvents.world_economy = WorldEconomy.BOOM", "world_economy")]
    [InlineData("ForeignEvents.forecast = WorldEconomy.RECESSION", "forecast")]
    [InlineData("ForeignEvents.immigrants = 9", "immigrants")]
    [InlineData("ForeignEvents.tourism_factor = 50", "tourism_factor")]
    public void AC2_A3_assigning_a_variable_is_a_runtime_error_naming_it_and_read_only(string line, string name)
    {
        var city = new CityState();
        var outcome = World.Run(city, $"AC-2 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: World.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(World.Normal, World.Printed(city));
    }

    [Fact]
    public void AC2_without_import_ForeignEvents_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "051 AC-2 Housing");
        var events = Script.Run(Script.Listing("print(ForeignEvents.price_factor)"), City.Options(City.Make()), "051 AC-2 ForeignEvents");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(events.Result?.Success ?? true, "ForeignEvents without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = events.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(
            expected.Message.Replace("Housing.building_count", "ForeignEvents.price_factor", StringComparison.Ordinal).Replace("Housing", "ForeignEvents", StringComparison.Ordinal),
            actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC2_with_import_ForeignEvents_the_module_is_read()
        => Script.Run(Script.Listing("import ForeignEvents", "print(ForeignEvents.price_factor)"), City.Options(City.Make()), "051 AC-2 with import")
            .ShouldSucceedPrinting("100");

    [Fact]
    public void AC2_A2_WorldEconomy_needs_no_import()
        => Script.Run(Script.Listing("print(WorldEconomy.BOOM)", "var p = WorldEconomy.RECESSION", "print(p == WorldEconomy.RECESSION)"),
                City.Options(City.Make()), "051 AC-2 WorldEconomy without import")
            .ShouldSucceedPrinting("WorldEconomy.BOOM", "true");

    [Fact]
    public void AC2_A2_an_unknown_member_of_WorldEconomy_is_an_error()
    {
        var outcome = Script.Run(Script.Listing("print(WorldEconomy.CRASH)"), City.Options(City.Make()), "051 A2 unknown member");

        Assert.False(outcome.Result?.Success ?? true, "print(WorldEconomy.CRASH) succeeded.");
        Assert.Contains("CRASH", outcome.Result!.Error!.Message, StringComparison.Ordinal);
    }

    /// <summary>A3: the variables read the state the month step (or the host) left, as print shows it.</summary>
    [Fact]
    public void AC2_A3_the_variables_read_the_state()
    {
        var city = City.Make(c =>
        {
            c.ForeignEvents.Phase = WorldEconomy.Recession;
            c.ForeignEvents.Forecast = WorldEconomy.Boom;
            c.ForeignEvents.PriceFactor = 70;
            c.ForeignEvents.Immigrants = 7;
            c.ForeignEvents.TourismFactor = 70;
        });

        World.Run(city, "A3 read", World.PrintAll).ShouldSucceedPrinting("WorldEconomy.RECESSION WorldEconomy.BOOM 70 7 70");
    }

    /// <summary>A1: "The world economy changes and acts whether or not the code imports the module" - the module only reads.</summary>
    [Fact]
    public void AC2_A1_reading_every_variable_changes_nothing_in_the_city()
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
        });
        CitySimulation.ScheduleWorldEconomy(city, WorldEconomy.Boom);
        var before = City.Snapshot(city);

        World.Run(city, "A1 reads", World.PrintAll).ShouldSucceedPrinting("WorldEconomy.NORMAL WorldEconomy.BOOM 100 5 100");

        Assert.Empty(City.AfterwardsProblems(before, city));
    }

    // ---- AC-5 (the host's checks) and B5 ----

    [Theory]
    [InlineData(7)]
    [InlineData(3)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void AC5_B5_ScheduleWorldEconomy_with_a_value_that_is_not_a_phase_throws_and_leaves_the_forecast_NORMAL(int value)
    {
        var city = new CityState();

        Assert.Throws<ArgumentOutOfRangeException>(() => CitySimulation.ScheduleWorldEconomy(city, (WorldEconomy)value));

        Assert.Equal("WorldEconomy.NORMAL WorldEconomy.NORMAL", World.PhaseAndForecast(city));
    }

    [Fact]
    public void AC5_B5_a_refused_value_leaves_an_earlier_schedule_as_it_was()
    {
        var city = new CityState();
        CitySimulation.ScheduleWorldEconomy(city, WorldEconomy.Boom);

        Assert.Throws<ArgumentOutOfRangeException>(() => CitySimulation.ScheduleWorldEconomy(city, (WorldEconomy)7));

        Assert.Equal("WorldEconomy.NORMAL WorldEconomy.BOOM", World.PhaseAndForecast(city));
    }

    [Fact]
    public void AC5_B5_ScheduleWorldEconomy_with_a_null_city_throws_ArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => CitySimulation.ScheduleWorldEconomy(null!, WorldEconomy.Boom));

    /// <summary>B5: it "sets forecast to that phase, so W1 applies it at the next month step": nothing else changes now.</summary>
    [Theory]
    [InlineData(WorldEconomy.Boom, "WorldEconomy.BOOM")]
    [InlineData(WorldEconomy.Normal, "WorldEconomy.NORMAL")]
    [InlineData(WorldEconomy.Recession, "WorldEconomy.RECESSION")]
    public void AC5_B5_ScheduleWorldEconomy_sets_only_the_forecast(WorldEconomy phase, string shown)
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
        });
        var before = City.Snapshot(city);

        CitySimulation.ScheduleWorldEconomy(city, phase);

        Assert.Equal($"WorldEconomy.NORMAL {shown} 100 5 100", World.Printed(city));
        Assert.Empty(City.AfterwardsProblems(before, city));
    }

    // ---- AC-16 ----

    /// <summary>Table C5's module and variable rows (the enum rows are checked through BuiltinEnums.Describe below).</summary>
    [Fact]
    public void AC16_CityModules_Describe_returns_exactly_the_texts_of_table_C5()
    {
        var rows = DescriptionsTests.TableD.Where(row => row.Module == "ForeignEvents").ToArray();
        Assert.Equal(8, rows.Length); // changed by spec 058 (A5): energy_crisis and energy_crisis_forecast

        var problems = new List<string>();
        foreach (var (module, member, text) in rows)
        {
            var actual = World.Safe(() => member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member));
            if (actual != text)
            {
                problems.Add($"Describe(\"ForeignEvents\"{(member == "" ? "" : $", \"{member}\"")}): expected \"{text}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    public static TheoryData<string, string> EnumRows() => new()
    {
        { "", "The three states of the world economy." },
        { "BOOM", "Other countries are doing well: prices abroad are 30 % higher, more tourists come and fewer people move in." },
        { "NORMAL", "The usual prices, newcomers and tourists." },
        { "RECESSION", "Other countries are doing badly: prices abroad are 30 % lower, fewer tourists come and more people move in." },
    };

    [Theory]
    [MemberData(nameof(EnumRows))]
    public void AC16_BuiltinEnums_Describe_WorldEconomy_returns_exactly_the_text_of_table_C5(string member, string text)
        => Assert.Equal(text, World.Safe(() => member == "" ? BuiltinEnums.Describe("WorldEconomy") : BuiltinEnums.Describe("WorldEconomy", member)));

    /// <summary>AC-16 "as plain text"; C5: each is at most 120 characters on one line.</summary>
    [Fact]
    public void AC16_every_text_of_C5_is_plain_and_at_most_120_characters()
    {
        var texts = DescriptionsTests.TableD
            .Where(row => row.Module == "ForeignEvents")
            .Select(row => (What: $"{row.Module}.{row.Member}", Text: World.Safe(() => row.Member == "" ? CityModules.Describe(row.Module) : CityModules.Describe(row.Module, row.Member))))
            .Concat(new[] { "", "BOOM", "NORMAL", "RECESSION" }.Select(member => (What: $"WorldEconomy.{member}",
                Text: World.Safe(() => member == "" ? BuiltinEnums.Describe("WorldEconomy") : BuiltinEnums.Describe("WorldEconomy", member)))))
            .ToArray();
        Assert.Equal(12, texts.Length); // changed by spec 058 (A5): two more variable rows

        var problems = texts
            .Where(t => t.Text.Length > 120 || t.Text.Contains('\n') || t.Text.Contains('`') || t.Text.Contains('*') || t.Text.StartsWith('<'))
            .Select(t => $"{t.What}: \"{t.Text}\" ({t.Text.Length} characters)")
            .ToArray();
        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    /// <summary>Contract: WorldEconomy is last in BuiltinEnums.All, after IndustryTier, with BOOM, NORMAL, RECESSION.</summary>
    [Fact]
    public void AC16_A2_WorldEconomy_is_last_in_BuiltinEnums_All_with_BOOM_NORMAL_RECESSION()
    {
        var all = BuiltinEnums.All;

        Assert.Equal(
            ["TaxType", "ServiceType", "ZoneType", "SurplusMode", "EducationLevel", "TransportMode", "LeisureType", "IndustryTier", "WorldEconomy"],
            all.Select(info => info.Name).ToArray());
        Assert.Equal(["BOOM", "NORMAL", "RECESSION"], all[^1].Members.ToArray());
    }

    // ---- AC-17 ----

    public static TheoryData<string, double> TableD() => new()
    {
        { "WorldEconomySwing", World.WorldEconomySwing },
        { "WorldEconomyMonths", World.WorldEconomyMonths },
        { "WorldEconomyBoomChance", World.WorldEconomyBoomChance },
        { "WorldEconomyRecessionChance", World.WorldEconomyRecessionChance },
    };

    [Theory]
    [MemberData(nameof(TableD))]
    public void AC17_Tuning_has_the_constant_of_table_D_with_its_value(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 051 table D: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 051 table D gives {value}.");
    }

    /// <summary>Table D: "Existing constants used ... their values do not change."</summary>
    [Theory]
    [InlineData("Settlers", 5)]
    [InlineData("UtilityImportPrice", 15)]
    [InlineData("UtilityExportPrice", 5)]
    [InlineData("ExportPrice", 50)]
    [InlineData("IntermediateExportPrice", 120)]
    [InlineData("HighTechExportPrice", 300)]
    public void AC17_the_existing_constants_used_keep_their_values(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name}.");
        Assert.Equal(value, Convert.ToDouble(field!.GetRawConstantValue(), CultureInfo.InvariantCulture));
    }

    // ---- AC-21 ----

    /// <summary>
    /// AC-21: "No value of table D is written in game/Scripting/Simulation/CitySimulation.cs ...; it is read through Tuning."
    /// The values of table D (30, 12, 25) and the numbers that follow from them in this spec (70, 130, the immigrants 4 and 7,
    /// the draw's 50, and the prices of table B1) are not written as literals in the step's code. Comment lines and comments at
    /// the end of a line are left out. 100 (a percentage, and the draw's upper limit) and 1 are plain arithmetic.
    /// </summary>
    [Fact]
    public void AC21_CitySimulation_writes_no_value_of_table_D_itself()
    {
        var literal = new Regex(@"(?<![\w.])(12|25|30|70|130|4|7|50|19\.5|6\.5|10\.5|3\.5|65|156|390|35|84|210)(\.0+)?[dDmMfF]?(?![\w.])");

        var found = CodeLines("Scripting/Simulation/CitySimulation.cs").Where(line => literal.IsMatch(line.Code)).ToArray();

        Assert.True(found.Length == 0,
            "CitySimulation writes values of spec 051 table D (or numbers worked out from them) itself instead of through Tuning:\n"
            + string.Join("\n", found.Select(line => $"  line {line.Number}: {line.Code.Trim()}")));
    }

    /// <summary>
    /// AC-21, the Godot side (UI, Entities, Stages): the game's code there never reads a constant of table D nor works out the
    /// world economy itself; it sets no value of ForeignEventsState (only CitySimulation does, at W1 and W2, or the host's
    /// ScheduleWorldEconomy). Literal numbers such as 12 or 25 are everywhere in layout code, so the Godot side is guarded by
    /// names, not numbers; the rest is the reviewer's.
    /// </summary>
    [Fact]
    public void AC21_the_Godot_side_neither_reads_table_D_nor_sets_the_world_economy()
    {
        var pattern = new Regex(@"\bWorldEconomy(Swing|Months|BoomChance|RecessionChance)\b|\.\s*(PriceFactor|TourismFactor|Immigrants|Phase|Forecast|StepCount)\s*=(?!=)");
        var files = new[] { "UI", "Entities", "Stages" }.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase));

        var found = files.SelectMany(file => CodeLines(file).Where(line => pattern.IsMatch(line.Code)).Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}")).ToArray();

        Assert.True(found.Length == 0, "The Godot side works the world economy out itself:\n" + string.Join("\n", found));
    }

    /// <summary>The lines of a file under game/ that are code: comment lines left out, a comment at the end of a line cut off.</summary>
    private static IEnumerable<(int Number, string Code)> CodeLines(string relative)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(relative));
        for (var index = 0; index < lines.Length; index++)
        {
            var text = lines[index].TrimStart();
            if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
                || text.StartsWith('#'))
            {
                continue;
            }

            var code = lines[index];
            var comment = code.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0)
            {
                code = code[..comment];
            }

            yield return (index + 1, code);
        }
    }

    // ---- Contract ----

    [Fact]
    public void Contract_a_new_CityState_starts_NORMAL_with_factors_100_immigrants_5_and_step_count_0()
    {
        var events = new CityState().ForeignEvents;

        Assert.NotNull(events);
        Assert.Equal(
            "Normal Normal 100 5 100 0",
            string.Create(CultureInfo.InvariantCulture, $"{events.Phase} {events.Forecast} {events.PriceFactor} {events.Immigrants} {events.TourismFactor} {events.StepCount}"));
    }

    [Theory]
    [InlineData("Phase", typeof(WorldEconomy))]
    [InlineData("Forecast", typeof(WorldEconomy))]
    [InlineData("PriceFactor", typeof(double))]
    [InlineData("Immigrants", typeof(int))]
    [InlineData("TourismFactor", typeof(double))]
    [InlineData("StepCount", typeof(int))]
    public void Contract_ForeignEventsState_has_the_member_with_its_type_and_a_setter(string name, Type type)
    {
        var property = typeof(ForeignEventsState).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, $"ForeignEventsState has no public property {name}.");
        Assert.Equal(type, property!.PropertyType);
        Assert.True(property.CanWrite && property.SetMethod!.IsPublic, $"ForeignEventsState.{name} has no public setter (Contract: plain get/set).");
    }

    /// <summary>Contract: "Plain get/set properties that never throw" (spec 042's snapshot reads every public property).</summary>
    [Fact]
    public void Contract_every_property_of_ForeignEventsState_reads_and_writes_without_throwing()
    {
        var events = new ForeignEventsState
        {
            Phase = WorldEconomy.Boom,
            Forecast = WorldEconomy.Recession,
            PriceFactor = 130,
            Immigrants = 4,
            TourismFactor = 130,
            StepCount = 11,
        };

        Assert.Equal("Boom Recession 130 4 130 11",
            string.Create(CultureInfo.InvariantCulture, $"{events.Phase} {events.Forecast} {events.PriceFactor} {events.Immigrants} {events.TourismFactor} {events.StepCount}"));
    }

    [Fact]
    public void Contract_the_C_sharp_enum_keeps_Boom_0_Normal_1_Recession_2()
    {
        Assert.Equal("ProjectH.Scripting.API", typeof(WorldEconomy).Namespace);
        Assert.Equal(["Boom", "Normal", "Recession"], Enum.GetNames<WorldEconomy>());
        Assert.Equal([0, 1, 2], Enum.GetValues<WorldEconomy>().Select(value => (int)value).ToArray());
    }

    [Fact]
    public void Contract_CityState_has_ForeignEvents()
        => Assert.Equal(typeof(ForeignEventsState), typeof(CityState).GetProperty("ForeignEvents")?.PropertyType);

    [Fact]
    public void Contract_ScheduleWorldEconomy_is_a_public_static_method_of_CitySimulation_taking_a_city_and_a_phase()
    {
        var method = typeof(CitySimulation).GetMethod("ScheduleWorldEconomy", BindingFlags.Public | BindingFlags.Static, [typeof(CityState), typeof(WorldEconomy)]);

        Assert.True(method is not null, "CitySimulation has no public static ScheduleWorldEconomy(CityState, WorldEconomy).");
        Assert.Equal(typeof(void), method!.ReturnType);
    }

    /// <summary>Contract: CityModules.ReadText(city, "ForeignEvents", name) reads the phases as print writes them.</summary>
    [Fact]
    public void Contract_ReadText_gives_the_phase_as_print_writes_it()
    {
        var city = new CityState();
        city.ForeignEvents.Phase = WorldEconomy.Boom;
        city.ForeignEvents.Forecast = WorldEconomy.Recession;

        Assert.Equal("WorldEconomy.BOOM WorldEconomy.RECESSION", World.PhaseAndForecast(city));
    }
}
