using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 043 AC-27 and E4 (code assistance knows Education like the other modules and EducationLevel like the other enums),
/// with E5's descriptions beside suggestions and on hover, on <see cref="CodeAssist.Suggest"/>,
/// <see cref="CodeAssist.OpensListAt"/> and <see cref="CodeAssist.Describe"/>. Notation: see <see cref="Assist"/>. The
/// import-line and enum-name sets of specs 009, 021, 033, 035, 037, 039, 040 and 041 that gain Education and
/// EducationLevel are restated in SuggestionsTests, EnumCodeAssistTests and the module code-assist tests. The texts of
/// table E5 are checked in Education/EducationModuleTests.cs and DescriptionsTests.TableD.
/// </summary>
public class EducationCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 045 (E3): and TransportMode; restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    /// <summary>AC-1's 19 members: 10 variables and 9 methods. Changed by spec 060 (AC-11): 27 members, 16 variables and 11 methods.</summary>
    private const string EducationMembers =
        "Attribute: education_level uneducated basic_educated middle_educated advanced_educated capacity building_count staff_count graduates operational_cost happiness_bonus budget budget_bonus research_centres research_cost research_bonus; " + // changed by spec 055 (AC-18); changed by spec 059 (D1): budget, budget_bonus; changed by spec 060 (C2): research_centres, research_cost, research_bonus
        "Method: build_school remove_school hire_staff fire_staff schools seats students teachers school_cost build_research_centre remove_research_centre"; // changed by spec 060 (C2)

    /// <summary>E4 (D-068): at the first argument of each method, exactly the three taught levels.</summary>
    private const string LevelOptions = "EnumMember: EducationLevel.BASIC EducationLevel.MIDDLE EducationLevel.ADVANCED";

    private const string LevelMembers = "EnumMember: NONE BASIC MIDDLE ADVANCED";

    // ---- AC-27: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Edu|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import Emergency\nimport |")]
    public void AC27_on_an_import_line_Education_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var education = result.Where(suggestion => suggestion.Name == "Education").ToArray();
        Assert.True(education.Length == 1 && education[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Education once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Education"), education[0].Description);
    }

    [Fact]
    public void AC27_import_lines_offer_the_thirteen_modules_Education_last()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC27_once_imported_Education_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once Education exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Education" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import Education\nimport |"); // restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    /// <summary>E4: EducationLevel is an enum, never offered on an import line, not even with a file of that name.</summary>
    [Fact]
    public void AC27_EducationLevel_is_never_offered_on_an_import_line()
    {
        // Only meaningful once EducationLevel exists: it is offered where a value is typed.
        Assert.Contains(Suggest("print(|"), suggestion => suggestion.Name == "EducationLevel" && suggestion.Kind == SuggestionKind.Enum);

        Assert.DoesNotContain(Suggest("import |", ("EducationLevel.ai", "class EducationLevel:")), suggestion => suggestion.Name == "EducationLevel");
    }

    [Fact]
    public void AC27_E4_once_imported_Education_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Education", "import Education\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC27_E4_once_imported_Education_and_EducationLevel_are_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Education; {EnumNames}", "import Education\nprint(|");

    [Fact]
    public void AC27_E4_without_its_import_Education_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once Education exists: with the import it is offered.
        Assert.Contains(Suggest("import Education\n|"), suggestion => suggestion.Name == "Education");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "Education");
    }

    // ---- AC-27: after Education. ----

    [Theory]
    [InlineData("import Education\nEducation.|")]
    [InlineData("import Education\nEducation.sea|")]
    [InlineData("import Education\nprint(Education.|")]
    [InlineData("import Education\nwhile Education.uneducated > 0:\n    Education.|")]
    public void AC27_after_Education_dot_the_offers_are_exactly_its_27_members(string marked) // renamed by spec 060 (AC-11): 22 -> 27
        => Suggests(EducationMembers, marked);

    [Fact]
    public void AC27_after_Education_dot_without_the_import_nothing_is_offered()
    {
        Suggests(EducationMembers, "import Education\nEducation.|");

        Suggests("nothing", "Education.|");
    }

    [Fact]
    public void AC27_E5_the_members_of_Education_have_their_descriptions_and_parameters()
    {
        var result = Suggest("import Education\nEducation.|");
        Assert.Equal(27, result.Count); // changed by spec 055 (AC-18): happiness_bonus; changed by spec 059 (D1): budget, budget_bonus; changed by spec 060 (AC-11): 27

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Education", suggestion.Name), suggestion.Description);
        }

        // Restated by spec 056 (A1, AC-19): build_school takes an optional cell after the level.
        Assert.Equal(["level", "x?", "z?"], result.Single(suggestion => suggestion.Name == "build_school").Parameters.ToArray());
        foreach (var method in new[] { "remove_school", "hire_staff", "fire_staff", "schools", "seats", "students", "teachers", "school_cost" })
        {
            Assert.Equal(["level"], result.Single(suggestion => suggestion.Name == method).Parameters.ToArray());
        }

        Assert.Empty(result.Single(suggestion => suggestion.Name == "uneducated").Parameters);

        // Changed by spec 060 (C2): the research centre's methods take the optional cell, or nothing.
        Assert.Equal(["x?", "z?"], result.Single(suggestion => suggestion.Name == "build_research_centre").Parameters.ToArray());
        Assert.Empty(result.Single(suggestion => suggestion.Name == "remove_research_centre").Parameters);
    }

    [Fact]
    public void AC27_in_a_class_file_after_Education_dot_the_same_27_members() // renamed by spec 060 (AC-11): 22 -> 27
        => SuggestsIn("Campus.ai", EducationMembers, "import Education\nclass Campus:\n    function f():\n        Education.|", (Main, ""));

    // ---- AC-27: after EducationLevel. ----

    [Theory]
    [InlineData("var l = EducationLevel.|")]
    [InlineData("print(EducationLevel.|")]
    [InlineData("print(EducationLevel.MID|")]
    [InlineData("import Education\nEducation.seats(EducationLevel.|")]
    public void AC27_after_EducationLevel_dot_the_offers_are_exactly_its_four_members(string marked)
        => Suggests(LevelMembers, marked);

    [Fact]
    public void AC27_after_EducationLevel_dot_in_a_class_method_its_four_members()
        => SuggestsIn("Campus.ai", LevelMembers, "class Campus:\n    function f():\n        var l = EducationLevel.|", (Main, ""));

    [Fact]
    public void AC27_E5_the_members_of_EducationLevel_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("print(EducationLevel.|");
        Assert.Equal(4, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.EnumMember, suggestion.Kind);
            Assert.Equal(BuiltinEnums.Describe("EducationLevel", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    /// <summary>E4: EducationLevel is offered wherever TaxType is, with its description.</summary>
    public static TheoryData<string, string> ValuePositions() => new()
    {
        { Main, "if |" },
        { Main, "var x = |" },
        { Main, "print(1, |" },
        { Main, "import Utilities\nUtilities.set_surplus(|" },
        { "Traffic.ai", "class Traffic:\n    var speed = |" },
        { "Traffic.ai", "class Traffic:\n    function go(dt):\n        print(|" },
    };

    [Theory]
    [MemberData(nameof(ValuePositions))]
    public void AC27_E4_EducationLevel_is_offered_wherever_TaxType_is_with_its_description(string fileName, string marked)
    {
        var result = fileName == Main ? Suggest(marked) : SuggestIn(fileName, marked, (Main, ""));

        var taxType = result.Any(suggestion => suggestion.Name == "TaxType" && suggestion.Kind == SuggestionKind.Enum);
        var level = result.Where(suggestion => suggestion.Name == "EducationLevel" && suggestion.Kind == SuggestionKind.Enum).ToArray();
        Assert.True(taxType, $"Setup: TaxType is not offered in {fileName} = {Show(marked)}: {Show(result)}.");
        Assert.True(level.Length == 1, $"Suggest in {fileName} = {Show(marked)}: expected Enum EducationLevel once, got {Show(result)}.");
        Assert.Equal(BuiltinEnums.Describe("EducationLevel"), level[0].Description);
        Assert.Empty(level[0].Parameters);
    }

    // ---- AC-27: the first argument of the nine methods (D-068) ----

    public static TheoryData<string> Methods() => new() { "build_school", "remove_school", "hire_staff", "fire_staff", "schools", "seats", "students", "teachers", "school_cost" };

    [Theory]
    [MemberData(nameof(Methods))]
    public void AC27_at_the_first_argument_of_each_method_the_list_opens_by_itself_with_exactly_the_three_taught_levels(string method)
    {
        var marked = $"import Education\nEducation.{method}(|";
        var (text, line, column) = Caret(marked);

        Assert.True(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), $"OpensListAt is false at the first argument of Education.{method}(.");
        Suggests(LevelOptions, marked);
    }

    /// <summary>E4 with spec 021 A4: other first-argument positions give the same three options, never NONE.</summary>
    [Theory]
    [InlineData("import Education\nEducation.hire_staff( |")]
    [InlineData("import Education\nEducation.hire_staff(Edu|")]
    [InlineData("import Education\nprint(Education.seats(|")]
    [InlineData("import Education\nif Education.build_school(|")]
    [InlineData("import Education\nEducation.students(|)")]
    public void AC27_E4_other_first_argument_positions_give_the_same_three_options(string marked)
        => Suggests(LevelOptions, marked);

    [Fact]
    public void AC27_E4_each_option_has_its_member_description()
    {
        var result = Suggest("import Education\nEducation.build_school(|");
        Assert.Equal(3, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.EnumMember, suggestion.Kind);
            var member = suggestion.Name["EducationLevel.".Length..];
            Assert.Equal(BuiltinEnums.Describe("EducationLevel", member), suggestion.Description);
        }
    }

    /// <summary>Spec 021 A8: the list opens by itself only where the module is imported.</summary>
    [Fact]
    public void AC27_E4_without_import_Education_the_list_does_not_open_by_itself()
    {
        // Only meaningful once the list opens with the import.
        var (imported, importedLine, importedColumn) = Caret("import Education\nEducation.build_school(|");
        Assert.True(CodeAssist.OpensListAt(Files((Main, imported)), Main, importedLine, importedColumn), "OpensListAt is false at Education.build_school( with import Education.");

        var (text, line, column) = Caret("Education.build_school(|");

        Assert.False(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), "OpensListAt is true at Education.build_school( without import Education.");
    }

    // ---- E5 on hover ----

    private const string HoverText =
        "import Education\n" +
        "Education.build_school(EducationLevel.MIDDLE)\n" +
        "print(Education.graduates)";

    /// <summary>Each word E5 describes, by its line, first and last column, and its description ("Enum|" for an enum).</summary>
    public static TheoryData<int, int, int, string> HoverWords => new()
    {
        { 2, 1, 9, "Education|" },
        { 2, 11, 22, "Education|build_school" },
        { 2, 24, 37, "EducationLevel|" },
        { 2, 39, 44, "EducationLevel|MIDDLE" },
        { 3, 17, 25, "Education|graduates" },
    };

    [Theory]
    [MemberData(nameof(HoverWords))]
    public void AC27_E5_hovering_a_word_of_Education_or_EducationLevel_gives_its_description(int line, int first, int last, string word)
    {
        var parts = word.Split('|');
        var expected = parts[0] == "EducationLevel"
            ? (parts[1] == "" ? BuiltinEnums.Describe("EducationLevel") : BuiltinEnums.Describe("EducationLevel", parts[1]))
            : (parts[1] == "" ? CityModules.Describe(parts[0]) : CityModules.Describe(parts[0], parts[1]));
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} ({word}): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }
}
