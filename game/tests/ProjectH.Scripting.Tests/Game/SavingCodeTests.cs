using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 010 - Saving the player's code between launches, the Godot side. The Scripting side (AC-1 to AC-14) is in
// SavingCode/SavedProjectTests.cs.
//
// The player's real save is never touched by a test run:
// - every check script gives each code editor a fresh, empty folder of the check's own before it enters the tree
//   (use_own_save_folder in game/tests/godot/checks.gd), deletes it after the check, and reports a code editor
//   that entered the tree without one (AC-30);
// - every Godot run that starts the game (the check scripts and the headless run of the main scene) gets a
//   user data folder of its own (HeadlessGodot.Run in GodotProject.cs), so even user://project is not the player's.
//
// Spec 015 (A4 to A6) changed this spec: only a successful Apply saves (no autosave; opening or creating a file,
// quitting and leaving the tree write nothing), save failures are shown only at Apply, and at launch the loaded code is
// applied. The checks of AC-15 to AC-25 and AC-35 follow the changed criteria (spec 015, "Changes to earlier specs");
// AC-26 (autosave while typing) is replaced by spec 015 AC-30, and the autosave's absence is spec 015 AC-29.
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-27 (everything comes back after closing with the window's close button and starting again; the Modules
//   panel shows the scene's values) and AC-28 (editing and deleting files in the folder with the game closed);
// - of AC-23 and AC-25, that the launch notice and the save-failure lines are in #D70015: a RichTextLabel keeps
//   no readable record of the colour it draws a line in. The checks read their number, names and fragments.
// AC-29 is spec 003 AC-22's tests in MacosLookAndCaretTests (import, headless run), plus `dotnet build` and the
// headless `--build-solutions`. AC-30 is the checks of specs 002, 003, 007, 008 and 009 in MacosLookAndCaretTests,
// MacosLookAndCaretCardTests, CityNodeAndModulesPanelTests, NewFilesTests and CodeSuggestionsTests, each editor
// now with a save folder of its own, plus the guard below. AC-31 is by review; SavingCodeFilesTests below guards
// the parts a file search can see.

/// <summary>
/// Spec 010: what the criteria say about the running game. Every test that is a single <c>Check()</c> is one
/// check of <c>game/tests/godot/spec010_saving_code.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class SavingCodeTests
{
    private const string CheckScript = "res://tests/godot/spec010_saving_code.gd";

    /// <summary>How .NET names an exception when Godot prints one that escaped the game's code.</summary>
    private static readonly Regex ExceptionLine = new(@"\b\w*Exception\b:", RegexOptions.Compiled);

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- The editor's properties ---

    [Fact] public void AC15_a_new_editor_has_SaveFolder_user_project() => Check();

    // --- Launching ---

    [Fact] public void AC16_first_launch_with_an_empty_folder_writes_nothing_on_quit_and_Apply_writes_main_ai() => Check();
    [Fact] public void AC16_first_launch_with_a_folder_that_does_not_exist_creates_it_at_the_first_Apply() => Check();
    [Fact] public void AC17_launch_with_saved_files_lists_them_and_opens_main_ai() => Check();

    // --- The save moments ---

    [Fact] public void AC18_creating_a_file_writes_nothing_and_the_next_Apply_writes_it() => Check();
    [Fact] public void AC19_opening_another_file_writes_nothing() => Check();
    [Fact] public void AC20_Apply_saves_and_the_console_shows_the_Applied_line() => Check();
    [Fact] public void AC21_a_close_request_writes_nothing_and_the_disk_keeps_the_applied_text() => Check();
    [Fact] public void AC21_leaving_the_tree_writes_nothing_and_the_next_launch_shows_the_applied_text() => Check();

    // --- Only changed files ---

    [Fact] public void AC22_a_file_edited_outside_while_the_game_runs_keeps_the_outside_edit() => Check();
    [Fact] public void AC22_a_file_loaded_with_crlf_keeps_its_bytes_until_it_is_changed() => Check();

    // --- Ignored files ---

    [Fact] public void AC23_at_launch_only_main_ai_is_listed_and_one_console_line_names_the_ignored_files() => Check();
    [Fact] public void AC23_ignored_files_other_files_and_subfolders_are_left_alone() => Check();
    [Fact] public void AC23_S7_a_file_that_is_not_UTF_8_is_named_in_the_notice_and_kept_until_it_is_changed() => Check();
    [Fact] public void AC24_an_ignored_name_is_taken_for_New_File() => Check();

    // --- Saving fails ---

    [Fact] public void AC25_when_nothing_can_be_written_the_game_keeps_working_and_each_Apply_names_the_failures() => Check();
    [Fact] public void AC25_S5_Apply_names_every_file_that_failed_at_this_Apply() => Check();
    [Fact] public void AC25_A4_opening_another_file_adds_no_failure_line() => Check();
    [Fact] public void AC25_S6_a_file_that_failed_to_save_is_written_at_the_next_Apply_that_can() => Check();

    // --- Changed after VERIFIED (C3, C4) ---

    [Fact] public void AC34_New_File_refuses_at_Create_a_name_that_appeared_in_the_folder_since_launch() => Check();
    [Fact] public void AC34_New_File_refuses_at_Enter_a_name_that_appeared_in_the_folder_since_launch() => Check();
    [Fact] public void AC35_several_first_failures_at_one_moment_each_get_a_line() => Check();
    [Fact] public void AC35_when_SaveFolder_is_a_regular_file_each_failure_gets_a_line() => Check();

    /// <summary>
    /// AC-35 (C4): "No failure line ... contains the name of any value of Godot's Error enum. The check takes the names
    /// from the enum." The AC35 checks print every save-failure line they see as <c>##FAILURE_LINE|check|line</c>;
    /// the names are read from the Godot.Error enum of the GodotSharp.dll the game builds against. A name counts as a
    /// whole word with its own capitals (CantCreate, FileNotFound, Unauthorized ...), so plain lower-case words such as
    /// "locked" or "failed" in a sentence are allowed.
    /// </summary>
    [Fact]
    public void AC35_no_save_failure_line_shows_a_Godot_Error_name()
    {
        var checks = GodotChecks.Of(CheckScript);
        var lines = checks.Output
            .Where(line => line.StartsWith("##FAILURE_LINE|", StringComparison.Ordinal))
            .Select(line => line.Split('|', 3))
            .Where(parts => parts.Length == 3)
            .ToArray();

        foreach (var check in new[] { "AC35_several_first_failures_at_one_moment_each_get_a_line", "AC35_when_SaveFolder_is_a_regular_file_each_failure_gets_a_line" })
        {
            Assert.True(lines.Any(parts => parts[1] == check), $"{check} printed no save-failure line to judge.\n\n{checks.Describe()}");
        }

        var names = GodotErrorNames();
        var found = lines
            .SelectMany(parts => names
                .Where(name => Regex.IsMatch(parts[2], $@"\b{Regex.Escape(name)}\b"))
                .Select(name => $"  {parts[1]}: \"{parts[2]}\" shows {name}\n"))
            .ToArray();

        Assert.True(found.Length == 0, "Save-failure lines show Godot's Error names; the reason must be in plain words (C4):\n" + string.Concat(found));
    }

    /// <summary>The names of Godot.Error, read from the metadata of the GodotSharp.dll the game builds against.</summary>
    private static string[] GodotErrorNames()
    {
        var path = GameFiles.PathOf(".godot/mono/temp/bin/Debug/GodotSharp.dll");
        Assert.True(File.Exists(path), $"{path} does not exist: build the game first (dotnet build game/ProjectH.sln).");

        using var stream = File.OpenRead(path);
        using var image = new PEReader(stream);
        var metadata = image.GetMetadataReader();
        foreach (var handle in metadata.TypeDefinitions)
        {
            var type = metadata.GetTypeDefinition(handle);
            if (metadata.GetString(type.Namespace) == "Godot" && metadata.GetString(type.Name) == "Error")
            {
                var names = type.GetFields()
                    .Select(metadata.GetFieldDefinition)
                    .Where(field => (field.Attributes & FieldAttributes.Static) != 0)
                    .Select(field => metadata.GetString(field.Name))
                    .ToArray();
                Assert.Contains("CantCreate", names);
                Assert.Contains("FileNotFound", names);
                return names;
            }
        }

        Assert.Fail($"{path} has no enum Godot.Error.");
        return [];
    }

    /// <summary>
    /// "Quitting does not crash" and "the game keeps working": no exception escapes the game's code while the
    /// checks above save, fail to save and quit. This one holds before the implementation: it guards against
    /// a failed write that is not caught.
    /// </summary>
    [Fact]
    public void AC25_no_exception_escapes_while_saving_or_failing_to_save()
    {
        var checks = GodotChecks.Of(CheckScript);

        var exceptions = checks.Output.Where(line => ExceptionLine.IsMatch(line)).ToArray();

        Assert.True(exceptions.Length == 0, "Godot printed exceptions while running the checks of spec 010:\n"
            + string.Concat(exceptions.Select(line => $"  {line}\n")) + "\n" + checks.Describe());
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(SavingCodeTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 010 AC-30 and AC-31 [Review], the parts a file search can guard. No Godot needed. Comment lines are left
/// out: naming something in a comment is not a copy of it.
/// </summary>
public class SavingCodeFilesTests
{
    private static readonly string[] GodotSideFolders = ["UI", "Entities"];

    /// <summary>
    /// AC-30: "with the editor's SaveFolder set to a fresh empty folder of the check's own". Every check script that
    /// instantiates a scene calls use_own_save_folder at least as often, so no editor it makes can reach the
    /// player's save. checks.gd also reports, at run time, a code editor that enters the tree without it.
    /// </summary>
    [Fact]
    public void AC30_every_check_script_gives_each_editor_it_makes_a_save_folder_of_its_own()
    {
        var instantiate = new Regex(@"\.instantiate\s*\(");
        var ownFolder = new Regex(@"\buse_own_save_folder\s*\(");

        var scripts = GameFiles.FilesUnder("tests/godot").Where(file => file.EndsWith(".gd", StringComparison.Ordinal) && !file.EndsWith("/checks.gd", StringComparison.Ordinal)).ToArray();
        Assert.NotEmpty(scripts);

        var missing = new List<string>();
        foreach (var script in scripts)
        {
            var code = CodeLines(script).ToArray();
            var made = code.Count(line => instantiate.IsMatch(line));
            var isolated = code.Count(line => ownFolder.IsMatch(line));
            if (isolated < made)
            {
                missing.Add($"game/{script}: {made} scene instantiations, {isolated} calls to use_own_save_folder");
            }
        }

        Assert.True(missing.Count == 0, "A check script makes scenes without giving each a save folder of its own:\n" + Lines(missing));
    }

    /// <summary>"The sample program comes from ProjectFiles.SampleMainSource. No copy of these exists under game/UI/."</summary>
    [Fact]
    public void AC31_no_copy_of_the_sample_program_on_the_Godot_side()
    {
        // Spec 031 B11's first line joins the earlier samples' first lines.
        var found = Matches(new Regex(@"runs from top to bottom when you press Run|runs at the start of every month, after you press Apply|Run plays main\.ai once\. Apply saves it"), ".cs", ".tscn", ".tres", ".gd");

        Assert.True(found.Count == 0, "The sample program is written out on the Godot side; it must come from ProjectFiles.SampleMainSource:\n" + Lines(found));
    }

    /// <summary>
    /// "The rules for which files are loaded, the text normalisation, the bytes written and the choice of files to
    /// write come from SavedProject": the Godot side calls Load, Encode and FilesToSave.
    /// </summary>
    [Theory]
    [InlineData("Load")]
    [InlineData("Encode")]
    [InlineData("FilesToSave")]
    public void AC31_the_Godot_side_uses_SavedProject(string member)
    {
        var found = Matches(new Regex($@"\bSavedProject\s*\.\s*{member}\s*\("), ".cs");

        Assert.True(found.Count > 0, $"Nothing under game/UI/ or game/Entities/ calls SavedProject.{member}.");
    }

    /// <summary>
    /// "The Godot side only lists the folder, reads and writes bytes, and creates the folder": no reading or writing
    /// of text, no decoding or encoding, no handling of line endings there.
    /// </summary>
    [Fact]
    public void AC31_the_Godot_side_reads_and_writes_bytes_only()
    {
        var pattern = new Regex(
            @"\b(GetAsText|GetFileAsString|StoreString|StoreLine|StoreCsvLine|GetCsvLine|ReadAllText|WriteAllText|ReadAllLines|WriteAllLines|AppendAllText|StreamReader|StreamWriter|GetStringFromUtf8|ToUtf8Buffer)\b|\bEncoding\s*\.|\\r");

        var found = Matches(pattern, ".cs");

        Assert.True(found.Count == 0, "The Godot side reads, writes or converts text; that is SavedProject's job (Load, Encode):\n" + Lines(found));
    }

    /// <summary>
    /// "Nothing deletes, renames or moves a file in the folder." Guards the calls a file search can see.
    /// Changed by spec 069 (S6): "only Delete and Rename, when confirmed, delete or move" a file, and they are the code
    /// editor's, so DirAccess's remove and rename are allowed under game/UI/CodeEditor/ only. Nothing else on the Godot side
    /// may delete, rename or move a file, and nothing anywhere moves one to the trash or goes around DirAccess.
    /// </summary>
    [Fact]
    public void AC31_nothing_on_the_Godot_side_deletes_renames_or_moves_a_file()
    {
        var anywhere = new Regex(@"\bMoveToTrash\b|\b(File|Directory)\s*\.\s*(Delete|Move|Replace)\b");
        var outsideTheEditor = new Regex(@"\b(RemoveAbsolute|RenameAbsolute)\b|\bDirAccess\b[^;]*\.\s*(Remove|Rename)\s*\(");

        var found = Matches(anywhere, ".cs")
            .Concat(Matches(outsideTheEditor, ".cs").Where(line => !line.StartsWith("game/UI/CodeEditor/", StringComparison.Ordinal)))
            .ToList();

        Assert.True(found.Count == 0, "The Godot side deletes, renames or moves files outside the code editor's Delete and Rename (spec 069 S6):\n" + Lines(found));
    }

    /// <summary>"All file access happens on the main thread." Guards against starting work on another thread at all.</summary>
    [Fact]
    public void AC31_the_Godot_side_starts_no_other_thread()
    {
        var pattern = new Regex(@"\bTask\s*\.\s*(Run|Factory)\b|\bnew\s+Thread\b|\bThreadPool\b|\bWorkerThreadPool\b|\bGodot\s*\.\s*Thread\b|\basync\s");

        var found = Matches(pattern, ".cs");

        Assert.True(found.Count == 0, "The Godot side starts work on another thread:\n" + Lines(found));
    }

    private static List<string> Matches(Regex pattern, params string[] extensions)
    {
        var found = new List<string>();
        foreach (var folder in GodotSideFolders)
        {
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
        }

        return found;
    }

    private static IEnumerable<string> CodeLines(string file)
        => File.ReadAllLines(GameFiles.PathOf(file)).Where(line => !IsComment(line));

    private static bool IsComment(string line)
    {
        var text = line.TrimStart();
        return text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
            || text.StartsWith('#') || text.StartsWith(';');
    }

    private static string Lines(IEnumerable<string> lines) => string.Concat(lines.Select(line => $"  {line}\n"));
}
