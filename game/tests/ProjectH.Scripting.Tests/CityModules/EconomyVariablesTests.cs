using ProjectH.Scripting.API;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 016 (the month step), "Scripts see the new values": AC-17 (Population.employment_rate, Commercial.stock and
/// Industry.revenue are read-only script variables) and AC-18 (listed last in their module, described with the texts of
/// tables D1 and D2, offered by code suggestions). The full description table, with the D2 changes, is spec 009's
/// <see cref="DescriptionsTests.TableD"/>.
/// </summary>
public class EconomyVariablesTests
{
    /// <summary>"A city with Population EmploymentRate 37.5, Commercial Stock 120, Industry Revenue 2900."</summary>
    private static CityState Ac17City() => City.Make(city =>
    {
        city.Population.EmploymentRate = 37.5;
        city.Commercial.Stock = 120;
        city.Industry.Revenue = 2900;
    });

    // ---- AC-17 ----

    [Fact]
    public void AC17_scripts_print_the_three_new_variables()
    {
        Script.Run(
                Script.Listing(
                    "import Population",
                    "import Commercial",
                    "import Industry",
                    "print(Population.employment_rate, Commercial.stock, Industry.revenue)"),
                City.Options(Ac17City()),
                "016 AC-17")
            .ShouldSucceedPrinting("37.5 120 2900");
    }

    [Theory]
    [InlineData("Population", "employment_rate", "Population.employment_rate = 5", 12)]
    [InlineData("Commercial", "stock", "Commercial.stock = 5", 12)]
    [InlineData("Industry", "revenue", "Industry.revenue = 5", 10)]
    public void AC17_assigning_a_new_variable_is_a_read_only_Runtime_error(string module, string member, string assignment, int column)
    {
        var city = Ac17City();
        var before = City.Snapshot(city);

        Script.Run(Script.Joined($"import {module}", assignment), City.Options(city), $"016 AC-17 {assignment}")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, column, messageContains: [member, "read-only"]);

        // As spec 006 AC-6: the city is unchanged.
        var problems = City.AfterwardsProblems(before, city);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void AC17_ReadText_shows_the_new_variables_as_print_does()
    {
        var city = Ac17City();

        Assert.Equal(
            ["37.5", "120", "2900"],
            [
                CityModules.ReadText(city, "Population", "employment_rate"),
                CityModules.ReadText(city, "Commercial", "stock"),
                CityModules.ReadText(city, "Industry", "revenue"),
            ]);
    }

    // ---- AC-18 ----

    [Theory]
    [InlineData("Population", "employment_rate")]
    [InlineData("Commercial", "stock")]
    [InlineData("Industry", "revenue")]
    public void AC18_All_lists_the_new_variable_last_in_its_module(string module, string variable)
    {
        var info = CityModules.All.Single(candidate => candidate.Name == module);

        // Spec 017 ("Changes to earlier specs"): in Commercial and Industry, stock and revenue are last before build_cost,
        // which is last. Population has no build_cost, so employment_rate stays last. Changed by spec 055 (AC-5): needs and
        // next_need_at follow it in Population. Changed by spec 059 (D1): and off_work. Changed by spec 061 (F1): and children.
        var variables = info.Variables.Where(name => name is not "build_cost" and not "needs" and not "next_need_at" and not "off_work" and not "children").ToArray();
        Assert.True(
            variables.Length > 0 && variables[^1] == variable,
            $"{module}.Variables: expected {variable} last (before build_cost where there is one), got [{string.Join(", ", info.Variables)}].");
        if (module != "Population")
        {
            Assert.True(
                info.Variables.Count >= 2 && info.Variables[^2] == variable && info.Variables[^1] == "build_cost",
                $"{module}.Variables: expected {variable} then build_cost last, got [{string.Join(", ", info.Variables)}].");
        }
    }

    /// <summary>Table D1 (new members) and table D2 (changed descriptions) of spec 016.</summary>
    public static TheoryData<string, string, string> D1AndD2() => new()
    {
        // D1
        { "Population", "employment_rate", "The percentage of adults working this month: those with a job, less those lying in a hospital room." }, // changed by spec 059 (D2); changed by spec 061 (F2): adults
        { "Commercial", "stock", "Goods of every kind in the shops." }, // restated by spec 050 (G4)
        { "Industry", "revenue", "The money industry made last month: its workers' output plus the goods sold to other cities." },
        // D2. Spec 035 F5 (AC-24) replaces the income and expenses texts.
        { "Economy", "income", "The money that came into the city last month, from taxes, utility sold and tourists." }, // restated by spec 048 (D5)
        // Restated by spec 040 (G6): expenses name the police.
        { "Economy", "expenses", "The money the city spent last month: building upkeep, services, utility bought by itself and marketing campaigns." }, // restated by spec 041 (G6): fire service; restated by spec 048 (D5)
        { "Economy", "maintenance_cost", "What the city pays every month to keep its buildings standing." },
        // Spec 023 R8 replaces the three demand texts.
        { "Commercial", "demand", "How much the city wants new shops, 0 to 100. High when shops cannot serve everyone or have no room for goods." },
        { "Commercial", "capacity", "How hard the shops work, as a percentage. It follows the utility supply and drops in an economic crisis." }, // restated by spec 044 (table C); restated by spec 052 (C5)
        { "Commercial", "revenue", "The money the shops made last month from what they sold." },
        { "Industry", "demand", "Demand for basic workshops, from 0 to 100." }, // restated by spec 050 (G4)
        { "Industry", "capacity", "How hard industry works, as a percentage. It follows the utility supply and drops in an economic crisis." }, // restated by spec 044 (table C); restated by spec 052 (C5)
        { "Industry", "production", "Goods of every kind made last month." }, // restated by spec 050 (G4)
        // Restated by spec 040 (G6): Health.capacity follows the essential supply (D-114).
        { "Health", "capacity", "How hard health care works, as a percentage. It follows the utility supply of essential buildings, served first." },
    };

    [Theory]
    [MemberData(nameof(D1AndD2))]
    public void AC18_Describe_gives_the_text_of_tables_D1_and_D2(string module, string member, string text)
    {
        Assert.Equal(text, CityModules.Describe(module, member));
    }

    [Fact]
    public void AC18_after_Population_dot_suggestions_offer_employment_rate()
        => Suggests("Attribute: count growth happiness employment_rate needs next_need_at off_work children", "import Population\nPopulation.|"); // changed by spec 055 (AC-18); changed by spec 059 (D1): off_work last; changed by spec 061 (F1): children last

    [Fact]
    public void AC18_after_Commercial_dot_suggestions_offer_stock()
        => Suggests("Attribute: demand capacity building_count jobs revenue stock build_cost; Method: expand contract stock_of sold", "import Commercial\nCommercial.|"); // restated by spec 050 (AC-1)

    [Fact]
    public void AC18_after_Industry_dot_suggestions_offer_revenue()
        => Suggests("Attribute: demand capacity building_count production jobs revenue build_cost; Method: expand contract buildings workers output exported tier_demand cost", "import Industry\nIndustry.|"); // restated by spec 050 (AC-1)

    [Theory]
    [InlineData("Population", "employment_rate")]
    [InlineData("Commercial", "stock")]
    [InlineData("Industry", "revenue")]
    public void AC18_the_suggestion_of_a_new_variable_carries_its_D1_description(string module, string variable)
    {
        var suggestion = Suggest($"import {module}\n{module}.|").SingleOrDefault(candidate => candidate.Name == variable);

        Assert.True(suggestion is not null, $"No suggestion named {variable} after {module}.");
        Assert.Equal(CityModules.Describe(module, variable), suggestion!.Description);
    }
}
