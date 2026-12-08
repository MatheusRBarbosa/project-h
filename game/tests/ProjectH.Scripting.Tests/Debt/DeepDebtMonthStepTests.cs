using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Emergency;

namespace ProjectH.Scripting.Tests.Debt;

// Spec 068 - Deep-debt failure: a city whose budget ends 6 months in a row below -5000 fails, and the player can study why
// and start a new city. The Scripting criteria of the month step (AC-2 to AC-8, with the edges of A3 and A4) are here; the
// constants, state, script view, texts and source scans (AC-1, AC-9 to AC-12, AC-14) in DeepDebtModuleTests.cs; the
// stopped clock (AC-13) in GameClockStopTests.cs; the game (AC-15 to AC-21) in Game/DeepDebtGameTests.cs
// (game/tests/godot/spec068_deep_debt.gd).
//
// As the spec says: "Scripting, with new CityState() unless said otherwise and chance events off (D-171). Step is one
// CitySimulation.Step." Where a criterion says "with chance events on" (AC-7, AC-8) the test says so.
//
// Earlier tests restated by this spec (the two new Economy variables, last, after high_tech_export_price):
// - spec 006/007 ModuleDescriptionTests (M1's Economy row);
// - spec 009 DescriptionsTests.TableD (the two A5 rows);
// - spec 035 UtilitiesCodeAssistTests.AC23 (the offers after Economy.: 17 variables);
// - spec 050 IndustryTiersModuleTests.AC1 (Economy's variables);
// - the Godot checks of spec 007 (Modules panel rows), spec 011 (the sandbox's Economy box, the editor on its own);
// listed in Game/DeepDebtGameTests.cs.

/// <summary>Helpers shared by the spec 068 tests.</summary>
internal static class Debt
{
    /// <summary>Table of A1, written here from the spec so the tests do not read the values under test.</summary>
    public const double DebtLimit = -5000;
    public const int DebtFailMonths = 6;

    /// <summary>A bare CityState with chance events off and the given budget.</summary>
    public static CityState Bare(double budget)
    {
        var city = new CityState { ChanceEventsOn = false };
        city.Economy.Budget = budget;
        return city;
    }

    /// <summary>
    /// AC-6: the City stage's starting values (as spec 054's starting city, but happiness 50, spec 055), chance events off:
    /// the City node of CityStage.tscn (100 people, growth 1, happiness 50, budget 10000, income 10, expenses 5, the four tax
    /// rates at 5, the starting utility prices, housing demand 10, 20 houses).
    /// </summary>
    public static CityState StartingCity()
    {
        var city = new CityState { ChanceEventsOn = false };
        city.Population.Count = 100;
        city.Population.Growth = 1;
        city.Population.Happiness = 50;
        city.Economy.Budget = 10000;
        city.Economy.Income = 10;
        city.Economy.Expenses = 5;
        city.Economy.HousingTaxRate = 5;
        city.Economy.CommercialTaxRate = 5;
        city.Economy.IndustryTaxRate = 5;
        city.Economy.OfficeTaxRate = 5;
        city.Economy.UseStartingUtilityPrices();
        city.Housing.Demand = 10;
        city.Housing.BuildingCount = 20;
        return city;
    }

    /// <summary>"Step": one CitySimulation.Step, with <paramref name="random"/> or a source answering every draw with its lowest value.</summary>
    public static void Step(CityState city, int times = 1, IRandomSource? random = null)
    {
        var simulation = new CitySimulation(random ?? new Lowest());
        for (var i = 0; i < times; i++)
        {
            simulation.Step(city);
        }
    }

    /// <summary>DebtMonths and Failed, as "months failed".</summary>
    public static string Count(CityState city) => $"{city.Economy.DebtMonths} {(city.Economy.Failed ? "failed" : "not failed")}";

    /// <summary>Everything a step could change: every variable of every module as a script reads it, the grid, the patient
    /// lists and the incidents (spec 042's snapshot), plus the two host-only values of A2.</summary>
    public static string Everything(CityState city)
        => string.Join("\n",
            FireClock.Everything(city),
            $"DebtMonths = {city.Economy.DebtMonths}",
            $"Failed = {city.Economy.Failed}",
            $"Income = {city.Economy.Income.ToString(CultureInfo.InvariantCulture)}",
            $"Expenses = {city.Economy.Expenses.ToString(CultureInfo.InvariantCulture)}");

    /// <summary>A source that answers every draw with its lowest value.</summary>
    public sealed class Lowest : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => minInclusive;
    }

    /// <summary>A7: "a source that throws on any draw is never called". It also records that it was called.</summary>
    public sealed class NoDraws : IRandomSource
    {
        public int Calls { get; private set; }

        public int Next(int minInclusive, int maxInclusive)
        {
            Calls++;
            throw new InvalidOperationException($"Spec 068 A4: a failed city draws nothing, but the step drew from {minInclusive} to {maxInclusive}.");
        }
    }

    /// <summary>A source that answers every draw with its upper limit and records every draw, in order.</summary>
    public sealed class Recording : IRandomSource
    {
        public List<(int Min, int Max)> Asked { get; } = [];

        public int Next(int minInclusive, int maxInclusive)
        {
            Asked.Add((minInclusive, maxInclusive));
            return maxInclusive;
        }

        public string Shown => string.Join(" ", Asked.Select(draw => $"({draw.Min}, {draw.Max})"));
    }
}

/// <summary>Spec 068 AC-2 to AC-8 and the edges of A3 and A4.</summary>
public class DeepDebtMonthStepTests
{
    // ---- AC-2 ----

    [Fact]
    public void AC2_a_bare_city_at_minus_6000_keeps_its_budget_and_fails_at_the_6th_step()
    {
        var city = Debt.Bare(-6000);
        var seen = new List<string>();
        for (var step = 1; step <= 6; step++)
        {
            Debt.Step(city);
            seen.Add($"step {step}: budget {city.Economy.Budget.ToString(CultureInfo.InvariantCulture)}, {Debt.Count(city)}");
        }

        Assert.Equal(
            [
                "step 1: budget -6000, 1 not failed",
                "step 2: budget -6000, 2 not failed",
                "step 3: budget -6000, 3 not failed",
                "step 4: budget -6000, 4 not failed",
                "step 5: budget -6000, 5 not failed",
                "step 6: budget -6000, 6 failed",
            ],
            seen);
    }

    // ---- AC-3 ----

    [Theory]
    [InlineData(-5000, 0)]
    [InlineData(-5000.01, 1)]
    public void AC3_only_a_budget_strictly_below_the_line_counts(double budget, int months)
    {
        var city = Debt.Bare(budget);

        Debt.Step(city);

        Assert.Equal($"{months} not failed", Debt.Count(city));
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_a_month_at_or_above_the_line_puts_the_count_back_to_0_and_it_starts_again_from_1()
    {
        var city = Debt.Bare(-6000);
        Debt.Step(city, 3);
        Assert.Equal("3 not failed", Debt.Count(city));

        city.Economy.Budget = -4000;
        Debt.Step(city);
        Assert.Equal("0 not failed", Debt.Count(city));

        city.Economy.Budget = -6000;
        Debt.Step(city);
        Assert.Equal("1 not failed", Debt.Count(city));
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_DebtMonths_changes_only_at_item_B_of_a_step()
    {
        var city = FireClock.CityT(city =>
        {
            city.Economy.Budget = -6000;
            city.Economy.DebtMonths = 3;
        });
        city.ChanceEventsOn = false;
        var simulation = new CitySimulation(new Debt.Lowest());

        city.Economy.Budget = -9000;
        Assert.Equal("3 not failed", Debt.Count(city));
        city.Economy.Budget = 100;
        Assert.Equal("3 not failed", Debt.Count(city));
        city.Economy.Budget = -6000;

        Script.Run(
                Script.Listing("import Economy", "import Housing", "Economy.set_tax_rate(TaxType.HOUSING, 8)", "print(Housing.expand())"),
                City.Options(city),
                "068 AC-5")
            .ShouldSucceedPrinting("false");
        Assert.Equal("3 not failed", Debt.Count(city));

        simulation.Advance(city, 9.5);
        Assert.Equal("3 not failed", Debt.Count(city));

        simulation.Step(city);
        Assert.Equal("4 not failed", Debt.Count(city));
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_the_starting_city_falls_300_a_month_and_fails_at_step_56_September_2104()
    {
        var city = Debt.StartingCity();
        var seen = new List<string>();
        for (var step = 1; step <= 56; step++)
        {
            Debt.Step(city);
            if (step is 50 or 51 or 55 or 56)
            {
                seen.Add($"after {step}: budget {city.Economy.Budget.ToString(CultureInfo.InvariantCulture)}, {Debt.Count(city)}");
            }
        }

        Assert.Equal(
            [
                "after 50: budget -5000, 0 not failed",
                "after 51: budget -5300, 1 not failed",
                "after 55: budget -6500, 5 not failed",
                "after 56: budget -6800, 6 failed",
            ],
            seen);
        Assert.Equal("income 100, expenses 400", string.Create(CultureInfo.InvariantCulture,
            $"income {city.Economy.Income}, expenses {city.Economy.Expenses}"));
    }

    /// <summary>Guards AC-6 against a starting city that is not the one of "Today": its budget falls by 300 a month from the first step.</summary>
    [Fact]
    public void AC6_the_starting_city_has_income_100_and_expenses_400_from_the_first_step()
    {
        var city = Debt.StartingCity();

        Debt.Step(city);

        Assert.Equal("budget 9700, income 100, expenses 400, people 100", string.Create(CultureInfo.InvariantCulture,
            $"budget {city.Economy.Budget}, income {city.Economy.Income}, expenses {city.Economy.Expenses}, people {city.Population.Count}"));
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_after_failing_by_steps_a_further_step_and_Advance_change_nothing_and_draw_nothing()
    {
        var city = FireClock.CityT(city => city.Economy.Budget = -6000);
        city.ChanceEventsOn = false;
        Debt.Step(city, 6, new FireClock.Draws());
        Assert.True(city.Economy.Failed, $"Setup: after 6 steps at -6000 the city is {Debt.Count(city)}, not failed (AC-2).");

        FireClock.Fire(city, 0, 0, 1);
        city.ChanceEventsOn = true;
        ExpectStandsStill(city);
    }

    [Fact]
    public void AC7_with_Failed_set_by_the_host_a_step_and_Advance_change_nothing_and_draw_nothing()
    {
        var city = FireClock.CityT(city =>
        {
            city.Economy.Budget = 2500;
            city.Population.Growth = 7;
        });
        FireClock.Fire(city, 0, 0, 1);
        city.ChanceEventsOn = true;
        city.Economy.Failed = true;

        ExpectStandsStill(city);
    }

    /// <summary>Guards AC-7 against a city on which the step and Advance would change nothing anyway.</summary>
    [Fact]
    public void AC7_the_same_city_not_failed_is_changed_by_a_step_and_by_Advance()
    {
        var city = FireClock.CityT(city =>
        {
            city.Economy.Budget = 2500;
            city.Population.Growth = 7;
        });
        FireClock.Fire(city, 0, 0, 1);
        city.ChanceEventsOn = true;
        var simulation = new CitySimulation(new Debt.Lowest());

        var before = Debt.Everything(city);
        simulation.Advance(city, 30);
        var afterAdvance = Debt.Everything(city);
        simulation.Step(city);

        Assert.NotEqual(before, afterAdvance);
        Assert.NotEqual(afterAdvance, Debt.Everything(city));
    }

    private static void ExpectStandsStill(CityState city)
    {
        var random = new Debt.NoDraws();
        var simulation = new CitySimulation(random);
        var before = Debt.Everything(city);

        var problems = new List<string>();
        Try(problems, "Step", () => simulation.Step(city));
        Try(problems, "Advance(city, 30)", () => simulation.Advance(city, 30));
        Try(problems, "a second Step", () => simulation.Step(city));

        if (random.Calls > 0)
        {
            problems.Add($"The random source was called {random.Calls} times.");
        }

        var after = Debt.Everything(city);
        if (after != before)
        {
            var was = before.Split('\n');
            var now = after.Split('\n');
            problems.AddRange(was.Zip(now).Where(pair => pair.First != pair.Second).Select(pair => $"  {pair.First}  ->  {pair.Second}"));
            if (was.Length != now.Length)
            {
                problems.Add($"  {was.Length} lines before, {now.Length} after.");
            }
        }

        Assert.True(problems.Count == 0, "Spec 068 A4: on a failed city Step and Advance return at once:\n" + string.Join("\n", problems));
    }

    private static void Try(List<string> problems, string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            problems.Add($"{what} threw {exception.GetType().Name}: {exception.Message}");
        }
    }

    // ---- AC-8 ----

    /// <summary>
    /// AC-8: "A step on a city that is not failed draws exactly the same numbers as before this spec (item B draws nothing)."
    /// The draws of a city deep in debt, with a count, are those of the same city with money, with chance events on; spec
    /// 052's seeded tests (InternalEventsMonthStepTests) are the rest of AC-8 and must keep passing unchanged.
    /// </summary>
    [Fact]
    public void AC8_a_city_deep_in_debt_not_failed_draws_exactly_what_the_same_city_with_money_draws()
    {
        var debt = FireClock.CityT(city =>
        {
            city.Economy.Budget = -6000;
            city.Economy.DebtMonths = 4;
        });
        var money = FireClock.CityT(city => city.Economy.Budget = 6000);
        debt.ChanceEventsOn = true;
        money.ChanceEventsOn = true;
        var inDebt = new Debt.Recording();
        var withMoney = new Debt.Recording();

        new CitySimulation(inDebt).Step(debt);
        new CitySimulation(withMoney).Step(money);

        Assert.NotEmpty(withMoney.Asked);
        Assert.Equal(withMoney.Shown, inDebt.Shown);
        Assert.Equal("5 not failed", Debt.Count(debt));
    }

    // ---- A3: the edges ----

    [Fact]
    public void A3_a_count_the_host_set_to_9_fails_at_the_next_step_that_ends_below_the_line()
    {
        var city = Debt.Bare(-6000);
        city.Economy.DebtMonths = 9;

        Debt.Step(city);

        Assert.Equal("10 failed", Debt.Count(city));
    }

    [Fact]
    public void A3_a_count_the_host_set_to_9_goes_back_to_0_when_the_step_ends_at_or_above_the_line()
    {
        var city = Debt.Bare(-5000);
        city.Economy.DebtMonths = 9;

        Debt.Step(city);

        Assert.Equal("0 not failed", Debt.Count(city));
    }

    [Fact]
    public void A3_the_budget_that_M7_takes_below_the_line_is_the_one_item_B_reads()
    {
        // A city with 20 houses and nothing else pays 100 upkeep and imports 20 units of utility at 15: 400 a month.
        var city = Debt.Bare(-4800);
        city.Housing.BuildingCount = 20;
        city.Economy.UseStartingUtilityPrices();

        Debt.Step(city);

        Assert.True(city.Economy.Budget < Debt.DebtLimit, $"Setup: the budget after the step is {city.Economy.Budget}, not below -5000.");
        Assert.Equal("1 not failed", Debt.Count(city));
    }

    // ---- A4: the edges ----

    [Fact]
    public void A4_nothing_but_a_new_city_puts_Failed_back_to_false()
    {
        var city = Debt.Bare(-6000);
        Debt.Step(city, 6);
        Assert.True(city.Economy.Failed, $"Setup: after 6 steps at -6000 the city is {Debt.Count(city)}, not failed (AC-2).");

        city.Economy.Budget = 100000;
        Debt.Step(city, 2);

        Assert.Equal("6 failed", Debt.Count(city));
        Assert.Equal(100000, city.Economy.Budget);
    }

    [Fact]
    public void A4_on_a_failed_city_script_methods_still_act()
    {
        var city = Debt.Bare(10000);
        city.Economy.Failed = true;

        Script.Run(Script.Listing("import Housing", "print(Housing.expand())", "print(Housing.building_count)"), City.Options(city), "068 A4")
            .ShouldSucceedPrinting("true", "1");
        Assert.Equal(9500, city.Economy.Budget);
    }
}
