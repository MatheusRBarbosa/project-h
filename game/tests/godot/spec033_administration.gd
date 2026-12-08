extends "res://tests/godot/spec007_city_node_and_modules_panel.gd"
## Spec 033 - Administration: districts and the building types they allow. The criteria about the game: AC-21 (a district
## on the City stage sends the new workshop to its cell), AC-22 (the Modules panel's Administration section) and A6 (no
## inspector property for districts). AC-23 (the sandbox's seven boxes) is in spec033_sandbox_boxes.gd; the Scripting
## criteria are in game/tests/ProjectH.Scripting.Tests (Administration/, World/DistrictPlacementTests.cs,
## CodeAssistance/AdministrationCodeAssistTests.cs).
##
## This script extends spec 007's checks for their Modules-panel helpers (_section, _unfold, _texts_in, _value_next_to,
## _refresh, _exported) and, like spec014_window_fit.gd, runs only its own checks (`_run_all` below).
##
## As the spec and spec 064's checks say:
## - "the City stage, with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order;
## - "Run of a main.ai" is run_once (checks.gd): the program in %CodeInput, %RunButton pressed and the clock advanced until
##   the run ends;
## - cell (X, Z) has its centre at (20 X, 0, 20 Z) (spec 053's 20 m cells), so cell (10, 0) is at (200, 0, 0);
## - a node "is a site" when its scene file path is SITE, "is a workshop" when it is WORKSHOP, "is a house" when HOUSE;
##   spec 066 V1, V2 restate this: a house or workshop is the variant of the cell it stands on (look_model and is_look in
##   checks.gd), so _expect_kind_at, which the later stages' checks extending this script use, compares with the variant;
## - real time passes in frames of FRAME s: _process on the stage root, then %ClockBar.Advance (spec064's _frame).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec033_administration.gd

const SITE := "res://assets/models/effects/site_construction.glb"
const HOUSE := "res://assets/models/buildings/building_house_small.glb"
const WORKSHOP := "res://assets/models/buildings/building_workshop_small.glb"

## Spec 064 B3: how long a site stands, in real seconds.
const SITE_SECONDS := 4.0
const FRAME := 0.25
const DISTANCE := 0.05

## The centre of cell (10, 0), the first cell of Fabricas.
const FABRICAS_CELL := Vector3(200, 0, 0)

const AC21_PROGRAM := "import Administration\nimport Industry\nAdministration.create_district(\"Fabricas\", 10, 0, 11, 0, ZoneType.INDUSTRY)\nIndustry.expand()"

const DISTRICT_CHECKS: Array[String] = [
	"AC21_after_the_Run_a_site_stands_at_200_0_0_the_centre_of_cell_10_0",
	"AC21_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC21_four_seconds_later_the_site_has_given_way_to_a_workshop_at_200_0_0",
	"AC22_the_Modules_panel_has_an_Administration_section_after_Health",
	"AC22_the_Administration_section_lists_district_count_and_the_two_methods_with_their_parameters",
	"AC22_after_a_run_that_creates_a_district_the_section_shows_district_count_1_at_its_next_refresh",
	"AC22_A6_City_has_no_inspector_property_for_districts",
]


func _run_all() -> void:
	await process_frame
	for check in DISTRICT_CHECKS:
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


# --- AC-21: the City stage -------------------------------------------------------------------------

func AC21_after_the_Run_a_site_stands_at_200_0_0_the_centre_of_cell_10_0() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_ac21(stage):
		return
	_expect_kind_at(buildings, FABRICAS_CELL, SITE, "Right after the Run of create_district(\"Fabricas\", 10, 0, 11, 0, ZoneType.INDUSTRY) and Industry.expand()")
	expect_eq(_live(buildings).size(), 21, "Children of %Buildings right after the Run (20 houses and the new workshop's site)")


func AC21_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := {}
	for child in _live(buildings):
		if is_look(child, HOUSE):
			before[child.get_instance_id()] = (child as Node3D).global_position
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_ac21(stage):
		return
	for id: int in before:
		var node := instance_from_id(id) as Node3D
		if node == null or not _is_live(node):
			problem("A house of the starting city (instance id %d, at %s) is gone after the Run." % [id, _v(before[id])])
		elif node.global_position.distance_to(before[id]) > DISTANCE:
			problem("A house of the starting city moved from %s to %s." % [_v(before[id]), _v(node.global_position)])


func AC21_four_seconds_later_the_site_has_given_way_to_a_workshop_at_200_0_0() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_ac21(stage):
		return
	if not _expect_kind_at(buildings, FABRICAS_CELL, SITE, "Setup: right after the Run"):
		return
	_pass(stage, SITE_SECONDS)
	_expect_kind_at(buildings, FABRICAS_CELL, WORKSHOP, "4 s after the Run")
	var houses := 0
	for child in _live(buildings):
		if is_look(child, HOUSE):
			houses += 1
	expect_eq(houses, 20, "Houses in %Buildings 4 s after the Run")


# --- AC-22: the Modules panel ----------------------------------------------------------------------

func AC22_the_Modules_panel_has_an_Administration_section_after_Health() -> void:
	var panel := _unique(_editor_in(_open_sandbox()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var health := titles.find("Health")
	expect(health >= 0 and health + 1 < titles.size() and titles[health + 1] == "Administration",
			"The sections of %%ModulesPanel are %s: Administration does not come right after Health." % [titles])
	expect(titles.count("Administration") == 1, "%%ModulesPanel has %d sections titled Administration." % titles.count("Administration"))


## D1: "with district_count and the methods create_district(name, x1, z1, x2, z2, ...zones) and set_zones(name, ...zones)".
## The sandbox's city has no districts, so the value is 0.
func AC22_the_Administration_section_lists_district_count_and_the_two_methods_with_their_parameters() -> void:
	var sandbox := _open_sandbox()
	var panel := _unique(_editor_in(sandbox), "ModulesPanel")
	if panel == null:
		return
	_refresh(panel)
	var section := _section(panel, "Administration")
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Administration"]), "Texts in the unfolded section Administration, in tree order")


func AC22_after_a_run_that_creates_a_district_the_section_shows_district_count_1_at_its_next_refresh() -> void:
	var sandbox := _open_sandbox()
	var editor := _editor_in(sandbox)
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Administration")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Administration", "district_count"), "0", "Administration: the value next to district_count before the run")
	var printed := _run(editor, "import Administration\nprint(Administration.create_district(\"Centro\", -2, -2, 2, 2, ZoneType.HOUSING))")
	expect_eq(printed, ["true"] as Array[String], "What the run of create_district printed")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Administration", "district_count"), "1",
			"Administration: the value next to district_count after a run that creates a district, at the panel's next refresh")


## A6: "the City node has no inspector property for them". On the sandbox's and the City stage's %City.
func AC22_A6_City_has_no_inspector_property_for_districts() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		for property: Dictionary in _exported(city):
			var name: String = property["name"]
			var lower := name.to_lower()
			if lower.contains("district") or lower.contains("administration") or lower.contains("zone"):
				problem("%%City (%s) exports the inspector property %s." % [holder.scene_file_path, name])


# --- Helpers ---------------------------------------------------------------------------------------

## Runs AC-21's program on the stage's editor. False, with the problem reported, when it could not run or printed an error.
func _run_ac21(stage: Node) -> bool:
	var window := _stage_node(stage, "CodeEditorWindow")
	if window == null:
		return false
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
		return false
	var printed := run_once(editor, AC21_PROGRAM)
	if not printed.is_empty():
		problem("The Run of AC-21's main.ai printed %s; it prints nothing when it succeeds." % [printed])
		return false
	return true


func _stage_node(holder: Node, node_name: String) -> Node:
	if holder == null:
		return null
	var node := holder.get_node_or_null("%" + node_name)
	if node == null:
		problem("%s has no node with the scene-unique name %s." % [holder.scene_file_path, node_name])
	return node


## One frame of `seconds`: the stage root's _process, then the clock bar's (spec064_construction_site.gd's _frame).
func _frame(stage: Node, seconds: float = FRAME) -> void:
	if stage == null:
		return
	if not stage.has_method("_process"):
		problem("The City stage's root has no _process: it does no per-frame work.")
		return
	stage.call("_process", seconds)
	advance_clock(stage, seconds)


func _pass(stage: Node, seconds: float) -> void:
	for _i in roundi(seconds / FRAME):
		_frame(stage)


## The live node at `at` is an instance of `model`, the variant of its cell for a type with three looks (spec 066 V1, V2).
## False, with the problem reported, when it is not.
func _expect_kind_at(buildings: Node, at: Vector3, model: String, when: String) -> bool:
	var node := _node_at(buildings, at)
	if node == null:
		var where: Array[String] = []
		for child in _live(buildings):
			if child is Node3D and not is_look(child, HOUSE):
				where.append("%s at %s" % [child.scene_file_path.get_file(), _v((child as Node3D).global_position)])
		problem("%s: nothing stands at %s; the buildings other than houses are %s." % [when, _v(at), where])
		return false
	var wanted := look_model(model, look_cell(at))
	if node.scene_file_path != wanted:
		problem("%s: the node at %s is %s, expected %s." % [when, _v(at), node.scene_file_path.get_file(), wanted.get_file()])
		return false
	return true


func _is_live(node: Node) -> bool:
	return is_instance_valid(node) and not node.is_queued_for_deletion() and node.is_inside_tree()


func _live(parent: Node) -> Array[Node]:
	var children: Array[Node] = []
	if parent == null:
		return children
	for child in parent.get_children():
		if not child.is_queued_for_deletion():
			children.append(child)
	return children


func _node_at(buildings: Node, at: Vector3) -> Node3D:
	for child in _live(buildings):
		if child is Node3D and (child as Node3D).global_position.distance_to(at) <= DISTANCE:
			return child
	return null


func _v(v: Vector3) -> String:
	return "(%.3f, %.3f, %.3f)" % [v.x, v.y, v.z]
