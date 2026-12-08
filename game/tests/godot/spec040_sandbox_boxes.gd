extends "res://tests/godot/spec039_sandbox_boxes.gd"
## Spec 040 AC-28 (rule G4, D-167) - the sandbox shows eleven module boxes in three columns and four rows: the ten of today,
## then Security, on the fourth row in the middle; the third cell of that row stays empty. All the boxes have the same fixed
## size and fill the area of spec 039 G3a inside the window; in each box the title is the first visible label, at the top,
## and the rows sit in exactly one ScrollContainer that does not scroll sideways; Security's 14 rows are taller than its
## scroll area, so its vertical scroll bar shows, and scrolled to its end the last row (prison_cost) lies fully inside the
## scroll area while the title stays at the top. At 1152 x 648 and at 1920 x 1080.
##
## Built on spec 039's box checks (spec039_sandbox_boxes.gd, restated by this spec for eleven boxes): _boxes_sandbox,
## _the_boxes, _expect_g3a, _expect_title_and_scroll_area, _scroll_of, _rows_container_of, _name_label, _encloses and
## _scroll_to_end are read exactly as there. The variables each box lists are spec011's VARIABLES (with the fourteen of
## Security).
##
## Restated by spec 041 (G4, AC-26): twelve boxes, Emergency twelfth in the third cell of the fourth row, which is no
## longer empty (spec041_sandbox_boxes.gd checks Emergency's place); Security keeps its place, in the middle of that row.
## Restated by spec 043 (E3, AC-26): fourteen boxes in five rows; the fourth row no longer ends 8 units above the bottom
## edge, the fifth does (spec043_sandbox_boxes.gd checks Education's place).
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec040_sandbox_boxes.gd
## Restated by spec 045 (E2, AC-29, D-167): fourteen boxes; Transport is the fourteenth, in the middle of the fifth row.
## Restated by spec 046 (E2, AC-29, D-167): fifteen boxes; Leisure is the fifteenth, at the right of the fifth row, so the
## five rows are full. The checks named after fourteen boxes are renamed after fifteen.
## Restated by spec 047 (D2, AC-14, D-167): sixteen boxes in six rows; Environment is the sixteenth, alone at the left of
## the sixth row, and every row is a sixth of the height. The checks named after fifteen boxes are renamed after sixteen.
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, still in six rows; Tourism is the seventeenth, beside
## Environment in the middle of the sixth row. The checks named after sixteen boxes are renamed after seventeen.

## The last variable of Security (spec 040 A2), its 14th row.
const SECURITY_LAST_ROW := "prison_cost"

const SECURITY_BOX_CHECKS: Array[String] = [
	"AC28_at_1920_by_1080_eighteen_boxes_in_tree_order_Security_eleventh_at_row_4_column_2",
	"AC28_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window",
	"AC28_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC28_at_1920_by_1080_Security_shows_a_scroll_bar_and_scrolled_to_its_end_prison_cost_is_fully_inside_its_scroll_area",
	"AC28_at_1152_by_648_eighteen_boxes_in_tree_order_Security_eleventh_at_row_4_column_2",
	"AC28_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window",
	"AC28_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC28_at_1152_by_648_Security_shows_a_scroll_bar_and_scrolled_to_its_end_prison_cost_is_fully_inside_its_scroll_area",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in SECURITY_BOX_CHECKS:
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


func AC28_at_1920_by_1080_eighteen_boxes_in_tree_order_Security_eleventh_at_row_4_column_2() -> void:
	await _expect_eleventh_box(BIG)


func AC28_at_1920_by_1080_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() -> void:
	await _expect_eleven_then(BIG, "g3a")


func AC28_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_eleven_then(BIG, "title")


func AC28_at_1920_by_1080_Security_shows_a_scroll_bar_and_scrolled_to_its_end_prison_cost_is_fully_inside_its_scroll_area() -> void:
	await _expect_security_scrolls(BIG)


func AC28_at_1152_by_648_eighteen_boxes_in_tree_order_Security_eleventh_at_row_4_column_2() -> void:
	await _expect_eleventh_box(SMALL)


func AC28_at_1152_by_648_all_eighteen_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() -> void:
	await _expect_eleven_then(SMALL, "g3a")


func AC28_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_eleven_then(SMALL, "title")


func AC28_at_1152_by_648_Security_shows_a_scroll_bar_and_scrolled_to_its_end_prison_cost_is_fully_inside_its_scroll_area() -> void:
	await _expect_security_scrolls(SMALL)


# --- The checks --------------------------------------------------------------------------------------

## G4: Security is the eleventh box, after the ten of today in their order; in the second column of the fourth row, beside
## Offices and under Utilities. Restated by spec 041: twelve boxes, Emergency after Security, so the third cell of the fourth
## row is no longer empty. Restated by spec 043: fourteen boxes, Education alone on a fifth row below Offices.
func _expect_eleventh_box(window: Vector2i) -> void:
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
	var utilities := boxes[7].get_global_rect()
	var offices := boxes[9].get_global_rect()
	var security := boxes[10].get_global_rect()
	var what := "In a %d x %d window, the Security box" % [window.x, window.y]
	_expect_near(security.position.x - area.position.x, GAP + width + GAP, "%s, left edge (column 2)" % what)
	_expect_near(security.position.x, utilities.position.x, "%s, left edge (under the Utilities box, column 2)" % what)
	_expect_near(security.position.y - utilities.end.y, GAP, "%s, gap to the Utilities box above it" % what)
	_expect_near(security.position.x - offices.end.x, GAP, "%s, gap to the Offices box on its left" % what)
	_expect_near(security.position.y, offices.position.y, "%s, top edge (the same row as the Offices box, row 4)" % what)
	_expect_near(security.position.y - area.position.y, TOP_BAND + 3 * (height + GAP), "%s, top edge (row 4)" % what)
	# Restated by spec 043: a fifth row follows, so the Security box ends 8 units above its top.
	_expect_near(area.position.y + TOP_BAND + 4 * (height + GAP) - security.end.y, GAP, "%s, bottom edge (8 units above the fifth row)" % what)
	_expect_near(security.size.x, width, "%s, width" % what)
	_expect_near(security.size.y, height, "%s, height" % what)


## Spec 039's checks of G3a and G3b, run on the boxes (they fail, and say so, when there are not twelve). Restated by spec
## 041: twelve.
func _expect_eleven_then(window: Vector2i, which: String) -> void:
	expect_eq(MODULES.size(), 18, "Setup: the modules the boxes follow (spec011's MODULES)")
	if which == "g3a":
		await _expect_g3a(window)
	else:
		await _expect_title_and_scroll_area(window)


## G4: Security (14 rows) scrolls; at its end the last row is fully inside the scroll area and the title still at the top.
func _expect_security_scrolls(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "Security")
	if box == null:
		return
	var what := "In a %d x %d window, the Security box" % [window.x, window.y]
	var scroll := _scroll_of(box, what)
	var rows := _rows_container_of(box, what)
	if scroll == null or rows == null:
		return
	var title := _labels_in(box)[0]
	var title_before := title.get_global_rect()
	var rows_height := rows.get_combined_minimum_size().y
	expect(rows_height > scroll.size.y + 0.5, "%s: its rows (%.1f units tall) are not taller than its scroll area (%.1f); with 14 rows they should be." % [what, rows_height, scroll.size.y])
	expect(scroll.get_v_scroll_bar().visible, "%s: its vertical scroll bar is not visible." % what)
	await _scroll_to_end(scroll)
	expect(scroll.scroll_vertical > 0, "%s: scroll_vertical is %d after scrolling to the end." % [what, scroll.scroll_vertical])
	var last := _name_label(box, SECURITY_LAST_ROW, what)
	if last == null:
		return
	var area := scroll.get_global_rect()
	expect(_encloses(area, last.get_global_rect()), "%s scrolled to its end: the row %s (%s) is not fully inside the scroll area (%s)." % [what, SECURITY_LAST_ROW, last.get_global_rect(), area])
	var row := last.get_parent() as Control
	if row != null:
		expect(_encloses(area, row.get_global_rect()), "%s scrolled to its end: the row %s with its value (%s) is not fully inside the scroll area (%s)." % [what, SECURITY_LAST_ROW, row.get_global_rect(), area])
	_expect_near(title.get_global_rect().position.y, title_before.position.y, "%s scrolled to its end: the title's top (it stays at the top)" % what)
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s scrolled to its end: the title is no longer inside the box." % what)
