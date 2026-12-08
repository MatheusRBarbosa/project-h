extends "res://tests/godot/spec049_natural_events.gd"
## Spec 050 - Industry tiers: basic, intermediate and high-tech workshops form a chain, shops sell all three, and what is
## left over is exported per tier. The criteria about the game: AC-18 (on the City stage, Industry.expand of an
## intermediate and of a high-tech workshop in the same frame show two construction sites on the cells chosen as for a
## workshop, then the two new models; contract(IndustryTier.INTERMEDIATE) leaves nothing and no ruin on its cell), AC-19
## (the City node's IndustryIntermediateCount and IndustryHighTechCount, 0 on both stages; set to 2 in the inspector, two
## high-tech workshops appear), G2 (the two counts right after IndustryBuildingCount in the Industry group; no inspector
## property for upper-tier stock), AC-20's Modules panel part (G3: the new methods with their tier parameter and the three
## Economy variables) and the two models of "Assets needed". The Scripting criteria are in game/tests/ProjectH.Scripting.Tests
## (IndustryTiers/, World/IndustryTierPlacementTests.cs, CodeAssistance/IndustryTiersCodeAssistTests.cs).
##
## This script extends spec 049's checks for their City-stage helpers and, through them, those of specs 048 to 007
## (_stage_node, _frame, _pass, _expect_kind_at, _node_at, _houses, _expect_same_houses, _count_of, _expect_budget,
## _expect_model_on_its_lot, _stage_editor, _run_quiet, _cell, _new_city, _expect_number, _exported, _exported_by_name,
## _section, _unfold, _texts_in, _value_next_to, _refresh, _panel_at_zero, _open_sandbox, _strings, SECTION_TEXTS, SITE,
## SITE_SECONDS, FRAME). Like them, it runs only its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20 cells of the fill order,
##   a budget of 10000, no workshop; "run in the same frame" is one Run of a main.ai holding both lines (run_once), so the
##   two workshops are placed by one sync: the intermediate one first (G1), on the 21st cell of the fill order, (1, 2), at
##   (20, 0, 40), the high-tech one on the 22nd, (-2, -2), at (-40, 0, -40), the cells a first and second workshop take
##   (spec 048's checks place the attraction and the hotel there the same way);
## - "within one frame" is one frame of the stage (0.25 s) after the Run or after the inspector change; "once their 4 seconds
##   of real time have passed (checked 4.25 s later)" is 17 frames of 0.25 s (spec 064);
## - "in the inspector" is setting the property on %City; "a new City node" is a node made from CityNode.cs;
## - "no ruin stands on its cell" (spec 065 R3): %Ruins has no child.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec050_industry_tiers.gd

const PROCESSING := "res://assets/models/buildings/building_workshop_processing.glb"
const HIGH_TECH := "res://assets/models/buildings/building_workshop_hightech.glb"

## G1: the 21st and 22nd cells of the fill order, the first free cells with the starting 20 houses.
const FIRST_CELL := Vector2i(1, 2)
const SECOND_CELL := Vector2i(-2, -2)

## "Assets needed": 12.8 x 12.8 x 7.2 m and 12.8 x 12.8 x 9.5 m including their lots (the model notes).
const PROCESSING_HEIGHT := 7.2
const HIGH_TECH_HEIGHT := 9.5

const BUILD_TIERS := "import Industry\nIndustry.expand(IndustryTier.INTERMEDIATE)\nIndustry.expand(IndustryTier.HIGH_TECH)"
const CONTRACT_INTERMEDIATE := "import Industry\nIndustry.contract(IndustryTier.INTERMEDIATE)"

## Table D (D-127): what the two workshops cost, 2250 + 3000, from the starting budget of 10000.
const BUDGET_AFTER_BUILD := 4750.0

const TIER_CHECKS: Array[String] = [
	"AC18_once_the_lines_have_run_the_budget_is_4750_and_two_sites_stand_at_20_0_40_and_minus_40_0_minus_40_with_the_20_houses",
	"AC18_once_the_lines_have_run_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC18_four_and_a_quarter_seconds_later_the_sites_are_an_intermediate_and_a_high_tech_workshop_at_the_same_positions",
	"AC18_after_contract_INTERMEDIATE_the_intermediate_workshop_is_gone_no_ruin_stands_and_the_high_tech_one_stays",
	"Assets_the_processing_workshop_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_the_high_tech_workshop_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_no_CollisionObject3D_under_Buildings_once_both_workshops_stand",
	"AC19_a_new_City_node_has_IndustryIntermediateCount_0_and_IndustryHighTechCount_0",
	"AC19_the_sandbox_and_the_City_stage_load_with_both_counts_0",
	"AC19_IndustryHighTechCount_2_in_the_inspector_gives_buildings_HIGH_TECH_2_and_two_sites_within_one_frame",
	"AC19_four_and_a_quarter_seconds_later_the_two_sites_are_high_tech_workshops",
	"G2_the_two_counts_come_right_after_IndustryBuildingCount_in_the_Industry_group_with_its_type_and_range",
	"G2_no_inspector_property_holds_an_upper_tier_stock",
	"AC20_the_Industry_section_lists_its_variables_and_the_eight_methods_with_their_tier_parameter",
	"AC20_the_Commercial_section_lists_stock_of_tier_and_sold_tier_after_expand_and_contract",
	"AC20_the_Economy_section_shows_the_three_export_prices_50_120_300",
]


func _run_all() -> void:
	await process_frame
	for check in TIER_CHECKS:
		_problems = PackedStringArray()
		use_default_window_size()
		print("##BEGIN|%s" % check)
		call(check)
		_report(check)
		for child in root.get_children():
			child.queue_free()
		await process_frame
		_delete_check_folders()
	if _check_folders_root != "":
		DirAccess.remove_absolute(_check_folders_root)
		DirAccess.remove_absolute(_check_folders_root.get_base_dir())
	print("##DONE|%d|%d" % [_ran, _failed])
	quit(1 if _failed > 0 else 0)


# --- AC-18: an intermediate and a high-tech workshop on the City stage ----------------------------------------

func AC18_once_the_lines_have_run_the_budget_is_4750_and_two_sites_stand_at_20_0_40_and_minus_40_0_minus_40_with_the_20_houses() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, BUILD_TIERS, "AC-18"):
		return
	_frame(stage)
	_expect_budget(city, BUDGET_AFTER_BUILD, "once Industry.expand(INTERMEDIATE) and Industry.expand(HIGH_TECH) have run")
	_expect_kind_at(buildings, _cell(FIRST_CELL), SITE, "One frame after the Run, at the intermediate workshop's cell (1, 2)")
	_expect_kind_at(buildings, _cell(SECOND_CELL), SITE, "One frame after the Run, at the high-tech workshop's cell (-2, -2)")
	expect_eq(_count_of(buildings, SITE), 2, "Construction sites in %Buildings one frame after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings one frame after the Run")
	expect_eq(_live(buildings).size(), 22, "Nodes in %Buildings one frame after the Run (the 20 houses and the two sites)")


func AC18_once_the_lines_have_run_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, BUILD_TIERS, "AC-18"):
		return
	_frame(stage)
	_expect_same_houses(before, "one frame after Industry.expand(INTERMEDIATE) and Industry.expand(HIGH_TECH) have run")


func AC18_four_and_a_quarter_seconds_later_the_sites_are_an_intermediate_and_a_high_tech_workshop_at_the_same_positions() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, BUILD_TIERS, "AC-18"):
		return
	_frame(stage)
	if not _expect_kind_at(buildings, _cell(FIRST_CELL), SITE, "Setup: one frame after the Run, at (1, 2)"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(FIRST_CELL), PROCESSING, "4.25 s after the Run, at (20, 0, 40)")
	_expect_kind_at(buildings, _cell(SECOND_CELL), HIGH_TECH, "4.25 s after the Run, at (-40, 0, -40)")
	expect_eq(_count_of(buildings, PROCESSING), 1, "building_workshop_processing.glb models in %Buildings 4.25 s after the Run")
	expect_eq(_count_of(buildings, HIGH_TECH), 1, "building_workshop_hightech.glb models in %Buildings 4.25 s after the Run")
	expect_eq(_count_of(buildings, SITE), 0, "Construction sites in %Buildings 4.25 s after the Run")
	expect_eq(_live(buildings).size(), 22, "Buildings in %Buildings 4.25 s after the Run (the 20 houses and the two workshops)")


func AC18_after_contract_INTERMEDIATE_the_intermediate_workshop_is_gone_no_ruin_stands_and_the_high_tech_one_stays() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var ruins := _stage_node(stage, "Ruins")
	if buildings == null or ruins == null:
		return
	if not _run_quiet(stage, BUILD_TIERS, "AC-18"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(FIRST_CELL), PROCESSING, "Setup: 4.25 s after the Run, at (1, 2)"):
		return
	var high_tech := _node_at(buildings, _cell(SECOND_CELL))
	if not _run_quiet(stage, CONTRACT_INTERMEDIATE, "AC-18 contract"):
		return
	_frame(stage)
	var left := _node_at(buildings, _cell(FIRST_CELL))
	expect(left == null, "One frame after Industry.contract(IndustryTier.INTERMEDIATE), %s still stands at (20, 0, 40)." % (left.scene_file_path.get_file() if left != null else ""))
	expect_eq(_live(ruins).size(), 0, "Children of %Ruins one frame after Industry.contract(IndustryTier.INTERMEDIATE) (spec 065 R3: no ruin)")
	_expect_kind_at(buildings, _cell(SECOND_CELL), HIGH_TECH, "One frame after Industry.contract(IndustryTier.INTERMEDIATE), at (-40, 0, -40)")
	expect(high_tech != null and _node_at(buildings, _cell(SECOND_CELL)) == high_tech,
			"The high-tech workshop at (-40, 0, -40) is not the same node after Industry.contract(IndustryTier.INTERMEDIATE).")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings after Industry.contract(IndustryTier.INTERMEDIATE)")


# --- Assets needed: the models ---------------------------------------------------------------------------------

## Within its 13 x 13 m lot, standing on the ground, origin at the lot centre, 7.2 m tall (the model note). Its look is the
## user's to judge.
func Assets_the_processing_workshop_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(PROCESSING, PROCESSING_HEIGHT)


## Within its 13 x 13 m lot, standing on the ground, origin at the lot centre, 9.5 m tall (the model note).
func Assets_the_high_tech_workshop_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(HIGH_TECH, HIGH_TECH_HEIGHT)


func Assets_no_CollisionObject3D_under_Buildings_once_both_workshops_stand() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, BUILD_TIERS, "Assets"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(FIRST_CELL), PROCESSING, "Setup: 4.25 s after the Run"):
		return
	if not _expect_kind_at(buildings, _cell(SECOND_CELL), HIGH_TECH, "Setup: 4.25 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


# --- AC-19: the City node ----------------------------------------------------------------------------------------

func AC19_a_new_City_node_has_IndustryIntermediateCount_0_and_IndustryHighTechCount_0() -> void:
	var city := _new_city()
	if city == null:
		return
	_expect_number(city, "IndustryIntermediateCount", 0, TYPE_INT, "a City node made from its script")
	_expect_number(city, "IndustryHighTechCount", 0, TYPE_INT, "a City node made from its script")
	city.free()


func AC19_the_sandbox_and_the_City_stage_load_with_both_counts_0() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		_expect_number(city, "IndustryIntermediateCount", 0, TYPE_INT, "%%City of %s as loaded" % holder.scene_file_path)
		_expect_number(city, "IndustryHighTechCount", 0, TYPE_INT, "%%City of %s as loaded" % holder.scene_file_path)


func AC19_IndustryHighTechCount_2_in_the_inspector_gives_buildings_HIGH_TECH_2_and_two_sites_within_one_frame() -> void:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	var buildings := _stage_node(stage, "Buildings")
	var editor := _stage_editor(stage)
	if city == null or buildings == null or editor == null:
		return
	if not "IndustryHighTechCount" in city:
		problem("%City has no property IndustryHighTechCount.")
		return
	city.set("IndustryHighTechCount", 2)
	_frame(stage)
	expect_eq(run_once(editor, "import Industry\nprint(Industry.buildings(IndustryTier.HIGH_TECH))"), ["2"] as Array[String],
			"What a Run of print(Industry.buildings(IndustryTier.HIGH_TECH)) printed one frame after %City.IndustryHighTechCount = 2")
	_expect_kind_at(buildings, _cell(FIRST_CELL), SITE, "One frame after %City.IndustryHighTechCount = 2, at (20, 0, 40)")
	_expect_kind_at(buildings, _cell(SECOND_CELL), SITE, "One frame after %City.IndustryHighTechCount = 2, at (-40, 0, -40)")
	expect_eq(_count_of(buildings, SITE), 2, "Construction sites in %Buildings one frame after %City.IndustryHighTechCount = 2")


func AC19_four_and_a_quarter_seconds_later_the_two_sites_are_high_tech_workshops() -> void:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	var buildings := _stage_node(stage, "Buildings")
	if city == null or buildings == null:
		return
	if not "IndustryHighTechCount" in city:
		problem("%City has no property IndustryHighTechCount.")
		return
	city.set("IndustryHighTechCount", 2)
	_frame(stage)
	if not _expect_kind_at(buildings, _cell(FIRST_CELL), SITE, "Setup: one frame after %City.IndustryHighTechCount = 2, at (20, 0, 40)"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(FIRST_CELL), HIGH_TECH, "4.25 s after %City.IndustryHighTechCount = 2, at (20, 0, 40)")
	_expect_kind_at(buildings, _cell(SECOND_CELL), HIGH_TECH, "4.25 s after %City.IndustryHighTechCount = 2, at (-40, 0, -40)")
	expect_eq(_count_of(buildings, HIGH_TECH), 2, "building_workshop_hightech.glb models in %Buildings 4.25 s later")
	expect_eq(_count_of(buildings, SITE), 0, "Construction sites in %Buildings 4.25 s later")


# --- G2: the inspector ---------------------------------------------------------------------------------------------

## G2: "in the inspector's Industry group right after IndustryBuildingCount, in that order, so the properties after them keep
## their places (spec 016 AC-21)", whole counts like IndustryBuildingCount.
func G2_the_two_counts_come_right_after_IndustryBuildingCount_in_the_Industry_group_with_its_type_and_range() -> void:
	var city := _new_city()
	if city == null:
		return
	var names: Array[String] = []
	for property: Dictionary in _exported(city):
		names.append(property["name"])
	var basic := names.find("IndustryBuildingCount")
	expect(basic >= 0 and basic + 2 < names.size()
			and names[basic + 1] == "IndustryIntermediateCount" and names[basic + 2] == "IndustryHighTechCount",
			"The inspector properties of %%City are %s: IndustryIntermediateCount and IndustryHighTechCount do not come right after IndustryBuildingCount." % [names])
	var exported := _exported_by_name(city)
	if not exported.has("IndustryBuildingCount"):
		problem("%City does not export IndustryBuildingCount.")
		city.free()
		return
	var theirs: Dictionary = exported["IndustryBuildingCount"]
	for name in ["IndustryIntermediateCount", "IndustryHighTechCount"]:
		if not exported.has(name):
			problem("%%City does not export %s." % name)
			continue
		var mine: Dictionary = exported[name]
		expect_eq(mine["group"], "Industry", "The inspector group of %%City.%s" % name)
		expect_eq(mine["type"], theirs["type"], "The type of %%City.%s (that of IndustryBuildingCount)" % name)
		expect_eq(mine["hint"], theirs["hint"], "The hint of %%City.%s (that of IndustryBuildingCount)" % name)
		expect_eq(mine["hint_string"], theirs["hint_string"], "The hint string (range) of %%City.%s (that of IndustryBuildingCount)" % name)
	city.free()


## G2: "Upper-tier stock has no inspector property": Commercial's only stock property is CommercialStock.
func G2_no_inspector_property_holds_an_upper_tier_stock() -> void:
	var city := _new_city()
	if city == null:
		return
	for property: Dictionary in _exported(city):
		var name: String = property["name"]
		if name.contains("Stock") and name != "CommercialStock":
			problem("%%City exports the inspector property %s." % name)
	city.free()


# --- AC-20: the Modules panel --------------------------------------------------------------------------------------

## G3: "The Modules panel lists the new methods of Industry ... The panel ... name[s] the parameter tier", with every exported
## value 0 (spec 007 AC-14).
func AC20_the_Industry_section_lists_its_variables_and_the_eight_methods_with_their_tier_parameter() -> void:
	_expect_section("Industry")


func AC20_the_Commercial_section_lists_stock_of_tier_and_sold_tier_after_expand_and_contract() -> void:
	_expect_section("Commercial")


## G3, A5: "the three Economy variables", which no inspector property holds, so a new city's prices: 50, 120 and 300.
func AC20_the_Economy_section_shows_the_three_export_prices_50_120_300() -> void:
	var stage := open_city_stage()
	var panel := _unique(_stage_editor(stage), "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Economy")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Economy", "basic_export_price"), "50", "Economy: the value next to basic_export_price at launch")
	expect_eq(_value_next_to(panel, "Economy", "intermediate_export_price"), "120", "Economy: the value next to intermediate_export_price at launch")
	expect_eq(_value_next_to(panel, "Economy", "high_tech_export_price"), "300", "Economy: the value next to high_tech_export_price at launch")


# --- Helpers ---------------------------------------------------------------------------------------------------------

func _expect_section(module: String) -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	var section := _section(panel, module)
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS[module]), "Texts in the unfolded section %s, in tree order" % module)
