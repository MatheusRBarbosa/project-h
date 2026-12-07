namespace ProjectH.Scripting.World;

/// <summary>Where the cells of the grid are in the world (spec 027 W1). 1 Godot unit = 1 metre.</summary>
public static class CityLayout
{
    public const double CellSize = 14;

    /// <summary>The world point (X, Z) at the centre of a cell; its y is 0.</summary>
    public static (double X, double Z) CellCentre(GridCell cell) => (cell.X * CellSize, cell.Z * CellSize);

    /// <summary>gridSize x CellSize / 2.</summary>
    public static double HalfExtent(int gridSize) => gridSize * CellSize / 2;

    /// <summary>Spec 053: the width of a street, in metres. Stub: the qa-agent's, for the tests to compile.</summary>
    public static double StreetWidth => throw new NotImplementedException();

    /// <summary>Spec 053 A1: the world point (X, Z) of a grid corner; its y is 0. Stub: the qa-agent's.</summary>
    public static (double X, double Z) CornerPoint(GridCorner corner) => throw new NotImplementedException();
}
