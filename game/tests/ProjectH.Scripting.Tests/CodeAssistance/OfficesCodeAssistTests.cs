using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 039 AC-23 and G4 (code assistance knows Offices like the other modules, and the new enum members), with G5's
/// descriptions beside suggestions and on hover, on <see cref="CodeAssist.Suggest"/>, <see cref="CodeAssist.OpensListAt"/>
/// and <see cref="CodeAssist.Describe"/>. Notation: see <see cref="Assist"/>. The sets of specs 009, 021, 033, 035 and 037
/// that gain Offices on import lines and OFFICE after TaxType. and ZoneType. are restated in SuggestionsTests,
/// EnumCodeAssistTests, AdministrationCodeAssistTests, UtilitiesCodeAssistTests and TelecomCodeAssistTests.
/// </summary>
public class OfficesCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 045 (E3): and TransportMode; restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    private const string OfficesMembers = "Attribute: demand capacity building_count jobs revenue build_cost; Method: expand contract";

    private const string TaxOptions = "EnumMember: TaxType.HOUSING TaxType.COMMERCIAL TaxType.INDUSTRY TaxType.OFFICE";

    private const string FourMembers = "EnumMember: HOUSING COMMERCIAL INDUSTRY OFFICE";

    // ---- AC-23: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Off|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import Telecom\nimport |")]
    public void AC23_on_an_import_line_Offices_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var offices = result.Where(suggestion => suggestion.Name == "Offices").ToArray();
        Assert.True(offices.Length == 1 && offices[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Offices once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Offices"), offices[0].Description);
    }

    [Fact]
    public void AC23_import_lines_offer_the_ten_modules_Offices_last()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // restated by spec 040: Security eleventh; by spec 041: Emergency twelfth; restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC23_once_imported_Offices_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once Offices exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Offices" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import Offices\nimport |"); // spec 040: Security; spec 041: Emergency; restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    [Fact]
    public void AC23_G4_once_imported_Offices_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Offices", "import Offices\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC23_G4_once_imported_Offices_is_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Offices; {EnumNames}", "import Offices\nprint(|");

    [Fact]
    public void AC23_G4_without_its_import_Offices_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once Offices exists: with the import it is offered.
        Assert.Contains(Suggest("import Offices\n|"), suggestion => suggestion.Name == "Offices");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "Offices");
    }

    // ---- AC-23: after Offices. ----

    [Theory]
    [InlineData("import Offices\nOffices.|")]
    [InlineData("import Offices\nOffices.jo|")]
    [InlineData("import Offices\nprint(Offices.|")]
    [InlineData("import Offices\nwhile Offices.building_count < 3:\n    Offices.|")]
    public void AC23_after_Offices_dot_the_offers_are_exactly_its_8_members(string marked)
        => Suggests(OfficesMembers, marked);

    [Fact]
    public void AC23_after_Offices_dot_without_the_import_nothing_is_offered()
    {
        Suggests(OfficesMembers, "import Offices\nOffices.|");

        Suggests("nothing", "Offices.|");
    }

    [Fact]
    public void AC23_G5_the_members_of_Offices_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("import Offices\nOffices.|");
        Assert.Equal(8, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Offices", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    [Fact]
    public void AC23_in_a_class_file_after_Offices_dot_the_same_8_members()
        => SuggestsIn("Towers.ai", OfficesMembers, "import Offices\nclass Towers:\n    function f():\n        Offices.|", (Main, ""));

    // ---- AC-23: after TaxType. and ZoneType. ----

    [Theory]
    [InlineData("var t = TaxType.|")]
    [InlineData("print(TaxType.|")]
    [InlineData("import Economy\nEconomy.set_tax_rate(TaxType.|")]
    public void AC23_after_TaxType_dot_exactly_its_four_members(string marked)
        => Suggests(FourMembers, marked);

    [Theory]
    [InlineData("var z = ZoneType.|")]
    [InlineData("print(ZoneType.|")]
    [InlineData("import Administration\nAdministration.create_district(\"A\", 0, 0, 1, 1, ZoneType.|")]
    public void AC23_after_ZoneType_dot_exactly_its_four_members(string marked)
        => Suggests(FourMembers, marked);

    [Fact]
    public void AC23_G5_OFFICE_has_its_description_beside_the_suggestion()
    {
        var tax = Suggest("print(TaxType.|").Single(suggestion => suggestion.Name == "OFFICE");
        var zone = Suggest("print(ZoneType.|").Single(suggestion => suggestion.Name == "OFFICE");

        Assert.Equal(BuiltinEnums.Describe("TaxType", "OFFICE"), tax.Description);
        Assert.Equal(BuiltinEnums.Describe("ZoneType", "OFFICE"), zone.Description);
    }

    // ---- AC-23: the first argument of set_tax_rate ----

    [Theory]
    [InlineData("import Economy\nEconomy.set_tax_rate(|")]
    [InlineData("import Economy\nEconomy.set_tax_rate( |")]
    [InlineData("import Economy\nEconomy.set_tax_rate(Of|")]
    public void AC23_the_first_argument_of_set_tax_rate_offers_exactly_the_four_TaxType_options(string marked)
        => Suggests(TaxOptions, marked);

    [Fact]
    public void AC23_at_the_first_argument_of_set_tax_rate_the_list_opens_by_itself_with_the_four_options()
    {
        var (text, line, column) = Caret("import Economy\nEconomy.set_tax_rate(|");

        Assert.True(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), "OpensListAt is false at the first argument of Economy.set_tax_rate(.");
        Suggests(TaxOptions, "import Economy\nEconomy.set_tax_rate(|");
    }

    // ---- G5 on hover ----

    private const string HoverText =
        "import Offices\n" +
        "Offices.expand()\n" +
        "print(Offices.jobs, TaxType.OFFICE, ZoneType.OFFICE)";

    [Theory]
    [InlineData(2, 1, 7, "Offices", "")]
    [InlineData(2, 9, 14, "Offices", "expand")]
    [InlineData(3, 15, 18, "Offices", "jobs")]
    public void AC23_G5_hovering_a_word_of_Offices_gives_its_description(int line, int first, int last, string module, string member)
    {
        var expected = member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member);
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} ({module} {member}): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }

    [Theory]
    [InlineData(3, 29, 34, "TaxType")]
    [InlineData(3, 46, 51, "ZoneType")]
    public void AC23_G5_hovering_OFFICE_gives_its_description(int line, int first, int last, string enumName)
    {
        var expected = BuiltinEnums.Describe(enumName, "OFFICE");
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} ({enumName}.OFFICE): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }
}
