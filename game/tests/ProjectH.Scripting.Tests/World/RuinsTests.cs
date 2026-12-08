using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.World;

// Spec 065 - Ruins and dust: a collapsed building leaves a rubble pile under a passing dust cloud, a burnt house a charred
// house, and a ruin keeps its block's streets until a new building takes its cell. The Scripting criteria AC-1 to AC-11
// and the edges of R1 to R9 the spec states, on the public contract: CityGrid.Ruins, CityGrid.RuinAt, CityGrid.Version,
// RuinKind, Ruin, CityStreets.Segments(CityGrid) / Crossings(CityGrid), CitySimulation.StartFire / Advance / Step /
// ScheduleEarthquake, CityState.ChanceEventsOn and scripts through AiScript.Run. The City-stage criteria AC-12 to AC-18 are
// in Game/RuinsAndDustGameTests.cs (game/tests/godot/spec065_ruins_and_dust.gd).
//
// As the spec says: "The starting city" is a new CityState with 20 houses, Economy.Budget 10000, chance events off, its grid
// synced: houses on the 20 cells nearest the centre, fill-order index 16 being (2, -1), the only house in block (1, -1), and
// index 19 being (-1, 2); 44 street segments and 15 crossings. Fires are run with a random source that never lets a fire
// spread (every draw answered with its upper limit: 100 is above FireSpreadChance) and no fire station; a fire nobody
// fights burns its house down 12 clock seconds after it starts (spec 042).
//
// "Emergency ticks until the house burns down": Advance in steps of one tick (0.5 clock seconds). A month runs at most 20
// ticks (spec 042 A2), so a fire that needs 12 s crosses a month: once the month's ticks are spent the month step runs
// (Step), and the ticks go on in the next month. Nothing in a Step syncs the grid or touches a ruin.
//
// Earlier tests restated by this spec: none of their assertions. A burnt or collapsed building still leaves %Buildings
// and the grid's Buildings at once, and its cell is still free for the next building (spec 042 C2, spec 049 B2; R5 keeps
// both), so EmergencyClockTests ("its cell is free for later buildings"), NaturalEventsMonthStepTests and the spec 042 /
// 049 Godot checks hold as written. What changed is where the earlier specs said the cell is left empty and a block left
// empty loses its streets: a burnt house or a collapse now leaves a ruin and keeps the block's streets (R9). No earlier test
// asserted that streets went with a burnt or collapsed building; the comments of Game/EmergencyClockGameTests.cs and
// Game/NaturalEventsGameTests.cs that spoke of an empty lot and of no rubble model are restated.

/// <summary>Spec 065 AC-1 to AC-11 and the edges of R1 to R9.</summary>
public class RuinsTests
{
    private static readonly GridCell Lone = new(2, -1);      // fill-order index 16, the only house of block (1, -1)
    private static readonly GridCell Last = new(-1, 2);      // fill-order index 19, the house contract() removes
    private static readonly GridCell Centre = new(0, 0);

    // ---- Random sources ----

    /// <summary>Every draw answered with its upper limit: no fire spreads (100 &gt; 20), the k-th collapse is the last standing.</summary>
    private sealed class UpperLimit : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => maxInclusive;
    }

    /// <summary>Every draw answered with its lower limit, and every draw recorded: every fire that can spread does.</summary>
    private sealed class LowerLimit : IRandomSource
    {
        public List<(int Min, int Max)> Asked { get; } = [];

        public int Next(int minInclusive, int maxInclusive)
        {
            Asked.Add((minInclusive, maxInclusive));
            return minInclusive;
        }
    }

    // ---- Cities ----

    /// <summary>A new CityState with chance events off and a budget of 10000, <paramref name="set"/> applied, then synced.</summary>
    private static CityState Synced(Action<CityState>? set = null)
    {
        var city = City.Make(c =>
        {
            c.Economy.Budget = 10000;
            c.ChanceEventsOn = false;
            set?.Invoke(c);
        });
        city.Grid.Sync(city);
        return city;
    }

    /// <summary>The starting city, its setup checked.</summary>
    private static CityState Starting()
    {
        var city = Synced(c => c.Housing.BuildingCount = 20);
        Assert.True(city.Grid.Buildings.Count == 20, $"Setup: the starting city has {city.Grid.Buildings.Count} buildings on its grid, not 20.");
        Assert.True(HouseOn(city, Lone) && HouseOn(city, Last), "Setup: the starting city has no house on (2, -1) or on (-1, 2).");
        Assert.True(CityStreets.Segments(city.Grid).Count == 44 && CityStreets.Crossings(city.Grid).Count == 15,
            $"Setup: the starting city has {CityStreets.Segments(city.Grid).Count} segments and {CityStreets.Crossings(city.Grid).Count} crossings, not 44 and 15.");
        return city;
    }

    /// <summary>
    /// AC-2's city: the starting city after StartFire(2, -1) and ticks until its house burnt down, with the simulation that
    /// ran it. The ruin itself is checked by AC-2; this only checks that the house is gone.
    /// </summary>
    private static (CityState City, CitySimulation Simulation) Burnt()
    {
        var city = Starting();
        var simulation = new CitySimulation(new UpperLimit());
        BurnDown(city, simulation, Lone);
        return (city, simulation);
    }

    /// <summary>AC-2's city with its charred house on (2, -1) checked, as every "After AC-2" criterion starts.</summary>
    private static (CityState City, CitySimulation Simulation) AfterAC2()
    {
        var (city, simulation) = Burnt();
        Assert.True(Show(city.Grid.Ruins) == "(2, -1) CharredHouse",
            $"Setup: after AC-2 the ruins are [{Show(city.Grid.Ruins)}], not [(2, -1) CharredHouse].");
        return (city, simulation);
    }

    /// <summary>
    /// StartFire on the house of <paramref name="cell"/>, then emergency ticks (Advance 0.5) until that house has left the
    /// grid, the month step running whenever the month's 20 ticks are spent. <paramref name="beforeTick"/> runs before every
    /// Advance and Step.
    /// </summary>
    private static void BurnDown(CityState city, CitySimulation simulation, GridCell cell, Action? beforeTick = null)
    {
        var id = CitySimulation.StartFire(city, cell.X, cell.Z);
        Assert.True(id > 0, $"Setup: StartFire on ({cell.X}, {cell.Z}) returned {id}; a house stands there.");
        for (var month = 0; month < 3; month++)
        {
            for (var tick = 0; tick < 20; tick++)
            {
                if (!HouseOn(city, cell)) return;
                beforeTick?.Invoke();
                simulation.Advance(city, 0.5);
            }

            if (!HouseOn(city, cell)) return;
            beforeTick?.Invoke();
            simulation.Step(city);
        }

        Assert.Fail($"Setup: the house on ({cell.X}, {cell.Z}) has not burnt down three months after its fire started.");
    }

    // ---- Reading ----

    private static bool HouseOn(CityState city, GridCell cell)
        => city.Grid.Buildings.Any(building => building.Type == BuildingType.Housing && building.Cell == cell);

    private static bool AnythingOn(CityState city, GridCell cell) => city.Grid.Buildings.Any(building => building.Cell == cell);

    private static string Show(IEnumerable<Ruin> ruins) => string.Join(", ", ruins.Select(ruin => $"({ruin.Cell.X}, {ruin.Cell.Z}) {ruin.Kind}"));

    private static string Show(GridCell cell) => $"({cell.X}, {cell.Z})";

    private static string Streets(CityState city)
        => $"{CityStreets.Segments(city.Grid).Count} segments, {CityStreets.Crossings(city.Grid).Count} crossings";

    private static StreetSegment S(int x0, int z0, int x1, int z1) => new(new GridCorner(x0, z0), new GridCorner(x1, z1));

    private static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(lines), City.Options(city), $"065 {label}");

    // ---- AC-1 ----

    [Fact]
    public void AC1_a_new_CityState_has_no_ruins()
    {
        var city = new CityState();

        Assert.Empty(city.Grid.Ruins);
    }

    [Fact]
    public void AC1_the_starting_city_after_its_sync_has_no_ruins()
    {
        Assert.Empty(Starting().Grid.Ruins);
    }

    [Fact]
    public void AC1_RuinAt_is_null_for_every_cell_of_the_starting_city_and_beyond_the_grid()
    {
        var city = Starting();
        for (var z = -20; z <= 20; z++)
        {
            for (var x = -20; x <= 20; x++)
            {
                var kind = city.Grid.RuinAt(new GridCell(x, z));
                Assert.True(kind is null, $"RuinAt(({x}, {z})) is {kind} in the starting city; no ruin stands anywhere.");
            }
        }

        foreach (var beyond in new GridCell[] { new(21, 0), new(0, -21), new(-21, 21), new(1000, -1000), new(int.MinValue, int.MaxValue) })
        {
            Assert.Null(city.Grid.RuinAt(beyond));
        }
    }

    /// <summary>R8: ruins are not saved; a new city has none, whatever another city of this run holds.</summary>
    [Fact]
    public void AC1_R8_a_new_city_made_after_another_city_got_a_ruin_has_none()
    {
        AfterAC2();

        Assert.Empty(new CityState().Grid.Ruins);
        Assert.Empty(Starting().Grid.Ruins);
    }

    // ---- AC-2: a burnt house leaves a charred house (R1) ----

    [Fact]
    public void AC2_the_burnt_house_leaves_exactly_one_charred_house_on_2_minus1()
    {
        var (city, _) = Burnt();

        Assert.Equal([new Ruin(Lone, RuinKind.CharredHouse)], city.Grid.Ruins.ToArray());
        Assert.Equal(RuinKind.CharredHouse, city.Grid.RuinAt(Lone));
    }

    [Fact]
    public void AC2_the_grid_holds_19_buildings_none_on_2_minus1_and_Housing_building_count_is_19()
    {
        var (city, _) = AfterAC2();

        Assert.Equal(19, city.Grid.Buildings.Count);
        Assert.False(AnythingOn(city, Lone), "A building still stands on (2, -1) after its house burnt down.");
        Assert.Equal(19, city.Housing.BuildingCount);
    }

    /// <summary>R7: Version rises when a ruin appears, with the removal that leaves it.</summary>
    [Fact]
    public void AC2_R7_Version_is_higher_than_just_before_the_burn_down()
    {
        var city = Starting();
        var simulation = new CitySimulation(new UpperLimit());
        var before = 0;

        BurnDown(city, simulation, Lone, () => before = city.Grid.Version);

        Assert.True(city.Grid.Version > before, $"Grid.Version is {city.Grid.Version} after the burn-down; just before it, it was {before}.");
    }

    /// <summary>R1: RuinAt answers for the ruin's cell only; its neighbours, still houses, hold none.</summary>
    [Fact]
    public void AC2_R4_RuinAt_is_null_on_every_other_cell()
    {
        var (city, _) = AfterAC2();
        for (var z = -20; z <= 20; z++)
        {
            for (var x = -20; x <= 20; x++)
            {
                if (x == Lone.X && z == Lone.Z) continue;
                var kind = city.Grid.RuinAt(new GridCell(x, z));
                Assert.True(kind is null, $"RuinAt(({x}, {z})) is {kind}; the only ruin stands on (2, -1).");
            }
        }
    }

    // ---- AC-3: a collapse leaves a rubble pile (R2) ----

    [Fact]
    public void AC3_a_strength_1_earthquake_on_the_starting_city_leaves_one_rubble_pile_on_the_cell_of_the_house_it_took()
    {
        var city = Starting();
        var before = city.Grid.Buildings.Where(building => building.Type == BuildingType.Housing).Select(building => building.Cell).ToHashSet();

        CitySimulation.ScheduleEarthquake(city, 1);
        new CitySimulation(new UpperLimit()).Step(city);

        Assert.Equal(1, city.NaturalEvents.BuildingsLost);
        var emptied = before.Where(cell => !AnythingOn(city, cell)).ToArray();
        Assert.True(emptied.Length == 1, $"After the earthquake the houses' cells left empty are [{string.Join(", ", emptied.Select(Show))}]; one house collapsed.");
        Assert.Equal([new Ruin(emptied[0], RuinKind.Rubble)], city.Grid.Ruins.ToArray());
    }

    /// <summary>R7: Version rises when a ruin appears with a collapse too.</summary>
    [Fact]
    public void AC3_R7_Version_rises_with_the_collapse()
    {
        var city = Starting();
        var before = city.Grid.Version;

        CitySimulation.ScheduleEarthquake(city, 1);
        new CitySimulation(new UpperLimit()).Step(city);

        Assert.True(city.Grid.Version > before, $"Grid.Version is {city.Grid.Version} after the collapse; before the Step it was {before}.");
    }

    /// <summary>R2: "whatever its type (house, shop, workshop, office, utility plant)": a lone shop, workshop or office.</summary>
    [Theory]
    [InlineData("Commercial")]
    [InlineData("Industry")]
    [InlineData("Offices")]
    public void AC3_R2_a_lone_shop_workshop_or_office_that_collapses_leaves_a_rubble_pile_on_0_0(string module)
    {
        var city = Synced(c =>
        {
            switch (module)
            {
                case "Commercial": c.Commercial.BuildingCount = 1; break;
                case "Industry": c.Industry.BuildingCount = 1; break;
                default: c.Offices.BuildingCount = 1; break;
            }
        });
        Assert.True(city.Grid.Buildings.Count == 1 && city.Grid.Buildings[0].Cell == Centre,
            $"Setup: the {module} building does not stand alone on (0, 0).");

        CitySimulation.ScheduleEarthquake(city, 1);
        new CitySimulation(new UpperLimit()).Step(city);

        Assert.Empty(city.Grid.Buildings);
        Assert.Equal([new Ruin(Centre, RuinKind.Rubble)], city.Grid.Ruins.ToArray());
    }

    // ---- AC-4: a utility plant on a chosen cell (R2) ----

    [Fact]
    public void AC4_a_lone_utility_plant_built_on_5_5_collapses_to_a_rubble_pile_on_5_5()
    {
        var city = Synced();
        Run(city, "AC-4", "import Utilities", "print(Utilities.build_plant(5, 5))").ShouldSucceedPrinting("true");
        city.Grid.Sync(city);
        Assert.True(city.Grid.Buildings.Count == 1 && city.Grid.Buildings[0] == new PlacedBuilding(BuildingType.UtilityPlant, new GridCell(5, 5)),
            "Setup: the utility plant does not stand alone on (5, 5).");

        CitySimulation.ScheduleEarthquake(city, 1);
        new CitySimulation(new UpperLimit()).Step(city);

        Assert.Equal([new Ruin(new GridCell(5, 5), RuinKind.Rubble)], city.Grid.Ruins.ToArray());
        Assert.False(AnythingOn(city, new GridCell(5, 5)), "A building still stands on (5, 5) after the plant collapsed.");
        Assert.DoesNotContain(city.Placements, entry => entry.Cell == new GridCell(5, 5));
    }

    // ---- AC-5: a house on fire that collapses leaves rubble (R2) ----

    [Fact]
    public void AC5_a_house_on_fire_that_collapses_leaves_a_rubble_pile_and_never_a_charred_house()
    {
        var city = Synced(c => c.Housing.BuildingCount = 1);
        Assert.True(HouseOn(city, Centre), "Setup: the lone house does not stand on (0, 0).");
        var simulation = new CitySimulation(new UpperLimit());

        Assert.True(CitySimulation.StartFire(city, 0, 0) > 0, "Setup: StartFire(0, 0) started no fire.");
        CitySimulation.ScheduleEarthquake(city, 1);
        simulation.Step(city);
        for (var tick = 0; tick < 24; tick++)
        {
            simulation.Advance(city, 0.5); // 12 more clock seconds
        }

        Assert.Equal([new Ruin(Centre, RuinKind.Rubble)], city.Grid.Ruins.ToArray());
        Assert.Equal(RuinKind.Rubble, city.Grid.RuinAt(Centre));
        Assert.Equal(0, city.Emergency.HousesLost);
    }

    // ---- AC-6: removals that leave no ruin (R3) ----

    [Fact]
    public void AC6_Housing_contract_through_the_interpreter_leaves_no_ruin_and_the_emptied_block_loses_its_streets()
    {
        var city = Starting();

        Run(city, "AC-6 contract", "import Housing", "print(Housing.contract())").ShouldSucceedPrinting("true");
        city.Grid.Sync(city);

        Assert.Empty(city.Grid.Ruins);
        Assert.False(AnythingOn(city, Last), "The house on (-1, 2) still stands after Housing.contract().");
        Assert.Null(city.Grid.RuinAt(Last));
        Assert.Equal("40 segments, 14 crossings", Streets(city));
    }

    [Fact]
    public void AC6_the_host_setting_Housing_building_count_to_19_leaves_no_ruin_and_the_emptied_block_loses_its_streets()
    {
        var city = Starting();

        city.Housing.BuildingCount = 19;
        city.Grid.Sync(city);

        Assert.Empty(city.Grid.Ruins);
        Assert.False(AnythingOn(city, Last), "The house on (-1, 2) still stands after the host lowered the count to 19.");
        Assert.Null(city.Grid.RuinAt(Last));
        Assert.Equal("40 segments, 14 crossings", Streets(city));
    }

    /// <summary>R3: remove_plant(), remove_tower(x, z) and Leisure.remove(x, z) leave no ruin, synced before and after.</summary>
    [Theory]
    [InlineData("Utilities", "Utilities.build_plant(5, 5)", "Utilities.remove_plant()")]
    [InlineData("Telecom", "Telecom.build_tower(5, 5)", "Telecom.remove_tower(5, 5)")]
    [InlineData("Leisure", "Leisure.build(LeisureType.PARK, 5, 5)", "Leisure.remove(5, 5)")]
    public void AC6_R3_a_building_removed_by_the_code_leaves_no_ruin(string module, string build, string remove)
    {
        var city = Synced();
        Run(city, $"R3 {build}", $"import {module}", $"print({build})").ShouldSucceedPrinting("true");
        city.Grid.Sync(city);
        Assert.True(AnythingOn(city, new GridCell(5, 5)), $"Setup: nothing stands on (5, 5) after {build}.");

        Run(city, $"R3 {remove}", $"import {module}", $"print({remove})").ShouldSucceedPrinting("true");
        city.Grid.Sync(city);

        Assert.False(AnythingOn(city, new GridCell(5, 5)), $"Something still stands on (5, 5) after {remove}.");
        Assert.Empty(city.Grid.Ruins);
        Assert.Null(city.Grid.RuinAt(new GridCell(5, 5)));
    }

    // ---- AC-7: a ruin keeps its block's streets (R9) ----

    [Fact]
    public void AC7_after_the_burn_down_the_streets_are_still_44_segments_and_15_crossings()
    {
        var (city, _) = AfterAC2();

        Assert.Equal("44 segments, 15 crossings", Streets(city));
    }

    [Fact]
    public void AC7_the_segments_and_the_crossing_only_block_1_minus1_needs_are_still_there()
    {
        var (city, _) = AfterAC2();
        var segments = CityStreets.Segments(city.Grid);
        var crossings = CityStreets.Crossings(city.Grid);

        foreach (var segment in new[] { S(4, -2, 4, -1), S(4, -1, 4, 0), S(2, -2, 3, -2), S(3, -2, 4, -2) })
        {
            Assert.True(segments.Contains(segment),
                $"After the burn-down the segment ({segment.From.X}, {segment.From.Z})-({segment.To.X}, {segment.To.Z}) of block (1, -1) is gone; the charred house keeps it.");
        }

        Assert.Contains(new GridCorner(4, -2), crossings);
    }

    /// <summary>R9: "The overloads over a list of cells are unchanged": the grid's buildings' cells alone lack block (1, -1).</summary>
    [Fact]
    public void AC7_R9_the_overload_over_a_list_of_cells_still_counts_only_the_cells_given()
    {
        var (city, _) = AfterAC2();
        var cells = city.Grid.Buildings.Select(building => building.Cell).ToArray();

        Assert.DoesNotContain(S(4, -2, 4, -1), CityStreets.Segments(cells));
        Assert.DoesNotContain(new GridCorner(4, -2), CityStreets.Crossings(cells));
    }

    // ---- AC-8: a new building takes the ruin's cell (R6) ----

    [Fact]
    public void AC8_a_house_added_by_the_host_takes_2_minus1_and_the_charred_house_goes()
    {
        var (city, _) = AfterAC2();

        city.Housing.BuildingCount = 20;
        city.Grid.Sync(city);

        Assert.True(HouseOn(city, Lone), "After the host set Housing.BuildingCount back to 20 and synced, no house stands on (2, -1), the first free cell.");
        Assert.Empty(city.Grid.Ruins);
        Assert.Null(city.Grid.RuinAt(Lone));
        Assert.Equal("44 segments, 15 crossings", Streets(city));
    }

    /// <summary>R7: Version rises when a ruin goes, with the placing that replaces it.</summary>
    [Fact]
    public void AC8_R7_Version_is_higher_than_before_that_sync()
    {
        var (city, _) = AfterAC2();
        var before = city.Grid.Version;

        city.Housing.BuildingCount = 20;
        city.Grid.Sync(city);

        Assert.True(city.Grid.Version > before, $"Grid.Version is {city.Grid.Version} after the sync that put a house on the ruin; before it, it was {before}.");
    }

    /// <summary>R6: "A ruin that has gone never comes back": the house that replaced it removed again leaves the cell empty.</summary>
    [Fact]
    public void AC8_R6_the_house_that_replaced_the_ruin_removed_again_leaves_no_ruin()
    {
        var (city, _) = AfterAC2();
        city.Housing.BuildingCount = 20;
        city.Grid.Sync(city);
        Assert.True(HouseOn(city, Lone), "Setup: no house stands on (2, -1) after the count went back to 20.");

        city.Housing.BuildingCount = 19;
        city.Grid.Sync(city);

        Assert.False(AnythingOn(city, Lone), "Setup: the host lowered the count to 19 and the most recently placed house, on (2, -1), still stands.");
        Assert.Empty(city.Grid.Ruins);
        Assert.Null(city.Grid.RuinAt(Lone));
        Assert.DoesNotContain(S(4, -2, 4, -1), CityStreets.Segments(city.Grid));
    }

    /// <summary>R6: "a building of any type by the fill order": a shop takes the first free cell, the ruin's.</summary>
    [Fact]
    public void AC8_R6_a_shop_placed_by_the_fill_order_on_the_ruins_cell_takes_it_and_the_ruin_goes()
    {
        var (city, _) = AfterAC2();

        city.Commercial.BuildingCount = 1;
        city.Grid.Sync(city);

        Assert.Contains(new PlacedBuilding(BuildingType.Commercial, Lone), city.Grid.Buildings);
        Assert.Empty(city.Grid.Ruins);
    }

    /// <summary>R4: "a cell must hold a building again before it can lose one": the new house burnt in turn leaves one ruin.</summary>
    [Fact]
    public void AC8_R4_the_new_house_on_2_minus1_burnt_down_in_turn_leaves_exactly_one_charred_house_there()
    {
        var (city, simulation) = AfterAC2();
        city.Housing.BuildingCount = 20;
        city.Grid.Sync(city);
        Assert.True(HouseOn(city, Lone), "Setup: no house stands on (2, -1) after the count went back to 20.");

        BurnDown(city, simulation, Lone);

        Assert.Equal([new Ruin(Lone, RuinKind.CharredHouse)], city.Grid.Ruins.ToArray());
    }

    /// <summary>
    /// R12's grid part (R6): on a full grid with one house waiting for a cell, an earthquake's collapses leave one rubble
    /// pile each, except on the cell the waiting house takes, at the first sync after them (in the month step itself or the
    /// host's next): that pile goes in that sync. So once synced the ruins are one fewer than the buildings lost, every one a
    /// rubble pile on an empty cell, and no house waits.
    /// </summary>
    [Fact]
    public void AC8_R12_a_house_waiting_on_a_full_grid_takes_a_collapsed_cell_and_that_rubble_pile_goes()
    {
        var cells = CityGrid.DefaultSize * CityGrid.DefaultSize;
        var city = Synced(c => c.Housing.BuildingCount = cells + 1);
        Assert.True(city.Grid.Buildings.Count == cells && city.Grid.UnplacedCount(BuildingType.Housing) == 1,
            "Setup: the grid is not full with one house waiting.");

        CitySimulation.ScheduleEarthquake(city, 1);
        new CitySimulation(new UpperLimit()).Step(city);
        city.Grid.Sync(city);

        var lost = city.NaturalEvents.BuildingsLost;
        var piles = city.Grid.Ruins.ToArray();
        Assert.True(lost > 1, $"Setup: the earthquake on the full grid took {lost} buildings.");
        Assert.Equal(0, city.Grid.UnplacedCount(BuildingType.Housing));
        Assert.True(piles.Length == lost - 1 && piles.All(ruin => ruin.Kind == RuinKind.Rubble),
            $"After the earthquake on the full grid and a sync, {lost} buildings were lost and the ruins are [{Show(piles)}]; one rubble pile per collapse but the one whose cell the waiting house took.");
        Assert.True(piles.All(ruin => !AnythingOn(city, ruin.Cell)), "A rubble pile stands on a cell that holds a building.");
        Assert.Equal(cells - (lost - 1), city.Grid.Buildings.Count);
    }

    // ---- AC-9: buildings on a chosen cell take the ruin's cell (R6) ----

    [Theory]
    [InlineData("Health", "Health.expand(2, -1)", BuildingType.Health)]
    [InlineData("Telecom", "Telecom.build_tower(2, -1)", BuildingType.TelecomTower)]
    [InlineData("Leisure", "Leisure.build(LeisureType.PARK, 2, -1)", BuildingType.Park)]
    public void AC9_a_building_put_by_the_code_on_2_minus1_stands_there_and_the_ruin_goes(string module, string build, BuildingType type)
    {
        var (city, _) = AfterAC2();

        Run(city, $"AC-9 {build}", $"import {module}", $"print({build})").ShouldSucceedPrinting("true");
        city.Grid.Sync(city);

        Assert.Contains(new PlacedBuilding(type, Lone), city.Grid.Buildings);
        Assert.Empty(city.Grid.Ruins);
        Assert.Null(city.Grid.RuinAt(Lone));
    }

    // ---- AC-10: the ruin's cell is free for every rule (R5, R6) ----

    [Fact]
    public void AC10_StartFire_on_the_ruins_cell_returns_0()
    {
        var (city, _) = AfterAC2();

        Assert.Equal(0, CitySimulation.StartFire(city, Lone.X, Lone.Z));
        Assert.Equal(RuinKind.CharredHouse, city.Grid.RuinAt(Lone));
    }

    [Fact]
    public void AC10_Administration_houses_in_range_2_minus1_0_returns_0()
    {
        var (city, _) = AfterAC2();

        Run(city, "AC-10 houses_in_range", "import Administration", "print(Administration.houses_in_range(2, -1, 0))").ShouldSucceedPrinting("0");
    }

    [Fact]
    public void AC10_a_hospital_built_on_10_10_leaves_the_charred_house_where_it_is()
    {
        var (city, _) = AfterAC2();

        Run(city, "AC-10 expand(10, 10)", "import Health", "print(Health.expand(10, 10))").ShouldSucceedPrinting("true");
        city.Grid.Sync(city);

        Assert.Contains(new PlacedBuilding(BuildingType.Health, new GridCell(10, 10)), city.Grid.Buildings);
        Assert.Equal([new Ruin(Lone, RuinKind.CharredHouse)], city.Grid.Ruins.ToArray());
    }

    /// <summary>R5: a sync that places nothing keeps the ruin; the grid counts 19 houses placed and none unplaced.</summary>
    [Fact]
    public void AC10_R5_a_sync_that_places_nothing_keeps_the_ruin_and_the_counts_see_only_buildings()
    {
        var (city, _) = AfterAC2();

        city.Grid.Sync(city);

        Assert.Equal([new Ruin(Lone, RuinKind.CharredHouse)], city.Grid.Ruins.ToArray());
        Assert.Equal(19, city.Grid.PlacedCount(BuildingType.Housing));
        Assert.Equal(0, city.Grid.UnplacedCount(BuildingType.Housing));
        Assert.Equal(19, city.Grid.Buildings.Count);
    }

    /// <summary>
    /// R5: "fires spreading ... never see it": a fire on (2, 0) that grows with every spread draw answered 1 spreads to its
    /// two neighbouring houses, (1, 0) and (2, 1), draws for those two only, and never to the charred house on (2, -1).
    /// </summary>
    [Fact]
    public void AC10_R5_a_fire_next_to_the_ruin_never_spreads_to_it_and_draws_nothing_for_it()
    {
        var (city, _) = AfterAC2();
        var draws = new LowerLimit();
        var simulation = new CitySimulation(draws);

        Assert.True(CitySimulation.StartFire(city, 2, 0) > 0, "Setup: StartFire(2, 0) started no fire.");
        simulation.Advance(city, 4.0);

        var burning = city.Emergency.ActiveIncidents.Select(incident => new GridCell(incident.X, incident.Z)).ToHashSet();
        Assert.True(burning.SetEquals([new GridCell(2, 0), new GridCell(1, 0), new GridCell(2, 1)]),
            $"After the fire on (2, 0) grew, the fires are on [{string.Join(", ", burning.Select(Show))}]; expected (2, 0), (1, 0) and (2, 1).");
        Assert.Equal(2, draws.Asked.Count(draw => draw == (1, 100)));
        Assert.Equal([new Ruin(Lone, RuinKind.CharredHouse)], city.Grid.Ruins.ToArray());
    }

    // ---- AC-11: ruins in the order they appeared (R4) ----

    [Fact]
    public void AC11_a_second_burn_down_adds_its_charred_house_after_the_first()
    {
        var (city, simulation) = AfterAC2();

        BurnDown(city, simulation, new GridCell(0, 2));

        Assert.Equal([new Ruin(Lone, RuinKind.CharredHouse), new Ruin(new GridCell(0, 2), RuinKind.CharredHouse)], city.Grid.Ruins.ToArray());
    }

    [Fact]
    public void AC11_the_streets_are_still_44_segments_and_15_crossings()
    {
        var (city, simulation) = AfterAC2();

        BurnDown(city, simulation, new GridCell(0, 2));

        Assert.Equal(RuinKind.CharredHouse, city.Grid.RuinAt(new GridCell(0, 2)));
        Assert.Equal("44 segments, 15 crossings", Streets(city));
    }

    /// <summary>R4 Contract: "a read-only snapshot": the list read after AC-2 does not grow with the second ruin, and cannot be written.</summary>
    [Fact]
    public void AC11_R4_Ruins_is_a_read_only_snapshot()
    {
        var (city, simulation) = AfterAC2();
        var first = city.Grid.Ruins;

        BurnDown(city, simulation, new GridCell(0, 2));

        Assert.Single(first);
        Assert.Equal(2, city.Grid.Ruins.Count);
        if (first is ICollection<Ruin> collection)
        {
            Assert.True(collection.IsReadOnly, "Grid.Ruins can be written through ICollection<Ruin>.");
        }
    }
}
