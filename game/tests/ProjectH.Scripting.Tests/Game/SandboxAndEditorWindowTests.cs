using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests.Game;

// Spec 011 - Sandbox stage, module boxes, and the code editor as a window. Nothing in game/Scripting changes for
// this spec (AC-30), so there is no language test here: the criteria are about the Godot project, checked in the two
// ways described in GodotProject.cs.
//
// Where each criterion is checked:
// - AC-1: AC1_main_scene_is_the_city_stage (below and in SandboxAndEditorWindowFilesTests), plus spec 003 AC-22's build,
//   import and headless-run tests in MacosLookAndCaretTests, and `dotnet build` and the headless `--build-solutions`.
//   Spec 027 changed the main scene to res://Stages/City/CityStage.tscn ("Changes to earlier specs"); the headless run
//   now runs the City stage, and every other check here still loads Sandbox.tscn itself.
// - AC-4: spec 007's checks of %City (AC-4, AC-5, AC-6, AC-30, AC-31 in CityNodeAndModulesPanelTests), now read on
//   the sandbox's %City.
// - AC-6: SandboxEditorAloneTests, a Godot run of its own so that the errors it prints can be told apart.
// - AC-29: the checks of specs 002, 003, 007, 008, 009 and 010, updated for "Changes to earlier specs": the main
//   scene (spec 003 AC-22), spec 007 AC-4 to AC-9 and AC-14 to AC-17 (and the AC-20 checks that set the city to 0)
//   and spec 008 AC-20 build a copy of the sandbox and use its %City and %CodeEditor.
// - AC-3 and AC-30 are by review. SandboxAndEditorWindowFilesTests guards the parts a file search can see.
//
// - AC-13 and AC-25, the parts that need time to pass (B4's refresh on its own, shown and hidden; since spec 015 A4,
//   that typing and hiding writes nothing): SandboxLiveValuesTests, a Godot run that lets the game run for a moment.
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-3 (the values saved on City moved unchanged; read both versions of the files once);
// - AC-13 (the saved values at launch and the remote tree in the running game);
// - of AC-14 and AC-26, how it looks on screen: the hairline under a box title, the 8 px inner spacing, the softness
//   of the window's shadow and the hairline under the title bar (the style values are checked below);
// - AC-15's look (Background colour, resizing and maximising, nothing crossing a box's rounded corners); the
//   geometry of B5 at 1152 x 648 is checked below;
// - AC-16 (clicking, hovering and selecting in the boxes);
// - AC-24 in the running game (the menus and the suggestion list on screen); what K3 and K4 state is checked below
//   (the code area's submenus, the suggestion list);
// - AC-25 closing the real game window and relaunching; quitting and leaving the tree while hidden are checked below,
//   that nothing is written while hidden (spec 015 A4: no autosave) in SandboxLiveValuesTests;
// - AC-27 (the window as a whole on screen, dots that do nothing under the mouse, no drag, no resize, following the
//   game window when resized or maximised); the frame's values are AC-26's checks, and that the title bar has no
//   text or button is checked below;
// - AC-28 (the editor inside unchanged, the dividers, spec 003 AC-12 measured to the window's body); that the
//   editor fills the body below the title bar is AC-17's check.
//
// W1: the editor window is a scene of its own; %CodeEditor, %TitleBar and the dots are reached through
// %CodeEditorWindow (sandbox_editor in checks.gd does it for the checks of specs 007 and 008).

/// <summary>
/// Spec 011: what the criteria say about the running game. Every test that is a single <c>Check()</c> is one check
/// of <c>game/tests/godot/spec011_sandbox_and_editor_window.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class SandboxAndEditorWindowTests
{
    private const string CheckScript = "res://tests/godot/spec011_sandbox_and_editor_window.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- The stage ---

    /// <summary>Changed by spec 027: the main scene is the City stage (S1).</summary>
    [Fact] public void AC1_main_scene_is_the_city_stage() => Check();
    [Fact] public void AC2_the_sandbox_loads_with_a_Control_root_and_the_Sandbox_script() => Check();
    [Fact] public void AC2_City_is_a_scene_unique_Node_with_the_CityNode_script() => Check();
    [Fact] public void AC2_ModuleBoxes_and_CodeEditorWindow_are_scene_unique_Controls() => Check();
    [Fact] public void AC2_CodeEditorWindow_is_an_instance_of_a_scene_under_UI() => Check();
    [Fact] public void AC2_CodeEditor_is_an_instance_of_the_code_editor_scene_reached_through_CodeEditorWindow() => Check();
    [Fact] public void AC2_TitleBar_is_reached_through_CodeEditorWindow() => Check();
    [Fact] public void AC2_the_code_editor_scene_on_its_own_has_no_City_node() => Check();
    [Fact] public void AC2_S1_the_sandbox_holds_no_2D_or_3D_world_and_no_camera() => Check();

    // --- One city ---

    [Fact] public void AC5_a_run_in_the_sandbox_reads_and_changes_the_sandbox_city() => Check();
    [Fact] public void AC5_after_the_run_the_housing_box_and_the_modules_panel_show_5_at_their_next_refresh() => Check();

    // --- Module boxes ---

    [Fact] public void AC7_ModuleBoxes_has_exactly_seventeen_direct_children_each_a_PanelContainer() => Check();
    [Fact] public void AC7_seventeen_boxes_titled_like_the_modules_in_order() => Check();
    [Fact] public void AC8_with_every_value_0_each_box_lists_its_variables_and_nothing_else() => Check();
    [Fact] public void AC8_with_the_city_of_spec_006_AC1_each_box_shows_every_value_as_print_does() => Check();
    [Fact] public void AC8_no_box_shows_a_method_or_the_hidden_health_values() => Check();
    [Fact] public void AC9_after_a_refresh_the_values_are_those_of_the_node() => Check();
    // Spec 031 ("Changes to earlier specs", spec 011 AC-10): the boxes show a run's change at their next refresh (B8).
    [Fact] public void AC10_after_a_run_that_succeeds_the_boxes_show_the_change_at_their_next_refresh() => Check();
    [Fact] public void AC10_after_a_run_that_fails_the_boxes_show_the_change_at_their_next_refresh() => Check();
    [Fact] public void AC11_the_boxes_refresh_every_half_second() => Check();
    [Fact] public void AC12_a_long_value_is_cut_off_with_an_ellipsis_and_does_not_wrap() => Check();

    // --- Module boxes: look values (how it looks on screen is a person's check) ---

    [Fact] public void AC14_each_box_is_white_with_10px_corners_and_the_card_shadow() => Check();
    [Fact] public void AC14_box_titles_are_inter_semibold_14_in_the_text_colour() => Check();
    [Fact] public void AC14_variable_names_are_jetbrains_mono_regular_13_in_the_text_colour() => Check();
    [Fact] public void AC14_values_are_jetbrains_mono_regular_13_secondary_and_right_aligned() => Check();

    // --- Module boxes: B5's geometry at the default window size (the rest of AC-15 is a person's check) ---

    [Fact] public void AC15_B5_seventeen_equal_boxes_in_three_columns_and_six_rows_8px_apart_below_the_top_band() => Check();
    [Fact] public void AC15_G3_every_row_is_inside_its_box_or_in_its_boxs_scroll_area() => Check();

    // --- The editor window ---

    [Fact] public void AC17_the_window_is_visible_at_launch() => Check();
    [Fact] public void AC17_the_window_is_85_percent_of_the_sandbox_and_centred() => Check();
    [Fact] public void AC17_the_code_editor_fills_the_window_body_below_the_title_bar() => Check();
    [Fact] public void AC17_the_code_area_has_keyboard_focus_at_launch() => Check();
    [Fact] public void AC18_toggle_code_editor_has_exactly_one_event_ctrl_tab() => Check();
    [Fact] public void AC19_ctrl_tab_hides_the_window_and_keeps_the_code() => Check();
    [Fact] public void AC19_ctrl_tab_again_shows_it_with_the_focus_and_the_caret_where_it_was() => Check();
    [Fact] public void AC19_a_held_keys_repeat_does_nothing() => Check();
    [Fact] public void AC19_releasing_the_keys_does_nothing() => Check();
    [Fact] public void AC19_ctrl_tab_with_shift_alt_or_meta_held_as_well_does_nothing() => Check();
    [Fact] public void AC19_with_the_window_hidden_and_nothing_focused_ctrl_tab_shows_it_with_the_focus_at_once() => Check();
    [Fact] public void AC20_tab_alone_still_indents_and_the_window_stays() => Check();
    [Fact] public void AC21_a_hidden_editor_takes_no_typing_and_F5_does_not_run() => Check();
    [Fact] public void AC21_hiding_and_showing_keeps_the_undo_history() => Check();
    [Fact] public void AC22_hiding_and_showing_keeps_the_open_file_the_files_the_console_and_the_folding() => Check();
    [Fact] public void AC23_ctrl_tab_does_nothing_while_the_new_file_dialog_is_open_and_works_once_it_is_cancelled() => Check();
    [Fact] public void AC23_ctrl_tab_does_nothing_while_the_files_menu_is_open_and_works_once_it_is_closed() => Check();
    [Fact] public void AC23_ctrl_tab_does_nothing_while_the_code_area_menu_is_open_and_works_once_it_is_closed() => Check();

    // --- What K3 and K4 state about popups and saving (AC-24 and AC-25 on screen are a person's check) ---

    [Fact] public void AC24_K3_ctrl_tab_does_nothing_while_a_submenu_of_the_code_area_menu_is_open() => Check();
    [Fact] public void AC24_K4_hiding_closes_the_suggestion_list_and_showing_does_not_bring_it_back() => Check();
    [Fact] public void AC25_K4_A4_quitting_while_the_window_is_hidden_keeps_the_applied_code_on_disk() => Check();
    [Fact] public void AC25_K4_A4_leaving_the_tree_while_the_window_is_hidden_keeps_the_applied_code_on_disk() => Check();

    // --- Window frame, title bar and dots: values (how they look on screen is a person's check) ---

    [Fact] public void AC26_title_bar_and_the_three_dots_are_inside_the_window() => Check();
    [Fact] public void AC26_the_window_is_a_panel_with_12px_corners_a_1px_hairline_border_and_the_window_shadow() => Check();
    [Fact] public void AC26_the_title_bar_is_a_panel_filled_with_the_side_surface_with_rounded_top_corners_only() => Check();
    [Fact] public void AC26_title_bar_is_28px_high_as_wide_as_the_window_inside_at_its_top() => Check();
    [Fact] public void AC26_dots_are_12px_filled_circles_in_the_macos_colours() => Check();
    [Fact] public void AC26_dots_are_in_order_8px_apart_and_the_first_12px_from_the_left_edge() => Check();
    [Fact] public void AC26_W5_dots_are_centred_vertically_in_the_title_bar() => Check();
    [Fact] public void AC26_dots_ignore_the_mouse() => Check();
    [Fact] public void AC27_W5_the_title_bar_has_no_text_and_no_buttons() => Check();

    // --- Structure ---

    [Fact] public void AC30_the_sandbox_holds_exactly_one_CityNode() => Check();
    [Fact] public void AC30_the_module_boxes_are_a_UI_component_in_a_folder_of_their_own() => Check();
    [Fact] public void AC30_the_editor_window_is_a_UI_component_in_a_folder_of_its_own() => Check();
    [Fact] public void AC30_the_sandbox_scene_holds_no_title_bar_or_dot_nodes() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(SandboxAndEditorWindowTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 011 AC-6 and C4: the code editor loaded on its own, with no city. Each test that is a single <c>Check()</c>
/// is one check of <c>game/tests/godot/spec011_editor_alone.gd</c>; that script runs alone, so everything Godot
/// printed during the run belongs to the editor on its own.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class SandboxEditorAloneTests
{
    private const string CheckScript = "res://tests/godot/spec011_editor_alone.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC6_the_editor_alone_applies_without_a_city() => Check();
    /// <summary>Spec 031 ("Changes to earlier specs", spec 011 AC-6): Run and Apply show their start lines.</summary>
    [Fact] public void AC6_the_editor_alone_runs_without_a_city_and_shows_the_Running_line() => Check();
    [Fact] public void AC6_after_applying_the_modules_panel_of_the_editor_alone_shows_building_count_0() => Check();
    [Fact] public void AC6_C4_the_modules_panel_of_the_editor_alone_shows_every_value_as_0() => Check();
    [Fact] public void AC6_the_editor_alone_holds_no_city_node() => Check();

    /// <summary>
    /// "It enters the tree with no error": the run of the script that loads the editor on its own prints no error
    /// line (spec 003 AC-22's meaning of "error"). Before the implementation the editor still holds its own City, so
    /// this one holds then too: it guards against an editor that fails to find a city once the node has moved.
    /// </summary>
    [Fact]
    public void AC6_the_editor_alone_enters_the_tree_with_no_error()
    {
        var checks = GodotChecks.Of(CheckScript);
        var errors = new GodotRun("", 0, checks.Output).Errors;

        Assert.True(
            errors.Count == 0,
            $"Loading the code editor on its own ({CheckScript}) printed errors:\n"
            + string.Concat(errors.Select(line => $"  {line}\n")) + "\n" + checks.Describe());
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(SandboxEditorAloneTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 011, added in the verify pass: what only happens as the game runs (B4's refresh every 0.5 s; K4's saving while
/// the editor is hidden, which spec 015 A4 turned into "nothing is written until Apply"), the parts of AC-13 and AC-25 a script can see. Each test is one check of
/// <c>game/tests/godot/spec011_live_values.gd</c>, which lets the scene tree run for about a second or two of game
/// time per check. The remote tree and the screen stay a person's check.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class SandboxLiveValuesTests
{
    private const string CheckScript = "res://tests/godot/spec011_live_values.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC13_B4_the_boxes_refresh_on_their_own_with_the_editor_shown() => Check();
    [Fact] public void AC13_B4_the_boxes_refresh_on_their_own_with_the_editor_hidden() => Check();
    [Fact] public void AC25_K4_A4_text_typed_just_before_hiding_is_not_written_while_the_game_runs() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(SandboxLiveValuesTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 011: what the criteria say about the files of the project (AC-1, AC-30). No Godot needed. The guards marked
/// as such hold before the implementation: they keep a copy of the module list or language logic out of the new
/// folders. Comment lines are left out: naming something in a comment is not a copy of it.
/// </summary>
public class SandboxAndEditorWindowFilesTests
{
    private const string SandboxScene = "Stages/Sandbox/Sandbox.tscn";
    private const string SandboxScript = "Stages/Sandbox/Sandbox.cs";

    /// <summary>Spec 027 S1: the main scene since spec 027.</summary>
    private const string CityStageScenePath = "res://Stages/City/CityStage.tscn";

    private static readonly Regex MainSceneLine = new(@"^\s*run/main_scene\s*=\s*""(?<value>[^""]*)""", RegexOptions.Compiled | RegexOptions.Multiline);
    private static readonly Regex SceneUid = new(@"^\[gd_scene\b[^\]]*\buid=""(?<uid>uid://[^""]+)""", RegexOptions.Compiled);

    /// <summary>Script-visible member names of spec 006 M1 that only a copy of the module list would hold (as spec 007 AC-26's guard).</summary>
    private static readonly string[] MemberNames =
    [
        "building_count", "staff_count", "waiting_time", "unattended_patients", "operational_cost",
        "housing_tax_rate", "commercial_tax_rate", "industry_tax_rate", "tax_revenue", "maintenance_cost",
        "set_tax_rate", "set_budget", "hire_staff", "fire_staff", "build_cost", "treatment_rate",
    ];

    /// <summary>AC-1, changed by spec 027: read from game/project.godot itself; a uid:// is followed to the scene that has it.</summary>
    [Fact]
    public void AC1_main_scene_in_project_godot_is_the_city_stage()
    {
        var settings = File.ReadAllText(GameFiles.PathOf("project.godot"));
        var match = MainSceneLine.Match(settings);
        Assert.True(match.Success, "game/project.godot has no run/main_scene line.");

        var value = match.Groups["value"].Value;
        var scene = value.StartsWith("uid://", StringComparison.Ordinal) ? SceneWithUid(value) ?? value : value;

        Assert.True(scene == CityStageScenePath, $"run/main_scene in game/project.godot is {value} ({scene}); expected {CityStageScenePath}.");
    }

    [Fact]
    public void AC30_the_sandbox_is_Stages_Sandbox_Sandbox_tscn_with_Sandbox_cs()
    {
        var missing = new[] { SandboxScene, SandboxScript }.Where(file => !File.Exists(GameFiles.PathOf(file))).ToArray();

        Assert.True(missing.Length == 0, $"Missing: {string.Join(", ", missing.Select(file => $"game/{file}"))}.");
    }

    /// <summary>Guard: "The boxes take module names, variable names and value texts from CityModules. No second copy of that list exists outside game/Scripting/."</summary>
    [Fact]
    public void AC30_no_copy_of_the_module_member_names_under_Stages()
    {
        var pattern = new Regex($@"\b({string.Join("|", MemberNames)})\b");

        var found = Matches(pattern, "Stages", ".cs", ".tscn", ".tres", ".gd");

        Assert.True(found.Count == 0, "The module list of spec 006 M1 is written out under game/Stages/; it must come from CityModules:\n" + Lines(found));
    }

    /// <summary>
    /// Guard: the module names come from CityModules (game/UI/ is guarded by spec 008 AC-28's test).
    /// Restated by spec 047 (its note for the qa-agent): the module's name, Environment, is also Godot's own resource type
    /// and the name of spec 027's WorldEnvironment node on the City stage. Neither is a copy of the module list, so the guard
    /// leaves out exactly those two: <c>[sub_resource type="Environment"</c> and <c>[node name="Environment" type="WorldEnvironment"</c>.
    /// </summary>
    [Fact]
    public void AC30_no_built_in_module_name_written_out_as_a_string_under_Stages()
    {
        Assert.NotEmpty(CityModules.All);
        var names = string.Join("|", CityModules.All.Select(module => Regex.Escape(module.Name)));
        var pattern = new Regex($@"""(?i:{names})""");
        string[] godotOwn = ["[sub_resource type=\"Environment\"", "[node name=\"Environment\" type=\"WorldEnvironment\""];

        var found = Matches(pattern, "Stages", ".cs", ".tscn", ".tres", ".gd")
            .Where(line => !(line.StartsWith("game/Stages/", StringComparison.Ordinal) && line.EndsWith(": \"Environment\"", StringComparison.Ordinal)
                && godotOwn.Any(own => SourceLineOf(line).StartsWith(own, StringComparison.Ordinal))))
            .ToList();

        Assert.True(found.Count == 0, "A built-in module name is written out as a string under game/Stages/; it must come from CityModules:\n" + Lines(found));
    }

    /// <summary>Guard: "Nothing under game/Stages/, game/UI/ or game/Entities/ reads ai code": none of them uses the lexer, the parser or the runtime.</summary>
    [Fact]
    public void AC30_no_lexer_parser_or_runtime_used_under_Stages_UI_or_Entities()
    {
        var pattern = new Regex(@"\bProjectH\.Scripting\.(Lexer|Parser|Runtime)\b");

        var found = new[] { "Stages", "UI", "Entities" }.SelectMany(folder => Matches(pattern, folder, ".cs")).ToList();

        Assert.True(found.Count == 0, "Language internals are used outside game/Scripting/:\n" + Lines(found));
    }

    /// <summary>
    /// Guard: "the sandbox scene holds no title-bar or dot nodes and its script draws none". Nothing under game/Stages/
    /// draws by hand: no _Draw override and no Draw… call in C#, no _draw or draw_… call in GDScript.
    /// </summary>
    [Fact]
    public void AC30_nothing_under_Stages_draws_by_hand()
    {
        var csharp = Matches(new Regex(@"\b_Draw\s*\(|\bDraw(Circle|Rect|StyleBox|Polygon|Polyline|Line|String|Texture|Arc|Primitive|Mesh)\s*\("), "Stages", ".cs");
        var gdscript = Matches(new Regex(@"\b_draw\s*\(|\bdraw_[a-z_]+\s*\("), "Stages", ".gd");

        var found = csharp.Concat(gdscript).ToList();
        Assert.True(found.Count == 0, "Something under game/Stages/ draws by hand; the title bar and the dots are nodes of the window's scene under game/UI/:\n" + Lines(found));
    }

    /// <summary>The res:// path of the scene under game/ whose header carries this uid, or null.</summary>
    private static string? SceneWithUid(string uid)
    {
        foreach (var file in GameFiles.GodotProjectFiles().Where(file => file.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase)))
        {
            var header = File.ReadLines(GameFiles.PathOf(file)).FirstOrDefault() ?? "";
            var match = SceneUid.Match(header);
            if (match.Success && match.Groups["uid"].Value == uid)
            {
                return "res://" + file;
            }
        }

        return null;
    }

    private static List<string> Matches(Regex pattern, string folder, params string[] extensions)
    {
        var found = new List<string>();
        foreach (var file in GameFiles.FilesUnder(folder).Where(file => extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)))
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

    /// <summary>Spec 047: the source line a <see cref="Matches"/> entry ("game/file:line: match") was found on, without its indentation.</summary>
    private static string SourceLineOf(string found)
    {
        var parts = found["game/".Length..].Split(':');
        return File.ReadAllLines(GameFiles.PathOf(parts[0]))[int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) - 1].TrimStart();
    }

    private static bool IsComment(string line)
    {
        var text = line.TrimStart();
        return text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
            || text.StartsWith('#') || text.StartsWith(';');
    }

    private static string Lines(IEnumerable<string> lines) => string.Concat(lines.Select(line => $"  {line}\n"));
}
