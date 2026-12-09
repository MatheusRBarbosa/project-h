extends "res://tests/godot/spec056_service_placement.gd"
## Spec 060 - Research centre: a building of its own that gives offices and high-tech workshops 10 % more revenue per worker.
## The criteria about the City stage and the City node: AC-9 (a Run of Education.build_research_centre(6, -4) on the starting
## city: budget 4000, spec 064's construction site at (120, 0, -80), the research centre model there 4.25 s later, both facing
## -Z, the 20 houses unchanged; remove_research_centre() leaves nothing there within one frame), AC-10 (EducationResearchCentres
## on the City node: its group and place, a value set before launch shows the model on (1, 2) with no site, a value raised
## while the stage runs shows a site first, a Run of build_research_centre() makes the property read 1) and C1's model (Assets
## needed: within its lot, on y 0, origin at the lot centre). The Modules panel and the sandbox (AC-12) are in
## spec060_editor_and_sandbox.gd; the Scripting criteria in game/tests/ProjectH.Scripting.Tests/Research/.
##
## This script extends spec 056's checks for their City-stage helpers and, through them, those of specs 048 to 007
## (_stage_node, _frame, _pass, _expect_kind_at, _node_at, _houses, _expect_same_houses, _count_of, _expect_budget,
## _run_quiet, _cell, _live, _v, _new_city, _expect_number, _scene_mesh_bounds, _exported, _exported_by_name, _range_of,
## _open_sandbox, _editor_in, SITE, SITE_SECONDS, FRAME, LOT). Like them, it runs only its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage (the starting city: 20 houses, budget 10000)" is a new copy of CityStage.tscn (open_city_stage);
##   "a Run of ..." is run_once (checks.gd) of that program with its import;
## - cell (6, -4) is centred at (120, 0, -80); x and z are even, so everything on it faces -Z, a yaw of 180 (D-176, D-177);
##   cell (1, 2), the 21st of the fill order, is centred at (20, 0, 40) and faces +X, a yaw of 90;
## - "4 s of real time later (checked after 4.25 s)" is spec 064's site time and one frame of 0.25 s more.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec060_research_centre.gd

const RESEARCH_CENTRE := "res://assets/models/buildings/building_research_centre.glb"

## AC-9: the chosen cell; AC-10: the first free cell of the fill order with the starting 20 houses.
const RESEARCH_CELL := Vector2i(6, -4)
const RESEARCH_FILL_CELL := Vector2i(1, 2)

const BUILD_ON_CELL := "import Education\nEducation.build_research_centre(6, -4)"

## The model note: 12.8 x 12.8 x 9.9 m including its lot (the committed model measures 10.04 m high).
const RESEARCH_HEIGHT := 9.9

const RESEARCH_CHECKS: Array[String] = [
	"AC9_right_after_the_Run_the_budget_is_4000_and_a_site_stands_at_120_0_minus80_facing_minus_Z",
	"AC9_right_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC9_four_and_a_quarter_seconds_later_the_research_centre_model_stands_at_120_0_minus80_facing_minus_Z",
	"AC9_after_remove_research_centre_nothing_stands_at_120_0_minus80_within_one_frame",
	"AC10_a_new_City_node_has_EducationResearchCentres_0",
	"AC10_EducationResearchCentres_is_a_whole_number_from_0_in_the_Education_group_right_after_EducationAdvancedTeachers",
	"AC10_the_sandbox_and_the_City_stage_load_with_EducationResearchCentres_0",
	"AC10_set_to_1_before_launch_the_model_stands_on_20_0_40_right_after_Ready_with_no_site_facing_plus_X",
	"AC10_set_to_1_before_launch_a_Run_prints_research_centres_1",
	"AC10_raised_from_0_to_1_while_the_stage_runs_a_site_stands_at_20_0_40_within_one_frame_and_the_model_4_25_s_later",
	"AC10_a_Run_of_build_research_centre_makes_EducationResearchCentres_read_1",
	"Assets_the_research_centre_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_no_CollisionObject3D_under_Buildings_once_the_research_centre_stands",
]


func _run_all() -> void:
	await process_frame
	for check in RESEARCH_CHECKS:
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


# --- AC-9: a research centre on a chosen cell of the City stage -------------------------------------------

func AC9_right_after_the_Run_the_budget_is_4000_and_a_site_stands_at_120_0_minus80_facing_minus_Z() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, BUILD_ON_CELL, "AC-9"):
		return
	_expect_budget(city, 4000.0, "right after the Run of Education.build_research_centre(6, -4)")
	if not _expect_kind_at(buildings, _cell(RESEARCH_CELL), SITE, "Right after the Run of Education.build_research_centre(6, -4), at (120, 0, -80)"):
		return
	expect_eq(look_yaw(RESEARCH_CELL), 180.0, "Setup: the facing of cell (6, -4) (checks.gd look_yaw)")
	expect_turned(_node_at(buildings, _cell(RESEARCH_CELL)), 180.0, "Right after the Run, the site on (6, -4)")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings right after the Run")
	expect_eq(_live(buildings).size(), 21, "Nodes in %Buildings right after the Run (the 20 houses and the site)")


func AC9_right_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, BUILD_ON_CELL, "AC-9"):
		return
	_expect_same_houses(before, "right after the Run of Education.build_research_centre(6, -4)")


func AC9_four_and_a_quarter_seconds_later_the_research_centre_model_stands_at_120_0_minus80_facing_minus_Z() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	if not _run_quiet(stage, BUILD_ON_CELL, "AC-9"):
		return
	if not _expect_kind_at(buildings, _cell(RESEARCH_CELL), SITE, "Setup: right after the Run, at (120, 0, -80)"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(RESEARCH_CELL), RESEARCH_CENTRE, "4.25 s after the Run of Education.build_research_centre(6, -4), at (120, 0, -80)"):
		return
	expect_turned(_node_at(buildings, _cell(RESEARCH_CELL)), 180.0, "4.25 s after the Run, the research centre on (6, -4)")
	expect_eq(_count_of(buildings, RESEARCH_CENTRE), 1, "Research centre models in %Buildings 4.25 s after the Run")
	expect_eq(_count_of(buildings, SITE), 0, "Construction sites in %Buildings 4.25 s after the Run")
	_expect_same_houses(before, "4.25 s after the Run")


func AC9_after_remove_research_centre_nothing_stands_at_120_0_minus80_within_one_frame() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, BUILD_ON_CELL, "AC-9"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(RESEARCH_CELL), RESEARCH_CENTRE, "Setup: 4.25 s after the Run of build_research_centre(6, -4)"):
		return
	if not _run_quiet(stage, "import Education\nEducation.remove_research_centre()", "AC-9 remove_research_centre"):
		return
	_frame(stage)
	var node := _node_at(buildings, _cell(RESEARCH_CELL))
	expect(node == null, "One frame after the Run of Education.remove_research_centre(), %s still stands at %s." % [node.scene_file_path.get_file() if node != null else "", _v(_cell(RESEARCH_CELL))])
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings after remove_research_centre")


# --- AC-10: the City node --------------------------------------------------------------------------------

func AC10_a_new_City_node_has_EducationResearchCentres_0() -> void:
	var city := _new_city()
	if city == null:
		return
	_expect_number(city, "EducationResearchCentres", 0, TYPE_INT, "a City node made from its script")
	city.free()


## C1: "EducationResearchCentres (0) in its Education inspector group, after EducationAdvancedTeachers", with the type and
## range hint of the other Education counts (EducationAdvancedSchools).
func AC10_EducationResearchCentres_is_a_whole_number_from_0_in_the_Education_group_right_after_EducationAdvancedTeachers() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var by_name := _exported_by_name(city)
	if not by_name.has("EducationResearchCentres"):
		problem("%City does not export EducationResearchCentres.")
		return
	var property: Dictionary = by_name["EducationResearchCentres"]
	expect_eq(property["group"], "Education", "The inspector group of %City.EducationResearchCentres")
	expect_eq(property["type"], TYPE_INT, "The type of %City.EducationResearchCentres (2 = int)")
	var names: Array[String] = []
	for each: Dictionary in _exported(city):
		names.append(each["name"])
	var teachers := names.find("EducationAdvancedTeachers")
	expect(teachers >= 0 and teachers + 1 < names.size() and names[teachers + 1] == "EducationResearchCentres",
			"%%City's exported properties are %s: EducationResearchCentres does not come right after EducationAdvancedTeachers." % [names])
	var limits := _range_of(by_name, "EducationResearchCentres")
	var counterpart := _range_of(by_name, "EducationAdvancedSchools")
	if limits.is_empty() or counterpart.is_empty():
		return
	expect_eq(limits, counterpart, "The range hint of %City.EducationResearchCentres against EducationAdvancedSchools'")


func AC10_the_sandbox_and_the_City_stage_load_with_EducationResearchCentres_0() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		_expect_number(city, "EducationResearchCentres", 0, TYPE_INT, "%%City of %s as loaded" % holder.scene_file_path)


func AC10_set_to_1_before_launch_the_model_stands_on_20_0_40_right_after_Ready_with_no_site_facing_plus_X() -> void:
	var stage := open_city_stage(_one_centre_before_launch)
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _expect_kind_at(buildings, _cell(RESEARCH_FILL_CELL), RESEARCH_CENTRE, "Right after _Ready with EducationResearchCentres 1 set before launch, at (20, 0, 40)"):
		return
	expect_eq(look_yaw(RESEARCH_FILL_CELL), 90.0, "Setup: the facing of cell (1, 2) (checks.gd look_yaw)")
	expect_turned(_node_at(buildings, _cell(RESEARCH_FILL_CELL)), 90.0, "Right after _Ready, the research centre on (1, 2)")
	expect_eq(_count_of(buildings, SITE), 0, "Construction sites in %Buildings right after _Ready")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings right after _Ready")


func AC10_set_to_1_before_launch_a_Run_prints_research_centres_1() -> void:
	var stage := open_city_stage(_one_centre_before_launch)
	var editor := _stage_editor(stage)
	if editor == null:
		return
	expect_eq(run_once(editor, "import Education\nprint(Education.research_centres)"), ["1"] as Array[String],
			"What a Run of print(Education.research_centres) printed with EducationResearchCentres 1 set before launch")


## Spec 066 AC-10: a count raised from the inspector while the game runs shows a site first.
func AC10_raised_from_0_to_1_while_the_stage_runs_a_site_stands_at_20_0_40_within_one_frame_and_the_model_4_25_s_later() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not "EducationResearchCentres" in city:
		problem("%City has no property EducationResearchCentres.")
		return
	_frame(stage)
	city.set("EducationResearchCentres", 1)
	_frame(stage)
	if not _expect_kind_at(buildings, _cell(RESEARCH_FILL_CELL), SITE, "One frame after %City.EducationResearchCentres went from 0 to 1, at (20, 0, 40)"):
		return
	expect_turned(_node_at(buildings, _cell(RESEARCH_FILL_CELL)), 90.0, "The site on (1, 2)")
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(RESEARCH_FILL_CELL), RESEARCH_CENTRE, "4.25 s later, at (20, 0, 40)"):
		return
	expect_turned(_node_at(buildings, _cell(RESEARCH_FILL_CELL)), 90.0, "4.25 s later, the research centre on (1, 2)")


func AC10_a_Run_of_build_research_centre_makes_EducationResearchCentres_read_1() -> void:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	if city == null:
		return
	if not _run_quiet(stage, "import Education\nEducation.build_research_centre()", "AC-10"):
		return
	expect_eq(city.get("EducationResearchCentres"), 1, "%City.EducationResearchCentres after a Run of Education.build_research_centre()")


func _one_centre_before_launch(copy: Node) -> void:
	var city := copy.get_node_or_null("%City")
	if city == null:
		problem("The City stage has no node with the scene-unique name City.")
		return
	if not "EducationResearchCentres" in city:
		problem("%City has no property EducationResearchCentres.")
		return
	city.set("EducationResearchCentres", 1)


# --- Assets needed ---------------------------------------------------------------------------------------

## "Footprint within 13 x 13 m, origin at the centre of its base"; the model note gives 12.8 x 12.8 x 9.9 m (the committed
## file measures 10.04 m: checked within 0.5 m). Its look is the user's to judge.
func Assets_the_research_centre_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	if not ResourceLoader.exists(RESEARCH_CENTRE):
		problem("%s does not exist." % RESEARCH_CENTRE)
		return
	var scene := load(RESEARCH_CENTRE) as PackedScene
	if scene == null:
		problem("%s is not a scene." % RESEARCH_CENTRE)
		return
	var bounds := _scene_mesh_bounds(scene)
	if bounds.size == Vector3.ZERO:
		problem("%s has no mesh." % RESEARCH_CENTRE)
		return
	expect(bounds.size.x <= LOT, "%s is %.2f m wide on X; at most 13." % [RESEARCH_CENTRE, bounds.size.x])
	expect(bounds.size.z <= LOT, "%s is %.2f m wide on Z; at most 13." % [RESEARCH_CENTRE, bounds.size.z])
	expect(absf(bounds.size.y - RESEARCH_HEIGHT) <= 0.5, "%s is %.2f m high; the model note gives 9.9 m (within 0.5)." % [RESEARCH_CENTRE, bounds.size.y])
	expect(absf(bounds.position.y) <= 0.05, "%s has its bottom at y = %.3f; expected 0 within 0.05." % [RESEARCH_CENTRE, bounds.position.y])
	var centre := bounds.get_center()
	expect(absf(centre.x) <= 0.5 and absf(centre.z) <= 0.5,
			"%s: its meshes are centred on (%.2f, %.2f) in X and Z; the origin is at the lot centre, within 0.5 m." % [RESEARCH_CENTRE, centre.x, centre.z])


func Assets_no_CollisionObject3D_under_Buildings_once_the_research_centre_stands() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, BUILD_ON_CELL, "Assets"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(RESEARCH_CELL), RESEARCH_CENTRE, "Setup: 4.25 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])
