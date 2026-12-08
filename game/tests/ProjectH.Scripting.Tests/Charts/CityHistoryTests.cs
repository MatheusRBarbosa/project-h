using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Charts;

// Spec 054 - Charts: a Charts window shows the month-by-month history of 18 key indicators since launch, as a line chart
// and a table. The Scripting criteria, "The history (Scripting)": AC-1 to AC-9, with the cases the context-agent settled at
// RED under the same ids (B3, B6, B7, C6), and B4, B5 and C11's Scripting part. The criteria about the game (AC-10 to AC-19)
// are in Game/ChartsGameTests.cs (game/tests/godot/spec054_charts.gd).
//
// As the spec says: "Step" is one CitySimulation.Step with a scripted random source (every draw its lower limit, the one
// draw from 1 to 100, Q3's earthquake chance, answered 100, and chance events off as on every Godot check, D-171).

/// <summary>Spec 054 AC-1 to AC-9, B4, B5 and the Contract.</summary>
public class CityHistoryTests
{
    /// <summary>Table A, written here from the spec so the tests do not read the values under test.</summary>
    private static readonly (string Group, string Label, string Key)[] TableA =
    [
        ("Population", "Population", "Population.count"),
        ("Population", "Happiness", "Population.happiness"),
        ("Population", "Employment rate", "Population.employment_rate"),
        ("Economy", "Budget", "Economy.budget"),
        ("Economy", "Income", "Economy.income"),
        ("Economy", "Expenses", "Economy.expenses"),
        ("Economy", "Profit", "Economy.profit"),
        ("Demand", "Housing demand", "Housing.demand"),
        ("Demand", "Commercial demand", "Commercial.demand"),
        ("Demand", "Basic industry demand", "Industry.demand"),
        ("Demand", "Intermediate industry demand", "Industry.tier_demand(IndustryTier.INTERMEDIATE)"),
        ("Demand", "High-tech industry demand", "Industry.tier_demand(IndustryTier.HIGH_TECH)"),
        ("Demand", "Office demand", "Offices.demand"),
        ("Prices", "Basic goods export price", "Economy.basic_export_price"),
        ("Prices", "Processed goods export price", "Economy.intermediate_export_price"),
        ("Prices", "High-tech export price", "Economy.high_tech_export_price"),
        ("Prices", "Utility import price", "Economy.utility_import_price"),
        ("Prices", "Utility export price", "Economy.utility_export_price"),
    ];

    private static readonly string[] Keys = TableA.Select(row => row.Key).ToArray();

    /// <summary>"A scripted random source": every draw its lower limit, Q3's earthquake chance (1 to 100) answered 100.</summary>
    private sealed class LowestRandom : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => (minInclusive, maxInclusive) == (1, 100) ? 100 : minInclusive;
    }

    /// <summary>A city with people, houses, shops, workshops and taxes, so a month step moves its values.</summary>
    private static CityState BusyCity() => City.Make(city =>
    {
        city.ChanceEventsOn = false;
        city.Population.Count = 100;
        city.Population.Happiness = 80;
        city.Housing.BuildingCount = 20;
        city.Commercial.BuildingCount = 1;
        city.Industry.BuildingCount = 2;
        city.Economy.HousingTaxRate = 10;
        city.Economy.CommercialTaxRate = 10;
        city.Economy.IndustryTaxRate = 10;
        city.Economy.Budget = 10000;
        city.Economy.UtilityImportPrice = 15;
        city.Economy.UtilityExportPrice = 5;
    });

    /// <summary>What a script printing each key prints on the city, as numbers (print writes numbers round-trip, "R").</summary>
    private static double[] Printed(CityState city, IReadOnlyList<string> keys)
    {
        var outcome = Script.Run(
            Script.Listing(["import Population", "import Economy", "import Housing", "import Commercial", "import Industry", "import Offices",
                .. keys.Select(key => $"print({key})")]),
            City.Options(city),
            "054 read");
        outcome.ShouldSucceed();
        Assert.Equal(keys.Count, outcome.Printed.Count);
        return outcome.Printed.Select(text => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture)).ToArray();
    }

    /// <summary>The history as one line per record, "year-month: v1 v2 …", so "unchanged" compares everything at once.</summary>
    private static string Describe(CityHistory history)
        => string.Join("\n", history.Records.Select(record =>
            string.Create(CultureInfo.InvariantCulture, $"{record.Year}-{record.Month}: {string.Join(" ", record.Values.Select(value => value.ToString("R", CultureInfo.InvariantCulture)))}")));

    // ---- AC-1 ----

    [Fact]
    public void AC1_Indicators_is_exactly_the_18_indicators_of_table_A_in_order_with_group_label_and_key()
    {
        var expected = TableA.Select(row => new ChartIndicator(row.Group, row.Label, row.Key)).ToArray();

        Assert.Equal(expected, CityHistory.Indicators.ToArray());
    }

    [Fact]
    public void AC1_the_four_groups_come_in_the_order_Population_Economy_Demand_Prices()
    {
        Assert.Equal(["Population", "Economy", "Demand", "Prices"], CityHistory.Indicators.Select(indicator => indicator.Group).Distinct().ToArray());
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_a_new_CityState_has_no_record_and_an_empty_Population_count_series()
    {
        var city = new CityState();

        Assert.NotNull(city.History);
        Assert.Empty(city.History.Records);
        Assert.Empty(city.History.Series("Population.count"));
    }

    [Fact]
    public void AC2_B4_History_is_the_same_object_on_every_read_and_each_city_has_its_own()
    {
        var city = new CityState();
        var other = new CityState();

        Assert.Same(city.History, city.History);
        Assert.NotSame(city.History, other.History);

        city.History.Record(city, 2100, 1);

        Assert.Single(city.History.Records);
        Assert.Empty(other.History.Records);
    }

    // ---- AC-3 ----

    private static CityState Ac3City() => City.Make(city =>
    {
        city.Population.Count = 100;
        city.Population.Happiness = 80;
        city.Economy.Budget = 10000;
    });

    [Fact]
    public void AC3_one_record_adds_one_record_for_January_2100_with_18_values()
    {
        var city = Ac3City();

        city.History.Record(city, 2100, 1);

        var record = Assert.Single(city.History.Records);
        Assert.Equal(2100, record.Year);
        Assert.Equal(1, record.Month);
        Assert.Equal(18, record.Values.Count);
    }

    [Theory]
    [InlineData("Population.count", 100)]
    [InlineData("Population.happiness", 80)]
    [InlineData("Economy.budget", 10000)]
    [InlineData("Economy.basic_export_price", Tuning.ExportPrice)]
    [InlineData("Economy.intermediate_export_price", Tuning.IntermediateExportPrice)]
    [InlineData("Economy.high_tech_export_price", Tuning.HighTechExportPrice)]
    [InlineData("Economy.utility_import_price", 0)]
    [InlineData("Economy.utility_export_price", 0)]
    [InlineData("Industry.tier_demand(IndustryTier.HIGH_TECH)", 0)]
    [InlineData("Offices.demand", 0)]
    public void AC3_Series_gives_the_recorded_value(string key, double expected)
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);

        Assert.Equal([expected], city.History.Series(key).ToArray());
    }

    [Fact]
    public void AC3_the_three_export_prices_are_50_120_and_300()
    {
        // The spec names them by their Tuning constants and writes the numbers.
        var city = Ac3City();
        city.History.Record(city, 2100, 1);

        Assert.Equal([50.0], city.History.Series("Economy.basic_export_price").ToArray());
        Assert.Equal([120.0], city.History.Series("Economy.intermediate_export_price").ToArray());
        Assert.Equal([300.0], city.History.Series("Economy.high_tech_export_price").ToArray());
    }

    [Fact]
    public void AC3_for_every_key_the_value_equals_what_a_script_printing_that_key_prints_on_the_same_city()
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);
        var printed = Printed(city, Keys);

        var problems = new List<string>();
        for (var i = 0; i < Keys.Length; i++)
        {
            var series = city.History.Series(Keys[i]);
            if (series.Count != 1 || !series[0].Equals(printed[i]))
            {
                problems.Add($"{Keys[i]}: the script prints {printed[i].ToString("R", CultureInfo.InvariantCulture)}, the series is [{string.Join(", ", series)}]");
            }
        }

        Assert.True(problems.Count == 0, "Each value is exactly what the player's code reads for that key (A):\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void AC3_a_city_with_every_indicator_set_records_what_the_script_prints_for_each_key()
    {
        // The same rule on a city where every indicator is non-zero and different, so no key can read another's value.
        var city = BusyCity();
        city.Population.EmploymentRate = 61.5;
        city.Economy.Income = 1234.5;
        city.Economy.Expenses = 234.25;
        city.Housing.Demand = 11;
        city.Commercial.Demand = 12;
        city.Industry.Demand = 13;
        city.Offices.Demand = 17;
        city.Economy.BasicExportPrice = 51;
        city.Economy.IntermediateExportPrice = 121;
        city.Economy.HighTechExportPrice = 301;
        city.Economy.UtilityImportPrice = 16;
        city.Economy.UtilityExportPrice = 6;
        city.History.Record(city, 2100, 1);
        var printed = Printed(city, Keys);

        var record = Assert.Single(city.History.Records);
        Assert.Equal(printed, record.Values.ToArray());
        for (var i = 0; i < Keys.Length; i++)
        {
            Assert.Equal([printed[i]], city.History.Series(Keys[i]).ToArray());
        }
    }

    [Fact]
    public void AC3_Values_are_in_the_order_of_Indicators()
    {
        var city = BusyCity();
        city.History.Record(city, 2100, 1);
        var record = Assert.Single(city.History.Records);

        for (var i = 0; i < CityHistory.Indicators.Count; i++)
        {
            Assert.Equal(city.History.Series(CityHistory.Indicators[i].Key)[0], record.Values[i]);
        }
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_a_record_at_launch_then_three_steps_each_followed_by_a_record_give_4_records_January_to_April_2100()
    {
        var city = BusyCity();
        var simulation = new CitySimulation(new LowestRandom());
        city.History.Record(city, 2100, 1);
        var counts = new List<double>();
        var profits = new List<double>();
        for (var month = 2; month <= 4; month++)
        {
            simulation.Step(city);
            counts.Add(city.Population.Count);
            profits.Add(city.Economy.Profit);
            city.History.Record(city, 2100, month);
        }

        Assert.Equal([(2100, 1), (2100, 2), (2100, 3), (2100, 4)], city.History.Records.Select(record => (record.Year, record.Month)).ToArray());
        Assert.Equal(counts, city.History.Series("Population.count").Skip(1).ToArray());
        Assert.Equal(profits, city.History.Series("Economy.profit").Skip(1).ToArray());
    }

    [Fact]
    public void AC4_the_first_value_is_the_starting_city_and_every_record_after_a_step_is_what_the_script_reads_right_after_it()
    {
        var city = BusyCity();
        var simulation = new CitySimulation(new LowestRandom());
        var expected = new List<double[]> { Printed(city, Keys) };
        city.History.Record(city, 2100, 1);
        for (var month = 2; month <= 4; month++)
        {
            simulation.Step(city);
            expected.Add(Printed(city, Keys));
            city.History.Record(city, 2100, month);
        }

        Assert.Equal(4, city.History.Records.Count);
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(expected[i], city.History.Records[i].Values.ToArray());
        }

        for (var k = 0; k < Keys.Length; k++)
        {
            Assert.Equal(expected.Select(values => values[k]).ToArray(), city.History.Series(Keys[k]).ToArray());
        }
    }

    [Fact]
    public void AC4_the_steps_move_the_recorded_values()
    {
        // Guards the two tests above against a city on which the step changes nothing.
        var city = BusyCity();
        var simulation = new CitySimulation(new LowestRandom());
        city.History.Record(city, 2100, 1);
        simulation.Step(city);
        city.History.Record(city, 2100, 2);

        var budget = city.History.Series("Economy.budget");
        Assert.Equal(2, budget.Count);
        Assert.NotEqual(budget[0], budget[1]);
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_a_second_record_for_the_same_month_replaces_the_last_one()
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);
        city.Economy.Budget = 5000;

        city.History.Record(city, 2100, 1);

        var record = Assert.Single(city.History.Records);
        Assert.Equal((2100, 1), (record.Year, record.Month));
        Assert.Equal([5000.0], city.History.Series("Economy.budget").ToArray());
    }

    [Fact]
    public void AC5_only_the_last_record_is_replaced_and_the_earlier_ones_stay()
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);
        city.Economy.Budget = 7000;
        city.History.Record(city, 2100, 2);
        city.Economy.Budget = 6000;

        city.History.Record(city, 2100, 2);

        Assert.Equal([10000.0, 6000.0], city.History.Series("Economy.budget").ToArray());
    }

    [Theory]
    [InlineData(2099, 12)]
    [InlineData(2100, 1)]
    [InlineData(1, 1)]
    public void AC5_a_record_for_a_month_before_the_last_one_is_an_ArgumentException_and_changes_nothing(int year, int month)
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);
        city.History.Record(city, 2100, 2);
        var before = Describe(city.History);
        city.Economy.Budget = 1;

        var thrown = Record.Exception(() => city.History.Record(city, year, month));

        Assert.IsAssignableFrom<ArgumentException>(thrown);
        Assert.Equal(before, Describe(city.History));
    }

    [Theory]
    [InlineData(2100, 0)]
    [InlineData(2100, 13)]
    [InlineData(2100, -1)]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    public void AC5_B3_a_month_outside_1_to_12_or_a_year_below_1_is_an_ArgumentOutOfRangeException_and_changes_nothing(int year, int month)
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);
        var before = Describe(city.History);

        Assert.Throws<ArgumentOutOfRangeException>(() => city.History.Record(city, year, month));
        Assert.Equal(before, Describe(city.History));
    }

    [Theory]
    [InlineData(2100, 0)]
    [InlineData(2100, 13)]
    [InlineData(0, 1)]
    public void AC5_B3_an_out_of_range_month_on_an_empty_history_is_refused_and_adds_nothing(int year, int month)
    {
        var city = Ac3City();

        Assert.Throws<ArgumentOutOfRangeException>(() => city.History.Record(city, year, month));
        Assert.Empty(city.History.Records);
    }

    [Fact]
    public void AC5_B3_the_year_12100_is_accepted_and_written_January_12100()
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);

        city.History.Record(city, 12100, 1);

        Assert.Equal(2, city.History.Records.Count);
        var last = city.History.Records[^1];
        Assert.Equal((12100, 1), (last.Year, last.Month));
        Assert.Equal("January 12100", last.MonthText);
    }

    [Fact]
    public void AC5_B3_a_null_city_is_an_ArgumentNullException_and_changes_nothing()
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);
        var before = Describe(city.History);

        Assert.Throws<ArgumentNullException>(() => city.History.Record(null!, 2100, 2));
        Assert.Equal(before, Describe(city.History));
    }

    [Fact]
    public void AC5_B3_every_record_is_kept_with_no_limit()
    {
        var city = Ac3City();
        for (var i = 0; i < 1200; i++)
        {
            city.History.Record(city, 2100 + i / 12, i % 12 + 1);
        }

        Assert.Equal(1200, city.History.Records.Count);
        Assert.Equal((2100, 1), (city.History.Records[0].Year, city.History.Records[0].Month));
        Assert.Equal((2199, 12), (city.History.Records[^1].Year, city.History.Records[^1].Month));
        Assert.Equal(1200, city.History.Series("Population.count").Count);
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_records_are_copies_changing_the_budget_after_a_record_does_not_change_it()
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);
        var series = city.History.Series("Economy.budget");

        city.Economy.Budget = 1;
        city.Population.Count = 3;

        Assert.Equal([10000.0], city.History.Series("Economy.budget").ToArray());
        Assert.Equal([100.0], city.History.Series("Population.count").ToArray());
        Assert.Equal(10000.0, city.History.Records[0].Values[3]);
        Assert.Equal([10000.0], series.ToArray());
    }

    // ---- AC-7 (and B6, settled at RED) ----

    [Theory]
    [InlineData("Population.cnt")]
    [InlineData("population.count")]
    [InlineData("Population.count ")]
    [InlineData(" Population.count")]
    [InlineData("Industry.tier_demand( IndustryTier.HIGH_TECH )")]
    [InlineData("Industry.tier_demand(HIGH_TECH)")]
    [InlineData("Industry.tier_demand(IndustryTier.high_tech)")]
    [InlineData("")]
    public void AC7_B6_Series_of_any_text_but_a_key_of_table_A_written_exactly_is_an_ArgumentException(string key)
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);

        Assert.IsAssignableFrom<ArgumentException>(Record.Exception(() => city.History.Series(key)));
    }

    [Fact]
    public void AC7_B6_Series_of_an_unknown_key_is_an_ArgumentException_on_an_empty_history_too()
    {
        Assert.IsAssignableFrom<ArgumentException>(Record.Exception(() => new CityState().History.Series("Population.cnt")));
    }

    [Fact]
    public void AC7_B6_Series_of_null_is_an_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new CityState().History.Series(null!));
    }

    [Fact]
    public void AC7_B6_every_key_of_table_A_written_exactly_is_accepted()
    {
        var city = new CityState();
        foreach (var key in Keys)
        {
            Assert.Empty(city.History.Series(key));
        }
    }

    // ---- AC-8 (and B7, settled at RED) ----

    public static TheoryData<double[], double, double> Ranges => new()
    {
        { [3, 7], 0, 7 },
        { [-200, 50], -200, 50 },
        { [5, 5], 0, 5 },
        { [-3, -1], -3, 0 },
        { [0, 0], 0, 1 },
        { [], 0, 1 },
        { [double.NaN, 4], 0, 4 },
        { [double.NaN], 0, 1 },
        { [double.PositiveInfinity, double.NegativeInfinity], 0, 1 },
        { [double.PositiveInfinity, -2, double.NaN], -2, 0 },
    };

    [Theory]
    [MemberData(nameof(Ranges))]
    public void AC8_B7_Range_runs_from_the_smaller_of_0_and_the_lowest_to_the_larger_of_0_and_the_highest(double[] values, double min, double max)
    {
        var (lowest, highest) = ChartScale.Range(values);

        Assert.Equal((min, max), (lowest, highest));
    }

    // ---- AC-9 (and B3, B7, C6, settled at RED) ----

    [Theory]
    [InlineData(2100, 1, "January 2100")]
    [InlineData(2101, 12, "December 2101")]
    [InlineData(2100, 2, "February 2100")]
    [InlineData(2100, 3, "March 2100")]
    [InlineData(2100, 4, "April 2100")]
    [InlineData(2100, 5, "May 2100")]
    [InlineData(2100, 6, "June 2100")]
    [InlineData(2100, 7, "July 2100")]
    [InlineData(2100, 8, "August 2100")]
    [InlineData(2100, 9, "September 2100")]
    [InlineData(2100, 10, "October 2100")]
    [InlineData(2100, 11, "November 2100")]
    public void AC9_MonthText_is_the_month_as_the_clock_bar_writes_it(int year, int month, string expected)
    {
        var city = new CityState();
        city.History.Record(city, year, month);

        Assert.Equal(expected, Assert.Single(city.History.Records).MonthText);
    }

    [Fact]
    public void AC9_MonthText_is_the_same_whatever_the_current_culture()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var city = new CityState();
            city.History.Record(city, 12100, 3);

            Assert.Equal("March 12100", Assert.Single(city.History.Records).MonthText);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    public static TheoryData<double, string> ValueTexts => new()
    {
        { 10000, "10000" },
        { 87.5, "87.5" },
        { 1.234, "1.23" },
        { -200, "-200" },
        { 0, "0" },
        { 0.125, "0.13" },
        { -0.125, "-0.13" },
        { -0.001, "0" },
        { -0.0, "0" },
        { 2.675, "2.68" },
        { 1.005, "1" },
        { 1234567.891, "1234567.89" },
        { double.NaN, "NaN" },
        { double.PositiveInfinity, "Infinity" },
        { double.NegativeInfinity, "-Infinity" },
    };

    [Theory]
    [MemberData(nameof(ValueTexts))]
    public void AC9_C6_B7_ValueText_writes_plain_digits_with_at_most_two_decimals(double value, string expected)
    {
        Assert.Equal(expected, CityHistory.ValueText(value));
    }

    [Theory]
    [InlineData("sv-SE")]
    [InlineData("de-DE")]
    public void AC9_C6_ValueText_is_the_same_with_the_current_culture_set_to(string culture)
    {
        var before = CultureInfo.CurrentCulture;
        string[] texts;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            texts = ValueTexts.Select(row => CityHistory.ValueText((double)row[0])).ToArray();
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }

        Assert.Equal(ValueTexts.Select(row => (string)row[1]).ToArray(), texts);
    }

    [Fact]
    public void AC9_C6_ValueText_is_the_text_of_Math_Round_to_two_decimals_away_from_zero()
    {
        // "The call decides, not the decimal written": for every value here the text is that of the rounded value.
        double[] values = [0.005, 0.015, 0.025, 0.035, 0.045, 1.115, 2.345, 10.005, 99.995, -0.005, -2.675, 33.333333, -1234.5678];
        var problems = new List<string>();
        foreach (var value in values)
        {
            var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
            var expected = rounded == 0 ? "0" : rounded.ToString("0.##", CultureInfo.InvariantCulture);
            var actual = CityHistory.ValueText(value);
            if (actual != expected)
            {
                problems.Add($"{value.ToString("R", CultureInfo.InvariantCulture)}: expected \"{expected}\", got \"{actual}\"");
            }
        }

        Assert.True(problems.Count == 0, "ValueText:\n  " + string.Join("\n  ", problems));
    }

    // ---- B7: odd values are recorded as they are ----

    [Fact]
    public void B7_a_value_that_is_not_a_finite_number_is_recorded_as_it_is()
    {
        var city = Ac3City();
        city.Economy.Income = double.PositiveInfinity;
        city.Population.Happiness = double.NaN;

        city.History.Record(city, 2100, 1);

        Assert.Equal([double.PositiveInfinity], city.History.Series("Economy.income").ToArray());
        Assert.True(double.IsNaN(Assert.Single(city.History.Series("Population.happiness"))));
    }

    // ---- B5, C11: the player's code cannot read the history ----

    [Fact]
    public void B5_C11_no_module_or_member_or_enum_of_the_language_names_the_history()
    {
        var names = CityModules.All.Select(module => module.Name)
            .Concat(CityModules.All.SelectMany(module => module.Variables.Concat(module.Methods.Select(method => method.Name))))
            .Where(name => name.Contains("history", StringComparison.OrdinalIgnoreCase) || name.Contains("chart", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.Empty(names);
    }

    [Fact]
    public void B5_a_script_reading_Population_history_fails_and_import_History_fails()
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);

        Script.Run(Script.Listing("import Population", "print(Population.history)"), City.Options(city), "054 B5").ShouldFail(kind: null, line: 2);
        Script.Run(Script.Listing("import History", "print(1)"), City.Options(city), "054 B5").ShouldFail(kind: null, line: 1);
    }

    [Fact]
    public void B5_a_run_does_not_record_or_change_the_history()
    {
        var city = Ac3City();
        city.History.Record(city, 2100, 1);
        var before = Describe(city.History);

        Script.Run(Script.Listing("import Economy", "import Housing", "Housing.expand()", "print(Economy.budget)"), City.Options(city), "054 B5").ShouldSucceed();

        Assert.Equal(before, Describe(city.History));
    }
}
