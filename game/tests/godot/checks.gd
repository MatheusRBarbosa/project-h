extends SceneTree
## Base of the headless check scripts for the Godot side of the game.
##
## A check script extends this file and declares one method per check, named like the xUnit tests:
## AC<number>_<what_must_be_true>. Every such method is run once, on its own, and reports one line:
##
##   ##CHECK|<method name>|PASS|
##   ##CHECK|<method name>|FAIL|<problem> ;; <problem> ...
##
## Run a script from the repository root. The game assembly must be built first and the assets imported
## (`dotnet test` does both before it runs the scripts):
##
##   dotnet build game/ProjectH.sln
##   ./game/tools/godot.sh --headless --path game --import
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/<script>.gd
##
## The exit code is 0 when every check passed, 1 when at least one failed, 2 when the watchdog fired.
## `dotnet test game/ProjectH.sln` runs the same scripts and shows each check as one test
## (game/tests/ProjectH.Scripting.Tests/Game/).
##
## Rules for a check:
## - It is a plain function: no `await`. A script error inside a check ends that check only; with an
##   `await` in it the whole run would hang until the watchdog.
## - It builds what it needs (for example its own copy of a scene) and adds it under `root`. Everything
##   under `root` is freed after each check, so no check sees what another one left behind.
## - It looks at the game the way a player or the spec's contract does: scene-unique names, the texts on
##   screen, what a control resolves from the theme. Not at how the scene tree happens to be built.
## - Spec 010: the code editor saves the player's code in its `SaveFolder`, `user://project` by default, which
##   is the player's real save. A check that makes a code editor calls `use_own_save_folder(editor)` before
##   adding it to the tree, so the editor reads and writes a fresh, empty folder of the check's own instead.
##   The folder is deleted after the check, once the editor is gone. A code editor that enters the tree
##   without it is reported as a problem of the check.

## A run that has not finished after this long is stopped, so a broken check cannot hang the test suite.
const WATCHDOG_SECONDS := 30.0

## How far a colour channel may be from the expected one: half a step of an 8-bit channel, plus rounding.
const COLOUR_TOLERANCE := 0.003

## The scene of the code editor, the one node that saves the player's code (spec 010).
const CODE_EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"

## The sandbox stage, the main scene since spec 011. It holds %City and the code editor (%CodeEditor).
const SANDBOX_SCENE := "res://Stages/Sandbox/Sandbox.tscn"

## Spec 027: the 3D city stage, the main scene since spec 027 (D-072). It holds %City, the clock bar and the editor window.
const CITY_STAGE_SCENE := "res://Stages/City/CityStage.tscn"

## The window size every check lays its copy out at, unless it says otherwise (spec 011 B5, AC-17). Spec 029: the game now
## opens at 1920 x 1080, but checks keep laying out at 1152 x 648 (the smallest window, R5), a 16:9 window whose screen is
## DESIGN_SIZE game units drawn at 0.6, so the scaling is exercised by every check.
const DEFAULT_WINDOW_SIZE := Vector2i(1152, 648)

## Spec 029 R1, R2: the design size. In any 16:9 window the interface's area (spec 028's "screen") is this many game units.
const DESIGN_SIZE := Vector2i(1920, 1080)

var _problems: PackedStringArray = []
var _ran := 0
var _failed := 0

## The folder under the system's temporary folder that holds the save folders of this run's checks.
var _check_folders_root := ""
var _check_folder_count := 0
## The save folders made during the running check, deleted after it.
var _check_folders: Array[String] = []
## The instance ids of the code editors given a save folder of their own during the running check.
var _isolated_editors := {}


func _initialize() -> void:
	create_timer(WATCHDOG_SECONDS).timeout.connect(_on_watchdog)
	node_added.connect(_on_node_added)
	_run_all()


func _run_all() -> void:
	await process_frame

	var seen := {}
	for method: Dictionary in get_script().get_script_method_list():
		var check: String = method["name"]
		if seen.has(check) or not _is_check_name(check):
			continue
		seen[check] = true

		_problems = PackedStringArray()
		use_default_window_size()
		print("##BEGIN|%s" % check)
		call(check)
		_report(check)

		for child in root.get_children():
			child.queue_free()
		await process_frame
		# The editors are gone now (they may have saved on leaving the tree), so their folders can go too.
		_delete_check_folders()

	if _check_folders_root != "":
		# Each only when empty: another run may be using the shared parent.
		DirAccess.remove_absolute(_check_folders_root)
		DirAccess.remove_absolute(_check_folders_root.get_base_dir())
	print("##DONE|%d|%d" % [_ran, _failed])
	quit(1 if _failed > 0 else 0)


func _is_check_name(method_name: String) -> bool:
	if not method_name.begins_with("AC"):
		return false
	var underscore := method_name.find("_")
	if underscore <= 2:
		return false
	# A criterion number, optionally followed by lower-case letters for criteria added later (AC-27a).
	var number := method_name.substr(2, underscore - 2)
	var digits := number.rstrip("abcdefghijklmnopqrstuvwxyz")
	return digits != "" and digits.is_valid_int()


func _report(check: String) -> void:
	_ran += 1
	if _problems.is_empty():
		print("##CHECK|%s|PASS|" % check)
		return
	_failed += 1
	print("##CHECK|%s|FAIL|%s" % [check, " ;; ".join(_problems)])


func _on_watchdog() -> void:
	print("##ABORTED|The checks did not finish within %d seconds." % int(WATCHDOG_SECONDS))
	quit(2)


# --- The player's save (spec 010) ------------------------------------------------------------------

## Points the code editor's `SaveFolder` at a folder of the running check's own, before the editor is added to
## the tree (it reads `SaveFolder` once, when it enters the tree). With no `folder` given, a fresh empty folder is
## made. Returns the folder. Every check that adds a code editor to the tree calls this first.
## An editor without a `SaveFolder` property (before spec 010) does not save; it is let through unchanged, and
## spec 010's own checks report the missing property.
func use_own_save_folder(editor: Node, folder: String = "") -> String:
	if folder == "":
		folder = check_folder()
	if editor != null:
		if "SaveFolder" in editor:
			editor.set("SaveFolder", folder)
		_isolated_editors[editor.get_instance_id()] = true
	return folder


## Gives the root window the game's default size (1152 x 648), the size the window opens at (spec 014 R2) and that
## every "at the default window size" check uses. Headless, the root window has no size of its own (64 x 64); since
## spec 014 turned the stretch off, a control added to the root really is laid out in that window, so every check
## starts from the default size. Called before each check, and by open_sandbox.
func use_default_window_size() -> void:
	root.size = DEFAULT_WINDOW_SIZE


## Spec 011: a new copy of the sandbox, added to the scene tree at the default window size. Before it enters the
## tree, every code editor inside it gets a save folder of the check's own (`folder`, or a fresh empty one when it is
## ""), as use_own_save_folder does for an editor on its own. Null, with the problem reported, if it cannot be made.
func open_sandbox(folder: String = "") -> Control:
	if not ResourceLoader.exists(SANDBOX_SCENE):
		problem("%s does not exist." % SANDBOX_SCENE)
		return null
	var scene := load(SANDBOX_SCENE) as PackedScene
	if scene == null:
		problem("%s is not a scene." % SANDBOX_SCENE)
		return null
	var sandbox := scene.instantiate()
	if sandbox == null:
		problem("%s could not be instantiated." % SANDBOX_SCENE)
		return null
	if not sandbox is Control:
		problem("The root of %s is not a Control (it is a %s)." % [SANDBOX_SCENE, sandbox.get_class()])
		sandbox.free()
		return null
	for node in sandbox.find_children("*", "", true, false):
		if node.scene_file_path == CODE_EDITOR_SCENE:
			use_own_save_folder(node, folder)
	# Headless, the root window has no size of its own; the game's default window size is what the spec measures at.
	use_default_window_size()
	root.add_child(sandbox)
	return sandbox as Control


## Spec 027: a new copy of the City stage, added to the scene tree at the default window size. As open_sandbox, every
## code editor inside it first gets a save folder of the check's own. `before_ready`, when given, is called with the copy
## before it enters the tree (so its _Ready sees what it sets). Null, with the problem reported, if it cannot be made.
func open_city_stage(before_ready: Callable = Callable(), folder: String = "") -> Node3D:
	if not ResourceLoader.exists(CITY_STAGE_SCENE):
		problem("%s does not exist." % CITY_STAGE_SCENE)
		return null
	var scene := load(CITY_STAGE_SCENE) as PackedScene
	if scene == null:
		problem("%s is not a scene." % CITY_STAGE_SCENE)
		return null
	var stage := scene.instantiate()
	if stage == null:
		problem("%s could not be instantiated." % CITY_STAGE_SCENE)
		return null
	if not stage is Node3D:
		problem("The root of %s is not a Node3D (it is a %s)." % [CITY_STAGE_SCENE, stage.get_class()])
		stage.free()
		return null
	for node in stage.find_children("*", "", true, false):
		if node.scene_file_path == CODE_EDITOR_SCENE:
			use_own_save_folder(node, folder)
	if before_ready.is_valid():
		before_ready.call(stage)
	use_default_window_size()
	root.add_child(stage)
	return stage as Node3D


## Spec 011 W1: the code editor inside a copy of the sandbox. The window is a scene of its own, so the editor is one
## of its scene-unique names, reached through %CodeEditorWindow. Null, with the problem reported, if it is missing.
func sandbox_editor(sandbox: Node) -> Node:
	if sandbox == null:
		return null
	var window := sandbox.get_node_or_null("%CodeEditorWindow")
	if window == null:
		problem("The sandbox has no node with the scene-unique name CodeEditorWindow.")
		return null
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
	return editor


# --- Game units and window pixels (spec 029) -------------------------------------------------------

## Spec 029 R2: where a point of the 2D interface, in game units (the canvas coordinates get_global_rect and
## get_global_transform give), is drawn in the window, in window pixels: through the root window's final transform, its
## stretch. Mouse events are sent in window pixels, as real ones arrive, so a point read from a control goes through
## here first. Before spec 029 the stretch is off and this changes nothing.
func to_window(game_point: Vector2) -> Vector2:
	return root.get_final_transform() * game_point


## The other way: the game-unit point under a window pixel. This is also the viewport coordinate a Camera3D's
## project_ray_* takes, the same coordinate the game reads from a mouse event's position.
func to_game(window_point: Vector2) -> Vector2:
	return root.get_final_transform().affine_inverse() * window_point


## A distance or motion in game units, as window pixels (no translation).
func to_window_motion(game_motion: Vector2) -> Vector2:
	return root.get_final_transform().basis_xform(game_motion)


## A control's rectangle in window pixels.
func window_rect_of(control: Control) -> Rect2:
	var to_screen := root.get_final_transform() * control.get_global_transform_with_canvas()
	return to_screen * Rect2(Vector2.ZERO, control.size)


## A control's rectangle in game units (the canvas, before the stretch).
func game_rect_of(control: Control) -> Rect2:
	return control.get_global_transform_with_canvas() * Rect2(Vector2.ZERO, control.size)


# --- Run, Apply and Stop (spec 015, then spec 031) -------------------------------------------------

## Spec 031 B4 (spec 015 A1 with B4's line): the one console line a successful Apply shows, before any save failure.
const APPLIED_LINE := "Applied. main.ai runs over and over until you press Stop."

## Spec 031 B3: the one console line a successful Run shows.
const RUNNING_LINE := "Running main.ai once."

## Spec 031 B7: the line added when a Once program reaches its end.
const FINISHED_LINE := "Finished."

## Spec 031 B5: the line added by Stop.
const STOPPED_LINE := "Stopped."

## Spec 031 B2: the word of a button that stops the program running.
const STOP_WORD := "Stop"

## Spec 030 P3: one line (slot) takes 0.2 game-clock seconds; at 1x, 0.2 seconds of %ClockBar.Advance.
const SLOT_SECONDS := 0.2

## Spec 015 A2's header line of a monthly run (`March 2100`). Spec 031 B7: there are no month header lines any more;
## kept so checks can say none is shown.
const MONTH_HEADER := "^(January|February|March|April|May|June|July|August|September|October|November|December) [0-9]{4}$"

## Spec 031 B11: the sample main.ai (ProjectFiles.SampleMainSource), four lines, no final line break.
const SAMPLE_MAIN := "# Run plays main.ai once. Apply saves it and plays it over and over.\nvar name = 'world'\nprint(\"Hello, \" + name + \"!\")\nwait_month()"


## The console lines of a code editor (none when the console is empty).
func console_lines_of(editor: Node) -> Array[String]:
	var lines: Array[String] = []
	if editor == null:
		return lines
	var console := editor.get_node_or_null("%Console") as RichTextLabel
	if console == null:
		problem("The code editor has no RichTextLabel with the scene-unique name Console.")
		return lines
	var text := console.get_parsed_text()
	if text != "":
		lines.assign(text.split("\n"))
	return lines


## The Button with this scene-unique name inside the code editor (%RunButton, %ApplyButton). Null, with the problem
## reported, when there is none.
func editor_button(editor: Node, button_name: String) -> Button:
	if editor == null:
		return null
	var button := editor.get_node_or_null("%" + button_name)
	if button == null or not button is Button:
		problem("The code editor has no Button with the scene-unique name %s." % button_name)
		return null
	return button as Button


## Emits the button's `pressed`, the way a click does. False, with the problem reported, when there is no such button.
func press_editor_button(editor: Node, button_name: String) -> bool:
	var button := editor_button(editor, button_name)
	if button == null:
		return false
	button.pressed.emit()
	return true


## "press Apply", meaning: apply what is in the editor. Spec 031 B2: while an applied program plays, %ApplyButton reads
## Stop, and a press stops it (B5); so when it reads Stop it is pressed once to stop, as spec 031's checks do first, and
## then pressed again, reading Apply. False, with the problem reported, when there is no such button.
func press_apply(editor: Node) -> bool:
	var button := editor_button(editor, "ApplyButton")
	if button == null:
		return false
	if button.text == STOP_WORD:
		button.pressed.emit()
	button.pressed.emit()
	return true


## "press Run", meaning: run main.ai once (spec 031 B3). While a Run plays, %RunButton reads Stop; it is then pressed once
## to stop, and again to run. False, with the problem reported, when there is no such button.
func press_run(editor: Node) -> bool:
	var button := editor_button(editor, "RunButton")
	if button == null:
		return false
	if button.text == STOP_WORD:
		button.pressed.emit()
	button.pressed.emit()
	return true


## Presses whichever button reads Stop (spec 031 B2, B5). False when neither does (nothing was pressed).
func press_stop(editor: Node) -> bool:
	if editor == null:
		return false
	for button_name: String in ["RunButton", "ApplyButton"]:
		var button: Button = editor.get_node_or_null("%" + button_name) as Button
		if button != null and button.text == STOP_WORD:
			button.pressed.emit()
			return true
	return false


## The copy of the sandbox (made by open_sandbox) that holds `node`, or null when `node` is not inside one.
func sandbox_of(node: Node) -> Node:
	var at := node
	while at != null:
		if at.scene_file_path == SANDBOX_SCENE:
			return at
		at = at.get_parent()
	return null


## The copy of a stage, the sandbox or the City stage (open_sandbox, open_city_stage), that holds `node`, or null.
func stage_of(node: Node) -> Node:
	var at := node
	while at != null:
		if at.scene_file_path == SANDBOX_SCENE or at.scene_file_path == CITY_STAGE_SCENE:
			return at
		at = at.get_parent()
	return null


## Spec 012 / 015: "the passing of time" is %ClockBar.Advance(seconds). False, with the problem reported, when the
## sandbox has no clock bar with that method.
func advance_clock(sandbox: Node, seconds: float) -> bool:
	if sandbox == null:
		problem("Setup: there is no sandbox whose clock could be advanced (a code editor on its own has no %ClockBar).")
		return false
	var bar := sandbox.get_node_or_null("%ClockBar")
	if bar == null or not bar.has_method("Advance"):
		problem("The sandbox has no %ClockBar with a method Advance(realSeconds).")
		return false
	bar.call("Advance", seconds)
	return true


## Spec 031 ("Changes to earlier specs", spec 011): "press Run" is pressing %RunButton and advancing the clock enough
## for the program's lines (0.2 s each at 1x). Checks that saw a run's output through spec 015's "press Apply and let a
## month pass" see it this way again, since Run plays main.ai once (B3) and Apply plays it over and over (B4).
## When `program` is a String it is put in %CodeInput first (the open file). The clock is advanced a second at a time,
## up to RUN_ONCE_LIMIT_SECONDS, until %RunButton reads Run again (the program ended on its own, B2) or the console ends
## with an error line. Returns what the run printed: the console's lines after `Running main.ai once.`, without the
## `Finished.` line; a Runtime error is the last line, as it was under a month's date header. `editor` must be in a copy
## of a stage (sandbox or City stage), the places with a clock.
func run_once(editor: Node, program: Variant = null) -> Array[String]:
	if editor == null:
		return [] as Array[String]
	if program is String:
		var code := editor.get_node_or_null("%CodeInput") as CodeEdit
		if code == null:
			problem("The code editor has no CodeEdit with the scene-unique name CodeInput.")
			return [] as Array[String]
		code.text = program
	if not press_run(editor):
		return [] as Array[String]
	var stage := stage_of(editor)
	var run_button := editor_button(editor, "RunButton")
	var waited := 0.0
	while run_button.text == STOP_WORD and waited < RUN_ONCE_LIMIT_SECONDS:
		if not advance_clock(stage, 1.0):
			return [] as Array[String]
		waited += 1.0
		var last := console_lines_of(editor)
		if not last.is_empty() and RegEx.create_from_string(ERROR_LINE).search(last[-1]) != null:
			break
	if run_button.text == STOP_WORD and waited >= RUN_ONCE_LIMIT_SECONDS:
		problem("The Run did not end within %d clock seconds (%%RunButton still reads Stop)." % int(RUN_ONCE_LIMIT_SECONDS))
	return run_output(console_lines_of(editor))


## How long run_once lets a Run play before it gives up: far more than any check's program needs.
const RUN_ONCE_LIMIT_SECONDS := 600.0

## A console error line, `file:line:column: message` (spec 002, spec 008).
const ERROR_LINE := "^[^:\\s]+\\.ai:[0-9]+:[0-9]+: "


## What a Run printed: the lines after `Running main.ai once.`, without the closing `Finished.`. The problem is reported
## when the first line is not the Running line.
func run_output(lines: Array[String]) -> Array[String]:
	if lines.is_empty() or lines[0] != RUNNING_LINE:
		problem("After pressing Run, the console's first line is not `%s`: the console holds %s." % [RUNNING_LINE, lines])
		return lines
	var printed := lines.slice(1)
	if not printed.is_empty() and printed[-1] == FINISHED_LINE:
		printed.remove_at(printed.size() - 1)
	return printed


## Spec 016: the exported properties of %City that the month step computes (docs/modules.md M0, M4 to M8, M11), so they
## change whenever a month begins, applied code or not. Spec 012 AC-15 ("only time passes") and spec 015 AC-16's
## "every property of %City is unchanged (until spec 016)" no longer hold for these; every other property still does.
## HealthStaffCount is let go only when more people work than live in the city (M4) or, since spec 018, when there are
## more staff than hospital jobs (M2); the checks that use this list keep the city's workers below its people and its
## staff within its hospitals' jobs, so it is not listed.
## Spec 018 adds what M2 and M3 compute: Health demand, rooms, treatment rate, waiting time, unattended patients, and
## Population happiness.
## Spec 019 adds what M1, M9, M10 and M11 compute: Population count (people arrive or leave) and growth (next month's
## forecast), and Housing capacity, availability and demand.
const MONTH_STEP_PROPERTIES: Array[String] = [
	"CommercialCapacity", "IndustryCapacity", "HealthCapacity",
	"CommercialJobs", "IndustryJobs", "IndustryProduction", "CommercialStock",
	"CommercialRevenue", "IndustryRevenue", "EconomyTaxRevenue", "EconomyIncome", "EconomyMaintenanceCost",
	"EconomyExpenses", "EconomyBudget", "PopulationEmploymentRate", "CommercialDemand", "IndustryDemand",
	"HealthDemand", "HealthRooms", "HealthTreatmentRate", "HealthWaitingTime", "HealthUnattendedPatients",
	"PopulationHappiness",
	"PopulationCount", "PopulationGrowth", "HousingCapacity", "HousingAvailability", "HousingDemand",
]





# --- Spec 066: building variants and facing ----------------------------------------------------------
#
# Spec 066 V1, V2: houses, shops, the three workshop tiers and offices have three looks, a, b and c; variant a is the model
# a check names, b and c are the files of the same name ending in _b and _c; n = (x + 2z) mod 3 of the cell (0 to 2 for
# negative x and z too) picks a, b or c. Every other type keeps its one model. F2, F4: a cell with x even and z even faces
# -Z (yaw 180), x odd and z even +X (90), both odd +Z (0), x even and z odd -X (270); a node's yaw is the direction its
# front (+Z) points, (sin yaw, 0, cos yaw), within 1 degree. These are the spec's rules written out as the checks' oracle,
# like spec 027's Rig; the game reads them from BuildingLook.
# Every check that names a building model on a cell compares with look_model(model, cell), so the checks of earlier specs
# that name the variant-a model (HOUSE, SHOP, WORKSHOP, OFFICE, PROCESSING, HIGH_TECH) are restated by this one place.

## V1: the variant-a models of the six types with three looks.
const LOOK_VARIANT_MODELS: Array[String] = [
	"res://assets/models/buildings/building_house_small.glb",
	"res://assets/models/buildings/building_shop_small.glb",
	"res://assets/models/buildings/building_workshop_small.glb",
	"res://assets/models/buildings/building_workshop_processing.glb",
	"res://assets/models/buildings/building_workshop_hightech.glb",
	"res://assets/models/buildings/building_office.glb",
]

## Spec 053: a cell is 20 m; the centre of cell (x, z) is (20x, 0, 20z).
const LOOK_CELL_METRES := 20.0

## F4: "within 1 degree".
const LOOK_DEGREES := 1.0


## V2: 0 (a), 1 (b) or 2 (c) for a type with variants, whose variant-a model is `model`; 0 for every other model.
func look_variant(model: String, cell: Vector2i) -> int:
	if not LOOK_VARIANT_MODELS.has(model):
		return 0
	return posmod(cell.x + 2 * cell.y, 3)


## V1, V2: the model shown on `cell` for a building whose variant-a model is `model`.
func look_model(model: String, cell: Vector2i) -> String:
	var variant := look_variant(model, cell)
	if variant == 0:
		return model
	return "%s_%s.glb" % [model.get_basename(), "b" if variant == 1 else "c"]


## F2, F4: the yaw, in degrees, of everything standing on `cell`.
func look_yaw(cell: Vector2i) -> float:
	var x_odd := posmod(cell.x, 2) == 1
	var z_odd := posmod(cell.y, 2) == 1
	if not x_odd and not z_odd:
		return 180.0
	if x_odd and not z_odd:
		return 90.0
	if x_odd and z_odd:
		return 0.0
	return 270.0


## The cell whose centre is nearest to `position`.
func look_cell(position: Vector3) -> Vector2i:
	return Vector2i(roundi(position.x / LOOK_CELL_METRES), roundi(position.z / LOOK_CELL_METRES))


## Whether `node` is the model of `model`'s type for the cell it stands on (V1, V2).
func is_look(node: Node, model: String) -> bool:
	return node is Node3D and node.scene_file_path == look_model(model, look_cell((node as Node3D).global_position))


## A node's yaw about the vertical axis, in degrees from 0 to 360: the direction its front (+Z) points.
func yaw_of(node: Node3D) -> float:
	var front := node.global_transform.basis.z
	return fposmod(rad_to_deg(atan2(front.x, front.z)), 360.0)


## How far apart two angles are, in degrees, from 0 to 180.
func angle_off(a: float, b: float) -> float:
	return absf(wrapf(a - b, -180.0, 180.0))


## F4: `node` is turned `yaw` degrees about the vertical axis only (no tilt), within LOOK_DEGREES, at scale 1.
func expect_turned(node: Node3D, yaw: float, what: String) -> void:
	var basis := node.global_transform.basis
	var scale := basis.get_scale()
	expect(scale.distance_to(Vector3.ONE) <= 0.001, "%s has global scale %s, expected 1." % [what, scale])
	var tilt := rad_to_deg(basis.y.normalized().angle_to(Vector3.UP))
	expect(tilt <= LOOK_DEGREES, "%s is tilted %.2f degrees off upright; it turns about the vertical axis only." % [what, tilt])
	var actual := yaw_of(node)
	expect(angle_off(actual, yaw) <= LOOK_DEGREES, "%s has a yaw of %.2f degrees; expected %.0f (within %.0f)." % [what, actual, yaw, LOOK_DEGREES])


## F3, F4: `node` is turned to the facing of the cell it stands on, upright, at scale 1.
func expect_facing_its_street(node: Node3D, what: String) -> void:
	expect_turned(node, look_yaw(look_cell(node.global_position)), what)


## Spec 041 G2's roof height of a model: the highest point where the vertical line through its origin meets the triangles
## of its meshes; the model's top when the line meets none. Read from the scene's state, without an instance. -1, with the
## problem reported, when the model cannot be read.
func roof_height_of(model: String) -> float:
	if not ResourceLoader.exists(model):
		problem("%s does not exist." % model)
		return -1.0
	var state := (load(model) as PackedScene).get_state()
	var placed := {}
	var best := -INF
	var top := -INF
	for i in state.get_node_count():
		var path := String(state.get_node_path(i))
		var parent := String(state.get_node_path(i, true))
		var local := Transform3D.IDENTITY
		var mesh: Mesh = null
		for p in state.get_node_property_count(i):
			var property := state.get_node_property_name(i, p)
			if property == &"transform":
				local = state.get_node_property_value(i, p)
			elif property == &"mesh":
				mesh = state.get_node_property_value(i, p) as Mesh
		var to_model: Transform3D = Transform3D.IDENTITY if i == 0 else (placed.get(parent, Transform3D.IDENTITY) as Transform3D) * local
		placed[path] = to_model
		if mesh == null:
			continue
		top = maxf(top, (to_model * mesh.get_aabb()).end.y)
		var faces := mesh.get_faces()
		for f in range(0, faces.size() - 2, 3):
			var hit: Variant = Geometry3D.ray_intersects_triangle(Vector3(0, 1000, 0), Vector3.DOWN,
					to_model * faces[f], to_model * faces[f + 1], to_model * faces[f + 2])
			if hit != null and (hit as Vector3).y > best:
				best = (hit as Vector3).y
	if best == -INF and top == -INF:
		problem("%s has no mesh." % model)
		return -1.0
	return best if best != -INF else top


## A new, empty folder of the running check's own, as an absolute path, outside the player's save. Deleted
## after the check, with everything in it.
func check_folder() -> String:
	var path := check_folder_path()
	DirAccess.make_dir_recursive_absolute(path)
	return path


## Like check_folder, but the folder is not made: a path of the check's own where nothing exists yet.
func check_folder_path() -> String:
	if _check_folders_root == "":
		var temp := OS.get_temp_dir()
		if temp == "":
			temp = ProjectSettings.globalize_path("user://")
		_check_folders_root = temp.path_join("ProjectH-checks").path_join(
				"%s-%d-%d" % [get_script().resource_path.get_file().get_basename(), OS.get_process_id(), Time.get_ticks_usec()])
	_check_folder_count += 1
	var path := _check_folders_root.path_join(str(_check_folder_count))
	_check_folders.append(path)
	return path


## Spec 049 B8 (D-171): every Godot check runs with chance events off, so no check can meet a real earthquake (or any later
## event drawn by chance) whatever the stage's seed. The City node is told as it enters the tree, before its first month
## step; a check that needs an earthquake schedules one with %City.ScheduleEarthquake. Spec 049's own checks
## (spec049_natural_events.gd) fail when the City node has no SetChanceEventsOn.
func _turn_chance_events_off(node: Node) -> void:
	if node.has_method("SetChanceEventsOn"):
		node.call("SetChanceEventsOn", false)


func _on_node_added(node: Node) -> void:
	_turn_chance_events_off(node)
	if node.scene_file_path == CODE_EDITOR_SCENE and not _isolated_editors.has(node.get_instance_id()):
		problem("A code editor entered the tree without a save folder of the check's own (use_own_save_folder), so it may read and write the player's real save.")


func _delete_check_folders() -> void:
	for folder in _check_folders:
		if folder.begins_with(_check_folders_root):
			_delete_tree(folder)
	_check_folders.clear()
	_isolated_editors.clear()


func _delete_tree(path: String) -> void:
	if not DirAccess.dir_exists_absolute(path):
		if FileAccess.file_exists(path):
			DirAccess.remove_absolute(path)
		return
	var folder := DirAccess.open(path)
	if folder == null:
		return
	folder.include_hidden = true
	for file in folder.get_files():
		DirAccess.remove_absolute(path.path_join(file))
	for inner in folder.get_directories():
		_delete_tree(path.path_join(inner))
	DirAccess.remove_absolute(path)


# --- Reporting -------------------------------------------------------------------------------------

## Records one thing that is not as the criterion states. A check with no problem passes.
func problem(text: String) -> void:
	_problems.append(text.replace("\r", "\\r").replace("\n", "\\n"))


func expect(condition: bool, text: String) -> void:
	if not condition:
		problem(text)


func expect_eq(actual: Variant, expected: Variant, what: String) -> void:
	if typeof(actual) != typeof(expected) or actual != expected:
		problem("%s: expected %s, got %s." % [what, _show(expected), _show(actual)])


func _show(value: Variant) -> String:
	if value is String:
		return "\"%s\"" % value
	return str(value)


# --- Colours ---------------------------------------------------------------------------------------

## `expected` is a hex colour as the spec writes it ("#007AFF"), fully opaque unless `alpha` says otherwise.
func expect_colour(actual: Color, expected: String, what: String, alpha: float = 1.0) -> void:
	var wanted := Color(expected, alpha)
	if not _same_colour(actual, wanted):
		problem("%s: expected %s, got %s." % [what, _show_colour(wanted), _show_colour(actual)])


func _same_colour(a: Color, b: Color) -> bool:
	return (absf(a.r - b.r) <= COLOUR_TOLERANCE and absf(a.g - b.g) <= COLOUR_TOLERANCE
			and absf(a.b - b.b) <= COLOUR_TOLERANCE and absf(a.a - b.a) <= COLOUR_TOLERANCE)


func _show_colour(colour: Color) -> String:
	var text := "#" + colour.to_html(false).to_upper()
	if not is_equal_approx(colour.a, 1.0):
		text += " at %d %% opacity" % roundi(colour.a * 100.0)
	return text


# --- What a control resolves from the theme --------------------------------------------------------

## The box a control, or a window such as a menu, draws for `item`, when it is a flat box whose colour
## and corners can be read. Anything else is reported as a problem and null is returned.
func flat_box(themed: Node, item: String, what: String) -> StyleBoxFlat:
	var box: StyleBox = themed.call("get_theme_stylebox", item)
	if box is StyleBoxFlat:
		return box as StyleBoxFlat
	problem("%s: expected a flat box (StyleBoxFlat) with a fill colour and corner radius, got %s."
			% [what, box.get_class() if box != null else "nothing"])
	return null


func expect_fill(box: StyleBoxFlat, expected: String, what: String, alpha: float = 1.0) -> void:
	expect(box.draw_center, "%s: the box does not draw its fill (draw_center is off)." % what)
	expect_colour(box.bg_color, expected, "%s, fill colour" % what, alpha)


func expect_corner_radius(box: StyleBoxFlat, radius: int, what: String) -> void:
	var radii := [box.corner_radius_top_left, box.corner_radius_top_right,
			box.corner_radius_bottom_right, box.corner_radius_bottom_left]
	if radii != [radius, radius, radius, radius]:
		problem("%s: expected all four corners rounded with a %d px radius, got %s (top left, top right, bottom right, bottom left)."
				% [what, radius, radii])


func expect_no_border(box: StyleBoxFlat, what: String) -> void:
	var widths := [box.border_width_left, box.border_width_top, box.border_width_right, box.border_width_bottom]
	if widths != [0, 0, 0, 0]:
		problem("%s: expected no border, got border widths %s (left, top, right, bottom)." % [what, widths])


## A border of `width` px on all four sides, in the colour `expected` (a hex colour).
func expect_border(box: StyleBoxFlat, width: int, expected: String, what: String) -> void:
	var widths := [box.border_width_left, box.border_width_top, box.border_width_right, box.border_width_bottom]
	if widths != [width, width, width, width]:
		problem("%s: expected a %d px border on all four sides, got border widths %s (left, top, right, bottom)."
				% [what, width, widths])
	expect_colour(box.border_color, expected, "%s, border colour" % what)


## True when the box draws nothing at all.
func draws_nothing(box: StyleBox) -> bool:
	if box == null or box is StyleBoxEmpty:
		return true
	if box is StyleBoxFlat:
		var flat: StyleBoxFlat = box
		var no_fill := not flat.draw_center or is_zero_approx(flat.bg_color.a)
		var no_border := (flat.border_width_left + flat.border_width_top + flat.border_width_right
				+ flat.border_width_bottom == 0) or is_zero_approx(flat.border_color.a)
		var no_shadow := flat.shadow_size == 0 or is_zero_approx(flat.shadow_color.a)
		return no_fill and no_border and no_shadow
	return false


# --- Fonts -----------------------------------------------------------------------------------------

## A font file (a res:// path) opened straight from the file, so it does not depend on the import step.
## Null when there is no such file or it is not a font.
func open_font_file(path: String) -> FontFile:
	if not FileAccess.file_exists(path):
		return null
	var font := FontFile.new()
	if font.load_dynamic_font(path) != OK or font.get_font_name() == "":
		return null
	return font


## True when the font is upright (not italic) and static (not a variable font).
func is_static_upright(font: Font) -> bool:
	return not (font.get_font_style() & TextServer.FONT_ITALIC) and font.get_supported_variation_list().is_empty()


## The glyphs `text` is drawn with in `font`, shaped the way a control showing it in that font shapes it
## (with the font's own OpenType features).
func glyphs_of(font: Font, size: int, text: String) -> Array[int]:
	var line := TextLine.new()
	line.add_string(text, font, size)
	var glyphs: Array[int] = []
	for glyph: Dictionary in TextServerManager.get_primary_interface().shaped_text_get_glyphs(line.get_rid()):
		glyphs.append(glyph["index"])
	return glyphs


## The pairs of `pairs` that `font` joins into a ligature: a pair is joined when it is not drawn with
## the glyph of its first character followed by the glyph of its second.
func joined_pairs(font: Font, size: int, pairs: Array[String]) -> Array[String]:
	var joined: Array[String] = []
	for pair in pairs:
		if glyphs_of(font, size, pair) != glyphs_of(font, size, pair[0]) + glyphs_of(font, size, pair[1]):
			joined.append(pair)
	return joined


# --- Project settings ------------------------------------------------------------------------------

## A project setting that names a resource, as a res:// path even when it is stored as a uid://.
func resource_setting(setting: String) -> String:
	var value := str(ProjectSettings.get_setting(setting, ""))
	if value.begins_with("uid://"):
		var id := ResourceUID.text_to_id(value)
		if ResourceUID.has_id(id):
			return ResourceUID.get_id_path(id)
	return value
