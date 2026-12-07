extends "res://tests/godot/spec041_emergency.gd"
## Spec 042 - Emergency on the clock: fires grow, spread and burn houses down while trucks drive to them and put them out.
## The criteria about the game: AC-19 (on the City stage, a fire nobody fights grows on the clock: its marker at scale 1.5
## and 2, then the house gone with its marker; four times faster at 4x; nothing while paused) and AC-20 (a crewed fire
## station puts a fire out within 3.5 clock seconds and the house stays). The Scripting criteria are in
## game/tests/ProjectH.Scripting.Tests/Emergency/EmergencyClockTests.cs.
##
## This script extends spec 041's checks for their helpers (_stage_with_two_fires, _markers, _marker_over, _positions,
## FIRST_HOUSE, MONTH_SECONDS, SCALE_TOLERANCE) and, through them, the helpers of the earlier stages' checks (_stage_node,
## _frame, _pass, _node_at, _cell, _run_quiet, FRAME, HOUSE). Like them, it runs only its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order, 100 people, a budget of 10000, the clock at 1x at the very start of its first month;
## - "a check calls StartFire on (0, 0) right after a month begins" is %City.StartFire(0, 0) on the stage just opened
##   (the month's progress 0, checked as setup);
## - time passes in frames of 0.25 real seconds (_frame: the stage's _process, then %ClockBar.Advance), so at 1x a frame
##   is 0.25 clock seconds and at 4x one clock second. "4 clock seconds later the marker is at scale 1.5" is checked a
##   frame after the fourth second (4.25 s), with the marker still at scale 1 a frame before it (3.75 s); the same for 8 s
##   and 12 s. "At 4x the house is gone 3 real seconds after the fire starts" is checked at 3.25 real seconds, with the
##   house still standing at 2.75;
## - the stage's random source is its own (seeded at random), so the fire on (0, 0) may spread to its neighbours when it
##   grows: the checks look only at the marker over (0, 0) and the house on (0, 0). A neighbour that catches fire at 4 s
##   or later burns down at 16 s at the earliest, so the other 19 houses all still stand at 12.25 s;
## - "the marker is at scale s" is its global scale within SCALE_TOLERANCE of (s, s, s); "the house on (0, 0) is no longer
##   in %Buildings" is no live house model at the centre of the cell (0, 0, 0); "its marker is gone" is no live flame
##   marker over the cell;
## - AC-20's "the check orders enough utility" is Utilities.buy(30) in the same Run (25 units are needed: 20 houses and
##   the station's 5); "waits for the next month step" is frames until %ClockBar raises MonthBegan, then the setup checks
##   %City.EmergencyCapacity 100.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec042_emergency_clock.gd

## AC-20: the house set on fire, 2 cells from the fire station on (1, 2).
const NEAR_STATION_HOUSE := Vector2i(1, 0)

const CREW_PROGRAM := "import Emergency\nimport Utilities\nEmergency.expand()\nfor i in range(0, 6):\n    Emergency.hire_staff()\nUtilities.buy(30)"

const CLOCK_CHECKS: Array[String] = [
	"AC19_at_1x_the_marker_on_0_0_is_at_scale_1_until_4_clock_seconds_after_StartFire_and_at_scale_1_5_after_4",
	"AC19_at_1x_eight_clock_seconds_after_StartFire_the_marker_on_0_0_is_at_scale_2",
	"AC19_at_1x_the_house_on_0_0_stands_until_12_clock_seconds_after_StartFire_and_is_then_gone_from_Buildings_with_its_marker",
	"AC19_at_1x_after_the_house_burns_down_the_other_19_houses_are_the_same_nodes",
	"AC19_at_4x_the_house_on_0_0_stands_until_3_real_seconds_after_StartFire_and_is_then_gone",
	"AC19_while_the_clock_is_paused_for_5_real_seconds_nothing_burns_and_once_it_runs_again_the_marker_reaches_scale_1_5_after_4_clock_seconds",
	"AC20_a_crewed_fire_station_puts_the_fire_on_1_0_out_within_3_5_clock_seconds_and_the_house_stays",
]


func _run_all() -> void:
	await process_frame
	for check in CLOCK_CHECKS:
		_problems = PackedStringArray()
		use_default_window_size()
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


# --- AC-19: a fire nobody fights, on the clock ------------------------------------------------------------

func AC19_at_1x_the_marker_on_0_0_is_at_scale_1_until_4_clock_seconds_after_StartFire_and_at_scale_1_5_after_4() -> void:
	var stage := _stage_with_fire_on_0_0()
	if stage == null:
		return
	_pass(stage, 4.0 - FRAME)
	_expect_marker_scale(stage, 1.0, "3.75 clock seconds after StartFire on (0, 0) at 1x (stage 1)")
	_pass(stage, 2 * FRAME)
	_expect_marker_scale(stage, 1.5, "4.25 clock seconds after StartFire on (0, 0) at 1x (stage 2)")


func AC19_at_1x_eight_clock_seconds_after_StartFire_the_marker_on_0_0_is_at_scale_2() -> void:
	var stage := _stage_with_fire_on_0_0()
	if stage == null:
		return
	_pass(stage, 8.0 + FRAME)
	_expect_marker_scale(stage, 2.0, "8.25 clock seconds after StartFire on (0, 0) at 1x (stage 3)")


func AC19_at_1x_the_house_on_0_0_stands_until_12_clock_seconds_after_StartFire_and_is_then_gone_from_Buildings_with_its_marker() -> void:
	var stage := _stage_with_fire_on_0_0()
	if stage == null:
		return
	_pass(stage, 12.0 - FRAME)
	_expect_house(stage, FIRST_HOUSE, true, "11.75 clock seconds after StartFire on (0, 0) at 1x")
	_expect_marker_scale(stage, 2.0, "11.75 clock seconds after StartFire on (0, 0) at 1x (stage 3, past the month step)")
	_pass(stage, 2 * FRAME)
	_expect_house(stage, FIRST_HOUSE, false, "12.25 clock seconds after StartFire on (0, 0) at 1x")
	var markers := _markers(stage)
	expect(_marker_over(markers, FIRST_HOUSE) == null,
			"12.25 clock seconds after StartFire on (0, 0) at 1x a flame marker still stands over (0, 0), whose house has burnt down. Markers at %s." % [_positions(markers)])


## F2: "A house that burns down disappears from its cell": only that house; the other 19 are the nodes they were.
func AC19_at_1x_after_the_house_burns_down_the_other_19_houses_are_the_same_nodes() -> void:
	var stage := _stage_with_fire_on_0_0()
	if stage == null:
		return
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the fire")
	for id: int in before.keys():
		if (before[id] as Vector3).distance_to(_cell(FIRST_HOUSE)) <= DISTANCE:
			before.erase(id)
	expect_eq(before.size(), 19, "Setup: houses in %Buildings before the fire, other than the one on (0, 0)")
	_pass(stage, 12.0 + FRAME)
	expect_eq(_houses(buildings).size(), 19, "Houses in %Buildings 12.25 clock seconds after StartFire on (0, 0)")
	_expect_same_houses(before, "after the fire on (0, 0) burnt its house down")


func AC19_at_4x_the_house_on_0_0_stands_until_3_real_seconds_after_StartFire_and_is_then_gone() -> void:
	var stage := _stage_with_fire_on_0_0(2)
	if stage == null:
		return
	_pass(stage, 3.0 - FRAME)
	_expect_house(stage, FIRST_HOUSE, true, "2.75 real seconds (11 clock seconds) after StartFire on (0, 0) at 4x")
	_pass(stage, 2 * FRAME)
	_expect_house(stage, FIRST_HOUSE, false, "3.25 real seconds (13 clock seconds) after StartFire on (0, 0) at 4x")
	expect(_marker_over(_markers(stage), FIRST_HOUSE) == null, "3.25 real seconds after StartFire on (0, 0) at 4x a flame marker still stands over (0, 0).")


## "While the clock is paused for 5 real seconds, the marker stays at scale 1 and the house stays"; once %PauseButton is
## pressed again the fire burns on the clock as before: scale 1.5 four clock seconds later (4.25 s).
func AC19_while_the_clock_is_paused_for_5_real_seconds_nothing_burns_and_once_it_runs_again_the_marker_reaches_scale_1_5_after_4_clock_seconds() -> void:
	var stage := _stage_with_fire_on_0_0()
	if stage == null:
		return
	var pause := _clock_button(stage, "PauseButton")
	if pause == null:
		return
	pause.pressed.emit()
	_pass(stage, 5.0)
	_expect_marker_scale(stage, 1.0, "after 5 real seconds with the clock paused")
	_expect_house(stage, FIRST_HOUSE, true, "after 5 real seconds with the clock paused")
	pause.pressed.emit()
	_pass(stage, 4.0 + FRAME)
	_expect_marker_scale(stage, 1.5, "4.25 clock seconds after %PauseButton was pressed again")


# --- AC-20: a crewed station puts the fire out -------------------------------------------------------------

func AC20_a_crewed_fire_station_puts_the_fire_on_1_0_out_within_3_5_clock_seconds_and_the_house_stays() -> void:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	var bar := _stage_node(stage, "ClockBar")
	if city == null or bar == null:
		return
	if not _run_quiet(stage, CREW_PROGRAM, "AC-20"):
		return
	expect_eq(city.get("EmergencyBuildingCount"), 1, "Setup: %City.EmergencyBuildingCount after the Run")
	expect_eq(city.get("EmergencyStaffCount"), 6, "Setup: %City.EmergencyStaffCount after the Run")
	var began := [false]
	bar.connect("MonthBegan", func(_date: String) -> void: began[0] = true)
	for _i in roundi(MONTH_SECONDS / FRAME) + 1:
		if began[0]:
			break
		_frame(stage)
	if not began[0]:
		problem("Setup: no month began within a month of clock time after the Run.")
		return
	if not is_equal_approx(float(city.get("EmergencyCapacity")), 100.0):
		problem("Setup: %%City.EmergencyCapacity is %s after the month step; expected 100." % [city.get("EmergencyCapacity")])
		return
	var id: Variant = city.call("StartFire", NEAR_STATION_HOUSE.x, NEAR_STATION_HOUSE.y)
	if id != 1:
		problem("Setup: %%City.StartFire(1, 0) returned %s; expected 1." % [id])
		return
	_frame(stage)
	if _marker_over(_markers(stage), NEAR_STATION_HOUSE) == null:
		problem("Setup: no flame marker over (1, 0) a frame after StartFire; the markers stand at %s." % [_positions(_markers(stage))])
		return
	_pass(stage, 3.5 - FRAME)
	var markers := _markers(stage)
	expect(_marker_over(markers, NEAR_STATION_HOUSE) == null,
			"3.5 clock seconds after StartFire(1, 0) with a crewed fire station on (1, 2), a flame marker still stands over (1, 0); the fire is put out at 3 s. Markers at %s." % [_positions(markers)])
	_expect_house(stage, NEAR_STATION_HOUSE, true, "3.5 clock seconds after StartFire(1, 0) with a crewed fire station")


# --- Helpers ---------------------------------------------------------------------------------------------

## The City stage of the starting city, the clock sped up `speed_ups` times (twice: 4x), with a fire started through
## %City.StartFire(0, 0) at the very start of the first month and no frame passed. Null, with the problem reported, when
## that cannot be done.
func _stage_with_fire_on_0_0(speed_ups: int = 0) -> Node3D:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	if city == null:
		return null
	var progress := _clock_part(stage, "MonthProgress") as Range
	if progress != null and not is_zero_approx(progress.value):
		problem("Setup: %%MonthProgress is at %s on the stage just opened; the month has not just begun." % progress.value)
		return null
	if speed_ups > 0:
		var faster := _clock_button(stage, "SpeedUpButton")
		if faster == null:
			return null
		for _i in speed_ups:
			faster.pressed.emit()
	if not city.has_method("StartFire"):
		problem("%City has no method StartFire(x, z) (Contract).")
		return null
	var id: Variant = city.call("StartFire", FIRST_HOUSE.x, FIRST_HOUSE.y)
	if id != 1:
		problem("Setup: %%City.StartFire(0, 0) returned %s; expected 1." % [id])
		return null
	return stage


## A node of the clock bar by its scene-unique name, looked up in the stage and then in %ClockBar.
func _clock_part(stage: Node, node_name: String) -> Node:
	var node := stage.get_node_or_null("%" + node_name)
	if node == null:
		var bar := stage.get_node_or_null("%ClockBar")
		if bar != null:
			node = bar.get_node_or_null("%" + node_name)
	if node == null:
		problem("Neither the City stage nor its %%ClockBar has a node with the scene-unique name %s." % node_name)
	return node


func _clock_button(stage: Node, node_name: String) -> Button:
	var node := _clock_part(stage, node_name)
	if node != null and not node is Button:
		problem("%%%s is a %s, not a Button." % [node_name, node.get_class()])
		return null
	return node as Button


## The marker over (0, 0) is there, at global scale (s, s, s).
func _expect_marker_scale(stage: Node, expected: float, when: String) -> void:
	var markers := _markers(stage)
	var marker := _marker_over(markers, FIRST_HOUSE)
	if marker == null:
		problem("%s: no flame marker over (0, 0); the markers stand at %s." % [when, _positions(markers)])
		return
	var scale := marker.global_transform.basis.get_scale()
	expect(scale.distance_to(Vector3.ONE * expected) <= SCALE_TOLERANCE,
			"%s: the flame marker over (0, 0) has global scale %s; spec 042 F2 shows it at scale %s." % [when, scale, expected])


## Whether a live house model stands at the centre of the cell, as `standing` says.
func _expect_house(stage: Node, cell: Vector2i, standing: bool, when: String) -> void:
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var node := _node_at(buildings, _cell(cell))
	var house := node != null and node.scene_file_path == HOUSE
	if standing:
		expect(house, "%s: no house stands in %%Buildings on (%d, %d) (at %s); it still stands." % [when, cell.x, cell.y, _v(_cell(cell))])
	else:
		expect(not house, "%s: the house on (%d, %d) is still in %%Buildings; it has burnt down." % [when, cell.x, cell.y])
