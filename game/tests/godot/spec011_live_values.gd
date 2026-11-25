extends "res://tests/godot/spec011_sandbox_and_editor_window.gd"
## Spec 011: what only happens as time passes, added in the verify pass.
##
## B4 says the boxes show the city's current values "on their own every 0.5 seconds while the game runs, with the
## editor shown or hidden". K4 said that "text typed just before hiding is still saved about 1 second after typing
## stopped"; spec 015 A4 replaced that: only a successful Apply saves, so typing and waiting writes nothing (spec 015
## AC-29, a [Look] part a script can see when it really waits). The checks of spec011_sandbox_and_editor_window.gd cannot wait, so these were only a person's check
## (AC-13, AC-25). Here the game really runs for a while: each check below lets the scene tree run frames (a
## SceneTreeTimer, so the time is the game's process time, the same time the game's own refresh and autosave count)
## and then looks at the screen and the disk the way a player would.
##
## This script does not run the checks of the script it extends: it reuses its helpers only. Its own run
## (`_run_all` below) runs the timed checks one after the other and reports them in the usual ##CHECK lines.
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec011_live_values.gd

## B4: a refresh happens every 0.5 s; AC-13 says "within about one second".
const REFRESH_WAIT := 1.0
## Spec 010's autosave wrote about 1 s after typing stopped; spec 015 A4 removed it. Waiting 2 s shows nothing is written.
const SAVE_WAIT := 2.0

const TIMED_CHECKS: Array[String] = [
	"AC13_B4_the_boxes_refresh_on_their_own_with_the_editor_shown",
	"AC13_B4_the_boxes_refresh_on_their_own_with_the_editor_hidden",
	"AC25_K4_A4_text_typed_just_before_hiding_is_not_written_while_the_game_runs",
]


func _run_all() -> void:
	await process_frame
	for check in TIMED_CHECKS:
		_problems = PackedStringArray()
		print("##BEGIN|%s" % check)
		await call(check)
		_report(check)
		for child in root.get_children():
			child.queue_free()
		await process_frame
		_delete_check_folders()

	if _check_folders_root != "":
		DirAccess.remove_absolute(_check_folders_root)
		DirAccess.remove_absolute(_check_folders_root.get_base_dir())
	print("##DONE|%d|%d" % [_ran, _failed])
	quit(1 if _failed > 0 else 0)


## AC-13 step 2, as B4 states it: a value changed on %City shows in its box within about a second, without pressing
## anything and without any call to Refresh(), while the editor is shown.
func AC13_B4_the_boxes_refresh_on_their_own_with_the_editor_shown() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	var window := _window(sandbox)
	if city == null or window == null:
		return
	if not window.visible:
		problem("Setup: %CodeEditorWindow is not shown at launch.")
		return
	_set_on(city, "HousingBuildingCount", 7)
	await create_timer(REFRESH_WAIT).timeout
	expect_eq(_box_value(sandbox, "Housing", "building_count"), "7",
			"Housing box: the value next to building_count %.1f s after setting HousingBuildingCount = 7, editor shown, nothing pressed" % REFRESH_WAIT)


## The same with the editor hidden by Ctrl+Tab.
func AC13_B4_the_boxes_refresh_on_their_own_with_the_editor_hidden() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	var window := _window(sandbox)
	if city == null or window == null:
		return
	_ctrl_tab(sandbox)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	_set_on(city, "HousingBuildingCount", 7)
	await create_timer(REFRESH_WAIT).timeout
	expect_eq(_box_value(sandbox, "Housing", "building_count"), "7",
			"Housing box: the value next to building_count %.1f s after setting HousingBuildingCount = 7, editor hidden, nothing pressed" % REFRESH_WAIT)


## AC-25 step 1, as spec 015 A4 changed it: type a character in main.ai and press Ctrl+Tab at once; with the window
## hidden and the sandbox still running for about 2 seconds, nothing is written to the save folder (no autosave).
func AC25_K4_A4_text_typed_just_before_hiding_is_not_written_while_the_game_runs() -> void:
	var folder := check_folder()
	var sandbox := open_sandbox(folder)
	var code := _code_input(sandbox)
	var window := _window(sandbox)
	if code == null or window == null:
		return
	code.grab_focus()
	var before := code.text
	_key(sandbox, KEY_X, "x")
	if code.text == before:
		problem("Setup: typing x into the focused %CodeInput did not change its text.")
		return
	_ctrl_tab(sandbox)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	await create_timer(SAVE_WAIT).timeout
	expect(window.is_inside_tree() and not window.visible,
			"Setup: the window was not still hidden, in the running sandbox, when the folder was read.")
	var entries := DirAccess.get_files_at(folder) if DirAccess.dir_exists_absolute(folder) else PackedStringArray()
	expect(entries.is_empty(),
			"%.1f s after typing x and hiding the window (nothing applied), the save folder holds %s; only a successful Apply writes (spec 015 A4)."
			% [SAVE_WAIT, entries])
