using ProjectH.Scripting.API;

namespace ProjectH.Scripting.World;

/// <summary>Spec 034: where a district is drawn on the ground and in which colour. 1 Godot unit = 1 metre.</summary>
public static class DistrictLayout
{
    /// <summary>B1: the tint lies this high above the ground, in metres.</summary>
    public const double TintHeight = 0.01;

    /// <summary>B2: the border strips lie this high, 1 mm above the tint.</summary>
    public const double BorderHeight = 0.011;

    /// <summary>B4: the name floats this high above the label point.</summary>
    public const double LabelHeight = 12;

    /// <summary>B1: the tint's opacity.</summary>
    public const double TintOpacity = 0.2;

    /// <summary>B2: the border's opacity.</summary>
    public const double BorderOpacity = 0.7;

    /// <summary>B2: the width of a border strip, in metres.</summary>
    public const double BorderWidth = 0.6;

    /// <summary>A1: the district's area in metres.</summary>
    public static (double MinX, double MinZ, double MaxX, double MaxZ) Area(District district)
    {
        const double half = CityLayout.CellSize / 2;
        return (
            CityLayout.CellSize * district.MinX - half,
            CityLayout.CellSize * district.MinZ - half,
            CityLayout.CellSize * district.MaxX + half,
            CityLayout.CellSize * district.MaxZ + half);
    }

    /// <summary>A2: the centre of the area.</summary>
    public static (double X, double Z) LabelPoint(District district)
    {
        var area = Area(district);
        return ((area.MinX + area.MaxX) / 2, (area.MinZ + area.MaxZ) / 2);
    }

    /// <summary>B3: the district's colour as <c>#RRGGBB</c>, from the types it allows now.</summary>
    public static string TintColour(District district)
    {
        if (district.Zones.Count != 1)
            return "#E68FAC";
        return district.Zones[0] switch
        {
            ZoneType.Housing => "#F2C14E",
            ZoneType.Commercial => "#5B8DEF",
            ZoneType.Industry => "#A47CC9",
            ZoneType.Office => "#3FB6A8",
            _ => "#E68FAC",
        };
    }
}
