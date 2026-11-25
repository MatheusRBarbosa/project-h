namespace ProjectH.Scripting.World;

/// <summary>Spec 026 G7: a building that stands on a cell of the grid.</summary>
public readonly record struct PlacedBuilding(BuildingType Type, GridCell Cell);
