extends "res://tests/godot/spec037_sandbox_boxes.gd"
## Spec 039 AC-22 (rule G3, D-167) - the sandbox shows ten module boxes in three columns and four rows: the nine of
## today, then Offices, alone at the left of the fourth row. Every box has the same fixed size (G3a); its title and
## hairline stay at the top and its rows sit in one vertical scroll area (G3b) that scrolls when the rows are taller
## than it, and only then shows a scroll bar (G3c); rows are 4 units apart (G3d); a refresh keeps the scroll position
## (G3e). At 1152 x 648 and at 1920 x 1080.
## Restated by spec 040 (G4, AC-28): eleven boxes; Offices is still the tenth at the left of the fourth row, with Security
## beside it, so "alone" no longer holds; every rule of G3a to G3e applies to the eleven (spec040_sandbox_boxes.gd adds
## Security's place and its scrolling).
## Restated by spec 041 (G4, AC-26): twelve boxes, Emergency at the right of the fourth row (spec041_sandbox_boxes.gd).
## Restated by spec 043 (E3, AC-26, D-167): fourteen boxes in three columns and five rows, Education alone at the left of the
## fifth (spec043_sandbox_boxes.gd); Offices keeps its place, so its bottom edge is 8 units above Education's top, no longer
## above the sandbox's bottom edge; G3a's rows are each a fifth of the height.
##
## Built on spec 037's, 035's and 033's box checks: "laid out at W x H" is spec014_window_fit.gd's (the sandbox full rect
## in the root window sized W x H, real frames passing), geometry is read in game units (get_global_rect) at both sizes
## (spec 029: both hold 1920 x 1080 game units), every value of %City is 0 and the boxes are refreshed first
## (_boxes_sandbox). How the checks read the rule:
## - "the rows' container" is the container holding the row of each variable (a name label and a value label): the
##   parent of each row; it must be the same node for every row of a box, inside the box's one ScrollContainer;
## - "the rows are taller than the scroll area" compares that container's minimum height (what the rows need) with the
##   ScrollContainer's height;
## - "scrolled to its end" sets the ScrollContainer's scroll_vertical to its vertical bar's max_value and lets frames
##   pass; "fully inside the scroll area" is the row's labels' rects enclosed in the ScrollContainer's rect (0.5 unit
##   slack);
## - "the title is at the top" means the title is the first visible label of the box, inside the box, above the scroll
##   area and in no ScrollContainer, with the box's hairline (an HSeparator) also outside the scroll area.
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec039_sandbox_boxes.gd
## Restated by spec 045 (E2, AC-29, D-167): fourteen boxes; Transport is the fourteenth, in the middle of the fifth row.
## Restated by spec 046 (E2, AC-29, D-167): fifteen boxes; Leisure is the fifteenth, at the right of the fifth row, so the
## five rows are full. The checks named after fourteen boxes are renamed after fifteen.
## Restated by spec 047 (D2, AC-14, D-167): sixteen boxes in six rows; Environment is the sixteenth, alone at the left of
## the sixth row, and every row is a sixth of the height. The checks named after fifteen boxes are renamed after sixteen.
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, still in six rows; Tourism is the seventeenth, beside
## Environment in the middle of the sixth row. The checks named after sixteen boxes are renamed after seventeen.
##
## Restated by spec 051 (C2, AC-13, D-179): nineteen boxes in four columns and five rows, filled left to right in the order
## of CityModules.All; ForeignEvents is the nineteenth, third in the fifth row, whose fourth place stays empty. Each box's
## place is now checked against its cell of that grid (_expect_box_in_place); the checks named after eighteen boxes, six
## rows or the old places are renamed.

## G3d: the rows' separation (TightList, like the Modules panel).
## Restated by spec 052 (C2, D-181): the InternalEvents box's eight rows do not fit its scroll area 4 apart (8 rows of 18
## units and 7 gaps of 4 make 172 units in a scroll area of 163), so the rows of every sandbox box stand 2 apart (158
## units); the checks named after a separation of 4 are renamed after 2.
const ROW_SEPARATION := 2

## The last variable of Utilities (spec 035 A2), the 14th row.
## Changed by spec 036 (A1, D2): storage_cost, the 19th row; the two checks named after export_revenue are renamed after it.
const UTILITIES_LAST_ROW := "storage_cost"

const OFFICES_BOX_CHECKS: Array[String] = [
	"AC22_at_1920_by_1080_twenty_boxes_in_tree_order_Offices_tenth_at_row_3_column_2",
	"AC22_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window",
	"AC22_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC22_at_1920_by_1080_Utilities_shows_a_scroll_bar_and_scrolled_to_its_end_storage_cost_is_fully_inside_its_scroll_area",
	"AC22_at_1920_by_1080_a_scroll_bar_shows_exactly_when_a_boxs_rows_are_taller_than_its_scroll_area_and_Administration_has_none",
	"AC22_at_1920_by_1080_the_rows_container_of_every_box_has_a_separation_of_2",
	"AC22_at_1920_by_1080_Refresh_leaves_the_Utilities_scroll_position_unchanged",
	"AC22_at_1152_by_648_twenty_boxes_in_tree_order_Offices_tenth_at_row_3_column_2",
	"AC22_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window",
	"AC22_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC22_at_1152_by_648_Utilities_shows_a_scroll_bar_and_scrolled_to_its_end_storage_cost_is_fully_inside_its_scroll_area",
	"AC22_at_1152_by_648_a_scroll_bar_shows_exactly_when_a_boxs_rows_are_taller_than_its_scroll_area_and_Administration_has_none",
	"AC22_at_1152_by_648_the_rows_container_of_every_box_has_a_separation_of_2",
	"AC22_at_1152_by_648_Refresh_leaves_the_Utilities_scroll_position_unchanged",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in OFFICES_BOX_CHECKS:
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


func AC22_at_1920_by_1080_twenty_boxes_in_tree_order_Offices_tenth_at_row_3_column_2() -> void:
	await _expect_tenth_box(BIG)


func AC22_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() -> void:
	await _expect_g3a(BIG)


func AC22_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_title_and_scroll_area(BIG)


func AC22_at_1920_by_1080_Utilities_shows_a_scroll_bar_and_scrolled_to_its_end_storage_cost_is_fully_inside_its_scroll_area() -> void:
	await _expect_utilities_scrolls(BIG)


func AC22_at_1920_by_1080_a_scroll_bar_shows_exactly_when_a_boxs_rows_are_taller_than_its_scroll_area_and_Administration_has_none() -> void:
	await _expect_scroll_bars(BIG)


func AC22_at_1920_by_1080_the_rows_container_of_every_box_has_a_separation_of_2() -> void:
	await _expect_row_separation(BIG)


func AC22_at_1920_by_1080_Refresh_leaves_the_Utilities_scroll_position_unchanged() -> void:
	await _expect_refresh_keeps_scroll(BIG)


func AC22_at_1152_by_648_twenty_boxes_in_tree_order_Offices_tenth_at_row_3_column_2() -> void:
	await _expect_tenth_box(SMALL)


func AC22_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_the_G3a_area_and_stay_inside_the_window() -> void:
	await _expect_g3a(SMALL)


func AC22_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_title_and_scroll_area(SMALL)


func AC22_at_1152_by_648_Utilities_shows_a_scroll_bar_and_scrolled_to_its_end_storage_cost_is_fully_inside_its_scroll_area() -> void:
	await _expect_utilities_scrolls(SMALL)


func AC22_at_1152_by_648_a_scroll_bar_shows_exactly_when_a_boxs_rows_are_taller_than_its_scroll_area_and_Administration_has_none() -> void:
	await _expect_scroll_bars(SMALL)


func AC22_at_1152_by_648_the_rows_container_of_every_box_has_a_separation_of_2() -> void:
	await _expect_row_separation(SMALL)


func AC22_at_1152_by_648_Refresh_leaves_the_Utilities_scroll_position_unchanged() -> void:
	await _expect_refresh_keeps_scroll(SMALL)


# --- Helpers ---------------------------------------------------------------------------------------

## The boxes of a sandbox laid out in `window`, one per module (MODULES); empty, with the problem reported, when there are
## not that many. Restated by spec 040 (G4): eleven, Security last. Restated by spec 041 (G4): twelve, Emergency last.
## Restated by spec 043 (E3): fourteen, Education last.
func _the_boxes(sandbox: Control, window: Vector2i) -> Array[PanelContainer]:
	var boxes := _boxes(sandbox)
	if boxes.size() != MODULES.size():
		problem("In a %d x %d window: expected %d boxes under %%ModuleBoxes, found %d." % [window.x, window.y, MODULES.size(), boxes.size()])
		return [] as Array[PanelContainer]
	return boxes


func _title_of(box: Node) -> String:
	var labels := _labels_in(box)
	return labels[0].text if not labels.is_empty() else "(no visible label)"


## The ScrollContainers inside a box.
func _scrolls_in(box: Node) -> Array[ScrollContainer]:
	var found: Array[ScrollContainer] = []
	for node in box.find_children("*", "ScrollContainer", true, false):
		found.append(node as ScrollContainer)
	return found


## The box's one ScrollContainer; null, with the problem reported, when it has none or more than one.
func _scroll_of(box: Node, what: String) -> ScrollContainer:
	var scrolls := _scrolls_in(box)
	if scrolls.size() != 1:
		problem("%s holds %d ScrollContainers; G3b puts the rows in exactly one." % [what, scrolls.size()])
		return null
	return scrolls[0]


## The rows' container of a box: the one parent of every variable row (the row being the parent of the name label).
## Null, with the problem reported, when the rows do not share one.
func _rows_container_of(box: Node, what: String) -> Container:
	var title := _title_of(box)
	var variables: Array = VARIABLES.get(title, [])
	var labels := _labels_in(box)
	var parents: Array[Node] = []
	for label in labels:
		if variables.has(label.text):
			var row := label.get_parent()
			var holder := row.get_parent() if row != null else null
			if holder != null and not parents.has(holder):
				parents.append(holder)
	if parents.size() != 1 or not parents[0] is Container:
		problem("%s: the rows of its %d variables do not sit in one container (their rows' parents are %s)." % [what, variables.size(), parents])
		return null
	return parents[0] as Container


## The name label of `variable` in `box`; null, with the problem reported, when there is none.
func _name_label(box: Node, variable: String, what: String) -> Label:
	for label in _labels_in(box).slice(1):
		if label.text == variable:
			return label
	problem("%s shows no row %s: its texts are %s." % [what, variable, _texts_in(box)])
	return null


func _encloses(outer: Rect2, inner: Rect2) -> bool:
	return outer.grow(0.5).encloses(inner)


func _scroll_to_end(scroll: ScrollContainer) -> void:
	scroll.scroll_vertical = int(ceil(scroll.get_v_scroll_bar().max_value))
	await _fit_settle()


# --- The checks --------------------------------------------------------------------------------------

func _expect_tenth_box(window: Vector2i) -> void:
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
	# Restated by spec 051 (D-179): the tenth box is second in the third row, beside Telecom, under Health, above Transport.
	_expect_box_in_place(sandbox, boxes, 9, window)


## G3a: three equal columns, six equal rows (restated by spec 047; five since spec 043, four before), below the 48-unit top band, 8 from the edges and 8 apart; inside the window.
## Restated by spec 051 (C2, AC-13, D-179): four equal columns and five equal rows (_grid_cell); places within 4 px (AC-13).
func _expect_g3a(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _the_boxes(sandbox, window)
	if boxes.is_empty():
		return
	var area := sandbox.get_global_rect()
	var place := _place_slack(window)
	for index in boxes.size():
		var rect := boxes[index].get_global_rect()
		var cell := _grid_cell(area, index)
		var column := index % BOX_COLUMNS
		var row := floori(index / float(BOX_COLUMNS))
		var what := "In a %d x %d window, box %d (%s, row %d, column %d)" % [window.x, window.y, index + 1, MODULES[index], row + 1, column + 1]
		_expect_near(rect.size.x, cell.size.x, "%s, width (a quarter of what the 8-unit edges and gaps leave)" % what, place)
		_expect_near(rect.size.y, cell.size.y, "%s, height (a fifth of what the top band, the gaps and the bottom edge leave)" % what, place)
		_expect_near(rect.position.x, cell.position.x, "%s, left edge" % what, place)
		_expect_near(rect.position.y, cell.position.y, "%s, top edge" % what, place)
		expect(_encloses(area, rect), "%s (%s) is not inside the window's %s game units." % [what, rect, area])
	# Restated by spec 052 (C2, D-179): the fourth place of the fifth row is no longer empty: InternalEvents, the twentieth
	# box, fills it, and its cell is checked in the loop above like every other box's.


## G3b: the title first, at the top, outside the scroll area with the hairline; the rows in one ScrollContainer that does
## not scroll sideways.
func _expect_title_and_scroll_area(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _the_boxes(sandbox, window)
	for index in boxes.size():
		var box := boxes[index]
		var what := "In a %d x %d window, the %s box" % [window.x, window.y, MODULES[index]]
		var labels := _labels_in(box)
		if labels.is_empty():
			problem("%s shows no label." % what)
			continue
		expect_eq(labels[0].text, MODULES[index], "%s: its first visible label (the title)" % what)
		var scroll := _scroll_of(box, what)
		if scroll == null:
			continue
		var rect := box.get_global_rect()
		var title := labels[0]
		expect(not scroll.is_ancestor_of(title), "%s: the title is inside the ScrollContainer; G3b keeps it fixed at the top." % what)
		expect(_encloses(rect, title.get_global_rect()), "%s: the title (%s) is not inside the box (%s)." % [what, title.get_global_rect(), rect])
		expect(title.get_global_rect().end.y <= scroll.get_global_rect().position.y + 0.5,
				"%s: the title (bottom at %.1f) is not above the scroll area (top at %.1f)." % [what, title.get_global_rect().end.y, scroll.get_global_rect().position.y])
		expect(_encloses(rect, scroll.get_global_rect()), "%s: the scroll area (%s) is not inside the box (%s)." % [what, scroll.get_global_rect(), rect])
		var hairlines := box.find_children("*", "HSeparator", true, false)
		var fixed := 0
		for line in hairlines:
			if not scroll.is_ancestor_of(line):
				fixed += 1
		expect(fixed >= 1, "%s: no hairline (HSeparator) outside the scroll area; G3b keeps it at the top with the title." % what)
		expect_eq(scroll.horizontal_scroll_mode, ScrollContainer.SCROLL_MODE_DISABLED, "%s: the ScrollContainer's horizontal_scroll_mode (0 = disabled)" % what)
		for label in labels.slice(1):
			expect(scroll.is_ancestor_of(label), "%s: the label \"%s\" is not inside the ScrollContainer." % [what, label.text])


## G3c: Utilities (14 rows) scrolls; at its end the last row is fully inside the scroll area and the title still at the top.
func _expect_utilities_scrolls(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "Utilities")
	if box == null:
		return
	var what := "In a %d x %d window, the Utilities box" % [window.x, window.y]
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
	var last := _name_label(box, UTILITIES_LAST_ROW, what)
	if last == null:
		return
	var area := scroll.get_global_rect()
	expect(_encloses(area, last.get_global_rect()), "%s scrolled to its end: the row %s (%s) is not fully inside the scroll area (%s)." % [what, UTILITIES_LAST_ROW, last.get_global_rect(), area])
	var row := last.get_parent() as Control
	if row != null:
		expect(_encloses(area, row.get_global_rect()), "%s scrolled to its end: the row %s with its value (%s) is not fully inside the scroll area (%s)." % [what, UTILITIES_LAST_ROW, row.get_global_rect(), area])
	_expect_near(title.get_global_rect().position.y, title_before.position.y, "%s scrolled to its end: the title's top (it stays at the top)" % what)
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s scrolled to its end: the title is no longer inside the box." % what)


## G3c: a box's vertical scroll bar is visible exactly when its rows are taller than its scroll area; Administration's is not.
func _expect_scroll_bars(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _the_boxes(sandbox, window)
	for index in boxes.size():
		var box := boxes[index]
		var what := "In a %d x %d window, the %s box" % [window.x, window.y, MODULES[index]]
		var scroll := _scroll_of(box, what)
		var rows := _rows_container_of(box, what)
		if scroll == null or rows == null:
			continue
		var rows_height := rows.get_combined_minimum_size().y
		var taller := rows_height > scroll.size.y + 0.5
		var shown := scroll.get_v_scroll_bar().visible
		expect(shown == taller, "%s: its vertical scroll bar is %s while its rows are %.1f units tall in a scroll area of %.1f." % [what, "visible" if shown else "hidden", rows_height, scroll.size.y])
		expect(not scroll.get_h_scroll_bar().visible, "%s: a horizontal scroll bar is visible." % what)
		if MODULES[index] == "Administration":
			expect(not shown, "%s (one row) shows a vertical scroll bar." % what)


## G3d: the rows' container is 4 units apart, like the Modules panel's TightList.
func _expect_row_separation(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _the_boxes(sandbox, window)
	for index in boxes.size():
		var what := "In a %d x %d window, the %s box" % [window.x, window.y, MODULES[index]]
		var rows := _rows_container_of(boxes[index], what)
		if rows == null:
			continue
		expect(rows is VBoxContainer, "%s: its rows' container is a %s, not a VBoxContainer." % [what, rows.get_class()])
		expect_eq(rows.get_theme_constant("separation"), ROW_SEPARATION, "%s: the separation of its rows' container" % what)


## G3e: a refresh updates values without moving a box's scroll position.
func _expect_refresh_keeps_scroll(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "Utilities")
	if box == null:
		return
	var what := "In a %d x %d window, the Utilities box" % [window.x, window.y]
	var scroll := _scroll_of(box, what)
	if scroll == null:
		return
	await _scroll_to_end(scroll)
	var before := scroll.scroll_vertical
	expect(before > 0, "Setup: %s did not scroll (scroll_vertical is %d at its end)." % [what, before])
	var city := _in_sandbox(sandbox, "City")
	if city != null and "EconomyBudget" in city:
		city.set("EconomyBudget", 1234.0)
	var holder := _in_sandbox(sandbox, "ModuleBoxes")
	if holder == null or not holder.has_method("Refresh"):
		problem("%ModuleBoxes has no method Refresh().")
		return
	holder.call("Refresh")
	await _fit_settle()
	expect_eq(scroll.scroll_vertical, before, "%s: scroll_vertical after %%ModuleBoxes.Refresh()" % what)
	expect_eq(_box_value(sandbox, "Economy", "budget"), "1234", "Setup: the Economy box's budget after the refresh (the refresh did update the values)")
