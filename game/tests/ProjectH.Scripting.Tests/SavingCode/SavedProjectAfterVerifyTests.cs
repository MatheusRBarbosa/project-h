using System.Reflection;
using System.Text;

namespace ProjectH.Scripting.Tests.SavingCode;

/// <summary>
/// Spec 010, "Changed after VERIFIED (2026-11-11)": AC-32 (DiskNames, C1), AC-33 (files that cannot be read, C2) and
/// the part of AC-36 [Review] that reflection can guard (SavedProject.IsEntryFile is not public). The editor side of
/// C3 and C4 (AC-34, AC-35) is in Game/SavingCodeTests.cs and game/tests/godot/spec010_saving_code.gd.
/// </summary>
public class SavedProjectAfterVerifyTests
{
    // --- AC-32: DiskNames ---

    [Fact]
    public void AC32_an_empty_folder_gives_no_disk_names_and_no_read_only_files()
    {
        var loaded = SavedProject.Load([]);

        Assert.Empty(loaded.DiskNames);
        Assert.Empty(loaded.ReadOnlyFiles);
    }

    [Fact]
    public void AC32_the_files_of_AC2_each_map_to_their_own_name()
    {
        var loaded = SavedProject.Load(
            [Text("main.ai", "print(\"saved\")"), Text("Bus.ai", ProjectFiles.NewClassSource("Bus")), Text("TrafficLights.ai", "class TrafficLights:\n    var x = 1")]);

        ShouldMapExactly(loaded.DiskNames, ("main.ai", "main.ai"), ("Bus.ai", "Bus.ai"), ("TrafficLights.ai", "TrafficLights.ai"));
        Assert.Empty(loaded.ReadOnlyFiles);
    }

    [Fact]
    public void AC32_main_ai_loaded_from_Main_ai_keeps_its_name_on_disk()
    {
        var loaded = SavedProject.Load([Text("Main.ai", "print(1)")]);

        ShouldMapExactly(loaded.DiskNames, ("main.ai", "Main.ai"));
    }

    [Fact]
    public void AC32_with_Main_ai_and_main_ai_the_exact_spelling_is_the_name_on_disk()
    {
        var loaded = SavedProject.Load([Text("Main.ai", "print(1)"), Text("main.ai", "print(2)")]);

        ShouldMapExactly(loaded.DiskNames, ("main.ai", "main.ai"));
    }

    [Fact]
    public void AC32_with_MAIN_AI_and_Main_ai_the_first_in_ordinal_order_is_the_name_on_disk()
    {
        var loaded = SavedProject.Load([Text("Main.ai", "print(2)"), Text("MAIN.AI", "print(1)")]);

        ShouldMapExactly(loaded.DiskNames, ("main.ai", "MAIN.AI"));
    }

    /// <summary>Contract: "A main.ai filled with the sample is not in it."</summary>
    [Fact]
    public void AC32_a_main_ai_filled_with_the_sample_has_no_disk_name()
    {
        var loaded = SavedProject.Load([Text("Bus.ai", "class Bus:")]);

        ShouldMapExactly(loaded.DiskNames, ("Bus.ai", "Bus.ai"));
    }

    [Fact]
    public void AC32_no_skipped_or_ignored_file_is_a_disk_name()
    {
        string[] skipped = ["notes.txt", "desktop.ini", "Bus.ai.bak", "README"];
        string[] ignored = ["my notes.ai", "trafficLights.ai", "Bus.AI", "Population.ai", "2roads.ai", "traffic.lights.ai", new string('A', 41) + ".ai"];

        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), .. skipped.Concat(ignored).Select(name => Text(name, "class X:"))]);

        foreach (var name in skipped.Concat(ignored))
        {
            Assert.DoesNotContain(name, loaded.DiskNames.Values);
        }
    }

    /// <summary>"The keys of DiskNames are always keys of Files", over the inputs of the earlier criteria and of AC-33.</summary>
    [Theory]
    [MemberData(nameof(Folders))]
    public void AC32_the_keys_of_DiskNames_are_always_keys_of_Files(string folder)
    {
        var loaded = SavedProject.Load(FolderOf(folder));

        foreach (var name in loaded.DiskNames.Keys)
        {
            Assert.True(loaded.Files.ContainsKey(name), $"{folder}: DiskNames has {name}, which is not a key of Files.");
        }
    }

    // --- AC-33: files that cannot be read ---

    [Fact]
    public void AC33_an_unreadable_class_file_is_ignored_with_a_reason_about_reading()
    {
        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), Unreadable("Bus.ai")]);

        Assert.False(loaded.Files.ContainsKey("Bus.ai"), "An unreadable Bus.ai should not be in Files.");
        Assert.False(loaded.DiskNames.ContainsKey("Bus.ai"), "An unreadable Bus.ai should not be in DiskNames.");
        var ignored = Assert.Single(loaded.Ignored);
        Assert.Equal("Bus.ai", ignored.Name);
        Assert.True(ignored.Reason.Contains("read", StringComparison.OrdinalIgnoreCase),
            $"The reason for ignoring an unreadable Bus.ai should say it could not be read, but it is \"{ignored.Reason}\".");
        Assert.NotNull(loaded.Notice);
        Assert.Contains("Bus.ai", loaded.Notice);
        Assert.Empty(loaded.ReadOnlyFiles);
    }

    [Fact]
    public void AC33_only_an_unreadable_main_ai_gives_the_sample_which_is_not_written()
    {
        var loaded = SavedProject.Load([Unreadable("main.ai")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", ProjectFiles.SampleMainSource));
        Assert.Contains(loaded.Ignored, file => file.Name == "main.ai");
        Assert.False(loaded.DiskNames.ContainsKey("main.ai"), "A main.ai filled with the sample should not be in DiskNames.");
        Assert.Equal(["main.ai"], loaded.ReadOnlyFiles);
        Assert.NotNull(loaded.Notice);
        Assert.Contains("main.ai", loaded.Notice);
    }

    /// <summary>The order of the listing does not matter (S2), also with an unreadable file.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AC33_an_unreadable_main_ai_and_a_readable_Main_ai_load_Main_ai(bool reversed)
    {
        FoundFile[] files = [Unreadable("main.ai"), Text("Main.ai", "print(2)")];

        var loaded = SavedProject.Load(reversed ? Enumerable.Reverse(files) : files);

        Assert.Equal("print(2)", loaded.Files["main.ai"]);
        ShouldMapExactly(loaded.DiskNames, ("main.ai", "Main.ai"));
        Assert.Contains(loaded.Ignored, file => file.Name == "main.ai");
        Assert.Empty(loaded.ReadOnlyFiles);
    }

    [Fact]
    public void AC33_an_unreadable_file_that_is_not_ai_is_skipped_silently()
    {
        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), Unreadable("notes.txt")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"));
        Assert.Empty(loaded.Ignored);
        Assert.Null(loaded.Notice);
        Assert.Empty(loaded.ReadOnlyFiles);
    }

    /// <summary>S2.7 with S2.3: when every main.ai is unreadable, main.ai is the sample and is not written.</summary>
    [Fact]
    public void AC33_S2_7_when_every_main_ai_is_unreadable_main_ai_is_read_only()
    {
        var loaded = SavedProject.Load([Unreadable("Main.ai"), Unreadable("MAIN.AI"), Text("Bus.ai", "class Bus:")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", ProjectFiles.SampleMainSource), ("Bus.ai", "class Bus:"));
        ShouldMapExactly(loaded.DiskNames, ("Bus.ai", "Bus.ai"));
        Assert.Equal(["MAIN.AI", "Main.ai"], loaded.Ignored.Select(file => file.Name));
        Assert.Equal(["main.ai"], loaded.ReadOnlyFiles);
    }

    /// <summary>Contract: "Content is then not looked at". An unreadable file with bytes is still not loaded.</summary>
    [Fact]
    public void AC33_S2_7_the_content_of_an_unreadable_file_is_not_looked_at()
    {
        var loaded = SavedProject.Load(
            [Text("main.ai", "print(1)"), new FoundFile("Bus.ai", Encoding.UTF8.GetBytes("class Bus:"), Readable: false)]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"));
        Assert.Equal("Bus.ai", Assert.Single(loaded.Ignored).Name);
    }

    /// <summary>
    /// S2.7: an unreadable file "is not a candidate under 3 or 4" and "Its reason says it could not be read", also when
    /// its name would not have been loaded anyway.
    /// </summary>
    [Fact]
    public void AC33_S2_7_an_unreadable_file_with_a_name_New_File_would_refuse_says_it_could_not_be_read()
    {
        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), Unreadable("my notes.ai")]);

        var ignored = Assert.Single(loaded.Ignored);
        Assert.Equal("my notes.ai", ignored.Name);
        Assert.True(ignored.Reason.Contains("read", StringComparison.OrdinalIgnoreCase),
            $"The reason for ignoring an unreadable my notes.ai should say it could not be read, but it is \"{ignored.Reason}\".");
    }

    // --- AC-36 [Review], the part reflection can see ---

    /// <summary>"SavedProject.IsEntryFile is not public": the public surface of SavedProject is the contract's three methods.</summary>
    [Fact]
    public void AC36_SavedProject_has_only_the_contracts_public_methods()
    {
        var methods = typeof(SavedProject)
            .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Select(method => method.Name)
            .Order(StringComparer.Ordinal);

        Assert.Equal(["Encode", "FilesToSave", "Load"], methods);
    }

    // --- Helpers ---

    /// <summary>The folders whose DiskNames keys are checked against Files.</summary>
    public static TheoryData<string> Folders => new()
    {
        "empty", "AC-2", "AC-3 Bus only", "AC-3 empty main", "AC-5", "AC-6", "AC-7 case", "AC-7 Main", "AC-7 Main main",
        "AC-7 MAIN Main", "AC-8", "AC-33 Bus", "AC-33 main", "AC-33 main Main",
    };

    private static FoundFile[] FolderOf(string folder) => folder switch
    {
        "empty" => [],
        "AC-2" => [Text("main.ai", "print(\"saved\")"), Text("Bus.ai", ProjectFiles.NewClassSource("Bus")), Text("TrafficLights.ai", "class TrafficLights:\n    var x = 1")],
        "AC-3 Bus only" => [Text("Bus.ai", "class Bus:")],
        "AC-3 empty main" => [new FoundFile("main.ai", [])],
        "AC-5" => [Text("main.ai", "print(1)"), Text("notes.txt", "n"), Text("desktop.ini", "d"), Text("Bus.ai.bak", "b"), Text("README", "r")],
        "AC-6" => [Text("main.ai", "print(1)"), .. new[] { "my notes.ai", "trafficLights.ai", "Bus.AI", "Population.ai", "2roads.ai", "traffic.lights.ai", new string('A', 41) + ".ai" }.Select(name => Text(name, "class X:"))],
        "AC-7 case" => [Text("main.ai", "print(1)"), Text("BusStop.ai", "1"), Text("BUSStop.ai", "2")],
        "AC-7 Main" => [Text("Main.ai", "print(1)")],
        "AC-7 Main main" => [Text("Main.ai", "print(1)"), Text("main.ai", "print(2)")],
        "AC-7 MAIN Main" => [Text("MAIN.AI", "print(1)"), Text("Main.ai", "print(2)")],
        "AC-8" => [Text("main.ai", "print(1)"), new FoundFile("Bus.ai", [.. Encoding.UTF8.GetBytes("class Bus:\n    var x = "), 0xFF, (byte)'\n'])],
        "AC-33 Bus" => [Text("main.ai", "print(1)"), Unreadable("Bus.ai")],
        "AC-33 main" => [Unreadable("main.ai")],
        "AC-33 main Main" => [Unreadable("main.ai"), Text("Main.ai", "print(2)")],
        _ => throw new ArgumentOutOfRangeException(nameof(folder), folder, null),
    };

    private static FoundFile Text(string name, string text) => new(name, Encoding.UTF8.GetBytes(text));

    private static FoundFile Unreadable(string name) => new(name, [], Readable: false);

    private static string Show(IEnumerable<KeyValuePair<string, string>> pairs)
        => "{ " + string.Join(", ", pairs.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}: \"{pair.Value.Replace("\n", "\\n")}\"")) + " }";

    private static void ShouldMapExactly(IReadOnlyDictionary<string, string> actual, params (string Key, string Value)[] expected)
    {
        var wanted = expected.Select(pair => KeyValuePair.Create(pair.Key, pair.Value)).OrderBy(pair => pair.Key, StringComparer.Ordinal).ToArray();
        var got = actual.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToArray();

        Assert.True(got.SequenceEqual(wanted), $"Expected {Show(wanted)}, but it is {Show(got)}.");
    }

    private static void ShouldHoldExactly(IReadOnlyDictionary<string, string> files, params (string Name, string Text)[] expected)
        => ShouldMapExactly(files, expected);
}
