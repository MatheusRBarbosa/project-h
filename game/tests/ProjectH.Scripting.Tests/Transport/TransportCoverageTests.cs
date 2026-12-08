using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Transport;

/// <summary>
/// Spec 045 "Paths" (AC-14) and "Reach and coverage" (AC-15 to AC-19), with the rules A2, B3, B5, B6 and B8 they rest on
/// and the line colours of D2 (TransportLine.ColourIndex), on the public contract: <see cref="TransportState"/>,
/// <see cref="TransportLine"/> and the Transport module. Lines are built by script (<see cref="TransportScript.Line"/>), so
/// every stop is paid; "20 houses" is Housing.BuildingCount 20, set by the host.
/// </summary>
public class TransportCoverageTests
{
    private const double Tolerance = 0.001;

    /// <summary>The cells of the grid (x and z from -20 to 20) that <see cref="TransportState.Covers"/> says a stop reaches.</summary>
    private static List<GridCell> CoveredCells(CityState city)
    {
        var cells = new List<GridCell>();
        for (var z = -20; z <= 20; z++)
        {
            for (var x = -20; x <= 20; x++)
            {
                if (city.Transport.Covers(x, z))
                {
                    cells.Add(new GridCell(x, z));
                }
            }
        }

        return cells;
    }

    /// <summary>covered_houses and coverage as a script prints them, and through the contract: "7 35 | 7 35".</summary>
    private static string Figures(CityState city)
        => $"{TransportScript.Calls(city, "covered_houses", "coverage")} | {TransportScript.Safe(() => city.Transport.CoveredHouses)} {TransportScript.Safe(() => city.Transport.Coverage)}";

    // ---- AC-14: paths ----

    [Fact]
    public void AC14_a_bus_line_runs_along_x_first_then_along_z_between_consecutive_stops()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (-2, 0), (1, 2), (1, -1));

        Assert.Equal("[(-2, 0), (-1, 0), (0, 0), (1, 0), (1, 1), (1, 2), (1, 1), (1, 0), (1, -1)]", TransportScript.Path(city, "Azul"));
    }

    [Fact]
    public void AC14_A2_a_metro_line_with_the_same_stops_has_the_same_path()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Verde", "METRO", (-2, 0), (1, 2), (1, -1));

        Assert.Equal("[(-2, 0), (-1, 0), (0, 0), (1, 0), (1, 1), (1, 2), (1, 1), (1, 0), (1, -1)]", TransportScript.Path(city, "Verde"));
    }

    [Fact]
    public void AC14_a_line_with_one_stop_has_that_corner_as_its_path_and_a_line_with_none_an_empty_path()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Uma", "BUS", (-2, 0));
        TransportScript.Line(city, "Nenhuma", "BUS");

        Assert.Equal("[(-2, 0)]", TransportScript.Path(city, "Uma"));
        Assert.Equal("[]", TransportScript.Path(city, "Nenhuma"));
    }

    [Fact]
    public void AC14_after_remove_stop_the_stops_before_and_after_are_joined_directly()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (-2, 0), (1, 2), (1, -1));

        TransportScript.Run(city, "AC-14 remove", "print(Transport.remove_stop(\"Azul\", 1, 2))").ShouldSucceedPrinting("true");

        Assert.Equal("[(-2, 0), (-1, 0), (0, 0), (1, 0), (1, -1)]", TransportScript.Path(city, "Azul"));
    }

    /// <summary>A2: "When x1 = x2 or z1 = z2 it is a straight run", toward - as well as +.</summary>
    [Fact]
    public void AC14_A2_straight_runs_go_toward_minus_too()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (3, 3), (3, 1), (0, 1));

        Assert.Equal("[(3, 3), (3, 2), (3, 1), (2, 1), (1, 1), (0, 1)]", TransportScript.Path(city, "Azul"));
    }

    /// <summary>Contract: Lines are in creation order; each keeps the name and mode it was created with.</summary>
    [Fact]
    public void AC14_Contract_Lines_are_in_creation_order_with_their_name_and_mode()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (0, 0));
        TransportScript.Line(city, "Verde", "METRO");

        Assert.Equal("Azul/Bus Verde/Metro",
            TransportScript.Safe(() => string.Join(" ", city.Transport.Lines.Select(line => $"{line.Name}/{line.Mode}"))));
        Assert.Equal("2 1 1 0", TransportScript.Safe(() => $"{city.Transport.LineCount} {city.Transport.StopCount} {city.Transport.BusStopCount} {city.Transport.MetroStationCount}"));
    }

    // ---- D2: colours ----

    /// <summary>
    /// D2: "Each line has its own colour, taken when it is created from this palette in turn (the first line created in
    /// the city takes the first colour, the seventh starts the palette again; a removed line's colour is not handed back)".
    /// </summary>
    [Fact]
    public void D2_Contract_ColourIndex_is_taken_in_turn_at_creation_and_not_handed_back()
    {
        var city = TransportScript.City(budget: 10000);
        foreach (var name in new[] { "L1", "L2", "L3", "L4", "L5", "L6", "L7" })
        {
            TransportScript.Line(city, name, "BUS");
        }

        Assert.Equal("L1:0 L2:1 L3:2 L4:3 L5:4 L6:5 L7:0",
            TransportScript.Safe(() => string.Join(" ", city.Transport.Lines.Select(line => $"{line.Name}:{line.ColourIndex}"))));

        TransportScript.Run(city, "D2 remove", "print(Transport.remove_line(\"L2\"))").ShouldSucceedPrinting("true");
        TransportScript.Line(city, "L8", "METRO");
        TransportScript.Line(city, "L2", "BUS");

        Assert.Equal("L1:0 L3:2 L4:3 L5:4 L6:5 L7:0 L8:1 L2:2",
            TransportScript.Safe(() => string.Join(" ", city.Transport.Lines.Select(line => $"{line.Name}:{line.ColourIndex}"))));
    }

    /// <summary>D2: "the first line created in the city takes the first colour": each city counts its own lines.</summary>
    [Fact]
    public void D2_Contract_each_city_starts_the_palette_at_its_first_line()
    {
        var first = TransportScript.City(budget: 10000);
        TransportScript.Line(first, "A", "BUS");
        TransportScript.Line(first, "B", "BUS");
        var second = TransportScript.City(budget: 10000);
        TransportScript.Line(second, "C", "BUS");

        Assert.Equal("0", TransportScript.Safe(() => second.Transport.Lines[0].ColourIndex));
    }

    // ---- AC-15: reach ----

    [Fact]
    public void AC15_a_bus_stops_reach_is_a_circle_of_radius_3_around_its_corner()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (-20, -20));

        var problems = new List<string>();
        foreach (var (x, z) in new[] { (0, 0), (-1, -1), (2, 1), (-3, -1), (0, 2), (0, -3) })
        {
            if (!city.Transport.Covers(x, z)) problems.Add($"Covers({x}, {z}) is false; the stop on (0, 0) reaches it.");
        }

        foreach (var (x, z) in new[] { (2, 2), (-3, -3), (0, 3), (0, -4), (-4, -1) })
        {
            if (city.Transport.Covers(x, z)) problems.Add($"Covers({x}, {z}) is true; no stop reaches it.");
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC15_a_bus_line_on_0_0_and_minus20_minus20_covers_exactly_40_cells_32_and_8()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (-20, -20));

        var cells = CoveredCells(city);

        Assert.Equal(40, cells.Count);
        Assert.Equal(32, cells.Count(cell => cell.X > -10));
        Assert.Equal(8, cells.Count(cell => cell.X <= -10));
    }

    [Fact]
    public void AC15_a_metro_line_on_the_same_corners_covers_exactly_140_cells_112_and_28()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Verde", "METRO", (0, 0), (-20, -20));

        var cells = CoveredCells(city);

        Assert.Equal(140, cells.Count);
        Assert.Equal(112, cells.Count(cell => cell.X > -10));
        Assert.Equal(28, cells.Count(cell => cell.X <= -10));
    }

    /// <summary>B5: the circle runs from the corner to the cell's centre, (x + 0.5 − cx)² + (z + 0.5 − cz)² ≤ r², on the + side too.</summary>
    [Fact]
    public void AC15_B5_the_distance_is_from_the_corner_to_the_cells_centre()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (5, 5), (5, 6));

        // From corner (5, 5): cell (7, 6) is (2.5, 1.5) away, 8.5 ≤ 9; cell (2, 4) is (-2.5, -0.5) away, 6.5 ≤ 9;
        // cell (7, 7) is (2.5, 2.5) away, 12.5 > 9, and from (5, 6) (2.5, 1.5) away: reached by the second stop.
        // Cell (8, 5) is (3.5, 0.5) away from (5, 5) and (3.5, -0.5) from (5, 6): 12.5, not reached.
        Assert.Equal("True True True False", $"{city.Transport.Covers(7, 6)} {city.Transport.Covers(2, 4)} {city.Transport.Covers(7, 7)} {city.Transport.Covers(8, 5)}");
    }

    /// <summary>B5: "cells beyond the grid's edge are simply missing": Covers is false outside the grid, never an error.</summary>
    [Fact]
    public void AC15_B5_cells_beyond_the_grid_are_never_covered()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (21, 21), (-20, -20));

        Assert.Equal("False False True True", $"{city.Transport.Covers(21, 20)} {city.Transport.Covers(-21, -20)} {city.Transport.Covers(20, 20)} {city.Transport.Covers(-20, -20)}");
    }

    /// <summary>B5: "a line with a single stop serves nobody"; Covers is false everywhere for such a line.</summary>
    [Fact]
    public void AC15_B5_a_line_with_one_stop_reaches_no_cell()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (0, 0));
        TransportScript.Line(city, "Verde", "METRO", (5, 5));

        Assert.Empty(CoveredCells(city));
    }

    // ---- AC-16 to AC-19: coverage ----

    [Fact]
    public void AC16_one_stop_is_not_enough_and_the_second_stop_covers_7_houses_at_once()
    {
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (4, 0));
        Assert.Equal("0 0 | 0 0", Figures(city));

        TransportScript.Run(city, "AC-16", "print(Transport.add_stop(\"Azul\", 10, 0), Transport.covered_houses, Transport.coverage)")
            .ShouldSucceedPrinting("true 7 35");

        var reached = TransportScript.TwentyHouses.Where(cell => city.Transport.Covers(cell.X, cell.Z)).Select(cell => $"({cell.X}, {cell.Z})");
        Assert.Equal("(1, 0) (1, -1) (1, 1) (2, 0) (1, -2) (2, -1) (2, 1)", string.Join(" ", reached));
    }

    [Fact]
    public void AC17_the_metro_reaches_farther_14_houses_coverage_70_budget_5600()
    {
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (4, 0), (10, 0));
        TransportScript.Line(city, "Verde", "METRO", (-6, 0), (-20, -20));

        Assert.Equal("14 70 | 14 70", Figures(city));
        Assert.Equal(5600, city.Economy.Budget);
        var added = new[] { new GridCell(-1, 0), new GridCell(-1, -1), new GridCell(-1, 1), new GridCell(-1, -2), new GridCell(-2, 0), new GridCell(-2, -1), new GridCell(-2, 1) };
        Assert.All(added, cell => Assert.True(city.Transport.Covers(cell.X, cell.Z), $"Covers({cell.X}, {cell.Z}) is false; Verde's station on (-6, 0) reaches it."));
        Assert.False(city.Transport.Covers(-1, 2), "Covers(-1, 2) is true; (-1, 2) is 36.5 cells² from (-6, 0), beyond radius 6.");
    }

    [Fact]
    public void AC18_houses_count_once_and_losing_a_stop_or_a_line_takes_their_houses_away()
    {
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (4, 0), (10, 0));
        TransportScript.Line(city, "Verde", "METRO", (-6, 0), (-20, -20));

        TransportScript.Line(city, "Rosa", "BUS", (4, 1), (4, 2));
        Assert.Equal("14 70 | 14 70", Figures(city));
        Assert.Equal("6", TransportScript.Calls(city, "stop_count"));

        TransportScript.Run(city, "AC-18 remove_stop", "print(Transport.remove_stop(\"Azul\", 10, 0), Transport.covered_houses, Transport.coverage)")
            .ShouldSucceedPrinting("true 13 65");
        Assert.False(city.Transport.Covers(1, -2), "Covers(1, -2) is true; Azul, with one stop left, serves nobody and Rosa does not reach (1, -2).");

        TransportScript.Run(city, "AC-18 remove_line", "print(Transport.remove_line(\"Rosa\"), Transport.covered_houses, Transport.coverage)")
            .ShouldSucceedPrinting("true 7 35");
    }

    [Fact]
    public void AC19_with_no_houses_coverage_is_0()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));

        Assert.Equal("0 0 | 0 0", Figures(city));
    }

    /// <summary>B5: "A house counted but not placed (no room on the grid) is not covered", but it counts in coverage.</summary>
    [Fact]
    public void AC19_B5_a_house_counted_but_not_placed_is_not_covered_and_still_counts_in_coverage()
    {
        // 1700 houses: the 41 x 41 grid holds 1681, so 19 are not placed. The stops on (0, 0) and (1, 0) reach 38 cells
        // (rows z = -1 and 0: x from -3 to 3; z = -2 and 1: x from -3 to 3; z = -3 and 2: x from -2 to 2), every one a house.
        var city = TransportScript.City(houses: 1700, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));

        Assert.Equal(1681, city.Grid.Buildings.Count(building => building.Type == BuildingType.Housing));
        Assert.Equal(38, CoveredCells(city).Count);
        Assert.Equal(38, city.Transport.CoveredHouses);
        Assert.Equal(100.0 * 38 / 1700, city.Transport.Coverage, 9);
    }

    // ---- B6, B8: when the figures change ----

    /// <summary>
    /// B6, B8: a call of add_stop that returns true works coverage out again with the houses on the grid now; create_line,
    /// the queries and a stop method that returns false do not. A house Housing.expand() added earlier in the same run counts
    /// at the next stop method that returns true (every Transport method syncs the grid first).
    /// </summary>
    [Fact]
    public void B6_B8_only_a_stop_method_that_returns_true_works_coverage_out_again_with_the_houses_of_the_grid()
    {
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (4, 0), (10, 0));

        // House 21 goes on (1, 2), which Azul does not reach.
        Script.Run(
                Script.Listing(
                    "import Transport",
                    "import Housing",
                    "print(Housing.expand(), Housing.building_count)",
                    "print(Transport.coverage)",
                    "print(Transport.create_line(\"Nova\", TransportMode.BUS), Transport.line_stop_count(\"Azul\"), Transport.coverage)",
                    "print(Transport.add_stop(\"Azul\", 4, 0), Transport.remove_stop(\"Nova\", 0, 0), Transport.remove_line(\"Nada\"), Transport.coverage)",
                    "print(Transport.add_stop(\"Nova\", -15, -15), Transport.covered_houses)"),
                City.Options(city),
                "045 B6 B8")
            .ShouldSucceedPrinting("true 21", "35", "true 2 35", "false false false 35", "true 7");

        Assert.Equal(100.0 * 7 / 21, city.Transport.Coverage, 9);
    }

    /// <summary>B8: houses the host adds or removes change the figures only at the next stop method that returns true.</summary>
    [Fact]
    public void B8_houses_the_host_removes_change_coverage_at_the_next_remove_line_that_returns_true()
    {
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (4, 0), (10, 0));
        TransportScript.Line(city, "Vazia", "BUS");

        city.Housing.BuildingCount = 2;
        Assert.Equal("7 35 | 7 35", Figures(city));

        // remove_line of a line with no stop returns true and works the figures out again (B6).
        TransportScript.Run(city, "B8 remove_line", "print(Transport.remove_line(\"Vazia\"), Transport.covered_houses, Transport.coverage)")
            .ShouldSucceedPrinting("true 0 0");
    }

    /// <summary>B6: "not a stop method that ... stops with a Runtime error": the figures stay as they were.</summary>
    [Fact]
    public void B6_a_stop_method_that_stops_with_a_runtime_error_works_nothing_out()
    {
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (4, 0), (10, 0));
        city.Housing.BuildingCount = 0;

        TransportScript.Run(city, "B6 error", "Transport.add_stop(\"Azul\", 99, 0)")
            .ShouldFail(ScriptErrorKind.Runtime, line: TransportScript.Line(1), messageContains: ["from -20 to 21"]);

        Assert.Equal("7 35 | 7 35", Figures(city));
    }

    /// <summary>B5: "Stops and lines that overlap do not add up": two lines on the same corners cover the same houses once.</summary>
    [Fact]
    public void B5_two_lines_on_the_same_corners_cover_each_house_once()
    {
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));
        TransportScript.Line(city, "Rosa", "BUS", (0, 0), (1, 0));

        Assert.Equal("20 100 | 20 100", Figures(city));
        Assert.Equal(100, city.Transport.Coverage, Tolerance);
    }
}
