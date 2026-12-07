namespace ProjectH.Scripting.World;

/// <summary>
/// The city camera's state and limits (spec 027 C1 to C4), Godot-free. The camera orbits a focus point on the
/// ground: it sits <see cref="Distance"/> metres away, turned by <see cref="Yaw"/> and looking down by <see cref="Pitch"/>.
/// </summary>
public sealed class CameraRig
{
    public const double StartYaw = 45, StartPitch = 50, StartDistance = 170;
    public const double MinPitch = 20, MaxPitch = 80, MinDistance = 25, MaxDistance = 700;
    public const double ZoomStep = 0.85, PanSpeedPerDistance = 0.75, RotateSpeed = 90, DragDegreesPerPixel = 0.25;

    public CameraRig(double halfExtent)
    {
        HalfExtent = Math.Max(0, halfExtent);
        Yaw = StartYaw;
        Pitch = StartPitch;
        Distance = StartDistance;
    }

    public double HalfExtent { get; }

    public double FocusX { get; private set; }

    public double FocusZ { get; private set; }

    /// <summary>Degrees, [0, 360).</summary>
    public double Yaw { get; private set; }

    /// <summary>Degrees, [MinPitch, MaxPitch].</summary>
    public double Pitch { get; private set; }

    /// <summary>Metres, [MinDistance, MaxDistance].</summary>
    public double Distance { get; private set; }

    public (double X, double Y, double Z) CameraPosition
    {
        get
        {
            var yaw = Radians(Yaw);
            var pitch = Radians(Pitch);
            var flat = Distance * Math.Cos(pitch);
            return (FocusX + flat * Math.Sin(yaw), Distance * Math.Sin(pitch), FocusZ + flat * Math.Cos(yaw));
        }
    }

    /// <summary>Pans along the ground relative to the view; speed grows with the distance (C4).</summary>
    public void MoveByKeys(double right, double forward, double seconds)
    {
        if (!(seconds > 0) || (right == 0 && forward == 0) || !double.IsFinite(right) || !double.IsFinite(forward))
            return;

        var yaw = Radians(Yaw);
        var (sin, cos) = (Math.Sin(yaw), Math.Cos(yaw));
        // right·(cos, −sin) + forward·(−sin, −cos)
        var dx = right * cos - forward * sin;
        var dz = -right * sin - forward * cos;
        var length = Math.Sqrt(dx * dx + dz * dz);
        if (length == 0) return;

        var metres = PanSpeedPerDistance * Distance * seconds;
        PanWorld(dx / length * metres, dz / length * metres);
    }

    public void PanWorld(double dx, double dz)
    {
        if (!double.IsFinite(dx) || !double.IsFinite(dz)) return;
        FocusX += dx;
        FocusZ += dz;
        ClampFocus();
    }

    /// <summary>Positive notches zoom in, keeping the ground point (towardX, towardZ) in place on screen (C4).</summary>
    public void Zoom(int notches, double towardX, double towardZ)
    {
        if (notches == 0 || !double.IsFinite(towardX) || !double.IsFinite(towardZ)) return;

        var target = Math.Clamp(Distance * Math.Pow(ZoomStep, notches), MinDistance, MaxDistance);
        if (target == Distance) return;

        var k = target / Distance;
        Distance = target;
        FocusX = towardX + (FocusX - towardX) * k;
        FocusZ = towardZ + (FocusZ - towardZ) * k;
        ClampFocus();
    }

    public void Rotate(double degrees)
    {
        if (!double.IsFinite(degrees)) return;
        var yaw = (Yaw + degrees) % 360;
        if (yaw < 0) yaw += 360;
        Yaw = yaw >= 360 ? 0 : yaw;
    }

    public void Tilt(double degrees)
    {
        if (!double.IsFinite(degrees)) return;
        Pitch = Math.Clamp(Pitch + degrees, MinPitch, MaxPitch);
    }

    private void ClampFocus()
    {
        FocusX = Math.Clamp(FocusX, -HalfExtent, HalfExtent);
        FocusZ = Math.Clamp(FocusZ, -HalfExtent, HalfExtent);
    }

    private static double Radians(double degrees) => degrees * Math.PI / 180;
}
