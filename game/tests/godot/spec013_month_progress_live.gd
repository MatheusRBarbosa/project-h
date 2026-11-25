extends "res://tests/godot/spec012_clock_live.gd"
## Spec 013: what needs frames to pass. The parts of AC-7, AC-8, AC-9, AC-10 and AC-12 that a script can see once the
## bar is laid out, or once real time has passed.
##
## - AC-7 [Scriptable]: %MonthProgress under the row, as wide as it, 3 px high; %ClockBar 40 px high, 4 px from the top,
##   centred; the row 4 px below the card's top, the bar 4 px below the row and 5 px above the card's bottom (at the
##   default window size, 1152 x 648).
## - AC-10 [Scriptable]: the widths of %ClockBar and %MonthProgress do not change with the date, the speed or the progress.
## - M3 (AC-8, AC-9, AC-12 steps 1 and 3): the bar fills by itself as frames pass, smoothly and not once a month, and
##   stays still while paused. How fast it fills as a person sees it stays a person's check.
## - M4 (AC-12 step 5): the mouse passes through the bar, a click on it leaves the caret in the code, and dragging across
##   it changes nothing.
##
## Frames pass here, so the bar's own per-frame time mixes in: no check below depends on an exact value after a frame
## has passed, only on whether the bar moved. Like spec012_clock_live.gd, this script runs only its own timed checks
## (`_run_all` below), reusing the helpers of the scripts it extends.
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec013_month_progress_live.gd

const MONTH_BAR_HEIGHT := 3.0
const MONTH_BAR_HEIGHT_TOLERANCE := 0.5
## At 1x the bar fills by 0.1 a second: this wait moves it by about 0.05, well over the 0.001 a value is compared within,
## and far from the 10 s a month lasts.
const FILL_WAIT := 0.5
const LEAST_MOVE := 0.02
const VALUE_TOLERANCE := 0.001

const MONTH_CHECKS: Array[String] = [
	"AC7_MonthProgress_is_under_the_row_as_wide_as_it_and_3px_high",
	"AC7_ClockBar_is_40px_high_4px_from_the_top_and_centred",
	"AC7_the_row_is_4px_below_the_card_top_the_bar_4px_below_the_row_and_5px_above_the_card_bottom",
	"AC10_the_widths_of_ClockBar_and_MonthProgress_do_not_change",
	"AC8_M3_the_bar_fills_by_itself_as_frames_pass",
	"AC9_M3_while_paused_frames_do_not_move_the_bar_and_after_play_they_do",
	"AC12_M4_the_mouse_passes_through_the_bar_and_a_click_on_it_leaves_the_focus_in_the_code_area",
	"AC12_M4_dragging_across_the_bar_changes_neither_the_bar_nor_the_date",
]


func _run_all() -> void:
	await process_frame
	for check in MONTH_CHECKS:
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


# --- AC-7: under the row, as wide as the row (M1) ------------------------------------------------

func AC7_MonthProgress_is_under_the_row_as_wide_as_it_and_3px_high() -> void:
	var sandbox := open_sandbox()
	var progress := _month_progress(sandbox)
	var date := _part(sandbox, "DateLabel") as Control
	var speed := _part(sandbox, "SpeedLabel") as Control
	if progress == null or date == null or speed == null:
		return
	await _settle()
	if not _at_default_size(sandbox):
		return
	expect(progress.is_visible_in_tree(), "%MonthProgress is not visible.")
	var rect := progress.get_global_rect()
	for part: String in ["DateLabel"] + BUTTONS:
		var node := _part(sandbox, part) as Control
		if node == null:
			continue
		var bottom := node.get_global_rect().end.y
		expect(rect.position.y >= bottom - 0.5, "The top of %%MonthProgress (%.1f px) is not below the bottom of %%%s (%.1f px)." % [rect.position.y, part, bottom])
	_expect_near(rect.position.x, date.get_global_rect().position.x, "%MonthProgress's left edge (%DateLabel's left edge)")
	_expect_near(rect.end.x, speed.get_global_rect().end.x, "%MonthProgress's right edge (%SpeedLabel's right edge)")
	_expect_near(rect.size.y, MONTH_BAR_HEIGHT, "%MonthProgress's height", MONTH_BAR_HEIGHT_TOLERANCE)
	var bar := _bar(sandbox)
	if bar != null:
		expect(bar.get_global_rect().grow(0.5).encloses(rect), "%%MonthProgress (%s) is not inside %%ClockBar (%s)." % [rect, bar.get_global_rect()])


func AC7_ClockBar_is_40px_high_4px_from_the_top_and_centred() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	if bar == null:
		return
	await _settle()
	if not _at_default_size(sandbox):
		return
	var area := sandbox.get_global_rect()
	var rect := bar.get_global_rect()
	_expect_near(rect.size.y, 40.0, "%ClockBar's height")
	_expect_near(rect.position.y - area.position.y, 4.0, "%ClockBar's top edge (4 px from the top of the sandbox)")
	_expect_near(rect.get_center().x, area.get_center().x, "%ClockBar's centre, x (the sandbox's centre)")
	expect(rect.end.y - area.position.y <= TOP_BAND + 0.5, "%%ClockBar's bottom edge is at %.1f px, below the 48 px top band." % (rect.end.y - area.position.y))


## AC-7 (spec 013 decision 6): "the row" is the five nodes %DateLabel, %SlowDownButton, %PauseButton, %SpeedUpButton,
## %SpeedLabel; its top is the highest of their top edges, its bottom the lowest of their bottom edges. Each gap within 1 px.
func AC7_the_row_is_4px_below_the_card_top_the_bar_4px_below_the_row_and_5px_above_the_card_bottom() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	var progress := _month_progress(sandbox)
	if bar == null or progress == null:
		return
	await _settle()
	if not _at_default_size(sandbox):
		return
	var row_top := INF
	var row_bottom := -INF
	for part: String in PARTS:
		var node := _part(sandbox, part) as Control
		if node == null:
			return
		var rect := node.get_global_rect()
		row_top = minf(row_top, rect.position.y)
		row_bottom = maxf(row_bottom, rect.end.y)
	var card := bar.get_global_rect()
	var month := progress.get_global_rect()
	_expect_near(row_top - card.position.y, 4.0, "The row's top below %ClockBar's top")
	_expect_near(month.position.y - row_bottom, 4.0, "%MonthProgress's top below the row's bottom")
	_expect_near(card.end.y - month.end.y, 5.0, "%MonthProgress's bottom above %ClockBar's bottom")


# --- AC-10: the width does not move (M1, spec 012 U5) --------------------------------------------

func AC10_the_widths_of_ClockBar_and_MonthProgress_do_not_change() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	var progress := _month_progress(sandbox)
	var slow := _button(sandbox, "SlowDownButton")
	var fast := _button(sandbox, "SpeedUpButton")
	if bar == null or progress == null or slow == null or fast == null:
		return
	await _settle()
	var bar_width := bar.size.x
	var progress_width := progress.size.x
	expect(progress_width > 0.0, "%MonthProgress has no width.")
	var steps: Array = [
		["after %ClockBar.Advance(5)", func() -> void: _advance(sandbox, 5.0)],
		["after %ClockBar.Advance(80)", func() -> void: _advance(sandbox, 80.0)],
		["after pressing %SpeedUpButton", func() -> void: _press(fast)],
		["after pressing %SpeedUpButton again", func() -> void: _press(fast)],
		["after pressing %SlowDownButton", func() -> void: _press(slow)],
		["after pressing %SlowDownButton a second time", func() -> void: _press(slow)],
		["after pressing %SlowDownButton a third time", func() -> void: _press(slow)],
	]
	for step: Array in steps:
		var action: Callable = step[1]
		action.call()
		await _settle()
		var when := "%s (%s, %s)" % [step[0], _date(sandbox), _speed(sandbox)]
		_expect_near(bar.size.x, bar_width, "%%ClockBar's width %s" % when, 0.5)
		_expect_near(progress.size.x, progress_width, "%%MonthProgress's width %s" % when, 0.5)
	if _date(sandbox) != "September 2100":
		problem("Setup: after %%ClockBar.Advance(5) and (80) the date should be September 2100, it is %s." % _date(sandbox))


# --- M3: the bar moves every frame ---------------------------------------------------------------

## M3: "It follows the bar's clock every time the clock moves on: every frame … so it moves smoothly, not once per month."
func AC8_M3_the_bar_fills_by_itself_as_frames_pass() -> void:
	var sandbox := open_sandbox()
	var progress := _month_progress(sandbox)
	if progress == null:
		return
	await _settle()
	var first := progress.value
	var date := _date(sandbox)
	await create_timer(FILL_WAIT).timeout
	var second := progress.value
	if _date(sandbox) != date:
		problem("Setup: a month began during the wait (%s, then %s); the check cannot compare the values." % [date, _date(sandbox)])
		return
	expect(second >= first + LEAST_MOVE, "%%MonthProgress.value went from %s to %s in %.1f s of real time at 1x; it should fill by itself every frame."
			% [first, second, FILL_WAIT])
	expect(second > 0.0 and second < 1.0, "%%MonthProgress.value is %s within January; expected a part-filled bar." % second)


## M3: "While paused it stays where it is; on resuming it continues from there."
func AC9_M3_while_paused_frames_do_not_move_the_bar_and_after_play_they_do() -> void:
	var sandbox := open_sandbox()
	var progress := _month_progress(sandbox)
	var pause := _button(sandbox, "PauseButton")
	if progress == null or pause == null:
		return
	await _settle()
	_press(pause)
	var paused_at := progress.value
	await create_timer(FILL_WAIT).timeout
	if absf(progress.value - paused_at) > VALUE_TOLERANCE * 0.5:
		problem("%%MonthProgress.value moved from %s to %s during %.1f s of real time while paused." % [paused_at, progress.value, FILL_WAIT])
	_press(pause)
	expect(absf(progress.value - paused_at) <= VALUE_TOLERANCE * 0.5,
			"Pressing %%PauseButton again moved %%MonthProgress.value from %s to %s by itself." % [paused_at, progress.value])
	await create_timer(FILL_WAIT).timeout
	expect(progress.value >= paused_at + LEAST_MOVE, "%%MonthProgress.value went from %s to %s in %.1f s of real time after pressing play."
			% [paused_at, progress.value, FILL_WAIT])


# --- M4: display only (AC-12 step 5) -------------------------------------------------------------

func AC12_M4_the_mouse_passes_through_the_bar_and_a_click_on_it_leaves_the_focus_in_the_code_area() -> void:
	var sandbox := open_sandbox()
	var progress := _month_progress(sandbox)
	var code := _code_input(sandbox)
	if progress == null or code == null:
		return
	await _settle()
	code.grab_focus()
	_click(sandbox, progress)
	var hovered := root.gui_get_hovered_control()
	expect(hovered != progress, "The mouse over %MonthProgress is caught by it (it is the control under the mouse); clicks should pass through.")
	expect(code.has_focus(), "After a mouse click on %%MonthProgress, %%CodeInput no longer has focus (it is on %s)." % root.gui_get_focus_owner())
	expect(not progress.has_focus(), "%MonthProgress took the focus when clicked.")


## M4: "The player cannot drag it to change the date." No frame passes during the drag, so nothing may move.
func AC12_M4_dragging_across_the_bar_changes_neither_the_bar_nor_the_date() -> void:
	var sandbox := open_sandbox()
	var progress := _month_progress(sandbox)
	if progress == null or not _advance(sandbox, 3.0):
		return
	await _settle()
	var pause := _button(sandbox, "PauseButton")
	if pause == null:
		return
	# Paused, so frames passing between the steps of the drag cannot move the bar either.
	_press(pause)
	var value := progress.value
	var date := _date(sandbox)
	var rect := progress.get_global_rect()
	# Spec 029: events are in window pixels, so the ends of the drag go through the stretch.
	var from := to_window(Vector2(rect.position.x + 1.0, rect.get_center().y))
	var to := to_window(Vector2(rect.end.x - 1.0, rect.get_center().y))
	var viewport := sandbox.get_viewport()
	_mouse_button(viewport, from, true)
	for step in 5:
		var motion := InputEventMouseMotion.new()
		motion.position = from.lerp(to, (step + 1) / 5.0)
		motion.global_position = motion.position
		motion.button_mask = MOUSE_BUTTON_MASK_LEFT
		viewport.push_input(motion)
		await process_frame
	_mouse_button(viewport, to, false)
	await _settle()
	expect(absf(progress.value - value) <= VALUE_TOLERANCE * 0.5, "Dragging across %%MonthProgress changed its value from %s to %s." % [value, progress.value])
	expect_eq(_date(sandbox), date, "%DateLabel after dragging across %MonthProgress")


# --- Helpers -------------------------------------------------------------------------------------

## %MonthProgress, reached like the other clock nodes. Null, with the problem reported, if it is missing or not a ProgressBar.
func _month_progress(sandbox: Node) -> ProgressBar:
	var node := _part(sandbox, "MonthProgress")
	if node != null and not node is ProgressBar:
		problem("%%MonthProgress is a %s, not a ProgressBar." % node.get_class())
		return null
	return node as ProgressBar


func _mouse_button(viewport: Viewport, at: Vector2, down: bool) -> void:
	var click := InputEventMouseButton.new()
	click.button_index = MOUSE_BUTTON_LEFT
	click.position = at
	click.global_position = at
	click.pressed = down
	click.button_mask = MOUSE_BUTTON_MASK_LEFT if down else 0
	viewport.push_input(click)
