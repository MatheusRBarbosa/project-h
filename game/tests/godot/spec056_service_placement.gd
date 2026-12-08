extends "res://tests/godot/spec048_tourism.gd"
## Spec 056 - Service buildings on chosen cells, one coverage rule, and a houses-in-range query. The criterion about the
## game: AC-10 (on the City stage with the starting city, a Run of Emergency.expand(5, -3) shows spec 064's construction
## site at (100, 0, -60), the centre of cell (5, -3), and nothing at (20, 0, 40), cell (1, 2), where the fill order would
## have put the station; the budget is 7500; 4.25 s later the fire station model stands at (100, 0, -60)). D1's Modules
## panel texts (the optional "x?, z?" and the four houses_in_range) are restated in spec007_city_node_and_modules_panel.gd
## and the modules' own scripts. The Scripting criteria are in game/tests/ProjectH.Scripting.Tests (Placement/,
## CodeAssistance/ServicePlacementCodeAssistTests.cs).
##
## This script extends spec 048's checks for their City-stage helpers and, through them, those of specs 047 to 007
## (_stage_node, _frame, _pass, _expect_kind_at, _node_at, _houses, _expect_same_houses, _count_of, _expect_budget,
## _run_quiet, _cell, _live, _v, SITE, SITE_SECONDS, FRAME and spec 041's FIRE_STATION). Like them, it runs only its own
## checks (`_run_all` below).
##
## As the spec says:
## - "the City stage with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order and a budget of 10000; "Run of Emergency.expand(5, -3) (with its import)" is run_once
##   (checks.gd) of that program;
## - A6: "centred at (20x, 0, 20z)": cell (5, -3) is (100, 0, -60) and cell (1, 2) is (20, 0, 40); "in the frame the Run
##   ends" is right after the Run, before any other frame; "after 4 s of real time (checked at 4.25 s)" is 17 frames of
##   0.25 s (spec 064).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec056_service_placement.gd

## AC-10: the cell the code chose and the cell the fill order would have given.
const CHOSEN_CELL := Vector2i(5, -3)
const FILL_ORDER_CELL := Vector2i(1, 2)

const EXPAND_ON_CELL := "import Emergency\nEmergency.expand(5, -3)"

const PLACEMENT_CHECKS: Array[String] = [
	"AC10_in_the_frame_the_Run_ends_a_site_stands_at_100_0_minus60_nothing_at_20_0_40_and_the_budget_is_7500",
	"AC10_in_the_frame_the_Run_ends_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC10_four_and_a_quarter_seconds_later_the_fire_station_model_stands_at_100_0_minus60_and_nothing_at_20_0_40",
]


func _run_all() -> void:
	await process_frame
	for check in PLACEMENT_CHECKS:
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


# --- AC-10: a fire station on a chosen cell on the City stage ---------------------------------------

func AC10_in_the_frame_the_Run_ends_a_site_stands_at_100_0_minus60_nothing_at_20_0_40_and_the_budget_is_7500() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, EXPAND_ON_CELL, "AC-10"):
		return
	_expect_budget(city, 7500.0, "in the frame the Run of Emergency.expand(5, -3) ends")
	_expect_kind_at(buildings, _cell(CHOSEN_CELL), SITE, "In the frame the Run of Emergency.expand(5, -3) ends, at the chosen cell (5, -3)")
	var at_fill_order := _node_at(buildings, _cell(FILL_ORDER_CELL))
	expect(at_fill_order == null, "In the frame the Run ends, %s stands at %s, cell (1, 2), where the fill order would have put the station." % [at_fill_order.scene_file_path.get_file() if at_fill_order != null else "", _v(_cell(FILL_ORDER_CELL))])
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings in the frame the Run ends")
	expect_eq(_live(buildings).size(), 21, "Nodes in %Buildings in the frame the Run ends (the 20 houses and the site)")


func AC10_in_the_frame_the_Run_ends_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, EXPAND_ON_CELL, "AC-10"):
		return
	_expect_same_houses(before, "in the frame the Run of Emergency.expand(5, -3) ends")


func AC10_four_and_a_quarter_seconds_later_the_fire_station_model_stands_at_100_0_minus60_and_nothing_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND_ON_CELL, "AC-10"):
		return
	if not _expect_kind_at(buildings, _cell(CHOSEN_CELL), SITE, "Setup: in the frame the Run ends, at the chosen cell (5, -3)"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(CHOSEN_CELL), FIRE_STATION, "4.25 s after the Run of Emergency.expand(5, -3), at (100, 0, -60)")
	expect(_node_at(buildings, _cell(FILL_ORDER_CELL)) == null, "4.25 s after the Run, something stands at (20, 0, 40), cell (1, 2).")
	expect_eq(_count_of(buildings, FIRE_STATION), 1, "Fire station models in %Buildings 4.25 s after the Run")
	expect_eq(_count_of(buildings, SITE), 0, "Construction sites in %Buildings 4.25 s after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4.25 s after the Run")
