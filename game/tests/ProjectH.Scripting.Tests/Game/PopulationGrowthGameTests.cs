using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 019 - Population growth and housing. The month step (AC-1 to AC-9) and Tuning (AC-11) are tested in
// Simulation/PopulationGrowthTests.cs, the script side (AC-10) in CityModules/HousingAvailabilityTests.cs, with the
// description table of spec 009 (CodeAssistance/DescriptionsTests.cs). The Godot side is checked as described in
// GodotProject.cs; every Godot run there has a temporary user data folder, never the player's user:// folder.
//
// Where each criterion is checked:
// - AC-12 [Scriptable]: PopulationGrowthGameTests below (game/tests/godot/spec019_population_growth.gd), plus the updated
//   lists of spec 007's, 009's, 011's, 015's, 016's, 017's and 018's checks, which now name HousingAvailability and
//   availability (spec 007's AC5 and AC31 check its inspector limits: a whole value from 0 to the largest int).
// - AC-13 [Look]: its one judgeable part (the saved city keeps its 100 people at the first month) is a check below.
// - AC-14 [Build]: spec 011 AC-1's tests in SandboxAndEditorWindowTests and MacosLookAndCaretTests, plus `dotnet build`
//   and the headless `--build-solutions`.
// - AC-15 [Review]: PopulationGrowthFilesTests below guards what a file search can show; spec 016's AC24 tests (no
//   section 8 number written in CitySimulation, no Tuning on the Godot side) keep holding. The rest is a reviewer's
//   reading.
//
// Changes to earlier specs applied here: the values M1, M9, M10 and M11 compute (Population count and growth, Housing
// capacity, availability and demand) join MONTH_STEP_PROPERTIES in checks.gd, so spec 015 AC-16 and spec 007 AC-8 no
// longer require them to stay put. Spec 007 AC-16 and spec 011 AC-10, which set PopulationCount to 9 and let a month
// pass, set PopulationGrowth to 0 and keep 20 houses, so the 9 people stay (as the spec's first change does for the
// checks that step a city more than once).
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-13 [Look]: launch with the saved scene (100 people, 20 houses) and watch a few months: the population stays at 100
//   and Housing.demand rises with the forecast growth. Set HousingBuildingCount to 0 in the inspector before launching:
//   the Population box shows count 0 after the first month. Apply code such as
//   `import Housing` / `if Housing.demand > 50 and Housing.expand():` / `    print("built")` (with a budget for it):
//   newcomers arrive every month, Population.growth shows next month's arrivals, and the count stops at
//   5 x building_count.

/// <summary>
/// Spec 019 AC-12 (and the judgeable part of AC-13): what the criteria say about the running game. Every test that is a
/// single <c>Check()</c> is one check of <c>game/tests/godot/spec019_population_growth.gd</c>, with the same name; the
/// check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class PopulationGrowthGameTests
{
    private const string CheckScript = "res://tests/godot/spec019_population_growth.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC12_a_month_with_100_people_and_no_houses_empties_the_city_and_forecasts_5_settlers() => Check();
    [Fact] public void AC12_City_exports_HousingAvailability_last_in_the_Housing_group() => Check();
    [Fact] public void AC12_HousingAvailability_reads_and_writes_the_city() => Check();
    [Fact] public void AC12_the_Housing_box_lists_availability() => Check();
    [Fact] public void AC13_the_saved_sandbox_city_keeps_its_100_people_at_the_first_month() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => GameClockBarTests.ShouldShowEveryCheck(typeof(PopulationGrowthGameTests), CheckScript);
}

/// <summary>
/// Spec 019 AC-15 [Review]: "The rules use Tuning; Godot-free." The parts a file search can show. No Godot needed.
/// Comment lines and end-of-line comments are left out.
/// </summary>
public class PopulationGrowthFilesTests
{
    private const string Step = "Scripting/Simulation/CitySimulation.cs";

    /// <summary>The three constants of the new rules (AC-11) are what the step reads.</summary>
    [Theory]
    [InlineData("PeoplePerHouse")]
    [InlineData("Settlers")]
    [InlineData("MaxGrowthRate")]
    public void AC15_the_step_reads_the_constant_from_Tuning(string name)
    {
        var uses = new Regex(@"\bTuning\s*\.\s*" + name + @"\b");

        Assert.True(CodeLines(Step).Any(line => uses.IsMatch(line)), $"game/{Step} does not read Tuning.{name}.");
    }

    /// <summary>
    /// "No number of section 8 appears in the step's code other than through Tuning" (spec 016 AC-24), for MaxGrowthRate's
    /// 0.1, which spec 016's guard does not list. (Its 5s are already in that guard.)
    /// </summary>
    [Fact]
    public void AC15_the_step_writes_no_growth_rate_itself()
    {
        var literal = new Regex(@"(?<![\w.])0?\.10*[dDmMfF]?(?![\w.])");
        var found = CodeLines(Step).Where(line => literal.IsMatch(line)).ToArray();

        Assert.True(found.Length == 0, $"game/{Step} writes 0.1 itself instead of Tuning.MaxGrowthRate:\n  " + string.Join("\n  ", found));
    }

    /// <summary>The CityState the step works on stays Godot-free: Scripting references no Godot assembly.</summary>
    [Fact]
    public void AC15_Scripting_references_no_Godot_assembly()
    {
        var references = typeof(ProjectH.Scripting.Simulation.CitySimulation).Assembly.GetReferencedAssemblies().Select(name => name.Name ?? "");

        Assert.DoesNotContain(references, name => name.StartsWith("Godot", StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<string> CodeLines(string file)
    {
        foreach (var raw in File.ReadAllLines(GameFiles.PathOf(file)))
        {
            var text = raw.TrimStart();
            if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith("///", StringComparison.Ordinal) || text.StartsWith('*'))
            {
                continue;
            }

            var comment = raw.IndexOf("//", StringComparison.Ordinal);
            yield return comment >= 0 ? raw[..comment] : raw;
        }
    }
}
