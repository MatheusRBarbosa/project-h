namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 033: the city's districts (Administration). Same rules and results as the script methods
/// create_district and set_zones; a bad argument throws ArgumentException (or a subclass) and changes nothing.
/// </summary>
public sealed class AdministrationState
{
    /// <summary>The lowest and highest cell coordinate of the 41 x 41 building grid (A3).</summary>
    public const int MinCoordinate = -20;
    public const int MaxCoordinate = 20;

    private readonly List<District> _districts = [];

    public AdministrationState()
    {
        Districts = _districts.AsReadOnly();
    }

    /// <summary>Every district, in creation order.</summary>
    public IReadOnlyList<District> Districts { get; }

    /// <summary>
    /// A3: a new district over the cells from (x1, z1) to (x2, z2), corners in any order. False, and nothing changes,
    /// when the name is taken or the area shares a cell with a district.
    /// </summary>
    public bool CreateDistrict(string name, int x1, int z1, int x2, int z2, params ZoneType[] zones)
    {
        CheckName(name);
        CheckCorner(x1, nameof(x1));
        CheckCorner(z1, nameof(z1));
        CheckCorner(x2, nameof(x2));
        CheckCorner(z2, nameof(z2));
        var allowed = Normalise(zones);

        int minX = Math.Min(x1, x2), maxX = Math.Max(x1, x2), minZ = Math.Min(z1, z2), maxZ = Math.Max(z1, z2);
        if (Find(name) is not null || _districts.Any(district => district.Overlaps(minX, minZ, maxX, maxZ)))
        {
            return false;
        }

        _districts.Add(new District(name, minX, minZ, maxX, maxZ, allowed));
        return true;
    }

    /// <summary>A4: replaces the zones of the named district. False, and nothing changes, for an unknown name.</summary>
    public bool SetZones(string name, params ZoneType[] zones)
    {
        CheckName(name);
        var allowed = Normalise(zones);

        var district = Find(name);
        if (district is null)
        {
            return false;
        }

        district.Zones = allowed;
        return true;
    }

    /// <summary>A valid district name: a string with a character other than white space (A3).</summary>
    internal static bool IsValidName(string? name) => !string.IsNullOrWhiteSpace(name);

    internal static bool IsValidCorner(double value)
        => double.IsFinite(value) && value == Math.Floor(value) && value >= MinCoordinate && value <= MaxCoordinate;

    private District? Find(string name) => _districts.FirstOrDefault(district => district.Name == name);

    private static void CheckName(string name)
    {
        if (!IsValidName(name))
        {
            throw new ArgumentException("A district name needs at least one character other than a space.", nameof(name));
        }
    }

    private static void CheckCorner(int value, string parameter)
    {
        if (value < MinCoordinate || value > MaxCoordinate)
        {
            throw new ArgumentOutOfRangeException(parameter, value, "A district corner is a whole number from -20 to 20.");
        }
    }

    /// <summary>Each zone once, in enum order (A3 "a repeated value counts once"). At least one, every one defined.</summary>
    private static IReadOnlyList<ZoneType> Normalise(ZoneType[] zones)
    {
        if (zones is null || zones.Length == 0)
        {
            throw new ArgumentException("A district allows one or more zones.", nameof(zones));
        }

        if (zones.Any(zone => !Enum.IsDefined(zone)))
        {
            throw new ArgumentException("A zone must be ZoneType.Housing, ZoneType.Commercial, ZoneType.Industry or ZoneType.Office.", nameof(zones));
        }

        return Array.AsReadOnly(zones.Distinct().Order().ToArray());
    }
}
