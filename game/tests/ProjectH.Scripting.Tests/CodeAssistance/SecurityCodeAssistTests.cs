using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 040 AC-29 and G5 (code assistance knows Security like the other modules), with G6's descriptions beside suggestions
/// and on hover, on <see cref="CodeAssist.Suggest"/> and <see cref="CodeAssist.Describe"/>. Notation: see
/// <see cref="Assist"/>. The import-line sets of specs 009, 021, 033, 035, 037 and 039 that gain Security are restated in
/// SuggestionsTests, EnumCodeAssistTests, AdministrationCodeAssistTests, UtilitiesCodeAssistTests, TelecomCodeAssistTests
/// and OfficesCodeAssistTests. The texts of table G6 are checked in Security/SecurityModuleTests.cs and
/// DescriptionsTests.TableD.
/// </summary>
public class SecurityCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 045 (E3): and TransportMode; restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    /// <summary>AC-1's 20 members: 14 variables and 6 methods.</summary>
    private const string SecurityMembers =
        "Attribute: crime capacity building_count staff_count car_count cars_on_duty prison_count prison_places prisoners arrests let_go operational_cost build_cost prison_cost needed happiness_bonus budget budget_bonus; " + // changed by spec 055 (AC-18); changed by spec 059 (D1): budget, budget_bonus
        "Method: expand contract hire_staff fire_staff build_prison remove_prison";

    // ---- AC-29: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Sec|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import Offices\nimport |")]
    public void AC29_on_an_import_line_Security_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var security = result.Where(suggestion => suggestion.Name == "Security").ToArray();
        Assert.True(security.Length == 1 && security[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Security once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Security"), security[0].Description);
    }

    [Fact]
    public void AC29_import_lines_offer_the_eleven_modules_Security_last()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // restated by spec 041: Emergency twelfth; restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC29_once_imported_Security_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once Security exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Security" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import Security\nimport |"); // restated by spec 041: Emergency; restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    [Fact]
    public void AC29_G5_once_imported_Security_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Security", "import Security\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC29_G5_once_imported_Security_is_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Security; {EnumNames}", "import Security\nprint(|");

    [Fact]
    public void AC29_G5_without_its_import_Security_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once Security exists: with the import it is offered.
        Assert.Contains(Suggest("import Security\n|"), suggestion => suggestion.Name == "Security");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "Security");
    }

    // ---- AC-29: after Security. ----

    [Theory]
    [InlineData("import Security\nSecurity.|")]
    [InlineData("import Security\nSecurity.pri|")]
    [InlineData("import Security\nprint(Security.|")]
    [InlineData("import Security\nwhile Security.crime > 20:\n    Security.|")]
    public void AC29_after_Security_dot_the_offers_are_exactly_its_24_members(string marked)
        => Suggests(SecurityMembers, marked);

    [Fact]
    public void AC29_after_Security_dot_without_the_import_nothing_is_offered()
    {
        Suggests(SecurityMembers, "import Security\nSecurity.|");

        Suggests("nothing", "Security.|");
    }

    /// <summary>Restated by spec 056 (A1, AC-19): expand and build_prison take an optional cell, x? and z?; every other member none.</summary>
    [Fact]
    public void AC29_G6_the_members_of_Security_have_their_descriptions_and_no_parameters_but_the_optional_cell()
    {
        var result = Suggest("import Security\nSecurity.|");
        Assert.Equal(24, result.Count); // changed by spec 055 (AC-18): needed, happiness_bonus; changed by spec 059 (D1): budget, budget_bonus

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Security", suggestion.Name), suggestion.Description);
            if (suggestion.Name is "expand" or "build_prison")
            {
                Assert.Equal(["x?", "z?"], suggestion.Parameters.ToArray());
            }
            else
            {
                Assert.Empty(suggestion.Parameters);
            }
        }
    }

    [Fact]
    public void AC29_in_a_class_file_after_Security_dot_the_same_24_members()
        => SuggestsIn("Police.ai", SecurityMembers, "import Security\nclass Police:\n    function f():\n        Security.|", (Main, ""));

    // ---- G6 on hover ----

    private const string HoverText =
        "import Security\n" +
        "Security.build_prison()\n" +
        "print(Security.crime)";

    [Theory]
    [InlineData(2, 1, 8, "Security", "")]
    [InlineData(2, 10, 21, "Security", "build_prison")]
    [InlineData(3, 16, 20, "Security", "crime")]
    public void AC29_G6_hovering_a_word_of_Security_gives_its_description(int line, int first, int last, string module, string member)
    {
        var expected = member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member);
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} ({module} {member}): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }
}
