using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 046 - Leisure: parks, sports courts and plazas on the grid give the houses around them happiness. The criteria about
// the game; the Scripting criteria are in Leisure/LeisureModuleTests.cs, Leisure/LeisureCoverageTests.cs,
// Leisure/LeisureMonthStepTests.cs, World/LeisureGridTests.cs and CodeAssistance/LeisureCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-26 to AC-28, AC-33, D1 to D4 (the models on their cells after the site, a place removed during its site, the
//   circles' colour, radius and height, %LeisureOverlay), B6 (no inspector property, a new stage has no place) and the three
//   models of "Assets needed" (footprint within the lot, origin at the centre of the base, mostly flat): LeisureGameTests
//   below (game/tests/godot/spec046_leisure.gd).
// - AC-29 (fifteen boxes in three columns and five rows, Leisure at row 5, column 3, equal fixed boxes inside the window, the
//   title at the top and the rows in one ScrollContainer 4 units apart, Leisure's four rows with no scroll bar, and spec
//   041's AC-33 for all fifteen boxes), at 1920 x 1080 and 1152 x 648: LeisureSandboxBoxesTests below
//   (game/tests/godot/spec046_sandbox_boxes.gd).
// - Earlier Godot checks restated by this spec: spec 003 AC-24 (the texts on the editor screen gain Leisure); spec 007
//   (SECTIONS and SECTION_TEXTS gain Leisure, AC13_ fifteen sections); spec 011 (MODULES, VARIABLES and the texts of spec
//   006 AC-1's city gain Leisure, AC7_ fifteen boxes, AC15_ fifteen boxes in five rows) and spec 011 AC-6 C4 (the editor
//   alone shows Leisure of a new city); spec 014 AC3_ (fifteen boxes at 1920 x 1080); spec 018 AC-15 (70 - 2 x unattended
//   patients); spec 033 AC-23, spec 035 AC-22, spec 037 AC-27, spec 039 AC-22, spec 040 AC-28, spec 041 AC-26 (fifteen
//   boxes); spec 043 AC-26 and spec 045 AC-29 (fifteen boxes; the third cell of the fifth row is Leisure's).
//
// What no test here judges (a person's check):
// - The look of the three models on the City stage after AC-26's run: a green park, an open court and a paved plaza,
//   mostly flat, so the houses around them stay readable; each faces the street like the other buildings.
// - The circles' look from the default camera: a soft leaf-green disc with a thin edge, nothing flickering where they
//   overlap district areas, streets, Telecom's circles or Transport's strips (D2).
// - AC-29's look: the fifteenth box at 1920 x 1080 and 1152 x 648.

/// <summary>Spec 046 AC-26 to AC-28, AC-33, D1 to D4, B6 and the models. Every test is one check of <c>game/tests/godot/spec046_leisure.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class LeisureGameTests
{
    private const string CheckScript = "res://tests/godot/spec046_leisure.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC26_in_the_frame_the_Run_ends_Buildings_holds_the_20_houses_and_one_node_on_each_places_cell_and_nothing_else() => Check();
    [Fact] public void AC26_four_and_a_quarter_seconds_later_park_models_stand_at_80_0_minus60_and_20_0_40_and_a_court_at_minus120_0_40() => Check();
    [Fact] public void AC26_from_the_frame_the_Run_ends_LeisureOverlay_holds_three_circles_of_radius_100_on_the_three_cells() => Check();
    [Fact] public void AC26_after_the_Run_coverage_is_100_and_the_budget_5500() => Check();
    [Fact] public void AC27_within_one_frame_of_remove_1_2_no_node_stands_at_20_0_40_and_two_circles_remain() => Check();
    [Fact] public void AC27_after_remove_4_minus3_and_remove_minus6_2_the_overlay_is_empty() => Check();
    [Fact] public void AC28_the_Modules_panel_has_a_Leisure_section_right_after_Transport() => Check();
    [Fact] public void AC28_the_Leisure_section_lists_the_4_variables_and_the_7_methods_of_AC1() => Check();
    [Fact] public void AC28_after_the_run_of_AC26_the_section_shows_building_count_3_and_coverage_100_at_its_next_refresh() => Check();
    [Fact] public void AC33_in_the_frame_the_Run_ends_Streets_holds_the_16_segments_of_blocks_2_minus2_and_minus3_1_and_their_crossings() => Check();
    [Fact] public void AC33_after_the_three_removals_none_of_the_16_segments_remains_and_Streets_holds_the_59_pieces_again() => Check();
    [Fact] public void D1_a_place_removed_while_its_site_stands_leaves_nothing_on_its_cell() => Check();
    [Fact] public void D1_no_CollisionObject3D_under_Buildings_once_the_places_stand() => Check();
    [Fact] public void D2_each_circle_is_a_leaf_green_disc_at_18_percent_with_an_edge_at_60_percent() => Check();
    [Fact] public void D2_each_circle_lies_flat_between_0_037_and_0_045_m() => Check();
    [Fact] public void D3_with_the_starting_city_the_overlay_is_empty() => Check();
    [Fact] public void D4_LeisureOverlay_holds_only_circles_and_no_collision() => Check();
    [Fact] public void B6_City_has_no_inspector_property_for_leisure_places() => Check();
    [Fact] public void B6_a_new_City_stage_starts_with_no_leisure_place() => Check();
    [Fact] public void Assets_the_park_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_the_sports_court_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_the_plaza_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(LeisureGameTests), CheckScript);

    [Fact]
    public void The_leisure_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);

    /// <summary>B6: places are not saved between launches: neither scene stores a leisure value on its City node.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void B6_the_scene_saves_no_leisure_value_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.StartsWith("Leisure", StringComparison.Ordinal));
    }

    /// <summary>D4: the City stage has the scene-unique node %LeisureOverlay, a Node3D.</summary>
    [Fact]
    public void D4_CityStage_tscn_has_a_scene_unique_Node3D_named_LeisureOverlay()
    {
        var lines = File.ReadAllLines(GameFiles.PathOf("Stages/City/CityStage.tscn"));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"LeisureOverlay\"", StringComparison.Ordinal));
        Assert.True(start >= 0, "Stages/City/CityStage.tscn has no node named LeisureOverlay.");
        Assert.Contains("type=\"Node3D\"", lines[start], StringComparison.Ordinal);
        Assert.Contains("unique_name_in_owner = true", lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()));
    }

    /// <summary>"Assets needed": the three models are in the game, where the spec's notes put them.</summary>
    [Theory]
    [InlineData("assets/models/buildings/leisure_park.glb")]
    [InlineData("assets/models/buildings/leisure_sports_court.glb")]
    [InlineData("assets/models/buildings/leisure_plaza.glb")]
    public void Assets_the_model_file_exists(string file) => Assert.True(File.Exists(GameFiles.PathOf(file)), $"{file} does not exist.");
}

/// <summary>Spec 046 AC-29. Every test is one check of <c>game/tests/godot/spec046_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class LeisureSandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec046_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC29_at_1920_by_1080_seventeen_boxes_in_tree_order_the_fourteen_of_today_then_Leisure_at_row_5_column_3() => Check();
    [Fact] public void AC29_at_1920_by_1080_all_seventeen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC29_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC29_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC29_at_1920_by_1080_Leisure_shows_its_four_rows_with_no_scroll_bar_and_happiness_bonus_fully_inside_its_scroll_area() => Check();
    [Fact] public void AC29_at_1152_by_648_seventeen_boxes_in_tree_order_the_fourteen_of_today_then_Leisure_at_row_5_column_3() => Check();
    [Fact] public void AC29_at_1152_by_648_all_seventeen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC29_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC29_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC29_at_1152_by_648_Leisure_shows_its_four_rows_with_no_scroll_bar_and_happiness_bonus_fully_inside_its_scroll_area() => Check();
    [Fact] public void AC29_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_4_units_left_of_it_Leisure_included() => Check();
    [Fact] public void AC29_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_within_1_unit_of_the_edge_Leisure_included() => Check();
    [Fact] public void AC29_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_seventeen_boxes_Leisure_included() => Check();
    [Fact] public void AC29_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_4_units_left_of_it_Leisure_included() => Check();
    [Fact] public void AC29_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_within_1_unit_of_the_edge_Leisure_included() => Check();
    [Fact] public void AC29_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_seventeen_boxes_Leisure_included() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(LeisureSandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
