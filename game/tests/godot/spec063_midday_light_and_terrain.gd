extends "res://tests/godot/checks.gd"
## Spec 063 - Clear-midday light: sun, fill light and sky gradient, a Lime ground, and the terrain's water and hills
## around the grid. The City-stage criteria AC-1 to AC-9, and the settings half of AC-10 (C4: no sun disc). The rest of
## AC-10 (the look) is judged by the user from screenshots saved at verify.
##
## As the spec says:
## - "the stage" is CityStage.tscn launched with its saved values (the starting city: 20 houses, 44 segments,
##   15 crossings); every check builds its own copy (open_city_stage); "by the first frame" is right after _Ready;
## - a light's "direction" is its global -Z axis, the way its light travels;
## - angles within 1 degree, distances within 0.05 m (AC-1's Y within 0.005, AC-2's heights within 0.005), colours
##   within 1/255 per channel;
## - AC-2's "the texture's colour at its UVs": the pixel of the material's albedo texture under each of the triangle's
##   three UVs (nearest pixel, level 0), read from the texture's image;
## - AC-9's houses are the first 20 cells of the fill order (spec 026 G2, as spec062_street_look.gd works them out), a
##   house on cell (X, Z) standing at (20X, 0, 20Z) (spec 053); the camera's state is read from %Camera as in spec 053.
##
## Spec 027 and 053's checks on %Ground (size, top at y = 0, cell_size, half_extent) and %Sun (shadows on) still hold
## (F2) and are unchanged; none of them checked the colours or the sun's angle, which are checked here.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec063_midday_light_and_terrain.gd

const TERRAIN_MODEL := "res://assets/models/terrain/terrain_world.glb"
const HOUSE := "res://assets/models/buildings/building_house_small.glb"
const SEGMENT_MODEL := "res://assets/models/streets/street_segment.glb"
const CROSSING_MODEL := "res://assets/models/streets/street_crossing.glb"

const DISTANCE := 0.05
const HEIGHT := 0.005
const ANGLE := 1.0
const COLOUR := 1.0 / 255.0 + 0.00001

## A1: %Terrain stands 2 cm below the ground plane.
const TERRAIN_Y := -0.02
## A2: the model is a 1,080 m square; its core is flat within +-420; the cut edge goes down to -34; its top stays under 50.
const TERRAIN_HALF := 540.0
const CORE_HALF := 420.0
const TERRAIN_BOTTOM := -34.0
const TERRAIN_TOP_BELOW := 50.0
const BOX_TOLERANCE := 1.0

## B1, D-164: the palette's Lime, and the cell lines a shade darker (Lime x 0.9).
const LIME := "#B4C97A"
const LINE_COLOUR := "#A2B56E"

## C1, C3.
const SUN_COLOUR := "#FFFAF2"
const SUN_DIRECTION := Vector3(0.407, -0.914, 0.0)
const SUN_SHADOW_REACH := 400.0
const FILL_COLOUR := "#BCD3EE"
const FILL_DIRECTION := Vector3(-0.579, -0.574, 0.579)

## D1, D2.
const SKY_TOP := "#3F8FD6"
const SKY_HORIZON := "#A9D4F4"
const SKY_BOTTOM := "#E4F3FC"
const AMBIENT := "#C6DAF0"

const CELL := 20.0
const HALF := 20


# --- AC-1: %Terrain, the terrain model ------------------------------------------------------------------

## Contract: the model file exists and is a scene (the blender-agent's 3D 30 + 3D 33).
func AC1_the_terrain_model_loads_as_a_scene() -> void:
	if not ResourceLoader.exists(TERRAIN_MODEL):
		problem("%s does not exist (or is not imported)." % TERRAIN_MODEL)
		return
	expect(load(TERRAIN_MODEL) is PackedScene, "%s does not load as a PackedScene." % TERRAIN_MODEL)


func AC1_Terrain_is_a_scene_unique_instance_of_terrain_world_glb() -> void:
	var terrain := _terrain(_open())
	if terrain == null:
		return
	expect_eq(terrain.scene_file_path, TERRAIN_MODEL, "%Terrain's scene file path")


func AC1_Terrain_stands_at_0_minus_0_02_0_not_turned_with_scale_1() -> void:
	var terrain := _terrain(_open())
	if terrain == null:
		return
	var at := terrain.global_position
	_expect_near(at.x, 0.0, DISTANCE, "%Terrain's X")
	_expect_near(at.y, TERRAIN_Y, HEIGHT, "%Terrain's Y")
	_expect_near(at.z, 0.0, DISTANCE, "%Terrain's Z")
	var basis := terrain.global_transform.basis
	var scale := basis.get_scale()
	expect((scale - Vector3.ONE).length() <= 0.001, "%%Terrain has scale %s; expected 1." % scale)
	var turned := rad_to_deg(maxf(basis.x.normalized().angle_to(Vector3.RIGHT), maxf(basis.y.normalized().angle_to(Vector3.UP), basis.z.normalized().angle_to(Vector3.BACK))))
	expect(turned <= ANGLE, "%%Terrain is turned: its axes are %s (up to %.2f degrees off); expected no rotation." % [basis, turned])


func AC1_the_box_of_all_Terrain_meshes_spans_minus_540_to_540_bottom_minus_34_top_below_50() -> void:
	var terrain := _terrain(_open())
	if terrain == null:
		return
	if _meshes_under(terrain).is_empty():
		problem("%Terrain has no mesh under it.")
		return
	var box := _box(terrain)
	_expect_near(box.position.x, -TERRAIN_HALF, BOX_TOLERANCE, "West edge (min X) of the box of %Terrain's meshes")
	_expect_near(box.end.x, TERRAIN_HALF, BOX_TOLERANCE, "East edge (max X) of the box of %Terrain's meshes")
	_expect_near(box.position.z, -TERRAIN_HALF, BOX_TOLERANCE, "North edge (min Z) of the box of %Terrain's meshes")
	_expect_near(box.end.z, TERRAIN_HALF, BOX_TOLERANCE, "South edge (max Z) of the box of %Terrain's meshes")
	_expect_near(box.position.y, TERRAIN_BOTTOM, BOX_TOLERANCE, "Bottom (min Y) of the box of %Terrain's meshes")
	expect(box.end.y < TERRAIN_TOP_BELOW, "The top of the box of %%Terrain's meshes is at y = %.2f; it must be below 50 (a mis-scaled model, or hills too high)." % box.end.y)


# --- AC-2: a flat Lime core under the grid --------------------------------------------------------------

func AC2_every_Terrain_vertex_within_420_on_X_and_Z_is_at_y_minus_0_02() -> void:
	var terrain := _terrain(_open())
	if terrain == null:
		return
	var points := _vertices_under(terrain)
	if points.is_empty():
		problem("%Terrain has no vertex under it.")
		return
	var inside := 0
	var off: Array[String] = []
	var off_count := 0
	for point in points:
		if not _in_core(point):
			continue
		inside += 1
		if absf(point.y - TERRAIN_Y) > HEIGHT:
			off_count += 1
			if off.size() < 8:
				off.append(_v(point))
	expect(inside > 0, "No vertex of %Terrain lies within +-420 on X and Z: the model has no flat core under the grid.")
	expect(off_count == 0, "%d vertices of %%Terrain within +-420 on X and Z are not at y = -0.02 (within 0.005): the grid's ground is not flat. For example: %s" % [off_count, ", ".join(PackedStringArray(off))])


func AC2_every_Terrain_triangle_within_420_samples_the_Lime_swatch_B4C97A() -> void:
	var terrain := _terrain(_open())
	if terrain == null:
		return
	var meshes := _meshes_under(terrain)
	if meshes.is_empty():
		problem("%Terrain has no mesh under it.")
		return
	var lime := Color(LIME)
	var checked := 0
	var wrong := 0
	var examples: Array[String] = []
	for mesh_instance in meshes:
		var transform := mesh_instance.global_transform
		for surface in mesh_instance.mesh.get_surface_count():
			if mesh_instance.mesh is ArrayMesh and (mesh_instance.mesh as ArrayMesh).surface_get_primitive_type(surface) != Mesh.PRIMITIVE_TRIANGLES:
				continue
			var arrays := mesh_instance.mesh.surface_get_arrays(surface)
			var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
			var uvs: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV] if arrays[Mesh.ARRAY_TEX_UV] != null else PackedVector2Array()
			var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX] if arrays[Mesh.ARRAY_INDEX] != null else PackedInt32Array()
			var corners: PackedInt32Array = indices if not indices.is_empty() else PackedInt32Array(range(vertices.size()))
			var image := _albedo_image(mesh_instance, surface)
			var surface_name := "%s surface %d" % [terrain.get_path_to(mesh_instance), surface]
			for i in range(0, corners.size() - 2, 3):
				var a := corners[i]
				var b := corners[i + 1]
				var c := corners[i + 2]
				if not (_in_core(transform * vertices[a]) and _in_core(transform * vertices[b]) and _in_core(transform * vertices[c])):
					continue
				checked += 1
				if image == null or uvs.size() != vertices.size():
					wrong += 1
					if examples.size() < 8:
						examples.append("%s has no albedo texture or no UVs to sample" % surface_name)
					continue
				for corner in [a, b, c]:
					var colour := _pixel_at(image, uvs[corner])
					if not _close(colour, lime):
						wrong += 1
						if examples.size() < 8:
							examples.append("the triangle at %s samples %s at UV %s" % [_v(transform * vertices[a]), _show_colour(colour), uvs[corner]])
						break
	expect(checked > 0, "No triangle of %Terrain lies within +-420 on X and Z: the model has no core under the grid.")
	expect(wrong == 0, "%d of the %d triangles of %%Terrain within +-420 do not sample the palette's Lime %s at their UVs. For example: %s" % [wrong, checked, LIME, "; ".join(PackedStringArray(examples))])


## AC-2 ends "the same as %Ground's ground_colour (AC-4)": the core's colour and the ground plane's are one Lime.
func AC2_the_Lime_of_the_terrain_core_is_Grounds_ground_colour() -> void:
	var stage := _open()
	var value: Variant = _ground_parameter(stage, "ground_colour")
	if value == null:
		return
	var colour: Variant = _as_colour(value)
	if colour == null:
		problem("%%Ground's ground_colour is %s, not a colour." % [value])
		return
	expect(_close(colour, Color(LIME)), "%%Ground's ground_colour is %s; the terrain's core is the palette's Lime %s, and the two must be the same." % [_show_colour(colour), LIME])


# --- AC-3: decoration only --------------------------------------------------------------------------------

func AC3_no_CollisionObject3D_under_Terrain() -> void:
	var terrain := _terrain(_open())
	if terrain == null:
		return
	if terrain is CollisionObject3D:
		problem("%%Terrain itself is a %s: the terrain has no collision." % terrain.get_class())
	for node in terrain.find_children("*", "CollisionObject3D", true, false):
		problem("%s under %%Terrain is a %s: the terrain has no collision (D-139)." % [terrain.get_path_to(node), node.get_class()])


func AC3_no_material_override_or_surface_override_material_on_any_Terrain_mesh() -> void:
	var terrain := _terrain(_open())
	if terrain == null:
		return
	var meshes := _meshes_under(terrain)
	expect(not meshes.is_empty(), "%Terrain has no mesh under it.")
	for mesh_instance in meshes:
		var where := terrain.get_path_to(mesh_instance)
		expect(mesh_instance.material_override == null, "%s under %%Terrain has a material_override; the model's own palette material is used." % where)
		for surface in mesh_instance.mesh.get_surface_count():
			expect(mesh_instance.get_surface_override_material(surface) == null, "%s under %%Terrain has a surface override material on surface %d; the model's own palette material is used." % [where, surface])


# --- AC-4: %Ground, the Lime shader plane -----------------------------------------------------------------

func AC4_Ground_is_still_the_860_by_860_shader_plane_with_its_top_at_y_0() -> void:
	var ground := _ground(_open())
	if ground == null:
		return
	if ground.mesh == null:
		problem("%Ground has no mesh.")
		return
	var box := ground.global_transform * ground.get_aabb()
	_expect_near(box.size.x, 860.0, DISTANCE, "%Ground's size along X")
	_expect_near(box.size.z, 860.0, DISTANCE, "%Ground's size along Z")
	_expect_near(box.get_center().x, 0.0, DISTANCE, "%Ground's centre X")
	_expect_near(box.get_center().z, 0.0, DISTANCE, "%Ground's centre Z")
	_expect_near(box.end.y, 0.0, 0.01, "%Ground's top")
	expect(_ground_material(ground) != null, "%Ground is not drawn with a ShaderMaterial that has a shader.")


func AC4_Ground_cell_size_20_half_extent_410_line_width_0_2() -> void:
	var stage := _open()
	for row: Array in [["cell_size", 20.0], ["half_extent", 410.0], ["line_width", 0.2]]:
		var value: Variant = _ground_parameter(stage, row[0])
		if value == null:
			continue
		if not (value is float or value is int):
			problem("%%Ground's shader parameter %s is %s, not a number." % [row[0], value])
			continue
		_expect_near(float(value), row[1], 0.001, "%%Ground's shader parameter %s" % row[0])


func AC4_Ground_ground_colour_is_Lime_B4C97A() -> void:
	_expect_ground_colour("ground_colour", LIME)


func AC4_Ground_line_colour_is_A2B56E() -> void:
	_expect_ground_colour("line_colour", LINE_COLOUR)


# --- AC-5: %Sun -----------------------------------------------------------------------------------------------

func AC5_Sun_is_a_DirectionalLight3D_with_shadows_on() -> void:
	var sun := _light(_open(), "Sun")
	if sun != null:
		expect(sun.shadow_enabled, "%Sun has shadows off (shadow_enabled is false).")


func AC5_Sun_colour_is_FFFAF2() -> void:
	var sun := _light(_open(), "Sun")
	if sun != null:
		_expect_colour(sun.light_color, SUN_COLOUR, "%Sun's light_color")


func AC5_Sun_shines_along_0_407_minus_0_914_0_from_66_degrees_above_the_horizon_from_minus_X() -> void:
	var sun := _light(_open(), "Sun")
	if sun != null:
		_expect_direction(sun, SUN_DIRECTION, "%Sun")


func AC5_Sun_shadows_reach_at_least_400_m() -> void:
	var sun := _light(_open(), "Sun")
	if sun != null:
		expect(sun.directional_shadow_max_distance >= SUN_SHADOW_REACH, "%%Sun's directional_shadow_max_distance is %.1f; at least 400 (C2)." % sun.directional_shadow_max_distance)


# --- AC-6: %FillLight -------------------------------------------------------------------------------------------

func AC6_FillLight_is_a_DirectionalLight3D_with_shadows_off() -> void:
	var fill := _light(_open(), "FillLight")
	if fill != null:
		expect(not fill.shadow_enabled, "%FillLight has shadows on (shadow_enabled is true); expected off.")


func AC6_FillLight_colour_is_BCD3EE() -> void:
	var fill := _light(_open(), "FillLight")
	if fill != null:
		_expect_colour(fill.light_color, FILL_COLOUR, "%FillLight's light_color")


func AC6_FillLight_shines_along_minus_0_579_minus_0_574_0_579_from_35_degrees_from_plus_X_minus_Z() -> void:
	var fill := _light(_open(), "FillLight")
	if fill != null:
		_expect_direction(fill, FILL_DIRECTION, "%FillLight")


func AC6_FillLight_energy_is_above_0_and_below_the_Suns() -> void:
	var stage := _open()
	var fill := _light(stage, "FillLight")
	var sun := _light(stage, "Sun")
	if fill == null or sun == null:
		return
	expect(fill.light_energy > 0.0, "%%FillLight's light_energy is %.3f; it must be greater than 0." % fill.light_energy)
	expect(fill.light_energy < sun.light_energy, "%%FillLight's light_energy (%.3f) is not less than %%Sun's (%.3f): the fill light is weaker than the sun." % [fill.light_energy, sun.light_energy])


# --- AC-7: the sky ---------------------------------------------------------------------------------------------------

func AC7_the_background_is_a_sky_with_a_ProceduralSkyMaterial() -> void:
	var environment := _environment(_open())
	if environment == null:
		return
	expect_eq(environment.background_mode, Environment.BG_SKY, "%%Environment's background_mode (%d = Sky)" % Environment.BG_SKY)
	_sky_material(environment)


func AC7_sky_top_3F8FD6_horizons_A9D4F4_ground_bottom_E4F3FC() -> void:
	var environment := _environment(_open())
	if environment == null:
		return
	var sky := _sky_material(environment)
	if sky == null:
		return
	_expect_colour(sky.sky_top_color, SKY_TOP, "The sky's sky_top_color")
	_expect_colour(sky.sky_horizon_color, SKY_HORIZON, "The sky's sky_horizon_color")
	_expect_colour(sky.ground_horizon_color, SKY_HORIZON, "The sky's ground_horizon_color")
	_expect_colour(sky.ground_bottom_color, SKY_BOTTOM, "The sky's ground_bottom_color")


# --- AC-8: ambient light and no fog -----------------------------------------------------------------------------

func AC8_ambient_light_is_the_colour_C6DAF0_with_energy_above_0() -> void:
	var environment := _environment(_open())
	if environment == null:
		return
	expect_eq(environment.ambient_light_source, Environment.AMBIENT_SOURCE_COLOR, "%%Environment's ambient_light_source (%d = Color)" % Environment.AMBIENT_SOURCE_COLOR)
	_expect_colour(environment.ambient_light_color, AMBIENT, "%Environment's ambient_light_color")
	expect(environment.ambient_light_energy > 0.0, "%%Environment's ambient_light_energy is %.3f; it must be greater than 0." % environment.ambient_light_energy)


func AC8_fog_and_volumetric_fog_are_off() -> void:
	var environment := _environment(_open())
	if environment == null:
		return
	expect(not environment.fog_enabled, "%Environment has fog on (fog_enabled).")
	expect(not environment.volumetric_fog_enabled, "%Environment has volumetric fog on (volumetric_fog_enabled).")


# --- AC-9: nothing else moved -------------------------------------------------------------------------------------

func AC9_by_the_first_frame_Buildings_holds_the_20_houses_at_their_spec_053_cells() -> void:
	var buildings := _unique(_open(), "Buildings")
	if buildings == null:
		return
	var children := _live(buildings)
	expect_eq(children.size(), 20, "Children of %Buildings right after _Ready")
	var unmatched := children.duplicate()
	for cell in _first_cells(20):
		var centre := Vector3(CELL * cell.x, 0.0, CELL * cell.y)
		var found: Node = null
		for child in unmatched:
			# Spec 066 V1, V2: the house shows the variant of its cell.
			if child is Node3D and child.scene_file_path == look_model(HOUSE, cell) and (child as Node3D).global_position.distance_to(centre) <= DISTANCE:
				found = child
				break
		if found == null:
			problem("No house stands on cell (%d, %d) at %s right after _Ready." % [cell.x, cell.y, _v(centre)])
			continue
		unmatched.erase(found)
	for child in unmatched:
		problem("%%Buildings has a child that is not one of the 20 starting houses: %s (%s)." % [child.name, child.scene_file_path])


func AC9_by_the_first_frame_Streets_holds_44_segment_and_15_crossing_pieces() -> void:
	var streets := _unique(_open(), "Streets")
	if streets == null:
		return
	var segments := 0
	var crossings := 0
	for child in _live(streets):
		if child.scene_file_path == SEGMENT_MODEL:
			segments += 1
		elif child.scene_file_path == CROSSING_MODEL:
			crossings += 1
	expect_eq(segments, 44, "Segment pieces in %Streets right after _Ready")
	expect_eq(crossings, 15, "Crossing pieces in %Streets right after _Ready")


func AC9_the_camera_starts_at_focus_0_0_yaw_45_pitch_50_distance_170() -> void:
	var node := _unique(_open(), "Camera")
	if node == null:
		return
	var camera := node as Camera3D
	if camera == null:
		problem("%%Camera is a %s, not a Camera3D." % node.get_class())
		return
	var state := _rig_of(camera)
	_expect_near(state.x, 0.0, DISTANCE, "Focus X at launch")
	_expect_near(state.z, 0.0, DISTANCE, "Focus Z at launch")
	_expect_near(state.yaw, 45.0, ANGLE, "Yaw at launch")
	_expect_near(state.pitch, 50.0, ANGLE, "Pitch at launch")
	_expect_near(state.distance, 170.0, DISTANCE, "Distance at launch")


func AC9_the_stage_has_no_other_node_named_Terrain_or_FillLight() -> void:
	var stage := _open()
	if stage == null:
		return
	for node_name: String in ["Terrain", "FillLight"]:
		var unique := stage.get_node_or_null("%" + node_name)
		var named := stage.find_children(node_name, "", true, false)
		if stage.name == node_name:
			named.append(stage)
		if unique == null:
			problem("The City stage has no node with the scene-unique name %s." % node_name)
		var others: Array[String] = []
		for node in named:
			if node != unique:
				others.append(str(stage.get_path_to(node)))
		expect(others.is_empty(), "The City stage has nodes named %s other than %%%s: %s" % [node_name, node_name, ", ".join(PackedStringArray(others))])


func AC9_the_sandbox_has_no_Terrain_and_no_FillLight() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	for node_name: String in ["Terrain", "FillLight"]:
		var found := sandbox.find_children(node_name, "", true, false)
		expect(found.is_empty() and sandbox.name != node_name, "%s has a node named %s: %s" % [SANDBOX_SCENE, node_name, found])
	for node in sandbox.find_children("*", "", true, false):
		expect(node.scene_file_path != TERRAIN_MODEL, "%s holds an instance of %s at %s." % [SANDBOX_SCENE, TERRAIN_MODEL, sandbox.get_path_to(node)])


# --- AC-10 / C4: no sun disc (the settings half; the look is judged from screenshots) -----------------------------

## C4, as AC-10 checks it from the settings: each light either has sky_mode Light only, or has light_angular_distance 0
## while the sky material's sun_angle_max is 0.
func AC10_C4_neither_light_draws_a_sun_disc_in_the_sky() -> void:
	var stage := _open()
	var environment := _environment(stage)
	var sky: ProceduralSkyMaterial = _sky_material(environment) if environment != null else null
	for light_name: String in ["Sun", "FillLight"]:
		var light := _light(stage, light_name)
		if light == null:
			continue
		if light.sky_mode == DirectionalLight3D.SKY_MODE_LIGHT_ONLY:
			continue
		var no_disc := is_zero_approx(light.light_angular_distance) and sky != null and is_zero_approx(sky.sun_angle_max)
		expect(no_disc, "%%%s may draw a sun disc: its sky_mode is %d (not Light only, %d), its light_angular_distance is %.3f and the sky's sun_angle_max is %s; expected Light only, or both 0." % [light_name, light.sky_mode, DirectionalLight3D.SKY_MODE_LIGHT_ONLY, light.light_angular_distance, str(sky.sun_angle_max) if sky != null else "unknown"])


# --- Reading the stage ---------------------------------------------------------------------------------------------

func _open() -> Node3D:
	return open_city_stage()


func _unique(stage: Node, node_name: String) -> Node:
	if stage == null:
		return null
	var node := stage.get_node_or_null("%" + node_name)
	if node == null:
		problem("The City stage has no node with the scene-unique name %s." % node_name)
	return node


func _terrain(stage: Node) -> Node3D:
	var node := _unique(stage, "Terrain")
	if node != null and not node is Node3D:
		problem("%%Terrain is a %s, not a Node3D." % node.get_class())
		return null
	return node as Node3D


func _ground(stage: Node) -> MeshInstance3D:
	var node := _unique(stage, "Ground")
	if node != null and not node is MeshInstance3D:
		problem("%%Ground is a %s, not a MeshInstance3D." % node.get_class())
		return null
	return node as MeshInstance3D


func _light(stage: Node, node_name: String) -> DirectionalLight3D:
	var node := _unique(stage, node_name)
	if node != null and not node is DirectionalLight3D:
		problem("%%%s is a %s, not a DirectionalLight3D." % [node_name, node.get_class()])
		return null
	return node as DirectionalLight3D


func _environment(stage: Node) -> Environment:
	var node := _unique(stage, "Environment")
	if node == null:
		return null
	if not node is WorldEnvironment:
		problem("%%Environment is a %s, not a WorldEnvironment." % node.get_class())
		return null
	var environment := (node as WorldEnvironment).environment
	if environment == null:
		problem("%Environment has no Environment resource.")
	return environment


func _sky_material(environment: Environment) -> ProceduralSkyMaterial:
	if environment.sky == null:
		problem("%Environment's environment has no sky.")
		return null
	var material := environment.sky.sky_material
	if not material is ProceduralSkyMaterial:
		problem("%%Environment's sky material is %s, not a ProceduralSkyMaterial." % (material.get_class() if material != null else "nothing"))
		return null
	return material as ProceduralSkyMaterial


func _ground_material(ground: MeshInstance3D) -> ShaderMaterial:
	var material := ground.material_override as ShaderMaterial
	if material == null and ground.mesh != null and ground.mesh.get_surface_count() > 0:
		material = ground.get_active_material(0) as ShaderMaterial
	if material == null or material.shader == null:
		return null
	return material


## A shader parameter of %Ground's material, else the default written in the shader's code (the headless renderer does
## not report defaults). Null, with the problem reported, when there is none.
func _ground_parameter(stage: Node, parameter: String) -> Variant:
	var ground := _ground(stage)
	if ground == null:
		return null
	var material := _ground_material(ground)
	if material == null:
		problem("%%Ground has no ShaderMaterial with a shader: its parameter %s cannot be read." % parameter)
		return null
	var value: Variant = material.get_shader_parameter(parameter)
	if value != null:
		return value
	var number := RegEx.create_from_string("uniform\\s+float\\s+%s\\s*(:[^=;]*)?=\\s*([-0-9.eE]+)" % parameter).search(material.shader.code)
	if number != null:
		return number.get_string(2).to_float()
	var vector := RegEx.create_from_string("uniform\\s+vec[34]\\s+%s\\s*(:[^=;]*)?=\\s*vec([34])\\s*\\(([^)]*)\\)" % parameter).search(material.shader.code)
	if vector != null:
		var parts := vector.get_string(3).split(",")
		if parts.size() >= 3:
			return Color(parts[0].strip_edges().to_float(), parts[1].strip_edges().to_float(), parts[2].strip_edges().to_float())
	problem("%%Ground's shader has no parameter %s." % parameter)
	return null


func _expect_ground_colour(parameter: String, expected: String) -> void:
	var value: Variant = _ground_parameter(_open(), parameter)
	if value == null:
		return
	var colour: Variant = _as_colour(value)
	if colour == null:
		problem("%%Ground's shader parameter %s is %s, not a colour." % [parameter, value])
		return
	_expect_colour(colour, expected, "%%Ground's shader parameter %s" % parameter)


func _as_colour(value: Variant) -> Variant:
	if value is Color:
		return value
	if value is Vector3:
		return Color(value.x, value.y, value.z)
	if value is Vector4:
		return Color(value.x, value.y, value.z)
	return null


# --- Light direction and colours ----------------------------------------------------------------------------------

func _expect_direction(light: DirectionalLight3D, expected: Vector3, what: String) -> void:
	var direction := -light.global_transform.basis.z.normalized()
	var off := rad_to_deg(direction.angle_to(expected.normalized()))
	expect(off <= ANGLE, "%s's direction (its global -Z) is %s, %.2f degrees from %s; within 1 degree." % [what, _v3(direction), off, _v3(expected)])


func _close(a: Color, b: Color) -> bool:
	return absf(a.r - b.r) <= COLOUR and absf(a.g - b.g) <= COLOUR and absf(a.b - b.b) <= COLOUR


func _expect_colour(actual: Color, expected: String, what: String) -> void:
	if not _close(actual, Color(expected)):
		problem("%s: expected %s, got %s." % [what, expected, _show_colour(actual)])


# --- Meshes and the palette texture --------------------------------------------------------------------------------

func _in_core(point: Vector3) -> bool:
	return absf(point.x) <= CORE_HALF + 0.001 and absf(point.z) <= CORE_HALF + 0.001


func _meshes_under(node: Node) -> Array[MeshInstance3D]:
	var found: Array[MeshInstance3D] = []
	if node is MeshInstance3D and (node as MeshInstance3D).mesh != null:
		found.append(node)
	for child in node.find_children("*", "MeshInstance3D", true, false):
		if (child as MeshInstance3D).mesh != null:
			found.append(child)
	return found


func _box(node: Node) -> AABB:
	var box := AABB()
	var first := true
	for mesh_instance in _meshes_under(node):
		var part := mesh_instance.global_transform * mesh_instance.get_aabb()
		box = part if first else box.merge(part)
		first = false
	return box


func _vertices_under(node: Node) -> Array[Vector3]:
	var points: Array[Vector3] = []
	for mesh_instance in _meshes_under(node):
		var transform := mesh_instance.global_transform
		for surface in mesh_instance.mesh.get_surface_count():
			var arrays := mesh_instance.mesh.surface_get_arrays(surface)
			for vertex: Vector3 in arrays[Mesh.ARRAY_VERTEX]:
				points.append(transform * vertex)
	return points


## The image of the albedo texture of a surface's material (the model's own), decompressed. Null when there is none.
func _albedo_image(mesh_instance: MeshInstance3D, surface: int) -> Image:
	var material := mesh_instance.get_active_material(surface) as BaseMaterial3D
	if material == null or material.albedo_texture == null:
		return null
	var image := material.albedo_texture.get_image()
	if image == null:
		return null
	if image.is_compressed():
		image = image.duplicate() as Image
		image.decompress()
	return image


func _pixel_at(image: Image, uv: Vector2) -> Color:
	var x := clampi(floori(uv.x * image.get_width()), 0, image.get_width() - 1)
	var y := clampi(floori(uv.y * image.get_height()), 0, image.get_height() - 1)
	return image.get_pixel(x, y)


# --- The starting city and the camera --------------------------------------------------------------------------

## G2 of spec 026: the cells of the 41 x 41 grid, nearest the centre first (X^2 + Z^2, then Z, then X).
func _first_cells(count: int) -> Array[Vector2i]:
	var cells: Array[Vector2i] = []
	for z in range(-HALF, HALF + 1):
		for x in range(-HALF, HALF + 1):
			cells.append(Vector2i(x, z))
	cells.sort_custom(func(a: Vector2i, b: Vector2i) -> bool:
		var da := a.x * a.x + a.y * a.y
		var db := b.x * b.x + b.y * b.y
		if da != db:
			return da < db
		if a.y != b.y:
			return a.y < b.y
		return a.x < b.x)
	return cells.slice(0, count)


func _rig_of(camera: Camera3D) -> Dictionary:
	var at := camera.global_position
	var forward := -camera.global_transform.basis.z.normalized()
	var pitch := rad_to_deg(asin(clampf(-forward.y, -1.0, 1.0)))
	var yaw := fposmod(rad_to_deg(atan2(-forward.x, -forward.z)), 360.0)
	var sine := sin(deg_to_rad(pitch))
	var distance := at.y / sine if absf(sine) > 0.000001 else INF
	var focus := at + forward * distance
	return {"x": focus.x, "z": focus.z, "yaw": yaw, "pitch": pitch, "distance": distance}


func _live(parent: Node) -> Array[Node]:
	var children: Array[Node] = []
	if parent == null:
		return children
	for child in parent.get_children():
		if not child.is_queued_for_deletion():
			children.append(child)
	return children


func _expect_near(actual: float, expected: float, tolerance: float, what: String) -> void:
	if absf(actual - expected) > tolerance:
		problem("%s: expected %.3f (within %s), got %.3f." % [what, expected, tolerance, actual])


func _v(v: Vector3) -> String:
	return "(%.2f, %.2f, %.2f)" % [v.x, v.y, v.z]


func _v3(v: Vector3) -> String:
	return "(%.3f, %.3f, %.3f)" % [v.x, v.y, v.z]
