extends "res://tests/godot/checks.gd"
## Spec 003 - macOS-style look for the code editor, and a blinking caret.
##
## [Scriptable]: the caret settings (AC-3), the project theme (AC-4, AC-5), the font files (AC-7), the
## main scene (AC-22, the sandbox since spec 011) and the behaviour of spec 002 (AC-23).
##
## [Look, values Scriptable]: the values the criterion states (a colour, a font, a size, a corner radius,
## a text) as the running scene has them: AC-1, AC-8, AC-9, AC-11, AC-15, AC-16, AC-17, AC-19, AC-20,
## AC-21, AC-24, AC-26. Such a check passing means the value is right, not that the screen looks right.
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
## Restated by spec 051 (C1): a nineteenth section, ForeignEvents.
## Restated by spec 052 (C1): a twentieth section, InternalEvents.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec003_macos_look_and_caret.gd

const EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"
const THEME_PATH := "res://UI/Theme/ProjectTheme.tres"
const INTER_REGULAR_FILE := "res://assets/fonts/inter/Inter-Regular.ttf"
const INTER_SEMI_BOLD_FILE := "res://assets/fonts/inter/Inter-SemiBold.ttf"
const JETBRAINS_MONO_FILE := "res://assets/fonts/jetbrains-mono/JetBrainsMono-Regular.ttf"
const JETBRAINS_MONO_NL_FILE := "res://assets/fonts/jetbrains-mono/JetBrainsMonoNL-Regular.ttf"

# "Look values" of the spec.
const SURFACE := "#FFFFFF"
const TEXT := "#1D1D1F"
const SECONDARY_TEXT := "#6E6E73"
const LINE_NUMBER := "#8E8E93"
const ACCENT := "#007AFF"
const ACCENT_HOVER := "#3395FF"
const ACCENT_PRESSED := "#0062CC"
const ON_ACCENT := "#FFFFFF"
const SELECTION := "#B3D7FF"
const KEYWORD := "#9B2393"
const STRING := "#C41A16"
const NUMBER := "#1C00CF"
const COMMENT := "#5D6C79"
const SCROLLBAR_THUMB := "#000000"
const SCROLLBAR_THUMB_OPACITY := 0.25
const SCROLLBAR_THUMB_HOVER_OPACITY := 0.5

const HAIRLINE := "#D2D2D7"

const CARD_RADIUS := 10
const CARD_SHADOW := "#000000"
const CARD_SHADOW_OPACITY := 0.12
const CARD_SHADOW_WIDTH := 3
const CARD_SHADOW_SHIFT := Vector2(0, 1)
const BUTTON_RADIUS := 6
const MENU_RADIUS := 6
const MENU_BORDER_WIDTH := 1
const MENU_HIGHLIGHT_RADIUS := 4
const MENU_SEPARATOR_THICKNESS := 1
const INTERFACE_TEXT_SIZE := 14
const TITLE_SIZE := 13
const CODE_TEXT_SIZE := 14

const REGULAR := 400
const SEMI_BOLD := 600

## The family names Godot reports for the code font: the standard file, and the file without ligatures.
const CODE_FONT_FAMILIES: Array[String] = ["JetBrains Mono", "JetBrains Mono NL"]

## AC-9: each of these is shown as the two characters the player typed.
const OPERATOR_PAIRS: Array[String] = ["!=", "<=", ">=", "==", "->"]

## The sample program of spec 002, as spec 031 B11 changed it (checks.gd SAMPLE_MAIN).
const SAMPLE_PROGRAM := SAMPLE_MAIN

## AC-16's text for the highlighting checks: the sample as spec 015 A6 had it. The columns below are counted on it, and
## the sample changing again (spec 031 B11) does not change what AC-16 says about the colours.
const HIGHLIGHTING_SAMPLE := "# main.ai runs at the start of every month, after you press Apply (F5).\nvar name = 'world'\nprint(\"Hello, \" + name + \"!\")"


# --- Caret -----------------------------------------------------------------------------------------

func AC3_caret_blink_is_on() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect(code.caret_blink, "%CodeInput has caret_blink (CaretBlink) off: the caret does not blink.")


func AC3_caret_blink_interval_is_half_a_second() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect(is_equal_approx(code.caret_blink_interval, 0.5),
				"%%CodeInput.caret_blink_interval (CaretBlinkInterval): expected 0.5, got %s." % code.caret_blink_interval)


func AC3_caret_is_a_line_not_a_block() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect(code.caret_type == TextEdit.CARET_TYPE_LINE,
				"%CodeInput.caret_type: expected the line caret (CARET_TYPE_LINE), got the block caret.")


func AC1_caret_is_in_the_text_colour() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect_colour(code.get_theme_color("caret_color"), TEXT, "Caret colour of %CodeInput")


# --- One theme for the project ---------------------------------------------------------------------

func AC4_project_default_theme_is_the_project_theme() -> void:
	expect_eq(resource_setting("gui/theme/custom"), THEME_PATH, "Project setting gui/theme/custom")
	expect(ResourceLoader.exists(THEME_PATH, "Theme"), "%s does not exist or is not a Theme resource." % THEME_PATH)
	var theme := ThemeDB.get_project_theme()
	if theme == null:
		problem("The running project has no default theme (ThemeDB.get_project_theme() is null).")
	else:
		expect_eq(theme.resource_path, THEME_PATH, "The project's default theme")


func AC5_bare_panel_is_surface_coloured_with_10px_corners() -> void:
	var panel := _bare_scene()["panel"] as PanelContainer
	var box := flat_box(panel, "panel", "A PanelContainer with no overrides, its panel")
	if box != null:
		expect_fill(box, SURFACE, "A PanelContainer with no overrides")
		expect_corner_radius(box, CARD_RADIUS, "A PanelContainer with no overrides")


func AC5_bare_label_is_inter_regular_14_in_the_text_colour() -> void:
	var label := _bare_scene()["label"] as Label
	_expect_text_look(label, REGULAR, INTERFACE_TEXT_SIZE, TEXT, "A Label with no overrides")


func AC5_bare_button_is_accent_with_6px_corners_and_on_accent_text() -> void:
	var button := _bare_scene()["button"] as Button
	var box := flat_box(button, "normal", "A Button with no overrides, its normal look")
	if box != null:
		expect_fill(box, ACCENT, "A Button with no overrides")
		expect_corner_radius(box, BUTTON_RADIUS, "A Button with no overrides")
	expect_colour(button.get_theme_color("font_color"), ON_ACCENT, "A Button with no overrides, text colour")


# --- Cards -----------------------------------------------------------------------------------------

func AC11_bare_panel_shadow_is_black_at_12_percent_3px_wide_shifted_1px_down() -> void:
	var panel := _bare_scene()["panel"] as PanelContainer
	var box := flat_box(panel, "panel", "A PanelContainer with no overrides, its panel")
	if box != null:
		_expect_card_shadow(box, "A PanelContainer with no overrides")


## Each card has the same shadow. The contract does not name the cards, so this reads every panel of
## the code editor that draws a shadow: a panel that draws one is a card.
## Spec 008 added windows to the editor (the Files menu and the New File dialog). They are not cards, and
## the dialog has a shadow of its own (spec 008 AC-24), so the panels inside a window are left out.
func AC11_every_panel_shadow_in_the_code_editor_has_the_card_shadow_values() -> void:
	var editor := _open_editor()
	if editor == null:
		return
	for node in editor.find_children("*", "Control", true, false):
		if not (node is PanelContainer or node is Panel) or _inside_a_window(node, editor):
			continue
		var box := (node as Control).get_theme_stylebox("panel") as StyleBoxFlat
		if box != null and box.shadow_size > 0 and not is_zero_approx(box.shadow_color.a):
			_expect_card_shadow(box, "The panel %s of the code editor" % node.name)


# --- Fonts -----------------------------------------------------------------------------------------

func AC7_inter_files_are_the_static_regular_and_semibold() -> void:
	_expect_font_file(INTER_REGULAR_FILE, REGULAR)
	_expect_font_file(INTER_SEMI_BOLD_FILE, SEMI_BOLD)


func AC7_jetbrains_mono_file_is_the_static_regular() -> void:
	var standard := FileAccess.file_exists(JETBRAINS_MONO_FILE)
	var without_ligatures := FileAccess.file_exists(JETBRAINS_MONO_NL_FILE)
	if standard == without_ligatures:
		problem("Expected exactly one of %s and %s, found %s." % [JETBRAINS_MONO_FILE, JETBRAINS_MONO_NL_FILE,
				"both" if standard else "neither"])
	if standard:
		_expect_font_file(JETBRAINS_MONO_FILE, REGULAR)
	if without_ligatures:
		_expect_font_file(JETBRAINS_MONO_NL_FILE, REGULAR)


func AC8_titles_are_inter_semibold_13_in_the_secondary_text_colour() -> void:
	var editor := _open_editor()
	if editor == null:
		return
	# Spec 007 renamed the right card's title `Functions` to `Modules`.
	for title: String in ["Files", "Console", "Modules"]:
		var control := _the_control_showing(editor, title)
		if control != null:
			_expect_text_look(control, SEMI_BOLD, TITLE_SIZE, SECONDARY_TEXT, "The title \"%s\"" % title)


## Spec 008 (changes to spec 002 AC-5): the file entries are the rows of %FileList, an ItemList inside
## %FilesPanel, no longer a label. Its look values keep this criterion's: "File row: Inter Regular, 14, Text
## colour (as main.ai in spec 003 AC-8)".
func AC8_file_entry_is_inter_regular_14_in_the_text_colour() -> void:
	var editor := _open_editor()
	var files := _unique(editor, "FilesPanel")
	var list := _unique(editor, "FileList")
	if files == null or list == null:
		return
	if not list is ItemList:
		problem("%%FileList is a %s; spec 008 says ItemList." % list.get_class())
		return
	expect(files.is_ancestor_of(list), "%FileList is not inside %FilesPanel.")
	var rows: Array[String] = []
	for index in (list as ItemList).item_count:
		rows.append((list as ItemList).get_item_text(index))
	expect(rows.has("main.ai"), "%%FileList has no row main.ai: it holds %s." % [rows])
	_expect_text_look(list as Control, REGULAR, INTERFACE_TEXT_SIZE, TEXT, "The file entry \"main.ai\" (a row of %FileList)")


## Spec 007 removed the empty state `No functions available yet.` (it replaced the look check of that text).
func AC8_the_functions_empty_state_is_no_longer_shown() -> void:
	var editor := _open_editor()
	if editor == null:
		return
	var found: Array[Control] = []
	_collect_controls_showing(editor, "No functions available yet.", found)
	expect(found.is_empty(), "The text \"No functions available yet.\" is still shown (%d controls)." % found.size())


func AC8_apply_is_inter_regular_14() -> void:
	var run := _apply_button(_open_editor())
	if run != null:
		_expect_inter(run.get_theme_font("font"), REGULAR, "The word Apply")
		expect_eq(run.get_theme_font_size("font_size"), INTERFACE_TEXT_SIZE, "The word Apply, font size")


func AC9_code_is_jetbrains_mono_regular_14() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		_expect_code_font(code.get_theme_font("font"), "The code")
		expect_eq(code.get_theme_font_size("font_size"), CODE_TEXT_SIZE, "The code, font size")


func AC9_console_output_is_jetbrains_mono_regular_14() -> void:
	var console := _console(_open_editor())
	if console != null:
		_expect_code_font(console.get_theme_font("normal_font"), "The console output")
		expect_eq(console.get_theme_font_size("normal_font_size"), CODE_TEXT_SIZE, "The console output, font size")


func AC9_ten_i_and_ten_m_are_equally_wide_in_the_code_and_the_console() -> void:
	var editor := _open_editor()
	var code := _code_input(editor)
	var console := _console(editor)
	if code != null:
		_expect_same_width(code.get_theme_font("font"), code.get_theme_font_size("font_size"), "In the code")
	if console != null:
		_expect_same_width(console.get_theme_font("normal_font"), console.get_theme_font_size("normal_font_size"), "In the console")


## Godot's default font joins none of these pairs, so this holds before the implementation. It is what
## stops the standard JetBrains Mono file from being used with its ligatures left on.
func AC9_code_shows_operator_pairs_as_two_characters() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		_expect_no_ligatures(code.get_theme_font("font"), code.get_theme_font_size("font_size"), "In the code")


## As for the code: holds before the implementation, guards the choice of font file and its settings.
func AC9_console_shows_operator_pairs_as_two_characters() -> void:
	var console := _console(_open_editor())
	if console != null:
		_expect_no_ligatures(console.get_theme_font("normal_font"), console.get_theme_font_size("normal_font_size"), "In the console")


# --- Code area -------------------------------------------------------------------------------------

func AC15_line_numbers_are_in_the_line_number_colour() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect_colour(code.get_theme_color("line_number_color"), LINE_NUMBER, "Line numbers of %CodeInput")


func AC16_keywords_are_in_the_keyword_colour() -> void:
	var code := _code_with_highlighting_sample()
	if code != null:
		_expect_code_colour(code, 1, 0, KEYWORD, "`var` in `var name = 'world'`")
		_expect_code_colour(code, 3, 0, KEYWORD, "`var` in `var n = 42`")


func AC16_strings_are_in_the_string_colour() -> void:
	var code := _code_with_highlighting_sample()
	if code != null:
		_expect_code_colour(code, 1, 11, STRING, "`'world'`, opening quote")
		_expect_code_colour(code, 1, 14, STRING, "`'world'`, the letter r")
		_expect_code_colour(code, 2, 6, STRING, "`\"Hello, \"`, opening quote")
		_expect_code_colour(code, 2, 9, STRING, "`\"Hello, \"`, the first l")


func AC16_numbers_are_in_the_number_colour() -> void:
	var code := _code_with_highlighting_sample()
	if code != null:
		_expect_code_colour(code, 3, 8, NUMBER, "`42`, the digit 4")
		_expect_code_colour(code, 3, 9, NUMBER, "`42`, the digit 2")


func AC16_comments_are_in_the_comment_colour() -> void:
	var code := _code_with_highlighting_sample()
	if code != null:
		_expect_code_colour(code, 0, 0, COMMENT, "The first line, its `#`")
		_expect_code_colour(code, 0, 2, COMMENT, "The first line, the word `main`")
		_expect_code_colour(code, 0, 57, COMMENT, "The first line, its last character")


func AC16_names_and_symbols_are_in_the_text_colour() -> void:
	var code := _code_with_highlighting_sample()
	if code != null:
		expect_colour(code.get_theme_color("font_color"), TEXT, "Plain code (font colour of %CodeInput)")
		_expect_code_colour(code, 1, 4, TEXT, "`name` in `var name = 'world'`")
		_expect_code_colour(code, 1, 9, TEXT, "`=` in `var name = 'world'`")
		_expect_code_colour(code, 2, 0, TEXT, "`print`")
		_expect_code_colour(code, 2, 5, TEXT, "`(` after print")
		_expect_code_colour(code, 2, 16, TEXT, "`+` after \"Hello, \"")
		_expect_code_colour(code, 2, 18, TEXT, "`name` in the print line")
		_expect_code_colour(code, 2, 28, TEXT, "`)` closing print")


func AC17_selected_code_has_the_selection_colour_and_keeps_its_text_colours() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect_colour(code.get_theme_color("selection_color"), SELECTION, "Background of selected code")
		# Godot recolours selected text only when this colour is not fully transparent.
		expect(is_zero_approx(code.get_theme_color("font_selected_color").a),
				"Selected code does not keep its own text colours: font_selected_color is %s."
				% _show_colour(code.get_theme_color("font_selected_color")))


# --- Apply button (the Run button until spec 015) -------------------------------------------------

func AC19_apply_button_has_the_accent_fill_6px_corners_and_no_border() -> void:
	var run := _apply_button(_open_editor())
	if run == null:
		return
	var box := flat_box(run, "normal", "The Apply button")
	if box != null:
		expect_fill(box, ACCENT, "The Apply button")
		expect_corner_radius(box, BUTTON_RADIUS, "The Apply button")
		expect_no_border(box, "The Apply button")


func AC19_apply_button_under_the_mouse_has_the_accent_hover_fill() -> void:
	var run := _apply_button(_open_editor())
	if run == null:
		return
	var box := flat_box(run, "hover", "The Apply button under the mouse")
	if box != null:
		expect_fill(box, ACCENT_HOVER, "The Apply button under the mouse")
		expect_corner_radius(box, BUTTON_RADIUS, "The Apply button under the mouse")
		expect_no_border(box, "The Apply button under the mouse")


func AC19_apply_button_held_down_has_the_accent_pressed_fill() -> void:
	var run := _apply_button(_open_editor())
	if run == null:
		return
	var box := flat_box(run, "pressed", "The Apply button held down")
	if box != null:
		expect_fill(box, ACCENT_PRESSED, "The Apply button held down")
		expect_corner_radius(box, BUTTON_RADIUS, "The Apply button held down")
		expect_no_border(box, "The Apply button held down")


func AC19_the_word_apply_is_in_the_on_accent_colour() -> void:
	var run := _apply_button(_open_editor())
	if run == null:
		return
	expect_colour(run.get_theme_color("font_color"), ON_ACCENT, "The word Apply")
	expect_colour(run.get_theme_color("font_hover_color"), ON_ACCENT, "The word Apply, button under the mouse")
	expect_colour(run.get_theme_color("font_pressed_color"), ON_ACCENT, "The word Apply, button held down")


func AC19_apply_button_never_draws_a_focus_outline() -> void:
	var run := _apply_button(_open_editor())
	if run != null:
		expect(run.focus_mode == Control.FOCUS_NONE or draws_nothing(run.get_theme_stylebox("focus")),
				"The Apply button can take keyboard focus and draws an outline when it has it.")


# --- Run button (spec 031 "Changes to earlier specs", spec 003 AC-19: the look holds for both buttons) ------------

func AC19_run_button_has_the_accent_fill_6px_corners_and_no_border() -> void:
	var run := _run_button(_open_editor())
	if run == null:
		return
	var box := flat_box(run, "normal", "The Run button")
	if box != null:
		expect_fill(box, ACCENT, "The Run button")
		expect_corner_radius(box, BUTTON_RADIUS, "The Run button")
		expect_no_border(box, "The Run button")


func AC19_run_button_under_the_mouse_has_the_accent_hover_fill() -> void:
	var run := _run_button(_open_editor())
	if run == null:
		return
	var box := flat_box(run, "hover", "The Run button under the mouse")
	if box != null:
		expect_fill(box, ACCENT_HOVER, "The Run button under the mouse")
		expect_corner_radius(box, BUTTON_RADIUS, "The Run button under the mouse")
		expect_no_border(box, "The Run button under the mouse")


func AC19_run_button_held_down_has_the_accent_pressed_fill() -> void:
	var run := _run_button(_open_editor())
	if run == null:
		return
	var box := flat_box(run, "pressed", "The Run button held down")
	if box != null:
		expect_fill(box, ACCENT_PRESSED, "The Run button held down")
		expect_corner_radius(box, BUTTON_RADIUS, "The Run button held down")
		expect_no_border(box, "The Run button held down")


func AC19_the_word_run_is_in_the_on_accent_colour() -> void:
	var run := _run_button(_open_editor())
	if run == null:
		return
	expect_colour(run.get_theme_color("font_color"), ON_ACCENT, "The word Run")
	expect_colour(run.get_theme_color("font_hover_color"), ON_ACCENT, "The word Run, button under the mouse")
	expect_colour(run.get_theme_color("font_pressed_color"), ON_ACCENT, "The word Run, button held down")


func AC19_run_button_never_draws_a_focus_outline() -> void:
	var run := _run_button(_open_editor())
	if run != null:
		expect(run.focus_mode == Control.FOCUS_NONE or draws_nothing(run.get_theme_stylebox("focus")),
				"The Run button can take keyboard focus and draws an outline when it has it.")


# --- Console ---------------------------------------------------------------------------------------

func AC20_console_output_is_in_the_text_colour() -> void:
	var console := _console(_open_editor())
	if console != null:
		expect_colour(console.get_theme_color("default_color"), TEXT, "Console output")


# --- Scrollbars ------------------------------------------------------------------------------------

func AC21_code_scrollbar_is_a_translucent_black_thumb_with_no_track() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		_expect_scrollbar_look(code.get_v_scroll_bar(), "The code area's scrollbar")


func AC21_console_scrollbar_is_a_translucent_black_thumb_with_no_track() -> void:
	var console := _console(_open_editor())
	if console != null:
		_expect_scrollbar_look(console.get_v_scroll_bar(), "The console's scrollbar")


# --- Right-click menu of the code area -------------------------------------------------------------
# Each check reads a PopupMenu with no overrides, the menu of the code area and that menu's submenus.

func AC26_menu_has_the_surface_fill_6px_corners_and_a_1px_hairline_border() -> void:
	for entry: Array in _menus():
		var menu: PopupMenu = entry[0]
		var what: String = entry[1]
		var box := flat_box(menu, "panel", what)
		if box != null:
			expect_fill(box, SURFACE, what)
			expect_corner_radius(box, MENU_RADIUS, what)
			expect_border(box, MENU_BORDER_WIDTH, HAIRLINE, what)


func AC26_menu_entries_are_inter_regular_14_in_the_text_colour() -> void:
	for entry: Array in _menus():
		var menu: PopupMenu = entry[0]
		var what: String = "%s, its entries" % entry[1]
		_expect_inter(menu.get_theme_font("font"), REGULAR, what)
		expect_eq(menu.get_theme_font_size("font_size"), INTERFACE_TEXT_SIZE, "%s, font size" % what)
		expect_colour(menu.get_theme_color("font_color"), TEXT, "%s, text colour" % what)


func AC26_unusable_menu_entries_are_in_the_line_number_colour() -> void:
	for entry: Array in _menus():
		var menu: PopupMenu = entry[0]
		expect_colour(menu.get_theme_color("font_disabled_color"), LINE_NUMBER, "%s, an entry that cannot be used" % entry[1])


func AC26_menu_shortcut_hints_are_in_the_secondary_text_colour() -> void:
	for entry: Array in _menus():
		var menu: PopupMenu = entry[0]
		expect_colour(menu.get_theme_color("font_accelerator_color"), SECONDARY_TEXT, "%s, shortcut hints" % entry[1])


func AC26_menu_entry_under_the_mouse_has_the_accent_fill_4px_corners_and_on_accent_text() -> void:
	for entry: Array in _menus():
		var menu: PopupMenu = entry[0]
		var what: String = "%s, the entry under the mouse" % entry[1]
		var box := flat_box(menu, "hover", what)
		if box != null:
			expect_fill(box, ACCENT, what)
			expect_corner_radius(box, MENU_HIGHLIGHT_RADIUS, what)
		expect_colour(menu.get_theme_color("font_hover_color"), ON_ACCENT, "%s, text colour" % what)


func AC26_menu_separators_are_1px_hairlines() -> void:
	for entry: Array in _menus():
		var menu: PopupMenu = entry[0]
		var what: String = "%s, the line between groups of entries" % entry[1]
		var separator := menu.get_theme_stylebox("separator")
		if not separator is StyleBoxLine:
			problem("%s: expected a line (StyleBoxLine) with a colour and a thickness, got %s."
					% [what, separator.get_class() if separator != null else "nothing"])
			continue
		var line := separator as StyleBoxLine
		expect_colour(line.color, HAIRLINE, "%s, colour" % what)
		expect_eq(line.thickness, MENU_SEPARATOR_THICKNESS, "%s, thickness" % what)
		expect(not line.vertical, "%s is drawn vertically." % what)


## "The same menu as before this spec, with the same entries": the menu Godot gives any code area. It
## holds before the implementation and guards against the menu being switched off or rebuilt.
func AC26_right_click_menu_keeps_its_entries() -> void:
	var code := _code_input(_open_editor())
	if code == null:
		return
	expect(code.context_menu_enabled, "The code area's right-click menu is switched off (context_menu_enabled is false).")
	var untouched := CodeEdit.new()
	root.add_child(untouched)
	var expected := _menu_entries(untouched.get_menu())
	expect(not expected.is_empty(), "A new CodeEdit has no right-click menu entries to compare with.")
	expect_eq(_menu_entries(code.get_menu()), expected, "Entries of the code area's right-click menu (submenu entries indented)")


# --- Nothing else changes --------------------------------------------------------------------------

## Changed by spec 011, then by spec 027 ("Changes to earlier specs"): the main scene is the City stage, which holds
## the code editor in its editor window.
func AC22_main_scene_is_the_city_stage() -> void:
	expect_eq(resource_setting("application/run/main_scene"), CITY_STAGE_SCENE, "Project setting application/run/main_scene")


func AC23_scene_unique_names_keep_their_node_types() -> void:
	var editor := _open_editor()
	if editor == null:
		return
	expect(_unique(editor, "FilesPanel") is Control, "%FilesPanel is not a Control.")
	expect(_unique(editor, "CodeInput") is CodeEdit, "%CodeInput is not a CodeEdit.")
	expect(_unique(editor, "ApplyButton") is Button, "%ApplyButton is not a Button.")
	expect(_unique(editor, "Console") is RichTextLabel, "%Console is not a RichTextLabel.")
	# Spec 007: ModulesPanel replaces FunctionsPanel in the list of names.
	expect(_unique(editor, "ModulesPanel") is Control, "%ModulesPanel is not a Control.")


## Spec 008 limits spec 002 AC-5 to the launch, which is when this runs. The entries are now the rows of
## %FileList, which the texts below include. Spec 031 B1: the title row also holds %RunButton and %ApplyButton, which
## read Run and Stop at launch (B2, B9); the entries are still exactly main.ai. Changed by spec 070 (rule 5): the title row
## also holds %RunOnceButton, which reads run_once at launch.
func AC23_spec002_AC5_files_panel_lists_exactly_main_ai() -> void:
	var files := _unique(_open_editor(), "FilesPanel")
	if files != null:
		expect_eq(_texts_shown(files), ["Files", "Run", "Stop", "main.ai", "run_once"] as Array[String],
				"Texts in the Files panel (its title, its three buttons and its entries, sorted)")


## Spec 010 limits spec 002 AC-7 to an empty save folder, which is what _open_editor gives every check.
func AC23_spec002_AC7_editor_starts_with_the_sample_program() -> void:
	var code := _code_input(_open_editor())
	if code != null:
		expect_eq(code.text, SAMPLE_PROGRAM, "Editor text on launch")


## Spec 031: output needs the clock to pass, so the checks that see a run's output use the editor inside a copy of the
## sandbox, press Run and advance the clock until the run ends (run_once in checks.gd); _run gives what it printed, after
## the `Running main.ai once.` line.
func AC23_spec002_AC12_indenting_uses_spaces_never_a_tab_character() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "if true:\nprint(1)"
	code.set_caret_line(1)
	code.set_caret_column(0)
	code.do_indent()
	expect_eq(code.text, "if true:\n    print(1)", "Editor text after indenting the second line")
	expect_eq(_run(editor), ["1"] as Array[String], "What the month printed after applying the indented block")


## Spec 010 limits spec 002 AC-17 to a launch with no launch notice: the check's own save folder is empty, so
## there is nothing to report. Spec 015 A5: the sample applied at launch adds nothing to the console.
func AC23_spec002_AC17_console_is_empty_before_the_first_run() -> void:
	var console := _console(_open_editor_in_sandbox())
	if console != null:
		expect_eq(console.get_parsed_text(), "", "Console text before the first month")


func AC23_spec002_AC18_run_prints_hello_world() -> void:
	var editor := _open_editor_in_sandbox()
	if editor != null:
		expect_eq(_run(editor), ["Hello, world!"] as Array[String], "What the month printed after pressing Apply on the sample program")


## Spec 015 A2: each monthly run replaces the console with its date header and what it printed.
func AC23_spec002_AC20_every_run_clears_the_console_first() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null:
		return
	_run(editor)
	expect_eq(_run(editor), ["Hello, world!"] as Array[String], "What the second month printed")
	code.text = "print(\"second\")"
	expect_eq(_run(editor), ["second"] as Array[String], "What the month printed after editing the program and applying again")


func AC23_spec002_AC21_output_lines_appear_in_order() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "for i in range(3):\n    print(i)"
	expect_eq(_run(editor), ["0", "1", "2"] as Array[String], "What the month printed")


## Spec 008: the error line starts with ScriptError.File, which for this program is still main.ai. Spec 015: a Runtime
## error is found by the monthly run, not by Apply.
func AC23_spec002_AC22_runtime_error_follows_the_output_before_it() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(\"before\")\nprint(missing)"
	var lines := _run(editor)
	expect_eq(lines.size(), 2, "Number of lines the month printed")
	if lines.size() == 2:
		expect_eq(lines[0], "before", "First line the month printed")
		expect(lines[1].begins_with("main.ai:2:7: ") and lines[1].length() > "main.ai:2:7: ".length(),
				"Second line the month printed: expected `main.ai:2:7: <message>`, got \"%s\"." % lines[1])


## Spec 008: the error line starts with ScriptError.File, which for this program is still main.ai. Spec 015 A1: a Parse
## error is found by Apply, and the console is replaced by the error.
func AC23_spec002_AC23_parse_error_shows_only_the_error() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(\"before\")\nvar x ="
	press_apply(editor)
	var lines := console_lines_of(editor)
	expect_eq(lines.size(), 1, "Number of console lines after Apply")
	if lines.size() >= 1:
		expect(lines[0].begins_with("main.ai:2:"), "Console line: expected it to start with `main.ai:2:`, got \"%s\"." % lines[0])


## Spec 031 ("Changes to earlier specs", spec 002 AC-24): "an empty or comment-only main.ai run with Run shows
## `Running main.ai once.` then `Finished.`".
func AC23_spec002_AC24_empty_or_comment_only_program_run_shows_Running_then_Finished() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null:
		return
	for source: String in ["", "# only a comment\n# and another"]:
		code.text = source
		_run(editor)
		expect_eq(console_lines_of(editor), [RUNNING_LINE, FINISHED_LINE] as Array[String],
				"Console lines after running \"%s\" with Run and letting it end" % source.c_escape())


func AC23_spec002_AC25_console_shows_text_literally() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null:
		return
	code.text = "print(\"[b]bold[/b]\")"
	expect_eq(_run(editor), ["[b]bold[/b]"] as Array[String], "What the month printed after applying print(\"[b]bold[/b]\")")
	code.text = "print(\"a\\nb\")"
	expect_eq(_run(editor), ["a", "b"] as Array[String], "What the month printed after applying print(\"a\\nb\")")


## Spec 031 ("Changes to earlier specs", spec 002 AC-27): the cap is B7's. The console keeps the last 1,000 lines; when
## more come, the oldest go and the first line becomes `... N earlier lines not shown`, N every line dropped since the
## console was last replaced. The start line of B3 counts like any other line.
func AC23_spec002_AC27_console_keeps_the_last_1000_lines() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null:
		return

	# An endless loop of prints: two slots a round (the check, the print), so 500 s at 1x prints 1,250 lines.
	code.text = "while true:\n    print(\"tick\")"
	if not press_run(editor) or not advance_clock(sandbox_of(editor), 500.0):
		return
	var lines := console_lines_of(editor)
	expect_eq(lines.size(), 1001, "Number of console lines after an endless loop of prints ran for 500 s")
	if lines.size() == 1001:
		var notice := RegEx.create_from_string("^\\.\\.\\. ([1-9][0-9]*) earlier lines not shown$").search(lines[0])
		expect(notice != null, "First console line: expected `... N earlier lines not shown`, got \"%s\"." % lines[0])
		if notice != null:
			# The Running line and 1,250 ticks came; 1,000 are kept.
			expect_eq(int(notice.get_string(1)), 251, "N in the first line (the Running line and 1,250 ticks came, 1,000 are kept)")
		var ticks := 0
		for index in range(1, 1001):
			if lines[index] == "tick":
				ticks += 1
		expect_eq(ticks, 1000, "Number of `tick` lines after the notice")

	# Exactly 1,000 lines: the Running line, 998 numbers and `Finished.`; nothing is dropped. The loop takes 999 checks,
	# 998 prints and the end of the pass: 1,998 slots, under 401 s at 1x (time after the end does nothing).
	code.text = "for i in range(998):\n    print(i)"
	if not press_run(editor) or not advance_clock(sandbox_of(editor), 401.0):
		return
	var all := console_lines_of(editor)
	expect_eq(all.size(), 1000, "Number of console lines after a Run that shows exactly 1,000 lines")
	if all.size() == 1000:
		expect_eq(all[0], RUNNING_LINE, "First console line after a Run that shows exactly 1,000 lines")
		expect_eq(all[1], "0", "Second console line")
		expect_eq(all[998], "997", "Second-to-last console line")
		expect_eq(all[999], FINISHED_LINE, "Last console line")


func AC23_spec002_AC30_running_does_not_change_the_code() -> void:
	var editor := _open_editor_in_sandbox()
	var code := _code_input(editor)
	if code == null:
		return
	_run(editor)
	expect_eq(code.text, SAMPLE_PROGRAM, "Editor text after Apply and a month whose run succeeds")
	var failing := "print(\"before\")\nprint(missing)"
	code.text = failing
	_run(editor)
	expect_eq(code.text, failing, "Editor text after Apply and a month whose run fails")


func AC24_all_texts_on_screen_are_unchanged() -> void:
	var editor := _open_editor()
	if editor != null:
		# `main.ai` is there twice: the file entry (spec 008: the row of %FileList) and the tab. Spec 007: `Functions` is now `Modules`, the
		# empty state is gone, and the card shows the titles of its six folded sections. Spec 031 B1, B2, B9: the Files card
		# has Run and Apply, and at launch the sample is applied, so Apply reads Stop. Spec 033 D1: a seventh section,
		# Administration. Spec 035 F2: an eighth, Utilities. Spec 037 E1: a ninth, Telecom. Spec 039 G2: a tenth, Offices.
		# Spec 040 G3: an eleventh, Security. Spec 041 G4: a twelfth, Emergency. Spec 043 E3: a thirteenth, Education.
		# Spec 045 E1: a fourteenth, Transport. Spec 046 E1: a fifteenth, Leisure. Spec 047 D1: a sixteenth, Environment.
		# Spec 048 D1: a seventeenth, Tourism. Spec 049 D1: an eighteenth, NaturalEvents. Spec 051 C1: a nineteenth,
		# ForeignEvents. Spec 052 C1: a twentieth, InternalEvents. Spec 070 rule 5: the Files card's title row also holds the
		# run_once button.
		expect_eq(_texts_shown(editor),
				["Administration", "Commercial", "Console", "Economy", "Education", "Emergency", "Environment", "Files", "ForeignEvents", "Health", "Housing", "Industry", "InternalEvents", "Leisure", "Modules", "NaturalEvents", "Offices", "Population", "Run",
				"Security", "Stop", "Telecom", "Tourism", "Transport", "Utilities", "main.ai", "main.ai", "run_once"] as Array[String],
				"Texts on the code editor screen (sorted; the code and the console output left out)")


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


func _code_input(editor: Node) -> CodeEdit:
	var node := _unique(editor, "CodeInput")
	if node != null and not node is CodeEdit:
		problem("%CodeInput is not a CodeEdit.")
	return node as CodeEdit


func _apply_button(editor: Node) -> Button:
	var node := _unique(editor, "ApplyButton")
	if node != null and not node is Button:
		problem("%ApplyButton is not a Button.")
	return node as Button


func _console(editor: Node) -> RichTextLabel:
	var node := _unique(editor, "Console")
	if node != null and not node is RichTextLabel:
		problem("%Console is not a RichTextLabel.")
	return node as RichTextLabel


## Spec 031 (spec 011's "press Run" again): presses Run and advances the clock until the run ends, and returns what it
## printed (the console's lines after `Running main.ai once.`, without `Finished.`). `editor` is the code editor inside
## a copy of the sandbox.
func _run(editor: Node) -> Array[String]:
	return run_once(editor)


func _run_button(editor: Node) -> Button:
	var node := _unique(editor, "RunButton")
	if node != null and not node is Button:
		problem("%RunButton is not a Button.")
	return node as Button


## Spec 015: the code editor inside a new copy of the sandbox (with a save folder of its own), which has the clock
## that lets a month pass. Null, with the problem reported, if it cannot be made.
func _open_editor_in_sandbox() -> Control:
	return sandbox_editor(open_sandbox()) as Control


## True when a window (a menu, a dialog) lies between `node` and `editor`.
func _inside_a_window(node: Node, editor: Node) -> bool:
	var at := node.get_parent()
	while at != null and at != editor:
		if at is Window:
			return true
		at = at.get_parent()
	return false


func _expect_card_shadow(box: StyleBoxFlat, what: String) -> void:
	expect_colour(box.shadow_color, CARD_SHADOW, "%s, shadow colour" % what, CARD_SHADOW_OPACITY)
	expect_eq(box.shadow_size, CARD_SHADOW_WIDTH, "%s, shadow width" % what)
	expect_eq(box.shadow_offset, CARD_SHADOW_SHIFT, "%s, shadow shift (right, down)" % what)


## The menus AC-26 is read from, each with a name for the messages: a PopupMenu with no overrides, the
## right-click menu of the code area, and the submenus of that menu.
func _menus() -> Array:
	var menus := []
	var bare := PopupMenu.new()
	root.add_child(bare)
	menus.append([bare, "A PopupMenu with no overrides"])

	var code := _code_input(_open_editor())
	if code == null:
		return menus
	var menu := code.get_menu()
	if menu == null:
		problem("The code area has no right-click menu.")
		return menus
	menus.append([menu, "The right-click menu of the code area"])
	_collect_submenus(menu, menus)
	return menus


func _collect_submenus(menu: PopupMenu, menus: Array) -> void:
	for index in menu.item_count:
		var submenu := menu.get_item_submenu_node(index)
		if submenu != null:
			menus.append([submenu, "The submenu \"%s\" of the code area's right-click menu" % menu.get_item_text(index)])
			_collect_submenus(submenu, menus)


## The texts of a menu's entries in order, a separator shown as "---", the entries of a submenu indented
## under the entry that opens it.
func _menu_entries(menu: PopupMenu, indent: String = "") -> Array[String]:
	var entries: Array[String] = []
	if menu == null:
		return entries
	for index in menu.item_count:
		entries.append(indent + ("---" if menu.is_item_separator(index) else menu.get_item_text(index)))
		var submenu := menu.get_item_submenu_node(index)
		if submenu != null:
			entries.append_array(_menu_entries(submenu, indent + "  "))
	return entries


## A scene that is not the code editor: only a PanelContainer holding a Label and a Button, no overrides.
func _bare_scene() -> Dictionary:
	var panel := PanelContainer.new()
	var label := Label.new()
	label.text = "Label"
	var button := Button.new()
	button.text = "Button"
	panel.add_child(label)
	panel.add_child(button)
	root.add_child(panel)
	return {"panel": panel, "label": label, "button": button}


## The texts of the labels, buttons and tabs under `node`, sorted. The code and the console output are
## not part of it.
func _texts_shown(node: Node) -> Array[String]:
	var texts: Array[String] = []
	_collect_texts(node, texts)
	texts.sort()
	return texts


func _collect_texts(node: Node, texts: Array[String]) -> void:
	if node is Control and not (node as Control).is_visible_in_tree():
		return
	if node is TabBar:
		for tab in (node as TabBar).tab_count:
			texts.append((node as TabBar).get_tab_title(tab))
	elif node is ItemList:
		# Spec 008: the Files panel lists its files as the rows of an ItemList (%FileList).
		for index in (node as ItemList).item_count:
			texts.append((node as ItemList).get_item_text(index))
	elif node is TextEdit or node is RichTextLabel or node is LineEdit:
		pass
	elif node is FoldableContainer:
		# Spec 007's sections: the title is always shown; what a folded section holds is not.
		if (node as FoldableContainer).title != "":
			texts.append((node as FoldableContainer).title)
		if (node as FoldableContainer).folded:
			return
	elif node is Control and "text" in node and str(node.get("text")) != "":
		texts.append(str(node.get("text")))
	# Children added by a control for its own use (scrollbars, popup menus) are not part of the scene.
	for child in node.get_children(false):
		_collect_texts(child, texts)


## The one label or button under `node` whose text is exactly `text`. Null, with the problem reported,
## if there is none or more than one.
func _the_control_showing(node: Node, text: String) -> Control:
	var found: Array[Control] = []
	_collect_controls_showing(node, text, found)
	if found.size() != 1:
		problem("Expected exactly one label or button showing \"%s\", found %d." % [text, found.size()])
		return null
	return found[0]


func _collect_controls_showing(node: Node, text: String, found: Array[Control]) -> void:
	if node is Control and not (node is TextEdit or node is RichTextLabel or node is LineEdit or node is TabBar):
		if "text" in node and str(node.get("text")) == text:
			found.append(node as Control)
	for child in node.get_children(false):
		_collect_controls_showing(child, text, found)


## Interface text: Inter at `weight` (REGULAR or SEMI_BOLD) and `size`, in `colour`.
func _expect_text_look(control: Control, weight: int, size: int, colour: String, what: String) -> void:
	_expect_inter(control.get_theme_font("font"), weight, what)
	expect_eq(control.get_theme_font_size("font_size"), size, "%s, font size" % what)
	expect_colour(control.get_theme_color("font_color"), colour, "%s, text colour" % what)


## The family rule of the spec's Contract: the name starts with `Inter` and is neither Inter Display nor
## Inter Variable. The weight is the one of the static file the font comes from.
func _expect_inter(font: Font, weight: int, what: String) -> void:
	if font == null:
		problem("%s: there is no font." % what)
		return
	var family := font.get_font_name()
	if not family.begins_with("Inter") or family.begins_with("Inter Display") or family.begins_with("Inter Variable"):
		problem("%s: expected the font Inter (not Inter Display, not Inter Variable), got \"%s\"." % [what, family])
	if font.get_font_weight() != weight:
		problem("%s: expected the %s weight (%d), got \"%s\" (%d)."
				% [what, _weight_name(weight), weight, font.get_font_style_name(), font.get_font_weight()])


## The family rule of the spec's Contract for the code font, in Regular.
func _expect_code_font(font: Font, what: String) -> void:
	if font == null:
		problem("%s: there is no font." % what)
		return
	if not CODE_FONT_FAMILIES.has(font.get_font_name()):
		problem("%s: expected the font JetBrains Mono (or JetBrains Mono NL), got \"%s\"." % [what, font.get_font_name()])
	if font.get_font_weight() != REGULAR:
		problem("%s: expected the Regular weight (%d), got \"%s\" (%d)."
				% [what, REGULAR, font.get_font_style_name(), font.get_font_weight()])


func _weight_name(weight: int) -> String:
	return "SemiBold" if weight == SEMI_BOLD else "Regular"


## One of the font files AC-7 names: it is there, and it is what its name says.
func _expect_font_file(path: String, weight: int) -> void:
	if not FileAccess.file_exists(path):
		problem("There is no %s." % path)
		return
	var font := open_font_file(path)
	if font == null:
		problem("%s cannot be opened as a font." % path)
		return
	if path == JETBRAINS_MONO_FILE:
		expect_eq(font.get_font_name(), "JetBrains Mono", "%s, font family" % path)
		expect_eq(font.get_font_weight(), weight, "%s, font weight" % path)
	elif path == JETBRAINS_MONO_NL_FILE:
		expect_eq(font.get_font_name(), "JetBrains Mono NL", "%s, font family" % path)
		expect_eq(font.get_font_weight(), weight, "%s, font weight" % path)
	else:
		_expect_inter(font, weight, path)
	expect(is_static_upright(font), "%s is not a static, upright font file (it is italic or a variable font)." % path)


func _expect_no_ligatures(font: Font, size: int, what: String) -> void:
	if font == null:
		problem("%s: there is no font." % what)
		return
	var joined := joined_pairs(font, size, OPERATOR_PAIRS)
	if not joined.is_empty():
		problem("%s, the font \"%s\" joins %s into one symbol each: font ligatures are on."
				% [what, font.get_font_name(), ", ".join(PackedStringArray(joined))])


func _expect_same_width(font: Font, size: int, what: String) -> void:
	if font == null:
		problem("%s: there is no font." % what)
		return
	var narrow := font.get_string_size("iiiiiiiiii", HORIZONTAL_ALIGNMENT_LEFT, -1, size).x
	var wide := font.get_string_size("mmmmmmmmmm", HORIZONTAL_ALIGNMENT_LEFT, -1, size).x
	if not is_equal_approx(narrow, wide):
		problem("%s, `iiiiiiiiii` is %s px wide and `mmmmmmmmmm` is %s px wide (font \"%s\", size %d): the characters do not all have the same width."
				% [what, narrow, wide, font.get_font_name(), size])


## The code editor holding the sample program plus the line `var n = 42` (AC-16).
func _code_with_highlighting_sample() -> CodeEdit:
	var code := _code_input(_open_editor())
	if code != null:
		code.text = HIGHLIGHTING_SAMPLE + "\nvar n = 42"
	return code


## The colour the editor gives the character at `line`, `column` (both counted from 0).
func _expect_code_colour(code: CodeEdit, line: int, column: int, expected: String, what: String) -> void:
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


func _expect_scrollbar_look(bar: ScrollBar, what: String) -> void:
	if bar == null:
		problem("%s: there is no scrollbar." % what)
		return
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
