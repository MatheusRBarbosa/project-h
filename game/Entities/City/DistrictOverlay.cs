using System.Collections.Generic;
using Godot;
using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Entities;

/// <summary>
/// Spec 034: draws the city's districts on the ground, under %DistrictOverlay. Each district gets a tint over its area,
/// four border strips inside it and its name floating above; where and in which colour comes from
/// <see cref="DistrictLayout"/>. A district that stays keeps its nodes; only its colour follows its zones (C1). Nothing
/// here collides or takes the mouse (D1).
/// </summary>
public partial class DistrictOverlay : Node3D
{
    private const string FontPath = "res://assets/fonts/inter/Inter-SemiBold.ttf";

    // B4: text size font_size x pixel_size = 5 m; 64 x 0.078125 is exactly 5.
    private const int LabelFontSize = 64;
    private const float LabelPixelSize = (float)(5.0 / LabelFontSize);
    private const int LabelOutlineSize = 12;
    private static readonly Color OutlineColour = Color.FromHtml("#1D1D1F");

    private readonly Dictionary<District, Drawn> _drawn = new();
    private Font? _font;

    private sealed record Drawn(string Colour, StandardMaterial3D Tint, StandardMaterial3D Border, List<Node3D> Nodes);

    /// <summary>C1: makes the overlay match the city's current districts.</summary>
    public void Update(AdministrationState administration)
    {
        var current = new HashSet<District>(administration.Districts);
        foreach (var (district, drawn) in new List<KeyValuePair<District, Drawn>>(_drawn))
        {
            if (current.Contains(district))
            {
                continue;
            }

            foreach (var node in drawn.Nodes)
            {
                RemoveChild(node);
                node.QueueFree();
            }

            _drawn.Remove(district);
        }

        foreach (var district in administration.Districts)
        {
            var colour = DistrictLayout.TintColour(district);
            if (!_drawn.TryGetValue(district, out var drawn))
            {
                _drawn[district] = Draw(district, colour);
            }
            else if (drawn.Colour != colour)
            {
                SetColour(drawn.Tint, colour, DistrictLayout.TintOpacity);
                SetColour(drawn.Border, colour, DistrictLayout.BorderOpacity);
                _drawn[district] = drawn with { Colour = colour };
            }
        }
    }

    private Drawn Draw(District district, string colour)
    {
        var (minX, minZ, maxX, maxZ) = DistrictLayout.Area(district);
        var w = DistrictLayout.BorderWidth;
        var tint = Material(colour, DistrictLayout.TintOpacity, renderPriority: 0);
        var border = Material(colour, DistrictLayout.BorderOpacity, renderPriority: 1);
        var nodes = new List<Node3D>
        {
            // B1: the tint over the whole area.
            Flat(minX, minZ, maxX, maxZ, DistrictLayout.TintHeight, tint),
            // B2: the strips along X run the full width; those along Z run between them.
            Flat(minX, minZ, maxX, minZ + w, DistrictLayout.BorderHeight, border),
            Flat(minX, maxZ - w, maxX, maxZ, DistrictLayout.BorderHeight, border),
            Flat(minX, minZ + w, minX + w, maxZ - w, DistrictLayout.BorderHeight, border),
            Flat(maxX - w, minZ + w, maxX, maxZ - w, DistrictLayout.BorderHeight, border),
            NameLabel(district),
        };

        foreach (var node in nodes)
        {
            AddChild(node);
        }

        return new Drawn(colour, tint, border, nodes);
    }

    private static MeshInstance3D Flat(double minX, double minZ, double maxX, double maxZ, double height, Material material)
    {
        return new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2((float)(maxX - minX), (float)(maxZ - minZ)) },
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3((float)((minX + maxX) / 2), (float)height, (float)((minZ + maxZ) / 2)),
        };
    }

    private Label3D NameLabel(District district)
    {
        _font ??= GD.Load<Font>(FontPath);
        var (x, z) = DistrictLayout.LabelPoint(district);
        return new Label3D
        {
            Text = district.Name,
            Font = _font,
            FontSize = LabelFontSize,
            PixelSize = LabelPixelSize,
            Modulate = Colors.White,
            OutlineSize = LabelOutlineSize,
            OutlineModulate = OutlineColour,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3((float)x, (float)DistrictLayout.LabelHeight, (float)z),
        };
    }

    private static StandardMaterial3D Material(string colour, double opacity, int renderPriority)
    {
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            RenderPriority = renderPriority,
        };
        SetColour(material, colour, opacity);
        return material;
    }

    private static void SetColour(StandardMaterial3D material, string colour, double opacity)
        => material.AlbedoColor = Color.FromHtml(colour) with { A = (float)opacity };
}
