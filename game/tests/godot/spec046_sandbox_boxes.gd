extends "res://tests/godot/spec045_sandbox_boxes.gd"
## Spec 046 AC-29, the sandbox part (rule E2, D-167) - the sandbox shows fifteen module boxes in three columns and five
## rows: the fourteen of specs 033 to 045 in tree order, then Leisure, at the right of the fifth row (row 5, column 3).
## The boxes keep D-167's rules: all the same fixed size (within 1 unit), filling the area of spec 039 G3a inside the
## window; in each box the title is the first visible label, at the top, and the rows sit in exactly one ScrollContainer
## whose horizontal scrolling is disabled, 4 units apart; the Leisure box shows its four rows with no vertical scroll bar
## visible, its last row (happiness_bonus) fully inside the scroll area. Spec 041's AC-33 holds for all fifteen boxes:
## where a vertical scroll bar is visible, every value ends at least 4 units left of it, at the top and scrolled to its
## end; where none is, every value ends within 1 unit of the scroll area's right edge; every value of the starting city
## shows in full. At 1152 x 648 and at 1920 x 1080.
##
## Built on the box checks of specs 039 to 045 (_boxes_sandbox, _the_boxes, _expect_g3a, _expect_title_and_scroll_area,
## _expect_row_separation, _scroll_of, _rows_container_of, _name_label, _encloses, _box, _title_of, _labels_in,
## _starting_sandbox, _value_labels, and spec 041's AC-33 helpers), read exactly as there. The variables each box lists are
## spec011's VARIABLES (restated with the four of Leisure).
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec046_sandbox_boxes.gd
## Restated by spec 047 (D2, AC-14, D-167): sixteen boxes in six rows; Environment is the sixteenth, alone at the left of
## the sixth row, and every row is a sixth of the height. The checks named after fifteen boxes are renamed after sixteen.
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, still in six rows; Tourism is the seventeenth, beside
## Environment in the middle of the sixth row. The checks named after sixteen boxes are renamed after seventeen.

## The last variable of Leisure (spec 046 AC-1), its 4th row.
const LEISURE_LAST_ROW := "happiness_bonus"

const LEISURE_BOX_CHECKS: Array[String] = [
	"AC29_at_1920_by_1080_eighteen_boxes_in_tree_order_the_fourteen_of_today_then_Leisure_at_row_5_column_3",
	"AC29_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window",
	"AC29_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC29_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart",
	"AC29_at_1920_by_1080_Leisure_shows_its_four_rows_with_no_scroll_bar_and_happiness_bonus_fully_inside_its_scroll_area",
	"AC29_at_1152_by_648_eighteen_boxes_in_tree_order_the_fourteen_of_today_then_Leisure_at_row_5_column_3",
	"AC29_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window",
	"AC29_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC29_at_1152_by_648_the_rows_of_every_box_are_4_units_apart",
	"AC29_at_1152_by_648_Leisure_shows_its_four_rows_with_no_scroll_bar_and_happiness_bonus_fully_inside_its_scroll_area",
	"AC29_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_Leisure_included",
	"AC29_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_Leisure_included",
	"AC29_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_Leisure_included",
	"AC29_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_Leisure_included",
	"AC29_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_Leisure_included",
	"AC29_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_Leisure_included",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in LEISURE_BOX_CHECKS:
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


func AC29_at_1920_by_1080_eighteen_boxes_in_tree_order_the_fourteen_of_today_then_Leisure_at_row_5_column_3() -> void:
	await _expect_fifteenth_box(BIG)


func AC29_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() -> void:
	await _expect_fifteen_then(BIG, "g3a")


func AC29_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_fifteen_then(BIG, "title")


func AC29_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() -> void:
	await _expect_fifteen_then(BIG, "separation")


func AC29_at_1920_by_1080_Leisure_shows_its_four_rows_with_no_scroll_bar_and_happiness_bonus_fully_inside_its_scroll_area() -> void:
	await _expect_leisure_rows_fit(BIG)


func AC29_at_1152_by_648_eighteen_boxes_in_tree_order_the_fourteen_of_today_then_Leisure_at_row_5_column_3() -> void:
	await _expect_fifteenth_box(SMALL)


func AC29_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() -> void:
	await _expect_fifteen_then(SMALL, "g3a")


func AC29_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_fifteen_then(SMALL, "title")


func AC29_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() -> void:
	await _expect_fifteen_then(SMALL, "separation")


func AC29_at_1152_by_648_Leisure_shows_its_four_rows_with_no_scroll_bar_and_happiness_bonus_fully_inside_its_scroll_area() -> void:
	await _expect_leisure_rows_fit(SMALL)


func AC29_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(BIG):
		await _expect_values_clear_of_the_bar(BIG)


func AC29_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(BIG):
		await _expect_values_at_the_edge(BIG)


func AC29_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(BIG):
		await _expect_values_in_full(BIG)


func AC29_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(SMALL):
		await _expect_values_clear_of_the_bar(SMALL)


func AC29_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(SMALL):
		await _expect_values_at_the_edge(SMALL)


func AC29_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(SMALL):
		await _expect_values_in_full(SMALL)


# --- The checks --------------------------------------------------------------------------------------

## E2: fifteen boxes, the fourteen of today in their order then Leisure; Leisure in the third column of the fifth row,
## beside Transport and under Emergency, 8 units from the sandbox's right and bottom edges.
func _expect_fifteenth_box(window: Vector2i) -> void:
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
			"Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents"] as Array[String],
			"In a %d x %d window, the titles of the boxes in tree order" % [window.x, window.y])
	var area := sandbox.get_global_rect()
	var width := (area.size.x - 4 * GAP) / 3.0
	var height := (area.size.y - TOP_BAND - 6 * GAP) / 6.0
	var emergency := boxes[11].get_global_rect()
	var transport := boxes[13].get_global_rect()
	var leisure := boxes[14].get_global_rect()
	var what := "In a %d x %d window, the Leisure box" % [window.x, window.y]
	_expect_near(leisure.position.x - area.position.x, GAP + 2 * (width + GAP), "%s, left edge (column 3)" % what)
	_expect_near(leisure.position.x, emergency.position.x, "%s, left edge (under the Emergency box)" % what)
	_expect_near(leisure.position.x - transport.end.x, GAP, "%s, gap to the Transport box on its left" % what)
	_expect_near(leisure.position.y, transport.position.y, "%s, top edge (the same row as the Transport box, row 5)" % what)
	_expect_near(leisure.position.y - emergency.end.y, GAP, "%s, gap to the Emergency box above it" % what)
	_expect_near(leisure.position.y - area.position.y, TOP_BAND + 4 * (height + GAP), "%s, top edge (row 5)" % what)
	_expect_near(area.end.x - leisure.end.x, GAP, "%s, right edge (8 units left of the sandbox's right edge)" % what)
	# Restated by spec 047 (D2): a sixth row follows, so the box ends 8 units above its top.
	_expect_near(area.position.y + TOP_BAND + 5 * (height + GAP) - leisure.end.y, GAP, "%s, bottom edge (8 units above the sixth row)" % what)
	_expect_near(leisure.size.x, width, "%s, width" % what)
	_expect_near(leisure.size.y, height, "%s, height" % what)


## Spec 039's checks of G3a, G3b and G3d, run on the fifteen boxes (they fail, and say so, when there are not fifteen).
func _expect_fifteen_then(window: Vector2i, which: String) -> void:
	expect_eq(MODULES.size(), 18, "Setup: the modules the boxes follow (spec011's MODULES)")
	await _expect_thirteen_then(window, which)


## E2: "Leisure's four rows fit, so its box shows no scroll bar": no vertical scroll bar visible, its rows in order, and the
## last row with its value fully inside the scroll area without scrolling; the title at the top of the box.
func _expect_leisure_rows_fit(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "Leisure")
	if box == null:
		return
	var what := "In a %d x %d window, the Leisure box" % [window.x, window.y]
	var scroll := _scroll_of(box, what)
	if scroll == null or _rows_container_of(box, what) == null:
		return
	expect(not scroll.get_v_scroll_bar().visible, "%s shows a vertical scroll bar; its four rows fit (E2)." % what)
	expect_eq(scroll.scroll_vertical, 0, "%s: the scroll position of its scroll area" % what)
	var area := scroll.get_global_rect()
	for variable in ["building_count", "covered_houses", "coverage", LEISURE_LAST_ROW]:
		var label := _name_label(box, variable, what)
		if label == null:
			continue
		expect(_encloses(area, label.get_global_rect()), "%s: the row %s (%s) is not fully inside the scroll area (%s)." % [what, variable, label.get_global_rect(), area])
		var row := label.get_parent() as Control
		if row != null:
			expect(_encloses(area, row.get_global_rect()), "%s: the row %s with its value (%s) is not fully inside the scroll area (%s)." % [what, variable, row.get_global_rect(), area])
	var title := _labels_in(box)[0]
	expect_eq(title.text, "Leisure", "%s: its first visible label (the title)" % what)
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s: the title is not inside the box." % what)


## AC-29's last bullet is about all fifteen boxes: true when the starting sandbox has them, the Leisure box among them with
## a value label for each of its four variables; false, with the problem reported, otherwise.
func _fifteen_starting_boxes_with_leisure(window: Vector2i) -> bool:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return false
	var count := _boxes(sandbox).size()
	expect_eq(count, 18, "In a %d x %d window, the boxes of the starting sandbox" % [window.x, window.y])
	var box := _box(sandbox, "Leisure")
	if box == null:
		return false
	var values := _value_labels(box)
	expect_eq(values.size(), 4, "In a %d x %d window, value labels in the Leisure box (one per variable)" % [window.x, window.y])
	for child in root.get_children():
		child.queue_free()
	await process_frame
	return count == 18 and values.size() == 4
