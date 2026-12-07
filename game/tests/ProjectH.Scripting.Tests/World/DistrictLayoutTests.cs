using ProjectH.Scripting.API;
using ProjectH.Scripting.Tests.Administration;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 034 - Districts on the ground. The Scripting criteria AC-1 to AC-3 on the contract <see cref="DistrictLayout"/>;
/// the City-stage criteria AC-4 to AC-11 are in Game/DistrictOverlayGameTests.cs.
///
/// Districts are made through the contract (<c>CityState.Administration.CreateDistrict</c> / <c>SetZones</c>, "same rules
/// and results as the script methods", spec 033); where the criterion writes a script call, it is also run as a script.
/// Distances are compared within 1e-9 m. Colours are compared as <c>#RRGGBB</c>, letter case aside.
/// The Office row of B3 is not tested here (spec 039 AC-26).
/// </summary>
public class DistrictLayoutTests
{
    private const double Tolerance = 1e-9;

    private static District Make(string name, int x1, int z1, int x2, int z2, params ZoneType[] zones)
    {
        var city = City.Make();
        Assert.True(city.Administration.CreateDistrict(name, x1, z1, x2, z2, zones), $"Setup: CreateDistrict(\"{name}\", {x1}, {z1}, {x2}, {z2}) returned false.");
        return Districts.Named(city, name);
    }

    private static void AreaShouldBe(District district, double minX, double minZ, double maxX, double maxZ)
    {
        var area = DistrictLayout.Area(district);
        Assert.True(
            Near(area.MinX, minX) && Near(area.MinZ, minZ) && Near(area.MaxX, maxX) && Near(area.MaxZ, maxZ),
            $"Area of {Districts.Show(district)} is ({area.MinX}, {area.MinZ}, {area.MaxX}, {area.MaxZ}), expected ({minX}, {minZ}, {maxX}, {maxZ}).");
    }

    private static void LabelShouldBe(District district, double x, double z)
    {
        var point = DistrictLayout.LabelPoint(district);
        Assert.True(Near(point.X, x) && Near(point.Z, z), $"LabelPoint of {Districts.Show(district)} is ({point.X}, {point.Z}), expected ({x}, {z}).");
    }

    private static void ColourShouldBe(District district, string expected)
    {
        var colour = DistrictLayout.TintColour(district);
        Assert.Matches("^#[0-9A-Fa-f]{6}$", colour);
        Assert.True(string.Equals(colour, expected, StringComparison.OrdinalIgnoreCase), $"TintColour of {Districts.Show(district)} is {colour}, expected {expected}.");
    }

    private static bool Near(double actual, double expected) => Math.Abs(actual - expected) <= Tolerance;

    // ---- AC-1: Area ----

    [Fact]
    public void AC1_a_district_over_X_minus2_to_2_and_Z_minus2_to_2_covers_minus50_to_50()
        => AreaShouldBe(Make("Centro", -2, -2, 2, 2, ZoneType.Housing), -50, -50, 50, 50);

    [Fact]
    public void AC1_the_one_cell_7_7_covers_130_to_150_a_20_by_20_m_square()
        => AreaShouldBe(Make("One", 7, 7, 7, 7, ZoneType.Housing), 130, 130, 150, 150);

    [Fact]
    public void AC1_create_district_A_3_5_1_4_covers_X_10_to_70_and_Z_70_to_110()
        => AreaShouldBe(Make("A", 3, 5, 1, 4, ZoneType.Housing), 10, 70, 70, 110);

    /// <summary>AC-1's third district as the criterion writes it: a script call, corners in any order.</summary>
    [Fact]
    public void AC1_create_district_A_3_5_1_4_run_as_a_script_covers_X_10_to_70_and_Z_70_to_110()
    {
        var city = City.Make();
        Districts.Run(city, "034 AC-1", "print(Administration.create_district(\"A\", 3, 5, 1, 4, ZoneType.INDUSTRY))")
            .ShouldSucceedPrinting("true");

        AreaShouldBe(Districts.Named(city, "A"), 10, 70, 70, 110);
    }

    /// <summary>A1: "Since district corners are -20 to 20, every area lies within ±410": the whole grid is exactly that.</summary>
    [Fact]
    public void AC1_the_whole_grid_covers_minus410_to_410()
        => AreaShouldBe(Make("All", -20, -20, 20, 20, ZoneType.Housing), -410, -410, 410, 410);

    /// <summary>A1 on a district that is not square and not centred, so X and Z cannot be swapped unseen.</summary>
    [Fact]
    public void AC1_A1_a_district_over_X_minus20_to_minus19_and_Z_10_covers_X_minus410_to_minus370_and_Z_190_to_210()
        => AreaShouldBe(Make("Edge", -19, 10, -20, 10, ZoneType.Commercial), -410, 190, -370, 210);

    // ---- AC-2: LabelPoint ----

    [Fact]
    public void AC2_the_label_point_of_the_district_over_minus2_to_2_is_0_0()
        => LabelShouldBe(Make("Centro", -2, -2, 2, 2, ZoneType.Housing), 0, 0);

    [Fact]
    public void AC2_the_label_point_of_the_one_cell_7_7_is_140_140()
        => LabelShouldBe(Make("One", 7, 7, 7, 7, ZoneType.Housing), 140, 140);

    [Fact]
    public void AC2_the_label_point_of_district_A_3_5_1_4_is_40_90()
        => LabelShouldBe(Make("A", 3, 5, 1, 4, ZoneType.Housing), 40, 90);

    // ---- AC-3: TintColour ----

    [Fact]
    public void AC3_a_district_allowing_Housing_is_F2C14E()
        => ColourShouldBe(Make("H", 0, 0, 0, 0, ZoneType.Housing), "#F2C14E");

    [Fact]
    public void AC3_a_district_allowing_Commercial_is_5B8DEF()
        => ColourShouldBe(Make("C", 0, 0, 0, 0, ZoneType.Commercial), "#5B8DEF");

    [Fact]
    public void AC3_a_district_allowing_Industry_is_A47CC9()
        => ColourShouldBe(Make("I", 0, 0, 0, 0, ZoneType.Industry), "#A47CC9");

    [Fact]
    public void AC3_a_district_allowing_Housing_and_Commercial_is_E68FAC()
        => ColourShouldBe(Make("HC", 0, 0, 0, 0, ZoneType.Housing, ZoneType.Commercial), "#E68FAC");

    /// <summary>B3 "Two or more types (mixed)": every other mix is pink too.</summary>
    [Theory]
    [InlineData(new[] { ZoneType.Commercial, ZoneType.Industry })]
    [InlineData(new[] { ZoneType.Housing, ZoneType.Industry })]
    [InlineData(new[] { ZoneType.Housing, ZoneType.Commercial, ZoneType.Industry })]
    public void AC3_B3_every_district_allowing_two_or_more_types_is_E68FAC(ZoneType[] zones)
        => ColourShouldBe(Make("Mixed", 0, 0, 0, 0, zones), "#E68FAC");

    /// <summary>B3 "Housing only": a type repeated in the call counts once (spec 033 A3), so the district is not mixed.</summary>
    [Fact]
    public void AC3_B3_a_district_given_Housing_twice_allows_Housing_only_and_is_F2C14E()
        => ColourShouldBe(Make("Twice", 0, 0, 0, 0, ZoneType.Housing, ZoneType.Housing), "#F2C14E");

    [Fact]
    public void AC3_after_set_zones_to_Industry_alone_a_mixed_district_is_A47CC9()
    {
        var city = City.Make();
        Assert.True(city.Administration.CreateDistrict("Centro", -2, -2, 2, 2, ZoneType.Housing, ZoneType.Commercial));
        var district = Districts.Named(city, "Centro");
        ColourShouldBe(district, "#E68FAC");

        Assert.True(city.Administration.SetZones("Centro", ZoneType.Industry));

        ColourShouldBe(district, "#A47CC9");
    }

    /// <summary>AC-3's set_zones run as a script, as a player's code would change the colour.</summary>
    [Fact]
    public void AC3_after_a_script_set_zones_to_Industry_alone_a_Housing_district_is_A47CC9()
    {
        var city = City.Make();
        Districts.Run(
                city,
                "034 AC-3",
                "print(Administration.create_district(\"Centro\", -2, -2, 2, 2, ZoneType.HOUSING))",
                "print(Administration.set_zones(\"Centro\", ZoneType.INDUSTRY))")
            .ShouldSucceedPrinting("true", "true");

        ColourShouldBe(Districts.Named(city, "Centro"), "#A47CC9");
    }

    // ---- Contract constants ----

    /// <summary>
    /// The Contract's constants (B1, B2, B4). They are fixed by the contract itself, so this test passes as soon as the
    /// stub compiles; it guards against the values drifting from the spec.
    /// </summary>
    [Fact]
    public void Contract_the_heights_opacities_and_border_width_are_as_the_spec_gives_them()
    {
        Assert.Equal(0.01, DistrictLayout.TintHeight);
        Assert.Equal(0.011, DistrictLayout.BorderHeight);
        Assert.Equal(12, DistrictLayout.LabelHeight);
        Assert.Equal(0.2, DistrictLayout.TintOpacity);
        Assert.Equal(0.7, DistrictLayout.BorderOpacity);
        Assert.Equal(0.6, DistrictLayout.BorderWidth);
    }
}
