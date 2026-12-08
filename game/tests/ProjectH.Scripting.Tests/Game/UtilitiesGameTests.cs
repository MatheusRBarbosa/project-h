using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 035 - Utilities: one resource, plants, buying and selling. The criteria about the game; the Scripting criteria are
// in Utilities/UtilitiesModuleTests.cs, Utilities/UtilitiesMonthStepTests.cs, World/UtilityPlantPlacementTests.cs and
// CodeAssistance/UtilitiesCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-19 (a Run of Utilities.build_plant() on the City stage: budget 8000, a site on cell (2, 3) at (40, 0, 60), the plant
//   model there 4 s later, the 20 houses unchanged), E2 (the plant's own model, no collision, within its lot), AC-20 (a new
//   City node's and the stages' plant count and prices, F1's inspector groups and hints, a script reads 15) and AC-21 (the
//   Modules panel's Utilities section and the two prices): UtilitiesGameTests below (game/tests/godot/spec035_utilities.gd).
//   AC-20's "the scenes write the two prices explicitly" is read from the .tscn files below.
// - AC-22 (eight boxes, Utilities in the middle of the third row, every row shown, at 1920 x 1080 and 1152 x 648):
//   UtilitiesSandboxBoxesTests below (game/tests/godot/spec035_sandbox_boxes.gd).
// - Earlier Godot checks restated by this spec: spec 007 (inspector groups AC4_ seven groups, N2's lists with
//   UtilitiesPlantCount and the two prices and their hints, AC13_ eight sections, AC14_ the Utilities section and the two
//   prices in Economy, spec 006 AC-1's city with the new values at 0); spec 011 (AC7_ eight boxes, AC8_ their texts, AC15_
//   eight boxes in three rows) and spec 011 AC-6 C4 (the editor alone shows the Utilities values of a new city); spec 014
//   AC3_ (eight boxes at 1920 x 1080); spec 033 AC-23 (Administration still seventh, no longer alone on its row); spec 003
//   AC-24 (the texts on the editor screen gain Utilities); spec 016's city B (the two prices set to 0, D-122, so its money
//   holds); spec 022 AC-3 (the two prices are the new City node's other non-zero values).
//
// What no test here judges (a person's check):
// - E2 / AC-19's look: on the City stage, after building a plant, the model on cell (2, 3) reads at a glance as making
//   power and pumping water (solar rows, water tank, pump house, the sign with a drop and a bolt), sits inside its streets
//   and does not clash with the houses next to it.
// - AC-21 / AC-22's look: the eighth box and the eighth section, at 1920 x 1080 and 1152 x 648: eight white cards in three
//   rows, Utilities in the middle of the third, nothing cut off, the values readable.

/// <summary>Spec 035 AC-19 to AC-21 and E2. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec035_utilities.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class UtilitiesGameTests
{
    private const string CheckScript = "res://tests/godot/spec035_utilities.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC19_after_the_Run_the_budget_is_8000_and_a_site_stands_at_40_0_60() => Check();
    [Fact] public void AC19_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC19_four_seconds_later_the_site_has_given_way_to_a_utility_plant_at_40_0_60() => Check();
    [Fact] public void AC19_four_seconds_later_the_20_houses_still_stand_on_their_cells() => Check();
    [Fact] public void AC19_E2_no_CollisionObject3D_under_Buildings_once_the_plant_stands() => Check();
    [Fact] public void AC19_E2_the_plant_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void AC20_a_new_City_node_has_UtilitiesPlantCount_0_and_the_prices_15_and_5() => Check();
    [Fact] public void AC20_the_sandbox_and_the_City_stage_load_with_the_prices_15_and_5_and_no_plant() => Check();
    [Fact] public void AC20_a_script_on_the_sandbox_reads_Economy_utility_import_price_15() => Check();
    [Fact] public void AC20_a_script_on_the_City_stage_reads_Economy_utility_import_price_15() => Check();
    [Fact] public void AC20_F1_UtilitiesPlantCount_is_a_whole_number_from_0_in_a_Utilities_group_after_Health() => Check();
    [Fact] public void AC20_F1_the_two_prices_are_decimals_not_below_0_in_the_Economy_group_after_EconomyMaintenanceCost() => Check();
    [Fact] public void AC21_the_Modules_panel_has_a_Utilities_section_after_Administration() => Check();
    // Changed by spec 036 (AC-1, D2): the check was named AC21_the_Utilities_section_lists_the_14_variables_and_the_4_methods_of_AC1.
    [Fact] public void AC21_the_Utilities_section_lists_the_19_variables_and_the_6_methods_of_AC1_and_spec_036() => Check();
    [Fact] public void AC21_the_Economy_section_shows_the_two_prices_as_the_sandbox_has_them() => Check();
    [Fact] public void AC21_after_a_run_that_buys_10_the_section_shows_ordered_10_at_its_next_refresh() => Check();

    /// <summary>
    /// AC-20: "Sandbox.tscn and CityStage.tscn write the two prices explicitly (EconomyUtilityImportPrice = 15.0,
    /// EconomyUtilityExportPrice = 5.0); UtilitiesPlantCount 0 is the default and need not be written". Read in the City
    /// node's section of each scene file.
    /// </summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC20_the_scene_writes_the_two_prices_explicitly_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.Contains("EconomyUtilityImportPrice = 15.0", section);
        Assert.Contains("EconomyUtilityExportPrice = 5.0", section);
        Assert.DoesNotContain(section, line => line.StartsWith("UtilitiesPlantCount", StringComparison.Ordinal) && line != "UtilitiesPlantCount = 0");
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(UtilitiesGameTests), CheckScript);

    [Fact]
    public void The_utilities_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 035 AC-22. Every test is one check of <c>game/tests/godot/spec035_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class UtilitiesSandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec035_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC22_at_1920_by_1080_Utilities_is_the_eighth_box_at_the_right_of_the_second_row() => Check();
    [Fact] public void AC22_at_1920_by_1080_all_twenty_boxes_are_the_same_size() => Check();
    [Fact] public void AC22_at_1920_by_1080_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() => Check();
    [Fact] public void AC22_at_1152_by_648_Utilities_is_the_eighth_box_at_the_right_of_the_second_row() => Check();
    [Fact] public void AC22_at_1152_by_648_all_twenty_boxes_are_the_same_size() => Check();
    [Fact] public void AC22_at_1152_by_648_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(UtilitiesSandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
