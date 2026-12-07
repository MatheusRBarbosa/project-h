namespace ProjectH.Scripting.World;

/// <summary>Spec 053 B1 to B6: the streets of the 41 x 41 grid, worked out from the cells that are taken.</summary>
public static class CityStreets
{
    public static bool IsStreetLine(int coordinate) => throw new NotImplementedException();

    public static (int X, int Z) BlockOf(GridCell cell) => throw new NotImplementedException();

    public static IReadOnlyList<StreetSegment> Segments(IEnumerable<GridCell> taken) => throw new NotImplementedException();

    public static IReadOnlyList<GridCorner> Crossings(IEnumerable<GridCell> taken) => throw new NotImplementedException();

    public static IReadOnlyList<StreetSegment> Segments(CityGrid grid) => throw new NotImplementedException();

    public static IReadOnlyList<GridCorner> Crossings(CityGrid grid) => throw new NotImplementedException();
}
