extends "res://tests/godot/spec048_sandbox_boxes.gd"
## Spec 049 AC-23, the sandbox part (rule D2, D-167, D-174) - the sandbox shows eighteen module boxes in three columns and
## six rows: the seventeen of specs 033 to 048 in tree order, then NaturalEvents, at the right of the sixth row beside
## Tourism (row 6, column 3), so every row is full. The boxes keep D-167's rules: all the same fixed size (within 1 unit),
## filling the area of spec 039 G3a (six equal rows) inside the window; in each box the title is the first visible label, at
## the top, and the rows sit in exactly one ScrollContainer whose horizontal scrolling is disabled, 4 units apart. The
## NaturalEvents box lists the six variables of AC-1 with their values, and shows all six with no scroll bar (AC-23: "each
## showing every row without scrolling"; for the other boxes D-167's scrolling stands, see the qa-agent's report). Spec
## 041's AC-33 holds for all eighteen boxes. D2's box rule (D-174): every box uses the theme variation ModuleBox, whose
## panel has a padding of 12 left, 6 top, 12 right and 6 bottom, and its BoxStack (the column holding the title, the
## hairline and the rows) separates them by 2. At 1152 x 648 and at 1920 x 1080.
##
## Built on the box checks of specs 039 to 048 (_boxes_sandbox, _the_boxes, _expect_eighteen_then (spec 047's, restated),
## _scroll_of, _rows_container_of, _name_label, _encloses, _box, _title_of, _labels_in, _starting_sandbox, _value_labels, and
## spec 041's AC-33 helpers), read exactly as there. The variables each box lists are spec011's VARIABLES (restated with the
## six of NaturalEvents).
##
## As the spec says: "the padding" of a box is the content margins of the panel style box it draws with (get_theme_stylebox
## "panel"), "its BoxStack" is the child of the box named BoxStack, a VBoxContainer, and "separates them by 2" is the
## separation it resolves from the theme.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec049_sandbox_boxes.gd

## The last variable of NaturalEvents (spec 049 AC-1), its 6th row.
const EVENTS_LAST_ROW := "forecast_strength"

## D2 (D-174): the padding of every sandbox box, and the separation of its BoxStack.
const MODULE_BOX_VARIATION := "ModuleBox"
const MODULE_BOX_PADDING := {SIDE_LEFT: 12.0, SIDE_TOP: 6.0, SIDE_RIGHT: 12.0, SIDE_BOTTOM: 6.0}
const BOX_STACK_SEPARATION := 2

const EVENTS_BOX_CHECKS: Array[String] = [
	"AC23_at_1920_by_1080_eighteen_boxes_in_tree_order_NaturalEvents_last_at_row_6_column_3_beside_Tourism",
	"AC23_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window",
	"AC23_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC23_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart",
	"AC23_at_1920_by_1080_NaturalEvents_shows_its_six_rows_with_no_scroll_bar_and_forecast_strength_fully_inside_its_scroll_area",
	"AC23_at_1920_by_1080_the_NaturalEvents_box_lists_the_variables_of_AC1_with_their_values",
	"AC23_at_1152_by_648_eighteen_boxes_in_tree_order_NaturalEvents_last_at_row_6_column_3_beside_Tourism",
	"AC23_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window",
	"AC23_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC23_at_1152_by_648_the_rows_of_every_box_are_4_units_apart",
	"AC23_at_1152_by_648_NaturalEvents_shows_its_six_rows_with_no_scroll_bar_and_forecast_strength_fully_inside_its_scroll_area",
	"AC23_at_1152_by_648_the_NaturalEvents_box_lists_the_variables_of_AC1_with_their_values",
	"AC23_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_NaturalEvents_included",
	"AC23_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_NaturalEvents_included",
	"AC23_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_NaturalEvents_included",
	"AC23_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_NaturalEvents_included",
	"AC23_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_NaturalEvents_included",
	"AC23_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_NaturalEvents_included",
	"AC23_D2_every_box_uses_the_theme_variation_ModuleBox_with_a_padding_of_12_6_12_6",
	"AC23_D2_every_box_holds_a_BoxStack_with_the_title_the_hairline_and_the_rows_2_units_apart",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in EVENTS_BOX_CHECKS:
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


func AC23_at_1920_by_1080_eighteen_boxes_in_tree_order_NaturalEvents_last_at_row_6_column_3_beside_Tourism() -> void:
	await _expect_eighteenth_box(BIG)


func AC23_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() -> void:
	await _expect_eighteen_then(BIG, "g3a")


func AC23_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_eighteen_then(BIG, "title")


func AC23_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() -> void:
	await _expect_eighteen_then(BIG, "separation")


func AC23_at_1920_by_1080_NaturalEvents_shows_its_six_rows_with_no_scroll_bar_and_forecast_strength_fully_inside_its_scroll_area() -> void:
	await _expect_events_rows_fit(BIG)


func AC23_at_1920_by_1080_the_NaturalEvents_box_lists_the_variables_of_AC1_with_their_values() -> void:
	await _expect_events_rows(BIG)


func AC23_at_1152_by_648_eighteen_boxes_in_tree_order_NaturalEvents_last_at_row_6_column_3_beside_Tourism() -> void:
	await _expect_eighteenth_box(SMALL)


func AC23_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() -> void:
	await _expect_eighteen_then(SMALL, "g3a")


func AC23_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_eighteen_then(SMALL, "title")


func AC23_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() -> void:
	await _expect_eighteen_then(SMALL, "separation")


func AC23_at_1152_by_648_NaturalEvents_shows_its_six_rows_with_no_scroll_bar_and_forecast_strength_fully_inside_its_scroll_area() -> void:
	await _expect_events_rows_fit(SMALL)


func AC23_at_1152_by_648_the_NaturalEvents_box_lists_the_variables_of_AC1_with_their_values() -> void:
	await _expect_events_rows(SMALL)


func AC23_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_NaturalEvents_included() -> void:
	if await _eighteen_starting_boxes_with_events(BIG):
		await _expect_values_clear_of_the_bar(BIG)


func AC23_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_NaturalEvents_included() -> void:
	if await _eighteen_starting_boxes_with_events(BIG):
		await _expect_values_at_the_edge(BIG)


func AC23_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_NaturalEvents_included() -> void:
	if await _eighteen_starting_boxes_with_events(BIG):
		await _expect_values_in_full(BIG)


func AC23_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_NaturalEvents_included() -> void:
	if await _eighteen_starting_boxes_with_events(SMALL):
		await _expect_values_clear_of_the_bar(SMALL)


func AC23_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_NaturalEvents_included() -> void:
	if await _eighteen_starting_boxes_with_events(SMALL):
		await _expect_values_at_the_edge(SMALL)


func AC23_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_NaturalEvents_included() -> void:
	if await _eighteen_starting_boxes_with_events(SMALL):
		await _expect_values_in_full(SMALL)


## D2 (D-174): "every sandbox module box uses the theme variation ModuleBox, with padding 12 left, 6 top, 12 right, 6
## bottom". Checked on the eighteen boxes at the default window size; the white card look of spec 011 AC-14 stays
## (spec011_sandbox_and_editor_window.gd checks it).
func AC23_D2_every_box_uses_the_theme_variation_ModuleBox_with_a_padding_of_12_6_12_6() -> void:
	var sandbox := open_sandbox()
	if sandbox == null or _in_sandbox(sandbox, "ModuleBoxes") == null:
		return
	var boxes := _boxes(sandbox)
	expect_eq(boxes.size(), 18, "Boxes under %ModuleBoxes")
	for box in boxes:
		var what := "The %s box" % _title_of(box)
		expect_eq(String(box.theme_type_variation), MODULE_BOX_VARIATION, "%s, its theme type variation" % what)
		var style := box.get_theme_stylebox("panel")
		if style == null:
			problem("%s draws no panel style box." % what)
			continue
		for side: int in MODULE_BOX_PADDING:
			expect(absf(style.get_margin(side) - MODULE_BOX_PADDING[side]) <= 0.01,
					"%s: its padding on side %d is %.2f; D2 gives %.0f (12 left, 6 top, 12 right, 6 bottom)." % [what, side, style.get_margin(side), MODULE_BOX_PADDING[side]])


## D2 (D-174): "its BoxStack (the column holding the title, the hairline and the rows) separates them by 2": the box's one
## child is a VBoxContainer named BoxStack whose visible children are, in order, the title label, the hairline (an
## HSeparator) and the scroll area of the rows, and whose separation resolves to 2.
func AC23_D2_every_box_holds_a_BoxStack_with_the_title_the_hairline_and_the_rows_2_units_apart() -> void:
	var sandbox := open_sandbox()
	if sandbox == null or _in_sandbox(sandbox, "ModuleBoxes") == null:
		return
	var boxes := _boxes(sandbox)
	expect_eq(boxes.size(), 18, "Boxes under %ModuleBoxes")
	for box in boxes:
		var what := "The %s box" % _title_of(box)
		var stack := box.find_child("BoxStack", false, false) as VBoxContainer
		if stack == null:
			problem("%s has no child VBoxContainer named BoxStack (its children: %s)." % [what, box.get_children()])
			continue
		expect_eq(stack.get_theme_constant("separation"), BOX_STACK_SEPARATION, "%s, the separation of its BoxStack" % what)
		var kinds: Array[String] = []
		for child in stack.get_children():
			if child is Control and (child as Control).visible:
				kinds.append(child.get_class())
		expect_eq(kinds, ["Label", "HSeparator", "ScrollContainer"] as Array[String],
				"%s: the visible children of its BoxStack (the title, the hairline, the rows' scroll area), in order" % what)


# --- The checks --------------------------------------------------------------------------------------

## D2: eighteen boxes, the seventeen of today in their order then NaturalEvents; NaturalEvents in the third column of the
## sixth row, right of Tourism and under Leisure, 8 units from the sandbox's right and bottom edges.
func _expect_eighteenth_box(window: Vector2i) -> void:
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
			"Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism",
			"NaturalEvents"] as Array[String],
			"In a %d x %d window, the titles of the boxes in tree order" % [window.x, window.y])
	var area := sandbox.get_global_rect()
	var width := (area.size.x - 4 * GAP) / 3.0
	var height := (area.size.y - TOP_BAND - 6 * GAP) / 6.0
	var leisure := boxes[14].get_global_rect()
	var tourism := boxes[16].get_global_rect()
	var events := boxes[17].get_global_rect()
	var what := "In a %d x %d window, the NaturalEvents box" % [window.x, window.y]
	_expect_near(events.position.x - tourism.end.x, GAP, "%s, gap to the Tourism box on its left" % what)
	_expect_near(events.position.y, tourism.position.y, "%s, top edge (the same row as Tourism)" % what)
	_expect_near(events.position.x, leisure.position.x, "%s, left edge (under the Leisure box, column 3)" % what)
	_expect_near(events.position.y - leisure.end.y, GAP, "%s, gap to the Leisure box above it" % what)
	_expect_near(events.position.y - area.position.y, TOP_BAND + 5 * (height + GAP), "%s, top edge (row 6)" % what, maxf(PX, 5))
	_expect_near(area.end.x - events.end.x, GAP, "%s, right edge (8 units from the sandbox's right edge)" % what)
	_expect_near(area.end.y - events.end.y, GAP, "%s, bottom edge (8 units above the sandbox's bottom edge)" % what)
	_expect_near(events.size.x, width, "%s, width" % what)
	_expect_near(events.size.y, height, "%s, height" % what)


## AC-23: "each showing every row without scrolling" for the NaturalEvents box: no vertical scroll bar, the scroll area at
## its top, every one of its six rows with its value fully inside the scroll area, the title inside the box.
func _expect_events_rows_fit(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "NaturalEvents")
	if box == null:
		return
	var what := "In a %d x %d window, the NaturalEvents box" % [window.x, window.y]
	var scroll := _scroll_of(box, what)
	if scroll == null or _rows_container_of(box, what) == null:
		return
	expect(not scroll.get_v_scroll_bar().visible, "%s shows a vertical scroll bar; AC-23: its six rows show without scrolling." % what)
	expect_eq(scroll.scroll_vertical, 0, "%s: the scroll position of its scroll area" % what)
	var area := scroll.get_global_rect()
	for variable: String in VARIABLES["NaturalEvents"]:
		var label := _name_label(box, variable, what)
		if label == null:
			continue
		expect(_encloses(area, label.get_global_rect()), "%s: the row %s (%s) is not fully inside the scroll area (%s)." % [what, variable, label.get_global_rect(), area])
		var row := label.get_parent() as Control
		if row != null:
			expect(_encloses(area, row.get_global_rect()), "%s: the row %s with its value (%s) is not fully inside the scroll area (%s)." % [what, variable, row.get_global_rect(), area])
	var title := _labels_in(box)[0]
	expect_eq(title.text, "NaturalEvents", "%s: its first visible label (the title)" % what)
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s: the title is not inside the box." % what)


## AC-23: "its box lists the variables of AC-1 with their values": in the starting sandbox, the NaturalEvents box's names in
## order, each with a value label; the values of a city before any month step (false 0 0 0 false 0).
func _expect_events_rows(window: Vector2i) -> void:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return
	var box := _box(sandbox, "NaturalEvents")
	if box == null:
		return
	var what := "In a %d x %d window, the NaturalEvents box" % [window.x, window.y]
	var expected: Array[String] = []
	var names: Array[String] = []
	for variable: String in VARIABLES["NaturalEvents"]:
		expected.append(variable)
		var label := _name_label(box, variable, what)
		if label != null:
			names.append(label.text)
	expect_eq(names, ["earthquake", "earthquake_strength", "earthquake_count", "buildings_lost", "earthquake_forecast",
			"forecast_strength"] as Array[String], "%s: its row names, in order" % what)
	var values := _value_labels(box)
	expect_eq(values.size(), 6, "%s: value labels (one per variable)" % what)
	var texts: Array[String] = []
	for variable: String in expected:
		texts.append((values[variable] as Label).text if values.has(variable) else "(none)")
	expect_eq(texts, ["false", "0", "0", "0", "false", "0"] as Array[String],
			"%s: the values of the starting city before any month step, in the order of AC-1" % what)


## AC-33 for all eighteen boxes: true when the starting sandbox has them, the NaturalEvents box among them with a value
## label for each of its six variables; false, with the problem reported, otherwise.
func _eighteen_starting_boxes_with_events(window: Vector2i) -> bool:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return false
	var count := _boxes(sandbox).size()
	expect_eq(count, 18, "In a %d x %d window, the boxes of the starting sandbox" % [window.x, window.y])
	var box := _box(sandbox, "NaturalEvents")
	if box == null:
		return false
	var values := _value_labels(box)
	expect_eq(values.size(), 6, "In a %d x %d window, value labels in the NaturalEvents box (one per variable)" % [window.x, window.y])
	for child in root.get_children():
		child.queue_free()
	await process_frame
	return count == 18 and values.size() == 6
