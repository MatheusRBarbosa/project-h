extends "res://tests/godot/spec068_deep_debt.gd"
## Spec 070 - run_once: a block of one-time instructions in main.ai, run only by a run_once button in the Files card.
## The criteria about the game: AC-2 to AC-18 and AC-22 to AC-25 as the player sees them (console lines, the buttons'
## words, the save folder, the failed city, the layout, the keyword colour, writing the suggestion). The language and the
## runner (AC-1 to AC-21, AC-25 to AC-27 on Scripting) are in game/tests/ProjectH.Scripting.Tests/RunOnce/.
##
## This script extends spec 068's checks for their failed-city flow (_d_open_city, _d_fail, _d_press_new_city,
## _d_live_stage) and, through spec 054 and spec 028, real frames. It runs only its own checks (`_run_all` below); every
## helper and constant of its own starts with _r_ or RO_, so none hides one of the scripts it extends.
##
## As the spec says, and how these checks read it (spec 031's conventions):
## - "the City stage" is a new copy of CityStage.tscn (open_city_stage) with its own empty save folder and %City's budget
##   100000; the sample is applied at launch, so each check first presses Stop (%ApplyButton reading Stop), unless it says
##   otherwise (_r_fresh). The sandbox is the same on Sandbox.tscn (_r_fresh_sandbox);
## - "click" is emitting %RunOnceButton's `pressed`, as spec 031's checks press %RunButton; keys are pushed into the
##   stage's viewport; time passes through %ClockBar.Advance(realSeconds) at 1x, one slot being 0.2 clock seconds;
## - "the console" is %Console's lines (console_lines_of); the runner's mode is %CodeEditor.RunnerMode, the mode's name
##   ("None", "Once", "Always", "RunOnceBlock"), as spec 031's contract gives it;
## - "the buttons read" is "<%RunOnceButton> / <%RunButton> / <%ApplyButton>";
## - "highlighted lines" are spec 032's: the lines of %CodeInput whose background is the Run line colour #FFF4C2.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec070_run_once.gd

const RO_BUDGET := 100000.0

## Rule 6: the console lines of a click.
const RO_RUN_ONCE_LINE := "Running the run_once block."
const RO_NO_BLOCK_LINE := "main.ai has no run_once: block."

## Rule 5, rule 9: the button's word when it does not read Stop.
const RO_RUN_ONCE_WORD := "run_once"

## Spec 032 H3: the Run line colour.
const RO_RUN_LINE := "#FFF4C2"

## Spec 003: the Keyword colour, and the Accent look of the Files card's buttons (spec 031 AC-1).
const RO_KEYWORD := "#9B2393"
const RO_ACCENT := "#007AFF"
const RO_ACCENT_HOVER := "#3395FF"
const RO_ACCENT_PRESSED := "#0062CC"
const RO_ON_ACCENT := "#FFFFFF"
const RO_BUTTON_RADIUS := 6

## AC-23: "show whole" is judged within half a game unit.
const RO_PX := 0.5

## AC-2's main.ai.
const RO_AC2_MAIN := "print(\"a\")\nrun_once:\n    print(\"s\")\nprint(\"b\")"

## AC-6's files.
const RO_BANK_CLASS := "class Bank:\n    var balance = 100\n    function withdraw(amount):\n        this.balance = this.balance - amount\n        return this.balance"
const RO_BANK_MAIN := "import Bank\nrun_once:\n    print(Bank.withdraw(10))"

## AC-7's main.ai.
const RO_AC7_MAIN := "import Housing\nrun_once:\n    Housing.expand()\nprint(Housing.building_count)"

## A block that plays until stopped, after building one house, for AC-14 and AC-15.
const RO_PLAYING_BLOCK := "import Housing\nrun_once:\n    Housing.expand()\n    while true:\n        print(\"tick\")\nprint(\"m\")"

## An applied program that prints A once a month, for AC-11 to AC-13.
const RO_APPLIED := "print(\"A\")\nwait_month()"

## AC-17's saved main.ai.
const RO_SAVED_WITH_BLOCK := "run_once:\n    print(\"s\")\nprint(\"m\")\nwait_month()"

const RUN_ONCE_CHECKS: Array[String] = [
	"AC2_Run_skips_the_block_printing_a_and_b_then_Finished",
	"AC2_R3_Run_never_highlights_the_header_or_the_lines_of_the_block",
	"AC3_three_passes_of_Apply_print_a_b_a_b_a_b_and_never_s",
	"AC4_a_Parse_error_inside_the_block_fails_Run_and_Apply_at_main_ai_2",
	"AC4_a_line_of_the_block_that_divides_by_zero_never_runs_in_a_Run",
	"AC5_a_click_replaces_the_console_runs_the_block_once_then_Finished",
	"AC5_R7_the_running_line_tint_follows_the_block_and_goes_at_the_end",
	"AC5_R5_with_a_class_file_open_the_button_acts_on_main_ai",
	"AC6_the_imported_class_is_set_up_before_the_block_and_90_is_printed",
	"AC7_each_click_builds_one_house_and_Apply_never_runs_the_block",
	"AC8_a_Runtime_error_in_the_block_ends_it_with_no_Finished",
	"AC9_a_var_of_the_block_prints_1",
	"AC9_a_top_level_variable_of_main_ai_is_an_unknown_name_in_the_block",
	"AC9_a_function_of_main_ai_prints_7",
	"AC10_wait_month_in_the_block_waits_for_the_next_month_and_the_button_reads_Stop",
	"AC11_with_no_block_the_console_says_so_and_the_applied_program_goes_on",
	"AC12_a_Parse_error_in_main_ai_shows_it_and_the_applied_program_goes_on",
	"AC12_a_Parse_error_in_an_imported_file_shows_it_and_the_applied_program_goes_on",
	"AC13_a_click_drops_the_applied_program_which_does_not_come_back",
	"AC14_clicking_the_button_reading_Stop_stops_the_block_and_its_changes_stay",
	"AC14_shift_F5_stops_the_block_and_its_changes_stay",
	"AC15_F5_while_the_block_plays_starts_main_ai_once",
	"AC15_Run_while_the_block_plays_starts_main_ai_once",
	"AC15_Apply_while_the_block_plays_starts_the_applied_program",
	"AC16_an_edited_block_never_applied_runs_and_no_file_in_the_folder_changes",
	"AC17_at_launch_the_applied_passes_never_print_the_blocks_s",
	"AC17_after_Start_a_new_city_on_a_failed_city_the_applied_passes_never_print_s",
	"AC18_after_the_failure_the_button_is_disabled_and_a_click_does_nothing",
	"AC18_after_Start_a_new_city_the_button_is_enabled_and_runs_the_block",
	"AC18_on_the_sandbox_a_failed_city_leaves_the_button_enabled",
	"AC22_on_the_sandbox_a_click_runs_the_block_as_in_AC5",
	"AC22_on_the_sandbox_each_click_builds_one_house_as_in_AC7",
	"AC23_RunOnceButton_is_a_Button_in_the_title_row_between_FilesTitle_and_RunButton",
	"AC23_the_three_buttons_have_the_Accent_look",
	"AC23_with_the_Files_card_at_its_narrowest_the_title_and_the_three_buttons_show_whole",
	"AC24_run_once_is_drawn_in_the_Keyword_colour",
	"AC25_the_list_of_an_empty_main_ai_offers_run_once_with_the_keyword_icon",
	"AC25_writing_run_once_after_run_writes_run_once_with_no_brackets",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in RUN_ONCE_CHECKS:
		_problems = PackedStringArray()
		use_default_window_size()
		print("##BEGIN|%s" % check)
		await call(check)
		_report(check)
		await _d_release_keys()
		await _release_everything()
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


# --- AC-2 to AC-4: Run and Apply skip the block ---------------------------------------------------------------------

func AC2_Run_skips_the_block_printing_a_and_b_then_Finished() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = RO_AC2_MAIN
	if not press_editor_button(editor, "RunButton"):
		return
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console right after pressing Run")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "a"] as Array[String], "Console after %ClockBar.Advance(0.2)")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "a", "b"] as Array[String], "Console after another %ClockBar.Advance(0.2)")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "a", "b", FINISHED_LINE] as Array[String],
			"Console after a third %ClockBar.Advance(0.2): the end of the pass")
	_r_expect_state(editor, "run_once / Run / Apply", "None", "After the Run ended")


func AC2_R3_Run_never_highlights_the_header_or_the_lines_of_the_block() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = RO_AC2_MAIN
	if not press_editor_button(editor, "RunButton"):
		return
	advance_clock(stage, SLOT_SECONDS)
	_r_expect_highlighted(code, [1], "After the Run's first slot")
	advance_clock(stage, SLOT_SECONDS)
	_r_expect_highlighted(code, [4], "After the Run's second slot (lines 2 and 3 take none)")
	advance_clock(stage, SLOT_SECONDS)
	_r_expect_highlighted(code, [], "After the end of the pass")


func AC3_three_passes_of_Apply_print_a_b_a_b_a_b_and_never_s() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = RO_AC2_MAIN
	if not press_editor_button(editor, "ApplyButton"):
		return
	advance_clock(stage, 9 * SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [APPLIED_LINE, "a", "b", "a", "b", "a", "b"] as Array[String],
			"Console after Apply and %ClockBar.Advance(1.8): three passes of line 1, line 4 and the end")


func AC4_a_Parse_error_inside_the_block_fails_Run_and_Apply_at_main_ai_2() -> void:
	var folder := check_folder()
	var stage := _r_fresh(folder)
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = "run_once:\n    print(\"s\""
	for button_name: String in ["RunButton", "ApplyButton"]:
		if not press_editor_button(editor, button_name):
			return
		var lines := console_lines_of(editor)
		expect(lines.size() == 1 and lines[0].begins_with("main.ai:2:"),
				"Console after pressing %%%s with a Parse error in the block: expected one line starting with main.ai:2:, got %s." % [button_name, lines])
		_r_expect_state(editor, "run_once / Run / Apply", "None", "After pressing %%%s with a Parse error in the block (nothing starts)" % button_name)
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor).size(), 1, "Console lines after %ClockBar.Advance(1): nothing runs")
	expect_eq(_r_entries_in(folder), [] as Array[String], "Files in the save folder after the failed Apply")


func AC4_a_line_of_the_block_that_divides_by_zero_never_runs_in_a_Run() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	if editor == null:
		return
	run_once(editor, "run_once:\n    print(1 / 0)\nprint(\"x\")")
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "x", FINISHED_LINE] as Array[String], "Console after the Run ended")


# --- AC-5 to AC-10: the click --------------------------------------------------------------------------------------

func AC5_a_click_replaces_the_console_runs_the_block_once_then_Finished() -> void:
	_r_ac5(_r_fresh())


## AC-5 on a stage whose sample is stopped.
func _r_ac5(stage: Node) -> void:
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = "print(\"old\")"
	run_once(editor)
	code.text = RO_AC2_MAIN
	if not _r_click(editor):
		return
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE] as Array[String], "Console right after the click (replaced)")
	_r_expect_state(editor, "Stop / Run / Apply", "RunOnceBlock", "Right after the click")
	advance_clock(stage, 0.1)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE] as Array[String], "Console after %ClockBar.Advance(0.1)")
	advance_clock(stage, 0.1)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s"] as Array[String], "Console after another %ClockBar.Advance(0.1): 0.2 after the click")
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s", FINISHED_LINE] as Array[String], "Console after the end slot")
	_r_expect_state(editor, "run_once / Run / Apply", "None", "After the block ended")
	advance_clock(stage, 5.0)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s", FINISHED_LINE] as Array[String], "Console after %ClockBar.Advance(5): nothing more")


func AC5_R7_the_running_line_tint_follows_the_block_and_goes_at_the_end() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = "print(\"a\")\nrun_once:\n    print(\"s\")\n    print(\"t\")\nprint(\"b\")"
	if not _r_click(editor):
		return
	_r_expect_highlighted(code, [], "Right after the click")
	advance_clock(stage, SLOT_SECONDS)
	_r_expect_highlighted(code, [3], "After the block's first slot")
	advance_clock(stage, SLOT_SECONDS)
	_r_expect_highlighted(code, [4], "After the block's second slot")
	advance_clock(stage, SLOT_SECONDS)
	_r_expect_highlighted(code, [], "After the end slot")


func AC5_R5_with_a_class_file_open_the_button_acts_on_main_ai() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = RO_AC2_MAIN
	if not _r_create(editor, "bus"):
		return
	if not _r_click(editor):
		return
	advance_clock(stage, 2 * SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s", FINISHED_LINE] as Array[String],
			"Console after the click with Bus.ai open and %ClockBar.Advance(0.4)")


func AC6_the_imported_class_is_set_up_before_the_block_and_90_is_printed() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null or not _r_create(editor, "bank"):
		return
	code.text = RO_BANK_CLASS
	if not _r_open_file(editor, "main.ai"):
		return
	code.text = RO_BANK_MAIN
	if not _r_click(editor):
		return
	advance_clock(stage, SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE] as Array[String], "Console after the first slot (Bank.ai's attribute)")
	advance_clock(stage, 2.0)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "90", FINISHED_LINE] as Array[String], "Console after %ClockBar.Advance(2)")


func AC7_each_click_builds_one_house_and_Apply_never_runs_the_block() -> void:
	_r_ac7(_r_fresh())


## AC-7 on a stage whose sample is stopped.
func _r_ac7(stage: Node) -> void:
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	var city := _r_unique(stage, "City")
	if code == null or city == null:
		return
	var n: int = city.get("HousingBuildingCount")
	code.text = RO_AC7_MAIN
	if not _r_click(editor):
		return
	advance_clock(stage, 1.0)
	expect_eq(city.get("HousingBuildingCount"), n + 1, "%%City.HousingBuildingCount after the first click and its block (it was %d)" % n)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, FINISHED_LINE] as Array[String], "Console after the first click's block")
	if not _r_click(editor):
		return
	advance_clock(stage, 1.0)
	expect_eq(city.get("HousingBuildingCount"), n + 2, "%%City.HousingBuildingCount after the second click and its block (it was %d)" % n)
	if not press_editor_button(editor, "ApplyButton"):
		return
	advance_clock(stage, 6 * SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [APPLIED_LINE, str(n + 2), str(n + 2), str(n + 2)] as Array[String],
			"Console after Apply and three passes")
	expect_eq(city.get("HousingBuildingCount"), n + 2, "%City.HousingBuildingCount after three passes of Apply")


func AC8_a_Runtime_error_in_the_block_ends_it_with_no_Finished() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = "run_once:\n    print(1 / 0)\n    print(\"after\")"
	if not _r_click(editor):
		return
	advance_clock(stage, 2.0)
	var lines := console_lines_of(editor)
	expect(lines.size() == 2 and lines[0] == RO_RUN_ONCE_LINE and lines[1].begins_with("main.ai:2:"),
			"Console after the click and %%ClockBar.Advance(2): expected `%s` then one line starting with main.ai:2: (no after, no Finished.), got %s." % [RO_RUN_ONCE_LINE, lines])
	_r_expect_state(editor, "run_once / Run / Apply", "None", "After the Runtime error ended the block")


func AC9_a_var_of_the_block_prints_1() -> void:
	_r_expect_block_prints("run_once:\n    var x = 1\n    print(x)", ["1", FINISHED_LINE])


func AC9_a_top_level_variable_of_main_ai_is_an_unknown_name_in_the_block() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = "var n = 5\nrun_once:\n    print(n)"
	if not _r_click(editor):
		return
	advance_clock(stage, 2.0)
	var lines := console_lines_of(editor)
	expect(lines.size() == 2 and lines[0] == RO_RUN_ONCE_LINE and lines[1].begins_with("main.ai:3:"),
			"Console after the click: expected `%s` then the unknown-name error for n starting with main.ai:3:, got %s." % [RO_RUN_ONCE_LINE, lines])
	_r_expect_state(editor, "run_once / Run / Apply", "None", "After the error ended the block")


func AC9_a_function_of_main_ai_prints_7() -> void:
	_r_expect_block_prints("function f():\n    return 7\nrun_once:\n    print(f())", ["7", FINISHED_LINE])


func AC10_wait_month_in_the_block_waits_for_the_next_month_and_the_button_reads_Stop() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = "run_once:\n    print(\"s1\")\n    wait_month()\n    print(\"s2\")"
	if not _r_click(editor):
		return
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s1"] as Array[String], "Console after %ClockBar.Advance(1)")
	advance_clock(stage, 5.0)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s1"] as Array[String], "Console after a further %ClockBar.Advance(5), still in January")
	_r_expect_state(editor, "Stop / Run / Apply", "RunOnceBlock", "While the block waits for the month")
	advance_clock(stage, 4.0)
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s1", "s2", FINISHED_LINE] as Array[String],
			"Console after February began and %ClockBar.Advance(1)")
	_r_expect_state(editor, "run_once / Run / Apply", "None", "After the block ended")


# --- AC-11 to AC-16: the click and what runs ------------------------------------------------------------------------

func AC11_with_no_block_the_console_says_so_and_the_applied_program_goes_on() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null or not _r_apply_and_wait(stage, editor):
		return
	code.text = "print(\"B\")"
	if not _r_click(editor):
		return
	expect_eq(console_lines_of(editor), [RO_NO_BLOCK_LINE] as Array[String], "Console after the click on a main.ai with no block")
	_r_expect_state(editor, "run_once / Run / Stop", "Always", "After the click on a main.ai with no block (the applied program goes on)")
	_r_expect_goes_on(stage, editor, [RO_NO_BLOCK_LINE])


func AC12_a_Parse_error_in_main_ai_shows_it_and_the_applied_program_goes_on() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null or not _r_apply_and_wait(stage, editor):
		return
	code.text = "run_once:\n    print(1"
	if not _r_click(editor):
		return
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("main.ai:2:"),
			"Console after the click with a Parse error in main.ai: expected one line starting with main.ai:2:, got %s." % [lines])
	_r_expect_state(editor, "run_once / Run / Stop", "Always", "After the failed click (the applied program goes on)")
	_r_expect_goes_on(stage, editor, lines)


func AC12_a_Parse_error_in_an_imported_file_shows_it_and_the_applied_program_goes_on() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null or not _r_create(editor, "bank") or not _r_open_file(editor, "main.ai"):
		return
	if not _r_apply_and_wait(stage, editor):
		return
	if not _r_open_file(editor, "Bank.ai"):
		return
	code.text = "class Bank:\n    var balance = ("
	if not _r_open_file(editor, "main.ai"):
		return
	code.text = "import Bank\nrun_once:\n    print(Bank.balance)"
	if not _r_click(editor):
		return
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("Bank.ai:2:"),
			"Console after the click with a Parse error in Bank.ai: expected one line starting with Bank.ai:2:, got %s." % [lines])
	_r_expect_state(editor, "run_once / Run / Stop", "Always", "After the failed click (the applied program goes on)")
	_r_expect_goes_on(stage, editor, lines)


func AC13_a_click_drops_the_applied_program_which_does_not_come_back() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = "print(\"A\")"
	if not press_editor_button(editor, "ApplyButton"):
		return
	advance_clock(stage, SLOT_SECONDS)
	code.text = "print(\"A\")\nrun_once:\n    print(\"s\")"
	if not _r_click(editor):
		return
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE] as Array[String], "Console right after the click")
	_r_expect_state(editor, "Stop / Run / Apply", "RunOnceBlock", "Right after the click (the applied program is dropped)")
	advance_clock(stage, 2 * SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s", FINISHED_LINE] as Array[String], "Console after the block")
	_r_expect_state(editor, "run_once / Run / Apply", "None", "After the block ended")
	advance_clock(stage, 2.0)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s", FINISHED_LINE] as Array[String],
			"Console after %ClockBar.Advance(2): the applied program does not come back")


func AC14_clicking_the_button_reading_Stop_stops_the_block_and_its_changes_stay() -> void:
	_r_ac14(func(_stage: Node, editor: Node) -> void: _r_click(editor), "clicking %RunOnceButton reading Stop")


func AC14_shift_F5_stops_the_block_and_its_changes_stay() -> void:
	_r_ac14(func(stage: Node, _editor: Node) -> void: _r_key(stage, KEY_F5, true), "Shift+F5")


## AC-14: the block builds a house and plays until `stop` is done; then Stopped. is added, nothing runs and the house stays.
func _r_ac14(stop: Callable, how: String) -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	var city := _r_unique(stage, "City")
	if code == null or city == null:
		return
	var n: int = city.get("HousingBuildingCount")
	code.text = RO_PLAYING_BLOCK
	code.grab_focus()
	if not _r_click(editor):
		return
	advance_clock(stage, 4 * SLOT_SECONDS)
	_r_expect_state(editor, "Stop / Run / Apply", "RunOnceBlock", "Setup: while the block plays")
	var lines := console_lines_of(editor)
	stop.call(stage, editor)
	var expected := lines.duplicate()
	expected.append(STOPPED_LINE)
	expect_eq(console_lines_of(editor), expected, "Console after %s" % how)
	_r_expect_state(editor, "run_once / Run / Apply", "None", "After %s" % how)
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), expected, "Console after %s and %%ClockBar.Advance(1)" % how)
	expect_eq(city.get("HousingBuildingCount"), n + 1, "%%City.HousingBuildingCount after %s (the house the block built stays)" % how)


func AC15_F5_while_the_block_plays_starts_main_ai_once() -> void:
	_r_ac15(func(stage: Node, _editor: Node) -> void: _r_key(stage, KEY_F5), "F5")


func AC15_Run_while_the_block_plays_starts_main_ai_once() -> void:
	_r_ac15(func(_stage: Node, editor: Node) -> void: press_editor_button(editor, "RunButton"), "pressing %RunButton")


## AC-15: while the block plays, `start` starts main.ai once in its place.
func _r_ac15(start: Callable, how: String) -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = RO_PLAYING_BLOCK
	code.grab_focus()
	if not _r_click(editor):
		return
	advance_clock(stage, 4 * SLOT_SECONDS)
	start.call(stage, editor)
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console after %s while the block plays" % how)
	_r_expect_state(editor, "run_once / Stop / Apply", "Once", "After %s while the block plays" % how)
	advance_clock(stage, 2 * SLOT_SECONDS + 1.0)
	expect_eq(console_lines_of(editor), [RUNNING_LINE, "m", FINISHED_LINE] as Array[String], "Console once the Run ended")


func AC15_Apply_while_the_block_plays_starts_the_applied_program() -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = RO_PLAYING_BLOCK
	if not _r_click(editor):
		return
	advance_clock(stage, 4 * SLOT_SECONDS)
	if not press_editor_button(editor, "ApplyButton"):
		return
	expect_eq(console_lines_of(editor), [APPLIED_LINE] as Array[String], "Console after pressing Apply while the block plays")
	_r_expect_state(editor, "run_once / Run / Stop", "Always", "After pressing Apply while the block plays")
	advance_clock(stage, 4 * SLOT_SECONDS)
	expect_eq(console_lines_of(editor), [APPLIED_LINE, "m", "m"] as Array[String], "Console after two passes of the applied program")


func AC16_an_edited_block_never_applied_runs_and_no_file_in_the_folder_changes() -> void:
	var folder := check_folder()
	_r_write(folder, "main.ai", "print(\"saved\")")
	var stage := _r_fresh(folder)
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = "run_once:\n    print(\"edited\")"
	if not _r_click(editor):
		return
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "edited", FINISHED_LINE] as Array[String], "Console after the click on the edited block")
	expect_eq(_r_entries_in(folder), ["main.ai"] as Array[String], "Files in the save folder after the click")
	expect_eq(FileAccess.get_file_as_string(folder.path_join("main.ai")), "print(\"saved\")", "main.ai in the save folder after the click")


# --- AC-17, AC-18: launch, a failed city, a new city ----------------------------------------------------------------

func AC17_at_launch_the_applied_passes_never_print_the_blocks_s() -> void:
	var folder := check_folder()
	_r_write(folder, "main.ai", RO_SAVED_WITH_BLOCK)
	var stage := _r_open(folder)
	var editor := sandbox_editor(stage)
	if editor == null:
		return
	_r_expect_state(editor, "run_once / Run / Stop", "Always", "At launch (the saved main.ai applied)")
	for i in 4:
		advance_clock(stage, 10.0)
	var lines := console_lines_of(editor)
	expect(not lines.has("s"), "The applied program's passes printed s at launch: %s." % [lines])
	expect(lines.count("m") >= 4, "The applied program's passes printed m %d times in 40 seconds, expected at least 4: %s." % [lines.count("m"), lines])


func AC17_after_Start_a_new_city_on_a_failed_city_the_applied_passes_never_print_s() -> void:
	var folder := check_folder()
	_r_write(folder, "main.ai", RO_SAVED_WITH_BLOCK)
	var copy: Node = await _d_open_city(folder)
	if copy == null or not await _d_fail(copy):
		return
	if not await _d_press_new_city(copy):
		return
	var stage := _d_live_stage()
	var editor := sandbox_editor(stage)
	if editor == null:
		return
	expect_eq(_r_mode(editor), "Always", "%CodeEditor.RunnerMode after Start a new city")
	for i in 4:
		advance_clock(stage, 10.0)
		await process_frame
	var lines := console_lines_of(editor)
	expect(not lines.has("s"), "The applied program's passes printed s after Start a new city: %s." % [lines])
	expect(lines.count("m") >= 4, "The applied program's passes printed m %d times in 40 seconds after Start a new city, expected at least 4: %s." % [lines.count("m"), lines])


func AC18_after_the_failure_the_button_is_disabled_and_a_click_does_nothing() -> void:
	var copy: Node = await _d_open_city()
	var editor := sandbox_editor(copy)
	if editor == null or not await _d_fail(copy):
		return
	var button := editor_button(editor, "RunOnceButton")
	var code := _r_code(editor)
	if button == null or code == null:
		return
	expect(button.disabled, "%RunOnceButton is not disabled after the failure.")
	code.text = "run_once:\n    print(\"s\")"
	var before := console_lines_of(editor)
	button.pressed.emit()
	advance_clock(copy, 1.0)
	await process_frame
	expect_eq(console_lines_of(editor), before, "Console after a click on the disabled button and %ClockBar.Advance(1)")
	expect_eq(_r_mode(editor), "None", "%CodeEditor.RunnerMode after a click on the disabled button")


func AC18_after_Start_a_new_city_the_button_is_enabled_and_runs_the_block() -> void:
	var copy: Node = await _d_open_city()
	if copy == null or not await _d_fail(copy):
		return
	if not await _d_press_new_city(copy):
		return
	var stage := _d_live_stage()
	var editor := sandbox_editor(stage)
	var button := editor_button(editor, "RunOnceButton")
	var code := _r_code(editor)
	if button == null or code == null:
		return
	expect(not button.disabled, "%RunOnceButton is still disabled after Start a new city.")
	code.text = "run_once:\n    print(\"s\")"
	button.pressed.emit()
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE] as Array[String], "Console after a click after Start a new city")
	advance_clock(stage, 1.0)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s", FINISHED_LINE] as Array[String], "Console after the block, after Start a new city")


func AC18_on_the_sandbox_a_failed_city_leaves_the_button_enabled() -> void:
	var sandbox := _r_fresh_sandbox()
	var editor := sandbox_editor(sandbox)
	var city := _r_unique(sandbox, "City")
	var button := editor_button(editor, "RunOnceButton")
	var code := _r_code(editor)
	if city == null or button == null or code == null:
		return
	city.set("EconomyBudget", DEEP)
	for i in 8:
		advance_clock(sandbox, 10.0)
		await process_frame
	expect(not button.disabled, "%RunOnceButton is disabled on the sandbox after 8 months below the line.")
	code.text = "run_once:\n    print(\"s\")"
	button.pressed.emit()
	advance_clock(sandbox, 1.0)
	expect_eq(console_lines_of(editor), [RO_RUN_ONCE_LINE, "s", FINISHED_LINE] as Array[String], "Console after a click on the sandbox after 8 months below the line")


# --- AC-22: the sandbox ----------------------------------------------------------------------------------------------

func AC22_on_the_sandbox_a_click_runs_the_block_as_in_AC5() -> void:
	_r_ac5(_r_fresh_sandbox())


func AC22_on_the_sandbox_each_click_builds_one_house_as_in_AC7() -> void:
	_r_ac7(_r_fresh_sandbox())


# --- AC-23: the title row --------------------------------------------------------------------------------------------

func AC23_RunOnceButton_is_a_Button_in_the_title_row_between_FilesTitle_and_RunButton() -> void:
	var stage := _r_open()
	var editor := sandbox_editor(stage)
	var once := editor_button(editor, "RunOnceButton")
	var run := editor_button(editor, "RunButton")
	var apply := editor_button(editor, "ApplyButton")
	var files := _r_unique(editor, "FilesPanel") as Control
	var title := _r_unique(editor, "FilesTitle") as Control
	if once == null or run == null or apply == null or files == null or title == null:
		return
	await _frames(SETTLE_FRAMES)
	expect(files.is_ancestor_of(once), "%RunOnceButton is not inside %FilesPanel.")
	expect(once.get_parent() == run.get_parent() and once.get_index() < run.get_index(),
			"%RunOnceButton is not in the title row of %RunButton, before it (contract: in FilesTitleRow, before %RunButton).")
	expect_eq(once.text, RO_RUN_ONCE_WORD, "%RunOnceButton's text")
	var title_rect := game_rect_of(title)
	var rect := game_rect_of(once)
	expect(rect.position.y < title_rect.end.y and title_rect.position.y < rect.end.y,
			"%%RunOnceButton (at %s) is not on the row of %%FilesTitle (at %s)." % [rect, title_rect])
	expect(title_rect.end.x <= rect.position.x + RO_PX, "%%FilesTitle (at %s) is not left of %%RunOnceButton (at %s)." % [title_rect, rect])
	expect(rect.end.x <= game_rect_of(run).position.x + RO_PX, "%%RunOnceButton (at %s) is not left of %%RunButton (at %s)." % [rect, game_rect_of(run)])
	expect(game_rect_of(run).end.x <= game_rect_of(apply).position.x + RO_PX,
			"%%RunButton (at %s) is not left of %%ApplyButton (at %s)." % [game_rect_of(run), game_rect_of(apply)])


func AC23_the_three_buttons_have_the_Accent_look() -> void:
	var editor := sandbox_editor(_r_open())
	for button_name: String in ["RunOnceButton", "RunButton", "ApplyButton"]:
		var button := editor_button(editor, button_name)
		if button == null:
			continue
		var what := "%" + button_name
		for state: Array in [["normal", RO_ACCENT], ["hover", RO_ACCENT_HOVER], ["pressed", RO_ACCENT_PRESSED]]:
			var box := flat_box(button, state[0], "%s, %s" % [what, state[0]])
			if box != null:
				expect_fill(box, state[1], "%s, %s" % [what, state[0]])
				expect_corner_radius(box, RO_BUTTON_RADIUS, "%s, %s" % [what, state[0]])
				expect_no_border(box, "%s, %s" % [what, state[0]])
		for colour in ["font_color", "font_hover_color", "font_pressed_color"]:
			expect_colour(button.get_theme_color(colour), RO_ON_ACCENT, "%s, %s" % [what, colour])
		expect(button.focus_mode == Control.FOCUS_NONE or draws_nothing(button.get_theme_stylebox("focus")),
				"%s can take keyboard focus and draws an outline when it has it." % what)


## "Dragged to its narrowest": the first divider of the editor's columns (the one at the Files card's right edge) set as
## far left as it goes, the way a drag does, as spec 067's checks drag the right one.
func AC23_with_the_Files_card_at_its_narrowest_the_title_and_the_three_buttons_show_whole() -> void:
	var stage := _r_open()
	var editor := sandbox_editor(stage)
	var files := _r_unique(editor, "FilesPanel") as Control
	var title := _r_unique(editor, "FilesTitle") as Label
	if files == null or title == null:
		return
	var split := files.get_parent() as SplitContainer
	if split == null:
		problem("%FilesPanel's parent is not a SplitContainer, so its divider cannot be dragged.")
		return
	var offsets: PackedInt32Array = split.split_offsets
	if offsets.is_empty():
		split.split_offset = -100000
	else:
		offsets[0] = -100000
		split.split_offsets = offsets
	await _frames(SETTLE_FRAMES)
	var panel := game_rect_of(files)
	expect(panel.size.x <= files.get_combined_minimum_size().x + RO_PX,
			"Setup: dragged to its narrowest, %%FilesPanel is %.1f wide, more than its minimum width %.1f." % [panel.size.x, files.get_combined_minimum_size().x])
	var font := title.get_theme_font("font")
	var needed := font.get_string_size(title.text, HORIZONTAL_ALIGNMENT_LEFT, -1, title.get_theme_font_size("font_size")).x
	var shown := game_rect_of(title)
	expect(shown.size.x + RO_PX >= needed,
			"At the narrowest Files card, %%FilesTitle is %.1f wide, less than its text `%s` needs (%.1f): the title is cut." % [shown.size.x, title.text, needed])
	var rects: Array[Rect2] = [shown]
	for button_name: String in ["RunOnceButton", "RunButton", "ApplyButton"]:
		var button := editor_button(editor, button_name)
		if button == null:
			continue
		var rect := game_rect_of(button)
		expect(rect.size.x + RO_PX >= button.get_combined_minimum_size().x,
				"At the narrowest Files card, %%%s is %.1f wide, less than its minimum %.1f: its word is cut." % [button_name, rect.size.x, button.get_combined_minimum_size().x])
		expect(panel.grow(RO_PX).encloses(rect),
				"At the narrowest Files card, %%%s (at %s) does not lie inside %%FilesPanel (at %s)." % [button_name, rect, panel])
		for other: Rect2 in rects:
			expect(not rect.grow(-RO_PX).intersects(other), "At the narrowest Files card, %%%s (at %s) overlaps %s." % [button_name, rect, other])
		rects.append(rect)


# --- AC-24, AC-25: the editor ----------------------------------------------------------------------------------------

func AC24_run_once_is_drawn_in_the_Keyword_colour() -> void:
	var editor := sandbox_editor(_r_fresh())
	var code := _r_code(editor)
	if code == null:
		return
	code.text = "run_once:\n    print(1)"
	for column in [0, 3, 7]:
		_r_expect_code_colour(code, 0, column, RO_KEYWORD, "`run_once` in `run_once:`")


func AC25_the_list_of_an_empty_main_ai_offers_run_once_with_the_keyword_icon() -> void:
	var editor := sandbox_editor(_r_fresh())
	var code := _r_open_list(editor, "|")
	if code == null:
		return
	var once := _r_option(code, "run_once")
	var function := _r_option(code, "function")
	if once.is_empty() or function.is_empty():
		problem("The list of an empty main.ai lacks run_once or function: its entries are %s." % [_r_entries(code)])
		return
	var a: Texture2D = once.get("icon")
	var b: Texture2D = function.get("icon")
	expect(a != null and (a == b or (b != null and a.resource_path != "" and a.resource_path == b.resource_path)),
			"The entry run_once does not have the keyword icon of the entry function.")


func AC25_writing_run_once_after_run_writes_run_once_with_no_brackets() -> void:
	var editor := sandbox_editor(_r_fresh())
	var code := _r_open_list(editor, "run|")
	if code == null:
		return
	var index := _r_entries(code).find("run_once")
	if index < 0:
		problem("The list for `run` has no entry run_once: its entries are %s." % [_r_entries(code)])
		return
	code.set_code_completion_selected_index(index)
	code.confirm_code_completion()
	expect_eq(code.get_line(0), "run_once", "Line 1 after writing run_once for `run`")
	expect_eq("line %d, after %d characters" % [code.get_caret_line() + 1, code.get_caret_column()], "line 1, after 8 characters",
			"The caret after writing run_once")


# --- Helpers ---------------------------------------------------------------------------------------------------------

## A fresh copy of the City stage with its own save folder (`folder`, or a new empty one) and %City's budget 100000.
func _r_open(folder: String = "") -> Node:
	var stage := open_city_stage(Callable(), folder)
	_r_give_budget(stage)
	return stage


## _r_open, then Stop pressed when %ApplyButton reads Stop (the sample applied at launch).
func _r_fresh(folder: String = "") -> Node:
	var stage := _r_open(folder)
	_r_stop_the_sample(stage)
	return stage


## The same on a fresh copy of the sandbox.
func _r_fresh_sandbox(folder: String = "") -> Node:
	var sandbox := open_sandbox(folder)
	_r_give_budget(sandbox)
	_r_stop_the_sample(sandbox)
	return sandbox


func _r_give_budget(stage: Node) -> void:
	var city := _r_unique(stage, "City")
	if city != null:
		city.set("EconomyBudget", RO_BUDGET)


func _r_stop_the_sample(stage: Node) -> void:
	var editor := sandbox_editor(stage)
	if editor == null:
		return
	var apply: Button = editor.get_node_or_null("%ApplyButton") as Button
	if apply != null and apply.text == STOP_WORD:
		apply.pressed.emit()


func _r_unique(owner_node: Node, node_name: String) -> Node:
	if owner_node == null:
		return null
	var node := owner_node.get_node_or_null("%" + node_name)
	if node == null:
		problem("%s has no node with the scene-unique name %s." % [owner_node.name, node_name])
	return node


func _r_code(editor: Node) -> CodeEdit:
	var node := _r_unique(editor, "CodeInput")
	if node != null and not node is CodeEdit:
		problem("%CodeInput is not a CodeEdit.")
		return null
	return node as CodeEdit


## A click on the run_once button: its `pressed` emitted. False, with the problem reported, when there is no %RunOnceButton.
func _r_click(editor: Node) -> bool:
	return press_editor_button(editor, "RunOnceButton")


## %CodeEditor.RunnerMode, or "(no RunnerMode)" with the problem reported.
func _r_mode(editor: Node) -> String:
	if editor == null:
		return "(no editor)"
	if not "RunnerMode" in editor:
		problem("%CodeEditor has no property RunnerMode readable from GDScript (spec 031 contract).")
		return "(no RunnerMode)"
	return str(editor.get("RunnerMode"))


## The words of the three buttons, "<%RunOnceButton> / <%RunButton> / <%ApplyButton>".
func _r_words(editor: Node) -> String:
	if editor == null:
		return "(no editor)"
	var words: Array[String] = []
	for button_name: String in ["RunOnceButton", "RunButton", "ApplyButton"]:
		var button: Button = editor.get_node_or_null("%" + button_name) as Button
		words.append(button.text if button != null else "(no %%%s)" % button_name)
	return " / ".join(words)


func _r_expect_state(editor: Node, words: String, mode: String, what: String) -> void:
	expect_eq(_r_words(editor), words, "%s: the words of %%RunOnceButton / %%RunButton / %%ApplyButton" % what)
	expect_eq(_r_mode(editor), mode, "%s: %%CodeEditor.RunnerMode" % what)


## The block of `program` printed `printed` (the lines after the Running line) once the click's block has ended.
func _r_expect_block_prints(program: String, printed: Array) -> void:
	var stage := _r_fresh()
	var editor := sandbox_editor(stage)
	var code := _r_code(editor)
	if code == null:
		return
	code.text = program
	if not _r_click(editor):
		return
	advance_clock(stage, 2.0)
	var expected: Array[String] = [RO_RUN_ONCE_LINE]
	for line in printed:
		expected.append(str(line))
	expect_eq(console_lines_of(editor), expected, "Console after the click and %ClockBar.Advance(2)")


## Applies RO_APPLIED and lets it print A and reach wait_month(). False, with the problem reported, when it does not.
func _r_apply_and_wait(stage: Node, editor: Node) -> bool:
	var code := _r_code(editor)
	if code == null:
		return false
	code.text = RO_APPLIED
	if not press_editor_button(editor, "ApplyButton"):
		return false
	advance_clock(stage, 2 * SLOT_SECONDS)
	if console_lines_of(editor) != ([APPLIED_LINE, "A"] as Array[String]):
		problem("Setup: after Apply of print(\"A\") / wait_month() and %%ClockBar.Advance(0.4), the console is %s." % [console_lines_of(editor)])
		return false
	return true


## The applied program of _r_apply_and_wait goes on as it was: it waits for February, then prints A once more.
func _r_expect_goes_on(stage: Node, editor: Node, before: Array[String]) -> void:
	advance_clock(stage, 5.0)
	expect_eq(console_lines_of(editor), before, "Console after %ClockBar.Advance(5): the applied program still waits for the month")
	advance_clock(stage, 5.0)
	advance_clock(stage, 1.0)
	var expected := before.duplicate()
	expected.append("A")
	expect_eq(console_lines_of(editor), expected, "Console once February began and %ClockBar.Advance(1): the applied program goes on")


## Spec 032: the lines of %CodeInput (from 1) whose background is the Run line colour.
func _r_highlighted(code: CodeEdit) -> Array[int]:
	var found: Array[int] = []
	for line in code.get_line_count():
		if _same_colour(code.get_line_background_color(line), Color(RO_RUN_LINE)):
			found.append(line + 1)
	return found


func _r_expect_highlighted(code: CodeEdit, expected: Array, what: String) -> void:
	var wanted: Array[int] = []
	for line in expected:
		wanted.append(int(line))
	var found := _r_highlighted(code)
	if found != wanted:
		problem("%s: expected the highlighted lines of %%CodeInput to be %s, got %s." % [what, wanted, found])


## The colour the code area gives the character at `line`, `column` (both from 0), as spec 003's checks read it.
func _r_expect_code_colour(code: CodeEdit, line: int, column: int, expected: String, what: String) -> void:
	var colour := code.get_theme_color("font_color")
	if code.syntax_highlighter != null:
		var spans := code.syntax_highlighter.get_line_syntax_highlighting(line)
		var start := -1
		for key: int in spans:
			if key <= column and key > start:
				start = key
		if start >= 0:
			colour = spans[start].get("color", colour)
	expect_colour(colour, expected, "%s (line %d, column %d)" % [what, line + 1, column + 1])


## Puts `marked` in %CodeInput, `|` being the caret, and opens the list as Ctrl+Space does (spec 009's checks). Returns %CodeInput.
func _r_open_list(editor: Node, marked: String) -> CodeEdit:
	var code := _r_code(editor)
	if code == null:
		return null
	var at := marked.find("|")
	var before := marked.substr(0, at)
	code.text = before + marked.substr(at + 1)
	code.set_caret_line(before.count("\n"))
	code.set_caret_column(at - (before.rfind("\n") + 1))
	code.request_code_completion(true)
	return code


func _r_entries(code: CodeEdit) -> Array[String]:
	var shown: Array[String] = []
	for option: Dictionary in code.get_code_completion_options():
		shown.append(option["display_text"])
	return shown


func _r_option(code: CodeEdit, shown: String) -> Dictionary:
	for option: Dictionary in code.get_code_completion_options():
		if option["display_text"] == shown:
			return option
	return {}


## Pushes a key press and its release into the stage's viewport (spec 031's checks).
func _r_key(stage: Node, keycode: Key, shift: bool = false) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = keycode
		event.physical_keycode = keycode
		event.shift_pressed = shift
		event.pressed = pressed
		stage.get_viewport().push_input(event)


## New File, type, Create (spec 008). True when the dialog closed and the list grew by one file; the new file is open.
func _r_create(editor: Node, typed: String) -> bool:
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


## Opens a file as a click on its row would (spec 008).
func _r_open_file(editor: Node, file_name: String) -> bool:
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
func _r_write(folder: String, name: String, text: String) -> void:
	DirAccess.make_dir_recursive_absolute(folder)
	var path := folder.path_join(name)
	var file := FileAccess.open(path, FileAccess.WRITE)
	if file == null:
		problem("Setup: could not write %s (%s)." % [path, error_string(FileAccess.get_open_error())])
		return
	file.store_buffer(text.to_utf8_buffer())
	file.close()


## The files and folders directly in `folder`, sorted. Empty when it does not exist.
func _r_entries_in(folder: String) -> Array[String]:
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
