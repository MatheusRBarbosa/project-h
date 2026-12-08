using System.Collections.Generic;
using Godot;
using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Entities;

/// <summary>
/// Spec 045 D1 to D4: draws the city's bus and metro lines on the City stage, under %TransportOverlay: one stop model per
/// corner and mode, and one flat opaque strip per line with at least 2 stops. Where everything goes comes from
/// <see cref="TransportMap"/>; this node only makes the nodes. It redraws when the lines change. Nothing here collides or
/// takes the mouse.
/// </summary>
public partial class TransportOverlay : Node3D
{
    private const string BusStopModelPath = "res://assets/models/transport/transport_bus_stop.glb";
    private const string MetroStationModelPath = "res://assets/models/transport/transport_metro_station.glb";

    private readonly Dictionary<int, StandardMaterial3D> _materials = new();
    private PackedScene? _busStop;
    private PackedScene? _metroStation;
    private TransportState? _drawnState;
    private int _drawnVersion = -1;

    /// <summary>D3: makes the overlay match the city's lines as they stand now.</summary>
    public void Update(CityState city)
    {
        var transport = city.Transport;
        if (ReferenceEquals(transport, _drawnState) && transport.Version == _drawnVersion)
        {
            return;
        }

        _drawnState = transport;
        _drawnVersion = transport.Version;

        foreach (var child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        foreach (var strip in TransportMap.Strips(transport))
        {
            AddChild(Strip(strip));
        }

        foreach (var stop in TransportMap.StopModels(transport))
        {
            AddChild(StopModel(stop));
        }
    }

    /// <summary>D1: the model's own node, at scale 1, turned about the vertical axis; nothing inside it is moved.</summary>
    private Node3D StopModel(TransportStopModel stop)
    {
        var scene = stop.Mode == TransportMode.Metro
            ? _metroStation ??= GD.Load<PackedScene>(MetroStationModelPath)
            : _busStop ??= GD.Load<PackedScene>(BusStopModelPath);
        var model = scene.Instantiate<Node3D>();
        model.Position = new Vector3((float)stop.X, 0, (float)stop.Z);
        model.RotationDegrees = new Vector3(0, (float)stop.YawDegrees, 0);
        return model;
    }

    /// <summary>D2: the strip's rectangles as one flat mesh, facing up, at the strip's height.</summary>
    private MeshInstance3D Strip(TransportStrip strip)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        foreach (var rect in strip.Rects)
        {
            Vector3 a = new((float)rect.MinX, 0, (float)rect.MinZ), b = new((float)rect.MaxX, 0, (float)rect.MinZ);
            Vector3 c = new((float)rect.MaxX, 0, (float)rect.MaxZ), d = new((float)rect.MinX, 0, (float)rect.MaxZ);
            tool.AddVertex(a);
            tool.AddVertex(b);
            tool.AddVertex(c);
            tool.AddVertex(a);
            tool.AddVertex(c);
            tool.AddVertex(d);
        }

        return new MeshInstance3D
        {
            Name = $"Strip_{strip.LineName.ValidateNodeName()}",
            Mesh = tool.Commit(),
            MaterialOverride = Material(strip.ColourIndex),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3(0, (float)strip.Height, 0),
        };
    }

    /// <summary>D2: an opaque material in the palette colour, shared by every strip of that colour.</summary>
    private StandardMaterial3D Material(int colourIndex)
    {
        if (!_materials.TryGetValue(colourIndex, out var material))
        {
            material = new StandardMaterial3D
            {
                AlbedoColor = Color.FromHtml(TransportMap.Palette[colourIndex]),
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                Roughness = 1,
            };
            _materials[colourIndex] = material;
        }

        return material;
    }
}
