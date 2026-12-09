using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.NaturalEvents;

// Spec 049 - Natural events. The month step: the chance and the forecast (Q3, AC-3 to AC-5), the strike (Q1: collapses
// AC-7 to AC-10, AC-A1, AC-A2; fires AC-11 to AC-13; injured AC-14, AC-14b), the demand spike (Q2, AC-15 to AC-17), the
// tourism cut (V, AC-18, AC-19, AC-19b), the chance events switch (B8, AC-27), and the edges of sections B2 to B5 the spec
// states. The module, ScheduleEarthquake's argument checks and the constants are in NaturalEventsModuleTests.cs.
//
// As the spec says: "Step is one CitySimulation.Step with a scripted random source. Unless said otherwise the source
// answers every draw with its upper limit: no fire spreads, the health demand is 5 %, every care need is 4, and Q3
// schedules no earthquake." Draws (below) is that source: it answers the draws a test names, by their limits and in the
// order they are asked, and every other draw with its upper limit; it lists every draw asked. The limits of the draws
// (B7): a collapse draws from 1 to the standing buildings left, a fire from 1 to the houses standing and not on fire, an
// injured person's care from CareNeededMin to CareNeededMax (1 to 4), the health demand from 1 to 5, Q3's chance from 1 to
// 100 and the strength from 1 to 3.
//
// City Q: 100 people, 20 houses placed on the grid by the host (CityGrid.Sync), nothing else, Population.Growth 0,
// Economy.Budget 10000. "Strike S" is CitySimulation.ScheduleEarthquake(city, S) before the Step. "On the grid" is the
// host's CityGrid.Sync before the Step (B2: the Step reads the grid as last synced and does not sync it before Q1).

/// <summary>
/// A scripted random source: the answers a test names, per (min, max), taken in order; every other draw gets its upper
/// limit. <see cref="Asked"/> lists every draw, in order, except the chance fire draws.
/// Changed by spec 057 (its note for the qa-agent, as the context-agent answered at RED): every emergency tick of a Step in
/// a city with houses on its grid and chance events on asks one draw from 1 to FireDrawMax (1,000,000) for a chance fire.
/// These tests are about the earthquake, health, Q3 and I2 draws, so the chance fire draws are recorded apart, in
/// <see cref="ChanceFireDraws"/>, and left out of <see cref="Asked"/>. Answered with their upper limit, no fire starts and
/// no pick draw is asked, so every expected value of this spec holds.
/// </summary>
public sealed class Draws : IRandomSource
{
    /// <summary>Spec 057 table C: FireDrawMax, the upper limit of the chance fire draw.</summary>
    public const int FireDrawMax = 1_000_000;

    private readonly Dictionary<(int Min, int Max), Queue<int>> _answers = new();

    public List<(int Min, int Max)> Asked { get; } = [];

    /// <summary>Spec 057: the chance fire draws (from 1 to FireDrawMax) asked, counted apart from <see cref="Asked"/>.</summary>
    public int ChanceFireDraws { get; private set; }

    /// <summary>The next draws from <paramref name="min"/> to <paramref name="max"/> are answered with <paramref name="values"/>, in order.</summary>
    public Draws Answer(int min, int max, params int[] values)
    {
        if (!_answers.TryGetValue((min, max), out var queue))
        {
            _answers[(min, max)] = queue = new Queue<int>();
        }

        foreach (var value in values)
        {
            queue.Enqueue(value);
        }

        return this;
    }

    public int Next(int minInclusive, int maxInclusive)
    {
        if ((minInclusive, maxInclusive) == (1, FireDrawMax))
        {
            ChanceFireDraws++;
            return maxInclusive;
        }

        Asked.Add((minInclusive, maxInclusive));
        return _answers.TryGetValue((minInclusive, maxInclusive), out var queue) && queue.Count > 0 ? queue.Dequeue() : maxInclusive;
    }

    public string Shown => string.Join(" ", Asked.Select(draw => $"({draw.Min}, {draw.Max})"));

    /// <summary>How many draws from <paramref name="min"/> to <paramref name="max"/> were asked.</summary>
    public int Count(int min, int max) => Asked.Count(draw => draw == (min, max));
}

/// <summary>Spec 049 AC-3 to AC-19b, AC-A1, AC-A2, AC-27 and the edges of section B.</summary>
public class NaturalEventsMonthStepTests
{
    private static readonly (int, int) Chance = (1, 100);
    private static readonly (int, int) Strength = (1, 3);
    private static readonly (int, int) Care = (1, 4);
    private static readonly (int, int) HealthDemand = (1, 5);

    /// <summary>
    /// Restated by spec 052 (B4, B6, its note for the qa-agent): after Q3 (and W2 at Steps 11, 23, ...), I2 draws three times
    /// from 1 to 100 at the end of every Step with chance events on, the crisis, outbreak and festival draws; answered with
    /// the upper limit (100) they start nothing, so every expected value of this spec holds.
    /// </summary>
    private static readonly (int, int)[] I2 = [(1, 100), (1, 100), (1, 100)];

    /// <summary>
    /// Changed by spec 058 (A2, its note for the qa-agent): after I2, W3 draws once from 1 to 100, the energy crisis draw, as
    /// the last draw of every Step with chance events on and no energy crisis running or announced; answered with the upper
    /// limit (100) it starts nothing, so every expected value of this spec holds. With chance events off it draws nothing.
    /// </summary>
    private static readonly (int, int)[] W3 = [(1, 100)];

    // ---- Cities ----

    /// <summary>A city with the given buildings set by the host and placed on the grid (CityGrid.Sync), <paramref name="more"/> applied before the sync.</summary>
    private static CityState OnTheGrid(int people = 0, int houses = 0, Action<CityState>? more = null)
    {
        var city = City.Make(c =>
        {
            c.Population.Count = people;
            c.Population.Growth = 0;
            c.Housing.BuildingCount = houses;
            c.Economy.Budget = 10000;
            more?.Invoke(c);
        });
        city.Grid.Sync(city);
        return city;
    }

    /// <summary>City Q: 100 people, 20 houses on the grid, nothing else, Growth 0, Budget 10000.</summary>
    private static CityState CityQ(Action<CityState>? more = null) => OnTheGrid(100, 20, more);

    /// <summary>
    /// Spec 055 (C2, C3, its note for the qa-agent): below 150 people an earthquake injures nobody until the health need has
    /// appeared (spec 055 AC-14), so the tests of the injured set the health need (month count 6) on City Q.
    /// </summary>
    private static CityState NeedHealth(CityState city)
    {
        city.Needs.Health = true;
        city.Needs.HealthMonths = 6;
        return city;
    }

    /// <summary>"Strike S": ScheduleEarthquake(city, S) before the Step.</summary>
    private static CityState Strike(CityState city, int strength)
    {
        CitySimulation.ScheduleEarthquake(city, strength);
        return city;
    }

    private static CityState Step(CityState city, Draws? draws = null)
    {
        new CitySimulation(draws ?? new Draws()).Step(city);
        return city;
    }

    private static int Placed(CityState city, BuildingType type) => city.Grid.Buildings.Count(building => building.Type == type);

    private static bool Holds(CityState city, GridCell cell) => city.Grid.Buildings.Any(building => building.Cell == cell);

    private static string Kinds(CityState city) => string.Join(" ", city.Grid.Buildings.Select(building => building.Type));

    /// <summary>The houses, shops, workshops, offices and utility plants on the grid (B2's "standing buildings").</summary>
    private static int Standing(CityState city)
        => city.Grid.Buildings.Count(building => building.Type is BuildingType.Housing or BuildingType.Commercial
            or BuildingType.Industry or BuildingType.Office or BuildingType.UtilityPlant);

    private static string Fires(CityState city)
        => string.Join(" ", city.Emergency.ActiveIncidents.Select(incident => $"({incident.X}, {incident.Z}) stage {incident.Stage}"));

    // ---- AC-3 to AC-5: the chance and the forecast (Q3) ----

    [Fact]
    public void AC3_a_new_city_forecast_at_step_1_strikes_at_step_2_and_is_over_at_step_3()
    {
        var city = new CityState();

        Step(city, new Draws().Answer(1, 100, 1).Answer(1, 3, 3));
        Quake.Run(city, "AC-3 after Step 1", Quake.PrintAll).ShouldSucceedPrinting("false 0 0 0 true 3");

        Step(city);
        Quake.Run(city, "AC-3 after Step 2", Quake.PrintAll).ShouldSucceedPrinting("true 3 1 0 false 0");

        Step(city);
        Quake.Run(city, "AC-3 after Step 3", Quake.PrintAll).ShouldSucceedPrinting("false 0 1 0 false 0");
    }

    /// <summary>B1: the chance draw (1 to 100), then, at 1, the strength draw (1 to 3), are the last draws of the Step.</summary>
    [Fact]
    public void AC3_B1_the_chance_and_the_strength_are_the_last_two_draws_of_the_Step()
    {
        var draws = new Draws().Answer(1, 100, 1).Answer(1, 3, 3);

        Step(CityQ(), draws);

        // Restated by spec 052 (B6): I2's three draws follow them as the Step's last. Changed by spec 058 (A2): then W3's one.
        Assert.True(draws.Asked.Count >= 7 && draws.Asked[^6] == Chance && draws.Asked[^5] == Strength && draws.Asked.TakeLast(4).SequenceEqual([.. I2, .. W3]),
            $"The draws of the Step were {draws.Shown}; B7: the chance (1, 100) and the strength (1, 3) come last but for I2's three draws (spec 052) and W3's one (spec 058).");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(50)]
    [InlineData(100)]
    public void AC4_Q3_answered_above_1_asks_no_strength_draw_and_makes_no_forecast(int answer)
    {
        var city = new CityState();
        var draws = new Draws().Answer(1, 100, answer);

        Step(city, draws);

        Assert.Equal(0, draws.Count(1, 3));
        Assert.Equal("false 0 0 0 false 0", Quake.Printed(city));
        Assert.Equal(1 + I2.Length + W3.Length, draws.Count(1, 100)); // restated by spec 052 (B6): Q3's draw, then I2's three; changed by spec 058 (A2): then W3's one
    }

    /// <summary>
    /// AC-4: "In a Step without a scheduled earthquake the source is asked exactly once more than before this spec, for 1 to
    /// 100, after the health draws." Before this spec City Q's Step asked only the health draws: the demand (1 to 5), then
    /// one care draw (1 to 4) per new patient.
    /// </summary>
    [Fact]
    public void AC4_a_Step_without_an_earthquake_asks_the_health_draws_then_one_draw_from_1_to_100()
    {
        var draws = new Draws();

        Step(CityQ(), draws);

        // Restated by spec 052 (B6): Q3's draw is followed by I2's three draws (1 to 100). Changed by spec 058 (A2): then
        // W3's one, the Step's last.
        Assert.True(draws.Asked.Count >= 6 && draws.Asked.TakeLast(5).All(draw => draw == Chance),
            $"The draws of City Q's Step were {draws.Shown}; the last five must be (1, 100): Q3's, then I2's three, then W3's.");
        var before = draws.Asked.Take(draws.Asked.Count - 5).ToArray();
        Assert.True(before.Length >= 1 && before[0] == HealthDemand && before.Skip(1).All(draw => draw == Care),
            $"The draws of City Q's Step were {draws.Shown}; before the (1, 100) draws only the health draws are asked.");
        Assert.Equal(1 + I2.Length + W3.Length, draws.Count(1, 100));
        // Changed by spec 057 (A1, B2): the Step's 20 remaining ticks each asked one chance fire draw, counted apart.
        Assert.Equal(20, draws.ChanceFireDraws);
    }

    /// <summary>EarthquakeChance (1): "At EarthquakeChance (1) or less", so 1 forecasts and 2 does not (AC-4).</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AC4_B1_Q3_answered_1_forecasts_the_drawn_strength(int strength)
    {
        var city = CityQ();

        Step(city, new Draws().Answer(1, 100, 1).Answer(1, 3, strength));

        Assert.Equal($"false 0 0 0 true {strength}", Quake.State(city));
    }

    [Fact]
    public void AC5_a_forecast_made_in_the_month_an_earthquake_strikes_strikes_at_the_next_Step()
    {
        var city = Strike(new CityState(), 1);

        Step(city, new Draws().Answer(1, 100, 1).Answer(1, 3, 2));

        Assert.Equal("true 1 1 0 true 2", Quake.State(city));

        Step(city);

        Assert.Equal("true 2 2 0 false 0", Quake.State(city));
    }

    /// <summary>B1: Q3 "sets earthquake_forecast false and forecast_strength 0" before it draws: a forecast is used once.</summary>
    [Fact]
    public void AC5_B1_a_scheduled_earthquake_strikes_once_and_the_forecast_is_cleared()
    {
        var city = Strike(CityQ(), 2);

        Step(city);

        Assert.Equal("true 2 1 1 false 0", Quake.State(city));
    }

    // ---- AC-7 to AC-10, AC-A1, AC-A2: collapses ----

    /// <summary>AC-7: 20 houses, 5 shops and 5 workshops (30 standing buildings) plus 1 hospital and 1 fire station, 0 people.</summary>
    private static CityState Ac7City() => OnTheGrid(0, 20, c =>
    {
        c.Commercial.BuildingCount = 5;
        c.Industry.BuildingCount = 5;
        c.Health.BuildingCount = 1;
        c.Emergency.BuildingCount = 1;
    });

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    public void AC7_thirty_standing_buildings_lose_1_2_or_3_by_strength_and_services_are_never_hit(int strength, int lost)
    {
        var city = Ac7City();
        Assert.Equal(30, Standing(city));

        Step(Strike(city, strength));

        Assert.Equal(lost, city.NaturalEvents.BuildingsLost);
        Assert.Equal(1, Placed(city, BuildingType.Health));
        Assert.Equal(1, Placed(city, BuildingType.FireStation));
        Assert.Equal(1, city.Health.BuildingCount);
        Assert.Equal(1, city.Emergency.BuildingCount);
        Assert.Equal(30 - lost, city.Housing.BuildingCount + city.Commercial.BuildingCount + city.Industry.BuildingCount);
        Assert.Equal(30 - lost, Standing(city));
    }

    /// <summary>B2: the collapse draws, one per collapse, each from 1 to the standing buildings left.</summary>
    [Fact]
    public void AC7_B2_each_collapse_draws_from_1_to_the_standing_buildings_left()
    {
        var draws = new Draws();

        Step(Strike(Ac7City(), 3), draws);

        Assert.True(draws.Asked.Count >= 3 && draws.Asked[0] == (1, 30) && draws.Asked[1] == (1, 29) && draws.Asked[2] == (1, 28),
            $"The draws were {draws.Shown}; a strength-3 earthquake on 30 standing buildings draws (1, 30), (1, 29), (1, 28) first.");
    }

    [Fact]
    public void AC8_ten_houses_lose_1_building_at_strength_1_the_minimum()
    {
        var city = OnTheGrid(0, 10);

        Step(Strike(city, 1));

        Assert.Equal(1, city.NaturalEvents.BuildingsLost);
        Assert.Equal(9, city.Housing.BuildingCount);
        Assert.Equal(9, Placed(city, BuildingType.Housing));
    }

    [Fact]
    public void AC8_a_city_with_only_a_hospital_loses_nothing_at_strength_3_and_no_collapse_or_fire_draw_is_asked()
    {
        var city = OnTheGrid(0, 0, c => c.Health.BuildingCount = 1);
        var draws = new Draws();

        Step(Strike(city, 3), draws);

        Assert.Equal(0, city.NaturalEvents.BuildingsLost);
        Assert.True(city.NaturalEvents.Earthquake, "earthquake is false after the Step; a scheduled earthquake strikes even when nothing can collapse.");
        Assert.Equal(1, Placed(city, BuildingType.Health));
        Assert.Equal(1, city.Health.BuildingCount);
        Assert.Equal([HealthDemand, Chance, .. I2, .. W3], draws.Asked.ToArray()); // restated by spec 052 (B6): then I2's three draws; changed by spec 058 (A2): then W3's
    }

    /// <summary>B2 step 1: "buildings counted but not placed are not standing"; the Step does not sync the grid before Q1.</summary>
    [Fact]
    public void AC8_B2_buildings_counted_but_not_placed_on_the_grid_are_not_standing()
    {
        var city = City.Make(c =>
        {
            c.Housing.BuildingCount = 20;
            c.Economy.Budget = 10000;
        });
        var draws = new Draws();

        Step(Strike(city, 3), draws);

        Assert.Equal(0, city.NaturalEvents.BuildingsLost);
        Assert.True(city.NaturalEvents.Earthquake, "earthquake is false after the Step.");
        Assert.Equal(20, city.Housing.BuildingCount);
        Assert.Equal(0, city.Emergency.Incidents);
        Assert.Equal([HealthDemand, Chance, .. I2, .. W3], draws.Asked.ToArray()); // restated by spec 052 (B6): then I2's three draws; changed by spec 058 (A2): then W3's
    }

    [Fact]
    public void AC9_the_collapse_draw_21_of_1_to_22_takes_the_first_workshop()
    {
        var city = OnTheGrid(0, 20, c => c.Industry.BuildingCount = 2);
        Assert.Equal(BuildingType.Industry, city.Grid.Buildings[20].Type);
        var firstWorkshop = city.Grid.Buildings[20].Cell;
        var draws = new Draws().Answer(1, 22, 21);

        Step(Strike(city, 1), draws);

        Assert.True(draws.Asked.Count > 0 && draws.Asked[0] == (1, 22), $"The draws were {draws.Shown}; the first is the collapse draw (1, 22).");
        Assert.Equal(1, city.Industry.BuildingCount);
        Assert.Equal(20, city.Housing.BuildingCount);
        Assert.False(Holds(city, firstWorkshop), $"The cell of the first workshop {firstWorkshop} still holds a building: {Kinds(city)}.");
        Assert.Equal(1, Placed(city, BuildingType.Industry));
    }

    [Fact]
    public void AC10_City_Q_the_collapse_draw_1_takes_the_first_house_and_its_people_leave()
    {
        var city = CityQ();
        var firstHouse = city.Grid.Buildings[0].Cell;

        Step(Strike(city, 1), new Draws().Answer(1, 20, 1));

        Assert.Equal(19, city.Housing.BuildingCount);
        Assert.Equal(19, Placed(city, BuildingType.Housing));
        Assert.Equal(19, city.Grid.Buildings.Count);
        Assert.False(Holds(city, firstHouse), $"The first house's cell {firstHouse} still holds a building.");
        Assert.Equal(95, city.Population.Count);
        Assert.Equal(1, city.NaturalEvents.BuildingsLost);
    }

    /// <summary>B2 step 1: no money back for a collapsed building.</summary>
    [Fact]
    public void AC10_B2_a_collapse_gives_no_money_back()
    {
        var quake = CityQ();
        var calm = CityQ(c => c.Housing.BuildingCount = 19);

        Step(Strike(quake, 1), new Draws().Answer(1, 20, 20));
        Step(calm);

        // The same 19 houses' upkeep and no refund: the budgets differ only by what the fire and the injured change, which is no money.
        Assert.Equal(calm.Economy.MaintenanceCost, quake.Economy.MaintenanceCost);
        Assert.True(quake.Economy.Budget <= calm.Economy.Budget,
            $"After a collapse the budget is {quake.Economy.Budget}, above {calm.Economy.Budget} of the same city without the house: money came back.");
    }

    /// <summary>
    /// AC-A1: 97 houses and 3 utility plants on the grid, 0 people, Strike 1 (3 collapses), the collapse draws picking the
    /// three plants (their places in CityGrid.Buildings, read before each pick).
    /// </summary>
    [Fact]
    public void ACA1_three_utility_plants_collapse_when_the_draws_pick_them()
    {
        var city = OnTheGrid(0, 97, c => c.Utilities.PlantCount = 3);
        var plants = city.Grid.Buildings.Where(building => building.Type == BuildingType.UtilityPlant).Select(building => building.Cell).ToArray();
        Assert.Equal(3, plants.Length);
        Assert.Equal(100, Standing(city));
        // Each pick removes the plant it names, so the next plant moves one place up: the k of each pick is the first plant's place.
        var first = city.Grid.Buildings.ToList().FindIndex(building => building.Type == BuildingType.UtilityPlant) + 1;
        Assert.True(city.Grid.Buildings.Skip(first - 1).Take(3).All(building => building.Type == BuildingType.UtilityPlant),
            $"Setup: the three plants are not next to each other in CityGrid.Buildings: {Kinds(city)}.");
        var draws = new Draws().Answer(1, 100, first).Answer(1, 99, first).Answer(1, 98, first);

        Step(Strike(city, 1), draws);

        Assert.Equal(3, city.NaturalEvents.BuildingsLost);
        Assert.Equal(0, city.Utilities.PlantCount);
        Assert.Equal(97, city.Housing.BuildingCount);
        Assert.Equal(97, Placed(city, BuildingType.Housing));
        foreach (var cell in plants)
        {
            Assert.False(Holds(city, cell), $"The plant's cell {cell} still holds a building after the earthquake.");
        }
    }

    [Fact]
    public void ACA1_a_strength_3_earthquake_on_10_houses_and_1_plant_collapses_1_building()
    {
        var city = OnTheGrid(0, 10, c => c.Utilities.PlantCount = 1);
        var draws = new Draws();

        Step(Strike(city, 3), draws);

        Assert.Equal(1, city.NaturalEvents.BuildingsLost);
        Assert.True(draws.Asked.Count > 0 && draws.Asked[0] == (1, 11), $"The draws were {draws.Shown}; the first is the collapse draw (1, 11).");
        Assert.Equal(10, city.Housing.BuildingCount + city.Utilities.PlantCount);
    }

    /// <summary>
    /// AC-A2: 20 houses placed by the host, then 2 utility plants built by the code on chosen cells, A then B, 0 people, the
    /// grid synced, Strike 1, the collapse draw answered 21 (the plant on A).
    /// </summary>
    [Fact]
    public void ACA2_the_collapsed_plants_Placements_entry_on_a_chosen_cell_goes_with_it()
    {
        var a = new GridCell(10, 10);
        var b = new GridCell(-10, -10);
        var city = OnTheGrid(0, 20);
        Script.Run(
                Script.Listing("import Utilities", $"print(Utilities.build_plant({a.X}, {a.Z}), Utilities.build_plant({b.X}, {b.Z}))"),
                City.Options(city),
                "049 AC-A2 plants on A and B")
            .ShouldSucceedPrinting("true true");
        city.Grid.Sync(city);
        Assert.Equal(new PlacedBuilding(BuildingType.UtilityPlant, a), city.Grid.Buildings[20]);
        Assert.Equal(new PlacedBuilding(BuildingType.UtilityPlant, b), city.Grid.Buildings[21]);

        Step(Strike(city, 1), new Draws().Answer(1, 22, 21));

        Assert.Equal(1, city.NaturalEvents.BuildingsLost);
        Assert.Equal(1, city.Utilities.PlantCount);
        Assert.Equal([new ServicePlacement(BuildingType.UtilityPlant, b)], city.Placements.Where(entry => entry.Type == BuildingType.UtilityPlant).ToArray());

        city.Grid.Sync(city);

        Assert.True(city.Grid.Buildings.Contains(new PlacedBuilding(BuildingType.UtilityPlant, b)), $"After CityGrid.Sync no plant stands on B {b}: {Kinds(city)}.");
        Assert.False(Holds(city, a), $"After CityGrid.Sync cell A {a} holds a building again.");
        Assert.Equal(1, Placed(city, BuildingType.UtilityPlant));
    }

    /// <summary>AC-A2, second part: the plant on A built without a cell (by the fill order), the plant on B on its chosen cell.</summary>
    [Fact]
    public void ACA2_a_collapsed_plant_placed_by_the_fill_order_takes_an_entry_with_no_cell_and_B_keeps_its_own()
    {
        var b = new GridCell(-10, -10);
        var city = OnTheGrid(0, 20);
        Script.Run(
                Script.Listing("import Utilities", $"print(Utilities.build_plant(), Utilities.build_plant({b.X}, {b.Z}))"),
                City.Options(city),
                "049 AC-A2 plant by the fill order, then on B")
            .ShouldSucceedPrinting("true true");
        city.Grid.Sync(city);
        var buildings = city.Grid.Buildings.ToList();
        var onA = buildings.FindIndex(building => building.Type == BuildingType.UtilityPlant && building.Cell != b);
        Assert.True(onA >= 0, $"Setup: no plant other than B's stands on the grid: {Kinds(city)}.");
        var a = buildings[onA].Cell;
        Assert.Equal(2, Placed(city, BuildingType.UtilityPlant));

        Step(Strike(city, 1), new Draws().Answer(1, 22, onA + 1));

        Assert.Equal(1, city.Utilities.PlantCount);
        Assert.Equal([new ServicePlacement(BuildingType.UtilityPlant, b)], city.Placements.Where(entry => entry.Type == BuildingType.UtilityPlant).ToArray());

        city.Grid.Sync(city);

        Assert.True(city.Grid.Buildings.Contains(new PlacedBuilding(BuildingType.UtilityPlant, b)), $"After CityGrid.Sync no plant stands on B {b}: {Kinds(city)}.");
        Assert.Equal(1, Placed(city, BuildingType.UtilityPlant));
        Assert.False(Holds(city, a), $"After CityGrid.Sync the collapsed plant's cell {a} holds a building again.");
    }

    // ---- AC-11 to AC-13: fires ----

    [Fact]
    public void AC11_City_Q_strength_2_draws_one_collapse_and_two_fires_on_the_second_and_third_houses()
    {
        var city = CityQ();
        var second = city.Grid.Buildings[1].Cell;
        var third = city.Grid.Buildings[2].Cell;
        var draws = new Draws().Answer(1, 20, 1).Answer(1, 19, 1).Answer(1, 18, 1).Answer(1, 4, 1, 1);

        Step(Strike(city, 2), draws);

        Assert.True(draws.Asked.Count >= 3 && draws.Asked[0] == (1, 20) && draws.Asked[1] == (1, 19) && draws.Asked[2] == (1, 18),
            $"The draws were {draws.Shown}; the first three are (1, 20) for the collapse, then (1, 19) and (1, 18) for the fires.");
        Assert.Equal(2, city.Emergency.Incidents);
        Assert.Equal($"({second.X}, {second.Z}) stage 1 ({third.X}, {third.Z}) stage 1", Fires(city));
        Assert.Equal(19, city.Housing.BuildingCount);
        Assert.Equal(0, city.Emergency.HousesLost);

        new CitySimulation(new Draws()).Advance(city, 4.0);

        Assert.Equal($"({second.X}, {second.Z}) stage 2 ({third.X}, {third.Z}) stage 2", Fires(city));
    }

    /// <summary>B2 step 2: the fires start "with the next incident id", one after the other.</summary>
    [Fact]
    public void AC11_B2_the_fires_take_the_next_incident_ids()
    {
        var city = CityQ();
        var first = CitySimulation.StartFire(city, city.Grid.Buildings[19].Cell.X, city.Grid.Buildings[19].Cell.Z);
        Assert.Equal(1, first);

        Step(Strike(city, 2), new Draws().Answer(1, 20, 1).Answer(1, 18, 1).Answer(1, 17, 1));

        Assert.Equal([1, 2, 3], city.Emergency.ActiveIncidents.Select(incident => incident.Id).OrderBy(id => id).ToArray());
    }

    /// <summary>B2 step 2: fires start only on houses "not already on fire"; with none left, the fires left draw nothing.</summary>
    [Fact]
    public void AC11_B2_houses_already_on_fire_are_not_picked_and_draw_nothing()
    {
        var city = OnTheGrid(0, 2);
        var first = city.Grid.Buildings[0].Cell;
        Assert.Equal(1, CitySimulation.StartFire(city, first.X, first.Z));
        var draws = new Draws().Answer(1, 2, 2);

        Step(Strike(city, 2), draws);

        Assert.Equal(1, city.NaturalEvents.BuildingsLost);
        Assert.Equal(1, city.Housing.BuildingCount);
        Assert.Equal(1, city.Emergency.Incidents);
        Assert.Equal([(first.X, first.Z)], city.Emergency.ActiveIncidents.Select(incident => (incident.X, incident.Z)).ToArray());
        // The month's ticks before Q1 may draw (1, 100) for the fire's neighbours (spec 042 C1); no fire draw follows the collapse.
        Assert.Equal([(1, 2), HealthDemand], draws.Asked.Where(draw => draw != Chance).ToArray());
    }

    [Fact]
    public void AC12_too_few_houses_one_fire_starts_and_the_others_draw_nothing()
    {
        var city = OnTheGrid(0, 1, c => c.Industry.BuildingCount = 3);
        var draws = new Draws().Answer(1, 4, 2);

        Step(Strike(city, 3), draws);

        Assert.Equal(1, city.NaturalEvents.BuildingsLost);
        Assert.Equal(2, city.Industry.BuildingCount);
        Assert.Equal(1, city.Housing.BuildingCount);
        Assert.Equal(1, draws.Count(1, 1));
        Assert.Equal([(1, 4), (1, 1), HealthDemand, Chance, .. I2, .. W3], draws.Asked.ToArray()); // restated by spec 052 (B6): then I2's three draws; changed by spec 058 (A2): then W3's
        Assert.Equal(1, city.Emergency.Incidents);
    }

    [Fact]
    public void AC13_a_crewed_fire_station_sends_a_truck_by_itself()
    {
        var city = CityQ(c =>
        {
            c.Emergency.BuildingCount = 1;
            c.Emergency.StaffCount = 6;
        });
        Assert.True(city.Grid.Buildings.Contains(new PlacedBuilding(BuildingType.FireStation, new GridCell(1, 2))),
            $"Setup: the fire station is not on (1, 2): {Kinds(city)}.");
        Utility.OrderConsumption(city);

        Step(Strike(city, 1), new Draws().Answer(1, 20, 1).Answer(1, 19, 1).Answer(1, 4, 1));

        Assert.Equal(100, city.Emergency.Capacity);
        Assert.Equal(1, city.Emergency.Incidents);
        Assert.Equal(1, city.Emergency.TrucksBusy);
        Assert.Equal("1", Quake.Safe(() => CityModules.ReadText(city, "Emergency", "trucks_busy")));
    }

    /// <summary>B2 step 2: the fires "count as burning in this step's fire penalty (M3)": happiness is lower than without them.</summary>
    [Fact]
    public void AC13_B2_the_earthquakes_fires_count_in_this_steps_fire_penalty()
    {
        var quake = CityQ();
        var calm = CityQ(c => c.Housing.BuildingCount = 19);

        Step(Strike(quake, 2), new Draws().Answer(1, 20, 20));
        Step(calm);

        Assert.Equal(2, quake.Emergency.Incidents);
        Assert.True(quake.Population.Happiness < calm.Population.Happiness,
            $"With two fires burning, happiness is {quake.Population.Happiness}; the same city without them has {calm.Population.Happiness}.");
    }

    /// <summary>B3: "A building on fire that collapses: its incident ends at the next emergency tick ... and does not count in Emergency.houses_lost."</summary>
    [Fact]
    public void AC13_B3_a_burning_house_that_collapses_loses_its_fire_and_is_not_a_lost_house()
    {
        var city = CityQ();
        var first = city.Grid.Buildings[0].Cell;
        Assert.Equal(1, CitySimulation.StartFire(city, first.X, first.Z));
        var simulation = new CitySimulation(new Draws().Answer(1, 20, 1));

        simulation.Step(Strike(city, 1));
        simulation.Advance(city, 0.5);

        Assert.DoesNotContain(city.Emergency.ActiveIncidents, incident => incident.X == first.X && incident.Z == first.Z);
        Assert.Equal(1, city.Emergency.Incidents);
        Assert.Equal(0, city.Emergency.HousesLost);
        Assert.Equal(19, city.Housing.BuildingCount);
    }

    // ---- AC-14, AC-14b: injured ----

    [Fact]
    public void AC14_City_Q_strength_1_one_injured_draws_care_before_the_health_demand_draw()
    {
        var city = NeedHealth(CityQ()); // changed by spec 055: the health need
        var draws = new Draws().Answer(1, 20, 1).Answer(1, 19, 1).Answer(1, 4, 1).Answer(1, 5, 1);

        Step(Strike(city, 1), draws);

        Assert.Equal([(1, 20), (1, 19), Care, HealthDemand, Care, Chance, .. I2, .. W3], draws.Asked.ToArray()); // restated by spec 052 (B6): then I2's three draws; changed by spec 058 (A2): then W3's
        Assert.Equal(95, city.Population.Count);
        Assert.Equal(2, city.Health.UnattendedPatients);
    }

    [Fact]
    public void AC14_with_0_people_no_care_draw_at_Q1_and_no_patient()
    {
        var city = OnTheGrid(0, 20);
        var draws = new Draws().Answer(1, 20, 1).Answer(1, 19, 1).Answer(1, 5, 1);

        Step(Strike(city, 1), draws);

        Assert.Equal([(1, 20), (1, 19), HealthDemand, Chance, .. I2, .. W3], draws.Asked.ToArray()); // restated by spec 052 (B6): then I2's three draws; changed by spec 058 (A2): then W3's
        Assert.Equal(0, city.Health.UnattendedPatients);
    }

    [Fact]
    public void AC14b_City_Q_strength_3_three_injured_draw_their_care_at_Q1()
    {
        var city = NeedHealth(CityQ()); // changed by spec 055: the health need
        var draws = new Draws().Answer(1, 20, 1).Answer(1, 19, 1).Answer(1, 18, 1).Answer(1, 17, 1).Answer(1, 16, 1).Answer(1, 4, 1, 1, 1).Answer(1, 5, 1);

        Step(Strike(city, 3), draws);

        Assert.Equal([(1, 20), (1, 19), (1, 18), (1, 17), (1, 16), Care, Care, Care, HealthDemand, Care, Chance, .. I2, .. W3], draws.Asked.ToArray()); // restated by spec 052 (B6): then I2's three draws; changed by spec 058 (A2): then W3's
        Assert.Equal(90, city.Population.Count);
        Assert.Equal(4, city.Health.UnattendedPatients);
    }

    /// <summary>B2 step 3: the injured join "the back of the health queue", each with the care drawn and 0 months waited (then M2 adds a month).</summary>
    [Fact]
    public void AC14_B2_the_injured_join_the_back_of_the_queue_with_the_care_drawn()
    {
        var city = NeedHealth(CityQ()); // changed by spec 055: the health need
        city.Health.Queue.Add(new Patient(4, 2));

        Step(Strike(city, 2), new Draws().Answer(1, 20, 1).Answer(1, 4, 3, 2).Answer(1, 5, 1));

        // Waiting: the patient there before, then the two injured (care 3 and 2), then M2's new patient; each waited one month more at M2.
        Assert.Equal(
            "4/3 3/1 2/1 4/1",
            string.Join(" ", city.Health.Queue.Select(patient => $"{patient.CareNeeded}/{patient.MonthsWaited}")));
    }

    /// <summary>B2 step 3: the injured are "never more than count minus the patients already there".</summary>
    [Fact]
    public void AC14_B2_no_more_injured_than_the_people_who_are_not_patients_yet()
    {
        var city = NeedHealth(CityQ()); // changed by spec 055: the health need
        for (var i = 0; i < 99; i++)
        {
            city.Health.Queue.Add(new Patient(4, 0));
        }

        var draws = new Draws().Answer(1, 20, 1);

        Step(Strike(city, 3), draws);

        var health = draws.Asked.IndexOf(HealthDemand);
        Assert.True(health > 0, $"No health demand draw was asked: {draws.Shown}.");
        Assert.Equal(1, draws.Asked.Take(health).Count(draw => draw == Care));
    }

    // ---- AC-15 to AC-17, B5: the demand spike (Q2) ----

    [Fact]
    public void AC15_Housing_demand_10_eases_to_5_then_the_spike_makes_15_and_the_next_Step_7()
    {
        var city = CityQ(c => c.Housing.Demand = 10);

        Step(Strike(city, 1), new Draws().Answer(1, 20, 1));

        Assert.Equal(15, city.Housing.Demand);

        // City Q's standing condition, Population.Growth 0, before the next Step too (M10 set a forecast of newcomers, who would
        // find no house and raise the target; spec 023's easing "15 then 7" is toward a target of 0).
        city.Population.Growth = 0;
        Step(city);

        Assert.Equal(7, city.Housing.Demand);
    }

    [Fact]
    public void AC16_two_workshops_lost_raise_Industry_demand_by_exactly_20_and_nothing_else()
    {
        var quake = CityQ(c => c.Industry.BuildingCount = 3);
        var calm = CityQ(c => c.Industry.BuildingCount = 1);
        Assert.Equal(BuildingType.Industry, quake.Grid.Buildings[20].Type);
        var draws = new Draws().Answer(1, 23, 21).Answer(1, 22, 21);

        Step(Strike(quake, 3), draws);
        Step(calm);

        Assert.Equal(2, quake.NaturalEvents.BuildingsLost);
        Assert.Equal(1, quake.Industry.BuildingCount);
        Assert.Equal(calm.Industry.Demand + 20, quake.Industry.Demand);
        Assert.Equal(calm.Housing.Demand, quake.Housing.Demand);
        Assert.Equal(calm.Commercial.Demand, quake.Commercial.Demand);
    }

    [Fact]
    public void AC17_the_spike_is_clamped_to_100()
    {
        var city = CityQ(c =>
        {
            c.Housing.Demand = 100;
            c.Population.Growth = 100;
        });

        Step(Strike(city, 3), new Draws().Answer(1, 20, 1).Answer(1, 19, 1));

        Assert.Equal(2, city.NaturalEvents.BuildingsLost);
        Assert.Equal(100, city.Housing.Demand);
    }

    /// <summary>
    /// B5: for each of Housing, Commercial, Industry and Offices the demand rises by 10 per building of that type lost; the
    /// other demands are as in the same city without that building and with no earthquake. 20 houses plus 2 buildings of
    /// the type (1 when it is Housing: 21 houses), 0 people; the collapse draw takes the first building of the type after the houses.
    /// </summary>
    [Theory]
    [InlineData("Housing")]
    [InlineData("Commercial")]
    [InlineData("Industry")]
    [InlineData("Offices")]
    public void AC16_B5_one_building_of_a_type_lost_raises_that_demand_by_10(string module)
    {
        static Action<CityState> With(string module, int count) => c =>
        {
            switch (module)
            {
                case "Housing": c.Housing.BuildingCount = 20 + count - 1; break;
                case "Commercial": c.Commercial.BuildingCount = count; break;
                case "Industry": c.Industry.BuildingCount = count; break;
                case "Offices": c.Offices.BuildingCount = count; break;
            }
        };
        var quake = OnTheGrid(0, 20, With(module, 2));
        var calm = OnTheGrid(0, 20, With(module, 1));
        var pick = module == "Housing" ? 1 : 21;

        Step(Strike(quake, 1), new Draws().Answer(1, 22, pick).Answer(1, 21, pick));
        Step(calm);

        Assert.Equal(1, quake.NaturalEvents.BuildingsLost);
        string Demands(CityState c) => $"Housing {c.Housing.Demand} Commercial {c.Commercial.Demand} Industry {c.Industry.Demand} Offices {c.Offices.Demand}";
        var expected = Demands(calm).Replace($"{module} {Demand(calm, module)}", $"{module} {Demand(calm, module) + 10}", StringComparison.Ordinal);
        Assert.Equal(expected, Demands(quake));
    }

    private static double Demand(CityState city, string module) => module switch
    {
        "Housing" => city.Housing.Demand,
        "Commercial" => city.Commercial.Demand,
        "Industry" => city.Industry.Demand,
        _ => city.Offices.Demand,
    };

    /// <summary>B5: "A collapsed utility plant raises no demand"; Health demand is not changed (it is drawn at M2).</summary>
    [Fact]
    public void AC16_B5_a_collapsed_plant_raises_no_demand()
    {
        var quake = OnTheGrid(0, 20, c => c.Utilities.PlantCount = 1);
        var calm = OnTheGrid(0, 20);
        Assert.Equal(BuildingType.UtilityPlant, quake.Grid.Buildings[20].Type);

        Step(Strike(quake, 1), new Draws().Answer(1, 21, 21));
        Step(calm);

        Assert.Equal(0, quake.Utilities.PlantCount);
        Assert.Equal(
            $"{calm.Housing.Demand} {calm.Commercial.Demand} {calm.Industry.Demand} {calm.Offices.Demand} {calm.Health.Demand}",
            $"{quake.Housing.Demand} {quake.Commercial.Demand} {quake.Industry.Demand} {quake.Offices.Demand} {quake.Health.Demand}");
    }

    /// <summary>B5: the spike fades by itself, "5, 2, 1, 0 above" a steady target of 0.</summary>
    [Fact]
    public void AC15_B5_a_spike_of_10_above_a_steady_target_reads_5_2_1_0_after_it()
    {
        var city = OnTheGrid(0, 21);

        Step(Strike(city, 1), new Draws().Answer(1, 21, 1));
        var read = new List<double> { city.Housing.Demand };
        for (var i = 0; i < 4; i++)
        {
            Step(city);
            read.Add(city.Housing.Demand);
        }

        Assert.Equal([10, 5, 2, 1, 0], read.ToArray());
    }

    // ---- AC-18, AC-19, AC-19b, B4: tourists ----

    /// <summary>AC-18's city: 0 people, 0 houses, 2 attractions and 2 hotels on the grid.</summary>
    private static CityState Ac18City(int hotels = 2) => OnTheGrid(0, 0, c =>
    {
        c.Tourism.BuildingCount = 2;
        c.Tourism.HotelCount = hotels;
    });

    /// <summary>Steps the city <paramref name="steps"/> times with Utilities.Ordered 14 before each, striking with <paramref name="strikes"/> (step number, strength) before those Steps; reads after each.</summary>
    private static int[] Potential(CityState city, int steps, Func<CityState, int> read, params (int Step, int Strength)[] strikes)
    {
        var values = new int[steps];
        for (var step = 1; step <= steps; step++)
        {
            foreach (var strike in strikes.Where(s => s.Step == step))
            {
                Strike(city, strike.Strength);
            }

            city.Utilities.Ordered = 14;
            Step(city);
            values[step - 1] = read(city);
        }

        return values;
    }

    [Fact]
    public void AC18_strength_2_halves_the_tourists_and_they_come_back_in_equal_steps_over_6_months()
    {
        var city = Ac18City();
        var attraction = new List<int>();
        var tourists = new List<int>();

        var potential = Potential(city, 7, c =>
        {
            attraction.Add(c.Tourism.AttractionTourists);
            tourists.Add(c.Tourism.Tourists);
            return c.Tourism.PotentialTourists;
        }, (1, 2));

        Assert.Equal([15, 17, 20, 22, 25, 27, 30], potential);
        Assert.Equal([30, 30, 30, 30, 30, 30, 30], attraction.ToArray());
        Assert.Equal(potential, tourists.ToArray());
    }

    [Fact]
    public void AC18_on_the_strike_no_building_is_lost_and_no_fire_starts()
    {
        var city = Ac18City();

        Potential(city, 1, c => c.Tourism.PotentialTourists, (1, 2));

        Assert.Equal(0, city.NaturalEvents.BuildingsLost);
        Assert.Equal(0, city.Emergency.Incidents);
        Assert.True(city.NaturalEvents.Earthquake, "earthquake is false after the Step.");
        Assert.Equal(2, city.Tourism.BuildingCount);
        Assert.Equal(2, city.Tourism.HotelCount);
    }

    [Fact]
    public void AC18_strength_1_keeps_75_percent_the_first_month()
        => Assert.Equal([22, 23, 25, 26, 27, 28, 30], Potential(Ac18City(), 7, c => c.Tourism.PotentialTourists, (1, 1)));

    [Fact]
    public void AC18_strength_3_keeps_25_percent_the_first_month()
        => Assert.Equal([7, 11, 15, 18, 22, 26, 30], Potential(Ac18City(), 7, c => c.Tourism.PotentialTourists, (1, 3)));

    /// <summary>B4: with r = 0 the rule is today's (30 every month); the months left count down to 0 and stay there.</summary>
    [Fact]
    public void AC18_B4_the_months_left_count_down_from_6_to_0_and_the_cut_is_set_by_strength()
    {
        var city = Ac18City();
        var months = new List<int>();

        Potential(city, 8, c =>
        {
            months.Add(c.NaturalEvents.TourismMonthsLeft);
            return 0;
        }, (1, 2));

        Assert.Equal([5, 4, 3, 2, 1, 0, 0, 0], months.ToArray());
        Assert.Equal(50, city.NaturalEvents.TourismCut);
    }

    [Fact]
    public void AC19_a_second_earthquake_restarts_the_cut_without_stacking()
        => Assert.Equal([15, 17, 15, 17], Potential(Ac18City(), 4, c => c.Tourism.PotentialTourists, (1, 2), (3, 2)));

    [Fact]
    public void AC19b_a_weaker_earthquake_restarts_the_cut_with_its_own_strength()
        => Assert.Equal([7, 11, 22, 23], Potential(Ac18City(), 4, c => c.Tourism.PotentialTourists, (1, 3), (3, 1)));

    /// <summary>
    /// B4 (D-109): the cut is applied to the day visitors and to the overnight tourists separately, each floored. 30 houses
    /// and 150 people, 2 attractions and 2 hotels, Strike 3 (3 houses collapse, 135 people): 6 day visitors and 30 overnight
    /// tourists keep floor(6 / 4) + floor(30 / 4) = 1 + 7 = 8, where one sum would keep floor(36 / 4) = 9.
    /// </summary>
    [Fact]
    public void AC18_B4_day_visitors_and_overnight_tourists_are_cut_separately()
    {
        var city = OnTheGrid(150, 30, c =>
        {
            c.Tourism.BuildingCount = 2;
            c.Tourism.HotelCount = 2;
        });
        Utility.OrderConsumption(city);

        Step(Strike(city, 3));

        Assert.Equal(135, city.Population.Count);
        Assert.Equal("organic 6 attraction 30 potential 8 tourists 8",
            $"organic {city.Tourism.OrganicTourists} attraction {city.Tourism.AttractionTourists} potential {city.Tourism.PotentialTourists} tourists {city.Tourism.Tourists}");
    }

    /// <summary>B4: "The bed cap applies after the cut": 2 attractions and 1 hotel (20 beds), Strike 1: 22 want to come, 20 come.</summary>
    [Fact]
    public void AC18_B4_the_bed_cap_applies_after_the_cut()
    {
        var city = Ac18City(hotels: 1);

        Strike(city, 1);
        city.Utilities.Ordered = 11;
        Step(city);

        Assert.Equal("potential 22 tourists 20", $"potential {city.Tourism.PotentialTourists} tourists {city.Tourism.Tourists}");
    }

    // ---- AC-27, B8: the chance events switch ----

    [Fact]
    public void AC27_with_ChanceEventsOn_false_three_Steps_ask_only_the_draws_of_before_and_make_no_forecast()
    {
        var city = CityQ(c => c.ChanceEventsOn = false);

        for (var step = 1; step <= 3; step++)
        {
            var draws = new Draws().Answer(1, 100, 1).Answer(1, 3, 1);
            Step(city, draws);

            Assert.True(draws.Asked.Count >= 1 && draws.Asked[0] == HealthDemand && draws.Asked.Skip(1).All(draw => draw == Care),
                $"Step {step} with ChanceEventsOn false asked {draws.Shown}; only the health draws were expected.");
            Assert.False(city.NaturalEvents.EarthquakeForecast, $"earthquake_forecast is true after Step {step} with ChanceEventsOn false.");
            Assert.Equal(0, city.NaturalEvents.ForecastStrength);
        }

        Assert.Equal(0, city.NaturalEvents.EarthquakeCount);
    }

    [Fact]
    public void AC27_with_ChanceEventsOn_false_a_scheduled_earthquake_still_strikes_with_all_its_draws_and_no_Q3_draw()
    {
        // Changed by spec 055 (C2): the health need, so the injured person's care draw is asked.
        var on = NeedHealth(CityQ());
        var off = NeedHealth(CityQ(c => c.ChanceEventsOn = false));
        var onDraws = new Draws().Answer(1, 20, 1).Answer(1, 19, 1).Answer(1, 4, 1);
        var offDraws = new Draws().Answer(1, 20, 1).Answer(1, 19, 1).Answer(1, 4, 1);

        on.ChanceEventsOn = true;
        Step(Strike(on, 1), onDraws);
        Step(Strike(off, 1), offDraws);

        // Restated by spec 052 (B4): with chance events on, Q3's draw and I2's three end the Step; with them off, none of the four.
        // Changed by spec 058 (A2): and W3's one, last; with them off, not that one either.
        Assert.Equal(onDraws.Asked.Take(onDraws.Asked.Count - 1 - I2.Length - W3.Length).ToArray(), offDraws.Asked.ToArray());
        Assert.Equal([(1, 20), (1, 19), Care], offDraws.Asked.Take(3).ToArray());
        Assert.Equal(0, offDraws.Count(1, 100));
        // Changed by spec 057 (A8): the chance fire draws obey the switch too; the earthquake's own fires do not.
        Assert.Equal(20, onDraws.ChanceFireDraws);
        Assert.Equal(0, offDraws.ChanceFireDraws);
        Assert.True(off.NaturalEvents.Earthquake, "earthquake is false after the Step with ChanceEventsOn false.");
        Assert.Equal(1, off.NaturalEvents.BuildingsLost);
    }

    /// <summary>B8: with the switch off Q3 still clears the forecast it used.</summary>
    [Fact]
    public void AC27_B8_with_ChanceEventsOn_false_Q3_still_clears_the_forecast()
    {
        var city = Strike(CityQ(c => c.ChanceEventsOn = false), 2);

        Step(city);

        Assert.Equal("true 2 1", $"{(city.NaturalEvents.Earthquake ? "true" : "false")} {city.NaturalEvents.EarthquakeStrength} {city.NaturalEvents.EarthquakeCount}");
        Assert.False(city.NaturalEvents.EarthquakeForecast, "earthquake_forecast is still true after the strike with ChanceEventsOn false.");
        Assert.Equal(0, city.NaturalEvents.ForecastStrength);
    }

    // ---- B2 step 4, B6: the record ----

    /// <summary>B2: earthquake and earthquake_strength are reset at every Q1; buildings_lost is "kept until the next one".</summary>
    [Fact]
    public void AC3_B2_buildings_lost_is_kept_until_the_next_earthquake()
    {
        var city = CityQ();

        Step(Strike(city, 1));
        Step(city);
        Step(city);

        Assert.Equal("false 0 1 1 false 0", Quake.State(city));

        // The next earthquake finds nothing standing: buildings_lost becomes 0.
        city.Housing.BuildingCount = 0;
        city.Grid.Sync(city);
        Step(Strike(city, 1));

        Assert.Equal("true 1 2 0 false 0", Quake.State(city));
    }

    /// <summary>B6: "so the earthquake strikes at the next month step" - Advance alone does not strike it.</summary>
    [Fact]
    public void AC6_B6_Advance_does_not_strike_a_scheduled_earthquake()
    {
        var city = Strike(CityQ(), 3);

        new CitySimulation(new Draws()).Advance(city, 10);

        Assert.Equal("false 0 0 0 true 3", Quake.State(city));
        Assert.Equal(20, city.Housing.BuildingCount);
    }
}
