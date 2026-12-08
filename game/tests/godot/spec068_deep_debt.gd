extends "res://tests/godot/spec054_charts.gd"
## Spec 068 - Deep-debt failure: a city whose budget ends 6 months in a row below -5000 fails, and the player can study why
## and start a new city. The criteria about the game, "Godot checks": AC-15 to AC-21. The Scripting criteria AC-1 to AC-14
## are in game/tests/ProjectH.Scripting.Tests/Debt/.
##
## This script extends spec 054's checks (and through them spec 028's) for their copies, real frames and input in game
## units, and the Charts window's helpers (_c_window, _c_show, _c_rows, _c_ctrl_g, _c_drawn_in_front, _c_expect_front ...).
## Like them it lets real frames pass after every event. It runs only its own checks (`_run_all` below).
##
## As the spec says, and how these checks read it:
## - "the City stage" is a new copy of CityStage.tscn (open_city_stage) with chance events off (checks.gd, D-171); "each
##   check first sets EconomyBudget to -1000000 on the City node" (_d_open_city does, right after the copy is ready);
## - "a month" is one %ClockBar.Advance(10) at 1x; the city then fails when July 2100 begins, at the 6th month;
## - the warning is %DebtWarning, a scene-unique node of ClockBar.tscn: "shows" is visible in the tree with a visible Label
##   inside it (or itself a Label) reading the text; its card is %DebtWarning itself; positions are in game units on the
##   1920 x 1080 screen (Interface/Screen), so the clock bar's card ends at 44 and the warning's top is at 48;
## - the failure window is %FailureWindow (an instance of res://UI/FailureWindow/FailureWindow.tscn in Interface/Screen),
##   its text %FailureText, its button %NewCityButton; "titled City failed" is a visible Label reading that in its 28-high
##   title bar, as the Charts window's title is judged; "centred" is its rectangle's centre at the screen's (960, 540);
## - the history is read from the Charts window's table (%TableRows, Population selected), as spec 054's checks read it;
## - "the runner's mode" is %CodeEditor.RunnerMode; the console is %Console's lines (console_lines_of);
## - "pressing Start a new city" is a real click at the centre of %NewCityButton. The stage may start over in place or
##   put a new copy of itself in its place: the checks after the press read whichever copy of CityStage.tscn is in the
##   tree then (_d_live_stage); a code editor that enters the tree then must read the check's own save folder (the base's
##   guard against the player's real save is kept, see _on_node_added below).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec068_deep_debt.gd

## A6: the texts, written here from the spec.
const WARNING_5 := "Deep debt: the city fails in 5 months"
const WARNING_1 := "Deep debt: the city fails in 1 month"
const FAILED_LINE := "The city failed. The program stopped."
const SAVED_LINE := "Saved. main.ai runs when a new city starts."
const WINDOW_TITLE := "City failed"
const NEW_CITY_TEXT := "Start a new city"

## "Each check first sets EconomyBudget to -1000000 on the City node."
const DEEP := -1000000.0

## C2: the warning's look values.
const WARNING_TOP := 48.0
const WARNING_GAP := 4.0
const WARNING_HEIGHT := 24.0
const WARNING_PADDING := 12.0
const WARNING_RADIUS := 10
const WARNING_FONT_SIZE := 13
const WARNING_FONT := "res://assets/fonts/inter/Inter-SemiBold.ttf"
const SURFACE := "#FFFFFF"
## The editor's Error colour (spec 003, spec 008).
const ERROR_COLOUR := "#D70015"

## D1: the window's width and the screen's centre.
const FAILURE_WIDTH := 520.0
const SCREEN_CENTRE := Vector2(960, 540)

## E1, E2: the programs of AC-18 and AC-20, written to the check's own save folder.
const LOOP_PROGRAM := "print(\"tick\")\nwait_month()"
const SAVED_PROGRAM := "print(\"new city\")\nwait_month()"
const TYPED_LATER := "print(\"never applied\")\nwait_month()"
const BROKEN_PROGRAM := "print(\"broken\"\nwait_month()"

const DEBT_CHECKS: Array[String] = [
	"AC15_at_launch_the_warning_is_hidden",
	"AC15_after_1_month_the_warning_reads_fails_in_5_months_in_the_Error_colour",
	"AC15_C2_the_warning_is_a_white_card_24_high_centred_under_the_clock_bar_card_its_top_at_48",
	"AC15_C2_the_warning_text_is_Inter_SemiBold_13_with_12_padding_left_and_right",
	"AC15_after_4_more_months_the_warning_reads_fails_in_1_month",
	"AC15_setting_EconomyBudget_to_0_and_passing_a_month_hides_the_warning",
	"AC15_C2_while_shown_the_warning_lets_the_mouse_through_to_the_city_and_takes_no_focus",
	"AC16_after_6_months_the_failure_window_is_shown_centred_520_wide_and_titled_City_failed",
	"AC16_the_failure_window_shows_the_FailureText_of_July_2100_and_a_Start_a_new_city_button",
	"AC16_after_the_failure_the_warning_is_hidden",
	"AC16_the_clock_bar_keeps_July_2100_and_its_progress_through_30_more_seconds",
	"AC16_after_the_failure_slow_down_pause_and_speed_up_are_disabled",
	"AC16_after_the_failure_the_clock_bar_raises_no_MonthBegan_and_no_Ticked",
	"AC16_after_the_failure_the_Charts_button_still_toggles_the_Charts_window",
	"AC16_D1_the_failure_window_comes_in_front_of_the_editor_and_the_charts_window_and_the_clock_bar_stays_in_front_of_it",
	"AC17_the_last_record_is_July_2100_and_later_Advances_add_none",
	"AC17_at_5_months_one_Advance_of_25_seconds_adds_one_record_and_runs_one_month_step",
	"AC18_the_failure_stops_the_applied_program_with_one_console_line",
	"AC18_nothing_more_is_printed_through_30_more_seconds",
	"AC18_after_the_failure_Run_is_disabled_and_F5_does_nothing",
	"AC18_after_the_failure_Apply_with_valid_code_saves_it_and_starts_nothing",
	"AC18_after_the_failure_Apply_with_a_parse_error_shows_it_and_writes_nothing",
	"AC19_after_the_failure_ctrl_tab_hides_and_shows_the_editor",
	"AC19_after_the_failure_ctrl_G_shows_and_hides_the_charts_window",
	"AC19_pressing_the_editor_brings_it_in_front_of_the_failure_window",
	"AC19_the_failure_window_moves_by_its_title_bar",
	"AC19_the_failure_window_has_no_way_to_close",
	"AC19_after_the_failure_holding_W_pans_the_camera",
	"AC19_the_cell_label_is_hidden_over_the_failure_window",
	"AC20_start_a_new_city_starts_the_clock_over_at_January_2100_1x_running",
	"AC20_start_a_new_city_gives_the_City_node_its_scene_values_not_failed_and_no_district",
	"AC20_start_a_new_city_leaves_one_record_January_2100_and_hides_the_charts_failure_window_and_warning",
	"AC20_start_a_new_city_shows_the_editor_centred_with_the_saved_code_and_runs_it",
	"AC20_G2_start_a_new_city_keeps_the_game_windows_size_and_position",
	"AC21_the_Modules_panel_ends_Economy_with_debt_months_and_debt_limit_reading_minus_5000",
	"AC21_the_sandbox_Economy_box_ends_with_debt_months_and_debt_limit",
	"AC21_H1_the_sandbox_shows_no_failure_window_and_no_warning_after_6_months_below_the_line",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in DEBT_CHECKS:
		_problems = PackedStringArray()
		use_default_window_size()
		print("##BEGIN|%s" % check)
		await call(check)
		_report(check)
		await _d_release_keys()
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


## G1 may put a new copy of the stage in the old one's place: its code editor is let in when it reads one of this run's own
## save folders (the folder of the copy it replaces). Any other code editor is still reported, as in checks.gd.
func _on_node_added(node: Node) -> void:
	if node.scene_file_path == CODE_EDITOR_SCENE and not _isolated_editors.has(node.get_instance_id()) and "SaveFolder" in node:
		var folder := str(node.get("SaveFolder"))
		if _check_folders_root != "" and folder.begins_with(_check_folders_root):
			_isolated_editors[node.get_instance_id()] = true
	super(node)


# --- AC-15: the warning ------------------------------------------------------------------------------------------

func AC15_at_launch_the_warning_is_hidden() -> void:
	var copy: Node = await _d_open_city()
	var warning := _d_warning(copy)
	if warning == null:
		return
	expect(not warning.is_visible_in_tree(), "%DebtWarning is shown at launch.")


func AC15_after_1_month_the_warning_reads_fails_in_5_months_in_the_Error_colour() -> void:
	var copy: Node = await _d_open_city()
	if not await _d_months(copy, 1):
		return
	var label := _d_warning_label(copy)
	if label == null:
		return
	expect(label.is_visible_in_tree(), "%DebtWarning is hidden after the first month below the line.")
	expect_eq(label.text, WARNING_5, "The warning's text after 1 month")
	expect_colour(label.get_theme_color("font_color"), ERROR_COLOUR, "The warning text's colour (the editor's Error colour)")


func AC15_C2_the_warning_is_a_white_card_24_high_centred_under_the_clock_bar_card_its_top_at_48() -> void:
	var copy: Node = await _d_open_city()
	if not await _d_months(copy, 1):
		return
	var warning := _d_warning(copy)
	var bar := _c_bar(copy)
	if warning == null or bar == null:
		return
	if not warning.is_visible_in_tree():
		problem("Setup: %DebtWarning is hidden after the first month below the line.")
		return
	var card := _rect_in_screen(copy, warning)
	var bar_card := _rect_in_screen(copy, bar)
	_expect_px(card.position.y, WARNING_TOP, "The warning card's top (C2: at 48)")
	_expect_px(card.position.y, bar_card.end.y + WARNING_GAP, "The warning card's top, 4 below the clock bar card's bottom")
	_expect_px(card.size.y, WARNING_HEIGHT, "The warning card's height")
	_expect_px(card.get_center().x, bar_card.get_center().x, "The warning card's centre x (centred under the clock bar's card)")
	var box := _d_card_box(warning)
	if box == null:
		return
	expect_fill(box, SURFACE, "The warning card's fill")
	expect_corner_radius(box, WARNING_RADIUS, "The warning card's corners")
	expect(box.shadow_size > 0 and box.shadow_color.a > 0, "The warning card has no shadow (C2: the card shadow).")


func AC15_C2_the_warning_text_is_Inter_SemiBold_13_with_12_padding_left_and_right() -> void:
	var copy: Node = await _d_open_city()
	if not await _d_months(copy, 1):
		return
	var warning := _d_warning(copy)
	var label := _d_warning_label(copy)
	if warning == null or label == null:
		return
	expect_eq(label.get_theme_font_size("font_size"), WARNING_FONT_SIZE, "The warning text's font size")
	var font := label.get_theme_font("font")
	var path := _d_font_path(font)
	expect(path == WARNING_FONT, "The warning text's font is %s, not Inter SemiBold (%s)." % [path, WARNING_FONT])
	var card := warning.get_global_rect()
	var text := label.get_global_rect()
	_expect_px(text.position.x - card.position.x, WARNING_PADDING, "The space left of the warning text")
	_expect_px(card.end.x - text.end.x, WARNING_PADDING, "The space right of the warning text")


func AC15_after_4_more_months_the_warning_reads_fails_in_1_month() -> void:
	var copy: Node = await _d_open_city()
	if not await _d_months(copy, 5):
		return
	var label := _d_warning_label(copy)
	if label == null:
		return
	expect(label.is_visible_in_tree(), "%DebtWarning is hidden after 5 months below the line.")
	expect_eq(label.text, WARNING_1, "The warning's text after 5 months")
	var window := _d_failure_window(copy)
	if window != null:
		expect(not window.is_visible_in_tree(), "%FailureWindow is shown after 5 months below the line.")


func AC15_setting_EconomyBudget_to_0_and_passing_a_month_hides_the_warning() -> void:
	var copy: Node = await _d_open_city()
	if not await _d_months(copy, 2):
		return
	var warning := _d_warning(copy)
	var city := _c_unique(copy, "City")
	if warning == null or city == null:
		return
	if not warning.is_visible_in_tree():
		problem("Setup: %DebtWarning is hidden after 2 months below the line.")
		return
	city.set("EconomyBudget", 0.0)
	await _d_months(copy, 1)
	expect(not warning.is_visible_in_tree(), "%DebtWarning is still shown after a month that ended above the line.")
	city.set("EconomyBudget", DEEP)
	await _d_months(copy, 1)
	var label := _d_warning_label(copy)
	if label != null:
		expect_eq(label.text, WARNING_5, "The warning's text after one month below the line again (the count started over)")


func AC15_C2_while_shown_the_warning_lets_the_mouse_through_to_the_city_and_takes_no_focus() -> void:
	var copy: Node = await _d_open_city()
	if not await _d_months(copy, 1):
		return
	var warning := _d_warning(copy)
	var camera := _c_camera(copy)
	var editor := _window(copy)
	if warning == null or camera == null or editor == null:
		return
	# The editor window covers the screen under the clock bar; it is hidden so that only the city is behind the warning.
	await _ctrl_tab()
	if editor.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	if not warning.is_visible_in_tree():
		problem("Setup: %DebtWarning is hidden after the first month below the line.")
		return
	for node: Control in _d_controls_in(warning):
		expect(node.mouse_filter == Control.MOUSE_FILTER_IGNORE, "%s inside %%DebtWarning catches the mouse (mouse_filter %d; C2: display only)." % [node.name, node.mouse_filter])
		expect(node.focus_mode == Control.FOCUS_NONE, "%s inside %%DebtWarning can take the focus (C2)." % node.name)
		expect(node.tooltip_text == "", "%s inside %%DebtWarning has a tooltip (C2)." % node.name)
	var centre := warning.get_global_rect().get_center()
	await _move_to(centre)
	var hovered := root.gui_get_hovered_control()
	expect(hovered == null or not (hovered == warning or warning.is_ancestor_of(hovered)),
			"With the mouse over the warning, the mouse is on %s." % [hovered])
	var before := camera.global_transform
	await _c_wheel(centre)
	expect(_c_camera_moved(camera, before), "A wheel step over the warning did not zoom the camera (C2: it lets clicks through to the city).")


# --- AC-16: the failure window and the stopped clock ---------------------------------------------------------------

func AC16_after_6_months_the_failure_window_is_shown_centred_520_wide_and_titled_City_failed() -> void:
	var copy: Node = await _d_open_city()
	var window := _d_failure_window(copy)
	if window == null:
		return
	expect(not window.is_visible_in_tree(), "%FailureWindow is shown at launch.")
	if not await _d_fail(copy):
		return
	expect(window.is_visible_in_tree(), "%FailureWindow is hidden after 6 months below the line.")
	await _frames(SETTLE_FRAMES)
	var rect := _rect_in_screen(copy, window)
	_expect_px(rect.size.x, FAILURE_WIDTH, "%FailureWindow's width")
	_expect_px(rect.get_center().x, SCREEN_CENTRE.x, "%FailureWindow's centre x (centred on the screen)")
	_expect_px(rect.get_center().y, SCREEN_CENTRE.y, "%FailureWindow's centre y (centred on the screen)")
	expect(_d_titled(window, WINDOW_TITLE), "%FailureWindow has no visible Label reading City failed in its 28-high title bar.")
	var parent := window.get_parent()
	expect(parent != null and parent == _screen(copy), "%%FailureWindow is not a child of Interface/Screen (Contract): its parent is %s." % [parent])
	expect(window.scene_file_path == "res://UI/FailureWindow/FailureWindow.tscn",
			"%%FailureWindow is not an instance of res://UI/FailureWindow/FailureWindow.tscn (it is %s)." % window.scene_file_path)


func AC16_the_failure_window_shows_the_FailureText_of_July_2100_and_a_Start_a_new_city_button() -> void:
	var copy: Node = await _d_open_city()
	var city := _c_unique(copy, "City")
	if city == null or not await _d_fail(copy):
		return
	var text := _d_failure_part(copy, "FailureText")
	var button := _d_failure_part(copy, "NewCityButton")
	if text != null:
		expect_eq(str(text.get("text")), _d_failure_text(float(city.get("EconomyBudget")), "July 2100"), "%FailureText's text")
		expect((text as CanvasItem).is_visible_in_tree(), "%FailureText is hidden.")
	if button != null:
		expect(button is Button, "%NewCityButton is not a Button.")
		expect_eq(str(button.get("text")), NEW_CITY_TEXT, "%NewCityButton's text")
		expect((button as CanvasItem).is_visible_in_tree(), "%NewCityButton is hidden.")


func AC16_after_the_failure_the_warning_is_hidden() -> void:
	var copy: Node = await _d_open_city()
	var warning := _d_warning(copy)
	if warning == null or not await _d_fail(copy):
		return
	expect(not warning.is_visible_in_tree(), "%DebtWarning is shown after the city failed.")


func AC16_the_clock_bar_keeps_July_2100_and_its_progress_through_30_more_seconds() -> void:
	var copy: Node = await _d_open_city()
	var date := _c_bar_part(copy, "DateLabel") as Label
	var progress := _c_bar_part(copy, "MonthProgress") as Range
	var bar := _c_bar(copy)
	if date == null or progress == null or bar == null or not await _d_fail(copy):
		return
	expect_eq(date.text, "July 2100", "%DateLabel right after the failure")
	var at := progress.value
	for i in 3:
		bar.call("Advance", 10.0)
		await process_frame
	expect_eq(date.text, "July 2100", "%DateLabel after 30 more seconds of Advance")
	expect(absf(progress.value - at) < 0.000001, "%%MonthProgress moved after the failure: %s, then %s." % [at, progress.value])
	expect(bool(bar.get("IsStopped")), "%ClockBar.IsStopped is not true after the failure (Contract).")


func AC16_after_the_failure_slow_down_pause_and_speed_up_are_disabled() -> void:
	var copy: Node = await _d_open_city()
	if not await _d_fail(copy):
		return
	for name: String in ["SlowDownButton", "PauseButton", "SpeedUpButton"]:
		var button := _c_bar_part(copy, name) as Button
		if button != null:
			expect(button.disabled, "%%%s is not disabled after the failure." % name)
	var speed := _c_bar_part(copy, "SpeedLabel") as Label
	var pause := _c_bar_part(copy, "PauseButton") as Button
	var date := _c_bar_part(copy, "DateLabel") as Label
	if speed == null or pause == null or date == null:
		return
	var before := speed.text
	await _c_click(pause.get_global_rect().get_center())
	_c_bar(copy).call("Advance", 10.0)
	expect_eq(date.text, "July 2100", "%DateLabel after a click on the disabled pause button and Advance(10)")
	expect_eq(speed.text, before, "%SpeedLabel after the click")


func AC16_after_the_failure_the_clock_bar_raises_no_MonthBegan_and_no_Ticked() -> void:
	var copy: Node = await _d_open_city()
	var bar := _c_bar(copy)
	if bar == null or not await _d_fail(copy):
		return
	var raised := {"MonthBegan": 0, "Ticked": 0}
	bar.connect("MonthBegan", func(_date: Variant) -> void: raised["MonthBegan"] += 1)
	bar.connect("Ticked", func(_seconds: Variant) -> void: raised["Ticked"] += 1)
	for i in 3:
		bar.call("Advance", 10.0)
		await process_frame
	expect_eq(raised, {"MonthBegan": 0, "Ticked": 0}, "The signals %ClockBar raised in 30 seconds of Advance after the failure")


func AC16_after_the_failure_the_Charts_button_still_toggles_the_Charts_window() -> void:
	var copy: Node = await _d_open_city()
	var charts := _c_window(copy)
	var button := _c_button(copy)
	if charts == null or button == null or not await _d_fail(copy):
		return
	expect(not charts.is_visible_in_tree(), "Setup: %ChartsWindow is shown before the Charts button was clicked.")
	await _c_click(button.get_global_rect().get_center())
	expect(charts.is_visible_in_tree(), "After the failure, a click on %ChartsButton did not show %ChartsWindow.")
	await _c_click(button.get_global_rect().get_center())
	expect(not charts.is_visible_in_tree(), "After the failure, a second click on %ChartsButton did not hide %ChartsWindow.")


func AC16_D1_the_failure_window_comes_in_front_of_the_editor_and_the_charts_window_and_the_clock_bar_stays_in_front_of_it() -> void:
	var copy: Node = await _d_open_city()
	var window := _d_failure_window(copy)
	var editor := _window(copy)
	var charts := _c_window(copy)
	var bar := _c_bar(copy)
	if window == null or editor == null or charts == null or bar == null:
		return
	if not await _c_show(copy):
		return
	if not await _d_fail(copy):
		return
	await _frames(SETTLE_FRAMES)
	await _c_expect_front(window, editor, "%FailureWindow", "%CodeEditorWindow", "When the city failed")
	await _c_expect_front(window, charts, "%FailureWindow", "%ChartsWindow", "When the city failed with the Charts window shown")
	expect(_c_drawn_in_front(bar, window), "%ClockBar is drawn behind %FailureWindow (D2: the clock bar stays in front of all three).")


# --- AC-17: the history ----------------------------------------------------------------------------------------------

func AC17_the_last_record_is_July_2100_and_later_Advances_add_none() -> void:
	var copy: Node = await _d_open_city()
	var bar := _c_bar(copy)
	if bar == null or not await _d_fail(copy):
		return
	if not await _c_show(copy):
		return
	var rows := _c_rows(copy)
	expect(rows.size() == 14 and rows[0] == "July 2100", "The table right after the failure is %s; expected 7 rows, July 2100 first." % [rows])
	for i in 3:
		bar.call("Advance", 10.0)
		await process_frame
	rows = _c_rows(copy)
	expect(rows.size() == 14 and rows[0] == "July 2100", "The table after 30 more seconds is %s; expected the same 7 rows, July 2100 first." % [rows])


func AC17_at_5_months_one_Advance_of_25_seconds_adds_one_record_and_runs_one_month_step() -> void:
	var copy: Node = await _d_open_city()
	var bar := _c_bar(copy)
	if bar == null or not await _d_months(copy, 5):
		return
	var window := _d_failure_window(copy)
	if window != null and window.is_visible_in_tree():
		problem("Setup: %FailureWindow is shown after 5 months.")
		return
	if not await _c_show(copy):
		return
	var steps := {"MonthBegan": 0}
	bar.connect("MonthBegan", func(_date: Variant) -> void: steps["MonthBegan"] += 1)
	bar.call("Advance", 25.0)
	await process_frame
	expect_eq(steps["MonthBegan"], 1, "Month steps run by one Advance(25) from June 2100, the city failing at July")
	var rows := _c_rows(copy)
	expect(rows.size() == 14 and rows[0] == "July 2100", "The table after Advance(25) is %s; expected 7 rows (January to July 2100), July first." % [rows])
	var date := _c_bar_part(copy, "DateLabel") as Label
	if date != null:
		expect_eq(date.text, "July 2100", "%DateLabel after Advance(25) from June 2100")


# --- AC-18: the program and the editor ------------------------------------------------------------------------------

func AC18_the_failure_stops_the_applied_program_with_one_console_line() -> void:
	var copy: Node = await _d_open_city()
	var editor := _d_editor(copy)
	if editor == null or not _d_apply(editor, LOOP_PROGRAM):
		return
	if not await _d_fail(copy):
		return
	expect_eq(str(editor.get("RunnerMode")), "None", "%CodeEditor.RunnerMode after the failure")
	var lines := console_lines_of(editor)
	expect(not lines.is_empty() and lines[-1] == FAILED_LINE, "The console's last line after the failure is %s; expected \"%s\"." % [lines[-1] if not lines.is_empty() else "(none)", FAILED_LINE])
	expect_eq(lines.count(FAILED_LINE), 1, "Lines reading \"%s\"" % FAILED_LINE)
	expect(not lines.has(STOPPED_LINE), "The console shows Stop's own \"%s\" (E1: the failure line takes its place): %s" % [STOPPED_LINE, lines])
	expect(lines.count("tick") >= 6, "Setup: the applied program printed tick %d times before the failure; expected once a month." % lines.count("tick"))
	var apply := editor_button(editor, "ApplyButton")
	if apply != null:
		expect_eq(apply.text, "Apply", "%ApplyButton's text after the failure")


func AC18_nothing_more_is_printed_through_30_more_seconds() -> void:
	var copy: Node = await _d_open_city()
	var editor := _d_editor(copy)
	var bar := _c_bar(copy)
	if editor == null or bar == null or not _d_apply(editor, LOOP_PROGRAM):
		return
	if not await _d_fail(copy):
		return
	var before := console_lines_of(editor)
	for i in 3:
		bar.call("Advance", 10.0)
		await process_frame
	expect_eq(console_lines_of(editor), before, "The console after 30 more seconds of Advance")
	expect_eq(str(editor.get("RunnerMode")), "None", "%CodeEditor.RunnerMode after 30 more seconds")


func AC18_after_the_failure_Run_is_disabled_and_F5_does_nothing() -> void:
	var copy: Node = await _d_open_city()
	var editor := _d_editor(copy)
	var bar := _c_bar(copy)
	if editor == null or bar == null or not _d_apply(editor, LOOP_PROGRAM):
		return
	if not await _d_fail(copy):
		return
	var run := editor_button(editor, "RunButton")
	if run != null:
		expect(run.disabled, "%RunButton is not disabled after the failure.")
	var before := console_lines_of(editor)
	_d_key(copy, KEY_F5)
	await process_frame
	bar.call("Advance", 1.0)
	await process_frame
	expect_eq(str(editor.get("RunnerMode")), "None", "%CodeEditor.RunnerMode after F5")
	expect_eq(console_lines_of(editor), before, "The console after F5")


func AC18_after_the_failure_Apply_with_valid_code_saves_it_and_starts_nothing() -> void:
	var folder := check_folder()
	var copy: Node = await _d_open_city(folder)
	var editor := _d_editor(copy)
	var bar := _c_bar(copy)
	if editor == null or bar == null or not _d_apply(editor, LOOP_PROGRAM):
		return
	if not await _d_fail(copy):
		return
	if not _d_apply(editor, SAVED_PROGRAM):
		return
	await process_frame
	expect_eq(_d_saved_main(folder), SAVED_PROGRAM, "main.ai in the save folder after Apply")
	var lines := console_lines_of(editor)
	expect(not lines.is_empty() and lines[-1] == SAVED_LINE, "The console's last line after Apply is %s; expected \"%s\"." % [lines[-1] if not lines.is_empty() else "(none)", SAVED_LINE])
	var apply := editor_button(editor, "ApplyButton")
	if apply != null:
		expect_eq(apply.text, "Apply", "%ApplyButton's text after Apply")
	expect_eq(str(editor.get("RunnerMode")), "None", "%CodeEditor.RunnerMode after Apply")
	bar.call("Advance", 10.0)
	await process_frame
	expect(not console_lines_of(editor).has("new city"), "The saved program ran after Apply on the failed city.")


func AC18_after_the_failure_Apply_with_a_parse_error_shows_it_and_writes_nothing() -> void:
	var folder := check_folder()
	var copy: Node = await _d_open_city(folder)
	var editor := _d_editor(copy)
	if editor == null or not _d_apply(editor, LOOP_PROGRAM):
		return
	if not await _d_fail(copy):
		return
	var saved := _d_saved_main(folder)
	if saved != LOOP_PROGRAM:
		problem("Setup: main.ai in the save folder after the first Apply is %s." % [saved])
		return
	if not _d_apply(editor, BROKEN_PROGRAM):
		return
	await process_frame
	expect_eq(_d_saved_main(folder), LOOP_PROGRAM, "main.ai in the save folder after Apply with a parse error")
	var lines := console_lines_of(editor)
	expect(not lines.is_empty() and RegEx.create_from_string(ERROR_LINE).search(lines[-1]) != null,
			"The console's last line after Apply with a parse error is %s; expected the error (file:line:column: message)." % [lines[-1] if not lines.is_empty() else "(none)"])
	expect_eq(str(editor.get("RunnerMode")), "None", "%CodeEditor.RunnerMode after Apply with a parse error")


# --- AC-19: the rest stays usable -------------------------------------------------------------------------------------

func AC19_after_the_failure_ctrl_tab_hides_and_shows_the_editor() -> void:
	var copy: Node = await _d_open_city()
	var editor := _window(copy)
	if editor == null or not await _d_fail(copy):
		return
	expect(editor.is_visible_in_tree(), "Setup: %CodeEditorWindow is hidden right after the failure.")
	await _ctrl_tab()
	expect(not editor.is_visible_in_tree(), "After the failure, Ctrl+Tab did not hide %CodeEditorWindow.")
	await _ctrl_tab()
	expect(editor.is_visible_in_tree(), "After the failure, a second Ctrl+Tab did not show %CodeEditorWindow.")


func AC19_after_the_failure_ctrl_G_shows_and_hides_the_charts_window() -> void:
	var copy: Node = await _d_open_city()
	var charts := _c_window(copy)
	if charts == null or not await _d_fail(copy):
		return
	await _c_ctrl_g()
	expect(charts.is_visible_in_tree(), "After the failure, Ctrl+G did not show %ChartsWindow.")
	await _c_ctrl_g()
	expect(not charts.is_visible_in_tree(), "After the failure, a second Ctrl+G did not hide %ChartsWindow.")


func AC19_pressing_the_editor_brings_it_in_front_of_the_failure_window() -> void:
	var copy: Node = await _d_open_city()
	var window := _d_failure_window(copy)
	var editor := _window(copy)
	if window == null or editor == null or not await _d_fail(copy):
		return
	await _frames(SETTLE_FRAMES)
	# The editor's title bar at (344, 95) lies outside the failure window (centred, 520 wide).
	await _c_click(START + GRAB)
	await _c_expect_front(editor, window, "%CodeEditorWindow", "%FailureWindow", "After a click on the editor's title bar")
	expect(window.is_visible_in_tree(), "A click on the editor hid %FailureWindow.")
	# D2: "the one shown or pressed last is in front": the Charts window shown after the failure comes in front of it too.
	var charts := _c_window(copy)
	if charts == null or not await _c_show(copy):
		return
	await _c_expect_front(charts, window, "%ChartsWindow", "%FailureWindow", "After the Charts window was shown after the failure")

func AC19_the_failure_window_moves_by_its_title_bar() -> void:
	var copy: Node = await _d_open_city()
	var window := _d_failure_window(copy)
	if window == null or not await _d_fail(copy):
		return
	await _frames(SETTLE_FRAMES)
	var start := _top_left(copy, window)
	var press := _d_title_point(copy, window)
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + STEP)
	await _move_to(press + DRAGGED)
	await _release(MOUSE_BUTTON_LEFT)
	var at := _top_left(copy, window)
	expect(at.distance_to(start + DRAGGED) <= PX, "After a title-bar drag of (-50, +30), %%FailureWindow's top-left is %s; expected %s." % [at, start + DRAGGED])


func AC19_the_failure_window_has_no_way_to_close() -> void:
	var copy: Node = await _d_open_city()
	var window := _d_failure_window(copy)
	if window == null or not await _d_fail(copy):
		return
	await _frames(SETTLE_FRAMES)
	for name: String in ["CloseDot", "MinimizeDot", "ZoomDot"]:
		var dot := window.get_node_or_null("%" + name) as Control
		if dot == null:
			problem("%%FailureWindow has no %%%s (D1: its red, yellow and green dots, as on the other windows)." % name)
			continue
		var size := window.size
		await _c_click(dot.get_global_rect().get_center())
		expect(window.is_visible_in_tree(), "A click on %%FailureWindow's %%%s hid it." % name)
		expect(window.size.distance_to(size) <= PX, "A click on %%FailureWindow's %%%s changed its size." % name)
	_send(_key_event(KEY_ESCAPE, true))
	_send(_key_event(KEY_ESCAPE, false))
	await process_frame
	expect(window.is_visible_in_tree(), "Escape hid %FailureWindow.")
	await _ctrl_tab()
	await _ctrl_tab()
	await _c_ctrl_g()
	await _c_ctrl_g()
	expect(window.is_visible_in_tree(), "Ctrl+Tab or Ctrl+G hid %FailureWindow.")
	for node in window.find_children("*", "Button", true, false):
		var button := node as Button
		expect(button.name == "NewCityButton" or not button.is_visible_in_tree(),
				"%%FailureWindow shows a button %s (%s) besides Start a new city." % [button.name, button.text])


func AC19_after_the_failure_holding_W_pans_the_camera() -> void:
	var copy: Node = await _d_open_city()
	var camera := _c_camera(copy)
	var code := _code_input(copy)
	if camera == null or code == null or not await _d_fail(copy):
		return
	# Spec 027: the camera keys act while the code area does not have the focus.
	code.release_focus()
	await process_frame
	var before := camera.global_transform
	_send(_key_event(KEY_W, true))
	await _frames(10)
	_send(_key_event(KEY_W, false))
	await process_frame
	expect(_c_camera_moved(camera, before), "After the failure, holding W for 10 frames did not move the camera.")


func AC19_the_cell_label_is_hidden_over_the_failure_window() -> void:
	var copy: Node = await _d_open_city()
	var window := _d_failure_window(copy)
	var editor := _window(copy)
	var label := copy.get_node_or_null("%CellLabel") as Control if copy != null else null
	if window == null or editor == null or label == null:
		problem("Setup: the City stage has no %FailureWindow, %CodeEditorWindow or %CellLabel.")
		return
	if not await _d_fail(copy):
		return
	await _ctrl_tab()
	await _move_to(CITY_SPOT)
	await _frames(2)
	if not label.is_visible_in_tree():
		problem("Setup: with the editor hidden and the mouse over the city at %s, %%CellLabel is hidden." % CITY_SPOT)
		return
	await _move_to(window.get_global_rect().get_center())
	await _frames(2)
	expect(not label.is_visible_in_tree(), "With the mouse over %FailureWindow's centre, %CellLabel is shown.")
	await _move_to(_d_title_point(copy, window))
	await _frames(2)
	expect(not label.is_visible_in_tree(), "With the mouse over %FailureWindow's title bar, %CellLabel is shown.")
	await _move_to(CITY_SPOT)
	await _frames(2)
	expect(label.is_visible_in_tree(), "With the mouse back over the city at %s, %%CellLabel is hidden." % CITY_SPOT)


# --- AC-20: Start a new city ---------------------------------------------------------------------------------------

func AC20_start_a_new_city_starts_the_clock_over_at_January_2100_1x_running() -> void:
	var stage: Node = await _d_new_city_after_apply()
	if stage == null:
		return
	var date := _c_bar_part(stage, "DateLabel") as Label
	var speed := _c_bar_part(stage, "SpeedLabel") as Label
	var bar := _c_bar(stage)
	if date == null or speed == null or bar == null:
		return
	expect_eq(date.text, "January 2100", "%DateLabel after Start a new city")
	expect_eq(speed.text, "1×", "%SpeedLabel after Start a new city")
	expect(not bool(bar.get("IsPaused")), "%ClockBar is paused after Start a new city.")
	expect(not bool(bar.get("IsStopped")), "%ClockBar is stopped after Start a new city.")
	for name: String in ["SlowDownButton", "PauseButton", "SpeedUpButton"]:
		var button := _c_bar_part(stage, name) as Button
		if button != null:
			expect(not button.disabled, "%%%s is disabled after Start a new city." % name)
	bar.call("Advance", 10.0)
	await process_frame
	expect_eq(date.text, "February 2100", "%DateLabel after Start a new city and Advance(10)")


func AC20_start_a_new_city_gives_the_City_node_its_scene_values_not_failed_and_no_district() -> void:
	var stage: Node = await _d_new_city_after_apply()
	if stage == null:
		return
	var city := _c_unique(stage, "City")
	if city == null:
		return
	expect_eq(float(city.get("EconomyBudget")), 10000.0, "%City.EconomyBudget after Start a new city")
	expect_eq(int(city.get("PopulationCount")), 100, "%City.PopulationCount after Start a new city")
	expect_eq(int(city.get("HousingBuildingCount")), 20, "%City.HousingBuildingCount after Start a new city")
	expect_eq(float(city.get("PopulationHappiness")), 50.0, "%City.PopulationHappiness after Start a new city")
	var panel := _d_panel(stage)
	if panel == null:
		return
	expect_eq(_d_panel_value(panel, "Economy", "debt_months"), "0", "Modules panel, Economy: debt_months after Start a new city")
	expect_eq(_d_panel_value(panel, "Administration", "district_count"), "0", "Modules panel, Administration: district_count after Start a new city")
	var fires := stage.get_node_or_null("%Fires")
	if fires != null:
		expect_eq(fires.get_child_count(), 0, "Fire markers under %Fires after Start a new city")
	var window := _d_failure_window(stage)
	var bar := _c_bar(stage)
	if bar == null:
		return
	for i in 6:
		bar.call("Advance", 10.0)
		await process_frame
	if window != null:
		expect(not window.is_visible_in_tree(), "%FailureWindow is shown 6 months after Start a new city (the new city starts at budget 10000, not failed).")


func AC20_start_a_new_city_leaves_one_record_January_2100_and_hides_the_charts_failure_window_and_warning() -> void:
	var stage: Node = await _d_new_city_after_apply(true)
	if stage == null:
		return
	var window := _d_failure_window(stage)
	var warning := _d_warning(stage)
	var charts := _c_window(stage)
	if window != null:
		expect(not window.is_visible_in_tree(), "%FailureWindow is shown after Start a new city.")
	if warning != null:
		expect(not warning.is_visible_in_tree(), "%DebtWarning is shown after Start a new city.")
	if charts == null:
		return
	expect(not charts.is_visible_in_tree(), "%ChartsWindow is shown after Start a new city (G1: hidden, as at launch).")
	if not await _c_show(stage):
		return
	expect_eq(_c_rows(stage), ["January 2100", "100"] as Array[String], "The Charts table after Start a new city (Population selected)")


func AC20_start_a_new_city_shows_the_editor_centred_with_the_saved_code_and_runs_it() -> void:
	var stage: Node = await _d_new_city_after_apply()
	if stage == null:
		return
	var window := _window(stage)
	var code := _code_input(stage)
	var editor := _d_editor(stage)
	if window == null or code == null or editor == null:
		return
	expect(window.is_visible_in_tree(), "%CodeEditorWindow is hidden after Start a new city.")
	_expect_top_left(stage, window, START, "after Start a new city (centred, as at launch)")
	_expect_size(window, START_SIZE, "after Start a new city")
	expect_eq(code.text, SAVED_PROGRAM, "%CodeInput's text after Start a new city (the code saved by Apply; the text typed after it is gone)")
	var lines := console_lines_of(editor)
	expect(not lines.has(FAILED_LINE) and not lines.has(SAVED_LINE), "The console after Start a new city still shows the old city's lines: %s" % [lines])
	expect_eq(str(editor.get("RunnerMode")), "Always", "%CodeEditor.RunnerMode after Start a new city (the saved code applied, as at launch)")
	var run := editor_button(editor, "RunButton")
	if run != null:
		expect(not run.disabled, "%RunButton is still disabled after Start a new city.")
	advance_clock(stage, 1.0)
	await process_frame
	expect(console_lines_of(editor).has("new city"), "The saved program's first print did not reach the console after Start a new city: %s" % [console_lines_of(editor)])


func AC20_G2_start_a_new_city_keeps_the_game_windows_size_and_position() -> void:
	var copy: Node = await _d_open_city()
	if copy == null or not await _d_fail(copy):
		return
	root.size = Vector2i(1280, 720)
	await _frames(SETTLE_FRAMES)
	var size := root.size
	var position := root.position
	var mode := root.mode
	if not await _d_press_new_city(copy):
		return
	expect_eq(root.size, size, "The game window's size after Start a new city")
	expect_eq(root.position, position, "The game window's position after Start a new city")
	expect_eq(root.mode, mode, "The game window's mode after Start a new city")


# --- AC-21: the Modules panel and the sandbox ------------------------------------------------------------------------

func AC21_the_Modules_panel_ends_Economy_with_debt_months_and_debt_limit_reading_minus_5000() -> void:
	var copy: Node = await _d_open_city()
	var panel := _d_panel(copy)
	if panel == null:
		return
	# The section lists its variables (name, value) and then its methods: the two rows come right after
	# high_tech_export_price's and right before set_tax_rate.
	var texts := _d_section_texts(panel, "Economy")
	var at := texts.find("debt_months")
	expect(at >= 2 and texts[at - 2] == "high_tech_export_price" and at + 4 < texts.size() and texts[at + 2] == "debt_limit"
			and texts[at + 4] == "set_tax_rate(module, rate)",
			"The Economy section of the Modules panel does not end its variables with debt_months and debt_limit: %s" % [texts])
	expect_eq(_d_panel_value(panel, "Economy", "debt_limit"), "-5000", "Modules panel, Economy: debt_limit")
	expect_eq(_d_panel_value(panel, "Economy", "debt_months"), "0", "Modules panel, Economy: debt_months at launch")
	await _d_months(copy, 3)
	_d_refresh(panel)
	expect_eq(_d_panel_value(panel, "Economy", "debt_months"), "3", "Modules panel, Economy: debt_months after 3 months below the line")


func AC21_the_sandbox_Economy_box_ends_with_debt_months_and_debt_limit() -> void:
	var sandbox: Node = await _open_sandbox()
	var boxes := _c_unique(sandbox, "ModuleBoxes")
	if boxes == null:
		return
	var box: Control = null
	for child in boxes.get_children():
		for node in child.find_children("*", "Label", true, false):
			if (node as Label).text == "Economy":
				box = child as Control
	if box == null:
		problem("%ModuleBoxes has no box titled Economy.")
		return
	if box.has_method("Refresh"):
		box.call("Refresh")
	var texts: Array[String] = []
	for node in box.find_children("*", "Label", true, false):
		if (node as Label).text != "":
			texts.append((node as Label).text)
	var at := texts.find("debt_months")
	expect(at >= 0 and texts.find("debt_limit") == at + 2 and texts.size() == at + 4,
			"The sandbox's Economy box does not end with debt_months and debt_limit and their values: %s" % [texts])
	if at >= 0 and texts.size() == at + 4:
		expect_eq(texts[at + 3], "-5000", "The sandbox's Economy box: the value of debt_limit")


func AC21_H1_the_sandbox_shows_no_failure_window_and_no_warning_after_6_months_below_the_line() -> void:
	var sandbox: Node = await _open_sandbox()
	var city := _c_unique(sandbox, "City")
	var bar := _c_bar(sandbox)
	if city == null or bar == null:
		return
	city.set("EconomyBudget", DEEP)
	var raised := {"MonthBegan": 0}
	bar.connect("MonthBegan", func(_date: Variant) -> void: raised["MonthBegan"] += 1)
	for i in 8:
		bar.call("Advance", 10.0)
		await process_frame
	expect(sandbox.get_node_or_null("%FailureWindow") == null or not (sandbox.get_node("%FailureWindow") as CanvasItem).is_visible_in_tree(),
			"The sandbox shows a failure window.")
	var warning := bar.get_node_or_null("%DebtWarning") as CanvasItem
	expect(warning == null or not warning.is_visible_in_tree(), "The sandbox shows the deep-debt warning.")
	expect_eq(raised["MonthBegan"], 8, "Months begun on the sandbox's clock in 80 seconds (H1: no stopped clock)")
	var date := _c_bar_part(sandbox, "DateLabel") as Label
	if date != null:
		expect_eq(date.text, "September 2100", "The sandbox's %DateLabel after 80 seconds")


# --- Helpers ---------------------------------------------------------------------------------------------------------

## A copy of the City stage with EconomyBudget -1000000 on its City node. Null, with the problem reported, when it cannot be made.
func _d_open_city(folder: String = "") -> Node:
	await _release_everything()
	var stage := open_city_stage(Callable(), folder)
	if stage == null:
		return null
	await _frames(SETTLE_FRAMES)
	var city := stage.get_node_or_null("%City")
	if city == null:
		problem("The City stage has no node with the scene-unique name City.")
		return null
	city.set("EconomyBudget", DEEP)
	return stage


## `count` months, each one %ClockBar.Advance(10) followed by a frame. False, with the problem reported, when there is no clock bar.
func _d_months(copy: Node, count: int) -> bool:
	if copy == null:
		return false
	for i in count:
		if not advance_clock(copy, 10.0):
			return false
		await process_frame
	return true


## The 6 months that make the copy's city fail (July 2100 begins). False, with the problem reported, when the failure
## window is not shown then.
func _d_fail(copy: Node) -> bool:
	if not await _d_months(copy, 6):
		return false
	var window := _d_failure_window(copy)
	if window == null:
		return false
	if not window.is_visible_in_tree():
		problem("Setup: %FailureWindow is not shown after 6 months below the line (AC-16).")
		return false
	return true


func _d_warning(copy: Node) -> Control:
	var bar := _c_bar(copy)
	if bar == null:
		return null
	var node := bar.get_node_or_null("%DebtWarning")
	if node == null:
		problem("%ClockBar has no node with the scene-unique name DebtWarning (C2: it belongs to ClockBar.tscn).")
		return null
	if not node is Control:
		problem("%%DebtWarning is a %s, not a Control." % node.get_class())
		return null
	return node as Control


## The Label of the warning: %DebtWarning itself when it is one, else the one visible Label inside it (the first when none is visible).
func _d_warning_label(copy: Node) -> Label:
	var warning := _d_warning(copy)
	if warning == null:
		return null
	if warning is Label:
		return warning as Label
	var found: Label = null
	for node in warning.find_children("*", "Label", true, false):
		if found == null or ((node as Label).is_visible_in_tree() and not found.is_visible_in_tree()):
			found = node as Label
	if found == null:
		problem("%DebtWarning holds no Label.")
	return found


## The card's StyleBoxFlat: the panel of a PanelContainer or Panel, the normal box of a Label.
func _d_card_box(warning: Control) -> StyleBoxFlat:
	var box: StyleBox = null
	if warning is PanelContainer or warning is Panel:
		box = warning.get_theme_stylebox("panel")
	elif warning is Label:
		box = warning.get_theme_stylebox("normal")
	if not box is StyleBoxFlat:
		problem("%%DebtWarning (a %s) draws no StyleBoxFlat card (C2: a small white card)." % warning.get_class())
		return null
	return box as StyleBoxFlat


func _d_font_path(font: Font) -> String:
	if font == null:
		return "(none)"
	if font is FontVariation and (font as FontVariation).base_font != null:
		return _d_font_path((font as FontVariation).base_font)
	if font is SystemFont:
		return "(a SystemFont)"
	return font.resource_path


func _d_controls_in(root_control: Control) -> Array[Control]:
	var found: Array[Control] = [root_control]
	for node in root_control.find_children("*", "Control", true, false):
		found.append(node as Control)
	return found


func _d_failure_window(copy: Node) -> Control:
	var node := _c_unique(copy, "FailureWindow")
	if node != null and not node is Control:
		problem("%%FailureWindow is a %s, not a Control." % node.get_class())
		return null
	return node as Control


func _d_failure_part(copy: Node, node_name: String) -> Node:
	var window := _d_failure_window(copy)
	if window == null:
		return null
	var node := window.get_node_or_null("%" + node_name)
	if node == null:
		problem("%%FailureWindow has no node with the scene-unique name %s." % node_name)
	return node


## A visible Label reading `title` in the window's 28-high title bar.
func _d_titled(window: Control, title: String) -> bool:
	for node in window.find_children("*", "Label", true, false):
		var label := node as Label
		if label.text == title and label.is_visible_in_tree():
			var at := label.get_global_rect().get_center().y - window.get_global_rect().position.y
			if at >= 0.0 and at <= TITLE_BAR_HEIGHT:
				return true
	return false


## A title-bar point of the window: 60 in from its right edge, 14 down (clear of the dots on the left and the title text).
func _d_title_point(copy: Node, window: Control) -> Vector2:
	var rect := _rect_in_screen(copy, window)
	return Vector2(rect.end.x - 60.0, rect.position.y + 14.0)


## A6, written as the spec says: L and B as the Charts table writes values (at most two decimals, no trailing zeros).
func _d_failure_text(budget: float, month: String) -> String:
	return "The budget ended below -5000 for 6 months in a row.\nThe city failed in %s with a budget of %s." % [month, _d_value_text(budget)]


func _d_value_text(value: float) -> String:
	var rounded := snappedf(value, 0.01)
	var text := "%.2f" % rounded
	text = text.rstrip("0").rstrip(".")
	return "0" if text == "-0" else text


func _d_editor(copy: Node) -> Node:
	var window := _window(copy)
	if window == null:
		return null
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
	return editor


## Puts `program` in %CodeInput and presses Apply (press_apply). False, with the problem reported, when that cannot be done.
func _d_apply(editor: Node, program: String) -> bool:
	var code := editor.get_node_or_null("%CodeInput") as CodeEdit
	if code == null:
		problem("The code editor has no CodeEdit with the scene-unique name CodeInput.")
		return false
	code.text = program
	return press_apply(editor)


## The text of main.ai in the save folder, or "(none)".
func _d_saved_main(folder: String) -> String:
	var path := folder.path_join("main.ai")
	if not FileAccess.file_exists(path):
		return "(none)"
	return FileAccess.get_file_as_string(path)


func _d_key(copy: Node, keycode: Key) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = keycode
		event.physical_keycode = keycode
		event.pressed = pressed
		copy.get_viewport().push_input(event)


func _d_release_keys() -> void:
	for key: Key in [KEY_W, KEY_ESCAPE, KEY_F5, KEY_G, KEY_TAB, KEY_CTRL]:
		if Input.is_physical_key_pressed(key) or Input.is_key_pressed(key):
			_send(_key_event(key, false))
	await process_frame


## The copy of CityStage.tscn in the tree now (the last one, not being freed), for the checks after Start a new city.
func _d_live_stage() -> Node:
	var found: Node = null
	for child in root.get_children():
		if child.scene_file_path == CITY_STAGE_SCENE and not child.is_queued_for_deletion():
			found = child
	if found == null:
		problem("No copy of the City stage is in the tree after Start a new city.")
	return found


## A real click on %NewCityButton, then a few frames. False, with the problem reported, when there is no such button.
func _d_press_new_city(copy: Node) -> bool:
	var button := _d_failure_part(copy, "NewCityButton") as Button
	if button == null:
		return false
	await _c_click(button.get_global_rect().get_center())
	await _frames(SETTLE_FRAMES)
	return true


## AC-20's setup: a district created by a Run before the failure, an applied program that prints in a loop, the failure,
## a fire started by the host, AC-18's Apply (SAVED_PROGRAM, written to the check's own folder), text typed after it and
## never applied, the Charts window shown when `charts`, then a click on Start a new city. Returns the stage in the tree
## then, or null with the problem reported.
func _d_new_city_after_apply(charts: bool = false) -> Node:
	var folder := check_folder()
	var copy: Node = await _d_open_city(folder)
	var editor := _d_editor(copy)
	var city := _c_unique(copy, "City")
	var panel := _d_panel(copy)
	if editor == null or city == null or panel == null:
		return null
	var created := run_once(editor, "import Administration\nprint(Administration.create_district(\"North\", -1, -1, 1, 1, ZoneType.HOUSING))")
	if created != (["true"] as Array[String]):
		problem("Setup: the Run that creates a district printed %s, not true." % [created])
		return null
	_d_refresh(panel)
	if _d_panel_value(panel, "Administration", "district_count") != "1":
		problem("Setup: after the Run, the Modules panel shows district_count %s, not 1." % _d_panel_value(panel, "Administration", "district_count"))
		return null
	if not _d_apply(editor, LOOP_PROGRAM) or not await _d_fail(copy):
		return null
	if city.has_method("StartFire"):
		city.call("StartFire", 0, 0)
	if not _d_apply(editor, SAVED_PROGRAM):
		return null
	if _d_saved_main(folder) != SAVED_PROGRAM:
		problem("Setup: main.ai in the save folder after Apply is %s (AC-18)." % [_d_saved_main(folder)])
		return null
	var code := editor.get_node_or_null("%CodeInput") as CodeEdit
	code.text = TYPED_LATER
	if charts:
		if not await _c_show(copy):
			return null
		# D2: the Charts window, shown last, is in front of the failure window, and centred (1100 x 640) it covers the
		# whole of it. As a player would, drag the Charts window by its title bar down below the failure window, so it
		# stays shown but no longer covers Start a new city.
		var window := _d_failure_window(copy)
		var charts_window := _c_window(copy)
		if window == null or charts_window == null:
			return null
		var grab := _d_title_point(copy, charts_window)
		var below := _rect_in_screen(copy, window).end.y + 10.0 - _rect_in_screen(copy, charts_window).position.y
		await _press(grab, MOUSE_BUTTON_LEFT)
		await _move_to(grab + STEP)
		await _move_to(grab + Vector2(0, below))
		await _release(MOUSE_BUTTON_LEFT)
		await _frames(SETTLE_FRAMES)
		if not charts_window.is_visible_in_tree() or _rect_in_screen(copy, charts_window).position.y < _rect_in_screen(copy, window).end.y:
			problem("Setup: %%ChartsWindow could not be dragged below %%FailureWindow (its rect is %s); it must stay shown until Start a new city." % _rect_in_screen(copy, charts_window))
			return null
	if not await _d_press_new_city(copy):
		return null
	return _d_live_stage()


## %ModulesPanel of the stage's code editor.
func _d_panel(copy: Node) -> Node:
	var editor := _d_editor(copy)
	if editor == null:
		return null
	var panel := editor.get_node_or_null("%ModulesPanel")
	if panel == null:
		problem("The code editor has no node with the scene-unique name ModulesPanel.")
	return panel


func _d_refresh(panel: Node) -> void:
	if panel.has_method("Refresh"):
		panel.call("Refresh")


func _d_section(panel: Node, title: String) -> FoldableContainer:
	for node in panel.find_children("*", "FoldableContainer", true, false):
		if (node as FoldableContainer).title == title:
			var section := node as FoldableContainer
			section.folded = false
			section.notification(Container.NOTIFICATION_SORT_CHILDREN)
			return section
	problem("%%ModulesPanel has no section titled %s." % title)
	return null


## The visible label texts of a section, in tree order (name, value, name, value ...).
func _d_section_texts(panel: Node, title: String) -> Array[String]:
	var texts: Array[String] = []
	var section := _d_section(panel, title)
	if section == null:
		return texts
	_d_refresh(panel)
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and label.text != "":
			texts.append(label.text)
	return texts


func _d_panel_value(panel: Node, title: String, name: String) -> String:
	var texts := _d_section_texts(panel, title)
	var at := texts.find(name)
	if at < 0 or at + 1 >= texts.size():
		problem("The section %s shows no value next to %s: its texts are %s." % [title, name, texts])
		return "(none)"
	return texts[at + 1]
