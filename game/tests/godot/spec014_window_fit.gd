extends "res://tests/godot/spec011_sandbox_and_editor_window.gd"
## Spec 014 - The game fits its window: same interface size, more room.
##
## Changed by spec 029 (1920 x 1080 design size, the whole picture scales to fill the window; D-077 supersedes D-056).
## Its "Changes to earlier specs" replaces this spec's AC-1, AC-3, AC-5 and AC-6 by spec 029's AC-1 and AC-3 to AC-7, and
## AC-7 by its AC-9. The checks of the replaced parts that no longer hold were removed from here and are checked in
## spec029_1080p_window.gd: the settings (R1, R2 one game pixel per window pixel, opening at 1152 x 648), the clock bar,
## fonts and the New File dialog keeping their on-screen size at 1920 x 1080 (R1, R7), and the 1152 x 648 layout cut off in
## a smaller window (R4, replaced by 029 R6). What still holds stays: AC-2 (R3), AC-3 at exactly 1920 x 1080 (029: R1 still
## holds there), AC-6's "no part is scaled" at 1920 x 1080, AC-10, and AC-4 (R6) restated in game units.
##
## "Laid out at W x H" (AC-3, AC-4, AC-6): the sandbox is placed full-rect in the root window, sized W x H, the way the
## main scene fills the game window, and frames pass so the layout is computed. The root window is a viewport of exactly
## W x H, and it applies the project's stretch settings the way the running game does; a parent Control would skip them.
## On-screen sizes are read through the root's final transform (the stretch) and the canvas transform.
##
## After every check the root window gets back its size (1152 x 648) and its minimum size, so no check sees what
## another one left behind. Like spec012_clock_live.gd, this script runs only its own checks (`_run_all` below),
## reusing the helpers of the script it extends.
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
## Restated by spec 051 (C2, AC-13, D-179): nineteen boxes in four columns and five rows; the checks named after eighteen
## boxes are renamed after nineteen.
## Restated by spec 052 (C2, AC-16, D-179): twenty boxes, InternalEvents in the fourth place of the fifth row; the check
## named after nineteen boxes is renamed after twenty.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec014_window_fit.gd
const BIG := Vector2i(1920, 1080)
## Spec 029: a window as tall as BIG and 640 px wider; its screen is 2560 x 1080 game units.
const WIDE := Vector2i(2560, 1080)
const SMALL_PARENT := Vector2(800, 500)
const MIN_WINDOW := Vector2i(1152, 648)
const CLOCK_BUTTONS: Array[String] = ["SlowDownButton", "PauseButton", "SpeedUpButton"]
const CLOCK_BUTTON_SIZE := 24.0
const DATE_FONT_SIZE := 14
## AC-4: the code area grows by the editor window's growth, within 2 px.
const CODE_TOLERANCE := 2.0

const FIT_CHECKS: Array[String] = [
	"AC2_R3_once_the_sandbox_is_in_the_tree_its_window_cannot_be_smaller_than_1152_by_648",
	"AC10_the_code_editor_scene_on_its_own_sets_no_window_minimum_size",
	"AC3_at_1920_by_1080_the_sandbox_fills_the_window",
	"AC3_at_1920_by_1080_the_editor_window_is_85_percent_and_centred",
	"AC3_at_1920_by_1080_the_title_bar_is_28px_high_and_the_dots_12px",
	"AC3_at_1920_by_1080_twenty_equal_boxes_8px_apart_below_the_top_band",
	"AC4_R6_at_2560_by_1080_Files_Modules_and_the_Console_keep_their_1920_by_1080_size_in_game_units",
	"AC4_R6_at_2560_by_1080_the_code_area_is_544_game_units_wider_and_as_tall_as_at_1920_by_1080",
	"AC6_R1_at_1920_by_1080_no_part_of_the_sandbox_is_scaled",
]

## The root window's minimum size when the run started, put back after every check.
var _first_min_size := Vector2i.ZERO


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in FIT_CHECKS:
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


# --- AC-2: minimum size (R3) ---------------------------------------------------------------------

func AC2_R3_once_the_sandbox_is_in_the_tree_its_window_cannot_be_smaller_than_1152_by_648() -> void:
	root.min_size = Vector2i.ZERO
	var sandbox: Control = await _fit_sandbox(DEFAULT_WINDOW_SIZE)
	if sandbox == null:
		return
	var window := sandbox.get_window()
	expect_eq(window.min_size, MIN_WINDOW, "The sandbox's window min_size")
	# What the player meets: asking the window for less than the minimum leaves it at the minimum.
	window.size = Vector2i(800, 500)
	expect(window.size.x >= MIN_WINDOW.x and window.size.y >= MIN_WINDOW.y,
			"The sandbox's window could be made %s, smaller than 1152 x 648." % window.size)


## AC-10: "the code editor scene loaded on its own does not set it."
func AC10_the_code_editor_scene_on_its_own_sets_no_window_minimum_size() -> void:
	root.min_size = Vector2i.ZERO
	var scene := load(CODE_EDITOR_SCENE) as PackedScene
	if scene == null:
		problem("%s could not be loaded as a scene." % CODE_EDITOR_SCENE)
		return
	var editor := scene.instantiate()
	use_own_save_folder(editor)
	root.add_child(editor)
	await _fit_settle()
	expect_eq(root.min_size, Vector2i.ZERO, "The window's min_size with the code editor alone in it")


# --- AC-3: bigger window, more room (R5) ---------------------------------------------------------

func AC3_at_1920_by_1080_the_sandbox_fills_the_window() -> void:
	var sandbox: Control = await _fit_sandbox(BIG)
	if sandbox == null:
		return
	var rect := sandbox.get_global_rect()
	_expect_near(rect.position.x, 0.0, "The sandbox's left edge")
	_expect_near(rect.position.y, 0.0, "The sandbox's top edge")
	_expect_near(rect.size.x, BIG.x, "The sandbox's width in a 1920 x 1080 window")
	_expect_near(rect.size.y, BIG.y, "The sandbox's height in a 1920 x 1080 window")


func AC3_at_1920_by_1080_the_editor_window_is_85_percent_and_centred() -> void:
	var sandbox: Control = await _fit_sandbox(BIG)
	var window := _window(sandbox)
	if window == null:
		return
	var rect := window.get_global_rect()
	_expect_near(rect.size.x, 1632.0, "%CodeEditorWindow's width (85 % of 1920)")
	_expect_near(rect.size.y, 918.0, "%CodeEditorWindow's height (85 % of 1080)")
	_expect_near(rect.get_center().x, BIG.x / 2.0, "%CodeEditorWindow's centre, x")
	_expect_near(rect.get_center().y, BIG.y / 2.0, "%CodeEditorWindow's centre, y")


func AC3_at_1920_by_1080_the_title_bar_is_28px_high_and_the_dots_12px() -> void:
	var sandbox: Control = await _fit_sandbox(BIG)
	if sandbox == null:
		return
	var bar := _window_part(sandbox, "TitleBar") as Control
	if bar != null:
		_expect_near(_screen_size(bar).y, TITLE_BAR_HEIGHT, "%TitleBar's height on screen")
	for dot: String in DOTS:
		var node := _window_part(sandbox, dot) as Control
		if node != null:
			var size := _screen_size(node)
			_expect_near(size.x, DOT_SIZE, "%%%s's width on screen" % dot)
			_expect_near(size.y, DOT_SIZE, "%%%s's height on screen" % dot)


## Restated by spec 033 (D2, AC-23): seven boxes in three rows, each a third of the height below the top band.
## Restated by spec 035 (F3, AC-22): eight boxes, still three rows; Utilities is the eighth, in the middle of the third.
## Restated by spec 037 (E2, AC-27): nine boxes, still three rows; Telecom is the ninth, at the right of the third.
## Restated by spec 039 (G3a, AC-22): ten boxes in four rows, each a quarter of the height below the top band; Offices is
## the tenth, at the left of the fourth.
## Restated by spec 040 (G4, AC-28): eleven boxes, still four rows; Security is the eleventh, in the middle of the fourth.
## Restated by spec 041 (G4, AC-26): twelve boxes, four full rows; Emergency is the twelfth, at the right of the fourth.
## Restated by spec 043 (E3, AC-26): fourteen boxes in five rows, each a fifth of the height below the top band;
## Education is the thirteenth, alone at the left of the fifth.
## Restated by spec 045 (E2, AC-29, D-167): fourteen boxes; Transport is the fourteenth, in the middle of the fifth row.
## Restated by spec 046 (E2, AC-29, D-167): fifteen boxes; Leisure is the fifteenth, at the right of the fifth row.
## Restated by spec 047 (D2, AC-14, D-167): sixteen boxes in six rows, each a sixth of the height below the top band;
## Environment is the sixteenth, alone at the left of the sixth.
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, still in six rows; Tourism is the seventeenth, beside
## Environment in the middle of the sixth row. The checks named after sixteen boxes are renamed after seventeen.
## Restated by spec 049 (D2, AC-23): eighteen boxes, NaturalEvents at the right of the sixth row.
## Restated by spec 051 (C2, AC-13, D-179): nineteen boxes in four columns and five rows, each a quarter of the width and a
## fifth of the height below the top band (about 198 units at 1920 x 1080); ForeignEvents is the nineteenth, third in the
## fifth row, whose fourth place stays empty.
## Restated by spec 052 (C2, AC-16): twenty boxes; InternalEvents fills the fourth place of the fifth row.
func AC3_at_1920_by_1080_twenty_equal_boxes_8px_apart_below_the_top_band() -> void:
	var sandbox: Control = await _fit_sandbox(BIG)
	if sandbox == null or _in_sandbox(sandbox, "ModuleBoxes") == null:
		return
	if not _is_laid_out_at(sandbox, BIG):
		return
	var boxes := _boxes(sandbox)
	if boxes.size() != 20:
		problem("Expected twenty boxes under %%ModuleBoxes, found %d." % boxes.size())
		return
	var rects: Array[Rect2] = []
	for box in boxes:
		rects.append(box.get_global_rect())
	var size := rects[0].size
	var expected := Vector2((BIG.x - 5 * GAP) / 4.0, (BIG.y - TOP_BAND - 5 * GAP) / 5.0)
	_expect_near(size.x, expected.x, "Box 1's width (a quarter of what the 8 px gaps leave of 1920)")
	_expect_near(size.y, expected.y, "Box 1's height (a fifth of what the top band and the 8 px gaps leave of 1080)")
	_expect_near(size.y, 198.4, "Box 1's height (AC-13: about 198 units at 1920 x 1080)")
	for index in 20:
		var rect := rects[index]
		var what := "Box %d (%s)" % [index + 1, MODULES[index]]
		_expect_near(rect.size.x, size.x, "%s, width (the same as the first box's)" % what)
		_expect_near(rect.size.y, size.y, "%s, height (the same as the first box's)" % what)
		expect(rect.position.y >= TOP_BAND - 0.5, "%s reaches into the 48 px top band (its top is at %.1f px)." % [what, rect.position.y])
		var column := index % 4
		var row := floori(index / 4.0)
		if column == 0:
			_expect_near(rect.position.x, GAP, "%s, left edge (8 px from the sandbox's left edge)" % what)
		else:
			_expect_near(rect.position.x - rects[index - 1].end.x, GAP, "%s, gap to the box on its left" % what)
		if column == 3:
			_expect_near(BIG.x - rect.end.x, GAP, "%s, right edge (8 px from the sandbox's right edge)" % what)
		if row >= 1:
			_expect_near(rect.position.y - rects[index - 4].end.y, GAP, "%s, gap to the box above it" % what)
		if row == 4:
			_expect_near(BIG.y - rect.end.y, GAP, "%s, bottom edge (8 px from the sandbox's bottom edge)" % what)


# --- AC-4: the code takes the extra room (R6) ----------------------------------------------------

## Spec 029 ("Changes to earlier specs", spec 014 AC-4): two 16:9 windows now give the same layout, so the extra room
## of R6 is checked in game units by comparing a 1920 x 1080 window with a 2560 x 1080 one (640 game units wider, as tall).
func AC4_R6_at_2560_by_1080_Files_Modules_and_the_Console_keep_their_1920_by_1080_size_in_game_units() -> void:
	var before: Dictionary = await _editor_parts_at(BIG)
	var after: Dictionary = await _editor_parts_at(WIDE)
	if before.is_empty() or after.is_empty():
		return
	_expect_near(after["FilesPanel"].size.x, before["FilesPanel"].size.x, "%FilesPanel's width in game units at 2560 x 1080 (as at 1920 x 1080)")
	_expect_near(after["ModulesPanel"].size.x, before["ModulesPanel"].size.x, "%ModulesPanel's width in game units at 2560 x 1080 (as at 1920 x 1080)")
	_expect_near(after["Console"].size.y, before["Console"].size.y, "%Console's height in game units at 2560 x 1080 (as at 1920 x 1080)")


func AC4_R6_at_2560_by_1080_the_code_area_is_544_game_units_wider_and_as_tall_as_at_1920_by_1080() -> void:
	var before: Dictionary = await _editor_parts_at(BIG)
	var after: Dictionary = await _editor_parts_at(WIDE)
	if before.is_empty() or after.is_empty():
		return
	_expect_near(after["CodeInput"].size.x - before["CodeInput"].size.x, 0.85 * 640.0,
			"How much wider %CodeInput is in game units at 2560 x 1080 than at 1920 x 1080 (85 % of the extra 640)", CODE_TOLERANCE)
	_expect_near(after["CodeInput"].size.y - before["CodeInput"].size.y, 0.0,
			"How much taller %CodeInput is in game units at 2560 x 1080 than at 1920 x 1080 (no extra height)", CODE_TOLERANCE)


# --- AC-6: at exactly 1920 x 1080 nothing is scaled (R1, which spec 029 keeps at that size) ------------

func AC6_R1_at_1920_by_1080_no_part_of_the_sandbox_is_scaled() -> void:
	var sandbox: Control = await _fit_sandbox(BIG)
	if sandbox == null:
		return
	# AC-6 (decision 7): the root window's canvas transform from game units to window pixels is a scale of exactly 1.
	var stretch := root.get_final_transform().get_scale()
	expect(stretch.is_equal_approx(Vector2.ONE), "The root window's final transform scales game units by %s in a 1920 x 1080 window, not 1." % stretch)
	var canvas := root.canvas_transform.get_scale()
	expect(canvas.is_equal_approx(Vector2.ONE), "The root window's canvas transform scales by %s, not 1." % canvas)
	var parts: Array = [["the sandbox root", sandbox], ["%ModuleBoxes", _in_sandbox(sandbox, "ModuleBoxes")],
			["%CodeEditorWindow", _in_sandbox(sandbox, "CodeEditorWindow")], ["%CodeEditor", _editor(sandbox)],
			["%ClockBar", _in_sandbox(sandbox, "ClockBar")]]
	for part: Array in parts:
		var node := part[1] as Control
		if node == null:
			continue
		expect(node.scale.is_equal_approx(Vector2.ONE), "%s's scale is %s, not (1, 1)." % [part[0], node.scale])
		var on_screen := _screen_scale(node)
		expect(on_screen.is_equal_approx(Vector2.ONE), "%s is drawn at %s of its size on screen in a 1920 x 1080 window, not 1:1." % [part[0], on_screen])


# --- Helpers -------------------------------------------------------------------------------------

## A new copy of the sandbox, full rect in the root window sized `size`, its code editors in folders of the check's own,
## with the layout computed. Null, with the problem reported, if it cannot be made.
func _fit_sandbox(size: Vector2i) -> Control:
	root.size = size
	var sandbox := _new_sandbox()
	if sandbox == null:
		return null
	root.add_child(sandbox)
	await _fit_settle()
	return sandbox


## R4: a new copy of the sandbox, full rect inside a parent Control of `size` at the root window's top-left corner,
## the root window at the default size. Null, with the problem reported, if it cannot be made.
func _fit_sandbox_in_parent(size: Vector2) -> Control:
	root.size = DEFAULT_WINDOW_SIZE
	var sandbox := _new_sandbox()
	if sandbox == null:
		return null
	var parent := Control.new()
	parent.name = "SmallParent"
	parent.position = Vector2.ZERO
	parent.size = size
	parent.clip_contents = true
	root.add_child(parent)
	# The sandbox scene's own full-rect anchors make it fill its parent, as they make it fill the window.
	parent.add_child(sandbox)
	await _fit_settle()
	if not parent.size.is_equal_approx(size):
		problem("Setup: the parent is %s, not %s." % [parent.size, size])
	return sandbox


func _new_sandbox() -> Control:
	var scene := load(SANDBOX_SCENE) as PackedScene
	if scene == null:
		problem("%s could not be loaded as a scene." % SANDBOX_SCENE)
		return null
	var sandbox := scene.instantiate()
	if not sandbox is Control:
		problem("The root of %s is not a Control." % SANDBOX_SCENE)
		sandbox.free()
		return null
	for node in sandbox.find_children("*", "", true, false):
		if node.scene_file_path == CODE_EDITOR_SCENE:
			use_own_save_folder(node)
	return sandbox as Control


func _fit_close(sandbox: Node) -> void:
	if sandbox != null:
		sandbox.queue_free()
	await process_frame


## Lets frames pass, so the containers and anchors are laid out for the current window size.
func _fit_settle() -> void:
	for _frame in 3:
		await process_frame


## True when the sandbox is laid out at `size`; reported as a problem otherwise (the rest of the check would mislead).
func _is_laid_out_at(sandbox: Control, size: Vector2i) -> bool:
	if sandbox.size.is_equal_approx(Vector2(size)):
		return true
	problem("In a %d x %d window the sandbox is laid out at %s, not %d x %d." % [size.x, size.y, sandbox.size, size.x, size.y])
	return false


## The sizes of %FilesPanel, %ModulesPanel, %Console and %CodeInput in a copy of the sandbox laid out at `size`, closed
## afterwards. Empty, with the problem reported, if a part is missing.
func _editor_parts_at(size: Vector2i) -> Dictionary:
	var sandbox: Control = await _fit_sandbox(size)
	if sandbox == null:
		return {}
	if not _is_laid_out_at(sandbox, size):
		await _fit_close(sandbox)
		return {}
	var parts := {}
	for name: String in ["FilesPanel", "ModulesPanel", "Console", "CodeInput"]:
		var node := _in_editor(sandbox, name) as Control
		if node == null:
			await _fit_close(sandbox)
			return {}
		parts[name] = node.get_global_rect()
	await _fit_close(sandbox)
	return parts


## A clock node, from the sandbox root first, then through %ClockBar (as spec 012's checks reach it).
func _clock_node(sandbox: Node, node_name: String) -> Node:
	var node := sandbox.get_node_or_null("%" + node_name)
	if node == null:
		var bar := sandbox.get_node_or_null("%ClockBar")
		if bar != null:
			node = bar.get_node_or_null("%" + node_name)
	if node == null:
		problem("Neither the sandbox nor %%ClockBar has a node with the scene-unique name %s." % node_name)
	return node


## How much a canvas item is scaled on the window's pixels: its own and its parents' scale, the canvas transform and
## the root window's stretch.
func _screen_scale(item: CanvasItem) -> Vector2:
	return (item.get_viewport().get_final_transform() * item.get_global_transform_with_canvas()).get_scale()


func _screen_size(control: Control) -> Vector2:
	return control.size * _screen_scale(control)


## A control's rectangle in window pixels.
func _screen_rect(control: Control) -> Rect2:
	var to_screen := control.get_viewport().get_final_transform() * control.get_global_transform_with_canvas()
	return to_screen * Rect2(Vector2.ZERO, control.size)


## Opens the New File dialog, reads its size in window pixels and cancels it. Zero, with the problem reported, if it
## cannot be opened.
func _new_file_dialog_on_screen(sandbox: Node) -> Vector2:
	var dialog := _in_editor(sandbox, "NewFileDialog") as ConfirmationDialog
	if dialog == null or not _choose_new_file(sandbox):
		return Vector2.ZERO
	await _fit_settle()
	var stretch := dialog.get_parent().get_viewport().get_final_transform().get_scale()
	var size := Vector2(dialog.size) * stretch
	dialog.canceled.emit()
	return size
