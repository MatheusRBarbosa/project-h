extends "res://tests/godot/spec033_sandbox_boxes.gd"
## Spec 035 AC-22 (rule F3) - the sandbox shows eight module boxes in its three columns: Utilities is the eighth, on the
## third row in the middle, beside Administration; all eight the same size, each showing every row without scrolling, at
## 1920 x 1080 and at 1152 x 648.
##
## Built on spec 033's box checks (spec033_sandbox_boxes.gd, restated by this spec for eight boxes): "laid out at W x H" is
## spec014_window_fit.gd's, geometry is read in game units (get_global_rect) at both sizes, every value of %City is 0 and
## the boxes are refreshed first (_boxes_sandbox). The variables each box lists are spec011's VARIABLES (with the two
## prices in Economy and the 14 of Utilities).
##
## Restated by spec 037 (E2, AC-27): the sandbox shows nine boxes; Utilities is still the eighth, in the middle of the third
## row, with Telecom at its right (spec037_sandbox_boxes.gd checks Telecom's place).
## Restated by spec 039 (G3, D-167, AC-22): ten boxes in four rows (Offices alone on the fourth), so the third row no
## longer ends 8 units above the bottom edge and each box is a quarter of the height; the boxes scroll inside themselves,
## which replaces "every row without scrolling" (spec033_sandbox_boxes.gd's _expect_rows_inside, restated).
## Restated by spec 040 (G4, AC-28): eleven boxes, still four rows, Security beside Offices.
## Restated by spec 041 (G4, AC-26): twelve boxes, Emergency at the right of the fourth row.
## Restated by spec 043 (E3, AC-26): fourteen boxes in five rows, each a fifth of the height.
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec035_sandbox_boxes.gd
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

const UTILITY_BOX_CHECKS: Array[String] = [
	"AC22_at_1920_by_1080_Utilities_is_the_eighth_box_at_the_right_of_the_second_row",
	"AC22_at_1920_by_1080_all_nineteen_boxes_are_the_same_size",
	"AC22_at_1920_by_1080_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area",
	"AC22_at_1152_by_648_Utilities_is_the_eighth_box_at_the_right_of_the_second_row",
	"AC22_at_1152_by_648_all_nineteen_boxes_are_the_same_size",
	"AC22_at_1152_by_648_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in UTILITY_BOX_CHECKS:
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


func AC22_at_1920_by_1080_Utilities_is_the_eighth_box_at_the_right_of_the_second_row() -> void:
	await _expect_eighth_box(BIG)


func AC22_at_1920_by_1080_all_nineteen_boxes_are_the_same_size() -> void:
	await _expect_same_size(BIG)


func AC22_at_1920_by_1080_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() -> void:
	await _expect_rows_inside(BIG)


func AC22_at_1152_by_648_Utilities_is_the_eighth_box_at_the_right_of_the_second_row() -> void:
	await _expect_eighth_box(SMALL)


func AC22_at_1152_by_648_all_nineteen_boxes_are_the_same_size() -> void:
	await _expect_same_size(SMALL)


func AC22_at_1152_by_648_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() -> void:
	await _expect_rows_inside(SMALL)


# --- Helpers ---------------------------------------------------------------------------------------

func _expect_eighth_box(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _boxes(sandbox)
	if boxes.size() != MODULES.size():
		problem("In a %d x %d window: expected %d boxes under %%ModuleBoxes, found %d." % [window.x, window.y, MODULES.size(), boxes.size()])
		return
	# Restated by spec 051 (D-179): the eighth box is at the right of the second row, beside Administration, under Commercial.
	_expect_box_in_place(sandbox, boxes, 7, window)


func _expect_same_size(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _boxes(sandbox)
	if boxes.size() != MODULES.size():
		problem("In a %d x %d window: expected %d boxes under %%ModuleBoxes, found %d." % [window.x, window.y, MODULES.size(), boxes.size()])
		return
	var size := boxes[0].get_global_rect().size
	for index in boxes.size():
		var rect := boxes[index].get_global_rect()
		var what := "In a %d x %d window, box %d (%s)" % [window.x, window.y, index + 1, MODULES[index]]
		_expect_near(rect.size.x, size.x, "%s, width (the same as the first box's)" % what)
		_expect_near(rect.size.y, size.y, "%s, height (the same as the first box's)" % what)
