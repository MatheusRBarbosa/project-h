extends "res://tests/godot/spec047_environment.gd"
## Spec 048 - Tourism: hotels, attractions and marketing campaigns bring paying tourists, and too many of them lower
## happiness. The criteria about the game: AC-12 (on the City stage, Tourism.expand() and Tourism.build_hotel() show spec
## 064's construction sites on cells (1, 2) and (-2, -2), at (20, 0, 40) and (-40, 0, -40), then the attraction and hotel
## models; contract() and remove_hotel() leave nothing there within one frame, site or model), AC-13 (the City node's
## TourismAttractionCount and TourismHotelCount, in a Tourism inspector group in module order, with HealthBuildingCount's
## type and range; saved as 0 on both stages; set in the inspector they show the models and the counts at launch; no
## property for campaigns), AC-14 (the Modules panel's Tourism section) and the two models of "Assets needed". AC-15 (the
## sandbox's seventeen boxes) is in spec048_sandbox_boxes.gd; the Scripting criteria are in game/tests/ProjectH.Scripting.Tests
## (Tourism/, World/TourismPlacementTests.cs, CodeAssistance/TourismCodeAssistTests.cs).
##
## This script extends spec 047's checks for their City-stage helpers and, through them, those of specs 046 to 007
## (_stage_node, _frame, _pass, _expect_kind_at, _node_at, _houses, _expect_same_houses, _count_of, _expect_budget,
## _expect_model_on_its_lot, _stage_editor, _run_quiet, _cell, _new_city, _expect_number, _exported, _exported_by_name,
## and the Modules-panel helpers). Like them, it runs only its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage, with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order, a budget of 10000, no attraction or hotel; "Run of a main.ai" is run_once (checks.gd); "once
##   the lines have run" is right after the Run;
## - the centre of cell (x, z) is (20x, 0, 20z): cell (1, 2) is (20, 0, 40) and cell (-2, -2) is (-40, 0, -40); "4.25 s of
##   real time later" is 17 frames of 0.25 s (spec 064); "within one frame" is one frame of the stage after the Run;
## - "a new City node" is a node made from CityNode.cs, not from a scene; "in module order": the Tourism group comes right
##   after the Environment group;
## - "setting them in the inspector shows the models and counts at launch": the properties are set on %City before the
##   stage enters the tree; one frame later the models stand, with no construction site (spec 064: sites are for buildings
##   placed after launch), and a Run reads the counts.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec048_tourism.gd

const ATTRACTION := "res://assets/models/buildings/tourism_attraction.glb"
const HOTEL := "res://assets/models/buildings/tourism_hotel.glb"

## C1: the 21st and 22nd cells of the fill order, the first free cells with the starting 20 houses.
const ATTRACTION_CELL := Vector2i(1, 2)
const HOTEL_CELL := Vector2i(-2, -2)

## "Assets needed": 12.8 x 12.8 x 12.2 m and 12.8 x 12.8 x 15.0 m including their lots (the model notes).
const ATTRACTION_HEIGHT := 12.2
const HOTEL_HEIGHT := 15.0

const BUILD := "import Tourism\nTourism.expand()\nTourism.build_hotel()"
const REMOVE := "import Tourism\nTourism.contract()\nTourism.remove_hotel()"

const TOURISM_CHECKS: Array[String] = [
	"AC12_once_the_lines_have_run_the_budget_is_6500_and_sites_stand_at_20_0_40_and_minus_40_0_minus_40_with_the_20_houses",
	"AC12_once_the_lines_have_run_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC12_four_and_a_quarter_seconds_later_the_attraction_and_hotel_models_stand_on_their_cells_with_the_20_houses",
	"AC12_after_contract_and_remove_hotel_once_the_models_stand_nothing_stands_on_either_cell_within_one_frame",
	"AC12_after_contract_and_remove_hotel_while_the_sites_stand_nothing_stands_on_either_cell_within_one_frame",
	"Assets_the_attraction_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_the_hotel_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_no_CollisionObject3D_under_Buildings_once_the_attraction_and_the_hotel_stand",
	"AC13_a_new_City_node_has_TourismAttractionCount_0_and_TourismHotelCount_0",
	"AC13_the_two_counts_are_the_only_Tourism_properties_in_the_inspector_with_HealthBuildingCounts_type_and_range",
	"AC13_the_Tourism_group_comes_right_after_the_Environment_group",
	"AC13_no_inspector_property_holds_a_campaign_or_a_tourist_count",
	"AC13_the_sandbox_and_the_City_stage_load_with_both_counts_0",
	"AC13_set_in_the_inspector_the_counts_show_the_models_and_are_read_at_launch",
	"AC13_a_script_reads_the_counts_the_City_node_holds_and_changes_them",
	"AC14_the_Modules_panel_has_a_Tourism_section_right_after_Environment",
	"AC14_the_Tourism_section_lists_the_16_variables_and_the_5_methods_of_AC1",
	"AC14_at_launch_the_Tourism_section_shows_tourists_0_and_hotel_cost_1500",
]


func _run_all() -> void:
	await process_frame
	for check in TOURISM_CHECKS:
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


# --- AC-12: an attraction and a hotel on the City stage -------------------------------------------

func AC12_once_the_lines_have_run_the_budget_is_6500_and_sites_stand_at_20_0_40_and_minus_40_0_minus_40_with_the_20_houses() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, BUILD, "AC-12"):
		return
	_expect_budget(city, 6500.0, "once Tourism.expand() and Tourism.build_hotel() have run")
	_expect_kind_at(buildings, _cell(ATTRACTION_CELL), SITE, "Once Tourism.expand() has run, at the attraction's cell")
	_expect_kind_at(buildings, _cell(HOTEL_CELL), SITE, "Once Tourism.build_hotel() has run, at the hotel's cell")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings once the lines have run")
	expect_eq(_live(buildings).size(), 22, "Nodes in %Buildings once the lines have run (the 20 houses and the two sites)")


func AC12_once_the_lines_have_run_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, BUILD, "AC-12"):
		return
	_expect_same_houses(before, "once Tourism.expand() and Tourism.build_hotel() have run")


func AC12_four_and_a_quarter_seconds_later_the_attraction_and_hotel_models_stand_on_their_cells_with_the_20_houses() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, BUILD, "AC-12"):
		return
	if not _expect_kind_at(buildings, _cell(ATTRACTION_CELL), SITE, "Setup: once the lines have run, at the attraction's cell"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(ATTRACTION_CELL), ATTRACTION, "4.25 s after the Run, at (20, 0, 40)")
	_expect_kind_at(buildings, _cell(HOTEL_CELL), HOTEL, "4.25 s after the Run, at (-40, 0, -40)")
	expect_eq(_count_of(buildings, ATTRACTION), 1, "tourism_attraction.glb models in %Buildings 4.25 s after the Run")
	expect_eq(_count_of(buildings, HOTEL), 1, "tourism_hotel.glb models in %Buildings 4.25 s after the Run")
	expect_eq(_count_of(buildings, SITE), 0, "Construction sites in %Buildings 4.25 s after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4.25 s after the Run")
	expect_eq(_live(buildings).size(), 22, "Buildings in %Buildings 4.25 s after the Run (the 20 houses, the attraction and the hotel)")


func AC12_after_contract_and_remove_hotel_once_the_models_stand_nothing_stands_on_either_cell_within_one_frame() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, BUILD, "AC-12"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(ATTRACTION_CELL), ATTRACTION, "Setup: 4.25 s after the Run, at the attraction's cell"):
		return
	if not _expect_kind_at(buildings, _cell(HOTEL_CELL), HOTEL, "Setup: 4.25 s after the Run, at the hotel's cell"):
		return
	_expect_nothing_after_removal(stage, buildings, "once the models stood")


func AC12_after_contract_and_remove_hotel_while_the_sites_stand_nothing_stands_on_either_cell_within_one_frame() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, BUILD, "AC-12"):
		return
	if not _expect_kind_at(buildings, _cell(ATTRACTION_CELL), SITE, "Setup: once the lines have run, at the attraction's cell"):
		return
	if not _expect_kind_at(buildings, _cell(HOTEL_CELL), SITE, "Setup: once the lines have run, at the hotel's cell"):
		return
	_expect_nothing_after_removal(stage, buildings, "while their sites stood")


# --- Assets needed: the models ---------------------------------------------------------------------

## Within its 13 x 13 m lot, standing on the ground, origin at the lot centre, 12.2 m tall (the model note), like every
## building model (spec 027 AC-16). Its look is the user's to judge.
func Assets_the_attraction_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(ATTRACTION, ATTRACTION_HEIGHT)


## Within its 13 x 13 m lot, standing on the ground, origin at the lot centre, 15.0 m tall (the model note): "clearly taller
## than a house".
func Assets_the_hotel_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(HOTEL, HOTEL_HEIGHT)


func Assets_no_CollisionObject3D_under_Buildings_once_the_attraction_and_the_hotel_stand() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, BUILD, "Assets"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(ATTRACTION_CELL), ATTRACTION, "Setup: 4.25 s after the Run"):
		return
	if not _expect_kind_at(buildings, _cell(HOTEL_CELL), HOTEL, "Setup: 4.25 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


# --- AC-13: the City node ----------------------------------------------------------------------------

func AC13_a_new_City_node_has_TourismAttractionCount_0_and_TourismHotelCount_0() -> void:
	var city := _new_city()
	if city == null:
		return
	_expect_number(city, "TourismAttractionCount", 0, TYPE_INT, "a City node made from its script")
	_expect_number(city, "TourismHotelCount", 0, TYPE_INT, "a City node made from its script")
	city.free()


## C2: "The City node has TourismAttractionCount and TourismHotelCount in the inspector", in a Tourism group in module
## order, whole counts with the type and range of HealthBuildingCount, like every building count.
func AC13_the_two_counts_are_the_only_Tourism_properties_in_the_inspector_with_HealthBuildingCounts_type_and_range() -> void:
	var city := _new_city()
	if city == null:
		return
	var exported := _exported_by_name(city)
	var in_group: Array[String] = []
	for property: Dictionary in _exported(city):
		if property["group"] == "Tourism" or (property["name"] as String).begins_with("Tourism"):
			in_group.append(property["name"])
	expect_eq(in_group, ["TourismAttractionCount", "TourismHotelCount"] as Array[String], "The properties of %City in the Tourism group or named Tourism…")
	if not exported.has("HealthBuildingCount"):
		problem("%City does not export HealthBuildingCount.")
		city.free()
		return
	var theirs: Dictionary = exported["HealthBuildingCount"]
	for name in ["TourismAttractionCount", "TourismHotelCount"]:
		if not exported.has(name):
			problem("%%City does not export %s." % name)
			continue
		var mine: Dictionary = exported[name]
		expect_eq(mine["group"], "Tourism", "The inspector group of %%City.%s" % name)
		expect_eq(mine["type"], theirs["type"], "The type of %%City.%s (that of HealthBuildingCount)" % name)
		expect_eq(mine["hint"], theirs["hint"], "The hint of %%City.%s (that of HealthBuildingCount)" % name)
		expect_eq(mine["hint_string"], theirs["hint_string"], "The hint string (range) of %%City.%s (that of HealthBuildingCount)" % name)
	city.free()


func AC13_the_Tourism_group_comes_right_after_the_Environment_group() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var order: Array[String] = []
	for property: Dictionary in _exported(city):
		var group: String = property["group"]
		if order.is_empty() or order[-1] != group:
			order.append(group)
	expect_eq(order.count("Tourism"), 1, "Inspector groups named Tourism among %s" % [order])
	var environment := order.find("Environment")
	expect(environment >= 0 and environment + 1 < order.size() and order[environment + 1] == "Tourism",
			"The inspector groups of %%City are %s: Tourism does not come right after Environment (module order)." % [order])


## C2, AC-13: "Campaigns are not saved and have no inspector property" (D-046), and no tourist count is one either.
func AC13_no_inspector_property_holds_a_campaign_or_a_tourist_count() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		for property: Dictionary in _exported(city):
			var lower: String = (property["name"] as String).to_lower()
			for word in ["campaign", "tourist", "crowding", "bed", "visitor"]:
				if lower.contains(word):
					problem("%%City (%s) exports the inspector property %s." % [holder.scene_file_path, property["name"]])


func AC13_the_sandbox_and_the_City_stage_load_with_both_counts_0() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		_expect_number(city, "TourismAttractionCount", 0, TYPE_INT, "%%City of %s as loaded" % holder.scene_file_path)
		_expect_number(city, "TourismHotelCount", 0, TYPE_INT, "%%City of %s as loaded" % holder.scene_file_path)


## AC-13: "setting them in the inspector shows the models and counts at launch": on the City stage, %City with 1 attraction
## and 1 hotel before it enters the tree; one frame later the two models stand on (1, 2) and (-2, -2) with the 20 houses,
## and a Run reads the counts.
func AC13_set_in_the_inspector_the_counts_show_the_models_and_are_read_at_launch() -> void:
	var stage := open_city_stage(_one_attraction_and_one_hotel)
	var buildings := _stage_node(stage, "Buildings")
	var editor := _stage_editor(stage)
	if buildings == null or editor == null:
		return
	_frame(stage)
	_expect_kind_at(buildings, _cell(ATTRACTION_CELL), ATTRACTION, "At launch with TourismAttractionCount 1 and TourismHotelCount 1, at (20, 0, 40)")
	_expect_kind_at(buildings, _cell(HOTEL_CELL), HOTEL, "At launch with TourismAttractionCount 1 and TourismHotelCount 1, at (-40, 0, -40)")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings at launch")
	expect_eq(run_once(editor, "import Tourism\nprint(Tourism.building_count, Tourism.hotel_count)"), ["1 1"] as Array[String],
			"What a Run of print(Tourism.building_count, Tourism.hotel_count) printed at launch")


## The counts are the city's: a script reads what the City node holds, and its methods change the node's counts.
func AC13_a_script_reads_the_counts_the_City_node_holds_and_changes_them() -> void:
	var sandbox := _open_sandbox()
	var city := _stage_node(sandbox, "City")
	var editor := _editor_in(sandbox)
	if city == null or editor == null:
		return
	if not "TourismAttractionCount" in city or not "TourismHotelCount" in city:
		problem("%City has no property TourismAttractionCount or TourismHotelCount.")
		return
	city.set("TourismAttractionCount", 2)
	city.set("TourismHotelCount", 3)
	expect_eq(run_once(editor, "import Tourism\nprint(Tourism.building_count, Tourism.hotel_count)"), ["2 3"] as Array[String],
			"What a Run printed after %City.TourismAttractionCount = 2 and TourismHotelCount = 3")
	expect_eq(run_once(editor, "import Tourism\nprint(Tourism.contract(), Tourism.remove_hotel())"), ["true true"] as Array[String],
			"What a Run of print(Tourism.contract(), Tourism.remove_hotel()) printed")
	expect_eq(city.get("TourismAttractionCount"), 1, "%City.TourismAttractionCount after a Run of Tourism.contract()")
	expect_eq(city.get("TourismHotelCount"), 2, "%City.TourismHotelCount after a Run of Tourism.remove_hotel()")


# --- AC-14: the Modules panel --------------------------------------------------------------------------

func AC14_the_Modules_panel_has_a_Tourism_section_right_after_Environment() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var environment := titles.find("Environment")
	expect(environment >= 0 and environment + 1 < titles.size() and titles[environment + 1] == "Tourism",
			"The sections of %%ModulesPanel are %s: Tourism does not come right after Environment." % [titles])
	expect(titles.count("Tourism") == 1, "%%ModulesPanel has %d sections titled Tourism." % titles.count("Tourism"))


## "listing the variables and methods of AC-1", with every exported value 0: a new city's values (A3).
func AC14_the_Tourism_section_lists_the_16_variables_and_the_5_methods_of_AC1() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	var section := _section(panel, "Tourism")
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Tourism"]), "Texts in the unfolded section Tourism, in tree order")


func AC14_at_launch_the_Tourism_section_shows_tourists_0_and_hotel_cost_1500() -> void:
	var stage := open_city_stage()
	var panel := _unique(_stage_editor(stage), "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Tourism")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Tourism", "tourists"), "0", "Tourism: the value next to tourists at launch")
	expect_eq(_value_next_to(panel, "Tourism", "hotel_cost"), "1500", "Tourism: the value next to hotel_cost at launch")


# --- Helpers ---------------------------------------------------------------------------------------------

## AC-13: what the inspector sets before launch: %City of the stage copy with 1 attraction and 1 hotel.
func _one_attraction_and_one_hotel(copy: Node) -> void:
	var city := copy.get_node_or_null("%City")
	if city == null:
		problem("The City stage has no node with the scene-unique name City.")
		return
	city.set("TourismAttractionCount", 1)
	city.set("TourismHotelCount", 1)

## AC-12: a Run of Tourism.contract() and Tourism.remove_hotel() leaves nothing on cells (1, 2) and (-2, -2) after one frame
## of the stage; the houses stay.
func _expect_nothing_after_removal(stage: Node, buildings: Node, when: String) -> void:
	if not _run_quiet(stage, REMOVE, "AC-12 contract and remove_hotel"):
		return
	_frame(stage)
	for cell in [ATTRACTION_CELL, HOTEL_CELL]:
		var node := _node_at(buildings, _cell(cell))
		expect(node == null, "One frame after the Run of Tourism.contract() and Tourism.remove_hotel() %s, %s still stands at %s." % [when, node.scene_file_path.get_file() if node != null else "", _v(_cell(cell))])
	expect_eq(_houses(buildings).size(), 20, "Houses in %%Buildings after Tourism.contract() and Tourism.remove_hotel() %s" % when)
	expect_eq(_live(buildings).size(), 20, "Nodes in %%Buildings after Tourism.contract() and Tourism.remove_hotel() %s (the 20 houses)" % when)
