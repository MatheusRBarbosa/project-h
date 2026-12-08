extends "res://tests/godot/spec048_tourism.gd"
## Spec 049 - Natural events: a rare earthquake, forecast one month ahead, collapses buildings, starts fires and causes
## passing spikes. The criteria about the game: AC-20 (on the City stage, %City.ScheduleEarthquake(3) and the next month
## step: within one frame %Buildings holds as many houses, shops and workshops as their counts, every fire carries its flame
## marker, and the camera shakes for 1.5 real seconds, by 1 % of its distance, then stands exactly where it was; at 4x too;
## no shake without an earthquake), AC-21 (no inspector property for natural events; a relaunch starts with no count and no
## forecast), AC-22 (the Modules panel's NaturalEvents section), and B6 and B8 on the City node (ScheduleEarthquake and
## SetChanceEventsOn are methods, not inspector properties). AC-23 (the sandbox's eighteen boxes) is in
## spec049_sandbox_boxes.gd; the Scripting criteria are in game/tests/ProjectH.Scripting.Tests (NaturalEvents/,
## CodeAssistance/NaturalEventsCodeAssistTests.cs).
##
## This script extends spec 048's checks for their City-stage helpers and, through them, those of specs 047 to 007
## (_stage_node, _frame, _pass, _houses, _live, _is_live, _markers, _marker_over, _positions, _cell, _v, _stage_editor,
## _exported, _section, _sections, _unfold, _texts_in, _value_next_to, _refresh, _panel_at_zero, _open_sandbox, _strings,
## SECTION_TEXTS, HOUSE, WORKSHOP, FLAME, MARKER_ACROSS_TOLERANCE). Like them, it runs only its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order, 100 people, the clock at 1x at the very start of its first month; the check base turns chance
##   events off on every City node as it enters the tree (B8, checks.gd), so the only earthquake is the one scheduled;
## - "lets the next month begin" is frames until %ClockBar raises MonthBegan; the step runs inside the frame's clock advance,
##   after the stage's _process, so the camera's place read after that frame is its place "before the step";
## - "real seconds after the step" pass in frames of SHAKE_FRAME (0.05 s): the stage's _process, then %ClockBar.Advance, as
##   _frame does; the camera's place is read after each frame. "Between 0.1 and 0.5 real seconds" are the frames whose time
##   since the step is from 0.1 to 0.5; "during the 1.5 real seconds" every frame up to 1.5; "exactly where it was" within
##   EXACT (1 mm);
## - a strength-3 earthquake on the starting city collapses max(1, round(20 x 9 / 100)) = 2 buildings and starts 3 fires on
##   houses still standing (B2); the fires start at stage 1 and grow only 4 clock seconds later, so right after the step
##   exactly 3 flame markers stand, each over a standing house;
## - "zoomed in four wheel notches" is four wheel steps up with the mouse at CITY_POINT (spec 027's point over the city, left
##   of the editor window): 170 x 0.85^4 = 88.74 m; the camera's distance is read from %Camera, as the length from it to
##   where its forward ray meets the ground (the rig's focus);
## - "after a relaunch" is a new copy of the City stage after the first is freed.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec049_natural_events.gd

## C2 (D-172): the shake's view constants, written here from the spec.
const SHAKE_SECONDS := 1.5
const SHAKE_PER_DISTANCE := 0.01

## CameraRig: the starting distance and one wheel notch.
const START_DISTANCE := 170.0
const ZOOM_STEP := 0.85

const SHAKE_FRAME := 0.05
const EXACT := 0.001

## Spec 027: a point of the window over the city, left of the editor window.
const CITY_POINT := Vector2(40, 324)

const SHOP := "res://assets/models/buildings/building_shop_small.glb"

## A strength-3 earthquake on the starting city (B2): max(1, round(20 x 9 / 100)) collapses and 3 fires.
const STRONG_LOST := 2
const STRONG_FIRES := 3

const EVENTS_CHECKS: Array[String] = [
	"AC20_within_one_frame_of_the_step_Buildings_holds_as_many_houses_shops_and_workshops_as_their_counts_two_houses_fewer",
	"AC20_C1_with_shops_and_workshops_too_Buildings_follows_every_count_and_two_buildings_are_gone",
	"AC20_within_one_frame_of_the_step_three_flame_markers_stand_each_over_a_standing_house",
	"AC20_at_170_m_in_every_frame_from_0_1_to_0_5_real_seconds_after_the_step_the_camera_is_more_than_0_5_m_from_its_place",
	"AC20_at_170_m_during_the_1_5_real_seconds_after_the_step_the_camera_is_never_more_than_1_7_m_from_its_place",
	"AC20_at_170_m_two_real_seconds_after_the_step_the_camera_is_exactly_where_it_was",
	"AC20_zoomed_in_four_notches_the_shake_is_at_most_1_percent_of_the_distance_and_more_than_0_25_85ths_from_0_1_to_0_5_s",
	"AC20_at_4x_the_shake_still_lasts_1_5_real_seconds_and_ends_exactly_where_it_began",
	"AC20_a_month_step_without_an_earthquake_does_not_move_the_camera",
	"AC21_the_City_node_has_no_inspector_property_for_natural_events",
	"AC21_after_a_relaunch_the_Modules_panel_shows_earthquake_count_0_and_earthquake_forecast_false",
	"AC22_the_Modules_panel_has_a_NaturalEvents_section_right_after_Tourism",
	"AC22_the_NaturalEvents_section_lists_the_six_variables_of_AC1_and_no_methods",
	"AC6_B6_B8_the_City_node_has_the_methods_ScheduleEarthquake_and_SetChanceEventsOn",
	"AC6_B6_City_ScheduleEarthquake_2_shows_earthquake_forecast_true_and_forecast_strength_2_in_the_Modules_panel",
]


func _run_all() -> void:
	await process_frame
	for check in EVENTS_CHECKS:
		_problems = PackedStringArray()
		use_default_window_size()
		_release_mouse_buttons()
		print("##BEGIN|%s" % check)
		call(check)
		_report(check)
		for child in root.get_children():
			child.queue_free()
		await process_frame
		_delete_check_folders()
	if _check_folders_root != "":
		DirAccess.remove_absolute(_check_folders_root)
		DirAccess.remove_absolute(_check_folders_root.get_base_dir())
	print("##DONE|%d|%d" % [_ran, _failed])
	quit(1 if _failed > 0 else 0)


# --- AC-20: the buildings and the fires ----------------------------------------------------------------

func AC20_within_one_frame_of_the_step_Buildings_holds_as_many_houses_shops_and_workshops_as_their_counts_two_houses_fewer() -> void:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	var buildings := _stage_node(stage, "Buildings")
	if city == null or buildings == null:
		return
	expect_eq(_houses(buildings).size(), 20, "Setup: houses in %Buildings at launch")
	if not _schedule(city, 3) or not _to_the_month_step(stage):
		return
	_frame(stage, SHAKE_FRAME)
	_expect_buildings_follow_counts(city, buildings, "within one frame of the month step")
	expect_eq(city.get("HousingBuildingCount"), 20 - STRONG_LOST, "%City.HousingBuildingCount after a strength-3 earthquake on the starting city")


## C1: collapsed buildings disappear at the next refresh, whatever their type: the starting city with 2 shops and 2
## workshops set in the inspector (24 standing buildings, max(1, round(24 x 9 / 100)) = 2 collapses).
func AC20_C1_with_shops_and_workshops_too_Buildings_follows_every_count_and_two_buildings_are_gone() -> void:
	var stage := open_city_stage(func(copy: Node) -> void:
		var node := copy.get_node_or_null("%City")
		if node != null:
			node.set("CommercialBuildingCount", 2)
			node.set("IndustryBuildingCount", 2))
	var city := _stage_node(stage, "City")
	var buildings := _stage_node(stage, "Buildings")
	if city == null or buildings == null:
		return
	_frame(stage, SHAKE_FRAME)
	var before := _count_kinds(buildings)
	expect_eq(before, {"houses": 20, "shops": 2, "workshops": 2}, "Setup: houses, shops and workshops in %Buildings at launch")
	if not _schedule(city, 3) or not _to_the_month_step(stage):
		return
	_frame(stage, SHAKE_FRAME)
	_expect_buildings_follow_counts(city, buildings, "within one frame of the month step")
	var after := _count_kinds(buildings)
	expect_eq(int(after["houses"]) + int(after["shops"]) + int(after["workshops"]), 24 - STRONG_LOST,
			"Houses, shops and workshops in %%Buildings after a strength-3 earthquake on 24 of them (%s)" % [after])


func AC20_within_one_frame_of_the_step_three_flame_markers_stand_each_over_a_standing_house() -> void:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	var buildings := _stage_node(stage, "Buildings")
	if city == null or buildings == null:
		return
	expect(_markers(stage).is_empty(), "Setup: a flame marker stands on the City stage before any fire.")
	if not _schedule(city, 3) or not _to_the_month_step(stage):
		return
	_frame(stage, SHAKE_FRAME)
	var markers := _markers(stage)
	expect_eq(markers.size(), STRONG_FIRES, "Flame markers on the City stage within one frame of a strength-3 earthquake (markers at %s)" % _positions(markers))
	var houses := _houses(buildings)
	for marker in markers:
		var over := false
		for id: int in houses:
			var at: Vector3 = houses[id]
			if Vector2(marker.global_position.x - at.x, marker.global_position.z - at.z).length() <= MARKER_ACROSS_TOLERANCE:
				over = true
				break
		expect(over, "The flame marker at %s stands over no house standing in %%Buildings." % _v(marker.global_position))


# --- AC-20: the camera shake -----------------------------------------------------------------------------

func AC20_at_170_m_in_every_frame_from_0_1_to_0_5_real_seconds_after_the_step_the_camera_is_more_than_0_5_m_from_its_place() -> void:
	var shake := _shake_at_start(3, 0, 0.5)
	if shake.is_empty():
		return
	expect(absf(float(shake["distance"]) - START_DISTANCE) <= 0.01, "Setup: the camera is %.3f m from its focus at launch; expected 170." % float(shake["distance"]))
	for sample: Vector2 in shake["samples"]:
		if sample.x >= 0.1 - 1e-6 and sample.x <= 0.5 + 1e-6:
			expect(sample.y > 0.5, "%.2f real seconds after the step the camera is %.3f m from its place before the step; more than 0.5 expected." % [sample.x, sample.y])


func AC20_at_170_m_during_the_1_5_real_seconds_after_the_step_the_camera_is_never_more_than_1_7_m_from_its_place() -> void:
	var shake := _shake_at_start(3, 0, SHAKE_SECONDS)
	if shake.is_empty():
		return
	var limit := SHAKE_PER_DISTANCE * START_DISTANCE
	for sample: Vector2 in shake["samples"]:
		expect(sample.y <= limit + EXACT, "%.2f real seconds after the step the camera is %.3f m from its place before the step; at most %.2f." % [sample.x, sample.y, limit])


func AC20_at_170_m_two_real_seconds_after_the_step_the_camera_is_exactly_where_it_was() -> void:
	var shake := _shake_at_start(3, 0, 2.0)
	if shake.is_empty():
		return
	var samples: Array = shake["samples"]
	var moved := false
	for sample: Vector2 in samples:
		if sample.y > EXACT:
			moved = true
	expect(moved, "The camera never left its place after the strength-3 earthquake: there was no shake.")
	var last: Vector2 = samples[-1]
	expect(last.y <= EXACT, "2 real seconds after the step the camera is %.4f m from its place before the step; it must be exactly there." % last.y)
	var stage: Node = shake["stage"]
	var camera := _stage_node(stage, "Camera") as Camera3D
	if camera != null:
		var forward := -camera.global_transform.basis.z.normalized()
		var before_forward: Vector3 = shake["forward"]
		expect(forward.distance_to(before_forward) <= 1e-4, "2 real seconds after the step the camera looks along %s; before the step it looked along %s." % [forward, before_forward])


## "With the camera zoomed in before the step (for example four wheel notches, to 88.74 m), it is never more than 0.01 x its
## distance away, and more than 0.25 / 85 x its distance away in every frame between 0.1 and 0.5 real seconds."
func AC20_zoomed_in_four_notches_the_shake_is_at_most_1_percent_of_the_distance_and_more_than_0_25_85ths_from_0_1_to_0_5_s() -> void:
	var shake := _shake_at_start(3, 4, SHAKE_SECONDS)
	if shake.is_empty():
		return
	var distance: float = shake["distance"]
	var zoomed := START_DISTANCE * pow(ZOOM_STEP, 4)
	if absf(distance - zoomed) > 0.05:
		problem("Setup: after four wheel notches the camera is %.3f m from its focus; expected %.2f." % [distance, zoomed])
		return
	for sample: Vector2 in shake["samples"]:
		expect(sample.y <= SHAKE_PER_DISTANCE * distance + EXACT,
				"Zoomed to %.2f m, %.2f real seconds after the step the camera is %.3f m from its place; at most %.3f." % [distance, sample.x, sample.y, SHAKE_PER_DISTANCE * distance])
		if sample.x >= 0.1 - 1e-6 and sample.x <= 0.5 + 1e-6:
			expect(sample.y > 0.25 / 85.0 * distance,
					"Zoomed to %.2f m, %.2f real seconds after the step the camera is %.3f m from its place; more than %.3f expected." % [distance, sample.x, sample.y, 0.25 / 85.0 * distance])


func AC20_at_4x_the_shake_still_lasts_1_5_real_seconds_and_ends_exactly_where_it_began() -> void:
	var shake := _shake_at_start(3, 0, 2.0, 2)
	if shake.is_empty():
		return
	for sample: Vector2 in shake["samples"]:
		if sample.x >= 0.1 - 1e-6 and sample.x <= 1.3 + 1e-6:
			expect(sample.y > EXACT, "At 4x, %.2f real seconds after the step the camera is back at its place (%.4f m off); the shake lasts 1.5 real seconds." % [sample.x, sample.y])
		if sample.x >= SHAKE_SECONDS + SHAKE_FRAME - 1e-6:
			expect(sample.y <= EXACT, "At 4x, %.2f real seconds after the step the camera is %.4f m from its place before the step; it must be exactly there." % [sample.x, sample.y])


func AC20_a_month_step_without_an_earthquake_does_not_move_the_camera() -> void:
	var shake := _shake_at_start(0, 0, 2.0)
	if shake.is_empty():
		return
	for sample: Vector2 in shake["samples"]:
		expect(sample.y <= EXACT, "With no earthquake, %.2f real seconds after the month step the camera is %.4f m from its place before it." % [sample.x, sample.y])


# --- AC-21, AC-22: the City node and the Modules panel ---------------------------------------------------

func AC21_the_City_node_has_no_inspector_property_for_natural_events() -> void:
	var city := _stage_node(open_city_stage(), "City")
	if city == null:
		return
	for property: Dictionary in _exported(city):
		var name: String = property["name"]
		var lower := name.to_lower()
		for word in ["natural", "earthquake", "quake", "forecast", "chance", "tourismmonths", "tourismcut"]:
			expect(not lower.contains(word), "%%City has the inspector property %s (C3: nothing about natural events is in the inspector)." % name)
	for property: Dictionary in city.get_property_list():
		var name: String = property["name"]
		if name in ["ScheduleEarthquake", "SetChanceEventsOn", "ChanceEventsOn"] and (int(property["usage"]) & PROPERTY_USAGE_EDITOR) != 0:
			problem("%%City shows %s in the inspector; B6 and B8: it is a method, not an inspector property." % name)


func AC21_after_a_relaunch_the_Modules_panel_shows_earthquake_count_0_and_earthquake_forecast_false() -> void:
	var first := open_city_stage()
	var city := _stage_node(first, "City")
	if city == null:
		return
	if not _schedule(city, 1) or not _to_the_month_step(first):
		return
	var panel := _unique(_stage_editor(first), "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "NaturalEvents")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "NaturalEvents", "earthquake_count"), "1", "Setup: NaturalEvents earthquake_count after the scheduled earthquake struck")
	first.get_parent().remove_child(first)
	first.free()

	var second := open_city_stage()
	var again := _unique(_stage_editor(second), "ModulesPanel")
	if again == null:
		return
	var fresh := _section(again, "NaturalEvents")
	if fresh == null:
		return
	_unfold(fresh)
	_refresh(again)
	expect_eq(_value_next_to(again, "NaturalEvents", "earthquake_count"), "0", "NaturalEvents: the value next to earthquake_count after a relaunch")
	expect_eq(_value_next_to(again, "NaturalEvents", "earthquake_forecast"), "false", "NaturalEvents: the value next to earthquake_forecast after a relaunch")


func AC22_the_Modules_panel_has_a_NaturalEvents_section_right_after_Tourism() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var tourism := titles.find("Tourism")
	expect(tourism >= 0 and tourism + 1 < titles.size() and titles[tourism + 1] == "NaturalEvents",
			"The sections of %%ModulesPanel are %s: NaturalEvents does not come right after Tourism." % [titles])
	expect(titles.count("NaturalEvents") == 1, "%%ModulesPanel has %d sections titled NaturalEvents." % titles.count("NaturalEvents"))
	# Restated by spec 051 (C1, AC-12): ForeignEvents now follows NaturalEvents. Restated by spec 052 (C1, AC-15):
	# InternalEvents follows ForeignEvents and is the last section.
	var events := titles.find("NaturalEvents")
	expect(events >= 0 and events + 2 < titles.size() and titles[events + 1] == "ForeignEvents" and titles[events + 2] == "InternalEvents"
			and titles[-1] == "InternalEvents",
			"The sections of %%ModulesPanel are %s: ForeignEvents then InternalEvents, the last, do not come right after NaturalEvents." % [titles])


## "listing the six variables of AC-1 and no methods", with every exported value 0: a new city's values (A2).
func AC22_the_NaturalEvents_section_lists_the_six_variables_of_AC1_and_no_methods() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	var section := _section(panel, "NaturalEvents")
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["NaturalEvents"]), "Texts in the unfolded section NaturalEvents, in tree order")


# --- B6, B8: the City node's methods ----------------------------------------------------------------------

func AC6_B6_B8_the_City_node_has_the_methods_ScheduleEarthquake_and_SetChanceEventsOn() -> void:
	var city := _stage_node(open_city_stage(), "City")
	if city == null:
		return
	expect(city.has_method("ScheduleEarthquake"), "%City has no method ScheduleEarthquake(strength) (B6, Contract).")
	expect(city.has_method("SetChanceEventsOn"), "%City has no method SetChanceEventsOn(on) (B8, Contract), so the check base cannot turn chance events off.")
	for property: Dictionary in city.get_property_list():
		var name: String = property["name"]
		expect(name != "ScheduleEarthquake" and name != "SetChanceEventsOn" and name != "ChanceEventsOn",
				"%%City has a property %s; B6 and B8: methods, not properties." % name)


## B6: "%City.ScheduleEarthquake(strength) calls CitySimulation.ScheduleEarthquake on the node's state".
func AC6_B6_City_ScheduleEarthquake_2_shows_earthquake_forecast_true_and_forecast_strength_2_in_the_Modules_panel() -> void:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	var panel := _unique(_stage_editor(stage), "ModulesPanel")
	if city == null or panel == null:
		return
	if not _schedule(city, 2):
		return
	var section := _section(panel, "NaturalEvents")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "NaturalEvents", "earthquake_forecast"), "true", "NaturalEvents: earthquake_forecast after %City.ScheduleEarthquake(2)")
	expect_eq(_value_next_to(panel, "NaturalEvents", "forecast_strength"), "2", "NaturalEvents: forecast_strength after %City.ScheduleEarthquake(2)")


# --- Helpers ---------------------------------------------------------------------------------------------

## %City.ScheduleEarthquake(strength). False, with the problem reported, when the node has no such method.
func _schedule(city: Node, strength: int) -> bool:
	if not city.has_method("ScheduleEarthquake"):
		problem("%City has no method ScheduleEarthquake(strength) (B6, Contract).")
		return false
	city.call("ScheduleEarthquake", strength)
	return true


## Frames of FRAME s until %ClockBar raises MonthBegan (the month step has just run). False, with the problem reported,
## when no month begins within a month and a frame of clock time.
func _to_the_month_step(stage: Node) -> bool:
	var bar := _stage_node(stage, "ClockBar")
	if bar == null:
		return false
	var began := [false]
	bar.connect("MonthBegan", func(_date: String) -> void: began[0] = true)
	for _i in roundi(MONTH_SECONDS / FRAME) + 2:
		_frame(stage)
		if began[0]:
			return true
	problem("Setup: no month began within a month of clock time.")
	return false


## AC-20: "%Buildings holds as many houses, shops and workshops as their building_count values".
func _expect_buildings_follow_counts(city: Node, buildings: Node, when: String) -> void:
	var kinds := _count_kinds(buildings)
	expect_eq(kinds["houses"], city.get("HousingBuildingCount"), "Houses in %%Buildings %s (%%City.HousingBuildingCount)" % when)
	expect_eq(kinds["shops"], city.get("CommercialBuildingCount"), "Shops in %%Buildings %s (%%City.CommercialBuildingCount)" % when)
	expect_eq(kinds["workshops"], city.get("IndustryBuildingCount"), "Workshops in %%Buildings %s (%%City.IndustryBuildingCount)" % when)


func _count_kinds(buildings: Node) -> Dictionary:
	var kinds := {"houses": 0, "shops": 0, "workshops": 0}
	for child in _live(buildings):
		# Spec 066 V1, V2: a house, shop or workshop is the variant of the cell it stands on.
		if is_look(child, HOUSE):
			kinds["houses"] += 1
		elif is_look(child, SHOP):
			kinds["shops"] += 1
		elif is_look(child, WORKSHOP):
			kinds["workshops"] += 1
	return kinds


## The City stage of the starting city, the clock sped up `speed_ups` times and the camera zoomed in `notches` wheel steps,
## an earthquake of `strength` scheduled (none at 0), up to the next month step; then frames of SHAKE_FRAME for `seconds`.
## {stage, distance (the camera's distance from its focus before the step), forward (its forward before the step), samples
## (Vector2(real seconds since the step, metres from the camera's place before the step), one per frame)}; empty, with the
## problem reported, when that cannot be done.
func _shake_at_start(strength: int, notches: int, seconds: float, speed_ups: int = 0) -> Dictionary:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	var camera := _stage_node(stage, "Camera") as Camera3D
	if city == null or camera == null:
		return {}
	if speed_ups > 0:
		var faster := _bar_button(stage, "SpeedUpButton")
		if faster == null:
			return {}
		for _i in speed_ups:
			faster.pressed.emit()
	for _i in notches:
		_wheel_up(CITY_POINT)
		stage.call("_process", 0.0)
	if strength > 0 and not _schedule(city, strength):
		return {}
	# The frame in which the month begins: the stage's _process places the camera, then the clock's advance runs the step.
	# Its place between the two is its place before the step.
	var bar := _stage_node(stage, "ClockBar")
	if bar == null:
		return {}
	var began := [false]
	bar.connect("MonthBegan", func(_date: String) -> void: began[0] = true)
	var before := Vector3.ZERO
	var forward := Vector3.ZERO
	var distance := 0.0
	for _i in roundi(MONTH_SECONDS / FRAME) + 2:
		stage.call("_process", FRAME)
		before = camera.global_position
		forward = -camera.global_transform.basis.z.normalized()
		distance = _distance_to_focus(camera)
		advance_clock(stage, FRAME)
		if began[0]:
			break
	if not began[0]:
		problem("Setup: no month began within a month of clock time.")
		return {}
	var samples: Array[Vector2] = []
	var frames := roundi(seconds / SHAKE_FRAME)
	for index in frames:
		_frame(stage, SHAKE_FRAME)
		samples.append(Vector2((index + 1) * SHAKE_FRAME, camera.global_position.distance_to(before)))
	return {"stage": stage, "distance": distance, "forward": forward, "samples": samples}


## The camera's distance from its focus: from it to where its forward ray meets the ground (y = 0).
func _distance_to_focus(camera: Camera3D) -> float:
	var origin := camera.global_position
	var forward := -camera.global_transform.basis.z.normalized()
	if forward.y >= 0:
		return -1.0
	return origin.distance_to(origin + forward * (-origin.y / forward.y))


func _bar_button(stage: Node, node_name: String) -> Button:
	var bar := _stage_node(stage, "ClockBar")
	var node: Node = null
	if bar != null:
		node = bar.get_node_or_null("%" + node_name)
	if node == null:
		node = stage.get_node_or_null("%" + node_name)
	if node == null or not node is Button:
		problem("%%ClockBar has no Button with the scene-unique name %s." % node_name)
		return null
	return node as Button


## One wheel step up (a press and a release, as a wheel sends them) with the mouse at `at`, in window pixels (spec 027).
func _wheel_up(at: Vector2) -> void:
	var motion := InputEventMouseMotion.new()
	motion.position = at
	motion.global_position = at
	_send(motion)
	for pressed in [true, false]:
		var event := InputEventMouseButton.new()
		event.button_index = MOUSE_BUTTON_WHEEL_UP
		event.pressed = pressed
		event.position = at
		event.global_position = at
		event.factor = 1.0
		_send(event)


func _send(event: InputEvent) -> void:
	Input.parse_input_event(event)
	Input.flush_buffered_events()


func _release_mouse_buttons() -> void:
	for button in [MOUSE_BUTTON_LEFT, MOUSE_BUTTON_RIGHT, MOUSE_BUTTON_MIDDLE]:
		var event := InputEventMouseButton.new()
		event.button_index = button
		event.pressed = false
		_send(event)
