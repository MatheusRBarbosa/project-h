using System.Collections.Generic;
using Godot;
using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Entities;

/// <summary>
/// Spec 037 D2 to D5: draws telecom signal on the City stage, under %TelecomOverlay. Each tower gets a circle on the ground
/// (a soft disc and a thin edge) of radius <see cref="TelecomState.RadiusMetres"/>; while the city has a tower, each placed
/// house that <see cref="TelecomState.Covers"/> says no tower reaches gets a no-signal badge floating above it. What is
/// drawn comes from the city's grid and towers (D8). A circle or marker that stays keeps its node. Nothing here collides
/// or takes the mouse (D5).
/// </summary>
public partial class TelecomOverlay : Node3D
{
    private const string MarkerModelPath = "res://assets/models/effects/marker_no_signal.glb";

    // D2: the circle's look; D-160: the badge's height.
    private static readonly Color CircleColour = Color.FromHtml("#7CC4E8");
    private const float DiscOpacity = 0.18f;
    private const float EdgeOpacity = 0.60f;
    private const float EdgeWidth = 0.4f;
    private const float DiscHeight = 0.05f;
    private const float EdgeHeight = 0.07f;
    private const int CircleSegments = 128;
    private const float MarkerHeight = 12f;

    private readonly Dictionary<GridCell, Node3D> _circles = new();
    private readonly Dictionary<GridCell, Node3D> _markers = new();
    private PackedScene? _markerModel;
    private StandardMaterial3D? _disc;
    private StandardMaterial3D? _edge;
    private readonly Dictionary<Material, Material> _billboards = new();

    /// <summary>D4: makes the overlay match the city's grid and towers as they stand now.</summary>
    public void Update(CityState city)
    {
        var telecom = city.Telecom;
        var towers = new HashSet<GridCell>(telecom.Towers);

        // D3, D8: houses on the grid that no tower reaches, only while there is a tower.
        var withoutSignal = new HashSet<GridCell>();
        if (towers.Count > 0)
        {
            foreach (var building in city.Grid.Buildings)
            {
                if (building.Type == BuildingType.Housing && !telecom.Covers(building.Cell.X, building.Cell.Z))
                {
                    withoutSignal.Add(building.Cell);
                }
            }
        }

        RemoveGone(_circles, towers);
        RemoveGone(_markers, withoutSignal);

        foreach (var tower in towers)
        {
            if (!_circles.ContainsKey(tower))
            {
                _circles[tower] = AddCircle(tower, (float)telecom.RadiusMetres);
            }
        }

        foreach (var house in withoutSignal)
        {
            if (!_markers.ContainsKey(house))
            {
                _markers[house] = AddMarker(house);
            }
        }
    }

    private void RemoveGone(Dictionary<GridCell, Node3D> nodes, HashSet<GridCell> standing)
    {
        var gone = new List<GridCell>();
        foreach (var (cell, node) in nodes)
        {
            if (!standing.Contains(cell))
            {
                RemoveChild(node);
                node.QueueFree();
                gone.Add(cell);
            }
        }

        foreach (var cell in gone)
        {
            nodes.Remove(cell);
        }
    }

    /// <summary>D2: the disc and its edge, centred on the tower cell's centre, just above the ground.</summary>
    private Node3D AddCircle(GridCell tower, float radius)
    {
        _disc ??= CircleMaterial(DiscOpacity, renderPriority: 0);
        _edge ??= CircleMaterial(EdgeOpacity, renderPriority: 1);

        var (x, z) = CityLayout.CellCentre(tower);
        var circle = new Node3D { Name = $"Circle_{tower.X}_{tower.Z}", Position = new Vector3((float)x, 0, (float)z) };
        circle.AddChild(Flat(Ring(0, radius), _disc, DiscHeight));
        circle.AddChild(Flat(Ring(radius - EdgeWidth, radius), _edge, EdgeHeight));
        AddChild(circle);
        return circle;
    }

    /// <summary>D3, D-160: the no-signal badge, its centre 12 m above the house cell's centre, always facing the camera.</summary>
    private Node3D AddMarker(GridCell house)
    {
        _markerModel ??= GD.Load<PackedScene>(MarkerModelPath);
        var marker = _markerModel.Instantiate<Node3D>();
        var (x, z) = CityLayout.CellCentre(house);
        marker.Position = new Vector3((float)x, MarkerHeight, (float)z);
        foreach (var child in marker.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            if (child is MeshInstance3D mesh)
            {
                MakeBillboard(mesh);
            }
        }

        AddChild(marker);
        return marker;
    }

    /// <summary>Each surface draws with a copy of its material that faces the camera; the copies are shared by every badge.</summary>
    private void MakeBillboard(MeshInstance3D mesh)
    {
        mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
        {
            if (mesh.Mesh.SurfaceGetMaterial(surface) is not BaseMaterial3D original)
            {
                continue;
            }

            if (!_billboards.TryGetValue(original, out var billboard))
            {
                var copy = (BaseMaterial3D)original.Duplicate();
                copy.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
                billboard = copy;
                _billboards[original] = billboard;
            }

            mesh.SetSurfaceOverrideMaterial(surface, billboard);
        }
    }

    internal static MeshInstance3D Flat(Mesh mesh, Material material, float height) => new()
    {
        Mesh = mesh,
        MaterialOverride = material,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        Position = new Vector3(0, height, 0),
    };

    /// <summary>A flat ring on the XZ plane between two radii, facing up; a disc when <paramref name="inner"/> is 0.</summary>
    internal static ArrayMesh Ring(float inner, float outer)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        for (var i = 0; i < CircleSegments; i++)
        {
            var a = Mathf.Tau * i / CircleSegments;
            var b = Mathf.Tau * (i + 1) / CircleSegments;
            var (ca, sa) = (Mathf.Cos(a), Mathf.Sin(a));
            var (cb, sb) = (Mathf.Cos(b), Mathf.Sin(b));
            Vector3 innerA = new(inner * ca, 0, inner * sa), innerB = new(inner * cb, 0, inner * sb);
            Vector3 outerA = new(outer * ca, 0, outer * sa), outerB = new(outer * cb, 0, outer * sb);
            tool.AddVertex(innerA);
            tool.AddVertex(outerB);
            tool.AddVertex(outerA);
            if (inner > 0)
            {
                tool.AddVertex(innerA);
                tool.AddVertex(innerB);
                tool.AddVertex(outerB);
            }
        }

        return tool.Commit();
    }

    private static StandardMaterial3D CircleMaterial(float opacity, int renderPriority) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        AlbedoColor = CircleColour with { A = opacity },
        RenderPriority = renderPriority,
    };
}
