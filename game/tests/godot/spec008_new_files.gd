extends "res://tests/godot/checks.gd"
## Spec 008 - New files in the Files panel.
##
## [Scriptable]: the file list, the menu and the dialog (AC-7, AC-8, AC-10 to AC-16) and Run (AC-17 to AC-20).
## [Look, values Scriptable]: the values of AC-22, AC-23, AC-24 and AC-30. AC-31: the dialog is exclusive. Such a check passing means the value is
## right, not that the screen looks right.
## Checks named AC<n>_F<k>_... check a sentence of rule F<k> that the criterion does not spell out, under the
## criterion that covers that rule.
##
## As the spec says, the harness cannot click or wait, so:
## - "choose New File" is emitting %FilesMenu's `id_pressed` with the id of its entry;
## - "type" is setting %NewFileName.text and emitting its `text_changed`;
## - "Create" is emitting %NewFileDialog's `confirmed`, "Enter" is emitting %NewFileName's `text_submitted`,
##   "Cancel" is emitting %NewFileDialog's `canceled`. These are the signals themselves, not a press of the
##   dialog's buttons, so Godot does not close the dialog on its own: what the spec says happens to the dialog
##   is up to the code that answers the signal;
## - "open a file" is selecting its row in %FileList and emitting `item_selected`;
## - "press Run" is, since spec 031, pressing %RunButton and advancing the clock until the run ends (run_once in
##   checks.gd) in a copy of the sandbox, a place with a clock; what the run printed is the console's lines after
##   `Running main.ai once.`.
## The text of a new file is F8's, written out here (GDScript cannot call ProjectFiles); AC-4 checks that it
## is what ProjectFiles.NewClassSource returns.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec008_new_files.gd

const EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"

## The sample program of spec 002, as spec 031 B11 changed it (checks.gd SAMPLE_MAIN).
const SAMPLE_PROGRAM := SAMPLE_MAIN

# Look values: spec 003's named colours.
const TEXT := "#1D1D1F"
const SECONDARY_TEXT := "#6E6E73"
const LINE_NUMBER := "#8E8E93"
const ERROR := "#D70015"
const SURFACE := "#FFFFFF"
const TAB_FILL := "#E8E8ED"
const HAIRLINE := "#D2D2D7"
const ACCENT := "#007AFF"
const ACCENT_HOVER := "#3395FF"
const ACCENT_PRESSED := "#0062CC"
const ON_ACCENT := "#FFFFFF"
const SELECTION := "#B3D7FF"
const SCROLLBAR_THUMB := "#000000"
const SCROLLBAR_THUMB_OPACITY := 0.25
const SCROLLBAR_THUMB_HOVER_OPACITY := 0.5

# Look values of spec 008, and those of spec 003 it reuses.
const ROW_RADIUS := 6
const HOVERED_ROW_OPACITY := 0.5
const DIALOG_RADIUS := 10
const DIALOG_SHADOW := "#000000"
const DIALOG_SHADOW_OPACITY := 0.2
const DIALOG_SHADOW_WIDTH := 12
const DIALOG_SHADOW_SHIFT := Vector2(0, 4)
const FIELD_RADIUS := 6
const BUTTON_RADIUS := 6
const DISABLED_OPACITY := 0.4
const MENU_RADIUS := 6
const MENU_BORDER_WIDTH := 1
const MENU_HIGHLIGHT_RADIUS := 4
const INTERFACE_TEXT_SIZE := 14
const TITLE_SIZE := 13
const PREVIEW_SIZE := 13
const REGULAR := 400
const SEMI_BOLD := 600

## The 40-letter name of AC-22.
const LONG_NAME := "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"


# --- Files panel: at launch (AC-7) -----------------------------------------------------------------

func AC7_file_list_is_an_ItemList_in_FilesPanel_holding_only_main_ai_selected() -> void:
	var editor := _open_editor()
	var list := _file_list(editor)
	var files := _unique(editor, "FilesPanel")
	if list == null or files == null:
		return
	expect(files.is_ancestor_of(list), "%FileList is not inside %FilesPanel.")
	expect_eq(_items(list), ["main.ai"] as Array[String], "Items of %FileList at launch")
	expect_eq(_selected(list), [0], "Selected items of %FileList at launch (indexes)")


func AC7_file_tab_is_a_TabBar_with_one_tab_titled_main_ai() -> void:
	var tab := _file_tab(_open_editor())
	if tab == null:
		return
	expect_eq(tab.tab_count, 1, "Number of tabs of %FileTab")
	if tab.tab_count >= 1:
		expect_eq(tab.get_tab_title(0), "main.ai", "Title of %FileTab's tab at launch")


## Spec 002 AC-7's check (spec 003 AC-23) holds this already; it stays in AC-7's list here. Spec 010 limits it to an
## empty save folder, which is what _open_editor gives every check.
func AC7_code_input_holds_the_sample_program() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect_eq(code.text, SAMPLE_PROGRAM, "%CodeInput.text at launch")


# --- The menu and the dialog (AC-8) ----------------------------------------------------------------

## Changed by spec 069 (R1 to R3): a right click on a file's row adds Rename and Delete; on the card's empty space or its
## title the menu still shows only New File. So the entries are read after a right click on the title (emitting
## %FilesPanel's gui_input at %FilesTitle's centre, as spec069_rename_and_delete_files.gd does), not as the menu was built.
func AC8_files_menu_is_a_PopupMenu_with_one_entry_New_File() -> void:
	var editor := _open_editor()
	var menu := _files_menu(editor)
	var panel := _unique(editor, "FilesPanel") as Control
	var title := _unique(editor, "FilesTitle") as Control
	if menu == null or panel == null or title == null:
		return
	var event := InputEventMouseButton.new()
	event.button_index = MOUSE_BUTTON_RIGHT
	event.pressed = true
	event.global_position = title.get_global_rect().get_center()
	event.position = panel.get_global_transform().affine_inverse() * event.global_position
	panel.gui_input.emit(event)
	expect(menu.visible, "%FilesMenu is not open after a right click on the Files card's title.")
	var entries: Array[String] = []
	for index in menu.item_count:
		entries.append("---" if menu.is_item_separator(index) else menu.get_item_text(index))
	expect_eq(entries, ["New File"] as Array[String], "Entries of %FilesMenu")


func AC8_choosing_New_File_opens_the_dialog_titled_New_File() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	if dialog == null or _files_menu(editor) == null:
		return
	expect(not dialog.visible, "%NewFileDialog is open before New File is chosen.")
	_choose_new_file(editor)
	expect(dialog.visible, "%NewFileDialog is not open after choosing New File (%FilesMenu's id_pressed).")
	expect_eq(dialog.title, "New File", "Title of %NewFileDialog")


func AC8_the_dialog_buttons_are_Create_and_Cancel() -> void:
	var dialog := _dialog(_open_editor())
	if dialog == null:
		return
	expect_eq(dialog.get_ok_button().text, "Create", "Text of %NewFileDialog's OK button")
	expect_eq(dialog.get_cancel_button().text, "Cancel", "Text of %NewFileDialog's cancel button")


func AC8_the_dialog_opens_with_an_empty_field_an_empty_preview_and_Create_disabled() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	var field := _name_field(editor)
	var preview := _preview(editor)
	if dialog == null or field == null or preview == null:
		return
	expect(dialog.is_ancestor_of(field), "%NewFileName is not inside %NewFileDialog.")
	expect(dialog.is_ancestor_of(preview), "%NewFilePreview is not inside %NewFileDialog.")
	if not _choose_new_file(editor):
		return
	expect_eq(field.text, "", "%NewFileName.text when the dialog opens")
	expect_eq(field.placeholder_text, "Class name", "%NewFileName's placeholder")
	expect_eq(preview.text, "", "%NewFilePreview.text when the dialog opens")
	expect(dialog.get_ok_button().disabled, "Create is enabled when the dialog opens with an empty field.")


func AC8_opening_again_after_typing_and_cancelling_shows_the_field_empty() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	var field := _name_field(editor)
	var preview := _preview(editor)
	if dialog == null or field == null or preview == null:
		return
	if not _choose_new_file(editor):
		return
	_type(editor, "bus")
	dialog.canceled.emit()
	if not _choose_new_file(editor):
		return
	expect_eq(field.text, "", "%NewFileName.text when the dialog opens again after typing bus and cancelling")
	expect_eq(preview.text, "", "%NewFilePreview.text when the dialog opens again")
	expect(dialog.get_ok_button().disabled, "Create is enabled when the dialog opens again with an empty field.")


# --- The preview follows the typing (AC-10) --------------------------------------------------------

func AC10_the_preview_and_Create_follow_the_typing() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	var preview := _preview(editor)
	if dialog == null or preview == null or _name_field(editor) == null:
		return
	if not _choose_new_file(editor):
		return
	# Typed, what the preview shows ("=" exactly, "~" contains ignoring case, "" empty), its colour, Create enabled.
	var rows := [
		["traffic lights", "=", "TrafficLights.ai", SECONDARY_TEXT, true],
		["2 roads", "~", "letter", ERROR, false],
		["population", "~", "Population", ERROR, false],
		["   ", "=", "", "", false],
		["bus", "=", "Bus.ai", SECONDARY_TEXT, true],
	]
	for row: Array in rows:
		var typed: String = row[0]
		_type(editor, typed)
		var what := "After typing \"%s\"" % typed
		if row[1] == "=":
			expect_eq(preview.text, row[2], "%s, %%NewFilePreview.text" % what)
		elif not preview.text.containsn(row[2]):
			problem("%s, %%NewFilePreview.text: expected the problem from NameNewFile, containing \"%s\", got \"%s\"."
					% [what, row[2], preview.text])
		if row[3] != "":
			expect_colour(_text_colour(preview), row[3], "%s, colour of %%NewFilePreview" % what)
		var enabled: bool = row[4]
		expect(dialog.get_ok_button().disabled != enabled,
				"%s, Create is %s; expected it %s." % [what, "disabled" if dialog.get_ok_button().disabled else "enabled",
				"enabled" if enabled else "disabled"])


# --- Create (AC-11) --------------------------------------------------------------------------------

func AC11_create_adds_the_file_and_opens_it_with_the_new_class_text() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	if dialog == null or not _choose_new_file(editor):
		return
	_type(editor, "traffic lights")
	dialog.confirmed.emit()
	_expect_created_traffic_lights(editor, dialog, "After Create")


func AC11_enter_in_the_field_creates_the_file_the_same_way() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	var field := _name_field(editor)
	if dialog == null or field == null or not _choose_new_file(editor):
		return
	_type(editor, "traffic lights")
	field.text_submitted.emit(field.text)
	_expect_created_traffic_lights(editor, dialog, "After Enter (text_submitted)")


# --- Refused names cannot be created (AC-12) -------------------------------------------------------

## AC-12, and F6: "Enter while the name is not valid, or the field is empty, does nothing; the dialog stays open."
func AC12_enter_with_a_refused_or_empty_name_does_nothing() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	var field := _name_field(editor)
	var list := _file_list(editor)
	if dialog == null or field == null or list == null or not _choose_new_file(editor):
		return
	for typed: String in ["2 roads", ""]:
		_type(editor, typed)
		field.text_submitted.emit(field.text)
		var what := "After typing \"%s\" and Enter (text_submitted)" % typed
		expect(dialog.visible, "%s, the dialog is closed; expected it to stay open." % what)
		expect_eq(_items(list), ["main.ai"] as Array[String], "%s, items of %%FileList" % what)
		if not dialog.visible and not _choose_new_file(editor):
			return


## F6: "Enter while the name is not valid, or the field is empty, does nothing; the dialog stays open." Added in
## VERIFY. The check above emits `text_submitted`, which cannot see what the key press itself does to the field:
## here Enter and the next key are real key presses, pushed into the window. "Does nothing" includes that the
## player can go on typing to correct the name, without clicking the field first.
func AC12_F6_after_enter_with_a_refused_or_empty_name_the_field_still_takes_typing() -> void:
	for typed: String in ["2 roads", ""]:
		var editor := _open_editor()
		var dialog := _dialog(editor)
		var field := _name_field(editor)
		if dialog == null or field == null or not _choose_new_file(editor):
			return
		field.grab_focus()
		_press_key(KEY_NONE, "a")
		if field.text != "a":
			problem("Setup: a key press pushed into the window did not reach %%NewFileName (it holds \"%s\"), so this check cannot judge F6." % field.text)
			return
		_type(editor, typed)
		field.caret_column = field.text.length()
		_press_key(KEY_ENTER)
		var what := "After typing \"%s\" and pressing Enter" % typed
		expect(dialog.visible, "%s, the dialog is closed; expected it to stay open." % what)
		_press_key(KEY_NONE, "x")
		expect_eq(field.text, typed + "x", "%s, then the key x, %%NewFileName.text (the field must still take typing)" % what)
		editor.free()


func AC12_an_existing_name_in_another_case_is_refused_in_the_dialog() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	var preview := _preview(editor)
	if dialog == null or preview == null or not _create(editor, "traffic lights"):
		return
	if not _choose_new_file(editor):
		return
	_type(editor, "trafficlights")
	if not preview.text.contains("TrafficLights.ai"):
		problem("After creating TrafficLights.ai and typing \"trafficlights\", %%NewFilePreview.text: expected a problem containing \"TrafficLights.ai\", got \"%s\"."
				% preview.text)
	expect(dialog.get_ok_button().disabled, "After creating TrafficLights.ai and typing \"trafficlights\", Create is enabled.")


# --- Cancel (AC-13) --------------------------------------------------------------------------------

func AC13_cancel_closes_the_dialog_and_changes_nothing() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	var list := _file_list(editor)
	if dialog == null or list == null or not _choose_new_file(editor):
		return
	_type(editor, "bus")
	dialog.canceled.emit()
	expect(not dialog.visible, "After typing bus and Cancel (canceled), %NewFileDialog is still open.")
	expect_eq(_items(list), ["main.ai"] as Array[String], "After Cancel, items of %FileList")
	_expect_open(editor, "main.ai", SAMPLE_PROGRAM, "After Cancel")


# --- Sorted list (AC-14) ---------------------------------------------------------------------------

func AC14_main_ai_first_then_the_files_sorted_by_name() -> void:
	var editor := _open_editor()
	var list := _file_list(editor)
	if list == null:
		return
	for typed: String in ["zebra", "apple", "Mango"]:
		if not _create(editor, typed):
			return
	expect_eq(_items(list), ["main.ai", "Apple.ai", "Mango.ai", "Zebra.ai"] as Array[String],
			"Items of %FileList after creating zebra, apple, Mango")


## F1: "every other file sorted by name, ignoring upper and lower case". In ordinal order BUSStop.ai would
## come before Bus.ai (`U` before `u`); ignoring case, Bus.ai comes first.
func AC14_F1_sorting_ignores_upper_and_lower_case() -> void:
	var editor := _open_editor()
	var list := _file_list(editor)
	if list == null:
		return
	for typed: String in ["BUS stop", "bus"]:
		if not _create(editor, typed):
			return
	expect_eq(_items(list), ["main.ai", "Bus.ai", "BUSStop.ai"] as Array[String],
			"Items of %FileList after creating BUS stop, then bus")


# --- Switching keeps each file's text (AC-15) ------------------------------------------------------

const AC15_MAIN := "print(\"edited main\")"
const AC15_BUS := "class Bus:\n    var seats = 40"


func AC15_switching_files_keeps_each_files_text() -> void:
	var editor := _open_editor()
	var code := _code_input(editor)
	if code == null or _file_list(editor) == null:
		return
	code.text = AC15_MAIN
	if not _create(editor, "bus"):
		return
	code.text = AC15_BUS
	if _open_file(editor, "main.ai"):
		_expect_open(editor, "main.ai", AC15_MAIN, "Step 3, after opening main.ai")
	if _open_file(editor, "Bus.ai"):
		_expect_open(editor, "Bus.ai", AC15_BUS, "Step 4, after opening Bus.ai")


## F2: "Clicking the file that is already open changes nothing", its undo history included.
func AC15_F2_opening_the_file_that_is_already_open_changes_nothing() -> void:
	var editor := _open_editor()
	var code := _code_input(editor)
	if code == null or _file_list(editor) == null:
		return
	code.text = AC15_MAIN
	var could_undo := code.has_undo()
	_open_file(editor, "main.ai")
	_expect_open(editor, "main.ai", AC15_MAIN, "After opening main.ai while it is open")
	expect_eq(code.has_undo(), could_undo, "After opening main.ai while it is open, %CodeInput.has_undo()")


# --- Undo does not cross files (AC-16) -------------------------------------------------------------

func AC16_undo_is_empty_right_after_opening_a_file() -> void:
	var editor := _open_editor()
	var code := _code_input(editor)
	if code == null or _file_list(editor) == null:
		return
	code.text = AC15_MAIN
	if not _create(editor, "bus"):
		return
	code.text = AC15_BUS
	if _open_file(editor, "main.ai"):
		expect(not code.has_undo(), "Right after opening main.ai (AC-15 step 3), %CodeInput.has_undo() is true.")


func AC16_undo_is_empty_right_after_creating_a_file() -> void:
	var editor := _open_editor()
	var code := _code_input(editor)
	if code == null:
		return
	code.text = AC15_MAIN
	if _create(editor, "bus"):
		expect(not code.has_undo(), "Right after creating Bus.ai, %CodeInput.has_undo() is true.")


# --- Run always starts from main.ai (AC-17) --------------------------------------------------------

func AC17_run_from_a_new_open_file_runs_main_ai() -> void:
	var editor := _open_editor_in_sandbox()
	var list := _file_list(editor)
	if list == null or not _create(editor, "traffic lights"):
		return
	expect_eq(_run(editor), ["Hello, world!"] as Array[String], "Console after Run with TrafficLights.ai open")
	expect_eq(_items(list), ["main.ai", "TrafficLights.ai"] as Array[String], "After the run, items of %FileList")
	_expect_open(editor, "TrafficLights.ai", _new_class_source("TrafficLights"), "After the run")
	if _open_file(editor, "main.ai"):
		_expect_open(editor, "main.ai", SAMPLE_PROGRAM, "After the run, opening main.ai")


func AC17_run_with_another_file_open_runs_main_ai_and_its_imports() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	var list := _file_list(editor)
	if code == null or list == null or not _create(editor, "traffic lights"):
		return
	var main := "import TrafficLights\nprint(TrafficLights.add(2))"
	if not _open_file(editor, "main.ai"):
		return
	code.text = main
	if not _open_file(editor, "TrafficLights.ai"):
		return
	expect_eq(_run(editor), ["2"] as Array[String], "Console after Run with TrafficLights.ai open")
	expect_eq(_items(list), ["main.ai", "TrafficLights.ai"] as Array[String], "After the run, items of %FileList")
	_expect_open(editor, "TrafficLights.ai", _new_class_source("TrafficLights"), "After the run")
	if _open_file(editor, "main.ai"):
		_expect_open(editor, "main.ai", main, "After the run, opening main.ai")


# --- The console names the file of an error (AC-18) ------------------------------------------------

const AC18_BUS := "class Bus:\n    function fail():\n        return missing"


func AC18_an_error_in_a_class_file_starts_with_that_files_name() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null or not _create(editor, "bus"):
		return
	code.text = AC18_BUS
	if not _open_file(editor, "main.ai"):
		return
	code.text = "import Bus\nprint(\"a\")\nprint(Bus.fail())"
	var lines := _run(editor)
	expect_eq(lines.size(), 2, "Number of console lines (%s)" % [lines])
	if lines.size() == 2:
		expect_eq(lines[0], "a", "First console line")
		_expect_error_line(lines[1], "Bus.ai:3:16: ")


func AC18_an_error_in_main_ai_still_starts_with_main_ai() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null or not _create(editor, "bus"):
		return
	code.text = AC18_BUS
	if not _open_file(editor, "main.ai"):
		return
	code.text = "print(\"before\")\nprint(missing)"
	var lines := _run(editor)
	expect_eq(lines.size(), 2, "Number of console lines (%s)" % [lines])
	if lines.size() == 2:
		expect_eq(lines[0], "before", "First console line")
		_expect_error_line(lines[1], "main.ai:2:7: ")


# --- A broken file nobody imports (AC-19) ----------------------------------------------------------

func AC19_a_broken_file_that_nobody_imports_does_not_stop_run() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null or not _create(editor, "draft"):
		return
	code.text = "this is @ not code"
	expect_eq(_run(editor), ["Hello, world!"] as Array[String], "Console after Run with Draft.ai holding `this is @ not code`")


# --- Run still uses the city (AC-20) ---------------------------------------------------------------

## Spec 007 AC-8 (the count set to 4 goes to 5), with the program typed into main.ai and Bus.ai open when Run is pressed.
## Changed by spec 011: checked on a copy of the sandbox, with its %City and the editor inside it (%CodeEditor, reached
## through %CodeEditorWindow).
func AC20_run_with_another_file_open_still_uses_the_city() -> void:
	var sandbox := open_sandbox()
	var editor: Node = null
	var city: Node = null
	if sandbox != null:
		editor = sandbox_editor(sandbox)
		city = sandbox.get_node_or_null("%City")
		if city == null:
			problem("The sandbox has no node with the scene-unique name City.")
	if editor == null or city == null:
		return
	var code := _code_input(editor)
	var panel := _unique(editor, "ModulesPanel")
	if code == null or city == null or panel == null:
		return
	for name: String in ["HousingBuildingCount", "EconomyIndustryTaxRate", "HealthBudget", "HealthStaffCount"]:
		if not name in city:
			problem("%%City has no property %s." % name)
			return
	# Spec 007 AC-8 starts from 0; the scene holds the user's own values (D-044), so the properties read here are set first.
	city.set("EconomyIndustryTaxRate", 0.0)
	city.set("HealthBudget", 0.0)
	city.set("HealthStaffCount", 0)
	city.set("HousingBuildingCount", 4)
	# Spec 018: hire_staff() needs a free hospital job and someone out of work: one hospital, 20 people (the 4 houses'
	# places) and no commercial or industry building to employ them first.
	for name: String in ["HealthBuildingCount", "PopulationCount", "CommercialBuildingCount", "CommercialJobs",
			"IndustryBuildingCount", "IndustryJobs"]:
		if not name in city:
			problem("%%City has no property %s." % name)
			return
	city.set("HealthBuildingCount", 1)
	city.set("PopulationCount", 20)
	for name: String in ["CommercialBuildingCount", "CommercialJobs", "IndustryBuildingCount", "IndustryJobs"]:
		city.set(name, 0)
	if "EconomyBudget" in city:
		city.set("EconomyBudget", 1000000.0)  # spec 017: Housing.expand() pays its build cost
	else:
		problem("%City has no property EconomyBudget.")
	code.text = "import Housing\nimport Economy\nimport Health\nHousing.expand()\nEconomy.set_tax_rate(\"industry\", 8)\nEconomy.set_budget(\"health\", 250)\nHealth.hire_staff()\nprint(Housing.building_count)"
	if not _create(editor, "bus"):
		return
	var housing := _section(panel, "Housing")
	if housing != null:
		housing.folded = false
		housing.notification(Container.NOTIFICATION_SORT_CHILDREN)
	expect_eq(_run(editor), ["5"] as Array[String], "Console after Run with Bus.ai open")
	for expected: Array in [["HousingBuildingCount", 5], ["EconomyIndustryTaxRate", 8.0], ["HealthBudget", 250.0], ["HealthStaffCount", 1]]:
		var name: String = expected[0]
		var value: Variant = city.get(name) if name in city else "(no such property)"
		expect(value == expected[1], "After the run, %%City.%s: expected %s, got %s." % [name, expected[1], value])
	if housing != null:
		# Spec 031 B8 (and its "Changes to earlier specs" for spec 007 AC-16, whose AC-8 this criterion follows): the
		# Modules panel shows a running program's change at its next timed refresh, so the check calls Refresh() first.
		if not panel.has_method("Refresh"):
			problem("%ModulesPanel has no method Refresh().")
			return
		panel.call("Refresh")
		expect_eq(_value_next_to(housing, "building_count"), "5", "After the run, the Modules panel's value next to Housing's building_count, at its next refresh")


# --- Look values: the list (AC-22) -----------------------------------------------------------------

func AC22_rows_are_inter_regular_14_in_the_text_colour() -> void:
	var list := _file_list(_open_editor())
	if list == null:
		return
	_expect_inter(list.get_theme_font("font"), REGULAR, "The rows of %FileList")
	expect_eq(list.get_theme_font_size("font_size"), INTERFACE_TEXT_SIZE, "The rows of %FileList, font size")
	expect_colour(list.get_theme_color("font_color"), TEXT, "The rows of %FileList, text colour")


func AC22_the_open_row_box_is_the_tab_fill_with_6px_corners() -> void:
	var list := _file_list(_open_editor())
	if list == null:
		return
	for item: String in ["selected", "selected_focus"]:
		var what := "The open file's row of %%FileList (%s)" % item
		var box := flat_box(list, item, what)
		if box != null:
			expect_fill(box, TAB_FILL, what)
			expect_corner_radius(box, ROW_RADIUS, what)


func AC22_the_hovered_row_box_is_the_tab_fill_at_50_percent_with_6px_corners() -> void:
	var list := _file_list(_open_editor())
	if list == null:
		return
	var what := "A row of %FileList under the mouse (hovered)"
	var box := flat_box(list, "hovered", what)
	if box != null:
		expect_fill(box, TAB_FILL, what, HOVERED_ROW_OPACITY)
		expect_corner_radius(box, ROW_RADIUS, what)


func AC22_the_list_draws_no_background() -> void:
	var list := _file_list(_open_editor())
	if list != null:
		expect(draws_nothing(list.get_theme_stylebox("panel")), "%FileList draws a background (its panel box), so the Side surface does not show.")


## A 40-letter name in a list 120 px wide: cut off with an ellipsis, and no horizontal scrollbar.
func AC22_a_long_name_is_cut_off_with_an_ellipsis_and_the_list_never_scrolls_sideways() -> void:
	var editor := _open_editor()
	var list := _file_list(editor)
	if list == null:
		return
	# 3 and 4 trim with an ellipsis; 5 and 6 are their _FORCE forms.
	expect(list.text_overrun_behavior in [TextServer.OVERRUN_TRIM_ELLIPSIS, TextServer.OVERRUN_TRIM_WORD_ELLIPSIS, 5, 6],
			"%%FileList does not cut off a name that is too long with an ellipsis (text_overrun_behavior is %d)." % list.text_overrun_behavior)
	expect_eq(list.max_columns, 1, "%FileList.max_columns (one file per row)")
	if not _create(editor, LONG_NAME):
		return
	list.size = Vector2(120, maxf(list.size.y, 200))
	list.force_update_list_size()
	expect(not list.get_h_scroll_bar().visible, "%FileList shows a horizontal scrollbar with a 40-letter file name at 120 px wide.")


func AC22_the_list_scrollbar_is_the_spec003_scrollbar() -> void:
	var list := _file_list(_open_editor())
	if list == null:
		return
	var bar := list.get_v_scroll_bar()
	var what := "The scrollbar of %FileList"
	var thumb := flat_box(bar, "grabber", "%s, its thumb" % what)
	if thumb != null:
		expect_fill(thumb, SCROLLBAR_THUMB, "%s, its thumb" % what, SCROLLBAR_THUMB_OPACITY)
	var thumb_hover := flat_box(bar, "grabber_highlight", "%s, its thumb under the mouse" % what)
	if thumb_hover != null:
		expect_fill(thumb_hover, SCROLLBAR_THUMB, "%s, its thumb under the mouse" % what, SCROLLBAR_THUMB_HOVER_OPACITY)
	var thumb_dragged := flat_box(bar, "grabber_pressed", "%s, its thumb while dragged" % what)
	if thumb_dragged != null:
		expect_fill(thumb_dragged, SCROLLBAR_THUMB, "%s, its thumb while dragged" % what, SCROLLBAR_THUMB_HOVER_OPACITY)
	expect(draws_nothing(bar.get_theme_stylebox("scroll")), "%s draws a track behind its thumb." % what)


# --- Look values the spec added after RED (AC-30) -------------------------------------------------

func AC30_the_open_row_under_the_mouse_has_the_open_row_box() -> void:
	var list := _file_list(_open_editor())
	if list == null:
		return
	for item: String in ["hovered_selected", "hovered_selected_focus"]:
		var what := "The open file's row of %%FileList under the mouse (%s)" % item
		var box := flat_box(list, item, what)
		if box != null:
			expect_fill(box, TAB_FILL, what)
			expect_corner_radius(box, ROW_RADIUS, what)


func AC30_row_text_is_the_text_colour_in_every_state() -> void:
	var list := _file_list(_open_editor())
	if list == null:
		return
	for state: Array in [["font_color", "a row"], ["font_hovered_color", "a row under the mouse"],
			["font_selected_color", "the open file's row"], ["font_hovered_selected_color", "the open file's row under the mouse"]]:
		expect_colour(list.get_theme_color(state[0]), TEXT, "%%FileList, text colour of %s (%s)" % [state[1], state[0]])


func AC30_the_list_draws_no_focus_outline_and_no_cursor_box() -> void:
	var list := _file_list(_open_editor())
	if list == null:
		return
	for item: String in ["focus", "cursor", "cursor_unfocused"]:
		expect(draws_nothing(list.get_theme_stylebox(item)), "%%FileList draws its %s box." % item)


func AC30_create_disabled_text_is_on_accent() -> void:
	var dialog := _dialog(_open_editor())
	if dialog != null:
		expect_colour(dialog.get_ok_button().get_theme_color("font_disabled_color"), ON_ACCENT, "The word Create while disabled")


func AC30_create_and_cancel_draw_no_focus_box() -> void:
	var dialog := _dialog(_open_editor())
	if dialog == null:
		return
	expect(draws_nothing(dialog.get_ok_button().get_theme_stylebox("focus")), "Create draws its focus box.")
	expect(draws_nothing(dialog.get_cancel_button().get_theme_stylebox("focus")), "Cancel draws its focus box.")


# --- The dialog is modal (AC-31) -------------------------------------------------------------------

func AC31_the_dialog_is_exclusive() -> void:
	var dialog := _dialog(_open_editor())
	if dialog != null:
		expect(dialog.exclusive, "%NewFileDialog.exclusive is false: the dialog is not modal.")


# --- Added after VERIFY (AC-33 to AC-35) -----------------------------------------------------------

## F5: "If the field is empty or holds only whitespace of any kind (spaces, tabs, no-break spaces ...), the
## preview line is empty and Create is disabled." AC-33 types a tab, then a no-break space (U+00A0).
func AC33_a_field_of_only_whitespace_shows_no_problem_and_Create_is_disabled() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	var preview := _preview(editor)
	if dialog == null or preview == null or not _choose_new_file(editor):
		return
	for typed: String in ["\t", " "]:
		_type(editor, typed)
		var what := "After typing only %s" % ("a tab" if typed == "\t" else "a no-break space (U+00A0)")
		expect_eq(preview.text, "", "%s, %%NewFilePreview.text" % what)
		expect(dialog.get_ok_button().disabled, "%s, Create is enabled." % what)


## F4: "The buttons are in the macOS order, Cancel on the left and Create on the right, on every platform."
## The dialog is open; its button row is laid out before the positions are read.
func AC34_cancel_is_left_of_create() -> void:
	var editor := _open_editor()
	var dialog := _dialog(editor)
	if dialog == null or not _choose_new_file(editor):
		return
	var create := dialog.get_ok_button()
	var cancel := dialog.get_cancel_button()
	if create.get_parent() is Container:
		(create.get_parent() as Container).notification(Container.NOTIFICATION_SORT_CHILDREN)
	if is_equal_approx(cancel.global_position.x, create.global_position.x):
		problem("Setup: Create and Cancel are both at x = %s, so the button row is not laid out and the order cannot be judged." % create.global_position.x)
		return
	expect(cancel.global_position.x < create.global_position.x,
			"Cancel is at x = %s and Create at x = %s; expected Cancel on the left of Create." % [cancel.global_position.x, create.global_position.x])


## F1: "Runs of digits are compared as numbers, as Finder does, so File2.ai comes before File10.ai."
func AC35_numbers_in_names_sort_by_value() -> void:
	var editor := _open_editor()
	var list := _file_list(editor)
	if list == null:
		return
	for typed: String in ["file10", "file2", "File1", "file2b"]:
		if not _create(editor, typed):
			return
	expect_eq(_items(list), ["main.ai", "File1.ai", "File2.ai", "File2b.ai", "File10.ai"] as Array[String],
			"After creating file10, file2, File1 and file2b, items of %FileList")


# --- Look values: the menu (AC-23) -----------------------------------------------------------------

func AC23_files_menu_has_the_surface_fill_6px_corners_and_a_1px_hairline_border() -> void:
	var menu := _files_menu(_open_editor())
	if menu == null:
		return
	var box := flat_box(menu, "panel", "%FilesMenu")
	if box != null:
		expect_fill(box, SURFACE, "%FilesMenu")
		expect_corner_radius(box, MENU_RADIUS, "%FilesMenu")
		expect_border(box, MENU_BORDER_WIDTH, HAIRLINE, "%FilesMenu")


func AC23_files_menu_entries_are_inter_regular_14_in_the_text_colour() -> void:
	var menu := _files_menu(_open_editor())
	if menu == null:
		return
	_expect_inter(menu.get_theme_font("font"), REGULAR, "%FilesMenu, its entries")
	expect_eq(menu.get_theme_font_size("font_size"), INTERFACE_TEXT_SIZE, "%FilesMenu, its entries, font size")
	expect_colour(menu.get_theme_color("font_color"), TEXT, "%FilesMenu, its entries, text colour")


func AC23_files_menu_entry_under_the_mouse_has_the_accent_fill_4px_corners_and_on_accent_text() -> void:
	var menu := _files_menu(_open_editor())
	if menu == null:
		return
	var what := "%FilesMenu, the entry under the mouse"
	var box := flat_box(menu, "hover", what)
	if box != null:
		expect_fill(box, ACCENT, what)
		expect_corner_radius(box, MENU_HIGHLIGHT_RADIUS, what)
	expect_colour(menu.get_theme_color("font_hover_color"), ON_ACCENT, "%s, text colour" % what)


# --- Look values: the dialog (AC-24) ---------------------------------------------------------------

## The panel of the dialog is the frame Godot draws around a dialog shown inside the game window, title bar
## included: the window's `embedded_border` box (`embedded_unfocused_border` when another window has the
## focus). The dialog's own content box (`panel`) is drawn inside that frame; it may draw nothing, or the same
## Surface fill, but no border or shadow of its own.
func AC24_dialog_panel_is_white_with_10px_corners_no_border_and_a_soft_shadow() -> void:
	var dialog := _dialog(_open_editor())
	if dialog == null:
		return
	for item: String in ["embedded_border", "embedded_unfocused_border"]:
		var what := "The frame of %%NewFileDialog (%s)" % item
		var box := flat_box(dialog, item, what)
		if box == null:
			continue
		expect_fill(box, SURFACE, what)
		expect_corner_radius(box, DIALOG_RADIUS, what)
		expect_no_border(box, what)
		expect_colour(box.shadow_color, DIALOG_SHADOW, "%s, shadow colour" % what, DIALOG_SHADOW_OPACITY)
		expect_eq(box.shadow_size, DIALOG_SHADOW_WIDTH, "%s, shadow width" % what)
		expect_eq(box.shadow_offset, DIALOG_SHADOW_SHIFT, "%s, shadow shift (right, down)" % what)
	var content: StyleBox = dialog.get_theme_stylebox("panel")
	if not draws_nothing(content):
		var what := "The content box of %NewFileDialog (panel)"
		var box := flat_box(dialog, "panel", what)
		if box != null:
			expect_fill(box, SURFACE, what)
			expect_no_border(box, what)
			expect(box.shadow_size == 0 or is_zero_approx(box.shadow_color.a), "%s draws a shadow of its own." % what)


func AC24_dialog_title_is_inter_semibold_13_in_the_text_colour() -> void:
	var dialog := _dialog(_open_editor())
	if dialog == null:
		return
	_expect_inter(dialog.get_theme_font("title_font"), SEMI_BOLD, "The title of %NewFileDialog")
	expect_eq(dialog.get_theme_font_size("title_font_size"), TITLE_SIZE, "The title of %NewFileDialog, font size")
	expect_colour(dialog.get_theme_color("title_color"), TEXT, "The title of %NewFileDialog, text colour")


func AC24_text_field_normal_box_is_white_with_a_1px_hairline_border_and_6px_corners() -> void:
	var field := _name_field(_open_editor())
	if field == null:
		return
	var what := "%NewFileName (normal)"
	var box := flat_box(field, "normal", what)
	if box != null:
		expect_fill(box, SURFACE, what)
		expect_border(box, 1, HAIRLINE, what)
		expect_corner_radius(box, FIELD_RADIUS, what)


func AC24_text_field_focus_box_is_the_same_with_a_1px_accent_border() -> void:
	var field := _name_field(_open_editor())
	if field == null:
		return
	var what := "%NewFileName with the keyboard focus (focus)"
	var box := flat_box(field, "focus", what)
	if box != null:
		expect_fill(box, SURFACE, what)
		expect_border(box, 1, ACCENT, what)
		expect_corner_radius(box, FIELD_RADIUS, what)


func AC24_field_text_is_inter_regular_14_in_the_text_colour_and_the_placeholder_in_the_line_number_colour() -> void:
	var field := _name_field(_open_editor())
	if field == null:
		return
	_expect_inter(field.get_theme_font("font"), REGULAR, "The text of %NewFileName")
	expect_eq(field.get_theme_font_size("font_size"), INTERFACE_TEXT_SIZE, "The text of %NewFileName, font size")
	expect_colour(field.get_theme_color("font_color"), TEXT, "The text of %NewFileName, colour")
	expect_colour(field.get_theme_color("font_placeholder_color"), LINE_NUMBER, "The placeholder of %NewFileName, colour")


## Look values, "Text field": "caret in the Text colour, selected text behind the Selection colour".
func AC24_field_caret_is_in_the_text_colour_and_selected_text_behind_the_selection_colour() -> void:
	var field := _name_field(_open_editor())
	if field == null:
		return
	expect_colour(field.get_theme_color("caret_color"), TEXT, "The caret of %NewFileName")
	expect_colour(field.get_theme_color("selection_color"), SELECTION, "Behind selected text in %NewFileName")


func AC24_preview_is_inter_regular_13() -> void:
	var preview := _preview(_open_editor())
	if preview == null:
		return
	_expect_inter(preview.get_theme_font("font"), REGULAR, "%NewFilePreview")
	expect_eq(preview.get_theme_font_size("font_size"), PREVIEW_SIZE, "%NewFilePreview, font size")


## Spec 003 AC-19: the Accent fill, the hover and pressed fills, 6 px corners and no border in every state,
## the On accent text, and never a focus outline.
func AC24_create_has_the_spec003_button_look() -> void:
	var dialog := _dialog(_open_editor())
	if dialog == null:
		return
	var create := dialog.get_ok_button()
	for state: Array in [["normal", ACCENT, "Create"], ["hover", ACCENT_HOVER, "Create under the mouse"],
			["pressed", ACCENT_PRESSED, "Create held down"]]:
		var what: String = state[2]
		var box := flat_box(create, state[0], "%s (%s)" % [what, state[0]])
		if box != null:
			expect_fill(box, state[1], what)
			expect_corner_radius(box, BUTTON_RADIUS, what)
			expect_no_border(box, what)
	expect_colour(create.get_theme_color("font_color"), ON_ACCENT, "The word Create")
	expect_colour(create.get_theme_color("font_hover_color"), ON_ACCENT, "The word Create, under the mouse")
	expect_colour(create.get_theme_color("font_pressed_color"), ON_ACCENT, "The word Create, held down")
	expect(create.focus_mode == Control.FOCUS_NONE or draws_nothing(create.get_theme_stylebox("focus")),
			"Create can take keyboard focus and draws an outline when it has it.")


func AC24_create_disabled_box_is_the_accent_fill_at_40_percent() -> void:
	var dialog := _dialog(_open_editor())
	if dialog == null:
		return
	var what := "Create while disabled (disabled)"
	var box := flat_box(dialog.get_ok_button(), "disabled", what)
	if box != null:
		expect_fill(box, ACCENT, what, DISABLED_OPACITY)
		expect_corner_radius(box, BUTTON_RADIUS, what)
		expect_no_border(box, what)


func AC24_cancel_normal_box_is_the_tab_fill_with_6px_corners_and_no_border() -> void:
	var dialog := _dialog(_open_editor())
	if dialog == null:
		return
	var what := "Cancel (normal)"
	var box := flat_box(dialog.get_cancel_button(), "normal", what)
	if box != null:
		expect_fill(box, TAB_FILL, what)
		expect_corner_radius(box, BUTTON_RADIUS, what)
		expect_no_border(box, what)


func AC24_cancel_under_the_mouse_and_held_down_has_the_hairline_fill() -> void:
	var dialog := _dialog(_open_editor())
	if dialog == null:
		return
	for item: String in ["hover", "pressed"]:
		var what := "Cancel (%s)" % item
		var box := flat_box(dialog.get_cancel_button(), item, what)
		if box != null:
			expect_fill(box, HAIRLINE, what)
			expect_corner_radius(box, BUTTON_RADIUS, what)
			expect_no_border(box, what)


func AC24_cancel_text_is_in_the_text_colour() -> void:
	var dialog := _dialog(_open_editor())
	if dialog == null:
		return
	var cancel := dialog.get_cancel_button()
	expect_colour(cancel.get_theme_color("font_color"), TEXT, "The word Cancel")
	expect_colour(cancel.get_theme_color("font_hover_color"), TEXT, "The word Cancel, under the mouse")
	expect_colour(cancel.get_theme_color("font_pressed_color"), TEXT, "The word Cancel, held down")


# --- Helpers ---------------------------------------------------------------------------------------

## A new copy of the code editor, with a save folder of its own (spec 010), added to the scene tree. Null, with the problem reported, if it cannot be made.
func _open_editor() -> Control:
	if not ResourceLoader.exists(EDITOR_SCENE):
		problem("%s does not exist." % EDITOR_SCENE)
		return null
	var scene := load(EDITOR_SCENE) as PackedScene
	if scene == null:
		problem("%s is not a scene." % EDITOR_SCENE)
		return null
	var editor := scene.instantiate() as Control
	if editor == null:
		problem("The root of %s is not a Control." % EDITOR_SCENE)
		return null
	# Spec 010 AC-30: a fresh empty save folder of the check's own, never the player's save.
	use_own_save_folder(editor)
	root.add_child(editor)
	return editor


## The node with a scene-unique name of the contract. Null, with the problem reported, if it is missing.
func _unique(editor: Node, node_name: String) -> Node:
	if editor == null:
		return null
	var node := editor.get_node_or_null("%" + node_name)
	if node == null:
		problem("The code editor has no node with the scene-unique name %s." % node_name)
	return node


## The node with a scene-unique name, when it is of the type the contract gives. Null, with the problem
## reported, otherwise.
func _typed(editor: Node, node_name: String, type: String) -> Node:
	var node := _unique(editor, node_name)
	if node != null and not node.is_class(type):
		problem("%%%s is a %s; the contract says %s." % [node_name, node.get_class(), type])
		return null
	return node


func _file_list(editor: Node) -> ItemList:
	return _typed(editor, "FileList", "ItemList") as ItemList


func _files_menu(editor: Node) -> PopupMenu:
	return _typed(editor, "FilesMenu", "PopupMenu") as PopupMenu


func _dialog(editor: Node) -> ConfirmationDialog:
	return _typed(editor, "NewFileDialog", "ConfirmationDialog") as ConfirmationDialog


func _name_field(editor: Node) -> LineEdit:
	return _typed(editor, "NewFileName", "LineEdit") as LineEdit


func _preview(editor: Node) -> Label:
	return _typed(editor, "NewFilePreview", "Label") as Label


func _file_tab(editor: Node) -> TabBar:
	return _typed(editor, "FileTab", "TabBar") as TabBar


func _code_input(editor: Node) -> CodeEdit:
	return _typed(editor, "CodeInput", "CodeEdit") as CodeEdit


func _items(list: ItemList) -> Array[String]:
	var items: Array[String] = []
	for index in list.item_count:
		items.append(list.get_item_text(index))
	return items


func _selected(list: ItemList) -> Array:
	return Array(list.get_selected_items())


## Chooses New File in %FilesMenu. True when %NewFileDialog is open afterwards; otherwise the problem is reported.
func _choose_new_file(editor: Node) -> bool:
	var menu := _files_menu(editor)
	var dialog := _dialog(editor)
	if menu == null or dialog == null:
		return false
	if menu.item_count < 1:
		problem("%FilesMenu has no entry to choose.")
		return false
	menu.id_pressed.emit(menu.get_item_id(0))
	if not dialog.visible:
		problem("%NewFileDialog is not open after choosing New File (%FilesMenu's id_pressed).")
		return false
	return true


## Types `text` into %NewFileName: the whole text at once, as one change.
func _type(editor: Node, text: String) -> void:
	var field := _name_field(editor)
	if field == null:
		return
	field.text = text
	field.text_changed.emit(text)


## New File, type, Create. True when the dialog closed and the list grew by one file; otherwise the problem is reported.
func _create(editor: Node, typed: String) -> bool:
	var list := _file_list(editor)
	var dialog := _dialog(editor)
	if list == null or dialog == null or not _choose_new_file(editor):
		return false
	var before := list.item_count
	_type(editor, typed)
	dialog.confirmed.emit()
	if dialog.visible or list.item_count != before + 1:
		problem("Creating \"%s\" (New File, type, Create) did not close the dialog and add one file: the dialog is %s, %%FileList holds %s."
				% [typed, "open" if dialog.visible else "closed", _items(list)])
		return false
	return true


## Presses and releases a key, pushed into the window as the player's key press would arrive. `character` is the
## text the key types, if any.
func _press_key(keycode: Key, character: String = "") -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = keycode
		event.physical_keycode = keycode
		event.unicode = character.unicode_at(0) if character != "" else 0
		event.pressed = pressed
		root.push_input(event)


## Opens a file as a click on its row would. False, with the problem reported, when the list has no such row.
func _open_file(editor: Node, file_name: String) -> bool:
	var list := _file_list(editor)
	if list == null:
		return false
	var index := _items(list).find(file_name)
	if index < 0:
		problem("%%FileList has no row %s to open: it holds %s." % [file_name, _items(list)])
		return false
	list.select(index)
	list.item_selected.emit(index)
	return true


## The open file is `file_name`: its row is the one selected, the tab shows its name, and the editor its text.
func _expect_open(editor: Node, file_name: String, text: String, when: String) -> void:
	var list := _file_list(editor)
	var tab := _file_tab(editor)
	var code := _code_input(editor)
	if list != null:
		var index := _items(list).find(file_name)
		expect_eq(_selected(list), [index] if index >= 0 else ["(no row %s)" % file_name], "%s, selected items of %%FileList (indexes; %s is row %d)" % [when, file_name, index])
	if tab != null:
		expect_eq(tab.tab_count, 1, "%s, number of tabs of %%FileTab" % when)
		if tab.tab_count >= 1:
			expect_eq(tab.get_tab_title(0), file_name, "%s, title of %%FileTab" % when)
	if code != null:
		expect_eq(code.text, text, "%s, %%CodeInput.text" % when)


func _expect_created_traffic_lights(editor: Node, dialog: ConfirmationDialog, when: String) -> void:
	expect(not dialog.visible, "%s, %%NewFileDialog is still open." % when)
	var list := _file_list(editor)
	if list != null:
		expect_eq(_items(list), ["main.ai", "TrafficLights.ai"] as Array[String], "%s, items of %%FileList" % when)
	_expect_open(editor, "TrafficLights.ai", _new_class_source("TrafficLights"), when)


## F8: the starting text of a new class file.
func _new_class_source(class_name_: String) -> String:
	return ("# {n}.ai holds one class. Use it from main.ai with: import {n}\nclass {n}:\n    var count = 0\n\n"
			+ "    function add(amount):\n        this.count = this.count + amount\n        return this.count\n").format({"n": class_name_})


## Spec 031: presses Run and advances the clock until the run ends, and returns what it printed (the console's lines
## after `Running main.ai once.`, without `Finished.`). `editor` is the one in a copy of the sandbox.
func _run(editor: Node) -> Array[String]:
	return run_once(editor)


## Spec 015: the code editor inside a new copy of the sandbox (with a save folder of its own), which has the clock
## that lets a month pass. Null, with the problem reported, if it cannot be made.
func _open_editor_in_sandbox() -> Control:
	return sandbox_editor(open_sandbox()) as Control


func _expect_error_line(line: String, start: String) -> void:
	expect(line.begins_with(start) and line.length() > start.length(),
			"Error line of the console: expected `%s<message>`, got \"%s\"." % [start, line])


## The colour a label's text is drawn in: its font colour (from its label settings when it has them),
## tinted by its own modulation.
func _text_colour(label: Label) -> Color:
	var colour := label.get_theme_color("font_color")
	if label.label_settings != null:
		colour = label.label_settings.font_color
	return colour * label.self_modulate * label.modulate


## The one FoldableContainer titled `title` under the Modules panel. Null, with the problem reported, if there is none or more.
func _section(panel: Node, title: String) -> FoldableContainer:
	var found: Array[FoldableContainer] = []
	for node in panel.find_children("*", "FoldableContainer", true, false):
		if (node as FoldableContainer).title == title:
			found.append(node as FoldableContainer)
	if found.size() != 1:
		problem("Expected exactly one section titled %s under %%ModulesPanel, found %d." % [title, found.size()])
		return null
	return found[0]


## The text right after `name` among the visible labels of an unfolded section.
func _value_next_to(section: FoldableContainer, name: String) -> String:
	section.notification(Container.NOTIFICATION_SORT_CHILDREN)
	var texts: Array[String] = []
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and label.text != "":
			texts.append(label.text)
	var at := texts.find(name)
	if at < 0 or at + 1 >= texts.size():
		problem("The section %s shows no value next to %s: its texts are %s." % [section.title, name, texts])
		return "(none)"
	return texts[at + 1]


## Inter at `weight`: the family name starts with `Inter` and is neither Inter Display nor Inter Variable.
func _expect_inter(font: Font, weight: int, what: String) -> void:
	if font == null:
		problem("%s: there is no font." % what)
		return
	var family := font.get_font_name()
	if not family.begins_with("Inter") or family.begins_with("Inter Display") or family.begins_with("Inter Variable"):
		problem("%s: expected the font Inter (not Inter Display, not Inter Variable), got \"%s\"." % [what, family])
	if font.get_font_weight() != weight:
		problem("%s: expected the weight %d, got \"%s\" (%d)." % [what, weight, font.get_font_style_name(), font.get_font_weight()])
