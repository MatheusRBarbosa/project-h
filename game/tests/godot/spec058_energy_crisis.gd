extends "res://tests/godot/spec052_internal_events.gd"
## Spec 058 - Energy crisis: the criteria about the game. AC-17 (chance events off, D-171): after the City node's
## ScheduleEnergyCrisis() and one month step, the sandbox's ForeignEvents box shows energy_crisis true and
## energy_crisis_forecast false, and the Economy box utility_import_price 30; at 1152 x 648 and at 1920 x 1080 the
## ForeignEvents box shows its seven rows without scrolling, and every box's row spacing is what it was before this spec
## (2, spec 039 G3d as restated by spec 052, D-181); the editor's Modules panel lists the two values after tourism_factor.
## Also A7 (the City node's ScheduleEnergyCrisis() is a method with no parameter, not an inspector property; the panel shows
## the crisis too), A9 (the Modules card's scroll area reserves its vertical scrollbar's strip at every width: Godot's
## Reserve mode) and A1 (nothing is saved between launches: a relaunch shows no crisis).
##
## Built on the checks of specs 007, 011, 033 to 052 and 067 (_boxes_sandbox, _the_boxes, _box, _expect_rows_fit,
## _rows_container_of, _refresh_boxes, _box_value, _foreign_section, _section_value, _in_editor, _section, _city, _schedule,
## _scheduled_sandbox, _panel_showing), read exactly as there. The variables each box lists are spec011's VARIABLES
## (restated by spec 058 with the seven of ForeignEvents).
##
## As the spec says: "One month step" is %ClockBar.Advance(10) on the sandbox (advance_clock in checks.gd); the check base
## turns chance events off on every City node (D-171), so W3 never draws here and only the scheduled crisis happens, which
## ScheduleEnergyCrisis allows whether chance events are on or off (A7). The sandbox's world economy is normal, so the
## doubled price is 15 x 200 / 100 = 30.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec058_energy_crisis.gd

## A1: the seven ForeignEvents values in order (spec 051's five, then spec 058's two).
const ENERGY_VARIABLES: Array[String] = ["energy_crisis", "energy_crisis_forecast"]

## A3: the import price during a crisis when the world economy is normal.
const CRISIS_IMPORT_PRICE := "30"

const ENERGY_CRISIS_CHECKS: Array[String] = [
	"AC17_A7_the_sandboxs_City_node_has_the_method_ScheduleEnergyCrisis_with_no_parameter",
	"AC17_after_ScheduleEnergyCrisis_and_one_month_step_the_ForeignEvents_box_shows_energy_crisis_true_and_energy_crisis_forecast_false",
	"AC17_after_ScheduleEnergyCrisis_and_one_month_step_the_Economy_box_shows_utility_import_price_30",
	"AC17_after_ScheduleEnergyCrisis_alone_the_ForeignEvents_box_shows_energy_crisis_false_and_energy_crisis_forecast_true",
	"AC17_at_1920_by_1080_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar",
	"AC17_at_1152_by_648_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar",
	"AC17_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before",
	"AC17_at_1152_by_648_every_boxs_rows_are_2_apart_as_before",
	"AC17_on_a_new_launch_the_ForeignEvents_section_lists_energy_crisis_and_energy_crisis_forecast_after_tourism_factor_both_false",
	"AC17_after_ScheduleEnergyCrisis_and_one_month_step_the_ForeignEvents_section_shows_energy_crisis_true",
	"A9_at_1920_by_1080_the_Modules_cards_scroll_area_reserves_its_vertical_scrollbar",
	"A9_at_1152_by_648_the_Modules_cards_scroll_area_reserves_its_vertical_scrollbar",
	"A7_the_City_node_has_no_inspector_property_for_the_energy_crisis",
	"A1_after_a_relaunch_the_ForeignEvents_section_shows_energy_crisis_false",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in ENERGY_CRISIS_CHECKS:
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


# --- AC-17, A7: the City node, the boxes and the panel ---------------------------------------------

## A7, Contract: "CityNode.ScheduleEnergyCrisis(), calling the above", a method with no parameter, not a property.
func AC17_A7_the_sandboxs_City_node_has_the_method_ScheduleEnergyCrisis_with_no_parameter() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	expect(city.has_method("ScheduleEnergyCrisis"), "%City has no method ScheduleEnergyCrisis() (A7, Contract).")
	for property: Dictionary in city.get_property_list():
		expect(property["name"] != "ScheduleEnergyCrisis", "%City has a property ScheduleEnergyCrisis; A7: a method, not a property.")
	for method: Dictionary in city.get_method_list():
		if method["name"] == "ScheduleEnergyCrisis":
			expect_eq((method["args"] as Array).size(), 0, "The number of parameters of %City.ScheduleEnergyCrisis()")


func AC17_after_ScheduleEnergyCrisis_and_one_month_step_the_ForeignEvents_box_shows_energy_crisis_true_and_energy_crisis_forecast_false() -> void:
	var sandbox := await _scheduled_sandbox("ScheduleEnergyCrisis", 1)
	if sandbox == null or not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "ForeignEvents", "energy_crisis"), "true",
			"ForeignEvents box: energy_crisis after %City.ScheduleEnergyCrisis() and one month step")
	expect_eq(_box_value(sandbox, "ForeignEvents", "energy_crisis_forecast"), "false",
			"ForeignEvents box: energy_crisis_forecast after %City.ScheduleEnergyCrisis() and one month step")


func AC17_after_ScheduleEnergyCrisis_and_one_month_step_the_Economy_box_shows_utility_import_price_30() -> void:
	var sandbox := await _scheduled_sandbox("ScheduleEnergyCrisis", 1)
	if sandbox == null or not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "Economy", "utility_import_price"), CRISIS_IMPORT_PRICE,
			"Economy box: utility_import_price after %City.ScheduleEnergyCrisis() and one month step (A3: 15 x 200 / 100)")
	expect_eq(_box_value(sandbox, "Economy", "utility_export_price"), "5",
			"Economy box: utility_export_price after %City.ScheduleEnergyCrisis() and one month step (A4: unchanged)")


## A1, A7: the forecast is set at once, before any month step.
func AC17_after_ScheduleEnergyCrisis_alone_the_ForeignEvents_box_shows_energy_crisis_false_and_energy_crisis_forecast_true() -> void:
	var sandbox := await _scheduled_sandbox("ScheduleEnergyCrisis", 0)
	if sandbox == null or not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "ForeignEvents", "energy_crisis"), "false",
			"ForeignEvents box: energy_crisis right after %City.ScheduleEnergyCrisis()")
	expect_eq(_box_value(sandbox, "ForeignEvents", "energy_crisis_forecast"), "true",
			"ForeignEvents box: energy_crisis_forecast right after %City.ScheduleEnergyCrisis()")


func AC17_at_1920_by_1080_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar() -> void:
	await _expect_seven_rows_fit(BIG)


func AC17_at_1152_by_648_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar() -> void:
	await _expect_seven_rows_fit(SMALL)


func AC17_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before() -> void:
	await _expect_row_separation(BIG)


func AC17_at_1152_by_648_every_boxs_rows_are_2_apart_as_before() -> void:
	await _expect_row_separation(SMALL)


## AC-17: "The editor's Modules panel lists the two values after tourism_factor": the section's labels end with tourism_factor
## and its value, then the two new names, each followed by a new city's value, and nothing after them (no method).
func AC17_on_a_new_launch_the_ForeignEvents_section_lists_energy_crisis_and_energy_crisis_forecast_after_tourism_factor_both_false() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	var section := _foreign_section(sandbox)
	if section == null:
		return
	var texts: Array[String] = []
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and label.text != "":
			texts.append(label.text)
	expect_eq(texts, ["world_economy", "WorldEconomy.NORMAL", "forecast", "WorldEconomy.NORMAL", "price_factor", "100",
			"immigrants", "5", "tourism_factor", "100", "energy_crisis", "false", "energy_crisis_forecast", "false"] as Array[String],
			"The texts of the ForeignEvents section on a new launch: each variable then its value, and no method")


func AC17_after_ScheduleEnergyCrisis_and_one_month_step_the_ForeignEvents_section_shows_energy_crisis_true() -> void:
	var sandbox := await _scheduled_sandbox("ScheduleEnergyCrisis", 1)
	if sandbox == null:
		return
	var section := _foreign_section(sandbox)
	if section == null:
		return
	expect_eq(_section_value(section, "energy_crisis"), "true",
			"Modules panel, ForeignEvents: energy_crisis after %City.ScheduleEnergyCrisis() and one month step")
	expect_eq(_section_value(section, "energy_crisis_forecast"), "false",
			"Modules panel, ForeignEvents: energy_crisis_forecast after %City.ScheduleEnergyCrisis() and one month step")


# --- A9: the Modules card's scroll area -----------------------------------------------------------

func A9_at_1920_by_1080_the_Modules_cards_scroll_area_reserves_its_vertical_scrollbar() -> void:
	await _expect_reserved_scrollbar(BIG)


func A9_at_1152_by_648_the_Modules_cards_scroll_area_reserves_its_vertical_scrollbar() -> void:
	await _expect_reserved_scrollbar(SMALL)


## A9: the ScrollContainer that holds the panel's sections keeps its vertical scrollbar's strip at every width (Reserve mode).
func _expect_reserved_scrollbar(window: Vector2i) -> void:
	var panel := await _panel_showing(window, ["ForeignEvents"])
	if panel == null:
		return
	var what := "In a %d x %d window, the Modules card" % [window.x, window.y]
	var scroll := _modules_scroll(panel, what)
	if scroll == null:
		return
	expect_eq(scroll.vertical_scroll_mode, ScrollContainer.SCROLL_MODE_RESERVE,
			"%s: the vertical scroll mode of its scroll area (A9: Reserve, %d)" % [what, ScrollContainer.SCROLL_MODE_RESERVE])


## The ScrollContainer of %ModulesPanel that holds its FoldableContainer sections; null, with the problem reported.
func _modules_scroll(panel: Node, what: String) -> ScrollContainer:
	for node in panel.find_children("*", "ScrollContainer", true, false):
		var scroll := node as ScrollContainer
		if not scroll.find_children("*", "FoldableContainer", true, false).is_empty():
			return scroll
	problem("%s: %%ModulesPanel has no ScrollContainer holding its sections." % what)
	return null


# --- A7, A1 ---------------------------------------------------------------------------------------

## A7: "Nothing in the game calls either, and the player cannot": nothing about the energy crisis is in the City node's inspector.
func A7_the_City_node_has_no_inspector_property_for_the_energy_crisis() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	for property: Dictionary in city.get_property_list():
		var name: String = property["name"]
		if (int(property["usage"]) & PROPERTY_USAGE_EDITOR) == 0:
			continue
		var lower := name.to_lower()
		for word in ["energy", "monthsleft", "importfactor"]:
			expect(not lower.contains(word), "%%City has the inspector property %s (A7: nothing about the energy crisis is in the inspector)." % name)


## A1: "Nothing is saved between launches" (D-046): a crisis started in a first sandbox, then a new copy after it is freed.
func A1_after_a_relaunch_the_ForeignEvents_section_shows_energy_crisis_false() -> void:
	var first := await _scheduled_sandbox("ScheduleEnergyCrisis", 1)
	if first == null:
		return
	var before := _foreign_section(first)
	if before == null:
		return
	expect_eq(_section_value(before, "energy_crisis"), "true", "Setup: ForeignEvents energy_crisis after the scheduled crisis")
	first.get_parent().remove_child(first)
	first.free()

	var second := open_sandbox()
	var again := _foreign_section(second) if second != null else null
	if again == null:
		return
	expect_eq(_section_value(again, "energy_crisis"), "false", "ForeignEvents: energy_crisis after a relaunch")
	expect_eq(_section_value(again, "energy_crisis_forecast"), "false", "ForeignEvents: energy_crisis_forecast after a relaunch")


# --- Helpers ---------------------------------------------------------------------------------------

## AC-17: the ForeignEvents box lists the seven values (spec011's VARIABLES) and shows them all without scrolling.
func _expect_seven_rows_fit(window: Vector2i) -> void:
	expect_eq(VARIABLES["ForeignEvents"].size(), 7, "Setup: the ForeignEvents rows the box checks follow (spec011's VARIABLES)")
	expect_eq(str((VARIABLES["ForeignEvents"] as Array).slice(5)), str(ENERGY_VARIABLES),
			"Setup: the last two ForeignEvents rows (spec011's VARIABLES)")
	await _expect_rows_fit(window, "ForeignEvents")
