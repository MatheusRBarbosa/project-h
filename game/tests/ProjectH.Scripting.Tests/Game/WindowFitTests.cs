using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 014 - The game fits its window: same interface size, more room. Nothing in game/Scripting/ changes; the
// criteria are about the Godot side, checked in the two ways described in GodotProject.cs.
//
// Changed by spec 029 (1920 x 1080 design size, the whole picture scales; D-077 supersedes D-056). Its "Changes to
// earlier specs" replaces AC-1, AC-3, AC-5 and AC-6 by spec 029's AC-1 and AC-3 to AC-7, and AC-7 by its AC-9. The
// checks of the replaced parts that no longer hold were removed (the settings, the clock bar, fonts and the New File
// dialog keeping their on-screen size, the 1152 x 648 layout cut off in a smaller window); spec 029's checks are in
// Spec029WindowScalingTests (spec029_1080p_window.gd).
//
// Where each criterion is checked:
// - AC-2, AC-3 at exactly 1920 x 1080 (where R1 still holds), AC-4 (restated by spec 029 in game units: 1920 x 1080 against
//   2560 x 1080), AC-6's "no part is scaled at 1920 x 1080", and AC-10's "the code editor scene loaded on its own does not
//   set it": WindowFitTests (spec014_window_fit.gd). "Laid out at W x H" is the sandbox full rect in the root window sized
//   W x H, so the project's stretch settings apply as in the running game.
// - AC-8: spec 003 AC-22's import and headless-run tests in MacosLookAndCaretTests, plus `dotnet build` and the headless
//   `--build-solutions`.
// - AC-9: the checks of specs 002, 003, 007 to 013, as changed by spec 029 (sizes in game units).
// - AC-10: WindowFitFilesTests guards what a file search can see (also spec 029 AC-12's first point).
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-10: that nothing changed under game/Scripting/, game/UI/ClockBar/, in the theme's look values, the ai language or
//   docs/ai-language.md (a review of the diff).

/// <summary>
/// Spec 014: the sandbox at other window sizes. Each test is one check of <c>game/tests/godot/spec014_window_fit.gd</c>,
/// with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class WindowFitTests
{
    private const string CheckScript = "res://tests/godot/spec014_window_fit.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-2, AC-10: minimum size ---

    [Fact] public void AC2_R3_once_the_sandbox_is_in_the_tree_its_window_cannot_be_smaller_than_1152_by_648() => Check();
    [Fact] public void AC10_the_code_editor_scene_on_its_own_sets_no_window_minimum_size() => Check();

    // --- AC-3 at exactly 1920 x 1080, AC-4 in game units ---

    [Fact] public void AC3_at_1920_by_1080_the_sandbox_fills_the_window() => Check();
    [Fact] public void AC3_at_1920_by_1080_the_editor_window_is_85_percent_and_centred() => Check();
    [Fact] public void AC3_at_1920_by_1080_the_title_bar_is_28px_high_and_the_dots_12px() => Check();
    [Fact] public void AC3_at_1920_by_1080_seventeen_equal_boxes_8px_apart_below_the_top_band() => Check();
    [Fact] public void AC4_R6_at_2560_by_1080_Files_Modules_and_the_Console_keep_their_1920_by_1080_size_in_game_units() => Check();
    [Fact] public void AC4_R6_at_2560_by_1080_the_code_area_is_544_game_units_wider_and_as_tall_as_at_1920_by_1080() => Check();

    // --- AC-6: at exactly 1920 x 1080 nothing is scaled ---

    [Fact] public void AC6_R1_at_1920_by_1080_no_part_of_the_sandbox_is_scaled() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => GameClockBarTests.ShouldShowEveryCheck(typeof(WindowFitTests), CheckScript);
}

/// <summary>
/// Spec 014 AC-10: what the review points say about the code of the Godot side. No Godot needed. These are guards:
/// they hold before the implementation and keep scaling by script and a second place setting the minimum size out.
/// Comment lines are left out.
/// </summary>
public class WindowFitFilesTests
{
    private static readonly string[] GodotSideFolders = ["UI", "Stages", "Entities"];

    /// <summary>Guard: "no script scales nodes, changes content_scale_*, or sets font sizes by window size."</summary>
    [Fact]
    public void AC10_no_script_scales_nodes_changes_the_content_scale_or_sizes_fonts_by_the_window()
    {
        var pattern = new Regex(
            @"\bContentScale\w*\s*=(?!=)|\bcontent_scale_\w+\s*=(?!=)|\.\s*Scale\s*=(?!=)|(^|[^\w.])Scale\s*=(?!=)|\bscale\s*=(?!=)"
            + @"|\bSetContentScale\w*\s*\(|\bset_content_scale_\w+\s*\(|\bSetScale\s*\(|\bset_scale\s*\("
            + @"|(FontSizeOverride|font_size_override|FontSize\s*=|font_size\s*=).*(GetWindow|get_window|GetViewport|get_viewport|VisibleRect|visible_rect|DisplayServer|ScreenGetSize|screen_get_size)");

        var found = Matches(pattern, CodeFiles());

        Assert.True(found.Count == 0, "A script scales nodes, changes the content scale or sizes fonts by the window; the fit must come from the stretch settings and the layout:\n" + string.Concat(found));
    }

    /// <summary>
    /// Guard: "The minimum window size is set in one place, by the sandbox (the main scene)". Changed by spec 027
    /// ("Changes to earlier specs": R3 and R4 hold for the City stage too, S3): the two stages set it, the sandbox and
    /// the City stage, each while it is in the tree; nothing else does.
    /// </summary>
    [Fact]
    public void AC10_the_minimum_window_size_is_set_only_by_the_stages()
    {
        var pattern = new Regex(@"\bMinSize\s*=(?!=)|\bmin_size\s*=(?!=)|\bSetMinSize\s*\(|\bset_min_size\s*\(|\bWindowSetMinSize\s*\(|\bwindow_set_min_size\s*\(");
        string[] stages = ["Stages/Sandbox/", "Stages/City/"];

        var outside = CodeFiles().Where(file => !stages.Any(stage => file.StartsWith(stage, StringComparison.Ordinal)));
        var found = Matches(pattern, outside);

        Assert.True(found.Count == 0, "The minimum window size is set outside the stages (game/Stages/Sandbox/, game/Stages/City/):\n" + string.Concat(found));
    }

    private static IEnumerable<string> CodeFiles()
        => GodotSideFolders.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase));

    private static List<string> Matches(Regex pattern, IEnumerable<string> files)
    {
        var found = new List<string>();
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                var text = lines[index].TrimStart();
                if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal) || text.StartsWith('#'))
                {
                    continue;
                }

                foreach (Match match in pattern.Matches(lines[index]))
                {
                    found.Add($"  game/{file}:{index + 1}: {match.Value.Trim()}\n");
                }
            }
        }

        return found;
    }
}
