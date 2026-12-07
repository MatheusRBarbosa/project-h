using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 022 - Default tax rate of 5 %. Tuning (AC-1) and the unchanged Scripting city (AC-2) are tested in
// Simulation/DefaultTaxRateTests.cs. The Godot side is checked as described in GodotProject.cs; every Godot run there has a
// temporary user data folder, never the player's user:// folder.
//
// Where each criterion is checked:
// - AC-3 [Scriptable], with T2 (the inspector's revert value): DefaultTaxRateGameTests below
//   (game/tests/godot/spec022_default_tax_rate.gd). State.Economy is not reachable from a check, so a node made from the
//   script is put in a copy of the sandbox as %City, and the module boxes and the applied code, which both read its State,
//   must see 5.
// - AC-4 [Scriptable]: spec 016's AC-21b check, extended with the three rates (spec016_month_step.gd); run again below
//   under AC-4's name.
// - AC-5 [Scriptable]: DefaultTaxRateGameTests below.
// - AC-6 [Look]: its one judgeable part (the sandbox as loaded shows the three rates at 5 in the Economy box) is a check below.
// - AC-7 [Build]: spec 011 AC-1's tests in SandboxAndEditorWindowTests and MacosLookAndCaretTests.
//
// What no test here can judge, and stays a person's check:
// - AC-6 [Look]: in the Godot editor select City in Sandbox.tscn: the three tax rates show 5. Set one to 12 and press its
//   revert arrow: it goes back to 5. Launch the game: the Economy box shows housing_tax_rate 5, commercial_tax_rate 5,
//   industry_tax_rate 5.

/// <summary>
/// Spec 022 AC-3, AC-4, AC-5 and the judgeable part of AC-6. Every test that is a single <c>Check()</c> is one check of
/// <c>game/tests/godot/spec022_default_tax_rate.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class DefaultTaxRateGameTests
{
    private const string CheckScript = "res://tests/godot/spec022_default_tax_rate.gd";
    private const string MonthStepScript = "res://tests/godot/spec016_month_step.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-3: a new City node ---

    [Fact] public void AC3_a_City_node_made_from_its_script_has_the_three_tax_rates_at_5() => Check();
    [Fact] public void AC3_every_other_exported_value_of_a_new_City_node_is_0() => Check();
    [Fact] public void AC3_the_State_of_a_new_City_node_holds_the_three_rates_at_5_as_the_boxes_show_them() => Check();
    [Fact] public void AC3_the_State_of_a_new_City_node_holds_the_three_rates_at_5_as_the_applied_code_reads_them() => Check();
    [Fact] public void AC3_T2_the_inspector_reverts_the_three_tax_rates_to_5() => Check();

    // --- AC-4: the sandbox's starting city (spec 016 AC-21b, extended) ---

    [Fact]
    public void AC4_the_saved_sandbox_city_has_the_three_tax_rates_at_5_with_20_houses_a_budget_of_10000_and_100_people() =>
        GodotChecks.Of(MonthStepScript).ShouldPass("AC21b_the_saved_sandbox_city_has_20_houses_a_budget_of_10000_100_people_and_tax_rates_of_5");

    // --- AC-5, AC-6 ---

    [Fact] public void AC5_the_sandbox_city_pays_390_in_taxes_at_its_first_month_with_the_rates_as_the_scene_has_them() => Check();
    [Fact] public void AC6_the_Economy_box_of_the_sandbox_as_loaded_shows_the_three_tax_rates_at_5() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => GameClockBarTests.ShouldShowEveryCheck(typeof(DefaultTaxRateGameTests), CheckScript);
}
