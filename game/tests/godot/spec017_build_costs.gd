extends "res://tests/godot/checks.gd"
## Spec 017 - Build costs: expand() spends the budget.
##
## [Scriptable] AC-11: in the sandbox, Housing.expand() pays from %City's budget and fails without the money; the Housing
## box and the Modules panel list build_cost with the house's cost; build_cost is not a value of %City (B5).
## The rules themselves are tested on Scripting in CityModules/BuildCostsTests.cs; these checks only see that the sandbox
## runs them on its city.
##
## As in spec 015's and 016's checks: every check builds its own copy of the sandbox (open_sandbox in checks.gd) with a
## save folder of its own; "apply" is emitting %ApplyButton's `pressed`; the passing of time is %ClockBar.Advance(seconds),
## 10 seconds a month at 1x. Run headless with a temporary user data folder (the xUnit side does):
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec017_build_costs.gd

## Spec 007 N2 and spec 016 AC-21: every exported property of %City. Spec 017 adds none (B5, Contract); spec 018 AC-15
## adds HealthRooms and HealthTreatmentRate; spec 019 adds HousingAvailability.
const PROPERTIES: Array[String] = ["PopulationCount", "PopulationGrowth", "PopulationHappiness", "PopulationEmploymentRate",
		"EconomyBudget", "EconomyIncome", "EconomyExpenses", "EconomyHousingTaxRate", "EconomyCommercialTaxRate",
		"EconomyIndustryTaxRate", "EconomyTaxRevenue", "EconomyMaintenanceCost",
		"HousingDemand", "HousingCapacity", "HousingBuildingCount", "HousingAvailability",
		"CommercialDemand", "CommercialCapacity", "CommercialBuildingCount", "CommercialJobs", "CommercialRevenue", "CommercialStock",
		"IndustryDemand", "IndustryCapacity", "IndustryBuildingCount", "IndustryProduction", "IndustryJobs", "IndustryRevenue",
		"HealthDemand", "HealthCapacity", "HealthBuildingCount", "HealthStaffCount", "HealthWaitingTime",
		"HealthUnattendedPatients", "HealthBudget", "HealthBaseCost", "HealthRooms", "HealthTreatmentRate"] # changed by spec 059 (B2): no HealthBaseSalary

## The whole values (`int`); every other property is a `float`.
const WHOLE: Array[String] = ["PopulationCount", "PopulationGrowth", "HousingBuildingCount", "CommercialBuildingCount",
		"CommercialJobs", "IndustryBuildingCount", "IndustryJobs", "HealthBuildingCount", "HealthStaffCount",
		"HealthUnattendedPatients", "CommercialStock", "HealthRooms", "HousingAvailability"]

## AC-11's program.
const PROGRAM := "import Housing\nprint(Housing.expand(), Housing.expand())"

## Spec 017 B2: the build cost of each module with buildings, as print shows it.
const BUILD_COSTS := {"Housing": "500", "Commercial": "1000", "Industry": "1500", "Health": "3000"}

## Money is compared within this (spec 017, "Acceptance criteria").
const TOLERANCE := 0.001


# --- AC-11 ---------------------------------------------------------------------------------------------

## %City's Economy budget 600, every other exported value 0; PROGRAM applied; since spec 031, %ClockBar.Advance(0.2), the
## one slot of PROGRAM's print line (no month step runs first). The first house is paid and the second is refused.
func AC11_in_the_sandbox_the_first_house_is_paid_and_the_second_refused() -> void:
	var sandbox := open_sandbox()
	var city := _city_with_600(sandbox)
	var editor := sandbox_editor(sandbox)
	if city == null or editor == null:
		return
	var code := editor.get_node_or_null("%CodeInput") as CodeEdit
	if code == null:
		problem("The code editor has no CodeEdit with the scene-unique name CodeInput.")
		return
	code.text = PROGRAM
	# Spec 031 (spec 015's checks: "press Apply, then Advance enough for the lines"): PROGRAM's one print line is one
	# slot, so it runs before any month step.
	if not press_apply(editor) or not advance_clock(sandbox, SLOT_SECONDS):
		return
	var lines := console_lines_of(editor)
	expect(lines.size() >= 2 and lines[1] == "true false",
			"The console's second line after applying %s and %%ClockBar.Advance(0.2): expected `true false`; the console holds %s."
			% [PROGRAM.c_escape(), lines])
	var count: Variant = city.get("HousingBuildingCount")
	expect(typeof(count) == TYPE_INT and count == 1, "%%City.HousingBuildingCount after the month: expected 1, got %s." % [count])
	var budget: Variant = city.get("EconomyBudget")
	expect((typeof(budget) == TYPE_FLOAT or typeof(budget) == TYPE_INT) and absf(float(budget) - 100.0) <= TOLERANCE,
			"%%City.EconomyBudget after the month: expected 100 (600 less one house, B1), got %s." % [budget])


func AC11_the_Housing_box_lists_build_cost_with_500() -> void:
	var sandbox := open_sandbox()
	if _city_with_600(sandbox) == null or not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "Housing", "build_cost"), "500", "Housing box: the value next to build_cost")


## B5: "The module boxes ... list it like the other variables": last among the variables, in each of the four boxes.
func AC11_B5_each_box_of_a_module_with_buildings_lists_build_cost_last_with_its_cost() -> void:
	var sandbox := open_sandbox()
	if _city_with_600(sandbox) == null or not _refresh_boxes(sandbox):
		return
	for module: String in BUILD_COSTS:
		var box := _box(sandbox, module)
		if box == null:
			continue
		var texts := _texts_in(box)
		# Changed by spec 055 (AC-5): Health's needed and happiness_bonus (with their values) follow build_cost.
		if module == "Health" and texts.size() >= 4 and texts[-4] == "needed" and texts[-2] == "happiness_bonus":
			texts = texts.slice(0, texts.size() - 4)
		expect(texts.size() >= 3 and texts[-2] == "build_cost" and texts[-1] == BUILD_COSTS[module],
				"The %s box does not end with build_cost and %s: its texts are %s." % [module, BUILD_COSTS[module], texts])


## B5: "... and the Modules panel list it like the other variables".
func AC11_B5_the_modules_panel_lists_build_cost_with_its_cost() -> void:
	var sandbox := open_sandbox()
	var editor := sandbox_editor(sandbox)
	if _city_with_600(sandbox) == null or editor == null:
		return
	var panel := editor.get_node_or_null("%ModulesPanel")
	if panel == null:
		problem("%CodeEditor has no node with the scene-unique name ModulesPanel.")
		return
	if not panel.has_method("Refresh"):
		problem("%ModulesPanel has no method Refresh().")
		return
	panel.call("Refresh")
	for module: String in BUILD_COSTS:
		var section := _section(panel, module)
		if section == null:
			continue
		section.folded = false
		section.notification(Container.NOTIFICATION_SORT_CHILDREN)
		var texts := _texts_in(section)
		var at := texts.find("build_cost")
		expect(at >= 0 and at + 1 < texts.size() and texts[at + 1] == BUILD_COSTS[module],
				"The Modules panel's %s section, unfolded, does not show build_cost followed by %s: its texts are %s."
				% [module, BUILD_COSTS[module], texts])


## B5: "It is not a value of the city: it is not in CityState and not on %City."
func AC11_B5_City_exports_no_build_cost() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	var found: Array[String] = []
	for property: Dictionary in city.get_property_list():
		var name: String = property["name"]
		if (property["usage"] & PROPERTY_USAGE_EDITOR) and (name.containsn("buildcost") or name.containsn("build_cost")):
			found.append(name)
	expect(found.is_empty(), "%%City exports %s: build_cost is not a value of the city (spec 017 B5)." % [found])


# --- Helpers ---------------------------------------------------------------------------------------

func _city(sandbox: Node) -> Node:
	if sandbox == null:
		return null
	var city := sandbox.get_node_or_null("%City")
	if city == null:
		problem("The sandbox has no node with the scene-unique name City.")
	return city


## %City of `sandbox` with Economy budget 600 and every other exported value 0. Null, with the problem reported, when a
## property is missing.
func _city_with_600(sandbox: Node) -> Node:
	var city := _city(sandbox)
	if city == null:
		return null
	var missing := false
	for name in PROPERTIES:
		if not name in city:
			problem("%%City has no property %s." % name)
			missing = true
			continue
		city.set(name, 600.0 if name == "EconomyBudget" else (0 if WHOLE.has(name) else 0.0))
	return null if missing else city


func _refresh_boxes(sandbox: Node) -> bool:
	if sandbox == null:
		return false
	var boxes := sandbox.get_node_or_null("%ModuleBoxes")
	if boxes == null:
		problem("The sandbox has no node with the scene-unique name ModuleBoxes.")
		return false
	if not boxes.has_method("Refresh"):
		problem("%ModuleBoxes has no method Refresh().")
		return false
	boxes.call("Refresh")
	return true


## The one box (a PanelContainer under %ModuleBoxes) whose first visible label is `module`.
func _box(sandbox: Node, module: String) -> PanelContainer:
	var holder := sandbox.get_node_or_null("%ModuleBoxes") if sandbox != null else null
	var found: Array[PanelContainer] = []
	if holder != null:
		for child in holder.get_children():
			if child is PanelContainer:
				var texts := _texts_in(child)
				if not texts.is_empty() and texts[0] == module:
					found.append(child as PanelContainer)
	if found.size() != 1:
		problem("Expected exactly one box titled %s under %%ModuleBoxes, found %d." % [module, found.size()])
		return null
	return found[0]


## The text right after the label `name` in the box `module`: the value shown next to that variable.
func _box_value(sandbox: Node, module: String, name: String) -> String:
	var box := _box(sandbox, module)
	if box == null:
		return "(no box)"
	var texts := _texts_in(box)
	var at := texts.find(name, 1)
	if at < 0 or at + 1 >= texts.size():
		problem("The %s box shows no value next to %s: its texts are %s." % [module, name, texts])
		return "(none)"
	return texts[at + 1]


## The texts of the visible labels under `node`, in tree order.
func _texts_in(node: Node) -> Array[String]:
	var texts: Array[String] = []
	for found in node.find_children("*", "Label", true, false):
		var label := found as Label
		if label.is_visible_in_tree() and label.text != "":
			texts.append(label.text)
	return texts


## The one FoldableContainer titled `title` under the Modules panel.
func _section(panel: Node, title: String) -> FoldableContainer:
	var found: Array[FoldableContainer] = []
	for node in panel.find_children("*", "FoldableContainer", true, false):
		if (node as FoldableContainer).title == title:
			found.append(node as FoldableContainer)
	if found.size() != 1:
		problem("Expected exactly one section titled %s under %%ModulesPanel, found %d." % [title, found.size()])
		return null
	return found[0]
