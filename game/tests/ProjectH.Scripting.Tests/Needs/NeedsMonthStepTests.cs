using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.NaturalEvents;

namespace ProjectH.Scripting.Tests.Needs;

// Spec 055 - A gentle start: a new city starts at happiness 50 with no crime, and its needs appear one by one as it grows.
// The month step: needs (AC-2 to AC-4, A2, A5), happiness (AC-6 to AC-11, B1 to B3), health (AC-12 to AC-14, C1, C2), crime
// (AC-15, AC-16, D1 to D3), phase-in and bonuses (AC-21 to AC-24, A5, B5, B6) and the edges the spec states. The module,
// the descriptions, the constants and the Contract are in NeedsModuleTests.cs; the game (AC-17) in
// Game/GentleStartGameTests.cs.
//
// As the spec's preamble says: "Step" is one CitySimulation.Step on a city with CityState.ChanceEventsOn false (D-171), with
// a scripted random source answering every draw with its upper limit, unless said otherwise. "Needs H, S, R, T, L" means the
// host sets those needs on CityState.Needs before the first Step, each with its month count at 6; needs not named are not set.
// Population.Happiness is set to 50 by the host before the first Step. "Enough utility" is supply 100: with no plant and
// Utilities.SelfSupplied false the cover buys the month's whole consumption by itself (D-122), so nothing is ordered. Figures
// are compared within 1e-9; a value shown by ReadText is read as the number it shows.
//
// Earlier tests restated by this spec (each with a "Changed by spec 055" comment): the happiness, crime, growth and patient
// values of specs 018, 019, 023 (R1), 035 (AC-15), 037, 040, 041, 042, 044, 045, 046, 047, 048, 049 and 052; the module lists,
// descriptions and code assistance of specs 006/007, 009, 016, 017, 018, 037, 040, 043, 045 and 046; and the Godot checks
// spec007, spec011 (both), spec017 and spec018.

/// <summary>Helpers shared by the spec 055 tests.</summary>
internal static class Gentle
{
    public const double Tolerance = 1e-9;

    /// <summary>A scripted source answering every draw with its lower limit, listing every draw asked.</summary>
    public sealed class Lowest : IRandomSource
    {
        public List<(int Min, int Max)> Asked { get; } = [];

        public int Next(int minInclusive, int maxInclusive)
        {
            Asked.Add((minInclusive, maxInclusive));
            return minInclusive;
        }
    }

    /// <summary>A new CityState with chance events off, Population.Happiness 50, and <paramref name="more"/>.</summary>
    public static CityState City(int people = 0, int houses = 0, Action<CityState>? more = null)
        => Tests.City.Make(city =>
        {
            city.ChanceEventsOn = false;
            city.Population.Count = people;
            city.Population.Growth = 0;
            city.Housing.BuildingCount = houses;
            city.Population.Happiness = 50;
            more?.Invoke(city);
        });

    /// <summary>"Needs …": the host sets each named need with its month count at 6.</summary>
    public static CityState Need(CityState city, bool health = false, bool security = false, bool transport = false, bool telecom = false,
        bool leisure = false)
    {
        var needs = city.Needs;
        if (health)
        {
            needs.Health = true;
            needs.HealthMonths = 6;
        }

        if (security)
        {
            needs.Security = true;
            needs.SecurityMonths = 6;
        }

        if (transport)
        {
            needs.Transport = true;
            needs.TransportMonths = 6;
        }

        if (telecom)
        {
            needs.Telecom = true;
            needs.TelecomMonths = 6;
        }

        if (leisure)
        {
            needs.Leisure = true;
            needs.LeisureMonths = 6;
        }

        return city;
    }

    /// <summary>One Step with <paramref name="random"/>, or a source answering every draw with its upper limit.</summary>
    public static CityState Step(CityState city, IRandomSource? random = null)
    {
        new CitySimulation(random ?? new Draws()).Step(city);
        return city;
    }

    /// <summary>Spec 040's City H: 100 people, 20 houses, 1 hospital with 5 staff; draws 1 (the lower limit).</summary>
    public static CityState CityH(Action<CityState>? more = null)
        => City(100, 20, city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            more?.Invoke(city);
        });

    /// <summary>Runs a script on the city (setup); it must print one "true" per line.</summary>
    public static void Build(CityState city, string label, params string[] calls)
    {
        city.Economy.Budget = Math.Max(city.Economy.Budget, 100000);
        Script.Run(Script.Listing(["import Telecom", "import Leisure", .. calls.Select(call => $"print({call})")]), Tests.City.Options(city), $"055 setup: {label}")
            .ShouldSucceedPrinting(calls.Select(_ => "true").ToArray());
    }

    /// <summary>What a script reads: CityModules.ReadText, or the exception's name.</summary>
    public static string Reads(CityState city, string module, string variable)
    {
        try
        {
            return CityModules.ReadText(city, module, variable);
        }
        catch (Exception exception)
        {
            return $"({exception.GetType().Name}: {exception.Message})";
        }
    }

    /// <summary>A value shown by ReadText, read as the number it shows (NaN when it is not a number).</summary>
    public static double ReadsNumber(CityState city, string module, string variable)
        => double.TryParse(Reads(city, module, variable), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : double.NaN;

    /// <summary>The month counts of the five needs, in the order of A1.</summary>
    public static string Months(CityState city)
        => $"{city.Needs.HealthMonths} {city.Needs.SecurityMonths} {city.Needs.TransportMonths} {city.Needs.TelecomMonths} {city.Needs.LeisureMonths}";
}

/// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
internal sealed class Expect055(string when)
{
    private readonly List<string> _problems = [];

    public Expect055 Number(string what, Func<double> actual, double expected, double tolerance = Gentle.Tolerance)
    {
        double value;
        try
        {
            value = actual();
        }
        catch (Exception exception)
        {
            _problems.Add($"{what}: expected {expected.ToString(CultureInfo.InvariantCulture)}, but reading it threw {exception.GetType().Name}.");
            return this;
        }

        if (!(Math.Abs(value - expected) <= tolerance))
        {
            _problems.Add($"{what}: expected {expected.ToString("R", CultureInfo.InvariantCulture)} (within {tolerance.ToString(CultureInfo.InvariantCulture)}), got {value.ToString("R", CultureInfo.InvariantCulture)}.");
        }

        return this;
    }

    public Expect055 Text(string what, Func<string> actual, string expected)
    {
        string value;
        try
        {
            value = actual();
        }
        catch (Exception exception)
        {
            value = $"({exception.GetType().Name})";
        }

        if (value != expected)
        {
            _problems.Add($"{what}: expected \"{expected}\", got \"{value}\".");
        }

        return this;
    }

    public Expect055 That(string what, Func<bool> condition)
    {
        bool holds;
        try
        {
            holds = condition();
        }
        catch (Exception exception)
        {
            _problems.Add($"{what}: reading it threw {exception.GetType().Name}.");
            return this;
        }

        if (!holds)
        {
            _problems.Add(what);
        }

        return this;
    }

    public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
}

/// <summary>Spec 055 "Needs": AC-2 to AC-4, and the rules A2 and A5 they rest on.</summary>
public class NeedsAppearTests
{
    // ---- AC-2 ----

    [Fact]
    public void AC2_at_150_people_the_health_need_appears_and_the_next_is_at_300()
    {
        var city = Gentle.Step(Gentle.City(145, 40, city => city.Population.Growth = 5));

        new Expect055("145 people, 40 houses, Population.Growth 5, after a Step")
            .Number("Population.Count", () => city.Population.Count, 150)
            .Text("Population.needs", () => Gentle.Reads(city, "Population", "needs"), "1")
            .Text("Health.needed", () => Gentle.Reads(city, "Health", "needed"), "true")
            .Text("Security.needed", () => Gentle.Reads(city, "Security", "needed"), "false")
            .Text("Population.next_need_at", () => Gentle.Reads(city, "Population", "next_need_at"), "300")
            .That("CityState.Needs.Health is false", () => city.Needs.Health)
            .That("CityState.Needs.Security is true", () => !city.Needs.Security)
            .Check();
    }

    /// <summary>A2: a count below the threshold brings no need.</summary>
    [Fact]
    public void AC2_A2_at_149_people_no_need_has_appeared()
    {
        var city = Gentle.Step(Gentle.City(145, 40, city => city.Population.Growth = 4));

        new Expect055("145 people, 40 houses, Population.Growth 4, after a Step")
            .Number("Population.Count", () => city.Population.Count, 149)
            .Text("Population.needs", () => Gentle.Reads(city, "Population", "needs"), "0")
            .Text("Health.needed", () => Gentle.Reads(city, "Health", "needed"), "false")
            .Text("Population.next_need_at", () => Gentle.Reads(city, "Population", "next_need_at"), "150")
            .Check();
    }

    /// <summary>A2: "after arrivals and departures": the count after M1, not the count before it, decides.</summary>
    [Fact]
    public void AC2_A2_the_count_after_M1_decides_not_the_count_before()
    {
        // 160 people but only 29 houses (145 places): M1 moves 15 out, so the count after M1 is 145 and no need appears.
        var city = Gentle.Step(Gentle.City(160, 29));

        new Expect055("160 people, 29 houses, growth 0, after a Step")
            .Number("Population.Count", () => city.Population.Count, 145)
            .Text("Population.needs", () => Gentle.Reads(city, "Population", "needs"), "0")
            .Check();
    }

    // ---- AC-3 ----

    [Fact]
    public void AC3_at_1000_people_four_needs_appear_in_one_Step_and_the_next_is_at_1200()
    {
        var city = Gentle.Step(Gentle.City(1000, 250));

        new Expect055("1000 people, 250 houses, growth 0, after a Step")
            .Text("Population.needs", () => Gentle.Reads(city, "Population", "needs"), "4")
            .Text("Health.needed", () => Gentle.Reads(city, "Health", "needed"), "true")
            .Text("Security.needed", () => Gentle.Reads(city, "Security", "needed"), "true")
            .Text("Transport.needed", () => Gentle.Reads(city, "Transport", "needed"), "true")
            .Text("Telecom.needed", () => Gentle.Reads(city, "Telecom", "needed"), "true")
            .Text("Leisure.needed", () => Gentle.Reads(city, "Leisure", "needed"), "false")
            .Text("Population.next_need_at", () => Gentle.Reads(city, "Population", "next_need_at"), "1200")
            .Check();
    }

    [Fact]
    public void AC3_at_1200_people_all_five_needs_and_next_need_at_0()
    {
        var city = Gentle.Step(Gentle.City(1200, 240));

        new Expect055("1200 people, 240 houses, growth 0, after a Step")
            .Text("Population.needs", () => Gentle.Reads(city, "Population", "needs"), "5")
            .Text("Leisure.needed", () => Gentle.Reads(city, "Leisure", "needed"), "true")
            .Text("Population.next_need_at", () => Gentle.Reads(city, "Population", "next_need_at"), "0")
            .Number("CityState.Needs.Count", () => city.Needs.Count, 5)
            .Number("CityState.Needs.NextAt", () => city.Needs.NextAt, 0)
            .Check();
    }

    /// <summary>A1: each threshold on its own: exactly at it the need appears, one below it does not.</summary>
    [Theory]
    [InlineData(299, 1, 300)]
    [InlineData(300, 2, 500)]
    [InlineData(499, 2, 500)]
    [InlineData(500, 3, 800)]
    [InlineData(799, 3, 800)]
    [InlineData(800, 4, 1200)]
    [InlineData(1199, 4, 1200)]
    public void AC3_A1_the_thresholds_are_150_300_500_800_and_1200(int people, int needs, int next)
    {
        var city = Gentle.Step(Gentle.City(people, 240));

        new Expect055($"{people} people, 240 houses, growth 0, after a Step")
            .Number("Population.Count (setup)", () => city.Population.Count, people)
            .Text("Population.needs", () => Gentle.Reads(city, "Population", "needs"), needs.ToString(CultureInfo.InvariantCulture))
            .Text("Population.next_need_at", () => Gentle.Reads(city, "Population", "next_need_at"), next.ToString(CultureInfo.InvariantCulture))
            .Check();
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_a_need_stays_when_people_leave()
    {
        var city = Gentle.Step(Gentle.City(145, 40, city => city.Population.Growth = 5));
        city.Housing.BuildingCount = 20;
        city.Population.Growth = 0;

        Gentle.Step(city);

        new Expect055("The city of AC-2 after its Step, then Housing.BuildingCount 20 and growth 0, after a Step")
            .Number("Population.Count", () => city.Population.Count, 100)
            .Text("Population.needs", () => Gentle.Reads(city, "Population", "needs"), "1")
            .Text("Health.needed", () => Gentle.Reads(city, "Health", "needed"), "true")
            .Check();
    }

    /// <summary>A2: "Nothing else unlocks a need": a large growth forecast or a large budget does not, only the count.</summary>
    [Fact]
    public void AC4_A2_nothing_but_the_count_unlocks_a_need()
    {
        var city = Gentle.City(100, 20, city =>
        {
            city.Economy.Budget = 1000000;
            city.Security.Crime = 80;
            city.Health.Queue.AddRange(Enumerable.Repeat(new Patient(4, 3), 50));
        });

        Gentle.Step(city);

        Assert.Equal(0, city.Needs.Count);
        Assert.Equal("0 0 0 0 0", Gentle.Months(city));
    }

    // ---- AC-21 (A5): the month counts ----

    [Fact]
    public void AC21_in_the_city_of_AC2_the_health_count_is_1_and_every_other_0()
    {
        var city = Gentle.Step(Gentle.City(145, 40, city => city.Population.Growth = 5));

        Assert.Equal("1 0 0 0 0", Gentle.Months(city));
    }

    /// <summary>A5: every appeared need's count rises by 1 a Step, up to 6; a need not appeared stays at 0.</summary>
    [Fact]
    public void AC21_A5_the_counts_rise_by_one_each_Step_up_to_6()
    {
        var city = Gentle.City(150, 60);
        var seen = new List<string>();

        for (var step = 1; step <= 7; step++)
        {
            city.Population.Growth = 0;
            Gentle.Step(city);
            seen.Add(Gentle.Months(city));
        }

        Assert.Equal(["1 0 0 0 0", "2 0 0 0 0", "3 0 0 0 0", "4 0 0 0 0", "5 0 0 0 0", "6 0 0 0 0", "6 0 0 0 0"], seen);
    }

    /// <summary>A4: the host may set a need on its own; the month step only adds, and counts it from where the host left it.</summary>
    [Fact]
    public void AC21_A4_a_need_set_by_the_host_stays_and_its_count_rises_from_the_hosts_value()
    {
        var city = Gentle.City(0, 20, city =>
        {
            city.Needs.Leisure = true;
            city.Needs.LeisureMonths = 4;
        });

        Gentle.Step(city);

        new Expect055("0 people, 20 houses, Leisure set by the host with month count 4, after a Step")
            .That("Needs.Leisure is false after the Step", () => city.Needs.Leisure)
            .Number("Needs.LeisureMonths", () => city.Needs.LeisureMonths, 5)
            .Number("Needs.Count", () => city.Needs.Count, 1)
            .Number("Needs.NextAt (health has not appeared)", () => city.Needs.NextAt, 150)
            .Text("Population.needs", () => Gentle.Reads(city, "Population", "needs"), "1")
            .Check();
    }
}

/// <summary>Spec 055 "Happiness": AC-6 to AC-11 and the rules B1 to B4.</summary>
public class GentleHappinessTests
{
    // ---- AC-6 ----

    [Fact]
    public void AC6_the_starting_city_rests_at_happiness_50_with_no_patient_no_need_and_no_crime_for_12_Steps()
    {
        var city = Gentle.City(100, 20, city => city.Economy.Budget = 10000);
        var random = new Gentle.Lowest();

        for (var step = 1; step <= 12; step++)
        {
            Gentle.Step(city, random);
            new Expect055($"The starting city (100 people, 20 houses), every draw its lower limit, after Step {step}")
                .Number("Population.Happiness", () => city.Population.Happiness, 50)
                .Number("Population.Count", () => city.Population.Count, 100)
                .Number("Health.UnattendedPatients", () => city.Health.UnattendedPatients, 0)
                .Text("Population.needs", () => Gentle.Reads(city, "Population", "needs"), "0")
                .Number("Security.Crime", () => city.Security.Crime, 0)
                .Check();
        }
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_a_need_with_nothing_served_pulls_happiness_down_over_several_months()
    {
        var city = Gentle.Need(Gentle.City(0, 20), transport: true);

        Gentle.Step(city);

        new Expect055("0 people, 20 houses, enough utility, need R, after Step 1")
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, -10)
            .Number("Transport.happiness_bonus as read", () => Gentle.ReadsNumber(city, "Transport", "happiness_bonus"), -10)
            .Number("Population.Happiness (target 40)", () => city.Population.Happiness, 45)
            .Check();

        city.Population.Growth = 0;
        Gentle.Step(city);

        new Expect055("The same city, Population.Growth 0 set by the host, after Step 2 (target 40)")
            .Number("Population.Happiness", () => city.Population.Happiness, 42.5)
            .Check();
    }

    /// <summary>AC-7's note: without the host's growth 0, the 5 newcomers forecast at Step 1 bring education level 20 (B6: +2).</summary>
    [Fact]
    public void AC7_without_growth_0_the_newcomers_education_adds_2_and_happiness_is_43_5()
    {
        var city = Gentle.Need(Gentle.City(0, 20), transport: true);

        Gentle.Step(city);
        Gentle.Step(city);

        new Expect055("0 people, 20 houses, enough utility, need R, after Step 2 with the 5 newcomers of Step 1's forecast")
            .Number("Population.Count", () => city.Population.Count, 5)
            .Number("Education.education_level as read", () => Gentle.ReadsNumber(city, "Education", "education_level"), 20)
            .Number("Education.HappinessBonus", () => city.Education.HappinessBonus, 2)
            .Number("Population.Happiness (target 42)", () => city.Population.Happiness, 43.5)
            .Check();
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_signal_served_and_transit_not_cancel_out_at_full_supply()
    {
        var city = Gentle.Need(Gentle.City(0, 20), transport: true, telecom: true);
        Gentle.Build(city, "a tower on (1, 2)", "Telecom.build_tower(1, 2)");

        Gentle.Step(city);

        new Expect055("0 people, 20 houses, a tower on (1, 2), needs R and T, enough utility (22), after a Step")
            .Number("Utilities.Consumption (setup)", () => city.Utilities.Consumption, 22)
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 100)
            .Number("Telecom.HappinessBonus", () => city.Telecom.HappinessBonus, 10)
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, -10)
            .Number("Population.Happiness", () => city.Population.Happiness, 50)
            .Check();
    }

    [Fact]
    public void AC8_at_half_supply_the_signal_term_is_0_and_happiness_45()
    {
        var city = Gentle.Need(Gentle.City(0, 20), transport: true, telecom: true);
        Gentle.Build(city, "a tower on (1, 2)", "Telecom.build_tower(1, 2)");
        city.Utilities.SelfSupplied = true;
        city.Utilities.Ordered = 11;

        Gentle.Step(city);

        new Expect055("0 people, 20 houses, a tower on (1, 2), needs R and T, self-supplied, ordered 11, after a Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 50)
            .Number("Telecom.HappinessBonus", () => city.Telecom.HappinessBonus, 0)
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, -10)
            .Number("Population.Happiness (target 40)", () => city.Population.Happiness, 45)
            .Check();
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_served_needs_and_both_bonuses_lift_the_target_to_90_and_happiness_to_70()
    {
        var city = Gentle.Need(Gentle.City(0, 20), health: true, security: true, telecom: true, leisure: true);
        Gentle.Build(city, "a tower on (-2, -2) and a park on (1, 2)", "Telecom.build_tower(-2, -2)", "Leisure.build(LeisureType.PARK, 1, 2)");

        Gentle.Step(city);

        new Expect055("0 people, 20 houses, a tower on (-2, -2), a park on (1, 2), enough utility (25), needs H, S, T, L, after Step 1")
            .Number("Utilities.Consumption (setup)", () => city.Utilities.Consumption, 25)
            .Number("Telecom.HappinessBonus", () => city.Telecom.HappinessBonus, 10)
            .Number("Leisure.HappinessBonus", () => city.Leisure.HappinessBonus, 20)
            .Number("Transport.HappinessBonus (not a need)", () => city.Transport.HappinessBonus, 0)
            .Number("Health.HappinessBonus", () => city.Health.HappinessBonus, 5)
            .Number("Security.HappinessBonus", () => city.Security.HappinessBonus, 5)
            .Number("Population.Happiness (target 90)", () => city.Population.Happiness, 70)
            .Text("Health.happiness_bonus as read", () => Gentle.Reads(city, "Health", "happiness_bonus"), "5")
            .Text("Security.happiness_bonus as read", () => Gentle.Reads(city, "Security", "happiness_bonus"), "5")
            .Check();
    }

    /// <summary>
    /// B7: the target is clamped at 100. 100 people all at ADVANCED (education +10), needs S, R, T, L all served and crime 0
    /// (security +5): 50 + 5 + 10 + 10 + 20 + 10 = 105 before the clamp. From happiness 100 the clamped target keeps it at 100
    /// (without the clamp it would be 102.5).
    /// </summary>
    [Fact]
    public void AC9_B7_the_target_is_clamped_at_100()
    {
        var city = Gentle.Need(Gentle.City(100, 20, city =>
        {
            city.Population.Happiness = 100;
            city.Education.AdvancedEducated = 100;
        }), security: true, transport: true, telecom: true, leisure: true);
        Gentle.Build(city, "a tower on (-2, -2) and a park on (1, 2)", "Telecom.build_tower(-2, -2)", "Leisure.build(LeisureType.PARK, 1, 2)");
        Script.Run(
                Script.Listing(
                    "import Transport",
                    "print(Transport.create_line(\"Azul\", TransportMode.BUS))",
                    "print(Transport.add_stop(\"Azul\", 0, 0), Transport.add_stop(\"Azul\", 1, 0), Transport.coverage)"),
                Tests.City.Options(city),
                "055 B7: a bus line on (0, 0) and (1, 0)")
            .ShouldSucceedPrinting("true", "true true 100");

        Gentle.Step(city);

        new Expect055("100 people at ADVANCED, 20 houses, needs S, R, T, L served, happiness 100 before the Step, after a Step")
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, 10)
            .Number("Telecom.HappinessBonus", () => city.Telecom.HappinessBonus, 10)
            .Number("Leisure.HappinessBonus", () => city.Leisure.HappinessBonus, 20)
            .Number("Security.HappinessBonus", () => city.Security.HappinessBonus, 5)
            .Number("Education.HappinessBonus", () => city.Education.HappinessBonus, 10)
            .Number("Population.Happiness", () => city.Population.Happiness, 100)
            .Check();
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_nothing_built_with_three_needs_gives_minus_10_minus_10_minus_20_and_happiness_30()
    {
        var city = Gentle.Need(Gentle.City(0, 20), transport: true, telecom: true, leisure: true);

        Gentle.Step(city);

        new Expect055("0 people, 20 houses, enough utility, needs R, T, L, nothing built, after a Step")
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, -10)
            .Number("Telecom.HappinessBonus", () => city.Telecom.HappinessBonus, -10)
            .Number("Leisure.HappinessBonus", () => city.Leisure.HappinessBonus, -20)
            .Number("Population.Happiness (target 10)", () => city.Population.Happiness, 30)
            .Check();
    }

    [Fact]
    public void AC10_with_crime_100_set_by_the_host_the_target_is_clamped_at_0_and_happiness_25()
    {
        var city = Gentle.Need(Gentle.City(0, 20, city => city.Security.Crime = 100), transport: true, telecom: true, leisure: true);

        Gentle.Step(city);

        new Expect055("The city of AC-10 with Security.Crime 100 set by the host, after a Step (target -10 before the clamp)")
            .Number("Population.Happiness", () => city.Population.Happiness, 25)
            .Check();
    }

    // ---- AC-11 ----

    [Fact]
    public void AC11_a_need_not_yet_appeared_adds_nothing_even_when_served()
    {
        var city = Gentle.City(0, 20);
        Gentle.Build(city, "a tower on (1, 2)", "Telecom.build_tower(1, 2)");

        Gentle.Step(city);

        new Expect055("0 people, 20 houses, a tower on (1, 2), enough utility (22), no needs, after a Step")
            .Number("Telecom.Coverage (setup)", () => city.Telecom.Coverage, 100)
            .Number("Telecom.HappinessBonus", () => city.Telecom.HappinessBonus, 0)
            .Number("Population.Happiness", () => city.Population.Happiness, 50)
            .Check();
    }

    /// <summary>B2: the other two services are 0 as well before their needs, whatever they serve.</summary>
    [Fact]
    public void AC11_B2_transit_and_leisure_add_nothing_before_their_needs()
    {
        var city = Gentle.City(0, 20);
        Gentle.Build(city, "a park on (1, 2)", "Leisure.build(LeisureType.PARK, 1, 2)");

        Gentle.Step(city);

        new Expect055("0 people, 20 houses, a park on (1, 2), no line, no needs, after a Step")
            .Number("Leisure.Coverage (setup)", () => city.Leisure.Coverage, 100)
            .Number("Leisure.HappinessBonus", () => city.Leisure.HappinessBonus, 0)
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, 0)
            .Number("Population.Happiness", () => city.Population.Happiness, 50)
            .Check();
    }

    // ---- B3: easing and the snap ----

    /// <summary>B3: P is the happiness before the Step clamped to 0 to 100: a host-set 150 eases from 100.</summary>
    [Fact]
    public void B3_happiness_eases_from_the_value_before_the_Step_clamped_to_0_to_100()
    {
        var city = Gentle.City(0, 20, city => city.Population.Happiness = 150);

        Gentle.Step(city);

        Assert.Equal(75, city.Population.Happiness, Gentle.Tolerance);
    }

    /// <summary>B3: "when the new value is within HappinessSnap (0.1) of the target, the edge included, it becomes the target": 50.1 against 50 snaps.</summary>
    [Fact]
    public void B3_a_new_value_within_0_1_of_the_target_edge_included_becomes_the_target()
    {
        // From 50.2 toward 50: the new value 50.1 is exactly 0.1 away, so it snaps to 50.
        var city = Gentle.City(0, 20, city => city.Population.Happiness = 50.2);

        Gentle.Step(city);

        Assert.Equal(50, city.Population.Happiness, Gentle.Tolerance);
    }

    /// <summary>B3: a new value farther than 0.1 from the target does not snap: from 50.4, 50.2.</summary>
    [Fact]
    public void B3_a_new_value_more_than_0_1_from_the_target_does_not_snap()
    {
        var city = Gentle.City(0, 20, city => city.Population.Happiness = 50.4);

        Gentle.Step(city);

        Assert.Equal(50.2, city.Population.Happiness, Gentle.Tolerance);
    }

    /// <summary>B3: the city of AC-7 reaches its target of 40 and stays there: 45, 42.5, 41.25, 40.625, 40.3125, 40.15625, then 40.</summary>
    [Fact]
    public void B3_happiness_reaches_its_target_after_a_few_months_and_stays()
    {
        var city = Gentle.Need(Gentle.City(0, 20), transport: true);
        var seen = new List<double>();

        for (var step = 1; step <= 8; step++)
        {
            city.Population.Growth = 0;
            Gentle.Step(city);
            seen.Add(city.Population.Happiness);
        }

        var expected = new[] { 45, 42.5, 41.25, 40.625, 40.3125, 40.15625, 40, 40 };
        Assert.True(
            expected.Zip(seen).All(pair => Math.Abs(pair.First - pair.Second) <= Gentle.Tolerance),
            $"Happiness after Steps 1 to 8: expected {string.Join(" ", expected)}, got {string.Join(" ", seen.Select(value => value.ToString("R", CultureInfo.InvariantCulture)))}.");
    }

    // ---- B4: growth reads the new happiness ----

    [Fact]
    public void B4_growth_reads_happiness_as_before()
    {
        // 100 people, no jobs, happiness 50: growth = immigrants 5 + round(100 x 0.1 x ((50 - 50) + (0 - 50)) / 100) = 0.
        var city = Gentle.Step(Gentle.City(100, 20));

        Assert.Equal(0, city.Population.Growth);
    }
}

/// <summary>Spec 055 "Health": AC-12 to AC-14 and the rules C1 to C4.</summary>
public class GentleHealthTests
{
    private static readonly (int, int) HealthDemand = (1, 5);
    private static readonly (int, int) Care = (1, 4);

    // ---- AC-12 ----

    [Fact]
    public void AC12_before_the_health_need_the_demand_draw_is_made_but_nobody_falls_ill()
    {
        var city = Gentle.City(100, 20);
        var draws = new Draws().Answer(1, 5, 5);

        Gentle.Step(city, draws);

        new Expect055("100 people, 20 houses, no hospital, demand draw 5, no needs, after the Step")
            .Number("Health.Demand", () => city.Health.Demand, 0)
            .Text("Health.demand as read", () => Gentle.Reads(city, "Health", "demand"), "0")
            .Number("Health.UnattendedPatients", () => city.Health.UnattendedPatients, 0)
            .Number("Health.Queue.Count", () => city.Health.Queue.Count, 0)
            .Number("health demand draws asked", () => draws.Count(1, 5), 1)
            .Number("care draws asked", () => draws.Count(1, 4), 0)
            .Check();
    }

    [Fact]
    public void AC12_with_the_health_need_5_fall_ill_and_draw_their_care()
    {
        var city = Gentle.Need(Gentle.City(100, 20), health: true);
        var draws = new Draws().Answer(1, 5, 5);

        Gentle.Step(city, draws);

        new Expect055("100 people, 20 houses, no hospital, demand draw 5, need H, after the Step")
            .Number("Health.Demand", () => city.Health.Demand, 5)
            .Number("Health.UnattendedPatients (5 new patients)", () => city.Health.UnattendedPatients, 5)
            .Number("health demand draws asked", () => draws.Count(1, 5), 1)
            .Number("care draws asked", () => draws.Count(1, 4), 5)
            .Check();
    }

    /// <summary>C1: "so the order of draws does not change": the demand draw is the only draw of a Step without needs.</summary>
    [Fact]
    public void AC12_C1_without_needs_the_Step_asks_exactly_the_health_demand_draw()
    {
        var city = Gentle.City(100, 20);
        var draws = new Draws();

        Gentle.Step(city, draws);

        Assert.True(draws.Asked.SequenceEqual([HealthDemand]), $"The Step asked {draws.Shown}; expected only the health demand draw (1, 5).");
    }

    /// <summary>C1: hospitals can be built and staffed; they have nobody to treat, and patients a host put in the queue still wait.</summary>
    [Fact]
    public void AC12_C1_patients_already_there_are_still_treated_and_still_wait()
    {
        var city = Gentle.City(100, 20, city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            city.Health.Queue.AddRange(Enumerable.Repeat(new Patient(1, 0), 7));
        });

        Gentle.Step(city, new Gentle.Lowest());

        new Expect055("100 people, 1 hospital with 5 staff, 7 patients in the queue set by the host, no needs, after a Step")
            .Number("Health.InRooms.Count (5 admitted and cured)", () => city.Health.InRooms.Count, 0)
            .Number("Health.UnattendedPatients (2 still wait, nobody new)", () => city.Health.UnattendedPatients, 2)
            .Number("Health.WaitingTime", () => city.Health.WaitingTime, 1)
            .Check();
    }

    // ---- AC-13 ----

    [Fact]
    public void AC13_pollution_and_an_outbreak_are_worked_out_and_shown_but_add_no_patient()
    {
        var city = Gentle.City(100, 20, city =>
        {
            city.Industry.BuildingCount = 40;
            city.Environment.AirPollution = 100;
            city.Environment.WaterPollution = 100;
        });
        CitySimulation.ScheduleOutbreak(city);
        var draws = new Draws().Answer(1, 5, 5);

        Gentle.Step(city, draws);

        new Expect055("100 people, 20 houses, 40 workshops, pollution 100 and 100, ScheduleOutbreak, demand draw 5, no needs, after the Step")
            .Number("Utilities.Consumption (setup: 20 + 240)", () => city.Utilities.Consumption, 260)
            .Number("Environment.SicknessBonus", () => city.Environment.SicknessBonus, 4)
            .Number("InternalEvents.ExtraSickness", () => city.InternalEvents.ExtraSickness, 5)
            .Number("Health.Demand", () => city.Health.Demand, 0)
            .Number("Health.UnattendedPatients", () => city.Health.UnattendedPatients, 0)
            .Number("care draws asked", () => draws.Count(1, 4), 0)
            .Check();
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_an_earthquake_before_the_health_need_collapses_a_house_but_injures_nobody()
    {
        var city = Gentle.City(100, 20, city => city.Economy.Budget = 10000);
        city.Grid.Sync(city);
        CitySimulation.ScheduleEarthquake(city, 1);
        var draws = new Draws().Answer(1, 20, 1);

        Gentle.Step(city, draws);

        new Expect055("City Q (100 people, 20 houses on the grid), Strike 1, collapse draw 1, no needs, after the Step")
            .Number("NaturalEvents.BuildingsLost", () => city.NaturalEvents.BuildingsLost, 1)
            .Number("Population.Count", () => city.Population.Count, 95)
            .Number("Health.UnattendedPatients", () => city.Health.UnattendedPatients, 0)
            .Number("care draws asked", () => draws.Count(1, 4), 0)
            .Text("the draws before the health demand draw (Q1)",
                () => string.Join(" ", draws.Asked.TakeWhile(draw => draw != HealthDemand).Select(draw => $"({draw.Min}, {draw.Max})")),
                "(1, 20) (1, 19)")
            .Check();
    }

    /// <summary>C3: once health has appeared M2 works exactly as before: the same city with need H draws the injured's care at Q1.</summary>
    [Fact]
    public void AC14_C3_with_the_health_need_the_injured_draw_their_care_at_Q1()
    {
        var city = Gentle.Need(Gentle.City(100, 20, city => city.Economy.Budget = 10000), health: true);
        city.Grid.Sync(city);
        CitySimulation.ScheduleEarthquake(city, 1);
        var draws = new Draws().Answer(1, 20, 1).Answer(1, 19, 1).Answer(1, 4, 1).Answer(1, 5, 1);

        Gentle.Step(city, draws);

        Assert.True(draws.Asked.SequenceEqual([(1, 20), (1, 19), Care, HealthDemand, Care]),
            $"The Step asked {draws.Shown}; expected the collapse and fire draws, the injured's care, the health demand, then one care draw.");
        Assert.Equal(2, city.Health.UnattendedPatients);
    }

    /// <summary>C4: chance events are not needs: with them on, a young city still meets their draws (only their patients wait).</summary>
    [Fact]
    public void AC14_C4_chance_events_still_draw_in_a_young_city()
    {
        var city = Gentle.City(100, 20, city => city.ChanceEventsOn = true);
        var draws = new Draws();

        Gentle.Step(city, draws);

        Assert.True(draws.Count(1, 100) >= 4,
            $"The Step asked {draws.Shown}; with chance events on, Q3's earthquake chance and I2's three draws are made whatever the needs.");
    }
}

/// <summary>Spec 055 "Crime": AC-15, AC-16 and the rules D1 to D3.</summary>
public class GentleCrimeTests
{
    // ---- AC-15 ----

    [Fact]
    public void AC15_before_the_security_need_crime_stays_0_for_12_Steps()
    {
        var city = Gentle.Need(Gentle.CityH(), health: true);
        var random = new Gentle.Lowest();

        for (var step = 1; step <= 12; step++)
        {
            Gentle.Step(city, random);
            Assert.True(city.Security.Crime == 0, $"Security.Crime after Step {step} of City H with need H only: {city.Security.Crime}, expected 0.");
        }

        Assert.Equal("0", Gentle.Reads(city, "Security", "crime"));
    }

    [Fact]
    public void AC15_a_crime_set_by_the_host_eases_back_to_0_25_then_12()
    {
        var city = Gentle.Need(Gentle.CityH(city => city.Security.Crime = 50), health: true);
        var random = new Gentle.Lowest();

        Gentle.Step(city, random);
        var first = city.Security.Crime;
        Gentle.Step(city, random);

        new Expect055("City H with need H only and Security.Crime 50 set by the host")
            .Number("Security.Crime after a Step", () => first, 25)
            .Number("Security.Crime after the next", () => city.Security.Crime, 12)
            .Check();
    }

    /// <summary>D1: "Only the target is held at 0": a host-set crime is read by happiness at M3 as it is.</summary>
    [Fact]
    public void AC15_D1_before_the_security_need_happiness_reads_the_crime_there_is()
    {
        var city = Gentle.Need(Gentle.CityH(city => city.Security.Crime = 50), health: true);

        Gentle.Step(city, new Gentle.Lowest());

        // Target 50 + 5 (health: nobody waits) - 0.2 x 50 = 45, no security bonus (not a need): happiness 47.5.
        new Expect055("City H with need H only and Security.Crime 50 set by the host, after a Step")
            .Number("Security.HappinessBonus", () => city.Security.HappinessBonus, 0)
            .Number("Population.Happiness", () => city.Population.Happiness, 47.5)
            .Check();
    }

    /// <summary>D1: patrols arrest in proportion to the crime there is, also before the security need.</summary>
    [Fact]
    public void AC15_D1_before_the_security_need_patrols_arrest_in_proportion_to_a_host_set_crime()
    {
        var city = Gentle.Need(Gentle.CityH(city =>
        {
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 6;
            city.Security.PrisonCount = 1;
            city.Security.Crime = 50;
        }), health: true);

        Gentle.Step(city, new Gentle.Lowest());

        // 3 cars on duty x 2 arrests x 50 / 100 = 3; the crime target is 0, so crime eases from 50 to 25.
        new Expect055("City H with 1 station, 6 officers, 1 prison, need H only and Security.Crime 50 set by the host, after a Step")
            .Number("Security.Arrests", () => city.Security.Arrests, 3)
            .Number("Security.Crime", () => city.Security.Crime, 25)
            .Check();
    }

    // ---- AC-16 ----

    [Fact]
    public void AC16_with_the_security_need_crime_appears_gradually_and_the_bonus_goes_once_crime_reaches_10()
    {
        var city = Gentle.Need(Gentle.CityH(), health: true, security: true);
        var random = new Gentle.Lowest();

        Gentle.Step(city, random);

        // Changed by spec 061 (B1): 20 of the 100 are children, so 75 unemployed: raw 0.5 x 75 + 0 + 1 = 38.5, target 39,
        // crime 20 after Step 1 (was 25) and 20 + round(9.5) = 30 after Step 2 (was 37); the bonus still goes at Step 2.
        new Expect055("City H with needs H and S, after Step 1 (raw 0.5 x 75 + 0 + 1 = 38.5)")
            .Number("Population.Happiness (target 60: health +5, security +5)", () => city.Population.Happiness, 55)
            .Number("Health.HappinessBonus", () => city.Health.HappinessBonus, 5)
            .Number("Security.HappinessBonus", () => city.Security.HappinessBonus, 5)
            .Number("Security.Crime", () => city.Security.Crime, 20)
            .Check();

        Gentle.Step(city, random);

        new Expect055("City H with needs H and S, after Step 2 (raw 38.5)")
            .Number("Population.Happiness (spec 061: target 51: health +5, no security bonus, crime 20 gives -4)", () => city.Population.Happiness, 53)
            .Number("Security.HappinessBonus", () => city.Security.HappinessBonus, 0)
            .Number("Security.Crime", () => city.Security.Crime, 30)
            .Check();
    }

    /// <summary>D2: the unhappiness term counts only below 50: 0.3 x max(0, 50 - happiness).</summary>
    [Fact]
    public void AC16_D2_happiness_below_50_adds_crime_and_above_50_does_not()
    {
        // City H with needs H and S and happiness 20 before the Step: no one waits, so the target is 60 and happiness 40;
        // raw = 0.5 x 95 + 0.3 x (50 - 40) + 1 = 51.5, target 52 (51.5 away from zero), crime 26.
        // Changed by spec 061 (B1): 75 unemployed adults, so raw = 0.5 x 75 + 0.3 x 10 + 1 = 41.5, target 42, crime 21.
        var unhappy = Gentle.Need(Gentle.CityH(city => city.Population.Happiness = 20), health: true, security: true);
        // The same with happiness 100 before the Step: happiness 80, raw 48.5, target 49, crime 25 (not lower: no negative term).
        // Changed by spec 061 (B1): raw 38.5, target 39, crime 20.
        var happy = Gentle.Need(Gentle.CityH(city => city.Population.Happiness = 100), health: true, security: true);

        Gentle.Step(unhappy, new Gentle.Lowest());
        Gentle.Step(happy, new Gentle.Lowest());

        new Expect055("City H with needs H and S, happiness 20 or 100 before the Step, after it")
            .Number("Population.Happiness (from 20)", () => unhappy.Population.Happiness, 40)
            .Number("Security.Crime (from 20)", () => unhappy.Security.Crime, 21)
            .Number("Population.Happiness (from 100)", () => happy.Population.Happiness, 80)
            .Number("Security.Crime (from 100)", () => happy.Security.Crime, 20)
            .Check();
    }
}

/// <summary>Spec 055 "Phase-in and bonuses (D-112)": AC-21 to AC-24.</summary>
public class GentleBonusTests
{
    // ---- AC-21 ----

    [Fact]
    public void AC21_a_need_at_month_count_2_counts_three_sixths_then_its_whole_weight()
    {
        var city = Gentle.City(0, 20, city =>
        {
            city.Needs.Transport = true;
            city.Needs.TransportMonths = 2;
        });

        Gentle.Step(city);

        new Expect055("0 people, 20 houses, enough utility, need R with month count 2, after a Step")
            .Number("Needs.TransportMonths", () => city.Needs.TransportMonths, 3)
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, -5)
            .Number("Population.Happiness (target 45)", () => city.Population.Happiness, 47.5)
            .Check();

        for (var step = 0; step < 3; step++)
        {
            city.Population.Growth = 0;
            Gentle.Step(city);
        }

        new Expect055("The same city after 3 more Steps")
            .Number("Needs.TransportMonths", () => city.Needs.TransportMonths, 6)
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, -10)
            .Check();

        city.Population.Growth = 0;
        Gentle.Step(city);

        Assert.Equal(6, city.Needs.TransportMonths);
    }

    /// <summary>A5: the phase-in also scales a served need's gain: a full tower at month count 1 adds a sixth of 10.</summary>
    [Fact]
    public void AC21_A5_a_served_need_in_its_first_month_adds_a_sixth_of_its_weight()
    {
        var city = Gentle.City(0, 20, city =>
        {
            city.Needs.Telecom = true;
            city.Needs.TelecomMonths = 0;
        });
        Gentle.Build(city, "a tower on (1, 2)", "Telecom.build_tower(1, 2)");

        Gentle.Step(city);

        new Expect055("0 people, 20 houses, a tower on (1, 2), Telecom set by the host with month count 0, after a Step")
            .Number("Needs.TelecomMonths", () => city.Needs.TelecomMonths, 1)
            .Number("Telecom.HappinessBonus (1 / 6 x 10)", () => city.Telecom.HappinessBonus, 10.0 / 6)
            .Check();
    }

    /// <summary>A5: "Penalties are not phased in": a health need at month count 1 loses the whole wait and queue penalties.</summary>
    [Fact]
    public void AC21_A5_penalties_are_not_phased_in()
    {
        var city = Gentle.City(100, 20, city =>
        {
            city.Needs.Health = true;
            city.Needs.HealthMonths = 0;
        });

        Gentle.Step(city, new Gentle.Lowest());

        // One new patient waits 1 month, 1 % of the people: target 50 - 10 - 2 = 38 (no health bonus), happiness 44.
        new Expect055("100 people, 20 houses, no hospital, Health set by the host with month count 0, draws 1, after a Step")
            .Number("Needs.HealthMonths", () => city.Needs.HealthMonths, 1)
            .Number("Health.UnattendedPatients", () => city.Health.UnattendedPatients, 1)
            .Number("Population.Happiness", () => city.Population.Happiness, 44)
            .Check();
    }

    // ---- AC-22 ----

    [Fact]
    public void AC22_with_nobody_waiting_the_health_bonus_is_5()
    {
        var city = Gentle.Step(Gentle.Need(Gentle.CityH(), health: true), new Gentle.Lowest());

        new Expect055("City H with need H only, after a Step")
            .Number("Health.UnattendedPatients", () => city.Health.UnattendedPatients, 0)
            .Number("Health.HappinessBonus", () => city.Health.HappinessBonus, 5)
            .Text("Health.happiness_bonus as read", () => Gentle.Reads(city, "Health", "happiness_bonus"), "5")
            .Number("Population.Happiness (target 55)", () => city.Population.Happiness, 52.5)
            .Check();
    }

    [Fact]
    public void AC22_with_a_patient_waiting_the_health_bonus_is_0_and_happiness_44()
    {
        var city = Gentle.Step(
            Gentle.Need(Gentle.CityH(city =>
            {
                city.Health.BuildingCount = 0;
                city.Health.StaffCount = 0;
            }), health: true),
            new Gentle.Lowest());

        new Expect055("City H with no hospital and no staff, need H only, after a Step")
            .Number("Health.UnattendedPatients", () => city.Health.UnattendedPatients, 1)
            .Number("Health.HappinessBonus", () => city.Health.HappinessBonus, 0)
            .Number("Population.Happiness (target 38: -10 for one month waited, -2 for 1 % waiting)", () => city.Population.Happiness, 44)
            .Check();
    }

    /// <summary>B5 (D-182): patients in rooms are not in the queue, so the bonus counts them as cared for, treated or not.</summary>
    [Fact]
    public void AC22_B5_a_patient_in_a_room_with_no_staff_still_leaves_the_bonus()
    {
        var city = Gentle.Step(
            Gentle.Need(Gentle.CityH(city => city.Health.StaffCount = 0), health: true),
            new Gentle.Lowest());

        new Expect055("City H with no staff, need H only, after a Step (its one patient has a room)")
            .Number("Health.InRooms.Count", () => city.Health.InRooms.Count, 1)
            .Number("Health.UnattendedPatients", () => city.Health.UnattendedPatients, 0)
            .Number("Health.HappinessBonus", () => city.Health.HappinessBonus, 5)
            .Check();
    }

    /// <summary>B5: before the health need the bonus is 0, also with nobody waiting.</summary>
    [Fact]
    public void AC22_B5_before_the_health_need_the_bonus_is_0()
    {
        var city = Gentle.Step(Gentle.CityH(), new Gentle.Lowest());

        new Expect055("City H with no need, after a Step")
            .Number("Health.HappinessBonus", () => city.Health.HappinessBonus, 0)
            .Number("Population.Happiness", () => city.Population.Happiness, 50)
            .Check();
    }

    // ---- AC-23 ----

    [Theory]
    [InlineData(0, 5, 52.5)]
    [InlineData(9, 5, 51.6)]
    [InlineData(10, 0, 49)]
    public void AC23_with_the_security_need_crime_below_10_adds_5(double crime, double bonus, double happiness)
    {
        var city = Gentle.Step(Gentle.Need(Gentle.City(0, 20, city => city.Security.Crime = crime), security: true));

        new Expect055($"0 people, 20 houses, enough utility, need S only, Security.Crime {crime} set by the host, after a Step")
            .Number("Security.HappinessBonus", () => city.Security.HappinessBonus, bonus)
            .Number("Population.Happiness", () => city.Population.Happiness, happiness)
            .Check();
    }

    [Fact]
    public void AC23_without_the_security_need_the_bonus_is_0_and_happiness_50()
    {
        var city = Gentle.Step(Gentle.City(0, 20));

        new Expect055("0 people, 20 houses, enough utility, no need, after a Step")
            .Number("Security.HappinessBonus", () => city.Security.HappinessBonus, 0)
            .Text("Security.happiness_bonus as read", () => Gentle.Reads(city, "Security", "happiness_bonus"), "0")
            .Number("Population.Happiness", () => city.Population.Happiness, 50)
            .Check();
    }

    /// <summary>A5 for B5: the security bonus is phased in too: at month count 2 it is 3 x 5 / 6 = 2.5.</summary>
    [Fact]
    public void AC23_A5_the_security_bonus_is_phased_in()
    {
        var city = Gentle.Step(Gentle.City(0, 20, city =>
        {
            city.Needs.Security = true;
            city.Needs.SecurityMonths = 2;
        }));

        Assert.Equal(2.5, city.Security.HappinessBonus, Gentle.Tolerance);
    }

    // ---- AC-24 ----

    [Fact]
    public void AC24_an_educated_city_is_happier_a_tenth_of_its_education_level()
    {
        var city = Gentle.Step(Gentle.City(100, 20, city => city.Education.AdvancedEducated = 100));

        new Expect055("100 people, 20 houses, no needs, every person at ADVANCED, after a Step")
            .Number("Education.education_level as read", () => Gentle.ReadsNumber(city, "Education", "education_level"), 100)
            .Number("Education.HappinessBonus", () => city.Education.HappinessBonus, 10)
            .Number("Education.happiness_bonus as read", () => Gentle.ReadsNumber(city, "Education", "happiness_bonus"), 10)
            .Number("Population.Happiness (target 60)", () => city.Population.Happiness, 55)
            .Check();
    }

    [Fact]
    public void AC24_with_everyone_at_BASIC_the_bonus_is_a_tenth_of_33_33()
    {
        var city = Gentle.Step(Gentle.City(100, 20, city => city.Education.BasicEducated = 100));

        new Expect055("100 people, 20 houses, no needs, every person at BASIC, after a Step")
            .Number("Education.education_level as read", () => Gentle.ReadsNumber(city, "Education", "education_level"), 100.0 / 3)
            .Number("Education.HappinessBonus", () => city.Education.HappinessBonus, 10.0 / 3)
            .Number("Population.Happiness (to two decimals)", () => Math.Round(city.Population.Happiness, 2), 51.67)
            .Check();
    }

    /// <summary>B6: a city with nobody educated gets 0.</summary>
    [Fact]
    public void AC24_B6_a_city_with_nobody_educated_gets_0()
    {
        var city = Gentle.Step(Gentle.City(100, 20));

        Assert.Equal(0, city.Education.HappinessBonus, Gentle.Tolerance);
        Assert.Equal("0", Gentle.Reads(city, "Education", "happiness_bonus"));
    }
}
