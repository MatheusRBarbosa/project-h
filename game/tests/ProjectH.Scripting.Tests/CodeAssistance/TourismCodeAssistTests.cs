using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 048 AC-16 and D3 (code assistance knows Tourism like the other modules), with D4's descriptions beside suggestions,
/// on <see cref="CodeAssist.Suggest"/>. Notation: see <see cref="Assist"/>. The sets of earlier specs that gain Tourism on
/// import lines are restated in their own files (SuggestionsTests, EnumCodeAssistTests and every module's code-assist tests).
/// </summary>
public class TourismCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    /// <summary>AC-1's 21 members: 16 variables and 5 methods.</summary>
    private const string TourismMembers =
        "Attribute: tourists potential_tourists organic_tourists paid_tourists attraction_tourists beds revenue crowding happiness_penalty "
        + "campaign_count campaign_spending capacity building_count hotel_count build_cost hotel_cost; "
        + "Method: expand contract build_hotel remove_hotel start_campaign";

    // ---- AC-16: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Tou|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import Environment\nimport |")]
    public void AC16_on_an_import_line_Tourism_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var tourism = result.Where(suggestion => suggestion.Name == "Tourism").ToArray();
        Assert.True(tourism.Length == 1 && tourism[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Tourism once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Tourism"), tourism[0].Description);
    }

    [Fact]
    public void AC16_import_lines_offer_every_module_Tourism_seventeenth() // renamed by spec 049: eighteen modules now
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC16_once_imported_Tourism_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once Tourism exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Tourism" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment NaturalEvents ForeignEvents InternalEvents", "import Tourism\nimport |"); // restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    // ---- D3: where a name is typed ----

    [Fact]
    public void AC16_D3_once_imported_Tourism_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Tourism", "import Tourism\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC16_D3_once_imported_Tourism_is_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Tourism; {EnumNames}", "import Tourism\nprint(|");

    [Fact]
    public void AC16_D3_without_its_import_Tourism_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once Tourism exists: with the import it is offered.
        Assert.Contains(Suggest("import Tourism\n|"), suggestion => suggestion.Name == "Tourism");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "Tourism");
    }

    // ---- AC-16: after Tourism. ----

    [Theory]
    [InlineData("import Tourism\nTourism.|")]
    [InlineData("import Tourism\nTourism.to|")]
    [InlineData("import Tourism\nprint(Tourism.|")]
    [InlineData("import Tourism\nif Tourism.crowding < 20 and Tourism.campaign_count == 0:\n    Tourism.|")]
    public void AC16_after_Tourism_dot_the_offers_are_exactly_the_21_members_of_AC1(string marked)
        => Suggests(TourismMembers, marked);

    [Fact]
    public void AC16_after_Tourism_dot_without_the_import_nothing_is_offered()
    {
        Suggests(TourismMembers, "import Tourism\nTourism.|");

        Suggests("nothing", "Tourism.|");
    }

    /// <summary>Restated by spec 056 (A1, AC-19): expand and build_hotel take an optional cell, x? and z?.</summary>
    [Fact]
    public void AC16_D4_the_members_of_Tourism_have_their_descriptions_and_start_campaign_its_parameter()
    {
        var result = Suggest("import Tourism\nTourism.|");
        Assert.Equal(21, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Tourism", suggestion.Name), suggestion.Description);
            string[] parameters = suggestion.Name switch
            {
                "start_campaign" => ["value"],
                "expand" or "build_hotel" => ["x?", "z?"],
                _ => [],
            };
            Assert.Equal(parameters, suggestion.Parameters.ToArray());
        }
    }

    [Fact]
    public void AC16_in_a_class_file_after_Tourism_dot_the_same_21_members()
        => SuggestsIn("Guide.ai", TourismMembers, "import Tourism\nclass Guide:\n    function f():\n        Tourism.|", (Main, ""));
}
