using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 041 AC-27 and G5 (code assistance knows Emergency like the other modules), with G6's descriptions beside
/// suggestions and on hover, on <see cref="CodeAssist.Suggest"/> and <see cref="CodeAssist.Describe"/>. Notation: see
/// <see cref="Assist"/>. The import-line sets of specs 009, 021, 033, 035, 037, 039 and 040 that gain Emergency are
/// restated in SuggestionsTests, EnumCodeAssistTests, AdministrationCodeAssistTests, UtilitiesCodeAssistTests,
/// TelecomCodeAssistTests, OfficesCodeAssistTests and SecurityCodeAssistTests. The texts of table G6 are checked in
/// Emergency/EmergencyModuleTests.cs and DescriptionsTests.TableD.
/// </summary>
public class EmergencyCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 045 (E3): and TransportMode; restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    /// <summary>AC-1's 20 members: 12 variables and 8 methods.</summary>
    private const string EmergencyMembers =
        "Attribute: capacity building_count staff_count truck_count trucks_on_duty trucks_busy incidents fires fires_put_out houses_lost operational_cost build_cost budget budget_bonus; " + // changed by spec 059 (D1): budget, budget_bonus
        "Method: expand contract hire_staff fire_staff prioritize incident_id incident_stage incident_has_truck";

    // ---- AC-27: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Eme|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import Security\nimport |")]
    public void AC27_on_an_import_line_Emergency_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var emergency = result.Where(suggestion => suggestion.Name == "Emergency").ToArray();
        Assert.True(emergency.Length == 1 && emergency[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Emergency once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Emergency"), emergency[0].Description);
    }

    [Fact]
    public void AC27_import_lines_offer_the_twelve_modules_Emergency_last()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC27_once_imported_Emergency_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once Emergency exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Emergency" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import Emergency\nimport |"); // restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    [Fact]
    public void AC27_G5_once_imported_Emergency_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Emergency", "import Emergency\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC27_G5_once_imported_Emergency_is_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Emergency; {EnumNames}", "import Emergency\nprint(|");

    [Fact]
    public void AC27_G5_without_its_import_Emergency_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once Emergency exists: with the import it is offered.
        Assert.Contains(Suggest("import Emergency\n|"), suggestion => suggestion.Name == "Emergency");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "Emergency");
    }

    // ---- AC-27: after Emergency. ----

    [Theory]
    [InlineData("import Emergency\nEmergency.|")]
    [InlineData("import Emergency\nEmergency.inc|")]
    [InlineData("import Emergency\nprint(Emergency.|")]
    [InlineData("import Emergency\nwhile Emergency.fires > 0:\n    Emergency.|")]
    public void AC27_after_Emergency_dot_the_offers_are_exactly_its_22_members(string marked)
        => Suggests(EmergencyMembers, marked);

    [Fact]
    public void AC27_after_Emergency_dot_without_the_import_nothing_is_offered()
    {
        Suggests(EmergencyMembers, "import Emergency\nEmergency.|");

        Suggests("nothing", "Emergency.|");
    }

    [Fact]
    public void AC27_G6_the_members_of_Emergency_have_their_descriptions_and_parameters()
    {
        var result = Suggest("import Emergency\nEmergency.|");
        Assert.Equal(22, result.Count); // changed by spec 059 (D1): budget, budget_bonus

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Emergency", suggestion.Name), suggestion.Description);
        }

        Assert.Equal(["x?", "z?"], result.Single(suggestion => suggestion.Name == "expand").Parameters.ToArray()); // restated by spec 056 (AC-19)
        Assert.Empty(result.Single(suggestion => suggestion.Name == "hire_staff").Parameters);
        Assert.Equal(["id"], result.Single(suggestion => suggestion.Name == "prioritize").Parameters.ToArray());
        Assert.Equal(["index"], result.Single(suggestion => suggestion.Name == "incident_id").Parameters.ToArray());
        Assert.Equal(["id"], result.Single(suggestion => suggestion.Name == "incident_stage").Parameters.ToArray());
        Assert.Equal(["id"], result.Single(suggestion => suggestion.Name == "incident_has_truck").Parameters.ToArray());
        Assert.Empty(result.Single(suggestion => suggestion.Name == "fires").Parameters);
    }

    [Fact]
    public void AC27_in_a_class_file_after_Emergency_dot_the_same_22_members()
        => SuggestsIn("Dispatch.ai", EmergencyMembers, "import Emergency\nclass Dispatch:\n    function f():\n        Emergency.|", (Main, ""));

    // ---- G6 on hover ----

    private const string HoverText =
        "import Emergency\n" +
        "Emergency.prioritize(1)\n" +
        "print(Emergency.trucks_busy)";

    [Theory]
    [InlineData(2, 1, 9, "Emergency", "")]
    [InlineData(2, 11, 20, "Emergency", "prioritize")]
    [InlineData(3, 17, 27, "Emergency", "trucks_busy")]
    public void AC27_G6_hovering_a_word_of_Emergency_gives_its_description(int line, int first, int last, string module, string member)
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
