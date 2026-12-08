extends "res://tests/godot/spec067_long_values.gd"
## Spec 052 - Internal events: the criteria about the game. AC-15 (the Modules panel's InternalEvents section after
## ForeignEvents with the eight variables of AC-1 and no methods, economic_crisis false on a new launch; after
## %City.ScheduleCrisis() and one month step the section and the sandbox's InternalEvents box show economic_crisis true and
## production_cut 30), AC-16 (twenty boxes in four columns and five full rows, InternalEvents fourth in the fifth row, every
## box the same size, the InternalEvents box showing its eight rows without scrolling, the NaturalEvents and ForeignEvents
## boxes still showing every row; D-181: rows 2 apart instead of 4 in every box only if the eight rows need it), AC-18 (no
## inspector property; a relaunch shows economic_crisis false and extra_sickness 0), AC-30 (after %City.ScheduleOutbreak()
## and two month steps extra_sickness shows 3.3333333333333335 in full, in the panel on its own line when it does not fit
## beside its name, and in the 1920 x 1080 sandbox box on its row, not cut) and C4 (the City node's three host-only schedule
## methods). At 1152 x 648 and at 1920 x 1080 where the criterion says so.
##
## Built on the checks of specs 007, 011, 033 to 051 and 067 (_boxes_sandbox, _the_boxes, _boxes, _box, _title_of,
## _expect_box_in_place, _expect_g3a, _expect_rows_fit, _scroll_of, _rows_container_of, _name_label, _value_labels,
## _starting_sandbox, _refresh_boxes, _box_value, _in_editor, _section, _section_value, _unfold, _city, _sections, _row,
## _panel_showing, _show_only, _editor_sandbox, _on_name_line, _expect_own_line, _expect_name_line, _expect_in_full), read
## exactly as there. The variables each box lists are spec011's VARIABLES (restated with the eight of InternalEvents).
##
## As the spec says: "One month step" is %ClockBar.Advance(10) on the sandbox (advance_clock in checks.gd); the check base
## turns chance events off on every City node (spec 049 B8, D-171), so I2 draws nothing and only the scheduled events happen,
## which the schedule methods allow whether chance events are on or off (B5, Contract). Places and sizes are checked as in
## spec 051 AC-13 (within 4 px, gaps within 1 px).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec052_internal_events.gd

## AC-1's eight variables, and the values of a new city (A2).
const INTERNAL_VARIABLES: Array[String] = ["economic_crisis", "crisis_forecast", "production_cut", "outbreak", "outbreak_forecast",
		"extra_sickness", "festival", "festival_forecast"]
const INTERNAL_NEW_VALUES: Array[String] = ["false", "false", "0", "false", "false", "0", "false", "false"]

## AC-30: extra_sickness in an outbreak's second month, 10/3 as print writes it.
const SECOND_MONTH_SICKNESS := "3.3333333333333335"

## D-174 and D-181: the rows of a sandbox box stand 4 apart, or 2 apart in every box when InternalEvents' eight rows need it.
const ROWS_APART := 4
const ROWS_APART_TIGHT := 2

const INTERNAL_EVENTS_CHECKS: Array[String] = [
	"AC16_at_1920_by_1080_twenty_boxes_in_tree_order_InternalEvents_fourth_in_the_fifth_row_beside_ForeignEvents",
	"AC16_at_1920_by_1080_the_five_rows_hold_four_boxes_each_the_fifth_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents",
	"AC16_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window",
	"AC16_at_1920_by_1080_InternalEvents_shows_its_eight_rows_with_no_scroll_bar",
	"AC16_at_1920_by_1080_NaturalEvents_and_ForeignEvents_still_show_every_row_with_no_scroll_bar",
	"AC16_at_1920_by_1080_every_box_has_its_rows_4_apart_or_every_box_2_apart_when_the_eight_rows_need_it",
	"AC16_at_1920_by_1080_the_InternalEvents_box_lists_the_variables_of_AC1_with_their_values",
	"AC16_at_1152_by_648_twenty_boxes_in_tree_order_InternalEvents_fourth_in_the_fifth_row_beside_ForeignEvents",
	"AC16_at_1152_by_648_the_five_rows_hold_four_boxes_each_the_fifth_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents",
	"AC16_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window",
	"AC16_at_1152_by_648_InternalEvents_shows_its_eight_rows_with_no_scroll_bar",
	"AC16_at_1152_by_648_NaturalEvents_and_ForeignEvents_still_show_every_row_with_no_scroll_bar",
	"AC16_at_1152_by_648_every_box_has_its_rows_4_apart_or_every_box_2_apart_when_the_eight_rows_need_it",
	"AC16_at_1152_by_648_the_InternalEvents_box_lists_the_variables_of_AC1_with_their_values",
	"AC15_C4_the_sandboxs_City_node_has_the_methods_ScheduleCrisis_ScheduleOutbreak_and_ScheduleFestival",
	"AC15_on_a_new_launch_the_InternalEvents_section_is_last_after_ForeignEvents_with_the_eight_variables_and_no_methods",
	"AC15_on_a_new_launch_the_InternalEvents_section_shows_economic_crisis_false",
	"AC15_after_ScheduleCrisis_and_one_month_step_the_InternalEvents_section_shows_economic_crisis_true_and_production_cut_30",
	"AC15_after_ScheduleCrisis_and_one_month_step_the_InternalEvents_box_shows_economic_crisis_true_and_production_cut_30",
	"AC18_the_City_node_has_no_inspector_property_for_internal_events",
	"AC18_after_a_relaunch_the_InternalEvents_section_shows_economic_crisis_false_and_extra_sickness_0",
	"AC30_at_1920_by_1080_after_ScheduleOutbreak_and_two_month_steps_the_panel_shows_extra_sickness_in_full",
	"AC30_at_1152_by_648_after_ScheduleOutbreak_and_two_month_steps_the_panel_shows_extra_sickness_in_full",
	"AC30_at_1920_by_1080_after_ScheduleOutbreak_and_two_month_steps_the_InternalEvents_box_shows_extra_sickness_on_its_row_not_cut",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in INTERNAL_EVENTS_CHECKS:
		_problems = PackedStringArray()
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


# --- AC-16: the sandbox's twenty boxes ------------------------------------------------------------

func AC16_at_1920_by_1080_twenty_boxes_in_tree_order_InternalEvents_fourth_in_the_fifth_row_beside_ForeignEvents() -> void:
	await _expect_twentieth_box(BIG)


func AC16_at_1920_by_1080_the_five_rows_hold_four_boxes_each_the_fifth_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents() -> void:
	await _expect_rows_of_the_grid(BIG)


func AC16_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window() -> void:
	await _expect_twenty_g3a(BIG)


func AC16_at_1920_by_1080_InternalEvents_shows_its_eight_rows_with_no_scroll_bar() -> void:
	await _expect_internal_rows_fit(BIG)


func AC16_at_1920_by_1080_NaturalEvents_and_ForeignEvents_still_show_every_row_with_no_scroll_bar() -> void:
	await _expect_events_boxes_fit(BIG)


func AC16_at_1920_by_1080_every_box_has_its_rows_4_apart_or_every_box_2_apart_when_the_eight_rows_need_it() -> void:
	await _expect_rows_apart(BIG)


func AC16_at_1920_by_1080_the_InternalEvents_box_lists_the_variables_of_AC1_with_their_values() -> void:
	await _expect_internal_rows(BIG)


func AC16_at_1152_by_648_twenty_boxes_in_tree_order_InternalEvents_fourth_in_the_fifth_row_beside_ForeignEvents() -> void:
	await _expect_twentieth_box(SMALL)


func AC16_at_1152_by_648_the_five_rows_hold_four_boxes_each_the_fifth_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents() -> void:
	await _expect_rows_of_the_grid(SMALL)


func AC16_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window() -> void:
	await _expect_twenty_g3a(SMALL)


func AC16_at_1152_by_648_InternalEvents_shows_its_eight_rows_with_no_scroll_bar() -> void:
	await _expect_internal_rows_fit(SMALL)


func AC16_at_1152_by_648_NaturalEvents_and_ForeignEvents_still_show_every_row_with_no_scroll_bar() -> void:
	await _expect_events_boxes_fit(SMALL)


func AC16_at_1152_by_648_every_box_has_its_rows_4_apart_or_every_box_2_apart_when_the_eight_rows_need_it() -> void:
	await _expect_rows_apart(SMALL)


func AC16_at_1152_by_648_the_InternalEvents_box_lists_the_variables_of_AC1_with_their_values() -> void:
	await _expect_internal_rows(SMALL)


# --- AC-15, C4: the panel, the box and the City node ----------------------------------------------

## C4, Contract: "CityNode.ScheduleCrisis(), CityNode.ScheduleOutbreak(), CityNode.ScheduleFestival() (host only, for
## checks)", methods with no parameter, not properties.
func AC15_C4_the_sandboxs_City_node_has_the_methods_ScheduleCrisis_ScheduleOutbreak_and_ScheduleFestival() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	var names: Array[String] = []
	for property: Dictionary in city.get_property_list():
		names.append(property["name"])
	for method_name in ["ScheduleCrisis", "ScheduleOutbreak", "ScheduleFestival"]:
		expect(city.has_method(method_name), "%%City has no method %s() (C4, Contract)." % method_name)
		expect(not names.has(method_name), "%%City has a property %s; C4: a method, not a property." % method_name)
		for method: Dictionary in city.get_method_list():
			if method["name"] == method_name:
				expect_eq((method["args"] as Array).size(), 0, "The number of parameters of %%City.%s()" % method_name)


## AC-15, C1: "an InternalEvents section after ForeignEvents, listing the eight variables of AC-1 and no methods": the last
## of the twenty sections, its labels exactly the eight names, each followed by a new city's value, and nothing after them.
func AC15_on_a_new_launch_the_InternalEvents_section_is_last_after_ForeignEvents_with_the_eight_variables_and_no_methods() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	var panel := _in_editor(sandbox, "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for node in panel.find_children("*", "FoldableContainer", true, false):
		titles.append((node as FoldableContainer).title)
	expect_eq(titles.size(), 20, "Sections of %%ModulesPanel (%s)" % [titles])
	expect(titles.size() >= 2 and titles[-1] == "InternalEvents" and titles[-2] == "ForeignEvents",
			"The sections of %%ModulesPanel are %s: InternalEvents is not the last, right after ForeignEvents." % [titles])
	var section := _internal_section(sandbox)
	if section == null:
		return
	var texts: Array[String] = []
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and label.text != "":
			texts.append(label.text)
	var expected: Array[String] = []
	for index in INTERNAL_VARIABLES.size():
		expected.append(INTERNAL_VARIABLES[index])
		expected.append(INTERNAL_NEW_VALUES[index])
	expect_eq(texts, expected, "The texts of the InternalEvents section on a new launch: each variable then its value, and no method")


func AC15_on_a_new_launch_the_InternalEvents_section_shows_economic_crisis_false() -> void:
	var section := _internal_section(open_sandbox())
	if section == null:
		return
	expect_eq(_section_value(section, "economic_crisis"), "false", "Modules panel, InternalEvents: economic_crisis on a new launch")
	expect_eq(_section_value(section, "production_cut"), "0", "Modules panel, InternalEvents: production_cut on a new launch")


func AC15_after_ScheduleCrisis_and_one_month_step_the_InternalEvents_section_shows_economic_crisis_true_and_production_cut_30() -> void:
	var sandbox := await _scheduled_sandbox("ScheduleCrisis", 1)
	if sandbox == null:
		return
	var section := _internal_section(sandbox)
	if section == null:
		return
	expect_eq(_section_value(section, "economic_crisis"), "true",
			"Modules panel, InternalEvents: economic_crisis after %City.ScheduleCrisis() and one month step")
	expect_eq(_section_value(section, "production_cut"), "30",
			"Modules panel, InternalEvents: production_cut after %City.ScheduleCrisis() and one month step")


func AC15_after_ScheduleCrisis_and_one_month_step_the_InternalEvents_box_shows_economic_crisis_true_and_production_cut_30() -> void:
	var sandbox := await _scheduled_sandbox("ScheduleCrisis", 1)
	if sandbox == null or not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "InternalEvents", "economic_crisis"), "true",
			"InternalEvents box: economic_crisis after %City.ScheduleCrisis() and one month step")
	expect_eq(_box_value(sandbox, "InternalEvents", "production_cut"), "30",
			"InternalEvents box: production_cut after %City.ScheduleCrisis() and one month step")


# --- AC-18 ----------------------------------------------------------------------------------------

## AC-18, C4: "nothing about internal events is in the City node's inspector".
func AC18_the_City_node_has_no_inspector_property_for_internal_events() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	for property: Dictionary in city.get_property_list():
		var name: String = property["name"]
		if (int(property["usage"]) & PROPERTY_USAGE_EDITOR) == 0:
			continue
		var lower := name.to_lower()
		for word in ["internal", "crisis", "outbreak", "festival", "productioncut", "sickness", "monthsleft"]:
			expect(not lower.contains(word), "%%City has the inspector property %s (C4: nothing about internal events is in the inspector)." % name)


## AC-18: "after a relaunch the Modules panel shows economic_crisis false and extra_sickness 0" (D-046: nothing is saved
## between launches): a crisis and an outbreak applied in a first sandbox, then a new copy of the sandbox after it is freed.
func AC18_after_a_relaunch_the_InternalEvents_section_shows_economic_crisis_false_and_extra_sickness_0() -> void:
	var first := open_sandbox()
	var city := _city(first) if first != null else null
	if city == null:
		return
	for method_name in ["ScheduleCrisis", "ScheduleOutbreak"]:
		if not city.has_method(method_name):
			problem("%%City has no method %s() (C4, Contract)." % method_name)
			return
		city.call(method_name)
	if not advance_clock(first, 10.0):
		return
	var before := _internal_section(first)
	if before == null:
		return
	expect_eq(_section_value(before, "economic_crisis"), "true", "Setup: InternalEvents economic_crisis after the scheduled crisis")
	expect_eq(_section_value(before, "extra_sickness"), "5", "Setup: InternalEvents extra_sickness after the scheduled outbreak")
	first.get_parent().remove_child(first)
	first.free()

	var second := open_sandbox()
	var again := _internal_section(second) if second != null else null
	if again == null:
		return
	expect_eq(_section_value(again, "economic_crisis"), "false", "InternalEvents: economic_crisis after a relaunch")
	expect_eq(_section_value(again, "extra_sickness"), "0", "InternalEvents: extra_sickness after a relaunch")


# --- AC-30: a long value --------------------------------------------------------------------------

func AC30_at_1920_by_1080_after_ScheduleOutbreak_and_two_month_steps_the_panel_shows_extra_sickness_in_full() -> void:
	await _expect_ac30_panel(BIG)


func AC30_at_1152_by_648_after_ScheduleOutbreak_and_two_month_steps_the_panel_shows_extra_sickness_in_full() -> void:
	await _expect_ac30_panel(SMALL)


## AC-30: "the Modules panel shows extra_sickness as 3.3333333333333335 in full, on the line below its name when it does not
## fit beside it (D-180)": in full; on its own line exactly when it does not fit beside the name (spec 067 L1, rows within 1
## unit of the limit left out).
func _expect_ac30_panel(window: Vector2i) -> void:
	var sandbox := await _editor_sandbox(window)
	if sandbox == null or not _schedule(sandbox, "ScheduleOutbreak", 2):
		return
	var panel := await _show_only(sandbox, ["InternalEvents"])
	if panel == null:
		return
	var what := "In a %d x %d window, InternalEvents after %%City.ScheduleOutbreak(), two month steps and a refresh" % [window.x, window.y]
	var row := _row(panel, "InternalEvents", "extra_sickness", what)
	if row.is_empty():
		return
	expect_eq(row["value"].text, SECOND_MONTH_SICKNESS, "%s: extra_sickness's value" % what)
	_expect_in_full(row["value"], "%s: extra_sickness's value" % what)
	var slack := _slack(row)
	if slack < -UNIT:
		_expect_own_line(row, "%s: extra_sickness's value (it does not fit beside its name)" % what)
	elif slack > UNIT:
		_expect_name_line(row, "%s: extra_sickness's value (it fits beside its name)" % what)


## AC-30: "at 1920 x 1080 the sandbox's InternalEvents box shows the same text on its row, not cut with …" (L6: one line
## per row in the sandbox).
func AC30_at_1920_by_1080_after_ScheduleOutbreak_and_two_month_steps_the_InternalEvents_box_shows_extra_sickness_on_its_row_not_cut() -> void:
	var sandbox: Control = await _starting_sandbox(BIG)
	if sandbox == null or not _schedule(sandbox, "ScheduleOutbreak", 2):
		return
	if not _refresh_boxes(sandbox):
		return
	await _fit_settle()
	var box := _box(sandbox, "InternalEvents")
	if box == null:
		return
	var what := "In a 1920 x 1080 window, the InternalEvents box after %City.ScheduleOutbreak() and two month steps"
	var name_label := _name_label(box, "extra_sickness", what)
	var values := _value_labels(box)
	if name_label == null:
		return
	if not values.has("extra_sickness"):
		problem("%s: extra_sickness has no value label." % what)
		return
	var value: Label = values["extra_sickness"]
	expect_eq(value.text, SECOND_MONTH_SICKNESS, "%s: extra_sickness's value" % what)
	_expect_name_line({"name": name_label, "value": value}, "%s: extra_sickness's value" % what)
	_expect_in_full(value, "%s: extra_sickness's value" % what)


# --- Helpers ---------------------------------------------------------------------------------------

## AC-16: twenty boxes in the order of CityModules.All; InternalEvents fourth in the fifth row, right of ForeignEvents,
## under Environment, 8 units from the sandbox's right and bottom edges.
func _expect_twentieth_box(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _boxes(sandbox)
	expect_eq(boxes.size(), 20, "In a %d x %d window, the boxes under %%ModuleBoxes" % [window.x, window.y])
	if boxes.size() != 20:
		return
	var titles: Array[String] = []
	for box in boxes:
		titles.append(_title_of(box))
	expect_eq(titles, MODULES, "In a %d x %d window, the titles of the boxes in tree order (CityModules.All)" % [window.x, window.y])
	expect_eq(titles[-1], "InternalEvents", "In a %d x %d window, the title of the twentieth box" % [window.x, window.y])
	_expect_box_in_place(sandbox, boxes, 19, window)


## AC-16: spec 039 G3a (same size, the grid's cells, inside the window) on the twenty boxes.
func _expect_twenty_g3a(window: Vector2i) -> void:
	expect_eq(MODULES.size(), 20, "Setup: the modules the boxes follow (spec011's MODULES)")
	await _expect_g3a(window)


func _expect_internal_rows_fit(window: Vector2i) -> void:
	await _expect_rows_fit(window, "InternalEvents")


func _expect_events_boxes_fit(window: Vector2i) -> void:
	await _expect_rows_fit(window, "NaturalEvents")
	for child in root.get_children():
		child.queue_free()
	await process_frame
	await _expect_rows_fit(window, "ForeignEvents")


## D-174, D-181: the rows' container of every box has the same separation: 4, or 2 when the InternalEvents box's eight rows
## would not fit in its scroll area 4 apart (their height at 2 apart plus 7 x 2 more is taller than the scroll area).
func _expect_rows_apart(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _the_boxes(sandbox, window)
	if boxes.is_empty():
		return
	var separations := {}
	for index in boxes.size():
		var what := "In a %d x %d window, the %s box" % [window.x, window.y, MODULES[index]]
		var rows := _rows_container_of(boxes[index], what)
		if rows == null:
			continue
		separations[MODULES[index]] = rows.get_theme_constant("separation")
	var kinds: Array = []
	for value in separations.values():
		if not kinds.has(value):
			kinds.append(value)
	expect_eq(kinds.size(), 1, "In a %d x %d window, the different row separations of the boxes (%s)" % [window.x, window.y, separations])
	if kinds.size() != 1:
		return
	var apart: int = kinds[0]
	expect(apart == ROWS_APART or apart == ROWS_APART_TIGHT,
			"In a %d x %d window, the rows of every box are %d apart; D-174 and D-181 allow 4, or 2 when the eight rows need it." % [window.x, window.y, apart])
	if apart != ROWS_APART_TIGHT:
		return
	var box := _box(sandbox, "InternalEvents")
	if box == null:
		return
	var what := "In a %d x %d window, the InternalEvents box" % [window.x, window.y]
	var scroll := _scroll_of(box, what)
	var rows := _rows_container_of(box, what)
	if scroll == null or rows == null:
		return
	var at_four := rows.get_combined_minimum_size().y + (INTERNAL_VARIABLES.size() - 1) * (ROWS_APART - ROWS_APART_TIGHT)
	expect(at_four > scroll.size.y + 0.5,
			"%s: the rows stand 2 apart, but its eight rows 4 apart (%.1f units) would fit in its scroll area (%.1f); D-181 keeps 4 then." % [what, at_four, scroll.size.y])


## AC-16, C1: in the starting sandbox, the InternalEvents box's names in the order of AC-1, each with a new city's value.
func _expect_internal_rows(window: Vector2i) -> void:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return
	var box := _box(sandbox, "InternalEvents")
	if box == null:
		return
	var what := "In a %d x %d window, the InternalEvents box" % [window.x, window.y]
	var names: Array[String] = []
	for variable: String in INTERNAL_VARIABLES:
		var label := _name_label(box, variable, what)
		if label != null:
			names.append(label.text)
	expect_eq(names, INTERNAL_VARIABLES, "%s: its row names, in order" % what)
	var values := _value_labels(box)
	expect_eq(values.size(), 8, "%s: value labels (one per variable)" % what)
	var texts: Array[String] = []
	for variable: String in INTERNAL_VARIABLES:
		texts.append((values[variable] as Label).text if values.has(variable) else "(none)")
	expect_eq(texts, INTERNAL_NEW_VALUES, "%s: the values of the starting city before any month step, in the order of AC-1" % what)


## Calls %City.<method_name>() on the sandbox, then lets `months` month steps pass (advance_clock 10 each). False, with the
## problem reported, when a part is missing.
func _schedule(sandbox: Node, method_name: String, months: int) -> bool:
	var city := _city(sandbox)
	if city == null:
		return false
	if not city.has_method(method_name):
		problem("%%City has no method %s() (C4, Contract)." % method_name)
		return false
	city.call(method_name)
	for month in months:
		if not advance_clock(sandbox, 10.0):
			return false
	return true


## A new sandbox whose %City had <method_name>() called, then `months` month steps; null, with the problem reported.
func _scheduled_sandbox(method_name: String, months: int) -> Control:
	var sandbox := open_sandbox()
	if sandbox == null or not _schedule(sandbox, method_name, months):
		return null
	return sandbox


## The Modules panel's InternalEvents section of the sandbox's editor, unfolded and refreshed; null, with the problem reported.
func _internal_section(sandbox: Node) -> FoldableContainer:
	if sandbox == null:
		return null
	var panel := _in_editor(sandbox, "ModulesPanel")
	if panel == null:
		return null
	var section := _section(panel, "InternalEvents")
	if section == null:
		return null
	_unfold(section)
	if not panel.has_method("Refresh"):
		problem("%ModulesPanel has no method Refresh().")
		return null
	panel.call("Refresh")
	return section
