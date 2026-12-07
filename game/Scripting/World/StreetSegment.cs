namespace ProjectH.Scripting.World;

/// <summary>Spec 053 B4: one cell edge on a street line, from the corner with the smaller x or z.</summary>
public readonly record struct StreetSegment(GridCorner From, GridCorner To);
