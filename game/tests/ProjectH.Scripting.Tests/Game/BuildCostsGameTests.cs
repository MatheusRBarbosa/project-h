using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 017 - Build costs: expand() spends the budget. The [xUnit] criteria (AC-1 to AC-10) and what a file search can see
// of AC-13 are in CityModules/BuildCostsTests.cs. The Godot side is checked as described in GodotProject.cs; every Godot
// run there has a temporary user data folder, never the player's user:// folder.
//
// Where each criterion is checked:
// - AC-11 [Scriptable]: BuildCostsGameTests below (game/tests/godot/spec017_build_costs.gd), plus the updated lists of
//   spec 007's, 009's and 011's checks, which now name build_cost and its value.
// - AC-12 [Build]: spec 011 AC-1's tests in SandboxAndEditorWindowTests and MacosLookAndCaretTests, plus `dotnet build`
//   and the headless `--build-solutions`.
// - AC-13 [Review]: BuildCostsTests.AC13_* guards what a file search can see; the rest is a reviewer's reading.
//
// Changes to earlier specs applied here: the checks of spec 007 (AC-8, AC-9, AC-14, AC-16), spec 008, spec 009 (the
// Housing entries and expand's description), spec 011 (AC-5, AC-6 C4, AC-8, AC-10) and spec 015 (AC-12 to AC-14) give
// %City the money for every Housing.expand() they expect to succeed, and list build_cost where they list every variable.

/// <summary>
/// Spec 017 AC-11: what the criterion says about the running game. Every test that is a single <c>Check()</c> is one
/// check of <c>game/tests/godot/spec017_build_costs.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class BuildCostsGameTests
{
    private const string CheckScript = "res://tests/godot/spec017_build_costs.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC11_in_the_sandbox_the_first_house_is_paid_and_the_second_refused() => Check();
    [Fact] public void AC11_the_Housing_box_lists_build_cost_with_500() => Check();
    [Fact] public void AC11_B5_each_box_of_a_module_with_buildings_lists_build_cost_last_with_its_cost() => Check();
    [Fact] public void AC11_B5_the_modules_panel_lists_build_cost_with_its_cost() => Check();
    [Fact] public void AC11_B5_City_exports_no_build_cost() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => GameClockBarTests.ShouldShowEveryCheck(typeof(BuildCostsGameTests), CheckScript);
}
