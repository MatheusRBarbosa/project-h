namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 033 A3: a named rectangle of building-grid cells and the building types it allows. Its name and area never
/// change; only <see cref="AdministrationState.SetZones"/> changes its zones.
/// </summary>
public sealed class District
{
    internal District(string name, int minX, int minZ, int maxX, int maxZ, IReadOnlyList<ZoneType> zones)
    {
        Name = name;
        MinX = minX;
        MinZ = minZ;
        MaxX = maxX;
        MaxZ = maxZ;
        Zones = zones;
    }

    public string Name { get; }

    public int MinX { get; }

    public int MinZ { get; }

    public int MaxX { get; }

    public int MaxZ { get; }

    /// <summary>Each allowed type once, in enum order.</summary>
    public IReadOnlyList<ZoneType> Zones { get; internal set; }

    public bool Allows(ZoneType zone) => Zones.Contains(zone);

    public bool Contains(int x, int z) => x >= MinX && x <= MaxX && z >= MinZ && z <= MaxZ;

    /// <summary>Whether the two rectangles share at least one cell (touching along an edge is not sharing).</summary>
    internal bool Overlaps(int minX, int minZ, int maxX, int maxZ)
        => minX <= MaxX && maxX >= MinX && minZ <= MaxZ && maxZ >= MinZ;
}
