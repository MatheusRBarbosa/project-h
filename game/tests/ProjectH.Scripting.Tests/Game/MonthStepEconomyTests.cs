using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Game;

// Spec 016 - The month step: jobs, production, shops and money. The step (AC-1 to AC-14) is tested on CitySimulation in
// Simulation/CitySimulationTests.cs, Tuning (AC-15) in Simulation/TuningTests.cs, SeededRandom (AC-16) in
// Simulation/SeededRandomTests.cs, the script variables (AC-17, AC-18) in CityModules/EconomyVariablesTests.cs with the
// description table of spec 009 (CodeAssistance/DescriptionsTests.cs). The Godot side is checked in the two ways
// described in GodotProject.cs; every Godot run there has a temporary user data folder, never the player's user:// folder.
//
// Where each criterion is checked:
// - AC-19, AC-20, AC-21, AC-21b: MonthStepEconomyTests (spec016_month_step.gd). AC-21 also through the updated lists of
//   spec 007's and spec 011's checks (CityNodeAndModulesPanelTests, SandboxAndEditorWindowTests), which now name the
//   three new properties and variables.
// - AC-23 [Build]: spec 011 AC-1's tests in SandboxAndEditorWindowTests and MacosLookAndCaretTests, plus `dotnet build`
//   and the headless `--build-solutions`.
// - AC-24 [Review]: MonthStepEconomyFilesTests below guards what a file search can see.
//
// Changes to earlier specs applied here: spec 012 AC-15 is removed (GameClockBarTests, spec012_clock_bar.gd); spec 015
// AC-16 and spec 007 AC-8 no longer require the values the step computes to stay put (MONTH_STEP_PROPERTIES in checks.gd).
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-22 [Look]: set %City to city B, watch a few months without applying code; jobs, production, revenue and budget
//   move as in AC-2 (20/4, 40/8, 40/10 jobs; budget 1600, 2980, 4380) and the boxes follow every 10 seconds.
// - AC-24: that the Godot side "only calls Step and the routine" beyond what the file guards below can see.

/// <summary>
/// Spec 016: what the criteria say about the running game. Every test that is a single <c>Check()</c> is one check of
/// <c>game/tests/godot/spec016_month_step.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class MonthStepEconomyTests
{
    private const string CheckScript = "res://tests/godot/spec016_month_step.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-19, AC-20 ---

    [Fact] public void AC19_a_month_changes_the_city_as_the_step_says() => Check();
    [Fact] public void AC19_each_month_that_begins_runs_the_step_once() => Check();
    [Fact] public void AC19_no_step_runs_before_a_month_begins() => Check();
    [Fact] public void AC20_the_applied_code_sees_the_city_after_the_step() => Check();

    // --- AC-21, AC-21b ---

    [Fact] public void AC21_City_exports_the_three_new_properties_last_in_their_module_group() => Check();
    [Fact] public void AC21_the_new_properties_read_and_write_the_city() => Check();
    [Fact] public void AC21_the_module_boxes_list_the_new_variables_under_their_modules() => Check();
    [Fact] public void AC21_the_modules_panel_lists_the_new_variables_under_their_modules() => Check();
    // Extended by spec 022 AC-4 (the three tax rates at 5); DefaultTaxRateGameTests runs the same check under AC-4.
    [Fact] public void AC21b_the_saved_sandbox_city_has_20_houses_a_budget_of_10000_100_people_and_tax_rates_of_5() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => GameClockBarTests.ShouldShowEveryCheck(typeof(MonthStepEconomyTests), CheckScript);
}

/// <summary>
/// Spec 016 AC-24 [Review] and the Contract's Godot line: the parts a file search can see. No Godot needed. Comment lines
/// are left out. The placement guards hold from RED on (the stubs are in place); the wiring test fails until the sandbox
/// owns a CitySimulation.
/// </summary>
public class MonthStepEconomyFilesTests
{
    private static readonly string[] GodotSideFolders = ["UI", "Stages", "Entities"];

    [Theory]
    [InlineData(typeof(CitySimulation), "CitySimulation")]
    [InlineData(typeof(Tuning), "Tuning")]
    [InlineData(typeof(IRandomSource), "IRandomSource")]
    [InlineData(typeof(SeededRandom), "SeededRandom")]
    public void AC24_the_simulation_types_live_in_Scripting_Simulation(Type type, string name)
    {
        Assert.True(File.Exists(GameFiles.PathOf($"Scripting/Simulation/{name}.cs")), $"game/Scripting/Simulation/{name}.cs does not exist.");
        Assert.Equal("ProjectH.Scripting.Simulation", type.Namespace);
        Assert.Equal("ProjectH.Scripting", type.Assembly.GetName().Name);
    }

    /// <summary>
    /// Contract: "The sandbox owns one CitySimulation, made at launch with a SeededRandom". In scope: the sandbox runs Step.
    /// </summary>
    [Fact]
    public void AC24_the_Godot_side_makes_a_CitySimulation_with_a_SeededRandom_and_calls_Step()
    {
        var problems = new List<string>();
        if (Matches(new Regex(@"\bnew\s+CitySimulation\b|\bCitySimulation\s*\("), GodotSideFolders).Count == 0)
        {
            problems.Add("Nothing on the Godot side (UI, Stages, Entities) makes a CitySimulation.");
        }

        if (Matches(new Regex(@"\bSeededRandom\b"), GodotSideFolders).Count == 0)
        {
            problems.Add("Nothing on the Godot side makes a SeededRandom for the simulation.");
        }

        if (Matches(new Regex(@"\.\s*Step\s*\("), GodotSideFolders).Count == 0)
        {
            problems.Add("Nothing on the Godot side calls Step.");
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>The one Godot-side file that may read Tuning.DefaultTaxRate (spec 016 AC-24 as amended by spec 022).</summary>
    private const string DefaultTaxRateReader = "Entities/City/CityNode.cs";

    private const string TuningOnTheGodotSide =
        "only Entities/City/CityNode.cs may read Tuning.DefaultTaxRate (spec 022); no other Tuning member on the Godot side.";

    /// <summary>
    /// "The Godot side only calls Step and the routine": it reads none of the simulation's constants, except
    /// Tuning.DefaultTaxRate (amended by spec 022).
    /// </summary>
    [Fact]
    public void AC24_the_Godot_side_uses_no_Tuning_constant_but_DefaultTaxRate()
    {
        var found = Matches(new Regex(@"\bTuning\s*\.(?!\s*DefaultTaxRate\b)"), GodotSideFolders);

        Assert.True(found.Count == 0, "The Godot side reads simulation constants: " + TuningOnTheGodotSide + "\n" + Lines(found));
    }

    /// <summary>Spec 022's exception to AC-24 holds for CityNode.cs only. CityNode.cs is not required to read it.</summary>
    [Fact]
    public void AC24_only_CityNode_reads_Tuning_DefaultTaxRate_on_the_Godot_side()
    {
        // Each match is "game/<path>:<line>: <text>"; the paths under game/ hold no colon.
        var elsewhere = Matches(new Regex(@"\bTuning\s*\.\s*DefaultTaxRate\b"), GodotSideFolders)
            .Where(match => !match[..match.IndexOf(':')].EndsWith(DefaultTaxRateReader, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.True(elsewhere.Count == 0, "Tuning.DefaultTaxRate is read outside CityNode.cs: " + TuningOnTheGodotSide + "\n" + Lines(elsewhere));
    }

    /// <summary>
    /// "No number of section 8 appears in the step's code other than through Tuning." The values spec 016's rules use,
    /// except 0, 1 and 100, which also appear as plain arithmetic (100 for a percentage). The rest is the reviewer's.
    /// </summary>
    [Fact]
    public void AC24_the_step_writes_no_section_8_number_itself()
    {
        var literal = new Regex(@"(?<![\w.])(0?\.5|4|5|10|20|30|50|120|150|300)(\.0+)?[dDmMfF]?(?![\w.])");
        var found = Matches(literal, ["Scripting/Simulation/CitySimulation.cs"], allowFiles: true);

        Assert.True(found.Count == 0, "CitySimulation writes numbers of docs/modules.md section 8 itself instead of through Tuning:\n" + Lines(found));
    }

    private static List<string> Matches(Regex pattern, string[] paths, bool allowFiles = false)
    {
        var found = new List<string>();
        var files = paths.SelectMany(path => allowFiles && File.Exists(GameFiles.PathOf(path)) ? [path] : GameFiles.FilesUnder(path))
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase));
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                var text = lines[index].TrimStart();
                if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
                    || text.StartsWith('#') || text.StartsWith(';'))
                {
                    continue;
                }

                // A comment at the end of a line is not code either.
                var code = lines[index];
                var comment = code.IndexOf("//", StringComparison.Ordinal);
                if (comment >= 0)
                {
                    code = code[..comment];
                }

                foreach (Match match in pattern.Matches(code))
                {
                    found.Add($"game/{file}:{index + 1}: {match.Value}");
                }
            }
        }

        return found;
    }

    private static string Lines(List<string> found) => string.Join("\n", found.Select(line => "  " + line));
}
