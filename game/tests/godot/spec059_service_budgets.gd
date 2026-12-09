extends "res://tests/godot/spec058_energy_crisis.gd"
## Spec 059 - Service budgets: the criteria about the game. AC-15 (chance events off, D-171): the editor's Modules panel shows
## budget_bonus under Health right after budget, budget and budget_bonus last under Security, Emergency and Education, and
## off_work last under Population; the sandbox's boxes show the same rows, reachable by scrolling their box; every box's size
## and row spacing are what they were before this spec, and the event boxes still show every row without scrolling; with only
## one of the five sections unfolded, the Modules card's narrowest width at 1152 x 648 is the one measured before this spec.
## Also AC-11's Godot check (the City node's Health group lists HealthBaseCost and no HealthBaseSalary) and the Contract (no
## new City node property: no inspector value for the new budgets, D1 and Out of scope).
##
## Built on the checks of specs 007, 011, 033 to 052, 058 and 067 (_boxes_sandbox, _the_boxes, _box, _scroll_of,
## _rows_container_of, _name_label, _encloses, _expect_g3a, _expect_row_separation, _expect_rows_fit, _panel_showing,
## _section, _section_value, _drag_divider, _card_width, _city), read exactly as there. The variables each box lists are
## spec011's VARIABLES (restated by spec 059 with the new rows).
##
## "Narrowest" is spec 067's: the divider at the card's left edge dragged as far right as it goes (FAR_RIGHT), where the
## container stops it at the card's minimum width, within 1 unit. AC-15's rule is "the same as before this spec"; the spec
## gives Population 174, Health 206, Security 204, Emergency 220, Education 259, measured on the game before the data loss.
## Measured with this script on the game as rebuilt, before spec 059 (2026-12-08, commit 4251803): Population 165, Health
## 197, Security 204, Emergency 220, Education 259. The rebuilt game's widths are the ones checked; the difference for
## Population and Health is reported to the context-agent.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec059_service_budgets.gd

## D1: the variables of the five sections, as this spec lists them.
const BUDGET_VARIABLES := {
	"Population": ["count", "growth", "happiness", "employment_rate", "needs", "next_need_at", "off_work", "children"], # changed by spec 061 (F1): children last
	"Health": ["demand", "capacity", "building_count", "staff_count", "waiting_time", "unattended_patients", "budget",
			"budget_bonus", "operational_cost", "rooms", "treatment_rate", "build_cost", "needed", "happiness_bonus"],
	"Security": ["crime", "capacity", "building_count", "staff_count", "car_count", "cars_on_duty", "prison_count",
			"prison_places", "prisoners", "arrests", "let_go", "operational_cost", "build_cost", "prison_cost", "needed",
			"happiness_bonus", "budget", "budget_bonus"],
	"Emergency": ["capacity", "building_count", "staff_count", "truck_count", "trucks_on_duty", "trucks_busy", "incidents",
			"fires", "fires_put_out", "houses_lost", "operational_cost", "build_cost", "budget", "budget_bonus"],
	"Education": ["education_level", "uneducated", "basic_educated", "middle_educated", "advanced_educated", "capacity",
			"building_count", "staff_count", "graduates", "operational_cost", "happiness_bonus", "budget", "budget_bonus",
			"research_centres", "research_cost", "research_bonus"], # changed by spec 060 (C2): the three readings last
}

## The rows this spec adds, per section.
const NEW_ROWS := {
	"Population": ["off_work"],
	"Health": ["budget_bonus"],
	"Security": ["budget", "budget_bonus"],
	"Emergency": ["budget", "budget_bonus"],
	"Education": ["budget", "budget_bonus"],
}

## AC-15: the Modules card's narrowest width at 1152 x 648 with only that section unfolded, measured before this spec on the
## rebuilt game (see above).
## Changed by spec 060 (C2, AC-12): with only Education unfolded the card grows to show build_research_centre(x?, z?) whole;
## measured at spec 060's RED on a prototype: 275.
const NARROWEST := {"Population": 165.0, "Health": 197.0, "Security": 204.0, "Emergency": 220.0, "Education": 275.0}

const BUDGET_CHECKS: Array[String] = [
	"AC15_on_a_new_launch_the_Modules_panel_lists_the_new_variables_in_their_places_each_with_0",
	"AC15_at_1920_by_1080_the_sandboxs_boxes_show_the_new_rows_reachable_by_scrolling_their_box",
	"AC15_at_1152_by_648_the_sandboxs_boxes_show_the_new_rows_reachable_by_scrolling_their_box",
	"AC15_at_1920_by_1080_all_twenty_boxes_keep_their_size_and_place",
	"AC15_at_1152_by_648_all_twenty_boxes_keep_their_size_and_place",
	"AC15_at_1920_by_1080_every_box_is_about_198_units_tall_as_before",
	"AC15_at_1152_by_648_every_box_is_about_198_units_tall_as_before",
	"AC15_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before",
	"AC15_at_1152_by_648_every_boxs_rows_are_2_apart_as_before",
	"AC15_at_1920_by_1080_the_three_event_boxes_still_show_every_row_without_scrolling",
	"AC15_at_1152_by_648_the_three_event_boxes_still_show_every_row_without_scrolling",
	"AC15_at_1152_by_648_with_only_Population_unfolded_the_cards_narrowest_width_is_165",
	"AC15_at_1152_by_648_with_only_Health_unfolded_the_cards_narrowest_width_is_197",
	"AC15_at_1152_by_648_with_only_Security_unfolded_the_cards_narrowest_width_is_204",
	"AC15_at_1152_by_648_with_only_Emergency_unfolded_the_cards_narrowest_width_is_220",
	"AC15_at_1152_by_648_with_only_Education_unfolded_the_cards_narrowest_width_is_275", # renamed by spec 060 (AC-12)
	"AC11_the_City_nodes_Health_group_lists_HealthBaseCost_and_no_HealthBaseSalary",
	"Contract_the_City_node_has_no_inspector_property_for_the_new_budgets_or_off_work",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in BUDGET_CHECKS:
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


# --- AC-15: the Modules panel ------------------------------------------------------------------------

## D1: each of the five sections lists its variables in this spec's order (the visible labels that are variable names, in
## tree order), and on a new launch each new row's value is 0.
func AC15_on_a_new_launch_the_Modules_panel_lists_the_new_variables_in_their_places_each_with_0() -> void:
	var modules: Array[String] = ["Population", "Health", "Security", "Emergency", "Education"]
	var panel := await _panel_showing(BIG, modules)
	if panel == null:
		return
	for module: String in modules:
		var section := _section(panel, module)
		if section == null:
			continue
		var names: Array[String] = []
		for node in section.find_children("*", "Label", true, false):
			var label := node as Label
			if label.is_visible_in_tree() and (BUDGET_VARIABLES[module] as Array).has(label.text):
				names.append(label.text)
		var expected: Array[String] = []
		expected.assign(BUDGET_VARIABLES[module])
		expect_eq(names, expected, "Modules panel, %s: its variables in tree order (D1)" % module)
		for name: String in NEW_ROWS[module]:
			expect_eq(_section_value(section, name), "0", "Modules panel, %s: the value next to %s on a new launch" % [module, name])


# --- AC-15: the sandbox's boxes ----------------------------------------------------------------------

func AC15_at_1920_by_1080_the_sandboxs_boxes_show_the_new_rows_reachable_by_scrolling_their_box() -> void:
	await _expect_new_rows_reachable(BIG)


func AC15_at_1152_by_648_the_sandboxs_boxes_show_the_new_rows_reachable_by_scrolling_their_box() -> void:
	await _expect_new_rows_reachable(SMALL)


func AC15_at_1920_by_1080_all_twenty_boxes_keep_their_size_and_place() -> void:
	await _expect_g3a(BIG)


func AC15_at_1152_by_648_all_twenty_boxes_keep_their_size_and_place() -> void:
	await _expect_g3a(SMALL)


func AC15_at_1920_by_1080_every_box_is_about_198_units_tall_as_before() -> void:
	await _expect_box_heights(BIG)


func AC15_at_1152_by_648_every_box_is_about_198_units_tall_as_before() -> void:
	await _expect_box_heights(SMALL)


func AC15_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before() -> void:
	await _expect_row_separation(BIG)


func AC15_at_1152_by_648_every_boxs_rows_are_2_apart_as_before() -> void:
	await _expect_row_separation(SMALL)


func AC15_at_1920_by_1080_the_three_event_boxes_still_show_every_row_without_scrolling() -> void:
	for module: String in ["NaturalEvents", "ForeignEvents", "InternalEvents"]:
		await _expect_rows_fit(BIG, module)


func AC15_at_1152_by_648_the_three_event_boxes_still_show_every_row_without_scrolling() -> void:
	for module: String in ["NaturalEvents", "ForeignEvents", "InternalEvents"]:
		await _expect_rows_fit(SMALL, module)


## D1 (D-167): each new row is in its box's one scroll area, in the order of D1 among the box's rows, and scrolling the box
## brings it fully inside the scroll area with its value, the title staying at the top inside the box.
func _expect_new_rows_reachable(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	for module: String in NEW_ROWS:
		var box := _box(sandbox, module)
		if box == null:
			continue
		var what := "In a %d x %d window, the %s box" % [window.x, window.y, module]
		expect_eq(str(VARIABLES[module]), str(BUDGET_VARIABLES[module]), "Setup: the %s rows the boxes check (spec011's VARIABLES)" % module)
		var shown: Array[String] = []
		for label in _labels_in(box).slice(1):
			if (BUDGET_VARIABLES[module] as Array).has(label.text):
				shown.append(label.text)
		var expected: Array[String] = []
		expected.assign(BUDGET_VARIABLES[module])
		expect_eq(shown, expected, "%s: its rows in tree order" % what)
		var scroll := _scroll_of(box, what)
		if scroll == null or _rows_container_of(box, what) == null:
			continue
		var title := _labels_in(box)[0]
		var title_top := title.get_global_rect().position.y
		for name: String in NEW_ROWS[module]:
			var label := _name_label(box, name, what)
			if label == null:
				continue
			var row := label.get_parent() as Control
			scroll.ensure_control_visible(row)
			await _fit_settle()
			var area := scroll.get_global_rect()
			var rect := row.get_global_rect()
			expect(_encloses(area, rect), "%s scrolled to %s: the row with its value (%s) is not fully inside the scroll area (%s)." % [what, name, rect, area])
			expect(rect.size.y > 0.5, "%s: the row %s has no height." % [what, name])
			_expect_near(title.get_global_rect().position.y, title_top, "%s scrolled to %s: the title's top (it stays at the top)" % [what, name])
			expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s scrolled to %s: the title is no longer inside the box." % [what, name])


## D-181: the boxes keep the size spec 051 gave them, about 198 game units tall (the sandbox is 1920 x 1080 game units at
## every window size).
func _expect_box_heights(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _the_boxes(sandbox, window)
	for index in boxes.size():
		_expect_near(boxes[index].get_global_rect().size.y, BOX_HEIGHT,
				"In a %d x %d window, the height of box %d (%s) (spec 051 AC-13: about 198 units)" % [window.x, window.y, index + 1, MODULES[index]], 1.0)


# --- AC-15: the Modules card's narrowest width -------------------------------------------------------

func AC15_at_1152_by_648_with_only_Population_unfolded_the_cards_narrowest_width_is_165() -> void:
	await _expect_narrowest("Population")


func AC15_at_1152_by_648_with_only_Health_unfolded_the_cards_narrowest_width_is_197() -> void:
	await _expect_narrowest("Health")


func AC15_at_1152_by_648_with_only_Security_unfolded_the_cards_narrowest_width_is_204() -> void:
	await _expect_narrowest("Security")


func AC15_at_1152_by_648_with_only_Emergency_unfolded_the_cards_narrowest_width_is_220() -> void:
	await _expect_narrowest("Emergency")


func AC15_at_1152_by_648_with_only_Education_unfolded_the_cards_narrowest_width_is_275() -> void:
	await _expect_narrowest("Education")


func _expect_narrowest(module: String) -> void:
	var modules: Array[String] = [module]
	var panel := await _panel_showing(SMALL, modules)
	if panel == null:
		return
	await _drag_divider(panel, FAR_RIGHT)
	var what := "In a 1152 x 648 window with only %s unfolded, the card dragged to its narrowest" % module
	_expect_near(_card_width(panel), NARROWEST[module], "%s: its width (AC-15: as before this spec)" % what, UNIT)
	_expect_no_sideways_scroll(panel, what)


# --- AC-11, Contract: the City node --------------------------------------------------------------------

## AC-11: "the City node's Health group lists HealthBaseCost and no HealthBaseSalary" (B2).
func AC11_the_City_nodes_Health_group_lists_HealthBaseCost_and_no_HealthBaseSalary() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	var groups := _inspector_groups(city)
	if not groups.has("Health"):
		problem("%%City has no inspector group Health; its groups are %s." % [groups.keys()])
		return
	var health: Array = groups["Health"]
	expect(health.has("HealthBaseCost"), "%%City's Health group does not list HealthBaseCost (B2 keeps it): %s." % [health])
	expect(not health.has("HealthBaseSalary"), "%%City's Health group lists HealthBaseSalary (B2 removes it): %s." % [health])
	for property: Dictionary in city.get_property_list():
		expect(property["name"] != "HealthBaseSalary", "%City still has a property HealthBaseSalary (B2, Contract).")


## Contract: "no new City node property (no inspector value for the new budgets)"; Out of scope: "Inspector properties for the
## three new budgets".
func Contract_the_City_node_has_no_inspector_property_for_the_new_budgets_or_off_work() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	for property: Dictionary in city.get_property_list():
		var name: String = property["name"]
		if (int(property["usage"]) & PROPERTY_USAGE_EDITOR) == 0:
			continue
		var lower := name.to_lower()
		expect(not lower.contains("budgetbonus") and not lower.contains("offwork"),
				"%%City has the inspector property %s (Contract: no new City node property)." % name)
		for module in ["security", "emergency", "education"]:
			expect(not (lower.begins_with(module) and lower.contains("budget")),
					"%%City has the inspector property %s (Out of scope: no inspector property for the new budgets)." % name)


## The City node's inspector properties by group: {group: [property names]}, in the inspector's order.
func _inspector_groups(node: Node) -> Dictionary:
	var groups := {}
	var group := ""
	for property: Dictionary in node.get_property_list():
		var usage := int(property["usage"])
		if usage & PROPERTY_USAGE_CATEGORY:
			group = ""
		elif usage & PROPERTY_USAGE_GROUP:
			group = property["name"]
			if not groups.has(group):
				groups[group] = []
		elif group != "" and (usage & PROPERTY_USAGE_EDITOR):
			(groups[group] as Array).append(property["name"])
	return groups
