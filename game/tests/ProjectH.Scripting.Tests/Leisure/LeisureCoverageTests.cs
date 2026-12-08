using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Leisure;

/// <summary>
/// Spec 046 "Reach and coverage" (AC-12 to AC-15), expand(type) (AC-16 to AC-19), AC-34 and B4, B5, B7 (reach, the gain of
/// expand, when the figures change), through the script methods and <see cref="LeisureState"/>. Helpers and notation:
/// <see cref="LeisureScript"/>.
/// </summary>
public class LeisureCoverageTests
{
    private const double Tolerance = 0.001;

    private static CityState TwentyHouses(double budget = 10000) => LeisureScript.City(houses: 20, budget: budget);

    /// <summary>The cells of the 41 x 41 grid, from -20 to 20 on each axis.</summary>
    private static IEnumerable<GridCell> GridCells()
        => Enumerable.Range(-20, 41).SelectMany(z => Enumerable.Range(-20, 41).Select(x => new GridCell(x, z)));

    private static string Figures(CityState city)
        => $"{LeisureScript.Safe(() => city.Leisure.CoveredHouses)} {LeisureScript.Safe(() => city.Leisure.Coverage)}";

    // ---- AC-12 ----

    public static TheoryData<string, int, int, bool> ReachCells()
    {
        var data = new TheoryData<string, int, int, bool>();
        foreach (var type in new[] { "PARK", "SPORTS_COURT", "PLAZA" })
        {
            data.Add(type, 5, 0, true);
            data.Add(type, 3, 4, true);
            data.Add(type, -4, -3, true);
            data.Add(type, 4, 4, false);
            data.Add(type, 5, 1, false);
            // B4 between cell centres: the place's own cell, the other ends of the circle and the cells just past them.
            data.Add(type, 0, 0, true);
            data.Add(type, -5, 0, true);
            data.Add(type, 0, -5, true);
            data.Add(type, 6, 0, false);
            data.Add(type, 0, 6, false);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ReachCells))]
    public void AC12_a_place_of_any_type_on_0_0_reaches_the_same_circle(string type, int x, int z, bool covered)
    {
        var city = LeisureScript.City(budget: 1500);
        LeisureScript.Build(city, (type, 0, 0));

        Assert.Equal(covered, city.Leisure.Covers(x, z));
    }

    [Theory]
    [InlineData("PARK")]
    [InlineData("SPORTS_COURT")]
    [InlineData("PLAZA")]
    public void AC12_a_place_of_any_type_on_0_0_covers_exactly_81_cells(string type)
    {
        var city = LeisureScript.City(budget: 1500);
        LeisureScript.Build(city, (type, 0, 0));

        Assert.Equal(81, GridCells().Count(cell => city.Leisure.Covers(cell.X, cell.Z)));
    }

    /// <summary>B4: "cells beyond the grid's edge are simply missing": a plaza in a corner covers the 26 cells of its quarter circle.</summary>
    [Fact]
    public void AC12_a_plaza_on_20_20_covers_exactly_26_cells()
    {
        var city = LeisureScript.City(budget: 1500);
        LeisureScript.Build(city, ("PLAZA", 20, 20));

        Assert.Equal(26, GridCells().Count(cell => city.Leisure.Covers(cell.X, cell.Z)));
    }

    [Theory]
    [InlineData(21, 0)]
    [InlineData(0, -21)]
    [InlineData(99, 99)]
    [InlineData(21, 20)]
    [InlineData(int.MaxValue, 0)]
    [InlineData(0, int.MinValue)]
    public void AC12_Covers_is_false_outside_the_grid_never_an_error(int x, int z)
    {
        var city = LeisureScript.City(budget: 3000);
        LeisureScript.Build(city, ("PLAZA", 20, 20), ("PARK", 20, 0));

        Assert.False(city.Leisure.Covers(x, z));
    }

    /// <summary>B4: with no place, no cell is covered.</summary>
    [Fact]
    public void AC12_B4_with_no_place_Covers_is_false_everywhere()
    {
        var leisure = new CityState().Leisure;

        Assert.DoesNotContain(GridCells(), cell => leisure.Covers(cell.X, cell.Z));
    }

    [Theory]
    [InlineData(LeisureType.Park)]
    [InlineData(LeisureType.SportsCourt)]
    [InlineData(LeisureType.Plaza)]
    public void AC12_RadiusMetres_is_100_for_each_type(LeisureType type)
        => Assert.Equal(100, new CityState().Leisure.RadiusMetres(type), Tolerance);

    // ---- AC-13 ----

    [Fact]
    public void AC13_three_places_cover_4_then_8_then_10_houses_at_once()
    {
        var city = TwentyHouses();
        LeisureScript.Run(city, "AC-13",
                "print(Leisure.build(LeisureType.PLAZA, 6, 0))",
                "print(Leisure.covered_houses, Leisure.coverage)",
                "print(Leisure.build(LeisureType.SPORTS_COURT, -6, 0))",
                "print(Leisure.covered_houses, Leisure.coverage)",
                "print(Leisure.build(LeisureType.PARK, -5, 3))",
                "print(Leisure.covered_houses, Leisure.coverage)",
                "print(Economy.budget, Leisure.happiness_bonus)")
            .ShouldSucceedPrinting("true", "4 20", "true", "8 40", "true", "10 50", "5500 0");

        Assert.Equal(10, city.Leisure.CoveredHouses);
        Assert.Equal(50, city.Leisure.Coverage, Tolerance);
        Assert.Equal(0, city.Leisure.HappinessBonus);
    }

    [Fact]
    public void AC13_the_houses_covered_are_those_the_criterion_names()
    {
        var city = TwentyHouses();
        LeisureScript.Build(city, ("PLAZA", 6, 0), ("SPORTS_COURT", -6, 0), ("PARK", -5, 3));

        GridCell[] expected = [new(1, 0), new(2, -1), new(2, 0), new(2, 1), new(-1, 0), new(-2, -1), new(-2, 0), new(-2, 1), new(-1, 1), new(-1, 2)];
        var covered = LeisureScript.TwentyHouses.Where(cell => city.Leisure.Covers(cell.X, cell.Z)).ToArray();
        Assert.Equal(expected.OrderBy(cell => (cell.X, cell.Z)), covered.OrderBy(cell => (cell.X, cell.Z)));
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_houses_count_once_and_removing_works_coverage_out_again()
    {
        var city = TwentyHouses();
        LeisureScript.Build(city, ("PLAZA", 6, 0), ("SPORTS_COURT", -6, 0), ("PARK", -5, 3));

        LeisureScript.Run(city, "AC-14",
                "print(Leisure.remove(-6, 0))",
                "print(Leisure.covered_houses, Leisure.coverage)",
                "print(Leisure.remove(-5, 3))",
                "print(Leisure.covered_houses, Leisure.coverage)")
            .ShouldSucceedPrinting("true", "10 50", "true", "4 20");
    }

    // ---- AC-15 ----

    [Fact]
    public void AC15_with_no_houses_a_park_leaves_coverage_0()
    {
        var city = LeisureScript.City(budget: 1500);
        LeisureScript.Run(city, "AC-15", "print(Leisure.build(LeisureType.PARK, 0, 0))", "print(Leisure.covered_houses, Leisure.coverage)")
            .ShouldSucceedPrinting("true", "0 0");
    }

    /// <summary>B3/B4: coverage is out of Housing.building_count, and a house counted but not placed is not covered.</summary>
    [Fact]
    public void AC15_B4_a_house_counted_but_not_placed_is_not_covered()
    {
        // Places on (0, 0) and (20, 20), then 1681 houses: the grid's 1681 cells hold the two places and 1679 houses, so two
        // houses are counted but not placed. remove(20, 20) works the figures out again: the park on (0, 0) reaches the 80
        // other cells of its circle, each with a house; the two unplaced houses are not covered but are counted.
        var city = LeisureScript.City(budget: 3000);
        LeisureScript.Build(city, ("PARK", 0, 0), ("PLAZA", 20, 20));
        city.Housing.BuildingCount = 41 * 41;

        LeisureScript.Run(city, "B4 unplaced", "print(Leisure.remove(20, 20))", "print(Leisure.covered_houses)")
            .ShouldSucceedPrinting("true", "80");

        Assert.Equal(100.0 * 80 / 1681, city.Leisure.Coverage, Tolerance);
    }

    // ---- AC-16 ----

    [Fact]
    public void AC16_expand_on_twenty_houses_puts_the_park_on_1_2_and_covers_them_all()
    {
        var city = TwentyHouses();
        LeisureScript.Run(city, "AC-16", "print(Leisure.expand(LeisureType.PARK))", "print(Economy.budget, Leisure.coverage)")
            .ShouldSucceedPrinting("true", "8500 100");

        Assert.Equal("[(Park, (1, 2))]", LeisureScript.Items(city));
    }

    [Fact]
    public void AC16_then_expand_PARK_and_expand_PLAZA_return_false_and_change_nothing()
    {
        var city = TwentyHouses();
        LeisureScript.Run(city, "AC-16 again",
                "print(Leisure.expand(LeisureType.PARK))",
                "print(Leisure.expand(LeisureType.PARK))",
                "print(Leisure.expand(LeisureType.PLAZA))",
                "print(Economy.budget, Leisure.building_count)")
            .ShouldSucceedPrinting("true", "false", "false", "8500 1");

        Assert.Equal("[(Park, (1, 2))]", LeisureScript.Items(city));
    }

    // ---- AC-17 ----

    [Theory]
    [InlineData("PLAZA", "Plaza")]
    [InlineData("SPORTS_COURT", "SportsCourt")]
    [InlineData("PARK", "Park")]
    public void AC17_the_type_does_not_change_the_choice(string type, string item)
    {
        var city = TwentyHouses();
        LeisureScript.Run(city, $"AC-17 {type}", $"print(Leisure.expand(LeisureType.{type}))", "print(Leisure.covered_houses, Leisure.coverage, Economy.budget)")
            .ShouldSucceedPrinting("true", "20 100 8500");

        Assert.Equal($"[({item}, (1, 2))]", LeisureScript.Items(city));
    }

    // ---- AC-18 ----

    [Fact]
    public void AC18_ties_go_to_the_fill_order()
    {
        var city = LeisureScript.City(houses: 1, budget: 1500);
        LeisureScript.Run(city, "AC-18", "print(Leisure.expand(LeisureType.SPORTS_COURT))").ShouldSucceedPrinting("true");

        Assert.Equal("[(SportsCourt, (0, -1))]", LeisureScript.Items(city));
        Assert.Equal(0, city.Economy.Budget);
    }

    /// <summary>B5: the largest gain wins, and the gain counts only houses no place reaches yet.</summary>
    [Fact]
    public void AC18_B5_the_gain_counts_only_houses_still_without_leisure()
    {
        // 20 houses; a court on (-6, 0) covers the houses on (-1, 0), (-2, -1), (-2, 0), (-2, 1). The 16 others are best
        // reached from (1, 2) still, which reaches all 20: gain 16 there.
        var city = TwentyHouses();
        LeisureScript.Build(city, ("SPORTS_COURT", -6, 0));
        Assert.Equal(4, city.Leisure.CoveredHouses);

        LeisureScript.Run(city, "B5 gain", "print(Leisure.expand(LeisureType.PLAZA))", "print(Leisure.covered_houses)").ShouldSucceedPrinting("true", "20");

        Assert.Equal("[(SportsCourt, (-6, 0)), (Plaza, (1, 2))]", LeisureScript.Items(city));
    }

    /// <summary>B5: the largest gain wins over the fill order: two houses far away in district "Far" are reached from (11, 0).</summary>
    [Fact]
    public void AC18_B5_the_largest_gain_wins()
    {
        var city = TwentyHouses();
        city.Grid.Sync(city);
        Assert.True(city.Administration.CreateDistrict("Far", 15, 0, 16, 0, ZoneType.Housing));
        city.Housing.BuildingCount = 22;

        LeisureScript.Run(city, "B5 largest gain", "print(Leisure.build(LeisureType.PARK, 1, 2))", "print(Leisure.expand(LeisureType.PARK))", "print(Leisure.covered_houses, Leisure.coverage)")
            .ShouldSucceedPrinting("true", "true", "22 100");

        Assert.Equal("[(Park, (1, 2)), (Park, (11, 0))]", LeisureScript.Items(city));
        Assert.Equal(7000, city.Economy.Budget);
    }

    // ---- AC-19 ----

    [Fact]
    public void AC19_with_no_houses_expand_returns_false_and_changes_nothing()
    {
        var city = LeisureScript.City(budget: 10000);
        LeisureScript.Run(city, "AC-19 no houses", "print(Leisure.expand(LeisureType.PARK))").ShouldSucceedPrinting("false");

        Assert.Equal("items [] building_count 0 covered_houses 0 coverage 0 budget 10000", LeisureScript.Values(city));
    }

    [Fact]
    public void AC19_with_budget_1499_expand_returns_false_and_changes_nothing()
    {
        var city = LeisureScript.City(houses: 1, budget: 1499);
        LeisureScript.Run(city, "AC-19 1499", "print(Leisure.expand(LeisureType.PLAZA))").ShouldSucceedPrinting("false");

        Assert.Equal("items [] building_count 0 covered_houses 0 coverage 0 budget 1499", LeisureScript.Values(city));
    }

    [Fact]
    public void AC19_with_budget_1500_expand_returns_true_and_leaves_0()
    {
        var city = LeisureScript.City(houses: 1, budget: 1500);
        LeisureScript.Run(city, "AC-19 1500", "print(Leisure.expand(LeisureType.PLAZA))").ShouldSucceedPrinting("true");

        Assert.Equal("items [(Plaza, (0, -1))] building_count 1 covered_houses 1 coverage 100 budget 0", LeisureScript.Values(city));
    }

    /// <summary>B5: "when there is no free cell": every cell of the grid holds a house.</summary>
    [Fact]
    public void AC19_B5_with_no_free_cell_expand_and_build_return_false_and_change_nothing()
    {
        var city = LeisureScript.City(houses: 41 * 41, budget: 10000);
        LeisureScript.Run(city, "B5 full grid", "print(Leisure.expand(LeisureType.PARK))", "print(Leisure.build(LeisureType.PARK, 20, 20))")
            .ShouldSucceedPrinting("false", "false");

        Assert.Equal("items [] building_count 0 covered_houses 0 coverage 0 budget 10000", LeisureScript.Values(city));
    }

    // ---- AC-34 and B7: when the figures change ----

    /// <summary>AC-34's city: 20 houses, synced, budget 10000, a park on (6, 0); then the host sets Housing.BuildingCount 0.</summary>
    private static CityState Ac34City()
    {
        var city = TwentyHouses();
        city.Grid.Sync(city);
        LeisureScript.Build(city, ("PARK", 6, 0));
        Assert.Equal("4 20", Figures(city));
        city.Housing.BuildingCount = 0;
        return city;
    }

    [Theory]
    [InlineData("print(Leisure.build(LeisureType.PARK, 6, 0))", "false")]
    [InlineData("print(Leisure.remove(10, 10))", "false")]
    [InlineData("print(Leisure.contract(LeisureType.PLAZA))", "false")]
    [InlineData("print(Leisure.count(LeisureType.PARK))", "1")]
    [InlineData("print(Leisure.cost(LeisureType.PARK))", "1500")]
    [InlineData("print(Leisure.radius(LeisureType.PARK))", "5")]
    public void AC34_a_method_that_builds_or_removes_nothing_does_not_work_coverage_out_again(string line, string printed)
    {
        var city = Ac34City();

        LeisureScript.Run(city, $"AC-34 {line}", line, "print(Leisure.covered_houses, Leisure.coverage)").ShouldSucceedPrinting(printed, "4 20");

        Assert.Equal("4 20", Figures(city));
    }

    [Fact]
    public void AC34_a_method_that_stops_with_an_error_does_not_work_coverage_out_again()
    {
        var city = Ac34City();

        LeisureScript.Run(city, "AC-34 error", "Leisure.build(\"park\", 0, 0)")
            .ShouldFail(ScriptErrorKind.Runtime, line: LeisureScript.Line(1), messageContains: [LeisureScript.TypeOptions], prints: []);

        Assert.Equal("4 20", Figures(city));
    }

    [Fact]
    public void AC34_all_of_them_in_one_run_then_a_build_that_returns_true_works_it_out_again()
    {
        var city = Ac34City();

        LeisureScript.Run(city, "AC-34 whole",
                "print(Leisure.build(LeisureType.PARK, 6, 0), Leisure.remove(10, 10), Leisure.contract(LeisureType.PLAZA))",
                "print(Leisure.count(LeisureType.PARK), Leisure.cost(LeisureType.PARK), Leisure.radius(LeisureType.PARK))",
                "print(Leisure.covered_houses, Leisure.coverage)",
                "print(Leisure.build(LeisureType.PLAZA, 10, 10))",
                "print(Leisure.covered_houses, Leisure.coverage)")
            .ShouldSucceedPrinting("false false false", "1 1500 5", "4 20", "true", "0 0");
    }

    /// <summary>B7: remove and contract that return true work the figures out again too.</summary>
    [Theory]
    [InlineData("print(Leisure.remove(10, 10))")]
    [InlineData("print(Leisure.contract(LeisureType.PLAZA))")]
    public void AC34_B7_a_remove_or_contract_that_returns_true_works_coverage_out_again(string line)
    {
        var city = TwentyHouses();
        city.Grid.Sync(city);
        LeisureScript.Build(city, ("PARK", 6, 0), ("PLAZA", 10, 10));
        Assert.Equal("4 20", Figures(city));
        city.Housing.BuildingCount = 0;

        LeisureScript.Run(city, $"B7 {line}", line, "print(Leisure.covered_houses, Leisure.coverage)").ShouldSucceedPrinting("true", "0 0");
    }

    /// <summary>B7: houses built change covered_houses and coverage only at the next method that builds or removes a place.</summary>
    [Fact]
    public void B7_a_house_built_after_a_place_changes_coverage_only_at_the_next_place_built()
    {
        var city = TwentyHouses();
        LeisureScript.Build(city, ("PARK", 6, 0));

        Script.Run(
                Script.Listing("import Leisure", "import Housing", "print(Housing.expand())", "print(Leisure.covered_houses, Leisure.coverage)"),
                City.Options(city),
                "046 B7 house")
            .ShouldSucceedPrinting("true", "4 20");
        Assert.Equal(20, city.Leisure.Coverage, Tolerance);

        // A place that reaches none of the 21 houses: covered_houses stays 4, coverage becomes 100 x 4 / 21.
        LeisureScript.Run(city, "B7 next place", "print(Leisure.build(LeisureType.PLAZA, -12, -12))", "print(Leisure.covered_houses)")
            .ShouldSucceedPrinting("true", "4");
        Assert.Equal(100.0 * 4 / 21, city.Leisure.Coverage, Tolerance);
    }

    /// <summary>B7: happiness_bonus changes only at the month step, not when a place is built.</summary>
    [Fact]
    public void B7_happiness_bonus_does_not_change_when_a_place_is_built()
    {
        var city = TwentyHouses();
        LeisureScript.Run(city, "B7 bonus", "print(Leisure.build(LeisureType.PARK, 1, 2))", "print(Leisure.coverage, Leisure.happiness_bonus)")
            .ShouldSucceedPrinting("true", "100 0");

        Assert.Equal(0, city.Leisure.HappinessBonus);
    }

    /// <summary>B3: covered_houses and coverage are Leisure's own values, read the same by scripts and hosts.</summary>
    [Fact]
    public void B7_ReadText_shows_the_same_coverage_as_the_script()
    {
        var city = TwentyHouses();
        LeisureScript.Build(city, ("PLAZA", 7, 0));

        Assert.Equal("1", LeisureScript.Reads(city, "covered_houses"));
        Assert.Equal("5", LeisureScript.Reads(city, "coverage"));
        Assert.Equal("1", LeisureScript.Reads(city, "building_count"));
    }
}
