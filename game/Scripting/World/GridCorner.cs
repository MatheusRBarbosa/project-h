namespace ProjectH.Scripting.World;

/// <summary>
/// Spec 053 (and 038, 045): a corner of the grid. Corner (x, z), x and z from −20 to 21, is the corner of cell (x, z)
/// toward −x and −z.
/// </summary>
public readonly record struct GridCorner(int X, int Z);
