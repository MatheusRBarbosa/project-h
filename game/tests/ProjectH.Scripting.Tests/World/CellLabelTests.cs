using System.Globalization;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 038 (the grid cell and the nearest grid corner under the mouse): the Scripting criteria AC-1 to AC-3 and AC-10 to
/// AC-12, on the public contract <see cref="CityLayout.CellAt"/>, <see cref="CityLayout.CellText"/>,
/// <see cref="CityLayout.CornerAt"/>, <see cref="CityLayout.CornerText"/> and <see cref="CityLayout.LabelText"/>.
/// The City-stage criteria AC-4 to AC-9 are in Game/CellLabelGameTests.cs.
///
/// As the spec says (with the 20 m cells of spec 053): cell X = floor((x + 10) / 20), corner CX = floor((x + 20) / 20),
/// the same on Z; a point is on the grid for x and z from −410 (included) to 410 (excluded); every other point, however
/// far, an infinity or a NaN, gives null from both functions (A2, amended after RED). Tests named AC&lt;n&gt;_A&lt;k&gt;_…
/// check a sentence of rule A&lt;k&gt; with points the criterion does not use.
///
/// "A line break" in LabelText (A4: "joined by one line break") is read as the single character '\n'.
/// "The current culture set to sv-SE / ar-SA" sets <see cref="CultureInfo.CurrentCulture"/> and
/// <see cref="CultureInfo.CurrentUICulture"/> for the call and restores them afterwards.
/// </summary>
public class CellLabelTests
{
    // --- AC-1: CellAt ------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(9.9, -9.9, 0, 0)]
    [InlineData(-10, 0, 0, 0)]
    [InlineData(10, 0, 1, 0)]
    [InlineData(-10.01, 0, -1, 0)]
    [InlineData(60, -40, 3, -2)]
    public void AC1_CellAt_gives_the_cell_holding_the_point(double x, double z, int cellX, int cellZ)
        => Assert.Equal(new GridCell(cellX, cellZ), CityLayout.CellAt(x, z));

    /// <summary>A2: "a point exactly on a cell border belongs to the cell on its + side", on Z as well as X.</summary>
    [Theory]
    [InlineData(0, -10, 0, 0)]
    [InlineData(0, 10, 0, 1)]
    [InlineData(-30, -30, -1, -1)]
    [InlineData(29.99, 30, 1, 2)]
    public void AC1_A2_a_point_on_a_border_belongs_to_the_cell_on_its_plus_side_on_both_axes(double x, double z, int cellX, int cellZ)
        => Assert.Equal(new GridCell(cellX, cellZ), CityLayout.CellAt(x, z));

    // --- AC-2: CellAt at the edges -----------------------------------------------------------------

    [Theory]
    [InlineData(400, -400, 20, -20)]
    [InlineData(409.9, 0, 20, 0)]
    [InlineData(-410, 0, -20, 0)]
    public void AC2_CellAt_at_the_edges_of_the_grid(double x, double z, int cellX, int cellZ)
        => Assert.Equal(new GridCell(cellX, cellZ), CityLayout.CellAt(x, z));

    [Theory]
    [InlineData(410, 0)]
    [InlineData(-410.01, 0)]
    [InlineData(0, 430)]
    public void AC2_CellAt_gives_null_off_the_grid(double x, double z)
        => Assert.Null(CityLayout.CellAt(x, z));

    /// <summary>A2: "x and z from −410 (included) to 410 (excluded)", on Z.</summary>
    [Theory]
    [InlineData(0, -410, 0, -20)]
    [InlineData(-410, -410, -20, -20)]
    [InlineData(409.99, 409.99, 20, 20)]
    public void AC2_A2_the_grid_includes_minus_410_and_reaches_just_below_410_on_Z_as_on_X(double x, double z, int cellX, int cellZ)
        => Assert.Equal(new GridCell(cellX, cellZ), CityLayout.CellAt(x, z));

    [Theory]
    [InlineData(0, 410)]
    [InlineData(0, -410.01)]
    [InlineData(410, 410)]
    public void AC2_A2_CellAt_gives_null_at_410_and_below_minus_410_on_Z(double x, double z)
        => Assert.Null(CityLayout.CellAt(x, z));

    /// <summary>A2: "Every other point is off the grid, however far out (1e12, an infinity), and so is a point with a NaN coordinate."</summary>
    [Theory]
    [MemberData(nameof(FarAndNaNPoints))]
    public void AC2_A2_CellAt_gives_null_far_out_at_infinities_and_for_NaN(double x, double z)
        => Assert.Null(CityLayout.CellAt(x, z));

    // --- AC-3: CellText ----------------------------------------------------------------------------

    [Theory]
    [InlineData(12, -3, "x 12, z -3")]
    [InlineData(0, 0, "x 0, z 0")]
    [InlineData(-20, 20, "x -20, z 20")]
    public void AC3_CellText_writes_the_cell_as_the_code_does(int x, int z, string expected)
        => Assert.Equal(expected, CityLayout.CellText(new GridCell(x, z)));

    [Theory]
    [InlineData("sv-SE", 12, -3, "x 12, z -3")]
    [InlineData("sv-SE", 0, 0, "x 0, z 0")]
    [InlineData("sv-SE", -20, 20, "x -20, z 20")]
    [InlineData("ar-SA", 12, -3, "x 12, z -3")]
    [InlineData("ar-SA", 0, 0, "x 0, z 0")]
    [InlineData("ar-SA", -20, 20, "x -20, z 20")]
    public void AC3_CellText_is_the_same_whatever_the_current_culture(string culture, int x, int z, string expected)
        => Assert.Equal(expected, InCulture(culture, () => CityLayout.CellText(new GridCell(x, z))));

    // --- AC-10: CornerAt ---------------------------------------------------------------------------

    [Theory]
    [InlineData(-9, -9, 0, 0)]
    [InlineData(-11, -11, 0, 0)]
    [InlineData(9.9, -10.1, 1, 0)]
    [InlineData(28, 0, 2, 1)]
    public void AC10_CornerAt_gives_the_nearest_grid_corner(double x, double z, int cornerX, int cornerZ)
        => Assert.Equal(new GridCorner(cornerX, cornerZ), CityLayout.CornerAt(x, z));

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(60, -40, 4, -1)]
    public void AC10_a_point_halfway_between_corners_goes_to_the_plus_side(double x, double z, int cornerX, int cornerZ)
        => Assert.Equal(new GridCorner(cornerX, cornerZ), CityLayout.CornerAt(x, z));

    /// <summary>
    /// A2b: "the nearest corner point 20 × CX − 10" on each axis: for points spread over the whole grid, the corner given is
    /// on the grid's corners (−20 to 21) and no corner point is nearer on either axis (a tie goes to the + side).
    /// </summary>
    [Fact]
    public void AC10_A2b_no_corner_point_is_nearer_than_the_one_given_on_either_axis()
    {
        var problems = new List<string>();
        for (var x = -409.75; x < 410; x += 7.5)
        {
            foreach (var z in new[] { -409.75, -123.4, 0.3, 255.55, 409.5 })
            {
                var corner = CityLayout.CornerAt(x, z);
                if (corner is not { } c)
                {
                    problems.Add($"({x}, {z}): null, but the point is on the grid.");
                    continue;
                }

                if (c.X < -20 || c.X > 21 || c.Z < -20 || c.Z > 21)
                {
                    problems.Add($"({x}, {z}): corner ({c.X}, {c.Z}) is not one of the grid's corners (-20 to 21).");
                }

                CheckAxis("x", x, c.X, problems, z);
                CheckAxis("z", z, c.Z, problems, x);
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems.Take(20)));

        static void CheckAxis(string axis, double value, int index, List<string> problems, double other)
        {
            var given = Math.Abs(20.0 * index - 10 - value);
            var below = Math.Abs(20.0 * (index - 1) - 10 - value);
            var above = Math.Abs(20.0 * (index + 1) - 10 - value);
            if (below < given || above < given)
            {
                problems.Add($"{axis} = {value} (other axis {other}): corner {index} lies {given} away, a neighbour is nearer.");
            }
        }
    }

    // --- AC-11: CornerAt at the edges --------------------------------------------------------------

    [Theory]
    [InlineData(-410, -410, -20, -20)]
    [InlineData(409.9, 0, 21, 1)]
    public void AC11_CornerAt_at_the_edges_of_the_grid(double x, double z, int cornerX, int cornerZ)
        => Assert.Equal(new GridCorner(cornerX, cornerZ), CityLayout.CornerAt(x, z));

    [Theory]
    [InlineData(410, 0)]
    [InlineData(-410.01, 0)]
    [InlineData(0, 430)]
    public void AC11_CornerAt_gives_null_off_the_grid(double x, double z)
        => Assert.Null(CityLayout.CornerAt(x, z));

    [Theory]
    [MemberData(nameof(FarAndNaNPoints))]
    public void AC11_A2_CornerAt_gives_null_far_out_at_infinities_and_for_NaN(double x, double z)
        => Assert.Null(CityLayout.CornerAt(x, z));

    /// <summary>AC-11: "exactly where CellAt gives nothing", over points on both sides of every edge of the grid.</summary>
    [Fact]
    public void AC11_CornerAt_gives_null_exactly_where_CellAt_does()
    {
        double[] values = [-1e12, -430, -410.01, -410.0000001, -410, -409.99, -400, -390, 0, 390, 400, 409.99, 409.9999999, 410, 410.01, 430, 1e12];
        var problems = new List<string>();
        foreach (var x in values)
        {
            foreach (var z in values)
            {
                var cell = CityLayout.CellAt(x, z);
                var corner = CityLayout.CornerAt(x, z);
                if (cell.HasValue != corner.HasValue)
                {
                    problems.Add($"({x}, {z}): CellAt gives {Show(cell)}, CornerAt gives {Show(corner)}.");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems.Take(20)));
    }

    /// <summary>A2b: "While the label shows (the point is on the grid), CX and CZ are always from −20 to 21."</summary>
    [Theory]
    [InlineData(-410, 0, -20)]
    [InlineData(-400.01, 0, -20)]
    [InlineData(-400, 0, -19)]
    [InlineData(399.99, 0, 20)]
    [InlineData(400, 0, 21)]
    [InlineData(409.9999, 0, 21)]
    public void AC11_A2b_on_the_grid_the_corner_is_always_from_minus_20_to_21(double x, double z, int cornerX)
        => Assert.Equal(new GridCorner(cornerX, 1), CityLayout.CornerAt(x, z));

    // --- AC-12: CornerText and LabelText -----------------------------------------------------------

    [Theory]
    [InlineData(13, -3, "x 13, z -3")]
    [InlineData(21, -20, "x 21, z -20")]
    public void AC12_CornerText_writes_the_corner_as_the_code_does(int x, int z, string expected)
        => Assert.Equal(expected, CityLayout.CornerText(new GridCorner(x, z)));

    [Fact]
    public void AC12_LabelText_is_the_cell_line_a_line_break_and_the_corner_line()
        => Assert.Equal(
            "cell   x 12, z -3\ncorner x 13, z -3",
            CityLayout.LabelText(new GridCell(12, -3), new GridCorner(13, -3)));

    /// <summary>A4: the coordinates of the two lines line up, whatever the numbers, and neither line ends in a space.</summary>
    [Fact]
    public void AC12_A4_LabelText_for_cell_minus_20_minus_20_and_corner_minus_20_minus_20()
        => Assert.Equal(
            "cell   x -20, z -20\ncorner x -20, z -20",
            CityLayout.LabelText(new GridCell(-20, -20), new GridCorner(-20, -20)));

    [Theory]
    [InlineData("sv-SE")]
    [InlineData("ar-SA")]
    public void AC12_CornerText_and_LabelText_are_the_same_whatever_the_current_culture(string culture)
    {
        Assert.Equal("x 13, z -3", InCulture(culture, () => CityLayout.CornerText(new GridCorner(13, -3))));
        Assert.Equal("x 21, z -20", InCulture(culture, () => CityLayout.CornerText(new GridCorner(21, -20))));
        Assert.Equal(
            "cell   x 12, z -3\ncorner x 13, z -3",
            InCulture(culture, () => CityLayout.LabelText(new GridCell(12, -3), new GridCorner(13, -3))));
    }

    /// <summary>
    /// The culture tests above only mean something if these cultures really write numbers differently: sv-SE's own minus
    /// sign is U+2212, not the ASCII hyphen-minus (AC-3). This holds before the implementation: it checks the test machine.
    /// </summary>
    [Fact]
    public void AC3_setup_sv_SE_writes_minus_three_with_a_sign_that_is_not_the_ASCII_hyphen_minus()
        => Assert.NotEqual("-3", (-3).ToString(CultureInfo.GetCultureInfo("sv-SE")));

    // --- Helpers ------------------------------------------------------------------------------------

    public static TheoryData<double, double> FarAndNaNPoints => new()
    {
        { 1e12, 0 },
        { -1e12, 0 },
        { 0, 1e12 },
        { 0, -1e12 },
        { double.PositiveInfinity, 0 },
        { double.NegativeInfinity, 0 },
        { 0, double.PositiveInfinity },
        { 0, double.NegativeInfinity },
        { double.NaN, 0 },
        { 0, double.NaN },
        { double.NaN, double.NaN },
        { double.MaxValue, double.MinValue },
    };

    private static string Show<T>(T? value) where T : struct => value.HasValue ? value.Value.ToString()! : "null";

    private static T InCulture<T>(string name, Func<T> call)
    {
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
            return call();
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
        }
    }
}
