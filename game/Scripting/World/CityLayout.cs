namespace ProjectH.Scripting.World;

/// <summary>Where the cells of the grid are in the world (spec 027 W1, spec 053 A1). 1 Godot unit = 1 metre.</summary>
public static class CityLayout
{
    public const double CellSize = 20;

    /// <summary>Spec 053: the width of a street, in metres; it fills the joint between two models of at most 13 m.</summary>
    public const double StreetWidth = 7;

    /// <summary>The world point (X, Z) at the centre of a cell; its y is 0.</summary>
    public static (double X, double Z) CellCentre(GridCell cell) => (cell.X * CellSize, cell.Z * CellSize);

    /// <summary>gridSize x CellSize / 2.</summary>
    public static double HalfExtent(int gridSize) => gridSize * CellSize / 2;

    /// <summary>Spec 053 A1: the world point (X, Z) of a grid corner, the corner of its cell toward −x and −z; its y is 0.</summary>
    public static (double X, double Z) CornerPoint(GridCorner corner)
        => (corner.X * CellSize - CellSize / 2, corner.Z * CellSize - CellSize / 2);
}
