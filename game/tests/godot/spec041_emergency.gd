extends "res://tests/godot/spec040_security.gd"
## Spec 041 - Emergency: fire stations, crewed fire trucks, the incident list and the priority order. The criteria about
## the game: AC-23 (on the City stage, Emergency.expand() shows a construction site on cell (1, 2) at (20, 0, 40) and the
## fire station model there 4.25 s later), AC-24 (flame markers on the roofs of the houses on fire, G2), AC-25 (a new City
## node's three Emergency properties at 0, in the inspector, with Health's hints, G3), AC-26's Modules panel part (an
## Emergency section right after Security; building_count 1 after a run) and the two models of "Assets needed". AC-26's
## sandbox boxes and AC-33 are in spec041_sandbox_boxes.gd; the Scripting criteria are in
## game/tests/ProjectH.Scripting.Tests (Emergency/, World/FireStationPlacementTests.cs,
## CodeAssistance/EmergencyCodeAssistTests.cs).
##
## This script extends spec 040's checks for their City-stage helpers and, through them, spec 039's, 037's (_cell,
## _stage_editor, _run_quiet), 035's (_houses, _expect_same_houses, _new_city, _expect_number, _scene_mesh_bounds, LOT),
## 033's (_stage_node, _frame, _pass, _expect_kind_at, _live, _node_at, _v, SITE, SITE_SECONDS, FRAME) and 007's (_section,
## _unfold, _texts_in, _value_next_to, _refresh, _panel_at_zero, _exported_by_name, SECTION_TEXTS). Like them, it runs only
## its own checks (`_run_all` below).
##
## As the spec says:
## - "the City stage, with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order and a budget of 10000; "Run of a main.ai" is run_once (checks.gd);
## - the centre of cell (x, z) is (20x, 0, 20z): cell (1, 2) is (20, 0, 40), (0, 0) is (0, 0, 0) and (-1, 2) is
##   (-20, 0, 40); "4 seconds of real time later (checked at 4.25 s)" is 17 frames of 0.25 s (spec 064);
## - Contract: "the City node's StartFire(int x, int z) returning int" is %City.StartFire(x, z), called from GDScript;
## - "at the next refresh of the buildings" is one frame of the stage (_frame) after the call; "after a month has passed" is
##   a month of clock time (10 s at 1x) and one frame more, so the month step has run and the buildings refreshed;
## - a flame marker is any live node of the stage made from effect_fire.glb (G2 does not say under which parent);
## - G2's roof height is found here as the game must find it: the highest point where the vertical line through the
##   cell's centre meets the triangles of the house model's meshes (about 5.84 m for today's house model);
## - "plays its Scene animation, which loops (D-161)": an AnimationPlayer inside the marker is playing "Scene", and that
##   animation's loop mode is not LOOP_NONE (the model imports with no loop, so the game sets it, as for the crane);
## - "a new City node" is a node made from CityNode.cs, not from a scene; G3 "like Health's": EmergencyCapacity has the
##   type, hint and hint string of HealthCapacity, the two counts those of HealthBuildingCount and HealthStaffCount; all
##   three sit in an inspector group "Emergency".
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec041_emergency.gd

const FIRE_STATION := "res://assets/models/buildings/building_fire_station.glb"
const FLAME := "res://assets/models/effects/effect_fire.glb"

## The 21st cell of the fill order, the first free cell with the starting 20 houses (G1).
const FIRE_STATION_CELL := Vector2i(1, 2)

## AC-24: the two houses set on fire: the first and the twentieth of the fill order.
const FIRST_HOUSE := Vector2i(0, 0)
const LAST_HOUSE := Vector2i(-1, 2)

const EXPAND_FIRE_STATION_PROGRAM := "import Emergency\nEmergency.expand()"

## "Assets needed": 12.8 x 12.8 x 10.8 m including its lot.
const FIRE_STATION_HEIGHT := 10.8

## D-161: "about 5 m wide and 11 m to the top of the smoke at scale 1, with its origin at the centre of its base".
const FLAME_HEIGHT := 11.0
const FLAME_HEIGHT_TOLERANCE := 1.5
const FLAME_MAX_ACROSS := 7.0
const FLAME_ANIMATION := "Scene"
const FLAME_ANIMATION_SECONDS := 1.0

## AC-24: "its horizontal position within 0.5 m of the cell's centre", "its base at the roof height of G2 within 0.3 m".
const MARKER_ACROSS_TOLERANCE := 0.5
const MARKER_HEIGHT_TOLERANCE := 0.3
const SCALE_TOLERANCE := 0.001

## A month at 1x (spec 012): 10 seconds of clock time.
const MONTH_SECONDS := 10.0

## G3: each Emergency property and its Health counterpart.
const EMERGENCY_COUNTERPARTS := {
	"EmergencyCapacity": "HealthCapacity",
	"EmergencyBuildingCount": "HealthBuildingCount",
	"EmergencyStaffCount": "HealthStaffCount",
}

const EMERGENCY_CHECKS: Array[String] = [
	"AC23_right_after_expand_the_budget_is_7500_and_a_site_stands_at_20_0_40",
	"AC23_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC23_four_and_a_quarter_seconds_after_expand_the_site_has_given_way_to_the_fire_station_model_at_20_0_40",
	"Assets_the_fire_station_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"Assets_no_CollisionObject3D_under_Buildings_once_the_fire_station_stands",
	"Assets_the_flame_marker_is_about_5_m_wide_and_11_m_tall_with_its_origin_at_the_centre_of_its_base",
	"Assets_the_flame_marker_has_a_one_second_Scene_animation",
	"AC24_Contract_the_City_nodes_StartFire_returns_1_and_2_for_two_houses_and_0_for_an_empty_cell",
	"AC24_G2_with_no_fire_no_flame_marker_stands_on_the_City_stage",
	"AC24_at_the_next_refresh_exactly_two_flame_markers_stand_over_the_centres_of_0_0_and_minus1_2",
	"AC24_G2_each_marker_stands_at_the_roof_height_under_the_cells_centre_not_at_the_models_top",
	"AC24_each_marker_has_global_scale_1",
	"AC24_each_marker_plays_its_Scene_animation_in_a_loop",
	"AC24_with_HousingBuildingCount_19_the_marker_on_minus1_2_is_gone_after_the_next_month_step_and_the_one_on_0_0_stays_at_scale_2",
	"AC25_a_new_City_node_has_the_three_Emergency_values_at_0",
	"AC25_the_inspector_shows_the_three_Emergency_properties",
	"AC25_G3_each_Emergency_property_has_the_type_hint_and_range_of_its_Health_counterpart_in_an_Emergency_group",
	"AC25_the_sandbox_and_the_City_stage_load_with_every_Emergency_value_0",
	"AC25_a_script_reads_the_EmergencyBuildingCount_set_on_the_City_node",
	"AC26_the_Modules_panel_has_an_Emergency_section_right_after_Security",
	"AC26_the_Emergency_section_lists_the_12_variables_and_the_8_methods_of_AC1",
	"AC26_after_a_run_that_calls_Emergency_expand_the_section_shows_building_count_1_at_its_next_refresh",
]


func _run_all() -> void:
	await process_frame
	for check in EMERGENCY_CHECKS:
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


# --- AC-23: a fire station on the City stage ----------------------------------------------------------

func AC23_right_after_expand_the_budget_is_7500_and_a_site_stands_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, EXPAND_FIRE_STATION_PROGRAM, "AC-23"):
		return
	_expect_budget(city, BUDGET_AFTER_STATION, "right after the Run of Emergency.expand()")
	_expect_kind_at(buildings, _cell(FIRE_STATION_CELL), SITE, "Right after the Run of Emergency.expand()")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings right after the Run")


func AC23_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, EXPAND_FIRE_STATION_PROGRAM, "AC-23"):
		return
	_expect_same_houses(before, "after the Run of Emergency.expand()")


func AC23_four_and_a_quarter_seconds_after_expand_the_site_has_given_way_to_the_fire_station_model_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND_FIRE_STATION_PROGRAM, "AC-23"):
		return
	if not _expect_kind_at(buildings, _cell(FIRE_STATION_CELL), SITE, "Setup: right after the Run"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(FIRE_STATION_CELL), FIRE_STATION, "4.25 s after the Run of Emergency.expand()")
	expect_eq(_count_of(buildings, FIRE_STATION), 1, "Fire station models in %Buildings 4.25 s after the Run")
	expect_eq(_count_of(buildings, SITE), 0, "Construction sites in %Buildings 4.25 s after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4.25 s after the Run")


# --- Assets needed: the two models ---------------------------------------------------------------------

## Within its 13 x 13 m lot, standing on the ground, origin at the lot centre, like every building model (spec 027 AC-16).
## The model note gives 12.8 x 12.8 x 10.8 m. Its look is the user's to judge.
func Assets_the_fire_station_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	_expect_model_on_its_lot(FIRE_STATION, FIRE_STATION_HEIGHT)


func Assets_no_CollisionObject3D_under_Buildings_once_the_fire_station_stands() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND_FIRE_STATION_PROGRAM, "Assets"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(FIRE_STATION_CELL), FIRE_STATION, "Setup: 4.25 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


## D-161: about 5 m wide and 11 m to the top of the smoke at scale 1, origin at the centre of its base.
func Assets_the_flame_marker_is_about_5_m_wide_and_11_m_tall_with_its_origin_at_the_centre_of_its_base() -> void:
	if not ResourceLoader.exists(FLAME):
		problem("%s does not exist." % FLAME)
		return
	var scene := load(FLAME) as PackedScene
	if scene == null:
		problem("%s is not a scene." % FLAME)
		return
	var bounds := _scene_mesh_bounds(scene)
	if bounds.size == Vector3.ZERO:
		problem("%s has no mesh." % FLAME)
		return
	expect(bounds.size.x <= FLAME_MAX_ACROSS and bounds.size.z <= FLAME_MAX_ACROSS,
			"%s is %.2f x %.2f m across; about 5 m (at most %.1f)." % [FLAME, bounds.size.x, bounds.size.z, FLAME_MAX_ACROSS])
	expect(absf(bounds.size.y - FLAME_HEIGHT) <= FLAME_HEIGHT_TOLERANCE,
			"%s is %.2f m tall; the model note gives about %.0f m (within %.1f)." % [FLAME, bounds.size.y, FLAME_HEIGHT, FLAME_HEIGHT_TOLERANCE])
	expect(absf(bounds.position.y) <= 0.5, "%s has its bottom at y = %.3f; its origin is at the centre of its base (within 0.5 m)." % [FLAME, bounds.position.y])
	var centre := bounds.get_center()
	expect(absf(centre.x) <= 0.5 and absf(centre.z) <= 0.5,
			"%s: its meshes are centred on (%.2f, %.2f) in X and Z; its origin is at the centre of its base, within 0.5 m." % [FLAME, centre.x, centre.z])


func Assets_the_flame_marker_has_a_one_second_Scene_animation() -> void:
	if not ResourceLoader.exists(FLAME):
		problem("%s does not exist." % FLAME)
		return
	# Read from the scene's state, without making an instance (spec 010 AC-30 counts instances made by check scripts).
	var state := (load(FLAME) as PackedScene).get_state()
	var players := 0
	var animation: Animation = null
	for i in state.get_node_count():
		if state.get_node_type(i) != &"AnimationPlayer":
			continue
		players += 1
		for p in state.get_node_property_count(i):
			if not String(state.get_node_property_name(i, p)).begins_with("libraries"):
				continue
			var value: Variant = state.get_node_property_value(i, p)
			var libraries: Array = value.values() if value is Dictionary else [value]
			for library in libraries:
				if library is AnimationLibrary and (library as AnimationLibrary).has_animation(FLAME_ANIMATION):
					animation = (library as AnimationLibrary).get_animation(FLAME_ANIMATION)
	expect_eq(players, 1, "AnimationPlayers in %s" % FLAME)
	if animation == null:
		problem("%s has no animation \"%s\"." % [FLAME, FLAME_ANIMATION])
		return
	expect(absf(animation.length - FLAME_ANIMATION_SECONDS) <= 0.05,
			"%s: \"%s\" lasts %.2f s; the model note gives 1 s." % [FLAME, FLAME_ANIMATION, animation.length])


# --- AC-24: flame markers ----------------------------------------------------------------------------

func AC24_Contract_the_City_nodes_StartFire_returns_1_and_2_for_two_houses_and_0_for_an_empty_cell() -> void:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	if city == null:
		return
	if not city.has_method("StartFire"):
		problem("%City has no method StartFire(x, z) (Contract).")
		return
	expect_eq(city.call("StartFire", FIRST_HOUSE.x, FIRST_HOUSE.y), 1, "%City.StartFire(0, 0) on the starting city")
	expect_eq(city.call("StartFire", LAST_HOUSE.x, LAST_HOUSE.y), 2, "%City.StartFire(-1, 2) right after")
	expect_eq(city.call("StartFire", FIRST_HOUSE.x, FIRST_HOUSE.y), 0, "%City.StartFire(0, 0) again (the house is on fire)")
	expect_eq(city.call("StartFire", 5, 5), 0, "%City.StartFire(5, 5) (no building there)")


## G2: "Nothing starts a fire in a real game yet, so only the checks show markers."
func AC24_G2_with_no_fire_no_flame_marker_stands_on_the_City_stage() -> void:
	var stage := open_city_stage()
	if stage == null:
		return
	_frame(stage)
	expect_eq(_markers(stage).size(), 0, "Flame markers on the City stage of the starting city, with no fire")
	_pass(stage, MONTH_SECONDS + FRAME)
	expect_eq(_markers(stage).size(), 0, "Flame markers on the City stage of the starting city, with no fire, after a month")


func AC24_at_the_next_refresh_exactly_two_flame_markers_stand_over_the_centres_of_0_0_and_minus1_2() -> void:
	var stage := _stage_with_two_fires()
	if stage == null:
		return
	var markers := _markers(stage)
	expect_eq(markers.size(), 2, "Flame markers on the City stage at the next refresh after StartFire on (0, 0) and (-1, 2) (at %s)" % [_positions(markers)])
	for cell in [FIRST_HOUSE, LAST_HOUSE]:
		expect(_marker_over(markers, cell) != null,
				"No flame marker within %.1f m (across) of the centre of cell (%d, %d), %s; the markers stand at %s." % [MARKER_ACROSS_TOLERANCE, cell.x, cell.y, _v(_cell(cell)), _positions(markers)])


func AC24_G2_each_marker_stands_at_the_roof_height_under_the_cells_centre_not_at_the_models_top() -> void:
	var roof := _roof_height()
	if roof < 0.0:
		return
	var stage := _stage_with_two_fires()
	if stage == null:
		return
	var markers := _markers(stage)
	for cell in [FIRST_HOUSE, LAST_HOUSE]:
		var marker := _marker_over(markers, cell)
		if marker == null:
			problem("No flame marker over cell (%d, %d); the markers stand at %s." % [cell.x, cell.y, _positions(markers)])
			continue
		expect(absf(marker.global_position.y - roof) <= MARKER_HEIGHT_TOLERANCE,
				"The flame marker over cell (%d, %d) has its base at y = %.2f; G2's roof height under the cell's centre is %.2f (within %.1f)." % [cell.x, cell.y, marker.global_position.y, roof, MARKER_HEIGHT_TOLERANCE])


func AC24_each_marker_has_global_scale_1() -> void:
	var stage := _stage_with_two_fires()
	if stage == null:
		return
	_expect_markers_at_scale_1(_markers(stage), "at the next refresh")


func AC24_each_marker_plays_its_Scene_animation_in_a_loop() -> void:
	var stage := _stage_with_two_fires()
	if stage == null:
		return
	var markers := _markers(stage)
	if markers.is_empty():
		problem("No flame marker on the City stage after StartFire on (0, 0) and (-1, 2).")
	for marker in markers:
		var what := "The flame marker at %s" % _v(marker.global_position)
		var players := marker.find_children("*", "AnimationPlayer", true, false)
		if players.size() != 1:
			problem("%s holds %d AnimationPlayers; the model has one." % [what, players.size()])
			continue
		var player := players[0] as AnimationPlayer
		expect(player.is_playing(), "%s: its AnimationPlayer is not playing." % what)
		expect_eq(String(player.current_animation), FLAME_ANIMATION, "%s: the animation its AnimationPlayer plays" % what)
		if player.has_animation(FLAME_ANIMATION):
			expect(player.get_animation(FLAME_ANIMATION).loop_mode != Animation.LOOP_NONE,
					"%s: \"%s\" does not loop (loop_mode %d); D-161 has it loop (the model imports with no loop)." % [what, FLAME_ANIMATION, player.get_animation(FLAME_ANIMATION).loop_mode])


## Restated by spec 042 (its note for the qa-agent): fires now grow on the clock, so the check that both markers stay at
## scale 1 after a month is removed (spec 042's AC-19 replaces it, in spec042_emergency_clock.gd), and this check no
## longer lets a month pass before HousingBuildingCount is set (a second month would burn the house on (0, 0) down at
## 12 s). After the next month step (10 s) the fire on (0, 0) is at stage 3, so its marker stands at scale 2. The stage's
## random source is its own, so the fire on (0, 0) may have spread to its neighbours (spec 042 C1): markers over other
## houses are not counted here.
func AC24_with_HousingBuildingCount_19_the_marker_on_minus1_2_is_gone_after_the_next_month_step_and_the_one_on_0_0_stays_at_scale_2() -> void:
	var stage := _stage_with_two_fires()
	if stage == null:
		return
	var city := _stage_node(stage, "City")
	if city == null:
		return
	expect_eq(_markers(stage).size(), 2, "Setup: flame markers right after the two fires started")
	city.set("HousingBuildingCount", 19)
	_pass(stage, MONTH_SECONDS + FRAME)
	var markers := _markers(stage)
	var first := _marker_over(markers, FIRST_HOUSE)
	expect(first != null, "The flame marker over (0, 0) is gone; it stays (its house still stands). Markers at %s." % [_positions(markers)])
	expect(_marker_over(markers, LAST_HOUSE) == null, "A flame marker still stands over (-1, 2), whose house is gone. Markers at %s." % [_positions(markers)])
	if first != null:
		var scale := first.global_transform.basis.get_scale()
		expect(scale.distance_to(Vector3.ONE * 2.0) <= SCALE_TOLERANCE,
				"The flame marker over (0, 0) has global scale %s after the month step; spec 042 F2 shows a stage-3 fire at scale 2." % [scale])


# --- AC-25: the City node --------------------------------------------------------------------------------

func AC25_a_new_City_node_has_the_three_Emergency_values_at_0() -> void:
	var city := _new_city()
	if city == null:
		return
	for name: String in EMERGENCY_COUNTERPARTS:
		_expect_number(city, name, 0, TYPE_INT if name.ends_with("Count") else TYPE_FLOAT, "a City node made from its script")
	city.free()


func AC25_the_inspector_shows_the_three_Emergency_properties() -> void:
	var city := _new_city()
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in EMERGENCY_COUNTERPARTS:
		expect(exported.has(name), "A City node made from its script does not show %s in the inspector (no exported property)." % name)
	city.free()


func AC25_G3_each_Emergency_property_has_the_type_hint_and_range_of_its_Health_counterpart_in_an_Emergency_group() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in EMERGENCY_COUNTERPARTS:
		var counterpart: String = EMERGENCY_COUNTERPARTS[name]
		if not exported.has(name):
			problem("%%City does not export %s." % name)
			continue
		if not exported.has(counterpart):
			problem("Setup: %%City does not export %s." % counterpart)
			continue
		var mine: Dictionary = exported[name]
		var theirs: Dictionary = exported[counterpart]
		expect_eq(mine["group"], "Emergency", "The inspector group of %%City.%s" % name)
		expect_eq(mine["type"], theirs["type"], "The type of %%City.%s (that of %s)" % [name, counterpart])
		expect_eq(mine["hint"], theirs["hint"], "The hint of %%City.%s (that of %s)" % [name, counterpart])
		expect_eq(mine["hint_string"], theirs["hint_string"], "The hint string (range) of %%City.%s (that of %s)" % [name, counterpart])


func AC25_the_sandbox_and_the_City_stage_load_with_every_Emergency_value_0() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		var where := "%%City of %s as loaded" % holder.scene_file_path
		for name: String in EMERGENCY_COUNTERPARTS:
			_expect_number(city, name, 0, TYPE_INT if name.ends_with("Count") else TYPE_FLOAT, where)


## The properties are the city's own values (A4): what the inspector sets is what a script reads.
func AC25_a_script_reads_the_EmergencyBuildingCount_set_on_the_City_node() -> void:
	var sandbox := _open_sandbox()
	var city := _stage_node(sandbox, "City")
	var editor := _editor_in(sandbox)
	if city == null or editor == null:
		return
	if not "EmergencyBuildingCount" in city:
		problem("%City has no property EmergencyBuildingCount.")
		return
	city.set("EmergencyBuildingCount", 2)
	expect_eq(run_once(editor, "import Emergency\nprint(Emergency.building_count, Emergency.truck_count)"), ["2 4"] as Array[String],
			"What a Run of print(Emergency.building_count, Emergency.truck_count) printed after %City.EmergencyBuildingCount = 2")


# --- AC-26: the Modules panel --------------------------------------------------------------------------

func AC26_the_Modules_panel_has_an_Emergency_section_right_after_Security() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var security := titles.find("Security")
	expect(security >= 0 and security + 1 < titles.size() and titles[security + 1] == "Emergency",
			"The sections of %%ModulesPanel are %s: Emergency does not come right after Security." % [titles])
	expect(titles.count("Emergency") == 1, "%%ModulesPanel has %d sections titled Emergency." % titles.count("Emergency"))


## "listing the variables and methods of AC-1", with every exported value 0: a new city's values (build_cost 2500).
func AC26_the_Emergency_section_lists_the_12_variables_and_the_8_methods_of_AC1() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	var section := _section(panel, "Emergency")
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Emergency"]), "Texts in the unfolded section Emergency, in tree order")


func AC26_after_a_run_that_calls_Emergency_expand_the_section_shows_building_count_1_at_its_next_refresh() -> void:
	var stage := open_city_stage()
	var editor := _stage_editor(stage)
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Emergency")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Emergency", "building_count"), "0", "Emergency: the value next to building_count before the run")
	var printed := run_once(editor, "import Emergency\nprint(Emergency.expand())")
	expect_eq(printed, ["true"] as Array[String], "What the run of Emergency.expand() printed")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Emergency", "building_count"), "1", "Emergency: the value next to building_count at the panel's next refresh")
	expect_eq(_value_next_to(panel, "Emergency", "truck_count"), "2", "Emergency: the value next to truck_count at the panel's next refresh")


# --- Helpers ---------------------------------------------------------------------------------------------

## The City stage of the starting city with fires started through %City.StartFire on (0, 0) and (-1, 2), one frame later
## (the next refresh of the buildings). Null, with the problem reported, when that cannot be done.
func _stage_with_two_fires() -> Node3D:
	var stage := open_city_stage()
	var city := _stage_node(stage, "City")
	if city == null:
		return null
	if not city.has_method("StartFire"):
		problem("%City has no method StartFire(x, z) (Contract).")
		return null
	var first: Variant = city.call("StartFire", FIRST_HOUSE.x, FIRST_HOUSE.y)
	var second: Variant = city.call("StartFire", LAST_HOUSE.x, LAST_HOUSE.y)
	if first != 1 or second != 2:
		problem("Setup: %%City.StartFire on (0, 0) and (-1, 2) returned %s and %s; expected 1 and 2." % [first, second])
		return null
	_frame(stage)
	return stage


## Every live node of the stage made from the flame model, in tree order.
func _markers(stage: Node) -> Array[Node3D]:
	var found: Array[Node3D] = []
	if stage == null:
		return found
	for node in stage.find_children("*", "", true, false):
		if node.scene_file_path == FLAME and node is Node3D and _is_live(node) and not _has_dying_ancestor(node, stage):
			found.append(node as Node3D)
	return found


func _has_dying_ancestor(node: Node, stage: Node) -> bool:
	var current := node.get_parent()
	while current != null and current != stage:
		if current.is_queued_for_deletion():
			return true
		current = current.get_parent()
	return false


## The marker whose position is within MARKER_ACROSS_TOLERANCE of the cell's centre, across (X and Z); null for none.
func _marker_over(markers: Array[Node3D], cell: Vector2i) -> Node3D:
	var centre := _cell(cell)
	for marker in markers:
		var at := marker.global_position
		if Vector2(at.x - centre.x, at.z - centre.z).length() <= MARKER_ACROSS_TOLERANCE:
			return marker
	return null


func _positions(markers: Array[Node3D]) -> String:
	var texts: Array[String] = []
	for marker in markers:
		texts.append(_v(marker.global_position))
	return "[%s]" % ", ".join(PackedStringArray(texts))


func _expect_markers_at_scale_1(markers: Array[Node3D], when: String) -> void:
	if markers.is_empty():
		problem("No flame marker on the City stage %s." % when)
	for marker in markers:
		var scale := marker.global_transform.basis.get_scale()
		expect(scale.distance_to(Vector3.ONE) <= SCALE_TOLERANCE,
				"The flame marker at %s has global scale %s %s; G2 shows it at scale 1." % [_v(marker.global_position), scale, when])


## G2's roof height: the highest point where the vertical line through the house model's origin (the cell's centre) meets
## the triangles of its meshes; the model's top (bounding box) when the line meets none. Read from the scene's state, as
## _scene_mesh_bounds does, without making an instance. -1, with the problem reported, when the house model cannot be read.
func _roof_height() -> float:
	if not ResourceLoader.exists(HOUSE):
		problem("%s does not exist." % HOUSE)
		return -1.0
	var state := (load(HOUSE) as PackedScene).get_state()
	var placed := {}
	var best := -INF
	var top := -INF
	for i in state.get_node_count():
		var path := String(state.get_node_path(i))
		var parent := String(state.get_node_path(i, true))
		var local := Transform3D.IDENTITY
		var mesh: Mesh = null
		for p in state.get_node_property_count(i):
			var property := state.get_node_property_name(i, p)
			if property == &"transform":
				local = state.get_node_property_value(i, p)
			elif property == &"mesh":
				mesh = state.get_node_property_value(i, p) as Mesh
		var to_house: Transform3D = Transform3D.IDENTITY if i == 0 else (placed.get(parent, Transform3D.IDENTITY) as Transform3D) * local
		placed[path] = to_house
		if mesh == null:
			continue
		top = maxf(top, (to_house * mesh.get_aabb()).end.y)
		var faces := mesh.get_faces()
		for f in range(0, faces.size() - 2, 3):
			var hit: Variant = Geometry3D.ray_intersects_triangle(Vector3(0, 1000, 0), Vector3.DOWN,
					to_house * faces[f], to_house * faces[f + 1], to_house * faces[f + 2])
			if hit != null and (hit as Vector3).y > best:
				best = (hit as Vector3).y
	if best == -INF and top == -INF:
		problem("%s has no mesh." % HOUSE)
		return -1.0
	return best if best != -INF else top
