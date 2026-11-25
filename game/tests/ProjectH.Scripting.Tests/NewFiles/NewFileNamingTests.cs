using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 008 (new files in the Files panel), "Naming rules (Scripting)": AC-1 to AC-6 and AC-29, on the public contract
/// <see cref="ProjectFiles"/> and <see cref="NewFileName"/>. The Godot side of the spec is in
/// Game/NewFilesTests.cs.
///
/// Tests named AC&lt;n&gt;_F7_… or AC&lt;n&gt;_F8_… check a sentence of rule F7 or F8 that the criterion's own
/// table does not list, under the criterion that covers that rule.
/// </summary>
public class NewFileNamingTests
{
    /// <summary>The existing files of AC-1.</summary>
    private static readonly string[] OnlyMain = ["main.ai"];

    /// <summary>The existing files of AC-2.</summary>
    private static readonly string[] MainAndTrafficLights = ["main.ai", "TrafficLights.ai"];

    // --- AC-1: conversion ---

    /// <summary>The examples table of F7.</summary>
    public static TheoryData<string, string, string> Examples => new()
    {
        { "traffic lights", "TrafficLights", "TrafficLights.ai" },
        { "trafficLights", "TrafficLights", "TrafficLights.ai" },
        { "traffic_lights", "TrafficLights", "TrafficLights.ai" },
        { "  power - plant 2 ", "PowerPlant2", "PowerPlant2.ai" },
        { "BUS stop", "BUSStop", "BUSStop.ai" },
        { "road2go", "Road2go", "Road2go.ai" },
        { "market.ai", "Market", "Market.ai" },
    };

    [Theory]
    [MemberData(nameof(Examples))]
    public void AC1_each_example_of_F7_converts_to_its_class_and_file_name(string typed, string className, string fileName)
    {
        var result = ProjectFiles.NameNewFile(typed, OnlyMain);

        ShouldBeValid(result, typed, className, fileName);
    }

    /// <summary>F7 step 1: "a final <c>.ai</c> (in any case)" is ignored.</summary>
    [Theory]
    [InlineData("market.AI")]
    [InlineData("market.Ai")]
    [InlineData("  market.aI  ")]
    public void AC1_F7_a_final_dot_ai_is_ignored_in_any_case(string typed)
    {
        var result = ProjectFiles.NameNewFile(typed, OnlyMain);

        ShouldBeValid(result, typed, "Market", "Market.ai");
    }

    /// <summary>F7 step 2: several separators in a row count as one, whichever they are.</summary>
    [Fact]
    public void AC1_F7_several_separators_in_a_row_count_as_one()
    {
        var result = ProjectFiles.NameNewFile("water__-- -_tower", OnlyMain);

        ShouldBeValid(result, "water__-- -_tower", "WaterTower", "WaterTower.ai");
    }

    // --- AC-2: refusals ---

    /// <summary>
    /// AC-2's table: typed text, what the problem contains, and whether that is compared exactly. Fixed words
    /// (name, letter, 40, main) are compared ignoring case; a quoted character, a module name and an existing
    /// file name exactly, case included.
    /// </summary>
    public static TheoryData<string, string, bool> Refusals => new()
    {
        { "", "name", false },
        { "   ", "name", false },
        { "_ - _", "name", false },
        { "traffic.lights", "'.'", true },
        { "café", "'é'", true },
        { "a+b", "'+'", true },
        { "2 roads", "letter", false },
        { new string('a', 41), "40", false },
        { "main", "main", false },
        { "MAIN", "main", false },
        { "main.ai", "main", false },
        { "population", "Population", true },
        { "HEALTH", "Health", true },
        { "commercial", "Commercial", true },
        { "traffic lights", "TrafficLights.ai", true },
        { "trafficlights", "TrafficLights.ai", true },
        { "2 roads.lights", "'.'", true },
        { "2+b", "'+'", true },
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public void AC2_each_refused_name_gives_a_problem_and_no_names(string typed, string problemContains, bool exact)
    {
        var result = ProjectFiles.NameNewFile(typed, MainAndTrafficLights);

        ShouldBeRefused(result, typed, problemContains, exact ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AC2_a_name_of_exactly_40_letters_is_valid()
    {
        var typed = new string('a', ProjectFiles.MaxClassNameLength);
        var className = "A" + new string('a', 39);

        var result = ProjectFiles.NameNewFile(typed, MainAndTrafficLights);

        ShouldBeValid(result, typed, className, className + ".ai");
    }

    /// <summary>
    /// F7: "it is a built-in module name, in any case (from CityModules.All)"; the message contains "the module
    /// name as written in CityModules". Every module of CityModules.All, typed in lower and in upper case.
    /// </summary>
    [Fact]
    public void AC2_F7_every_built_in_module_name_is_refused_in_any_case_naming_the_module_as_written()
    {
        var problems = new List<string>();
        Assert.NotEmpty(CityModules.All);
        foreach (var module in CityModules.All)
        {
            foreach (var typed in new[] { module.Name.ToLowerInvariant(), module.Name.ToUpperInvariant(), module.Name })
            {
                var result = ProjectFiles.NameNewFile(typed, OnlyMain);
                problems.AddRange(RefusalProblems(result, typed, module.Name, StringComparison.Ordinal));
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>F7: the message contains "the existing file's name", as that file is named.</summary>
    [Theory]
    [InlineData("trafficlights")]
    [InlineData("TRAFFIC LIGHTS")]
    [InlineData("TrafficLights.AI")]
    public void AC2_F7_an_existing_file_is_named_in_the_problem_as_it_is_named_in_the_project(string typed)
    {
        var result = ProjectFiles.NameNewFile(typed, MainAndTrafficLights);

        ShouldBeRefused(result, typed, "TrafficLights.ai", StringComparison.Ordinal);
    }

    /// <summary>F7: the files to compare with are the ones given, whatever they are.</summary>
    [Fact]
    public void AC2_F7_any_given_file_counts_as_existing()
    {
        string[] existing = ["main.ai", "TrafficLights.ai", "Bus.ai"];

        var refused = ProjectFiles.NameNewFile("bus", existing);
        var accepted = ProjectFiles.NameNewFile("bus", MainAndTrafficLights);

        ShouldBeRefused(refused, "bus (with Bus.ai existing)", "Bus.ai", StringComparison.Ordinal);
        ShouldBeValid(accepted, "bus (without Bus.ai)", "Bus", "Bus.ai");
    }

    // --- AC-3: arguments ---

    [Fact]
    public void AC3_a_null_typed_name_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ProjectFiles.NameNewFile(null!, OnlyMain));
    }

    [Fact]
    public void AC3_null_existing_file_names_throw_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ProjectFiles.NameNewFile("bus", null!));
    }

    // --- AC-4: the new file's text ---

    [Fact]
    public void AC4_the_new_file_text_for_TrafficLights_is_exactly_that_of_F8()
    {
        const string expected =
            "# TrafficLights.ai holds one class. Use it from main.ai with: import TrafficLights\n"
            + "class TrafficLights:\n"
            + "    var count = 0\n"
            + "\n"
            + "    function add(amount):\n"
            + "        this.count = this.count + amount\n"
            + "        return this.count\n";

        Assert.Equal(expected, ProjectFiles.NewClassSource("TrafficLights"));
    }

    [Fact]
    public void AC4_for_Bus_every_TrafficLights_becomes_Bus()
    {
        const string expected =
            "# Bus.ai holds one class. Use it from main.ai with: import Bus\n"
            + "class Bus:\n"
            + "    var count = 0\n"
            + "\n"
            + "    function add(amount):\n"
            + "        this.count = this.count + amount\n"
            + "        return this.count\n";

        Assert.Equal(expected, ProjectFiles.NewClassSource("Bus"));
    }

    // --- AC-5: a new file works at once ---

    [Theory]
    [InlineData("TrafficLights")]
    [InlineData("Bus")]
    [InlineData("PowerPlant2")]
    public void AC5_a_new_file_imported_from_main_ai_runs_at_once(string className)
    {
        var main = Project.MainFile(Script.Joined(
            $"import {className}",
            $"print({className}.add(2), {className}.add(3))"));
        var file = Project.File(className + ".ai", ProjectFiles.NewClassSource(className));

        Project.Run(main, file).ShouldSucceedPrinting("2 5");
    }

    // --- AC-6: the entry file name ---

    /// <summary>The contract makes this a constant, so it holds before the implementation.</summary>
    [Fact]
    public void AC6_the_entry_file_name_is_main_ai()
    {
        Assert.Equal("main.ai", ProjectFiles.EntryFileName);
    }

    /// <summary>The contract's other constant, used by F7's length rule. It holds before the implementation.</summary>
    [Fact]
    public void AC6_the_longest_class_name_is_40_characters()
    {
        Assert.Equal(40, ProjectFiles.MaxClassNameLength);
    }

    // --- AC-29: NewClassSource arguments ---

    [Fact]
    public void AC29_NewClassSource_of_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ProjectFiles.NewClassSource(null!));
    }

    /// <summary>AC-29's names that NameNewFile could not produce, the last one 41 letters long.</summary>
    public static TheoryData<string> ImpossibleClassNames => new()
    {
        "", "bus", "2Bus", "Bus Stop", "Bus_Stop", "Café", "A" + new string('a', 40),
    };

    /// <summary>"Throws ArgumentException": that type or one derived from it.</summary>
    [Theory]
    [MemberData(nameof(ImpossibleClassNames))]
    public void AC29_NewClassSource_of_a_name_NameNewFile_could_not_produce_throws_ArgumentException(string className)
    {
        Assert.ThrowsAny<ArgumentException>(() => ProjectFiles.NewClassSource(className));
    }

    /// <summary>Reserved and taken names are NameNewFile's job: NewClassSource gives them the F8 text.</summary>
    [Theory]
    [InlineData("Main")]
    [InlineData("Population")]
    public void AC29_NewClassSource_does_not_check_reserved_names(string className)
    {
        var text = ProjectFiles.NewClassSource(className);

        Assert.Contains($"\nclass {className}:\n", text, StringComparison.Ordinal);
    }

    // --- AC-32: invisible characters are named by code (added after VERIFY) ---

    /// <summary>AC-32's rows: typed text, the invisible character in it, and the code the problem names it by.</summary>
    public static TheoryData<string, string, string> InvisibleCharacters => new()
    {
        { "traffic​lights", "​", "U+200B" },
        { "a\tb", "\t", "U+0009" },
        { "a b", " ", "U+00A0" },
        { "a\u0001b", "\u0001", "U+0001" },
    };

    /// <summary>
    /// F7: "A character that cannot be seen is written as its code instead: U+ and four or more upper-case hex
    /// digits." The code is compared exactly, case included; "instead" means the character itself is not in the
    /// message.
    /// </summary>
    [Theory]
    [MemberData(nameof(InvisibleCharacters))]
    public void AC32_an_invisible_character_is_named_by_its_code(string typed, string character, string code)
    {
        var result = ProjectFiles.NameNewFile(typed, OnlyMain);

        ShouldBeRefused(result, typed, code, StringComparison.Ordinal);
        Assert.False(
            result.Problem!.Contains(character, StringComparison.Ordinal),
            $"NameNewFile(\"{typed.Replace(character, code)}\").Problem holds the invisible character itself; F7 names it by its code instead: \"{result.Problem}\".");
    }

    /// <summary>AC-32: "traffic.lights still contains '.'": a character that can be seen stays quoted.</summary>
    [Fact]
    public void AC32_a_visible_character_is_still_quoted()
    {
        var result = ProjectFiles.NameNewFile("traffic.lights", OnlyMain);

        ShouldBeRefused(result, "traffic.lights", "'.'", StringComparison.Ordinal);
    }

    // --- Helpers ---

    private static void ShouldBeValid(NewFileName? result, string typed, string className, string fileName)
    {
        var problems = new List<string>();
        if (result is null)
        {
            problems.Add("NameNewFile returned null.");
        }
        else
        {
            if (!result.IsValid)
            {
                problems.Add("Expected IsValid == true, but it is false.");
            }

            if (result.ClassName != className)
            {
                problems.Add($"Expected ClassName == {Show(className)}, but it is {Show(result.ClassName)}.");
            }

            if (result.FileName != fileName)
            {
                problems.Add($"Expected FileName == {Show(fileName)}, but it is {Show(result.FileName)}.");
            }

            if (result.Problem is not null)
            {
                problems.Add($"Expected Problem == null, but it is {Show(result.Problem)}.");
            }
        }

        Assert.True(problems.Count == 0, $"NameNewFile({Show(typed)}):\n  " + string.Join("\n  ", problems));
    }

    private static void ShouldBeRefused(NewFileName? result, string typed, string problemContains, StringComparison comparison)
    {
        var problems = RefusalProblems(result, typed, problemContains, comparison);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    private static List<string> RefusalProblems(NewFileName? result, string typed, string problemContains, StringComparison comparison)
    {
        var problems = new List<string>();
        var call = $"NameNewFile({Show(typed)})";
        if (result is null)
        {
            problems.Add($"{call} returned null.");
            return problems;
        }

        if (result.IsValid)
        {
            problems.Add($"{call}: expected IsValid == false, but it is true.");
        }

        if (result.ClassName is not null)
        {
            problems.Add($"{call}: expected ClassName == null, but it is {Show(result.ClassName)}.");
        }

        if (result.FileName is not null)
        {
            problems.Add($"{call}: expected FileName == null, but it is {Show(result.FileName)}.");
        }

        var how = comparison == StringComparison.Ordinal ? "exactly as written" : "ignoring case";
        if (string.IsNullOrEmpty(result.Problem))
        {
            problems.Add($"{call}: expected a non-empty Problem containing {Show(problemContains)} ({how}), but it is {Show(result.Problem)}.");
        }
        else if (!result.Problem.Contains(problemContains, comparison))
        {
            problems.Add($"{call}: expected Problem to contain {Show(problemContains)} ({how}), but it is {Show(result.Problem)}.");
        }

        return problems;
    }

    private static string Show(string? text) => text is null ? "null" : $"\"{text}\"";
}
