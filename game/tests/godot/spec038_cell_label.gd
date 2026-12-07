extends "res://tests/godot/spec027_city_stage_and_camera.gd"
## Spec 038 - The grid cell and the nearest grid corner under the mouse, shown at the lower left of the City stage. The
## City-stage criteria AC-4 to AC-9; the Scripting criteria AC-1 to AC-3 and AC-10 to AC-12 are in
## game/tests/ProjectH.Scripting.Tests/World/CellLabelTests.cs.
##
## This script extends spec 027's checks for their stage and input helpers (_open, _open_hidden, _close, _unique, _editor,
## _camera, _frame, _settle, _hold, _move_mouse, _drag, _wheel, _ground_under, _rig_of, _screen_rect) and, like
## spec034_district_overlay.gd, runs only its own checks (`_run_all` below).
##
## As the spec says, and how these checks read it:
## - every check builds its own copy of CityStage.tscn (open_city_stage) at the default window size; points given for mouse
##   events are window pixels (spec 029), points read from controls or the camera are turned into window pixels first;
## - "the mouse on the screen point where the world point P is seen" is a mouse motion to %Camera.unproject_position(P),
##   in window pixels; the check also confirms that the ground under that pixel is P (within 0.05 m);
## - "a frame" is what spec 027's checks call a frame: _process(1/60) on the stage root. A5 says the label is worked out
##   every frame; when %CellLabel itself has a _process (a script of its own), it is called right after the stage's, as the
##   engine would in the same frame. The label must be worked out after the camera has moved in that frame;
## - "shows" is %CellLabel visible in the tree (is_visible_in_tree) after a frame; "hidden" is not visible in the tree;
## - "the text" is the text of the one Label that is %CellLabel or lies inside it; the card is %CellLabel's own box
##   (a Label's "normal" box, a Panel's or PanelContainer's "panel" box) or, failing that, the box of the first Panel or
##   PanelContainer inside it;
## - the expected text for a ground point is written here from A2, A2b and A4 (_expected_text), to compare with;
## - sizes and positions in game units are compared within 0.5 unit.
## - A3's "until the game window has received its first mouse event after launch, the label is hidden" is checked as: a new
##   copy, before any mouse event is sent to it, stays hidden after a frame (AC6_A3_...).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec038_cell_label.gd

const UNITS := 0.5
const GROUND_TOL := 0.05
const LABEL_MARGIN := 12.0

const TEXT_COLOUR := "#1D1D1F"
const CARD_COLOUR := "#FFFFFF"
const CARD_RADIUS := 8
const CARD_SHADOW := "#000000"
const CARD_SHADOW_OPACITY := 0.12
const CARD_SHADOW_WIDTH := 3
const CARD_SHADOW_SHIFT := Vector2(0, 1)
const FONT_SIZE := 13
const REGULAR := 400
const CODE_FONT_FAMILIES: Array[String] = ["JetBrains Mono", "JetBrains Mono NL"]

const LABEL_CHECKS: Array[String] = [
	"AC4_CellLabel_is_a_scene_unique_Control_under_Interface_Screen",
	"AC4_CellLabel_is_anchored_to_the_lower_left_corner_12_units_from_the_left_and_bottom_edges",
	"AC4_CellLabel_is_drawn_before_CodeEditorWindow_and_ClockBar",
	"AC4_CellLabel_and_every_node_inside_it_ignore_the_mouse_and_take_no_focus",
	"AC4_A7_CellLabel_has_no_tooltip_and_its_text_cannot_be_selected",
	"AC4_Sandbox_has_no_CellLabel",
	"AC5_over_minus_9_0_minus_9_the_label_shows_cell_0_0_and_corner_0_0",
	"AC5_over_57_0_minus_34_the_label_shows_cell_3_minus_2_and_corner_3_minus_1",
	"AC6_with_the_editor_window_shown_the_label_is_hidden_with_the_mouse_over_it",
	"AC6_the_label_is_hidden_with_the_mouse_over_the_clock_bar",
	"AC6_with_pitch_20_and_the_mouse_at_the_top_edge_above_the_horizon_the_label_is_hidden",
	"AC6_with_the_focus_at_410_410_the_label_is_hidden_over_ground_beyond_410_on_X",
	"AC6_A3_with_the_New_File_dialog_open_the_label_is_hidden_over_it_and_shows_over_the_city_outside_it",
	"AC6_A3_over_the_spot_the_New_File_dialog_covered_the_label_shows_again_once_it_closes",
	"AC6_A3_right_after_launch_before_any_mouse_event_the_label_is_hidden",
	"AC6_A3_when_the_mouse_leaves_the_game_window_the_label_hides_and_shows_again_when_it_comes_back",
	"AC7_holding_D_with_the_clock_paused_changes_the_text_from_one_frame_to_the_next_as_the_camera_pans",
	"AC7_holding_D_with_the_clock_running_changes_the_text_from_one_frame_to_the_next_as_the_camera_pans",
	"AC8_a_right_drag_that_starts_over_the_label_pans_the_camera",
	"AC8_a_wheel_step_over_the_label_zooms",
	"AC9_the_card_has_the_same_size_for_cell_0_0_and_for_cell_minus_20_minus_20",
	"AC9_the_text_is_JetBrains_Mono_Regular_13_in_1D1D1F_on_a_FFFFFF_card",
	"AC9_A6_the_card_has_8_unit_corners_the_card_shadow_and_10_by_4_padding_and_the_lines_are_left_aligned",
]


func _run_all() -> void:
	await process_frame
	for check in LABEL_CHECKS:
		_problems = PackedStringArray()
		use_default_window_size()
		print("##BEGIN|%s" % check)
		call(check)
		_report(check)
		_release_everything()
		for child in root.get_children():
			child.queue_free()
		await process_frame
		_delete_check_folders()
	if _check_folders_root != "":
		DirAccess.remove_absolute(_check_folders_root)
		DirAccess.remove_absolute(_check_folders_root.get_base_dir())
	print("##DONE|%d|%d" % [_ran, _failed])
	quit(1 if _failed > 0 else 0)


# --- AC-4: the node ----------------------------------------------------------------------------------

func AC4_CellLabel_is_a_scene_unique_Control_under_Interface_Screen() -> void:
	var stage := _open()
	var label := _label(stage)
	if label == null:
		return
	var screen := stage.get_node_or_null("Interface/Screen")
	if screen == null:
		problem("The City stage has no Interface/Screen.")
		return
	expect(screen.is_ancestor_of(label), "%%CellLabel is at %s, not under Interface/Screen." % stage.get_path_to(label))
	expect(label.owner == stage, "%CellLabel is not owned by the City stage's root (it is not part of CityStage.tscn).")


func AC4_CellLabel_is_anchored_to_the_lower_left_corner_12_units_from_the_left_and_bottom_edges() -> void:
	var stage := _open()
	var label := _label(stage)
	var screen: Control = stage.get_node_or_null("Interface/Screen") as Control if stage != null else null
	if label == null or screen == null:
		return
	expect_eq([label.anchor_left, label.anchor_top, label.anchor_right, label.anchor_bottom], [0.0, 1.0, 0.0, 1.0],
			"%CellLabel's anchors (left, top, right, bottom; the lower-left corner)")
	_settle(stage)
	_frame_all(stage)
	_settle(stage)
	var rect := game_rect_of(label)
	var screen_rect := game_rect_of(screen)
	_expect_near(rect.position.x - screen_rect.position.x, LABEL_MARGIN, UNITS, "Game units from the screen's left edge to %CellLabel's left edge")
	_expect_near(screen_rect.end.y - rect.end.y, LABEL_MARGIN, UNITS, "Game units from %CellLabel's bottom edge to the screen's bottom edge")


func AC4_CellLabel_is_drawn_before_CodeEditorWindow_and_ClockBar() -> void:
	var stage := _open()
	var label := _label(stage)
	var editor := _unique(stage, "CodeEditorWindow") as CanvasItem
	var bar := _unique(stage, "ClockBar") as CanvasItem
	if label == null or editor == null or bar == null:
		return
	expect(editor.is_greater_than(label), "%CellLabel comes after %CodeEditorWindow in the tree, so it is drawn in front of it.")
	expect(bar.is_greater_than(label), "%CellLabel comes after %ClockBar in the tree, so it is drawn in front of it.")
	expect(not label.top_level, "%CellLabel is top_level: it is not drawn in the tree order of Interface/Screen.")
	expect(label.z_index <= editor.z_index and label.z_index <= bar.z_index,
			"%%CellLabel has z_index %d, above %%CodeEditorWindow's %d or %%ClockBar's %d." % [label.z_index, editor.z_index, bar.z_index])


func AC4_CellLabel_and_every_node_inside_it_ignore_the_mouse_and_take_no_focus() -> void:
	var label := _label(_open())
	if label == null:
		return
	for node in _controls_of(label):
		var path := "%CellLabel" if node == label else "%%CellLabel/%s" % label.get_path_to(node)
		expect_eq(node.mouse_filter, Control.MOUSE_FILTER_IGNORE, "Mouse filter of %s (Ignore)" % path)
		expect_eq(node.focus_mode, Control.FOCUS_NONE, "Focus mode of %s (None)" % path)


## A7: "has no tooltip, and its text cannot be selected".
func AC4_A7_CellLabel_has_no_tooltip_and_its_text_cannot_be_selected() -> void:
	var label := _label(_open())
	if label == null:
		return
	for node in _controls_of(label):
		var path := "%CellLabel" if node == label else "%%CellLabel/%s" % label.get_path_to(node)
		expect_eq(node.tooltip_text, "", "Tooltip of %s" % path)
		if node is RichTextLabel:
			expect(not (node as RichTextLabel).selection_enabled, "%s is a RichTextLabel whose text can be selected." % path)
		if node is LineEdit or node is TextEdit:
			problem("%s is a %s: its text can be selected or edited." % [path, node.get_class()])


func AC4_Sandbox_has_no_CellLabel() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	expect(sandbox.get_node_or_null("%CellLabel") == null, "Sandbox.tscn has a node with the scene-unique name CellLabel.")
	expect(sandbox.find_child("CellLabel", true, false) == null, "Sandbox.tscn has a node named CellLabel.")


# --- AC-5: what it shows -----------------------------------------------------------------------------

func AC5_over_minus_9_0_minus_9_the_label_shows_cell_0_0_and_corner_0_0() -> void:
	_expect_text_over(Vector3(-9, 0, -9), "cell   x 0, z 0\ncorner x 0, z 0")


func AC5_over_57_0_minus_34_the_label_shows_cell_3_minus_2_and_corner_3_minus_1() -> void:
	_expect_text_over(Vector3(57, 0, -34), "cell   x 3, z -2\ncorner x 3, z -1")


func _expect_text_over(world: Vector3, expected: String) -> void:
	var stage := _open_hidden()
	var label := _label(stage)
	var camera := _camera(stage)
	if label == null or camera == null:
		return
	_settle(stage)
	var at: Variant = _pixel_seeing(camera, world)
	if at == null:
		return
	_move_mouse(at, at, 0)
	_frame_all(stage)
	expect(label.is_visible_in_tree(), "With the mouse on the pixel %s where %s is seen, %%CellLabel is hidden." % [at, _v(world)])
	expect_eq(_text_of(label), expected, "%%CellLabel's text with the mouse where %s is seen" % _v(world))


# --- AC-6: when it hides -----------------------------------------------------------------------------

func AC6_with_the_editor_window_shown_the_label_is_hidden_with_the_mouse_over_it() -> void:
	_expect_hidden_over_part("CodeEditorWindow")


func AC6_the_label_is_hidden_with_the_mouse_over_the_clock_bar() -> void:
	_expect_hidden_over_part("ClockBar")


## First shown over the city (CITY_POINT, left of the editor window), then the mouse moves onto the part's centre.
func _expect_hidden_over_part(part: String) -> void:
	var stage := _open()
	var label := _label(stage)
	var control := _unique(stage, part) as Control
	if label == null or control == null:
		return
	_settle(stage)
	if not control.is_visible_in_tree():
		problem("Setup: %%%s is not shown at launch." % part)
		return
	_move_mouse(CITY_POINT, CITY_POINT, 0)
	_frame_all(stage)
	expect(label.is_visible_in_tree(), "Setup: with the mouse over the city at %s, %%CellLabel is hidden." % CITY_POINT)
	var over := _screen_rect(control).get_center()
	_move_mouse(over, CITY_POINT, 0)
	_frame_all(stage)
	expect(not label.is_visible_in_tree(), "With the mouse over %%%s (at %s), %%CellLabel shows \"%s\"." % [part, over, _text_of(label)])


## As spec 027's K4 check: a middle drag 200 game units up tilts to Pitch 20; 5 px from the top of the window is above the
## horizon there.
func AC6_with_pitch_20_and_the_mouse_at_the_top_edge_above_the_horizon_the_label_is_hidden() -> void:
	var stage := _open_hidden()
	var label := _label(stage)
	var camera := _camera(stage)
	if label == null or camera == null:
		return
	_settle(stage)
	_drag(stage, MOUSE_BUTTON_MIDDLE, [CITY_POINT, CITY_POINT + to_window_motion(Vector2(0, -200))])
	if absf(_rig_of(camera).pitch - 20.0) > DEGREES:
		problem("Setup: after a middle drag 200 units up, Pitch is %.3f, not 20." % _rig_of(camera).pitch)
		return
	_move_mouse(CITY_POINT, CITY_POINT, 0)
	_frame_all(stage)
	expect(label.is_visible_in_tree(), "Setup: at Pitch 20 with the mouse over the city at %s, %%CellLabel is hidden." % CITY_POINT)
	var sky := Vector2(40, 5)
	if _ground_under(camera, sky) != null:
		problem("Setup: the ray under %s meets the ground." % sky)
		return
	_move_mouse(sky, CITY_POINT, 0)
	_frame_all(stage)
	expect(not label.is_visible_in_tree(), "With the mouse at %s, above the horizon, %%CellLabel shows \"%s\"." % [sky, _text_of(label)])


## The focus is clamped at (410, 410) by holding S for a frame of 10 s (at Yaw 45, back is toward +X and +Z).
func AC6_with_the_focus_at_410_410_the_label_is_hidden_over_ground_beyond_410_on_X() -> void:
	var stage := _open_hidden()
	var label := _label(stage)
	var camera := _camera(stage)
	var bar := _unique(stage, "ClockBar") as Control
	if label == null or camera == null or bar == null:
		return
	_settle(stage)
	_hold(stage, [KEY_S], 10.0)
	var rig := _rig_of(camera)
	if absf(rig.x - 410.0) > METRES or absf(rig.z - 410.0) > METRES:
		problem("Setup: after holding S for a frame of 10 s, the focus is (%.3f, %.3f), not (410, 410)." % [rig.x, rig.z])
		return
	var on_grid: Variant = null
	var beyond: Variant = null
	var bar_rect := _screen_rect(bar).grow(4)
	var size := Vector2(DEFAULT_WINDOW_SIZE)
	for py in range(20, int(size.y) - 20, 16):
		for px in range(20, int(size.x) - 20, 16):
			var at := Vector2(px, py)
			if bar_rect.has_point(at):
				continue
			var ground: Variant = _ground_under(camera, at)
			if ground == null:
				continue
			var g := ground as Vector3
			if on_grid == null and absf(g.x) < 400.0 and absf(g.z) < 400.0:
				on_grid = at
			if beyond == null and g.x > 420.0 and absf(g.z) < 400.0:
				beyond = at
	if on_grid == null or beyond == null:
		problem("Setup: found no window pixel over the grid (%s) or over ground beyond 410 on X with |z| < 400 (%s)." % [on_grid, beyond])
		return
	_move_mouse(on_grid, on_grid, 0)
	_frame_all(stage)
	expect(label.is_visible_in_tree(), "Setup: with the mouse at %s, over %s on the grid, %%CellLabel is hidden." % [on_grid, _v(_ground_under(camera, on_grid))])
	_move_mouse(beyond, on_grid, 0)
	_frame_all(stage)
	expect(not label.is_visible_in_tree(), "With the mouse at %s, over %s beyond 410 on X, %%CellLabel shows \"%s\"." % [beyond, _v(_ground_under(camera, beyond)), _text_of(label)])


## A3 (amended after RED): a dialog hides the label only where it covers the screen. The New File dialog is moved to the
## lower left (game units (0, 700)) so that part of it lies over the city, left of the editor window.
func AC6_A3_with_the_New_File_dialog_open_the_label_is_hidden_over_it_and_shows_over_the_city_outside_it() -> void:
	var setup := _open_dialog_over_city()
	if setup.is_empty():
		return
	var label: Control = setup["label"]
	var stage: Node = setup["stage"]
	var inside: Vector2 = setup["inside"]
	_move_mouse(inside, inside, 0)
	_frame_all(stage)
	expect(not label.is_visible_in_tree(), "With the New File dialog open and the mouse over it at %s, %%CellLabel shows \"%s\"." % [inside, _text_of(label)])
	_move_mouse(CITY_POINT, inside, 0)
	_frame_all(stage)
	expect(label.is_visible_in_tree(), "With the New File dialog open and the mouse over the city outside it at %s, %%CellLabel is hidden." % CITY_POINT)


func AC6_A3_over_the_spot_the_New_File_dialog_covered_the_label_shows_again_once_it_closes() -> void:
	var setup := _open_dialog_over_city()
	if setup.is_empty():
		return
	var label: Control = setup["label"]
	var stage: Node = setup["stage"]
	var dialog: ConfirmationDialog = setup["dialog"]
	var inside: Vector2 = setup["inside"]
	_move_mouse(inside, inside, 0)
	_frame_all(stage)
	dialog.canceled.emit()
	dialog.hide()
	_frame_all(stage)
	expect(label.is_visible_in_tree(), "Right after the New File dialog closed, with the mouse still at %s where it was, %%CellLabel is hidden." % inside)


func AC6_A3_right_after_launch_before_any_mouse_event_the_label_is_hidden() -> void:
	var stage := _open_hidden()
	var label := _label(stage)
	if label == null:
		return
	_settle(stage)
	_frame_all(stage)
	expect(not label.is_visible_in_tree(), "Before the copy has received any mouse event, %%CellLabel shows \"%s\"." % _text_of(label))


## A3 "outside the game window", added in VERIFY: headless runs have no real window edge, so the check sends what the
## engine sends when the mouse leaves the window, NOTIFICATION_WM_MOUSE_EXIT propagated from the root window to every node
## in it, and then a mouse motion back over the same city point.
func AC6_A3_when_the_mouse_leaves_the_game_window_the_label_hides_and_shows_again_when_it_comes_back() -> void:
	var stage := _open_hidden()
	var label := _label(stage)
	var camera := _camera(stage)
	if label == null or camera == null:
		return
	_settle(stage)
	var at: Variant = _pixel_seeing(camera, Vector3(-9, 0, -9))
	if at == null:
		return
	_move_mouse(at, at, 0)
	_frame_all(stage)
	if not label.is_visible_in_tree():
		problem("Setup: with the mouse over the city where (-9, 0, -9) is seen, %CellLabel is hidden.")
		return
	root.propagate_notification(Window.NOTIFICATION_WM_MOUSE_EXIT)
	_frame_all(stage)
	expect(not label.is_visible_in_tree(), "After the mouse left the game window, %%CellLabel still shows \"%s\"." % _text_of(label))
	root.propagate_notification(Window.NOTIFICATION_WM_MOUSE_ENTER)
	_move_mouse(at, at, 0)
	_frame_all(stage)
	expect(label.is_visible_in_tree(), "With the mouse back over the city at %s, %%CellLabel is hidden." % at)
	expect_eq(_text_of(label), "cell   x 0, z 0\ncorner x 0, z 0", "%CellLabel's text with the mouse back where (-9, 0, -9) is seen")


## A copy with the New File dialog open and moved to game units (0, 700); "inside" is a pixel of the dialog left of the
## editor window over the grid. The mouse is over the city (CITY_POINT) before the dialog opens, as in play. Empty, with the problem reported, when that cannot be set up.
func _open_dialog_over_city() -> Dictionary:
	var stage := _open()
	var label := _label(stage)
	var editor := _editor(stage)
	var window := _unique(stage, "CodeEditorWindow") as Control
	var camera := _camera(stage)
	if label == null or editor == null or window == null or camera == null:
		return {}
	var menu := editor.get_node_or_null("%FilesMenu") as PopupMenu
	var dialog := editor.get_node_or_null("%NewFileDialog") as ConfirmationDialog
	if menu == null or dialog == null or menu.item_count < 1:
		problem("Setup: the code editor has no %FilesMenu with an entry, or no %NewFileDialog.")
		return {}
	_settle(stage)
	# The player's mouse has been over the city before the dialog opens.
	_move_mouse(CITY_POINT, CITY_POINT, 0)
	_frame_all(stage)
	if not label.is_visible_in_tree():
		problem("Setup: before the New File dialog opens, with the mouse over the city at %s, %%CellLabel is hidden." % CITY_POINT)
		return {}
	menu.id_pressed.emit(menu.get_item_id(0))
	if not dialog.visible:
		problem("Setup: %NewFileDialog is not open after choosing New File.")
		return {}
	dialog.position = Vector2i(0, 700)
	var dialog_rect := Rect2(Vector2(dialog.position), Vector2(dialog.size))
	var inside_game := dialog_rect.position + Vector2(40, minf(40.0, dialog_rect.size.y / 2.0))
	var inside := to_window(inside_game)
	if not dialog_rect.has_point(inside_game) or _screen_rect(window).has_point(inside):
		problem("Setup: the point %s (game units %s) is not inside the New File dialog %s and outside the editor window %s." % [inside, inside_game, dialog_rect, game_rect_of(window)])
		return {}
	if to_window(dialog_rect.position).y <= CITY_POINT.y:
		problem("Setup: the dialog moved to %s still covers %s." % [dialog_rect, CITY_POINT])
		return {}
	var ground: Variant = _ground_under(camera, inside)
	if ground == null or absf((ground as Vector3).x) >= 400.0 or absf((ground as Vector3).z) >= 400.0:
		problem("Setup: the ground under %s (inside the dialog) is not on the grid: %s." % [inside, ground])
		return {}
	return {"stage": stage, "label": label, "dialog": dialog, "inside": inside}


# --- AC-7: live --------------------------------------------------------------------------------------

func AC7_holding_D_with_the_clock_paused_changes_the_text_from_one_frame_to_the_next_as_the_camera_pans() -> void:
	_expect_live_while_panning(true)


func AC7_holding_D_with_the_clock_running_changes_the_text_from_one_frame_to_the_next_as_the_camera_pans() -> void:
	_expect_live_while_panning(false)


## D held for 90 frames of 1/60 s (about 190 m of pan, several cells), the mouse never moving: after every frame the text
## is that of the ground point now under the mouse, and it changes between some two consecutive frames. Running, each
## frame also advances the clock by 1/60 s (%ClockBar.Advance), as the engine does every frame.
func _expect_live_while_panning(paused: bool) -> void:
	var stage := _open_hidden()
	var label := _label(stage)
	var camera := _camera(stage)
	if label == null or camera == null:
		return
	if paused:
		var pause := _clock_part(stage, "PauseButton") as Button
		if pause == null:
			return
		pause.pressed.emit()
	_settle(stage)
	_move_mouse(CITY_POINT, CITY_POINT, 0)
	_frame_all(stage)
	var when := "with the clock paused" if paused else "with the clock running"
	var previous := _text_of(label)
	var changes := 0
	var wrong := 0
	_send(_key_event(KEY_D, true))
	for i in 90:
		_frame_all(stage)
		if not paused:
			advance_clock(stage, ONE_FRAME)
		var ground: Variant = _ground_under(camera, CITY_POINT)
		var expected := _expected_text(ground)
		var text := _text_of(label)
		if text != expected and wrong < 3:
			wrong += 1
			problem("Frame %d holding D %s: %%CellLabel reads \"%s\"; the ground under the mouse is %s, so \"%s\"." % [i + 1, when, text, _v(ground) if ground != null else "none", expected])
		if text != previous:
			changes += 1
		previous = text
	_send(_key_event(KEY_D, false))
	expect(changes > 0, "Holding D for 90 frames %s, %%CellLabel's text never changed from one frame to the next (it read \"%s\")." % [when, previous])


# --- AC-8: never in the way ----------------------------------------------------------------------------

## As spec 027 AC-24: the grabbed ground point stays under the mouse and the camera moves.
func AC8_a_right_drag_that_starts_over_the_label_pans_the_camera() -> void:
	var stage := _open()
	var label := _label(stage)
	var camera := _camera(stage)
	if label == null or camera == null:
		return
	var from := _label_centre(stage, label)
	var to := from + to_window_motion(Vector2(300, -200))
	var grabbed: Variant = _ground_under(camera, from)
	if grabbed == null:
		problem("Setup: no ground point is under the centre of %%CellLabel (%s)." % from)
		return
	var before := camera.global_transform
	_drag(stage, MOUSE_BUTTON_RIGHT, [from, from.lerp(to, 0.5), to])
	var moved := camera.global_position.distance_to(before.origin)
	expect(moved > 1.0, "After a right drag from the centre of %%CellLabel (%s) to %s, %%Camera moved %.3f m: it did not pan." % [from, to, moved])
	var now: Variant = _ground_under(camera, to)
	if now == null:
		problem("After the right drag, no ground point is under %s." % to)
		return
	var off := (now as Vector3).distance_to(grabbed)
	expect(off <= 0.5, "The ground point grabbed over %%CellLabel moved %.3f m away from the mouse; at most 0.5 (as anywhere else on the city)." % off)


## As spec 027 AC-23: one wheel step up zooms to 144.5 toward the ground point under the mouse.
func AC8_a_wheel_step_over_the_label_zooms() -> void:
	var stage := _open()
	var label := _label(stage)
	var camera := _camera(stage)
	if label == null or camera == null:
		return
	var at := _label_centre(stage, label)
	var grabbed: Variant = _ground_under(camera, at)
	if grabbed == null:
		problem("Setup: no ground point is under the centre of %%CellLabel (%s)." % at)
		return
	_wheel(at, true)
	_frame_all(stage)
	_expect_near(_rig_of(camera).distance, 144.5, METRES, "Distance after one wheel step up over %%CellLabel (%s)" % at)
	var now: Variant = _ground_under(camera, at)
	if now == null:
		problem("After the wheel step, no ground point is under %s." % at)
		return
	var off := (now as Vector3).distance_to(grabbed)
	expect(off <= 0.5, "The ground point under %%CellLabel moved %.3f m away from the mouse after the wheel step; at most 0.5." % off)


## The centre of %CellLabel in window pixels, after the mouse has been over the city long enough for it to show.
func _label_centre(stage: Node, label: Control) -> Vector2:
	_settle(stage)
	_move_mouse(CITY_POINT, CITY_POINT, 0)
	_frame_all(stage)
	_settle(stage)
	return _screen_rect(label).get_center()


# --- AC-9: look --------------------------------------------------------------------------------------

## Cell (0, 0) with corner (0, 0): over (-9, 0, -9) from the start. Cell (-20, -20) with corner (-20, -20): over
## (-405, 0, -405) once the focus is clamped at (-410, -410) by holding W for a frame of 10 s (at Yaw 45, forward is
## toward -X and -Z).
func AC9_the_card_has_the_same_size_for_cell_0_0_and_for_cell_minus_20_minus_20() -> void:
	var stage := _open_hidden()
	var label := _label(stage)
	var camera := _camera(stage)
	if label == null or camera == null:
		return
	_settle(stage)
	var small := _size_over(stage, label, camera, Vector3(-9, 0, -9), "cell   x 0, z 0\ncorner x 0, z 0")
	_hold(stage, [KEY_W], 10.0)
	var rig := _rig_of(camera)
	if absf(rig.x + 410.0) > METRES or absf(rig.z + 410.0) > METRES:
		problem("Setup: after holding W for a frame of 10 s, the focus is (%.3f, %.3f), not (-410, -410)." % [rig.x, rig.z])
		return
	var large := _size_over(stage, label, camera, Vector3(-405, 0, -405), "cell   x -20, z -20\ncorner x -20, z -20")
	if small == Vector2.ZERO or large == Vector2.ZERO:
		return
	_expect_near(large.x, small.x, UNITS, "Width of %CellLabel showing cell (-20, -20), against cell (0, 0)")
	_expect_near(large.y, small.y, UNITS, "Height of %CellLabel showing cell (-20, -20), against cell (0, 0)")


func _size_over(stage: Node, label: Control, camera: Camera3D, world: Vector3, expected: String) -> Vector2:
	var at: Variant = _pixel_seeing(camera, world)
	if at == null:
		return Vector2.ZERO
	_move_mouse(at, at, 0)
	_frame_all(stage)
	_settle(stage)
	if not label.is_visible_in_tree() or _text_of(label) != expected:
		problem("Setup: with the mouse where %s is seen, %%CellLabel is %s and reads \"%s\", not \"%s\"." % [_v(world), "shown" if label.is_visible_in_tree() else "hidden", _text_of(label), expected])
		return Vector2.ZERO
	return game_rect_of(label).size


func AC9_the_text_is_JetBrains_Mono_Regular_13_in_1D1D1F_on_a_FFFFFF_card() -> void:
	var label := _label(_open())
	if label == null:
		return
	var text := _text_label(label)
	if text != null:
		var font := _font_of(text)
		if font == null:
			problem("%CellLabel's text has no font.")
		else:
			expect(CODE_FONT_FAMILIES.has(font.get_font_name()), "%%CellLabel's font: expected JetBrains Mono (or JetBrains Mono NL), got \"%s\"." % font.get_font_name())
			expect_eq(font.get_font_weight(), REGULAR, "%CellLabel's font weight (Regular)")
		expect_eq(_font_size_of(text), FONT_SIZE, "%CellLabel's font size")
		expect_colour(_text_colour(text), TEXT_COLOUR, "%CellLabel's text colour")
	var card := _card(label)
	if card != null:
		expect_fill(card, CARD_COLOUR, "%CellLabel's card")


func AC9_A6_the_card_has_8_unit_corners_the_card_shadow_and_10_by_4_padding_and_the_lines_are_left_aligned() -> void:
	var label := _label(_open())
	if label == null:
		return
	var card := _card(label)
	if card != null:
		expect_corner_radius(card, CARD_RADIUS, "%CellLabel's card")
		expect_colour(card.shadow_color, CARD_SHADOW, "%CellLabel's card, shadow colour", CARD_SHADOW_OPACITY)
		expect_eq(card.shadow_size, CARD_SHADOW_WIDTH, "%CellLabel's card, shadow width")
		expect_eq(card.shadow_offset, CARD_SHADOW_SHIFT, "%CellLabel's card, shadow shift (right, down)")
		expect_eq([card.content_margin_left, card.content_margin_right, card.content_margin_top, card.content_margin_bottom],
				[10.0, 10.0, 4.0, 4.0], "%CellLabel's card padding (left, right, top, bottom)")
	var text := _text_label(label)
	if text != null:
		expect_eq(text.horizontal_alignment, HORIZONTAL_ALIGNMENT_LEFT, "Horizontal alignment of %CellLabel's lines (left-aligned with each other)")


# --- Helpers -----------------------------------------------------------------------------------------

## A frame (see the top of this file): the stage's _process, then %CellLabel's own when it has one.
func _frame_all(stage: Node) -> void:
	if not _frame(stage, ONE_FRAME):
		return
	var label := stage.get_node_or_null("%CellLabel")
	if label != null and label.has_method("_process"):
		label.call("_process", ONE_FRAME)


func _label(stage: Node) -> Control:
	var node := _unique(stage, "CellLabel")
	if node != null and not node is Control:
		problem("%%CellLabel is a %s, not a Control." % node.get_class())
		return null
	return node as Control


func _controls_of(label: Control) -> Array[Control]:
	var found: Array[Control] = [label]
	for node in label.find_children("*", "Control", true, false):
		found.append(node as Control)
	return found


## The one Label that is %CellLabel or lies inside it; null, with the problem reported, otherwise.
func _text_label(label: Control) -> Label:
	if label is Label:
		return label as Label
	var labels := label.find_children("*", "Label", true, false)
	if labels.size() != 1:
		problem("%%CellLabel holds %d Label nodes; expected one, holding the two lines." % labels.size())
		return null
	return labels[0] as Label


func _text_of(label: Control) -> String:
	if label == null:
		return ""
	if label is Label:
		return (label as Label).text
	var labels := label.find_children("*", "Label", true, false)
	return (labels[0] as Label).text if labels.size() == 1 else ""


## The card's box: %CellLabel's own, else the first Panel or PanelContainer inside it.
func _card(label: Control) -> StyleBoxFlat:
	var holder: Control = null
	var item := ""
	if label is Label:
		holder = label
		item = "normal"
	elif label is PanelContainer or label is Panel:
		holder = label
		item = "panel"
	else:
		for node in label.find_children("*", "", true, false):
			if node is PanelContainer or node is Panel:
				holder = node
				item = "panel"
				break
	if holder == null:
		problem("%CellLabel is not a Label, Panel or PanelContainer and holds no Panel or PanelContainer to draw its card.")
		return null
	return flat_box(holder, item, "%CellLabel's card")


func _font_of(text: Label) -> Font:
	if text.label_settings != null and text.label_settings.font != null:
		return text.label_settings.font
	return text.get_theme_font("font")


func _font_size_of(text: Label) -> int:
	if text.label_settings != null:
		return text.label_settings.font_size
	return text.get_theme_font_size("font_size")


func _text_colour(text: Label) -> Color:
	var colour := text.get_theme_color("font_color")
	if text.label_settings != null:
		colour = text.label_settings.font_color
	return colour * text.modulate * text.self_modulate


## The window pixel where `world` is seen, checked by casting the ray back to the ground. Null, with the problem reported,
## when it is not on screen or the ray misses it.
func _pixel_seeing(camera: Camera3D, world: Vector3) -> Variant:
	if camera.is_position_behind(world):
		problem("Setup: %s is behind %%Camera." % _v(world))
		return null
	var at := to_window(camera.unproject_position(world))
	var window := Rect2(Vector2.ZERO, Vector2(DEFAULT_WINDOW_SIZE))
	if not window.has_point(at):
		problem("Setup: %s is seen at %s, outside the window." % [_v(world), at])
		return null
	var ground: Variant = _ground_under(camera, at)
	if ground == null or (ground as Vector3).distance_to(world) > GROUND_TOL:
		problem("Setup: the ground under %s is %s, not %s." % [at, ground, _v(world)])
		return null
	return at


## A2, A2b and A4, written here: the label's two lines for a ground point on the grid, "" for none or off the grid.
func _expected_text(ground: Variant) -> String:
	if ground == null:
		return ""
	var g := ground as Vector3
	if g.x < -410.0 or g.x >= 410.0 or g.z < -410.0 or g.z >= 410.0:
		return ""
	var cell := Vector2i(floori((g.x + 10.0) / 20.0), floori((g.z + 10.0) / 20.0))
	var corner := Vector2i(floori((g.x + 20.0) / 20.0), floori((g.z + 20.0) / 20.0))
	return "cell   x %d, z %d\ncorner x %d, z %d" % [cell.x, cell.y, corner.x, corner.y]
