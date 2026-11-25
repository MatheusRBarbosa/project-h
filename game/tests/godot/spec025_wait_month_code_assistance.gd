extends "res://tests/godot/checks.gd"
## Spec 025 - Code assistance for wait_month(), the Godot side: AC-4 [Scriptable].
##
## Conventions of spec 009's editor checks (spec009_code_suggestions.gd): "list requested" is setting %CodeInput's text
## and caret (`|` in a marked text) and calling `request_code_completion(true)`; "the entries" are the `display_text` of
## `get_code_completion_options()`; "highlight" is `set_code_completion_selected_index`, "write it" is
## `confirm_code_completion()`; "refresh" is calling `Refresh()` on %CompletionDescription.
## The description is K2's, written out here (GDScript cannot call CodeAssist); the xUnit criterion AC-2 checks that
## CodeAssist gives the same text.
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec025_wait_month_code_assistance.gd

const EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"

## Spec 025 K2.
const WAIT_MONTH := "Pauses your code until next month, then goes on from here. Put it inside a loop to repeat once a month."


# --- AC-4: in the editor -----------------------------------------------------------------------------

func AC4_an_empty_main_ai_lists_wait_month() -> void:
	var code := _open_list(_open_editor(), "|")
	if code != null:
		expect("wait_month()" in _entries(code), "The entries of an empty main.ai have no wait_month(): they are %s." % [_entries(code)])


func AC4_the_box_shows_the_description_of_wait_month() -> void:
	var editor := _open_editor()
	var box := _description_box(editor)
	var text := _description_text(editor)
	var code := _open_list(editor, "|")
	if box == null or text == null or code == null:
		return
	if not _highlight(code, "wait_month()") or not _refresh(box):
		return
	expect(box.is_visible_in_tree(), "With wait_month() highlighted, %CompletionDescription is hidden after Refresh().")
	expect_eq(text.text, WAIT_MONTH, "%CompletionDescriptionText.text with wait_month() highlighted")


## K1: "It takes the ƒ icon (E1a)", the icon of print().
func AC4_K1_wait_month_has_the_icon_of_print() -> void:
	var code := _open_list(_open_editor(), "|")
	if code == null:
		return
	var wait_month := _icon_of(code, "wait_month()")
	var print_icon := _icon_of(code, "print()")
	if wait_month != null and print_icon != null:
		expect(_same_icon(wait_month, print_icon), "wait_month() and print() have different icons.")


func AC4_writing_wait_month_gives_wait_month_and_the_caret_at_the_end() -> void:
	var code := _write(_open_editor(), "|", "wait_month()")
	if code != null:
		_expect_line_and_caret(code, 0, "wait_month()", 12, "After writing wait_month() in an empty main.ai")


# --- Helpers (as in spec009_code_suggestions.gd) ----------------------------------------------------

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


func _typed(editor: Node, node_name: String, type: String) -> Node:
	if editor == null:
		return null
	var node := editor.get_node_or_null("%" + node_name)
	if node == null:
		problem("The code editor has no node with the scene-unique name %s." % node_name)
		return null
	if not node.is_class(type):
		problem("%%%s is a %s; the contract says %s." % [node_name, node.get_class(), type])
		return null
	return node


func _code_input(editor: Node) -> CodeEdit:
	return _typed(editor, "CodeInput", "CodeEdit") as CodeEdit


func _description_box(editor: Node) -> Control:
	return _typed(editor, "CompletionDescription", "Control") as Control


func _description_text(editor: Node) -> Label:
	return _typed(editor, "CompletionDescriptionText", "Label") as Label


## Puts `marked` in %CodeInput, `|` being the caret, and opens the list as Ctrl+Space does. Returns %CodeInput.
func _open_list(editor: Node, marked: String) -> CodeEdit:
	var code := _code_input(editor)
	if code == null:
		return null
	var at := marked.find("|")
	var before := marked.substr(0, at)
	code.text = before + marked.substr(at + 1)
	code.set_caret_line(before.count("\n"))
	code.set_caret_column(at - (before.rfind("\n") + 1))
	code.request_code_completion(true)
	return code


func _entries(code: CodeEdit) -> Array[String]:
	var shown: Array[String] = []
	for option: Dictionary in code.get_code_completion_options():
		shown.append(option["display_text"])
	return shown


func _expect_entries(code: CodeEdit, expected: Array, what: String) -> void:
	var got := _entries(code)
	got.sort()
	var wanted: Array[String] = []
	wanted.assign(expected)
	wanted.sort()
	expect_eq(got, wanted, "%s (sorted)" % what)


func _highlight(code: CodeEdit, entry: String) -> bool:
	var index := _entries(code).find(entry)
	if index < 0:
		problem("The list has no entry %s to highlight: its entries are %s." % [entry, _entries(code)])
		return false
	code.set_code_completion_selected_index(index)
	if code.get_code_completion_selected_index() != index:
		problem("Setup: set_code_completion_selected_index(%d) did not highlight %s (the list is not open)." % [index, entry])
		return false
	return true


func _write(editor: Node, marked: String, entry: String) -> CodeEdit:
	var code := _open_list(editor, marked)
	if code == null or not _highlight(code, entry):
		return null
	code.confirm_code_completion()
	return code


func _expect_line_and_caret(code: CodeEdit, line: int, expected: String, column: int, what: String) -> void:
	expect_eq(code.get_line(line), expected, "%s, line %d" % [what, line + 1])
	var at := "line %d, after %d characters" % [code.get_caret_line() + 1, code.get_caret_column()]
	var wanted := "line %d, after %d characters" % [line + 1, column]
	expect_eq(at, wanted, "%s, the caret" % what)


func _refresh(box: Control) -> bool:
	if not box.has_method("Refresh"):
		problem("%%CompletionDescription has no method Refresh() (its script is %s)." % [box.get_script()])
		return false
	box.call("Refresh")
	return true


## The icon of the entry shown as `entry`. Null, with the problem reported, when there is no such entry or it has no icon.
func _icon_of(code: CodeEdit, entry: String) -> Texture2D:
	if code == null:
		return null
	for option: Dictionary in code.get_code_completion_options():
		if option["display_text"] == entry:
			var icon = option.get("icon")
			if not (icon is Texture2D):
				problem("The entry %s has no icon." % entry)
				return null
			return icon
	problem("Setup: the list has no entry %s (entries: %s)." % [entry, _entries(code)])
	return null


func _same_icon(a: Texture2D, b: Texture2D) -> bool:
	if a == b:
		return true
	if a == null or b == null:
		return false
	if a.resource_path != "" and a.resource_path == b.resource_path:
		return true
	var ia := a.get_image()
	var ib := b.get_image()
	return ia != null and ib != null and ia.get_size() == ib.get_size() and ia.get_data() == ib.get_data()
