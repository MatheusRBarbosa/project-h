using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Placement;

/// <summary>
/// Spec 056 B, "One coverage rule" (AC-11, AC-12), on the public contract <see cref="Coverage"/> and the Covers methods of
/// <see cref="TelecomState"/>, <see cref="LeisureState"/> and <see cref="TransportState"/>. B1: a building with a reach of
/// r cells standing at point P (in metres) reaches cell (x, z) when the distance from P to (20x, 20z) is at most 20 × r m;
/// P is (20cx, 20cz) for towers and leisure places and the corner (20cx − 10, 20cz − 10) for transport stops.
///
/// AC-12 ("every coverage criterion of specs 037 (AC-10 to AC-13), 045 (AC-15 to AC-18) and 046 (AC-12 to AC-15) gives the
/// same values through the shared rule") is checked twice: those specs' own tests stay as they are
/// (Telecom/TelecomCoverageTests, Transport/TransportCoverageTests, Leisure/LeisureCoverageTests), and the tests below
/// check, cell by cell over the whole grid, that each module's Covers agrees with <see cref="Coverage.Reaches"/> from its
/// buildings' points (B2: "One implementation serves Telecom, Transport, Leisure and the queries of C").
/// </summary>
public class CoverageRuleTests
{
    private static readonly GridCell[] AllCells =
        Enumerable.Range(-20, 41).SelectMany(z => Enumerable.Range(-20, 41).Select(x => new GridCell(x, z))).ToArray();

    // ---- AC-11 ----

    [Theory]
    [InlineData(3, 4, true)]
    [InlineData(5, 0, true)]
    [InlineData(4, 4, false)]
    public void AC11_from_the_centre_of_cell_0_0_radius_5(int x, int z, bool reaches)
        => Assert.Equal(reaches, Coverage.Reaches(0, 0, 5, new GridCell(x, z)));

    [Theory]
    [InlineData(2, 1, true)]
    [InlineData(-3, -1, true)]
    [InlineData(2, 2, false)]
    [InlineData(0, 3, false)]
    public void AC11_from_corner_0_0_the_point_minus10_minus10_radius_3(int x, int z, bool reaches)
        => Assert.Equal(reaches, Coverage.Reaches(-10, -10, 3, new GridCell(x, z)));

    /// <summary>B1 "at most": a cell centre exactly 20 × r m away is reached; a fractional radius counts too (C2).</summary>
    [Theory]
    [InlineData(0, 0, 0, 0, 0, true)]
    [InlineData(0, 0, 0, 1, 0, false)]
    [InlineData(0, 0, 1, 1, 0, true)]
    [InlineData(0, 0, 1, 1, 1, false)]
    [InlineData(0, 0, 1.5, 1, 1, true)]
    [InlineData(0, 0, 1.5, 2, 0, false)]
    [InlineData(100, -60, 2, 7, -3, true)]
    [InlineData(100, -60, 2, 8, -3, false)]
    public void B1_the_distance_is_at_most_20_times_r_metres(double pointX, double pointZ, double radius, int x, int z, bool reaches)
        => Assert.Equal(reaches, Coverage.Reaches(pointX, pointZ, radius, new GridCell(x, z)));

    /// <summary>Contract: HousesInRange counts the placed houses whose cell the point reaches (20 houses, the first 20 cells).</summary>
    [Theory]
    [InlineData(0, 0, 0, 1)]
    [InlineData(0, 0, 1, 5)]
    [InlineData(0, 0, 1.5, 9)]
    [InlineData(0, 0, 2, 13)]
    [InlineData(200, 200, 3, 0)]
    [InlineData(-10, -10, 1, 4)]
    public void Contract_HousesInRange_counts_the_placed_houses_whose_cell_the_point_reaches(double pointX, double pointZ, double radius, int houses)
    {
        var city = City.Make(c => c.Housing.BuildingCount = 20);
        city.Grid.Sync(city);

        Assert.Equal(houses, Coverage.HousesInRange(city, pointX, pointZ, radius));
    }

    // ---- AC-12: Covers is the shared rule ----

    [Fact]
    public void AC12_TelecomState_Covers_agrees_with_Coverage_Reaches_from_each_towers_cell_centre_on_every_cell()
    {
        var city = City.Make(c => c.Economy.Budget = 10000);
        GridCell[] towers = [new(0, 0), new(6, 0), new(-20, 20), new(13, -7)];
        Script.Run(Script.Listing(["import Telecom", .. towers.Select(t => $"print(Telecom.build_tower({t.X}, {t.Z}))")]), City.Options(city), "056 AC-12 towers")
            .ShouldSucceedPrinting("true", "true", "true", "true");

        var problems = AllCells
            .Where(cell => city.Telecom.Covers(cell.X, cell.Z) != towers.Any(t => Coverage.Reaches(20.0 * t.X, 20.0 * t.Z, 5, cell)))
            .Select(cell => $"({cell.X}, {cell.Z})")
            .ToArray();
        Assert.True(problems.Length == 0, $"TelecomState.Covers and Coverage.Reaches disagree on {problems.Length} cells: {string.Join(", ", problems.Take(10))}.");
    }

    [Fact]
    public void AC12_LeisureState_Covers_agrees_with_Coverage_Reaches_from_each_places_cell_centre_on_every_cell()
    {
        var city = City.Make(c => c.Economy.Budget = 100000);
        (string Type, GridCell Cell)[] places = [("PARK", new(0, 0)), ("SPORTS_COURT", new(-9, 4)), ("PLAZA", new(20, -20))];
        Script.Run(Script.Listing(["import Leisure", .. places.Select(p => $"print(Leisure.build(LeisureType.{p.Type}, {p.Cell.X}, {p.Cell.Z}))")]), City.Options(city), "056 AC-12 places")
            .ShouldSucceedPrinting("true", "true", "true");

        // Every type reaches 5 cells since D-112.
        var problems = AllCells
            .Where(cell => city.Leisure.Covers(cell.X, cell.Z) != places.Any(p => Coverage.Reaches(20.0 * p.Cell.X, 20.0 * p.Cell.Z, 5, cell)))
            .Select(cell => $"({cell.X}, {cell.Z})")
            .ToArray();
        Assert.True(problems.Length == 0, $"LeisureState.Covers and Coverage.Reaches disagree on {problems.Length} cells: {string.Join(", ", problems.Take(10))}.");
    }

    [Fact]
    public void AC12_TransportState_Covers_agrees_with_Coverage_Reaches_from_each_stops_corner_on_every_cell()
    {
        var city = City.Make(c => c.Economy.Budget = 100000);
        Script.Run(Script.Listing(
                "import Transport",
                "print(Transport.create_line(\"B\", TransportMode.BUS), Transport.add_stop(\"B\", 0, 0), Transport.add_stop(\"B\", -20, -20), Transport.add_stop(\"B\", 21, 5))",
                "print(Transport.create_line(\"M\", TransportMode.METRO), Transport.add_stop(\"M\", 10, -4), Transport.add_stop(\"M\", -7, 21))",
                "print(Transport.create_line(\"Lone\", TransportMode.METRO), Transport.add_stop(\"Lone\", -12, 0))"),
            City.Options(city), "056 AC-12 stops")
            .ShouldSucceedPrinting("true true true true", "true true true", "true true");

        (GridCorner Stop, int Radius)[] reaching =
        [
            (new(0, 0), 3), (new(-20, -20), 3), (new(21, 5), 3),
            (new(10, -4), 6), (new(-7, 21), 6),
            // The lone metro stop on (-12, 0) is on a line with one stop: it reaches nothing (spec 045 B5).
        ];
        var problems = AllCells
            .Where(cell => city.Transport.Covers(cell.X, cell.Z)
                != reaching.Any(s => Coverage.Reaches(20.0 * s.Stop.X - 10, 20.0 * s.Stop.Z - 10, s.Radius, cell)))
            .Select(cell => $"({cell.X}, {cell.Z})")
            .ToArray();
        Assert.True(problems.Length == 0, $"TransportState.Covers and Coverage.Reaches disagree on {problems.Length} cells: {string.Join(", ", problems.Take(10))}.");
    }

    /// <summary>B2: "every coverage figure stays the same": spec 037 AC-10's figure (a tower on (6, 0) with 20 houses: 4).</summary>
    [Fact]
    public void AC12_a_tower_on_6_0_with_20_houses_still_covers_4_houses()
    {
        var city = City.Make(c =>
        {
            c.Economy.Budget = 1000;
            c.Housing.BuildingCount = 20;
        });

        Script.Run(Script.Listing("import Telecom", "Telecom.build_tower(6, 0)", "print(Telecom.covered_houses)"), City.Options(city), "056 AC-12 037")
            .ShouldSucceedPrinting("4");

        city.Grid.Sync(city);
        Assert.Equal(4, Coverage.HousesInRange(city, 120, 0, 5));
    }
}
