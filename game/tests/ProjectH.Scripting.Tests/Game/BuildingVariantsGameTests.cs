using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 066 - Building variants facing their street: houses, shops, workshops and offices in three looks picked by their
// cell, and buildings turned to face a street of their block. The criteria about the game; the Scripting criteria AC-1 to
// AC-8 are in World/BuildingLookTests.cs.
//
// Where each criterion is checked:
// - AC-9 to AC-15 and AC-17 (on the City stage: the starting houses on (0, 0), (1, 0), (0, 1) and (-1, 2), their models and
//   yaws; every node under %Buildings at launch, also with every variant type, its cell's variant and facing; an office,
//   each workshop tier and a shop on (1, 2) as a site and then variant c, both with a yaw of 90; a house removed and put
//   back; the charred house on (2, -1) and rubble piles facing their street; a park on (6, 0) and a tower on (1, 2); dust
//   clouds and flame markers unturned; flame markers at the roof height of the variant shown) and the twelve models of
//   "Assets needed" (they exist, fit 13 x 13 m turned, centred, on the ground; the house roofs at about 5.84, 6.26 and
//   7.11 m): BuildingVariantsGameTests below (game/tests/godot/spec066_building_variants.gd).
// - AC-16 (the stage holds no Tuning number and no variant or facing rule of its own) is a review at verify; the test below
//   only checks that CityStage.cs reads BuildingLook at all.
// - AC-17's "street pieces, overlays and transport stops are unchanged": the existing checks of spec 062
//   (StreetLookGameTests: segments along X unturned, along Z turned 90, crossings unturned), spec 045 (TransportGameTests:
//   stops "not turned") and the overlay checks of specs 034, 037, 046 and 047 hold as written.
//
// Earlier Godot checks restated by this spec (F3: everything on a cell turns; V1, V2: the model is the cell's variant):
// - checks.gd gains look_model, is_look, look_yaw, expect_turned and roof_height_of, the spec's rules written out once;
// - spec027_city_stage_and_camera.gd: _expect_buildings and _node_at compare with the cell's variant and its yaw;
//   AC11_W2_every_child_of_Buildings_has_no_rotation_scale_1_and_stands_on_y_0 becomes
//   AC11_W2_every_child_of_Buildings_faces_its_street_at_scale_1_and_stands_on_y_0 (CityStageAndCameraTests);
// - spec033_administration.gd's _expect_kind_at and house counts, spec035's _houses, spec039's office count, spec040's
//   _count_of and house filter, spec042's _expect_house, spec049's _count_kinds: a house, shop, workshop or office is the
//   variant of its cell (every stage script from 035 to 056 inherits these);
// - spec053_streets.gd's _house_at and spec063's AC9 house match: the cell's house variant;
// - spec064_construction_site.gd: _expect_kind_at and _expect_all compare with the variant and the facing;
//   AC8_the_new_house_is_a_site_at_its_cell_centre_on_y_0_with_no_rotation_and_scale_1 becomes
//   AC8_the_new_house_is_a_site_at_its_cell_centre_on_y_0_facing_its_street_at_scale_1 (ConstructionSiteGameTests);
// - spec065_ruins_and_dust.gd: ruins and sites face their street ((0, 0): 180 degrees), dust clouds stay unturned;
//   AC13_..._charred_house_at_0_0_0_not_turned_scale_1 and AC14_..._rubble_pile_at_0_0_0_not_turned_scale_1 become
//   ..._facing_its_street_scale_1 (RuinsAndDustGameTests).
//
// What no test here judges (a person's check):
// - The look: the starting city no longer reads as copies of one house; b and c read as the same kind of building as a;
//   every front opens onto a street (doors and shop windows toward the street side the yaw names, the "front toward +Z"
//   of the models), the four cells of a block in a pinwheel. Screenshots at verify, judged by the user.

/// <summary>Spec 066 AC-9 to AC-15, AC-17 and the models. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec066_building_variants.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class BuildingVariantsGameTests
{
    private const string CheckScript = "res://tests/godot/spec066_building_variants.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC9_at_launch_the_house_on_0_0_is_building_house_small_with_a_yaw_of_180() => Check();
    [Fact] public void AC9_at_launch_the_house_on_1_0_is_building_house_small_b_with_a_yaw_of_90() => Check();
    [Fact] public void AC9_at_launch_the_house_on_0_1_is_building_house_small_c_with_a_yaw_of_270() => Check();
    [Fact] public void AC9_at_launch_the_house_on_minus1_2_at_minus20_0_40_is_building_house_small_with_a_yaw_of_90() => Check();
    [Fact] public void AC10_at_launch_every_node_under_Buildings_faces_its_street_and_is_its_cells_house_variant() => Check();
    [Fact] public void AC10_with_every_variant_type_at_launch_every_node_is_its_cells_variant_and_faces_its_street() => Check();
    [Fact] public void AC10_Assets_the_twelve_variant_models_exist_and_are_scenes() => Check();
    [Fact] public void AC10_Assets_every_variant_model_fits_13_x_13_m_centred_on_its_origin_with_its_bottom_on_y_0() => Check();
    [Fact] public void AC11_right_after_Offices_expand_a_site_stands_on_1_2_with_a_yaw_of_90() => Check();
    [Fact] public void AC11_after_its_4_seconds_the_office_on_1_2_is_building_office_c_with_a_yaw_of_90() => Check();
    [Fact] public void AC12_Industry_expand_HIGH_TECH_ends_as_building_workshop_hightech_c_on_1_2_with_a_yaw_of_90() => Check();
    [Fact] public void AC12_Industry_expand_INTERMEDIATE_ends_as_building_workshop_processing_c_on_1_2_with_a_yaw_of_90() => Check();
    [Fact] public void AC12_Industry_expand_ends_as_building_workshop_small_c_on_1_2_with_a_yaw_of_90() => Check();
    [Fact] public void AC12_Commercial_expand_ends_as_building_shop_small_c_on_1_2_with_a_yaw_of_90() => Check();
    [Fact] public void AC13_a_house_removed_by_Housing_contract_and_placed_back_by_Housing_expand_shows_the_same_variant_and_yaw() => Check();
    [Fact] public void AC14_when_the_house_on_2_minus1_burns_down_its_charred_house_stands_on_40_0_minus20_with_a_yaw_of_270() => Check();
    [Fact] public void AC14_the_rubble_pile_of_the_collapsed_house_on_0_0_has_a_yaw_of_180() => Check();
    [Fact] public void AC14_after_an_earthquake_on_the_starting_city_every_rubble_pile_under_Ruins_faces_its_street() => Check();
    [Fact] public void AC15_the_park_of_Leisure_build_PARK_6_0_stands_on_120_0_0_with_a_yaw_of_180_as_a_site_and_as_a_park() => Check();
    [Fact] public void AC15_the_tower_of_a_first_Telecom_expand_stands_on_1_2_with_a_yaw_of_90_as_a_site_and_as_a_tower() => Check();
    [Fact] public void AC17_the_dust_cloud_over_the_collapse_on_0_0_keeps_a_yaw_of_0() => Check();
    [Fact] public void AC17_flame_markers_keep_a_yaw_of_0_whatever_their_cells_facing() => Check();
    [Fact] public void AC17_F6_the_flame_marker_on_1_0_variant_b_has_its_base_at_about_6_26_m() => Check();
    [Fact] public void AC17_F6_the_flame_marker_on_0_1_variant_c_has_its_base_at_about_7_11_m() => Check();
    [Fact] public void AC17_F6_the_flame_marker_on_0_0_variant_a_has_its_base_at_about_5_84_m() => Check();
    [Fact] public void AC17_Assets_F6_the_roof_heights_of_the_house_variants_are_about_5_84_6_26_and_7_11_m() => Check();

    /// <summary>
    /// AC-16, the part a test can see: "The Godot side holds only the model paths and reads the variant and the yaw from
    /// BuildingLook." CityStage.cs names BuildingLook's VariantOf and its facing (FacingOf, YawDegrees). That it holds no
    /// rule of its own is checked by review.
    /// </summary>
    [Fact]
    public void AC16_CityStage_cs_reads_the_variant_and_the_yaw_from_BuildingLook()
    {
        var code = File.ReadAllText(GameFiles.PathOf("Stages/City/CityStage.cs"));
        Assert.Contains("BuildingLook.VariantOf", code, StringComparison.Ordinal);
        Assert.Contains("BuildingLook.FacingOf", code, StringComparison.Ordinal);
        Assert.Contains("BuildingLook.YawDegrees", code, StringComparison.Ordinal);
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(BuildingVariantsGameTests), CheckScript);

    [Fact]
    public void The_building_variant_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
