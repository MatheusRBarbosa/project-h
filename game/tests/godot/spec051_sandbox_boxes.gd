extends "res://tests/godot/spec049_sandbox_boxes.gd"
## Spec 051 AC-13, AC-12's box and panel part, and C1, C2 (D-179) - the sandbox shows nineteen module boxes in four columns
## and five rows: the eighteen of specs 033 to 049 in tree order, then ForeignEvents, third in the fifth row beside
## NaturalEvents; the fourth place of the fifth row stays empty (spec 052's InternalEvents will take it). Rows 1 to 4 hold
## four boxes each. All boxes are the same size, about 198 units tall at 1920 x 1080, and keep spec 039 G3 (D-167: title on
## top, rows in one scroll area, no horizontal scrolling) and D-174's padding (spec049_sandbox_boxes.gd checks the padding on
## every box). The ForeignEvents box and the NaturalEvents box each show every row without scrolling. The ForeignEvents box
## lists the five variables of AC-1 with their values; after %City.ScheduleWorldEconomy(Recession) and one month step, the
## box and the Modules panel's ForeignEvents section show world_economy WorldEconomy.RECESSION and price_factor 70.
## At 1152 x 648 and at 1920 x 1080.
##
## Restated by spec 052 (C2, AC-16, D-179): twenty boxes; InternalEvents takes the fourth place of the fifth row, beside
## ForeignEvents, so every row is full: the checks named after nineteen boxes, after a fifth row of three, or after an empty
## fourth place are renamed.
##
## Built on the box checks of specs 033 to 049 (_boxes_sandbox, _the_boxes, _grid_cell, _expect_box_in_place,
## _expect_last_place_empty, _expect_g3a, _expect_title_and_scroll_area, _scroll_of, _rows_container_of, _name_label,
## _encloses, _box, _box_value, _title_of, _labels_in, _starting_sandbox, _value_labels), read exactly as there.
##
## As the spec says (AC-13): the box height is checked at 1920 x 1080; the picture scales to the window (D-077), so in game
## units it is the same at 1152 x 648, where the grid layout is checked; "Godot rounds each row to whole pixels, so places
## are compared within 4 px and the gaps between neighbours within 1 px". "One month step" is %ClockBar.Advance(10) on the
## sandbox (advance_clock in checks.gd); the check base turns chance events off on every City node (spec 049 B8), and a
## scheduled phase applies whether chance events are on or off (B5). GDScript passes the C# enum's integer value:
## Boom 0, Normal 1, Recession 2 (Contract).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec051_sandbox_boxes.gd

## Spec 051 Contract: the C# enum WorldEconomy's integer values, as GDScript passes them.
const RECESSION := 2

## AC-13: "about 198 units tall at 1920 x 1080": (1080 - 48 - 5 x 8) / 5.
const BOX_HEIGHT := 198.4

## AC-1's five variables, and the values of a new city (A3).
## Changed by spec 058 (A1, A9): then energy_crisis and energy_crisis_forecast, both false on a new city; the box shows seven
## rows, so the two checks named after five rows are renamed after seven.
const FOREIGN_VARIABLES: Array[String] = ["world_economy", "forecast", "price_factor", "immigrants", "tourism_factor",
		"energy_crisis", "energy_crisis_forecast"]
const FOREIGN_NEW_VALUES: Array[String] = ["WorldEconomy.NORMAL", "WorldEconomy.NORMAL", "100", "5", "100", "false", "false"]

const FOREIGN_BOX_CHECKS: Array[String] = [
	"AC13_at_1920_by_1080_twenty_boxes_in_tree_order_ForeignEvents_third_in_the_fifth_row_beside_NaturalEvents",
	"AC13_at_1920_by_1080_rows_1_to_4_hold_four_boxes_each_and_the_fifth_holds_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents",
	"AC13_at_1920_by_1080_the_fourth_place_of_the_fifth_row_holds_InternalEvents",
	"AC13_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window",
	"AC13_at_1920_by_1080_every_box_is_about_198_units_tall",
	"AC13_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC13_at_1920_by_1080_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar",
	"AC13_at_1920_by_1080_NaturalEvents_still_shows_its_six_rows_with_no_scroll_bar",
	"AC13_at_1920_by_1080_the_ForeignEvents_box_lists_the_variables_of_AC1_with_their_values",
	"AC13_at_1152_by_648_twenty_boxes_in_tree_order_ForeignEvents_third_in_the_fifth_row_beside_NaturalEvents",
	"AC13_at_1152_by_648_rows_1_to_4_hold_four_boxes_each_and_the_fifth_holds_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents",
	"AC13_at_1152_by_648_the_fourth_place_of_the_fifth_row_holds_InternalEvents",
	"AC13_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window",
	"AC13_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling",
	"AC13_at_1152_by_648_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar",
	"AC13_at_1152_by_648_NaturalEvents_still_shows_its_six_rows_with_no_scroll_bar",
	"AC13_at_1152_by_648_the_ForeignEvents_box_lists_the_variables_of_AC1_with_their_values",
	"AC12_C4_the_sandboxs_City_node_has_the_method_ScheduleWorldEconomy",
	"AC12_after_ScheduleWorldEconomy_Recession_and_one_month_step_the_ForeignEvents_box_shows_RECESSION_and_70",
	"AC12_after_ScheduleWorldEconomy_Recession_and_one_month_step_the_ForeignEvents_section_shows_RECESSION_and_70",
	"AC12_on_a_new_launch_the_ForeignEvents_section_shows_world_economy_NORMAL",
	"AC15_the_City_node_has_no_inspector_property_for_the_world_economy",
	"AC15_after_a_relaunch_the_ForeignEvents_section_shows_world_economy_NORMAL_and_price_factor_100",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in FOREIGN_BOX_CHECKS:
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


func AC13_at_1920_by_1080_twenty_boxes_in_tree_order_ForeignEvents_third_in_the_fifth_row_beside_NaturalEvents() -> void:
	await _expect_nineteenth_box(BIG)


func AC13_at_1920_by_1080_rows_1_to_4_hold_four_boxes_each_and_the_fifth_holds_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents() -> void:
	await _expect_rows_of_the_grid(BIG)


func AC13_at_1920_by_1080_the_fourth_place_of_the_fifth_row_holds_InternalEvents() -> void:
	await _expect_fourth_place_holds_internal_events(BIG)


func AC13_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window() -> void:
	await _expect_g3a(BIG)


func AC13_at_1920_by_1080_every_box_is_about_198_units_tall() -> void:
	var sandbox: Control = await _boxes_sandbox(BIG)
	if sandbox == null:
		return
	var boxes := _the_boxes(sandbox, BIG)
	for index in boxes.size():
		_expect_near(boxes[index].get_global_rect().size.y, BOX_HEIGHT,
				"At 1920 x 1080, the height of box %d (%s) (AC-13: about 198 units)" % [index + 1, MODULES[index]], 1.0)


func AC13_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_title_and_scroll_area(BIG)


func AC13_at_1920_by_1080_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar() -> void:
	await _expect_rows_fit(BIG, "ForeignEvents")


func AC13_at_1920_by_1080_NaturalEvents_still_shows_its_six_rows_with_no_scroll_bar() -> void:
	await _expect_rows_fit(BIG, "NaturalEvents")


func AC13_at_1920_by_1080_the_ForeignEvents_box_lists_the_variables_of_AC1_with_their_values() -> void:
	await _expect_foreign_rows(BIG)


func AC13_at_1152_by_648_twenty_boxes_in_tree_order_ForeignEvents_third_in_the_fifth_row_beside_NaturalEvents() -> void:
	await _expect_nineteenth_box(SMALL)


func AC13_at_1152_by_648_rows_1_to_4_hold_four_boxes_each_and_the_fifth_holds_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents() -> void:
	await _expect_rows_of_the_grid(SMALL)


func AC13_at_1152_by_648_the_fourth_place_of_the_fifth_row_holds_InternalEvents() -> void:
	await _expect_fourth_place_holds_internal_events(SMALL)


func AC13_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window() -> void:
	await _expect_g3a(SMALL)


func AC13_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() -> void:
	await _expect_title_and_scroll_area(SMALL)


func AC13_at_1152_by_648_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar() -> void:
	await _expect_rows_fit(SMALL, "ForeignEvents")


func AC13_at_1152_by_648_NaturalEvents_still_shows_its_six_rows_with_no_scroll_bar() -> void:
	await _expect_rows_fit(SMALL, "NaturalEvents")


func AC13_at_1152_by_648_the_ForeignEvents_box_lists_the_variables_of_AC1_with_their_values() -> void:
	await _expect_foreign_rows(SMALL)


## C4, Contract: "CityNode.ScheduleWorldEconomy(WorldEconomy phase) (host only, for checks)", a method, not a property.
func AC12_C4_the_sandboxs_City_node_has_the_method_ScheduleWorldEconomy() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	expect(city.has_method("ScheduleWorldEconomy"), "%City has no method ScheduleWorldEconomy(phase) (C4, Contract).")
	for property: Dictionary in city.get_property_list():
		var name: String = property["name"]
		expect(name != "ScheduleWorldEconomy", "%City has a property ScheduleWorldEconomy; C4: a method, not a property.")


func AC12_after_ScheduleWorldEconomy_Recession_and_one_month_step_the_ForeignEvents_box_shows_RECESSION_and_70() -> void:
	var sandbox := await _recession_sandbox()
	if sandbox == null or not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "ForeignEvents", "world_economy"), "WorldEconomy.RECESSION",
			"ForeignEvents box: world_economy after %City.ScheduleWorldEconomy(Recession) and one month step")
	expect_eq(_box_value(sandbox, "ForeignEvents", "price_factor"), "70",
			"ForeignEvents box: price_factor after %City.ScheduleWorldEconomy(Recession) and one month step")


func AC12_after_ScheduleWorldEconomy_Recession_and_one_month_step_the_ForeignEvents_section_shows_RECESSION_and_70() -> void:
	var sandbox := await _recession_sandbox()
	if sandbox == null:
		return
	var section := _foreign_section(sandbox)
	if section == null:
		return
	expect_eq(_section_value(section, "world_economy"), "WorldEconomy.RECESSION",
			"Modules panel, ForeignEvents: world_economy after %City.ScheduleWorldEconomy(Recession) and one month step")
	expect_eq(_section_value(section, "price_factor"), "70",
			"Modules panel, ForeignEvents: price_factor after %City.ScheduleWorldEconomy(Recession) and one month step")


func AC12_on_a_new_launch_the_ForeignEvents_section_shows_world_economy_NORMAL() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	var section := _foreign_section(sandbox)
	if section == null:
		return
	expect_eq(_section_value(section, "world_economy"), "WorldEconomy.NORMAL", "Modules panel, ForeignEvents: world_economy on a new launch")
	expect_eq(_section_value(section, "price_factor"), "100", "Modules panel, ForeignEvents: price_factor on a new launch")


## AC-15, C4: "nothing about the world economy is in the City node's inspector".
func AC15_the_City_node_has_no_inspector_property_for_the_world_economy() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	for property: Dictionary in city.get_property_list():
		var name: String = property["name"]
		if (int(property["usage"]) & PROPERTY_USAGE_EDITOR) == 0:
			continue
		var lower := name.to_lower()
		for word in ["foreign", "world", "economyphase", "forecast", "pricefactor", "immigrant", "tourismfactor", "stepcount"]:
			expect(not lower.contains(word), "%%City has the inspector property %s (C4: nothing about the world economy is in the inspector)." % name)


## AC-15: "after a relaunch the Modules panel shows world_economy WorldEconomy.NORMAL and price_factor 100" (D-046: nothing
## is saved between launches): a recession applied in a first sandbox, then a new copy of the sandbox after it is freed.
func AC15_after_a_relaunch_the_ForeignEvents_section_shows_world_economy_NORMAL_and_price_factor_100() -> void:
	var first := await _recession_sandbox()
	if first == null:
		return
	var before := _foreign_section(first)
	if before == null:
		return
	expect_eq(_section_value(before, "world_economy"), "WorldEconomy.RECESSION", "Setup: ForeignEvents world_economy after the scheduled recession")
	first.get_parent().remove_child(first)
	first.free()

	var second := open_sandbox()
	var again := _foreign_section(second) if second != null else null
	if again == null:
		return
	expect_eq(_section_value(again, "world_economy"), "WorldEconomy.NORMAL", "ForeignEvents: world_economy after a relaunch")
	expect_eq(_section_value(again, "price_factor"), "100", "ForeignEvents: price_factor after a relaunch")


# --- Helpers ---------------------------------------------------------------------------------------

## AC-13: nineteen boxes in the order of CityModules.All; ForeignEvents third in the fifth row, beside NaturalEvents, under
## Leisure, 8 units above the sandbox's bottom edge.
func _expect_nineteenth_box(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _boxes(sandbox)
	# Restated by spec 052 (C2): twenty boxes, InternalEvents after ForeignEvents.
	expect_eq(boxes.size(), 20, "In a %d x %d window, the boxes under %%ModuleBoxes" % [window.x, window.y])
	if boxes.size() != 20:
		return
	var titles: Array[String] = []
	for box in boxes:
		titles.append(_title_of(box))
	expect_eq(titles, ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities",
			"Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism",
			"NaturalEvents", "ForeignEvents", "InternalEvents"] as Array[String],
			"In a %d x %d window, the titles of the boxes in tree order" % [window.x, window.y])
	_expect_box_in_place(sandbox, boxes, 18, window)


## AC-13: "rows 1 to 4 hold 4 boxes each, the fifth row holds Tourism, NaturalEvents and ForeignEvents from the left": the
## boxes grouped by their top edge (within 4 px), in order.
func _expect_rows_of_the_grid(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _the_boxes(sandbox, window)
	if boxes.is_empty():
		return
	var place := _place_slack(window)
	var rows: Array = []
	var tops: Array[float] = []
	for index in boxes.size():
		var rect := boxes[index].get_global_rect()
		var at := -1
		for row in tops.size():
			if absf(tops[row] - rect.position.y) <= place:
				at = row
		if at < 0:
			tops.append(rect.position.y)
			rows.append([])
			at = tops.size() - 1
		var row_names: Array = rows[at]
		row_names.append(MODULES[index])
	expect_eq(rows.size(), 5, "In a %d x %d window, rows of boxes (by their top edges, %s)" % [window.x, window.y, rows])
	var expected := [
		["Population", "Economy", "Housing", "Commercial"],
		["Industry", "Health", "Administration", "Utilities"],
		["Telecom", "Offices", "Security", "Emergency"],
		["Education", "Transport", "Leisure", "Environment"],
		["Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], # restated by spec 052 (C2): InternalEvents fourth
	]
	for row in mini(rows.size(), expected.size()):
		expect_eq(rows[row], expected[row], "In a %d x %d window, the boxes of row %d, from the left" % [window.x, window.y, row + 1])


## Restated by spec 052 (C2, D-179): the fourth place of the fifth row is no longer empty: the twentieth box, InternalEvents,
## stands in it, right of ForeignEvents, 8 units from the sandbox's right and bottom edges.
func _expect_fourth_place_holds_internal_events(window: Vector2i) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	var boxes := _the_boxes(sandbox, window)
	if boxes.size() < 20:
		problem("In a %d x %d window: expected twenty boxes under %%ModuleBoxes, found %d." % [window.x, window.y, boxes.size()])
		return
	_expect_box_in_place(sandbox, boxes, 19, window)


## AC-13: "the ForeignEvents box and the NaturalEvents box each show every row without scrolling": no vertical scroll bar, the
## scroll area at its top, every row with its value fully inside the scroll area, the title inside the box.
func _expect_rows_fit(window: Vector2i, module: String) -> void:
	var sandbox: Control = await _boxes_sandbox(window)
	if sandbox == null:
		return
	if _the_boxes(sandbox, window).is_empty():
		return
	var box := _box(sandbox, module)
	if box == null:
		return
	var what := "In a %d x %d window, the %s box" % [window.x, window.y, module]
	var scroll := _scroll_of(box, what)
	if scroll == null or _rows_container_of(box, what) == null:
		return
	expect(not scroll.get_v_scroll_bar().visible, "%s shows a vertical scroll bar; AC-13: its rows show without scrolling." % what)
	expect_eq(scroll.scroll_vertical, 0, "%s: the scroll position of its scroll area" % what)
	var area := scroll.get_global_rect()
	for variable: String in VARIABLES[module]:
		var label := _name_label(box, variable, what)
		if label == null:
			continue
		var row := label.get_parent() as Control
		var rect := row.get_global_rect() if row != null else label.get_global_rect()
		expect(_encloses(area, rect), "%s: the row %s with its value (%s) is not fully inside the scroll area (%s)." % [what, variable, rect, area])
	var title := _labels_in(box)[0]
	expect_eq(title.text, module, "%s: its first visible label (the title)" % what)
	expect(_encloses(box.get_global_rect(), title.get_global_rect()), "%s: the title is not inside the box." % what)


## AC-13, C1: in the starting sandbox, the ForeignEvents box's names in the order of AC-1, each with its value, a new city's
## (A3: NORMAL, NORMAL, 100, 5, 100).
func _expect_foreign_rows(window: Vector2i) -> void:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return
	var box := _box(sandbox, "ForeignEvents")
	if box == null:
		return
	var what := "In a %d x %d window, the ForeignEvents box" % [window.x, window.y]
	var names: Array[String] = []
	for variable: String in FOREIGN_VARIABLES:
		var label := _name_label(box, variable, what)
		if label != null:
			names.append(label.text)
	expect_eq(names, FOREIGN_VARIABLES, "%s: its row names, in order" % what)
	var values := _value_labels(box)
	expect_eq(values.size(), 7, "%s: value labels (one per variable)" % what) # changed by spec 058 (A1): seven
	var texts: Array[String] = []
	for variable: String in FOREIGN_VARIABLES:
		texts.append((values[variable] as Label).text if values.has(variable) else "(none)")
	expect_eq(texts, FOREIGN_NEW_VALUES, "%s: the values of the starting city before any month step, in the order of AC-1" % what)


## A sandbox whose %City had ScheduleWorldEconomy(Recession) called, then one month step; null, with the problem reported,
## when a part is missing.
func _recession_sandbox() -> Control:
	var sandbox := open_sandbox()
	var city := _city(sandbox) if sandbox != null else null
	if city == null:
		return null
	if not city.has_method("ScheduleWorldEconomy"):
		problem("%City has no method ScheduleWorldEconomy(phase) (C4, Contract).")
		return null
	city.call("ScheduleWorldEconomy", RECESSION)
	if not advance_clock(sandbox, 10.0):
		return null
	return sandbox


## The Modules panel's ForeignEvents section of the sandbox's editor, unfolded and refreshed; null, with the problem reported.
func _foreign_section(sandbox: Node) -> FoldableContainer:
	var panel := _in_editor(sandbox, "ModulesPanel")
	if panel == null:
		return null
	var section := _section(panel, "ForeignEvents")
	if section == null:
		return null
	_unfold(section)
	if not panel.has_method("Refresh"):
		problem("%ModulesPanel has no method Refresh().")
		return null
	panel.call("Refresh")
	return section

