extends "res://tests/godot/spec043_education.gd"
## Spec 045 - Transport: bus and metro lines built stop by stop on the grid corners. The criteria about the game: AC-25 (the
## example of Change run on the City stage: stop models on the corner points, an opaque 2 m strip per line in its colour,
## at its height, its turn filled, nothing drawn twice; the houses and the budget), AC-26 (remove_line takes its stops and
## strip away within one frame), AC-27 (a line with one stop shows only its stop), AC-28 (the Modules panel's Transport
## section), the look decided after the look check (AC-33 lines side by side, AC-34 steps and turns, AC-35 the shelter
## beside a station, AC-36 one height per strip), D3 and D4 (%TransportOverlay), B7 (no inspector property, a new stage
## has no line) and the two models of "Assets needed". AC-29's sandbox boxes are in spec045_sandbox_boxes.gd; the Scripting
## criteria are in game/tests/ProjectH.Scripting.Tests (Transport/, CodeAssistance/TransportCodeAssistTests.cs).
##
## This script extends spec 043's checks for their City-stage and Modules-panel helpers and, through them, spec 041's,
## 040's, 039's, 037's (_cell, _stage_editor, _run_quiet, _meshes_of, _materials_of), 035's (_houses, _scene_mesh_bounds),
## 033's (_stage_node, _frame, _live, _v) and 007's (_section, _unfold, _texts_in, _value_next_to, _refresh,
## _panel_at_zero, _exported, _strings, SECTION_TEXTS). Like them, it runs only its own checks (`_run_all` below).
##
## How the criteria are read:
## - "the City stage, with the starting city (budget 10000)" is a new copy of CityStage.tscn (open_city_stage); "Run of"
##   a program is run_once (checks.gd); "once it has run" is right after the Run; "within one frame" is one frame of the
##   stage (spec 033's _frame) after the Run;
## - corner (x, z) is the point (20x - 10, 0, 20z - 10); "a point (a, b)" is on X and Z;
## - %TransportOverlay holds stop models and strips (D4). A stop model is a live direct child that is an instance of one of
##   the two .glb files (its scene_file_path); its place is the node's global position, its turn the direction of its
##   local +Z axis (the open side of the shelter, as the model is made) about the vertical axis. Every MeshInstance3D under
##   the overlay that is not inside a stop model is part of a strip; a line's strip is every such mesh whose material is
##   the line's colour (D2's palette by creation order);
## - "in X's strip" is inside a triangle of X's strip, seen from above (X and Z), edges included; "drawn twice" is two
##   triangles of the same strip whose insides overlap; "centred on its path, 2 m wide" is: every point within 0.9 m (along
##   X and along Z) of the centre line the criterion gives lies in the strip, and every vertex, edge midpoint and centroid
##   of its triangles lies within 1 m (+0.01) of that centre line, measured as the larger of the distances along X and Z;
## - a strip's height is the global Y of every vertex of its meshes, within 0.001 m; "opaque" is a BaseMaterial3D with no
##   transparency and alpha 1.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec045_transport.gd

const BUS_STOP := "res://assets/models/transport/transport_bus_stop.glb"
const METRO_STATION := "res://assets/models/transport/transport_metro_station.glb"

## D2: the palette, taken in turn by creation order.
const PALETTE: Array[String] = ["#3E8ED0", "#4CAF6A", "#E0A23B", "#C2577A", "#8A6BC9", "#3BB3A9"]

## D1: "Positions are checked within 0.05 m and turns within 1°." D2: "Heights are checked within 0.001 m."
const PLACE_TOLERANCE := 0.05
const TURN_TOLERANCE_DEGREES := 1.0
const STRIP_HEIGHT_TOLERANCE := 0.001
## The strip's half width (2 m wide) and the margins used to sample it.
const HALF_WIDTH := 1.0
const INSIDE := 0.9
const OUTSIDE_TOLERANCE := 0.01

## The example at the top of Change, without the print (AC-25).
const AC25_PROGRAM := "import Transport\n\nTransport.create_line(\"Azul\", TransportMode.BUS)\nTransport.add_stop(\"Azul\", -10, 0)\nTransport.add_stop(\"Azul\", 0, 0)\nTransport.add_stop(\"Azul\", 8, 5)\nTransport.create_line(\"Verde\", TransportMode.METRO)\nTransport.add_stop(\"Verde\", -15, -15)\nTransport.add_stop(\"Verde\", 15, 15)"

## AC-25's centre lines: each line alone on its edges, so centred on its path (A2: along x first, then along z).
const AZUL_CENTRE: Array[Vector2] = [Vector2(-210, -10), Vector2(150, -10), Vector2(150, 90)]
const VERDE_CENTRE: Array[Vector2] = [Vector2(-310, -310), Vector2(290, -310), Vector2(290, 290)]

## "Assets needed": footprints, heights and triangle budgets (the small-prop budget of about 300, the building budget of 1500).
const BUS_STOP_FOOTPRINT := Vector2(3.0, 1.5)
const BUS_STOP_HEIGHT := 3.0
const METRO_FOOTPRINT := Vector2(3.0, 3.0)
const METRO_HEIGHT := 3.5
const MODEL_SIZE_TOLERANCE := 0.15
const BUS_STOP_TRIANGLES := 300
const METRO_TRIANGLES := 1500

const TRANSPORT_CHECKS: Array[String] = [
	"AC25_once_the_example_has_run_bus_stop_models_stand_at_the_three_corner_points_not_turned",
	"AC25_once_the_example_has_run_metro_station_models_stand_at_minus310_0_minus310_and_290_0_290_not_turned",
	"AC25_D1_every_stop_model_is_at_scale_1_with_nothing_inside_it_moved",
	"AC25_Azul_is_an_opaque_strip_2_m_wide_in_3E8ED0_centred_on_its_path_at_0_06_m",
	"AC25_Verde_is_an_opaque_strip_2_m_wide_in_4CAF6A_centred_on_its_path_at_0_065_m",
	"AC25_the_squares_where_Azul_and_Verde_turn_lie_in_their_strips",
	"AC25_no_point_of_either_strip_is_drawn_twice_by_it",
	"AC25_the_20_houses_still_stand_on_their_cells_and_the_budget_is_5400",
	"AC26_within_one_frame_of_remove_line_Verde_no_metro_station_and_no_green_strip_remain_and_Azul_stays",
	"AC26_after_remove_line_Azul_the_overlay_is_empty",
	"AC27_a_line_with_one_stop_shows_one_bus_stop_model_at_50_0_50_and_no_strip",
	"AC28_the_Modules_panel_has_a_Transport_section_right_after_Education",
	"AC28_the_Transport_section_lists_the_9_variables_and_the_9_methods_of_AC1",
	"AC28_after_the_run_of_AC25_the_section_shows_line_count_2_and_stop_count_5_at_its_next_refresh",
	"AC33_three_lines_on_one_edge_lie_side_by_side_centred_on_z_28_30_32_at_0_06_0_065_0_07",
	"AC33_the_points_across_the_edge_lie_only_in_their_own_strip",
	"AC33_each_strip_reaches_1_m_past_its_end_stops",
	"AC33_after_remove_line_A_B_and_C_lie_on_z_29_and_31_at_0_06_and_0_065_within_one_frame",
	"AC34_A_and_B_follow_their_centre_lines_side_by_side_on_their_shared_edge",
	"AC34_the_points_of_the_criterion_lie_in_A_or_B_as_it_says",
	"AC34_A_lies_at_0_06_B_at_0_065_and_no_point_of_either_is_drawn_twice",
	"D2_a_line_that_goes_over_an_edge_twice_counts_once_there_and_is_drawn_once",
	"AC35_the_metro_station_stands_on_corner_4_0_not_turned",
	"AC35_the_shelter_beside_it_stands_at_67_25_0_minus4_turned_90_degrees_at_scale_1_with_nothing_inside_it_moved",
	"AC35_Azuls_stop_on_4_3_alone_on_its_corner_stands_on_it_not_turned",
	"AC35_each_corner_shows_one_bus_stop_model_and_at_most_one_metro_station_model",
	"AC35_a_last_stop_reached_from_minus_X_puts_the_shelter_at_64_0_minus12_75_not_turned",
	"AC35_a_line_with_the_single_stop_puts_the_shelter_at_76_0_minus12_75_not_turned",
	"AC35_Rosa_created_first_decides_and_the_shelter_stands_at_67_25_0_minus16_turned_90_degrees",
	"D1_a_last_stop_reached_along_Z_puts_the_shelter_back_along_its_last_edge_at_67_25_0_minus16_turned_90",
	"D1_a_middle_stop_heads_toward_its_next_stop_not_its_previous_one",
	"D1_a_first_stop_heading_minus_X_puts_the_shelter_at_64_0_minus12_75_not_turned",
	"AC36_a_line_with_one_stop_raises_nobody_so_Y_lies_at_0_06",
	"AC36_P_and_Q_cross_at_10_110_each_centred_on_its_edges_at_0_065_and_0_07",
	"AC36_after_remove_line_Y_P_and_Q_lie_at_0_06_and_0_065",
	"D3_with_the_starting_city_the_overlay_is_empty",
	"D4_TransportOverlay_holds_only_stop_models_and_opaque_strips_and_no_collision",
	"B7_City_has_no_inspector_property_for_lines_or_stops",
	"B7_a_new_City_stage_starts_with_no_line",
	"Assets_the_bus_stop_model_fits_3_by_1_5_m_is_about_3_m_tall_with_its_origin_at_the_centre_of_its_base",
	"Assets_the_metro_station_model_fits_3_by_3_m_is_about_3_5_m_tall_with_its_origin_at_the_centre_of_its_base",
	"Assets_the_bus_stop_has_at_most_300_triangles_and_the_metro_station_at_most_1500",
]


func _run_all() -> void:
	await process_frame
	for check in TRANSPORT_CHECKS:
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


# --- AC-25: the example on the City stage --------------------------------------------------------------

func AC25_once_the_example_has_run_bus_stop_models_stand_at_the_three_corner_points_not_turned() -> void:
	var stage := _ran_ac25()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	var stops := _models_in(overlay, BUS_STOP)
	expect_eq(stops.size(), 3, "Bus stop models under %TransportOverlay once the example has run")
	for at: Vector3 in [Vector3(-210, 0, -10), Vector3(-10, 0, -10), Vector3(150, 0, 90)]:
		_expect_model(overlay, BUS_STOP, at, 0.0, "AC-25, the bus stop on %s" % _v(at))


func AC25_once_the_example_has_run_metro_station_models_stand_at_minus310_0_minus310_and_290_0_290_not_turned() -> void:
	var stage := _ran_ac25()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	expect_eq(_models_in(overlay, METRO_STATION).size(), 2, "Metro station models under %TransportOverlay once the example has run")
	for at: Vector3 in [Vector3(-310, 0, -310), Vector3(290, 0, 290)]:
		_expect_model(overlay, METRO_STATION, at, 0.0, "AC-25, the metro station on %s" % _v(at))


func AC25_D1_every_stop_model_is_at_scale_1_with_nothing_inside_it_moved() -> void:
	var stage := _ran_ac25()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	var models: Array[Node3D] = []
	models.append_array(_models_in(overlay, BUS_STOP))
	models.append_array(_models_in(overlay, METRO_STATION))
	expect_eq(models.size(), 5, "Stop models under %TransportOverlay once the example has run")
	for model in models:
		_expect_scale_1_and_inside_untouched(model, "AC-25, the %s at %s" % [model.scene_file_path.get_file(), _v(model.global_position)])


func AC25_Azul_is_an_opaque_strip_2_m_wide_in_3E8ED0_centred_on_its_path_at_0_06_m() -> void:
	var stage := _ran_ac25()
	if stage == null:
		return
	_expect_strip(_transport_overlay(stage), PALETTE[0], 0.06, AZUL_CENTRE, "AC-25, Azul's strip")


func AC25_Verde_is_an_opaque_strip_2_m_wide_in_4CAF6A_centred_on_its_path_at_0_065_m() -> void:
	var stage := _ran_ac25()
	if stage == null:
		return
	_expect_strip(_transport_overlay(stage), PALETTE[1], 0.065, VERDE_CENTRE, "AC-25, Verde's strip (it shares no edge with Azul)")


## "Every point of the square from (149, -11) to (151, -9) ... lies in Azul's strip"; likewise Verde's on (289, -311) to
## (291, -309): the square, its edges and corners included, sampled every 0.25 m.
func AC25_the_squares_where_Azul_and_Verde_turn_lie_in_their_strips() -> void:
	var stage := _ran_ac25()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	_expect_square_in(_triangles_of_strip(overlay, PALETTE[0]), Vector2(149, -11), Vector2(151, -9), "AC-25, Azul's turn on corner (8, 0)")
	_expect_square_in(_triangles_of_strip(overlay, PALETTE[1]), Vector2(289, -311), Vector2(291, -309), "AC-25, Verde's turn on corner (15, -15)")


func AC25_no_point_of_either_strip_is_drawn_twice_by_it() -> void:
	var stage := _ran_ac25()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	_expect_drawn_once(_triangles_of_strip(overlay, PALETTE[0]), "AC-25, Azul's strip")
	_expect_drawn_once(_triangles_of_strip(overlay, PALETTE[1]), "AC-25, Verde's strip")


func AC25_the_20_houses_still_stand_on_their_cells_and_the_budget_is_5400() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, AC25_PROGRAM, "AC-25"):
		return
	_expect_same_houses(before, "once the example has run")
	_expect_budget(city, 5400.0, "once the example has run (10000 - 3 x 200 - 2 x 2000)")


# --- AC-26 ---------------------------------------------------------------------------------------------

func AC26_within_one_frame_of_remove_line_Verde_no_metro_station_and_no_green_strip_remain_and_Azul_stays() -> void:
	var stage := _ran_ac25()
	if stage == null:
		return
	if not _run_quiet(stage, "import Transport\nTransport.remove_line(\"Verde\")", "AC-26 Verde"):
		return
	_frame(stage)
	var overlay := _transport_overlay(stage)
	expect_eq(_models_in(overlay, METRO_STATION).size(), 0, "Metro station models one frame after remove_line(\"Verde\")")
	expect_eq(_strip_meshes_of(overlay, PALETTE[1]).size(), 0, "Meshes in #4CAF6A (Verde's strip) one frame after remove_line(\"Verde\")")
	expect_eq(_models_in(overlay, BUS_STOP).size(), 3, "Bus stop models (Azul's) one frame after remove_line(\"Verde\")")
	_expect_strip(overlay, PALETTE[0], 0.06, AZUL_CENTRE, "One frame after remove_line(\"Verde\"), Azul's strip")


func AC26_after_remove_line_Azul_the_overlay_is_empty() -> void:
	var stage := _ran_ac25()
	if stage == null:
		return
	if not _run_quiet(stage, "import Transport\nTransport.remove_line(\"Verde\")\nTransport.remove_line(\"Azul\")", "AC-26 both"):
		return
	_frame(stage)
	var overlay := _transport_overlay(stage)
	expect_eq(_live(overlay).size(), 0, "Children of %TransportOverlay after both lines are removed")


# --- AC-27 ---------------------------------------------------------------------------------------------

func AC27_a_line_with_one_stop_shows_one_bus_stop_model_at_50_0_50_and_no_strip() -> void:
	var stage := open_city_stage()
	var overlay := _transport_overlay(stage)
	if overlay == null:
		return
	if not _run_quiet(stage, "import Transport\nTransport.create_line(\"Azul\", TransportMode.BUS)\nTransport.add_stop(\"Azul\", 3, 3)", "AC-27"):
		return
	expect_eq(_models_in(overlay, BUS_STOP).size(), 1, "Bus stop models under %TransportOverlay")
	expect_eq(_models_in(overlay, METRO_STATION).size(), 0, "Metro station models under %TransportOverlay")
	_expect_model(overlay, BUS_STOP, Vector3(50, 0, 50), 0.0, "AC-27, the stop on corner (3, 3)")
	expect_eq(_all_strip_meshes(overlay).size(), 0, "Strip meshes under %TransportOverlay for a line with one stop")


# --- AC-28: the Modules panel ---------------------------------------------------------------------------

func AC28_the_Modules_panel_has_a_Transport_section_right_after_Education() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var education := titles.find("Education")
	expect(education >= 0 and education + 1 < titles.size() and titles[education + 1] == "Transport",
			"The sections of %%ModulesPanel are %s: Transport does not come right after Education." % [titles])
	expect(titles.count("Transport") == 1, "%%ModulesPanel has %d sections titled Transport." % titles.count("Transport"))


## "listing the variables and methods of AC-1", with every exported value 0: a new city's values (B4).
func AC28_the_Transport_section_lists_the_9_variables_and_the_9_methods_of_AC1() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	var section := _section(panel, "Transport")
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Transport"]), "Texts in the unfolded section Transport, in tree order")


func AC28_after_the_run_of_AC25_the_section_shows_line_count_2_and_stop_count_5_at_its_next_refresh() -> void:
	var stage := open_city_stage()
	var editor := _stage_editor(stage)
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Transport")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Transport", "line_count"), "0", "Transport: the value next to line_count before the run")
	if not _run_quiet(stage, AC25_PROGRAM, "AC-28"):
		return
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Transport", "line_count"), "2", "Transport: the value next to line_count at the panel's next refresh")
	expect_eq(_value_next_to(panel, "Transport", "stop_count"), "5", "Transport: the value next to stop_count at the panel's next refresh")


# --- AC-33: side by side ---------------------------------------------------------------------------------

func AC33_three_lines_on_one_edge_lie_side_by_side_centred_on_z_28_30_32_at_0_06_0_065_0_07() -> void:
	var stage := _ran_ac33()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	_expect_strip(overlay, PALETTE[0], 0.06, [Vector2(-10, 28), Vector2(30, 28)] as Array[Vector2], "AC-33, A's strip")
	_expect_strip(overlay, PALETTE[1], 0.065, [Vector2(-10, 30), Vector2(30, 30)] as Array[Vector2], "AC-33, B's strip")
	_expect_strip(overlay, PALETTE[2], 0.07, [Vector2(-10, 32), Vector2(30, 32)] as Array[Vector2], "AC-33, C's strip")


func AC33_the_points_across_the_edge_lie_only_in_their_own_strip() -> void:
	var stage := _ran_ac33()
	if stage == null:
		return
	var strips := _strips_by_name(_transport_overlay(stage), {"A": PALETTE[0], "B": PALETTE[1], "C": PALETTE[2]})
	for point: Vector2 in [Vector2(10, 27.2), Vector2(10, 28.8)]:
		_expect_only_in(strips, point, "A", "AC-33")
	for point: Vector2 in [Vector2(10, 29.2), Vector2(10, 30.8)]:
		_expect_only_in(strips, point, "B", "AC-33")
	for point: Vector2 in [Vector2(10, 31.2), Vector2(10, 32.8)]:
		_expect_only_in(strips, point, "C", "AC-33")
	for point: Vector2 in [Vector2(10, 26.8), Vector2(10, 33.2)]:
		_expect_only_in(strips, point, "", "AC-33")


func AC33_each_strip_reaches_1_m_past_its_end_stops() -> void:
	var stage := _ran_ac33()
	if stage == null:
		return
	var strips := _strips_by_name(_transport_overlay(stage), {"A": PALETTE[0], "B": PALETTE[1], "C": PALETTE[2]})
	_expect_only_in(strips, Vector2(-10.8, 30), "B", "AC-33")
	_expect_only_in(strips, Vector2(-11.2, 30), "", "AC-33")
	_expect_only_in(strips, Vector2(30.8, 30), "B", "AC-33 (the other end)")
	_expect_only_in(strips, Vector2(31.2, 30), "", "AC-33 (the other end)")


func AC33_after_remove_line_A_B_and_C_lie_on_z_29_and_31_at_0_06_and_0_065_within_one_frame() -> void:
	var stage := _ran_ac33()
	if stage == null:
		return
	if not _run_quiet(stage, "import Transport\nTransport.remove_line(\"A\")", "AC-33 remove A"):
		return
	_frame(stage)
	var overlay := _transport_overlay(stage)
	expect_eq(_strip_meshes_of(overlay, PALETTE[0]).size(), 0, "Meshes in A's colour one frame after remove_line(\"A\")")
	_expect_strip(overlay, PALETTE[1], 0.06, [Vector2(-10, 29), Vector2(30, 29)] as Array[Vector2], "AC-33 after remove_line(\"A\"), B's strip")
	_expect_strip(overlay, PALETTE[2], 0.065, [Vector2(-10, 31), Vector2(30, 31)] as Array[Vector2], "AC-33 after remove_line(\"A\"), C's strip")
	var strips := _strips_by_name(overlay, {"B": PALETTE[1], "C": PALETTE[2]})
	_expect_only_in(strips, Vector2(10, 28.2), "B", "AC-33 after remove_line(\"A\")")
	_expect_only_in(strips, Vector2(10, 31.8), "C", "AC-33 after remove_line(\"A\")")


# --- AC-34: steps and turns ------------------------------------------------------------------------------

const AC34_A_CENTRE: Array[Vector2] = [Vector2(-10, 30), Vector2(10, 30), Vector2(10, 29), Vector2(30, 29)]
const AC34_B_CENTRE: Array[Vector2] = [Vector2(10, 31), Vector2(30, 31), Vector2(30, 30), Vector2(50, 30), Vector2(50, 70)]


func AC34_A_and_B_follow_their_centre_lines_side_by_side_on_their_shared_edge() -> void:
	var stage := _ran_ac34()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	_expect_strip(overlay, PALETTE[0], 0.06, AC34_A_CENTRE, "AC-34, A's strip")
	_expect_strip(overlay, PALETTE[1], 0.065, AC34_B_CENTRE, "AC-34, B's strip")


func AC34_the_points_of_the_criterion_lie_in_A_or_B_as_it_says() -> void:
	var stage := _ran_ac34()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	var a := _triangles_of_strip(overlay, PALETTE[0])
	var b := _triangles_of_strip(overlay, PALETTE[1])
	for point: Vector2 in [Vector2(0, 30.8), Vector2(10.8, 28.2), Vector2(20, 29.8)]:
		expect(_in(a, point), "AC-34: (%s, %s) does not lie in A's strip." % [point.x, point.y])
	expect(not _in(a, Vector2(20, 30.2)), "AC-34: (20, 30.2) lies in A's strip.")
	for point: Vector2 in [Vector2(20, 30.2), Vector2(30.8, 29.2), Vector2(40, 29.2), Vector2(50.8, 29.2), Vector2(49.2, 60)]:
		expect(_in(b, point), "AC-34: (%s, %s) does not lie in B's strip." % [point.x, point.y])


func AC34_A_lies_at_0_06_B_at_0_065_and_no_point_of_either_is_drawn_twice() -> void:
	var stage := _ran_ac34()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	_expect_height(_strip_meshes_of(overlay, PALETTE[0]), 0.06, "AC-34, A's strip")
	_expect_height(_strip_meshes_of(overlay, PALETTE[1]), 0.065, "AC-34, B's strip")
	_expect_drawn_once(_triangles_of_strip(overlay, PALETTE[0]), "AC-34, A's strip")
	_expect_drawn_once(_triangles_of_strip(overlay, PALETTE[1]), "AC-34, B's strip")


# --- Added at VERIFY: D2, an edge the path goes over twice -------------------------------------------------

## A has stops (0, 2), (2, 2), (1, 2): its path (0, 2), (1, 2), (2, 2), (1, 2) goes over the edge (1, 2)-(2, 2) twice and
## turns back on (2, 2). B, created after it, has stops (1, 2) and (2, 2). D2: "A line counts once per edge, even when its
## path goes over it twice", so that edge holds n = 2 lines: A at z = 29, B at z = 31. "Each of its points is drawn exactly
## once ... on an edge the path goes over twice."
const D2_TWICE_A_CENTRE: Array[Vector2] = [Vector2(-10, 30), Vector2(10, 30), Vector2(10, 29), Vector2(30, 29), Vector2(30, 29), Vector2(10, 29)]
const D2_TWICE_B_CENTRE: Array[Vector2] = [Vector2(10, 31), Vector2(30, 31)]


func D2_a_line_that_goes_over_an_edge_twice_counts_once_there_and_is_drawn_once() -> void:
	var stage := open_city_stage()
	if _transport_overlay(stage) == null:
		return
	var program := "import Transport\n" + _line_program("A", "BUS", [Vector2i(0, 2), Vector2i(2, 2), Vector2i(1, 2)]) \
			+ _line_program("B", "BUS", [Vector2i(1, 2), Vector2i(2, 2)])
	if not _run_quiet(stage, program, "D2 twice"):
		return
	var overlay := _transport_overlay(stage)
	_expect_strip(overlay, PALETTE[0], 0.06, D2_TWICE_A_CENTRE, "D2, A's strip over the edge it goes over twice")
	_expect_strip(overlay, PALETTE[1], 0.065, D2_TWICE_B_CENTRE, "D2, B's strip beside it")
	_expect_drawn_once(_triangles_of_strip(overlay, PALETTE[0]), "D2, A's strip")
	var strips := _strips_by_name(overlay, {"A": PALETTE[0], "B": PALETTE[1]})
	_expect_only_in(strips, Vector2(20, 28.2), "A", "D2, (20, 28.2)")
	_expect_only_in(strips, Vector2(20, 31.8), "B", "D2, (20, 31.8)")


# --- AC-35: the shelter beside a station ----------------------------------------------------------------

## Corner (4, 0) is (70, -10).
const CORNER_4_0 := Vector3(70, 0, -10)


func AC35_the_metro_station_stands_on_corner_4_0_not_turned() -> void:
	var stage := _ran_ac35("Azul", [Vector2i(4, 0), Vector2i(4, 3)])
	if stage == null:
		return
	_expect_model(_transport_overlay(stage), METRO_STATION, CORNER_4_0, 0.0, "AC-35, the metro station on corner (4, 0)")


func AC35_the_shelter_beside_it_stands_at_67_25_0_minus4_turned_90_degrees_at_scale_1_with_nothing_inside_it_moved() -> void:
	var stage := _ran_ac35("Azul", [Vector2i(4, 0), Vector2i(4, 3)])
	if stage == null:
		return
	var node := _expect_model(_transport_overlay(stage), BUS_STOP, Vector3(67.25, 0, -4), 90.0, "AC-35, Azul's shelter beside the station on (4, 0)")
	if node != null:
		_expect_scale_1_and_inside_untouched(node, "AC-35, Azul's shelter beside the station")


func AC35_Azuls_stop_on_4_3_alone_on_its_corner_stands_on_it_not_turned() -> void:
	var stage := _ran_ac35("Azul", [Vector2i(4, 0), Vector2i(4, 3)])
	if stage == null:
		return
	_expect_model(_transport_overlay(stage), BUS_STOP, Vector3(70, 0, 50), 0.0, "AC-35, Azul's stop on corner (4, 3)")


func AC35_each_corner_shows_one_bus_stop_model_and_at_most_one_metro_station_model() -> void:
	var stage := _ran_ac35("Azul", [Vector2i(4, 0), Vector2i(4, 3)])
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	expect_eq(_models_in(overlay, BUS_STOP).size(), 2, "Bus stop models under %TransportOverlay (corners (4, 0) and (4, 3))")
	expect_eq(_models_in(overlay, METRO_STATION).size(), 2, "Metro station models under %TransportOverlay (corners (4, 0) and (10, 0))")
	expect_eq(_models_near(overlay, BUS_STOP, CORNER_4_0, 10.0).size(), 1, "Bus stop models within 10 m of corner (4, 0)")
	expect_eq(_models_near(overlay, METRO_STATION, CORNER_4_0, 10.0).size(), 1, "Metro station models within 10 m of corner (4, 0)")


func AC35_a_last_stop_reached_from_minus_X_puts_the_shelter_at_64_0_minus12_75_not_turned() -> void:
	var stage := _ran_ac35("Azul", [Vector2i(2, 0), Vector2i(4, 0)])
	if stage == null:
		return
	_expect_model(_transport_overlay(stage), BUS_STOP, Vector3(64, 0, -12.75), 0.0, "AC-35, the shelter of Azul's last stop (4, 0), reached from -X")


func AC35_a_line_with_the_single_stop_puts_the_shelter_at_76_0_minus12_75_not_turned() -> void:
	var stage := _ran_ac35("Azul", [Vector2i(4, 0)])
	if stage == null:
		return
	_expect_model(_transport_overlay(stage), BUS_STOP, Vector3(76, 0, -12.75), 0.0, "AC-35, the shelter of Azul's single stop (4, 0)")


func AC35_Rosa_created_first_decides_and_the_shelter_stands_at_67_25_0_minus16_turned_90_degrees() -> void:
	var stage := open_city_stage()
	if _transport_overlay(stage) == null:
		return
	var program := "import Transport\n" + _line_program("Verde", "METRO", [Vector2i(4, 0), Vector2i(10, 0)]) \
			+ _line_program("Rosa", "BUS", [Vector2i(4, 0), Vector2i(4, -2)]) + _line_program("Azul", "BUS", [Vector2i(4, 0), Vector2i(4, 3)])
	if not _run_quiet(stage, program, "AC-35 Rosa"):
		return
	var overlay := _transport_overlay(stage)
	_expect_model(overlay, BUS_STOP, Vector3(67.25, 0, -16), 90.0, "AC-35, the shelter on (4, 0), decided by Rosa")
	expect_eq(_models_near(overlay, BUS_STOP, CORNER_4_0, 10.0).size(), 1, "Bus stop models within 10 m of corner (4, 0), shared by Rosa and Azul")


# --- Added at VERIFY: D1 "Which way", the cases AC-35 does not reach -------------------------------------------

## Azul with stops (2, -2), then (4, 0), its last: the path runs along x on z = -2, then along z on x = 4, so its last edge
## is (4, -1)-(4, 0) and d points from the corner back toward (4, -1): -Z. The node stands at (70, -10) + 6 x (0, -1) +
## 2.75 x (-1, 0) = (67.25, -16), turned +90°.
func D1_a_last_stop_reached_along_Z_puts_the_shelter_back_along_its_last_edge_at_67_25_0_minus16_turned_90() -> void:
	var stage := _ran_ac35("Azul", [Vector2i(2, -2), Vector2i(4, 0)])
	if stage == null:
		return
	_expect_model(_transport_overlay(stage), BUS_STOP, Vector3(67.25, 0, -16), 90.0, "D1, the shelter of Azul's last stop (4, 0), reached along +Z")


## Azul with stops (4, 3), (4, 0), (2, 0): on (4, 0), its middle stop, d is along the first edge toward its next stop
## (2, 0): -X. The node stands at (70, -10) + 6 x (-1, 0) + 2.75 x (0, -1) = (64, -12.75), not turned.
func D1_a_middle_stop_heads_toward_its_next_stop_not_its_previous_one() -> void:
	var stage := _ran_ac35("Azul", [Vector2i(4, 3), Vector2i(4, 0), Vector2i(2, 0)])
	if stage == null:
		return
	_expect_model(_transport_overlay(stage), BUS_STOP, Vector3(64, 0, -12.75), 0.0, "D1, the shelter of Azul's middle stop (4, 0), heading -X")


## Azul with stops (4, 0), (2, 0): d is -X, so the node stands at (64, -12.75), not turned.
func D1_a_first_stop_heading_minus_X_puts_the_shelter_at_64_0_minus12_75_not_turned() -> void:
	var stage := _ran_ac35("Azul", [Vector2i(4, 0), Vector2i(2, 0)])
	if stage == null:
		return
	_expect_model(_transport_overlay(stage), BUS_STOP, Vector3(64, 0, -12.75), 0.0, "D1, the shelter of Azul's first stop (4, 0), heading -X")


# --- AC-36: one height per strip -------------------------------------------------------------------------

func AC36_a_line_with_one_stop_raises_nobody_so_Y_lies_at_0_06() -> void:
	var stage := _ran_ac36_first()
	if stage == null:
		return
	# X took the first colour and has no strip; Y took the second.
	_expect_strip(_transport_overlay(stage), PALETTE[1], 0.06, [Vector2(-110, 90), Vector2(-70, 90)] as Array[Vector2], "AC-36, Y's strip")
	expect_eq(_strip_meshes_of(_transport_overlay(stage), PALETTE[0]).size(), 0, "Meshes in X's colour (X has one stop)")


func AC36_P_and_Q_cross_at_10_110_each_centred_on_its_edges_at_0_065_and_0_07() -> void:
	var stage := _ran_ac36_second()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	_expect_strip(overlay, PALETTE[2], 0.065, [Vector2(-10, 110), Vector2(30, 110)] as Array[Vector2], "AC-36, P's strip")
	_expect_strip(overlay, PALETTE[3], 0.07, [Vector2(10, 90), Vector2(10, 130)] as Array[Vector2], "AC-36, Q's strip")
	expect(_in(_triangles_of_strip(overlay, PALETTE[2]), Vector2(10, 110)), "AC-36: (10, 110) does not lie in P's strip.")
	expect(_in(_triangles_of_strip(overlay, PALETTE[3]), Vector2(10, 110)), "AC-36: (10, 110) does not lie in Q's strip.")


func AC36_after_remove_line_Y_P_and_Q_lie_at_0_06_and_0_065() -> void:
	var stage := _ran_ac36_second()
	if stage == null:
		return
	if not _run_quiet(stage, "import Transport\nTransport.remove_line(\"Y\")", "AC-36 remove Y"):
		return
	_frame(stage)
	var overlay := _transport_overlay(stage)
	_expect_height(_strip_meshes_of(overlay, PALETTE[2]), 0.06, "AC-36 after remove_line(\"Y\"), P's strip")
	_expect_height(_strip_meshes_of(overlay, PALETTE[3]), 0.065, "AC-36 after remove_line(\"Y\"), Q's strip")


# --- D3, D4, B7 -----------------------------------------------------------------------------------------

func D3_with_the_starting_city_the_overlay_is_empty() -> void:
	var stage := open_city_stage()
	var overlay := _transport_overlay(stage)
	if overlay == null:
		return
	_frame(stage)
	expect_eq(_live(overlay).size(), 0, "Children of %TransportOverlay with the starting city (no line) after a frame")


## D4: "They live under a scene-unique node %TransportOverlay, which holds nothing else. No collision, no reaction to the
## mouse." Every live child is a stop model or holds only meshes in a colour of the palette, opaque.
func D4_TransportOverlay_holds_only_stop_models_and_opaque_strips_and_no_collision() -> void:
	var stage := _ran_ac25()
	if stage == null:
		return
	var overlay := _transport_overlay(stage)
	expect(overlay is Node3D, "%TransportOverlay is not a Node3D.")
	for node in overlay.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%TransportOverlay is a %s: stops and strips have no collision." % [overlay.get_path_to(node), node.get_class()])
	for child in _live(overlay):
		if child.scene_file_path == BUS_STOP or child.scene_file_path == METRO_STATION:
			continue
		var meshes := _meshes_of(child)
		if meshes.is_empty():
			problem("%%TransportOverlay holds %s (%s), which is neither a stop model nor a strip." % [child.name, child.get_class()])
		for mesh in meshes:
			var colour := _colour_of(mesh)
			var known := false
			for hex in PALETTE:
				if _same_colour(colour, Color(hex)):
					known = true
			expect(known, "%%TransportOverlay holds the mesh %s in %s, not a colour of D2's palette." % [overlay.get_path_to(mesh), _show_colour(colour)])
			_expect_opaque(mesh, "The mesh %s under %%TransportOverlay" % overlay.get_path_to(mesh))


func B7_City_has_no_inspector_property_for_lines_or_stops() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		for property: Dictionary in _exported(city):
			var lower: String = (property["name"] as String).to_lower()
			if lower.contains("transport") or lower.contains("bus") or lower.contains("metro") or lower.contains("stop"):
				problem("%%City (%s) exports the inspector property %s." % [holder.scene_file_path, property["name"]])


func B7_a_new_City_stage_starts_with_no_line() -> void:
	var stage := open_city_stage()
	var editor := _stage_editor(stage)
	if editor == null:
		return
	expect_eq(run_once(editor, "import Transport\nprint(Transport.line_count, Transport.stop_count)"), ["0 0"] as Array[String],
			"What a Run of print(Transport.line_count, Transport.stop_count) printed on a new City stage")


# --- Assets needed -----------------------------------------------------------------------------------------

func Assets_the_bus_stop_model_fits_3_by_1_5_m_is_about_3_m_tall_with_its_origin_at_the_centre_of_its_base() -> void:
	_expect_stop_model(BUS_STOP, BUS_STOP_FOOTPRINT, BUS_STOP_HEIGHT)


func Assets_the_metro_station_model_fits_3_by_3_m_is_about_3_5_m_tall_with_its_origin_at_the_centre_of_its_base() -> void:
	_expect_stop_model(METRO_STATION, METRO_FOOTPRINT, METRO_HEIGHT)


func Assets_the_bus_stop_has_at_most_300_triangles_and_the_metro_station_at_most_1500() -> void:
	for pair in [[BUS_STOP, BUS_STOP_TRIANGLES], [METRO_STATION, METRO_TRIANGLES]]:
		var path: String = pair[0]
		if not ResourceLoader.exists(path):
			problem("%s does not exist." % path)
			continue
		# Read from the scene's state, so no instance is made here.
		var state := (load(path) as PackedScene).get_state()
		var count := 0
		for i in state.get_node_count():
			for p in state.get_node_property_count(i):
				if state.get_node_property_name(i, p) == &"mesh" and state.get_node_property_value(i, p) is Mesh:
					count += _triangles_of(state.get_node_property_value(i, p) as Mesh, Transform3D.IDENTITY).size()
		expect(count > 0 and count <= int(pair[1]), "%s has %d triangles; at most %d." % [path.get_file(), count, pair[1]])


# --- Running the criteria's programs -------------------------------------------------------------------------

## A new City stage once AC-25's example has run; null, with the problem reported, when it could not run.
func _ran_ac25() -> Node:
	var stage := open_city_stage()
	if _transport_overlay(stage) == null:
		return null
	return stage if _run_quiet(stage, AC25_PROGRAM, "AC-25") else null


func _ran_ac33() -> Node:
	var stage := open_city_stage()
	if _transport_overlay(stage) == null:
		return null
	var program := "import Transport\n"
	for name in ["A", "B", "C"]:
		program += _line_program(name, "BUS", [Vector2i(0, 2), Vector2i(2, 2)])
	return stage if _run_quiet(stage, program, "AC-33") else null


func _ran_ac34() -> Node:
	var stage := open_city_stage()
	if _transport_overlay(stage) == null:
		return null
	var program := "import Transport\n" + _line_program("A", "BUS", [Vector2i(0, 2), Vector2i(2, 2)]) \
			+ _line_program("B", "BUS", [Vector2i(1, 2), Vector2i(3, 2), Vector2i(3, 4)])
	return stage if _run_quiet(stage, program, "AC-34") else null


## AC-35: metro Verde on (4, 0) and (10, 0), then the bus line `name` with these stops.
func _ran_ac35(name: String, stops: Array) -> Node:
	var stage := open_city_stage()
	if _transport_overlay(stage) == null:
		return null
	var program := "import Transport\n" + _line_program("Verde", "METRO", [Vector2i(4, 0), Vector2i(10, 0)]) + _line_program(name, "BUS", stops)
	return stage if _run_quiet(stage, program, "AC-35") else null


func _ran_ac36_first() -> Node:
	var stage := open_city_stage()
	if _transport_overlay(stage) == null:
		return null
	var program := "import Transport\n" + _line_program("X", "BUS", [Vector2i(5, 5)]) + _line_program("Y", "BUS", [Vector2i(-5, 5), Vector2i(-3, 5)])
	return stage if _run_quiet(stage, program, "AC-36 X and Y") else null


func _ran_ac36_second() -> Node:
	var stage := _ran_ac36_first()
	if stage == null:
		return null
	var program := "import Transport\n" + _line_program("P", "BUS", [Vector2i(0, 6), Vector2i(2, 6)]) + _line_program("Q", "BUS", [Vector2i(1, 5), Vector2i(1, 7)])
	return stage if _run_quiet(stage, program, "AC-36 P and Q") else null


func _line_program(name: String, mode: String, stops: Array) -> String:
	var text := "Transport.create_line(\"%s\", TransportMode.%s)\n" % [name, mode]
	for stop: Vector2i in stops:
		text += "Transport.add_stop(\"%s\", %d, %d)\n" % [name, stop.x, stop.y]
	return text


# --- Reading %TransportOverlay ------------------------------------------------------------------------------

func _transport_overlay(stage: Node) -> Node3D:
	var node := _stage_node(stage, "TransportOverlay")
	if node != null and not node is Node3D:
		problem("%%TransportOverlay is a %s, not a Node3D." % node.get_class())
		return null
	return node as Node3D


## The live direct children of the overlay that are instances of `model`.
func _models_in(overlay: Node, model: String) -> Array[Node3D]:
	var found: Array[Node3D] = []
	for child in _live(overlay):
		if child.scene_file_path == model and child is Node3D:
			found.append(child)
	return found


func _models_near(overlay: Node, model: String, at: Vector3, distance: float) -> Array[Node3D]:
	var found: Array[Node3D] = []
	for node in _models_in(overlay, model):
		if Vector2(node.global_position.x, node.global_position.z).distance_to(Vector2(at.x, at.z)) <= distance:
			found.append(node)
	return found


## The one `model` node at `at` (within 0.05 m), turned `yaw` degrees about the vertical axis (its +Z toward
## (sin yaw, 0, cos yaw)), upright. Returns it, or null with the problem reported.
func _expect_model(overlay: Node, model: String, at: Vector3, yaw: float, what: String) -> Node3D:
	var hit: Node3D = null
	for node in _models_in(overlay, model):
		if node.global_position.distance_to(at) <= PLACE_TOLERANCE:
			hit = node
	if hit == null:
		var places: Array[String] = []
		for node in _models_in(overlay, model):
			places.append(_v(node.global_position))
		problem("%s: no %s stands at %s; the %s models stand at %s." % [what, model.get_file(), _v(at), model.get_file(), places])
		return null
	var basis := hit.global_transform.basis
	var facing := Vector3(basis.z.x, 0, basis.z.z).normalized()
	var wanted := Vector3(sin(deg_to_rad(yaw)), 0, cos(deg_to_rad(yaw)))
	var off := rad_to_deg(facing.angle_to(wanted)) if facing != Vector3.ZERO else 180.0
	expect(off <= TURN_TOLERANCE_DEGREES, "%s: its +Z (open side) points toward %s, %.2f° from the %s it should point toward (turned %s°)." % [what, _v(facing), off, _v(wanted), yaw])
	var up := rad_to_deg(basis.y.normalized().angle_to(Vector3.UP))
	expect(up <= TURN_TOLERANCE_DEGREES, "%s is tilted: its +Y is %.2f° from the vertical." % [what, up])
	return hit


## D1: "Each model is placed by its own node (the instance of its .glb), at scale 1, with nothing inside it moved."
func _expect_scale_1_and_inside_untouched(node: Node3D, what: String) -> void:
	var scale := node.global_transform.basis.get_scale()
	expect(scale.is_equal_approx(Vector3.ONE) or (absf(scale.x - 1) <= 0.001 and absf(scale.y - 1) <= 0.001 and absf(scale.z - 1) <= 0.001),
			"%s has the scale %s; it is placed at scale 1." % [what, _v(scale)])
	# A fresh instance's transforms, read from the scene's state (so no instance is made here): every node but the root,
	# with the transform the scene gives it (none: identity).
	var state := (load(node.scene_file_path) as PackedScene).get_state()
	for i in range(1, state.get_node_count()):
		var path := NodePath(String(state.get_node_path(i)).trim_prefix("./"))
		var given := Transform3D.IDENTITY
		for p in state.get_node_property_count(i):
			if state.get_node_property_name(i, p) == &"transform":
				given = state.get_node_property_value(i, p)
		var mine := node.get_node_or_null(path)
		if mine == null:
			problem("%s has no node %s, which a fresh instance of %s has." % [what, path, node.scene_file_path.get_file()])
			continue
		if not mine is Node3D:
			continue
		if not (mine as Node3D).transform.is_equal_approx(given):
			problem("%s: the node %s inside it has the transform %s; in a fresh instance it is %s." % [what, path, (mine as Node3D).transform, given])


## Every MeshInstance3D under the overlay that is not inside a stop model.
func _all_strip_meshes(overlay: Node) -> Array[MeshInstance3D]:
	var found: Array[MeshInstance3D] = []
	for child in _live(overlay):
		if child.scene_file_path == BUS_STOP or child.scene_file_path == METRO_STATION:
			continue
		found.append_array(_meshes_of(child))
	return found


func _colour_of(mesh: MeshInstance3D) -> Color:
	for material in _materials_of(mesh):
		if material is BaseMaterial3D:
			return (material as BaseMaterial3D).albedo_color
	return Color(0, 0, 0, 0)


## The strip meshes whose material is `hex`.
func _strip_meshes_of(overlay: Node, hex: String) -> Array[MeshInstance3D]:
	var found: Array[MeshInstance3D] = []
	if overlay == null:
		return found
	for mesh in _all_strip_meshes(overlay):
		if _same_colour(_colour_of(mesh), Color(hex)):
			found.append(mesh)
	return found


## The triangles of a mesh instance, in global space, as [a, b, c].
func _triangles_of_mesh(mesh_instance: MeshInstance3D) -> Array:
	if mesh_instance.mesh == null:
		return []
	return _triangles_of(mesh_instance.mesh, mesh_instance.global_transform)


func _triangles_of(mesh: Mesh, xform: Transform3D) -> Array:
	var triangles := []
	for surface in mesh.get_surface_count():
		var arrays := mesh.surface_get_arrays(surface)
		var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
		var indices = arrays[Mesh.ARRAY_INDEX]
		if indices == null or (indices as PackedInt32Array).is_empty():
			for i in range(0, vertices.size() - 2, 3):
				triangles.append([xform * vertices[i], xform * vertices[i + 1], xform * vertices[i + 2]])
		else:
			var list := indices as PackedInt32Array
			for i in range(0, list.size() - 2, 3):
				triangles.append([xform * vertices[list[i]], xform * vertices[list[i + 1]], xform * vertices[list[i + 2]]])
	return triangles


## The triangles of a line's strip, seen from above: [Vector2, Vector2, Vector2] on X and Z.
func _triangles_of_strip(overlay: Node, hex: String) -> Array:
	var flat := []
	for mesh in _strip_meshes_of(overlay, hex):
		for triangle in _triangles_of_mesh(mesh):
			flat.append([_xz(triangle[0]), _xz(triangle[1]), _xz(triangle[2])])
	return flat


func _strips_by_name(overlay: Node, colours: Dictionary) -> Dictionary:
	var strips := {}
	for name: String in colours:
		strips[name] = _triangles_of_strip(overlay, colours[name])
		if (strips[name] as Array).is_empty():
			problem("No strip in %s (line %s) under %%TransportOverlay." % [colours[name], name])
	return strips


func _xz(point: Vector3) -> Vector2:
	return Vector2(point.x, point.z)


## Whether `point` is inside one of the triangles, edges included.
func _in(triangles: Array, point: Vector2) -> bool:
	for triangle in triangles:
		if _inside_triangle(triangle[0], triangle[1], triangle[2], point, 0.0001):
			return true
	return false


func _inside_triangle(a: Vector2, b: Vector2, c: Vector2, p: Vector2, margin: float) -> bool:
	var area := (b - a).cross(c - a)
	if absf(area) < 0.000001:
		return false
	var orientation := 1.0 if area > 0 else -1.0
	var d1 := (b - a).cross(p - a) * orientation / (b - a).length()
	var d2 := (c - b).cross(p - b) * orientation / (c - b).length()
	var d3 := (a - c).cross(p - c) * orientation / (a - c).length()
	return d1 >= -margin and d2 >= -margin and d3 >= -margin


## "only in X's strip": in `name`'s strip and in no other of `strips`; an empty name: in none.
func _expect_only_in(strips: Dictionary, point: Vector2, name: String, what: String) -> void:
	var holding: Array[String] = []
	for other: String in strips:
		if _in(strips[other], point):
			holding.append(other)
	var wanted: Array[String] = []
	if name != "":
		wanted.append(name)
	expect(holding == wanted, "%s: (%s, %s) lies in the strips %s; expected %s." % [what, point.x, point.y, holding, "none" if name == "" else "only " + name])


func _expect_square_in(triangles: Array, from: Vector2, to: Vector2, what: String) -> void:
	if triangles.is_empty():
		problem("%s: there is no strip." % what)
		return
	var missing: Array[String] = []
	var x := from.x
	while x <= to.x + 0.0001:
		var z := from.y
		while z <= to.y + 0.0001:
			if not _in(triangles, Vector2(x, z)):
				missing.append("(%s, %s)" % [x, z])
			z += 0.25
		x += 0.25
	expect(missing.is_empty(), "%s: these points of the square from %s to %s lie in no triangle of the strip: %s." % [what, from, to, ", ".join(PackedStringArray(missing.slice(0, 12)))])


## "No point of the strip is drawn twice": no two of its triangles overlap inside (a separating-axis test; touching edges
## do not count).
func _expect_drawn_once(triangles: Array, what: String) -> void:
	if triangles.is_empty():
		problem("%s: there is no strip." % what)
		return
	for i in triangles.size():
		for j in range(i + 1, triangles.size()):
			if _interiors_overlap(triangles[i], triangles[j]):
				problem("%s: the triangles %s and %s overlap, so the points they share are drawn twice." % [what, triangles[i], triangles[j]])
				return


func _interiors_overlap(t: Array, u: Array) -> bool:
	for shape: Array in [t, u]:
		if absf((shape[1] - shape[0]).cross(shape[2] - shape[0])) < 0.000001:
			return false
	for shape: Array in [t, u]:
		for k in 3:
			var edge: Vector2 = shape[(k + 1) % 3] - shape[k]
			var axis := Vector2(-edge.y, edge.x).normalized()
			var t_min := INF
			var t_max := -INF
			var u_min := INF
			var u_max := -INF
			for p: Vector2 in t:
				t_min = minf(t_min, axis.dot(p))
				t_max = maxf(t_max, axis.dot(p))
			for p: Vector2 in u:
				u_min = minf(u_min, axis.dot(p))
				u_max = maxf(u_max, axis.dot(p))
			if t_max <= u_min + 0.0001 or u_max <= t_min + 0.0001:
				return false
	return true


## The larger of the distances along X and along Z from `point` to the polyline `centre` (axis-aligned segments).
func _distance_to_centre(point: Vector2, centre: Array[Vector2]) -> float:
	var best := INF
	for k in centre.size():
		var a := centre[k]
		var b := centre[mini(k + 1, centre.size() - 1)]
		var clamped := Vector2(clampf(point.x, minf(a.x, b.x), maxf(a.x, b.x)), clampf(point.y, minf(a.y, b.y), maxf(a.y, b.y)))
		best = minf(best, maxf(absf(point.x - clamped.x), absf(point.y - clamped.y)))
	return best


func _expect_opaque(mesh: MeshInstance3D, what: String) -> void:
	for material in _materials_of(mesh):
		if not material is BaseMaterial3D:
			problem("%s draws with a %s; its colour and opacity cannot be read as D2 states them." % [what, material.get_class()])
			continue
		var base := material as BaseMaterial3D
		expect(base.transparency == BaseMaterial3D.TRANSPARENCY_DISABLED and is_equal_approx(base.albedo_color.a, 1.0),
				"%s is not opaque (transparency %d, alpha %.2f)." % [what, base.transparency, base.albedo_color.a])


func _expect_height(meshes: Array[MeshInstance3D], height: float, what: String) -> void:
	if meshes.is_empty():
		problem("%s: there is no strip." % what)
		return
	var lowest := INF
	var highest := -INF
	for mesh in meshes:
		for triangle in _triangles_of_mesh(mesh):
			for vertex: Vector3 in triangle:
				lowest = minf(lowest, vertex.y)
				highest = maxf(highest, vertex.y)
	expect(absf(lowest - height) <= STRIP_HEIGHT_TOLERANCE and absf(highest - height) <= STRIP_HEIGHT_TOLERANCE,
			"%s lies from y = %.4f to y = %.4f; it is flat at %.3f m." % [what, lowest, highest, height])


## D2: an opaque strip in `hex`, flat at `height`, 2 m wide, centred on the polyline `centre` and reaching 1 m past its
## ends, with a filled square at every turn.
func _expect_strip(overlay: Node, hex: String, height: float, centre: Array[Vector2], what: String) -> void:
	if overlay == null:
		return
	var meshes := _strip_meshes_of(overlay, hex)
	if meshes.is_empty():
		var colours: Array[String] = []
		for mesh in _all_strip_meshes(overlay):
			colours.append(_show_colour(_colour_of(mesh)))
		problem("%s: no mesh in %s under %%TransportOverlay; the strip meshes there are in %s." % [what, hex, colours])
		return
	for mesh in meshes:
		_expect_opaque(mesh, what)
	_expect_height(meshes, height, what)
	var triangles := _triangles_of_strip(overlay, hex)
	var missing: Array[String] = []
	for k in centre.size():
		var a := centre[k]
		var b := centre[mini(k + 1, centre.size() - 1)]
		var steps := maxi(1, ceili(a.distance_to(b)))
		for s in steps + 1:
			var q := a.lerp(b, float(s) / steps)
			for dx in [-INSIDE, 0.0, INSIDE]:
				for dz in [-INSIDE, 0.0, INSIDE]:
					var point := q + Vector2(dx, dz)
					if not _in(triangles, point):
						missing.append("(%.2f, %.2f)" % [point.x, point.y])
	expect(missing.is_empty(), "%s: %d points within 0.9 m of its centre line %s lie in no triangle of it, e.g. %s." % [what, missing.size(), centre, ", ".join(PackedStringArray(missing.slice(0, 8)))])
	var outside: Array[String] = []
	for triangle in triangles:
		var points: Array[Vector2] = [triangle[0], triangle[1], triangle[2], (triangle[0] + triangle[1]) / 2, (triangle[1] + triangle[2]) / 2,
				(triangle[2] + triangle[0]) / 2, (triangle[0] + triangle[1] + triangle[2]) / 3]
		for point in points:
			if _distance_to_centre(point, centre) > HALF_WIDTH + OUTSIDE_TOLERANCE:
				outside.append("(%.2f, %.2f)" % [point.x, point.y])
	expect(outside.is_empty(), "%s: points of its triangles lie more than 1 m from its centre line %s: %s." % [what, centre, ", ".join(PackedStringArray(outside.slice(0, 8)))])


## "Assets needed": within its footprint (X by Z), about its height, bottom on y = 0 and origin at the centre of its base.
func _expect_stop_model(model: String, footprint: Vector2, height: float) -> void:
	if not ResourceLoader.exists(model):
		problem("%s does not exist." % model)
		return
	var bounds := _scene_mesh_bounds(load(model) as PackedScene)
	if bounds.size == Vector3.ZERO:
		problem("%s has no mesh." % model)
		return
	expect(bounds.size.x <= footprint.x + 0.01, "%s is %.3f m long on X; its footprint is within %.1f m." % [model.get_file(), bounds.size.x, footprint.x])
	expect(bounds.size.z <= footprint.y + 0.01, "%s is %.3f m deep on Z; its footprint is within %.1f m." % [model.get_file(), bounds.size.z, footprint.y])
	expect(absf(bounds.size.y - height) <= MODEL_SIZE_TOLERANCE, "%s is %.3f m tall; about %.1f m (within %.2f)." % [model.get_file(), bounds.size.y, height, MODEL_SIZE_TOLERANCE])
	expect(absf(bounds.position.y) <= 0.01, "%s has its bottom at y = %.3f; its origin is at its base." % [model.get_file(), bounds.position.y])
	var middle := bounds.get_center()
	expect(absf(middle.x) <= 0.05 and absf(middle.z) <= 0.05, "%s is centred on (%.3f, %.3f) in X and Z; its origin is at the centre of its base." % [model.get_file(), middle.x, middle.z])
