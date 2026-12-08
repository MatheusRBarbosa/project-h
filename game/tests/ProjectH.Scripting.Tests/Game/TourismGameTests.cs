using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 048 - Tourism: hotels, attractions and marketing campaigns bring paying tourists, and too many of them lower
// happiness. The criteria about the game; the Scripting criteria are in Tourism/TourismModuleTests.cs,
// Tourism/TourismMonthStepTests.cs, World/TourismPlacementTests.cs and CodeAssistance/TourismCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-12 (on the City stage, expand() and build_hotel() give budget 6500, the 20 houses and sites on (1, 2) at (20, 0, 40)
//   and on (-2, -2) at (-40, 0, -40), the attraction and hotel models there 4.25 s later; contract() and remove_hotel()
//   leave nothing on either cell within one frame, site or model), AC-13 (TourismAttractionCount and TourismHotelCount: 0
//   on a new City node and in both stages, alone in a Tourism group right after Environment's with HealthBuildingCount's
//   type and range, no property for campaigns or tourists, set in the inspector they show the models and are read at
//   launch, a script reads and changes them), AC-14 (the Modules panel's Tourism section right after Environment, its 16
//   variables and 5 methods, tourists 0 and hotel_cost 1500 at launch) and the two models of "Assets needed" (within their
//   lots, on y 0, 12.2 m and 15.0 m tall, origin at the lot centre, no collision): TourismGameTests below
//   (game/tests/godot/spec048_tourism.gd).
// - AC-15 (seventeen boxes in three columns and six rows, Tourism last at row 6, column 2, beside Environment, the third cell
//   empty, equal fixed boxes inside the window, the title at the top and the rows in one ScrollContainer 4 units apart,
//   hotel_cost fully visible with the scroll area at its end, the box listing AC-1's variables with their values, and spec
//   041's AC-33 for all seventeen boxes), at 1920 x 1080 and 1152 x 648: TourismSandboxBoxesTests below
//   (game/tests/godot/spec048_sandbox_boxes.gd).
// - Earlier Godot checks restated by this spec: spec 003 AC-24 (the texts on the editor screen gain Tourism); spec 007
//   (MODULES, SECTIONS, PROPERTIES, WHOLE, SECTION_TEXTS, VARIABLE_COUNT and spec 006 AC-1's city gain Tourism and its two
//   counts, AC4_ leaves the Tourism group out of the order it checks, AC13_ seventeen sections); spec 011 (MODULES,
//   VARIABLES, PROPERTIES, WHOLE, the texts at 0 and of spec 006 AC-1's city gain Tourism, AC7_ seventeen boxes, AC15_
//   seventeen boxes in six rows) and spec 011 AC-6 C4 (the editor alone shows Tourism of a new city); spec 014 AC3_
//   (seventeen boxes); spec 016 AC-19 and AC-20 (city B's budget after a month is 1700, not 1600, and 3180 after two:
//   its 5 day visitors bring 100 a month); spec 033 AC-23, spec 035 AC-22, spec 037 AC-27, spec 039 AC-22, spec 040 AC-28,
//   spec 041 AC-26, spec 043 AC-26, spec 045 AC-29, spec 046 AC-29 and spec 047 AC-14 (seventeen boxes, renamed after
//   them; spec 047's sixth row now holds Tourism beside Environment, its third cell empty).
//
// What no test here judges (a person's check):
// - The models' look on the City stage after AC-12's run: the observation tower with three timber decks, Coral handrails,
//   a glass pod with a green roof, a little plaza and a ticket kiosk; the four-storey white hotel with Coral balconies, a
//   roof garden with solar panels, a striped awning and a front terrace; both facing the street like the other buildings.
// - AC-15's look: the seventeenth box at 1920 x 1080 and 1152 x 648; the mouse wheel over the Tourism box scrolls it.

/// <summary>Spec 048 AC-12, AC-13, AC-14 and the models. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec048_tourism.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class TourismGameTests
{
    private const string CheckScript = "res://tests/godot/spec048_tourism.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC12_once_the_lines_have_run_the_budget_is_6500_and_sites_stand_at_20_0_40_and_minus_40_0_minus_40_with_the_20_houses() => Check();
    [Fact] public void AC12_once_the_lines_have_run_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC12_four_and_a_quarter_seconds_later_the_attraction_and_hotel_models_stand_on_their_cells_with_the_20_houses() => Check();
    [Fact] public void AC12_after_contract_and_remove_hotel_once_the_models_stand_nothing_stands_on_either_cell_within_one_frame() => Check();
    [Fact] public void AC12_after_contract_and_remove_hotel_while_the_sites_stand_nothing_stands_on_either_cell_within_one_frame() => Check();
    [Fact] public void Assets_the_attraction_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_the_hotel_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_no_CollisionObject3D_under_Buildings_once_the_attraction_and_the_hotel_stand() => Check();
    [Fact] public void AC13_a_new_City_node_has_TourismAttractionCount_0_and_TourismHotelCount_0() => Check();
    [Fact] public void AC13_the_two_counts_are_the_only_Tourism_properties_in_the_inspector_with_HealthBuildingCounts_type_and_range() => Check();
    [Fact] public void AC13_the_Tourism_group_comes_right_after_the_Environment_group() => Check();
    [Fact] public void AC13_no_inspector_property_holds_a_campaign_or_a_tourist_count() => Check();
    [Fact] public void AC13_the_sandbox_and_the_City_stage_load_with_both_counts_0() => Check();
    [Fact] public void AC13_set_in_the_inspector_the_counts_show_the_models_and_are_read_at_launch() => Check();
    [Fact] public void AC13_a_script_reads_the_counts_the_City_node_holds_and_changes_them() => Check();
    [Fact] public void AC14_the_Modules_panel_has_a_Tourism_section_right_after_Environment() => Check();
    [Fact] public void AC14_the_Tourism_section_lists_the_16_variables_and_the_5_methods_of_AC1() => Check();
    [Fact] public void AC14_at_launch_the_Tourism_section_shows_tourists_0_and_hotel_cost_1500() => Check();

    /// <summary>C2, AC-13: both stages' saved starting city has 0 attractions and 0 hotels, and no scene saves another Tourism value on City.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC13_C2_the_scene_saves_no_Tourism_value_but_counts_of_0_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.StartsWith("Tourism", StringComparison.Ordinal)
            && line != "TourismAttractionCount = 0" && line != "TourismHotelCount = 0");
        Assert.DoesNotContain(section, line => line.Contains("Campaign", StringComparison.OrdinalIgnoreCase) || line.Contains("Tourist", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>"Assets needed": the two models are in the game, where the spec's notes put them.</summary>
    [Theory]
    [InlineData("assets/models/buildings/tourism_attraction.glb")]
    [InlineData("assets/models/buildings/tourism_hotel.glb")]
    public void Assets_the_model_file_exists(string file)
        => Assert.True(File.Exists(GameFiles.PathOf(file)), $"{file} does not exist.");

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(TourismGameTests), CheckScript);

    [Fact]
    public void The_tourism_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 048 AC-15. Every test is one check of <c>game/tests/godot/spec048_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class TourismSandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec048_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC15_at_1920_by_1080_nineteen_boxes_in_tree_order_Tourism_seventeenth_at_row_5_column_1_under_Education() => Check();
    [Fact] public void AC15_at_1920_by_1080_all_nineteen_boxes_have_the_same_size_fill_the_G3a_area_in_five_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC15_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC15_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC15_at_1920_by_1080_scrolled_to_its_end_Tourism_shows_hotel_cost_fully_inside_its_scroll_area_under_its_title() => Check();
    [Fact] public void AC15_at_1920_by_1080_the_Tourism_box_lists_the_variables_of_AC1_with_their_values() => Check();
    [Fact] public void AC15_at_1152_by_648_nineteen_boxes_in_tree_order_Tourism_seventeenth_at_row_5_column_1_under_Education() => Check();
    [Fact] public void AC15_at_1152_by_648_all_nineteen_boxes_have_the_same_size_fill_the_G3a_area_in_five_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC15_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC15_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC15_at_1152_by_648_scrolled_to_its_end_Tourism_shows_hotel_cost_fully_inside_its_scroll_area_under_its_title() => Check();
    [Fact] public void AC15_at_1152_by_648_the_Tourism_box_lists_the_variables_of_AC1_with_their_values() => Check();
    [Fact] public void AC15_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_nineteen_boxes_ends_4_units_left_of_it_Tourism_included() => Check();
    [Fact] public void AC15_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_nineteen_boxes_ends_within_1_unit_of_the_edge_Tourism_included() => Check();
    [Fact] public void AC15_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_nineteen_boxes_Tourism_included() => Check();
    [Fact] public void AC15_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_nineteen_boxes_ends_4_units_left_of_it_Tourism_included() => Check();
    [Fact] public void AC15_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_nineteen_boxes_ends_within_1_unit_of_the_edge_Tourism_included() => Check();
    [Fact] public void AC15_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_nineteen_boxes_Tourism_included() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(TourismSandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
