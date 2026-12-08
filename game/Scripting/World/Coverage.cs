using ProjectH.Scripting.API;

namespace ProjectH.Scripting.World;

/// <summary>
/// Spec 056 B: the one coverage rule of Telecom, Transport, Leisure and the houses_in_range queries. A building with a reach
/// of r cells standing at point P (in metres) reaches cell (x, z) when the distance from P to the cell's centre (20x, 20z) is
/// at most 20 × r m. P is (20cx, 20cz) for towers and leisure places, and the grid corner (20cx − 10, 20cz − 10) for
/// transport stops.
/// </summary>
public static class Coverage
{
    /// <summary>B1: whether a building of reach <paramref name="radiusCells"/> standing at (pointX, pointZ) m reaches the cell.</summary>
    public static bool Reaches(double pointX, double pointZ, double radiusCells, GridCell cell)
    {
        double dx = cell.X * CityLayout.CellSize - pointX, dz = cell.Z * CityLayout.CellSize - pointZ;
        var reach = radiusCells * CityLayout.CellSize;
        return dx * dx + dz * dz <= reach * reach;
    }

    /// <summary>C: the houses placed on the city's grid whose cell the point reaches.</summary>
    public static int HousesInRange(CityState city, double pointX, double pointZ, double radiusCells)
        => HousesInRange(city, pointX, pointZ, radiusCells, _ => true);

    /// <summary>C1: the placed houses the point reaches, counting only those <paramref name="counts"/> accepts.</summary>
    internal static int HousesInRange(CityState city, double pointX, double pointZ, double radiusCells, Func<GridCell, bool> counts)
    {
        ArgumentNullException.ThrowIfNull(city);
        var houses = 0;
        foreach (var building in city.Grid.Buildings)
        {
            if (building.Type == BuildingType.Housing && Reaches(pointX, pointZ, radiusCells, building.Cell) && counts(building.Cell))
            {
                houses++;
            }
        }

        return houses;
    }

    /// <summary>B1: the point a tower or leisure place on <paramref name="cell"/> stands at, the cell's centre.</summary>
    internal static (double X, double Z) CentreOf(GridCell cell) => (cell.X * CityLayout.CellSize, cell.Z * CityLayout.CellSize);

    /// <summary>B1: the point a transport stop on <paramref name="corner"/> stands at, (20cx − 10, 20cz − 10).</summary>
    internal static (double X, double Z) PointOf(GridCorner corner)
        => (corner.X * CityLayout.CellSize - CityLayout.CellSize / 2, corner.Z * CityLayout.CellSize - CityLayout.CellSize / 2);
}
