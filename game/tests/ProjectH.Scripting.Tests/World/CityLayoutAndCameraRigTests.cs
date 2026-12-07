using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 027 (the city stage and camera): the [Unit] criteria AC-1 to AC-7, on the public contract
/// <see cref="CityLayout"/> and <see cref="CameraRig"/>. The [Scriptable] criteria are in Game/CityStageAndCameraTests.cs.
///
/// As the spec says: positions are compared within 0.01 m and angles within 0.01° unless said otherwise (AC-2's start
/// position: within 1e-9). "From the start" is a <c>new CameraRig(410)</c>.
///
/// Changed by spec 053 (Streets: 20 m cells): the cell is 20 m (was 14), the grid's half extent 410 (was 287), the
/// camera's start distance 170 (was 120) and its largest distance 700 (was 500). Every number below that follows from
/// those was recomputed; the rules of spec 027 are unchanged. Spec 053's own AC-1 and AC-2 are in World/StreetsTests.cs.
/// Tests named AC&lt;n&gt;_C&lt;k&gt;_… check a sentence of rule C&lt;k&gt; (or W&lt;k&gt;) with numbers the criterion does not use.
/// </summary>
public class CityLayoutAndCameraRigTests
{
    private const double Metres = 0.01;
    private const double Degrees = 0.01;
    private const double Stage = 410;

    private static CameraRig Start() => new(Stage);

    /// <summary>A new rig turned to Yaw 0 (Rotate(-45) from the start).</summary>
    private static CameraRig AtYaw0()
    {
        var rig = Start();
        rig.Rotate(-45);
        return rig;
    }

    private static double Sin(double degrees) => Math.Sin(degrees * Math.PI / 180);

    private static double Cos(double degrees) => Math.Cos(degrees * Math.PI / 180);

    private static void Near(double expected, double actual, double tolerance, string what)
        => Assert.True(Math.Abs(expected - actual) <= tolerance, $"{what}: expected {expected:R}, got {actual:R} (within {tolerance:R}).");

    private static void FocusAt(CameraRig rig, double x, double z, string when)
    {
        Near(x, rig.FocusX, Metres, $"FocusX {when}");
        Near(z, rig.FocusZ, Metres, $"FocusZ {when}");
    }

    private static (double X, double Z, double Yaw, double Pitch, double Distance) StateOf(CameraRig rig)
        => (rig.FocusX, rig.FocusZ, rig.Yaw, rig.Pitch, rig.Distance);

    private static void Unchanged(CameraRig rig, (double X, double Z, double Yaw, double Pitch, double Distance) before, string when)
    {
        Near(before.X, rig.FocusX, Metres, $"FocusX after {when}");
        Near(before.Z, rig.FocusZ, Metres, $"FocusZ after {when}");
        Near(before.Yaw, rig.Yaw, Degrees, $"Yaw after {when}");
        Near(before.Pitch, rig.Pitch, Degrees, $"Pitch after {when}");
        Near(before.Distance, rig.Distance, Metres, $"Distance after {when}");
    }

    private static double Moved(CameraRig rig, (double X, double Z, double Yaw, double Pitch, double Distance) before)
        => Math.Sqrt(Math.Pow(rig.FocusX - before.X, 2) + Math.Pow(rig.FocusZ - before.Z, 2));

    // ---- AC-1 Layout ----

    [Fact]
    public void AC1_CellSize_is_20_and_is_the_step_from_one_cell_centre_to_the_next()
    {
        Assert.Equal(20, CityLayout.CellSize);
        Near(CityLayout.CellSize, CityLayout.CellCentre(new GridCell(1, 0)).X, Metres, "CellCentre(1, 0).X");
    }

    [Fact]
    public void AC1_cell_centres_are_the_cell_times_20()
    {
        var centre = CityLayout.CellCentre(new GridCell(0, 0));
        Near(0, centre.X, Metres, "CellCentre(0, 0).X");
        Near(0, centre.Z, Metres, "CellCentre(0, 0).Z");

        var other = CityLayout.CellCentre(new GridCell(3, -2));
        Near(60, other.X, Metres, "CellCentre(3, -2).X");
        Near(-40, other.Z, Metres, "CellCentre(3, -2).Z");
    }

    [Fact]
    public void AC1_half_extent_of_41_is_410_and_of_1_is_10()
    {
        Near(410, CityLayout.HalfExtent(41), Metres, "HalfExtent(41)");
        Near(10, CityLayout.HalfExtent(1), Metres, "HalfExtent(1)");
    }

    [Fact]
    public void AC1_W1_every_cell_of_the_default_grid_has_its_centre_at_the_cell_times_20_inside_the_half_extent()
    {
        var half = CityLayout.HalfExtent(CityGrid.DefaultSize);
        foreach (var cell in CityGrid.FillOrder(CityGrid.DefaultSize))
        {
            var centre = CityLayout.CellCentre(cell);
            Near(cell.X * 20.0, centre.X, Metres, $"CellCentre({cell.X}, {cell.Z}).X");
            Near(cell.Z * 20.0, centre.Z, Metres, $"CellCentre({cell.X}, {cell.Z}).Z");
            Assert.InRange(centre.X, -half, half);
            Assert.InRange(centre.Z, -half, half);
        }
    }

    // ---- AC-2 Start ----

    [Fact]
    public void AC2_a_new_rig_starts_at_focus_0_0_yaw_45_pitch_50_distance_170()
    {
        var rig = Start();

        Near(410, rig.HalfExtent, Metres, "HalfExtent");
        FocusAt(rig, 0, 0, "at the start");
        Near(45, rig.Yaw, Degrees, "Yaw");
        Near(50, rig.Pitch, Degrees, "Pitch");
        Near(170, rig.Distance, Metres, "Distance");
    }

    [Fact]
    public void AC2_the_start_camera_position_is_the_C1_formula_within_1e_9()
    {
        var position = Start().CameraPosition;

        Near(170 * Cos(50) * Sin(45), position.X, 1e-9, "CameraPosition.X");
        Near(170 * Sin(50), position.Y, 1e-9, "CameraPosition.Y");
        Near(170 * Cos(50) * Cos(45), position.Z, 1e-9, "CameraPosition.Z");
    }

    [Fact]
    public void AC2_the_constants_are_those_of_the_spec()
    {
        Assert.Equal(45, CameraRig.StartYaw);
        Assert.Equal(50, CameraRig.StartPitch);
        Assert.Equal(170, CameraRig.StartDistance);
        Assert.Equal(20, CameraRig.MinPitch);
        Assert.Equal(80, CameraRig.MaxPitch);
        Assert.Equal(25, CameraRig.MinDistance);
        Assert.Equal(700, CameraRig.MaxDistance);
        Assert.Equal(0.85, CameraRig.ZoomStep);
        Assert.Equal(0.75, CameraRig.PanSpeedPerDistance);
        Assert.Equal(90, CameraRig.RotateSpeed);
        Assert.Equal(0.25, CameraRig.DragDegreesPerPixel);
        Assert.Equal(CameraRig.StartDistance, Start().Distance);
    }

    [Fact]
    public void AC2_C1_at_yaw_0_the_camera_is_south_of_the_focus_on_plus_Z()
    {
        var rig = AtYaw0();
        rig.PanWorld(10, 20);

        var position = rig.CameraPosition;

        Near(10, position.X, Metres, "CameraPosition.X at Yaw 0, focus (10, 20)");
        Near(170 * Sin(50), position.Y, Metres, "CameraPosition.Y at Yaw 0");
        Near(20 + 170 * Cos(50), position.Z, Metres, "CameraPosition.Z at Yaw 0, focus (10, 20)");
    }

    [Fact]
    public void AC2_C1_the_camera_position_follows_the_formula_after_turning_tilting_zooming_and_panning()
    {
        var rig = Start();
        rig.Rotate(100);
        rig.Tilt(15);
        rig.Zoom(-2, 0, 0);
        rig.PanWorld(-30, 12);

        var position = rig.CameraPosition;
        var (x, z, yaw, pitch, distance) = StateOf(rig);

        Near(x + distance * Cos(pitch) * Sin(yaw), position.X, Metres, "CameraPosition.X");
        Near(distance * Sin(pitch), position.Y, Metres, "CameraPosition.Y");
        Near(z + distance * Cos(pitch) * Cos(yaw), position.Z, Metres, "CameraPosition.Z");
    }

    // ---- AC-3 Keys pan ----

    [Fact]
    public void AC3_at_yaw_0_forward_for_half_a_second_moves_the_focus_to_0_minus_63_75()
    {
        var rig = AtYaw0();

        rig.MoveByKeys(0, 1, 0.5);

        FocusAt(rig, 0, -63.75, "after MoveByKeys(0, 1, 0.5) at Yaw 0");
    }

    [Fact]
    public void AC3_at_yaw_0_then_right_for_half_a_second_moves_the_focus_to_63_75_minus_63_75()
    {
        var rig = AtYaw0();
        rig.MoveByKeys(0, 1, 0.5);

        rig.MoveByKeys(1, 0, 0.5);

        FocusAt(rig, 63.75, -63.75, "after MoveByKeys(0, 1, 0.5) then MoveByKeys(1, 0, 0.5) at Yaw 0");
    }

    [Fact]
    public void AC3_a_diagonal_is_not_faster_127_5_metres_in_total()
    {
        var rig = AtYaw0();

        rig.MoveByKeys(1, 1, 1);

        FocusAt(rig, 127.5 / Math.Sqrt(2), -127.5 / Math.Sqrt(2), "after MoveByKeys(1, 1, 1) at Yaw 0");
    }

    [Fact]
    public void AC3_at_yaw_45_forward_moves_127_5_metres_along_minus_sin_minus_cos()
    {
        var rig = Start();

        rig.MoveByKeys(0, 1, 1);

        FocusAt(rig, -127.5 * Sin(45), -127.5 * Cos(45), "after MoveByKeys(0, 1, 1) at Yaw 45");
    }

    [Fact]
    public void AC3_zoomed_in_to_144_5_forward_for_a_second_moves_108_375_metres()
    {
        var rig = Start();
        rig.Zoom(1, 0, 0);
        Near(144.5, rig.Distance, Metres, "Setup: Distance after Zoom(1, 0, 0)");
        var before = StateOf(rig);

        rig.MoveByKeys(0, 1, 1);

        Near(108.375, Moved(rig, before), Metres, "Metres the focus moved after MoveByKeys(0, 1, 1) at Distance 144.5");
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(1, 0, 0)]
    [InlineData(1, 0, -1)]
    public void AC3_no_direction_or_no_time_changes_nothing(double right, double forward, double seconds)
    {
        var rig = Start();
        var before = StateOf(rig);

        rig.MoveByKeys(right, forward, seconds);

        Unchanged(rig, before, $"MoveByKeys({right}, {forward}, {seconds})");
    }

    [Fact]
    public void AC3_C4_right_at_yaw_0_is_plus_X_and_back_and_left_are_the_opposites()
    {
        var rig = AtYaw0();
        rig.MoveByKeys(-1, 0, 0.5);
        FocusAt(rig, -63.75, 0, "after MoveByKeys(-1, 0, 0.5) at Yaw 0");

        rig = AtYaw0();
        rig.MoveByKeys(0, -1, 0.5);
        FocusAt(rig, 0, 63.75, "after MoveByKeys(0, -1, 0.5) at Yaw 0");
    }

    [Fact]
    public void AC3_C4_a_direction_shorter_than_1_is_normalised_to_full_speed()
    {
        var rig = AtYaw0();

        rig.MoveByKeys(0.5, 0, 1);

        FocusAt(rig, 127.5, 0, "after MoveByKeys(0.5, 0, 1) at Yaw 0");
    }

    [Fact]
    public void AC3_C4_moving_by_keys_does_not_turn_tilt_or_zoom()
    {
        var rig = Start();

        rig.MoveByKeys(1, 1, 0.3);

        Near(45, rig.Yaw, Degrees, "Yaw after MoveByKeys");
        Near(50, rig.Pitch, Degrees, "Pitch after MoveByKeys");
        Near(170, rig.Distance, Metres, "Distance after MoveByKeys");
    }

    // ---- AC-4 Zoom ----

    [Fact]
    public void AC4_one_notch_in_gives_144_5_and_keeps_the_focus()
    {
        var rig = Start();

        rig.Zoom(1, 0, 0);

        Near(144.5, rig.Distance, Metres, "Distance after Zoom(1, 0, 0)");
        FocusAt(rig, 0, 0, "after Zoom(1, 0, 0)");
    }

    [Fact]
    public void AC4_one_notch_out_gives_170_over_0_85_and_two_in_give_122_825()
    {
        var outward = Start();
        outward.Zoom(-1, 0, 0);
        Near(170 / 0.85, outward.Distance, Metres, "Distance after Zoom(-1, 0, 0)");

        var inward = Start();
        inward.Zoom(2, 0, 0);
        Near(122.825, inward.Distance, Metres, "Distance after Zoom(2, 0, 0)");
    }

    [Fact]
    public void AC4_zoom_stops_at_25_and_700()
    {
        var inward = Start();
        inward.Zoom(100, 0, 0);
        Near(25, inward.Distance, Metres, "Distance after Zoom(100, 0, 0)");

        var outward = Start();
        outward.Zoom(-100, 0, 0);
        Near(700, outward.Distance, Metres, "Distance after Zoom(-100, 0, 0)");
    }

    [Fact]
    public void AC4_zero_notches_change_nothing()
    {
        var rig = Start();
        var before = StateOf(rig);

        rig.Zoom(0, 50, 50);

        Unchanged(rig, before, "Zoom(0, 50, 50)");
    }

    [Fact]
    public void AC4_C4_zooming_does_not_turn_or_tilt()
    {
        var rig = Start();

        rig.Zoom(3, 40, -20);

        Near(45, rig.Yaw, Degrees, "Yaw after Zoom");
        Near(50, rig.Pitch, Degrees, "Pitch after Zoom");
    }

    // ---- AC-5 Zoom toward a point ----

    [Fact]
    public void AC5_one_notch_in_toward_100_0_moves_the_focus_to_15_0()
    {
        var rig = Start();

        rig.Zoom(1, 100, 0);

        Near(144.5, rig.Distance, Metres, "Distance after Zoom(1, 100, 0)");
        FocusAt(rig, 15, 0, "after Zoom(1, 100, 0)");
    }

    [Fact]
    public void AC5_at_distance_25_zooming_in_toward_a_point_changes_nothing()
    {
        var rig = Start();
        rig.Zoom(100, 0, 0);
        Near(25, rig.Distance, Metres, "Setup: Distance after Zoom(100, 0, 0)");
        var before = StateOf(rig);

        rig.Zoom(1, 100, 0);

        Unchanged(rig, before, "Zoom(1, 100, 0) at Distance 25");
    }

    [Fact]
    public void AC5_C4_at_distance_700_zooming_out_toward_a_point_changes_nothing()
    {
        var rig = Start();
        rig.Zoom(-100, 0, 0);
        var before = StateOf(rig);

        rig.Zoom(-1, 100, 0);

        Unchanged(rig, before, "Zoom(-1, 100, 0) at Distance 700");
    }

    [Fact]
    public void AC5_from_25_one_notch_out_toward_100_0_divides_the_offset_by_0_85()
    {
        var rig = Start();
        rig.Zoom(100, 0, 0);
        var f = rig.FocusX;

        rig.Zoom(-1, 100, 0);

        Near(25 / 0.85, rig.Distance, Metres, "Distance after Zoom(-1, 100, 0) from 25");
        Near(100 + (f - 100) / 0.85, rig.FocusX, Metres, "FocusX after Zoom(-1, 100, 0) from 25");
        Near(0, rig.FocusZ, Metres, "FocusZ after Zoom(-1, 100, 0) from 25");
    }

    [Fact]
    public void AC5_when_the_clamp_cuts_the_step_short_ten_notches_out_give_700()
    {
        var rig = Start();

        rig.Zoom(-10, 0, 0);

        Near(700, rig.Distance, Metres, "Distance after Zoom(-10, 0, 0) from 170");
    }

    [Fact]
    public void AC5_C4_when_the_clamp_cuts_the_step_short_the_focus_moves_by_the_clamped_ratio()
    {
        var outward = Start();
        outward.Zoom(-10, 10, 0);
        Near(700, outward.Distance, Metres, "Distance after Zoom(-10, 10, 0) from 170");
        FocusAt(outward, 10 + (0 - 10) * (700.0 / 170), 0, "after Zoom(-10, 10, 0) from 170 (k = 700 / 170)");

        var inward = Start();
        inward.Zoom(100, 10, 0);
        Near(25, inward.Distance, Metres, "Distance after Zoom(100, 10, 0) from 170");
        FocusAt(inward, 10 + (0 - 10) * (25.0 / 170), 0, "after Zoom(100, 10, 0) from 170 (k = 25 / 170)");
    }

    [Fact]
    public void AC5_C4_zooming_toward_a_point_on_Z_moves_the_focus_on_Z()
    {
        var rig = Start();

        rig.Zoom(1, 0, -100);

        FocusAt(rig, 0, -15, "after Zoom(1, 0, -100)");
    }

    // ---- AC-6 Rotate and tilt ----

    [Theory]
    [InlineData(30, 75)]
    [InlineData(-100, 305)]
    [InlineData(360, 45)]
    [InlineData(720.5, 45.5)]
    public void AC6_rotate_adds_to_yaw_and_wraps(double degrees, double yaw)
    {
        var rig = Start();

        rig.Rotate(degrees);

        Near(yaw, rig.Yaw, Degrees, $"Yaw after Rotate({degrees})");
        FocusAt(rig, 0, 0, $"after Rotate({degrees})");
    }

    [Theory]
    [InlineData(315)]
    [InlineData(-45)]
    [InlineData(-405)]
    [InlineData(675)]
    public void AC6_C3_yaw_is_at_least_0_and_below_360_where_it_wraps_to_0(double degrees)
    {
        var rig = Start();

        rig.Rotate(degrees);

        Assert.True(rig.Yaw >= 0 && rig.Yaw < 360, $"Yaw after Rotate({degrees}) is {rig.Yaw:R}; it must be at least 0 and below 360.");
        Near(0, rig.Yaw, Degrees, $"Yaw after Rotate({degrees})");
    }

    [Theory]
    [InlineData(10, 60)]
    [InlineData(100, 80)]
    [InlineData(-100, 20)]
    public void AC6_tilt_adds_to_pitch_within_20_to_80(double degrees, double pitch)
    {
        var rig = Start();

        rig.Tilt(degrees);

        Near(pitch, rig.Pitch, Degrees, $"Pitch after Tilt({degrees})");
        FocusAt(rig, 0, 0, $"after Tilt({degrees})");
    }

    [Fact]
    public void AC6_C4_rotate_and_tilt_do_not_move_a_focus_away_from_the_centre_or_change_the_distance()
    {
        var rig = Start();
        rig.PanWorld(30, -40);

        rig.Rotate(123);
        rig.Tilt(-7);

        FocusAt(rig, 30, -40, "after Rotate(123) and Tilt(-7)");
        Near(170, rig.Distance, Metres, "Distance after Rotate and Tilt");
        Near(43, rig.Pitch, Degrees, "Pitch after Tilt(-7)");
    }

    // ---- AC-7 Bounds ----

    [Fact]
    public void AC7_pan_world_moves_the_focus_and_the_camera_by_the_same_amount()
    {
        var rig = Start();
        var before = rig.CameraPosition;

        rig.PanWorld(10, -5);

        FocusAt(rig, 10, -5, "after PanWorld(10, -5)");
        var after = rig.CameraPosition;
        Near(before.X + 10, after.X, Metres, "CameraPosition.X after PanWorld(10, -5)");
        Near(before.Y, after.Y, Metres, "CameraPosition.Y after PanWorld(10, -5)");
        Near(before.Z - 5, after.Z, Metres, "CameraPosition.Z after PanWorld(10, -5)");
    }

    [Fact]
    public void AC7_pan_world_stops_at_the_half_extent()
    {
        var rig = Start();

        rig.PanWorld(1000, -1000);

        FocusAt(rig, 410, -410, "after PanWorld(1000, -1000)");
    }

    [Fact]
    public void AC7_a_long_key_pan_leaves_the_focus_inside_the_grid()
    {
        var rig = Start();

        rig.MoveByKeys(0, 1, 100);

        Assert.InRange(rig.FocusX, -410, 410);
        Assert.InRange(rig.FocusZ, -410, 410);
    }

    [Fact]
    public void AC7_zooming_toward_a_far_point_leaves_FocusX_at_410()
    {
        var rig = Start();

        rig.Zoom(1, 10000, 0);

        Near(410, rig.FocusX, Metres, "FocusX after Zoom(1, 10000, 0)");
    }

    [Fact]
    public void AC7_C3_the_focus_limit_is_the_half_extent_given_to_the_rig()
    {
        var rig = new CameraRig(7);

        rig.PanWorld(-50, 50);

        Near(7, rig.HalfExtent, Metres, "HalfExtent of new CameraRig(7)");
        FocusAt(rig, -7, 7, "after PanWorld(-50, 50) on new CameraRig(7)");
    }
}
