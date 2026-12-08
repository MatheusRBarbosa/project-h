using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 050 - Industry tiers: basic, intermediate and high-tech workshops form a chain, shops sell all three, and what is
// left over is exported per tier. The criteria about the game; the Scripting criteria are in IndustryTiers/,
// World/IndustryTierPlacementTests.cs and CodeAssistance/IndustryTiersCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-18 (on the City stage, Industry.expand(IndustryTier.INTERMEDIATE) and Industry.expand(IndustryTier.HIGH_TECH) in one
//   Run: budget 4750, two construction sites on (1, 2) and (-2, -2) within one frame, the 20 houses unchanged; 4.25 s later
//   building_workshop_processing.glb and building_workshop_hightech.glb at the same positions; after
//   contract(IndustryTier.INTERMEDIATE) nothing and no ruin on (1, 2), the high-tech workshop the same node), AC-19 (a new City
//   node's and both stages' IndustryIntermediateCount and IndustryHighTechCount 0; IndustryHighTechCount 2 in the inspector
//   gives buildings(HIGH_TECH) 2 and two sites within one frame, two high-tech workshops 4.25 s later), G2 (the two counts
//   right after IndustryBuildingCount in the Industry group, with its type and range; no inspector property for upper-tier
//   stock), AC-20's Modules panel part (G3: Industry's and Commercial's sections with the tier methods, the Economy section's
//   three export prices 50, 120 and 300) and the two models of "Assets needed" (within the lot, on the ground, origin at the
//   lot centre, 7.2 m and 9.5 m tall; no collision): IndustryTiersGameTests below (game/tests/godot/spec050_industry_tiers.gd).
// - Earlier Godot checks restated by this spec: spec 007 (PROPERTIES and WHOLE gain the two counts in the Industry group,
//   SECTION_TEXTS the three export prices in Economy, stock_of(tier) and sold(tier) in Commercial and Industry's tier methods,
//   VARIABLE_COUNT 15 for Economy, spec 006 AC-1's city the two counts at 0); spec 011 (VARIABLES, PROPERTIES, WHOLE, the texts
//   at 0 and of spec 006 AC-1's city gain the three export prices and the two counts) and spec 011 AC-6 (the editor alone
//   shows a new city's export prices 50, 120 and 300).
//
// What no test here judges (a person's check):
// - AC-18 / G1's look: on the City stage, the intermediate workshop reads as a small solarpunk factory hall (tanks or a
//   conveyor, solar panels) and the high-tech one as a clean plant (glass, light walls, green roof ringed in amber, a dome and
//   an antenna), each distinct from the basic workshop at a glance, inside its streets. Screenshots at verify, judged by the
//   user.

/// <summary>Spec 050 AC-18, AC-19, AC-20 (Modules panel), G2 and the models. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec050_industry_tiers.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class IndustryTiersGameTests
{
    private const string CheckScript = "res://tests/godot/spec050_industry_tiers.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC18_once_the_lines_have_run_the_budget_is_4750_and_two_sites_stand_at_20_0_40_and_minus_40_0_minus_40_with_the_20_houses() => Check();
    [Fact] public void AC18_once_the_lines_have_run_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC18_four_and_a_quarter_seconds_later_the_sites_are_an_intermediate_and_a_high_tech_workshop_at_the_same_positions() => Check();
    [Fact] public void AC18_after_contract_INTERMEDIATE_the_intermediate_workshop_is_gone_no_ruin_stands_and_the_high_tech_one_stays() => Check();
    [Fact] public void Assets_the_processing_workshop_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_the_high_tech_workshop_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() => Check();
    [Fact] public void Assets_no_CollisionObject3D_under_Buildings_once_both_workshops_stand() => Check();
    [Fact] public void AC19_a_new_City_node_has_IndustryIntermediateCount_0_and_IndustryHighTechCount_0() => Check();
    [Fact] public void AC19_the_sandbox_and_the_City_stage_load_with_both_counts_0() => Check();
    [Fact] public void AC19_IndustryHighTechCount_2_in_the_inspector_gives_buildings_HIGH_TECH_2_and_two_sites_within_one_frame() => Check();
    [Fact] public void AC19_four_and_a_quarter_seconds_later_the_two_sites_are_high_tech_workshops() => Check();
    [Fact] public void G2_the_two_counts_come_right_after_IndustryBuildingCount_in_the_Industry_group_with_its_type_and_range() => Check();
    [Fact] public void G2_no_inspector_property_holds_an_upper_tier_stock() => Check();
    [Fact] public void AC20_the_Industry_section_lists_its_variables_and_the_eight_methods_with_their_tier_parameter() => Check();
    [Fact] public void AC20_the_Commercial_section_lists_stock_of_tier_and_sold_tier_after_expand_and_contract() => Check();
    [Fact] public void AC20_the_Economy_section_shows_the_three_export_prices_50_120_300() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(IndustryTiersGameTests), CheckScript);

    [Fact]
    public void The_industry_tier_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
