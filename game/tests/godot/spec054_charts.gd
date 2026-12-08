extends "res://tests/godot/spec028_move_editor_window.gd"
## Spec 054 - Charts: a Charts window shows the month-by-month history of 18 key indicators since launch, as a line chart
## and a table. The criteria about the game, "In the game": AC-10 to AC-19 (AC-19's file scan is in
## Game/ChartsGameTests.cs, without Godot). The Scripting criteria AC-1 to AC-9 are in
## game/tests/ProjectH.Scripting.Tests/Charts/CityHistoryTests.cs.
##
## This script extends spec 028's checks for their copies, real frames and input in game units (_open_city, _open_sandbox,
## _close, _screen, _frames, _focus, _press, _release, _move_to, _send, _key_event, _ctrl_tab, SCREEN, GRAB, TITLE_BAR_HEIGHT,
## GRASP, PX, SETTLE_FRAMES) and, like them, lets real frames pass (`await process_frame`) after every event, so the window
## may update in an input handler, a signal or its next frame. It runs only its own checks (`_run_all` below).
##
## As the spec says, and how these checks read it:
## - "the City stage" is a new copy of CityStage.tscn (open_city_stage), the starting city (100 people, budget 10000);
##   every check has chance events off (checks.gd, D-171). "The sandbox" is a new copy of Sandbox.tscn;
## - the clock passes with %ClockBar.Advance(seconds), as the bar does every frame (10 s at 1x is one month); "within one
##   frame" is one `await process_frame` after it;
## - "a click on the button" is a real left press and release at the centre of %ChartsButton; "shows the window" is
##   %ChartsWindow visible in the tree; "Ctrl+G" is a key press of G (keycode and physical key) with Ctrl, then its release;
## - "the table" is %TableRows' visible Label texts in tree order (month, value, month, value …, latest first); "rows"
##   are pairs of them. "The list" is %IndicatorList: an ItemList's item texts, or else the texts of the visible Labels and
##   Buttons inside it, in tree order. "Clicking a label" is a real click at the centre of its item (ItemList) or of the
##   last control in the list with that text (the label Population comes after the header Population);
## - "the chart's points" is %Chart's `Points` property (one Vector2 per drawn point, in %Chart's own coordinates, oldest
##   first); "a dot in the middle" is a point within 1 unit of the middle of %Chart's width;
## - a value in the table is right when it is written as C6 says (digits, at most two decimals, no trailing zeros, no
##   "-0") and lies within 0.005 of the value read from %City; the expected month texts are written here;
## - "in front of" is what receives the mouse at a point both cover (Viewport.gui_get_hovered_control) and the draw order
##   (canvas layer, then z index, then tree order), both;
## - positions are in game units on "the screen" (Interface/Screen on the City stage, the sandbox root on the sandbox);
##   the window is 1100 x 640 and starts centred at (410, 220) on the 1920 x 1080 screen; "a title-bar point" is (200, 14)
##   from its top-left (its title bar is 28 high); spec 028's limits (M2) give a top from 0 to 1052 and a left from
##   80 - 1100 = -1020 to 1840.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec054_charts.gd

## C1: the window's size, and its centred top-left on the 1920 x 1080 screen.
const CHARTS_SIZE := Vector2(1100, 640)
const CHARTS_START := (SCREEN - CHARTS_SIZE) / 2.0

## C2: the button and the window's names (Contract).
const CHARTS_ACTION := "toggle_charts"
const BUTTON_GAP := 8.0
const BUTTON_HEIGHT := 24.0
const BUTTON_PADDING := 8.0
const BUTTON_TEXT := "Charts"
const BUTTON_FONT_SIZE := 13
const TEXT_COLOUR := "#1D1D1F"
const HOVER_FILL := "#E8E8ED"
const PRESSED_FILL := "#D2D2D7"
const BUTTON_RADIUS := 6
const TABLE_FONT_SIZE := 13

## Table A, written here from the spec: the list's texts, each group's header before its labels (C4).
const GROUPS := {
	"Population": ["Population", "Happiness", "Employment rate"],
	"Economy": ["Budget", "Income", "Expenses", "Profit"],
	"Demand": ["Housing demand", "Commercial demand", "Basic industry demand", "Intermediate industry demand",
			"High-tech industry demand", "Office demand"],
	"Prices": ["Basic goods export price", "Processed goods export price", "High-tech export price", "Utility import price",
			"Utility export price"],
}
const GROUP_ORDER: Array[String] = ["Population", "Economy", "Demand", "Prices"]

## A point of the City stage's screen over the city, left of the Charts window and outside the editor window (spec 027's
## CITY_POINT, (40, 324) window pixels at 1152 x 648, in game units).
const CITY_SPOT := Vector2(60, 540)

## The keys this script holds, released after every check.
const CHARTS_KEYS: Array[Key] = [KEY_G, KEY_W, KEY_TAB, KEY_CTRL]

const CHARTS_CHECKS: Array[String] = [
	"AC10_right_after_launch_the_history_has_one_record_January_2100_with_population_100_and_budget_10000",
	"AC10_when_February_2100_begins_there_are_2_records_the_second_with_the_values_right_after_that_step",
	"AC10_while_the_clock_is_paused_no_record_is_added",
	"AC10_B2_one_frame_that_crosses_twelve_months_records_each_month_in_date_order_into_the_next_year",
	"AC11_the_clock_bar_has_a_ChartsButton_in_ClockBar_tscn_reading_Charts_8_right_of_the_speed_label_and_centred_on_the_card",
	"AC11_the_month_progress_bar_still_runs_from_the_date_left_edge_to_the_speed_label_right_edge",
	"AC11_C2_the_button_is_Inter_Regular_13_in_1D1D1F_24_high_with_8_padding_and_never_takes_the_focus",
	"AC11_C2_the_button_draws_no_fill_or_focus_outline_a_E8E8ED_box_under_the_mouse_and_a_D2D2D7_box_held_down",
	"AC11_ChartsWindow_is_hidden_at_launch_a_click_on_the_button_shows_it_and_a_second_click_hides_it",
	"AC11_a_click_on_the_button_leaves_the_focus_in_the_code_area",
	"AC11_toggle_charts_has_exactly_one_event_ctrl_G",
	"AC11_ctrl_G_shows_the_window_and_hides_it_again",
	"AC11_ctrl_G_with_the_focus_in_the_code_area_toggles_the_window_and_types_nothing",
	"AC11_C2_ctrl_G_matched_exactly_and_never_on_a_held_keys_repeat",
	"AC11_ctrl_tab_shows_and_hides_the_editor_and_leaves_the_charts_window_as_it_is",
	"AC11_with_the_New_File_dialog_open_ctrl_G_does_nothing",
	"AC12_shown_for_the_first_time_the_window_is_centred_1100_by_640_game_units_and_titled_Charts",
	"AC12_the_list_shows_the_four_headers_and_the_18_labels_in_order_with_Population_selected",
	"AC12_the_chart_has_1_dot_in_the_middle_and_the_table_1_row_January_2100_and_100",
	"AC12_FirstMonth_reads_January_2100_LastMonth_is_empty_and_the_scale_reads_0_and_100",
	"AC12_C9_the_table_is_JetBrains_Mono_Regular_13",
	"AC13_after_three_months_clicking_Budget_shows_3_points_the_scale_the_months_and_3_rows_March_first",
	"AC14_with_Budget_selected_when_April_2100_begins_the_chart_has_4_points_and_April_heads_the_table_within_one_frame",
	"AC15_a_wheel_step_over_the_window_does_not_zoom_the_camera",
	"AC15_a_right_drag_that_starts_over_the_window_does_not_pan_the_camera",
	"AC15_the_cell_label_is_hidden_while_the_mouse_is_over_the_window",
	"AC15_with_the_focus_in_the_editor_a_click_on_Budget_selects_it_and_takes_the_focus_away_from_the_editor",
	"AC15_after_that_click_holding_W_pans_the_camera",
	"AC15_a_title_bar_drag_moves_the_window_by_the_mouse_motion",
	"AC15_dragged_far_up_down_right_and_left_the_window_stops_at_spec_028s_limits",
	"AC15_C1_hidden_and_shown_again_the_window_keeps_its_place_and_a_new_copy_starts_centred",
	"AC16_with_the_editor_shown_opening_the_charts_window_puts_it_in_front_of_the_editor",
	"AC16_a_click_on_the_editor_then_puts_the_editor_in_front_and_opening_the_charts_window_again_puts_it_back",
	"AC17_the_sandbox_has_the_button_and_a_hidden_ChartsWindow_that_a_click_shows",
	"AC17_the_sandbox_window_shows_the_sandbox_citys_history_month_by_month",
	"AC17_C2_ctrl_G_on_the_sandbox_shows_the_window_and_hides_it_again",
	"AC18_on_the_City_stage_with_the_window_dragged_under_the_clock_bar_the_bar_is_in_front_and_pause_pauses",
	"AC18_on_the_sandbox_with_the_window_dragged_under_the_clock_bar_the_bar_is_in_front_and_pause_pauses",
	"AC18_C3_the_charts_window_is_drawn_in_front_of_the_city_and_the_module_boxes_and_the_cell_label_behind_it",
	"AC19_the_window_list_shows_exactly_the_groups_and_labels_of_table_A",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in CHARTS_CHECKS:
		_problems = PackedStringArray()
		use_default_window_size()
		print("##BEGIN|%s" % check)
		await call(check)
		_report(check)
		await _c_release_keys()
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


# --- AC-10: the history on the City stage -----------------------------------------------------------------

func AC10_right_after_launch_the_history_has_one_record_January_2100_with_population_100_and_budget_10000() -> void:
	var copy: Node = await _open_city()
	if not await _c_show(copy):
		return
	_c_expect_table(copy, ["January 2100", "100"], "right after launch, Population selected")
	if not await _c_select(copy, "Budget"):
		return
	_c_expect_table(copy, ["January 2100", "10000"], "right after launch, Budget selected")


func AC10_when_February_2100_begins_there_are_2_records_the_second_with_the_values_right_after_that_step() -> void:
	var copy: Node = await _open_city()
	var bar := _c_bar(copy)
	var city := copy.get_node_or_null("%City") if copy != null else null
	if bar == null or city == null:
		problem("Setup: the copy has no %ClockBar or no %City.")
		return
	# Connected after the stage's own handler, so it runs right after the stage's month step and its record.
	var after_step := {}
	bar.connect("MonthBegan", func(_date: Variant) -> void:
		after_step["population"] = float(city.get("PopulationCount"))
		after_step["budget"] = float(city.get("EconomyBudget"))
		after_step["income"] = float(city.get("EconomyIncome")))
	if not await _c_show(copy):
		return
	bar.call("Advance", 10.0)
	await process_frame
	if after_step.is_empty():
		problem("Setup: %ClockBar raised no MonthBegan in Advance(10).")
		return
	var rows := _c_rows(copy)
	expect_eq(rows.size(), 4, "Labels in %%TableRows after February 2100 began (2 records, Population selected): %s" % [rows])
	if rows.size() == 4:
		expect_eq(rows[0], "February 2100", "The first row's month after February 2100 began")
		_c_expect_value(rows[1], after_step["population"], "the February row, Population")
		expect_eq(rows[2], "January 2100", "The second row's month")
		expect_eq(rows[3], "100", "The January row, Population")
	if not await _c_select(copy, "Budget"):
		return
	rows = _c_rows(copy)
	if rows.size() == 4:
		_c_expect_value(rows[1], after_step["budget"], "the February row, Budget")
		expect_eq(rows[3], "10000", "The January row, Budget")
	if not await _c_select(copy, "Income"):
		return
	rows = _c_rows(copy)
	if rows.size() == 4:
		_c_expect_value(rows[1], after_step["income"], "the February row, Income")


func AC10_while_the_clock_is_paused_no_record_is_added() -> void:
	var copy: Node = await _open_city()
	var bar := _c_bar(copy)
	var pause := _c_bar_part(copy, "PauseButton") as Button
	if bar == null or pause == null:
		return
	if not await _c_show(copy):
		return
	pause.pressed.emit()
	await process_frame
	bar.call("Advance", 100.0)
	await process_frame
	_c_expect_table(copy, ["January 2100", "100"], "after %ClockBar.Advance(100) with the clock paused")
	pause.pressed.emit()
	bar.call("Advance", 10.0)
	await process_frame
	var rows := _c_rows(copy)
	expect(rows.size() == 4 and rows[0] == "February 2100",
			"After playing again and %%ClockBar.Advance(10), the table is %s; expected February 2100 first (2 records)." % [rows])


## Added at verify (B2): "If one frame crosses several months, each gets its record, in date order." The stage works out
## each month that began from the clock bar; this crosses a year's end in one Advance.
func AC10_B2_one_frame_that_crosses_twelve_months_records_each_month_in_date_order_into_the_next_year() -> void:
	var copy: Node = await _open_city()
	var bar := _c_bar(copy)
	if bar == null:
		return
	if not await _c_show(copy):
		return
	bar.call("Advance", 120.0)
	await process_frame
	var months: Array[String] = []
	var rows := _c_rows(copy)
	for i in range(0, rows.size(), 2):
		months.append(rows[i])
	var expected: Array[String] = ["January 2101", "December 2100", "November 2100", "October 2100", "September 2100",
			"August 2100", "July 2100", "June 2100", "May 2100", "April 2100", "March 2100", "February 2100", "January 2100"]
	expect_eq(months, expected, "The table's months, latest first, after one %ClockBar.Advance(120) from January 2100")


# --- AC-11: the button and the shortcut ----------------------------------------------------------------------

func AC11_the_clock_bar_has_a_ChartsButton_in_ClockBar_tscn_reading_Charts_8_right_of_the_speed_label_and_centred_on_the_card() -> void:
	var copy: Node = await _open_city()
	var bar := _c_bar(copy)
	var button := _c_button(copy)
	var speed := _c_bar_part(copy, "SpeedLabel") as Control
	if bar == null or button == null or speed == null:
		return
	expect(button.owner == bar, "%%ChartsButton is not saved in res://UI/ClockBar/ClockBar.tscn (its owner is %s, not %%ClockBar)." % [button.owner])
	expect(bar.is_ancestor_of(button), "%ChartsButton is not inside %ClockBar.")
	expect_eq(button.text, BUTTON_TEXT, "%ChartsButton's text")
	expect(button.icon == null, "%ChartsButton has an icon (C2: a text button, no icon).")
	expect(button.is_visible_in_tree(), "%ChartsButton is not visible.")
	var rect := button.get_global_rect()
	var speed_rect := speed.get_global_rect()
	var card := bar.get_global_rect()
	_expect_px(rect.position.x - speed_rect.end.x, BUTTON_GAP, "Game units from %SpeedLabel's right edge to %ChartsButton's left edge")
	_expect_px(rect.get_center().y, card.get_center().y, "%ChartsButton's vertical centre (the card's)")
	expect(card.grow(0.5).encloses(rect), "%%ChartsButton (%s) is not inside the clock bar's card (%s)." % [rect, card])


func AC11_the_month_progress_bar_still_runs_from_the_date_left_edge_to_the_speed_label_right_edge() -> void:
	var copy: Node = await _open_city()
	var progress := _c_bar_part(copy, "MonthProgress") as Control
	var date := _c_bar_part(copy, "DateLabel") as Control
	var speed := _c_bar_part(copy, "SpeedLabel") as Control
	var button := _c_button(copy)
	if progress == null or date == null or speed == null or button == null:
		return
	var rect := progress.get_global_rect()
	_expect_px(rect.position.x, date.get_global_rect().position.x, "%MonthProgress's left edge (%DateLabel's left edge)")
	_expect_px(rect.end.x, speed.get_global_rect().end.x, "%MonthProgress's right edge (%SpeedLabel's right edge, not the button's)")
	var bar := _c_bar(copy)
	if bar != null:
		_expect_px(bar.get_global_rect().get_center().x, SCREEN.x / 2.0, "%ClockBar's centre, x (the screen's)")


func AC11_C2_the_button_is_Inter_Regular_13_in_1D1D1F_24_high_with_8_padding_and_never_takes_the_focus() -> void:
	var copy: Node = await _open_city()
	var button := _c_button(copy)
	if button == null:
		return
	var font := button.get_theme_font("font")
	if font == null:
		problem("%ChartsButton has no font.")
	else:
		var family := font.get_font_name()
		expect(family.begins_with("Inter") and not family.begins_with("Inter Display") and not family.begins_with("Inter Variable"),
				"%%ChartsButton's font is \"%s\", not Inter." % family)
		expect_eq(font.get_font_weight(), 400, "%ChartsButton's font weight (Regular)")
	var size := button.get_theme_font_size("font_size")
	expect_eq(size, BUTTON_FONT_SIZE, "%ChartsButton's font size")
	for item: String in ["font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color"]:
		expect_colour(button.get_theme_color(item), TEXT_COLOUR, "%%ChartsButton, %s" % item)
	expect_eq(button.focus_mode, Control.FOCUS_NONE, "%ChartsButton's focus_mode")
	expect(button.shortcut == null, "%ChartsButton has a shortcut of its own; Ctrl+G is the action toggle_charts.")
	var rect := button.get_global_rect()
	_expect_px(rect.size.y, BUTTON_HEIGHT, "%ChartsButton's height")
	if font != null:
		var text_width := font.get_string_size(BUTTON_TEXT, HORIZONTAL_ALIGNMENT_LEFT, -1, size).x
		_expect_px(rect.size.x, text_width + 2.0 * BUTTON_PADDING, "%%ChartsButton's width (the text's %.1f and 8 on each side)" % text_width)


func AC11_C2_the_button_draws_no_fill_or_focus_outline_a_E8E8ED_box_under_the_mouse_and_a_D2D2D7_box_held_down() -> void:
	var copy: Node = await _open_city()
	var button := _c_button(copy)
	if button == null:
		return
	expect(draws_nothing(button.get_theme_stylebox("normal")), "%ChartsButton draws a box when not under the mouse (normal style).")
	expect(draws_nothing(button.get_theme_stylebox("focus")), "%ChartsButton draws a focus outline.")
	var hover := flat_box(button, "hover", "%ChartsButton under the mouse")
	if hover != null:
		expect_fill(hover, HOVER_FILL, "%ChartsButton under the mouse")
		expect_corner_radius(hover, BUTTON_RADIUS, "%ChartsButton under the mouse")
		expect_no_border(hover, "%ChartsButton under the mouse")
	for item: String in ["pressed", "hover_pressed"]:
		var box := flat_box(button, item, "%%ChartsButton held down (%s)" % item)
		if box != null:
			expect_fill(box, PRESSED_FILL, "%%ChartsButton held down (%s)" % item)
			expect_corner_radius(box, BUTTON_RADIUS, "%%ChartsButton held down (%s)" % item)
			expect_no_border(box, "%%ChartsButton held down (%s)" % item)


func AC11_ChartsWindow_is_hidden_at_launch_a_click_on_the_button_shows_it_and_a_second_click_hides_it() -> void:
	var copy: Node = await _open_city()
	var window := _c_window(copy)
	var button := _c_button(copy)
	if window == null or button == null:
		return
	expect(not window.is_visible_in_tree(), "%ChartsWindow is shown at launch.")
	await _c_click(button.get_global_rect().get_center())
	expect(window.is_visible_in_tree(), "After a click on %ChartsButton, %ChartsWindow is hidden.")
	await _c_click(button.get_global_rect().get_center())
	expect(not window.is_visible_in_tree(), "After a second click on %ChartsButton, %ChartsWindow is shown.")


func AC11_a_click_on_the_button_leaves_the_focus_in_the_code_area() -> void:
	var copy: Node = await _open_city()
	var button := _c_button(copy)
	var code := _code_input(copy)
	if button == null or code == null or not await _focus(code):
		return
	await _c_click(button.get_global_rect().get_center())
	expect(code.has_focus(), "After a click on %%ChartsButton, %%CodeInput no longer has the focus (it is on %s)." % [root.gui_get_focus_owner()])
	await _c_click(button.get_global_rect().get_center())
	expect(code.has_focus(), "After a second click on %%ChartsButton, %%CodeInput no longer has the focus (it is on %s)." % [root.gui_get_focus_owner()])


func AC11_toggle_charts_has_exactly_one_event_ctrl_G() -> void:
	if not InputMap.has_action(CHARTS_ACTION):
		problem("game/project.godot has no input action %s." % CHARTS_ACTION)
		return
	var events := InputMap.action_get_events(CHARTS_ACTION)
	if events.size() != 1 or not events[0] is InputEventKey:
		problem("The action %s has %d events (%s); expected exactly one, Ctrl+G." % [CHARTS_ACTION, events.size(), events])
		return
	var key := events[0] as InputEventKey
	expect(key.keycode == KEY_G or key.physical_keycode == KEY_G, "The action %s's key is %s, not G." % [CHARTS_ACTION, key.as_text()])
	expect(key.ctrl_pressed and not key.shift_pressed and not key.alt_pressed and not key.meta_pressed,
			"The action %s's event is %s, not Ctrl+G." % [CHARTS_ACTION, key.as_text()])


func AC11_ctrl_G_shows_the_window_and_hides_it_again() -> void:
	var copy: Node = await _open_city()
	var window := _c_window(copy)
	if window == null:
		return
	await _c_ctrl_g()
	expect(window.is_visible_in_tree(), "After Ctrl+G, %ChartsWindow is hidden.")
	await _c_ctrl_g()
	expect(not window.is_visible_in_tree(), "After a second Ctrl+G, %ChartsWindow is shown.")


func AC11_ctrl_G_with_the_focus_in_the_code_area_toggles_the_window_and_types_nothing() -> void:
	var copy: Node = await _open_city()
	var window := _c_window(copy)
	var code := _code_input(copy)
	if window == null or code == null or not await _focus(code):
		return
	code.text = "var a = 1"
	code.set_caret_line(0)
	code.set_caret_column(9)
	await _c_ctrl_g()
	expect(window.is_visible_in_tree(), "With the focus in the code area, Ctrl+G did not show %ChartsWindow.")
	expect_eq(code.text, "var a = 1", "%CodeInput.text after Ctrl+G")
	await _c_ctrl_g()
	expect(not window.is_visible_in_tree(), "With the focus in the code area, a second Ctrl+G did not hide %ChartsWindow.")
	expect_eq(code.text, "var a = 1", "%CodeInput.text after a second Ctrl+G")


func AC11_C2_ctrl_G_matched_exactly_and_never_on_a_held_keys_repeat() -> void:
	var copy: Node = await _open_city()
	var window := _c_window(copy)
	if window == null:
		return
	var echo := _key_event(KEY_G, true, true)
	echo.echo = true
	_send(echo)
	_send(_key_event(KEY_G, false, true))
	await process_frame
	expect(not window.is_visible_in_tree(), "A repeat of a held Ctrl+G (echo) showed %ChartsWindow.")
	for held: Array in [["Shift", true, false, false], ["Alt", false, true, false], ["Meta", false, false, true]]:
		var down := _key_event(KEY_G, true, true)
		down.shift_pressed = held[1]
		down.alt_pressed = held[2]
		down.meta_pressed = held[3]
		_send(down)
		var up := _key_event(KEY_G, false, true)
		up.shift_pressed = held[1]
		up.alt_pressed = held[2]
		up.meta_pressed = held[3]
		_send(up)
		await process_frame
		expect(not window.is_visible_in_tree(), "G with Ctrl and %s held showed %%ChartsWindow." % held[0])
		window.visible = false
	_send(_key_event(KEY_G, true))
	_send(_key_event(KEY_G, false))
	await process_frame
	expect(not window.is_visible_in_tree(), "G without Ctrl showed %ChartsWindow.")
	await _c_ctrl_g()
	expect(window.is_visible_in_tree(), "This check cannot tell: Ctrl+G itself did not show %ChartsWindow.")


func AC11_ctrl_tab_shows_and_hides_the_editor_and_leaves_the_charts_window_as_it_is() -> void:
	var copy: Node = await _open_city()
	var charts := _c_window(copy)
	var editor := _window(copy)
	if charts == null or editor == null:
		return
	await _ctrl_tab()
	expect(not editor.visible, "Ctrl+Tab did not hide %CodeEditorWindow.")
	expect(not charts.is_visible_in_tree(), "Ctrl+Tab showed %ChartsWindow.")
	await _ctrl_tab()
	expect(editor.visible, "A second Ctrl+Tab did not show %CodeEditorWindow.")
	expect(not charts.is_visible_in_tree(), "A second Ctrl+Tab showed %ChartsWindow.")
	if not await _c_show(copy):
		return
	await _ctrl_tab()
	expect(not editor.visible, "With the charts window shown, Ctrl+Tab did not hide %CodeEditorWindow.")
	expect(charts.is_visible_in_tree(), "Ctrl+Tab hid %ChartsWindow.")
	await _ctrl_tab()
	expect(editor.visible, "With the charts window shown, a second Ctrl+Tab did not show %CodeEditorWindow.")
	expect(charts.is_visible_in_tree(), "A second Ctrl+Tab hid %ChartsWindow.")


func AC11_with_the_New_File_dialog_open_ctrl_G_does_nothing() -> void:
	var copy: Node = await _open_city()
	var charts := _c_window(copy)
	var holder := _window(copy)
	var editor := holder.get_node_or_null("%CodeEditor") if holder != null else null
	if charts == null or editor == null:
		problem("Setup: the copy has no %ChartsWindow or no %CodeEditor.")
		return
	var menu := editor.get_node_or_null("%FilesMenu") as PopupMenu
	var dialog := editor.get_node_or_null("%NewFileDialog") as ConfirmationDialog
	if menu == null or dialog == null or menu.item_count < 1:
		problem("Setup: the code editor has no %FilesMenu with an entry, or no %NewFileDialog.")
		return
	menu.id_pressed.emit(menu.get_item_id(0))
	await process_frame
	if not dialog.visible:
		problem("Setup: %NewFileDialog is not open after choosing New File.")
		return
	await _c_ctrl_g()
	expect(not charts.is_visible_in_tree(), "With the New File dialog open, Ctrl+G showed %ChartsWindow.")
	expect(dialog.visible, "Ctrl+G closed the New File dialog.")
	dialog.hide()
	await process_frame
	await _c_ctrl_g()
	expect(charts.is_visible_in_tree(), "With the dialog closed again, Ctrl+G did not show %ChartsWindow.")


# --- AC-12: the window shown for the first time ---------------------------------------------------------------

func AC12_shown_for_the_first_time_the_window_is_centred_1100_by_640_game_units_and_titled_Charts() -> void:
	var copy: Node = await _open_city()
	var window := _c_window(copy)
	if window == null or not await _c_show(copy):
		return
	var rect := _rect_in_screen(copy, window)
	_expect_px(rect.position.x, CHARTS_START.x, "%ChartsWindow's left edge (centred)")
	_expect_px(rect.position.y, CHARTS_START.y, "%ChartsWindow's top edge (centred)")
	_expect_px(rect.size.x, CHARTS_SIZE.x, "%ChartsWindow's width in game units")
	_expect_px(rect.size.y, CHARTS_SIZE.y, "%ChartsWindow's height in game units")
	var titled := false
	for node in window.find_children("*", "Label", true, false):
		var label := node as Label
		if label.text == BUTTON_TEXT and label.is_visible_in_tree():
			var at := label.get_global_rect().get_center().y - window.get_global_rect().position.y
			titled = titled or (at >= 0.0 and at <= TITLE_BAR_HEIGHT)
	expect(titled, "%ChartsWindow has no visible Label reading Charts in its 28-high title bar.")


func AC12_the_list_shows_the_four_headers_and_the_18_labels_in_order_with_Population_selected() -> void:
	var copy: Node = await _open_city()
	if not await _c_show(copy):
		return
	expect_eq(_c_list_texts(copy), _c_table_a_texts(), "The texts of %IndicatorList, in order")
	_c_expect_selected(copy, "Population", "at launch")


func AC12_the_chart_has_1_dot_in_the_middle_and_the_table_1_row_January_2100_and_100() -> void:
	var copy: Node = await _open_city()
	if not await _c_show(copy):
		return
	var chart := _c_part(copy, "Chart") as Control
	var points := _c_points(copy)
	expect_eq(points.size(), 1, "Points of %Chart with 1 record")
	if chart != null and points.size() == 1:
		_expect_px(points[0].x, chart.size.x / 2.0, "The one dot's x in %Chart (the middle of its width)")
	_c_expect_table(copy, ["January 2100", "100"], "with 1 record")
	_c_expect_text(copy, "SelectedIndicator", "Population")
	_c_expect_text(copy, "LatestValue", "100")


func AC12_FirstMonth_reads_January_2100_LastMonth_is_empty_and_the_scale_reads_0_and_100() -> void:
	var copy: Node = await _open_city()
	if not await _c_show(copy):
		return
	_c_expect_text(copy, "FirstMonth", "January 2100")
	_c_expect_text(copy, "LastMonth", "")
	_c_expect_text(copy, "ScaleMin", "0")
	_c_expect_text(copy, "ScaleMax", "100")


func AC12_C9_the_table_is_JetBrains_Mono_Regular_13() -> void:
	var copy: Node = await _open_city()
	if not await _c_show(copy):
		return
	var labels := _c_row_labels(copy)
	if labels.is_empty():
		problem("%TableRows shows no Label.")
		return
	for label in labels:
		var font: Font = label.label_settings.font if label.label_settings != null and label.label_settings.font != null else label.get_theme_font("font")
		var size: int = label.label_settings.font_size if label.label_settings != null else label.get_theme_font_size("font_size")
		var family := font.get_font_name() if font != null else "(none)"
		expect(family.begins_with("JetBrains Mono"), "The table's \"%s\" is in the font \"%s\", not JetBrains Mono." % [label.text, family])
		if font != null:
			expect_eq(font.get_font_weight(), 400, "The weight of the table's \"%s\" (Regular)" % label.text)
		expect_eq(size, TABLE_FONT_SIZE, "The font size of the table's \"%s\"" % label.text)


# --- AC-13 and AC-14: three months, then a fourth while shown -------------------------------------------------

func AC13_after_three_months_clicking_Budget_shows_3_points_the_scale_the_months_and_3_rows_March_first() -> void:
	var copy: Node = await _open_city()
	var bar := _c_bar(copy)
	if bar == null:
		return
	bar.call("Advance", 20.0)
	if not await _c_show(copy):
		return
	if not await _c_select(copy, "Budget"):
		return
	_c_expect_selected(copy, "Budget", "after clicking Budget")
	var rows := _c_rows(copy)
	expect_eq(rows.size(), 6, "Labels in %%TableRows after January to March 2100 (3 rows): %s" % [rows])
	if rows.size() != 6:
		return
	expect_eq([rows[0], rows[2], rows[4]], ["March 2100", "February 2100", "January 2100"], "The table's months, latest first")
	var points := _c_points(copy)
	expect_eq(points.size(), 3, "Points of %Chart with 3 records")
	_c_expect_text(copy, "FirstMonth", "January 2100")
	_c_expect_text(copy, "LastMonth", "March 2100")
	_c_expect_text(copy, "ScaleMin", "0")
	var budgets: Array[float] = [float(rows[5]), float(rows[3]), float(rows[1])]
	var highest := 2
	for i in 3:
		if budgets[i] > budgets[highest]:
			highest = i
	_c_expect_text(copy, "ScaleMax", rows[5 - 2 * highest])
	_c_expect_text(copy, "LatestValue", rows[1])
	if points.size() == 3:
		var chart := _c_part(copy, "Chart") as Control
		expect(points[0].x < points[1].x and points[1].x < points[2].x, "The points %s do not run from January at the left to March at the right." % [points])
		_expect_px(points[1].x - points[0].x, points[2].x - points[1].x, "The spacing of the points (even)")
		if chart != null:
			for point in points:
				expect(Rect2(Vector2.ZERO, chart.size).grow(0.5).has_point(point), "The point %s lies outside %%Chart (%s)." % [point, chart.size])
		for i in 3:
			if i != highest and budgets[i] < budgets[highest]:
				expect(points[highest].y < points[i].y, "The highest budget's point %s is not above the point %s of a lower budget." % [points[highest], points[i]])


func AC14_with_Budget_selected_when_April_2100_begins_the_chart_has_4_points_and_April_heads_the_table_within_one_frame() -> void:
	var copy: Node = await _open_city()
	var bar := _c_bar(copy)
	if bar == null:
		return
	bar.call("Advance", 20.0)
	if not await _c_show(copy):
		return
	if not await _c_select(copy, "Budget"):
		return
	if _c_points(copy).size() != 3:
		problem("Setup: with January to March recorded, %%Chart has %d points, not 3." % _c_points(copy).size())
		return
	bar.call("Advance", 10.0)
	await process_frame
	expect_eq(_c_points(copy).size(), 4, "Points of %Chart one frame after April 2100 began")
	var rows := _c_rows(copy)
	expect(rows.size() == 8 and rows[0] == "April 2100", "One frame after April 2100 began, the table is %s; expected 4 rows, April 2100 first." % [rows])
	if rows.size() == 8:
		_c_expect_text(copy, "LatestValue", rows[1])
	_c_expect_text(copy, "LastMonth", "April 2100")


# --- AC-15: mouse, keys and dragging ---------------------------------------------------------------------------

func AC15_a_wheel_step_over_the_window_does_not_zoom_the_camera() -> void:
	var copy: Node = await _c_city_with_charts_alone()
	var camera := _c_camera(copy)
	var window := _c_window(copy)
	if camera == null or window == null:
		return
	var before := camera.global_transform
	await _c_wheel(window.get_global_rect().get_center())
	_c_expect_camera_unchanged(camera, before, "after a wheel step over %ChartsWindow's centre")
	await _c_wheel(_c_rows_point(copy))
	_c_expect_camera_unchanged(camera, before, "after a wheel step over %TableRows")
	await _c_wheel(CITY_SPOT)
	expect(_c_camera_moved(camera, before), "This check cannot tell: a wheel step over the city at %s did not zoom the camera either." % CITY_SPOT)


func AC15_a_right_drag_that_starts_over_the_window_does_not_pan_the_camera() -> void:
	var copy: Node = await _c_city_with_charts_alone()
	var camera := _c_camera(copy)
	var window := _c_window(copy)
	if camera == null or window == null:
		return
	var before := camera.global_transform
	var from := window.get_global_rect().get_center()
	await _press(from, MOUSE_BUTTON_RIGHT)
	await _move_to(from + Vector2(-200, 100))
	await _move_to(CITY_SPOT)
	await _release(MOUSE_BUTTON_RIGHT)
	_c_expect_camera_unchanged(camera, before, "after a right drag that started over %ChartsWindow")
	await _press(CITY_SPOT, MOUSE_BUTTON_RIGHT)
	await _move_to(CITY_SPOT + Vector2(0, 150))
	await _release(MOUSE_BUTTON_RIGHT)
	expect(_c_camera_moved(camera, before), "This check cannot tell: a right drag over the city did not pan the camera either.")


func AC15_the_cell_label_is_hidden_while_the_mouse_is_over_the_window() -> void:
	var copy: Node = await _c_city_with_charts_alone()
	var label := copy.get_node_or_null("%CellLabel") as Control if copy != null else null
	var window := _c_window(copy)
	if label == null or window == null:
		problem("Setup: the City stage has no %CellLabel or no %ChartsWindow.")
		return
	await _move_to(CITY_SPOT)
	await _frames(2)
	if not label.is_visible_in_tree():
		problem("Setup: with the mouse over the city at %s, %%CellLabel is hidden." % CITY_SPOT)
		return
	await _move_to(window.get_global_rect().get_center())
	await _frames(2)
	expect(not label.is_visible_in_tree(), "With the mouse over %ChartsWindow's centre, %CellLabel is shown.")
	await _move_to(_c_list_point(copy, "Budget"))
	await _frames(2)
	expect(not label.is_visible_in_tree(), "With the mouse over the list of %ChartsWindow, %CellLabel is shown.")
	await _move_to(CITY_SPOT)
	await _frames(2)
	expect(label.is_visible_in_tree(), "With the mouse back over the city at %s, %%CellLabel is hidden." % CITY_SPOT)


func AC15_with_the_focus_in_the_editor_a_click_on_Budget_selects_it_and_takes_the_focus_away_from_the_editor() -> void:
	var copy: Node = await _open_city()
	var code := _code_input(copy)
	if code == null or not await _c_show(copy):
		return
	if not await _focus(code):
		return
	if not await _c_select(copy, "Budget"):
		return
	_c_expect_selected(copy, "Budget", "after a click on Budget with the focus in the editor")
	expect(not code.has_focus(), "After a click on Budget in %ChartsWindow, %CodeInput still has the focus.")
	expect(root.gui_get_focus_owner() == null, "After a click on Budget in %%ChartsWindow, %s has the focus (C8: nothing in the window keeps it)." % [root.gui_get_focus_owner()])


func AC15_after_that_click_holding_W_pans_the_camera() -> void:
	var copy: Node = await _open_city()
	var code := _code_input(copy)
	var camera := _c_camera(copy)
	if code == null or camera == null or not await _c_show(copy):
		return
	if not await _focus(code):
		return
	if not await _c_select(copy, "Budget"):
		return
	var before := camera.global_transform
	var text := code.text
	_send(_key_event(KEY_W, true))
	await _frames(10)
	_send(_key_event(KEY_W, false))
	await process_frame
	expect(_c_camera_moved(camera, before), "Right after a click on Budget in %ChartsWindow, holding W for 10 frames did not move the camera.")
	expect_eq(code.text, text, "%CodeInput.text after holding W")


func AC15_a_title_bar_drag_moves_the_window_by_the_mouse_motion() -> void:
	var copy: Node = await _open_city()
	var window := _c_window(copy)
	if window == null or not await _c_show(copy):
		return
	var press := CHARTS_START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + STEP)
	_c_expect_top_left(copy, window, CHARTS_START + STEP, "after the first motion of (-25, +15) from a title-bar point")
	await _move_to(press + DRAGGED)
	_c_expect_top_left(copy, window, CHARTS_START + DRAGGED, "after the second motion of (-25, +15)")
	await _release(MOUSE_BUTTON_LEFT)
	_c_expect_top_left(copy, window, CHARTS_START + DRAGGED, "after the release")
	var rect := _rect_in_screen(copy, window)
	_expect_px(rect.size.x, CHARTS_SIZE.x, "%ChartsWindow's width after the drag")
	_expect_px(rect.size.y, CHARTS_SIZE.y, "%ChartsWindow's height after the drag")


func AC15_dragged_far_up_down_right_and_left_the_window_stops_at_spec_028s_limits() -> void:
	var limits := [
		[Vector2(0, -500), Vector2(CHARTS_START.x, 0.0), "far up: the top is 0"],
		[Vector2(0, 2000), Vector2(CHARTS_START.x, SCREEN.y - TITLE_BAR_HEIGHT), "far down: the top is 1080 - 28 = 1052"],
		[Vector2(2000, 0), Vector2(SCREEN.x - GRASP, CHARTS_START.y), "far right: the left is 1920 - 80 = 1840"],
		[Vector2(-2000, 0), Vector2(GRASP - CHARTS_SIZE.x, CHARTS_START.y), "far left: the right edge is 80, so the left is 80 - 1100"],
	]
	for limit: Array in limits:
		var copy: Node = await _open_city()
		var window := _c_window(copy)
		if window == null or not await _c_show(copy):
			return
		var press := CHARTS_START + GRAB
		await _press(press, MOUSE_BUTTON_LEFT)
		await _move_to(press + (limit[0] as Vector2))
		_c_expect_top_left(copy, window, limit[1], "dragged %s" % limit[2])
		await _release(MOUSE_BUTTON_LEFT)
		_close(copy)


func AC15_C1_hidden_and_shown_again_the_window_keeps_its_place_and_a_new_copy_starts_centred() -> void:
	var copy: Node = await _open_city()
	var window := _c_window(copy)
	var button := _c_button(copy)
	if window == null or button == null or not await _c_show(copy):
		return
	var press := CHARTS_START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + DRAGGED)
	await _release(MOUSE_BUTTON_LEFT)
	if _top_left(copy, window).distance_to(CHARTS_START + DRAGGED) > PX:
		problem("Setup: a title-bar drag of (-50, +30) left %%ChartsWindow at %s." % _top_left(copy, window))
		return
	await _c_click(button.get_global_rect().get_center())
	await _c_click(button.get_global_rect().get_center())
	expect(window.is_visible_in_tree(), "Setup: two clicks on %ChartsButton did not hide and show %ChartsWindow again.")
	_c_expect_top_left(copy, window, CHARTS_START + DRAGGED, "hidden and shown again with the button")
	await _c_ctrl_g()
	await _c_ctrl_g()
	_c_expect_top_left(copy, window, CHARTS_START + DRAGGED, "hidden and shown again with Ctrl+G")
	_close(copy)
	var again: Node = await _open_city()
	var other := _c_window(again)
	if other == null or not await _c_show(again):
		return
	_c_expect_top_left(again, other, CHARTS_START, "in a new copy of the stage, shown for the first time")


# --- AC-16: which window is in front ---------------------------------------------------------------------------

func AC16_with_the_editor_shown_opening_the_charts_window_puts_it_in_front_of_the_editor() -> void:
	var copy: Node = await _open_city()
	var charts := _c_window(copy)
	var editor := _window(copy)
	if charts == null or editor == null or not await _c_show(copy):
		return
	expect(editor.is_visible_in_tree(), "Setup: %CodeEditorWindow is not shown.")
	await _c_expect_front(charts, editor, "%ChartsWindow", "%CodeEditorWindow", "right after it was opened")


func AC16_a_click_on_the_editor_then_puts_the_editor_in_front_and_opening_the_charts_window_again_puts_it_back() -> void:
	var copy: Node = await _open_city()
	var charts := _c_window(copy)
	var editor := _window(copy)
	var button := _c_button(copy)
	if charts == null or editor == null or button == null or not await _c_show(copy):
		return
	# The editor's title bar at (344, 95) lies outside the charts window (410 to 1510, 220 to 860).
	await _c_click(START + GRAB)
	await _c_expect_front(editor, charts, "%CodeEditorWindow", "%ChartsWindow", "after a click on the editor's title bar")
	expect(charts.is_visible_in_tree(), "A click on the editor hid %ChartsWindow.")
	# C3: "the one opened or clicked last is in front". The charts window lies wholly over the editor, so it is opened again.
	await _c_click(button.get_global_rect().get_center())
	await _c_click(button.get_global_rect().get_center())
	await _c_expect_front(charts, editor, "%ChartsWindow", "%CodeEditorWindow", "after the button hid and showed the charts window again")


# --- AC-17: the sandbox --------------------------------------------------------------------------------------

func AC17_the_sandbox_has_the_button_and_a_hidden_ChartsWindow_that_a_click_shows() -> void:
	var copy: Node = await _open_sandbox()
	var window := _c_window(copy)
	var button := _c_button(copy)
	if window == null or button == null:
		return
	expect(button.owner == _c_bar(copy), "The sandbox's %ChartsButton is not the clock bar's own (ClockBar.tscn).")
	expect(not window.is_visible_in_tree(), "The sandbox's %ChartsWindow is shown at launch.")
	await _c_click(button.get_global_rect().get_center())
	expect(window.is_visible_in_tree(), "After a click on the sandbox's %ChartsButton, %ChartsWindow is hidden.")
	var rect := _rect_in_screen(copy, window)
	_expect_px(rect.position.x, CHARTS_START.x, "The sandbox's %ChartsWindow's left edge (centred)")
	_expect_px(rect.position.y, CHARTS_START.y, "The sandbox's %ChartsWindow's top edge (centred)")
	_expect_px(rect.size.x, CHARTS_SIZE.x, "The sandbox's %ChartsWindow's width")
	_expect_px(rect.size.y, CHARTS_SIZE.y, "The sandbox's %ChartsWindow's height")


## Added at verify (C2, C10): both stages have the window, and Ctrl+G shows and hides it on each.
func AC17_C2_ctrl_G_on_the_sandbox_shows_the_window_and_hides_it_again() -> void:
	var copy: Node = await _open_sandbox()
	var window := _c_window(copy)
	if window == null:
		return
	await _c_ctrl_g()
	expect(window.is_visible_in_tree(), "After Ctrl+G on the sandbox, its %ChartsWindow is hidden.")
	await _c_ctrl_g()
	expect(not window.is_visible_in_tree(), "After a second Ctrl+G on the sandbox, its %ChartsWindow is shown.")


func AC17_the_sandbox_window_shows_the_sandbox_citys_history_month_by_month() -> void:
	var copy: Node = await _open_sandbox()
	var city := copy.get_node_or_null("%City") if copy != null else null
	var bar := _c_bar(copy)
	if city == null or bar == null:
		problem("Setup: the sandbox has no %City or no %ClockBar.")
		return
	var at_launch := float(city.get("PopulationCount"))
	if not await _c_show(copy):
		return
	var rows := _c_rows(copy)
	expect(rows.size() == 2 and rows[0] == "January 2100", "The sandbox's table at launch is %s; expected one row, January 2100." % [rows])
	if rows.size() == 2:
		_c_expect_value(rows[1], at_launch, "the sandbox's January row, Population")
	var after_step := {}
	bar.connect("MonthBegan", func(_date: Variant) -> void: after_step["population"] = float(city.get("PopulationCount")))
	bar.call("Advance", 10.0)
	await process_frame
	rows = _c_rows(copy)
	expect(rows.size() == 4 and rows[0] == "February 2100", "The sandbox's table after February 2100 began is %s; expected 2 rows, February first." % [rows])
	if rows.size() == 4 and after_step.has("population"):
		_c_expect_value(rows[1], after_step["population"], "the sandbox's February row, Population")


# --- AC-18 and C3: in front of what, behind what ------------------------------------------------------------

func AC18_on_the_City_stage_with_the_window_dragged_under_the_clock_bar_the_bar_is_in_front_and_pause_pauses() -> void:
	await _c_expect_bar_in_front(await _open_city())


func AC18_on_the_sandbox_with_the_window_dragged_under_the_clock_bar_the_bar_is_in_front_and_pause_pauses() -> void:
	await _c_expect_bar_in_front(await _open_sandbox())


func AC18_C3_the_charts_window_is_drawn_in_front_of_the_city_and_the_module_boxes_and_the_cell_label_behind_it() -> void:
	var city: Node = await _open_city()
	var charts := _c_window(city)
	var label := city.get_node_or_null("%CellLabel") as CanvasItem if city != null else null
	if charts == null or label == null:
		problem("Setup: the City stage has no %ChartsWindow or no %CellLabel.")
		return
	expect(_c_drawn_in_front(charts, label), "%CellLabel is drawn in front of %ChartsWindow (C3: the cell label stays behind them all).")
	expect(not charts.top_level, "%ChartsWindow is top_level: it is not drawn in the tree order of the screen.")
	_close(city)
	var sandbox: Node = await _open_sandbox()
	var window := _c_window(sandbox)
	var boxes := sandbox.get_node_or_null("%ModuleBoxes") as CanvasItem if sandbox != null else null
	if window == null or boxes == null:
		problem("Setup: the sandbox has no %ChartsWindow or no %ModuleBoxes.")
		return
	expect(_c_drawn_in_front(window, boxes), "The sandbox's %ChartsWindow is drawn behind %ModuleBoxes.")
	if not await _c_show(sandbox):
		return
	await _move_to(window.get_global_rect().get_center())
	var hovered := root.gui_get_hovered_control()
	expect(hovered != null and (hovered == window or window.is_ancestor_of(hovered)),
			"Over the sandbox's %%ChartsWindow's centre, the mouse is on %s, not the window." % [hovered])


# --- AC-19: the list from Scripting -------------------------------------------------------------------------

func AC19_the_window_list_shows_exactly_the_groups_and_labels_of_table_A() -> void:
	for opener: String in ["_open_city", "_open_sandbox"]:
		var copy: Node = await call(opener)
		if not await _c_show(copy):
			return
		expect_eq(_c_list_texts(copy), _c_table_a_texts(), "The texts of %%IndicatorList (%s)" % opener.trim_prefix("_open_"))
		_close(copy)


# --- Helpers -------------------------------------------------------------------------------------------------

func _c_table_a_texts() -> Array[String]:
	var texts: Array[String] = []
	for group in GROUP_ORDER:
		texts.append(group)
		for label: String in GROUPS[group]:
			texts.append(label)
	return texts


func _c_unique(copy: Node, node_name: String) -> Node:
	if copy == null:
		return null
	var node := copy.get_node_or_null("%" + node_name)
	if node == null:
		problem("The copy has no node with the scene-unique name %s." % node_name)
	return node


func _c_bar(copy: Node) -> Control:
	return _c_unique(copy, "ClockBar") as Control


func _c_bar_part(copy: Node, node_name: String) -> Node:
	var bar := _c_bar(copy)
	if bar == null:
		return null
	var node := bar.get_node_or_null("%" + node_name)
	if node == null:
		problem("%%ClockBar has no node with the scene-unique name %s." % node_name)
	return node


func _c_button(copy: Node) -> Button:
	var node := _c_bar_part(copy, "ChartsButton")
	if node != null and not node is Button:
		problem("%%ChartsButton is a %s, not a Button." % node.get_class())
		return null
	return node as Button


func _c_window(copy: Node) -> Control:
	var node := _c_unique(copy, "ChartsWindow")
	if node != null and not node is Control:
		problem("%%ChartsWindow is a %s, not a Control." % node.get_class())
		return null
	return node as Control


## A scene-unique node inside %ChartsWindow (Contract).
func _c_part(copy: Node, node_name: String) -> Node:
	var window := _c_window(copy)
	if window == null:
		return null
	var node := window.get_node_or_null("%" + node_name)
	if node == null:
		problem("%%ChartsWindow has no node with the scene-unique name %s." % node_name)
	return node


func _c_camera(copy: Node) -> Camera3D:
	return _c_unique(copy, "Camera") as Camera3D


## Shows the window with a click on %ChartsButton. False, with the problem reported, when it is not shown then.
func _c_show(copy: Node) -> bool:
	var window := _c_window(copy)
	var button := _c_button(copy)
	if window == null or button == null:
		return false
	await _c_click(button.get_global_rect().get_center())
	await process_frame
	if not window.is_visible_in_tree():
		problem("Setup: a click on %ChartsButton did not show %ChartsWindow.")
		return false
	return true


## The City stage with the editor hidden (Ctrl+Tab) and the charts window shown: nothing but the window over the city.
func _c_city_with_charts_alone() -> Node:
	var copy: Node = await _open_city()
	var editor := _window(copy)
	if editor == null:
		return copy
	await _ctrl_tab()
	if editor.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
	await _c_show(copy)
	return copy


## A left click at `at` (game units): the mouse moves there, the button goes down and comes up.
func _c_click(at: Vector2) -> void:
	await _press(at, MOUSE_BUTTON_LEFT)
	await _release(MOUSE_BUTTON_LEFT)


func _c_wheel(at: Vector2) -> void:
	await _move_to(at)
	_send(_button_event(MOUSE_BUTTON_WHEEL_UP, true))
	_send(_button_event(MOUSE_BUTTON_WHEEL_UP, false))
	await process_frame
	await process_frame


func _c_ctrl_g() -> void:
	_send(_key_event(KEY_G, true, true))
	_send(_key_event(KEY_G, false, true))
	await process_frame


func _c_release_keys() -> void:
	for key in CHARTS_KEYS:
		if Input.is_physical_key_pressed(key) or Input.is_key_pressed(key):
			_send(_key_event(key, false))
	await process_frame


## The texts of %IndicatorList, in order: an ItemList's items, or the visible Labels and Buttons inside it.
func _c_list_texts(copy: Node) -> Array[String]:
	var texts: Array[String] = []
	var list := _c_part(copy, "IndicatorList")
	if list == null:
		return texts
	if list is ItemList:
		for i in (list as ItemList).item_count:
			texts.append((list as ItemList).get_item_text(i))
		return texts
	for node in _c_list_controls(list):
		texts.append(str(node.get("text")))
	return texts


func _c_list_controls(list: Node) -> Array[Control]:
	var found: Array[Control] = []
	for node in list.find_children("*", "", true, false):
		if (node is Label or node is Button) and (node as Control).is_visible_in_tree() and str(node.get("text")) != "":
			found.append(node as Control)
	return found


## The point (game units) at the centre of a label's item in the list: the last one with that text.
func _c_list_point(copy: Node, label: String) -> Vector2:
	var list := _c_part(copy, "IndicatorList")
	if list == null:
		return Vector2(-1, -1)
	if list is ItemList:
		var items := list as ItemList
		var index := -1
		for i in items.item_count:
			if items.get_item_text(i) == label:
				index = i
		if index < 0:
			problem("%%IndicatorList has no item %s." % label)
			return Vector2(-1, -1)
		return items.get_global_transform() * items.get_item_rect(index).get_center()
	var target: Control = null
	for node in _c_list_controls(list):
		if str(node.get("text")) == label:
			target = node
	if target == null:
		problem("%%IndicatorList shows no %s." % label)
		return Vector2(-1, -1)
	return target.get_global_rect().get_center()


## Clicks a label of the list. False, with the problem reported, when it is not there.
func _c_select(copy: Node, label: String) -> bool:
	var at := _c_list_point(copy, label)
	if at == Vector2(-1, -1):
		return false
	await _c_click(at)
	await process_frame
	return true


func _c_expect_selected(copy: Node, label: String, when: String) -> void:
	var selected := _c_part(copy, "SelectedIndicator")
	if selected != null:
		expect_eq(str(selected.get("text")), label, "%%SelectedIndicator %s" % when)
	var list := _c_part(copy, "IndicatorList")
	if list is ItemList:
		var items := list as ItemList
		var chosen: Array[String] = []
		for i in items.get_selected_items():
			chosen.append(items.get_item_text(i))
		expect_eq(chosen, [label] as Array[String], "The selected items of %%IndicatorList %s" % when)


func _c_expect_text(copy: Node, node_name: String, expected: String) -> void:
	var node := _c_part(copy, node_name)
	if node != null:
		expect_eq(str(node.get("text")), expected, "%%%s's text" % node_name)


func _c_row_labels(copy: Node) -> Array[Label]:
	var labels: Array[Label] = []
	var rows := _c_part(copy, "TableRows")
	if rows == null:
		return labels
	for node in rows.find_children("*", "Label", true, false):
		if (node as Label).is_visible_in_tree():
			labels.append(node as Label)
	return labels


## %TableRows' visible labels' texts, in tree order (month, value, month, value …, latest first).
func _c_rows(copy: Node) -> Array[String]:
	var texts: Array[String] = []
	for label in _c_row_labels(copy):
		texts.append(label.text)
	return texts


func _c_rows_point(copy: Node) -> Vector2:
	var rows := _c_part(copy, "TableRows") as Control
	return rows.get_global_rect().get_center() if rows != null else Vector2.ZERO


func _c_expect_table(copy: Node, expected: Array, when: String) -> void:
	var expected_texts: Array[String] = []
	expected_texts.assign(expected)
	expect_eq(_c_rows(copy), expected_texts, "The labels of %%TableRows %s" % when)


## C6: written in plain digits, at most two decimals, no trailing zeros, an ASCII minus, no "-0"; within 0.005 of `value`.
func _c_expect_value(text: String, value: float, what: String) -> void:
	var plain := RegEx.create_from_string("^-?(0|[1-9][0-9]*)(\\.[0-9]?[1-9])?$")
	expect(plain.search(text) != null and text != "-0", "%s: \"%s\" is not written as C6 says (plain digits, at most two decimals, no trailing zeros)." % [what, text])
	expect(absf(text.to_float() - value) <= 0.005 + 0.000001, "%s: \"%s\", but %%City's value right after the step is %s." % [what, text, value])


## %Chart's Points, as an array of Vector2 (a PackedVector2Array or an Array).
func _c_points(copy: Node) -> Array[Vector2]:
	var points: Array[Vector2] = []
	var chart := _c_part(copy, "Chart")
	if chart == null:
		return points
	var value: Variant = chart.get("Points")
	if value == null:
		problem("%Chart has no property Points.")
		return points
	for point: Variant in value:
		points.append(point as Vector2)
	return points


func _c_expect_top_left(copy: Node, window: Control, wanted: Vector2, when: String) -> void:
	var at := _top_left(copy, window)
	if absf(at.x - wanted.x) > PX or absf(at.y - wanted.y) > PX:
		problem("%%ChartsWindow's top-left %s is (%.1f, %.1f); expected (%.1f, %.1f) within 1." % [when, at.x, at.y, wanted.x, wanted.y])


func _c_camera_moved(camera: Camera3D, before: Transform3D) -> bool:
	var now := camera.global_transform
	return now.origin.distance_to(before.origin) > 0.01 or rad_to_deg((-now.basis.z).angle_to(-before.basis.z)) > 0.01


func _c_expect_camera_unchanged(camera: Camera3D, before: Transform3D, when: String) -> void:
	if _c_camera_moved(camera, before):
		problem("%%Camera changed %s: from %s to %s." % [when, before.origin, camera.global_transform.origin])


func _c_canvas_layer_of(node: Node) -> int:
	var parent := node.get_parent()
	while parent != null:
		if parent is CanvasLayer:
			return (parent as CanvasLayer).layer
		parent = parent.get_parent()
	return 0


func _c_z_of(item: CanvasItem) -> int:
	var z := item.z_index
	var current: Node = item
	while current is CanvasItem and (current as CanvasItem).z_as_relative:
		current = current.get_parent()
		if current is CanvasItem:
			z += (current as CanvasItem).z_index
		else:
			break
	return z


## Whether `front` is drawn in front of `back`: a higher canvas layer, else a higher z index, else later in the tree.
func _c_drawn_in_front(front: CanvasItem, back: CanvasItem) -> bool:
	var front_layer := _c_canvas_layer_of(front)
	var back_layer := _c_canvas_layer_of(back)
	if front_layer != back_layer:
		return front_layer > back_layer
	var front_z := _c_z_of(front)
	var back_z := _c_z_of(back)
	if front_z != back_z:
		return front_z > back_z
	return front.is_greater_than(back)


## `front` is drawn in front of `back`, and the mouse at a point both cover (the charts window's centre) is on `front`.
func _c_expect_front(front: Control, back: Control, front_name: String, back_name: String, when: String) -> void:
	expect(_c_drawn_in_front(front, back), "%s, %s is drawn behind %s." % [when, front_name, back_name])
	var at := front.get_global_rect().intersection(back.get_global_rect()).get_center()
	await _move_to(at)
	var hovered := root.gui_get_hovered_control()
	expect(hovered != null and (hovered == front or front.is_ancestor_of(hovered)),
			"%s, the mouse at %s (inside both windows) is on %s, not on %s." % [when, at, hovered, front_name])


## AC-18 on a copy: the charts window shown and dragged far up (its top at 0), the clock bar is drawn in front of it and
## gets the mouse over the pause button, and a click on the pause button pauses the clock.
func _c_expect_bar_in_front(copy: Node) -> void:
	var window := _c_window(copy)
	var bar := _c_bar(copy)
	var pause := _c_bar_part(copy, "PauseButton") as Button
	var date := _c_bar_part(copy, "DateLabel") as Label
	if window == null or bar == null or pause == null or date == null or not await _c_show(copy):
		return
	var press := CHARTS_START + GRAB
	await _press(press, MOUSE_BUTTON_LEFT)
	await _move_to(press + Vector2(0, -500))
	await _release(MOUSE_BUTTON_LEFT)
	if _top_left(copy, window).distance_to(Vector2(CHARTS_START.x, 0.0)) > PX:
		problem("Setup: dragged far up by its title bar, %%ChartsWindow's top-left is %s, not (%.1f, 0)." % [_top_left(copy, window), CHARTS_START.x])
		return
	var centre := pause.get_global_rect().get_center()
	if not window.get_global_rect().has_point(centre):
		problem("Setup: with the window's top at 0, %%PauseButton's centre %s is not over it." % centre)
		return
	expect(_c_drawn_in_front(bar, window), "%ClockBar is drawn behind %ChartsWindow.")
	await _move_to(centre)
	var hovered := root.gui_get_hovered_control()
	expect(hovered == pause or (hovered != null and bar.is_ancestor_of(hovered)),
			"With %%ChartsWindow under the clock bar, the mouse over %%PauseButton is on %s." % [hovered])
	var before := date.text
	await _c_click(centre)
	bar.call("Advance", 100.0)
	expect_eq(date.text, before, "%DateLabel after a click on %PauseButton over the dragged charts window and %ClockBar.Advance(100)")
