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
##
## Restated by spec 051 (C2, AC-13, D-179): nineteen boxes in four columns and five rows, filled left to right in the order
## of CityModules.All; ForeignEvents is the nineteenth, third in the fifth row, whose fourth place stays empty. Each box's
## place is now checked against its cell of that grid (_expect_box_in_place); the checks named after eighteen boxes, six
## rows or the old places are renamed.

const LEISURE_BOX_CHECKS: Array[String] = [
	"AC29_at_1920_by_1080_twenty_boxes_in_tree_order_the_fourteen_of_today_then_Leisure_at_row_4_column_3",
	"AC29_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_the_G3a_area_in_five_rows_and_stay_inside_the_window",
	"AC29_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC29_at_1920_by_1080_the_rows_of_every_box_are_2_units_apart",
	"AC29_at_1920_by_1080_Leisure_shows_its_four_rows_with_no_scroll_bar_and_happiness_bonus_fully_inside_its_scroll_area",
	"AC29_at_1152_by_648_twenty_boxes_in_tree_order_the_fourteen_of_today_then_Leisure_at_row_4_column_3",
	"AC29_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_the_G3a_area_in_five_rows_and_stay_inside_the_window",
	"AC29_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC29_at_1152_by_648_the_rows_of_every_box_are_2_units_apart",
	"AC29_at_1152_by_648_Leisure_shows_its_four_rows_with_no_scroll_bar_and_happiness_bonus_fully_inside_its_scroll_area",
	"AC29_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_twenty_boxes_ends_4_units_left_of_it_Leisure_included",
	"AC29_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_twenty_boxes_ends_within_1_unit_of_the_edge_Leisure_included",
	"AC29_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_twenty_boxes_Leisure_included",
	"AC29_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_twenty_boxes_ends_4_units_left_of_it_Leisure_included",
	"AC29_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_twenty_boxes_ends_within_1_unit_of_the_edge_Leisure_included",
	"AC29_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_twenty_boxes_Leisure_included",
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


func AC29_at_1920_by_1080_twenty_boxes_in_tree_order_the_fourteen_of_today_then_Leisure_at_row_4_column_3() -> void:
	await _expect_fifteenth_box(BIG)


func AC29_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_the_G3a_area_in_five_rows_and_stay_inside_the_window() -> void:
	await _expect_fifteen_then(BIG, "g3a")


func AC29_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_fifteen_then(BIG, "title")


func AC29_at_1920_by_1080_the_rows_of_every_box_are_2_units_apart() -> void:
	await _expect_fifteen_then(BIG, "separation")


func AC29_at_1920_by_1080_Leisure_shows_its_four_rows_with_no_scroll_bar_and_happiness_bonus_fully_inside_its_scroll_area() -> void:
	await _expect_leisure_rows_fit(BIG)


func AC29_at_1152_by_648_twenty_boxes_in_tree_order_the_fourteen_of_today_then_Leisure_at_row_4_column_3() -> void:
	await _expect_fifteenth_box(SMALL)


func AC29_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_the_G3a_area_in_five_rows_and_stay_inside_the_window() -> void:
	await _expect_fifteen_then(SMALL, "g3a")


func AC29_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_fifteen_then(SMALL, "title")


func AC29_at_1152_by_648_the_rows_of_every_box_are_2_units_apart() -> void:
	await _expect_fifteen_then(SMALL, "separation")


func AC29_at_1152_by_648_Leisure_shows_its_four_rows_with_no_scroll_bar_and_happiness_bonus_fully_inside_its_scroll_area() -> void:
	await _expect_leisure_rows_fit(SMALL)


func AC29_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_twenty_boxes_ends_4_units_left_of_it_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(BIG):
		await _expect_values_clear_of_the_bar(BIG)


func AC29_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_twenty_boxes_ends_within_1_unit_of_the_edge_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(BIG):
		await _expect_values_at_the_edge(BIG)


func AC29_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_twenty_boxes_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(BIG):
		await _expect_values_in_full(BIG)


func AC29_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_twenty_boxes_ends_4_units_left_of_it_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(SMALL):
		await _expect_values_clear_of_the_bar(SMALL)


func AC29_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_twenty_boxes_ends_within_1_unit_of_the_edge_Leisure_included() -> void:
	if await _fifteen_starting_boxes_with_leisure(SMALL):
		await _expect_values_at_the_edge(SMALL)


func AC29_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_twenty_boxes_Leisure_included() -> void:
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
	expect_eq(boxes.size(), MODULES.size(), "In a %d x %d window, the boxes under %%ModuleBoxes" % [window.x, window.y])
	if boxes.size() != MODULES.size():
		return
	var titles: Array[String] = []
	for box in boxes:
		titles.append(_title_of(box))
	expect_eq(titles, MODULES, "In a %d x %d window, the titles of the boxes in tree order" % [window.x, window.y])
	# Restated by spec 051 (D-179): the fifteenth box is third in the fourth row, beside Transport, under Security, above ForeignEvents.
	_expect_box_in_place(sandbox, boxes, 14, window)


## Spec 039's checks of G3a, G3b and G3d, run on the fifteen boxes (they fail, and say so, when there are not fifteen).
func _expect_fifteen_then(window: Vector2i, which: String) -> void:
	expect_eq(MODULES.size(), 20, "Setup: the modules the boxes follow (spec011's MODULES; restated by spec 052: twenty)")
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
	expect_eq(count, MODULES.size(), "In a %d x %d window, the boxes of the starting sandbox" % [window.x, window.y])
	var box := _box(sandbox, "Leisure")
	if box == null:
		return false
	var values := _value_labels(box)
	# Changed by spec 055 (AC-5): needed is Leisure's fifth variable.
	expect_eq(values.size(), 5, "In a %d x %d window, value labels in the Leisure box (one per variable)" % [window.x, window.y])
	for child in root.get_children():
		child.queue_free()
	await process_frame
	return count == MODULES.size() and values.size() == 5
