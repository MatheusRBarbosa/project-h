namespace ProjectH.Scripting.World;

/// <summary>Spec 026 G1: a cell of the city grid; (0, 0) is the centre.</summary>
public readonly record struct GridCell(int X, int Z);
