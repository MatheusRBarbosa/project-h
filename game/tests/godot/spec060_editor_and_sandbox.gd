extends "res://tests/godot/spec059_service_budgets.gd"
## Spec 060 - Research centre: the criterion about the editor and the sandbox, AC-12 (Godot check, chance events off, D-171):
## the Modules panel's Education section shows research_centres, research_cost and research_bonus last among its variables,
## with a new city's values (0, 6000, 0), and build_research_centre(x?, z?) and remove_research_centre() last among its
## methods, each whole (no "..."); the sandbox's Education box shows the three readings after budget_bonus, reachable by
## scrolling the box (scrolled to its end it shows research_bonus fully, its title unmoved); every box's size and row spacing
## are what they were before this spec; at 1152 x 648 with only Education unfolded the Modules card's narrowest width is the
## one measured at this RED (at least 259) and shows build_research_centre(x?, z?) whole; with only Population, Health,
## Security or Emergency unfolded it is what it was; the card's scroll area keeps its scrollbar strip reserved (spec 058 A9).
## "A long value still goes on its own line without widening the card" is spec 067's checks, which still run unchanged.
##
## Built on the checks of specs 007, 011, 033 to 052, 058, 059 and 067 (_boxes_sandbox, _the_boxes, _box, _scroll_of,
## _rows_container_of, _name_label, _labels_in, _encloses, _expect_g3a, _expect_box_heights, _expect_row_separation,
## _panel_showing, _section, _section_value, _drag_divider, _card_width, _expect_no_sideways_scroll, _expect_in_full,
## _expect_reserved_scrollbar, _fit_settle), read exactly as there.
##
## The Modules card's narrowest width with only Education unfolded: the spec gives "at least 259, measured at RED". Measured
## with this script on a prototype of this spec built on commit e5e4e98 (the rebuilt game), 2026-12-08: 275 (259 before). The other four sections keep spec 059's widths as measured on the rebuilt game (Population 165,
## Health 197, Security 204, Emergency 220; the spec's 174 and 206 came from the game before the data loss).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec060_editor_and_sandbox.gd

## C2: Education's variables, as this spec lists them.
const RESEARCH_VARIABLES: Array[String] = ["education_level", "uneducated", "basic_educated", "middle_educated",
		"advanced_educated", "capacity", "building_count", "staff_count", "graduates", "operational_cost", "happiness_bonus",
		"budget", "budget_bonus", "research_centres", "research_cost", "research_bonus"]

## C2: the new readings and a new city's values (A3).
const RESEARCH_ROWS := {"research_centres": "0", "research_cost": "6000", "research_bonus": "0"}

## C2: Education's methods as the panel shows them, the two new ones last.
const RESEARCH_METHODS: Array[String] = ["build_school(level, x?, z?)", "remove_school(level)", "hire_staff(level)",
		"fire_staff(level)", "schools(level)", "seats(level)", "students(level)", "teachers(level)", "school_cost(level)",
		"build_research_centre(x?, z?)", "remove_research_centre()"]

const WIDEST_METHOD := "build_research_centre(x?, z?)"

## AC-12: the Modules card's narrowest width at 1152 x 648 with only Education unfolded, measured at this RED (see above).
const NARROWEST_EDUCATION := 275.0

## AC-12: with only one of these unfolded, the width is what it was before this spec (spec 059's, as measured on the rebuilt game).
const NARROWEST_KEPT := {"Population": 165.0, "Health": 197.0, "Security": 204.0, "Emergency": 220.0}

const RESEARCH_CHECKS: Array[String] = [
	"AC12_on_a_new_launch_the_Education_section_lists_the_three_readings_last_with_0_6000_0",
	"AC12_the_Education_section_lists_build_research_centre_and_remove_research_centre_last_each_whole",
	"AC12_at_1920_by_1080_the_Education_box_shows_the_three_readings_after_budget_bonus_and_scrolled_to_its_end_research_bonus_fully",
	"AC12_at_1152_by_648_the_Education_box_shows_the_three_readings_after_budget_bonus_and_scrolled_to_its_end_research_bonus_fully",
	"AC12_at_1920_by_1080_all_twenty_boxes_keep_their_size_and_place",
	"AC12_at_1152_by_648_all_twenty_boxes_keep_their_size_and_place",
	"AC12_at_1920_by_1080_every_box_is_about_198_units_tall_as_before",
	"AC12_at_1152_by_648_every_box_is_about_198_units_tall_as_before",
	"AC12_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before",
	"AC12_at_1152_by_648_every_boxs_rows_are_2_apart_as_before",
	"AC12_at_1152_by_648_with_only_Education_unfolded_the_cards_narrowest_width_is_the_one_measured_at_RED_and_shows_build_research_centre_whole",
	"AC12_at_1152_by_648_with_only_Population_unfolded_the_cards_narrowest_width_is_still_165",
	"AC12_at_1152_by_648_with_only_Health_unfolded_the_cards_narrowest_width_is_still_197",
	"AC12_at_1152_by_648_with_only_Security_unfolded_the_cards_narrowest_width_is_still_204",
	"AC12_at_1152_by_648_with_only_Emergency_unfolded_the_cards_narrowest_width_is_still_220",
	"AC12_at_1152_by_648_the_Modules_cards_scroll_area_still_reserves_its_vertical_scrollbar",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in RESEARCH_CHECKS:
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


# --- AC-12: the Modules panel ------------------------------------------------------------------------

## C2: Education's variables in tree order, the three readings last, with a new city's values.
func AC12_on_a_new_launch_the_Education_section_lists_the_three_readings_last_with_0_6000_0() -> void:
	var modules: Array[String] = ["Education"]
	var panel := await _panel_showing(BIG, modules)
	if panel == null:
		return
	var section := _section(panel, "Education")
	if section == null:
		return
	var names: Array[String] = []
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and RESEARCH_VARIABLES.has(label.text):
			names.append(label.text)
	expect_eq(names, RESEARCH_VARIABLES, "Modules panel, Education: its variables in tree order (C2)")
	for name: String in RESEARCH_ROWS:
		expect_eq(_section_value(section, name), RESEARCH_ROWS[name], "Modules panel, Education: the value next to %s on a new launch" % name)


## C2: the methods as the panel shows them, the two new ones last, each in full at the card's width on a new launch.
func AC12_the_Education_section_lists_build_research_centre_and_remove_research_centre_last_each_whole() -> void:
	var modules: Array[String] = ["Education"]
	var panel := await _panel_showing(BIG, modules)
	if panel == null:
		return
	var section := _section(panel, "Education")
	if section == null:
		return
	var methods: Array[String] = []
	var labels := {}
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and label.text.contains("("):
			methods.append(label.text)
			labels[label.text] = label
	expect_eq(methods, RESEARCH_METHODS, "Modules panel, Education: its methods in tree order (C2)")
	for text: String in ["build_research_centre(x?, z?)", "remove_research_centre()"]:
		if labels.has(text):
			_expect_in_full(labels[text], "Modules panel, Education: the method %s" % text)


# --- AC-12: the sandbox's Education box ----------------------------------------------------------------

func AC12_at_1920_by_1080_the_Education_box_shows_the_three_readings_after_budget_bonus_and_scrolled_to_its_end_research_bonus_fully() -> void:
	await _expect_research_rows(BIG)


func AC12_at_1152_by_648_the_Education_box_shows_the_three_readings_after_budget_bonus_and_scrolled_to_its_end_research_bonus_fully() -> void:
	await _expect_research_rows(SMALL)


## D-167: the rows in the box's one scroll area, in C2's order; scrolled to its end, research_bonus with its value is fully
## inside the scroll area, the title staying at the top inside the box.
func _expect_research_rows(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, "Education")
	if box == null:
		return
	var what := "In a %d x %d window, the Education box" % [window.x, window.y]
	var shown: Array[String] = []
	for label in _labels_in(box).slice(1):
		if RESEARCH_VARIABLES.has(label.text):
			shown.append(label.text)
	expect_eq(shown, RESEARCH_VARIABLES, "%s: its rows in tree order" % what)
	var scroll := _scroll_of(box, what)
	if scroll == null or _rows_container_of(box, what) == null:
		return
	var title := _labels_in(box)[0]
	var title_top := title.get_global_rect().position.y
	scroll.scroll_vertical = int(scroll.get_v_scroll_bar().max_value)
	await _fit_settle()
	var label := _name_label(box, "research_bonus", what)
	if label == null:
		return
	var row := label.get_parent() as Control
	var area := scroll.get_global_rect()
	expect(_encloses(area, row.get_global_rect()), "%s scrolled to its end: the row research_bonus with its value (%s) is not fully inside the scroll area (%s)." % [what, row.get_global_rect(), area])
	_expect_near(title.get_global_rect().position.y, title_top, "%s scrolled to its end: the title's top (it stays at the top)" % what)
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s scrolled to its end: the title is no longer inside the box." % what)


func AC12_at_1920_by_1080_all_twenty_boxes_keep_their_size_and_place() -> void:
	await _expect_g3a(BIG)


func AC12_at_1152_by_648_all_twenty_boxes_keep_their_size_and_place() -> void:
	await _expect_g3a(SMALL)


func AC12_at_1920_by_1080_every_box_is_about_198_units_tall_as_before() -> void:
	await _expect_box_heights(BIG)


func AC12_at_1152_by_648_every_box_is_about_198_units_tall_as_before() -> void:
	await _expect_box_heights(SMALL)


func AC12_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before() -> void:
	await _expect_row_separation(BIG)


func AC12_at_1152_by_648_every_boxs_rows_are_2_apart_as_before() -> void:
	await _expect_row_separation(SMALL)


# --- AC-12: the Modules card's narrowest width ----------------------------------------------------------

func AC12_at_1152_by_648_with_only_Education_unfolded_the_cards_narrowest_width_is_the_one_measured_at_RED_and_shows_build_research_centre_whole() -> void:
	var modules: Array[String] = ["Education"]
	var panel := await _panel_showing(SMALL, modules)
	if panel == null:
		return
	await _drag_divider(panel, FAR_RIGHT)
	var what := "In a 1152 x 648 window with only Education unfolded, the card dragged to its narrowest"
	var width := _card_width(panel)
	expect(width >= 259.0 - UNIT, "%s: its width is %.1f; AC-12 asks at least 259." % [what, width])
	_expect_near(width, NARROWEST_EDUCATION, "%s: its width (as measured at RED)" % what, UNIT)
	_expect_no_sideways_scroll(panel, what)
	var section := _section(panel, "Education")
	if section == null:
		return
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and label.text == WIDEST_METHOD:
			_expect_in_full(label, "%s: the method %s" % [what, WIDEST_METHOD])
			return
	problem("%s: the section Education shows no label %s." % [what, WIDEST_METHOD])


func AC12_at_1152_by_648_with_only_Population_unfolded_the_cards_narrowest_width_is_still_165() -> void:
	await _expect_kept("Population")


func AC12_at_1152_by_648_with_only_Health_unfolded_the_cards_narrowest_width_is_still_197() -> void:
	await _expect_kept("Health")


func AC12_at_1152_by_648_with_only_Security_unfolded_the_cards_narrowest_width_is_still_204() -> void:
	await _expect_kept("Security")


func AC12_at_1152_by_648_with_only_Emergency_unfolded_the_cards_narrowest_width_is_still_220() -> void:
	await _expect_kept("Emergency")


func _expect_kept(module: String) -> void:
	var modules: Array[String] = [module]
	var panel := await _panel_showing(SMALL, modules)
	if panel == null:
		return
	await _drag_divider(panel, FAR_RIGHT)
	var what := "In a 1152 x 648 window with only %s unfolded, the card dragged to its narrowest" % module
	_expect_near(_card_width(panel), NARROWEST_KEPT[module], "%s: its width (AC-12: as before this spec)" % what, UNIT)
	_expect_no_sideways_scroll(panel, what)


## Spec 058 A9, kept: "its scroll area keeps its scrollbar strip reserved".
func AC12_at_1152_by_648_the_Modules_cards_scroll_area_still_reserves_its_vertical_scrollbar() -> void:
	await _expect_reserved_scrollbar(SMALL)
