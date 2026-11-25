namespace ProjectH.Scripting.World;

/// <summary>Where the cells of the grid are in the world (spec 027 W1). 1 Godot unit = 1 metre.</summary>
public static class CityLayout
{
    public const double CellSize = 14;

    /// <summary>The world point (X, Z) at the centre of a cell; its y is 0.</summary>
    public static (double X, double Z) CellCentre(GridCell cell) => (cell.X * CellSize, cell.Z * CellSize);

    /// <summary>gridSize x CellSize / 2.</summary>
    public static double HalfExtent(int gridSize) => gridSize * CellSize / 2;
}
