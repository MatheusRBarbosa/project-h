extends "res://tests/godot/spec040_sandbox_boxes.gd"
## Spec 041 AC-26 (rule G4, D-167) - the sandbox shows twelve module boxes in three columns and four full rows: the eleven
## of today, then Emergency, on the fourth row on the right. All the boxes have the same fixed size and fill the area of
## spec 039 G3a inside the window; in each box the title is the first visible label, at the top, and the rows sit in exactly
## one ScrollContainer that does not scroll sideways; with Emergency's scroll area scrolled to its end, its last row
## (build_cost) lies fully inside the scroll area while the title stays at the top. At 1152 x 648 and at 1920 x 1080.
##
## AC-33 (G4, after the look check) - the scroll bar never covers a value, in every box: "In the sandbox with the starting
## city" is a new copy of Sandbox.tscn laid out in the window with its own city (not set to 0), refreshed. For each of the
## twelve boxes:
## - when its vertical scroll bar is visible, the right edge of every value label is at least 4 units left of the bar's left
##   edge, in global coordinates, both with the area at the top and scrolled to its end;
## - when it is not visible, the right edge of every value label is within 1 unit of the scroll area's right edge;
## - every value shows in full, not cut with "...": the label is at least as wide as its text in its own font.
## A value label is the label of a variable's row (the parent of the name label) other than the name label.
##
## Built on spec 039's and 040's box checks: _boxes_sandbox (every value of %City set to 0), _the_boxes, _expect_g3a,
## _expect_title_and_scroll_area, _scroll_of, _rows_container_of, _name_label, _encloses, _scroll_to_end, _box, _title_of
## and _labels_in are read exactly as there. The variables each box lists are spec011's VARIABLES (restated with the twelve
## of Emergency).
## Restated by spec 046 (E2, AC-29, D-167): fifteen boxes; Leisure is the fifteenth, at the right of the fifth row, so the
## five rows are full. The checks named after fourteen boxes are renamed after fifteen.
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec041_sandbox_boxes.gd
## Restated by spec 047 (D2, AC-14, D-167): sixteen boxes in six rows; Environment is the sixteenth, alone at the left of
## the sixth row, and every row is a sixth of the height. The checks named after fifteen boxes are renamed after sixteen.
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, still in six rows; Tourism is the seventeenth, beside
## Environment in the middle of the sixth row. The checks named after sixteen boxes are renamed after seventeen.

## The last variable of Emergency (spec 041 A2), its 12th row.
const EMERGENCY_LAST_ROW := "build_cost"

## AC-33: "every value ends at least 4 units left of the bar"; "within 1 unit of the scroll area's right edge".
const BAR_CLEARANCE := 4.0
const EDGE_TOLERANCE := 1.0

## AC-33: "at 1920 x 1080 at least Economy and Emergency" show their scroll bars.
const SCROLLING_AT_BIG: Array[String] = ["Economy", "Emergency"]

## AC-33: two values of the starting city named by the spec, as they must show.
const STARTING_VALUES := {"Economy": {"budget": "10000"}, "Emergency": {"build_cost": "2500"}}

const EMERGENCY_BOX_CHECKS: Array[String] = [
	"AC26_at_1920_by_1080_eighteen_boxes_in_tree_order_Emergency_twelfth_at_row_4_column_3",
	"AC26_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window",
	"AC26_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC26_at_1920_by_1080_scrolled_to_its_end_Emergency_shows_build_cost_fully_inside_its_scroll_area_and_the_title_at_the_top",
	"AC26_at_1152_by_648_eighteen_boxes_in_tree_order_Emergency_twelfth_at_row_4_column_3",
	"AC26_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window",
	"AC26_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC26_at_1152_by_648_scrolled_to_its_end_Emergency_shows_build_cost_fully_inside_its_scroll_area_and_the_title_at_the_top",
	"AC33_at_1920_by_1080_Economy_and_Emergency_show_their_vertical_scroll_bars",
	"AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_ends_4_units_left_of_it_at_the_top_and_at_the_end",
	"AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_ends_within_1_unit_of_the_scroll_areas_right_edge",
	"AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full",
	"AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_ends_4_units_left_of_it_at_the_top_and_at_the_end",
	"AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_ends_within_1_unit_of_the_scroll_areas_right_edge",
	"AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in EMERGENCY_BOX_CHECKS:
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


func AC26_at_1920_by_1080_eighteen_boxes_in_tree_order_Emergency_twelfth_at_row_4_column_3() -> void:
	await _expect_twelfth_box(BIG)


func AC26_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() -> void:
	await _expect_eleven_then(BIG, "g3a")


func AC26_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_eleven_then(BIG, "title")


func AC26_at_1920_by_1080_scrolled_to_its_end_Emergency_shows_build_cost_fully_inside_its_scroll_area_and_the_title_at_the_top() -> void:
	await _expect_emergency_scrolled_to_its_end(BIG)


func AC26_at_1152_by_648_eighteen_boxes_in_tree_order_Emergency_twelfth_at_row_4_column_3() -> void:
	await _expect_twelfth_box(SMALL)


func AC26_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() -> void:
	await _expect_eleven_then(SMALL, "g3a")


func AC26_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_eleven_then(SMALL, "title")


func AC26_at_1152_by_648_scrolled_to_its_end_Emergency_shows_build_cost_fully_inside_its_scroll_area_and_the_title_at_the_top() -> void:
	await _expect_emergency_scrolled_to_its_end(SMALL)


func AC33_at_1920_by_1080_Economy_and_Emergency_show_their_vertical_scroll_bars() -> void:
	var sandbox: Control = await _starting_sandbox(BIG)
	if sandbox == null:
		return
	for module in SCROLLING_AT_BIG:
		var box := _box(sandbox, module)
		if box == null:
			continue
		var scroll := _scroll_of(box, "In a 1920 x 1080 window, the %s box" % module)
		if scroll != null:
			expect(scroll.get_v_scroll_bar().visible, "In a 1920 x 1080 window, the %s box shows no vertical scroll bar; AC-33 says it does." % module)


func AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_ends_4_units_left_of_it_at_the_top_and_at_the_end() -> void:
	await _expect_values_clear_of_the_bar(BIG)


func AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_ends_within_1_unit_of_the_scroll_areas_right_edge() -> void:
	await _expect_values_at_the_edge(BIG)


func AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full() -> void:
	await _expect_values_in_full(BIG)


func AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_ends_4_units_left_of_it_at_the_top_and_at_the_end() -> void:
	await _expect_values_clear_of_the_bar(SMALL)


func AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_ends_within_1_unit_of_the_scroll_areas_right_edge() -> void:
	await _expect_values_at_the_edge(SMALL)


func AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full() -> void:
	await _expect_values_in_full(SMALL)


# --- AC-26 ---------------------------------------------------------------------------------------------

## G4: twelve boxes, the eleven of today in their order then Emergency; Emergency in the third column of the fourth row,
## beside Security and under Telecom, 8 units from the window's right and bottom edges. Restated by spec 043 (E3): fourteen
## boxes, Education after Emergency on a fifth row, so Emergency ends 8 units above that row, not above the bottom edge.
## Restated by spec 045 (E2, AC-29, D-167): fourteen boxes; Transport is the fourteenth, in the middle of the fifth row.
func _expect_twelfth_box(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _boxes(sandbox)
	expect_eq(boxes.size(), 18, "In a %d x %d window, the boxes under %%ModuleBoxes" % [window.x, window.y])
	if boxes.size() != 18:
		return
	var titles: Array[String] = []
	for box in boxes:
		titles.append(_title_of(box))
	expect_eq(titles, ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities",
			"Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents"] as Array[String], "In a %d x %d window, the titles of the boxes in tree order" % [window.x, window.y])
	var area := sandbox.get_global_rect()
	var width := (area.size.x - 4 * GAP) / 3.0
	var height := (area.size.y - TOP_BAND - 6 * GAP) / 6.0
	var telecom := boxes[8].get_global_rect()
	var security := boxes[10].get_global_rect()
	var emergency := boxes[11].get_global_rect()
	var what := "In a %d x %d window, the Emergency box" % [window.x, window.y]
	_expect_near(emergency.position.x - area.position.x, GAP + 2 * (width + GAP), "%s, left edge (column 3)" % what)
	_expect_near(emergency.position.x, telecom.position.x, "%s, left edge (under the Telecom box, column 3)" % what)
	_expect_near(emergency.position.y - telecom.end.y, GAP, "%s, gap to the Telecom box above it" % what)
	_expect_near(emergency.position.x - security.end.x, GAP, "%s, gap to the Security box on its left" % what)
	_expect_near(emergency.position.y, security.position.y, "%s, top edge (the same row as the Security box, row 4)" % what)
	_expect_near(emergency.position.y - area.position.y, TOP_BAND + 3 * (height + GAP), "%s, top edge (row 4)" % what)
	_expect_near(area.end.x - emergency.end.x, GAP, "%s, right edge (8 units from the sandbox's right edge)" % what)
	# Restated by spec 043: a fifth row follows, so the Emergency box ends 8 units above its top.
	_expect_near(area.position.y + TOP_BAND + 4 * (height + GAP) - emergency.end.y, GAP, "%s, bottom edge (8 units above the fifth row)" % what)
	_expect_near(emergency.size.x, width, "%s, width" % what)
	_expect_near(emergency.size.y, height, "%s, height" % what)


## G4: with Emergency's scroll area scrolled to its end, build_cost (its 12th row) with its value lies fully inside the
## scroll area, and the title stays at the top of the box.
func _expect_emergency_scrolled_to_its_end(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "Emergency")
	if box == null:
		return
	var what := "In a %d x %d window, the Emergency box" % [window.x, window.y]
	var scroll := _scroll_of(box, what)
	if scroll == null or _rows_container_of(box, what) == null:
		return
	var title := _labels_in(box)[0]
	var title_before := title.get_global_rect()
	await _scroll_to_end(scroll)
	var last := _name_label(box, EMERGENCY_LAST_ROW, what)
	if last == null:
		return
	var area := scroll.get_global_rect()
	expect(_encloses(area, last.get_global_rect()), "%s scrolled to its end: the row %s (%s) is not fully inside the scroll area (%s)." % [what, EMERGENCY_LAST_ROW, last.get_global_rect(), area])
	var row := last.get_parent() as Control
	if row != null:
		expect(_encloses(area, row.get_global_rect()), "%s scrolled to its end: the row %s with its value (%s) is not fully inside the scroll area (%s)." % [what, EMERGENCY_LAST_ROW, row.get_global_rect(), area])
	_expect_near(title.get_global_rect().position.y, title_before.position.y, "%s scrolled to its end: the title's top (it stays at the top)" % what)
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s scrolled to its end: the title is no longer inside the box." % what)


# --- AC-33 ---------------------------------------------------------------------------------------------

## "In the sandbox with the starting city": a new copy of the sandbox laid out in `window`, its own %City as the scene has
## it, the boxes refreshed. Null, with the problem reported, when it cannot be made or there are not fourteen boxes
## (restated by spec 043).
func _starting_sandbox(window: Vector2i) -> Control:
	var sandbox: Control = await _fit_sandbox(window)
	if sandbox == null or _in_sandbox(sandbox, "ModuleBoxes") == null:
		return null
	var boxes := _in_sandbox(sandbox, "ModuleBoxes")
	if boxes.has_method("Refresh"):
		boxes.call("Refresh")
	await _fit_settle()
	if _the_boxes(sandbox, window).is_empty():
		return null
	return sandbox


## The value labels of a box, by variable: the labels of each variable's row other than its name label.
func _value_labels(box: Node) -> Dictionary:
	var values := {}
	var variables: Array = VARIABLES.get(_title_of(box), [])
	for node in box.find_children("*", "Label", true, false):
		var name_label := node as Label
		if not variables.has(name_label.text) or values.has(name_label.text):
			continue
		var row := name_label.get_parent()
		if row == null:
			continue
		for other in row.get_children():
			if other is Label and other != name_label:
				values[name_label.text] = other
				break
	return values


func _expect_values_clear_of_the_bar(window: Vector2i) -> void:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return
	var shown := 0
	for box in _boxes(sandbox):
		var what := "In a %d x %d window, the %s box" % [window.x, window.y, _title_of(box)]
		var scroll := _scroll_of(box, what)
		if scroll == null or not scroll.get_v_scroll_bar().visible:
			continue
		shown += 1
		for at in ["at the top", "scrolled to its end"]:
			if at != "at the top":
				await _scroll_to_end(scroll)
			else:
				scroll.scroll_vertical = 0
				await _fit_settle()
			var bar_left := scroll.get_v_scroll_bar().get_global_rect().position.x
			var values := _value_labels(box)
			for variable: String in values:
				var label := values[variable] as Label
				if not label.is_visible_in_tree():
					continue
				var right := label.get_global_rect().end.x
				expect(right <= bar_left - BAR_CLEARANCE + 0.01,
						"%s %s: the value of %s ends at x = %.1f, %.1f units left of the scroll bar (left edge at %.1f); AC-33 needs at least %.0f." % [what, at, variable, right, bar_left - right, bar_left, BAR_CLEARANCE])
	expect(shown > 0, "Setup: in a %d x %d window no box shows a vertical scroll bar, so nothing was checked." % [window.x, window.y])


func _expect_values_at_the_edge(window: Vector2i) -> void:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return
	for box in _boxes(sandbox):
		var what := "In a %d x %d window, the %s box" % [window.x, window.y, _title_of(box)]
		var scroll := _scroll_of(box, what)
		if scroll == null or scroll.get_v_scroll_bar().visible:
			continue
		var edge := scroll.get_global_rect().end.x
		var values := _value_labels(box)
		expect(not values.is_empty(), "%s shows no value label." % what)
		for variable: String in values:
			var right := (values[variable] as Label).get_global_rect().end.x
			expect(absf(right - edge) <= EDGE_TOLERANCE,
					"%s (no scroll bar): the value of %s ends at x = %.1f, not within %.0f unit of the scroll area's right edge (%.1f)." % [what, variable, right, EDGE_TOLERANCE, edge])


func _expect_values_in_full(window: Vector2i) -> void:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return
	for box in _boxes(sandbox):
		var title := _title_of(box)
		var what := "In a %d x %d window, the %s box" % [window.x, window.y, title]
		var values := _value_labels(box)
		var named: Dictionary = STARTING_VALUES.get(title, {})
		for variable: String in named:
			if not values.has(variable):
				problem("%s shows no row %s." % [what, variable])
			else:
				expect_eq((values[variable] as Label).text, named[variable], "%s: the value of %s" % [what, variable])
		for variable: String in values:
			var label := values[variable] as Label
			var font := label.get_theme_font("font")
			var size := label.get_theme_font_size("font_size")
			var needed := font.get_string_size(label.text, HORIZONTAL_ALIGNMENT_LEFT, -1, size).x
			var style := label.get_theme_stylebox("normal")
			var room := label.size.x - (style.get_margin(SIDE_LEFT) + style.get_margin(SIDE_RIGHT) if style != null else 0.0)
			expect(needed <= room + 0.5,
					"%s: the value of %s, \"%s\", needs %.1f units but its label has %.1f, so it is cut with an ellipsis." % [what, variable, label.text, needed, room])
