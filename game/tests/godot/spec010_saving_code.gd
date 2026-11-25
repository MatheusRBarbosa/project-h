extends "res://tests/godot/checks.gd"
## Spec 010 - Saving the player's code between launches.
##
## [Scriptable]: the editor's property (AC-15), launching (AC-16, AC-17), the save moments (AC-18 to AC-21),
## only changed files written (AC-22), ignored files (AC-23, AC-24) and saving that fails (AC-25).
##
## Changed by spec 015 (A4 to A6, "Changes to earlier specs"): only a successful Apply saves. There is no autosave,
## and opening a file, creating one, quitting and leaving the tree write nothing; save failures are shown only at
## Apply, after the `Applied.` line. At launch the loaded code is applied, silently. The checks below follow the
## changed criteria; their names say what they now check.
## Checks named AC<n>_S<k>_... check a sentence of rule S<k> that the criterion does not spell out, under the
## criterion that covers that rule.
##
## Every editor here gets a folder of the check's own before it enters the tree (use_own_save_folder in
## checks.gd), filled by the check where the criterion says so. Nothing here reads or writes the player's save.
## As the spec says, the harness cannot wait, so:
## - "launch" is adding a new editor to the tree, with its SaveFolder set;
## - "quit" is `editor.notification(NOTIFICATION_WM_CLOSE_REQUEST)`, or removing the editor from the tree and
##   freeing it, as each check says;
## - "the disk" is the bytes of a file in the check's folder, read by the check;
## - "type" or "set the text" is setting %CodeInput.text; "open a file" is selecting its row in %FileList and
##   emitting `item_selected`; "press Apply" is emitting %ApplyButton's `pressed`; "create" is New File in
##   %FilesMenu, typing in %NewFileName and emitting %NewFileDialog's `confirmed` (as in spec 008's checks).
## AC-17 needs time to pass (spec 015 AC-25), so it uses the editor inside a copy of the sandbox, which has the clock.
## Spec 031: "press Apply" applies what is in the editor (press_apply in checks.gd: while an applied program plays,
## %ApplyButton reads Stop and is pressed once to stop first); the Applied line is B4's.
## The launch notice and a save-failure line are checked for the names and fragments S5 and S7 give, not their
## wording. Their colour (#D70015) cannot be read back from the console (a RichTextLabel keeps no readable record
## of the colour it draws a line in), so that part of AC-23 and AC-25 is a person's check.
## Expected bytes are written out here: GDScript cannot call SavedProject.Encode, so a text without a \r is
## encoded as its UTF-8 bytes, which is what S4 says Encode gives (AC-11 checks Encode itself).
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec010_saving_code.gd

const EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"

## The sample program (ProjectFiles.SampleMainSource, AC-14), as spec 031 B11 changed it (checks.gd SAMPLE_MAIN).
const SAMPLE_PROGRAM := SAMPLE_MAIN


# --- The editor's properties (AC-15) ---------------------------------------------------------------

## Changed by spec 015: "only SaveFolder is checked; AutosaveDelay no longer exists" (that it is gone is spec 015 AC-29).
func AC15_a_new_editor_has_SaveFolder_user_project() -> void:
	if not ResourceLoader.exists(EDITOR_SCENE):
		problem("%s does not exist." % EDITOR_SCENE)
		return
	var editor := (load(EDITOR_SCENE) as PackedScene).instantiate()
	if not "SaveFolder" in editor:
		problem("The code editor (the root of %s) has no property SaveFolder." % EDITOR_SCENE)
	else:
		expect_eq(editor.get("SaveFolder"), "user://project", "SaveFolder of a new code editor, before it enters the tree")
	# Never in the tree, but freed with a folder of the check's own all the same.
	use_own_save_folder(editor)
	editor.free()


# --- First launch (AC-16) --------------------------------------------------------------------------

## Changed by spec 015: "after quit nothing has been written (the folder does not exist); after a successful Apply the
## folder holds main.ai with the sample's bytes". The Apply is made by a second launch on the same folder, after the first
## editor quit and was freed.
func AC16_first_launch_with_an_empty_folder_writes_nothing_on_quit_and_Apply_writes_main_ai() -> void:
	_expect_first_launch(check_folder(), true)


func AC16_first_launch_with_a_folder_that_does_not_exist_creates_it_at_the_first_Apply() -> void:
	_expect_first_launch(check_folder_path(), false)


func _expect_first_launch(folder: String, exists: bool) -> void:
	var editor := _open_editor(folder)
	if editor == null:
		return
	_expect_launched_like_spec008_AC7(editor, "At launch with %s" % ("an empty folder" if exists else "a folder that does not exist"))
	expect_eq(_console_lines(editor), [] as Array[String], "Console lines at launch")
	if exists:
		expect_eq(_entries_in(folder), [] as Array[String], "Files and folders in the save folder at launch, before any save")
	else:
		expect(not DirAccess.dir_exists_absolute(folder), "The save folder was created at launch; S1 says it is created at the first save.")

	editor.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	_close(editor)
	if exists:
		expect_eq(_entries_in(folder), [] as Array[String], "Files and folders in the save folder after quit (nothing is written)")
	else:
		expect(not DirAccess.dir_exists_absolute(folder), "After quit, the save folder exists; nothing is written on quit (spec 015 A4).")

	var second := _open_editor(folder)
	if second == null:
		return
	_apply(second)
	if not DirAccess.dir_exists_absolute(folder):
		problem("After a successful Apply, the save folder does not exist.")
		return
	expect_eq(_entries_in(folder), ["main.ai"] as Array[String], "Files and folders in the save folder after Apply")
	_expect_bytes(folder, "main.ai", SAMPLE_PROGRAM.to_utf8_buffer(), "after Apply")


# --- Launch with saved files (AC-17) ---------------------------------------------------------------

const AC17_MAIN := "import Bus\nprint(Bus.add(2))"


## Changed by spec 015: instead of "Run shows 2", %ClockBar.Advance(10) shows 2 (the code was applied at launch, spec
## 015 AC-25). Checked on the editor inside a copy of the sandbox, the only place with a clock.
func AC17_launch_with_saved_files_lists_them_and_opens_main_ai() -> void:
	var folder := check_folder()
	_write(folder, "main.ai", AC17_MAIN.to_utf8_buffer())
	_write(folder, "Bus.ai", _new_class_source("Bus").to_utf8_buffer())
	_write(folder, "Zoo.ai", _new_class_source("Zoo").to_utf8_buffer())
	var sandbox := open_sandbox(folder)
	var editor := sandbox_editor(sandbox)
	var list := _file_list(editor)
	var code := _code_input(editor)
	if list == null or code == null:
		return
	expect_eq(_items(list), ["main.ai", "Bus.ai", "Zoo.ai"] as Array[String], "Items of %FileList at launch")
	expect_eq(_selected(list), [0], "Selected items of %FileList at launch (indexes)")
	var tab := _file_tab(editor)
	if tab != null and tab.tab_count >= 1:
		expect_eq(tab.get_tab_title(0), "main.ai", "Title of %FileTab at launch")
	expect_eq(code.text, AC17_MAIN, "%CodeInput.text at launch (main.ai's saved text)")
	expect(not code.has_undo(), "%CodeInput.has_undo() is true at launch; Undo must start empty.")
	expect_eq(_console_lines(editor), [] as Array[String], "Console lines at launch")
	# Spec 031: the code applied at launch plays as time passes, with no date header. Bus's attribute set-up, the print
	# line, then Bus.add's two lines: 2 is printed in the fourth slot.
	if advance_clock(sandbox, 4 * SLOT_SECONDS):
		expect_eq(_console_lines(editor), ["2"] as Array[String], "Console lines after %ClockBar.Advance(0.8)")


# --- The save moments (AC-18 to AC-21) -------------------------------------------------------------

## Changed by spec 015: "creating a file writes nothing; the next successful Apply writes it."
func AC18_creating_a_file_writes_nothing_and_the_next_Apply_writes_it() -> void:
	var folder := check_folder()
	var editor := _open_editor(folder)
	if editor == null or not _create(editor, "traffic lights"):
		return
	expect_eq(_entries_in(folder), [] as Array[String], "Files in the save folder right after creating traffic lights")
	_apply(editor)
	_expect_bytes(folder, "TrafficLights.ai", _new_class_source("TrafficLights").to_utf8_buffer(), "after the next Apply")


## Changed by spec 015: "opening another file writes nothing."
func AC19_opening_another_file_writes_nothing() -> void:
	var folder := check_folder()
	var editor := _open_editor(folder)
	var code := _code_input(editor)
	if code == null or not _create(editor, "traffic lights") or not _open_file(editor, "main.ai"):
		return
	code.text = "print(\"edited\")"
	if not _open_file(editor, "TrafficLights.ai"):
		return
	expect_eq(_entries_in(folder), [] as Array[String], "Files in the save folder after editing main.ai and opening TrafficLights.ai")


const AC20_BUS := "class Bus:\n    var seats = 40"


## Changed by spec 015: "Apply saves first": a successful Apply writes Bus.ai; the console shows the `Applied.` line.
func AC20_Apply_saves_and_the_console_shows_the_Applied_line() -> void:
	var folder := check_folder()
	var editor := _open_editor(folder)
	var code := _code_input(editor)
	if code == null or not _create(editor, "bus"):
		return
	code.text = AC20_BUS
	expect_eq(_apply(editor), [APPLIED_LINE] as Array[String], "Console after Apply with Bus.ai open (main.ai is the sample)")
	_expect_bytes(folder, "Bus.ai", AC20_BUS.to_utf8_buffer(), "after Apply")


## Changed by spec 015: "quitting and leaving the tree write nothing; the disk keeps the last applied text."
func AC21_a_close_request_writes_nothing_and_the_disk_keeps_the_applied_text() -> void:
	var folder := check_folder()
	var editor := _open_editor(folder)
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(\"q0\")"
	_apply(editor)
	code.text = "print(\"q1\")"
	editor.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	_expect_bytes(folder, "main.ai", "print(\"q0\")".to_utf8_buffer(), "after an unapplied edit and quit (NOTIFICATION_WM_CLOSE_REQUEST)")


func AC21_leaving_the_tree_writes_nothing_and_the_next_launch_shows_the_applied_text() -> void:
	var folder := check_folder()
	var first := _open_editor(folder)
	var code := _code_input(first)
	if code == null:
		return
	code.text = "print(\"q0\")"
	_apply(first)
	code.text = "print(\"q1\")"
	first.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	_close(first)

	var second := _open_editor(folder)
	code = _code_input(second)
	if code == null:
		return
	expect_eq(code.text, "print(\"q0\")", "%CodeInput.text of a new editor on the same folder (the applied text)")
	code.text = "print(\"q2\")"
	_close(second)
	_expect_bytes(folder, "main.ai", "print(\"q0\")".to_utf8_buffer(), "after an unapplied edit, removing the second editor from the tree and freeing it")


# --- Only changed files are written (AC-22) --------------------------------------------------------

const AC22_BUS_CRLF := "class Bus:\r\n    var x = 1\r\n"
const AC22_BUS_OUTSIDE := "class Bus:\n    var x = 2\n"


func AC22_a_file_edited_outside_while_the_game_runs_keeps_the_outside_edit() -> void:
	var folder := check_folder()
	_write(folder, "main.ai", "print(1)".to_utf8_buffer())
	_write(folder, "Bus.ai", AC22_BUS_CRLF.to_utf8_buffer())
	var editor := _open_editor(folder)
	var code := _code_input(editor)
	if code == null:
		return
	_write(folder, "Bus.ai", AC22_BUS_OUTSIDE.to_utf8_buffer())
	code.text = "print(3)"
	_apply(editor)
	editor.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	_close(editor)
	_expect_bytes(folder, "main.ai", "print(3)".to_utf8_buffer(), "after Apply and quit")
	_expect_bytes(folder, "Bus.ai", AC22_BUS_OUTSIDE.to_utf8_buffer(), "after Apply and quit (overwritten by the check while the game ran)")


func AC22_a_file_loaded_with_crlf_keeps_its_bytes_until_it_is_changed() -> void:
	var folder := check_folder()
	_write(folder, "main.ai", "print(1)".to_utf8_buffer())
	_write(folder, "Bus.ai", AC22_BUS_CRLF.to_utf8_buffer())
	var editor := _open_editor(folder)
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(3)"
	_apply(editor)
	editor.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	_close(editor)
	_expect_bytes(folder, "main.ai", "print(3)".to_utf8_buffer(), "after Apply and quit")
	_expect_bytes(folder, "Bus.ai", AC22_BUS_CRLF.to_utf8_buffer(), "after Apply and quit (loaded with \\r\\n, never changed)")


# --- Ignored files (AC-23, AC-24) ------------------------------------------------------------------

## The folder of AC-23: name -> bytes. `old/Bus.ai` is in a subfolder.
func _ac23_files() -> Dictionary:
	return {
		"main.ai": "print(1)".to_utf8_buffer(),
		"my notes.ai": "class X:\r\n    var y = 1\r\n".to_utf8_buffer(),
		"Population.ai": "class X:\n".to_utf8_buffer(),
		"notes.txt": "remember the milk\n".to_utf8_buffer(),
		"old/Bus.ai": _new_class_source("Bus").to_utf8_buffer(),
	}


func _ac23_folder() -> String:
	var folder := check_folder()
	var files := _ac23_files()
	for name: String in files:
		_write(folder, name, files[name])
	return folder


func AC23_at_launch_only_main_ai_is_listed_and_one_console_line_names_the_ignored_files() -> void:
	var editor := _open_editor(_ac23_folder())
	var list := _file_list(editor)
	if list == null:
		return
	expect_eq(_items(list), ["main.ai"] as Array[String], "Items of %FileList at launch")
	var lines := _console_lines(editor)
	expect_eq(lines.size(), 1, "Number of console lines at launch (the launch notice)")
	if lines.size() != 1:
		return
	var notice := lines[0]
	for name: String in ["my notes.ai", "Population.ai"]:
		expect(notice.contains(name), "The launch notice does not name %s: \"%s\"." % [name, notice])
	expect(not notice.contains("notes.txt"), "The launch notice names notes.txt, which is not a .ai file: \"%s\"." % notice)
	# `old` as a word: the subfolder is not read. (`folder`, which holds the letters o-l-d, may be in the wording.)
	expect(RegEx.create_from_string("\\bold\\b").search(notice) == null and not notice.contains("Bus.ai"),
			"The launch notice names the subfolder old or the file in it: \"%s\"." % notice)


func AC23_ignored_files_other_files_and_subfolders_are_left_alone() -> void:
	var folder := _ac23_folder()
	var editor := _open_editor(folder)
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(2)"
	_apply(editor)
	if not _create(editor, "bus"):
		return
	# Spec 015 A4: the new file is written at the next successful Apply.
	_apply(editor)
	editor.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	_close(editor)

	var files := _ac23_files()
	for name: String in files:
		if name != "main.ai":
			_expect_bytes(folder, name, files[name], "after changing main.ai, Apply, creating bus, Apply and quitting")
	expect_eq(_entries_in(folder), ["Bus.ai", "Population.ai", "main.ai", "my notes.ai", "notes.txt", "old/"] as Array[String],
			"Files and folders in the save folder afterwards (sorted; a folder ends with /)")
	expect_eq(_entries_in(folder.path_join("old")), ["Bus.ai"] as Array[String], "Files and folders in the subfolder old afterwards")


## S7 "every file that had bytes that were not UTF-8, with the word UTF-8", in the running editor; S6 "A file
## loaded with changes under S2.2 ... is not rewritten until the player changes it"; S4: once changed, it is
## written as UTF-8 (U+FFFD as EF BF BD). Added in VERIFY: AC-23 checks only the ignored-file half of the notice.
func AC23_S7_a_file_that_is_not_UTF_8_is_named_in_the_notice_and_kept_until_it_is_changed() -> void:
	var folder := check_folder()
	_write(folder, "main.ai", "print(1)".to_utf8_buffer())
	var bus := "class Bus:\n    var x = ".to_utf8_buffer()
	bus.append_array(PackedByteArray([0xFF, 0x0A]))
	_write(folder, "Bus.ai", bus)
	var editor := _open_editor(folder)
	var list := _file_list(editor)
	var code := _code_input(editor)
	if list == null or code == null:
		return
	expect_eq(_items(list), ["main.ai", "Bus.ai"] as Array[String], "Items of %FileList at launch (Bus.ai is loaded, not ignored)")
	var lines := _console_lines(editor)
	expect(lines.size() == 1 and lines[0].contains("Bus.ai") and lines[0].contains("UTF-8"),
			"Console at launch: expected one line naming Bus.ai and UTF-8, got %s." % _show_lines(lines))

	_apply(editor)
	if not _create(editor, "car"):
		return
	_apply(editor)
	_expect_bytes(folder, "Bus.ai", bus, "after Apply, creating car and Apply again, Bus.ai never changed in the game")

	if not _open_file(editor, "Bus.ai"):
		return
	expect_eq(code.text, "class Bus:\n    var x = �\n", "%CodeInput.text of Bus.ai")
	code.text = code.text + "# edited\n"
	_apply(editor)
	_expect_bytes(folder, "Bus.ai", "class Bus:\n    var x = �\n# edited\n".to_utf8_buffer(), "after changing Bus.ai and pressing Apply")


func AC24_an_ignored_name_is_taken_for_New_File() -> void:
	var folder := check_folder()
	_write(folder, "Bus.AI", "class Bus:\n".to_utf8_buffer())
	var editor := _open_editor(folder)
	var dialog := _dialog(editor)
	var preview := _preview(editor)
	if dialog == null or preview == null or _name_field(editor) == null or not _choose_new_file(editor):
		return
	_type(editor, "bus")
	expect(preview.text.contains("Bus.AI"),
			"After typing \"bus\" with Bus.AI in the folder, %%NewFilePreview.text: expected a problem containing \"Bus.AI\", got \"%s\"." % preview.text)
	expect(dialog.get_ok_button().disabled, "After typing \"bus\" with Bus.AI in the folder, Create is enabled.")


# --- Saving fails (AC-25) --------------------------------------------------------------------------

## A save folder inside a regular file, so nothing can be written: [save folder, the blocking file].
func _blocked_folder() -> Array[String]:
	var blocker := check_folder().path_join("blocker.txt")
	var file := FileAccess.open(blocker, FileAccess.WRITE)
	if file == null:
		problem("Setup: could not write %s (%s)." % [blocker, error_string(FileAccess.get_open_error())])
	else:
		file.store_buffer(PackedByteArray(BLOCKER_BYTES))
		file.close()
	return [blocker.path_join("project"), blocker] as Array[String]


## What blocker.txt holds (the word blocker).
const BLOCKER_BYTES := [98, 108, 111, 99, 107, 101, 114]


## Changed by spec 015: "press Run" becomes "press Apply", and the console shows the `Applied.` line before the failure
## line; creating traffic lights adds no line (no save happens).
func AC25_when_nothing_can_be_written_the_game_keeps_working_and_each_Apply_names_the_failures() -> void:
	var paths := _blocked_folder()
	var editor := _open_editor(paths[0])
	var code := _code_input(editor)
	if code == null:
		return
	_expect_launched_like_spec008_AC7(editor, "At launch with an unwritable save folder")
	expect_eq(_console_lines(editor), [] as Array[String], "Console lines at launch with an unwritable save folder")

	code.text = "print(1)"
	for press: String in ["first", "second"]:
		var lines := _apply(editor)
		var what := "After the %s Apply" % press
		if lines.size() != 2:
			problem("%s, the console: expected 2 lines (the Applied line, then a line naming main.ai), got %s." % [what, _show_lines(lines)])
			return
		expect_eq(lines[0], APPLIED_LINE, "%s, first console line" % what)
		expect(lines[1].contains("main.ai"), "%s, second console line: expected it to name main.ai, got \"%s\"." % [what, lines[1]])
	var after_apply := _console_lines(editor)

	if not _create(editor, "traffic lights"):
		return
	_expect_open(editor, "TrafficLights.ai", _new_class_source("TrafficLights"), "After creating traffic lights")
	expect_eq(_console_lines(editor), after_apply, "Console lines after creating traffic lights (no save happens, so no line is added)")

	editor.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	expect_eq(_console_lines(editor), after_apply, "Console lines after quit (NOTIFICATION_WM_CLOSE_REQUEST): closing shows nothing")
	_close(editor)
	expect(FileAccess.file_exists(paths[1]) and not DirAccess.dir_exists_absolute(paths[1]), "blocker.txt is no longer a file after quitting.")
	expect_eq(FileAccess.get_file_as_bytes(paths[1]), PackedByteArray(BLOCKER_BYTES), "Bytes of blocker.txt after quitting")


## S5 as spec 015 A4 keeps it: one line per file that could not be saved at this Apply, after the `Applied.` line.
## After creating a file, Apply tries main.ai and TrafficLights.ai, and both fail.
func AC25_S5_Apply_names_every_file_that_failed_at_this_Apply() -> void:
	var editor := _open_editor(_blocked_folder()[0])
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(1)"
	if not _create(editor, "traffic lights"):
		return
	var lines := _apply(editor)
	if lines.size() != 3:
		problem("After creating traffic lights and pressing Apply, the console: expected 3 lines (the Applied line, then one line each for main.ai and TrafficLights.ai), got %s." % _show_lines(lines))
		return
	expect_eq(lines[0], APPLIED_LINE, "First console line after Apply")
	var named := []
	for line in lines.slice(1):
		named.append("TrafficLights.ai" if line.contains("TrafficLights.ai") else "main.ai" if line.contains("main.ai") else line)
	named.sort()
	expect_eq(named, ["TrafficLights.ai", "main.ai"], "The files named by the last two console lines after Apply (sorted)")


## Spec 015 A4: "Since no other moment saves, S5's 'at the other save moments' rule no longer applies": opening another
## file after a failed Apply adds no line.
func AC25_A4_opening_another_file_adds_no_failure_line() -> void:
	var editor := _open_editor(_blocked_folder()[0])
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(1)"
	if not _create(editor, "traffic lights"):
		return
	_apply(editor)
	var before := _console_lines(editor)
	if not _open_file(editor, "main.ai"):
		return
	code.text = "print(2)"
	if not _open_file(editor, "TrafficLights.ai"):
		return
	expect_eq(_console_lines(editor), before, "Console lines after opening main.ai, editing it and opening TrafficLights.ai")


## S5 "The next save tries again" and S6 "A failed write leaves the remembered text as it was", with spec 015 A4: the
## next save is the next successful Apply. The check removes the blocking file while the game runs, so that Apply can
## create the folder. Quitting in between writes nothing.
func AC25_S6_a_file_that_failed_to_save_is_written_at_the_next_Apply_that_can() -> void:
	var paths := _blocked_folder()
	var editor := _open_editor(paths[0])
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(5)"
	_apply(editor)
	DirAccess.remove_absolute(paths[1])
	if FileAccess.file_exists(paths[1]):
		problem("Setup: could not remove %s." % paths[1])
		return
	editor.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	expect(not FileAccess.file_exists(paths[0].path_join("main.ai")), "main.ai was written on quit; only a successful Apply saves (spec 015 A4).")
	expect_eq(_apply(editor), [APPLIED_LINE] as Array[String], "Console after the next Apply, with the blocking file removed")
	_expect_bytes(paths[0], "main.ai", "print(5)".to_utf8_buffer(), "after a failed save, the blocking file removed, then Apply")


# --- Changed after VERIFIED: New File checks the folder at Create (AC-34, C3) ----------------------

func AC34_New_File_refuses_at_Create_a_name_that_appeared_in_the_folder_since_launch() -> void:
	_expect_create_refused_by_a_file_that_appeared(false)


func AC34_New_File_refuses_at_Enter_a_name_that_appeared_in_the_folder_since_launch() -> void:
	_expect_create_refused_by_a_file_that_appeared(true)


func _expect_create_refused_by_a_file_that_appeared(enter: bool) -> void:
	var folder := check_folder()
	var editor := _open_editor(folder)
	var dialog := _dialog(editor)
	var preview := _preview(editor)
	var field := _name_field(editor)
	var list := _file_list(editor)
	if dialog == null or preview == null or field == null or list == null:
		return
	_write(folder, "Car.ai", "x".to_utf8_buffer())
	if not _choose_new_file(editor):
		return
	_type(editor, "car")
	expect_eq(preview.text, "Car.ai", "After typing \"car\" (the folder is not read again while typing), %NewFilePreview.text")
	expect(not dialog.get_ok_button().disabled, "After typing \"car\", Create is disabled; the folder must not be read again while typing.")

	var how := "Enter (text_submitted)" if enter else "Create (confirmed)"
	if enter:
		field.text_submitted.emit(field.text)
	else:
		dialog.confirmed.emit()
	expect(dialog.visible, "After %s with Car.ai written into the folder since launch, the dialog closed; it must stay open." % how)
	expect(preview.text.contains("Car.ai") and preview.text != "Car.ai",
			"After %s, %%NewFilePreview.text: expected a problem containing \"Car.ai\", got \"%s\"." % [how, preview.text])
	expect(dialog.get_ok_button().disabled, "After %s with Car.ai in the folder, Create is enabled." % how)
	expect_eq(_items(list), ["main.ai"] as Array[String], "Items of %%FileList after %s" % how)
	_expect_open(editor, "main.ai", SAMPLE_PROGRAM, "After %s" % how)
	_expect_bytes(folder, "Car.ai", "x".to_utf8_buffer(), "after %s" % how)
	expect_eq(_entries_in(folder), ["Car.ai"] as Array[String], "Files and folders in the save folder after %s (nothing created or saved)" % how)


# --- Changed after VERIFIED: several first failures, plain reasons (AC-35, C4) ----------------------
## Each save-failure line seen here is also printed as `##FAILURE_LINE|<check>|<line>`. SavingCodeTests checks
## those lines against every name of Godot's Error enum, which GDScript cannot list.

## Spec 015 A4: saving happens only at Apply, so "several first failures at one moment" is now one Apply after
## main.ai was set and bus created (creating saves nothing and adds no line).
func AC35_several_first_failures_at_one_moment_each_get_a_line() -> void:
	var check := "AC35_several_first_failures_at_one_moment_each_get_a_line"
	var editor := _open_editor(_blocked_folder()[0])
	var code := _code_input(editor)
	if code == null:
		return
	var before := _console_lines(editor)
	code.text = "print(1)"
	if not _create(editor, "bus"):
		return
	expect_eq(_console_lines(editor), before, "Console lines after setting main.ai and creating bus (no save happens before Apply)")

	var lines := _apply(editor)
	var gained := lines.slice(1)
	_print_failure_lines(check, gained)
	if lines.size() != 3 or lines[0] != APPLIED_LINE:
		problem("After Apply with an unwritable folder, the console: expected the Applied line and one line each for main.ai and Bus.ai, got %s." % _show_lines(lines))
	else:
		var named := []
		for line in gained:
			named.append("Bus.ai" if line.contains("Bus.ai") and not line.contains("main.ai")
					else "main.ai" if line.contains("main.ai") and not line.contains("Bus.ai") else line)
		named.sort()
		expect_eq(named, ["Bus.ai", "main.ai"], "The files named by the two failure lines (sorted; a line naming both or neither is shown whole)")


func AC35_when_SaveFolder_is_a_regular_file_each_failure_gets_a_line() -> void:
	var check := "AC35_when_SaveFolder_is_a_regular_file_each_failure_gets_a_line"
	var folder := check_folder()
	_write(folder, "project", PackedByteArray(BLOCKER_BYTES))
	var editor := _open_editor(folder.path_join("project"))
	var code := _code_input(editor)
	if code == null:
		return
	expect_eq(_console_lines(editor), [] as Array[String], "Console lines at launch when SaveFolder is a regular file")
	code.text = "print(1)"
	var lines := _apply(editor)
	_print_failure_lines(check, lines.slice(1))
	expect(lines.size() == 2 and lines[0] == APPLIED_LINE and lines[1].contains("main.ai"),
			"After Apply, the console: expected the Applied line, then a line naming main.ai, got %s." % _show_lines(lines))
	if not _create(editor, "bus"):
		return
	expect_eq(_console_lines(editor), lines, "Console lines after creating bus (no save happens before Apply)")
	var after := _apply(editor)
	_print_failure_lines(check, after.slice(1))
	expect(after.size() == 3 and after[0] == APPLIED_LINE and after.slice(1).any(func(line: String) -> bool: return line.contains("Bus.ai") and not line.contains("main.ai")),
			"After creating bus and pressing Apply, the console: expected the Applied line, then one line each for main.ai and Bus.ai, got %s." % _show_lines(after))
	editor.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	_close(editor)
	_expect_bytes(folder, "project", PackedByteArray(BLOCKER_BYTES), "(the regular file used as SaveFolder) after quitting")


func _print_failure_lines(check: String, lines: Array[String]) -> void:
	for line in lines:
		print("##FAILURE_LINE|%s|%s" % [check, line])


# --- Helpers ---------------------------------------------------------------------------------------

## A new code editor whose SaveFolder is `folder`, added to the scene tree: a launch. Null, with the problem
## reported, if it cannot be made.
func _open_editor(folder: String) -> Control:
	if not ResourceLoader.exists(EDITOR_SCENE):
		problem("%s does not exist." % EDITOR_SCENE)
		return null
	var editor := (load(EDITOR_SCENE) as PackedScene).instantiate() as Control
	if editor == null:
		problem("The root of %s is not a Control." % EDITOR_SCENE)
		return null
	use_own_save_folder(editor, folder)
	if not "SaveFolder" in editor:
		problem("The code editor has no property SaveFolder, so it cannot be pointed at the check's folder.")
	root.add_child(editor)
	return editor


## Quit by leaving the tree: removes the editor from the tree and frees it.
func _close(editor: Node) -> void:
	if editor == null or not is_instance_valid(editor):
		return
	if editor.get_parent() != null:
		editor.get_parent().remove_child(editor)
	editor.free()


## Writes `bytes` to `name` in `folder` (a name may hold a subfolder), as a file the player left there.
func _write(folder: String, name: String, bytes: PackedByteArray) -> void:
	var path := folder.path_join(name)
	DirAccess.make_dir_recursive_absolute(path.get_base_dir())
	var file := FileAccess.open(path, FileAccess.WRITE)
	if file == null:
		problem("Setup: could not write %s (%s)." % [path, error_string(FileAccess.get_open_error())])
		return
	file.store_buffer(bytes)
	file.close()


## The file `name` in `folder` holds exactly `expected`.
func _expect_bytes(folder: String, name: String, expected: PackedByteArray, when: String) -> void:
	var path := folder.path_join(name)
	if not FileAccess.file_exists(path):
		problem("%s on disk, %s: there is no such file. The folder holds %s." % [name, when, _entries_in(folder)])
		return
	var actual := FileAccess.get_file_as_bytes(path)
	if actual != expected:
		problem("%s on disk, %s: expected the bytes of \"%s\", got the bytes of \"%s\" (%s)."
				% [name, when, _as_text(expected), _as_text(actual), actual.hex_encode()])


## The text of UTF-8 bytes, with \r and \n shown, for the messages.
func _as_text(bytes: PackedByteArray) -> String:
	return bytes.get_string_from_utf8().replace("\r", "\\r").replace("\n", "\\n")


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


## Spec 008 AC-7: only main.ai, selected, in the one tab, holding the sample program.
func _expect_launched_like_spec008_AC7(editor: Node, when: String) -> void:
	var list := _file_list(editor)
	if list != null:
		expect_eq(_items(list), ["main.ai"] as Array[String], "%s, items of %%FileList" % when)
	_expect_open(editor, "main.ai", SAMPLE_PROGRAM, when)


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


## The console's lines (none when the console is empty).
func _console_lines(editor: Node) -> Array[String]:
	var lines: Array[String] = []
	var console := _typed(editor, "Console", "RichTextLabel") as RichTextLabel
	if console == null:
		return lines
	var text := console.get_parsed_text()
	if text != "":
		lines.assign(text.split("\n"))
	return lines


## Presses Apply and returns the console's lines.
func _apply(editor: Node) -> Array[String]:
	if not press_apply(editor):
		return [] as Array[String]
	return _console_lines(editor)


func _show_lines(lines: Array[String]) -> String:
	return "%d: %s" % [lines.size(), lines]


## F8 of spec 008: the starting text of a new class file (ProjectFiles.NewClassSource).
func _new_class_source(class_name_: String) -> String:
	return ("# {n}.ai holds one class. Use it from main.ai with: import {n}\nclass {n}:\n    var count = 0\n\n"
			+ "    function add(amount):\n        this.count = this.count + amount\n        return this.count\n").format({"n": class_name_})
