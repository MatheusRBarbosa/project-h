namespace ProjectH.Scripting.World;

/// <summary>Spec 065 R1, R2: what a building leaves on its cell when it burns down or collapses.</summary>
public enum RuinKind
{
    Rubble,
    CharredHouse,
}

/// <summary>Spec 065 R4: a ruin standing on a cell of the grid. Not a building (R5).</summary>
public readonly record struct Ruin(GridCell Cell, RuinKind Kind);
