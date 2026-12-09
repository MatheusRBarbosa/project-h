extends "res://tests/godot/checks.gd"
## Spec 015 - Apply: the city runs the applied code every month.
##
## [Scriptable]: the button (AC-11), Apply and the monthly run (AC-12 to AC-18), saving and launch (AC-24 to AC-29).
## Checks named AC<n>_A<k>_... check a sentence of rule A<k> that the criterion does not spell out, under the
## criterion that covers that rule.
##
## As the spec says, checks emit signals instead of clicking, and cannot wait:
## - every check builds its own copy of the sandbox (open_sandbox in checks.gd) with a save folder of its own, set
##   before the editor enters the tree; "a fresh sandbox" has an empty one, so the sample main.ai is applied at launch;
## - "press Apply" is emitting %ApplyButton's `pressed` inside %CodeEditor (press_apply in checks.gd);
## - the passing of time is %ClockBar.Advance(seconds) (spec 012); at 1x a month is 10 seconds, and a fresh sandbox
##   starts at the very beginning of January 2100;
## - "type" or "set" is setting %CodeInput.text; "create" is New File in %FilesMenu, typing in %NewFileName and
##   emitting %NewFileDialog's `confirmed` (spec 008); "quit" is the close request sent through the sandbox, then
##   removing it from the tree and freeing it (spec 010).
## Console colours cannot be read back from a RichTextLabel, so "in the error colour" is a person's check here.
##
## Changed by spec 031 ("Changes to earlier specs", spec 015), where D-078 and D-079 supersede the monthly run:
## - "press Apply" means applying what is in the editor (press_apply in checks.gd): while an applied program plays,
##   %ApplyButton reads Stop, so it is pressed once to stop and again to apply. The Applied line is B4's;
## - "press Apply, then %ClockBar.Advance(10)" becomes "press Apply, then Advance enough for the lines (0.2 s each)",
##   and the console has no date header; F5 runs (B10);
## - A2's own checks (several months in one frame, a Runtime error and the next month) are retired: B6 and B7 replace
##   A2, and spec031_run_apply_stop_buttons.gd checks them (AC-9, AC-11 to AC-13).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec015_apply_and_monthly_routine.gd

const EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"

const TICK_PROGRAM := "import Housing\nprint(\"tick\")\nHousing.expand()"

## Spec 007 N2: every exported property of %City, with the three of spec 016 AC-21, the two of spec 018 AC-15 and
## spec 019's HousingAvailability.
const CITY_PROPERTIES: Array[String] = ["PopulationCount", "PopulationGrowth", "PopulationHappiness", "PopulationEmploymentRate",
		"EconomyBudget", "EconomyIncome", "EconomyExpenses", "EconomyHousingTaxRate", "EconomyCommercialTaxRate",
		"EconomyIndustryTaxRate", "EconomyTaxRevenue", "EconomyMaintenanceCost",
		"HousingDemand", "HousingCapacity", "HousingBuildingCount", "HousingAvailability",
		"CommercialDemand", "CommercialCapacity", "CommercialBuildingCount", "CommercialJobs", "CommercialRevenue", "CommercialStock",
		"IndustryDemand", "IndustryCapacity", "IndustryBuildingCount", "IndustryProduction", "IndustryJobs", "IndustryRevenue",
		"HealthDemand", "HealthCapacity", "HealthBuildingCount", "HealthStaffCount", "HealthWaitingTime",
		"HealthUnattendedPatients", "HealthBudget", "HealthBaseCost", "HealthRooms", "HealthTreatmentRate"] # changed by spec 059 (B2): no HealthBaseSalary


# --- The buttons (AC-11, as spec 031 changed it) -----------------------------------------------------

## Spec 031 ("Changes to earlier specs", spec 015 AC-11): %ApplyButton is in %FilesPanel (B1). At launch the sample is
## applied, so it reads Stop (B9); once that is pressed it reads Apply (B2).
func AC11_ApplyButton_is_a_Button_in_FilesPanel_reading_Apply_once_the_sample_is_stopped() -> void:
	var editor := _editor(open_sandbox())
	if editor == null:
		return
	var button := editor.get_node_or_null("%ApplyButton")
	if button == null:
		problem("%CodeEditor has no node with the scene-unique name ApplyButton.")
		return
	expect(button is Button, "%%ApplyButton is a %s, not a Button." % button.get_class())
	var files := editor.get_node_or_null("%FilesPanel")
	expect(files != null and files.is_ancestor_of(button), "%ApplyButton is not inside %FilesPanel (spec 031 B1).")
	if button is Button:
		if (button as Button).text == STOP_WORD:
			(button as Button).pressed.emit()
		expect_eq((button as Button).text, "Apply", "%ApplyButton.text once the sample applied at launch is stopped")


## Spec 031 ("Changes to earlier specs", spec 015 AC-11): "%RunButton exists again", in %FilesPanel (B1).
func AC11_RunButton_is_a_Button_in_FilesPanel_again() -> void:
	var editor := _editor(open_sandbox())
	if editor == null:
		return
	var button := editor.get_node_or_null("%RunButton")
	if button == null:
		problem("%CodeEditor has no node with the scene-unique name RunButton (spec 031 B1).")
		return
	expect(button is Button, "%%RunButton is a %s, not a Button." % button.get_class())
	var files := editor.get_node_or_null("%FilesPanel")
	expect(files != null and files.is_ancestor_of(button), "%RunButton is not inside %FilesPanel (spec 031 B1).")
	if button is Button:
		expect_eq((button as Button).text, "Run", "%RunButton.text at launch (the sample is applied, B9)")


# --- Apply runs nothing at once; then it plays as time passes (AC-12 to AC-15, as spec 031 changed them) --
## Spec 031: "press Apply, then %ClockBar.Advance(10)" becomes "press Apply, then Advance enough for the lines (0.2 s
## each)", and the console has no date header. TICK_PROGRAM takes one slot for print, one for expand and one for the end
## of a pass (spec 030 P4).

## AC-12's steps: TICK_PROGRAM typed and applied. Returns [sandbox, editor, city, building count before Apply], or
## an empty array, with the problem reported, when a part is missing.
func _ac12() -> Array:
	var sandbox := open_sandbox()
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	var city := _city(sandbox)
	if code == null or city == null or not "HousingBuildingCount" in city:
		if city != null and not "HousingBuildingCount" in city:
			problem("%City has no property HousingBuildingCount.")
		return []
	_with_money(city)
	code.text = TICK_PROGRAM
	var count: int = city.get("HousingBuildingCount")
	if not press_apply(editor):
		return []
	return [sandbox, editor, city, count]


func AC12_Apply_shows_the_Applied_line_and_runs_nothing() -> void:
	var sandbox := open_sandbox()
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	var city := _city(sandbox)
	if code == null or city == null:
		return
	code.text = TICK_PROGRAM
	var before := _values(city)
	if not press_apply(editor):
		return
	expect_eq(console_lines_of(editor), [APPLIED_LINE] as Array[String], "Console lines after pressing Apply")
	_expect_unchanged(city, before, "After pressing Apply")


func AC13_the_applied_code_runs_as_time_passes_with_no_date_header() -> void:
	var setup := _ac12()
	if setup.is_empty():
		return
	var sandbox: Node = setup[0]
	var editor: Node = setup[1]
	var city: Node = setup[2]
	var count: int = setup[3]
	if not advance_clock(sandbox, 2 * SLOT_SECONDS):
		return
	expect_eq(console_lines_of(editor), [APPLIED_LINE, "tick"] as Array[String], "Console lines after %ClockBar.Advance(0.4)")
	expect_eq(city.get("HousingBuildingCount"), count + 1, "%City.HousingBuildingCount after one pass")
	# Two more passes: the end of the first, then print, expand, end, print, expand.
	advance_clock(sandbox, 6 * SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [APPLIED_LINE, "tick", "tick", "tick"] as Array[String],
			"Console lines after a further %ClockBar.Advance(1.2), two more passes")
	expect_eq(city.get("HousingBuildingCount"), count + 3, "%City.HousingBuildingCount after three passes")


func AC14_edits_wait_for_Apply() -> void:
	var setup := _ac12()
	if setup.is_empty():
		return
	var sandbox: Node = setup[0]
	var editor: Node = setup[1]
	var code := _code_input(editor)
	advance_clock(sandbox, 2 * SLOT_SECONDS)
	code.text = "print(\"tock\")"
	advance_clock(sandbox, 3 * SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [APPLIED_LINE, "tick", "tick"] as Array[String],
			"Console lines after changing the code to print(\"tock\") without applying, then %ClockBar.Advance(0.6)")
	press_apply(editor)
	advance_clock(sandbox, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [APPLIED_LINE, "tock"] as Array[String],
			"Console lines after pressing Apply, then %ClockBar.Advance(0.2)")


## Spec 031 B2: while an applied program plays, %ApplyButton reads Stop, so a failed Apply over a playing program is one
## pressed while a Run plays (B4: "whatever was running goes on").
func AC15_a_failed_Apply_shows_the_error_and_the_earlier_code_still_runs() -> void:
	var sandbox := open_sandbox()
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "var i = 0\nwhile true:\n    i = i + 1\n    print(\"tock\")"
	if not press_run(editor):
		return
	advance_clock(sandbox, 4 * SLOT_SECONDS)
	code.text = "if 1 > 0"
	press_editor_button(editor, "ApplyButton")
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("main.ai:1:"),
			"Console after applying `if 1 > 0`: expected one line starting with main.ai:1:, got %s." % [lines])
	advance_clock(sandbox, 3 * SLOT_SECONDS)
	lines = console_lines_of(editor)
	expect(lines.size() == 2 and lines[1] == "tock",
			"Console after the failed Apply and %%ClockBar.Advance(0.6): expected the error line, then `tock` (the earlier code still runs); got %s." % [lines])


## A1: "The console is replaced by the error, in the error colour, in the usual form file:line:column: message", here
## for a Lex error (AC-15 has a Parse error), so both kinds of A1's check are seen in the running game.
func AC15_A1_a_Lex_error_is_shown_as_file_line_column() -> void:
	var sandbox := open_sandbox()
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(1)\nprint(\"abc)"
	press_apply(editor)
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and RegEx.create_from_string("^main\\.ai:2:[0-9]+: .+").search(lines[0]) != null,
			"Console after applying a Lex error on line 2: expected one line `main.ai:2:<column>: <message>`, got %s." % [lines])


# --- Nothing applied, nothing runs (AC-16) ---------------------------------------------------------

func AC16_with_nothing_applied_months_pass_and_nothing_runs() -> void:
	var folder := check_folder()
	_write(folder, "main.ai", "if 1 > 0")
	var sandbox := open_sandbox(folder)
	var editor := _editor(sandbox)
	var city := _city(sandbox)
	if editor == null or city == null:
		return
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("main.ai:1:"),
			"Console at launch with main.ai = `if 1 > 0` on disk: expected one line starting with main.ai:1:, got %s." % [lines])
	var before := _values(city)
	if not advance_clock(sandbox, 30.0):
		return
	expect_eq(console_lines_of(editor), lines, "Console lines after %ClockBar.Advance(30) with nothing applied")
	# Spec 016: "(until spec 016)": the month step runs whether or not code is applied, so the values it computes
	# (MONTH_STEP_PROPERTIES) may change; every other property of %City is still unchanged.
	for name: String in MONTH_STEP_PROPERTIES:
		before.erase(name)
	_expect_unchanged(city, before, "After %ClockBar.Advance(30) with nothing applied")


## A5: "When the check fails ... the console shows the error, after the launch notice if there is one."
func AC16_A5_a_failed_launch_Apply_shows_the_error_after_the_launch_notice() -> void:
	var folder := check_folder()
	_write(folder, "main.ai", "if 1 > 0")
	_write(folder, "my notes.ai", "class X:\n")
	var editor := _editor(open_sandbox(folder))
	if editor == null:
		return
	var lines := console_lines_of(editor)
	expect(lines.size() == 2 and lines[0].contains("my notes.ai") and lines[1].begins_with("main.ai:1:"),
			"Console at launch: expected the launch notice naming my notes.ai, then a line starting with main.ai:1:; got %s." % [lines])


## A5: "When the check passes ... Nothing is added to the console (it holds only spec 010's launch notice, if any)."
func AC16_A5_a_successful_launch_Apply_adds_nothing_after_the_launch_notice() -> void:
	var folder := check_folder()
	_write(folder, "main.ai", "print(\"saved\")")
	_write(folder, "my notes.ai", "class X:\n")
	var sandbox := open_sandbox(folder)
	var editor := _editor(sandbox)
	if editor == null:
		return
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].contains("my notes.ai"),
			"Console at launch: expected only the launch notice naming my notes.ai, got %s." % [lines])
	# Spec 031: the applied code plays as time passes; print("saved") is its first slot.
	advance_clock(sandbox, SLOT_SECONDS)
	var after := console_lines_of(editor)
	expect(after.size() == 2 and after[0] == (lines[0] if not lines.is_empty() else "") and after[1] == "saved",
			"Console after %%ClockBar.Advance(0.2): expected the launch notice, then saved; got %s." % [after])


# --- Paused, F5 (AC-17, AC-18) ---------------------------------------------------------------------

func AC17_while_paused_no_month_begins_and_nothing_runs() -> void:
	var sandbox := open_sandbox()
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	var pause := _clock_part(sandbox, "PauseButton") as Button
	if code == null or pause == null:
		return
	code.text = "print(\"tick\")"
	if not press_apply(editor):
		return
	pause.pressed.emit()
	advance_clock(sandbox, 100.0)
	expect_eq(console_lines_of(editor), [APPLIED_LINE] as Array[String],
			"Console lines after Apply, %PauseButton and %ClockBar.Advance(100)")


## Spec 031 ("Changes to earlier specs", spec 015 AC-18): F5 runs (B10) instead of applying.
func AC18_F5_in_the_code_area_runs() -> void:
	var sandbox := open_sandbox()
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	var city := _city(sandbox)
	if code == null or city == null:
		return
	_with_money(city)
	code.text = TICK_PROGRAM
	code.grab_focus()
	var before := _values(city)
	_key(sandbox, KEY_F5)
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console lines after pressing F5 in %CodeInput")
	_expect_unchanged(city, before, "After pressing F5")
	# The code run is the one typed: its first line plays after one slot.
	advance_clock(sandbox, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "tick"] as Array[String], "Console lines after F5 and %ClockBar.Advance(0.2)")


# --- Saving and launch (AC-24 to AC-29) ------------------------------------------------------------

func AC24_first_launch_applies_the_sample_and_writes_nothing() -> void:
	var folder := check_folder()
	var sandbox := open_sandbox(folder)
	var editor := _editor(sandbox)
	if editor == null:
		return
	expect_eq(console_lines_of(editor), [] as Array[String], "Console lines at a first launch")
	expect_eq(_entries_in(folder), [] as Array[String], "Files in the save folder at a first launch")
	# Spec 031: the sample's var and print take the first two slots.
	if not advance_clock(sandbox, 2 * SLOT_SECONDS):
		return
	expect_eq(console_lines_of(editor), ["Hello, world!"] as Array[String], "Console lines after %ClockBar.Advance(0.4)")
	advance_clock(sandbox, 10.0)
	expect_eq(_entries_in(folder), [] as Array[String], "Files in the save folder after a month (A5: nothing is written at launch)")


func AC24_A5_a_first_launch_with_a_folder_that_does_not_exist_writes_nothing() -> void:
	var folder := check_folder_path()
	var sandbox := open_sandbox(folder)
	if _editor(sandbox) == null:
		return
	advance_clock(sandbox, 10.0)
	expect(not DirAccess.dir_exists_absolute(folder) and not FileAccess.file_exists(folder),
			"The save folder was created at launch or by the monthly run; only a successful Apply writes (A4, A5).")


const AC25_MAIN := "import Bus\nprint(Bus.add(2))"


func AC25_launch_applies_the_saved_code_and_writes_nothing() -> void:
	var folder := check_folder()
	_write(folder, "main.ai", AC25_MAIN)
	_write(folder, "Bus.ai", _new_class_source("Bus"))
	var sandbox := open_sandbox(folder)
	var editor := _editor(sandbox)
	if editor == null:
		return
	expect_eq(console_lines_of(editor), [] as Array[String], "Console lines at launch")
	# Spec 031: Bus's attribute set-up, the print line, then Bus.add's two lines: 2 is printed in the fourth slot.
	if not advance_clock(sandbox, 4 * SLOT_SECONDS):
		return
	expect_eq(console_lines_of(editor), ["2"] as Array[String], "Console lines after %ClockBar.Advance(0.8)")
	advance_clock(sandbox, 10.0)
	expect_eq(_entries_in(folder), ["Bus.ai", "main.ai"] as Array[String], "Files in the save folder after launch and a month")
	_expect_file(folder, "main.ai", AC25_MAIN, "after launch and a month")
	_expect_file(folder, "Bus.ai", _new_class_source("Bus"), "after launch and a month")


## AC-26 steps 1 to 4. Each step's expectations are reported; returns the folder, or "" when a step could not be done.
func _ac26(through_step: int) -> String:
	var folder := check_folder()
	var sandbox := open_sandbox(folder)
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	if code == null:
		return ""
	# 1.
	code.text = "print(\"draft\")"
	if not _create(editor, "traffic lights") or not _open_file(editor, "main.ai"):
		return ""
	expect_eq(_entries_in(folder), [] as Array[String], "Step 1: files in the save folder after typing, creating traffic lights and opening main.ai again")
	if through_step < 2:
		return folder
	# 2.
	if not press_apply(editor):
		return ""
	expect_eq(_entries_in(folder), ["TrafficLights.ai", "main.ai"] as Array[String], "Step 2: files in the save folder after Apply")
	_expect_file(folder, "main.ai", "print(\"draft\")", "step 2, after Apply")
	_expect_file(folder, "TrafficLights.ai", _new_class_source("TrafficLights"), "step 2, after Apply")
	if through_step < 3:
		return folder
	# 3.
	code.text = "if 1 > 0"
	press_apply(editor)
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("main.ai:1:"),
			"Step 3: the console after applying `if 1 > 0`: expected one error line starting with main.ai:1:, got %s." % [lines])
	_expect_file(folder, "main.ai", "print(\"draft\")", "step 3, after the failed Apply")
	if through_step < 4:
		return folder
	# 4.
	code.text = "print(\"later\")"
	sandbox.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	_expect_file(folder, "main.ai", "print(\"draft\")", "step 4, after the close request")
	sandbox.get_parent().remove_child(sandbox)
	sandbox.free()
	_expect_file(folder, "main.ai", "print(\"draft\")", "step 4, after the sandbox left the tree and was freed")
	expect_eq(_entries_in(folder), ["TrafficLights.ai", "main.ai"] as Array[String], "Step 4: files in the save folder after quitting")
	return folder


func AC26_only_a_successful_Apply_saves() -> void:
	_ac26(4)


func AC27_unapplied_edits_are_lost_and_the_applied_code_comes_back() -> void:
	var folder := _ac26(4)
	if folder == "":
		return
	var sandbox := open_sandbox(folder)
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	if code == null:
		return
	expect_eq(code.text, "print(\"draft\")", "%CodeInput.text in a new sandbox on the same folder")
	advance_clock(sandbox, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), ["draft"] as Array[String], "Console lines after %ClockBar.Advance(0.2)")


## A4: "it writes every project file whose text differs from what is on disk (spec 010 S6)": a second Apply of the
## same code writes nothing again. The check overwrites main.ai with other bytes of its own between the two Applies;
## the game still remembers the text it wrote, so it does not write main.ai again.
func AC26_A4_an_Apply_writes_only_files_whose_text_changed() -> void:
	var folder := check_folder()
	var sandbox := open_sandbox(folder)
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(1)"
	if not _create(editor, "bus") or not _open_file(editor, "main.ai") or not press_apply(editor):
		return
	_expect_file(folder, "main.ai", "print(1)", "after the first Apply")
	_write(folder, "Bus.ai", "outside")
	code.text = "print(2)"
	press_apply(editor)
	_expect_file(folder, "main.ai", "print(2)", "after the second Apply")
	_expect_file(folder, "Bus.ai", "outside", "after the second Apply (Bus.ai unchanged in the game since the first Apply)")


## A4: "A failed Apply (Lex or Parse error) saves nothing", also a file it never wrote before, such as a new file.
func AC26_A4_a_failed_Apply_writes_no_file_at_all() -> void:
	var folder := check_folder()
	var sandbox := open_sandbox(folder)
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	if code == null:
		return
	if not _create(editor, "bus") or not _open_file(editor, "main.ai"):
		return
	code.text = "print(\"abc)"
	press_apply(editor)
	expect_eq(_entries_in(folder), [] as Array[String], "Files in the save folder after an Apply with a Lex error")


func AC28_save_failures_are_shown_after_the_Applied_line_and_the_code_is_applied_all_the_same() -> void:
	var blocker := check_folder().path_join("blocker.txt")
	_write(blocker.get_base_dir(), "blocker.txt", "blocker")
	var sandbox := open_sandbox(blocker.path_join("project"))
	var editor := _editor(sandbox)
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(1)"
	for press: String in ["first", "second"]:
		press_apply(editor)
		var lines := console_lines_of(editor)
		expect(lines.size() == 2 and lines[0] == APPLIED_LINE and lines[1].contains("main.ai"),
				"Console after the %s Apply with an unwritable folder: expected the Applied line, then a line naming main.ai; got %s." % [press, lines])
		if press == "first":
			# Spec 031: print(1) is the applied code's first slot.
			advance_clock(sandbox, SLOT_SECONDS)
			var after := console_lines_of(editor)
			expect(after.size() == 3 and after[2] == "1",
					"Console after %%ClockBar.Advance(0.2): expected the two lines above, then 1 (the code was applied all the same); got %s." % [after])
	expect_eq(FileAccess.get_file_as_string(blocker), "blocker", "blocker.txt after the Applies")


func AC29_the_code_editor_has_no_AutosaveDelay_property() -> void:
	if not ResourceLoader.exists(EDITOR_SCENE):
		problem("%s does not exist." % EDITOR_SCENE)
		return
	var editor := (load(EDITOR_SCENE) as PackedScene).instantiate()
	expect(not "AutosaveDelay" in editor, "The code editor (the root of %s) still has a property AutosaveDelay." % EDITOR_SCENE)
	# Never in the tree, but freed with a folder of the check's own all the same.
	use_own_save_folder(editor)
	editor.free()


# --- Helpers ---------------------------------------------------------------------------------------

## %CodeEditor of a copy of the sandbox, reached through %CodeEditorWindow (spec 011 W1).
func _editor(sandbox: Node) -> Node:
	return sandbox_editor(sandbox)


## Spec 017 ("Changes to earlier specs"): expand() pays its build cost from Economy.budget, so a check that expects
## Housing.expand() to build every month gives %City far more money than the houses and the month steps can take.
const ENOUGH_MONEY := 1000000.0


func _with_money(city: Node) -> void:
	if not "EconomyBudget" in city:
		problem("%City has no property EconomyBudget.")
		return
	city.set("EconomyBudget", ENOUGH_MONEY)


func _city(sandbox: Node) -> Node:
	if sandbox == null:
		return null
	var city := sandbox.get_node_or_null("%City")
	if city == null:
		problem("The sandbox has no node with the scene-unique name City.")
	return city


## A part of the clock bar by its scene-unique name: from the sandbox root first, then through %ClockBar (spec 012).
func _clock_part(sandbox: Node, node_name: String) -> Node:
	if sandbox == null:
		return null
	var node := sandbox.get_node_or_null("%" + node_name)
	if node == null:
		var bar := sandbox.get_node_or_null("%ClockBar")
		if bar != null:
			node = bar.get_node_or_null("%" + node_name)
	if node == null:
		problem("Neither the sandbox nor %%ClockBar has a node with the scene-unique name %s." % node_name)
	return node


func _code_input(editor: Node) -> CodeEdit:
	if editor == null:
		return null
	var node := editor.get_node_or_null("%CodeInput")
	if node == null or not node is CodeEdit:
		problem("%CodeEditor has no CodeEdit with the scene-unique name CodeInput.")
		return null
	return node as CodeEdit


func _values(city: Node) -> Dictionary:
	var values := {}
	for name in CITY_PROPERTIES:
		values[name] = city.get(name) if name in city else null
	return values


func _expect_unchanged(city: Node, before: Dictionary, when: String) -> void:
	var now := _values(city)
	for name: String in before:
		if typeof(now[name]) != typeof(before[name]) or now[name] != before[name]:
			problem("%s: %%City.%s changed from %s to %s." % [when, name, before[name], now[name]])


## Pushes a key press and its release (no modifier) into the sandbox's viewport, the way a key press arrives.
func _key(sandbox: Node, keycode: Key) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = keycode
		event.physical_keycode = keycode
		event.pressed = pressed
		sandbox.get_viewport().push_input(event)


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


## The file `name` in `folder` holds exactly the UTF-8 bytes of `expected`.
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
