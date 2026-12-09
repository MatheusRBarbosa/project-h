using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Debt;
using ProjectH.Scripting.Tests.Emergency;
using ProjectH.Scripting.Tests.Game;
using ProjectH.Scripting.Tests.NaturalEvents;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests.ForeignEvents;

// Spec 058 - Energy crisis: a rare foreign event doubles the utility import price for 6 months, forecast one month ahead.
// The Scripting criteria (AC-1 to AC-16, AC-18, AC-19) and the edges of A1 to A10 the spec states are here; the game
// (AC-17) is in Game/EnergyCrisisGameTests.cs (game/tests/godot/spec058_energy_crisis.gd).
//
// As the spec says: "Script examples start with import ForeignEvents (and the other modules they use) and run on a new
// CityState() unless said otherwise. 'Step' is one CitySimulation.Step with a scripted random source answering every draw
// with its upper limit unless said otherwise (no earthquake, NORMAL at W2, no internal event, no energy crisis drawn).
// Chance events are on (CityState.ChanceEventsOn true, the default) unless said otherwise. The world economy is normal
// unless said otherwise. 'A crisis' means CitySimulation.ScheduleEnergyCrisis(city) called before the Step that starts it."
// The source is spec 049's Draws: it answers the draws a test names, by their limits and in the order they are asked, and
// every other draw with its upper limit; it lists every draw (the chance fire draws of spec 057 apart).
//
// The draws of one Step of a new CityState before this spec (measured on the code as built after spec 036): (1, 5), the
// health demand; (1, 100), Q3's chance; at Steps 11, 23, ... (1, 100), W2; then (1, 100) three times, I2's crisis,
// outbreak and festival draws. With chance events off, only (1, 5). So W3, the last draw of a Step, is the fifth draw from
// 1 to 100 of a Step 1 to 10: "W3 answered x" is Answer(1, 100, 100, 100, 100, 100, x).
//
// Earlier tests restated by this spec (the note for the qa-agent): the draw lists and counts of ForeignEventsMonthStepTests,
// InternalEventsMonthStepTests, NaturalEventsMonthStepTests, ChanceFireStepTests (AC-6, renamed after 26 draws),
// EnvironmentMonthStepTests (AC-10, AC-11) and HealthQueueTests (its scripted source and call counts); the ForeignEvents
// member lists, code assistance and descriptions (ForeignEventsModuleTests.AC1_ renamed, AC16_ row counts,
// ForeignEventsCodeAssistTests renamed after seven variables, DescriptionsTests.TableD, ModuleDescriptionTests, and
// StorageModuleTests.AC1_ renamed after 189 variables); and the Godot checks listed in Game/EnergyCrisisGameTests.cs.
// Spec 068's recording source, spec 042's draw counts and the lowest-limit sources of the other month-step tests read
// nothing this spec changes (measured on a prototype of this spec: every one of them still holds), so they are unchanged.

/// <summary>Helpers shared by the spec 058 tests.</summary>
internal static class Energy
{
    public static readonly (int, int) Chance = (1, 100);
    public static readonly (int, int) HealthDemand = (1, 5);

    /// <summary>The draws of a Step 1 to 10 of a new CityState before this spec: the health demand, Q3's chance and I2's three.</summary>
    public static readonly (int, int)[] Before = [HealthDemand, Chance, Chance, Chance, Chance];

    /// <summary>The same with chance events off: only the health demand.</summary>
    public static readonly (int, int)[] BeforeOff = [HealthDemand];

    /// <summary>Table A6, written here from the spec so the tests do not read the values under test.</summary>
    public const int EnergyCrisisChance = 1;
    public const int EnergyCrisisMonths = 6;
    public const int EnergyCrisisImportFactor = 200;

    /// <summary>A5's texts.</summary>
    public const string CrisisText = "True while an energy crisis abroad doubles the price of buying utility from outside.";
    public const string ForecastText = "True when an energy crisis abroad starts next month. It lasts 6 months and doubles the price of buying utility.";

    public static string Show(IEnumerable<(int Min, int Max)> draws) => string.Join(" ", draws.Select(draw => $"({draw.Min}, {draw.Max})"));

    public static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>A source whose W3 draw of a Step 1 to 10 of a new city is answered <paramref name="answer"/> (Q3 and I2 get 100).</summary>
    public static Draws W3Answered(int answer) => new Draws().Answer(1, 100, 100, 100, 100, 100, answer);

    /// <summary>"A crisis": CitySimulation.ScheduleEnergyCrisis(city) before the Step.</summary>
    public static CityState Crisis(CityState city)
    {
        CitySimulation.ScheduleEnergyCrisis(city);
        return city;
    }

    /// <summary>One Step with <paramref name="draws"/>, or a source answering every draw with its upper limit.</summary>
    public static CityState Step(CityState city, Draws? draws = null)
    {
        new CitySimulation(draws ?? new Draws()).Step(city);
        return city;
    }

    /// <summary>What a script reads from ForeignEvents: CityModules.ReadText, or the exception.</summary>
    public static string Reads(CityState city, string name) => World.Reads(city, name);

    /// <summary>"print(ForeignEvents.energy_crisis, ForeignEvents.energy_crisis_forecast)" as a script reads the two values.</summary>
    public static string Flags(CityState city) => $"{Reads(city, "energy_crisis")} {Reads(city, "energy_crisis_forecast")}";

    /// <summary>The two values and the import price, as a script reads them: "true false 30".</summary>
    public static string State(CityState city)
        => $"{Flags(city)} {Quake.Safe(() => CityModules.ReadText(city, "Economy", "utility_import_price"))}";

    /// <summary>The state after each of <paramref name="steps"/> Steps, one line each: "1: true false 30".</summary>
    public static string[] Steps(CityState city, int steps, Func<int, Draws>? draws = null)
    {
        var seen = new string[steps];
        for (var step = 1; step <= steps; step++)
        {
            Step(city, draws?.Invoke(step));
            seen[step - 1] = $"{step}: {State(city)}";
        }

        return seen;
    }

    /// <summary>The expected lines of <see cref="Steps"/>: steps 1 to <paramref name="steps"/>, each with its text.</summary>
    public static string[] Expected(int steps, Func<int, string> text) => Enumerable.Range(1, steps).Select(step => $"{step}: {text(step)}").ToArray();

    /// <summary>Runs a script on <paramref name="city"/>: "import ForeignEvents" first unless <paramref name="withImport"/> is false.</summary>
    public static RunOutcome Run(CityState city, string label, bool withImport, params string[] lines)
        => Script.Run(Script.Listing(withImport ? ["import ForeignEvents", .. lines] : lines), City.Options(city), $"058 {label}");

    /// <summary>
    /// The lines of a file under game/ that are code: comment lines left out, a comment at the end of a line cut off, and
    /// the text of string and character literals blanked (as spec 052's AC-29 reads them).
    /// </summary>
    public static IEnumerable<(int Number, string Code)> CodeOutsideCommentsAndStrings(string relative)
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
}

/// <summary>Spec 058 AC-1, AC-9, AC-10, AC-16 and the Contract: the module, the descriptions, the constants and the numbers.</summary>
public class EnergyCrisisModuleTests
{
    private static ModuleInfo? Module() => CityModules.All.SingleOrDefault(module => module.Name == "ForeignEvents");

    // ---- AC-1 ----

    [Fact]
    public void AC1_ForeignEvents_values_end_with_energy_crisis_and_energy_crisis_forecast_after_tourism_factor()
    {
        var events = Module();
        Assert.True(events is not null, "CityModules.All has no module ForeignEvents.");

        Assert.Equal(["world_economy", "forecast", "price_factor", "immigrants", "tourism_factor", "energy_crisis", "energy_crisis_forecast"],
            events.Variables.ToArray());
        Assert.Empty(events.Methods);
    }

    [Fact]
    public void AC1_on_a_new_city_both_print_false()
        => Energy.Run(new CityState(), "AC-1 print", true, "print(ForeignEvents.energy_crisis, ForeignEvents.energy_crisis_forecast)")
            .ShouldSucceedPrinting("false false");

    [Theory]
    [InlineData("ForeignEvents.energy_crisis = true", "energy_crisis")]
    [InlineData("ForeignEvents.energy_crisis_forecast = true", "energy_crisis_forecast")]
    [InlineData("ForeignEvents.energy_crisis = false", "energy_crisis")]
    public void AC1_assigning_either_is_a_runtime_error_naming_it_and_read_only(string line, string name)
    {
        var city = new CityState();
        var outcome = Energy.Run(city, $"AC-1 {line}", true, line)
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.False(city.ForeignEvents.EnergyCrisis, "The failed assignment changed ForeignEventsState.EnergyCrisis.");
        Assert.False(city.ForeignEvents.EnergyCrisisForecast, "The failed assignment changed ForeignEventsState.EnergyCrisisForecast.");
    }

    /// <summary>
    /// AC-1, A10: spec 042's snapshot reads every public property; the three new members of ForeignEventsState read without
    /// throwing on a new city and after a Step, and the snapshot of every module's script values (FireClock.Everything)
    /// reads the two new values.
    /// </summary>
    [Fact]
    public void AC1_A10_every_public_property_of_ForeignEventsState_reads_without_throwing_on_a_new_city_and_after_a_Step()
    {
        var city = new CityState();
        var problems = new List<string>();

        void ReadAll(string when)
        {
            foreach (var property in typeof(ForeignEventsState).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                try
                {
                    property.GetValue(city.ForeignEvents);
                }
                catch (TargetInvocationException thrown)
                {
                    problems.Add($"{when}: ForeignEventsState.{property.Name} threw {thrown.InnerException?.GetType().Name}.");
                }
            }

            var everything = FireClock.Everything(city);
            foreach (var name in new[] { "energy_crisis", "energy_crisis_forecast" })
            {
                if (!everything.Contains($"ForeignEvents.{name} = false", StringComparison.Ordinal))
                {
                    problems.Add($"{when}: the snapshot of every value has no line \"ForeignEvents.{name} = false\".");
                }
            }
        }

        ReadAll("A new city");
        Energy.Step(city);
        ReadAll("After a Step");

        foreach (var name in new[] { "EnergyCrisis", "EnergyCrisisForecast", "EnergyCrisisMonthsLeft" })
        {
            if (typeof(ForeignEventsState).GetProperty(name, BindingFlags.Public | BindingFlags.Instance) is null)
            {
                problems.Add($"ForeignEventsState has no public property {name} (Contract).");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>A1: "The crisis happens whether or not the code imports ForeignEvents": reading the values changes nothing.</summary>
    [Fact]
    public void AC1_A1_reading_the_two_values_changes_nothing_in_the_city()
    {
        var city = Energy.Crisis(City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
        }));
        var before = City.Snapshot(city);

        Energy.Run(city, "A1 reads", true, "print(ForeignEvents.energy_crisis, ForeignEvents.energy_crisis_forecast)")
            .ShouldSucceedPrinting("false true");

        Assert.Empty(City.AfterwardsProblems(before, city));
        Assert.True(city.ForeignEvents.EnergyCrisisForecast, "Reading the values cleared the forecast.");
    }

    /// <summary>A1, A10: the hidden count is not a script value.</summary>
    [Theory]
    [InlineData("energy_crisis_months_left")]
    [InlineData("months_left")]
    public void AC1_A10_the_months_left_count_is_hidden_from_scripts(string name)
    {
        var events = Module();
        Assert.True(events is not null, "CityModules.All has no module ForeignEvents.");
        Assert.Contains("energy_crisis", events.Variables); // only meaningful once the module lists the new values

        Assert.DoesNotContain(name, events.Variables);
        Energy.Run(new CityState(), $"hidden {name}", true, $"print(ForeignEvents.{name})")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [name]);
    }

    // ---- AC-9 ----

    [Theory]
    [InlineData("energy_crisis", Energy.CrisisText)]
    [InlineData("energy_crisis_forecast", Energy.ForecastText)]
    public void AC9_CityModules_Describe_returns_the_text_of_A5(string member, string text)
        => Assert.Equal(text, World.Safe(() => CityModules.Describe("ForeignEvents", member)));

    [Fact]
    public void AC9_each_text_of_A5_is_plain_and_at_most_120_characters()
    {
        var problems = new[] { "energy_crisis", "energy_crisis_forecast" }
            .Select(member => (Member: member, Text: World.Safe(() => CityModules.Describe("ForeignEvents", member))))
            .Where(t => t.Text.Length > 120 || t.Text.Contains('\n') || t.Text.Contains('`') || t.Text.Contains('*') || t.Text.StartsWith('<')
                || !t.Text.StartsWith("True ", StringComparison.Ordinal))
            .Select(t => $"ForeignEvents.{t.Member}: \"{t.Text}\" ({t.Text.Length} characters)")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
        Assert.True(Energy.CrisisText.Length <= 120 && Energy.ForecastText.Length <= 120, "Setup: A5's texts are longer than 120 characters.");
    }

    [Fact]
    public void AC9_A5_the_modules_own_description_is_the_one_spec_051_gave_it()
        => Assert.Equal(
            "The economy of the countries around the city. Once a year it may change, moving trade prices, newcomers and tourists.",
            World.Safe(() => CityModules.Describe("ForeignEvents")));

    [Fact]
    public void AC9_code_assistance_after_ForeignEvents_dot_offers_the_seven_values_energy_crisis_and_energy_crisis_forecast_last()
    {
        var result = Suggest("import ForeignEvents\nForeignEvents.|");

        Assert.Equal(["world_economy", "forecast", "price_factor", "immigrants", "tourism_factor", "energy_crisis", "energy_crisis_forecast"],
            result.Select(suggestion => suggestion.Name).ToArray());
        Assert.All(result, suggestion => Assert.Equal(SuggestionKind.Attribute, suggestion.Kind));
        Assert.Equal(Energy.CrisisText, result[^2].Description);
        Assert.Equal(Energy.ForecastText, result[^1].Description);
    }

    // ---- AC-10 ----

    public static TheoryData<string, double> TableA6() => new()
    {
        { "EnergyCrisisChance", Energy.EnergyCrisisChance },
        { "EnergyCrisisMonths", Energy.EnergyCrisisMonths },
        { "EnergyCrisisImportFactor", Energy.EnergyCrisisImportFactor },
    };

    [Theory]
    [MemberData(nameof(TableA6))]
    public void AC10_Tuning_has_the_constant_of_A6_with_its_value(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 058 A6: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 058 A6 gives {value}.");
    }

    // ---- AC-16 ----

    /// <summary>
    /// AC-16: "Comment lines, line-end comments and string literals aside, game/Scripting/Simulation/CitySimulation.cs and
    /// every .cs file under game/Scripting/ whose name contains ForeignEvents, WorldEconomy or EnergyCrisis write none of 6,
    /// 21, 39 and 200." The file list is read each run, so a new EnergyCrisis file is checked too.
    /// </summary>
    [Fact]
    public void AC16_the_step_and_the_foreign_events_files_write_none_of_6_21_39_and_200()
    {
        var banned = new Regex(@"(?<![\w.])(6|21|39|200)(\.0*)?([eE][+-]?\d+)?[dDmMfFlLuU]*(?![\w.])");
        var scripting = GameFiles.PathOf("Scripting");
        var files = Directory.EnumerateFiles(scripting, "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(GameFiles.PathOf(""), path).Replace('\\', '/'))
            .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
            .Where(path => Path.GetFileName(path) is var name
                && (name.Contains("ForeignEvents", StringComparison.Ordinal) || name.Contains("WorldEconomy", StringComparison.Ordinal)
                    || name.Contains("EnergyCrisis", StringComparison.Ordinal)))
            .Append("Scripting/Simulation/CitySimulation.cs")
            .Distinct()
            .ToArray();
        Assert.Contains("Scripting/API/ForeignEventsState.cs", files);

        var found = files.SelectMany(file => Energy.CodeOutsideCommentsAndStrings(file)
                .Where(line => banned.IsMatch(line.Code))
                .Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}"))
            .ToArray();

        Assert.True(found.Length == 0, "These lines write a number of spec 058 (6, 21, 39 or 200) instead of reading it through Tuning:\n" + string.Join("\n", found));
    }

    /// <summary>AC-16: "no .cs file under game/UI/, game/Entities/ or game/Stages/ names EnergyCrisisChance, EnergyCrisisMonths or EnergyCrisisImportFactor".</summary>
    [Fact]
    public void AC16_no_Godot_side_file_names_a_constant_of_A6()
    {
        var pattern = new Regex(@"\bEnergyCrisis(Chance|Months|ImportFactor)\b");
        var files = new[] { "UI", "Entities", "Stages" }.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));

        var found = files.SelectMany(file => Energy.CodeOutsideCommentsAndStrings(file).Where(line => pattern.IsMatch(line.Code))
            .Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}")).ToArray();

        Assert.True(found.Length == 0, "The Godot side names a constant of spec 058 A6:\n" + string.Join("\n", found));
    }

    /// <summary>
    /// A7, Contract: "CityNode.ScheduleEnergyCrisis(), calling the above": the City node's method holds no number and calls
    /// CitySimulation.ScheduleEnergyCrisis on its city, as spec 052's schedule methods do.
    /// </summary>
    [Fact]
    public void AC16_A7_the_City_nodes_ScheduleEnergyCrisis_holds_no_number_and_calls_CitySimulation()
    {
        const string name = "ScheduleEnergyCrisis";
        var lines = File.ReadAllLines(GameFiles.PathOf("Entities/City/CityNode.cs"));
        var start = Array.FindIndex(lines, line => Regex.IsMatch(line, $@"\bpublic\s+void\s+{name}\s*\(\s*\)"));
        Assert.True(start >= 0, $"Entities/City/CityNode.cs has no public void {name}() (A7, Contract).");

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

    /// <summary>A7: "Nothing in the game calls either, and the player cannot": only the City node's own method calls it.</summary>
    [Fact]
    public void AC16_A7_nothing_in_the_game_calls_ScheduleEnergyCrisis_but_the_City_node()
    {
        // Only meaningful once the City node has the method.
        Assert.Contains("void ScheduleEnergyCrisis()", File.ReadAllText(GameFiles.PathOf("Entities/City/CityNode.cs")), StringComparison.Ordinal);

        var callers = new[] { "UI", "Stages", "Entities" }.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase))
            .Where(file => !file.EndsWith("Entities/City/CityNode.cs", StringComparison.OrdinalIgnoreCase))
            .Where(file => File.ReadAllText(GameFiles.PathOf(file)).Contains("ScheduleEnergyCrisis", StringComparison.Ordinal))
            .ToArray();

        Assert.True(callers.Length == 0, "These game files call ScheduleEnergyCrisis, which is for the checks only: " + string.Join(", ", callers));
    }

    /// <summary>A7: the player cannot schedule a crisis: no ForeignEvents method.</summary>
    [Fact]
    public void AC16_A7_scripts_cannot_schedule_an_energy_crisis()
        => Energy.Run(new CityState(), "A7 no method", true, "ForeignEvents.schedule_energy_crisis()")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: ["schedule_energy_crisis"]);

    // ---- Contract ----

    [Theory]
    [InlineData("EnergyCrisis", typeof(bool))]
    [InlineData("EnergyCrisisForecast", typeof(bool))]
    [InlineData("EnergyCrisisMonthsLeft", typeof(int))]
    public void Contract_ForeignEventsState_has_the_member_with_its_type_and_a_public_setter(string name, Type type)
    {
        var property = typeof(ForeignEventsState).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, $"ForeignEventsState has no public property {name}.");
        Assert.Equal(type, property!.PropertyType);
        Assert.True(property.CanWrite && property.SetMethod!.IsPublic, $"ForeignEventsState.{name} has no public setter (Contract: plain get/set).");
    }

    [Fact]
    public void Contract_A10_a_new_CityState_has_no_energy_crisis_no_forecast_and_0_months_left()
    {
        var events = new CityState().ForeignEvents;

        Assert.Equal("False False 0", $"{events.EnergyCrisis} {events.EnergyCrisisForecast} {events.EnergyCrisisMonthsLeft}");
    }

    [Fact]
    public void Contract_A10_the_three_members_read_back_what_a_host_writes()
    {
        var events = new ForeignEventsState { EnergyCrisis = true, EnergyCrisisForecast = true, EnergyCrisisMonthsLeft = -3 };

        Assert.Equal("True True -3", $"{events.EnergyCrisis} {events.EnergyCrisisForecast} {events.EnergyCrisisMonthsLeft}");
    }

    [Fact]
    public void Contract_ScheduleEnergyCrisis_is_a_public_static_void_method_of_CitySimulation_taking_a_city()
    {
        var method = typeof(CitySimulation).GetMethod("ScheduleEnergyCrisis", BindingFlags.Public | BindingFlags.Static, [typeof(CityState)]);

        Assert.True(method is not null, "CitySimulation has no public static ScheduleEnergyCrisis(CityState).");
        Assert.Equal(typeof(void), method!.ReturnType);
    }
}

/// <summary>Spec 058 AC-2 to AC-8, AC-11 to AC-15, AC-18, AC-19 and the edges of A2 to A4, A7, A8 and A10: the month step.</summary>
public class EnergyCrisisMonthStepTests
{
    // ---- AC-2 ----

    [Fact]
    public void AC2_after_ScheduleEnergyCrisis_the_forecast_is_true_at_once_and_energy_crisis_false()
    {
        var city = Energy.Crisis(new CityState());

        Assert.Equal("false true", Energy.Flags(city));
    }

    /// <summary>A7: scheduling sets the forecast and nothing else a snapshot sees.</summary>
    [Fact]
    public void AC2_A7_ScheduleEnergyCrisis_changes_no_other_value()
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
        });
        var before = City.Snapshot(city);
        var everything = FireClock.Everything(city);

        Energy.Crisis(city);

        Assert.Empty(City.AfterwardsProblems(before, city));
        Assert.Equal(
            everything.Replace("ForeignEvents.energy_crisis_forecast = false", "ForeignEvents.energy_crisis_forecast = true", StringComparison.Ordinal),
            FireClock.Everything(city));
        Assert.Equal(0, city.ForeignEvents.EnergyCrisisMonthsLeft);
    }

    [Fact]
    public void AC2_after_the_next_Step_energy_crisis_is_true_the_forecast_false_the_import_price_30_and_the_export_price_5()
    {
        var city = Energy.Step(Energy.Crisis(new CityState()));

        Assert.Equal("true false", Energy.Flags(city));
        Assert.Equal("30 5", string.Create(CultureInfo.InvariantCulture, $"{city.Economy.UtilityImportPrice} {city.Economy.UtilityExportPrice}"));
        Energy.Run(city, "AC-2 prices", false, "import Economy", "print(Economy.utility_import_price, Economy.utility_export_price)")
            .ShouldSucceedPrinting("30 5");
    }

    // ---- AC-3 ----

    [Theory]
    [InlineData(WorldEconomy.Boom, 39)]
    [InlineData(WorldEconomy.Recession, 21)]
    [InlineData(WorldEconomy.Normal, 30)]
    public void AC3_the_price_during_a_crisis_is_the_world_economys_price_doubled(WorldEconomy phase, double price)
    {
        var city = new CityState();
        CitySimulation.ScheduleWorldEconomy(city, phase);
        Energy.Crisis(city);

        Energy.Step(city);

        Assert.Equal("true false", Energy.Flags(city));
        Assert.Equal(price, city.Economy.UtilityImportPrice, 9);
    }

    /// <summary>A3: "At W1 of each of them, after the world economy has set the prices": a phase that changes during a crisis is doubled from then on.</summary>
    [Fact]
    public void AC3_A3_a_recession_that_starts_in_the_crisiss_second_month_makes_the_price_21()
    {
        var city = Energy.Step(Energy.Crisis(new CityState()));
        Assert.Equal(30, city.Economy.UtilityImportPrice, 9);

        CitySimulation.ScheduleWorldEconomy(city, WorldEconomy.Recession);
        Energy.Step(city);

        Assert.Equal("true false", Energy.Flags(city));
        Assert.Equal(21, city.Economy.UtilityImportPrice, 9);
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_the_crisis_lasts_6_month_steps_and_after_the_7th_the_price_is_15_again()
    {
        var city = Energy.Crisis(new CityState());

        var seen = Energy.Steps(city, 7);

        Assert.Equal(Energy.Expected(7, step => step <= 6 ? "true false 30" : "false false 15"), seen);
    }

    /// <summary>A3: the price is the world economy's price doubled at every W1, not the last price doubled again.</summary>
    [Fact]
    public void AC4_A3_the_price_does_not_compound_from_month_to_month()
    {
        var city = Energy.Crisis(new CityState());
        var prices = new List<double>();

        for (var step = 1; step <= 7; step++)
        {
            Energy.Step(city);
            prices.Add(city.Economy.UtilityImportPrice);
        }

        Assert.Equal([30.0, 30, 30, 30, 30, 30, 15], prices);
    }

    /// <summary>A4: nothing else changes: the other foreign prices, price_factor, immigrants and tourism_factor are the normal ones.</summary>
    [Fact]
    public void AC4_A4_during_a_crisis_every_other_foreign_value_is_unchanged()
    {
        var city = Energy.Step(Energy.Crisis(new CityState()));

        Assert.Equal("30 5 50 120 300", World.Prices(city));
        Assert.Equal(World.Normal, World.Printed(city));
    }

    /// <summary>A4: "The Charts window's Prices group shows the doubled import price like any price, with no new indicator."</summary>
    [Fact]
    public void AC4_A4_the_history_records_the_doubled_import_price_with_no_new_indicator()
    {
        var city = Energy.Step(Energy.Crisis(new CityState()));
        var history = new CityHistory();

        history.Record(city, 1, 1);

        Assert.Equal(18, CityHistory.Indicators.Count);
        Assert.DoesNotContain(CityHistory.Indicators, indicator => indicator.Key.Contains("energy", StringComparison.OrdinalIgnoreCase));
        Assert.Equal([30.0], history.Series("Economy.utility_import_price").ToArray());
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_W3_asks_the_source_once_for_1_to_100_as_the_last_draw_of_the_Step_after_I2s()
    {
        var draws = Energy.W3Answered(100);

        Energy.Step(new CityState(), draws);

        Assert.True(draws.Asked.SequenceEqual([.. Energy.Before, Energy.Chance]),
            $"Step 1 asked {draws.Shown}; expected the draws of before, {Energy.Show(Energy.Before)} (I2's three last), then W3's (1, 100).");
    }

    /// <summary>A2: W3 comes after W2 too (Step 11), and after Q3's strength draw: it is always the last draw.</summary>
    [Fact]
    public void AC5_A2_at_Step_11_W3_comes_after_W2_and_I2()
    {
        var city = new CityState();
        for (var step = 1; step <= 10; step++)
        {
            Energy.Step(city);
        }

        var draws = new Draws().Answer(1, 100, 100, 100, 100, 100, 100, 1);
        Energy.Step(city, draws);

        Assert.True(draws.Asked.SequenceEqual([Energy.HealthDemand, Energy.Chance, Energy.Chance, Energy.Chance, Energy.Chance, Energy.Chance, Energy.Chance]),
            $"Step 11 asked {draws.Shown}; expected (1, 5), Q3's, W2's, I2's three, then W3's (1, 100).");
        Assert.Equal("false true", Energy.Flags(city));
        Assert.Equal("WorldEconomy.NORMAL", World.Reads(city, "forecast"));
    }

    [Fact]
    public void AC5_A2_W3_comes_after_Q3s_strength_draw_and_I2s()
    {
        var draws = new Draws().Answer(1, 100, 1, 100, 100, 100, 1).Answer(1, 3, 2);
        var city = new CityState();

        Energy.Step(city, draws);

        Assert.True(draws.Asked.SequenceEqual([Energy.HealthDemand, Energy.Chance, (1, 3), Energy.Chance, Energy.Chance, Energy.Chance, Energy.Chance]),
            $"Step 1 asked {draws.Shown}; expected (1, 5), Q3's chance and strength, I2's three, then W3's (1, 100).");
        Assert.True(city.NaturalEvents.EarthquakeForecast, "Setup: Q3 answered 1 forecasts an earthquake.");
        Assert.Equal("false true", Energy.Flags(city));
    }

    [Fact]
    public void AC5_W3_answered_1_forecasts_a_crisis_that_starts_at_the_next_Step()
    {
        var city = new CityState();

        Energy.Step(city, Energy.W3Answered(1));
        Assert.Equal("false true 15", Energy.State(city));

        Energy.Step(city);
        Assert.Equal("true false 30", Energy.State(city));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(50)]
    [InlineData(100)]
    public void AC5_W3_answered_above_1_forecasts_nothing(int answer)
    {
        var city = new CityState();

        Energy.Step(city, Energy.W3Answered(answer));
        Assert.Equal("false false 15", Energy.State(city));

        Energy.Step(city);
        Assert.Equal("false false 15", Energy.State(city));
    }

    /// <summary>A2: the draw also picks up a crisis after one has ended: answered 1 at Step 7, a second crisis starts at Step 8.</summary>
    [Fact]
    public void AC5_A2_after_a_crisis_ends_W3_can_announce_the_next_one()
    {
        var city = Energy.Crisis(new CityState());
        Energy.Steps(city, 6);

        Energy.Step(city, Energy.W3Answered(1));
        Assert.Equal("false true 15", Energy.State(city));

        Energy.Step(city);
        Assert.Equal("true false 30", Energy.State(city));
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_after_a_crisis_Steps_1_to_6_ask_no_W3_draw_and_Step_7_asks_one_more_as_its_last()
    {
        var city = Energy.Crisis(new CityState());
        var problems = new List<string>();

        for (var step = 1; step <= 7; step++)
        {
            var draws = new Draws();
            Energy.Step(city, draws);
            (int, int)[] expected = step <= 6 ? Energy.Before : [.. Energy.Before, Energy.Chance];
            if (!draws.Asked.SequenceEqual(expected))
            {
                problems.Add($"Step {step} asked {draws.Shown}; expected {Energy.Show(expected)}.");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC6_after_a_crisis_W3_announced_its_6_months_ask_no_W3_draw_and_the_draw_returns_at_the_8th_Step()
    {
        var city = new CityState();
        var problems = new List<string>();

        var first = Energy.W3Answered(1);
        Energy.Step(city, first);
        if (!first.Asked.SequenceEqual([.. Energy.Before, Energy.Chance]))
        {
            problems.Add($"Step 1 asked {first.Shown}; expected {Energy.Show([.. Energy.Before, Energy.Chance])}.");
        }

        for (var step = 2; step <= 8; step++)
        {
            var draws = new Draws();
            Energy.Step(city, draws);
            (int, int)[] expected = step <= 7 ? Energy.Before : [.. Energy.Before, Energy.Chance];
            if (!draws.Asked.SequenceEqual(expected))
            {
                problems.Add($"Step {step} asked {draws.Shown}; expected {Energy.Show(expected)}.");
            }

            var state = Energy.State(city);
            var want = step <= 7 ? "true false 30" : "false false 15";
            if (state != want)
            {
                problems.Add($"After Step {step}: {state}; expected {want}.");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_during_a_crisis_buy_10_returns_true_and_leaves_a_budget_of_1000_at_700()
    {
        var city = Energy.Step(Energy.Crisis(new CityState()));
        Assert.Equal("true false 30", Energy.State(city));
        city.Economy.Budget = 1000;

        Energy.Run(city, "AC-7 crisis", false, "import Utilities", "print(Utilities.buy(10))").ShouldSucceedPrinting("true");

        Assert.Equal(700, city.Economy.Budget, 9);
    }

    [Fact]
    public void AC7_in_the_month_a_crisis_is_only_announced_by_the_host_buy_10_leaves_850()
    {
        var city = Energy.Step(new CityState());
        Energy.Crisis(city);
        Assert.Equal("false true 15", Energy.State(city));
        city.Economy.Budget = 1000;

        Energy.Run(city, "AC-7 announced", false, "import Utilities", "print(Utilities.buy(10))").ShouldSucceedPrinting("true");

        Assert.Equal(850, city.Economy.Budget, 9);
    }

    [Fact]
    public void AC7_in_the_month_W3_announced_a_crisis_buy_10_leaves_850()
    {
        var city = Energy.Step(new CityState(), Energy.W3Answered(1));
        Assert.Equal("false true 15", Energy.State(city));
        city.Economy.Budget = 1000;

        Energy.Run(city, "AC-7 W3 announced", false, "import Utilities", "print(Utilities.buy(10))").ShouldSucceedPrinting("true");

        Assert.Equal(850, city.Economy.Budget, 9);
    }

    /// <summary>The spec's example: a routine buys a month's utility at the usual price in the month the crisis is announced.</summary>
    [Fact]
    public void AC7_the_specs_example_buys_the_consumption_at_15_when_the_forecast_is_true()
    {
        var city = Energy.Step(City.Make(c => c.Housing.BuildingCount = 10));
        Energy.Crisis(city);
        city.Economy.Budget = 1000;
        var consumption = city.Utilities.Consumption;
        Assert.True(consumption > 0, "Setup: the city consumes no utility.");

        Energy.Run(city, "example", true,
                "import Utilities",
                "if ForeignEvents.energy_crisis_forecast:",
                "    print(Utilities.buy(Utilities.consumption))")
            .ShouldSucceedPrinting("true");

        Assert.Equal(1000 - consumption * 15, city.Economy.Budget, 9);
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_a_crisis_happens_in_a_run_that_never_imports_ForeignEvents()
    {
        var city = Energy.Step(Energy.Crisis(new CityState()));

        Energy.Run(city, "AC-8 no import", false, "import Economy", "print(Economy.utility_import_price)").ShouldSucceedPrinting("30");
    }

    // ---- AC-11, AC-12 (A8) ----

    /// <summary>AC-11: 10 houses (consumption 10), no plant, no storage, no order.</summary>
    private static CityState CoverCity(bool crisis, int storages = 0, double stored = 0)
    {
        var city = City.Make(c =>
        {
            c.Housing.BuildingCount = 10;
            c.Utilities.StorageCount = storages;
            c.Utilities.Stored = stored;
        });
        return crisis ? Energy.Crisis(city) : city;
    }

    [Fact]
    public void AC11_the_cover_is_paid_at_the_crisis_price_150_more_than_without_a_crisis()
    {
        var calm = Energy.Step(CoverCity(crisis: false));
        var crisis = Energy.Step(CoverCity(crisis: true));

        var problems = new List<string>();
        foreach (var (name, city) in new[] { ("without a crisis", calm), ("with a crisis", crisis) })
        {
            if (Math.Abs(city.Utilities.Imported - 10) > 1e-9)
            {
                problems.Add($"The city {name}: Utilities.Imported {Energy.N(city.Utilities.Imported)}; expected 10.");
            }
        }

        if (Math.Abs(crisis.Economy.Expenses - calm.Economy.Expenses - 150) > 1e-9)
        {
            problems.Add($"Economy.Expenses: {Energy.N(crisis.Economy.Expenses)} with a crisis, {Energy.N(calm.Economy.Expenses)} without; expected 150 more (10 x 30 against 10 x 15).");
        }

        if (Math.Abs(calm.Budget() - crisis.Budget() - 150) > 1e-9)
        {
            problems.Add($"Economy.Budget: {Energy.N(crisis.Budget())} with a crisis, {Energy.N(calm.Budget())} without; expected 150 less.");
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC12_storage_is_drawn_before_the_cover_and_the_crisis_city_pays_90_more()
    {
        var calm = Energy.Step(CoverCity(crisis: false, storages: 1, stored: 4));
        var crisis = Energy.Step(CoverCity(crisis: true, storages: 1, stored: 4));

        var problems = new List<string>();
        foreach (var (name, city) in new[] { ("without a crisis", calm), ("with a crisis", crisis) })
        {
            var seen = $"drawn {Energy.N(city.Utilities.Drawn)} imported {Energy.N(city.Utilities.Imported)} stored {Energy.N(city.Utilities.Stored)}";
            if (seen != "drawn 4 imported 6 stored 0")
            {
                problems.Add($"The city {name}: {seen}; expected drawn 4 imported 6 stored 0.");
            }
        }

        if (Math.Abs(crisis.Economy.Expenses - calm.Economy.Expenses - 90) > 1e-9)
        {
            problems.Add($"Economy.Expenses: {Energy.N(crisis.Economy.Expenses)} with a crisis, {Energy.N(calm.Economy.Expenses)} without; expected 90 more (6 x 30 against 6 x 15).");
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>
    /// A8: "utility bought with buy() is paid when bought, at the price of that moment, and arrives at the next E": two
    /// AC-11 cities after a normal Step, both with a crisis announced and budget 1000; one buys 10 units then (at 15: 850
    /// left). At the Step that starts the crisis both have imported 10, but only the other buys them as cover, at 30: it
    /// ends 150 below the one that bought ahead (300 of cover against 150 paid before).
    /// </summary>
    [Fact]
    public void AC12_A8_utility_bought_in_the_announced_month_costs_15_and_spares_the_cover_at_30()
    {
        var bought = Energy.Crisis(Energy.Step(CoverCity(crisis: false)));
        var waited = Energy.Crisis(Energy.Step(CoverCity(crisis: false)));
        bought.Economy.Budget = 1000;
        waited.Economy.Budget = 1000;

        Energy.Run(bought, "A8 buy", false, "import Utilities", "print(Utilities.buy(10))").ShouldSucceedPrinting("true");
        Assert.Equal(850, bought.Economy.Budget, 9);

        Energy.Step(bought);
        Energy.Step(waited);

        Assert.Equal("true false 30", Energy.State(bought));
        Assert.Equal(10, bought.Utilities.Imported, 9);
        Assert.Equal(10, waited.Utilities.Imported, 9);
        Assert.Equal(waited.Economy.Budget + 150, bought.Economy.Budget, 9);
    }

    // ---- AC-13 ----

    [Fact]
    public void AC13_with_chance_events_off_24_Steps_ask_no_W3_draw_and_forecast_nothing()
    {
        var city = City.Make(c => c.ChanceEventsOn = false);
        var problems = new List<string>();

        for (var step = 1; step <= 24; step++)
        {
            var draws = new Draws().Answer(1, 100, Enumerable.Repeat(1, 10).ToArray());
            Energy.Step(city, draws);
            if (!draws.Asked.SequenceEqual(Energy.BeforeOff))
            {
                problems.Add($"Step {step} asked {draws.Shown}; expected only {Energy.Show(Energy.BeforeOff)}.");
            }

            if (Energy.Flags(city) != "false false")
            {
                problems.Add($"After Step {step}: {Energy.Flags(city)}; expected false false.");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC13_with_chance_events_off_a_crisis_the_host_schedules_still_starts_and_runs_its_6_months()
    {
        var city = Energy.Crisis(City.Make(c => c.ChanceEventsOn = false));

        var seen = Energy.Steps(city, 7);

        Assert.Equal(Energy.Expected(7, step => step <= 6 ? "true false 30" : "false false 15"), seen);
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_a_failed_city_with_a_crisis_scheduled_changes_nothing_and_draws_nothing()
    {
        var city = City.Make(c =>
        {
            c.Economy.Failed = true;
            c.Economy.UtilityImportPrice = 15;
        });
        Energy.Crisis(city);
        var source = new Debt.Debt.NoDraws();

        new CitySimulation(source).Step(city);

        Assert.Equal("false true 15", Energy.State(city));
        Assert.Equal(0, source.Calls);
        Assert.Equal(0, city.ForeignEvents.EnergyCrisisMonthsLeft);
    }

    // ---- AC-15 (A7) ----

    [Fact]
    public void AC15_a_crisis_scheduled_again_after_the_4th_Step_restarts_it_at_the_next_Step()
    {
        var city = Energy.Crisis(new CityState());
        var seen = Energy.Steps(city, 4).ToList();
        Energy.Crisis(city);
        Assert.Equal("true true", Energy.Flags(city));

        for (var step = 5; step <= 11; step++)
        {
            Energy.Step(city);
            seen.Add($"{step}: {Energy.State(city)}");
        }

        Assert.Equal(Energy.Expected(11, step => step <= 10 ? "true false 30" : "false false 15"), seen.ToArray());
    }

    [Fact]
    public void AC15_ScheduleEnergyCrisis_with_a_null_city_throws_ArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => CitySimulation.ScheduleEnergyCrisis(null!));

    // ---- AC-18 (A10) ----

    [Fact]
    public void AC18_the_months_left_count_is_5_after_the_Step_that_starts_a_crisis_and_0_after_its_6th()
    {
        var city = Energy.Crisis(new CityState());
        var left = new List<int>();

        for (var step = 1; step <= 8; step++)
        {
            Energy.Step(city);
            left.Add(city.ForeignEvents.EnergyCrisisMonthsLeft);
        }

        Assert.Equal([5, 4, 3, 2, 1, 0, 0, 0], left.ToArray());
    }

    [Fact]
    public void AC18_a_host_writing_2_months_left_gets_a_crisis_for_Steps_1_and_2_without_a_forecast()
    {
        var city = new CityState();
        city.ForeignEvents.EnergyCrisisMonthsLeft = 2;

        var seen = Energy.Steps(city, 3);

        Assert.Equal(Energy.Expected(3, step => step <= 2 ? "true false 30" : "false false 15"), seen);
    }

    [Fact]
    public void AC18_a_host_writing_minus_3_months_left_starts_no_crisis()
    {
        var city = new CityState();
        city.ForeignEvents.EnergyCrisisMonthsLeft = -3;

        var seen = Energy.Steps(city, 2);

        Assert.Equal(Energy.Expected(2, _ => "false false 15"), seen);
        Assert.Equal(0, city.ForeignEvents.EnergyCrisisMonthsLeft);
    }

    [Fact]
    public void AC18_a_host_writing_int_MaxValue_months_left_gets_a_crisis_of_6_Steps_over_after_the_7th()
    {
        var city = new CityState();
        city.ForeignEvents.EnergyCrisisMonthsLeft = int.MaxValue;

        var seen = Energy.Steps(city, 7);

        Assert.Equal(Energy.Expected(7, step => step <= 6 ? "true false 30" : "false false 15"), seen);
    }

    [Fact]
    public void AC18_a_host_writing_EnergyCrisis_true_with_the_count_at_0_gets_false_and_15_after_the_next_Step()
    {
        var city = new CityState();
        city.ForeignEvents.EnergyCrisis = true;

        Energy.Step(city);

        Assert.Equal("false false 15", Energy.State(city));
    }

    /// <summary>A10: W3 draws only when no crisis runs or is announced: a host's count of 2 runs without a W3 draw in its two months.</summary>
    [Fact]
    public void AC18_A10_a_crisis_a_host_starts_through_the_count_asks_no_W3_draw_while_it_runs()
    {
        var city = new CityState();
        city.ForeignEvents.EnergyCrisisMonthsLeft = 2;
        var asked = new List<string>();

        for (var step = 1; step <= 3; step++)
        {
            var draws = new Draws();
            Energy.Step(city, draws);
            asked.Add(draws.Shown);
        }

        Assert.Equal([Energy.Show(Energy.Before), Energy.Show(Energy.Before), Energy.Show([.. Energy.Before, Energy.Chance])], asked.ToArray());
    }

    // ---- AC-19 ----

    [Fact]
    public void AC19_scheduling_twice_before_a_Step_is_the_same_as_once()
    {
        var city = Energy.Crisis(Energy.Crisis(new CityState()));
        Assert.Equal("false true", Energy.Flags(city));

        Energy.Step(city);
        Assert.Equal(5, city.ForeignEvents.EnergyCrisisMonthsLeft);
        var seen = new List<string> { $"1: {Energy.State(city)}" };
        for (var step = 2; step <= 7; step++)
        {
            Energy.Step(city);
            seen.Add($"{step}: {Energy.State(city)}");
        }

        Assert.Equal(Energy.Expected(7, step => step <= 6 ? "true false 30" : "false false 15"), seen.ToArray());
    }
}

internal static class EnergyCityExtensions
{
    public static double Budget(this CityState city) => city.Economy.Budget;
}
