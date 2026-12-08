using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 049 - Natural events: a rare earthquake, forecast one month ahead, collapses buildings, starts fires and causes
// passing spikes. The criteria about the game; the Scripting criteria are in NaturalEvents/NaturalEventsModuleTests.cs,
// NaturalEvents/NaturalEventsMonthStepTests.cs and CodeAssistance/NaturalEventsCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-20 (on the City stage with the starting city, %City.ScheduleEarthquake(3) and the next month step: within one frame
//   %Buildings follows the counts and three flame markers stand over houses; the camera shakes by up to 1 % of its distance
//   for 1.5 real seconds, more than 0.5 m (at 170 m) or 0.25 / 85 of the distance (zoomed in) from 0.1 to 0.5 s, and is
//   exactly where it was after; at 4x too; no shake without an earthquake), AC-21 (no inspector property; a relaunch shows
//   earthquake_count 0 and earthquake_forecast false), AC-22 (the Modules panel's NaturalEvents section right after Tourism,
//   its six variables and no methods) and B6, B8 (%City.ScheduleEarthquake and %City.SetChanceEventsOn, methods, not
//   inspector properties): NaturalEventsGameTests below (game/tests/godot/spec049_natural_events.gd).
// - AC-23 (eighteen boxes in three columns and six rows, NaturalEvents last at row 6, column 3, beside Tourism; equal fixed
//   boxes inside the window; titles at the top and rows in one ScrollContainer 4 units apart; NaturalEvents' six rows with no
//   scroll bar; its variables with their values; spec 041's AC-33 for all eighteen boxes) and D2's box rule (D-174: the
//   theme variation ModuleBox, padding 12, 6, 12, 6, a BoxStack 2 units apart), at 1920 x 1080 and 1152 x 648:
//   NaturalEventsSandboxBoxesTests below (game/tests/godot/spec049_sandbox_boxes.gd).
// - B8 for every Godot check: the check base (game/tests/godot/checks.gd) calls %City.SetChanceEventsOn(false) on every City
//   node as it enters the tree.
// - Earlier Godot checks restated by this spec: spec 003 AC-24 (the texts on the editor screen gain NaturalEvents); spec 007
//   (SECTIONS, SECTION_TEXTS, VARIABLE_COUNT gain NaturalEvents, AC13_ eighteen sections; no inspector group); spec 011
//   (MODULES, VARIABLES, the texts at 0 and of spec 006 AC-1's city gain NaturalEvents, AC7_ eighteen boxes, AC15_ eighteen
//   boxes in six rows) and spec 011 AC-6 (the editor alone shows NaturalEvents of a new city); spec 014 AC3_ (eighteen boxes);
//   spec 033 AC-23, spec 035 AC-22, spec 037 AC-27, spec 039 AC-22, spec 040 AC-28, spec 041 AC-26 and AC-33, spec 043 AC-26,
//   spec 045 AC-29, spec 046 AC-29, spec 047 AC-14 and spec 048 AC-15 (eighteen boxes, renamed after them; the third cell of
//   the sixth row now holds NaturalEvents).
//
// What no test here judges (a person's check):
// - The shake's feel on the City stage: a short, fading tremor at every zoom, not a jump; the camera keys and the mouse still
//   move the camera during it.
// - That collapsed buildings and the fires read as an earthquake's damage. (Restated by spec 065: a collapse now leaves a
//   rubble pile under a dust cloud; Game/RuinsAndDustGameTests.cs checks them and names the person's check of their look.)
// - The look of the eighteenth box and of D2's tighter padding at 1920 x 1080 and 1152 x 648.

/// <summary>Spec 049 AC-20, AC-21, AC-22, B6 and B8. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec049_natural_events.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class NaturalEventsGameTests
{
    private const string CheckScript = "res://tests/godot/spec049_natural_events.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC20_within_one_frame_of_the_step_Buildings_holds_as_many_houses_shops_and_workshops_as_their_counts_two_houses_fewer() => Check();
    [Fact] public void AC20_C1_with_shops_and_workshops_too_Buildings_follows_every_count_and_two_buildings_are_gone() => Check();
    [Fact] public void AC20_within_one_frame_of_the_step_three_flame_markers_stand_each_over_a_standing_house() => Check();
    [Fact] public void AC20_at_170_m_in_every_frame_from_0_1_to_0_5_real_seconds_after_the_step_the_camera_is_more_than_0_5_m_from_its_place() => Check();
    [Fact] public void AC20_at_170_m_during_the_1_5_real_seconds_after_the_step_the_camera_is_never_more_than_1_7_m_from_its_place() => Check();
    [Fact] public void AC20_at_170_m_two_real_seconds_after_the_step_the_camera_is_exactly_where_it_was() => Check();
    [Fact] public void AC20_zoomed_in_four_notches_the_shake_is_at_most_1_percent_of_the_distance_and_more_than_0_25_85ths_from_0_1_to_0_5_s() => Check();
    [Fact] public void AC20_at_4x_the_shake_still_lasts_1_5_real_seconds_and_ends_exactly_where_it_began() => Check();
    [Fact] public void AC20_a_month_step_without_an_earthquake_does_not_move_the_camera() => Check();
    [Fact] public void AC21_the_City_node_has_no_inspector_property_for_natural_events() => Check();
    [Fact] public void AC21_after_a_relaunch_the_Modules_panel_shows_earthquake_count_0_and_earthquake_forecast_false() => Check();
    [Fact] public void AC22_the_Modules_panel_has_a_NaturalEvents_section_right_after_Tourism() => Check();
    [Fact] public void AC22_the_NaturalEvents_section_lists_the_six_variables_of_AC1_and_no_methods() => Check();
    [Fact] public void AC6_B6_B8_the_City_node_has_the_methods_ScheduleEarthquake_and_SetChanceEventsOn() => Check();
    [Fact] public void AC6_B6_City_ScheduleEarthquake_2_shows_earthquake_forecast_true_and_forecast_strength_2_in_the_Modules_panel() => Check();

    /// <summary>C3: no scene saves a natural events value on City.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC21_C3_the_scene_saves_no_natural_events_value_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.Contains("Earthquake", StringComparison.OrdinalIgnoreCase)
            || line.Contains("Natural", StringComparison.OrdinalIgnoreCase) || line.Contains("Chance", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(NaturalEventsGameTests), CheckScript);

    [Fact]
    public void The_natural_events_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 049 AC-23 and D2. Every test is one check of <c>game/tests/godot/spec049_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class NaturalEventsSandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec049_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC23_at_1920_by_1080_nineteen_boxes_in_tree_order_NaturalEvents_second_in_the_fifth_row_beside_Tourism() => Check();
    [Fact] public void AC23_at_1920_by_1080_all_nineteen_boxes_have_the_same_size_fill_the_G3a_area_in_five_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC23_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC23_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC23_at_1920_by_1080_NaturalEvents_shows_its_six_rows_with_no_scroll_bar_and_forecast_strength_fully_inside_its_scroll_area() => Check();
    [Fact] public void AC23_at_1920_by_1080_the_NaturalEvents_box_lists_the_variables_of_AC1_with_their_values() => Check();
    [Fact] public void AC23_at_1152_by_648_nineteen_boxes_in_tree_order_NaturalEvents_second_in_the_fifth_row_beside_Tourism() => Check();
    [Fact] public void AC23_at_1152_by_648_all_nineteen_boxes_have_the_same_size_fill_the_G3a_area_in_five_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC23_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC23_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC23_at_1152_by_648_NaturalEvents_shows_its_six_rows_with_no_scroll_bar_and_forecast_strength_fully_inside_its_scroll_area() => Check();
    [Fact] public void AC23_at_1152_by_648_the_NaturalEvents_box_lists_the_variables_of_AC1_with_their_values() => Check();
    [Fact] public void AC23_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_nineteen_boxes_ends_4_units_left_of_it_NaturalEvents_included() => Check();
    [Fact] public void AC23_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_nineteen_boxes_ends_within_1_unit_of_the_edge_NaturalEvents_included() => Check();
    [Fact] public void AC23_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_nineteen_boxes_NaturalEvents_included() => Check();
    [Fact] public void AC23_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_nineteen_boxes_ends_4_units_left_of_it_NaturalEvents_included() => Check();
    [Fact] public void AC23_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_nineteen_boxes_ends_within_1_unit_of_the_edge_NaturalEvents_included() => Check();
    [Fact] public void AC23_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_nineteen_boxes_NaturalEvents_included() => Check();
    [Fact] public void AC23_D2_every_box_uses_the_theme_variation_ModuleBox_with_a_padding_of_12_6_12_6() => Check();
    [Fact] public void AC23_D2_every_box_holds_a_BoxStack_with_the_title_the_hairline_and_the_rows_2_units_apart() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(NaturalEventsSandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
