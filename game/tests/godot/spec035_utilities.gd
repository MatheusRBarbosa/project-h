extends "res://tests/godot/spec033_administration.gd"
## Spec 035 - Utilities: one resource, plants, buying and selling. The criteria about the game: AC-19 (a plant built on
## the City stage: its site, then its model, on cell (2, 3)), AC-20 (the City node's and the scenes' prices and plant count,
## with F1's inspector groups and hints) and AC-21 (the Modules panel's Utilities section and the two prices in Economy).
## AC-22 (the sandbox's eight boxes) is in spec035_sandbox_boxes.gd; the scenes' saved text of AC-20 is read by
## Game/UtilitiesGameTests.cs; the Scripting criteria are in game/tests/ProjectH.Scripting.Tests (Utilities/,
## World/UtilityPlantPlacementTests.cs, CodeAssistance/UtilitiesCodeAssistTests.cs).
##
## This script extends spec 033's checks for their City-stage helpers (_run on the stage's editor, _frame, _pass,
## _expect_kind_at, _live, _node_at, _is_live, _stage_node, _v) and, through them, spec 007's Modules-panel helpers
## (_section, _unfold, _texts_in, _value_next_to, _refresh, _panel_at_zero, _exported_by_name, _range_of, _run). Like
## them, it runs only its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage, with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order and a budget of 10000;
## - "Run of a main.ai" is run_once (checks.gd);
## - cell (2, 3) has its centre at (40, 0, 60) (spec 053's 20 m cells); a construction site stands there first, the plant
##   model 4 s of real frames later (spec 064);
## - "a new City node" is a node made from CityNode.cs, not from a scene (spec022_default_tax_rate.gd's _new_city).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec035_utilities.gd

const PLANT := "res://assets/models/buildings/building_utility_plant.glb"

## The centre of cell (2, 3), the first free cell in fill order with no house on the 8 cells around it (D-116).
const PLANT_CELL := Vector3(40, 0, 60)

const AC19_PROGRAM := "import Utilities\nUtilities.build_plant()"

## Spec 035 C2 / table G: a new City node's prices.
const IMPORT_PRICE := 15.0
const EXPORT_PRICE := 5.0

## Spec 017 / spec 035 table G: the starting city's budget less one plant.
const BUDGET_AFTER_PLANT := 8000.0

const LOT := 13.0

const UTILITY_CHECKS: Array[String] = [
	"AC19_after_the_Run_the_budget_is_8000_and_a_site_stands_at_40_0_60",
	"AC19_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC19_four_seconds_later_the_site_has_given_way_to_a_utility_plant_at_40_0_60",
	"AC19_four_seconds_later_the_20_houses_still_stand_on_their_cells",
	"AC19_E2_no_CollisionObject3D_under_Buildings_once_the_plant_stands",
	"AC19_E2_the_plant_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"AC20_a_new_City_node_has_UtilitiesPlantCount_0_and_the_prices_15_and_5",
	"AC20_the_sandbox_and_the_City_stage_load_with_the_prices_15_and_5_and_no_plant",
	"AC20_a_script_on_the_sandbox_reads_Economy_utility_import_price_15",
	"AC20_a_script_on_the_City_stage_reads_Economy_utility_import_price_15",
	"AC20_F1_UtilitiesPlantCount_is_a_whole_number_from_0_in_a_Utilities_group_after_Health",
	"AC20_F1_the_two_prices_are_decimals_not_below_0_in_the_Economy_group_after_EconomyMaintenanceCost",
	"AC21_the_Modules_panel_has_a_Utilities_section_after_Administration",
	"AC21_the_Utilities_section_lists_the_19_variables_and_the_6_methods_of_AC1_and_spec_036",
	"AC21_the_Economy_section_shows_the_two_prices_as_the_sandbox_has_them",
	"AC21_after_a_run_that_buys_10_the_section_shows_ordered_10_at_its_next_refresh",
]


func _run_all() -> void:
	await process_frame
	for check in UTILITY_CHECKS:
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


# --- AC-19: a plant on the City stage --------------------------------------------------------------

func AC19_after_the_Run_the_budget_is_8000_and_a_site_stands_at_40_0_60() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_ac19(stage):
		return
	var budget: Variant = city.get("EconomyBudget")
	expect((typeof(budget) == TYPE_FLOAT or typeof(budget) == TYPE_INT) and absf(float(budget) - BUDGET_AFTER_PLANT) <= 0.001,
			"%%City.EconomyBudget right after the Run of Utilities.build_plant(): expected 8000 (10000 less the plant's 2000), got %s." % [budget])
	_expect_kind_at(buildings, PLANT_CELL, SITE, "Right after the Run of Utilities.build_plant()")
	expect_eq(_live(buildings).size(), 21, "Children of %Buildings right after the Run (20 houses and the plant's site)")


func AC19_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_ac19(stage):
		return
	_expect_same_houses(before, "after the Run")


func AC19_four_seconds_later_the_site_has_given_way_to_a_utility_plant_at_40_0_60() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_ac19(stage):
		return
	if not _expect_kind_at(buildings, PLANT_CELL, SITE, "Setup: right after the Run"):
		return
	_pass(stage, SITE_SECONDS)
	_expect_kind_at(buildings, PLANT_CELL, PLANT, "4 s after the Run")
	var plants := 0
	for child in _live(buildings):
		if child.scene_file_path == PLANT:
			plants += 1
	expect_eq(plants, 1, "Utility plant models in %Buildings 4 s after the Run")


func AC19_four_seconds_later_the_20_houses_still_stand_on_their_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	if not _run_ac19(stage):
		return
	_pass(stage, SITE_SECONDS)
	_expect_same_houses(before, "4 s after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4 s after the Run")


func AC19_E2_no_CollisionObject3D_under_Buildings_once_the_plant_stands() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_ac19(stage):
		return
	_pass(stage, SITE_SECONDS)
	if not _expect_kind_at(buildings, PLANT_CELL, PLANT, "Setup: 4 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


## E2 and the model note of 2026-11-26: the model is within its 13 x 13 m lot (spec 053), stands on the ground and has its
## origin at the lot centre, like the other building models (spec 027 AC-16). Its look is the user's to judge.
func AC19_E2_the_plant_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	if not ResourceLoader.exists(PLANT):
		problem("%s does not exist." % PLANT)
		return
	var scene := load(PLANT) as PackedScene
	if scene == null:
		problem("%s is not a scene." % PLANT)
		return
	var bounds := _scene_mesh_bounds(scene)
	if bounds.size == Vector3.ZERO:
		problem("%s has no mesh." % PLANT)
		return
	expect(bounds.size.x <= LOT, "%s is %.2f m wide on X; at most 13." % [PLANT, bounds.size.x])
	expect(bounds.size.z <= LOT, "%s is %.2f m wide on Z; at most 13." % [PLANT, bounds.size.z])
	expect(absf(bounds.position.y) <= 0.05, "%s has its bottom at y = %.3f; expected 0 within 0.05." % [PLANT, bounds.position.y])
	var centre := bounds.get_center()
	expect(absf(centre.x) <= 0.5 and absf(centre.z) <= 0.5,
			"%s: its meshes are centred on (%.2f, %.2f) in X and Z; the origin is at the lot centre, within 0.5 m." % [PLANT, centre.x, centre.z])


# --- AC-20: the City node and the scenes -------------------------------------------------------------

func AC20_a_new_City_node_has_UtilitiesPlantCount_0_and_the_prices_15_and_5() -> void:
	var city := _new_city()
	if city == null:
		return
	_expect_number(city, "UtilitiesPlantCount", 0, TYPE_INT, "a City node made from its script")
	_expect_number(city, "EconomyUtilityImportPrice", IMPORT_PRICE, TYPE_FLOAT, "a City node made from its script")
	_expect_number(city, "EconomyUtilityExportPrice", EXPORT_PRICE, TYPE_FLOAT, "a City node made from its script")
	city.free()


func AC20_the_sandbox_and_the_City_stage_load_with_the_prices_15_and_5_and_no_plant() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		var where := "%%City of %s as loaded" % holder.scene_file_path
		_expect_number(city, "UtilitiesPlantCount", 0, TYPE_INT, where)
		_expect_number(city, "EconomyUtilityImportPrice", IMPORT_PRICE, TYPE_FLOAT, where)
		_expect_number(city, "EconomyUtilityExportPrice", EXPORT_PRICE, TYPE_FLOAT, where)


func AC20_a_script_on_the_sandbox_reads_Economy_utility_import_price_15() -> void:
	var editor := _editor_in(_open_sandbox())
	if editor == null:
		return
	expect_eq(run_once(editor, "import Economy\nprint(Economy.utility_import_price, Economy.utility_export_price)"), ["15 5"] as Array[String],
			"What a Run of print(Economy.utility_import_price, Economy.utility_export_price) printed on the sandbox")


func AC20_a_script_on_the_City_stage_reads_Economy_utility_import_price_15() -> void:
	var stage := open_city_stage()
	var window := _stage_node(stage, "CodeEditorWindow")
	if window == null:
		return
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
		return
	expect_eq(run_once(editor, "import Economy\nprint(Economy.utility_import_price, Economy.utility_export_price)"), ["15 5"] as Array[String],
			"What a Run of print(Economy.utility_import_price, Economy.utility_export_price) printed on the City stage")


## F1: "UtilitiesPlantCount is in a new inspector group, "Utilities", after Health"; "whole numbers from 0, like the other
## counts" (spec 007 N2: 0 to the largest int, neither or_less nor or_greater).
func AC20_F1_UtilitiesPlantCount_is_a_whole_number_from_0_in_a_Utilities_group_after_Health() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var exported := _exported(city)
	var by_name := _exported_by_name(city)
	if not by_name.has("UtilitiesPlantCount"):
		problem("%City does not export UtilitiesPlantCount.")
		return
	var property: Dictionary = by_name["UtilitiesPlantCount"]
	expect_eq(property["group"], "Utilities", "The inspector group of %City.UtilitiesPlantCount")
	expect_eq(property["type"], TYPE_INT, "The type of %City.UtilitiesPlantCount (2 = int)")
	var order: Array[String] = []
	for each: Dictionary in exported:
		if order.is_empty() or order[-1] != each["group"]:
			order.append(each["group"])
	var health := order.find("Health")
	expect(health >= 0 and health + 1 < order.size() and order[health + 1] == "Utilities",
			"The inspector groups of %%City are %s: Utilities does not come right after Health." % [order])
	var limits := _range_of(by_name, "UtilitiesPlantCount")
	if limits.is_empty():
		return
	expect(is_equal_approx(limits["min"], 0.0) and not limits["or_less"],
			"%%City.UtilitiesPlantCount: expected the range minimum 0 without or_less, got %s (or_less %s)." % [limits["min"], limits["or_less"]])
	expect(limits["max"] == float(INT_MAX) and not limits["or_greater"],
			"%%City.UtilitiesPlantCount: expected the range maximum %d without or_greater, got %s (or_greater %s)." % [INT_MAX, limits["max_text"], limits["or_greater"]])


## F1: "the two prices are in the Economy group, after EconomyMaintenanceCost"; "amounts not below 0 with no upper limit,
## like Health's base cost and base salary".
func AC20_F1_the_two_prices_are_decimals_not_below_0_in_the_Economy_group_after_EconomyMaintenanceCost() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var exported := _exported(city)
	var names: Array[String] = []
	for each: Dictionary in exported:
		names.append(each["name"])
	var at := names.find("EconomyMaintenanceCost")
	expect(at >= 0 and at + 2 < names.size() and names[at + 1] == "EconomyUtilityImportPrice" and names[at + 2] == "EconomyUtilityExportPrice",
			"%%City's exported properties are %s: EconomyUtilityImportPrice and EconomyUtilityExportPrice do not come right after EconomyMaintenanceCost." % [names])
	var by_name := _exported_by_name(city)
	var health_cost := _range_of(by_name, "HealthBaseCost")
	for name: String in ["EconomyUtilityImportPrice", "EconomyUtilityExportPrice"]:
		if not by_name.has(name):
			problem("%%City does not export %s." % name)
			continue
		expect_eq(by_name[name]["group"], "Economy", "The inspector group of %%City.%s" % name)
		expect_eq(by_name[name]["type"], TYPE_FLOAT, "The type of %%City.%s (3 = float)" % name)
		var limits := _range_of(by_name, name)
		if limits.is_empty():
			continue
		expect(is_equal_approx(limits["min"], 0.0) and not limits["or_less"],
				"%%City.%s: expected the range minimum 0 without or_less, got %s (or_less %s)." % [name, limits["min"], limits["or_less"]])
		if not health_cost.is_empty():
			expect(limits["or_greater"] == health_cost["or_greater"] and limits["max_text"] == health_cost["max_text"],
					"%%City.%s: its upper limit (%s, or_greater %s) is not that of HealthBaseCost (%s, or_greater %s)." % [name, limits["max_text"], limits["or_greater"], health_cost["max_text"], health_cost["or_greater"]])


# --- AC-21: the Modules panel -------------------------------------------------------------------------

func AC21_the_Modules_panel_has_a_Utilities_section_after_Administration() -> void:
	var panel := _unique(_editor_in(_open_sandbox()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var administration := titles.find("Administration")
	expect(administration >= 0 and administration + 1 < titles.size() and titles[administration + 1] == "Utilities",
			"The sections of %%ModulesPanel are %s: Utilities does not come right after Administration." % [titles])
	expect(titles.count("Utilities") == 1, "%%ModulesPanel has %d sections titled Utilities." % titles.count("Utilities"))


## "listing the variables and methods of AC-1", with every exported value 0 and no month passed: a new city's values.
## Changed by spec 036 (AC-1, D2): SECTION_TEXTS (spec007_city_node_and_modules_panel.gd) gains the five storage variables
## and two methods; the check was named AC21_the_Utilities_section_lists_the_14_variables_and_the_4_methods_of_AC1.
func AC21_the_Utilities_section_lists_the_19_variables_and_the_6_methods_of_AC1_and_spec_036() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	var section := _section(panel, "Utilities")
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Utilities"]), "Texts in the unfolded section Utilities, in tree order")


func AC21_the_Economy_section_shows_the_two_prices_as_the_sandbox_has_them() -> void:
	var panel := _unique(_editor_in(_open_sandbox()), "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Economy")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Economy", "utility_import_price"), "15", "Economy: the value next to utility_import_price")
	expect_eq(_value_next_to(panel, "Economy", "utility_export_price"), "5", "Economy: the value next to utility_export_price")


func AC21_after_a_run_that_buys_10_the_section_shows_ordered_10_at_its_next_refresh() -> void:
	var sandbox := _open_sandbox()
	var editor := _editor_in(sandbox)
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Utilities")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Utilities", "ordered"), "0", "Utilities: the value next to ordered before the run")
	var printed := _run(editor, "import Utilities\nprint(Utilities.buy(10))")
	expect_eq(printed, ["true"] as Array[String], "What the run of Utilities.buy(10) printed")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Utilities", "ordered"), "10", "Utilities: the value next to ordered after a run that buys 10, at the panel's next refresh")


# --- Helpers ---------------------------------------------------------------------------------------

## Runs AC-19's program on the stage's editor. False, with the problem reported, when it could not run or printed anything.
func _run_ac19(stage: Node) -> bool:
	var window := _stage_node(stage, "CodeEditorWindow")
	if window == null:
		return false
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
		return false
	var printed := run_once(editor, AC19_PROGRAM)
	if not printed.is_empty():
		problem("The Run of AC-19's main.ai printed %s; it prints nothing when it succeeds." % [printed])
		return false
	return true


## The houses under %Buildings: instance id -> global position.
func _houses(buildings: Node) -> Dictionary:
	var houses := {}
	for child in _live(buildings):
		if is_look(child, HOUSE):
			houses[child.get_instance_id()] = (child as Node3D).global_position
	return houses


func _expect_same_houses(before: Dictionary, when: String) -> void:
	for id: int in before:
		var node := instance_from_id(id) as Node3D
		if node == null or not _is_live(node):
			problem("A house of the starting city (instance id %d, at %s) is gone %s." % [id, _v(before[id]), when])
		elif node.global_position.distance_to(before[id]) > DISTANCE:
			problem("A house of the starting city moved from %s to %s %s." % [_v(before[id]), _v(node.global_position), when])


## A City node made from its script (spec022_default_tax_rate.gd's _new_city). The caller frees it.
func _new_city() -> Node:
	if not ResourceLoader.exists(CITY_SCRIPT):
		problem("%s does not exist." % CITY_SCRIPT)
		return null
	var script := load(CITY_SCRIPT) as Script
	if script == null or not script.can_instantiate():
		problem("%s cannot make a node." % CITY_SCRIPT)
		return null
	var city: Variant = script.new()
	if not city is Node:
		problem("%s did not make a Node." % CITY_SCRIPT)
		return null
	return city as Node


func _expect_number(city: Node, name: String, expected: float, type: int, where: String) -> void:
	if not name in city:
		problem("%%City has no property %s (%s)." % [name, where])
		return
	var value: Variant = city.get(name)
	expect(typeof(value) == type and absf(float(value) - expected) <= 0.001,
			"%s: %s is %s; expected %s (%s)." % [where, name, value, expected, type_string(type)])


## The box around every mesh of a model, in the model's own space, read from the scene's state without making an instance
## (spec027_city_stage_and_camera.gd's _scene_mesh_bounds).
func _scene_mesh_bounds(scene: PackedScene) -> AABB:
	var state := scene.get_state()
	var placed := {}
	var merged := AABB()
	var first := true
	for i in state.get_node_count():
		var path := String(state.get_node_path(i))
		var parent := String(state.get_node_path(i, true))
		var local := Transform3D.IDENTITY
		var mesh: Mesh = null
		for p in state.get_node_property_count(i):
			var property := state.get_node_property_name(i, p)
			if property == &"transform":
				local = state.get_node_property_value(i, p)
			elif property == &"mesh":
				mesh = state.get_node_property_value(i, p) as Mesh
		var xform: Transform3D = Transform3D.IDENTITY if i == 0 else (placed.get(parent, Transform3D.IDENTITY) as Transform3D) * local
		placed[path] = xform
		if mesh != null:
			var box := xform * mesh.get_aabb()
			merged = box if first else merged.merge(box)
			first = false
	return merged
