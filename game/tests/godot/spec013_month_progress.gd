extends "res://tests/godot/spec012_clock_bar.gd"
## Spec 013 - Month progress bar under the clock controls. The bar in the sandbox, with no frame passing.
##
## [Scriptable]: AC-6, AC-8, AC-9. [Look, values Scriptable]: AC-11's styles. [Review]: the part of AC-15 a running
## game shows (the bar belongs to the clock bar component). A check passing means the value is right, not that the
## screen looks right.
## What needs the bar laid out or real time to pass (AC-7's placement, AC-10's steady width, M3's moving every frame,
## AC-12's mouse passing through) is in spec013_month_progress_live.gd. AC-15's file guards are in
## MonthProgressFilesTests (no Godot).
##
## As the spec says (the rules of spec 012):
## - every check builds its own copy of the sandbox (open_sandbox in checks.gd);
## - "press a button" is emitting its `pressed` signal;
## - the passing of real time is %ClockBar.Advance(seconds), and the bar is read right after it, no frame passing;
## - "the bar's value" is %MonthProgress.value, compared within 0.001.
##
## This script reuses the helpers of spec012_clock_bar.gd but runs only its own checks (_is_check_name below).
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec013_month_progress.gd

const ACCENT := "#007AFF"
const BAR_RADIUS := 2
const VALUE_TOLERANCE := 0.001
## Spec 013 contract: the value is "not rounded to a coarser step than 0.001".
const FINEST_STEP := 0.001
## AC-15: the clock bar component's folder.
const CLOCK_BAR_FOLDER := "res://UI/ClockBar/"
## The script whose helpers this one reuses; its checks are not run here.
const REUSED_SCRIPT := "res://tests/godot/spec012_clock_bar.gd"

var _inherited_checks := {}


## Only the checks declared in this script: those of spec012_clock_bar.gd run in their own script.
func _is_check_name(method_name: String) -> bool:
	if _inherited_checks.is_empty():
		var reused := load(REUSED_SCRIPT) as Script
		if reused != null:
			for method: Dictionary in reused.get_script_method_list():
				_inherited_checks[method["name"]] = true
	return super(method_name) and not _inherited_checks.has(method_name)


# --- AC-6: the node ------------------------------------------------------------------------------

func AC6_MonthProgress_is_a_scene_unique_ProgressBar_inside_ClockBar() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	var progress := _progress(sandbox)
	if bar == null or progress == null:
		return
	expect(bar.is_ancestor_of(progress), "%MonthProgress is not inside %ClockBar.")


func AC6_its_range_is_0_to_1_and_it_is_empty_at_launch() -> void:
	var progress := _progress(open_sandbox())
	if progress == null:
		return
	expect_eq(progress.min_value, 0.0, "%MonthProgress.min_value")
	expect_eq(progress.max_value, 1.0, "%MonthProgress.max_value")
	expect_eq(progress.value, 0.0, "%MonthProgress.value at launch")


func AC6_it_shows_no_percentage_and_fills_from_left_to_right() -> void:
	var progress := _progress(open_sandbox())
	if progress == null:
		return
	expect(not progress.show_percentage, "%MonthProgress shows a percentage (show_percentage is on).")
	expect(progress.fill_mode == ProgressBar.FILL_BEGIN_TO_END,
			"%%MonthProgress's fill mode is %d, not begin to end (left to right, %d)." % [progress.fill_mode, ProgressBar.FILL_BEGIN_TO_END])


## Contract: "value the clock's MonthProgress (not rounded to a coarser step than 0.001)".
func AC6_its_value_is_not_rounded_to_a_step_coarser_than_0_001() -> void:
	var progress := _progress(open_sandbox())
	if progress == null:
		return
	expect(progress.step <= FINEST_STEP, "%%MonthProgress.step is %s: the value is rounded to a coarser step than %s." % [progress.step, FINEST_STEP])
	expect(not progress.rounded, "%MonthProgress rounds its value to whole numbers (rounded is on).")
	expect(not progress.exp_edit, "%MonthProgress uses an exponential scale (exp_edit is on); the filled part must be MonthProgress of the width.")


func AC6_M4_it_ignores_the_mouse_never_takes_focus_and_has_no_tooltip() -> void:
	var progress := _progress(open_sandbox())
	if progress == null:
		return
	expect(progress.mouse_filter == Control.MOUSE_FILTER_IGNORE, "%%MonthProgress's mouse_filter is %d, not Ignore." % progress.mouse_filter)
	expect(progress.focus_mode == Control.FOCUS_NONE, "%%MonthProgress's focus_mode is %d, not None." % progress.focus_mode)
	expect_eq(progress.tooltip_text, "", "%MonthProgress.tooltip_text")


## M2: "No text, no percentage, no marks." Nothing is drawn on top of the bar by a child of its own.
func AC6_M2_it_holds_no_text_or_marks() -> void:
	var progress := _progress(open_sandbox())
	if progress == null:
		return
	var names := PackedStringArray()
	for child in progress.get_children():
		names.append("%s (%s)" % [child.name, child.get_class()])
	expect(names.is_empty(), "%%MonthProgress holds %d child node(s) (%s); the bar shows no text and no marks."
			% [names.size(), ", ".join(names)])


func AC6_it_comes_after_SpeedLabel_in_tree_order() -> void:
	var sandbox := open_sandbox()
	var progress := _progress(sandbox)
	if progress == null:
		return
	for part: String in PARTS:
		var node := _part(sandbox, part)
		if node != null:
			expect(progress.is_greater_than(node), "%%MonthProgress does not come after %%%s in the tree." % part)


# --- AC-8: the bar follows the clock (M2, M3) ----------------------------------------------------

func AC8_a_quarter_then_three_quarters_then_February_starts_again_at_a_quarter() -> void:
	var sandbox := open_sandbox()
	if _progress(sandbox) == null:
		return
	_advance(sandbox, 2.5)
	_expect_value(sandbox, 0.25, "after %ClockBar.Advance(2.5)")
	_advance(sandbox, 5.0)
	_expect_value(sandbox, 0.75, "after a further %ClockBar.Advance(5)")
	expect_eq(_date(sandbox), "January 2100", "%DateLabel after %ClockBar.Advance(2.5) and (5)")
	_advance(sandbox, 5.0)
	expect_eq(_date(sandbox), "February 2100", "%DateLabel after a further %ClockBar.Advance(5)")
	_expect_value(sandbox, 0.25, "after a further %ClockBar.Advance(5), in February")


func AC8_the_speed_buttons_do_not_move_it_and_at_4x_one_second_adds_0_4() -> void:
	var sandbox := open_sandbox()
	var fast := _button(sandbox, "SpeedUpButton")
	if _progress(sandbox) == null or fast == null:
		return
	_advance(sandbox, 2.5)
	_advance(sandbox, 5.0)
	_advance(sandbox, 5.0)
	_expect_value(sandbox, 0.25, "Setup: after %ClockBar.Advance(2.5), (5) and (5)")
	_press(fast)
	_expect_value(sandbox, 0.25, "right after pressing %SpeedUpButton once")
	_press(fast)
	_expect_value(sandbox, 0.25, "right after pressing %SpeedUpButton twice")
	expect_eq(_speed(sandbox), "4" + TIMES, "%SpeedLabel after pressing %SpeedUpButton twice")
	_advance(sandbox, 1.0)
	_expect_value(sandbox, 0.65, "after %ClockBar.Advance(1) at 4x")


## M2/M3: "The filled part is MonthProgress of the bar's width", moving smoothly: small steps show, and just before the
## next month the bar is full, then empty again as the date changes.
func AC8_M3_it_follows_the_clock_in_small_steps_and_is_full_just_before_the_next_month() -> void:
	var sandbox := open_sandbox()
	if _progress(sandbox) == null:
		return
	_advance(sandbox, 0.37)
	_expect_value(sandbox, 0.037, "after %ClockBar.Advance(0.37)")
	_advance(sandbox, 9.62)
	_expect_value(sandbox, 0.999, "after a further %ClockBar.Advance(9.62), 0.01 s before February")
	expect_eq(_date(sandbox), "January 2100", "%DateLabel 0.01 s before February")
	_advance(sandbox, 0.02)
	expect_eq(_date(sandbox), "February 2100", "%DateLabel after a further %ClockBar.Advance(0.02)")
	_expect_value(sandbox, 0.001, "after a further %ClockBar.Advance(0.02), just into February")


## M3: "The speed buttons change how fast it fills (2.5 s for a full bar at 4x, 20 s at 0.5x)".
func AC8_M3_a_full_bar_takes_2_5_seconds_at_4x_and_20_at_half_speed() -> void:
	var sandbox := open_sandbox()
	var slow := _button(sandbox, "SlowDownButton")
	var fast := _button(sandbox, "SpeedUpButton")
	if _progress(sandbox) == null or slow == null or fast == null:
		return
	_press(fast)
	_press(fast)
	_advance(sandbox, 2.4)
	_expect_value(sandbox, 0.96, "after %ClockBar.Advance(2.4) at 4x")
	expect_eq(_date(sandbox), "January 2100", "%DateLabel after 2.4 s at 4x")
	_advance(sandbox, 0.2)
	expect_eq(_date(sandbox), "February 2100", "%DateLabel after 2.6 s at 4x")
	_expect_value(sandbox, 0.04, "after 2.6 s at 4x (0.1 s into February)")
	for _press_count in 3:
		_press(slow)
	expect_eq(_speed(sandbox), "0.5" + TIMES, "%SpeedLabel after pressing %SlowDownButton three times")
	_advance(sandbox, 18.8)
	_expect_value(sandbox, 0.98, "after a further %ClockBar.Advance(18.8) at 0.5x")
	expect_eq(_date(sandbox), "February 2100", "%DateLabel after a further 18.8 s at 0.5x")
	_advance(sandbox, 0.8)
	expect_eq(_date(sandbox), "March 2100", "%DateLabel after a further 0.8 s at 0.5x")
	_expect_value(sandbox, 0.02, "after a further %ClockBar.Advance(0.8) at 0.5x")


# --- AC-9: paused, the bar stays (M3) ------------------------------------------------------------

func AC9_paused_the_bar_stays_and_after_play_it_fills_at_the_new_speed() -> void:
	var sandbox := open_sandbox()
	var pause := _button(sandbox, "PauseButton")
	var slow := _button(sandbox, "SlowDownButton")
	if _progress(sandbox) == null or pause == null or slow == null:
		return
	_advance(sandbox, 3.0)
	_expect_value(sandbox, 0.3, "after %ClockBar.Advance(3)")
	_press(pause)
	_expect_value(sandbox, 0.3, "right after pressing %PauseButton")
	_advance(sandbox, 100.0)
	_expect_value(sandbox, 0.3, "after %ClockBar.Advance(100) while paused")
	expect_eq(_date(sandbox), "January 2100", "%DateLabel after %ClockBar.Advance(100) while paused")
	_press(slow)
	_expect_value(sandbox, 0.3, "right after pressing %SlowDownButton while paused")
	_press(pause)
	_expect_value(sandbox, 0.3, "right after pressing %PauseButton again")
	_advance(sandbox, 2.0)
	_expect_value(sandbox, 0.4, "after %ClockBar.Advance(2) at 0.5x")


# --- AC-11: look values (how it looks on screen is a person's check) -----------------------------

func AC11_the_track_is_the_tab_fill_with_2px_corners_and_no_border() -> void:
	var progress := _progress(open_sandbox())
	if progress == null:
		return
	var what := "%MonthProgress's track (background style)"
	var box := flat_box(progress, "background", what)
	if box != null:
		expect_fill(box, TAB_FILL, what)
		expect_corner_radius(box, BAR_RADIUS, what)
		expect_no_border(box, what)


func AC11_the_fill_is_the_accent_with_2px_corners_and_no_border() -> void:
	var progress := _progress(open_sandbox())
	if progress == null:
		return
	var what := "%MonthProgress's fill (fill style)"
	var box := flat_box(progress, "fill", what)
	if box != null:
		expect_fill(box, ACCENT, what)
		expect_corner_radius(box, BAR_RADIUS, what)
		expect_no_border(box, what)


# --- AC-15: structure ----------------------------------------------------------------------------

## AC-15: "The bar is part of the clock bar component (game/UI/ClockBar/)": %MonthProgress is a node of the clock bar's
## own scene, not of the sandbox's.
func AC15_the_bar_is_part_of_the_clock_bar_component() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	var progress := _progress(sandbox)
	if bar == null or progress == null:
		return
	expect(bar.scene_file_path.begins_with(CLOCK_BAR_FOLDER),
			"%%ClockBar is an instance of \"%s\", not of a scene in %s." % [bar.scene_file_path, CLOCK_BAR_FOLDER])
	expect(progress.owner == bar, "%%MonthProgress belongs to %s, not to the clock bar's own scene (%%ClockBar)."
			% (str(progress.owner.name) if progress.owner != null else "no scene"))


# --- Helpers -------------------------------------------------------------------------------------

## %MonthProgress, reached like the other clock nodes. Null, with the problem reported, if it is missing or not a ProgressBar.
func _progress(sandbox: Node) -> ProgressBar:
	var node := _part(sandbox, "MonthProgress")
	if node != null and not node is ProgressBar:
		problem("%%MonthProgress is a %s, not a ProgressBar." % node.get_class())
		return null
	return node as ProgressBar


func _expect_value(sandbox: Node, expected: float, when: String) -> void:
	var progress := _progress(sandbox)
	if progress == null:
		return
	if absf(progress.value - expected) > VALUE_TOLERANCE:
		problem("%%MonthProgress.value %s: expected %s (within %s), got %s." % [when, expected, VALUE_TOLERANCE, progress.value])
