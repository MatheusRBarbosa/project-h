using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 036 - Utilities storage. The criteria about the game; the Scripting criteria are in Utilities/StorageModuleTests.cs,
// Utilities/StorageMonthStepTests.cs, World/UtilityStoragePlacementTests.cs and CodeAssistance/StorageCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-15 (a Run of Utilities.build_storage() on the City stage: budget 8500, a site on cell (1, 2) at (20, 0, 40), the
//   storage model there 4 s later, the 20 houses unchanged), C2 (its own model, facing its street, no collision, within its
//   lot), AC-16 and D1 (UtilitiesStorageCount: 0 on a new node and in the scenes, read by scripts, its group, place and
//   range hint; stored is no inspector property) and AC-17's Modules panel after a run: UtilitiesStorageGameTests below
//   (game/tests/godot/spec036_utilities_storage.gd). D1's "not saved" for UtilitiesStorageCount other than 0 is read from
//   the .tscn files below.
// - AC-17's Modules panel lists (the five variables and two methods in the Utilities section) and D2 (the sandbox's
//   Utilities box gains the five rows and keeps scrolling): earlier Godot checks restated by this spec, each with a
//   "Changed by spec 036" comment: spec007_city_node_and_modules_panel.gd (PROPERTIES, WHOLE, SECTION_TEXTS, VARIABLE_COUNT,
//   SPEC006_AC1_CITY), spec011_sandbox_and_editor_window.gd and spec011_editor_alone.gd (VARIABLES, the values of a new
//   city, the inspector lists), spec035_utilities.gd (AC21_ the Utilities section, renamed after 19 variables and 6 methods)
//   and spec039_sandbox_boxes.gd (the Utilities box scrolled to its end shows storage_cost, renamed).
//
// What no test here judges (a person's check):
// - C2's look: on the City stage, after Utilities.build_storage(), the model on cell (1, 2) reads at a glance as a store of
//   energy and water (two white tanks with Aqua bands and planted domes, an Aqua battery block with Cream end caps and four
//   charge bars, a pipe and a cable), its front toward its street, and does not clash with the house on (0, 2) beside it.
// - D2's look: the Utilities box at 1920 x 1080 and 1152 x 648 scrolls to storage_cost with every value readable.

/// <summary>Spec 036 AC-15 to AC-17, C2 and D1. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec036_utilities_storage.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class UtilitiesStorageGameTests
{
    private const string CheckScript = "res://tests/godot/spec036_utilities_storage.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC15_after_the_Run_the_budget_is_8500_and_a_site_stands_at_20_0_40() => Check();
    [Fact] public void AC15_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC15_four_seconds_later_Buildings_holds_one_storage_model_at_20_0_40() => Check();
    [Fact] public void AC15_four_seconds_later_the_20_houses_still_stand_on_their_cells() => Check();
    [Fact] public void C2_the_site_and_the_storage_on_1_2_face_their_street_with_a_yaw_of_90() => Check();
    [Fact] public void C2_no_CollisionObject3D_under_Buildings_once_the_storage_stands() => Check();
    [Fact] public void C2_the_storage_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void AC16_a_new_City_node_has_UtilitiesStorageCount_0() => Check();
    [Fact] public void AC16_the_sandbox_and_the_City_stage_load_with_UtilitiesStorageCount_0() => Check();
    [Fact] public void AC16_with_UtilitiesStorageCount_2_a_script_reads_storage_count_2_and_storage_capacity_200() => Check();
    [Fact] public void D1_UtilitiesStorageCount_is_a_whole_number_from_0_in_the_Utilities_group_right_after_UtilitiesPlantCount() => Check();
    [Fact] public void D1_stored_is_not_an_inspector_property() => Check();
    [Fact] public void AC17_after_a_run_that_builds_a_storage_the_Utilities_section_shows_storage_count_1_and_storage_capacity_100() => Check();

    /// <summary>D1: 0 on a new node; the scenes write no other UtilitiesStorageCount, and no stored value at all.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void D1_the_scene_writes_no_storage_count_but_0_and_no_stored_value(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.StartsWith("UtilitiesStorageCount", StringComparison.Ordinal) && line != "UtilitiesStorageCount = 0");
        Assert.DoesNotContain(section, line => line.StartsWith("UtilitiesStored", StringComparison.Ordinal));
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(UtilitiesStorageGameTests), CheckScript);

    [Fact]
    public void The_storage_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
