using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 061 - Children: a fifth of the people are children, who never work and only study at basic schools.
// The criterion about the game; the Scripting criteria are in Children/ChildrenTests.cs.
//
// Where each criterion is checked:
// - AC-13 (the City stage's Modules panel shows children last under Population with 20; the sandbox's Population box shows
//   it last, reachable by scrolling; every box's size and row spacing as before; the Modules card's narrowest width with one
//   section unfolded as before; the scrollbar strip; code assistance after Population. in the editor):
//   ChildrenGameTests below (game/tests/godot/spec061_children.gd). "A long value still goes on its own line without
//   widening the card" is spec 067's checks (LongValuesGameTests), which keep running unchanged.
// - F1 "No new City node property": the Contract test below reads the City node's script.
// - Earlier Godot checks restated by this spec (Population's rows and values), each with a "changed by spec 061" comment:
//   spec007_city_node_and_modules_panel.gd, spec011_editor_alone.gd, spec011_sandbox_and_editor_window.gd (VARIABLES and
//   the spec 006 city's values, children 240 of 1200), spec016_month_step.gd (city B's rate and Industry demand) and
//   spec059_service_budgets.gd (BUDGET_VARIABLES["Population"]).
//
// What no test here judges (a person's check):
// - The Population box at 1920 x 1080 and 1152 x 648: scrolling to children should feel like scrolling to any other row.

/// <summary>Spec 061 AC-13. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec061_children.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class ChildrenGameTests
{
    private const string CheckScript = "res://tests/godot/spec061_children.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC13_on_the_starting_City_stage_the_Population_section_lists_children_last_right_after_off_work_with_20() => Check();
    [Fact] public void AC13_at_1920_by_1080_the_Population_box_shows_children_last_and_scrolled_to_its_end_children_fully() => Check();
    [Fact] public void AC13_at_1152_by_648_the_Population_box_shows_children_last_and_scrolled_to_its_end_children_fully() => Check();
    [Fact] public void AC13_at_1920_by_1080_all_twenty_boxes_keep_their_size_and_place() => Check();
    [Fact] public void AC13_at_1152_by_648_all_twenty_boxes_keep_their_size_and_place() => Check();
    [Fact] public void AC13_at_1920_by_1080_every_box_is_about_198_units_tall_as_before() => Check();
    [Fact] public void AC13_at_1152_by_648_every_box_is_about_198_units_tall_as_before() => Check();
    [Fact] public void AC13_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before() => Check();
    [Fact] public void AC13_at_1152_by_648_every_boxs_rows_are_2_apart_as_before() => Check();
    [Fact] public void AC13_at_1152_by_648_with_only_Population_unfolded_the_cards_narrowest_width_is_still_165() => Check();
    [Fact] public void AC13_at_1152_by_648_with_only_Health_unfolded_the_cards_narrowest_width_is_still_197() => Check();
    [Fact] public void AC13_at_1152_by_648_with_only_Security_unfolded_the_cards_narrowest_width_is_still_204() => Check();
    [Fact] public void AC13_at_1152_by_648_with_only_Emergency_unfolded_the_cards_narrowest_width_is_still_220() => Check();
    [Fact] public void AC13_at_1152_by_648_with_only_Education_unfolded_the_cards_narrowest_width_is_still_275() => Check();
    [Fact] public void AC13_at_1152_by_648_the_Modules_cards_scroll_area_still_reserves_its_vertical_scrollbar() => Check();
    [Fact] public void AC13_in_the_editor_code_assistance_after_Population_dot_offers_children() => Check();

    /// <summary>F1, Contract: "No new City node property: children follows PopulationCount." The City node's script names no Children property.</summary>
    [Fact]
    public void Contract_the_City_node_has_no_property_for_children()
    {
        var files = GameFiles.FilesUnder("Entities").Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)).ToArray();
        Assert.True(files.Length > 0, "Setup: no .cs file under game/Entities/.");

        var found = files.SelectMany(file => File.ReadAllLines(GameFiles.PathOf(file))
                .Select((line, index) => (line, index))
                .Where(item => item.line.Contains("PopulationChildren", StringComparison.Ordinal))
                .Select(item => $"  {file}:{item.index + 1}: {item.line.Trim()}"))
            .ToArray();

        Assert.True(found.Length == 0, "The Godot side has a City node property for children:\n" + string.Join("\n", found));
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(ChildrenGameTests), CheckScript);

    [Fact]
    public void The_children_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
