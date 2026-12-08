extends "res://tests/godot/spec051_sandbox_boxes.gd"
## Spec 067 - Long values on their own line: a Modules-panel value too long to sit beside its name shows in full on the line
## below. Amends spec 007 P4 and AC-20 (D-180).
##
## Every check builds its own copy of the sandbox (which holds the code editor, as spec 007's checks do since spec 011), laid
## out in a 1920 x 1080 window and again in a 1152 x 648 one: the picture scales to the window (spec 029, D-077), so in game
## units the same rule must give the same result in both (L7). The card is at its default width (260 units) unless a check
## drags the right divider.
##
## How the checks read the panel (the Contract: %ModulesPanel keeps its name and Refresh(); each variable row keeps one name
## label and one value label, theme variations ModuleMember and ModuleValue):
## - a row's name label is the visible ModuleMember label whose text is the variable's name, in that variable's section; its
##   value label is the first visible ModuleValue label after it in tree order (spec 007's checks read the value as the label
##   right after the name, so the name label must stay before its value label in tree order);
## - "on the name's line": the value label's vertical centre is the name label's, within 1 unit; "on its own line": the value
##   label's top is at or below the name label's bottom (within 0.5 unit);
## - "in full": the label's text, measured in the label's own font and size, is at most as wide as the room the label draws
##   text in (its width less its style box's left and right margins, within 0.5 unit); "cut with …": wider than that room, with
##   the label set to trim with an ellipsis at its end;
## - L1 "fits": the value's text width (plus its label's margins) is at most the room the row leaves beside the name: from the
##   name label's left edge to the values' right edge, less the name label's minimum width and the row's usual spacing (the
##   theme's HBoxContainer separation, 8 units, the spacing rows have today). Rows within 1 unit of the limit are left out, so
##   a rounding unit cannot decide a check;
## - "drag the right divider": set the last of the editor's HSplitContainer's split_offsets (the one between the code area and
##   %ModulesPanel, the panel's parent) the way a drag does: -W makes the card W units wide; a large positive offset drags it as
##   far right as it goes ("its narrowest"), where the container stops it at the card's minimum width;
## - "the card never scrolls sideways": every ScrollContainer in %ModulesPanel shows no horizontal scroll bar, sits at
##   scroll_horizontal 0 and holds content no wider than itself; and the card is as wide as dragged (or its minimum).
## A layout change needs frames, so like spec 051's box checks this script runs only its own checks (`_run_all` below),
## awaiting frames between steps.
##
## AC-7 is the form restated by spec 058 (2026-12-01): (a) with only ForeignEvents unfolded and the card dragged to its
## narrowest, no sideways scrolling at any width tried and the same minimum width with ForeignEvents' values on one line or
## two; (b) with only Population unfolded at its narrowest, %City.PopulationHappiness set to 1/3 and a refresh, happiness's
## value 0.3333333333333333 is on its own line and cut with … at its right end, the card's width unchanged, no sideways
## scrolling. Both parts hold before spec 058 is built as well.
##
## AC-9 is [Look, values Scriptable]: its checks passing means the geometry and theme values are right, not that the row looks
## right to a person.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec067_long_values.gd

## The card's default width (spec 007, Today).
const CARD_WIDTH := 260.0
## AC-6: the wider card.
const WIDE_CARD := 420.0
## How far right "drag to its narrowest" pushes the divider: far beyond any window.
const FAR_RIGHT := 100000
## "within 1 unit".
const UNIT := 1.0
## AC-7 (a): the widths tried on the way from 420 units down to the narrowest.
const WIDTHS_TRIED: Array[float] = [420.0, 380.0, 340.0, 300.0, 260.0, 220.0, 180.0, 160.0]

## AC-5's long maintenance cost and its text.
const LONG_COST := 123456789012.25
const LONG_COST_TEXT := "123456789012.25"
## AC-7 (b): happiness 1/3 and its text (18 characters, longer than every Population name).
const THIRD_TEXT := "0.3333333333333333"

const LONG_VALUE_CHECKS: Array[String] = [
	"AC1_at_1920_by_1080_world_economy_NORMAL_is_on_its_own_line_in_full_at_the_right_edge_of_price_factor_100",
	"AC1_at_1152_by_648_world_economy_NORMAL_is_on_its_own_line_in_full_at_the_right_edge_of_price_factor_100",
	"AC2_at_1920_by_1080_after_a_scheduled_recession_world_economy_and_forecast_show_RECESSION_on_their_own_lines_in_full",
	"AC2_at_1152_by_648_after_a_scheduled_recession_world_economy_and_forecast_show_RECESSION_on_their_own_lines_in_full",
	"AC3_at_1920_by_1080_surplus_mode_WASTE_is_on_its_own_line_in_full",
	"AC3_at_1152_by_648_surplus_mode_WASTE_is_on_its_own_line_in_full",
	"AC4_at_1920_by_1080_with_four_sections_unfolded_a_value_is_on_the_names_line_exactly_when_it_fits_beside_it",
	"AC4_at_1152_by_648_with_four_sections_unfolded_a_value_is_on_the_names_line_exactly_when_it_fits_beside_it",
	"AC4_at_1920_by_1080_count_budget_price_factor_immigrants_tourism_factor_stay_on_the_names_line_and_120_moves_below_intermediate_export_price",
	"AC4_at_1152_by_648_count_budget_price_factor_immigrants_tourism_factor_stay_on_the_names_line_and_120_moves_below_intermediate_export_price",
	"AC4_at_1920_by_1080_with_every_section_unfolded_the_card_widens_and_a_value_is_on_the_names_line_exactly_when_it_fits",
	"AC4_at_1152_by_648_with_every_section_unfolded_the_card_widens_and_a_value_is_on_the_names_line_exactly_when_it_fits",
	"AC5_at_1920_by_1080_a_refresh_moves_maintenance_cost_below_and_back_keeping_folding_and_scroll_offset",
	"AC5_at_1152_by_648_a_refresh_moves_maintenance_cost_below_and_back_keeping_folding_and_scroll_offset",
	"AC6_at_1920_by_1080_at_420_units_world_economy_is_on_the_names_line_in_full_and_back_at_260_on_its_own_line",
	"AC6_at_1152_by_648_at_420_units_world_economy_is_on_the_names_line_in_full_and_back_at_260_on_its_own_line",
	"AC7a_at_1920_by_1080_with_ForeignEvents_unfolded_the_card_never_scrolls_sideways_and_its_minimum_width_ignores_the_values",
	"AC7a_at_1152_by_648_with_ForeignEvents_unfolded_the_card_never_scrolls_sideways_and_its_minimum_width_ignores_the_values",
	"AC7b_at_1920_by_1080_at_the_narrowest_a_happiness_of_a_third_is_on_its_own_line_cut_with_an_ellipsis_and_the_card_keeps_its_width",
	"AC7b_at_1152_by_648_at_the_narrowest_a_happiness_of_a_third_is_on_its_own_line_cut_with_an_ellipsis_and_the_card_keeps_its_width",
	"AC8_at_1920_by_1080_every_box_value_is_on_its_names_line_and_world_economy_NORMAL_shows_in_full",
	"AC8_at_1152_by_648_every_box_value_is_on_its_names_line_and_world_economy_NORMAL_shows_in_full",
	"AC9_at_1920_by_1080_a_two_line_row_reads_as_one_row",
	"AC9_at_1152_by_648_a_two_line_row_reads_as_one_row",
	"AC9_at_1920_by_1080_a_value_on_its_own_line_is_jetbrains_mono_13_secondary_and_right_aligned",
	"AC9_at_1152_by_648_a_value_on_its_own_line_is_jetbrains_mono_13_secondary_and_right_aligned",
]


func _run_all() -> void:
	await process_frame
	_first_min_size = root.min_size
	for check in LONG_VALUE_CHECKS:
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


# --- AC-1 -----------------------------------------------------------------------------------------

func AC1_at_1920_by_1080_world_economy_NORMAL_is_on_its_own_line_in_full_at_the_right_edge_of_price_factor_100() -> void:
	await _expect_ac1(BIG)


func AC1_at_1152_by_648_world_economy_NORMAL_is_on_its_own_line_in_full_at_the_right_edge_of_price_factor_100() -> void:
	await _expect_ac1(SMALL)


func _expect_ac1(window: Vector2i) -> void:
	var panel := await _panel_showing(window, ["ForeignEvents"])
	if panel == null:
		return
	var what := "In a %d x %d window, ForeignEvents on a new launch" % [window.x, window.y]
	_expect_card_width(panel, CARD_WIDTH, what)
	var world := _row(panel, "ForeignEvents", "world_economy", what)
	var price := _row(panel, "ForeignEvents", "price_factor", what)
	if world.is_empty() or price.is_empty():
		return
	expect_eq(world["value"].text, "WorldEconomy.NORMAL", "%s: world_economy's value" % what)
	expect_eq(price["value"].text, "100", "%s: price_factor's value" % what)
	_expect_own_line(world, "%s: world_economy's value" % what)
	_expect_in_full(world["value"], "%s: world_economy's value" % what)
	_expect_name_line(price, "%s: price_factor's value (it fits)" % what)
	_expect_near(_text_right(world["value"]), _text_right(price["value"]),
			"%s: the right edge of world_economy's value against that of price_factor's 100" % what, UNIT)


# --- AC-2 -----------------------------------------------------------------------------------------

func AC2_at_1920_by_1080_after_a_scheduled_recession_world_economy_and_forecast_show_RECESSION_on_their_own_lines_in_full() -> void:
	await _expect_ac2(BIG)


func AC2_at_1152_by_648_after_a_scheduled_recession_world_economy_and_forecast_show_RECESSION_on_their_own_lines_in_full() -> void:
	await _expect_ac2(SMALL)


func _expect_ac2(window: Vector2i) -> void:
	var sandbox := await _editor_sandbox(window)
	if sandbox == null:
		return
	var city := _city(sandbox)
	if city == null:
		return
	if not city.has_method("ScheduleWorldEconomy"):
		problem("%City has no method ScheduleWorldEconomy(phase) (spec 051 C4).")
		return
	city.call("ScheduleWorldEconomy", RECESSION)
	if not advance_clock(sandbox, 10.0):
		return
	var panel := await _show_only(sandbox, ["ForeignEvents"])
	if panel == null:
		return
	var what := "In a %d x %d window, ForeignEvents after %%City.ScheduleWorldEconomy(Recession), one month step and a refresh" % [window.x, window.y]
	for variable: String in ["world_economy", "forecast"]:
		var row := _row(panel, "ForeignEvents", variable, what)
		if row.is_empty():
			continue
		expect_eq(row["value"].text, "WorldEconomy.RECESSION", "%s: %s's value" % [what, variable])
		_expect_own_line(row, "%s: %s's value" % [what, variable])
		_expect_in_full(row["value"], "%s: %s's value" % [what, variable])


# --- AC-3 -----------------------------------------------------------------------------------------

func AC3_at_1920_by_1080_surplus_mode_WASTE_is_on_its_own_line_in_full() -> void:
	await _expect_ac3(BIG)


func AC3_at_1152_by_648_surplus_mode_WASTE_is_on_its_own_line_in_full() -> void:
	await _expect_ac3(SMALL)


func _expect_ac3(window: Vector2i) -> void:
	var panel := await _panel_showing(window, ["Utilities"])
	if panel == null:
		return
	var what := "In a %d x %d window, Utilities unfolded" % [window.x, window.y]
	var row := _row(panel, "Utilities", "surplus_mode", what)
	if row.is_empty():
		return
	expect_eq(row["value"].text, "SurplusMode.WASTE", "%s: surplus_mode's value" % what)
	_expect_own_line(row, "%s: surplus_mode's value" % what)
	_expect_in_full(row["value"], "%s: surplus_mode's value" % what)


# --- AC-4 -----------------------------------------------------------------------------------------

## AC-4: Population, Economy, Utilities and ForeignEvents unfolded at the default width (Administration stays folded).
const AC4_SECTIONS: Array[String] = ["Population", "Economy", "Utilities", "ForeignEvents"]


func AC4_at_1920_by_1080_with_four_sections_unfolded_a_value_is_on_the_names_line_exactly_when_it_fits_beside_it() -> void:
	await _expect_rule(BIG, AC4_SECTIONS)


func AC4_at_1152_by_648_with_four_sections_unfolded_a_value_is_on_the_names_line_exactly_when_it_fits_beside_it() -> void:
	await _expect_rule(SMALL, AC4_SECTIONS)


func AC4_at_1920_by_1080_count_budget_price_factor_immigrants_tourism_factor_stay_on_the_names_line_and_120_moves_below_intermediate_export_price() -> void:
	await _expect_ac4_named(BIG)


func AC4_at_1152_by_648_count_budget_price_factor_immigrants_tourism_factor_stay_on_the_names_line_and_120_moves_below_intermediate_export_price() -> void:
	await _expect_ac4_named(SMALL)


func AC4_at_1920_by_1080_with_every_section_unfolded_the_card_widens_and_a_value_is_on_the_names_line_exactly_when_it_fits() -> void:
	await _expect_rule(BIG, MODULES, true)


func AC4_at_1152_by_648_with_every_section_unfolded_the_card_widens_and_a_value_is_on_the_names_line_exactly_when_it_fits() -> void:
	await _expect_rule(SMALL, MODULES, true)


## L1, L2, L3: every variable row of the unfolded `modules` has its value on the name's line when it fits beside the name and
## on its own line when it does not. With `every` (all nineteen sections), the card first widens past 260 units to fit
## Administration's method label.
func _expect_rule(window: Vector2i, modules: Array[String], every: bool = false) -> void:
	var panel := await _panel_showing(window, modules)
	if panel == null:
		return
	var what := "In a %d x %d window, with %s unfolded" % [window.x, window.y, "every section" if every else ", ".join(PackedStringArray(modules))]
	if every:
		expect(_card_width(panel) > CARD_WIDTH + UNIT,
				"%s: the card is %.1f units wide; AC-4: it widens to fit Administration's create_district(…)." % [what, _card_width(panel)])
	else:
		_expect_card_width(panel, CARD_WIDTH, what)
	var checked := 0
	for module: String in modules:
		for variable: String in VARIABLES.get(module, []):
			var row := _row(panel, module, variable, what)
			if row.is_empty():
				continue
			var slack := _slack(row)
			if absf(slack) < UNIT:
				continue
			checked += 1
			var label := "%s: %s.%s's value \"%s\" (%s by %.1f units)" % [what, module, variable, row["value"].text,
					"fits beside its name" if slack > 0 else "does not fit beside its name", absf(slack)]
			if slack > 0:
				_expect_name_line(row, label)
			else:
				_expect_own_line(row, label)
			_expect_in_full(row["value"], label)
	expect(checked > 0, "%s: no row could be checked." % what)


func _expect_ac4_named(window: Vector2i) -> void:
	var panel := await _panel_showing(window, AC4_SECTIONS)
	if panel == null:
		return
	var what := "In a %d x %d window, on a new launch with Population, Economy, Utilities and ForeignEvents unfolded" % [window.x, window.y]
	for pair: Array in [["Population", "count"], ["Economy", "budget"], ["ForeignEvents", "price_factor"],
			["ForeignEvents", "immigrants"], ["ForeignEvents", "tourism_factor"]]:
		var row := _row(panel, pair[0], pair[1], what)
		if not row.is_empty():
			_expect_name_line(row, "%s: %s.%s's value \"%s\"" % [what, pair[0], pair[1], row["value"].text])
	var export := _row(panel, "Economy", "intermediate_export_price", what)
	if export.is_empty():
		return
	expect_eq(export["value"].text, "120", "%s: intermediate_export_price's value" % what)
	_expect_own_line(export, "%s: intermediate_export_price's value 120 (L3: about 9 units are left beside the name)" % what)
	_expect_in_full(export["value"], "%s: intermediate_export_price's value 120" % what)


# --- AC-5 -----------------------------------------------------------------------------------------

## The sections unfolded besides Economy, so the card's content is taller than its scroll area and can be scrolled down.
const AC5_ALSO_UNFOLDED: Array[String] = ["Population", "Health", "Industry"]
## How far down the content is scrolled before each refresh.
const AC5_SCROLL := 60


func AC5_at_1920_by_1080_a_refresh_moves_maintenance_cost_below_and_back_keeping_folding_and_scroll_offset() -> void:
	await _expect_ac5(BIG)


func AC5_at_1152_by_648_a_refresh_moves_maintenance_cost_below_and_back_keeping_folding_and_scroll_offset() -> void:
	await _expect_ac5(SMALL)


func _expect_ac5(window: Vector2i) -> void:
	var sandbox := await _editor_sandbox(window)
	if sandbox == null:
		return
	var city := _city(sandbox)
	var unfolded: Array[String] = ["Economy"]
	unfolded.append_array(AC5_ALSO_UNFOLDED)
	var panel := await _show_only(sandbox, unfolded)
	if city == null or panel == null:
		return
	var what := "In a %d x %d window" % [window.x, window.y]
	var folding := _folding(panel)
	var scroll := _scroll_holding(_section(panel, "Economy"))
	if scroll == null:
		problem("%s: the Economy section is in no ScrollContainer of %%ModulesPanel." % what)
		return

	for step: Array in [[LONG_COST, LONG_COST_TEXT, false], [5.0, "5", true]]:
		var when := "%s, after %%City.EconomyMaintenanceCost = %s and a refresh" % [what, step[1]]
		scroll.scroll_vertical = AC5_SCROLL
		await _fit_settle()
		var offset := scroll.scroll_vertical
		if offset <= 0:
			problem("Setup: %s the card's content cannot be scrolled down (vertical offset %d); it should be taller than its area with Economy, Population, Health and Industry unfolded." % [what, offset])
			return
		_set_on(city, "EconomyMaintenanceCost", step[0])
		panel.call("Refresh")
		await _fit_settle()
		var row := _row(panel, "Economy", "maintenance_cost", when)
		if row.is_empty():
			return
		expect_eq(row["value"].text, step[1], "%s: maintenance_cost's value" % when)
		if step[2]:
			_expect_name_line(row, "%s: maintenance_cost's value" % when)
		else:
			_expect_own_line(row, "%s: maintenance_cost's value" % when)
			_expect_in_full(row["value"], "%s: maintenance_cost's value" % when)
		expect_eq(_folding(panel), folding, "%s: the folding of every section (title: folded)" % when)
		expect_eq(scroll.scroll_vertical, offset, "%s: the card's vertical scroll offset (it was %d before the refresh)" % [when, offset])


# --- AC-6 -----------------------------------------------------------------------------------------

func AC6_at_1920_by_1080_at_420_units_world_economy_is_on_the_names_line_in_full_and_back_at_260_on_its_own_line() -> void:
	await _expect_ac6(BIG)


func AC6_at_1152_by_648_at_420_units_world_economy_is_on_the_names_line_in_full_and_back_at_260_on_its_own_line() -> void:
	await _expect_ac6(SMALL)


func _expect_ac6(window: Vector2i) -> void:
	var panel := await _panel_showing(window, ["ForeignEvents"])
	if panel == null:
		return
	var what := "In a %d x %d window, ForeignEvents unfolded" % [window.x, window.y]
	if not await _drag_card_to(panel, WIDE_CARD, what):
		return
	var wide := _row(panel, "ForeignEvents", "world_economy", "%s, card dragged to 420 units" % what)
	if not wide.is_empty():
		_expect_name_line(wide, "%s, card dragged to 420 units: world_economy's value" % what)
		_expect_in_full(wide["value"], "%s, card dragged to 420 units: world_economy's value" % what)
	if not await _drag_card_to(panel, CARD_WIDTH, what):
		return
	var back := _row(panel, "ForeignEvents", "world_economy", "%s, card dragged back to 260 units" % what)
	if not back.is_empty():
		_expect_own_line(back, "%s, card dragged back to 260 units: world_economy's value" % what)
		_expect_in_full(back["value"], "%s, card dragged back to 260 units: world_economy's value" % what)


# --- AC-7 (restated by spec 058) ------------------------------------------------------------------

func AC7a_at_1920_by_1080_with_ForeignEvents_unfolded_the_card_never_scrolls_sideways_and_its_minimum_width_ignores_the_values() -> void:
	await _expect_ac7a(BIG)


func AC7a_at_1152_by_648_with_ForeignEvents_unfolded_the_card_never_scrolls_sideways_and_its_minimum_width_ignores_the_values() -> void:
	await _expect_ac7a(SMALL)


func AC7b_at_1920_by_1080_at_the_narrowest_a_happiness_of_a_third_is_on_its_own_line_cut_with_an_ellipsis_and_the_card_keeps_its_width() -> void:
	await _expect_ac7b(BIG)


func AC7b_at_1152_by_648_at_the_narrowest_a_happiness_of_a_third_is_on_its_own_line_cut_with_an_ellipsis_and_the_card_keeps_its_width() -> void:
	await _expect_ac7b(SMALL)


## (a) The minimum width read with ForeignEvents' values on the names' lines (card at 420 units, world_economy beside its name)
## is the width the card stops at when dragged to its narrowest, where the values are on their own lines; at every width tried
## the card is as wide as dragged (or that minimum) and never scrolls sideways.
func _expect_ac7a(window: Vector2i) -> void:
	var panel := await _panel_showing(window, ["ForeignEvents"])
	if panel == null:
		return
	var what := "In a %d x %d window, only ForeignEvents unfolded" % [window.x, window.y]
	if not await _drag_card_to(panel, WIDE_CARD, what):
		return
	var wide := _row(panel, "ForeignEvents", "world_economy", what)
	if wide.is_empty():
		return
	if not _on_name_line(wide):
		problem("Setup: %s, at 420 units world_economy's value is not on its name's line, so the minimum width with the values on one line cannot be read (AC-6)." % what)
		return
	var minimum_one_line := (panel as Control).get_combined_minimum_size().x

	for width: float in WIDTHS_TRIED:
		await _drag_divider(panel, -int(width))
		var at := "%s, card dragged to %d units" % [what, int(width)]
		_expect_near(_card_width(panel), maxf(width, minimum_one_line), "%s: the card's width (as dragged, or its minimum %.1f)" % [at, minimum_one_line], UNIT)
		_expect_no_sideways_scroll(panel, at)

	await _drag_divider(panel, FAR_RIGHT)
	var narrowest := "%s, card dragged to its narrowest" % what
	var row := _row(panel, "ForeignEvents", "world_economy", narrowest)
	if not row.is_empty():
		_expect_own_line(row, "%s: world_economy's value" % narrowest)
	_expect_near(_card_width(panel), minimum_one_line,
			"%s: the card's width, against its minimum width with the values on their names' lines" % narrowest, UNIT)
	_expect_near((panel as Control).get_combined_minimum_size().x, minimum_one_line,
			"%s: the card's minimum width with the values on their own lines, against that with the values on their names' lines" % narrowest, UNIT)
	_expect_no_sideways_scroll(panel, narrowest)


## (b) Only Population unfolded, the card at its narrowest; %City.PopulationHappiness = 1/3 and a refresh.
func _expect_ac7b(window: Vector2i) -> void:
	var sandbox := await _editor_sandbox(window)
	if sandbox == null:
		return
	var city := _city(sandbox)
	var panel := await _show_only(sandbox, ["Population"])
	if city == null or panel == null:
		return
	var what := "In a %d x %d window, only Population unfolded, card dragged to its narrowest" % [window.x, window.y]
	await _drag_divider(panel, FAR_RIGHT)
	var width_before := _card_width(panel)
	_set_on(city, "PopulationHappiness", 1.0 / 3.0)
	panel.call("Refresh")
	await _fit_settle()
	var when := "%s, after %%City.PopulationHappiness = 1/3 and a refresh" % what
	var row := _row(panel, "Population", "happiness", when)
	if row.is_empty():
		return
	expect_eq(row["value"].text, THIRD_TEXT, "%s: happiness's value" % when)
	_expect_own_line(row, "%s: happiness's value" % when)
	_expect_cut(row["value"], "%s: happiness's value" % when)
	_expect_near(_card_width(panel), width_before, "%s: the card's width, against its width before the refresh" % when, UNIT)
	_expect_no_sideways_scroll(panel, when)


# --- AC-8 -----------------------------------------------------------------------------------------

func AC8_at_1920_by_1080_every_box_value_is_on_its_names_line_and_world_economy_NORMAL_shows_in_full() -> void:
	await _expect_ac8(BIG)


func AC8_at_1152_by_648_every_box_value_is_on_its_names_line_and_world_economy_NORMAL_shows_in_full() -> void:
	await _expect_ac8(SMALL)


## L6: the sandbox's boxes keep one line per row.
func _expect_ac8(window: Vector2i) -> void:
	var sandbox: Control = await _starting_sandbox(window)
	if sandbox == null:
		return
	for box in _boxes(sandbox):
		var module := _title_of(box)
		var what := "In a %d x %d window, the %s box" % [window.x, window.y, module]
		var values := _value_labels(box)
		for variable: String in VARIABLES.get(module, []):
			var name_label := _name_label(box, variable, what)
			if name_label == null:
				continue
			if not values.has(variable):
				problem("%s: %s has no value label." % [what, variable])
				continue
			var row := {"name": name_label, "value": values[variable]}
			_expect_name_line(row, "%s: %s's value \"%s\"" % [what, variable, (values[variable] as Label).text])
	var foreign := _box(sandbox, "ForeignEvents")
	if foreign == null:
		return
	var foreign_values := _value_labels(foreign)
	if not foreign_values.has("world_economy"):
		problem("In a %d x %d window, the ForeignEvents box has no value beside world_economy." % [window.x, window.y])
		return
	var world: Label = foreign_values["world_economy"]
	expect_eq(world.text, "WorldEconomy.NORMAL", "In a %d x %d window, the ForeignEvents box: world_economy's value" % [window.x, window.y])
	_expect_in_full(world, "In a %d x %d window, the ForeignEvents box: world_economy's value" % [window.x, window.y])


# --- AC-9 [Look, values Scriptable] ---------------------------------------------------------------

func AC9_at_1920_by_1080_a_two_line_row_reads_as_one_row() -> void:
	await _expect_one_row(BIG)


func AC9_at_1152_by_648_a_two_line_row_reads_as_one_row() -> void:
	await _expect_one_row(SMALL)


func AC9_at_1920_by_1080_a_value_on_its_own_line_is_jetbrains_mono_13_secondary_and_right_aligned() -> void:
	await _expect_own_line_look(BIG)


func AC9_at_1152_by_648_a_value_on_its_own_line_is_jetbrains_mono_13_secondary_and_right_aligned() -> void:
	await _expect_own_line_look(SMALL)


## ForeignEvents on a new launch: world_economy and forecast take two lines each, price_factor, immigrants and tourism_factor
## one. The two-line row world_economy: its name at the left with the other names, its value right under it (top at the name's
## bottom, within 1 unit) and at the values' right edge (price_factor's), no separator drawn between them, and the usual spacing to the next row (forecast): the same gap as
## between the one-line rows immigrants and tourism_factor, within 1 unit.
func _expect_one_row(window: Vector2i) -> void:
	var panel := await _panel_showing(window, ["ForeignEvents"])
	if panel == null:
		return
	var what := "In a %d x %d window, ForeignEvents on a new launch" % [window.x, window.y]
	var world := _row(panel, "ForeignEvents", "world_economy", what)
	var forecast := _row(panel, "ForeignEvents", "forecast", what)
	var immigrants := _row(panel, "ForeignEvents", "immigrants", what)
	var tourism := _row(panel, "ForeignEvents", "tourism_factor", what)
	if world.is_empty() or forecast.is_empty() or immigrants.is_empty() or tourism.is_empty():
		return
	_expect_own_line(world, "%s: world_economy's value" % what)
	var name_rect: Rect2 = (world["name"] as Label).get_global_rect()
	var value_rect: Rect2 = (world["value"] as Label).get_global_rect()
	_expect_near(value_rect.position.y, name_rect.end.y, "%s: the top of world_economy's value against the bottom of its name" % what, UNIT)
	_expect_near(name_rect.position.x, (tourism["name"] as Label).get_global_rect().position.x,
			"%s: the left edge of world_economy's name against that of tourism_factor's name" % what, UNIT)
	var price := _row(panel, "ForeignEvents", "price_factor", what)
	if not price.is_empty():
		_expect_near(_text_right(world["value"]), _text_right(price["value"]),
				"%s: the right edge of world_economy's value against that of price_factor's (the values' right edge)" % what, UNIT)

	var section := _section(panel, "ForeignEvents")
	var band := Rect2(name_rect.position.x, name_rect.position.y, value_rect.end.x - name_rect.position.x, value_rect.end.y - name_rect.position.y)
	for node in section.find_children("*", "Control", true, false):
		var control := node as Control
		if control is Label or not control.is_visible_in_tree():
			continue
		if control is Separator or control.get_class() in ["HSeparator", "VSeparator", "Panel", "ColorRect", "TextureRect"]:
			var rect := control.get_global_rect()
			if rect.size.x > 0.0 and rect.size.y > 0.0 and band.grow(-0.5).intersects(rect):
				problem("%s: a %s (%s) is drawn within world_economy's row (%s); AC-9: no line between the name and the value." % [what, control.get_class(), rect, band])

	var usual: float = (tourism["name"] as Label).get_global_rect().position.y - _row_bottom(immigrants)
	var after_two: float = (forecast["name"] as Label).get_global_rect().position.y - _row_bottom(world)
	_expect_near(after_two, usual, "%s: the gap from world_economy's row to forecast's, against that between immigrants and tourism_factor" % what, UNIT)


func _expect_own_line_look(window: Vector2i) -> void:
	var panel := await _panel_showing(window, ["ForeignEvents"])
	if panel == null:
		return
	var what := "In a %d x %d window, ForeignEvents on a new launch" % [window.x, window.y]
	var world := _row(panel, "ForeignEvents", "world_economy", what)
	if world.is_empty():
		return
	_expect_own_line(world, "%s: world_economy's value" % what)
	var value: Label = world["value"]
	var at := "%s: world_economy's value on its own line" % what
	_expect_code_font(value.get_theme_font("font"), at)
	expect_eq(value.get_theme_font_size("font_size"), ROW_TEXT_SIZE, "%s, font size" % at)
	expect_colour(value.get_theme_color("font_color"), SECONDARY_TEXT, "%s, text colour" % at)
	expect(value.horizontal_alignment == HORIZONTAL_ALIGNMENT_RIGHT, "%s is not right-aligned." % at)
	expect_eq(String(value.theme_type_variation), "ModuleValue", "%s, theme type variation" % at)
	var name_label: Label = world["name"]
	expect_eq(String(name_label.theme_type_variation), "ModuleMember", "%s: world_economy's name label, theme type variation" % what)


# --- Helpers: the editor's Modules card -------------------------------------------------------------

## A copy of the sandbox laid out in a `window` window (1920 x 1080 game units), the city as the scene has it ("a new
## launch"). Null, with the problem reported, when it cannot be made.
func _editor_sandbox(window: Vector2i) -> Control:
	var sandbox: Control = await _fit_sandbox(window)
	if sandbox == null:
		return null
	if not sandbox.size.is_equal_approx(Vector2(DESIGN_SIZE)):
		problem("Setup: in a %d x %d window the sandbox is laid out at %s, not the %s game units of spec 029 R2." % [window.x, window.y, sandbox.size, DESIGN_SIZE])
		return null
	return sandbox


## %ModulesPanel of a new copy of the sandbox in a `window` window, with exactly `modules` unfolded, refreshed and laid out.
func _panel_showing(window: Vector2i, modules: Array[String]) -> Control:
	var sandbox := await _editor_sandbox(window)
	if sandbox == null:
		return null
	return await _show_only(sandbox, modules)


## Unfolds exactly `modules` (every other section folded), refreshes the panel and lets frames pass. %ModulesPanel, or null.
func _show_only(sandbox: Node, modules: Array[String]) -> Control:
	var panel := _in_editor(sandbox, "ModulesPanel") as Control
	if panel == null:
		return null
	if not panel.has_method("Refresh"):
		problem("%ModulesPanel has no method Refresh().")
		return null
	for node in panel.find_children("*", "FoldableContainer", true, false):
		var section := node as FoldableContainer
		section.folded = not modules.has(section.title)
	panel.call("Refresh")
	await _fit_settle()
	return panel


## The name and value labels of `variable`'s row in the section `module`: {name, value}; empty, with the problem reported.
func _row(panel: Node, module: String, variable: String, what: String) -> Dictionary:
	var section := _section(panel, module)
	if section == null:
		return {}
	if section.folded:
		problem("%s: the section %s is folded." % [what, module])
		return {}
	var labels: Array[Label] = []
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and label.text != "":
			labels.append(label)
	for index in labels.size():
		var label := labels[index]
		if String(label.theme_type_variation) != "ModuleMember" or label.text != variable:
			continue
		for after in range(index + 1, labels.size()):
			if String(labels[after].theme_type_variation) == "ModuleValue":
				return {"name": label, "value": labels[after]}
			if String(labels[after].theme_type_variation) == "ModuleMember":
				break
		problem("%s: %s.%s has no visible ModuleValue label after its name." % [what, module, variable])
		return {}
	var texts: Array[String] = []
	for label in labels:
		texts.append("%s:%s" % [label.theme_type_variation, label.text])
	problem("%s: the section %s shows no ModuleMember label %s; its labels are %s." % [what, module, variable, texts])
	return {}


func _on_name_line(row: Dictionary) -> bool:
	var name_rect: Rect2 = (row["name"] as Label).get_global_rect()
	var value_rect: Rect2 = (row["value"] as Label).get_global_rect()
	return absf(name_rect.get_center().y - value_rect.get_center().y) <= UNIT


func _on_own_line(row: Dictionary) -> bool:
	var name_rect: Rect2 = (row["name"] as Label).get_global_rect()
	var value_rect: Rect2 = (row["value"] as Label).get_global_rect()
	return value_rect.position.y >= name_rect.end.y - 0.5


func _expect_name_line(row: Dictionary, what: String) -> void:
	if not _on_name_line(row):
		problem("%s is not on its name's line: the value label is at %s, the name label at %s (vertical centres %.1f and %.1f)."
				% [what, (row["value"] as Label).get_global_rect(), (row["name"] as Label).get_global_rect(),
				(row["value"] as Label).get_global_rect().get_center().y, (row["name"] as Label).get_global_rect().get_center().y])


func _expect_own_line(row: Dictionary, what: String) -> void:
	if not _on_own_line(row):
		problem("%s is not on its own line: the value label is at %s, the name label at %s (its top is above the name's bottom)."
				% [what, (row["value"] as Label).get_global_rect(), (row["name"] as Label).get_global_rect()])


## The width of `text` in the label's own font and size.
func _text_width(label: Label, text: String) -> float:
	var font := label.get_theme_font("font")
	if font == null:
		return INF
	return font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, label.get_theme_font_size("font_size")).x


func _margins(label: Label) -> float:
	var style := label.get_theme_stylebox("normal")
	if style == null:
		return 0.0
	return style.get_margin(SIDE_LEFT) + style.get_margin(SIDE_RIGHT)


## The width the label draws its text in.
func _room(label: Label) -> float:
	return label.size.x - _margins(label)


## Where the label's text ends on the right, for a right-aligned label: its right edge less its style box's right margin.
func _text_right(label: Label) -> float:
	var style := label.get_theme_stylebox("normal")
	return label.get_global_rect().end.x - (style.get_margin(SIDE_RIGHT) if style != null else 0.0)


func _expect_in_full(label: Label, what: String) -> void:
	var needed := _text_width(label, label.text)
	var room := _room(label)
	if needed > room + 0.5:
		problem("%s, \"%s\", is not in full: it needs %.1f units but its label draws text in %.1f, so it is cut with …." % [what, label.text, needed, room])
	expect(label.visible_characters < 0 or label.visible_characters >= label.text.length(),
			"%s shows only %d of its characters." % [what, label.visible_characters])


## Cut with … at its right end: wider than its label, which trims with an ellipsis (3 and 4; 5 and 6 are their _FORCE forms).
func _expect_cut(label: Label, what: String) -> void:
	var needed := _text_width(label, label.text)
	var room := _room(label)
	expect(needed > room + 0.5, "%s, \"%s\", is not cut: it needs %.1f units and its label draws text in %.1f." % [what, label.text, needed, room])
	expect(label.text_overrun_behavior in [TextServer.OVERRUN_TRIM_ELLIPSIS, TextServer.OVERRUN_TRIM_WORD_ELLIPSIS, 5, 6],
			"%s is not cut with an ellipsis when too long (text_overrun_behavior is %d)." % [what, label.text_overrun_behavior])
	if "ellipsis_char" in label:
		expect_eq(label.get("ellipsis_char"), "…", "%s, the character it is cut with" % what)


## L1: how many units the row's value has to spare beside its name (negative when it does not fit). The row runs from the name
## label's left edge to the values' right edge; the name takes its minimum width, then the row's usual spacing.
func _slack(row: Dictionary) -> float:
	var name_label: Label = row["name"]
	var value_label: Label = row["value"]
	var spacing := float(name_label.get_theme_constant("separation", "HBoxContainer"))
	var row_width := value_label.get_global_rect().end.x - name_label.get_global_rect().position.x
	var room := row_width - name_label.get_combined_minimum_size().x - spacing
	return room - (_text_width(value_label, value_label.text) + _margins(value_label))


## The bottom of a row: the lower of its name label's and value label's bottoms.
func _row_bottom(row: Dictionary) -> float:
	return maxf((row["name"] as Label).get_global_rect().end.y, (row["value"] as Label).get_global_rect().end.y)


func _card_width(panel: Node) -> float:
	return (panel as Control).get_global_rect().size.x


func _expect_card_width(panel: Node, width: float, what: String) -> void:
	_expect_near(_card_width(panel), width, "%s: the card's width" % what, UNIT)


## The editor's columns: the HSplitContainer holding %ModulesPanel. Null, with the problem reported.
func _columns(panel: Node) -> SplitContainer:
	var split := panel.get_parent() as SplitContainer
	if split == null:
		problem("%ModulesPanel's parent is not a SplitContainer, so its divider cannot be dragged.")
	return split


## Drags the divider at the card's left edge (the last divider of the editor's columns) to `offset` and lets frames pass.
func _drag_divider(panel: Node, offset: int) -> void:
	var split := _columns(panel)
	if split == null:
		return
	var offsets: PackedInt32Array = split.split_offsets
	if offsets.is_empty():
		split.split_offset = offset
	else:
		offsets[offsets.size() - 1] = offset
		split.split_offsets = offsets
	await _fit_settle()


## Drags the card to `width` units; false, with the problem reported, when it does not end up that wide.
func _drag_card_to(panel: Node, width: float, what: String) -> bool:
	await _drag_divider(panel, -int(width))
	if absf(_card_width(panel) - width) > UNIT:
		problem("Setup: %s, the card dragged to %d units is %.1f units wide." % [what, int(width), _card_width(panel)])
		return false
	return true


## "The card never scrolls sideways".
func _expect_no_sideways_scroll(panel: Node, what: String) -> void:
	var scrolls := panel.find_children("*", "ScrollContainer", true, false)
	if scrolls.is_empty():
		problem("%s: %%ModulesPanel has no ScrollContainer." % what)
	for node in scrolls:
		var scroll := node as ScrollContainer
		expect(not scroll.get_h_scroll_bar().visible, "%s: the card shows a horizontal scroll bar." % what)
		expect_eq(scroll.scroll_horizontal, 0, "%s: the card's horizontal scroll offset" % what)
		for child in scroll.get_children():
			if child is Control and not (child is ScrollBar) and (child as Control).visible:
				var content := child as Control
				expect(content.size.x <= scroll.size.x + 0.5,
						"%s: the card's content is %.1f units wide in a %.1f-unit scroll area, so it reaches past the card." % [what, content.size.x, scroll.size.x])


## The ScrollContainer that holds `node`, or null.
func _scroll_holding(node: Node) -> ScrollContainer:
	var at := node.get_parent() if node != null else null
	while at != null:
		if at is ScrollContainer:
			return at as ScrollContainer
		at = at.get_parent()
	return null


## Every section's folding, by title.
func _folding(panel: Node) -> Dictionary:
	var folding := {}
	for node in panel.find_children("*", "FoldableContainer", true, false):
		var section := node as FoldableContainer
		folding[section.title] = section.folded
	return folding
