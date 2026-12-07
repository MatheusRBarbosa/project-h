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

    /// <summary>Spec 038 A2: the cell of the 41 x 41 grid holding the ground point (x, z), or null off the grid.</summary>
    public static GridCell? CellAt(double x, double z) => throw new NotImplementedException();

    /// <summary>Spec 038 A4: the cell's coordinates as the label writes them, <c>x 12, z -3</c>.</summary>
    public static string CellText(GridCell cell) => throw new NotImplementedException();

    /// <summary>Spec 038 A2b: the grid corner nearest the ground point (x, z), or null off the grid.</summary>
    public static GridCorner? CornerAt(double x, double z) => throw new NotImplementedException();

    /// <summary>Spec 038 A4: the corner's coordinates as the label writes them, <c>x 13, z -3</c>.</summary>
    public static string CornerText(GridCorner corner) => throw new NotImplementedException();

    /// <summary>Spec 038 A4: the label's two lines, the cell above the corner.</summary>
    public static string LabelText(GridCell cell, GridCorner corner) => throw new NotImplementedException();
}
