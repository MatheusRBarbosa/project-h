using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Game;

// Spec 013 - Month progress bar under the clock controls. The clock rule (AC-1 to AC-5) is language-free and tested on
// GameClock in Simulation/MonthProgressTests.cs. The bar is checked in the two ways described in GodotProject.cs.
//
// Where each criterion is checked:
// - AC-6, AC-8, AC-9, AC-11 (values): MonthProgressBarTests (spec013_month_progress.gd), checks that never let a frame pass.
// - AC-7, AC-10, and M3/M4 with frames passing (AC-8, AC-9, AC-12 steps 1, 3 and 5): MonthProgressLiveTests
//   (spec013_month_progress_live.gd).
// - Spec 013's "Changes to earlier specs": spec 012's U1/AC-18 placement check is amended in place
//   (GameClockLiveTests.AC18_U1_the_bar_is_centred_4px_from_the_top_40px_high_inside_the_top_band).
// - AC-13: spec 003 AC-22's import and headless-run tests in MacosLookAndCaretTests, plus `dotnet build` and the headless
//   `--build-solutions`.
// - AC-14: the checks of specs 011 and 012 and of the specs they list (SandboxAndEditorWindowTests, GameClockBarTests,
//   GameClockLiveTests and the earlier suites), with the amendment above.
// - AC-15: MonthProgressFilesTests guards what reflection and a file search can see; that the bar belongs to the clock
//   bar's own scene is a check of spec013_month_progress.gd; that Godot's time scale and pause are never changed is
//   spec 012's GameClockBarFilesTests.AC22_nothing_changes_the_time_scale_or_pauses_the_scene_tree.
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-11: how the bar looks on screen and the clean rounded ends (the 4 px and 5 px spacing inside the card is AC-7's;
//   how the fill is drawn while narrower than its rounded corners is not checked, as the spec says);
// - AC-12: the 10 s, 2.5 s and 20 s a person times, that changing speed never makes the bar jump on screen, the card
//   being a little taller and still clear of the editor window and the boxes on screen, and no hover change seen;
// - AC-15: that the bar's value is set in the same per-frame Advance call that moves the clock (the checks only see
//   that %ClockBar.Advance sets it with no frame passing), and that nothing in the ai language or docs/ai-language.md
//   changed.

/// <summary>
/// Spec 013: the month progress bar in a freshly loaded sandbox, with no frame passing. Each test is one check of
/// <c>game/tests/godot/spec013_month_progress.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class MonthProgressBarTests
{
    private const string CheckScript = "res://tests/godot/spec013_month_progress.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-6: the node ---

    [Fact] public void AC6_MonthProgress_is_a_scene_unique_ProgressBar_inside_ClockBar() => Check();
    [Fact] public void AC6_its_range_is_0_to_1_and_it_is_empty_at_launch() => Check();
    [Fact] public void AC6_it_shows_no_percentage_and_fills_from_left_to_right() => Check();
    [Fact] public void AC6_its_value_is_not_rounded_to_a_step_coarser_than_0_001() => Check();
    [Fact] public void AC6_M4_it_ignores_the_mouse_never_takes_focus_and_has_no_tooltip() => Check();
    [Fact] public void AC6_M2_it_holds_no_text_or_marks() => Check();
    [Fact] public void AC6_it_comes_after_SpeedLabel_in_tree_order() => Check();

    // --- AC-8, AC-9: the bar follows the clock ---

    [Fact] public void AC8_a_quarter_then_three_quarters_then_February_starts_again_at_a_quarter() => Check();
    [Fact] public void AC8_the_speed_buttons_do_not_move_it_and_at_4x_one_second_adds_0_4() => Check();
    [Fact] public void AC8_M3_it_follows_the_clock_in_small_steps_and_is_full_just_before_the_next_month() => Check();
    [Fact] public void AC8_M3_a_full_bar_takes_2_5_seconds_at_4x_and_20_at_half_speed() => Check();
    [Fact] public void AC9_paused_the_bar_stays_and_after_play_it_fills_at_the_new_speed() => Check();

    // --- AC-11: look values (how it looks on screen is a person's check) ---

    [Fact] public void AC11_the_track_is_the_tab_fill_with_2px_corners_and_no_border() => Check();
    [Fact] public void AC11_the_fill_is_the_accent_with_2px_corners_and_no_border() => Check();

    // --- AC-15: structure ---

    [Fact] public void AC15_the_bar_is_part_of_the_clock_bar_component() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => GameClockBarTests.ShouldShowEveryCheck(typeof(MonthProgressBarTests), CheckScript);
}

/// <summary>
/// Spec 013: what needs frames to pass (the bar laid out, the clock running on its own, real mouse input). Each test is
/// one check of <c>game/tests/godot/spec013_month_progress_live.gd</c>.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class MonthProgressLiveTests
{
    private const string CheckScript = "res://tests/godot/spec013_month_progress_live.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC7_MonthProgress_is_under_the_row_as_wide_as_it_and_3px_high() => Check();
    [Fact] public void AC7_ClockBar_is_40px_high_4px_from_the_top_and_centred() => Check();
    [Fact] public void AC7_the_row_is_4px_below_the_card_top_the_bar_4px_below_the_row_and_5px_above_the_card_bottom() => Check();
    [Fact] public void AC10_the_widths_of_ClockBar_and_MonthProgress_do_not_change() => Check();
    [Fact] public void AC8_M3_the_bar_fills_by_itself_as_frames_pass() => Check();
    [Fact] public void AC9_M3_while_paused_frames_do_not_move_the_bar_and_after_play_they_do() => Check();
    [Fact] public void AC12_M4_the_mouse_passes_through_the_bar_and_a_click_on_it_leaves_the_focus_in_the_code_area() => Check();
    [Fact] public void AC12_M4_dragging_across_the_bar_changes_neither_the_bar_nor_the_date() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => GameClockBarTests.ShouldShowEveryCheck(typeof(MonthProgressLiveTests), CheckScript);
}

/// <summary>
/// Spec 013 AC-15: what the review points say about the code. No Godot needed. These are guards: they hold before the
/// implementation (the stub of MonthProgress is in its place) and keep the length of a month out of the Godot side.
/// Comment lines are left out.
/// </summary>
public class MonthProgressFilesTests
{
    private static readonly string[] GodotSideFolders = ["UI", "Stages", "Entities"];

    /// <summary>Guard: "MonthProgress is a member of GameClock in game/Scripting/Simulation/", read-only, a double.</summary>
    [Fact]
    public void AC15_MonthProgress_is_a_read_only_double_of_GameClock()
    {
        var property = typeof(GameClock).GetProperty("MonthProgress", BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, "GameClock has no public instance property MonthProgress.");
        Assert.Equal(typeof(double), property!.PropertyType);
        Assert.True(property.GetMethod is { IsPublic: true }, "GameClock.MonthProgress has no public getter.");
        Assert.True(property.SetMethod is null || !property.SetMethod.IsPublic, "GameClock.MonthProgress can be set by a host.");
        Assert.Equal("ProjectH.Scripting.Simulation", typeof(GameClock).Namespace);
        Assert.True(File.Exists(GameFiles.PathOf("Scripting/Simulation/GameClock.cs")), "game/Scripting/Simulation/GameClock.cs does not exist.");
    }

    /// <summary>
    /// Guard: "takes its value only from the bar's GameClock; no length of a month … is repeated outside game/Scripting/".
    /// Nothing on the Godot side divides by the length of a month (10 s, or GameClock.SecondsPerMonth) or multiplies by its
    /// inverse to work out the progress itself.
    /// </summary>
    [Fact]
    public void AC15_the_Godot_side_does_not_work_out_the_month_progress_itself()
    {
        var number = @"[fFdDmM]?\b";
        var pattern = new Regex($@"/\s*\(?\s*((GameClock\s*\.\s*)?SecondsPerMonth\b|10(\.0*)?{number})|\*\s*0?\.10*{number}");

        var found = new List<string>();
        foreach (var file in GodotSideFolders.SelectMany(GameFiles.FilesUnder)
                     .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase)))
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
                    found.Add($"  game/{file}:{index + 1}: {match.Value}\n");
                }
            }
        }

        Assert.True(found.Count == 0, "The Godot side works with the length of a month; the bar's value must come from GameClock.MonthProgress:\n" + string.Concat(found));
    }
}
