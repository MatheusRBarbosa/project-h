namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 033: the city's districts (Administration). Same rules and results as the script methods
/// create_district and set_zones; a bad argument throws ArgumentException (or a subclass) and changes nothing.
/// Stub written by the qa-agent at RED (contract only).
/// </summary>
public sealed class AdministrationState
{
    /// <summary>Every district, in creation order.</summary>
    public IReadOnlyList<District> Districts => throw new NotImplementedException();

    public bool CreateDistrict(string name, int x1, int z1, int x2, int z2, params ZoneType[] zones)
        => throw new NotImplementedException();

    public bool SetZones(string name, params ZoneType[] zones) => throw new NotImplementedException();
}
