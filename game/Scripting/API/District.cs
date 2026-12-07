namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 033 A3: a named rectangle of building-grid cells and the building types it allows. Stub written by the
/// qa-agent at RED (contract only).
/// </summary>
public sealed class District
{
    public string Name => throw new NotImplementedException();

    public int MinX => throw new NotImplementedException();

    public int MinZ => throw new NotImplementedException();

    public int MaxX => throw new NotImplementedException();

    public int MaxZ => throw new NotImplementedException();

    /// <summary>Each allowed type once, in enum order.</summary>
    public IReadOnlyList<ZoneType> Zones => throw new NotImplementedException();

    public bool Allows(ZoneType zone) => throw new NotImplementedException();

    public bool Contains(int x, int z) => throw new NotImplementedException();
}
