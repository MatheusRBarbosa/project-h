using ProjectH.Scripting.API;

namespace ProjectH.Scripting.World;

/// <summary>
/// Spec 056 B: the one coverage rule of Telecom, Transport, Leisure and the houses_in_range queries. A building with a reach
/// of r cells standing at point P (in metres) reaches cell (x, z) when the distance from P to the cell's centre (20x, 20z) is
/// at most 20 × r m. P is (20cx, 20cz) for towers and leisure places, and the grid corner (20cx − 10, 20cz − 10) for
/// transport stops. Contract written by the qa-agent at RED.
/// </summary>
public static class Coverage
{
    /// <summary>B1: whether a building of reach <paramref name="radiusCells"/> standing at (pointX, pointZ) m reaches the cell.</summary>
    public static bool Reaches(double pointX, double pointZ, double radiusCells, GridCell cell)
        => throw new NotImplementedException();

    /// <summary>C: the houses placed on the city's grid whose cell the point reaches.</summary>
    public static int HousesInRange(CityState city, double pointX, double pointZ, double radiusCells)
        => throw new NotImplementedException();
}
