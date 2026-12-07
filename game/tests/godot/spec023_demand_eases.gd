extends "res://tests/godot/checks.gd"
## Spec 023 - Demand eases down after expand(), the Godot side: AC-10 [Scriptable].
##
## As in spec 015's to 022's checks: every check that needs a sandbox builds its own copy with a save folder of its own;
## the passing of time is %ClockBar.Advance(seconds), 10 seconds a month at 1x. Run headless with a temporary user data folder
## (the xUnit side does):
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec023_demand_eases.gd

const TAX_RATES: Array[String] = ["EconomyHousingTaxRate", "EconomyCommercialTaxRate", "EconomyIndustryTaxRate"]

## AC-10's city. Every other exported value is 0, except the three tax rates (left as loaded).
const AC10_CITY := {
	"PopulationCount": 100, "PopulationGrowth": 10, "HousingBuildingCount": 22, "HousingDemand": 100.0,
}

const TOLERANCE := 0.001


# --- AC-10: in the sandbox ---------------------------------------------------------------------------

## "%ClockBar.Advance(10): %City's HousingDemand is 50 and PopulationCount 110": the 10 newcomers all find a home in the
## 22 houses (target 0), and the demand moves half the way from 100.
func AC10_with_22_houses_for_110_people_housing_demand_eases_from_100_to_50_in_a_month() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null:
		return
	var missing := false
	for name: String in AC10_CITY:
		if not name in city:
			problem("%%City has no property %s." % name)
			missing = true
	if missing:
		return
	for name: String in _exported_names(city):
		if TAX_RATES.has(name):
			continue
		var current: Variant = city.get(name)
		city.set(name, AC10_CITY[name] if AC10_CITY.has(name) else (0 if typeof(current) == TYPE_INT else 0.0))
	if not advance_clock(sandbox, 10.0):
		return
	var demand: Variant = city.get("HousingDemand")
	expect(typeof(demand) == TYPE_FLOAT and absf(demand - 50.0) <= TOLERANCE,
			"After %%ClockBar.Advance(10), %%City.HousingDemand is %s; expected 50." % [demand])
	expect_eq(city.get("PopulationCount"), 110, "%City.PopulationCount after %ClockBar.Advance(10)")


# --- Helpers ---------------------------------------------------------------------------------------

func _city(sandbox: Node) -> Node:
	if sandbox == null:
		return null
	var city := sandbox.get_node_or_null("%City")
	if city == null:
		problem("The sandbox has no node with the scene-unique name City.")
	return city


## The names of the properties the node's script exports: shown in the inspector and not a property of a plain Node, nor a
## group or category.
func _exported_names(node: Node) -> Array[String]:
	var plain := {}
	var bare := Node.new()
	for property: Dictionary in bare.get_property_list():
		plain[property["name"]] = true
	bare.free()

	var names: Array[String] = []
	for property: Dictionary in node.get_property_list():
		var usage: int = property["usage"]
		var name: String = property["name"]
		if usage & (PROPERTY_USAGE_CATEGORY | PROPERTY_USAGE_GROUP | PROPERTY_USAGE_SUBGROUP):
			continue
		if usage & PROPERTY_USAGE_EDITOR and not plain.has(name) and not names.has(name):
			names.append(name)
	return names
