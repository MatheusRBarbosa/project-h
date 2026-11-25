extends "res://tests/godot/checks.gd"
## Spec 031 - Run, Apply and Stop in the Files card: the game runs main.ai through the program runner.
##
## [Scriptable]: AC-1 to AC-15 and AC-17 to AC-19. AC-16 is xUnit (Simulation/SampleProgramTests.cs), AC-21 is spec 027
## AC-8's tests, AC-22 is RunApplyStopFilesTests (a file search), AC-23 is every earlier check as changed by this spec.
## Checks named AC<n>_B<k>_... check a sentence of rule B<k> that the criterion does not spell out, under the criterion
## closest to it.
##
## As the spec says:
## - every check uses a fresh copy of the City stage (open_city_stage) with its own empty save folder, unless it says
##   otherwise; the sample is then applied at launch, so each check first presses Stop (%ApplyButton, reading Stop),
##   unless it says otherwise (_fresh below);
## - %City gets a budget of 100000;
## - time passes through %ClockBar.Advance(realSeconds), at 1x unless stated; "press" is emitting the button's `pressed`;
##   keys are pushed into the stage's viewport the way a key press arrives;
## - "console lines" are the console's lines in order (console_lines_of in checks.gd).
##
## The runner's Mode is read from %CodeEditor.RunnerMode, the string "None", "Once" or "Always" the contract added
## after RED for the checks (a ProgramRunner cannot be read from GDScript); every check of the words also checks it
## (_expect_state). That the editor exposes `Runner` is checked by a file search (RunApplyStopFilesTests).
## AC-11 subscribes to %ClockBar's Ticked and MonthBegan, Godot signals since the amended B6.
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec031_run_apply_stop_buttons.gd

const BUDGET := 100000.0

## The design size of spec 029, the size AC-1 lays the stage out at.
const FULL_HD := Vector2i(1920, 1080)

## Spec 003's look values (AC-19).
const ACCENT := "#007AFF"
const ACCENT_HOVER := "#3395FF"
const ACCENT_PRESSED := "#0062CC"
const ON_ACCENT := "#FFFFFF"
const BUTTON_RADIUS := 6

## Rectangles are compared within this many game units.
const PX := 0.5

## AC-11: event times are compared within this.
const TIME_TOLERANCE := 1e-9

## AC-12's program.
const AC12_CODE := "import Housing\nwhile true:\n    Housing.expand()\n    print(Housing.building_count)\n    wait_month()"

## AC-10's program: ten print lines, 1 to 10.
const TEN_PRINTS := "print(1)\nprint(2)\nprint(3)\nprint(4)\nprint(5)\nprint(6)\nprint(7)\nprint(8)\nprint(9)\nprint(10)"

## AC-18's program.
const COUNTING_LOOP := "var i = 0\nwhile true:\n    i = i + 1\n    print(i)"

## A Run that keeps printing, for the checks that need a program playing for a while.
const TICKING_LOOP := "while true:\n    print(\"tick\")"


# --- AC-1: where the buttons are (B1) -----------------------------------------------------------------

func AC1_RunButton_and_ApplyButton_are_Buttons_in_FilesPanel_on_the_title_row_right_of_the_title_Run_first() -> void:
	var stage := _open()
	var editor := _editor(stage)
	var run := editor_button(editor, "RunButton")
	var apply := editor_button(editor, "ApplyButton")
	var files := _unique(editor, "FilesPanel") as Control
	var title := _unique(editor, "FilesTitle") as Control
	if run == null or apply == null or files == null or title == null:
		return
	_settle(stage)
	expect(files.is_ancestor_of(run), "%RunButton is not inside %FilesPanel.")
	expect(files.is_ancestor_of(apply), "%ApplyButton is not inside %FilesPanel.")
	var title_rect := game_rect_of(title)
	for button: Button in [run, apply]:
		var rect := game_rect_of(button)
		expect(rect.position.y < title_rect.end.y and title_rect.position.y < rect.end.y,
				"%%%s (at %s) is not on the same row as %%FilesTitle (at %s): their heights do not overlap." % [button.name, rect, title_rect])
		expect(rect.position.x >= title_rect.end.x - PX,
				"%%%s (at %s) is not to the right of %%FilesTitle (at %s)." % [button.name, rect, title_rect])
	expect(game_rect_of(run).end.x <= game_rect_of(apply).position.x + PX,
			"%%RunButton (at %s) is not left of %%ApplyButton (at %s)." % [game_rect_of(run), game_rect_of(apply)])


func AC1_the_code_bar_holds_no_Button() -> void:
	var editor := _editor(_open())
	var tab := _unique(editor, "FileTab")
	if tab == null:
		return
	var bar := tab.get_parent()
	var found: Array[String] = []
	for node in bar.find_children("*", "Button", true, false):
		found.append("%s (%s)" % [bar.get_path_to(node), (node as Button).text])
	expect(found.is_empty(), "The code bar (the parent of %%FileTab) still holds Buttons: %s." % [found])


func AC1_both_buttons_have_the_Accent_look_of_spec_003_AC19() -> void:
	var editor := _editor(_open())
	for button_name: String in ["RunButton", "ApplyButton"]:
		var button := editor_button(editor, button_name)
		if button == null:
			continue
		var what := "%" + button_name
		for state: Array in [["normal", ACCENT], ["hover", ACCENT_HOVER], ["pressed", ACCENT_PRESSED]]:
			var box := flat_box(button, state[0], "%s, %s" % [what, state[0]])
			if box != null:
				expect_fill(box, state[1], "%s, %s" % [what, state[0]])
				expect_corner_radius(box, BUTTON_RADIUS, "%s, %s" % [what, state[0]])
				expect_no_border(box, "%s, %s" % [what, state[0]])
		for colour in ["font_color", "font_hover_color", "font_pressed_color"]:
			expect_colour(button.get_theme_color(colour), ON_ACCENT, "%s, %s" % [what, colour])
		expect(button.focus_mode == Control.FOCUS_NONE or draws_nothing(button.get_theme_stylebox("focus")),
				"%s can take keyboard focus and draws an outline when it has it." % what)


func AC1_at_1920_by_1080_neither_button_overlaps_FilesTitle_and_both_lie_inside_FilesPanel() -> void:
	var stage := _open()
	var editor := _editor(stage)
	var run := editor_button(editor, "RunButton")
	var apply := editor_button(editor, "ApplyButton")
	var files := _unique(editor, "FilesPanel") as Control
	var title := _unique(editor, "FilesTitle") as Control
	if run == null or apply == null or files == null or title == null:
		return
	root.size = FULL_HD
	_settle(stage)
	var panel_rect := game_rect_of(files).grow(PX)
	var title_rect := game_rect_of(title)
	for button: Button in [run, apply]:
		var rect := game_rect_of(button)
		expect(not rect.grow(-PX).intersects(title_rect),
				"At 1920 x 1080, %%%s (at %s) overlaps %%FilesTitle (at %s)." % [button.name, rect, title_rect])
		expect(panel_rect.encloses(rect),
				"At 1920 x 1080, %%%s (at %s) does not lie inside %%FilesPanel (at %s)." % [button.name, rect, game_rect_of(files)])
	expect(not game_rect_of(run).grow(-PX).intersects(game_rect_of(apply)),
			"At 1920 x 1080, %%RunButton (at %s) and %%ApplyButton (at %s) overlap." % [game_rect_of(run), game_rect_of(apply)])


## B1: "Both always act on main.ai, whichever file is open."
func AC1_B1_with_a_class_file_open_Run_and_Apply_act_on_main_ai() -> void:
	var folder := check_folder()
	var stage := _fresh(folder)
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(\"from main\")"
	if not _create(editor, "bus"):
		return
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, 2 * SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "from main", FINISHED_LINE] as Array[String],
			"Console lines after pressing Run with Bus.ai open and %ClockBar.Advance(0.4)")
	if not press_editor_button(editor, "ApplyButton"):
		return
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [APPLIED_LINE, "from main"] as Array[String],
			"Console lines after pressing Apply with Bus.ai open and %ClockBar.Advance(0.2)")
	_expect_file(folder, "main.ai", "print(\"from main\")", "after Apply with Bus.ai open")


# --- AC-2: the words follow the mode (B2) ---------------------------------------------------------------

func AC2_the_words_follow_the_mode() -> void:
	var stage := _open()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	_expect_state(editor, "Run / Stop", "The words at launch, with the sample applied (B9)")
	if not press_editor_button(editor, "ApplyButton"):
		return
	_expect_state(editor, "Run / Apply", "The words after pressing %ApplyButton (reading Stop)")
	var before := console_lines_of(editor)
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), before, "Console lines after %ClockBar.Advance(1) with Mode None: nothing runs")
	code.text = "print(1)"
	if not press_editor_button(editor, "RunButton"):
		return
	_expect_state(editor, "Stop / Apply", "The words after setting main.ai to print(1) and pressing %RunButton")
	advance_clock(stage, 2 * SLOT_SECONDS)
	_expect_state(editor, "Run / Apply", "The words after %ClockBar.Advance(0.4) (the line, then the end)")


# --- AC-3 to AC-9: Run, Apply, Stop -----------------------------------------------------------------------

func AC3_Run_plays_main_ai_once_line_by_line_then_Finished() -> void:
	_ac3(_fresh())


## AC-3 on a fresh stage whose sample is stopped. Returns the editor, or null when a part is missing.
func _ac3(stage: Node) -> Node:
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return null
	code.text = "print(\"a\")\nprint(\"b\")"
	if not press_editor_button(editor, "RunButton"):
		return null
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines right after pressing Run")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "a"] as Array[String], "Console lines after %ClockBar.Advance(0.2)")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "a", "b"] as Array[String], "Console lines after another %ClockBar.Advance(0.2)")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "a", "b", FINISHED_LINE] as Array[String],
			"Console lines after a third %ClockBar.Advance(0.2)")
	advance_clock(stage, 10.0)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "a", "b", FINISHED_LINE] as Array[String],
			"Console lines after %ClockBar.Advance(10): nothing is added")
	return editor


func AC4_Run_plays_unsaved_edits_with_their_imports_and_saves_nothing() -> void:
	var folder := check_folder()
	var stage := _fresh(folder)
	var editor := _ac3(stage)
	if editor == null:
		return
	expect(not FileAccess.file_exists(folder.path_join("main.ai")) or FileAccess.get_file_as_string(folder.path_join("main.ai")) != "print(\"a\")\nprint(\"b\")",
			"After AC-3's Run, the save folder holds main.ai with print(\"a\"): Run saved (B3: nothing is saved).")
	var code := _code(editor)
	if not _create(editor, "bus"):
		return
	code.text = _new_class_source("Bus")
	if not _open_file(editor, "main.ai"):
		return
	code.text = "import Bus\nprint(Bus.add(2))"
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, 1.0)
	var lines := console_lines_of(editor)
	expect(lines.has("2"), "Console lines after Run of import Bus / print(Bus.add(2)) and %%ClockBar.Advance(1): expected them to include 2, got %s." % [lines])
	expect(not FileAccess.file_exists(folder.path_join("Bus.ai")), "After the Run, the save folder holds Bus.ai: Run saved (B3: nothing is saved).")
	expect(not FileAccess.file_exists(folder.path_join("main.ai")), "After the Run, the save folder holds main.ai: Run saved (B3: nothing is saved).")


func AC5_Apply_plays_main_ai_over_and_over_and_saves_it() -> void:
	var folder := check_folder()
	_ac5(_fresh(folder), folder)


## AC-5 on a fresh stage whose sample is stopped, saving in `folder`. Returns [stage, editor], or [] when a part is missing.
func _ac5(stage: Node, folder: String) -> Array:
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return []
	code.text = "print(\"x\")"
	if not press_editor_button(editor, "ApplyButton"):
		return []
	expect_eq(console_lines_of(editor), [APPLIED_LINE] as Array[String], "Console lines right after pressing Apply")
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), [APPLIED_LINE, "x", "x", "x"] as Array[String],
			"Console lines after %ClockBar.Advance(1) (print, end, print, end, print)")
	_expect_state(editor, "Run / Stop", "The words after Apply (Mode Always)")
	_expect_file(folder, "main.ai", "print(\"x\")", "after Apply")
	return [stage, editor]


func AC6_Stop_ends_the_applied_program_and_keeps_it_saved() -> void:
	var folder := check_folder()
	var setup := _ac5(_fresh(folder), folder)
	if setup.is_empty():
		return
	var stage: Node = setup[0]
	var editor: Node = setup[1]
	expect_eq(editor_button(editor, "ApplyButton").text, STOP_WORD, "Setup: %ApplyButton.text after AC-5")
	press_editor_button(editor, "ApplyButton")
	var lines := console_lines_of(editor)
	expect(not lines.is_empty() and lines[-1] == STOPPED_LINE, "The last console line after pressing Stop: expected `Stopped.`, got %s." % [lines])
	_expect_state(editor, "Run / Apply", "The words after Stop (Mode None)")
	advance_clock(stage, 5.0)
	expect_eq(console_lines_of(editor), lines, "Console lines after Stop and %ClockBar.Advance(5): nothing is added")
	_expect_file(folder, "main.ai", "print(\"x\")", "after Stop")


## B5: "The code stays saved as it was. At the next launch the saved code is applied again (B9), even when it was stopped."
func AC6_B5_after_Stop_the_next_launch_applies_the_saved_code_again() -> void:
	var folder := check_folder()
	var setup := _ac5(_fresh(folder), folder)
	if setup.is_empty():
		return
	var stage: Node = setup[0]
	var editor: Node = setup[1]
	press_editor_button(editor, "ApplyButton")
	stage.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	stage.get_parent().remove_child(stage)
	stage.free()
	var again := _open(folder)
	var next := _editor(again)
	if next == null:
		return
	_expect_state(next, "Run / Stop", "The words at the next launch on the same folder")
	advance_clock(again, SLOT_SECONDS)
	expect_eq(console_lines_of(next), ["x"] as Array[String], "Console lines at the next launch after %ClockBar.Advance(0.2)")


## Added at VERIFY. B2, B5: "A button reading `Stop` stops the program", here %RunButton while a Run plays. AC-6 presses
## only %ApplyButton reading Stop.
func AC6_B5_pressing_RunButton_reading_Stop_stops_the_Run() -> void:
	var folder := check_folder()
	var stage := _fresh(folder)
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = TICKING_LOOP
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, 2 * SLOT_SECONDS)
	_expect_state(editor, "Stop / Apply", "Setup: the words while the Run plays")
	var lines := console_lines_of(editor)
	press_editor_button(editor, "RunButton")
	_expect_added(editor, lines, [STOPPED_LINE], "After pressing %RunButton reading Stop")
	_expect_state(editor, "Run / Apply", "The words after pressing %RunButton reading Stop (Mode None)")
	lines = console_lines_of(editor)
	advance_clock(stage, 1.0)
	_expect_added(editor, lines, [], "After the Stop and %ClockBar.Advance(1)")
	expect_eq(_entries_in(folder), [] as Array[String], "Files in the save folder after a Run and its Stop (B3: Run saves nothing)")


func AC7_Run_replaces_an_applied_program_which_does_not_come_back() -> void:
	var folder := check_folder()
	var stage := _fresh(folder)
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(\"A\")"
	if not press_editor_button(editor, "ApplyButton"):
		return
	advance_clock(stage, SLOT_SECONDS)
	code.text = "print(\"B\")"
	if not press_editor_button(editor, "RunButton"):
		return
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines right after pressing Run")
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "B", FINISHED_LINE] as Array[String],
			"Console lines after %ClockBar.Advance(1): B, Finished., and no A")
	_expect_state(editor, "Run / Apply", "The words once the Run ended (Mode None)")
	_expect_file(folder, "main.ai", "print(\"A\")", "after the Run")


func AC8_a_failed_Run_or_Apply_shows_the_error_and_what_was_running_goes_on() -> void:
	var folder := check_folder()
	var stage := _fresh(folder)
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(\"A\")"
	if not press_editor_button(editor, "ApplyButton"):
		return
	code.text = "if 1 > 0"
	if not press_editor_button(editor, "RunButton"):
		return
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("main.ai:1:"),
			"Console after pressing Run with `if 1 > 0`: expected one line starting with main.ai:1:, got %s." % [lines])
	_expect_state(editor, "Run / Stop", "The words after the failed Run (Mode still Always)")
	advance_clock(stage, SLOT_SECONDS)
	_expect_added(editor, lines, ["A"], "After the failed Run and %ClockBar.Advance(0.2)")

	press_editor_button(editor, "ApplyButton")
	_expect_state(editor, "Run / Apply", "The words after pressing %ApplyButton (reading Stop): it stops")
	press_editor_button(editor, "ApplyButton")
	lines = console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("main.ai:1:"),
			"Console after pressing Apply with `if 1 > 0`: expected one line starting with main.ai:1:, got %s." % [lines])
	_expect_state(editor, "Run / Apply", "The words after the failed Apply (Mode None)")
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), lines, "Console lines after the failed Apply and %ClockBar.Advance(1): nothing runs")
	_expect_file(folder, "main.ai", "print(\"A\")", "after the failed Apply")


## B4: "When it fails, the console shows the error, nothing is saved, and whatever was running goes on", here a Run.
func AC8_B4_a_failed_Apply_while_a_Run_plays_leaves_it_playing_and_saves_nothing() -> void:
	var folder := check_folder()
	var stage := _fresh(folder)
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = TICKING_LOOP
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, 2 * SLOT_SECONDS)
	code.text = "if 1 > 0"
	press_editor_button(editor, "ApplyButton")
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("main.ai:1:"),
			"Console after pressing Apply with `if 1 > 0` while a Run plays: expected one line starting with main.ai:1:, got %s." % [lines])
	_expect_state(editor, "Stop / Apply", "The words after the failed Apply (the Run goes on, Mode Once)")
	advance_clock(stage, 2 * SLOT_SECONDS)
	_expect_added(editor, lines, ["tick"], "After %ClockBar.Advance(0.4): the Run goes on")
	expect_eq(_entries_in(folder), [] as Array[String], "Files in the save folder after the failed Apply")


func AC9_a_Runtime_error_ends_a_Run_with_no_Finished_line() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(1)\nprint(1 / 0)"
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, 1.0)
	var lines := console_lines_of(editor)
	expect(lines.size() == 3 and lines[0] == RUNNING_LINE and lines[1] == "1" and lines[2].begins_with("main.ai:2:"),
			"Console after Run of print(1) / print(1 / 0) and %%ClockBar.Advance(1): expected `%s`, `1`, then one line starting with main.ai:2: and no Finished.; got %s."
			% [RUNNING_LINE, lines])
	_expect_state(editor, "Run / Apply", "The words after the Runtime error ended the Run (B2: the mode is None)")


func AC9_after_a_Runtime_error_an_applied_program_starts_again() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(1)\nprint(1 / 0)"
	if not press_editor_button(editor, "ApplyButton"):
		return
	advance_clock(stage, 4 * SLOT_SECONDS)
	var lines := console_lines_of(editor)
	expect(lines.size() == 5 and lines[0] == APPLIED_LINE and lines[1] == "1" and lines[2].begins_with("main.ai:2:")
			and lines[3] == "1" and lines[4].begins_with("main.ai:2:"),
			"Console after Apply of print(1) / print(1 / 0) and %%ClockBar.Advance(0.8): expected the Applied line, then 1, the error, 1, the error; got %s."
			% [lines])
	_expect_state(editor, "Run / Stop", "The words after the errors (Mode still Always)")


# --- AC-10 to AC-13: time (B6) ----------------------------------------------------------------------------

func AC10_lines_follow_the_clock_speed_and_stop_while_paused() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var speed_up := _clock_part(stage, "SpeedUpButton") as Button
	var slow_down := _clock_part(stage, "SlowDownButton") as Button
	var pause := _clock_part(stage, "PauseButton") as Button
	if code == null or speed_up == null or slow_down == null or pause == null:
		return
	code.text = TEN_PRINTS
	if not press_editor_button(editor, "RunButton"):
		return
	var lines := console_lines_of(editor)
	advance_clock(stage, 0.2)
	_expect_added(editor, lines, ["1"], "At 1x, %ClockBar.Advance(0.2)")
	speed_up.pressed.emit()
	speed_up.pressed.emit()
	lines = console_lines_of(editor)
	advance_clock(stage, 0.05)
	_expect_added(editor, lines, ["2"], "At 4x, %ClockBar.Advance(0.05)")
	lines = console_lines_of(editor)
	advance_clock(stage, 0.1)
	_expect_added(editor, lines, ["3", "4"], "At 4x, %ClockBar.Advance(0.1)")
	pause.pressed.emit()
	lines = console_lines_of(editor)
	advance_clock(stage, 10.0)
	_expect_added(editor, lines, [], "Paused, %ClockBar.Advance(10)")
	pause.pressed.emit()
	for i in 3:
		slow_down.pressed.emit()
	lines = console_lines_of(editor)
	advance_clock(stage, 0.2)
	_expect_added(editor, lines, [], "At 0.5x, %ClockBar.Advance(0.2)")
	advance_clock(stage, 0.2)
	_expect_added(editor, lines, ["5"], "At 0.5x, another %ClockBar.Advance(0.2)")


func AC11_Ticked_and_MonthBegan_are_raised_in_time_order() -> void:
	var stage := _open()
	var bar := _unique(stage, "ClockBar")
	var events: Variant = _record(bar)
	if events == null:
		return
	advance_clock(stage, 9.0)
	advance_clock(stage, 2.0)
	_expect_events(events, [["Ticked", 9.0], ["Ticked", 1.0], ["MonthBegan", "February 2100"], ["Ticked", 1.0]],
			"After %ClockBar.Advance(9) then Advance(2) from the clock's start at 1x")
	events.clear()
	var pause := _clock_part(stage, "PauseButton") as Button
	if pause == null:
		return
	pause.pressed.emit()
	advance_clock(stage, 5.0)
	_expect_events(events, [], "With the clock paused, after %ClockBar.Advance(5)")


## B6: "and so on for several months, in date order."
func AC11_B6_an_Advance_over_several_months_interleaves_Ticked_and_MonthBegan_in_date_order() -> void:
	var stage := _open()
	var events: Variant = _record(_unique(stage, "ClockBar"))
	if events == null:
		return
	advance_clock(stage, 25.0)
	_expect_events(events, [["Ticked", 10.0], ["MonthBegan", "February 2100"], ["Ticked", 10.0], ["MonthBegan", "March 2100"],
			["Ticked", 5.0]], "After %ClockBar.Advance(25) from the clock's start at 1x")


## B6: Ticked carries "the clock time that passed: real seconds x speed".
func AC11_B6_Ticked_carries_the_clock_time_real_seconds_times_the_speed() -> void:
	var stage := _open()
	var events: Variant = _record(_unique(stage, "ClockBar"))
	var speed_up := _clock_part(stage, "SpeedUpButton") as Button
	var slow_down := _clock_part(stage, "SlowDownButton") as Button
	if events == null or speed_up == null or slow_down == null:
		return
	speed_up.pressed.emit()
	speed_up.pressed.emit()
	advance_clock(stage, 1.0)
	_expect_events(events, [["Ticked", 4.0]], "At 4x, after %ClockBar.Advance(1)")
	events.clear()
	for i in 3:
		slow_down.pressed.emit()
	advance_clock(stage, 1.0)
	_expect_events(events, [["Ticked", 0.5]], "At 0.5x, after %ClockBar.Advance(1)")


## B6 (amended): "Because Ticked is split at month starts, one Ticked never carries more than one month of clock time (10
## clock seconds, 50 slots)." A long frame at 4x: Advance(30) is 120 clock seconds from the clock's start, twelve months.
## The last month begins exactly at the end of the Advance, so (B6, amended after RED) no Ticked(0) follows it: the events
## are twelve pairs Ticked(10), MonthBegan, and nothing else.
func AC11_B6_one_Ticked_never_carries_more_than_one_month_of_clock_time() -> void:
	var stage := _open()
	var events: Variant = _record(_unique(stage, "ClockBar"))
	var speed_up := _clock_part(stage, "SpeedUpButton") as Button
	if events == null or speed_up == null:
		return
	speed_up.pressed.emit()
	speed_up.pressed.emit()
	advance_clock(stage, 30.0)
	var total := 0.0
	var months: Array[String] = []
	for event: Array in events:
		if event[0] == "Ticked":
			var seconds := float(event[1])
			total += seconds
			expect(seconds <= 10.0 + TIME_TOLERANCE, "A Ticked carried %s clock seconds, more than one month (10)." % seconds)
		else:
			months.append(str(event[1]))
	expect(absf(total - 120.0) <= 1e-6, "The Ticked events of %%ClockBar.Advance(30) at 4x add up to %s clock seconds, not 120." % total)
	expect_eq(months, ["February 2100", "March 2100", "April 2100", "May 2100", "June 2100", "July 2100", "August 2100",
			"September 2100", "October 2100", "November 2100", "December 2100", "January 2101"] as Array[String],
			"The MonthBegan dates raised by %ClockBar.Advance(30) at 4x, in order")
	var expected := []
	for month in months.size():
		expected.append(["Ticked", 10.0])
		expected.append(["MonthBegan", months[month]])
	_expect_events(events, expected, "%ClockBar.Advance(30) at 4x: each Ticked(10) then its MonthBegan, and no Ticked(0) at the end")


## B6 (amended after RED): "Ticked is never raised with 0. An Advance that ends exactly at a month's start raises Ticked
## for the time before it and then MonthBegan, with no Ticked(0) after. Advance(0) raises nothing, paused or not."
func AC11_B6_Ticked_is_never_raised_with_0() -> void:
	var stage := _open()
	var events: Variant = _record(_unique(stage, "ClockBar"))
	var pause := _clock_part(stage, "PauseButton") as Button
	if events == null or pause == null:
		return
	advance_clock(stage, 10.0)
	_expect_events(events, [["Ticked", 10.0], ["MonthBegan", "February 2100"]],
			"%ClockBar.Advance(10) from the clock's start, ending exactly at February's start")
	events.clear()
	advance_clock(stage, 0.0)
	_expect_events(events, [], "%ClockBar.Advance(0), not paused")
	pause.pressed.emit()
	advance_clock(stage, 0.0)
	_expect_events(events, [], "%ClockBar.Advance(0), paused")


func AC12_wait_month_waits_for_the_month_and_goes_on_after_it() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var city := _unique(stage, "City")
	if code == null or city == null:
		return
	var n: int = city.get("HousingBuildingCount")
	code.text = AC12_CODE
	if not press_editor_button(editor, "ApplyButton"):
		return
	advance_clock(stage, 1.0)
	expect_eq(city.get("HousingBuildingCount"), n + 1, "%%City.HousingBuildingCount after %%ClockBar.Advance(1) (it was %d)" % n)
	advance_clock(stage, 8.5)
	expect_eq(city.get("HousingBuildingCount"), n + 1, "%City.HousingBuildingCount after a further %ClockBar.Advance(8.5), still in January")
	advance_clock(stage, 1.5)
	expect_eq(city.get("HousingBuildingCount"), n + 2,
			"%City.HousingBuildingCount after %ClockBar.Advance(1.5), which crosses into February 0.5 s in")
	var lines := console_lines_of(editor)
	expect(not lines.is_empty() and lines[-1] == str(n + 2),
			"The console's last line after the Advance into February: expected %d, got %s." % [n + 2, lines])


func AC13_months_that_begin_add_no_line_to_the_console() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(\"tick\")"
	if not press_editor_button(editor, "ApplyButton"):
		return
	advance_clock(stage, 3 * SLOT_SECONDS)
	press_editor_button(editor, "ApplyButton")
	var lines := console_lines_of(editor)
	advance_clock(stage, 30.0)
	expect_eq(console_lines_of(editor), lines, "Console lines after Stop and %ClockBar.Advance(30) (three months)")
	var header := RegEx.create_from_string(MONTH_HEADER)
	for line in console_lines_of(editor):
		expect(header.search(line) == null, "The console shows a date header line: \"%s\"." % line)


# --- AC-14: launch (B9) -----------------------------------------------------------------------------------

func AC14_launch_applies_the_saved_code_silently_and_writes_nothing() -> void:
	var folder := check_folder()
	_write(folder, "main.ai", "print(\"boot\")")
	var stage := _open(folder)
	var editor := _editor(stage)
	if editor == null:
		return
	expect_eq(console_lines_of(editor), [] as Array[String], "Console lines at launch")
	_expect_state(editor, "Run / Stop", "The words at launch (Mode Always)")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), ["boot"] as Array[String], "Console lines after %ClockBar.Advance(0.2)")
	expect_eq(_entries_in(folder), ["main.ai"] as Array[String], "Files in the save folder after launch")
	_expect_file(folder, "main.ai", "print(\"boot\")", "after launch")


func AC14_launch_with_a_failing_check_shows_the_error_and_runs_nothing() -> void:
	var folder := check_folder()
	_write(folder, "main.ai", "if 1 > 0")
	var stage := _open(folder)
	var editor := _editor(stage)
	if editor == null:
		return
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("main.ai:1:"),
			"Console at launch with main.ai = `if 1 > 0`: expected one line starting with main.ai:1:, got %s." % [lines])
	_expect_state(editor, "Run / Apply", "The words at launch after the failed check (Mode None)")
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), lines, "Console lines after %ClockBar.Advance(1): nothing runs")


# --- AC-15: keys (B10) ------------------------------------------------------------------------------------

func AC15_F5_in_the_code_area_runs_main_ai_once() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(5)"
	code.grab_focus()
	_key(stage, KEY_F5)
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines after F5 in %CodeInput")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "5"] as Array[String], "Console lines after F5 and %ClockBar.Advance(0.2)")


func AC15_shift_F5_stops_the_program() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = TICKING_LOOP
	code.grab_focus()
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, 2 * SLOT_SECONDS)
	var lines := console_lines_of(editor)
	_key(stage, KEY_F5, true)
	_expect_added(editor, lines, [STOPPED_LINE], "After Shift+F5 while a Run plays")
	_expect_state(editor, "Run / Apply", "The words after Shift+F5 (Mode None)")
	lines = console_lines_of(editor)
	advance_clock(stage, 1.0)
	_expect_added(editor, lines, [], "After Shift+F5 and %ClockBar.Advance(1)")


func AC15_shift_F5_stops_an_applied_program_too() -> void:
	var stage := _open()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.grab_focus()
	_expect_state(editor, "Run / Stop", "Setup: the words at launch (the sample applied)")
	var lines := console_lines_of(editor)
	_key(stage, KEY_F5, true)
	_expect_added(editor, lines, [STOPPED_LINE], "After Shift+F5 with the sample applied")
	_expect_state(editor, "Run / Apply", "The words after Shift+F5 (Mode None)")


func AC15_shift_F5_with_nothing_running_changes_nothing() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.grab_focus()
	var lines := console_lines_of(editor)
	_key(stage, KEY_F5, true)
	expect_eq(console_lines_of(editor), lines, "Console lines after Shift+F5 with nothing running")
	_expect_state(editor, "Run / Apply", "The words after Shift+F5 with nothing running")


func AC15_with_the_window_hidden_F5_does_nothing() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var window := _unique(stage, "CodeEditorWindow") as Control
	if code == null or window == null:
		return
	code.text = "print(5)"
	code.grab_focus()
	_ctrl_tab(stage)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	var lines := console_lines_of(editor)
	_key(stage, KEY_F5)
	expect_eq(console_lines_of(editor), lines, "Console lines after F5 with the window hidden")
	_expect_state(editor, "Run / Apply", "The words after F5 with the window hidden")
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), lines, "Console lines after F5 with the window hidden and %ClockBar.Advance(1)")


## K4 as spec 031 changes it: "F5 and Shift+F5 do nothing while hidden."
func AC15_K4_with_the_window_hidden_shift_F5_does_nothing() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var window := _unique(stage, "CodeEditorWindow") as Control
	if code == null or window == null:
		return
	code.text = TICKING_LOOP
	code.grab_focus()
	if not press_editor_button(editor, "RunButton"):
		return
	_ctrl_tab(stage)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	_key(stage, KEY_F5, true)
	_expect_state(editor, "Stop / Apply", "The words after Shift+F5 with the window hidden (the Run goes on)")
	expect(not console_lines_of(editor).has(STOPPED_LINE), "Shift+F5 with the window hidden stopped the program.")


func AC15_a_program_started_before_hiding_keeps_adding_lines_while_hidden() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var window := _unique(stage, "CodeEditorWindow") as Control
	if code == null or window == null:
		return
	code.text = TICKING_LOOP
	if not press_editor_button(editor, "RunButton"):
		return
	_ctrl_tab(stage)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	advance_clock(stage, 4 * SLOT_SECONDS)
	_ctrl_tab(stage)
	if not window.visible:
		problem("Setup: the second Ctrl+Tab did not show %CodeEditorWindow.")
		return
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "tick", "tick"] as Array[String],
			"Console lines once the window is shown again, after %ClockBar.Advance(0.8) while hidden")


## AC-15 (added after RED): "Run print(1)\nprint(2), then after Advance(0.2) press F5. The console is `Running main.ai
## once.` again, and Advance(0.2) adds 1: F5 restarted the Run."
func AC15_F5_while_a_Run_plays_restarts_it_from_the_top() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(1)\nprint(2)"
	code.grab_focus()
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, SLOT_SECONDS)
	_key(stage, KEY_F5)
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines after F5 while the Run plays")
	_expect_state(editor, "Stop / Apply", "After F5 while the Run plays (a new Run)")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "1"] as Array[String],
			"Console lines after F5 and %ClockBar.Advance(0.2): the Run started again from the top")


## AC-15 (added after RED): "With the window shown and no Control focused, F5 runs."
func AC15_F5_with_the_window_shown_and_nothing_focused_runs() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(5)"
	stage.get_viewport().gui_release_focus()
	if stage.get_viewport().gui_get_focus_owner() != null:
		problem("Setup: the focus could not be released (it is on %s)." % stage.get_viewport().gui_get_focus_owner().name)
		return
	_key(stage, KEY_F5)
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines after F5 with nothing focused")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "5"] as Array[String], "Console lines after F5 with nothing focused and %ClockBar.Advance(0.2)")


## Added at VERIFY. B10: "Both keys work whenever the editor window is shown: with the focus in the code area, on another
## control (a clock bar button, say), or nowhere". The clock bar's buttons, like every other control of the stage but the
## code area, take no focus (focus_mode none), so the setup lets %FileList take it, as any control outside the code area
## that holds the focus. Shift+F5 is checked from there too.
func AC15_B10_F5_and_shift_F5_with_another_control_focused_work() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var list := _unique(editor, "FileList") as Control
	if code == null or list == null:
		return
	code.text = TICKING_LOOP
	list.focus_mode = Control.FOCUS_ALL
	list.grab_focus()
	if stage.get_viewport().gui_get_focus_owner() != list:
		problem("Setup: %FileList could not take the focus.")
		return
	_key(stage, KEY_F5)
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines after F5 with %FileList focused")
	_expect_state(editor, "Stop / Apply", "The words after F5 with %FileList focused")
	advance_clock(stage, 2 * SLOT_SECONDS)
	var lines := console_lines_of(editor)
	_key(stage, KEY_F5, true)
	_expect_added(editor, lines, [STOPPED_LINE], "After Shift+F5 with %FileList focused")
	_expect_state(editor, "Run / Apply", "The words after Shift+F5 with %FileList focused")


## AC-15 (added after RED): "With the New File dialog open, F5 does nothing." Once the dialog is cancelled, the same F5
## runs, so the key did reach the game.
func AC15_F5_with_the_New_File_dialog_open_does_nothing() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var menu := _unique(editor, "FilesMenu") as PopupMenu
	var dialog := _unique(editor, "NewFileDialog") as ConfirmationDialog
	if code == null or menu == null or dialog == null or menu.item_count < 1:
		return
	code.text = "print(5)"
	menu.id_pressed.emit(menu.get_item_id(0))
	if not dialog.visible:
		problem("Setup: choosing New File in %FilesMenu did not open %NewFileDialog.")
		return
	var lines := console_lines_of(editor)
	_key(stage, KEY_F5)
	expect_eq(console_lines_of(editor), lines, "Console lines after F5 with the New File dialog open")
	_expect_state(editor, "Run / Apply", "After F5 with the New File dialog open")
	expect(dialog.visible, "After F5, the New File dialog is no longer open.")
	dialog.canceled.emit()
	if dialog.visible:
		problem("Setup: cancelling the New File dialog did not close it.")
		return
	code.grab_focus()
	_key(stage, KEY_F5)
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines after the dialog was cancelled and F5 was pressed in %CodeInput")


## B10: "They do nothing while a dialog or menu of the editor is open (... the right-click menus ...)": the Files card's
## right-click menu.
func AC15_B10_F5_with_the_Files_menu_open_does_nothing() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var menu := _unique(editor, "FilesMenu") as PopupMenu
	if code == null or menu == null:
		return
	code.text = "print(5)"
	menu.popup()
	if not menu.visible:
		problem("Setup: %FilesMenu could not be opened.")
		return
	var lines := console_lines_of(editor)
	_key(stage, KEY_F5)
	expect_eq(console_lines_of(editor), lines, "Console lines after F5 with the Files menu open")
	_expect_state(editor, "Run / Apply", "After F5 with the Files menu open")
	# Once the menu is closed, the same F5 runs: the key did reach the game.
	menu.hide()
	code.grab_focus()
	_key(stage, KEY_F5)
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines after the menu was closed and F5 was pressed in %CodeInput")


## B10 with B9: F5 replaces an applied program too.
func AC15_B10_F5_while_an_applied_program_plays_replaces_it() -> void:
	var stage := _open()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(5)"
	code.grab_focus()
	_key(stage, KEY_F5)
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines after F5 with the sample applied")
	_expect_state(editor, "Stop / Apply", "The words after F5 with the sample applied (Mode Once)")


# --- AC-17, AC-18: the sample at a first launch, the console cap -----------------------------------------

func AC17_first_launch_the_sample_greets_once_a_month() -> void:
	var stage := _open()
	var editor := _editor(stage)
	if editor == null:
		return
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), ["Hello, world!"] as Array[String], "Console lines after %ClockBar.Advance(1) at a first launch")
	advance_clock(stage, 8.0)
	expect_eq(console_lines_of(editor), ["Hello, world!"] as Array[String], "Console lines after a further %ClockBar.Advance(8)")
	advance_clock(stage, 2.0)
	expect_eq(console_lines_of(editor), ["Hello, world!", "Hello, world!"] as Array[String],
			"Console lines after %ClockBar.Advance(2), which crosses into February")


func AC18_the_console_keeps_the_last_1000_lines_under_a_notice() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var speed_up := _clock_part(stage, "SpeedUpButton") as Button
	if code == null or speed_up == null:
		return
	code.text = COUNTING_LOOP
	if not press_editor_button(editor, "RunButton"):
		return
	speed_up.pressed.emit()
	speed_up.pressed.emit()
	advance_clock(stage, 200.0)
	var lines := console_lines_of(editor)
	expect_eq(lines.size(), 1001, "Number of console lines after 800 clock seconds of the counting loop")
	if lines.size() != 1001:
		return
	var notice := RegEx.create_from_string("^\\.\\.\\. ([1-9][0-9]*) earlier lines not shown$").search(lines[0])
	expect(notice != null, "First console line: expected `... N earlier lines not shown`, got \"%s\"." % lines[0])
	var highest := int(lines[1000]) if lines[1000].is_valid_int() else -1
	expect(highest > 1300, "The last console line: expected the highest number printed, over 1,300, got \"%s\"." % lines[1000])
	for index in range(1, 1001):
		if lines[index] != str(highest - 1000 + index):
			problem("Console line %d: expected %d (the last 1,000 numbers in order), got \"%s\"." % [index + 1, highest - 1000 + index, lines[index]])
			break
	if notice != null and highest > 0:
		# Every line since the console was last replaced: the Running line and `highest` numbers; 1,000 are kept.
		expect_eq(int(notice.get_string(1)), highest + 1 - 1000, "N in the first line (every line dropped since Run replaced the console)")


## Added at VERIFY. B7: "N being every line dropped since the console was last replaced". Past the cap, the Stopped. line
## counts like any other (one more line goes); a Run then replaces the console, so the notice is gone and its count starts
## again.
func AC18_B7_past_the_cap_Stop_counts_and_a_new_Run_starts_the_count_again() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var speed_up := _clock_part(stage, "SpeedUpButton") as Button
	if code == null or speed_up == null:
		return
	code.text = COUNTING_LOOP
	if not press_editor_button(editor, "RunButton"):
		return
	speed_up.pressed.emit()
	speed_up.pressed.emit()
	advance_clock(stage, 200.0)
	var pattern := RegEx.create_from_string("^\\.\\.\\. ([1-9][0-9]*) earlier lines not shown$")
	var lines := console_lines_of(editor)
	var notice := pattern.search(lines[0]) if not lines.is_empty() else null
	if lines.size() != 1001 or notice == null:
		problem("Setup: after 800 clock seconds of the counting loop, expected 1,001 console lines under the notice, got %d lines starting with \"%s\"."
				% [lines.size(), lines[0] if not lines.is_empty() else ""])
		return
	var dropped := int(notice.get_string(1))
	press_editor_button(editor, "RunButton")
	lines = console_lines_of(editor)
	expect_eq(lines.size(), 1001, "Number of console lines after Stop past the cap")
	expect(not lines.is_empty() and lines[-1] == STOPPED_LINE, "The last console line after Stop past the cap: expected `Stopped.`, got \"%s\"." % [lines[-1] if not lines.is_empty() else ""])
	notice = pattern.search(lines[0]) if not lines.is_empty() else null
	expect(notice != null and int(notice.get_string(1)) == dropped + 1,
			"The first console line after Stop past the cap: expected `... %d earlier lines not shown`, got \"%s\"." % [dropped + 1, lines[0] if not lines.is_empty() else ""])
	code.text = "print(\"z\")"
	press_editor_button(editor, "RunButton")
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines after a new Run replaced the capped console")
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "z", FINISHED_LINE] as Array[String], "Console lines after the new Run and %ClockBar.Advance(1)")


# --- AC-19: both stages -----------------------------------------------------------------------------------

func AC19_on_the_sandbox_Run_plays_once_as_in_AC3() -> void:
	_ac3(_fresh_sandbox(check_folder()))


func AC19_on_the_sandbox_Apply_plays_over_and_over_and_saves_as_in_AC5() -> void:
	var folder := check_folder()
	_ac5(_fresh_sandbox(folder), folder)


# --- Helpers ----------------------------------------------------------------------------------------------

## A fresh copy of the City stage with its own save folder (`folder`, or a new empty one), %City's budget 100000.
func _open(folder: String = "") -> Node:
	var stage := open_city_stage(Callable(), folder)
	_give_budget(stage)
	return stage


## _open, then Stop pressed when %ApplyButton reads Stop (the sample applied at launch), as each check does first.
func _fresh(folder: String = "") -> Node:
	var stage := _open(folder)
	_stop_the_sample(stage)
	return stage


## The same on a fresh copy of the sandbox (AC-19).
func _fresh_sandbox(folder: String = "") -> Node:
	var sandbox := open_sandbox(folder)
	_give_budget(sandbox)
	_stop_the_sample(sandbox)
	return sandbox


func _give_budget(stage: Node) -> void:
	var city := _unique(stage, "City")
	if city != null:
		if "EconomyBudget" in city:
			city.set("EconomyBudget", BUDGET)
		else:
			problem("%City has no property EconomyBudget.")


func _stop_the_sample(stage: Node) -> void:
	var editor := _editor(stage)
	if editor == null:
		return
	var apply: Button = editor.get_node_or_null("%ApplyButton") as Button
	if apply != null and apply.text == STOP_WORD:
		apply.pressed.emit()


func _editor(stage: Node) -> Node:
	return sandbox_editor(stage)


func _unique(owner_node: Node, node_name: String) -> Node:
	if owner_node == null:
		return null
	var node := owner_node.get_node_or_null("%" + node_name)
	if node == null:
		problem("%s has no node with the scene-unique name %s." % [owner_node.name, node_name])
	return node


func _code(editor: Node) -> CodeEdit:
	var node := _unique(editor, "CodeInput")
	if node != null and not node is CodeEdit:
		problem("%CodeInput is not a CodeEdit.")
		return null
	return node as CodeEdit


## B2's table: the runner's Mode for each pair of words.
const MODE_OF_WORDS := {"Run / Apply": "None", "Stop / Apply": "Once", "Run / Stop": "Always"}


## The words are `words` (B2) and %CodeEditor.RunnerMode is the Mode B2 gives for them (contract, added after RED).
func _expect_state(editor: Node, words: String, what: String) -> void:
	expect_eq(_words(editor), words, "%s: the words of %%RunButton / %%ApplyButton" % what)
	expect_eq(_mode(editor), MODE_OF_WORDS[words], "%s: %%CodeEditor.RunnerMode" % what)


## %CodeEditor.RunnerMode: "None", "Once" or "Always" (contract). "(no RunnerMode)", with the problem reported, when missing.
func _mode(editor: Node) -> String:
	if editor == null:
		return "(no editor)"
	if not "RunnerMode" in editor:
		problem("%CodeEditor has no property RunnerMode readable from GDScript (contract).")
		return "(no RunnerMode)"
	var mode: Variant = editor.get("RunnerMode")
	if typeof(mode) != TYPE_STRING:
		problem("%%CodeEditor.RunnerMode is not a String: it is %s (type %d)." % [mode, typeof(mode)])
		return str(mode)
	return mode


## The words of the two buttons, "<RunButton> / <ApplyButton>" (B2).
func _words(editor: Node) -> String:
	if editor == null:
		return "(no editor)"
	var run: Button = editor.get_node_or_null("%RunButton") as Button
	var apply: Button = editor.get_node_or_null("%ApplyButton") as Button
	var run_word: String = run.text if run != null else "(no %RunButton)"
	var apply_word: String = apply.text if apply != null else "(no %ApplyButton)"
	return "%s / %s" % [run_word, apply_word]


## The console's lines now are `before` followed by exactly `added`.
func _expect_added(editor: Node, before: Array[String], added: Array, what: String) -> void:
	var expected: Array[String] = before.duplicate()
	for line in added:
		expected.append(str(line))
	expect_eq(console_lines_of(editor), expected, "%s: console lines" % what)


## A part of the clock bar by its scene-unique name: from the stage root first, then through %ClockBar (spec 012).
func _clock_part(stage: Node, node_name: String) -> Node:
	if stage == null:
		return null
	var node := stage.get_node_or_null("%" + node_name)
	if node == null:
		var bar := stage.get_node_or_null("%ClockBar")
		if bar != null:
			node = bar.get_node_or_null("%" + node_name)
	if node == null:
		problem("Neither the stage nor %%ClockBar has a node with the scene-unique name %s." % node_name)
	return node


## AC-11: records %ClockBar's Ticked(clockSeconds) and MonthBegan(dateText), in the order they are raised, as
## [name, value] pairs. Null, with the problem reported, when the bar has no such signals.
func _record(bar: Node) -> Variant:
	if bar == null:
		return null
	var events := []
	var missing := false
	for signal_name in ["Ticked", "MonthBegan"]:
		if not bar.has_signal(signal_name):
			problem(("%%ClockBar has no Godot signal %s, so a check cannot subscribe to it (spec 031 AC-11). A C# [Signal] "
					+ "delegate %sEventHandler gives both the signal and the C# event.") % [signal_name, signal_name])
			missing = true
	if missing:
		return null
	bar.connect("Ticked", func(seconds: float) -> void: events.append(["Ticked", seconds]))
	bar.connect("MonthBegan", func(date: String) -> void: events.append(["MonthBegan", date]))
	return events


func _expect_events(actual: Array, expected: Array, what: String) -> void:
	var same := actual.size() == expected.size()
	for i in mini(actual.size(), expected.size()):
		if not same:
			break
		var a: Array = actual[i]
		var e: Array = expected[i]
		if a[0] != e[0]:
			same = false
		elif e[0] == "Ticked":
			same = typeof(a[1]) in [TYPE_FLOAT, TYPE_INT] and absf(float(a[1]) - float(e[1])) <= TIME_TOLERANCE
		else:
			same = str(a[1]) == str(e[1])
	if not same:
		problem("%s: expected the events %s, got %s." % [what, expected, actual])


## Lays the stage out the way the next frame would: every container sorts its children, outermost first, twice.
func _settle(stage: Node) -> void:
	if stage == null:
		return
	for _pass in 2:
		for node in stage.find_children("*", "Container", true, false):
			(node as Container).notification(Container.NOTIFICATION_SORT_CHILDREN)


## Pushes a key press and its release into the stage's viewport, the way a key press arrives.
func _key(stage: Node, keycode: Key, shift: bool = false) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = keycode
		event.physical_keycode = keycode
		event.shift_pressed = shift
		event.pressed = pressed
		stage.get_viewport().push_input(event)


## Ctrl+Tab (the toggle_code_editor action, spec 011 K2): Tab with Ctrl held, pressed then released.
func _ctrl_tab(stage: Node) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = KEY_TAB
		event.physical_keycode = KEY_TAB
		event.ctrl_pressed = true
		event.pressed = pressed
		stage.get_viewport().push_input(event)


## New File, type, Create (spec 008). True when the dialog closed and the list grew by one file.
func _create(editor: Node, typed: String) -> bool:
	var menu := editor.get_node_or_null("%FilesMenu") as PopupMenu
	var dialog := editor.get_node_or_null("%NewFileDialog") as ConfirmationDialog
	var field := editor.get_node_or_null("%NewFileName") as LineEdit
	var list := editor.get_node_or_null("%FileList") as ItemList
	if menu == null or dialog == null or field == null or list == null or menu.item_count < 1:
		problem("Setup: %CodeEditor lacks the New File parts of spec 008 (%FilesMenu, %NewFileDialog, %NewFileName, %FileList).")
		return false
	menu.id_pressed.emit(menu.get_item_id(0))
	var before := list.item_count
	field.text = typed
	field.text_changed.emit(typed)
	dialog.confirmed.emit()
	if dialog.visible or list.item_count != before + 1:
		problem("Setup: creating \"%s\" (New File, type, Create) did not close the dialog and add one file." % typed)
		return false
	return true


## Opens a file as a click on its row would (spec 008). False, with the problem reported, when there is no such row.
func _open_file(editor: Node, file_name: String) -> bool:
	var list := editor.get_node_or_null("%FileList") as ItemList
	if list == null:
		problem("%CodeEditor has no ItemList with the scene-unique name FileList.")
		return false
	for index in list.item_count:
		if list.get_item_text(index) == file_name:
			list.select(index)
			list.item_selected.emit(index)
			return true
	problem("Setup: %%FileList has no row %s to open." % file_name)
	return false


## Writes `text` as UTF-8 to `name` in `folder`, as a file the player left there.
func _write(folder: String, name: String, text: String) -> void:
	DirAccess.make_dir_recursive_absolute(folder)
	var path := folder.path_join(name)
	var file := FileAccess.open(path, FileAccess.WRITE)
	if file == null:
		problem("Setup: could not write %s (%s)." % [path, error_string(FileAccess.get_open_error())])
		return
	file.store_buffer(text.to_utf8_buffer())
	file.close()


## The file `name` in `folder` holds exactly the UTF-8 bytes of `expected` (SavedProject.Encode of a text with no \r).
func _expect_file(folder: String, name: String, expected: String, when: String) -> void:
	var path := folder.path_join(name)
	if not FileAccess.file_exists(path):
		problem("%s on disk, %s: there is no such file. The folder holds %s." % [name, when, _entries_in(folder)])
		return
	var actual := FileAccess.get_file_as_bytes(path)
	if actual != expected.to_utf8_buffer():
		problem("%s on disk, %s: expected \"%s\", got \"%s\"." % [name, when, expected, actual.get_string_from_utf8()])


## The files and folders directly in `folder`, sorted, each folder ending with /. Empty when it does not exist.
func _entries_in(folder: String) -> Array[String]:
	var entries: Array[String] = []
	var dir := DirAccess.open(folder)
	if dir == null:
		return entries
	dir.include_hidden = true
	for file in dir.get_files():
		entries.append(file)
	for inner in dir.get_directories():
		entries.append(inner + "/")
	entries.sort()
	return entries


## F8 of spec 008: the starting text of a new class file (ProjectFiles.NewClassSource).
func _new_class_source(class_name_: String) -> String:
	return ("# {n}.ai holds one class. Use it from main.ai with: import {n}\nclass {n}:\n    var count = 0\n\n"
			+ "    function add(amount):\n        this.count = this.count + amount\n        return this.count\n").format({"n": class_name_})
