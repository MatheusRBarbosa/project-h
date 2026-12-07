using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 063 - Clear-midday light: sun, fill light and sky gradient, a Lime ground, and the terrain's water and hills
// around the grid. Look only: nothing in game/Scripting/ changes (F1), so every criterion is a City-stage check.
//
// Where each criterion is checked:
// - AC-1 to AC-9 and the settings half of AC-10 (C4, no sun disc): MiddayLightAndTerrainTests below
//   (game/tests/godot/spec063_midday_light_and_terrain.gd).
// - The model file itself: AC1_the_terrain_model_exists_under_assets_models_terrain below.
// - F2: spec 027 and 053's checks on %Ground (size, top at y = 0, cell lines) and %Sun (shadows on) still hold and are
//   unchanged (CityStageAndCameraTests, StreetsStageTests). None of them checked the ground's colours, the sun's colour
//   or angle, or the sky (spec 027 left those to its look criterion AC-29), so no earlier test is restated.
//
// What no test here judges (AC-10, checked by the user): three 1920 x 1080 screenshots saved by the qa-agent at verify:
// the starting city at the start camera; the whole map (focus (0, 0), yaw 45, pitch 50, distance 700); a low view of the
// river (focus (0, -410), yaw 0, pitch 20, distance 300). In them: a clear midday; Cream walls not clipped to white;
// shaded sides and shadows blue-tinted, never black or grey, and buildings casting visible shadows at the start camera;
// a blue gradient sky with no sun disc; the grid and the terrain's core one Lime ground with no seam, step or flicker
// where the hills begin; cell lines inside the grid only; the river and lake reading as water with lily pads; past the
// cut edge, the map floating on the light-blue sky.

/// <summary>Spec 063. Every Godot test is one check of <c>game/tests/godot/spec063_midday_light_and_terrain.gd</c>, with the same name.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class MiddayLightAndTerrainTests
{
    private const string CheckScript = "res://tests/godot/spec063_midday_light_and_terrain.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    /// <summary>A1, Contract: the terrain model (3D 30, 3D 33) is in the project.</summary>
    [Fact]
    public void AC1_the_terrain_model_exists_under_assets_models_terrain()
        => Assert.True(File.Exists(GameFiles.PathOf("assets/models/terrain/terrain_world.glb")),
            "game/assets/models/terrain/terrain_world.glb does not exist (spec 063 Contract: res://assets/models/terrain/terrain_world.glb).");

    [Fact] public void AC1_the_terrain_model_loads_as_a_scene() => Check();
    [Fact] public void AC1_Terrain_is_a_scene_unique_instance_of_terrain_world_glb() => Check();
    [Fact] public void AC1_Terrain_stands_at_0_minus_0_02_0_not_turned_with_scale_1() => Check();
    [Fact] public void AC1_the_box_of_all_Terrain_meshes_spans_minus_540_to_540_bottom_minus_34_top_below_50() => Check();
    [Fact] public void AC2_every_Terrain_vertex_within_420_on_X_and_Z_is_at_y_minus_0_02() => Check();
    [Fact] public void AC2_every_Terrain_triangle_within_420_samples_the_Lime_swatch_B4C97A() => Check();
    [Fact] public void AC2_the_Lime_of_the_terrain_core_is_Grounds_ground_colour() => Check();
    [Fact] public void AC3_no_CollisionObject3D_under_Terrain() => Check();
    [Fact] public void AC3_no_material_override_or_surface_override_material_on_any_Terrain_mesh() => Check();
    [Fact] public void AC4_Ground_is_still_the_860_by_860_shader_plane_with_its_top_at_y_0() => Check();
    [Fact] public void AC4_Ground_cell_size_20_half_extent_410_line_width_0_2() => Check();
    [Fact] public void AC4_Ground_ground_colour_is_Lime_B4C97A() => Check();
    [Fact] public void AC4_Ground_line_colour_is_A2B56E() => Check();
    [Fact] public void AC5_Sun_is_a_DirectionalLight3D_with_shadows_on() => Check();
    [Fact] public void AC5_Sun_colour_is_FFFAF2() => Check();
    [Fact] public void AC5_Sun_shines_along_0_407_minus_0_914_0_from_66_degrees_above_the_horizon_from_minus_X() => Check();
    [Fact] public void AC5_Sun_shadows_reach_at_least_400_m() => Check();
    [Fact] public void AC6_FillLight_is_a_DirectionalLight3D_with_shadows_off() => Check();
    [Fact] public void AC6_FillLight_colour_is_BCD3EE() => Check();
    [Fact] public void AC6_FillLight_shines_along_minus_0_579_minus_0_574_0_579_from_35_degrees_from_plus_X_minus_Z() => Check();
    [Fact] public void AC6_FillLight_energy_is_above_0_and_below_the_Suns() => Check();
    [Fact] public void AC7_the_background_is_a_sky_with_a_ProceduralSkyMaterial() => Check();
    [Fact] public void AC7_sky_top_3F8FD6_horizons_A9D4F4_ground_bottom_E4F3FC() => Check();
    [Fact] public void AC8_ambient_light_is_the_colour_C6DAF0_with_energy_above_0() => Check();
    [Fact] public void AC8_fog_and_volumetric_fog_are_off() => Check();
    [Fact] public void AC9_by_the_first_frame_Buildings_holds_the_20_houses_at_their_spec_053_cells() => Check();
    [Fact] public void AC9_by_the_first_frame_Streets_holds_44_segment_and_15_crossing_pieces() => Check();
    [Fact] public void AC9_the_camera_starts_at_focus_0_0_yaw_45_pitch_50_distance_170() => Check();
    [Fact] public void AC9_the_stage_has_no_other_node_named_Terrain_or_FillLight() => Check();
    [Fact] public void AC9_the_sandbox_has_no_Terrain_and_no_FillLight() => Check();
    [Fact] public void AC10_C4_neither_light_draws_a_sun_disc_in_the_sky() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(MiddayLightAndTerrainTests), CheckScript);

    /// <summary>The run of the checks prints no script error: a script error would end a check without a clear result.</summary>
    [Fact]
    public void The_midday_light_and_terrain_checks_print_no_script_error()
    {
        var checks = GodotChecks.Of(CheckScript);
        var scriptErrors = checks.Output.Where(line => line.Contains("SCRIPT ERROR", StringComparison.Ordinal)).ToArray();
        Assert.True(scriptErrors.Length == 0, $"{CheckScript} printed script errors:\n  {string.Join("\n  ", scriptErrors)}\n\n{checks.Describe()}");
    }
}
