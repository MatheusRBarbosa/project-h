extends "res://tests/godot/checks.gd"
## Spec 012 - Game clock: Month Year, speed and pause. The clock bar in the sandbox.
##
## [Scriptable]: AC-10 to AC-16. [Look, values Scriptable]: the values of AC-17 that need no layout (styles, fonts,
## colours). A check passing means the value is right, not that the screen looks right.
## What needs the bar laid out or real time to pass (AC-17's button size, AC-18's placement and steady width, AC-19's
## clock running on its own, AC-16 with real mouse clicks) is in spec012_clock_live.gd, which lets frames pass.
## AC-22's review points a file search can see are in GameClockBarFilesTests (no Godot).
##
## As the spec says, checks cannot wait, so:
## - every check builds its own copy of the sandbox (open_sandbox in checks.gd);
## - "press a button" is emitting its `pressed` signal;
## - the passing of real time is %ClockBar.Advance(seconds), what the bar does every frame. These checks never let a
##   frame pass, so the bar's own per-frame time does not mix in.
##
## The bar's names are tried on the sandbox root first, then through %ClockBar (the bar may be a scene of its own).
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec012_clock_bar.gd

const TEXT := "#1D1D1F"
const SECONDARY_TEXT := "#6E6E73"
const LINE_NUMBER := "#8E8E93"
const SURFACE := "#FFFFFF"
const TAB_FILL := "#E8E8ED"
const HAIRLINE := "#D2D2D7"
const CARD_RADIUS := 10
const CARD_SHADOW := "#000000"
const CARD_SHADOW_OPACITY := 0.12
const CARD_SHADOW_WIDTH := 3
const CARD_SHADOW_SHIFT := Vector2(0, 1)
const BUTTON_RADIUS := 6
const DATE_SIZE := 14
const SPEED_SIZE := 13
const REGULAR := 400
const SEMI_BOLD := 600

const TIMES := "×"
const BUTTONS: Array[String] = ["SlowDownButton", "PauseButton", "SpeedUpButton"]
## AC-10: the five parts of the bar, in left-to-right tree order.
const PARTS: Array[String] = ["DateLabel", "SlowDownButton", "PauseButton", "SpeedUpButton", "SpeedLabel"]
## The UI folders of earlier specs; the bar's folder must be another one (AC-22).
const TAKEN_UI_FOLDERS: Array[String] = ["res://UI", "res://UI/CodeEditor", "res://UI/ModulesPanel", "res://UI/Theme",
		"res://UI/ModuleBoxes", "res://UI/EditorWindow"]


# --- AC-10: the bar ------------------------------------------------------------------------------

func AC10_ClockBar_is_a_scene_unique_Control_of_the_sandbox_with_an_Advance_method() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	if bar == null:
		return
	expect(bar.has_method("Advance"), "%ClockBar's script has no method Advance(realSeconds).")


func AC10_the_five_parts_are_labels_and_buttons_inside_ClockBar_in_left_to_right_tree_order() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	if bar == null:
		return
	var previous: Node = null
	for part: String in PARTS:
		var node := _part(sandbox, part)
		if node == null:
			continue
		var wanted := "Label" if part.ends_with("Label") else "Button"
		expect(node.is_class(wanted), "%%%s is a %s, not a %s." % [part, node.get_class(), wanted])
		expect(bar.is_ancestor_of(node), "%%%s is not inside %%ClockBar." % part)
		if previous != null:
			expect(node.is_greater_than(previous), "%%%s does not come after %%%s in the tree (expected the order %s)."
					% [part, previous.name, ", ".join(PARTS)])
		previous = node


func AC10_at_launch_the_date_is_January_2100_the_speed_1x_and_the_three_buttons_are_enabled() -> void:
	var sandbox := open_sandbox()
	if _bar(sandbox) == null:
		return
	expect_eq(_date(sandbox), "January 2100", "%DateLabel at launch")
	expect_eq(_speed(sandbox), "1" + TIMES, "%SpeedLabel at launch")
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button != null:
			expect(not button.disabled, "%%%s is disabled at launch." % name)


## AC-10, U2: "Each button has an empty text and a non-null icon" (the icon is the button's own `icon`, a Texture2D).
func AC10_each_button_has_no_text_and_an_icon_texture() -> void:
	var sandbox := open_sandbox()
	if _bar(sandbox) == null:
		return
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button == null:
			continue
		expect_eq(button.text, "", "%%%s's text" % name)
		expect(button.icon != null, "%%%s has no icon (its `icon` is null)." % name)
		if button.icon != null:
			expect(button.icon is Texture2D, "%%%s's icon is a %s, not a Texture2D." % [name, button.icon.get_class()])


## AC-10, U2: "In the scene files (the sandbox's and the bar's, as saved), DateLabel and SpeedLabel have no text of their
## own". Read from the saved scenes: the sandbox's, and every scene instanced in it (the bar's among them), without
## running any script.
func AC10_U2_the_saved_scenes_give_DateLabel_and_SpeedLabel_no_text() -> void:
	var sandbox := open_sandbox()
	if _bar(sandbox) == null:
		return
	var scene := load(SANDBOX_SCENE) as PackedScene
	if scene == null:
		problem("%s could not be loaded as a scene." % SANDBOX_SCENE)
		return
	var seen := {}
	_expect_no_saved_label_text(scene, seen)


# --- AC-11: time moves the date ------------------------------------------------------------------

func AC11_ten_seconds_give_February_2100_and_115_more_January_2101() -> void:
	var sandbox := open_sandbox()
	if not _advance(sandbox, 10.0):
		return
	expect_eq(_date(sandbox), "February 2100", "%DateLabel after %ClockBar.Advance(10)")
	_advance(sandbox, 115.0)
	expect_eq(_date(sandbox), "January 2101", "%DateLabel after a further %ClockBar.Advance(115)")


# --- AC-12: speed buttons ------------------------------------------------------------------------

func AC12_speed_up_twice_gives_4x_disables_speed_up_and_a_month_lasts_2_5_seconds() -> void:
	var sandbox := open_sandbox()
	var slow := _button(sandbox, "SlowDownButton")
	var fast := _button(sandbox, "SpeedUpButton")
	if slow == null or fast == null or _bar(sandbox) == null:
		return
	_press(fast)
	expect_eq(_speed(sandbox), "2" + TIMES, "%SpeedLabel after pressing %SpeedUpButton once")
	expect(not fast.disabled and not slow.disabled, "At 2x both speed buttons should be enabled (slow down disabled: %s, speed up disabled: %s)."
			% [slow.disabled, fast.disabled])
	_press(fast)
	expect_eq(_speed(sandbox), "4" + TIMES, "%SpeedLabel after pressing %SpeedUpButton twice")
	expect(fast.disabled, "At 4x %SpeedUpButton is enabled.")
	expect(not slow.disabled, "At 4x %SlowDownButton is disabled.")
	_advance(sandbox, 2.5)
	expect_eq(_date(sandbox), "February 2100", "%DateLabel after %ClockBar.Advance(2.5) at 4x")


func AC12_slow_down_three_times_from_4x_gives_half_disables_slow_down_and_a_month_lasts_20_seconds() -> void:
	var sandbox := open_sandbox()
	var slow := _button(sandbox, "SlowDownButton")
	var fast := _button(sandbox, "SpeedUpButton")
	if slow == null or fast == null or _bar(sandbox) == null:
		return
	_press(fast)
	_press(fast)
	_press(slow)
	_press(slow)
	expect_eq(_speed(sandbox), "1" + TIMES, "%SpeedLabel back at 1x")
	expect(not fast.disabled and not slow.disabled, "At 1x both speed buttons should be enabled (slow down disabled: %s, speed up disabled: %s)."
			% [slow.disabled, fast.disabled])
	_press(slow)
	expect_eq(_speed(sandbox), "0.5" + TIMES, "%SpeedLabel after pressing %SlowDownButton three times from 4x")
	expect(slow.disabled, "At 0.5x %SlowDownButton is enabled.")
	expect(not fast.disabled, "At 0.5x %SpeedUpButton is disabled.")
	_advance(sandbox, 19.0)
	expect_eq(_date(sandbox), "January 2100", "%DateLabel after %ClockBar.Advance(19) at 0.5x")
	_advance(sandbox, 2.0)
	expect_eq(_date(sandbox), "February 2100", "%DateLabel after a further %ClockBar.Advance(2) at 0.5x")


## T5/U4: pressing a speed button at its end of the range changes nothing.
func AC12_U4_pressing_a_speed_button_at_its_end_of_the_range_changes_nothing() -> void:
	var sandbox := open_sandbox()
	var slow := _button(sandbox, "SlowDownButton")
	var fast := _button(sandbox, "SpeedUpButton")
	if slow == null or fast == null or _bar(sandbox) == null:
		return
	for _press_count in 4:
		_press(fast)
	expect_eq(_speed(sandbox), "4" + TIMES, "%SpeedLabel after pressing %SpeedUpButton four times")
	for _press_count in 5:
		_press(slow)
	expect_eq(_speed(sandbox), "0.5" + TIMES, "%SpeedLabel after pressing %SlowDownButton five times from 4x")
	expect(slow.disabled and not fast.disabled, "At 0.5x expected slow down disabled and speed up enabled (slow down disabled: %s, speed up disabled: %s)."
			% [slow.disabled, fast.disabled])


# --- AC-13: pause button -------------------------------------------------------------------------

func AC13_pause_stops_the_date_speed_can_change_while_paused_and_play_resumes() -> void:
	var sandbox := open_sandbox()
	var pause := _button(sandbox, "PauseButton")
	var fast := _button(sandbox, "SpeedUpButton")
	if pause == null or fast == null or _bar(sandbox) == null:
		return
	_press(pause)
	_advance(sandbox, 100.0)
	expect_eq(_date(sandbox), "January 2100", "%DateLabel after pressing %PauseButton and %ClockBar.Advance(100)")
	_press(fast)
	expect_eq(_speed(sandbox), "2" + TIMES, "%SpeedLabel after pressing %SpeedUpButton while paused")
	_advance(sandbox, 100.0)
	expect_eq(_date(sandbox), "January 2100", "%DateLabel after a further %ClockBar.Advance(100), still paused at 2x")
	_press(pause)
	_advance(sandbox, 5.0)
	expect_eq(_date(sandbox), "February 2100", "%DateLabel after pressing %PauseButton again and %ClockBar.Advance(5) at 2x")


## AC-13, U2/U4: the pause icon is noted; pressing %PauseButton makes its `icon` a different, non-null texture (play);
## pressing it again (with a speed change in between, as AC-13 does) brings back the noted pause icon.
func AC13_the_pause_button_icon_swaps_to_play_and_back() -> void:
	var sandbox := open_sandbox()
	var pause := _button(sandbox, "PauseButton")
	var fast := _button(sandbox, "SpeedUpButton")
	if pause == null or fast == null or _bar(sandbox) == null:
		return
	var pause_icon := pause.icon
	if pause_icon == null:
		problem("%PauseButton has no icon while the clock runs (its `icon` is null).")
		return
	_press(pause)
	var play_icon := pause.icon
	expect(play_icon != null, "After pressing %PauseButton its icon is null; expected the play texture.")
	expect(play_icon != pause_icon, "After pressing %%PauseButton its icon is still the pause texture (%s); expected a different texture." % pause_icon)
	_press(fast)
	expect(pause.icon == play_icon, "Pressing %%SpeedUpButton while paused changed %%PauseButton's icon (from %s to %s)." % [play_icon, pause.icon])
	_press(pause)
	expect(pause.icon == pause_icon, "After pressing %%PauseButton again its icon is %s, not the pause texture it had at launch (%s)." % [pause.icon, pause_icon])


# --- AC-14: speed and pause touch only the clock -------------------------------------------------

func AC14_the_buttons_never_change_the_time_scale_or_pause_the_scene_tree() -> void:
	var sandbox := open_sandbox()
	var slow := _button(sandbox, "SlowDownButton")
	var pause := _button(sandbox, "PauseButton")
	var fast := _button(sandbox, "SpeedUpButton")
	if slow == null or pause == null or fast == null:
		return
	_press(fast)
	_press(fast)
	_expect_godot_time_untouched("after pressing %SpeedUpButton twice")
	_press(slow)
	_press(slow)
	_press(slow)
	_expect_godot_time_untouched("after pressing %SlowDownButton three times")
	_press(pause)
	_expect_godot_time_untouched("after pressing %PauseButton")
	expect_eq(_speed(sandbox), "0.5" + TIMES, "%SpeedLabel after the presses")


# --- AC-15: removed by spec 016 ------------------------------------------------------------------
# Spec 016 ("Changes to earlier specs"): spec 012 AC-15 ("only time passes") no longer holds, a month changes the city.
# Its date part (a year of Advance gives January 2101) is AC-11's check; what a month does to the city is spec 016's.


# --- AC-16: the buttons never take focus ---------------------------------------------------------

func AC16_the_three_buttons_have_focus_mode_None() -> void:
	var sandbox := open_sandbox()
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button != null:
			expect(button.focus_mode == Control.FOCUS_NONE, "%%%s's focus_mode is %d, not None." % [name, button.focus_mode])


func AC16_pressing_each_button_leaves_the_focus_in_the_code_area() -> void:
	var sandbox := open_sandbox()
	var code := _code_input(sandbox)
	if code == null:
		return
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button == null:
			continue
		code.grab_focus()
		_press(button)
		expect(code.has_focus(), "After pressing %%%s, %%CodeInput no longer has focus (it is on %s)." % [name, root.gui_get_focus_owner()])


## U4: "They have no keyboard shortcut."
func AC16_U4_the_three_buttons_have_no_keyboard_shortcut() -> void:
	var sandbox := open_sandbox()
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button != null:
			expect(button.shortcut == null, "%%%s has a keyboard shortcut (%s)." % [name, button.shortcut])


# --- AC-17: look values (how it looks on screen is a person's check) -----------------------------

func AC17_the_bar_is_a_white_card_with_10px_corners_and_the_card_shadow() -> void:
	var sandbox := open_sandbox()
	var bar := _bar(sandbox)
	if bar == null:
		return
	var card := _card_of(bar)
	if card == null:
		return
	var what := "The clock bar's card (%s)" % (bar.get_path_to(card) if card != bar else "%ClockBar")
	var style := flat_box(card, "panel", what)
	if style == null:
		return
	expect_fill(style, SURFACE, what)
	expect_corner_radius(style, CARD_RADIUS, what)
	expect_colour(style.shadow_color, CARD_SHADOW, "%s, shadow colour" % what, CARD_SHADOW_OPACITY)
	expect_eq(style.shadow_size, CARD_SHADOW_WIDTH, "%s, shadow width" % what)
	expect_eq(style.shadow_offset, CARD_SHADOW_SHIFT, "%s, shadow shift (right, down)" % what)


func AC17_the_date_is_inter_semibold_14_in_the_text_colour_centred() -> void:
	var label := _label(open_sandbox(), "DateLabel")
	if label == null:
		return
	_expect_inter(_font_of(label), SEMI_BOLD, "%DateLabel")
	expect_eq(_font_size_of(label), DATE_SIZE, "%DateLabel, font size")
	expect_colour(_text_colour(label), TEXT, "%DateLabel, text colour")
	expect(label.horizontal_alignment == HORIZONTAL_ALIGNMENT_CENTER, "%DateLabel is not centred horizontally.")


func AC17_the_speed_is_inter_regular_13_in_the_secondary_text_colour_centred() -> void:
	var label := _label(open_sandbox(), "SpeedLabel")
	if label == null:
		return
	_expect_inter(_font_of(label), REGULAR, "%SpeedLabel")
	expect_eq(_font_size_of(label), SPEED_SIZE, "%SpeedLabel, font size")
	expect_colour(_text_colour(label), SECONDARY_TEXT, "%SpeedLabel, text colour")
	expect(label.horizontal_alignment == HORIZONTAL_ALIGNMENT_CENTER, "%SpeedLabel is not centred horizontally.")


func AC17_each_button_draws_nothing_normally_and_no_focus_outline() -> void:
	var sandbox := open_sandbox()
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button == null:
			continue
		expect(draws_nothing(button.get_theme_stylebox("normal")), "%%%s draws a box when not under the mouse (normal style)." % name)
		expect(draws_nothing(button.get_theme_stylebox("focus")), "%%%s draws a focus box." % name)


func AC17_under_the_mouse_each_button_has_the_tab_fill_with_6px_corners() -> void:
	var sandbox := open_sandbox()
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button == null:
			continue
		var what := "%%%s under the mouse" % name
		var box := flat_box(button, "hover", what)
		if box != null:
			expect_fill(box, TAB_FILL, what)
			expect_corner_radius(box, BUTTON_RADIUS, what)
			expect_no_border(box, what)


func AC17_held_down_each_button_has_the_hairline_fill_with_6px_corners() -> void:
	var sandbox := open_sandbox()
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button == null:
			continue
		var what := "%%%s held down" % name
		var box := flat_box(button, "pressed", what)
		if box != null:
			expect_fill(box, HAIRLINE, what)
			expect_corner_radius(box, BUTTON_RADIUS, what)
			expect_no_border(box, what)


## "held down a Hairline box": a button held down with the mouse over it draws its `hover_pressed` style, not
## `pressed`, so that style is the Hairline box too (added in verify).
func AC17_held_down_under_the_mouse_each_button_has_the_hairline_fill_with_6px_corners() -> void:
	var sandbox := open_sandbox()
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button == null:
			continue
		var what := "%%%s held down under the mouse (hover_pressed)" % name
		var box := flat_box(button, "hover_pressed", what)
		if box != null:
			expect_fill(box, HAIRLINE, what)
			expect_corner_radius(box, BUTTON_RADIUS, what)
			expect_no_border(box, what)


## "a disabled button shows no hover or pressed fill": a disabled Button draws its disabled style in every state.
func AC17_a_disabled_button_draws_no_fill() -> void:
	var sandbox := open_sandbox()
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button != null:
			expect(draws_nothing(button.get_theme_stylebox("disabled")), "%%%s draws a box when disabled (disabled style)." % name)


func AC17_icons_are_in_the_text_colour_and_the_line_number_colour_when_disabled() -> void:
	var sandbox := open_sandbox()
	for name: String in BUTTONS:
		var button := _button(sandbox, name)
		if button == null:
			continue
		for item: String in ["icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color"]:
			expect_colour(button.get_theme_color(item), TEXT, "%%%s, %s" % [name, item])
		expect_colour(button.get_theme_color("icon_disabled_color"), LINE_NUMBER, "%%%s, icon_disabled_color" % name)


# --- AC-22: structure ----------------------------------------------------------------------------

func AC22_the_bar_is_a_UI_component_in_a_folder_of_its_own() -> void:
	var bar := _bar(open_sandbox())
	if bar == null:
		return
	var path := bar.scene_file_path
	if path == "":
		var script := bar.get_script() as Script
		path = script.resource_path if script != null else ""
	if path == "":
		problem("%ClockBar is neither an instance of a scene nor has a script: it is not a UI component.")
		return
	var folder := path.get_base_dir()
	expect(folder.begins_with("res://UI/") and not folder in TAKEN_UI_FOLDERS,
			"%%ClockBar comes from %s: expected a folder of its own under res://UI/ (for example res://UI/ClockBar/)." % path)


# --- Helpers -------------------------------------------------------------------------------------

## %ClockBar of the sandbox, a Control. Null, with the problem reported, if it is missing.
func _bar(sandbox: Node) -> Control:
	if sandbox == null:
		return null
	var node := sandbox.get_node_or_null("%ClockBar")
	if node == null:
		problem("The sandbox has no node with the scene-unique name ClockBar.")
		return null
	if not node is Control:
		problem("%%ClockBar is a %s, not a Control." % node.get_class())
		return null
	return node as Control


## A part of the bar by its scene-unique name: from the sandbox root first, then through %ClockBar.
func _part(sandbox: Node, node_name: String) -> Node:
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


func _button(sandbox: Node, node_name: String) -> Button:
	var node := _part(sandbox, node_name)
	if node != null and not node is Button:
		problem("%%%s is a %s, not a Button." % [node_name, node.get_class()])
		return null
	return node as Button


func _label(sandbox: Node, node_name: String) -> Label:
	var node := _part(sandbox, node_name)
	if node != null and not node is Label:
		problem("%%%s is a %s, not a Label." % [node_name, node.get_class()])
		return null
	return node as Label


func _date(sandbox: Node) -> String:
	var label := _label(sandbox, "DateLabel")
	return label.text if label != null else "(no %DateLabel)"


func _speed(sandbox: Node) -> String:
	var label := _label(sandbox, "SpeedLabel")
	return label.text if label != null else "(no %SpeedLabel)"


## "Press a button": emit its `pressed` signal.
func _press(button: Button) -> void:
	if button != null:
		button.pressed.emit()


## "The passing of real time": %ClockBar.Advance(seconds). False, with the problem reported, if it cannot be called.
func _advance(sandbox: Node, seconds: float) -> bool:
	var bar := _bar(sandbox)
	if bar == null:
		return false
	if not bar.has_method("Advance"):
		problem("%ClockBar has no method Advance(realSeconds).")
		return false
	bar.call("Advance", seconds)
	return true


## Reports every node named DateLabel or SpeedLabel that a saved scene gives a non-empty `text`, in `scene` and in every
## scene instanced in it. `seen` holds the scene paths already read.
func _expect_no_saved_label_text(scene: PackedScene, seen: Dictionary) -> void:
	if scene == null or seen.has(scene.resource_path):
		return
	seen[scene.resource_path] = true
	var state := scene.get_state()
	for index in state.get_node_count():
		var node_name := str(state.get_node_name(index))
		if node_name == "DateLabel" or node_name == "SpeedLabel":
			for property in state.get_node_property_count(index):
				if str(state.get_node_property_name(index, property)) == "text":
					var value: Variant = state.get_node_property_value(index, property)
					if str(value) != "":
						problem("%s saves the text \"%s\" on %s (%s); the text must come from the clock when the bar starts."
								% [scene.resource_path, value, node_name, state.get_node_path(index)])
		var instanced := state.get_node_instance(index)
		if instanced != null:
			_expect_no_saved_label_text(instanced, seen)


func _expect_godot_time_untouched(when: String) -> void:
	expect(is_equal_approx(Engine.time_scale, 1.0), "Engine.time_scale is %s %s; only the clock may follow the speed." % [Engine.time_scale, when])
	expect(not paused, "The scene tree is paused %s; only the clock may pause." % when)


## Every exported property of a node (a script variable shown in the editor), by name.
func _exported_values(node: Node) -> Dictionary:
	var values := {}
	for property: Dictionary in node.get_property_list():
		var usage: int = property["usage"]
		if usage & PROPERTY_USAGE_SCRIPT_VARIABLE and usage & PROPERTY_USAGE_EDITOR:
			values[property["name"]] = node.get(property["name"])
	return values


func _code_input(sandbox: Node) -> CodeEdit:
	var editor := sandbox_editor(sandbox)
	if editor == null:
		return null
	var node := editor.get_node_or_null("%CodeInput")
	if node == null or not node is CodeEdit:
		problem("%CodeEditor has no CodeEdit with the scene-unique name CodeInput.")
		return null
	return node as CodeEdit


## The control that draws the bar's card: %ClockBar itself when it is a panel, else the first panel inside it.
func _card_of(bar: Control) -> Control:
	if bar is Panel or bar is PanelContainer:
		return bar
	for node in bar.find_children("*", "", true, false):
		if node is Panel or node is PanelContainer:
			return node as Control
	problem("%ClockBar is not a panel and holds no panel (Panel or PanelContainer) to draw its card.")
	return null


## The font a label draws with: its label settings' font when it has one, else the theme's.
func _font_of(label: Label) -> Font:
	if label.label_settings != null and label.label_settings.font != null:
		return label.label_settings.font
	return label.get_theme_font("font")


func _font_size_of(label: Label) -> int:
	if label.label_settings != null:
		return label.label_settings.font_size
	return label.get_theme_font_size("font_size")


## The colour a label's text is drawn in: its font colour (from its label settings when it has them), tinted by its
## own modulation.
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
