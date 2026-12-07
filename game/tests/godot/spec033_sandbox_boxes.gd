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
##
## Like spec014_window_fit.gd, this script runs only its own checks (`_run_all` below).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec033_sandbox_boxes.gd

const BOX_CHECKS: Array[String] = [
	"AC23_at_1920_by_1080_Administration_is_the_seventh_box_at_the_left_of_the_third_row",
	"AC23_at_1920_by_1080_all_nine_boxes_show_every_row_inside_the_box_with_no_scrolling",
	"AC23_at_1152_by_648_Administration_is_the_seventh_box_at_the_left_of_the_third_row",
	"AC23_at_1152_by_648_all_nine_boxes_show_every_row_inside_the_box_with_no_scrolling",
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


func AC23_at_1920_by_1080_Administration_is_the_seventh_box_at_the_left_of_the_third_row() -> void:
	await _expect_seventh_box(BIG)


func AC23_at_1920_by_1080_all_nine_boxes_show_every_row_inside_the_box_with_no_scrolling() -> void:
	await _expect_rows_inside(BIG)


func AC23_at_1152_by_648_Administration_is_the_seventh_box_at_the_left_of_the_third_row() -> void:
	await _expect_seventh_box(SMALL)


func AC23_at_1152_by_648_all_nine_boxes_show_every_row_inside_the_box_with_no_scrolling() -> void:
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
	if boxes.size() != 9:
		problem("In a %d x %d window: expected nine boxes under %%ModuleBoxes, found %d." % [window.x, window.y, boxes.size()])
		return
	var labels := _labels_in(boxes[6])
	expect_eq(labels[0].text if not labels.is_empty() else "(no visible label)", "Administration", "The title of the seventh box")
	var area := sandbox.get_global_rect()
	var first := boxes[0].get_global_rect()
	var fourth := boxes[3].get_global_rect()
	var seventh := boxes[6].get_global_rect()
	var what := "In a %d x %d window, the Administration box" % [window.x, window.y]
	_expect_near(seventh.size.x, first.size.x, "%s, width (as wide as the first box)" % what)
	_expect_near(seventh.size.y, first.size.y, "%s, height (as tall as the first box)" % what)
	_expect_near(seventh.position.x - area.position.x, GAP, "%s, left edge (8 units from the sandbox's left edge)" % what)
	_expect_near(seventh.position.y - fourth.end.y, GAP, "%s, gap to the Commercial box above it" % what)
	_expect_near(area.end.y - seventh.end.y, GAP, "%s, bottom edge (8 units above the sandbox's bottom edge)" % what)
	_expect_near(first.size.y, (area.size.y - TOP_BAND - 3 * GAP) / 3.0,
			"In a %d x %d window, each box's height (a third of what the top band, the gaps and the bottom edge leave)" % [window.x, window.y])
	for index in 6:
		var other := boxes[index].get_global_rect()
		expect(other.end.y <= seventh.position.y + 0.5,
				"In a %d x %d window, box %d reaches into the third row (its bottom is at %.1f, the Administration box's top at %.1f)." % [window.x, window.y, index + 1, other.end.y, seventh.position.y])


func _expect_rows_inside(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var holder := _in_sandbox(sandbox, "ModuleBoxes")
	for scroll in holder.find_children("*", "ScrollContainer", true, false):
		problem("%%ModuleBoxes holds a ScrollContainer (%s): D2 allows no scrolling in the boxes." % holder.get_path_to(scroll))
	var boxes := _boxes(sandbox)
	if boxes.size() != 9:
		problem("In a %d x %d window: expected nine boxes under %%ModuleBoxes, found %d." % [window.x, window.y, boxes.size()])
	for box in boxes:
		var rect := box.get_global_rect()
		var labels := _labels_in(box)
		var title := labels[0].text if not labels.is_empty() else str(box.name)
		var module_variables: Array = VARIABLES.get(title, [])
		expect_eq(labels.size(), 1 + 2 * module_variables.size(),
				"In a %d x %d window, visible labels in the %s box (its title, then a name and a value per variable)" % [window.x, window.y, title])
		for label in labels:
			var inside := label.get_global_rect()
			if not rect.grow(0.5).encloses(inside):
				problem("In a %d x %d window, the label \"%s\" (%s) of the %s box is not inside its box (%s)." % [window.x, window.y, label.text, inside, title, rect])
			if label.get_minimum_size().y > inside.size.y + 0.5:
				problem("In a %d x %d window, the label \"%s\" of the %s box is cut: %.1f units tall, it needs %.1f." % [window.x, window.y, label.text, title, inside.size.y, label.get_minimum_size().y])
