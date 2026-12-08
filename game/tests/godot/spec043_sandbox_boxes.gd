extends "res://tests/godot/spec041_sandbox_boxes.gd"
## Spec 043 AC-26, the sandbox part (rule E3, D-167) - the sandbox shows thirteen module boxes in three columns and five
## rows: the twelve of today, then Education, alone at the left of the fifth row. The boxes keep D-167's rules: all the same
## fixed size, filling the area of spec 039 G3a (now five equal rows) inside the window; in each box the title is the first
## visible label, at the top, and the rows sit in exactly one ScrollContainer that does not scroll sideways, 4 units apart;
## with Education's scroll area scrolled to its end, its last row (operational_cost) lies fully inside the scroll area while
## the title stays at the top. Spec 041's AC-33 holds for all thirteen boxes: where a vertical scroll bar is visible, every
## value ends at least 4 units left of it, at the top and scrolled to its end; where none is, every value ends within 1 unit
## of the scroll area's right edge; every value of the starting city shows in full. At 1152 x 648 and at 1920 x 1080.
##
## Built on spec 039's, 040's and 041's box checks (_boxes_sandbox, _the_boxes, _expect_g3a, _expect_title_and_scroll_area,
## _expect_row_separation, _scroll_of, _rows_container_of, _name_label, _encloses, _scroll_to_end, _box, _title_of,
## _labels_in, and spec 041's AC-33 helpers _expect_values_clear_of_the_bar, _expect_values_at_the_edge and
## _expect_values_in_full), read exactly as there. The variables each box lists are spec011's VARIABLES (restated with the ten
## of Education).
##
## Restated by spec 045 (E2, AC-29, D-167): fourteen boxes; Transport, the fourteenth, stands beside Education in the middle
## of the fifth row, so Education is no longer alone there: the third cell of the fifth row is empty. The checks named after
## thirteen boxes are renamed after fourteen, and AC-33 holds for all fourteen.
## Restated by spec 046 (E2, AC-29, D-167): fifteen boxes; Leisure is the fifteenth, at the right of the fifth row, so the
## five rows are full. The checks named after fourteen boxes are renamed after fifteen.
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec043_sandbox_boxes.gd
## Restated by spec 047 (D2, AC-14, D-167): sixteen boxes in six rows; Environment is the sixteenth, alone at the left of
## the sixth row, and every row is a sixth of the height. The checks named after fifteen boxes are renamed after sixteen.
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, still in six rows; Tourism is the seventeenth, beside
## Environment in the middle of the sixth row. The checks named after sixteen boxes are renamed after seventeen.

## The last variable of Education (spec 043 AC-1), its 10th row.
const EDUCATION_LAST_ROW := "operational_cost"

const EDUCATION_BOX_CHECKS: Array[String] = [
	"AC26_at_1920_by_1080_eighteen_boxes_in_tree_order_Education_thirteenth_at_row_5_column_1",
	"AC26_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window",
	"AC26_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC26_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart",
	"AC26_at_1920_by_1080_scrolled_to_its_end_Education_shows_operational_cost_fully_inside_its_scroll_area_and_the_title_at_the_top",
	"AC26_at_1152_by_648_eighteen_boxes_in_tree_order_Education_thirteenth_at_row_5_column_1",
	"AC26_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window",
	"AC26_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC26_at_1152_by_648_the_rows_of_every_box_are_4_units_apart",
	"AC26_at_1152_by_648_scrolled_to_its_end_Education_shows_operational_cost_fully_inside_its_scroll_area_and_the_title_at_the_top",
	"AC26_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it",
	"AC26_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge",
	"AC26_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes",
	"AC26_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it",
	"AC26_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge",
	"AC26_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in EDUCATION_BOX_CHECKS:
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


func AC26_at_1920_by_1080_eighteen_boxes_in_tree_order_Education_thirteenth_at_row_5_column_1() -> void:
	await _expect_thirteenth_box(BIG)


func AC26_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() -> void:
	await _expect_thirteen_then(BIG, "g3a")


func AC26_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_thirteen_then(BIG, "title")


func AC26_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() -> void:
	await _expect_thirteen_then(BIG, "separation")


func AC26_at_1920_by_1080_scrolled_to_its_end_Education_shows_operational_cost_fully_inside_its_scroll_area_and_the_title_at_the_top() -> void:
	await _expect_education_scrolled_to_its_end(BIG)


func AC26_at_1152_by_648_eighteen_boxes_in_tree_order_Education_thirteenth_at_row_5_column_1() -> void:
	await _expect_thirteenth_box(SMALL)


func AC26_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() -> void:
	await _expect_thirteen_then(SMALL, "g3a")


func AC26_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_thirteen_then(SMALL, "title")


func AC26_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() -> void:
	await _expect_thirteen_then(SMALL, "separation")


func AC26_at_1152_by_648_scrolled_to_its_end_Education_shows_operational_cost_fully_inside_its_scroll_area_and_the_title_at_the_top() -> void:
	await _expect_education_scrolled_to_its_end(SMALL)


func AC26_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it() -> void:
	if await _thirteen_starting_boxes(BIG):
		await _expect_values_clear_of_the_bar(BIG)


func AC26_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge() -> void:
	if await _thirteen_starting_boxes(BIG):
		await _expect_values_at_the_edge(BIG)


func AC26_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes() -> void:
	if await _thirteen_starting_boxes(BIG):
		await _expect_values_in_full(BIG)


func AC26_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it() -> void:
	if await _thirteen_starting_boxes(SMALL):
		await _expect_values_clear_of_the_bar(SMALL)


func AC26_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge() -> void:
	if await _thirteen_starting_boxes(SMALL):
		await _expect_values_at_the_edge(SMALL)


func AC26_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes() -> void:
	if await _thirteen_starting_boxes(SMALL):
		await _expect_values_in_full(SMALL)


# --- The checks --------------------------------------------------------------------------------------

## E3: thirteen boxes, the twelve of today in their order then Education; Education in the first column of the fifth row,
## under Offices, 8 units from the sandbox's left and bottom edges; the second and third cells of the fifth row are empty.
func _expect_thirteenth_box(window: Vector2i) -> void:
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
	var offices := boxes[9].get_global_rect()
	var education := boxes[12].get_global_rect()
	var what := "In a %d x %d window, the Education box" % [window.x, window.y]
	_expect_near(education.position.x - area.position.x, GAP, "%s, left edge (8 units from the sandbox's left edge, column 1)" % what)
	_expect_near(education.position.x, offices.position.x, "%s, left edge (under the Offices box)" % what)
	_expect_near(education.position.y - offices.end.y, GAP, "%s, gap to the Offices box above it" % what)
	_expect_near(education.position.y - area.position.y, TOP_BAND + 4 * (height + GAP), "%s, top edge (row 5)" % what)
	# Restated by spec 047 (D2): a sixth row follows, so the box ends 8 units above its top.
	_expect_near(area.position.y + TOP_BAND + 5 * (height + GAP) - education.end.y, GAP, "%s, bottom edge (8 units above the sixth row)" % what)
	_expect_near(education.size.x, width, "%s, width" % what)
	_expect_near(education.size.y, height, "%s, height" % what)
	# Restated by spec 045: Transport takes the second cell of the fifth row. Restated by spec 046 (E2): Leisure takes the
	# third, so no cell of the fifth row is empty: only Transport and Leisure lie in the second and third cells.
	for column in [1, 2]:
		var cell := Rect2(area.position + Vector2(GAP + column * (width + GAP), TOP_BAND + 4 * (height + GAP)), Vector2(width, height))
		var owner_index := 13 if column == 1 else 14
		for index in boxes.size():
			if index == owner_index:
				continue
			var rect := boxes[index].get_global_rect()
			expect(not rect.grow(-1.0).intersects(cell),
					"In a %d x %d window, box %d (%s, %s) lies in cell %d of the fifth row (%s), which is %s's (specs 045 and 046)." % [window.x, window.y, index + 1, titles[index], rect, column + 1, cell, titles[owner_index]])


## Spec 039's checks of G3a, G3b and G3d, run on the thirteen boxes (they fail, and say so, when there are not thirteen).
func _expect_thirteen_then(window: Vector2i, which: String) -> void:
	expect_eq(MODULES.size(), 18, "Setup: the modules the boxes follow (spec011's MODULES)")
	if which == "g3a":
		await _expect_g3a(window)
	elif which == "title":
		await _expect_title_and_scroll_area(window)
	else:
		await _expect_row_separation(window)


## E3: with Education's scroll area scrolled to its end, operational_cost (its 10th row) with its value lies fully inside
## the scroll area, and the title stays at the top of the box.
func _expect_education_scrolled_to_its_end(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "Education")
	if box == null:
		return
	var what := "In a %d x %d window, the Education box" % [window.x, window.y]
	var scroll := _scroll_of(box, what)
	if scroll == null or _rows_container_of(box, what) == null:
		return
	var title := _labels_in(box)[0]
	var title_before := title.get_global_rect()
	await _scroll_to_end(scroll)
	var last := _name_label(box, EDUCATION_LAST_ROW, what)
	if last == null:
		return
	var area := scroll.get_global_rect()
	expect(_encloses(area, last.get_global_rect()), "%s scrolled to its end: the row %s (%s) is not fully inside the scroll area (%s)." % [what, EDUCATION_LAST_ROW, last.get_global_rect(), area])
	var row := last.get_parent() as Control
	if row != null:
		expect(_encloses(area, row.get_global_rect()), "%s scrolled to its end: the row %s with its value (%s) is not fully inside the scroll area (%s)." % [what, EDUCATION_LAST_ROW, row.get_global_rect(), area])
	_expect_near(title.get_global_rect().position.y, title_before.position.y, "%s scrolled to its end: the title's top (it stays at the top)" % what)
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s scrolled to its end: the title is no longer inside the box." % what)


## AC-26's last bullet is about all thirteen boxes: true when the starting sandbox has them, the Education box among them
## with a value label for each of its ten variables; false, with the problem reported, otherwise.
func _thirteen_starting_boxes(window: Vector2i) -> bool:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return false
	var box := _box(sandbox, "Education")
	if box == null:
		return false
	var values := _value_labels(box)
	expect_eq(values.size(), 10, "In a %d x %d window, value labels in the Education box (one per variable)" % [window.x, window.y])
	for child in root.get_children():
		child.queue_free()
	await process_frame
	return values.size() == 10
