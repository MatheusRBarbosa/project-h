using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Game;
using ProjectH.Scripting.Tests.NaturalEvents;

namespace ProjectH.Scripting.Tests.InternalEvents;

// Spec 052 - Internal events: a rare economic crisis slows shops, workshops and offices, and a rare outbreak makes more people
// ill, both forecast one month ahead and fading (with the D-123 amendment: an outbreak keeps tourists away, and a third
// internal event, the festival, draws more). The Scripting criteria of "Module" (AC-1, AC-2), the festival's values (AC-22),
// the host's schedule methods (B5, Contract), the descriptions (AC-19, AC-27), the constants (AC-20, AC-27), AC-29 and the
// Contract are here. The month step (AC-3 to AC-13, AC-21, AC-23 to AC-26, AC-28 and the edges of section B) is in
// InternalEventsMonthStepTests.cs, code assistance (AC-17) in CodeAssistance/InternalEventsCodeAssistTests.cs and the game
// (AC-15, AC-16, AC-18, AC-30, C4) in Game/InternalEventsGameTests.cs. AC-14 ("with every I2 draw answered 100 nothing
// changes") is the whole suite of earlier specs, restated as the note for the qa-agent says (listed below).
//
// As the spec says: "Script examples start with import InternalEvents (and the other modules they use) and run on a new
// CityState() unless said otherwise." Message parts are compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (a twentieth module, InternalEvents; I2 draws three times from 1 to 100 after W2 at
// the end of every Step with chance events on; the capacity descriptions of Commercial, Industry and Offices name the
// crisis):
// - spec 006/007: ModuleDescriptionTests (M1 gains InternalEvents; 170 variables, still the same methods);
// - spec 009: DescriptionsTests.TableD (the C5 rows, and the three capacity rows), Assist.ModuleNames, SuggestionsTests' module
//   sets, and the import-line sets of every module's code-assist tests and of EnumCodeAssistTests;
// - spec 016/044 descriptions: EconomyVariablesTests (Commercial and Industry capacity), Spec044DescriptionsTests (table C),
//   OfficesDescriptionTests (G5, Offices capacity);
// - the module lists of AdministrationModuleAndEnumTests, UtilitiesModuleAndEnumTests, TelecomModuleTests,
//   OfficesModuleTests, SecurityModuleTests, EmergencyModuleTests, EducationModuleTests, TransportModuleTests,
//   LeisureModuleTests, EnvironmentModuleTests, TourismModuleTests, NaturalEventsModuleTests, ForeignEventsModuleTests and
//   StreetsTests.AC15;
// - the draws of a Step (three more (1, 100) draws, last): HealthQueueTests (spec 018: the scripted source lists them,
//   answered 100), EnvironmentMonthStepTests (spec 047 AC-10, AC-11: the draw counts), EmergencyClockTimeTests.A4 (spec 042),
//   NaturalEventsMonthStepTests (spec 049 AC-3, AC-4, AC-8, AC-12, AC-14, AC-14b, AC-27: the draw lists) and
//   ForeignEventsMonthStepTests (spec 051 AC-3, AC-20, B6: the draw lists and counts);
// - the Godot checks listed in Game/InternalEventsGameTests.cs.

/// <summary>Helpers shared by the spec 052 tests.</summary>
internal static class Inside
{
    /// <summary>"Script examples start with import InternalEvents".</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import InternalEvents", .. lines]), Tests.City.Options(city), $"052 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the import.</summary>
    public static int Line(int n) => n + 1;

    /// <summary>The variables of AC-1, in order (the last two from the D-123 amendment).</summary>
    public static readonly string[] Variables =
        ["economic_crisis", "crisis_forecast", "production_cut", "outbreak", "outbreak_forecast", "extra_sickness", "festival", "festival_forecast"];

    /// <summary>"The print" of the acceptance criteria: its six variables.</summary>
    public static readonly string[] PrintVariables =
        ["economic_crisis", "crisis_forecast", "production_cut", "outbreak", "outbreak_forecast", "extra_sickness"];

    /// <summary>"The print": print(InternalEvents.economic_crisis, ..., InternalEvents.extra_sickness).</summary>
    public const string PrintAll =
        "print(InternalEvents.economic_crisis, InternalEvents.crisis_forecast, InternalEvents.production_cut, InternalEvents.outbreak, InternalEvents.outbreak_forecast, InternalEvents.extra_sickness)";

    /// <summary>AC-22's print.</summary>
    public const string PrintFestival = "print(InternalEvents.festival, InternalEvents.festival_forecast)";

    /// <summary>What the print gives with no event and no forecast.</summary>
    public const string Calm = "false false 0 false false 0";

    /// <summary>Table D and the D-123 amendment's constants, written here from the spec so the tests do not read the values under test.</summary>
    public const int CrisisChance = 2;
    public const int CrisisCut = 30;
    public const int CrisisMonths = 6;
    public const int OutbreakChance = 3;
    public const int OutbreakSickness = 5;
    public const int OutbreakMonths = 3;
    public const int OutbreakTourismCut = 30;
    public const int FestivalChance = 3;
    public const int FestivalTourismBonus = 50;

    /// <summary>A value read through the contract, or the exception a stub throws, so a mismatch is listed rather than thrown.</summary>
    public static string Safe<T>(Func<T> read) => Quake.Safe(read);

    /// <summary>What a script reads: CityModules.ReadText(city, "InternalEvents", name), or the exception.</summary>
    public static string Reads(CityState city, string name) => Safe(() => CityModules.ReadText(city, "InternalEvents", name));

    /// <summary>The print, as the six values a script reads.</summary>
    public static string Printed(CityState city) => string.Join(" ", PrintVariables.Select(name => Reads(city, name)));

    /// <summary>AC-22's print, as the two values a script reads.</summary>
    public static string FestivalPrinted(CityState city) => $"{Reads(city, "festival")} {Reads(city, "festival_forecast")}";

    /// <summary>"Crisis": CitySimulation.ScheduleCrisis(city) before the Step.</summary>
    public static CityState Crisis(CityState city)
    {
        CitySimulation.ScheduleCrisis(city);
        return city;
    }

    /// <summary>"Outbreak": CitySimulation.ScheduleOutbreak(city) before the Step.</summary>
    public static CityState Outbreak(CityState city)
    {
        CitySimulation.ScheduleOutbreak(city);
        return city;
    }

    /// <summary>"Festival": CitySimulation.ScheduleFestival(city) before the Step.</summary>
    public static CityState Festival(CityState city)
    {
        CitySimulation.ScheduleFestival(city);
        return city;
    }

    /// <summary>One Step with <paramref name="draws"/>, or a source answering every draw with its upper limit.</summary>
    public static CityState Step(CityState city, Draws? draws = null)
    {
        new CitySimulation(draws ?? new Draws()).Step(city);
        return city;
    }

    /// <summary>The state through the contract, in AC-1's order, as print writes it.</summary>
    public static string State(CityState city)
    {
        var events = city.InternalEvents;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{Bool(events.EconomicCrisis)} {Bool(events.CrisisForecast)} {events.ProductionCut} {Bool(events.Outbreak)} {Bool(events.OutbreakForecast)} {events.ExtraSickness} {Bool(events.Festival)} {Bool(events.FestivalForecast)}");
    }

    private static string Bool(bool value) => value ? "true" : "false";
}

/// <summary>Spec 052 AC-1, AC-2, AC-19, AC-20, AC-22, AC-27, AC-29, B5 and the Contract.</summary>
public class InternalEventsModuleTests
{
    private static ModuleInfo? Module() => CityModules.All.SingleOrDefault(module => module.Name == "InternalEvents");

    // ---- AC-1 ----

    [Fact]
    public void AC1_CityModules_All_lists_the_modules_as_before_in_the_same_order_then_InternalEvents()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"],
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_InternalEvents_has_the_eight_variables_in_order()
    {
        var events = Module();
        Assert.True(events is not null, "CityModules.All has no module InternalEvents.");

        Assert.Equal(Inside.Variables, events.Variables.ToArray());
    }

    [Fact]
    public void AC1_InternalEvents_has_no_methods()
    {
        var events = Module();
        Assert.True(events is not null, "CityModules.All has no module InternalEvents.");

        Assert.Empty(events.Methods);
    }

    /// <summary>A1, spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_A1_NameNewFile_refuses_InternalEvents_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("internalevents", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"internalevents\") accepted the name of the built-in module InternalEvents.");
        Assert.Contains("InternalEvents", result.Problem ?? "", StringComparison.Ordinal);
    }

    /// <summary>Contract: CrisisMonthsLeft, OutbreakMonthsLeft and OutbreakTourismCut are hidden from scripts.</summary>
    [Theory]
    [InlineData("crisis_months_left")]
    [InlineData("outbreak_months_left")]
    [InlineData("outbreak_tourism_cut")]
    [InlineData("months_left")]
    public void AC1_hidden_values_are_not_script_variables(string name)
    {
        var events = Module();
        Assert.True(events is not null, "CityModules.All has no module InternalEvents.");

        Assert.DoesNotContain(name, events.Variables);
        Inside.Run(new CityState(), $"hidden {name}", $"print(InternalEvents.{name})")
            .ShouldFail(ScriptErrorKind.Runtime, line: Inside.Line(1), messageContains: [name]);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_on_a_new_city_the_print_gives_false_false_0_false_false_0()
        => Inside.Run(new CityState(), "AC-2 print", Inside.PrintAll).ShouldSucceedPrinting(Inside.Calm);

    [Theory]
    [InlineData("InternalEvents.production_cut = 1", "production_cut")]
    [InlineData("InternalEvents.economic_crisis = true", "economic_crisis")]
    [InlineData("InternalEvents.crisis_forecast = true", "crisis_forecast")]
    [InlineData("InternalEvents.outbreak = true", "outbreak")]
    [InlineData("InternalEvents.outbreak_forecast = true", "outbreak_forecast")]
    [InlineData("InternalEvents.extra_sickness = 5", "extra_sickness")]
    [InlineData("InternalEvents.festival = true", "festival")]
    [InlineData("InternalEvents.festival_forecast = true", "festival_forecast")]
    public void AC2_AC22_A2_assigning_a_variable_is_a_runtime_error_naming_it_and_read_only(string line, string name)
    {
        var city = new CityState();
        var outcome = Inside.Run(city, $"AC-2 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: Inside.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("false false 0 false false 0 false false", Inside.State(city));
    }

    [Fact]
    public void AC2_without_import_InternalEvents_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "052 AC-2 Housing");
        var events = Script.Run(Script.Listing("print(InternalEvents.production_cut)"), City.Options(City.Make()), "052 AC-2 InternalEvents");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(events.Result?.Success ?? true, "InternalEvents without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = events.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(
            expected.Message.Replace("Housing.building_count", "InternalEvents.production_cut", StringComparison.Ordinal).Replace("Housing", "InternalEvents", StringComparison.Ordinal),
            actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC2_with_import_InternalEvents_the_module_is_read()
        => Script.Run(Script.Listing("import InternalEvents", "print(InternalEvents.production_cut)"), City.Options(City.Make()), "052 AC-2 with import")
            .ShouldSucceedPrinting("0");

    /// <summary>A2: the variables read the state the month step (or the host) left, as print shows it; extra_sickness is not rounded (principle 6).</summary>
    [Fact]
    public void AC2_A2_the_variables_read_the_state()
    {
        var city = City.Make(c =>
        {
            c.InternalEvents.EconomicCrisis = true;
            c.InternalEvents.CrisisForecast = false;
            c.InternalEvents.ProductionCut = 25;
            c.InternalEvents.Outbreak = true;
            c.InternalEvents.OutbreakForecast = true;
            c.InternalEvents.ExtraSickness = 10.0 / 3;
            c.InternalEvents.Festival = true;
            c.InternalEvents.FestivalForecast = false;
        });

        Inside.Run(city, "A2 read", Inside.PrintAll, Inside.PrintFestival)
            .ShouldSucceedPrinting("true false 25 true true 3.3333333333333335", "true false");
    }

    /// <summary>A1: "Both events happen and act whether or not the code imports the module" - the module only reads.</summary>
    [Fact]
    public void AC2_A1_reading_every_variable_changes_nothing_in_the_city()
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
        });
        CitySimulation.ScheduleCrisis(city);
        var before = City.Snapshot(city);

        Inside.Run(city, "A1 reads", Inside.PrintAll, Inside.PrintFestival).ShouldSucceedPrinting("false true 0 false false 0", "false false");

        Assert.Empty(City.AfterwardsProblems(before, city));
        Assert.Equal("false true 0 false false 0 false false", Inside.State(city));
    }

    // ---- AC-22 ----

    [Fact]
    public void AC22_on_a_new_city_festival_and_festival_forecast_print_false_false()
        => Inside.Run(new CityState(), "AC-22 print", Inside.PrintFestival).ShouldSucceedPrinting("false false");

    // ---- B5: the host ----

    public static TheoryData<string> ScheduleMethods() => new() { "ScheduleCrisis", "ScheduleOutbreak", "ScheduleFestival" };

    [Theory]
    [MemberData(nameof(ScheduleMethods))]
    public void B5_Contract_the_schedule_method_is_a_public_static_void_method_of_CitySimulation_taking_a_city(string name)
    {
        var method = typeof(CitySimulation).GetMethod(name, BindingFlags.Public | BindingFlags.Static, [typeof(CityState)]);

        Assert.True(method is not null, $"CitySimulation has no public static {name}(CityState).");
        Assert.Equal(typeof(void), method!.ReturnType);
    }

    [Fact]
    public void B5_ScheduleCrisis_with_a_null_city_throws_ArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => CitySimulation.ScheduleCrisis(null!));

    [Fact]
    public void B5_ScheduleOutbreak_with_a_null_city_throws_ArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => CitySimulation.ScheduleOutbreak(null!));

    [Fact]
    public void B5_ScheduleFestival_with_a_null_city_throws_ArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => CitySimulation.ScheduleFestival(null!));

    /// <summary>B5: each "sets crisis_forecast, outbreak_forecast or festival_forecast to true": nothing else changes now.</summary>
    [Theory]
    [InlineData("ScheduleCrisis", "false true 0 false false 0 false false")]
    [InlineData("ScheduleOutbreak", "false false 0 false true 0 false false")]
    [InlineData("ScheduleFestival", "false false 0 false false 0 false true")]
    public void B5_each_schedule_method_sets_only_its_forecast(string name, string expected)
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
        });
        var before = City.Snapshot(city);

        Schedule(name, city);

        Assert.Equal(expected, Inside.State(city));
        Assert.Equal(0, city.InternalEvents.CrisisMonthsLeft);
        Assert.Equal(0, city.InternalEvents.OutbreakMonthsLeft);
        Assert.Empty(City.AfterwardsProblems(before, city));
    }

    /// <summary>B5: "Calling one twice before a Step is the same as calling it once."</summary>
    [Theory]
    [MemberData(nameof(ScheduleMethods))]
    public void B5_calling_a_schedule_method_twice_is_the_same_as_once(string name)
    {
        var once = new CityState();
        var twice = new CityState();

        Schedule(name, once);
        Schedule(name, twice);
        Schedule(name, twice);
        Assert.Equal(Inside.State(once), Inside.State(twice));

        Inside.Step(once);
        Inside.Step(twice);
        Assert.Equal(Inside.State(once), Inside.State(twice));
        Assert.Equal($"{once.InternalEvents.CrisisMonthsLeft} {once.InternalEvents.OutbreakMonthsLeft}", $"{twice.InternalEvents.CrisisMonthsLeft} {twice.InternalEvents.OutbreakMonthsLeft}");
    }

    /// <summary>Contract: "they work whether chance events are on or off".</summary>
    [Theory]
    [InlineData("ScheduleCrisis", "false true 0 false false 0 false false")]
    [InlineData("ScheduleOutbreak", "false false 0 false true 0 false false")]
    [InlineData("ScheduleFestival", "false false 0 false false 0 false true")]
    public void B5_the_schedule_methods_work_with_chance_events_off(string name, string expected)
    {
        var city = City.Make(c => c.ChanceEventsOn = false);

        Schedule(name, city);

        Assert.Equal(expected, Inside.State(city));
    }

    private static void Schedule(string name, CityState city)
    {
        switch (name)
        {
            case "ScheduleCrisis":
                CitySimulation.ScheduleCrisis(city);
                break;
            case "ScheduleOutbreak":
                CitySimulation.ScheduleOutbreak(city);
                break;
            default:
                CitySimulation.ScheduleFestival(city);
                break;
        }
    }

    // ---- AC-19, AC-27 ----

    /// <summary>AC-19, AC-27: the module and variable rows of table C5 (the capacity rows are checked in DescriptionsTests.TableD).</summary>
    [Fact]
    public void AC19_AC27_CityModules_Describe_returns_exactly_the_texts_of_table_C5()
    {
        var rows = DescriptionsTests.TableD.Where(row => row.Module == "InternalEvents").ToArray();
        Assert.Equal(9, rows.Length);

        var problems = new List<string>();
        foreach (var (module, member, text) in rows)
        {
            var actual = Inside.Safe(() => member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member));
            if (actual != text)
            {
                problems.Add($"Describe(\"InternalEvents\"{(member == "" ? "" : $", \"{member}\"")}): expected \"{text}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>AC-19: the last three rows of C5 "replace the existing texts of the three capacities, which the crisis now lowers too".</summary>
    [Theory]
    [InlineData("Commercial", "How hard the shops work, as a percentage. It follows the utility supply and drops in an economic crisis.")]
    [InlineData("Industry", "How hard industry works, as a percentage. It follows the utility supply and drops in an economic crisis.")]
    [InlineData("Offices", "How hard the offices work, as a percentage. It follows the utility supply and drops in an economic crisis.")]
    public void AC19_the_capacity_descriptions_of_Commercial_Industry_and_Offices_name_the_crisis(string module, string text)
        => Assert.Equal(text, Inside.Safe(() => CityModules.Describe(module, "capacity")));

    /// <summary>AC-19 "as plain text"; C5: each is at most 120 characters on one line.</summary>
    [Fact]
    public void AC19_every_text_of_C5_is_plain_and_at_most_120_characters()
    {
        var names = new[] { ("InternalEvents", "") }
            .Concat(Inside.Variables.Select(variable => ("InternalEvents", variable)))
            .Concat([("Commercial", "capacity"), ("Industry", "capacity"), ("Offices", "capacity")])
            .ToArray();
        Assert.Equal(12, names.Length);

        var texts = names
            .Select(n => (What: $"{n.Item1}.{n.Item2}", Text: Inside.Safe(() => n.Item2 == "" ? CityModules.Describe(n.Item1) : CityModules.Describe(n.Item1, n.Item2))))
            .ToArray();

        var problems = texts
            .Where(t => t.Text.StartsWith('<') || t.Text.Length > 120 || t.Text.Contains('\n') || t.Text.Contains('`') || t.Text.Contains('*'))
            .Select(t => $"{t.What}: \"{t.Text}\" ({t.Text.Length} characters)")
            .ToArray();
        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    // ---- AC-20, AC-27 ----

    public static TheoryData<string, double> TableD() => new()
    {
        { "CrisisChance", Inside.CrisisChance },
        { "CrisisCut", Inside.CrisisCut },
        { "CrisisMonths", Inside.CrisisMonths },
        { "OutbreakChance", Inside.OutbreakChance },
        { "OutbreakSickness", Inside.OutbreakSickness },
        { "OutbreakMonths", Inside.OutbreakMonths },
        { "OutbreakTourismCut", Inside.OutbreakTourismCut },
        { "FestivalChance", Inside.FestivalChance },
        { "FestivalTourismBonus", Inside.FestivalTourismBonus },
    };

    [Theory]
    [MemberData(nameof(TableD))]
    public void AC20_AC27_Tuning_has_the_constant_of_table_D_with_its_value(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 052 table D: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 052 table D gives {value}.");
    }

    // ---- AC-29 ----

    /// <summary>
    /// AC-29: "Every value of table D and of the D-123 amendment's constants is read through Tuning. Checked as numeric
    /// literals outside comments and strings: in game/Scripting/Simulation/CitySimulation.cs and in the file that holds
    /// InternalEventsState, none of 3, 5, 6, 30, 50, 70 and 150 appears; 2 appears in neither, except M10's existing
    /// Percent / 2 in CitySimulation.cs."
    /// </summary>
    [Theory]
    [InlineData("Scripting/Simulation/CitySimulation.cs")]
    [InlineData("Scripting/API/InternalEventsState.cs")]
    public void AC29_the_step_and_the_state_write_no_value_of_table_D_themselves(string file)
    {
        var banned = new Regex(@"(?<![\w.])(2|3|5|6|30|50|70|150)(\.0*)?([eE][+-]?\d+)?[dDmMfFlLuU]*(?![\w.])");
        var allowed = new Regex(@"\bPercent\s*/\s*2(?![\w.])");

        var found = CodeOutsideCommentsAndStrings(file)
            .Where(line => banned.IsMatch(allowed.Replace(line.Code, "Percent / HALF")))
            .Select(line => $"  line {line.Number}: {line.Code.Trim()}")
            .ToArray();

        Assert.True(found.Length == 0,
            $"{file} writes a value of spec 052 table D (or the D-123 amendment's constants) as a numeric literal instead of reading it through Tuning:\n"
            + string.Join("\n", found));
    }

    /// <summary>AC-29: the file that holds InternalEventsState is the one checked above.</summary>
    [Fact]
    public void AC29_InternalEventsState_is_in_its_own_file_under_Scripting_API()
    {
        var text = File.ReadAllText(GameFiles.PathOf("Scripting/API/InternalEventsState.cs"));

        Assert.Matches(new Regex(@"\bclass\s+InternalEventsState\b"), text);
    }

    /// <summary>
    /// AC-29, the Godot side (UI, Entities, Stages): nothing there restates a constant of table D or works the events out
    /// itself; it sets no value of InternalEventsState (only CitySimulation does, at I1 and I2, or the host's schedule
    /// methods). Literal numbers such as 3 or 30 are everywhere in layout code, so the Godot side is guarded by names; the
    /// City node's three schedule methods are checked to hold no number.
    /// </summary>
    [Fact]
    public void AC29_the_Godot_side_neither_reads_table_D_nor_sets_the_internal_events()
    {
        var pattern = new Regex(@"\b(Crisis(Chance|Cut|Months)|Outbreak(Chance|Sickness|Months|TourismCut)|Festival(Chance|TourismBonus))\b"
            + @"|\.\s*(EconomicCrisis|CrisisForecast|ProductionCut|CrisisMonthsLeft|Outbreak|OutbreakForecast|ExtraSickness|OutbreakMonthsLeft|Festival|FestivalForecast|OutbreakTourismCut)\s*=(?!=)");
        var files = new[] { "UI", "Entities", "Stages" }.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase));

        var found = files.SelectMany(file => CodeOutsideCommentsAndStrings(file).Where(line => pattern.IsMatch(line.Code)).Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}")).ToArray();

        Assert.True(found.Length == 0, "The Godot side works the internal events out itself:\n" + string.Join("\n", found));
    }

    /// <summary>AC-29, C4: "The City node's three schedule methods hold no number": each calls its CitySimulation method on its city.</summary>
    [Theory]
    [InlineData("ScheduleCrisis")]
    [InlineData("ScheduleOutbreak")]
    [InlineData("ScheduleFestival")]
    public void AC29_C4_the_City_nodes_schedule_method_holds_no_number_and_calls_CitySimulation(string name)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf("Entities/City/CityNode.cs"));
        var start = Array.FindIndex(lines, line => Regex.IsMatch(line, $@"\bpublic\s+void\s+{name}\s*\(\s*\)"));
        Assert.True(start >= 0, $"Entities/City/CityNode.cs has no public void {name}() (C4, Contract).");

        var body = new List<string>();
        var depth = 0;
        var opened = false;
        for (var index = start; index < lines.Length; index++)
        {
            var code = lines[index];
            var comment = code.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0)
            {
                code = code[..comment];
            }

            body.Add(code);
            depth += code.Count(c => c == '{') - code.Count(c => c == '}');
            opened |= code.Contains('{') || code.Contains("=>", StringComparison.Ordinal);
            if (opened && depth <= 0 && (code.Contains('}') || code.TrimEnd().EndsWith(';')))
            {
                break;
            }
        }

        var text = string.Join("\n", body);
        Assert.DoesNotMatch(new Regex(@"(?<![\w.])\d"), text.Replace(name, "", StringComparison.Ordinal));
        Assert.Contains($"CitySimulation.{name}(", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The lines of a file under game/ that are code: comment lines left out, a comment at the end of a line cut off, and
    /// the text of string and character literals blanked.
    /// </summary>
    private static IEnumerable<(int Number, string Code)> CodeOutsideCommentsAndStrings(string relative)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(relative));
        var inBlock = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var text = lines[index].TrimStart();
            if (inBlock)
            {
                if (text.Contains("*/", StringComparison.Ordinal))
                {
                    inBlock = false;
                }

                continue;
            }

            if (text.StartsWith("/*", StringComparison.Ordinal))
            {
                inBlock = !text.Contains("*/", StringComparison.Ordinal);
                continue;
            }

            if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith('#'))
            {
                continue;
            }

            var code = Regex.Replace(lines[index], "\\$?@?\"(?:[^\"\\\\]|\\\\.)*\"", "\"\"");
            code = Regex.Replace(code, "'(?:[^'\\\\]|\\\\.)'", "''");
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
    public void Contract_a_new_CityState_has_no_event_and_no_forecast()
    {
        var events = new CityState().InternalEvents;

        Assert.NotNull(events);
        Assert.Equal("false false 0 false false 0 false false", Inside.State(new CityState()));
        Assert.Equal("0 0 0", string.Create(CultureInfo.InvariantCulture, $"{events.CrisisMonthsLeft} {events.OutbreakMonthsLeft} {events.OutbreakTourismCut}"));
    }

    [Theory]
    [InlineData("EconomicCrisis", typeof(bool))]
    [InlineData("CrisisForecast", typeof(bool))]
    [InlineData("ProductionCut", typeof(double))]
    [InlineData("CrisisMonthsLeft", typeof(int))]
    [InlineData("Outbreak", typeof(bool))]
    [InlineData("OutbreakForecast", typeof(bool))]
    [InlineData("ExtraSickness", typeof(double))]
    [InlineData("OutbreakMonthsLeft", typeof(int))]
    [InlineData("Festival", typeof(bool))]
    [InlineData("FestivalForecast", typeof(bool))]
    [InlineData("OutbreakTourismCut", typeof(double))]
    public void Contract_InternalEventsState_has_the_member_with_its_type_and_a_setter(string name, Type type)
    {
        Assert.Equal("ProjectH.Scripting.API", typeof(InternalEventsState).Namespace);
        var property = typeof(InternalEventsState).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, $"InternalEventsState has no public property {name}.");
        Assert.Equal(type, property!.PropertyType);
        Assert.True(property.CanWrite && property.SetMethod!.IsPublic, $"InternalEventsState.{name} has no public setter (Contract: plain get/set).");
    }

    /// <summary>Contract: "Plain get/set properties that never throw" (spec 042's snapshot reads every public property).</summary>
    [Fact]
    public void Contract_every_property_of_InternalEventsState_reads_and_writes_without_throwing()
    {
        var events = new InternalEventsState
        {
            EconomicCrisis = true,
            CrisisForecast = true,
            ProductionCut = 25,
            CrisisMonthsLeft = 4,
            Outbreak = true,
            OutbreakForecast = true,
            ExtraSickness = 5,
            OutbreakMonthsLeft = 2,
            Festival = true,
            FestivalForecast = true,
            OutbreakTourismCut = 20,
        };

        Assert.Equal("True True 25 4 True True 5 2 True True 20",
            string.Create(CultureInfo.InvariantCulture,
                $"{events.EconomicCrisis} {events.CrisisForecast} {events.ProductionCut} {events.CrisisMonthsLeft} {events.Outbreak} {events.OutbreakForecast} {events.ExtraSickness} {events.OutbreakMonthsLeft} {events.Festival} {events.FestivalForecast} {events.OutbreakTourismCut}"));
    }

    [Fact]
    public void Contract_CityState_has_InternalEvents()
        => Assert.Equal(typeof(InternalEventsState), typeof(CityState).GetProperty("InternalEvents")?.PropertyType);

    /// <summary>Contract: CityModules.ReadText(city, "InternalEvents", name) reads the booleans as print writes them.</summary>
    [Fact]
    public void Contract_ReadText_gives_the_values_as_print_writes_them()
    {
        var city = new CityState();
        city.InternalEvents.Outbreak = true;
        city.InternalEvents.ExtraSickness = 5.0 / 3;

        Assert.Equal("true 1.6666666666666667", $"{Inside.Reads(city, "outbreak")} {Inside.Reads(city, "extra_sickness")}");
    }
}
