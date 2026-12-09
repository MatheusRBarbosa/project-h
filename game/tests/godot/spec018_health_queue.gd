extends "res://tests/godot/checks.gd"
## Spec 018 - Health queue and happiness.
##
## [Scriptable] AC-15: in the sandbox a month fills the health queue of a city without hospitals and Population happiness
## follows it; %City exports HealthRooms and HealthTreatmentRate; the Health box lists rooms and treatment_rate.
## The rules themselves are tested on CitySimulation in Simulation/HealthQueueTests.cs; these checks only see that the
## sandbox runs them on its city.
##
## As in spec 015's to 017's checks: every check builds its own copy of the sandbox (open_sandbox in checks.gd) with a
## save folder of its own; the passing of time is %ClockBar.Advance(seconds), 10 seconds a month at 1x. Run headless with
## a temporary user data folder (the xUnit side does):
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec018_health_queue.gd

## Spec 007 N2, spec 016 AC-21 and spec 018 AC-15: every exported property of %City, by inspector group. Spec 019 adds
## HousingAvailability.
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

## The whole values (`int`): those of the earlier specs and HealthRooms (spec 018 Contract: int Rooms). Every other
## property is a `float`.
const WHOLE: Array[String] = ["PopulationCount", "PopulationGrowth", "HousingBuildingCount", "CommercialBuildingCount",
		"CommercialJobs", "IndustryBuildingCount", "IndustryJobs", "HealthBuildingCount", "HealthStaffCount",
		"HealthUnattendedPatients", "CommercialStock", "HealthRooms", "HousingAvailability"]

## AC-15: the two new exported properties and their script names.
const NEW_VALUES := [["HealthRooms", "rooms"], ["HealthTreatmentRate", "treatment_rate"]]

## Percentages are compared within this (spec 018, "Acceptance criteria").
const TOLERANCE := 0.001


# --- AC-15: a month in the sandbox ---------------------------------------------------------------------

## "Set %City to Population 100, Housing 20, everything else 0; %ClockBar.Advance(10): %City's Health unattended patients
## is from 1 to 5, waiting time 1, and happiness equals 90 - 2 x unattended patients (from 80 to 88)."
## Restated by spec 037 (C2, D-088): the sandbox's city has no telecom tower, so happiness is 5 lower: 85 - 2 x unattended
## patients (from 75 to 83).
## Restated by spec 045 (C2, D-096, its note for the qa-agent): no transport line either, so 5 lower again: 80 - 2 x
## unattended patients (from 70 to 78).
## Restated by spec 046 (C2, D-097, its note for the qa-agent): no leisure place either, so 10 lower again: 70 - 2 x
## unattended patients (from 60 to 68).
## Changed by spec 055 (C1, A2, B1 to B3): nobody falls ill before the health need, which appears at 150 people and cannot
## be set from the inspector (A4). So the city has 150 people in 30 houses (the need appears at this month step) and
## PopulationHappiness 50: 1 to 5 % of 150 fall ill, rounded, so 2 to 8 wait 1 month; the target is
## 50 - 10 - 2 x (100 x u / 150) and happiness moves half the way there: 45 - 2 x u / 3 (the name of the check is kept).
func AC15_a_month_with_100_people_and_no_hospital_fills_the_queue_and_happiness_follows() -> void:
	var sandbox := open_sandbox()
	var city := _city_of_100(sandbox)
	if city == null:
		return
	city.set("PopulationCount", 150)
	city.set("HousingBuildingCount", 30)
	city.set("PopulationHappiness", 50.0)
	if not advance_clock(sandbox, 10.0):
		return
	var unattended: Variant = city.get("HealthUnattendedPatients")
	var waiting: Variant = city.get("HealthWaitingTime")
	var happiness: Variant = city.get("PopulationHappiness")
	if typeof(unattended) != TYPE_INT:
		problem("After %%ClockBar.Advance(10), %%City.HealthUnattendedPatients is %s, not a whole number." % [unattended])
		return
	expect(unattended >= 2 and unattended <= 8,
			"After %%ClockBar.Advance(10) with 150 people and no hospital, %%City.HealthUnattendedPatients is %d; expected 2 to 8 (demand 1 to 5 %% of 150, rounded)." % unattended)
	expect(typeof(waiting) == TYPE_FLOAT and absf(waiting - 1.0) <= TOLERANCE,
			"After %%ClockBar.Advance(10), %%City.HealthWaitingTime is %s; expected 1." % [waiting])
	var wanted: float = 45.0 - 2.0 * float(unattended) / 3.0
	expect(typeof(happiness) == TYPE_FLOAT and absf(happiness - wanted) <= TOLERANCE,
			"After %%ClockBar.Advance(10), %%City.PopulationHappiness is %s; expected 45 - 2 x %d / 3 = %s (spec 055: half the way from 50 to 50 - 10 - 2 x the queue share)." % [happiness, unattended, wanted])


# --- AC-15: the new exported values ----------------------------------------------------------------------

func AC15_City_exports_HealthRooms_and_HealthTreatmentRate_in_the_Health_group() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	var exported := _exported_by_name(city)
	for entry: Array in NEW_VALUES:
		var name: String = entry[0]
		if not exported.has(name):
			problem("%%City does not export %s." % name)
			continue
		expect_eq(exported[name]["group"], "Health", "The inspector group of %%City.%s" % name)
		var wanted := TYPE_INT if WHOLE.has(name) else TYPE_FLOAT
		expect(exported[name]["type"] == wanted, "%%City.%s is exported as type %s, expected %s (the type of its CityState value)."
				% [name, type_string(exported[name]["type"]), type_string(wanted)])


## The properties are the city: what they write is what the Health box (which shows the node's CityState) shows.
func AC15_HealthRooms_and_HealthTreatmentRate_read_and_write_the_city() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null:
		return
	var values := {"HealthRooms": 15, "HealthTreatmentRate": 8.0}
	for name: String in values:
		if not name in city:
			problem("%%City has no property %s." % name)
			return
		city.set(name, values[name])
	for name: String in values:
		var value: Variant = city.get(name)
		expect(value == values[name], "After setting %%City.%s to %s, it reads %s." % [name, values[name], value])
	if not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "Health", "rooms"), "15", "Health box: the value next to rooms")
	expect_eq(_box_value(sandbox, "Health", "treatment_rate"), "8", "Health box: the value next to treatment_rate")


func AC15_the_Health_box_lists_rooms_and_treatment_rate() -> void:
	var sandbox := open_sandbox()
	if not _refresh_boxes(sandbox):
		return
	var box := _box(sandbox, "Health")
	if box == null:
		return
	var texts := _texts_in(box)
	for entry: Array in NEW_VALUES:
		var variable: String = entry[1]
		expect(texts.has(variable), "The Health box does not list %s: its texts are %s." % [variable, texts])


# --- Helpers ---------------------------------------------------------------------------------------

func _city(sandbox: Node) -> Node:
	if sandbox == null:
		return null
	var city := sandbox.get_node_or_null("%City")
	if city == null:
		problem("The sandbox has no node with the scene-unique name City.")
	return city


## %City of `sandbox` with Population 100, Housing 20 and every other exported value 0. Null, with the problem reported,
## when a property is missing.
func _city_of_100(sandbox: Node) -> Node:
	var city := _city(sandbox)
	if city == null:
		return null
	var missing := false
	for module: String in PROPERTIES:
		for name: String in PROPERTIES[module]:
			if not name in city:
				problem("%%City has no property %s." % name)
				missing = true
				continue
			city.set(name, 0 if WHOLE.has(name) else 0.0)
	if missing:
		return null
	city.set("PopulationCount", 100)
	city.set("HousingBuildingCount", 20)
	return city


## The properties the node's script exports, by name, each with the inspector group it sits in:
## {name, type, group}. As spec 007's and 016's checks read them: shown in the inspector and not a property of a plain Node.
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
