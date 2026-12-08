using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Tourism;

/// <summary>
/// Spec 048 "Tourists in the month step", "Crowding and happiness", the Step of "Campaigns" and the criteria added by the
/// review of tourists: AC-4 to AC-11 and AC-19 to AC-24, with the rules of section B (item V after L and before M3, M0,
/// utility, money, shops), on the public contract <see cref="CitySimulation"/>.
///
/// As the spec's preamble says: "Step" is one CitySimulation.Step with a scripted random source (here always the lower
/// limit: health demand 1 %, every patient needs 1 care point); Population.Growth is 0 and the houses hold everyone, so M1
/// changes nobody; when a criterion steps more than once, Growth is set back to 0 before each Step and, "in a criterion of
/// several Steps", Security.Crime is set to 0 before every Step (spec 055 is not built, so a city with nobody employed would
/// otherwise reach a crime above 50 and lose day visitors). "Supply 100" means Utilities.Ordered set to the month's
/// consumption before the Step (Utility.OrderConsumption, which counts attractions and hotels); leisure places and stops are
/// not in that helper, and a city with no plant buys what is missing by itself at its import price, 0 in a new CityState, so
/// its supply is 100 too (checked as a setup line). Money and percentages within 0.001.
/// </summary>
public class TourismMonthStepTests
{
    private const double Tolerance = 0.001;

    /// <summary>A scripted random source that always returns its lower limit, and counts its calls.</summary>
    /// <remarks>
    /// Every draw gets its lower limit, except Q3's earthquake chance (restated by spec 049, its note for the qa-agent: the
    /// one draw from 1 to 100 these cities ask, after the health draws, is answered 100, so no earthquake is forecast).
    /// </remarks>
    private sealed class LowestRandom : IRandomSource
    {
        public int Calls { get; private set; }

        public int Next(int minInclusive, int maxInclusive)
        {
            Calls++;
            // Changed by spec 057 (its note for the qa-agent): the chance fire draw of every emergency tick (1 to FireDrawMax,
            // 1,000,000) is answered with its upper limit, so no fire starts by chance and every expected value holds.
            return (minInclusive, maxInclusive) is (1, 100) or (1, 1_000_000) ? maxInclusive : minInclusive;
        }
    }

    /// <summary>The spec's standing conditions: Growth 0 and enough houses for the people.</summary>
    internal static CityState CityOf(int people = 0, int houses = 0, int attractions = 0, int hotels = 0, double budget = 0)
        => City.Make(city =>
        {
            city.Population.Count = people;
            city.Population.Growth = 0;
            city.Housing.BuildingCount = houses;
            city.Tourism.BuildingCount = attractions;
            city.Tourism.HotelCount = hotels;
            city.Economy.Budget = budget;
        });

    /// <summary>
    /// One Step at supply 100 (Utilities.Ordered = the month's consumption, or <paramref name="ordered"/> when given), Growth
    /// 0 first; with <paramref name="crimeZero"/>, Security.Crime 0 first too. The count must not change.
    /// </summary>
    internal static void Step(CityState city, double? ordered = null, bool crimeZero = false)
    {
        var people = city.Population.Count;
        city.Population.Growth = 0;
        if (crimeZero)
        {
            city.Security.Crime = 0;
        }

        if (ordered is double units)
        {
            city.Utilities.Ordered = units;
        }
        else
        {
            Utility.OrderConsumption(city);
        }

        new CitySimulation(new LowestRandom()).Step(city);
        Assert.True(city.Population.Count == people, $"Setup: the Step changed Population.Count from {people} to {city.Population.Count}; the criteria keep it.");
    }

    /// <summary>Runs lines of a script (with import Tourism and import Economy) on the city, each expected to print true.</summary>
    private static void Calls(CityState city, string label, params string[] calls)
        => TourismScript.Run(city, label, calls.Select(call => $"print({call})").ToArray())
            .ShouldSucceedPrinting(calls.Select(_ => "true").ToArray());

    /// <summary>Runs lines of a script with the given imports, each expected to print true.</summary>
    private static void Using(CityState city, string label, string[] imports, params string[] calls)
        => Script.Run(Script.Listing([.. imports.Select(module => $"import {module}"), .. calls.Select(call => $"print({call})")]), City.Options(city), $"048 {label}")
            .ShouldSucceedPrinting(calls.Select(_ => "true").ToArray());

    /// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
    private sealed class Expect(string when)
    {
        private readonly List<string> _problems = [];

        public Expect Number(string what, Func<double> actual, double expected)
        {
            double value;
            try
            {
                value = actual();
            }
            catch (Exception exception)
            {
                _problems.Add($"{what}: expected {expected}, got {exception.GetType().Name}.");
                return this;
            }

            if (!(Math.Abs(value - expected) <= Tolerance))
            {
                _problems.Add($"{what}: expected {expected} (within {Tolerance}), got {value}.");
            }

            return this;
        }

        public Expect Text(string what, string actual, string expected)
        {
            if (actual != expected)
            {
                _problems.Add($"{what}: expected \"{expected}\", got \"{actual}\".");
            }

            return this;
        }

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    private static string Reads(CityState city, string name) => TourismScript.Reads(city, name);

    /// <summary>The tourist counts of one city after a Step, in one line, read through the contract.</summary>
    private static string Counts(CityState city)
    {
        var t = city.Tourism;
        return $"organic {t.OrganicTourists} paid {t.PaidTourists} attraction {t.AttractionTourists} potential {t.PotentialTourists} beds {t.Beds} tourists {t.Tourists}";
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_two_attractions_and_two_hotels_use_14_units_of_utility_and_cost_100_a_month()
    {
        var city = CityOf(attractions: 2, hotels: 2);

        Step(city, ordered: 14);

        new Expect("2 attractions, 2 hotels, 0 people, no other building, Utilities.Ordered 14, after the Step")
            .Number("Utilities.Consumption (2 x 4 + 2 x 3)", () => city.Utilities.Consumption, 14)
            .Number("Utilities.Supply", () => city.Utilities.Supply, 100)
            .Number("Economy.MaintenanceCost (2 x 30 + 2 x 20)", () => city.Economy.MaintenanceCost, 100)
            .Text("ReadText(\"Utilities\", \"consumption\")", TourismScript.Safe(() => CityModules.ReadText(city, "Utilities", "consumption")), "14")
            .Text("ReadText(\"Economy\", \"maintenance_cost\")", TourismScript.Safe(() => CityModules.ReadText(city, "Economy", "maintenance_cost")), "100")
            .Check();
    }

    /// <summary>B4, B5: the tourism buildings' terms add to what the other buildings use and cost.</summary>
    [Fact]
    public void AC4_B4_B5_attractions_and_hotels_add_to_the_other_buildings_consumption_and_upkeep()
    {
        var city = CityOf(houses: 20, attractions: 3, hotels: 1);
        city.Environment.BuildingCount = 1;

        Step(city);

        new Expect("20 houses, 1 cleaning station, 3 attractions, 1 hotel, 0 people, after the Step")
            .Number("Utilities.Consumption (20 + 6 + 3 x 4 + 3)", () => city.Utilities.Consumption, 41)
            .Number("Economy.MaintenanceCost (20 x 5 + 40 + 3 x 30 + 20)", () => city.Economy.MaintenanceCost, 250)
            .Check();
    }

    // ---- AC-5 (the Step) ----

    [Fact]
    public void AC5_after_a_Step_campaign_spending_is_600_and_expenses_are_600_higher_than_with_no_campaign()
    {
        var withCampaign = CityOf(people: 100, houses: 20, budget: 1000);
        var without = CityOf(people: 100, houses: 20, budget: 1000);
        Calls(withCampaign, "AC-5 campaign", "Tourism.start_campaign(600)");

        Step(withCampaign);
        Step(without);

        new Expect("100 people, 20 houses, budget 1000, one city with start_campaign(600) before the Step and one without, after the Step")
            .Number("Tourism.CampaignSpending", () => withCampaign.Tourism.CampaignSpending, 600)
            .Number("Economy.Expenses (with) - Economy.Expenses (without)", () => withCampaign.Economy.Expenses - without.Economy.Expenses, 600)
            .Number("Economy.Budget (with) - Economy.Budget (without) (no hotel: the campaign's tourists do not come)", () => withCampaign.Economy.Budget - without.Economy.Budget, -600)
            .Number("Tourism.PendingCampaignCost (no longer waiting)", () => withCampaign.Tourism.PendingCampaignCost, 0)
            .Number("the city with no campaign: Tourism.CampaignSpending", () => without.Tourism.CampaignSpending, 0)
            .Text("ReadText campaign_spending", Reads(withCampaign, "campaign_spending"), "600")
            .Check();
    }

    /// <summary>A5: "the budget may then go below 0": the whole value is charged even when the budget has gone down since.</summary>
    [Fact]
    public void AC5_A5_the_whole_value_is_charged_and_the_budget_may_go_below_0()
    {
        var city = CityOf(budget: 600);
        Calls(city, "A5 below 0", "Tourism.start_campaign(600)");
        city.Economy.Budget = 100;

        Step(city);

        new Expect("0 people, start_campaign(600) with budget 600, then the host sets the budget to 100, after the Step")
            .Number("Tourism.CampaignSpending", () => city.Tourism.CampaignSpending, 600)
            .Number("Economy.Expenses", () => city.Economy.Expenses, 600)
            .Number("Economy.Budget (100 - 600)", () => city.Economy.Budget, -500)
            .Check();
    }

    /// <summary>B1 step 2: campaign_spending is only what was started since the last Step; the next Step charges nothing more.</summary>
    [Fact]
    public void AC5_B1_a_campaign_is_charged_at_one_Step_only()
    {
        var city = CityOf(budget: 1000);
        Calls(city, "B1 charged once", "Tourism.start_campaign(600)");

        Step(city, crimeZero: true);
        var afterFirst = city.Economy.Budget;
        Step(city, crimeZero: true);

        new Expect("0 people, start_campaign(600) before the first Step, after a second Step")
            .Number("Tourism.CampaignSpending", () => city.Tourism.CampaignSpending, 0)
            .Number("Economy.Expenses", () => city.Economy.Expenses, 0)
            .Number("Economy.Budget (unchanged by the second Step)", () => city.Economy.Budget, afterFirst)
            .Number("Tourism.CampaignCount (still running)", () => city.Tourism.CampaignCount, 1)
            .Check();
    }

    /// <summary>A5: a campaign started after a Step waits for the next one: budget 1000 again allows 600 then.</summary>
    [Fact]
    public void AC5_A5_after_a_Step_the_waiting_values_start_again_from_0()
    {
        var city = CityOf(budget: 2000);
        Calls(city, "A5 first", "Tourism.start_campaign(600)");
        Step(city);
        Assert.True(Math.Abs(city.Economy.Budget - 1400) <= Tolerance, $"Setup: the budget after the Step is {city.Economy.Budget}, not 1400.");

        TourismScript.Run(city, "A5 second", "print(Tourism.start_campaign(1000), Tourism.start_campaign(500))").ShouldSucceedPrinting("true false");

        Assert.Equal(1000, city.Tourism.PendingCampaignCost, 9);
        Assert.Equal(2, city.Tourism.CampaignCount);
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_a_campaign_of_600_brings_10_8_6_5_3_1_then_ends()
    {
        var city = CityOf(people: 100, houses: 20, hotels: 2, budget: 10000);
        Calls(city, "AC-6", "Tourism.start_campaign(600)");

        var paid = new List<int>();
        var tourists = new List<int>();
        var counts = new List<int>();
        for (var step = 1; step <= 7; step++)
        {
            Step(city, crimeZero: true);
            paid.Add(city.Tourism.PaidTourists);
            tourists.Add(city.Tourism.Tourists);
            counts.Add(TryCount(city));
        }

        new Expect("100 people, 20 houses, 2 hotels, budget 10000, start_campaign(600) before the first Step, crime 0 before each, after Steps 1 to 7")
            .Text("paid_tourists", string.Join(" ", paid), "10 8 6 5 3 1 0")
            .Text("tourists", string.Join(" ", tourists), "15 13 11 10 8 6 5")
            .Text("campaign_count after each Step", string.Join(" ", counts), "1 1 1 1 1 0 0")
            .Text("ReadText paid_tourists after Step 7", Reads(city, "paid_tourists"), "0")
            .Text("ReadText tourists after Step 7", Reads(city, "tourists"), "5")
            .Check();
    }

    /// <summary>A3, B1 step 2: months left are counted before they drop, and a campaign ends when none is left.</summary>
    [Fact]
    public void AC6_B1_each_Step_takes_one_month_off_and_a_campaign_with_none_left_ends()
    {
        var city = CityOf(budget: 10000);
        Calls(city, "B1 months", "Tourism.start_campaign(600)");

        var left = new List<string>();
        for (var step = 1; step <= 6; step++)
        {
            Step(city, crimeZero: true);
            left.Add(city.Tourism.Campaigns.Count == 0 ? "ended" : $"{city.Tourism.Campaigns[0].MonthsLeft}");
        }

        Assert.Equal("5 4 3 2 1 ended", string.Join(" ", left));
        Assert.Equal(10, city.Tourism.Campaigns.Count == 0 ? 10 : city.Tourism.Campaigns[0].TouristsPerMonth);
    }

    /// <summary>A3: the fading rule on another value: 900 (15 a month) brings 15, 12, 10, 7, 5, 2.</summary>
    [Fact]
    public void AC6_A3_a_campaign_of_900_brings_15_12_10_7_5_2()
    {
        var city = CityOf(hotels: 1, budget: 10000);
        Calls(city, "A3 900", "Tourism.start_campaign(900)");

        var paid = new List<int>();
        for (var step = 1; step <= 7; step++)
        {
            Step(city, crimeZero: true);
            paid.Add(city.Tourism.PaidTourists);
        }

        Assert.Equal("15 12 10 7 5 2 0", string.Join(" ", paid));
    }

    /// <summary>A3: a campaign started later runs its own six months, beside one already fading.</summary>
    [Fact]
    public void AC6_A3_a_campaign_started_later_fades_on_its_own()
    {
        var city = CityOf(hotels: 2, budget: 10000);
        Calls(city, "A3 first", "Tourism.start_campaign(600)");
        Step(city, crimeZero: true);
        Step(city, crimeZero: true);
        Calls(city, "A3 second", "Tourism.start_campaign(600)");

        var paid = new List<int>();
        for (var step = 3; step <= 8; step++)
        {
            Step(city, crimeZero: true);
            paid.Add(city.Tourism.PaidTourists);
        }

        // The first: 6, 5, 3, 1 at Steps 3 to 6; the second: 10, 8, 6, 5, 3, 1 at Steps 3 to 8.
        Assert.Equal("16 13 9 6 3 1", string.Join(" ", paid));
    }

    private static int TryCount(CityState city)
    {
        try
        {
            return city.Tourism.CampaignCount;
        }
        catch (NotImplementedException)
        {
            return -1;
        }
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_two_campaigns_of_600_and_300_add_up_to_15_paid_tourists()
    {
        var city = CityOf(people: 100, houses: 20, hotels: 2, budget: 10000);
        Calls(city, "AC-7 stacking", "Tourism.start_campaign(600)", "Tourism.start_campaign(300)");
        Assert.Equal("2", TourismScript.Safe(() => city.Tourism.CampaignCount));

        Step(city);

        new Expect("The city of AC-6, start_campaign(600) and start_campaign(300) before the Step")
            .Number("Tourism.PaidTourists", () => city.Tourism.PaidTourists, 15)
            .Number("Tourism.CampaignSpending", () => city.Tourism.CampaignSpending, 900)
            .Number("Tourism.CampaignCount", () => city.Tourism.CampaignCount, 2)
            .Check();
    }

    [Theory]
    [InlineData("650", 10, 650)]
    [InlineData("30", 0, 30)]
    public void AC7_rounding_650_brings_10_and_30_brings_none_but_is_charged(string value, int paid, double spending)
    {
        var city = CityOf(people: 100, houses: 20, hotels: 2, budget: 10000);
        Calls(city, $"AC-7 {value}", $"Tourism.start_campaign({value})");

        Step(city);

        new Expect($"The city of AC-6, start_campaign({value}) alone before the Step")
            .Number("Tourism.PaidTourists", () => city.Tourism.PaidTourists, paid)
            .Number("Tourism.Tourists (5 day visitors + the paid ones)", () => city.Tourism.Tourists, 5 + paid)
            .Number("Tourism.CampaignSpending", () => city.Tourism.CampaignSpending, spending)
            .Number("Tourism.CampaignCount (it still runs)", () => city.Tourism.CampaignCount, 1)
            .Check();
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_with_no_hotel_only_the_day_visitors_come()
    {
        var city = CityOf(people: 100, houses: 20, attractions: 1, budget: 5000);
        Calls(city, "AC-8", "Tourism.start_campaign(600)");

        Step(city);

        new Expect("100 people, 20 houses, 1 attraction, no hotel, budget 5000, start_campaign(600), after the Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 100)
            .Number("Tourism.OrganicTourists", () => city.Tourism.OrganicTourists, 5)
            .Number("Tourism.PaidTourists", () => city.Tourism.PaidTourists, 10)
            .Number("Tourism.AttractionTourists", () => city.Tourism.AttractionTourists, 15)
            .Number("Tourism.PotentialTourists", () => city.Tourism.PotentialTourists, 30)
            .Number("Tourism.Beds", () => city.Tourism.Beds, 0)
            .Number("Tourism.Tourists", () => city.Tourism.Tourists, 5)
            .Number("Tourism.Revenue", () => city.Tourism.Revenue, 100)
            .Number("Tourism.Crowding", () => city.Tourism.Crowding, 5)
            .Number("Tourism.HappinessPenalty", () => city.Tourism.HappinessPenalty, 0)
            .Text("ReadText organic_tourists", Reads(city, "organic_tourists"), "5")
            .Text("ReadText paid_tourists", Reads(city, "paid_tourists"), "10")
            .Text("ReadText attraction_tourists", Reads(city, "attraction_tourists"), "15")
            .Text("ReadText potential_tourists", Reads(city, "potential_tourists"), "30")
            .Text("ReadText beds", Reads(city, "beds"), "0")
            .Text("ReadText tourists", Reads(city, "tourists"), "5")
            .Text("ReadText revenue", Reads(city, "revenue"), "100")
            .Text("ReadText crowding", Reads(city, "crowding"), "5")
            .Text("ReadText happiness_penalty", Reads(city, "happiness_penalty"), "0")
            .Check();
    }

    // ---- AC-9 ----

    [Theory]
    [InlineData(100, 20, 5, 5, 5, 100, 5)]
    [InlineData(400, 80, 20, 20, 20, 400, 5)]
    [InlineData(1000, 200, 50, 50, 50, 1000, 5)]
    public void AC9_organic_traffic_is_5_percent_of_the_people_and_not_capped_by_the_beds(
        int people, int houses, int organic, int potential, int tourists, double revenue, double crowding)
    {
        var city = CityOf(people: people, houses: houses, hotels: 1);

        Step(city);

        new Expect($"{people} people, {houses} houses, 1 hotel, supply 100, after the Step")
            .Number("Tourism.OrganicTourists", () => city.Tourism.OrganicTourists, organic)
            .Number("Tourism.Beds", () => city.Tourism.Beds, 20)
            .Number("Tourism.PotentialTourists", () => city.Tourism.PotentialTourists, potential)
            .Number("Tourism.Tourists", () => city.Tourism.Tourists, tourists)
            .Number("Tourism.Revenue", () => city.Tourism.Revenue, revenue)
            .Number("Tourism.Crowding", () => city.Tourism.Crowding, crowding)
            .Number("Tourism.HappinessPenalty", () => city.Tourism.HappinessPenalty, 0)
            .Check();
    }

    [Fact]
    public void AC9_B5_the_tourism_revenue_is_added_to_income_untaxed_and_the_budget_grows_by_the_profit()
    {
        var city = CityOf(people: 100, houses: 20, hotels: 1, budget: 1000);
        city.Economy.HousingTaxRate = 10;
        city.Economy.CommercialTaxRate = 10;
        city.Economy.IndustryTaxRate = 10;

        Step(city);

        new Expect("100 people, 20 houses, 1 hotel, tax rates 10, budget 1000, after the Step")
            .Number("Tourism.Revenue (setup)", () => city.Tourism.Revenue, 100)
            .Number("Utilities.ExportRevenue (setup: no utility exported)", () => city.Utilities.ExportRevenue, 0)
            .Number("Economy.Income - Economy.TaxRevenue (the revenue, untaxed)", () => city.Economy.Income - city.Economy.TaxRevenue, 100)
            .Number("Economy.Budget - 1000 (the profit)", () => city.Economy.Budget - 1000, city.Economy.Profit)
            .Number("Economy.Expenses (20 x 5 + 20)", () => city.Economy.Expenses, 120)
            .Number("Economy.Budget (1000 + 100 - 120)", () => city.Economy.Budget, 980)
            .Check();
    }

    /// <summary>The note for the qa-agent: "Cities with fewer than 20 people are unchanged": 19 people bring no day visitor.</summary>
    [Theory]
    [InlineData(19, 0)]
    [InlineData(20, 1)]
    [InlineData(39, 1)]
    [InlineData(40, 2)]
    [InlineData(0, 0)]
    public void AC9_A3_organic_tourists_are_floor_of_5_percent_of_the_count(int people, int organic)
    {
        var city = CityOf(people: people, houses: 200);

        Step(city);

        Assert.Equal($"organic {organic} tourists {organic} revenue {organic * 20}", $"organic {city.Tourism.OrganicTourists} tourists {city.Tourism.Tourists} revenue {city.Tourism.Revenue}");
    }

    /// <summary>B1 step 1: organic tourists come from this month's count, after M1: newcomers already draw them.</summary>
    [Fact]
    public void AC9_B1_organic_tourists_count_the_people_after_M1()
    {
        var city = CityOf(people: 300, houses: 100);
        city.Population.Growth = 100;
        Utility.OrderConsumption(city);

        new CitySimulation(new LowestRandom()).Step(city);

        new Expect("300 people, Growth 100, 100 houses, after the Step")
            .Number("Population.Count (setup: M1 moves the 100 in)", () => city.Population.Count, 400)
            .Number("Tourism.OrganicTourists (400 x 0.05)", () => city.Tourism.OrganicTourists, 20)
            .Number("Tourism.Crowding (100 x 20 / 400)", () => city.Tourism.Crowding, 5)
            .Check();
    }

    /// <summary>A2: tourists are not inhabitants: the count, the houses and the jobs are those of the same city with no tourist.</summary>
    [Fact]
    public void AC9_A2_tourists_are_not_counted_in_the_population_and_do_not_work()
    {
        var with = CityOf(people: 100, houses: 20, attractions: 3, hotels: 3);
        var without = CityOf(people: 100, houses: 20);
        with.Commercial.BuildingCount = without.Commercial.BuildingCount = 2;

        Step(with);
        Step(without);

        new Expect("100 people, 20 houses, 2 shops, one city with 3 attractions and 3 hotels (50 tourists), one without, after the Step")
            .Number("Tourism.Tourists (setup)", () => with.Tourism.Tourists, 50)
            .Number("Population.Count", () => with.Population.Count, without.Population.Count)
            .Number("Housing.Capacity", () => with.Housing.Capacity, without.Housing.Capacity)
            .Number("Housing.Availability", () => with.Housing.Availability, without.Housing.Availability)
            .Number("Commercial.Jobs", () => with.Commercial.Jobs, without.Commercial.Jobs)
            .Number("Population.EmploymentRate", () => with.Population.EmploymentRate, without.Population.EmploymentRate)
            .Number("Health.Queue", () => with.Health.Queue.Count, without.Health.Queue.Count)
            .Check();
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_at_supply_100_attractions_and_hotels_work_in_full()
    {
        var city = CityOf(attractions: 2, hotels: 2);

        Step(city, ordered: 14);

        new Expect("0 people, 0 houses, 2 attractions, 2 hotels, Utilities.Ordered 14, after the Step")
            .Number("Tourism.Capacity", () => city.Tourism.Capacity, 100)
            .Number("Tourism.AttractionTourists", () => city.Tourism.AttractionTourists, 30)
            .Number("Tourism.Beds", () => city.Tourism.Beds, 40)
            .Number("Tourism.Tourists", () => city.Tourism.Tourists, 30)
            .Number("Tourism.Revenue", () => city.Tourism.Revenue, 600)
            .Number("Tourism.Crowding (no people)", () => city.Tourism.Crowding, 0)
            .Number("Tourism.HappinessPenalty", () => city.Tourism.HappinessPenalty, 0)
            .Text("ReadText capacity", Reads(city, "capacity"), "100")
            .Text("ReadText crowding", Reads(city, "crowding"), "0")
            .Check();
    }

    [Fact]
    public void AC10_B3_at_supply_50_attractions_and_hotels_work_at_half()
    {
        var city = CityOf(attractions: 2, hotels: 2);
        city.Utilities.SelfSupplied = true;

        Step(city, ordered: 7);

        new Expect("0 people, 0 houses, 2 attractions, 2 hotels, self-supplied, Utilities.Ordered 7, after the Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 50)
            .Number("Tourism.Capacity", () => city.Tourism.Capacity, 50)
            .Number("Tourism.AttractionTourists", () => city.Tourism.AttractionTourists, 15)
            .Number("Tourism.Beds", () => city.Tourism.Beds, 20)
            .Number("Tourism.Tourists", () => city.Tourism.Tourists, 15)
            .Number("Tourism.Revenue", () => city.Tourism.Revenue, 300)
            .Text("ReadText capacity", Reads(city, "capacity"), "50")
            .Check();
    }

    /// <summary>A3: attraction_tourists and beds are floored: 1 attraction and 1 hotel at supply 30 give floor(4.5) and floor(6).</summary>
    [Fact]
    public void AC10_A3_attraction_tourists_and_beds_are_floored()
    {
        var city = CityOf(attractions: 1, hotels: 1);
        city.Utilities.SelfSupplied = true;

        Step(city, ordered: 2.1);

        new Expect("0 people, 1 attraction, 1 hotel, self-supplied, Utilities.Ordered 2.1 of 7 (supply 30), after the Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 30)
            .Number("Tourism.AttractionTourists (floor(15 x 0.3))", () => city.Tourism.AttractionTourists, 4)
            .Number("Tourism.Beds (floor(20 x 0.3))", () => city.Tourism.Beds, 6)
            .Number("Tourism.Tourists", () => city.Tourism.Tourists, 4)
            .Check();
    }

    /// <summary>B3, A6: with no supply at all, attractions and hotels bring nothing; day visitors still come.</summary>
    [Fact]
    public void AC10_B3_with_supply_0_only_day_visitors_come()
    {
        var city = CityOf(people: 100, houses: 20, attractions: 2, hotels: 2);
        city.Utilities.SelfSupplied = true;

        Step(city, ordered: 0);

        new Expect("100 people, 20 houses, 2 attractions, 2 hotels, self-supplied, nothing ordered, after the Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 0)
            .Number("Tourism.Capacity", () => city.Tourism.Capacity, 0)
            .Number("Tourism.AttractionTourists", () => city.Tourism.AttractionTourists, 0)
            .Number("Tourism.Beds", () => city.Tourism.Beds, 0)
            .Number("Tourism.OrganicTourists", () => city.Tourism.OrganicTourists, 5)
            .Number("Tourism.Tourists", () => city.Tourism.Tourists, 5)
            .Check();
    }

    // ---- AC-11 ----

    public static TheoryData<string, int, int, int, double, double> AC11Cities() => new()
    {
        // label, attractions, campaign value (0: none), tourists, crowding, happiness penalty
        { "a", 1, 0, 20, 20, 0 },
        { "b", 1, 300, 25, 25, 0 },
        { "c", 2, 0, 35, 35, 5 },
        { "d", 3, 0, 50, 50, 10 },
    };

    [Theory]
    [MemberData(nameof(AC11Cities))]
    public void AC11_crowding_above_25_percent_costs_half_a_point_a_point_capped_at_10(string label, int attractions, int campaign, int tourists, double crowding, double penalty)
    {
        var city = Ac11City(attractions, campaign);

        new Expect($"AC-11 ({label}): 100 people, 20 houses, 3 hotels, {attractions} attraction(s){(campaign > 0 ? $", start_campaign({campaign})" : "")}, after one Step")
            .Number("Tourism.Beds (setup)", () => city.Tourism.Beds, 60)
            .Number("Tourism.Tourists", () => city.Tourism.Tourists, tourists)
            .Number("Tourism.Crowding", () => city.Tourism.Crowding, crowding)
            .Number("Tourism.HappinessPenalty", () => city.Tourism.HappinessPenalty, penalty)
            .Text("ReadText happiness_penalty", Reads(city, "happiness_penalty"), $"{penalty}")
            .Check();
    }

    /// <summary>
    /// Changed by spec 055 (B1, B3): the penalty comes off the target, 5 and 10 points below city (a)'s, and the three cities
    /// start from the same happiness, so after one Step they are half of that apart: 2.5 and 5 points.
    /// </summary>
    [Fact]
    public void AC11_B2_the_penalty_comes_off_the_target_5_and_10_points_below_city_a_changed_by_055()
    {
        var a = Ac11City(1, 0);
        var c = Ac11City(2, 0);
        var d = Ac11City(3, 0);
        Assert.True(a.Population.Happiness >= 10, $"Setup: city (a)'s happiness is {a.Population.Happiness}, below 10.");

        new Expect("AC-11 after one Step, the same scripted draws")
            .Number("Population.Happiness (c) - (a)", () => c.Population.Happiness - a.Population.Happiness, -2.5)
            .Number("Population.Happiness (d) - (a)", () => d.Population.Happiness - a.Population.Happiness, -5)
            .Check();
    }

    /// <summary>B2: "a city with no tourists loses nothing": crowding under the threshold leaves happiness as with no tourism at all.</summary>
    [Fact]
    public void AC11_B2_crowding_up_to_the_threshold_costs_no_happiness()
    {
        var b = Ac11City(1, 300);
        var none = CityOf(people: 100, houses: 20, budget: 10000);
        none.Security.Crime = 100; // halves the day visitors to 2, still no penalty
        var plain = CityOf(people: 100, houses: 20, budget: 10000);
        Step(none);
        Step(plain);

        new Expect("100 people, 20 houses: city (b) at crowding 25, one with 2 day visitors, one with 5, after one Step")
            .Number("Tourism.Crowding (b) (setup)", () => b.Tourism.Crowding, 25)
            .Number("Population.Happiness (b) - the city with 5 day visitors", () => b.Population.Happiness - plain.Population.Happiness, 0)
            .Number("Tourism.HappinessPenalty with 2 day visitors", () => none.Tourism.HappinessPenalty, 0)
            .Check();
    }

    /// <summary>A3: crowding is a percentage with a fraction: 26 tourists for 80 people are 32.5 %, a penalty of 3.75.</summary>
    [Fact]
    public void AC11_A3_crowding_and_the_penalty_keep_their_fractions()
    {
        var city = CityOf(people: 80, houses: 16, hotels: 2, budget: 10000);
        Calls(city, "A3 fractions", "Tourism.start_campaign(1320)");

        Step(city);

        new Expect("80 people, 16 houses, 2 hotels, start_campaign(1320) (22 a month), after the Step")
            .Number("Tourism.Tourists (4 + 22)", () => city.Tourism.Tourists, 26)
            .Number("Tourism.Crowding (100 x 26 / 80)", () => city.Tourism.Crowding, 32.5)
            .Number("Tourism.HappinessPenalty ((32.5 - 25) x 0.5)", () => city.Tourism.HappinessPenalty, 3.75)
            .Check();
    }

    private static CityState Ac11City(int attractions, int campaign)
    {
        var city = CityOf(people: 100, houses: 20, attractions: attractions, hotels: 3, budget: 10000);
        if (campaign > 0)
        {
            Calls(city, $"AC-11 start_campaign({campaign})", $"Tourism.start_campaign({campaign})");
        }

        Step(city);
        return city;
    }

    // ---- AC-19 ----

    [Fact]
    public void AC19_the_bed_cap_holds_only_overnight_tourists()
    {
        var city = CityOf(people: 100, houses: 20, attractions: 2, hotels: 1);

        Step(city, ordered: 31);

        new Expect("100 people, 20 houses, 2 attractions, 1 hotel, Utilities.Ordered 31, after the Step")
            .Number("Utilities.Consumption (setup: 20 + 8 + 3)", () => city.Utilities.Consumption, 31)
            .Text("the counts", Counts(city), "organic 5 paid 0 attraction 30 potential 35 beds 20 tourists 25")
            .Number("Tourism.Revenue", () => city.Tourism.Revenue, 500)
            .Number("Tourism.Crowding", () => city.Tourism.Crowding, 25)
            .Number("Tourism.HappinessPenalty", () => city.Tourism.HappinessPenalty, 0)
            .Check();
    }

    /// <summary>B1 step 4: the paid tourists share the beds with the attraction tourists.</summary>
    [Fact]
    public void AC19_B1_paid_and_attraction_tourists_share_the_beds()
    {
        var city = CityOf(attractions: 1, hotels: 1, budget: 10000);
        Calls(city, "B1 share", "Tourism.start_campaign(600)");

        Step(city);

        Assert.Equal("organic 0 paid 10 attraction 15 potential 25 beds 20 tourists 20", Counts(city));
    }

    // ---- AC-20 ----

    /// <summary>The houses of AC-20 are the first 20 cells of the fill order; a park on (1, 2), the 21st, reaches all of them.</summary>
    private static CityState Ac20City(bool fullLeisure = false, bool halfLeisure = false, bool fullTransit = false)
    {
        var city = CityOf(people: 100, houses: 20, budget: 10000);
        if (fullLeisure)
        {
            Using(city, "AC-20 park", ["Leisure"], "Leisure.build(LeisureType.PARK, 1, 2)");
        }

        if (halfLeisure)
        {
            // A park on (4, -3) reaches 10 of the 20 houses.
            Using(city, "AC-20 half park", ["Leisure"], "Leisure.build(LeisureType.PARK, 4, -3)");
        }

        if (fullTransit)
        {
            // A bus stop on corner (0, 0) reaches all 20 houses; the line needs a second stop to serve.
            Using(city, "AC-20 bus line", ["Transport"], "Transport.create_line(\"A\", TransportMode.BUS)", "Transport.add_stop(\"A\", 0, 0)", "Transport.add_stop(\"A\", 1, 1)");
        }

        return city;
    }

    [Theory]
    [InlineData(true, false, false, 100, 0, 7)]
    [InlineData(false, false, true, 0, 100, 6)]
    [InlineData(true, false, true, 100, 100, 8)]
    [InlineData(false, true, false, 50, 0, 6)]
    [InlineData(false, false, false, 0, 0, 5)]
    public void AC20_leisure_and_transit_coverage_draw_more_day_visitors(bool fullLeisure, bool halfLeisure, bool fullTransit, double leisure, double transit, int organic)
    {
        var city = Ac20City(fullLeisure, halfLeisure, fullTransit);

        Step(city);

        new Expect($"100 people, 20 houses, leisure coverage {leisure}, transit coverage {transit}, after the Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 100)
            .Number("Leisure.Coverage (setup, at L)", () => city.Leisure.Coverage, leisure)
            .Number("Transport.Coverage (setup, at R)", () => city.Transport.Coverage, transit)
            .Number("Tourism.OrganicTourists", () => city.Tourism.OrganicTourists, organic)
            .Number("Tourism.Tourists (no hotel: the day visitors alone)", () => city.Tourism.Tourists, organic)
            .Check();
    }

    /// <summary>B1 step 1: "this month's leisure and transit coverage": a park built before the Step counts at once.</summary>
    [Fact]
    public void AC20_B1_the_coverage_of_this_month_counts_not_last_months()
    {
        var city = Ac20City();
        Step(city);
        Assert.Equal(5, city.Tourism.OrganicTourists);
        Using(city, "B1 park after a Step", ["Leisure"], "Leisure.build(LeisureType.PARK, 1, 2)");

        Step(city, crimeZero: true);

        Assert.Equal(7, city.Tourism.OrganicTourists);
    }

    // ---- AC-21 ----

    [Theory]
    [InlineData(100, 2)]
    [InlineData(70, 4)]
    [InlineData(50, 5)]
    [InlineData(51, 4)]
    [InlineData(0, 5)]
    public void AC21_crime_above_50_keeps_day_visitors_away_up_to_half(double crime, int organic)
    {
        var city = Ac20City();
        city.Security.Crime = crime;

        Step(city);

        new Expect($"The city of AC-20 with no coverage and Security.Crime {crime} set by the host before the Step")
            .Number("Tourism.OrganicTourists", () => city.Tourism.OrganicTourists, organic)
            .Check();
    }

    /// <summary>A3: the crime cut and the coverage bonuses together: full leisure and transit with crime 100 give floor(8.75 / 2) = 4.</summary>
    [Fact]
    public void AC21_A3_the_crime_cut_applies_to_the_boosted_count()
    {
        var city = Ac20City(fullLeisure: true, fullTransit: true);
        city.Security.Crime = 100;

        Step(city);

        Assert.Equal(4, city.Tourism.OrganicTourists);
    }

    /// <summary>B1 step 1: "the last month step's crime": the index the host set, not the one this Step works out at S.</summary>
    [Fact]
    public void AC21_B1_the_crime_read_is_the_one_before_the_Step()
    {
        var city = Ac20City();
        city.Security.Crime = 100;

        Step(city);

        Assert.True(city.Security.Crime < 100, $"Setup: the Step left Security.Crime at {city.Security.Crime}; it eases toward a lower target.");
        Assert.Equal(2, city.Tourism.OrganicTourists);
    }

    // ---- AC-22 ----

    private static CityState ShopCity(int people, int houses, int stock, int attractions = 1, int hotels = 1)
    {
        var city = CityOf(people: people, houses: houses, attractions: attractions, hotels: hotels);
        city.Commercial.BuildingCount = 1;
        city.Commercial.Jobs = 10;
        city.Commercial.Stock = stock;
        return city;
    }

    [Theory]
    [InlineData(100, 60, 40, 9000)]
    [InlineData(55, 55, 0, 8250)]
    public void AC22_tourists_buy_after_the_residents_from_what_is_left(int stock, int sold, int stockAfter, double revenue)
    {
        var city = ShopCity(people: 100, houses: 20, stock: stock);

        Step(city);

        new Expect($"100 people, 20 houses, 1 shop with 10 workers and stock {stock}, 1 attraction, 1 hotel, supply 100, after the Step")
            .Number("Tourism.Tourists (setup)", () => city.Tourism.Tourists, 20)
            .Number("Commercial.Jobs (setup)", () => city.Commercial.Jobs, 10)
            .Number($"items sold, Commercial.Stock before - after ({sold}: 50 to residents, {sold - 50} to tourists)", () => stock - city.Commercial.Stock, sold)
            .Number("Commercial.Stock", () => city.Commercial.Stock, stockAfter)
            .Number("Commercial.Revenue", () => city.Commercial.Revenue, revenue)
            .Check();
    }

    /// <summary>B6: "Their purchases ... are taxed like any sale; Tourism.revenue is on top."</summary>
    [Fact]
    public void AC22_B6_the_tourists_purchases_are_taxed_and_the_tourism_revenue_is_on_top()
    {
        var city = ShopCity(people: 100, houses: 20, stock: 100);
        city.Economy.CommercialTaxRate = 10;

        Step(city);

        new Expect("The city of AC-22 with commercial tax 10 %, after the Step")
            .Number("Economy.TaxRevenue (10 % of 9000; nobody else pays)", () => city.Economy.TaxRevenue, 900)
            .Number("Economy.Income (900 + 20 tourists x 20)", () => city.Economy.Income, 1300)
            .Check();
    }

    /// <summary>B6: "tourist wanted = floor(tourists x ItemsBoughtPerPerson)": 25 tourists want 12.</summary>
    [Fact]
    public void AC22_B6_tourists_want_floor_of_half_an_item_each()
    {
        var city = ShopCity(people: 100, houses: 20, stock: 200, attractions: 2, hotels: 1);

        Step(city);

        new Expect("The city of AC-22 with 2 attractions (25 tourists) and stock 200, after the Step")
            .Number("Tourism.Tourists (setup)", () => city.Tourism.Tourists, 25)
            .Number("items sold (50 + floor(12.5))", () => 200 - city.Commercial.Stock, 62)
            .Number("Commercial.Revenue", () => city.Commercial.Revenue, 9300)
            .Check();
    }

    /// <summary>
    /// AC-22's tiered part, left untested until spec 050 existed: "With spec 050 built and stocks of 100 per tier: sold 60, 12
    /// and 6 for B, I and H, Commercial.revenue 16200." Spec 050 D4 (note of D-123): after the three resident tiers have
    /// bought (50, 10, 5), the 20 tourists buy floor(20 x 0.5) = 10, floor(20 x 0.1) = 2 and floor(20 x 0.05) = 1, basic
    /// first, from the stock and the selling limit left (100 - 65); their sales count in sold(tier) and Commercial.revenue.
    /// </summary>
    [Fact]
    public void AC22_with_spec_050_tourists_buy_each_tier_after_the_residents_60_12_6_and_revenue_16200()
    {
        var city = ShopCity(people: 100, houses: 20, stock: 100);
        city.Commercial.IntermediateStock = 100;
        city.Commercial.HighTechStock = 100;

        Step(city);

        new Expect("AC-22 with stocks of 100 per tier set by the host, after the Step")
            .Number("Tourism.Tourists (setup)", () => city.Tourism.Tourists, 20)
            .Number("Commercial.SoldBasic (50 to residents, 10 to tourists)", () => city.Commercial.SoldBasic, 60)
            .Number("Commercial.SoldIntermediate (10 and 2)", () => city.Commercial.SoldIntermediate, 12)
            .Number("Commercial.SoldHighTech (5 and 1)", () => city.Commercial.SoldHighTech, 6)
            .Number("Commercial.Stock", () => city.Commercial.Stock, 40)
            .Number("Commercial.IntermediateStock", () => city.Commercial.IntermediateStock, 88)
            .Number("Commercial.HighTechStock", () => city.Commercial.HighTechStock, 94)
            .Number("Commercial.Revenue (60 x 150 + 12 x 300 + 6 x 600)", () => city.Commercial.Revenue, 16200)
            .Check();
    }

    /// <summary>
    /// Spec 050 D4 with spec 048 B6: the tourists buy "from the stock and the selling limit left", and the limit is shared by
    /// the three tiers, basic first. 150 people and 1 shop with 10 workers (limit 100): the residents take 75 + 15 + 7 = 97;
    /// the 22 tourists want 11, 2 and 1, and get 3 basic goods, the limit left, and nothing else.
    /// </summary>
    [Fact]
    public void AC22_with_spec_050_tourists_share_the_selling_limit_left_basic_first()
    {
        var city = ShopCity(people: 150, houses: 30, stock: 100);
        city.Commercial.IntermediateStock = 100;
        city.Commercial.HighTechStock = 100;

        Step(city);

        new Expect("150 people, 30 houses, 1 shop with 10 workers (limit 100), stocks of 100 per tier, 1 attraction, 1 hotel, after the Step")
            .Number("Tourism.Tourists (setup: 7 day visitors and 15 overnight)", () => city.Tourism.Tourists, 22)
            .Number("Commercial.SoldBasic (75 to residents, 3 to tourists)", () => city.Commercial.SoldBasic, 78)
            .Number("Commercial.SoldIntermediate (15 to residents)", () => city.Commercial.SoldIntermediate, 15)
            .Number("Commercial.SoldHighTech (7 to residents)", () => city.Commercial.SoldHighTech, 7)
            .Number("Commercial.Revenue (78 x 150 + 15 x 300 + 7 x 600)", () => city.Commercial.Revenue, 20400)
            .Check();
    }

    // ---- AC-23 ----

    [Fact]
    public void AC23_residents_first_when_the_selling_limit_is_reached_tourists_buy_nothing_and_raise_no_demand()
    {
        var city = ShopCity(people: 200, houses: 40, stock: 100);
        var plain = ShopCity(people: 200, houses: 40, stock: 100, attractions: 0, hotels: 0);

        Step(city);
        Step(plain);

        new Expect("200 people, 40 houses, 1 shop with 10 workers (limit 100) and stock 100, 1 attraction, 1 hotel; and the same city without them")
            .Number("Tourism.Tourists (setup: 10 + 15)", () => city.Tourism.Tourists, 25)
            .Number("items sold (100, all to residents)", () => 100 - city.Commercial.Stock, 100)
            .Number("Commercial.Revenue", () => city.Commercial.Revenue, 15000)
            .Number("Commercial.Demand (that of the city with no attraction or hotel)", () => city.Commercial.Demand, plain.Commercial.Demand)
            .Number("Industry.Demand (that of the city with no attraction or hotel)", () => city.Industry.Demand, plain.Industry.Demand)
            .Number("Commercial.Demand (nobody unserved, nothing exported: target 0)", () => city.Commercial.Demand, 0)
            .Check();
    }

    /// <summary>
    /// B6: "what they could not buy raises no demand": with stock to spare but the limit reached by the residents, 50
    /// tourists want 25 and get none; the commercial and industry demand are those of the same city with no tourist beyond
    /// its day visitors.
    /// </summary>
    [Fact]
    public void AC23_B6_tourists_left_without_goods_raise_no_commercial_or_industry_demand()
    {
        var city = ShopCity(people: 200, houses: 40, stock: 0, attractions: 3, hotels: 3);
        var plain = ShopCity(people: 200, houses: 40, stock: 0, attractions: 0, hotels: 0);

        Step(city);
        Step(plain);

        new Expect("200 people, 1 shop with 10 workers and stock 0, 3 attractions and 3 hotels; and the same city without them")
            .Number("Tourism.Tourists (setup: 10 + 45)", () => city.Tourism.Tourists, 55)
            .Number("Commercial.Revenue", () => city.Commercial.Revenue, 0)
            .Number("Commercial.Demand", () => city.Commercial.Demand, plain.Commercial.Demand)
            .Number("Industry.Demand", () => city.Industry.Demand, plain.Industry.Demand)
            .Check();
    }

    // ---- AC-24 ----

    /// <summary>A city with no building but an attraction, which takes (0, 0), the first cell in fill order, at the Step's sync.</summary>
    private static CityState Ac24City(double budget = 10000) => CityOf(attractions: 1, budget: budget);

    [Theory]
    [InlineData(3, 4, 20)]
    [InlineData(4, 4, 15)]
    [InlineData(5, 0, 20)]
    [InlineData(-4, -3, 20)]
    [InlineData(6, 0, 15)]
    [InlineData(5, 1, 15)]
    public void AC24_a_park_within_100_m_of_the_attraction_brings_20_instead_of_15(int x, int z, int tourists)
    {
        var city = Ac24City();
        Using(city, $"AC-24 park on ({x}, {z})", ["Leisure"], $"Leisure.build(LeisureType.PARK, {x}, {z})");

        Step(city);

        new Expect($"An attraction on (0, 0), a park on ({x}, {z}), 0 people, supply 100, after the Step")
            .Text("the attraction's cell (setup)", string.Join(" ", city.Grid.Buildings.Where(b => b.Type == BuildingType.Attraction).Select(b => $"({b.Cell.X}, {b.Cell.Z})")), "(0, 0)")
            .Number("Tourism.AttractionTourists", () => city.Tourism.AttractionTourists, tourists)
            .Check();
    }

    [Theory]
    [InlineData("SPORTS_COURT")]
    [InlineData("PLAZA")]
    public void AC24_any_leisure_place_counts(string type)
    {
        var city = Ac24City();
        Using(city, $"AC-24 {type}", ["Leisure"], $"Leisure.build(LeisureType.{type}, 3, 4)");

        Step(city);

        Assert.Equal(20, city.Tourism.AttractionTourists);
    }

    [Fact]
    public void AC24_a_park_and_a_bus_line_together_still_bring_20_no_stacking()
    {
        var city = Ac24City();
        Using(city, "AC-24 both", ["Leisure", "Transport"], "Leisure.build(LeisureType.PARK, 3, 4)",
            "Transport.create_line(\"A\", TransportMode.BUS)", "Transport.add_stop(\"A\", 0, 5)", "Transport.add_stop(\"A\", 8, 8)");

        Step(city);

        Assert.Equal(20, city.Tourism.AttractionTourists);
    }

    /// <summary>A3: a stop of a line with at least two stops, its corner to the attraction's cell centre, at most 100 m.</summary>
    [Theory]
    [InlineData("BUS", 0, 5, 20)]
    [InlineData("BUS", 5, -1, 20)]
    [InlineData("BUS", 5, -2, 15)]
    [InlineData("BUS", 0, 6, 15)]
    [InlineData("METRO", 0, 5, 20)]
    [InlineData("METRO", 0, 6, 15)]
    public void AC24_a_stop_of_a_line_with_two_stops_within_100_m_brings_20(string mode, int x, int z, int tourists)
    {
        var city = Ac24City();
        Using(city, $"AC-24 {mode} line ({x}, {z})", ["Transport"], $"Transport.create_line(\"A\", TransportMode.{mode})",
            $"Transport.add_stop(\"A\", {x}, {z})", "Transport.add_stop(\"A\", -15, -15)");

        Step(city);

        new Expect($"An attraction on (0, 0), a {mode} line with stops on corners ({x}, {z}) and (-15, -15), after the Step")
            .Number("Tourism.AttractionTourists", () => city.Tourism.AttractionTourists, tourists)
            .Check();
    }

    [Fact]
    public void AC24_only_the_bus_line_of_0_5_and_8_8_brings_20()
    {
        var city = Ac24City();
        Using(city, "AC-24 line", ["Transport"], "Transport.create_line(\"A\", TransportMode.BUS)", "Transport.add_stop(\"A\", 0, 5)", "Transport.add_stop(\"A\", 8, 8)");

        Step(city);

        Assert.Equal(20, city.Tourism.AttractionTourists);
    }

    [Fact]
    public void AC24_a_single_stop_line_on_0_5_brings_15()
    {
        var city = Ac24City();
        Using(city, "AC-24 single stop", ["Transport"], "Transport.create_line(\"A\", TransportMode.BUS)", "Transport.add_stop(\"A\", 0, 5)");

        Step(city);

        Assert.Equal(15, city.Tourism.AttractionTourists);
    }

    /// <summary>A3: each attraction counts on its own: of two, the one near a park brings 20 and the other 15.</summary>
    [Fact]
    public void AC24_A3_each_attraction_is_judged_on_its_own_cell()
    {
        var city = CityOf(attractions: 2, budget: 10000);
        // The attractions take (0, 0) and (0, -1); a park on (0, 5) is 5 cells from the first and 6 from the second.
        Using(city, "A3 two attractions", ["Leisure"], "Leisure.build(LeisureType.PARK, 0, 5)");

        Step(city);

        new Expect("Two attractions on (0, 0) and (0, -1), a park on (0, 5), after the Step")
            .Text("the attractions' cells (setup)", string.Join(" ", city.Grid.Buildings.Where(b => b.Type == BuildingType.Attraction).Select(b => $"({b.Cell.X}, {b.Cell.Z})")), "(0, 0) (0, -1)")
            .Number("Tourism.AttractionTourists (20 + 15)", () => city.Tourism.AttractionTourists, 35)
            .Check();
    }

    /// <summary>A3: attraction_tourists = floor(sum x capacity / 100): one attraction near a park at supply 50 brings 10.</summary>
    [Fact]
    public void AC24_A3_the_bonus_scales_with_the_capacity()
    {
        var city = Ac24City();
        Using(city, "A3 capacity", ["Leisure"], "Leisure.build(LeisureType.PARK, 3, 4)");
        city.Utilities.SelfSupplied = true;

        Step(city, ordered: 3.5); // the attraction's 4 and the park's 3: half of 7

        new Expect("An attraction on (0, 0), a park on (3, 4), self-supplied, Utilities.Ordered 3.5 of 7, after the Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 50)
            .Number("Tourism.AttractionTourists (floor(20 x 0.5))", () => city.Tourism.AttractionTourists, 10)
            .Check();
    }

    /// <summary>
    /// A3: "An attraction counted beyond the grid gets 15": with every cell taken (a park and 1680 houses), the attraction
    /// waits unplaced and brings 15, though the park stands.
    /// </summary>
    [Fact]
    public void AC24_A3_an_attraction_with_no_cell_brings_15()
    {
        var city = CityOf(budget: 10000);
        Using(city, "A3 full grid", ["Leisure"], "Leisure.build(LeisureType.PARK, 0, 0)");
        city.Housing.BuildingCount = 41 * 41 - 1;
        city.Tourism.BuildingCount = 1;

        Step(city);

        new Expect("A park on (0, 0), 1680 houses on the other cells, 1 attraction, after the Step")
            .Number("unplaced attractions (setup)", () => city.Grid.UnplacedCount(BuildingType.Attraction), 1)
            .Number("Tourism.AttractionTourists", () => city.Tourism.AttractionTourists, 15)
            .Check();
    }

    /// <summary>B1 step 3: the grid is synced first: an attraction built in a run and a park built after it, at the next Step.</summary>
    [Fact]
    public void AC24_B1_the_grid_is_synced_before_the_attractions_are_judged()
    {
        var city = CityOf(budget: 10000);
        Calls(city, "B1 expand", "Tourism.expand()");
        Using(city, "B1 park", ["Leisure"], "Leisure.build(LeisureType.PARK, 3, 4)");

        Step(city);

        Assert.Equal(20, city.Tourism.AttractionTourists);
    }

    // ---- A5: huge values ----

    /// <summary>A5: the tourist counts stop at int.MaxValue instead of wrapping; the whole value is still charged.</summary>
    [Fact]
    public void AC5_A5_tourist_counts_stop_at_int_MaxValue()
    {
        var city = CityOf(budget: 1e31);
        city.Tourism.HotelCount = int.MaxValue;
        Calls(city, "A5 huge", "Tourism.start_campaign(300000000000)", "Tourism.start_campaign(300000000000)");

        Step(city, ordered: 0);

        new Expect("0 people, int.MaxValue hotels, two campaigns of 300000000000 (5000000000 tourists a month each), after the Step")
            .Number("Tourism.PaidTourists", () => city.Tourism.PaidTourists, int.MaxValue)
            .Number("Tourism.Beds", () => city.Tourism.Beds, int.MaxValue)
            .Number("Tourism.PotentialTourists", () => city.Tourism.PotentialTourists, int.MaxValue)
            .Number("Tourism.Tourists", () => city.Tourism.Tourists, int.MaxValue)
            .Number("Tourism.CampaignSpending", () => city.Tourism.CampaignSpending, 6e11)
            .Check();
    }

    /// <summary>A5: attraction_tourists stops at int.MaxValue too, and so does the sum in potential_tourists.</summary>
    [Fact]
    public void AC5_A5_attraction_tourists_stop_at_int_MaxValue()
    {
        var city = CityOf(attractions: int.MaxValue, budget: 1e31);
        Calls(city, "A5 huge with attractions", "Tourism.start_campaign(300000000000)");

        Step(city, ordered: 0);

        new Expect("0 people, int.MaxValue attractions, a campaign of 300000000000, no hotel, after the Step")
            .Number("Tourism.AttractionTourists", () => city.Tourism.AttractionTourists, int.MaxValue)
            .Number("Tourism.PotentialTourists", () => city.Tourism.PotentialTourists, int.MaxValue)
            .Number("Tourism.Tourists (no bed)", () => city.Tourism.Tourists, 0)
            .Check();
    }
}
