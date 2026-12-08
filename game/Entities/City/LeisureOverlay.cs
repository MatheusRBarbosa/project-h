using System.Collections.Generic;
using Godot;
using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Entities;

/// <summary>
/// Spec 046 D2 to D4: draws the reach of every leisure place on the City stage, under %LeisureOverlay: a circle on the
/// ground (a soft leaf-green disc and a thin edge) of radius <see cref="LeisureState.RadiusMetres"/>, centred on the
/// place's cell. It follows the city's places, not the month's figures. A circle that stays keeps its node. Nothing here
/// collides or takes the mouse.
/// </summary>
public partial class LeisureOverlay : Node3D
{
    // D2: the circle's look and height, between the streets (at most 0.035 m) and Telecom's circles (0.05 m).
    private static readonly Color CircleColour = Color.FromHtml("#8CC976");
    private const float DiscOpacity = 0.18f;
    private const float EdgeOpacity = 0.60f;
    private const float EdgeWidth = 0.4f;
    private const float DiscHeight = 0.040f;
    private const float EdgeHeight = 0.041f;

    private readonly Dictionary<LeisureItem, Node3D> _circles = new();
    private StandardMaterial3D? _disc;
    private StandardMaterial3D? _edge;

    /// <summary>D3: makes the overlay match the city's leisure places as they stand now.</summary>
    public void Update(CityState city)
    {
        var leisure = city.Leisure;
        var standing = new HashSet<LeisureItem>(leisure.Items);

        var gone = new List<LeisureItem>();
        foreach (var (item, node) in _circles)
        {
            if (!standing.Contains(item))
            {
                RemoveChild(node);
                node.QueueFree();
                gone.Add(item);
            }
        }

        foreach (var item in gone)
        {
            _circles.Remove(item);
        }

        foreach (var item in standing)
        {
            if (!_circles.ContainsKey(item))
            {
                _circles[item] = AddCircle(item.Cell, (float)leisure.RadiusMetres(item.Type));
            }
        }
    }

    /// <summary>D2: the disc and its edge, centred on the place cell's centre, lying flat just above the streets.</summary>
    private Node3D AddCircle(GridCell cell, float radius)
    {
        _disc ??= CircleMaterial(DiscOpacity, renderPriority: 0);
        _edge ??= CircleMaterial(EdgeOpacity, renderPriority: 1);

        var (x, z) = CityLayout.CellCentre(cell);
        var circle = new Node3D { Name = $"Circle_{cell.X}_{cell.Z}", Position = new Vector3((float)x, 0, (float)z) };
        circle.AddChild(TelecomOverlay.Flat(TelecomOverlay.Ring(0, radius), _disc, DiscHeight));
        circle.AddChild(TelecomOverlay.Flat(TelecomOverlay.Ring(radius - EdgeWidth, radius), _edge, EdgeHeight));
        AddChild(circle);
        return circle;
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
