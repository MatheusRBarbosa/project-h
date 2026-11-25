using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 032 - The line being run is highlighted in the code area. The Godot side is checked in the two ways described in
// GodotProject.cs.
//
// Where each criterion is checked:
// - AC-1 to AC-6, AC-11, AC-12 [Scriptable], and AC-7's values [Look, values Scriptable]: HighlightRunningLineTests below
//   (game/tests/godot/spec032_highlight_running_line.gd). "Highlighted lines" are read from %CodeInput's
//   get_line_background_color, as the spec defines them; the checks never read the runner (a ProgramRunner cannot be read
//   from GDScript, and the spec's contract adds nothing for it). AC-7's colour is read as
//   %CodeInput.get_theme_color("run_line_color") and from ProjectTheme.tres (contract, amended after RED).
// - H3 "defined once ... the editor never repeats the value": HighlightRunningLineFilesTests below, a file search.
// - AC-8 [Build]: spec 027 AC-8's tests (CityStageAndCameraTests.AC8_main_scene_is_the_city_stage, spec 003 AC-22's import
//   and headless-run tests in MacosLookAndCaretTests), `dotnet build` and the headless `--build-solutions`.
// - AC-9 [Scriptable]: every check of spec 031 (RunApplyStopButtonsTests), unchanged.
// - AC-10 [Review]: HighlightRunningLineFilesTests guards what a file search can see (the Godot side reads CurrentFile and
//   CurrentLine); that the editor decides no line itself is read at verification.
//
// What no test here can judge, and stays a person's check in the running game (AC-7 [Look]):
// - Run a loop program at 1x: a soft yellow band steps from line to line about five times a second, goes back to the
//   `while` line each round, and the code stays readable on it.
// - Select text across the highlighted line: the selection shows over the band (the checks see only that the selection
//   and its colour are unchanged, not the order things are drawn in).

/// <summary>
/// Spec 032. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec032_highlight_running_line.gd</c>,
/// with the same name.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class HighlightRunningLineTests
{
    private const string CheckScript = "res://tests/godot/spec032_highlight_running_line.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-1: it follows the program (H1, H2) ---

    [Fact] public void AC1_the_highlight_follows_the_program_line_by_line_and_goes_at_the_end() => Check();

    // --- AC-2: waiting and pausing (H2) ---

    [Fact] public void AC2_the_highlight_rests_on_wait_month_while_waiting_and_paused_then_moves_straight_on() => Check();

    // --- AC-3: other files (H1) ---

    [Fact] public void AC3_the_highlight_shows_only_in_the_file_being_run_and_never_opens_a_file() => Check();
    /// <summary>H2: "updated at once ... when another file is opened".</summary>
    [Fact] public void AC3_H2_opening_the_file_being_run_shows_its_line_at_once() => Check();

    // --- AC-4: Stop, replace, end of pass (H1) ---

    [Fact] public void AC4_Stop_a_new_Run_and_the_end_of_a_pass_leave_no_line_highlighted() => Check();
    /// <summary>H2: "updated at once ... after Run, Apply and Stop", here an Apply replacing a Run.</summary>
    [Fact] public void AC4_H2_Apply_while_a_Run_plays_leaves_no_line_highlighted_at_once() => Check();

    // --- AC-5: caret, scroll and focus untouched (H4) ---

    [Fact] public void AC5_the_highlight_never_moves_the_caret_selection_scroll_or_focus_and_typing_goes_on() => Check();

    // --- AC-6: past the end (H1) ---

    [Fact] public void AC6_a_line_past_the_end_of_the_edited_text_is_not_highlighted_and_the_copy_runs_on() => Check();
    /// <summary>H2: "on every frame. So it is never more than one frame behind the runner."</summary>
    [Fact] public void AC6_H2_one_frame_after_the_text_is_set_again_the_running_line_is_highlighted_again() => Check();

    // --- AC-7: look (H3), the values ---

    /// <summary>AC-7 as amended after RED: read as %CodeInput.GetThemeColor("run_line_color").</summary>
    [Fact] public void AC7_CodeInput_resolves_the_theme_colour_run_line_color_to_FFF4C2() => Check();
    /// <summary>AC-7 as amended after RED: the project theme defines run_line_color for CodeEdit.</summary>
    [Fact] public void AC7_the_project_theme_defines_run_line_color_for_CodeEdit() => Check();
    [Fact] public void AC7_the_highlighted_line_is_filled_with_the_Run_line_colour_FFF4C2() => Check();
    [Fact] public void AC7_H3_text_colours_syntax_highlighting_caret_and_selection_are_unchanged() => Check();

    // --- AC-11: hidden and shown again (H2, added after RED) ---

    [Fact] public void AC11_shown_again_the_highlight_is_already_on_the_runners_line() => Check();
    /// <summary>H2: "These updates go on while the editor window is hidden (Ctrl+Tab)".</summary>
    [Fact] public void AC11_H2_while_the_window_is_hidden_the_highlight_keeps_following_the_runner() => Check();

    // --- AC-12: the sandbox (added after RED) ---

    [Fact] public void AC12_on_the_sandbox_the_highlight_follows_the_program_as_in_AC1() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(HighlightRunningLineTests), CheckScript);
}

/// <summary>
/// Spec 032 AC-7 ("read from where it is defined", H3 "defined once") and AC-10 [Review], the parts a file search can see.
/// No Godot needed. Comment lines are left out: naming something in a comment is not a use or a definition of it.
/// </summary>
public class HighlightRunningLineFilesTests
{
    private static readonly string[] GodotSideFolders = ["UI", "Stages", "Entities"];

    private static readonly string[] SearchedExtensions = [".cs", ".gd", ".tres", ".tscn"];

    /// <summary>#FFF4C2 as channels from 0 to 1.</summary>
    private static readonly double[] RunLine = [255 / 255.0, 244 / 255.0, 194 / 255.0];

    /// <summary>Half a step of an 8-bit channel, plus rounding (checks.gd COLOUR_TOLERANCE).</summary>
    private const double ChannelTolerance = 0.003;

    /// <summary>
    /// H3 (amended after RED): "It is defined once, in the project theme (res://UI/Theme/ProjectTheme.tres), as the colour
    /// theme item run_line_color of the CodeEdit type ... The editor reads it from there and never repeats the value."
    /// Across the Godot side's code, scenes and resources, the colour is written exactly once, in whatever form (a hex
    /// string, Color8(255, 244, 194), or a Color of 0-to-1 channels as a .tres stores it), and that once is the theme's
    /// CodeEdit/colors/run_line_color.
    /// </summary>
    [Fact]
    public void AC7_H3_the_Run_line_colour_FFF4C2_is_written_once_in_the_project_theme()
    {
        var found = new List<string>();
        var hex = new Regex(@"(?<![0-9A-Fa-f])#?FFF4C2(FF)?(?![0-9A-Fa-f])", RegexOptions.IgnoreCase);
        var bytes = new Regex(@"\bColor8\s*\(\s*255\s*,\s*244\s*,\s*194\b");
        var channels = new Regex(@"\bColor\s*\(\s*(?<r>[0-9]*\.?[0-9]+)[fFdD]?\s*,\s*(?<g>[0-9]*\.?[0-9]+)[fFdD]?\s*,\s*(?<b>[0-9]*\.?[0-9]+)[fFdD]?");

        foreach (var (file, number, line) in GodotSideLines(SearchedExtensions))
        {
            var count = hex.Matches(line).Count + bytes.Matches(line).Count
                + channels.Matches(line).Count(match => IsRunLine(match.Groups["r"].Value, match.Groups["g"].Value, match.Groups["b"].Value));
            for (var i = 0; i < count; i++)
            {
                found.Add($"game/{file}:{number}: {line.Trim()}");
            }
        }

        Assert.True(found.Count == 1,
            $"The Run line colour #FFF4C2 should be defined exactly once in game/UI/, game/Stages/ or game/Entities/ (H3); found it {found.Count} times:\n"
            + string.Concat(found.Select(entry => $"  {entry}\n")));
        Assert.True(found[0].StartsWith("game/UI/Theme/ProjectTheme.tres:", StringComparison.Ordinal) && found[0].Contains("CodeEdit/colors/run_line_color", StringComparison.Ordinal),
            $"The one place #FFF4C2 is written should be CodeEdit/colors/run_line_color in game/UI/Theme/ProjectTheme.tres (H3); it is:\n  {found[0]}");
    }

    /// <summary>
    /// AC-10: "The editor only reads CurrentFile and CurrentLine; which line runs is decided only by the runner." The part a
    /// file search can see: the Godot side reads both from the runner.
    /// </summary>
    [Theory]
    [InlineData("CurrentFile")]
    [InlineData("CurrentLine")]
    public void AC10_the_Godot_side_reads_the_runners_current_file_and_line(string member)
    {
        var pattern = new Regex(@"\.\s*" + member + @"\b");
        var found = GodotSideLines([".cs", ".gd"]).Where(entry => pattern.IsMatch(entry.Line)).ToArray();

        Assert.True(found.Length > 0,
            $"Nothing in game/UI/, game/Stages/ or game/Entities/ reads .{member}: the highlight must follow the runner's CurrentFile and CurrentLine (H1, AC-10).");
    }

    private static bool IsRunLine(string r, string g, string b)
    {
        double[] values =
        [
            double.Parse(r, CultureInfo.InvariantCulture),
            double.Parse(g, CultureInfo.InvariantCulture),
            double.Parse(b, CultureInfo.InvariantCulture),
        ];
        return values.Zip(RunLine).All(pair => Math.Abs(pair.First - pair.Second) <= ChannelTolerance);
    }

    private static IEnumerable<(string File, int Number, string Line)> GodotSideLines(string[] extensions)
    {
        var files = GodotSideFolders.SelectMany(GameFiles.FilesUnder)
            .Where(file => extensions.Any(extension => file.EndsWith(extension, StringComparison.OrdinalIgnoreCase)));
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                if (!IsComment(lines[index]))
                {
                    yield return (file, index + 1, lines[index]);
                }
            }
        }
    }

    private static bool IsComment(string line)
    {
        var text = line.TrimStart();
        return text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
            || text.StartsWith('#') || text.StartsWith(';');
    }
}
