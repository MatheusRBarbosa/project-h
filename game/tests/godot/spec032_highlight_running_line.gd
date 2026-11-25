extends "res://tests/godot/checks.gd"
## Spec 032 - The line being run is highlighted in the code area.
##
## [Scriptable]: AC-1 to AC-6, AC-11 and AC-12 (added after RED), and the values of AC-7 [Look, values Scriptable], with
## the Run line colour read as %CodeInput.get_theme_color("run_line_color") and from the project theme (contract, amended
## after RED). H3's "defined once ... never repeats the value" and AC-10 [Review] are file searches
## (HighlightRunningLineFilesTests); AC-8 is spec 027 AC-8's tests, AC-9 is spec 031's checks.
## Checks named AC<n>_H<k>_... check a sentence of rule H<k> that the criterion does not spell out, under the criterion
## closest to it.
##
## As the spec says (spec 031's conventions):
## - every check uses a fresh copy of the City stage with its own empty save folder; the sample is applied at launch,
##   so each check first presses Stop (%ApplyButton, reading Stop) (_fresh below);
## - time passes through %ClockBar.Advance(realSeconds), at 1x unless stated; "press" is emitting the button's `pressed`;
##   keys are pushed into the stage's viewport the way a key press arrives;
## - "highlighted lines" are the lines of %CodeInput whose get_line_background_color is the Run line colour (#FFF4C2);
##   every other line's background must be transparent (alpha 0). Lines are counted from 1, as in the spec.
##
## The checks see the highlight only through %CodeInput; they never read the runner's CurrentFile or CurrentLine (a
## ProgramRunner cannot be read from GDScript). The mode is read from %CodeEditor.RunnerMode (spec 031 contract).
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec032_highlight_running_line.gd

const BUDGET := 100000.0

## H3: the Run line colour, and where it is defined (contract, amended after RED): the theme colour item run_line_color of
## the CodeEdit type in the project theme.
const RUN_LINE := "#FFF4C2"
const RUN_LINE_ITEM := "run_line_color"
const THEME_PATH := "res://UI/Theme/ProjectTheme.tres"

## AC-11's program.
const THREE_PRINTS := "print(1)\nprint(2)\nprint(3)"

## Spec 003's Selection colour, unchanged by the highlight (H3).
const SELECTION := "#B3D7FF"

## AC-1's program.
const AC1_CODE := "var i = 0\nwhile i < 2:\n    i = i + 1\nprint(i)"

## AC-2's program.
const AC2_CODE := "print(\"a\")\nwait_month()\nprint(\"b\")"

## AC-3: spec 030 AC-5's class, and the main.ai that uses it.
const BANK_CODE := "class Bank:\n    var balance = 100\n    function withdraw(a):\n        this.balance = this.balance - a\n        return this.balance"
const BANK_MAIN := "import Bank\nprint(Bank.withdraw(10))"

## AC-6's program: five print lines, 1 to 5.
const FIVE_PRINTS := "print(1)\nprint(2)\nprint(3)\nprint(4)\nprint(5)"


# --- AC-1: it follows the program (H1, H2) ------------------------------------------------------------

func AC1_the_highlight_follows_the_program_line_by_line_and_goes_at_the_end() -> void:
	_ac1(_fresh())


## AC-1 on a stage (City stage or sandbox) whose sample is stopped.
func _ac1(stage: Node) -> void:
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = AC1_CODE
	if not press_editor_button(editor, "RunButton"):
		return
	_expect_highlighted(code, [], "Right after pressing %RunButton (before the first slot)")
	var expected := [1, 2, 3, 2, 3, 2, 4]
	for step in expected.size():
		advance_clock(stage, SLOT_SECONDS)
		_expect_highlighted(code, [expected[step]], "After Advance(0.2) number %d" % (step + 1))
	advance_clock(stage, SLOT_SECONDS)
	_expect_highlighted(code, [], "After one more Advance(0.2) (the end, Finished.)")
	var lines := console_lines_of(editor)
	expect(not lines.is_empty() and lines[-1] == FINISHED_LINE,
			"Setup: after the end slot the console's last line should be `%s`, got %s." % [FINISHED_LINE, lines])


# --- AC-2: waiting and pausing (H2) ---------------------------------------------------------------------

func AC2_the_highlight_rests_on_wait_month_while_waiting_and_paused_then_moves_straight_on() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var pause := _clock_part(stage, "PauseButton") as Button
	if code == null or pause == null:
		return
	code.text = AC2_CODE
	if not press_apply(editor):
		return
	advance_clock(stage, 2 * SLOT_SECONDS)
	_expect_highlighted(code, [2], "Apply, then Advance(0.4) (waiting at wait_month())")
	advance_clock(stage, 5.0)
	_expect_highlighted(code, [2], "Then Advance(5) (still waiting)")
	pause.pressed.emit()
	advance_clock(stage, 10.0)
	_expect_highlighted(code, [2], "Then %PauseButton pressed and Advance(10) (paused)")
	pause.pressed.emit()
	advance_clock(stage, 4.8)
	_expect_highlighted(code, [3],
			"Then %PauseButton pressed again and Advance(4.8) (the month begins after 4.6 s, then one slot)")


# --- AC-3: other files (H1) -----------------------------------------------------------------------------

func AC3_the_highlight_shows_only_in_the_file_being_run_and_never_opens_a_file() -> void:
	var setup := _bank_run()
	if setup.is_empty():
		return
	var stage: Node = setup[0]
	var editor: Node = setup[1]
	var code: CodeEdit = setup[2]
	advance_clock(stage, SLOT_SECONDS)
	_expect_highlighted(code, [], "main.ai open, after Advance(0.2) (the program is at Bank.ai:2)")
	_expect_open(editor, "main.ai", "After the first Advance(0.2)")
	advance_clock(stage, SLOT_SECONDS)
	_expect_highlighted(code, [2], "main.ai open, after another Advance(0.2) (main.ai:2)")
	_expect_open(editor, "main.ai", "After the second Advance(0.2)")
	if not _open_file(editor, "Bank.ai"):
		return
	_expect_highlighted(code, [], "Right after opening Bank.ai (the program is at main.ai:2)")
	advance_clock(stage, SLOT_SECONDS)
	_expect_highlighted(code, [4], "Bank.ai open, after Advance(0.2) (Bank.ai:4)")
	_expect_open(editor, "Bank.ai", "After the third Advance(0.2)")
	if not _open_file(editor, "main.ai"):
		return
	_expect_highlighted(code, [], "Right after opening main.ai again (the program is at Bank.ai:4)")
	_expect_open(editor, "main.ai", "After opening main.ai again")


## H2: "The highlight is updated at once ... when another file is opened." The program is at Bank.ai:4 with main.ai open;
## opening Bank.ai shows line 4 at once, before any Advance.
func AC3_H2_opening_the_file_being_run_shows_its_line_at_once() -> void:
	var setup := _bank_run()
	if setup.is_empty():
		return
	var stage: Node = setup[0]
	var editor: Node = setup[1]
	var code: CodeEdit = setup[2]
	advance_clock(stage, 3 * SLOT_SECONDS)
	_expect_highlighted(code, [], "main.ai open, after Advance(0.6) (the program is at Bank.ai:4)")
	if not _open_file(editor, "Bank.ai"):
		return
	_expect_highlighted(code, [4], "Right after opening Bank.ai, with no Advance (the program is at Bank.ai:4)")
	_expect_open(editor, "Bank.ai", "After opening Bank.ai")


## AC-3's setup: Bank.ai holds spec 030 AC-5's class, main.ai uses it, main.ai is open and %RunButton was pressed.
## Returns [stage, editor, code], or [] when a part is missing.
func _bank_run() -> Array:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return []
	if not _create(editor, "bank"):
		return []
	_expect_open(editor, "Bank.ai", "Setup: after creating Bank")
	code.text = BANK_CODE
	if not _open_file(editor, "main.ai"):
		return []
	code.text = BANK_MAIN
	if not press_editor_button(editor, "RunButton"):
		return []
	var lines := console_lines_of(editor)
	if lines != ([RUNNING_LINE] as Array[String]):
		problem("Setup: pressing %%RunButton with Bank.ai and main.ai did not start a Run; the console holds %s." % [lines])
		return []
	_expect_highlighted(code, [], "Right after pressing %RunButton")
	return [stage, editor, code]


# --- AC-4: Stop, replace, end of pass (H1) --------------------------------------------------------------

func AC4_Stop_a_new_Run_and_the_end_of_a_pass_leave_no_line_highlighted() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(1)"
	if not press_apply(editor):
		return
	_expect_highlighted(code, [], "Right after Apply of print(1)")
	advance_clock(stage, SLOT_SECONDS)
	_expect_highlighted(code, [1], "Apply of print(1), after Advance(0.2)")
	advance_clock(stage, SLOT_SECONDS)
	_expect_highlighted(code, [], "After another Advance(0.2) (the end of the pass)")
	advance_clock(stage, SLOT_SECONDS)
	_expect_highlighted(code, [1], "After a third Advance(0.2) (the next pass)")
	if editor_button(editor, "ApplyButton") == null or editor_button(editor, "ApplyButton").text != STOP_WORD:
		problem("Setup: %ApplyButton does not read Stop while print(1) is applied.")
		return
	press_editor_button(editor, "ApplyButton")
	_expect_highlighted(code, [], "Right after pressing %ApplyButton (Stop)")

	code.text = "print(2)\nprint(3)"
	if not press_editor_button(editor, "RunButton"):
		return
	_expect_highlighted(code, [], "Right after pressing %RunButton with print(2) / print(3)")
	advance_clock(stage, 2 * SLOT_SECONDS)
	_expect_highlighted(code, [2], "Run of print(2) / print(3), after Advance(0.4)")
	if editor_button(editor, "RunButton").text != STOP_WORD:
		problem("Setup: %RunButton does not read Stop while print(2) / print(3) runs.")
		return
	press_editor_button(editor, "RunButton")
	_expect_highlighted(code, [], "Right after pressing %RunButton (Stop)")


## H2 "after Run, Apply": a Run replaced by an Apply leaves no line highlighted until the Apply's first slot, at once,
## with no Advance.
func AC4_H2_Apply_while_a_Run_plays_leaves_no_line_highlighted_at_once() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(2)\nprint(3)"
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, 2 * SLOT_SECONDS)
	_expect_highlighted(code, [2], "Run of print(2) / print(3), after Advance(0.4)")
	if not press_editor_button(editor, "ApplyButton"):
		return
	expect_eq(_mode(editor), "Always", "Setup: %CodeEditor.RunnerMode after pressing %ApplyButton while the Run plays")
	_expect_highlighted(code, [], "Right after pressing %ApplyButton while the Run plays (before the Apply's first slot)")
	advance_clock(stage, SLOT_SECONDS)
	_expect_highlighted(code, [1], "After Advance(0.2) (the Apply's first slot)")


# --- AC-5: caret, scroll and focus untouched (H4) -------------------------------------------------------

func AC5_the_highlight_never_moves_the_caret_selection_scroll_or_focus_and_typing_goes_on() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	var source: PackedStringArray = []
	for n in range(1, 61):
		source.append("print(%d)" % n)
	code.text = "\n".join(source)
	_settle(stage)
	code.grab_focus()
	code.deselect()
	code.set_caret_line(49)
	code.set_caret_column(3)
	code.set_line_as_center_visible(49)
	var before := _view_of(code)
	if before["scroll_vertical"] <= 0.0:
		problem("Setup: %%CodeInput could not be scrolled so that line 50 is in view (scroll_vertical is %s)." % before["scroll_vertical"])
		return
	if stage.get_viewport().gui_get_focus_owner() != code:
		problem("Setup: %CodeInput could not be given the focus.")
		return

	_key(stage, KEY_F5)
	advance_clock(stage, 5 * SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "1", "2", "3", "4", "5"] as Array[String],
			"Setup: console lines after F5 and Advance(1)")
	_expect_highlighted(code, [5], "After F5 and Advance(1) (lines 1 to 5 ran)")
	var after := _view_of(code)
	for key: String in before:
		expect_eq(after[key], before[key], "After F5 and Advance(1), %%CodeInput's %s" % key)
	var owner := stage.get_viewport().gui_get_focus_owner()
	expect(owner == code, "After F5 and Advance(1), the focus is on %s, not on %%CodeInput." % [owner.name if owner != null else "nothing"])

	_type(stage, "x")
	expect_eq(code.get_line(49), "prixnt(50)", "Line 50 after typing x at the caret (line 50, column 3 counted from 0)")
	expect_eq(code.get_line(4), "print(5)", "Line 5 after typing x (unchanged)")
	expect_eq(code.get_line_count(), 60, "Number of lines after typing x")
	advance_clock(stage, SLOT_SECONDS)
	_expect_highlighted(code, [6], "After typing x and Advance(0.2)")


## What AC-5 notes: the caret, the selection and the scroll position of %CodeInput.
func _view_of(code: CodeEdit) -> Dictionary:
	return {
		"caret line": code.get_caret_line(),
		"caret column": code.get_caret_column(),
		"has_selection()": code.has_selection(),
		"scroll_vertical": code.scroll_vertical,
		"scroll_horizontal": code.scroll_horizontal,
		"first visible line": code.get_first_visible_line(),
	}


# --- AC-6: past the end (H1) ----------------------------------------------------------------------------

func AC6_a_line_past_the_end_of_the_edited_text_is_not_highlighted_and_the_copy_runs_on() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = FIVE_PRINTS
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, 1.0)
	_expect_highlighted(code, [5], "Run of five print lines, after Advance(1)")
	code.text = "print(1)"
	advance_clock(stage, 0.1)
	_expect_highlighted(code, [], "After replacing %CodeInput's text with print(1) and Advance(0.1)")
	expect_eq(_mode(editor), "Once", "%CodeEditor.RunnerMode after the text was replaced (the Run goes on with its copy)")
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "1", "2", "3", "4", "5"] as Array[String],
			"Console lines after the text was replaced and Advance(0.1)")


## H2: "The highlight is updated ... on every frame. So it is never more than one frame behind the runner. While the clock
## is paused it stays where it was." Setting %CodeInput's text drops every line background; with the clock paused (so no
## slot can come), one frame later line 5 is highlighted again. A frame is NOTIFICATION_PROCESS sent through the stage.
func AC6_H2_one_frame_after_the_text_is_set_again_the_running_line_is_highlighted_again() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var pause := _clock_part(stage, "PauseButton") as Button
	if code == null or pause == null:
		return
	code.text = FIVE_PRINTS
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, 1.0)
	_expect_highlighted(code, [5], "Run of five print lines, after Advance(1)")
	pause.pressed.emit()
	code.text = FIVE_PRINTS
	stage.propagate_notification(Node.NOTIFICATION_PROCESS)
	_expect_highlighted(code, [5], "Clock paused, %CodeInput's text set to the same five lines, then one frame")
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "1", "2", "3", "4", "5"] as Array[String],
			"Setup: console lines after the frame (paused: nothing more ran)")


# --- AC-7: look (H3) ------------------------------------------------------------------------------------

## AC-7 (amended after RED): "The Run line colour is #FFF4C2, read as %CodeInput.GetThemeColor("run_line_color")".
func AC7_CodeInput_resolves_the_theme_colour_run_line_color_to_FFF4C2() -> void:
	var code := _code(_editor(_fresh()))
	if code == null:
		return
	expect(code.has_theme_color(RUN_LINE_ITEM), "%%CodeInput resolves no theme colour %s (contract: the CodeEdit type's %s in the project theme)."
			% [RUN_LINE_ITEM, RUN_LINE_ITEM])
	expect_colour(code.get_theme_color(RUN_LINE_ITEM), RUN_LINE, "%%CodeInput.get_theme_color(\"%s\")" % RUN_LINE_ITEM)


## AC-7, H3: "the project theme defines run_line_color for CodeEdit" (res://UI/Theme/ProjectTheme.tres), #FFF4C2.
func AC7_the_project_theme_defines_run_line_color_for_CodeEdit() -> void:
	if not ResourceLoader.exists(THEME_PATH, "Theme"):
		problem("%s does not exist or is not a Theme resource." % THEME_PATH)
		return
	var theme := load(THEME_PATH) as Theme
	if theme == null:
		problem("%s could not be loaded as a Theme." % THEME_PATH)
		return
	if not theme.has_color(RUN_LINE_ITEM, "CodeEdit"):
		problem("%s defines no colour %s for the type CodeEdit." % [THEME_PATH, RUN_LINE_ITEM])
		return
	expect_colour(theme.get_color(RUN_LINE_ITEM, "CodeEdit"), RUN_LINE, "%s, CodeEdit/colors/%s" % [THEME_PATH, RUN_LINE_ITEM])


## AC-7: the colour the highlighted line's background is filled with is the Run line colour, read from %CodeInput.
func AC7_the_highlighted_line_is_filled_with_the_Run_line_colour_FFF4C2() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = "print(1)\nprint(2)"
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, SLOT_SECONDS)
	expect_colour(code.get_line_background_color(0), RUN_LINE, "Background of line 1 of %CodeInput while it runs (the Run line colour)")
	var other := code.get_line_background_color(1)
	expect(is_zero_approx(other.a), "Background of line 2 of %%CodeInput, which is not running: expected transparent (alpha 0), got %s."
			% _show_colour(other))


## H3: "Text colours, syntax highlighting, the caret and the selection are unchanged; the selection is drawn over it."
## With a selection across the line being run, the code area's colours and every line's syntax colours are as before the
## Run, and the selection is still there.
func AC7_H3_text_colours_syntax_highlighting_caret_and_selection_are_unchanged() -> void:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	if code == null:
		return
	code.text = AC1_CODE
	code.grab_focus()
	code.select(0, 4, 2, 6)
	var colours := {}
	for item: String in ["font_color", "font_selected_color", "selection_color", "caret_color", "current_line_color",
			"keyword_color", "string_color", "number_color", "comment_color"]:
		colours[item] = code.get_theme_color(item)
	var syntax := _syntax_of(code)
	var view := _view_of(code)
	var selection := [code.get_selection_from_line(), code.get_selection_from_column(), code.get_selection_to_line(),
			code.get_selection_to_column()]
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, 2 * SLOT_SECONDS)
	_expect_highlighted(code, [2], "Run of AC-1's program with a selection from line 1 to line 3, after Advance(0.4)")
	for item: String in colours:
		expect_eq(code.get_theme_color(item), colours[item], "%%CodeInput's %s while line 2 is highlighted" % item)
	expect_colour(code.get_theme_color("selection_color"), SELECTION, "%CodeInput's selection_color while line 2 is highlighted")
	expect_eq(_syntax_of(code), syntax, "The syntax colours of %CodeInput's lines while line 2 is highlighted")
	expect_eq(_view_of(code), view, "%CodeInput's caret, selection and scroll while line 2 is highlighted")
	expect_eq([code.get_selection_from_line(), code.get_selection_from_column(), code.get_selection_to_line(),
			code.get_selection_to_column()], selection, "%CodeInput's selection (from line, column, to line, column) while line 2 is highlighted")


## The syntax colour spans of every line of %CodeInput, as its highlighter gives them.
func _syntax_of(code: CodeEdit) -> Array:
	var spans := []
	if code.syntax_highlighter == null:
		problem("%CodeInput has no syntax highlighter.")
		return spans
	code.syntax_highlighter.clear_highlighting_cache()
	for line in code.get_line_count():
		spans.append(code.syntax_highlighter.get_line_syntax_highlighting(line))
	return spans


# --- AC-11: hidden and shown again (H2) -----------------------------------------------------------------

## AC-11 (added after RED): run three lines, hide the window, let two slots pass, show it: as soon as the key event has been
## handled, with no frame in between, line 3 is the only highlighted line.
func AC11_shown_again_the_highlight_is_already_on_the_runners_line() -> void:
	var setup := _hidden_run()
	if setup.is_empty():
		return
	var stage: Node = setup[0]
	var code: CodeEdit = setup[1]
	var window: Control = setup[2]
	_ctrl_tab(stage)
	if not window.visible:
		problem("Setup: the second Ctrl+Tab did not show %CodeEditorWindow.")
		return
	_expect_highlighted(code, [3], "Right after the Ctrl+Tab that shows the window again, with no frame in between")


## H2: "These updates go on while the editor window is hidden (Ctrl+Tab)": with the window hidden, the highlight already
## follows the runner after each Advance.
func AC11_H2_while_the_window_is_hidden_the_highlight_keeps_following_the_runner() -> void:
	var setup := _hidden_run()
	if setup.is_empty():
		return
	var window: Control = setup[2]
	expect(not window.visible, "Setup: %CodeEditorWindow is shown again; it should still be hidden.")
	_expect_highlighted(setup[1], [3], "With the window hidden, after Advance(0.4)")


## AC-11's start: a Run of three print lines, Advance(0.2) (line 1), Ctrl+Tab (hidden), Advance(0.4). Returns
## [stage, code, window], or [] when a part is missing.
func _hidden_run() -> Array:
	var stage := _fresh()
	var editor := _editor(stage)
	var code := _code(editor)
	var window := _unique(stage, "CodeEditorWindow") as Control
	if code == null or window == null:
		return []
	code.text = THREE_PRINTS
	code.grab_focus()
	if not press_editor_button(editor, "RunButton"):
		return []
	advance_clock(stage, SLOT_SECONDS)
	_expect_highlighted(code, [1], "Run of three print lines, after Advance(0.2)")
	_ctrl_tab(stage)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return []
	advance_clock(stage, 2 * SLOT_SECONDS)
	var lines := console_lines_of(editor)
	if lines != ([RUNNING_LINE, "1", "2", "3"] as Array[String]):
		problem("Setup: after Advance(0.4) with the window hidden, the console should hold the Running line, 1, 2, 3; it holds %s." % [lines])
	return [stage, code, window]


# --- AC-12: the sandbox ---------------------------------------------------------------------------------

## AC-12 (added after RED): "On a copy of Sandbox.tscn, AC-1 holds."
func AC12_on_the_sandbox_the_highlight_follows_the_program_as_in_AC1() -> void:
	var sandbox := open_sandbox()
	var editor := _editor(sandbox)
	if editor != null:
		var apply: Button = editor.get_node_or_null("%ApplyButton") as Button
		if apply != null and apply.text == STOP_WORD:
			apply.pressed.emit()
	_ac1(sandbox)


# --- Highlighted lines ------------------------------------------------------------------------------------

## The highlighted lines of %CodeInput, counted from 1: those whose background is the Run line colour. A line whose
## background is neither the Run line colour nor transparent is reported as a problem.
func _highlighted(code: CodeEdit, what: String) -> Array[int]:
	var found: Array[int] = []
	var run_line := Color(RUN_LINE)
	for line in code.get_line_count():
		var background := code.get_line_background_color(line)
		if _same_colour(background, run_line):
			found.append(line + 1)
		elif not is_zero_approx(background.a):
			problem("%s: line %d of %%CodeInput has the background %s, neither the Run line colour %s nor transparent."
					% [what, line + 1, _show_colour(background), RUN_LINE])
	return found


func _expect_highlighted(code: CodeEdit, expected: Array, what: String) -> void:
	var wanted: Array[int] = []
	for line in expected:
		wanted.append(int(line))
	var found := _highlighted(code, what)
	if found != wanted:
		problem("%s: expected the highlighted lines of %%CodeInput to be %s, got %s." % [what, wanted, found])


# --- Helpers (as spec 031's checks) ---------------------------------------------------------------------

## A fresh copy of the City stage with its own save folder, %City's budget 100000, and the sample stopped.
func _fresh() -> Node:
	var stage := open_city_stage()
	var city := _unique(stage, "City")
	if city != null and "EconomyBudget" in city:
		city.set("EconomyBudget", BUDGET)
	var editor := _editor(stage)
	if editor != null:
		var apply: Button = editor.get_node_or_null("%ApplyButton") as Button
		if apply != null and apply.text == STOP_WORD:
			apply.pressed.emit()
	return stage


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


## %CodeEditor.RunnerMode: "None", "Once" or "Always" (spec 031 contract).
func _mode(editor: Node) -> String:
	if editor == null or not "RunnerMode" in editor:
		problem("%CodeEditor has no property RunnerMode readable from GDScript (spec 031 contract).")
		return "(no RunnerMode)"
	return str(editor.get("RunnerMode"))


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


## The file open in the editor is `file_name`: the title of %FileTab's tab (spec 008).
func _expect_open(editor: Node, file_name: String, when: String) -> void:
	if editor == null:
		return
	var tab := editor.get_node_or_null("%FileTab") as TabBar
	if tab == null:
		problem("%CodeEditor has no TabBar with the scene-unique name FileTab.")
		return
	var title := tab.get_tab_title(tab.current_tab) if tab.tab_count > 0 else "(no tab)"
	expect_eq(title, file_name, "%s, the open file (%%FileTab's title)" % when)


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


## Types `text`, one key press and release per character, into the stage's viewport (to the focused control).
func _type(stage: Node, text: String) -> void:
	for index in text.length():
		var character := text.unicode_at(index)
		var keycode := OS.find_keycode_from_string(text[index].to_upper())
		for pressed: bool in [true, false]:
			var event := InputEventKey.new()
			event.keycode = keycode
			event.physical_keycode = keycode
			event.unicode = character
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
