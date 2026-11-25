extends "res://tests/godot/checks.gd"
## Spec 027 AC-28 [Scriptable] The sandbox still works (S4). A run of its own, so that "loads without errors" can be
## judged from everything this run prints (the xUnit side, SandboxStillWorksTests, reads it). The other half of AC-28,
## "the existing checks of specs 011 to 025 that load it still pass", is those checks themselves.
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec027_sandbox_alone.gd


func AC28_the_sandbox_loads_with_its_City_module_boxes_editor_window_and_clock_bar() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	for node_name in ["City", "ModuleBoxes", "CodeEditorWindow", "ClockBar"]:
		expect(sandbox.get_node_or_null("%" + node_name) != null, "The sandbox has no node with the scene-unique name %s." % node_name)


## Spec 031: the monthly run is gone; a Run plays the code on the sandbox's city as time passes (run_once in checks.gd).
func AC28_a_run_in_the_sandbox_changes_its_city() -> void:
	var sandbox := open_sandbox()
	var editor := sandbox_editor(sandbox)
	if editor == null:
		return
	var lines := run_once(editor, "import Housing\nHousing.expand()\nprint(Housing.building_count)")
	expect_eq(lines, ["21"] as Array[String], "What a Run of Housing.expand() / print(Housing.building_count) printed")
	var city := sandbox.get_node_or_null("%City")
	if city != null:
		expect_eq(city.get("HousingBuildingCount"), 21, "The sandbox's %City.HousingBuildingCount after the run")
