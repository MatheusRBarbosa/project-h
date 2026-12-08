extends "res://tests/godot/spec014_window_fit.gd"
## Spec 033 AC-23 (rule D2) - the sandbox shows seven module boxes in its three columns: Administration is the seventh, on a
## third row at the left, as wide as the others; all seven the same size, each showing every row without scrolling, at
## 1920 x 1080 and at 1152 x 648.
##
## "Laid out at W x H" is spec014_window_fit.gd's: the sandbox full rect in the root window sized W x H, frames passing so
## the layout is computed. Since spec 029 both 16:9 windows hold the same 1920 x 1080 game units, so the geometry is read in
## game units (get_global_rect) at both sizes. Spec 011's AC-15 (at the default 1152 x 648) and spec 014's AC-3 (at
## 1920 x 1080) are restated by this spec for the three rows; the checks here add Administration's place and "every row
## without scrolling" at both sizes.
##
## Restated by spec 035 (F3, AC-22): the sandbox now shows eight boxes; Administration is still the seventh, at the left of
## the third row, with Utilities beside it (spec035_sandbox_boxes.gd checks Utilities' place). "Alone" no longer holds.
## Restated by spec 037 (E2, AC-27): nine boxes; Administration is still the seventh, at the left of the third row.
## Restated by spec 039 (G3, D-167, AC-22): ten boxes in four rows, so the third row no longer ends 8 units above the
## bottom edge (the Offices box is below Administration) and each box is a quarter of the height; the boxes scroll inside
## themselves (G3b, G3c), which replaces "every row without scrolling": every row is inside its box or in its box's
## scroll area, which clips it.
## Restated by spec 040 (G4, AC-28): eleven boxes, still four rows; Administration is still the seventh, Offices below it.
## Restated by spec 041 (G4, AC-26): twelve boxes, four full rows.
## Restated by spec 043 (E3, AC-26): fourteen boxes in five rows, each a fifth of the height.
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
## Restated by spec 051 (C2, AC-13, D-179): nineteen boxes in four columns and five rows, filled left to right in the order
## of CityModules.All; ForeignEvents is the nineteenth, third in the fifth row, whose fourth place stays empty. Each box's
## place is now checked against its cell of that grid (_expect_box_in_place); the checks named after eighteen boxes, six
## rows or the old places are renamed.
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec033_sandbox_boxes.gd
## Restated by spec 045 (E2, AC-29, D-167): fourteen boxes; Transport is the fourteenth, in the middle of the fifth row.
## Restated by spec 046 (E2, AC-29, D-167): fifteen boxes; Leisure is the fifteenth, at the right of the fifth row, so the
## five rows are full. The checks named after fourteen boxes are renamed after fifteen.
## Restated by spec 047 (D2, AC-14, D-167): sixteen boxes in six rows; Environment is the sixteenth, alone at the left of
## the sixth row, and every row is a sixth of the height. The checks named after fifteen boxes are renamed after sixteen.
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, still in six rows; Tourism is the seventeenth, beside
## Environment in the middle of the sixth row. The checks named after sixteen boxes are renamed after seventeen.

const BOX_CHECKS: Array[String] = [
	"AC23_at_1920_by_1080_Administration_is_the_seventh_box_third_in_the_second_row",
	"AC23_at_1920_by_1080_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area",
	"AC23_at_1152_by_648_Administration_is_the_seventh_box_third_in_the_second_row",
	"AC23_at_1152_by_648_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area",
]

const SMALL := Vector2i(1152, 648)


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in BOX_CHECKS:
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


func AC23_at_1920_by_1080_Administration_is_the_seventh_box_third_in_the_second_row() -> void:
	await _expect_seventh_box(BIG)


func AC23_at_1920_by_1080_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() -> void:
	await _expect_rows_inside(BIG)


func AC23_at_1152_by_648_Administration_is_the_seventh_box_third_in_the_second_row() -> void:
	await _expect_seventh_box(SMALL)


func AC23_at_1152_by_648_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() -> void:
	await _expect_rows_inside(SMALL)


# --- Helpers ---------------------------------------------------------------------------------------

## A copy of the sandbox laid out in a `window` window, with every value of %City at 0 and the boxes refreshed; null, with
## the problem reported, when it does not fill the 1920 x 1080 game units of a 16:9 window.
func _boxes_sandbox(window: Vector2i) -> Control:
	var sandbox: Control = await _fit_sandbox(window)
	if sandbox == null or _in_sandbox(sandbox, "ModuleBoxes") == null:
		return null
	if not sandbox.size.is_equal_approx(Vector2(DESIGN_SIZE)):
		problem("Setup: in a %d x %d window the sandbox is laid out at %s, not the %s game units of spec 029 R2." % [window.x, window.y, sandbox.size, DESIGN_SIZE])
		return null
	var city := _in_sandbox(sandbox, "City")
	var boxes := _in_sandbox(sandbox, "ModuleBoxes")
	if city != null:
		for name in _all_property_names():
			if name in city:
				city.set(name, 0)
	if boxes != null and boxes.has_method("Refresh"):
		boxes.call("Refresh")
	await _fit_settle()
	return sandbox


func _expect_seventh_box(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _boxes(sandbox)
	if boxes.size() != MODULES.size():
		problem("In a %d x %d window: expected %d boxes under %%ModuleBoxes, found %d." % [window.x, window.y, MODULES.size(), boxes.size()])
		return
	# Restated by spec 051 (D-179): the seventh box is third in the second row, under Housing and above Security.
	_expect_box_in_place(sandbox, boxes, 6, window)


## Restated by spec 039 (G3b, G3c): the title is the first visible label and lies inside its box; every row's labels are
## there (a name and a value per variable), inside the box across, and either inside the box or inside the box's one
## scroll area, which clips what lies beyond it; no label is cut in height.
func _expect_rows_inside(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _boxes(sandbox)
	if boxes.size() != MODULES.size():
		problem("In a %d x %d window: expected %d boxes under %%ModuleBoxes, found %d." % [window.x, window.y, MODULES.size(), boxes.size()])
	for box in boxes:
		var rect := box.get_global_rect()
		var labels := _labels_in(box)
		var title := labels[0].text if not labels.is_empty() else str(box.name)
		var module_variables: Array = VARIABLES.get(title, [])
		expect_eq(labels.size(), 1 + 2 * module_variables.size(),
				"In a %d x %d window, visible labels in the %s box (its title, then a name and a value per variable)" % [window.x, window.y, title])
		for index in labels.size():
			var label := labels[index]
			var inside := label.get_global_rect()
			var scroll := _scroll_area_of(label, box)
			if index == 0 or scroll == null:
				if not rect.grow(0.5).encloses(inside):
					problem("In a %d x %d window, the label \"%s\" (%s) of the %s box is not inside its box (%s) and in no scroll area." % [window.x, window.y, label.text, inside, title, rect])
			else:
				if inside.position.x < rect.position.x - 0.5 or inside.end.x > rect.end.x + 0.5:
					problem("In a %d x %d window, the label \"%s\" (%s) of the %s box reaches outside its box across (%s)." % [window.x, window.y, label.text, inside, title, rect])
				if not rect.grow(0.5).encloses(scroll.get_global_rect()):
					problem("In a %d x %d window, the scroll area of the %s box (%s) is not inside the box (%s)." % [window.x, window.y, title, scroll.get_global_rect(), rect])
				if not scroll.clip_contents and not rect.grow(0.5).encloses(inside):
					problem("In a %d x %d window, the label \"%s\" of the %s box lies outside the box and its scroll area does not clip it." % [window.x, window.y, label.text, title])
			if label.get_minimum_size().y > inside.size.y + 0.5:
				problem("In a %d x %d window, the label \"%s\" of the %s box is cut: %.1f units tall, it needs %.1f." % [window.x, window.y, label.text, title, inside.size.y, label.get_minimum_size().y])


# --- The grid of boxes (spec 051 C2, AC-13, D-179) ---------------------------------------------------

## Spec 051 (D-179): the boxes stand in four columns and five rows, filled left to right in the order of CityModules.All.
const BOX_COLUMNS := 4
const BOX_ROWS := 5


## The cell of the (index + 1)-th box: a quarter of what the 8-unit edges and gaps leave across, a fifth of what the 48-unit
## top band and the 8-unit gaps leave down.
func _grid_cell(area: Rect2, index: int) -> Rect2:
	var width := (area.size.x - (BOX_COLUMNS + 1) * GAP) / BOX_COLUMNS
	var height := (area.size.y - TOP_BAND - BOX_ROWS * GAP) / BOX_ROWS
	var column := index % BOX_COLUMNS
	var row := floori(index / float(BOX_COLUMNS))
	return Rect2(area.position + Vector2(GAP + column * (width + GAP), TOP_BAND + row * (height + GAP)), Vector2(width, height))


## AC-13: "Godot rounds each row to whole pixels, so places are compared within 4 px and the gaps between neighbours within
## 1 px", in game units for a `window` window (1920 game units across, D-077).
func _place_slack(window: Vector2i) -> float:
	return 4.0 * DESIGN_SIZE.x / window.x


func _gap_slack(window: Vector2i) -> float:
	return maxf(PX, float(DESIGN_SIZE.x) / window.x)


## The (index + 1)-th box has the title of MODULES[index] and stands in its cell of the grid: its edges within 4 px of the
## cell's, 8 units (within 1 px) from the box on its left, or from the sandbox's left edge in the first column, from the
## sandbox's right edge in the fourth, from the box above it and from the box below it, or from the sandbox's bottom edge in
## the fifth row; as wide and as tall as the first box.
func _expect_box_in_place(sandbox: Control, boxes: Array[PanelContainer], index: int, window: Vector2i) -> void:
	var module: String = MODULES[index]
	var labels := _labels_in(boxes[index])
	expect_eq(labels[0].text if not labels.is_empty() else "(no visible label)", module, "In a %d x %d window, the title of box %d" % [window.x, window.y, index + 1])
	var area := sandbox.get_global_rect()
	var cell := _grid_cell(area, index)
	var rect := boxes[index].get_global_rect()
	var first := boxes[0].get_global_rect()
	var column := index % BOX_COLUMNS
	var row := floori(index / float(BOX_COLUMNS))
	var place := _place_slack(window)
	var gap := _gap_slack(window)
	var what := "In a %d x %d window, the %s box (box %d, row %d, column %d)" % [window.x, window.y, module, index + 1, row + 1, column + 1]
	_expect_near(rect.position.x, cell.position.x, "%s, left edge" % what, place)
	_expect_near(rect.position.y, cell.position.y, "%s, top edge" % what, place)
	_expect_near(rect.size.x, cell.size.x, "%s, width (a quarter of what the 8-unit edges and gaps leave)" % what, place)
	_expect_near(rect.size.y, cell.size.y, "%s, height (a fifth of what the top band, the gaps and the bottom edge leave)" % what, place)
	_expect_near(rect.size.x, first.size.x, "%s, width (as wide as the first box)" % what, gap)
	_expect_near(rect.size.y, first.size.y, "%s, height (as tall as the first box)" % what, gap)
	if column == 0:
		_expect_near(rect.position.x - area.position.x, GAP, "%s, left edge (8 units from the sandbox's left edge)" % what, gap)
	else:
		var left := boxes[index - 1].get_global_rect()
		_expect_near(rect.position.x - left.end.x, GAP, "%s, gap to the %s box on its left" % [what, MODULES[index - 1]], gap)
		_expect_near(rect.position.y, left.position.y, "%s, top edge (the same row as the %s box)" % [what, MODULES[index - 1]], gap)
	if column == BOX_COLUMNS - 1:
		_expect_near(area.end.x - rect.end.x, GAP, "%s, right edge (8 units from the sandbox's right edge)" % what, gap)
	if row > 0:
		var above := boxes[index - BOX_COLUMNS].get_global_rect()
		_expect_near(rect.position.y - above.end.y, GAP, "%s, gap to the %s box above it" % [what, MODULES[index - BOX_COLUMNS]], gap)
		_expect_near(rect.position.x, above.position.x, "%s, left edge (under the %s box)" % [what, MODULES[index - BOX_COLUMNS]], gap)
	if index + BOX_COLUMNS < boxes.size():
		var below := boxes[index + BOX_COLUMNS].get_global_rect()
		_expect_near(below.position.y - rect.end.y, GAP, "%s, gap to the %s box below it" % [what, MODULES[index + BOX_COLUMNS]], gap)
	if row == BOX_ROWS - 1:
		_expect_near(area.end.y - rect.end.y, GAP, "%s, bottom edge (8 units above the sandbox's bottom edge)" % what, gap)


## Spec 051 AC-13: "its fourth place stays empty until spec 052's InternalEvents": no box lies in the fourth cell of the
## fifth row. Restated by spec 052 (C2): InternalEvents now fills that place, so no check calls this any more.
func _expect_last_place_empty(sandbox: Control, boxes: Array[PanelContainer], window: Vector2i) -> void:
	var cell := _grid_cell(sandbox.get_global_rect(), BOX_COLUMNS * BOX_ROWS - 1)
	for index in boxes.size():
		var rect := boxes[index].get_global_rect()
		expect(not rect.grow(-1.0).intersects(cell),
				"In a %d x %d window, box %d (%s, %s) lies in the fourth place of the fifth row (%s), which stays empty." % [window.x, window.y, index + 1, MODULES[index], rect, cell])


## The ScrollContainer between `label` and its box, or null when there is none.
func _scroll_area_of(label: Node, box: Node) -> ScrollContainer:
	var at := label.get_parent()
	while at != null and at != box:
		if at is ScrollContainer:
			return at as ScrollContainer
		at = at.get_parent()
	return null
