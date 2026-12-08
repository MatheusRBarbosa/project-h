using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 045 - Transport: bus and metro lines built stop by stop on the grid corners, whose stops give the houses around them
// a little happiness. The criteria about the game; the Scripting criteria are in Transport/TransportModuleTests.cs,
// Transport/TransportCoverageTests.cs, Transport/TransportMonthStepTests.cs and CodeAssistance/TransportCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-25 to AC-28, AC-33 to AC-36, D1 to D4 (the stop models and their places and turns, the strips' colour, width,
//   centre line, height and single drawing, %TransportOverlay), B7 (no inspector property, a new stage has no line) and
//   the two models of "Assets needed" (footprint, height, origin at the centre of the base, triangle budget):
//   TransportGameTests below (game/tests/godot/spec045_transport.gd).
// - AC-29 (fourteen boxes in three columns and five rows, Transport at row 5, column 2, equal fixed boxes inside the window,
//   the title at the top and the rows in one ScrollContainer 4 units apart, happiness_bonus fully visible with the scroll
//   area at its end, and spec 041's AC-33 for all fourteen boxes), at 1920 x 1080 and 1152 x 648: TransportSandboxBoxesTests
//   below (game/tests/godot/spec045_sandbox_boxes.gd).
// - Earlier Godot checks restated by this spec: spec 003 AC-24 (the texts on the editor screen gain Transport); spec 007
//   (SECTIONS and SECTION_TEXTS gain Transport, AC13_ fourteen sections); spec 011 (MODULES, VARIABLES and the texts of
//   spec 006 AC-1's city gain Transport, AC7_ fourteen boxes, AC15_ fourteen boxes in five rows) and spec 011 AC-6 C4 (the
//   editor alone shows Transport of a new city); spec 014 AC3_ (fourteen boxes at 1920 x 1080); spec 033 AC-23, spec 035
//   AC-22, spec 037 AC-27, spec 039 AC-22, spec 040 AC-28 and spec 041 AC-26 (fourteen boxes); spec 043 AC-26 (fourteen
//   boxes; Education is no longer alone on the fifth row, whose third cell stays empty).
//
// What no test here judges (a person's check):
// - The look of the two models, and that the shelter's open side is the one facing the model's +Z (D1 turns the node so
//   that side faces the street): on the City stage, after AC-35's run, the shelter on (4, 0) stands on the sidewalk with its
//   bench toward the street, and the metro entrance reads as stairs going down under a glass canopy.
// - The strips' look from the default camera: opaque, readable bands in their colours, side by side where lines share a
//   street, the later line on top where they cross, nothing flickering (D2).
// - AC-29's look: the fourteenth box at 1920 x 1080 and 1152 x 648; the mouse wheel over the Transport box scrolls it.

/// <summary>Spec 045 AC-25 to AC-28, AC-33 to AC-36, D, B7 and the models. Every test is one check of <c>game/tests/godot/spec045_transport.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class TransportGameTests
{
    private const string CheckScript = "res://tests/godot/spec045_transport.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC25_once_the_example_has_run_bus_stop_models_stand_at_the_three_corner_points_not_turned() => Check();
    [Fact] public void AC25_once_the_example_has_run_metro_station_models_stand_at_minus310_0_minus310_and_290_0_290_not_turned() => Check();
    [Fact] public void AC25_D1_every_stop_model_is_at_scale_1_with_nothing_inside_it_moved() => Check();
    [Fact] public void AC25_Azul_is_an_opaque_strip_2_m_wide_in_3E8ED0_centred_on_its_path_at_0_06_m() => Check();
    [Fact] public void AC25_Verde_is_an_opaque_strip_2_m_wide_in_4CAF6A_centred_on_its_path_at_0_065_m() => Check();
    [Fact] public void AC25_the_squares_where_Azul_and_Verde_turn_lie_in_their_strips() => Check();
    [Fact] public void AC25_no_point_of_either_strip_is_drawn_twice_by_it() => Check();
    [Fact] public void AC25_the_20_houses_still_stand_on_their_cells_and_the_budget_is_5400() => Check();
    [Fact] public void AC26_within_one_frame_of_remove_line_Verde_no_metro_station_and_no_green_strip_remain_and_Azul_stays() => Check();
    [Fact] public void AC26_after_remove_line_Azul_the_overlay_is_empty() => Check();
    [Fact] public void AC27_a_line_with_one_stop_shows_one_bus_stop_model_at_50_0_50_and_no_strip() => Check();
    [Fact] public void AC28_the_Modules_panel_has_a_Transport_section_right_after_Education() => Check();
    [Fact] public void AC28_the_Transport_section_lists_the_9_variables_and_the_9_methods_of_AC1() => Check();
    [Fact] public void AC28_after_the_run_of_AC25_the_section_shows_line_count_2_and_stop_count_5_at_its_next_refresh() => Check();
    [Fact] public void AC33_three_lines_on_one_edge_lie_side_by_side_centred_on_z_28_30_32_at_0_06_0_065_0_07() => Check();
    [Fact] public void AC33_the_points_across_the_edge_lie_only_in_their_own_strip() => Check();
    [Fact] public void AC33_each_strip_reaches_1_m_past_its_end_stops() => Check();
    [Fact] public void AC33_after_remove_line_A_B_and_C_lie_on_z_29_and_31_at_0_06_and_0_065_within_one_frame() => Check();
    [Fact] public void AC34_A_and_B_follow_their_centre_lines_side_by_side_on_their_shared_edge() => Check();
    [Fact] public void AC34_the_points_of_the_criterion_lie_in_A_or_B_as_it_says() => Check();
    [Fact] public void AC34_A_lies_at_0_06_B_at_0_065_and_no_point_of_either_is_drawn_twice() => Check();
    [Fact] public void AC35_the_metro_station_stands_on_corner_4_0_not_turned() => Check();
    [Fact] public void AC35_the_shelter_beside_it_stands_at_67_25_0_minus4_turned_90_degrees_at_scale_1_with_nothing_inside_it_moved() => Check();
    [Fact] public void AC35_Azuls_stop_on_4_3_alone_on_its_corner_stands_on_it_not_turned() => Check();
    [Fact] public void AC35_each_corner_shows_one_bus_stop_model_and_at_most_one_metro_station_model() => Check();
    [Fact] public void AC35_a_last_stop_reached_from_minus_X_puts_the_shelter_at_64_0_minus12_75_not_turned() => Check();
    [Fact] public void AC35_a_line_with_the_single_stop_puts_the_shelter_at_76_0_minus12_75_not_turned() => Check();
    [Fact] public void AC35_Rosa_created_first_decides_and_the_shelter_stands_at_67_25_0_minus16_turned_90_degrees() => Check();
    [Fact] public void AC36_a_line_with_one_stop_raises_nobody_so_Y_lies_at_0_06() => Check();
    [Fact] public void AC36_P_and_Q_cross_at_10_110_each_centred_on_its_edges_at_0_065_and_0_07() => Check();
    [Fact] public void AC36_after_remove_line_Y_P_and_Q_lie_at_0_06_and_0_065() => Check();
    // Added at spec 045's VERIFY to spec045_transport.gd without a test here; shown as tests by spec 046's RED.
    [Fact] public void D1_a_first_stop_heading_minus_X_puts_the_shelter_at_64_0_minus12_75_not_turned() => Check();
    [Fact] public void D1_a_last_stop_reached_along_Z_puts_the_shelter_back_along_its_last_edge_at_67_25_0_minus16_turned_90() => Check();
    [Fact] public void D1_a_middle_stop_heads_toward_its_next_stop_not_its_previous_one() => Check();
    [Fact] public void D2_a_line_that_goes_over_an_edge_twice_counts_once_there_and_is_drawn_once() => Check();
    [Fact] public void D3_with_the_starting_city_the_overlay_is_empty() => Check();
    [Fact] public void D4_TransportOverlay_holds_only_stop_models_and_opaque_strips_and_no_collision() => Check();
    [Fact] public void B7_City_has_no_inspector_property_for_lines_or_stops() => Check();
    [Fact] public void B7_a_new_City_stage_starts_with_no_line() => Check();
    [Fact] public void Assets_the_bus_stop_model_fits_3_by_1_5_m_is_about_3_m_tall_with_its_origin_at_the_centre_of_its_base() => Check();
    [Fact] public void Assets_the_metro_station_model_fits_3_by_3_m_is_about_3_5_m_tall_with_its_origin_at_the_centre_of_its_base() => Check();
    [Fact] public void Assets_the_bus_stop_has_at_most_300_triangles_and_the_metro_station_at_most_1500() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(TransportGameTests), CheckScript);

    [Fact]
    public void The_transport_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);

    /// <summary>B7: lines are not saved between launches: neither scene stores a transport value on its City node.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void B7_the_scene_saves_no_transport_value_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.StartsWith("Transport", StringComparison.Ordinal));
    }

    /// <summary>D4: the City stage has the scene-unique node %TransportOverlay, a Node3D.</summary>
    [Fact]
    public void D4_CityStage_tscn_has_a_scene_unique_Node3D_named_TransportOverlay()
    {
        var lines = File.ReadAllLines(GameFiles.PathOf("Stages/City/CityStage.tscn"));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"TransportOverlay\"", StringComparison.Ordinal));
        Assert.True(start >= 0, "Stages/City/CityStage.tscn has no node named TransportOverlay.");
        Assert.Contains("type=\"Node3D\"", lines[start], StringComparison.Ordinal);
        Assert.Contains("unique_name_in_owner = true", lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()));
    }

    /// <summary>"Assets needed": both models are in the game, where the spec's note puts them.</summary>
    [Theory]
    [InlineData("assets/models/transport/transport_bus_stop.glb")]
    [InlineData("assets/models/transport/transport_metro_station.glb")]
    public void Assets_the_model_file_exists(string file) => Assert.True(File.Exists(GameFiles.PathOf(file)), $"{file} does not exist.");
}

/// <summary>Spec 045 AC-29. Every test is one check of <c>game/tests/godot/spec045_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class TransportSandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec045_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC29_at_1920_by_1080_seventeen_boxes_in_tree_order_the_thirteen_of_today_then_Transport_at_row_5_column_2() => Check();
    [Fact] public void AC29_at_1920_by_1080_all_seventeen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC29_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC29_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC29_at_1920_by_1080_scrolled_to_its_end_Transport_shows_happiness_bonus_fully_inside_its_scroll_area_and_the_title_at_the_top() => Check();
    [Fact] public void AC29_at_1152_by_648_seventeen_boxes_in_tree_order_the_thirteen_of_today_then_Transport_at_row_5_column_2() => Check();
    [Fact] public void AC29_at_1152_by_648_all_seventeen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC29_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC29_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC29_at_1152_by_648_scrolled_to_its_end_Transport_shows_happiness_bonus_fully_inside_its_scroll_area_and_the_title_at_the_top() => Check();
    [Fact] public void AC29_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_4_units_left_of_it() => Check();
    [Fact] public void AC29_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_within_1_unit_of_the_edge() => Check();
    [Fact] public void AC29_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_seventeen_boxes() => Check();
    [Fact] public void AC29_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_4_units_left_of_it() => Check();
    [Fact] public void AC29_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_within_1_unit_of_the_edge() => Check();
    [Fact] public void AC29_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_seventeen_boxes() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(TransportSandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
