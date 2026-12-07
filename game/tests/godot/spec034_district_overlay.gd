extends "res://tests/godot/spec027_city_stage_and_camera.gd"
## Spec 034 - Districts on the ground: each district shows as a soft tint over its cells with its name. The City-stage
## criteria AC-4 to AC-11; the Scripting criteria AC-1 to AC-3 are in
## game/tests/ProjectH.Scripting.Tests/World/DistrictLayoutTests.cs.
##
## This script extends spec 027's checks for their stage and input helpers (_open, _close, _unique, _editor,
## _code_input, _camera, _frame, _settle, _click, _ground_under, _release_everything) and, like spec033_administration.gd,
## runs only its own checks (`_run_all` below).
##
## As the spec says, and how these checks read it:
## - "the City stage with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses;
## - "Run of X" is run_once (checks.gd) of a main.ai holding `import Administration` and X: the program in %CodeInput,
##   %RunButton pressed and the clock advanced until the run ends. "Within one frame" is one more frame after that:
##   _process(1/60) on the stage root (C1: the overlay updates after every clock tick and every frame);
## - "right after launch" is right after the copy's _Ready, and again after its first frame;
## - "a tint" and "a border strip" are MeshInstance3D nodes under %DistrictOverlay; which is which, and which district
##   they belong to, is read from their world box (global_transform * get_aabb()): a tint's box covers its district's
##   whole area (A1); a strip's box lies inside the area and is 0.6 m across (B2). "N x M m, centred at (x, y, z)" is
##   that box's size in X and Z and its centre in X and Z, with "y" its top (box.end.y), as AC-9 says "the tint's top";
## - a tint's or strip's colour and opacity are the albedo_color of its material (material_override, else the active
##   material of surface 0), a BaseMaterial3D whose transparency is on; RGB within COLOUR_TOLERANCE, opacity separately;
## - "a label" is a Label3D under %DistrictOverlay; "text size" is font_size x pixel_size (B4); "facing the camera" is
##   billboard = BILLBOARD_ENABLED; "drawn over buildings" is no_depth_test = true;
## - "the same nodes" compares instance ids; positions within DIST (0.05 m), heights within HEIGHT_TOL (0.2 mm, so 0.01
##   and 0.011 can be told apart), text size within 0.01 m;
## - "a relaunch" (AC-10) is freeing the copy and opening a new one with the same save folder, as the game starts again
##   with the player's saved code (districts are not saved, C3);
## - "every horizontal face above the ground" of a street mesh (AC-9) is every triangle whose normal is within 60 degrees
##   of vertical and whose lowest corner is above 0.005 m (the models' bottoms are at y = 0, spec 062 AC-5).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec034_district_overlay.gd

const DIST := 0.05
const HEIGHT_TOL := 0.0002
const SIZE_TOL := 0.01

const TINT_HEIGHT := 0.01
const BORDER_HEIGHT := 0.011
const LABEL_HEIGHT := 12.0
const TINT_OPACITY := 0.2
const BORDER_OPACITY := 0.7
const BORDER_WIDTH := 0.6
const TEXT_SIZE := 5.0

const HOUSING_COLOUR := "#F2C14E"
const INDUSTRY_COLOUR := "#A47CC9"
const MIXED_COLOUR := "#E68FAC"
const OUTLINE_COLOUR := "#1D1D1F"
const INTER_SEMIBOLD := "res://assets/fonts/inter/Inter-SemiBold.ttf"

## A1: Centro (-2, -2, 2, 2) covers -50 to 50; Fabricas (10, 0, 11, 0) covers X 190 to 230, Z -10 to 10.
const CENTRO_AREA := Rect2(-50, -50, 100, 100)
const FABRICAS_AREA := Rect2(190, -10, 40, 20)

const CENTRO := "import Administration\nAdministration.create_district(\"Centro\", -2, -2, 2, 2, ZoneType.HOUSING)"
const FABRICAS := "import Administration\nAdministration.create_district(\"Fabricas\", 10, 0, 11, 0, ZoneType.INDUSTRY)"
const CENTRO_MIXED := "import Administration\nAdministration.set_zones(\"Centro\", ZoneType.HOUSING, ZoneType.COMMERCIAL)"
const OVER := "import Administration\nprint(Administration.create_district(\"Over\", 2, 2, 4, 4, ZoneType.INDUSTRY))"
## C2: a corner beyond -20 to 20 is an error (spec 033 A3).
const OUT_OF_GRID := "import Administration\nAdministration.create_district(\"Far\", 0, 30, 1, 31, ZoneType.HOUSING)"
const NORTE_NAME := "Fábricas Norte"
const NORTE := "import Administration\nAdministration.create_district(\"Fábricas Norte\", 5, 5, 6, 6, ZoneType.INDUSTRY)"
## AC-9's click: a district over the whole grid, so the point of the city under CITY_POINT is surely tinted.
const ALL := "import Administration\nAdministration.create_district(\"All\", -20, -20, 20, 20, ZoneType.HOUSING)"
const ALL_AREA := Rect2(-410, -410, 820, 820)

const OVERLAY_CHECKS: Array[String] = [
	"AC4_right_after_launch_DistrictOverlay_exists_and_is_empty",
	"AC4_after_the_first_frame_DistrictOverlay_is_still_empty",
	"AC5_within_one_frame_DistrictOverlay_holds_exactly_one_tint_four_border_strips_and_one_label",
	"AC5_the_tint_is_100_by_100_m_centred_at_0_0_01_0_colour_F2C14E_at_opacity_0_2",
	"AC5_the_border_strips_are_0_6_m_wide_inside_the_area_top_at_0_011_colour_F2C14E_at_opacity_0_7",
	"AC5_the_strips_along_X_are_100_m_long_on_the_minus_Z_and_plus_Z_edges_and_those_along_Z_98_8_m_between_them",
	"AC5_the_label_reads_Centro_at_0_12_0_with_text_size_5_m",
	"AC5_the_label_faces_the_camera_and_is_drawn_over_buildings",
	"AC5_B4_the_label_is_Inter_SemiBold_white_with_a_1D1D1F_outline",
	"AC5_the_20_houses_and_the_streets_are_the_same_nodes_as_before_the_Run",
	"AC6_a_second_tint_40_by_20_m_centred_at_210_0_01_0_colour_A47CC9_at_opacity_0_2",
	"AC6_B2_Fabricas_has_four_strips_the_two_along_X_40_m_long_and_the_two_along_Z_18_8_m",
	"AC6_a_label_Fabricas_at_210_12_0",
	"AC6_after_set_zones_Centro_tint_and_border_are_E68FAC_within_one_frame",
	"AC6_after_set_zones_Centro_tint_border_and_label_are_the_same_nodes_as_before",
	"AC6_C1_after_set_zones_Fabricas_keeps_its_colour_and_its_nodes",
	"AC7_a_create_district_that_returns_false_adds_nothing_to_DistrictOverlay",
	"AC7_C2_a_create_district_that_is_an_error_adds_nothing_to_DistrictOverlay",
	"AC8_a_district_named_Fabricas_Norte_with_its_accent_shows_a_label_reading_exactly_that",
	"AC9_the_tint_top_is_at_0_01_and_the_border_top_at_0_011",
	"AC9_every_horizontal_face_above_the_ground_of_every_mesh_under_Streets_lies_higher_than_0_011",
	"AC9_a_left_click_on_a_tinted_cell_takes_the_focus_from_the_editor",
	"AC9_a_left_click_on_a_tinted_cell_creates_or_changes_nothing",
	"AC9_D1_nothing_under_DistrictOverlay_collides_or_takes_the_mouse",
	"AC10_after_a_relaunch_DistrictOverlay_is_empty_again",
	"AC11_Sandbox_has_no_DistrictOverlay_node",
]


func _run_all() -> void:
	await process_frame
	for check in OVERLAY_CHECKS:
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


# --- AC-4: right after launch ----------------------------------------------------------------------

func AC4_right_after_launch_DistrictOverlay_exists_and_is_empty() -> void:
	var overlay := _overlay(_open())
	if overlay == null:
		return
	expect(_alive_descendants(overlay).is_empty(), "Right after launch %%DistrictOverlay holds %s; it is empty." % [_describe(overlay)])


func AC4_after_the_first_frame_DistrictOverlay_is_still_empty() -> void:
	var stage := _open()
	var overlay := _overlay(stage)
	if overlay == null:
		return
	_frame(stage, ONE_FRAME)
	expect(_alive_descendants(overlay).is_empty(), "After the first frame %%DistrictOverlay holds %s; it is empty (no district yet)." % [_describe(overlay)])


# --- AC-5: Centro ----------------------------------------------------------------------------------

func AC5_within_one_frame_DistrictOverlay_holds_exactly_one_tint_four_border_strips_and_one_label() -> void:
	var stage := _with_centro()
	var overlay := _overlay(stage)
	if overlay == null:
		return
	var meshes := _meshes_in(overlay)
	var tints := meshes.filter(func(m: MeshInstance3D) -> bool: return _is_tint_of(m, CENTRO_AREA))
	var strips := _strips_of(overlay, CENTRO_AREA)
	expect_eq(tints.size(), 1, "Tints covering Centro's area (-50, -50) to (50, 50) under %DistrictOverlay")
	expect_eq(strips.size(), 4, "Border strips (0.6 m across, inside Centro's area) under %DistrictOverlay")
	expect_eq(meshes.size(), 5, "MeshInstance3D nodes under %%DistrictOverlay (one tint and four strips, nothing else; found %s)" % [_describe(overlay)])
	expect_eq(_labels_in(overlay).size(), 1, "Label3D nodes under %DistrictOverlay")


func AC5_the_tint_is_100_by_100_m_centred_at_0_0_01_0_colour_F2C14E_at_opacity_0_2() -> void:
	var overlay := _overlay(_with_centro())
	if overlay == null:
		return
	var tint := _tint_of(overlay, CENTRO_AREA, "Centro")
	if tint == null:
		return
	_expect_tint(tint, CENTRO_AREA, HOUSING_COLOUR, "Centro's tint")


func AC5_the_border_strips_are_0_6_m_wide_inside_the_area_top_at_0_011_colour_F2C14E_at_opacity_0_7() -> void:
	var overlay := _overlay(_with_centro())
	if overlay == null:
		return
	var strips := _strips_of(overlay, CENTRO_AREA)
	if strips.size() != 4:
		problem("Centro has %d border strips (0.6 m across, inside its area); expected 4. %%DistrictOverlay holds %s." % [strips.size(), _describe(overlay)])
		return
	for strip: MeshInstance3D in strips:
		var box := _box_of(strip)
		_expect_near(minf(box.size.x, box.size.z), BORDER_WIDTH, SIZE_TOL, "Width of the strip at %s" % _v(box.get_center()))
		_expect_near(box.end.y, BORDER_HEIGHT, HEIGHT_TOL, "Top of the strip at %s" % _v(box.get_center()))
		_expect_material(strip, HOUSING_COLOUR, BORDER_OPACITY, "The strip at %s" % _v(box.get_center()))


func AC5_the_strips_along_X_are_100_m_long_on_the_minus_Z_and_plus_Z_edges_and_those_along_Z_98_8_m_between_them() -> void:
	var overlay := _overlay(_with_centro())
	if overlay == null:
		return
	_expect_border_layout(overlay, CENTRO_AREA, "Centro")


func AC5_the_label_reads_Centro_at_0_12_0_with_text_size_5_m() -> void:
	var overlay := _overlay(_with_centro())
	if overlay == null:
		return
	var label := _label_reading(overlay, "Centro")
	if label == null:
		return
	_expect_at3(label.global_position, Vector3(0, LABEL_HEIGHT, 0), "The label Centro")
	_expect_near(label.font_size * label.pixel_size, TEXT_SIZE, SIZE_TOL, "The label Centro's text size (font_size %d x pixel_size %s)" % [label.font_size, label.pixel_size])


func AC5_the_label_faces_the_camera_and_is_drawn_over_buildings() -> void:
	var overlay := _overlay(_with_centro())
	if overlay == null:
		return
	var label := _label_reading(overlay, "Centro")
	if label == null:
		return
	expect_eq(label.billboard, BaseMaterial3D.BILLBOARD_ENABLED, "The label Centro's billboard (BILLBOARD_ENABLED = always facing the camera)")
	expect(label.no_depth_test, "The label Centro has no_depth_test off: buildings in front of it would hide it.")


## B4: "Inter SemiBold, white with a dark outline (#1D1D1F)".
func AC5_B4_the_label_is_Inter_SemiBold_white_with_a_1D1D1F_outline() -> void:
	var overlay := _overlay(_with_centro())
	if overlay == null:
		return
	var label := _label_reading(overlay, "Centro")
	if label == null:
		return
	var font := label.font
	var path := ""
	if font is FontVariation and (font as FontVariation).base_font != null:
		path = (font as FontVariation).base_font.resource_path
	elif font != null:
		path = font.resource_path
	expect_eq(path, INTER_SEMIBOLD, "The font of the label Centro (or the base font of its FontVariation)")
	expect_colour(label.modulate, "#FFFFFF", "The label Centro's text colour (modulate)")
	expect(label.outline_size > 0, "The label Centro has outline_size %d: no outline." % label.outline_size)
	expect_colour(label.outline_modulate, OUTLINE_COLOUR, "The label Centro's outline colour (outline_modulate)")


func AC5_the_20_houses_and_the_streets_are_the_same_nodes_as_before_the_Run() -> void:
	var stage := _open()
	var buildings := _unique(stage, "Buildings")
	var streets := _unique(stage, "Streets")
	if buildings == null or streets == null:
		return
	_frame(stage, ONE_FRAME)
	var houses_before := _child_ids(buildings)
	var streets_before := _child_ids(streets)
	expect_eq(houses_before.size(), 20, "Setup: children of %Buildings before the Run")
	if not _run_then_frame(stage, CENTRO, [] as Array[String], "AC-5's create_district"):
		return
	expect_eq(_child_ids(buildings), houses_before, "Instance ids of the children of %Buildings after the Run (the same 20 houses)")
	expect_eq(_child_ids(streets), streets_before, "Instance ids of the children of %Streets after the Run")


# --- AC-6: Fabricas, then set_zones ----------------------------------------------------------------

func AC6_a_second_tint_40_by_20_m_centred_at_210_0_01_0_colour_A47CC9_at_opacity_0_2() -> void:
	var stage := _with_centro()
	if not _run_then_frame(stage, FABRICAS, [] as Array[String], "AC-6's create_district(\"Fabricas\", ...)"):
		return
	var overlay := _overlay(stage)
	if overlay == null:
		return
	var tint := _tint_of(overlay, FABRICAS_AREA, "Fabricas")
	if tint == null:
		return
	_expect_tint(tint, FABRICAS_AREA, INDUSTRY_COLOUR, "Fabricas' tint")
	expect(_tint_of(overlay, CENTRO_AREA, "Centro") != null, "After Fabricas is created, Centro's tint is gone.")


func AC6_B2_Fabricas_has_four_strips_the_two_along_X_40_m_long_and_the_two_along_Z_18_8_m() -> void:
	var stage := _with_centro()
	if not _run_then_frame(stage, FABRICAS, [] as Array[String], "AC-6's create_district(\"Fabricas\", ...)"):
		return
	var overlay := _overlay(stage)
	if overlay == null:
		return
	_expect_border_layout(overlay, FABRICAS_AREA, "Fabricas")
	for strip: MeshInstance3D in _strips_of(overlay, FABRICAS_AREA):
		_expect_material(strip, INDUSTRY_COLOUR, BORDER_OPACITY, "Fabricas' strip at %s" % _v(_box_of(strip).get_center()))


func AC6_a_label_Fabricas_at_210_12_0() -> void:
	var stage := _with_centro()
	if not _run_then_frame(stage, FABRICAS, [] as Array[String], "AC-6's create_district(\"Fabricas\", ...)"):
		return
	var overlay := _overlay(stage)
	if overlay == null:
		return
	var label := _label_reading(overlay, "Fabricas")
	if label != null:
		_expect_at3(label.global_position, Vector3(210, LABEL_HEIGHT, 0), "The label Fabricas")
	expect_eq(_labels_in(overlay).size(), 2, "Label3D nodes under %DistrictOverlay with Centro and Fabricas")


func AC6_after_set_zones_Centro_tint_and_border_are_E68FAC_within_one_frame() -> void:
	var stage := _with_centro_and_fabricas()
	if not _run_then_frame(stage, CENTRO_MIXED, [] as Array[String], "AC-6's set_zones(\"Centro\", ...)"):
		return
	var overlay := _overlay(stage)
	if overlay == null:
		return
	var tint := _tint_of(overlay, CENTRO_AREA, "Centro")
	if tint != null:
		_expect_material(tint, MIXED_COLOUR, TINT_OPACITY, "Centro's tint after set_zones to Housing and Commercial")
	var strips := _strips_of(overlay, CENTRO_AREA)
	expect_eq(strips.size(), 4, "Centro's border strips after set_zones")
	for strip: MeshInstance3D in strips:
		_expect_material(strip, MIXED_COLOUR, BORDER_OPACITY, "Centro's strip at %s after set_zones" % _v(_box_of(strip).get_center()))


func AC6_after_set_zones_Centro_tint_border_and_label_are_the_same_nodes_as_before() -> void:
	var stage := _with_centro_and_fabricas()
	var overlay := _overlay(stage)
	if overlay == null:
		return
	var before := _district_nodes(overlay, CENTRO_AREA, "Centro")
	if before.size() != 6:
		problem("Setup: before set_zones Centro has %d nodes (tint, four strips, label); expected 6. %%DistrictOverlay holds %s." % [before.size(), _describe(overlay)])
		return
	if not _run_then_frame(stage, CENTRO_MIXED, [] as Array[String], "AC-6's set_zones(\"Centro\", ...)"):
		return
	var after := _district_nodes(overlay, CENTRO_AREA, "Centro")
	expect_eq(_ids_of(after), _ids_of(before), "Instance ids of Centro's tint, strips and label after set_zones (the same nodes)")


## C1: "A district that stays keeps its nodes"; set_zones on Centro does not touch Fabricas.
func AC6_C1_after_set_zones_Fabricas_keeps_its_colour_and_its_nodes() -> void:
	var stage := _with_centro_and_fabricas()
	var overlay := _overlay(stage)
	if overlay == null:
		return
	var before := _district_nodes(overlay, FABRICAS_AREA, "Fabricas")
	if before.size() != 6:
		problem("Setup: Fabricas has %d nodes (tint, four strips, label); expected 6. %%DistrictOverlay holds %s." % [before.size(), _describe(overlay)])
		return
	if not _run_then_frame(stage, CENTRO_MIXED, [] as Array[String], "AC-6's set_zones(\"Centro\", ...)"):
		return
	expect_eq(_ids_of(_district_nodes(overlay, FABRICAS_AREA, "Fabricas")), _ids_of(before), "Instance ids of Fabricas' nodes after set_zones on Centro")
	var tint := _tint_of(overlay, FABRICAS_AREA, "Fabricas")
	if tint != null:
		_expect_material(tint, INDUSTRY_COLOUR, TINT_OPACITY, "Fabricas' tint after set_zones on Centro")


# --- AC-7: calls that draw nothing ------------------------------------------------------------------

func AC7_a_create_district_that_returns_false_adds_nothing_to_DistrictOverlay() -> void:
	var stage := _with_centro()
	var overlay := _overlay(stage)
	if overlay == null:
		return
	var before := _ids_of(_alive_descendants(overlay))
	if before.is_empty():
		problem("Setup: after Centro's Run %DistrictOverlay is empty, so nothing could be seen to stay the same.")
		return
	if not _run_then_frame(stage, OVER, ["false"] as Array[String], "AC-7's create_district(\"Over\", 2, 2, 4, 4, ...)"):
		return
	expect_eq(_ids_of(_alive_descendants(overlay)), before, "Instance ids of every node under %DistrictOverlay after the call that returned false")


## C2: "A call that returns false or is an error draws nothing new."
func AC7_C2_a_create_district_that_is_an_error_adds_nothing_to_DistrictOverlay() -> void:
	var stage := _with_centro()
	var overlay := _overlay(stage)
	if overlay == null:
		return
	var before := _ids_of(_alive_descendants(overlay))
	if before.is_empty():
		problem("Setup: after Centro's Run %DistrictOverlay is empty, so nothing could be seen to stay the same.")
		return
	var printed := run_once(_editor(stage), OUT_OF_GRID)
	_frame(stage, ONE_FRAME)
	var error := RegEx.create_from_string(ERROR_LINE)
	if printed.is_empty() or error.search(printed[-1]) == null:
		problem("Setup: the Run of create_district(\"Far\", 0, 30, 1, 31, ...) did not end with an error line; it printed %s." % [printed])
	expect_eq(_ids_of(_alive_descendants(overlay)), before, "Instance ids of every node under %DistrictOverlay after the call that is an error")


# --- AC-8: the name exactly as given ---------------------------------------------------------------

func AC8_a_district_named_Fabricas_Norte_with_its_accent_shows_a_label_reading_exactly_that() -> void:
	var stage := _open()
	if not _run_then_frame(stage, NORTE, [] as Array[String], "AC-8's create_district(\"%s\", ...)" % NORTE_NAME):
		return
	var overlay := _overlay(stage)
	if overlay == null:
		return
	var labels := _labels_in(overlay)
	var texts: Array[String] = []
	for label in labels:
		texts.append(label.text)
	expect_eq(texts, [NORTE_NAME] as Array[String], "The texts of the labels under %DistrictOverlay")


# --- AC-9: below the streets, and the click --------------------------------------------------------

func AC9_the_tint_top_is_at_0_01_and_the_border_top_at_0_011() -> void:
	var overlay := _overlay(_with_centro())
	if overlay == null:
		return
	var tint := _tint_of(overlay, CENTRO_AREA, "Centro")
	if tint != null:
		_expect_near(_box_of(tint).end.y, TINT_HEIGHT, HEIGHT_TOL, "Top of Centro's tint")
	var strips := _strips_of(overlay, CENTRO_AREA)
	expect_eq(strips.size(), 4, "Centro's border strips")
	for strip: MeshInstance3D in strips:
		_expect_near(_box_of(strip).end.y, BORDER_HEIGHT, HEIGHT_TOL, "Top of Centro's strip at %s" % _v(_box_of(strip).get_center()))


func AC9_every_horizontal_face_above_the_ground_of_every_mesh_under_Streets_lies_higher_than_0_011() -> void:
	var stage := _open()
	var streets := _unique(stage, "Streets")
	if streets == null:
		return
	_frame(stage, ONE_FRAME)
	var faces := 0
	var lowest := INF
	for triangle in _street_triangles(streets):
		var normal := (triangle[1] - triangle[0]).cross(triangle[2] - triangle[0])
		if normal.length() <= 0.0 or absf(normal.normalized().y) < 0.5:
			continue
		var low := minf(triangle[0].y, minf(triangle[1].y, triangle[2].y))
		if low <= 0.005:
			continue
		faces += 1
		lowest = minf(lowest, low)
	expect(faces > 0, "Setup: no horizontal face above the ground was found under %Streets.")
	expect(lowest > BORDER_HEIGHT, "The lowest horizontal face above the ground under %%Streets is at y = %.4f, not higher than the border's 0.011." % lowest)


func AC9_a_left_click_on_a_tinted_cell_takes_the_focus_from_the_editor() -> void:
	var stage := _with_whole_grid_district()
	if stage == null:
		return
	var window := _unique(stage, "CodeEditorWindow") as Control
	var code := _code_input(stage)
	if window == null or code == null:
		return
	code.grab_focus()
	if not code.has_focus():
		problem("Setup: %CodeInput cannot take keyboard focus.")
		return
	_settle(stage)
	_click(CITY_POINT, MOUSE_BUTTON_LEFT)
	expect(root.gui_get_focus_owner() == null, "After a left click on a tinted cell at %s, %s still has the focus." % [CITY_POINT, root.gui_get_focus_owner()])
	expect(window.visible, "After a left click on a tinted cell, %CodeEditorWindow is hidden.")


func AC9_a_left_click_on_a_tinted_cell_creates_or_changes_nothing() -> void:
	var stage := _with_whole_grid_district()
	if stage == null:
		return
	var buildings := _unique(stage, "Buildings")
	var streets := _unique(stage, "Streets")
	var overlay := _overlay(stage)
	if buildings == null or streets == null or overlay == null:
		return
	_settle(stage)
	var before := [_child_ids(buildings), _child_ids(streets), _ids_of(_alive_descendants(overlay))]
	_click(CITY_POINT, MOUSE_BUTTON_LEFT)
	_frame(stage, ONE_FRAME)
	expect_eq(_child_ids(buildings), before[0], "Instance ids of the children of %Buildings after a click on a tinted cell")
	expect_eq(_child_ids(streets), before[1], "Instance ids of the children of %Streets after a click on a tinted cell")
	expect_eq(_ids_of(_alive_descendants(overlay)), before[2], "Instance ids of every node under %DistrictOverlay after a click on a tinted cell")


## D1: "No collision and no reaction to the mouse."
func AC9_D1_nothing_under_DistrictOverlay_collides_or_takes_the_mouse() -> void:
	var overlay := _overlay(_with_centro())
	if overlay == null:
		return
	if _alive_descendants(overlay).is_empty():
		problem("Setup: after Centro's Run %DistrictOverlay is empty.")
		return
	for node in _alive_descendants(overlay):
		if node is CollisionObject3D or node is CollisionShape3D:
			problem("%s under %%DistrictOverlay is a %s." % [node.name, node.get_class()])
		if node is Control or node is CanvasItem:
			problem("%s under %%DistrictOverlay is a %s, which could take the mouse." % [node.name, node.get_class()])


# --- AC-10, AC-11 ----------------------------------------------------------------------------------

func AC10_after_a_relaunch_DistrictOverlay_is_empty_again() -> void:
	var folder := check_folder()
	var first := open_city_stage(Callable(), folder)
	if first == null:
		return
	if not _run_then_frame(first, CENTRO, [] as Array[String], "Centro's create_district before the relaunch"):
		return
	_close(first)
	var stage := open_city_stage(Callable(), folder)
	var overlay := _overlay(stage)
	if overlay == null:
		return
	expect(_alive_descendants(overlay).is_empty(), "After a relaunch %%DistrictOverlay holds %s; it is empty (districts are not saved)." % [_describe(overlay)])
	_frame(stage, ONE_FRAME)
	expect(_alive_descendants(overlay).is_empty(), "After a relaunch and its first frame %%DistrictOverlay holds %s; it is empty." % [_describe(overlay)])


func AC11_Sandbox_has_no_DistrictOverlay_node() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	expect(sandbox.get_node_or_null("%DistrictOverlay") == null, "Sandbox.tscn has a node with the scene-unique name DistrictOverlay.")
	expect(sandbox.find_child("DistrictOverlay", true, false) == null, "Sandbox.tscn has a node named DistrictOverlay.")


# --- Setup -----------------------------------------------------------------------------------------

## Runs `program` on the stage's editor, then one frame. False, with the problem reported, when it printed anything but
## `expected` (an error included).
func _run_then_frame(stage: Node, program: String, expected: Array[String], what: String) -> bool:
	if stage == null:
		return false
	var editor := _editor(stage)
	if editor == null:
		return false
	var printed := run_once(editor, program)
	_frame(stage, ONE_FRAME)
	if printed != expected:
		problem("Setup: the Run of %s printed %s; expected %s." % [what, printed, expected])
		return false
	return true


## AC-5's state: a new copy after the Run of Centro's create_district and one frame.
func _with_centro() -> Node3D:
	var stage := _open()
	if not _run_then_frame(stage, CENTRO, [] as Array[String], "AC-5's create_district(\"Centro\", -2, -2, 2, 2, ZoneType.HOUSING)"):
		return null
	return stage


func _with_centro_and_fabricas() -> Node3D:
	var stage := _with_centro()
	if not _run_then_frame(stage, FABRICAS, [] as Array[String], "AC-6's create_district(\"Fabricas\", 10, 0, 11, 0, ZoneType.INDUSTRY)"):
		return null
	return stage


## A copy with a district over the whole grid; null, with the problem reported, when the point of the city under
## CITY_POINT is not inside it or the district drew no tint.
func _with_whole_grid_district() -> Node3D:
	var stage := _open()
	if not _run_then_frame(stage, ALL, [] as Array[String], "create_district(\"All\", -20, -20, 20, 20, ZoneType.HOUSING)"):
		return null
	var camera := _camera(stage)
	if camera == null:
		return null
	var ground: Variant = _ground_under(camera, CITY_POINT)
	if ground == null or not ALL_AREA.has_point(Vector2((ground as Vector3).x, (ground as Vector3).z)):
		problem("Setup: the ground under %s is %s, not inside the whole-grid district." % [CITY_POINT, ground])
		return null
	var overlay := _overlay(stage)
	if overlay == null:
		return null
	if _tint_of(overlay, ALL_AREA, "All") == null:
		return null
	return stage


# --- Reading the overlay ---------------------------------------------------------------------------

func _overlay(stage: Node) -> Node:
	if stage == null:
		return null
	return _unique(stage, "DistrictOverlay")


func _alive(node: Node, top: Node) -> bool:
	var at := node
	while at != null and at != top:
		if at.is_queued_for_deletion():
			return false
		at = at.get_parent()
	return is_instance_valid(node) and node.is_inside_tree()


func _alive_descendants(overlay: Node) -> Array[Node]:
	var found: Array[Node] = []
	for node in overlay.find_children("*", "", true, false):
		if _alive(node, overlay):
			found.append(node)
	return found


func _meshes_in(overlay: Node) -> Array[MeshInstance3D]:
	var found: Array[MeshInstance3D] = []
	for node in _alive_descendants(overlay):
		if node is MeshInstance3D and (node as MeshInstance3D).mesh != null:
			found.append(node)
	return found


func _labels_in(overlay: Node) -> Array[Label3D]:
	var found: Array[Label3D] = []
	for node in _alive_descendants(overlay):
		if node is Label3D:
			found.append(node)
	return found


func _box_of(mesh: MeshInstance3D) -> AABB:
	return mesh.global_transform * mesh.get_aabb()


func _flat(box: AABB) -> Rect2:
	return Rect2(box.position.x, box.position.z, box.size.x, box.size.z)


func _same_rect(a: Rect2, b: Rect2) -> bool:
	return (absf(a.position.x - b.position.x) <= DIST and absf(a.position.y - b.position.y) <= DIST
			and absf(a.end.x - b.end.x) <= DIST and absf(a.end.y - b.end.y) <= DIST)


func _inside(inner: Rect2, outer: Rect2) -> bool:
	return (inner.position.x >= outer.position.x - DIST and inner.position.y >= outer.position.y - DIST
			and inner.end.x <= outer.end.x + DIST and inner.end.y <= outer.end.y + DIST)


func _is_tint_of(mesh: MeshInstance3D, area: Rect2) -> bool:
	return _same_rect(_flat(_box_of(mesh)), area)


## The one tint covering `area`; null, with the problem reported, when there is none or more than one.
func _tint_of(overlay: Node, area: Rect2, district: String) -> MeshInstance3D:
	var found: Array[MeshInstance3D] = []
	for mesh in _meshes_in(overlay):
		if _is_tint_of(mesh, area):
			found.append(mesh)
	if found.size() != 1:
		problem("%d meshes under %%DistrictOverlay cover %s's area %s (expected one tint). It holds %s." % [found.size(), district, area, _describe(overlay)])
		return null
	return found[0]


## The meshes inside `area` that are 0.6 m across in X or in Z (and are not its tint).
func _strips_of(overlay: Node, area: Rect2) -> Array[MeshInstance3D]:
	var found: Array[MeshInstance3D] = []
	for mesh in _meshes_in(overlay):
		var flat := _flat(_box_of(mesh))
		if _is_tint_of(mesh, area) or not _inside(flat, area):
			continue
		if absf(minf(flat.size.x, flat.size.y) - BORDER_WIDTH) <= SIZE_TOL:
			found.append(mesh)
	return found


## Centro's (or any district's) tint, strips and label: the nodes of one district.
func _district_nodes(overlay: Node, area: Rect2, district: String) -> Array[Node]:
	var nodes: Array[Node] = []
	for mesh in _meshes_in(overlay):
		if _is_tint_of(mesh, area):
			nodes.append(mesh)
	for strip in _strips_of(overlay, area):
		nodes.append(strip)
	for label in _labels_in(overlay):
		if label.text == district:
			nodes.append(label)
	return nodes


func _label_reading(overlay: Node, text: String) -> Label3D:
	var found: Array[Label3D] = []
	var texts: Array[String] = []
	for label in _labels_in(overlay):
		texts.append(label.text)
		if label.text == text:
			found.append(label)
	if found.size() != 1:
		problem("%d labels under %%DistrictOverlay read \"%s\" (expected one); the labels read %s." % [found.size(), text, texts])
		return null
	return found[0]


func _material_of(mesh: MeshInstance3D) -> BaseMaterial3D:
	var material: Material = mesh.material_override
	if material == null and mesh.mesh.get_surface_count() > 0:
		material = mesh.get_active_material(0)
	if not material is BaseMaterial3D:
		problem("The mesh at %s under %%DistrictOverlay has no BaseMaterial3D (material_override or surface 0): %s." % [_v(_box_of(mesh).get_center()), material])
		return null
	return material as BaseMaterial3D


func _expect_material(mesh: MeshInstance3D, colour: String, opacity: float, what: String) -> void:
	var material := _material_of(mesh)
	if material == null:
		return
	var albedo := material.albedo_color
	expect_colour(Color(albedo.r, albedo.g, albedo.b), colour, "%s: colour (RGB of albedo_color)" % what)
	_expect_near(albedo.a, opacity, COLOUR_TOLERANCE, "%s: opacity (alpha of albedo_color)" % what)
	expect(material.transparency != BaseMaterial3D.TRANSPARENCY_DISABLED, "%s: its material's transparency is off, so its opacity is not drawn." % what)


func _expect_tint(tint: MeshInstance3D, area: Rect2, colour: String, what: String) -> void:
	var box := _box_of(tint)
	_expect_near(box.size.x, area.size.x, SIZE_TOL, "%s: size along X" % what)
	_expect_near(box.size.z, area.size.y, SIZE_TOL, "%s: size along Z" % what)
	_expect_near(box.get_center().x, area.get_center().x, DIST, "%s: centre X" % what)
	_expect_near(box.get_center().z, area.get_center().y, DIST, "%s: centre Z" % what)
	_expect_near(box.end.y, TINT_HEIGHT, HEIGHT_TOL, "%s: top (y)" % what)
	_expect_material(tint, colour, TINT_OPACITY, what)


## B2: the two strips along X run the full width on the -Z and +Z edges; the two along Z run between them on the -X and
## +X edges, 1.2 m shorter than the depth. So every point of the border is covered by exactly one strip.
func _expect_border_layout(overlay: Node, area: Rect2, district: String) -> void:
	var strips := _strips_of(overlay, area)
	if strips.size() != 4:
		problem("%s has %d border strips (0.6 m across, inside its area); expected 4. %%DistrictOverlay holds %s." % [district, strips.size(), _describe(overlay)])
		return
	var wanted := {
		"along X on the -Z edge": Rect2(area.position.x, area.position.y, area.size.x, BORDER_WIDTH),
		"along X on the +Z edge": Rect2(area.position.x, area.end.y - BORDER_WIDTH, area.size.x, BORDER_WIDTH),
		"along Z on the -X edge": Rect2(area.position.x, area.position.y + BORDER_WIDTH, BORDER_WIDTH, area.size.y - 2 * BORDER_WIDTH),
		"along Z on the +X edge": Rect2(area.end.x - BORDER_WIDTH, area.position.y + BORDER_WIDTH, BORDER_WIDTH, area.size.y - 2 * BORDER_WIDTH),
	}
	var shown: Array[String] = []
	for strip in strips:
		shown.append(str(_flat(_box_of(strip))))
	for where: String in wanted:
		var rect: Rect2 = wanted[where]
		var matches := 0
		for strip in strips:
			if _same_rect(_flat(_box_of(strip)), rect):
				matches += 1
		expect(matches == 1, "%s: %d strips %s (expected one covering %s); the strips cover %s." % [district, matches, where, rect, shown])


func _expect_at3(actual: Vector3, expected: Vector3, what: String) -> void:
	expect(actual.distance_to(expected) <= DIST, "%s is at %s, expected %s." % [what, _v(actual), _v(expected)])


func _child_ids(parent: Node) -> Array:
	var ids := []
	for child in parent.get_children():
		if not child.is_queued_for_deletion():
			ids.append(child.get_instance_id())
	ids.sort()
	return ids


func _ids_of(nodes: Array) -> Array:
	var ids := []
	for node in nodes:
		ids.append((node as Node).get_instance_id())
	ids.sort()
	return ids


func _describe(overlay: Node) -> String:
	var parts: Array[String] = []
	for node in _alive_descendants(overlay):
		if node is MeshInstance3D and (node as MeshInstance3D).mesh != null:
			parts.append("mesh %s" % _flat(_box_of(node)))
		elif node is Label3D:
			parts.append("label \"%s\"" % (node as Label3D).text)
		else:
			parts.append(node.get_class())
	return "[" + ", ".join(parts) + "]" if not parts.is_empty() else "nothing"


## Every triangle of every mesh under %Streets, in world space (spec062_street_look.gd's _triangles_under).
func _street_triangles(streets: Node) -> Array[PackedVector3Array]:
	var triangles: Array[PackedVector3Array] = []
	for node in streets.find_children("*", "MeshInstance3D", true, false):
		var mesh_instance := node as MeshInstance3D
		if mesh_instance.mesh == null or mesh_instance.is_queued_for_deletion():
			continue
		var transform := mesh_instance.global_transform
		for surface in mesh_instance.mesh.get_surface_count():
			if mesh_instance.mesh is ArrayMesh and (mesh_instance.mesh as ArrayMesh).surface_get_primitive_type(surface) != Mesh.PRIMITIVE_TRIANGLES:
				continue
			var arrays := mesh_instance.mesh.surface_get_arrays(surface)
			var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
			var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX] if arrays[Mesh.ARRAY_INDEX] != null else PackedInt32Array()
			if indices.is_empty():
				for i in range(0, vertices.size() - 2, 3):
					triangles.append(PackedVector3Array([transform * vertices[i], transform * vertices[i + 1], transform * vertices[i + 2]]))
			else:
				for i in range(0, indices.size() - 2, 3):
					triangles.append(PackedVector3Array([transform * vertices[indices[i]], transform * vertices[indices[i + 1]], transform * vertices[indices[i + 2]]]))
	return triangles
