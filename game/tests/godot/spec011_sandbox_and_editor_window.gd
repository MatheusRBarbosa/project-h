extends "res://tests/godot/checks.gd"
## Spec 011 - Sandbox stage, module boxes, and the code editor as a window.
##
## [Scriptable]: the stage (AC-1, AC-2, AC-5), the module boxes (AC-7 to AC-12), the editor window (AC-17 to
## AC-23). AC-4 is spec 007's checks of %City, now read on the sandbox (spec007_city_node_and_modules_panel.gd);
## AC-6 is in spec011_editor_alone.gd, a run of its own so that its errors can be told apart.
## [Look, values Scriptable]: the values of AC-14 and AC-26. Such a check passing means the value is right, not
## that the screen looks right.
## Checks named AC<n> for a [Look] criterion (AC-15, AC-24, AC-25, AC-27) read the part of it the spec states as a value
## or a behaviour (B5, K3, K4, W5); the rest of the criterion stays a person's check.
##
## W1: the editor window is a scene of its own, instanced in the sandbox as %CodeEditorWindow. %CodeEditor, %TitleBar
## and the dots are scene-unique names of that scene, reached through %CodeEditorWindow.
##
## As the spec says, checks cannot wait, so:
## - every check builds its own copy of the sandbox (open_sandbox in checks.gd) at the default window size,
##   1152 x 648, and where it measures, lays it out the way the next frame would (each container sorts its
##   children, outermost first);
## - "press Run" is, since spec 031, pressing %RunButton and advancing the clock enough for the program's lines
##   (run_once in checks.gd); what the run printed is the console's lines after `Running main.ai once.`. AC-10: the boxes
##   show a run's change at their next refresh (spec 031 B8). "Refresh the boxes" is calling %ModuleBoxes.Refresh();
## - "press Ctrl+Tab" is pushing a key event (Tab, Ctrl held, pressed, not an echo) into the sandbox's viewport,
##   the way a real key press arrives;
## - texts in a box are the visible labels inside that box, in tree order, the way a player sees them.
##
## Restated by spec 049 (D2, AC-23; D1, AC-22): eighteen modules, NaturalEvents eighteenth, at the right of the sixth row of
## boxes and last in the Modules panel; the checks named after seventeen boxes or sections are renamed after eighteen.
##
## Restated by spec 052 (C1, C2, AC-15, AC-16, D-179): twenty modules, InternalEvents twentieth, last in the Modules panel
## and in the fourth place of the fifth row of boxes, so every row is full; the checks named after nineteen boxes are
## renamed after twenty.
##
## Restated by spec 051 (C1, C2, AC-12, AC-13, D-179): nineteen modules, ForeignEvents nineteenth, last in the Modules panel;
## the boxes now stand in four columns and five rows, ForeignEvents third in the fifth row, whose fourth place stays empty;
## the checks named after eighteen boxes, or three columns and six rows, are renamed.
##
##   ./game/tools/godot.sh --headless --path game --script res://tests/godot/spec011_sandbox_and_editor_window.gd

const SANDBOX_SCRIPT := "res://Stages/Sandbox/Sandbox.cs"
const CITY_SCRIPT := "res://Entities/City/CityNode.cs"
const TOGGLE_ACTION := "toggle_code_editor"

## Spec 006 M1 / CityModules.All: the modules in order, and the script-visible variables of each, in order (spec 016
## adds employment_rate, stock and Industry's revenue, each last in its module; spec 017 adds build_cost last in Housing,
## Commercial, Industry and Health; spec 019 adds availability before Housing's build_cost). Spec 033 A1, D2 adds
## Administration seventh, with district_count; it has no inspector property (A6), so PROPERTIES has no group for it.
## Spec 035 A1, F3 adds Utilities eighth (and C1 the two prices last in Economy); F1 gives it one inspector property,
## UtilitiesPlantCount, and the prices EconomyUtilityImportPrice and EconomyUtilityExportPrice.
## Spec 037 B1, E2 adds Telecom ninth, with no inspector property (B5).
## Spec 039 A1, G3 adds Offices tenth (and D1 office_tax_rate after industry_tax_rate); G1 gives it five inspector
## properties, OfficesDemand to OfficesRevenue, and EconomyOfficeTaxRate.
## Spec 040 A1, G4 adds Security eleventh; G2 gives it five inspector properties, SecurityCrime to SecurityPrisonCount.
## Spec 041 A1, G4 adds Emergency twelfth; G3 gives it three inspector properties, EmergencyCapacity, EmergencyBuildingCount
## and EmergencyStaffCount.
## Spec 043 B1, E3 adds Education thirteenth; E2 gives it seven inspector properties, EducationCapacity and the six counts.
## Spec 045 B1, E2 adds Transport fourteenth, with no inspector property (B7).
## Spec 046 B1, E2 adds Leisure fifteenth, with no inspector property (B6).
## Spec 047 A1, D2 adds Environment sixteenth; C2 gives it one inspector property, EnvironmentStationCount.
## Spec 048 A1, D2 adds Tourism seventeenth; C2 gives it two inspector properties, TourismAttractionCount and
## TourismHotelCount.
## Spec 049 A1, D2 adds NaturalEvents eighteenth, with no inspector property (C3).
## Spec 051 A1, C1, C2 adds ForeignEvents nineteenth, with no inspector property (C4).
## Spec 052 A1, C1, C2 adds InternalEvents twentieth, with no inspector property (C4).
## Changed by spec 055 (AC-5, E3): needs and next_need_at last in Population, needed last in Telecom, Transport and Leisure,
## needed and happiness_bonus last in Health and Security, happiness_bonus last in Education; no inspector property (A4), so
## with every value of %City 0, and with spec 006's city before any month step, they are a new city's: needs 0,
## next_need_at 150, needed false and happiness_bonus 0.
const MODULES: Array[String] = ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities",
		"Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents",
		"ForeignEvents", "InternalEvents"]
const VARIABLES := {
	"Population": ["count", "growth", "happiness", "employment_rate", "needs", "next_need_at", "off_work", "children"], # spec 055; changed by spec 059 (D1); changed by spec 061 (F1)
	"Economy": ["budget", "income", "expenses", "profit", "housing_tax_rate", "commercial_tax_rate", "industry_tax_rate",
			"office_tax_rate", "tax_revenue", "maintenance_cost", "utility_import_price", "utility_export_price",
			"basic_export_price", "intermediate_export_price", "high_tech_export_price", "debt_months", "debt_limit"], # spec 050 A5; spec 068 A5
	"Housing": ["demand", "capacity", "building_count", "availability", "build_cost"],
	"Commercial": ["demand", "capacity", "building_count", "jobs", "revenue", "stock", "build_cost"],
	"Industry": ["demand", "capacity", "building_count", "production", "jobs", "revenue", "build_cost"],
	"Health": ["demand", "capacity", "building_count", "staff_count", "waiting_time", "unattended_patients", "budget",
			"budget_bonus", # changed by spec 059 (D1): right after budget
			"operational_cost", "rooms", "treatment_rate", "build_cost", "needed", "happiness_bonus"], # spec 055
	"Administration": ["district_count"],
	"Utilities": ["consumption", "production", "imported", "exported", "wasted", "shortage", "supply", "essential_supply",
			"self_supplied", "ordered", "plant_count", "plant_cost", "surplus_mode", "export_revenue",
			"storage_count", "storage_capacity", "stored", "drawn", "storage_cost"], # changed by spec 036 (A1, D2)
	"Telecom": ["tower_count", "tower_cost", "tower_radius", "covered_houses", "coverage", "happiness_bonus", "needed"], # spec 055
	"Offices": ["demand", "capacity", "building_count", "jobs", "revenue", "build_cost"],
	"Security": ["crime", "capacity", "building_count", "staff_count", "car_count", "cars_on_duty", "prison_count", "prison_places",
			"prisoners", "arrests", "let_go", "operational_cost", "build_cost", "prison_cost", "needed", "happiness_bonus", # spec 055
			"budget", "budget_bonus"], # changed by spec 059 (D1)
	# Spec 041 A1, A2: Emergency twelfth.
	"Emergency": ["capacity", "building_count", "staff_count", "truck_count", "trucks_on_duty", "trucks_busy", "incidents", "fires",
			"fires_put_out", "houses_lost", "operational_cost", "build_cost",
			"budget", "budget_bonus"], # changed by spec 059 (D1)
	# Spec 043 B1, B4: Education thirteenth.
	"Education": ["education_level", "uneducated", "basic_educated", "middle_educated", "advanced_educated", "capacity",
			"building_count", "staff_count", "graduates", "operational_cost", "happiness_bonus", # spec 055
			"budget", "budget_bonus", # changed by spec 059 (D1)
			"research_centres", "research_cost", "research_bonus"], # changed by spec 060 (C2)
	# Spec 045 B1, B4: Transport fourteenth.
	"Transport": ["line_count", "stop_count", "bus_stop_cost", "metro_station_cost", "bus_stop_radius", "metro_station_radius",
			"covered_houses", "coverage", "happiness_bonus", "needed"], # spec 055
	# Spec 046 B1, B3: Leisure fifteenth.
	"Leisure": ["building_count", "covered_houses", "coverage", "happiness_bonus", "needed"], # spec 055
	# Spec 047 A1, A3: Environment sixteenth.
	"Environment": ["air_quality", "water_quality", "air_emissions", "water_emissions", "cleaning", "leisure_cleaning", "capacity",
			"sickness_bonus", "building_count", "build_cost"],
	# Spec 048 A1, A3: Tourism seventeenth.
	"Tourism": ["tourists", "potential_tourists", "organic_tourists", "paid_tourists", "attraction_tourists", "beds", "revenue",
			"crowding", "happiness_penalty", "campaign_count", "campaign_spending", "capacity", "building_count", "hotel_count",
			"build_cost", "hotel_cost"],
	# Spec 049 A1, A2: NaturalEvents eighteenth.
	"NaturalEvents": ["earthquake", "earthquake_strength", "earthquake_count", "buildings_lost", "earthquake_forecast",
			"forecast_strength"],
	# Spec 051 A1, A3: ForeignEvents nineteenth.
	"ForeignEvents": ["world_economy", "forecast", "price_factor", "immigrants", "tourism_factor",
			"energy_crisis", "energy_crisis_forecast"], # changed by spec 058 (A1): two values after tourism_factor
	# Spec 052 A1, A2 (and the D-123 amendment's festival rows): InternalEvents twentieth.
	"InternalEvents": ["economic_crisis", "crisis_forecast", "production_cut", "outbreak", "outbreak_forecast", "extra_sickness",
			"festival", "festival_forecast"],
}

## Spec 040 A2: the Security values that are not 0 when every value of %City is 0: the prison cost (build_cost is below).
const SECURITY_NOT_ZERO_TEXTS := {"prison_cost": "4000"}

## Spec 037 B2: the Telecom values that are not 0 in a city with no tower: the two constants.
const TELECOM_NOT_ZERO_TEXTS := {"tower_cost": "800", "tower_radius": "5"}

## Spec 045 B4: the Transport values that are not 0 in a city with no line: the four constants.
const TRANSPORT_NOT_ZERO_TEXTS := {"bus_stop_cost": "200", "metro_station_cost": "2000", "bus_stop_radius": "3", "metro_station_radius": "6"}

## Spec 047 A3: the Environment values that are not 0 when every property of %City is 0: pollution is no property, so the
## city is clean (build_cost is below).
const ENVIRONMENT_NOT_ZERO_TEXTS := {"air_quality": "100", "water_quality": "100"}

## Spec 048 A3: the Tourism values that are not 0 when every property of %City is 0: the hotel cost (build_cost is below).
const TOURISM_NOT_ZERO_TEXTS := {"hotel_cost": "1500"}

## Changed by spec 060 (A3): Education's research_cost, the constant ResearchCentreCost.
const EDUCATION_NOT_ZERO_TEXTS := {"research_cost": "6000"}

## Spec 049 A2: the NaturalEvents values that are not 0 when every property of %City is 0: no earthquake, none forecast.
const NATURAL_EVENTS_NOT_ZERO_TEXTS := {"earthquake": "false", "earthquake_forecast": "false"}

## Spec 051 A3: the ForeignEvents values when every property of %City is 0: no inspector property holds them, so they are a
## new city's, NORMAL with factors 100 and 5 newcomers.
## Spec 052 A2: the InternalEvents values when every property of %City is 0: no inspector property holds them, so they are a
## new city's, no event and no forecast (the booleans print false, production_cut and extra_sickness 0).
const INTERNAL_EVENTS_NOT_ZERO_TEXTS := {"economic_crisis": "false", "crisis_forecast": "false", "outbreak": "false",
		"outbreak_forecast": "false", "festival": "false", "festival_forecast": "false"}

const FOREIGN_EVENTS_NOT_ZERO_TEXTS := {"world_economy": "WorldEconomy.NORMAL", "forecast": "WorldEconomy.NORMAL",
		"price_factor": "100", "immigrants": "5", "tourism_factor": "100",
		"energy_crisis": "false", "energy_crisis_forecast": "false"} # changed by spec 058 (A1): no energy crisis, none forecast

## Spec 050 A5: the Economy values that are not 0 when every property of %City is 0: the three export prices, which no
## inspector property holds.
## Spec 068 A5: debt_limit is the constant -5000.
const ECONOMY_NOT_ZERO_TEXTS := {"basic_export_price": "50", "intermediate_export_price": "120", "high_tech_export_price": "300",
		"debt_limit": "-5000"}

## Spec 035 A2: the Utilities values that are not 0 when every property of %City is 0 and no month has passed.
## Changed by spec 036 (A1): and storage_cost, the constant StorageCost.
const UTILITIES_NOT_ZERO_TEXTS := {"plant_cost": "2000", "surplus_mode": "SurplusMode.WASTE", "self_supplied": "false", "storage_cost": "1500"}

## Spec 017 B2, B5: build_cost is not a value of the city, so it shows the module's build cost even when every value of
## %City is 0.
## Spec 039 A2: and Offices' OfficeCost. Spec 040 A2: and Security's StationCost. Spec 041 A2: and Emergency's FireStationCost.
## Spec 047 A3: and Environment's CleaningStationCost. Spec 048 A3: and Tourism's AttractionCost.
const BUILD_COST_TEXTS := {"Housing": "500", "Commercial": "1000", "Industry": "1500", "Health": "3000", "Offices": "2500",
		"Security": "2500", "Emergency": "2500", "Environment": "2500", "Tourism": "2000"}

## Spec 007 N2: the exported properties of %City, per module.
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
	# Changed by spec 059 (B2): HealthBaseSalary is removed.
	"Health": ["HealthDemand", "HealthCapacity", "HealthBuildingCount", "HealthStaffCount", "HealthWaitingTime",
			"HealthUnattendedPatients", "HealthBudget", "HealthBaseCost", "HealthRooms", "HealthTreatmentRate"],
	"Utilities": ["UtilitiesPlantCount", "UtilitiesStorageCount"], # changed by spec 036 (D1)
	"Offices": ["OfficesDemand", "OfficesCapacity", "OfficesBuildingCount", "OfficesJobs", "OfficesRevenue"],
	# Spec 040 G2.
	"Security": ["SecurityCrime", "SecurityCapacity", "SecurityBuildingCount", "SecurityStaffCount", "SecurityPrisonCount"],
	# Spec 041 G3.
	"Emergency": ["EmergencyCapacity", "EmergencyBuildingCount", "EmergencyStaffCount"],
	# Spec 043 E2.
	"Education": ["EducationCapacity", "EducationBasicSchools", "EducationMiddleSchools", "EducationAdvancedSchools",
			"EducationBasicTeachers", "EducationMiddleTeachers", "EducationAdvancedTeachers",
			"EducationResearchCentres"], # changed by spec 060 (C1)
	# Spec 047 C2.
	"Environment": ["EnvironmentStationCount"],
	# Spec 048 C2.
	"Tourism": ["TourismAttractionCount", "TourismHotelCount"],
}

## The whole values of spec 006 M1 (and of specs 016, 018, 019, 035): `int`. Every other property is a `float`.
const WHOLE: Array[String] = ["PopulationCount", "PopulationGrowth", "HousingBuildingCount", "CommercialBuildingCount",
		"CommercialJobs", "IndustryBuildingCount", "IndustryJobs", "HealthBuildingCount", "HealthStaffCount",
		"HealthUnattendedPatients", "CommercialStock", "HealthRooms", "HousingAvailability", "UtilitiesPlantCount", "UtilitiesStorageCount",
		"OfficesBuildingCount", "OfficesJobs", "SecurityBuildingCount", "SecurityStaffCount", "SecurityPrisonCount",
		"EmergencyBuildingCount", "EmergencyStaffCount", "EducationBasicSchools", "EducationMiddleSchools", "EducationAdvancedSchools",
		"EducationBasicTeachers", "EducationMiddleTeachers", "EducationAdvancedTeachers", "EnvironmentStationCount",
		"TourismAttractionCount", "TourismHotelCount", "IndustryIntermediateCount", "IndustryHighTechCount",
		"EducationResearchCentres"] # changed by spec 060 (C1)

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

## CityModules.ReadText of each variable of the city of spec 006 AC-1, in the order of VARIABLES (the print form of
## spec 001 R4). profit = 900 - 650; operational_cost = 1000 + 14 x 100 + 200 (changed by spec 059, B1: staff earn
## ServiceSalary 100; it was 1000 + 14 x 50 + 200). Changed by spec 059 (D1): off_work 0 last in Population; Health's
## budget_bonus 5 after budget (200 over 2 hospitals is one step of 100); Security, Emergency and Education end with budget 0
## and budget_bonus 0.
const SPEC006_AC1_TEXTS := {
	"Population": ["1200", "15", "72.5", "0", "0", "150", "0", "240"], # spec 055: no month step yet, so no need has appeared; spec 059: off_work; spec 061: children, a fifth of 1200
	# Spec 050 A5: the export prices are a new city's, 50, 120 and 300.
	"Economy": ["5000", "900", "650", "250", "10", "12.5", "8", "0", "300", "120", "0", "0", "50", "120", "300",
			"0", "-5000"], # restated for spec 068 (A5): debt_months 0 (no month step yet), debt_limit the constant -5000
	"Housing": ["40", "85", "30", "0", "500"],
	"Commercial": ["25", "60", "12", "340", "410.5", "0", "1000"],
	"Industry": ["18", "70", "6", "950", "210", "0", "1500"],
	"Health": ["33", "90", "2", "14", "3.5", "7", "200", "5", "2600", "0", "0", "3000", "false", "0"], # spec 055; changed by spec 059
	# Spec 033: the sandbox's city has no districts.
	"Administration": ["0"],
	# Spec 035: no month has passed, so every Utilities value is a new city's.
	"Utilities": ["0", "0", "0", "0", "0", "0", "0", "0", "false", "0", "0", "2000", "SurplusMode.WASTE", "0",
			"0", "0", "0", "0", "1500"], # changed by spec 036 (A1): no storage, storage_cost the constant 1500
	# Spec 037: no tower, so every Telecom value is a new city's.
	"Telecom": ["0", "800", "5", "0", "0", "0", "false"], # spec 055
	# Spec 039: no office; build_cost is the constant 2500.
	"Offices": ["0", "0", "0", "0", "0", "2500"],
	# Spec 040: no station, no prison; build_cost and prison_cost are the constants 2500 and 4000.
	"Security": ["0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "2500", "4000", "false", "0", "0", "0"], # spec 055; spec 059
	# Spec 041: no fire station, no incident; build_cost is the constant 2500.
	"Emergency": ["0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "2500", "0", "0"], # changed by spec 059: budget, budget_bonus
	# Spec 043: no school, no month step yet: every Education value is a new city's.
	"Education": ["0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "6000", "0"], # spec 055; changed by spec 059: budget, budget_bonus; changed by spec 060: research_centres 0, research_cost 6000, research_bonus 0
	# Spec 045: no line: every Transport value is a new city's, the four constants 200, 2000, 3 and 6.
	"Transport": ["0", "0", "200", "2000", "3", "6", "0", "0", "0", "false"], # spec 055
	# Spec 046: no leisure place: every Leisure value is 0.
	"Leisure": ["0", "0", "0", "0", "false"], # spec 055
	# Spec 047: no station and no month step yet: the city is clean (A3); build_cost is the constant 2500. Its 6 workshops
	# pollute only at a month step.
	"Environment": ["100", "100", "0", "0", "0", "0", "0", "0", "0", "2500"],
	# Spec 048: no attraction, hotel or campaign and no month step yet: every Tourism value is 0 but the constants 2000 and
	# 1500 (A3). Its 1200 people draw day visitors only at a month step.
	"Tourism": ["0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "2000", "1500"],
	# Spec 049: no month step yet: no earthquake struck and none is forecast (A2).
	"NaturalEvents": ["false", "0", "0", "0", "false", "0"],
	# Spec 051: no month step yet: a new city's world economy, NORMAL (A3).
	"ForeignEvents": ["WorldEconomy.NORMAL", "WorldEconomy.NORMAL", "100", "5", "100", "false", "false"], # changed by spec 058 (A1)
	# Spec 052: no month step yet: no internal event and none forecast (A2).
	"InternalEvents": ["false", "false", "0", "false", "false", "0", "false", "false"],
}

## AC-12: a value too long for its row, and its print form.
const LONG_BUDGET := 123456789.123
const LONG_BUDGET_TEXT := "123456789.123"

# Look values (spec 003's named colours, spec 011's tables).
const TEXT := "#1D1D1F"
const SECONDARY_TEXT := "#6E6E73"
const SURFACE := "#FFFFFF"
const CARD_RADIUS := 10
const CARD_SHADOW := "#000000"
const CARD_SHADOW_OPACITY := 0.12
const CARD_SHADOW_WIDTH := 3
const CARD_SHADOW_SHIFT := Vector2(0, 1)
const BOX_TITLE_SIZE := 14
const ROW_TEXT_SIZE := 13
const REGULAR := 400
const SEMI_BOLD := 600
const CODE_FONT_FAMILIES: Array[String] = ["JetBrains Mono", "JetBrains Mono NL"]

const WINDOW_SHARE := 0.85
const TOP_BAND := 48.0
const GAP := 8.0
const TITLE_BAR_HEIGHT := 28.0
const DOT_SIZE := 12.0
const DOT_GAP := 8.0
const FIRST_DOT_INSET := 12.0
const DOT_MIN_RADIUS := 6
const DOTS: Array[String] = ["CloseDot", "MinimizeDot", "ZoomDot"]
const DOT_COLOURS := {"CloseDot": "#FF5F57", "MinimizeDot": "#FEBC2E", "ZoomDot": "#28C840"}
const HAIRLINE := "#D2D2D7"
const SIDE_SURFACE := "#F5F5F7"
const WINDOW_RADIUS := 12
const WINDOW_BORDER := 1
const WINDOW_SHADOW := "#000000"
const WINDOW_SHADOW_OPACITY := 0.2
const WINDOW_SHADOW_WIDTH := 16
const WINDOW_SHADOW_SHIFT := Vector2(0, 4)
## The names the window's scene holds and the sandbox's scene must not (W1).
const WINDOW_PART_NAMES: Array[String] = ["TitleBar", "CloseDot", "MinimizeDot", "ZoomDot"]
## The UI folders that already belong to another component.
const OTHER_UI_FOLDERS: Array[String] = ["res://UI", "res://UI/CodeEditor", "res://UI/ModulesPanel", "res://UI/Theme"]

## How far a measured edge or size may be from the spec's, in pixels ("within 1 px").
const PX := 1.0

## AC-21 and AC-25: a program whose run shows in the console and in the city.
const VISIBLE_PROGRAM := "import Housing\nHousing.expand()\nprint(\"ran\")"


# --- The stage (AC-1, AC-2) ------------------------------------------------------------------------

## Changed by spec 027 ("Changes to earlier specs"): the main scene is the City stage; the sandbox stays as a debug scene.
func AC1_main_scene_is_the_city_stage() -> void:
	expect_eq(resource_setting("application/run/main_scene"), CITY_STAGE_SCENE, "Project setting application/run/main_scene")


func AC2_the_sandbox_loads_with_a_Control_root_and_the_Sandbox_script() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	var script := sandbox.get_script() as Script
	expect_eq(script.resource_path if script != null else "(no script)", SANDBOX_SCRIPT, "Script of the root of %s" % SANDBOX_SCENE)


func AC2_City_is_a_scene_unique_Node_with_the_CityNode_script() -> void:
	var city := _city(open_sandbox())
	if city == null:
		return
	expect_eq(city.get_class(), "Node", "Node type of the sandbox's %City")
	var script := city.get_script() as Script
	expect_eq(script.resource_path if script != null else "(no script)", CITY_SCRIPT, "Script of the sandbox's %City")


func AC2_ModuleBoxes_and_CodeEditorWindow_are_scene_unique_Controls() -> void:
	var sandbox := open_sandbox()
	var boxes := _in_sandbox(sandbox, "ModuleBoxes")
	var window := _in_sandbox(sandbox, "CodeEditorWindow")
	if boxes != null:
		expect(boxes is Control, "%%ModuleBoxes is a %s, not a Control." % boxes.get_class())
	if window != null:
		expect(window is Control, "%%CodeEditorWindow is a %s, not a Control (W1: not a Godot Window)." % window.get_class())


## W1: "its own scene in its own folder under game/UI/, instanced in the sandbox as the scene-unique CodeEditorWindow".
func AC2_CodeEditorWindow_is_an_instance_of_a_scene_under_UI() -> void:
	var window := _in_sandbox(open_sandbox(), "CodeEditorWindow")
	if window == null:
		return
	expect(window.scene_file_path.begins_with("res://UI/") and window.scene_file_path.ends_with(".tscn"),
			"%%CodeEditorWindow is not an instance of a scene under res://UI/ (its scene is \"%s\")." % window.scene_file_path)


func AC2_CodeEditor_is_an_instance_of_the_code_editor_scene_reached_through_CodeEditorWindow() -> void:
	var sandbox := open_sandbox()
	var window := _in_sandbox(sandbox, "CodeEditorWindow")
	var editor := _editor(sandbox)
	if window == null or editor == null:
		return
	expect_eq(editor.scene_file_path, CODE_EDITOR_SCENE, "The scene %CodeEditor is an instance of")
	expect(window.is_ancestor_of(editor), "%CodeEditor is not inside %CodeEditorWindow.")


func AC2_TitleBar_is_reached_through_CodeEditorWindow() -> void:
	var sandbox := open_sandbox()
	var window := _in_sandbox(sandbox, "CodeEditorWindow")
	var bar := _window_part(sandbox, "TitleBar")
	if window != null and bar != null:
		expect(window.is_ancestor_of(bar), "%TitleBar is not inside %CodeEditorWindow.")


func AC2_the_code_editor_scene_on_its_own_has_no_City_node() -> void:
	if not ResourceLoader.exists(CODE_EDITOR_SCENE):
		problem("%s does not exist." % CODE_EDITOR_SCENE)
		return
	# Not added to the tree: only what the scene file holds is read. Given a save folder of its own all the same
	# (spec 010 AC-30), so no copy of the editor made here could reach the player's save.
	var editor := (load(CODE_EDITOR_SCENE) as PackedScene).instantiate()
	use_own_save_folder(editor)
	for node: Node in [editor] + editor.find_children("*", "", true, false):
		var script := node.get_script() as Script
		if node.name == "City":
			problem("%s still holds a node named City (%s)." % [CODE_EDITOR_SCENE, editor.get_path_to(node)])
		if script != null and script.resource_path == CITY_SCRIPT:
			problem("%s still holds a node with the script CityNode.cs (%s)." % [CODE_EDITOR_SCENE, editor.get_path_to(node)])
	editor.free()


## S1: "It is 2D: a screen of Godot Controls, no 2D or 3D world, no camera."
func AC2_S1_the_sandbox_holds_no_2D_or_3D_world_and_no_camera() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	for node in sandbox.find_children("*", "", true, false):
		if node is Node2D or node is Node3D or node is Camera2D or node is Camera3D or node is SubViewport:
			problem("The sandbox holds a %s (%s): S1 allows Controls only, no 2D or 3D world and no camera."
					% [node.get_class(), sandbox.get_path_to(node)])


# --- One city (AC-5) -------------------------------------------------------------------------------

const AC5_PROGRAM := "import Housing\nimport Health\nprint(Housing.building_count, Health.operational_cost)\nHousing.expand()"


func _ac5_sandbox() -> Control:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null:
		return null
	_set_on(city, "HousingBuildingCount", 4)
	_set_on(city, "HealthBaseCost", 1000.0)
	_set_on(city, "HealthStaffCount", 2) # changed by spec 059 (B1, B2): no HealthBaseSalary; staff earn ServiceSalary 100
	# Spec 018: staff above the hospitals' jobs leave at the month step that runs first, so the 2 staff get a hospital.
	_set_on(city, "HealthBuildingCount", 1)
	_set_on(city, "HealthBudget", 100.0)
	# Spec 017: Housing.expand() pays its build cost; far more money than the two months can take.
	_set_on(city, "EconomyBudget", 1000000.0)
	return sandbox


func AC5_a_run_in_the_sandbox_reads_and_changes_the_sandbox_city() -> void:
	var sandbox := _ac5_sandbox()
	if sandbox == null:
		return
	# Changed by spec 059 (B1): operational_cost 1000 + 2 x 100 + 100 (was 1000 + 2 x 50 + 100 = 1200).
	expect_eq(_run(sandbox, AC5_PROGRAM), ["4 1300"] as Array[String], "Console after the run")
	_expect_value(_city(sandbox), "HousingBuildingCount", 5)
	expect_eq(_run(sandbox, AC5_PROGRAM), ["5 1300"] as Array[String], "Console after pressing Apply again with the same program and another month")


## Spec 031 ("Changes to earlier specs", spec 011 AC-5): the boxes and the Modules panel show the change at their next
## refresh (B8); "a check may wait for that refresh (0.5 s), or call Refresh() itself". This one calls Refresh() on both.
func AC5_after_the_run_the_housing_box_and_the_modules_panel_show_5_at_their_next_refresh() -> void:
	var sandbox := _ac5_sandbox()
	if sandbox == null:
		return
	var panel := _in_editor(sandbox, "ModulesPanel")
	var housing := _section(panel, "Housing") if panel != null else null
	if housing != null:
		_unfold(housing)
	_run(sandbox, AC5_PROGRAM)
	if not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "Housing", "building_count"), "5",
			"Housing box: the value next to building_count after the run, at the boxes' next refresh")
	if panel != null and housing != null:
		if not panel.has_method("Refresh"):
			problem("%ModulesPanel has no method Refresh().")
			return
		panel.call("Refresh")
		expect_eq(_section_value(housing, "building_count"), "5",
				"Modules panel, Housing unfolded: the value next to building_count after the run, at the panel's next refresh")


# --- Module boxes (AC-7 to AC-12) ------------------------------------------------------------------

## Restated by spec 033 (D2): seven boxes. Restated by spec 035 (F3): eight boxes. Restated by spec 037 (E2): nine.
## Restated by spec 039 (G3): ten. Restated by spec 040 (G4): eleven. Restated by spec 041 (G4): twelve. Restated by
## spec 043 (E3): thirteen. Restated by spec 045 (E2): fourteen. Restated by spec 046 (E2): fifteen. Restated by spec 047
## (D2): sixteen. Restated by spec 048 (D2): seventeen. Restated by spec 049 (D2): eighteen. Restated by spec 051 (C2):
## nineteen. Restated by spec 052 (C2): twenty.
func AC7_ModuleBoxes_has_exactly_twenty_direct_children_each_a_PanelContainer() -> void:
	var holder := _in_sandbox(open_sandbox(), "ModuleBoxes")
	if holder == null:
		return
	var kinds: Array[String] = []
	for child in holder.get_children():
		kinds.append("%s (%s)" % [child.name, child.get_class()])
		if not child is PanelContainer:
			problem("%%ModuleBoxes has the direct child %s, a %s: every direct child is a box, a PanelContainer." % [child.name, child.get_class()])
	expect_eq(holder.get_child_count(), 20, "Number of direct children of %%ModuleBoxes (%s)" % [kinds])


func AC7_twenty_boxes_titled_like_the_modules_in_order() -> void:
	var sandbox := open_sandbox()
	if _in_sandbox(sandbox, "ModuleBoxes") == null:
		return
	var titles: Array[String] = []
	for box in _boxes(sandbox):
		var labels := _labels_in(box)
		titles.append(labels[0].text if not labels.is_empty() else "(no visible label)")
	expect_eq(titles, MODULES, "Titles of the boxes, the PanelContainers that are direct children of %ModuleBoxes (the first visible label of each), in tree order")


## "With every property of %City set to 0 and the boxes refreshed" (D-044).
func AC8_with_every_value_0_each_box_lists_its_variables_and_nothing_else() -> void:
	var sandbox := _sandbox_at_zero()
	if sandbox == null:
		return
	for module: String in MODULES:
		var box := _box(sandbox, module)
		if box == null:
			continue
		var expected: Array[String] = [module]
		for variable: String in VARIABLES[module]:
			expected.append(variable)
			expected.append(_text_at_zero(module, variable))
		expect_eq(_texts_in(box), expected, "Texts in the %s box, in tree order" % module)


func AC8_with_the_city_of_spec_006_AC1_each_box_shows_every_value_as_print_does() -> void:
	var sandbox := _sandbox_with_spec006_city()
	if sandbox == null:
		return
	for module: String in MODULES:
		var box := _box(sandbox, module)
		if box == null:
			continue
		var expected: Array[String] = [module]
		var variables: Array = VARIABLES[module]
		# Every variable must have its expected text: a row of SPEC006_AC1_TEXTS shorter or longer than VARIABLES is a
		# problem of this check, reported rather than left to an index error that would let the check pass.
		if not SPEC006_AC1_TEXTS.has(module):
			problem("SPEC006_AC1_TEXTS has no row for %s." % module)
			continue
		var texts: Array = SPEC006_AC1_TEXTS[module]
		if texts.size() != variables.size():
			problem("SPEC006_AC1_TEXTS[\"%s\"] has %d values for %d variables." % [module, texts.size(), variables.size()])
			continue
		for index in variables.size():
			expected.append(variables[index])
			expected.append(texts[index])
		expect_eq(_texts_in(box), expected, "Texts in the %s box, in tree order, with the city of spec 006 AC-1" % module)


func AC8_no_box_shows_a_method_or_the_hidden_health_values() -> void:
	var sandbox := _sandbox_at_zero()
	if sandbox == null:
		return
	for box in _boxes(sandbox):
		for text in _texts_in(box):
			if text.contains("(") or text in ["base_cost", "base_salary", "BaseCost", "BaseSalary"]:
				problem("A box shows \"%s\": the boxes list variables only (no method, no base cost or base salary)." % text)


func AC9_after_a_refresh_the_values_are_those_of_the_node() -> void:
	var sandbox := _sandbox_with_spec006_city()
	if sandbox == null:
		return
	expect_eq(_box_value(sandbox, "Population", "count"), "1200", "Population box: the value next to count")
	expect_eq(_box_value(sandbox, "Population", "happiness"), "72.5", "Population box: the value next to happiness")
	expect_eq(_box_value(sandbox, "Economy", "profit"), "250", "Economy box: the value next to profit")
	expect_eq(_box_value(sandbox, "Commercial", "revenue"), "410.5", "Commercial box: the value next to revenue")
	expect_eq(_box_value(sandbox, "Health", "operational_cost"), "2600", "Health box: the value next to operational_cost") # changed by spec 059 (B1)

	_set_on(_city(sandbox), "PopulationCount", 5)
	_refresh_boxes(sandbox)
	expect_eq(_box_value(sandbox, "Population", "count"), "5",
			"Population box: the value next to count after PopulationCount = 5 and a refresh")


## Spec 031 ("Changes to earlier specs", spec 011 AC-10): "the boxes show the change at their next refresh (B8)", so
## the check calls %ModuleBoxes.Refresh() after the run, as the boxes' 0.5 s refresh would.
func AC10_after_a_run_that_succeeds_the_boxes_show_the_change_at_their_next_refresh() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null:
		return
	_set_on(city, "HousingBuildingCount", 0)
	_set_on(city, "EconomyBudget", 1000000.0)  # spec 017: the house is paid for
	_run(sandbox, "import Housing\nHousing.expand()")
	if not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "Housing", "building_count"), "1",
			"Housing box: the value next to building_count after running Housing.expand(), at the boxes' next refresh")


func AC10_after_a_run_that_fails_the_boxes_show_the_change_at_their_next_refresh() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null:
		return
	_set_on(city, "PopulationCount", 9)
	# Spec 019: the month that passes applies PopulationGrowth (M1); at 0, with the sandbox's 20 houses, 9 people stay.
	_set_on(city, "PopulationGrowth", 0)
	_set_on(city, "HousingBuildingCount", 20)
	var lines := _run(sandbox, "print(1 / 0)")
	expect(not lines.is_empty() and lines[-1].begins_with("main.ai:1:"),
			"Setup: the run of print(1 / 0) did not end with a Runtime error line at main.ai:1; the console shows %s." % [lines])
	if not _refresh_boxes(sandbox):
		return
	expect_eq(_box_value(sandbox, "Population", "count"), "9",
			"Population box: the value next to count after PopulationCount = 9 and a run that fails, at the boxes' next refresh")


func AC11_the_boxes_refresh_every_half_second() -> void:
	var boxes := _in_sandbox(open_sandbox(), "ModuleBoxes")
	if boxes == null:
		return
	if not "RefreshInterval" in boxes:
		problem("%ModuleBoxes has no property RefreshInterval.")
		return
	var interval: Variant = boxes.get("RefreshInterval")
	expect(typeof(interval) == TYPE_FLOAT and is_equal_approx(interval, 0.5),
			"%%ModuleBoxes.RefreshInterval: expected 0.5 (seconds), got %s." % [interval])


func AC12_a_long_value_is_cut_off_with_an_ellipsis_and_does_not_wrap() -> void:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null:
		return
	_set_on(city, "EconomyBudget", LONG_BUDGET)
	_refresh_boxes(sandbox)
	var label := _box_value_label(sandbox, "Economy", "budget")
	if label == null:
		return
	var what := "Economy box: the value label of budget"
	expect_eq(label.text, LONG_BUDGET_TEXT, "%s, text" % what)
	# 3 and 4 trim with an ellipsis; 5 and 6 are their _FORCE forms.
	expect(label.text_overrun_behavior in [TextServer.OVERRUN_TRIM_ELLIPSIS, TextServer.OVERRUN_TRIM_WORD_ELLIPSIS, 5, 6],
			"%s is not cut off with an ellipsis when too long (text_overrun_behavior is %d)." % [what, label.text_overrun_behavior])
	if "ellipsis_char" in label:
		expect_eq(label.get("ellipsis_char"), "…", "%s, the character it is cut off with" % what)
	expect(label.autowrap_mode == TextServer.AUTOWRAP_OFF, "%s wraps its text (autowrap_mode is %d)." % [what, label.autowrap_mode])


# --- Module boxes: look values (AC-14) -------------------------------------------------------------

func AC14_each_box_is_white_with_10px_corners_and_the_card_shadow() -> void:
	var sandbox := open_sandbox()
	if _in_sandbox(sandbox, "ModuleBoxes") == null:
		return
	var boxes := _boxes(sandbox)
	if boxes.is_empty():
		problem("There is no box (PanelContainer) under %ModuleBoxes.")
	for box in boxes:
		var labels := _labels_in(box)
		var what := "The %s box (panel)" % (labels[0].text if not labels.is_empty() else str(box.name))
		var style := flat_box(box, "panel", what)
		if style == null:
			continue
		expect_fill(style, SURFACE, what)
		expect_corner_radius(style, CARD_RADIUS, what)
		expect_colour(style.shadow_color, CARD_SHADOW, "%s, shadow colour" % what, CARD_SHADOW_OPACITY)
		expect_eq(style.shadow_size, CARD_SHADOW_WIDTH, "%s, shadow width" % what)
		expect_eq(style.shadow_offset, CARD_SHADOW_SHIFT, "%s, shadow shift (right, down)" % what)


func AC14_box_titles_are_inter_semibold_14_in_the_text_colour() -> void:
	var sandbox := _sandbox_at_zero()
	if sandbox == null:
		return
	for module: String in MODULES:
		var rows := _rows(sandbox, module)
		if rows.is_empty():
			continue
		var title: Label = rows["title"]
		var what := "The title of the %s box" % module
		_expect_inter(_font_of(title), SEMI_BOLD, what)
		expect_eq(_font_size_of(title), BOX_TITLE_SIZE, "%s, font size" % what)
		expect_colour(_text_colour(title), TEXT, "%s, text colour" % what)


func AC14_variable_names_are_jetbrains_mono_regular_13_in_the_text_colour() -> void:
	var sandbox := _sandbox_at_zero()
	if sandbox == null:
		return
	for module: String in MODULES:
		var rows := _rows(sandbox, module)
		if rows.is_empty():
			continue
		for label: Label in rows["names"]:
			var what := "%s box: the name label \"%s\"" % [module, label.text]
			_expect_code_font(_font_of(label), what)
			expect_eq(_font_size_of(label), ROW_TEXT_SIZE, "%s, font size" % what)
			expect_colour(_text_colour(label), TEXT, "%s, text colour" % what)


func AC14_values_are_jetbrains_mono_regular_13_secondary_and_right_aligned() -> void:
	var sandbox := _sandbox_at_zero()
	if sandbox == null:
		return
	for module: String in MODULES:
		var rows := _rows(sandbox, module)
		if rows.is_empty():
			continue
		var names: Array = rows["names"]
		var values: Array = rows["values"]
		for index in values.size():
			var label: Label = values[index]
			var what := "%s box: the value label of %s" % [module, (names[index] as Label).text]
			_expect_code_font(_font_of(label), what)
			expect_eq(_font_size_of(label), ROW_TEXT_SIZE, "%s, font size" % what)
			expect_colour(_text_colour(label), SECONDARY_TEXT, "%s, text colour" % what)
			expect(label.horizontal_alignment == HORIZONTAL_ALIGNMENT_RIGHT, "%s is not right-aligned." % what)


# --- Module boxes: layout at the default window size (AC-15, as B5 states it) ----------------------

## Restated by spec 033 (D2): seven boxes in three rows; Administration alone at the left of the third row, which ends
## 8 units above the bottom edge. Restated by spec 035 (F3): eight boxes, Utilities beside Administration in the middle
## of the third row. Restated by spec 037 (E2, AC-27): nine boxes, Telecom at the right of the third row.
## Restated by spec 039 (G3, G3a, AC-22): ten boxes in three columns and four rows; Offices alone at the left of the
## fourth row, which ends 8 units above the bottom edge; the rows share the height equally.
## Restated by spec 040 (G4, AC-28): eleven boxes, Security beside Offices in the middle of the fourth row.
## Restated by spec 041 (G4, AC-26): twelve boxes, Emergency at the right of the fourth row, so four full rows.
## Restated by spec 043 (E3, AC-26, D-167): thirteen boxes in five rows, Education alone at the left of the fifth; the rows
## share the height equally (a fifth of what the top band and the gaps leave).
## Restated by spec 045 (E2, AC-29, D-167): fourteen boxes, Transport beside Education in the middle of the fifth row.
## Restated by spec 046 (E2, AC-29, D-167): fifteen boxes, Leisure at the right of the fifth row, so five full rows.
## Restated by spec 047 (D2, AC-14, D-167): sixteen boxes in six rows, Environment alone at the left of the sixth, which
## ends 8 px above the bottom edge; the rows share the height equally (a sixth of what the top band and the gaps leave).
## Restated by spec 048 (D2, AC-15, D-167): seventeen boxes, Tourism beside Environment in the middle of the sixth row.
## Restated by spec 049 (D2, AC-23): eighteen boxes, NaturalEvents at the right of the sixth row, so every row is full.
## Restated by spec 051 (C2, AC-13, D-179): nineteen boxes in four columns and five rows, filled left to right: the fifth row
## holds Tourism, NaturalEvents and ForeignEvents from the left and its fourth place is empty; the boxes are a quarter of
## what the edges and gaps leave across and a fifth of what the top band and the gaps leave down.
## Restated by spec 052 (C2, AC-16, D-179): twenty boxes; InternalEvents takes the fourth place of the fifth row, so every row
## is full.
func AC15_B5_twenty_equal_boxes_in_four_columns_and_five_rows_8px_apart_below_the_top_band() -> void:
	var sandbox := open_sandbox()
	if sandbox == null or _in_sandbox(sandbox, "ModuleBoxes") == null:
		return
	if not _laid_out_at_default_size(sandbox):
		return
	var boxes := _boxes(sandbox)
	if boxes.size() != 20:
		problem("Expected twenty boxes under %%ModuleBoxes, found %d." % boxes.size())
		return
	var area := sandbox.get_global_rect()
	var rects: Array[Rect2] = []
	for box in boxes:
		var rect := box.get_global_rect()
		rect.position -= area.position
		rects.append(rect)
	var size := rects[0].size
	_expect_near(size.x, (area.size.x - 5 * GAP) / 4.0, "Box 1's width (a quarter of what the 8 px edges and gaps leave)")
	_expect_near(size.y, (area.size.y - TOP_BAND - 5 * GAP) / 5.0,
			"Box 1's height (a fifth of what the top band, the gaps and the bottom edge leave)")
	for index in 20:
		var rect := rects[index]
		var what := "Box %d (%s)" % [index + 1, MODULES[index]]
		_expect_near(rect.size.x, size.x, "%s, width (the same as the first box's)" % what)
		_expect_near(rect.size.y, size.y, "%s, height (the same as the first box's)" % what)
		var column := index % 4
		var row := floori(index / 4.0)
		if column == 0:
			_expect_near(rect.position.x, GAP, "%s, left edge (8 px from the sandbox's left edge)" % what)
		else:
			_expect_near(rect.position.x - rects[index - 1].end.x, GAP, "%s, gap to the box on its left" % what)
			_expect_near(rect.position.y, rects[index - 1].position.y, "%s, top edge (the same row as the box on its left)" % what)
		if column == 3:
			_expect_near(area.size.x - rect.end.x, GAP, "%s, right edge (8 px from the sandbox's right edge)" % what)
		if row == 0:
			_expect_near(rect.position.y, TOP_BAND, "%s, top edge (right below the 48 px top band)" % what)
		else:
			_expect_near(rect.position.y - rects[index - 4].end.y, GAP, "%s, gap to the box above it" % what)
		if row == 4:
			_expect_near(area.size.y - rect.end.y, GAP, "%s, bottom edge (8 px from the sandbox's bottom edge)" % what)
	# Restated by spec 052 (C2): the fourth place of the fifth row holds InternalEvents, the twentieth box (checked above).


## Restated by spec 039 (G3b, D-167, which replaces "every row shown without scrolling"): every label is inside its box
## across; the title is inside the box and in no scroll area; every other label sits in one ScrollContainer of its box,
## which lies inside the box and clips what does not fit.
func AC15_G3_every_row_is_inside_its_box_or_in_its_boxs_scroll_area() -> void:
	var sandbox := open_sandbox()
	var holder := _in_sandbox(sandbox, "ModuleBoxes")
	if holder == null or not _laid_out_at_default_size(sandbox):
		return
	for box in _boxes(sandbox):
		var rect := box.get_global_rect()
		var labels := _labels_in(box)
		if labels.is_empty():
			problem("The box %s shows no label." % box.name)
			continue
		var title := labels[0]
		if not rect.grow(0.5).encloses(title.get_global_rect()):
			problem("The title \"%s\" (%s) is not inside its box (%s)." % [title.text, title.get_global_rect(), rect])
		for index in labels.size():
			var label := labels[index]
			var inside := label.get_global_rect()
			if inside.position.x < rect.position.x - 0.5 or inside.end.x > rect.end.x + 0.5:
				problem("The label \"%s\" (%s) of the %s box reaches outside its box across (%s)." % [label.text, inside, title.text, rect])
			var scrolls: Array[ScrollContainer] = []
			var at := label.get_parent()
			while at != null and at != box:
				if at is ScrollContainer:
					scrolls.append(at as ScrollContainer)
				at = at.get_parent()
			if index == 0:
				expect(scrolls.is_empty(), "The title of the %s box is inside a ScrollContainer: G3b keeps the title fixed." % title.text)
				continue
			if scrolls.size() != 1:
				problem("The label \"%s\" of the %s box is in %d ScrollContainers; G3b puts the rows in exactly one." % [label.text, title.text, scrolls.size()])
				continue
			var scroll := scrolls[0]
			if not rect.grow(0.5).encloses(scroll.get_global_rect()):
				problem("The scroll area of the %s box (%s) is not inside its box (%s)." % [title.text, scroll.get_global_rect(), rect])
			if not scroll.clip_contents and not rect.grow(0.5).encloses(inside):
				problem("The label \"%s\" of the %s box lies outside its box and its scroll area does not clip it." % [label.text, title.text])


# --- The editor window (AC-17 to AC-23) ------------------------------------------------------------

func AC17_the_window_is_visible_at_launch() -> void:
	var window := _in_sandbox(open_sandbox(), "CodeEditorWindow") as Control
	if window != null:
		expect(window.visible, "%CodeEditorWindow is hidden at launch.")


func AC17_the_window_is_85_percent_of_the_sandbox_and_centred() -> void:
	var sandbox := open_sandbox()
	var window := _in_sandbox(sandbox, "CodeEditorWindow") as Control
	if window == null or not _laid_out_at_default_size(sandbox):
		return
	var area := sandbox.get_global_rect()
	var rect := window.get_global_rect()
	_expect_near(rect.size.x, area.size.x * WINDOW_SHARE, "%CodeEditorWindow's width (85 % of the sandbox's)")
	_expect_near(rect.size.y, area.size.y * WINDOW_SHARE, "%CodeEditorWindow's height (85 % of the sandbox's)")
	_expect_near(rect.get_center().x, area.get_center().x, "%CodeEditorWindow's centre, x (the sandbox's centre)")
	_expect_near(rect.get_center().y, area.get_center().y, "%CodeEditorWindow's centre, y (the sandbox's centre)")


func AC17_the_code_area_has_keyboard_focus_at_launch() -> void:
	var code := _code_input(open_sandbox())
	if code != null:
		expect(code.has_focus(), "%%CodeInput does not have keyboard focus at launch (the focus is on %s)." % [root.gui_get_focus_owner()])


func AC18_toggle_code_editor_has_exactly_one_event_ctrl_tab() -> void:
	if not InputMap.has_action(TOGGLE_ACTION):
		problem("The project's input map has no action %s." % TOGGLE_ACTION)
		return
	var events := InputMap.action_get_events(TOGGLE_ACTION)
	var shown: Array[String] = []
	for event in events:
		shown.append(event.as_text())
	if events.size() != 1:
		problem("The action %s has %d events (%s); expected exactly one, Ctrl+Tab." % [TOGGLE_ACTION, events.size(), shown])
		return
	var key := events[0] as InputEventKey
	if key == null:
		problem("The event of %s is not a key event: %s." % [TOGGLE_ACTION, shown])
		return
	expect(key.keycode == KEY_TAB, "The event of %s is not the Tab key by key code (keycode %d, %s)." % [TOGGLE_ACTION, key.keycode, shown])
	expect(key.ctrl_pressed or key.command_or_control_autoremap, "The event of %s does not hold Ctrl (%s)." % [TOGGLE_ACTION, shown])
	expect(not key.shift_pressed, "The event of %s holds Shift (%s)." % [TOGGLE_ACTION, shown])
	expect(not key.alt_pressed, "The event of %s holds Alt (%s)." % [TOGGLE_ACTION, shown])
	expect(not key.meta_pressed, "The event of %s holds Meta (%s)." % [TOGGLE_ACTION, shown])


## Sets up AC-19: %CodeInput holds `var a = 1`, has keyboard focus, the caret at the end of the line.
func _ac19_sandbox() -> Control:
	var sandbox := open_sandbox()
	var code := _code_input(sandbox)
	if code == null or _window(sandbox) == null:
		return null
	code.text = "var a = 1"
	code.grab_focus()
	code.set_caret_line(0)
	code.set_caret_column(9)
	if not code.has_focus():
		problem("Setup: %CodeInput cannot take keyboard focus.")
		return null
	return sandbox


func AC19_ctrl_tab_hides_the_window_and_keeps_the_code() -> void:
	var sandbox := _ac19_sandbox()
	if sandbox == null:
		return
	_ctrl_tab(sandbox)
	expect(not _window(sandbox).visible, "After Ctrl+Tab, %CodeEditorWindow is still visible.")
	expect_eq(_code_input(sandbox).text, "var a = 1", "%CodeInput.text after Ctrl+Tab")


func AC19_ctrl_tab_again_shows_it_with_the_focus_and_the_caret_where_it_was() -> void:
	var sandbox := _ac19_sandbox()
	if sandbox == null:
		return
	var window := _window(sandbox)
	var code := _code_input(sandbox)
	_ctrl_tab(sandbox)
	if window.visible:
		problem("Setup: after the first Ctrl+Tab, %CodeEditorWindow is still visible.")
		return
	_ctrl_tab(sandbox)
	expect(window.visible, "After a second Ctrl+Tab, %CodeEditorWindow is hidden.")
	expect_eq(code.text, "var a = 1", "%CodeInput.text after Ctrl+Tab twice")
	expect(code.has_focus(), "After Ctrl+Tab twice, %%CodeInput does not have keyboard focus (the focus is on %s)." % [root.gui_get_focus_owner()])
	expect_eq([code.get_caret_line(), code.get_caret_column()], [0, 9], "Caret of %CodeInput (line, column) after Ctrl+Tab twice")


func AC19_a_held_keys_repeat_does_nothing() -> void:
	var sandbox := _ac19_sandbox()
	if sandbox == null:
		return
	var window := _window(sandbox)
	var code := _code_input(sandbox)
	_ctrl_tab(sandbox, true, true)
	expect(window.visible, "A repeat of Ctrl+Tab (echo) hid %CodeEditorWindow.")
	expect_eq(code.text, "var a = 1", "%CodeInput.text after a repeat of Ctrl+Tab (echo) with the window shown")
	_ctrl_tab(sandbox)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	_ctrl_tab(sandbox, true, true)
	expect(not window.visible, "With the window hidden, a repeat of Ctrl+Tab (echo) showed %CodeEditorWindow.")


func AC19_releasing_the_keys_does_nothing() -> void:
	var sandbox := _ac19_sandbox()
	if sandbox == null:
		return
	var window := _window(sandbox)
	var code := _code_input(sandbox)
	_ctrl_tab(sandbox, false)
	expect(window.visible, "Releasing Ctrl+Tab hid %CodeEditorWindow.")
	expect_eq(code.text, "var a = 1", "%CodeInput.text after releasing Ctrl+Tab")
	_ctrl_tab(sandbox)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	_ctrl_tab(sandbox, false)
	expect(not window.visible, "With the window hidden, releasing Ctrl+Tab showed %CodeEditorWindow.")


## K2: "Only exactly Ctrl+Tab toggles." Each combination is sent pressed (not an echo), then released.
func AC19_ctrl_tab_with_shift_alt_or_meta_held_as_well_does_nothing() -> void:
	var sandbox := _ac19_sandbox()
	if sandbox == null:
		return
	var window := _window(sandbox)
	var code := _code_input(sandbox)
	var combinations := [["Shift", true, false, false], ["Alt", false, true, false], ["Meta", false, false, true]]
	for held: Array in combinations:
		_push_key(sandbox, KEY_TAB, "", true, true, false, held[1], held[2], held[3])
		_push_key(sandbox, KEY_TAB, "", true, false, false, held[1], held[2], held[3])
		expect(window.visible, "Tab with Ctrl and %s held hid %%CodeEditorWindow." % held[0])
		expect_eq(code.text, "var a = 1", "%%CodeInput.text after Tab with Ctrl and %s held" % held[0])
		window.visible = true
	_ctrl_tab(sandbox)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	for held: Array in combinations:
		_push_key(sandbox, KEY_TAB, "", true, true, false, held[1], held[2], held[3])
		_push_key(sandbox, KEY_TAB, "", true, false, false, held[1], held[2], held[3])
		expect(not window.visible, "With the window hidden, Tab with Ctrl and %s held showed %%CodeEditorWindow." % held[0])
		window.visible = false


func AC19_with_the_window_hidden_and_nothing_focused_ctrl_tab_shows_it_with_the_focus_at_once() -> void:
	var sandbox := _ac19_sandbox()
	if sandbox == null:
		return
	var window := _window(sandbox)
	_ctrl_tab(sandbox)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	root.gui_release_focus()
	if root.gui_get_focus_owner() != null:
		problem("Setup: %s still has the focus after gui_release_focus()." % root.gui_get_focus_owner())
		return
	_ctrl_tab(sandbox)
	expect(window.visible, "With nothing focused, Ctrl+Tab did not show %CodeEditorWindow.")
	var code := _code_input(sandbox)
	expect(code != null and code.has_focus(),
			"Right after Ctrl+Tab showed the window (no frame in between), %%CodeInput does not have keyboard focus (the focus is on %s)."
			% [root.gui_get_focus_owner()])


func AC20_tab_alone_still_indents_and_the_window_stays() -> void:
	var sandbox := open_sandbox()
	var code := _code_input(sandbox)
	var window := _window(sandbox)
	if code == null or window == null:
		return
	code.text = ""
	code.grab_focus()
	_key(sandbox, KEY_TAB)
	expect(window.visible, "After Tab alone, %CodeEditorWindow is hidden.")
	expect(code.text != "", "After Tab alone in the empty, focused %CodeInput, its text is still empty (no indent).")


func AC21_a_hidden_editor_takes_no_typing_and_F5_does_not_run() -> void:
	var sandbox := open_sandbox()
	var code := _code_input(sandbox)
	var console := _in_editor(sandbox, "Console") as RichTextLabel
	var city := _city(sandbox)
	var window := _window(sandbox)
	if code == null or console == null or city == null or window == null:
		return
	code.text = VISIBLE_PROGRAM
	code.grab_focus()
	var console_before := console.get_parsed_text()
	var city_before := _values(city)
	_ctrl_tab(sandbox)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	_key(sandbox, KEY_A, "a")
	_key(sandbox, KEY_F5)
	expect_eq(code.text, VISIBLE_PROGRAM, "%CodeInput.text after pressing a and F5 with the window hidden")
	expect_eq(console.get_parsed_text(), console_before, "The Console's text after pressing a and F5 with the window hidden")
	_expect_unchanged(city, city_before, "After pressing a and F5 with the window hidden")

	# The same F5, with the window shown again, runs the program (spec 031 B10): the key presses above did reach the game.
	_ctrl_tab(sandbox)
	if not window.visible:
		problem("Setup: the second Ctrl+Tab did not show %CodeEditorWindow.")
		return
	_key(sandbox, KEY_F5)
	expect(console.get_parsed_text() == RUNNING_LINE,
			"Setup: with the window shown again, the same F5 key press does not run the program (the Console shows \"%s\")."
			% console.get_parsed_text())


func AC21_hiding_and_showing_keeps_the_undo_history() -> void:
	var sandbox := open_sandbox()
	var code := _code_input(sandbox)
	if code == null or _window(sandbox) == null:
		return
	code.text = ""
	code.clear_undo_history()
	code.grab_focus()
	_key(sandbox, KEY_X, "x")
	if code.text != "x":
		problem("Setup: typing x into the empty, focused %%CodeInput gives \"%s\"." % code.text)
		return
	_ctrl_tab(sandbox)
	_ctrl_tab(sandbox)
	if not _window(sandbox).visible:
		problem("Setup: Ctrl+Tab twice did not leave %CodeEditorWindow shown.")
		return
	expect_eq(code.text, "x", "%CodeInput.text after hiding and showing the window")
	code.undo()
	expect_eq(code.text, "", "%CodeInput.text after Undo(), once the window was hidden and shown")


func AC22_hiding_and_showing_keeps_the_open_file_the_files_the_console_and_the_folding() -> void:
	var sandbox := open_sandbox()
	var editor := _editor(sandbox)
	var code := _code_input(sandbox)
	var list := _in_editor(sandbox, "FileList") as ItemList
	var tab := _in_editor(sandbox, "FileTab") as TabBar
	var console := _in_editor(sandbox, "Console") as RichTextLabel
	var panel := _in_editor(sandbox, "ModulesPanel")
	if editor == null or code == null or list == null or tab == null or console == null or panel == null:
		return
	if not _create(sandbox, "bus"):
		return
	code.set_caret_line(code.get_line_count() - 1)
	code.set_caret_column(code.get_line(code.get_line_count() - 1).length())
	code.insert_text_at_caret("\n# stops at the school")
	press_apply(editor)
	var economy := _section(panel, "Economy")
	if economy == null:
		return
	_unfold(economy)

	var before := _editor_state(list, tab, code, console, panel)
	if before["tab"] != "Bus.ai":
		problem("Setup: after creating Bus with New File, the open file is %s, not Bus.ai." % before["tab"])
		return
	_ctrl_tab(sandbox)
	if _window(sandbox).visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	_ctrl_tab(sandbox)
	var after := _editor_state(list, tab, code, console, panel)
	for part: String in before:
		expect_eq(after[part], before[part], "After hiding and showing the window, %s" % part)


func AC23_ctrl_tab_does_nothing_while_the_new_file_dialog_is_open_and_works_once_it_is_cancelled() -> void:
	var sandbox := open_sandbox()
	var window := _window(sandbox)
	var dialog := _in_editor(sandbox, "NewFileDialog") as ConfirmationDialog
	if window == null or dialog == null or not _choose_new_file(sandbox):
		return
	_ctrl_tab(sandbox)
	expect(window.visible, "With the New File dialog open, Ctrl+Tab hid %CodeEditorWindow.")
	expect(dialog.visible, "With the New File dialog open, Ctrl+Tab closed %NewFileDialog.")
	dialog.canceled.emit()
	if dialog.visible:
		problem("Setup: Cancel (%NewFileDialog's canceled) did not close the dialog.")
		return
	_ctrl_tab(sandbox)
	expect(not window.visible, "After the New File dialog was cancelled, Ctrl+Tab did not hide %CodeEditorWindow.")


func AC23_ctrl_tab_does_nothing_while_the_files_menu_is_open_and_works_once_it_is_closed() -> void:
	var sandbox := open_sandbox()
	_expect_menu_blocks_ctrl_tab(sandbox, _in_editor(sandbox, "FilesMenu") as PopupMenu, "the Files card's right-click menu (%FilesMenu)")


func AC23_ctrl_tab_does_nothing_while_the_code_area_menu_is_open_and_works_once_it_is_closed() -> void:
	var sandbox := open_sandbox()
	var code := _code_input(sandbox)
	if code == null:
		return
	_expect_menu_blocks_ctrl_tab(sandbox, code.get_menu(), "the code area's right-click menu (%CodeInput's menu)")


# --- Popups and Ctrl+Tab (AC-24, as K3 and K4 state it) --------------------------------------------

## K3: "the code area's right-click menu (spec 003 AC-26) with its submenus".
func AC24_K3_ctrl_tab_does_nothing_while_a_submenu_of_the_code_area_menu_is_open() -> void:
	var sandbox := open_sandbox()
	var window := _window(sandbox)
	var code := _code_input(sandbox)
	if window == null or code == null:
		return
	var menu := code.get_menu()
	var submenu: PopupMenu = null
	for index in menu.item_count:
		if menu.get_item_submenu_node(index) != null:
			submenu = menu.get_item_submenu_node(index)
			break
	if submenu == null:
		problem("Setup: the code area's right-click menu has no submenu.")
		return
	menu.popup()
	submenu.popup()
	if not submenu.visible:
		problem("Setup: the submenu of the code area's right-click menu did not open (popup()).")
		return
	_ctrl_tab(sandbox)
	expect(window.visible, "With a submenu of the code area's right-click menu open, Ctrl+Tab hid %CodeEditorWindow.")
	expect(submenu.visible, "With a submenu of the code area's right-click menu open, Ctrl+Tab closed the submenu.")


func AC24_K4_hiding_closes_the_suggestion_list_and_showing_does_not_bring_it_back() -> void:
	var sandbox := open_sandbox()
	var code := _code_input(sandbox)
	var window := _window(sandbox)
	var box := _in_editor(sandbox, "CompletionDescription") as Control
	if code == null or window == null or box == null:
		return
	code.grab_focus()
	code.text = "pr"
	code.set_caret_line(0)
	code.set_caret_column(2)
	code.request_code_completion(true)
	if code.get_code_completion_selected_index() < 0:
		problem("Setup: typing pr and asking for suggestions did not open the suggestion list.")
		return
	_refresh_description(box)
	_ctrl_tab(sandbox)
	if window.visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	expect(code.get_code_completion_selected_index() < 0, "After Ctrl+Tab hid the window, the suggestion list is still open.")
	expect(not box.is_visible_in_tree(), "After Ctrl+Tab hid the window, %CompletionDescription is still shown.")
	_ctrl_tab(sandbox)
	_refresh_description(box)
	expect(code.get_code_completion_selected_index() < 0, "After Ctrl+Tab showed the window again, the suggestion list is open again.")
	expect(not box.is_visible_in_tree(), "After Ctrl+Tab showed the window again, %CompletionDescription is shown again.")


# --- Saving while hidden (AC-25, as K4 states it, changed by spec 015 A4: only a successful Apply saves) ---

func AC25_K4_A4_quitting_while_the_window_is_hidden_keeps_the_applied_code_on_disk() -> void:
	var folder := check_folder()
	var sandbox := open_sandbox(folder)
	var code := _code_input(sandbox)
	if code == null or _window(sandbox) == null:
		return
	code.text = "print(\"applied\")"
	if not press_apply(_editor(sandbox)):
		return
	code.grab_focus()
	code.text = "print(\"hidden\")"
	_ctrl_tab(sandbox)
	if _window(sandbox).visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	sandbox.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	_expect_file(folder, "main.ai", "print(\"applied\")", "after quitting (close request) with the window hidden and an unapplied edit")


func AC25_K4_A4_leaving_the_tree_while_the_window_is_hidden_keeps_the_applied_code_on_disk() -> void:
	var folder := check_folder()
	var sandbox := open_sandbox(folder)
	var code := _code_input(sandbox)
	if code == null or _window(sandbox) == null:
		return
	code.text = "print(\"applied\")"
	if not press_apply(_editor(sandbox)):
		return
	code.grab_focus()
	code.text = "print(\"gone\")"
	_ctrl_tab(sandbox)
	if _window(sandbox).visible:
		problem("Setup: Ctrl+Tab did not hide %CodeEditorWindow.")
		return
	sandbox.get_parent().remove_child(sandbox)
	sandbox.free()
	_expect_file(folder, "main.ai", "print(\"applied\")", "after removing the sandbox from the tree with the window hidden and an unapplied edit")


# --- Title bar and dots (AC-26, AC-27 as W5 states it) ---------------------------------------------

func AC26_title_bar_and_the_three_dots_are_inside_the_window() -> void:
	var sandbox := open_sandbox()
	var window := _window(sandbox)
	if window == null:
		return
	var bar := _window_part(sandbox, "TitleBar")
	if bar != null:
		expect(bar is Control, "%%TitleBar is a %s, not a Control." % bar.get_class())
		expect(window.is_ancestor_of(bar), "%TitleBar is not inside %CodeEditorWindow.")
	for dot_name in DOTS:
		var dot := _window_part(sandbox, dot_name)
		if dot == null:
			continue
		expect(dot is Control, "%%%s is a %s, not a Control." % [dot_name, dot.get_class()])
		if bar != null:
			expect(bar.is_ancestor_of(dot), "%%%s is not inside %%TitleBar." % dot_name)


func AC26_the_window_is_a_panel_with_12px_corners_a_1px_hairline_border_and_the_window_shadow() -> void:
	var window := _window(open_sandbox())
	if window == null:
		return
	if not (window is PanelContainer or window is Panel):
		problem("%%CodeEditorWindow is a %s, not a PanelContainer or Panel." % window.get_class())
		return
	var what := "%CodeEditorWindow's frame (panel)"
	var style := flat_box(window, "panel", what)
	if style == null:
		return
	expect_corner_radius(style, WINDOW_RADIUS, what)
	expect_border(style, WINDOW_BORDER, HAIRLINE, what)
	expect_colour(style.shadow_color, WINDOW_SHADOW, "%s, shadow colour" % what, WINDOW_SHADOW_OPACITY)
	expect_eq(style.shadow_size, WINDOW_SHADOW_WIDTH, "%s, shadow size" % what)
	expect_eq(style.shadow_offset, WINDOW_SHADOW_SHIFT, "%s, shadow offset (right, down)" % what)


func AC26_the_title_bar_is_a_panel_filled_with_the_side_surface_with_rounded_top_corners_only() -> void:
	var bar := _window_part(open_sandbox(), "TitleBar")
	if bar == null:
		return
	if not (bar is PanelContainer or bar is Panel):
		problem("%%TitleBar is a %s, not a PanelContainer or Panel." % bar.get_class())
		return
	var what := "%TitleBar's fill (panel)"
	var style := flat_box(bar, "panel", what)
	if style == null:
		return
	expect_fill(style, SIDE_SURFACE, what)
	var top := [style.corner_radius_top_left, style.corner_radius_top_right]
	for radius: int in top:
		if radius != 11 and radius != 12:
			problem("%s: expected the top corners rounded with a radius of 11 or 12, got %s (top left, top right)." % [what, top])
			break
	expect_eq([style.corner_radius_bottom_left, style.corner_radius_bottom_right], [0, 0],
			"%s, bottom corner radii (bottom left, bottom right)" % what)


func AC26_title_bar_is_28px_high_as_wide_as_the_window_inside_at_its_top() -> void:
	var sandbox := open_sandbox()
	var window := _window(sandbox)
	var bar := _window_part(sandbox, "TitleBar") as Control
	if window == null or bar == null or not _laid_out_at_default_size(sandbox):
		return
	# The window's inside: within its 1 px border.
	var inside := window.get_global_rect().grow(-1.0)
	var rect := bar.get_global_rect()
	_expect_near(rect.size.y, TITLE_BAR_HEIGHT, "%TitleBar's height")
	_expect_near(rect.size.x, inside.size.x, "%TitleBar's width (the window's inside)", 2.0)
	_expect_near(rect.position.y, inside.position.y, "%TitleBar's top edge (the top of the window's inside)", 2.0)
	_expect_near(rect.position.x, inside.position.x, "%TitleBar's left edge (the left of the window's inside)", 2.0)


func AC26_dots_are_12px_filled_circles_in_the_macos_colours() -> void:
	var sandbox := open_sandbox()
	if _window(sandbox) == null or not _laid_out_at_default_size(sandbox):
		return
	for dot_name in DOTS:
		var dot := _window_part(sandbox, dot_name) as Control
		if dot == null:
			continue
		var what := "%%%s" % dot_name
		_expect_near(dot.size.x, DOT_SIZE, "%s, width" % what, 0.5)
		_expect_near(dot.size.y, DOT_SIZE, "%s, height" % what, 0.5)
		var style := flat_box(dot, "panel", "%s (panel)" % what)
		if style == null:
			continue
		expect_fill(style, DOT_COLOURS[dot_name], what)
		var radii := [style.corner_radius_top_left, style.corner_radius_top_right,
				style.corner_radius_bottom_right, style.corner_radius_bottom_left]
		for radius: int in radii:
			if radius < DOT_MIN_RADIUS:
				problem("%s: expected every corner rounded with a radius of at least %d (a circle), got %s (top left, top right, bottom right, bottom left)."
						% [what, DOT_MIN_RADIUS, radii])
				break


func AC26_dots_are_in_order_8px_apart_and_the_first_12px_from_the_left_edge() -> void:
	var sandbox := open_sandbox()
	var window := _window(sandbox)
	if window == null or not _laid_out_at_default_size(sandbox):
		return
	var dots: Array[Control] = []
	for dot_name in DOTS:
		var dot := _window_part(sandbox, dot_name) as Control
		if dot == null:
			return
		dots.append(dot)
	expect(dots[1].is_greater_than(dots[0]) and dots[2].is_greater_than(dots[1]),
			"The dots are not in the tree order CloseDot, MinimizeDot, ZoomDot.")
	var left := window.get_global_rect().position.x
	_expect_near(dots[0].get_global_rect().position.x - left, FIRST_DOT_INSET, "%CloseDot's left edge, from the window's left edge")
	_expect_near(dots[1].get_global_rect().position.x - dots[0].get_global_rect().end.x, DOT_GAP, "Gap between %CloseDot and %MinimizeDot")
	_expect_near(dots[2].get_global_rect().position.x - dots[1].get_global_rect().end.x, DOT_GAP, "Gap between %MinimizeDot and %ZoomDot")


## W5 and the look values: "the dots are centred vertically in the title bar".
func AC26_W5_dots_are_centred_vertically_in_the_title_bar() -> void:
	var sandbox := open_sandbox()
	var bar := _window_part(sandbox, "TitleBar") as Control
	if bar == null or not _laid_out_at_default_size(sandbox):
		return
	var middle := bar.get_global_rect().get_center().y
	for dot_name in DOTS:
		var dot := _window_part(sandbox, dot_name) as Control
		if dot != null:
			_expect_near(dot.get_global_rect().get_center().y, middle, "%%%s's centre, y (the middle of %%TitleBar)" % dot_name)


func AC26_dots_ignore_the_mouse() -> void:
	var sandbox := open_sandbox()
	if _window(sandbox) == null:
		return
	for dot_name in DOTS:
		var dot := _window_part(sandbox, dot_name) as Control
		if dot == null:
			continue
		expect(not dot is BaseButton, "%%%s is a button (%s)." % [dot_name, dot.get_class()])
		expect(dot.mouse_filter == Control.MOUSE_FILTER_IGNORE,
				"%%%s's mouse_filter is %d, not Ignore (%d)." % [dot_name, dot.mouse_filter, Control.MOUSE_FILTER_IGNORE])


## W5: "No title text, no icons, no other buttons."
func AC27_W5_the_title_bar_has_no_text_and_no_buttons() -> void:
	var sandbox := open_sandbox()
	var bar := _window_part(sandbox, "TitleBar")
	if bar == null:
		return
	for node in bar.find_children("*", "", true, false):
		if node is BaseButton:
			problem("%%TitleBar holds a button (%s)." % bar.get_path_to(node))
		elif node is TextureRect:
			problem("%%TitleBar holds an icon (%s)." % bar.get_path_to(node))
		elif node is CanvasItem and ("text" in node) and str(node.get("text")) != "" and (node as CanvasItem).is_visible_in_tree():
			problem("%%TitleBar shows the text \"%s\" (%s)." % [node.get("text"), bar.get_path_to(node)])


# --- The editor fills the window's body (AC-17, W1) -------------------------------------------------

func AC17_the_code_editor_fills_the_window_body_below_the_title_bar() -> void:
	var sandbox := open_sandbox()
	var window := _window(sandbox)
	var editor := _editor(sandbox) as Control
	var bar := _window_part(sandbox, "TitleBar") as Control
	if window == null or editor == null or bar == null or not _laid_out_at_default_size(sandbox):
		return
	var outer := window.get_global_rect()
	var body := editor.get_global_rect()
	# The body is below the title bar and inside the window's 1 px border: about 1630 x 888 game units (spec 029).
	_expect_near(body.position.x, outer.position.x + 1.0, "%CodeEditor's left edge (inside the window's 1 px border)")
	_expect_near(body.end.x, outer.end.x - 1.0, "%CodeEditor's right edge (inside the window's 1 px border)")
	_expect_near(body.end.y, outer.end.y - 1.0, "%CodeEditor's bottom edge (inside the window's 1 px border)")
	_expect_near(body.position.y, bar.get_global_rect().end.y, "%CodeEditor's top edge (the bottom of %TitleBar)", 2.0)


# --- Structure (AC-30) -----------------------------------------------------------------------------

func AC30_the_sandbox_holds_exactly_one_CityNode() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	var cities: Array[String] = []
	for node: Node in [sandbox] + sandbox.find_children("*", "", true, false):
		var script := node.get_script() as Script
		if script != null and script.resource_path == CITY_SCRIPT:
			cities.append(str(sandbox.get_path_to(node)))
	expect_eq(cities.size(), 1, "Number of nodes with the script CityNode.cs in the sandbox (%s)" % [cities])


func AC30_the_module_boxes_are_a_UI_component_in_a_folder_of_their_own() -> void:
	var boxes := _in_sandbox(open_sandbox(), "ModuleBoxes")
	if boxes == null:
		return
	var path := boxes.scene_file_path
	if path == "":
		var script := boxes.get_script() as Script
		path = script.resource_path if script != null else ""
	if path == "":
		problem("%ModuleBoxes is neither an instance of a scene nor has a script: it is not a UI component.")
		return
	var folder := path.get_base_dir()
	expect(folder.begins_with("res://UI/") and not folder in ["res://UI/CodeEditor", "res://UI/ModulesPanel", "res://UI/Theme"],
			"%%ModuleBoxes comes from %s: expected a folder of its own under res://UI/ (for example res://UI/ModuleBoxes/)." % path)


func AC30_the_editor_window_is_a_UI_component_in_a_folder_of_its_own() -> void:
	var sandbox := open_sandbox()
	var window := _in_sandbox(sandbox, "CodeEditorWindow")
	var boxes := _in_sandbox(sandbox, "ModuleBoxes")
	if window == null:
		return
	var path := window.scene_file_path
	if path == "":
		problem("%CodeEditorWindow is not an instance of a scene of its own (W1).")
		return
	var folder := path.get_base_dir()
	var taken: Array[String] = []
	taken.assign(OTHER_UI_FOLDERS)
	if boxes != null:
		var boxes_path := boxes.scene_file_path
		if boxes_path == "" and boxes.get_script() != null:
			boxes_path = (boxes.get_script() as Script).resource_path
		if boxes_path != "":
			taken.append(boxes_path.get_base_dir())
	expect(folder.begins_with("res://UI/") and not folder in taken,
			"%%CodeEditorWindow comes from %s: expected a folder of its own under res://UI/ (for example res://UI/EditorWindow/)." % path)


func AC30_the_sandbox_scene_holds_no_title_bar_or_dot_nodes() -> void:
	var sandbox := open_sandbox()
	if sandbox == null:
		return
	for node in sandbox.find_children("*", "", true, false):
		if node.owner == sandbox and WINDOW_PART_NAMES.has(str(node.name)):
			problem("Sandbox.tscn itself holds the node %s (%s); the title bar and the dots belong to the window's scene."
					% [node.name, sandbox.get_path_to(node)])


# --- Helpers ---------------------------------------------------------------------------------------

## The node with a scene-unique name of the sandbox. Null, with the problem reported, if it is missing.
func _in_sandbox(sandbox: Node, node_name: String) -> Node:
	if sandbox == null:
		return null
	var node := sandbox.get_node_or_null("%" + node_name)
	if node == null:
		problem("The sandbox has no node with the scene-unique name %s." % node_name)
	return node


## The node with a scene-unique name of the code editor inside the sandbox. Null, with the problem reported, if it is missing.
func _in_editor(sandbox: Node, node_name: String) -> Node:
	var editor := _editor(sandbox)
	if editor == null:
		return null
	var node := editor.get_node_or_null("%" + node_name)
	if node == null:
		problem("%%CodeEditor has no node with the scene-unique name %s." % node_name)
	return node


## %CodeEditor, reached through %CodeEditorWindow (W1).
func _editor(sandbox: Node) -> Node:
	return _window_part(sandbox, "CodeEditor")


func _city(sandbox: Node) -> Node:
	return _in_sandbox(sandbox, "City")


func _window(sandbox: Node) -> Control:
	var node := _in_sandbox(sandbox, "CodeEditorWindow")
	if node != null and not node is Control:
		problem("%%CodeEditorWindow is a %s, not a Control." % node.get_class())
		return null
	return node as Control


## A part of the window with a scene-unique name of the window's scene (TitleBar, the dots, CodeEditor), reached
## through %CodeEditorWindow (W1). Null, with the problem reported, if it is missing.
func _window_part(sandbox: Node, node_name: String) -> Node:
	var window := _in_sandbox(sandbox, "CodeEditorWindow")
	if window == null:
		return null
	var node := window.get_node_or_null("%" + node_name)
	if node == null:
		problem("%%CodeEditorWindow has no node with the scene-unique name %s." % node_name)
	return node


func _code_input(sandbox: Node) -> CodeEdit:
	var node := _in_editor(sandbox, "CodeInput")
	if node != null and not node is CodeEdit:
		problem("%CodeInput is not a CodeEdit.")
		return null
	return node as CodeEdit


## Spec 031 ("Changes to earlier specs", spec 011 AC-5, AC-10): "press Run and Advance enough for its lines". Puts
## `program` in the code area, presses Run, advances the clock until the run ends and returns what it printed (the
## console's lines after `Running main.ai once.`, without `Finished.`).
func _run(sandbox: Node, program: String) -> Array[String]:
	return run_once(_editor(sandbox), program)


## Pushes one key event into the sandbox's viewport, the way a key press arrives.
func _push_key(sandbox: Node, keycode: Key, character: String, ctrl: bool, pressed: bool, echo: bool,
		shift: bool = false, alt: bool = false, meta: bool = false) -> void:
	var event := InputEventKey.new()
	event.keycode = keycode
	event.physical_keycode = keycode
	event.unicode = character.unicode_at(0) if character != "" else 0
	event.ctrl_pressed = ctrl
	event.shift_pressed = shift
	event.alt_pressed = alt
	event.meta_pressed = meta
	event.pressed = pressed
	event.echo = echo
	sandbox.get_viewport().push_input(event)


## "Press Ctrl+Tab": Tab with Ctrl held, pressed, not an echo. `pressed` false sends the release; `echo` a repeat.
func _ctrl_tab(sandbox: Node, pressed: bool = true, echo: bool = false) -> void:
	if sandbox == null:
		return
	_push_key(sandbox, KEY_TAB, "", true, pressed, echo)


## Presses and releases a key without Ctrl. `character` is the text the key types, if any.
func _key(sandbox: Node, keycode: Key, character: String = "") -> void:
	_push_key(sandbox, keycode, character, false, true, false)
	_push_key(sandbox, keycode, character, false, false, false)


## Lays the sandbox out the way the next frame would: every container sorts its children, outermost first (twice,
## so sizes that depend on inner minimum sizes settle). True when the sandbox fills the default window: since spec 029
## ("Changes to earlier specs", spec 011) that is a screen of DESIGN_SIZE game units, 1920 x 1080, at 1152 x 648.
func _laid_out_at_default_size(sandbox: Control) -> bool:
	for _pass in 2:
		if sandbox is Container:
			sandbox.notification(Container.NOTIFICATION_SORT_CHILDREN)
		for node in sandbox.find_children("*", "Container", true, false):
			(node as Container).notification(Container.NOTIFICATION_SORT_CHILDREN)
	var wanted := Vector2(DESIGN_SIZE)
	if not sandbox.size.is_equal_approx(wanted):
		problem("Setup: the sandbox is %s, not the %s game units a 16:9 window holds (spec 029 R2); it does not fill the window." % [sandbox.size, wanted])
		return false
	return true


func _expect_near(actual: float, expected: float, what: String, tolerance: float = PX) -> void:
	if absf(actual - expected) > tolerance:
		problem("%s: expected %.1f px (within %.1f), got %.1f px." % [what, expected, tolerance, actual])


# --- Helpers: the city -----------------------------------------------------------------------------

func _all_property_names() -> Array[String]:
	var names: Array[String] = []
	for module: String in PROPERTIES:
		for name: String in PROPERTIES[module]:
			names.append(name)
	return names


func _set_on(city: Node, name: String, value: Variant) -> void:
	if city == null:
		return
	if not name in city:
		problem("%%City has no property %s." % name)
		return
	city.set(name, value)


func _values(city: Node) -> Dictionary:
	var values := {}
	for name in _all_property_names():
		values[name] = city.get(name) if name in city else null
	return values


func _expect_value(city: Node, name: String, expected: Variant) -> void:
	if city == null:
		return
	if not name in city:
		problem("%%City has no property %s." % name)
		return
	var value: Variant = city.get(name)
	expect(value == expected, "%%City.%s: expected %s, got %s." % [name, expected, value])


func _expect_unchanged(city: Node, before: Dictionary, when: String) -> void:
	var now := _values(city)
	for name: String in before:
		if typeof(now[name]) != typeof(before[name]) or now[name] != before[name]:
			problem("%s: %%City.%s changed from %s to %s." % [when, name, before[name], now[name]])


## A copy of the sandbox with every property of its %City set to 0 and the boxes refreshed (D-044). Null, with the
## problem reported, if it cannot be made.
func _sandbox_at_zero() -> Control:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null or _in_sandbox(sandbox, "ModuleBoxes") == null:
		return null
	for name in _all_property_names():
		_set_on(city, name, 0 if WHOLE.has(name) else 0.0)
	if not _refresh_boxes(sandbox):
		return null
	return sandbox


## A copy of the sandbox with the city of spec 006 AC-1 set on its %City and the boxes refreshed.
func _sandbox_with_spec006_city() -> Control:
	var sandbox := open_sandbox()
	var city := _city(sandbox)
	if city == null or _in_sandbox(sandbox, "ModuleBoxes") == null:
		return null
	for name: String in SPEC006_AC1_CITY:
		_set_on(city, name, SPEC006_AC1_CITY[name])
	if not _refresh_boxes(sandbox):
		return null
	return sandbox


# --- Helpers: the boxes ----------------------------------------------------------------------------

func _refresh_boxes(sandbox: Node) -> bool:
	var boxes := _in_sandbox(sandbox, "ModuleBoxes")
	if boxes == null:
		return false
	if not boxes.has_method("Refresh"):
		problem("%ModuleBoxes has no method Refresh().")
		return false
	boxes.call("Refresh")
	return true


## The boxes: the PanelContainers that are direct children of %ModuleBoxes (B1), in tree order.
func _boxes(sandbox: Node) -> Array[PanelContainer]:
	var found: Array[PanelContainer] = []
	var holder := sandbox.get_node_or_null("%ModuleBoxes") if sandbox != null else null
	if holder == null:
		return found
	for child in holder.get_children():
		if child is PanelContainer:
			found.append(child as PanelContainer)
	return found


## The labels a player sees in a box, in tree order: visible, with a text.
func _labels_in(box: Node) -> Array[Label]:
	var labels: Array[Label] = []
	for node in box.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree() and label.text != "":
			labels.append(label)
	return labels


func _texts_in(box: Node) -> Array[String]:
	var texts: Array[String] = []
	for label in _labels_in(box):
		texts.append(label.text)
	return texts


## The one box whose title (its first visible label) is `module`. Null, with the problem reported, if there is none or more.
func _box(sandbox: Node, module: String) -> PanelContainer:
	var found: Array[PanelContainer] = []
	for box in _boxes(sandbox):
		var labels := _labels_in(box)
		if not labels.is_empty() and labels[0].text == module:
			found.append(box)
	if found.size() != 1:
		problem("Expected exactly one box titled %s under %%ModuleBoxes, found %d." % [module, found.size()])
		return null
	return found[0]


## The label right after the label `name` in the box `module` (its title left out): the value shown next to that variable.
func _box_value_label(sandbox: Node, module: String, name: String) -> Label:
	var box := _box(sandbox, module)
	if box == null:
		return null
	var labels := _labels_in(box)
	for index in range(1, labels.size() - 1):
		if labels[index].text == name:
			return labels[index + 1]
	problem("The %s box shows no value next to %s: its texts are %s." % [module, name, _texts_in(box)])
	return null


func _box_value(sandbox: Node, module: String, name: String) -> String:
	var label := _box_value_label(sandbox, module, name)
	return label.text if label != null else "(none)"


## The labels of a box, sorted by what they show: {title, names, values}. The box must show AC-8's texts with every
## value 0 (see _sandbox_at_zero); otherwise the problem is reported and an empty dictionary returned.
func _rows(sandbox: Node, module: String) -> Dictionary:
	var box := _box(sandbox, module)
	if box == null:
		return {}
	var labels := _labels_in(box)
	var expected: Array[String] = [module]
	for variable: String in VARIABLES[module]:
		expected.append(variable)
		expected.append(_text_at_zero(module, variable))
	if _texts_in(box) != expected:
		problem("The %s box does not show AC-8's texts, so its labels cannot be told apart: %s." % [module, _texts_in(box)])
		return {}
	var rows := {"title": labels[0], "names": [], "values": []}
	for index in range(1, labels.size()):
		rows["names" if index % 2 == 1 else "values"].append(labels[index])
	return rows


## What a box shows next to `variable` when every value of %City is 0: "0", or the build cost (spec 017 B5).
## Spec 055 (A4, E3): needs are no inspector property, so they are a new city's: next_need_at 150 and every needed false.
func _text_at_zero(module: String, variable: String) -> String:
	if variable == "next_need_at":
		return "150"
	if variable == "needed":
		return "false"
	if module == "Utilities":
		return UTILITIES_NOT_ZERO_TEXTS.get(variable, "0")
	if module == "Telecom":
		return TELECOM_NOT_ZERO_TEXTS.get(variable, "0")
	if module == "Transport":
		return TRANSPORT_NOT_ZERO_TEXTS.get(variable, "0")
	if module == "Environment" and ENVIRONMENT_NOT_ZERO_TEXTS.has(variable):
		return ENVIRONMENT_NOT_ZERO_TEXTS[variable]
	if module == "Economy" and ECONOMY_NOT_ZERO_TEXTS.has(variable):
		return ECONOMY_NOT_ZERO_TEXTS[variable]
	if module == "Tourism" and TOURISM_NOT_ZERO_TEXTS.has(variable):
		return TOURISM_NOT_ZERO_TEXTS[variable]
	if module == "NaturalEvents" and NATURAL_EVENTS_NOT_ZERO_TEXTS.has(variable):
		return NATURAL_EVENTS_NOT_ZERO_TEXTS[variable]
	if module == "ForeignEvents" and FOREIGN_EVENTS_NOT_ZERO_TEXTS.has(variable):
		return FOREIGN_EVENTS_NOT_ZERO_TEXTS[variable]
	if module == "InternalEvents" and INTERNAL_EVENTS_NOT_ZERO_TEXTS.has(variable):
		return INTERNAL_EVENTS_NOT_ZERO_TEXTS[variable]
	if module == "Security" and SECURITY_NOT_ZERO_TEXTS.has(variable):
		return SECURITY_NOT_ZERO_TEXTS[variable]
	if module == "Education" and EDUCATION_NOT_ZERO_TEXTS.has(variable): # changed by spec 060 (A3)
		return EDUCATION_NOT_ZERO_TEXTS[variable]
	return BUILD_COST_TEXTS[module] if variable == "build_cost" else "0"


## The font a label draws with: its label settings' font when it has one, else the theme's.
func _font_of(label: Label) -> Font:
	if label.label_settings != null and label.label_settings.font != null:
		return label.label_settings.font
	return label.get_theme_font("font")


func _font_size_of(label: Label) -> int:
	if label.label_settings != null:
		return label.label_settings.font_size
	return label.get_theme_font_size("font_size")


## The colour a label's text is drawn in: its font colour (from its label settings when it has them), tinted by its
## own modulation.
func _text_colour(label: Label) -> Color:
	var colour := label.get_theme_color("font_color")
	if label.label_settings != null:
		colour = label.label_settings.font_color
	return colour * label.self_modulate * label.modulate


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


# --- Helpers: the editor inside the window ---------------------------------------------------------

## The one FoldableContainer titled `title` under the Modules panel. Null, with the problem reported, if there is none or more.
func _section(panel: Node, title: String) -> FoldableContainer:
	var found: Array[FoldableContainer] = []
	for node in panel.find_children("*", "FoldableContainer", true, false):
		if (node as FoldableContainer).title == title:
			found.append(node as FoldableContainer)
	if found.size() != 1:
		problem("Expected exactly one section titled %s under %%ModulesPanel, found %d." % [title, found.size()])
		return null
	return found[0]


## Unfolds a section as a click on its title would, and lays it out as the next frame would.
func _unfold(section: FoldableContainer) -> void:
	section.folded = false
	section.notification(Container.NOTIFICATION_SORT_CHILDREN)


## The text right after `name` among the visible labels of an unfolded section.
func _section_value(section: FoldableContainer, name: String) -> String:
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


## What K4 says hiding keeps, as it stands now: the open file, every file, the text, caret and selection, the
## Console and the folded sections.
func _editor_state(list: ItemList, tab: TabBar, code: CodeEdit, console: RichTextLabel, panel: Node) -> Dictionary:
	var items: Array[String] = []
	for index in list.item_count:
		items.append(list.get_item_text(index))
	var folded := {}
	for node in panel.find_children("*", "FoldableContainer", true, false):
		folded[(node as FoldableContainer).title] = (node as FoldableContainer).folded
	return {
		"the files in %FileList": items,
		"the selected row of %FileList": Array(list.get_selected_items()),
		"tab": tab.get_tab_title(0) if tab.tab_count > 0 else "(no tab)",
		"%CodeInput.text": code.text,
		"the caret (line, column)": [code.get_caret_line(), code.get_caret_column()],
		"the selection": [code.has_selection(), code.get_selected_text()],
		"the Console's text": console.get_parsed_text(),
		"the folded sections of the Modules panel": folded,
	}


## AC-23 for a menu: open it, Ctrl+Tab does nothing; close it, Ctrl+Tab hides the window.
func _expect_menu_blocks_ctrl_tab(sandbox: Node, menu: PopupMenu, what: String) -> void:
	var window := _window(sandbox)
	if window == null or menu == null:
		return
	menu.popup()
	if not menu.visible:
		problem("Setup: %s did not open (popup())." % what)
		return
	_ctrl_tab(sandbox)
	expect(window.visible, "With %s open, Ctrl+Tab hid %%CodeEditorWindow." % what)
	expect(menu.visible, "With %s open, Ctrl+Tab closed the menu." % what)
	menu.hide()
	if menu.visible:
		problem("Setup: %s did not close (hide())." % what)
		return
	_ctrl_tab(sandbox)
	expect(not window.visible, "After %s was closed, Ctrl+Tab did not hide %%CodeEditorWindow." % what)


## Chooses New File in %FilesMenu. True when %NewFileDialog is open afterwards; otherwise the problem is reported.
func _choose_new_file(sandbox: Node) -> bool:
	var menu := _in_editor(sandbox, "FilesMenu") as PopupMenu
	var dialog := _in_editor(sandbox, "NewFileDialog") as ConfirmationDialog
	if menu == null or dialog == null:
		return false
	if menu.item_count < 1:
		problem("%FilesMenu has no entry to choose.")
		return false
	menu.id_pressed.emit(menu.get_item_id(0))
	if not dialog.visible:
		problem("Setup: %NewFileDialog is not open after choosing New File (%FilesMenu's id_pressed).")
		return false
	return true


## New File, type, Create (spec 008). True when the dialog closed and the list grew by one file.
func _create(sandbox: Node, typed: String) -> bool:
	var list := _in_editor(sandbox, "FileList") as ItemList
	var dialog := _in_editor(sandbox, "NewFileDialog") as ConfirmationDialog
	var field := _in_editor(sandbox, "NewFileName") as LineEdit
	if list == null or dialog == null or field == null or not _choose_new_file(sandbox):
		return false
	var before := list.item_count
	field.text = typed
	field.text_changed.emit(typed)
	dialog.confirmed.emit()
	if dialog.visible or list.item_count != before + 1:
		problem("Setup: creating \"%s\" (New File, type, Create) did not close the dialog and add one file." % typed)
		return false
	return true


func _refresh_description(box: Control) -> void:
	if box.has_method("Refresh"):
		box.call("Refresh")
	else:
		problem("%CompletionDescription has no method Refresh().")


## The file `name` in `folder` holds exactly `expected` (as UTF-8).
func _expect_file(folder: String, name: String, expected: String, when: String) -> void:
	var path := folder.path_join(name)
	if not FileAccess.file_exists(path):
		problem("%s on disk, %s: there is no such file." % [name, when])
		return
	expect_eq(FileAccess.get_file_as_string(path), expected, "%s on disk, %s" % [name, when])
