extends "res://tests/godot/checks.gd"
## Spec 028 - Moving the code editor window by its title bar. The [Scriptable] criteria AC-1 to AC-8, plus the parts of
## AC-9 [Look] and AC-12 [Review] that a running game can show (M7: the clock bar stays in front of a window dragged
## under it; the drag comes with the editor window scene itself, outside either stage).
##
## As the spec says:
## - every check builds its own copy of CityStage.tscn (or Sandbox.tscn for AC-8), laid out at 1152 x 648;
## - presses, motions and releases are sent the way real ones arrive: through Input.parse_input_event and
##   Input.flush_buffered_events, which update the Input singleton and deliver the event to the window (its GUI, _input
##   and _unhandled_input). A motion carries the buttons held (button_mask) and its relative motion from the last one;
## - "start" is the window's centred top-left, (144, 81); "a title-bar point" is 200 right of the window's left edge and
##   14 below its top; positions are compared within 1;
## - spec 029 ("Changes to earlier specs", spec 028): the copy is still laid out in a 1152 x 648 window, which holds a
##   screen of 1920 x 1080 game units drawn at 0.6. Every position and motion of these checks is in game units (M1's mouse
##   positions are game units); each event is sent at the window pixel where that game-unit point is drawn (to_window), as
##   a real mouse event arrives. The resizes of AC-6 and AC-13 go to 2560 x 1080 (a screen of 2560 x 1080 game units),
##   since two 16:9 windows now give the same screen;
## - positions are in "the screen's" coordinates: the Control that holds the window (`Interface/Screen` on the City stage,
##   the sandbox root on the sandbox), read as the window's global position minus the screen's.
##
## Unlike most check scripts, the checks here let real frames pass (`await process_frame`): after every press, motion and
## release, and after a resize, a frame runs before anything is read. That leaves the game agent free to place the window
## in an input handler, a resize handler or the next frame. So this script runs its checks with `await` (_run_all below),
## as spec014_window_fit.gd does; it resets the root window's size and minimum size after every check.
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec028_move_editor_window.gd

const EDITOR_WINDOW_SCENE := "res://UI/EditorWindow/EditorWindow.tscn"

## The screen in game units in any 16:9 window (spec 029), and the window's centred top-left and size on it (spec 011 W2:
## 85 % of the screen, centred): (144, 81), 1632 x 918.
const SCREEN := Vector2(1920, 1080)
const START := SCREEN * 0.075
const START_SIZE := SCREEN * 0.85
## "A title-bar point": from the window's top-left.
const GRAB := Vector2(200, 14)
## AC-1's drag, in two motions of STEP.
const STEP := Vector2(-25, 15)
const DRAGGED := Vector2(-50, 30)
## M2: the title bar's height and the width that stays inside the screen on each side.
const TITLE_BAR_HEIGHT := 28.0
const GRASP := 80.0
## Spec 029: the resize of AC-6 and AC-13. Its screen is 2560 x 1080 game units; the window 2176 x 918, centred at (192, 81).
const WIDE := Vector2i(2560, 1080)
const WIDE_SCREEN := Vector2(2560, 1080)
## The window size AC-6's third case goes back to: a 16:9 window, a screen of 1920 x 1080.
const BIG := Vector2i(1920, 1080)
const PX := 1.0
## Frames let pass after opening a copy or resizing the window, so anchors and containers are laid out.
const SETTLE_FRAMES := 3

const BUTTONS_USED: Array[MouseButton] = [MOUSE_BUTTON_LEFT, MOUSE_BUTTON_RIGHT, MOUSE_BUTTON_MIDDLE]
const KEYS_USED: Array[Key] = [KEY_TAB]

## Where the last mouse event put the mouse, in game units and in window pixels, and the buttons held, so every event
## carries what a real one would.
var _mouse := Vector2.ZERO
var _mouse_px := Vector2.ZERO
var _mask := 0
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

		await _release_everything()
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


# --- AC-1: a drag moves the window (M1, M4) -------------------------------------------------------

func AC1_a_left_drag_on_the_title_bar_moves_the_window_by_the_mouse_motion_on_every_motion() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	var press := START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + STEP)
	_expect_top_left(copy, window, START + STEP, "after the first motion of (-25, +15)")
	_expect_size(window, START_SIZE, "after the first motion")
	await _move_to(press + DRAGGED)
	_expect_top_left(copy, window, START + DRAGGED, "after the second motion of (-25, +15)")
	_expect_size(window, START_SIZE, "after the second motion")
	await _release(MOUSE_BUTTON_LEFT)
	_expect_top_left(copy, window, START + DRAGGED, "after the release")


func AC1_M4_after_the_drag_the_size_the_focus_and_the_code_are_unchanged() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	var code := _code_input(copy)
	if window == null or code == null or not _starts_centred(copy, window):
		return
	if not await _focus(code):
		return
	code.text = "import Housing\nHousing.expand()"
	var text := code.text
	await _drag_title_bar(window, [STEP, DRAGGED])
	if not _moved_to(copy, window, START + DRAGGED, "a left drag of (-50, +30) in two motions on the title bar"):
		return
	_expect_size(window, START_SIZE, "after the drag")
	expect(code.has_focus(), "After the drag, %%CodeInput lost the keyboard focus (the focus is on %s)." % [root.gui_get_focus_owner()])
	expect_eq(code.text, text, "%CodeInput's text after the drag")


# --- AC-2: limits (M2) ----------------------------------------------------------------------------

func AC2_dragged_far_up_the_window_top_stops_at_0() -> void:
	await _expect_limit(Vector2(0, -500), Vector2(START.x, 0.0), "(0, -500): the top is 0, the left unchanged")


func AC2_dragged_far_down_the_window_top_stops_at_1052_so_the_title_bar_stays_on_screen() -> void:
	await _expect_limit(Vector2(0, 2000), Vector2(START.x, SCREEN.y - TITLE_BAR_HEIGHT), "(0, +2000): the top is 1080 - 28 = 1052")


func AC2_dragged_far_right_the_window_left_stops_at_1840() -> void:
	await _expect_limit(Vector2(2000, 0), Vector2(SCREEN.x - GRASP, START.y), "(+2000, 0): the left is 1920 - 80 = 1840")


func AC2_dragged_far_left_the_window_right_edge_stops_at_80() -> void:
	await _expect_limit(Vector2(-2000, 0), Vector2(GRASP - START_SIZE.x, START.y), "(-2000, 0): the right edge is 80, so the left is 80 - 1632")


# --- AC-3: the grab point comes back (M2) ---------------------------------------------------------

func AC3_after_stopping_at_the_top_the_window_comes_back_under_the_grab_point() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	var press := START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + Vector2(0, -500))
	if not _moved_to(copy, window, Vector2(START.x, 0.0), "a left drag of (0, -500) on the title bar"):
		return
	await _move_to(press)
	_expect_top_left(copy, window, START, "after the mouse came back to the press point")
	await _release(MOUSE_BUTTON_LEFT)


# --- AC-4: what does not drag (M3) ----------------------------------------------------------------
# Every check here first does what must not move the window, then, on the same copy, a left drag of (-50, +30) on the
# title bar, which must move it: a window that never moves would pass the first half for the wrong reason.

func AC4_a_left_press_in_the_middle_of_the_code_area_and_a_motion_leave_the_window() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	var code := _code_input(copy)
	if window == null or code == null or not _starts_centred(copy, window):
		return
	var at := _rect_in_screen(copy, code).get_center()
	await _press(at, MOUSE_BUTTON_LEFT)
	await _move_to(at + DRAGGED)
	await _release(MOUSE_BUTTON_LEFT)
	_expect_top_left(copy, window, START, "after a left press in the middle of %CodeInput, a motion of (-50, +30) and a release")
	await _title_bar_still_drags(copy, window)


func AC4_a_left_press_on_each_of_the_three_dots_and_a_motion_leave_the_window() -> void:
	for dot: String in ["CloseDot", "MinimizeDot", "ZoomDot"]:
		var copy: Node = await _open_city()
		var window := _window(copy)
		if window == null or not _starts_centred(copy, window):
			return
		var node := window.get_node_or_null("%" + dot) as Control
		if node == null:
			problem("%%CodeEditorWindow has no Control with the scene-unique name %s." % dot)
			_close(copy)
			continue
		var at := _rect_in_screen(copy, node).get_center()
		await _press(at, MOUSE_BUTTON_LEFT)
		await _move_to(at + DRAGGED)
		await _release(MOUSE_BUTTON_LEFT)
		_expect_top_left(copy, window, START, "after a left press on the centre of %%%s, a motion of (-50, +30) and a release" % dot)
		await _title_bar_still_drags(copy, window)
		_close(copy)


func AC4_a_right_or_a_middle_press_on_the_title_bar_and_a_motion_leave_the_window() -> void:
	for row: Array in [[MOUSE_BUTTON_RIGHT, "right"], [MOUSE_BUTTON_MIDDLE, "middle"]]:
		var copy: Node = await _open_city()
		var window := _window(copy)
		if window == null or not _starts_centred(copy, window):
			return
		var press := START + GRAB
		await _press(press, row[0])
		await _move_to(press + DRAGGED)
		await _release(row[0])
		_expect_top_left(copy, window, START, "after a %s press at a title-bar point, a motion of (-50, +30) and a release" % row[1])
		await _title_bar_still_drags(copy, window)
		_close(copy)


## M3: "there is still no double-click action on the title bar."
func AC4_M3_a_double_click_on_the_title_bar_leaves_the_window_where_and_as_big_as_it_was() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	var press := START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _release(MOUSE_BUTTON_LEFT)
	await _press(press, MOUSE_BUTTON_LEFT, true)
	await _release(MOUSE_BUTTON_LEFT)
	_expect_top_left(copy, window, START, "after a double click at a title-bar point")
	_expect_size(window, START_SIZE, "after a double click at a title-bar point")
	await _title_bar_still_drags(copy, window)


func AC4_after_the_release_a_further_motion_leaves_the_window_where_the_drag_left_it() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	await _drag_title_bar(window, [STEP, DRAGGED])
	if not _moved_to(copy, window, START + DRAGGED, "a left drag of (-50, +30) in two motions on the title bar"):
		return
	await _move_to(_mouse + Vector2(100, 100))
	_expect_top_left(copy, window, START + DRAGGED, "after the release and a further motion of (+100, +100) with no button held")


# --- AC-5: camera and city (M4) -------------------------------------------------------------------

func AC5_a_title_bar_drag_leaves_the_camera_and_the_code_area_keeps_the_focus() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	var code := _code_input(copy)
	var camera: Camera3D = null
	if copy != null:
		camera = copy.get_node_or_null("%Camera") as Camera3D
	if window == null or code == null or not _starts_centred(copy, window):
		return
	if camera == null:
		problem("The City stage has no Camera3D with the scene-unique name Camera.")
		return
	if not await _focus(code):
		return
	var before := camera.global_transform
	await _drag_title_bar(window, [STEP, DRAGGED])
	if not _moved_to(copy, window, START + DRAGGED, "a left drag of (-50, +30) in two motions on the title bar"):
		return
	var now := camera.global_transform
	var moved := now.origin.distance_to(before.origin)
	var turned := rad_to_deg((-now.basis.z).angle_to(-before.basis.z))
	expect(moved <= 0.01 and turned <= 0.01 and now.basis.is_equal_approx(before.basis),
			"%%Camera changed during a title-bar drag: it moved %.3f m and turned %.3f degrees." % [moved, turned])
	expect(code.has_focus(), "After a title-bar drag, %%CodeInput lost the keyboard focus (the focus is on %s): the press was taken as a click on the city." % [root.gui_get_focus_owner()])


# --- AC-6: resizing the game window (M5) ----------------------------------------------------------

## Spec 014 AC-3 on the City stage. This holds before the implementation too: it guards M5's first bullet. Spec 029: at
## 2560 x 1080 the window is 2176 x 918 at (192, 81).
func AC6_a_window_never_dragged_stays_centred_at_85_percent_when_the_game_window_grows_to_2560_by_1080() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	await _resize(WIDE)
	_expect_top_left(copy, window, WIDE_SCREEN * 0.075, "at 2560 x 1080, never dragged (centred)")
	_expect_size(window, WIDE_SCREEN * 0.85, "at 2560 x 1080, never dragged")


func AC6_a_dragged_window_keeps_its_top_left_and_takes_85_percent_when_the_game_window_grows_to_2560_by_1080() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	await _drag_title_bar(window, [STEP, DRAGGED])
	if not _moved_to(copy, window, START + DRAGGED, "a left drag of (-50, +30) in two motions on the title bar"):
		return
	await _resize(WIDE)
	_expect_top_left(copy, window, START + DRAGGED, "after the game window grew to 2560 x 1080 (dragged, so not re-centred: (94, 111))")
	_expect_size(window, WIDE_SCREEN * 0.85, "after the game window grew to 2560 x 1080 (85 % of its screen)")


func AC6_a_window_dragged_to_the_right_limit_at_2560_by_1080_is_clamped_to_1840_when_the_game_window_goes_back_to_1920_by_1080() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	await _resize(WIDE)
	var big_start := WIDE_SCREEN * 0.075
	if _top_left(copy, window).distance_to(big_start) > PX:
		problem("Setup: at 2560 x 1080 the window's top-left is %s, not the centred %s." % [_top_left(copy, window), big_start])
		return
	await _press(big_start + GRAB, MOUSE_BUTTON_LEFT)
	await _move_to(big_start + GRAB + Vector2(3000, 0))
	await _release(MOUSE_BUTTON_LEFT)
	if not _moved_to(copy, window, Vector2(WIDE_SCREEN.x - GRASP, big_start.y), "a left drag of (+3000, 0) on the title bar at 2560 x 1080 (to the right limit, left 2480)"):
		return
	await _resize(BIG)
	var at := _top_left(copy, window)
	_expect_px(at.x, SCREEN.x - GRASP, "%CodeEditorWindow's left after the game window went back to 1920 x 1080 (clamped by M2: 1840)")
	_expect_px(at.y, big_start.y, "%CodeEditorWindow's top after the game window went back to 1920 x 1080 (within the limits, so kept)")
	_expect_size(window, START_SIZE, "after the game window went back to 1920 x 1080")


# --- AC-7: hiding keeps the place (M6) ------------------------------------------------------------

func AC7_ctrl_tab_twice_shows_the_dragged_window_where_it_was_left() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	await _drag_title_bar(window, [STEP, DRAGGED])
	if not _moved_to(copy, window, START + DRAGGED, "a left drag of (-50, +30) in two motions on the title bar"):
		return
	await _ctrl_tab()
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	await _ctrl_tab()
	expect(window.visible, "After a second Ctrl+Tab, %CodeEditorWindow is still hidden.")
	_expect_top_left(copy, window, START + DRAGGED, "after Ctrl+Tab twice")
	_expect_size(window, START_SIZE, "after Ctrl+Tab twice")


## M6: "The position is not remembered between launches: at every launch the window starts centred." A new copy of the
## stage stands for a new launch: nothing of the dragged copy may carry over.
func AC7_M6_a_new_copy_of_the_stage_starts_centred_after_another_copy_was_dragged() -> void:
	var first: Node = await _open_city()
	var dragged := _window(first)
	if dragged == null or not _starts_centred(first, dragged):
		return
	await _drag_title_bar(dragged, [STEP, DRAGGED])
	if not _moved_to(first, dragged, START + DRAGGED, "a left drag of (-50, +30) in two motions on the title bar"):
		return
	_close(first)
	var second: Node = await _open_city()
	var window := _window(second)
	if window == null:
		return
	_expect_top_left(second, window, START, "in a new copy of the stage, after another copy's window was dragged")
	_expect_size(window, START_SIZE, "in a new copy of the stage")


# --- AC-8: the sandbox -------------------------------------------------------------------------------

func AC8_on_the_sandbox_a_title_bar_drag_moves_the_window_as_in_AC1() -> void:
	var copy: Node = await _open_sandbox()
	var window := _window(copy)
	var code := _code_input(copy)
	if window == null or code == null or not _starts_centred(copy, window):
		return
	if not await _focus(code):
		return
	var text := code.text
	var press := START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + STEP)
	_expect_top_left(copy, window, START + STEP, "on the sandbox, after the first motion of (-25, +15)")
	await _move_to(press + DRAGGED)
	_expect_top_left(copy, window, START + DRAGGED, "on the sandbox, after the second motion of (-25, +15)")
	await _release(MOUSE_BUTTON_LEFT)
	_expect_top_left(copy, window, START + DRAGGED, "on the sandbox, after the release")
	_expect_size(window, START_SIZE, "on the sandbox, after the drag")
	expect(code.has_focus(), "On the sandbox, after the drag, %%CodeInput lost the keyboard focus (the focus is on %s)." % [root.gui_get_focus_owner()])
	expect_eq(code.text, text, "On the sandbox, %CodeInput's text after the drag")


func AC8_on_the_sandbox_dragged_far_up_the_window_top_stops_at_0() -> void:
	var copy: Node = await _open_sandbox()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	await _press(START + GRAB, MOUSE_BUTTON_LEFT)
	await _move_to(START + GRAB + Vector2(0, -500))
	await _release(MOUSE_BUTTON_LEFT)
	_expect_top_left(copy, window, Vector2(START.x, 0.0), "on the sandbox, after a title-bar drag by (0, -500) (the top must be 0)")


# --- AC-9 [Look], the part a running game shows: draw order (M7) -------------------------------------

## M7 / AC-9: "Drag it to the top: the clock bar stays in front of it and its buttons still work." A real click on the
## centre of %PauseButton, with the window dragged under the clock bar, pauses the clock: %ClockBar.Advance(100) (ten
## months at 1x) then leaves %DateLabel as it was.
func AC9_M7_with_the_window_dragged_under_the_clock_bar_a_click_on_pause_still_pauses_the_clock() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	var bar := copy.get_node_or_null("%ClockBar") as Control
	if bar == null or not bar.has_method("Advance"):
		problem("The City stage has no %ClockBar with a method Advance(realSeconds).")
		return
	var pause := bar.get_node_or_null("%PauseButton") as Button
	var date := bar.get_node_or_null("%DateLabel") as Label
	if pause == null or date == null:
		problem("%ClockBar has no Button PauseButton or no Label DateLabel.")
		return
	await _press(START + GRAB, MOUSE_BUTTON_LEFT)
	await _move_to(START + GRAB + Vector2(0, -500))
	await _release(MOUSE_BUTTON_LEFT)
	if not _moved_to(copy, window, Vector2(START.x, 0.0), "a left drag of (0, -500) on the title bar"):
		return
	var centre := _rect_in_screen(copy, pause).get_center()
	if not _rect_in_screen(copy, window).has_point(centre):
		problem("Setup: with the window's top at 0, %%PauseButton's centre %s is not over the window." % centre)
		return
	var before := date.text
	await _press(centre, MOUSE_BUTTON_LEFT)
	await _release(MOUSE_BUTTON_LEFT)
	bar.call("Advance", 100.0)
	expect_eq(date.text, before, "%DateLabel after clicking %PauseButton (over the dragged window) and %ClockBar.Advance(100)")


# --- AC-12 [Review], the part a running game shows: the drag is the window's own ----------------------

## "The drag lives in the editor window component (game/UI/EditorWindow/), not in either stage." The editor window scene
## on its own, placed in a plain Control that fills the window, as the stages place it (85 %, centred), with no stage around it,
## moves when its title bar is dragged.
func AC12_the_editor_window_scene_on_its_own_in_a_plain_screen_moves_when_its_title_bar_is_dragged() -> void:
	await _release_everything()
	if not ResourceLoader.exists(EDITOR_WINDOW_SCENE):
		problem("%s does not exist." % EDITOR_WINDOW_SCENE)
		return
	var window := (load(EDITOR_WINDOW_SCENE) as PackedScene).instantiate() as Control
	if window == null:
		problem("The root of %s is not a Control." % EDITOR_WINDOW_SCENE)
		return
	for node in window.find_children("*", "", true, false):
		if node.scene_file_path == CODE_EDITOR_SCENE:
			use_own_save_folder(node)
	var screen := Control.new()
	screen.name = "PlainScreen"
	screen.mouse_filter = Control.MOUSE_FILTER_IGNORE
	screen.set_anchors_preset(Control.PRESET_FULL_RECT)
	window.anchor_left = 0.075
	window.anchor_top = 0.075
	window.anchor_right = 0.925
	window.anchor_bottom = 0.925
	window.offset_left = 0
	window.offset_top = 0
	window.offset_right = 0
	window.offset_bottom = 0
	screen.add_child(window)
	use_default_window_size()
	root.add_child(screen)
	await _frames(SETTLE_FRAMES)
	if not _starts_centred(screen, window):
		return
	await _drag_title_bar(window, [STEP, DRAGGED])
	_expect_top_left(screen, window, START + DRAGGED, "after a left drag of (-50, +30) on the title bar, with no stage around the window")


# --- Added after RED: M8 (AC-13 to AC-16) ------------------------------------------------------------

## M8 "Resizing during a drag", which no criterion spells out (named as AC-6's, the resizing criterion, after spec 009's
## AC<n>_E<k> habit). Pressed at 1152 x 648 and dragged by (+2000, 0) to the right limit (left 1840), the game window
## grows to 2560 x 1080 with the button held: the drag carries on from the press, so a motion to press + (+1000, 0) puts
## the left at start + 1000 = 1144 (inside the new limit 2480), not at 1840 + anything.
func AC6_M8_a_resize_during_a_drag_lets_the_drag_carry_on_from_the_press_with_the_new_limits() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	var press := START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + Vector2(2000, 0))
	if not _moved_to(copy, window, Vector2(SCREEN.x - GRASP, START.y), "a left drag of (+2000, 0) on the title bar at 1152 x 648 (to the right limit)"):
		return
	await _resize(WIDE)
	_expect_top_left(copy, window, Vector2(SCREEN.x - GRASP, START.y), "right after the game window grew to 2560 x 1080 during the drag (M5: dragged, so kept)")
	await _move_to(press + Vector2(1000, 0))
	_expect_top_left(copy, window, START + Vector2(1000, 0), "after a motion to the press point + (+1000, 0) at 2560 x 1080, the drag still held (worked out from the press, clamped by the new limits)")
	_expect_size(window, WIDE_SCREEN * 0.85, "during the drag at 2560 x 1080")
	await _release(MOUSE_BUTTON_LEFT)


## AC-13, first case: a press and release with no motion is not a drag, so the window is still centred after a resize.
## Like the AC-4 checks, it ends with a title-bar drag on the same copy that must move the window: a window that can
## never be dragged would pass the first half for the wrong reason.
func AC13_a_press_and_release_with_no_motion_is_not_a_drag_so_a_resize_to_2560_by_1080_centres_the_window() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	await _press(START + GRAB, MOUSE_BUTTON_LEFT)
	await _release(MOUSE_BUTTON_LEFT)
	await _resize(WIDE)
	_expect_top_left(copy, window, WIDE_SCREEN * 0.075, "at 2560 x 1080 after a press and release on the title bar with no motion (not dragged: centred at (192, 81))")
	_expect_size(window, WIDE_SCREEN * 0.85, "at 2560 x 1080 after a press and release with no motion")
	await _title_bar_still_drags(copy, window)


## AC-13, second case: a drag that moves the window and brings it back to the start counts as dragged.
func AC13_a_drag_that_comes_back_to_the_start_counts_so_a_resize_to_2560_by_1080_keeps_the_top_left() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	var press := START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + DRAGGED)
	if not _moved_to(copy, window, START + DRAGGED, "a left press at a title-bar point and a motion of (-50, +30)"):
		await _release(MOUSE_BUTTON_LEFT)
		return
	await _move_to(press)
	await _release(MOUSE_BUTTON_LEFT)
	if not _moved_to(copy, window, START, "the mouse coming back to the press point and the release"):
		return
	await _resize(WIDE)
	_expect_top_left(copy, window, START, "at 2560 x 1080 after a drag that came back to the start (dragged: not re-centred, still (144, 81))")
	_expect_size(window, WIDE_SCREEN * 0.85, "at 2560 x 1080 after a drag that came back to the start")


func AC14_ctrl_tab_during_a_drag_ends_it_and_after_showing_a_held_button_motion_does_not_move_the_window() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	var press := START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + DRAGGED)
	if not _moved_to(copy, window, START + DRAGGED, "a left press at a title-bar point and a motion of (-50, +30)"):
		return
	await _ctrl_tab()
	if window.visible:
		problem("Ctrl+Tab during the drag (left button still held) did not hide %CodeEditorWindow.")
		return
	await _ctrl_tab()
	if not window.visible:
		problem("A second Ctrl+Tab (left button still held) did not show %CodeEditorWindow again.")
		return
	_expect_top_left(copy, window, START + DRAGGED, "shown again by the second Ctrl+Tab, the left button still held")
	await _move_to(_mouse + Vector2(100, 100))
	_expect_top_left(copy, window, START + DRAGGED, "after a further motion of (+100, +100) with the left button still marked as held (Ctrl+Tab ended the drag)")


func AC15_a_title_bar_drag_closes_the_suggestion_list_and_its_description_and_the_code_area_keeps_the_focus() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	var code := _code_input(copy)
	if window == null or code == null or not _starts_centred(copy, window):
		return
	var box: Control = null
	var editor := window.get_node_or_null("%CodeEditor")
	if editor != null:
		box = editor.get_node_or_null("%CompletionDescription") as Control
	if box == null:
		problem("The code editor has no Control with the scene-unique name CompletionDescription.")
		return
	if not await _focus(code):
		return
	code.text = "import Housing\nHou"
	code.set_caret_line(1)
	code.set_caret_column(3)
	code.request_code_completion(true)
	_refresh_description(box)
	if code.get_code_completion_selected_index() < 0:
		problem("Setup: with `Hou` typed on line 2 and suggestions asked for, the suggestion list is not open.")
		return
	if not box.is_visible_in_tree():
		problem("Setup: with the suggestion list open for `Hou`, %CompletionDescription is not shown after Refresh().")
		return
	var press := START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + DRAGGED)
	if not _moved_to(copy, window, START + DRAGGED, "a left press at a title-bar point and a motion of (-50, +30)"):
		await _release(MOUSE_BUTTON_LEFT)
		return
	_refresh_description(box)
	expect(code.get_code_completion_selected_index() < 0, "After a title-bar drag, the suggestion list is still open.")
	expect(not box.is_visible_in_tree(), "After a title-bar drag, %CompletionDescription is still shown (after Refresh()).")
	expect(code.has_focus(), "After a title-bar drag with the suggestions open, %%CodeInput lost the keyboard focus (the focus is on %s)." % [root.gui_get_focus_owner()])
	await _release(MOUSE_BUTTON_LEFT)


func AC16_a_left_press_midway_between_the_close_and_minimise_dots_starts_a_drag() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	var close := window.get_node_or_null("%CloseDot") as Control
	var minimise := window.get_node_or_null("%MinimizeDot") as Control
	if close == null or minimise == null:
		problem("%CodeEditorWindow has no Control CloseDot or MinimizeDot.")
		return
	var close_rect := _rect_in_screen(copy, close)
	var minimise_rect := _rect_in_screen(copy, minimise)
	var at := Vector2((close_rect.end.x + minimise_rect.position.x) / 2.0,
			(close_rect.get_center().y + minimise_rect.get_center().y) / 2.0)
	if close_rect.has_point(at) or minimise_rect.has_point(at):
		problem("Setup: the point midway between %%CloseDot's right edge (%.1f) and %%MinimizeDot's left edge (%.1f) is on a dot: there is no gap between them."
				% [close_rect.end.x, minimise_rect.position.x])
		return
	await _press(at, MOUSE_BUTTON_LEFT)
	await _move_to(at + DRAGGED)
	_expect_top_left(copy, window, START + DRAGGED, "after a left press at %s (midway between %%CloseDot and %%MinimizeDot) and a motion of (-50, +30)" % at)
	await _release(MOUSE_BUTTON_LEFT)


## AC-17 (M8 "The player's spot"), with spec 029's numbers (its "Changes to earlier specs": 2560 x 1080 for the
## criterion's 1920 x 1080, 1920 x 1080 for its 1152 x 648). The window remembers where the player's last drag left it;
## every resize shows it there, clamped for the new screen, so it moves back toward that spot when the screen grows again.
## A new drag starts from where the window is shown and its release sets the new spot.
func AC17_the_players_spot_comes_back_when_the_screen_grows_again_and_a_new_drag_sets_a_new_spot() -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	await _resize(WIDE)
	var wide_start := WIDE_SCREEN * 0.075
	if _top_left(copy, window).distance_to(wide_start) > PX:
		problem("Setup: at 2560 x 1080 the window's top-left is %s, not the centred %s." % [_top_left(copy, window), wide_start])
		return
	await _press(wide_start + GRAB, MOUSE_BUTTON_LEFT)
	await _move_to(wide_start + GRAB + Vector2(3000, 0))
	await _release(MOUSE_BUTTON_LEFT)
	if not _moved_to(copy, window, Vector2(WIDE_SCREEN.x - GRASP, wide_start.y), "a left drag of (+3000, 0) on the title bar at 2560 x 1080 (to the right limit, left 2480)"):
		return
	await _resize(BIG)
	_expect_px(_top_left(copy, window).x, SCREEN.x - GRASP, "%CodeEditorWindow's left after the game window went to 1920 x 1080 (clamped: 1840)")
	await _resize(WIDE)
	_expect_px(_top_left(copy, window).x, WIDE_SCREEN.x - GRASP, "%CodeEditorWindow's left after the game window went back to 2560 x 1080 (the player's spot again: 2480)")
	await _resize(BIG)
	if absf(_top_left(copy, window).x - (SCREEN.x - GRASP)) > PX:
		problem("Setup: at 1920 x 1080 again the window's left is %.1f, not 1840." % _top_left(copy, window).x)
		return
	await _drag_title_bar(window, [Vector2(-10, 0)])
	_expect_px(_top_left(copy, window).x, SCREEN.x - GRASP - 10.0, "%CodeEditorWindow's left after a title-bar drag of (-10, 0) at 1920 x 1080 (from where it is shown: 1830)")
	await _resize(WIDE)
	_expect_px(_top_left(copy, window).x, SCREEN.x - GRASP - 10.0, "%CodeEditorWindow's left after the game window went to 2560 x 1080 (the new spot, 1830, is kept)")
	_expect_px(_top_left(copy, window).y, wide_start.y, "%CodeEditorWindow's top at the end (never moved vertically: 81)")


## Spec 009: the description box follows the list when it is refreshed.
func _refresh_description(box: Control) -> void:
	if box.has_method("Refresh"):
		box.call("Refresh")


# --- Opening copies ----------------------------------------------------------------------------------

func _open_city() -> Node:
	await _release_everything()
	var stage := open_city_stage()
	if stage == null:
		return null
	await _frames(SETTLE_FRAMES)
	return stage


func _open_sandbox() -> Node:
	await _release_everything()
	var sandbox := open_sandbox()
	if sandbox == null:
		return null
	await _frames(SETTLE_FRAMES)
	return sandbox


## Takes a copy out of the tree and frees it at once, so the next copy is the only one that gets input.
func _close(copy: Node) -> void:
	if copy != null and is_instance_valid(copy):
		if copy.get_parent() != null:
			copy.get_parent().remove_child(copy)
		copy.free()


func _window(copy: Node) -> Control:
	if copy == null:
		return null
	var node := copy.get_node_or_null("%CodeEditorWindow")
	if node == null or not node is Control:
		problem("The copy has no Control with the scene-unique name CodeEditorWindow.")
		return null
	return node as Control


func _code_input(copy: Node) -> CodeEdit:
	var window := _window(copy)
	if window == null:
		return null
	var editor := window.get_node_or_null("%CodeEditor")
	var code: CodeEdit = null
	if editor != null:
		code = editor.get_node_or_null("%CodeInput") as CodeEdit
	if code == null:
		problem("%CodeEditorWindow has no %CodeEditor with a CodeEdit named CodeInput.")
	return code


## "The screen": the Control that holds the editor window and fills the game's UI area. `Interface/Screen` on the City
## stage, the sandbox root on the sandbox, the plain Control of AC-12.
func _screen(copy: Node) -> Control:
	if copy == null:
		return null
	if copy.has_node("Interface/Screen"):
		return copy.get_node("Interface/Screen") as Control
	return copy as Control


func _focus(code: CodeEdit) -> bool:
	if not code.has_focus():
		code.grab_focus()
	await process_frame
	if not code.has_focus():
		problem("Setup: %CodeInput cannot take keyboard focus.")
		return false
	return true


func _resize(size: Vector2i) -> void:
	root.size = size
	await _frames(SETTLE_FRAMES)
	if root.size != size:
		problem("Setup: the root window could not be made %s (it is %s)." % [size, root.size])


func _frames(count: int) -> void:
	for _i in count:
		await process_frame


# --- Reading the window ------------------------------------------------------------------------------

## The window's top-left in the screen's coordinates.
func _top_left(copy: Node, window: Control) -> Vector2:
	var screen := _screen(copy)
	if screen == null:
		return window.global_position
	return window.global_position - screen.global_position


func _rect_in_screen(copy: Node, control: Control) -> Rect2:
	var screen := _screen(copy)
	var origin := control.global_position - (screen.global_position if screen != null else Vector2.ZERO)
	return Rect2(origin, control.size * control.get_global_transform().get_scale())


## Setup of every check: the copy's window starts centred at 85 % of the screen (spec 011 W2), (144, 81), 1632 x 918.
func _starts_centred(copy: Node, window: Control) -> bool:
	var at := _top_left(copy, window)
	if at.distance_to(START) > PX or window.size.distance_to(START_SIZE) > PX:
		problem("Setup: the window starts at %s with size %s, not centred at %s with size %s." % [at, window.size, START, START_SIZE])
		return false
	return true


## True when the window's top-left is `wanted` after `what`, the drag a check relies on. Otherwise the problem is that the
## drag did not move the window as M1 and M2 say, and the rest of the check cannot be judged.
func _moved_to(copy: Node, window: Control, wanted: Vector2, what: String) -> bool:
	var at := _top_left(copy, window)
	if absf(at.x - wanted.x) <= PX and absf(at.y - wanted.y) <= PX:
		return true
	problem("After %s, %%CodeEditorWindow's top-left is (%.1f, %.1f); expected (%.1f, %.1f) within 1 px (M1, M2). The rest of the check needs that drag."
			% [what, at.x, at.y, wanted.x, wanted.y])
	return false


func _expect_top_left(copy: Node, window: Control, wanted: Vector2, when: String) -> void:
	var at := _top_left(copy, window)
	if absf(at.x - wanted.x) > PX or absf(at.y - wanted.y) > PX:
		problem("%%CodeEditorWindow's top-left %s is (%.1f, %.1f); expected (%.1f, %.1f) within 1 px."
				% [when, at.x, at.y, wanted.x, wanted.y])


func _expect_size(window: Control, wanted: Vector2, when: String) -> void:
	if absf(window.size.x - wanted.x) > PX or absf(window.size.y - wanted.y) > PX:
		problem("%%CodeEditorWindow's size %s is (%.1f, %.1f); expected (%.1f, %.1f) within 1 px."
				% [when, window.size.x, window.size.y, wanted.x, wanted.y])


func _expect_px(actual: float, expected: float, what: String) -> void:
	if absf(actual - expected) > PX:
		problem("%s: expected %.1f (within 1 px), got %.1f." % [what, expected, actual])


func _expect_limit(delta: Vector2, wanted: Vector2, what: String) -> void:
	var copy: Node = await _open_city()
	var window := _window(copy)
	if window == null or not _starts_centred(copy, window):
		return
	var press := START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + delta)
	_expect_top_left(copy, window, wanted, "while dragged from a title-bar point by %s" % what)
	_expect_size(window, START_SIZE, "at the limit")
	await _release(MOUSE_BUTTON_LEFT)


## The control half of every AC-4 check: on the same copy, from wherever the window now is, a left drag of (-50, +30) on
## the title bar moves it by (-50, +30).
func _title_bar_still_drags(copy: Node, window: Control) -> void:
	var from := _top_left(copy, window)
	await _drag_title_bar(window, [DRAGGED])
	var at := _top_left(copy, window)
	if at.distance_to(from + DRAGGED) > PX:
		problem("This check cannot tell a press that does not drag from a window that never moves: on the same copy, a left drag of (-50, +30) on the title bar left the window at (%.1f, %.1f), not (%.1f, %.1f) (M1)."
				% [at.x, at.y, from.x + DRAGGED.x, from.y + DRAGGED.y])


# --- Input, the way real input arrives -----------------------------------------------------------

func _send(event: InputEvent) -> void:
	Input.parse_input_event(event)
	Input.flush_buffered_events()


## A left drag on the title bar: press at the title-bar point of the window as it is now, move through `offsets` (each
## from the press point), release at the last one. A frame passes after every event.
func _drag_title_bar(window: Control, offsets: Array) -> void:
	var press := _top_left(_owner_screen_copy(window), window) + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	for offset: Vector2 in offsets:
		await _move_to(press + offset)
	await _release(MOUSE_BUTTON_LEFT)


## The copy (stage, sandbox or plain screen) a window belongs to, for reading its position in the screen's coordinates.
func _owner_screen_copy(window: Control) -> Node:
	var at: Node = window
	while at != null and at.get_parent() != root:
		at = at.get_parent()
	return at


## The mouse moves to `at` (with no button held unless one is), then `button` goes down there.
func _press(at: Vector2, button: MouseButton, double_click: bool = false) -> void:
	await _move_to(at)
	_mask |= 1 << (button - 1)
	var event := _button_event(button, true)
	event.double_click = double_click
	_send(event)
	await process_frame


func _release(button: MouseButton) -> void:
	_mask &= ~(1 << (button - 1))
	_send(_button_event(button, false))
	await process_frame


## The mouse moves to `to`, a point in game units: the event is sent at the window pixel where that point is drawn.
func _move_to(to: Vector2) -> void:
	var px := to_window(to)
	var event := InputEventMouseMotion.new()
	event.position = px
	event.global_position = px
	event.relative = px - _mouse_px
	event.screen_relative = px - _mouse_px
	event.button_mask = _mask
	_mouse = to
	_mouse_px = px
	_send(event)
	await process_frame


func _button_event(button: MouseButton, pressed: bool) -> InputEventMouseButton:
	var event := InputEventMouseButton.new()
	event.button_index = button
	event.pressed = pressed
	event.position = _mouse_px
	event.global_position = _mouse_px
	event.factor = 1.0
	event.button_mask = _mask
	return event


func _key_event(key: Key, pressed: bool, ctrl: bool = false) -> InputEventKey:
	var event := InputEventKey.new()
	event.keycode = key
	event.physical_keycode = key
	event.pressed = pressed
	event.ctrl_pressed = ctrl
	return event


## Ctrl+Tab pressed and released (spec 011 K2).
func _ctrl_tab() -> void:
	_send(_key_event(KEY_TAB, true, true))
	_send(_key_event(KEY_TAB, false, true))
	await process_frame


func _release_everything() -> void:
	for key in KEYS_USED:
		if Input.is_physical_key_pressed(key) or Input.is_key_pressed(key):
			_send(_key_event(key, false))
	for button in BUTTONS_USED:
		if Input.is_mouse_button_pressed(button):
			_mask &= ~(1 << (button - 1))
			_send(_button_event(button, false))
	_mask = 0
	await process_frame
