extends "res://tests/godot/checks.gd"
## Spec 029 - 1080p design size: the whole picture scales to fill the window. The [Scriptable] criteria AC-1 and AC-3 to
## AC-8. AC-2 is spec 014 AC-2 and spec 027 AC-27's checks, unchanged; AC-11 is every earlier check, as changed by this
## spec's "Changes to earlier specs".
##
## As the spec says:
## - "laid out at W x H" is a fresh copy of CityStage.tscn in the root window, the root window resized to exactly W x H
##   so the project's stretch applies, frames let pass so the layout is computed, nothing dragged;
## - "on screen" is measured in window pixels through the root window's final transform (window_rect_of in checks.gd);
##   "in game units" is the canvas, before it (game_rect_of);
## - sizes are compared within 1 (game units or window pixels as stated), scales within 0.001.
##
## Like spec014_window_fit.gd, the checks let real frames pass (`await`), so this script runs them with its own _run_all
## and puts the root window's size and minimum size back after each.
##
## Before the implementation, AC-3, AC-6 and AC-8 hold already: at 1920 x 1080, 2560 x 1080 and 1920 x 1440 the scale R2
## gives is exactly 1, which is also what no stretch at all gives, and at 1152 x 648 with no stretch the point of AC-8 is
## on the city too. They guard those sizes; AC-1, AC-4, AC-5 and AC-7 are the ones that need the stretch.
##
## Spec 053 (Streets: 20 m cells) changed the camera's start distance to 170 (was 120), so AC-8's one wheel step in gives
## 170 x 0.85 = 144.5 (was 102); the rest of AC-8 is unchanged.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec029_1080p_window.gd

const SCALE_TOLERANCE := 0.001
const PX := 1.0
const SETTLE_FRAMES := 3
const BIG := Vector2i(1920, 1080)
const HUGE := Vector2i(3840, 2160)
const WIDE := Vector2i(2560, 1080)
const TALL := Vector2i(1920, 1440)
const DATE_FONT_SIZE := 14
## AC-8: a window pixel left of the editor window (which starts at 86.4 px at 1152 x 648).
const AC8_POINT := Vector2(24, 324)
const METRES := 0.5

var _first_min_size := Vector2i.ZERO


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size

	var seen := {}
	for method: Dictionary in get_script().get_script_method_list():
		var check: String = method["name"]
		if seen.has(check) or not _is_check_name(check):
			continue
		seen[check] = true

		_problems = PackedStringArray()
		use_default_window_size()
		print("##BEGIN|%s" % check)
		await call(check)
		_report(check)

		for child in root.get_children():
			child.queue_free()
		await process_frame
		_delete_check_folders()
		root.min_size = _first_min_size
		root.size = DEFAULT_WINDOW_SIZE

	if _check_folders_root != "":
		DirAccess.remove_absolute(_check_folders_root)
		DirAccess.remove_absolute(_check_folders_root.get_base_dir())
	print("##DONE|%d|%d" % [_ran, _failed])
	quit(1 if _failed > 0 else 0)


# --- AC-1: settings (R1, R2, R4) ---------------------------------------------------------------------

func AC1_the_project_is_designed_for_1920_by_1080_in_a_resizable_window_stretched_as_canvas_items_with_expand() -> void:
	expect_eq(int(ProjectSettings.get_setting("display/window/size/viewport_width", 0)), 1920, "display/window/size/viewport_width")
	expect_eq(int(ProjectSettings.get_setting("display/window/size/viewport_height", 0)), 1080, "display/window/size/viewport_height")
	expect_eq(str(ProjectSettings.get_setting("display/window/stretch/mode", "")), "canvas_items", "display/window/stretch/mode")
	expect_eq(str(ProjectSettings.get_setting("display/window/stretch/aspect", "")), "expand", "display/window/stretch/aspect")
	expect(is_equal_approx(float(ProjectSettings.get_setting("display/window/stretch/scale", 0.0)), 1.0),
			"display/window/stretch/scale is %s, not 1." % ProjectSettings.get_setting("display/window/stretch/scale", null))
	expect_eq(int(ProjectSettings.get_setting("display/window/size/mode", -1)), DisplayServer.WINDOW_MODE_WINDOWED,
			"display/window/size/mode (0 is windowed)")
	expect(bool(ProjectSettings.get_setting("display/window/size/resizable", false)), "display/window/size/resizable is not true.")


func AC1_the_running_root_window_scales_canvas_items_from_1920_by_1080_with_expand() -> void:
	expect(root.content_scale_mode == Window.CONTENT_SCALE_MODE_CANVAS_ITEMS,
			"The root window's content_scale_mode is %d, not canvas items (%d)." % [root.content_scale_mode, Window.CONTENT_SCALE_MODE_CANVAS_ITEMS])
	expect_eq(root.content_scale_size, DESIGN_SIZE, "The root window's content_scale_size")
	expect(root.content_scale_aspect == Window.CONTENT_SCALE_ASPECT_EXPAND,
			"The root window's content_scale_aspect is %d, not expand (%d)." % [root.content_scale_aspect, Window.CONTENT_SCALE_ASPECT_EXPAND])


# --- AC-3: at 1920 x 1080 ----------------------------------------------------------------------------

func AC3_at_1920_by_1080_the_scale_is_1_the_screen_1920_by_1080_and_the_editor_window_1632_by_918_centred() -> void:
	var stage: Node = await _open_at(BIG)
	if stage == null:
		return
	_expect_scale(1.0, "at 1920 x 1080")
	_expect_screen(stage, Vector2(1920, 1080), "at 1920 x 1080")
	_expect_editor_window(stage, Vector2(1632, 918), "at 1920 x 1080")


func AC3_at_1920_by_1080_the_date_is_14_window_pixels_and_the_clock_bar_is_centred() -> void:
	var stage: Node = await _open_at(BIG)
	var bar := _unique(stage, "ClockBar") as Control
	if bar == null:
		return
	var date := bar.get_node_or_null("%DateLabel") as Label
	if date == null:
		problem("%ClockBar has no Label with the scene-unique name DateLabel.")
		return
	var size := date.label_settings.font_size if date.label_settings != null else date.get_theme_font_size("font_size")
	_expect_near(size * _on_screen_scale(date), DATE_FONT_SIZE, 0.5, "%DateLabel's font size on screen, in window pixels, at 1920 x 1080")
	_expect_near(window_rect_of(bar).get_center().x, 960.0, PX, "%ClockBar's centre, x, on screen at 1920 x 1080")


# --- AC-4: at 1152 x 648 -----------------------------------------------------------------------------

func AC4_at_1152_by_648_the_scale_is_0_6_and_the_screen_is_1920_by_1080_game_units() -> void:
	var stage: Node = await _open_at(DEFAULT_WINDOW_SIZE)
	if stage == null:
		return
	_expect_scale(0.6, "at 1152 x 648")
	_expect_screen(stage, Vector2(1920, 1080), "at 1152 x 648")


func AC4_at_1152_by_648_the_editor_window_is_1632_by_918_game_units_and_979_by_551_on_screen_centred_on_the_window() -> void:
	var stage: Node = await _open_at(DEFAULT_WINDOW_SIZE)
	var window := _unique(stage, "CodeEditorWindow") as Control
	if window == null:
		return
	_expect_editor_window(stage, Vector2(1632, 918), "at 1152 x 648")
	var on_screen := window_rect_of(window)
	_expect_near(on_screen.size.x, 979.2, PX, "%CodeEditorWindow's width on screen at 1152 x 648")
	_expect_near(on_screen.size.y, 550.8, PX, "%CodeEditorWindow's height on screen at 1152 x 648")
	_expect_near(on_screen.get_center().x, 576.0, PX, "%CodeEditorWindow's centre, x, on screen (the middle of the 1152 px window)")
	_expect_near(on_screen.get_center().y, 324.0, PX, "%CodeEditorWindow's centre, y, on screen (the middle of the 648 px window)")


func AC4_at_1152_by_648_the_clock_bar_is_0_6_as_wide_on_screen_as_at_1920_by_1080() -> void:
	var big: Node = await _open_at(BIG)
	var big_bar := _unique(big, "ClockBar") as Control
	if big_bar == null:
		return
	var width_at_big := window_rect_of(big_bar).size.x
	await _close(big)
	var stage: Node = await _open_at(DEFAULT_WINDOW_SIZE)
	var bar := _unique(stage, "ClockBar") as Control
	if bar == null:
		return
	_expect_near(window_rect_of(bar).size.x, width_at_big * 0.6, PX,
			"%%ClockBar's width on screen at 1152 x 648 (0.6 of its %.1f px at 1920 x 1080)" % width_at_big)


# --- AC-5: at 3840 x 2160 ----------------------------------------------------------------------------

func AC5_at_3840_by_2160_the_scale_is_2_the_screen_1920_by_1080_and_the_editor_window_3264_by_1836_on_screen() -> void:
	var stage: Node = await _open_at(HUGE)
	var window := _unique(stage, "CodeEditorWindow") as Control
	if window == null:
		return
	_expect_scale(2.0, "at 3840 x 2160")
	_expect_screen(stage, Vector2(1920, 1080), "at 3840 x 2160")
	var on_screen := window_rect_of(window)
	_expect_near(on_screen.size.x, 3264.0, PX, "%CodeEditorWindow's width on screen at 3840 x 2160")
	_expect_near(on_screen.size.y, 1836.0, PX, "%CodeEditorWindow's height on screen at 3840 x 2160")


# --- AC-6: other shapes (R2) -------------------------------------------------------------------------

func AC6_at_2560_by_1080_the_scale_is_1_the_screen_2560_by_1080_the_editor_window_2176_by_918_centred_and_the_clock_bar_centred() -> void:
	var stage: Node = await _open_at(WIDE)
	if stage == null:
		return
	_expect_scale(1.0, "at 2560 x 1080")
	_expect_screen(stage, Vector2(2560, 1080), "at 2560 x 1080")
	_expect_editor_window(stage, Vector2(2176, 918), "at 2560 x 1080")
	var bar := _unique(stage, "ClockBar") as Control
	if bar != null:
		_expect_near(game_rect_of(bar).get_center().x, 1280.0, PX, "%ClockBar's centre, x, in game units at 2560 x 1080")


func AC6_at_1920_by_1440_the_scale_is_1_the_screen_1920_by_1440_and_the_editor_window_1632_by_1224_centred() -> void:
	var stage: Node = await _open_at(TALL)
	if stage == null:
		return
	_expect_scale(1.0, "at 1920 x 1440")
	_expect_screen(stage, Vector2(1920, 1440), "at 1920 x 1440")
	_expect_editor_window(stage, Vector2(1632, 1224), "at 1920 x 1440")


## "At each, the editor window and the 3D view together cover the whole window: no area of the window is left undrawn."
## The 3D view is the root viewport's camera, drawn over the root's whole visible rect; the UI's screen covers it too.
func AC6_at_each_shape_the_3D_view_and_the_interface_cover_the_whole_window() -> void:
	for size: Vector2i in [WIDE, TALL]:
		var stage: Node = await _open_at(size)
		var camera := _unique(stage, "Camera") as Camera3D
		var screen := _screen(stage)
		if camera == null or screen == null:
			return
		var whole := Rect2(Vector2.ZERO, Vector2(size))
		expect(camera.get_viewport() == root, "At %s %%Camera does not draw into the root window's viewport." % [size])
		_expect_rect(root.get_final_transform() * root.get_visible_rect(), whole, "The area the 3D view is drawn over, on screen, at %s" % [size])
		_expect_rect(window_rect_of(screen), whole, "Interface/Screen on screen at %s" % [size])
		await _close(stage)


# --- AC-7: popups scale too (R2) ---------------------------------------------------------------------

func AC7_the_new_file_dialog_is_the_same_size_in_game_units_and_0_6_as_big_on_screen_at_1152_by_648_as_at_1920_by_1080() -> void:
	var big: Node = await _open_at(BIG)
	var at_big := await _new_file_dialog_size(big)
	await _close(big)
	var stage: Node = await _open_at(DEFAULT_WINDOW_SIZE)
	var at_small := await _new_file_dialog_size(stage)
	if at_big.is_empty() or at_small.is_empty():
		return
	var game_big: Vector2 = at_big["game"]
	var game_small: Vector2 = at_small["game"]
	var screen_big: Vector2 = at_big["screen"]
	var screen_small: Vector2 = at_small["screen"]
	_expect_near(game_small.x, game_big.x, PX, "The New File dialog's width in game units at 1152 x 648 (as at 1920 x 1080)")
	_expect_near(game_small.y, game_big.y, PX, "The New File dialog's height in game units at 1152 x 648 (as at 1920 x 1080)")
	_expect_near(screen_small.x, screen_big.x * 0.6, PX, "The New File dialog's width on screen at 1152 x 648 (0.6 of %.1f at 1920 x 1080)" % screen_big.x)
	_expect_near(screen_small.y, screen_big.y * 0.6, PX, "The New File dialog's height on screen at 1152 x 648 (0.6 of %.1f at 1920 x 1080)" % screen_big.y)


# --- AC-8: the camera still finds the ground ---------------------------------------------------------

## At 1152 x 648, one wheel step up at the window pixel (24, 324) zooms as spec 027 AC-23 says: Distance 144.5
## (170 x 0.85, spec 053 A4), and the ground
## point under the mouse stays under it within 0.5 m. The ground point "under the mouse" is the one under the game-unit
## point the window pixel shows (to_game), which is where the game reads the mouse.
func AC8_at_1152_by_648_a_wheel_step_left_of_the_editor_window_zooms_toward_the_ground_under_the_mouse() -> void:
	var stage: Node = await _open_at(DEFAULT_WINDOW_SIZE)
	var camera := _unique(stage, "Camera") as Camera3D
	var window := _unique(stage, "CodeEditorWindow") as Control
	if camera == null or window == null:
		return
	if window_rect_of(window).has_point(AC8_POINT):
		problem("Setup: the window pixel %s is over %%CodeEditorWindow (%s on screen)." % [AC8_POINT, window_rect_of(window)])
		return
	var grabbed: Variant = _ground_under(camera, AC8_POINT)
	if grabbed == null:
		problem("Setup: no ground point is under the window pixel %s at launch." % AC8_POINT)
		return
	_send(_motion(AC8_POINT))
	_send(_wheel_event(AC8_POINT, true))
	_send(_wheel_event(AC8_POINT, false))
	await process_frame
	_expect_near(_distance(camera), 144.5, 0.01, "Distance after one wheel step up at the window pixel %s" % AC8_POINT)
	var now: Variant = _ground_under(camera, AC8_POINT)
	if now == null:
		problem("After the wheel step, no ground point is under the window pixel %s." % AC8_POINT)
		return
	var off := (now as Vector3).distance_to(grabbed)
	expect(off <= METRES, "The ground point under the window pixel %s moved %.3f m away from it during the wheel step; at most 0.5." % [AC8_POINT, off])


# --- Helpers -------------------------------------------------------------------------------------------

## A fresh copy of the City stage, the root window resized to exactly `size`, frames let pass.
func _open_at(size: Vector2i) -> Node:
	for button: MouseButton in [MOUSE_BUTTON_LEFT, MOUSE_BUTTON_RIGHT, MOUSE_BUTTON_MIDDLE]:
		if Input.is_mouse_button_pressed(button):
			var release := InputEventMouseButton.new()
			release.button_index = button
			_send(release)
	var stage := open_city_stage()
	if stage == null:
		return null
	root.size = size
	for _i in SETTLE_FRAMES:
		await process_frame
	if root.size != size:
		problem("Setup: the root window could not be made %s (it is %s)." % [size, root.size])
	return stage


func _close(stage: Node) -> void:
	if stage != null and is_instance_valid(stage):
		if stage.get_parent() != null:
			stage.get_parent().remove_child(stage)
		stage.free()
	await process_frame


func _unique(stage: Node, node_name: String) -> Node:
	if stage == null:
		return null
	var node := stage.get_node_or_null("%" + node_name)
	if node == null:
		problem("The City stage has no node with the scene-unique name %s." % node_name)
	return node


func _screen(stage: Node) -> Control:
	if stage == null:
		return null
	var screen := stage.get_node_or_null("Interface/Screen") as Control
	if screen == null:
		problem("The City stage has no Control at Interface/Screen.")
	return screen


## How much the canvas is scaled on the window's pixels: the root's final transform (the stretch) and its canvas transform.
func _expect_scale(wanted: float, when: String) -> void:
	var scale := (root.get_final_transform() * root.canvas_transform).get_scale()
	if absf(scale.x - wanted) > SCALE_TOLERANCE or absf(scale.y - wanted) > SCALE_TOLERANCE:
		problem("The canvas transform's scale %s is %s; expected %s (within 0.001)." % [when, scale, wanted])


func _expect_screen(stage: Node, wanted: Vector2, when: String) -> void:
	var screen := _screen(stage)
	if screen == null:
		return
	var size := game_rect_of(screen).size
	_expect_near(size.x, wanted.x, PX, "Interface/Screen's width in game units %s" % when)
	_expect_near(size.y, wanted.y, PX, "Interface/Screen's height in game units %s" % when)


## The editor window is `wanted` in game units and centred on the screen.
func _expect_editor_window(stage: Node, wanted: Vector2, when: String) -> void:
	var window := _unique(stage, "CodeEditorWindow") as Control
	var screen := _screen(stage)
	if window == null or screen == null:
		return
	var rect := game_rect_of(window)
	var area := game_rect_of(screen)
	_expect_near(rect.size.x, wanted.x, PX, "%%CodeEditorWindow's width in game units %s" % when)
	_expect_near(rect.size.y, wanted.y, PX, "%%CodeEditorWindow's height in game units %s" % when)
	_expect_near(rect.get_center().x, area.get_center().x, PX, "%%CodeEditorWindow's centre, x, in game units %s (the screen's centre)" % when)
	_expect_near(rect.get_center().y, area.get_center().y, PX, "%%CodeEditorWindow's centre, y, in game units %s (the screen's centre)" % when)


func _expect_rect(actual: Rect2, wanted: Rect2, what: String) -> void:
	if actual.position.distance_to(wanted.position) > PX or absf(actual.size.x - wanted.size.x) > PX or absf(actual.size.y - wanted.size.y) > PX:
		problem("%s is %s; expected %s (within 1 px)." % [what, actual, wanted])


func _expect_near(actual: float, expected: float, tolerance: float, what: String) -> void:
	if absf(actual - expected) > tolerance:
		problem("%s: expected %.3f (within %s), got %.3f." % [what, expected, tolerance, actual])


func _on_screen_scale(item: CanvasItem) -> float:
	return (root.get_final_transform() * item.get_global_transform_with_canvas()).get_scale().y


## Opens the New File dialog through %FilesMenu (spec 008), reads its size in game units (its own size, in its embedder's
## coordinates) and on screen (through the stretch), and cancels it. Empty, with the problem reported, if it cannot be opened.
func _new_file_dialog_size(stage: Node) -> Dictionary:
	var window := _unique(stage, "CodeEditorWindow")
	if window == null:
		return {}
	var editor := window.get_node_or_null("%CodeEditor")
	var menu: PopupMenu = null
	var dialog: ConfirmationDialog = null
	if editor != null:
		menu = editor.get_node_or_null("%FilesMenu") as PopupMenu
		dialog = editor.get_node_or_null("%NewFileDialog") as ConfirmationDialog
	if menu == null or dialog == null or menu.item_count < 1:
		problem("The code editor has no %FilesMenu with an entry, or no %NewFileDialog.")
		return {}
	menu.id_pressed.emit(menu.get_item_id(0))
	for _i in SETTLE_FRAMES:
		await process_frame
	if not dialog.visible:
		problem("Setup: %NewFileDialog is not open after choosing New File (%FilesMenu's id_pressed).")
		return {}
	var game := Vector2(dialog.size)
	var stretch := dialog.get_parent().get_viewport().get_final_transform().get_scale()
	var result := {"game": game, "screen": game * stretch}
	dialog.canceled.emit()
	return result


func _send(event: InputEvent) -> void:
	Input.parse_input_event(event)
	Input.flush_buffered_events()


func _motion(at: Vector2) -> InputEventMouseMotion:
	var event := InputEventMouseMotion.new()
	event.position = at
	event.global_position = at
	return event


func _wheel_event(at: Vector2, pressed: bool) -> InputEventMouseButton:
	var event := InputEventMouseButton.new()
	event.button_index = MOUSE_BUTTON_WHEEL_UP
	event.pressed = pressed
	event.position = at
	event.global_position = at
	event.factor = 1.0
	return event


## The ground point (y = 0) under a window pixel, through the game-unit point it shows; null when the ray misses the ground.
func _ground_under(camera: Camera3D, window_point: Vector2) -> Variant:
	var at := to_game(window_point)
	var origin := camera.project_ray_origin(at)
	var normal := camera.project_ray_normal(at)
	if absf(normal.y) < 0.000001:
		return null
	var t := -origin.y / normal.y
	if t <= 0.0:
		return null
	return origin + normal * t


## Spec 027 C1: the camera's distance to its focus, read from %Camera alone (as spec027_city_stage_and_camera.gd does).
func _distance(camera: Camera3D) -> float:
	var forward := -camera.global_transform.basis.z.normalized()
	var sine := -forward.y
	return camera.global_position.y / sine if absf(sine) > 0.000001 else INF
