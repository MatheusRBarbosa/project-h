using ProjectH.Scripting.World;

namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 056 A5: one build of a service or utility building by the code, with the cell it was given, or a null cell when
/// none was given (it then takes the first free cell in fill order). Contract written by the qa-agent at RED.
/// </summary>
public readonly record struct ServicePlacement(BuildingType Type, GridCell? Cell);
