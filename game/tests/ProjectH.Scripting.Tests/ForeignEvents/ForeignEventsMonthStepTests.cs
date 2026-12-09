using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.NaturalEvents;

namespace ProjectH.Scripting.Tests.ForeignEvents;

// Spec 051 - Foreign events. The month step: the yearly draw and the forecast (W2, AC-3, AC-4, AC-5, AC-20), the phase and
// the prices (W1, AC-6 to AC-8, AC-19), newcomers (M10, AC-9), tourists (V, AC-10, AC-11), a bare CityState (AC-18) and the
// edges of section B the spec states. The module, ScheduleWorldEconomy's argument checks and the constants are in
// ForeignEventsModuleTests.cs.
//
// As the spec says: "'Step' is one CitySimulation.Step with a scripted random source answering every draw with its upper
// limit unless said otherwise (no earthquake, and NORMAL at W2). 'Schedule P' means
// CitySimulation.ScheduleWorldEconomy(city, P) before the Step." The source is spec 049's Draws: it answers the draws a test
// names, by their limits and in the order they are asked, and every other draw with its upper limit; it lists every draw.
// Q3's chance and W2 both draw from 1 to 100, Q3 first: so "the W2 draw at Step 11 answered x" is Answer(1, 100, 100, x) on
// that Step's source (Q3 answered 100: no earthquake).
//
// Before this spec, each Step of a new CityState asked (1, 5), the health demand, then (1, 100), Q3's chance; with chance
// events off, only (1, 5). Measured on the code as it was before this spec.

/// <summary>Spec 051 AC-3 to AC-11, AC-18 to AC-20 and the edges of section B.</summary>
public class ForeignEventsMonthStepTests
{
    private static readonly (int, int) Chance = (1, 100);
    private static readonly (int, int) HealthDemand = (1, 5);

    /// <summary>The draws of one Step of a new CityState before this spec, chance events on.</summary>
    private static readonly (int, int)[] Before = [HealthDemand, Chance];

    /// <summary>The draws of one Step of a new CityState before this spec, chance events off.</summary>
    private static readonly (int, int)[] BeforeOff = [HealthDemand];

    /// <summary>
    /// Restated by spec 052 (B4, B6, its note for the qa-agent): after W2, I2 draws three times from 1 to 100 at the end of
    /// every Step with chance events on (crisis, outbreak, festival); this source answers them 100, so no internal event
    /// starts and every expected value holds. With chance events off I2 draws nothing.
    /// </summary>
    private static readonly (int, int)[] I2 = [Chance, Chance, Chance];

    /// <summary>
    /// Changed by spec 058 (A2, its note for the qa-agent): after I2, W3 draws once from 1 to 100 at the end of every Step
    /// with chance events on and no energy crisis running or announced; this source answers it 100, so no crisis comes and
    /// every expected value holds. With chance events off W3 draws nothing.
    /// </summary>
    private static readonly (int, int)[] W3 = [Chance];

    private static string Show(IEnumerable<(int Min, int Max)> draws) => string.Join(" ", draws.Select(draw => $"({draw.Min}, {draw.Max})"));

    /// <summary>A source whose W2 draw (the second draw from 1 to 100 of the Step) is answered <paramref name="answer"/>; Q3 gets 100.</summary>
    private static Draws W2Answered(int answer) => new Draws().Answer(1, 100, 100, answer);

    /// <summary>Steps <paramref name="city"/> until it has had <paramref name="steps"/> Steps in all, each with a fresh default source, checking after each.</summary>
    private static void StepTo(CityState city, ref int done, int steps, Action<int, Draws>? after = null)
    {
        while (done < steps)
        {
            var draws = new Draws();
            World.Step(city, draws);
            done++;
            after?.Invoke(done, draws);
        }
    }

    private static void PrintsAfter(CityState city, string when, string expected)
        => World.Run(city, $"after {when}", World.PrintAll).ShouldSucceedPrinting(expected);

    // ---- AC-3: the yearly draw and the forecast ----

    [Fact]
    public void AC3_Steps_1_to_10_leave_the_forecast_NORMAL_and_ask_the_draws_of_before()
    {
        var city = new CityState();
        var done = 0;
        var problems = new List<string>();

        StepTo(city, ref done, 10, (step, draws) =>
        {
            if (!draws.Asked.SequenceEqual([.. Before, .. I2, .. W3]))
            {
                problems.Add($"Step {step} asked {draws.Shown}; before this spec it asked {Show(Before)}, then spec 052's I2 {Show(I2)} and spec 058's W3 {Show(W3)}.");
            }

            if (World.Reads(city, "forecast") != "WorldEconomy.NORMAL")
            {
                problems.Add($"After Step {step} forecast is {World.Reads(city, "forecast")}; expected WorldEconomy.NORMAL.");
            }
        });

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC3_Step_11_asks_one_more_draw_from_1_to_100_as_its_last()
    {
        var city = new CityState();
        var done = 0;
        StepTo(city, ref done, 10);

        var draws = W2Answered(1);
        World.Step(city, draws);

        Assert.True(draws.Asked.SequenceEqual([.. Before, Chance, .. I2, .. W3]),
            $"Step 11 asked {draws.Shown}; expected the draws of before, {Show(Before)}, then one more (1, 100), then spec 052's I2 {Show(I2)} and spec 058's W3 {Show(W3)}.");
    }

    [Fact]
    public void AC3_the_Step_11_draw_answered_1_forecasts_a_boom_that_starts_at_Step_12()
    {
        var city = new CityState();
        var done = 0;
        StepTo(city, ref done, 10);

        World.Step(city, W2Answered(1));
        Assert.Equal("WorldEconomy.NORMAL WorldEconomy.BOOM 100", $"{World.PhaseAndForecast(city)} {World.Reads(city, "price_factor")}");

        World.Step(city);
        PrintsAfter(city, "Step 12", World.Boom);
    }

    [Fact]
    public void AC3_the_boom_holds_through_Step_22_and_no_extra_draw_is_asked()
    {
        var city = new CityState();
        var done = 0;
        StepTo(city, ref done, 10);
        World.Step(city, W2Answered(1));
        done++;
        var problems = new List<string>();

        StepTo(city, ref done, 22, (step, draws) =>
        {
            if (!draws.Asked.SequenceEqual([.. Before, .. I2, .. W3]))
            {
                problems.Add($"Step {step} asked {draws.Shown}; expected {Show(Before)} {Show(I2)} (spec 052's I2, then spec 058's W3 last).");
            }

            if (World.Printed(city) != World.Boom)
            {
                problems.Add($"After Step {step} the print gives {World.Printed(city)}; expected {World.Boom}.");
            }
        });

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC3_Step_23_draws_again_and_answered_100_the_world_is_NORMAL_again_from_Step_24()
    {
        var city = new CityState();
        var done = 0;
        StepTo(city, ref done, 10);
        World.Step(city, W2Answered(1));
        done++;
        StepTo(city, ref done, 22);

        var draws = W2Answered(100);
        World.Step(city, draws);
        Assert.True(draws.Asked.SequenceEqual([.. Before, Chance, .. I2, .. W3]), $"Step 23 asked {draws.Shown}; expected {Show(Before)} (1, 100) {Show(I2)} (spec 052's I2, then spec 058's W3 last).");
        Assert.Equal("WorldEconomy.BOOM WorldEconomy.NORMAL", World.PhaseAndForecast(city));

        World.Step(city);
        PrintsAfter(city, "Step 24", World.Normal);
    }

    /// <summary>B4: "at steps 11, 23, 35 and so on" - and only there: Steps 24 to 36 ask the extra draw only at 35.</summary>
    [Fact]
    public void AC3_B4_the_draw_comes_again_at_Step_35_and_at_no_Step_between()
    {
        var city = new CityState();
        var done = 0;
        var extra = new List<int>();

        StepTo(city, ref done, 36, (step, draws) =>
        {
            if (draws.Count(1, 100) == 2 + I2.Length + W3.Length) // restated by spec 052: every Step with chance events on also asks I2's three; changed by spec 058: and W3's one
            {
                extra.Add(step);
            }
        });

        Assert.Equal([11, 23, 35], extra.ToArray());
    }

    /// <summary>B6: W2 "comes after every other draw (the emergency ticks, Q1, M2, Q3)": with Q3 answered 1 it follows the strength draw.</summary>
    [Fact]
    public void AC3_B6_W2_comes_after_Q3s_strength_draw()
    {
        var city = new CityState();
        var done = 0;
        StepTo(city, ref done, 10);

        var draws = new Draws().Answer(1, 100, 1, 1).Answer(1, 3, 2);
        World.Step(city, draws);

        Assert.True(draws.Asked.SequenceEqual([HealthDemand, Chance, (1, 3), Chance, .. I2, .. W3]), // restated by spec 052 (B6): I2 after W2
            $"Step 11 asked {draws.Shown}; expected (1, 5) (1, 100) (1, 3) (1, 100): Q3's chance and strength, then W2.");
        Assert.Equal("WorldEconomy.NORMAL WorldEconomy.BOOM", World.PhaseAndForecast(city));
        Assert.True(city.NaturalEvents.EarthquakeForecast, "Setup: Q3 answered 1 forecasts no earthquake.");
    }

    // ---- AC-4: the ranges ----

    [Theory]
    [InlineData(1, "WorldEconomy.BOOM")]
    [InlineData(25, "WorldEconomy.BOOM")]
    [InlineData(26, "WorldEconomy.RECESSION")]
    [InlineData(50, "WorldEconomy.RECESSION")]
    [InlineData(51, "WorldEconomy.NORMAL")]
    [InlineData(100, "WorldEconomy.NORMAL")]
    public void AC4_the_Step_11_draw_gives_its_phase(int answer, string forecast)
    {
        var city = new CityState();
        var done = 0;
        StepTo(city, ref done, 10);

        World.Step(city, W2Answered(answer));

        Assert.Equal($"WorldEconomy.NORMAL {forecast}", World.PhaseAndForecast(city));
    }

    /// <summary>B4: "The drawn phase can be the same as the current one."</summary>
    [Fact]
    public void AC4_B4_a_boom_drawn_in_a_boom_keeps_the_boom_for_another_year()
    {
        var city = World.Schedule(new CityState(), WorldEconomy.Boom);
        var done = 0;
        StepTo(city, ref done, 10);

        World.Step(city, W2Answered(10));
        Assert.Equal("WorldEconomy.BOOM WorldEconomy.BOOM", World.PhaseAndForecast(city));
        done++;

        StepTo(city, ref done, 22);
        PrintsAfter(city, "Step 22", World.Boom);
    }

    // ---- AC-5: the host ----

    [Fact]
    public void AC5_a_recession_scheduled_before_Step_1_applies_at_Step_1_and_holds_to_Step_10()
    {
        var city = World.Schedule(new CityState(), WorldEconomy.Recession);
        var done = 0;
        var problems = new List<string>();

        StepTo(city, ref done, 10, (step, _) =>
        {
            if (World.Printed(city) != World.Recession)
            {
                problems.Add($"After Step {step} the print gives {World.Printed(city)}; expected {World.Recession}.");
            }
        });
        PrintsAfter(city, "Step 1 to 10", World.Recession);

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC5_the_scheduled_recession_ends_at_the_yearly_change()
    {
        var city = World.Schedule(new CityState(), WorldEconomy.Recession);
        var done = 0;
        StepTo(city, ref done, 10);

        World.Step(city, W2Answered(100));
        Assert.Equal("WorldEconomy.RECESSION WorldEconomy.NORMAL", World.PhaseAndForecast(city));

        World.Step(city);
        PrintsAfter(city, "Step 12", World.Normal);
    }

    /// <summary>B5: "it then holds until the next yearly change" - a phase scheduled before Step 5 holds to Step 11, not 12 Steps.</summary>
    [Fact]
    public void AC5_B5_a_phase_scheduled_mid_year_holds_only_until_the_yearly_change()
    {
        var city = new CityState();
        var done = 0;
        StepTo(city, ref done, 4);

        World.Schedule(city, WorldEconomy.Boom);
        StepTo(city, ref done, 10);
        PrintsAfter(city, "Step 10", World.Boom);

        World.Step(city, W2Answered(100));
        World.Step(city);
        PrintsAfter(city, "Step 12", World.Normal);
    }

    /// <summary>B5: the host sets the forecast, so a schedule made after Step 11's draw replaces the drawn phase.</summary>
    [Fact]
    public void AC5_B5_a_schedule_after_the_yearly_draw_replaces_the_drawn_phase()
    {
        var city = new CityState();
        var done = 0;
        StepTo(city, ref done, 10);
        World.Step(city, W2Answered(1));

        World.Schedule(city, WorldEconomy.Recession);
        World.Step(city);

        PrintsAfter(city, "Step 12", World.Recession);
    }

    /// <summary>B4: "forecast becomes world_economy" at every W2: a schedule applies once, then the forecast follows the phase.</summary>
    [Fact]
    public void AC5_B4_after_the_scheduled_phase_applies_the_forecast_is_the_phase()
    {
        var city = World.Schedule(new CityState(), WorldEconomy.Boom);

        World.Step(city);

        Assert.Equal("WorldEconomy.BOOM WorldEconomy.BOOM", World.PhaseAndForecast(city));
    }

    // ---- AC-6: the prices ----

    [Fact]
    public void AC6_in_a_boom_the_five_prices_are_their_starts_times_1_3()
        => Assert.Equal("19.5 6.5 65 156 390", World.Prices(World.Step(World.Schedule(new CityState(), WorldEconomy.Boom))));

    [Fact]
    public void AC6_in_a_recession_then_normal_the_prices_are_their_starts_times_0_7_then_their_starts()
    {
        var city = World.Step(World.Schedule(new CityState(), WorldEconomy.Recession));
        Assert.Equal("10.5 3.5 35 84 210", World.Prices(city));

        World.Step(World.Schedule(city, WorldEconomy.Normal));
        Assert.Equal("15 5 50 120 300", World.Prices(city));
    }

    [Fact]
    public void AC6_a_script_reads_the_prices_of_the_phase_on_Economy()
    {
        var city = World.Step(World.Schedule(new CityState(), WorldEconomy.Boom));

        Script.Run(Script.Listing("import Economy",
                    "print(Economy.utility_import_price, Economy.utility_export_price, Economy.basic_export_price, Economy.intermediate_export_price, Economy.high_tech_export_price)"),
                City.Options(city), "051 AC-6 script")
            .ShouldSucceedPrinting("19.5 6.5 65 156 390");
    }

    /// <summary>B1, D-178: "a price set by hand ... holds only until the next W1": every price is worked out at every Step.</summary>
    [Fact]
    public void AC6_B1_prices_set_by_hand_are_replaced_at_the_next_Step()
    {
        var city = City.Make(c =>
        {
            c.Economy.UtilityImportPrice = 30;
            c.Economy.UtilityExportPrice = 8;
            c.Economy.BasicExportPrice = 60;
            c.Economy.IntermediateExportPrice = 100;
            c.Economy.HighTechExportPrice = 400;
        });

        World.Step(city);

        Assert.Equal("15 5 50 120 300", World.Prices(city));
    }

    /// <summary>B1: "Prices change only at W1": a Step in the same phase leaves them; nothing else moves them between Steps.</summary>
    [Fact]
    public void AC6_B1_the_prices_hold_through_the_phase()
    {
        var city = World.Schedule(new CityState(), WorldEconomy.Recession);

        for (var step = 1; step <= 5; step++)
        {
            World.Step(city);
            Assert.Equal("10.5 3.5 35 84 210", World.Prices(city));
        }
    }

    // ---- AC-7: industry exports ----

    /// <summary>
    /// Spec 050 AC-5's city: 60 people in 12 houses, AdvancedEducated 60, one workshop of each tier with 20 workers, no shops, Growth 0.
    /// Changed by spec 061 (its "At RED" decision): 75 people in 15 houses, the 15 children at NONE and the 60 adults at ADVANCED.
    /// </summary>
    private static CityState Ac7City() => City.Make(city =>
    {
        city.Population.Count = 75;
        city.Population.Growth = 0;
        city.Housing.BuildingCount = 15;
        city.Education.Uneducated = 15;
        city.Education.AdvancedEducated = 60;
        city.Industry.BuildingCount = 1;
        city.Industry.Jobs = 20;
        city.Industry.IntermediateBuildingCount = 1;
        city.Industry.IntermediateJobs = 20;
        city.Industry.HighTechBuildingCount = 1;
        city.Industry.HighTechJobs = 20;
    });

    [Theory]
    [InlineData(WorldEconomy.Recession, "20 15300")]
    [InlineData(WorldEconomy.Boom, "20 18900")]
    [InlineData(null, "20 17100")]
    public void AC7_high_tech_exports_are_paid_at_the_phases_price(WorldEconomy? phase, string expected)
    {
        var city = Ac7City();
        if (phase is WorldEconomy scheduled)
        {
            World.Schedule(city, scheduled);
        }

        Utility.OrderConsumption(city);
        World.Step(city);

        Assert.Equal(expected, Tiers(city));
    }

    /// <summary>What a script reads: Industry.exported(IndustryTier.HIGH_TECH) and Industry.revenue.</summary>
    private static string Tiers(CityState city)
    {
        var outcome = Script.Run(Script.Listing("import Industry", "print(Industry.exported(IndustryTier.HIGH_TECH), Industry.revenue)"),
            City.Options(city), "051 AC-7 read");
        outcome.ShouldSucceed();
        return outcome.Printed.Single();
    }

    /// <summary>B1 with spec 050 D1: the stock a shop exports is paid at each tier's price of the phase (20, 50 and 10 goods).</summary>
    [Theory]
    [InlineData(WorldEconomy.Recession, 7000)]
    [InlineData(WorldEconomy.Boom, 13000)]
    [InlineData(WorldEconomy.Normal, 10000)]
    public void AC7_B1_shop_stock_exported_is_paid_at_each_tiers_price_of_the_phase(WorldEconomy phase, double revenue)
    {
        var city = World.Schedule(City.Make(c =>
        {
            c.Commercial.BuildingCount = 1;
            c.Commercial.Stock = 320;
            c.Commercial.IntermediateStock = 350;
            c.Commercial.HighTechStock = 310;
        }), phase);

        Utility.OrderConsumption(city);
        World.Step(city);

        Assert.Equal("20 50 10", $"{city.Industry.Exported} {city.Industry.IntermediateExported} {city.Industry.HighTechExported}");
        Assert.Equal(revenue, city.Industry.Revenue, 6);
    }

    // ---- AC-8: utility ----

    /// <summary>AC-8: a city with 1 utility plant, nothing else, SurplusMode.SELL set by the host.</summary>
    private static CityState PlantCity() => City.Make(c =>
    {
        c.Utilities.PlantCount = 1;
        c.Utilities.SurplusMode = SurplusMode.Sell;
    });

    private static string Sold(CityState city)
    {
        var outcome = Script.Run(Script.Listing("import Utilities", "print(Utilities.exported, Utilities.export_revenue)"),
            City.Options(city), "051 AC-8 read");
        outcome.ShouldSucceed();
        return outcome.Printed.Single();
    }

    [Theory]
    [InlineData(null, "20 100")]
    [InlineData(WorldEconomy.Boom, "20 130")]
    [InlineData(WorldEconomy.Recession, "20 70")]
    public void AC8_surplus_utility_is_sold_at_the_phases_export_price(WorldEconomy? phase, string expected)
    {
        var city = PlantCity();
        if (phase is WorldEconomy scheduled)
        {
            World.Schedule(city, scheduled);
        }

        World.Step(city);

        Assert.Equal(expected, Sold(city));
    }

    [Fact]
    public void AC8_after_a_recession_Step_buy_10_pays_105()
    {
        var city = World.Step(World.Schedule(PlantCity(), WorldEconomy.Recession));
        city.Economy.Budget = 10000;

        Script.Run(Script.Listing("import Utilities", "print(Utilities.buy(10))"), City.Options(city), "051 AC-8 buy")
            .ShouldSucceedPrinting("true");

        Assert.Equal(9895, city.Economy.Budget, 6);
    }

    /// <summary>B1: "E ... uses the new phase": a city with no plant buys the missing 20 units by itself at the phase's import price.</summary>
    [Theory]
    [InlineData(WorldEconomy.Recession, 210)]
    [InlineData(WorldEconomy.Boom, 390)]
    [InlineData(WorldEconomy.Normal, 300)]
    public void AC8_B1_the_utility_cover_is_paid_at_the_phases_import_price(WorldEconomy phase, double cover)
    {
        CityState Make(double ordered) => World.Schedule(City.Make(c =>
        {
            c.Housing.BuildingCount = 20;
            c.Utilities.Ordered = ordered;
            c.Economy.UtilityImportPrice = 30; // set by hand: replaced at W1, before E (D-178)
            c.Economy.Budget = 1000;
        }), phase);

        var covered = World.Step(Make(0));
        var ordered = World.Step(Make(20));

        Assert.Equal(20, covered.Utilities.Imported, 6);
        Assert.Equal(cover, covered.Economy.Expenses - ordered.Economy.Expenses, 6);
    }

    // ---- AC-9: newcomers ----

    /// <summary>AC-9: 0 people, 1 house, budget 0.</summary>
    private static CityState OneHouse() => City.Make(c =>
    {
        c.Population.Count = 0;
        c.Housing.BuildingCount = 1;
        c.Economy.Budget = 0;
    });

    [Theory]
    [InlineData(null, "5")]
    [InlineData(WorldEconomy.Boom, "4")]
    [InlineData(WorldEconomy.Recession, "7")]
    public void AC9_growth_is_the_immigrants_of_the_phase(WorldEconomy? phase, string growth)
    {
        var city = OneHouse();
        if (phase is WorldEconomy scheduled)
        {
            World.Schedule(city, scheduled);
        }

        World.Step(city);

        Assert.Equal(growth, CityModules.ReadText(city, "Population", "growth"));
    }

    [Fact]
    public void AC9_M1_in_a_recession_7_want_to_come_and_5_find_places()
    {
        var city = World.Step(World.Schedule(OneHouse(), WorldEconomy.Recession));

        World.Step(city);

        Assert.Equal("5", CityModules.ReadText(city, "Population", "count"));
    }

    /// <summary>B2: "everything else unchanged": the mood term is added to the immigrants (spec 019's M10 with Settlers replaced).</summary>
    [Theory]
    [InlineData(WorldEconomy.Boom, -1)]
    [InlineData(WorldEconomy.Normal, 0)]
    [InlineData(WorldEconomy.Recession, 2)]
    public void AC9_B2_the_immigrants_take_the_place_of_Settlers_beside_the_mood_term(WorldEconomy phase, int fromSettlers)
    {
        City100 Make() => new(City.Make(c =>
        {
            c.Population.Count = 100;
            c.Population.Growth = 0;
            c.Housing.BuildingCount = 20;
            c.Economy.Budget = 10000;
        }));

        var normal = Make().Stepped(null);
        var city = Make().Stepped(phase);

        Assert.Equal(normal.Population.Growth + fromSettlers, city.Population.Growth);
    }

    private sealed record City100(CityState City)
    {
        public CityState Stepped(WorldEconomy? phase)
        {
            if (phase is WorldEconomy scheduled)
            {
                World.Schedule(City, scheduled);
            }

            Utility.OrderConsumption(City);
            return World.Step(City);
        }
    }

    // ---- AC-10, AC-11: tourists ----

    /// <summary>Spec 049 AC-18's city: 0 people, 0 houses, 2 attractions and the hotels on the grid, Utilities.Ordered set before the Step.</summary>
    private static CityState TouristCity(int hotels = 2)
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 0;
            c.Population.Growth = 0;
            c.Economy.Budget = 10000;
            c.Tourism.BuildingCount = 2;
            c.Tourism.HotelCount = hotels;
        });
        city.Grid.Sync(city);
        return city;
    }

    private static string Tourists(CityState city)
        => $"attraction {city.Tourism.AttractionTourists} potential {city.Tourism.PotentialTourists} tourists {city.Tourism.Tourists}";

    [Theory]
    [InlineData(null, "attraction 30 potential 30 tourists 30")]
    [InlineData(WorldEconomy.Boom, "attraction 30 potential 39 tourists 39")]
    [InlineData(WorldEconomy.Recession, "attraction 30 potential 21 tourists 21")]
    public void AC10_the_tourists_who_want_to_come_follow_the_tourism_factor(WorldEconomy? phase, string expected)
    {
        var city = TouristCity();
        if (phase is WorldEconomy scheduled)
        {
            World.Schedule(city, scheduled);
        }

        city.Utilities.Ordered = 14;
        World.Step(city);

        Assert.Equal(expected, Tourists(city));
    }

    [Fact]
    public void AC10_in_a_boom_with_1_hotel_39_want_to_come_and_20_find_beds()
    {
        var city = World.Schedule(TouristCity(hotels: 1), WorldEconomy.Boom);

        city.Utilities.Ordered = 11;
        World.Step(city);

        Assert.Equal("potential 39 tourists 20", $"potential {city.Tourism.PotentialTourists} tourists {city.Tourism.Tourists}");
    }

    [Fact]
    public void AC10_a_script_reads_the_tourists_of_the_phase()
    {
        var city = World.Schedule(TouristCity(), WorldEconomy.Boom);
        city.Utilities.Ordered = 14;
        World.Step(city);

        Script.Run(Script.Listing("import Tourism", "print(Tourism.attraction_tourists, Tourism.potential_tourists, Tourism.tourists)"),
                City.Options(city), "051 AC-10 script")
            .ShouldSucceedPrinting("30 39 39");
    }

    /// <summary>
    /// B3: "day visitors = floor(organic_tourists x tourism_factor / 100) and overnight = floor((paid + attraction) x
    /// tourism_factor / 100)", each floored on its own; organic_tourists still shows the unscaled source. 1 attraction (15
    /// tourists) and 1 hotel; the people bring the day visitors. Each case's expected value is worked from the unscaled
    /// organic count the Step reports, so the floors are checked group by group.
    /// </summary>
    [Theory]
    [InlineData(WorldEconomy.Boom, 130)]
    [InlineData(WorldEconomy.Recession, 70)]
    public void AC10_B3_day_visitors_and_overnight_tourists_are_scaled_and_floored_separately(WorldEconomy phase, int factor)
    {
        CityState Make() => City.Make(c =>
        {
            c.Population.Count = 150;
            c.Population.Growth = 0;
            c.Housing.BuildingCount = 30;
            c.Economy.Budget = 10000;
            c.Tourism.BuildingCount = 1;
            c.Tourism.HotelCount = 1;
        });

        var plain = Make();
        plain.Grid.Sync(plain);
        Utility.OrderConsumption(plain);
        World.Step(plain);

        var city = Make();
        city.Grid.Sync(city);
        World.Schedule(city, phase);
        Utility.OrderConsumption(city);
        World.Step(city);

        var organic = plain.Tourism.OrganicTourists;
        Assert.True(organic > 0 && plain.Tourism.AttractionTourists == 15,
            $"Setup: the city draws {organic} day visitors and {plain.Tourism.AttractionTourists} attraction tourists; the test needs some and 15.");
        var dayVisitors = organic * factor / 100;
        var overnight = 15 * factor / 100;
        Assert.Equal(
            $"organic {organic} attraction 15 potential {dayVisitors + overnight} tourists {dayVisitors + Math.Min(overnight, plain.Tourism.Beds)}",
            $"organic {city.Tourism.OrganicTourists} attraction {city.Tourism.AttractionTourists} potential {city.Tourism.PotentialTourists} tourists {city.Tourism.Tourists}");
    }

    /// <summary>B3: "paid_tourists ... still show the unscaled sources": a campaign's 10 tourists a month, in a recession.</summary>
    [Fact]
    public void AC10_B3_paid_tourists_still_show_the_campaigns_unscaled_share()
    {
        var city = TouristCity();
        city.Tourism.Campaigns.Add(new TourismCampaign { TouristsPerMonth = 10, MonthsLeft = 6 });
        World.Schedule(city, WorldEconomy.Recession);
        city.Utilities.Ordered = 14;

        World.Step(city);

        Assert.Equal("paid 10 attraction 30 potential 28 tourists 28",
            $"paid {city.Tourism.PaidTourists} attraction {city.Tourism.AttractionTourists} potential {city.Tourism.PotentialTourists} tourists {city.Tourism.Tourists}");
    }

    [Fact]
    public void AC11_a_recession_and_an_earthquake_of_strength_2_leave_10_of_the_30()
    {
        var city = World.Schedule(TouristCity(), WorldEconomy.Recession);
        CitySimulation.ScheduleEarthquake(city, 2);

        city.Utilities.Ordered = 14;
        World.Step(city);

        Assert.Equal(10, city.Tourism.PotentialTourists);
    }

    /// <summary>AC-11's note: "with strength 1 it would be 15" (21 cut by 25 %, floor).</summary>
    [Fact]
    public void AC11_with_strength_1_the_cut_leaves_15()
    {
        var city = World.Schedule(TouristCity(), WorldEconomy.Recession);
        CitySimulation.ScheduleEarthquake(city, 1);

        city.Utilities.Ordered = 14;
        World.Step(city);

        Assert.Equal(15, city.Tourism.PotentialTourists);
    }

    // ---- AC-18: a bare CityState ----

    /// <summary>AC-18, D-178: a bare CityState starts its utility prices at 0 and reads 15 and 5 after its first Step.</summary>
    [Fact]
    public void AC18_a_bare_CityState_reads_utility_prices_0_then_15_and_5_after_its_first_Step()
    {
        var city = new CityState();
        Assert.Equal("0 0 50 120 300", World.Prices(city));

        World.Step(city);

        Assert.Equal("15 5 50 120 300", World.Prices(city));
    }

    /// <summary>AC-18: "from its first Step it pays its utility cover at 15 a unit": 20 houses, no plant, nothing ordered: 100 + 300.</summary>
    [Fact]
    public void AC18_a_bare_CityState_pays_its_first_cover_at_15_a_unit()
    {
        var city = City.Make(c =>
        {
            c.Housing.BuildingCount = 20;
            c.Economy.Budget = 10000;
        });

        World.Step(city);

        Assert.Equal("expenses 400 budget 9600", string.Create(CultureInfo.InvariantCulture, $"expenses {city.Economy.Expenses} budget {city.Economy.Budget}"));
    }

    /// <summary>AC-18: "and sells surplus at 5": 20 houses and 2 plants, SELL: 20 units sold, 100 of income.</summary>
    [Fact]
    public void AC18_a_bare_CityState_sells_its_first_surplus_at_5_a_unit()
    {
        var city = City.Make(c =>
        {
            c.Housing.BuildingCount = 20;
            c.Utilities.PlantCount = 2;
            c.Utilities.SurplusMode = SurplusMode.Sell;
        });

        World.Step(city);

        Assert.Equal("exported 20 revenue 100 income 100",
            string.Create(CultureInfo.InvariantCulture, $"exported {city.Utilities.Exported} revenue {city.Utilities.ExportRevenue} income {city.Economy.Income}"));
    }

    /// <summary>AC-18: in NORMAL, a city whose prices start at their Tuning values (as the City node's) keeps them.</summary>
    [Fact]
    public void AC18_in_NORMAL_a_city_with_the_starting_prices_keeps_them()
    {
        var city = new CityState();
        city.Economy.UseStartingUtilityPrices();

        for (var step = 1; step <= 3; step++)
        {
            World.Step(city);
        }

        Assert.Equal("15 5 50 120 300", World.Prices(city));
        PrintsAfter(city, "3 Steps", World.Normal);
    }

    // ---- AC-19: Charts ----

    [Fact]
    public void AC19_the_Charts_record_reads_the_prices_of_the_boom()
    {
        var city = World.Step(World.Schedule(new CityState(), WorldEconomy.Boom));

        city.History.Record(city, 2100, 2);

        Assert.Equal("65 156 390 19.5 6.5", string.Join(" ", new[]
        {
            "Economy.basic_export_price", "Economy.intermediate_export_price", "Economy.high_tech_export_price",
            "Economy.utility_import_price", "Economy.utility_export_price",
        }.Select(key => city.History.Series(key).Single().ToString(CultureInfo.InvariantCulture))));
    }

    // ---- AC-20: chance events off ----

    [Fact]
    public void AC20_with_chance_events_off_Steps_1_to_24_ask_the_draws_of_before_and_the_forecast_stays_NORMAL()
    {
        var city = City.Make(c => c.ChanceEventsOn = false);
        var problems = new List<string>();

        for (var step = 1; step <= 24; step++)
        {
            var draws = new Draws().Answer(1, 100, 1, 1, 1).Answer(1, 3, 1);
            World.Step(city, draws);
            if (!draws.Asked.SequenceEqual(BeforeOff))
            {
                problems.Add($"Step {step} asked {draws.Shown}; before this spec it asked {Show(BeforeOff)}.");
            }

            if (World.Reads(city, "forecast") != "WorldEconomy.NORMAL")
            {
                problems.Add($"After Step {step} forecast is {World.Reads(city, "forecast")}; expected WorldEconomy.NORMAL.");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC20_with_chance_events_off_a_scheduled_recession_applies_and_ends_at_Step_12_without_a_draw()
    {
        var city = World.Schedule(City.Make(c => c.ChanceEventsOn = false), WorldEconomy.Recession);

        World.Step(city);
        PrintsAfter(city, "Step 1", World.Recession);

        var done = 1;
        StepTo(city, ref done, 10);
        var draws = new Draws().Answer(1, 100, 1, 1);
        World.Step(city, draws);
        Assert.Equal(0, draws.Count(1, 100));
        Assert.Equal("WorldEconomy.RECESSION WorldEconomy.NORMAL", World.PhaseAndForecast(city));

        World.Step(city);
        PrintsAfter(city, "Step 12", World.Normal);
    }

    /// <summary>B4: with chance events off "the count still rises": turned back on, the draw comes at Step 23 as usual.</summary>
    [Fact]
    public void AC20_B4_with_chance_events_off_the_count_still_rises()
    {
        var city = City.Make(c => c.ChanceEventsOn = false);
        var done = 0;
        StepTo(city, ref done, 12);
        city.ChanceEventsOn = true;
        var extra = new List<int>();

        StepTo(city, ref done, 24, (step, draws) =>
        {
            if (draws.Count(1, 100) == 2 + I2.Length + W3.Length) // restated by spec 052: every Step with chance events on also asks I2's three; changed by spec 058: and W3's one
            {
                extra.Add(step);
            }
        });

        Assert.Equal([23], extra.ToArray());
    }

    // ---- B1: W1 is the first item ----

    /// <summary>
    /// B1: W1 comes "before E and every other item": the phase scheduled for this Step already sets the growth forecast of M10
    /// and the tourists of V in the same Step (AC-9, AC-10), and the phase's prices are those E and M7 pay (AC-7, AC-8). Here:
    /// ForeignEvents' values themselves are those of the phase right after the Step that applies it.
    /// </summary>
    [Fact]
    public void B1_the_Step_that_applies_a_phase_reads_it_everywhere()
    {
        var city = World.Schedule(TouristCity(), WorldEconomy.Boom);
        city.Utilities.Ordered = 14;

        World.Step(city);

        Assert.Equal($"{World.Boom} growth 4 potential 39 import 19.5",
            string.Create(CultureInfo.InvariantCulture, $"{World.Printed(city)} growth {city.Population.Growth} potential {city.Tourism.PotentialTourists} import {city.Economy.UtilityImportPrice}"));
    }
}
