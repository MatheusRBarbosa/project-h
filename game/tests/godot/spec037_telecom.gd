extends "res://tests/godot/spec035_utilities.gd"
## Spec 037 - Telecom: towers with a circular range give the houses they reach signal and a little happiness. The criteria
## about the game: AC-23 (expand() on the City stage: a site, then the tower, and its circle at once), AC-24 (a tower on
## (6, 0): its circle and 16 markers; gone after remove_tower), AC-25 (one grid for the view and the city), AC-26 (the
## Modules panel's Telecom section), AC-31 (a tower's block gets streets), D1 to D8 (the tower's model, the circles, the
## markers, when they update, %TelecomOverlay, sites, streets) and B5 (no inspector property). AC-27 (the sandbox's nine
## boxes) is in spec037_sandbox_boxes.gd; the Scripting criteria are in game/tests/ProjectH.Scripting.Tests (Telecom/,
## World/TelecomGridTests.cs, CodeAssistance/TelecomCodeAssistTests.cs); the file guards of A1 and D8 are in
## Game/TelecomGameTests.cs.
##
## This script extends spec 035's checks for their City-stage helpers (_houses, _expect_same_houses, _scene_mesh_bounds,
## _new_city) and, through them, spec 033's (_stage_node, _frame, _pass, _expect_kind_at, _live, _node_at, _is_live, _v)
## and spec 007's Modules-panel helpers (_section, _unfold, _texts_in, _value_next_to, _refresh, _exported). Like them, it
## runs only its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage, with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order, a budget of 10000, no tower; "Run of a main.ai" is run_once (checks.gd);
## - the centre of cell (X, Z) is (20 X, 0, 20 Z); "a frame" is spec 033's _frame (the stage root's _process, then the
##   clock bar's); "4.25 s later" is 17 such frames of 0.25 s;
## - how %TelecomOverlay is read (D2, D3, D5): every live direct child is one circle or one marker. A marker is an instance
##   of MARKER (D-160); every other child is a circle, the disc and its edge under it. A circle's centre and radius are
##   read from the world-space box of the meshes under it (its X and Z centre, half its X and Z size); a marker's place is
##   its global position, the badge centre (the model's origin), 12 m above its house cell.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec037_telecom.gd

const TOWER := "res://assets/models/buildings/building_telecom_tower.glb"
const MARKER := "res://assets/models/effects/marker_no_signal.glb"

## D2: the circle's radius, tower_radius x 20 m.
const RADIUS := 100.0
## D2: within a metre, so an edge drawn just outside or inside the radius still counts.
const RADIUS_TOLERANCE := 1.0
## D2: "lying just above the ground (about 0.05 m)".
const CIRCLE_LOWEST := 0.01
const CIRCLE_HIGHEST := 0.15
## D2: the disc's and the edge's colour, and their opacities.
const CIRCLE_COLOUR := "#7CC4E8"
const DISC_ALPHA := 0.18
const EDGE_ALPHA := 0.60
const ALPHA_TOLERANCE := 0.02
## D-160: the marker's centre is 12 m above the ground.
const MARKER_HEIGHT := 12.0
## The model note: the badge is 2.4 m across.
const MARKER_ACROSS := 2.4

## The 4 houses of the 20 that a tower on (6, 0) reaches (AC-11).
const REACHED_FROM_6_0: Array[Vector2i] = [Vector2i(1, 0), Vector2i(2, -1), Vector2i(2, 0), Vector2i(2, 1)]

## The first 20 cells of the fill order: the starting houses.
const STARTING_HOUSES: Array[Vector2i] = [
	Vector2i(0, 0),
	Vector2i(0, -1), Vector2i(-1, 0), Vector2i(1, 0), Vector2i(0, 1),
	Vector2i(-1, -1), Vector2i(1, -1), Vector2i(-1, 1), Vector2i(1, 1),
	Vector2i(0, -2), Vector2i(-2, 0), Vector2i(2, 0), Vector2i(0, 2),
	Vector2i(-1, -2), Vector2i(1, -2), Vector2i(-2, -1), Vector2i(2, -1), Vector2i(-2, 1), Vector2i(2, 1), Vector2i(-1, 2),
]

## Spec 053: the starting city's streets (44 strips and 15 squares).
const STARTING_STREET_PIECES := 59

## AC-31: the centres (X, Z) of the 8 strips framing block (3, 0) and of the 4 squares at its corners (corner (x, z) is
## the point (20x - 10, 20z - 10)).
const BLOCK_3_0_PIECES: Array[Vector2] = [
	Vector2(110, 0), Vector2(110, 20), Vector2(150, 0), Vector2(150, 20),
	Vector2(120, -10), Vector2(140, -10), Vector2(120, 30), Vector2(140, 30),
	Vector2(110, -10), Vector2(150, -10), Vector2(110, 30), Vector2(150, 30),
]

const TELECOM_CHECKS: Array[String] = [
	"AC23_right_after_expand_the_budget_is_9200_and_a_site_stands_at_20_0_40",
	"AC23_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC23_right_after_expand_the_overlay_holds_one_circle_at_20_0_40_of_radius_100_and_no_marker",
	"AC23_D6_four_and_a_quarter_seconds_later_the_site_has_given_way_to_the_tower_model_at_20_0_40",
	"AC24_after_build_tower_6_0_the_overlay_holds_one_circle_at_120_0_0",
	"AC24_after_build_tower_6_0_16_markers_float_12_m_above_the_houses_without_signal",
	"AC24_after_remove_tower_6_0_the_overlay_is_empty_within_one_frame",
	"AC25_after_build_tower_1_2_and_Housing_expand_the_new_house_site_stands_at_minus40_0_minus40",
	"AC25_four_and_a_quarter_seconds_later_the_house_model_stands_at_minus40_0_minus40",
	"AC26_the_Modules_panel_of_the_City_stage_has_a_Telecom_section_after_Utilities",
	"AC26_the_Telecom_section_lists_the_6_variables_and_the_4_methods_of_AC1",
	"AC26_after_a_run_that_builds_a_tower_on_1_2_the_section_shows_tower_count_1_and_coverage_100",
	"AC31_after_build_tower_6_0_Streets_holds_71_pieces_the_59_as_before_and_the_12_of_block_3_0",
	"AC31_after_remove_tower_6_0_Streets_holds_the_59_again_within_one_frame",
	"D1_E_the_tower_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"D1_no_CollisionObject3D_under_Buildings_once_the_tower_stands",
	"D2_the_circle_is_a_sky_blue_disc_at_18_percent_with_an_edge_at_60_percent",
	"D3_with_the_starting_city_and_no_tower_the_overlay_is_empty",
	"D3_the_marker_model_is_a_badge_2_4_m_across_with_its_origin_at_its_centre",
	"D4_houses_added_by_the_host_get_their_markers_within_one_frame",
	"D4_a_house_still_shown_as_a_site_gets_a_marker",
	"D5_TelecomOverlay_holds_no_collision",
	"D6_a_tower_removed_while_its_site_stands_leaves_nothing_on_its_cell",
	"B5_City_has_no_inspector_property_for_towers",
	"B5_a_new_City_stage_starts_with_no_tower",
]


func _run_all() -> void:
	await process_frame
	for check in TELECOM_CHECKS:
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


# --- AC-23: expand() on the City stage -------------------------------------------------------------

func AC23_right_after_expand_the_budget_is_9200_and_a_site_stands_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.expand()", "AC-23"):
		return
	var budget: Variant = city.get("EconomyBudget")
	expect((typeof(budget) == TYPE_FLOAT or typeof(budget) == TYPE_INT) and absf(float(budget) - 9200.0) <= 0.001,
			"%%City.EconomyBudget right after the Run of Telecom.expand(): expected 9200 (10000 less the tower's 800), got %s." % [budget])
	_expect_kind_at(buildings, _cell(Vector2i(1, 2)), SITE, "Right after the Run of Telecom.expand()")
	expect_eq(_live(buildings).size(), 21, "Children of %Buildings right after the Run (20 houses and the tower's site)")


func AC23_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, "import Telecom\nTelecom.expand()", "AC-23"):
		return
	_expect_same_houses(before, "after the Run of Telecom.expand()")


## D4: "They do not wait for construction sites: a tower's circle appears in the frame the tower is built, while its cell
## still shows the site".
func AC23_right_after_expand_the_overlay_holds_one_circle_at_20_0_40_of_radius_100_and_no_marker() -> void:
	var stage := open_city_stage()
	if _overlay(stage) == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.expand()", "AC-23"):
		return
	var parts := _overlay_parts(stage)
	if parts.is_empty():
		return
	_expect_circles(parts, [Vector2i(1, 2)], "Right after the Run of Telecom.expand()")
	expect_eq((parts.markers as Array).size(), 0, "Markers under %TelecomOverlay right after the Run of Telecom.expand() (every house has signal)")


func AC23_D6_four_and_a_quarter_seconds_later_the_site_has_given_way_to_the_tower_model_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.expand()", "AC-23"):
		return
	if not _expect_kind_at(buildings, _cell(Vector2i(1, 2)), SITE, "Setup: right after the Run"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(Vector2i(1, 2)), TOWER, "4.25 s after the Run of Telecom.expand()")
	var towers := 0
	for child in _live(buildings):
		if child.scene_file_path == TOWER:
			towers += 1
	expect_eq(towers, 1, "Telecom tower models in %Buildings 4.25 s after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4.25 s after the Run")


# --- AC-24: a tower on (6, 0) ----------------------------------------------------------------------

func AC24_after_build_tower_6_0_the_overlay_holds_one_circle_at_120_0_0() -> void:
	var stage := open_city_stage()
	if _overlay(stage) == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.build_tower(6, 0)", "AC-24"):
		return
	var parts := _overlay_parts(stage)
	if parts.is_empty():
		return
	_expect_circles(parts, [Vector2i(6, 0)], "Right after the Run of Telecom.build_tower(6, 0)")


func AC24_after_build_tower_6_0_16_markers_float_12_m_above_the_houses_without_signal() -> void:
	var stage := open_city_stage()
	if _overlay(stage) == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.build_tower(6, 0)", "AC-24"):
		return
	var parts := _overlay_parts(stage)
	if parts.is_empty():
		return
	var without_signal: Array[Vector2i] = []
	for cell in STARTING_HOUSES:
		if not REACHED_FROM_6_0.has(cell):
			without_signal.append(cell)
	_expect_markers(parts, without_signal, "Right after the Run of Telecom.build_tower(6, 0)")


func AC24_after_remove_tower_6_0_the_overlay_is_empty_within_one_frame() -> void:
	var stage := open_city_stage()
	var overlay := _overlay(stage)
	if overlay == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.build_tower(6, 0)", "AC-24"):
		return
	if _live(overlay).is_empty():
		problem("Setup: %TelecomOverlay is empty right after the Run of Telecom.build_tower(6, 0).")
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.remove_tower(6, 0)", "AC-24 remove"):
		return
	_frame(stage)
	expect_eq(_live(overlay).size(), 0, "Children of %TelecomOverlay one frame after the Run of Telecom.remove_tower(6, 0)")


# --- AC-25: one grid for the view and the city -----------------------------------------------------

func AC25_after_build_tower_1_2_and_Housing_expand_the_new_house_site_stands_at_minus40_0_minus40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, "import Telecom\nimport Housing\nTelecom.build_tower(1, 2)\nHousing.expand()", "AC-25"):
		return
	_expect_kind_at(buildings, _cell(Vector2i(-2, -2)), SITE, "Right after the Run of Telecom.build_tower(1, 2) and Housing.expand()")
	_expect_kind_at(buildings, _cell(Vector2i(1, 2)), SITE, "Right after the Run of Telecom.build_tower(1, 2) and Housing.expand() (the tower's site)")
	var budget: Variant = city.get("EconomyBudget")
	expect((typeof(budget) == TYPE_FLOAT or typeof(budget) == TYPE_INT) and absf(float(budget) - 8700.0) <= 0.001,
			"%%City.EconomyBudget after the Run: expected 8700 (10000 less 800 and 500), got %s." % [budget])


func AC25_four_and_a_quarter_seconds_later_the_house_model_stands_at_minus40_0_minus40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, "import Telecom\nimport Housing\nTelecom.build_tower(1, 2)\nHousing.expand()", "AC-25"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(Vector2i(-2, -2)), HOUSE, "4.25 s after the Run")
	_expect_kind_at(buildings, _cell(Vector2i(1, 2)), TOWER, "4.25 s after the Run (the tower)")


# --- AC-26: the Modules panel ------------------------------------------------------------------------

func AC26_the_Modules_panel_of_the_City_stage_has_a_Telecom_section_after_Utilities() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var utilities := titles.find("Utilities")
	expect(utilities >= 0 and utilities + 1 < titles.size() and titles[utilities + 1] == "Telecom",
			"The sections of %%ModulesPanel are %s: Telecom does not come right after Utilities." % [titles])
	expect(titles.count("Telecom") == 1, "%%ModulesPanel has %d sections titled Telecom." % titles.count("Telecom"))


## The starting city has no tower: every Telecom value is a new city's (tower_cost and tower_radius are the constants).
func AC26_the_Telecom_section_lists_the_6_variables_and_the_4_methods_of_AC1() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Telecom")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Telecom"]), "Texts in the unfolded section Telecom, in tree order")


func AC26_after_a_run_that_builds_a_tower_on_1_2_the_section_shows_tower_count_1_and_coverage_100() -> void:
	var stage := open_city_stage()
	var editor := _stage_editor(stage)
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Telecom")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Telecom", "tower_count"), "0", "Telecom: the value next to tower_count before the run")
	var printed := run_once(editor, "import Telecom\nprint(Telecom.build_tower(1, 2))")
	expect_eq(printed, ["true"] as Array[String], "What the run of Telecom.build_tower(1, 2) printed")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Telecom", "tower_count"), "1", "Telecom: the value next to tower_count at the panel's next refresh")
	expect_eq(_value_next_to(panel, "Telecom", "coverage"), "100", "Telecom: the value next to coverage at the panel's next refresh")


# --- AC-31: a tower's block gets streets ------------------------------------------------------------

func AC31_after_build_tower_6_0_Streets_holds_71_pieces_the_59_as_before_and_the_12_of_block_3_0() -> void:
	var stage := open_city_stage()
	var streets := _stage_node(stage, "Streets")
	if streets == null:
		return
	_frame(stage)
	var before := _live(streets)
	expect_eq(before.size(), STARTING_STREET_PIECES, "Setup: pieces in %Streets with the starting city")
	if not _run_quiet(stage, "import Telecom\nTelecom.build_tower(6, 0)", "AC-31"):
		return
	var after := _live(streets)
	expect_eq(after.size(), STARTING_STREET_PIECES + 12, "Pieces in %Streets once the Run of Telecom.build_tower(6, 0) has run")
	for piece in before:
		if not after.has(piece):
			problem("A street piece of the starting city (%s) is gone or replaced after the Run of Telecom.build_tower(6, 0)." % piece.name)
	var centres: Array[Vector2] = []
	for piece in after:
		if not before.has(piece):
			centres.append(_piece_centre(piece))
	for wanted in BLOCK_3_0_PIECES:
		var found := false
		for centre in centres:
			if centre.distance_to(wanted) <= 0.05:
				found = true
		expect(found, "After the Run of Telecom.build_tower(6, 0), no new piece of %%Streets is centred on (%.0f, %.0f); the new pieces are centred on %s." % [wanted.x, wanted.y, centres])


func AC31_after_remove_tower_6_0_Streets_holds_the_59_again_within_one_frame() -> void:
	var stage := open_city_stage()
	var streets := _stage_node(stage, "Streets")
	if streets == null:
		return
	_frame(stage)
	var before := _live(streets)
	if not _run_quiet(stage, "import Telecom\nTelecom.build_tower(6, 0)", "AC-31"):
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.remove_tower(6, 0)", "AC-31 remove"):
		return
	_frame(stage)
	var after := _live(streets)
	expect_eq(after.size(), STARTING_STREET_PIECES, "Pieces in %Streets one frame after the Run of Telecom.remove_tower(6, 0)")
	for piece in before:
		if not after.has(piece):
			problem("A street piece of the starting city (%s) is gone or replaced after the tower came and went." % piece.name)


# --- D1: the tower's model ---------------------------------------------------------------------------

## D1, Assets needed: the model is within its 13 x 13 m lot, stands on the ground and has its origin at the lot centre,
## like every building model (spec 027 AC-16). Its look is the user's to judge.
func D1_E_the_tower_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	if not ResourceLoader.exists(TOWER):
		problem("%s does not exist." % TOWER)
		return
	var scene := load(TOWER) as PackedScene
	if scene == null:
		problem("%s is not a scene." % TOWER)
		return
	var bounds := _scene_mesh_bounds(scene)
	if bounds.size == Vector3.ZERO:
		problem("%s has no mesh." % TOWER)
		return
	expect(bounds.size.x <= LOT, "%s is %.2f m wide on X; at most 13." % [TOWER, bounds.size.x])
	expect(bounds.size.z <= LOT, "%s is %.2f m wide on Z; at most 13." % [TOWER, bounds.size.z])
	expect(absf(bounds.position.y) <= 0.05, "%s has its bottom at y = %.3f; expected 0 within 0.05." % [TOWER, bounds.position.y])
	expect(bounds.size.y >= 15.0 and bounds.size.y <= 25.0, "%s is %.2f m tall; the mast is about 20 m." % [TOWER, bounds.size.y])
	var centre := bounds.get_center()
	expect(absf(centre.x) <= 0.5 and absf(centre.z) <= 0.5,
			"%s: its meshes are centred on (%.2f, %.2f) in X and Z; the origin is at the lot centre, within 0.5 m." % [TOWER, centre.x, centre.z])


func D1_no_CollisionObject3D_under_Buildings_once_the_tower_stands() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.build_tower(6, 0)", "D1"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(Vector2i(6, 0)), TOWER, "Setup: 4.25 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


# --- D2, D3: circles and markers -----------------------------------------------------------------------

## D2: "a soft sky-blue disc (#7CC4E8 at 18 % opacity) with a thin edge (about 0.4 m wide, the same colour at 60 %)". Read
## from the materials of the meshes under the circle (material override, surface override or the mesh's own).
func D2_the_circle_is_a_sky_blue_disc_at_18_percent_with_an_edge_at_60_percent() -> void:
	var stage := open_city_stage()
	if _overlay(stage) == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.build_tower(6, 0)", "D2"):
		return
	var parts := _overlay_parts(stage)
	if parts.is_empty() or (parts.circles as Array).size() != 1:
		problem("Setup: expected one circle under %%TelecomOverlay, found %d." % (0 if parts.is_empty() else (parts.circles as Array).size()))
		return
	var circle: Node = parts.circles[0]
	var colours: Array[Color] = []
	for mesh_instance in _meshes_of(circle):
		for material in _materials_of(mesh_instance):
			if not material is BaseMaterial3D:
				problem("A material of the circle (on %s) is a %s; its colour cannot be read as D2 states it." % [mesh_instance.name, material.get_class()])
				continue
			var base := material as BaseMaterial3D
			expect(base.transparency != BaseMaterial3D.TRANSPARENCY_DISABLED,
					"A material of the circle (on %s) is not transparent; D2's disc and edge are see-through." % mesh_instance.name)
			colours.append(base.albedo_color)
	var wanted := Color(CIRCLE_COLOUR)
	var disc := false
	var edge := false
	for colour in colours:
		var same_rgb := absf(colour.r - wanted.r) <= 0.01 and absf(colour.g - wanted.g) <= 0.01 and absf(colour.b - wanted.b) <= 0.01
		if same_rgb and absf(colour.a - DISC_ALPHA) <= ALPHA_TOLERANCE:
			disc = true
		if same_rgb and absf(colour.a - EDGE_ALPHA) <= ALPHA_TOLERANCE:
			edge = true
	expect(disc, "No material of the circle is %s at 18 %% opacity (the disc); its colours are %s." % [CIRCLE_COLOUR, colours])
	expect(edge, "No material of the circle is %s at 60 %% opacity (the edge); its colours are %s." % [CIRCLE_COLOUR, colours])


func D3_with_the_starting_city_and_no_tower_the_overlay_is_empty() -> void:
	var stage := open_city_stage()
	var overlay := _overlay(stage)
	if overlay == null:
		return
	_frame(stage)
	expect_eq(_live(overlay).size(), 0, "Children of %TelecomOverlay with the starting city (no tower) after a frame")


## The model note of D-160: "a round badge 2.4 m across ... origin at the badge centre, facing -Y" (Godot +Z): its meshes
## are about 2.4 m on X and Y, thin on Z, centred on the origin.
func D3_the_marker_model_is_a_badge_2_4_m_across_with_its_origin_at_its_centre() -> void:
	if not ResourceLoader.exists(MARKER):
		problem("%s does not exist." % MARKER)
		return
	var scene := load(MARKER) as PackedScene
	if scene == null:
		problem("%s is not a scene." % MARKER)
		return
	var bounds := _scene_mesh_bounds(scene)
	if bounds.size == Vector3.ZERO:
		problem("%s has no mesh." % MARKER)
		return
	expect(absf(bounds.size.x - MARKER_ACROSS) <= 0.1 and absf(bounds.size.y - MARKER_ACROSS) <= 0.1,
			"%s is %.2f x %.2f m on X and Y; the badge is 2.4 m across." % [MARKER, bounds.size.x, bounds.size.y])
	expect(bounds.size.z <= 1.0, "%s is %.2f m deep on Z; the badge is flat." % [MARKER, bounds.size.z])
	var centre := bounds.get_center()
	expect(centre.length() <= 0.1, "%s: its meshes are centred on %s; the origin is at the badge centre, within 0.1 m." % [MARKER, _v(centre)])


## D4: "Circles and markers follow the current grid and towers, not the month's figures ... every frame". The host adds 5
## houses (on (1, 2), (-2, -2), (2, -2), (-2, 2), (2, 2)); the tower on (6, 0) reaches (2, -2) and (2, 2).
func D4_houses_added_by_the_host_get_their_markers_within_one_frame() -> void:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	if _overlay(stage) == null or city == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.build_tower(6, 0)", "D4"):
		return
	city.set("HousingBuildingCount", 25)
	_frame(stage)
	var parts := _overlay_parts(stage)
	if parts.is_empty():
		return
	var without_signal: Array[Vector2i] = []
	for cell in STARTING_HOUSES:
		if not REACHED_FROM_6_0.has(cell):
			without_signal.append(cell)
	without_signal.append_array([Vector2i(1, 2), Vector2i(-2, -2), Vector2i(-2, 2)])
	_expect_markers(parts, without_signal, "After the host set HousingBuildingCount to 25 and a frame")


## End of D4: "a house still shown as a site gets a marker like any other placed house". The 21st house stands on (1, 2),
## which the tower on (6, 0) does not reach.
func D4_a_house_still_shown_as_a_site_gets_a_marker() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if _overlay(stage) == null or buildings == null:
		return
	if not _run_quiet(stage, "import Telecom\nimport Housing\nTelecom.build_tower(6, 0)\nHousing.expand()", "D4 site"):
		return
	if not _expect_kind_at(buildings, _cell(Vector2i(1, 2)), SITE, "Setup: right after the Run, the new house's site"):
		return
	var parts := _overlay_parts(stage)
	if parts.is_empty():
		return
	var found := false
	for marker: Node3D in parts.markers:
		if marker.global_position.distance_to(_cell(Vector2i(1, 2)) + Vector3(0, MARKER_HEIGHT, 0)) <= DISTANCE:
			found = true
	expect(found, "Right after the Run, no marker floats 12 m above the new house's site on (1, 2) (%s)." % _v(_cell(Vector2i(1, 2)) + Vector3(0, MARKER_HEIGHT, 0)))


func D5_TelecomOverlay_holds_no_collision() -> void:
	var stage := open_city_stage()
	var overlay := _overlay(stage)
	if overlay == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.build_tower(6, 0)", "D5"):
		return
	if _live(overlay).is_empty():
		problem("Setup: %TelecomOverlay is empty right after the Run of Telecom.build_tower(6, 0).")
		return
	for node in overlay.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%TelecomOverlay is a %s: circles and markers have no collision." % [overlay.get_path_to(node), node.get_class()])


## D6 / spec 064: "removal during the site": a tower removed while its site still stands leaves its cell empty.
func D6_a_tower_removed_while_its_site_stands_leaves_nothing_on_its_cell() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.build_tower(6, 0)", "D6"):
		return
	if not _expect_kind_at(buildings, _cell(Vector2i(6, 0)), SITE, "Setup: right after the Run"):
		return
	if not _run_quiet(stage, "import Telecom\nTelecom.remove_tower(6, 0)", "D6 remove"):
		return
	_frame(stage)
	var left := _node_at(buildings, _cell(Vector2i(6, 0)))
	expect(left == null, "One frame after the tower was removed during its site, %s still stands at (120, 0, 0)." % ("nothing" if left == null else left.scene_file_path.get_file()))
	_pass(stage, SITE_SECONDS + FRAME)
	expect(_node_at(buildings, _cell(Vector2i(6, 0))) == null, "4.25 s later, something stands at (120, 0, 0) again.")


# --- B5 ----------------------------------------------------------------------------------------------

func B5_City_has_no_inspector_property_for_towers() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		for property: Dictionary in _exported(city):
			var lower: String = (property["name"] as String).to_lower()
			if lower.contains("telecom") or lower.contains("tower") or lower.contains("coverage"):
				problem("%%City (%s) exports the inspector property %s." % [holder.scene_file_path, property["name"]])


func B5_a_new_City_stage_starts_with_no_tower() -> void:
	var stage := open_city_stage()
	var editor := _stage_editor(stage)
	if editor == null:
		return
	expect_eq(run_once(editor, "import Telecom\nprint(Telecom.tower_count, Telecom.coverage)"), ["0 0"] as Array[String],
			"What a Run of print(Telecom.tower_count, Telecom.coverage) printed on a new City stage")


# --- Helpers ---------------------------------------------------------------------------------------

## The centre of cell (X, Z), on the ground.
func _cell(cell: Vector2i) -> Vector3:
	return Vector3(20.0 * cell.x, 0.0, 20.0 * cell.y)


func _stage_editor(stage: Node) -> Node:
	var window := _stage_node(stage, "CodeEditorWindow")
	if window == null:
		return null
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
	return editor


## Runs a program on the stage's editor. False, with the problem reported, when it could not run or printed anything.
func _run_quiet(stage: Node, program: String, what: String) -> bool:
	var editor := _stage_editor(stage)
	if editor == null:
		return false
	var printed := run_once(editor, program)
	if not printed.is_empty():
		problem("The Run of %s's main.ai printed %s; it prints nothing when it succeeds." % [what, printed])
		return false
	return true


func _overlay(stage: Node) -> Node3D:
	var node := _stage_node(stage, "TelecomOverlay")
	if node != null and not node is Node3D:
		problem("%%TelecomOverlay is a %s, not a Node3D." % node.get_class())
		return null
	return node as Node3D


## The live direct children of %TelecomOverlay: {"circles": [...], "markers": [...]}; empty when there is no overlay.
func _overlay_parts(stage: Node) -> Dictionary:
	var overlay := _overlay(stage)
	if overlay == null:
		return {}
	var circles: Array[Node] = []
	var markers: Array[Node] = []
	for child in _live(overlay):
		if child.scene_file_path == MARKER:
			markers.append(child)
		else:
			circles.append(child)
	return {"circles": circles, "markers": markers}


## Exactly one circle per tower cell, each centred on its cell's centre with radius 100, just above the ground.
func _expect_circles(parts: Dictionary, towers: Array[Vector2i], when: String) -> void:
	var circles: Array = parts.circles
	expect_eq(circles.size(), towers.size(), "Circles (children of %%TelecomOverlay that are not markers) %s" % when.to_lower())
	for tower in towers:
		var wanted := _cell(tower)
		var hit: Node = null
		for circle: Node in circles:
			var box := _mesh_box(circle)
			if box.size != Vector3.ZERO and Vector2(box.get_center().x, box.get_center().z).distance_to(Vector2(wanted.x, wanted.z)) <= DISTANCE:
				hit = circle
		if hit == null:
			var centres: Array[String] = []
			for circle: Node in circles:
				centres.append(_v(_mesh_box(circle).get_center()))
			problem("%s, no circle is centred on %s; the circles' centres are %s." % [when, _v(wanted), centres])
			continue
		var box := _mesh_box(hit)
		expect(absf(box.size.x / 2.0 - RADIUS) <= RADIUS_TOLERANCE and absf(box.size.z / 2.0 - RADIUS) <= RADIUS_TOLERANCE,
				"%s, the circle on %s is %.2f x %.2f m across; its radius is 100 m (tower_radius x 20)." % [when, _v(wanted), box.size.x, box.size.z])
		expect(box.position.y >= CIRCLE_LOWEST and box.end.y <= CIRCLE_HIGHEST,
				"%s, the circle on %s lies from y = %.3f to %.3f; it lies just above the ground (about 0.05 m)." % [when, _v(wanted), box.position.y, box.end.y])


## Exactly one marker above each of these house cells, 12 m above it, and no other.
func _expect_markers(parts: Dictionary, houses: Array[Vector2i], when: String) -> void:
	var markers: Array = parts.markers
	expect_eq(markers.size(), houses.size(), "Markers under %%TelecomOverlay %s" % when.to_lower())
	var unmatched: Array[String] = []
	for house in houses:
		var at := _cell(house) + Vector3(0, MARKER_HEIGHT, 0)
		var found := false
		for marker: Node3D in markers:
			if marker.global_position.distance_to(at) <= DISTANCE:
				found = true
		if not found:
			unmatched.append(_v(at))
	expect(unmatched.is_empty(), "%s, no marker floats at %s." % [when, ", ".join(PackedStringArray(unmatched))])
	for marker: Node3D in markers:
		var cell := Vector2i(roundi(marker.global_position.x / 20.0), roundi(marker.global_position.z / 20.0))
		expect(houses.has(cell), "%s, a marker floats at %s, above cell (%d, %d), which is not a house without signal." % [when, _v(marker.global_position), cell.x, cell.y])


## The world-space box of every mesh under a node (the node itself included); zero when it has none.
func _mesh_box(node: Node) -> AABB:
	var box := AABB()
	var first := true
	for mesh_instance in _meshes_of(node):
		var part := mesh_instance.global_transform * mesh_instance.get_aabb()
		box = part if first else box.merge(part)
		first = false
	return box


func _meshes_of(node: Node) -> Array[MeshInstance3D]:
	var found: Array[MeshInstance3D] = []
	if node is MeshInstance3D and (node as MeshInstance3D).mesh != null:
		found.append(node)
	for child in node.find_children("*", "MeshInstance3D", true, false):
		if not child.is_queued_for_deletion() and (child as MeshInstance3D).mesh != null:
			found.append(child)
	return found


## The materials a mesh instance draws with: its material override, else each surface's override or the mesh's own.
func _materials_of(mesh_instance: MeshInstance3D) -> Array[Material]:
	var found: Array[Material] = []
	if mesh_instance.material_override != null:
		found.append(mesh_instance.material_override)
		return found
	for surface in mesh_instance.mesh.get_surface_count():
		var material := mesh_instance.get_surface_override_material(surface)
		if material == null:
			material = mesh_instance.mesh.surface_get_material(surface)
		if material != null:
			found.append(material)
	return found


## A street piece's centre on the ground, from the box of its meshes (spec 053's reading).
func _piece_centre(piece: Node) -> Vector2:
	var box := _mesh_box(piece)
	return Vector2(box.get_center().x, box.get_center().z)
