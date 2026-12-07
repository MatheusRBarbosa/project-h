extends "res://tests/godot/spec034_district_overlay.gd"
## Spec 039 AC-26 (spec 034 B3) - the colour of a district allowing offices only, on the City stage: after the Run of
## Administration.create_district("Negocios", 6, -2, 9, 2, ZoneType.OFFICE), within one frame, %DistrictOverlay shows
## Negocios' tint and its four border strips in teal #3FB6A8 (tint at opacity 0.2, border at 0.7, as spec 034 B1 and B2
## give). The DistrictLayout.TintColour part of AC-26 is in World/OfficePlacementTests.cs.
##
## This script extends spec 034's checks for their overlay helpers (_run_then_frame, _overlay, _tint_of, _strips_of,
## _expect_tint, _expect_material, _expect_border_layout) and reads the overlay the way they do. Like them, it runs only
## its own checks (`_run_all` below).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec039_district_colour.gd

const OFFICE_COLOUR := "#3FB6A8"

## A1: Negocios (6, -2, 9, 2) covers X 110 to 190 and Z -50 to 50.
const NEGOCIOS_AREA := Rect2(110, -50, 80, 100)

const NEGOCIOS := "import Administration\nAdministration.create_district(\"Negocios\", 6, -2, 9, 2, ZoneType.OFFICE)"

const COLOUR_CHECKS: Array[String] = [
	"AC26_within_one_frame_Negocios_shows_a_tint_80_by_100_m_centred_at_150_0_01_0_colour_3FB6A8_at_opacity_0_2",
	"AC26_within_one_frame_Negocios_shows_four_border_strips_colour_3FB6A8_at_opacity_0_7",
]


func _run_all() -> void:
	await process_frame
	for check in COLOUR_CHECKS:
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


func AC26_within_one_frame_Negocios_shows_a_tint_80_by_100_m_centred_at_150_0_01_0_colour_3FB6A8_at_opacity_0_2() -> void:
	var stage := _open()
	if not _run_then_frame(stage, NEGOCIOS, [] as Array[String], "create_district(\"Negocios\", 6, -2, 9, 2, ZoneType.OFFICE)"):
		return
	var overlay := _overlay(stage)
	if overlay == null:
		return
	var tint := _tint_of(overlay, NEGOCIOS_AREA, "Negocios")
	if tint == null:
		return
	_expect_tint(tint, NEGOCIOS_AREA, OFFICE_COLOUR, "Negocios' tint")


func AC26_within_one_frame_Negocios_shows_four_border_strips_colour_3FB6A8_at_opacity_0_7() -> void:
	var stage := _open()
	if not _run_then_frame(stage, NEGOCIOS, [] as Array[String], "create_district(\"Negocios\", 6, -2, 9, 2, ZoneType.OFFICE)"):
		return
	var overlay := _overlay(stage)
	if overlay == null:
		return
	_expect_border_layout(overlay, NEGOCIOS_AREA, "Negocios")
	for strip: MeshInstance3D in _strips_of(overlay, NEGOCIOS_AREA):
		_expect_material(strip, OFFICE_COLOUR, BORDER_OPACITY, "Negocios' strip at %s" % _v(_box_of(strip).get_center()))
