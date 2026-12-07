extends "res://tests/godot/checks.gd"
## Spec 021 - Code assistance for enums, the Godot side: AC-9 and AC-10 [Scriptable].
##
## Conventions of spec 009's editor checks (spec009_code_suggestions.gd): the harness cannot wait or type, so
## "list requested" is setting %CodeInput's text and caret (`|` in a marked text) and calling
## `request_code_completion(true)`; "the entries" are the `display_text` of `get_code_completion_options()`;
## "highlight" is `set_code_completion_selected_index`, "write it" is `confirm_code_completion()`; "refresh" is
## calling `Refresh()` on %CompletionDescription.
## The description text is spec 020 N7's, written out here (GDScript cannot call BuiltinEnums.Describe); the xUnit
## criterion spec 020 AC-12 checks that BuiltinEnums.Describe returns the same text.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec021_enum_code_assistance.gd

const EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"

## Spec 020 N7: BuiltinEnums.Describe("TaxType", "HOUSING").
const TAX_TYPE_HOUSING := "The tax on houses, paid from the salaries of the people who have a job."

## Restated by spec 039 (E1, AC-23): TaxType.OFFICE is the fourth member.
const TAX_OPTIONS := ["TaxType.HOUSING", "TaxType.COMMERCIAL", "TaxType.INDUSTRY", "TaxType.OFFICE"]
const TAX_MEMBERS := ["HOUSING", "COMMERCIAL", "INDUSTRY", "OFFICE"]


# --- Entries (AC-9) ---------------------------------------------------------------------------------

func AC9_the_entries_at_set_tax_rate_are_the_four_TaxType_values_without_brackets() -> void:
	var code := _open_list(_open_editor(), "import Economy\nEconomy.set_tax_rate(|")
	if code != null:
		_expect_entries(code, TAX_OPTIONS, "Entries for `import Economy / Economy.set_tax_rate(`")


func AC9_writing_TaxType_COMMERCIAL_gives_the_full_value_and_the_caret_at_the_end() -> void:
	var code := _write(_open_editor(), "import Economy\nEconomy.set_tax_rate(|", "TaxType.COMMERCIAL")
	if code != null:
		_expect_line_and_caret(code, 1, "Economy.set_tax_rate(TaxType.COMMERCIAL", 39, "After writing TaxType.COMMERCIAL")


## A7: "Writing TaxType.HOUSING after typing Ta gives TaxType.HOUSING", with no brackets.
func AC9_A7_writing_TaxType_HOUSING_after_Ta_replaces_the_word() -> void:
	var code := _write(_open_editor(), "import Economy\nEconomy.set_tax_rate(Ta|", "TaxType.HOUSING")
	if code != null:
		_expect_line_and_caret(code, 1, "Economy.set_tax_rate(TaxType.HOUSING", 36, "After writing TaxType.HOUSING for `Economy.set_tax_rate(Ta`")


func AC9_after_TaxType_dot_the_entries_are_its_four_members() -> void:
	var code := _open_list(_open_editor(), "import Economy\nprint(TaxType.|")
	if code != null:
		_expect_entries(code, TAX_MEMBERS, "Entries for `import Economy / print(TaxType.`")


## A7: writing a member after `TaxType.` gives the short name, no brackets.
func AC9_A7_writing_a_member_after_TaxType_dot_adds_no_brackets() -> void:
	var code := _write(_open_editor(), "print(TaxType.IN|", "INDUSTRY")
	if code != null:
		_expect_line_and_caret(code, 0, "print(TaxType.INDUSTRY", 22, "After writing INDUSTRY for `print(TaxType.IN`")


# --- Icons and description (AC-10) ------------------------------------------------------------------

func AC10_every_option_has_the_icon_of_demand() -> void:
	var editor := _open_editor()
	var demand := _icon_of(_open_list(editor, "import Housing\nHousing.|"), "demand")
	if demand == null:
		return
	var code := _open_list(editor, "import Economy\nEconomy.set_tax_rate(|")
	if code == null:
		return
	if code.get_code_completion_options().is_empty():
		problem("Setup: the list for `Economy.set_tax_rate(` has no entries.")
		return
	for option: Dictionary in code.get_code_completion_options():
		var icon = option.get("icon")
		if not (icon is Texture2D):
			problem("%s has no icon." % option["display_text"])
		elif not _same_icon(icon, demand):
			problem("%s does not have the icon of demand." % option["display_text"])


func AC10_TaxType_has_the_icon_of_Economy() -> void:
	var code := _open_list(_open_editor(), "import Economy\nvar t = |")
	if code == null:
		return
	var tax_type := _icon_of(code, "TaxType")
	var economy := _icon_of(code, "Economy")
	if tax_type != null and economy != null:
		expect(_same_icon(tax_type, economy), "TaxType and Economy have different icons in the list for `var t = `.")


## A7 / E1a: ServiceType groups with the modules too, and the four groups still have four icons: a member is not a module.
func AC10_A7_ServiceType_has_the_icon_of_Economy_and_a_member_does_not() -> void:
	var editor := _open_editor()
	var code := _open_list(editor, "import Economy\nvar t = |")
	if code == null:
		return
	var service_type := _icon_of(code, "ServiceType")
	var economy := _icon_of(code, "Economy")
	if service_type == null or economy == null:
		return
	expect(_same_icon(service_type, economy), "ServiceType and Economy have different icons in the list for `var t = `.")
	var housing := _icon_of(_open_list(editor, "print(TaxType.|"), "HOUSING")
	if housing != null:
		expect(not _same_icon(housing, economy), "HOUSING (an EnumMember) has the icon of Economy (a Module).")


func AC10_the_box_shows_the_description_of_TaxType_HOUSING() -> void:
	var editor := _open_editor()
	var box := _description_box(editor)
	var text := _description_text(editor)
	var code := _open_list(editor, "import Economy\nEconomy.set_tax_rate(|")
	if box == null or text == null or code == null:
		return
	if not _highlight(code, "TaxType.HOUSING") or not _refresh(box):
		return
	expect(box.is_visible_in_tree(), "With TaxType.HOUSING highlighted, %CompletionDescription is hidden after Refresh().")
	expect_eq(text.text, TAX_TYPE_HOUSING, "%CompletionDescriptionText.text with TaxType.HOUSING highlighted")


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
