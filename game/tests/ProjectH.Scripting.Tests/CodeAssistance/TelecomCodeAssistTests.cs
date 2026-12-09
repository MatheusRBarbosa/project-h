using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 037 AC-28 and E3 (code assistance knows Telecom like the other modules), with E4's descriptions beside suggestions
/// and on hover, on <see cref="CodeAssist.Suggest"/>, <see cref="CodeAssist.OpensListAt"/> and <see cref="CodeAssist.Describe"/>.
/// Notation: see <see cref="Assist"/>. The sets of spec 009, 021, 033 and 035 that gain Telecom on import lines are restated
/// in SuggestionsTests, EnumCodeAssistTests, AdministrationCodeAssistTests and UtilitiesCodeAssistTests.
/// </summary>
public class TelecomCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 045 (E3): and TransportMode; restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    private const string TelecomMembers =
        "Attribute: tower_count tower_cost tower_radius covered_houses coverage happiness_bonus needed; Method: expand contract build_tower remove_tower houses_in_range"; // restated by spec 056 (AC-20): houses_in_range; changed by spec 055 (AC-18): needed

    // ---- AC-28: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Tele|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import Utilities\nimport |")]
    public void AC28_on_an_import_line_Telecom_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var telecom = result.Where(suggestion => suggestion.Name == "Telecom").ToArray();
        Assert.True(telecom.Length == 1 && telecom[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Telecom once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Telecom"), telecom[0].Description);
    }

    [Fact]
    public void AC28_import_lines_offer_every_module_Telecom_ninth() // restated by spec 039: Offices tenth
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // spec 040: Security eleventh; spec 041: Emergency twelfth; restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC28_once_imported_Telecom_is_not_offered_again_on_an_import_line()
    {
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Telecom" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import Telecom\nimport |"); // spec 040: Security; spec 041: Emergency; restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    // ---- E3: where a name is typed ----

    [Fact]
    public void AC28_E3_once_imported_Telecom_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Telecom", "import Telecom\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC28_E3_once_imported_Telecom_is_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Telecom; {EnumNames}", "import Telecom\nprint(|");

    [Fact]
    public void AC28_E3_without_its_import_Telecom_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once Telecom exists: with the import it is offered.
        Assert.Contains(Suggest("import Telecom\n|"), suggestion => suggestion.Name == "Telecom");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "Telecom");
    }

    // ---- AC-28: after Telecom. ----

    [Theory]
    [InlineData("import Telecom\nTelecom.|")]
    [InlineData("import Telecom\nTelecom.to|")]
    [InlineData("import Telecom\nprint(Telecom.|")]
    [InlineData("import Telecom\nwhile Telecom.coverage < 100:\n    Telecom.|")]
    public void AC28_after_Telecom_dot_the_offers_are_exactly_its_12_members(string marked)
        => Suggests(TelecomMembers, marked);

    [Fact]
    public void AC28_after_Telecom_dot_without_the_import_nothing_is_offered()
    {
        Suggests(TelecomMembers, "import Telecom\nTelecom.|");

        Suggests("nothing", "Telecom.|");
    }

    [Fact]
    public void AC28_E4_the_members_of_Telecom_have_their_descriptions_and_parameters()
    {
        var result = Suggest("import Telecom\nTelecom.|");
        Assert.Equal(12, result.Count); // restated by spec 056 (AC-20): houses_in_range is the eleventh; changed by spec 055 (AC-18): needed the twelfth

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Telecom", suggestion.Name), suggestion.Description);
        }

        Assert.Empty(result.Single(suggestion => suggestion.Name == "expand").Parameters);
        Assert.Empty(result.Single(suggestion => suggestion.Name == "contract").Parameters);
        Assert.Equal(["x", "z"], result.Single(suggestion => suggestion.Name == "build_tower").Parameters.ToArray());
        Assert.Equal(["x", "z"], result.Single(suggestion => suggestion.Name == "remove_tower").Parameters.ToArray());
        Assert.Equal(["x", "z"], result.Single(suggestion => suggestion.Name == "houses_in_range").Parameters.ToArray()); // spec 056 AC-19
        Assert.Empty(result.Single(suggestion => suggestion.Name == "coverage").Parameters);
    }

    /// <summary>In a class file that imports Telecom, the same members are offered.</summary>
    [Fact]
    public void AC28_in_a_class_file_after_Telecom_dot_the_same_12_members()
        => SuggestsIn("Masts.ai", TelecomMembers, "import Telecom\nclass Masts:\n    function f():\n        Telecom.|", (Main, ""));

    // ---- E4 on hover ----

    private const string HoverText =
        "import Telecom\n" +
        "Telecom.build_tower(4, -3)\n" +
        "print(Telecom.coverage)";

    public static TheoryData<int, int, int, string> HoverWords => new()
    {
        { 2, 1, 7, "" },
        { 2, 9, 19, "build_tower" },
        { 3, 15, 22, "coverage" },
    };

    [Theory]
    [MemberData(nameof(HoverWords))]
    public void AC28_E4_hovering_a_word_of_Telecom_gives_its_description(int line, int first, int last, string member)
    {
        var expected = member == "" ? CityModules.Describe("Telecom") : CityModules.Describe("Telecom", member);
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} (Telecom {member}): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }
}
