extends "res://tests/godot/spec043_sandbox_boxes.gd"
## Spec 045 AC-29, the sandbox part (rule E2, D-167) - the sandbox shows fourteen module boxes in three columns and five
## rows: the thirteen of specs 033 to 044 in tree order, then Transport, in the middle of the fifth row (row 5, column 2).
## The boxes keep D-167's rules: all the same fixed size (within 1 unit), filling the area of spec 039 G3a inside the
## window; in each box the title is the first visible label, at the top, and the rows sit in exactly one ScrollContainer
## whose horizontal scrolling is disabled, 4 units apart; with Transport's scroll area scrolled to its end, its last row
## (happiness_bonus) lies fully inside the scroll area while the title is still at the top of the box. Spec 041's AC-33
## holds for all fourteen boxes: where a vertical scroll bar is visible, every value ends at least 4 units left of it, at
## the top and scrolled to its end; where none is, every value ends within 1 unit of the scroll area's right edge; every
## value of the starting city shows in full. At 1152 x 648 and at 1920 x 1080.
## Restated by spec 046 (E2, AC-29, D-167): fifteen boxes; Leisure is the fifteenth, at the right of the fifth row, so the
## five rows are full. The checks named after fourteen boxes are renamed after fifteen.
##
## Built on spec 039's, 040's, 041's and 043's box checks (_boxes_sandbox, _the_boxes, _expect_g3a,
## _expect_title_and_scroll_area, _expect_row_separation, _scroll_of, _rows_container_of, _name_label, _encloses,
## _scroll_to_end, _box, _title_of, _labels_in, _starting_sandbox, _value_labels, and spec 041's AC-33 helpers
## _expect_values_clear_of_the_bar, _expect_values_at_the_edge and _expect_values_in_full), read exactly as there. The
## variables each box lists are spec011's VARIABLES (restated with the nine of Transport).
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec045_sandbox_boxes.gd
## Restated by spec 047 (D2, AC-14, D-167): sixteen boxes in six rows; Environment is the sixteenth, alone at the left of
## the sixth row, and every row is a sixth of the height. The checks named after fifteen boxes are renamed after sixteen.
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, still in six rows; Tourism is the seventeenth, beside
## Environment in the middle of the sixth row. The checks named after sixteen boxes are renamed after seventeen.

## The last variable of Transport (spec 045 AC-1), its 9th row.
const TRANSPORT_LAST_ROW := "happiness_bonus"

const TRANSPORT_BOX_CHECKS: Array[String] = [
	"AC29_at_1920_by_1080_eighteen_boxes_in_tree_order_the_thirteen_of_today_then_Transport_at_row_5_column_2",
	"AC29_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window",
	"AC29_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC29_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart",
	"AC29_at_1920_by_1080_scrolled_to_its_end_Transport_shows_happiness_bonus_fully_inside_its_scroll_area_and_the_title_at_the_top",
	"AC29_at_1152_by_648_eighteen_boxes_in_tree_order_the_thirteen_of_today_then_Transport_at_row_5_column_2",
	"AC29_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window",
	"AC29_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC29_at_1152_by_648_the_rows_of_every_box_are_4_units_apart",
	"AC29_at_1152_by_648_scrolled_to_its_end_Transport_shows_happiness_bonus_fully_inside_its_scroll_area_and_the_title_at_the_top",
	"AC29_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it",
	"AC29_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge",
	"AC29_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes",
	"AC29_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it",
	"AC29_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge",
	"AC29_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in TRANSPORT_BOX_CHECKS:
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


func AC29_at_1920_by_1080_eighteen_boxes_in_tree_order_the_thirteen_of_today_then_Transport_at_row_5_column_2() -> void:
	await _expect_fourteenth_box(BIG)


func AC29_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() -> void:
	await _expect_thirteen_then(BIG, "g3a")


func AC29_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_thirteen_then(BIG, "title")


func AC29_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() -> void:
	await _expect_thirteen_then(BIG, "separation")


func AC29_at_1920_by_1080_scrolled_to_its_end_Transport_shows_happiness_bonus_fully_inside_its_scroll_area_and_the_title_at_the_top() -> void:
	await _expect_transport_scrolled_to_its_end(BIG)


func AC29_at_1152_by_648_eighteen_boxes_in_tree_order_the_thirteen_of_today_then_Transport_at_row_5_column_2() -> void:
	await _expect_fourteenth_box(SMALL)


func AC29_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() -> void:
	await _expect_thirteen_then(SMALL, "g3a")


func AC29_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_thirteen_then(SMALL, "title")


func AC29_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() -> void:
	await _expect_thirteen_then(SMALL, "separation")


func AC29_at_1152_by_648_scrolled_to_its_end_Transport_shows_happiness_bonus_fully_inside_its_scroll_area_and_the_title_at_the_top() -> void:
	await _expect_transport_scrolled_to_its_end(SMALL)


func AC29_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it() -> void:
	if await _fifteen_starting_boxes(BIG):
		await _expect_values_clear_of_the_bar(BIG)


func AC29_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge() -> void:
	if await _fifteen_starting_boxes(BIG):
		await _expect_values_at_the_edge(BIG)


func AC29_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes() -> void:
	if await _fifteen_starting_boxes(BIG):
		await _expect_values_in_full(BIG)


func AC29_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it() -> void:
	if await _fifteen_starting_boxes(SMALL):
		await _expect_values_clear_of_the_bar(SMALL)


func AC29_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge() -> void:
	if await _fifteen_starting_boxes(SMALL):
		await _expect_values_at_the_edge(SMALL)


func AC29_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes() -> void:
	if await _fifteen_starting_boxes(SMALL):
		await _expect_values_in_full(SMALL)


# --- The checks --------------------------------------------------------------------------------------

## E2: fourteen boxes, the thirteen of today in their order then Transport; Transport in the second column of the fifth
## row, beside Education and under Security, 8 units above the sandbox's bottom edge; the third cell of the fifth row is
## empty. Restated by spec 046 (E2): fifteen boxes, Leisure in that third cell.
func _expect_fourteenth_box(window: Vector2i) -> void:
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
	var security := boxes[10].get_global_rect()
	var education := boxes[12].get_global_rect()
	var transport := boxes[13].get_global_rect()
	var what := "In a %d x %d window, the Transport box" % [window.x, window.y]
	_expect_near(transport.position.x - area.position.x, GAP + width + GAP, "%s, left edge (column 2)" % what)
	_expect_near(transport.position.x, security.position.x, "%s, left edge (under the Security box)" % what)
	_expect_near(transport.position.x - education.end.x, GAP, "%s, gap to the Education box on its left" % what)
	_expect_near(transport.position.y, education.position.y, "%s, top edge (the same row as the Education box, row 5)" % what)
	_expect_near(transport.position.y - security.end.y, GAP, "%s, gap to the Security box above it" % what)
	_expect_near(transport.position.y - area.position.y, TOP_BAND + 4 * (height + GAP), "%s, top edge (row 5)" % what)
	# Restated by spec 047 (D2): a sixth row follows, so the box ends 8 units above its top.
	_expect_near(area.position.y + TOP_BAND + 5 * (height + GAP) - transport.end.y, GAP, "%s, bottom edge (8 units above the sixth row)" % what)
	_expect_near(transport.size.x, width, "%s, width" % what)
	_expect_near(transport.size.y, height, "%s, height" % what)
	# Restated by spec 046 (E2): the third cell of the fifth row is Leisure's, no other box's.
	var cell := Rect2(area.position + Vector2(GAP + 2 * (width + GAP), TOP_BAND + 4 * (height + GAP)), Vector2(width, height))
	for index in boxes.size():
		if index == 14:
			continue
		var rect := boxes[index].get_global_rect()
		expect(not rect.grow(-1.0).intersects(cell),
				"In a %d x %d window, box %d (%s, %s) lies in the third cell of the fifth row (%s), which is Leisure's (spec 046)." % [window.x, window.y, index + 1, titles[index], rect, cell])


## E2: with Transport's scroll area scrolled to its end, happiness_bonus (its 9th row) with its value lies fully inside
## the scroll area, and the title stays at the top of the box.
func _expect_transport_scrolled_to_its_end(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "Transport")
	if box == null:
		return
	var what := "In a %d x %d window, the Transport box" % [window.x, window.y]
	var scroll := _scroll_of(box, what)
	if scroll == null or _rows_container_of(box, what) == null:
		return
	var title := _labels_in(box)[0]
	var title_before := title.get_global_rect()
	await _scroll_to_end(scroll)
	var last := _name_label(box, TRANSPORT_LAST_ROW, what)
	if last == null:
		return
	var area := scroll.get_global_rect()
	expect(_encloses(area, last.get_global_rect()), "%s scrolled to its end: the row %s (%s) is not fully inside the scroll area (%s)." % [what, TRANSPORT_LAST_ROW, last.get_global_rect(), area])
	var row := last.get_parent() as Control
	if row != null:
		expect(_encloses(area, row.get_global_rect()), "%s scrolled to its end: the row %s with its value (%s) is not fully inside the scroll area (%s)." % [what, TRANSPORT_LAST_ROW, row.get_global_rect(), area])
	_expect_near(title.get_global_rect().position.y, title_before.position.y, "%s scrolled to its end: the title's top (it stays at the top)" % what)
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s scrolled to its end: the title is no longer inside the box." % what)


## AC-29's last bullet is about all fourteen boxes: true when the starting sandbox has them, the Transport box among them
## with a value label for each of its nine variables; false, with the problem reported, otherwise.
func _fifteen_starting_boxes(window: Vector2i) -> bool:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return false
	var box := _box(sandbox, "Transport")
	if box == null:
		return false
	var values := _value_labels(box)
	expect_eq(values.size(), 9, "In a %d x %d window, value labels in the Transport box (one per variable)" % [window.x, window.y])
	for child in root.get_children():
		child.queue_free()
	await process_frame
	return values.size() == 9
