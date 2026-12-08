using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 055 - A gentle start. The criterion about the game, AC-17 (E2, E3):
// - "Sandbox.tscn and CityStage.tscn save PopulationHappiness 50": read from the scene files below.
// - "On the City stage (chance events off, D-171), after the first month step, the Modules panel shows happiness 50, needs 0
//   and next_need_at 150, and needed false under Health": checks of game/tests/godot/spec055_gentle_start.gd, with the
//   launch value (E2: "the starting city shows 50 from launch").
// - E3, the new rows in the Modules panel, in the sandbox's boxes and in the editor on its own (a new CityState's values):
//   spec 007's AC-14 and spec 011's AC-6 C4 and AC-8 checks, restated by this spec (CityNodeAndModulesPanelTests,
//   SandboxAndEditorWindowTests).
// The Scripting criteria are in Needs/.
//
// What no test here judges (a person's check): launching the game, the Population box shows happiness 50, and the new rows
// (needs, next_need_at, needed, happiness_bonus) sit in their module's box, which scrolls when its rows do not fit (spec 039
// G3), with the 4 x 5 grid of boxes unchanged.

/// <summary>Spec 055 AC-17. The tests that are a single <c>Check()</c> are checks of <c>game/tests/godot/spec055_gentle_start.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class GentleStartGameTests
{
    private const string CheckScript = "res://tests/godot/spec055_gentle_start.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC17_on_launch_the_City_stage_shows_happiness_50() => Check();
    [Fact] public void AC17_after_the_first_month_step_the_panel_shows_happiness_50_needs_0_next_need_at_150_and_Health_needed_false() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(GentleStartGameTests), CheckScript);

    [Fact]
    public void The_gentle_start_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 055 AC-17 and E2: the saved inspector value of both stages, read from the scene files.</summary>
public class GentleStartSceneTests
{
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC17_E2_the_stage_saves_PopulationHappiness_50(string scene)
    {
        var path = GameFiles.PathOf(scene);
        Assert.True(File.Exists(path), $"game/{scene} does not exist.");

        var saved = File.ReadAllLines(path)
            .Select(line => Regex.Match(line, @"^PopulationHappiness\s*=\s*(\S+)\s*$"))
            .Where(match => match.Success)
            .Select(match => match.Groups[1].Value)
            .ToArray();

        Assert.True(saved.Length == 1 && double.TryParse(saved[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value) && value == 50,
            $"game/{scene} saves PopulationHappiness as [{string.Join(", ", saved)}]; spec 055 E2: 50 (was 80).");
    }
}
