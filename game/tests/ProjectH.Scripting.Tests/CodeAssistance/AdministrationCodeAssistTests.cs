using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 033 AC-24 (code assistance knows Administration and ZoneType, rule D3) and the "shown beside suggestions and on
/// hover" part of D4, on <see cref="CodeAssist.Suggest"/>, <see cref="CodeAssist.OpensListAt"/> and
/// <see cref="CodeAssist.Describe"/>. Notation: see <see cref="Assist"/>. The sets of spec 009 and 021 that gain
/// Administration on import lines and ZoneType where enum names are offered are restated in SuggestionsTests and
/// EnumCodeAssistTests.
/// </summary>
public class AdministrationCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";
    // Restated by spec 056 (C2, D1, AC-20): houses_in_range, after the two methods of spec 033.
    private const string AdministrationMembers = "Attribute: district_count; Method: create_district set_zones houses_in_range";
    // Restated by spec 039 (E2, G4): ZoneType gains OFFICE, fourth.
    private const string ZoneMembers = "EnumMember: HOUSING COMMERCIAL INDUSTRY OFFICE";
    // Restated by spec 035 (F4): SurplusMode too.
    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 045 (E3): and TransportMode; restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    // ---- AC-24: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Adm|")]
    [InlineData("import Housing\nimport |")]
    public void AC24_on_an_import_line_Administration_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var administration = result.Where(suggestion => suggestion.Name == "Administration").ToArray();
        Assert.True(administration.Length == 1 && administration[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Administration once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Administration"), administration[0].Description);
    }

    [Fact]
    public void AC24_once_imported_Administration_is_not_offered_again_on_an_import_line()
    {
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Administration" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import Administration\nimport |"); // Utilities: spec 035; Telecom: spec 037; Offices: spec 039; Security: spec 040; Emergency: spec 041; restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    [Fact]
    public void AC24_ZoneType_is_never_offered_on_an_import_line()
        => Assert.DoesNotContain(Suggest("import |", ("ZoneType.ai", "class ZoneType:")), suggestion => suggestion.Name == "ZoneType");

    // ---- AC-24: where a name is typed ----

    [Fact]
    public void AC24_once_imported_Administration_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Administration", "import Administration\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC24_once_imported_Administration_and_ZoneType_are_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Administration; {EnumNames}", "import Administration\nprint(|");

    [Fact]
    public void AC24_without_its_import_Administration_is_not_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; {EnumNames}", "print(|");

    // ---- AC-24: after Administration. ----

    [Theory]
    [InlineData("import Administration\nAdministration.|")]
    [InlineData("import Administration\nAdministration.cre|")]
    [InlineData("import Administration\nprint(Administration.|")]
    [InlineData("import Administration\nif true:\n    Administration.|")]
    public void AC24_after_Administration_dot_the_offers_are_exactly_its_four_members(string marked)
        => Suggests(AdministrationMembers, marked);

    [Fact]
    public void AC24_after_Administration_dot_without_the_import_nothing_is_offered()
    {
        Suggests(AdministrationMembers, "import Administration\nAdministration.|");

        Suggests("nothing", "Administration.|");
    }

    [Fact]
    public void AC24_D4_the_members_of_Administration_have_their_descriptions_and_parameters()
    {
        var result = Suggest("import Administration\nAdministration.|");
        Assert.Equal(4, result.Count); // restated by spec 056 (AC-20): houses_in_range is the fourth member

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Administration", suggestion.Name), suggestion.Description);
        }

        Assert.Empty(result.Single(suggestion => suggestion.Name == "district_count").Parameters);
        Assert.Equal(["name", "x1", "z1", "x2", "z2", "...zones"], result.Single(suggestion => suggestion.Name == "create_district").Parameters.ToArray());
        Assert.Equal(["name", "...zones"], result.Single(suggestion => suggestion.Name == "set_zones").Parameters.ToArray());
        Assert.Equal(["x", "z", "radius"], result.Single(suggestion => suggestion.Name == "houses_in_range").Parameters.ToArray()); // spec 056 AC-19
    }

    // ---- AC-24: after ZoneType. ----

    [Theory]
    [InlineData("var z = ZoneType.|")]
    [InlineData("print(ZoneType.|")]
    [InlineData("print(ZoneType.IND|")]
    [InlineData("import Administration\nAdministration.create_district(\"A\", 0, 0, 0, 0, ZoneType.|")]
    [InlineData("import Administration\nAdministration.set_zones(\"A\", ZoneType.HOUSING, ZoneType.|")]
    public void AC24_after_ZoneType_dot_the_offers_are_exactly_its_three_members(string marked)
        => Suggests(ZoneMembers, marked);

    [Fact]
    public void AC24_after_ZoneType_dot_in_a_class_method_the_three_members()
        => SuggestsIn("Bank.ai", ZoneMembers, "class Bank:\n    function f():\n        var z = ZoneType.|", (Main, ""));

    [Fact]
    public void AC24_D4_the_members_of_ZoneType_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("print(ZoneType.|");
        Assert.Equal(4, result.Count); // restated by spec 039 (E2): OFFICE too

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.EnumMember, suggestion.Kind);
            Assert.Equal(BuiltinEnums.Describe("ZoneType", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    [Theory]
    [InlineData("print(zonetype.|")]
    [InlineData("print(ZoneType.HOUSING.|")]
    [InlineData("print(ZONETYPE.|")]
    public void AC24_another_case_or_a_dot_after_a_member_gives_nothing(string marked)
    {
        // Only meaningful once ZoneType exists: the exact name gives its members.
        Suggests(ZoneMembers, "print(ZoneType.|");

        Suggests("nothing", marked);
    }

    // ---- AC-24: ZoneType where TaxType is offered ----

    public static TheoryData<string, string> ValuePositions()
    {
        var data = new TheoryData<string, string>
        {
            { Main, "if |" },
            { Main, "var x = |" },
            { Main, "print(1, |" },
            { Main, "var n = 3\nfor i in range(|" },
            { Main, "import Administration\nAdministration.create_district(|" },
            { Main, "import Administration\nAdministration.create_district(\"A\", 0, 0, 0, 0, |" },
            { Main, "import Administration\nAdministration.set_zones(\"A\", |" },
            { Main, "import Administration\nAdministration.set_zones(\"A\", ZoneType.HOUSING, |" },
            { "Traffic.ai", "class Traffic:\n    var speed = |" },
            { "Traffic.ai", "class Traffic:\n    function go(dt):\n        print(|" },
        };
        return data;
    }

    [Theory]
    [MemberData(nameof(ValuePositions))]
    public void AC24_ZoneType_is_offered_wherever_TaxType_is_with_its_description(string fileName, string marked)
    {
        var result = fileName == Main ? Suggest(marked) : SuggestIn(fileName, marked, (Main, ""));

        var taxType = result.Any(suggestion => suggestion.Name == "TaxType" && suggestion.Kind == SuggestionKind.Enum);
        var zoneType = result.Where(suggestion => suggestion.Name == "ZoneType" && suggestion.Kind == SuggestionKind.Enum).ToArray();
        Assert.True(taxType, $"Setup: TaxType is not offered in {fileName} = {Show(marked)}: {Show(result)}.");
        Assert.True(zoneType.Length == 1, $"Suggest in {fileName} = {Show(marked)}: expected Enum ZoneType once, got {Show(result)}.");
        Assert.Equal(BuiltinEnums.Describe("ZoneType"), zoneType[0].Description);
        Assert.Empty(zoneType[0].Parameters);
    }

    /// <summary>D3: "The list does not open by itself at the zone arguments" (nor at the others): D-068 applies only to set_tax_rate( and set_budget(.</summary>
    [Theory]
    [InlineData("import Administration\nAdministration.create_district(|")]
    [InlineData("import Administration\nAdministration.create_district(\"A\", 0, 0, 0, 0, |")]
    [InlineData("import Administration\nAdministration.create_district(\"A\", 0, 0, 0, 0, ZoneType.HOUSING, |")]
    [InlineData("import Administration\nAdministration.set_zones(|")]
    [InlineData("import Administration\nAdministration.set_zones(\"A\", |")]
    public void AC24_D3_the_list_does_not_open_by_itself_at_the_arguments_of_Administration(string marked)
    {
        // Only meaningful once Administration exists: the position offers the values, ZoneType among them.
        Assert.Contains(Suggest(marked), suggestion => suggestion.Name == "ZoneType" && suggestion.Kind == SuggestionKind.Enum);

        var (text, line, column) = Caret(marked);
        Assert.False(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), $"OpensListAt is true in main.ai = {Show(marked)}.");
    }

    // ---- D4 on hover ----

    private const string HoverText =
        "import Administration\n" +
        "Administration.create_district(\"A\", 0, 0, 1, 1, ZoneType.INDUSTRY)\n" +
        "Administration.set_zones(\"A\", ZoneType.HOUSING)\n" +
        "print(Administration.district_count, ZoneType.COMMERCIAL)";

    /// <summary>Each word D4 describes, by its line, first and last column, and its description.</summary>
    public static TheoryData<int, int, int, string> HoverWords => new()
    {
        { 2, 1, 14, "Administration|" },
        { 2, 16, 30, "Administration|create_district" },
        { 2, 49, 56, "ZoneType|" },
        { 2, 58, 65, "ZoneType|INDUSTRY" },
        { 3, 16, 24, "Administration|set_zones" },
        { 3, 31, 38, "ZoneType|" },
        { 3, 40, 46, "ZoneType|HOUSING" },
        { 4, 22, 35, "Administration|district_count" },
        { 4, 38, 45, "ZoneType|" },
        { 4, 47, 56, "ZoneType|COMMERCIAL" },
    };

    [Theory]
    [MemberData(nameof(HoverWords))]
    public void AC24_D4_hovering_a_word_of_Administration_or_ZoneType_gives_its_description(int line, int first, int last, string word)
    {
        var parts = word.Split('|');
        var expected = parts[0] == "ZoneType"
            ? (parts[1] == "" ? BuiltinEnums.Describe("ZoneType") : BuiltinEnums.Describe("ZoneType", parts[1]))
            : (parts[1] == "" ? CityModules.Describe("Administration") : CityModules.Describe("Administration", parts[1]));
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} ({word}): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }
}
