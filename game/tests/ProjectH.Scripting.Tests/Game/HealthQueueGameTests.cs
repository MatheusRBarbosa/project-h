using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests.Game;

// Spec 018 - Health queue and happiness. The month step (AC-1 to AC-10, AC-14) and Tuning (AC-13) are tested in
// Simulation/HealthQueueTests.cs, the script side (AC-11, AC-12) in CityModules/HealthModuleTests.cs, with the description
// table of spec 009 (CodeAssistance/DescriptionsTests.cs). The Godot side is checked as described in GodotProject.cs;
// every Godot run there has a temporary user data folder, never the player's user:// folder.
//
// Where each criterion is checked:
// - AC-15 [Scriptable]: HealthQueueGameTests below (game/tests/godot/spec018_health_queue.gd), plus the updated lists of
//   spec 007's, 011's, 015's, 016's and 017's checks, which now name HealthRooms, HealthTreatmentRate, rooms and
//   treatment_rate.
// - AC-17 [Build]: spec 011 AC-1's tests in SandboxAndEditorWindowTests and MacosLookAndCaretTests, plus `dotnet build`
//   and the headless `--build-solutions`.
// - AC-18 [Review]: HealthQueueFilesTests below guards what a file search and the types can show; the rest is a
//   reviewer's reading.
//
// Changes to earlier specs applied here: hire_staff() needs a free hospital job and someone out of work, so spec 006 AC-3
// and AC-8 (ReadingTests, MethodsTests), the spec 006 M6 verify check (VerifyGapsTests) and the Godot checks of spec 007
// AC-8 and spec 008 that expect hire_staff() to succeed give the city a hospital and people. Staff above the hospitals'
// jobs now leave at the month step (rule 1), so spec 007 AC-7 and spec 011 AC-5, which read operational_cost after a month
// with 2 staff, give the city one hospital. The values the step now computes (Health demand, rooms, treatment rate,
// waiting time, unattended patients, Population happiness) join MONTH_STEP_PROPERTIES in checks.gd.
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-16 [Look]: with 100 people and no hospital, watch the Health box's unattended_patients and waiting_time rise every
//   month and Population happiness fall; then apply code that builds a hospital and hires five staff (with enough
//   budget, e.g. `import Health` / `Health.expand()` / five `Health.hire_staff()` in a loop guarded by staff_count < 5),
//   and over the next months the queue shrinks and happiness climbs back towards 100.

/// <summary>
/// Spec 018 AC-15: what the criterion says about the running game. Every test that is a single <c>Check()</c> is one
/// check of <c>game/tests/godot/spec018_health_queue.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class HealthQueueGameTests
{
    private const string CheckScript = "res://tests/godot/spec018_health_queue.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC15_a_month_with_100_people_and_no_hospital_fills_the_queue_and_happiness_follows() => Check();
    [Fact] public void AC15_City_exports_HealthRooms_and_HealthTreatmentRate_in_the_Health_group() => Check();
    [Fact] public void AC15_HealthRooms_and_HealthTreatmentRate_read_and_write_the_city() => Check();
    [Fact] public void AC15_the_Health_box_lists_rooms_and_treatment_rate() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => GameClockBarTests.ShouldShowEveryCheck(typeof(HealthQueueGameTests), CheckScript);
}

/// <summary>
/// Spec 018 AC-18 [Review]: "The queue and rooms live in HealthState, Godot-free; all draws go through the IRandomSource
/// given to CitySimulation." The parts the types and a file search can show. No Godot needed.
/// </summary>
public class HealthQueueFilesTests
{
    [Fact]
    public void AC18_the_queue_and_the_rooms_are_lists_of_Patient_on_HealthState_in_Scripting()
    {
        var queue = typeof(HealthState).GetProperty(nameof(HealthState.Queue));
        var inRooms = typeof(HealthState).GetProperty(nameof(HealthState.InRooms));

        Assert.Equal(typeof(List<Patient>), queue?.PropertyType);
        Assert.Equal(typeof(List<Patient>), inRooms?.PropertyType);
        Assert.Equal("ProjectH.Scripting", typeof(Patient).Assembly.GetName().Name);
        Assert.Equal("ProjectH.Scripting.API", typeof(Patient).Namespace);
    }

    /// <summary>No randomness of its own in Scripting: no System.Random, no Random.Shared, no Guid or clock used as a seed.</summary>
    [Fact]
    public void AC18_Scripting_draws_no_random_number_of_its_own()
    {
        var pattern = new Regex(@"\bnew\s+(System\.)?Random\s*\(|\bRandom\.Shared\b|\bSystem\.Random\b|\bRandomNumberGenerator\b|\bGuid\.NewGuid\b");
        var found = new List<string>();
        foreach (var file in GameFiles.FilesUnder("Scripting").Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                     && !file.Contains("/obj/", StringComparison.Ordinal) && !file.Contains("/bin/", StringComparison.Ordinal)))
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                var text = lines[index].TrimStart();
                if (!text.StartsWith("//", StringComparison.Ordinal) && pattern.IsMatch(text))
                {
                    found.Add($"game/{file}:{index + 1}: {text}");
                }
            }
        }

        Assert.True(found.Count == 0, "Scripting draws random numbers outside the IRandomSource given to CitySimulation:\n  " + string.Join("\n  ", found));
    }

    /// <summary>The Godot side does not simulate health: it never touches the patient lists.</summary>
    [Fact]
    public void AC18_the_Godot_side_does_not_touch_the_patient_lists()
    {
        var pattern = new Regex(@"\.\s*(Queue|InRooms)\b|\bnew\s+Patient\s*\(");
        var found = new List<string>();
        foreach (var folder in new[] { "UI", "Stages", "Entities" })
        {
            foreach (var file in GameFiles.FilesUnder(folder).Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
            {
                var lines = File.ReadAllLines(GameFiles.PathOf(file));
                for (var index = 0; index < lines.Length; index++)
                {
                    var text = lines[index].TrimStart();
                    if (!text.StartsWith("//", StringComparison.Ordinal) && pattern.IsMatch(text))
                    {
                        found.Add($"game/{file}:{index + 1}: {text}");
                    }
                }
            }
        }

        Assert.True(found.Count == 0, "The Godot side works on the health queue itself; the rules belong to CitySimulation:\n  " + string.Join("\n  ", found));
    }
}
