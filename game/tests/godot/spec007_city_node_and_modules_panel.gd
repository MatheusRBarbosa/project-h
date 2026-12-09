extends "res://tests/godot/checks.gd"
## Spec 007 - City-state node and modules panel.
##
## [Scriptable]: the city node %City (AC-4 to AC-9, AC-30, AC-31) and the modules panel %ModulesPanel
## (AC-12 to AC-18).
## [Look, values Scriptable]: the values of AC-20. Such a check passing means the value is right, not that
## the screen looks right.
##
## Changed by spec 015, then by spec 031: "press Run" is pressing %RunButton and advancing the clock until the run ends
## (run_once in checks.gd); what the run printed is the console's lines after `Running main.ai once.`. A Parse
## error is found by Apply, so that check reads the console right after Apply. "refresh" is calling
## `%ModulesPanel.Refresh()`, and texts in the panel are the visible labels under %ModulesPanel, in tree
## order. A check cannot wait for a frame, so after unfolding a section it lays the section out the way the
## next frame would (a FoldableContainer shows or hides what it holds when it sorts its children). A folded
## section shows nothing but its title.
##
## Changed by spec 011 ("Changes to earlier specs"): %City is in the sandbox (res://Stages/Sandbox/Sandbox.tscn).
## AC-4, AC-5, AC-6, AC-30 and AC-31 are read on the sandbox's %City; AC-7, AC-8, AC-9 and AC-14 to AC-17 (and the
## AC-20 checks that set the city to 0) build a copy of the sandbox and use its %City and the editor inside it,
## %CodeEditor, reached through %CodeEditorWindow. The checks that do not touch the city still build the code editor on its own (spec 011 C4).
##
## Restated by spec 050 (G2, G3, A5): the Industry group gains IndustryIntermediateCount and IndustryHighTechCount right
## after IndustryBuildingCount; the Modules panel's Economy section gains the three export prices (a new city's 50, 120
## and 300, which no inspector property holds), Commercial's stock_of(tier) and sold(tier), and Industry's methods become
## expand(tier?), contract(tier?) and the six readings.
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
## Restated by spec 052 (C1, AC-15): twenty sections, InternalEvents after ForeignEvents, with its eight variables and no
## methods; the checks named after nineteen sections are renamed after twenty.
##
## Restated by spec 051 (C1, AC-12, AC-14): nineteen sections, ForeignEvents after NaturalEvents, with its five variables and
## no methods; the checks named after eighteen sections are renamed after nineteen.
##
## Restated by spec 067 (L1 to L4, D-180; amends P4 and AC-20): a value too long to sit beside its name is no longer cut with
## "…" but moves to a line of its own under the name, in full; only a value that does not fit even there is cut with "…" at its
## right end. AC20_values_..._cut_off_with_an_ellipsis below still holds as written (every value label right-aligned, trimmed
## with an ellipsis when too long for its label); when a value moves below its name is checked in spec067_long_values.gd. The
## checks here read a value as the label right after its name, so the name label stays before its value label in tree order.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec007_city_node_and_modules_panel.gd

const EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"
const CITY_SCRIPT := "res://Entities/City/CityNode.cs"

## N2: the six inspector groups, in order, and the exported properties of each. Spec 016 AC-21 adds
## PopulationEmploymentRate, CommercialStock and IndustryRevenue, each in its module's group; spec 018 AC-15 adds
## HealthRooms and HealthTreatmentRate to the Health group; spec 019 adds HousingAvailability to the Housing group.
## Spec 035 F1 adds EconomyUtilityImportPrice and EconomyUtilityExportPrice after EconomyMaintenanceCost, and a seventh
## group, "Utilities", after Health, with UtilitiesPlantCount.
## Spec 039 G1 adds EconomyOfficeTaxRate to the Economy group (its place there is not specified) and the five Offices
## properties "like Commercial's", read here as a group "Offices" of their own. Where that group sits is not specified, so
## AC4_properties_sit_in_groups_... checks the other groups' order without it.
## Spec 040 G2 adds the five Security properties "like Health's", read here as a group "Security" of their own (Health's
## are in the group Health); its place is not specified either, so it is left out of that order too.
## Spec 041 G3 adds the three Emergency properties "like Health's", read here as a group "Emergency" of their own; its place
## is not specified either, so it is left out of that order too.
## Spec 043 E2 adds the seven Education properties "with the types and hints of their Health counterparts", in a group
## "Education" after Emergency's; since Emergency's place is not specified, Education is left out of that order too
## (spec043_education.gd checks that it comes right after Emergency's).
## Spec 047 C2, AC-9 adds EnvironmentStationCount, alone in a group "Environment" in module order (after Education's);
## left out of that order like Education (spec047_environment.gd checks that it comes right after Education's).
## Spec 048 C2, AC-13 adds TourismAttractionCount and TourismHotelCount in a group "Tourism" in module order (after
## Environment's); left out of that order likewise (spec048_tourism.gd checks that it comes right after Environment's).
const MODULES: Array[String] = ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Utilities", "Offices",
		"Security", "Emergency", "Education", "Environment", "Tourism"]
## Spec 033 D1: the Modules panel's sections, the modules of CityModules.All in order: the six inspector groups and then
## Administration, which has no inspector property (A6). Spec 035 F2: then Utilities. Spec 037 E1: then Telecom, which
## has no inspector property either (B5). Spec 039 G2: then Offices. Spec 040 G3: then Security. Spec 041 G4: then Emergency.
## Spec 043 E3: then Education. Spec 045 E1: then Transport, which has no inspector property (B7). Spec 046 E1: then Leisure,
## which has none either (B6). Spec 047 D1: then Environment. Spec 048 D1: then Tourism. Spec 049 D1: then NaturalEvents,
## which has no inspector property (C3). Spec 051 C1: then ForeignEvents, which has none either (C4). Spec 052 C1: then
## InternalEvents, which has none either (C4).
const SECTIONS: Array[String] = ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities",
		"Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents",
		"ForeignEvents", "InternalEvents"]
const PROPERTIES := {
	"Population": ["PopulationCount", "PopulationGrowth", "PopulationHappiness", "PopulationEmploymentRate"],
	"Economy": ["EconomyBudget", "EconomyIncome", "EconomyExpenses", "EconomyHousingTaxRate", "EconomyCommercialTaxRate",
			"EconomyIndustryTaxRate", "EconomyTaxRevenue", "EconomyMaintenanceCost", "EconomyUtilityImportPrice",
			"EconomyUtilityExportPrice", "EconomyOfficeTaxRate"],
	"Housing": ["HousingDemand", "HousingCapacity", "HousingBuildingCount", "HousingAvailability"],
	"Commercial": ["CommercialDemand", "CommercialCapacity", "CommercialBuildingCount", "CommercialJobs", "CommercialRevenue",
			"CommercialStock"],
	# Restated by spec 050 (G2): the two upper-tier counts right after IndustryBuildingCount.
	"Industry": ["IndustryDemand", "IndustryCapacity", "IndustryBuildingCount", "IndustryIntermediateCount", "IndustryHighTechCount",
			"IndustryProduction", "IndustryJobs", "IndustryRevenue"],
	# Changed by spec 059 (B2): HealthBaseSalary is removed; HealthBaseCost stays.
	"Health": ["HealthDemand", "HealthCapacity", "HealthBuildingCount", "HealthStaffCount", "HealthWaitingTime",
			"HealthUnattendedPatients", "HealthBudget", "HealthBaseCost", "HealthRooms", "HealthTreatmentRate"],
	"Utilities": ["UtilitiesPlantCount", "UtilitiesStorageCount"], # changed by spec 036 (D1): right after UtilitiesPlantCount
	# Spec 039 G1.
	"Offices": ["OfficesDemand", "OfficesCapacity", "OfficesBuildingCount", "OfficesJobs", "OfficesRevenue"],
	# Spec 040 G2.
	"Security": ["SecurityCrime", "SecurityCapacity", "SecurityBuildingCount", "SecurityStaffCount", "SecurityPrisonCount"],
	# Spec 041 G3.
	"Emergency": ["EmergencyCapacity", "EmergencyBuildingCount", "EmergencyStaffCount"],
	# Spec 043 E2.
	"Education": ["EducationCapacity", "EducationBasicSchools", "EducationMiddleSchools", "EducationAdvancedSchools",
			"EducationBasicTeachers", "EducationMiddleTeachers", "EducationAdvancedTeachers",
			"EducationResearchCentres"], # changed by spec 060 (C1): after EducationAdvancedTeachers
	# Spec 047 C2, AC-9.
	"Environment": ["EnvironmentStationCount"],
	# Spec 048 C2, AC-13.
	"Tourism": ["TourismAttractionCount", "TourismHotelCount"],
}

## The whole values of spec 006 M1, spec 016 (Commercial.Stock), spec 018 (Health.Rooms), spec 019
## (Housing.Availability) and spec 035 (Utilities.PlantCount, "whole numbers from 0, like the other counts"): `int`.
## Spec 039 G1: OfficesBuildingCount and OfficesJobs take the hints of CommercialBuildingCount and CommercialJobs.
## Every other property is a `float` (C# double).
const WHOLE: Array[String] = ["PopulationCount", "PopulationGrowth", "HousingBuildingCount", "CommercialBuildingCount",
		"CommercialJobs", "IndustryBuildingCount", "IndustryJobs", "HealthBuildingCount", "HealthStaffCount",
		"HealthUnattendedPatients", "CommercialStock", "HealthRooms", "HousingAvailability", "UtilitiesPlantCount", "UtilitiesStorageCount",
		"OfficesBuildingCount", "OfficesJobs", "SecurityBuildingCount", "SecurityStaffCount", "SecurityPrisonCount",
		"EmergencyBuildingCount", "EmergencyStaffCount", "EducationBasicSchools", "EducationMiddleSchools", "EducationAdvancedSchools",
		"EducationBasicTeachers", "EducationMiddleTeachers", "EducationAdvancedTeachers", "EnvironmentStationCount",
		"TourismAttractionCount", "TourismHotelCount", "IndustryIntermediateCount", "IndustryHighTechCount",
		"EducationResearchCentres"] # changed by spec 060 (C1)

## N2: the `float` properties the inspector cannot set below 0. Spec 035 F1: the two utility prices, "not below 0 with no
## upper limit, like Health's base cost and base salary". Changed by spec 059 (B2): HealthBaseSalary is removed.
const NOT_BELOW_ZERO: Array[String] = ["HealthBudget", "HealthBaseCost", "EconomyUtilityImportPrice",
		"EconomyUtilityExportPrice"]

## Spec 039 G1: EconomyOfficeTaxRate is "a percentage, 0 to 100, like EconomyIndustryTaxRate".
const TAX_RATES: Array[String] = ["EconomyHousingTaxRate", "EconomyCommercialTaxRate", "EconomyIndustryTaxRate", "EconomyOfficeTaxRate"]

const INT_MAX := 2147483647

## AC-14: the visible label texts of each unfolded section, in tree order, with every value 0. Spec 017 adds build_cost
## last among the variables of Housing, Commercial, Industry and Health; it is not a value of the city (B5), so it shows
## the module's build cost.
const SECTION_TEXTS := {
	# Spec 055 (AC-5, E3): needs are no inspector property (A4), so they are a new city's: 0 and 150.
	"Population": ["count", "0", "growth", "0", "happiness", "0", "employment_rate", "0", "needs", "0", "next_need_at", "150",
			"off_work", "0", "children", "0"], # changed by spec 059 (D1): off_work last; changed by spec 061 (F1): children last
	"Economy": ["budget", "0", "income", "0", "expenses", "0", "profit", "0", "housing_tax_rate", "0",
			"commercial_tax_rate", "0", "industry_tax_rate", "0", "office_tax_rate", "0", "tax_revenue", "0", "maintenance_cost", "0",
			"utility_import_price", "0", "utility_export_price", "0",
			# Spec 050 A5, G3: the three export prices, which no inspector property holds: a new city's.
			"basic_export_price", "50", "intermediate_export_price", "120", "high_tech_export_price", "300",
			# Spec 068 A5: no inspector property; a new city's count 0 and the constant -5000.
			"debt_months", "0", "debt_limit", "-5000",
			"set_tax_rate(module, rate)", "set_budget(module, amount)"],
	"Housing": ["demand", "0", "capacity", "0", "building_count", "0", "availability", "0", "build_cost", "500", "expand()",
			"contract()"],
	"Commercial": ["demand", "0", "capacity", "0", "building_count", "0", "jobs", "0", "revenue", "0", "stock", "0",
			"build_cost", "1000", "expand()", "contract()",
			"stock_of(tier)", "sold(tier)"], # spec 050 G3
	"Industry": ["demand", "0", "capacity", "0", "building_count", "0", "production", "0", "jobs", "0", "revenue", "0",
			"build_cost", "1500",
			# Spec 050 G3: the tier parameter, optional on expand and contract.
			"expand(tier?)", "contract(tier?)", "buildings(tier)", "workers(tier)", "output(tier)", "exported(tier)",
			"tier_demand(tier)", "cost(tier)"],
	"Health": ["demand", "0", "capacity", "0", "building_count", "0", "staff_count", "0", "waiting_time", "0",
			"unattended_patients", "0", "budget", "0", "budget_bonus", "0", # changed by spec 059 (D1): budget_bonus after budget
			"operational_cost", "0", "rooms", "0", "treatment_rate", "0",
			"build_cost", "3000", "needed", "false", "happiness_bonus", "0", # spec 055
			# Spec 056 D1: the optional cell of A1's build methods, shown with "?".
			"expand(x?, z?)", "contract()", "hire_staff()", "fire_staff()"],
	# Spec 033 D1, AC-22.
	"Administration": ["district_count", "0", "create_district(name, x1, z1, x2, z2, ...zones)", "set_zones(name, ...zones)",
			"houses_in_range(x, z, radius)"], # spec 056 C2, D1
	# Spec 035 F2, AC-21: no month has passed, so the values a new city has (A2): plant_cost is the constant 2000.
	"Utilities": ["consumption", "0", "production", "0", "imported", "0", "exported", "0", "wasted", "0", "shortage", "0",
			"supply", "0", "essential_supply", "0", "self_supplied", "false", "ordered", "0", "plant_count", "0",
			"plant_cost", "2000", "surplus_mode", "SurplusMode.WASTE", "export_revenue", "0",
			# Changed by spec 036 (A1, A2, D2): the five storage variables (storage_cost the constant 1500) and two methods.
			"storage_count", "0", "storage_capacity", "0", "stored", "0", "drawn", "0", "storage_cost", "1500",
			"build_plant(x?, z?)", "remove_plant()", "buy(amount)", "set_surplus(mode)", # spec 056 D1: build_plant(x?, z?)
			"build_storage(x?, z?)", "remove_storage()"],
	# Spec 037 E1, AC-26: a new city's values (B2): tower_cost and tower_radius are the constants 800 and 5.
	"Telecom": ["tower_count", "0", "tower_cost", "800", "tower_radius", "5", "covered_houses", "0", "coverage", "0",
			"happiness_bonus", "0", "needed", "false", # spec 055
			"expand()", "contract()", "build_tower(x, z)", "remove_tower(x, z)",
			"houses_in_range(x, z)"], # spec 056 C1, D1
	# Spec 039 G2, AC-21: a new city's values (A2): build_cost is the constant 2500. Economy shows office_tax_rate (D1).
	"Offices": ["demand", "0", "capacity", "0", "building_count", "0", "jobs", "0", "revenue", "0", "build_cost", "2500",
			"expand()", "contract()"],
	# Spec 040 G3, AC-28: a new city's values (A2): build_cost and prison_cost are the constants 2500 and 4000.
	"Security": ["crime", "0", "capacity", "0", "building_count", "0", "staff_count", "0", "car_count", "0", "cars_on_duty", "0",
			"prison_count", "0", "prison_places", "0", "prisoners", "0", "arrests", "0", "let_go", "0", "operational_cost", "0",
			"build_cost", "2500", "prison_cost", "4000", "needed", "false", "happiness_bonus", "0", # spec 055
			"budget", "0", "budget_bonus", "0", # changed by spec 059 (D1)
			"expand(x?, z?)", "contract()", "hire_staff()", "fire_staff()", "build_prison(x?, z?)", "remove_prison()"], # spec 056 D1
	# Spec 041 G4, AC-26: a new city's values (A2): build_cost is the constant 2500.
	"Emergency": ["capacity", "0", "building_count", "0", "staff_count", "0", "truck_count", "0", "trucks_on_duty", "0",
			"trucks_busy", "0", "incidents", "0", "fires", "0", "fires_put_out", "0", "houses_lost", "0", "operational_cost", "0",
			"build_cost", "2500",
			"budget", "0", "budget_bonus", "0", # changed by spec 059 (D1)
			"expand(x?, z?)", "contract()", "hire_staff()", "fire_staff()", "prioritize(id)", "incident_id(index)", "incident_stage(id)", # spec 056 D1
			"incident_has_truck(id)"],
	# Spec 043 E3, AC-26: a new city's values, every one 0 (B4).
	"Education": ["education_level", "0", "uneducated", "0", "basic_educated", "0", "middle_educated", "0", "advanced_educated", "0",
			"capacity", "0", "building_count", "0", "staff_count", "0", "graduates", "0", "operational_cost", "0",
			"happiness_bonus", "0", # spec 055
			"budget", "0", "budget_bonus", "0", # changed by spec 059 (D1)
			"research_centres", "0", "research_cost", "6000", "research_bonus", "0", # changed by spec 060 (C2, AC-12)
			"build_school(level, x?, z?)", "remove_school(level)", # spec 056 D1: build_school(level, x?, z?)
			 "hire_staff(level)", "fire_staff(level)", "schools(level)", "seats(level)",
			"students(level)", "teachers(level)", "school_cost(level)",
			"build_research_centre(x?, z?)", "remove_research_centre()"], # changed by spec 060 (C2, AC-12)
	# Spec 045 E1, AC-28: a new city's values (B4): every one 0 but the four constants 200, 2000, 3 and 6.
	"Transport": ["line_count", "0", "stop_count", "0", "bus_stop_cost", "200", "metro_station_cost", "2000", "bus_stop_radius", "3",
			"metro_station_radius", "6", "covered_houses", "0", "coverage", "0", "happiness_bonus", "0", "needed", "false", # spec 055
			"create_line(name, mode)", "remove_line(name)", "add_stop(name, x, z)", "remove_stop(name, x, z)", "line_name(index)",
			"line_mode(name)", "line_stop_count(name)", "stop_x(name, index)", "stop_z(name, index)",
			"houses_in_range(mode, x, z)"], # spec 056 C1, D1
	# Spec 046 E1, AC-28: a new city's values (B3): every one 0.
	"Leisure": ["building_count", "0", "covered_houses", "0", "coverage", "0", "happiness_bonus", "0", "needed", "false", # spec 055
			"build(type, x, z)", "remove(x, z)", "expand(type)", "contract(type)", "count(type)", "cost(type)", "radius(type)",
			"houses_in_range(type, x, z)"], # spec 056 C1, D1
	# Spec 047 D1, AC-13: a new city's values (A3): the qualities 100 (pollution is no property, so setting every value to 0
	# leaves the city clean), build_cost the constant 2500, every other value 0.
	"Environment": ["air_quality", "100", "water_quality", "100", "air_emissions", "0", "water_emissions", "0", "cleaning", "0",
			"leisure_cleaning", "0", "capacity", "0", "sickness_bonus", "0", "building_count", "0", "build_cost", "2500",
			"expand(x?, z?)", "contract()"], # spec 056 D1
	# Spec 048 D1, AC-14: a new city's values (A3): every one 0 but build_cost 2000 and hotel_cost 1500.
	"Tourism": ["tourists", "0", "potential_tourists", "0", "organic_tourists", "0", "paid_tourists", "0", "attraction_tourists", "0",
			"beds", "0", "revenue", "0", "crowding", "0", "happiness_penalty", "0", "campaign_count", "0", "campaign_spending", "0",
			"capacity", "0", "building_count", "0", "hotel_count", "0", "build_cost", "2000", "hotel_cost", "1500",
			"expand(x?, z?)", "contract()", "build_hotel(x?, z?)", "remove_hotel()", "start_campaign(value)"], # spec 056 D1
	# Spec 049 D1, AC-22: a new city's values (A2): false 0 0 0 false 0; no methods.
	"NaturalEvents": ["earthquake", "false", "earthquake_strength", "0", "earthquake_count", "0", "buildings_lost", "0",
			"earthquake_forecast", "false", "forecast_strength", "0"],
	# Spec 051 C1, AC-12: a new city's values (A3): NORMAL, NORMAL, 100, 5, 100; no methods.
	"ForeignEvents": ["world_economy", "WorldEconomy.NORMAL", "forecast", "WorldEconomy.NORMAL", "price_factor", "100",
			"immigrants", "5", "tourism_factor", "100",
			"energy_crisis", "false", "energy_crisis_forecast", "false"], # changed by spec 058 (A1): no energy crisis, none forecast
	# Spec 052 C1, AC-15: a new city's values (A2): no event and no forecast; no methods.
	"InternalEvents": ["economic_crisis", "false", "crisis_forecast", "false", "production_cut", "0", "outbreak", "false",
			"outbreak_forecast", "false", "extra_sickness", "0", "festival", "false", "festival_forecast", "false"],
}

## How many variables each module has (spec 006 M1, plus one each for Population, Commercial and Industry from
## spec 016, plus build_cost for Housing, Commercial, Industry and Health from spec 017, plus rooms and treatment_rate
## for Health from spec 018, plus availability for Housing from spec 019): the first 2 x that many labels of a section are name, value, name, value ...; the labels
## after them are methods.
## Changed by spec 055 (AC-5): Population 6, Health 13, Telecom 7, Security 16, Education 11, Transport 10, Leisure 5.
## Restated by spec 068 (A5): Economy 17 (debt_months and debt_limit).
## Changed by spec 036 (A1): Utilities 19 (storage_count, storage_capacity, stored, drawn, storage_cost).
## Changed by spec 058 (A1): ForeignEvents 7 (energy_crisis, energy_crisis_forecast).
## Changed by spec 059 (D1): Population 7 (off_work), Health 14 (budget_bonus), Security 18, Emergency 14 and Education 13
## (budget, budget_bonus).
## Changed by spec 061 (F1): Population 8 (children).
const VARIABLE_COUNT := {"Population": 8, "Economy": 17, "Housing": 5, "Commercial": 7, "Industry": 7, "Health": 14, "Administration": 1,
		"Utilities": 19, "Telecom": 7, "Offices": 6, "Security": 18, "Emergency": 14, "Education": 16, # changed by spec 060 (C2): Education 16
		"Transport": 10, "Leisure": 5, "Environment": 10, "Tourism": 16, "NaturalEvents": 6, "ForeignEvents": 7,
		"InternalEvents": 8}

## The city of spec 006 AC-1, as the node's properties.
const SPEC006_AC1_CITY := {
	"PopulationCount": 1200, "PopulationGrowth": 15, "PopulationHappiness": 72.5,
	"EconomyBudget": 5000.0, "EconomyIncome": 900.0, "EconomyExpenses": 650.0, "EconomyHousingTaxRate": 10.0,
	"EconomyCommercialTaxRate": 12.5, "EconomyIndustryTaxRate": 8.0, "EconomyTaxRevenue": 300.0, "EconomyMaintenanceCost": 120.0,
	"HousingDemand": 40.0, "HousingCapacity": 85.0, "HousingBuildingCount": 30,
	"CommercialDemand": 25.0, "CommercialCapacity": 60.0, "CommercialBuildingCount": 12, "CommercialJobs": 340, "CommercialRevenue": 410.5,
	"IndustryDemand": 18.0, "IndustryCapacity": 70.0, "IndustryBuildingCount": 6, "IndustryProduction": 950.0, "IndustryJobs": 210,
	"HealthDemand": 33.0, "HealthCapacity": 90.0, "HealthBuildingCount": 2, "HealthStaffCount": 14, "HealthWaitingTime": 3.5,
	"HealthUnattendedPatients": 7, "HealthBudget": 200.0, "HealthBaseCost": 1000.0, # changed by spec 059 (B2): no HealthBaseSalary
	# Spec 016: not in spec 006 AC-1's city, so 0 ("every other value 0").
	"PopulationEmploymentRate": 0.0, "CommercialStock": 0, "IndustryRevenue": 0.0,
	# Spec 018: not in spec 006 AC-1's city either, so 0.
	"HealthRooms": 0, "HealthTreatmentRate": 0.0,
	# Spec 019: not in spec 006 AC-1's city either, so 0.
	"HousingAvailability": 0,
	# Spec 035: not in spec 006 AC-1's city either, so 0.
	"EconomyUtilityImportPrice": 0.0, "EconomyUtilityExportPrice": 0.0, "UtilitiesPlantCount": 0,
	# Spec 036 D1: not in spec 006 AC-1's city either, so 0.
	"UtilitiesStorageCount": 0,
	# Spec 039: not in spec 006 AC-1's city either, so 0.
	"EconomyOfficeTaxRate": 0.0, "OfficesDemand": 0.0, "OfficesCapacity": 0.0, "OfficesBuildingCount": 0, "OfficesJobs": 0,
	"OfficesRevenue": 0.0,
	# Spec 040: not in spec 006 AC-1's city either, so 0.
	"SecurityCrime": 0.0, "SecurityCapacity": 0.0, "SecurityBuildingCount": 0, "SecurityStaffCount": 0, "SecurityPrisonCount": 0,
	# Spec 041: not in spec 006 AC-1's city either, so 0.
	"EmergencyCapacity": 0.0, "EmergencyBuildingCount": 0, "EmergencyStaffCount": 0,
	# Spec 043: not in spec 006 AC-1's city either, so 0.
	"EducationCapacity": 0.0, "EducationBasicSchools": 0, "EducationMiddleSchools": 0, "EducationAdvancedSchools": 0,
	"EducationBasicTeachers": 0, "EducationMiddleTeachers": 0, "EducationAdvancedTeachers": 0,
	"EducationResearchCentres": 0, # changed by spec 060 (C1)
	# Spec 047: not in spec 006 AC-1's city either, so 0.
	"EnvironmentStationCount": 0,
	# Spec 048: not in spec 006 AC-1's city either, so 0.
	"TourismAttractionCount": 0, "TourismHotelCount": 0,
	# Spec 050: not in spec 006 AC-1's city either, so 0.
	"IndustryIntermediateCount": 0, "IndustryHighTechCount": 0,
}

# Look values (spec 003's named colours and spec 007's table).
const TEXT := "#1D1D1F"
const SECONDARY_TEXT := "#6E6E73"
const TAB_FILL := "#E8E8ED"
const SURFACE := "#FFFFFF"
const TITLE_HOVER_RADIUS := 6
const CONTENT_RADIUS := 8
const SECTION_TITLE_SIZE := 14
const MEMBER_TEXT_SIZE := 13
const REGULAR := 400
const SEMI_BOLD := 600
const CODE_FONT_FAMILIES: Array[String] = ["JetBrains Mono", "JetBrains Mono NL"]


# --- City node: what it is and what it exports (AC-4, AC-5, AC-6, AC-31) ---------------------------

func AC4_city_is_a_scene_unique_Node_with_the_CityNode_script() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	expect_eq(city.get_class(), "Node", "Node type of %City")
	var script := city.get_script() as Script
	expect_eq(script.resource_path if script != null else "(no script)", CITY_SCRIPT, "Script of %City")


## Spec 016 AC-21: N2's 33 and the three of spec 016, 36 in all; spec 018 AC-15 adds two, 38 in all; spec 019 adds
## HousingAvailability, 39 in all.
func AC4_exported_properties_are_exactly_those_of_N2_and_spec_016_each_once() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	var names: Array[String] = []
	for property: Dictionary in _exported(city):
		names.append(property["name"])
	var expected: Array[String] = _all_property_names()

	var missing: Array[String] = []
	for name in expected:
		if not names.has(name):
			missing.append(name)
	var extra: Array[String] = []
	var twice: Array[String] = []
	for name in names:
		if not expected.has(name) and not extra.has(name):
			extra.append(name)
		if names.count(name) > 1 and not twice.has(name):
			twice.append(name)
	expect(missing.is_empty(), "%%City does not export: %s." % ", ".join(PackedStringArray(missing)))
	expect(extra.is_empty(), "%%City exports properties N2 does not list: %s." % ", ".join(PackedStringArray(extra)))
	expect(twice.is_empty(), "%%City exports these more than once: %s." % ", ".join(PackedStringArray(twice)))


func AC4_whole_values_are_int_and_the_others_float() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name in _all_property_names():
		if not exported.has(name):
			problem("%%City does not export %s." % name)
			continue
		var wanted := TYPE_INT if WHOLE.has(name) else TYPE_FLOAT
		var actual: int = exported[name]["type"]
		if actual != wanted:
			problem("%%City.%s: expected the type %s, got %s." % [name, type_string(wanted), type_string(actual)])


## Restated by spec 035 (F1): seven groups, "Utilities" after Health. Restated by spec 039 (G1): an eighth group, "Offices",
## whose place the spec does not state: the seven keep their order, and "Offices" is there once. Restated by spec 040 (G2):
## a ninth group, "Security", whose place is not stated either: likewise there once and left out of the order. Restated by
## spec 041 (G3): a tenth group, "Emergency", likewise. Restated by spec 043 (E2): an eleventh, "Education", after
## Emergency's (spec043_education.gd checks that), likewise left out of the order here. Restated by spec 047 (C2, AC-9): a
## twelfth, "Environment", after Education's (spec047_environment.gd checks that), likewise left out of the order here.
## Restated by spec 048 (C2, AC-13): a thirteenth, "Tourism", after Environment's (spec048_tourism.gd checks that), likewise
## left out of the order here.
func AC4_properties_sit_in_groups_named_and_ordered_like_the_modules() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	var exported := _exported(city)
	var order: Array[String] = []
	for property: Dictionary in exported:
		var group: String = property["group"]
		if order.is_empty() or order[-1] != group:
			order.append(group)
		var name: String = property["name"]
		for module: String in MODULES:
			if PROPERTIES[module].has(name) and group != module:
				problem("%%City.%s is in the inspector group \"%s\", expected \"%s\"." % [name, group, module])
	expect_eq(order.count("Offices"), 1, "Inspector groups named Offices among %s" % [order])
	expect_eq(order.count("Security"), 1, "Inspector groups named Security among %s" % [order])
	expect_eq(order.count("Emergency"), 1, "Inspector groups named Emergency among %s" % [order])
	expect_eq(order.count("Education"), 1, "Inspector groups named Education among %s" % [order])
	expect_eq(order.count("Environment"), 1, "Inspector groups named Environment among %s" % [order])
	expect_eq(order.count("Tourism"), 1, "Inspector groups named Tourism among %s" % [order])
	var unplaced: Array[String] = ["Offices", "Security", "Emergency", "Education", "Environment", "Tourism"]
	var without_offices: Array[String] = []
	for group in order:
		if not unplaced.has(group):
			without_offices.append(group)
	var modules_without_offices: Array[String] = []
	for group in MODULES:
		if not unplaced.has(group):
			modules_without_offices.append(group)
	expect_eq(without_offices, modules_without_offices, "The inspector groups of %City's exported properties other than Offices, Security, Emergency, Education, Environment and Tourism, in order")


func AC4_profit_and_operational_cost_have_no_exported_property() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	for property: Dictionary in _exported(city):
		var name: String = property["name"]
		if name.containsn("profit") or name.containsn("operational"):
			problem("%%City exports %s: the calculated values (profit, operational cost) have no exported property." % name)


func AC5_whole_values_and_the_three_health_amounts_cannot_go_below_0() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in WHOLE + NOT_BELOW_ZERO:
		var limits := _range_of(exported, name)
		if limits.is_empty():
			continue
		expect(is_equal_approx(limits["min"], 0.0), "%%City.%s: expected the range minimum 0, got %s." % [name, limits["min"]])
		expect(not limits["or_less"], "%%City.%s: the range hint allows values below its minimum (or_less)." % name)


func AC5_tax_rates_are_limited_to_0_to_100() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in TAX_RATES:
		var limits := _range_of(exported, name)
		if limits.is_empty():
			continue
		expect(is_equal_approx(limits["min"], 0.0) and is_equal_approx(limits["max"], 100.0),
				"%%City.%s: expected the range 0 to 100, got %s to %s." % [name, limits["min"], limits["max"]])
		expect(not limits["or_less"], "%%City.%s: the range hint allows values below 0 (or_less)." % name)
		expect(not limits["or_greater"], "%%City.%s: the range hint allows values above 100 (or_greater)." % name)


func AC5_every_other_property_has_no_range_hint() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name in _all_property_names():
		if WHOLE.has(name) or NOT_BELOW_ZERO.has(name) or TAX_RATES.has(name):
			continue
		if not exported.has(name):
			problem("%%City does not export %s." % name)
			continue
		expect(exported[name]["hint"] != PROPERTY_HINT_RANGE,
				"%%City.%s: expected no range hint, got \"%s\"." % [name, exported[name]["hint_string"]])


func AC31_whole_values_cannot_go_above_the_largest_int() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name: String in WHOLE:
		var limits := _range_of(exported, name)
		if limits.is_empty():
			continue
		expect(limits["max"] == float(INT_MAX), "%%City.%s: expected the range maximum %d, got %s." % [name, INT_MAX, limits["max_text"]])
		expect(not limits["or_greater"], "%%City.%s: the range hint allows values above its maximum (or_greater)." % name)


## Changed after VERIFIED (2026-11-11, D-044): the scene holds the user's own starting values, so no particular
## value is required; each must be one its own range hint allows, and a float must be finite and not -0.
## Changed by spec 011: read on the %City of a freshly loaded sandbox scene.
func AC6_every_exported_property_is_inside_its_range_hint_and_every_float_is_finite_and_not_minus_zero() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	var exported := _exported_by_name(city)
	for name in _all_property_names():
		if not name in city:
			problem("%%City has no property %s." % name)
			continue
		var value: Variant = city.get(name)
		var what := "%%City.%s in a freshly loaded sandbox scene" % name
		if typeof(value) != TYPE_INT and typeof(value) != TYPE_FLOAT:
			problem("%s: expected a number, got %s." % [what, value])
			continue
		if typeof(value) == TYPE_FLOAT:
			var number: float = value
			if not is_finite(number):
				problem("%s: expected a finite number, got %s." % [what, number])
				continue
			if number == 0.0 and not (1.0 / number > 0.0):
				problem("%s: holds negative zero." % what)
		if exported.has(name) and exported[name]["hint"] == PROPERTY_HINT_RANGE:
			var limits := _range_of(exported, name)
			if not limits["or_less"] and value < limits["min"]:
				problem("%s: %s is below its range minimum %s." % [what, value, limits["min"]])
			if not limits["or_greater"] and value > limits["max"]:
				problem("%s: %s is above its range maximum %s." % [what, value, limits["max_text"]])


# --- City node: the properties are the city (AC-7, AC-8, AC-9) -----------------------------------

func AC7_a_run_reads_the_values_set_on_the_node() -> void:
	var sandbox := _open_sandbox()
	var editor := _editor_in(sandbox)
	var city := _city(sandbox)
	if city == null:
		return
	_set_on(city, "HousingBuildingCount", 4)
	_set_on(city, "HealthBaseCost", 1000.0)
	_set_on(city, "HealthStaffCount", 2) # changed by spec 059 (B1, B2): no HealthBaseSalary; staff earn ServiceSalary 100
	# Spec 018: staff above the hospitals' jobs leave at the month step that runs first, so the 2 staff get a hospital.
	_set_on(city, "HealthBuildingCount", 1)
	_set_on(city, "HealthBudget", 100.0)
	var lines := _run(editor, "import Housing\nimport Health\nprint(Housing.building_count, Health.operational_cost)")
	# Changed by spec 059 (B1): 1000 + 2 x 100 + 100 (was 1000 + 2 x 50 + 100 = 1200).
	expect_eq(lines, ["4 1300"] as Array[String], "Console after running print(Housing.building_count, Health.operational_cost)")


func AC7_a_run_that_fails_to_parse_changes_nothing_on_the_node() -> void:
	var sandbox := _open_sandbox()
	var editor := _editor_in(sandbox)
	var city := _city(sandbox)
	if city == null:
		return
	_set_on(city, "HousingBuildingCount", 4)
	_set_on(city, "HealthBaseCost", 1000.0)
	_set_on(city, "HealthStaffCount", 2) # changed by spec 059 (B1, B2): no HealthBaseSalary; staff earn ServiceSalary 100
	# Spec 018: staff above the hospitals' jobs leave at the month step that runs first, so the 2 staff get a hospital.
	_set_on(city, "HealthBuildingCount", 1)
	_set_on(city, "HealthBudget", 100.0)
	var before := _values(city)
	_code_input(editor).text = "print(1)\nimport Housing"
	press_apply(editor)
	var lines := console_lines_of(editor)
	expect(lines.size() == 1 and lines[0].begins_with("main.ai:"),
			"Console after applying print(1) / import Housing: expected only the Parse error line, got %s." % [lines])
	_expect_unchanged(city, before, [], "After the Apply that failed to parse")


func AC8_script_changes_stay_on_the_node() -> void:
	var sandbox := _open_sandbox()
	var editor := _editor_in(sandbox)
	var city := _city(sandbox)
	if city == null:
		return
	# "Starting from the scene's zero values" (D-044): the properties this check reads are set to 0 first.
	_set_to_zero(city, ["EconomyIndustryTaxRate", "HealthBudget", "HealthStaffCount"])
	_set_on(city, "HousingBuildingCount", 4)
	# Spec 018: hire_staff() needs a free hospital job and someone out of work: one hospital, 20 people (the 4 houses'
	# places) and no commercial or industry building to employ them first.
	_set_on(city, "HealthBuildingCount", 1)
	_set_on(city, "PopulationCount", 20)
	_set_to_zero(city, ["CommercialBuildingCount", "CommercialJobs", "IndustryBuildingCount", "IndustryJobs"])
	# Spec 017: Housing.expand() pays its build cost (EconomyBudget is one of MONTH_STEP_PROPERTIES).
	_set_on(city, "EconomyBudget", 1000000.0)
	var before := _values(city)
	var program :="import Housing\nimport Economy\nimport Health\nHousing.expand()\nEconomy.set_tax_rate(\"industry\", 8)\nEconomy.set_budget(\"health\", 250)\nHealth.hire_staff()\nprint(Housing.building_count)"

	expect_eq(_run(editor, program), ["5"] as Array[String], "Console after the first run")
	_expect_value(city, "HousingBuildingCount", 5)
	_expect_value(city, "EconomyIndustryTaxRate", 8.0)
	_expect_value(city, "HealthBudget", 250.0)
	_expect_value(city, "HealthStaffCount", 1)
	# Spec 016: the month step that runs before the code computes MONTH_STEP_PROPERTIES; every other value is unchanged.
	_expect_unchanged(city, before, ["HousingBuildingCount", "EconomyIndustryTaxRate", "HealthBudget", "HealthStaffCount"]
			+ MONTH_STEP_PROPERTIES, "After the first run")

	expect_eq(_run(editor, program), ["6"] as Array[String], "Console after pressing Apply again with the same program and another month")
	_expect_value(city, "HousingBuildingCount", 6)


func AC9_changes_made_before_a_runtime_error_stay() -> void:
	var sandbox := _open_sandbox()
	var editor := _editor_in(sandbox)
	var city := _city(sandbox)
	if city == null:
		return
	# "Starting from 0" (D-044).
	_set_to_zero(city, ["HousingBuildingCount"])
	_set_on(city, "EconomyBudget", 1000000.0)  # spec 017: the house is paid for
	var lines := _run(editor, "import Housing\nHousing.expand()\nprint(1 / 0)")
	expect(not lines.is_empty() and lines[-1].begins_with("main.ai:3:"),
			"Console after the run: expected it to end with the Runtime error line at main.ai:3, got %s." % [lines])
	_expect_value(city, "HousingBuildingCount", 1)


# --- City node: only plain numbers (AC-30) ---------------------------------------------------------

func AC30_EconomyBudget_ignores_NaN_and_both_infinities() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	_expect_ignores_non_finite(city, "EconomyBudget")


func AC30_HealthBudget_set_to_minus_zero_reads_zero_with_a_positive_sign() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	_expect_minus_zero_stored_as_zero(city, "HealthBudget")


func AC30_every_float_property_ignores_non_finite_values_and_stores_minus_zero_as_zero() -> void:
	var city := _city(_open_sandbox())
	if city == null:
		return
	for name in _all_property_names():
		if WHOLE.has(name):
			continue
		_expect_ignores_non_finite(city, name)
		_expect_minus_zero_stored_as_zero(city, name)


# --- Modules panel: the card and its sections (AC-12, AC-13, AC-14) --------------------------------

func AC12_the_right_card_is_ModulesPanel_and_there_is_no_FunctionsPanel() -> void:
	var editor := _open_editor()
	if editor == null:
		return
	expect(_unique(editor, "ModulesPanel") is Control, "%ModulesPanel is not a Control.")
	expect(editor.get_node_or_null("%FunctionsPanel") == null, "The code editor still has a node with the scene-unique name FunctionsPanel.")


func AC12_the_title_of_the_card_reads_Modules() -> void:
	var panel := _unique(_open_editor(), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[Node] = []
	for node in panel.find_children("*", "Label", true, false):
		if (node as Label).text == "Modules":
			titles.append(node)
	expect_eq(titles.size(), 1, "Number of labels reading \"Modules\" in %ModulesPanel")


func AC12_the_text_no_functions_available_yet_appears_nowhere() -> void:
	var editor := _open_editor()
	if editor == null:
		return
	var gone := "No functions available yet."
	for node in [editor] + editor.find_children("*", "", true, false):
		for property: String in ["text", "title", "tooltip_text", "placeholder_text"]:
			if property in node and str(node.get(property)).contains(gone):
				problem("The node %s still shows \"%s\" (its %s)." % [editor.get_path_to(node), gone, property])


func AC12_the_other_scene_unique_names_keep_their_node_types() -> void:
	var editor := _open_editor()
	if editor == null:
		return
	expect(_unique(editor, "FilesPanel") is Control, "%FilesPanel is not a Control.")
	expect(_unique(editor, "CodeInput") is CodeEdit, "%CodeInput is not a CodeEdit.")
	expect(_unique(editor, "ApplyButton") is Button, "%ApplyButton is not a Button.")
	expect(_unique(editor, "Console") is RichTextLabel, "%Console is not a RichTextLabel.")


## Restated by spec 033 (D1, AC-22): seven sections, Administration after Health. Restated by spec 035 (F2, AC-21):
## eight, Utilities after Administration. Restated by spec 037 (E1, AC-26): nine, Telecom after Utilities. Restated by
## spec 039 (G2, AC-21): ten, Offices after Telecom. Restated by spec 040 (G3, AC-28): eleven, Security after Offices.
## Restated by spec 041 (G4, AC-26): twelve, Emergency after Security. Restated by spec 043 (E3, AC-26): thirteen,
## Education after Emergency. Restated by spec 045 (E1, AC-28): fourteen, Transport after Education. Restated by spec 046
## (E1, AC-28): fifteen, Leisure after Transport. Restated by spec 047 (D1, AC-13): sixteen, Environment after Leisure.
## Restated by spec 048 (D1, AC-14): seventeen, Tourism after Environment. Restated by spec 049 (D1, AC-22): eighteen,
## NaturalEvents after Tourism. Restated by spec 051 (C1, AC-12): nineteen, ForeignEvents after NaturalEvents. Restated by
## spec 052 (C1, AC-15): twenty, InternalEvents after ForeignEvents.
func AC13_twenty_folded_sections_titled_like_the_modules_in_order() -> void:
	var panel := _unique(_open_editor(), "ModulesPanel")
	if panel == null:
		return
	var titles: Array[String] = []
	var unfolded: Array[String] = []
	for section in _sections(panel):
		titles.append(section.title)
		if not section.folded:
			unfolded.append(section.title)
	expect_eq(titles, SECTIONS, "Titles of the FoldableContainers under %ModulesPanel, in tree order")
	expect(unfolded.is_empty(), "At launch these sections are not folded: %s." % ", ".join(PackedStringArray(unfolded)))


## "With every value 0" (D-044): every property of this copy of %City is set to 0 and the panel refreshed first.
func AC14_each_unfolded_section_lists_its_variables_with_values_then_its_methods() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	for module: String in SECTIONS:
		var section := _section(panel, module)
		if section == null:
			continue
		_unfold(section)
		expect_eq(_texts_in(section), _strings(SECTION_TEXTS[module]), "Texts in the unfolded section %s, in tree order" % module)


# --- Modules panel: staying up to date (AC-15 to AC-18) --------------------------------------------

func AC15_after_a_refresh_the_values_are_those_of_the_node() -> void:
	var sandbox := _open_sandbox()
	var editor := _editor_in(sandbox)
	var city := _city(sandbox)
	var panel := _unique(editor, "ModulesPanel")
	if city == null or panel == null:
		return
	_unfold_all(panel)
	for name: String in SPEC006_AC1_CITY:
		_set_on(city, name, SPEC006_AC1_CITY[name])
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Population", "count"), "1200", "Population: the value next to count")
	expect_eq(_value_next_to(panel, "Population", "happiness"), "72.5", "Population: the value next to happiness")
	expect_eq(_value_next_to(panel, "Economy", "profit"), "250", "Economy: the value next to profit")
	expect_eq(_value_next_to(panel, "Commercial", "revenue"), "410.5", "Commercial: the value next to revenue")
	# Changed by spec 059 (B1): 1000 + 14 x ServiceSalary 100 + 200 (was 1000 + 14 x 50 + 200 = 1900).
	expect_eq(_value_next_to(panel, "Health", "operational_cost"), "2600", "Health: the value next to operational_cost")

	_set_on(city, "PopulationCount", 5)
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Population", "count"), "5", "Population: the value next to count after PopulationCount = 5 and a refresh")


## Spec 031 ("Changes to earlier specs", spec 007 AC-16): the Modules panel shows a running program's change at its next
## timed refresh (B8). A check may wait 0.5 s or call Refresh(); these call Refresh() after the run.
func AC16_after_a_run_that_succeeds_the_panel_shows_the_change_at_its_next_refresh() -> void:
	var sandbox := _open_sandbox()
	var editor := _editor_in(sandbox)
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	var housing := _section(panel, "Housing")
	var city := _city(sandbox)
	if housing == null or city == null:
		return
	# "Starting from 0" (D-044).
	_set_to_zero(city, ["HousingBuildingCount"])
	_set_on(city, "EconomyBudget", 1000000.0)  # spec 017: the house is paid for
	_unfold(housing)
	_run(editor, "import Housing\nHousing.expand()")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Housing", "building_count"), "1",
			"Housing: the value next to building_count after running Housing.expand(), at the panel's next refresh")


func AC16_after_a_run_that_fails_the_panel_shows_the_change_at_its_next_refresh() -> void:
	var sandbox := _open_sandbox()
	var editor := _editor_in(sandbox)
	var city := _city(sandbox)
	var panel := _unique(editor, "ModulesPanel")
	if city == null or panel == null:
		return
	var population := _section(panel, "Population")
	if population == null:
		return
	_unfold(population)
	_set_on(city, "PopulationCount", 9)
	# Spec 019: the month that passes applies PopulationGrowth (M1); at 0, with the sandbox's 20 houses, 9 people stay.
	_set_on(city, "PopulationGrowth", 0)
	_set_on(city, "HousingBuildingCount", 20)
	_run(editor, "print(1 / 0)")
	_refresh(panel)
	expect_eq(_value_next_to(panel, "Population", "count"), "9",
			"Population: the value next to count after PopulationCount = 9 and a run that fails, at the panel's next refresh")


func AC17_folding_survives_a_run_and_a_refresh() -> void:
	var editor := _editor_in(_open_sandbox())
	var panel := _unique(editor, "ModulesPanel")
	if panel == null:
		return
	for module: String in ["Economy", "Health"]:
		var section := _section(panel, module)
		if section != null:
			_unfold(section)
	_run(editor, "print(1)")
	_refresh(panel)
	var unfolded: Array[String] = []
	for section in _sections(panel):
		if not section.folded:
			unfolded.append(section.title)
	expect_eq(unfolded, ["Economy", "Health"] as Array[String], "Unfolded sections after a run and a refresh")


func AC18_the_panel_refreshes_every_half_second() -> void:
	var panel := _unique(_open_editor(), "ModulesPanel")
	if panel == null:
		return
	if not "RefreshInterval" in panel:
		problem("%ModulesPanel has no property RefreshInterval.")
		return
	var interval: Variant = panel.get("RefreshInterval")
	expect(typeof(interval) == TYPE_FLOAT and is_equal_approx(interval, 0.5),
			"%%ModulesPanel.RefreshInterval: expected 0.5 (seconds), got %s." % [interval])


# --- Modules panel: look values (AC-20) ------------------------------------------------------------

func AC20_section_titles_are_inter_semibold_14_in_the_text_colour() -> void:
	var panel := _unique(_open_editor(), "ModulesPanel")
	if panel == null:
		return
	for section in _sections(panel):
		var what := "The section title %s" % section.title
		_expect_inter(section.get_theme_font("font"), SEMI_BOLD, what)
		expect_eq(section.get_theme_font_size("font_size"), SECTION_TITLE_SIZE, "%s, font size" % what)
		expect_colour(section.get_theme_color("font_color"), TEXT, "%s, text colour (unfolded)" % what)
		expect_colour(section.get_theme_color("collapsed_font_color"), TEXT, "%s, text colour (folded)" % what)
		expect_colour(section.get_theme_color("hover_font_color"), TEXT, "%s, text colour under the mouse" % what)


func AC20_section_title_bar_has_no_fill_and_a_tab_fill_hover_box_with_6px_corners() -> void:
	var panel := _unique(_open_editor(), "ModulesPanel")
	if panel == null:
		return
	for section in _sections(panel):
		for item: String in ["title_panel", "title_collapsed_panel"]:
			var what := "The title bar of %s (%s)" % [section.title, item]
			expect(_has_no_fill(section.get_theme_stylebox(item)), "%s draws a fill." % what)
		for item: String in ["title_hover_panel", "title_collapsed_hover_panel"]:
			var what := "The title bar of %s under the mouse (%s)" % [section.title, item]
			var box := flat_box(section, item, what)
			if box != null:
				expect_fill(box, TAB_FILL, what)
				expect_corner_radius(box, TITLE_HOVER_RADIUS, what)


func AC20_unfolded_content_box_is_white_with_8px_corners_no_border_and_no_shadow() -> void:
	var panel := _unique(_open_editor(), "ModulesPanel")
	if panel == null:
		return
	for section in _sections(panel):
		var what := "The unfolded content of %s (panel)" % section.title
		var box := flat_box(section, "panel", what)
		if box == null:
			continue
		expect_fill(box, SURFACE, what)
		expect_corner_radius(box, CONTENT_RADIUS, what)
		expect_no_border(box, what)
		expect(box.shadow_size == 0 or is_zero_approx(box.shadow_color.a), "%s draws a shadow." % what)


## The labels are told apart by AC-14's texts, so every value is set to 0 first (D-044).
func AC20_names_and_methods_are_jetbrains_mono_regular_13_in_the_text_colour() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	for module: String in SECTIONS:
		var rows := _rows(panel, module)
		for label: Label in rows["names"] + rows["methods"]:
			var what := "%s: the label \"%s\"" % [module, label.text]
			_expect_code_font(label.get_theme_font("font"), what)
			expect_eq(label.get_theme_font_size("font_size"), MEMBER_TEXT_SIZE, "%s, font size" % what)
			expect_colour(label.get_theme_color("font_color"), TEXT, "%s, text colour" % what)


## The labels are told apart by AC-14's texts, so every value is set to 0 first (D-044).
## Restated by spec 067 (L4): the ellipsis now cuts only a value too long even for a line of its own; unchanged in code.
func AC20_values_are_jetbrains_mono_regular_13_secondary_right_aligned_and_cut_off_with_an_ellipsis() -> void:
	var panel := _panel_at_zero(_open_sandbox())
	if panel == null:
		return
	for module: String in SECTIONS:
		var rows := _rows(panel, module)
		for label: Label in rows["values"]:
			var what := "%s: the value label of %s" % [module, rows["names"][(rows["values"] as Array).find(label)].text]
			_expect_code_font(label.get_theme_font("font"), what)
			expect_eq(label.get_theme_font_size("font_size"), MEMBER_TEXT_SIZE, "%s, font size" % what)
			expect_colour(label.get_theme_color("font_color"), SECONDARY_TEXT, "%s, text colour" % what)
			expect(label.horizontal_alignment == HORIZONTAL_ALIGNMENT_RIGHT, "%s is not right-aligned." % what)
			# 3 and 4 trim with an ellipsis; 5 and 6 are their _FORCE forms.
			expect(label.text_overrun_behavior in [TextServer.OVERRUN_TRIM_ELLIPSIS, TextServer.OVERRUN_TRIM_WORD_ELLIPSIS, 5, 6],
					"%s is not cut off with an ellipsis when too long (text_overrun_behavior is %d)." % [what, label.text_overrun_behavior])
			if "ellipsis_char" in label:
				expect_eq(label.get("ellipsis_char"), "…", "%s, the character it is cut off with" % what)


# --- Helpers ---------------------------------------------------------------------------------------

## A new copy of the code editor, with a save folder of its own (spec 010), added to the scene tree. Null, with the problem reported, if it cannot be made.
func _open_editor() -> Control:
	if not ResourceLoader.exists(EDITOR_SCENE):
		problem("%s does not exist." % EDITOR_SCENE)
		return null
	var scene := load(EDITOR_SCENE) as PackedScene
	if scene == null:
		problem("%s is not a scene." % EDITOR_SCENE)
		return null
	var editor := scene.instantiate() as Control
	if editor == null:
		problem("The root of %s is not a Control." % EDITOR_SCENE)
		return null
	# Spec 010 AC-30: a fresh empty save folder of the check's own, never the player's save.
	use_own_save_folder(editor)
	root.add_child(editor)
	return editor


## Spec 011: a new copy of the sandbox, the scene that holds %City and the code editor, added to the scene tree
## (open_sandbox in checks.gd gives the editor inside it a save folder of the check's own). Null, with the problem
## reported, if it cannot be made.
func _open_sandbox() -> Control:
	return open_sandbox()


## The node with a scene-unique name of the contract, in the code editor or the sandbox `holder`. Null, with the
## problem reported, if it is missing.
func _unique(holder: Node, node_name: String) -> Node:
	if holder == null:
		return null
	var node := holder.get_node_or_null("%" + node_name)
	if node == null:
		var what := "The sandbox" if holder.scene_file_path == SANDBOX_SCENE else "The code editor"
		problem("%s has no node with the scene-unique name %s." % [what, node_name])
	return node


## Spec 011: %City is the sandbox's.
func _city(sandbox: Node) -> Node:
	return _unique(sandbox, "City")


## Spec 011: the code editor inside the sandbox, %CodeEditor, reached through %CodeEditorWindow (W1).
func _editor_in(sandbox: Node) -> Node:
	return sandbox_editor(sandbox)


func _all_property_names() -> Array[String]:
	var names: Array[String] = []
	for module: String in MODULES:
		names.append_array(_strings(PROPERTIES[module]))
	return names


func _strings(values: Array) -> Array[String]:
	var strings: Array[String] = []
	strings.assign(values)
	return strings


## The properties the node's script exports, in the order of its property list, each with the inspector
## group it sits in: {name, type, hint, hint_string, group}. A property is exported when the inspector
## shows it (PROPERTY_USAGE_EDITOR) and a plain Node does not have it.
func _exported(node: Node) -> Array[Dictionary]:
	var plain := {}
	var bare := Node.new()
	for property: Dictionary in bare.get_property_list():
		plain[property["name"]] = true
	bare.free()

	var found: Array[Dictionary] = []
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
			found.append({"name": name, "type": property["type"], "hint": property["hint"],
					"hint_string": property["hint_string"], "group": in_group})
	return found


func _exported_by_name(node: Node) -> Dictionary:
	var by_name := {}
	for property: Dictionary in _exported(node):
		by_name[property["name"]] = property
	return by_name


## The range hint of an exported property: {min, max, max_text, or_less, or_greater}. Empty, with the
## problem reported, when the property is not exported or has no range hint.
func _range_of(exported: Dictionary, name: String) -> Dictionary:
	if not exported.has(name):
		problem("%%City does not export %s." % name)
		return {}
	var property: Dictionary = exported[name]
	if property["hint"] != PROPERTY_HINT_RANGE:
		problem("%%City.%s has no range hint." % name)
		return {}
	var parts := (property["hint_string"] as String).split(",")
	var flags: Array[String] = []
	for part in parts:
		flags.append(part.strip_edges())
	return {
		"min": flags[0].to_float() if flags.size() > 0 else NAN,
		"max": flags[1].to_float() if flags.size() > 1 else NAN,
		"max_text": flags[1] if flags.size() > 1 else "(none)",
		"or_less": flags.has("or_less") or flags.has("or_lesser"),
		"or_greater": flags.has("or_greater"),
	}


func _set_on(city: Node, name: String, value: Variant) -> void:
	if not name in city:
		problem("%%City has no property %s." % name)
		return
	city.set(name, value)


## Sets the named properties of this copy of %City to 0 (an int 0 for whole values), so a check that starts
## "from 0" does not depend on the values saved in the scene (D-044).
func _set_to_zero(city: Node, names: Array) -> void:
	for name: String in names:
		_set_on(city, name, 0 if WHOLE.has(name) else 0.0)


## Sets every property of this copy of %City to 0 and refreshes the panel: "with every value 0" (AC-14, D-044).
## Spec 011: `sandbox` is a copy of the sandbox; the panel is the one of the editor inside it.
## Returns %ModulesPanel, or null with the problem reported.
func _panel_at_zero(sandbox: Node) -> Node:
	var city := _city(sandbox)
	var panel := _unique(_editor_in(sandbox), "ModulesPanel")
	if city == null or panel == null:
		return null
	_set_to_zero(city, _all_property_names())
	_refresh(panel)
	return panel


func _values(city: Node) -> Dictionary:
	var values := {}
	for name in _all_property_names():
		values[name] = city.get(name) if name in city else null
	return values


func _expect_value(city: Node, name: String, expected: Variant) -> void:
	if not name in city:
		problem("%%City has no property %s." % name)
		return
	var value: Variant = city.get(name)
	expect(value == expected, "%%City.%s: expected %s, got %s." % [name, expected, value])


func _expect_unchanged(city: Node, before: Dictionary, changed: Array, when: String) -> void:
	var now := _values(city)
	for name: String in before:
		if changed.has(name):
			continue
		if typeof(now[name]) != typeof(before[name]) or now[name] != before[name]:
			problem("%s: %%City.%s changed from %s to %s." % [when, name, before[name], now[name]])


func _expect_ignores_non_finite(city: Node, name: String) -> void:
	if not name in city:
		problem("%%City has no property %s." % name)
		return
	city.set(name, 50.0)
	for wrong: float in [NAN, INF, -INF]:
		city.set(name, wrong)
		var value: Variant = city.get(name)
		expect(typeof(value) == TYPE_FLOAT and value == 50.0,
				"%%City.%s: set to 50 then to %s, it reads %s; expected 50." % [name, wrong, value])


func _expect_minus_zero_stored_as_zero(city: Node, name: String) -> void:
	if not name in city:
		problem("%%City has no property %s." % name)
		return
	city.set(name, 5.0)
	city.set(name, -0.0)
	var value: Variant = city.get(name)
	if typeof(value) != TYPE_FLOAT or value != 0.0:
		problem("%%City.%s: set to -0.0, it reads %s; expected 0." % [name, value])
	elif not (1.0 / value > 0.0):
		problem("%%City.%s: set to -0.0, it reads negative zero; expected 0 with a positive sign." % name)


func _code_input(editor: Node) -> CodeEdit:
	var node := _unique(editor, "CodeInput")
	if node != null and not node is CodeEdit:
		problem("%CodeInput is not a CodeEdit.")
	return node as CodeEdit


## Spec 031: puts `program` in the code area, presses Run and advances the clock until the run ends, and returns what it
## printed (the console's lines after `Running main.ai once.`, without `Finished.`; a Runtime error is the last line).
## `editor` is the one in a copy of the sandbox.
func _run(editor: Node, program: String) -> Array[String]:
	return run_once(editor, program)


func _refresh(panel: Node) -> void:
	if not panel.has_method("Refresh"):
		problem("%ModulesPanel has no method Refresh().")
		return
	panel.call("Refresh")


## The FoldableContainers under %ModulesPanel, in tree order.
func _sections(panel: Node) -> Array[FoldableContainer]:
	var sections: Array[FoldableContainer] = []
	for node in panel.find_children("*", "FoldableContainer", true, false):
		sections.append(node as FoldableContainer)
	return sections


## The one section titled `title`. Null, with the problem reported, if there is none or more than one.
func _section(panel: Node, title: String) -> FoldableContainer:
	var found: Array[FoldableContainer] = []
	for section in _sections(panel):
		if section.title == title:
			found.append(section)
	if found.size() != 1:
		problem("Expected exactly one section titled %s under %%ModulesPanel, found %d." % [title, found.size()])
		return null
	return found[0]


## Unfolds a section as a click on its title would, and lays it out as the next frame would.
func _unfold(section: FoldableContainer) -> void:
	section.folded = false
	section.notification(Container.NOTIFICATION_SORT_CHILDREN)


func _unfold_all(panel: Node) -> void:
	for section in _sections(panel):
		_unfold(section)


## The labels a player sees in a section, in tree order: none when it is folded.
func _labels_in(section: FoldableContainer) -> Array[Label]:
	var labels: Array[Label] = []
	if section.folded:
		return labels
	section.notification(Container.NOTIFICATION_SORT_CHILDREN)
	for node in section.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and label.text != "":
			labels.append(label)
	return labels


func _texts_in(section: FoldableContainer) -> Array[String]:
	var texts: Array[String] = []
	for label in _labels_in(section):
		texts.append(label.text)
	return texts


## The text right after `name` in the section `module`, unfolded: the value shown next to that variable.
func _value_next_to(panel: Node, module: String, name: String) -> String:
	var section := _section(panel, module)
	if section == null:
		return "(no section %s)" % module
	if section.folded:
		problem("The section %s is folded: its values cannot be read." % module)
		return "(folded)"
	var texts := _texts_in(section)
	var at := texts.find(name)
	if at < 0 or at + 1 >= texts.size():
		problem("The section %s shows no value next to %s: its texts are %s." % [module, name, texts])
		return "(none)"
	return texts[at + 1]


## The labels of an unfolded section, sorted by what they show: {names, values, methods}. The section is
## unfolded first. Reported as a problem when the section does not show AC-14's texts.
func _rows(panel: Node, module: String) -> Dictionary:
	var rows := {"names": [], "values": [], "methods": []}
	var section := _section(panel, module)
	if section == null:
		return rows
	_unfold(section)
	var labels := _labels_in(section)
	var texts: Array[String] = []
	for label in labels:
		texts.append(label.text)
	if texts != _strings(SECTION_TEXTS[module]):
		problem("The section %s does not show AC-14's texts, so its labels cannot be told apart: %s." % [module, texts])
		return rows
	var variables: int = VARIABLE_COUNT[module]
	for index in labels.size():
		if index >= variables * 2:
			rows["methods"].append(labels[index])
		elif index % 2 == 0:
			rows["names"].append(labels[index])
		else:
			rows["values"].append(labels[index])
	return rows


## True when a box draws no fill: no box, an empty box, or a flat box whose fill is off or transparent.
func _has_no_fill(box: StyleBox) -> bool:
	if box == null or box is StyleBoxEmpty:
		return true
	if box is StyleBoxFlat:
		var flat := box as StyleBoxFlat
		return not flat.draw_center or is_zero_approx(flat.bg_color.a)
	return false


## Inter at `weight`: the family name starts with `Inter` and is neither Inter Display nor Inter Variable.
func _expect_inter(font: Font, weight: int, what: String) -> void:
	if font == null:
		problem("%s: there is no font." % what)
		return
	var family := font.get_font_name()
	if not family.begins_with("Inter") or family.begins_with("Inter Display") or family.begins_with("Inter Variable"):
		problem("%s: expected the font Inter (not Inter Display, not Inter Variable), got \"%s\"." % [what, family])
	if font.get_font_weight() != weight:
		problem("%s: expected the weight %d, got \"%s\" (%d)." % [what, weight, font.get_font_style_name(), font.get_font_weight()])


## JetBrains Mono (or JetBrains Mono NL) Regular.
func _expect_code_font(font: Font, what: String) -> void:
	if font == null:
		problem("%s: there is no font." % what)
		return
	if not CODE_FONT_FAMILIES.has(font.get_font_name()):
		problem("%s: expected the font JetBrains Mono (or JetBrains Mono NL), got \"%s\"." % [what, font.get_font_name()])
	if font.get_font_weight() != REGULAR:
		problem("%s: expected the Regular weight (%d), got \"%s\" (%d)."
				% [what, REGULAR, font.get_font_style_name(), font.get_font_weight()])
