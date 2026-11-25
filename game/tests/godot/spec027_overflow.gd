extends "res://tests/godot/checks.gd"
## Spec 027 AC-15 [Scriptable] Overflow. A run of its own, so that "with no error printed" can be judged from
## everything this run prints (the xUnit side, CityStageOverflowTests, reads it).
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec027_overflow.gd

## 41 x 41 cells (spec 026 AC-14).
const CELLS := 1681


## "Setting %City.HousingBuildingCount to 1700 and running one frame leaves exactly 1,681 children in %Buildings."
func AC15_1700_houses_and_one_frame_leave_exactly_1681_children_in_Buildings() -> void:
	var stage := open_city_stage()
	if stage == null:
		return
	var city := stage.get_node_or_null("%City")
	var buildings := stage.get_node_or_null("%Buildings")
	if city == null or buildings == null:
		problem("The City stage has no %City or no %Buildings.")
		return
	if not stage.has_method("_process"):
		problem("The City stage's root has no _process: it does no per-frame work.")
		return
	city.set("HousingBuildingCount", 1700)
	stage.call("_process", 1.0 / 60.0)
	var live := 0
	for child in buildings.get_children():
		if not child.is_queued_for_deletion():
			live += 1
	expect_eq(live, CELLS, "Children of %Buildings after HousingBuildingCount = 1700 and one frame")
