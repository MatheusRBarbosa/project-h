extends "res://tests/godot/checks.gd"
## Spec 016 - The month step: jobs, production, shops and money.
##
## [Scriptable]: a month changes the city (AC-19), the step runs before the applied code (AC-20), the new exported
## values and where they are listed (AC-21), the starting city saved in the sandbox (AC-21b,
## extended by spec 022 AC-4 with the three tax rates at 5).
## The step's rules themselves are tested on CitySimulation in Simulation/CitySimulationTests.cs; these checks only see
## that the sandbox runs it, once per month that begins, before the applied code.
##
## As in spec 015's checks: every check builds its own copy of the sandbox (open_sandbox in checks.gd) with a save folder
## of its own, so "a fresh sandbox" has an empty one and the sample main.ai is applied at launch; the passing of time is
## %ClockBar.Advance(seconds), 10 seconds a month at 1x. Run headless with a temporary user data folder (the xUnit side does):
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec016_month_step.gd

## Spec 007 N2 and spec 016 AC-21: every exported property of %City, by inspector group (with spec 018's two and spec
## 019's HousingAvailability).
const PROPERTIES := {
	"Population": ["PopulationCount", "PopulationGrowth", "PopulationHappiness", "PopulationEmploymentRate"],
	"Economy": ["EconomyBudget", "EconomyIncome", "EconomyExpenses", "EconomyHousingTaxRate", "EconomyCommercialTaxRate",
			"EconomyIndustryTaxRate", "EconomyTaxRevenue", "EconomyMaintenanceCost"],
	"Housing": ["HousingDemand", "HousingCapacity", "HousingBuildingCount", "HousingAvailability"],
	"Commercial": ["CommercialDemand", "CommercialCapacity", "CommercialBuildingCount", "CommercialJobs", "CommercialRevenue",
			"CommercialStock"],
	"Industry": ["IndustryDemand", "IndustryCapacity", "IndustryBuildingCount", "IndustryProduction", "IndustryJobs",
			"IndustryRevenue"],
	"Health": ["HealthDemand", "HealthCapacity", "HealthBuildingCount", "HealthStaffCount", "HealthWaitingTime",
			"HealthUnattendedPatients", "HealthBudget", "HealthBaseCost", "HealthRooms", "HealthTreatmentRate"], # changed by spec 059 (B2): no HealthBaseSalary
}

## The whole values (`int`): spec 007 N2's and Commercial.Stock (spec 016 Contract). Every other property is a `float`.
const WHOLE: Array[String] = ["PopulationCount", "PopulationGrowth", "HousingBuildingCount", "CommercialBuildingCount",
		"CommercialJobs", "IndustryBuildingCount", "IndustryJobs", "HealthBuildingCount", "HealthStaffCount",
		"HealthUnattendedPatients", "CommercialStock", "HealthRooms", "HousingAvailability"]

## Spec 016 AC-21: the three new exported properties, their module (inspector group) and their script name.
const NEW_VALUES := [
	["PopulationEmploymentRate", "Population", "employment_rate"],
	["CommercialStock", "Commercial", "stock"],
	["IndustryRevenue", "Industry", "revenue"],
]

## City B of the spec, as %City's properties. Every other exported value is 0.
const CITY_B := {
	"PopulationCount": 100, "HousingBuildingCount": 20,
	"CommercialBuildingCount": 1, "CommercialJobs": 0, "CommercialStock": 0,
	"IndustryBuildingCount": 2, "IndustryJobs": 0,
	"HealthBuildingCount": 0, "HealthStaffCount": 0,
	"EconomyHousingTaxRate": 10.0, "EconomyCommercialTaxRate": 10.0, "EconomyIndustryTaxRate": 10.0,
	"EconomyBudget": 1000.0,
}

## Money and percentages are compared within this (spec 016, "Acceptance criteria").
const TOLERANCE := 0.001


# --- AC-19: a month changes the city ---------------------------------------------------------------

func AC19_a_month_changes_the_city_as_the_step_says() -> void:
	var sandbox := open_sandbox()
	var city := _city_b(sandbox)
	if city == null:
		return
	if not advance_clock(sandbox, 10.0):
		return
	# Restated by spec 048 (B5): city B's 100 people bring 5 day visitors, 100 of tourism revenue: budget 1700, not 1600.
	# Restated by spec 051 (B1, AC-18, D-178): W1 sets the utility prices to 15 and 5 at the step, before E, so the 35 units
	# city B needs (20 houses, 1 shop at 3, 2 workshops at 6), bought by themselves, cost 525: budget 1175.
	# Changed by spec 061 (B3): the 24 workers are 30 % of the 80 adults (20 of the 100 are children).
	_expect_values(city, {
		"IndustryJobs": 20, "CommercialJobs": 4, "IndustryProduction": 20.0, "EconomyBudget": 1175.0,
		"PopulationEmploymentRate": 30.0, "CommercialStock": 0, "IndustryRevenue": 2400.0,
	}, "After %ClockBar.Advance(10) with %City set to city B")


## In scope: "The sandbox runs Step on %City once for every month that begins". Two months, one at a time, give the
## second row of AC-2 (Population.Count and Growth set back before the second month, as AC-2 does).
func AC19_each_month_that_begins_runs_the_step_once() -> void:
	var sandbox := open_sandbox()
	var city := _city_b(sandbox)
	if city == null:
		return
	if not advance_clock(sandbox, 10.0):
		return
	city.set("PopulationCount", 100)
	city.set("PopulationGrowth", 0)
	advance_clock(sandbox, 10.0)
	# Restated by spec 048 (B5): 100 of tourism revenue each month: budget 3180, not 2980.
	# Restated by spec 051 (AC-18, D-178): 525 of utility cover each month: budget 2130.
	# Changed by spec 061 (B3, B5): 48 workers of 80 adults, 60 %; the Industry targets over adults are 70 and 40, so the
	# demand eases 35 then 38 (was 38 then 45).
	_expect_values(city, {
		"IndustryJobs": 40, "CommercialJobs": 8, "IndustryProduction": 40.0, "CommercialRevenue": 6000.0,
		"EconomyTaxRevenue": 1560.0, "EconomyBudget": 2130.0, "PopulationEmploymentRate": 60.0, "IndustryDemand": 38.0,
	}, "After two %ClockBar.Advance(10) with %City set to city B")


## No month begins, no step: less than a month of time changes nothing in the city.
func AC19_no_step_runs_before_a_month_begins() -> void:
	var sandbox := open_sandbox()
	var city := _city_b(sandbox)
	if city == null:
		return
	var before := _values(city)
	if not advance_clock(sandbox, 9.0):
		return
	var now := _values(city)
	for name: String in before:
		if typeof(now[name]) != typeof(before[name]) or now[name] != before[name]:
			problem("After %%ClockBar.Advance(9) (still January), %%City.%s changed from %s to %s." % [name, before[name], now[name]])


# --- AC-20: the step runs before the applied code ---------------------------------------------------

func AC20_the_applied_code_sees_the_city_after_the_step() -> void:
	var sandbox := open_sandbox()
	var city := _city_b(sandbox)
	var editor := sandbox_editor(sandbox)
	if city == null or editor == null:
		return
	# Spec 031 ("Changes to earlier specs", spec 016): the code no longer runs right after the month step; only a
	# wait_month() resumes there. So the program waits for the month first, and reads the budget once it resumes.
	var printed := run_once(editor, "import Economy\nwait_month()\nprint(Economy.budget)")
	# Restated by spec 048 (B5): 1700 with the 5 day visitors' 100. Restated by spec 051 (AC-18, D-178): less the 525 of
	# utility cover at 15 a unit, 1175.
	expect_eq(printed, ["1175"] as Array[String],
			"What a Run of wait_month() / print(Economy.budget) printed after the month began, with %City set to city B")


# --- AC-21: the new exported values ------------------------------------------------------------------

## AC-21 (clarified after RED): each new property is the last of its module's export group.
func AC21_City_exports_the_three_new_properties_last_in_their_module_group() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	var exported := _exported_by_name(city)
	for entry: Array in NEW_VALUES:
		var name: String = entry[0]
		var module: String = entry[1]
		var in_group: Array[String] = []
		for other: String in exported:
			if exported[other]["group"] == module:
				in_group.append(other)
		if exported.has(name) and (in_group.is_empty() or in_group[-1] != name):
			problem("%%City.%s is not the last property of the %s group: the group holds %s, in order." % [name, module, in_group])
	for entry: Array in NEW_VALUES:
		var name: String = entry[0]
		var module: String = entry[1]
		if not exported.has(name):
			problem("%%City does not export %s." % name)
			continue
		expect_eq(exported[name]["group"], module, "The inspector group of %%City.%s" % name)
		var wanted := TYPE_INT if WHOLE.has(name) else TYPE_FLOAT
		expect(exported[name]["type"] == wanted, "%%City.%s is exported as type %s, expected %s (the type of its CityState value)."
				% [name, type_string(exported[name]["type"]), type_string(wanted)])


func AC21_the_new_properties_read_and_write_the_city() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null:
		return
	var values := {"PopulationEmploymentRate": 37.5, "CommercialStock": 120, "IndustryRevenue": 2900.0}
	for name: String in values:
		_set_on(city, name, values[name])
	_expect_values(city, values, "After setting the three new properties")
	# The boxes show the city (CityState) the node owns: what the properties wrote is what they show.
	if not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "Population", "employment_rate"), "37.5", "Population box: the value next to employment_rate")
	expect_eq(_box_value(sandbox, "Commercial", "stock"), "120", "Commercial box: the value next to stock")
	expect_eq(_box_value(sandbox, "Industry", "revenue"), "2900", "Industry box: the value next to revenue")


func AC21_the_module_boxes_list_the_new_variables_under_their_modules() -> void:
	var sandbox := open_sandbox()
	if not _refresh_boxes(sandbox):
		return
	for entry: Array in NEW_VALUES:
		var module: String = entry[1]
		var variable: String = entry[2]
		var box := _box(sandbox, module)
		if box != null:
			expect(_texts_in(box).has(variable), "The %s box does not list %s: its texts are %s." % [module, variable, _texts_in(box)])


func AC21_the_modules_panel_lists_the_new_variables_under_their_modules() -> void:
	var sandbox := open_sandbox()
	var editor := sandbox_editor(sandbox)
	if editor == null:
		return
	var panel := editor.get_node_or_null("%ModulesPanel")
	if panel == null:
		problem("%CodeEditor has no node with the scene-unique name ModulesPanel.")
		return
	if not panel.has_method("Refresh"):
		problem("%ModulesPanel has no method Refresh().")
		return
	panel.call("Refresh")
	for entry: Array in NEW_VALUES:
		var module: String = entry[1]
		var variable: String = entry[2]
		var section := _section(panel, module)
		if section == null:
			continue
		section.folded = false
		section.notification(Container.NOTIFICATION_SORT_CHILDREN)
		var texts := _texts_in(section)
		expect(texts.has(variable), "The Modules panel's %s section, unfolded, does not list %s: its texts are %s." % [module, variable, texts])


# --- AC-21b: the starting city ------------------------------------------------------------------------

## Extended by spec 022 AC-4: the saved city also has its three tax rates at 5 (Tuning.DefaultTaxRate). Still the one
## check that reads the scene's saved values.
func AC21b_the_saved_sandbox_city_has_20_houses_a_budget_of_10000_100_people_and_tax_rates_of_5() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	_expect_values(city, {"HousingBuildingCount": 20, "EconomyBudget": 10000.0, "PopulationCount": 100,
			"EconomyHousingTaxRate": 5.0, "EconomyCommercialTaxRate": 5.0, "EconomyIndustryTaxRate": 5.0},
			"%City in Sandbox.tscn as saved")


# --- Helpers ---------------------------------------------------------------------------------------

func _city(sandbox: Node) -> Node:
	if sandbox == null:
		return null
	var city := sandbox.get_node_or_null("%City")
	if city == null:
		problem("The sandbox has no node with the scene-unique name City.")
	return city


## %City of `sandbox` set to city B, every other exported value 0. Null, with the problem reported, when a part is missing.
func _city_b(sandbox: Node) -> Node:
	var city := _city(sandbox)
	if city == null:
		return null
	var missing := false
	for name in _all_property_names():
		if not name in city:
			problem("%%City has no property %s." % name)
			missing = true
			continue
		city.set(name, CITY_B[name] if CITY_B.has(name) else (0 if WHOLE.has(name) else 0.0))
	# Spec 035 (D-122, "as done for spec 016's city B"): city B has no plant, so its utility is bought by itself at the
	# import price; the prices are zeroed so the money of this spec's step holds. Absent before spec 035 is built.
	# Restated by spec 051 (B1, D-178): a price set here holds only until the next month step's W1, which sets 15 and 5.
	for price: String in ["EconomyUtilityImportPrice", "EconomyUtilityExportPrice"]:
		if price in city:
			city.set(price, 0.0)
	return null if missing else city


func _all_property_names() -> Array[String]:
	var names: Array[String] = []
	for module: String in PROPERTIES:
		for name: String in PROPERTIES[module]:
			names.append(name)
	return names


func _values(city: Node) -> Dictionary:
	var values := {}
	for name in _all_property_names():
		values[name] = city.get(name) if name in city else null
	return values


func _set_on(city: Node, name: String, value: Variant) -> void:
	if not name in city:
		problem("%%City has no property %s." % name)
		return
	city.set(name, value)


## Whole values exactly (and as an int), the others within TOLERANCE.
func _expect_values(city: Node, expected: Dictionary, when: String) -> void:
	for name: String in expected:
		if not name in city:
			problem("%%City has no property %s." % name)
			continue
		var value: Variant = city.get(name)
		var wanted: Variant = expected[name]
		if typeof(wanted) == TYPE_INT:
			if typeof(value) != TYPE_INT or value != wanted:
				problem("%s: %%City.%s is %s, expected %d." % [when, name, value, wanted])
		elif (typeof(value) != TYPE_FLOAT and typeof(value) != TYPE_INT) or absf(float(value) - float(wanted)) > TOLERANCE:
			problem("%s: %%City.%s is %s, expected %s (within %s)." % [when, name, value, wanted, TOLERANCE])


## The properties the node's script exports, by name, each with the inspector group it sits in:
## {name, type, group}. As spec 007's checks read them: shown in the inspector and not a property of a plain Node.
func _exported_by_name(node: Node) -> Dictionary:
	var plain := {}
	var bare := Node.new()
	for property: Dictionary in bare.get_property_list():
		plain[property["name"]] = true
	bare.free()

	var found := {}
	var group := ""
	var prefix := ""
	for property: Dictionary in node.get_property_list():
		var usage: int = property["usage"]
		var name: String = property["name"]
		if usage & PROPERTY_USAGE_CATEGORY:
			group = ""
			prefix = ""
		elif usage & PROPERTY_USAGE_GROUP:
			group = name
			prefix = property["hint_string"]
		elif usage & PROPERTY_USAGE_SUBGROUP:
			pass
		elif usage & PROPERTY_USAGE_EDITOR and not plain.has(name):
			var in_group := group if prefix == "" or name.begins_with(prefix) else ""
			found[name] = {"name": name, "type": property["type"], "group": in_group}
	return found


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
