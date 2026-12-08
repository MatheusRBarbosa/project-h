using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 037 - Telecom: towers with a circular range give the houses they reach signal and a little happiness. The criteria
// about the game; the Scripting criteria are in Telecom/, World/TelecomGridTests.cs and
// CodeAssistance/TelecomCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-23 (expand() on the City stage: budget 9200, a site at (20, 0, 40), the tower model there 4.25 s later, one circle
//   at once and no marker), AC-24 (a tower on (6, 0): one circle at (120, 0, 0), 16 markers; empty within a frame after
//   remove_tower), AC-25 (one grid: the new house's site at (-40, 0, -40), budget 8700), AC-26 (the City stage's Modules
//   panel), AC-31 (71 street pieces, then 59), D1 (the tower's model, no collision), D2 (the circle's colours), D3 (no
//   tower, nothing drawn; the marker model), D4 (markers follow the grid every frame and do not wait for sites), D5 (no
//   collision), D6 (a tower removed during its site) and B5 (no inspector property, a new stage has no tower):
//   TelecomGameTests below (game/tests/godot/spec037_telecom.gd).
// - AC-27 (nine boxes, Telecom at the right of the third row, every row shown, at 1920 x 1080 and 1152 x 648):
//   TelecomSandboxBoxesTests below (game/tests/godot/spec037_sandbox_boxes.gd).
// - A1 ("the view keeps no grid of its own") and D8 (the view reads RadiusMetres and Covers from Scripting):
//   TelecomFilesTests below, by reading the Godot side's files. D8's "no Tuning constant beyond those spec 016 AC-24
//   allows" is MonthStepEconomyFilesTests.AC24_the_Godot_side_uses_no_Tuning_constant_but_DefaultTaxRate.
// - Earlier Godot checks restated by this spec: spec 007 (AC13_ nine sections; AC-14's Telecom texts), spec 011 (AC7_ nine
//   boxes, AC8_ their texts with Telecom's constants, AC15_ nine boxes in three rows) and spec 011 AC-6 C4 (the editor
//   alone shows Telecom's constants); spec 014 AC3_ (nine boxes at 1920 x 1080); spec 033 AC-23 and spec 035 AC-22 (nine
//   boxes; Administration and Utilities keep their places); spec 003 AC-24 (the texts on the editor screen gain Telecom);
//   spec 018 AC-15 (happiness 85 - 2 x unattended patients, D-088).
//
// What no test here judges (a person's check):
// - D1 / the model note: on the City stage, after expand(), the tower on (1, 2) reads at a glance as a solarpunk telecom
//   mast (timber lattice, antennas and dish, greenery and solar panel at its base) and sits inside its streets.
// - D2: the circle is a soft sky-blue disc with a thin (about 0.4 m) edge that never flickers with the ground, from every
//   camera angle and zoom; overlapping circles simply overlap.
// - D3 / D-160: the no-signal badge (Cream face, Coral rim and slash, Anchor arcs) reads at a glance, faces the camera
//   (billboard, recommended) and floats clear above each house without signal.
// - AC-26 / AC-27's look: the ninth section and the ninth box, at 1920 x 1080 and 1152 x 648, nothing cut off.

/// <summary>Spec 037 AC-23 to AC-26, AC-31, D1 to D6 and B5. Every test is one check of <c>game/tests/godot/spec037_telecom.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class TelecomGameTests
{
    private const string CheckScript = "res://tests/godot/spec037_telecom.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC23_right_after_expand_the_budget_is_9200_and_a_site_stands_at_20_0_40() => Check();
    [Fact] public void AC23_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC23_right_after_expand_the_overlay_holds_one_circle_at_20_0_40_of_radius_100_and_no_marker() => Check();
    [Fact] public void AC23_D6_four_and_a_quarter_seconds_later_the_site_has_given_way_to_the_tower_model_at_20_0_40() => Check();
    [Fact] public void AC24_after_build_tower_6_0_the_overlay_holds_one_circle_at_120_0_0() => Check();
    [Fact] public void AC24_after_build_tower_6_0_16_markers_float_12_m_above_the_houses_without_signal() => Check();
    [Fact] public void AC24_after_remove_tower_6_0_the_overlay_is_empty_within_one_frame() => Check();
    [Fact] public void AC25_after_build_tower_1_2_and_Housing_expand_the_new_house_site_stands_at_minus40_0_minus40() => Check();
    [Fact] public void AC25_four_and_a_quarter_seconds_later_the_house_model_stands_at_minus40_0_minus40() => Check();
    [Fact] public void AC26_the_Modules_panel_of_the_City_stage_has_a_Telecom_section_after_Utilities() => Check();
    [Fact] public void AC26_the_Telecom_section_lists_the_6_variables_and_the_4_methods_of_AC1() => Check();
    [Fact] public void AC26_after_a_run_that_builds_a_tower_on_1_2_the_section_shows_tower_count_1_and_coverage_100() => Check();
    [Fact] public void AC31_after_build_tower_6_0_Streets_holds_71_pieces_the_59_as_before_and_the_12_of_block_3_0() => Check();
    [Fact] public void AC31_after_remove_tower_6_0_Streets_holds_the_59_again_within_one_frame() => Check();
    [Fact] public void D1_E_the_tower_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void D1_no_CollisionObject3D_under_Buildings_once_the_tower_stands() => Check();
    [Fact] public void D2_the_circle_is_a_sky_blue_disc_at_18_percent_with_an_edge_at_60_percent() => Check();
    [Fact] public void D3_with_the_starting_city_and_no_tower_the_overlay_is_empty() => Check();
    [Fact] public void D3_the_marker_model_is_a_badge_2_4_m_across_with_its_origin_at_its_centre() => Check();
    [Fact] public void D4_houses_added_by_the_host_get_their_markers_within_one_frame() => Check();
    [Fact] public void D4_a_house_still_shown_as_a_site_gets_a_marker() => Check();
    [Fact] public void D5_TelecomOverlay_holds_no_collision() => Check();
    [Fact] public void D6_a_tower_removed_while_its_site_stands_leaves_nothing_on_its_cell() => Check();
    [Fact] public void B5_City_has_no_inspector_property_for_towers() => Check();
    [Fact] public void B5_a_new_City_stage_starts_with_no_tower() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(TelecomGameTests), CheckScript);

    [Fact]
    public void The_telecom_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>Spec 037 AC-27. Every test is one check of <c>game/tests/godot/spec037_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class TelecomSandboxBoxesTests
{
    private const string CheckScript = "res://tests/godot/spec037_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC27_at_1920_by_1080_Telecom_is_the_ninth_box_at_the_right_of_the_third_row() => Check();
    [Fact] public void AC27_at_1920_by_1080_all_seventeen_boxes_are_the_same_size() => Check();
    [Fact] public void AC27_at_1920_by_1080_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() => Check();
    [Fact] public void AC27_at_1152_by_648_Telecom_is_the_ninth_box_at_the_right_of_the_third_row() => Check();
    [Fact] public void AC27_at_1152_by_648_all_seventeen_boxes_are_the_same_size() => Check();
    [Fact] public void AC27_at_1152_by_648_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(TelecomSandboxBoxesTests), CheckScript);

    [Fact]
    public void The_sandbox_box_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>
/// Spec 037 A1 and D8, the parts a file search can see (no Godot needed). Comment lines are left out. The Godot side is
/// game/UI, game/Stages and game/Entities.
/// </summary>
public class TelecomFilesTests
{
    private static readonly string[] GodotSideFolders = ["UI", "Stages", "Entities"];

    /// <summary>A1: "The City stage draws its buildings from it; the view keeps no grid of its own."</summary>
    [Fact]
    public void A1_the_Godot_side_makes_no_CityGrid_of_its_own()
    {
        var found = CodeMatches(new Regex(@"\bnew\s+CityGrid\b|\bCityGrid\s+\w+\s*=\s*new\b"));

        Assert.True(found.Count == 0, "The Godot side makes a CityGrid of its own; it draws from CityState.Grid (spec 037 A1):\n" + Lines(found));
    }

    /// <summary>A1: the view reads the city's grid.</summary>
    [Fact]
    public void A1_the_Godot_side_reads_CityState_Grid()
    {
        var found = CodeMatches(new Regex(@"\.\s*Grid\b"));

        Assert.True(found.Count > 0, "Nothing on the Godot side reads CityState.Grid (spec 037 A1: the City stage draws its buildings from it).");
    }

    /// <summary>D8: "The circle's radius in metres is TelecomState.RadiusMetres".</summary>
    [Fact]
    public void D8_the_Godot_side_reads_the_circle_radius_from_RadiusMetres()
    {
        var found = CodeMatches(new Regex(@"\bRadiusMetres\b"));

        Assert.True(found.Count > 0, "Nothing on the Godot side reads TelecomState.RadiusMetres (spec 037 D8).");
    }

    /// <summary>D8: "The houses that get a marker are the Housing buildings ... whose cell has TelecomState.Covers(x, z) false".</summary>
    [Fact]
    public void D8_the_Godot_side_asks_Covers_for_the_houses_without_signal()
    {
        var found = CodeMatches(new Regex(@"\.\s*Covers\s*\("));

        Assert.True(found.Count > 0, "Nothing on the Godot side calls TelecomState.Covers (spec 037 D8: no reach formula in a node script).");
    }

    /// <summary>The lines of the Godot side's .cs, .tscn and .gd files that match, comments left out.</summary>
    private static List<string> CodeMatches(Regex pattern)
    {
        var found = new List<string>();
        var files = GodotSideFolders.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase));
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                var text = lines[index].TrimStart();
                if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
                    || text.StartsWith('#') || text.StartsWith(';'))
                {
                    continue;
                }

                var code = lines[index];
                var comment = code.IndexOf("//", StringComparison.Ordinal);
                if (comment >= 0)
                {
                    code = code[..comment];
                }

                foreach (Match match in pattern.Matches(code))
                {
                    found.Add($"game/{file}:{index + 1}: {match.Value}");
                }
            }
        }

        return found;
    }

    private static string Lines(List<string> found) => string.Join("\n", found.Select(line => "  " + line));
}
