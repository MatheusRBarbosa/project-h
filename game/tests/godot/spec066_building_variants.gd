extends "res://tests/godot/checks.gd"
## Spec 066 - Building variants facing their street: houses, shops, workshops and offices in three looks picked by their
## cell, and buildings turned to face a street of their block. The City-stage criteria AC-9 to AC-15 and AC-17, and the
## twelve variant models of "Assets needed". The Scripting criteria AC-1 to AC-8 are in
## game/tests/ProjectH.Scripting.Tests/World/BuildingLookTests.cs; AC-16 is a review (see Game/BuildingVariantsGameTests.cs).
##
## As the spec says:
## - every check builds its own copy of CityStage.tscn (open_city_stage): "the starting city", 20 houses on the first 20
##   cells of the fill order and a budget of 10000; chance events are off (checks.gd, D-171), so the only fire is the one
##   started and the only earthquake the one scheduled;
## - the centre of cell (x, z) is (20x, 0, 20z); the 21st cell of the fill order, the first free one, is (1, 2) at
##   (20, 0, 40);
## - which model a cell shows and which way it faces are the spec's V1, V2, F2 and F4, written out in checks.gd
##   (look_model, look_yaw): n = (x + 2z) mod 3 picks a, b or c; x even z even faces -Z (yaw 180), x odd z even +X (90),
##   both odd +Z (0), x even z odd -X (270). A node's yaw is the direction of its front (+Z), (sin yaw, 0, cos yaw),
##   within 1 degree; "no tilt" is its up within 1 degree of +Y; scale 1 within 0.001;
## - "after its 4 seconds" (spec 064) is 4.25 s of frames after the Run; one frame of s seconds is the stage root's
##   _process(s), then %ClockBar.Advance(s), then every AnimationPlayer under %Dust advanced by s (spec 065's checks);
## - "Run of a main.ai" is run_once (checks.gd); a Run that succeeds prints nothing;
## - a flame marker is a live node made from effect_fire.glb (spec 041); its base is its global position; "the roof height"
##   of a model is spec 041 G2's rule (roof_height_of in checks.gd), within the 0.3 m of the spec 041 and 042 checks.
##
## Earlier checks restated by this spec (they named the variant-a model on every cell, or expected no rotation): the
## shared helpers in checks.gd (look_model, is_look, look_yaw, expect_turned), used by spec027_city_stage_and_camera.gd,
## spec033_administration.gd (and every stage script extending it, through _expect_kind_at, _houses and _count_of),
## spec049_natural_events.gd, spec053_streets.gd, spec063_midday_light_and_terrain.gd, spec064_construction_site.gd and
## spec065_ruins_and_dust.gd. Their headers say what changed.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec066_building_variants.gd

const HOUSE := "res://assets/models/buildings/building_house_small.glb"
const SHOP := "res://assets/models/buildings/building_shop_small.glb"
const WORKSHOP := "res://assets/models/buildings/building_workshop_small.glb"
const PROCESSING := "res://assets/models/buildings/building_workshop_processing.glb"
const HIGH_TECH := "res://assets/models/buildings/building_workshop_hightech.glb"
const OFFICE := "res://assets/models/buildings/building_office.glb"
const TOWER := "res://assets/models/buildings/building_telecom_tower.glb"
const PARK := "res://assets/models/buildings/leisure_park.glb"
const SITE := "res://assets/models/effects/site_construction.glb"
const BURNT := "res://assets/models/effects/ruin_burnt_house.glb"
const RUBBLE := "res://assets/models/effects/ruin_rubble.glb"
const DUST := "res://assets/models/effects/effect_dust.glb"
const FLAME := "res://assets/models/effects/effect_fire.glb"

## "Assets needed": the twelve variant models, b and c of each of the six types.
const VARIANT_FILES: Array[String] = [
	"res://assets/models/buildings/building_house_small_b.glb",
	"res://assets/models/buildings/building_house_small_c.glb",
	"res://assets/models/buildings/building_shop_small_b.glb",
	"res://assets/models/buildings/building_shop_small_c.glb",
	"res://assets/models/buildings/building_workshop_small_b.glb",
	"res://assets/models/buildings/building_workshop_small_c.glb",
	"res://assets/models/buildings/building_workshop_processing_b.glb",
	"res://assets/models/buildings/building_workshop_processing_c.glb",
	"res://assets/models/buildings/building_workshop_hightech_b.glb",
	"res://assets/models/buildings/building_workshop_hightech_c.glb",
	"res://assets/models/buildings/building_office_b.glb",
	"res://assets/models/buildings/building_office_c.glb",
]

## F6: the roof heights of the three house variants, "about 5.84 m for a, 6.26 m for b and 7.11 m for c".
const ROOF_A := 5.84
const ROOF_B := 6.26
const ROOF_C := 7.11
## How close G2's roof height of a model must be to the spec's "about" figure (the models give 5.84, 6.260 and 7.110).
const ROOF_FIGURE_TOLERANCE := 0.05
## AC-17: "within the 0.3 m tolerance of the spec 041 and 042 checks".
const MARKER_HEIGHT_TOLERANCE := 0.3
const MARKER_ACROSS_TOLERANCE := 0.5

## F4, D-104: a building may take 13 x 13 m of its cell; every model is about 12.8 x 12.8 m centred on its origin.
const LOT := 13.0
const CENTRE_TOLERANCE := 0.5

const FRAME := 0.25
const DISTANCE := 0.05
const MONTH_SECONDS := 10.0
## Spec 064: a site stands 4 s; checked at 4.25 s.
const SITE_SECONDS := 4.25
## Spec 042: a fire nobody fights burns its house down 12 clock seconds after it starts.
const BURN_SECONDS := 12.0

const NEW_CELL := Vector2i(1, 2)


# --- AC-9: the starting city ---------------------------------------------------------------------------

func AC9_at_launch_the_house_on_0_0_is_building_house_small_with_a_yaw_of_180() -> void:
	_expect_launch_house(Vector2i(0, 0), "res://assets/models/buildings/building_house_small.glb", 180.0)


func AC9_at_launch_the_house_on_1_0_is_building_house_small_b_with_a_yaw_of_90() -> void:
	_expect_launch_house(Vector2i(1, 0), "res://assets/models/buildings/building_house_small_b.glb", 90.0)


func AC9_at_launch_the_house_on_0_1_is_building_house_small_c_with_a_yaw_of_270() -> void:
	_expect_launch_house(Vector2i(0, 1), "res://assets/models/buildings/building_house_small_c.glb", 270.0)


func AC9_at_launch_the_house_on_minus1_2_at_minus20_0_40_is_building_house_small_with_a_yaw_of_90() -> void:
	_expect_launch_house(Vector2i(-1, 2), "res://assets/models/buildings/building_house_small.glb", 90.0)


func _expect_launch_house(cell: Vector2i, model: String, yaw: float) -> void:
	var buildings := _unique(open_city_stage(), "Buildings")
	if buildings == null:
		return
	_expect_node(buildings, cell, model, yaw, "Right after _Ready, the house on (%d, %d)" % [cell.x, cell.y])


# --- AC-10: every node ---------------------------------------------------------------------------------

func AC10_at_launch_every_node_under_Buildings_faces_its_street_and_is_its_cells_house_variant() -> void:
	var buildings := _unique(open_city_stage(), "Buildings")
	if buildings == null:
		return
	var children := _live(buildings)
	expect_eq(children.size(), 20, "Children of %Buildings right after _Ready")
	var variants := {}
	for child in children:
		if not child is Node3D:
			problem("%s, a child of %%Buildings, is a %s, not a Node3D." % [child.name, child.get_class()])
			continue
		var node := child as Node3D
		var cell := look_cell(node.global_position)
		expect_eq(node.scene_file_path, look_model(HOUSE, cell), "The model of the house on (%d, %d)" % [cell.x, cell.y])
		expect_facing_its_street(node, "The house on (%d, %d)" % [cell.x, cell.y])
		variants[node.scene_file_path] = true
	expect_eq(variants.size(), 3, "Different house models among the 20 starting houses (a, b and c)")


## AC-10 with every type that has variants, and others: a copy whose %City has, before it enters the tree, 20 houses and 3
## of each other variant type, a hospital, a utility plant and a fire station. Each node is the model of its type's variant
## for its cell (a variant file belongs to its type) and faces its street.
func AC10_with_every_variant_type_at_launch_every_node_is_its_cells_variant_and_faces_its_street() -> void:
	var stage := open_city_stage(_every_type)
	var buildings := _unique(stage, "Buildings")
	if buildings == null:
		return
	var per_type := {}
	var others := 0
	for child in _live(buildings):
		if not child is Node3D:
			problem("%s, a child of %%Buildings, is a %s, not a Node3D." % [child.name, child.get_class()])
			continue
		var node := child as Node3D
		var cell := look_cell(node.global_position)
		var what := "%s on (%d, %d)" % [node.scene_file_path.get_file(), cell.x, cell.y]
		expect_facing_its_street(node, what)
		var base := _variant_a_of(node.scene_file_path)
		if LOOK_VARIANT_MODELS.has(base):
			per_type[base] = int(per_type.get(base, 0)) + 1
			expect(node.scene_file_path == look_model(base, cell),
					"%s: the cell (%d, %d) shows variant %s of its type, %s." % [what, cell.x, cell.y, "abc"[look_variant(base, cell)], look_model(base, cell).get_file()])
		else:
			others += 1
	expect_eq(int(per_type.get(HOUSE, 0)), 20, "Houses (any variant) in %Buildings")
	for model in [SHOP, WORKSHOP, PROCESSING, HIGH_TECH, OFFICE]:
		expect_eq(int(per_type.get(model, 0)), 3, "%s models (any variant) in %%Buildings" % model.get_file().get_basename())
	expect_eq(others, 3, "Buildings without variants in %Buildings (hospital, utility plant, fire station)")


func _every_type(copy: Node) -> void:
	var city := copy.get_node_or_null("%City")
	if city == null:
		problem("The City stage has no node with the scene-unique name City.")
		return
	for property in ["CommercialBuildingCount", "IndustryBuildingCount", "IndustryIntermediateCount", "IndustryHighTechCount", "OfficesBuildingCount"]:
		city.set(property, 3)
	city.set("HealthBuildingCount", 1)
	city.set("UtilitiesPlantCount", 1)
	city.set("EmergencyBuildingCount", 1)


## The variant-a model of a variant file (its name without _b or _c); the path itself for any other model.
func _variant_a_of(path: String) -> String:
	for suffix in ["_b.glb", "_c.glb"]:
		if path.ends_with(suffix):
			var base := path.trim_suffix(suffix) + ".glb"
			if LOOK_VARIANT_MODELS.has(base):
				return base
	return path


# --- AC-11: an office through the program ---------------------------------------------------------------

func AC11_right_after_Offices_expand_a_site_stands_on_1_2_with_a_yaw_of_90() -> void:
	var stage := open_city_stage()
	if not _run(stage, "import Offices\nOffices.expand()"):
		return
	_expect_node(_unique(stage, "Buildings"), NEW_CELL, SITE, 90.0, "Right after the Run of Offices.expand(), the site on (1, 2)")


func AC11_after_its_4_seconds_the_office_on_1_2_is_building_office_c_with_a_yaw_of_90() -> void:
	_expect_built("import Offices\nOffices.expand()", "res://assets/models/buildings/building_office_c.glb")


# --- AC-12: each workshop tier and the shop -------------------------------------------------------------

func AC12_Industry_expand_HIGH_TECH_ends_as_building_workshop_hightech_c_on_1_2_with_a_yaw_of_90() -> void:
	_expect_built("import Industry\nIndustry.expand(IndustryTier.HIGH_TECH)", "res://assets/models/buildings/building_workshop_hightech_c.glb")


func AC12_Industry_expand_INTERMEDIATE_ends_as_building_workshop_processing_c_on_1_2_with_a_yaw_of_90() -> void:
	_expect_built("import Industry\nIndustry.expand(IndustryTier.INTERMEDIATE)", "res://assets/models/buildings/building_workshop_processing_c.glb")


func AC12_Industry_expand_ends_as_building_workshop_small_c_on_1_2_with_a_yaw_of_90() -> void:
	_expect_built("import Industry\nIndustry.expand()", "res://assets/models/buildings/building_workshop_small_c.glb")


func AC12_Commercial_expand_ends_as_building_shop_small_c_on_1_2_with_a_yaw_of_90() -> void:
	_expect_built("import Commercial\nCommercial.expand()", "res://assets/models/buildings/building_shop_small_c.glb")


## F5: a Run of `program` on the starting city shows a site on (1, 2) with a yaw of 90, and after its 4 seconds `model` there
## with the same yaw.
func _expect_built(program: String, model: String) -> void:
	var stage := open_city_stage()
	var buildings := _unique(stage, "Buildings")
	if buildings == null or not _run(stage, program):
		return
	if _expect_node(buildings, NEW_CELL, SITE, 90.0, "Setup: right after the Run, the site on (1, 2)") == null:
		return
	_pass(stage, SITE_SECONDS)
	_expect_node(buildings, NEW_CELL, model, 90.0, "4.25 s after the Run of %s, the building on (1, 2)" % program.get_slice("\n", 1))


# --- AC-13: removed and placed back ---------------------------------------------------------------------

## A copy with 21 houses at launch: the 21st, on (1, 2), shows variant c with a yaw of 90. Housing.contract() removes it
## (the house placed last) and Housing.expand() places it back on (1, 2): after its site, the same model and yaw.
func AC13_a_house_removed_by_Housing_contract_and_placed_back_by_Housing_expand_shows_the_same_variant_and_yaw() -> void:
	var stage := open_city_stage(func(copy: Node) -> void:
		var city := copy.get_node_or_null("%City")
		if city != null:
			city.set("HousingBuildingCount", 21))
	var buildings := _unique(stage, "Buildings")
	if buildings == null:
		return
	var before := _expect_node(buildings, NEW_CELL, look_model(HOUSE, NEW_CELL), look_yaw(NEW_CELL), "Right after _Ready with 21 houses, the house on (1, 2)")
	if before == null:
		return
	var model := before.scene_file_path
	var yaw := yaw_of(before)
	if not _run(stage, "import Housing\nHousing.contract()"):
		return
	_frame(stage)
	if _node_at(buildings, _centre(NEW_CELL)) != null:
		problem("Setup: one frame after the Run of Housing.contract(), something still stands on (1, 2).")
		return
	if not _run(stage, "import Housing\nHousing.expand()"):
		return
	_frame(stage)
	_expect_node(buildings, NEW_CELL, SITE, yaw, "Right after the Run of Housing.expand(), the site on (1, 2)")
	_pass(stage, SITE_SECONDS)
	_expect_node(buildings, NEW_CELL, model, yaw, "4.25 s after the Run of Housing.expand(), the house placed back on (1, 2)")


# --- AC-14: ruins ---------------------------------------------------------------------------------------

func AC14_when_the_house_on_2_minus1_burns_down_its_charred_house_stands_on_40_0_minus20_with_a_yaw_of_270() -> void:
	var stage := open_city_stage()
	var city := _unique(stage, "City")
	var buildings := _unique(stage, "Buildings")
	var ruins := _unique(stage, "Ruins")
	if city == null or buildings == null or ruins == null:
		return
	if not city.has_method("StartFire"):
		problem("%City has no method StartFire(x, z).")
		return
	var id: Variant = city.call("StartFire", 2, -1)
	if typeof(id) != TYPE_INT or int(id) <= 0:
		problem("Setup: %%City.StartFire(2, -1) returned %s; a fire should have started." % [id])
		return
	var at := _centre(Vector2i(2, -1))
	var elapsed := 0.0
	while elapsed < BURN_SECONDS + 2.0 and _node_at(buildings, at) != null:
		_frame(stage)
		elapsed += FRAME
	if _node_at(buildings, at) != null:
		problem("Setup: the house on (2, -1) still stands %.2f clock seconds after StartFire(2, -1)." % elapsed)
		return
	_expect_node(ruins, Vector2i(2, -1), BURNT, 270.0, "In the frame the house on (2, -1) burnt down, the ruin on (2, -1)")


## The house on (0, 0) alone, a strength-1 earthquake: its rubble pile on (0, 0) faces -Z (a yaw of 180).
func AC14_the_rubble_pile_of_the_collapsed_house_on_0_0_has_a_yaw_of_180() -> void:
	var stage := _collapse_stage(1, 1)
	if stage == null:
		return
	_expect_node(_unique(stage, "Ruins"), Vector2i(0, 0), RUBBLE, 180.0, "In the frame of the collapse, the rubble pile on (0, 0)")


## The starting city, a strength-3 earthquake (two collapses): every rubble pile under %Ruins faces its cell's street.
func AC14_after_an_earthquake_on_the_starting_city_every_rubble_pile_under_Ruins_faces_its_street() -> void:
	var stage := _collapse_stage(20, 3)
	if stage == null:
		return
	var piles := _live(_unique(stage, "Ruins")).filter(func(node: Node) -> bool: return node.scene_file_path == RUBBLE)
	expect(not piles.is_empty(), "No rubble pile under %Ruins in the frame of a strength-3 earthquake on the starting city.")
	for pile in piles:
		var cell := look_cell((pile as Node3D).global_position)
		expect_facing_its_street(pile as Node3D, "The rubble pile on (%d, %d)" % [cell.x, cell.y])


# --- AC-15: leisure places and towers -------------------------------------------------------------------

func AC15_the_park_of_Leisure_build_PARK_6_0_stands_on_120_0_0_with_a_yaw_of_180_as_a_site_and_as_a_park() -> void:
	var stage := open_city_stage()
	var buildings := _unique(stage, "Buildings")
	if buildings == null or not _run(stage, "import Leisure\nLeisure.build(LeisureType.PARK, 6, 0)"):
		return
	_expect_node(buildings, Vector2i(6, 0), SITE, 180.0, "Right after the Run of Leisure.build(LeisureType.PARK, 6, 0), the site on (6, 0)")
	_pass(stage, SITE_SECONDS)
	_expect_node(buildings, Vector2i(6, 0), PARK, 180.0, "4.25 s after the Run, the park on (6, 0)")


func AC15_the_tower_of_a_first_Telecom_expand_stands_on_1_2_with_a_yaw_of_90_as_a_site_and_as_a_tower() -> void:
	var stage := open_city_stage()
	var buildings := _unique(stage, "Buildings")
	if buildings == null or not _run(stage, "import Telecom\nTelecom.expand()"):
		return
	_expect_node(buildings, NEW_CELL, SITE, 90.0, "Right after the Run of Telecom.expand(), the site on (1, 2)")
	_pass(stage, SITE_SECONDS)
	_expect_node(buildings, NEW_CELL, TOWER, 90.0, "4.25 s after the Run of Telecom.expand(), the tower on (1, 2)")


# --- AC-17: what does not turn, and flame heights -------------------------------------------------------

## The dust cloud of the collapse on (0, 0), whose cell faces -Z, keeps a yaw of 0.
func AC17_the_dust_cloud_over_the_collapse_on_0_0_keeps_a_yaw_of_0() -> void:
	var stage := _collapse_stage(1, 1)
	if stage == null:
		return
	var clouds := _live(_unique(stage, "Dust"))
	expect_eq(clouds.size(), 1, "Dust clouds under %Dust in the frame of the collapse")
	for cloud in clouds:
		if cloud is Node3D:
			expect_eq(cloud.scene_file_path, DUST, "The scene of the child of %Dust")
			expect_turned(cloud as Node3D, 0.0, "The dust cloud at %s" % _v((cloud as Node3D).global_position))


## Flame markers on (0, 0) (faces -Z), (1, 0) (+X) and (0, 1) (-X) all keep a yaw of 0.
func AC17_flame_markers_keep_a_yaw_of_0_whatever_their_cells_facing() -> void:
	var stage := _three_fires_stage()
	if stage == null:
		return
	for cell in [Vector2i(0, 0), Vector2i(1, 0), Vector2i(0, 1)]:
		var marker := _marker_over(stage, cell)
		if marker == null:
			problem("No flame marker over (%d, %d) at the next refresh after StartFire there." % [cell.x, cell.y])
			continue
		var yaw := yaw_of(marker)
		expect(angle_off(yaw, 0.0) <= LOOK_DEGREES, "The flame marker over (%d, %d) has a yaw of %.2f degrees; markers do not turn (0)." % [cell.x, cell.y, yaw])
		var tilt := rad_to_deg(marker.global_transform.basis.y.normalized().angle_to(Vector3.UP))
		expect(tilt <= LOOK_DEGREES, "The flame marker over (%d, %d) is tilted %.2f degrees." % [cell.x, cell.y, tilt])


func AC17_F6_the_flame_marker_on_1_0_variant_b_has_its_base_at_about_6_26_m() -> void:
	_expect_marker_height(Vector2i(1, 0), "res://assets/models/buildings/building_house_small_b.glb", ROOF_B)


func AC17_F6_the_flame_marker_on_0_1_variant_c_has_its_base_at_about_7_11_m() -> void:
	_expect_marker_height(Vector2i(0, 1), "res://assets/models/buildings/building_house_small_c.glb", ROOF_C)


func AC17_F6_the_flame_marker_on_0_0_variant_a_has_its_base_at_about_5_84_m() -> void:
	_expect_marker_height(Vector2i(0, 0), HOUSE, ROOF_A)


## F6: the marker over `cell` has its base at G2's roof height of `model` (the variant the cell shows), which is about
## `figure`, within 0.3 m.
func _expect_marker_height(cell: Vector2i, model: String, figure: float) -> void:
	var roof := roof_height_of(model)
	if roof < 0.0:
		return
	var stage := _three_fires_stage()
	if stage == null:
		return
	var marker := _marker_over(stage, cell)
	if marker == null:
		problem("No flame marker over (%d, %d) at the next refresh after StartFire there." % [cell.x, cell.y])
		return
	expect(absf(marker.global_position.y - roof) <= MARKER_HEIGHT_TOLERANCE,
			"The flame marker over (%d, %d), which shows %s, has its base at y = %.2f; that model's roof height is %.2f (about %.2f), within %.1f." % [cell.x, cell.y, model.get_file(), marker.global_position.y, roof, figure, MARKER_HEIGHT_TOLERANCE])


# --- Assets needed: the twelve variant models -----------------------------------------------------------

func AC10_Assets_the_twelve_variant_models_exist_and_are_scenes() -> void:
	for path in VARIANT_FILES:
		if not ResourceLoader.exists(path):
			problem("%s does not exist." % path)
		elif not load(path) is PackedScene:
			problem("%s is not a scene." % path)


## F4: about 12.8 x 12.8 m centred on the origin, so turned by any multiple of 90 degrees it fits within 13 x 13 m, and its
## bottom on y = 0 like variant a.
func AC10_Assets_every_variant_model_fits_13_x_13_m_centred_on_its_origin_with_its_bottom_on_y_0() -> void:
	for path in VARIANT_FILES:
		if not ResourceLoader.exists(path):
			problem("%s does not exist." % path)
			continue
		var bounds := _scene_bounds(load(path) as PackedScene)
		if bounds.size == Vector3.ZERO:
			problem("%s has no mesh." % path)
			continue
		var reach := maxf(maxf(-bounds.position.x, bounds.end.x), maxf(-bounds.position.z, bounds.end.z))
		expect(reach <= LOT / 2.0, "%s reaches %.2f m from its origin on X or Z; turned, it must stay within 13 x 13 m (6.5 m)." % [path.get_file(), reach])
		var centre := bounds.get_center()
		expect(absf(centre.x) <= CENTRE_TOLERANCE and absf(centre.z) <= CENTRE_TOLERANCE,
				"%s is centred on (%.2f, %.2f) in X and Z; its origin is the lot centre, within 0.5 m." % [path.get_file(), centre.x, centre.z])
		expect(absf(bounds.position.y) <= DISTANCE, "%s has its bottom at y = %.3f; expected 0 within 0.05." % [path.get_file(), bounds.position.y])


func AC17_Assets_F6_the_roof_heights_of_the_house_variants_are_about_5_84_6_26_and_7_11_m() -> void:
	var rows := [[HOUSE, ROOF_A], ["res://assets/models/buildings/building_house_small_b.glb", ROOF_B],
			["res://assets/models/buildings/building_house_small_c.glb", ROOF_C]]
	for row in rows:
		var roof := roof_height_of(row[0])
		if roof < 0.0:
			continue
		expect(absf(roof - float(row[1])) <= ROOF_FIGURE_TOLERANCE,
				"G2's roof height of %s is %.3f m; the spec gives about %.2f m." % [String(row[0]).get_file(), roof, row[1]])


# --- Setups ---------------------------------------------------------------------------------------------

## The City stage with `houses` houses (one frame after %City.HousingBuildingCount is set, when fewer than 20) after
## %City.ScheduleEarthquake(strength) and frames up to the frame after the month step that strikes. Null, with the problem
## reported, when that cannot be done.
func _collapse_stage(houses: int, strength: int) -> Node3D:
	var stage := open_city_stage()
	var city := _unique(stage, "City")
	var bar := _unique(stage, "ClockBar")
	if city == null or bar == null:
		return null
	if houses != 20:
		city.set("HousingBuildingCount", houses)
		_frame(stage)
	if not city.has_method("ScheduleEarthquake"):
		problem("%City has no method ScheduleEarthquake(strength).")
		return null
	city.call("ScheduleEarthquake", strength)
	var began := [false]
	bar.connect("MonthBegan", func(_date: String) -> void: began[0] = true)
	for _i in roundi(MONTH_SECONDS / FRAME) + 2:
		_frame(stage)
		if began[0]:
			break
	if not began[0]:
		problem("Setup: no month began within a month of clock time.")
		return null
	# The stage may refresh %Buildings and %Ruins one frame after the month step (spec 065's checks allow it).
	if _live(_unique(stage, "Ruins")).is_empty():
		_frame(stage)
	if _live(_unique(stage, "Ruins")).is_empty():
		problem("Setup: no ruin under %%Ruins after a strength-%d earthquake struck." % strength)
		return null
	return stage


## The starting city after %City.StartFire on (0, 0), (1, 0) and (0, 1) and one frame (the next refresh).
func _three_fires_stage() -> Node3D:
	var stage := open_city_stage()
	var city := _unique(stage, "City")
	if city == null:
		return null
	if not city.has_method("StartFire"):
		problem("%City has no method StartFire(x, z).")
		return null
	for cell in [Vector2i(0, 0), Vector2i(1, 0), Vector2i(0, 1)]:
		var id: Variant = city.call("StartFire", cell.x, cell.y)
		if typeof(id) != TYPE_INT or int(id) <= 0:
			problem("Setup: %%City.StartFire(%d, %d) returned %s; a fire should have started." % [cell.x, cell.y, id])
			return null
	_frame(stage)
	return stage


# --- Helpers --------------------------------------------------------------------------------------------

func _unique(stage: Node, node_name: String) -> Node:
	if stage == null:
		return null
	var node := stage.get_node_or_null("%" + node_name)
	if node == null:
		problem("The City stage has no node with the scene-unique name %s." % node_name)
	return node


## A Run of `program` on the stage's code editor. False, with the problem reported, when it could not run or printed anything.
func _run(stage: Node, program: String) -> bool:
	var window := _unique(stage, "CodeEditorWindow")
	if window == null:
		return false
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
		return false
	var printed := run_once(editor, program)
	if not printed.is_empty():
		problem("Setup: the Run of %s printed %s; it prints nothing when it succeeds." % [program.replace("\n", "; "), printed])
		return false
	return true


## One frame of `seconds`: the stage root's _process, %ClockBar.Advance, then the dust's animation players (spec 065).
func _frame(stage: Node, seconds: float = FRAME) -> void:
	if stage == null:
		return
	if not stage.has_method("_process"):
		problem("The City stage's root has no _process: it does no per-frame work.")
		return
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


func _pass(stage: Node, seconds: float) -> void:
	for _i in roundi(seconds / FRAME):
		_frame(stage)


func _centre(cell: Vector2i) -> Vector3:
	return Vector3(LOOK_CELL_METRES * cell.x, 0.0, LOOK_CELL_METRES * cell.y)


## The one live child of `parent` on `cell` is an instance of `model` at the cell's centre on y = 0, turned `yaw` degrees
## about the vertical axis only, at scale 1. Returns it, or null with the problem reported.
func _expect_node(parent: Node, cell: Vector2i, model: String, yaw: float, what: String) -> Node3D:
	if parent == null:
		return null
	var at := _centre(cell)
	var node := _node_at(parent, at)
	if node == null:
		var where: Array[String] = []
		for child in _live(parent):
			if child is Node3D and look_cell((child as Node3D).global_position) == cell:
				where.append("%s at %s" % [child.scene_file_path.get_file(), _v((child as Node3D).global_position)])
		problem("%s: nothing stands at %s, the centre of (%d, %d)%s." % [what, _v(at), cell.x, cell.y, "" if where.is_empty() else " (on that cell: %s)" % [where]])
		return null
	expect(node.scene_file_path == model, "%s is %s, expected %s." % [what, node.scene_file_path.get_file() if node.scene_file_path != "" else node.get_class(), model.get_file()])
	expect(absf(node.global_position.y) <= DISTANCE, "%s stands at y = %.3f, not 0." % [what, node.global_position.y])
	expect_turned(node, yaw, what)
	return node


## The live child of `parent` standing at `at` (within DISTANCE), or null.
func _node_at(parent: Node, at: Vector3) -> Node3D:
	for child in _live(parent):
		if child is Node3D and (child as Node3D).global_position.distance_to(at) <= DISTANCE:
			return child
	return null


## The children of a node that are not freed or queued to be freed.
func _live(parent: Node) -> Array[Node]:
	var children: Array[Node] = []
	if parent == null:
		return children
	for child in parent.get_children():
		if not child.is_queued_for_deletion():
			children.append(child)
	return children


## The live flame marker of the stage within 0.5 m (across) of `cell`'s centre, or null.
func _marker_over(stage: Node, cell: Vector2i) -> Node3D:
	var centre := _centre(cell)
	for node in stage.find_children("*", "", true, false):
		if node.scene_file_path != FLAME or not node is Node3D or node.is_queued_for_deletion() or not node.is_inside_tree():
			continue
		var at := (node as Node3D).global_position
		if Vector2(at.x - centre.x, at.z - centre.z).length() <= MARKER_ACROSS_TOLERANCE:
			var dying := false
			var current := node.get_parent()
			while current != null and current != stage:
				dying = dying or current.is_queued_for_deletion()
				current = current.get_parent()
			if not dying:
				return node as Node3D
	return null


## The merged bounds of every mesh of a model scene, in the model's own space. Read from the packed scene's state.
func _scene_bounds(scene: PackedScene) -> AABB:
	if scene == null:
		return AABB()
	var state := scene.get_state()
	var placed := {}
	var merged := AABB()
	var first := true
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
		var xform: Transform3D = Transform3D.IDENTITY if i == 0 else (placed.get(parent, Transform3D.IDENTITY) as Transform3D) * local
		placed[path] = xform
		if mesh != null:
			var box := xform * mesh.get_aabb()
			merged = box if first else merged.merge(box)
			first = false
	return merged


func _v(v: Vector3) -> String:
	return "(%.3f, %.3f, %.3f)" % [v.x, v.y, v.z]
