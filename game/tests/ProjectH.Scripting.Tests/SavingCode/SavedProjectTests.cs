using System.Reflection;
using System.Text;

namespace ProjectH.Scripting.Tests.SavingCode;

/// <summary>
/// Spec 010 (saving the player's code between launches), "Loading (Scripting)" and "Saving (Scripting)": AC-1 to
/// AC-14, on the public contract <see cref="SavedProject"/>, <see cref="FoundFile"/>, <see cref="IgnoredFile"/>,
/// <see cref="LoadedProject"/> and <see cref="ProjectFiles.SampleMainSource"/>. The Godot side of the spec is in
/// Game/SavingCodeTests.cs.
///
/// Tests named AC&lt;n&gt;_S&lt;k&gt;_… check a sentence of rule S&lt;k&gt; that the criterion does not spell out,
/// under the criterion that covers that rule.
/// </summary>
public class SavedProjectTests
{
    /// <summary>
    /// The sample program. Spec 015 changed AC-14 ("the sample is A6's text", spec 015 AC-23); spec 031 replaces A6 by
    /// B11: four lines, the last one wait_month(), with no final line break.
    /// </summary>
    private const string Sample = "# Run plays main.ai once. Apply saves it and plays it over and over.\nvar name = 'world'\nprint(\"Hello, \" + name + \"!\")\nwait_month()";

    /// <summary>41 times A, then .ai (AC-6).</summary>
    private static readonly string FortyOneLetters = new string('A', 41) + ".ai";

    // --- AC-1: empty folder ---

    [Fact]
    public void AC1_an_empty_folder_gives_main_ai_with_the_sample_and_nothing_else()
    {
        var loaded = SavedProject.Load([]);

        ShouldHoldExactly(loaded.Files, ("main.ai", ProjectFiles.SampleMainSource));
        Assert.Empty(loaded.Ignored);
        Assert.Null(loaded.Notice);
    }

    // --- AC-2: loading files ---

    [Fact]
    public void AC2_main_ai_and_class_files_are_loaded_with_their_texts()
    {
        var bus = ProjectFiles.NewClassSource("Bus");
        const string trafficLights = "class TrafficLights:\n    var x = 1";

        var loaded = SavedProject.Load([Text("main.ai", "print(\"saved\")"), Text("Bus.ai", bus), Text("TrafficLights.ai", trafficLights)]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(\"saved\")"), ("Bus.ai", bus), ("TrafficLights.ai", trafficLights));
        Assert.Empty(loaded.Ignored);
        Assert.Null(loaded.Notice);
    }

    /// <summary>S2.4's other valid example, with a digit in it.</summary>
    [Fact]
    public void AC2_S2_a_class_name_with_a_digit_is_loaded()
    {
        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), Text("PowerPlant2.ai", "class PowerPlant2:")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"), ("PowerPlant2.ai", "class PowerPlant2:"));
        Assert.Empty(loaded.Ignored);
    }

    /// <summary>S2.6: "The text of a class file is not checked." A class header that does not match the name is Run's business.</summary>
    [Fact]
    public void AC2_S2_6_a_class_file_whose_header_does_not_match_its_name_is_still_loaded()
    {
        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), Text("Bus.ai", "class Car:\n    var x = 1\n")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"), ("Bus.ai", "class Car:\n    var x = 1\n"));
        Assert.Empty(loaded.Ignored);
        Assert.Null(loaded.Notice);
    }

    // --- AC-3: main.ai missing or empty ---

    [Fact]
    public void AC3_without_main_ai_the_sample_is_main_ai_and_the_class_files_are_loaded()
    {
        var bus = ProjectFiles.NewClassSource("Bus");

        var loaded = SavedProject.Load([Text("Bus.ai", bus)]);

        ShouldHoldExactly(loaded.Files, ("main.ai", ProjectFiles.SampleMainSource), ("Bus.ai", bus));
        Assert.Empty(loaded.Ignored);
        Assert.Null(loaded.Notice);
    }

    [Fact]
    public void AC3_an_empty_main_ai_is_loaded_as_empty_text_not_the_sample()
    {
        var loaded = SavedProject.Load([new FoundFile("main.ai", [])]);

        ShouldHoldExactly(loaded.Files, ("main.ai", ""));
        Assert.Null(loaded.Notice);
    }

    // --- AC-4: text normalisation ---

    [Fact]
    public void AC4_a_byte_order_mark_is_dropped_and_line_breaks_become_newlines()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("a\r\nb\rc\n")];

        var loaded = SavedProject.Load([new FoundFile("main.ai", bytes)]);

        Assert.Equal("a\nb\nc\n", loaded.Files["main.ai"]);
    }

    [Fact]
    public void AC4_tabs_other_whitespace_and_a_missing_final_line_break_are_kept()
    {
        const string text = "\tx = \"a\u00A0b\"";

        var loaded = SavedProject.Load([Text("main.ai", text)]);

        Assert.Equal(text, loaded.Files["main.ai"]);
    }

    /// <summary>S2.2: "each \r\n and each lone \r becomes \n": \r\r\n is a lone \r followed by a \r\n.</summary>
    [Fact]
    public void AC4_S2_a_lone_cr_before_a_crlf_gives_two_line_breaks()
    {
        var loaded = SavedProject.Load([Text("main.ai", "a\r\r\nb\n\n")]);

        Assert.Equal("a\n\nb\n\n", loaded.Files["main.ai"]);
    }

    /// <summary>S2.2: only a byte-order mark "at the start" is dropped; "Nothing else changes".</summary>
    [Fact]
    public void AC4_S2_a_byte_order_mark_that_is_not_at_the_start_is_kept()
    {
        byte[] bytes = [(byte)'a', 0xEF, 0xBB, 0xBF, (byte)'b'];

        var loaded = SavedProject.Load([new FoundFile("main.ai", bytes)]);

        Assert.Equal("a\uFEFFb", loaded.Files["main.ai"]);
    }

    /// <summary>S7: the launch line is there only when a file was ignored or had bytes that are not UTF-8.</summary>
    [Fact]
    public void AC4_S7_normalising_a_byte_order_mark_or_line_breaks_gives_no_notice()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("class Bus:\r\n    var x = 1\r\n")];

        var loaded = SavedProject.Load([Text("main.ai", "print(1)\r\n"), new FoundFile("Bus.ai", bytes)]);

        Assert.Equal("class Bus:\n    var x = 1\n", loaded.Files["Bus.ai"]);
        Assert.Empty(loaded.Ignored);
        Assert.Null(loaded.Notice);
    }

    // --- AC-5: files that are not .ai ---

    [Fact]
    public void AC5_files_that_are_not_ai_are_skipped_silently()
    {
        var loaded = SavedProject.Load(
        [
            Text("main.ai", "print(1)"), Text("notes.txt", "notes"), Text("desktop.ini", "[.ShellClassInfo]"),
            Text("Bus.ai.bak", "class Bus:"), Text("README", "read me"),
        ]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"));
        Assert.Empty(loaded.Ignored);
        Assert.Null(loaded.Notice);
    }

    /// <summary>S2.1: only names ending in .ai "(in any case)" count, and the others are not even taken names.</summary>
    [Fact]
    public void AC5_S2_a_file_that_is_not_ai_is_not_a_taken_name_and_does_not_stop_a_class_file()
    {
        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), Text("Bus.txt", "x"), Text("Bus.ai", "class Bus:")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"), ("Bus.ai", "class Bus:"));
        Assert.Empty(loaded.Ignored);
    }

    // --- AC-6: ignored class files ---

    /// <summary>AC-6's table: the name, what the reason contains, and whether that is compared ignoring case.</summary>
    public static TheoryData<string, string, bool> IgnoredNames => new()
    {
        { "my notes.ai", "MyNotes.ai", false },
        { "trafficLights.ai", "TrafficLights.ai", false },
        { "Bus.AI", "Bus.ai", false },
        { "Population.ai", "Population", false },
        { "2roads.ai", "letter", true },
        { "traffic.lights.ai", "'.'", false },
        { FortyOneLetters, "40", true },
    };

    [Theory]
    [MemberData(nameof(IgnoredNames))]
    public void AC6_a_name_New_File_would_not_give_is_ignored_with_its_reason(string name, string reasonContains, bool ignoreCase)
    {
        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), Text(name, "class X:")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"));
        var ignored = Assert.Single(loaded.Ignored);
        Assert.Equal(name, ignored.Name);
        Assert.True(
            ignored.Reason.Contains(reasonContains, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal),
            $"The reason for ignoring {name} should contain \"{reasonContains}\"{(ignoreCase ? " (ignoring case)" : "")}, but it is \"{ignored.Reason}\".");
        Assert.NotNull(loaded.Notice);
        Assert.Contains(name, loaded.Notice);
    }

    [Fact]
    public void AC6_all_together_none_is_loaded_each_is_ignored_and_the_notice_names_every_one()
    {
        var names = IgnoredNames.Select(row => (string)row[0]).ToArray();

        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), .. names.Select(name => Text(name, "class X:"))]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"));
        Assert.Equal(names.Order(StringComparer.Ordinal), loaded.Ignored.Select(file => file.Name));
        Assert.NotNull(loaded.Notice);
        foreach (var name in names)
        {
            Assert.Contains(name, loaded.Notice);
        }
    }

    /// <summary>Contract: "Ignored: in ordinal order of Name", whatever order the files were listed in.</summary>
    [Fact]
    public void AC6_ignored_files_are_in_ordinal_order_of_name()
    {
        string[] names = ["trafficLights.ai", "Bus.AI", "my notes.ai", "2roads.ai", "Population.ai"];

        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), .. names.Select(name => Text(name, "class X:"))]);

        Assert.Equal(["2roads.ai", "Bus.AI", "Population.ai", "my notes.ai", "trafficLights.ai"], loaded.Ignored.Select(file => file.Name));
    }

    /// <summary>S7: the launch line names "every ignored file with its reason", and it is one line.</summary>
    [Fact]
    public void AC6_S7_the_notice_is_one_line_that_gives_each_reason()
    {
        var rows = IgnoredNames.Select(row => ((string)row[0], (string)row[1], (bool)row[2])).ToArray();

        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), .. rows.Select(row => Text(row.Item1, "class X:"))]);

        Assert.NotNull(loaded.Notice);
        Assert.DoesNotContain('\n', loaded.Notice);
        Assert.DoesNotContain('\r', loaded.Notice);
        foreach (var (name, reasonContains, ignoreCase) in rows)
        {
            Assert.True(
                loaded.Notice.Contains(reasonContains, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal),
                $"The launch notice should give the reason for {name}, containing \"{reasonContains}\", but it is \"{loaded.Notice}\".");
        }
    }

    // --- AC-7: names that differ only in case ---

    [Fact]
    public void AC7_of_two_class_names_differing_only_in_case_the_first_in_ordinal_order_is_loaded()
    {
        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), Text("BusStop.ai", "1"), Text("BUSStop.ai", "2")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"), ("BUSStop.ai", "2"));
        var ignored = Assert.Single(loaded.Ignored);
        Assert.Equal("BusStop.ai", ignored.Name);
        Assert.Contains("BUSStop.ai", ignored.Reason);
    }

    [Fact]
    public void AC7_Main_ai_alone_is_loaded_as_main_ai()
    {
        var loaded = SavedProject.Load([Text("Main.ai", "print(1)")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"));
        Assert.Empty(loaded.Ignored);
        Assert.Null(loaded.Notice);
    }

    /// <summary>Contract: Files has ordinal keys, so the entry file is found only as main.ai.</summary>
    [Fact]
    public void AC7_Files_keys_are_ordinal()
    {
        var loaded = SavedProject.Load([Text("MAIN.AI", "print(1)")]);

        Assert.True(loaded.Files.ContainsKey("main.ai"), "Files should hold the entry file as main.ai.");
        Assert.False(loaded.Files.ContainsKey("MAIN.AI"), "Files should have ordinal keys: MAIN.AI should not be found.");
        Assert.False(loaded.Files.ContainsKey("Main.ai"), "Files should have ordinal keys: Main.ai should not be found.");
    }

    [Fact]
    public void AC7_main_ai_spelled_exactly_wins_over_Main_ai()
    {
        var loaded = SavedProject.Load([Text("Main.ai", "print(1)"), Text("main.ai", "print(2)")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(2)"));
        var ignored = Assert.Single(loaded.Ignored);
        Assert.Equal("Main.ai", ignored.Name);
        Assert.Contains("main.ai", ignored.Reason);
    }

    /// <summary>S2: "for an extra main.ai, the reason names the file that was loaded as main.ai".</summary>
    [Fact]
    public void AC7_without_an_exact_main_ai_the_first_in_ordinal_order_wins_and_the_reason_names_it()
    {
        var loaded = SavedProject.Load([Text("MAIN.AI", "print(1)"), Text("Main.ai", "print(2)")]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"));
        var ignored = Assert.Single(loaded.Ignored);
        Assert.Equal("Main.ai", ignored.Name);
        Assert.Contains("MAIN.AI", ignored.Reason);
        Assert.NotNull(loaded.Notice);
        Assert.Contains("Main.ai", loaded.Notice);
    }

    // --- AC-8: bytes that are not UTF-8 ---

    [Fact]
    public void AC8_bytes_that_are_not_UTF_8_become_U_FFFD_and_the_file_is_loaded_and_named_in_the_notice()
    {
        byte[] bytes = [.. Encoding.UTF8.GetBytes("class Bus:\n    var x = "), 0xFF, (byte)'\n'];

        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), new FoundFile("Bus.ai", bytes)]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(1)"), ("Bus.ai", "class Bus:\n    var x = \uFFFD\n"));
        Assert.Empty(loaded.Ignored);
        Assert.NotNull(loaded.Notice);
        Assert.Contains("Bus.ai", loaded.Notice);
        Assert.Contains("UTF-8", loaded.Notice);
    }

    /// <summary>S7 applies to "any file", main.ai included; S2.2's other changes still apply to such a file.</summary>
    [Fact]
    public void AC8_S7_a_main_ai_that_is_not_UTF_8_is_loaded_normalised_and_named_in_the_notice()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("print(\""), 0xC3, (byte)'"', (byte)')', (byte)'\r', (byte)'\n'];

        var loaded = SavedProject.Load([new FoundFile("main.ai", bytes)]);

        ShouldHoldExactly(loaded.Files, ("main.ai", "print(\"\uFFFD\")\n"));
        Assert.NotNull(loaded.Notice);
        Assert.Contains("main.ai", loaded.Notice);
        Assert.Contains("UTF-8", loaded.Notice);
    }

    /// <summary>
    /// S7: the notice is for files whose bytes were replaced. U+FFFD written as valid UTF-8 (EF BF BD, which is what
    /// Encode writes for a file loaded under AC-8) replaces nothing, so the next launch has nothing to say.
    /// </summary>
    [Fact]
    public void AC8_S7_U_FFFD_stored_as_valid_UTF_8_gives_no_notice()
    {
        byte[] bytes = [.. Encoding.UTF8.GetBytes("class Bus:\n    var x = "), 0xEF, 0xBF, 0xBD, (byte)'\n'];

        var loaded = SavedProject.Load([Text("main.ai", "print(1)"), new FoundFile("Bus.ai", bytes)]);

        Assert.Equal("class Bus:\n    var x = \uFFFD\n", loaded.Files["Bus.ai"]);
        Assert.Null(loaded.Notice);
    }

    /// <summary>
    /// S2.2 (settled after RED, item 20): the number of U+FFFD follows the Unicode "maximal subpart" practice. The
    /// spec's own examples: E2 82 followed by A gives one U+FFFD and A; FF FE gives two.
    /// </summary>
    [Theory]
    [InlineData(new byte[] { 0xE2, 0x82, (byte)'A' }, "�A")]
    [InlineData(new byte[] { 0xFF, 0xFE }, "��")]
    [InlineData(new byte[] { (byte)'x', 0xF0, 0x9F, 0x98 }, "x�")]
    public void AC8_S2_bytes_that_are_not_UTF_8_are_replaced_by_maximal_subpart(byte[] bytes, string expected)
    {
        var loaded = SavedProject.Load([new FoundFile("main.ai", bytes)]);

        Assert.Equal(expected, loaded.Files["main.ai"]);
        Assert.NotNull(loaded.Notice);
        Assert.Contains("UTF-8", loaded.Notice);
    }

    /// <summary>S2.2 (settled after RED, item 19): only one byte-order mark is dropped; a second one stays as U+FEFF.</summary>
    [Fact]
    public void AC4_S2_only_the_first_byte_order_mark_is_dropped()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, 0xEF, 0xBB, 0xBF, (byte)'x'];

        var loaded = SavedProject.Load([new FoundFile("main.ai", bytes)]);

        Assert.Equal("﻿x", loaded.Files["main.ai"]);
        Assert.Null(loaded.Notice);
    }

    // --- AC-9: order does not matter ---

    [Fact]
    public void AC9_the_result_does_not_depend_on_the_order_of_the_files()
    {
        FoundFile[] files =
        [
            Text("main.ai", "print(1)"),
            .. IgnoredNames.Select(row => Text((string)row[0], "class X:")),
            Text("BusStop.ai", "1"),
            Text("BUSStop.ai", "2"),
            Text("Main.ai", "print(1)"),
        ];

        var forward = SavedProject.Load(files);

        // Reversed, as the criterion says, and every rotation of both orders: still no randomness.
        var orders = new List<FoundFile[]>();
        for (var shift = 0; shift < files.Length; shift++)
        {
            orders.Add([.. files.Skip(shift), .. files.Take(shift)]);
            orders.Add([.. Enumerable.Reverse(files).Skip(shift), .. Enumerable.Reverse(files).Take(shift)]);
        }

        foreach (var order in orders)
        {
            var other = SavedProject.Load(order);
            var listed = string.Join(", ", order.Select(file => file.Name));

            Assert.True(
                Pairs(forward.Files).SequenceEqual(Pairs(other.Files)),
                $"Files differ when the files are listed as {listed}: {Show(other.Files)} instead of {Show(forward.Files)}.");
            Assert.True(
                forward.Ignored.ToHashSet().SetEquals(other.Ignored),
                $"Ignored differs when the files are listed as {listed}.");
            Assert.Equal(forward.Notice, other.Notice);
        }

        // The setup: main.ai, BUSStop.ai loaded; the seven of AC-6, BusStop.ai and Main.ai ignored.
        Assert.Equal(["BUSStop.ai", "main.ai"], forward.Files.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(9, forward.Ignored.Count);
    }

    // --- AC-10: arguments ---

    [Fact]
    public void AC10_null_input_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => SavedProject.Load(null!));
    }

    [Fact]
    public void AC10_a_null_item_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => SavedProject.Load([Text("main.ai", "print(1)"), null!]));
    }

    [Theory]
    [InlineData("Bus.ai")]
    [InlineData("notes.txt")]
    public void AC10_an_item_with_null_content_throws_ArgumentNullException(string name)
    {
        Assert.Throws<ArgumentNullException>(() => SavedProject.Load([Text("main.ai", "print(1)"), new FoundFile(name, null!)]));
    }

    [Fact]
    public void AC10_an_item_with_a_null_name_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => SavedProject.Load([Text("main.ai", "print(1)"), new FoundFile(null!, [])]));
    }

    [Theory]
    [InlineData("main.ai")]
    [InlineData("Bus.ai")]
    [InlineData("notes.txt")]
    public void AC10_two_items_with_exactly_the_same_name_throw_ArgumentException(string name)
    {
        // Assert.Throws checks the exact type, so an ArgumentNullException does not count.
        Assert.Throws<ArgumentException>(() => SavedProject.Load([Text("main.ai", "print(1)"), Text(name, "a"), Text(name, "b")]));
    }

    // --- AC-11: Encode ---

    [Fact]
    public void AC11_Encode_writes_UTF_8_without_a_byte_order_mark_with_newlines()
    {
        Assert.Equal(Encoding.UTF8.GetBytes("a\nb\nc\n"), SavedProject.Encode("a\r\nb\rc\n"));
    }

    [Theory]
    [InlineData("é", new byte[] { 0xC3, 0xA9 })]
    [InlineData("", new byte[0])]
    [InlineData("\uFFFD", new byte[] { 0xEF, 0xBF, 0xBD })]
    public void AC11_Encode_gives_these_bytes(string text, byte[] expected)
    {
        Assert.Equal(expected, SavedProject.Encode(text));
    }

    /// <summary>S4: "the text exactly as it is otherwise, with no line break added or removed".</summary>
    [Theory]
    [InlineData("print(1)")]
    [InlineData("print(1)\n\n")]
    [InlineData("\tx = \"a\u00A0b\"  ")]
    [InlineData("\n")]
    public void AC11_S4_Encode_adds_and_removes_nothing_else(string text)
    {
        Assert.Equal(Encoding.UTF8.GetBytes(text), SavedProject.Encode(text));
    }

    [Fact]
    public void AC11_Encode_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => SavedProject.Encode(null!));
    }

    // --- AC-12: round trip ---

    /// <summary>The Files of AC-2 and AC-3 (and AC-4's normalised text).</summary>
    public static TheoryData<string> RoundTrips => new() { "AC-2", "AC-3 without main.ai", "AC-3 empty main.ai", "AC-4" };

    [Theory]
    [MemberData(nameof(RoundTrips))]
    public void AC12_loading_what_Encode_wrote_gives_the_same_files(string criterion)
    {
        var files = criterion switch
        {
            "AC-2" => SavedProject.Load(
                [Text("main.ai", "print(\"saved\")"), Text("Bus.ai", ProjectFiles.NewClassSource("Bus")), Text("TrafficLights.ai", "class TrafficLights:\n    var x = 1")]).Files,
            "AC-3 without main.ai" => SavedProject.Load([Text("Bus.ai", ProjectFiles.NewClassSource("Bus"))]).Files,
            "AC-3 empty main.ai" => SavedProject.Load([new FoundFile("main.ai", [])]).Files,
            _ => SavedProject.Load([new FoundFile("main.ai", [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("a\r\nb\rc\n")])]).Files,
        };

        var again = SavedProject.Load(files.Select(file => new FoundFile(file.Key, SavedProject.Encode(file.Value))));

        Assert.Equal(Pairs(files), Pairs(again.Files));
        Assert.Empty(again.Ignored);
        Assert.Null(again.Notice);
    }

    // --- AC-13: only changed files ---

    [Fact]
    public void AC13_changed_and_new_files_are_listed_in_ordinal_order_and_files_only_in_saved_are_not()
    {
        var saved = Map(("main.ai", "a"), ("Bus.ai", "b"), ("Old.ai", "o"));
        var current = Map(("main.ai", "a"), ("Bus.ai", "b2"), ("Car.ai", "c"));

        Assert.Equal(["Bus.ai", "Car.ai"], SavedProject.FilesToSave(saved, current));
    }

    [Fact]
    public void AC13_equal_dictionaries_give_nothing_to_save()
    {
        var saved = Map(("main.ai", "a"), ("Bus.ai", "b"));
        var current = Map(("main.ai", "a"), ("Bus.ai", "b"));

        Assert.Empty(SavedProject.FilesToSave(saved, current));
    }

    /// <summary>Contract: "in ordinal order", which puts upper case before lower case.</summary>
    [Fact]
    public void AC13_the_order_is_ordinal_not_ignoring_case()
    {
        var current = Map(("main.ai", "m"), ("bus.ai", "b"), ("Zoo.ai", "z"));

        Assert.Equal(["Zoo.ai", "bus.ai", "main.ai"], SavedProject.FilesToSave(Map(), current));
    }

    /// <summary>S6: "files whose current text differs" — any difference, a trailing line break or the case of a letter.</summary>
    [Fact]
    public void AC13_S6_any_difference_in_the_text_counts()
    {
        var saved = Map(("main.ai", "print(1)"), ("Bus.ai", "class Bus:"), ("Car.ai", "class Car:"));
        var current = Map(("main.ai", "print(1)\n"), ("Bus.ai", "class bus:"), ("Car.ai", "class Car:"));

        Assert.Equal(["Bus.ai", "main.ai"], SavedProject.FilesToSave(saved, current));
    }

    [Fact]
    public void AC13_a_null_argument_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => SavedProject.FilesToSave(null!, Map(("main.ai", "a"))));
        Assert.Throws<ArgumentNullException>(() => SavedProject.FilesToSave(Map(("main.ai", "a")), null!));
    }

    // --- AC-14: the sample program ---

    [Fact]
    public void AC14_SampleMainSource_is_the_sample_program_of_spec_031_B11()
    {
        Assert.Equal(Sample, ProjectFiles.SampleMainSource);
    }

    /// <summary>The contract declares it as <c>public const string SampleMainSource</c>.</summary>
    [Fact]
    public void AC14_SampleMainSource_is_a_public_constant()
    {
        var field = typeof(ProjectFiles).GetField(nameof(ProjectFiles.SampleMainSource), BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is { IsLiteral: true } && field.FieldType == typeof(string), "ProjectFiles.SampleMainSource should be a public const string.");
    }

    // --- Helpers ---

    private static FoundFile Text(string name, string text) => new(name, Encoding.UTF8.GetBytes(text));

    private static Dictionary<string, string> Map(params (string Name, string Text)[] files)
        => files.ToDictionary(file => file.Name, file => file.Text, StringComparer.Ordinal);

    private static IEnumerable<KeyValuePair<string, string>> Pairs(IReadOnlyDictionary<string, string> files)
        => files.OrderBy(file => file.Key, StringComparer.Ordinal).ToArray();

    private static string Show(IReadOnlyDictionary<string, string> files)
        => "{ " + string.Join(", ", Pairs(files).Select(file => $"{file.Key}: \"{file.Value.Replace("\n", "\\n")}\"")) + " }";

    private static void ShouldHoldExactly(IReadOnlyDictionary<string, string> files, params (string Name, string Text)[] expected)
    {
        var wanted = expected.Select(file => KeyValuePair.Create(file.Name, file.Text)).OrderBy(file => file.Key, StringComparer.Ordinal).ToArray();

        Assert.True(Pairs(files).SequenceEqual(wanted), $"Files should be {Show(Map(expected))}, but it is {Show(files)}.");
    }
}
