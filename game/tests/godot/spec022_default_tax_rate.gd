extends "res://tests/godot/checks.gd"
## Spec 022 - Default tax rate of 5 %.
##
## [Scriptable] AC-3: a City node made from its script starts with its three tax rates at 5 (and its State.Economy with
## them), every other exported value 0, and 5 is what the inspector reverts the rates to (T2). AC-5: a fresh sandbox city
## set to spec 016's city B, tax rates left as the scene has them, pays 390 in taxes at its first month. Also the
## judgeable part of AC-6 [Look]: the sandbox as loaded shows the three rates at 5 in its Economy box.
## AC-4 extends spec 016 AC-21b, which stays the one check that reads the scene's saved values
## (spec016_month_step.gd).
##
## As in spec 015's to 019's checks: every check that needs a sandbox builds its own copy with a save folder of its own;
## the passing of time is %ClockBar.Advance(seconds), 10 seconds a month at 1x. Run headless with a temporary user data folder
## (the xUnit side does):
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec022_default_tax_rate.gd

const CITY_SCRIPT := "res://Entities/City/CityNode.cs"

## Tuning.DefaultTaxRate (T1).
const DEFAULT_TAX_RATE := 5.0

const TAX_RATES: Array[String] = ["EconomyHousingTaxRate", "EconomyCommercialTaxRate", "EconomyIndustryTaxRate"]

## The three rates as the script side names them (Economy module).
const TAX_RATE_VARIABLES: Array[String] = ["housing_tax_rate", "commercial_tax_rate", "industry_tax_rate"]

## City B of spec 016 without its tax rates (AC-5 leaves those as the scene has them). Every other exported value is 0.
const CITY_B_WITHOUT_RATES := {
	"PopulationCount": 100, "HousingBuildingCount": 20,
	"CommercialBuildingCount": 1, "CommercialJobs": 0, "CommercialStock": 0,
	"IndustryBuildingCount": 2, "IndustryJobs": 0,
	"HealthBuildingCount": 0, "HealthStaffCount": 0,
	"EconomyBudget": 1000.0,
}

## Money and percentages are compared within this (spec 016, "Acceptance criteria").
const TOLERANCE := 0.001


# --- AC-3: a new City node ---------------------------------------------------------------------------

func AC3_a_City_node_made_from_its_script_has_the_three_tax_rates_at_5() -> void:
	var city := _new_city()
	if city == null:
		return
	for name in TAX_RATES:
		_expect_rate(city.get(name), "%s of a City node made from %s" % [name, CITY_SCRIPT])
	city.free()


## Restated by spec 035 (C2): a new City node also starts the two utility prices at UtilityImportPrice (15) and
## UtilityExportPrice (5); spec 035's own checks (spec035_utilities.gd, AC-20) read them, so they are left out here.
const UTILITY_PRICES: Array[String] = ["EconomyUtilityImportPrice", "EconomyUtilityExportPrice"]

## Restated by spec 039 (D2): a new City node also starts EconomyOfficeTaxRate at DefaultTaxRate (5); spec 039's own checks
## (spec039_offices.gd, AC-20) read it, so it is left out here.
const OFFICE_TAX_RATE := "EconomyOfficeTaxRate"


func AC3_every_other_exported_value_of_a_new_City_node_is_0() -> void:
	var city := _new_city()
	if city == null:
		return
	var exported := _exported_names(city)
	for name in TAX_RATES:
		if not exported.has(name):
			problem("A City node made from its script does not export %s." % name)
	for name: String in exported:
		if TAX_RATES.has(name) or UTILITY_PRICES.has(name) or name == OFFICE_TAX_RATE:
			continue
		var value: Variant = city.get(name)
		var zero: bool = (typeof(value) == TYPE_INT or typeof(value) == TYPE_FLOAT) and value == 0
		expect(zero, "%s of a City node made from its script is %s; every value other than the three tax rates (and spec 035's two utility prices) starts at 0." % [name, value])
	city.free()


## "its State.Economy holds the same three values". State is not reachable from a check, so the new node is put in a copy
## of the sandbox in place of %City: the sandbox gives its State to the module boxes and to the applied code, and both
## must see 5.
func AC3_the_State_of_a_new_City_node_holds_the_three_rates_at_5_as_the_boxes_show_them() -> void:
	var sandbox := _sandbox_with_a_new_city()
	if sandbox == null or not _refresh_boxes(sandbox):
		return
	for variable in TAX_RATE_VARIABLES:
		expect_eq(_box_value(sandbox, "Economy", variable), "5",
				"Economy box: the value next to %s, with a City node made from its script as %%City" % variable)


func AC3_the_State_of_a_new_City_node_holds_the_three_rates_at_5_as_the_applied_code_reads_them() -> void:
	var sandbox := _sandbox_with_a_new_city()
	var editor := sandbox_editor(sandbox)
	if editor == null:
		return
	var printed := run_once(editor,
			"import Economy\nprint(Economy.housing_tax_rate)\nprint(Economy.commercial_tax_rate)\nprint(Economy.industry_tax_rate)")
	expect_eq(printed, ["5", "5", "5"] as Array[String],
			"What the month printed for the three tax rates, with a City node made from its script as %City")


## T2: "This is also the value the Godot inspector reverts them to." The inspector reverts to the object's own revert
## value when it has one (property_can_revert), and otherwise to the script's default value of the property.
func AC3_T2_the_inspector_reverts_the_three_tax_rates_to_5() -> void:
	var script := load(CITY_SCRIPT) as Script
	var city := _new_city()
	if script == null or city == null:
		if city != null:
			city.free()
		return
	for name in TAX_RATES:
		city.set(name, 12.0)
		var revert: Variant
		var source: String
		if city.property_can_revert(name):
			revert = city.property_get_revert(name)
			source = "property_get_revert"
		else:
			revert = script.get_property_default_value(name)
			source = "the script's default value"
		_expect_rate(revert, "The value the inspector reverts %s to after setting it to 12 (%s)" % [name, source])
	city.free()


# --- AC-5: taxes are paid from the first month ----------------------------------------------------------

func AC5_the_sandbox_city_pays_390_in_taxes_at_its_first_month_with_the_rates_as_the_scene_has_them() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null:
		return
	var missing := false
	for name: String in _exported_names(city):
		if TAX_RATES.has(name):
			continue
		var current: Variant = city.get(name)
		city.set(name, CITY_B_WITHOUT_RATES[name] if CITY_B_WITHOUT_RATES.has(name) else (0 if typeof(current) == TYPE_INT else 0.0))
	for name: String in CITY_B_WITHOUT_RATES:
		if not name in city:
			problem("%%City has no property %s." % name)
			missing = true
	if missing or not advance_clock(sandbox, 10.0):
		return
	var revenue: Variant = city.get("EconomyTaxRevenue")
	expect(typeof(revenue) == TYPE_FLOAT and absf(revenue - 390.0) <= TOLERANCE,
			"After %%ClockBar.Advance(10) with %%City set to city B and the tax rates as the scene has them, EconomyTaxRevenue is %s; expected 390 (5 %% of 2400 salaries, 2400 industry revenue and 3000 commercial revenue)." % [revenue])
	for name in TAX_RATES:
		_expect_rate(city.get(name), "%%City.%s after the first month" % name)


# --- AC-6 [Look]: the one part a check can judge ----------------------------------------------------

func AC6_the_Economy_box_of_the_sandbox_as_loaded_shows_the_three_tax_rates_at_5() -> void:
	var sandbox := open_sandbox()
	if sandbox == null or not _refresh_boxes(sandbox):
		return
	for variable in TAX_RATE_VARIABLES:
		expect_eq(_box_value(sandbox, "Economy", variable), "5", "Economy box of the sandbox as loaded: the value next to %s" % variable)


# --- Helpers ---------------------------------------------------------------------------------------

## A City node made from its script, not from a scene, and not in the tree. Null, with the problem reported, if the script
## cannot make one. The caller frees it.
func _new_city() -> Node:
	if not ResourceLoader.exists(CITY_SCRIPT):
		problem("%s does not exist." % CITY_SCRIPT)
		return null
	var script := load(CITY_SCRIPT) as Script
	if script == null or not script.can_instantiate():
		problem("%s cannot make a node." % CITY_SCRIPT)
		return null
	var city: Variant = script.new()
	if not city is Node:
		problem("%s did not make a Node." % CITY_SCRIPT)
		return null
	return city as Node


## A copy of the sandbox whose %City is a City node made from its script, put in place of the scene's before the sandbox
## enters the tree, with a save folder of its own (as open_sandbox does). Null, with the problem reported, when a part is
## missing.
func _sandbox_with_a_new_city() -> Control:
	var scene := load(SANDBOX_SCENE) as PackedScene
	if scene == null:
		problem("%s is not a scene." % SANDBOX_SCENE)
		return null
	var sandbox := scene.instantiate() as Control
	if sandbox == null:
		problem("The root of %s is not a Control." % SANDBOX_SCENE)
		return null
	var saved := sandbox.get_node_or_null("%City")
	var city := _new_city()
	if saved == null or city == null:
		if saved == null:
			problem("The sandbox has no node with the scene-unique name City.")
		if city != null:
			city.free()
		sandbox.free()
		return null
	var parent := saved.get_parent()
	var index := saved.get_index()
	parent.remove_child(saved)
	saved.free()
	city.name = "City"
	parent.add_child(city)
	parent.move_child(city, index)
	city.owner = sandbox
	city.unique_name_in_owner = true
	for node in sandbox.find_children("*", "", true, false):
		if node.scene_file_path == CODE_EDITOR_SCENE:
			use_own_save_folder(node)
	use_default_window_size()
	root.add_child(sandbox)
	return sandbox


func _city(sandbox: Node) -> Node:
	if sandbox == null:
		return null
	var city := sandbox.get_node_or_null("%City")
	if city == null:
		problem("The sandbox has no node with the scene-unique name City.")
	return city


## The value is a decimal number equal to DEFAULT_TAX_RATE.
func _expect_rate(value: Variant, what: String) -> void:
	expect(typeof(value) == TYPE_FLOAT and absf(value - DEFAULT_TAX_RATE) <= TOLERANCE,
			"%s is %s; expected %s (Tuning.DefaultTaxRate)." % [what, value, DEFAULT_TAX_RATE])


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
