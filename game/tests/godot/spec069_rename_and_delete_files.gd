extends "res://tests/godot/checks.gd"
## Spec 069 - Rename and delete files.
##
## [Scriptable]: the Files menu (AC-1 to AC-3), the Delete dialog and what it does (AC-5 to AC-10, AC-24), the Rename
## dialog and what it does in the editor and on disk (AC-11 to AC-13, AC-18 to AC-23), a running program (AC-25) and the
## keys while a dialog is open (AC-26). AC-4, AC-12's naming table, AC-14 to AC-17 and AC-27 to AC-29 are Scripting's
## (FileActions/RenameAndDeleteFilesTests.cs); AC-12 is also checked here as the dialog shows it.
## Checks named AC<n>_<rule>_... check a sentence of a rule (R2, N2, N7, D1 ...) that the criterion does not spell out,
## under the criterion that covers that rule.
##
## Every editor gets a save folder of the check's own (use_own_save_folder in checks.gd), filled by the check with
## project P where the criterion says "given P" or "loaded from the save folder". Nothing here touches the player's save.
##
## The harness cannot click or wait, so:
## - "right-click the row of F" is emitting %FileList's `gui_input` with a pressed right-button InputEventMouseButton
##   whose `position` is the centre of F's row (ItemList.get_item_rect, after the card is laid out) and whose
##   `global_position` is that point on the canvas. "Right-click the empty space" is the same at a point of %FileList
##   below its last row; "right-click the title" is emitting %FilesPanel's `gui_input` at the centre of %FilesTitle.
##   Emitting the signal runs what is connected to it, not ItemList's own handling (no item_clicked): the game must
##   tell the row from the event's position, as a click on the list would give it;
## - "choose E" is hiding %FilesMenu, as a click on an entry does, and emitting its `id_pressed` with the id of the entry
##   whose text is E, also for a disabled entry (R2: "clicking them changes nothing");
## - "type" is setting %RenameFileName.text and emitting its `text_changed`;
## - the `Delete` or `Rename` button is emitting the dialog's `confirmed`, Cancel its `canceled` (as in spec 008's checks,
##   so the dialog does not close on its own: closing it is up to the code that answers the signal); Enter in the Rename
##   field is emitting %RenameFileName's `text_submitted`; Enter in the Delete dialog, and Escape in either, are real key
##   presses pushed into the window while the dialog is open;
## - "the folder" is the files in the check's save folder, read by the check; "Run" and "Apply" are pressing %RunButton and
##   %ApplyButton (checks.gd); "a month passes" is %ClockBar.Advance in a copy of the sandbox (10 clock seconds a month).
## Not checked here (a person's check, see RenameAndDeleteFilesGameTests): the menu at the mouse, the dialogs centred, the
## keyboard focus in %RenameFileName when the dialog opens, a click on the checkbox's label, Space on the checkbox, and the
## Error colour of console lines (a RichTextLabel keeps no readable record of a line's colour).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec069_rename_and_delete_files.gd

const EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"

# Spec 003's named colours.
const SECONDARY_TEXT := "#6E6E73"
const LINE_NUMBER := "#8E8E93"
const ERROR := "#D70015"

## Project P of the acceptance criteria. Each text ends with a line break.
const MAIN_P := "import Bank\nprint(Bank.withdraw(10))  # Bank here\nprint(\"Bank\")\n"
const BANK_P := "class Bank:\n    var name = \"Bank\"\n    function withdraw(amount):\n        return amount\n"
const TAX_P := "import Bank\nclass Tax:\n    function f():\n        return Bank.withdraw(1)\n"
const OTHER_P := "class Other:\n    var Bank = 1\n"

## AC-14's texts after renaming Bank.ai to PiggyBank with the checkbox checked.
const MAIN_AFTER := "import PiggyBank\nprint(PiggyBank.withdraw(10))  # Bank here\nprint(\"Bank\")\n"
const PIGGY_BANK_AFTER := "class PiggyBank:\n    var name = \"Bank\"\n    function withdraw(amount):\n        return amount\n"
const TAX_AFTER := "import PiggyBank\nclass Tax:\n    function f():\n        return PiggyBank.withdraw(1)\n"

## P's files in Files-list order.
const P_LIST: Array[String] = ["main.ai", "Bank.ai", "Other.ai", "Tax.ai"]
## P's files in the folder, sorted as _entries_in gives them.
const P_FOLDER: Array[String] = ["Bank.ai", "Other.ai", "Tax.ai", "main.ai"]

const DELETE_FILE_TITLE := "Delete File"
const RENAME_FILE_TITLE := "Rename File"
const CHECKBOX_LABEL := "Also rename the class, its imports and its uses in every file"
const BANK_MESSAGE := "Delete Bank.ai?\nThis deletes it from the project folder. It cannot be undone.\nImported by: main.ai, Tax.ai."
const OTHER_MESSAGE := "Delete Other.ai?\nThis deletes it from the project folder. It cannot be undone."

## AC-25's program.
const LOOP_MAIN := "import Bank\nwhile true:\n    print(Bank.withdraw(1))\n    wait_month()\n"
## Spec 041: a month of the game clock at 1x, in clock seconds; a little more is let pass so a month surely begins.
const MONTH_SECONDS := 10.0


# --- The Files menu (AC-1 to AC-3) -----------------------------------------------------------------

func AC1_right_clicking_the_Bank_ai_row_shows_New_File_Rename_Delete_all_enabled() -> void:
	var editor := _open_p()
	var menu := _files_menu(editor)
	if menu == null or not _right_click_row(editor, "Bank.ai"):
		return
	expect(menu.visible, "%FilesMenu is not open after right-clicking the Bank.ai row.")
	expect_eq(_entries(menu), ["New File", "Rename", "Delete"] as Array[String], "Entries of %FilesMenu after right-clicking the Bank.ai row")
	expect_eq(_disabled_entries(menu), [] as Array[String], "Disabled entries of %FilesMenu after right-clicking the Bank.ai row")


func AC1_R1_the_right_click_does_not_change_the_open_file() -> void:
	var editor := _open_p()
	if not _right_click_row(editor, "Bank.ai"):
		return
	_expect_open(editor, "main.ai", MAIN_P, "After right-clicking the Bank.ai row")


func AC2_right_clicking_the_main_ai_row_shows_the_three_entries_with_Rename_and_Delete_disabled() -> void:
	var editor := _open_p()
	var menu := _files_menu(editor)
	if menu == null or not _right_click_row(editor, "main.ai"):
		return
	expect(menu.visible, "%FilesMenu is not open after right-clicking the main.ai row.")
	expect_eq(_entries(menu), ["New File", "Rename", "Delete"] as Array[String], "Entries of %FilesMenu after right-clicking the main.ai row")
	expect_eq(_disabled_entries(menu), ["Rename", "Delete"] as Array[String], "Disabled entries of %FilesMenu after right-clicking the main.ai row")


## R2: "Rename and Delete disabled (Line number colour)".
func AC2_R2_disabled_entries_are_in_the_Line_number_colour() -> void:
	var menu := _files_menu(_open_p())
	if menu != null:
		expect_colour(menu.get_theme_color("font_disabled_color"), LINE_NUMBER, "%FilesMenu, the text colour of a disabled entry")


func AC2_choosing_the_disabled_Rename_or_Delete_on_main_ai_changes_nothing() -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var list := _file_list(editor)
	var delete_dialog := _delete_dialog(editor)
	var rename_dialog := _rename_dialog(editor)
	if list == null or delete_dialog == null or rename_dialog == null:
		return
	for entry: String in ["Rename", "Delete"]:
		if not _right_click_row(editor, "main.ai") or not _choose(editor, entry):
			return
		var what := "After choosing the disabled %s on the main.ai row" % entry
		expect(not delete_dialog.visible, "%s, %%DeleteFileDialog is open." % what)
		expect(not rename_dialog.visible, "%s, %%RenameFileDialog is open." % what)
		expect_eq(_items(list), P_LIST, "%s, items of %%FileList" % what)
		_expect_open(editor, "main.ai", MAIN_P, what)
		_expect_p_on_disk(folder, what)


func AC3_right_clicking_the_empty_space_of_the_card_shows_only_New_File() -> void:
	var editor := _open_p()
	var menu := _files_menu(editor)
	# A row first, so the menu has just shown three entries.
	if menu == null or not _right_click_row(editor, "Bank.ai") or not _right_click_empty(editor):
		return
	expect(menu.visible, "%FilesMenu is not open after right-clicking the card's empty space.")
	expect_eq(_entries(menu), ["New File"] as Array[String], "Entries of %FilesMenu after right-clicking the card's empty space")


func AC3_right_clicking_the_title_of_the_card_shows_only_New_File() -> void:
	var editor := _open_p()
	var menu := _files_menu(editor)
	if menu == null or not _right_click_row(editor, "Bank.ai") or not _right_click_title(editor):
		return
	expect(menu.visible, "%FilesMenu is not open after right-clicking the card's title.")
	expect_eq(_entries(menu), ["New File"] as Array[String], "Entries of %FilesMenu after right-clicking the card's title")


## R3 "as today": New File, chosen from a menu opened on a row, still opens the New File dialog.
func AC3_R1_New_File_from_a_rows_menu_opens_the_New_File_dialog() -> void:
	var editor := _open_p()
	var dialog := _typed(editor, "NewFileDialog", "ConfirmationDialog") as ConfirmationDialog
	if dialog == null or not _right_click_row(editor, "Bank.ai") or not _choose(editor, "New File"):
		return
	expect(dialog.visible, "%NewFileDialog is not open after choosing New File on the Bank.ai row.")


# --- Delete: the dialog (AC-5) ---------------------------------------------------------------------

func AC5_Delete_on_Bank_ai_opens_the_Delete_File_dialog_naming_its_importers() -> void:
	var editor := _open_p()
	var dialog := _open_delete(editor, "Bank.ai")
	var message := _unique(editor, "DeleteFileMessage")
	if dialog == null or message == null:
		return
	expect_eq(dialog.title, DELETE_FILE_TITLE, "Title of %DeleteFileDialog")
	expect(dialog.is_ancestor_of(message), "%DeleteFileMessage is not inside %DeleteFileDialog.")
	expect_eq(str(message.get("text")), BANK_MESSAGE, "%DeleteFileMessage.text for Bank.ai")
	expect_eq(dialog.get_ok_button().text, "Delete", "Text of %DeleteFileDialog's OK button")
	expect_eq(dialog.get_cancel_button().text, "Cancel", "Text of %DeleteFileDialog's cancel button")


func AC5_Delete_on_Other_ai_shows_only_the_first_two_lines() -> void:
	var editor := _open_p()
	var dialog := _open_delete(editor, "Other.ai")
	var message := _unique(editor, "DeleteFileMessage")
	if dialog == null or message == null:
		return
	expect_eq(str(message.get("text")), OTHER_MESSAGE, "%DeleteFileMessage.text for Other.ai")


func AC5_the_Delete_File_dialog_is_modal_with_Cancel_left_of_Delete() -> void:
	var editor := _open_p()
	var dialog := _open_delete(editor, "Bank.ai")
	if dialog == null:
		return
	expect(dialog.exclusive, "%DeleteFileDialog.exclusive is false: the dialog is not modal.")
	_expect_cancel_left_of_ok(dialog, "Delete")


## D1: "with the New File dialog's look"; the assumed decisions: "the Delete button has the same Accent look as Create".
func AC5_D1_the_Delete_File_dialog_has_the_New_File_dialogs_look() -> void:
	var editor := _open_p()
	_expect_look_of_new_file_dialog(editor, _delete_dialog(editor), "%DeleteFileDialog")


## Added at VERIFY. D1 (a dialog with the New File dialog's look, centred, with Cancel and Delete): the first time the
## dialog opens in an editor, it fits in the window, so its Cancel and Delete buttons can be seen and clicked. (Seen at verify: the first opening was 324 x 2033 at the top of the
## window, the buttons below its bottom edge; from the second opening on it was 324 x 143 and centred.)
func AC5_D1_the_Delete_File_dialog_fits_the_window_the_first_time_it_opens() -> void:
	var editor := _open_p()
	var dialog := _open_delete(editor, "Bank.ai")
	if dialog == null:
		return
	_expect_inside_window(dialog, "%DeleteFileDialog, opened for the first time on Bank.ai")


# --- Delete: what it does (AC-6 to AC-10) ----------------------------------------------------------

func AC6_the_Delete_button_deletes_Bank_ai_from_the_list_and_the_folder_at_once() -> void:
	_expect_bank_deleted(false)


func AC6_Enter_deletes_Bank_ai_from_the_list_and_the_folder_at_once() -> void:
	_expect_bank_deleted(true)


func _expect_bank_deleted(enter: bool) -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var list := _file_list(editor)
	var dialog := _open_delete(editor, "Bank.ai")
	if list == null or dialog == null:
		return
	var how := "Enter" if enter else "Delete (confirmed)"
	if enter:
		_press_key(KEY_ENTER)
	else:
		dialog.confirmed.emit()
	expect(not dialog.visible, "After %s, %%DeleteFileDialog is still open." % how)
	expect_eq(_items(list), ["main.ai", "Other.ai", "Tax.ai"] as Array[String], "After %s on Bank.ai, items of %%FileList" % how)
	expect_eq(_entries_in(folder), ["Other.ai", "Tax.ai", "main.ai"] as Array[String], "After %s on Bank.ai, with no Apply, the files in the folder" % how)
	_expect_open(editor, "main.ai", MAIN_P, "After %s on Bank.ai" % how)
	if _open_file(editor, "Tax.ai"):
		_expect_open(editor, "Tax.ai", TAX_P, "After %s on Bank.ai, opening Tax.ai" % how)
	if _open_file(editor, "Other.ai"):
		_expect_open(editor, "Other.ai", OTHER_P, "After %s on Bank.ai, opening Other.ai" % how)
	_expect_bytes(folder, "main.ai", MAIN_P, "after %s on Bank.ai" % how)
	_expect_bytes(folder, "Tax.ai", TAX_P, "after %s on Bank.ai" % how)
	_expect_bytes(folder, "Other.ai", OTHER_P, "after %s on Bank.ai" % how)


func AC6_Cancel_changes_nothing() -> void:
	_expect_delete_cancelled(false)


func AC6_Escape_changes_nothing() -> void:
	_expect_delete_cancelled(true)


func _expect_delete_cancelled(escape: bool) -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var list := _file_list(editor)
	var dialog := _open_delete(editor, "Bank.ai")
	if list == null or dialog == null:
		return
	var how := "Escape" if escape else "Cancel (canceled)"
	if escape:
		_press_key(KEY_ESCAPE)
	else:
		dialog.canceled.emit()
	expect(not dialog.visible, "After %s, %%DeleteFileDialog is still open." % how)
	expect_eq(_items(list), P_LIST, "After %s in the Delete dialog of Bank.ai, items of %%FileList" % how)
	_expect_open(editor, "main.ai", MAIN_P, "After %s in the Delete dialog" % how)
	_expect_p_on_disk(folder, "after %s in the Delete dialog" % how)


func AC7_deleting_the_open_file_opens_main_ai_with_empty_undo() -> void:
	var editor := _open_p()
	var code := _code_input(editor)
	if code == null or not _open_file(editor, "Bank.ai"):
		return
	# Something to undo in Bank.ai, its text unchanged.
	code.insert_text_at_caret("x")
	code.backspace()
	if not code.has_undo():
		problem("Setup: typing and erasing a character in Bank.ai left nothing to undo.")
		return
	var dialog := _open_delete(editor, "Bank.ai")
	if dialog == null:
		return
	dialog.confirmed.emit()
	_expect_open(editor, "main.ai", MAIN_P, "After deleting the open Bank.ai")
	expect(not code.has_undo(), "After deleting the open Bank.ai, %CodeInput.has_undo() is true; Undo must do nothing.")


func AC8_after_deleting_Bank_ai_Run_shows_one_error_line_in_main_ai_line_1() -> void:
	var sandbox := open_sandbox(_p_folder())
	var editor := sandbox_editor(sandbox)
	var dialog := _open_delete(editor, "Bank.ai")
	if dialog == null:
		return
	dialog.confirmed.emit()
	if not press_run(editor):
		return
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("main.ai:1:"),
			"After deleting Bank.ai and pressing Run, the console: expected one line starting main.ai:1:, got %s." % [lines])
	_expect_open(editor, "main.ai", MAIN_P, "After deleting Bank.ai and pressing Run")


func AC9_deleting_a_new_file_never_applied_leaves_the_folder_as_it_was() -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var list := _file_list(editor)
	if list == null or not _create(editor, "zoo"):
		return
	var dialog := _open_delete(editor, "Zoo.ai")
	if dialog == null:
		return
	dialog.confirmed.emit()
	expect_eq(_items(list), P_LIST, "After creating Zoo.ai and deleting it, items of %FileList")
	expect_eq(_entries_in(folder), P_FOLDER, "After creating Zoo.ai and deleting it, the files in the folder")
	_expect_p_on_disk(folder, "after creating Zoo.ai and deleting it")


func AC10_after_deleting_Bank_ai_New_File_takes_the_name_bank() -> void:
	var editor := _open_p()
	var dialog := _open_delete(editor, "Bank.ai")
	var new_dialog := _typed(editor, "NewFileDialog", "ConfirmationDialog") as ConfirmationDialog
	var field := _typed(editor, "NewFileName", "LineEdit") as LineEdit
	var preview := _typed(editor, "NewFilePreview", "Label") as Label
	if dialog == null or new_dialog == null or field == null or preview == null:
		return
	dialog.confirmed.emit()
	if not _right_click_empty(editor) or not _choose(editor, "New File"):
		return
	field.text = "bank"
	field.text_changed.emit("bank")
	expect_eq(preview.text, "Bank.ai", "After deleting Bank.ai and typing bank in the New File dialog, %NewFilePreview.text")
	expect(not new_dialog.get_ok_button().disabled, "After deleting Bank.ai and typing bank in the New File dialog, Create is disabled.")


## S1, S5: "If the file cannot be deleted ... nothing changes in the editor or on disk: the dialog closes, the file stays in
## the list as it was, and the console adds at its bottom one ... line naming the file". On Linux and macOS a file is
## deleted through its folder, so the folder is made read-only too; on Windows the read-only file is enough. Both are put
## back before the check ends, so its folder can be removed.
func AC24_a_file_that_cannot_be_deleted_stays_and_the_console_names_it() -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var list := _file_list(editor)
	var dialog := _open_delete(editor, "Bank.ai")
	if list == null or dialog == null:
		return
	var bank := folder.path_join("Bank.ai")
	FileAccess.set_unix_permissions(bank, FileAccess.UNIX_READ_OWNER | FileAccess.UNIX_READ_GROUP | FileAccess.UNIX_READ_OTHER)
	FileAccess.set_unix_permissions(folder, FileAccess.UNIX_READ_OWNER | FileAccess.UNIX_EXECUTE_OWNER
			| FileAccess.UNIX_READ_GROUP | FileAccess.UNIX_EXECUTE_GROUP | FileAccess.UNIX_READ_OTHER | FileAccess.UNIX_EXECUTE_OTHER)
	dialog.confirmed.emit()
	FileAccess.set_unix_permissions(folder, FileAccess.UNIX_READ_OWNER | FileAccess.UNIX_WRITE_OWNER | FileAccess.UNIX_EXECUTE_OWNER
			| FileAccess.UNIX_READ_GROUP | FileAccess.UNIX_EXECUTE_GROUP | FileAccess.UNIX_READ_OTHER | FileAccess.UNIX_EXECUTE_OTHER)
	FileAccess.set_unix_permissions(bank, FileAccess.UNIX_READ_OWNER | FileAccess.UNIX_WRITE_OWNER | FileAccess.UNIX_READ_GROUP | FileAccess.UNIX_READ_OTHER)

	expect(not dialog.visible, "After a Delete that failed, %DeleteFileDialog is still open.")
	expect_eq(_items(list), P_LIST, "After a Delete of the read-only Bank.ai, items of %FileList")
	_expect_p_on_disk(folder, "after a Delete of the read-only Bank.ai")
	var lines := console_lines_of(editor)
	expect(not lines.is_empty() and lines[-1].contains("Bank.ai"),
			"After a Delete of the read-only Bank.ai, the console's last line: expected it to name Bank.ai, got %s." % [lines[-1] if not lines.is_empty() else "(no line)"])
	if _open_file(editor, "Bank.ai"):
		_expect_open(editor, "Bank.ai", BANK_P, "After a Delete of the read-only Bank.ai, opening Bank.ai")


# --- Rename: the dialog (AC-11 to AC-13) -----------------------------------------------------------

func AC11_Rename_on_Bank_ai_opens_the_Rename_File_dialog_with_Bank_selected() -> void:
	var editor := _open_p()
	var dialog := _open_rename(editor, "Bank.ai")
	var field := _rename_field(editor)
	var preview := _rename_preview(editor)
	var checkbox := _rename_checkbox(editor)
	if dialog == null or field == null or preview == null or checkbox == null:
		return
	expect_eq(dialog.title, RENAME_FILE_TITLE, "Title of %RenameFileDialog")
	for node: Node in [field, preview, checkbox]:
		expect(dialog.is_ancestor_of(node), "%%%s is not inside %%RenameFileDialog." % node.name)
	expect_eq(field.text, "Bank", "%RenameFileName.text when the dialog opens")
	expect(field.has_selection() and field.get_selected_text() == "Bank",
			"%%RenameFileName: expected all of Bank selected when the dialog opens, got the selection \"%s\"." % field.get_selected_text())
	expect_eq(preview.text, "Bank.ai", "%RenamePreview.text when the dialog opens")
	expect(dialog.get_ok_button().disabled, "Rename is enabled when the dialog opens with the current name.")
	expect(checkbox.button_pressed, "%RenameUpdateReferences is not checked when the dialog opens.")
	expect_eq(checkbox.text, CHECKBOX_LABEL, "%RenameUpdateReferences.text")
	expect_eq(dialog.get_ok_button().text, "Rename", "Text of %RenameFileDialog's OK button")
	expect_eq(dialog.get_cancel_button().text, "Cancel", "Text of %RenameFileDialog's cancel button")


func AC11_the_Rename_File_dialog_is_modal_with_Cancel_left_of_Rename() -> void:
	var editor := _open_p()
	var dialog := _open_rename(editor, "Bank.ai")
	if dialog == null:
		return
	expect(dialog.exclusive, "%RenameFileDialog.exclusive is false: the dialog is not modal.")
	_expect_cancel_left_of_ok(dialog, "Rename")


## N1: "with the New File dialog's look".
func AC11_N1_the_Rename_File_dialog_has_the_New_File_dialogs_look() -> void:
	var editor := _open_p()
	_expect_look_of_new_file_dialog(editor, _rename_dialog(editor), "%RenameFileDialog")


## Added at VERIFY. N1: as for the Delete dialog, the first opening fits in the window.
func AC11_N1_the_Rename_File_dialog_fits_the_window_the_first_time_it_opens() -> void:
	var editor := _open_p()
	var dialog := _open_rename(editor, "Bank.ai")
	if dialog == null:
		return
	_expect_inside_window(dialog, "%RenameFileDialog, opened for the first time on Bank.ai")


## The dialog's rectangle lies inside the root window, so all of it, its buttons included, can be seen and clicked.
## (Where PopupCentered puts it is not judged here: headless, it centres on the project's 1920 x 1080 window size, not on
## the harness's root size; centring stays a person's check.)
func _expect_inside_window(dialog: Window, what: String) -> void:
	var window := Rect2i(Vector2i.ZERO, root.size)
	var rect := Rect2i(dialog.position, dialog.size)
	expect(rect.position.y >= 0 and rect.size.y <= window.size.y and rect.size.x <= window.size.x,
		"%s: its rectangle %s does not fit in the window %s, so part of it, its buttons included, is out of sight." % [what, rect, window])


## N2 as the dialog shows it: the preview, its colour and whether Rename is enabled follow the typing.
func AC12_the_preview_and_Rename_follow_the_typing() -> void:
	var editor := _open_p()
	var dialog := _open_rename(editor, "Bank.ai")
	var preview := _rename_preview(editor)
	if dialog == null or preview == null or _rename_field(editor) == null:
		return
	# Typed, what the preview shows ("=" exactly, "~" contains, "" empty), its colour ("" not judged), Rename enabled.
	var rows := [
		["piggy bank", "=", "PiggyBank.ai", SECONDARY_TEXT, true],
		["tax", "~", "Tax.ai", ERROR, false],
		["Population", "~", "Population", ERROR, false],
		["bank", "=", "Bank.ai", SECONDARY_TEXT, false],
		["   ", "=", "", "", false],
		["BAnk", "=", "BAnk.ai", SECONDARY_TEXT, true],
	]
	for row: Array in rows:
		var typed: String = row[0]
		_type(editor, typed)
		var what := "In the Rename dialog of Bank.ai, after typing \"%s\"" % typed
		if row[1] == "=":
			expect_eq(preview.text, row[2], "%s, %%RenamePreview.text" % what)
		elif not preview.text.contains(row[2]):
			problem("%s, %%RenamePreview.text: expected a problem containing \"%s\", got \"%s\"." % [what, row[2], preview.text])
		if row[3] != "":
			expect_colour(_text_colour(preview), row[3], "%s, colour of %%RenamePreview" % what)
		var enabled: bool = row[4]
		expect(dialog.get_ok_button().disabled != enabled, "%s, Rename is %s; expected it %s."
				% [what, "disabled" if dialog.get_ok_button().disabled else "enabled", "enabled" if enabled else "disabled"])


## N2: Enter on a name that is not valid does nothing; the dialog stays open.
func AC12_N4_Enter_with_the_current_or_a_refused_name_renames_nothing() -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var dialog := _open_rename(editor, "Bank.ai")
	var field := _rename_field(editor)
	var list := _file_list(editor)
	if dialog == null or field == null or list == null:
		return
	for typed: String in ["bank", "tax", ""]:
		_type(editor, typed)
		field.text_submitted.emit(field.text)
		var what := "After typing \"%s\" and Enter in the Rename dialog" % typed
		expect(dialog.visible, "%s, the dialog closed; expected it to stay open." % what)
		expect_eq(_items(list), P_LIST, "%s, items of %%FileList" % what)
	_expect_p_on_disk(folder, "after Enter with names that are not valid")


func AC13_the_checkbox_is_checked_again_each_time_the_dialog_opens() -> void:
	var editor := _open_p()
	var dialog := _open_rename(editor, "Bank.ai")
	var checkbox := _rename_checkbox(editor)
	if dialog == null or checkbox == null:
		return
	checkbox.button_pressed = false
	dialog.canceled.emit()
	if _open_rename(editor, "Bank.ai") == null:
		return
	expect(checkbox.button_pressed, "After unchecking the checkbox, Cancel, and Rename again, %RenameUpdateReferences is not checked.")


## N1: the field holds the current name each time, even after typing and cancelling.
func AC13_N1_the_field_holds_the_current_name_each_time_the_dialog_opens() -> void:
	var editor := _open_p()
	var dialog := _open_rename(editor, "Bank.ai")
	if dialog == null or _rename_field(editor) == null:
		return
	_type(editor, "piggy bank")
	dialog.canceled.emit()
	if _open_rename(editor, "Tax.ai") == null:
		return
	expect_eq(_rename_field(editor).text, "Tax", "After typing in Bank.ai's Rename dialog, Cancel, and Rename on Tax.ai, %RenameFileName.text")
	expect_eq(_rename_preview(editor).text, "Tax.ai", "Then %RenamePreview.text")


# --- Rename: the editor (AC-18) --------------------------------------------------------------------

func AC18_renaming_the_open_Bank_ai_shows_PiggyBank_ai_in_the_list_the_tab_and_the_code_area() -> void:
	_expect_open_bank_renamed(false)


func AC18_N4_Enter_renames_the_same_way() -> void:
	_expect_open_bank_renamed(true)


func _expect_open_bank_renamed(enter: bool) -> void:
	var editor := _open_p()
	var code := _code_input(editor)
	var list := _file_list(editor)
	if code == null or list == null or not _open_file(editor, "Bank.ai"):
		return
	code.insert_text_at_caret("x")
	code.backspace()
	if not code.has_undo():
		problem("Setup: typing and erasing a character in Bank.ai left nothing to undo.")
		return
	var how := "Enter (text_submitted)" if enter else "Rename (confirmed)"
	var dialog := _rename(editor, "Bank.ai", "piggy bank", true, enter)
	if dialog == null:
		return
	expect(not dialog.visible, "After %s, %%RenameFileDialog is still open." % how)
	expect_eq(_items(list), ["main.ai", "Other.ai", "PiggyBank.ai", "Tax.ai"] as Array[String], "After renaming Bank.ai to piggy bank by %s, items of %%FileList" % how)
	_expect_open(editor, "PiggyBank.ai", PIGGY_BANK_AFTER, "After renaming the open Bank.ai to piggy bank by %s" % how)
	expect(not code.has_undo(), "After renaming the open Bank.ai by %s, %%CodeInput.has_undo() is true; Undo must do nothing." % how)
	for pair: Array in [["main.ai", MAIN_AFTER], ["Tax.ai", TAX_AFTER], ["Other.ai", OTHER_P]]:
		if _open_file(editor, pair[0]):
			_expect_open(editor, pair[0], pair[1], "After renaming Bank.ai by %s, opening %s" % [how, pair[0]])


func AC18_Cancel_changes_nothing() -> void:
	_expect_rename_cancelled(false)


func AC18_Escape_changes_nothing() -> void:
	_expect_rename_cancelled(true)


func _expect_rename_cancelled(escape: bool) -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var list := _file_list(editor)
	if list == null or not _open_file(editor, "Bank.ai"):
		return
	var dialog := _open_rename(editor, "Bank.ai")
	if dialog == null:
		return
	_type(editor, "piggy bank")
	var how := "Escape" if escape else "Cancel (canceled)"
	if escape:
		_press_key(KEY_ESCAPE)
	else:
		dialog.canceled.emit()
	expect(not dialog.visible, "After typing piggy bank and %s, %%RenameFileDialog is still open." % how)
	expect_eq(_items(list), P_LIST, "After typing piggy bank and %s, items of %%FileList" % how)
	_expect_open(editor, "Bank.ai", BANK_P, "After typing piggy bank and %s" % how)
	_expect_p_on_disk(folder, "after typing piggy bank and %s" % how)


# --- Rename: the disk (AC-19 to AC-23) -------------------------------------------------------------

func AC19_with_the_checkbox_checked_the_folder_gets_the_rename_applied_to_the_saved_texts_at_once() -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var code := _code_input(editor)
	if code == null:
		return
	code.text = MAIN_P + "print(1)"
	if _rename(editor, "Bank.ai", "piggy bank", true) == null:
		return
	expect_eq(_entries_in(folder), ["Other.ai", "PiggyBank.ai", "Tax.ai", "main.ai"] as Array[String], "After the rename, with no Apply, the files in the folder")
	_expect_bytes(folder, "main.ai", MAIN_AFTER, "after the rename (the unapplied print(1) is not written)")
	_expect_bytes(folder, "PiggyBank.ai", PIGGY_BANK_AFTER, "after the rename")
	_expect_bytes(folder, "Tax.ai", TAX_AFTER, "after the rename")
	_expect_bytes(folder, "Other.ai", OTHER_P, "after the rename")
	_expect_open(editor, "main.ai", MAIN_AFTER + "print(1)", "After the rename, in the editor")


## N7: "If the rename changed the open file's text, Undo in it does nothing afterwards": here the open main.ai.
func AC19_N7_the_open_main_ai_changed_by_the_rename_has_empty_undo() -> void:
	var editor := _open_p()
	var code := _code_input(editor)
	if code == null:
		return
	code.text = MAIN_P + "print(1)"
	code.insert_text_at_caret("x")
	code.backspace()
	if not code.has_undo():
		problem("Setup: typing and erasing a character in main.ai left nothing to undo.")
		return
	if _rename(editor, "Bank.ai", "piggy bank", true) == null:
		return
	_expect_open(editor, "main.ai", MAIN_AFTER + "print(1)", "After renaming Bank.ai with main.ai open")
	expect(not code.has_undo(), "After the rename changed the open main.ai, %CodeInput.has_undo() is true; Undo must do nothing.")


func AC20_with_the_checkbox_cleared_only_the_file_is_renamed_on_disk() -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var code := _code_input(editor)
	if code == null:
		return
	code.text = MAIN_P + "print(1)"
	if _rename(editor, "Bank.ai", "piggy bank", false) == null:
		return
	expect_eq(_entries_in(folder), ["Other.ai", "PiggyBank.ai", "Tax.ai", "main.ai"] as Array[String], "After the rename with the checkbox cleared, the files in the folder")
	_expect_bytes(folder, "PiggyBank.ai", BANK_P, "after the rename with the checkbox cleared (Bank.ai's former bytes)")
	_expect_bytes(folder, "main.ai", MAIN_P, "after the rename with the checkbox cleared")
	_expect_bytes(folder, "Tax.ai", TAX_P, "after the rename with the checkbox cleared")
	_expect_bytes(folder, "Other.ai", OTHER_P, "after the rename with the checkbox cleared")
	_expect_open(editor, "main.ai", MAIN_P + "print(1)", "After the rename with the checkbox cleared, in the editor")
	if _open_file(editor, "PiggyBank.ai"):
		_expect_open(editor, "PiggyBank.ai", BANK_P, "After the rename with the checkbox cleared, opening PiggyBank.ai")


func AC21_a_case_only_rename_leaves_exactly_one_file_named_in_the_new_case() -> void:
	var folder := check_folder()
	_write(folder, "Trafficlights.ai", "class Trafficlights:\n    var a = 1\n".to_utf8_buffer())
	var editor := _open_editor(folder)
	var list := _file_list(editor)
	if list == null or _rename(editor, "Trafficlights.ai", "traffic lights", true) == null:
		return
	var found: Array[String] = []
	for name in _entries_in(folder):
		if name.to_lower() == "trafficlights.ai":
			found.append(name)
	expect_eq(found, ["TrafficLights.ai"] as Array[String], "After renaming Trafficlights.ai to traffic lights, its files in the folder")
	if found.size() == 1:
		var text := FileAccess.get_file_as_bytes(folder.path_join(found[0])).get_string_from_utf8()
		expect(text.begins_with("class TrafficLights:"), "TrafficLights.ai on disk: expected it to start class TrafficLights:, got \"%s\"." % _shown(text))
	expect_eq(_items(list), ["main.ai", "TrafficLights.ai"] as Array[String], "After the case-only rename, items of %FileList")


func AC22_renaming_a_file_never_applied_writes_nothing() -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var list := _file_list(editor)
	if list == null or not _create(editor, "zoo"):
		return
	if _rename(editor, "Zoo.ai", "park", true) == null:
		return
	expect_eq(_items(list), ["main.ai", "Bank.ai", "Other.ai", "Park.ai", "Tax.ai"] as Array[String], "After creating Zoo.ai and renaming it to park, items of %FileList")
	expect_eq(_entries_in(folder), P_FOLDER, "After creating Zoo.ai and renaming it to park, the files in the folder")
	_expect_p_on_disk(folder, "after creating Zoo.ai and renaming it to park")


func AC23_a_name_taken_in_the_folder_since_launch_is_refused_at_Rename() -> void:
	var folder := _p_folder()
	var editor := _open_editor(folder)
	var list := _file_list(editor)
	var preview := _rename_preview(editor)
	if list == null or preview == null:
		return
	_write(folder, "Vault.ai", "x".to_utf8_buffer())
	var dialog := _open_rename(editor, "Bank.ai")
	if dialog == null:
		return
	_type(editor, "vault")
	dialog.confirmed.emit()
	expect(dialog.visible, "After Rename with Vault.ai written into the folder since launch, the dialog closed; it must stay open.")
	expect(preview.text.contains("Vault.ai") and preview.text != "Vault.ai",
			"After Rename, %%RenamePreview.text: expected a problem containing \"Vault.ai\", got \"%s\"." % preview.text)
	expect_colour(_text_colour(preview), ERROR, "After Rename refused, colour of %RenamePreview")
	expect(dialog.get_ok_button().disabled, "After Rename refused by Vault.ai in the folder, Rename is enabled.")
	expect_eq(_items(list), P_LIST, "After Rename refused, items of %FileList")
	_expect_p_on_disk(folder, "after Rename refused", ["Bank.ai", "Other.ai", "Tax.ai", "Vault.ai", "main.ai"] as Array[String])
	_expect_bytes(folder, "Vault.ai", "x", "after Rename refused")


# --- Running and keys (AC-25, AC-26) ---------------------------------------------------------------

func AC25_deleting_Bank_ai_leaves_the_running_program_running() -> void:
	_expect_program_keeps_running(true)


func AC25_renaming_Bank_ai_leaves_the_running_program_running() -> void:
	_expect_program_keeps_running(false)


func _expect_program_keeps_running(delete: bool) -> void:
	var folder := check_folder()
	_write(folder, "main.ai", LOOP_MAIN.to_utf8_buffer())
	_write(folder, "Bank.ai", BANK_P.to_utf8_buffer())
	var sandbox := open_sandbox(folder)
	var editor := sandbox_editor(sandbox)
	if editor == null or not press_apply(editor):
		return
	if not advance_clock(sandbox, MONTH_SECONDS + 1.0):
		return
	var before := console_lines_of(editor).count("1")
	if before < 1:
		problem("Setup: the applied program printed no 1 in its first month: the console holds %s." % [console_lines_of(editor)])
		return
	var what := "deleting" if delete else "renaming"
	if delete:
		var dialog := _open_delete(editor, "Bank.ai")
		if dialog == null:
			return
		dialog.confirmed.emit()
	elif _rename(editor, "Bank.ai", "piggy bank", true) == null:
		return
	advance_clock(sandbox, MONTH_SECONDS + 1.0)
	var lines := console_lines_of(editor)
	expect(lines.count("1") > before, "After %s Bank.ai and a month passing, no new 1 was printed: the console holds %s." % [what, lines])
	for line in lines:
		expect(RegEx.create_from_string(ERROR_LINE).search(line) == null, "After %s Bank.ai, the console shows an error line: %s." % [what, line])
	expect_eq(str(editor.get("RunnerMode")), "Always", "After %s Bank.ai and a month passing, %%CodeEditor.RunnerMode" % what)


func AC26_Ctrl_Tab_F5_and_Shift_F5_do_nothing_while_the_Delete_File_dialog_is_open() -> void:
	_expect_keys_blocked(true)


func AC26_Ctrl_Tab_F5_and_Shift_F5_do_nothing_while_the_Rename_File_dialog_is_open() -> void:
	_expect_keys_blocked(false)


## The applied loop runs (RunnerMode Always); F5 would run it once and Shift+F5 stop it. Once the dialog is cancelled, the
## same keys work, so they did reach the game.
func _expect_keys_blocked(delete: bool) -> void:
	var folder := check_folder()
	_write(folder, "main.ai", "while true:\n    wait_month()\n".to_utf8_buffer())
	_write(folder, "Bank.ai", BANK_P.to_utf8_buffer())
	var sandbox := open_sandbox(folder)
	var editor := sandbox_editor(sandbox)
	var window: Control = null
	if sandbox != null:
		window = sandbox.get_node_or_null("%CodeEditorWindow") as Control
	if editor == null or window == null:
		problem("Setup: the sandbox has no %CodeEditorWindow or code editor.")
		return
	if str(editor.get("RunnerMode")) != "Always":
		problem("Setup: the program loaded at launch is not running (RunnerMode is %s)." % editor.get("RunnerMode"))
		return
	var dialog := _open_delete(editor, "Bank.ai") if delete else _open_rename(editor, "Bank.ai")
	if dialog == null:
		return
	var name := "Delete File" if delete else "Rename File"
	var lines := console_lines_of(editor)
	_stage_key(sandbox, KEY_F5)
	_stage_key(sandbox, KEY_F5, true)
	_stage_key(sandbox, KEY_TAB, false, true)
	expect_eq(console_lines_of(editor), lines, "Console lines after F5, Shift+F5 and Ctrl+Tab with the %s dialog open" % name)
	expect_eq(str(editor.get("RunnerMode")), "Always", "%%CodeEditor.RunnerMode after F5 and Shift+F5 with the %s dialog open" % name)
	expect(window.visible, "With the %s dialog open, Ctrl+Tab hid %%CodeEditorWindow." % name)
	expect(dialog.visible, "After the keys, the %s dialog is no longer open." % name)
	dialog.canceled.emit()
	if dialog.visible:
		problem("Setup: cancelling the %s dialog did not close it." % name)
		return
	_stage_key(sandbox, KEY_F5, true)
	expect_eq(str(editor.get("RunnerMode")), "None", "Setup: after the %s dialog was cancelled, Shift+F5 did not stop the program (RunnerMode)" % name)


# --- Helpers ---------------------------------------------------------------------------------------

## A new save folder of the check's own holding project P.
func _p_folder() -> String:
	var folder := check_folder()
	_write(folder, "main.ai", MAIN_P.to_utf8_buffer())
	_write(folder, "Bank.ai", BANK_P.to_utf8_buffer())
	_write(folder, "Tax.ai", TAX_P.to_utf8_buffer())
	_write(folder, "Other.ai", OTHER_P.to_utf8_buffer())
	return folder


## A code editor launched on a folder holding P, with main.ai open.
func _open_p() -> Control:
	return _open_editor(_p_folder())


## A new code editor whose SaveFolder is `folder`, added to the scene tree: a launch.
func _open_editor(folder: String) -> Control:
	if not ResourceLoader.exists(EDITOR_SCENE):
		problem("%s does not exist." % EDITOR_SCENE)
		return null
	var editor := (load(EDITOR_SCENE) as PackedScene).instantiate() as Control
	if editor == null:
		problem("The root of %s is not a Control." % EDITOR_SCENE)
		return null
	use_own_save_folder(editor, folder)
	root.add_child(editor)
	return editor


## Lays out the containers of the editor at once (they would on the next frame), so rows have their places.
func _lay_out(editor: Node) -> void:
	var containers: Array[Node] = []
	if editor is Container:
		containers.append(editor)
	containers.append_array(editor.find_children("*", "Container", true, false))
	for container in containers:
		container.notification(Container.NOTIFICATION_SORT_CHILDREN)


func _right_click(target: Control, local: Vector2) -> void:
	var event := InputEventMouseButton.new()
	event.button_index = MOUSE_BUTTON_RIGHT
	event.pressed = true
	event.position = local
	event.global_position = target.get_global_transform() * local
	target.gui_input.emit(event)


## Right-clicks the row of `file_name`. False, with the problem reported, when there is no such row or it has no place.
func _right_click_row(editor: Node, file_name: String) -> bool:
	var list := _file_list(editor)
	if list == null:
		return false
	var index := _items(list).find(file_name)
	if index < 0:
		problem("%%FileList has no row %s to right-click: it holds %s." % [file_name, _items(list)])
		return false
	_lay_out(editor)
	list.force_update_list_size()
	var rect := list.get_item_rect(index)
	if rect.size.x <= 0 or rect.size.y <= 0:
		problem("Setup: the row %s of %%FileList has no size (%s), so it cannot be right-clicked." % [file_name, rect])
		return false
	_right_click(list, rect.get_center())
	return true


## Right-clicks %FileList below its last row.
func _right_click_empty(editor: Node) -> bool:
	var list := _file_list(editor)
	if list == null:
		return false
	_lay_out(editor)
	list.force_update_list_size()
	var bottom := 0.0
	for index in list.item_count:
		bottom = maxf(bottom, list.get_item_rect(index).end.y)
	_right_click(list, Vector2(8.0, bottom + 40.0))
	return true


## Right-clicks the Files card's title: on %FilesPanel, at the centre of %FilesTitle.
func _right_click_title(editor: Node) -> bool:
	var panel := _unique(editor, "FilesPanel") as Control
	var title := _unique(editor, "FilesTitle") as Control
	if panel == null or title == null:
		return false
	_lay_out(editor)
	var centre := title.get_global_rect().get_center()
	_right_click(panel, panel.get_global_transform().affine_inverse() * centre)
	return true


## The texts of the menu's entries, separators shown as ---.
func _entries(menu: PopupMenu) -> Array[String]:
	var entries: Array[String] = []
	for index in menu.item_count:
		entries.append("---" if menu.is_item_separator(index) else menu.get_item_text(index))
	return entries


func _disabled_entries(menu: PopupMenu) -> Array[String]:
	var entries: Array[String] = []
	for index in menu.item_count:
		if menu.is_item_disabled(index):
			entries.append(menu.get_item_text(index))
	return entries


## Chooses the entry with this text in %FilesMenu. False, with the problem reported, when it has none.
func _choose(editor: Node, entry: String) -> bool:
	var menu := _files_menu(editor)
	if menu == null:
		return false
	var index := _entries(menu).find(entry)
	if index < 0:
		problem("%%FilesMenu has no entry %s: it holds %s." % [entry, _entries(menu)])
		return false
	# A click on an entry closes the menu first, as Godot does.
	menu.hide()
	menu.id_pressed.emit(menu.get_item_id(index))
	return true


## Right-click on the row, Delete. The dialog when it opened; null, with the problem reported, otherwise.
func _open_delete(editor: Node, file_name: String) -> ConfirmationDialog:
	var dialog := _delete_dialog(editor)
	if dialog == null or not _right_click_row(editor, file_name) or not _choose(editor, "Delete"):
		return null
	if not dialog.visible:
		problem("%%DeleteFileDialog is not open after choosing Delete on the %s row." % file_name)
		return null
	return dialog


## Right-click on the row, Rename. The dialog when it opened; null, with the problem reported, otherwise.
func _open_rename(editor: Node, file_name: String) -> ConfirmationDialog:
	var dialog := _rename_dialog(editor)
	if dialog == null or not _right_click_row(editor, file_name) or not _choose(editor, "Rename"):
		return null
	if not dialog.visible:
		problem("%%RenameFileDialog is not open after choosing Rename on the %s row." % file_name)
		return null
	return dialog


## Rename on the row, type, set the checkbox, then Rename (or Enter). The dialog when it closed; null, with the problem
## reported, when it is still open.
func _rename(editor: Node, file_name: String, typed: String, update_references: bool, enter: bool = false) -> ConfirmationDialog:
	var dialog := _open_rename(editor, file_name)
	var field := _rename_field(editor)
	var checkbox := _rename_checkbox(editor)
	if dialog == null or field == null or checkbox == null:
		return null
	_type(editor, typed)
	checkbox.button_pressed = update_references
	if enter:
		field.text_submitted.emit(field.text)
	else:
		dialog.confirmed.emit()
	if dialog.visible:
		problem("Renaming %s to \"%s\" did not close %%RenameFileDialog (%%RenamePreview shows \"%s\")." % [file_name, typed, _rename_preview(editor).text if _rename_preview(editor) != null else ""])
		return null
	return dialog


## Types `text` into %RenameFileName: the whole text at once, as one change.
func _type(editor: Node, text: String) -> void:
	var field := _rename_field(editor)
	if field == null:
		return
	field.text = text
	field.text_changed.emit(text)


## New File, type, Create (spec 008). True when the dialog closed and the list grew by one file.
func _create(editor: Node, typed: String) -> bool:
	var list := _file_list(editor)
	var dialog := _typed(editor, "NewFileDialog", "ConfirmationDialog") as ConfirmationDialog
	var field := _typed(editor, "NewFileName", "LineEdit") as LineEdit
	var menu := _files_menu(editor)
	if list == null or dialog == null or field == null or menu == null or menu.item_count < 1:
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


## Presses and releases a key, pushed into the window as the player's key press would arrive.
func _press_key(keycode: Key) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = keycode
		event.physical_keycode = keycode
		event.pressed = pressed
		root.push_input(event)


## A key pressed and released in the stage's viewport, with Shift or Ctrl held when asked.
func _stage_key(stage: Node, keycode: Key, shift: bool = false, ctrl: bool = false) -> void:
	for pressed: bool in [true, false]:
		var event := InputEventKey.new()
		event.keycode = keycode
		event.physical_keycode = keycode
		event.shift_pressed = shift
		event.ctrl_pressed = ctrl
		event.pressed = pressed
		stage.get_viewport().push_input(event)


## Cancel left of the OK button, read after the button row is laid out.
func _expect_cancel_left_of_ok(dialog: ConfirmationDialog, ok_word: String) -> void:
	var ok := dialog.get_ok_button()
	var cancel := dialog.get_cancel_button()
	if ok.get_parent() is Container:
		(ok.get_parent() as Container).notification(Container.NOTIFICATION_SORT_CHILDREN)
	if is_equal_approx(cancel.global_position.x, ok.global_position.x):
		problem("Setup: %s and Cancel are both at x = %s, so the button row is not laid out and the order cannot be judged." % [ok_word, ok.global_position.x])
		return
	expect(cancel.global_position.x < ok.global_position.x,
			"Cancel is at x = %s and %s at x = %s; expected Cancel on the left." % [cancel.global_position.x, ok_word, ok.global_position.x])


## The dialog draws its frame, its buttons and their text as %NewFileDialog does (spec 008 AC-24, AC-30).
func _expect_look_of_new_file_dialog(editor: Node, dialog: ConfirmationDialog, what: String) -> void:
	var new_dialog := _typed(editor, "NewFileDialog", "ConfirmationDialog") as ConfirmationDialog
	if dialog == null or new_dialog == null:
		return
	expect_eq(dialog.transparent_bg, new_dialog.transparent_bg, "%s.transparent_bg (as %%NewFileDialog)" % what)
	for item: String in ["embedded_border", "embedded_unfocused_border", "panel"]:
		_expect_same_box(dialog.get_theme_stylebox(item), new_dialog.get_theme_stylebox(item), "%s, its %s box" % [what, item])
	for state: String in ["normal", "hover", "pressed", "disabled", "focus"]:
		_expect_same_box(dialog.get_ok_button().get_theme_stylebox(state), new_dialog.get_ok_button().get_theme_stylebox(state),
				"%s, its OK button's %s box (as Create)" % [what, state])
		_expect_same_box(dialog.get_cancel_button().get_theme_stylebox(state), new_dialog.get_cancel_button().get_theme_stylebox(state),
				"%s, its Cancel button's %s box" % [what, state])
	for colour: String in ["font_color", "font_disabled_color"]:
		expect_eq(dialog.get_ok_button().get_theme_color(colour), new_dialog.get_ok_button().get_theme_color(colour), "%s, its OK button's %s (as Create)" % [what, colour])
		expect_eq(dialog.get_cancel_button().get_theme_color(colour), new_dialog.get_cancel_button().get_theme_color(colour), "%s, its Cancel button's %s" % [what, colour])
	expect_eq(dialog.get_theme_color("title_color"), new_dialog.get_theme_color("title_color"), "%s, its title colour" % what)
	expect_eq(dialog.get_theme_font_size("title_font_size"), new_dialog.get_theme_font_size("title_font_size"), "%s, its title size" % what)


## Two boxes draw the same: both draw nothing, or both are flat boxes with the same fill, corners, border and shadow.
func _expect_same_box(actual: StyleBox, expected: StyleBox, what: String) -> void:
	if draws_nothing(actual) and draws_nothing(expected):
		return
	var a := actual as StyleBoxFlat
	var b := expected as StyleBoxFlat
	if a == null or b == null:
		if actual != expected:
			problem("%s: expected the same box as the New File dialog's (%s), got %s." % [what, expected, actual])
		return
	expect_eq([a.bg_color, a.corner_radius_top_left, a.border_width_top, a.border_color, a.shadow_size, a.shadow_color, a.draw_center],
			[b.bg_color, b.corner_radius_top_left, b.border_width_top, b.border_color, b.shadow_size, b.shadow_color, b.draw_center],
			"%s (fill, corner, border width, border colour, shadow size, shadow colour, draws its centre)" % what)


## The colour a label's text is drawn in: its font colour (from its label settings when it has them), tinted by its own
## modulation.
func _text_colour(label: Label) -> Color:
	var colour := label.get_theme_color("font_color")
	if label.label_settings != null:
		colour = label.label_settings.font_color
	return colour * label.self_modulate * label.modulate


## P on disk exactly: its four files (or `names`) with their bytes.
func _expect_p_on_disk(folder: String, when: String, names: Array[String] = P_FOLDER) -> void:
	expect_eq(_entries_in(folder), names, "The files in the folder %s" % when)
	_expect_bytes(folder, "main.ai", MAIN_P, when)
	_expect_bytes(folder, "Bank.ai", BANK_P, when)
	_expect_bytes(folder, "Tax.ai", TAX_P, when)
	_expect_bytes(folder, "Other.ai", OTHER_P, when)


func _write(folder: String, name: String, bytes: PackedByteArray) -> void:
	var path := folder.path_join(name)
	var file := FileAccess.open(path, FileAccess.WRITE)
	if file == null:
		problem("Setup: could not write %s (%s)." % [path, error_string(FileAccess.get_open_error())])
		return
	file.store_buffer(bytes)
	file.close()


## The file `name` in `folder` holds exactly the UTF-8 bytes of `expected`.
func _expect_bytes(folder: String, name: String, expected: String, when: String) -> void:
	var path := folder.path_join(name)
	if not FileAccess.file_exists(path):
		problem("%s on disk, %s: there is no such file. The folder holds %s." % [name, when, _entries_in(folder)])
		return
	var actual := FileAccess.get_file_as_bytes(path)
	if actual != expected.to_utf8_buffer():
		problem("%s on disk, %s: expected \"%s\", got \"%s\"." % [name, when, _shown(expected), _shown(actual.get_string_from_utf8())])


func _shown(text: String) -> String:
	return text.replace("\r", "\\r").replace("\n", "\\n")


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
	var tab := _typed(editor, "FileTab", "TabBar") as TabBar
	var code := _code_input(editor)
	if list != null:
		var index := _items(list).find(file_name)
		expect_eq(_selected(list), [index] if index >= 0 else ["(no row %s)" % file_name], "%s, selected items of %%FileList (indexes; %s is row %d)" % [when, file_name, index])
	if tab != null and tab.tab_count >= 1:
		expect_eq(tab.get_tab_title(0), file_name, "%s, title of %%FileTab" % when)
	if code != null:
		expect_eq(code.text, text, "%s, %%CodeInput.text" % when)


func _items(list: ItemList) -> Array[String]:
	var items: Array[String] = []
	for index in list.item_count:
		items.append(list.get_item_text(index))
	return items


func _selected(list: ItemList) -> Array:
	return Array(list.get_selected_items())


## The node with a scene-unique name of the contract. Null, with the problem reported, if it is missing.
func _unique(editor: Node, node_name: String) -> Node:
	if editor == null:
		return null
	var node := editor.get_node_or_null("%" + node_name)
	if node == null:
		problem("The code editor has no node with the scene-unique name %s." % node_name)
	return node


## The node with a scene-unique name, when it is of the type the contract gives. Null, with the problem reported, otherwise.
func _typed(editor: Node, node_name: String, type: String) -> Node:
	var node := _unique(editor, node_name)
	if node != null and not node.is_class(type):
		problem("%%%s is a %s; expected a %s." % [node_name, node.get_class(), type])
		return null
	return node


func _file_list(editor: Node) -> ItemList:
	return _typed(editor, "FileList", "ItemList") as ItemList


func _files_menu(editor: Node) -> PopupMenu:
	return _typed(editor, "FilesMenu", "PopupMenu") as PopupMenu


func _code_input(editor: Node) -> CodeEdit:
	return _typed(editor, "CodeInput", "CodeEdit") as CodeEdit


## D1 and N1 "with the New File dialog's look and modality": a ConfirmationDialog, as %NewFileDialog is.
func _delete_dialog(editor: Node) -> ConfirmationDialog:
	return _typed(editor, "DeleteFileDialog", "ConfirmationDialog") as ConfirmationDialog


func _rename_dialog(editor: Node) -> ConfirmationDialog:
	return _typed(editor, "RenameFileDialog", "ConfirmationDialog") as ConfirmationDialog


func _rename_field(editor: Node) -> LineEdit:
	return _typed(editor, "RenameFileName", "LineEdit") as LineEdit


func _rename_preview(editor: Node) -> Label:
	return _typed(editor, "RenamePreview", "Label") as Label


func _rename_checkbox(editor: Node) -> CheckBox:
	return _typed(editor, "RenameUpdateReferences", "CheckBox") as CheckBox
