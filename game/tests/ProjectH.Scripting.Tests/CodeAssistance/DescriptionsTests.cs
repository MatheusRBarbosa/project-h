using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 009, "Descriptions (Scripting)": AC-22 (the texts of table D, <see cref="CityModules.Describe(string)"/> and
/// <see cref="CityModules.Describe(string, string)"/>) and AC-23 (what has a description in the code, rule H,
/// <see cref="CodeAssist.Describe"/>).
/// </summary>
public class DescriptionsTests
{
    /// <summary>
    /// Table D of spec 009, approved by the user (D-042). Member "" is the module itself.
    /// Spec 016 ("Changes to earlier specs"): its table D1 adds employment_rate, stock and Industry.revenue, and its table
    /// D2 replaces the texts of income, expenses, maintenance_cost and of Commercial's and Industry's demand, capacity,
    /// revenue and production, and Health's capacity.
    /// Spec 017 ("Changes to earlier specs", tables D1 and D2): build_cost is added to Housing, Commercial, Industry and
    /// Health, and the four expand texts are replaced.
    /// Spec 018 ("Changes to earlier specs", tables D1 and D2): rooms and treatment_rate are added to Health, and the texts
    /// of Health's demand, waiting_time, unattended_patients and hire_staff and of Population.happiness are replaced.
    /// Spec 019 (tables D1 and D2): availability is added to Housing, and the texts of Population's count and growth and of
    /// Housing's demand and capacity are replaced.
    /// Spec 023 (R8): the texts of Housing's, Commercial's and Industry's demand are replaced.
    /// Spec 020 (N7 "Changed"): the texts of set_tax_rate, set_budget, the three tax rates and Health.budget are replaced
    /// by ones that show the enum form (TaxType.HOUSING, ServiceType.HEALTH).
    /// Spec 033 (table D4): Administration, district_count, create_district and set_zones are added.
    /// Spec 035 (table F5): Economy's utility_import_price and utility_export_price and the Utilities module are added, and
    /// the texts of Economy's income and expenses are replaced.
    /// Spec 037 (table E4): the Telecom module and its ten members are added.
    /// Spec 039 (table G5): Economy's office_tax_rate and the Offices module are added, and the text of Commercial is
    /// replaced.
    /// Spec 040 (table G6): the Security module and its twenty members are added, and the texts of Population.happiness,
    /// Economy.expenses and Health.capacity are replaced.
    /// Spec 041 (table G6): the Emergency module and its twenty members are added, and the texts of Population.happiness
    /// and Economy.expenses are replaced.
    /// Spec 043 (table E5): the Education module and its nineteen members are added.
    /// Spec 045 (table E4): the Transport module and its eighteen members are added.
    /// Spec 046 (table E4): the Leisure module and its eleven members are added.
    /// Spec 047 (table D4): the Environment module and its twelve members are added.
    /// Spec 048 (tables D4 and D5): the Tourism module and its twenty-one members are added, and the texts of
    /// Population.happiness, Economy.income and Economy.expenses are replaced.
    /// Spec 049 (table D4): the NaturalEvents module and its six variables are added.
    /// Spec 055 (table E4): needs and next_need_at are added to Population, needed to Health, Security, Transport, Telecom
    /// and Leisure, happiness_bonus to Health, Security and Education, and the happiness_bonus texts of Telecom, Transport
    /// and Leisure are replaced.
    /// </summary>
    public static readonly (string Module, string Member, string Text)[] TableD =
    [
        ("Population", "", "The people who live in the city: how many there are, how fast their number grows and how happy they are."),
        ("Population", "count", "How many people live in the city. It changes at the start of every month."),
        ("Population", "growth", "People expected to move in at the start of next month (below 0: to leave). Houses limit how many can come."),
        ("Population", "happiness", "How happy people are, from 0 to 100. Services raise it; hospital waits, crime, fires and too many tourists lower it."), // spec 040 G6; restated by spec 041 (G6): fires; restated by spec 048 (D5)
        ("Population", "employment_rate", "The percentage of adults working this month: those with a job, less those lying in a hospital room."), // changed by spec 059 (D2); changed by spec 061 (F2): adults
        ("Population", "needs", "How many of the city's five needs have appeared: health, security, transport, telecom, leisure, in that order."), // spec 055 (E4)
        ("Population", "next_need_at", "Population at which the next need appears. 0 when all five have."), // spec 055 (E4)
        ("Population", "off_work", "Workers lying in a hospital room this month. They keep their job but do not count as working."), // spec 059 (D2)
        ("Population", "children", "Children living in the city, a fifth of the people. They never work and only go to basic school."), // spec 061 (F2)
        ("Economy", "", "The city's money: what comes in, what goes out, and the tax rates you choose."),
        ("Economy", "budget", "The money the city has available to spend right now."),
        ("Economy", "income", "The money that came into the city last month, from taxes, utility sold and tourists."), // restated by spec 048 (D5)
        ("Economy", "expenses", "The money the city spent last month: building upkeep, services, utility bought by itself and marketing campaigns."), // spec 040 G6; restated by spec 041 (G6): fire service; restated by spec 048 (D5)
        ("Economy", "profit", "Income minus expenses. Below 0 means the city spends more than it earns."),
        ("Economy", "housing_tax_rate", "Tax on houses, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.HOUSING, rate)."),
        ("Economy", "commercial_tax_rate", "Tax on commercial buildings, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.COMMERCIAL, rate)."),
        ("Economy", "industry_tax_rate", "Tax on industry, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.INDUSTRY, rate)."),
        ("Economy", "office_tax_rate", "Tax on offices, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.OFFICE, rate)."),
        ("Economy", "tax_revenue", "The money the city collects from taxes."),
        ("Economy", "maintenance_cost", "What the city pays every month to keep its buildings standing."),
        ("Economy", "utility_import_price", "Money paid for each unit of utility bought from outside."),
        ("Economy", "utility_export_price", "Money received for each unit of utility sold."),
        // Spec 050 G4: the three export prices.
        ("Economy", "basic_export_price", "Money the city gets for each basic good sold to other cities."),
        ("Economy", "intermediate_export_price", "Money the city gets for each processed good sold to other cities."),
        ("Economy", "high_tech_export_price", "Money the city gets for each high-tech product sold to other cities."),
        // Spec 068 A5: the two deep-debt variables, last.
        ("Economy", "debt_months", "Months in a row the budget has ended below debt_limit. When it reaches 6, the city fails."),
        ("Economy", "debt_limit", "The deep-debt line. A month that ends with the budget below it adds one to debt_months."),
        ("Economy", "set_tax_rate", "Sets a tax rate, 0 to 100, for one TaxType. Example: Economy.set_tax_rate(TaxType.HOUSING, 8)"),
        ("Economy", "set_budget", "Puts extra money, 0 or more, into a service. Example: Economy.set_budget(ServiceType.HEALTH, 250)"),
        ("Housing", "", "The houses where the people of the city live."),
        ("Housing", "demand", "How much the city needs new houses, 0 to 100. High when newcomers find no home; it eases as houses are built."),
        ("Housing", "capacity", "How full the houses are, as a percentage of the people they can hold."),
        ("Housing", "building_count", "How many houses the city has."),
        ("Housing", "availability", "How many houses stand empty, with nobody living in them."),
        ("Housing", "build_cost", "What one more house costs. Housing.expand() needs at least this much in Economy.budget."),
        ("Housing", "expand", "Builds one more house for its build_cost. Gives back false when the budget is too small."),
        ("Housing", "contract", "Removes one house. Gives back false and changes nothing when there are no houses left."),
        ("Commercial", "", "Commercial buildings such as shops, where people work and the city earns money."),
        ("Commercial", "demand", "How much the city wants new shops, 0 to 100. High when shops cannot serve everyone or have no room for goods."),
        ("Commercial", "capacity", "How hard the shops work, as a percentage. It follows the utility supply and drops in an economic crisis."), // restated by spec 044 (table C); restated by spec 052 (C5)
        ("Commercial", "building_count", "How many commercial buildings the city has."),
        ("Commercial", "jobs", "How many people have a job in commercial buildings."),
        ("Commercial", "revenue", "The money the shops made last month from what they sold."),
        ("Commercial", "stock", "Goods of every kind in the shops."), // restated by spec 050 (G4)
        ("Commercial", "build_cost", "What one more commercial building costs. Commercial.expand() needs at least this much in Economy.budget."),
        ("Commercial", "expand", "Builds one more commercial building for its build_cost. Gives back false when the budget is too small."),
        ("Commercial", "contract", "Removes one commercial building. Gives back false and changes nothing when there are none left."),
        ("Commercial", "stock_of", "Goods of the given kind in the shops."), // spec 050 (G4)
        ("Commercial", "sold", "Goods of the given kind the shops sold last month."), // spec 050 (G4)
        ("Industry", "", "Industry buildings, which produce goods and give people jobs."),
        ("Industry", "demand", "Demand for basic workshops, from 0 to 100."), // restated by spec 050 (G4)
        ("Industry", "capacity", "How hard industry works, as a percentage. It follows the utility supply and drops in an economic crisis."), // restated by spec 044 (table C); restated by spec 052 (C5)
        ("Industry", "building_count", "Workshops of every kind."), // restated by spec 050 (G4)
        ("Industry", "production", "Goods of every kind made last month."), // restated by spec 050 (G4)
        ("Industry", "jobs", "How many people have a job in industry."),
        ("Industry", "revenue", "The money industry made last month: its workers' output plus the goods sold to other cities."),
        ("Industry", "build_cost", "What one more industry building costs. Industry.expand() needs at least this much in Economy.budget."),
        ("Industry", "expand", "Builds one more workshop of the given kind (basic if you give none). Returns false if the city cannot pay its cost."), // restated by spec 050 (G4)
        ("Industry", "contract", "Removes one workshop of the given kind (basic if you give none). No money back."), // restated by spec 050 (G4)
        // Spec 050 G4: the six readings.
        ("Industry", "buildings", "Workshops of the given kind."),
        ("Industry", "workers", "People working in workshops of the given kind."),
        ("Industry", "output", "Goods of the given kind made last month."),
        ("Industry", "exported", "Goods of the given kind sold to other cities last month: what the city did not use or store."),
        ("Industry", "tier_demand", "Demand for workshops of the given kind, from 0 to 100."),
        ("Industry", "cost", "What one workshop of the given kind costs to build."),
        ("Health", "", "Hospitals and the staff who take care of sick people."),
        ("Health", "demand", "The percentage of people who fell ill this month."),
        ("Health", "capacity", "How hard health care works, as a percentage. It follows the utility supply of essential buildings, served first."), // spec 040 G6
        ("Health", "building_count", "How many hospitals the city has."),
        ("Health", "staff_count", "How many people work in health care."),
        ("Health", "waiting_time", "How many months, on average, the people in the queue have been waiting."),
        ("Health", "unattended_patients", "How many sick people are waiting for a free hospital room."),
        ("Health", "budget", "Extra money put into health care. Set it with Economy.set_budget(ServiceType.HEALTH, amount)."),
        ("Health", "budget_bonus", "How much more care hospitals give thanks to the budget: 5 % per 100 a month per hospital, up to 50 %."), // spec 059 (D2)
        ("Health", "operational_cost", "What health care costs to run: a base cost, plus staff salaries, plus the health budget."),
        ("Health", "rooms", "How many hospital rooms there are. A sick person needs a free room to be treated."),
        ("Health", "treatment_rate", "How much care the health staff give each month. More staff treat people faster."),
        ("Health", "build_cost", "What one more hospital costs. Health.expand() needs at least this much in Economy.budget."),
        ("Health", "needed", "True once people can fall ill: from 150 inhabitants. Until then nobody gets sick."), // spec 055 (E4)
        ("Health", "happiness_bonus", "Happiness points health care added this month: up to 5 when nobody is waiting for care. 0 until people can fall ill."), // spec 055 (E4)
        ("Health", "expand", "Builds one hospital, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."), // restated by spec 056 (D2)
        ("Health", "contract", "Removes one hospital. Gives back false and changes nothing when there are none left."),
        ("Health", "hire_staff", "Hires one more health care worker. Gives back false when no hospital job is free or nobody is out of work."),
        ("Health", "fire_staff", "Lets one health care worker go. Gives back false and changes nothing when there is no staff left."),
        ("Administration", "", "The city's administration. For now it divides the city into districts and sets which buildings each one allows."),
        ("Administration", "district_count", "How many districts the city has."),
        ("Administration", "create_district", "Creates a district called name on cells (x1, z1) to (x2, z2) for the zones given. False if the name or area is taken."),
        ("Administration", "set_zones", "Changes the building types the district called name allows. Buildings already there stay. False if no such district."),
        ("Administration", "houses_in_range", "How many houses stand within radius cells of the grid cell (x, z), served or not."), // restated by spec 056 (D2)
        ("Utilities", "", "The city's energy and water as one resource. Buildings use it and plants make it; short of it, the city works less."),
        ("Utilities", "consumption", "Utility the city's buildings used this month, in units."),
        ("Utilities", "production", "Utility the city's plants made this month, in units."),
        ("Utilities", "imported", "Utility bought from outside and used this month, in units, including what was bought by itself before the first plant."),
        ("Utilities", "exported", "Utility sold this month, in units."),
        ("Utilities", "wasted", "Utility left over this month that was neither used, sold nor stored, in units."), // changed by spec 036 (D3)
        ("Utilities", "shortage", "Utility the city needed this month but did not have, in units. 0 when there was enough."),
        ("Utilities", "supply", "Percentage of utility need met this month for all but essential buildings, 0 to 100. Shops and industry work at it."),
        ("Utilities", "essential_supply", "Percentage of utility need met this month for hospitals, fire and police stations, 0 to 100. They are served first."),
        ("Utilities", "self_supplied", "False until the first utility plant is built. Until then, missing utility is bought by itself and paid in expenses."),
        ("Utilities", "ordered", "Utility already bought for the next month, in units."),
        ("Utilities", "plant_count", "Number of utility plants."),
        ("Utilities", "plant_cost", "What one utility plant costs to build."),
        ("Utilities", "surplus_mode", "What happens to utility left over: SurplusMode.WASTE, SurplusMode.SELL or SurplusMode.STORE."), // changed by spec 036 (D3)
        ("Utilities", "export_revenue", "Money made this month by selling utility."),
        // Spec 036 D3: the storage variables, after export_revenue.
        ("Utilities", "storage_count", "Number of utility storage buildings."),
        ("Utilities", "storage_capacity", "How many units of utility the storage buildings can hold together."),
        ("Utilities", "stored", "Units of utility held in storage now."),
        ("Utilities", "drawn", "Units of utility taken from storage this month because the city was short."),
        ("Utilities", "storage_cost", "What one storage building costs to build."),
        ("Utilities", "build_plant", "Builds a plant not next to a house, on grid cell (x, z) if given. Returns false if no cell fits or money is short."), // restated by spec 056 (D2)
        ("Utilities", "remove_plant", "Removes one utility plant. Returns false if there is none."),
        ("Utilities", "buy", "Buys utility at Economy.utility_import_price, paid now, used next month only. Returns false if the budget is too small."),
        ("Utilities", "set_surplus", "Chooses what happens to utility left over: SurplusMode.SELL sells it, STORE keeps it in storage, WASTE lets it go."), // changed by spec 036 (D3)
        // Spec 036 D3: the storage methods.
        ("Utilities", "build_storage", "Builds a utility storage building, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."),
        ("Utilities", "remove_storage", "Removes the most recent storage building. Utility that no longer fits is lost. Returns false if there is none."),
        ("Telecom", "", "The city's communications: towers bring signal, like the internet, to nearby houses, making people a little happier."),
        ("Telecom", "tower_count", "Number of telecom towers."),
        ("Telecom", "tower_cost", "What one telecom tower costs to build."),
        ("Telecom", "tower_radius", "How far a tower's signal reaches, in grid cells, in every direction."),
        ("Telecom", "covered_houses", "Houses within reach of at least one tower."),
        ("Telecom", "coverage", "Percentage of the city's houses that have signal, from 0 to 100."),
        ("Telecom", "happiness_bonus", "Happiness points signal added this month; below 0 when houses lack it. 0 until people expect signal."), // changed by spec 055 (E4)
        ("Telecom", "needed", "True once people expect signal: from 800 inhabitants. Then houses with signal raise happiness, the others lower it."), // spec 055 (E4)
        ("Telecom", "expand", "Builds a tower where it reaches the most houses without signal. Returns false if none is in reach or money is short."),
        ("Telecom", "contract", "Removes the most recently built tower. Returns false if there is none."),
        ("Telecom", "build_tower", "Builds a tower on grid cell (x, z), each from -20 to 20. Returns false if the cell is taken or money is short."),
        ("Telecom", "remove_tower", "Removes the tower on the grid cell (x, z). Returns false if there is no tower there."),
        ("Telecom", "houses_in_range", "How many houses without signal a tower on the grid cell (x, z) would reach. Builds nothing."), // restated by spec 056 (D2)
        ("Offices", "", "Office buildings: the city's top revenue per worker. Only people who finished university work there, and earn more."), // restated by spec 044 (table C)
        ("Offices", "demand", "Demand for office buildings, from 0 to 100: it grows with people who finished university and have no office job."), // restated by spec 044 (table C)
        ("Offices", "capacity", "How hard the offices work, as a percentage. It follows the utility supply and drops in an economic crisis."), // restated by spec 052 (C5): the crisis lowers it too
        ("Offices", "building_count", "Number of office buildings."),
        ("Offices", "jobs", "People who finished university working in offices."), // restated by spec 044 (table C)
        ("Offices", "revenue", "Money all office buildings made this month."),
        ("Offices", "build_cost", "What one office building costs to build."),
        ("Offices", "expand", "Builds one office building for its build cost. Returns false if the budget is too small."),
        ("Offices", "contract", "Removes one office building. Returns false if there is none."),
        ("Security", "", "The city's police: stations with patrol cars, and prisons. Patrols lower crime, and crime makes people less happy."),
        ("Security", "crime", "How much crime there is, 0 to 100. Unemployment, unhappiness and city size raise it; police and education lower it."), // restated by spec 044 (table C)
        ("Security", "capacity", "How hard the police works, as a percentage. It follows the utility supply of essential buildings, served first."),
        ("Security", "building_count", "Number of police stations."),
        ("Security", "staff_count", "Police officers employed. They crew the patrol cars."),
        ("Security", "car_count", "Patrol cars of all police stations. Each station comes with its own cars."),
        ("Security", "cars_on_duty", "Patrol cars with a full crew of officers. Every one of them patrols each month."),
        ("Security", "prison_count", "Number of prisons."),
        ("Security", "prison_places", "How many prisoners the prisons can hold."),
        ("Security", "prisoners", "People in prison. They do not work, and are released when their sentence ends."),
        ("Security", "arrests", "People the patrols arrested this month."),
        ("Security", "let_go", "People arrested this month who were let go because the prisons were full."),
        ("Security", "operational_cost", "What the police costs each month: officers' salaries plus its budget."), // changed by spec 059 (D2)
        ("Security", "build_cost", "What one police station costs to build."),
        ("Security", "prison_cost", "What one prison costs to build."),
        ("Security", "needed", "True once crime can appear: from 300 inhabitants. Until then crime stays 0."), // spec 055 (E4)
        ("Security", "happiness_bonus", "Happiness points safety added this month: up to 5 when crime is below 10. 0 until crime can appear."), // spec 055 (E4)
        ("Security", "budget", "Extra money put into the police each month. Set it with Economy.set_budget(ServiceType.SECURITY, amount)."), // spec 059 (D2)
        ("Security", "budget_bonus", "How many more arrests patrols make thanks to the budget: 5 % per 100 a month per police station, up to 50 %."), // spec 059 (D2)
        ("Security", "expand", "Builds a police station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."), // restated by spec 056 (D2)
        ("Security", "contract", "Removes one police station. Returns false if there is none."),
        ("Security", "hire_staff", "Hires one police officer, when a station has a free place and someone is unemployed. Returns false otherwise."),
        ("Security", "fire_staff", "Lets one police officer go. Returns false if there is none."),
        ("Security", "build_prison", "Builds a prison by a police station, on grid cell (x, z) if given. Returns false if no cell fits or money is short."), // restated by spec 056 (D2)
        ("Security", "remove_prison", "Removes one prison. Returns false if there is none. Prisoners who no longer fit are released."),        // Spec 041 (table G6).
        ("Emergency", "", "The city's fire service: fire stations with crewed fire trucks. A fire left to burn grows and destroys its house."), // spec 042 AC-21
        ("Emergency", "capacity", "How hard the fire service works, as a percentage. It follows the utility supply of essential buildings, served first."),
        ("Emergency", "building_count", "Number of fire stations."),
        ("Emergency", "staff_count", "Firefighters employed. They crew the fire trucks."),
        ("Emergency", "truck_count", "Fire trucks of all fire stations. Each station comes with its own trucks."),
        ("Emergency", "trucks_on_duty", "Fire trucks with a full crew, ready to go out."),
        ("Emergency", "trucks_busy", "Fire trucks on their way to an emergency or fighting it right now."),
        ("Emergency", "incidents", "Emergencies happening right now, such as fires."),
        ("Emergency", "fires", "Fires burning right now."),
        ("Emergency", "fires_put_out", "Fires put out since the month began."),
        ("Emergency", "houses_lost", "Houses burnt down since the month began."),
        ("Emergency", "operational_cost", "What the fire service costs each month: firefighters' salaries plus its budget."), // changed by spec 059 (D2)
        ("Emergency", "build_cost", "What one fire station costs to build."),
        ("Emergency", "budget", "Extra money put into the fire service each month. Set it with Economy.set_budget(ServiceType.EMERGENCY, amount)."), // spec 059 (D2)
        ("Emergency", "budget_bonus", "How much faster fire trucks reach a fire thanks to the budget: 5 % per 100 a month per fire station, up to 50 %."), // spec 059 (D2)
        ("Emergency", "expand", "Builds a fire station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."), // restated by spec 056 (D2)
        ("Emergency", "contract", "Removes one fire station. Returns false if there is none."),
        ("Emergency", "hire_staff", "Hires one firefighter, when a station has a free place and someone is unemployed. Returns false otherwise."),
        ("Emergency", "fire_staff", "Lets one firefighter go. Returns false if there is none."),
        ("Emergency", "prioritize", "Sends the next free fire truck to this emergency first. Returns false if the emergency is over."),
        ("Emergency", "incident_id", "The id of the emergency at this place in the order fire trucks are sent (0 is the first). Returns 0 if none."),
        ("Emergency", "incident_stage", "How big a fire is, from 1 to 3. Returns 0 if the emergency is over."), // spec 042 AC-21
        ("Emergency", "incident_has_truck", "Whether a fire truck is on its way to this emergency or fighting it."),        // Spec 043 (table E5).
        ("Education", "", "The city's schools: basic at schools, middle at high schools, advanced at universities. Each takes months of study."),
        ("Education", "education_level", "The city's education level, from 0 (nobody has studied) to 100 (everyone has finished university)."),
        ("Education", "uneducated", "People with no education."),
        ("Education", "basic_educated", "People whose highest finished level is basic."),
        ("Education", "middle_educated", "People whose highest finished level is middle."),
        ("Education", "advanced_educated", "People who have finished university."),
        ("Education", "capacity", "How hard the schools work, as a percentage. It follows the utility supply."),
        ("Education", "building_count", "Number of schools of all levels."),
        ("Education", "staff_count", "Teachers employed in all schools."),
        ("Education", "graduates", "People who finished a level at the start of this month."),
        ("Education", "operational_cost", "What the schools cost each month: teachers' salaries plus their budget."), // changed by spec 059 (D2)
        ("Education", "happiness_bonus", "Happiness points education added this month: a tenth of the education level, up to 10."), // spec 055 (E4)
        ("Education", "budget", "Extra money put into the schools each month. Set it with Economy.set_budget(ServiceType.EDUCATION, amount)."), // spec 059 (D2)
        ("Education", "budget_bonus", "How many more seats schools have thanks to the budget: 5 % per 100 a month per school, up to 50 %."), // spec 059 (D2)
        ("Education", "build_school", "Builds a school of the level, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."), // restated by spec 056 (D2)
        ("Education", "remove_school", "Removes one school of the given level. Returns false if there is none. Students who no longer fit lose their place."),
        ("Education", "hire_staff", "Hires a teacher for the given level when its schools have room and someone is unemployed. Returns false otherwise."),
        ("Education", "fire_staff", "Lets one teacher of the given level go. Returns false if there is none."),
        ("Education", "schools", "Number of schools of the given level."),
        ("Education", "seats", "How many students the teachers of the given level can take."),
        ("Education", "students", "People studying for the given level right now."),
        ("Education", "teachers", "Teachers of the given level."),
        ("Education", "school_cost", "What one school of the given level costs to build."),
        // Changed by spec 060 (table C3): the research centre's readings and methods.
        ("Education", "research_centres", "Research centres standing. More than one adds nothing."),
        ("Education", "research_cost", "What one research centre costs to build."),
        ("Education", "research_bonus", "Extra revenue per worker for offices and high-tech workshops, in %: 10 with a research centre and full utility."),
        ("Education", "build_research_centre", "Builds a research centre, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."),
        ("Education", "remove_research_centre", "Removes the most recently built research centre. Returns false if there is none."),
        // Spec 045 (table E4).
        ("Transport", "", "Bus and metro lines. Houses near a stop of a line with two or more stops are served, making people a little happier."),
        ("Transport", "line_count", "Number of transport lines."),
        ("Transport", "stop_count", "Number of stops of every line, bus stops and metro stations together."),
        ("Transport", "bus_stop_cost", "What one bus stop costs to build."),
        ("Transport", "metro_station_cost", "What one metro station costs to build."),
        ("Transport", "bus_stop_radius", "How far a bus stop reaches, in grid cells, in every direction."),
        ("Transport", "metro_station_radius", "How far a metro station reaches, in grid cells, in every direction."),
        ("Transport", "covered_houses", "Houses near a stop of a line with at least two stops."),
        ("Transport", "coverage", "Percentage of the city's houses served by transport, from 0 to 100."),
        ("Transport", "happiness_bonus", "Happiness points transit added this month; below 0 when houses lack it. 0 until people expect transit."), // changed by spec 055 (E4)
        ("Transport", "needed", "True once people expect transit: from 500 inhabitants. Then houses near a stop raise happiness, the others lower it."), // spec 055 (E4)
        ("Transport", "create_line", "Creates an empty line called name, for TransportMode.BUS or TransportMode.METRO. Returns false if the name is taken."),
        ("Transport", "remove_line", "Removes the line called name and all its stops. Returns false if there is no such line."),
        ("Transport", "add_stop", "Adds a stop on grid corner (x, z), from -20 to 21, at the line's end. Returns false if already there or money is short."),
        ("Transport", "remove_stop", "Removes the line's stop on the grid corner (x, z). Returns false if there is none."),
        ("Transport", "line_name", "The name of a line, by its place in creation order, starting at 0. Null if there is none."),
        ("Transport", "line_mode", "Whether the line is a bus or a metro line. Null if there is no such line."),
        ("Transport", "line_stop_count", "How many stops the line has."),
        ("Transport", "stop_x", "The x of a line's stop, by its place in the route, starting at 0. Null if there is none."),
        ("Transport", "stop_z", "The z of a line's stop, by its place in the route, starting at 0. Null if there is none."),
        ("Transport", "houses_in_range", "How many houses without transit a stop of the given mode on the grid corner (x, z) would reach. Builds nothing."), // restated by spec 056 (D2)
        // Spec 046 (table E4).
        ("Leisure", "", "The city's leisure: parks, sports courts and plazas. People in houses near one are happier."),
        ("Leisure", "building_count", "Number of parks, sports courts and plazas together."),
        ("Leisure", "covered_houses", "Houses within reach of at least one park, sports court or plaza."),
        ("Leisure", "coverage", "Percentage of the city's houses near a leisure place, from 0 to 100."),
        ("Leisure", "happiness_bonus", "Happiness points leisure added this month; below 0 when houses lack it. 0 until people expect leisure."), // changed by spec 055 (E4)
        ("Leisure", "needed", "True once people expect leisure: from 1200 inhabitants. Then houses near a park, sports court or plaza raise happiness."), // spec 055 (E4)
        ("Leisure", "build", "Builds a place of the type on grid cell (x, z), from -20 to 20. Returns false if the cell is taken or money is short."),
        ("Leisure", "remove", "Removes the park, sports court or plaza on the grid cell (x, z). Returns false if there is none there."),
        ("Leisure", "expand", "Builds a place of the type where it reaches the most houses with no leisure. Returns false if none or money is short."),
        ("Leisure", "contract", "Removes the most recently built place of the given type. Returns false if there is none."),
        ("Leisure", "count", "How many places of the given type the city has."),
        ("Leisure", "cost", "What one place of the given type costs to build."),
        ("Leisure", "radius", "How far a place of the given type reaches, in grid cells, in every direction."),
        ("Leisure", "houses_in_range", "How many houses without leisure a place of the given type on the grid cell (x, z) would reach. Builds nothing."), // restated by spec 056 (D2)
        // Spec 047 (table D4).
        ("Environment", "", "The quality of the city's air and ground water. Pollution makes more people ill; cleaning stations clean it."),
        ("Environment", "air_quality", "How clean the air is, from 0 (very polluted) to 100 (clean)."),
        ("Environment", "water_quality", "How clean the ground water is, from 0 (very polluted) to 100 (clean)."),
        ("Environment", "air_emissions", "Air pollution made this month by workshops. It falls when they work less."),
        ("Environment", "water_emissions", "Water pollution made this month by workshops and the people's sewage."),
        ("Environment", "cleaning", "Pollution points the cleaning stations removed this month, from the air and from the water."),
        ("Environment", "leisure_cleaning", "Pollution points parks, sports courts and plazas removed from the air this month."),
        ("Environment", "capacity", "How hard the cleaning stations work, in percent. It drops when the city is short of utility."),
        ("Environment", "sickness_bonus", "Extra percentage of people falling ill this month because of polluted air and water."),
        ("Environment", "building_count", "Number of cleaning stations."),
        ("Environment", "build_cost", "What one cleaning station costs to build."),
        ("Environment", "expand", "Builds a cleaning station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."), // restated by spec 056 (D2)
        ("Environment", "contract", "Removes one cleaning station. Returns false if there is none."),
        ("Tourism", "", "The visitors the city receives. Tourists spend money in the city, but too many of them make people less happy."),
        ("Tourism", "tourists", "Tourists who came this month: day visitors drawn by the city, plus overnight tourists as far as the hotel beds allow."),
        ("Tourism", "potential_tourists", "Tourists who wanted to come this month, before counting the hotel beds."),
        ("Tourism", "organic_tourists", "Tourists drawn by the city itself this month. A bigger city draws more. They come for the day and need no hotel bed."),
        ("Tourism", "paid_tourists", "Tourists brought this month by the marketing campaigns."),
        ("Tourism", "attraction_tourists", "Tourists drawn by the attractions this month."),
        ("Tourism", "beds", "Hotel beds this month. Tourists from campaigns and attractions need one and do not come without it."),
        ("Tourism", "revenue", "Money the tourists spent in the city this month. It goes into the city's income."),
        ("Tourism", "crowding", "Tourists as a percentage of the population."),
        ("Tourism", "happiness_penalty", "Happiness points lost this month because there are too many tourists for the population."),
        ("Tourism", "campaign_count", "Marketing campaigns still running."),
        ("Tourism", "campaign_spending", "Money spent this month on marketing campaigns started last month. It is part of the city's expenses."),
        ("Tourism", "capacity", "How hard attractions and hotels work, in percent. It drops when the city is short of utility."),
        ("Tourism", "building_count", "Number of attractions."),
        ("Tourism", "hotel_count", "Number of hotels."),
        ("Tourism", "build_cost", "What one attraction costs to build."),
        ("Tourism", "hotel_cost", "What one hotel costs to build."),
        ("Tourism", "expand", "Builds an attraction, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."), // restated by spec 056 (D2)
        ("Tourism", "contract", "Removes one attraction. Returns false if there is none."),
        ("Tourism", "build_hotel", "Builds a hotel for tourists, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."), // restated by spec 056 (D2)
        ("Tourism", "remove_hotel", "Removes one hotel. Returns false if there is none."),
        ("Tourism", "start_campaign", "Starts a campaign paid next month: tourists for 6 months, fewer each month. Returns false if the budget is too small."),
        ("NaturalEvents", "", "Natural events that strike the city. For now only earthquakes: rare, announced a month ahead, and destructive."),
        ("NaturalEvents", "earthquake", "True if an earthquake struck the city at the start of this month."),
        ("NaturalEvents", "earthquake_strength", "Strength of this month's earthquake, from 1 to 3. 0 if there was none."),
        ("NaturalEvents", "earthquake_count", "Earthquakes the city has had since the game started."),
        ("NaturalEvents", "buildings_lost", "Buildings that collapsed in the last earthquake."),
        ("NaturalEvents", "earthquake_forecast", "True if an earthquake will strike at the start of next month. The forecast is never wrong."),
        ("NaturalEvents", "forecast_strength", "Strength of the earthquake coming next month, from 1 to 3. 0 if none is coming."),
        // Spec 051 C5: ForeignEvents nineteenth (the WorldEconomy rows are in BuiltinEnumsListTests and ForeignEventsModuleTests).
        ("ForeignEvents", "", "The economy of the countries around the city. Once a year it may change, moving trade prices, newcomers and tourists."),
        ("ForeignEvents", "world_economy", "The world economy this month: WorldEconomy.BOOM, NORMAL or RECESSION."),
        ("ForeignEvents", "forecast", "The world economy next month. It differs from world_economy only in the month before a change, and it is never wrong."),
        ("ForeignEvents", "price_factor", "Percentage applied this month to every price of trade abroad: 130 in a boom, 100 when normal, 70 in a recession."),
        ("ForeignEvents", "immigrants", "Newcomers from abroad each month: 4 in a boom, 5 when normal, 7 in a recession. They still need free houses."),
        ("ForeignEvents", "tourism_factor", "Percentage of the tourists who want to come this month: 130 in a boom, 100 when normal, 70 in a recession."),
        // Changed by spec 058 (A5): the two energy crisis values after tourism_factor.
        ("ForeignEvents", "energy_crisis", "True while an energy crisis abroad doubles the price of buying utility from outside."),
        ("ForeignEvents", "energy_crisis_forecast", "True when an energy crisis abroad starts next month. It lasts 6 months and doubles the price of buying utility."),
        // Spec 052 C5 (and the D-123 amendment's festival rows): InternalEvents twentieth. Its capacity rows of Commercial,
        // Industry and Offices are restated above.
        ("InternalEvents", "", "Rare events inside the city: an economic crisis, a disease outbreak or a festival, each announced one month ahead."),
        ("InternalEvents", "economic_crisis", "True while the city is going through an economic crisis."),
        ("InternalEvents", "crisis_forecast", "True if an economic crisis will start at the start of next month. The forecast is never wrong."),
        ("InternalEvents", "production_cut", "Percent less work for shops, workshops and offices this month: 30 in a crisis's first month, 5 less each month after."),
        ("InternalEvents", "outbreak", "True while a disease outbreak is going on."),
        ("InternalEvents", "outbreak_forecast", "True if a disease outbreak will start at the start of next month. The forecast is never wrong."),
        ("InternalEvents", "extra_sickness", "Extra percent of people falling ill this month due to an outbreak: 5 in its first month, then less. 0 without one."),
        ("InternalEvents", "festival", "True while a festival in the city draws more tourists this month."),
        ("InternalEvents", "festival_forecast", "True if a festival takes place next month, bringing 50 % more tourists for that month. The forecast is never wrong."),
    ];

    public static TheoryData<string, string, string> TableDRows()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var (module, member, text) in TableD)
        {
            data.Add(module, member, text);
        }

        return data;
    }

    // ---- AC-22 ----

    [Theory]
    [MemberData(nameof(TableDRows))]
    public void AC22_Describe_returns_exactly_the_text_of_table_D(string module, string member, string text)
    {
        var actual = member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member);

        Assert.Equal(text, actual);
    }

    [Fact]
    public void AC22_table_D_names_exactly_the_modules_and_script_visible_members_of_CityModules_All()
    {
        var all = CityModules.All
            .SelectMany(module => new[] { (module.Name, "") }
                .Concat(module.Variables.Select(variable => (module.Name, variable)))
                .Concat(module.Methods.Select(method => (module.Name, method.Name))))
            .Select(pair => $"{pair.Item1}.{pair.Item2}")
            .Order(StringComparer.Ordinal);
        var table = TableD.Select(row => $"{row.Module}.{row.Member}").Order(StringComparer.Ordinal);

        Assert.Equal(all, table);
    }

    [Fact]
    public void AC22_every_module_variable_and_method_of_CityModules_All_has_a_short_one_line_description()
    {
        var problems = new List<string>();
        foreach (var module in CityModules.All)
        {
            Check(module.Name, CityModules.Describe(module.Name));
            foreach (var variable in module.Variables)
            {
                Check($"{module.Name}.{variable}", CityModules.Describe(module.Name, variable));
            }

            foreach (var method in module.Methods)
            {
                Check($"{module.Name}.{method.Name}", CityModules.Describe(module.Name, method.Name));
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));

        void Check(string what, string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                problems.Add($"{what}: the description is empty.");
            }
            else if (text.Length > 120)
            {
                problems.Add($"{what}: the description has {text.Length} characters; at most 120.");
            }
            else if (text.Contains('\n') || text.Contains('\r'))
            {
                problems.Add($"{what}: the description holds a line break.");
            }
        }
    }

    [Theory]
    [InlineData("housing")]
    [InlineData("Nope")]
    [InlineData("")]
    public void AC22_an_unknown_module_throws_ArgumentException(string module)
        => Assert.Throws<ArgumentException>(() => CityModules.Describe(module));

    [Theory]
    [InlineData("Housing", "size")]
    [InlineData("Health", "base_cost")]
    [InlineData("Health", "base_salary")]
    [InlineData("Housing", "Expand")]
    [InlineData("housing", "demand")]
    [InlineData("Housing", "")]
    public void AC22_an_unknown_module_or_member_throws_ArgumentException(string module, string member)
        => Assert.Throws<ArgumentException>(() => CityModules.Describe(module, member));

    [Fact]
    public void AC22_a_null_argument_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CityModules.Describe(null!));
        Assert.Throws<ArgumentNullException>(() => CityModules.Describe(null!, "demand"));
        Assert.Throws<ArgumentNullException>(() => CityModules.Describe("Housing", null!));
    }

    // ---- AC-23 ----

    private const string Ac23 = "import Housing\nprint(Housing.demand, Housing.size)\nprint(\"Housing.demand\") # Housing.demand";

    //                    1234567890123456789012345678901234567
    // line 1:           "import Housing"
    // line 2:           "print(Housing.demand, Housing.size)"
    private static string? DescribeAc23(int line, int column) => CodeAssist.Describe(Files((Main, Ac23)), Main, line, column);

    [Theory]
    [InlineData(15)]
    [InlineData(17)]
    [InlineData(20)]
    public void AC23_a_character_of_demand_after_Housing_dot_gives_its_description(int column)
        => Assert.Equal(CityModules.Describe("Housing", "demand"), DescribeAc23(2, column));

    [Fact]
    public void AC23_every_character_of_either_Housing_on_line_2_gives_the_module_description()
    {
        foreach (var column in Enumerable.Range(7, 7).Concat(Enumerable.Range(23, 7)))
        {
            Assert.True(
                DescribeAc23(2, column) == CityModules.Describe("Housing"),
                $"Line 2, column {column}: expected the Housing module's description, got {Quoted(DescribeAc23(2, column))}.");
        }
    }

    [Fact]
    public void AC23_every_character_of_Housing_on_the_import_line_gives_the_module_description()
    {
        foreach (var column in Enumerable.Range(8, 7))
        {
            Assert.True(
                DescribeAc23(1, column) == CityModules.Describe("Housing"),
                $"Line 1, column {column}: expected the Housing module's description, got {Quoted(DescribeAc23(1, column))}.");
        }
    }

    /// <summary>
    /// print (1-5), ( (6), . (14), , (21), the space (22), . (30), size (31-34), ) (35), and on line 1 the keyword import
    /// (1-6) and the space (7). Column 36 of line 2 and 15 of line 1 are the ends of the lines, where there is no
    /// character, so no word (H: "the word containing the character at the given position").
    /// </summary>
    [Theory]
    [InlineData(2, 1)]
    [InlineData(2, 3)]
    [InlineData(2, 5)]
    [InlineData(2, 6)]
    [InlineData(2, 14)]
    [InlineData(2, 21)]
    [InlineData(2, 22)]
    [InlineData(2, 30)]
    [InlineData(2, 31)]
    [InlineData(2, 34)]
    [InlineData(2, 35)]
    [InlineData(2, 36)]
    [InlineData(1, 1)]
    [InlineData(1, 6)]
    [InlineData(1, 7)]
    [InlineData(1, 15)]
    public void AC23_print_symbols_spaces_and_an_unknown_member_give_null(int line, int column)
        => Assert.Null(DescribeAc23(line, column));

    [Fact]
    public void AC23_every_character_of_line_3_in_a_string_or_a_comment_gives_null()
    {
        var line3 = Ac23.Split('\n')[2];
        for (var column = 1; column <= line3.Length + 1; column++)
        {
            Assert.True(DescribeAc23(3, column) is null, $"Line 3, column {column} ('{(column <= line3.Length ? line3[column - 1] : ' ')}'): expected null, got {Quoted(DescribeAc23(3, column))}.");
        }
    }

    [Fact]
    public void AC23_without_import_Housing_line_2_gives_null_everywhere()
        => NullEverywhere(Files((Main, "print(1)\nprint(Housing.demand, Housing.size)")), Main, "main.ai without import Housing");

    [Fact]
    public void AC23_a_players_class_and_its_members_give_null()
        => NullEverywhere(Files((Main, "import Bank\nprint(Bank.name)"), ("Bank.ai", Assist.Bank)), Main, "main.ai = import Bank / print(Bank.name)");

    /// <summary>H: a module name has a description on an import line or "used before a ."; on its own it is like any name.</summary>
    [Fact]
    public void AC23_H_an_imported_module_name_not_followed_by_a_dot_gives_null()
        => Assert.Null(CodeAssist.Describe(Files((Main, "import Housing\nprint(Housing)")), Main, 2, 8));

    /// <summary>H: names are case-sensitive; a member in another case is an unknown member, and housing. is not the module.</summary>
    [Theory]
    [InlineData(2, 16)]
    [InlineData(3, 8)]
    [InlineData(3, 16)]
    public void AC23_H_names_in_another_case_give_null(int line, int column)
        => Assert.Null(CodeAssist.Describe(Files((Main, "import Housing\nprint(Housing.Demand)\nprint(housing.demand)")), Main, line, column));

    /// <summary>H applies in every file: a class file that imports a module.</summary>
    [Fact]
    public void AC23_H_in_a_class_file_module_members_have_their_description()
    {
        var files = Files((Main, ""), ("Traffic.ai", "import Housing\nclass Traffic:\n    function go():\n        return Housing.expand()"));

        Assert.Equal(CityModules.Describe("Housing", "expand"), CodeAssist.Describe(files, "Traffic.ai", 4, 25));
        Assert.Equal(CityModules.Describe("Housing"), CodeAssist.Describe(files, "Traffic.ai", 4, 17));
    }

    /// <summary>H: modules the file does not import have no description, also when another file imports them.</summary>
    [Fact]
    public void AC23_H_a_module_imported_only_by_another_file_gives_null()
    {
        var files = Files((Main, "import Housing"), ("Traffic.ai", "class Traffic:\n    function go():\n        return Housing.demand"));

        Assert.Null(CodeAssist.Describe(files, "Traffic.ai", 3, 17));
        Assert.Null(CodeAssist.Describe(files, "Traffic.ai", 3, 25));
    }

    private static void NullEverywhere(Dictionary<string, string> files, string fileName, string what)
    {
        var lines = files[fileName].Split('\n');
        for (var line = 1; line <= lines.Length; line++)
        {
            for (var column = 1; column <= lines[line - 1].Length + 1; column++)
            {
                var described = CodeAssist.Describe(files, fileName, line, column);
                Assert.True(described is null, $"{what}: line {line}, column {column}: expected null, got {Quoted(described)}.");
            }
        }
    }

    private static string Quoted(string? text) => text is null ? "null" : $"\"{text}\"";
}
