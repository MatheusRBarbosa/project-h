using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 043 - Education: four levels, schools with teachers, seats and months of study. The criteria about the game; the
// Scripting criteria are in Education/EducationModuleTests.cs, Education/EducationMonthStepTests.cs,
// World/SchoolPlacementTests.cs and CodeAssistance/EducationCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-24 (on the City stage, Education.build_school(level) gives budget 8000, 7000 or 5000, a site on cell (1, 2) at
//   (20, 0, 40), the 20 houses unchanged, and the school, high school or university model there 4.25 s later; after
//   remove_school nothing stands there within one frame), the three models of "Assets needed" (each within its lot, on y 0,
//   7.8, 10.3 and 11.4 m tall, origin at the lot centre, no collision), AC-25 (a new City node's seven Education properties
//   at 0, in the inspector, in an Education group right after Emergency's with Health's types and hints; the scenes load
//   with 0; a script reads and writes what the node holds) and AC-26's Modules panel part (an Education section right
//   after Emergency listing AC-1's members, building_count 1 after a run): EducationGameTests below
//   (game/tests/godot/spec043_education.gd).
// - AC-26's sandbox part (thirteen boxes in three columns and five rows, Education alone at row 5, column 1, equal fixed
//   boxes inside the window, the title at the top and the rows in one ScrollContainer 4 units apart, operational_cost fully
//   visible with the scroll area at its end, and spec 041's AC-33 for all thirteen boxes), at 1920 x 1080 and 1152 x 648:
//   EducationSandboxBoxesTests below (game/tests/godot/spec043_sandbox_boxes.gd).
// - Earlier Godot checks restated by this spec: spec 007 (N2's lists with the seven Education properties and their hints,
//   an eleventh inspector group "Education", AC13_ thirteen sections, AC14_ the Education section, spec 006 AC-1's city with
//   the new values at 0); spec 011 (AC7_ thirteen boxes, AC8_ their texts, AC15_ thirteen boxes in five rows) and spec 011
//   AC-6 C4 (the editor alone shows Education of a new city); spec 014 AC3_ (thirteen boxes in five rows at 1920 x 1080);
//   spec 033 AC-23, spec 035 AC-22, spec 037 AC-27 and spec 039 AC-22 (thirteen boxes, each a fifth of the height; Offices
//   ends 8 units above Education); spec 040 AC-28 and spec 041 AC-26 (thirteen boxes; Security and Emergency end 8 units
//   above the fifth row); spec 040 AC-20 (the inspector guard leaves out the Education group); spec 003 AC-24 (the texts on
//   the editor screen gain Education).
//
// What no test here judges (a person's check):
// - The models' look: on the City stage, after build_school, the school reads at a glance as a solarpunk basic school
//   (timber classroom wing, white entrance block with a clock, playground), the high school as a larger three-storey school
//   with a covered entrance and a basketball court, and the university as a classical hall with a portico and a Rose dome.
// - AC-26's look: the thirteenth section and the thirteenth box at 1920 x 1080 and 1152 x 648; the mouse wheel over the
//   Education box scrolls it.

/// <summary>Spec 043 AC-24 to AC-26 and the models. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec043_education.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class EducationGameTests
{
    private const string CheckScript = "res://tests/godot/spec043_education.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC24_right_after_build_school_BASIC_the_budget_is_8000_and_a_site_stands_at_20_0_40() => Check();
    [Fact] public void AC24_right_after_build_school_BASIC_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC24_four_and_a_quarter_seconds_after_build_school_BASIC_the_site_has_given_way_to_the_school_model_at_20_0_40() => Check();
    [Fact] public void AC24_after_remove_school_BASIC_nothing_stands_at_20_0_40_within_one_frame() => Check();
    [Fact] public void AC24_right_after_build_school_MIDDLE_the_budget_is_7000_and_a_site_stands_at_20_0_40() => Check();
    [Fact] public void AC24_four_and_a_quarter_seconds_after_build_school_MIDDLE_the_site_has_given_way_to_the_high_school_model_at_20_0_40() => Check();
    [Fact] public void AC24_after_remove_school_MIDDLE_nothing_stands_at_20_0_40_within_one_frame() => Check();
    [Fact] public void AC24_right_after_build_school_ADVANCED_the_budget_is_5000_and_a_site_stands_at_20_0_40() => Check();
    [Fact] public void AC24_four_and_a_quarter_seconds_after_build_school_ADVANCED_the_site_has_given_way_to_the_university_model_at_20_0_40() => Check();
    [Fact] public void AC24_after_remove_school_ADVANCED_nothing_stands_at_20_0_40_within_one_frame() => Check();
    [Fact] public void Assets_the_school_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_the_high_school_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_the_university_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_no_CollisionObject3D_under_Buildings_once_the_school_stands() => Check();
    [Fact] public void AC25_a_new_City_node_has_the_seven_Education_values_at_0() => Check();
    [Fact] public void AC25_the_inspector_shows_the_seven_Education_properties() => Check();
    [Fact] public void AC25_E2_each_Education_property_has_the_type_hint_and_range_of_its_Health_counterpart_in_an_Education_group() => Check();
    [Fact] public void AC25_E2_the_Education_group_comes_right_after_the_Emergency_group() => Check();
    [Fact] public void AC25_the_sandbox_and_the_City_stage_load_with_every_Education_value_0() => Check();
    [Fact] public void AC25_a_script_reads_the_EducationBasicSchools_and_EducationBasicTeachers_set_on_the_City_node() => Check();
    [Fact] public void AC26_the_Modules_panel_has_an_Education_section_right_after_Emergency() => Check();
    [Fact] public void AC26_the_Education_section_lists_the_10_variables_and_the_9_methods_of_AC1() => Check();
    [Fact] public void AC26_after_a_run_that_calls_build_school_BASIC_the_section_shows_building_count_1_at_its_next_refresh() => Check();

    /// <summary>B6: Education values are not saved between launches: the scenes do not store any Education value but 0.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC25_B6_the_scene_saves_no_Education_value_but_0_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.StartsWith("Education", StringComparison.Ordinal) && !line.EndsWith("= 0", StringComparison.Ordinal) && !line.EndsWith("= 0.0", StringComparison.Ordinal));
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(EducationGameTests), CheckScript);

    [Fact]
    public void The_education_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>
/// Spec 043 AC-26, the sandbox part. Every test is one check of <c>game/tests/godot/spec043_sandbox_boxes.gd</c>. Restated
/// by spec 045 (E2, AC-29): fourteen boxes, Transport beside Education on the fifth row, whose third cell stays empty.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class EducationSandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec043_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC26_at_1920_by_1080_seventeen_boxes_in_tree_order_Education_thirteenth_at_row_5_column_1() => Check();
    [Fact] public void AC26_at_1920_by_1080_all_seventeen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC26_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC26_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC26_at_1920_by_1080_scrolled_to_its_end_Education_shows_operational_cost_fully_inside_its_scroll_area_and_the_title_at_the_top() => Check();
    [Fact] public void AC26_at_1152_by_648_seventeen_boxes_in_tree_order_Education_thirteenth_at_row_5_column_1() => Check();
    [Fact] public void AC26_at_1152_by_648_all_seventeen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC26_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC26_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() => Check();
    [Fact] public void AC26_at_1152_by_648_scrolled_to_its_end_Education_shows_operational_cost_fully_inside_its_scroll_area_and_the_title_at_the_top() => Check();
    [Fact] public void AC26_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_4_units_left_of_it() => Check();
    [Fact] public void AC26_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_within_1_unit_of_the_edge() => Check();
    [Fact] public void AC26_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_seventeen_boxes() => Check();
    [Fact] public void AC26_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_4_units_left_of_it() => Check();
    [Fact] public void AC26_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_seventeen_boxes_ends_within_1_unit_of_the_edge() => Check();
    [Fact] public void AC26_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_seventeen_boxes() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(EducationSandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
