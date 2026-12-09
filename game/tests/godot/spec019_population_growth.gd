extends "res://tests/godot/checks.gd"
## Spec 019 - Population growth and housing.
##
## [Scriptable] AC-12: in the sandbox a month empties a city of 100 people without houses and makes next month's
## forecast; %City exports HousingAvailability; the Housing box lists availability. Also the one part of AC-13 [Look] a
## check can judge: the saved sandbox city (100 people, 20 houses) keeps its 100 people at the first month.
## The rules themselves are tested on CitySimulation in Simulation/PopulationGrowthTests.cs; these checks only see that the
## sandbox runs them on its city.
##
## As in spec 015's to 018's checks: every check builds its own copy of the sandbox (open_sandbox in checks.gd) with a
## save folder of its own; the passing of time is %ClockBar.Advance(seconds), 10 seconds a month at 1x. Run headless with
## a temporary user data folder (the xUnit side does):
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec019_population_growth.gd

## Spec 007 N2, spec 016 AC-21, spec 018 AC-15 and spec 019 AC-12: every exported property of %City, by inspector group.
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

## The whole values (`int`): those of the earlier specs and HousingAvailability (spec 019 Contract: int Availability).
## Every other property is a `float`.
const WHOLE: Array[String] = ["PopulationCount", "PopulationGrowth", "HousingBuildingCount", "CommercialBuildingCount",
		"CommercialJobs", "IndustryBuildingCount", "IndustryJobs", "HealthBuildingCount", "HealthStaffCount",
		"HealthUnattendedPatients", "CommercialStock", "HealthRooms", "HousingAvailability"]

## Percentages are compared within this (spec 019, "Acceptance criteria").
const TOLERANCE := 0.001


# --- AC-12: a month in the sandbox ---------------------------------------------------------------------

## "Set %City to Population count 100, everything else 0 (no houses). %ClockBar.Advance(10): Population count 0,
## growth 5, Housing demand 100." Spec 023 changes the demand to 0.
func AC12_a_month_with_100_people_and_no_houses_empties_the_city_and_forecasts_5_settlers() -> void:
	var sandbox := open_sandbox()
	var city := _city_of(sandbox, {"PopulationCount": 100})
	if city == null:
		return
	if not advance_clock(sandbox, 10.0):
		return
	var count: Variant = city.get("PopulationCount")
	var growth: Variant = city.get("PopulationGrowth")
	var demand: Variant = city.get("HousingDemand")
	expect(typeof(count) == TYPE_INT and count == 0,
			"After %%ClockBar.Advance(10) with 100 people and no houses, %%City.PopulationCount is %s; expected 0." % [count])
	expect(typeof(growth) == TYPE_INT and growth == 5,
			"After %%ClockBar.Advance(10), %%City.PopulationGrowth is %s; expected 5." % [growth])
	# Spec 023 ("Changes to earlier specs"): last month's forecast was 0, so nobody was turned away (target 0) and the
	# demand stays at 0.
	expect(typeof(demand) == TYPE_FLOAT and absf(demand - 0.0) <= TOLERANCE,
			"After %%ClockBar.Advance(10), %%City.HousingDemand is %s; expected 0 (spec 023)." % [demand])


# --- AC-12: the new exported value -----------------------------------------------------------------------

## "%City exports HousingAvailability", last in the Housing group (new exports go last in their module's group, as
## spec 016 AC-21 and spec 018 AC-15 placed theirs), as a whole value. Its inspector limits are spec 007's checks (AC5,
## AC31), which list it among the whole values.
func AC12_City_exports_HousingAvailability_last_in_the_Housing_group() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	var exported := _exported_by_name(city)
	if not exported.has("HousingAvailability"):
		problem("%City does not export HousingAvailability.")
		return
	expect_eq(exported["HousingAvailability"]["group"], "Housing", "The inspector group of %City.HousingAvailability")
	expect(exported["HousingAvailability"]["type"] == TYPE_INT,
			"%%City.HousingAvailability is exported as type %s, expected int (the type of its CityState value)."
			% type_string(exported["HousingAvailability"]["type"]))
	var in_group: Array[String] = []
	for name: String in exported:
		if exported[name]["group"] == "Housing":
			in_group.append(name)
	expect(not in_group.is_empty() and in_group[-1] == "HousingAvailability",
			"%%City.HousingAvailability is not the last property of the Housing group: the group holds %s, in order." % [in_group])


## The property is the city: what it writes is what the Housing box (which shows the node's CityState) shows.
func AC12_HousingAvailability_reads_and_writes_the_city() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null:
		return
	if not "HousingAvailability" in city:
		problem("%City has no property HousingAvailability.")
		return
	city.set("HousingAvailability", 3)
	var value: Variant = city.get("HousingAvailability")
	expect(typeof(value) == TYPE_INT and value == 3, "After setting %%City.HousingAvailability to 3, it reads %s." % [value])
	if not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "Housing", "availability"), "3", "Housing box: the value next to availability")


## "the Housing box lists availability", after building_count and before build_cost (CityModules.All's order).
func AC12_the_Housing_box_lists_availability() -> void:
	var sandbox := open_sandbox()
	if not _refresh_boxes(sandbox):
		return
	var box := _box(sandbox, "Housing")
	if box == null:
		return
	var texts := _texts_in(box)
	var at := texts.find("availability")
	expect(at >= 0, "The Housing box does not list availability: its texts are %s." % [texts])
	if at >= 0:
		expect(texts.find("building_count") < at and at < texts.find("build_cost"),
				"The Housing box lists availability, but not after building_count and before build_cost: its texts are %s." % [texts])


# --- AC-13: the part a check can judge -----------------------------------------------------------------

## AC-13 [Look]: "Launch with the saved scene (100 people, 20 houses): the population stays at 100 and Housing.demand
## rises with the forecast growth." The first month: M1 can neither add people (the 20 houses hold 100) nor lose any
## (the saved growth is not negative). The forecast is M10's, from the happiness and employment rate the same month
## shows (Settlers 5, MaxGrowthRate 0.1).
## Spec 023 ("Changes to earlier specs", R2 and R5): the housing demand's target is the share of last month's forecast (the
## saved growth) turned away; with every place taken it is 100 when the saved growth is above 0, else 0. The demand moves
## half the way from the saved demand (clamped to 0..100 and rounded) toward it, at least 1 when they differ.
## What it shows over the following months stays a person's check.
func AC13_the_saved_sandbox_city_keeps_its_100_people_at_the_first_month() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null:
		return
	var saved := {"PopulationCount": city.get("PopulationCount"), "HousingBuildingCount": city.get("HousingBuildingCount"),
			"PopulationGrowth": city.get("PopulationGrowth")}
	if saved["PopulationCount"] != 100 or saved["HousingBuildingCount"] != 20 or typeof(saved["PopulationGrowth"]) != TYPE_INT \
			or saved["PopulationGrowth"] < 0:
		problem("Setup: the saved sandbox city is not 100 people in 20 houses with a growth of 0 or more: %s." % [saved])
		return
	var saved_demand: Variant = city.get("HousingDemand")
	if typeof(saved_demand) != TYPE_FLOAT:
		problem("Setup: the saved %%City.HousingDemand is %s; expected a decimal number." % [saved_demand])
		return
	if not advance_clock(sandbox, 10.0):
		return
	expect_eq(city.get("PopulationCount"), 100, "%City.PopulationCount after the first month of the saved sandbox city")
	var happiness: Variant = city.get("PopulationHappiness")
	var employment: Variant = city.get("PopulationEmploymentRate")
	if typeof(happiness) != TYPE_FLOAT or typeof(employment) != TYPE_FLOAT:
		problem("After the first month, %%City.PopulationHappiness is %s and PopulationEmploymentRate %s; expected two decimal numbers." % [happiness, employment])
		return
	var forecast := 5 + int(round(100.0 * 0.1 * ((happiness - 50.0) + (employment - 50.0)) / 100.0))
	expect_eq(city.get("PopulationGrowth"), forecast,
			"%%City.PopulationGrowth after the first month (5 + round(100 x 0.1 x ((%s - 50) + (%s - 50)) / 100))" % [happiness, employment])
	var demand: Variant = city.get("HousingDemand")
	var target := 100.0 if saved["PopulationGrowth"] > 0 else 0.0
	var before := roundf(clampf(saved_demand, 0.0, 100.0))
	var move := roundf((target - before) * 0.5)
	if move == 0.0 and target != before:
		move = signf(target - before)
	var wanted := before + move
	expect(typeof(demand) == TYPE_FLOAT and absf(demand - wanted) <= TOLERANCE,
			"After the first month, %%City.HousingDemand is %s; from a saved demand of %s toward a target of %s (saved growth %d, every place taken), expected %s." % [demand, saved_demand, target, saved["PopulationGrowth"], wanted])


# --- Helpers ---------------------------------------------------------------------------------------

func _city(sandbox: Node) -> Node:
	if sandbox == null:
		return null
	var city := sandbox.get_node_or_null("%City")
	if city == null:
		problem("The sandbox has no node with the scene-unique name City.")
	return city


## %City of `sandbox` with the given values and every other exported value 0. Null, with the problem reported, when a
## property is missing.
func _city_of(sandbox: Node, values: Dictionary) -> Node:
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
			city.set(name, values[name] if values.has(name) else (0 if WHOLE.has(name) else 0.0))
	return null if missing else city


## The properties the node's script exports, by name, each with the inspector group it sits in:
## {name, type, group}. As spec 007's, 016's and 018's checks read them: shown in the inspector and not a property of a
## plain Node.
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
