using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Emergency;
using ProjectH.Scripting.Tests.ForeignEvents;
using ProjectH.Scripting.Tests.Game;
using ProjectH.Scripting.Tests.ServiceBudgets;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests.Children;

// Spec 061 - Children: a fifth of the people are children, who never work and only study at basic schools.
// The Scripting criteria (AC-1 to AC-12, AC-14 to AC-17) and the edges of sections A to F the spec states are here; the
// game (AC-13) is in Game/ChildrenGameTests.cs (game/tests/godot/spec061_children.gd).
//
// As the spec says: "Script examples import the modules they use and run on a new CityState() unless said otherwise. 'Step'
// is one CitySimulation.Step with a scripted random source answering every draw with its upper limit unless said otherwise;
// with chance events on (the default) none happens. A criterion that answers a draw lower than its upper limit turns chance
// events off (D-171), so the Step asks only M2's draws. 'Enough utility' means Utilities.Ordered set to the month's
// consumption. The host sets Population.Growth to 0 before every Step unless said otherwise. No need is set by the host
// unless said otherwise; a need it sets is set as in spec 055 (month count 6)." "Enough utility" is Utility.OrderConsumption
// right before the Step (Support/Utility.cs).
//
// Earlier tests restated by this spec (its note for the qa-agent), each with a "changed by spec 061" comment: every test
// that failed only by this spec's rules on a prototype of it, listed in the RED report. Where the spec's "At RED" decisions
// restate a setup instead (the full-chain city of spec 050 AC-5 at 75 people, spec 041 A3 with 6 prisoners, spec 044's
// crime setups at NONE 22 / ADVANCED 78 and 24 / 76, spec 050's hiring cases at 88 and 25 people), the setup moves and the
// results hold.

/// <summary>Helpers shared by the spec 061 tests.</summary>
internal static class Children061
{
    /// <summary>F3, written here from the spec so the tests do not read the value under test.</summary>
    public const double ChildShare = 20;

    /// <summary>F2's two descriptions, exactly.</summary>
    public const string ChildrenText = "Children living in the city, a fifth of the people. They never work and only go to basic school.";
    public const string EmploymentRateText = "The percentage of adults working this month: those with a job, less those lying in a hospital room.";

    /// <summary>employment_rate's description before this spec (spec 059), which must be gone.</summary>
    public const string OldEmploymentRateText = "The percentage of people working this month: those with a job, less those lying in a hospital room.";

    /// <summary>Population's variables before this spec (spec 059 D1), in order.</summary>
    public static readonly string[] PopulationBefore = ["count", "growth", "happiness", "employment_rate", "needs", "next_need_at", "off_work"];

    /// <summary>Every draw answered with its upper limit: no chance event.</summary>
    public sealed class Upper : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => maxInclusive;
    }

    /// <summary>AC-6: every draw answered 1 (with chance events off only M2 draws: one patient, cured at once).</summary>
    public sealed class Ones : IRandomSource
    {
        public List<(int Min, int Max)> Asked { get; } = [];

        public int Next(int minInclusive, int maxInclusive)
        {
            Asked.Add((minInclusive, maxInclusive));
            return 1;
        }
    }

    /// <summary>A source that fails the test if any draw is asked (AC-14).</summary>
    public sealed class Throwing : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => throw new InvalidOperationException($"A draw ({minInclusive}, {maxInclusive}) was asked.");
    }

    /// <summary>One Step with <paramref name="random"/> (every draw's upper limit when null), Growth 0 set by the host first.</summary>
    public static CityState Step(CityState city, IRandomSource? random = null)
    {
        city.Population.Growth = 0;
        new CitySimulation(random ?? new Upper()).Step(city);
        return city;
    }

    /// <summary>"Enough utility", Growth 0, then a Step.</summary>
    public static CityState StepWithEnoughUtility(CityState city, IRandomSource? random = null)
    {
        city.Population.Growth = 0;
        Utility.OrderConsumption(city);
        return Step(city, random);
    }

    /// <summary>Runs a script on <paramref name="city"/>: the imports first, then <paramref name="lines"/>.</summary>
    public static RunOutcome Run(CityState city, string label, string[] imports, params string[] lines)
        => Script.Run(Script.Listing([.. imports.Select(module => $"import {module}"), .. lines]), City.Options(city), $"061 {label}");

    /// <summary>What a script reads, or the exception, so a mismatch is listed rather than thrown.</summary>
    public static string Reads(CityState city, string module, string name) => Budget059.Reads(city, module, name);

    /// <summary>A value read through the contract, or the exception it throws.</summary>
    public static string Safe<T>(Func<T> read) => Budget059.Safe(read);

    public static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>The city of AC-3 (and AC-12, AC-17): 100 people, 20 houses, 5 workshops, no shop.</summary>
    public static CityState Ac3City()
        => City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Industry.BuildingCount = 5;
        });

    /// <summary>Puts <paramref name="count"/> prisoners in, each with <paramref name="monthsLeft"/> months left.</summary>
    public static void Prisoners(CityState city, int count, int monthsLeft = 6)
    {
        for (var i = 0; i < count; i++)
        {
            city.Security.Inmates.Add(new Prisoner(monthsLeft));
        }
    }

    /// <summary>The Population variables of CityModules.All, or an empty list when Population is missing.</summary>
    public static string[] PopulationVariables()
        => CityModules.All.FirstOrDefault(module => module.Name == "Population")?.Variables.ToArray() ?? [];
}

/// <summary>Spec 061 AC-1, AC-2, AC-9, AC-10, AC-14 and AC-15: the new variable, read live, its texts and its state.</summary>
public class ChildrenVariableTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_CityModules_All_lists_Populations_variables_as_before_followed_by_children()
    {
        string[] expected = [.. Children061.PopulationBefore, "children"];

        Assert.Equal(expected, Children061.PopulationVariables());
    }

    [Fact]
    public void AC1_on_a_new_city_Population_children_is_0()
        => Children061.Run(new CityState(), "children on a new city", ["Population"], "print(Population.children)")
            .ShouldSucceedPrinting("0");

    [Fact]
    public void AC1_assigning_Population_children_is_a_Runtime_error_naming_children_and_read_only()
        => Children061.Run(new CityState(), "children = 1", ["Population"], "Population.children = 1")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: ["children", "read-only"], prints: []);

    // ---- AC-2 ----

    /// <summary>AC-2, A1: floor(count x 20 / 100), read at once with no Step, by a script and through the contract.</summary>
    [Theory]
    [InlineData(100, "20")]
    [InlineData(7, "1")]
    [InlineData(5, "1")]
    [InlineData(4, "0")]
    public void AC2_children_is_read_live_from_the_count(int count, string children)
    {
        var city = City.Make(city => city.Population.Count = count);

        new Budget059.Expect($"Population.Count {count} set by the host, no Step")
            .Reads(city, "Population", "children", children)
            .Text("PopulationState.Children", Children061.Safe(() => city.Population.Children), children)
            .Check();
    }

    /// <summary>A1: read live, so a host changing the count changes children at once.</summary>
    [Fact]
    public void AC2_A1_children_follows_a_count_the_host_changes()
    {
        var city = City.Make(city => city.Population.Count = 100);
        var before = Children061.Reads(city, "Population", "children");
        city.Population.Count = 150;

        new Budget059.Expect("Population.Count 100, then 150, set by the host")
            .Text("children at 100", before, "20")
            .Reads(city, "Population", "children", "30")
            .Check();
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_with_no_people_children_is_0_and_after_a_Step_employment_rate_is_0()
    {
        var city = new CityState();
        var before = Children061.Reads(city, "Population", "children");
        var thrown = Record.Exception(() => Children061.Step(city));

        new Budget059.Expect("A city with 0 people, after a Step")
            .Text("children before the Step", before, "0")
            .Text("the Step", thrown is null ? "no exception" : $"{thrown.GetType().Name}: {thrown.Message}", "no exception")
            .Reads(city, "Population", "children", "0")
            .Reads(city, "Population", "employment_rate", "0")
            .Check();
    }

    // ---- AC-10 ----

    /// <summary>AC-10, F2: the two texts exactly, each at most 120 characters; every other Population text, off_work's included, unchanged.</summary>
    [Fact]
    public void AC10_Describe_returns_exactly_the_texts_of_F2_and_Populations_other_texts_are_unchanged()
    {
        var expect = new Budget059.Expect("CityModules.Describe(\"Population\", ...)");
        foreach (var (member, text) in new[] { ("children", Children061.ChildrenText), ("employment_rate", Children061.EmploymentRateText) })
        {
            Assert.True(text.Length <= 120, $"Setup: F2's text for {member} has {text.Length} characters.");
            expect.Text(member, Children061.Safe(() => CityModules.Describe("Population", member)), text);
        }

        foreach (var member in new[] { "count", "growth", "happiness", "needs", "next_need_at", "off_work" })
        {
            var before = DescriptionsTests.TableD.Single(row => row.Module == "Population" && row.Member == member).Text;
            expect.Text($"{member} (unchanged)", Children061.Safe(() => CityModules.Describe("Population", member)), before);
        }

        expect.Check();
    }

    /// <summary>
    /// AC-10: each text appears literally once in the .cs files under game/ outside game/tests/, in a file under
    /// game/Scripting/API/, and the old employment_rate text appears nowhere there.
    /// </summary>
    [Fact]
    public void AC10_each_text_is_written_once_under_Scripting_API_and_the_old_text_nowhere()
    {
        var files = Directory.EnumerateFiles(GameFiles.Root, "*.cs", SearchOption.AllDirectories)
            .Select(GameFiles.Relative)
            .Where(path => !path.StartsWith("tests/", StringComparison.Ordinal) && !path.Contains("/bin/", StringComparison.Ordinal)
                && !path.Contains("/obj/", StringComparison.Ordinal) && !path.StartsWith(".godot/", StringComparison.Ordinal))
            .ToArray();
        var problems = new List<string>();
        foreach (var (member, text) in new[] { ("children", Children061.ChildrenText), ("employment_rate", Children061.EmploymentRateText) })
        {
            var found = files.SelectMany(file => Enumerable.Repeat(file, Occurrences(file, text))).ToArray();
            if (found.Length != 1 || !found[0].StartsWith("Scripting/API/", StringComparison.Ordinal))
            {
                problems.Add($"Population.{member}: found {(found.Length == 0 ? "nowhere" : string.Join(", ", found))}");
            }
        }

        var old = files.Where(file => Occurrences(file, Children061.OldEmploymentRateText) > 0).ToArray();
        if (old.Length > 0)
        {
            problems.Add("the old employment_rate text is still in " + string.Join(", ", old));
        }

        Assert.True(problems.Count == 0, "AC-10, F2:\n  " + string.Join("\n  ", problems));
    }

    private static int Occurrences(string relative, string text)
        => Regex.Matches(File.ReadAllText(GameFiles.PathOf(relative)), Regex.Escape(text)).Count;

    [Fact]
    public void AC10_F3_Tuning_has_the_const_ChildShare_20()
    {
        var field = typeof(Tuning).GetField("ChildShare", BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, "Tuning has no public static field ChildShare (spec 061 F3: 20).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, "Tuning.ChildShare is not a const field.");
        Assert.Equal(Children061.ChildShare, Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture));
    }

    [Fact]
    public void AC10_code_assistance_after_Population_dot_offers_exactly_its_8_members_children_among_them()
        => Suggests("Attribute: count growth happiness employment_rate needs next_need_at off_work children", "import Population\nPopulation.|");

    [Fact]
    public void AC10_the_suggestion_children_carries_its_F2_description()
    {
        var suggestion = Suggest("import Population\nPopulation.|").SingleOrDefault(candidate => candidate.Name == "children");

        Assert.True(suggestion is not null, "No suggestion named children after Population.");
        Assert.Equal(Children061.ChildrenText, suggestion!.Description);
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_A3_a_failed_city_keeps_its_employment_rate_and_children_is_read_live()
    {
        var city = City.Make(city =>
        {
            city.Economy.Failed = true;
            city.Population.Count = 100;
            city.Population.EmploymentRate = 40;
        });

        var thrown = Record.Exception(() => new CitySimulation(new Children061.Throwing()).Step(city));

        new Budget059.Expect("A failed city with 100 people and employment rate 40, after a Step that asks no draw")
            .Text("the Step", thrown is null ? "no exception" : $"{thrown.GetType().Name}: {thrown.Message}", "no exception")
            .Reads(city, "Population", "employment_rate", "40")
            .Reads(city, "Population", "children", "20")
            .Number("PopulationState.Children", () => city.Population.Children, 20)
            .Check();
    }

    // ---- AC-15 ----

    /// <summary>A4, Contract: PopulationState.Children is a public read-only int (no setter for the host).</summary>
    [Fact]
    public void AC15_Contract_PopulationState_Children_is_a_read_only_int()
    {
        var property = typeof(PopulationState).GetProperty("Children", BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, "PopulationState has no public property Children (spec 061 Contract).");
        Assert.Equal(typeof(int), property!.PropertyType);
        Assert.True(property.SetMethod is null || !property.SetMethod.IsPublic, "PopulationState.Children has a public setter; the Contract makes it read-only.");
    }

    /// <summary>AC-15: spec 042's snapshot (FireClock.Everything here) reads Population.children without throwing, on a new city and after a Step.</summary>
    [Fact]
    public void AC15_the_snapshot_reads_children_on_a_new_city_and_after_a_Step()
    {
        var city = new CityState();
        var fresh = FireClock.Everything(city);
        var steppedCity = Children061.StepWithEnoughUtility(City.Make(stepped =>
        {
            stepped.Population.Count = 100;
            stepped.Housing.BuildingCount = 20;
        }));
        var afterStep = FireClock.Everything(steppedCity);

        new Budget059.Expect("FireClock.Everything")
            .Text("on a new city, the line of Population.children", Line(fresh, "Population.children"), "Population.children = 0")
            .Text("after a Step of 100 people in 20 houses, the line of Population.children", Line(afterStep, "Population.children"), "Population.children = 20")
            .Check();
    }

    /// <summary>AC-15, A1, A4: a host count of -5 gives 0 and int.MaxValue gives 429496729, without throwing or overflowing.</summary>
    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(int.MaxValue, 429496729)]
    [InlineData(int.MinValue, 0)]
    public void AC15_a_host_count_never_makes_children_throw_or_overflow(int count, int children)
    {
        var city = City.Make(city => city.Population.Count = count);

        new Budget059.Expect($"Population.Count {count} written by the host")
            .Text("PopulationState.Children", Children061.Safe(() => city.Population.Children), children.ToString(CultureInfo.InvariantCulture))
            .Reads(city, "Population", "children", children.ToString(CultureInfo.InvariantCulture))
            .Text("the line of Population.children in FireClock.Everything", Line(FireClock.Everything(city), "Population.children"),
                $"Population.children = {children.ToString(CultureInfo.InvariantCulture)}")
            .Check();
    }

    /// <summary>
    /// AC-15, A4, B1, B2: prisoners and children above the count. 10 people, 2 houses, 1 prison, 9 prisoners put in by the
    /// host with 6 months left each, 1 shop with 5 jobs, enough utility (13): after the Step every shop worker is let go
    /// (10 - 2 - 9 is below 0), nobody is unemployed, so nobody is arrested.
    /// </summary>
    [Fact]
    public void AC15_with_prisoners_and_children_above_the_count_every_worker_is_let_go_and_nobody_is_arrested()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 10;
            city.Housing.BuildingCount = 2;
            city.Security.PrisonCount = 1;
            Children061.Prisoners(city, 9);
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = 5;
        });
        Assert.Equal(13, Utility.Consumption(city));

        Children061.StepWithEnoughUtility(city);

        new Budget059.Expect("10 people, 9 prisoners, 1 shop with 5 jobs, after the Step")
            .Reads(city, "Commercial", "jobs", "0")
            .Reads(city, "Security", "prisoners", "9")
            .Reads(city, "Population", "children", "2")
            .Reads(city, "Population", "employment_rate", "0")
            .Reads(city, "Security", "arrests", "0")
            .Check();
    }

    private static string Line(string everything, string prefix)
        => everything.Split('\n').FirstOrDefault(line => line.StartsWith(prefix + " = ", StringComparison.Ordinal)) ?? $"<no line {prefix}>";
}

/// <summary>Spec 061 AC-3 to AC-5, AC-11, AC-12 and AC-17: children never work (section B).</summary>
public class ChildrenWorkTests
{
    // ---- AC-3 ----

    /// <summary>AC-3, B1, B3: 100 people, 20 houses, 5 workshops, enough utility (50): 50, 80, 80 jobs; rate 62.5, 100, 100.</summary>
    [Fact]
    public void AC3_children_never_work_jobs_50_80_80_and_the_rate_62_5_100_100()
    {
        var city = Children061.Ac3City();
        Assert.Equal(50, Utility.Consumption(city));

        var seen = new List<string>();
        for (var step = 1; step <= 3; step++)
        {
            Children061.StepWithEnoughUtility(city);
            seen.Add($"{step}: {Children061.Reads(city, "Industry", "jobs")} {Children061.Reads(city, "Population", "employment_rate")}");
        }

        Assert.Equal(["1: 50 62.5", "2: 80 100", "3: 80 100"], seen);
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_with_5_people_Health_hire_staff_returns_true_4_times_then_false()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 5;
            city.Housing.BuildingCount = 1;
            city.Health.BuildingCount = 1;
        });

        Children061.Run(city, "hire_staff x5", ["Health"], "for i in range(0, 5):", "    print(Health.hire_staff())")
            .ShouldSucceedPrinting("true", "true", "true", "true", "false");
    }

    /// <summary>B1: every hire_staff() reads the shared term; with 5 people the child is never hired (4 hires, then false).</summary>
    [Theory]
    [InlineData("Security")]
    [InlineData("Emergency")]
    public void AC4_B1_hire_staff_of_each_service_stops_at_the_adults(string module)
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 5;
            city.Housing.BuildingCount = 1;
            if (module == "Security")
            {
                city.Security.BuildingCount = 1;
            }
            else
            {
                city.Emergency.BuildingCount = 1;
            }
        });

        Children061.Run(city, $"{module}.hire_staff x5", [module], "for i in range(0, 5):", $"    print({module}.hire_staff())")
            .ShouldSucceedPrinting("true", "true", "true", "true", "false");
    }

    [Fact]
    public void AC4_B1_Education_hire_staff_stops_at_the_adults()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 5;
            city.Housing.BuildingCount = 1;
            city.Education.BasicSchools = 2;
        });

        Children061.Run(city, "Education.hire_staff x5", ["Education"], "for i in range(0, 5):", "    print(Education.hire_staff(EducationLevel.BASIC))")
            .ShouldSucceedPrinting("true", "true", "true", "true", "false");
    }

    // ---- AC-5 ----

    /// <summary>AC-5, B2: 10 people, 2 houses, 1 workshop with 10 jobs set by the host: 2 are let go at M4 step 2, nobody hired back.</summary>
    [Fact]
    public void AC5_M4_step_2_lets_the_workers_above_the_adults_go()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 10;
            city.Housing.BuildingCount = 2;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 10;
        });
        Assert.Equal(8, Utility.Consumption(city));

        Children061.StepWithEnoughUtility(city);

        new Budget059.Expect("10 people, 1 workshop with 10 jobs, after the Step")
            .Reads(city, "Industry", "jobs", "8")
            .Reads(city, "Population", "employment_rate", "100")
            .Check();
    }

    // ---- AC-11 ----

    /// <summary>AC-11, B4: spec 059 AC-12's city: off_work stays over the whole count, the rate is over adults (25).</summary>
    [Fact]
    public void AC11_patients_stay_off_work_over_the_whole_count_and_the_rate_is_25()
    {
        var city = Budget059.Ac12City();
        Assert.Equal(36, Utility.Consumption(city));

        Children061.StepWithEnoughUtility(city);
        var hired = Children061.Run(city, "hire_staff after the Step", ["Health"], "print(Health.hire_staff())");

        new Budget059.Expect("Spec 059 AC-12's city after the Step (5 in rooms, 21 employed, 80 adults)")
            .Number("patients in rooms", () => city.Health.InRooms.Count, 5)
            .Reads(city, "Population", "off_work", "1")
            .Reads(city, "Population", "employment_rate", "25")
            .Reads(city, "Economy", "tax_revenue", "200")
            .Text("Health.hire_staff() after the Step (59 unemployed)", string.Join(" ", hired.Printed), "true")
            .Check();
    }

    // ---- AC-12 ----

    [Fact]
    public void AC12_the_Charts_employment_rate_series_follows_the_rate_62_5_100_100()
    {
        var city = Children061.Ac3City();
        var history = new CityHistory();
        for (var month = 1; month <= 3; month++)
        {
            Children061.StepWithEnoughUtility(city);
            history.Record(city, 1, month);
        }

        Assert.Equal([62.5, 100, 100], history.Series("Population.employment_rate"));
    }

    // ---- AC-17 ----

    /// <summary>
    /// AC-17, B5 (D-184): in the city of AC-3 (no shop, so the chain share is 0), Industry.demand is 19 after Step 1
    /// (target 100 x 30 / 80 = 37.5, eased from 0) and 9 after Step 2 (target 0, eased from 19).
    /// </summary>
    [Fact]
    public void AC17_basic_industry_demand_counts_only_adults_19_then_9()
    {
        var city = Children061.Ac3City();
        city.Industry.Demand = 0;

        var seen = new List<string>();
        for (var step = 1; step <= 2; step++)
        {
            Children061.StepWithEnoughUtility(city);
            seen.Add($"{step}: {Children061.Reads(city, "Industry", "demand")}");
        }

        Assert.Equal(["1: 19", "2: 9"], seen);
    }

    /// <summary>
    /// AC-17, B5: 10 people, 2 houses, 1 prison with 2 prisoners (6 months left), 1 workshop, enough utility (16): 6 jobs,
    /// rate 75 (6 of 8 adults), demand 0 (prisoners do not raise it; counting them would give 25, over the whole count 40).
    /// </summary>
    [Fact]
    public void AC17_prisoners_do_not_raise_the_basic_industry_demand()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 10;
            city.Housing.BuildingCount = 2;
            city.Security.PrisonCount = 1;
            Children061.Prisoners(city, 2);
            city.Industry.BuildingCount = 1;
        });
        Assert.Equal(16, Utility.Consumption(city));

        Children061.StepWithEnoughUtility(city);

        new Budget059.Expect("10 people, 2 prisoners, 1 workshop, after the Step")
            .Reads(city, "Industry", "jobs", "6")
            .Reads(city, "Population", "employment_rate", "75")
            .Reads(city, "Industry", "demand", "0")
            .Check();
    }
}

/// <summary>Spec 061 AC-6 and AC-7: crime (section C) and schooling (section D).</summary>
public class ChildrenCrimeAndSchoolTests
{
    /// <summary>City H of spec 040 (100 people, 20 houses, 1 hospital with 5 staff), needs H and S, happiness 50, chance events off.</summary>
    private static CityState CityH(int none, int basic, int middle)
        => Budget059.NeedS(Budget059.NeedH(City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            city.Population.Happiness = 50;
            city.Education.Uneducated = none;
            city.Education.BasicEducated = basic;
            city.Education.MiddleEducated = middle;
            city.ChanceEventsOn = false;
        })));

    // ---- AC-6 ----

    /// <summary>
    /// AC-6, C1, C2: unemployed 75 (100 - 20 - 5); raw = 0.5 x 75 + 0.3 x 0 + min(20, 1) = 38.5; share (50 - 20) / 80 =
    /// 0.375; no police; target 14.4375; crime eases from 0 to 7.
    /// </summary>
    [Fact]
    public void AC6_children_commit_no_crime_crime_7_with_half_uneducated()
    {
        var city = CityH(none: 50, basic: 0, middle: 50);
        Assert.Equal(30, Utility.Consumption(city));

        Children061.StepWithEnoughUtility(city, new Children061.Ones());

        new Budget059.Expect("City H, Uneducated 50 and MiddleEducated 50, after one Step")
            .Reads(city, "Security", "crime", "7")
            .Check();
    }

    /// <summary>AC-6, C1: with Uneducated 20 and MiddleEducated 80 every low-educated person is a child: share 0, crime 0.</summary>
    [Fact]
    public void AC6_C1_when_every_low_educated_person_is_a_child_crime_is_0()
    {
        var city = CityH(none: 20, basic: 0, middle: 80);

        Children061.StepWithEnoughUtility(city, new Children061.Ones());

        new Budget059.Expect("City H, Uneducated 20 and MiddleEducated 80, after one Step")
            .Reads(city, "Security", "crime", "0")
            .Check();
    }

    /// <summary>C1: children at BASIC are taken out too (children_basic after children_none).</summary>
    [Fact]
    public void AC6_C1_children_at_basic_are_taken_out_of_the_share_too()
    {
        // 10 at NONE and 40 at BASIC: children 10 at NONE and 10 at BASIC; share (50 - 20) / 80 = 0.375, crime 7 as AC-6.
        var city = CityH(none: 10, basic: 40, middle: 50);

        Children061.StepWithEnoughUtility(city, new Children061.Ones());

        new Budget059.Expect("City H, Uneducated 10, BasicEducated 40 and MiddleEducated 50, after one Step")
            .Reads(city, "Security", "crime", "7")
            .Check();
    }

    /// <summary>C1: arrests take at most floor(unemployed x share), the unemployed being adults (B1).</summary>
    [Fact]
    public void AC6_C1_arrests_are_at_most_the_adult_unemployed_times_the_share()
    {
        // City H plus 2 stations with 12 officers (the patrols could arrest 12), 1 prison, crime 100; NONE 30, MIDDLE 70:
        // unemployed 100 - 20 - 5 - 12 = 63, share (30 - 20) / 80 = 0.125, so floor(63 x 0.125) = 7 arrests. Before this
        // spec: 83 unemployed, share 0.3, 24, capped by the patrols at 12.
        var city = CityH(none: 30, basic: 0, middle: 70);
        city.Security.BuildingCount = 2;
        city.Security.StaffCount = 12;
        city.Security.PrisonCount = 1;
        city.Security.Crime = 100;

        Children061.StepWithEnoughUtility(city, new Children061.Ones());

        new Budget059.Expect("City H plus two staffed stations and a prison, crime 100, NONE 30 and MIDDLE 70, after the Step")
            .Reads(city, "Security", "arrests", "7")
            .Check();
    }

    // ---- AC-7 ----

    /// <summary>
    /// AC-7, D1: 100 people, 20 houses, BASIC 50 and MIDDLE 50, 2 high schools with 3 middle teachers each, enough utility
    /// (30): 60 middle seats, 30 middle students (50 at BASIC, 20 of them children).
    /// </summary>
    [Fact]
    public void AC7_only_adults_go_to_high_school_30_students_of_60_seats()
    {
        var city = AC7City();
        Assert.Equal(30, Utility.Consumption(city));

        Children061.StepWithEnoughUtility(city);

        new Budget059.Expect("100 people, BASIC 50 and MIDDLE 50, 2 high schools with 6 teachers, after the Step")
            .Number("Education.Seats(MIDDLE)", () => city.Education.Seats(EducationLevel.Middle), 60)
            .Text("students(EducationLevel.MIDDLE)", Students(city, "MIDDLE"), "30")
            .Check();
    }

    /// <summary>D1, step 5: in a second month no more adults at BASIC are left to join (30 study already).</summary>
    [Fact]
    public void AC7_D1_in_a_second_month_nobody_else_joins_the_high_schools()
    {
        var city = AC7City();
        Children061.StepWithEnoughUtility(city);
        var first = Students(city, "MIDDLE");
        Children061.StepWithEnoughUtility(city);

        Assert.Equal("30 then 30", $"{first} then {Students(city, "MIDDLE")}");
    }

    /// <summary>
    /// D1, step 3: drop-outs keep at most the adults at BASIC. After AC-7's month the host moves 10 people from BASIC to
    /// MIDDLE (NONE 0, BASIC 40, MIDDLE 60): 20 of the 40 at BASIC are children, so 10 of the 30 students drop out.
    /// </summary>
    [Fact]
    public void AC7_D1_middle_students_above_the_adults_at_basic_drop_out()
    {
        var city = AC7City();
        Children061.StepWithEnoughUtility(city);
        var first = Students(city, "MIDDLE");
        city.Education.Uneducated = 0;
        city.Education.BasicEducated = 40;
        city.Education.MiddleEducated = 60;
        Children061.StepWithEnoughUtility(city);

        Assert.Equal("30 then 20", $"{first} then {Students(city, "MIDDLE")}");
    }

    private static CityState AC7City()
        => City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Education.BasicEducated = 50;
            city.Education.MiddleEducated = 50;
            city.Education.MiddleSchools = 2;
            city.Education.MiddleTeachers = 6;
        });

    /// <summary>D1: basic schools still fill from everyone at NONE, children among them (more seats than adults: all 100 study).</summary>
    [Fact]
    public void AC7_D1_basic_schools_fill_from_everyone_at_NONE_children_among_them()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Education.Uneducated = 100;
            city.Education.BasicSchools = 4;
            city.Education.BasicTeachers = 12;
        });
        Children061.StepWithEnoughUtility(city);
        Assert.True(city.Education.Seats(EducationLevel.Basic) >= 100, $"Setup: 4 schools give {city.Education.Seats(EducationLevel.Basic)} basic seats, fewer than 100.");

        new Budget059.Expect("100 people at NONE, 4 schools, after the Step")
            .Text("students(EducationLevel.BASIC)", Students(city, "BASIC"), "100")
            .Reads(city, "Population", "children", "20")
            .Check();
    }

    private static string Students(CityState city, string level)
    {
        var outcome = Children061.Run(city, $"students({level})", ["Education"], $"print(Education.students(EducationLevel.{level}))");
        return outcome.Printed.Count == 1 ? outcome.Printed[0] : $"<{outcome.Result?.Error?.Message ?? "no print"}>";
    }
}

/// <summary>Spec 061 AC-8 and section E: needs, houses and arrivals unchanged.</summary>
public class ChildrenUnchangedTests
{
    /// <summary>
    /// AC-8, E1, E2, D2: 145 people, 40 houses, growth 5 set by the host (not reset): the count reaches 150, children 30,
    /// the health need appears at 150 (children included), and the 5 arrivals took D-128's cycle (148, 1, 1).
    /// </summary>
    [Fact]
    public void AC8_needs_and_arrivals_count_children_150_people_30_children_needs_1()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 145;
            city.Housing.BuildingCount = 40;
            city.Population.Growth = 5;
        });

        new CitySimulation(new Children061.Upper()).Step(city);

        new Budget059.Expect("145 people, 40 houses, growth 5, after the Step")
            .Reads(city, "Population", "count", "150")
            .Reads(city, "Population", "children", "30")
            .Reads(city, "Population", "needs", "1")
            .Reads(city, "Education", "uneducated", "148")
            .Reads(city, "Education", "basic_educated", "1")
            .Reads(city, "Education", "middle_educated", "1")
            .Check();
    }

    /// <summary>AC-8, E1: 100 people in 20 houses with growth 5: the count stays 100 (a child takes a place like anyone).</summary>
    [Fact]
    public void AC8_E1_a_child_takes_a_house_place_like_anyone()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Population.Growth = 5;
        });

        new CitySimulation(new Children061.Upper()).Step(city);

        new Budget059.Expect("100 people, 20 houses, growth 5, after the Step")
            .Reads(city, "Population", "count", "100")
            .Reads(city, "Population", "children", "20")
            .Check();
    }
}

/// <summary>Spec 061 AC-16: no constant written outside Tuning.</summary>
public class ChildrenNumbersTests
{
    /// <summary>
    /// AC-16: "Comment lines, line-end comments and string literals aside, CitySimulation.cs, CityState.cs, Education.cs and
    /// Security.cs write no 20 and no 0.2." As built there is no Education.cs or Security.cs: those are the .cs files under
    /// game/Scripting/ whose name starts with Education or Security (EducationState.cs, EducationLevel.cs, SecurityState.cs),
    /// read each run (as spec 059 AC-17 and spec 060 AC-18 read them).
    /// </summary>
    [Theory]
    [InlineData("20")]
    [InlineData("0.2")]
    public void AC16_the_step_the_city_state_and_the_Education_and_Security_files_write_no_child_share(string number)
    {
        var banned = new Regex(@"(?<![\w.])" + Regex.Escape(number) + @"(0*)?([eE][+-]?\d+)?[dDmMfFlLuU]*(?![\w.])");
        var files = Directory.EnumerateFiles(GameFiles.PathOf("Scripting"), "*.cs", SearchOption.AllDirectories)
            .Select(GameFiles.Relative)
            .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
            .Where(path => Path.GetFileName(path) is var name
                && (name.StartsWith("Education", StringComparison.Ordinal) || name.StartsWith("Security", StringComparison.Ordinal)))
            .Append("Scripting/Simulation/CitySimulation.cs")
            .Append("Scripting/API/CityState.cs")
            .Distinct()
            .ToArray();
        Assert.Contains("Scripting/API/EducationState.cs", files);
        Assert.Contains("Scripting/API/SecurityState.cs", files);

        var found = files.SelectMany(file => Energy.CodeOutsideCommentsAndStrings(file)
                .Where(line => banned.IsMatch(line.Code))
                .Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}"))
            .ToArray();

        Assert.True(found.Length == 0, $"These lines write {number} instead of reading Tuning.ChildShare:\n" + string.Join("\n", found));
    }

    [Fact]
    public void AC16_no_Godot_side_file_names_Tuning_ChildShare()
    {
        var pattern = new Regex(@"\bTuning\.ChildShare\b");
        var files = new[] { "UI", "Entities", "Stages" }.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));

        var found = files.SelectMany(file => Energy.CodeOutsideCommentsAndStrings(file).Where(line => pattern.IsMatch(line.Code))
            .Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}")).ToArray();

        Assert.True(found.Length == 0, "The Godot side names Tuning.ChildShare:\n" + string.Join("\n", found));
    }
}
