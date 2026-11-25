extends "res://tests/godot/spec012_clock_bar.gd"
## Spec 012: what needs frames to pass. The parts of AC-16, AC-17, AC-18 and AC-19 that a script can see once the
## bar is laid out, or once real time has passed.
##
## - AC-17: each button's size (24 x 24) as laid out.
## - AC-18 [Look]: U1's placement at the default window size (centred, 4 px from the top, 40 px high since spec 013, inside the 48 px
##   top band, above the editor window, over no module box, drawn in front of the editor window, every button reached
##   by a real mouse click with the editor shown and hidden) and U5's steady width. How it looks on screen stays a
##   person's check.
## - AC-16 with real mouse clicks (U4: clicking a button while typing leaves the caret in the code area).
## - AC-19 [Look]: U3, the bar moving its clock on by itself every frame, paused or not, editor shown or hidden, with
##   the game window unfocused. The 10 s, 2.5 s and 20 s a player times on screen stay a person's check.
##
## Frames pass here, so the bar's own per-frame time does mix in: no check below depends on an exact date after a
## frame has passed, only on whether a month began within a short wait. "Press a button" is still emitting its
## `pressed` signal, except where a check says it clicks: then a mouse press and release are pushed into the
## viewport at the button's centre, the way a real click arrives.
##
## This script does not run the checks of the script it extends: it reuses its helpers only. Its own run
## (`_run_all` below) runs the timed checks one after the other and reports them in the usual ##CHECK lines.
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec012_clock_live.gd

const BUTTON_SIZE := Vector2(24, 24)
## Spec 013 ("Changes to earlier specs") replaces U1's and AC-18's 6 px and 36 px with 4 px and 40 px.
const BAR_TOP := 4.0
const BAR_HEIGHT := 40.0
const TOP_BAND := 48.0
const PX := 1.0
## At 4x a month is 2.5 s. Advance(2.4) leaves 0.1 s of it; this wait is well over that and well under a month.
const NEAR_END_OF_MONTH := 2.4
const SHORT_WAIT := 0.6

const TIMED_CHECKS: Array[String] = [
	"AC17_each_button_is_24_by_24_px",
	"AC18_U1_the_bar_is_centred_4px_from_the_top_40px_high_inside_the_top_band",
	"AC18_U1_the_bar_is_above_the_editor_window_and_over_no_module_box",
	"AC18_U2_the_parts_are_laid_out_left_to_right_inside_the_bar",
	"AC18_U1_the_bar_is_drawn_in_front_of_the_editor_window",
	"AC18_U1_every_button_can_be_clicked_with_the_editor_shown_and_hidden",
	"AC18_U5_the_bar_keeps_its_width_and_place_through_every_speed_and_a_year_of_months",
	"AC18_U5_the_bar_keeps_its_width_for_any_four_digit_year",
	"AC16_U4_clicking_each_button_while_typing_leaves_the_focus_in_the_code_area",
	"AC19_U3_the_bar_moves_the_date_on_by_itself_as_frames_pass",
	"AC19_U3_while_paused_frames_do_not_move_the_date_and_after_play_they_do",
	"AC19_U3_the_date_moves_on_by_itself_while_the_editor_is_hidden",
	"AC19_U3_the_date_keeps_moving_on_when_the_game_window_loses_focus",
]


func _run_all() -> void:
	await process_frame
	for check in TIMED_CHECKS:
		_problems = PackedStringArray()
		print("##BEGIN|%s" % check)
		await call(check)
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


# --- AC-17: the buttons' size --------------------------------------------------------------------

func AC17_each_button_is_24_by_24_px() -> void:
	var sandbox := open_sandbox()
	if _bar(sandbox) == null:
		return
	await _settle()
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button == null:
			continue
		var size := button.get_global_rect().size
		_expect_near(size.x, BUTTON_SIZE.x, "%%%s, width" % name)
		_expect_near(size.y, BUTTON_SIZE.y, "%%%s, height" % name)


# --- AC-18: placement (U1, U2, U5) ---------------------------------------------------------------

func AC18_U1_the_bar_is_centred_4px_from_the_top_40px_high_inside_the_top_band() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	if bar == null:
		return
	await _settle()
	if not _at_default_size(sandbox):
		return
	var area := sandbox.get_global_rect()
	var rect := bar.get_global_rect()
	_expect_near(rect.get_center().x, area.get_center().x, "%ClockBar's centre, x (the sandbox's centre)")
	_expect_near(rect.position.y - area.position.y, BAR_TOP, "%ClockBar's top edge (4 px from the top)")
	_expect_near(rect.size.y, BAR_HEIGHT, "%ClockBar's height")
	expect(rect.end.y - area.position.y <= TOP_BAND + 0.5, "%%ClockBar's bottom edge is at %.1f px, below the 48 px top band." % (rect.end.y - area.position.y))
	expect(rect.size.x > 0.0, "%ClockBar has no width.")
	expect(area.encloses(rect), "%%ClockBar (%s) is not inside the sandbox (%s)." % [rect, area])


func AC18_U1_the_bar_is_above_the_editor_window_and_over_no_module_box() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	var window := _sandbox_control(sandbox, "CodeEditorWindow")
	var boxes := _sandbox_control(sandbox, "ModuleBoxes")
	if bar == null or window == null or boxes == null:
		return
	await _settle()
	var rect := bar.get_global_rect()
	expect(rect.end.y <= window.get_global_rect().position.y + 0.5,
			"%%ClockBar (%s) is not entirely above %%CodeEditorWindow (%s)." % [rect, window.get_global_rect()])
	for box in boxes.get_children():
		if box is Control and (box as Control).is_visible_in_tree():
			var box_rect := (box as Control).get_global_rect()
			expect(not rect.grow(-0.5).intersects(box_rect), "%%ClockBar (%s) overlaps the module box %s (%s)." % [rect, box.name, box_rect])


func AC18_U2_the_parts_are_laid_out_left_to_right_inside_the_bar() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	if bar == null:
		return
	await _settle()
	var rect := bar.get_global_rect()
	var previous: Control = null
	for part: String in PARTS:
		var node := _part(sandbox, part) as Control
		if node == null:
			continue
		var inside := node.get_global_rect()
		expect(node.is_visible_in_tree(), "%%%s is not visible." % part)
		expect(rect.grow(0.5).encloses(inside), "%%%s (%s) is not inside %%ClockBar (%s)." % [part, inside, rect])
		if previous != null:
			expect(inside.position.x >= previous.get_global_rect().end.x - 0.5,
					"%%%s (%s) is not to the right of %%%s (%s)." % [part, inside, previous.name, previous.get_global_rect()])
		previous = node


## U1: "It is drawn in front of the editor window". Canvas items draw in tree order on their canvas layer, later ones in
## front, unless a z index or a canvas layer says otherwise.
func AC18_U1_the_bar_is_drawn_in_front_of_the_editor_window() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	var window := _sandbox_control(sandbox, "CodeEditorWindow")
	if bar == null or window == null:
		return
	var bar_layer := _canvas_layer_of(bar)
	var window_layer := _canvas_layer_of(window)
	var in_front := false
	if bar_layer != window_layer:
		in_front = bar_layer > window_layer
	else:
		var bar_z := _z_of(bar)
		var window_z := _z_of(window)
		in_front = bar_z > window_z or (bar_z == window_z and bar.is_greater_than(window))
	expect(in_front, "%ClockBar is drawn behind %CodeEditorWindow (it comes before it in the tree, or has a lower z index or canvas layer).")


func AC18_U1_every_button_can_be_clicked_with_the_editor_shown_and_hidden() -> void:
	var sandbox := open_sandbox()
	var window := _sandbox_control(sandbox, "CodeEditorWindow")
	if _bar(sandbox) == null or window == null:
		return
	await _settle()
	for shown in [true, false]:
		if not shown:
			_ctrl_tab(sandbox)
			await _settle()
			if window.visible:
				problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
				return
		for name: String in BUTTONS:
			var button := _button(sandbox, name)
			if button == null:
				continue
			var presses := [0]
			var count := func() -> void: presses[0] += 1
			button.pressed.connect(count)
			_click(sandbox, button)
			button.pressed.disconnect(count)
			expect(presses[0] == 1, "With the editor %s, a mouse click at the centre of %%%s did not press it (pressed %d times; the control under the mouse is %s)."
					% ["shown" if shown else "hidden", name, presses[0], root.gui_get_hovered_control()])
			await _settle()


func AC18_U5_the_bar_keeps_its_width_and_place_through_every_speed_and_a_year_of_months() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	var slow := _button(sandbox, "SlowDownButton")
	var pause := _button(sandbox, "PauseButton")
	var fast := _button(sandbox, "SpeedUpButton")
	if bar == null or slow == null or pause == null or fast == null:
		return
	await _settle()
	var first := bar.get_global_rect()
	var steps: Array = [
		["speed up to 2x", fast], ["speed up to 4x", fast],
		["slow down to 2x", slow], ["slow down to 1x", slow], ["slow down to 0.5x", slow],
		["pause", pause], ["play", pause], ["speed up to 1x", fast],
	]
	for step: Array in steps:
		_press(step[1])
		await _settle()
		_expect_same_rect(bar, first, "after %s (%s)" % [step[0], _speed(sandbox)])
	for month in 12:
		_advance(sandbox, 10.0)
		await _settle()
		_expect_same_rect(bar, first, "at %s" % _date(sandbox))


## U5: "the bar's width does not change as the date … changes"; only past the year 9999 may it get wider (T4). Years
## whose digits differ from 2100's, each in its longest month, keep the width of launch (added in verify).
func AC18_U5_the_bar_keeps_its_width_for_any_four_digit_year() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	if bar == null:
		return
	await _settle()
	var first := bar.get_global_rect()
	# From January 2100, at 1x: 8 months to September 2100, then whole years of 120 s each.
	var steps: Array = [[80.0, "September 2100"], [120.0 * 788, "September 2888"], [120.0 * 2459, "September 5347"],
			[120.0 * 4652, "September 9999"]]
	for step: Array in steps:
		_advance(sandbox, step[0])
		if _date(sandbox) != step[1]:
			problem("Setup: expected %s, the date is %s." % [step[1], _date(sandbox)])
			return
		await _settle()
		_expect_same_rect(bar, first, "at %s" % _date(sandbox))


# --- AC-16 with real clicks (U4) -----------------------------------------------------------------

func AC16_U4_clicking_each_button_while_typing_leaves_the_focus_in_the_code_area() -> void:
	var sandbox := open_sandbox()
	var code := _code_input(sandbox)
	if code == null or _bar(sandbox) == null:
		return
	await _settle()
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button == null:
			continue
		code.grab_focus()
		_click(sandbox, button)
		expect(code.has_focus(), "After a mouse click on %%%s, %%CodeInput no longer has focus (it is on %s)." % [name, root.gui_get_focus_owner()])
		await _settle()


# --- AC-19: the clock runs on its own (U3) -------------------------------------------------------

func AC19_U3_the_bar_moves_the_date_on_by_itself_as_frames_pass() -> void:
	var sandbox := _sandbox_near_the_end_of_January_at_4x()
	if sandbox == null:
		return
	await create_timer(SHORT_WAIT).timeout
	expect_eq(_date(sandbox), "February 2100", "%%DateLabel %.1f s of real time later at 4x, 0.1 s before the month ended" % SHORT_WAIT)


func AC19_U3_while_paused_frames_do_not_move_the_date_and_after_play_they_do() -> void:
	var sandbox := _sandbox_near_the_end_of_January_at_4x()
	var pause := _button(sandbox, "PauseButton")
	if sandbox == null or pause == null:
		return
	_press(pause)
	await create_timer(SHORT_WAIT).timeout
	expect_eq(_date(sandbox), "January 2100", "%%DateLabel after %.1f s of real time paused" % SHORT_WAIT)
	_press(pause)
	await create_timer(SHORT_WAIT).timeout
	expect_eq(_date(sandbox), "February 2100", "%%DateLabel %.1f s after pressing play" % SHORT_WAIT)


func AC19_U3_the_date_moves_on_by_itself_while_the_editor_is_hidden() -> void:
	var sandbox := _sandbox_near_the_end_of_January_at_4x()
	var window := _sandbox_control(sandbox, "CodeEditorWindow")
	if sandbox == null or window == null:
		return
	_ctrl_tab(sandbox)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	await create_timer(SHORT_WAIT).timeout
	expect_eq(_date(sandbox), "February 2100", "%%DateLabel %.1f s of real time later at 4x with the editor hidden" % SHORT_WAIT)


## U3: "The clock keeps running when the game window is not focused." Headless there is no real window to leave, so
## the game is told what Godot tells it when the window loses focus: the focus-out notifications and the window's
## focus_exited signal.
func AC19_U3_the_date_keeps_moving_on_when_the_game_window_loses_focus() -> void:
	var sandbox := _sandbox_near_the_end_of_January_at_4x()
	if sandbox == null:
		return
	sandbox.propagate_notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
	sandbox.propagate_notification(Node.NOTIFICATION_WM_WINDOW_FOCUS_OUT)
	root.focus_exited.emit()
	await create_timer(SHORT_WAIT).timeout
	expect_eq(_date(sandbox), "February 2100", "%%DateLabel %.1f s of real time later at 4x with the game window unfocused" % SHORT_WAIT)
	sandbox.propagate_notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN)
	sandbox.propagate_notification(Node.NOTIFICATION_WM_WINDOW_FOCUS_IN)
	root.focus_entered.emit()


# --- Helpers -------------------------------------------------------------------------------------

## A Control of the sandbox by its scene-unique name. Null, with the problem reported, if it is missing.
func _sandbox_control(sandbox: Node, node_name: String) -> Control:
	if sandbox == null:
		return null
	var node := sandbox.get_node_or_null("%" + node_name) as Control
	if node == null:
		problem("The sandbox has no Control with the scene-unique name %s." % node_name)
	return node


## Lets two frames pass, so the bar and its containers are laid out.
func _settle() -> void:
	await process_frame
	await process_frame


## A copy of the sandbox at 4x, January 2100 with 0.1 s of real time left in the month, no frame passed yet. Null, with
## the problem reported, if it cannot be made.
func _sandbox_near_the_end_of_January_at_4x() -> Control:
	var sandbox := open_sandbox()
	var fast := _button(sandbox, "SpeedUpButton")
	if fast == null or _bar(sandbox) == null:
		return null
	_press(fast)
	_press(fast)
	if _speed(sandbox) != "4" + TIMES:
		problem("Setup: pressing %%SpeedUpButton twice gave %s, not 4%s." % [_speed(sandbox), TIMES])
		return null
	if not _advance(sandbox, NEAR_END_OF_MONTH):
		return null
	if _date(sandbox) != "January 2100":
		problem("Setup: after %%ClockBar.Advance(%.1f) at 4x the date is %s, not January 2100." % [NEAR_END_OF_MONTH, _date(sandbox)])
		return null
	return sandbox


## Spec 029: in the default 1152 x 648 window the sandbox is DESIGN_SIZE game units (1920 x 1080).
func _at_default_size(sandbox: Control) -> bool:
	var wanted := Vector2(DESIGN_SIZE)
	if not sandbox.size.is_equal_approx(wanted):
		problem("Setup: the sandbox is %s, not the %s game units of the default window (spec 029 R2)." % [sandbox.size, wanted])
		return false
	return true


func _expect_same_rect(control: Control, first: Rect2, when: String) -> void:
	var rect := control.get_global_rect()
	if not rect.position.is_equal_approx(first.position) or not rect.size.is_equal_approx(first.size):
		if absf(rect.position.x - first.position.x) > 0.5 or absf(rect.position.y - first.position.y) > 0.5 \
				or absf(rect.size.x - first.size.x) > 0.5 or absf(rect.size.y - first.size.y) > 0.5:
			problem("%%ClockBar moved or changed size %s: it was %s at launch, now %s." % [when, first, rect])


func _expect_near(actual: float, expected: float, what: String, tolerance: float = PX) -> void:
	if absf(actual - expected) > tolerance:
		problem("%s: expected %.1f px (within %.1f), got %.1f px." % [what, expected, tolerance, actual])


## A real left click at the centre of a control: the mouse moves there, the button goes down and comes up again.
## Events are in window pixels (spec 029: the control's centre goes through the stretch).
func _click(sandbox: Node, control: Control) -> void:
	var at := to_window(control.get_global_rect().get_center())
	var viewport := sandbox.get_viewport()
	var motion := InputEventMouseMotion.new()
	motion.position = at
	motion.global_position = at
	viewport.push_input(motion)
	for down in [true, false]:
		var click := InputEventMouseButton.new()
		click.button_index = MOUSE_BUTTON_LEFT
		click.position = at
		click.global_position = at
		click.pressed = down
		click.button_mask = MOUSE_BUTTON_MASK_LEFT if down else 0
		viewport.push_input(click)


## "Press Ctrl+Tab": Tab with Ctrl held, pressed then released, the way the keys arrive (spec 011 K2).
func _ctrl_tab(sandbox: Node) -> void:
	for down in [true, false]:
		var event := InputEventKey.new()
		event.keycode = KEY_TAB
		event.physical_keycode = KEY_TAB
		event.ctrl_pressed = true
		event.pressed = down
		sandbox.get_viewport().push_input(event)


## The canvas layer a canvas item is drawn on: that of its nearest CanvasLayer, 0 when it has none.
func _canvas_layer_of(node: Node) -> int:
	var parent := node.get_parent()
	while parent != null:
		if parent is CanvasLayer:
			return (parent as CanvasLayer).layer
		parent = parent.get_parent()
	return 0


## A canvas item's z index as drawn: its own, plus its parents' while each is relative.
func _z_of(item: CanvasItem) -> int:
	var z := item.z_index
	var current: Node = item
	while current is CanvasItem and (current as CanvasItem).z_as_relative:
		current = current.get_parent()
		if current is CanvasItem:
			z += (current as CanvasItem).z_index
		else:
			break
	return z
