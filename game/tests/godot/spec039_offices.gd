extends "res://tests/godot/spec037_telecom.gd"
## Spec 039 - Offices: office buildings for a higher-level revenue, empty until Education exists. The criteria about the
## game: AC-19 (Offices.expand() on the City stage: budget 7500, a construction site on cell (1, 2) at (20, 0, 40), the
## office model there 4.25 s later), F2 (the office's own model, no collision), AC-20 (a new City node's and the stages'
## OfficesBuildingCount and EconomyOfficeTaxRate, G1's inspector properties and hints, a script reads 5) and AC-21 (the
## Modules panel's Offices section and office_tax_rate in Economy). AC-22 (the sandbox's ten boxes) is in
## spec039_sandbox_boxes.gd, AC-26's City-stage part in spec039_district_colour.gd; the scenes' saved text of AC-20 is read
## by Game/OfficesGameTests.cs; the Scripting criteria are in game/tests/ProjectH.Scripting.Tests (Offices/,
## World/OfficePlacementTests.cs, CodeAssistance/OfficesCodeAssistTests.cs).
##
## This script extends spec 037's checks for their City-stage helpers (_cell, _stage_editor, _run_quiet) and, through
## them, spec 035's (_houses, _expect_same_houses, _new_city, _expect_number, _scene_mesh_bounds), spec 033's (_stage_node,
## _frame, _pass, _expect_kind_at, _live, _node_at, _v) and spec 007's (_section, _unfold, _texts_in, _value_next_to,
## _refresh, _panel_at_zero, _exported, _exported_by_name, _range_of, SECTION_TEXTS). Like them, it runs only its own
## checks (`_run_all` below).
##
## As the spec says:
## - "the City stage, with the starting city" is a new copy of CityStage.tscn (open_city_stage): 20 houses on the first 20
##   cells of the fill order and a budget of 10000; "Run of a main.ai" is run_once (checks.gd);
## - the centre of cell (1, 2) is (20, 0, 40); "4 seconds later (checked at 4.25 s)" is 17 frames of 0.25 s (spec 064);
## - "a new City node" is a node made from CityNode.cs, not from a scene;
## - G1 "like Commercial's": each Offices property has the type, hint and range of its Commercial counterpart, in an
##   inspector group "Offices"; EconomyOfficeTaxRate is in the Economy group, a float from 0 to 100 like
##   EconomyIndustryTaxRate.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec039_offices.gd

const OFFICE := "res://assets/models/buildings/building_office.glb"

## The 21st cell of the fill order, the first free cell with the starting 20 houses.
const OFFICE_CELL := Vector2i(1, 2)

const EXPAND_PROGRAM := "import Offices\nOffices.expand()"

## Spec 039 table H / spec 017: the starting city's budget less one office.
const BUDGET_AFTER_OFFICE := 7500.0

## D2: a new City node's office tax rate, Tuning.DefaultTaxRate.
const OFFICE_TAX_RATE := 5.0

## G1: each Offices property and its Commercial counterpart.
const COUNTERPARTS := {
	"OfficesDemand": "CommercialDemand",
	"OfficesCapacity": "CommercialCapacity",
	"OfficesBuildingCount": "CommercialBuildingCount",
	"OfficesJobs": "CommercialJobs",
	"OfficesRevenue": "CommercialRevenue",
}

const OFFICE_CHECKS: Array[String] = [
	"AC19_right_after_expand_the_budget_is_7500_and_a_site_stands_at_20_0_40",
	"AC19_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells",
	"AC19_four_and_a_quarter_seconds_later_the_site_has_given_way_to_the_office_model_at_20_0_40",
	"F2_the_office_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre",
	"F2_no_CollisionObject3D_under_Buildings_once_the_office_stands",
	"AC20_a_new_City_node_has_OfficesBuildingCount_0_and_EconomyOfficeTaxRate_5",
	"AC20_a_new_City_node_has_every_Offices_value_0",
	"AC20_the_inspector_shows_the_five_Offices_properties_and_EconomyOfficeTaxRate",
	"AC20_G1_each_Offices_property_has_the_type_hint_and_range_of_its_Commercial_counterpart_in_an_Offices_group",
	"AC20_G1_EconomyOfficeTaxRate_is_a_float_from_0_to_100_in_the_Economy_group_like_EconomyIndustryTaxRate",
	"AC20_the_sandbox_and_the_City_stage_load_with_EconomyOfficeTaxRate_5_and_no_office",
	"AC20_a_script_on_the_sandbox_reads_Economy_office_tax_rate_5",
	"AC20_a_script_on_the_City_stage_reads_Economy_office_tax_rate_5",
	"AC21_the_Modules_panel_has_an_Offices_section_right_after_Telecom",
	"AC21_the_Offices_section_lists_the_6_variables_and_the_2_methods_of_AC1",
	"AC21_the_Economy_section_shows_office_tax_rate_right_after_industry_tax_rate",
	"AC21_after_a_run_that_calls_Offices_expand_the_section_shows_building_count_1_at_its_next_refresh",
]


func _run_all() -> void:
	await process_frame
	for check in OFFICE_CHECKS:
		_problems = PackedStringArray()
		use_default_window_size()
		print("##BEGIN|%s" % check)
		call(check)
		_report(check)
		for child in root.get_children():
			child.queue_free()
		await process_frame
		_delete_check_folders()
	if _check_folders_root != "":
		DirAccess.remove_absolute(_check_folders_root)
		DirAccess.remove_absolute(_check_folders_root.get_base_dir())
	print("##DONE|%d|%d" % [_ran, _failed])
	quit(1 if _failed > 0 else 0)


# --- AC-19: Offices.expand() on the City stage -------------------------------------------------------

func AC19_right_after_expand_the_budget_is_7500_and_a_site_stands_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	var city := _stage_node(stage, "City")
	if buildings == null or city == null:
		return
	if not _run_quiet(stage, EXPAND_PROGRAM, "AC-19"):
		return
	var budget: Variant = city.get("EconomyBudget")
	expect((typeof(budget) == TYPE_FLOAT or typeof(budget) == TYPE_INT) and absf(float(budget) - BUDGET_AFTER_OFFICE) <= 0.001,
			"%%City.EconomyBudget right after the Run of Offices.expand(): expected 7500 (10000 less the office's 2500), got %s." % [budget])
	_expect_kind_at(buildings, _cell(OFFICE_CELL), SITE, "Right after the Run of Offices.expand()")
	expect_eq(_live(buildings).size(), 21, "Children of %Buildings right after the Run (20 houses and the office's site)")


func AC19_right_after_expand_the_20_houses_are_the_same_nodes_on_the_same_cells() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	var before := _houses(buildings)
	expect_eq(before.size(), 20, "Setup: houses in %Buildings before the Run")
	if not _run_quiet(stage, EXPAND_PROGRAM, "AC-19"):
		return
	_expect_same_houses(before, "after the Run of Offices.expand()")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings right after the Run")


func AC19_four_and_a_quarter_seconds_later_the_site_has_given_way_to_the_office_model_at_20_0_40() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND_PROGRAM, "AC-19"):
		return
	if not _expect_kind_at(buildings, _cell(OFFICE_CELL), SITE, "Setup: right after the Run"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	_expect_kind_at(buildings, _cell(OFFICE_CELL), OFFICE, "4.25 s after the Run of Offices.expand()")
	var offices := 0
	for child in _live(buildings):
		if child.scene_file_path == OFFICE:
			offices += 1
	expect_eq(offices, 1, "Office models in %Buildings 4.25 s after the Run")
	expect_eq(_houses(buildings).size(), 20, "Houses in %Buildings 4.25 s after the Run")


# --- F2: the office's model ----------------------------------------------------------------------------

## F2, Assets needed: within its 13 x 13 m lot, standing on the ground, origin at the lot centre, like every building model
## (spec 027 AC-16). The model note gives 12.8 x 12.8 x 14.6 m, three or four storeys. Its look is the user's to judge.
func F2_the_office_model_fits_its_lot_stands_on_y_0_and_has_its_origin_at_the_lot_centre() -> void:
	if not ResourceLoader.exists(OFFICE):
		problem("%s does not exist." % OFFICE)
		return
	var scene := load(OFFICE) as PackedScene
	if scene == null:
		problem("%s is not a scene." % OFFICE)
		return
	var bounds := _scene_mesh_bounds(scene)
	if bounds.size == Vector3.ZERO:
		problem("%s has no mesh." % OFFICE)
		return
	expect(bounds.size.x <= LOT, "%s is %.2f m wide on X; at most 13." % [OFFICE, bounds.size.x])
	expect(bounds.size.z <= LOT, "%s is %.2f m wide on Z; at most 13." % [OFFICE, bounds.size.z])
	expect(absf(bounds.position.y) <= 0.05, "%s has its bottom at y = %.3f; expected 0 within 0.05." % [OFFICE, bounds.position.y])
	expect(bounds.size.y >= 10.0 and bounds.size.y <= 20.0, "%s is %.2f m tall; three or four storeys (the note gives 14.6 m)." % [OFFICE, bounds.size.y])
	var centre := bounds.get_center()
	expect(absf(centre.x) <= 0.5 and absf(centre.z) <= 0.5,
			"%s: its meshes are centred on (%.2f, %.2f) in X and Z; the origin is at the lot centre, within 0.5 m." % [OFFICE, centre.x, centre.z])


func F2_no_CollisionObject3D_under_Buildings_once_the_office_stands() -> void:
	var stage := open_city_stage()
	var buildings := _stage_node(stage, "Buildings")
	if buildings == null:
		return
	if not _run_quiet(stage, EXPAND_PROGRAM, "F2"):
		return
	_pass(stage, SITE_SECONDS + FRAME)
	if not _expect_kind_at(buildings, _cell(OFFICE_CELL), OFFICE, "Setup: 4.25 s after the Run"):
		return
	for node in buildings.find_children("*", "CollisionObject3D", true, false):
		problem("%s inside %%Buildings is a %s: buildings have no collision." % [buildings.get_path_to(node), node.get_class()])


# --- AC-20: the City node and the scenes -------------------------------------------------------------

func AC20_a_new_City_node_has_OfficesBuildingCount_0_and_EconomyOfficeTaxRate_5() -> void:
	var city := _new_city()
	if city == null:
		return
	_expect_number(city, "OfficesBuildingCount", 0, TYPE_INT, "a City node made from its script")
	_expect_number(city, "EconomyOfficeTaxRate", OFFICE_TAX_RATE, TYPE_FLOAT, "a City node made from its script")
	city.free()


## G1: "OfficesRevenue (0)", and every other Offices value of a new node is 0 too.
func AC20_a_new_City_node_has_every_Offices_value_0() -> void:
	var city := _new_city()
	if city == null:
		return
	for name: String in COUNTERPARTS:
		var whole := name == "OfficesBuildingCount" or name == "OfficesJobs"
		_expect_number(city, name, 0, TYPE_INT if whole else TYPE_FLOAT, "a City node made from its script")
	city.free()


func AC20_the_inspector_shows_the_five_Offices_properties_and_EconomyOfficeTaxRate() -> void:
	var city := _new_city()
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in ["OfficesDemand", "OfficesCapacity", "OfficesBuildingCount", "OfficesJobs", "OfficesRevenue", "EconomyOfficeTaxRate"]:
		expect(exported.has(name), "A City node made from its script does not show %s in the inspector (no exported property)." % name)
	city.free()


func AC20_G1_each_Offices_property_has_the_type_hint_and_range_of_its_Commercial_counterpart_in_an_Offices_group() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in COUNTERPARTS:
		var counterpart: String = COUNTERPARTS[name]
		if not exported.has(name):
			problem("%%City does not export %s." % name)
			continue
		if not exported.has(counterpart):
			problem("Setup: %%City does not export %s." % counterpart)
			continue
		var mine: Dictionary = exported[name]
		var theirs: Dictionary = exported[counterpart]
		expect_eq(mine["group"], "Offices", "The inspector group of %%City.%s" % name)
		expect_eq(mine["type"], theirs["type"], "The type of %%City.%s (that of %s)" % [name, counterpart])
		expect_eq(mine["hint"], theirs["hint"], "The hint of %%City.%s (that of %s)" % [name, counterpart])
		expect_eq(mine["hint_string"], theirs["hint_string"], "The hint string (range) of %%City.%s (that of %s)" % [name, counterpart])


func AC20_G1_EconomyOfficeTaxRate_is_a_float_from_0_to_100_in_the_Economy_group_like_EconomyIndustryTaxRate() -> void:
	var city := _stage_node(_open_sandbox(), "City")
	if city == null:
		return
	var exported := _exported_by_name(city)
	if not exported.has("EconomyOfficeTaxRate"):
		problem("%City does not export EconomyOfficeTaxRate.")
		return
	var mine: Dictionary = exported["EconomyOfficeTaxRate"]
	expect_eq(mine["group"], "Economy", "The inspector group of %City.EconomyOfficeTaxRate")
	expect_eq(mine["type"], TYPE_FLOAT, "The type of %City.EconomyOfficeTaxRate (3 = float)")
	var limits := _range_of(exported, "EconomyOfficeTaxRate")
	if limits.is_empty():
		return
	expect(is_equal_approx(limits["min"], 0.0) and is_equal_approx(limits["max"], 100.0) and not limits["or_less"] and not limits["or_greater"],
			"%%City.EconomyOfficeTaxRate: expected the range 0 to 100 with neither or_less nor or_greater, got %s to %s (or_less %s, or_greater %s)." % [limits["min"], limits["max_text"], limits["or_less"], limits["or_greater"]])
	if exported.has("EconomyIndustryTaxRate"):
		expect_eq(mine["hint_string"], exported["EconomyIndustryTaxRate"]["hint_string"], "The range of %City.EconomyOfficeTaxRate (that of EconomyIndustryTaxRate)")


func AC20_the_sandbox_and_the_City_stage_load_with_EconomyOfficeTaxRate_5_and_no_office() -> void:
	for holder: Node in [_open_sandbox(), open_city_stage()]:
		var city := _stage_node(holder, "City")
		if city == null:
			continue
		var where := "%%City of %s as loaded" % holder.scene_file_path
		_expect_number(city, "EconomyOfficeTaxRate", OFFICE_TAX_RATE, TYPE_FLOAT, where)
		_expect_number(city, "OfficesBuildingCount", 0, TYPE_INT, where)


func AC20_a_script_on_the_sandbox_reads_Economy_office_tax_rate_5() -> void:
	var editor := _editor_in(_open_sandbox())
	if editor == null:
		return
	expect_eq(run_once(editor, "import Economy\nprint(Economy.office_tax_rate)"), ["5"] as Array[String],
			"What a Run of print(Economy.office_tax_rate) printed on the sandbox")


func AC20_a_script_on_the_City_stage_reads_Economy_office_tax_rate_5() -> void:
	var editor := _stage_editor(open_city_stage())
	if editor == null:
		return
	expect_eq(run_once(editor, "import Economy\nprint(Economy.office_tax_rate)"), ["5"] as Array[String],
			"What a Run of print(Economy.office_tax_rate) printed on the City stage")


# --- AC-21: the Modules panel -------------------------------------------------------------------------

func AC21_the_Modules_panel_has_an_Offices_section_right_after_Telecom() -> void:
	var panel := _unique(_stage_editor(open_city_stage()), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
	var telecom := titles.find("Telecom")
	expect(telecom >= 0 and telecom + 1 < titles.size() and titles[telecom + 1] == "Offices",
			"The sections of %%ModulesPanel are %s: Offices does not come right after Telecom." % [titles])
	expect(titles.count("Offices") == 1, "%%ModulesPanel has %d sections titled Offices." % titles.count("Offices"))


## "listing the variables and methods of AC-1", with every exported value 0: a new city's values (build_cost 2500).
func AC21_the_Offices_section_lists_the_6_variables_and_the_2_methods_of_AC1() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	var section := _section(panel, "Offices")
	if section == null:
		return
	_unfold(section)
	expect_eq(_texts_in(section), _strings(SECTION_TEXTS["Offices"]), "Texts in the unfolded section Offices, in tree order")


func AC21_the_Economy_section_shows_office_tax_rate_right_after_industry_tax_rate() -> void:
	var panel := _unique(_editor_in(_open_sandbox()), "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Economy")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	var texts := _texts_in(section)
	var industry := texts.find("industry_tax_rate")
	expect(industry >= 0 and industry + 2 < texts.size() and texts[industry + 2] == "office_tax_rate",
			"The unfolded Economy section shows %s: office_tax_rate does not come right after industry_tax_rate and its value." % [texts])
	expect_eq(_value_next_to(panel, "Economy", "office_tax_rate"), "5", "Economy: the value next to office_tax_rate on the sandbox as loaded")


func AC21_after_a_run_that_calls_Offices_expand_the_section_shows_building_count_1_at_its_next_refresh() -> void:
	var stage := open_city_stage()
	var editor := _stage_editor(stage)
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	var section := _section(panel, "Offices")
	if section == null:
		return
	_unfold(section)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Offices", "building_count"), "0", "Offices: the value next to building_count before the run")
	var printed := run_once(editor, "import Offices\nprint(Offices.expand())")
	expect_eq(printed, ["true"] as Array[String], "What the run of Offices.expand() printed")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Offices", "building_count"), "1", "Offices: the value next to building_count at the panel's next refresh")
