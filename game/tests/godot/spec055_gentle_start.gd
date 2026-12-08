extends "res://tests/godot/checks.gd"
## Spec 055 - A gentle start: a new city starts at happiness 50 with no crime, and its needs appear one by one as it grows.
## The criterion about the game: AC-17 (E2, E3): the City stage's starting city shows happiness 50 from launch, and after the
## first month step the Modules panel shows happiness 50, needs 0 and next_need_at 150, and needed false under Health. The
## saved inspector values of both stages are read from the scene files by Game/GentleStartGameTests.cs; the sandbox's boxes
## and the editor on its own (E3) are checked by spec011's checks, restated by this spec.
##
## As the spec says, the checks run with chance events off (D-171: the check base turns them off on every City node), and
## "the first month step" is %ClockBar.Advance(10) on the stage (advance_clock in checks.gd).
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec055_gentle_start.gd


func AC17_on_launch_the_City_stage_shows_happiness_50() -> void:
	var stage := open_city_stage()
	var panel := _panel(stage)
	if panel == null:
		return
	var city := stage.get_node_or_null("%City")
	if city == null:
		problem("The City stage has no node with the scene-unique name City.")
		return
	expect_eq(city.get("PopulationHappiness"), 50.0, "%City.PopulationHappiness of the City stage on launch")
	var section := _section(panel, "Population")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(section, "happiness"), "50", "Modules panel, Population: happiness on launch")


func AC17_after_the_first_month_step_the_panel_shows_happiness_50_needs_0_next_need_at_150_and_Health_needed_false() -> void:
	var stage := open_city_stage()
	var panel := _panel(stage)
	if panel == null:
		return
	if not advance_clock(stage, 10.0):
		return
	var population := _section(panel, "Population")
	var health := _section(panel, "Health")
	if population == null or health == null:
		return
	_unfold(population)
	_unfold(health)
	_refresh(panel)
	expect_eq(_value_next_to(population, "happiness"), "50", "Modules panel, Population: happiness after the first month step")
	expect_eq(_value_next_to(population, "needs"), "0", "Modules panel, Population: needs after the first month step")
	expect_eq(_value_next_to(population, "next_need_at"), "150", "Modules panel, Population: next_need_at after the first month step")
	expect_eq(_value_next_to(health, "needed"), "false", "Modules panel, Health: needed after the first month step")


# --- Helpers ---------------------------------------------------------------------------------------

## %ModulesPanel of the stage's code editor. Null, with the problem reported, when it is missing.
func _panel(stage: Node) -> Node:
	if stage == null:
		return null
	var window := stage.get_node_or_null("%CodeEditorWindow")
	if window == null:
		problem("The City stage has no node with the scene-unique name CodeEditorWindow.")
		return null
	var editor := window.get_node_or_null("%CodeEditor")
	if editor == null:
		problem("%CodeEditorWindow has no node with the scene-unique name CodeEditor.")
		return null
	var panel := editor.get_node_or_null("%ModulesPanel")
	if panel == null:
		problem("The code editor has no node with the scene-unique name ModulesPanel.")
	return panel


func _refresh(panel: Node) -> void:
	if not panel.has_method("Refresh"):
		problem("%ModulesPanel has no method Refresh().")
		return
	panel.call("Refresh")


func _section(panel: Node, title: String) -> FoldableContainer:
	var found: Array[FoldableContainer] = []
	for node in panel.find_children("*", "FoldableContainer", true, false):
		if (node as FoldableContainer).title == title:
			found.append(node as FoldableContainer)
	if found.size() != 1:
		problem("Expected exactly one section titled %s under %%ModulesPanel, found %d." % [title, found.size()])
		return null
	return found[0]


func _unfold(section: FoldableContainer) -> void:
	section.folded = false
	section.notification(Container.NOTIFICATION_SORT_CHILDREN)


## The text of the first visible label after the one reading `name`, in tree order, in the section.
func _value_next_to(section: FoldableContainer, name: String) -> String:
	section.notification(Container.NOTIFICATION_SORT_CHILDREN)
	var texts: Array[String] = []
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and label.text != "":
			texts.append(label.text)
	var at := texts.find(name)
	if at < 0 or at + 1 >= texts.size():
		problem("The section %s shows no value next to %s: its texts are %s." % [section.title, name, texts])
		return "(none)"
	return texts[at + 1]
