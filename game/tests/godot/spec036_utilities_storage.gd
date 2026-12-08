extends "res://tests/godot/spec035_utilities.gd"
## Spec 036 - Utilities storage: a generic storage building keeps left-over utility for later. The criteria about the game:
## AC-15 (a storage built on the City stage: its site, then its model, on cell (1, 2)), C2 (its own model, facing its street,
## no collision, within its lot), AC-16 and D1 (UtilitiesStorageCount on the City node and in the inspector) and AC-17's
## Modules panel (the storage values at its next refresh). The panel's and the sandbox box's full Utilities lists (AC-17, D2)
## are spec007_city_node_and_modules_panel.gd's SECTION_TEXTS, spec011's VARIABLES and spec039's scroll checks, restated by
## this spec. The Scripting criteria are in game/tests/ProjectH.Scripting.Tests (Utilities/Storage*Tests.cs,
## World/UtilityStoragePlacementTests.cs, CodeAssistance/StorageCodeAssistTests.cs).
##
## This script extends spec 035's checks for their helpers (_new_city, _expect_number, _scene_mesh_bounds, _houses,
## _expect_same_houses) and, through them, spec 033's (_stage_node, _pass, _expect_kind_at, _live, _node_at, _is_live, _v)
## and spec 007's (_section, _unfold, _value_next_to, _refresh, _exported, _exported_by_name, _range_of, _run). Like them,
## it runs only its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order and a budget of 10000;
## - "Run of a main.ai" is run_once (checks.gd);
## - cell (1, 2), the cell a 21st house would take, has its centre at (20, 0, 40); a construction site stands there first,
##   the storage model 4 s of real frames later (spec 064); x odd and z even, so it faces +X (a yaw of 90, D-176, D-177);
## - "a new City node" is a node made from CityNode.cs, not from a scene.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec036_utilities_storage.gd

const STORAGE := "res://assets/models/buildings/building_utility_storage.glb"

## The centre of cell (1, 2), the 21st cell of the fill order.
const STORAGE_CELL := Vector3(20, 0, 40)
const STORAGE_GRID_CELL := Vector2i(1, 2)

const AC15_PROGRAM := "import Utilities\nUtilities.build_storage()"

## Spec 017: the starting city's budget less one storage (table E: 1500).
const BUDGET_AFTER_STORAGE := 8500.0

const STORAGE_CHECKS: Array[String] = [
	"AC15_after_the_Run_the_budget_is_8500_and_a_site_stands_at_20_0_40",
	"AC15_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC15_four_seconds_later_Buildings_holds_one_storage_model_at_20_0_40",
	"AC15_four_seconds_later_the_20_houses_still_stand_on_their_cells",
	"C2_the_site_and_the_storage_on_1_2_face_their_street_with_a_yaw_of_90",
	"C2_no_CollisionObject3D_under_Buildings_once_the_storage_stands",
	"C2_the_storage_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"AC16_a_new_City_node_has_UtilitiesStorageCount_0",
	"AC16_the_sandbox_and_the_City_stage_load_with_UtilitiesStorageCount_0",
	"AC16_with_UtilitiesStorageCount_2_a_script_reads_storage_count_2_and_storage_capacity_200",
	"D1_UtilitiesStorageCount_is_a_whole_number_from_0_in_the_Utilities_group_right_after_UtilitiesPlantCount",
	"D1_stored_is_not_an_inspector_property",
	"AC17_after_a_run_that_builds_a_storage_the_Utilities_section_shows_storage_count_1_and_storage_capacity_100",
]


func _run_all() -> void:
	await process_frame
	for check in STORAGE_CHECKS:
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


# --- AC-15: a storage on the City stage -------------------------------------------------------------

func AC15_after_the_Run_the_budget_is_8500_and_a_site_stands_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_ac15(stage):
		return
	var budget: Variant = city.get("EconomyBudget")
	expect((typeof(budget) == TYPE_FLOAT or typeof(budget) == TYPE_INT) and absf(float(budget) - BUDGET_AFTER_STORAGE) <= 0.001,
			"%%City.EconomyBudget right after the Run of Utilities.build_storage(): expected 8500 (10000 less the storage's 1500), got %s." % [budget])
	_expect_kind_at(buildings, STORAGE_CELL, SITE, "Right after the Run of Utilities.build_storage()")
	expect_eq(_live(buildings).size(), 21, "Children of %Buildings right after the Run (20 houses and the storage's site)")


func AC15_after_the_Run_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_ac15(stage):
		return
	_expect_same_houses(before, "after the Run")


func AC15_four_seconds_later_Buildings_holds_one_storage_model_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_ac15(stage):
		return
	if not _expect_kind_at(buildings, STORAGE_CELL, SITE, "Setup: right after the Run"):
		return
	_pass(stage, SITE_SECONDS)
	_expect_kind_at(buildings, STORAGE_CELL, STORAGE, "4 s after the Run")
	var storages := 0
	for child in _live(buildings):
		if child.scene_file_path == STORAGE:
			storages += 1
	expect_eq(storages, 1, "Utility storage models in %Buildings 4 s after the Run")


func AC15_four_seconds_later_the_20_houses_still_stand_on_their_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	if not _run_ac15(stage):
		return
	_pass(stage, SITE_SECONDS)
	_expect_same_houses(before, "4 s after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4 s after the Run")


# --- C2: the model ------------------------------------------------------------------------------------

## C2 (D-176, D-177): "facing its street", as a site and as the storage itself.
func C2_the_site_and_the_storage_on_1_2_face_their_street_with_a_yaw_of_90() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_ac15(stage):
		return
	expect_eq(look_yaw(STORAGE_GRID_CELL), 90.0, "Setup: the facing of cell (1, 2) (checks.gd look_yaw)")
	var site := _node_at(buildings, STORAGE_CELL)
	if site == null:
		problem("Right after the Run nothing stands at %s." % _v(STORAGE_CELL))
		return
	expect_turned(site, 90.0, "Right after the Run, the site on (1, 2)")
	_pass(stage, SITE_SECONDS)
	var storage := _node_at(buildings, STORAGE_CELL)
	if storage == null or storage.scene_file_path != STORAGE:
		problem("4 s after the Run the node at %s is %s, not the storage model." % [_v(STORAGE_CELL), "nothing" if storage == null else storage.scene_file_path])
		return
	expect_turned(storage, 90.0, "4 s after the Run, the storage on (1, 2)")


func C2_no_CollisionObject3D_under_Buildings_once_the_storage_stands() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_ac15(stage):
		return
	_pass(stage, SITE_SECONDS)
	if not _expect_kind_at(buildings, STORAGE_CELL, STORAGE, "Setup: 4 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


## Assets needed: one 20 m grid cell, "within 13 x 13 m" (the model note gives 12.8 x 12.8 m including its lot), origin at
## the lot centre, on the ground, like the other building models (spec 027 AC-16). Its look is the user's to judge.
func C2_the_storage_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	if not ResourceLoader.exists(STORAGE):
		problem("%s does not exist." % STORAGE)
		return
	var scene := load(STORAGE) as PackedScene
	if scene == null:
		problem("%s is not a scene." % STORAGE)
		return
	var bounds := _scene_mesh_bounds(scene)
	if bounds.size == Vector3.ZERO:
		problem("%s has no mesh." % STORAGE)
		return
	expect(bounds.size.x <= LOT, "%s is %.2f m wide on X; at most 13." % [STORAGE, bounds.size.x])
	expect(bounds.size.z <= LOT, "%s is %.2f m wide on Z; at most 13." % [STORAGE, bounds.size.z])
	expect(absf(bounds.position.y) <= 0.05, "%s has its bottom at y = %.3f; expected 0 within 0.05." % [STORAGE, bounds.position.y])
	var centre := bounds.get_center()
	expect(absf(centre.x) <= 0.5 and absf(centre.z) <= 0.5,
			"%s: its meshes are centred on (%.2f, %.2f) in X and Z; the origin is at the lot centre, within 0.5 m." % [STORAGE, centre.x, centre.z])


# --- AC-16 and D1: the City node ------------------------------------------------------------------------

func AC16_a_new_City_node_has_UtilitiesStorageCount_0() -> void:
	var city := _new_city()
	if city == null:
		return
	_expect_number(city, "UtilitiesStorageCount", 0, TYPE_INT, "a City node made from its script")
	city.free()


## D1: "0 on a new node"; the scenes save no other value (the sandbox and the City stage start without storage).
func AC16_the_sandbox_and_the_City_stage_load_with_UtilitiesStorageCount_0() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		_expect_number(city, "UtilitiesStorageCount", 0, TYPE_INT, "%%City of %s as loaded" % holder.scene_file_path)


func AC16_with_UtilitiesStorageCount_2_a_script_reads_storage_count_2_and_storage_capacity_200() -> void:
	var sandbox := _open_sandbox()
	var city := _stage_node(sandbox, "City")
	var editor := _editor_in(sandbox)
	if city == null or editor == null:
		return
	if not "UtilitiesStorageCount" in city:
		problem("%City has no property UtilitiesStorageCount.")
		return
	city.set("UtilitiesStorageCount", 2)
	expect_eq(run_once(editor, "import Utilities\nprint(Utilities.storage_count, Utilities.storage_capacity)"), ["2 200"] as Array[String],
			"What a Run of print(Utilities.storage_count, Utilities.storage_capacity) printed on the sandbox with UtilitiesStorageCount 2")


## D1: "exported like UtilitiesPlantCount: an int with the same range hint, whole numbers from 0 to the largest int ... in
## the Utilities group right after UtilitiesPlantCount".
func D1_UtilitiesStorageCount_is_a_whole_number_from_0_in_the_Utilities_group_right_after_UtilitiesPlantCount() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var by_name := _exported_by_name(city)
	if not by_name.has("UtilitiesStorageCount"):
		problem("%City does not export UtilitiesStorageCount.")
		return
	var property: Dictionary = by_name["UtilitiesStorageCount"]
	expect_eq(property["group"], "Utilities", "The inspector group of %City.UtilitiesStorageCount")
	expect_eq(property["type"], TYPE_INT, "The type of %City.UtilitiesStorageCount (2 = int)")
	var names: Array[String] = []
	for each: Dictionary in _exported(city):
		names.append(each["name"])
	var plant := names.find("UtilitiesPlantCount")
	expect(plant >= 0 and plant + 1 < names.size() and names[plant + 1] == "UtilitiesStorageCount",
			"%%City's exported properties are %s: UtilitiesStorageCount does not come right after UtilitiesPlantCount." % [names])
	var limits := _range_of(by_name, "UtilitiesStorageCount")
	var plant_limits := _range_of(by_name, "UtilitiesPlantCount")
	if limits.is_empty() or plant_limits.is_empty():
		return
	expect(is_equal_approx(limits["min"], 0.0) and not limits["or_less"],
			"%%City.UtilitiesStorageCount: expected the range minimum 0 without or_less, got %s (or_less %s)." % [limits["min"], limits["or_less"]])
	expect(limits["max"] == float(INT_MAX) and not limits["or_greater"],
			"%%City.UtilitiesStorageCount: expected the range maximum %d without or_greater, got %s (or_greater %s)." % [INT_MAX, limits["max_text"], limits["or_greater"]])
	expect_eq(by_name["UtilitiesStorageCount"]["hint_string"], by_name["UtilitiesPlantCount"]["hint_string"],
			"The range hint of %City.UtilitiesStorageCount, beside that of UtilitiesPlantCount")


## D1: "stored is not an inspector property and is not saved."
func D1_stored_is_not_an_inspector_property() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var names: Array[String] = []
	for each: Dictionary in _exported(city):
		names.append(each["name"])
	# Only meaningful once the storage count is exported.
	expect(names.has("UtilitiesStorageCount"), "%City does not export UtilitiesStorageCount.")
	for name in names:
		var lower := name.to_lower()
		expect(not (lower.contains("stored") or lower.contains("drawn") or lower.contains("storagecapacity")),
				"%%City exports %s: stored, drawn and storage_capacity are no inspector properties (D1)." % name)


# --- AC-17: the Modules panel --------------------------------------------------------------------------

func AC17_after_a_run_that_builds_a_storage_the_Utilities_section_shows_storage_count_1_and_storage_capacity_100() -> void:
	var sandbox := _open_sandbox()
	var city := _stage_node(sandbox, "City")
	var editor := _editor_in(sandbox)
	var panel := _unique(editor, "ModulesPanel")
	if city == null or panel == null:
		return
	city.set("EconomyBudget", 5000.0)
	var section := _section(panel, "Utilities")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Utilities", "storage_count"), "0", "Utilities: the value next to storage_count before the run")
	expect_eq(_value_next_to(panel, "Utilities", "storage_cost"), "1500", "Utilities: the value next to storage_cost")
	var printed := _run(editor, "import Utilities\nprint(Utilities.build_storage())")
	expect_eq(printed, ["true"] as Array[String], "What the run of Utilities.build_storage() printed")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Utilities", "storage_count"), "1", "Utilities: the value next to storage_count after the run, at the panel's next refresh")
	expect_eq(_value_next_to(panel, "Utilities", "storage_capacity"), "100", "Utilities: the value next to storage_capacity after the run, at the panel's next refresh")


# --- Helpers ---------------------------------------------------------------------------------------

## Runs AC-15's program on the stage's editor. False, with the problem reported, when it could not run or printed anything.
func _run_ac15(stage: Node) -> bool:
	var window := _stage_node(stage, "CodeEditorWindow")
	if window == null:
		return false
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
		return false
	var printed := run_once(editor, AC15_PROGRAM)
	if not printed.is_empty():
		problem("The Run of AC-15's main.ai printed %s; it prints nothing when it succeeds." % [printed])
		return false
	return true
