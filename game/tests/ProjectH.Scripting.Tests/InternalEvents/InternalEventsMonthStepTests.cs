using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.NaturalEvents;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.InternalEvents;

// Spec 052 - Internal events. The month step: the draws and the forecasts (I2, AC-3 to AC-6, AC-23, AC-28), the spells
// (I1, AC-3, AC-5, AC-6, AC-13), the outbreak in Health (M2, AC-7, AC-8), the crisis in the capacities (M0, AC-9 to AC-13,
// AC-21), the outbreak's and the festival's tourists (V, AC-24 to AC-26) and the edges of section B the spec states. The
// module, the schedule methods' argument checks and the constants are in InternalEventsModuleTests.cs.
//
// As the spec says: "'Step' is one CitySimulation.Step with a scripted random source answering every draw with its upper
// limit unless said otherwise (no earthquake, NORMAL at W2, no internal event). 'Crisis' and 'Outbreak' mean
// CitySimulation.ScheduleCrisis(city) and CitySimulation.ScheduleOutbreak(city) before the Step. 'Enough utility' means
// Utilities.Ordered set to the month's consumption before each Step." The source is spec 049's Draws: it answers the draws
// a test names, by their limits and in the order they are asked, and every other draw with its upper limit; it lists every
// draw. Q3's chance, W2 (at Steps 11, 23, ...) and I2's three draws all draw from 1 to 100, in that order, and they are the
// only such draws of a Step in a city without fires: so on a new city "the crisis draw of Step 1 answered 2" is
// Answer(1, 100, 100, 2) (Q3 answered 100: no earthquake).
//
// Before this spec, each Step of a new CityState asked (1, 5), the health demand, then (1, 100), Q3's chance (and one more
// (1, 100), W2, at Steps 11, 23, ...); with chance events off, only (1, 5). Measured on the code as it was before this spec.

/// <summary>Spec 052 AC-3 to AC-13, AC-21, AC-23 to AC-26, AC-28 and the edges of section B.</summary>
public class InternalEventsMonthStepTests
{
    private const double Tolerance = 1e-9;

    private static readonly (int, int) Chance = (1, 100);
    private static readonly (int, int) HealthDemand = (1, 5);

    /// <summary>
    /// Changed by spec 058 (A2, its note for the qa-agent): W3, the energy crisis draw from 1 to 100, is the last draw of every
    /// Step with chance events on and no energy crisis running or announced, after I2's. The default source answers it 100:
    /// no energy crisis, so every expected value of this spec holds. With chance events off it draws nothing.
    /// </summary>
    private static readonly (int, int) W3 = (1, 100);

    /// <summary>The draws of one Step of a new CityState before this spec (Steps 1 to 10), chance events on.</summary>
    private static readonly (int, int)[] Before = [HealthDemand, Chance];

    /// <summary>The draws of one Step of a new CityState before this spec, chance events off.</summary>
    private static readonly (int, int)[] BeforeOff = [HealthDemand];

    private static string Show(IEnumerable<(int Min, int Max)> draws) => string.Join(" ", draws.Select(draw => $"({draw.Min}, {draw.Max})"));

    /// <summary>A Step-1 source of a new city whose three I2 draws are answered <paramref name="crisis"/>, <paramref name="outbreak"/> and <paramref name="festival"/> (Q3 gets 100).</summary>
    private static Draws I2Answered(int crisis, int outbreak, int festival) => new Draws().Answer(1, 100, 100, crisis, outbreak, festival);

    private static void PrintsAfter(CityState city, string when, string expected)
        => Inside.Run(city, $"after {when}", Inside.PrintAll).ShouldSucceedPrinting(expected);

    private static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);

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
                _problems.Add($"{what}: expected {N(expected)}, got {exception.GetType().Name}.");
                return this;
            }

            if (!(Math.Abs(value - expected) <= Tolerance))
            {
                _problems.Add($"{what}: expected {N(expected)} (within {Tolerance}), got {N(value)}.");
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

        public Expect True(string what, bool condition)
        {
            if (!condition)
            {
                _problems.Add(what);
            }

            return this;
        }

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- Cities ----

    /// <summary>A city with <paramref name="people"/> people and <paramref name="houses"/> houses, Growth 0, <paramref name="more"/> applied, then placed on the grid (CityGrid.Sync).</summary>
    private static CityState OnTheGrid(int people, int houses, Action<CityState>? more = null)
    {
        var city = City.Make(c =>
        {
            c.Population.Count = people;
            c.Population.Growth = 0;
            c.Housing.BuildingCount = houses;
            more?.Invoke(c);
        });
        city.Grid.Sync(city);
        return city;
    }

    /// <summary>
    /// One Step: Growth 0, then enough utility (Utilities.Ordered = the consumption), or <paramref name="ordered"/> units when
    /// given; the source answers every draw with its upper limit unless <paramref name="draws"/> is given.
    /// </summary>
    private static CityState Step(CityState city, double? ordered = null, Draws? draws = null)
    {
        city.Population.Growth = 0;
        if (ordered is double units)
        {
            city.Utilities.Ordered = units;
        }
        else
        {
            Utility.OrderConsumption(city);
        }

        new CitySimulation(draws ?? new Draws()).Step(city);
        return city;
    }

    /// <summary>
    /// Spec 050 AC-5: 60 people, 1 B, 1 I and 1 H workshop with 20 workers each set by the host, AdvancedEducated 60, no shops, houses holding them.
    /// Changed by spec 061 (its "At RED" decision): 75 people in 15 houses, the 15 children at NONE and the 60 adults at ADVANCED.
    /// </summary>
    private static CityState ChainCity() => City.Make(c =>
    {
        c.Population.Count = 75;
        c.Population.Growth = 0;
        c.Housing.BuildingCount = 15;
        c.Education.Uneducated = 15;
        c.Education.AdvancedEducated = 60;
        c.Industry.BuildingCount = 1;
        c.Industry.Jobs = 20;
        c.Industry.IntermediateBuildingCount = 1;
        c.Industry.IntermediateJobs = 20;
        c.Industry.HighTechBuildingCount = 1;
        c.Industry.HighTechJobs = 20;
    });

    /// <summary>Spec 050 AC-8 (100 people) and AC-9 (200 people): 1 shop with 10 workers, stocks of 100 per tier, no workshops, houses holding the people.</summary>
    private static CityState ShopCity(int people) => City.Make(c =>
    {
        c.Population.Count = people;
        c.Population.Growth = 0;
        c.Housing.BuildingCount = people / 5;
        c.Education.Uneducated = people;
        c.Commercial.BuildingCount = 1;
        c.Commercial.Jobs = 10;
        c.Commercial.Stock = 100;
        c.Commercial.IntermediateStock = 100;
        c.Commercial.HighTechStock = 100;
    });

    /// <summary>AC-11: 100 people, 20 houses, 1 office with Offices.Jobs 15 set by the host, AdvancedEducated 15, Uneducated 85.</summary>
    private static CityState OfficeCity() => City.Make(c =>
    {
        c.Population.Count = 100;
        c.Population.Growth = 0;
        c.Housing.BuildingCount = 20;
        c.Offices.BuildingCount = 1;
        c.Offices.Jobs = 15;
        c.Education.AdvancedEducated = 15;
        c.Education.Uneducated = 85;
    });

    /// <summary>Spec 047 AC-6: 500 people, 100 houses, 10 workshops, no station (ordered 160 before the Step).</summary>
    private static CityState PollutedCity() => City.Make(c =>
    {
        c.Population.Count = 500;
        c.Population.Growth = 0;
        c.Housing.BuildingCount = 100;
        c.Industry.BuildingCount = 10;
    });

    /// <summary>AC-24: 0 people, 2 attractions and <paramref name="hotels"/> hotels on the grid.</summary>
    private static CityState TouristCity(int hotels = 3) => OnTheGrid(0, 0, c =>
    {
        c.Tourism.BuildingCount = 2;
        c.Tourism.HotelCount = hotels;
    });

    private static string Tourists(CityState city)
        => $"attraction {city.Tourism.AttractionTourists} potential {city.Tourism.PotentialTourists} tourists {city.Tourism.Tourists}";

    // ---- AC-3: the crisis draw and its spell ----

    [Fact]
    public void AC3_Step_1_asks_three_more_draws_from_1_to_100_as_its_last()
    {
        var draws = I2Answered(2, 100, 100);

        Inside.Step(new CityState(), draws);

        Assert.True(draws.Asked.SequenceEqual([.. Before, Chance, Chance, Chance, W3]),
            $"Step 1 asked {draws.Shown}; expected the draws of before, {Show(Before)}, then three more (1, 100): I2's crisis, outbreak and festival draws.");
    }

    [Fact]
    public void AC3_the_crisis_draw_answered_2_forecasts_a_crisis_that_starts_at_Step_2()
    {
        var city = new CityState();

        Inside.Step(city, I2Answered(2, 100, 100));
        PrintsAfter(city, "Step 1", "false true 0 false false 0");

        Inside.Step(city);
        PrintsAfter(city, "Step 2", "true false 30 false false 0");
    }

    [Fact]
    public void AC3_Steps_2_to_7_each_ask_two_extra_draws_and_the_cut_fades_25_20_15_10_5()
    {
        var city = new CityState();
        Inside.Step(city, I2Answered(2, 100, 100));
        var problems = new List<string>();
        var cuts = new List<string>();

        for (var step = 2; step <= 7; step++)
        {
            var draws = new Draws();
            Inside.Step(city, draws);
            if (!draws.Asked.SequenceEqual([.. Before, Chance, Chance, W3]))
            {
                problems.Add($"Step {step} asked {draws.Shown}; expected {Show(Before)} then two more (1, 100): the outbreak's and the festival's draws, no crisis draw.");
            }

            if (Inside.Reads(city, "economic_crisis") != "true")
            {
                problems.Add($"After Step {step} economic_crisis is {Inside.Reads(city, "economic_crisis")}; expected true.");
            }

            cuts.Add(Inside.Reads(city, "production_cut"));
        }

        Assert.Equal(["30", "25", "20", "15", "10", "5"], cuts.ToArray());
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC3_after_Step_8_the_crisis_is_over_and_Step_8_asks_all_three_extra_draws_again()
    {
        var city = new CityState();
        Inside.Step(city, I2Answered(2, 100, 100));
        for (var step = 2; step <= 7; step++)
        {
            Inside.Step(city);
        }

        var draws = new Draws();
        Inside.Step(city, draws);

        PrintsAfter(city, "Step 8", Inside.Calm);
        Assert.True(draws.Asked.SequenceEqual([.. Before, Chance, Chance, Chance, W3]),
            $"Step 8 asked {draws.Shown}; expected {Show(Before)} then I2's three draws.");
    }

    /// <summary>B1: the hidden count of months left is set to CrisisMonths (6) when the crisis starts and drops by 1 at each step it runs.</summary>
    [Fact]
    public void AC3_B1_the_crisis_months_left_count_down_from_5_after_the_first_month_to_0()
    {
        var city = Inside.Crisis(new CityState());
        var left = new List<int>();

        for (var step = 1; step <= 8; step++)
        {
            Inside.Step(city);
            left.Add(city.InternalEvents.CrisisMonthsLeft);
        }

        Assert.Equal([5, 4, 3, 2, 1, 0, 0, 0], left.ToArray());
    }

    // ---- AC-4: the ranges ----

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(100, false)]
    public void AC4_the_crisis_draw_forecasts_a_crisis_at_2_or_less(int answer, bool forecast)
    {
        var city = new CityState();
        var draws = I2Answered(answer, 100, 100);

        Inside.Step(city, draws);

        Assert.Equal(forecast ? "false true 0 false false 0" : Inside.Calm, Inside.Printed(city));
        Assert.True(draws.Asked.SequenceEqual([.. Before, Chance, Chance, Chance, W3]),
            $"Step 1 asked {draws.Shown}; expected {Show(Before)} then exactly the three I2 draws.");
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(100, false)]
    public void AC4_the_outbreak_draw_forecasts_an_outbreak_at_3_or_less(int answer, bool forecast)
    {
        var city = new CityState();
        var draws = I2Answered(100, answer, 100);

        Inside.Step(city, draws);

        Assert.Equal(forecast ? "false false 0 false true 0" : Inside.Calm, Inside.Printed(city));
        Assert.True(draws.Asked.SequenceEqual([.. Before, Chance, Chance, Chance, W3]),
            $"Step 1 asked {draws.Shown}; expected {Show(Before)} then exactly the three I2 draws.");
    }

    // ---- AC-5: the outbreak's spell ----

    [Fact]
    public void AC5_an_outbreak_scheduled_before_Step_1_adds_5_then_10_over_3_then_5_over_3_then_is_over()
    {
        var city = Inside.Outbreak(new CityState());

        Inside.Step(city);
        PrintsAfter(city, "Step 1", "false false 0 true false 5");

        Inside.Step(city);
        new Expect("After Step 2").Text("outbreak", Inside.Reads(city, "outbreak"), "true")
            .Number("InternalEventsState.ExtraSickness (10/3)", () => city.InternalEvents.ExtraSickness, 10.0 / 3).Check();

        Inside.Step(city);
        new Expect("After Step 3").Text("outbreak", Inside.Reads(city, "outbreak"), "true")
            .Number("InternalEventsState.ExtraSickness (5/3)", () => city.InternalEvents.ExtraSickness, 5.0 / 3).Check();

        Inside.Step(city);
        new Expect("After Step 4").Text("outbreak", Inside.Reads(city, "outbreak"), "false")
            .Text("extra_sickness", Inside.Reads(city, "extra_sickness"), "0").Check();
    }

    [Fact]
    public void AC5_Steps_1_to_3_ask_only_the_crisis_and_festival_draws_at_I2_and_Step_4_all_three()
    {
        var city = Inside.Outbreak(new CityState());
        var problems = new List<string>();

        for (var step = 1; step <= 4; step++)
        {
            var draws = new Draws();
            Inside.Step(city, draws);
            (int, int)[] expected = step <= 3 ? [.. Before, Chance, Chance, W3] : [.. Before, Chance, Chance, Chance, W3];
            if (!draws.Asked.SequenceEqual(expected))
            {
                problems.Add($"Step {step} asked {draws.Shown}; expected {Show(expected)}.");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>B4: with an outbreak running, the two I2 draws are the crisis's then the festival's: answered 1 and 100, a crisis is forecast.</summary>
    [Fact]
    public void AC5_B4_with_an_outbreak_running_the_first_I2_draw_is_the_crisis_draw()
    {
        var city = Inside.Outbreak(new CityState());

        Inside.Step(city, new Draws().Answer(1, 100, 100, 1, 100));

        Assert.Equal("false true 0 true false 5", Inside.Printed(city));
        Assert.Equal("false false", Inside.FestivalPrinted(city));
    }

    /// <summary>B1: the outbreak's hidden months left and (D-123 amendment) its tourism cut, 30, 20, 10, then 0.</summary>
    [Fact]
    public void AC5_B1_the_outbreak_months_left_and_tourism_cut_fade_with_the_spell()
    {
        var city = Inside.Outbreak(new CityState());
        var left = new List<int>();
        var cut = new List<double>();

        for (var step = 1; step <= 5; step++)
        {
            Inside.Step(city);
            left.Add(city.InternalEvents.OutbreakMonthsLeft);
            cut.Add(city.InternalEvents.OutbreakTourismCut);
        }

        Assert.Equal([2, 1, 0, 0, 0], left.ToArray());
        new Expect("Outbreak before Step 1: InternalEventsState.OutbreakTourismCut after Steps 1 to 5")
            .Text("the cuts", string.Join(" ", cut.Select(N)), "30 20 10 0 0")
            .Check();
    }

    // ---- AC-6: both together, no stacking ----

    [Fact]
    public void AC6_a_crisis_and_an_outbreak_run_together_and_Step_1_asks_only_the_festival_draw()
    {
        var city = Inside.Outbreak(Inside.Crisis(new CityState()));
        var draws = new Draws().Answer(1, 100, 100, 1);

        Inside.Step(city, draws);

        Assert.Equal("true false 30 true false 5", Inside.Printed(city));
        Assert.True(draws.Asked.SequenceEqual([.. Before, Chance, W3]),
            $"Step 1 asked {draws.Shown}; expected {Show(Before)} then only the festival draw (1, 100).");
        // The one I2 draw, answered 1, was the festival's.
        Assert.Equal("false true", Inside.FestivalPrinted(city));
    }

    [Fact]
    public void AC6_a_crisis_scheduled_again_before_Step_3_restarts_at_full_strength()
    {
        var city = Inside.Crisis(new CityState());
        var cuts = new List<string>();

        for (var step = 1; step <= 4; step++)
        {
            if (step == 3)
            {
                Inside.Crisis(city);
            }

            Inside.Step(city);
            cuts.Add(Inside.Reads(city, "production_cut"));
        }

        Assert.Equal(["30", "25", "30", "25"], cuts.ToArray());
    }

    /// <summary>B1, B5: an outbreak scheduled while one runs restarts at full strength, it does not add.</summary>
    [Fact]
    public void AC6_B5_an_outbreak_scheduled_again_restarts_at_full_strength()
    {
        var city = Inside.Outbreak(new CityState());
        var extra = new List<double>();

        for (var step = 1; step <= 3; step++)
        {
            if (step == 2)
            {
                Inside.Outbreak(city);
            }

            Inside.Step(city);
            extra.Add(city.InternalEvents.ExtraSickness);
        }

        new Expect("Outbreak before Steps 1 and 2: extra_sickness after Steps 1 to 3")
            .Number("after Step 1", () => extra[0], 5)
            .Number("after Step 2 (restarted)", () => extra[1], 5)
            .Number("after Step 3", () => extra[2], 10.0 / 3)
            .Check();
    }

    // ---- AC-7, AC-8: the outbreak in Health ----

    /// <summary>
    /// Changed by spec 055 (C2, C3, its note for the qa-agent): below 150 people an outbreak adds no patient until the health
    /// need has appeared (spec 055 AC-13), so the host sets the health need (month count 6) and M2 works as spec 052 says.
    /// </summary>
    [Fact]
    public void AC7_an_outbreak_raises_the_health_demand_and_the_unattended_patients()
    {
        var city = Inside.Outbreak(City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
            c.Needs.Health = true;
            c.Needs.HealthMonths = 6;
        }));
        var demand = new List<double>();
        var unattended = new List<int>();

        for (var step = 1; step <= 4; step++)
        {
            city.Population.Growth = 0;
            Inside.Step(city, new Draws().Answer(1, 5, 1));
            demand.Add(city.Health.Demand);
            unattended.Add(city.Health.UnattendedPatients);
        }

        new Expect("100 people, 20 houses, no hospital, Growth 0, demand draws 1, Outbreak before Step 1")
            .Number("Health.demand after Step 1 (1 + 5)", () => demand[0], 6)
            .Number("Health.demand after Step 2 (1 + 10/3)", () => demand[1], 1 + 10.0 / 3)
            .Number("Health.demand after Step 3 (1 + 5/3)", () => demand[2], 1 + 5.0 / 3)
            .Number("Health.demand after Step 4", () => demand[3], 1)
            .Text("Health.unattended_patients after Steps 1 to 4", string.Join(" ", unattended), "6 10 13 14")
            .Check();
    }

    [Fact]
    public void AC8_with_pollution_the_bonus_and_the_outbreak_both_add_to_the_drawn_demand()
    {
        var city = Inside.Outbreak(PollutedCity());
        var draws = new Draws().Answer(1, 5, 3);

        Step(city, ordered: 160, draws: draws);

        new Expect("The city of spec 047 AC-6, ordered 160, demand draw 3, Outbreak, after the first Step")
            .Number("Environment.SicknessBonus (setup)", () => city.Environment.SicknessBonus, 1.02)
            .Number("Health.Demand (3 + 1.02 + 5)", () => city.Health.Demand, 9.02)
            .Number("new patients in the queue (round(500 x 9.02 / 100) = round(45.1))", () => city.Health.Queue.Count, 45)
            .Number("demand draws (1 to 5)", () => draws.Count(1, 5), 1)
            .Number("care draws (1 to 4), one per new patient", () => draws.Count(1, 4), 45)
            .Text("ReadText(\"Health\", \"demand\")", Inside.Safe(() => CityModules.ReadText(city, "Health", "demand")), "9.02")
            .Check();
    }

    /// <summary>
    /// B3: the outbreak's points are added after the draw: the draws and their order do not change. Changed by spec 055 (C1):
    /// the health need is set by the host (month count 6), so the new patients draw their care.
    /// </summary>
    [Fact]
    public void AC8_B3_the_outbreak_changes_neither_the_health_draws_nor_their_order()
    {
        var sick = Inside.Outbreak(City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
            c.Needs.Health = true;
            c.Needs.HealthMonths = 6;
        }));
        var draws = new Draws().Answer(1, 5, 1);

        Inside.Step(sick, draws);

        Assert.True(draws.Asked.SequenceEqual([HealthDemand, .. Enumerable.Repeat((1, 4), 6), Chance, Chance, Chance, W3]),
            $"The Step asked {draws.Shown}; expected the demand draw, one care draw per new patient (6), Q3's chance, then I2's crisis and festival draws.");
    }

    // ---- AC-9 to AC-13, AC-21: the crisis ----

    [Fact]
    public void AC9_in_a_crisis_every_industry_tier_makes_and_earns_30_percent_less()
    {
        var city = Step(Inside.Crisis(ChainCity()));

        new Expect("The city of spec 050 AC-5 with Crisis, after the Step")
            .Number("Industry.Capacity", () => city.Industry.Capacity, 70)
            .Number("Industry.Production (basic output)", () => city.Industry.Production, 14)
            .Number("Industry.IntermediateProduction", () => city.Industry.IntermediateProduction, 14)
            .Number("Industry.HighTechProduction", () => city.Industry.HighTechProduction, 14)
            .Number("Industry.HighTechExported", () => city.Industry.HighTechExported, 14)
            .Number("Industry.Revenue (20 x (120 + 185 + 250) x 70 / 100 + 14 x 300)", () => city.Industry.Revenue, 11970)
            .Text("Industry.production, Industry.jobs, Industry.revenue (as a script reads them)",
                Inside.Safe(() => $"{CityModules.ReadText(city, "Industry", "production")} {CityModules.ReadText(city, "Industry", "jobs")} {CityModules.ReadText(city, "Industry", "revenue")}"),
                "42 60 11970")
            .Check();
    }

    [Fact]
    public void AC9_without_a_crisis_the_same_chain_earns_17100()
    {
        var city = Step(ChainCity());

        new Expect("The city of spec 050 AC-5 without a crisis, after the Step")
            .Number("Industry.Capacity", () => city.Industry.Capacity, 100)
            .Number("Industry.Revenue", () => city.Industry.Revenue, 17100)
            .Check();

        // Only meaningful once the crisis exists: the same city with Crisis earns less.
        var crisis = Step(Inside.Crisis(ChainCity()));
        Assert.True(crisis.Industry.Revenue < city.Industry.Revenue, $"With Crisis the chain earns {crisis.Industry.Revenue}; without, {city.Industry.Revenue}.");
    }

    [Fact]
    public void AC10_in_a_crisis_the_shops_selling_limit_drops_to_70()
    {
        var city = Step(Inside.Crisis(ShopCity(200)));

        new Expect("The city of spec 050 AC-9 with Crisis, after the Step")
            .Number("Commercial.Capacity", () => city.Commercial.Capacity, 70)
            .Text("Commercial.sold B, I, H", $"{city.Commercial.SoldBasic} {city.Commercial.SoldIntermediate} {city.Commercial.SoldHighTech}", "70 0 0")
            .Number("Commercial.Revenue", () => city.Commercial.Revenue, 10500)
            .Check();
    }

    [Fact]
    public void AC10_B2_shops_lose_sales_only_when_their_limit_holds_them_back()
    {
        var city = Step(Inside.Crisis(ShopCity(100)));

        new Expect("The city of spec 050 AC-8 with Crisis, after the Step")
            .Number("Commercial.Capacity", () => city.Commercial.Capacity, 70)
            .Text("Commercial.sold B, I, H", $"{city.Commercial.SoldBasic} {city.Commercial.SoldIntermediate} {city.Commercial.SoldHighTech}", "52 10 5")
            .Number("Commercial.Revenue (as without a crisis)", () => city.Commercial.Revenue, 13800)
            .Check();
    }

    /// <summary>B2: "the taxes on those revenues fall by Economy's unchanged rules": a 10 % commercial tax on 10500 instead of 15000.</summary>
    [Fact]
    public void AC10_B2_the_commercial_tax_falls_with_the_revenue()
    {
        var calm = ShopCity(200);
        calm.Economy.CommercialTaxRate = 10;
        var crisis = Inside.Crisis(ShopCity(200));
        crisis.Economy.CommercialTaxRate = 10;

        Step(calm);
        Step(crisis);

        new Expect("The city of spec 050 AC-9 with a 10 % commercial tax (the other rates 0), after the Step")
            .Number("without a crisis, Economy.TaxRevenue (10 % of 15000)", () => calm.Economy.TaxRevenue, 1500)
            .Number("with Crisis, Economy.TaxRevenue (10 % of 10500)", () => crisis.Economy.TaxRevenue, 1050)
            .Check();
    }

    [Fact]
    public void AC11_in_a_crisis_offices_earn_30_percent_less()
    {
        var crisis = Step(Inside.Crisis(OfficeCity()));
        var calm = Step(OfficeCity());

        new Expect("AC-11's city, after the Step")
            .Number("with Crisis, Offices.Capacity", () => crisis.Offices.Capacity, 70)
            .Number("with Crisis, Offices.Jobs", () => crisis.Offices.Jobs, 15)
            .Number("with Crisis, Offices.Revenue", () => crisis.Offices.Revenue, 2625)
            .Number("without, Offices.Capacity", () => calm.Offices.Capacity, 100)
            .Number("without, Offices.Revenue", () => calm.Offices.Revenue, 3750)
            .Check();
    }

    [Fact]
    public void AC12_a_crisis_spares_the_utility_plant_and_the_hospital()
    {
        var city = City.Make(c =>
        {
            c.Utilities.PlantCount = 1;
            c.Health.BuildingCount = 1;
        });

        Inside.Step(Inside.Crisis(city));

        new Expect("1 utility plant and 1 hospital, nothing else, Crisis, after the Step")
            .Number("Utilities.Production", () => city.Utilities.Production, 20)
            .Number("Utilities.Supply", () => city.Utilities.Supply, 100)
            .Number("Health.Capacity", () => city.Health.Capacity, 100)
            .Number("Commercial.Capacity", () => city.Commercial.Capacity, 70)
            .Number("Industry.Capacity", () => city.Industry.Capacity, 70)
            .Number("Offices.Capacity", () => city.Offices.Capacity, 70)
            .Check();
    }

    [Fact]
    public void AC12_B2_the_crisis_and_a_utility_shortage_multiply()
    {
        var city = City.Make(c =>
        {
            c.Health.BuildingCount = 1;
            c.Industry.BuildingCount = 1;
            c.Utilities.SelfSupplied = true;
        });

        Step(Inside.Crisis(city), ordered: 13);

        new Expect("1 hospital and 1 basic workshop, no plant, SelfSupplied, ordered 13, Crisis, after the Step")
            .Number("Utilities.EssentialSupply", () => city.Utilities.EssentialSupply, 100)
            .Number("Utilities.Supply", () => city.Utilities.Supply, 50)
            .Number("Health.Capacity", () => city.Health.Capacity, 100)
            .Number("Industry.Capacity (100 x 50 / 100 x 70 / 100)", () => city.Industry.Capacity, 35)
            .Check();
    }

    /// <summary>B2: "Nothing else changes": every other capacity stays at the supply in a crisis.</summary>
    [Fact]
    public void AC12_B2_every_other_capacity_is_untouched_by_the_crisis()
    {
        var city = Step(Inside.Crisis(City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
        })));

        new Expect("100 people, 20 houses, enough utility, Crisis, after the Step")
            .Number("Commercial.Capacity (setup: the crisis runs)", () => city.Commercial.Capacity, 70)
            .Number("Health.Capacity", () => city.Health.Capacity, 100)
            .Number("Security.Capacity", () => city.Security.Capacity, 100)
            .Number("Emergency.Capacity", () => city.Emergency.Capacity, 100)
            .Number("Education.Capacity", () => city.Education.Capacity, 100)
            .Number("Environment.Capacity", () => city.Environment.Capacity, 100)
            .Number("Tourism.Capacity", () => city.Tourism.Capacity, 100)
            .Check();
    }

    [Fact]
    public void AC13_the_crisis_fades_70_75_80_85_90_95_100()
    {
        var city = Inside.Crisis(new CityState());
        var capacity = new List<string>();

        for (var step = 1; step <= 7; step++)
        {
            Inside.Step(city);
            capacity.Add(Inside.Safe(() => CityModules.ReadText(city, "Industry", "capacity")));
        }

        Assert.Equal(["70", "75", "80", "85", "90", "95", "100"], capacity.ToArray());
    }

    [Fact]
    public void AC21_a_crisis_lowers_the_workshops_pollution()
    {
        var city = Step(Inside.Crisis(PollutedCity()), ordered: 160);

        new Expect("The city of spec 047 AC-6, ordered 160, Crisis, after the first Step")
            .Number("Industry.Capacity", () => city.Industry.Capacity, 70)
            .Number("Environment.AirEmissions", () => city.Environment.AirEmissions, 35)
            .Number("Environment.WaterEmissions (28 from workshops + 20 from sewage)", () => city.Environment.WaterEmissions, 48)
            .Number("Environment.Capacity", () => city.Environment.Capacity, 100)
            .Check();
    }

    // ---- B6: the order of the draws ----

    /// <summary>B6: I2's draws come after W2: at Step 11, the draws are Q3's, W2's, then the crisis's.</summary>
    [Fact]
    public void B6_at_Step_11_I2_draws_after_W2()
    {
        var city = new CityState();
        for (var step = 1; step <= 10; step++)
        {
            Inside.Step(city);
        }

        var draws = new Draws().Answer(1, 100, 100, 100, 1);
        Inside.Step(city, draws);

        Assert.True(draws.Asked.SequenceEqual([HealthDemand, Chance, Chance, Chance, Chance, Chance, W3]),
            $"Step 11 asked {draws.Shown}; expected (1, 5), Q3's chance, W2, then I2's three draws.");
        Assert.Equal("WorldEconomy.NORMAL", Inside.Safe(() => CityModules.ReadText(city, "ForeignEvents", "forecast")));
        Assert.Equal("false true 0 false false 0", Inside.Printed(city));
    }

    /// <summary>B6: I2's draws come after Q3's strength draw.</summary>
    [Fact]
    public void B6_I2_draws_after_Q3s_strength_draw()
    {
        var city = new CityState();
        var draws = new Draws().Answer(1, 100, 1, 100, 3).Answer(1, 3, 2);

        Inside.Step(city, draws);

        Assert.True(draws.Asked.SequenceEqual([HealthDemand, Chance, (1, 3), Chance, Chance, Chance, W3]),
            $"Step 1 asked {draws.Shown}; expected (1, 5), Q3's chance and strength, then I2's three draws.");
        Assert.True(city.NaturalEvents.EarthquakeForecast, "Setup: Q3 answered 1 forecasts no earthquake.");
        Assert.Equal("false false 0 false true 0", Inside.Printed(city));
    }

    // ---- AC-23: the festival's draw ----

    [Fact]
    public void AC23_the_festival_draw_answered_3_forecasts_a_one_month_festival()
    {
        var city = new CityState();

        Inside.Step(city, I2Answered(100, 100, 3));
        Assert.Equal("false true", Inside.FestivalPrinted(city));

        var second = new Draws();
        Inside.Step(city, second);
        Assert.Equal("true false", Inside.FestivalPrinted(city));
        Assert.True(second.Asked.SequenceEqual([.. Before, Chance, Chance, W3]),
            $"Step 2 asked {second.Shown}; expected {Show(Before)} then the crisis and outbreak draws, no festival draw.");

        var third = new Draws();
        Inside.Step(city, third);
        Assert.Equal("false false", Inside.FestivalPrinted(city));
        Assert.True(third.Asked.SequenceEqual([.. Before, Chance, Chance, Chance, W3]),
            $"Step 3 asked {third.Shown}; expected {Show(Before)} then I2's three draws, the festival's again.");
    }

    [Theory]
    [InlineData(1, "false true")]
    [InlineData(3, "false true")]
    [InlineData(4, "false false")]
    [InlineData(100, "false false")]
    public void AC23_the_festival_draw_forecasts_a_festival_at_3_or_less(int answer, string expected)
    {
        var city = new CityState();

        Inside.Step(city, I2Answered(100, 100, answer));

        Assert.Equal(expected, Inside.FestivalPrinted(city));
        Assert.Equal(Inside.Calm, Inside.Printed(city));
    }

    // ---- AC-24 to AC-26: tourists ----

    [Fact]
    public void AC24_a_festival_brings_50_percent_more_tourists_for_one_month()
    {
        var city = Inside.Festival(TouristCity());

        Step(city);
        Assert.Equal("attraction 30 potential 45 tourists 45", Tourists(city));

        Step(city);
        Assert.Equal("potential 30 tourists 30", $"potential {city.Tourism.PotentialTourists} tourists {city.Tourism.Tourists}");
    }

    [Fact]
    public void AC24_the_festivals_overnight_tourists_are_capped_by_the_beds()
    {
        var city = Inside.Festival(TouristCity(hotels: 2));

        Step(city);

        Assert.Equal("potential 45 tourists 40", $"potential {city.Tourism.PotentialTourists} tourists {city.Tourism.Tourists}");
    }

    [Fact]
    public void AC24_a_festival_brings_more_day_visitors_too()
    {
        var city = Inside.Festival(OnTheGrid(100, 20));

        Step(city);

        Assert.Equal(7, city.Tourism.Tourists);
    }

    /// <summary>B5: ScheduleFestival while a festival runs makes the next month step a festival too, at the same 50 %, never more.</summary>
    [Fact]
    public void AC24_B5_a_festival_scheduled_while_one_runs_adds_one_month_at_the_same_50_percent()
    {
        var city = Inside.Festival(TouristCity());
        var potential = new List<int>();

        for (var step = 1; step <= 3; step++)
        {
            if (step == 2)
            {
                Inside.Festival(city);
            }

            Step(city);
            potential.Add(city.Tourism.PotentialTourists);
        }

        Assert.Equal([45, 45, 30], potential.ToArray());
    }

    /// <summary>Out of scope: "A festival or an outbreak changing what the city uses in utility" - Tourism's use follows its buildings.</summary>
    [Fact]
    public void AC24_a_festival_does_not_change_the_utility_the_city_uses()
    {
        var festival = Inside.Festival(TouristCity());
        var calm = TouristCity();

        Step(festival);
        Step(calm);

        Assert.True(festival.InternalEvents.Festival, "Setup: festival is false after the Step that should hold it.");
        Assert.Equal(calm.Utilities.Consumption, festival.Utilities.Consumption);
    }

    [Fact]
    public void AC25_an_outbreak_keeps_30_percent_of_the_tourists_away_then_fewer()
    {
        var city = Inside.Outbreak(TouristCity());
        var potential = new List<int>();

        for (var step = 1; step <= 4; step++)
        {
            Step(city);
            potential.Add(city.Tourism.PotentialTourists);
        }

        Assert.Equal([21, 24, 27, 30], potential.ToArray());
    }

    [Fact]
    public void AC26_the_outbreak_cut_comes_before_the_festival_bonus()
    {
        var city = Inside.Festival(Inside.Outbreak(TouristCity()));

        Step(city);

        Assert.Equal(31, city.Tourism.PotentialTourists);
    }

    [Fact]
    public void AC26_the_earthquake_cut_comes_first_then_the_outbreak_then_the_festival()
    {
        var city = Inside.Festival(Inside.Outbreak(TouristCity()));
        CitySimulation.ScheduleEarthquake(city, 2);

        Step(city);

        Assert.Equal(15, city.Tourism.PotentialTourists);
        Assert.True(city.NaturalEvents.Earthquake, "Setup: the scheduled earthquake did not strike.");
    }

    // ---- AC-28: chance events off ----

    [Fact]
    public void AC28_with_chance_events_off_twelve_Steps_ask_the_draws_of_before_and_nothing_starts()
    {
        var city = City.Make(c => c.ChanceEventsOn = false);
        var problems = new List<string>();

        for (var step = 1; step <= 12; step++)
        {
            var draws = new Draws().Answer(1, 100, 1, 1, 1, 1, 1);
            Inside.Step(city, draws);
            if (!draws.Asked.SequenceEqual(BeforeOff))
            {
                problems.Add($"Step {step} asked {draws.Shown}; before this spec it asked {Show(BeforeOff)}.");
            }

            var printed = $"{Inside.Printed(city)} | {Inside.FestivalPrinted(city)}";
            if (printed != $"{Inside.Calm} | false false")
            {
                problems.Add($"After Step {step} the prints give {printed}; expected {Inside.Calm} | false false.");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC28_with_chance_events_off_scheduled_events_still_start_and_run_in_full_with_no_I2_draw()
    {
        var city = Inside.Festival(Inside.Outbreak(Inside.Crisis(City.Make(c => c.ChanceEventsOn = false))));
        var problems = new List<string>();
        var cuts = new List<string>();

        for (var step = 1; step <= 7; step++)
        {
            var draws = new Draws();
            Inside.Step(city, draws);
            if (!draws.Asked.SequenceEqual(BeforeOff))
            {
                problems.Add($"Step {step} asked {draws.Shown}; expected only {Show(BeforeOff)} (no draw at I2 with chance events off).");
            }

            if (step == 1)
            {
                if (Inside.Printed(city) != "true false 30 true false 5")
                {
                    problems.Add($"After Step 1 the print gives {Inside.Printed(city)}; expected true false 30 true false 5.");
                }

                if (Inside.Reads(city, "festival") != "true")
                {
                    problems.Add($"After Step 1 festival is {Inside.Reads(city, "festival")}; expected true.");
                }
            }
            else
            {
                cuts.Add(Inside.Reads(city, "production_cut"));
            }
        }

        Assert.Equal(["25", "20", "15", "10", "5", "0"], cuts.ToArray());
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // ---- D-046: nothing is saved; the module reads only ----

    /// <summary>A1: "Both events happen and act whether or not the code imports the module": no run is needed for a crisis to cut.</summary>
    [Fact]
    public void A1_a_crisis_acts_without_any_script()
    {
        var city = Inside.Crisis(new CityState());

        Inside.Step(city);

        Assert.Equal("true false 30 false false 0 false false", Inside.State(city));
        Assert.Equal(70, city.Commercial.Capacity, 9);
    }
}
