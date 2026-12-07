using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Telecom;

/// <summary>
/// Spec 037 "Reach and coverage" (AC-10 to AC-13), expand() (AC-14 to AC-17) and B6 (when the figures change), through the
/// script methods and <see cref="TelecomState"/>. Helpers and notation: <see cref="TelecomScript"/>.
/// </summary>
public class TelecomCoverageTests
{
    private const double Tolerance = 0.001;

    private static CityState TwentyHouses(double budget = 10000) => TelecomScript.City(houses: 20, budget: budget);

    /// <summary>The cells of the 41 x 41 grid, from -20 to 20 on each axis.</summary>
    private static IEnumerable<GridCell> GridCells()
        => Enumerable.Range(-20, 41).SelectMany(z => Enumerable.Range(-20, 41).Select(x => new GridCell(x, z)));

    // ---- AC-10 ----

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(5, 0, true)]
    [InlineData(3, 4, true)]
    [InlineData(-4, -3, true)]
    [InlineData(4, 4, false)]
    [InlineData(5, 1, false)]
    // B3 between cell centres: the four ends of the circle and the cells just past them.
    [InlineData(-5, 0, true)]
    [InlineData(0, 5, true)]
    [InlineData(0, -5, true)]
    [InlineData(6, 0, false)]
    [InlineData(0, -6, false)]
    [InlineData(-4, 3, true)]
    [InlineData(-4, -4, false)]
    public void AC10_with_one_tower_on_0_0_Covers_is_a_circle(int x, int z, bool covered)
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.BuildTowers(city, new GridCell(0, 0));

        Assert.Equal(covered, city.Telecom.Covers(x, z));
    }

    [Fact]
    public void AC10_one_tower_on_0_0_covers_exactly_81_cells_of_the_grid()
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.BuildTowers(city, new GridCell(0, 0));

        Assert.Equal(81, GridCells().Count(cell => city.Telecom.Covers(cell.X, cell.Z)));
    }

    /// <summary>B3: "cells beyond the grid's edge are simply missing": a tower in a corner covers the 26 cells of its quarter circle.</summary>
    [Fact]
    public void AC10_B3_a_tower_in_a_corner_covers_only_the_26_cells_inside_the_grid()
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.BuildTowers(city, new GridCell(20, 20));

        Assert.Equal(26, GridCells().Count(cell => city.Telecom.Covers(cell.X, cell.Z)));
        Assert.True(city.Telecom.Covers(15, 20));
        Assert.True(city.Telecom.Covers(17, 16));
        Assert.False(city.Telecom.Covers(16, 16));
    }

    /// <summary>B3: Covers(x, z) is false for a cell outside the grid, never an error, even inside a tower's circle.</summary>
    [Theory]
    [InlineData(21, 20)]
    [InlineData(20, 21)]
    [InlineData(23, 23)]
    [InlineData(-21, 0)]
    [InlineData(int.MaxValue, 0)]
    [InlineData(0, int.MinValue)]
    public void AC10_B3_Covers_is_false_outside_the_grid_never_an_error(int x, int z)
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.BuildTowers(city, new GridCell(20, 20));

        Assert.False(city.Telecom.Covers(x, z));
    }

    /// <summary>B3: with no tower, no cell is covered.</summary>
    [Fact]
    public void AC10_B3_with_no_tower_Covers_is_false_everywhere()
    {
        var telecom = new CityState().Telecom;

        Assert.DoesNotContain(GridCells(), cell => telecom.Covers(cell.X, cell.Z));
    }

    // ---- AC-11 ----

    [Fact]
    public void AC11_twenty_houses_and_a_tower_on_6_0_cover_4_houses_coverage_20_at_once()
    {
        var city = TwentyHouses();
        TelecomScript.Run(city, "AC-11", "print(Telecom.build_tower(6, 0))", "print(Telecom.covered_houses, Telecom.coverage)")
            .ShouldSucceedPrinting("true", "4 20");

        Assert.Equal(4, city.Telecom.CoveredHouses);
        Assert.Equal(20, city.Telecom.Coverage, Tolerance);
    }

    [Fact]
    public void AC11_the_four_covered_houses_are_those_on_1_0_2_minus1_2_0_2_1()
    {
        var city = TwentyHouses();
        TelecomScript.BuildTowers(city, new GridCell(6, 0));

        GridCell[] expected = [new(1, 0), new(2, -1), new(2, 0), new(2, 1)];
        var covered = TelecomScript.TwentyHouses.Where(cell => city.Telecom.Covers(cell.X, cell.Z)).ToArray();
        Assert.Equal(expected.OrderBy(cell => (cell.X, cell.Z)), covered.OrderBy(cell => (cell.X, cell.Z)));
    }

    // ---- AC-12 ----

    [Fact]
    public void AC12_towers_do_not_add_up_and_removing_one_works_coverage_out_again()
    {
        var city = TwentyHouses();
        TelecomScript.BuildTowers(city, new GridCell(6, 0));

        TelecomScript.Run(city, "AC-12",
                "print(Telecom.build_tower(7, 0))",
                "print(Telecom.covered_houses, Telecom.coverage)",
                "print(Telecom.remove_tower(6, 0))",
                "print(Telecom.covered_houses, Telecom.coverage)")
            .ShouldSucceedPrinting("true", "4 20", "true", "1 5");

        Assert.Equal(1, city.Telecom.CoveredHouses);
        Assert.Equal(5, city.Telecom.Coverage, Tolerance);
    }

    // ---- AC-13 ----

    [Fact]
    public void AC13_a_tower_on_1_2_covers_all_20_houses()
    {
        var city = TwentyHouses();
        TelecomScript.Run(city, "AC-13", "print(Telecom.build_tower(1, 2))", "print(Telecom.covered_houses, Telecom.coverage)")
            .ShouldSucceedPrinting("true", "20 100");
    }

    [Fact]
    public void AC13_with_no_houses_a_tower_leaves_coverage_0()
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.Run(city, "AC-13 no houses", "print(Telecom.build_tower(0, 0))", "print(Telecom.covered_houses, Telecom.coverage)")
            .ShouldSucceedPrinting("true", "0 0");
    }

    /// <summary>B2/B3: coverage is out of Housing.building_count, and a house counted but not placed is not covered.</summary>
    [Fact]
    public void AC13_B3_a_house_counted_but_not_placed_is_not_covered()
    {
        // Towers on (0, 0) and (20, 20), then 1681 houses: the grid's 1681 cells hold the two towers and 1679 houses, so two
        // houses are counted but not placed. remove_tower(20, 20) works the figures out again: the tower on (0, 0) reaches
        // the 80 other cells of its circle, each with a house; the two unplaced houses are not covered but are counted.
        var city = TelecomScript.City(budget: 1600);
        TelecomScript.BuildTowers(city, new GridCell(0, 0), new GridCell(20, 20));
        city.Housing.BuildingCount = 41 * 41;

        TelecomScript.Run(city, "B3 unplaced", "print(Telecom.remove_tower(20, 20))", "print(Telecom.covered_houses)")
            .ShouldSucceedPrinting("true", "80");

        Assert.Equal(100.0 * 80 / 1681, city.Telecom.Coverage, Tolerance);
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_expand_on_twenty_houses_puts_the_tower_on_1_2_and_covers_them_all()
    {
        var city = TwentyHouses();
        TelecomScript.Run(city, "AC-14", "print(Telecom.expand())", "print(Economy.budget, Telecom.coverage)")
            .ShouldSucceedPrinting("true", "9200 100");

        Assert.Equal([new GridCell(1, 2)], TelecomScript.Towers(city));
    }

    [Fact]
    public void AC14_a_second_expand_returns_false_when_every_house_has_signal()
    {
        var city = TwentyHouses();
        TelecomScript.Run(city, "AC-14 twice", "print(Telecom.expand())", "print(Telecom.expand())", "print(Economy.budget, Telecom.tower_count)")
            .ShouldSucceedPrinting("true", "false", "9200 1");

        Assert.Equal([new GridCell(1, 2)], TelecomScript.Towers(city));
    }

    // ---- AC-15 ----

    [Fact]
    public void AC15_ties_go_to_the_fill_order()
    {
        var city = TelecomScript.City(houses: 1, budget: 1000);
        TelecomScript.Run(city, "AC-15", "print(Telecom.expand())").ShouldSucceedPrinting("true");

        Assert.Equal([new GridCell(0, -1)], TelecomScript.Towers(city));
        Assert.Equal(200, city.Economy.Budget);
    }

    // ---- AC-16 ----

    [Fact]
    public void AC16_the_largest_gain_wins()
    {
        var city = TwentyHouses();
        city.Grid.Sync(city);
        Assert.True(city.Administration.CreateDistrict("Far", 15, 0, 16, 0, ZoneType.Housing));
        city.Housing.BuildingCount = 22;

        TelecomScript.Run(city, "AC-16", "print(Telecom.build_tower(1, 2))", "print(Telecom.expand())", "print(Telecom.covered_houses, Telecom.coverage)")
            .ShouldSucceedPrinting("true", "true", "22 100");

        Assert.Equal([new GridCell(1, 2), new GridCell(11, 0)], TelecomScript.Towers(city));
        Assert.Equal(8400, city.Economy.Budget);
    }

    /// <summary>Setup of AC-16 checked on its own: the two new houses stand on (15, 0) and (16, 0).</summary>
    [Fact]
    public void AC16_setup_the_two_new_houses_stand_in_district_Far()
    {
        var city = TwentyHouses();
        city.Grid.Sync(city);
        Assert.True(city.Administration.CreateDistrict("Far", 15, 0, 16, 0, ZoneType.Housing));
        city.Housing.BuildingCount = 22;
        city.Grid.Sync(city);

        var houses = city.Grid.Buildings.Where(building => building.Type == BuildingType.Housing).Select(building => building.Cell).ToArray();
        Assert.Equal(22, houses.Length);
        Assert.Contains(new GridCell(15, 0), houses);
        Assert.Contains(new GridCell(16, 0), houses);
    }

    /// <summary>B4: the gain counts only houses without signal, so a cell next to covered houses loses to one by the uncovered.</summary>
    [Fact]
    public void AC16_B4_the_gain_counts_only_houses_still_without_signal()
    {
        // 20 houses; a tower on (-6, 0) covers the houses on (-1, 0), (-2, -1), (-2, 0), (-2, 1). The 16 others are best
        // reached from (1, 2) still, which reaches all 20: gain 16 there.
        var city = TwentyHouses();
        TelecomScript.BuildTowers(city, new GridCell(-6, 0));
        Assert.Equal(4, city.Telecom.CoveredHouses);

        TelecomScript.Run(city, "B4 gain", "print(Telecom.expand())", "print(Telecom.covered_houses)").ShouldSucceedPrinting("true", "20");

        Assert.Equal([new GridCell(-6, 0), new GridCell(1, 2)], TelecomScript.Towers(city));
    }

    // ---- AC-17 ----

    [Fact]
    public void AC17_with_no_houses_expand_returns_false_and_changes_nothing()
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.Run(city, "AC-17 no houses", "print(Telecom.expand())").ShouldSucceedPrinting("false");

        Assert.Equal("towers [] tower_count 0 covered_houses 0 coverage 0 budget 1000", TelecomScript.Values(city));
    }

    [Fact]
    public void AC17_with_budget_799_expand_returns_false_and_changes_nothing()
    {
        var city = TelecomScript.City(houses: 1, budget: 799);
        TelecomScript.Run(city, "AC-17 799", "print(Telecom.expand())").ShouldSucceedPrinting("false");

        Assert.Equal("towers [] tower_count 0 covered_houses 0 coverage 0 budget 799", TelecomScript.Values(city));
    }

    /// <summary>B4: "when there is no free cell": every cell of the grid holds a house.</summary>
    [Fact]
    public void AC17_B4_with_no_free_cell_expand_and_build_tower_return_false_and_change_nothing()
    {
        var city = TelecomScript.City(houses: 41 * 41, budget: 10000);
        TelecomScript.Run(city, "B4 full grid", "print(Telecom.expand())", "print(Telecom.build_tower(20, 20))")
            .ShouldSucceedPrinting("false", "false");

        Assert.Equal("towers [] tower_count 0 covered_houses 0 coverage 0 budget 10000", TelecomScript.Values(city));
    }

    // ---- B6: when the figures change ----

    /// <summary>B6: houses built change covered_houses and coverage only at the next tower method that builds or removes a tower.</summary>
    [Fact]
    public void B6_a_house_built_after_a_tower_changes_coverage_only_at_the_next_tower_built()
    {
        var city = TwentyHouses();
        TelecomScript.BuildTowers(city, new GridCell(6, 0));

        Script.Run(
                Script.Listing("import Telecom", "import Housing", "print(Housing.expand())", "print(Telecom.covered_houses, Telecom.coverage)"),
                City.Options(city),
                "037 B6 house")
            .ShouldSucceedPrinting("true", "4 20");
        Assert.Equal(20, city.Telecom.Coverage, Tolerance);

        // A tower that reaches none of the 21 houses: covered_houses stays 4, coverage becomes 100 × 4 / 21.
        TelecomScript.Run(city, "B6 next tower", "print(Telecom.build_tower(-12, -12))", "print(Telecom.covered_houses)")
            .ShouldSucceedPrinting("true", "4");
        Assert.Equal(100.0 * 4 / 21, city.Telecom.Coverage, Tolerance);
    }

    /// <summary>B6: "A tower method that returns false or stops with a Runtime error changes nothing", covered_houses and coverage included.</summary>
    [Theory]
    [InlineData("print(Telecom.build_tower(6, 0))", "false")]
    [InlineData("print(Telecom.build_tower(0, 0))", "false")]
    [InlineData("print(Telecom.remove_tower(9, 9))", "false")]
    [InlineData("print(Telecom.expand())", "false")]
    public void B6_a_tower_method_that_returns_false_does_not_work_coverage_out_again(string line, string printed)
    {
        var city = TwentyHouses();
        TelecomScript.BuildTowers(city, new GridCell(6, 0));
        city.Housing.BuildingCount = 0;
        city.Economy.Budget = 500; // expand() is short of money
        var before = TelecomScript.Values(city);
        Assert.Equal(4, city.Telecom.CoveredHouses);

        TelecomScript.Run(city, $"B6 {line}", line).ShouldSucceedPrinting(printed);

        Assert.Equal(before, TelecomScript.Values(city));
    }

    [Fact]
    public void B6_a_tower_method_that_stops_with_a_runtime_error_does_not_work_coverage_out_again()
    {
        var city = TwentyHouses();
        TelecomScript.BuildTowers(city, new GridCell(6, 0));
        city.Housing.BuildingCount = 0;
        var before = TelecomScript.Values(city);

        TelecomScript.Run(city, "B6 error", "Telecom.build_tower(30, 0)")
            .ShouldFail(ScriptErrorKind.Runtime, line: TelecomScript.Line(1), messageContains: ["from -20 to 20"], prints: []);

        Assert.Equal(before, TelecomScript.Values(city));
    }

    /// <summary>B6: happiness_bonus changes only at the month step, not when a tower is built.</summary>
    [Fact]
    public void B6_happiness_bonus_does_not_change_when_a_tower_is_built()
    {
        var city = TwentyHouses();
        TelecomScript.Run(city, "B6 bonus", "print(Telecom.build_tower(1, 2))", "print(Telecom.coverage, Telecom.happiness_bonus)")
            .ShouldSucceedPrinting("true", "100 0");

        Assert.Equal(0, city.Telecom.HappinessBonus);
    }

    /// <summary>B6: covered_houses and coverage are Telecom's own values, read the same by scripts and hosts.</summary>
    [Fact]
    public void B6_ReadText_shows_the_same_coverage_as_the_script()
    {
        var city = TwentyHouses();
        TelecomScript.BuildTowers(city, new GridCell(7, 0));

        Assert.Equal("1", CityModules.ReadText(city, "Telecom", "covered_houses"));
        Assert.Equal("5", CityModules.ReadText(city, "Telecom", "coverage"));
        Assert.Equal("1", CityModules.ReadText(city, "Telecom", "tower_count"));
    }
}
