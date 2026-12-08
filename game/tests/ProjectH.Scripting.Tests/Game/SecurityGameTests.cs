using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 040 - Security: police stations, crewed patrol cars, prisons and a crime index that lowers happiness. The criteria
// about the game; the Scripting criteria are in Security/SecurityModuleTests.cs, Security/SecurityMonthStepTests.cs,
// World/SecurityPlacementTests.cs and CodeAssistance/SecurityCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-26 (on the City stage: build_prison() alone returns false and changes nothing; Security.expand() gives budget 7500,
//   a site on cell (1, 2) at (20, 0, 40) and the police station model there 4.25 s later; expand() then build_prison()
//   gives budget 3500, a site on cell (2, 2) at (40, 0, 40) and the prison model there 4.25 s later), the two models of
//   "Assets needed" (within their lot, on y 0, origin at the lot centre, the heights of the model notes, no collision),
//   AC-27 (a new City node's five Security properties at 0, in the inspector, G2's group and Health's hints, a script reads
//   what the node holds), AC-20's inspector part (restated by spec 044: spec 039's guard that no property outside
//   Education is about educated people) and AC-28's Modules panel part (a Security section right after Offices,
//   building_count 1 after a run): SecurityGameTests below (game/tests/godot/spec040_security.gd).
// - AC-28's sandbox part (restated by spec 041: twelve boxes, Emergency now fills the third cell of the fourth row; was: eleven boxes in three columns and four rows, Security at row 4, column 2, the third cell of that
//   row empty, equal fixed boxes inside the window, the title at the top and the rows in one ScrollContainer, Security's
//   scroll bar and prison_cost fully visible at its end, at 1920 x 1080 and 1152 x 648): SecuritySandboxBoxesTests below
//   (game/tests/godot/spec040_sandbox_boxes.gd).
// - Earlier Godot checks restated by this spec: spec 007 (N2's lists with the five Security properties and their hints, a
//   ninth inspector group "Security" whose place is not stated, AC13_ eleven sections, AC14_ the Security section, spec
//   006 AC-1's city with the new values at 0); spec 011 (AC7_ eleven boxes, AC8_ their texts, AC15_ eleven boxes in four
//   rows) and spec 011 AC-6 C4 (the editor alone shows Security of a new city); spec 014 AC3_ (eleven boxes at 1920 x 1080);
//   spec 033 AC-23, spec 035 AC-22, spec 037 AC-27 and spec 039 AC-22 (eleven boxes instead of ten); spec 003 AC-24 (the
//   texts on the editor screen gain Security).
//
// What no test here judges (a person's check):
// - The models' look: on the City stage, after Security.expand() and Security.build_prison(), the station on (1, 2) reads at
//   a glance as a solarpunk police station (Indigo and Cream checker band, beacon, parking strip with three bays) and the
//   prison on (2, 2) as a compact, not grim, prison (ring block round a green courtyard, perimeter wall, corner watch post).
// - AC-28's look: the eleventh section and the eleventh box at 1920 x 1080 and 1152 x 648, and the mouse wheel over the
//   Security box scrolls it.

/// <summary>Spec 040 AC-20, AC-26 to AC-28 and the models. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec040_security.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class SecurityGameTests
{
    private const string CheckScript = "res://tests/godot/spec040_security.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC26_build_prison_alone_returns_false_the_budget_stays_10000_and_no_prison_or_site_appears() => Check();
    [Fact] public void AC26_right_after_expand_the_budget_is_7500_and_a_site_stands_at_20_0_40() => Check();
    [Fact] public void AC26_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC26_four_and_a_quarter_seconds_after_expand_the_site_has_given_way_to_the_police_station_model_at_20_0_40() => Check();
    [Fact] public void AC26_right_after_expand_and_build_prison_the_budget_is_3500_and_a_site_stands_at_40_0_40() => Check();
    [Fact] public void AC26_four_and_a_quarter_seconds_after_expand_and_build_prison_one_prison_model_stands_at_40_0_40() => Check();
    [Fact] public void Assets_the_police_station_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_the_prison_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_no_CollisionObject3D_under_Buildings_once_the_station_and_the_prison_stand() => Check();
    [Fact] public void AC27_a_new_City_node_has_the_five_Security_values_at_0() => Check();
    [Fact] public void AC27_the_inspector_shows_the_five_Security_properties() => Check();
    [Fact] public void AC27_G2_each_Security_property_has_the_type_hint_and_range_of_its_Health_counterpart_in_a_Security_group() => Check();
    [Fact] public void AC27_the_sandbox_and_the_City_stage_load_with_every_Security_value_0() => Check();
    [Fact] public void AC27_a_script_reads_the_SecurityBuildingCount_set_on_the_City_node() => Check();
    [Fact] public void AC20_restated_by_044_no_inspector_property_outside_Education_names_educated_people() => Check();
    [Fact] public void AC28_the_Modules_panel_has_a_Security_section_right_after_Offices() => Check();
    [Fact] public void AC28_the_Security_section_lists_the_14_variables_and_the_6_methods_of_AC1() => Check();
    [Fact] public void AC28_after_a_run_that_calls_Security_expand_the_section_shows_building_count_1_at_its_next_refresh() => Check();

    /// <summary>A4: Security values are not saved between launches: the scenes do not store any Security value but 0.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC27_A4_the_scene_saves_no_Security_value_but_0_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.StartsWith("Security", StringComparison.Ordinal) && !line.EndsWith("= 0", StringComparison.Ordinal) && !line.EndsWith("= 0.0", StringComparison.Ordinal));
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(SecurityGameTests), CheckScript);

    [Fact]
    public void The_security_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 040 AC-28, the sandbox part. Every test is one check of <c>game/tests/godot/spec040_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class SecuritySandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec040_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC28_at_1920_by_1080_seventeen_boxes_in_tree_order_Security_eleventh_at_row_4_column_2() => Check();
    [Fact] public void AC28_at_1920_by_1080_all_seventeen_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() => Check();
    [Fact] public void AC28_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC28_at_1920_by_1080_Security_shows_a_scroll_bar_and_scrolled_to_its_end_prison_cost_is_fully_inside_its_scroll_area() => Check();
    [Fact] public void AC28_at_1152_by_648_seventeen_boxes_in_tree_order_Security_eleventh_at_row_4_column_2() => Check();
    [Fact] public void AC28_at_1152_by_648_all_seventeen_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() => Check();
    [Fact] public void AC28_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC28_at_1152_by_648_Security_shows_a_scroll_bar_and_scrolled_to_its_end_prison_cost_is_fully_inside_its_scroll_area() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(SecuritySandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
