extends "res://tests/godot/spec046_leisure.gd"
## Spec 047 - Environment: air and water quality, cleaning stations, and pollution that makes more people ill. The criteria
## about the game: AC-9 (the City node's EnvironmentStationCount, alone in an Environment inspector group in module order,
## with HealthBuildingCount's type and range; no property for pollution or quality; a launch starts clean; a script reads
## and changes the count), AC-12 (on the City stage, Environment.expand() shows spec 064's construction site on cell (1, 2)
## at (20, 0, 40), then the cleaning station model; contract() leaves nothing there within one frame, site or model),
## AC-13 (the Modules panel's Environment section) and the model of "Assets needed". AC-14 (the sandbox's sixteen boxes) is
## in spec047_sandbox_boxes.gd; the Scripting criteria are in game/tests/ProjectH.Scripting.Tests (EnvironmentModule/,
## World/CleaningStationPlacementTests.cs, CodeAssistance/EnvironmentCodeAssistTests.cs).
##
## This script extends spec 046's checks for their City-stage helpers and, through them, those of specs 045 to 007
## (_stage_node, _frame, _pass, _expect_kind_at, _node_at, _houses, _expect_same_houses, _count_of, _expect_budget,
## _scene_mesh_bounds, _expect_model_on_its_lot, _stage_editor, _run_quiet, _cell, _new_city, _expect_number, _exported,
## _exported_by_name, and the Modules-panel helpers). Like them, it runs only its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage, with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order, a budget of 10000, no station; "Run of a main.ai" is run_once (checks.gd); "once the line has
##   run" is right after the Run;
## - the centre of cell (x, z) is (20x, 0, 20z): cell (1, 2) is (20, 0, 40); "4.25 s of real time later" is 17 frames of
##   0.25 s (spec 064); "within one frame" is one frame of the stage after the Run;
## - "a new City node" is a node made from CityNode.cs, not from a scene; "in module order": Leisure and Transport have no
##   inspector group, so the Environment group comes right after the Education group.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec047_environment.gd

const CLEANING_STATION := "res://assets/models/buildings/environment_cleaning_station.glb"

## C1: the 21st cell of the fill order, the first free cell with the starting 20 houses.
const CLEANING_CELL := Vector2i(1, 2)

## "Assets needed": 12.8 x 12.8 x 9.8 m including its lot (the model note).
const CLEANING_STATION_HEIGHT := 9.8

## The model as delivered: the vanes are a child node of their own, static in the file, so the game can turn them.
const VANES_NODE := "environment_cleaning_station_vanes"
const VANES_POSITION := Vector3(3.70, 8.55, -3.30)
const VANES_TOLERANCE := 0.1

const EXPAND := "import Environment\nEnvironment.expand()"
const CONTRACT := "import Environment\nEnvironment.contract()"

const ENVIRONMENT_CHECKS: Array[String] = [
	"AC12_once_expand_has_run_the_budget_is_7500_and_a_site_stands_at_20_0_40_with_the_20_houses",
	"AC12_once_expand_has_run_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC12_four_and_a_quarter_seconds_later_the_cleaning_station_model_stands_at_20_0_40_with_the_20_houses",
	"AC12_after_contract_once_the_model_stands_nothing_stands_at_20_0_40_within_one_frame",
	"AC12_after_contract_while_the_site_stands_nothing_stands_at_20_0_40_within_one_frame",
	"Assets_the_cleaning_station_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_the_cleaning_station_vanes_are_their_own_node_at_the_top_of_the_tower",
	"Assets_no_CollisionObject3D_under_Buildings_once_the_cleaning_station_stands",
	"AC9_a_new_City_node_has_EnvironmentStationCount_0",
	"AC9_EnvironmentStationCount_is_the_only_Environment_property_in_the_inspector_with_HealthBuildingCounts_type_and_range",
	"AC9_the_Environment_group_comes_right_after_the_Education_group",
	"AC9_no_inspector_property_holds_pollution_or_a_quality",
	"AC9_the_sandbox_and_the_City_stage_load_with_EnvironmentStationCount_0",
	"AC9_at_launch_both_stages_read_air_quality_and_water_quality_100",
	"AC9_a_script_reads_EnvironmentStationCount_2_and_contract_leaves_1",
	"AC13_the_Modules_panel_has_an_Environment_section_right_after_Leisure",
	"AC13_the_Environment_section_lists_the_10_variables_and_the_2_methods_of_AC1",
	"AC13_at_launch_the_Environment_section_shows_air_quality_100",
]


func _run_all() -> void:
	await process_frame
	for check in ENVIRONMENT_CHECKS:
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


# --- AC-12: a cleaning station on the City stage ---------------------------------------------------------

func AC12_once_expand_has_run_the_budget_is_7500_and_a_site_stands_at_20_0_40_with_the_20_houses() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, EXPAND, "AC-12"):
		return
	_expect_budget(city, 7500.0, "once Environment.expand() has run")
	_expect_kind_at(buildings, _cell(CLEANING_CELL), SITE, "Once Environment.expand() has run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings once Environment.expand() has run")
	expect_eq(_live(buildings).size(), 21, "Nodes in %Buildings once Environment.expand() has run (the 20 houses and the site)")


func AC12_once_expand_has_run_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, EXPAND, "AC-12"):
		return
	_expect_same_houses(before, "once Environment.expand() has run")


func AC12_four_and_a_quarter_seconds_later_the_cleaning_station_model_stands_at_20_0_40_with_the_20_houses() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND, "AC-12"):
		return
	if not _expect_kind_at(buildings, _cell(CLEANING_CELL), SITE, "Setup: once Environment.expand() has run"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(CLEANING_CELL), CLEANING_STATION, "4.25 s after the Run of Environment.expand()")
	expect_eq(_count_of(buildings, CLEANING_STATION), 1, "environment_cleaning_station.glb models in %Buildings 4.25 s after the Run")
	expect_eq(_count_of(buildings, SITE), 0, "Construction sites in %Buildings 4.25 s after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4.25 s after the Run")
	expect_eq(_live(buildings).size(), 21, "Buildings in %Buildings 4.25 s after the Run (the 20 houses and the station)")


func AC12_after_contract_once_the_model_stands_nothing_stands_at_20_0_40_within_one_frame() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND, "AC-12"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(CLEANING_CELL), CLEANING_STATION, "Setup: 4.25 s after the Run of Environment.expand()"):
		return
	_expect_nothing_after_contract(stage, buildings, "once the model stood")


func AC12_after_contract_while_the_site_stands_nothing_stands_at_20_0_40_within_one_frame() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND, "AC-12"):
		return
	if not _expect_kind_at(buildings, _cell(CLEANING_CELL), SITE, "Setup: once Environment.expand() has run"):
		return
	_expect_nothing_after_contract(stage, buildings, "while its site stood")


# --- Assets needed: the model ----------------------------------------------------------------------------

## Within its 13 x 13 m lot, standing on the ground, origin at the lot centre, 9.8 m tall (the model note), like every
## building model (spec 027 AC-16). Its look is the user's to judge.
func Assets_the_cleaning_station_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(CLEANING_STATION, CLEANING_STATION_HEIGHT)


## The model note: "four Lime vanes at the top" of the 9.8 m tower, "static in the model: their slow turn is left to the
## game to animate". They are one node of their own, at the top of the tower, so the game can turn them.
func Assets_the_cleaning_station_vanes_are_their_own_node_at_the_top_of_the_tower() -> void:
	if not ResourceLoader.exists(CLEANING_STATION):
		problem("%s does not exist." % CLEANING_STATION)
		return
	var scene := load(CLEANING_STATION) as PackedScene
	if scene == null:
		problem("%s is not a scene." % CLEANING_STATION)
		return
	# Read from the scene's own state (no instance: nothing here makes a node): the vanes' node, its parents' transforms and
	# whether a mesh sits on or under it.
	var state := scene.get_state()
	var vanes := -1
	for index in state.get_node_count():
		if state.get_node_name(index) == VANES_NODE:
			vanes = index
	if vanes < 0:
		problem("%s has no node named %s." % [CLEANING_STATION.get_file(), VANES_NODE])
		return
	var paths := {}
	for index in state.get_node_count():
		paths[String(state.get_node_path(index))] = index
	var path := String(state.get_node_path(vanes))
	var transform := Transform3D.IDENTITY
	var has_mesh := false
	var at := path
	while at != "." and at != "":
		var index: int = paths.get(at, -1)
		if index < 0:
			break
		for property in state.get_node_property_count(index):
			if state.get_node_property_name(index, property) == "transform":
				transform = (state.get_node_property_value(index, property) as Transform3D) * transform
		at = at.get_base_dir() if at.contains("/") else "."
	for index in state.get_node_count():
		var other := String(state.get_node_path(index))
		if (other == path or other.begins_with(path + "/")) and state.get_node_type(index) == &"MeshInstance3D":
			has_mesh = true
	expect(transform.origin.distance_to(VANES_POSITION) <= VANES_TOLERANCE,
			"%s's %s is at %s in the model; the model note puts it at %s (within %.1f m)." % [CLEANING_STATION.get_file(), VANES_NODE, transform.origin, VANES_POSITION, VANES_TOLERANCE])
	expect(has_mesh, "%s's %s holds no mesh." % [CLEANING_STATION.get_file(), VANES_NODE])


func Assets_no_CollisionObject3D_under_Buildings_once_the_cleaning_station_stands() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND, "Assets"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(CLEANING_CELL), CLEANING_STATION, "Setup: 4.25 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


# --- AC-9: the City node ---------------------------------------------------------------------------------

func AC9_a_new_City_node_has_EnvironmentStationCount_0() -> void:
	var city := _new_city()
	if city == null:
		return
	_expect_number(city, "EnvironmentStationCount", 0, TYPE_INT, "a City node made from its script")
	city.free()


## C2: "EnvironmentStationCount alone, in an Environment inspector group in module order, a whole count with the type and
## range of HealthBuildingCount".
func AC9_EnvironmentStationCount_is_the_only_Environment_property_in_the_inspector_with_HealthBuildingCounts_type_and_range() -> void:
	var city := _new_city()
	if city == null:
		return
	var exported := _exported_by_name(city)
	var in_group: Array[String] = []
	for property: Dictionary in _exported(city):
		if property["group"] == "Environment" or (property["name"] as String).begins_with("Environment"):
			in_group.append(property["name"])
	expect_eq(in_group, ["EnvironmentStationCount"] as Array[String], "The properties of %City in the Environment group or named Environment…")
	if not exported.has("EnvironmentStationCount") or not exported.has("HealthBuildingCount"):
		problem("%%City does not export %s." % ("EnvironmentStationCount" if not exported.has("EnvironmentStationCount") else "HealthBuildingCount"))
		city.free()
		return
	var mine: Dictionary = exported["EnvironmentStationCount"]
	var theirs: Dictionary = exported["HealthBuildingCount"]
	expect_eq(mine["group"], "Environment", "The inspector group of %City.EnvironmentStationCount")
	expect_eq(mine["type"], theirs["type"], "The type of %City.EnvironmentStationCount (that of HealthBuildingCount)")
	expect_eq(mine["hint"], theirs["hint"], "The hint of %City.EnvironmentStationCount (that of HealthBuildingCount)")
	expect_eq(mine["hint_string"], theirs["hint_string"], "The hint string (range) of %City.EnvironmentStationCount (that of HealthBuildingCount)")
	city.free()


func AC9_the_Environment_group_comes_right_after_the_Education_group() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var order: Array[String] = []
	for property: Dictionary in _exported(city):
		var group: String = property["group"]
		if order.is_empty() or order[-1] != group:
			order.append(group)
	expect_eq(order.count("Environment"), 1, "Inspector groups named Environment among %s" % [order])
	var education := order.find("Education")
	expect(education >= 0 and education + 1 < order.size() and order[education + 1] == "Environment",
			"The inspector groups of %%City are %s: Environment does not come right after Education (module order)." % [order])


## C2, AC-9: "no property holds pollution, a quality or any other Environment value".
func AC9_no_inspector_property_holds_pollution_or_a_quality() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		for property: Dictionary in _exported(city):
			var lower: String = (property["name"] as String).to_lower()
			for word in ["pollution", "quality", "emission", "cleaning", "sickness"]:
				if lower.contains(word):
					problem("%%City (%s) exports the inspector property %s." % [holder.scene_file_path, property["name"]])


func AC9_the_sandbox_and_the_City_stage_load_with_EnvironmentStationCount_0() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		_expect_number(city, "EnvironmentStationCount", 0, TYPE_INT, "%%City of %s as loaded" % holder.scene_file_path)


## AC-9: "A City node with every value as saved in a stage's starting city gives air_quality and water_quality 100 at
## launch": the starting city of each stage, before any month step.
func AC9_at_launch_both_stages_read_air_quality_and_water_quality_100() -> void:
	var sandbox := _open_sandbox()
	var stage := open_city_stage()
	for pair in [[sandbox, _editor_in(sandbox)], [stage, _stage_editor(stage)]]:
		var holder: Node = pair[0]
		var editor: Node = pair[1]
		if editor == null:
			problem("%s: no code editor to run in." % holder.scene_file_path)
			continue
		expect_eq(run_once(editor, "import Environment\nprint(Environment.air_quality, Environment.water_quality)"), ["100 100"] as Array[String],
				"What a Run of print(Environment.air_quality, Environment.water_quality) printed at launch of %s" % holder.scene_file_path)


## "Set to 2, a Run of import Environment then print(Environment.building_count) prints 2; after a Run of
## Environment.contract() (with its import) it reads 1."
func AC9_a_script_reads_EnvironmentStationCount_2_and_contract_leaves_1() -> void:
	var sandbox := _open_sandbox()
	var city := _stage_node(sandbox, "City")
	var editor := _editor_in(sandbox)
	if city == null or editor == null:
		return
	if not "EnvironmentStationCount" in city:
		problem("%City has no property EnvironmentStationCount.")
		return
	city.set("EnvironmentStationCount", 2)
	expect_eq(run_once(editor, "import Environment\nprint(Environment.building_count)"), ["2"] as Array[String],
			"What a Run printed after %City.EnvironmentStationCount = 2")
	expect_eq(run_once(editor, "import Environment\nprint(Environment.contract())"), ["true"] as Array[String],
			"What a Run of print(Environment.contract()) printed")
	expect_eq(city.get("EnvironmentStationCount"), 1, "%City.EnvironmentStationCount after a Run of Environment.contract()")


# --- AC-13: the Modules panel --------------------------------------------------------------------------

func AC13_the_Modules_panel_has_an_Environment_section_right_after_Leisure() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var leisure := titles.find("Leisure")
	expect(leisure >= 0 and leisure + 1 < titles.size() and titles[leisure + 1] == "Environment",
			"The sections of %%ModulesPanel are %s: Environment does not come right after Leisure." % [titles])
	expect(titles.count("Environment") == 1, "%%ModulesPanel has %d sections titled Environment." % titles.count("Environment"))


## "listing the variables and methods of AC-1", with every exported value 0: a new city's values (A3).
func AC13_the_Environment_section_lists_the_10_variables_and_the_2_methods_of_AC1() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	var section := _section(panel, "Environment")
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Environment"]), "Texts in the unfolded section Environment, in tree order")


func AC13_at_launch_the_Environment_section_shows_air_quality_100() -> void:
	var stage := open_city_stage()
	var panel := _unique(_stage_editor(stage), "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Environment")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Environment", "air_quality"), "100", "Environment: the value next to air_quality at launch")
	expect_eq(_value_next_to(panel, "Environment", "water_quality"), "100", "Environment: the value next to water_quality at launch")


# --- Helpers ---------------------------------------------------------------------------------------------

## AC-12: a Run of Environment.contract() leaves nothing on cell (1, 2) after one frame of the stage; the houses stay.
func _expect_nothing_after_contract(stage: Node, buildings: Node, when: String) -> void:
	if not _run_quiet(stage, CONTRACT, "AC-12 contract"):
		return
	_frame(stage)
	var node := _node_at(buildings, _cell(CLEANING_CELL))
	expect(node == null, "One frame after the Run of Environment.contract() %s, %s still stands at %s." % [when, node.scene_file_path.get_file() if node != null else "", _v(_cell(CLEANING_CELL))])
	expect_eq(_houses(buildings).size(), 20, "Houses in %%Buildings after Environment.contract() %s" % when)
	expect_eq(_live(buildings).size(), 20, "Nodes in %%Buildings after Environment.contract() %s (the 20 houses)" % when)
