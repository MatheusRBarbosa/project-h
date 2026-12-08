extends "res://tests/godot/spec035_sandbox_boxes.gd"
## Spec 037 AC-27 (rule E2) - the sandbox shows nine module boxes in three columns and three rows: Telecom is the ninth, on
## the third row at the right, beside Utilities; all nine the same size, each showing every row without scrolling, at
## 1920 x 1080 and at 1152 x 648.
##
## Built on spec 035's and spec 033's box checks (restated by this spec for nine boxes): "laid out at W x H" is
## spec014_window_fit.gd's, geometry is read in game units (get_global_rect) at both sizes, every value of %City is 0 and
## the boxes are refreshed first (_boxes_sandbox). The variables each box lists are spec011's VARIABLES (with the six of
## Telecom).
##
## Restated by spec 039 (G3, D-167, AC-22): ten boxes in four rows, Offices alone on the fourth below Administration, so
## the third row no longer ends 8 units above the bottom edge; the boxes scroll inside themselves, which replaces "every
## row without scrolling" (spec033_sandbox_boxes.gd's _expect_rows_inside, restated).
## Restated by spec 040 (G4, AC-28): eleven boxes, still four rows, Security beside Offices.
## Restated by spec 041 (G4, AC-26): twelve boxes, Emergency at the right of the fourth row.
## Restated by spec 043 (E3, AC-26): fourteen boxes in five rows, each a fifth of the height.
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec037_sandbox_boxes.gd
## Restated by spec 045 (E2, AC-29, D-167): fourteen boxes; Transport is the fourteenth, in the middle of the fifth row.
## Restated by spec 046 (E2, AC-29, D-167): fifteen boxes; Leisure is the fifteenth, at the right of the fifth row, so the
## five rows are full. The checks named after fourteen boxes are renamed after fifteen.
## Restated by spec 047 (D2, AC-14, D-167): sixteen boxes in six rows; Environment is the sixteenth, alone at the left of
## the sixth row, and every row is a sixth of the height. The checks named after fifteen boxes are renamed after sixteen.
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, still in six rows; Tourism is the seventeenth, beside
## Environment in the middle of the sixth row. The checks named after sixteen boxes are renamed after seventeen.

const TELECOM_BOX_CHECKS: Array[String] = [
	"AC27_at_1920_by_1080_Telecom_is_the_ninth_box_at_the_right_of_the_third_row",
	"AC27_at_1920_by_1080_all_eighteen_boxes_are_the_same_size",
	"AC27_at_1920_by_1080_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area",
	"AC27_at_1152_by_648_Telecom_is_the_ninth_box_at_the_right_of_the_third_row",
	"AC27_at_1152_by_648_all_eighteen_boxes_are_the_same_size",
	"AC27_at_1152_by_648_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in TELECOM_BOX_CHECKS:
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


func AC27_at_1920_by_1080_Telecom_is_the_ninth_box_at_the_right_of_the_third_row() -> void:
	await _expect_ninth_box(BIG)


func AC27_at_1920_by_1080_all_eighteen_boxes_are_the_same_size() -> void:
	await _expect_same_size(BIG)


func AC27_at_1920_by_1080_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() -> void:
	await _expect_rows_inside(BIG)


func AC27_at_1152_by_648_Telecom_is_the_ninth_box_at_the_right_of_the_third_row() -> void:
	await _expect_ninth_box(SMALL)


func AC27_at_1152_by_648_all_eighteen_boxes_are_the_same_size() -> void:
	await _expect_same_size(SMALL)


func AC27_at_1152_by_648_every_box_shows_its_title_and_every_row_in_the_box_or_its_scroll_area() -> void:
	await _expect_rows_inside(SMALL)


# --- Helpers ---------------------------------------------------------------------------------------

func _expect_ninth_box(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _boxes(sandbox)
	if boxes.size() != 18:
		problem("In a %d x %d window: expected eighteen boxes under %%ModuleBoxes, found %d." % [window.x, window.y, boxes.size()])
		return
	var labels := _labels_in(boxes[8])
	expect_eq(labels[0].text if not labels.is_empty() else "(no visible label)", "Telecom", "The title of the ninth box")
	var area := sandbox.get_global_rect()
	var first := boxes[0].get_global_rect()
	var sixth := boxes[5].get_global_rect()
	var eighth := boxes[7].get_global_rect()
	var ninth := boxes[8].get_global_rect()
	var what := "In a %d x %d window, the Telecom box" % [window.x, window.y]
	_expect_near(ninth.position.x, sixth.position.x, "%s, left edge (the right column, under the Health box)" % what)
	_expect_near(ninth.position.x - eighth.end.x, GAP, "%s, gap to the Utilities box on its left" % what)
	_expect_near(ninth.position.y, eighth.position.y, "%s, top edge (the same row as the Utilities box)" % what)
	_expect_near(ninth.position.y - sixth.end.y, GAP, "%s, gap to the Health box above it" % what)
	_expect_near(area.end.x - ninth.end.x, GAP, "%s, right edge (8 units from the sandbox's right edge)" % what)
	_expect_near(first.size.y, (area.size.y - TOP_BAND - 6 * GAP) / 6.0,
			"In a %d x %d window, each box's height (a sixth of what the top band, the gaps and the bottom edge leave)" % [window.x, window.y])
	_expect_near(ninth.size.x, first.size.x, "%s, width (as wide as the first box)" % what)
	_expect_near(ninth.size.y, first.size.y, "%s, height (as tall as the first box)" % what)
