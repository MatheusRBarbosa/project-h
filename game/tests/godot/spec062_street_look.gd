extends "res://tests/godot/checks.gd"
## Spec 062 - Street look: Anchor asphalt, Cream sidewalks, a dashed centre line and zebra crossings, from the street
## models. The City-stage criteria AC-1 to AC-8, and the A4 / "Assets needed" check that a crossing covers the segment
## ends that run under it (no flicker, AC-9). AC-9 itself (the look) is judged by the user from screenshots at verify.
##
## As the spec says:
## - "the starting city" is the City stage launched with its saved values: 20 houses, 44 segments, 15 crossings;
## - "by the first frame" is right after the stage's _Ready; "a frame" is calling _process(1/60) on the stage root;
##   "in the remote inspector" is setting the property on %City;
## - a piece is one child of %Streets; its "box" is the world-space bounding box of every mesh under it;
## - distances within 0.05 m, heights within 0.005 m, angles within 1 degree; "not turned" is a yaw of 0 within 1
##   degree, a turned segment is at 90 or -90 within 1 degree; AC-5's bounds are taken strictly as written.
## - grid corner (x, z) is the point (20x - 10, 0, 20z - 10) (CityLayout.CornerPoint); the segments and crossings are
##   worked out here from spec 053's B1 to B5 (as spec053_streets.gd does), so these checks do not call CityStreets.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec062_street_look.gd

const SEGMENT_MODEL := "res://assets/models/streets/street_segment.glb"
const CROSSING_MODEL := "res://assets/models/streets/street_crossing.glb"

const CELL := 20.0
const HALF := 20
const STREET_WIDTH := 7.0
const DISTANCE := 0.05
const HEIGHT := 0.005
const ANGLE := 1.0
const TOP_LIMIT := 0.035
const SEGMENT_TOP_AT_LEAST := 0.02
const OLD_GREY := "#9C9C96"
const ONE_FRAME := 1.0 / 60.0

## The A4 check: a crossing's top lies at least this far above every segment end that runs under it.
const COVER := 0.001


# --- AC-1: what %Streets holds ---------------------------------------------------------------------------

## The model files the pieces are drawn from exist and are scenes (the blender-agent's 3D 09 and 3D 10).
func AC1_the_two_street_models_load_as_scenes() -> void:
	for path in [SEGMENT_MODEL, CROSSING_MODEL]:
		if not ResourceLoader.exists(path):
			problem("%s does not exist (or is not imported)." % path)
			continue
		expect(load(path) is PackedScene, "%s does not load as a PackedScene." % path)


func AC1_by_the_first_frame_Streets_has_exactly_44_segment_and_15_crossing_instances_and_nothing_else() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var children := _live(streets)
	var segments := 0
	var crossings := 0
	var others: Array[String] = []
	for child in children:
		match child.scene_file_path:
			SEGMENT_MODEL:
				segments += 1
			CROSSING_MODEL:
				crossings += 1
			_:
				others.append("%s (a %s, scene '%s')" % [child.name, child.get_class(), child.scene_file_path])
	expect_eq(children.size(), 59, "Children of %Streets right after _Ready")
	expect_eq(segments, 44, "Instances of %s in %%Streets right after _Ready" % SEGMENT_MODEL)
	expect_eq(crossings, 15, "Instances of %s in %%Streets right after _Ready" % CROSSING_MODEL)
	expect(others.is_empty(), "%%Streets holds children that are not instances of the two street models: %s" % ", ".join(PackedStringArray(others)))


# --- AC-2: where the pieces stand ---------------------------------------------------------------------

func AC2_the_segment_pieces_stand_on_the_midpoints_of_the_segments_one_each() -> void:
	var stage := _open()
	var streets := _streets(stage)
	if streets == null:
		return
	var wanted := _expected(_first_cells(20))
	_expect_places(_of_model(streets, SEGMENT_MODEL), wanted.segments, "segment", "right after _Ready")


func AC2_the_crossing_pieces_stand_on_the_corner_points_of_the_crossings_one_each() -> void:
	var stage := _open()
	var streets := _streets(stage)
	if streets == null:
		return
	var wanted := _expected(_first_cells(20))
	_expect_places(_of_model(streets, CROSSING_MODEL), wanted.crossings, "crossing", "right after _Ready")


func AC2_every_piece_is_at_y_0_with_scale_1_and_upright() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var pieces := _live(streets)
	expect(not pieces.is_empty(), "Setup: %Streets has no child right after _Ready.")
	for piece in pieces:
		if not piece is Node3D:
			problem("%s, a child of %%Streets, is a %s, not a Node3D." % [piece.name, piece.get_class()])
			continue
		var transform := (piece as Node3D).global_transform
		expect(absf(transform.origin.y) <= HEIGHT, "%s stands at y = %.4f; expected 0." % [piece.name, transform.origin.y])
		var scale := transform.basis.get_scale()
		expect(scale.is_equal_approx(Vector3.ONE) or (scale - Vector3.ONE).length() <= 0.001, "%s has scale %s; expected 1." % [piece.name, scale])
		var up := transform.basis.y.normalized()
		expect(rad_to_deg(up.angle_to(Vector3.UP)) <= ANGLE, "%s is tilted: its up axis is %s; a piece only turns about Y." % [piece.name, up])


func AC2_no_crossing_piece_is_turned() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var crossings := _of_model(streets, CROSSING_MODEL)
	expect(not crossings.is_empty(), "Setup: %%Streets has no instance of %s right after _Ready." % CROSSING_MODEL)
	for piece in crossings:
		var yaw := _yaw(piece)
		expect(_angle_near(yaw, 0.0), "Crossing piece %s at %s is turned %.2f degrees about Y; expected 0." % [piece.name, _v(piece.global_position), yaw])


# --- AC-3: segments ---------------------------------------------------------------------------------------

func AC3_segment_0_0_to_1_0_is_a_piece_at_0_0_minus_10_not_turned_20_along_X_and_7_along_Z() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var piece := _piece_at(streets, SEGMENT_MODEL, Vector2(0, -10))
	if piece == null:
		problem("%%Streets has no segment piece at (0, 0, -10). Segment pieces at: %s" % _show_places(_of_model(streets, SEGMENT_MODEL)))
		return
	expect(_angle_near(_yaw(piece), 0.0), "The segment piece at (0, 0, -10) is turned %.2f degrees; expected 0." % _yaw(piece))
	var box := _box(piece)
	_expect_near(box.size.x, CELL, DISTANCE, "Box of the segment piece at (0, 0, -10) along X")
	_expect_near(box.size.z, STREET_WIDTH, DISTANCE, "Box of the segment piece at (0, 0, -10) along Z")


func AC3_segment_0_0_to_0_1_is_a_piece_at_minus_10_0_0_turned_90_7_along_X_and_20_along_Z() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var piece := _piece_at(streets, SEGMENT_MODEL, Vector2(-10, 0))
	if piece == null:
		problem("%%Streets has no segment piece at (-10, 0, 0). Segment pieces at: %s" % _show_places(_of_model(streets, SEGMENT_MODEL)))
		return
	var yaw := _yaw(piece)
	expect(_angle_near(yaw, 90.0) or _angle_near(yaw, -90.0), "The segment piece at (-10, 0, 0) is turned %.2f degrees; expected 90 or -90." % yaw)
	var box := _box(piece)
	_expect_near(box.size.x, STREET_WIDTH, DISTANCE, "Box of the segment piece at (-10, 0, 0) along X")
	_expect_near(box.size.z, CELL, DISTANCE, "Box of the segment piece at (-10, 0, 0) along Z")


## Every segment on a line z = c (its midpoint has X on a multiple of 20) is not turned and its box is 20 x 7; every
## segment on a line x = c is turned 90 (or -90) and its box is 7 x 20.
func AC3_every_segment_along_X_is_not_turned_and_every_segment_along_Z_is_turned_90() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var segments := _of_model(streets, SEGMENT_MODEL)
	expect(not segments.is_empty(), "Setup: %%Streets has no instance of %s right after _Ready." % SEGMENT_MODEL)
	for piece in segments:
		var at := Vector2(piece.global_position.x, piece.global_position.z)
		var along_x := _on_multiple_of_cell(at.x)
		var along_z := _on_multiple_of_cell(at.y)
		if along_x == along_z:
			problem("Segment piece %s at %s is not on a segment midpoint (one coordinate a multiple of 20, the other 20c - 10)." % [piece.name, _v(piece.global_position)])
			continue
		var yaw := _yaw(piece)
		var box := _box(piece)
		if along_x:
			expect(_angle_near(yaw, 0.0), "Segment piece at %s runs along X but is turned %.2f degrees; expected 0." % [_v(piece.global_position), yaw])
			expect(_near(box.size.x, CELL) and _near(box.size.z, STREET_WIDTH), "Segment piece at %s runs along X; its box is %.2f x %.2f m, expected 20 x 7." % [_v(piece.global_position), box.size.x, box.size.z])
		else:
			expect(_angle_near(yaw, 90.0) or _angle_near(yaw, -90.0), "Segment piece at %s runs along Z but is turned %.2f degrees; expected 90 or -90." % [_v(piece.global_position), yaw])
			expect(_near(box.size.x, STREET_WIDTH) and _near(box.size.z, CELL), "Segment piece at %s runs along Z; its box is %.2f x %.2f m, expected 7 x 20." % [_v(piece.global_position), box.size.x, box.size.z])


# --- AC-4: crossings --------------------------------------------------------------------------------------

func AC4_crossing_0_0_is_a_piece_at_minus_10_0_minus_10_whose_box_is_7_by_7() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var piece := _piece_at(streets, CROSSING_MODEL, Vector2(-10, -10))
	if piece == null:
		problem("%%Streets has no crossing piece at (-10, 0, -10). Crossing pieces at: %s" % _show_places(_of_model(streets, CROSSING_MODEL)))
		return
	var box := _box(piece)
	_expect_near(box.size.x, STREET_WIDTH, DISTANCE, "Box of the crossing piece at (-10, 0, -10) along X")
	_expect_near(box.size.z, STREET_WIDTH, DISTANCE, "Box of the crossing piece at (-10, 0, -10) along Z")
	_expect_near(box.get_center().x, -10.0, DISTANCE, "Centre X of the box of the crossing piece at (-10, 0, -10)")
	_expect_near(box.get_center().z, -10.0, DISTANCE, "Centre Z of the box of the crossing piece at (-10, 0, -10)")


func AC4_every_crossing_box_is_7_by_7_centred_on_its_corner() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var crossings := _of_model(streets, CROSSING_MODEL)
	expect(not crossings.is_empty(), "Setup: %%Streets has no instance of %s right after _Ready." % CROSSING_MODEL)
	for piece in crossings:
		var box := _box(piece)
		var at := piece.global_position
		expect(_near(box.size.x, STREET_WIDTH) and _near(box.size.z, STREET_WIDTH), "Crossing piece at %s: box %.2f x %.2f m, expected 7 x 7." % [_v(at), box.size.x, box.size.z])
		expect(_near(box.get_center().x, at.x) and _near(box.get_center().z, at.z), "Crossing piece at %s: its box is centred at %s, not on the piece." % [_v(at), _v(box.get_center())])


# --- AC-5: heights ------------------------------------------------------------------------------------------

func AC5_every_piece_has_its_bottom_at_y_0_and_its_top_at_most_0_035() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var pieces := _live(streets)
	expect(not pieces.is_empty(), "Setup: %Streets has no child right after _Ready.")
	for piece in pieces:
		if not _has_mesh(piece):
			problem("%s, a child of %%Streets, has no mesh under it." % piece.name)
			continue
		var box := _box(piece)
		expect(absf(box.position.y) <= HEIGHT, "%s has its bottom at y = %.4f; expected 0." % [piece.name, box.position.y])
		expect(box.end.y <= TOP_LIMIT, "%s has its top at y = %.4f; at most 0.035 (under every overlay)." % [piece.name, box.end.y])


func AC5_every_segment_top_is_at_least_0_02() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var segments := _of_model(streets, SEGMENT_MODEL)
	expect(not segments.is_empty(), "Setup: %%Streets has no instance of %s right after _Ready." % SEGMENT_MODEL)
	for piece in segments:
		var top := _box(piece).end.y
		expect(top >= SEGMENT_TOP_AT_LEAST, "Segment piece at %s has its top at y = %.4f; at least 0.02." % [_v(piece.global_position), top])


func AC5_every_crossing_top_is_higher_than_every_segment_top() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var segments := _of_model(streets, SEGMENT_MODEL)
	var crossings := _of_model(streets, CROSSING_MODEL)
	if segments.is_empty() or crossings.is_empty():
		problem("Setup: %%Streets has %d segment and %d crossing pieces right after _Ready." % [segments.size(), crossings.size()])
		return
	var highest_segment := -INF
	for piece in segments:
		highest_segment = maxf(highest_segment, _box(piece).end.y)
	for piece in crossings:
		var top := _box(piece).end.y
		expect(top > highest_segment, "Crossing piece at %s has its top at y = %.4f, not above the highest segment top (%.4f)." % [_v(piece.global_position), top, highest_segment])


# --- AC-6: drawn from the models, not grey planes (A1) --------------------------------------------------

func AC6_no_mesh_under_Streets_is_a_PlaneMesh_or_an_untextured_9C9C96_material() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var meshes := _meshes_under(streets)
	expect(not meshes.is_empty(), "Setup: there is no mesh under %Streets right after _Ready.")
	var grey := Color.html(OLD_GREY)
	for mesh_instance in meshes:
		var where := streets.get_path_to(mesh_instance)
		if mesh_instance.mesh is PlaneMesh:
			problem("%s is a PlaneMesh: a street piece is drawn from the street models." % where)
		for material in _materials_of(mesh_instance):
			var base := material as BaseMaterial3D
			if base != null and base.albedo_texture == null and _same_colour(base.albedo_color, grey):
				problem("%s is drawn with an untextured %s material." % [where, OLD_GREY])


## "Every mesh under %Streets comes from one of the two street models": each piece holds exactly the meshes of a fresh
## instance of its model, and no mesh hangs under %Streets outside a piece.
func AC6_every_mesh_under_Streets_comes_from_one_of_the_two_street_models() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var pieces := _live(streets)
	expect(not pieces.is_empty(), "Setup: %Streets has no child right after _Ready.")
	var model_meshes := {}
	for path in [SEGMENT_MODEL, CROSSING_MODEL]:
		model_meshes[path] = _meshes_of_model(path)
	for piece in pieces:
		var path := piece.scene_file_path
		if not model_meshes.has(path):
			problem("%s, a child of %%Streets, is not an instance of a street model (scene '%s')." % [piece.name, path])
			continue
		var allowed: Array = model_meshes[path]
		var own: Array[Mesh] = []
		for mesh_instance in _meshes_under(piece):
			own.append(mesh_instance.mesh)
			if not allowed.has(mesh_instance.mesh):
				problem("%s under %s carries a mesh (%s) that is not one of %s." % [piece.get_path_to(mesh_instance), piece.name, mesh_instance.mesh, path])
		for mesh: Mesh in allowed:
			if not own.has(mesh):
				problem("%s (an instance of %s) lacks the model's mesh %s." % [piece.name, path, mesh])


## A1: "the game adds no tint or material override, so the colours are the ones the models carry".
func AC6_A1_the_game_adds_no_material_override_or_tint_to_any_street_mesh() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var meshes := _meshes_under(streets)
	expect(not meshes.is_empty(), "Setup: there is no mesh under %Streets right after _Ready.")
	for mesh_instance in meshes:
		var where := streets.get_path_to(mesh_instance)
		expect(mesh_instance.material_override == null, "%s has a material_override; the models' own materials are used." % where)
		expect(mesh_instance.material_overlay == null, "%s has a material_overlay; the models' own materials are used." % where)
		if mesh_instance.mesh == null:
			continue
		for surface in mesh_instance.mesh.get_surface_count():
			expect(mesh_instance.get_surface_override_material(surface) == null, "%s has a surface override material on surface %d; the models' own materials are used." % [where, surface])


# --- AC-7: following the buildings ------------------------------------------------------------------------

func AC7_25_houses_give_48_segment_and_16_crossing_pieces_within_one_frame_one_crossing_at_70_0_70() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var streets := _streets(stage)
	if city == null or streets == null:
		return
	city.set("HousingBuildingCount", 25)
	if not _frame(stage, ONE_FRAME):
		return
	expect_eq(_of_model(streets, SEGMENT_MODEL).size(), 48, "Segment pieces after HousingBuildingCount = 25 and one frame")
	expect_eq(_of_model(streets, CROSSING_MODEL).size(), 16, "Crossing pieces after HousingBuildingCount = 25 and one frame")
	expect_eq(_live(streets).size(), 64, "Children of %Streets after HousingBuildingCount = 25 and one frame")
	expect(_piece_at(streets, CROSSING_MODEL, Vector2(70, 70)) != null, "After HousingBuildingCount = 25 and one frame, %%Streets has no crossing piece at (70, 0, 70). Crossing pieces at: %s" % _show_places(_of_model(streets, CROSSING_MODEL)))
	var wanted := _expected(_first_cells(25))
	_expect_places(_of_model(streets, SEGMENT_MODEL), wanted.segments, "segment", "after HousingBuildingCount = 25 and one frame")
	_expect_places(_of_model(streets, CROSSING_MODEL), wanted.crossings, "crossing", "after HousingBuildingCount = 25 and one frame")


func AC7_back_to_20_gives_44_and_15_within_one_frame_and_the_pieces_that_stayed_are_the_same_nodes() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	var streets := _streets(stage)
	if city == null or streets == null:
		return
	var before := _ids(streets)
	if before.is_empty():
		problem("Setup: %Streets has no child right after _Ready.")
		return
	city.set("HousingBuildingCount", 25)
	if not _frame(stage, ONE_FRAME):
		return
	var at25 := _ids(streets)
	city.set("HousingBuildingCount", 20)
	_frame(stage, ONE_FRAME)
	var back := _ids(streets)
	expect_eq(_of_model(streets, SEGMENT_MODEL).size(), 44, "Segment pieces after 25 houses, a frame, back to 20 and a frame")
	expect_eq(_of_model(streets, CROSSING_MODEL).size(), 15, "Crossing pieces after 25 houses, a frame, back to 20 and a frame")
	var wanted := _expected(_first_cells(20))
	_expect_places(_of_model(streets, SEGMENT_MODEL), wanted.segments, "segment", "after going back to 20 houses")
	_expect_places(_of_model(streets, CROSSING_MODEL), wanted.crossings, "crossing", "after going back to 20 houses")
	var replaced: Array[String] = []
	for key: String in before:
		if at25.has(key) and back.has(key):
			if at25[key] != before[key] or back[key] != before[key]:
				replaced.append(key)
		else:
			replaced.append("%s (missing at 25 or after going back)" % key)
	expect(replaced.is_empty(), "These pieces stayed throughout but are not the same node (instance id) as at launch: %s" % ", ".join(PackedStringArray(replaced)))


# --- AC-8: no collision -----------------------------------------------------------------------------------

func AC8_no_CollisionObject3D_anywhere_under_Streets() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	expect(not _live(streets).is_empty(), "Setup: %Streets has no child right after _Ready.")
	for node in streets.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Streets is a %s: streets have no collision." % [streets.get_path_to(node), node.get_class()])


# --- AC-9 / A4 / Assets needed: crossings cover the segment ends under them (no flicker) --------------

## Where a segment end runs 3.5 m under a crossing, every point of the segment there lies under the crossing's top faces
## (the crossing covers it), and the crossing's lowest upward-facing face is at least 1 mm above the segment's highest
## point inside the crossing's 7 x 7 m (the curb lines, 0.026 m in the approved models, under an asphalt top of 0.029).
func AC9_A4_every_crossing_top_face_lies_at_least_1_mm_above_every_segment_end_that_runs_under_it() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var segments := _of_model(streets, SEGMENT_MODEL)
	var crossings := _of_model(streets, CROSSING_MODEL)
	if segments.is_empty() or crossings.is_empty():
		problem("Setup: %%Streets has %d segment and %d crossing pieces right after _Ready." % [segments.size(), crossings.size()])
		return
	var segment_points := {}
	for piece in segments:
		segment_points[piece] = _vertices_under(piece)
	var ends_seen := 0
	for crossing in crossings:
		var centre := Vector2(crossing.global_position.x, crossing.global_position.z)
		var triangles := _triangles_under(crossing)
		var lowest_top := INF
		for triangle: PackedVector3Array in triangles:
			var normal := (triangle[1] - triangle[0]).cross(triangle[2] - triangle[0])
			if normal.length() > 0.0 and absf(normal.normalized().y) > 0.5:
				# An upward face (either winding): only faces at the top count, not the bottom at y = 0.
				var low := minf(triangle[0].y, minf(triangle[1].y, triangle[2].y))
				if low > HEIGHT:
					lowest_top = minf(lowest_top, low)
		if lowest_top == INF:
			problem("The crossing piece at %s has no top face." % _v(crossing.global_position))
			continue
		for segment in segments:
			var inside: Array[Vector3] = []
			for point: Vector3 in segment_points[segment]:
				if absf(point.x - centre.x) < STREET_WIDTH / 2.0 - 0.01 and absf(point.z - centre.y) < STREET_WIDTH / 2.0 - 0.01:
					inside.append(point)
			if inside.is_empty():
				continue
			ends_seen += 1
			var highest := -INF
			var uncovered := 0
			for point in inside:
				highest = maxf(highest, point.y)
				if not _covered(triangles, Vector2(point.x, point.z)):
					uncovered += 1
			expect(lowest_top >= highest + COVER - 0.00001, "The crossing at %s has a top face at y = %.4f, less than 1 mm above the segment at %s that runs under it (its highest point there is at y = %.4f): they may flicker." % [_v(crossing.global_position), lowest_top, _v(segment.global_position), highest])
			expect(uncovered == 0, "%d points of the segment at %s inside the crossing at %s lie under no face of the crossing." % [uncovered, _v(segment.global_position), _v(crossing.global_position)])
	# The starting city has 15 crossings; each has at least one street end under it.
	expect(ends_seen >= crossings.size(), "Only %d segment ends were found under the %d crossings: every crossing has at least one segment end running under it." % [ends_seen, crossings.size()])


# --- The expected streets (spec 053 B1 to B5) ----------------------------------------------------------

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


func _is_street_line(c: int) -> bool:
	return c % 2 == 0 and c >= -HALF and c <= HALF


## {"segments": {key: Vector2 midpoint}, "crossings": {key: Vector2 corner point}} of the blocks of `taken`.
func _expected(taken: Array[Vector2i]) -> Dictionary:
	var blocks := {}
	for cell in taken:
		blocks[Vector2i(floori(cell.x / 2.0), floori(cell.y / 2.0))] = true
	var segments := {}
	var crossings := {}
	for block: Vector2i in blocks:
		for x in [2 * block.x, 2 * block.x + 1]:
			for z in [2 * block.y, 2 * block.y + 1]:
				if absi(x) > HALF or absi(z) > HALF:
					continue
				for c in [x, x + 1]:
					if _is_street_line(c):
						var middle := Vector2(CELL * c - 10.0, CELL * z)
						segments[_key(middle)] = middle
						for corner in [Vector2i(c, z), Vector2i(c, z + 1)]:
							if _is_street_line(corner.y):
								var point := _corner_point(corner)
								crossings[_key(point)] = point
				for c in [z, z + 1]:
					if _is_street_line(c):
						var middle := Vector2(CELL * x, CELL * c - 10.0)
						segments[_key(middle)] = middle
						for corner in [Vector2i(x, c), Vector2i(x + 1, c)]:
							if _is_street_line(corner.x):
								var point := _corner_point(corner)
								crossings[_key(point)] = point
	return {"segments": segments, "crossings": crossings}


func _corner_point(corner: Vector2i) -> Vector2:
	return Vector2(CELL * corner.x - 10.0, CELL * corner.y - 10.0)


func _key(at: Vector2) -> String:
	return "(%d, %d)" % [roundi(at.x), roundi(at.y)]


func _on_multiple_of_cell(value: float) -> bool:
	var steps := value / CELL
	return absf(steps - roundf(steps)) * CELL <= DISTANCE


# --- Reading %Streets -------------------------------------------------------------------------------------

## The live children of %Streets that are instances of `model`.
func _of_model(streets: Node, model: String) -> Array[Node3D]:
	var found: Array[Node3D] = []
	for child in _live(streets):
		if child is Node3D and child.scene_file_path == model:
			found.append(child)
	return found


func _piece_at(streets: Node, model: String, at: Vector2) -> Node3D:
	for piece in _of_model(streets, model):
		if Vector2(piece.global_position.x, piece.global_position.z).distance_to(at) <= DISTANCE:
			return piece
	return null


## Every piece of `pieces` stands exactly on one of `wanted`, each place once.
func _expect_places(pieces: Array[Node3D], wanted: Dictionary, kind: String, when: String) -> void:
	var seen := {}
	var extra: Array[String] = []
	var doubled: Array[String] = []
	for piece in pieces:
		var at := Vector2(piece.global_position.x, piece.global_position.z)
		var key := _key(at)
		if not wanted.has(key) or (wanted[key] as Vector2).distance_to(at) > DISTANCE:
			extra.append(_v(piece.global_position))
			continue
		if seen.has(key):
			doubled.append(key)
		seen[key] = true
	var missing: Array[String] = []
	for key: String in wanted:
		if not seen.has(key):
			missing.append(key)
	expect(missing.is_empty(), "%s, %%Streets has no %s piece at: %s" % [when, kind, ", ".join(PackedStringArray(missing))])
	expect(extra.is_empty(), "%s, %%Streets has %s pieces where no %s is: %s" % [when, kind, kind, ", ".join(PackedStringArray(extra))])
	expect(doubled.is_empty(), "%s, two %s pieces stand at the same place: %s" % [when, kind, ", ".join(PackedStringArray(doubled))])


## Every live piece keyed by model and place, with its instance id.
func _ids(streets: Node) -> Dictionary:
	var ids := {}
	for child in _live(streets):
		if child is Node3D:
			var at := (child as Node3D).global_position
			ids["%s at %s" % [child.scene_file_path.get_file(), _key(Vector2(at.x, at.z))]] = child.get_instance_id()
	return ids


## The yaw of a piece about Y, in degrees, -180 to 180.
func _yaw(piece: Node3D) -> float:
	var x_axis := piece.global_transform.basis.x
	return rad_to_deg(atan2(-x_axis.z, x_axis.x))


func _angle_near(actual: float, wanted: float) -> bool:
	return absf(wrapf(actual - wanted, -180.0, 180.0)) <= ANGLE


## The world-space box of every mesh under a piece (the piece itself included).
func _box(piece: Node) -> AABB:
	var box := AABB()
	var first := true
	for mesh_instance in _meshes_under(piece):
		var part := mesh_instance.global_transform * mesh_instance.get_aabb()
		box = part if first else box.merge(part)
		first = false
	return box


func _has_mesh(piece: Node) -> bool:
	return not _meshes_under(piece).is_empty()


func _meshes_under(node: Node) -> Array[MeshInstance3D]:
	var found: Array[MeshInstance3D] = []
	if node is MeshInstance3D and (node as MeshInstance3D).mesh != null:
		found.append(node)
	for child in node.find_children("*", "MeshInstance3D", true, false):
		if not child.is_queued_for_deletion() and (child as MeshInstance3D).mesh != null:
			found.append(child)
	return found


## The meshes a model's scene gives its nodes, the way the import gives them (read from the scene's state, without
## making an instance).
func _meshes_of_model(path: String) -> Array:
	var meshes := []
	if not ResourceLoader.exists(path):
		problem("%s does not exist (or is not imported)." % path)
		return meshes
	var scene := load(path) as PackedScene
	if scene == null:
		problem("%s is not a scene." % path)
		return meshes
	var state := scene.get_state()
	for node in state.get_node_count():
		for property in state.get_node_property_count(node):
			if state.get_node_property_name(node, property) == &"mesh" and state.get_node_property_value(node, property) is Mesh:
				meshes.append(state.get_node_property_value(node, property))
	if meshes.is_empty():
		problem("%s holds no mesh." % path)
	return meshes


func _materials_of(mesh_instance: MeshInstance3D) -> Array[Material]:
	var materials: Array[Material] = []
	if mesh_instance.material_override != null:
		materials.append(mesh_instance.material_override)
	for surface in mesh_instance.mesh.get_surface_count():
		var material := mesh_instance.get_active_material(surface)
		if material != null:
			materials.append(material)
	return materials


## Every vertex of every mesh under a piece, in world space.
func _vertices_under(piece: Node) -> Array[Vector3]:
	var points: Array[Vector3] = []
	for mesh_instance in _meshes_under(piece):
		var transform := mesh_instance.global_transform
		for surface in mesh_instance.mesh.get_surface_count():
			var arrays := mesh_instance.mesh.surface_get_arrays(surface)
			for vertex: Vector3 in arrays[Mesh.ARRAY_VERTEX]:
				points.append(transform * vertex)
	return points


## Every triangle of every mesh under a piece, in world space.
func _triangles_under(piece: Node) -> Array[PackedVector3Array]:
	var triangles: Array[PackedVector3Array] = []
	for mesh_instance in _meshes_under(piece):
		var transform := mesh_instance.global_transform
		for surface in mesh_instance.mesh.get_surface_count():
			if mesh_instance.mesh is ArrayMesh and (mesh_instance.mesh as ArrayMesh).surface_get_primitive_type(surface) != Mesh.PRIMITIVE_TRIANGLES:
				continue
			var arrays := mesh_instance.mesh.surface_get_arrays(surface)
			var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
			var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX] if arrays[Mesh.ARRAY_INDEX] != null else PackedInt32Array()
			if indices.is_empty():
				for i in range(0, vertices.size() - 2, 3):
					triangles.append(PackedVector3Array([transform * vertices[i], transform * vertices[i + 1], transform * vertices[i + 2]]))
			else:
				for i in range(0, indices.size() - 2, 3):
					triangles.append(PackedVector3Array([transform * vertices[indices[i]], transform * vertices[indices[i + 1]], transform * vertices[indices[i + 2]]]))
	return triangles


## True when a vertical line through `at` meets one of `triangles` (seen from above, within 1 mm of its edge).
func _covered(triangles: Array[PackedVector3Array], at: Vector2) -> bool:
	for triangle in triangles:
		var a := Vector2(triangle[0].x, triangle[0].z)
		var b := Vector2(triangle[1].x, triangle[1].z)
		var c := Vector2(triangle[2].x, triangle[2].z)
		if at.x < minf(a.x, minf(b.x, c.x)) - 0.001 or at.x > maxf(a.x, maxf(b.x, c.x)) + 0.001:
			continue
		if at.y < minf(a.y, minf(b.y, c.y)) - 0.001 or at.y > maxf(a.y, maxf(b.y, c.y)) + 0.001:
			continue
		var area := (b - a).cross(c - a)
		if absf(area) < 0.0000001:
			continue
		var u := (b - at).cross(c - at) / area
		var v := (c - at).cross(a - at) / area
		var w := 1.0 - u - v
		if u >= -0.0005 and v >= -0.0005 and w >= -0.0005:
			return true
	return false


func _show_places(pieces: Array[Node3D]) -> String:
	if pieces.is_empty():
		return "none"
	var places: Array[String] = []
	for piece in pieces:
		places.append(_v(piece.global_position))
	places.sort()
	return ", ".join(PackedStringArray(places))


func _near(a: float, b: float) -> bool:
	return absf(a - b) <= DISTANCE


func _expect_near(actual: float, expected: float, tolerance: float, what: String) -> void:
	if absf(actual - expected) > tolerance:
		problem("%s: expected %.3f (within %s), got %.3f." % [what, expected, tolerance, actual])


func _v(v: Vector3) -> String:
	return "(%.2f, %.2f, %.2f)" % [v.x, v.y, v.z]


# --- The stage ----------------------------------------------------------------------------------------------

func _open() -> Node3D:
	return open_city_stage()


func _unique(stage: Node, node_name: String) -> Node:
	if stage == null:
		return null
	var node := stage.get_node_or_null("%" + node_name)
	if node == null:
		problem("The City stage has no node with the scene-unique name %s." % node_name)
	return node


func _streets(stage: Node) -> Node3D:
	var node := _unique(stage, "Streets")
	if node != null and not node is Node3D:
		problem("%%Streets is a %s, not a Node3D." % node.get_class())
		return null
	return node as Node3D


## "A frame": _process on the stage root. False, with the problem reported, when it has none.
func _frame(stage: Node, seconds: float) -> bool:
	if stage == null:
		return false
	if not stage.has_method("_process"):
		problem("The City stage's root has no _process: it does no per-frame work.")
		return false
	stage.call("_process", seconds)
	return true


## The children of a node that are not queued to be freed.
func _live(parent: Node) -> Array[Node]:
	var children: Array[Node] = []
	if parent == null:
		return children
	for child in parent.get_children():
		if not child.is_queued_for_deletion():
			children.append(child)
	return children
