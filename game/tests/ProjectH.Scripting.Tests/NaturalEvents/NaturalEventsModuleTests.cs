using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.NaturalEvents;

// Spec 049 - Natural events: a rare earthquake, forecast one month ahead, collapses buildings, starts fires and causes
// passing spikes. The Scripting criteria of "Module" (AC-1, AC-2), ScheduleEarthquake's argument checks (AC-6), the
// descriptions (AC-25), the constants (AC-26), the first part of AC-27 (a new CityState has ChanceEventsOn true) and the
// Contract are here. The month step (AC-3 to AC-19b, AC-A1, AC-A2 and the rest of AC-27) is in
// NaturalEventsMonthStepTests.cs, code assistance (AC-24) in CodeAssistance/NaturalEventsCodeAssistTests.cs and the game
// (AC-20 to AC-23, B6 and B8 on the City node) in Game/NaturalEventsGameTests.cs.
//
// As the spec says: "Script examples start with import NaturalEvents (and the other modules they use) and run on a new
// CityState() unless said otherwise." Message parts are compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (an eighteenth module, of a new type, Events; one more draw at the end of every
// Step, at Q3):
// - spec 006/007: ModuleDescriptionTests (M1 gains NaturalEvents; 154 variables, still 70 methods);
// - spec 009: DescriptionsTests.TableD (the D4 rows), Assist.ModuleNames, SuggestionsTests' module sets, and the
//   import-line sets of every module's code-assist tests and of EnumCodeAssistTests;
// - the module lists of AdministrationModuleAndEnumTests, UtilitiesModuleTests, TelecomModuleTests, OfficesModuleTests,
//   SecurityModuleTests, EmergencyModuleTests, EducationModuleTests, TransportModuleTests, LeisureModuleTests,
//   EnvironmentModuleTests, TourismModuleTests and StreetsTests.AC15;
// - the scripted random sources of the month-step tests (the note for the qa-agent: "A scripted random source in an
//   existing test must answer one more draw per Step, after the health draws; answering it with its upper limit (100)
//   means no earthquake"): every source that answered the lowest number answers 100 to the Q3 draw, and the sources that
//   list every draw (HealthQueueTests, EnvironmentMonthStepTests, TourismMonthStepTests, EmergencyClockTests) list it;
// - the Godot checks listed in Game/NaturalEventsGameTests.cs.

/// <summary>Helpers shared by the spec 049 tests.</summary>
internal static class Quake
{
    /// <summary>"Script examples start with import NaturalEvents".</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import NaturalEvents", .. lines]), Tests.City.Options(city), $"049 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the import.</summary>
    public static int Line(int n) => n + 1;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables =
        ["earthquake", "earthquake_strength", "earthquake_count", "buildings_lost", "earthquake_forecast", "forecast_strength"];

    /// <summary>AC-2's print line.</summary>
    public const string PrintAll =
        "print(NaturalEvents.earthquake, NaturalEvents.earthquake_strength, NaturalEvents.earthquake_count, NaturalEvents.buildings_lost, NaturalEvents.earthquake_forecast, NaturalEvents.forecast_strength)";

    /// <summary>Table E, written here from the spec so the tests do not read the values under test.</summary>
    public const int EarthquakeChance = 1;
    public const int EarthquakeStrengthMax = 3;
    public const int EarthquakeCollapsePerStrength = 3;
    public const int EarthquakeMinCollapses = 1;
    public const int EarthquakeFiresPerStrength = 1;
    public const int EarthquakeInjuredPerStrength = 1;
    public const int EarthquakeDemandSpike = 10;
    public const int EarthquakeTourismCutPerStrength = 25;
    public const int EarthquakeTourismMonths = 6;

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

    /// <summary>What a script reads: CityModules.ReadText(city, "NaturalEvents", name), or the exception.</summary>
    public static string Reads(CityState city, string name) => Safe(() => CityModules.ReadText(city, "NaturalEvents", name));

    /// <summary>AC-2's print, as the six values a script reads, in AC-1's order: "false 0 0 0 false 0" on a new city.</summary>
    public static string Printed(CityState city) => string.Join(" ", Variables.Select(name => Reads(city, name)));

    /// <summary>The six values of the state through the contract, in AC-1's order, written as print writes them.</summary>
    public static string State(CityState city)
    {
        var events = city.NaturalEvents;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{(events.Earthquake ? "true" : "false")} {events.EarthquakeStrength} {events.EarthquakeCount} {events.BuildingsLost} {(events.EarthquakeForecast ? "true" : "false")} {events.ForecastStrength}");
    }
}

/// <summary>Spec 049 AC-1, AC-2, AC-6, AC-25, AC-26, the first part of AC-27 and the Contract.</summary>
public class NaturalEventsModuleTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_CityModules_All_lists_the_modules_as_before_in_the_same_order_then_NaturalEvents()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_NaturalEvents_has_the_six_variables_in_order()
    {
        var events = CityModules.All.SingleOrDefault(module => module.Name == "NaturalEvents");
        Assert.True(events is not null, "CityModules.All has no module NaturalEvents.");

        Assert.Equal(Quake.Variables, events.Variables.ToArray());
    }

    [Fact]
    public void AC1_NaturalEvents_has_no_methods()
    {
        var events = CityModules.All.SingleOrDefault(module => module.Name == "NaturalEvents");
        Assert.True(events is not null, "CityModules.All has no module NaturalEvents.");

        Assert.Empty(events.Methods);
    }

    /// <summary>A1, spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_A1_NameNewFile_refuses_NaturalEvents_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("naturalevents", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"naturalevents\") accepted the name of the built-in module NaturalEvents.");
        Assert.Contains("NaturalEvents", result.Problem ?? "", StringComparison.Ordinal);
    }

    /// <summary>A1: "no buildings, staff, budget or tax, only read-only values": ServiceType and TaxType gain nothing.</summary>
    [Fact]
    public void AC1_A1_ServiceType_and_TaxType_gain_no_member_for_NaturalEvents()
    {
        Assert.Equal(["HEALTH", "SECURITY", "EMERGENCY", "EDUCATION"], BuiltinEnums.All.Single(info => info.Name == "ServiceType").Members.ToArray()); // changed by spec 059 (A1): its four members, none for NaturalEvents
        Assert.DoesNotContain(BuiltinEnums.All.Single(info => info.Name == "TaxType").Members,
            member => member.Contains("EVENT", StringComparison.Ordinal) || member.Contains("NATURAL", StringComparison.Ordinal));
    }

    /// <summary>B8, Contract: TourismMonthsLeft, TourismCut and ChanceEventsOn are hidden from scripts.</summary>
    [Theory]
    [InlineData("tourism_months_left")]
    [InlineData("tourism_cut")]
    [InlineData("chance_events_on")]
    public void AC1_hidden_values_are_not_script_variables(string name)
    {
        var events = CityModules.All.SingleOrDefault(module => module.Name == "NaturalEvents");
        Assert.True(events is not null, "CityModules.All has no module NaturalEvents.");

        Assert.DoesNotContain(name, events.Variables);
        Quake.Run(new CityState(), $"hidden {name}", $"print(NaturalEvents.{name})")
            .ShouldFail(ScriptErrorKind.Runtime, line: Quake.Line(1), messageContains: [name]);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_on_a_new_city_the_print_gives_false_0_0_0_false_0()
        => Quake.Run(new CityState(), "AC-2 print", Quake.PrintAll).ShouldSucceedPrinting("false 0 0 0 false 0");

    [Theory]
    [InlineData("NaturalEvents.earthquake_count = 5", "earthquake_count")]
    [InlineData("NaturalEvents.earthquake = true", "earthquake")]
    [InlineData("NaturalEvents.earthquake_strength = 2", "earthquake_strength")]
    [InlineData("NaturalEvents.buildings_lost = 1", "buildings_lost")]
    [InlineData("NaturalEvents.earthquake_forecast = true", "earthquake_forecast")]
    [InlineData("NaturalEvents.forecast_strength = 3", "forecast_strength")]
    public void AC2_A2_assigning_a_variable_is_a_runtime_error_naming_it_and_read_only(string line, string name)
    {
        var city = new CityState();
        var outcome = Quake.Run(city, $"AC-2 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: Quake.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("false 0 0 0 false 0", Quake.State(city));
    }

    [Fact]
    public void AC2_without_import_NaturalEvents_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "049 AC-2 Housing");
        var events = Script.Run(Script.Listing("print(NaturalEvents.earthquake_count)"), City.Options(City.Make()), "049 AC-2 NaturalEvents");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(events.Result?.Success ?? true, "NaturalEvents without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = events.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(
            expected.Message.Replace("Housing.building_count", "NaturalEvents.earthquake_count", StringComparison.Ordinal).Replace("Housing", "NaturalEvents", StringComparison.Ordinal),
            actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC2_with_import_NaturalEvents_the_module_is_read()
        => Script.Run(Script.Listing("import NaturalEvents", "print(NaturalEvents.earthquake_count)"), City.Options(City.Make()), "049 AC-2 with import")
            .ShouldSucceedPrinting("0");

    /// <summary>A2: every variable reads what the month step (or the host) left in the state, as print shows it.</summary>
    [Fact]
    public void AC2_A2_the_variables_read_the_state()
    {
        var city = City.Make(c =>
        {
            c.NaturalEvents.Earthquake = true;
            c.NaturalEvents.EarthquakeStrength = 2;
            c.NaturalEvents.EarthquakeCount = 4;
            c.NaturalEvents.BuildingsLost = 7;
            c.NaturalEvents.EarthquakeForecast = true;
            c.NaturalEvents.ForecastStrength = 3;
        });

        Quake.Run(city, "A2 read", Quake.PrintAll).ShouldSucceedPrinting("true 2 4 7 true 3");
    }

    /// <summary>A1: "The earthquake happens whether or not the code imports the module" - the module only reads.</summary>
    [Fact]
    public void AC2_A1_reading_every_variable_changes_nothing_in_the_city()
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
            c.NaturalEvents.EarthquakeForecast = true;
            c.NaturalEvents.ForecastStrength = 1;
        });
        var before = City.Snapshot(city);

        Quake.Run(city, "A1 reads", Quake.PrintAll).ShouldSucceedPrinting("false 0 0 0 true 1");

        Assert.Empty(City.AfterwardsProblems(before, city));
        Assert.Equal("false 0 0 0 true 1", Quake.State(city));
    }

    // ---- AC-6 and B6 ----

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void AC6_ScheduleEarthquake_outside_1_to_3_throws_ArgumentOutOfRangeException_and_leaves_no_forecast(int strength)
    {
        var city = new CityState();

        Assert.Throws<ArgumentOutOfRangeException>(() => CitySimulation.ScheduleEarthquake(city, strength));

        Assert.Equal("false 0 0 0 false 0", Quake.State(city));
    }

    [Fact]
    public void AC6_ScheduleEarthquake_with_a_null_city_throws_ArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => CitySimulation.ScheduleEarthquake(null!, 1));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AC6_B6_ScheduleEarthquake_sets_the_forecast_and_its_strength_and_nothing_else(int strength)
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
        });
        var before = City.Snapshot(city);

        CitySimulation.ScheduleEarthquake(city, strength);

        Assert.Equal($"false 0 0 0 true {strength}", Quake.State(city));
        Assert.Equal($"false 0 0 0 true {strength}", Quake.Printed(city));
        Assert.Empty(City.AfterwardsProblems(before, city));
    }

    /// <summary>A strength outside 1 to 3 "changes nothing": a forecast already made stays as it was.</summary>
    [Fact]
    public void AC6_a_refused_strength_leaves_an_earlier_forecast_as_it_was()
    {
        var city = new CityState();
        CitySimulation.ScheduleEarthquake(city, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => CitySimulation.ScheduleEarthquake(city, 4));

        Assert.Equal("false 0 0 0 true 2", Quake.State(city));
    }

    // ---- AC-25 ----

    [Fact]
    public void AC25_Describe_returns_exactly_the_texts_of_table_D4()
    {
        var rows = DescriptionsTests.TableD.Where(row => row.Module == "NaturalEvents").ToArray();
        Assert.Equal(7, rows.Length);

        var problems = new List<string>();
        foreach (var (module, member, text) in rows)
        {
            var actual = Quake.Safe(() => member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member));
            if (actual != text)
            {
                problems.Add($"Describe(\"NaturalEvents\"{(member == "" ? "" : $", \"{member}\"")}): expected \"{text}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>AC-25 "as plain text"; spec 009: none is longer than 120 characters.</summary>
    [Fact]
    public void AC25_every_text_of_D4_is_plain_and_at_most_120_characters()
    {
        var texts = DescriptionsTests.TableD
            .Where(row => row.Module == "NaturalEvents")
            .Select(row => (What: $"{row.Module}.{row.Member}", Text: Quake.Safe(() => row.Member == "" ? CityModules.Describe(row.Module) : CityModules.Describe(row.Module, row.Member))))
            .ToArray();
        Assert.Equal(7, texts.Length);

        var problems = texts
            .Where(t => t.Text.Length > 120 || t.Text.Contains('\n') || t.Text.Contains('`') || t.Text.Contains('*') || t.Text.StartsWith('<'))
            .Select(t => $"{t.What}: \"{t.Text}\" ({t.Text.Length} characters)")
            .ToArray();
        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    // ---- AC-26 ----

    public static TheoryData<string, double> TableE() => new()
    {
        { "EarthquakeChance", Quake.EarthquakeChance },
        { "EarthquakeStrengthMax", Quake.EarthquakeStrengthMax },
        { "EarthquakeCollapsePerStrength", Quake.EarthquakeCollapsePerStrength },
        { "EarthquakeMinCollapses", Quake.EarthquakeMinCollapses },
        { "EarthquakeFiresPerStrength", Quake.EarthquakeFiresPerStrength },
        { "EarthquakeInjuredPerStrength", Quake.EarthquakeInjuredPerStrength },
        { "EarthquakeDemandSpike", Quake.EarthquakeDemandSpike },
        { "EarthquakeTourismCutPerStrength", Quake.EarthquakeTourismCutPerStrength },
        { "EarthquakeTourismMonths", Quake.EarthquakeTourismMonths },
    };

    [Theory]
    [MemberData(nameof(TableE))]
    public void AC26_Tuning_has_the_constant_of_table_E_with_its_value(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 049 table E: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 049 table E gives {value}.");
    }

    [Theory]
    [InlineData("EarthquakeInjuredPercent")]
    [InlineData("EarthquakeTourismCut")]
    public void AC26_Tuning_no_longer_has_the_replaced_constant(string name)
        => Assert.Null(typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static));

    // ---- AC-27, B8: the switch on a new city ----

    [Fact]
    public void AC27_B8_a_new_CityState_has_ChanceEventsOn_true()
        => Assert.True(new CityState().ChanceEventsOn, "A new CityState has ChanceEventsOn false; B8 gives true.");

    // ---- Contract ----

    [Fact]
    public void Contract_a_new_CityState_has_every_natural_events_value_0_or_false()
    {
        var events = new CityState().NaturalEvents;

        Assert.NotNull(events);
        Assert.Equal(
            "false 0 0 0 false 0 months 0 cut 0",
            $"{Quake.State(new CityState())} months {events.TourismMonthsLeft} cut {events.TourismCut}");
    }

    [Theory]
    [InlineData("Earthquake", typeof(bool))]
    [InlineData("EarthquakeStrength", typeof(int))]
    [InlineData("EarthquakeCount", typeof(int))]
    [InlineData("BuildingsLost", typeof(int))]
    [InlineData("EarthquakeForecast", typeof(bool))]
    [InlineData("ForecastStrength", typeof(int))]
    [InlineData("TourismMonthsLeft", typeof(int))]
    [InlineData("TourismCut", typeof(int))]
    public void Contract_NaturalEventsState_has_the_member_with_its_type(string name, Type type)
    {
        var property = typeof(NaturalEventsState).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, $"NaturalEventsState has no public property {name}.");
        Assert.Equal(type, property!.PropertyType);
    }

    [Fact]
    public void Contract_CityState_has_NaturalEvents_and_ChanceEventsOn()
    {
        Assert.Equal(typeof(NaturalEventsState), typeof(CityState).GetProperty("NaturalEvents")?.PropertyType);
        Assert.Equal(typeof(bool), typeof(CityState).GetProperty("ChanceEventsOn")?.PropertyType);
    }

    [Fact]
    public void Contract_ScheduleEarthquake_is_a_public_static_method_of_CitySimulation_taking_a_city_and_a_strength()
    {
        var method = typeof(CitySimulation).GetMethod("ScheduleEarthquake", BindingFlags.Public | BindingFlags.Static, [typeof(CityState), typeof(int)]);

        Assert.True(method is not null, "CitySimulation has no public static ScheduleEarthquake(CityState, int).");
        Assert.Equal(typeof(void), method!.ReturnType);
    }
}
