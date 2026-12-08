extends "res://tests/godot/spec039_offices.gd"
## Spec 040 - Security: police stations, crewed patrol cars, prisons and a crime index that lowers happiness. The criteria
## about the game: AC-26 (on the City stage, build_prison() alone changes nothing; Security.expand() shows a construction
## site on cell (1, 2) at (20, 0, 40) and the police station model there 4.25 s later; expand() then build_prison() shows
## a site on cell (2, 2) at (40, 0, 40) and the prison model there 4.25 s later), the two models of "Assets needed",
## AC-27 (a new City node's five Security properties at 0, in the inspector, with Health's hints, G2), AC-20's inspector
## part as restated by spec 044 (no property outside Education for educated people) and AC-28's Modules panel part (a Security section after Offices; building_count
## 1 after a run). AC-28's sandbox boxes are in spec040_sandbox_boxes.gd; the Scripting criteria are in
## game/tests/ProjectH.Scripting.Tests (Security/, World/SecurityPlacementTests.cs, CodeAssistance/SecurityCodeAssistTests.cs).
##
## This script extends spec 039's checks for their City-stage helpers and, through them, spec 037's (_cell, _stage_editor,
## _run_quiet), spec 035's (_houses, _expect_same_houses, _new_city, _expect_number, _scene_mesh_bounds, LOT), spec 033's
## (_stage_node, _frame, _pass, _expect_kind_at, _live, _node_at, _v, SITE, SITE_SECONDS, FRAME) and spec 007's
## (_section, _unfold, _texts_in, _value_next_to, _refresh, _panel_at_zero, _exported_by_name, SECTION_TEXTS). Like them,
## it runs only its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage, with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order and a budget of 10000; "Run of a main.ai" is run_once (checks.gd);
## - the centre of cell (x, z) is (20x, 0, 20z): cell (1, 2) is (20, 0, 40) and cell (2, 2) is (40, 0, 40); "4 seconds of
##   real time later (checked at 4.25 s)" is 17 frames of 0.25 s (spec 064);
## - "a new City node" is a node made from CityNode.cs, not from a scene;
## - G2 "like Health's, with Health's hints": SecurityCrime and SecurityCapacity have the type, hint and hint string of
##   HealthDemand and HealthCapacity (no range hint); the three counts those of HealthBuildingCount; all five sit in an
##   inspector group "Security", as Health's sit in "Health".
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec040_security.gd

const STATION := "res://assets/models/buildings/building_police_station.glb"
const PRISON := "res://assets/models/buildings/building_prison.glb"

## The 21st cell of the fill order, the first free cell with the starting 20 houses (G1).
const STATION_CELL := Vector2i(1, 2)

## The first free cell in fill order among the 8 around (1, 2) (G1, D-116).
const PRISON_CELL := Vector2i(2, 2)

const SECURITY_EXPAND_PROGRAM := "import Security\nSecurity.expand()"
const EXPAND_AND_PRISON_PROGRAM := "import Security\nSecurity.expand()\nSecurity.build_prison()"

## Table H: the starting city's budget less one station, and less a station and a prison.
const BUDGET_AFTER_STATION := 7500.0
const BUDGET_AFTER_PRISON := 3500.0
const STARTING_BUDGET := 10000.0

## "Assets needed": the heights the model notes give, including the lot.
const STATION_HEIGHT := 10.1
const PRISON_HEIGHT := 7.6
const HEIGHT_TOLERANCE := 1.0

## G2: each Security property and its Health counterpart.
const SECURITY_COUNTERPARTS := {
	"SecurityCrime": "HealthDemand",
	"SecurityCapacity": "HealthCapacity",
	"SecurityBuildingCount": "HealthBuildingCount",
	"SecurityStaffCount": "HealthBuildingCount",
	"SecurityPrisonCount": "HealthBuildingCount",
}

const SECURITY_CHECKS: Array[String] = [
	"AC26_build_prison_alone_returns_false_the_budget_stays_10000_and_no_prison_or_site_appears",
	"AC26_right_after_expand_the_budget_is_7500_and_a_site_stands_at_20_0_40",
	"AC26_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC26_four_and_a_quarter_seconds_after_expand_the_site_has_given_way_to_the_police_station_model_at_20_0_40",
	"AC26_right_after_expand_and_build_prison_the_budget_is_3500_and_a_site_stands_at_40_0_40",
	"AC26_four_and_a_quarter_seconds_after_expand_and_build_prison_one_prison_model_stands_at_40_0_40",
	"Assets_the_police_station_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_the_prison_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_no_CollisionObject3D_under_Buildings_once_the_station_and_the_prison_stand",
	"AC27_a_new_City_node_has_the_five_Security_values_at_0",
	"AC27_the_inspector_shows_the_five_Security_properties",
	"AC27_G2_each_Security_property_has_the_type_hint_and_range_of_its_Health_counterpart_in_a_Security_group",
	"AC27_the_sandbox_and_the_City_stage_load_with_every_Security_value_0",
	"AC27_a_script_reads_the_SecurityBuildingCount_set_on_the_City_node",
	"AC20_restated_by_044_no_inspector_property_outside_Education_names_educated_people",
	"AC28_the_Modules_panel_has_a_Security_section_right_after_Offices",
	"AC28_the_Security_section_lists_the_14_variables_and_the_6_methods_of_AC1",
	"AC28_after_a_run_that_calls_Security_expand_the_section_shows_building_count_1_at_its_next_refresh",
]


func _run_all() -> void:
	await process_frame
	for check in SECURITY_CHECKS:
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


# --- AC-26: the City stage ----------------------------------------------------------------------------

func AC26_build_prison_alone_returns_false_the_budget_stays_10000_and_no_prison_or_site_appears() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	var editor := _stage_editor(stage)
	if buildings == null or city == null or editor == null:
		return
	expect_eq(run_once(editor, "import Security\nprint(Security.build_prison())"), ["false"] as Array[String],
			"What the Run of print(Security.build_prison()) printed on the starting city (no police station)")
	_expect_budget(city, STARTING_BUDGET, "right after the Run of Security.build_prison()")
	for when in ["right after the Run", "4.25 s after the Run"]:
		if when != "right after the Run":
			_pass(stage, SITE_SECONDS + FRAME)
		var others: Array[String] = []
		for child in _live(buildings):
			if not is_look(child, HOUSE):
				others.append("%s at %s" % [child.scene_file_path.get_file(), _v((child as Node3D).global_position)])
		expect(others.is_empty(), "%s of Security.build_prison(): %%Buildings holds %s besides the houses; no prison or site appears." % [when, others])
		expect_eq(_houses(buildings).size(), 20, "Houses in %%Buildings %s" % when)


func AC26_right_after_expand_the_budget_is_7500_and_a_site_stands_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, SECURITY_EXPAND_PROGRAM, "AC-26"):
		return
	_expect_budget(city, BUDGET_AFTER_STATION, "right after the Run of Security.expand()")
	_expect_kind_at(buildings, _cell(STATION_CELL), SITE, "Right after the Run of Security.expand()")
	expect_eq(_live(buildings).size(), 21, "Children of %Buildings right after the Run (20 houses and the station's site)")


func AC26_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, SECURITY_EXPAND_PROGRAM, "AC-26"):
		return
	_expect_same_houses(before, "after the Run of Security.expand()")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings right after the Run")


func AC26_four_and_a_quarter_seconds_after_expand_the_site_has_given_way_to_the_police_station_model_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, SECURITY_EXPAND_PROGRAM, "AC-26"):
		return
	if not _expect_kind_at(buildings, _cell(STATION_CELL), SITE, "Setup: right after the Run"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(STATION_CELL), STATION, "4.25 s after the Run of Security.expand()")
	expect_eq(_count_of(buildings, STATION), 1, "Police station models in %Buildings 4.25 s after the Run")
	expect_eq(_count_of(buildings, SITE), 0, "Construction sites in %Buildings 4.25 s after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4.25 s after the Run")


func AC26_right_after_expand_and_build_prison_the_budget_is_3500_and_a_site_stands_at_40_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, EXPAND_AND_PRISON_PROGRAM, "AC-26"):
		return
	_expect_budget(city, BUDGET_AFTER_PRISON, "right after the Run of Security.expand() and Security.build_prison()")
	_expect_kind_at(buildings, _cell(PRISON_CELL), SITE, "Right after the Run of Security.expand() and Security.build_prison()")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings right after the Run")


func AC26_four_and_a_quarter_seconds_after_expand_and_build_prison_one_prison_model_stands_at_40_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND_AND_PRISON_PROGRAM, "AC-26"):
		return
	if not _expect_kind_at(buildings, _cell(PRISON_CELL), SITE, "Setup: right after the Run"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(PRISON_CELL), PRISON, "4.25 s after the Run of Security.expand() and Security.build_prison()")
	_expect_kind_at(buildings, _cell(STATION_CELL), STATION, "4.25 s after the Run of Security.expand() and Security.build_prison()")
	expect_eq(_count_of(buildings, PRISON), 1, "Prison models in %Buildings 4.25 s after the Run")
	expect_eq(_count_of(buildings, STATION), 1, "Police station models in %Buildings 4.25 s after the Run")


# --- Assets needed: the two models ---------------------------------------------------------------------

## Within its 13 x 13 m lot, standing on the ground, origin at the lot centre, like every building model (spec 027 AC-16).
## The model note gives 12.8 x 12.8 x 10.1 m. Its look is the user's to judge.
func Assets_the_police_station_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(STATION, STATION_HEIGHT)


## The model note gives 12.8 x 12.8 x 7.6 m.
func Assets_the_prison_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(PRISON, PRISON_HEIGHT)


func Assets_no_CollisionObject3D_under_Buildings_once_the_station_and_the_prison_stand() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND_AND_PRISON_PROGRAM, "Assets"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(PRISON_CELL), PRISON, "Setup: 4.25 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


# --- AC-27: the City node --------------------------------------------------------------------------------

func AC27_a_new_City_node_has_the_five_Security_values_at_0() -> void:
	var city := _new_city()
	if city == null:
		return
	for name: String in SECURITY_COUNTERPARTS:
		var whole := name.ends_with("Count")
		_expect_number(city, name, 0, TYPE_INT if whole else TYPE_FLOAT, "a City node made from its script")
	city.free()


func AC27_the_inspector_shows_the_five_Security_properties() -> void:
	var city := _new_city()
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in SECURITY_COUNTERPARTS:
		expect(exported.has(name), "A City node made from its script does not show %s in the inspector (no exported property)." % name)
	city.free()


func AC27_G2_each_Security_property_has_the_type_hint_and_range_of_its_Health_counterpart_in_a_Security_group() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in SECURITY_COUNTERPARTS:
		var counterpart: String = SECURITY_COUNTERPARTS[name]
		if not exported.has(name):
			problem("%%City does not export %s." % name)
			continue
		if not exported.has(counterpart):
			problem("Setup: %%City does not export %s." % counterpart)
			continue
		var mine: Dictionary = exported[name]
		var theirs: Dictionary = exported[counterpart]
		expect_eq(mine["group"], "Security", "The inspector group of %%City.%s" % name)
		expect_eq(mine["type"], theirs["type"], "The type of %%City.%s (that of %s)" % [name, counterpart])
		expect_eq(mine["hint"], theirs["hint"], "The hint of %%City.%s (that of %s)" % [name, counterpart])
		expect_eq(mine["hint_string"], theirs["hint_string"], "The hint string (range) of %%City.%s (that of %s)" % [name, counterpart])


func AC27_the_sandbox_and_the_City_stage_load_with_every_Security_value_0() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		var where := "%%City of %s as loaded" % holder.scene_file_path
		for name: String in SECURITY_COUNTERPARTS:
			var whole := name.ends_with("Count")
			_expect_number(city, name, 0, TYPE_INT if whole else TYPE_FLOAT, where)


## The properties are the city's own values (A4): what the inspector sets is what a script reads.
func AC27_a_script_reads_the_SecurityBuildingCount_set_on_the_City_node() -> void:
	var sandbox := _open_sandbox()
	var city := _stage_node(sandbox, "City")
	var editor := _editor_in(sandbox)
	if city == null or editor == null:
		return
	if not "SecurityBuildingCount" in city:
		problem("%City has no property SecurityBuildingCount.")
		return
	city.set("SecurityBuildingCount", 2)
	expect_eq(run_once(editor, "import Security\nprint(Security.building_count, Security.car_count)"), ["2 6"] as Array[String],
			"What a Run of print(Security.building_count, Security.car_count) printed after %City.SecurityBuildingCount = 2")


## AC-20, restated by spec 044: its second sentence ("there is no way for scripts, the inspector or the host to set
## educated people") goes, since spec 043 lets the host set the levels. What stays is spec 039's guard and spec 044's
## Contract ("No new public names"): no inspector property outside the Education group names educated people.
func AC20_restated_by_044_no_inspector_property_outside_Education_names_educated_people() -> void:
	var city := _new_city()
	if city == null:
		return
	var exported := _exported_by_name(city)
	expect(exported.has("SecurityCrime"), "Setup: a City node made from its script does not export SecurityCrime (spec 040 G2).")
	# Restated by spec 043 (its note for the qa-agent): the Education group's own properties (E2) are left out; every other
	# property is guarded (spec 044 adds no public name).
	for name: String in exported:
		if name.begins_with("Education"):
			continue
		expect(not name.to_lower().contains("educat"), "%%City exports %s: no property outside Education names educated people (AC-20 as restated by spec 044)." % name)
	city.free()


# --- AC-28: the Modules panel --------------------------------------------------------------------------

func AC28_the_Modules_panel_has_a_Security_section_right_after_Offices() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var offices := titles.find("Offices")
	expect(offices >= 0 and offices + 1 < titles.size() and titles[offices + 1] == "Security",
			"The sections of %%ModulesPanel are %s: Security does not come right after Offices." % [titles])
	expect(titles.count("Security") == 1, "%%ModulesPanel has %d sections titled Security." % titles.count("Security"))


## "listing the variables and methods of AC-1", with every exported value 0: a new city's values (build_cost 2500,
## prison_cost 4000).
func AC28_the_Security_section_lists_the_14_variables_and_the_6_methods_of_AC1() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	var section := _section(panel, "Security")
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Security"]), "Texts in the unfolded section Security, in tree order")


func AC28_after_a_run_that_calls_Security_expand_the_section_shows_building_count_1_at_its_next_refresh() -> void:
	var stage := open_city_stage()
	var editor := _stage_editor(stage)
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Security")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Security", "building_count"), "0", "Security: the value next to building_count before the run")
	var printed := run_once(editor, "import Security\nprint(Security.expand())")
	expect_eq(printed, ["true"] as Array[String], "What the run of Security.expand() printed")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Security", "building_count"), "1", "Security: the value next to building_count at the panel's next refresh")
	expect_eq(_value_next_to(panel, "Security", "car_count"), "3", "Security: the value next to car_count at the panel's next refresh")


# --- Helpers ---------------------------------------------------------------------------------------------

func _expect_budget(city: Node, expected: float, when: String) -> void:
	var budget: Variant = city.get("EconomyBudget")
	expect((typeof(budget) == TYPE_FLOAT or typeof(budget) == TYPE_INT) and absf(float(budget) - expected) <= 0.001,
			"%%City.EconomyBudget %s: expected %s, got %s." % [when, expected, budget])


## Spec 066 V1, V2: a model of a type with three looks counts in any of its variants, each on the cell that shows it.
func _count_of(buildings: Node, model: String) -> int:
	var count := 0
	for child in _live(buildings):
		if is_look(child, model):
			count += 1
	return count


func _expect_model_on_its_lot(model: String, height: float) -> void:
	if not ResourceLoader.exists(model):
		problem("%s does not exist." % model)
		return
	var scene := load(model) as PackedScene
	if scene == null:
		problem("%s is not a scene." % model)
		return
	var bounds := _scene_mesh_bounds(scene)
	if bounds.size == Vector3.ZERO:
		problem("%s has no mesh." % model)
		return
	expect(bounds.size.x <= LOT, "%s is %.2f m wide on X; at most 13." % [model, bounds.size.x])
	expect(bounds.size.z <= LOT, "%s is %.2f m wide on Z; at most 13." % [model, bounds.size.z])
	expect(absf(bounds.position.y) <= 0.05, "%s has its bottom at y = %.3f; expected 0 within 0.05." % [model, bounds.position.y])
	expect(absf(bounds.size.y - height) <= HEIGHT_TOLERANCE, "%s is %.2f m tall; the model note gives %.1f m (within %.1f)." % [model, bounds.size.y, height, HEIGHT_TOLERANCE])
	var centre := bounds.get_center()
	expect(absf(centre.x) <= 0.5 and absf(centre.z) <= 0.5,
			"%s: its meshes are centred on (%.2f, %.2f) in X and Z; the origin is at the lot centre, within 0.5 m." % [model, centre.x, centre.z])
