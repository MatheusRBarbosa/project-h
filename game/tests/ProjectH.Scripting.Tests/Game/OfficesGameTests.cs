using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 039 - Offices: office buildings for a higher-level revenue, empty until Education exists. The criteria about the
// game; the Scripting criteria are in Offices/OfficesModuleTests.cs, Offices/OfficesMonthStepTests.cs,
// World/OfficePlacementTests.cs and CodeAssistance/OfficesCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-19 (Offices.expand() on the City stage: budget 7500, a site on cell (1, 2) at (20, 0, 40), the office model there
//   4.25 s later, the 20 houses unchanged), F2 (the office's own model within its lot, no collision), AC-20 (a new City
//   node's and the stages' OfficesBuildingCount and EconomyOfficeTaxRate, G1's inspector properties and hints, a script
//   reads 5) and AC-21 (the Modules panel's Offices section after Telecom, office_tax_rate in Economy, building_count 1
//   after a run): OfficesGameTests below (game/tests/godot/spec039_offices.gd). AC-20's "Sandbox.tscn and CityStage.tscn
//   save EconomyOfficeTaxRate 5 explicitly" is read from the .tscn files below.
// - AC-22 (ten boxes in three columns and four rows, Offices at row 4, column 1, equal fixed boxes, the rows in one
//   ScrollContainer, Utilities scrolls, scroll bars, separation 4, a refresh keeps the scroll position, at 1920 x 1080
//   and 1152 x 648): OfficesSandboxBoxesTests below (game/tests/godot/spec039_sandbox_boxes.gd).
// - AC-26's City-stage part (Negocios' tint and border in #3FB6A8 within one frame): OfficesDistrictColourTests below
//   (game/tests/godot/spec039_district_colour.gd).
// - Earlier Godot checks restated by this spec: spec 007 (inspector groups AC4_ with an Offices group, N2's lists with the
//   five Offices properties and EconomyOfficeTaxRate and their hints, AC13_ ten sections, AC14_ the Offices section and
//   office_tax_rate in Economy, spec 006 AC-1's city with the new values at 0); spec 011 (AC7_ ten boxes, AC8_ their texts,
//   AC15_ ten boxes in four rows, AC15_G3 rows in the box or its scroll area) and spec 011 AC-6 C4 (the editor alone shows
//   Offices and office_tax_rate of a new city); spec 014 AC3_ (ten boxes in four rows at 1920 x 1080); spec 033 AC-23,
//   spec 035 AC-22 and spec 037 AC-27 (ten boxes, four rows, rows in a scroll area instead of "no scrolling"); spec 003
//   AC-24 (the texts on the editor screen gain Offices); spec 022 AC-3 (EconomyOfficeTaxRate is a new City node's other
//   non-zero value).
//
// What no test here judges (a person's check):
// - F2 / AC-19's look: on the City stage, after Offices.expand(), the model on cell (1, 2) reads at a glance as a modern
//   solarpunk workplace (glass, green terraces, roof garden, solar panels) next to the houses, inside its streets.
// - AC-21 / AC-22's look: the tenth section and the tenth box at 1920 x 1080 and 1152 x 648; the scroll bars of the long
//   boxes look like the editor's (spec 003) and the mouse wheel over a box scrolls it.
// - AC-26's look: the teal tint reads apart from Commercial's blue and Housing's yellow.

/// <summary>Spec 039 AC-19 to AC-21 and F2. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec039_offices.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class OfficesGameTests
{
    private const string CheckScript = "res://tests/godot/spec039_offices.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC19_right_after_expand_the_budget_is_7500_and_a_site_stands_at_20_0_40() => Check();
    [Fact] public void AC19_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC19_four_and_a_quarter_seconds_later_the_site_has_given_way_to_the_office_model_at_20_0_40() => Check();
    [Fact] public void F2_the_office_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void F2_no_CollisionObject3D_under_Buildings_once_the_office_stands() => Check();
    [Fact] public void AC20_a_new_City_node_has_OfficesBuildingCount_0_and_EconomyOfficeTaxRate_5() => Check();
    [Fact] public void AC20_a_new_City_node_has_every_Offices_value_0() => Check();
    [Fact] public void AC20_the_inspector_shows_the_five_Offices_properties_and_EconomyOfficeTaxRate() => Check();
    [Fact] public void AC20_G1_each_Offices_property_has_the_type_hint_and_range_of_its_Commercial_counterpart_in_an_Offices_group() => Check();
    [Fact] public void AC20_G1_EconomyOfficeTaxRate_is_a_float_from_0_to_100_in_the_Economy_group_like_EconomyIndustryTaxRate() => Check();
    [Fact] public void AC20_the_sandbox_and_the_City_stage_load_with_EconomyOfficeTaxRate_5_and_no_office() => Check();
    [Fact] public void AC20_a_script_on_the_sandbox_reads_Economy_office_tax_rate_5() => Check();
    [Fact] public void AC20_a_script_on_the_City_stage_reads_Economy_office_tax_rate_5() => Check();
    [Fact] public void AC21_the_Modules_panel_has_an_Offices_section_right_after_Telecom() => Check();
    [Fact] public void AC21_the_Offices_section_lists_the_6_variables_and_the_2_methods_of_AC1() => Check();
    [Fact] public void AC21_the_Economy_section_shows_office_tax_rate_right_after_industry_tax_rate() => Check();
    [Fact] public void AC21_after_a_run_that_calls_Offices_expand_the_section_shows_building_count_1_at_its_next_refresh() => Check();

    /// <summary>
    /// AC-20 / D2: "Sandbox.tscn and CityStage.tscn save EconomyOfficeTaxRate 5 explicitly", like the other three rates
    /// (D-069). Read in the City node's section of each scene file.
    /// </summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC20_the_scene_saves_EconomyOfficeTaxRate_5_explicitly_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.Contains("EconomyOfficeTaxRate = 5.0", section);
        Assert.DoesNotContain(section, line => line.StartsWith("OfficesBuildingCount", StringComparison.Ordinal) && line != "OfficesBuildingCount = 0");
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(OfficesGameTests), CheckScript);

    [Fact]
    public void The_offices_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 039 AC-22. Every test is one check of <c>game/tests/godot/spec039_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class OfficesSandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec039_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC22_at_1920_by_1080_twenty_boxes_in_tree_order_Offices_tenth_at_row_3_column_2() => Check();
    [Fact] public void AC22_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() => Check();
    [Fact] public void AC22_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    // Changed by spec 036 (A1, D2): the last Utilities row is storage_cost (the check was named after export_revenue).
    [Fact] public void AC22_at_1920_by_1080_Utilities_shows_a_scroll_bar_and_scrolled_to_its_end_storage_cost_is_fully_inside_its_scroll_area() => Check();
    [Fact] public void AC22_at_1920_by_1080_a_scroll_bar_shows_exactly_when_a_boxs_rows_are_taller_than_its_scroll_area_and_Administration_has_none() => Check();
    [Fact] public void AC22_at_1920_by_1080_the_rows_container_of_every_box_has_a_separation_of_2() => Check();
    [Fact] public void AC22_at_1920_by_1080_Refresh_leaves_the_Utilities_scroll_position_unchanged() => Check();
    [Fact] public void AC22_at_1152_by_648_twenty_boxes_in_tree_order_Offices_tenth_at_row_3_column_2() => Check();
    [Fact] public void AC22_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() => Check();
    [Fact] public void AC22_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    // Changed by spec 036 (A1, D2): the last Utilities row is storage_cost (the check was named after export_revenue).
    [Fact] public void AC22_at_1152_by_648_Utilities_shows_a_scroll_bar_and_scrolled_to_its_end_storage_cost_is_fully_inside_its_scroll_area() => Check();
    [Fact] public void AC22_at_1152_by_648_a_scroll_bar_shows_exactly_when_a_boxs_rows_are_taller_than_its_scroll_area_and_Administration_has_none() => Check();
    [Fact] public void AC22_at_1152_by_648_the_rows_container_of_every_box_has_a_separation_of_2() => Check();
    [Fact] public void AC22_at_1152_by_648_Refresh_leaves_the_Utilities_scroll_position_unchanged() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(OfficesSandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 039 AC-26, the City-stage part. Every test is one check of <c>game/tests/godot/spec039_district_colour.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class OfficesDistrictColourTests
{
    private const string CheckScript = "res://tests/godot/spec039_district_colour.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC26_within_one_frame_Negocios_shows_a_tint_80_by_100_m_centred_at_150_0_01_0_colour_3FB6A8_at_opacity_0_2() => Check();
    [Fact] public void AC26_within_one_frame_Negocios_shows_four_border_strips_colour_3FB6A8_at_opacity_0_7() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(OfficesDistrictColourTests), CheckScript);

    [Fact]
    public void The_district_colour_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
