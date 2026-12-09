using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Emergency;
using ProjectH.Scripting.Tests.ForeignEvents;
using ProjectH.Scripting.Tests.Game;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests.Research;

// Spec 060 - Research centre: a building of its own that gives offices and high-tech workshops 10 % more revenue per worker.
// The Scripting criteria (AC-1 to AC-8, AC-11, AC-13 to AC-18) and the edges of sections A to C the spec states are here;
// the game (AC-9, AC-10, AC-12) is in Game/ResearchCentreGameTests.cs (game/tests/godot/spec060_research_centre.gd and
// game/tests/godot/spec060_editor_and_sandbox.gd).
//
// As the spec says: "Script examples import the modules they use and run on a new CityState() unless said otherwise.
// 'Step' is one CitySimulation.Step with a scripted random source answering every draw with its upper limit unless said
// otherwise; with chance events on (the default) none happens. 'Enough utility' means Utilities.Ordered set to the month's
// consumption, centres included. The host sets Population.Growth 0 before each Step; no need is set (spec 055), so nobody
// falls ill. Research centres in a setup are set by the host (ResearchCentres)." "Enough utility" is
// Utility.OrderConsumption right before the Step (Support/Utility.cs, which counts the centres since this spec).
//
// Earlier tests restated by this spec (its note for the qa-agent), each with a "changed by spec 060" comment:
// - Building types: World/UtilityPlantPlacementTests (the full BuildingType list), World/LeisureGridTests (University is no
//   longer right before Park). The other placement tests read the end of the enum, which is unchanged.
// - Education's members: Education/EducationModuleTests (AC1_ variables and methods, counts), ServiceBudgets (AC2_ the
//   Education variables, AC16_D1 the longest Education name, which C2 allows to grow), CodeAssistance/EducationCodeAssistTests
//   (22 -> 27 members), the description tables and member counts that list every member (see the comments there).
// - Godot checks: spec007, spec011 (sandbox and editor alone), spec043 (E2 inspector list, AC-26 section texts), spec059
//   (BUDGET_VARIABLES["Education"], NARROWEST["Education"]) and any other list of Education's rows or every type's model.
// - Support/Utility.cs: "enough utility" counts UtilityPerResearchCentre for each centre (a count below 0 as 0).

/// <summary>Helpers shared by the spec 060 tests.</summary>
internal static class Research060
{
    /// <summary>Table D, written here from the spec so the tests do not read the values under test.</summary>
    public const double ResearchCentreCost = 6000;
    public const double ResearchBonus = 10;
    public const double ResearchCentreUpkeep = 100;
    public const double UtilityPerResearchCentre = 8;

    /// <summary>A1's exact wrong-count messages.</summary>
    public const string BuildWithOneValue = "'build_research_centre' takes 0 or 2 values (x?, z?), but it was given 1.";
    public const string RemoveWithOneValue = "'remove_research_centre' takes 0 values, but it was given 1.";

    /// <summary>Every draw answered with its upper limit: no chance event.</summary>
    public sealed class Upper : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => maxInclusive;
    }

    /// <summary>A source that fails the test if any draw is asked (AC-16).</summary>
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

    /// <summary>"Enough utility" (Utilities.Ordered = the month's consumption, centres included), then a Step.</summary>
    public static CityState StepWithEnoughUtility(CityState city)
    {
        city.Population.Growth = 0;
        Utility.OrderConsumption(city);
        return Step(city);
    }

    /// <summary>Runs a script on <paramref name="city"/>: the imports first, then <paramref name="lines"/>.</summary>
    public static RunOutcome Run(CityState city, string label, string[] imports, params string[] lines)
        => Script.Run(Script.Listing([.. imports.Select(module => $"import {module}"), .. lines]), City.Options(city), $"060 {label}");

    /// <summary>What a script reads, or the exception, so a mismatch is listed rather than thrown.</summary>
    public static string Reads(CityState city, string module, string name)
    {
        try
        {
            return CityModules.ReadText(city, module, name);
        }
        catch (Exception exception)
        {
            return $"<{exception.GetType().Name}: {exception.Message}>";
        }
    }

    /// <summary>A value read through the contract, or the exception a stub throws.</summary>
    public static string Safe<T>(Func<T> read)
    {
        try
        {
            return Convert.ToString(read(), CultureInfo.InvariantCulture) ?? "null";
        }
        catch (Exception exception)
        {
            return $"<{exception.GetType().Name}>";
        }
    }

    public static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>BuildingType.ResearchCentre, looked up by name so the tests compile and fail cleanly without it.</summary>
    public static BuildingType? CentreType
        => Enum.TryParse<BuildingType>("ResearchCentre", out var type) && Enum.GetName(type) == "ResearchCentre" ? type : null;

    /// <summary>The cells the research centres stand on after a Sync of the city's grid, sorted.</summary>
    public static GridCell[] CentreCells(CityState city)
    {
        city.Grid.Sync(city);
        var type = CentreType;
        return city.Grid.Buildings.Where(building => type is { } t && building.Type == t).Select(building => building.Cell)
            .OrderBy(cell => cell.Z).ThenBy(cell => cell.X).ToArray();
    }

    /// <summary>What stands on <paramref name="cell"/> after a Sync, or null.</summary>
    public static BuildingType? On(CityState city, GridCell cell)
    {
        city.Grid.Sync(city);
        foreach (var building in city.Grid.Buildings)
        {
            if (building.Cell == cell)
            {
                return building.Type;
            }
        }

        return null;
    }

    public static string Show(IEnumerable<GridCell> cells) => "[" + string.Join(", ", cells.Select(cell => $"({cell.X}, {cell.Z})")) + "]";

    /// <summary>"Nothing changed": the budget, the Education counts, every Placements entry and the grid after a Sync, as one text.</summary>
    public static string State(CityState city)
    {
        city.Grid.Sync(city);
        var buildings = city.Grid.Buildings.Select(building => $"{building.Type}({building.Cell.X},{building.Cell.Z})").Order(StringComparer.Ordinal);
        return string.Join(" ", new[]
        {
            $"budget {N(city.Economy.Budget)}",
            $"centres {Safe(() => city.Education.ResearchCentres)}",
            $"schools {city.Education.BasicSchools}/{city.Education.MiddleSchools}/{city.Education.AdvancedSchools}",
            $"placements [{string.Join(", ", city.Placements.Select(entry => entry.Cell is { } cell ? $"{entry.Type} ({cell.X}, {cell.Z})" : $"{entry.Type} no cell"))}]",
            $"grid {string.Join(",", buildings)}",
        });
    }

    /// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
    public sealed class Expect(string when)
    {
        private readonly List<string> _problems = [];

        public Expect Reads(CityState city, string module, string name, string expected)
            => Text($"{module}.{name} as a script reads it", Research060.Reads(city, module, name), expected);

        public Expect Text(string what, string actual, string expected)
        {
            if (actual != expected)
            {
                _problems.Add($"{what}: expected \"{expected}\", got \"{actual}\".");
            }

            return this;
        }

        public Expect Number(string what, Func<double> actual, double expected)
        {
            double value;
            try
            {
                value = actual();
            }
            catch (Exception exception)
            {
                _problems.Add($"{what}: expected {N(expected)}, but reading it threw {exception.GetType().Name}.");
                return this;
            }

            if (!(Math.Abs(value - expected) <= 0.001))
            {
                _problems.Add($"{what}: expected {N(expected)} (within 0.001), got {N(value)}.");
            }

            return this;
        }

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }
}

/// <summary>Spec 060 AC-1 to AC-4, AC-14 and A1 to A4: the research centre as a building of Education.</summary>
public class ResearchCentreBuildingTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_on_a_new_city_research_centres_research_cost_research_bonus_print_0_6000_0()
        => Research060.Run(new CityState(), "AC-1", ["Education"], "print(Education.research_centres, Education.research_cost, Education.research_bonus)")
            .ShouldSucceedPrinting("0 6000 0");

    [Fact]
    public void AC1_assigning_research_bonus_is_a_runtime_error_naming_it_and_read_only()
    {
        var city = new CityState();

        Research060.Run(city, "AC-1 research_bonus = 1", ["Education"], "Education.research_bonus = 1")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: ["research_bonus", "read-only"], prints: []);

        Assert.Equal("0", Research060.Reads(city, "Education", "research_bonus"));
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_with_budget_6000_build_research_centre_returns_true_one_centre_and_budget_0()
    {
        var city = City.Make(c => c.Economy.Budget = 6000);

        Research060.Run(city, "AC-2 build 6000", ["Education", "Economy"],
                "print(Education.build_research_centre())", "print(Education.research_centres, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 0");

        Assert.Equal("1", Research060.Safe(() => city.Education.ResearchCentres));
        Assert.Equal(0, city.Economy.Budget);
    }

    [Fact]
    public void AC2_with_budget_5999_build_research_centre_returns_false_and_nothing_changes()
    {
        var city = City.Make(c => c.Economy.Budget = 5999);
        var before = Research060.State(city);

        Research060.Run(city, "AC-2 build 5999", ["Education"], "print(Education.build_research_centre())")
            .ShouldSucceedPrinting("false");

        Assert.Equal(before, Research060.State(city));
        Assert.Equal("0", Research060.Reads(city, "Education", "research_centres"));
    }

    [Fact]
    public void AC2_remove_research_centre_returns_true_then_false_with_no_money_back()
    {
        var city = City.Make(c => c.Economy.Budget = 6000);

        Research060.Run(city, "AC-2 remove", ["Education", "Economy"],
                "Education.build_research_centre()",
                "print(Education.remove_research_centre())",
                "print(Education.remove_research_centre())",
                "print(Education.research_centres, Economy.budget)")
            .ShouldSucceedPrinting("true", "false", "0 0");
    }

    [Theory]
    [InlineData(6000)]
    [InlineData(0)]
    public void AC2_build_research_centre_with_one_value_is_exactly_the_wrong_count_error_and_spends_nothing(double budget)
    {
        var city = City.Make(c => c.Economy.Budget = budget);
        var before = Research060.State(city);

        var outcome = Research060.Run(city, $"AC-2 build(1) budget {budget}", ["Education"], "Education.build_research_centre(1)")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, prints: []);

        Assert.Equal(Research060.BuildWithOneValue, outcome.Result!.Error!.Message);
        Assert.Equal(before, Research060.State(city));
    }

    [Theory]
    [InlineData("21, 0", 6000)]
    [InlineData("21, 0", 0)]
    [InlineData("0, 2.5", 6000)]
    [InlineData("0, 2.5", 0)]
    [InlineData("-21, 3", 6000)]
    [InlineData("3, -21", 0)]
    public void AC2_A1_a_bad_cell_is_a_runtime_error_containing_from_minus20_to_20_and_spends_nothing(string cell, double budget)
    {
        var city = City.Make(c => c.Economy.Budget = budget);
        var before = Research060.State(city);

        Research060.Run(city, $"AC-2 build({cell}) budget {budget}", ["Education"], $"Education.build_research_centre({cell})")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: ["from -20 to 20"], prints: []);

        Assert.Equal(before, Research060.State(city));
    }

    [Fact]
    public void AC2_remove_research_centre_with_one_value_is_exactly_the_wrong_count_error()
    {
        var city = City.Make(c =>
        {
            c.Education.ResearchCentres = 1;
        });

        var outcome = Research060.Run(city, "AC-2 remove(1)", ["Education"], "Education.remove_research_centre(1)")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, prints: []);

        Assert.Equal(Research060.RemoveWithOneValue, outcome.Result!.Error!.Message);
        Assert.Equal("1", Research060.Safe(() => city.Education.ResearchCentres));
    }

    // ---- AC-3 ----

    [Fact]
    public void AC3_on_a_taken_cell_false_and_the_budget_stays_20000()
    {
        var city = City.Make(c =>
        {
            c.Economy.Budget = 20000;
            c.Housing.BuildingCount = 20;
        });
        city.Grid.Sync(city);
        var before = Research060.State(city);

        Research060.Run(city, "AC-3 (0, 0)", ["Education"], "print(Education.build_research_centre(0, 0))")
            .ShouldSucceedPrinting("false");

        Assert.Equal(before, Research060.State(city));
    }

    [Fact]
    public void AC3_on_a_chosen_cell_then_by_the_fill_order_then_removed_most_recent_first()
    {
        var city = City.Make(c =>
        {
            c.Economy.Budget = 20000;
            c.Housing.BuildingCount = 20;
        });
        city.Grid.Sync(city);

        Research060.Run(city, "AC-3 (6, -4)", ["Education", "Economy"],
                "print(Education.build_research_centre(6, -4))", "print(Economy.budget)")
            .ShouldSucceedPrinting("true", "14000");
        Assert.Equal(Research060.Show([new GridCell(6, -4)]), Research060.Show(Research060.CentreCells(city)));

        Research060.Run(city, "AC-3 fill order", ["Education", "Economy"],
                "print(Education.build_research_centre())", "print(Economy.budget, Education.research_centres)")
            .ShouldSucceedPrinting("true", "8000 2");
        Assert.Equal(Research060.Show([new GridCell(6, -4), new GridCell(1, 2)]), Research060.Show(Research060.CentreCells(city)));

        Research060.Run(city, "AC-3 remove 1", ["Education"], "print(Education.remove_research_centre())").ShouldSucceedPrinting("true");
        Assert.Equal(Research060.Show([new GridCell(6, -4)]), Research060.Show(Research060.CentreCells(city)));
        Assert.Null(Research060.On(city, new GridCell(1, 2)));

        Research060.Run(city, "AC-3 remove 2", ["Education"], "print(Education.remove_research_centre())").ShouldSucceedPrinting("true");
        Assert.Empty(Research060.CentreCells(city));
        Assert.Null(Research060.On(city, new GridCell(6, -4)));
        Assert.Equal(8000, city.Economy.Budget);
    }

    /// <summary>A1 (spec 056 A4): the chosen cell is reserved before the fill order, so a later house does not take it.</summary>
    [Fact]
    public void AC3_A1_a_chosen_cell_is_reserved_before_the_fill_order_and_a_centre_ignores_districts()
    {
        var city = City.Make(c => c.Economy.Budget = 6000);
        var firstHouse = CityGrid.FillOrder(41)[0];

        Research060.Run(city, "A1 reserved", ["Education"], $"print(Education.build_research_centre({firstHouse.X}, {firstHouse.Z}))")
            .ShouldSucceedPrinting("true");
        city.Housing.BuildingCount = 1;

        Assert.Equal(Research060.CentreType, Research060.On(city, firstHouse));
        Assert.Equal(CityGrid.FillOrder(41)[1], city.Grid.Buildings.Single(building => building.Type == BuildingType.Housing).Cell);
    }

    /// <summary>A1: build_research_centre records one Placements entry of BuildingType.ResearchCentre, with its cell or none.</summary>
    [Fact]
    public void AC3_A1_each_build_adds_a_Placements_entry_of_the_research_centre_type()
    {
        var city = City.Make(c => c.Economy.Budget = 12000);

        Research060.Run(city, "A1 placements", ["Education"], "Education.build_research_centre(6, -4)", "Education.build_research_centre()")
            .ShouldSucceed();

        var type = Research060.CentreType;
        Assert.True(type is not null, "BuildingType has no ResearchCentre (C1).");
        Assert.Equal([new ServicePlacement(type!.Value, new GridCell(6, -4)), new ServicePlacement(type.Value, null)], city.Placements.ToArray());
    }

    // ---- C1: the fill order ----

    /// <summary>C1: by the fill order right after universities and before cleaning stations (all set by the host).</summary>
    [Fact]
    public void C1_a_centre_without_a_cell_is_placed_right_after_universities_and_before_cleaning_stations()
    {
        var city = City.Make(c =>
        {
            c.Housing.BuildingCount = 20;
            c.Education.AdvancedSchools = 1;
            c.Education.ResearchCentres = 1;
            c.Environment.BuildingCount = 1;
        });
        var order = CityGrid.FillOrder(41);

        Research060.On(city, order[0]);
        new Research060.Expect("20 houses, 1 university, 1 research centre and 1 cleaning station set by the host, after Sync")
            .Text("On the 21st cell of the fill order", $"{Research060.On(city, order[20])}", "University")
            .Text("On the 22nd cell", $"{Research060.On(city, order[21])}", "ResearchCentre")
            .Text("On the 23rd cell", $"{Research060.On(city, order[22])}", "CleaningStation")
            .Check();
    }

    /// <summary>C1: CityGrid.Sync follows research_centres: lowering the count removes the centre placed last.</summary>
    [Fact]
    public void C1_Sync_follows_research_centres_set_by_the_host()
    {
        var city = City.Make(c =>
        {
            c.Housing.BuildingCount = 20;
            c.Education.ResearchCentres = 2;
        });
        var order = CityGrid.FillOrder(41);

        Assert.Equal(Research060.Show(new[] { order[20], order[21] }.OrderBy(cell => cell.Z).ThenBy(cell => cell.X)), Research060.Show(Research060.CentreCells(city)));

        city.Education.ResearchCentres = 1;
        Assert.Equal(Research060.Show([order[20]]), Research060.Show(Research060.CentreCells(city)));
    }

    // ---- AC-4 ----

    private static CityState Ac4City()
        => City.Make(c =>
        {
            c.Population.Count = 10;
            c.Housing.BuildingCount = 2;
            c.Education.Uneducated = 10;
            c.Education.BasicSchools = 1;
            c.Education.ResearchCentres = 1;
        });

    [Fact]
    public void AC4_a_centre_is_not_a_school_building_count_1_and_hire_staff_BASIC_succeeds_3_times_only()
    {
        var city = Ac4City();

        Research060.Run(city, "AC-4", ["Education"],
                "print(Education.research_centres, Education.building_count)",
                "print(Education.hire_staff(EducationLevel.BASIC), Education.hire_staff(EducationLevel.BASIC), Education.hire_staff(EducationLevel.BASIC), Education.hire_staff(EducationLevel.BASIC))")
            .ShouldSucceedPrinting("1 1", "true true true false");
    }

    /// <summary>A2: a centre adds no seat and no teacher job, and with no school no teacher can be hired.</summary>
    [Fact]
    public void AC4_A2_a_centre_alone_has_no_teacher_job_no_seat_and_no_staff()
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 10;
            c.Housing.BuildingCount = 2;
            c.Education.Uneducated = 10;
            c.Education.ResearchCentres = 1;
        });
        city.Grid.Sync(city);

        Research060.Run(city, "A2 alone", ["Education"],
                "print(Education.hire_staff(EducationLevel.BASIC), Education.hire_staff(EducationLevel.ADVANCED))",
                "print(Education.building_count, Education.staff_count, Education.operational_cost)",
                "print(Education.seats(EducationLevel.BASIC), Education.seats(EducationLevel.MIDDLE), Education.seats(EducationLevel.ADVANCED))")
            .ShouldSucceedPrinting("false false", "0 0 0", "0 0 0");
        Assert.Equal("1", Research060.Reads(city, "Education", "research_centres"));
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_budget_100_with_1_school_and_1_centre_gives_budget_bonus_5()
    {
        var city = Ac4City();

        Research060.Run(city, "AC-14 set_budget", ["Economy", "Education"],
                "print(Economy.set_budget(ServiceType.EDUCATION, 100))", "print(Education.budget_bonus)")
            .ShouldSucceedPrinting("true", "5");
    }

    [Fact]
    public void AC14_after_3_teachers_operational_cost_is_400_and_seats_BASIC_31()
    {
        var city = Ac4City();
        city.Grid.Sync(city);

        Research060.Run(city, "AC-14 hire", ["Economy", "Education"],
                "Economy.set_budget(ServiceType.EDUCATION, 100)",
                "Education.hire_staff(EducationLevel.BASIC)",
                "Education.hire_staff(EducationLevel.BASIC)",
                "Education.hire_staff(EducationLevel.BASIC)",
                "print(Education.staff_count, Education.operational_cost, Education.seats(EducationLevel.BASIC))")
            .ShouldSucceedPrinting("3 400 31");
    }

    // ---- A3, A4 ----

    /// <summary>A3, A4: research_bonus is ResearchBonus x capacity / 100 with one centre or many; 0 with none.</summary>
    [Theory]
    [InlineData(0, 100, "0")]
    [InlineData(1, 100, "10")]
    [InlineData(1, 50, "5")]
    [InlineData(1, 0, "0")]
    [InlineData(2, 100, "10")]
    [InlineData(3, 75, "7.5")]
    public void A3_A4_research_bonus_is_ResearchBonus_times_capacity_over_100_with_any_number_of_centres(int centres, double capacity, string bonus)
    {
        var city = City.Make(c =>
        {
            c.Education.ResearchCentres = centres;
            c.Education.Capacity = capacity;
        });

        Assert.Equal(bonus, Research060.Reads(city, "Education", "research_bonus"));
        Assert.Equal(bonus, Research060.Safe(() => city.Education.ResearchBonus));
    }

    /// <summary>A3: research_cost reads ResearchCentreCost; research_centres reads the host's count as written (A8).</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(-1)]
    public void A3_A8_research_centres_reads_the_hosts_value_as_written_and_research_cost_6000(int centres)
    {
        var city = City.Make(c => c.Education.ResearchCentres = centres);

        Assert.Equal($"{centres} 6000", $"{Research060.Reads(city, "Education", "research_centres")} {Research060.Reads(city, "Education", "research_cost")}");
    }
}

/// <summary>Spec 060 AC-5 to AC-8 and B1 to B3, A5: the effect on revenue, utility and costs.</summary>
public class ResearchCentreEffectTests
{
    // ---- AC-5 ----

    /// <summary>The city of spec 044 AC-1: 100 people, 20 houses, 2 offices, Uneducated 80 and AdvancedEducated 20.</summary>
    private static CityState OfficeCity(int centres, double housingTax = -1, double officeTax = -1)
        => City.Make(c =>
        {
            c.Population.Count = 100;
            c.Housing.BuildingCount = 20;
            c.Offices.BuildingCount = 2;
            c.Education.Uneducated = 80;
            c.Education.AdvancedEducated = 20;
            c.Education.ResearchCentres = centres;
            if (housingTax >= 0)
            {
                c.Economy.HousingTaxRate = housingTax;
                c.Economy.CommercialTaxRate = 0;
                c.Economy.IndustryTaxRate = 0;
                c.Economy.OfficeTaxRate = officeTax;
            }
        });

    [Fact]
    public void AC5_with_a_centre_and_enough_utility_offices_earn_2750_from_10_workers()
    {
        var city = Research060.StepWithEnoughUtility(OfficeCity(1));

        new Research060.Expect("The city of spec 044 AC-1 plus 1 research centre, enough utility (36), after a Step")
            .Reads(city, "Utilities", "consumption", "36")
            .Reads(city, "Offices", "jobs", "10")
            .Reads(city, "Education", "research_bonus", "10")
            .Reads(city, "Offices", "revenue", "2750")
            .Check();
    }

    [Fact]
    public void AC5_without_the_centre_offices_earn_2500()
    {
        var city = Research060.StepWithEnoughUtility(OfficeCity(0));

        new Research060.Expect("The city of spec 044 AC-1, enough utility (28), after a Step")
            .Reads(city, "Utilities", "consumption", "28")
            .Reads(city, "Offices", "jobs", "10")
            .Reads(city, "Education", "research_bonus", "0")
            .Reads(city, "Offices", "revenue", "2500")
            .Check();
    }

    /// <summary>AC-5, B3: housing and office tax 10: 2000 x 10 % + 2750 x 10 % = 475 against 450; salaries do not change.</summary>
    [Theory]
    [InlineData(1, "475")]
    [InlineData(0, "450")]
    public void AC5_B3_with_housing_and_office_tax_10_the_tax_revenue_is_475_with_the_centre_and_450_without(int centres, string tax)
        => new Research060.Expect($"The city of spec 044 AC-1 with {centres} research centre(s), housing and office tax 10, after a Step")
            .Reads(Research060.StepWithEnoughUtility(OfficeCity(centres, housingTax: 10, officeTax: 10)), "Economy", "tax_revenue", tax)
            .Check();

    // ---- AC-6 ----

    /// <summary>
    /// The city of spec 050 AC-5: 60 people in 12 houses, 1 basic, 1 intermediate and 1 high-tech workshop with 20 workers each, AdvancedEducated 60, no shop.
    /// Changed by spec 061 (its "At RED" decision): 75 people in 15 houses, the 15 children at NONE and the 60 adults at
    /// ADVANCED, so enough utility is 33, 41 and 49 (was 30, 38, 46).
    /// </summary>
    private static CityState IndustryCity(int centres)
        => City.Make(c =>
        {
            c.Population.Count = 75;
            c.Housing.BuildingCount = 15;
            c.Education.Uneducated = 15;
            c.Education.AdvancedEducated = 60;
            c.Industry.BuildingCount = 1;
            c.Industry.Jobs = 20;
            c.Industry.IntermediateBuildingCount = 1;
            c.Industry.IntermediateJobs = 20;
            c.Industry.HighTechBuildingCount = 1;
            c.Industry.HighTechJobs = 20;
            c.Education.ResearchCentres = centres;
        });

    [Theory]
    [InlineData(1, "41", "17600")] // changed by spec 061: utility 41 (was 38)
    [InlineData(0, "33", "17100")] // changed by spec 061: utility 33 (was 30)
    [InlineData(2, "49", "17600")] // changed by spec 061: utility 49 (was 46)
    public void AC6_B2_high_tech_workers_earn_10_percent_more_with_one_centre_or_more_exports_unchanged(int centres, string utility, string revenue)
    {
        var city = Research060.StepWithEnoughUtility(IndustryCity(centres));

        new Research060.Expect($"The city of spec 050 AC-5 plus {centres} research centre(s), enough utility ({utility}), after a Step")
            .Reads(city, "Utilities", "consumption", utility)
            .Reads(city, "Industry", "revenue", revenue)
            .Text("Industry.exported(IndustryTier.HIGH_TECH) as a script reads it",
                Research060.Safe(() => city.Industry.ExportedOf(IndustryTier.HighTech)), "20")
            .Check();
    }

    /// <summary>B2: basic and intermediate workers are unchanged: only basic workers, 1 centre, revenue as without it.</summary>
    [Fact]
    public void AC6_B2_basic_and_intermediate_workers_earn_the_same_with_a_centre()
    {
        CityState Make(int centres) => City.Make(c =>
        {
            c.Population.Count = 60;
            c.Housing.BuildingCount = 12;
            c.Education.AdvancedEducated = 60;
            c.Industry.BuildingCount = 1;
            c.Industry.Jobs = 20;
            c.Industry.IntermediateBuildingCount = 1;
            c.Industry.IntermediateJobs = 20;
            c.Education.ResearchCentres = centres;
        });

        var without = Research060.Reads(Research060.StepWithEnoughUtility(Make(0)), "Industry", "revenue");
        var with = Research060.Reads(Research060.StepWithEnoughUtility(Make(1)), "Industry", "revenue");

        Assert.Equal(without, with);
    }

    // ---- AC-7 ----

    private static CityState UtilityCity()
        => City.Make(c =>
        {
            c.Housing.BuildingCount = 32;
            c.Utilities.PlantCount = 1;
            c.Education.ResearchCentres = 1;
        });

    [Fact]
    public void AC7_A5_with_half_the_utility_the_bonus_is_5()
    {
        var city = Research060.Step(UtilityCity());

        new Research060.Expect("0 people, 32 houses, 1 utility plant, 1 research centre, nothing ordered, after a Step")
            .Reads(city, "Utilities", "consumption", "40")
            .Reads(city, "Utilities", "supply", "50")
            .Reads(city, "Education", "capacity", "50")
            .Reads(city, "Education", "research_bonus", "5")
            .Check();
    }

    [Fact]
    public void AC7_with_20_ordered_the_bonus_is_10_and_removing_the_centre_reads_0_at_once()
    {
        var city = UtilityCity();
        city.Utilities.Ordered = 20;
        Research060.Step(city);

        new Research060.Expect("The same city with Utilities.Ordered 20, after a Step")
            .Reads(city, "Utilities", "supply", "100")
            .Reads(city, "Education", "research_bonus", "10")
            .Check();

        Research060.Run(city, "AC-7 remove", ["Education"], "print(Education.remove_research_centre(), Education.research_bonus)")
            .ShouldSucceedPrinting("true 0");
    }

    [Fact]
    public void AC7_A3_a_centre_built_before_any_Step_reads_bonus_0()
        => Research060.Run(City.Make(c => c.Economy.Budget = 6000), "AC-7 before any Step", ["Education"],
                "print(Education.build_research_centre(), Education.research_bonus)")
            .ShouldSucceedPrinting("true 0");

    // ---- AC-8 ----

    private static CityState CostCity(int centres)
        => City.Make(c =>
        {
            c.Economy.Budget = 10000;
            c.Housing.BuildingCount = 20;
            c.Utilities.PlantCount = 1;
            c.Education.ResearchCentres = centres;
        });

    [Theory]
    [InlineData(1, "28", "220")]
    [InlineData(0, "20", "120")]
    public void AC8_A5_each_centre_costs_100_a_month_and_uses_8_units_of_utility(int centres, string consumption, string maintenance)
    {
        var city = Research060.Step(CostCity(centres));

        new Research060.Expect($"Budget 10000, 20 houses, nobody, 1 utility plant, {centres} research centre(s), nothing ordered, after a Step")
            .Reads(city, "Utilities", "consumption", consumption)
            .Reads(city, "Economy", "maintenance_cost", maintenance)
            .Reads(city, "Education", "operational_cost", "0")
            .Reads(city, "Education", "staff_count", "0")
            .Check();
    }

    /// <summary>A5: two centres cost twice and use twice the utility, though the bonus does not stack.</summary>
    [Fact]
    public void AC8_A4_A5_two_centres_cost_200_and_use_16_units()
    {
        var city = Research060.Step(CostCity(2));

        new Research060.Expect("The city of AC-8 with 2 research centres, after a Step")
            .Reads(city, "Utilities", "consumption", "36")
            .Reads(city, "Economy", "maintenance_cost", "320")
            .Check();
    }
}

/// <summary>Spec 060 AC-11 and AC-13: members, names, constants and descriptions.</summary>
public class ResearchCentreMembersTests
{
    // ---- AC-11 ----

    private static ModuleInfo Education => CityModules.All.Single(module => module.Name == "Education");

    [Fact]
    public void AC11_C2_Education_lists_its_variables_as_before_then_research_centres_research_cost_research_bonus()
        => Assert.Equal(
            ["education_level", "uneducated", "basic_educated", "middle_educated", "advanced_educated", "capacity", "building_count",
                "staff_count", "graduates", "operational_cost", "happiness_bonus", "budget", "budget_bonus",
                "research_centres", "research_cost", "research_bonus"],
            Education.Variables.ToArray());

    [Fact]
    public void AC11_C2_Education_lists_its_methods_as_before_then_build_research_centre_x_z_and_remove_research_centre()
        => Assert.Equal(
            ["build_school(level, x?, z?)", "remove_school(level)", "hire_staff(level)", "fire_staff(level)", "schools(level)",
                "seats(level)", "students(level)", "teachers(level)", "school_cost(level)", "build_research_centre(x?, z?)",
                "remove_research_centre()"],
            Education.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());

    [Fact]
    public void AC11_code_assistance_after_Education_dot_offers_exactly_its_27_members()
    {
        var offered = Suggest("import Education\nEducation.|");

        Assert.Equal(27, offered.Count);
        Suggests(
            "Attribute: education_level uneducated basic_educated middle_educated advanced_educated capacity building_count staff_count graduates operational_cost happiness_bonus budget budget_bonus research_centres research_cost research_bonus; " +
            "Method: build_school remove_school hire_staff fire_staff schools seats students teachers school_cost build_research_centre remove_research_centre",
            "import Education\nEducation.|");
    }

    [Theory]
    [InlineData("research_centres")]
    [InlineData("research_cost")]
    public void AC11_assigning_a_reading_is_a_runtime_error_naming_it_and_read_only(string name)
    {
        var city = new CityState();

        Research060.Run(city, $"AC-11 {name} = 5", ["Education"], $"Education.{name} = 5")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [name, "read-only"], prints: []);

        Assert.Equal("0", Research060.Safe(() => city.Education.ResearchCentres));
    }

    [Theory]
    [InlineData("ResearchCentreCost", Research060.ResearchCentreCost)]
    [InlineData("ResearchBonus", Research060.ResearchBonus)]
    [InlineData("ResearchCentreUpkeep", Research060.ResearchCentreUpkeep)]
    [InlineData("UtilityPerResearchCentre", Research060.UtilityPerResearchCentre)]
    public void AC11_Tuning_has_the_constant_of_table_D_with_its_value(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 060 table D: {Research060.N(value)}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {Research060.N(actual)}; spec 060 table D gives {Research060.N(value)}.");
    }

    [Fact]
    public void AC11_C1_BuildingType_ResearchCentre_comes_right_after_University()
    {
        var names = Enum.GetNames<BuildingType>();
        var university = Array.IndexOf(names, "University");

        Assert.True(university >= 0 && university + 1 < names.Length && names[university + 1] == "ResearchCentre",
            $"BuildingType is [{string.Join(", ", names)}]: ResearchCentre does not come right after University.");
    }

    /// <summary>C1: "one look, no variants" (spec 066 V1): variant 0 on every cell.</summary>
    [Fact]
    public void AC11_C1_a_research_centre_has_no_variants()
    {
        var type = Research060.CentreType;
        Assert.True(type is not null, "BuildingType has no ResearchCentre (C1).");

        Assert.False(BuildingLook.HasVariants(type!.Value));
        Assert.All(new[] { new GridCell(0, 0), new GridCell(1, 0), new GridCell(0, 1), new GridCell(6, -4) },
            cell => Assert.Equal(0, BuildingLook.VariantOf(type.Value, cell)));
    }

    /// <summary>Contract: EducationState.ResearchCentres (int, get and set for the host) and a read-only double ResearchBonus.</summary>
    [Fact]
    public void AC11_Contract_EducationState_has_ResearchCentres_and_a_read_only_ResearchBonus()
    {
        var centres = typeof(EducationState).GetProperty("ResearchCentres", BindingFlags.Public | BindingFlags.Instance);
        var bonus = typeof(EducationState).GetProperty("ResearchBonus", BindingFlags.Public | BindingFlags.Instance);

        Assert.True(centres is not null && centres.PropertyType == typeof(int) && centres.SetMethod?.IsPublic == true,
            "EducationState has no public int ResearchCentres with a public setter (Contract).");
        Assert.True(bonus is not null && bonus.PropertyType == typeof(double) && bonus.SetMethod?.IsPublic != true,
            "EducationState has no public read-only double ResearchBonus (Contract).");
    }

    // ---- AC-13 ----

    public static TheoryData<string, string> TableC3() => new()
    {
        { "build_research_centre", "Builds a research centre, on grid cell (x, z) if given. Returns false if the cell is taken or money is short." },
        { "remove_research_centre", "Removes the most recently built research centre. Returns false if there is none." },
        { "research_centres", "Research centres standing. More than one adds nothing." },
        { "research_cost", "What one research centre costs to build." },
        { "research_bonus", "Extra revenue per worker for offices and high-tech workshops, in %: 10 with a research centre and full utility." },
    };

    [Theory]
    [MemberData(nameof(TableC3))]
    public void AC13_CityModules_Describe_returns_exactly_the_text_of_table_C3_at_most_120_characters(string member, string text)
    {
        var actual = Research060.Safe(() => CityModules.Describe("Education", member));

        Assert.Equal(text, actual);
        Assert.True(actual.Length <= 120, $"Education.{member}: {actual.Length} characters; spec 009 allows 120.");
    }

    /// <summary>AC-13: "Each text appears literally once in the .cs files under game/ outside game/tests/, in a file under game/Scripting/API/".</summary>
    [Theory]
    [MemberData(nameof(TableC3))]
    public void AC13_each_text_is_written_once_in_a_file_under_Scripting_API(string member, string text)
    {
        string[] skipped = [".godot", "tests", "bin", "obj"];
        var root = GameFiles.PathOf("");
        var holders = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Select(GameFiles.Relative)
            .Where(path => !path.Split('/').Any(part => skipped.Contains(part, StringComparer.OrdinalIgnoreCase)))
            .Select(path => (Path: path, Count: Regex.Matches(File.ReadAllText(GameFiles.PathOf(path)), Regex.Escape(text)).Count))
            .Where(found => found.Count > 0)
            .ToArray();

        Assert.True(holders.Length == 1 && holders[0].Count == 1 && holders[0].Path.StartsWith("Scripting/API/", StringComparison.Ordinal),
            $"The text of {member} is written {holders.Sum(found => found.Count)} time(s), in [{string.Join(", ", holders.Select(found => $"{found.Path} x{found.Count}"))}]; once, under Scripting/API/, is expected.");
    }

    /// <summary>AC-13: "Education's other descriptions are unchanged".</summary>
    [Fact]
    public void AC13_Educations_other_descriptions_are_unchanged()
    {
        Assert.Equal("The city's schools: basic at schools, middle at high schools, advanced at universities. Each takes months of study.",
            CityModules.Describe("Education"));
        Assert.Equal("Number of schools of all levels.", CityModules.Describe("Education", "building_count"));
        Assert.Equal("How hard the schools work, as a percentage. It follows the utility supply.", CityModules.Describe("Education", "capacity"));
        Assert.Equal("Builds a school of the level, on grid cell (x, z) if given. Returns false if the cell is taken or money is short.",
            CityModules.Describe("Education", "build_school"));
        Assert.Equal("What one school of the given level costs to build.", CityModules.Describe("Education", "school_cost"));
    }

    /// <summary>C2: code assistance describes the new members with the texts of table C3 (it takes them from CityModules).</summary>
    [Theory]
    [MemberData(nameof(TableC3))]
    public void AC13_C2_code_assistance_offers_each_new_member_with_its_description(string member, string text)
    {
        var offered = Suggest("import Education\nEducation.|").SingleOrDefault(suggestion => suggestion.Name == member);

        Assert.True(offered is not null, $"Education.{member} is not offered after Education.");
        Assert.Equal(text, offered.Description);
    }
}

/// <summary>Spec 060 AC-15 to AC-18 and A6 to A8: hazards, a failed city, plain state and numbers through Tuning.</summary>
public class ResearchCentreStateTests
{
    // ---- AC-15 ----

    [Fact]
    public void AC15_A6_an_earthquake_never_collapses_a_research_centre()
    {
        var city = City.Make(c =>
        {
            c.Housing.BuildingCount = 1;
            c.Education.ResearchCentres = 1;
        });
        city.Grid.Sync(city);
        var centreCell = Research060.CentreCells(city).SingleOrDefault();
        CitySimulation.ScheduleEarthquake(city, 3);

        Research060.Step(city);

        new Research060.Expect("1 house and 1 research centre, an earthquake of strength 3, after the Step")
            .Reads(city, "NaturalEvents", "buildings_lost", "1")
            .Reads(city, "Housing", "building_count", "0")
            .Reads(city, "Education", "research_centres", "1")
            .Text("The research centres on the grid", Research060.Show(Research060.CentreCells(city)), Research060.Show([centreCell]))
            .Text("The ruins on the grid", string.Join(" ", city.Grid.Ruins.Select(ruin => $"{ruin.Kind}({ruin.Cell.X},{ruin.Cell.Z})")),
                $"Rubble({CityGrid.FillOrder(41)[0].X},{CityGrid.FillOrder(41)[0].Z})")
            .Check();
    }

    // ---- AC-16 ----

    [Fact]
    public void AC16_A7_a_failed_city_pays_no_upkeep_uses_no_utility_and_still_reads_the_bonus_live()
    {
        var city = City.Make(c =>
        {
            c.Economy.Failed = true;
            c.Economy.Budget = 10000;
            c.Economy.MaintenanceCost = 77;
            c.Utilities.Consumption = 5;
            c.Education.ResearchCentres = 1;
            c.Education.Capacity = 100;
        });

        Research060.Step(city, new Research060.Throwing());

        new Research060.Expect("A failed city with 1 research centre, after a Step with a source that throws on any draw")
            .Reads(city, "Economy", "budget", "10000")
            .Reads(city, "Economy", "maintenance_cost", "77")
            .Reads(city, "Utilities", "consumption", "5")
            .Reads(city, "Education", "research_bonus", "10")
            .Check();
    }

    // ---- AC-17 ----

    /// <summary>Every public property of EducationState, read without throwing, and the snapshot of every value.</summary>
    private static List<string> ReadAll(CityState city, string when)
    {
        var problems = new List<string>();
        foreach (var property in typeof(EducationState).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.GetIndexParameters().Length == 0))
        {
            try
            {
                property.GetValue(city.Education);
            }
            catch (TargetInvocationException thrown)
            {
                problems.Add($"{when}: EducationState.{property.Name} threw {thrown.InnerException?.GetType().Name}.");
            }
        }

        foreach (var name in new[] { "ResearchCentres", "ResearchBonus" })
        {
            if (typeof(EducationState).GetProperty(name, BindingFlags.Public | BindingFlags.Instance) is null)
            {
                problems.Add($"{when}: EducationState has no public property {name} (Contract).");
            }
        }

        var everything = FireClock.Everything(city);
        foreach (var line in new[] { "Education.research_centres = ", "Education.research_cost = ", "Education.research_bonus = " })
        {
            var at = everything.Split('\n').FirstOrDefault(text => text.StartsWith(line, StringComparison.Ordinal));
            if (at is null || at.Contains('<'))
            {
                problems.Add($"{when}: the snapshot of every value (FireClock.Everything) has no readable line \"{line}…\" ({at ?? "missing"}).");
            }
        }

        return problems;
    }

    [Fact]
    public void AC17_A8_every_value_reads_without_throwing_on_a_new_city_and_after_a_Step()
    {
        var city = new CityState();
        var problems = ReadAll(city, "A new city");
        Research060.Step(city);
        problems.AddRange(ReadAll(city, "After a Step"));

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData(-1, 100, "0")]
    [InlineData(1, double.NaN, "0")]
    [InlineData(1, -5, "0")]
    [InlineData(1, 250, "10")]
    [InlineData(1, double.PositiveInfinity, "10")]
    public void AC17_A3_A8_a_host_value_never_throws_and_the_bonus_clamps_capacity_to_0_to_100(int centres, double capacity, string bonus)
    {
        var city = City.Make(c =>
        {
            c.Education.ResearchCentres = centres;
            c.Education.Capacity = capacity;
        });

        var problems = ReadAll(city, $"{centres} centre(s), Education.Capacity {Research060.N(capacity)}");
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.Equal(bonus, Research060.Reads(city, "Education", "research_bonus"));
    }

    [Fact]
    public void AC17_A5_with_minus_1_centres_a_Step_adds_no_upkeep_no_utility_and_the_grid_places_none()
    {
        CityState Make(int centres) => City.Make(c =>
        {
            c.Economy.Budget = 10000;
            c.Housing.BuildingCount = 20;
            c.Utilities.PlantCount = 1;
            c.Education.ResearchCentres = centres;
        });

        var none = Research060.StepWithEnoughUtility(Make(0));
        var negative = Research060.StepWithEnoughUtility(Make(-1));

        new Research060.Expect("The city of AC-8 with -1 research centres written by the host, enough utility, after a Step")
            .Reads(negative, "Utilities", "consumption", Research060.Reads(none, "Utilities", "consumption"))
            .Reads(negative, "Economy", "maintenance_cost", Research060.Reads(none, "Economy", "maintenance_cost"))
            .Reads(negative, "Economy", "budget", Research060.Reads(none, "Economy", "budget"))
            .Reads(negative, "Education", "research_centres", "-1")
            .Reads(negative, "Education", "research_bonus", "0")
            .Text("Research centres on the grid", Research060.Show(Research060.CentreCells(negative)), "[]")
            .Text("Unplaced research centres", Research060.Safe(() => negative.Grid.UnplacedCount(Research060.CentreType ?? (BuildingType)(-1))), "0")
            .Check();
    }

    /// <summary>A8: "Nothing is saved between launches" (D-046): a new CityState has no research centre.</summary>
    [Fact]
    public void AC17_A8_a_new_CityState_has_no_research_centre()
        => Assert.Equal("0 0", $"{Research060.Safe(() => new CityState().Education.ResearchCentres)} {Research060.Safe(() => new CityState().Education.ResearchBonus)}");

    // ---- AC-18 ----

    /// <summary>
    /// AC-18: "Comment lines, line-end comments and string literals aside, CitySimulation.cs, Education.cs, CityModules.cs,
    /// Offices.cs and CityGrid.cs write no 6000; CitySimulation.cs and Offices.cs write no 10; CitySimulation.cs and
    /// Education.cs write no 8." As built there is no Education.cs or Offices.cs: the Education and Offices files are the .cs
    /// files under game/Scripting/ whose name starts with Education or Offices (EducationState.cs, EducationLevel.cs,
    /// OfficesState.cs), read each run (as spec 059's AC-17 reads its service files).
    /// </summary>
    [Theory]
    [InlineData("6000", "CitySimulation Education CityModules Offices CityGrid")]
    [InlineData("10", "CitySimulation Offices")]
    [InlineData("8", "CitySimulation Education")]
    public void AC18_the_named_files_write_no_number_of_table_D(string number, string names)
    {
        var banned = new Regex(@"(?<![\w.])" + number + @"(\.0*)?([eE][+-]?\d+)?[dDmMfFlLuU]*(?![\w.])");
        var wanted = names.Split(' ');
        var files = Directory.EnumerateFiles(GameFiles.PathOf("Scripting"), "*.cs", SearchOption.AllDirectories)
            .Select(GameFiles.Relative)
            .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
            .Where(path => Path.GetFileNameWithoutExtension(path) is var name
                && wanted.Any(prefix => prefix is "CitySimulation" or "CityModules" or "CityGrid" ? name == prefix : name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToArray();
        foreach (var prefix in wanted)
        {
            Assert.True(files.Any(path => Path.GetFileName(path).StartsWith(prefix, StringComparison.Ordinal)), $"Setup: no file under Scripting/ for {prefix}.");
        }

        var found = files.SelectMany(file => Energy.CodeOutsideCommentsAndStrings(file)
                .Where(line => banned.IsMatch(line.Code))
                .Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}"))
            .ToArray();

        Assert.True(found.Length == 0, $"These lines write {number} instead of reading it through Tuning:\n" + string.Join("\n", found));
    }

    [Fact]
    public void AC18_no_Godot_side_file_names_a_constant_of_table_D()
    {
        var pattern = new Regex(@"\bTuning\.(ResearchCentreCost|ResearchBonus|ResearchCentreUpkeep|UtilityPerResearchCentre)\b");
        var files = new[] { "UI", "Entities", "Stages" }.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));

        var found = files.SelectMany(file => Energy.CodeOutsideCommentsAndStrings(file).Where(line => pattern.IsMatch(line.Code))
            .Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}")).ToArray();

        Assert.True(found.Length == 0, "The Godot side names a constant of spec 060 table D:\n" + string.Join("\n", found));
    }
}
