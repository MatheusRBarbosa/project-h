using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 047 - Environment: air and water quality, cleaning stations, and pollution that makes more people ill. The criteria
// about the game; the Scripting criteria are in EnvironmentModule/EnvironmentModuleTests.cs,
// EnvironmentModule/EnvironmentMonthStepTests.cs, World/CleaningStationPlacementTests.cs and
// CodeAssistance/EnvironmentCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-9 (EnvironmentStationCount: 0 on a new City node and in both stages, alone in an Environment group right after
//   Education's with HealthBuildingCount's type and range, no property for pollution or a quality, a launch reads 100 and
//   100, a script reads 2 and contract() leaves 1), AC-12 (on the City stage, expand() gives budget 7500, the 20 houses and
//   a site on (1, 2) at (20, 0, 40), the cleaning station model there 4.25 s later; contract() leaves nothing there within
//   one frame, site or model), AC-13 (the Modules panel's Environment section right after Leisure, its 10 variables and 2
//   methods, air_quality 100 at launch) and the model of "Assets needed" (within its lot, on y 0, 9.8 m tall, origin at
//   the lot centre, the vanes a node of their own at the top of the tower, no collision): EnvironmentGameTests below
//   (game/tests/godot/spec047_environment.gd).
// - AC-14 (sixteen boxes in three columns and six rows, Environment alone at row 6, column 1, equal fixed boxes inside the
//   window, the title at the top and the rows in one ScrollContainer 4 units apart, build_cost fully visible with the
//   scroll area at its end, and spec 041's AC-33 for all sixteen boxes), at 1920 x 1080 and 1152 x 648:
//   EnvironmentSandboxBoxesTests below (game/tests/godot/spec047_sandbox_boxes.gd).
// - Earlier Godot checks restated by this spec: spec 003 AC-24 (the texts on the editor screen gain Environment); spec 007
//   (MODULES, PROPERTIES, WHOLE, SECTIONS, SECTION_TEXTS, VARIABLE_COUNT and spec 006 AC-1's city gain Environment and
//   EnvironmentStationCount, AC4_ leaves the Environment group out of the order it checks, AC13_ sixteen sections); spec 011
//   (MODULES, VARIABLES, PROPERTIES, WHOLE, the texts at 0 and of spec 006 AC-1's city gain Environment, AC7_ sixteen boxes,
//   AC15_ sixteen boxes in six rows) and spec 011 AC-6 C4 (the editor alone shows Environment of a new city); spec 014 AC3_
//   (sixteen boxes in six rows at 1920 x 1080); spec 033 AC-23, spec 035 AC-22, spec 037 AC-27, spec 039 AC-22, spec 040
//   AC-28, spec 041 AC-26, spec 043 AC-26, spec 045 AC-29 and spec 046 AC-29 (sixteen boxes, each a sixth of the height;
//   the fifth row's boxes end 8 units above the sixth row); and, in C#, spec 011's AC-30 guard (SandboxAndEditorWindowTests)
//   leaves out Godot's own [sub_resource type="Environment"] and [node name="Environment" type="WorldEnvironment"].
//
// What no test here judges (a person's check):
// - The model's look on the City stage after AC-12's run: a low white building with a green roof and solar panels, a slim
//   air-filter tower with Lime bands and four vanes at the top, a Lime water-filter tank with pipes into the ground, a lawn
//   with wildflowers and trees; it faces the street like the other buildings.
// - The vanes' slow turn ("left to the game to animate", the model note): the spec gives no speed or axis, so nothing
//   here checks it.
// - AC-14's look: the sixteenth box at 1920 x 1080 and 1152 x 648; the mouse wheel over the Environment box scrolls it.

/// <summary>Spec 047 AC-9, AC-12, AC-13 and the model. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec047_environment.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class EnvironmentGameTests
{
    private const string CheckScript = "res://tests/godot/spec047_environment.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC12_once_expand_has_run_the_budget_is_7500_and_a_site_stands_at_20_0_40_with_the_20_houses() => Check();
    [Fact] public void AC12_once_expand_has_run_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC12_four_and_a_quarter_seconds_later_the_cleaning_station_model_stands_at_20_0_40_with_the_20_houses() => Check();
    [Fact] public void AC12_after_contract_once_the_model_stands_nothing_stands_at_20_0_40_within_one_frame() => Check();
    [Fact] public void AC12_after_contract_while_the_site_stands_nothing_stands_at_20_0_40_within_one_frame() => Check();
    [Fact] public void Assets_the_cleaning_station_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_the_cleaning_station_vanes_are_their_own_node_at_the_top_of_the_tower() => Check();
    [Fact] public void Assets_no_CollisionObject3D_under_Buildings_once_the_cleaning_station_stands() => Check();
    [Fact] public void AC9_a_new_City_node_has_EnvironmentStationCount_0() => Check();
    [Fact] public void AC9_EnvironmentStationCount_is_the_only_Environment_property_in_the_inspector_with_HealthBuildingCounts_type_and_range() => Check();
    [Fact] public void AC9_the_Environment_group_comes_right_after_the_Education_group() => Check();
    [Fact] public void AC9_no_inspector_property_holds_pollution_or_a_quality() => Check();
    [Fact] public void AC9_the_sandbox_and_the_City_stage_load_with_EnvironmentStationCount_0() => Check();
    [Fact] public void AC9_at_launch_both_stages_read_air_quality_and_water_quality_100() => Check();
    [Fact] public void AC9_a_script_reads_EnvironmentStationCount_2_and_contract_leaves_1() => Check();
    [Fact] public void AC13_the_Modules_panel_has_an_Environment_section_right_after_Leisure() => Check();
    [Fact] public void AC13_the_Environment_section_lists_the_10_variables_and_the_2_methods_of_AC1() => Check();
    [Fact] public void AC13_at_launch_the_Environment_section_shows_air_quality_100() => Check();

    /// <summary>C2, AC-9: both stages' saved starting city has 0 stations, and no scene saves pollution or a quality on City.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC9_C2_the_scene_saves_no_Environment_value_but_a_station_count_of_0_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.StartsWith("Environment", StringComparison.Ordinal) && line != "EnvironmentStationCount = 0");
        Assert.DoesNotContain(section, line => line.Contains("Pollution", StringComparison.OrdinalIgnoreCase) || line.Contains("Quality", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>"Assets needed": the model is in the game, where the spec's note puts it.</summary>
    [Fact]
    public void Assets_the_model_file_exists()
        => Assert.True(File.Exists(GameFiles.PathOf("assets/models/buildings/environment_cleaning_station.glb")), "assets/models/buildings/environment_cleaning_station.glb does not exist.");

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(EnvironmentGameTests), CheckScript);

    [Fact]
    public void The_environment_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 047 AC-14. Every test is one check of <c>game/tests/godot/spec047_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class EnvironmentSandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec047_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC14_at_1920_by_1080_sixteen_boxes_in_tree_order_the_fifteen_of_today_then_Environment_alone_at_row_6_column_1() => Check();
    [Fact] public void AC14_at_1920_by_1080_all_sixteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC14_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC14_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC14_at_1920_by_1080_scrolled_to_its_end_Environment_shows_build_cost_fully_inside_its_scroll_area_under_its_title() => Check();
    [Fact] public void AC14_at_1152_by_648_sixteen_boxes_in_tree_order_the_fifteen_of_today_then_Environment_alone_at_row_6_column_1() => Check();
    [Fact] public void AC14_at_1152_by_648_all_sixteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC14_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC14_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC14_at_1152_by_648_scrolled_to_its_end_Environment_shows_build_cost_fully_inside_its_scroll_area_under_its_title() => Check();
    [Fact] public void AC14_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_sixteen_boxes_ends_4_units_left_of_it_Environment_included() => Check();
    [Fact] public void AC14_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_sixteen_boxes_ends_within_1_unit_of_the_edge_Environment_included() => Check();
    [Fact] public void AC14_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_sixteen_boxes_Environment_included() => Check();
    [Fact] public void AC14_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_sixteen_boxes_ends_4_units_left_of_it_Environment_included() => Check();
    [Fact] public void AC14_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_sixteen_boxes_ends_within_1_unit_of_the_edge_Environment_included() => Check();
    [Fact] public void AC14_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_sixteen_boxes_Environment_included() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(EnvironmentSandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
