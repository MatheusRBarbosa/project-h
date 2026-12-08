namespace ProjectH.Scripting.World;

/// <summary>Spec 066 F2, F4: the street a building's front opens onto. Contract written by the qa-agent at RED.</summary>
public enum Facing
{
    PlusZ,
    PlusX,
    MinusZ,
    MinusX,
}

/// <summary>
/// Spec 066: which of its three looks a building shows on a cell (V1 to V3) and which way everything on a cell faces
/// (F1 to F5). Reads no state. Contract written by the qa-agent at RED.
/// </summary>
public static class BuildingLook
{
    /// <summary>V1: a, b and c.</summary>
    public const int VariantCount = 3;

    /// <summary>V1: true for the six types with three looks.</summary>
    public static bool HasVariants(BuildingType type) => type is BuildingType.Housing or BuildingType.Commercial
        or BuildingType.Industry or BuildingType.IndustryIntermediate or BuildingType.IndustryHighTech or BuildingType.Office;

    /// <summary>V2: 0 = a, 1 = b, 2 = c; 0 for every type without variants.</summary>
    public static int VariantOf(BuildingType type, GridCell cell)
        => HasVariants(type) ? (int)((((long)cell.X + 2L * cell.Z) % VariantCount + VariantCount) % VariantCount) : 0;

    /// <summary>F2: the pinwheel facing of <paramref name="cell"/>.</summary>
    public static Facing FacingOf(GridCell cell)
    {
        var xOdd = (cell.X & 1) != 0;
        var zOdd = (cell.Z & 1) != 0;
        return (xOdd, zOdd) switch
        {
            (false, false) => Facing.MinusZ,
            (true, false) => Facing.PlusX,
            (true, true) => Facing.PlusZ,
            _ => Facing.MinusX,
        };
    }

    /// <summary>F4: the yaw about the vertical axis, in degrees, that turns a model's front (+Z) to <paramref name="facing"/>.</summary>
    public static double YawDegrees(Facing facing) => facing switch
    {
        Facing.PlusX => 90,
        Facing.MinusZ => 180,
        Facing.MinusX => 270,
        _ => 0,
    };
}
