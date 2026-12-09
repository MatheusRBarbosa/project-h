using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 058 - Energy crisis: a rare foreign event doubles the utility import price for 6 months, forecast one month ahead.
// The criteria about the game; the Scripting criteria are in ForeignEvents/EnergyCrisisTests.cs.
//
// Where each criterion is checked:
// - AC-17 (chance events off, D-171: after the City node's ScheduleEnergyCrisis() and one month step the ForeignEvents box
//   shows energy_crisis true and energy_crisis_forecast false and the Economy box utility_import_price 30; at 1152 x 648 and
//   1920 x 1080 the ForeignEvents box shows its seven rows without scrolling and every box's rows stay 2 apart; the Modules
//   panel lists the two values after tourism_factor), A7 (the City node's method, nothing in its inspector), A9 (the
//   Modules card's scroll area in Reserve mode) and A1 (nothing saved between launches): EnergyCrisisGameTests below
//   (game/tests/godot/spec058_energy_crisis.gd). A7's "holds no number, calls CitySimulation" and "nothing in the game calls
//   it" are EnergyCrisisModuleTests.AC16_A7_*.
// - Earlier Godot checks restated by this spec (ForeignEvents has seven values, both false on a new city): spec 007
//   (SECTION_TEXTS and VARIABLE_COUNT: ForeignEvents 7), spec 011 (VARIABLES, the texts at 0 and of spec 006 AC-1's city)
//   and spec 011 AC-6 (the editor alone: VARIABLES and NOT_ZERO_TEXTS), spec 051 AC-13 (FOREIGN_VARIABLES, FOREIGN_NEW_VALUES,
//   seven value labels; its two checks named after five rows renamed after seven). Spec 052's AC16_ NaturalEvents and
//   ForeignEvents check reads spec011's VARIABLES, so it now checks the seven rows. Spec 067 AC-7 was already written in the
//   form spec 058 restates (only Population unfolded, happiness 1/3), so it is unchanged.
//
// What no test here judges (a person's check):
// - The look of the ForeignEvents box with seven rows at 1152 x 648 and 1920 x 1080, and of the Modules card with the
//   8-unit strip its scroll area now always keeps on the right (A9): blank when nothing scrolls, it should not look like a
//   missing scrollbar or an uneven margin.

/// <summary>Spec 058 AC-17, A1, A7 and A9. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec058_energy_crisis.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class EnergyCrisisGameTests
{
    private const string CheckScript = "res://tests/godot/spec058_energy_crisis.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC17_A7_the_sandboxs_City_node_has_the_method_ScheduleEnergyCrisis_with_no_parameter() => Check();
    [Fact] public void AC17_after_ScheduleEnergyCrisis_and_one_month_step_the_ForeignEvents_box_shows_energy_crisis_true_and_energy_crisis_forecast_false() => Check();
    [Fact] public void AC17_after_ScheduleEnergyCrisis_and_one_month_step_the_Economy_box_shows_utility_import_price_30() => Check();
    [Fact] public void AC17_after_ScheduleEnergyCrisis_alone_the_ForeignEvents_box_shows_energy_crisis_false_and_energy_crisis_forecast_true() => Check();
    [Fact] public void AC17_at_1920_by_1080_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar() => Check();
    [Fact] public void AC17_at_1152_by_648_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar() => Check();
    [Fact] public void AC17_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before() => Check();
    [Fact] public void AC17_at_1152_by_648_every_boxs_rows_are_2_apart_as_before() => Check();
    [Fact] public void AC17_on_a_new_launch_the_ForeignEvents_section_lists_energy_crisis_and_energy_crisis_forecast_after_tourism_factor_both_false() => Check();
    [Fact] public void AC17_after_ScheduleEnergyCrisis_and_one_month_step_the_ForeignEvents_section_shows_energy_crisis_true() => Check();
    [Fact] public void A9_at_1920_by_1080_the_Modules_cards_scroll_area_reserves_its_vertical_scrollbar() => Check();
    [Fact] public void A9_at_1152_by_648_the_Modules_cards_scroll_area_reserves_its_vertical_scrollbar() => Check();
    [Fact] public void A7_the_City_node_has_no_inspector_property_for_the_energy_crisis() => Check();
    [Fact] public void A1_after_a_relaunch_the_ForeignEvents_section_shows_energy_crisis_false() => Check();

    /// <summary>A1, A7: no scene saves an energy crisis value on City.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void A7_the_scene_saves_no_energy_crisis_value_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.Contains("Energy", StringComparison.OrdinalIgnoreCase)
            || line.Contains("MonthsLeft", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(EnergyCrisisGameTests), CheckScript);

    [Fact]
    public void The_energy_crisis_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
