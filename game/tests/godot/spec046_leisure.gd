extends "res://tests/godot/spec045_transport.gd"
## Spec 046 - Leisure: parks, sports courts and plazas on the grid give the houses around them happiness. The criteria
## about the game: AC-26 (the user's preview run on the City stage: a node on each place's cell in the frame the Run ends,
## the models 4.25 s later, three circles at once), AC-27 (remove(1, 2) and the other two removals), AC-28 (the Modules
## panel's Leisure section), AC-33 (streets frame a leisure place's block), D1 to D4 (the models on their cells, the
## construction site, the circles' colour, size and height, %LeisureOverlay), B6 (no inspector property, a new stage has no
## place) and the three models of "Assets needed" (footprint within the 13 m lot, origin at the centre of the base). AC-29
## (the sandbox's fifteen boxes) is in spec046_sandbox_boxes.gd; the Scripting criteria are in
## game/tests/ProjectH.Scripting.Tests (Leisure/, World/LeisureGridTests.cs, CodeAssistance/LeisureCodeAssistTests.cs).
##
## This script extends spec 045's checks for their City-stage helpers and, through them, those of specs 043 to 007
## (_stage_node, _frame, _pass, _expect_kind_at, _live, _node_at, _houses, _scene_mesh_bounds, _mesh_box, _meshes_of,
## _materials_of, _piece_centre, _stage_editor, _run_quiet, _cell, and the Modules-panel helpers). Like them, it runs only
## its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage, with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order, a budget of 10000, no leisure place; "Run of a main.ai" is run_once (checks.gd);
## - the centre of cell (X, Z) is (20 X, 0, 20 Z); "a frame" is spec 033's _frame; "4.25 s of real time later" is 17 frames
##   of 0.25 s;
## - how %LeisureOverlay is read (D2, D4): every live direct child is one circle, the disc and its edge under it. A
##   circle's centre and radius are read from the world-space box of the meshes under it (its X and Z centre, half its X
##   and Z size), its height from the box's lowest and highest Y;
## - corner (x, z) of the grid is the point (20 x - 10, 20 z - 10); a street piece's centre is read as in spec 053.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec046_leisure.gd

const PARK := "res://assets/models/buildings/leisure_park.glb"
const SPORTS_COURT := "res://assets/models/buildings/leisure_sports_court.glb"
const PLAZA := "res://assets/models/buildings/leisure_plaza.glb"

## D2: the circle's radius, radius x 20 m, the same for every type.
const LEISURE_RADIUS := 100.0
const LEISURE_RADIUS_TOLERANCE := 1.0
## D2: "lying flat at y = 0.04 m (0.037 to 0.045 m is accepted)".
const LEISURE_LOWEST := 0.037
const LEISURE_HIGHEST := 0.045
## D2: the disc's and the edge's colour and opacities.
const LEISURE_COLOUR := "#8CC976"
const LEISURE_DISC_ALPHA := 0.18
const LEISURE_EDGE_ALPHA := 0.60
const LEISURE_ALPHA_TOLERANCE := 0.02

## The user's preview (Request), as main.ai.
const PREVIEW := "import Leisure\nLeisure.build(LeisureType.PARK, 4, -3)\nLeisure.build(LeisureType.SPORTS_COURT, -6, 2)\nLeisure.expand(LeisureType.PARK)  # a IA escolhe a célula\nif Leisure.coverage < 80:\n    Leisure.expand(LeisureType.PLAZA)"

## AC-26: the places of the preview, by cell.
const PARK_4_M3 := Vector2i(4, -3)
const COURT_M6_2 := Vector2i(-6, 2)
const PARK_1_2 := Vector2i(1, 2)

## AC-33: the centres (X, Z) of the 8 segments on the sides of block (2, -2) (cells (4, -4) to (5, -3); lines x = 4, x = 6,
## z = -4, z = -2) and of the 8 of block (-3, 1) (cells (-6, 2) to (-5, 3); lines x = -6, x = -4, z = 2, z = 4).
const BLOCK_2_M2_SEGMENTS: Array[Vector2] = [
	Vector2(70, -80), Vector2(70, -60), Vector2(110, -80), Vector2(110, -60),
	Vector2(80, -90), Vector2(100, -90), Vector2(80, -50), Vector2(100, -50),
]
const BLOCK_M3_1_SEGMENTS: Array[Vector2] = [
	Vector2(-130, 40), Vector2(-130, 60), Vector2(-90, 40), Vector2(-90, 60),
	Vector2(-120, 30), Vector2(-100, 30), Vector2(-120, 70), Vector2(-100, 70),
]
## AC-33: the corners of both blocks, where a crossing stands.
const BLOCK_CORNERS: Array[Vector2] = [
	Vector2(70, -90), Vector2(110, -90), Vector2(70, -50), Vector2(110, -50),
	Vector2(-130, 30), Vector2(-90, 30), Vector2(-130, 70), Vector2(-90, 70),
]

## "Assets needed": every model within its 13 x 13 m lot; heights from the model notes (park trees up to about 8 m, the
## court's light posts about 6 m, the plaza's fountain about 3 m), with room to spare.
const PARK_MAX_HEIGHT := 9.0
const COURT_MAX_HEIGHT := 8.0
const PLAZA_MAX_HEIGHT := 4.0

const LEISURE_CHECKS: Array[String] = [
	"AC26_in_the_frame_the_Run_ends_Buildings_holds_the_20_houses_and_one_node_on_each_places_cell_and_nothing_else",
	"AC26_four_and_a_quarter_seconds_later_park_models_stand_at_80_0_minus60_and_20_0_40_and_a_court_at_minus120_0_40",
	"AC26_from_the_frame_the_Run_ends_LeisureOverlay_holds_three_circles_of_radius_100_on_the_three_cells",
	"AC26_after_the_Run_coverage_is_100_and_the_budget_5500",
	"AC27_within_one_frame_of_remove_1_2_no_node_stands_at_20_0_40_and_two_circles_remain",
	"AC27_after_remove_4_minus3_and_remove_minus6_2_the_overlay_is_empty",
	"AC28_the_Modules_panel_has_a_Leisure_section_right_after_Transport",
	"AC28_the_Leisure_section_lists_the_4_variables_and_the_7_methods_of_AC1",
	"AC28_after_the_run_of_AC26_the_section_shows_building_count_3_and_coverage_100_at_its_next_refresh",
	"AC33_in_the_frame_the_Run_ends_Streets_holds_the_16_segments_of_blocks_2_minus2_and_minus3_1_and_their_crossings",
	"AC33_after_the_three_removals_none_of_the_16_segments_remains_and_Streets_holds_the_59_pieces_again",
	"D1_a_place_removed_while_its_site_stands_leaves_nothing_on_its_cell",
	"D1_no_CollisionObject3D_under_Buildings_once_the_places_stand",
	"D2_each_circle_is_a_leaf_green_disc_at_18_percent_with_an_edge_at_60_percent",
	"D2_each_circle_lies_flat_between_0_037_and_0_045_m",
	"D3_with_the_starting_city_the_overlay_is_empty",
	"D4_LeisureOverlay_holds_only_circles_and_no_collision",
	"B6_City_has_no_inspector_property_for_leisure_places",
	"B6_a_new_City_stage_starts_with_no_leisure_place",
	"Assets_the_park_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_the_sports_court_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_the_plaza_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
]


func _run_all() -> void:
	await process_frame
	for check in LEISURE_CHECKS:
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


# --- AC-26: the user's preview ---------------------------------------------------------------------

func AC26_in_the_frame_the_Run_ends_Buildings_holds_the_20_houses_and_one_node_on_each_places_cell_and_nothing_else() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, PREVIEW, "AC-26"):
		return
	_expect_same_houses(before, "in the frame the Run of the preview ends")
	for cell in [PARK_4_M3, COURT_M6_2, PARK_1_2]:
		var at := _cell(cell)
		var here := _nodes_near(buildings, at)
		expect(here.size() == 1, "In the frame the Run ends, %%Buildings holds %d nodes at %s; exactly one (the site or the model)." % [here.size(), _v(at)])
		if here.size() == 1:
			var path: String = here[0].scene_file_path
			expect(path == SITE or path == PARK or path == SPORTS_COURT,
					"In the frame the Run ends, the node at %s is %s; the construction site or the place's model." % [_v(at), path.get_file()])
	expect_eq(_live(buildings).size(), 23, "Children of %Buildings in the frame the Run ends (20 houses and the three places)")


func AC26_four_and_a_quarter_seconds_later_park_models_stand_at_80_0_minus60_and_20_0_40_and_a_court_at_minus120_0_40() -> void:
	var stage := _ran_preview()
	if stage == null:
		return
	var buildings := _stage_node(stage, "Buildings")
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(PARK_4_M3), PARK, "4.25 s after the Run of the preview")
	_expect_kind_at(buildings, _cell(PARK_1_2), PARK, "4.25 s after the Run of the preview")
	_expect_kind_at(buildings, _cell(COURT_M6_2), SPORTS_COURT, "4.25 s after the Run of the preview")
	var plazas := 0
	for child in _live(buildings):
		if child.scene_file_path == PLAZA:
			plazas += 1
	expect_eq(plazas, 0, "Plaza models in %Buildings 4.25 s after the Run (coverage was 100, so no plaza)")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4.25 s after the Run")
	expect_eq(_live(buildings).size(), 23, "Children of %Buildings 4.25 s after the Run")


## D3: "a circle appears in the frame build runs, while the place's cell still shows its construction site".
func AC26_from_the_frame_the_Run_ends_LeisureOverlay_holds_three_circles_of_radius_100_on_the_three_cells() -> void:
	var stage := _ran_preview()
	if stage == null:
		return
	_expect_leisure_circles(stage, [PARK_4_M3, COURT_M6_2, PARK_1_2], "In the frame the Run of the preview ends")


func AC26_after_the_Run_coverage_is_100_and_the_budget_5500() -> void:
	var stage := _ran_preview()
	if stage == null:
		return
	var city := _stage_node(stage, "City")
	var budget: Variant = city.get("EconomyBudget")
	expect((typeof(budget) == TYPE_FLOAT or typeof(budget) == TYPE_INT) and absf(float(budget) - 5500.0) <= 0.001,
			"%%City.EconomyBudget after the Run of the preview: expected 5500 (10000 less three places of 1500), got %s." % [budget])
	expect_eq(run_once(_stage_editor(stage), "import Leisure\nprint(Leisure.coverage, Leisure.building_count)"), ["100 3"] as Array[String],
			"What print(Leisure.coverage, Leisure.building_count) printed after the Run of the preview")


# --- AC-27: removals ---------------------------------------------------------------------------------------

func AC27_within_one_frame_of_remove_1_2_no_node_stands_at_20_0_40_and_two_circles_remain() -> void:
	var stage := _ran_preview()
	if stage == null:
		return
	var buildings := _stage_node(stage, "Buildings")
	if not _run_quiet(stage, "import Leisure\nLeisure.remove(1, 2)", "AC-27"):
		return
	_frame(stage)
	var left := _node_at(buildings, _cell(PARK_1_2))
	expect(left == null, "One frame after the Run of Leisure.remove(1, 2), %s still stands at (20, 0, 40)." % ("nothing" if left == null else left.scene_file_path.get_file()))
	_expect_leisure_circles(stage, [PARK_4_M3, COURT_M6_2], "One frame after the Run of Leisure.remove(1, 2)")
	# "whether it still showed its site or its model": the same once the models stand.
	var later := _ran_preview()
	if later == null:
		return
	_pass(later, SITE_SECONDS + FRAME)
	if not _run_quiet(later, "import Leisure\nLeisure.remove(1, 2)", "AC-27 after the models"):
		return
	_frame(later)
	expect(_node_at(_stage_node(later, "Buildings"), _cell(PARK_1_2)) == null,
			"One frame after Leisure.remove(1, 2) ran once the park's model stood, something still stands at (20, 0, 40).")


func AC27_after_remove_4_minus3_and_remove_minus6_2_the_overlay_is_empty() -> void:
	var stage := _ran_preview()
	if stage == null:
		return
	var overlay := _leisure_overlay(stage)
	if overlay == null:
		return
	if not _run_quiet(stage, "import Leisure\nLeisure.remove(1, 2)", "AC-27"):
		return
	if not _run_quiet(stage, "import Leisure\nLeisure.remove(4, -3)\nLeisure.remove(-6, 2)", "AC-27 the other two"):
		return
	_frame(stage)
	expect_eq(_live(overlay).size(), 0, "Children of %LeisureOverlay one frame after the three removals")


# --- AC-28: the Modules panel ---------------------------------------------------------------------------

func AC28_the_Modules_panel_has_a_Leisure_section_right_after_Transport() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var transport := titles.find("Transport")
	expect(transport >= 0 and transport + 1 < titles.size() and titles[transport + 1] == "Leisure",
			"The sections of %%ModulesPanel are %s: Leisure does not come right after Transport." % [titles])
	expect(titles.count("Leisure") == 1, "%%ModulesPanel has %d sections titled Leisure." % titles.count("Leisure"))


func AC28_the_Leisure_section_lists_the_4_variables_and_the_7_methods_of_AC1() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Leisure")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Leisure"]), "Texts in the unfolded section Leisure, in tree order")


func AC28_after_the_run_of_AC26_the_section_shows_building_count_3_and_coverage_100_at_its_next_refresh() -> void:
	var stage := open_city_stage()
	var editor := _stage_editor(stage)
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Leisure")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Leisure", "building_count"), "0", "Leisure: the value next to building_count before the run")
	expect_eq(run_once(editor, PREVIEW), [] as Array[String], "What the run of the preview printed")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Leisure", "building_count"), "3", "Leisure: the value next to building_count at the panel's next refresh")
	expect_eq(_value_next_to(panel, "Leisure", "coverage"), "100", "Leisure: the value next to coverage at the panel's next refresh")


# --- AC-33: streets frame a leisure place's block ----------------------------------------------------------

func AC33_in_the_frame_the_Run_ends_Streets_holds_the_16_segments_of_blocks_2_minus2_and_minus3_1_and_their_crossings() -> void:
	var stage := open_city_stage()
	var streets := _stage_node(stage, "Streets")
	if streets == null:
		return
	_frame(stage)
	var before := _live(streets)
	expect_eq(before.size(), STARTING_STREET_PIECES, "Setup: pieces in %Streets with the starting city")
	if not _run_quiet(stage, PREVIEW, "AC-33"):
		return
	var after := _live(streets)
	for piece in before:
		if not after.has(piece):
			problem("A street piece of the starting city (%s) is gone or replaced after the Run of the preview." % piece.name)
	var centres := _street_centres(after)
	var wanted: Array[Vector2] = []
	wanted.append_array(BLOCK_2_M2_SEGMENTS)
	wanted.append_array(BLOCK_M3_1_SEGMENTS)
	wanted.append_array(BLOCK_CORNERS)
	for point in wanted:
		expect(_has_centre(centres, point), "In the frame the Run of the preview ends, no piece of %%Streets is centred on (%.0f, %.0f)." % [point.x, point.y])


func AC33_after_the_three_removals_none_of_the_16_segments_remains_and_Streets_holds_the_59_pieces_again() -> void:
	var stage := open_city_stage()
	var streets := _stage_node(stage, "Streets")
	if streets == null:
		return
	_frame(stage)
	if not _run_quiet(stage, PREVIEW, "AC-33"):
		return
	if not _run_quiet(stage, "import Leisure\nLeisure.remove(1, 2)\nLeisure.remove(4, -3)\nLeisure.remove(-6, 2)", "AC-33 removals"):
		return
	_frame(stage)
	var after := _live(streets)
	expect_eq(after.size(), STARTING_STREET_PIECES, "Pieces in %Streets one frame after the three removals")
	var centres := _street_centres(after)
	var gone: Array[Vector2] = []
	gone.append_array(BLOCK_2_M2_SEGMENTS)
	gone.append_array(BLOCK_M3_1_SEGMENTS)
	for point in gone:
		expect(not _has_centre(centres, point), "One frame after the three removals, a piece of %%Streets is still centred on (%.0f, %.0f)." % [point.x, point.y])


# --- D1: models and sites -----------------------------------------------------------------------------------

## D1 / spec 064 B7: a place removed while its site stands goes at once with its site, leaving the cell empty.
func D1_a_place_removed_while_its_site_stands_leaves_nothing_on_its_cell() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, "import Leisure\nLeisure.build(LeisureType.PLAZA, 6, 0)", "D1"):
		return
	if not _expect_kind_at(buildings, _cell(Vector2i(6, 0)), SITE, "Setup: right after the Run"):
		return
	if not _run_quiet(stage, "import Leisure\nLeisure.remove(6, 0)", "D1 remove"):
		return
	_frame(stage)
	var left := _node_at(buildings, _cell(Vector2i(6, 0)))
	expect(left == null, "One frame after the plaza was removed during its site, %s still stands at (120, 0, 0)." % ("nothing" if left == null else left.scene_file_path.get_file()))
	_pass(stage, SITE_SECONDS + FRAME)
	expect(_node_at(buildings, _cell(Vector2i(6, 0))) == null, "4.25 s later, something stands at (120, 0, 0) again.")


func D1_no_CollisionObject3D_under_Buildings_once_the_places_stand() -> void:
	var stage := _ran_preview()
	if stage == null:
		return
	var buildings := _stage_node(stage, "Buildings")
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(COURT_M6_2), SPORTS_COURT, "Setup: 4.25 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


# --- D2 to D4: the circles ---------------------------------------------------------------------------------

func D2_each_circle_is_a_leaf_green_disc_at_18_percent_with_an_edge_at_60_percent() -> void:
	var stage := _ran_preview()
	if stage == null:
		return
	var circles := _leisure_circles(stage)
	if circles.size() != 3:
		problem("Setup: expected three circles under %%LeisureOverlay, found %d." % circles.size())
		return
	var wanted := Color(LEISURE_COLOUR)
	for circle in circles:
		var colours: Array[Color] = []
		for mesh_instance in _meshes_of(circle):
			for material in _materials_of(mesh_instance):
				if not material is BaseMaterial3D:
					problem("A material of a circle (on %s) is a %s; its colour cannot be read as D2 states it." % [mesh_instance.name, material.get_class()])
					continue
				var base := material as BaseMaterial3D
				expect(base.transparency != BaseMaterial3D.TRANSPARENCY_DISABLED,
						"A material of a circle (on %s) is not transparent; D2's disc and edge are see-through." % mesh_instance.name)
				colours.append(base.albedo_color)
		var disc := false
		var edge := false
		for colour in colours:
			var same_rgb := absf(colour.r - wanted.r) <= 0.01 and absf(colour.g - wanted.g) <= 0.01 and absf(colour.b - wanted.b) <= 0.01
			if same_rgb and absf(colour.a - LEISURE_DISC_ALPHA) <= LEISURE_ALPHA_TOLERANCE:
				disc = true
			if same_rgb and absf(colour.a - LEISURE_EDGE_ALPHA) <= LEISURE_ALPHA_TOLERANCE:
				edge = true
		var where := _v(_mesh_box(circle).get_center())
		expect(disc, "No material of the circle at %s is %s at 18 %% opacity (the disc); its colours are %s." % [where, LEISURE_COLOUR, colours])
		expect(edge, "No material of the circle at %s is %s at 60 %% opacity (the edge); its colours are %s." % [where, LEISURE_COLOUR, colours])


## D2: above district areas (0.01 m) and every street piece (at most 0.035 m), below Telecom's circles (0.05 m).
func D2_each_circle_lies_flat_between_0_037_and_0_045_m() -> void:
	var stage := _ran_preview()
	if stage == null:
		return
	var circles := _leisure_circles(stage)
	if circles.is_empty():
		problem("Setup: %LeisureOverlay holds no circle after the Run of the preview.")
		return
	for circle in circles:
		for mesh_instance in _meshes_of(circle):
			var box := mesh_instance.global_transform * mesh_instance.get_aabb()
			expect(box.position.y >= LEISURE_LOWEST - 0.0001 and box.end.y <= LEISURE_HIGHEST + 0.0001,
					"A mesh of the circle at %s lies from y = %.4f to %.4f; D2: flat at 0.04 m (0.037 to 0.045)." % [_v(_mesh_box(circle).get_center()), box.position.y, box.end.y])


func D3_with_the_starting_city_the_overlay_is_empty() -> void:
	var stage := open_city_stage()
	var overlay := _leisure_overlay(stage)
	if overlay == null:
		return
	_frame(stage)
	expect_eq(_live(overlay).size(), 0, "Children of %LeisureOverlay with the starting city (no leisure place) after a frame")


func D4_LeisureOverlay_holds_only_circles_and_no_collision() -> void:
	var stage := _ran_preview()
	if stage == null:
		return
	var overlay := _leisure_overlay(stage)
	if overlay == null:
		return
	for child in _live(overlay):
		expect(child.scene_file_path == "", "%%LeisureOverlay holds %s, an instance of %s; it holds only circles." % [child.name, child.scene_file_path])
		expect(not _meshes_of(child).is_empty(), "%%LeisureOverlay holds %s, which has no mesh; it holds only circles." % child.name)
	for node in overlay.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%LeisureOverlay is a %s: circles have no collision." % [overlay.get_path_to(node), node.get_class()])


# --- B6 ------------------------------------------------------------------------------------------------------

func B6_City_has_no_inspector_property_for_leisure_places() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		for property: Dictionary in _exported(city):
			var lower: String = (property["name"] as String).to_lower()
			if lower.contains("leisure") or lower.contains("park") or lower.contains("plaza") or lower.contains("court"):
				problem("%%City (%s) exports the inspector property %s." % [holder.scene_file_path, property["name"]])


func B6_a_new_City_stage_starts_with_no_leisure_place() -> void:
	var stage := open_city_stage()
	var editor := _stage_editor(stage)
	if editor == null:
		return
	expect_eq(run_once(editor, "import Leisure\nprint(Leisure.building_count, Leisure.coverage)"), ["0 0"] as Array[String],
			"What a Run of print(Leisure.building_count, Leisure.coverage) printed on a new City stage")


# --- Assets needed -------------------------------------------------------------------------------------------

func Assets_the_park_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_lot_model(PARK, PARK_MAX_HEIGHT)


func Assets_the_sports_court_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_lot_model(SPORTS_COURT, COURT_MAX_HEIGHT)


func Assets_the_plaza_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_lot_model(PLAZA, PLAZA_MAX_HEIGHT)


# --- Helpers ---------------------------------------------------------------------------------------------------

## A new City stage once the preview has run; null, with the problem reported, when it could not run.
func _ran_preview() -> Node:
	var stage := open_city_stage()
	if _stage_node(stage, "Buildings") == null or _leisure_overlay(stage) == null:
		return null
	if not _run_quiet(stage, PREVIEW, "AC-26"):
		return null
	return stage


func _leisure_overlay(stage: Node) -> Node3D:
	var node := _stage_node(stage, "LeisureOverlay")
	if node != null and not node is Node3D:
		problem("%%LeisureOverlay is a %s, not a Node3D." % node.get_class())
		return null
	return node as Node3D


func _leisure_circles(stage: Node) -> Array[Node]:
	var overlay := _leisure_overlay(stage)
	if overlay == null:
		return [] as Array[Node]
	return _live(overlay)


## Exactly one circle per place cell, each centred on its cell's centre with radius 100.
func _expect_leisure_circles(stage: Node, cells: Array, when: String) -> void:
	if _leisure_overlay(stage) == null:
		return
	var circles := _leisure_circles(stage)
	expect_eq(circles.size(), cells.size(), "Circles under %%LeisureOverlay %s" % when.to_lower())
	for cell: Vector2i in cells:
		var wanted := _cell(cell)
		var hit: Node = null
		for circle in circles:
			var box := _mesh_box(circle)
			if box.size != Vector3.ZERO and Vector2(box.get_center().x, box.get_center().z).distance_to(Vector2(wanted.x, wanted.z)) <= DISTANCE:
				hit = circle
		if hit == null:
			var centres: Array[String] = []
			for circle in circles:
				centres.append(_v(_mesh_box(circle).get_center()))
			problem("%s, no circle is centred on %s; the circles' centres are %s." % [when, _v(wanted), centres])
			continue
		var box := _mesh_box(hit)
		expect(absf(box.size.x / 2.0 - LEISURE_RADIUS) <= LEISURE_RADIUS_TOLERANCE and absf(box.size.z / 2.0 - LEISURE_RADIUS) <= LEISURE_RADIUS_TOLERANCE,
				"%s, the circle on %s is %.2f x %.2f m across; its radius is 100 m (radius x 20)." % [when, _v(wanted), box.size.x, box.size.z])


## The live nodes of %Buildings standing at this point (within DISTANCE).
func _nodes_near(buildings: Node, at: Vector3) -> Array[Node3D]:
	var found: Array[Node3D] = []
	for child in _live(buildings):
		if child is Node3D and (child as Node3D).global_position.distance_to(at) <= DISTANCE:
			found.append(child)
	return found


func _street_centres(pieces: Array[Node]) -> Array[Vector2]:
	var centres: Array[Vector2] = []
	for piece in pieces:
		centres.append(_piece_centre(piece))
	return centres


func _has_centre(centres: Array[Vector2], point: Vector2) -> bool:
	for centre in centres:
		if centre.distance_to(point) <= 0.05:
			return true
	return false


## "Assets needed": within 13 x 13 m like every building, origin at the centre of its base, mostly flat.
func _expect_lot_model(path: String, max_height: float) -> void:
	if not ResourceLoader.exists(path):
		problem("%s does not exist." % path)
		return
	var scene := load(path) as PackedScene
	if scene == null:
		problem("%s is not a scene." % path)
		return
	var bounds := _scene_mesh_bounds(scene)
	if bounds.size == Vector3.ZERO:
		problem("%s has no mesh." % path)
		return
	expect(bounds.size.x <= LOT, "%s is %.2f m wide on X; at most 13." % [path.get_file(), bounds.size.x])
	expect(bounds.size.z <= LOT, "%s is %.2f m wide on Z; at most 13." % [path.get_file(), bounds.size.z])
	expect(absf(bounds.position.y) <= 0.05, "%s has its bottom at y = %.3f; expected 0 within 0.05." % [path.get_file(), bounds.position.y])
	expect(bounds.size.y > 0.5 and bounds.size.y <= max_height, "%s is %.2f m tall; at most %.1f (mostly flat, Assets needed)." % [path.get_file(), bounds.size.y, max_height])
	var centre := bounds.get_center()
	expect(absf(centre.x) <= 0.5 and absf(centre.z) <= 0.5,
			"%s: its meshes are centred on (%.2f, %.2f) in X and Z; the origin is at the lot centre, within 0.5 m." % [path.get_file(), centre.x, centre.z])
