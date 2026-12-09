using System.Collections.Generic;
using System.Linq;
using Godot;
using ProjectH.Entities;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;
using ProjectH.UI;

namespace ProjectH.Stages;

/// <summary>
/// The 3D city stage, the main scene (spec 027): the city's buildings on the ground, a city-builder camera, and over
/// them the clock bar and the code editor window, wired as on the sandbox (spec 011 and later). The rules live in
/// Scripting: the city's own <see cref="CityGrid"/> (CityState.Grid, spec 037 A1) says where each building stands, <see cref="CityLayout"/> where a cell is in the
/// world, and <see cref="CameraRig"/> where the camera is. This script only turns input into rig calls and shows state.
/// </summary>
public partial class CityStage : Node3D
{
    private static readonly StringName ToggleAction = "toggle_code_editor";
    private static readonly StringName ChartsAction = "toggle_charts";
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
        [BuildingType.IndustryIntermediate] = "res://assets/models/buildings/building_workshop_processing.glb",
        [BuildingType.IndustryHighTech] = "res://assets/models/buildings/building_workshop_hightech.glb",
        [BuildingType.Health] = "res://assets/models/buildings/building_hospital_small.glb",
        [BuildingType.UtilityPlant] = "res://assets/models/buildings/building_utility_plant.glb",
        [BuildingType.UtilityStorage] = "res://assets/models/buildings/building_utility_storage.glb",
        [BuildingType.TelecomTower] = "res://assets/models/buildings/building_telecom_tower.glb",
        [BuildingType.Office] = "res://assets/models/buildings/building_office.glb",
        [BuildingType.PoliceStation] = "res://assets/models/buildings/building_police_station.glb",
        [BuildingType.Prison] = "res://assets/models/buildings/building_prison.glb",
        [BuildingType.FireStation] = "res://assets/models/buildings/building_fire_station.glb",
        [BuildingType.School] = "res://assets/models/buildings/building_school.glb",
        [BuildingType.HighSchool] = "res://assets/models/buildings/building_high_school.glb",
        [BuildingType.University] = "res://assets/models/buildings/building_university.glb",
        [BuildingType.ResearchCentre] = "res://assets/models/buildings/building_research_centre.glb",
        [BuildingType.Park] = "res://assets/models/buildings/leisure_park.glb",
        [BuildingType.SportsCourt] = "res://assets/models/buildings/leisure_sports_court.glb",
        [BuildingType.Plaza] = "res://assets/models/buildings/leisure_plaza.glb",
        [BuildingType.CleaningStation] = "res://assets/models/buildings/environment_cleaning_station.glb",
        [BuildingType.Attraction] = "res://assets/models/buildings/tourism_attraction.glb",
        [BuildingType.Hotel] = "res://assets/models/buildings/tourism_hotel.glb",
    };

    // Spec 041 G2: a flame marker on the roof of the house of every active fire, under %Fires; spec 042 F2 scales it by stage. Look only.
    private const string FlameModelPath = "res://assets/models/effects/effect_fire.glb";
    private static readonly StringName FlameAnimation = "Scene";
    private readonly Dictionary<int, Node3D> _flameNodes = new(); // by incident id
    private PackedScene _flameModel = null!;
    private Node3D _fires = null!;
    private readonly float[] _roofHeights = new float[BuildingLook.VariantCount]; // spec 066 F6: one per house variant

    // Spec 016: the one simulation of the stage, seeded at launch.
    private readonly CitySimulation _simulation = new(new SeededRandom(unchecked((int)GD.Randi())));
    private readonly CameraRig _rig = new(CityLayout.HalfExtent(CityGrid.DefaultSize));
    private readonly Dictionary<PlacedBuilding, Node3D> _buildingNodes = new();
    private readonly Dictionary<(BuildingType Type, int Variant), PackedScene> _models = new();

    // The grid's version last drawn: a new version means the grid changed, whoever changed it (the view, a script method,
    // a fire or the month step). Spec 065 R7: ruins appearing or going included.
    private int? _drawnVersion;

    // Spec 065 R10: one ruin model per ruin of the grid under %Ruins; a ruin that stays keeps its node. Look only.
    private const string RubbleModelPath = "res://assets/models/effects/ruin_rubble.glb";
    private const string CharredHouseModelPath = "res://assets/models/effects/ruin_burnt_house.glb";
    private readonly Dictionary<Ruin, Node3D> _ruinNodes = new();
    private PackedScene _rubbleModel = null!;
    private PackedScene _charredHouseModel = null!;
    private Node3D _ruins = null!;

    // Spec 065 R11: a dust cloud over every new rubble pile, played once at normal speed and freed when its animation
    // ends, counted in real time whatever the clock does. Look only.
    private const string DustModelPath = "res://assets/models/effects/effect_dust.glb";
    private static readonly StringName DustAnimation = "Scene";
    private readonly List<(Node3D Node, double Left)> _dustClouds = new();
    private PackedScene _dustModel = null!;
    private Node3D _dust = null!;

    // Spec 064: a new building shows a construction site for a few seconds of real time first. Look only (A3).
    private const string SiteModelPath = "res://assets/models/effects/site_construction.glb";
    private static readonly StringName CraneAnimation = "Scene";
    private readonly ConstructionSites _sites = new();
    private readonly HashSet<PlacedBuilding> _shownAsSite = new();
    private PackedScene _siteModel = null!;

    // Spec 053 E1, spec 062 A1: one instance of a street model per segment and per crossing; a piece that stays keeps
    // its node (spec 053 E2).
    private const string SegmentModelPath = "res://assets/models/streets/street_segment.glb";
    private const string CrossingModelPath = "res://assets/models/streets/street_crossing.glb";
    private readonly Dictionary<StreetSegment, Node3D> _segmentNodes = new();
    private readonly Dictionary<GridCorner, Node3D> _crossingNodes = new();
    // Spec 063 A1: the terrain around the grid, 2 cm under %Ground so the two never flicker. Decoration only (A3).
    private const string TerrainModelPath = "res://assets/models/terrain/terrain_world.glb";
    private static readonly Vector3 TerrainPosition = new(0, -0.02f, 0);

    // Spec 047 Assets needed: the cleaning station's vanes turn slowly about their own up axis. Look only.
    private static readonly StringName VanesNode = "environment_cleaning_station_vanes";
    private const float VanesTurnSpeed = 0.5f; // radians a second of real time
    private readonly List<Node3D> _vanes = new();

    private PackedScene _segmentModel = null!;
    private PackedScene _crossingModel = null!;

    private CityNode _city = null!;
    private Node3D _buildings = null!;
    private Node3D _streets = null!;
    private DistrictOverlay _districtOverlay = null!;
    private TelecomOverlay _telecomOverlay = null!;
    private TransportOverlay _transportOverlay = null!;
    private LeisureOverlay _leisureOverlay = null!;
    private Camera3D _camera = null!;
    private EditorWindow _window = null!;
    private ChartsWindow _charts = null!;
    private FailureWindow _failure = null!;
    private ClockBar _clockBar = null!;
    private CellLabel _cellLabel = null!;

    // Spec 038 A3: the mouse counts as outside the game window until the window has seen a mouse event, and while it is out.
    private bool _mouseInWindow;
    private Vector2I _windowMinSizeBefore;

    // The mouse button of the drag in progress (K5, K6), or None.
    private MouseButton _drag = MouseButton.None;

    // Spec 049 C2 (D-172): a month step that reports an earthquake shakes the camera for ShakeSeconds of real time, by
    // ShakePerDistance of the rig's distance at that moment, fading to nothing. View constants, not Tuning values.
    private const double ShakeSeconds = 1.5;
    private const double ShakePerDistance = 0.01;
    private readonly RandomNumberGenerator _shakeRandom = new();
    private double _shakeLeft;
    private double _shakeSize;
    private Vector3 _shakeOffset;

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

        AddTerrain();

        _city = GetNode<CityNode>("%City");
        _buildings = GetNode<Node3D>("%Buildings");
        _streets = GetNode<Node3D>("%Streets");
        _ruins = GetNode<Node3D>("%Ruins");
        _dust = GetNode<Node3D>("%Dust");
        _districtOverlay = GetNode<DistrictOverlay>("%DistrictOverlay");
        _telecomOverlay = GetNode<TelecomOverlay>("%TelecomOverlay");
        _transportOverlay = GetNode<TransportOverlay>("%TransportOverlay");
        _leisureOverlay = GetNode<LeisureOverlay>("%LeisureOverlay");
        _segmentModel = GD.Load<PackedScene>(SegmentModelPath);
        _crossingModel = GD.Load<PackedScene>(CrossingModelPath);
        _camera = GetNode<Camera3D>("%Camera");
        _window = GetNode<EditorWindow>("%CodeEditorWindow");
        _charts = GetNode<ChartsWindow>("%ChartsWindow");
        _failure = GetNode<FailureWindow>("%FailureWindow");
        _clockBar = GetNode<ClockBar>("%ClockBar");
        _cellLabel = GetNode<CellLabel>("%CellLabel");

        foreach (var (type, path) in ModelPaths)
        {
            var variants = BuildingLook.HasVariants(type) ? BuildingLook.VariantCount : 1;
            for (var variant = 0; variant < variants; variant++)
            {
                _models[(type, variant)] = GD.Load<PackedScene>(VariantPath(path, variant));
            }
        }

        _siteModel = GD.Load<PackedScene>(SiteModelPath);
        _rubbleModel = GD.Load<PackedScene>(RubbleModelPath);
        _charredHouseModel = GD.Load<PackedScene>(CharredHouseModelPath);
        _dustModel = GD.Load<PackedScene>(DustModelPath);
        _flameModel = GD.Load<PackedScene>(FlameModelPath);
        for (var variant = 0; variant < BuildingLook.VariantCount; variant++)
        {
            _roofHeights[variant] = RoofHeight(_models[(BuildingType.Housing, variant)]);
        }
        _fires = new Node3D { Name = "Fires" };
        AddChild(_fires);
        _fires.Owner = this;
        _fires.UniqueNameInOwner = true;

        _window.Editor.UseCity(_city.State);
        // Spec 031 B6: the clock's time goes to the editor's runner, and every month that begins runs the month step
        // (spec 016), then tells the runner. The buildings follow before each returns (W3).
        _clockBar.Ticked += clockSeconds =>
        {
            // Spec 042 F1: incidents live on the clock; the bar raises Ticked before the MonthBegan it reaches.
            _simulation.Advance(_city.State, clockSeconds);
            _window.Editor.Advance(clockSeconds);
            UpdateBuildings();
        };
        _clockBar.MonthBegan += _ =>
        {
            _simulation.Step(_city.State);
            // Spec 068 B2: the step that makes the city fail stops the clock before anything else follows it.
            var failed = _city.State.Economy.Failed;
            if (failed)
            {
                _clockBar.Stop();
            }

            // Spec 054 B2: the month that began is recorded right after its step, before the runner is told.
            _city.State.History.Record(_city.State, _clockBar.Year, _clockBar.Month);
            if (failed)
            {
                // Spec 068 E1: the program stops.
                _window.Editor.CityFailed();
            }
            else
            {
                _window.Editor.MonthBegan();
            }

            UpdateBuildings();
            if (_city.State.NaturalEvents.Earthquake)
            {
                StartShake();
            }

            // Spec 068 C1, D1: the warning follows every month step; the failure window shows why the city failed.
            _clockBar.ShowDebtWarning(DeepDebt.WarningText(_city.State.Economy));
            if (failed)
            {
                _failure.ShowFailure(DeepDebt.FailureText(_city.State.Economy, _clockBar.Year, _clockBar.Month));
            }
        };
        // The console shows what the program printed once per clock step, however many months it crossed.
        _clockBar.Advanced += _window.Editor.ShowConsole;

        UpdateBuildings(built: true);
        PlaceCamera();

        // Spec 054 B2, C2: the starting city is recorded for the clock's first month; the Charts window shows the history.
        _city.State.History.Record(_city.State, _clockBar.Year, _clockBar.Month);
        _charts.Use(_city.State.History);
        _clockBar.ChartsPressed += _charts.Toggle;
        _failure.NewCityPressed += StartNewCity;
    }

    /// <summary>
    /// Spec 068 G1, G2: starts the City stage over exactly as a launch does, by putting a new copy of this scene in this
    /// one's place, its code editor reading the same save folder. The game window keeps its size and place: only the
    /// copy the game launched with sets the opening size (spec 029 R4). Done at the end of the frame, after the press.
    /// </summary>
    public void StartNewCity() => Callable.From(ReplaceWithNewCopy).CallDeferred();

    private void ReplaceWithNewCopy()
    {
        var parent = GetParent();
        if (parent == null || IsQueuedForDeletion())
        {
            return;
        }

        var next = GD.Load<PackedScene>(SceneFilePath).Instantiate<CityStage>();
        next.GetNode("%CodeEditorWindow").GetNode<CodeEditor>("%CodeEditor").SaveFolder = _window.Editor.SaveFolder;

        var tree = GetTree();
        var wasCurrent = tree.CurrentScene == this;
        var index = GetIndex();
        // This copy leaves first, so the window's minimum size it set is given back before the new copy sets it again.
        parent.RemoveChild(this);
        parent.AddChild(next);
        parent.MoveChild(next, index);
        if (wasCurrent)
        {
            // Set after the new copy is ready, so it does not take itself for the copy the game launched with.
            tree.CurrentScene = next;
        }

        QueueFree();
    }

    /// <summary>
    /// Spec 063 A1: adds %Terrain, one instance of the terrain model, not turned, scale 1, with the model's own
    /// materials. It is added here rather than in the scene file so the stage still loads while the model is missing.
    /// </summary>
    private void AddTerrain()
    {
        if (!ResourceLoader.Exists(TerrainModelPath) || GD.Load<PackedScene>(TerrainModelPath) is not { } model)
        {
            GD.PushWarning($"{TerrainModelPath} is missing: the City stage has no terrain around the grid.");
            return;
        }

        var terrain = model.Instantiate<Node3D>();
        terrain.Name = "Terrain";
        terrain.Position = TerrainPosition;
        AddChild(terrain);
        terrain.Owner = this;
        terrain.UniqueNameInOwner = true;
    }

    /// <summary>
    /// Every frame: the buildings follow counts changed from elsewhere (W3), and the held camera keys move the camera
    /// by real time (K1, C5). The keys are read here, frame by frame, so they stop while the player types (K2).
    /// </summary>
    public override void _Process(double delta)
    {
        // Spec 064 B3, B4: sites count real time, whatever the speed, and wait while the clock is paused.
        // Spec 068 B3: and while it is stopped.
        if (!_clockBar.IsPaused && !_clockBar.IsStopped)
        {
            _sites.Advance(delta);
        }

        UpdateBuildings();
        TurnVanes(delta);
        AgeDust(delta);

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

        Shake(delta);
        PlaceCamera();
        UpdateCellLabel();
    }

    /// <summary>Spec 049 C2: starts (or restarts) the shake, its size fixed by the camera's distance now.</summary>
    private void StartShake()
    {
        _shakeLeft = ShakeSeconds;
        _shakeSize = ShakePerDistance * _rig.Distance;
    }

    /// <summary>
    /// Spec 049 C2: the shake's offset for this frame, in a random direction, between half and all of the size scaled by
    /// the real time left; none once the time is up. It is added where the camera is placed and never stored in the rig.
    /// </summary>
    private void Shake(double delta)
    {
        _shakeLeft = Mathf.Max(0, _shakeLeft - Mathf.Max(0, delta));
        if (_shakeLeft <= 0)
        {
            _shakeOffset = Vector3.Zero;
            return;
        }

        var direction = new Vector3(_shakeRandom.Randfn(), _shakeRandom.Randfn(), _shakeRandom.Randfn());
        if (direction.LengthSquared() < 1e-6f)
        {
            direction = Vector3.Right;
        }

        var length = _shakeSize * (_shakeLeft / ShakeSeconds) * _shakeRandom.RandfRange(0.5f, 1f);
        _shakeOffset = direction.Normalized() * (float)length;
    }

    /// <summary>
    /// Spec 038 A3: the window has seen the mouse once it gets a mouse event, and loses it when the mouse leaves.
    /// </summary>
    public override void _Notification(int what)
    {
        if (what == NotificationWMMouseExit)
        {
            _mouseInWindow = false;
        }
        else if (what == NotificationWMMouseEnter)
        {
            _mouseInWindow = true;
        }
    }

    /// <summary>
    /// Spec 038 A2 to A5: after the camera has moved this frame, the label shows the cell and the nearest corner of the
    /// ground point under the mouse, or hides when the mouse is not over the city on the grid. The rules are
    /// <see cref="CityLayout.CellAt"/>, <see cref="CityLayout.CornerAt"/> and <see cref="CityLayout.LabelText"/>.
    /// </summary>
    private void UpdateCellLabel()
    {
        var mouse = GetViewport().GetMousePosition();
        if (_mouseInWindow
            && GetViewport().GetVisibleRect().HasPoint(mouse)
            && !Covers(_window, mouse)
            && !Covers(_charts, mouse)
            && !Covers(_failure, mouse)
            && !Covers(_clockBar, mouse)
            && !CoveredByPopup(mouse)
            && GroundUnder(mouse) is { } ground
            && CityLayout.CellAt(ground.X, ground.Z) is { } cell
            && CityLayout.CornerAt(ground.X, ground.Z) is { } corner)
        {
            _cellLabel.ShowText(CityLayout.LabelText(cell, corner));
        }
        else
        {
            _cellLabel.Hide();
        }
    }

    /// <summary>Spec 038 A3: whether an open menu or dialog covers this point, title bar included.</summary>
    private bool CoveredByPopup(Vector2 screenPoint)
    {
        foreach (var window in GetViewport().GetEmbeddedSubwindows())
        {
            if (!window.Visible)
            {
                continue;
            }

            var title = window.Borderless ? 0 : window.GetThemeConstant("title_height");
            var rect = new Rect2(window.Position.X, window.Position.Y - title, window.Size.X, window.Size.Y + title);
            if (rect.HasPoint(screenPoint))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Ctrl+Tab, matched exactly and never as a held key's repeat, wherever the focus is (spec 011 K2), and the
    /// motions and releases of a camera drag, which carry on over the UI (K5, K6).
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouse)
        {
            _mouseInWindow = true;
        }

        if (@event.IsActionPressed(ToggleAction, allowEcho: false, exactMatch: true))
        {
            GetViewport().SetInputAsHandled();
            if (!MenuOrDialogOpen())
            {
                _window.Toggle();
            }

            return;
        }

        // Spec 054 C2: Ctrl+G shows and hides the Charts window, under the same rules as Ctrl+Tab.
        if (@event.IsActionPressed(ChartsAction, allowEcho: false, exactMatch: true))
        {
            GetViewport().SetInputAsHandled();
            if (!MenuOrDialogOpen())
            {
                _charts.Toggle();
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
        return !MenuOrDialogOpen() && !Covers(_window, screenPoint) && !Covers(_charts, screenPoint) && !Covers(_failure, screenPoint)
            && !Covers(_clockBar, screenPoint);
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
        // Spec 049 C2: the shake moves the camera and its focus together, so it keeps looking the same way.
        _camera.GlobalTransform = new Transform3D(Basis.Identity, at + _shakeOffset).LookingAt(focus + _shakeOffset, Vector3.Up);
    }

    /// <summary>
    /// W3: syncs the city's grid and makes %Buildings match it, one node per building: its construction site
    /// while <see cref="ConstructionSites"/> says it is under construction (spec 064 B1), its model after (B5). A
    /// building that stays keeps its node; only new buildings get one, only removed ones lose theirs, and a site is
    /// swapped for the model in the frame its time is up. The buildings of launch (<paramref name="built"/>) stand
    /// built (A2). Spec 037 D4: the telecom circles and markers follow the grid at the same moments, without waiting
    /// for sites. Spec 045 D3: so do the transport lines and stops. Spec 046 D3: and the leisure circles.
    /// </summary>
    private void UpdateBuildings(bool built = false)
    {
        // Spec 034 C1: the districts follow at the same moments as the buildings.
        _districtOverlay.Update(_city.State.Administration);

        // Spec 045 D3: the lines and stops follow the current lines at the same moments, whatever the grid does.
        _transportOverlay.Update(_city.State);

        var grid = _city.State.Grid;
        grid.Sync(_city.State);
        UpdateFires();
        var changed = grid.Version != _drawnVersion;
        _drawnVersion = grid.Version;
        if (changed)
        {
            _sites.Track(grid.Buildings, built);
            _telecomOverlay.Update(_city.State);
            _leisureOverlay.Update(_city.State);
        }
        else if (!_shownAsSite.Any(building => !_sites.IsUnderConstruction(building)))
        {
            return;
        }

        var standing = new HashSet<PlacedBuilding>(grid.Buildings);
        foreach (var (building, node) in _buildingNodes.ToList())
        {
            var stays = standing.Contains(building);
            if (stays && _shownAsSite.Contains(building) == _sites.IsUnderConstruction(building))
            {
                continue;
            }

            _buildings.RemoveChild(node);
            node.QueueFree();
            _buildingNodes.Remove(building);
            _shownAsSite.Remove(building);
        }

        foreach (var building in grid.Buildings)
        {
            if (_buildingNodes.ContainsKey(building))
            {
                continue;
            }

            var site = _sites.IsUnderConstruction(building);
            var model = site ? _siteModel : _models[(building.Type, BuildingLook.VariantOf(building.Type, building.Cell))];
            var node = model.Instantiate<Node3D>();
            node.Transform = OnCell(building.Cell);
            _buildings.AddChild(node);
            _buildingNodes[building] = node;
            if (site)
            {
                _shownAsSite.Add(building);
                PlayCrane(node);
            }
            else if (node.FindChild(VanesNode, true, false) is Node3D vanes)
            {
                _vanes.Add(vanes);
            }
        }

        if (changed)
        {
            UpdateStreets(grid);
            UpdateRuins(grid);
        }
    }

    /// <summary>Spec 066 V1: variant a is the type's model; b and c are the files of the same name ending in _b and _c.</summary>
    private static string VariantPath(string path, int variant)
        => variant == 0 ? path : $"{path.GetBaseName()}_{(char)('a' + variant)}.{path.GetExtension()}";

    /// <summary>Spec 066 F3, F4: a node standing on <paramref name="cell"/>: its centre, y = 0, scale 1, turned to its cell's facing.</summary>
    private static Transform3D OnCell(GridCell cell)
    {
        var (x, z) = CityLayout.CellCentre(cell);
        var yaw = Mathf.DegToRad(BuildingLook.YawDegrees(BuildingLook.FacingOf(cell)));
        return new Transform3D(new Basis(Vector3.Up, (float)yaw), new Vector3((float)x, 0, (float)z));
    }

    /// <summary>
    /// Spec 065 R10, R11: makes %Ruins match the grid's ruins, one model per ruin at its cell's centre, facing its street (spec 066 F3), scale 1.
    /// A ruin that stays keeps its node. A rubble pile that appears gets a dust cloud on the same spot in %Dust. A ruin the
    /// stage never saw (replaced before this refresh, R12) is never drawn.
    /// </summary>
    private void UpdateRuins(CityGrid grid)
    {
        var standing = new HashSet<Ruin>(grid.Ruins);
        foreach (var (ruin, node) in _ruinNodes.ToList())
        {
            if (standing.Contains(ruin))
            {
                continue;
            }

            _ruins.RemoveChild(node);
            node.QueueFree();
            _ruinNodes.Remove(ruin);
        }

        foreach (var ruin in grid.Ruins)
        {
            if (_ruinNodes.ContainsKey(ruin))
            {
                continue;
            }

            var node = (ruin.Kind == RuinKind.Rubble ? _rubbleModel : _charredHouseModel).Instantiate<Node3D>();
            node.Transform = OnCell(ruin.Cell);
            _ruins.AddChild(node);
            _ruinNodes[ruin] = node;
            if (ruin.Kind == RuinKind.Rubble)
            {
                // Spec 066 F3: a dust cloud does not turn.
                AddDust(new Transform3D(Basis.Identity, node.Transform.Origin));
            }
        }
    }

    /// <summary>Spec 065 R11: a dust cloud at <paramref name="at"/>, its animation played once from the start at normal speed.</summary>
    private void AddDust(Transform3D at)
    {
        var cloud = _dustModel.Instantiate<Node3D>();
        cloud.Transform = at;
        _dust.AddChild(cloud);
        var life = 0.0;
        foreach (var child in cloud.FindChildren("*", nameof(AnimationPlayer), true, false))
        {
            if (child is not AnimationPlayer player || !player.HasAnimation(DustAnimation))
            {
                continue;
            }

            var animation = player.GetAnimation(DustAnimation);
            animation.LoopMode = Animation.LoopModeEnum.None;
            player.SpeedScale = 1;
            player.Play(DustAnimation);
            player.Seek(0, true);
            life = Mathf.Max(life, animation.Length);
        }

        _dustClouds.Add((cloud, life));
    }

    /// <summary>Spec 065 R11: counts each dust cloud's life in real time, paused clock or not, and frees it once its animation has ended.</summary>
    private void AgeDust(double delta)
    {
        for (var i = _dustClouds.Count - 1; i >= 0; i--)
        {
            var (cloud, left) = _dustClouds[i];
            left -= delta;
            if (left > 0 && IsInstanceValid(cloud))
            {
                _dustClouds[i] = (cloud, left);
                continue;
            }

            _dustClouds.RemoveAt(i);
            if (IsInstanceValid(cloud))
            {
                _dust.RemoveChild(cloud);
                cloud.QueueFree();
            }
        }
    }

    /// <summary>Spec 047: turns the vanes of every cleaning station standing, dropping those whose station has gone.</summary>
    private void TurnVanes(double delta)
    {
        _vanes.RemoveAll(vanes => !IsInstanceValid(vanes) || vanes.IsQueuedForDeletion());
        foreach (var vanes in _vanes)
        {
            vanes.RotateObjectLocal(Vector3.Up, VanesTurnSpeed * (float)delta);
        }
    }

    /// <summary>
    /// Spec 041 G2: %Fires holds one flame marker per active fire, on the roof straight above its cell's centre; a marker
    /// whose incident has ended goes. A marker that stays keeps its node and its animation.
    /// </summary>
    private void UpdateFires()
    {
        var active = new HashSet<int>();
        foreach (var incident in _city.State.Emergency.ActiveIncidents)
        {
            if (incident.Kind != IncidentKind.Fire)
            {
                continue;
            }

            active.Add(incident.Id);
            var cell = new GridCell(incident.X, incident.Z);
            var (x, z) = CityLayout.CellCentre(cell);
            // Spec 066 F6: on the roof of the house variant shown on the cell; the marker itself does not turn (F3).
            var roof = _roofHeights[BuildingLook.VariantOf(BuildingType.Housing, cell)];
            // Spec 042 F2: scale 1, 1.5 and 2 for stages 1, 2 and 3.
            var transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * FlameScale(incident.Stage)), new Vector3((float)x, roof, (float)z));
            if (_flameNodes.TryGetValue(incident.Id, out var shown))
            {
                shown.Transform = transform;
                continue;
            }

            var flame = _flameModel.Instantiate<Node3D>();
            flame.Transform = transform;
            _fires.AddChild(flame);
            _flameNodes[incident.Id] = flame;
            PlayLooping(flame, FlameAnimation);
        }

        foreach (var (id, node) in _flameNodes.ToList())
        {
            if (active.Contains(id))
            {
                continue;
            }

            _fires.RemoveChild(node);
            node.QueueFree();
            _flameNodes.Remove(id);
        }
    }

    /// <summary>Spec 042 F2: the flame marker's scale for a fire's stage: 1 at stage 1, half a unit more per stage.</summary>
    private static float FlameScale(int stage) => 1f + 0.5f * (Mathf.Max(1, stage) - 1);

    /// <summary>
    /// Spec 041 G2: the roof height of a building model, the highest point where the vertical line through its origin (the
    /// cell's centre) meets the triangles of its meshes, so a rooftop part beside the centre does not count. The model's
    /// top when the line meets none.
    /// </summary>
    private static float RoofHeight(PackedScene model)
    {
        var root = model.Instantiate<Node3D>();
        var best = float.NegativeInfinity;
        var top = 0f;
        var hasTop = false;
        foreach (var child in root.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            if (child is not MeshInstance3D { Mesh: { } mesh } instance)
            {
                continue;
            }

            var toRoot = ToRoot(instance, root);
            var bounds = toRoot * mesh.GetAabb();
            top = hasTop ? Mathf.Max(top, bounds.End.Y) : bounds.End.Y;
            hasTop = true;
            var faces = mesh.GetFaces();
            for (var f = 0; f + 2 < faces.Length; f += 3)
            {
                var hit = Geometry3D.RayIntersectsTriangle(
                    new Vector3(0, 1000, 0), Vector3.Down, toRoot * faces[f], toRoot * faces[f + 1], toRoot * faces[f + 2]);
                if (hit.VariantType == Variant.Type.Vector3)
                {
                    best = Mathf.Max(best, hit.AsVector3().Y);
                }
            }
        }

        root.Free();
        return float.IsNegativeInfinity(best) ? top : best;
    }

    /// <summary>The transform from a node of an instance not in the tree to the instance's root.</summary>
    private static Transform3D ToRoot(Node3D node, Node3D root)
    {
        var transform = Transform3D.Identity;
        for (Node? at = node; at != null && at != root; at = at.GetParent())
        {
            if (at is Node3D spatial)
            {
                transform = spatial.Transform * transform;
            }
        }

        return transform;
    }

    /// <summary>
    /// B2: the site's crane plays its animation from the start, looping, at normal speed whatever the game speed. The
    /// model imports with no loop, so the loop is set here.
    /// </summary>
    private static void PlayCrane(Node site) => PlayLooping(site, CraneAnimation);

    /// <summary>Plays a model's animation from the start, looping, at normal speed (the models import with no loop).</summary>
    private static void PlayLooping(Node model, StringName animation)
    {
        foreach (var child in model.FindChildren("*", nameof(AnimationPlayer), true, false))
        {
            if (child is not AnimationPlayer player || !player.HasAnimation(animation))
            {
                continue;
            }

            player.GetAnimation(animation).LoopMode = Animation.LoopModeEnum.Linear;
            player.SpeedScale = 1;
            player.Play(animation);
        }
    }

    /// <summary>
    /// Spec 053 E1, E2 and spec 062 A: makes %Streets match the grid's streets (worked out in Scripting by
    /// <see cref="CityStreets"/>). Each segment is a street_segment model at its midpoint, turned 90 degrees when it
    /// runs along Z; each crossing a street_crossing model on its corner. Pieces stand at y = 0: the models carry their
    /// own height and colours.
    /// </summary>
    private void UpdateStreets(CityGrid grid)
    {
        var segments = new HashSet<StreetSegment>(CityStreets.Segments(grid));
        var crossings = new HashSet<GridCorner>(CityStreets.Crossings(grid));
        RemoveGone(_segmentNodes, segments);
        RemoveGone(_crossingNodes, crossings);

        foreach (var segment in segments)
        {
            if (_segmentNodes.ContainsKey(segment))
            {
                continue;
            }

            var (fromX, fromZ) = CityLayout.CornerPoint(segment.From);
            var (toX, toZ) = CityLayout.CornerPoint(segment.To);
            var alongX = segment.From.Z == segment.To.Z;
            var middle = new Vector3((float)((fromX + toX) / 2), 0, (float)((fromZ + toZ) / 2));
            var basis = alongX ? Basis.Identity : new Basis(Vector3.Up, Mathf.Pi / 2);
            _segmentNodes[segment] = AddStreetPiece(_segmentModel, new Transform3D(basis, middle));
        }

        foreach (var crossing in crossings)
        {
            if (_crossingNodes.ContainsKey(crossing))
            {
                continue;
            }

            var (x, z) = CityLayout.CornerPoint(crossing);
            _crossingNodes[crossing] = AddStreetPiece(
                _crossingModel, new Transform3D(Basis.Identity, new Vector3((float)x, 0, (float)z)));
        }
    }

    private void RemoveGone<TKey>(Dictionary<TKey, Node3D> nodes, HashSet<TKey> standing) where TKey : notnull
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

    private Node3D AddStreetPiece(PackedScene model, Transform3D at)
    {
        var piece = model.Instantiate<Node3D>();
        piece.Transform = at;
        _streets.AddChild(piece);
        return piece;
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
