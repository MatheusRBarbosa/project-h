extends "res://tests/godot/spec060_editor_and_sandbox.gd"
## Spec 061 - Children: a fifth of the people are children, who never work and only study at basic schools. The criterion
## about the game, AC-13 (Godot check, chance events off, D-171): on the starting City stage (100 people) the Modules
## panel's Population section shows children last among its variables, right after off_work, with the value 20; the
## sandbox's Population box shows the same row last, reachable by scrolling the box (scrolled to its end it shows children
## fully, its title unmoved); every box's size and row spacing are what they were before this spec (D-167, D-181); at
## 1152 x 648 with only Population unfolded the Modules card's narrowest width is still what it was, and with only Health,
## Security, Emergency or Education unfolded too; the card's scroll area keeps its scrollbar strip reserved (spec 058 A9);
## in the editor, code assistance after `Population.` offers children. "A long value still goes on its own line without
## widening the card" is spec 067's checks (LongValuesGameTests), which keep running unchanged.
##
## Built on the checks of specs 007, 011, 033 to 052, 058, 059, 060 and 067 (_boxes_sandbox, _the_boxes, _box, _scroll_of,
## _rows_container_of, _name_label, _labels_in, _encloses, _expect_g3a, _expect_box_heights, _expect_row_separation,
## _panel_showing, _section, _section_value, _unfold, _drag_divider, _card_width, _expect_no_sideways_scroll,
## _expect_reserved_scrollbar, _fit_settle, open_city_stage, use_own_save_folder), read exactly as there.
##
## The narrowest widths: the spec gives Population 174 and Health 206, measured on the game before the data loss. As specs
## 059 and 060 did, the checks keep the widths of the game as rebuilt (Population 165, Health 197, Security 204, Emergency
## 220, Education 275, spec 060's NARROWEST_KEPT and NARROWEST_EDUCATION); children (8 characters) is shorter than
## employment_rate (15), so Population's stays 165. Checked with this script on a prototype of this spec (2026-12-09).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec061_children.gd

## F1: Population's variables, children right after off_work.
const CHILDREN_VARIABLES: Array[String] = ["count", "growth", "happiness", "employment_rate", "needs", "next_need_at",
		"off_work", "children"]

## AC-13: the City stage's starting city has 100 people, so children reads 20.
const STAGE_PEOPLE := 100
const STAGE_CHILDREN := "20"

## AC-13: with only one of these unfolded, the width is what it was before this spec (the rebuilt game's, see above).
const NARROWEST_BEFORE_061 := {"Population": 165.0, "Health": 197.0, "Security": 204.0, "Emergency": 220.0, "Education": 275.0}

const CHILDREN_CHECKS: Array[String] = [
	"AC13_on_the_starting_City_stage_the_Population_section_lists_children_last_right_after_off_work_with_20",
	"AC13_at_1920_by_1080_the_Population_box_shows_children_last_and_scrolled_to_its_end_children_fully",
	"AC13_at_1152_by_648_the_Population_box_shows_children_last_and_scrolled_to_its_end_children_fully",
	"AC13_at_1920_by_1080_all_twenty_boxes_keep_their_size_and_place",
	"AC13_at_1152_by_648_all_twenty_boxes_keep_their_size_and_place",
	"AC13_at_1920_by_1080_every_box_is_about_198_units_tall_as_before",
	"AC13_at_1152_by_648_every_box_is_about_198_units_tall_as_before",
	"AC13_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before",
	"AC13_at_1152_by_648_every_boxs_rows_are_2_apart_as_before",
	"AC13_at_1152_by_648_with_only_Population_unfolded_the_cards_narrowest_width_is_still_165",
	"AC13_at_1152_by_648_with_only_Health_unfolded_the_cards_narrowest_width_is_still_197",
	"AC13_at_1152_by_648_with_only_Security_unfolded_the_cards_narrowest_width_is_still_204",
	"AC13_at_1152_by_648_with_only_Emergency_unfolded_the_cards_narrowest_width_is_still_220",
	"AC13_at_1152_by_648_with_only_Education_unfolded_the_cards_narrowest_width_is_still_275",
	"AC13_at_1152_by_648_the_Modules_cards_scroll_area_still_reserves_its_vertical_scrollbar",
	"AC13_in_the_editor_code_assistance_after_Population_dot_offers_children",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in CHILDREN_CHECKS:
		_problems = PackedStringArray()
		print("##BEGIN|%s" % check)
		await call(check)
		_report(check)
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


# --- AC-13: the Modules panel on the City stage ---------------------------------------------------------

## F1: on the starting City stage (100 people), Population's variables in tree order end with off_work then children, and
## the value next to children is 20 (a fifth of 100, read live).
func AC13_on_the_starting_City_stage_the_Population_section_lists_children_last_right_after_off_work_with_20() -> void:
	var stage := open_city_stage()
	if stage == null:
		return
	var city := stage.get_node_or_null("%City")
	if city == null:
		problem("The City stage has no node with the scene-unique name City.")
		return
	expect_eq(city.get("PopulationCount"), STAGE_PEOPLE, "Setup: %City.PopulationCount of the City stage on launch")
	var panel := _stage_modules_panel(stage)
	if panel == null:
		return
	if not panel.has_method("Refresh"):
		problem("%ModulesPanel has no method Refresh().")
		return
	var section := _section(panel, "Population")
	if section == null:
		return
	_unfold(section)
	panel.call("Refresh")
	await process_frame
	section.notification(Container.NOTIFICATION_SORT_CHILDREN)
	var names: Array[String] = []
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and CHILDREN_VARIABLES.has(label.text):
			names.append(label.text)
	expect_eq(names, CHILDREN_VARIABLES, "City stage, Modules panel, Population: its variables in tree order (F1)")
	expect_eq(_section_value(section, "children"), STAGE_CHILDREN, "City stage, Modules panel, Population: the value next to children on launch")


## %ModulesPanel of the City stage's code editor. Null, with the problem reported, when it is missing.
func _stage_modules_panel(stage: Node) -> Node:
	var window := stage.get_node_or_null("%CodeEditorWindow")
	if window == null:
		problem("The City stage has no node with the scene-unique name CodeEditorWindow.")
		return null
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
		return null
	var panel := editor.get_node_or_null("%ModulesPanel")
	if panel == null:
		problem("The code editor has no node with the scene-unique name ModulesPanel.")
	return panel


# --- AC-13: the sandbox's Population box -----------------------------------------------------------------

func AC13_at_1920_by_1080_the_Population_box_shows_children_last_and_scrolled_to_its_end_children_fully() -> void:
	await _expect_children_row(BIG)


func AC13_at_1152_by_648_the_Population_box_shows_children_last_and_scrolled_to_its_end_children_fully() -> void:
	await _expect_children_row(SMALL)


## D-167: the rows in the box's one scroll area, in F1's order; scrolled to its end, children with its value is fully
## inside the scroll area, the title staying at the top inside the box.
func _expect_children_row(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "Population")
	if box == null:
		return
	var what := "In a %d x %d window, the Population box" % [window.x, window.y]
	var shown: Array[String] = []
	for label in _labels_in(box).slice(1):
		if CHILDREN_VARIABLES.has(label.text):
			shown.append(label.text)
	expect_eq(shown, CHILDREN_VARIABLES, "%s: its rows in tree order" % what)
	var scroll := _scroll_of(box, what)
	if scroll == null or _rows_container_of(box, what) == null:
		return
	var title := _labels_in(box)[0]
	var title_top := title.get_global_rect().position.y
	scroll.scroll_vertical = int(scroll.get_v_scroll_bar().max_value)
	await _fit_settle()
	var label := _name_label(box, "children", what)
	if label == null:
		return
	var row := label.get_parent() as Control
	var area := scroll.get_global_rect()
	expect(_encloses(area, row.get_global_rect()), "%s scrolled to its end: the row children with its value (%s) is not fully inside the scroll area (%s)." % [what, row.get_global_rect(), area])
	_expect_near(title.get_global_rect().position.y, title_top, "%s scrolled to its end: the title's top (it stays at the top)" % what)
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s scrolled to its end: the title is no longer inside the box." % what)


func AC13_at_1920_by_1080_all_twenty_boxes_keep_their_size_and_place() -> void:
	await _expect_g3a(BIG)


func AC13_at_1152_by_648_all_twenty_boxes_keep_their_size_and_place() -> void:
	await _expect_g3a(SMALL)


func AC13_at_1920_by_1080_every_box_is_about_198_units_tall_as_before() -> void:
	await _expect_box_heights(BIG)


func AC13_at_1152_by_648_every_box_is_about_198_units_tall_as_before() -> void:
	await _expect_box_heights(SMALL)


func AC13_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before() -> void:
	await _expect_row_separation(BIG)


func AC13_at_1152_by_648_every_boxs_rows_are_2_apart_as_before() -> void:
	await _expect_row_separation(SMALL)


# --- AC-13: the Modules card's narrowest width ----------------------------------------------------------

func AC13_at_1152_by_648_with_only_Population_unfolded_the_cards_narrowest_width_is_still_165() -> void:
	await _expect_width_before_061("Population")


func AC13_at_1152_by_648_with_only_Health_unfolded_the_cards_narrowest_width_is_still_197() -> void:
	await _expect_width_before_061("Health")


func AC13_at_1152_by_648_with_only_Security_unfolded_the_cards_narrowest_width_is_still_204() -> void:
	await _expect_width_before_061("Security")


func AC13_at_1152_by_648_with_only_Emergency_unfolded_the_cards_narrowest_width_is_still_220() -> void:
	await _expect_width_before_061("Emergency")


func AC13_at_1152_by_648_with_only_Education_unfolded_the_cards_narrowest_width_is_still_275() -> void:
	await _expect_width_before_061("Education")


func _expect_width_before_061(module: String) -> void:
	var modules: Array[String] = [module]
	var panel := await _panel_showing(SMALL, modules)
	if panel == null:
		return
	await _drag_divider(panel, FAR_RIGHT)
	var what := "In a 1152 x 648 window with only %s unfolded, the card dragged to its narrowest" % module
	_expect_near(_card_width(panel), NARROWEST_BEFORE_061[module], "%s: its width (AC-13: as before this spec)" % what, UNIT)
	_expect_no_sideways_scroll(panel, what)


## Spec 058 A9, kept: "the card's scroll area keeps its scrollbar strip reserved".
func AC13_at_1152_by_648_the_Modules_cards_scroll_area_still_reserves_its_vertical_scrollbar() -> void:
	await _expect_reserved_scrollbar(SMALL)


# --- AC-13: code assistance in the editor ---------------------------------------------------------------

## F1: "code assistance follow[s] CityModules.All": with `import Population` and the caret after `Population.`, the list
## opened as Ctrl+Space does (spec 009) holds children among exactly Population's 8 members.
func AC13_in_the_editor_code_assistance_after_Population_dot_offers_children() -> void:
	if not ResourceLoader.exists(CODE_EDITOR_SCENE):
		problem("%s does not exist." % CODE_EDITOR_SCENE)
		return
	var editor := (load(CODE_EDITOR_SCENE) as PackedScene).instantiate() as Control
	if editor == null:
		problem("The root of %s is not a Control." % CODE_EDITOR_SCENE)
		return
	use_own_save_folder(editor)
	root.add_child(editor)
	await process_frame
	var code := editor.get_node_or_null("%CodeInput") as CodeEdit
	if code == null:
		problem("The code editor has no CodeEdit with the scene-unique name CodeInput.")
		return
	code.text = "import Population\nPopulation."
	code.set_caret_line(1)
	code.set_caret_column("Population.".length())
	code.request_code_completion(true)
	var entries: Array[String] = []
	for option: Dictionary in code.get_code_completion_options():
		entries.append(option["display_text"])
	entries.sort()
	var expected: Array[String] = []
	expected.assign(CHILDREN_VARIABLES)
	expected.sort()
	expect_eq(entries, expected, "Entries for `import Population / Population.` (sorted)")
