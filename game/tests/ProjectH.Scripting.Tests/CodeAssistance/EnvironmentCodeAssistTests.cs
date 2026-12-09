using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 047 AC-15 and D3 (code assistance knows Environment like the other modules), with D4's descriptions beside
/// suggestions, on <see cref="CodeAssist.Suggest"/>. Notation: see <see cref="Assist"/>. The sets of earlier specs that gain
/// Environment on import lines are restated in their own files (SuggestionsTests, EnumCodeAssistTests and every module's
/// code-assist tests).
/// </summary>
public class EnvironmentCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    /// <summary>AC-1's 12 members: 10 variables and 2 methods.</summary>
    private const string EnvironmentMembers =
        "Attribute: air_quality water_quality air_emissions water_emissions cleaning leisure_cleaning capacity sickness_bonus building_count build_cost; Method: expand contract";

    // ---- AC-15: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Env|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import Leisure\nimport |")]
    public void AC15_on_an_import_line_Environment_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var environment = result.Where(suggestion => suggestion.Name == "Environment").ToArray();
        Assert.True(environment.Length == 1 && environment[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Environment once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Environment"), environment[0].Description);
    }

    [Fact]
    public void AC15_import_lines_offer_the_sixteen_modules_Environment_last()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC15_once_imported_Environment_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once Environment exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Environment" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Tourism NaturalEvents ForeignEvents InternalEvents", "import Environment\nimport |"); // restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    // ---- D3: where a name is typed ----

    [Fact]
    public void AC15_D3_once_imported_Environment_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Environment", "import Environment\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC15_D3_once_imported_Environment_is_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Environment; {EnumNames}", "import Environment\nprint(|");

    [Fact]
    public void AC15_D3_without_its_import_Environment_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once Environment exists: with the import it is offered.
        Assert.Contains(Suggest("import Environment\n|"), suggestion => suggestion.Name == "Environment");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "Environment");
    }

    // ---- AC-15: after Environment. ----

    [Theory]
    [InlineData("import Environment\nEnvironment.|")]
    [InlineData("import Environment\nEnvironment.wa|")]
    [InlineData("import Environment\nprint(Environment.|")]
    [InlineData("import Environment\nif Environment.air_quality < 70:\n    Environment.|")]
    public void AC15_after_Environment_dot_the_offers_are_exactly_the_12_members_of_AC1(string marked)
        => Suggests(EnvironmentMembers, marked);

    [Fact]
    public void AC15_after_Environment_dot_without_the_import_nothing_is_offered()
    {
        Suggests(EnvironmentMembers, "import Environment\nEnvironment.|");

        Suggests("nothing", "Environment.|");
    }

    /// <summary>Restated by spec 056 (A1, AC-19): expand takes an optional cell, x? and z?; every other member none.</summary>
    [Fact]
    public void AC15_D4_the_members_of_Environment_have_their_descriptions_and_no_parameters_but_the_optional_cell()
    {
        var result = Suggest("import Environment\nEnvironment.|");
        Assert.Equal(12, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Environment", suggestion.Name), suggestion.Description);
            Assert.Equal(suggestion.Name == "expand" ? ["x?", "z?"] : [], suggestion.Parameters.ToArray());
        }
    }

    [Fact]
    public void AC15_in_a_class_file_after_Environment_dot_the_same_12_members()
        => SuggestsIn("Cleaner.ai", EnvironmentMembers, "import Environment\nclass Cleaner:\n    function f():\n        Environment.|", (Main, ""));
}
