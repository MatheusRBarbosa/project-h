using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 041 - Emergency: fire stations, crewed fire trucks, the incident list and the priority order. The criteria about
// the game; the Scripting criteria are in Emergency/EmergencyModuleTests.cs, Emergency/EmergencyIncidentTests.cs,
// Emergency/EmergencyMonthStepTests.cs, World/FireStationPlacementTests.cs and CodeAssistance/EmergencyCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-23 (on the City stage: Emergency.expand() gives budget 7500, a site on cell (1, 2) at (20, 0, 40), the 20 houses
//   unchanged, and the fire station model there 4.25 s later), the two models of "Assets needed" (the fire station within
//   its lot, on y 0, 10.8 m tall, origin at the lot centre, no collision; the flame marker about 5 m wide and 11 m tall,
//   origin at the centre of its base, a 1 s "Scene" animation), AC-24 (the City node's StartFire; exactly two flame
//   markers over (0, 0) and (-1, 2) at the next refresh, their base at G2's roof height within 0.3 m, global scale 1, the
//   "Scene" animation playing in a loop, the one on (-1, 2) gone after HousingBuildingCount 19 and the next month step and
//   the one on (0, 0) then at scale 2 (spec 042); none with no fire), AC-25 (a new City node's three Emergency properties at 0, in the
//   inspector, in an Emergency group with Health's hints; the scenes load with 0; a script reads what the node holds) and
//   AC-26's Modules panel part (an Emergency section right after Security listing AC-1's members, building_count 1 after a
//   run): EmergencyGameTests below (game/tests/godot/spec041_emergency.gd).
// - AC-26's sandbox part (twelve boxes in three columns and four full rows, Emergency at row 4, column 3, equal fixed boxes
//   inside the window, the title at the top and the rows in one ScrollContainer, build_cost fully visible with the scroll
//   area at its end) and AC-33 (no scroll bar covers a value; values right-aligned to the edge where no bar shows; every
//   value of the starting city in full), at 1920 x 1080 and 1152 x 648: EmergencySandboxBoxesTests below
//   (game/tests/godot/spec041_sandbox_boxes.gd).
// - Earlier Godot checks restated by this spec: spec 007 (N2's lists with the three Emergency properties and their hints, a
//   tenth inspector group "Emergency" whose place is not stated, AC13_ twelve sections, AC14_ the Emergency section, spec
//   006 AC-1's city with the new values at 0); spec 011 (AC7_ twelve boxes, AC8_ their texts, AC15_ twelve boxes in four
//   rows) and spec 011 AC-6 C4 (the editor alone shows Emergency of a new city); spec 014 AC3_ (twelve boxes at 1920 x
//   1080); spec 033 AC-23, spec 035 AC-22, spec 037 AC-27 and spec 039 AC-22 (twelve boxes instead of eleven); spec 040
//   AC-28 (twelve boxes, the third cell of the fourth row no longer empty); spec 003 AC-24 (the texts on the editor screen
//   gain Emergency).
//
// What no test here judges (a person's check):
// - The models' look: on the City stage, after Emergency.expand(), the station on (1, 2) reads at a glance as a solarpunk
//   fire station (white engine hall, two red roller doors, hose-drying tower); the flames on a burning house read as fire
//   on the roof with no sky between them and the roof, and flicker in a loop.
// - AC-26 and AC-33's look: the twelfth section and the twelfth box at 1920 x 1080 and 1152 x 648; no value is hidden under
//   a scroll bar; the mouse wheel over the Emergency box scrolls it.

/// <summary>Spec 041 AC-23 to AC-26 and the models. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec041_emergency.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class EmergencyGameTests
{
    private const string CheckScript = "res://tests/godot/spec041_emergency.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC23_right_after_expand_the_budget_is_7500_and_a_site_stands_at_20_0_40() => Check();
    [Fact] public void AC23_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC23_four_and_a_quarter_seconds_after_expand_the_site_has_given_way_to_the_fire_station_model_at_20_0_40() => Check();
    [Fact] public void Assets_the_fire_station_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_no_CollisionObject3D_under_Buildings_once_the_fire_station_stands() => Check();
    [Fact] public void Assets_the_flame_marker_is_about_5_m_wide_and_11_m_tall_with_its_origin_at_the_centre_of_its_base() => Check();
    [Fact] public void Assets_the_flame_marker_has_a_one_second_Scene_animation() => Check();
    [Fact] public void AC24_Contract_the_City_nodes_StartFire_returns_1_and_2_for_two_houses_and_0_for_an_empty_cell() => Check();
    [Fact] public void AC24_G2_with_no_fire_no_flame_marker_stands_on_the_City_stage() => Check();
    [Fact] public void AC24_at_the_next_refresh_exactly_two_flame_markers_stand_over_the_centres_of_0_0_and_minus1_2() => Check();
    [Fact] public void AC24_G2_each_marker_stands_at_the_roof_height_under_the_cells_centre_not_at_the_models_top() => Check();
    [Fact] public void AC24_each_marker_has_global_scale_1() => Check();
    [Fact] public void AC24_each_marker_plays_its_Scene_animation_in_a_loop() => Check();
    // Spec 042 removed "AC24_both_markers_are_still_there_at_scale_1_after_a_month" (fires grow on the clock; its AC-19
    // replaces it) and has the marker left on (0, 0) at scale 2 after the month step.
    [Fact] public void AC24_with_HousingBuildingCount_19_the_marker_on_minus1_2_is_gone_after_the_next_month_step_and_the_one_on_0_0_stays_at_scale_2() => Check();
    [Fact] public void AC25_a_new_City_node_has_the_three_Emergency_values_at_0() => Check();
    [Fact] public void AC25_the_inspector_shows_the_three_Emergency_properties() => Check();
    [Fact] public void AC25_G3_each_Emergency_property_has_the_type_hint_and_range_of_its_Health_counterpart_in_an_Emergency_group() => Check();
    [Fact] public void AC25_the_sandbox_and_the_City_stage_load_with_every_Emergency_value_0() => Check();
    [Fact] public void AC25_a_script_reads_the_EmergencyBuildingCount_set_on_the_City_node() => Check();
    [Fact] public void AC26_the_Modules_panel_has_an_Emergency_section_right_after_Security() => Check();
    [Fact] public void AC26_the_Emergency_section_lists_the_12_variables_and_the_8_methods_of_AC1() => Check();
    [Fact] public void AC26_after_a_run_that_calls_Emergency_expand_the_section_shows_building_count_1_at_its_next_refresh() => Check();

    /// <summary>A4: Emergency values are not saved between launches: the scenes do not store any Emergency value but 0.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC25_A4_the_scene_saves_no_Emergency_value_but_0_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.StartsWith("Emergency", StringComparison.Ordinal) && !line.EndsWith("= 0", StringComparison.Ordinal) && !line.EndsWith("= 0.0", StringComparison.Ordinal));
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(EmergencyGameTests), CheckScript);

    [Fact]
    public void The_emergency_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 041 AC-26, the sandbox part, and AC-33. Every test is one check of <c>game/tests/godot/spec041_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class EmergencySandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec041_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC26_at_1920_by_1080_twelve_boxes_in_tree_order_the_eleven_of_today_then_Emergency_at_row_4_column_3() => Check();
    [Fact] public void AC26_at_1920_by_1080_all_twelve_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() => Check();
    [Fact] public void AC26_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC26_at_1920_by_1080_scrolled_to_its_end_Emergency_shows_build_cost_fully_inside_its_scroll_area_and_the_title_at_the_top() => Check();
    [Fact] public void AC26_at_1152_by_648_twelve_boxes_in_tree_order_the_eleven_of_today_then_Emergency_at_row_4_column_3() => Check();
    [Fact] public void AC26_at_1152_by_648_all_twelve_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() => Check();
    [Fact] public void AC26_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC26_at_1152_by_648_scrolled_to_its_end_Emergency_shows_build_cost_fully_inside_its_scroll_area_and_the_title_at_the_top() => Check();
    [Fact] public void AC33_at_1920_by_1080_Economy_and_Emergency_show_their_vertical_scroll_bars() => Check();
    [Fact] public void AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_ends_4_units_left_of_it_at_the_top_and_at_the_end() => Check();
    [Fact] public void AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_ends_within_1_unit_of_the_scroll_areas_right_edge() => Check();
    [Fact] public void AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full() => Check();
    [Fact] public void AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_ends_4_units_left_of_it_at_the_top_and_at_the_end() => Check();
    [Fact] public void AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_ends_within_1_unit_of_the_scroll_areas_right_edge() => Check();
    [Fact] public void AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(EmergencySandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
