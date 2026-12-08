extends "res://tests/godot/spec046_sandbox_boxes.gd"
## Spec 047 AC-14, the sandbox part (rule D2, D-167) - the sandbox shows sixteen module boxes in three columns and six
## rows: the fifteen of specs 033 to 046 in tree order, then Environment, alone at the left of the sixth row (row 6,
## column 1). The boxes keep D-167's rules: all the same fixed size (within 1 unit), filling the area of spec 039 G3a (now
## six equal rows) inside the window; in each box the title is the first visible label, at the top, and the rows sit in
## exactly one ScrollContainer whose horizontal scrolling is disabled, 4 units apart; Environment's ten rows may not fit,
## so its box may scroll, and scrolled to its end it shows build_cost (its 10th row) fully inside its scroll area, under
## its title. Spec 041's AC-33 holds for all sixteen boxes: where a vertical scroll bar is visible, every value ends at
## least 4 units left of it, at the top and scrolled to its end; where none is, every value ends within 1 unit of the scroll
## area's right edge; every value of the starting city shows in full. At 1152 x 648 and at 1920 x 1080.
##
## Built on the box checks of specs 039 to 046 (_boxes_sandbox, _the_boxes, _expect_g3a, _expect_title_and_scroll_area,
## _expect_row_separation, _scroll_of, _rows_container_of, _name_label, _encloses, _scroll_to_end, _box, _title_of,
## _labels_in, _starting_sandbox, _value_labels, and spec 041's AC-33 helpers), read exactly as there. The variables each
## box lists are spec011's VARIABLES (restated with the ten of Environment).
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec047_sandbox_boxes.gd
##
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, still in six rows; Tourism is the seventeenth, beside
## Environment in the middle of the sixth row, so Environment is no longer alone there: the third cell of the sixth row is
## empty and the second holds Tourism (spec048_sandbox_boxes.gd checks Tourism's place). The checks named after sixteen
## boxes are renamed after seventeen, and those naming Environment "alone" are renamed with Environment sixteenth.

## The last variable of Environment (spec 047 AC-1), its 10th row.
const ENVIRONMENT_LAST_ROW := "build_cost"

const ENVIRONMENT_BOX_CHECKS: Array[String] = [
	"AC14_at_1920_by_1080_eighteen_boxes_in_tree_order_Environment_sixteenth_at_row_6_column_1",
	"AC14_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window",
	"AC14_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC14_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart",
	"AC14_at_1920_by_1080_scrolled_to_its_end_Environment_shows_build_cost_fully_inside_its_scroll_area_under_its_title",
	"AC14_at_1152_by_648_eighteen_boxes_in_tree_order_Environment_sixteenth_at_row_6_column_1",
	"AC14_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window",
	"AC14_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC14_at_1152_by_648_the_rows_of_every_box_are_4_units_apart",
	"AC14_at_1152_by_648_scrolled_to_its_end_Environment_shows_build_cost_fully_inside_its_scroll_area_under_its_title",
	"AC14_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_Environment_included",
	"AC14_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_Environment_included",
	"AC14_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_Environment_included",
	"AC14_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_Environment_included",
	"AC14_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_Environment_included",
	"AC14_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_Environment_included",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in ENVIRONMENT_BOX_CHECKS:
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


func AC14_at_1920_by_1080_eighteen_boxes_in_tree_order_Environment_sixteenth_at_row_6_column_1() -> void:
	await _expect_sixteenth_box(BIG)


func AC14_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() -> void:
	await _expect_eighteen_then(BIG, "g3a")


func AC14_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_eighteen_then(BIG, "title")


func AC14_at_1920_by_1080_the_rows_of_every_box_are_4_units_apart() -> void:
	await _expect_eighteen_then(BIG, "separation")


func AC14_at_1920_by_1080_scrolled_to_its_end_Environment_shows_build_cost_fully_inside_its_scroll_area_under_its_title() -> void:
	await _expect_environment_scrolled_to_its_end(BIG)


func AC14_at_1152_by_648_eighteen_boxes_in_tree_order_Environment_sixteenth_at_row_6_column_1() -> void:
	await _expect_sixteenth_box(SMALL)


func AC14_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_in_six_rows_and_stay_inside_the_window() -> void:
	await _expect_eighteen_then(SMALL, "g3a")


func AC14_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_eighteen_then(SMALL, "title")


func AC14_at_1152_by_648_the_rows_of_every_box_are_4_units_apart() -> void:
	await _expect_eighteen_then(SMALL, "separation")


func AC14_at_1152_by_648_scrolled_to_its_end_Environment_shows_build_cost_fully_inside_its_scroll_area_under_its_title() -> void:
	await _expect_environment_scrolled_to_its_end(SMALL)


func AC14_AC33_at_1920_by_1080_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_Environment_included() -> void:
	if await _eighteen_starting_boxes_with_environment(BIG):
		await _expect_values_clear_of_the_bar(BIG)


func AC14_AC33_at_1920_by_1080_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_Environment_included() -> void:
	if await _eighteen_starting_boxes_with_environment(BIG):
		await _expect_values_at_the_edge(BIG)


func AC14_AC33_at_1920_by_1080_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_Environment_included() -> void:
	if await _eighteen_starting_boxes_with_environment(BIG):
		await _expect_values_in_full(BIG)


func AC14_AC33_at_1152_by_648_where_a_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_4_units_left_of_it_Environment_included() -> void:
	if await _eighteen_starting_boxes_with_environment(SMALL):
		await _expect_values_clear_of_the_bar(SMALL)


func AC14_AC33_at_1152_by_648_where_no_scroll_bar_shows_every_value_of_the_eighteen_boxes_ends_within_1_unit_of_the_edge_Environment_included() -> void:
	if await _eighteen_starting_boxes_with_environment(SMALL):
		await _expect_values_at_the_edge(SMALL)


func AC14_AC33_at_1152_by_648_every_value_of_the_starting_city_shows_in_full_in_the_eighteen_boxes_Environment_included() -> void:
	if await _eighteen_starting_boxes_with_environment(SMALL):
		await _expect_values_in_full(SMALL)


# --- The checks --------------------------------------------------------------------------------------

## D2: sixteen boxes, the fifteen of today in their order then Environment; Environment in the first column of the sixth
## row, under Education, 8 units from the sandbox's left and bottom edges; the second and third cells of the sixth row are
## empty. Restated by spec 048 (D2): seventeen boxes, Tourism after Environment; the second cell of the sixth row holds
## Tourism and only Tourism, the third stays empty.
func _expect_sixteenth_box(window: Vector2i) -> void:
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
	var education := boxes[12].get_global_rect()
	var environment := boxes[15].get_global_rect()
	var what := "In a %d x %d window, the Environment box" % [window.x, window.y]
	_expect_near(environment.position.x - area.position.x, GAP, "%s, left edge (8 units from the sandbox's left edge, column 1)" % what)
	_expect_near(environment.position.x, education.position.x, "%s, left edge (under the Education box)" % what)
	_expect_near(environment.position.y - education.end.y, GAP, "%s, gap to the Education box above it" % what)
	_expect_near(environment.position.y - area.position.y, TOP_BAND + 5 * (height + GAP), "%s, top edge (row 6)" % what, maxf(PX, 5))
	_expect_near(area.end.y - environment.end.y, GAP, "%s, bottom edge (8 units above the sandbox's bottom edge)" % what)
	_expect_near(environment.size.x, width, "%s, width" % what)
	_expect_near(environment.size.y, height, "%s, height" % what)
	# Restated by spec 048: no box but Tourism (the seventeenth) lies in the second cell of the sixth row, and none in the third.
	# Restated by spec 049 (D2): the third cell holds NaturalEvents (the eighteenth) and nothing else.
	for column in [1, 2]:
		var cell := Rect2(area.position + Vector2(GAP + column * (width + GAP), TOP_BAND + 5 * (height + GAP)), Vector2(width, height))
		for index in boxes.size():
			if (column == 1 and index == 16) or (column == 2 and index == 17):
				continue
			var rect := boxes[index].get_global_rect()
			expect(not rect.grow(-1.0).intersects(cell),
					"In a %d x %d window, box %d (%s, %s) lies in cell %d of the sixth row (%s), which holds %s." % [window.x, window.y, index + 1, titles[index], rect, column + 1, cell, "only Tourism" if column == 1 else "only NaturalEvents"])


## Spec 039's checks of G3a, G3b and G3d, run on the seventeen boxes (they fail, and say so, when there are not
## seventeen). Restated by spec 048: seventeen, renamed after them.
func _expect_eighteen_then(window: Vector2i, which: String) -> void:
	expect_eq(MODULES.size(), 18, "Setup: the modules the boxes follow (spec011's MODULES)")
	await _expect_thirteen_then(window, which)


## D2: "Environment's ten rows may not fit: its box then scrolls, and scrolled to its end shows build_cost": with its
## scroll area scrolled to its end (no change when the rows fit), build_cost with its value lies fully inside the scroll
## area, and the title stays at the top of the box, above the scroll area.
func _expect_environment_scrolled_to_its_end(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "Environment")
	if box == null:
		return
	var what := "In a %d x %d window, the Environment box" % [window.x, window.y]
	var scroll := _scroll_of(box, what)
	if scroll == null or _rows_container_of(box, what) == null:
		return
	var title := _labels_in(box)[0]
	expect_eq(title.text, "Environment", "%s: its first visible label (the title)" % what)
	var title_before := title.get_global_rect()
	await _scroll_to_end(scroll)
	var last := _name_label(box, ENVIRONMENT_LAST_ROW, what)
	if last == null:
		return
	var area := scroll.get_global_rect()
	expect(_encloses(area, last.get_global_rect()), "%s scrolled to its end: the row %s (%s) is not fully inside the scroll area (%s)." % [what, ENVIRONMENT_LAST_ROW, last.get_global_rect(), area])
	var row := last.get_parent() as Control
	if row != null:
		expect(_encloses(area, row.get_global_rect()), "%s scrolled to its end: the row %s with its value (%s) is not fully inside the scroll area (%s)." % [what, ENVIRONMENT_LAST_ROW, row.get_global_rect(), area])
	_expect_near(title.get_global_rect().position.y, title_before.position.y, "%s scrolled to its end: the title's top (it stays at the top)" % what)
	expect(title.get_global_rect().end.y <= area.position.y + 0.5, "%s scrolled to its end: the title (bottom at %.1f) is not above the scroll area (top at %.1f)." % [what, title.get_global_rect().end.y, area.position.y])
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s scrolled to its end: the title is no longer inside the box." % what)


## AC-14's last bullet is about all the boxes (restated by spec 048: seventeen): true when the starting sandbox has them, the Environment box among them
## with a value label for each of its ten variables; false, with the problem reported, otherwise.
func _eighteen_starting_boxes_with_environment(window: Vector2i) -> bool:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return false
	var count := _boxes(sandbox).size()
	expect_eq(count, 18, "In a %d x %d window, the boxes of the starting sandbox" % [window.x, window.y])
	var box := _box(sandbox, "Environment")
	if box == null:
		return false
	var values := _value_labels(box)
	expect_eq(values.size(), 10, "In a %d x %d window, value labels in the Environment box (one per variable)" % [window.x, window.y])
	for child in root.get_children():
		child.queue_free()
	await process_frame
	return count == 18 and values.size() == 10
