extends "res://tests/godot/checks.gd"
## Spec 065 - Ruins and dust: a collapsed building leaves a rubble pile under a passing dust cloud, a burnt house a charred
## house, and a ruin keeps its block's streets until a new building takes its cell. The City-stage criteria AC-12 to AC-18
## (R10, R11, R13). The Scripting criteria AC-1 to AC-11 are in game/tests/ProjectH.Scripting.Tests/World/RuinsTests.cs.
##
## As the spec says:
## - every check builds its own copy of CityStage.tscn (open_city_stage): "the starting city", 20 houses on the first 20
##   cells of the fill order, the clock at 1x at the very start of its first month; the check base turns chance events off
##   on every City node as it enters the tree (D-171), so the only earthquake is the one scheduled and the only fire the one
##   started;
## - "with %City.HousingBuildingCount set to 1 and one frame" leaves the house on (0, 0) alone: %Streets holds the 8
##   segments and 4 crossings of block (0, 0), 12 pieces;
## - a node "is" a model when its scene file path is that model (RUBBLE, BURNT, DUST, SITE); "at (x, y, z)" is its global
##   position within DISTANCE; "not turned, scale 1" is a yaw of 0 within 1 degree, upright, at scale 1. Spec 066 F3
##   restates it for ruins and sites: they turn to their cell's facing ((0, 0) faces -Z, a yaw of 180 degrees); dust clouds
##   still stand unturned (expect_turned and look_yaw in checks.gd). The two AC13/AC14 checks named "not_turned" for the
##   charred house and the rubble pile are renamed "facing_its_street";
## - one frame of s seconds is what the engine does every frame, written out: the stage root's _process(s), then
##   %ClockBar.Advance(s) (where the clock ticks, and where a month step runs), then every AnimationPlayer under %Dust
##   that the engine would process (callback mode idle or physics) and that stood when the frame began advances by s, as
##   the engine's own animation processing does every frame (a cloud added during a frame starts playing at the next). Checks never wait for real frames, so nothing that counts real time outside these three (a
##   SceneTreeTimer, a Tween) moves during a check: the dust's life is the animation's own, ended by its AnimationPlayer
##   (animation_finished) or counted from the stage's frames. A player the game drives itself (callback mode manual) is
##   not advanced here;
## - FRAME (0.25 s) is used to reach a fire's end or a month step; DUST_FRAME (0.05 s) times the dust. "The frame the house
##   leaves %Buildings" is the first frame after which no live node stands at its cell's centre in %Buildings;
## - "the next month begins" is frames until %ClockBar raises MonthBegan (the month step runs inside that frame's clock
##   advance, and the stage refreshes %Buildings in the same handler); when %Buildings still holds the collapsed house after
##   that frame, one more frame is allowed, and the ruin and the dust are read in the frame the house has left;
## - the clock "at 4x" is two presses of %SpeedUpButton from launch; "paused" a press of %PauseButton (spec 012).
##
## Rules of the spec checked here beyond the numbered criteria are named after their criterion and rule: AC12_R13 (no
## ruins in the sandbox), AC13_R10 (a ruin that stays keeps its node), AC14_R11 (the dust's animation and speed; one
## cloud per collapse), AC16_R6 (a ruin replaced and its replacement removed while a site does not come back), AC18_R10
## (every ruin drawn fits its 13 m lot).
##
## Not checked here: R12 (a rubble pile whose cell a waiting building takes within the same month step shows neither pile
## nor dust): it needs a full grid of 1681 buildings on the stage. Its grid part is RuinsTests.AC8_R12_; the stage part is
## a person's check (see Game/RuinsAndDustGameTests.cs).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec065_ruins_and_dust.gd

const RUBBLE := "res://assets/models/effects/ruin_rubble.glb"
const BURNT := "res://assets/models/effects/ruin_burnt_house.glb"
const DUST := "res://assets/models/effects/effect_dust.glb"
const SITE := "res://assets/models/effects/site_construction.glb"
const HOUSE := "res://assets/models/buildings/building_house_small.glb"

## R11: the dust's animation, 49 frames at 24 fps.
const ANIMATION := "Scene"
const ANIMATION_LENGTH := 2.042
const ANIMATION_LENGTH_TOLERANCE := 0.01

## AC-15: the dust is still there 1.9 real seconds after it appeared and gone 2.1 real seconds after.
const DUST_STILL := 1.9
const DUST_GONE := 2.1

const FRAME := 0.25
const DUST_FRAME := 0.05
const DISTANCE := 0.05
const MONTH_SECONDS := 10.0
## A fire nobody fights burns its house down 12 clock seconds after it starts (spec 042).
const BURN_SECONDS := 12.0

## Spec 053: 44 segments and 15 crossings with the starting city; 8 and 4 with the house on (0, 0) alone; 40 and 14 with 19
## houses (block (-1, 1) empty).
const STARTING_PIECES := 59
const ONE_HOUSE_PIECES := 12
const NINETEEN_HOUSE_PIECES := 54

## D-104: a building may take 13 x 13 m of its 20 m cell.
const LOT_HALF := 6.5

const ORIGIN := Vector3.ZERO


# --- AC-12: the nodes ------------------------------------------------------------------------------

func AC12_right_after_Ready_Ruins_and_Dust_exist_as_Node3D_and_have_no_children() -> void:
	var stage := open_city_stage()
	for node_name in ["Ruins", "Dust"]:
		var node := _unique(stage, node_name)
		if node == null:
			continue
		expect(node is Node3D, "%%%s is a %s, not a Node3D (R10, R11)." % [node_name, node.get_class()])
		expect_eq(_live(node).size(), 0, "Children of %%%s right after _Ready" % node_name)


func AC12_right_after_Ready_Buildings_has_20_children_and_Streets_59() -> void:
	var stage := open_city_stage()
	var buildings := _unique(stage, "Buildings")
	var streets := _unique(stage, "Streets")
	if buildings == null or streets == null:
		return
	expect_eq(_live(buildings).size(), 20, "Children of %Buildings right after _Ready")
	expect_eq(_live(streets).size(), STARTING_PIECES, "Pieces in %Streets right after _Ready")
	# Hooks every later check needs: the scene-unique Ruins and Dust.
	_unique(stage, "Ruins")
	_unique(stage, "Dust")


## R13: "The sandbox draws no world, so it shows no ruins or dust."
func AC12_R13_the_sandbox_has_no_Ruins_or_Dust_node() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	for node_name in ["Ruins", "Dust"]:
		expect(sandbox.get_node_or_null("%" + node_name) == null, "The sandbox has a node with the scene-unique name %s." % node_name)
		for node in sandbox.find_children(node_name, "", true, false):
			problem("The sandbox has a node named %s (%s)." % [node_name, sandbox.get_path_to(node)])


# --- AC-13: a burnt house leaves a charred house ------------------------------------------------------

## Restated by spec 066 F3: the charred house turns to its cell's facing ((0, 0): -Z, 180 degrees), no longer unturned.
func AC13_in_the_frame_the_burnt_house_leaves_Buildings_Ruins_holds_one_charred_house_at_0_0_0_facing_its_street_scale_1() -> void:
	var stage := _burnt_house_stage()
	if stage == null:
		return
	var ruins := _unique(stage, "Ruins")
	if ruins == null:
		return
	var children := _live(ruins)
	expect_eq(children.size(), 1, "Children of %Ruins in the frame the burnt house left %Buildings")
	if children.size() != 1:
		return
	_expect_model_at(children[0], BURNT, ORIGIN, "The child of %Ruins in the frame the burnt house left %Buildings", look_yaw(Vector2i.ZERO))


func AC13_in_that_frame_Dust_and_Fires_have_no_child_and_Streets_still_has_12_pieces() -> void:
	var stage := _burnt_house_stage()
	if stage == null:
		return
	var dust := _unique(stage, "Dust")
	var fires := _unique(stage, "Fires")
	var streets := _unique(stage, "Streets")
	if dust != null:
		expect_eq(_live(dust).size(), 0, "Children of %Dust in the frame the burnt house left %Buildings (a charred house gets no dust)")
	if fires != null:
		expect_eq(_live(fires).size(), 0, "Children of %Fires in the frame the burnt house left %Buildings")
	if streets != null:
		expect_eq(_live(streets).size(), ONE_HOUSE_PIECES, "Pieces in %Streets in the frame the burnt house left %Buildings (the charred house keeps block (0, 0))")


## R10: "A ruin that stays keeps its node", through clock ticks and a month step.
func AC13_R10_the_charred_house_keeps_its_node_through_the_next_month_step() -> void:
	var stage := _burnt_house_stage()
	if stage == null:
		return
	var ruins := _unique(stage, "Ruins")
	if ruins == null or _live(ruins).size() != 1:
		problem("Setup: %Ruins does not hold one child in the frame the burnt house left %Buildings.")
		return
	var id := _live(ruins)[0].get_instance_id()
	_pass(stage, MONTH_SECONDS)
	var children := _live(ruins)
	expect(children.size() == 1 and children[0].get_instance_id() == id,
			"Ten clock seconds after the burn-down (a month step among them), %Ruins does not hold the same charred house node.")


# --- AC-14: a collapse leaves a rubble pile under a dust cloud ------------------------------------------

## Restated by spec 066 F3: the rubble pile turns to its cell's facing ((0, 0): -Z, 180 degrees), no longer unturned.
func AC14_in_the_frame_of_the_collapse_Buildings_has_no_child_and_Ruins_holds_one_rubble_pile_at_0_0_0_facing_its_street_scale_1() -> void:
	var stage := _collapse_stage()
	if stage == null:
		return
	var ruins := _unique(stage, "Ruins")
	if ruins == null:
		return
	var children := _live(ruins)
	expect_eq(children.size(), 1, "Children of %Ruins in the frame the collapsed house left %Buildings")
	if children.size() == 1:
		_expect_model_at(children[0], RUBBLE, ORIGIN, "The child of %Ruins in the frame of the collapse", look_yaw(Vector2i.ZERO))


func AC14_in_that_frame_Dust_holds_one_dust_cloud_at_0_0_0_not_turned_scale_1() -> void:
	var stage := _collapse_stage()
	if stage == null:
		return
	var dust := _unique(stage, "Dust")
	if dust == null:
		return
	var children := _live(dust)
	expect_eq(children.size(), 1, "Children of %Dust in the frame of the collapse")
	if children.size() == 1:
		_expect_model_at(children[0], DUST, ORIGIN, "The child of %Dust in the frame of the collapse")


func AC14_in_that_frame_the_dust_clouds_AnimationPlayer_plays_Scene_from_its_start_with_loop_mode_none() -> void:
	var stage := _collapse_stage()
	if stage == null:
		return
	var player := _dust_player(stage)
	if player == null:
		return
	expect(player.is_playing(), "The dust cloud's AnimationPlayer is not playing in the frame of the collapse.")
	expect_eq(String(player.current_animation), ANIMATION, "The dust cloud's current animation")
	expect(player.current_animation_position <= 0.001,
			"The dust cloud's animation is at %.3f s in the frame it appeared, not at its start." % player.current_animation_position)
	if player.has_animation(ANIMATION):
		expect_eq(player.get_animation(ANIMATION).loop_mode, Animation.LOOP_NONE, "Loop mode of the dust cloud's animation (Animation.LOOP_NONE is 0)")


func AC14_in_that_frame_Streets_still_has_12_pieces() -> void:
	var stage := _collapse_stage()
	if stage == null:
		return
	var streets := _unique(stage, "Streets")
	if streets != null:
		expect_eq(_live(streets).size(), ONE_HOUSE_PIECES, "Pieces in %Streets in the frame of the collapse (the rubble pile keeps block (0, 0))")


## R11: the model's "Scene" animation, 2.042 s (49 frames at 24 fps), played at normal speed at 4x too.
func AC14_R11_the_dust_plays_the_2_042_s_Scene_animation_at_normal_speed_at_4x() -> void:
	var stage := _collapse_stage(2)
	if stage == null:
		return
	var player := _dust_player(stage)
	if player == null:
		return
	if not player.has_animation(ANIMATION):
		problem("The dust cloud's AnimationPlayer has no animation \"%s\"; it has %s." % [ANIMATION, player.get_animation_list()])
		return
	var length := player.get_animation(ANIMATION).length
	expect(absf(length - ANIMATION_LENGTH) <= ANIMATION_LENGTH_TOLERANCE,
			"The dust cloud's animation \"%s\" is %.3f s long, expected about %.3f s (R11)." % [ANIMATION, length, ANIMATION_LENGTH])
	expect(is_equal_approx(player.speed_scale, 1.0), "At 4x the dust cloud's AnimationPlayer has speed_scale %.3f, expected 1." % player.speed_scale)
	expect(is_equal_approx(player.get_playing_speed(), 1.0), "At 4x the dust cloud's animation plays at speed %.3f, expected 1." % player.get_playing_speed())


## R11: "Several collapses in one month step give one cloud each": the starting city and a strength-3 earthquake,
## max(1, round(20 x 9 / 100)) = 2 collapses: two rubble piles and two dust clouds, each cloud on a pile's cell.
func AC14_R11_two_collapses_in_one_month_step_give_two_rubble_piles_and_a_dust_cloud_on_each() -> void:
	var stage := open_city_stage()
	var city := _unique(stage, "City")
	var ruins := _unique(stage, "Ruins")
	var dust := _unique(stage, "Dust")
	if city == null or ruins == null or dust == null:
		return
	if not _schedule(city, 3) or not _to_the_month_step(stage):
		return
	var piles := _live(ruins).filter(func(node: Node) -> bool: return node.scene_file_path == RUBBLE)
	var clouds := _live(dust)
	expect_eq(piles.size(), 2, "Rubble piles in %Ruins in the frame of a strength-3 earthquake on the starting city")
	expect_eq(clouds.size(), 2, "Dust clouds in %Dust in the frame of a strength-3 earthquake on the starting city")
	for cloud in clouds:
		var over := false
		for pile in piles:
			if (cloud as Node3D).global_position.distance_to((pile as Node3D).global_position) <= DISTANCE:
				over = true
		expect(over, "The dust cloud at %s stands on no rubble pile's cell." % _v((cloud as Node3D).global_position))


# --- AC-15: the dust lives about 2 real seconds -----------------------------------------------------

func AC15_at_1x_the_dust_is_there_1_9_s_after_it_appeared_and_gone_2_1_s_after_while_the_rubble_stays() -> void:
	_expect_dust_life(0, false, "at 1x")


func AC15_at_4x_the_dust_is_there_1_9_s_after_it_appeared_and_gone_2_1_s_after_while_the_rubble_stays() -> void:
	_expect_dust_life(2, false, "at 4x")


func AC15_with_the_clock_paused_right_after_it_appeared_the_dust_is_there_1_9_s_after_and_gone_2_1_s_after() -> void:
	_expect_dust_life(0, true, "with the clock paused")


# --- AC-16: a new building takes the ruin's cell ----------------------------------------------------

func AC16_after_the_collapse_HousingBuildingCount_1_empties_Ruins_and_shows_a_site_at_0_0_0_within_one_frame() -> void:
	var stage := _collapse_stage()
	if stage == null:
		return
	var city := _unique(stage, "City")
	var ruins := _unique(stage, "Ruins")
	var buildings := _unique(stage, "Buildings")
	var streets := _unique(stage, "Streets")
	if city == null or ruins == null or buildings == null or streets == null:
		return
	city.set("HousingBuildingCount", 1)
	_frame(stage)
	expect_eq(_live(ruins).size(), 0, "Children of %Ruins one frame after HousingBuildingCount = 1 put a house on the rubble's cell")
	var children := _live(buildings)
	expect_eq(children.size(), 1, "Children of %Buildings one frame after HousingBuildingCount = 1")
	if children.size() == 1:
		_expect_model_at(children[0], SITE, ORIGIN, "The child of %Buildings one frame after HousingBuildingCount = 1", look_yaw(Vector2i.ZERO))
	expect_eq(_live(streets).size(), ONE_HOUSE_PIECES, "Pieces in %Streets one frame after HousingBuildingCount = 1")


## R6, R10: "If that new building is removed again while it is still a site, the site goes and the old ruin does not come back."
func AC16_R6_the_new_house_removed_while_still_a_site_leaves_Buildings_and_Ruins_empty() -> void:
	var stage := _collapse_stage()
	if stage == null:
		return
	var city := _unique(stage, "City")
	var ruins := _unique(stage, "Ruins")
	var buildings := _unique(stage, "Buildings")
	if city == null or ruins == null or buildings == null:
		return
	city.set("HousingBuildingCount", 1)
	_frame(stage)
	var site := _node_at(buildings, ORIGIN)
	if site == null or site.scene_file_path != SITE:
		problem("Setup: no site stands at (0, 0, 0) one frame after HousingBuildingCount = 1.")
		return
	city.set("HousingBuildingCount", 0)
	_frame(stage)
	expect_eq(_live(buildings).size(), 0, "Children of %Buildings one frame after the new house was removed while a site")
	expect_eq(_live(ruins).size(), 0, "Children of %Ruins one frame after the new house was removed while a site (the rubble does not come back)")


# --- AC-17: a lowered count leaves no ruin -----------------------------------------------------------

func AC17_from_launch_HousingBuildingCount_19_leaves_Ruins_and_Dust_empty_and_Streets_54_pieces_within_one_frame() -> void:
	var stage := open_city_stage()
	var city := _unique(stage, "City")
	var ruins := _unique(stage, "Ruins")
	var dust := _unique(stage, "Dust")
	var streets := _unique(stage, "Streets")
	if city == null or ruins == null or dust == null or streets == null:
		return
	city.set("HousingBuildingCount", 19)
	_frame(stage)
	expect_eq(_live(ruins).size(), 0, "Children of %Ruins one frame after HousingBuildingCount = 19")
	expect_eq(_live(dust).size(), 0, "Children of %Dust one frame after HousingBuildingCount = 19")
	expect_eq(_live(streets).size(), NINETEEN_HOUSE_PIECES, "Pieces in %Streets one frame after HousingBuildingCount = 19 (40 segments, 14 crossings)")


# --- AC-18: no collision, nothing else -----------------------------------------------------------------

func AC18_while_a_rubble_pile_a_charred_house_and_a_dust_cloud_stand_no_CollisionObject3D_is_under_Ruins_or_Dust() -> void:
	var stage := _all_three_stage()
	if stage == null:
		return
	for node_name in ["Ruins", "Dust"]:
		var holder := _unique(stage, node_name)
		if holder == null:
			continue
		if holder is CollisionObject3D:
			problem("%%%s itself is a %s: ruins and dust have no collision." % [node_name, holder.get_class()])
		for node in holder.find_children("*", "CollisionObject3D", true, false):
			problem("%s inside %%%s is a %s: ruins and dust have no collision." % [holder.get_path_to(node), node_name, node.get_class()])


func AC18_every_child_of_Ruins_is_one_of_the_two_ruin_models_and_every_child_of_Dust_the_dust_model() -> void:
	var stage := _all_three_stage()
	if stage == null:
		return
	var ruins := _unique(stage, "Ruins")
	var dust := _unique(stage, "Dust")
	if ruins == null or dust == null:
		return
	for child in ruins.get_children():
		if child.is_queued_for_deletion():
			continue
		expect(child.scene_file_path == RUBBLE or child.scene_file_path == BURNT,
				"%%Ruins holds %s (%s), which is neither ruin model." % [child.name, child.scene_file_path if child.scene_file_path != "" else child.get_class()])
	for child in dust.get_children():
		if child.is_queued_for_deletion():
			continue
		expect(child.scene_file_path == DUST, "%%Dust holds %s (%s), not the dust model." % [child.name, child.scene_file_path if child.scene_file_path != "" else child.get_class()])


## R10: "Both models fit in 12.8 x 12.8 m, inside the 13 m a building may take (D-104)": every ruin drawn stands on the
## ground inside the 13 x 13 m lot around its cell's centre.
func AC18_R10_every_ruin_drawn_stands_on_the_ground_inside_its_13_m_lot() -> void:
	var stage := _all_three_stage()
	if stage == null:
		return
	var ruins := _unique(stage, "Ruins")
	if ruins == null:
		return
	for child in _live(ruins):
		if not child is Node3D:
			continue
		var centre := (child as Node3D).global_position
		var box := _mesh_box(child)
		if box.size == Vector3.ZERO:
			problem("The ruin %s at %s has no mesh." % [child.scene_file_path.get_file(), _v(centre)])
			continue
		var from := box.position - centre
		var to := box.end - centre
		expect(from.x >= -LOT_HALF and to.x <= LOT_HALF and from.z >= -LOT_HALF and to.z <= LOT_HALF,
				"The ruin %s at %s spans x %.2f to %.2f and z %.2f to %.2f from its centre: it leaves its 13 x 13 m lot (-6.5 to 6.5)." % [child.scene_file_path.get_file(), _v(centre), from.x, to.x, from.z, to.z])
		expect(absf(box.position.y) <= DISTANCE, "The ruin %s at %s has its bottom at y = %.3f, not 0." % [child.scene_file_path.get_file(), _v(centre), box.position.y])


# --- Setups ----------------------------------------------------------------------------------------

## The City stage with %City.HousingBuildingCount set to 1 and one frame: the house on (0, 0) alone, %Streets 12 pieces,
## %Ruins empty. `speed_ups` presses of %SpeedUpButton first. Null, with the problem reported, when that cannot be done.
func _one_house_stage(speed_ups: int = 0) -> Node3D:
	var stage := open_city_stage()
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	var streets := _unique(stage, "Streets")
	var ruins := _unique(stage, "Ruins")
	if city == null or buildings == null or streets == null or ruins == null:
		return null
	for _i in speed_ups:
		if not _press(stage, "SpeedUpButton"):
			return null
	city.set("HousingBuildingCount", 1)
	_frame(stage)
	var children := _live(buildings)
	if children.size() != 1 or _node_at(buildings, ORIGIN) == null:
		problem("Setup: with HousingBuildingCount = 1 and one frame, %%Buildings holds %d nodes, not the house on (0, 0) alone." % children.size())
		return null
	if _live(streets).size() != ONE_HOUSE_PIECES:
		problem("Setup: with the house on (0, 0) alone, %%Streets holds %d pieces, not %d." % [_live(streets).size(), ONE_HOUSE_PIECES])
		return null
	if not _live(ruins).is_empty():
		problem("Setup: %Ruins has children before any fire or earthquake.")
		return null
	return stage


## AC-13: the one-house stage after %City.StartFire(0, 0) at 1x and frames until the house has left %Buildings; the stage
## as it is right after that frame. Null, with the problem reported, when the house does not burn down in time.
func _burnt_house_stage() -> Node3D:
	var stage := _one_house_stage()
	if stage == null:
		return null
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	if not city.has_method("StartFire"):
		problem("%City has no method StartFire(x, z).")
		return null
	var id: Variant = city.call("StartFire", 0, 0)
	if typeof(id) != TYPE_INT or int(id) <= 0:
		problem("Setup: %%City.StartFire(0, 0) returned %s; a fire should have started." % [id])
		return null
	var elapsed := 0.0
	while elapsed < BURN_SECONDS + 2.0:
		_frame(stage)
		elapsed += FRAME
		if _node_at(buildings, ORIGIN) == null:
			return stage
	problem("Setup: the house on (0, 0) still stands in %%Buildings %.2f clock seconds after StartFire(0, 0)." % elapsed)
	return null


## AC-14: the one-house stage (sped up `speed_ups` times) after %City.ScheduleEarthquake(1) and frames up to the frame the
## collapsed house has left %Buildings (the month step's frame, or at most one more). Null, with the problem reported,
## when that cannot be done.
func _collapse_stage(speed_ups: int = 0) -> Node3D:
	var stage := _one_house_stage(speed_ups)
	if stage == null:
		return null
	var city := _unique(stage, "City")
	if not _schedule(city, 1) or not _to_the_month_step(stage):
		return null
	var buildings := _unique(stage, "Buildings")
	if _node_at(buildings, ORIGIN) != null:
		_frame(stage)
	if _node_at(buildings, ORIGIN) != null:
		problem("Setup: the house on (0, 0) still stands in %Buildings a frame after a strength-1 earthquake struck the one-house city.")
		return null
	return stage


## AC-18: the starting city with a charred house, a rubble pile and a dust cloud standing at once: StartFire(0, 0), frames
## until that house burns down, then ScheduleEarthquake(1) and frames to the month step that strikes. Null, with the
## problem reported, when that cannot be done.
func _all_three_stage() -> Node3D:
	var stage := open_city_stage()
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	var ruins := _unique(stage, "Ruins")
	var dust := _unique(stage, "Dust")
	if city == null or buildings == null or ruins == null or dust == null:
		return null
	if not city.has_method("StartFire"):
		problem("%City has no method StartFire(x, z).")
		return null
	city.call("StartFire", 0, 0)
	var elapsed := 0.0
	while _node_at(buildings, ORIGIN) != null and elapsed < BURN_SECONDS + 2.0:
		_frame(stage)
		elapsed += FRAME
	if _node_at(buildings, ORIGIN) != null:
		problem("Setup: the house on (0, 0) still stands %.2f clock seconds after StartFire(0, 0)." % elapsed)
		return null
	if not _schedule(city, 1) or not _to_the_month_step(stage):
		return null
	var kinds := {RUBBLE: 0, BURNT: 0}
	for child in _live(ruins):
		if kinds.has(child.scene_file_path):
			kinds[child.scene_file_path] += 1
	if kinds[RUBBLE] < 1 or kinds[BURNT] < 1 or _live(dust).is_empty():
		problem("Setup: in the frame of the earthquake %%Ruins holds %d rubble piles and %d charred houses and %%Dust %d nodes; at least one of each was expected." % [kinds[RUBBLE], kinds[BURNT], _live(dust).size()])
		return null
	return stage


## AC-15: the dust cloud of the one-house collapse (sped up `speed_ups` times, the clock paused right after the dust
## appeared when `paused`) is still in %Dust DUST_STILL real seconds after it appeared and gone DUST_GONE after, while the
## rubble pile stays with its node; Godot's time scale stays 1.
func _expect_dust_life(speed_ups: int, paused: bool, how: String) -> void:
	var stage := _collapse_stage(speed_ups)
	if stage == null:
		return
	var dust := _unique(stage, "Dust")
	var ruins := _unique(stage, "Ruins")
	if dust == null or ruins == null:
		return
	if _live(dust).size() != 1 or _live(ruins).size() != 1:
		problem("Setup (%s): in the frame of the collapse %%Dust holds %d nodes and %%Ruins %d; one each was expected." % [how, _live(dust).size(), _live(ruins).size()])
		return
	var cloud := _live(dust)[0]
	var pile_id := _live(ruins)[0].get_instance_id()
	if paused and not _press(stage, "PauseButton"):
		return
	var frames_still := roundi(DUST_STILL / DUST_FRAME)
	var frames_gone := roundi(DUST_GONE / DUST_FRAME)
	for index in frames_gone:
		_frame(stage, DUST_FRAME)
		if index + 1 == frames_still:
			expect(_is_live(cloud) and _live(dust).has(cloud),
					"%s: the dust cloud is no longer in %%Dust %.2f real seconds after it appeared; it lives about 2.04 s." % [how, DUST_STILL])
	expect(not _is_live(cloud) and _live(dust).is_empty(),
			"%s: %%Dust still holds %d nodes %.2f real seconds after the dust appeared; it is freed when its 2.04 s animation ends." % [how, _live(dust).size(), DUST_GONE])
	var piles := _live(ruins)
	expect(piles.size() == 1 and piles[0].get_instance_id() == pile_id,
			"%s: %%Ruins does not hold the same rubble pile node %.2f real seconds after the collapse." % [how, DUST_GONE])
	expect(is_equal_approx(Engine.time_scale, 1.0), "%s: Engine.time_scale is %.3f after the dust; Godot's time scale stays 1." % [how, Engine.time_scale])


# --- Helpers ---------------------------------------------------------------------------------------

func _unique(stage: Node, node_name: String) -> Node:
	if stage == null:
		return null
	var node := stage.get_node_or_null("%" + node_name)
	if node == null:
		problem("The City stage has no node with the scene-unique name %s." % node_name)
	return node


## One frame of `seconds`: the stage root's _process, %ClockBar.Advance, then the dust's animation players (see the header).
func _frame(stage: Node, seconds: float = FRAME) -> void:
	if stage == null:
		return
	if not stage.has_method("_process"):
		problem("The City stage's root has no _process: it does no per-frame work.")
		return
	# The players that stand when the frame begins; a cloud added during this frame starts playing at the next.
	var players: Array[Node] = []
	var dust := stage.get_node_or_null("%Dust")
	if dust != null:
		players = dust.find_children("*", "AnimationPlayer", true, false)
	stage.call("_process", seconds)
	advance_clock(stage, seconds)
	for player in players:
		if is_instance_valid(player) and not player.is_queued_for_deletion() and player.is_inside_tree() \
				and (player as AnimationPlayer).callback_mode_process != AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL:
			(player as AnimationPlayer).advance(seconds)


## Frames of FRAME seconds until `seconds` have passed.
func _pass(stage: Node, seconds: float) -> void:
	for _i in roundi(seconds / FRAME):
		_frame(stage)


func _press(stage: Node, button_name: String) -> bool:
	var bar := _unique(stage, "ClockBar")
	if bar == null:
		return false
	var button := bar.get_node_or_null("%" + button_name) as Button
	if button == null:
		problem("%%ClockBar has no Button with the scene-unique name %s." % button_name)
		return false
	button.pressed.emit()
	return true


## %City.ScheduleEarthquake(strength). False, with the problem reported, when the node has no such method.
func _schedule(city: Node, strength: int) -> bool:
	if city == null:
		return false
	if not city.has_method("ScheduleEarthquake"):
		problem("%City has no method ScheduleEarthquake(strength).")
		return false
	city.call("ScheduleEarthquake", strength)
	return true


## Frames of FRAME s until %ClockBar raises MonthBegan (the month step has just run in that frame). False, with the
## problem reported, when no month begins within a month and two frames of clock time.
func _to_the_month_step(stage: Node) -> bool:
	var bar := _unique(stage, "ClockBar")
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


## The one AnimationPlayer of the one dust cloud in %Dust. Null, with the problem reported, when there is not exactly one.
func _dust_player(stage: Node) -> AnimationPlayer:
	var dust := _unique(stage, "Dust")
	if dust == null:
		return null
	var clouds := _live(dust)
	if clouds.size() != 1:
		problem("%%Dust holds %d nodes in the frame of the collapse; one was expected." % clouds.size())
		return null
	var players := clouds[0].find_children("*", "AnimationPlayer", true, false)
	if players.size() != 1:
		problem("The dust cloud holds %d AnimationPlayers, expected 1." % players.size())
		return null
	return players[0] as AnimationPlayer


## The node is an instance of `model` at `at` (within DISTANCE), turned `yaw` degrees about the vertical axis only (within
## 1 degree) and at scale 1. Spec 066 F3 restates this script's "not turned": ruins and sites turn to their cell's facing
## (yaw look_yaw(cell)); dust clouds still do not turn (yaw 0).
func _expect_model_at(node: Node, model: String, at: Vector3, what: String, yaw: float = 0.0) -> void:
	expect(node.scene_file_path == model, "%s is %s, not an instance of %s." % [what, node.scene_file_path if node.scene_file_path != "" else node.get_class(), model])
	if not node is Node3D:
		problem("%s is a %s, not a Node3D." % [what, node.get_class()])
		return
	var placed := node as Node3D
	expect(placed.global_position.distance_to(at) <= DISTANCE, "%s stands at %s, not at %s." % [what, _v(placed.global_position), _v(at)])
	expect_turned(placed, yaw, what)


func _is_live(node: Variant) -> bool:
	return node != null and is_instance_valid(node) and not (node as Node).is_queued_for_deletion() and (node as Node).is_inside_tree()


## The children of a node that are not freed or queued to be freed.
func _live(parent: Node) -> Array[Node]:
	var children: Array[Node] = []
	if parent == null:
		return children
	for child in parent.get_children():
		if not child.is_queued_for_deletion():
			children.append(child)
	return children


## The live child of `parent` standing at `at` (within DISTANCE), or null.
func _node_at(parent: Node, at: Vector3) -> Node3D:
	for child in _live(parent):
		if child is Node3D and (child as Node3D).global_position.distance_to(at) <= DISTANCE:
			return child
	return null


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
