using System.Collections.Generic;
using Godot;
using ProjectH.Entities;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;
using ProjectH.UI;

namespace ProjectH.Stages;

/// <summary>
/// The 3D city stage, the main scene (spec 027): the city's buildings on the ground, a city-builder camera, and over
/// them the clock bar and the code editor window, wired as on the sandbox (spec 011 and later). The rules live in
/// Scripting: <see cref="CityGrid"/> says where each building stands, <see cref="CityLayout"/> where a cell is in the
/// world, and <see cref="CameraRig"/> where the camera is. This script only turns input into rig calls and shows state.
/// </summary>
public partial class CityStage : Node3D
{
    private static readonly StringName ToggleAction = "toggle_code_editor";
    private static readonly StringName Forward = "camera_forward";
    private static readonly StringName Back = "camera_back";
    private static readonly StringName Left = "camera_left";
    private static readonly StringName Right = "camera_right";
    private static readonly StringName RotateLeft = "camera_rotate_left";
    private static readonly StringName RotateRight = "camera_rotate_right";

    // Spec 014 R3: the window is never smaller than the UI's layout.
    private static readonly Vector2I MinimumWindowSize = new(1152, 648);

    // W2: the model of each building type.
    private static readonly Dictionary<BuildingType, string> ModelPaths = new()
    {
        [BuildingType.Housing] = "res://assets/models/buildings/building_house_small.glb",
        [BuildingType.Commercial] = "res://assets/models/buildings/building_shop_small.glb",
        [BuildingType.Industry] = "res://assets/models/buildings/building_workshop_small.glb",
        [BuildingType.Health] = "res://assets/models/buildings/building_hospital_small.glb",
    };

    // Spec 016: the one simulation of the stage, seeded at launch.
    private readonly CitySimulation _simulation = new(new SeededRandom(unchecked((int)GD.Randi())));
    private readonly CityGrid _grid = new();
    private readonly CameraRig _rig = new(CityLayout.HalfExtent(CityGrid.DefaultSize));
    private readonly Dictionary<PlacedBuilding, Node3D> _buildingNodes = new();
    private readonly Dictionary<BuildingType, PackedScene> _models = new();

    // Spec 053 E1: one node per street segment and per crossing; a piece that stays keeps its node (E2).
    private const float StreetTop = 0.02f;
    private readonly Dictionary<StreetSegment, MeshInstance3D> _stripNodes = new();
    private readonly Dictionary<GridCorner, MeshInstance3D> _squareNodes = new();
    private PlaneMesh _stripAlongX = null!;
    private PlaneMesh _stripAlongZ = null!;
    private PlaneMesh _square = null!;

    private CityNode _city = null!;
    private Node3D _buildings = null!;
    private Node3D _streets = null!;
    private Camera3D _camera = null!;
    private EditorWindow _window = null!;
    private ClockBar _clockBar = null!;
    private Vector2I _windowMinSizeBefore;

    // The mouse button of the drag in progress (K5, K6), or None.
    private MouseButton _drag = MouseButton.None;

    public override void _EnterTree()
    {
        var window = GetWindow();
        _windowMinSizeBefore = window.MinSize;
        window.MinSize = MinimumWindowSize;
    }

    public override void _ExitTree() => GetWindow().MinSize = _windowMinSizeBefore;

    public override void _Ready()
    {
        // Spec 029 R4: only the copy the game launches with, the main scene, sets the window's opening size.
        if (GetTree().CurrentScene == this)
        {
            LaunchWindow.Open(GetWindow());
        }

        _city = GetNode<CityNode>("%City");
        _buildings = GetNode<Node3D>("%Buildings");
        _streets = GetNode<Node3D>("%Streets");
        MakeStreetMeshes();
        _camera = GetNode<Camera3D>("%Camera");
        _window = GetNode<EditorWindow>("%CodeEditorWindow");
        _clockBar = GetNode<ClockBar>("%ClockBar");

        foreach (var (type, path) in ModelPaths)
        {
            _models[type] = GD.Load<PackedScene>(path);
        }

        _window.Editor.UseCity(_city.State);
        // Spec 031 B6: the clock's time goes to the editor's runner, and every month that begins runs the month step
        // (spec 016), then tells the runner. The buildings follow before each returns (W3).
        _clockBar.Ticked += clockSeconds =>
        {
            _window.Editor.Advance(clockSeconds);
            UpdateBuildings();
        };
        _clockBar.MonthBegan += _ =>
        {
            _simulation.Step(_city.State);
            _window.Editor.MonthBegan();
            UpdateBuildings();
        };
        // The console shows what the program printed once per clock step, however many months it crossed.
        _clockBar.Advanced += _window.Editor.ShowConsole;

        UpdateBuildings();
        PlaceCamera();
    }

    /// <summary>
    /// Every frame: the buildings follow counts changed from elsewhere (W3), and the held camera keys move the camera
    /// by real time (K1, C5). The keys are read here, frame by frame, so they stop while the player types (K2).
    /// </summary>
    public override void _Process(double delta)
    {
        UpdateBuildings();

        if (CameraKeysAllowed())
        {
            var right = Input.GetActionStrength(Right) - Input.GetActionStrength(Left);
            var forward = Input.GetActionStrength(Forward) - Input.GetActionStrength(Back);
            var turn = Input.GetActionStrength(RotateRight) - Input.GetActionStrength(RotateLeft);
            _rig.MoveByKeys(right, forward, delta);
            if (turn != 0 && delta > 0)
            {
                _rig.Rotate(turn * CameraRig.RotateSpeed * delta);
            }
        }

        PlaceCamera();
    }

    /// <summary>
    /// Ctrl+Tab, matched exactly and never as a held key's repeat, wherever the focus is (spec 011 K2), and the
    /// motions and releases of a camera drag, which carry on over the UI (K5, K6).
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed(ToggleAction, allowEcho: false, exactMatch: true))
        {
            GetViewport().SetInputAsHandled();
            if (!MenuOrDialogOpen())
            {
                _window.Toggle();
            }

            return;
        }

        if (_drag == MouseButton.None)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseButton { Pressed: false } release when release.ButtonIndex == _drag:
                _drag = MouseButton.None;
                break;
            case InputEventMouseMotion motion when _drag == MouseButton.Right:
                PanByMotion(motion.Position - motion.Relative, motion.Position);
                break;
            case InputEventMouseMotion motion when _drag == MouseButton.Middle:
                _rig.Rotate(motion.Relative.X * CameraRig.DragDegreesPerPixel);
                _rig.Tilt(motion.Relative.Y * CameraRig.DragDegreesPerPixel);
                PlaceCamera();
                break;
        }
    }

    /// <summary>
    /// Mouse buttons on the city: what no UI part took. A click releases the editor's focus (K3), the wheel zooms
    /// toward the ground under the mouse (K4), and a right or middle press starts a drag (K5, K6).
    /// </summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        // Controls let wheel steps they do not use pass on, so "over the city" is judged here, from the UI parts' rects.
        if (@event is not InputEventMouseButton { Pressed: true } press || !OverCity(press.Position))
        {
            return;
        }

        switch (press.ButtonIndex)
        {
            case MouseButton.WheelUp:
            case MouseButton.WheelDown:
                var toward = GroundUnder(press.Position) ?? new Vector3((float)_rig.FocusX, 0, (float)_rig.FocusZ);
                _rig.Zoom(press.ButtonIndex == MouseButton.WheelUp ? 1 : -1, toward.X, toward.Z);
                PlaceCamera();
                break;
            case MouseButton.Left:
            case MouseButton.Right:
            case MouseButton.Middle:
                GetViewport().GuiReleaseFocus();
                if (press.ButtonIndex != MouseButton.Left)
                {
                    _drag = press.ButtonIndex;
                }

                break;
            default:
                return;
        }

        GetViewport().SetInputAsHandled();
    }

    /// <summary>K3: the city is wherever the editor window and the clock bar do not cover, with no menu or dialog open.</summary>
    private bool OverCity(Vector2 screenPoint)
    {
        return !MenuOrDialogOpen() && !Covers(_window, screenPoint) && !Covers(_clockBar, screenPoint);
    }

    private static bool Covers(Control part, Vector2 screenPoint)
    {
        if (!part.IsVisibleInTree())
        {
            return false;
        }

        var transform = part.GetGlobalTransformWithCanvas();
        return new Rect2(transform.Origin, part.Size * transform.Scale).HasPoint(screenPoint);
    }

    /// <summary>K5: pans by the difference between the ground points under the two ends of a motion, or not at all.</summary>
    private void PanByMotion(Vector2 from, Vector2 to)
    {
        if (GroundUnder(from) is not { } before || GroundUnder(to) is not { } after)
        {
            return;
        }

        _rig.PanWorld(before.X - after.X, before.Z - after.Z);
        PlaceCamera();
    }

    /// <summary>The ground point (y = 0) under a point of the window, or null when its ray misses the ground in front.</summary>
    private Vector3? GroundUnder(Vector2 screenPoint)
    {
        var origin = _camera.ProjectRayOrigin(screenPoint);
        var normal = _camera.ProjectRayNormal(screenPoint);
        if (Mathf.Abs(normal.Y) < 1e-6f)
        {
            return null;
        }

        var t = -origin.Y / normal.Y;
        return t > 0 ? origin + normal * t : null;
    }

    /// <summary>C5: the camera sits at the rig's position and looks at its focus, +Y up.</summary>
    private void PlaceCamera()
    {
        var (x, y, z) = _rig.CameraPosition;
        var at = new Vector3((float)x, (float)y, (float)z);
        var focus = new Vector3((float)_rig.FocusX, 0, (float)_rig.FocusZ);
        _camera.GlobalTransform = new Transform3D(Basis.Identity, at).LookingAt(focus, Vector3.Up);
    }

    /// <summary>
    /// W3: syncs the grid with the city and makes %Buildings match it. A building that stays keeps its node; only new
    /// buildings get one, and only removed ones lose theirs.
    /// </summary>
    private void UpdateBuildings()
    {
        if (!_grid.Sync(_city.State))
        {
            return;
        }

        var standing = new HashSet<PlacedBuilding>(_grid.Buildings);
        var gone = new List<PlacedBuilding>();
        foreach (var (building, node) in _buildingNodes)
        {
            if (!standing.Contains(building))
            {
                _buildings.RemoveChild(node);
                node.QueueFree();
                gone.Add(building);
            }
        }

        foreach (var building in gone)
        {
            _buildingNodes.Remove(building);
        }

        foreach (var building in _grid.Buildings)
        {
            if (_buildingNodes.ContainsKey(building))
            {
                continue;
            }

            var node = _models[building.Type].Instantiate<Node3D>();
            var (x, z) = CityLayout.CellCentre(building.Cell);
            node.Transform = new Transform3D(Basis.Identity, new Vector3((float)x, 0, (float)z));
            _buildings.AddChild(node);
            _buildingNodes[building] = node;
        }

        UpdateStreets();
    }

    /// <summary>
    /// Spec 053 E1, E2: makes %Streets match the grid's streets (worked out in Scripting by <see cref="CityStreets"/>):
    /// a 20 x 7 m strip per segment and a 7 x 7 m square per crossing, flat, top at y = 0.02.
    /// </summary>
    private void UpdateStreets()
    {
        var segments = new HashSet<StreetSegment>(CityStreets.Segments(_grid));
        var crossings = new HashSet<GridCorner>(CityStreets.Crossings(_grid));
        RemoveGone(_stripNodes, segments);
        RemoveGone(_squareNodes, crossings);

        foreach (var segment in segments)
        {
            if (_stripNodes.ContainsKey(segment))
            {
                continue;
            }

            var (fromX, fromZ) = CityLayout.CornerPoint(segment.From);
            var (toX, toZ) = CityLayout.CornerPoint(segment.To);
            var alongX = segment.From.Z == segment.To.Z;
            var middle = new Vector3((float)((fromX + toX) / 2), StreetTop, (float)((fromZ + toZ) / 2));
            _stripNodes[segment] = AddStreetPiece(alongX ? _stripAlongX : _stripAlongZ, middle);
        }

        foreach (var crossing in crossings)
        {
            if (_squareNodes.ContainsKey(crossing))
            {
                continue;
            }

            var (x, z) = CityLayout.CornerPoint(crossing);
            _squareNodes[crossing] = AddStreetPiece(_square, new Vector3((float)x, StreetTop, (float)z));
        }
    }

    private void RemoveGone<TKey>(Dictionary<TKey, MeshInstance3D> nodes, HashSet<TKey> standing) where TKey : notnull
    {
        var gone = new List<TKey>();
        foreach (var (key, node) in nodes)
        {
            if (!standing.Contains(key))
            {
                _streets.RemoveChild(node);
                node.QueueFree();
                gone.Add(key);
            }
        }

        foreach (var key in gone)
        {
            nodes.Remove(key);
        }
    }

    private MeshInstance3D AddStreetPiece(Mesh mesh, Vector3 at)
    {
        var piece = new MeshInstance3D { Mesh = mesh, Position = at };
        _streets.AddChild(piece);
        return piece;
    }

    /// <summary>E1: flat pieces in a soft warm grey, no markings; one shared material.</summary>
    private void MakeStreetMeshes()
    {
        var material = new StandardMaterial3D
        {
            AlbedoColor = Color.FromHtml("#9C9C96"),
            Roughness = 1,
            MetallicSpecular = 0.2f,
        };
        var length = (float)CityLayout.CellSize;
        var width = (float)CityLayout.StreetWidth;
        _stripAlongX = new PlaneMesh { Size = new Vector2(length, width), Material = material };
        _stripAlongZ = new PlaneMesh { Size = new Vector2(width, length), Material = material };
        _square = new PlaneMesh { Size = new Vector2(width, width), Material = material };
    }

    /// <summary>
    /// K2: the camera keys work unless the player is typing in the editor window or one of its dialogs or menus is
    /// open. With the window hidden, they always work.
    /// </summary>
    private bool CameraKeysAllowed()
    {
        if (MenuOrDialogOpen())
        {
            return false;
        }

        if (!_window.IsVisibleInTree())
        {
            return true;
        }

        var focus = GetViewport().GuiGetFocusOwner();
        return focus == null || !(focus == _window || _window.IsAncestorOf(focus));
    }

    private bool MenuOrDialogOpen()
    {
        foreach (var window in GetViewport().GetEmbeddedSubwindows())
        {
            if (window.Visible && window is PopupMenu or AcceptDialog)
            {
                return true;
            }
        }

        return false;
    }
}
