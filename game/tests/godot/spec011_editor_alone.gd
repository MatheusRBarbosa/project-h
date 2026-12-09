extends "res://tests/godot/checks.gd"
## Spec 011 AC-6 and C4 - the code editor on its own, with no city.
##
## A run of its own, with nothing else in it: SandboxAndEditorWindowTests also reads everything Godot printed during
## this run, and AC-6 says the editor alone "enters the tree with no error".
##
## As the spec says, after unfolding a section it is laid out the way the next frame would.
## Changed by spec 015: Run became Apply ("press Apply" is emitting %ApplyButton's `pressed` signal), and code runs only
## when a month begins, which needs the sandbox's clock. The editor on its own has no clock, so it can apply but never
## runs; the AC-6 checks below see what is left of "Run runs without a city": Apply works without a city, and the
## Modules panel still shows 0. (What C4 means under spec 015 is asked of the context-agent in the RED report.)
## Changed by spec 031: Run is back (%RunButton); without a clock nothing advances, so AC-6 checks only that Run and
## Apply show their start lines. "Press Apply" applies (press_apply in checks.gd stops a playing applied program first).
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
## Restated by spec 051 (C1): nineteen sections, ForeignEvents after NaturalEvents.
## Restated by spec 052 (C1): twenty sections, InternalEvents after ForeignEvents.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec011_editor_alone.gd

const CITY_SCRIPT := "res://Entities/City/CityNode.cs"
const PROGRAM := "import Housing\nHousing.expand()\nprint(Housing.building_count)"

## Spec 006 M1 / CityModules.All: the modules and the script-visible variables of each, in order (with spec 016's three
## and spec 017's build_cost, and spec 019's availability).
const VARIABLES := {
	"Population": ["count", "growth", "happiness", "employment_rate", "needs", "next_need_at", "off_work", "children"], # spec 055 (AC-5, E3); changed by spec 059 (D1); changed by spec 061 (F1)
	"Economy": ["budget", "income", "expenses", "profit", "housing_tax_rate", "commercial_tax_rate", "industry_tax_rate",
			"office_tax_rate", "tax_revenue", "maintenance_cost", "utility_import_price", "utility_export_price",
			"basic_export_price", "intermediate_export_price", "high_tech_export_price", "debt_months", "debt_limit"], # spec 050 A5; spec 068 A5
	"Housing": ["demand", "capacity", "building_count", "availability", "build_cost"],
	"Commercial": ["demand", "capacity", "building_count", "jobs", "revenue", "stock", "build_cost"],
	"Industry": ["demand", "capacity", "building_count", "production", "jobs", "revenue", "build_cost"],
	"Health": ["demand", "capacity", "building_count", "staff_count", "waiting_time", "unattended_patients", "budget",
			"budget_bonus", # changed by spec 059 (D1): right after budget
			"operational_cost", "rooms", "treatment_rate", "build_cost", "needed", "happiness_bonus"], # spec 055
	# Spec 033 D1: the seventh section; the editor alone has no city, so no districts.
	"Administration": ["district_count"],
	# Spec 035 A1, F2: the eighth section (and the two prices in Economy above), as a new CityState has them.
	"Utilities": ["consumption", "production", "imported", "exported", "wasted", "shortage", "supply", "essential_supply",
			"self_supplied", "ordered", "plant_count", "plant_cost", "surplus_mode", "export_revenue",
			"storage_count", "storage_capacity", "stored", "drawn", "storage_cost"], # changed by spec 036 (A1, D2)
	# Spec 037 B1, E1: the ninth section, as a new CityState has it.
	"Telecom": ["tower_count", "tower_cost", "tower_radius", "covered_houses", "coverage", "happiness_bonus", "needed"], # spec 055
	# Spec 039 A1, G2: the tenth section, as a new CityState has it (and office_tax_rate 0 in Economy above, D2).
	"Offices": ["demand", "capacity", "building_count", "jobs", "revenue", "build_cost"],
	# Spec 040 A1, G3: the eleventh section, as a new CityState has it.
	"Security": ["crime", "capacity", "building_count", "staff_count", "car_count", "cars_on_duty", "prison_count", "prison_places",
			"prisoners", "arrests", "let_go", "operational_cost", "build_cost", "prison_cost", "needed", "happiness_bonus", # spec 055
			"budget", "budget_bonus"], # changed by spec 059 (D1)
	# Spec 041 A1, G4: the twelfth section, as a new CityState has it.
	"Emergency": ["capacity", "building_count", "staff_count", "truck_count", "trucks_on_duty", "trucks_busy", "incidents", "fires",
			"fires_put_out", "houses_lost", "operational_cost", "build_cost",
			"budget", "budget_bonus"], # changed by spec 059 (D1)
	# Spec 043 B1, E3: the thirteenth section, as a new CityState has it (every value 0, B4).
	"Education": ["education_level", "uneducated", "basic_educated", "middle_educated", "advanced_educated", "capacity",
			"building_count", "staff_count", "graduates", "operational_cost", "happiness_bonus", # spec 055
			"budget", "budget_bonus", # changed by spec 059 (D1)
			"research_centres", "research_cost", "research_bonus"], # changed by spec 060 (C2)
	# Spec 045 B1, E1: the fourteenth section, as a new CityState has it (B4: 0 but the four constants).
	"Transport": ["line_count", "stop_count", "bus_stop_cost", "metro_station_cost", "bus_stop_radius", "metro_station_radius",
			"covered_houses", "coverage", "happiness_bonus", "needed"], # spec 055
	# Spec 046 B1, E1: the fifteenth section, as a new CityState has it (B3: every value 0).
	"Leisure": ["building_count", "covered_houses", "coverage", "happiness_bonus", "needed"], # spec 055
	# Spec 047 A1, D1: the sixteenth section, as a new CityState has it (A3: the qualities 100, build_cost 2500, every other 0).
	"Environment": ["air_quality", "water_quality", "air_emissions", "water_emissions", "cleaning", "leisure_cleaning", "capacity",
			"sickness_bonus", "building_count", "build_cost"],
	# Spec 048 A1, D1: the seventeenth section, as a new CityState has it (A3: every value 0 but build_cost 2000 and hotel_cost 1500).
	"Tourism": ["tourists", "potential_tourists", "organic_tourists", "paid_tourists", "attraction_tourists", "beds", "revenue",
			"crowding", "happiness_penalty", "campaign_count", "campaign_spending", "capacity", "building_count", "hotel_count",
			"build_cost", "hotel_cost"],
	# Spec 049 A1, D1: the eighteenth section, as a new CityState has it (A2: false 0 0 0 false 0).
	"NaturalEvents": ["earthquake", "earthquake_strength", "earthquake_count", "buildings_lost", "earthquake_forecast",
			"forecast_strength"],
	# Spec 051 A1, C1: the nineteenth section, as a new CityState has it (A3: NORMAL NORMAL 100 5 100).
	"ForeignEvents": ["world_economy", "forecast", "price_factor", "immigrants", "tourism_factor",
			"energy_crisis", "energy_crisis_forecast"], # changed by spec 058 (A1): no energy crisis, none forecast
	# Spec 052 A1, C1: the twentieth section, as a new CityState has it (A2: no event, no forecast).
	"InternalEvents": ["economic_crisis", "crisis_forecast", "production_cut", "outbreak", "outbreak_forecast", "extra_sickness",
			"festival", "festival_forecast"],
}

## Spec 035 A2: the Utilities values of a new CityState that are not 0 (plant_cost is the constant UtilityPlantCost).
## Spec 037 B2: and Telecom's two constants, tower_cost (TelecomTowerCost) and tower_radius (TelecomRadius).
## Changed by spec 036 (A1): and storage_cost, the constant StorageCost.
const NOT_ZERO_TEXTS := {"plant_cost": "2000", "surplus_mode": "SurplusMode.WASTE", "self_supplied": "false", "storage_cost": "1500",
		"tower_cost": "800", "tower_radius": "5", "prison_cost": "4000",
		# Spec 045 B4: Transport's four constants.
		"bus_stop_cost": "200", "metro_station_cost": "2000", "bus_stop_radius": "3", "metro_station_radius": "6",
		# Spec 047 A3: a new city is clean.
		"air_quality": "100", "water_quality": "100",
		# Spec 048 A3: Tourism's hotel_cost (HotelCost).
		"hotel_cost": "1500",
		# Changed by spec 060 (A3): Education's research_cost (ResearchCentreCost).
		"research_cost": "6000",
		# Spec 049 A2: a new city has had no earthquake and none is forecast.
		"earthquake": "false", "earthquake_forecast": "false",
		# Spec 050 A5: every city, new CityState() included, starts its export prices at 50, 120 and 300.
		"basic_export_price": "50", "intermediate_export_price": "120", "high_tech_export_price": "300",
		# Spec 068 A5: debt_limit is the constant -5000.
		"debt_limit": "-5000",
		# Spec 051 A3: a new city's world economy is NORMAL, both factors 100, 5 newcomers.
		"world_economy": "WorldEconomy.NORMAL", "forecast": "WorldEconomy.NORMAL", "price_factor": "100", "immigrants": "5",
		"tourism_factor": "100",
		# Changed by spec 058 (A1): a new city has no energy crisis and none is forecast.
		"energy_crisis": "false", "energy_crisis_forecast": "false",
		# Spec 052 A2: a new city has no internal event and none is forecast.
		"economic_crisis": "false", "crisis_forecast": "false", "outbreak": "false", "outbreak_forecast": "false",
		"festival": "false", "festival_forecast": "false",
		# Spec 055 E3: with no city the panel shows a new CityState's values: no need yet, the first at 150 people.
		"next_need_at": "150", "needed": "false"}

## Spec 017 B2, B5: build_cost is not a value of the city; it is always the module's build cost, with or without a city.
## Spec 039 A2: and Offices' OfficeCost. Spec 040 A2: and Security's StationCost (prison_cost 4000 is in NOT_ZERO_TEXTS).
## Spec 041 A2: and Emergency's FireStationCost. Spec 047 A3: and Environment's CleaningStationCost. Spec 048 A3: and
## Tourism's AttractionCost.
const BUILD_COST_TEXTS := {"Housing": "500", "Commercial": "1000", "Industry": "1500", "Health": "3000", "Offices": "2500",
		"Security": "2500", "Emergency": "2500", "Environment": "2500", "Tourism": "2000"}


func AC6_the_editor_alone_applies_without_a_city() -> void:
	var editor := _open_editor()
	if editor == null:
		return
	expect_eq(_run(editor), [APPLIED_LINE] as Array[String], "Console after the first Apply of Housing.expand() / print(Housing.building_count)")
	expect_eq(_run(editor), [APPLIED_LINE] as Array[String], "Console after the second Apply of the same program")


## Spec 031 ("Changes to earlier specs", spec 011 AC-6): "On the editor alone (no clock bar) nothing advances, so AC-6
## checks only that Run and Apply show their start lines." Run, then (once stopped) Run again.
func AC6_the_editor_alone_runs_without_a_city_and_shows_the_Running_line() -> void:
	var editor := _open_editor()
	var code := _unique(editor, "CodeInput") as CodeEdit
	if code == null:
		return
	code.text = PROGRAM
	if not press_run(editor):
		return
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console after the first Run of Housing.expand() / print(Housing.building_count)")
	press_run(editor)
	expect_eq(console_lines_of(editor), [RUNNING_LINE] as Array[String], "Console after the second Run of the same program")


func AC6_after_applying_the_modules_panel_of_the_editor_alone_shows_building_count_0() -> void:
	var editor := _open_editor()
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	_run(editor)
	_run(editor)
	var housing := _section(panel, "Housing")
	if housing == null:
		return
	_unfold(housing)
	_refresh(panel)
	expect_eq(_value_next_to(housing, "building_count"), "0", "Modules panel, Housing: the value next to building_count after a refresh")


## C4: "the Modules panel shows every value as 0". Since spec 017, every value of the city: build_cost is not one (B5)
## and shows the module's build cost.
func AC6_C4_the_modules_panel_of_the_editor_alone_shows_every_value_as_0() -> void:
	var editor := _open_editor()
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	_refresh(panel)
	for module: String in VARIABLES:
		var section := _section(panel, module)
		if section == null:
			continue
		_unfold(section)
		for variable: String in VARIABLES[module]:
			var expected: String = BUILD_COST_TEXTS[module] if variable == "build_cost" else NOT_ZERO_TEXTS.get(variable, "0")
			expect_eq(_value_next_to(section, variable), expected, "Modules panel, %s: the value next to %s" % [module, variable])


func AC6_the_editor_alone_holds_no_city_node() -> void:
	var editor := _open_editor()
	if editor == null:
		return
	for node: Node in [editor] + editor.find_children("*", "", true, false):
		var script := node.get_script() as Script
		if node.name == "City" or (script != null and script.resource_path == CITY_SCRIPT):
			problem("The code editor on its own holds a city node (%s)." % editor.get_path_to(node))


# --- Helpers ---------------------------------------------------------------------------------------

## A new copy of the code editor on its own, with a save folder of its own (spec 010), added to the scene tree.
func _open_editor() -> Control:
	if not ResourceLoader.exists(CODE_EDITOR_SCENE):
		problem("%s does not exist." % CODE_EDITOR_SCENE)
		return null
	var editor := (load(CODE_EDITOR_SCENE) as PackedScene).instantiate() as Control
	if editor == null:
		problem("The root of %s is not a Control." % CODE_EDITOR_SCENE)
		return null
	use_own_save_folder(editor)
	root.add_child(editor)
	return editor


func _unique(editor: Node, node_name: String) -> Node:
	if editor == null:
		return null
	var node := editor.get_node_or_null("%" + node_name)
	if node == null:
		problem("The code editor has no node with the scene-unique name %s." % node_name)
	return node


## Puts PROGRAM in the code area, presses Apply and returns the console's lines (none when it is empty).
func _run(editor: Node) -> Array[String]:
	var code := _unique(editor, "CodeInput") as CodeEdit
	if code == null:
		return [] as Array[String]
	code.text = PROGRAM
	press_apply(editor)
	return console_lines_of(editor)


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
