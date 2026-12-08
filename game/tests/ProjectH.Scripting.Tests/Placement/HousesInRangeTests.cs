using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Placement;

/// <summary>
/// Spec 056 C, "Counting houses in range" (AC-13 to AC-18): Telecom.houses_in_range(x, z), Leisure.houses_in_range(type, x,
/// z), Transport.houses_in_range(mode, x, z) and Administration.houses_in_range(x, z, radius), through scripts. "20 houses"
/// is Housing.BuildingCount 20, which the grid places on the first 20 cells of the fill order: (0, 0), the 4 cells at 1, the
/// 4 at √2, the 4 at 2 and 7 of the 8 at √5, (1, 2) being the 21st.
/// </summary>
public class HousesInRangeTests
{
    private static CityState Houses(int houses = 20, double budget = 0, bool synced = true)
        => Placing.City(budget: budget, houses: houses, synced: synced);

    /// <summary>Everything a query could change (C3): the city's numbers, the coverage figures and every building on the grid.</summary>
    private static string Everything(CityState city)
    {
        var numbers = City.Snapshot(city).OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => $"{pair.Key}={pair.Value.ToString("R", CultureInfo.InvariantCulture)}");
        return string.Join(" ", numbers) + " " + Placing.State(city)
            + $" telecom {city.Telecom.CoveredHouses}/{city.Telecom.Coverage} leisure {city.Leisure.BuildingCount}/{city.Leisure.CoveredHouses}"
            + $" transport {city.Transport.LineCount}/{city.Transport.StopCount}/{city.Transport.CoveredHouses}/{city.Transport.Version}";
    }

    // ---- AC-13: Telecom ----

    [Fact]
    public void AC13_with_20_houses_and_no_tower_Telecom_houses_in_range_6_0_is_4_and_1_2_is_20()
    {
        var city = Houses();

        Placing.Run(city, "AC-13", ["Telecom"], "print(Telecom.houses_in_range(6, 0), Telecom.houses_in_range(1, 2))")
            .ShouldSucceedPrinting("4 20");
    }

    [Fact]
    public void AC13_after_build_tower_1_2_houses_in_range_1_2_is_0_and_the_budget_changes_only_by_the_towers_cost()
    {
        var city = Houses(budget: 1000);

        Placing.Run(city, "AC-13 tower", ["Telecom", "Economy"],
                "print(Telecom.houses_in_range(1, 2), Economy.budget)",
                "print(Telecom.build_tower(1, 2))",
                "print(Telecom.houses_in_range(1, 2), Economy.budget)")
            .ShouldSucceedPrinting("20 1000", "true", "0 200");
    }

    /// <summary>
    /// C1: only houses without signal count. A tower on (0, 4) covers 13 of the 20 houses; of the 7 left, all on z −1 and
    /// −2, a tower on (0, −4) would reach every one (and 6 already covered, which do not count).
    /// </summary>
    [Fact]
    public void C1_Telecom_counts_only_houses_without_signal()
    {
        var city = Houses(budget: 1000);

        Placing.Run(city, "C1 telecom", ["Telecom"],
                "Telecom.build_tower(0, 4)",
                "print(Telecom.covered_houses, Telecom.houses_in_range(0, -4))")
            .ShouldSucceedPrinting("13 7");
    }

    /// <summary>C1: "The cell or corner may be taken; the method only counts": (0, 0) holds a house.</summary>
    [Fact]
    public void C1_a_taken_cell_is_counted_as_any_other_a_tower_on_0_0_would_reach_all_20()
    {
        var city = Houses();

        Placing.Run(city, "C1 taken", ["Telecom", "Leisure"],
                "print(Telecom.houses_in_range(0, 0), Leisure.houses_in_range(LeisureType.PARK, 0, 0))")
            .ShouldSucceedPrinting("20 20");
    }

    // ---- AC-14: Leisure ----

    [Fact]
    public void AC14_with_20_houses_and_no_leisure_plaza_and_park_on_1_2_are_20_and_a_sports_court_on_6_0_is_4()
    {
        var city = Houses();

        Placing.Run(city, "AC-14", ["Leisure"],
                "print(Leisure.houses_in_range(LeisureType.PLAZA, 1, 2), Leisure.houses_in_range(LeisureType.PARK, 1, 2))",
                "print(Leisure.houses_in_range(LeisureType.SPORTS_COURT, 6, 0))")
            .ShouldSucceedPrinting("20 20", "4");
    }

    /// <summary>C1: houses without leisure only: after a park on (1, 2) every house has leisure.</summary>
    [Fact]
    public void C1_after_a_park_on_1_2_no_house_is_left_without_leisure()
    {
        var city = Houses(budget: 10000);

        Placing.Run(city, "C1 leisure", ["Leisure"],
                "print(Leisure.build(LeisureType.PARK, 1, 2))",
                "print(Leisure.houses_in_range(LeisureType.PLAZA, 1, 2), Leisure.houses_in_range(LeisureType.SPORTS_COURT, -1, -2))")
            .ShouldSucceedPrinting("true", "0 0");
    }

    // ---- AC-15: Transport ----

    [Fact]
    public void AC15_with_20_houses_and_no_line_a_bus_stop_on_4_0_would_serve_7_and_a_metro_station_on_minus6_0_7()
    {
        var city = Houses();

        Placing.Run(city, "AC-15", ["Transport"],
                "print(Transport.houses_in_range(TransportMode.BUS, 4, 0), Transport.houses_in_range(TransportMode.METRO, -6, 0))")
            .ShouldSucceedPrinting("7 7");
    }

    [Fact]
    public void AC15_after_a_bus_line_with_stops_4_0_and_10_0_a_bus_stop_on_4_0_would_serve_0()
    {
        var city = Houses(budget: 10000);

        Placing.Run(city, "AC-15 line", ["Transport"],
                "print(Transport.create_line(\"A\", TransportMode.BUS), Transport.add_stop(\"A\", 4, 0), Transport.add_stop(\"A\", 10, 0))",
                "print(Transport.houses_in_range(TransportMode.BUS, 4, 0))")
            .ShouldSucceedPrinting("true true true", "0");
    }

    /// <summary>
    /// C1: "counted as if its line had at least two stops"; a line with a single stop on (4, 0) gives no house transit
    /// (spec 045 B5), so the 7 houses still count.
    /// </summary>
    [Fact]
    public void C1_a_line_with_one_stop_serves_nobody_so_the_7_houses_still_count()
    {
        var city = Houses(budget: 10000);

        Placing.Run(city, "C1 one stop", ["Transport"],
                "print(Transport.create_line(\"A\", TransportMode.BUS), Transport.add_stop(\"A\", 4, 0))",
                "print(Transport.covered_houses, Transport.houses_in_range(TransportMode.BUS, 4, 0))")
            .ShouldSucceedPrinting("true true", "0 7");
    }

    /// <summary>C1: corners go from −20 to 21; the far corner (21, 21) reaches no house of the centre.</summary>
    [Fact]
    public void C1_corner_21_21_is_accepted_and_reaches_no_house()
    {
        var city = Houses();

        Placing.Run(city, "C1 corner 21", ["Transport"], "print(Transport.houses_in_range(TransportMode.METRO, 21, 21))")
            .ShouldSucceedPrinting("0");
    }

    // ---- AC-16: Administration ----

    [Theory]
    [InlineData("0, 0, 0", "1")]
    [InlineData("0, 0, 1", "5")]
    [InlineData("0, 0, 1.5", "9")]
    [InlineData("0, 0, 2", "13")]
    [InlineData("10, 10, 3", "0")]
    public void AC16_with_20_houses_Administration_houses_in_range_counts_the_houses_within_radius_cells(string arguments, string houses)
    {
        var city = Houses();

        Placing.Run(city, $"AC-16 ({arguments})", ["Administration"], $"print(Administration.houses_in_range({arguments}))")
            .ShouldSucceedPrinting(houses);
    }

    [Fact]
    public void AC16_after_a_tower_on_1_2_covering_every_house_0_0_2_is_still_13_served_or_not()
    {
        var city = Houses(budget: 1000);

        Placing.Run(city, "AC-16 tower", ["Administration", "Telecom"],
                "Telecom.build_tower(1, 2)",
                "print(Telecom.covered_houses, Administration.houses_in_range(0, 0, 2))")
            .ShouldSucceedPrinting("20 13");
    }

    // ---- AC-17: errors ----

    public static TheoryData<string, string, string[]> BadArguments() => new()
    {
        { "Telecom", "Telecom.houses_in_range(21, 0)", ["from -20 to 20"] },
        { "Telecom", "Telecom.houses_in_range(0, -20.5)", ["from -20 to 20"] },
        { "Transport", "Transport.houses_in_range(TransportMode.BUS, 22, 0)", ["from -20 to 21"] },
        { "Transport", "Transport.houses_in_range(TransportMode.BUS, 0, -21)", ["from -20 to 21"] },
        { "Leisure", "Leisure.houses_in_range(\"park\", 0, 0)", ["LeisureType.PARK", "LeisureType.SPORTS_COURT", "LeisureType.PLAZA"] },
        { "Leisure", "Leisure.houses_in_range(LeisureType.PARK, 21, 0)", ["from -20 to 20"] },
        { "Transport", "Transport.houses_in_range(\"bus\", 0, 0)", ["TransportMode.BUS", "TransportMode.METRO"] },
        { "Administration", "Administration.houses_in_range(0, 0, -1)", ["radius"] },
        { "Administration", "Administration.houses_in_range(0, 0, \"2\")", ["radius"] },
        { "Administration", "Administration.houses_in_range(21, 0, 1)", ["from -20 to 20"] },
        { "Administration", "Administration.houses_in_range(0, 2.5, 1)", ["from -20 to 20"] },
    };

    [Theory]
    [MemberData(nameof(BadArguments))]
    public void AC17_a_bad_argument_is_a_runtime_error_at_the_call_and_changes_nothing(string module, string call, string[] parts)
    {
        var city = Houses();
        var before = Everything(city);

        Placing.Run(city, $"AC-17 {call}", [module], $"print({call})")
            .ShouldFail(ScriptErrorKind.Runtime, line: Placing.Line(1, 1), messageContains: parts, prints: []);

        Assert.Equal(before, Everything(city));
    }

    /// <summary>C2: radius is "a number of 0 or more"; anything else (here true and null) is the radius error too.</summary>
    [Theory]
    [InlineData("true")]
    [InlineData("null")]
    public void C2_a_radius_that_is_not_a_number_is_a_runtime_error_naming_radius(string radius)
    {
        var city = Houses();

        Placing.Run(city, $"C2 radius {radius}", ["Administration"], $"print(Administration.houses_in_range(0, 0, {radius}))")
            .ShouldFail(ScriptErrorKind.Runtime, line: Placing.Line(1, 1), messageContains: ["radius"], prints: []);
    }

    /// <summary>A wrong number of arguments is the error every module method gives (spec 006): "takes 3 values (x, z, radius)".</summary>
    [Theory]
    [InlineData("Administration", "Administration.houses_in_range(0, 0)", "'houses_in_range' takes 3 values (x, z, radius), but it was given 2.")]
    [InlineData("Telecom", "Telecom.houses_in_range(0)", "'houses_in_range' takes 2 values (x, z), but it was given 1.")]
    [InlineData("Leisure", "Leisure.houses_in_range(LeisureType.PARK, 0)", "'houses_in_range' takes 3 values (type, x, z), but it was given 2.")]
    [InlineData("Transport", "Transport.houses_in_range(TransportMode.BUS, 0, 0, 0)", "'houses_in_range' takes 3 values (mode, x, z), but it was given 4.")]
    public void C_a_wrong_number_of_arguments_gives_the_usual_error(string module, string call, string message)
    {
        var city = Houses();

        var outcome = Placing.Run(city, $"C {call}", [module], call).ShouldFail(ScriptErrorKind.Runtime, line: Placing.Line(1, 1), prints: []);

        Assert.Equal(message, outcome.Result!.Error!.Message);
    }

    // ---- AC-18 / C3: placed houses only ----

    [Fact]
    public void AC18_with_1700_houses_only_the_placed_ones_count_radius_30_from_0_0_gives_at_most_1681_and_exactly_the_placed_ones_in_the_circle()
    {
        var city = Houses(houses: 1700);

        var outcome = Placing.Run(city, "AC-18", ["Administration"], "print(Administration.houses_in_range(0, 0, 30))").ShouldSucceed();

        city.Grid.Sync(city);
        var placedInCircle = city.Grid.Buildings.Count(building =>
            building.Type == BuildingType.Housing && building.Cell.X * building.Cell.X + building.Cell.Z * building.Cell.Z <= 900);
        Assert.Equal(1681, placedInCircle);
        Assert.Equal([placedInCircle.ToString(CultureInfo.InvariantCulture)], outcome.Printed);
    }

    /// <summary>C3: "Every query first syncs the grid": 20 houses counted but never synced are placed and counted.</summary>
    [Fact]
    public void C3_every_query_syncs_the_grid_first_houses_never_synced_are_counted()
    {
        var city = Houses(synced: false);

        Placing.Run(city, "C3 sync", ["Administration", "Telecom", "Leisure", "Transport"],
                "print(Administration.houses_in_range(0, 0, 2))",
                "print(Telecom.houses_in_range(6, 0))",
                "print(Leisure.houses_in_range(LeisureType.PARK, 6, 0))",
                "print(Transport.houses_in_range(TransportMode.BUS, 4, 0))")
            .ShouldSucceedPrinting("13", "4", "4", "7");
    }

    /// <summary>C3: each query separately on a city never synced (so none of them can lean on another's sync).</summary>
    [Theory]
    [InlineData("Telecom", "Telecom.houses_in_range(1, 2)", "20")]
    [InlineData("Leisure", "Leisure.houses_in_range(LeisureType.PLAZA, 1, 2)", "20")]
    [InlineData("Transport", "Transport.houses_in_range(TransportMode.METRO, -6, 0)", "7")]
    [InlineData("Administration", "Administration.houses_in_range(0, 0, 1)", "5")]
    public void C3_each_query_alone_syncs_the_grid_first(string module, string call, string houses)
    {
        var city = Houses(synced: false);

        Placing.Run(city, $"C3 {call}", [module], $"print({call})").ShouldSucceedPrinting(houses);
    }

    /// <summary>C3: "changes nothing: no money, no building, no figure", even with towers, places and a line standing.</summary>
    [Fact]
    public void C3_the_queries_change_nothing()
    {
        var city = Houses(budget: 20000);
        Placing.Run(city, "C3 setup", ["Telecom", "Leisure", "Transport", "Health"],
                "Telecom.build_tower(8, 0)", "Leisure.build(LeisureType.PARK, -8, 0)",
                "Transport.create_line(\"A\", TransportMode.BUS)", "Transport.add_stop(\"A\", 0, 8)", "Transport.add_stop(\"A\", 4, 8)",
                "Health.expand(0, -8)")
            .ShouldSucceed();
        var before = Everything(city);

        Placing.Run(city, "C3 queries", ["Telecom", "Leisure", "Transport", "Administration"],
                "print(Telecom.houses_in_range(1, 2), Leisure.houses_in_range(LeisureType.PLAZA, 1, 2))",
                "print(Transport.houses_in_range(TransportMode.METRO, 0, 0), Administration.houses_in_range(0, 0, 40))")
            .ShouldSucceed();

        Assert.Equal(before, Everything(city));
    }

    /// <summary>C2: radius in cells, fractions allowed: a very large radius counts every placed house, no more.</summary>
    [Fact]
    public void C2_a_radius_larger_than_the_grid_counts_every_placed_house()
    {
        var city = Houses(houses: 37);

        Placing.Run(city, "C2 large radius", ["Administration"], "print(Administration.houses_in_range(-20, 20, 1000000))")
            .ShouldSucceedPrinting("37");
    }
}
