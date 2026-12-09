using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 060 - Research centre: a building of its own that gives offices and high-tech workshops 10 % more revenue per worker.
// The criteria about the game; the Scripting criteria are in Research/ResearchCentreTests.cs.
//
// Where each criterion is checked:
// - AC-9 (a Run of Education.build_research_centre(6, -4) on the City stage: budget 4000, a site at (120, 0, -80), the model
//   building_research_centre.glb there 4.25 s later, both with a yaw of 180 (-Z), the 20 houses unchanged; after
//   remove_research_centre() nothing there within one frame), AC-10 (EducationResearchCentres on the City node, at launch and
//   while the stage runs) and the model of "Assets needed": ResearchCentreGameTests below
//   (game/tests/godot/spec060_research_centre.gd). AC-10's "not saved" is read from the .tscn files below.
// - AC-12 (the Modules panel's Education section and the sandbox's Education box, every box's size and row spacing, the
//   Modules card's narrowest width with one section unfolded, the scrollbar strip): ResearchCentreEditorGameTests below
//   (game/tests/godot/spec060_editor_and_sandbox.gd). The narrowest width with only Education unfolded is the one measured
//   at RED on a prototype of this spec (see that script). "A long value still goes on its own line without widening the
//   card" is spec 067's checks (LongValuesGameTests), which keep running unchanged.
// - Earlier Godot checks restated by this spec (Education's rows, the inspector's Education group, every type's model), each
//   with a "changed by spec 060" comment: see the comments in game/tests/godot/.
//
// What no test here judges (a person's check):
// - The model's look (C1, Assets needed): on the City stage, after Education.build_research_centre(6, -4), the model on
//   (6, -4) reads at a glance as a contemporary research campus (glass-and-timber lab, observatory dome, antenna dishes, green
//   roof with a Rose edge, solar panels, a test garden), apart from the classical university, its front toward its street.
// - The Education box at 1920 x 1080 and 1152 x 648: scrolling to research_bonus should feel like scrolling to any other row.

/// <summary>Spec 060 AC-9, AC-10 and Assets needed. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec060_research_centre.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class ResearchCentreGameTests
{
    private const string CheckScript = "res://tests/godot/spec060_research_centre.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC9_right_after_the_Run_the_budget_is_4000_and_a_site_stands_at_120_0_minus80_facing_minus_Z() => Check();
    [Fact] public void AC9_right_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC9_four_and_a_quarter_seconds_later_the_research_centre_model_stands_at_120_0_minus80_facing_minus_Z() => Check();
    [Fact] public void AC9_after_remove_research_centre_nothing_stands_at_120_0_minus80_within_one_frame() => Check();
    [Fact] public void AC10_a_new_City_node_has_EducationResearchCentres_0() => Check();
    [Fact] public void AC10_EducationResearchCentres_is_a_whole_number_from_0_in_the_Education_group_right_after_EducationAdvancedTeachers() => Check();
    [Fact] public void AC10_the_sandbox_and_the_City_stage_load_with_EducationResearchCentres_0() => Check();
    [Fact] public void AC10_set_to_1_before_launch_the_model_stands_on_20_0_40_right_after_Ready_with_no_site_facing_plus_X() => Check();
    [Fact] public void AC10_set_to_1_before_launch_a_Run_prints_research_centres_1() => Check();
    [Fact] public void AC10_raised_from_0_to_1_while_the_stage_runs_a_site_stands_at_20_0_40_within_one_frame_and_the_model_4_25_s_later() => Check();
    [Fact] public void AC10_a_Run_of_build_research_centre_makes_EducationResearchCentres_read_1() => Check();
    [Fact] public void Assets_the_research_centre_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_no_CollisionObject3D_under_Buildings_once_the_research_centre_stands() => Check();

    /// <summary>A8 (D-046): nothing is saved between launches; the scenes write no research centre count but 0.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC10_A8_the_scene_writes_no_research_centre_count_but_0(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.StartsWith("EducationResearchCentres", StringComparison.Ordinal) && line != "EducationResearchCentres = 0");
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(ResearchCentreGameTests), CheckScript);

    [Fact]
    public void The_research_centre_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 060 AC-12. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec060_editor_and_sandbox.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class ResearchCentreEditorGameTests
{
    private const string CheckScript = "res://tests/godot/spec060_editor_and_sandbox.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC12_on_a_new_launch_the_Education_section_lists_the_three_readings_last_with_0_6000_0() => Check();
    [Fact] public void AC12_the_Education_section_lists_build_research_centre_and_remove_research_centre_last_each_whole() => Check();
    [Fact] public void AC12_at_1920_by_1080_the_Education_box_shows_the_three_readings_after_budget_bonus_and_scrolled_to_its_end_research_bonus_fully() => Check();
    [Fact] public void AC12_at_1152_by_648_the_Education_box_shows_the_three_readings_after_budget_bonus_and_scrolled_to_its_end_research_bonus_fully() => Check();
    [Fact] public void AC12_at_1920_by_1080_all_twenty_boxes_keep_their_size_and_place() => Check();
    [Fact] public void AC12_at_1152_by_648_all_twenty_boxes_keep_their_size_and_place() => Check();
    [Fact] public void AC12_at_1920_by_1080_every_box_is_about_198_units_tall_as_before() => Check();
    [Fact] public void AC12_at_1152_by_648_every_box_is_about_198_units_tall_as_before() => Check();
    [Fact] public void AC12_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before() => Check();
    [Fact] public void AC12_at_1152_by_648_every_boxs_rows_are_2_apart_as_before() => Check();
    [Fact] public void AC12_at_1152_by_648_with_only_Education_unfolded_the_cards_narrowest_width_is_the_one_measured_at_RED_and_shows_build_research_centre_whole() => Check();
    [Fact] public void AC12_at_1152_by_648_with_only_Population_unfolded_the_cards_narrowest_width_is_still_165() => Check();
    [Fact] public void AC12_at_1152_by_648_with_only_Health_unfolded_the_cards_narrowest_width_is_still_197() => Check();
    [Fact] public void AC12_at_1152_by_648_with_only_Security_unfolded_the_cards_narrowest_width_is_still_204() => Check();
    [Fact] public void AC12_at_1152_by_648_with_only_Emergency_unfolded_the_cards_narrowest_width_is_still_220() => Check();
    [Fact] public void AC12_at_1152_by_648_the_Modules_cards_scroll_area_still_reserves_its_vertical_scrollbar() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(ResearchCentreEditorGameTests), CheckScript);

    [Fact]
    public void The_editor_and_sandbox_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
