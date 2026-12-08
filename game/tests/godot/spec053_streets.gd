extends "res://tests/godot/checks.gd"
## Spec 053 - Streets: 20 m cells, and grey streets framing every 2 x 2 block that holds a building. The City-stage
## criteria AC-11 to AC-14 and AC-16 (E1 to E3). The Scripting criteria are in World/StreetsTests.cs.
##
## As the spec says:
## - every check builds its own copy of CityStage.tscn (open_city_stage); "a frame" is calling _process(1/60) on the
##   stage root, "in the remote inspector" is setting the property on %City;
## - "20 houses" are the first 20 cells of the fill order, the 21st to 25th buildings go on (1, 2), (-2, -2), (2, -2),
##   (-2, 2), (2, 2);
## - grid corner (x, z) is the point (20x - 10, 0, 20z - 10); the centre of cell (X, Z) is (20X, 0, 20Z);
## - positions are compared within 0.01 m.
## - spec 066 V1, V2: a house is the variant of the cell it stands on (look_model in checks.gd), so _house_at looks for it.
##
## How %Streets is read: every child of %Streets is one piece, a Node3D (E1: "one flat strip per segment" and
## "one 7 x 7 m square per crossing"; AC-12: "the strips that stayed are the same nodes"). A piece's place and size are
## its "box", the world-space bounding box of every mesh under it (spec 062): a strip is 20 x 7 m (20 m along its
## segment), a square 7 x 7 m, sizes within 0.05 m (spec 062's tolerance).
##
## Spec 062 B2 replaces the look parts of AC-11 and AC-12 (grey plane meshes centred at y = 0.02, colour #9C9C96): the
## pieces are now instances of the street models, standing at y = 0 with their top at most 0.035, and no piece is drawn
## in an untextured #9C9C96. Those two checks are restated here to spec 062's AC-5 and AC-6; the counts, X and Z
## positions, sizes on the ground and node reuse are unchanged. Spec 062's own checks are in spec062_street_look.gd.
## The expected streets are worked out here from B1 to B5, written from the spec (the 027 checks do the same with the
## fill order), so these checks do not use CityStreets.
##
## Spec 064 (Construction site) B1, B5: a building placed after launch first shows a construction site for 4 s of real
## time, then its model. AC13's Run of Housing.expand() now expects a site at (20, 0, 40) when the Run returns, and the
## house there once 4 s of real frames have passed (_process on the stage, then %ClockBar.Advance, as every frame does).
## Spec 064's own checks are in spec064_construction_site.gd.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec053_streets.gd

const CELL := 20.0
const GRID_SIZE := 41
const HALF := 20
const METRES := 0.01
const ONE_FRAME := 1.0 / 60.0
const STREET_WIDTH := 7.0
## Spec 062 AC-5: every piece's top is at most this high (it was 0.02 under spec 053).
const STREET_TOP_LIMIT := 0.035
## Spec 053's grey, which spec 062 replaces (AC-6: no piece is drawn in it any more).
const OLD_STREET_COLOUR := "#9C9C96"
## Sizes on the ground are read within spec 062's 0.05 m (model boxes, not exact planes).
const SIZE := 0.05

const HOUSE := "res://assets/models/buildings/building_house_small.glb"
## Spec 064 B1: what stands on a new building's cell for its first 4 s of real time.
const SITE := "res://assets/models/effects/site_construction.glb"

## A point of the window over the city, left of the editor window (spec 027's CITY_POINT).
const CITY_POINT := Vector2(40, 324)


# --- AC-11: the streets of the starting city (E1, E2) -----------------------------------------------

func AC11_by_the_first_frame_Streets_holds_exactly_44_strips_and_15_squares_and_nothing_else() -> void:
	var stage := _open()
	var pieces := _pieces(stage)
	if pieces.is_empty():
		return
	_expect_counts(pieces, 44, 15, "right after _Ready (by the first frame)")


## E1, E2: every strip and square of the starting city is where B4 and B5 put it: the 44 segments and 15 crossings of
## the 20 houses' cells.
func AC11_E1_the_strips_and_squares_are_those_of_the_20_houses_blocks() -> void:
	var stage := _open()
	var pieces := _pieces(stage)
	if pieces.is_empty():
		return
	_expect_streets_of(pieces, _first_cells(20), "right after _Ready")


## Restated by spec 062 B2 / AC-5: was "flat, top at y = 0.02"; now bottom at y = 0 (within 0.005), top at most 0.035.
func AC11_every_piece_lies_on_the_ground_with_its_top_at_most_0_035() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var children := _live(streets)
	expect(not children.is_empty(), "%Streets has no child right after _Ready.")
	for child in children:
		if _meshes_under(child).is_empty():
			continue # reported by the count check
		var box := _box(child)
		expect(absf(box.position.y) <= 0.005, "%s has its bottom at y = %.4f; expected 0 (spec 062 AC-5)." % [child.name, box.position.y])
		expect(box.end.y <= STREET_TOP_LIMIT, "%s has its top at y = %.4f; at most 0.035 (spec 062 AC-5)." % [child.name, box.end.y])


## "One strip is centred at (0, 0.02, -10), 20 m along X and 7 m along Z (segment (0, 0)-(1, 0))." The height is spec
## 062's (AC-3, AC-5); X, Z and size are read here.
func AC11_the_strip_of_segment_0_0_to_1_0_is_centred_on_0_minus_10_and_is_20_by_7() -> void:
	var stage := _open()
	var pieces := _pieces(stage)
	if pieces.is_empty():
		return
	var key := _strip_key(Vector2(0, -10), true)
	expect(pieces.strips.has(key), "%%Streets has no strip centred on (0, -10) lying along X, 20 x 7 m. Strips: %s" % _show_keys(pieces.strips))


## "One square is centred at (-10, 0.02, -10), 7 x 7 m." The height is spec 062's (AC-4, AC-5).
func AC11_the_square_of_corner_0_0_is_centred_on_minus_10_minus_10_and_is_7_by_7() -> void:
	var stage := _open()
	var pieces := _pieces(stage)
	if pieces.is_empty():
		return
	var key := _square_key(Vector2(-10, -10))
	expect(pieces.squares.has(key), "%%Streets has no 7 x 7 m square centred on (-10, -10). Squares: %s" % _show_keys(pieces.squares))


## Restated by spec 062 B2 / A1 / AC-6: was "the colour of every piece is #9C9C96"; now no mesh under %Streets is a
## PlaneMesh or drawn in an untextured #9C9C96 material (the colours are the street models' own).
func AC11_no_piece_is_a_grey_plane_any_more() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	var children := _live(streets)
	expect(not children.is_empty(), "%Streets has no child right after _Ready.")
	var grey := Color.html(OLD_STREET_COLOUR)
	for mesh_instance in _meshes_under(streets):
		var where := streets.get_path_to(mesh_instance)
		if mesh_instance.mesh is PlaneMesh:
			problem("%s is a PlaneMesh; spec 062 draws the streets from the street models." % where)
		for surface in mesh_instance.mesh.get_surface_count():
			var material := mesh_instance.get_active_material(surface) as BaseMaterial3D
			if material != null and material.albedo_texture == null and _same_colour(material.albedo_color, grey):
				problem("%s is drawn in an untextured %s material (spec 062 AC-6)." % [where, OLD_STREET_COLOUR])


## E1: "No collision, no reaction to the mouse."
func AC11_E1_streets_have_no_collision() -> void:
	var streets := _streets(_open())
	if streets == null:
		return
	expect(not _live(streets).is_empty(), "Setup: %Streets has no child right after _Ready.")
	for node in streets.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Streets is a %s: streets have no collision." % [streets.get_path_to(node), node.get_class()])


# --- AC-12: streets follow the buildings within a frame (E2) ----------------------------------------

func AC12_25_houses_give_48_strips_and_16_squares_within_one_frame_with_a_square_at_70_70() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return
	city.set("HousingBuildingCount", 25)
	if not _frame(stage, ONE_FRAME):
		return
	var pieces := _pieces(stage)
	if pieces.is_empty():
		return
	_expect_counts(pieces, 48, 16, "after HousingBuildingCount = 25 and one frame")
	expect(pieces.squares.has(_square_key(Vector2(70, 70))), "After HousingBuildingCount = 25 and one frame, %%Streets has no square at (70, 0.02, 70). Squares: %s" % _show_keys(pieces.squares))
	_expect_streets_of(pieces, _first_cells(25), "after HousingBuildingCount = 25 and one frame")


func AC12_back_to_20_houses_gives_44_strips_and_15_squares_within_one_frame() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return
	city.set("HousingBuildingCount", 25)
	_frame(stage, ONE_FRAME)
	city.set("HousingBuildingCount", 20)
	if not _frame(stage, ONE_FRAME):
		return
	var pieces := _pieces(stage)
	if pieces.is_empty():
		return
	_expect_counts(pieces, 44, 15, "after HousingBuildingCount = 25, a frame, back to 20 and a frame")
	_expect_streets_of(pieces, _first_cells(20), "after going back to 20 houses")


## "Back to 20 ... the strips that stayed are the same nodes", and E2: "A segment or crossing that stays keeps its node",
## both ways.
func AC12_the_strips_and_squares_that_stay_keep_their_nodes() -> void:
	var stage := _open()
	var city := _unique(stage, "City")
	if city == null:
		return
	var at20 := _pieces(stage)
	if at20.is_empty():
		return
	city.set("HousingBuildingCount", 25)
	_frame(stage, ONE_FRAME)
	var at25 := _pieces(stage)
	if at25.is_empty():
		return
	_expect_same_nodes(at20, at25, "from 20 to 25 houses")
	city.set("HousingBuildingCount", 20)
	_frame(stage, ONE_FRAME)
	var back := _pieces(stage)
	if back.is_empty():
		return
	_expect_same_nodes(back, at25, "from 25 back to 20 houses")


## E2: "after every clock tick": a Run of Housing.contract() removes the house on (-1, 2), the only building of block
## (-1, 1), and its streets go by the time %ClockBar.Advance returns, with no frame: 40 strips and 14 squares; the four
## segments (-2, 2)-(-2, 3), (-2, 3)-(-2, 4), (-2, 4)-(-1, 4), (-1, 4)-(0, 4) and the crossing (-2, 4) go.
func AC12_E2_a_block_emptied_by_contract_loses_its_streets_by_the_time_the_clock_step_returns() -> void:
	var stage := _open()
	var editor := _editor(stage)
	if editor == null:
		return
	var before := _pieces(stage)
	if before.is_empty():
		return
	run_once(editor, "import Housing\nHousing.contract()")
	var city := _unique(stage, "City")
	if city != null and city.get("HousingBuildingCount") != 19:
		problem("Setup: after a Run of Housing.contract(), HousingBuildingCount is %s, not 19." % city.get("HousingBuildingCount"))
		return
	var pieces := _pieces(stage)
	if pieces.is_empty():
		return
	_expect_counts(pieces, 40, 14, "after a Run of Housing.contract(), with no frame")
	_expect_streets_of(pieces, _first_cells(19), "after a Run of Housing.contract()")
	_expect_same_nodes(pieces, before, "after a Run of Housing.contract()")


# --- AC-13: buildings on 20 m cells ----------------------------------------------------------------

func AC13_with_the_starting_city_the_house_of_cell_minus_1_2_is_at_minus_20_0_40_and_that_of_2_1_at_40_0_20() -> void:
	var stage := _open()
	var buildings := _unique(stage, "Buildings")
	if buildings == null:
		return
	for wanted: Vector3 in [Vector3(-20, 0, 40), Vector3(40, 0, 20)]:
		expect(_house_at(buildings, wanted) != null, "%%Buildings has no house at %s right after _Ready." % _v(wanted))


## Every one of the 20 starting houses stands on the centre of its cell, (20X, 0, 20Z).
func AC13_A1_every_starting_house_stands_at_20X_0_20Z() -> void:
	var stage := _open()
	var buildings := _unique(stage, "Buildings")
	if buildings == null:
		return
	expect_eq(_live(buildings).size(), 20, "Children of %Buildings right after _Ready")
	for cell in _first_cells(20):
		var wanted := Vector3(cell.x * CELL, 0, cell.y * CELL)
		expect(_house_at(buildings, wanted) != null, "%%Buildings has no house at %s, the centre of cell (%d, %d)." % [_v(wanted), cell.x, cell.y])


func AC13_after_a_Run_of_Housing_expand_the_new_house_is_at_20_0_40() -> void:
	var stage := _open()
	var editor := _editor(stage)
	var buildings := _unique(stage, "Buildings")
	if editor == null or buildings == null:
		return
	if _house_at(buildings, Vector3(20, 0, 40)) != null:
		problem("Setup: a house already stands at (20, 0, 40) before the Run.")
		return
	run_once(editor, "import Housing\nHousing.expand()")
	expect_eq(_live(buildings).size(), 21, "Children of %Buildings after a Run of Housing.expand()")
	# Spec 064: a site first, the house 4 s later.
	expect(_model_at(buildings, SITE, Vector3(20, 0, 40)) != null, "Right after a Run of Housing.expand(), no construction site stands at (20, 0, 40), cell (1, 2).")
	for _i in 16:  # 4 s in frames of 0.25 s
		_frame(stage, 0.25)
		advance_clock(stage, 0.25)
	expect_eq(_live(buildings).size(), 21, "Children of %Buildings 4 s after a Run of Housing.expand()")
	expect(_house_at(buildings, Vector3(20, 0, 40)) != null, "4 s after a Run of Housing.expand(), no house stands at (20, 0, 40), cell (1, 2).")


# --- AC-14: ground and camera ------------------------------------------------------------------------

func AC14_the_ground_covers_minus_430_to_430_on_X_and_Z() -> void:
	var ground := _unique(_open(), "Ground") as MeshInstance3D
	if ground == null:
		return
	if ground.mesh == null:
		problem("%Ground has no mesh.")
		return
	var box := ground.global_transform * ground.get_aabb()
	expect(box.position.x <= -430.0 + METRES and box.end.x >= 430.0 - METRES, "%%Ground spans %.2f to %.2f on X; it must cover -430 to 430." % [box.position.x, box.end.x])
	expect(box.position.z <= -430.0 + METRES and box.end.z >= 430.0 - METRES, "%%Ground spans %.2f to %.2f on Z; it must cover -430 to 430." % [box.position.z, box.end.z])
	expect(absf(box.end.y) <= METRES, "%%Ground's top is at y = %.3f; expected 0 within 0.01." % box.end.y)


## "with border lines at +-10, +-30 ... +-410". The lines are drawn by the ground's shader (spec 027 W4), which puts one
## line on every cell border, half a cell from every cell centre, up to the grid's half extent: so its `cell_size` must
## be 20 and its `half_extent` 410. Read from the material's parameter, else the default written in the shader's code.
func AC14_the_ground_lines_lie_on_every_cell_border_from_minus_410_to_410() -> void:
	var ground := _unique(_open(), "Ground") as MeshInstance3D
	if ground == null:
		return
	var material := ground.material_override as ShaderMaterial
	if material == null and ground.mesh != null:
		material = ground.mesh.surface_get_material(0) as ShaderMaterial
	if material == null or material.shader == null:
		problem("%Ground has no ShaderMaterial with a shader: its cell lines cannot be read.")
		return
	for row: Array in [["cell_size", 20.0], ["half_extent", 410.0]]:
		var value: Variant = material.get_shader_parameter(row[0])
		if value == null:
			# The default written in the shader's code (the headless renderer does not report defaults).
			var pattern := RegEx.create_from_string("uniform\\s+float\\s+%s\\s*(:[^=;]*)?=\\s*([-0-9.]+)" % row[0])
			var found := pattern.search(material.shader.code)
			if found != null:
				value = found.get_string(2).to_float()
		if value == null:
			problem("%%Ground's shader has no parameter %s." % row[0])
			continue
		expect(absf(float(value) - row[1]) <= METRES, "%%Ground's shader parameter %s is %s; expected %s (lines at +-10, +-30 ... +-410)." % [row[0], value, row[1]])


func AC14_the_camera_starts_at_focus_0_0_yaw_45_pitch_50_distance_170() -> void:
	var camera := _camera(_open())
	if camera == null:
		return
	var state := _rig_of(camera)
	_expect_near(state.x, 0.0, METRES, "Focus X at launch")
	_expect_near(state.z, 0.0, METRES, "Focus Z at launch")
	_expect_near(state.yaw, 45.0, 0.01, "Yaw at launch")
	_expect_near(state.pitch, 50.0, 0.01, "Pitch at launch")
	_expect_near(state.distance, 170.0, METRES, "Distance at launch")


func AC14_zooming_out_stops_at_700() -> void:
	var stage := _open()
	var camera := _camera(stage)
	if camera == null:
		return
	for _step in 20:
		_wheel(CITY_POINT, false)
		_frame(stage, ONE_FRAME)
	_expect_near(_rig_of(camera).distance, 700.0, METRES, "Distance after 20 wheel steps down over the city at %s" % CITY_POINT)


# --- AC-16: no streets in the sandbox (E3) --------------------------------------------------------

func AC16_the_sandbox_has_no_Streets_node() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	expect(sandbox.get_node_or_null("%Streets") == null, "The sandbox has a node with the scene-unique name Streets.")
	for node in sandbox.find_children("Streets", "", true, false):
		problem("The sandbox has a node named Streets (%s)." % sandbox.get_path_to(node))


# --- The expected streets, from B1 to B5 ------------------------------------------------------------

## G2 of spec 026: the cells of the 41 x 41 grid, nearest the centre first (X^2 + Z^2, then Z, then X).
func _fill_order() -> Array[Vector2i]:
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
	return cells


func _first_cells(count: int) -> Array[Vector2i]:
	return _fill_order().slice(0, count)


## B1: a line carries streets when its corner coordinate is even (lines 21 and beyond never do).
func _is_street_line(c: int) -> bool:
	return c % 2 == 0 and c >= -HALF and c <= HALF


## B2: the block of a cell, floor(X / 2), floor(Z / 2).
func _block_of(cell: Vector2i) -> Vector2i:
	return Vector2i(floori(cell.x / 2.0), floori(cell.y / 2.0))


## B4, B5: the strip keys and square keys of the streets of `taken`, as a Dictionary {"strips": {key: true}, "squares": ...}.
func _expected(taken: Array[Vector2i]) -> Dictionary:
	var blocks := {}
	for cell in taken:
		blocks[_block_of(cell)] = true
	var strips := {}
	var crossings := {}
	for block: Vector2i in blocks:
		for x in [2 * block.x, 2 * block.x + 1]:
			for z in [2 * block.y, 2 * block.y + 1]:
				if absi(x) > HALF or absi(z) > HALF:
					continue
				# Edges on the lines x = x and x = x + 1, from corner (c, z) to (c, z + 1): along Z.
				for c in [x, x + 1]:
					if _is_street_line(c):
						strips[_strip_key(Vector2(CELL * c - 10.0, CELL * z), false)] = true
						for corner in [Vector2i(c, z), Vector2i(c, z + 1)]:
							if _is_street_line(corner.y):
								crossings[_square_key(_corner_point(corner))] = true
				# Edges on the lines z = z and z = z + 1, from corner (x, c) to (x + 1, c): along X.
				for c in [z, z + 1]:
					if _is_street_line(c):
						strips[_strip_key(Vector2(CELL * x, CELL * c - 10.0), true)] = true
						for corner in [Vector2i(x, c), Vector2i(x + 1, c)]:
							if _is_street_line(corner.x):
								crossings[_square_key(_corner_point(corner))] = true
	return {"strips": strips, "squares": crossings}


func _corner_point(corner: Vector2i) -> Vector2:
	return Vector2(CELL * corner.x - 10.0, CELL * corner.y - 10.0)


func _strip_key(centre: Vector2, along_x: bool) -> String:
	return "strip %s at (%d, %d)" % ["along X" if along_x else "along Z", roundi(centre.x), roundi(centre.y)]


func _square_key(centre: Vector2) -> String:
	return "square at (%d, %d)" % [roundi(centre.x), roundi(centre.y)]


# --- Reading %Streets ---------------------------------------------------------------------------------

## The pieces of %Streets: {"strips": {key: node}, "squares": {key: node}, "others": [text]}. Empty, with the problem
## reported, when the stage has no %Streets.
func _pieces(stage: Node) -> Dictionary:
	var streets := _streets(stage)
	if streets == null:
		return {}
	var strips := {}
	var squares := {}
	var others: Array[String] = []
	for child in _live(streets):
		if not child is Node3D or _meshes_under(child).is_empty():
			others.append("%s (a %s with no mesh under it)" % [child.name, child.get_class()])
			continue
		var box := _box(child)
		var centre := Vector2(box.get_center().x, box.get_center().z)
		var on_metre := absf(centre.x - roundf(centre.x)) <= SIZE and absf(centre.y - roundf(centre.y)) <= SIZE
		var key := ""
		if _near_size(box.size.x, CELL) and _near_size(box.size.z, STREET_WIDTH):
			key = _strip_key(centre, true)
		elif _near_size(box.size.x, STREET_WIDTH) and _near_size(box.size.z, CELL):
			key = _strip_key(centre, false)
		elif _near_size(box.size.x, STREET_WIDTH) and _near_size(box.size.z, STREET_WIDTH):
			key = _square_key(centre)
		if key == "" or not on_metre:
			others.append("%s (%.2f x %.2f m centred at (%.2f, %.2f))" % [child.name, box.size.x, box.size.z, centre.x, centre.y])
			continue
		var into := strips if key.begins_with("strip") else squares
		if into.has(key):
			others.append("%s (a second %s)" % [child.name, key])
			continue
		into[key] = child
	return {"strips": strips, "squares": squares, "others": others}


func _expect_counts(pieces: Dictionary, strips: int, squares: int, when: String) -> void:
	expect_eq(pieces.strips.size(), strips, "Strips (20 x 7 m) in %%Streets %s" % when)
	expect_eq(pieces.squares.size(), squares, "Squares (7 x 7 m) in %%Streets %s" % when)
	expect((pieces.others as Array).is_empty(), "%%Streets holds pieces that are neither a strip nor a square %s: %s" % [when, ", ".join(PackedStringArray(pieces.others))])


func _expect_streets_of(pieces: Dictionary, taken: Array[Vector2i], when: String) -> void:
	var wanted := _expected(taken)
	for kind in ["strips", "squares"]:
		var missing: Array[String] = []
		var extra: Array[String] = []
		for key: String in wanted[kind]:
			if not pieces[kind].has(key):
				missing.append(key)
		for key: String in pieces[kind]:
			if not wanted[kind].has(key):
				extra.append(key)
		expect(missing.is_empty(), "%s, %%Streets lacks: %s" % [when, ", ".join(PackedStringArray(missing))])
		expect(extra.is_empty(), "%s, %%Streets has pieces where no street is: %s" % [when, ", ".join(PackedStringArray(extra))])


## Every piece of `fewer` that is also in `more` (same key) is the same node.
func _expect_same_nodes(fewer: Dictionary, more: Dictionary, when: String) -> void:
	var replaced: Array[String] = []
	for kind in ["strips", "squares"]:
		for key: String in fewer[kind]:
			if more[kind].has(key) and more[kind][key] != fewer[kind][key]:
				replaced.append(key)
	expect(replaced.is_empty(), "%s, these streets stayed but are new nodes: %s" % [when, ", ".join(PackedStringArray(replaced))])


func _streets(stage: Node) -> Node3D:
	var node := _unique(stage, "Streets")
	if node != null and not node is Node3D:
		problem("%%Streets is a %s, not a Node3D." % node.get_class())
		return null
	return node as Node3D


## Spec 062: a piece's box is the world-space bounding box of every mesh under it (the piece itself included).
func _box(piece: Node) -> AABB:
	var box := AABB()
	var first := true
	for mesh_instance in _meshes_under(piece):
		var part := mesh_instance.global_transform * mesh_instance.get_aabb()
		box = part if first else box.merge(part)
		first = false
	return box


func _meshes_under(node: Node) -> Array[MeshInstance3D]:
	var found: Array[MeshInstance3D] = []
	if node is MeshInstance3D and (node as MeshInstance3D).mesh != null:
		found.append(node)
	for child in node.find_children("*", "MeshInstance3D", true, false):
		if not child.is_queued_for_deletion() and (child as MeshInstance3D).mesh != null:
			found.append(child)
	return found


func _near_size(a: float, b: float) -> bool:
	return absf(a - b) <= SIZE


func _near(a: float, b: float) -> bool:
	return absf(a - b) <= METRES


func _show_keys(pieces: Dictionary) -> String:
	var keys: Array = pieces.keys()
	keys.sort()
	return "none" if keys.is_empty() else ", ".join(PackedStringArray(keys))


# --- The stage ------------------------------------------------------------------------------------------

func _open() -> Node3D:
	_release_mouse()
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


func _camera(stage: Node) -> Camera3D:
	var node := _unique(stage, "Camera")
	if node != null and not node is Camera3D:
		problem("%%Camera is a %s, not a Camera3D." % node.get_class())
		return null
	return node as Camera3D


## "A frame": _process on the stage root. False, with the problem reported, when it has none.
func _frame(stage: Node, seconds: float) -> bool:
	if stage == null:
		return false
	if not stage.has_method("_process"):
		problem("The City stage's root has no _process: it does no per-frame work.")
		return false
	stage.call("_process", seconds)
	return true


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


func _house_at(buildings: Node, at: Vector3) -> Node3D:
	return _model_at(buildings, look_model(HOUSE, look_cell(at)), at)


func _model_at(buildings: Node, model: String, at: Vector3) -> Node3D:
	for child in _live(buildings):
		if child is Node3D and child.scene_file_path == model and (child as Node3D).global_position.distance_to(at) <= METRES:
			return child
	return null


## The rig's state as %Camera shows it (spec 027's checks): it sits at CameraPosition and looks at the focus.
func _rig_of(camera: Camera3D) -> Dictionary:
	var at := camera.global_position
	var forward := -camera.global_transform.basis.z.normalized()
	var pitch := rad_to_deg(asin(clampf(-forward.y, -1.0, 1.0)))
	var yaw := fposmod(rad_to_deg(atan2(-forward.x, -forward.z)), 360.0)
	var sine := sin(deg_to_rad(pitch))
	var distance := at.y / sine if absf(sine) > 0.000001 else INF
	var focus := at + forward * distance
	return {"x": focus.x, "z": focus.z, "yaw": yaw, "pitch": pitch, "distance": distance}


func _expect_near(actual: float, expected: float, tolerance: float, what: String) -> void:
	if absf(actual - expected) > tolerance:
		problem("%s: expected %.3f (within %s), got %.3f." % [what, expected, tolerance, actual])


func _v(v: Vector3) -> String:
	return "(%.3f, %.3f, %.3f)" % [v.x, v.y, v.z]


# --- Input, the way real input arrives (spec 027's checks) -----------------------------------------

func _send(event: InputEvent) -> void:
	Input.parse_input_event(event)
	Input.flush_buffered_events()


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


## One wheel step (a press and a release) with the mouse at `at`.
func _wheel(at: Vector2, up: bool) -> void:
	_move_mouse(at, at, 0)
	var button := MOUSE_BUTTON_WHEEL_UP if up else MOUSE_BUTTON_WHEEL_DOWN
	_mouse_button(at, button, true)
	_mouse_button(at, button, false)


func _release_mouse() -> void:
	for button in [MOUSE_BUTTON_LEFT, MOUSE_BUTTON_RIGHT, MOUSE_BUTTON_MIDDLE]:
		if Input.is_mouse_button_pressed(button):
			_mouse_button(Vector2.ZERO, button, false)
