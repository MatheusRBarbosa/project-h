using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 033 - Administration: districts and the building types they allow. The criteria about the game; the Scripting
// criteria AC-1 to AC-20 and AC-24 to AC-28 are in Administration/AdministrationModuleTests.cs,
// World/DistrictPlacementTests.cs and CodeAssistance/AdministrationCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-21 (a district on the City stage sends the new workshop's site, then the workshop, to cell (10, 0)), AC-22 (the
//   Modules panel's Administration section) and A6 (no inspector property): AdministrationGameTests below
//   (game/tests/godot/spec033_administration.gd).
// - AC-23 (seven boxes, three rows, at 1920 x 1080 and 1152 x 648): AdministrationSandboxBoxesTests below
//   (game/tests/godot/spec033_sandbox_boxes.gd), with the restated checks of spec 011 (AC7_ seven boxes, AC8_ their
//   texts, AC15_B5_ three rows at the default size) and spec 014 (AC3_ three rows at 1920 x 1080).
// - Earlier Godot checks restated by this spec: spec 007 AC-13/AC-14/AC-20 (seven sections), spec 011 AC-7/AC-8/AC-15
//   (seven boxes, three rows), spec 011 AC-6 C4 (the editor alone shows district_count 0), spec 014 AC-3, spec 003
//   AC-24 (the texts on the editor screen gain Administration).
//
// What no test here judges: how the seventh box and the panel's section look on screen (a person's check in the
// sandbox at 1920 x 1080 and 1152 x 648: seven white cards, Administration alone at the left of the third row, nothing
// cut off).

/// <summary>Spec 033 AC-21, AC-22, A6. Every test is one check of <c>game/tests/godot/spec033_administration.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class AdministrationGameTests
{
    private const string CheckScript = "res://tests/godot/spec033_administration.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC21_after_the_Run_a_site_stands_at_200_0_0_the_centre_of_cell_10_0() => Check();
    [Fact] public void AC21_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC21_four_seconds_later_the_site_has_given_way_to_a_workshop_at_200_0_0() => Check();
    [Fact] public void AC22_the_Modules_panel_has_an_Administration_section_after_Health() => Check();
    [Fact] public void AC22_the_Administration_section_lists_district_count_and_the_two_methods_with_their_parameters() => Check();
    [Fact] public void AC22_after_a_run_that_creates_a_district_the_section_shows_district_count_1_at_its_next_refresh() => Check();
    [Fact] public void AC22_A6_City_has_no_inspector_property_for_districts() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(AdministrationGameTests), CheckScript);

    /// <summary>The run prints no script error: a script error would end a check without a clear result.</summary>
    [Fact]
    public void The_administration_checks_print_no_script_error() => NoScriptError(CheckScript);

    internal static void NoScriptError(string script)
    {
        var checks = GodotChecks.Of(script);
        var scriptErrors = checks.Output.Where(line => line.Contains("SCRIPT ERROR", StringComparison.Ordinal)).ToArray();
        Assert.True(scriptErrors.Length == 0, $"{script} printed script errors:\n  {string.Join("\n  ", scriptErrors)}\n\n{checks.Describe()}");
    }
}

/// <summary>Spec 033 AC-23. Every test is one check of <c>game/tests/godot/spec033_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class AdministrationSandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec033_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC23_at_1920_by_1080_Administration_is_the_seventh_box_at_the_left_of_the_third_row() => Check();
    [Fact] public void AC23_at_1920_by_1080_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() => Check();
    [Fact] public void AC23_at_1152_by_648_Administration_is_the_seventh_box_at_the_left_of_the_third_row() => Check();
    [Fact] public void AC23_at_1152_by_648_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(AdministrationSandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
