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

    /// <summary>Spec 038: the grid the cell label reads, 41 x 41 cells from −20 to 20.</summary>
    private const int LabelGridSize = 41;

    /// <summary>Spec 038 A2: the cell of the 41 x 41 grid holding the ground point (x, z), or null off the grid.</summary>
    public static GridCell? CellAt(double x, double z)
    {
        if (!OnGrid(x) || !OnGrid(z)) return null;
        return new GridCell(FloorIndex(x + CellSize / 2, -20, 20), FloorIndex(z + CellSize / 2, -20, 20));
    }

    /// <summary>Spec 038 A4: the cell's coordinates as the label writes them, <c>x 12, z -3</c>.</summary>
    public static string CellText(GridCell cell) => Coordinates(cell.X, cell.Z);

    /// <summary>Spec 038 A2b: the grid corner nearest the ground point (x, z), or null off the grid.</summary>
    public static GridCorner? CornerAt(double x, double z)
    {
        if (!OnGrid(x) || !OnGrid(z)) return null;
        return new GridCorner(FloorIndex(x + CellSize, -20, 21), FloorIndex(z + CellSize, -20, 21));
    }

    /// <summary>Spec 038 A4: the corner's coordinates as the label writes them, <c>x 13, z -3</c>.</summary>
    public static string CornerText(GridCorner corner) => Coordinates(corner.X, corner.Z);

    /// <summary>Spec 038 A4: the label's two lines, the cell above the corner.</summary>
    public static string LabelText(GridCell cell, GridCorner corner)
        => "cell   " + CellText(cell) + "\n" + "corner " + CornerText(corner);

    /// <summary>From −410 (included) to 410 (excluded); false for NaN and infinities.</summary>
    private static bool OnGrid(double v)
    {
        var half = HalfExtent(LabelGridSize);
        return v >= -half && v < half;
    }

    private static int FloorIndex(double shifted, int min, int max)
        => Math.Clamp((int)Math.Floor(shifted / CellSize), min, max);

    private static string Coordinates(int x, int z)
        => "x " + x.ToString(System.Globalization.CultureInfo.InvariantCulture)
         + ", z " + z.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
