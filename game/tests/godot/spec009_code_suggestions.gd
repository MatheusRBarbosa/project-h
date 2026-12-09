extends "res://tests/godot/checks.gd"
## Spec 009 - Code suggestions and descriptions of the city modules, the Godot side.
##
## [Scriptable]: AC-24 to AC-28. [Look, values Scriptable]: the values of AC-32 and AC-33; such a check passing
## means the value is right, not that the screen looks right.
## Checks named AC<n>_E<k>_... check a sentence of rule E<k> that the criterion does not spell out.
##
## As the spec says, the harness cannot wait or type, so:
## - "open the list" is setting %CodeInput's text and caret and calling `request_code_completion(true)`,
##   as Ctrl+Space does. In a marked text, `|` is the caret: it is removed and the caret put there;
## - "the entries" are the `display_text` of `get_code_completion_options()`;
## - "highlight an entry" is `set_code_completion_selected_index`, "write it" is `confirm_code_completion()`;
## - "refresh the box" is calling `Refresh()` on %CompletionDescription.
## The description texts are table D's, written out here (GDScript cannot call CityModules.Describe); the xUnit
## criterion AC-22 checks that CityModules.Describe returns the same texts.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec009_code_suggestions.gd

const EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"

# Spec 003's named colours.
const TEXT := "#1D1D1F"
const KEYWORD := "#9B2393"
const SURFACE := "#FFFFFF"
const HAIRLINE := "#D2D2D7"
const SELECTION := "#B3D7FF"
const SCROLLBAR_THUMB := "#000000"

# Look values of spec 009.
const LIST_RADIUS := 6
const SCROLLBAR_THUMB_OPACITY := 0.25
const SCROLLBAR_THUMB_HOVER_OPACITY := 0.5
const ENTRIES_SHOWN := 7
const BOX_RADIUS := 6
const BOX_MARGIN := 8
const DESCRIPTION_SIZE := 13
const REGULAR := 400

# Table D (spec 009), the texts these checks show.
## Spec 023 R8.
const HOUSING_DEMAND := "How much the city needs new houses, 0 to 100. High when newcomers find no home; it eases as houses are built."
## Spec 017 table D2.
const HOUSING_EXPAND := "Builds one more house for its build_cost. Gives back false when the budget is too small."
const HOUSING_BUILDING_COUNT := "How many houses the city has."
## Spec 020 N7 "Changed".
const ECONOMY_SET_TAX_RATE := "Sets a tax rate, 0 to 100, for one TaxType. Example: Economy.set_tax_rate(TaxType.HOUSING, 8)"
## Look values: descriptions wrap at this text width (spec 009); the box adds BOX_MARGIN on each side.
const DESCRIPTION_WRAP := 280

## The entries of AC-25 for an empty main.ai, and for `Housing.`.
## Spec 025 K1: wait_month() is offered wherever print() is.
## Restated by spec 070 (Editor): run_once is offered at the start of a top-level line of main.ai, where function is.
const LINE_START_ENTRIES := ["var", "if", "while", "for", "function", "run_once", "import", "print()", "wait_month()"]
## Spec 017 AC-9: build_cost after building_count. Spec 019 AC-10: availability after building_count, before build_cost.
const HOUSING_ENTRIES := ["demand", "capacity", "building_count", "availability", "build_cost", "expand()", "contract()"]
const LINE_START_KEYWORDS := ["var", "if", "while", "for", "function", "run_once", "import"] # restated by spec 070: and run_once


# --- Switched on (AC-24) ---------------------------------------------------------------------------

func AC24_code_completion_is_on() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect(code.code_completion_enabled, "%CodeInput.code_completion_enabled is false.")


func AC24_ctrl_space_asks_for_the_list() -> void:
	var found := false
	for event: InputEvent in InputMap.action_get_events("ui_text_completion_query"):
		var key := event as InputEventKey
		if key == null:
			continue
		var space := key.keycode == KEY_SPACE or key.physical_keycode == KEY_SPACE
		var control := key.ctrl_pressed or key.command_or_control_autoremap
		if space and control and not key.alt_pressed and not key.shift_pressed and not key.meta_pressed:
			found = true
	var shown: Array[String] = []
	for event: InputEvent in InputMap.action_get_events("ui_text_completion_query"):
		shown.append(event.as_text())
	expect(found, "The input action ui_text_completion_query does not include Ctrl+Space: it holds %s." % [shown])


# --- Entries come from Scripting (AC-25) -----------------------------------------------------------

func AC25_after_Housing_dot_the_entries_are_its_seven_members() -> void:
	var code := _open_list(_open_editor(), "import Housing\nHousing.|")
	if code != null:
		_expect_entries(code, HOUSING_ENTRIES, "Entries for `import Housing / Housing.`")


func AC25_Housing_dot_ex_narrows_to_expand() -> void:
	var code := _open_list(_open_editor(), "import Housing\nHousing.ex|")
	if code != null:
		expect_eq(_entries(code), ["expand()"] as Array[String], "Entries for `import Housing / Housing.ex`")


func AC25_an_empty_main_ai_gives_the_line_start_entries() -> void:
	var code := _open_list(_open_editor(), "|")
	if code != null:
		_expect_entries(code, LINE_START_ENTRIES, "Entries for an empty main.ai")


## Opened first where there are entries, so "no entries" means the list was worked out again, not that it never opened.
func AC25_inside_a_string_there_are_no_entries() -> void:
	var editor := _open_editor()
	var code := _open_list(editor, "import Housing\nHousing.|")
	if code == null:
		return
	if _entries(code).is_empty():
		problem("Setup: `import Housing / Housing.` gives no entries, so this check cannot judge the string case.")
		return
	_open_list(editor, "print(\"Hou|")
	expect_eq(_entries(code), [] as Array[String], "Entries for `print(\"Hou` (inside a string)")


## E1: "worked out from every file of the project, with the open file's current text". A class file made with
## New File is read from main.ai.
func AC25_E1_the_entries_use_every_file_of_the_project() -> void:
	var editor := _open_editor()
	if not _create(editor, "traffic") or not _open_file(editor, "main.ai"):
		return
	var code := _open_list(editor, "import Traffic\nTraffic.|")
	if code != null:
		_expect_entries(code, ["count", "add()"], "Entries for `import Traffic / Traffic.` in main.ai, after creating Traffic.ai with New File")


## E1: the suggestions are worked out in the open file: `this.` in a method of the open class file.
func AC25_E1_the_entries_are_worked_out_in_the_open_file() -> void:
	var editor := _open_editor()
	if not _create(editor, "traffic"):
		return
	var code := _open_list(editor, "class Traffic:\n    var count = 0\n    function add(amount):\n        this.|")
	if code != null:
		_expect_entries(code, ["count", "add()"], "Entries for `this.` in a method of the open file Traffic.ai")


# --- Writing an entry (AC-26) ----------------------------------------------------------------------

func AC26_writing_expand_adds_brackets_and_puts_the_caret_after_them() -> void:
	var code := _write(_open_editor(), "import Housing\nHousing.ex|", "expand()")
	if code != null:
		_expect_line_and_caret(code, 1, "Housing.expand()", 16, "After writing expand() for `Housing.ex`")


func AC26_writing_set_tax_rate_puts_the_caret_between_the_brackets() -> void:
	var code := _write(_open_editor(), "import Economy\nEconomy.set_t|", "set_tax_rate()")
	if code != null:
		_expect_line_and_caret(code, 1, "Economy.set_tax_rate()", 21, "After writing set_tax_rate() for `Economy.set_t`")


func AC26_writing_demand_adds_no_brackets() -> void:
	var code := _write(_open_editor(), "import Housing\nHousing.dem|", "demand")
	if code != null:
		_expect_line_and_caret(code, 1, "Housing.demand", 14, "After writing demand for `Housing.dem`")


func AC26_writing_Housing_on_an_import_line() -> void:
	var code := _write(_open_editor(), "import Hou|", "Housing")
	if code != null:
		expect_eq(code.get_line(0), "import Housing", "Line 1 after writing Housing for `import Hou`")


func AC26_writing_before_a_bracket_adds_no_second_pair() -> void:
	var code := _write(_open_editor(), "import Housing\nHousing.ex|()", "expand()")
	if code != null:
		_expect_line_and_caret(code, 1, "Housing.expand()", 14, "After writing expand() for `Housing.ex()` with the caret after ex")


## Added in VERIFY. E4: "The word being typed is replaced by the entry's name", also when a character outside the
## Basic Multilingual Plane (an emoji, one character in Godot, two UTF-16 units in C#) comes earlier on the line.
func AC26_E4_writing_after_an_emoji_on_the_line_replaces_only_the_word() -> void:
	var code := _write(_open_editor(), "import Housing\nprint(\"\U01F331\", Housing.ex|", "expand()")
	if code != null:
		_expect_line_and_caret(code, 1, "print(\"\U01F331\", Housing.expand()", 27, "After writing expand() for `print(\"<emoji>\", Housing.ex`")


## Added in VERIFY. E1: the entries are those of the open file at the caret. Switching files with the list open
## must not leave the other file's entries on screen, where Enter would write them into this file: the list is
## either closed or holds what asking again at the caret gives.
func AC25_E1_switching_files_with_the_list_open_keeps_no_entries_of_the_other_file() -> void:
	var editor := _open_editor()
	if not _create(editor, "traffic"):
		return
	var code := _open_list(editor, "class Traffic:\n    var count = 0\n    function add(amount):\n        this.|")
	if code == null:
		return
	if _entries(code).is_empty():
		problem("Setup: `this.` in Traffic.ai gives no entries, so this check cannot judge switching.")
		return
	if not _open_file(editor, "main.ai"):
		return
	if code.get_code_completion_selected_index() < 0:
		return
	var shown := _entries(code)
	shown.sort()
	code.request_code_completion(true)
	var fresh := _entries(code)
	fresh.sort()
	expect_eq(shown, fresh, "Entries still open in main.ai after switching from Traffic.ai with the list open (sorted), against asking again at the caret")


## Added in VERIFY. E1, E3: the entries are worked out at the caret, also after an emoji earlier on the line.
func AC25_E3_after_an_emoji_on_the_line_Housing_dot_ex_narrows_to_expand() -> void:
	var code := _open_list(_open_editor(), "import Housing\nprint(\"\U01F331\", Housing.ex|")
	if code != null:
		expect_eq(_entries(code), ["expand()"] as Array[String], "Entries for `import Housing / print(\"<emoji>\", Housing.ex`")


# --- Entry colours (AC-27) -------------------------------------------------------------------------

func AC27_keyword_entries_are_in_the_keyword_colour_and_print_in_the_text_colour() -> void:
	var code := _open_list(_open_editor(), "|")
	if code == null:
		return
	var seen: Array[String] = []
	for option: Dictionary in code.get_code_completion_options():
		var shown: String = option["display_text"]
		seen.append(shown)
		if shown in LINE_START_KEYWORDS:
			expect_colour(option["font_color"], KEYWORD, "Font colour of the entry %s" % shown)
		elif shown == "print()":
			expect_colour(option["font_color"], TEXT, "Font colour of the entry print()")
	for wanted: String in LINE_START_KEYWORDS + ["print()"]:
		expect(wanted in seen, "The entries of an empty main.ai have no %s, so its colour cannot be checked: they are %s." % [wanted, seen])


# --- Kind icons (AC-27a, E1a; added after VERIFIED, 2026-11-12) -------------------------------------

func AC27a_every_entry_of_an_empty_main_ai_has_an_icon() -> void:
	_expect_every_entry_has_an_icon(_open_list(_open_editor(), "|"), "an empty main.ai")


func AC27a_every_entry_after_Housing_dot_has_an_icon() -> void:
	_expect_every_entry_has_an_icon(_open_list(_open_editor(), "import Housing\nHousing.|"), "`import Housing / Housing.`")


func AC27a_every_entry_on_a_new_line_after_a_variable_has_an_icon() -> void:
	_expect_every_entry_has_an_icon(_open_list(_open_editor(), "import Housing\nvar total = 1\n|"), "`import Housing / var total = 1 / ` (new line)")


## "Entries of the same icon group share one icon. The four groups have four different icons." The entries come
## from the three lists of AC-27a. "Share one" is the same texture, or textures with the same resource path, or
## the same pixels; "different" is none of these.
func AC27a_the_four_kind_groups_have_four_different_icons_shared_within_each_group() -> void:
	var editor := _open_editor()
	var icons := {}
	for marked: String in ["|", "import Housing\nHousing.|", "import Housing\nvar total = 1\n|"]:
		var code := _open_list(editor, marked)
		if code == null:
			return
		for option: Dictionary in code.get_code_completion_options():
			icons[option["display_text"]] = option.get("icon")
	var groups := {
		"Keyword": ["var", "if"],
		"Function, Method": ["print()", "expand()", "contract()"],
		"Variable, Attribute": ["demand", "total"],
		"Module, Class": ["Housing"],
	}
	var first := {}
	for group: String in groups:
		for entry: String in groups[group]:
			if not icons.has(entry):
				problem("Setup: no entry %s in the lists of AC-27a (entries: %s)." % [entry, icons.keys()])
				return
			var icon: Texture2D = icons[entry]
			if icon == null:
				problem("%s (%s) has no icon." % [entry, group])
				continue
			if not first.has(group):
				first[group] = [entry, icon]
			elif not _same_icon(first[group][1], icon):
				problem("%s and %s are both %s but have different icons." % [first[group][0], entry, group])
	var names: Array = first.keys()
	for a in names.size():
		for b in range(a + 1, names.size()):
			if _same_icon(first[names[a]][1], first[names[b]][1]):
				problem("The groups %s (%s) and %s (%s) have the same icon." % [names[a], first[names[a]][0], names[b], first[names[b]][0]])


func _expect_every_entry_has_an_icon(code: CodeEdit, where: String) -> void:
	if code == null:
		return
	var options := code.get_code_completion_options()
	if options.is_empty():
		problem("Setup: the list for %s has no entries." % where)
		return
	var missing: Array[String] = []
	for option: Dictionary in options:
		var icon = option.get("icon")
		if not (icon is Texture2D):
			missing.append(option["display_text"])
	expect(missing.is_empty(), "Entries with no icon in the list for %s: %s" % [where, missing])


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


# --- Description box (AC-28)-----------------------------------------------------------------------

func AC28_the_description_box_exists_and_is_hidden_at_launch() -> void:
	var box := _description_box(_open_editor())
	if box != null:
		expect(not box.is_visible_in_tree(), "%CompletionDescription is shown at launch.")


func AC28_the_box_shows_the_description_of_the_highlighted_member() -> void:
	var editor := _open_editor()
	var box := _description_box(editor)
	var text := _description_text(editor)
	var code := _open_list(editor, "import Housing\nHousing.|")
	if box == null or text == null or code == null:
		return
	if not _highlight(code, "demand") or not _refresh(box):
		return
	expect(box.is_visible_in_tree(), "With demand highlighted in the list for `Housing.`, %CompletionDescription is hidden after Refresh().")
	expect_eq(text.text, HOUSING_DEMAND, "%CompletionDescriptionText.text with demand highlighted")
	if not _highlight(code, "expand()") or not _refresh(box):
		return
	expect(box.is_visible_in_tree(), "With expand() highlighted, %CompletionDescription is hidden after Refresh().")
	expect_eq(text.text, HOUSING_EXPAND, "%CompletionDescriptionText.text with expand() highlighted")


func AC28_the_box_hides_for_an_entry_with_no_description() -> void:
	var editor := _open_editor()
	var box := _description_box(editor)
	var code := _open_list(editor, "import Housing\nHousing.|")
	if box == null or code == null:
		return
	# Shown first, so hidden afterwards means Refresh() hid it.
	if not _highlight(code, "demand") or not _refresh(box):
		return
	if not box.is_visible_in_tree():
		problem("Setup: with demand highlighted, %CompletionDescription is hidden after Refresh(), so this check cannot judge hiding.")
		return
	_open_list(editor, "|")
	if not _highlight(code, "var") or not _refresh(box):
		return
	expect(not box.is_visible_in_tree(), "With var highlighted in the list of an empty main.ai, %CompletionDescription is shown after Refresh().")


func AC28_the_box_hides_when_the_list_closes() -> void:
	var editor := _open_editor()
	var box := _description_box(editor)
	var code := _open_list(editor, "import Housing\nHousing.|")
	if box == null or code == null:
		return
	if not _highlight(code, "demand") or not _refresh(box):
		return
	if not box.is_visible_in_tree():
		problem("Setup: with demand highlighted, %CompletionDescription is hidden after Refresh(), so this check cannot judge hiding.")
		return
	code.cancel_code_completion()
	if _refresh(box):
		expect(not box.is_visible_in_tree(), "After cancel_code_completion(), %CompletionDescription is shown after Refresh().")


func AC28_the_box_takes_no_focus() -> void:
	var editor := _open_editor()
	var box := _description_box(editor)
	var code := _code_input(editor)
	if box == null or code == null:
		return
	code.grab_focus()
	if not code.has_focus():
		problem("Setup: %CodeInput cannot take the focus, so this check cannot judge the box.")
		return
	_open_list(editor, "import Housing\nHousing.|")
	if not _highlight(code, "demand") or not _refresh(box):
		return
	expect(box.is_visible_in_tree(), "With demand highlighted, %CompletionDescription is hidden after Refresh().")
	expect(code.has_focus(), "With the description box shown, %CodeInput no longer has the focus.")


# --- Look values: the list (AC-32) -----------------------------------------------------------------

func AC32_the_list_box_is_white_with_6px_corners_and_a_1px_hairline_border() -> void:
	var code := _code_input(_open_editor())
	if code == null:
		return
	var what := "The suggestion list of %CodeInput (completion)"
	var box := flat_box(code, "completion", what)
	if box != null:
		expect_fill(box, SURFACE, what)
		expect_corner_radius(box, LIST_RADIUS, what)
		expect_border(box, 1, HAIRLINE, what)


## Godot draws completion_background_color over the inside of the list's box: it is the list's background too,
## so it is the Surface colour, or draws nothing.
func AC32_the_list_background_colour_is_the_surface_or_nothing() -> void:
	var code := _code_input(_open_editor())
	if code == null:
		return
	var colour := code.get_theme_color("completion_background_color")
	if not is_zero_approx(colour.a):
		expect_colour(colour, SURFACE, "The suggestion list's background colour (completion_background_color)")


func AC32_the_highlighted_entry_is_behind_the_selection_colour() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect_colour(code.get_theme_color("completion_selected_color"), SELECTION, "Behind the highlighted entry (completion_selected_color)")


## Not checked here (changed after GREEN): the matched-letters colour (not highlighted) and the list's content
## margins (the game-agent's choice). That the list's border is fully visible on all four sides, also at the code
## area's right edge, is a person's check.


func AC32_the_list_scrollbar_is_black_at_25_and_50_percent() -> void:
	var code := _code_input(_open_editor())
	if code == null:
		return
	expect_colour(code.get_theme_color("completion_scroll_color"), SCROLLBAR_THUMB, "The list's scrollbar (completion_scroll_color)", SCROLLBAR_THUMB_OPACITY)
	expect_colour(code.get_theme_color("completion_scroll_hovered_color"), SCROLLBAR_THUMB, "The list's scrollbar under the mouse (completion_scroll_hovered_color)", SCROLLBAR_THUMB_HOVER_OPACITY)


## Godot's default; guards against it being changed.
func AC32_seven_entries_are_shown_at_once() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect_eq(code.get_theme_constant("completion_lines"), ENTRIES_SHOWN, "Entries shown at once (completion_lines)")


# --- Look values: the description box and the tooltip (AC-33) --------------------------------------

func AC33_the_tooltip_box_is_white_with_6px_corners_a_1px_hairline_border_no_shadow_and_8px_margins() -> void:
	var code := _code_input(_open_editor())
	if code == null:
		return
	var box := _flat_box_of_type(code, "panel", "TooltipPanel", "The tooltip box (TooltipPanel, panel)")
	if box != null:
		_expect_description_box(box, "The tooltip box (TooltipPanel, panel)")


func AC33_the_tooltip_text_is_inter_regular_13_in_the_text_colour() -> void:
	var code := _code_input(_open_editor())
	if code == null:
		return
	_expect_inter(code.get_theme_font("font", "TooltipLabel"), REGULAR, "The tooltip text (TooltipLabel)")
	expect_eq(code.get_theme_font_size("font_size", "TooltipLabel"), DESCRIPTION_SIZE, "The tooltip text (TooltipLabel), font size")
	expect_colour(code.get_theme_color("font_color", "TooltipLabel"), TEXT, "The tooltip text (TooltipLabel), colour")


func AC33_the_description_box_is_white_with_6px_corners_a_1px_hairline_border_no_shadow_and_8px_margins() -> void:
	var box := _description_box(_open_editor())
	if box == null:
		return
	var what := "%CompletionDescription (panel)"
	var flat := flat_box(box, "panel", what)
	if flat != null:
		_expect_description_box(flat, what)


func AC33_the_description_text_is_inter_regular_13_in_the_text_colour() -> void:
	var text := _description_text(_open_editor())
	if text == null:
		return
	_expect_inter(text.get_theme_font("font"), REGULAR, "%CompletionDescriptionText")
	expect_eq(text.get_theme_font_size("font_size"), DESCRIPTION_SIZE, "%CompletionDescriptionText, font size")
	expect_colour(_text_colour(text), TEXT, "%CompletionDescriptionText, colour")


## Changed after VERIFIED (2026-11-12): the text starts at the box's left padding.
func AC33_the_description_text_is_left_aligned() -> void:
	var text := _description_text(_open_editor())
	if text != null:
		expect_eq(text.horizontal_alignment, HORIZONTAL_ALIGNMENT_LEFT, "%CompletionDescriptionText.horizontal_alignment (0 is left, 1 centre, 2 right, 3 fill)")


## Added in RED (2026-11-12), E5 "only as wide as its widest wrapped line plus 8 px on each side": a one-line text.
func AC30_E5_the_box_is_as_wide_as_a_one_line_description_plus_its_padding() -> void:
	_expect_box_fits_text("import Housing\nHousing.|","building_count", HOUSING_BUILDING_COUNT)


## Added in RED (2026-11-12): a text that wraps onto more lines; the box is as wide as its widest line, not 280 px.
func AC30_E5_the_box_is_as_wide_as_the_widest_wrapped_line_plus_its_padding() -> void:
	_expect_box_fits_text("import Economy\nEconomy.|","set_tax_rate()", ECONOMY_SET_TAX_RATE)



## Opens the list, highlights `entry`, refreshes the box, and checks its width: the widest line of `expected`
## wrapped at 280 px in the label's own font, plus the box's left and right margins, give or take 1 px. The
## lines are laid out here with TextParagraph, as a Label does (word-smart wrapping).
func _expect_box_fits_text(marked: String, entry: String, expected: String) -> void:
	var editor := _open_editor()
	var box := _description_box(editor)
	var text := _description_text(editor)
	var code := _open_list(editor, marked)
	if box == null or text == null or code == null:
		return
	if not _highlight(code, entry) or not _refresh(box):
		return
	if not box.visible or text.text != expected:
		problem("Setup: with %s highlighted, the box is %s and shows \"%s\", so its width cannot be judged." % [entry, "shown" if box.visible else "hidden", text.text])
		return
	var paragraph := TextParagraph.new()
	paragraph.add_string(expected, text.get_theme_font("font"), text.get_theme_font_size("font_size"))
	paragraph.width = DESCRIPTION_WRAP
	paragraph.break_flags = TextServer.BREAK_MANDATORY | TextServer.BREAK_WORD_BOUND | TextServer.BREAK_ADAPTIVE
	var widest := 0.0
	for line in paragraph.get_line_count():
		widest = maxf(widest, paragraph.get_line_width(line))
	var panel := box.get_theme_stylebox("panel")
	var wanted := widest + panel.get_margin(SIDE_LEFT) + panel.get_margin(SIDE_RIGHT)
	if absf(box.size.x - wanted) > 1.0:
		problem("%%CompletionDescription with %s highlighted (%d line(s) at %d px): expected about %.1f px wide (widest line %.1f + margins %.0f + %.0f), got %.1f px." % [
			entry, paragraph.get_line_count(), DESCRIPTION_WRAP, wanted, widest, panel.get_margin(SIDE_LEFT), panel.get_margin(SIDE_RIGHT), box.size.x])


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


## The node with a scene-unique name, when it is of the type the contract gives. Null, with the problem reported, otherwise.
func _typed(editor: Node, node_name: String, type: String) -> Node:
	var node := _unique(editor, node_name)
	if node != null and not node.is_class(type):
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


## The entries of the list, as shown (display_text), in the list's order.
func _entries(code: CodeEdit) -> Array[String]:
	var shown: Array[String] = []
	for option: Dictionary in code.get_code_completion_options():
		shown.append(option["display_text"])
	return shown


## The entries, as a set, are exactly `expected`.
func _expect_entries(code: CodeEdit, expected: Array, what: String) -> void:
	var got := _entries(code)
	got.sort()
	var wanted: Array[String] = []
	wanted.assign(expected)
	wanted.sort()
	expect_eq(got, wanted, "%s (sorted)" % what)


## Highlights the entry shown as `entry`. False, with the problem reported, when the list has no such entry.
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


## Opens the list for `marked`, highlights `entry` and writes it. Returns %CodeInput, or null with the problem reported.
func _write(editor: Node, marked: String, entry: String) -> CodeEdit:
	var code := _open_list(editor, marked)
	if code == null or not _highlight(code, entry):
		return null
	code.confirm_code_completion()
	return code


## The line (0-based here, 1-based in the message) reads `expected`, and the caret is on it at `column` (0-based: the number of characters before it).
func _expect_line_and_caret(code: CodeEdit, line: int, expected: String, column: int, what: String) -> void:
	expect_eq(code.get_line(line), expected, "%s, line %d" % [what, line + 1])
	var at := "line %d, after %d characters" % [code.get_caret_line() + 1, code.get_caret_column()]
	var wanted := "line %d, after %d characters" % [line + 1, column]
	expect_eq(at, wanted, "%s, the caret" % what)


## Calls Refresh() on the description box. False, with the problem reported, when it has no such method.
func _refresh(box: Control) -> bool:
	if not box.has_method("Refresh"):
		problem("%%CompletionDescription has no method Refresh() (its script is %s)." % [box.get_script()])
		return false
	box.call("Refresh")
	return true


## The box a control resolves for `item` of the theme type `type`, when it is a flat box. Null, with the problem reported, otherwise.
func _flat_box_of_type(themed: Control, item: String, type: String, what: String) -> StyleBoxFlat:
	var box := themed.get_theme_stylebox(item, type)
	if box is StyleBoxFlat:
		return box as StyleBoxFlat
	problem("%s: expected a flat box (StyleBoxFlat), got %s." % [what, box.get_class() if box != null else "nothing"])
	return null


## Spec 009's description box and tooltip: Surface fill, 6 px corners, 1 px Hairline border, no shadow, 8 px between the edge and the text.
func _expect_description_box(box: StyleBoxFlat, what: String) -> void:
	expect_fill(box, SURFACE, what)
	expect_corner_radius(box, BOX_RADIUS, what)
	expect_border(box, 1, HAIRLINE, what)
	expect(box.shadow_size == 0 or is_zero_approx(box.shadow_color.a), "%s draws a shadow (size %d)." % [what, box.shadow_size])
	var margins := [box.get_margin(SIDE_LEFT), box.get_margin(SIDE_TOP), box.get_margin(SIDE_RIGHT), box.get_margin(SIDE_BOTTOM)]
	if margins != [float(BOX_MARGIN), float(BOX_MARGIN), float(BOX_MARGIN), float(BOX_MARGIN)]:
		problem("%s: expected %d px between the edge and the content on all four sides, got %s (left, top, right, bottom)." % [what, BOX_MARGIN, margins])


## The colour a label's text is drawn in: its font colour (from its label settings when it has them), tinted by its own modulation.
func _text_colour(label: Label) -> Color:
	var colour := label.get_theme_color("font_color")
	if label.label_settings != null:
		colour = label.label_settings.font_color
	return colour * label.self_modulate * label.modulate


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


# --- Files (spec 008), to make a class file ---------------------------------------------------------

func _file_list(editor: Node) -> ItemList:
	return _typed(editor, "FileList", "ItemList") as ItemList


## New File, type, Create. True when the dialog closed and the list grew by one file; otherwise the problem is reported.
func _create(editor: Node, typed: String) -> bool:
	var list := _file_list(editor)
	var menu := _typed(editor, "FilesMenu", "PopupMenu") as PopupMenu
	var dialog := _typed(editor, "NewFileDialog", "ConfirmationDialog") as ConfirmationDialog
	var field := _typed(editor, "NewFileName", "LineEdit") as LineEdit
	if list == null or menu == null or dialog == null or field == null or menu.item_count < 1:
		problem("Setup: New File cannot be chosen.")
		return false
	var before := list.item_count
	menu.id_pressed.emit(menu.get_item_id(0))
	field.text = typed
	field.text_changed.emit(typed)
	dialog.confirmed.emit()
	if dialog.visible or list.item_count != before + 1:
		problem("Setup: creating \"%s\" (New File, type, Create) did not add one file." % typed)
		return false
	return true


## Opens a file as a click on its row would. False, with the problem reported, when the list has no such row.
func _open_file(editor: Node, file_name: String) -> bool:
	var list := _file_list(editor)
	if list == null:
		return false
	for index in list.item_count:
		if list.get_item_text(index) == file_name:
			list.select(index)
			list.item_selected.emit(index)
			return true
	problem("Setup: %%FileList has no row %s to open." % file_name)
	return false
