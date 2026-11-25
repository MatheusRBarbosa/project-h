using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Game;

// Spec 012 - Game clock: Month Year, speed and pause. The clock's rules (AC-1 to AC-9) are language-free and tested on
// GameClock in Simulation/GameClockTests.cs. The clock bar is checked in the two ways described in GodotProject.cs.
//
// Where each criterion is checked:
// - AC-10 to AC-17: GameClockBarTests (spec012_clock_bar.gd), checks that never let a frame pass; AC-17's button size
//   and AC-16 with real mouse clicks in GameClockLiveTests (spec012_clock_live.gd), where frames pass.
// - AC-18 and AC-19 [Look]: the parts U1, U2, U3 and U5 state as values or behaviour, in GameClockLiveTests.
// - AC-20: spec 003 AC-22's build, import and headless-run tests in MacosLookAndCaretTests (AC22_headless_import_prints_no_errors,
//   AC22_headless_run_prints_no_errors), which run the sandbox and so the bar, plus `dotnet build` and the headless
//   `--build-solutions`.
// - AC-21: the checks of spec 011 and of the specs it lists, unchanged (SandboxAndEditorWindowTests and the earlier suites).
// - AC-22: GameClockBarFilesTests guards what a file search can see; the bar's folder is a check of spec012_clock_bar.gd.
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-17: how the bar looks on screen, the 12 px and 8 px spacing, the icon shapes (two left triangles, pause bars or a
//   play triangle, two right triangles), and that the icon textures are white (the swap of %PauseButton.icon is AC-13's check);
// - AC-18: nothing covering the bar on screen and the look of it through a year of months (its rect is checked);
// - AC-19: the 10 s, 2.5 s and 20 s timed by a person, disabled buttons looking disabled, the icon swap on screen, typing, the caret
//   blink, Run, Ctrl+Tab and the boxes' refresh at 4x and paused (that Godot's time scale and pause are never touched is
//   AC-14), and leaving the real game window for 20 s (the focus-out notifications are checked);
// - AC-22: that the per-frame update is one Advance call with the frame's real time, and that nothing in the ai language
//   or docs/ai-language.md changed.

/// <summary>
/// Spec 012: the clock bar in a freshly loaded sandbox, with no frame passing. Every test that is a single <c>Check()</c>
/// is one check of <c>game/tests/godot/spec012_clock_bar.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class GameClockBarTests
{
    private const string CheckScript = "res://tests/godot/spec012_clock_bar.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-10: the bar ---

    [Fact] public void AC10_ClockBar_is_a_scene_unique_Control_of_the_sandbox_with_an_Advance_method() => Check();
    [Fact] public void AC10_the_five_parts_are_labels_and_buttons_inside_ClockBar_in_left_to_right_tree_order() => Check();
    [Fact] public void AC10_at_launch_the_date_is_January_2100_the_speed_1x_and_the_three_buttons_are_enabled() => Check();
    [Fact] public void AC10_each_button_has_no_text_and_an_icon_texture() => Check();
    [Fact] public void AC10_U2_the_saved_scenes_give_DateLabel_and_SpeedLabel_no_text() => Check();

    // --- AC-11 to AC-16 ---

    [Fact] public void AC11_ten_seconds_give_February_2100_and_115_more_January_2101() => Check();
    [Fact] public void AC12_speed_up_twice_gives_4x_disables_speed_up_and_a_month_lasts_2_5_seconds() => Check();
    [Fact] public void AC12_slow_down_three_times_from_4x_gives_half_disables_slow_down_and_a_month_lasts_20_seconds() => Check();
    [Fact] public void AC12_U4_pressing_a_speed_button_at_its_end_of_the_range_changes_nothing() => Check();
    [Fact] public void AC13_pause_stops_the_date_speed_can_change_while_paused_and_play_resumes() => Check();
    [Fact] public void AC13_the_pause_button_icon_swaps_to_play_and_back() => Check();
    [Fact] public void AC14_the_buttons_never_change_the_time_scale_or_pause_the_scene_tree() => Check();
    // AC-15 ("only time passes") no longer holds since spec 016: a month changes the city (Game/MonthStepEconomyTests).
    [Fact] public void AC16_the_three_buttons_have_focus_mode_None() => Check();
    [Fact] public void AC16_pressing_each_button_leaves_the_focus_in_the_code_area() => Check();
    [Fact] public void AC16_U4_the_three_buttons_have_no_keyboard_shortcut() => Check();

    // --- AC-17: look values (how it looks on screen is a person's check) ---

    [Fact] public void AC17_the_bar_is_a_white_card_with_10px_corners_and_the_card_shadow() => Check();
    [Fact] public void AC17_the_date_is_inter_semibold_14_in_the_text_colour_centred() => Check();
    [Fact] public void AC17_the_speed_is_inter_regular_13_in_the_secondary_text_colour_centred() => Check();
    [Fact] public void AC17_each_button_draws_nothing_normally_and_no_focus_outline() => Check();
    [Fact] public void AC17_under_the_mouse_each_button_has_the_tab_fill_with_6px_corners() => Check();
    [Fact] public void AC17_held_down_each_button_has_the_hairline_fill_with_6px_corners() => Check();
    [Fact] public void AC17_held_down_under_the_mouse_each_button_has_the_hairline_fill_with_6px_corners() => Check();
    [Fact] public void AC17_a_disabled_button_draws_no_fill() => Check();
    [Fact] public void AC17_icons_are_in_the_text_colour_and_the_line_number_colour_when_disabled() => Check();

    // --- AC-22: structure ---

    [Fact] public void AC22_the_bar_is_a_UI_component_in_a_folder_of_its_own() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ShouldShowEveryCheck(typeof(GameClockBarTests), CheckScript);

    internal static void ShouldShowEveryCheck(Type testClass, string script)
    {
        var tests = testClass
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(script).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{script} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 012: what needs frames to pass (the bar laid out, the clock running on its own). Each test is one check of
/// <c>game/tests/godot/spec012_clock_live.gd</c>, which lets the scene tree run for a few frames or about half a second
/// of real time per check.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class GameClockLiveTests
{
    private const string CheckScript = "res://tests/godot/spec012_clock_live.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC17_each_button_is_24_by_24_px() => Check();

    // Amended by spec 013 ("Changes to earlier specs", U1 and AC-18): 4 px from the top and 40 px high, was 6 px and 36 px.
    [Fact] public void AC18_U1_the_bar_is_centred_4px_from_the_top_40px_high_inside_the_top_band() => Check();
    [Fact] public void AC18_U1_the_bar_is_above_the_editor_window_and_over_no_module_box() => Check();
    [Fact] public void AC18_U2_the_parts_are_laid_out_left_to_right_inside_the_bar() => Check();
    [Fact] public void AC18_U1_the_bar_is_drawn_in_front_of_the_editor_window() => Check();
    [Fact] public void AC18_U1_every_button_can_be_clicked_with_the_editor_shown_and_hidden() => Check();
    [Fact] public void AC18_U5_the_bar_keeps_its_width_and_place_through_every_speed_and_a_year_of_months() => Check();
    [Fact] public void AC18_U5_the_bar_keeps_its_width_for_any_four_digit_year() => Check();

    [Fact] public void AC16_U4_clicking_each_button_while_typing_leaves_the_focus_in_the_code_area() => Check();

    [Fact] public void AC19_U3_the_bar_moves_the_date_on_by_itself_as_frames_pass() => Check();
    [Fact] public void AC19_U3_while_paused_frames_do_not_move_the_date_and_after_play_they_do() => Check();
    [Fact] public void AC19_U3_the_date_moves_on_by_itself_while_the_editor_is_hidden() => Check();
    [Fact] public void AC19_U3_the_date_keeps_moving_on_when_the_game_window_loses_focus() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => GameClockBarTests.ShouldShowEveryCheck(typeof(GameClockLiveTests), CheckScript);
}

/// <summary>
/// Spec 012 AC-22: what the review points say about the files of the project. No Godot needed. These are guards: they
/// hold before the implementation (the stub of GameClock is in its place) and keep month names, the speed list and
/// changes to Godot's time scale or pause out of the Godot side. Comment lines are left out.
/// </summary>
public class GameClockBarFilesTests
{
    private static readonly string[] GodotSideFolders = ["UI", "Stages", "Entities"];

    [Fact]
    public void AC22_GameClock_lives_in_Scripting_Simulation()
    {
        Assert.True(File.Exists(GameFiles.PathOf("Scripting/Simulation/GameClock.cs")), "game/Scripting/Simulation/GameClock.cs does not exist.");
        Assert.Equal("ProjectH.Scripting.Simulation", typeof(GameClock).Namespace);
        Assert.Equal("ProjectH.Scripting", typeof(GameClock).Assembly.GetName().Name);
    }

    /// <summary>Guard: "no month names … exist outside game/Scripting/". The bar takes the date text from its GameClock.</summary>
    [Fact]
    public void AC22_no_month_name_under_UI_Stages_or_Entities()
    {
        var pattern = new Regex(@"\b(January|February|March|April|May|June|July|August|September|October|November|December)\b");

        var found = GodotSideFolders.SelectMany(folder => Matches(pattern, folder, ".cs", ".tscn", ".tres", ".gd")).ToList();

        Assert.True(found.Count == 0, "A month name is written out on the Godot side; the date text must come from GameClock:\n" + Lines(found));
    }

    /// <summary>Guard: "no … speed list exist outside game/Scripting/". The bar takes the speed text and the buttons' states from its GameClock.</summary>
    [Fact]
    public void AC22_no_speed_list_or_speed_text_under_UI_Stages_or_Entities()
    {
        var number = @"[fFdDmM]?";
        var pattern = new Regex($@"×|0?\.5{number}\s*,\s*1(\.0+)?{number}\s*,\s*2(\.0+)?{number}\s*,\s*4");

        var found = GodotSideFolders.SelectMany(folder => Matches(pattern, folder, ".cs", ".tscn", ".tres", ".gd")).ToList();

        Assert.True(found.Count == 0, "The speed list or a speed text is written out on the Godot side; it must come from GameClock:\n" + Lines(found));
    }

    /// <summary>Guard: "Neither Engine.TimeScale nor the scene tree's pause is changed anywhere."</summary>
    [Fact]
    public void AC22_nothing_changes_the_time_scale_or_pauses_the_scene_tree()
    {
        var csharp = new Regex(@"\bTimeScale\s*=(?!=)|\.\s*Paused\s*=(?!=)|\bSetPause\s*\(");
        var gdscript = new Regex(@"\btime_scale\s*=(?!=)|\.\s*paused\s*=(?!=)|\bset_pause\s*\(|\bset\s*\(\s*[""&]?(time_scale|paused)");

        var files = GameFiles.GodotProjectFiles();
        var found = Matches(csharp, files.Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
            .Concat(Matches(gdscript, files.Where(file => file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase))))
            .ToList();

        Assert.True(found.Count == 0, "Godot's time scale or the scene tree's pause is changed; only the clock follows the speed and pause:\n" + Lines(found));
    }

    private static List<string> Matches(Regex pattern, string folder, params string[] extensions)
        => Matches(pattern, GameFiles.FilesUnder(folder).Where(file => extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)));

    private static List<string> Matches(Regex pattern, IEnumerable<string> files)
    {
        var found = new List<string>();
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                if (IsComment(lines[index]))
                {
                    continue;
                }

                foreach (Match match in pattern.Matches(lines[index]))
                {
                    found.Add($"game/{file}:{index + 1}: {match.Value}");
                }
            }
        }

        return found;
    }

    private static bool IsComment(string line)
    {
        var text = line.TrimStart();
        return text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
            || text.StartsWith('#') || text.StartsWith(';');
    }

    private static string Lines(IEnumerable<string> lines) => string.Concat(lines.Select(line => $"  {line}\n"));
}
