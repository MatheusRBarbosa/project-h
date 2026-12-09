using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 046 AC-30 and E3 (code assistance knows Leisure and LeisureType like the other modules and enums), with E4's
/// descriptions beside suggestions and on hover, on <see cref="CodeAssist.Suggest"/>, <see cref="CodeAssist.OpensListAt"/>
/// and <see cref="CodeAssist.Describe"/>. Notation: see <see cref="Assist"/>. The sets of earlier specs that gain Leisure on
/// import lines and LeisureType among the enum names are restated in their own files (SuggestionsTests, EnumCodeAssistTests
/// and every module's code-assist tests).
/// </summary>
public class LeisureCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    /// <summary>AC-1's 11 members: 4 variables and 7 methods. Restated by spec 056 (AC-20): houses_in_range makes 12.</summary>
    private const string LeisureMembers =
        "Attribute: building_count covered_houses coverage happiness_bonus needed; Method: build remove expand contract count cost radius houses_in_range"; // changed by spec 055 (AC-18): needed

    private const string TypeMembers = "EnumMember: PARK SPORTS_COURT PLAZA";

    // ---- AC-30: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Lei|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import Transport\nimport |")]
    public void AC30_on_an_import_line_Leisure_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var leisure = result.Where(suggestion => suggestion.Name == "Leisure").ToArray();
        Assert.True(leisure.Length == 1 && leisure[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Leisure once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Leisure"), leisure[0].Description);
    }

    [Fact]
    public void AC30_import_lines_offer_the_fifteen_modules_Leisure_last()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC30_once_imported_Leisure_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once Leisure exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Leisure" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import Leisure\nimport |"); // restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    /// <summary>E3: LeisureType is an enum, never offered on an import line, not even with a file of that name.</summary>
    [Fact]
    public void AC30_LeisureType_is_never_offered_on_an_import_line()
    {
        // Only meaningful once LeisureType exists: it is offered where a value is typed.
        Assert.Contains(Suggest("print(|"), suggestion => suggestion.Name == "LeisureType" && suggestion.Kind == SuggestionKind.Enum);

        Assert.DoesNotContain(Suggest("import |", ("LeisureType.ai", "class LeisureType:")), suggestion => suggestion.Name == "LeisureType");
    }

    // ---- E3: where a name is typed ----

    [Fact]
    public void AC30_E3_once_imported_Leisure_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Leisure", "import Leisure\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC30_E3_once_imported_Leisure_and_LeisureType_are_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Leisure; {EnumNames}", "import Leisure\nprint(|");

    [Fact]
    public void AC30_E3_without_its_import_Leisure_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once Leisure exists: with the import it is offered.
        Assert.Contains(Suggest("import Leisure\n|"), suggestion => suggestion.Name == "Leisure");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "Leisure");
    }

    // ---- AC-30: after Leisure. ----

    [Theory]
    [InlineData("import Leisure\nLeisure.|")]
    [InlineData("import Leisure\nLeisure.co|")]
    [InlineData("import Leisure\nprint(Leisure.|")]
    [InlineData("import Leisure\nif Leisure.coverage < 80:\n    Leisure.|")]
    public void AC30_after_Leisure_dot_the_offers_are_exactly_the_13_members_of_AC1_spec_056_and_spec_055(string marked)
        => Suggests(LeisureMembers, marked);

    [Fact]
    public void AC30_after_Leisure_dot_without_the_import_nothing_is_offered()
    {
        Suggests(LeisureMembers, "import Leisure\nLeisure.|");

        Suggests("nothing", "Leisure.|");
    }

    [Fact]
    public void AC30_E4_the_members_of_Leisure_have_their_descriptions_and_parameters()
    {
        var result = Suggest("import Leisure\nLeisure.|");
        Assert.Equal(13, result.Count); // restated by spec 056 (AC-20); changed by spec 055 (AC-18): needed

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Leisure", suggestion.Name), suggestion.Description);
        }

        Assert.Equal(["type", "x", "z"], result.Single(suggestion => suggestion.Name == "build").Parameters.ToArray());
        Assert.Equal(["x", "z"], result.Single(suggestion => suggestion.Name == "remove").Parameters.ToArray());
        Assert.Equal(["type", "x", "z"], result.Single(suggestion => suggestion.Name == "houses_in_range").Parameters.ToArray()); // spec 056 AC-19
        foreach (var name in new[] { "expand", "contract", "count", "cost", "radius" })
        {
            Assert.Equal(["type"], result.Single(suggestion => suggestion.Name == name).Parameters.ToArray());
        }

        Assert.Empty(result.Single(suggestion => suggestion.Name == "coverage").Parameters);
    }

    [Fact]
    public void AC30_in_a_class_file_after_Leisure_dot_the_same_13_members()
        => SuggestsIn("Parks.ai", LeisureMembers, "import Leisure\nclass Parks:\n    function f():\n        Leisure.|", (Main, ""));

    // ---- AC-30: after LeisureType. ----

    [Theory]
    [InlineData("var t = LeisureType.|")]
    [InlineData("print(LeisureType.|")]
    [InlineData("print(LeisureType.SP|")]
    [InlineData("import Leisure\nLeisure.build(LeisureType.|")]
    [InlineData("import Leisure\nLeisure.expand(LeisureType.|")]
    public void AC30_after_LeisureType_dot_the_offers_are_exactly_PARK_SPORTS_COURT_and_PLAZA(string marked)
        => Suggests(TypeMembers, marked);

    [Fact]
    public void AC30_after_LeisureType_dot_in_a_class_method_the_three_members()
        => SuggestsIn("Parks.ai", TypeMembers, "class Parks:\n    function f():\n        var t = LeisureType.|", (Main, ""));

    [Fact]
    public void AC30_E4_the_members_of_LeisureType_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("print(LeisureType.|");
        Assert.Equal(3, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.EnumMember, suggestion.Kind);
            Assert.Equal(BuiltinEnums.Describe("LeisureType", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    /// <summary>AC-30: LeisureType is offered wherever TaxType is, with its description.</summary>
    public static TheoryData<string, string> ValuePositions() => new()
    {
        { Main, "if |" },
        { Main, "var x = |" },
        { Main, "print(1, |" },
        { Main, "import Utilities\nUtilities.set_surplus(|" },
        { "Parks.ai", "class Parks:\n    var kind = |" },
        { "Parks.ai", "class Parks:\n    function go(dt):\n        print(|" },
    };

    [Theory]
    [MemberData(nameof(ValuePositions))]
    public void AC30_LeisureType_is_offered_wherever_TaxType_is_with_its_description(string fileName, string marked)
    {
        var result = fileName == Main ? Suggest(marked) : SuggestIn(fileName, marked, (Main, ""));

        var taxType = result.Any(suggestion => suggestion.Name == "TaxType" && suggestion.Kind == SuggestionKind.Enum);
        var type = result.Where(suggestion => suggestion.Name == "LeisureType" && suggestion.Kind == SuggestionKind.Enum).ToArray();
        Assert.True(taxType, $"Setup: TaxType is not offered in {fileName} = {Show(marked)}: {Show(result)}.");
        Assert.True(type.Length == 1, $"Suggest in {fileName} = {Show(marked)}: expected Enum LeisureType once, got {Show(result)}.");
        Assert.Equal(BuiltinEnums.Describe("LeisureType"), type[0].Description);
        Assert.Empty(type[0].Parameters);
    }

    // ---- E3: the list does not open by itself at any Leisure argument ----

    public static TheoryData<string> ArgumentPositions() => new()
    {
        "import Leisure\nLeisure.build(|",
        "import Leisure\nLeisure.build(LeisureType.PARK, |",
        "import Leisure\nLeisure.build(LeisureType.PARK, 4, |",
        "import Leisure\nLeisure.remove(|",
        "import Leisure\nLeisure.remove(4, |",
        "import Leisure\nLeisure.expand(|",
        "import Leisure\nLeisure.contract(|",
        "import Leisure\nLeisure.count(|",
        "import Leisure\nLeisure.cost(|",
        "import Leisure\nLeisure.radius(|",
    };

    [Theory]
    [MemberData(nameof(ArgumentPositions))]
    public void AC30_E3_the_list_does_not_open_by_itself_at_any_Leisure_argument(string marked)
    {
        // Only meaningful once the list opens by itself somewhere: D-068's set_tax_rate( still does.
        var (taxText, taxLine, taxColumn) = Caret("import Economy\nEconomy.set_tax_rate(|");
        Assert.True(CodeAssist.OpensListAt(Files((Main, taxText)), Main, taxLine, taxColumn), "Setup: OpensListAt is false at Economy.set_tax_rate(.");
        // And only meaningful once Leisure exists.
        Assert.Contains(Suggest("import Leisure\nLeisure.|"), suggestion => suggestion.Name == "build");

        var (text, line, column) = Caret(marked);

        Assert.False(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), $"OpensListAt is true at {Show(marked)}; E3: the list does not open by itself at any Leisure argument.");
    }

    /// <summary>E3: at the type argument, typed by hand, the usual value set is offered (LeisureType among the enums).</summary>
    [Fact]
    public void AC30_E3_at_the_type_argument_of_build_the_usual_value_set_is_offered()
        => Suggests($"{ValueStart}; Module: Leisure; {EnumNames}", "import Leisure\nLeisure.build(|");

    // ---- E4 on hover ----

    private const string HoverText =
        "import Leisure\n" +
        "Leisure.build(LeisureType.SPORTS_COURT, -6, 2)\n" +
        "print(Leisure.coverage)";

    public static TheoryData<int, int, int, string> HoverWords => new()
    {
        { 2, 1, 7, "Leisure|" },
        { 2, 9, 13, "Leisure|build" },
        { 2, 15, 25, "LeisureType|" },
        { 2, 27, 38, "LeisureType|SPORTS_COURT" },
        { 3, 15, 22, "Leisure|coverage" },
    };

    [Theory]
    [MemberData(nameof(HoverWords))]
    public void AC30_E4_hovering_a_word_of_Leisure_or_LeisureType_gives_its_description(int line, int first, int last, string word)
    {
        var parts = word.Split('|');
        var expected = parts[0] == "LeisureType"
            ? (parts[1] == "" ? BuiltinEnums.Describe("LeisureType") : BuiltinEnums.Describe("LeisureType", parts[1]))
            : (parts[1] == "" ? CityModules.Describe("Leisure") : CityModules.Describe("Leisure", parts[1]));
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} ({word}): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }
}
