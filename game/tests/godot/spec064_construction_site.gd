extends "res://tests/godot/checks.gd"
## Spec 064 - Construction site: a new building's cell shows a site with a swinging crane for a few seconds before the
## building appears. The City-stage criteria AC-7 to AC-16, and the automated part of AC-17 (the site model stays inside
## its lot). The Scripting criteria AC-1 to AC-6, AC-18 and AC-19 are in World/ConstructionSitesTests.cs.
##
## As the spec says:
## - every check builds its own copy of CityStage.tscn (open_city_stage): "the starting city", 20 houses on the first 20
##   cells of the fill order; "in the remote inspector" is setting the property on %City;
## - a node "is a site" when its scene file path is SITE, "is a house" when it is HOUSE;
## - spec 066 (Building variants facing their street) restates two things: a house or shop is the variant of its cell
##   (look_model and is_look in checks.gd: the 21st cell (1, 2) shows variant c, building_house_small_c.glb), and a site
##   or building is turned to its cell's facing (F3, F4; was: no rotation): (1, 2) faces +X, a yaw of 90 degrees.
##   _expect_kind_at and _expect_all compare with the variant and the facing; AC8's check is renamed from
##   AC8_the_new_house_is_a_site_at_its_cell_centre_on_y_0_with_no_rotation_and_scale_1. Spec 066's own checks are in
##   spec066_building_variants.gd;
## - real time passes in frames. One frame of s seconds is what the engine does every frame, written out: _process(s) on
##   the stage root (it comes first in tree order), then %ClockBar.Advance(s), the clock bar's own _process. Checks never
##   wait for real frames. Frames here are FRAME = 0.25 s, exact in binary, so "after t s", the first frame at or after
##   t seconds, is never off by a rounding error. Time is counted from the end of the frame that placed the building;
##   whether that frame's own time counts toward the site is left to the game, and no check depends on it (every "still
##   a site" is checked at least 0.25 s before the end, every "a house" at the end or later);
## - "the clock paused" is a press of %ClockBar's %PauseButton, "4x" two presses of %SpeedUpButton (spec 012);
## - the 21st to 23rd buildings go on cells (1, 2), (-2, -2) and (2, -2) (G2's fill order, as spec 053's checks say),
##   whose centres are (20, 0, 40), (-40, 0, -40) and (40, 0, -40);
## - positions are compared within 0.05 m.
##
## Rules of the spec checked here beyond the numbered criteria are named after their criterion and rule:
## AC9_B2 (the animation's length and speed), AC12_B7 (another building on the cell of a removed site), AC12_B8 (a
## building removed and put back between two updates).
##
## What no check here judges: AC-17's look (fenced scaffolding with a Sun tower crane, on its cell inside its streets, the
## jib at a different angle in two screenshots 1 s apart). The qa-agent takes those screenshots at verify.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec064_construction_site.gd

const SITE := "res://assets/models/effects/site_construction.glb"
const HOUSE := "res://assets/models/buildings/building_house_small.glb"
const SHOP := "res://assets/models/buildings/building_shop_small.glb"
const HOSPITAL := "res://assets/models/buildings/building_hospital_small.glb"

## B2: the crane's animation.
const ANIMATION := "Scene"
const ANIMATION_LENGTH := 4.04
const ANIMATION_LENGTH_TOLERANCE := 0.05

## B3: how long a site stands, in real seconds.
const SITE_SECONDS := 4.0

const FRAME := 0.25
const DISTANCE := 0.05
const CELL := 20.0
## The lot inside a cell's streets: 20 m minus a 7 m street, half on each side, so 6.5 m either way of the centre.
const LOT_HALF := 6.5

## The centres of the 21st, 22nd and 23rd cells of the fill order: (1, 2), (-2, -2), (2, -2).
const NEW_21 := Vector3(20, 0, 40)
const NEW_22 := Vector3(-40, 0, -40)
const NEW_23 := Vector3(40, 0, -40)

## Spec 017 B2: what Housing.expand() takes from Economy.budget.
const HOUSE_COST := 500.0


# --- AC-7: the starting city ---------------------------------------------------------------------

func AC7_with_the_starting_city_Buildings_has_20_children_all_houses_and_none_is_a_site() -> void:
	var stage := _open()
	var buildings := _unique(stage, "Buildings")
	if buildings == null:
		return
	_expect_all(buildings, HOUSE, 20, "right after _Ready")
	_frame(stage)
	_expect_all(buildings, HOUSE, 20, "after the first frame")


# --- AC-8: a house added in the remote inspector -------------------------------------------------

func AC8_count_21_gives_Housing_building_count_21_and_21_children_within_one_frame() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	if city == null or buildings == null:
		return
	city.set("HousingBuildingCount", 21)
	_frame(stage)
	expect_eq(city.get("HousingBuildingCount"), 21, "Housing.building_count (%City.HousingBuildingCount) after one frame")
	expect_eq(_live(buildings).size(), 21, "Children of %Buildings after HousingBuildingCount = 21 and one frame")


## Restated by spec 066 F3, F4: the site is turned to its cell's facing (cell (1, 2): +X, 90 degrees), no longer unturned.
func AC8_the_new_house_is_a_site_at_its_cell_centre_on_y_0_facing_its_street_at_scale_1() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	if city == null or buildings == null:
		return
	city.set("HousingBuildingCount", 21)
	_frame(stage)
	var node := _node_at(buildings, NEW_21)
	if node == null:
		problem("After HousingBuildingCount = 21 and one frame, nothing stands at %s, the centre of cell (1, 2)." % _v(NEW_21))
		return
	expect_eq(node.scene_file_path, SITE, "The scene of the node at %s, the new house's cell, one frame after it was placed" % _v(NEW_21))
	expect(absf(node.global_position.y) <= DISTANCE, "The site stands at y = %.3f, not 0." % node.global_position.y)
	expect_turned(node, look_yaw(Vector2i(1, 2)), "The site at %s" % _v(NEW_21))


func AC8_the_other_20_children_are_the_same_house_nodes_as_before() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	if city == null or buildings == null:
		return
	var before := _ids(buildings)
	city.set("HousingBuildingCount", 21)
	_frame(stage)
	var after := _ids(buildings)
	for id in before:
		expect(after.has(id), "A house node of the starting city (instance id %d) is no longer in %%Buildings after HousingBuildingCount = 21." % id)
	var new_ones := after.filter(func(id: int) -> bool: return not before.has(id))
	expect_eq(new_ones.size(), 1, "New nodes in %Buildings after HousingBuildingCount = 21 and one frame")
	for id in new_ones:
		var node := instance_from_id(id) as Node
		expect(node != null and node.scene_file_path == SITE, "The one new node in %%Buildings is %s, not a site." % (node.scene_file_path if node != null else "freed"))


func AC8_the_new_houses_block_streets_are_in_Streets_in_that_same_frame() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var streets := _unique(stage, "Streets")
	if city == null or streets == null:
		return
	city.set("HousingBuildingCount", 21)
	_frame(stage)
	# Spec 053 B2, B4: cell (1, 2) is in block (0, 1), corners x 0 to 2 and z 2 to 4; its eight segments, each centred
	# halfway between its two corners, a corner (x, z) being the point (20x - 10, 0, 20z - 10).
	var centres: Array[Vector2] = []
	for x in [0, 1]:
		centres.append(Vector2(20 * x, 30))   # z = 2, from (x, 2) to (x + 1, 2)
		centres.append(Vector2(20 * x, 70))   # z = 4
	for z in [2, 3]:
		centres.append(Vector2(-10, 20 * z))  # x = 0, from (0, z) to (0, z + 1)
		centres.append(Vector2(30, 20 * z))   # x = 2
	var boxes := _piece_centres(streets)
	for wanted in centres:
		var found := false
		for at: Vector2 in boxes:
			if at.distance_to(wanted) <= DISTANCE:
				found = true
				break
		expect(found, "In the frame the house of cell (1, 2) was placed, %%Streets has no piece centred on (%.1f, %.1f), a segment of its block." % [wanted.x, wanted.y])


# --- AC-9: the crane ----------------------------------------------------------------------------

func AC9_the_sites_AnimationPlayer_is_playing_Scene_from_its_start() -> void:
	var stage := _open()
	var site := _place_house_site(stage)
	var player := _player_of(site)
	if player == null:
		return
	expect(player.is_playing(), "The site's AnimationPlayer is not playing one frame after the site appeared.")
	expect_eq(String(player.current_animation), ANIMATION, "The site's AnimationPlayer's current animation")
	expect(player.current_animation_position <= DISTANCE,
			"The site's animation is at %.3f s one frame after the site appeared, not at its start." % player.current_animation_position)


func AC9_the_animation_loops_5_s_later_with_the_clock_paused_it_is_still_playing() -> void:
	var stage := _open()
	if not _press_clock_button(stage, "PauseButton"):
		return
	var site := _place_house_site(stage)
	var player := _player_of(site)
	if player == null:
		return
	_pass(stage, 5.0)
	player.advance(5.0)
	expect(_is_live(site) and site.scene_file_path == SITE, "With the clock paused, the site is gone 5 s after it appeared.")
	expect(player.is_playing(), "The site's AnimationPlayer stopped within 5 s: the animation (%.2f s long) does not loop." % _length(player))
	expect_eq(String(player.current_animation), ANIMATION, "The site's current animation 5 s later")


func AC9_the_animation_loops_5_s_of_animation_with_the_clock_running_it_is_still_playing() -> void:
	var stage := _open()
	var site := _place_house_site(stage)
	var player := _player_of(site)
	if player == null:
		return
	# 3 s of frames (the site still stands) and 5 s of the animation's own time.
	_pass(stage, 3.0)
	player.advance(5.0)
	expect(_is_live(site) and site.scene_file_path == SITE, "With the clock running, the site is gone 3 s after it appeared.")
	expect(player.is_playing(), "The site's AnimationPlayer stopped within 5 s of animation: the animation does not loop.")
	expect_eq(String(player.current_animation), ANIMATION, "The site's current animation 5 s later")


func AC9_B2_the_Scene_animation_is_about_4_04_s_long() -> void:
	var stage := _open()
	var player := _player_of(_place_house_site(stage))
	if player == null:
		return
	if not player.has_animation(ANIMATION):
		problem("The site's AnimationPlayer has no animation \"%s\"; it has %s." % [ANIMATION, player.get_animation_list()])
		return
	var length := player.get_animation(ANIMATION).length
	expect(absf(length - ANIMATION_LENGTH) <= ANIMATION_LENGTH_TOLERANCE,
			"The site's animation \"%s\" is %.3f s long, expected about %.2f s (spec 064 B2)." % [ANIMATION, length, ANIMATION_LENGTH])


func AC9_B2_the_crane_plays_at_normal_speed_at_4x_too() -> void:
	var stage := _open()
	if not _press_clock_button(stage, "SpeedUpButton") or not _press_clock_button(stage, "SpeedUpButton"):
		return
	var player := _player_of(_place_house_site(stage))
	if player == null:
		return
	expect(is_equal_approx(player.speed_scale, 1.0), "At 4x the site's AnimationPlayer has speed_scale %.3f, expected 1 (it does not follow the game speed)." % player.speed_scale)
	expect(is_equal_approx(player.get_playing_speed(), 1.0), "At 4x the site's animation plays at speed %.3f, expected 1." % player.get_playing_speed())


# --- AC-10: how long ---------------------------------------------------------------------------

func AC10_at_1x_the_site_stands_after_3_5_s_and_is_a_house_after_4_s() -> void:
	_expect_site_then_house(_open(), "at 1x")


func AC10_at_4x_the_site_stands_after_3_5_s_and_is_a_house_after_4_s() -> void:
	var stage := _open()
	if not _press_clock_button(stage, "SpeedUpButton") or not _press_clock_button(stage, "SpeedUpButton"):
		return
	_expect_site_then_house(stage, "at 4x")


# --- AC-11: while paused -------------------------------------------------------------------------

func AC11_paused_the_site_still_stands_after_6_s_with_its_animation_playing() -> void:
	var stage := _open()
	if not _press_clock_button(stage, "PauseButton"):
		return
	var site := _place_house_site(stage)
	var player := _player_of(site)
	if player == null:
		return
	_pass(stage, 6.0)
	expect(_is_live(site) and site.scene_file_path == SITE, "With the clock paused, the site is gone 6 s after it appeared.")
	expect_eq(_live(_unique(stage, "Buildings")).size(), 21, "Children of %Buildings after 6 s paused")
	expect(player.is_playing(), "With the clock paused, the site's animation is not playing after 6 s.")


func AC11_on_resuming_the_house_appears_after_4_s_more() -> void:
	var stage := _open()
	if not _press_clock_button(stage, "PauseButton"):
		return
	var site := _place_house_site(stage)
	if site == null:
		return
	_pass(stage, 6.0)
	if not _press_clock_button(stage, "PauseButton"):
		return
	_pass(stage, 3.5)
	_expect_kind_at(stage, NEW_21, SITE, "3.5 s after resuming (6 s paused first)")
	_pass(stage, 0.5)
	_expect_kind_at(stage, NEW_21, HOUSE, "4 s after resuming (6 s paused first)")


func AC11_a_site_started_1_s_before_a_5_s_pause_becomes_a_house_3_s_after_resuming() -> void:
	var stage := _open()
	var site := _place_house_site(stage)
	if site == null:
		return
	_pass(stage, 1.0)
	if not _press_clock_button(stage, "PauseButton"):
		return
	_pass(stage, 5.0)
	_expect_kind_at(stage, NEW_21, SITE, "1 s running then 5 s paused")
	if not _press_clock_button(stage, "PauseButton"):
		return
	_pass(stage, 2.5)
	_expect_kind_at(stage, NEW_21, SITE, "1 s running, 5 s paused, then 2.5 s running")
	_pass(stage, 0.5)
	_expect_kind_at(stage, NEW_21, HOUSE, "1 s running, 5 s paused, then 3 s running")


# --- AC-12: removed during its site --------------------------------------------------------------

func AC12_count_back_to_20_one_second_later_leaves_20_houses_and_nothing_at_the_new_cell_within_one_frame() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	if city == null or buildings == null:
		return
	var site := _place_house_site(stage)
	if site == null:
		return
	_pass(stage, 1.0)
	if not _expect_kind_at(stage, NEW_21, SITE, "Setup: 1 s after HousingBuildingCount = 21"):
		return
	city.set("HousingBuildingCount", 20)
	_frame(stage)
	_expect_all(buildings, HOUSE, 20, "one frame after HousingBuildingCount went back to 20")
	expect(not _is_live(site), "One frame after HousingBuildingCount went back to 20, the site's node is still in the tree.")
	expect(_node_at(buildings, NEW_21) == null, "One frame after HousingBuildingCount went back to 20, something still stands at %s." % _v(NEW_21))


func AC12_after_5_s_more_nothing_has_appeared_at_the_new_cell() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	if city == null or buildings == null:
		return
	if _place_house_site(stage) == null:
		return
	_pass(stage, 1.0)
	if not _expect_kind_at(stage, NEW_21, SITE, "Setup: 1 s after HousingBuildingCount = 21"):
		return
	city.set("HousingBuildingCount", 20)
	_frame(stage)
	_pass(stage, 5.0)
	_expect_all(buildings, HOUSE, 20, "5 s after HousingBuildingCount went back to 20")
	expect(_node_at(buildings, NEW_21) == null, "5 s after HousingBuildingCount went back to 20, something stands at %s." % _v(NEW_21))


## B7: "If the same update places another building on that cell, that building gets a new site from zero."
func AC12_B7_a_shop_placed_on_the_cell_of_a_removed_house_site_gets_a_new_site_from_zero() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	if city == null or buildings == null:
		return
	var old_site := _place_house_site(stage)
	if old_site == null:
		return
	_pass(stage, 3.0)
	city.set("HousingBuildingCount", 20)
	city.set("CommercialBuildingCount", 1)
	_frame(stage)
	expect(not _is_live(old_site), "The house's site still has its node after the house was removed and a shop placed on its cell.")
	_expect_kind_at(stage, NEW_21, SITE, "In the frame the shop took the house's cell")
	_pass(stage, 3.5)
	_expect_kind_at(stage, NEW_21, SITE, "3.5 s after the shop took the cell (the house's site had stood 3 s)")
	_pass(stage, 0.5)
	_expect_kind_at(stage, NEW_21, SHOP, "4 s after the shop took the cell")


## B8: a site removed and placed back between two updates keeps its node, and its countdown carries on.
func AC12_B8_a_site_removed_and_put_back_between_two_frames_keeps_its_node_and_its_countdown() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return
	var site := _place_house_site(stage)
	if site == null:
		return
	var id := site.get_instance_id()
	_pass(stage, 2.0)
	city.set("HousingBuildingCount", 20)
	city.set("HousingBuildingCount", 21)
	_frame(stage)
	var node := _node_at(_unique(stage, "Buildings"), NEW_21)
	expect(node != null and node.get_instance_id() == id, "After HousingBuildingCount went to 20 and back to 21 between two frames, the node at %s is not the same site node." % _v(NEW_21))
	_pass(stage, 1.25)  # 3.5 s since the site appeared
	_expect_kind_at(stage, NEW_21, SITE, "3.5 s after the site appeared (removed and put back at 2 s)")
	_pass(stage, 0.5)   # 4 s
	_expect_kind_at(stage, NEW_21, HOUSE, "4 s after the site appeared (removed and put back at 2 s): its countdown restarted")


func AC12_B8_a_finished_house_removed_and_put_back_between_two_frames_keeps_its_node() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return
	if _place_house_site(stage) == null:
		return
	_pass(stage, SITE_SECONDS)
	var house := _node_at(_unique(stage, "Buildings"), NEW_21)
	if house == null or not is_look(house, HOUSE):
		problem("Setup: 4 s after HousingBuildingCount = 21 there is no house at %s." % _v(NEW_21))
		return
	var id := house.get_instance_id()
	city.set("HousingBuildingCount", 20)
	city.set("HousingBuildingCount", 21)
	_frame(stage)
	var node := _node_at(_unique(stage, "Buildings"), NEW_21)
	expect(node != null and node.get_instance_id() == id and is_look(node, HOUSE),
			"After HousingBuildingCount went to 20 and back to 21 between two frames, the finished house at %s did not keep its node." % _v(NEW_21))


# --- AC-13: many at once --------------------------------------------------------------------------

func AC13_raising_the_count_from_20_to_23_in_one_frame_gives_three_sites() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return
	city.set("HousingBuildingCount", 23)
	_frame(stage)
	for at in [NEW_21, NEW_22, NEW_23]:
		_expect_kind_at(stage, at, SITE, "One frame after HousingBuildingCount = 23")


func AC13_the_three_sites_all_become_houses_in_the_same_frame() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	if city == null or buildings == null:
		return
	city.set("HousingBuildingCount", 23)
	_frame(stage)
	for at in [NEW_21, NEW_22, NEW_23]:
		if not _expect_kind_at(stage, at, SITE, "Setup: one frame after HousingBuildingCount = 23"):
			return
	var elapsed := 0.0
	while elapsed < SITE_SECONDS + 1.0:
		_frame(stage)
		elapsed += FRAME
		var houses := 0
		for at in [NEW_21, NEW_22, NEW_23]:
			var node := _node_at(buildings, at)
			if node != null and is_look(node, HOUSE):
				houses += 1
		if houses == 0:
			continue
		expect_eq(houses, 3, "Houses among the three new buildings in the first frame one of them became a house (%.2f s)" % elapsed)
		_expect_all(buildings, HOUSE, 23, "in the frame the three sites ended")
		return
	problem("None of the three sites became a house within %.1f s." % (SITE_SECONDS + 1.0))


# --- AC-14: through the program ------------------------------------------------------------------

func AC14_a_Run_of_Housing_expand_counts_the_house_and_its_cost_at_once_and_shows_a_site() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var editor := _editor(stage)
	var buildings := _unique(stage, "Buildings")
	if city == null or editor == null or buildings == null:
		return
	var budget_before: float = city.get("EconomyBudget")
	run_once(editor, "import Housing\nHousing.expand()")
	expect_eq(city.get("HousingBuildingCount"), 21, "Housing.building_count right after the Run of Housing.expand()")
	var budget_after: float = city.get("EconomyBudget")
	expect(absf(budget_before - HOUSE_COST - budget_after) <= 0.001,
			"Economy.budget right after the Run: expected %.2f (lower by the house's cost, %d), got %.2f." % [budget_before - HOUSE_COST, int(HOUSE_COST), budget_after])
	expect_eq(_live(buildings).size(), 21, "Children of %Buildings right after the Run of Housing.expand()")
	_expect_kind_at(stage, NEW_21, SITE, "Right after the Run of Housing.expand()")


func AC14_four_seconds_after_the_Run_the_new_house_is_a_house() -> void:
	var stage := _open()
	var editor := _editor(stage)
	if editor == null:
		return
	run_once(editor, "import Housing\nHousing.expand()")
	if not _expect_kind_at(stage, NEW_21, SITE, "Setup: right after the Run of Housing.expand()"):
		return
	_pass(stage, SITE_SECONDS)
	_expect_kind_at(stage, NEW_21, HOUSE, "4 s after the Run of Housing.expand()")
	_expect_all(_unique(stage, "Buildings"), HOUSE, 21, "4 s after the Run of Housing.expand()")


# --- AC-15: every building type ------------------------------------------------------------------

func AC15_a_shop_gets_a_site_that_becomes_building_shop_small() -> void:
	_expect_type_site(SHOP, "CommercialBuildingCount")


func AC15_a_hospital_gets_a_site_that_becomes_building_hospital_small() -> void:
	_expect_type_site(HOSPITAL, "HealthBuildingCount")


func _expect_type_site(model: String, property: String) -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return
	city.set(property, int(city.get(property)) + 1)
	_frame(stage)
	_expect_kind_at(stage, NEW_21, SITE, "One frame after %s + 1" % property)
	_pass(stage, 3.5)
	_expect_kind_at(stage, NEW_21, SITE, "3.5 s after %s + 1" % property)
	_pass(stage, 0.5)
	_expect_kind_at(stage, NEW_21, model, "4 s after %s + 1" % property)


# --- AC-16: no collision -------------------------------------------------------------------------

func AC16_no_CollisionObject3D_under_Buildings_while_a_site_stands() -> void:
	var stage := _open()
	var buildings := _unique(stage, "Buildings")
	if buildings == null:
		return
	if _place_house_site(stage) == null:
		return
	if not _expect_kind_at(stage, NEW_21, SITE, "Setup: one frame after HousingBuildingCount = 21"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: a site has no collision." % [buildings.get_path_to(node), node.get_class()])


# --- AC-17, automated part: the site fits its lot ------------------------------------------------

## Not AC-17's look, which the user judges from screenshots: only that the model, at the start of its animation, stays on
## its cell inside its streets (origin at the lot centre, 13 x 13 m inside 7 m streets) and that it stands on the ground
## at every point of its swing. The swing's reach is not checked: a rotated part's box (its mesh box turned) is larger
## than the part, so it would over-state the jib's reach; that the jib stays over the lot is part of the look.
func AC17_the_site_model_starts_inside_its_lot_and_stands_on_the_ground_at_every_point_of_its_swing() -> void:
	var stage := _open()
	if not _press_clock_button(stage, "PauseButton"):
		return
	var site := _place_house_site(stage)
	var player := _player_of(site)
	if player == null:
		return
	if not player.has_animation(ANIMATION):
		problem("The site's AnimationPlayer has no animation \"%s\"; it has %s." % [ANIMATION, player.get_animation_list()])
		return
	var length := player.get_animation(ANIMATION).length
	for step in 9:
		var t := length * step / 8.0
		player.seek(t, true)
		var box := _mesh_box(site)
		if box.size == Vector3.ZERO:
			problem("%s has no mesh." % SITE)
			return
		# Relative to the centre of the site's cell.
		var from := box.position - NEW_21
		var to := box.end - NEW_21
		if step == 0:
			expect(from.x >= -LOT_HALF - DISTANCE and to.x <= LOT_HALF + DISTANCE and from.z >= -LOT_HALF - DISTANCE and to.z <= LOT_HALF + DISTANCE,
					"At %.2f s of \"%s\" the site spans x %.2f to %.2f and z %.2f to %.2f from its cell's centre: it leaves its 13 x 13 m lot (-6.5 to 6.5)." % [t, ANIMATION, from.x, to.x, from.z, to.z])
		expect(absf(box.position.y) <= DISTANCE, "At %.2f s of \"%s\" the site's bottom is at y = %.3f, not 0." % [t, ANIMATION, box.position.y])


# --- Helpers --------------------------------------------------------------------------------------

func _open() -> Node3D:
	return open_city_stage()


func _unique(stage: Node, node_name: String) -> Node:
	if stage == null:
		return null
	var node := stage.get_node_or_null("%" + node_name)
	if node == null:
		problem("The City stage has no node with the scene-unique name %s." % node_name)
	return node


func _editor(stage: Node) -> Node:
	var window := _unique(stage, "CodeEditorWindow")
	if window == null:
		return null
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
	return editor


## One frame of FRAME seconds: the stage root's _process, then the clock bar's (see the header).
func _frame(stage: Node, seconds: float = FRAME) -> void:
	if stage == null:
		return
	if not stage.has_method("_process"):
		problem("The City stage's root has no _process: it does no per-frame work.")
		return
	stage.call("_process", seconds)
	advance_clock(stage, seconds)


## Frames of FRAME seconds until `seconds` have passed (a multiple of FRAME).
func _pass(stage: Node, seconds: float) -> void:
	var frames := roundi(seconds / FRAME)
	for _i in frames:
		_frame(stage)


func _press_clock_button(stage: Node, button_name: String) -> bool:
	var bar := _unique(stage, "ClockBar")
	if bar == null:
		return false
	var button := bar.get_node_or_null("%" + button_name) as Button
	if button == null:
		problem("%%ClockBar has no Button with the scene-unique name %s." % button_name)
		return false
	button.pressed.emit()
	return true


## Sets HousingBuildingCount to 21 and runs one frame. The node at the new house's cell, which should be a site; null,
## with the problem reported, when nothing stands there or it is not a site.
func _place_house_site(stage: Node) -> Node3D:
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	if city == null or buildings == null:
		return null
	city.set("HousingBuildingCount", 21)
	_frame(stage)
	var node := _node_at(buildings, NEW_21)
	if node == null:
		problem("One frame after HousingBuildingCount = 21, nothing stands at %s." % _v(NEW_21))
		return null
	if node.scene_file_path != SITE:
		problem("One frame after HousingBuildingCount = 21, the node at %s is %s, not a site (%s)." % [_v(NEW_21), node.scene_file_path, SITE])
		return null
	return node


## The one AnimationPlayer inside a site. Null, with the problem reported, when there is none or more than one.
func _player_of(site: Node) -> AnimationPlayer:
	if site == null:
		return null
	var players := site.find_children("*", "AnimationPlayer", true, false)
	if players.size() != 1:
		problem("The site holds %d AnimationPlayers, expected 1." % players.size())
		return null
	return players[0] as AnimationPlayer


func _length(player: AnimationPlayer) -> float:
	return player.get_animation(ANIMATION).length if player.has_animation(ANIMATION) else 0.0


## The node at `at` is an instance of `model` (spec 066: the variant of its cell), turned to its cell's facing at scale 1
## (spec 066 F3, F4; was: not rotated). False, with the problem reported, when it is not.
func _expect_kind_at(stage: Node, at: Vector3, model: String, when: String) -> bool:
	var node := _node_at(_unique(stage, "Buildings"), at)
	if node == null:
		problem("%s: nothing stands at %s." % [when, _v(at)])
		return false
	var wanted := look_model(model, look_cell(at))
	if node.scene_file_path != wanted:
		problem("%s: the node at %s is %s, expected %s." % [when, _v(at), node.scene_file_path.get_file(), wanted.get_file()])
		return false
	var before := _problems.size()
	expect_turned(node, look_yaw(look_cell(at)), "%s: the %s at %s" % [when, wanted.get_file(), _v(at)])
	return _problems.size() == before


## AC-10: placed at 1x or 4x, the new house is still a site after 3.5 s and a house after 4 s, with 21 houses.
func _expect_site_then_house(stage: Node, speed: String) -> void:
	var site := _place_house_site(stage)
	if site == null:
		return
	_pass(stage, 3.5)
	_expect_kind_at(stage, NEW_21, SITE, "%s, 3.5 s after the site appeared" % speed)
	_pass(stage, 0.5)
	_expect_kind_at(stage, NEW_21, HOUSE, "%s, 4 s after the site appeared" % speed)
	expect(not _is_live(site), "%s, 4 s after the site appeared, the site's node is still in the tree." % speed)
	_expect_all(_unique(stage, "Buildings"), HOUSE, 21, "%s, 4 s after the site appeared" % speed)


## %Buildings has `count` live children, every one an instance of `model` (spec 066: the variant of its cell).
func _expect_all(buildings: Node, model: String, count: int, when: String) -> void:
	if buildings == null:
		return
	var children := _live(buildings)
	expect_eq(children.size(), count, "Children of %%Buildings %s" % when)
	for child in children:
		if not is_look(child, model):
			var where := _v((child as Node3D).global_position) if child is Node3D else "(not a Node3D)"
			problem("%s, %%Buildings holds %s at %s, not a %s." % [when, child.scene_file_path.get_file(), where, model.get_file()])


func _is_live(node: Node) -> bool:
	return is_instance_valid(node) and not node.is_queued_for_deletion() and node.is_inside_tree()


## The children of a node that are not freed or queued to be freed.
func _live(parent: Node) -> Array[Node]:
	var children: Array[Node] = []
	if parent == null:
		return children
	for child in parent.get_children():
		if not child.is_queued_for_deletion():
			children.append(child)
	return children


func _ids(parent: Node) -> Array:
	var ids := []
	for child in _live(parent):
		ids.append(child.get_instance_id())
	return ids


## The live child of %Buildings standing at `at` (within DISTANCE), or null.
func _node_at(buildings: Node, at: Vector3) -> Node3D:
	for child in _live(buildings):
		if child is Node3D and (child as Node3D).global_position.distance_to(at) <= DISTANCE:
			return child
	return null


## The X, Z centre of the mesh box of every piece of %Streets.
func _piece_centres(streets: Node) -> Array[Vector2]:
	var centres: Array[Vector2] = []
	for piece in _live(streets):
		var box := _mesh_box(piece)
		if box.size != Vector3.ZERO:
			var centre := box.get_center()
			centres.append(Vector2(centre.x, centre.z))
	return centres


## The world box of every mesh under `node` (and of `node` itself when it is one).
func _mesh_box(node: Node) -> AABB:
	var merged := AABB()
	var first := true
	var meshes := node.find_children("*", "MeshInstance3D", true, false)
	if node is MeshInstance3D:
		meshes.append(node)
	for mesh: MeshInstance3D in meshes:
		if mesh.mesh == null:
			continue
		var box := mesh.global_transform * mesh.get_aabb()
		merged = box if first else merged.merge(box)
		first = false
	return merged


func _is_identity(basis: Basis) -> bool:
	return basis.x.distance_to(Vector3.RIGHT) <= 0.0001 and basis.y.distance_to(Vector3.UP) <= 0.0001 \
			and basis.z.distance_to(Vector3.BACK) <= 0.0001


func _v(v: Vector3) -> String:
	return "(%.3f, %.3f, %.3f)" % [v.x, v.y, v.z]
