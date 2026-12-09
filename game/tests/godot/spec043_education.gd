extends "res://tests/godot/spec041_emergency.gd"
## Spec 043 - Education: four levels, schools with teachers, seats and months of study. The criteria about the game: AC-24
## (on the City stage, Education.build_school(level) shows a construction site on cell (1, 2) at (20, 0, 40), and 4.25 s
## later the school, high school or university model there; after remove_school nothing stands there within one frame),
## AC-25 (a new City node's seven Education values at 0, in the inspector, with their Health counterparts' types and hints,
## in a group Education after Emergency's, E2), AC-26's Modules panel part (an Education section right after Emergency;
## building_count 1 after a run) and the three models of "Assets needed". AC-26's sandbox boxes are in
## spec043_sandbox_boxes.gd; the Scripting criteria are in game/tests/ProjectH.Scripting.Tests (Education/,
## World/SchoolPlacementTests.cs, CodeAssistance/EducationCodeAssistTests.cs).
##
## This script extends spec 041's checks for their City-stage helpers and, through them, spec 040's (_expect_budget,
## _count_of, _expect_model_on_its_lot, HEIGHT_TOLERANCE), 039's, 037's (_cell, _stage_editor, _run_quiet), 035's (_houses,
## _expect_same_houses, _new_city, _expect_number, _scene_mesh_bounds, LOT), 033's (_stage_node, _frame, _pass,
## _expect_kind_at, _live, _node_at, _v, SITE, SITE_SECONDS, FRAME) and 007's (_section, _unfold, _texts_in,
## _value_next_to, _refresh, _panel_at_zero, _exported, _exported_by_name, SECTION_TEXTS). Like them, it runs only its own
## checks (`_run_all` below).
##
## As the spec says:
## - "the City stage, with the starting city (budget 10000)" is a new copy of CityStage.tscn (open_city_stage): 20 houses
##   on the first 20 cells of the fill order; "Run of a main.ai" is run_once (checks.gd); "once that line has run" is right
##   after the Run;
## - the centre of cell (x, z) is (20x, 0, 20z): cell (1, 2) is (20, 0, 40); "4 seconds of real time later (checked at
##   4.25 s)" is 17 frames of 0.25 s (spec 064); "Each on a fresh starting city" is a new copy of the stage per level;
## - "After remove_school of that level, nothing stands at (20, 0, 40) within one frame": a Run of remove_school once the
##   model stands, then one frame of the stage;
## - "a new City node" is a node made from CityNode.cs, not from a scene; E2 "with the types and hints of their Health
##   counterparts": EducationCapacity has the type, hint and hint string of HealthCapacity, the three school counts those of
##   HealthBuildingCount and the three teacher counts those of HealthStaffCount; all seven sit in an inspector group
##   "Education", which comes right after the group "Emergency".
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec043_education.gd

const SCHOOL := "res://assets/models/buildings/building_school.glb"
const HIGH_SCHOOL := "res://assets/models/buildings/building_high_school.glb"
const UNIVERSITY := "res://assets/models/buildings/building_university.glb"

## The 21st cell of the fill order, the first free cell with the starting 20 houses (E1).
const SCHOOL_CELL := Vector2i(1, 2)

## AC-24: each level, its model and the budget once build_school has run on the starting city (10000 - school_cost).
const LEVELS := {
	"BASIC": {"model": SCHOOL, "budget": 8000.0},
	"MIDDLE": {"model": HIGH_SCHOOL, "budget": 7000.0},
	"ADVANCED": {"model": UNIVERSITY, "budget": 5000.0},
}

## "Assets needed": each model's height including its lot (the model notes: 7.8, 10.3 and 11.4 m).
const MODEL_HEIGHTS := {SCHOOL: 7.8, HIGH_SCHOOL: 10.3, UNIVERSITY: 11.4}

## E2: each Education property and its Health counterpart.
const EDUCATION_COUNTERPARTS := {
	"EducationCapacity": "HealthCapacity",
	"EducationBasicSchools": "HealthBuildingCount",
	"EducationMiddleSchools": "HealthBuildingCount",
	"EducationAdvancedSchools": "HealthBuildingCount",
	"EducationBasicTeachers": "HealthStaffCount",
	"EducationMiddleTeachers": "HealthStaffCount",
	"EducationAdvancedTeachers": "HealthStaffCount",
	"EducationResearchCentres": "HealthBuildingCount", # changed by spec 060 (C1): a count in the Education group, like the schools
}

const EDUCATION_CHECKS: Array[String] = [
	"AC24_right_after_build_school_BASIC_the_budget_is_8000_and_a_site_stands_at_20_0_40",
	"AC24_right_after_build_school_BASIC_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC24_four_and_a_quarter_seconds_after_build_school_BASIC_the_site_has_given_way_to_the_school_model_at_20_0_40",
	"AC24_after_remove_school_BASIC_nothing_stands_at_20_0_40_within_one_frame",
	"AC24_right_after_build_school_MIDDLE_the_budget_is_7000_and_a_site_stands_at_20_0_40",
	"AC24_four_and_a_quarter_seconds_after_build_school_MIDDLE_the_site_has_given_way_to_the_high_school_model_at_20_0_40",
	"AC24_after_remove_school_MIDDLE_nothing_stands_at_20_0_40_within_one_frame",
	"AC24_right_after_build_school_ADVANCED_the_budget_is_5000_and_a_site_stands_at_20_0_40",
	"AC24_four_and_a_quarter_seconds_after_build_school_ADVANCED_the_site_has_given_way_to_the_university_model_at_20_0_40",
	"AC24_after_remove_school_ADVANCED_nothing_stands_at_20_0_40_within_one_frame",
	"Assets_the_school_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_the_high_school_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_the_university_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_no_CollisionObject3D_under_Buildings_once_the_school_stands",
	"AC25_a_new_City_node_has_the_seven_Education_values_at_0",
	"AC25_the_inspector_shows_the_seven_Education_properties",
	"AC25_E2_each_Education_property_has_the_type_hint_and_range_of_its_Health_counterpart_in_an_Education_group",
	"AC25_E2_the_Education_group_comes_right_after_the_Emergency_group",
	"AC25_the_sandbox_and_the_City_stage_load_with_every_Education_value_0",
	"AC25_a_script_reads_the_EducationBasicSchools_and_EducationBasicTeachers_set_on_the_City_node",
	"AC26_the_Modules_panel_has_an_Education_section_right_after_Emergency",
	"AC26_the_Education_section_lists_the_10_variables_and_the_9_methods_of_AC1",
	"AC26_after_a_run_that_calls_build_school_BASIC_the_section_shows_building_count_1_at_its_next_refresh",
]


func _run_all() -> void:
	await process_frame
	for check in EDUCATION_CHECKS:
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


# --- AC-24: schools on the City stage --------------------------------------------------------------------

func AC24_right_after_build_school_BASIC_the_budget_is_8000_and_a_site_stands_at_20_0_40() -> void:
	_expect_site_right_after("BASIC")


func AC24_right_after_build_school_BASIC_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, _build_program("BASIC"), "AC-24"):
		return
	_expect_same_houses(before, "after the Run of Education.build_school(EducationLevel.BASIC)")


func AC24_four_and_a_quarter_seconds_after_build_school_BASIC_the_site_has_given_way_to_the_school_model_at_20_0_40() -> void:
	_expect_model_after_the_site("BASIC")


func AC24_after_remove_school_BASIC_nothing_stands_at_20_0_40_within_one_frame() -> void:
	_expect_nothing_after_remove("BASIC")


func AC24_right_after_build_school_MIDDLE_the_budget_is_7000_and_a_site_stands_at_20_0_40() -> void:
	_expect_site_right_after("MIDDLE")


func AC24_four_and_a_quarter_seconds_after_build_school_MIDDLE_the_site_has_given_way_to_the_high_school_model_at_20_0_40() -> void:
	_expect_model_after_the_site("MIDDLE")


func AC24_after_remove_school_MIDDLE_nothing_stands_at_20_0_40_within_one_frame() -> void:
	_expect_nothing_after_remove("MIDDLE")


func AC24_right_after_build_school_ADVANCED_the_budget_is_5000_and_a_site_stands_at_20_0_40() -> void:
	_expect_site_right_after("ADVANCED")


func AC24_four_and_a_quarter_seconds_after_build_school_ADVANCED_the_site_has_given_way_to_the_university_model_at_20_0_40() -> void:
	_expect_model_after_the_site("ADVANCED")


func AC24_after_remove_school_ADVANCED_nothing_stands_at_20_0_40_within_one_frame() -> void:
	_expect_nothing_after_remove("ADVANCED")


# --- Assets needed: the three models ---------------------------------------------------------------------

## Within its 13 x 13 m lot, standing on the ground, origin at the lot centre, like every building model (spec 027 AC-16).
## The model notes give 12.8 x 12.8 m and the heights of MODEL_HEIGHTS. Their look is the user's to judge.
func Assets_the_school_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(SCHOOL, MODEL_HEIGHTS[SCHOOL])


func Assets_the_high_school_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(HIGH_SCHOOL, MODEL_HEIGHTS[HIGH_SCHOOL])


func Assets_the_university_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(UNIVERSITY, MODEL_HEIGHTS[UNIVERSITY])


func Assets_no_CollisionObject3D_under_Buildings_once_the_school_stands() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, _build_program("BASIC"), "Assets"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(SCHOOL_CELL), SCHOOL, "Setup: 4.25 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


# --- AC-25: the City node --------------------------------------------------------------------------------

func AC25_a_new_City_node_has_the_seven_Education_values_at_0() -> void:
	var city := _new_city()
	if city == null:
		return
	for name: String in EDUCATION_COUNTERPARTS:
		_expect_number(city, name, 0, TYPE_FLOAT if name == "EducationCapacity" else TYPE_INT, "a City node made from its script")
	city.free()


func AC25_the_inspector_shows_the_seven_Education_properties() -> void:
	var city := _new_city()
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in EDUCATION_COUNTERPARTS:
		expect(exported.has(name), "A City node made from its script does not show %s in the inspector (no exported property)." % name)
	city.free()


func AC25_E2_each_Education_property_has_the_type_hint_and_range_of_its_Health_counterpart_in_an_Education_group() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in EDUCATION_COUNTERPARTS:
		var counterpart: String = EDUCATION_COUNTERPARTS[name]
		if not exported.has(name):
			problem("%%City does not export %s." % name)
			continue
		if not exported.has(counterpart):
			problem("Setup: %%City does not export %s." % counterpart)
			continue
		var mine: Dictionary = exported[name]
		var theirs: Dictionary = exported[counterpart]
		expect_eq(mine["group"], "Education", "The inspector group of %%City.%s" % name)
		expect_eq(mine["type"], theirs["type"], "The type of %%City.%s (that of %s)" % [name, counterpart])
		expect_eq(mine["hint"], theirs["hint"], "The hint of %%City.%s (that of %s)" % [name, counterpart])
		expect_eq(mine["hint_string"], theirs["hint_string"], "The hint string (range) of %%City.%s (that of %s)" % [name, counterpart])


## E2: "in a group Education after Emergency's": in the order of %City's exported properties, the Education group follows
## the Emergency group directly, and each of the two is there once.
func AC25_E2_the_Education_group_comes_right_after_the_Emergency_group() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var order: Array[String] = []
	for property: Dictionary in _exported(city):
		var group: String = property["group"]
		if order.is_empty() or order[-1] != group:
			order.append(group)
	expect_eq(order.count("Emergency"), 1, "Inspector groups named Emergency among %s" % [order])
	expect_eq(order.count("Education"), 1, "Inspector groups named Education among %s" % [order])
	var emergency := order.find("Emergency")
	expect(emergency >= 0 and emergency + 1 < order.size() and order[emergency + 1] == "Education",
			"The inspector groups of %%City are %s: Education does not come right after Emergency." % [order])


func AC25_the_sandbox_and_the_City_stage_load_with_every_Education_value_0() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		var where := "%%City of %s as loaded" % holder.scene_file_path
		for name: String in EDUCATION_COUNTERPARTS:
			_expect_number(city, name, 0, TYPE_FLOAT if name == "EducationCapacity" else TYPE_INT, where)


## The properties are the city's own values (E2, "Each reads and writes the city"): what the inspector sets is what a script reads.
func AC25_a_script_reads_the_EducationBasicSchools_and_EducationBasicTeachers_set_on_the_City_node() -> void:
	var sandbox := _open_sandbox()
	var city := _stage_node(sandbox, "City")
	var editor := _editor_in(sandbox)
	if city == null or editor == null:
		return
	for name in ["EducationBasicSchools", "EducationBasicTeachers", "EducationAdvancedSchools"]:
		if not name in city:
			problem("%%City has no property %s." % name)
			return
	city.set("EducationBasicSchools", 2)
	city.set("EducationBasicTeachers", 4)
	city.set("EducationAdvancedSchools", 1)
	expect_eq(run_once(editor, "import Education\nprint(Education.schools(EducationLevel.BASIC), Education.teachers(EducationLevel.BASIC), Education.building_count)"),
			["2 4 3"] as Array[String],
			"What a Run printed after %City.EducationBasicSchools = 2, EducationBasicTeachers = 4 and EducationAdvancedSchools = 1")
	expect_eq(run_once(editor, "import Education\nprint(Education.fire_staff(EducationLevel.BASIC))"), ["true"] as Array[String],
			"What a Run of print(Education.fire_staff(EducationLevel.BASIC)) printed")
	expect_eq(city.get("EducationBasicTeachers"), 3, "%City.EducationBasicTeachers after a Run of fire_staff(EducationLevel.BASIC)")


# --- AC-26: the Modules panel --------------------------------------------------------------------------

func AC26_the_Modules_panel_has_an_Education_section_right_after_Emergency() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var emergency := titles.find("Emergency")
	expect(emergency >= 0 and emergency + 1 < titles.size() and titles[emergency + 1] == "Education",
			"The sections of %%ModulesPanel are %s: Education does not come right after Emergency." % [titles])
	expect(titles.count("Education") == 1, "%%ModulesPanel has %d sections titled Education." % titles.count("Education"))


## "listing the variables and methods of AC-1", with every exported value 0: a new city's values, all 0 (B4).
func AC26_the_Education_section_lists_the_10_variables_and_the_9_methods_of_AC1() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	var section := _section(panel, "Education")
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Education"]), "Texts in the unfolded section Education, in tree order")


func AC26_after_a_run_that_calls_build_school_BASIC_the_section_shows_building_count_1_at_its_next_refresh() -> void:
	var stage := open_city_stage()
	var editor := _stage_editor(stage)
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Education")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Education", "building_count"), "0", "Education: the value next to building_count before the run")
	var printed := run_once(editor, "import Education\nprint(Education.build_school(EducationLevel.BASIC))")
	expect_eq(printed, ["true"] as Array[String], "What the run of Education.build_school(EducationLevel.BASIC) printed")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Education", "building_count"), "1", "Education: the value next to building_count at the panel's next refresh")


# --- Helpers ---------------------------------------------------------------------------------------------

func _build_program(level: String) -> String:
	return "import Education\nEducation.build_school(EducationLevel.%s)" % level


## AC-24: right after the Run of build_school(level) on the starting city, the budget is 10000 - school_cost(level) and a
## construction site stands on cell (1, 2); the 20 houses stay.
func _expect_site_right_after(level: String) -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, _build_program(level), "AC-24"):
		return
	_expect_budget(city, LEVELS[level]["budget"], "right after the Run of Education.build_school(EducationLevel.%s)" % level)
	_expect_kind_at(buildings, _cell(SCHOOL_CELL), SITE, "Right after the Run of Education.build_school(EducationLevel.%s)" % level)
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings right after the Run")


## AC-24: 4.25 s after the Run, the site has given way to the level's model on cell (1, 2); no site is left, the houses stay.
func _expect_model_after_the_site(level: String) -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var model: String = LEVELS[level]["model"]
	if not _run_quiet(stage, _build_program(level), "AC-24"):
		return
	if not _expect_kind_at(buildings, _cell(SCHOOL_CELL), SITE, "Setup: right after the Run"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(SCHOOL_CELL), model, "4.25 s after the Run of Education.build_school(EducationLevel.%s)" % level)
	expect_eq(_count_of(buildings, model), 1, "%s models in %%Buildings 4.25 s after the Run" % model.get_file())
	expect_eq(_count_of(buildings, SITE), 0, "Construction sites in %Buildings 4.25 s after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4.25 s after the Run")


## AC-24: once the model stands, a Run of remove_school(level) leaves nothing on cell (1, 2) after one frame.
func _expect_nothing_after_remove(level: String) -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var model: String = LEVELS[level]["model"]
	if not _run_quiet(stage, _build_program(level), "AC-24"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(SCHOOL_CELL), model, "Setup: 4.25 s after the Run of build_school"):
		return
	if not _run_quiet(stage, "import Education\nEducation.remove_school(EducationLevel.%s)" % level, "AC-24 remove_school"):
		return
	_frame(stage)
	var node := _node_at(buildings, _cell(SCHOOL_CELL))
	expect(node == null, "One frame after the Run of Education.remove_school(EducationLevel.%s), %s still stands at %s." % [level, node.scene_file_path.get_file() if node != null else "", _v(_cell(SCHOOL_CELL))])
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings after remove_school")
