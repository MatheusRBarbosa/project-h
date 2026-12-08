extends "res://tests/godot/checks.gd"
## Spec 027 - The city stage: buildings on the grid and a city-builder camera. The [Scriptable] criteria AC-9, AC-11 to
## AC-14 and AC-16 to AC-27, and the main scene of AC-8. AC-15 is in spec027_overflow.gd and AC-28 in
## spec027_sandbox_alone.gd, runs of their own so that the errors they print can be told apart.
##
## As the spec says:
## - every check builds its own copy of CityStage.tscn (open_city_stage), at the default window size of 1152 x 648;
## - "a frame of s seconds" is calling _process(s) on the stage root; checks never wait for real frames;
## - key presses, clicks, wheel steps and drags are sent the way real ones arrive: through Input.parse_input_event and
##   Input.flush_buffered_events, which update the Input singleton's state and deliver the event to the window (its
##   GUI, _input and _unhandled_input), as the operating system's events do;
## - "a month begins" is %ClockBar.Advance(10) (spec 015's checks), which raises MonthBegan once with a date text;
##   since spec 031, the applied code plays as time passes, so AC-12, AC-13 and S3 advance enough for its lines instead;
## - positions are compared within 0.01 m and angles within 0.01 degrees unless said otherwise.
## - Spec 053 (Streets: 20 m cells) changed the numbers of this spec: cells of 20 m (were 14), the grid's half extent 410
##   (was 287), the ground -430 to 430 (was -301 to 301), the camera's start distance 170 (was 120, so one wheel step in
##   gives 144.5, was 102) and its largest distance 700 (was 500). AC17 and AC23 are renamed for their new numbers; the
##   rules are unchanged. Spec 053's own checks are in spec053_streets.gd.
## - Spec 064 (Construction site) B1, B5: a building placed after launch first shows a construction site (SITE) for 4 s of
##   real time, then its model. AC12 and AC14's two shops now expect sites on the new cells by the time the update
##   returns, and the house, workshop and shops once 4 s of real frames have passed (_real_seconds: _process on the stage,
##   then %ClockBar.Advance, as every frame does). Spec 064's own checks are in spec064_construction_site.gd.
## - Spec 029 ("Changes to earlier specs", spec 027): the copy is still laid out in a 1152 x 648 window, which now holds a
##   screen of 1920 x 1080 game units drawn at 0.6. Points given for mouse events, such as CITY_POINT (40, 324), are window
##   pixels; points read from a control (its centre) are turned into window pixels (_screen_rect) before they are sent,
##   and a window pixel is turned into game units (to_game) before the camera casts a ray through it, since the game
##   reads mouse positions in game units. Drag distances that the spec turns into angles (K6: 0.25 degrees a pixel) are
##   game units (029 R1), sent as their window-pixel length (to_window_motion).
## - Spec 066 (Building variants facing their street) replaces W2's "with no rotation (fronts face +Z)" and "one model per
##   type": a house, shop or workshop shows the variant of its cell (look_model in checks.gd) and every building and site
##   is turned to its cell's facing (look_yaw), still upright, at scale 1 and on y = 0. _expect_buildings and _node_at
##   compare with the variant of each cell; AC11_W2_every_child_of_Buildings_has_no_rotation_scale_1_and_stands_on_y_0 is
##   renamed AC11_W2_every_child_of_Buildings_faces_its_street_at_scale_1_and_stands_on_y_0. Spec 066's own checks are in
##   spec066_building_variants.gd.
##
## The camera's state is read from %Camera alone: it sits at CameraPosition and looks at the focus (C1, C5), so
## Pitch = asin(-forward.y), Yaw = atan2(-forward.x, -forward.z), Distance = y / sin(Pitch) and the focus is
## position + forward x Distance. Expected states come from Rig, a copy of C1 and C4 written here from the spec.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec027_city_stage_and_camera.gd

const CITY_STAGE_SCRIPT := "res://Stages/City/CityStage.cs"
const CITY_NODE_SCRIPT := "res://Entities/City/CityNode.cs"
const CLOCK_BAR_SCENE := "res://UI/ClockBar/ClockBar.tscn"
const EDITOR_WINDOW_SCENE := "res://UI/EditorWindow/EditorWindow.tscn"
const MODULE_BOXES_SCENE := "res://UI/ModuleBoxes/ModuleBoxes.tscn"

## W2: the model of each BuildingType, in module order.
const HOUSE := "res://assets/models/buildings/building_house_small.glb"
const SHOP := "res://assets/models/buildings/building_shop_small.glb"
const WORKSHOP := "res://assets/models/buildings/building_workshop_small.glb"
const HOSPITAL := "res://assets/models/buildings/building_hospital_small.glb"
const MODELS: Array[String] = [HOUSE, SHOP, WORKSHOP, HOSPITAL]
## Spec 064 B1: what stands on a new building's cell for its first 4 s of real time.
const SITE := "res://assets/models/effects/site_construction.glb"
const SITE_SECONDS := 4.0

const CELL := 20.0
const GRID_SIZE := 41
const HALF_EXTENT := 410.0
const METRES := 0.01
const DEGREES := 0.01
const ONE_FRAME := 1.0 / 60.0
const PX := 1.0

## AC-22 to AC-25: a point of the window over the city, left of the editor window.
const CITY_POINT := Vector2(40, 324)

## K1: each camera action and its physical keys.
const CAMERA_ACTIONS := {
	"camera_forward": [KEY_W, KEY_UP],
	"camera_back": [KEY_S, KEY_DOWN],
	"camera_left": [KEY_A, KEY_LEFT],
	"camera_right": [KEY_D, KEY_RIGHT],
	"camera_rotate_left": [KEY_Q],
	"camera_rotate_right": [KEY_E],
}

## Every key a check here presses, released before each copy is opened so no check sees another's held key.
const KEYS_USED: Array[Key] = [KEY_W, KEY_A, KEY_S, KEY_D, KEY_Q, KEY_E, KEY_UP, KEY_DOWN, KEY_LEFT, KEY_RIGHT, KEY_TAB]
const BUTTONS_USED: Array[MouseButton] = [MOUSE_BUTTON_LEFT, MOUSE_BUTTON_RIGHT, MOUSE_BUTTON_MIDDLE]


## C1 and C4, written from the spec: what CameraRig must give, to compare %Camera with.
class Rig:
	var x := 0.0
	var z := 0.0
	var yaw := 45.0
	var pitch := 50.0
	var distance := 170.0
	var half := 410.0

	func position() -> Vector3:
		var y := deg_to_rad(yaw)
		var p := deg_to_rad(pitch)
		return Vector3(x + distance * cos(p) * sin(y), distance * sin(p), z + distance * cos(p) * cos(y))

	func move_by_keys(right: float, forward: float, seconds: float) -> void:
		if (right == 0.0 and forward == 0.0) or seconds <= 0.0:
			return
		var y := deg_to_rad(yaw)
		var direction := Vector2(cos(y), -sin(y)) * right + Vector2(-sin(y), -cos(y)) * forward
		var step := direction.normalized() * 0.75 * distance * seconds
		x = clampf(x + step.x, -half, half)
		z = clampf(z + step.y, -half, half)

	func rotate(degrees: float) -> void:
		yaw = fposmod(yaw + degrees, 360.0)

	func tilt(degrees: float) -> void:
		pitch = clampf(pitch + degrees, 20.0, 80.0)


# --- AC-8: the main scene ------------------------------------------------------------------------

func AC8_main_scene_is_the_city_stage() -> void:
	expect_eq(resource_setting("application/run/main_scene"), CITY_STAGE_SCENE, "Project setting application/run/main_scene")


# --- AC-9: the scene (S1, S2) --------------------------------------------------------------------

func AC9_the_stage_loads_with_a_Node3D_root_and_the_CityStage_script() -> void:
	var stage := _open()
	if stage == null:
		return
	var script := stage.get_script() as Script
	expect_eq(script.resource_path if script != null else "(no script)", CITY_STAGE_SCRIPT, "Script of the root of %s" % CITY_STAGE_SCENE)
	expect_eq(String(stage.name), "CityStage", "Name of the root of %s" % CITY_STAGE_SCENE)


func AC9_City_is_a_scene_unique_Node_with_the_CityNode_script() -> void:
	var city := _unique(_open(), "City")
	if city == null:
		return
	expect_eq(city.get_class(), "Node", "Class of %City")
	var script := city.get_script() as Script
	expect_eq(script.resource_path if script != null else "(no script)", CITY_NODE_SCRIPT, "Script of %City")


func AC9_Ground_Buildings_Sun_Environment_and_Camera_are_scene_unique_and_of_their_types() -> void:
	var stage := _open()
	if stage == null:
		return
	var types := {"Ground": "MeshInstance3D", "Buildings": "Node3D", "Sun": "DirectionalLight3D",
			"Environment": "WorldEnvironment", "Camera": "Camera3D"}
	for node_name: String in types:
		var node := _unique(stage, node_name)
		if node != null:
			expect_eq(node.get_class(), types[node_name], "Class of %%%s" % node_name)


func AC9_ClockBar_and_CodeEditorWindow_are_instances_of_their_scenes() -> void:
	var stage := _open()
	if stage == null:
		return
	var bar := _unique(stage, "ClockBar")
	if bar != null:
		expect_eq(bar.scene_file_path, CLOCK_BAR_SCENE, "Scene %ClockBar is an instance of")
	var window := _unique(stage, "CodeEditorWindow")
	if window != null:
		expect_eq(window.scene_file_path, EDITOR_WINDOW_SCENE, "Scene %CodeEditorWindow is an instance of")


func AC9_the_sun_casts_shadows() -> void:
	var sun := _unique(_open(), "Sun") as DirectionalLight3D
	if sun != null:
		expect(sun.shadow_enabled, "%Sun has shadows off (shadow_enabled is false).")


func AC9_there_are_no_module_boxes() -> void:
	var stage := _open()
	if stage == null:
		return
	expect(stage.get_node_or_null("%ModuleBoxes") == null, "The stage has a node with the scene-unique name ModuleBoxes.")
	for node in stage.find_children("*", "", true, false):
		if node.scene_file_path == MODULE_BOXES_SCENE:
			problem("%s is an instance of %s." % [stage.get_path_to(node), MODULE_BOXES_SCENE])
		elif String(node.name) == "ModuleBoxes":
			problem("The stage has a node named ModuleBoxes (%s)." % stage.get_path_to(node))


## S2: "The two UI parts sit on a CanvasLayer drawn over the 3D world, inside a Control that fills the window."
func AC9_S2_the_clock_bar_and_the_editor_window_sit_on_a_CanvasLayer_inside_a_Control_that_fills_the_window() -> void:
	var stage := _open()
	if stage == null:
		return
	for node_name in ["ClockBar", "CodeEditorWindow"]:
		var part := _unique(stage, node_name) as Control
		if part == null:
			continue
		var layer: CanvasLayer = null
		var filler: Control = null
		var at := part.get_parent()
		while at != null and at != stage:
			if at is CanvasLayer and layer == null:
				layer = at
			elif at is Control and layer == null:
				filler = at
			at = at.get_parent()
		if layer == null:
			problem("%%%s is not inside a CanvasLayer of the stage." % node_name)
			continue
		if filler == null:
			problem("%%%s is not inside a Control between it and its CanvasLayer." % node_name)
			continue
		var size := game_rect_of(filler).size
		expect(size.x >= DESIGN_SIZE.x - PX and size.y >= DESIGN_SIZE.y - PX,
				"The Control holding %%%s is %s game units; it does not fill the window's 1920 x 1080 game units (spec 029)." % [node_name, size])


## S2: "placed and sized as on the sandbox (centred, 85 % of the width and height)", and the clock bar "top centre,
## 4 px from the top".
func AC9_S2_the_editor_window_is_85_percent_and_centred_and_the_clock_bar_at_the_top_centre() -> void:
	var stage := _open()
	if stage == null:
		return
	_settle(stage)
	var window := _unique(stage, "CodeEditorWindow") as Control
	if window != null:
		# Spec 029: in game units, on the 1920 x 1080 screen a 1152 x 648 window holds.
		var rect := game_rect_of(window)
		_expect_px(rect.size.x, 1920.0 * 0.85, "%CodeEditorWindow's width in game units (85 % of 1920)")
		_expect_px(rect.size.y, 1080.0 * 0.85, "%CodeEditorWindow's height in game units (85 % of 1080)")
		_expect_px(rect.get_center().x, 960.0, "%CodeEditorWindow's centre, x, in game units")
		_expect_px(rect.get_center().y, 540.0, "%CodeEditorWindow's centre, y, in game units")
	var bar := _unique(stage, "ClockBar") as Control
	if bar != null:
		var rect := game_rect_of(bar)
		_expect_px(rect.position.y, 4.0, "%ClockBar's top in game units")
		_expect_px(rect.get_center().x, 960.0, "%ClockBar's centre, x, in game units")


# --- AC-11: starting buildings (W2, W3) ----------------------------------------------------------

func AC11_right_after_ready_Buildings_holds_the_20_starting_houses_on_fill_order_indexes_0_to_19() -> void:
	var stage := _open()
	if stage == null:
		return
	var city := _unique(stage, "City")
	if city == null:
		return
	expect_eq([city.get("HousingBuildingCount"), city.get("CommercialBuildingCount"), city.get("IndustryBuildingCount"),
			city.get("HealthBuildingCount")], [20, 0, 0, 0], "Setup: the copy's saved building counts (Housing, Commercial, Industry, Health)")
	var expected: Array = []
	for index in 20:
		expected.append([HOUSE, index])
	_expect_buildings(stage, expected, "right after _Ready")


## W2 and W3 with every type: a copy whose %City has counts 2 / 1 / 1 / 1 before it enters the tree.
func AC11_W2_at_launch_each_type_is_its_own_model_in_module_order() -> void:
	var stage := _open(_counts_2_1_1_1)
	if stage == null:
		return
	_expect_buildings(stage, [[HOUSE, 0], [HOUSE, 1], [SHOP, 2], [WORKSHOP, 3], [HOSPITAL, 4]],
			"right after _Ready with counts 2 / 1 / 1 / 1")


## Sets the copy's %City to counts 2 / 1 / 1 / 1 before it enters the tree.
func _counts_2_1_1_1(copy: Node) -> void:
	var city := copy.get_node_or_null("%City")
	if city == null:
		problem("The City stage has no node with the scene-unique name City.")
		return
	city.set("HousingBuildingCount", 2)
	city.set("CommercialBuildingCount", 1)
	city.set("IndustryBuildingCount", 1)
	city.set("HealthBuildingCount", 1)


## Restated by spec 066 F3, F4: every child is turned to its cell's facing (was: no rotation), upright, at scale 1.
func AC11_W2_every_child_of_Buildings_faces_its_street_at_scale_1_and_stands_on_y_0() -> void:
	var stage := _open()
	var buildings := _unique(stage, "Buildings") as Node3D
	if buildings == null:
		return
	var children := _live(buildings)
	expect(not children.is_empty(), "%Buildings has no child right after _Ready.")
	for child in children:
		if not child is Node3D:
			problem("%s, a child of %%Buildings, is a %s, not a Node3D." % [child.name, child.get_class()])
			continue
		var node := child as Node3D
		expect_facing_its_street(node, "%s at %s" % [node.name, _v(node.global_position)])
		expect(absf(node.global_position.y) <= METRES, "%s stands at y = %.3f, not 0." % [node.name, node.global_position.y])


## W2: "Buildings have no collision and react to nothing."
func AC11_W2_buildings_have_no_collision() -> void:
	var stage := _open()
	var buildings := _unique(stage, "Buildings")
	if buildings == null:
		return
	expect(not _live(buildings).is_empty(), "Setup: %Buildings has no child right after _Ready.")
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


# --- AC-12, AC-13: the routine ----------------------------------------------------------------------

const AC12_CODE := "import Housing\nimport Industry\nHousing.expand()\nIndustry.expand()"
const AC13_CODE := "import Housing\nHousing.contract()"


## Spec 031 ("Changes to earlier specs", spec 027 AC-12, AC-13 and W3): "when a month begins" becomes "after Advance
## enough for the lines", and the buildings follow after each Ticked the editor handles: by the time Advance returns,
## with no frame (_process) in between. AC12_CODE takes two slots, AC13_CODE one (spec 030 P4: imports take none).
func AC12_expand_in_the_routine_adds_a_house_on_index_20_and_a_workshop_on_index_21_by_the_time_Advance_returns() -> void:
	var stage := _open_with_budget()
	if stage == null:
		return
	var before := _positions(stage)
	if not _apply_and_run_lines(stage, AC12_CODE, 2):
		return
	var expected: Array = []
	for index in 20:
		expected.append([HOUSE, index])
	# Spec 064: sites first, the buildings' models 4 s later.
	var sites := expected.duplicate()
	sites.append([SITE, 20])
	sites.append([SITE, 21])
	_expect_buildings(stage, sites, "when %ClockBar.Advance(0.4) returned")
	_expect_same_nodes(stage, before, "after the two lines ran")
	if not press_stop(_editor(stage)):
		problem("Setup: no button reads Stop after Apply, so the routine could not be stopped.")
		return
	_real_seconds(stage, SITE_SECONDS)
	expected.append([HOUSE, 20])
	expected.append([WORKSHOP, 21])
	_expect_buildings(stage, expected, "4 s after %ClockBar.Advance(0.4) returned (routine stopped)")
	_expect_same_nodes(stage, before, "4 s after the two lines ran")


func AC13_contract_in_the_routine_removes_the_house_placed_last_and_the_others_keep_their_nodes() -> void:
	var stage := _open_with_budget()
	if stage == null:
		return
	var before := _positions(stage)
	var last := _node_at(stage, HOUSE, 19)
	if last == null:
		problem("Setup: there is no house on fill-order index 19 right after _Ready.")
		return
	before.erase(last.get_instance_id())
	if not _apply_and_run_lines(stage, AC13_CODE, 1):
		return
	var expected: Array = []
	for index in 19:
		expected.append([HOUSE, index])
	_expect_buildings(stage, expected, "when %ClockBar.Advance(0.2) returned")
	expect(not _is_live(last), "The node of the house on index 19, the one placed last, is still in %Buildings.")
	_expect_same_nodes(stage, before, "after the line ran")


# --- AC-14: changes from elsewhere (W3) ------------------------------------------------------------

func AC14_two_shops_set_on_City_appear_after_one_frame_on_the_next_two_free_cells() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return
	var before := _positions(stage)
	city.set("CommercialBuildingCount", 2)
	if not _frame(stage, ONE_FRAME):
		return
	var expected: Array = []
	for index in 20:
		expected.append([HOUSE, index])
	# Spec 064: sites first, the shops 4 s later.
	var sites := expected.duplicate()
	sites.append([SITE, 20])
	sites.append([SITE, 21])
	_expect_buildings(stage, sites, "after CommercialBuildingCount = 2 and one frame")
	_expect_same_nodes(stage, before, "after one frame")
	_real_seconds(stage, SITE_SECONDS)
	expected.append([SHOP, 20])
	expected.append([SHOP, 21])
	_expect_buildings(stage, expected, "4 s after CommercialBuildingCount = 2")
	_expect_same_nodes(stage, before, "4 s after CommercialBuildingCount = 2")


func AC14_one_house_fewer_frees_the_most_recently_placed_house_and_nothing_else() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return
	city.set("CommercialBuildingCount", 2)
	if not _frame(stage, ONE_FRAME):
		return
	var before := _positions(stage)
	var last := _node_at(stage, HOUSE, 19)
	if last == null:
		problem("Setup: there is no house on fill-order index 19.")
		return
	before.erase(last.get_instance_id())
	city.set("HousingBuildingCount", 19)
	_frame(stage, ONE_FRAME)
	expect(not _is_live(last), "After HousingBuildingCount = 19 and one frame, the house on index 19 (placed last of the houses) still has its node.")
	_expect_same_nodes(stage, before, "after HousingBuildingCount = 19 and one frame")
	expect_eq(_live(_unique(stage, "Buildings")).size(), 21, "Children of %Buildings after HousingBuildingCount = 19 and one frame")


func AC14_a_frame_with_no_change_adds_and_frees_no_node() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return
	city.set("CommercialBuildingCount", 2)
	_frame(stage, ONE_FRAME)
	city.set("HousingBuildingCount", 19)
	_frame(stage, ONE_FRAME)
	var before := _ids(stage)
	if not _frame(stage, ONE_FRAME):
		return
	expect_eq(_ids(stage), before, "Instance ids of the children of %Buildings before and after a frame with no change")


# --- AC-16: models fit a cell ----------------------------------------------------------------------

func AC16_each_model_is_at_most_13_m_wide_on_X_and_Z_and_its_bottom_is_at_y_0() -> void:
	for path in MODELS:
		if not ResourceLoader.exists(path):
			problem("%s does not exist." % path)
			continue
		var scene := load(path) as PackedScene
		if scene == null:
			problem("%s is not a scene." % path)
			continue
		var bounds := _scene_mesh_bounds(scene)
		if bounds.size == Vector3.ZERO:
			problem("%s has no mesh." % path)
			continue
		expect(bounds.size.x <= 13.0, "%s is %.2f m wide on X; at most 13." % [path, bounds.size.x])
		expect(bounds.size.z <= 13.0, "%s is %.2f m wide on Z; at most 13." % [path, bounds.size.z])
		expect(absf(bounds.position.y) <= 0.05, "%s has its bottom at y = %.3f; expected 0 within 0.05." % [path, bounds.position.y])


# --- AC-17: ground (W4) ------------------------------------------------------------------------------

func AC17_the_ground_covers_minus_430_to_430_on_X_and_Z_with_its_top_at_y_0() -> void:
	var ground := _unique(_open(), "Ground") as MeshInstance3D
	if ground == null:
		return
	if ground.mesh == null:
		problem("%Ground has no mesh.")
		return
	var box := ground.global_transform * ground.get_aabb()
	expect(box.position.x <= -430.0 and box.end.x >= 430.0, "%%Ground spans %.2f to %.2f on X; it must cover -430 to 430." % [box.position.x, box.end.x])
	expect(box.position.z <= -430.0 and box.end.z >= 430.0, "%%Ground spans %.2f to %.2f on Z; it must cover -430 to 430." % [box.position.z, box.end.z])
	expect(absf(box.end.y) <= METRES, "%%Ground's top is at y = %.3f; expected 0 within 0.01." % box.end.y)


# --- AC-18: the camera at launch (C2, C5) ---------------------------------------------------------

func AC18_Camera_is_the_current_perspective_camera_with_a_vertical_field_of_view_of_50() -> void:
	var stage := _open()
	var camera := _camera(stage)
	if camera == null:
		return
	expect(stage.get_viewport().get_camera_3d() == camera, "%%Camera is not the viewport's current camera (it is %s)." % [stage.get_viewport().get_camera_3d()])
	expect_eq(camera.projection, Camera3D.PROJECTION_PERSPECTIVE, "%Camera's projection (0 = perspective)")
	expect_eq(camera.keep_aspect, Camera3D.KEEP_HEIGHT, "%Camera's keep_aspect (1 = keep height: fov is the vertical field of view)")
	expect(absf(camera.fov - 50.0) <= DEGREES, "%%Camera's field of view is %.3f; expected 50." % camera.fov)


func AC18_the_camera_starts_at_the_start_camera_position() -> void:
	var camera := _camera(_open())
	if camera != null:
		_expect_at(camera, Rig.new().position(), "at launch")


func AC18_the_camera_looks_at_the_centre_within_0_1_degrees() -> void:
	var camera := _camera(_open())
	if camera == null:
		return
	var forward := -camera.global_transform.basis.z.normalized()
	var wanted := (Vector3.ZERO - camera.global_position).normalized()
	var off := rad_to_deg(forward.angle_to(wanted))
	expect(off <= 0.1, "%%Camera's forward is %.3f degrees from the direction to (0, 0, 0); at most 0.1." % off)


func AC18_C5_the_camera_looks_with_plus_Y_up() -> void:
	var camera := _camera(_open())
	if camera == null:
		return
	var basis := camera.global_transform.basis
	expect(absf(basis.x.normalized().y) <= 0.001, "%%Camera is rolled: its right axis %s is not level." % basis.x)
	expect(basis.y.y > 0.0, "%%Camera is upside down: its up axis is %s." % basis.y)


# --- AC-19: keys move the camera (K1) ------------------------------------------------------------

func AC19_K1_the_camera_actions_are_bound_to_their_physical_keys() -> void:
	for action: String in CAMERA_ACTIONS:
		if not InputMap.has_action(action):
			problem("The project's input map has no action %s." % action)
			continue
		var keys: Array = []
		for event in InputMap.action_get_events(action):
			var key := event as InputEventKey
			if key == null:
				problem("%s has an event that is not a key: %s." % [action, event.as_text()])
				continue
			if key.physical_keycode == KEY_NONE:
				problem("%s's event %s is not on a physical key." % [action, key.as_text()])
			if key.ctrl_pressed or key.shift_pressed or key.alt_pressed or key.meta_pressed:
				problem("%s's event %s holds a modifier." % [action, key.as_text()])
			keys.append(key.physical_keycode)
		keys.sort()
		var wanted: Array = CAMERA_ACTIONS[action].duplicate()
		wanted.sort()
		expect_eq(keys, wanted, "Physical keys of %s" % action)


func AC19_with_the_editor_hidden_W_for_half_a_second_moves_the_camera_as_MoveByKeys_forward() -> void:
	_expect_key_moves([KEY_W], 0.0, 1.0, "W")


func AC19_the_Up_arrow_does_the_same_as_W() -> void:
	_expect_key_moves([KEY_UP], 0.0, 1.0, "Up arrow")


func AC19_A_D_S_and_the_Left_Right_and_Down_arrows_move_as_their_rows_of_K1_say() -> void:
	var rows := [[KEY_A, -1.0, 0.0, "A"], [KEY_D, 1.0, 0.0, "D"], [KEY_S, 0.0, -1.0, "S"],
			[KEY_LEFT, -1.0, 0.0, "Left arrow"], [KEY_RIGHT, 1.0, 0.0, "Right arrow"], [KEY_DOWN, 0.0, -1.0, "Down arrow"]]
	for row: Array in rows:
		_expect_key_moves([row[0]], row[1], row[2], row[3])


func AC19_Q_for_half_a_second_turns_to_yaw_0_and_E_to_yaw_90() -> void:
	for row: Array in [[KEY_Q, 0.0, "Q"], [KEY_E, 90.0, "E"]]:
		var stage := _open_hidden()
		var camera := _camera(stage)
		if camera == null:
			return
		_hold(stage, [row[0]], 0.5)
		var state := _rig_of(camera)
		_expect_angle(state.yaw, row[1], "Yaw after holding %s for a frame of 0.5 s" % row[2])
		_expect_near(state.x, 0.0, METRES, "Focus X after holding %s" % row[2])
		_expect_near(state.z, 0.0, METRES, "Focus Z after holding %s" % row[2])
		_close(stage)


func AC19_W_and_S_held_together_change_nothing() -> void:
	var stage := _open_hidden()
	var camera := _camera(stage)
	if camera == null:
		return
	var before := camera.global_transform
	_hold(stage, [KEY_W, KEY_S], 0.5)
	_expect_unchanged(camera, before, "after holding W and S together for a frame of 0.5 s")


# --- AC-20: typing does not move the camera (K2) --------------------------------------------------

func AC20_typing_in_the_code_area_types_wasdqe_and_leaves_the_camera() -> void:
	var stage := _open()
	var camera := _camera(stage)
	var code := _code_input(stage)
	if camera == null or code == null:
		return
	code.text = ""
	code.grab_focus()
	if not code.has_focus():
		problem("Setup: %CodeInput cannot take keyboard focus.")
		return
	var before := camera.global_transform
	for key in [KEY_W, KEY_A, KEY_S, KEY_D, KEY_Q, KEY_E]:
		_hold(stage, [key], 0.5)
	_expect_unchanged(camera, before, "after typing W, A, S, D, Q and E in the code area, each with a frame of 0.5 s")
	expect_eq(code.text, "wasdqe", "%CodeInput's text after typing W, A, S, D, Q and E")


func AC20_with_the_New_File_dialog_open_the_camera_keys_leave_the_camera() -> void:
	var stage := _open()
	var camera := _camera(stage)
	var editor := _editor(stage)
	if camera == null or editor == null:
		return
	var menu := editor.get_node_or_null("%FilesMenu") as PopupMenu
	var dialog := editor.get_node_or_null("%NewFileDialog") as ConfirmationDialog
	var field := editor.get_node_or_null("%NewFileName") as LineEdit
	if menu == null or dialog == null or field == null or menu.item_count < 1:
		problem("Setup: the code editor has no %FilesMenu with an entry, %NewFileDialog or %NewFileName.")
		return
	menu.id_pressed.emit(menu.get_item_id(0))
	if not dialog.visible:
		problem("Setup: %NewFileDialog is not open after choosing New File.")
		return
	field.grab_focus()
	var before := camera.global_transform
	for key in [KEY_W, KEY_A, KEY_S, KEY_D, KEY_Q, KEY_E, KEY_UP, KEY_LEFT]:
		_hold(stage, [key], 0.5)
	_expect_unchanged(camera, before, "after pressing the camera keys with the New File dialog open and its name field focused")


# --- AC-21: clock buttons do not keep the keys (K2) -----------------------------------------------

func AC21_after_clicking_pause_the_Right_arrow_moves_the_camera_and_the_focus_stays_on_pause_or_none() -> void:
	var stage := _open_hidden()
	var camera := _camera(stage)
	var pause := _clock_part(stage, "PauseButton") as Control
	if camera == null or pause == null:
		return
	_settle(stage)
	_click(_screen_rect(pause).get_center(), MOUSE_BUTTON_LEFT)
	_hold(stage, [KEY_RIGHT], 0.5)
	var rig := Rig.new()
	rig.move_by_keys(1.0, 0.0, 0.5)
	_expect_at(camera, rig.position(), "after clicking %PauseButton and holding Right arrow for a frame of 0.5 s")
	var owner := root.gui_get_focus_owner()
	expect(owner == null or owner == pause, "After the Right arrow, the focus is on %s, not on %%PauseButton or nothing." % [owner])


# --- AC-22: clicking the city (K3) ------------------------------------------------------------------

func AC22_a_left_click_on_the_city_takes_the_focus_from_the_editor_and_keeps_it_shown() -> void:
	var stage := _open()
	var window := _unique(stage, "CodeEditorWindow") as Control
	var code := _code_input(stage)
	if window == null or code == null:
		return
	if not code.has_focus():
		code.grab_focus()
	_settle(stage)
	_click(CITY_POINT, MOUSE_BUTTON_LEFT)
	expect(root.gui_get_focus_owner() == null, "After a left click at %s, %s still has the focus." % [CITY_POINT, root.gui_get_focus_owner()])
	expect(window.visible, "After a left click on the city, %CodeEditorWindow is hidden.")


func AC22_after_clicking_the_city_W_moves_the_camera() -> void:
	var stage := _open()
	var camera := _camera(stage)
	var code := _code_input(stage)
	if camera == null or code == null:
		return
	if not code.has_focus():
		code.grab_focus()
	_settle(stage)
	_click(CITY_POINT, MOUSE_BUTTON_LEFT)
	_hold(stage, [KEY_W], 0.5)
	var rig := Rig.new()
	rig.move_by_keys(0.0, 1.0, 0.5)
	_expect_at(camera, rig.position(), "after a left click on the city and holding W for a frame of 0.5 s")


## K3: "A click with the left, right or middle mouse button on the city ... takes the keyboard focus away from the editor."
func AC22_K3_a_right_or_middle_click_on_the_city_also_takes_the_focus_from_the_editor() -> void:
	for row: Array in [[MOUSE_BUTTON_RIGHT, "right"], [MOUSE_BUTTON_MIDDLE, "middle"]]:
		var stage := _open()
		var window := _unique(stage, "CodeEditorWindow") as Control
		var code := _code_input(stage)
		if window == null or code == null:
			return
		code.grab_focus()
		_settle(stage)
		_click(CITY_POINT, row[0])
		_frame(stage, ONE_FRAME)
		expect(root.gui_get_focus_owner() == null, "After a %s click at %s, %s still has the focus." % [row[1], CITY_POINT, root.gui_get_focus_owner()])
		expect(window.visible, "After a %s click on the city, %%CodeEditorWindow is hidden." % row[1])
		_close(stage)


# --- AC-23: wheel (K4) ------------------------------------------------------------------------------

func AC23_a_wheel_step_up_over_the_city_zooms_to_144_5_toward_the_ground_point_under_the_mouse() -> void:
	var stage := _open()
	var camera := _camera(stage)
	if camera == null:
		return
	_settle(stage)
	var grabbed: Variant = _ground_under(camera, CITY_POINT)
	if grabbed == null:
		problem("Setup: no ground point is under %s at launch." % CITY_POINT)
		return
	_wheel(CITY_POINT, true)
	_frame(stage, ONE_FRAME)
	_expect_near(_rig_of(camera).distance, 144.5, METRES, "Distance after one wheel step up at %s" % CITY_POINT)
	var now: Variant = _ground_under(camera, CITY_POINT)
	if now == null:
		problem("After the wheel step, no ground point is under %s." % CITY_POINT)
		return
	var off := (now as Vector3).distance_to(grabbed)
	expect(off <= 0.5, "The ground point that was under %s moved %.3f m away from it; at most 0.5." % [CITY_POINT, off])


func AC23_a_wheel_step_over_the_editor_window_or_the_clock_bar_leaves_the_camera() -> void:
	for part in ["CodeEditorWindow", "ClockBar"]:
		var stage := _open()
		var camera := _camera(stage)
		var control := _unique(stage, part) as Control
		if camera == null or control == null:
			return
		_settle(stage)
		var before := camera.global_transform
		_wheel(_screen_rect(control).get_center(), true)
		_frame(stage, ONE_FRAME)
		_expect_unchanged(camera, before, "after a wheel step up at the centre of %%%s" % part)
		_close(stage)


## K4: "When the ray under the mouse does not meet the ground in front of the camera, the toward point is the focus."
## Tilted to Pitch 20 (a middle drag 200 px up, clamped), a point 5 px from the top looks above the horizon (the top edge
## of a 50 degree view is 5 degrees above it), so a wheel step there zooms toward the focus: the focus stays at (0, 0).
func AC23_K4_a_wheel_step_where_the_mouse_is_above_the_horizon_zooms_toward_the_focus() -> void:
	var stage := _open()
	var camera := _camera(stage)
	if camera == null:
		return
	_settle(stage)
	_drag(stage, MOUSE_BUTTON_MIDDLE, [CITY_POINT, CITY_POINT + to_window_motion(Vector2(0, -200))])
	var tilted := _rig_of(camera)
	if absf(tilted.pitch - 20.0) > DEGREES:
		problem("Setup: after a middle drag 200 px up, Pitch is %.3f, not 20." % tilted.pitch)
		return
	var sky := Vector2(40, 5)
	if _ground_under(camera, sky) != null:
		problem("Setup: the ray under %s meets the ground." % sky)
		return
	_wheel(sky, true)
	_frame(stage, ONE_FRAME)
	var state := _rig_of(camera)
	_expect_near(state.distance, 144.5, METRES, "Distance after a wheel step up at %s" % sky)
	_expect_near(state.x, 0.0, METRES, "Focus X after a wheel step up at %s (the toward point is the focus)" % sky)
	_expect_near(state.z, 0.0, METRES, "Focus Z after a wheel step up at %s (the toward point is the focus)" % sky)


# --- AC-24: right drag (K5) -------------------------------------------------------------------------

func AC24_a_right_drag_over_the_city_keeps_the_grabbed_ground_point_under_the_mouse() -> void:
	var stage := _open()
	var camera := _camera(stage)
	if camera == null:
		return
	_settle(stage)
	var grabbed: Variant = _ground_under(camera, CITY_POINT)
	if grabbed == null:
		problem("Setup: no ground point is under %s at launch." % CITY_POINT)
		return
	var to := Vector2(60, 340)
	_drag(stage, MOUSE_BUTTON_RIGHT, [CITY_POINT, to])
	var now: Variant = _ground_under(camera, to)
	if now == null:
		problem("After the right drag, no ground point is under %s." % to)
		return
	var off := (now as Vector3).distance_to(grabbed)
	expect(off <= 0.5, "The ground point grabbed at %s is %.3f m from the point under %s after the drag; at most 0.5." % [CITY_POINT, off, to])


## K5: "The drag goes on if the mouse passes over the UI." A drag from the city onto the editor window keeps the grabbed
## ground point under the mouse.
func AC24_K5_a_right_drag_from_the_city_onto_the_editor_window_keeps_panning() -> void:
	var stage := _open()
	var camera := _camera(stage)
	var window := _unique(stage, "CodeEditorWindow") as Control
	if camera == null or window == null:
		return
	_settle(stage)
	var to := Vector2(300, 324)
	if not _screen_rect(window).has_point(to):
		problem("Setup: %s is not over %%CodeEditorWindow." % to)
		return
	var grabbed: Variant = _ground_under(camera, CITY_POINT)
	if grabbed == null:
		problem("Setup: no ground point is under %s at launch." % CITY_POINT)
		return
	_drag(stage, MOUSE_BUTTON_RIGHT, [CITY_POINT, to])
	var now: Variant = _ground_under(camera, to)
	expect(now != null and (now as Vector3).distance_to(grabbed) <= 0.5,
			"After a right drag from %s onto the editor window at %s, the grabbed ground point %s is not under the mouse (under it: %s)." % [CITY_POINT, to, grabbed, now])


func AC24_a_right_drag_started_over_the_editor_window_leaves_the_camera() -> void:
	var stage := _open()
	var camera := _camera(stage)
	var window := _unique(stage, "CodeEditorWindow") as Control
	if camera == null or window == null:
		return
	_settle(stage)
	var before := camera.global_transform
	var from := _screen_rect(window).get_center()
	_drag(stage, MOUSE_BUTTON_RIGHT, [from, from + Vector2(20, 16)])
	_expect_unchanged(camera, before, "after a right drag that started at the centre of %CodeEditorWindow")


# --- AC-25: middle drag (K6) ------------------------------------------------------------------------

func AC25_a_middle_drag_40px_right_turns_to_yaw_55_and_40px_down_tilts_to_pitch_60() -> void:
	var stage := _open()
	var camera := _camera(stage)
	if camera == null:
		return
	_settle(stage)
	_move_mouse(CITY_POINT, CITY_POINT, 0)
	_mouse_button(CITY_POINT, MOUSE_BUTTON_MIDDLE, true)
	var right := CITY_POINT + to_window_motion(Vector2(40, 0))
	_move_mouse(right, CITY_POINT, MOUSE_BUTTON_MASK_MIDDLE)
	_frame(stage, ONE_FRAME)
	_expect_angle(_rig_of(camera).yaw, 55.0, "Yaw after a middle drag 40 px right")
	var down := right + to_window_motion(Vector2(0, 40))
	_move_mouse(down, right, MOUSE_BUTTON_MASK_MIDDLE)
	_frame(stage, ONE_FRAME)
	var state := _rig_of(camera)
	_expect_angle(state.pitch, 60.0, "Pitch after a further 40 px down")
	_expect_angle(state.yaw, 55.0, "Yaw after a further 40 px down")
	_expect_near(state.x, 0.0, METRES, "Focus X after the middle drag")
	_expect_near(state.z, 0.0, METRES, "Focus Z after the middle drag")
	_mouse_button(down, MOUSE_BUTTON_MIDDLE, false)


func AC25_after_release_a_further_motion_changes_nothing() -> void:
	var stage := _open()
	var camera := _camera(stage)
	if camera == null:
		return
	_settle(stage)
	_drag(stage, MOUSE_BUTTON_MIDDLE, [CITY_POINT, CITY_POINT + Vector2(40, 40)])
	var before := camera.global_transform
	var at := CITY_POINT + Vector2(40, 40)
	_move_mouse(at + Vector2(30, 20), at, 0)
	_frame(stage, ONE_FRAME)
	_expect_unchanged(camera, before, "after a motion with no button held, once the middle drag was released")


func AC25_a_middle_drag_started_over_the_clock_bar_changes_nothing() -> void:
	var stage := _open()
	var camera := _camera(stage)
	var bar := _unique(stage, "ClockBar") as Control
	if camera == null or bar == null:
		return
	_settle(stage)
	var before := camera.global_transform
	var from := _screen_rect(bar).get_center()
	_drag(stage, MOUSE_BUTTON_MIDDLE, [from, from + Vector2(40, 40)])
	_expect_unchanged(camera, before, "after a middle drag that started at the centre of %ClockBar")


# --- AC-26: real time (C5) -------------------------------------------------------------------------

func AC26_with_the_clock_paused_W_moves_the_camera_exactly_as_at_1x() -> void:
	var stage := _open_hidden()
	var pause := _clock_part(stage, "PauseButton") as Button
	if pause == null:
		return
	pause.pressed.emit()
	_expect_w_moves(stage, "with the clock paused")


func AC26_at_speed_4x_W_moves_the_camera_exactly_as_at_1x() -> void:
	var stage := _open_hidden()
	var faster := _clock_part(stage, "SpeedUpButton") as Button
	var speed := _clock_part(stage, "SpeedLabel") as Label
	if faster == null or speed == null:
		return
	faster.pressed.emit()
	faster.pressed.emit()
	if speed.text != "4×":
		problem("Setup: after pressing %%SpeedUpButton twice the speed shows \"%s\", not 4×." % speed.text)
		return
	_expect_w_moves(stage, "at speed 4×")


# --- AC-27: as on the sandbox (S3) -----------------------------------------------------------------

func AC27_at_launch_the_editor_window_is_shown_with_the_focus_in_the_code_area() -> void:
	var stage := _open()
	var window := _unique(stage, "CodeEditorWindow") as Control
	var code := _code_input(stage)
	if window == null or code == null:
		return
	expect(window.visible, "%CodeEditorWindow is hidden at launch.")
	expect(code.has_focus(), "%%CodeInput does not have keyboard focus at launch (the focus is on %s)." % [root.gui_get_focus_owner()])


func AC27_ctrl_tab_hides_the_editor_window_and_shows_it_again() -> void:
	var stage := _open()
	var window := _unique(stage, "CodeEditorWindow") as Control
	if window == null:
		return
	_ctrl_tab()
	expect(not window.visible, "After Ctrl+Tab, %CodeEditorWindow is still shown.")
	_ctrl_tab()
	expect(window.visible, "After a second Ctrl+Tab, %CodeEditorWindow is hidden.")


func AC27_while_the_stage_is_in_the_tree_the_window_cannot_be_smaller_than_1152_by_648() -> void:
	root.min_size = Vector2i.ZERO
	var stage := _open()
	if stage == null:
		return
	var minimum := stage.get_window().min_size
	expect(minimum.x >= 1152 and minimum.y >= 648, "With the stage in the tree, the window's min_size is %s; at least 1152 x 648." % minimum)


## Spec 014 R4 on the City stage (S3), replaced by spec 029 R6: "If something outside the game forces the window smaller
## than 1152 x 648, the picture keeps scaling down by R2 to fit it. Nothing is cut off." At 800 x 500 the scale is
## min(800 / 1920, 500 / 1080) = 0.4167, the screen 1920 x 1200 game units, and the editor window 1632 x 1020 game units
## at (144, 90): on screen (60, 37.5), 680 x 425, inside the window.
func AC27_S3_R6_in_a_window_forced_to_800_by_500_the_whole_UI_scales_down_to_fit_it() -> void:
	var stage := _open()
	if stage == null:
		return
	var window := stage.get_window()
	window.min_size = Vector2i.ZERO
	window.size = Vector2i(800, 500)
	if window.size != Vector2i(800, 500):
		problem("Setup: the window could not be forced to 800 x 500 (it is %s)." % window.size)
		return
	_settle(stage)
	var scale := root.get_final_transform().get_scale()
	_expect_near(scale.x, 800.0 / 1920.0, 0.001, "The stretch's scale, x, in an 800 x 500 window (min(800 / 1920, 500 / 1080))")
	_expect_near(scale.y, 800.0 / 1920.0, 0.001, "The stretch's scale, y, in an 800 x 500 window")
	var editor_window := _unique(stage, "CodeEditorWindow") as Control
	if editor_window != null:
		var rect := game_rect_of(editor_window)
		_expect_px(rect.position.x, 144.0, "%CodeEditorWindow's left edge in game units in an 800 x 500 window")
		_expect_px(rect.position.y, 90.0, "%CodeEditorWindow's top edge in game units in an 800 x 500 window")
		_expect_px(rect.size.x, 1632.0, "%CodeEditorWindow's width in game units in an 800 x 500 window")
		_expect_px(rect.size.y, 1020.0, "%CodeEditorWindow's height in game units in an 800 x 500 window")
		var on_screen := _screen_rect(editor_window)
		expect(Rect2(0, 0, 800, 500).grow(PX).encloses(on_screen),
				"In an 800 x 500 window %%CodeEditorWindow is drawn at %s, not inside the window: it is cut off." % on_screen)
	var bar := _unique(stage, "ClockBar") as Control
	if bar != null:
		_expect_px(_screen_rect(bar).get_center().x, 400.0, "%ClockBar's centre, x, on screen in an 800 x 500 window")
		expect(Rect2(0, 0, 800, 500).grow(PX).encloses(_screen_rect(bar)),
				"In an 800 x 500 window %%ClockBar is drawn at %s, not inside the window." % _screen_rect(bar))


## S3: the applied code runs on the stage's one city. Spec 031 B6 replaces "every month that begins runs ... the applied
## code": the applied code plays as time passes, and the console has no date header.
func AC27_S3_the_applied_code_runs_on_the_stages_city() -> void:
	var stage := _open()
	var editor := _editor(stage)
	if editor == null:
		return
	if not _apply_and_run_lines(stage, "import Housing\nprint(Housing.building_count)", 1):
		return
	expect_eq(console_lines_of(editor), [APPLIED_LINE, "20"] as Array[String], "The console's lines after Apply and %ClockBar.Advance(0.2)")


# --- AC-31: the wheel keeps the focus (K3) -----------------------------------------------------------

func AC31_a_wheel_step_over_the_city_zooms_as_in_AC23_and_the_code_area_keeps_the_focus() -> void:
	var stage := _open()
	var camera := _camera(stage)
	var code := _code_input(stage)
	if camera == null or code == null:
		return
	if not code.has_focus():
		code.grab_focus()
	if not code.has_focus():
		problem("Setup: %CodeInput cannot take keyboard focus.")
		return
	_settle(stage)
	var grabbed: Variant = _ground_under(camera, CITY_POINT)
	if grabbed == null:
		problem("Setup: no ground point is under %s at launch." % CITY_POINT)
		return
	_wheel(CITY_POINT, true)
	_frame(stage, ONE_FRAME)
	_expect_near(_rig_of(camera).distance, 144.5, METRES, "Distance after one wheel step up at %s" % CITY_POINT)
	var now: Variant = _ground_under(camera, CITY_POINT)
	expect(now != null and (now as Vector3).distance_to(grabbed) <= 0.5,
			"The ground point that was under %s is not under it after the wheel step (now %s, was %s)." % [CITY_POINT, now, grabbed])
	expect(code.has_focus(), "After a wheel step over the city, %%CodeInput lost the focus (the focus is on %s)." % [root.gui_get_focus_owner()])


# --- AC-32: a right drag off the ground and back (K5) ----------------------------------------------

## Points left of the editor window (which starts at x = 86.4), so every motion is over the city.
const AC32_PRESS := Vector2(40, 324)
const AC32_SKY := Vector2(40, 5)
const AC32_BACK := Vector2(60, 450)
const AC32_LAST := Vector2(80, 460)


func AC32_a_right_drag_that_leaves_the_ground_resumes_with_no_jump_when_it_comes_back() -> void:
	var stage := _open()
	var camera := _camera(stage)
	if camera == null:
		return
	_settle(stage)
	# Tilt(-30): a middle drag 120 px up (0.25 degrees a pixel).
	_drag(stage, MOUSE_BUTTON_MIDDLE, [AC32_PRESS, AC32_PRESS + to_window_motion(Vector2(0, -120))])
	var tilted := _rig_of(camera)
	if absf(tilted.pitch - 20.0) > DEGREES:
		problem("Setup: after a middle drag 120 px up, Pitch is %.3f, not 20." % tilted.pitch)
		return
	for point: Vector2 in [AC32_PRESS, AC32_BACK, AC32_LAST]:
		if _ground_under(camera, point) == null:
			problem("Setup: at Pitch 20 the ray under %s does not meet the ground." % point)
			return
	if _ground_under(camera, AC32_SKY) != null:
		problem("Setup: at Pitch 20 the ray under %s meets the ground." % AC32_SKY)
		return
	var start := camera.global_transform
	_move_mouse(AC32_PRESS, AC32_PRESS, 0)
	_mouse_button(AC32_PRESS, MOUSE_BUTTON_RIGHT, true)
	_move_mouse(AC32_SKY, AC32_PRESS, MOUSE_BUTTON_MASK_RIGHT)
	_frame(stage, ONE_FRAME)
	_expect_unchanged(camera, start, "on the motion from %s (ground) to %s (above the horizon)" % [AC32_PRESS, AC32_SKY])
	_move_mouse(AC32_BACK, AC32_SKY, MOUSE_BUTTON_MASK_RIGHT)
	_frame(stage, ONE_FRAME)
	_expect_unchanged(camera, start, "on the motion from %s (above the horizon) back to %s (ground)" % [AC32_SKY, AC32_BACK])
	var grabbed: Variant = _ground_under(camera, AC32_BACK)
	_move_mouse(AC32_LAST, AC32_BACK, MOUSE_BUTTON_MASK_RIGHT)
	_frame(stage, ONE_FRAME)
	var now: Variant = _ground_under(camera, AC32_LAST)
	if grabbed == null or now == null:
		problem("No ground point under %s before the last motion or under %s after it." % [AC32_BACK, AC32_LAST])
	else:
		var off := (now as Vector3).distance_to(grabbed)
		expect(off <= 0.5, "The ground point under %s before the last motion is %.3f m from the point under %s after it; at most 0.5." % [AC32_BACK, off, AC32_LAST])
	_mouse_button(AC32_LAST, MOUSE_BUTTON_RIGHT, false)
	_frame(stage, ONE_FRAME)


# --- AC-33: the focus moving into the editor while a key is held (K2) ------------------------------

func AC33_a_held_W_stops_while_the_editor_has_the_focus_and_moves_again_once_it_is_hidden() -> void:
	var stage := _open_hidden()
	var camera := _camera(stage)
	var window := _unique(stage, "CodeEditorWindow") as Control
	var code := _code_input(stage)
	if camera == null or window == null or code == null:
		return
	var rig := Rig.new()
	_send(_key_event(KEY_W, true))
	_frame(stage, 0.5)
	rig.move_by_keys(0.0, 1.0, 0.5)
	_expect_at(camera, rig.position(), "after pressing W and a frame of 0.5 s")
	_ctrl_tab()
	if not window.visible or not code.has_focus():
		problem("Setup: with W held, Ctrl+Tab did not show %%CodeEditorWindow with %%CodeInput focused (shown %s, focus on %s)." % [window.visible, root.gui_get_focus_owner()])
		_send(_key_event(KEY_W, false))
		return
	_frame(stage, 0.5)
	_expect_at(camera, rig.position(), "with W still held and the editor shown and focused, after a frame of 0.5 s")
	_ctrl_tab()
	if window.visible:
		problem("Setup: with W held, a second Ctrl+Tab did not hide %CodeEditorWindow.")
		_send(_key_event(KEY_W, false))
		return
	_frame(stage, 0.5)
	rig.move_by_keys(0.0, 1.0, 0.5)
	_expect_at(camera, rig.position(), "with W still held and the editor hidden again, after a frame of 0.5 s")
	_send(_key_event(KEY_W, false))


# --- Opening and closing copies ----------------------------------------------------------------------

## A new copy of the stage, with every key and mouse button of these checks released first.
func _open(before_ready: Callable = Callable()) -> Node3D:
	_release_everything()
	return open_city_stage(before_ready)


## A new copy with the editor window hidden by Ctrl+Tab (AC-19).
func _open_hidden() -> Node3D:
	var stage := _open()
	var window := _unique(stage, "CodeEditorWindow") as Control
	if window == null:
		return null
	_ctrl_tab()
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return null
	return stage


## AC-12: a copy whose city has budget 10000.
func _open_with_budget() -> Node3D:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return null
	city.set("EconomyBudget", 10000.0)
	return stage


## Takes a copy out of the tree and frees it at once, so the next copy is the only one that gets input.
func _close(stage: Node) -> void:
	if stage != null and is_instance_valid(stage):
		if stage.get_parent() != null:
			stage.get_parent().remove_child(stage)
		stage.free()
	_release_everything()


func _unique(stage: Node, node_name: String) -> Node:
	if stage == null:
		return null
	var node := stage.get_node_or_null("%" + node_name)
	if node == null:
		problem("The City stage has no node with the scene-unique name %s." % node_name)
	return node


func _camera(stage: Node) -> Camera3D:
	var node := _unique(stage, "Camera")
	if node != null and not node is Camera3D:
		problem("%%Camera is a %s, not a Camera3D." % node.get_class())
		return null
	return node as Camera3D


func _editor(stage: Node) -> Node:
	var window := _unique(stage, "CodeEditorWindow")
	if window == null:
		return null
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
	return editor


func _code_input(stage: Node) -> CodeEdit:
	var editor := _editor(stage)
	if editor == null:
		return null
	var code := editor.get_node_or_null("%CodeInput") as CodeEdit
	if code == null:
		problem("The code editor has no CodeEdit with the scene-unique name CodeInput.")
	return code


func _clock_part(stage: Node, node_name: String) -> Node:
	var bar := _unique(stage, "ClockBar")
	if bar == null:
		return null
	var node := bar.get_node_or_null("%" + node_name)
	if node == null:
		problem("%%ClockBar has no node with the scene-unique name %s." % node_name)
	return node


## "A frame of s seconds": _process(s) on the stage root. False, with the problem reported, when it has none.
func _frame(stage: Node, seconds: float) -> bool:
	if stage == null:
		return false
	if not stage.has_method("_process"):
		problem("The City stage's root has no _process: it does no per-frame work.")
		return false
	stage.call("_process", seconds)
	return true


## Spec 064: `seconds` of real time in frames of 0.25 s, each what the engine does every frame: _process on the stage
## root, then the clock bar's (%ClockBar.Advance). 0.25 is exact in binary, so the frames add up to `seconds` exactly.
func _real_seconds(stage: Node, seconds: float) -> void:
	for _i in roundi(seconds / 0.25):
		if not _frame(stage, 0.25):
			return
		advance_clock(stage, 0.25)


## Lays the UI out the way the next frame would: every container sorts its children (twice, so sizes settle).
func _settle(stage: Node) -> void:
	if stage == null:
		return
	for _pass in 2:
		for node in stage.find_children("*", "Container", true, false):
			(node as Container).notification(Container.NOTIFICATION_SORT_CHILDREN)


## Spec 031: Apply `code` in the stage's editor and advance the clock by `slots` lines (0.2 s each at 1x), one pass of it.
func _apply_and_run_lines(stage: Node, code_text: String, slots: int) -> bool:
	var editor := _editor(stage)
	var code := _code_input(stage)
	if editor == null or code == null:
		return false
	code.text = code_text
	return press_apply(editor) and advance_clock(stage, slots * SLOT_SECONDS)


# --- Input, the way real input arrives -----------------------------------------------------------

func _send(event: InputEvent) -> void:
	Input.parse_input_event(event)
	Input.flush_buffered_events()


func _key_event(key: Key, pressed: bool, ctrl: bool = false) -> InputEventKey:
	var event := InputEventKey.new()
	event.keycode = key
	event.physical_keycode = key
	event.pressed = pressed
	event.ctrl_pressed = ctrl
	if pressed and not ctrl and key >= KEY_A and key <= KEY_Z:
		event.unicode = key + 32
	return event


## Holds `keys` for a frame of `seconds`: each goes down, the stage runs one frame, each comes up.
func _hold(stage: Node, keys: Array, seconds: float) -> void:
	for key in keys:
		_send(_key_event(key, true))
	_frame(stage, seconds)
	for key in keys:
		_send(_key_event(key, false))


## Ctrl+Tab pressed and released (spec 011 K2).
func _ctrl_tab() -> void:
	_send(_key_event(KEY_TAB, true, true))
	_send(_key_event(KEY_TAB, false, true))


func _move_mouse(to: Vector2, from: Vector2, mask: int) -> void:
	var event := InputEventMouseMotion.new()
	event.position = to
	event.global_position = to
	event.relative = to - from
	event.screen_relative = to - from
	event.button_mask = mask
	_send(event)


func _mouse_button(at: Vector2, button: MouseButton, pressed: bool) -> void:
	var event := InputEventMouseButton.new()
	event.button_index = button
	event.pressed = pressed
	event.position = at
	event.global_position = at
	event.factor = 1.0
	event.button_mask = (1 << (button - 1)) if pressed else 0
	_send(event)


## A click: the mouse moves there, the button goes down and comes up.
func _click(at: Vector2, button: MouseButton) -> void:
	_move_mouse(at, at, 0)
	_mouse_button(at, button, true)
	_mouse_button(at, button, false)


## One wheel step (a press and a release, as a wheel sends them) with the mouse at `at`.
func _wheel(at: Vector2, up: bool) -> void:
	_move_mouse(at, at, 0)
	var button := MOUSE_BUTTON_WHEEL_UP if up else MOUSE_BUTTON_WHEEL_DOWN
	_mouse_button(at, button, true)
	_mouse_button(at, button, false)


## A drag along `points`: the mouse moves to the first, the button goes down, it moves through the others with a
## frame after each move, the button comes up at the last, and one more frame runs.
func _drag(stage: Node, button: MouseButton, points: Array) -> void:
	var mask := 1 << (button - 1)
	_move_mouse(points[0], points[0], 0)
	_mouse_button(points[0], button, true)
	for i in range(1, points.size()):
		_move_mouse(points[i], points[i - 1], mask)
		_frame(stage, ONE_FRAME)
	_mouse_button(points[-1], button, false)
	_frame(stage, ONE_FRAME)


func _release_everything() -> void:
	for key in KEYS_USED:
		if Input.is_physical_key_pressed(key) or Input.is_key_pressed(key):
			_send(_key_event(key, false))
	for button in BUTTONS_USED:
		if Input.is_mouse_button_pressed(button):
			_mouse_button(Vector2.ZERO, button, false)


# --- Reading the camera --------------------------------------------------------------------------

## The rig's state as %Camera shows it (see the top of this file).
func _rig_of(camera: Camera3D) -> Dictionary:
	var at := camera.global_position
	var forward := -camera.global_transform.basis.z.normalized()
	var pitch := rad_to_deg(asin(clampf(-forward.y, -1.0, 1.0)))
	var yaw := fposmod(rad_to_deg(atan2(-forward.x, -forward.z)), 360.0)
	var sine := sin(deg_to_rad(pitch))
	var distance := at.y / sine if absf(sine) > 0.000001 else INF
	var focus := at + forward * distance
	return {"x": focus.x, "z": focus.z, "yaw": yaw, "pitch": pitch, "distance": distance}


## The ground point (y = 0) under a point of the window (window pixels), or null when the ray does not meet the ground in
## front. Spec 029: the camera takes the point in game units, as the game reads it from a mouse event.
func _ground_under(camera: Camera3D, at: Vector2) -> Variant:
	var origin := camera.project_ray_origin(to_game(at))
	var normal := camera.project_ray_normal(to_game(at))
	if absf(normal.y) < 0.000001:
		return null
	var t := -origin.y / normal.y
	if t <= 0.0:
		return null
	return origin + normal * t


func _expect_key_moves(keys: Array, right: float, forward: float, what: String) -> void:
	var stage := _open_hidden()
	var camera := _camera(stage)
	if camera == null:
		return
	_hold(stage, keys, 0.5)
	var rig := Rig.new()
	rig.move_by_keys(right, forward, 0.5)
	_expect_at(camera, rig.position(), "after holding %s for a frame of 0.5 s (MoveByKeys(%s, %s, 0.5))" % [what, right, forward])
	_close(stage)


func _expect_w_moves(stage: Node, when: String) -> void:
	var camera := _camera(stage)
	if camera == null:
		return
	_hold(stage, [KEY_W], 0.5)
	var rig := Rig.new()
	rig.move_by_keys(0.0, 1.0, 0.5)
	_expect_at(camera, rig.position(), "after holding W for a frame of 0.5 s %s" % when)


func _expect_at(camera: Camera3D, wanted: Vector3, when: String) -> void:
	var at := camera.global_position
	if at.distance_to(wanted) > METRES:
		problem("%%Camera %s is at %s; expected %s (within 0.01 m)." % [when, _v(at), _v(wanted)])


func _expect_unchanged(camera: Camera3D, before: Transform3D, when: String) -> void:
	var now := camera.global_transform
	var moved := now.origin.distance_to(before.origin)
	var turned := rad_to_deg((-now.basis.z).angle_to(-before.basis.z))
	if moved > METRES or turned > DEGREES:
		problem("%%Camera changed %s: it moved %.3f m (from %s to %s) and turned %.3f degrees." % [when, moved, _v(before.origin), _v(now.origin), turned])


func _expect_angle(actual: float, expected: float, what: String) -> void:
	var off := absf(fposmod(actual - expected + 180.0, 360.0) - 180.0)
	if off > DEGREES:
		problem("%s: expected %.3f degrees, got %.3f." % [what, expected, actual])


func _expect_near(actual: float, expected: float, tolerance: float, what: String) -> void:
	if absf(actual - expected) > tolerance:
		problem("%s: expected %.3f (within %s), got %.3f." % [what, expected, tolerance, actual])


func _expect_px(actual: float, expected: float, what: String) -> void:
	_expect_near(actual, expected, PX, what)


func _v(v: Vector3) -> String:
	return "(%.3f, %.3f, %.3f)" % [v.x, v.y, v.z]


## A control's rectangle in window pixels, where mouse events are sent (spec 029: through the stretch).
func _screen_rect(control: Control) -> Rect2:
	return window_rect_of(control)


# --- Buildings ---------------------------------------------------------------------------------------

## G2 of spec 026, written here: the cells of a size x size grid, nearest the centre first (X² + Z², then Z, then X).
func _fill_order(size: int) -> Array[Vector2i]:
	var half := (size - 1) / 2
	var cells: Array[Vector2i] = []
	for z in range(-half, half + 1):
		for x in range(-half, half + 1):
			cells.append(Vector2i(x, z))
	cells.sort_custom(func(a: Vector2i, b: Vector2i) -> bool:
		var da := a.x * a.x + a.y * a.y
		var db := b.x * b.x + b.y * b.y
		if da != db:
			return da < db
		if a.y != b.y:
			return a.y < b.y
		return a.x < b.x)
	return cells


var _order: Array[Vector2i] = []


## W1: the world point at the centre of the cell on fill-order index `index` of the 41 x 41 grid.
func _centre(index: int) -> Vector3:
	if _order.is_empty():
		_order = _fill_order(GRID_SIZE)
	var cell := _order[index]
	return Vector3(cell.x * CELL, 0.0, cell.y * CELL)


func _is_live(node: Node) -> bool:
	return is_instance_valid(node) and not node.is_queued_for_deletion() and node.is_inside_tree()


## The children of %Buildings that are not freed or queued to be freed.
func _live(buildings: Node) -> Array[Node]:
	var children: Array[Node] = []
	if buildings == null:
		return children
	for child in buildings.get_children():
		if not child.is_queued_for_deletion():
			children.append(child)
	return children


## The child of %Buildings that is `model` on fill-order index `index` (spec 066: the variant of that cell), or null.
func _node_at(stage: Node, model: String, index: int) -> Node3D:
	var buildings := stage.get_node_or_null("%Buildings")
	for child in _live(buildings):
		if child is Node3D and child.scene_file_path == look_model(model, look_cell(_centre(index))) and (child as Node3D).global_position.distance_to(_centre(index)) <= METRES:
			return child
	return null


## %Buildings holds exactly the buildings `expected`, each [model, fill-order index]: one live child per building,
## that model's instance (its scene_file_path; spec 066: the variant of the cell), at the cell's centre, turned to the
## cell's facing (spec 066 F2, F4; was: no rotation), at scale 1.
func _expect_buildings(stage: Node, expected: Array, when: String) -> void:
	var buildings := _unique(stage, "Buildings")
	if buildings == null:
		return
	var children := _live(buildings)
	expect_eq(children.size(), expected.size(), "Children of %%Buildings %s" % when)
	var unmatched := children.duplicate()
	for wanted: Array in expected:
		var found: Node = null
		var model := look_model(wanted[0], look_cell(_centre(wanted[1])))
		for child in unmatched:
			if child is Node3D and child.scene_file_path == model and (child as Node3D).global_position.distance_to(_centre(wanted[1])) <= METRES:
				found = child
				break
		if found == null:
			problem("%s: no child of %%Buildings is an instance of %s at the centre of fill-order index %d %s." % [when, model.get_file(), wanted[1], _v(_centre(wanted[1]))])
			continue
		unmatched.erase(found)
		expect_turned(found as Node3D, look_yaw(look_cell(_centre(wanted[1]))), "%s: the %s on index %d" % [when, model.get_file(), wanted[1]])
	for child in unmatched:
		var where := _v((child as Node3D).global_position) if child is Node3D else "(not a Node3D)"
		problem("%s: %%Buildings has a child that is no expected building: %s (%s) at %s." % [when, child.name, child.scene_file_path, where])


## Instance id -> global position of every live child of %Buildings.
func _positions(stage: Node) -> Dictionary:
	var positions := {}
	var buildings := stage.get_node_or_null("%Buildings") if stage != null else null
	for child in _live(buildings):
		if child is Node3D:
			positions[child.get_instance_id()] = (child as Node3D).global_position
	return positions


func _ids(stage: Node) -> Array:
	var ids := _positions(stage).keys()
	ids.sort()
	return ids


## Every node of `before` is still a live child of %Buildings, at the same position.
func _expect_same_nodes(stage: Node, before: Dictionary, when: String) -> void:
	var buildings := stage.get_node_or_null("%Buildings")
	var lost := 0
	var moved := 0
	for id in before:
		var node := instance_from_id(id) as Node3D
		if node == null or not _is_live(node) or node.get_parent() != buildings:
			lost += 1
		elif node.global_position.distance_to(before[id]) > METRES:
			moved += 1
	expect(lost == 0, "%s, %d of the %d earlier building nodes are no longer in %%Buildings (they were replaced or freed)." % [when, lost, before.size()])
	expect(moved == 0, "%s, %d earlier building nodes moved." % [when, moved])


func _is_identity(basis: Basis) -> bool:
	return basis.x.distance_to(Vector3.RIGHT) <= 0.0001 and basis.y.distance_to(Vector3.UP) <= 0.0001 \
			and basis.z.distance_to(Vector3.BACK) <= 0.0001


## The merged bounds of every mesh of a model scene, in the model's own space (its root's transform left out). Read from
## the packed scene's state, so the model is never instantiated.
func _scene_mesh_bounds(scene: PackedScene) -> AABB:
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
