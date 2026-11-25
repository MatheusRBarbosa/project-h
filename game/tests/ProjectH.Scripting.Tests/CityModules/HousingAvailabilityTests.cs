using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 019 (population growth and housing), the script side: AC-10 (the new read-only variable Housing.availability, its
/// place in CityModules.All and the descriptions of tables D1 and D2). Runs go through <see cref="AiScript.Run"/> with
/// new ScriptOptions(City: city). Spec 009's table D in CodeAssistance/DescriptionsTests.cs holds the same texts, so its
/// checks (every member described, at most 120 characters, one line) cover them too.
/// </summary>
public class HousingAvailabilityTests
{
    [Fact]
    public void AC10_availability_reads_the_city()
    {
        var city = City.Make(city => city.Housing.Availability = 3);

        Script.Run(Script.Listing("import Housing", "print(Housing.availability)"), City.Options(city), "019 AC-10")
            .ShouldSucceedPrinting("3");
    }

    [Fact]
    public void AC10_assigning_availability_is_a_read_only_Runtime_error()
    {
        var city = City.Make(city => city.Housing.Availability = 3);
        var before = City.Snapshot(city);

        var outcome = Script.Run(Script.Listing("import Housing", "Housing.availability = 1"), City.Options(city), "019 AC-10 assignment");

        outcome.ShouldFail(ScriptErrorKind.Runtime, line: 2, column: 9, messageContains: ["availability", "read-only"], file: "main.ai");
        outcome.Verify(City.AfterwardsProblems(before, city));
    }

    [Fact]
    public void AC10_All_lists_availability_after_building_count_and_before_build_cost_in_Housing()
    {
        var housing = CityModules.All.Single(module => module.Name == "Housing");

        Assert.Equal(["demand", "capacity", "building_count", "availability", "build_cost"], housing.Variables);
    }

    public static TheoryData<string, string, string> D1AndD2() => new()
    {
        // D1
        { "Housing", "availability", "How many houses stand empty, with nobody living in them." },
        // D2
        { "Population", "count", "How many people live in the city. It changes at the start of every month." },
        { "Population", "growth", "People expected to move in at the start of next month (below 0: to leave). Houses limit how many can come." },
        // Spec 023 R8 replaces this text.
        { "Housing", "demand", "How much the city needs new houses, 0 to 100. High when newcomers find no home; it eases as houses are built." },
        { "Housing", "capacity", "How full the houses are, as a percentage of the people they can hold." },
    };

    [Theory]
    [MemberData(nameof(D1AndD2))]
    public void AC10_Describe_gives_the_text_of_tables_D1_and_D2(string module, string member, string text)
    {
        Assert.Equal(text, CityModules.Describe(module, member));
    }

    /// <summary>Spec 009 (code suggestions): a new member is offered after its module's name, with its description.</summary>
    [Fact]
    public void AC10_availability_is_suggested_after_Housing_dot_with_its_description()
    {
        var suggestion = Assist.Suggest("import Housing\nHousing.|").SingleOrDefault(candidate => candidate.Name == "availability");

        Assert.True(suggestion is not null, "No suggestion named availability after Housing.");
        Assert.Equal(CityModules.Describe("Housing", "availability"), suggestion!.Description);
    }
}
