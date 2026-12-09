using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Simulation;

/// <summary>
/// The month step of docs/modules.md section 3. Spec 035 adds item E (utility) before M0; spec 037 item T (telecom) between M2 and M3; spec 040 item S (security) right after M4; spec 041 item F (fire service) right after S; spec 043 item D (learning) right after M1. Spec 016 builds M0, M4 to M8 and the Commercial and Industry part of
/// M11; spec 018 builds M2 and M3 (the health queue and happiness); spec 019 builds M1, M9, M10 and the Housing part of M11. Spec 023 eases the three building demands toward monthly targets. Every number of the rules comes from <see cref="Tuning"/>.
/// Counts are worked out in long so large inspector values cannot wrap round.
/// </summary>
public sealed class CitySimulation
{
    private const double Percent = 100;

    // The only source of randomness (docs/modules.md section 6): drawn from in M2, when fires spread (spec 042 C1) and by
    // natural events (spec 049 B7).
    private readonly IRandomSource _random;

    /// <summary>ArgumentNullException for null.</summary>
    public CitySimulation(IRandomSource random)
    {
        _random = random ?? throw new ArgumentNullException(nameof(random));
    }

    /// <summary>
    /// Spec 041 B2 (host only): starts a fire on the house at cell (x, z) of the city's grid as last synced (the grid is not
    /// synced here), and returns the new incident's id, or 0 (nothing changes) when the cell holds no house or that house is
    /// already on fire. Then the dispatch check runs (C1). ArgumentNullException for null.
    /// </summary>
    public static int StartFire(CityState city, int x, int z)
    {
        ArgumentNullException.ThrowIfNull(city);
        if (!city.Grid.HasHouseOn(x, z) || city.Emergency.HasIncidentOn(x, z))
        {
            return 0;
        }

        var incident = city.Emergency.Start(IncidentKind.Fire, x, z);
        Dispatch(city);
        return incident.Id;
    }

    /// <summary>
    /// Spec 049 B6 (host only, for tests and checks): schedules an earthquake of <paramref name="strength"/> for the next
    /// month step (earthquake_forecast true, forecast_strength the strength). ArgumentOutOfRangeException for a strength
    /// outside 1 to EarthquakeStrengthMax, ArgumentNullException for a null city; neither changes anything.
    /// </summary>
    public static void ScheduleEarthquake(CityState city, int strength)
    {
        ArgumentNullException.ThrowIfNull(city);
        if (strength < 1 || strength > Tuning.EarthquakeStrengthMax)
        {
            throw new ArgumentOutOfRangeException(
                nameof(strength), strength, $"An earthquake's strength is from 1 to {Tuning.EarthquakeStrengthMax}.");
        }

        city.NaturalEvents.EarthquakeForecast = true;
        city.NaturalEvents.ForecastStrength = strength;
    }

    /// <summary>
    /// Spec 051 B5 (host only, for tests and checks): sets the forecast to <paramref name="phase"/>, so W1 applies it at the
    /// next month step. ArgumentOutOfRangeException for a value that is not one of the three phases, ArgumentNullException
    /// for a null city; neither changes anything. Works whether chance events are on or off.
    /// </summary>
    public static void ScheduleWorldEconomy(CityState city, WorldEconomy phase)
    {
        ArgumentNullException.ThrowIfNull(city);
        if (phase is not (WorldEconomy.Boom or WorldEconomy.Normal or WorldEconomy.Recession))
        {
            throw new ArgumentOutOfRangeException(nameof(phase), phase, "The world economy is Boom, Normal or Recession.");
        }

        city.ForeignEvents.Forecast = phase;
    }

    /// <summary>
    /// Spec 052 B5 (host only, for tests and checks): a crisis starts at the next month step at full strength, restarting
    /// one that runs. ArgumentNullException for a null city. Works whether chance events are on or off.
    /// </summary>
    public static void ScheduleCrisis(CityState city)
    {
        ArgumentNullException.ThrowIfNull(city);
        city.InternalEvents.CrisisForecast = true;
    }

    /// <summary>
    /// Spec 058 A7 (host only, for tests and checks): an energy crisis starts at the next month step and runs its full
    /// length, restarting one that runs. ArgumentNullException for a null city. Works whether chance events are on or off.
    /// Scheduling twice before a step is the same as once.
    /// </summary>
    public static void ScheduleEnergyCrisis(CityState city)
    {
        ArgumentNullException.ThrowIfNull(city);
        city.ForeignEvents.EnergyCrisisForecast = true;
    }

    /// <summary>
    /// W1, the energy crisis (spec 058 A3, A10), right after the world economy sets the prices: an announced crisis starts
    /// (or restarts) at full length; while one runs the utility import price is multiplied by EnergyCrisisImportFactor / 100,
    /// and the months left drop by 1. Draws nothing.
    /// </summary>
    private static void EnergyCrisis(CityState city)
    {
        var foreign = city.ForeignEvents;
        if (foreign.EnergyCrisisForecast)
        {
            foreign.EnergyCrisisMonthsLeft = Tuning.EnergyCrisisMonths;
            foreign.EnergyCrisisForecast = false;
        }

        var left = Math.Clamp(foreign.EnergyCrisisMonthsLeft, 0, Tuning.EnergyCrisisMonths);
        foreign.EnergyCrisis = left > 0;
        if (foreign.EnergyCrisis)
        {
            city.Economy.UtilityImportPrice = city.Economy.UtilityImportPrice * Tuning.EnergyCrisisImportFactor / Percent;
        }

        foreign.EnergyCrisisMonthsLeft = Math.Max(0, left - 1);
    }

    /// <summary>
    /// W3, the energy crisis draw (spec 058 A2), after I2: with chance events on and no crisis running or announced, one
    /// draw from 1 to 100; at EnergyCrisisChance or less a crisis is announced for the next month step.
    /// </summary>
    private void EnergyCrisisDraw(CityState city)
    {
        var foreign = city.ForeignEvents;
        if (!city.ChanceEventsOn || foreign.EnergyCrisis || foreign.EnergyCrisisForecast)
        {
            return;
        }

        if (_random.Next(1, (int)Percent) <= Tuning.EnergyCrisisChance)
        {
            foreign.EnergyCrisisForecast = true;
        }
    }

    /// <summary>Spec 052 B5 (host only): an outbreak starts at the next month step at full strength, restarting one that runs.</summary>
    public static void ScheduleOutbreak(CityState city)
    {
        ArgumentNullException.ThrowIfNull(city);
        city.InternalEvents.OutbreakForecast = true;
    }

    /// <summary>Spec 052 B5, D-123 amendment (host only): a festival takes place at the next month step (one month, never stacked).</summary>
    public static void ScheduleFestival(CityState city)
    {
        ArgumentNullException.ThrowIfNull(city);
        city.InternalEvents.FestivalForecast = true;
    }

    /// <summary>
    /// I1, the effects (spec 052 B1), right after W1: an announced crisis or outbreak starts (or restarts) at full length;
    /// while one runs its effect is its full value x months left / its length, and the months left drop by 1. Then an
    /// announced festival takes place this month. Draws nothing.
    /// </summary>
    private static void InternalEffects(CityState city)
    {
        var events = city.InternalEvents;
        if (events.CrisisForecast)
        {
            events.CrisisMonthsLeft = Tuning.CrisisMonths;
            events.CrisisForecast = false;
        }

        var crisisLeft = Math.Clamp(events.CrisisMonthsLeft, 0, Tuning.CrisisMonths);
        events.EconomicCrisis = crisisLeft > 0;
        events.ProductionCut = crisisLeft > 0 ? (double)Tuning.CrisisCut * crisisLeft / Tuning.CrisisMonths : 0;
        events.CrisisMonthsLeft = Math.Max(0, crisisLeft - 1);

        if (events.OutbreakForecast)
        {
            events.OutbreakMonthsLeft = Tuning.OutbreakMonths;
            events.OutbreakForecast = false;
        }

        var outbreakLeft = Math.Clamp(events.OutbreakMonthsLeft, 0, Tuning.OutbreakMonths);
        events.Outbreak = outbreakLeft > 0;
        events.ExtraSickness = outbreakLeft > 0 ? (double)Tuning.OutbreakSickness * outbreakLeft / Tuning.OutbreakMonths : 0;
        events.OutbreakTourismCut = outbreakLeft > 0 ? (double)Tuning.OutbreakTourismCut * outbreakLeft / Tuning.OutbreakMonths : 0;
        events.OutbreakMonthsLeft = Math.Max(0, outbreakLeft - 1);

        events.Festival = events.FestivalForecast;
        events.FestivalForecast = false;
    }

    /// <summary>
    /// I2, the draws (spec 052 B4, B6), the last item: with chance events on, the crisis, the outbreak and the festival
    /// each draw once from 1 to 100 when none of their kind runs or is announced; at their chance or less, the event is
    /// announced for the next month step.
    /// </summary>
    private void InternalDraws(CityState city)
    {
        if (!city.ChanceEventsOn)
        {
            return;
        }

        var events = city.InternalEvents;
        if (!events.EconomicCrisis && !events.CrisisForecast && _random.Next(1, (int)Percent) <= Tuning.CrisisChance)
        {
            events.CrisisForecast = true;
        }

        if (!events.Outbreak && !events.OutbreakForecast && _random.Next(1, (int)Percent) <= Tuning.OutbreakChance)
        {
            events.OutbreakForecast = true;
        }

        if (!events.Festival && !events.FestivalForecast && _random.Next(1, (int)Percent) <= Tuning.FestivalChance)
        {
            events.FestivalForecast = true;
        }
    }

    /// <summary>Spec 051 B: the factor F of a phase, 100 + WorldEconomySwing in a boom, 100 when normal, 100 - WorldEconomySwing in a recession.</summary>
    private static int PhaseFactor(WorldEconomy phase) => phase switch
    {
        WorldEconomy.Boom => (int)Percent + Tuning.WorldEconomySwing,
        WorldEconomy.Recession => (int)Percent - Tuning.WorldEconomySwing,
        _ => (int)Percent,
    };

    /// <summary>
    /// W1, the phase (spec 051 B1), the first item after the emergency ticks: the forecast becomes the phase, then the
    /// factors, the newcomers from abroad (by the opposite phase's factor) and the five foreign prices, from their Tuning
    /// starts, whatever they held before (D-178). Draws nothing.
    /// </summary>
    private static void WorldEconomyPhase(CityState city)
    {
        var foreign = city.ForeignEvents;
        foreign.Phase = foreign.Forecast;
        var factor = PhaseFactor(foreign.Phase);
        foreign.PriceFactor = factor;
        foreign.TourismFactor = factor;
        foreign.Immigrants = (int)RoundHalfAwayFromZero((long)Tuning.Settlers * ((long)Percent + (long)Percent - factor), (long)Percent);

        var economy = city.Economy;
        economy.UtilityImportPrice = Tuning.UtilityImportPrice * factor / Percent;
        economy.UtilityExportPrice = Tuning.UtilityExportPrice * factor / Percent;
        economy.BasicExportPrice = Tuning.ExportPrice * factor / Percent;
        economy.IntermediateExportPrice = Tuning.IntermediateExportPrice * factor / Percent;
        economy.HighTechExportPrice = Tuning.HighTechExportPrice * factor / Percent;
    }

    /// <summary>
    /// W2, the yearly draw (spec 051 B4, B6), the last item: the step count rises and the forecast becomes the phase; at
    /// the last step of every WorldEconomyMonths, with chance events on, one draw from 1 to 100 picks next year's phase
    /// (boom, then recession, then normal up to the upper limit); with them off the yearly change is NORMAL, with no draw.
    /// </summary>
    private void WorldEconomyDraw(CityState city)
    {
        var foreign = city.ForeignEvents;
        foreign.StepCount = foreign.StepCount == int.MaxValue ? 0 : foreign.StepCount + 1;
        foreign.Forecast = foreign.Phase;
        var months = Math.Max(1, Tuning.WorldEconomyMonths);
        if (((foreign.StepCount % months) + months) % months != months - 1)
        {
            return;
        }

        if (!city.ChanceEventsOn)
        {
            foreign.Forecast = WorldEconomy.Normal;
            return;
        }

        var drawn = _random.Next(1, (int)Percent);
        foreign.Forecast = drawn <= Tuning.WorldEconomyBoomChance
            ? WorldEconomy.Boom
            : drawn <= Tuning.WorldEconomyBoomChance + Tuning.WorldEconomyRecessionChance
                ? WorldEconomy.Recession
                : WorldEconomy.Normal;
    }

    /// <summary>Spec 049 B2: the buildings an earthquake can collapse (houses, shops, workshops, offices, utility plants).</summary>

    private static bool CanCollapse(BuildingType type)
        => type is BuildingType.Housing or BuildingType.Commercial or BuildingType.Industry or BuildingType.IndustryIntermediate
            or BuildingType.IndustryHighTech or BuildingType.Office or BuildingType.UtilityPlant;

    /// <summary>
    /// Q1, the strike (spec 049 B2), right after M0: clears this month's earthquake, then, when one was scheduled, collapses
    /// buildings, starts fires and adds the injured to the health queue, in that order, on the grid as last synced. Returns
    /// the buildings lost of each type, for Q2.
    /// </summary>
    private Dictionary<BuildingType, int> Strike(CityState city)
    {
        var events = city.NaturalEvents;
        var lost = new Dictionary<BuildingType, int>();
        events.Earthquake = false;
        events.EarthquakeStrength = 0;
        var strength = events.ForecastStrength;
        if (!events.EarthquakeForecast || strength < 1 || strength > Tuning.EarthquakeStrengthMax)
        {
            return lost;
        }

        // 1. Collapses: the k-th of the standing buildings left, each in turn.
        var standing = city.Grid.Buildings.Count(building => CanCollapse(building.Type));
        var collapses = standing == 0
            ? 0
            : (int)Math.Min(standing, Math.Max(
                Tuning.EarthquakeMinCollapses,
                RoundHalfAwayFromZero((long)standing * Tuning.EarthquakeCollapsePerStrength * strength, (long)Percent)));
        for (var i = 0; i < collapses; i++)
        {
            var candidates = city.Grid.Buildings.Where(building => CanCollapse(building.Type)).ToArray();
            var building = candidates[_random.Next(1, candidates.Length) - 1];
            Collapse(city, building);
            lost[building.Type] = lost.GetValueOrDefault(building.Type) + 1;
        }

        // 2. Fires, each on the k-th house standing and not on fire, as StartFire starts them.
        for (var i = 0; i < Tuning.EarthquakeFiresPerStrength * strength; i++)
        {
            var houses = city.Grid.Buildings
                .Where(building => building.Type == BuildingType.Housing && !city.Emergency.HasIncidentOn(building.Cell.X, building.Cell.Z))
                .ToArray();
            if (houses.Length == 0) break;
            var house = houses[_random.Next(1, houses.Length) - 1];
            StartFire(city, house.Cell.X, house.Cell.Z);
        }

        // 3. Injured, from the count before M1, never more than the people who are not patients yet. Spec 055 C2: nobody
        // before the health need.
        var health = city.Health;
        long people = Math.Max(0, city.Population.Count);
        var injured = !city.Needs.Health ? 0 : Math.Min(
            RoundHalfAwayFromZero(people * Tuning.EarthquakeInjuredPerStrength * strength, (long)Percent),
            people - health.Queue.Count - health.InRooms.Count);
        for (long i = 0; i < injured; i++)
        {
            health.Queue.Add(new Patient(_random.Next(Tuning.CareNeededMin, Tuning.CareNeededMax), 0));
        }

        // 4. Record; a new earthquake restarts the tourism cut with its own strength.
        events.Earthquake = true;
        events.EarthquakeStrength = strength;
        events.EarthquakeCount = events.EarthquakeCount == int.MaxValue ? int.MaxValue : events.EarthquakeCount + 1;
        events.BuildingsLost = collapses;
        events.TourismMonthsLeft = Tuning.EarthquakeTourismMonths;
        events.TourismCut = Tuning.EarthquakeTourismCutPerStrength * strength;
        return lost;
    }

    /// <summary>
    /// Spec 049 B2 step 1: the building leaves the grid and its module's count drops by 1 at the same moment, with no money
    /// back. A plant also leaves CityState.Placements: the entry with its cell, else the most recent entry with no cell.
    /// </summary>
    private static void Collapse(CityState city, PlacedBuilding building)
    {
        if (building.Type == BuildingType.UtilityPlant)
        {
            var placements = city.Placements;
            var entry = LastIndex(placements, p => p.Type == BuildingType.UtilityPlant && p.Cell == building.Cell);
            if (entry < 0) entry = LastIndex(placements, p => p.Type == BuildingType.UtilityPlant && p.Cell is null);
            if (entry >= 0) placements.RemoveAt(entry);
        }

        city.Grid.Remove(building.Cell, RuinKind.Rubble);
        switch (building.Type)
        {
            case BuildingType.Housing: city.Housing.BuildingCount = Math.Max(0, city.Housing.BuildingCount - 1); break;
            case BuildingType.Commercial: city.Commercial.BuildingCount = Math.Max(0, city.Commercial.BuildingCount - 1); break;
            case BuildingType.Industry: city.Industry.BuildingCount = Math.Max(0, city.Industry.BuildingCount - 1); break;
            case BuildingType.IndustryIntermediate:
                city.Industry.IntermediateBuildingCount = Math.Max(0, city.Industry.IntermediateBuildingCount - 1);
                break;
            case BuildingType.IndustryHighTech: city.Industry.HighTechBuildingCount = Math.Max(0, city.Industry.HighTechBuildingCount - 1); break;
            case BuildingType.Office: city.Offices.BuildingCount = Math.Max(0, city.Offices.BuildingCount - 1); break;
            case BuildingType.UtilityPlant: city.Utilities.PlantCount = Math.Max(0, city.Utilities.PlantCount - 1); break;
        }
    }

    private static int LastIndex(IList<ServicePlacement> placements, Func<ServicePlacement, bool> match)
    {
        for (var i = placements.Count - 1; i >= 0; i--)
        {
            if (match(placements[i])) return i;
        }

        return -1;
    }

    /// <summary>
    /// Q2, the demand spike (spec 049 B5), right after M11: each of Housing, Commercial, Industry and Offices rises by
    /// EarthquakeDemandSpike per building of that type lost at Q1, at most 100; a workshop's goes to its own tier's
    /// demand (spec 050 E4).
    /// </summary>
    private static void Spike(CityState city, Dictionary<BuildingType, int> lost)
    {
        double Raised(double demand, BuildingType type)
            => lost.TryGetValue(type, out var count) ? Math.Min(Percent, demand + Tuning.EarthquakeDemandSpike * count) : demand;

        city.Housing.Demand = Raised(city.Housing.Demand, BuildingType.Housing);
        city.Commercial.Demand = Raised(city.Commercial.Demand, BuildingType.Commercial);
        city.Industry.Demand = Raised(city.Industry.Demand, BuildingType.Industry);
        city.Industry.IntermediateDemand = Raised(city.Industry.IntermediateDemand, BuildingType.IndustryIntermediate);
        city.Industry.HighTechDemand = Raised(city.Industry.HighTechDemand, BuildingType.IndustryHighTech);
        city.Offices.Demand = Raised(city.Offices.Demand, BuildingType.Office);
    }

    /// <summary>
    /// Q3, the forecast (spec 049 B1, B8), the last item: clears the forecast, then, with chance events on, draws 1 to 100;
    /// at EarthquakeChance or less draws the strength and schedules an earthquake for the next month step.
    /// </summary>
    private void Forecast(CityState city)
    {
        var events = city.NaturalEvents;
        events.EarthquakeForecast = false;
        events.ForecastStrength = 0;
        if (!city.ChanceEventsOn || _random.Next(1, (int)Percent) > Tuning.EarthquakeChance)
        {
            return;
        }

        events.EarthquakeForecast = true;
        events.ForecastStrength = _random.Next(1, Tuning.EarthquakeStrengthMax);
    }

    /// <summary>
    /// Spec 049 B4: the share of a tourist group kept while tourism recovers from an earthquake,
    /// floor(count x (100 x M - cut x r) / (100 x M)); the count as it is when no recovery runs.
    /// </summary>
    private static long KeptAfterEarthquake(CityState city, long count)
    {
        var months = (long)Tuning.EarthquakeTourismMonths;
        var left = Math.Clamp((long)city.NaturalEvents.TourismMonthsLeft, 0, months);
        var cut = Math.Clamp((long)city.NaturalEvents.TourismCut, 0, (long)Percent);
        if (left == 0 || cut == 0) return count;
        var whole = (long)Percent * months;
        return (long)((Int128)count * (whole - cut * left) / whole);
    }

    /// <summary>
    /// Spec 041 C1, the dispatch check, on the city's grid as last synced: incidents whose house is gone end, trucks above
    /// the crewed ones are recalled, free crewed trucks are sent.
    /// </summary>
    internal static void Dispatch(CityState city)
    {
        EndGoneAndRecall(city);
        city.Emergency.Send(city.Grid.FireStationCells());
    }

    /// <summary>Spec 041 C1 steps 1 and 2: incidents whose house is gone from the grid as last synced end; extra trucks go back.</summary>
    private static void EndGoneAndRecall(CityState city)
        => city.Emergency.EndGoneAndRecall(incident => city.Grid.HasHouseOn(incident.X, incident.Z));

    /// <summary>Spec 041 E1: the active fires whose house still stands on its cell in the grid as last synced.</summary>
    private static int BurningFires(CityState city)
        => city.Emergency.ActiveIncidents.Count(incident => incident.Kind == IncidentKind.Fire && city.Grid.HasHouseOn(incident.X, incident.Z));

    /// <summary>
    /// Spec 042 A2: adds <paramref name="clockSeconds"/> of game time to the city's hidden store and runs one emergency tick
    /// for every whole EmergencyTick in it, at most TicksPerMonth in one month. ArgumentNullException for a null city.
    /// Time that is negative, NaN or infinite is ignored.
    /// </summary>
    public void Advance(CityState city, double clockSeconds)
    {
        ArgumentNullException.ThrowIfNull(city);
        // Spec 068 A4: a failed city stands still.
        if (city.Economy.Failed || !double.IsFinite(clockSeconds) || clockSeconds <= 0)
        {
            return;
        }

        var emergency = city.Emergency;
        emergency.ClockStore += clockSeconds;
        while (emergency.MonthTicks < TicksPerMonth && emergency.ClockStore >= Tuning.EmergencyTick - TimeTolerance)
        {
            RunTick(city);
        }
    }

    /// <summary>Spec 042 A2: emergency ticks in a month.</summary>
    private static readonly int TicksPerMonth = (int)Math.Round(GameClock.SecondsPerMonth / Tuning.EmergencyTick);

    /// <summary>Spec 042 A6: every time threshold is decided with this tolerance, in clock seconds.</summary>
    private const double TimeTolerance = 1e-9;

    /// <summary>Spec 042 A2: one tick of the month, its time taken out of the store (never below 0).</summary>
    private void RunTick(CityState city)
    {
        var emergency = city.Emergency;
        emergency.ClockStore = Math.Max(0, emergency.ClockStore - Tuning.EmergencyTick);
        emergency.MonthTicks++;
        Tick(city);
        ChanceFire(city);
    }

    /// <summary>
    /// Spec 057 A: at the end of a tick, with chance events on, one draw from 1 to FireDrawMax decides whether one of the
    /// houses standing and not on fire catches fire; on a hit a second draw picks the k-th of them in grid order, which
    /// catches fire as StartFire starts it (dispatch check included). No eligible house, no draw.
    /// </summary>
    private void ChanceFire(CityState city)
    {
        if (!city.ChanceEventsOn)
        {
            return;
        }

        var houses = city.Grid.Buildings
            .Where(building => building.Type == BuildingType.Housing && !city.Emergency.HasIncidentOn(building.Cell.X, building.Cell.Z))
            .ToArray();
        if (houses.Length == 0)
        {
            return;
        }

        var utilities = city.Utilities;
        var chance = utilities.SelfSupplied && utilities.Supply < Tuning.FireShortageSupplyBelow
            ? Tuning.FireChancePerHouseShortage
            : Tuning.FireChancePerHouse;
        var threshold = Math.Round(
            Math.Round(houses.Length * chance * Tuning.FireDrawMax / Percent / TicksPerMonth, 9),
            MidpointRounding.AwayFromZero);
        if (_random.Next(1, Tuning.FireDrawMax) > threshold)
        {
            return;
        }

        var house = houses[_random.Next(1, houses.Length) - 1];
        StartFire(city, house.Cell.X, house.Cell.Z);
    }

    /// <summary>Spec 042 B, one emergency tick, in its order. With no incident it does nothing and draws nothing.</summary>
    private void Tick(CityState city)
    {
        var emergency = city.Emergency;
        if (emergency.Incidents == 0)
        {
            return;
        }

        // 1. Gone and recall.
        EndGoneAndRecall(city);

        // 2. Fight: arrived trucks add to their progress; the fire is out when it reaches FireFightSeconds x stage.
        var fighting = emergency.Capacity > 0;
        foreach (var incident in emergency.ActiveIncidents.ToArray())
        {
            if (!incident.Arrived || !fighting) continue;
            incident.Progress += Tuning.EmergencyTick * emergency.Capacity / Percent;
            if (incident.Progress >= Tuning.FireFightSeconds * incident.Stage - TimeTolerance)
            {
                emergency.End(incident);
                emergency.FiresPutOut++;
            }
        }

        // 3. Travel: a truck that arrives fights from the next tick.
        foreach (var incident in emergency.ActiveIncidents)
        {
            if (!incident.HasTruck || incident.Arrived) continue;
            incident.TripLeft -= Tuning.EmergencyTick;
            if (incident.TripLeft <= TimeTolerance) incident.Arrived = true;
        }

        // 4. Burn, in id order; fires started during this tick begin at the next.
        foreach (var incident in emergency.ActiveIncidents.OrderBy(incident => incident.Id).ToArray())
        {
            if (incident.Arrived && fighting) continue;
            incident.BurnTimer += Tuning.EmergencyTick;
            if (incident.BurnTimer < Tuning.FireStageSeconds - TimeTolerance) continue;
            incident.BurnTimer = 0;
            if (incident.Stage < Tuning.FireMaxStage)
            {
                incident.Stage++;
                Spread(city, incident);
            }
            else
            {
                BurnDown(city, incident);
            }
        }

        // 5. Send.
        city.Emergency.Send(city.Grid.FireStationCells());
    }

    /// <summary>
    /// Spec 042 C1: each neighbouring cell, in the order (x+1, z), (x-1, z), (x, z+1), (x, z-1), that holds a house not
    /// already on fire draws once from 1 to 100; at FireSpreadChance or less that house catches fire with the next id.
    /// </summary>
    private void Spread(CityState city, Incident fire)
    {
        foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            int x = fire.X + dx, z = fire.Z + dz;
            if (!city.Grid.HasHouseOn(x, z) || city.Emergency.HasIncidentOn(x, z)) continue;
            if (_random.Next(1, 100) <= Tuning.FireSpreadChance)
            {
                city.Emergency.Start(IncidentKind.Fire, x, z);
            }
        }
    }

    /// <summary>
    /// Spec 042 C2: the house leaves the grid and Housing.building_count drops by 1 at the same moment; the incident ends
    /// and houses_lost rises by 1. Residents, money and upkeep wait for the next month step.
    /// </summary>
    private static void BurnDown(CityState city, Incident fire)
    {
        if (city.Grid.RemoveHouseOn(fire.X, fire.Z) && city.Housing.BuildingCount > 0)
        {
            city.Housing.BuildingCount--;
        }

        city.Emergency.End(fire);
        city.Emergency.HousesLost++;
    }

    /// <summary>One month (docs/modules.md section 3). ArgumentNullException for null.</summary>
    public void Step(CityState city)
    {
        ArgumentNullException.ThrowIfNull(city);
        if (city.Economy.Failed)
        {
            // Spec 068 A4: a failed city stands still.
            return;
        }

        // Spec 042 A2: the ticks the month still lacks come first, their draws before the health draws.
        while (city.Emergency.MonthTicks < TicksPerMonth)
        {
            RunTick(city);
        }

        city.Emergency.MonthTicks = 0;

        // W1 (spec 051 B1): the world economy's phase for the month, and the five foreign prices from it.
        WorldEconomyPhase(city);
        EnergyCrisis(city);

        // I1 (spec 052 B1): this month's internal events and their effects.
        InternalEffects(city);

        // E (spec 035): the month's utility; what was bought by itself is paid at M7.
        var coverCost = Utility(city);

        // M0: shops and industry work at the supply, hospitals at the essential supply (D-084, D-114). Spec 052 B2: an
        // economic crisis lowers shops, workshops and offices further.
        var working = (Percent - city.InternalEvents.ProductionCut) / Percent;
        city.Commercial.Capacity = Tuning.Capacity * city.Utilities.Supply / Percent * working;
        city.Industry.Capacity = Tuning.Capacity * city.Utilities.Supply / Percent * working;
        city.Health.Capacity = Tuning.Capacity * city.Utilities.EssentialSupply / Percent;
        city.Offices.Capacity = Tuning.Capacity * city.Utilities.Supply / Percent * working;
        city.Security.Capacity = Tuning.Capacity * city.Utilities.EssentialSupply / Percent;
        city.Emergency.Capacity = Tuning.Capacity * city.Utilities.EssentialSupply / Percent;
        city.Education.Capacity = Tuning.Capacity * city.Utilities.Supply / Percent;
        city.Environment.Capacity = Tuning.Capacity * city.Utilities.Supply / Percent;
        city.Tourism.Capacity = Tuning.Capacity * city.Utilities.Supply / Percent;

        // Q1 (spec 049 B2): a scheduled earthquake strikes before anyone moves, on the grid as last synced.
        var lost = Strike(city);

        // M1: last month's forecast moves in or out; nobody lives above the houses' places. Prisoners take no house place
        // (spec 040 C3, D-130), so the count may reach places + prisoners.
        var places = Math.Max(0, (long)city.Housing.BuildingCount * Tuning.PeoplePerHouse);
        long prisoners = city.Security.Inmates.Count;

        // Spec 023 R2, before anyone moves: the share of the newcomers who find no home is the housing target.
        var newcomers = Math.Max(0, (long)city.Population.Growth);
        var housed = Math.Min(newcomers, Math.Max(0, places - (city.Population.Count - prisoners)));
        var housingTarget = newcomers > 0 ? Percent * (newcomers - housed) / newcomers : 0;

        var countBefore = city.Population.Count;
        var people = Math.Min(Math.Clamp((long)city.Population.Count + city.Population.Growth, 0, places + prisoners), int.MaxValue);
        city.Population.Count = (int)people;

        // Spec 055 A2, A5: needs whose threshold the new count reaches appear, and every appeared need counts one month more.
        city.Needs.Advance(people);

        // D (spec 043 C): learning, right after M1, so later items see this month's graduates.
        Education(city, Math.Max(0, people - countBefore));

        // N (spec 047 B1): pollution from this month's counts, so this month's sickness reads this month's pollution.
        Environment(city, people);

        // M2. Spec 052 B3: an outbreak adds its extra sickness to the pollution's bonus.
        // Spec 055 C1, C2: before the health need nobody falls ill.
        Health(city.Health, people, city.Environment.SicknessBonus + city.InternalEvents.ExtraSickness, city.Needs.Health);

        // T (spec 037 C1): signal from the grid as it stands, scaled by the utility supply of E.
        Telecom(city);

        // R (spec 045 C1): transit coverage from the grid as it stands, scaled by the utility supply of E.
        Transport(city);

        // L (spec 046 C1): leisure coverage from the grid as it stands, scaled by the utility supply of E.
        Leisure(city);

        // V (spec 048 B1): this month's visitors, from this month's count and coverages and the last month step's crime.
        Visitors(city, people);

        // M3 (spec 055 B1 to B6): happiness eases toward a target resting at HappinessBase. Spec 040 E1: the crime of the
        // previous month step lowers it. Spec 041 E1: so do the fires whose house still stands on the grid item T has just
        // synced; spec 042 D1: and the houses burnt down in the last HouseLossMonths months.
        var crimeBefore = CrimeIndex(city.Security.Crime);
        var queueShare = people > 0 ? Percent * city.Health.UnattendedPatients / people : 0;
        city.Health.HappinessBonus = city.Health.UnattendedPatients == 0
            ? Tuning.HealthHappinessBonus * NeedsState.PhaseIn(city.Needs.Health, city.Needs.HealthMonths)
            : 0;
        city.Security.HappinessBonus = crimeBefore < Tuning.SecurityBonusCrimeBelow
            ? Tuning.SecurityHappinessBonus * NeedsState.PhaseIn(city.Needs.Security, city.Needs.SecurityMonths)
            : 0;
        city.Education.HappinessBonus = Tuning.EducationHappinessPerPoint * city.Education.EducationLevelIndex;
        var happinessTarget = Math.Clamp(
            Tuning.HappinessBase + city.Telecom.HappinessBonus + city.Transport.HappinessBonus + city.Leisure.HappinessBonus
                + city.Health.HappinessBonus + city.Security.HappinessBonus + city.Education.HappinessBonus
                - Tuning.WaitPenalty * city.Health.WaitingTime - Tuning.QueuePenalty * queueShare
                - Tuning.CrimePenalty * crimeBefore
                - city.Tourism.HappinessPenalty
                - Math.Min(Tuning.FirePenaltyMax,
                    Tuning.FireBurningPenalty * BurningFires(city) + Tuning.HouseLostPenalty * city.Emergency.RecentLosses()),
            0,
            Percent);
        city.Population.Happiness = EasedHappiness(city.Population.Happiness, happinessTarget);

        // M4
        Jobs(city, people);

        // S (spec 040 D): released prisoners who find no house place leave, so every later item reads the lowered count.
        Security(city, places, crimeBefore);

        // F (spec 041 F1, spec 042 D3): the month's losses go into the history, the month's counts of fires start again,
        // then the dispatch check. Incidents, their timers and trips carry on.
        city.Emergency.RecordLosses();
        city.Emergency.FiresPutOut = 0;
        city.Emergency.HousesLost = 0;
        Dispatch(city);

        people = city.Population.Count;
        var employed = Employed(city);
        var residents = Math.Max(0, people - city.Security.Inmates.Count);

        // M5, M6 (spec 050 C, D): the chain, then the shops and exports, tier by tier.
        var goods = Goods(city, people);

        // M7
        var economy = city.Economy;
        city.Commercial.Revenue = Tiers.Sum(tier => (double)city.Commercial.SoldOf(tier) * ItemPrice(tier));
        // Spec 060 B: a research centre raises the revenue of every office and high-tech worker by research_bonus %.
        var research = (Percent + city.Education.ResearchBonus) / Percent;
        city.Offices.Revenue = city.Offices.Jobs * Tuning.OfficeRevenuePerWorker * research * city.Offices.Capacity / Percent;
        city.Industry.Revenue = Tiers.Sum(tier =>
            city.Industry.JobsOf(tier) * RevenuePerWorker(tier) * (tier == IndustryTier.HighTech ? research : 1)
                * city.Industry.Capacity / Percent
                + city.Industry.ExportedOf(tier) * economy.ExportPriceOf(tier));
        // Spec 039 C5, spec 050 M7 (D-127): office workers earn OfficeSalary, upper-tier workshop workers their tier's
        // salary, everyone else employed Salary.
        var upperWorkers = (long)city.Industry.IntermediateJobs + city.Industry.HighTechJobs;
        // Spec 059 C1, C3: the employed share of the patients in rooms is off work and pays no housing tax.
        var offWork = people > 0 ? Math.Clamp((long)city.Health.InRooms.Count * Math.Max(0, employed) / people, 0, Math.Max(0, employed)) : 0;
        city.Population.OffWork = (int)Math.Min(offWork, int.MaxValue);
        var salaries = (employed - city.Offices.Jobs - upperWorkers) * Tuning.Salary + city.Offices.Jobs * Tuning.OfficeSalary
            + city.Industry.IntermediateJobs * Tuning.IntermediateSalary + city.Industry.HighTechJobs * Tuning.HighTechSalary;
        if (employed > 0)
        {
            salaries = salaries * (employed - offWork) / employed;
        }

        economy.TaxRevenue = economy.HousingTaxRate / Percent * salaries
            + economy.IndustryTaxRate / Percent * city.Industry.Revenue
            + economy.CommercialTaxRate / Percent * city.Commercial.Revenue
            + economy.OfficeTaxRate / Percent * city.Offices.Revenue;
        economy.Income = economy.TaxRevenue + city.Utilities.ExportRevenue + city.Tourism.Revenue;
        economy.MaintenanceCost = city.Housing.BuildingCount * Tuning.HouseUpkeep
            + city.Commercial.BuildingCount * Tuning.CommercialUpkeep
            + city.Industry.TotalBuildings() * Tuning.IndustryUpkeep
            + city.Health.BuildingCount * Tuning.HospitalUpkeep
            + Math.Max(0, city.Utilities.PlantCount) * Tuning.UtilityPlantUpkeep
            + Math.Max(0, city.Utilities.StorageCount) * Tuning.StorageUpkeep
            + city.Telecom.TowerCount * Tuning.TelecomTowerUpkeep
            + city.Offices.BuildingCount * Tuning.OfficeUpkeep
            + Math.Max(0, city.Security.BuildingCount) * Tuning.StationUpkeep
            + Math.Max(0, city.Security.PrisonCount) * Tuning.PrisonUpkeep
            + Math.Max(0, city.Emergency.BuildingCount) * Tuning.FireStationUpkeep
            + Math.Max(0, city.Education.BasicSchools) * Tuning.BasicSchoolUpkeep
            + Math.Max(0, city.Education.MiddleSchools) * Tuning.HighSchoolUpkeep
            + Math.Max(0, city.Education.AdvancedSchools) * Tuning.UniversityUpkeep
            + Math.Max(0, city.Education.ResearchCentres) * Tuning.ResearchCentreUpkeep
            + city.Transport.BusStopCount * Tuning.BusStopUpkeep
            + city.Transport.MetroStationCount * Tuning.MetroStationUpkeep
            + city.Leisure.Upkeep()
            + Math.Max(0, city.Environment.BuildingCount) * Tuning.CleaningStationUpkeep
            + Math.Max(0, city.Tourism.BuildingCount) * Tuning.AttractionUpkeep
            + Math.Max(0, city.Tourism.HotelCount) * Tuning.HotelUpkeep;
        economy.Expenses = economy.MaintenanceCost + city.Health.OperationalCost + city.Security.OperationalCost
            + city.Emergency.OperationalCost + city.Education.OperationalCost + coverCost + city.Tourism.CampaignSpending;
        economy.Budget += economy.Income - economy.Expenses;

        // M8, spec 059 C4: those lying in a hospital room do not count as working. Spec 061 B3: over the adults.
        var adults = people - city.Population.Children;
        city.Population.EmploymentRate = adults > 0 ? Percent * (employed - offWork) / adults : 0;

        // M11, Commercial and Industry (spec 023 R3, R4; spec 050 E): goods with nowhere to go or shoppers nobody serves;
        // no jobs, or goods the chain and the residents miss. Each demand eases toward its target (R5).
        Demands(city, people, employed, goods);

        // M11, Offices (spec 044 A3): the share of the people with advanced education whom the offices cannot employ.
        long advanced = Educated(city);
        var officeTarget = advanced > 0
            ? Math.Clamp(Percent * (advanced - (long)city.Offices.BuildingCount * Tuning.OfficeJobsPerBuilding) / advanced, 0, Percent)
            : 0;
        city.Offices.Demand = Eased(city.Offices.Demand, officeTarget);

        // M9 (spec 040 C3): residents, not prisoners, live in the houses.
        city.Housing.Capacity = places > 0 ? Percent * residents / places : 0;
        var lived = (residents + Tuning.PeoplePerHouse - 1) / Tuning.PeoplePerHouse;
        city.Housing.Availability = (int)Math.Clamp(city.Housing.BuildingCount - lived, 0, int.MaxValue);

        // M10: rounded to 9 decimals first so a half that binary fractions miss by a hair still rounds away from zero.
        var mood = (city.Population.Happiness - Percent / 2) + (city.Population.EmploymentRate - Percent / 2);
        var change = Math.Round(Math.Round(people * Tuning.MaxGrowthRate * mood / Percent, 9), MidpointRounding.AwayFromZero);
        // Spec 051 B2: the newcomers from abroad of W1 take the place of Settlers.
        var growth = (long)Math.Clamp(change, int.MinValue, int.MaxValue) + city.ForeignEvents.Immigrants;
        city.Population.Growth = (int)Math.Clamp(growth, int.MinValue, int.MaxValue);

        // M11, Housing (spec 023 R2, R5)
        city.Housing.Demand = Eased(city.Housing.Demand, housingTarget);

        // Q2 (spec 049 B5): the demand of what collapsed jumps up, then eases by itself from the next month step.
        Spike(city, lost);

        // Q3 (spec 049 B1): the chance of an earthquake at the next step.
        Forecast(city);

        // W2 (spec 051 B4): the last draw of the step, next year's world economy, once every WorldEconomyMonths.
        WorldEconomyDraw(city);

        // I2 (spec 052 B4): the crisis, outbreak and festival draws, after W2.
        InternalDraws(city);

        // W3 (spec 058 A2): the energy crisis draw, the last draw of the step.
        EnergyCrisisDraw(city);

        // B (spec 068 A3): the last item, the deep-debt count. Draws nothing.
        Debt(city.Economy);
    }

    /// <summary>
    /// Spec 068 A3: a month that ends with the budget strictly below Tuning.DebtLimit adds one to DebtMonths, any other
    /// resets it; at Tuning.DebtFailMonths or more the city fails.
    /// </summary>
    private static void Debt(EconomyState economy)
    {
        economy.DebtMonths = economy.Budget < Tuning.DebtLimit ? economy.DebtMonths + 1 : 0;
        if (economy.DebtMonths >= Tuning.DebtFailMonths)
        {
            economy.Failed = true;
        }
    }

    /// <summary>Spec 050: the three industry tiers, lowest first; each upper tier makes its goods from the tier below.</summary>
    private static readonly IndustryTier[] Tiers = Enum.GetValues<IndustryTier>();

    /// <summary>Spec 050 D3: goods of that tier one resident (or tourist) wants a month.</summary>
    private static double BoughtPerPerson(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => Tuning.ItemsBoughtPerPerson,
        IndustryTier.Intermediate => Tuning.IntermediateBoughtPerPerson,
        _ => Tuning.HighTechBoughtPerPerson,
    };

    /// <summary>Spec 050 D5: money a shop makes for one good of that tier.</summary>
    private static double ItemPrice(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => Tuning.ItemPrice,
        IndustryTier.Intermediate => Tuning.IntermediateItemPrice,
        _ => Tuning.HighTechItemPrice,
    };

    /// <summary>Spec 050 M7 (D-127): money one worker of that tier makes a month.</summary>
    private static double RevenuePerWorker(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => Tuning.IndustryRevenuePerWorker,
        IndustryTier.Intermediate => Tuning.IntermediateRevenuePerWorker,
        _ => Tuning.HighTechRevenuePerWorker,
    };

    /// <summary>Spec 050 F: workshops of every tier, negative counts as none; for utility and pollution.</summary>
    private static long Workshops(CityState city)
        => Tiers.Sum(tier => (long)Math.Max(0, city.Industry.BuildingsOf(tier)));

    /// <summary>What the month's goods left for M11 (spec 050 E), by tier index.</summary>
    private sealed class MonthGoods
    {
        public long[] Potential { get; } = new long[Tiers.Length];

        /// <summary>Goods of the tier the tier above used as input.</summary>
        public long[] Used { get; } = new long[Tiers.Length];

        /// <summary>Goods of the tier left after the tier above took its input (left_t).</summary>
        public long[] Left { get; } = new long[Tiers.Length];

        /// <summary>The residents' wanted_t and sold_t.</summary>
        public long[] Wanted { get; } = new long[Tiers.Length];

        public long[] Sold { get; } = new long[Tiers.Length];

        /// <summary>The tier's stock after step D2, before anyone buys.</summary>
        public long[] Stocked { get; } = new long[Tiers.Length];

        public long[] Exported { get; } = new long[Tiers.Length];

        /// <summary>The shops' one selling limit.</summary>
        public long CanSell { get; set; }
    }

    /// <summary>Goods of the tier below an upper-tier good needs, for that many goods (spec 050 C).</summary>
    private static long InputFor(long goods) => (long)Math.Ceiling(Math.Round(goods * Tuning.InputPerItem, 9));

    /// <summary>Upper-tier goods that many goods of the tier below are enough for (spec 050 C).</summary>
    private static long MadeFrom(long input) => Tuning.InputPerItem > 0 ? (long)Math.Floor(Math.Round(input / Tuning.InputPerItem, 9)) : long.MaxValue;

    /// <summary>
    /// M5 and M6 (spec 050 C, D; spec 048 B6): each tier's output from its workers and the tier below, then for each tier
    /// stock above storage and what does not fit are exported; residents buy, basic first, from the shops' one selling
    /// limit, then tourists from what is left. Sets each tier's production, exports, stock and sales.
    /// </summary>
    private static MonthGoods Goods(CityState city, long people)
    {
        var industry = city.Industry;
        var commercial = city.Commercial;
        var goods = new MonthGoods();
        var output = new long[Tiers.Length];

        // C: potential from the workers; an upper tier makes no more than this month's output of the tier below allows.
        foreach (var tier in Tiers)
        {
            var t = (int)tier;
            goods.Potential[t] = Math.Max(0, (long)Math.Floor(industry.JobsOf(tier) * industry.Capacity / Percent * Tuning.ItemsPerIndustryWorker));
            output[t] = t == 0 ? goods.Potential[t] : Math.Min(goods.Potential[t], MadeFrom(output[t - 1]));
            if (t > 0) goods.Used[t - 1] = InputFor(output[t]);
        }

        industry.Production = output[(int)IndustryTier.Basic];
        industry.IntermediateProduction = output[(int)IndustryTier.Intermediate];
        industry.HighTechProduction = output[(int)IndustryTier.HighTech];

        // D1, D2: every shop stores up to StoragePerCommercialBuilding of each tier.
        var storage = Math.Min((long)commercial.BuildingCount * Tuning.StoragePerCommercialBuilding, int.MaxValue);
        storage = Math.Max(0, storage);
        var stock = new long[Tiers.Length];
        foreach (var tier in Tiers)
        {
            var t = (int)tier;
            goods.Left[t] = Math.Max(0, output[t] - goods.Used[t]);
            long held = Math.Max(0, commercial.StockOf(tier));
            var exported = Math.Max(0, held - storage);
            held = Math.Min(held, storage);
            var fits = Math.Min(goods.Left[t], storage - held);
            held += fits;
            exported += goods.Left[t] - fits;
            stock[t] = held;
            goods.Stocked[t] = held;
            goods.Exported[t] = exported;
        }

        industry.Exported = goods.Exported[(int)IndustryTier.Basic];
        industry.IntermediateExported = goods.Exported[(int)IndustryTier.Intermediate];
        industry.HighTechExported = goods.Exported[(int)IndustryTier.HighTech];

        // D3, D4: residents buy each tier, basic first, from the one selling limit; then tourists, from what is left.
        // What the tourists could not buy raises no demand.
        goods.CanSell = Math.Max(0, (long)Math.Floor((double)commercial.Jobs * Tuning.ItemsSoldPerWorker * commercial.Capacity / Percent));
        var limit = goods.CanSell;
        var sold = new long[Tiers.Length];
        foreach (var tier in Tiers)
        {
            var t = (int)tier;
            goods.Wanted[t] = (long)Math.Floor(Math.Max(0, people) * BoughtPerPerson(tier));
            sold[t] = Math.Max(0, Math.Min(stock[t], Math.Min(goods.Wanted[t], limit)));
            goods.Sold[t] = sold[t];
            stock[t] -= sold[t];
            limit -= sold[t];
        }

        var tourists = Math.Max(0, city.Tourism.Tourists);
        foreach (var tier in Tiers)
        {
            var t = (int)tier;
            var wanted = (long)Math.Floor(tourists * BoughtPerPerson(tier));
            var bought = Math.Max(0, Math.Min(stock[t], Math.Min(wanted, limit)));
            sold[t] += bought;
            stock[t] -= bought;
            limit -= bought;
        }

        foreach (var tier in Tiers)
        {
            commercial.SetStock(tier, (int)stock[(int)tier]);
            commercial.SetSold(tier, (int)Math.Min(sold[(int)tier], int.MaxValue));
        }

        return goods;
    }

    /// <summary>
    /// M11 for Commercial and the three industry tiers (spec 023 R3 to R5, spec 050 E1 to E3): each demand eases toward its
    /// target.
    /// </summary>
    private static void Demands(CityState city, long people, long employed, MonthGoods goods)
    {
        var industry = city.Industry;
        var commercial = city.Commercial;

        // E3: the export share of what the shops were offered, and the residents nobody could serve.
        var left = goods.Left.Sum();
        var exportedAll = goods.Exported.Sum();
        var exportShare = left > 0 ? Math.Min(Percent, Percent * exportedAll / left) : 0;
        var shoppers = goods.Wanted[(int)IndustryTier.Basic]
            + Tiers.Where(tier => tier != IndustryTier.Basic && goods.Stocked[(int)tier] > 0).Sum(tier => goods.Wanted[(int)tier]);
        var unservedShare = shoppers > goods.CanSell ? Percent * (shoppers - goods.CanSell) / shoppers : 0;
        commercial.Demand = Eased(commercial.Demand, Math.Max(exportShare, unservedShare));

        // E1: each tier's chain share, the need of the tier above and of the residents it missed.
        var chain = new double[Tiers.Length];
        foreach (var tier in Tiers)
        {
            var t = (int)tier;
            var input = t + 1 < Tiers.Length ? InputFor(goods.Potential[t + 1]) : 0;
            var need = goods.Wanted[t] + input;
            var unmet = Math.Max(0, input - goods.Used[t]);
            if (commercial.StockOf(tier) == 0 && goods.Exported[t] == 0)
            {
                unmet += Math.Max(0, goods.Wanted[t] - goods.Sold[t]);
            }

            chain[t] = need > 0 ? Percent * unmet / need : 0;
        }

        // E2: basic follows the unemployment as today; an upper tier needs the chain and educated people both.
        // Spec 059 C6, spec 061 B5 (D-184): the share of the adults who could work and have no job; patients off work keep
        // theirs.
        var adults = people - city.Population.Children;
        var unemployment = adults > 0 ? Percent * Unemployed(city) / adults : 0;
        industry.Demand = Eased(industry.Demand, Math.Max(unemployment, chain[(int)IndustryTier.Basic]));

        long advanced = Educated(city);
        long middle = Math.Max(0, city.Education.MiddleEducated);
        var officeJobs = (long)city.Offices.BuildingCount * Tuning.OfficeJobsPerBuilding;
        var highTechJobs = (long)industry.HighTechBuildingCount * Tuning.IndustryJobsPerBuilding;
        var intermediateJobs = (long)industry.IntermediateBuildingCount * Tuning.IndustryJobsPerBuilding;
        industry.HighTechDemand = Eased(
            industry.HighTechDemand,
            Math.Min(chain[(int)IndustryTier.HighTech], EducationShare(advanced - officeJobs, highTechJobs)));
        industry.IntermediateDemand = Eased(
            industry.IntermediateDemand,
            Math.Min(chain[(int)IndustryTier.Intermediate], EducationShare(middle + advanced - officeJobs - highTechJobs, intermediateJobs)));
    }

    /// <summary>Spec 050 E2: the share of the free educated people the tier's workshops cannot employ, 0 to 100; 0 when none are free.</summary>
    private static double EducationShare(long free, long jobs)
        => free > 0 ? Math.Clamp(Percent * (free - jobs) / free, 0, Percent) : 0;

    /// <summary>
    /// E, the month's utility (spec 035 D1, amended by D-114 and D-122). Negative counts count as 0. Returns the cost of
    /// the utility bought by itself (the cover), paid at M7 in expenses.
    /// </summary>
    private static double Utility(CityState city)
    {
        var utilities = city.Utilities;
        var plants = Math.Max(0, utilities.PlantCount);

        // D-122: a city with a plant is self-supplied for good.
        if (plants > 0)
        {
            utilities.SelfSupplied = true;
        }

        // Spec 040 F2: police stations are essential too; prisons count with the other buildings. Spec 041 F5: fire stations
        // are essential.
        var essentialNeed = Math.Max(0, city.Health.BuildingCount) * Tuning.UtilityPerHospital
            + Math.Max(0, city.Security.BuildingCount) * Tuning.UtilityPerStation
            + Math.Max(0, city.Emergency.BuildingCount) * Tuning.UtilityPerFireStation;
        var consumption = Math.Max(0, city.Housing.BuildingCount) * Tuning.UtilityPerHouse
            + Math.Max(0, city.Commercial.BuildingCount) * Tuning.UtilityPerShop
            + Workshops(city) * Tuning.UtilityPerWorkshop
            + essentialNeed
            + city.Telecom.TowerCount * Tuning.UtilityPerTower
            + Math.Max(0, city.Offices.BuildingCount) * Tuning.UtilityPerOffice
            + Math.Max(0, city.Security.PrisonCount) * Tuning.UtilityPerPrison
            + Math.Max(0, city.Education.BasicSchools) * Tuning.UtilityPerBasicSchool
            + Math.Max(0, city.Education.MiddleSchools) * Tuning.UtilityPerHighSchool
            + Math.Max(0, city.Education.AdvancedSchools) * Tuning.UtilityPerUniversity
            + Math.Max(0, city.Education.ResearchCentres) * Tuning.UtilityPerResearchCentre
            + city.Transport.BusStopCount * Tuning.UtilityPerBusStop
            + city.Transport.MetroStationCount * Tuning.UtilityPerMetroStation
            + city.Leisure.UtilityUse()
            + Math.Max(0, city.Environment.BuildingCount) * Tuning.UtilityPerCleaningStation
            + Math.Max(0, city.Tourism.BuildingCount) * Tuning.UtilityPerAttraction
            + Math.Max(0, city.Tourism.HotelCount) * Tuning.UtilityPerHotel;
        utilities.Consumption = consumption;
        utilities.Production = plants * Tuning.UtilityPlantOutput;
        utilities.Imported = utilities.Ordered;
        utilities.Ordered = 0;
        var available = Math.Max(0, utilities.Production + utilities.Imported);

        // Spec 036 B2, B3: stored utility is drawn by itself when short, after the orders and before the cover.
        var stored = utilities.Stored > 0 ? utilities.Stored : 0;
        utilities.Drawn = available < consumption ? Math.Min(stored, consumption - available) : 0;
        utilities.Stored -= utilities.Drawn;
        available += utilities.Drawn;

        // D-122: until the first plant, what is missing is bought by itself at the price of the moment.
        double coverCost = 0;
        if (!utilities.SelfSupplied && available < consumption)
        {
            var cover = consumption - available;
            utilities.Imported += cover;
            available = consumption;
            coverCost = cover * city.Economy.UtilityImportPrice;
        }

        if (available >= consumption)
        {
            var surplus = available - consumption;
            var sell = utilities.SurplusMode == SurplusMode.Sell;

            // Spec 036 B5: STORE keeps what fits in the free room (never below 0) and wastes the rest.
            var room = utilities.StorageCapacity - utilities.Stored;
            var kept = utilities.SurplusMode == SurplusMode.Store && room > 0 ? Math.Min(surplus, room) : 0;
            utilities.Stored += kept;
            utilities.Shortage = 0;
            utilities.Supply = Percent;
            utilities.EssentialSupply = Percent;
            utilities.Exported = sell ? surplus : 0;
            utilities.Wasted = sell ? 0 : surplus - kept;
        }
        else
        {
            // D-114: hospitals are served first; the rest share what is left.
            var others = consumption - essentialNeed;
            utilities.Shortage = consumption - available;
            utilities.EssentialSupply = available >= essentialNeed ? Percent : Percent * available / essentialNeed;
            utilities.Supply = others > 0 ? Percent * Math.Max(0, available - essentialNeed) / others : Percent;
            utilities.Exported = 0;
            utilities.Wasted = 0;
        }

        utilities.ExportRevenue = utilities.Exported * city.Economy.UtilityExportPrice;
        return coverCost;
    }

    /// <summary>
    /// R, transport (spec 045 C1): the grid is synced, covered_houses and coverage are worked out from it, and the bonus is
    /// then the signed term of spec 055 B2 (<see cref="ServiceTerm"/>).
    /// </summary>
    private static void Transport(CityState city)
    {
        city.Grid.Sync(city);
        city.Transport.Recount(city.Grid, city.Housing.BuildingCount);
        city.Transport.HappinessBonus = ServiceTerm(city, city.Needs.Transport, city.Needs.TransportMonths, Tuning.TransportMaxBonus, city.Transport.Coverage);
    }

    /// <summary>
    /// L, leisure (spec 046 C1): the grid is synced, covered_houses and coverage are worked out from it, and the bonus is
    /// then the signed term of spec 055 B2 (<see cref="ServiceTerm"/>).
    /// </summary>
    private static void Leisure(CityState city)
    {
        city.Grid.Sync(city);
        city.Leisure.Recount(city.Grid, city.Housing.BuildingCount);
        city.Leisure.HappinessBonus = ServiceTerm(city, city.Needs.Leisure, city.Needs.LeisureMonths, Tuning.LeisureMaxBonus, city.Leisure.Coverage);
    }

    /// <summary>
    /// V, visitors (spec 048 B1), in its five steps: day visitors, campaigns, attractions and beds, the bed cap, then money
    /// and crowding. Tourist counts stop at int.MaxValue instead of wrapping (A5).
    /// </summary>
    private static void Visitors(CityState city, long people)
    {
        var tourism = city.Tourism;
        people = Math.Max(0, people);

        // 1. Day visitors: this month's count and coverages, the last month step's crime (S has not run yet).
        var crimeCut = Math.Min(Tuning.OrganicCrimeMaxCut, Math.Max(0, CrimeIndex(city.Security.Crime) - Tuning.OrganicCrimeThreshold));
        var draw = Percent + Tuning.OrganicLeisureBonus * city.Leisure.Coverage / Percent
            + Tuning.OrganicTransportBonus * city.Transport.Coverage / Percent;
        long organic = WholeCount(people * Tuning.OrganicTouristsPerPerson * draw / Percent * (Percent - crimeCut) / Percent);

        // 2. Campaigns: those started since the last month step are charged; each running one brings its share of this
        // month, then has one month fewer, and those with none left end.
        tourism.CampaignSpending = tourism.PendingCampaignCost;
        tourism.PendingCampaignCost = 0;
        long paid = 0;
        foreach (var campaign in tourism.Campaigns)
        {
            var monthsLeft = Math.Clamp(campaign.MonthsLeft, 0, Tuning.CampaignMonths);
            paid += (long)Math.Max(0, campaign.TouristsPerMonth) * monthsLeft / Tuning.CampaignMonths;
            campaign.MonthsLeft--;
        }

        tourism.Campaigns.RemoveAll(campaign => campaign.MonthsLeft <= 0);
        paid = Math.Min(paid, int.MaxValue);

        // 3. Attractions, each judged on its own cell of the synced grid (one beyond the grid brings the plain number), and beds.
        var grid = city.Grid;
        grid.Sync(city);
        long draws = 0;
        var placed = 0;
        foreach (var cell in grid.CellsOf(BuildingType.Attraction))
        {
            placed++;
            var nearby = city.Leisure.AnyWithin(cell.X, cell.Z, Tuning.AttractionBonusReach)
                || city.Transport.AnyStopWithin(cell.X, cell.Z, Tuning.AttractionBonusReach);
            draws += nearby ? Tuning.TouristsPerAttractionNearby : Tuning.TouristsPerAttraction;
        }

        draws += Math.Max(0, (long)Math.Max(0, tourism.BuildingCount) - placed) * Tuning.TouristsPerAttraction;
        var capacity = double.IsNaN(tourism.Capacity) ? 0 : Math.Max(0, tourism.Capacity);
        long attraction = WholeCount(draws * capacity / Percent);
        long beds = WholeCount((double)Math.Max(0, tourism.HotelCount) * Tuning.BedsPerHotel * capacity / Percent);

        // 4. Day visitors need no bed; overnight tourists do.
        tourism.OrganicTourists = (int)organic;
        tourism.PaidTourists = (int)paid;
        tourism.AttractionTourists = (int)attraction;
        tourism.Beds = (int)beds;
        // Spec 051 B3: the world economy scales each group first, floored; then spec 049 B4: while tourism recovers from
        // an earthquake, day visitors and overnight tourists are cut separately.
        var tourismFactor = city.ForeignEvents.TourismFactor;
        var keptOrganic = KeptAfterEarthquake(city, WholeCount(organic * tourismFactor / Percent));
        var keptOvernight = KeptAfterEarthquake(city, WholeCount((paid + attraction) * tourismFactor / Percent));
        // Spec 052 (D-123): an outbreak keeps tourists away, then a festival draws more, each group floored.
        var outbreakKept = (Percent - Math.Clamp(city.InternalEvents.OutbreakTourismCut, 0, Percent)) / Percent;
        keptOrganic = WholeCount(keptOrganic * outbreakKept);
        keptOvernight = WholeCount(keptOvernight * outbreakKept);
        if (city.InternalEvents.Festival)
        {
            var festival = (Percent + Tuning.FestivalTourismBonus) / Percent;
            keptOrganic = WholeCount(keptOrganic * festival);
            keptOvernight = WholeCount(keptOvernight * festival);
        }

        if (city.NaturalEvents.TourismMonthsLeft > 0) city.NaturalEvents.TourismMonthsLeft--;
        tourism.PotentialTourists = (int)Math.Min(keptOrganic + keptOvernight, int.MaxValue);
        var tourists = Math.Min(keptOrganic + Math.Min(keptOvernight, beds), int.MaxValue);
        tourism.Tourists = (int)tourists;

        // 5. Money and crowding.
        tourism.Revenue = tourists * Tuning.SpendPerTourist;
        tourism.Crowding = people > 0 ? Percent * tourists / people : 0;
        tourism.HappinessPenalty = Math.Min(
            Tuning.CrowdingMaxPenalty,
            Math.Max(0, tourism.Crowding - Tuning.CrowdingThreshold) * Tuning.CrowdingPenaltyPerPoint);
    }

    /// <summary>A whole count of 0 or more, floored after rounding to 9 decimals (so a binary fraction's tail is not lost), at most int.MaxValue.</summary>
    private static long WholeCount(double value)
        => double.IsNaN(value) ? 0 : (long)Math.Clamp(Math.Floor(Math.Round(value, 9)), 0, int.MaxValue);

    /// <summary>
    /// N, environment (spec 047 B1): for air, then water, the month's emissions less what nature, the cleaning stations and
    /// (air only) the leisure places take out give a target from 0 to 100; pollution eases toward it like a demand. Then
    /// the sickness bonus is worked out from the new qualities.
    /// </summary>
    private static void Environment(CityState city, long people)
    {
        var environment = city.Environment;
        var workshops = Workshops(city) * city.Industry.Capacity / Percent;
        environment.AirEmissions = workshops * Tuning.AirPerWorkshop;
        environment.WaterEmissions = workshops * Tuning.WaterPerWorkshop + Math.Max(0, people) * Tuning.WaterPerPerson;
        environment.Cleaning = Math.Max(0, environment.BuildingCount) * Tuning.CleaningPerStation * environment.Capacity / Percent;
        environment.LeisureCleaning = city.Leisure.BuildingCount * Tuning.LeisureAirCleaning;

        environment.AirPollution = (int)Eased(
            environment.AirPollution,
            environment.AirEmissions - Tuning.NatureCleaning - environment.Cleaning - environment.LeisureCleaning);
        environment.WaterPollution = (int)Eased(
            environment.WaterPollution,
            environment.WaterEmissions - Tuning.NatureCleaning - environment.Cleaning);

        // Rounded to 9 decimals so a value like 1.02 prints as written, not with a binary fraction's tail.
        environment.SicknessBonus = Math.Round(
            (Percent - environment.AirQuality) * Tuning.SicknessPerAirPoint
                + (Percent - environment.WaterQuality) * Tuning.SicknessPerWaterPoint,
            9);
    }

    /// <summary>
    /// T, telecom (spec 037 C1): the grid is synced, covered_houses and coverage are worked out from it, and the bonus is
    /// then the signed term of spec 055 B2 (<see cref="ServiceTerm"/>).
    /// </summary>
    private static void Telecom(CityState city)
    {
        city.Grid.Sync(city);
        city.Telecom.Recount(city.Grid, city.Housing.BuildingCount);
        city.Telecom.HappinessBonus = ServiceTerm(city, city.Needs.Telecom, city.Needs.TelecomMonths, Tuning.TelecomMaxBonus, city.Telecom.Coverage);
    }

    /// <summary>
    /// Spec 055 B2: a service's happiness term, 0 before its need appears; once it has, the phase-in times weight x (s − (1 − s)),
    /// s = coverage / 100 x supply / 100 the share served: from −weight (nobody served) to +weight.
    /// </summary>
    private static double ServiceTerm(CityState city, bool needed, int months, double weight, double coverage)
    {
        if (!needed) return 0;
        var served = coverage / Percent * city.Utilities.Supply / Percent;
        return NeedsState.PhaseIn(needed, months) * weight * (served - (1 - served));
    }

    /// <summary>
    /// Spec 055 B3: happiness moves HappinessResponse of the way from its value before the step (clamped to 0 to 100, NaN
    /// read as 0) toward its target; a new value within HappinessSnap of the target, edge included, becomes the target.
    /// </summary>
    private static double EasedHappiness(double previous, double target)
    {
        var from = double.IsNaN(previous) ? 0 : Math.Clamp(previous, 0, Percent);
        var eased = from + (target - from) * Tuning.HappinessResponse;
        return Math.Round(Math.Abs(eased - target), 9) <= Tuning.HappinessSnap ? target : eased;
    }

    /// <summary>
    /// Spec 023 R5: a demand moves <see cref="Tuning.DemandResponse"/> of the way from its value before the step toward
    /// its target, at least 1 while they differ. Whole numbers from 0 to 100.
    /// </summary>
    private static double Eased(double previous, double target)
    {
        var goal = Whole(Math.Clamp(target, 0, Percent));
        var from = Whole(double.IsNaN(previous) ? 0 : Math.Clamp(previous, 0, Percent));
        var move = Whole((goal - from) * Tuning.DemandResponse);
        if (move == 0 && goal != from)
        {
            move = Math.Sign(goal - from);
        }

        return from + move;
    }

    /// <summary>Rounded to a whole number, halves away from zero; first to 9 decimals so a half that binary fractions miss by a hair still counts.</summary>
    private static double Whole(double value) => Math.Round(Math.Round(value, 9), MidpointRounding.AwayFromZero);

    /// <summary>M2, the health step of docs/modules.md section 4.6, in its order.</summary>
    private void Health(HealthState health, long people, double sicknessBonus, bool needed)
    {
        var queue = health.Queue;
        var inRooms = health.InRooms;

        // 1. Staff above the hospitals' jobs leave.
        var jobs = (long)health.BuildingCount * Tuning.StaffPerHospital;
        health.StaffCount = (int)Math.Max(0, Math.Min(health.StaffCount, jobs));

        // 2. No more patients than people: the back of the queue first, then the last admitted.
        var excess = queue.Count + (long)inRooms.Count - Math.Max(0, people);
        if (excess > 0)
        {
            var fromQueue = (int)Math.Min(excess, queue.Count);
            queue.RemoveRange(queue.Count - fromQueue, fromQueue);
            var fromRooms = (int)(excess - fromQueue);
            inRooms.RemoveRange(inRooms.Count - fromRooms, fromRooms);
        }

        // 3. Patients above the rooms go back to the front of the queue, in their order.
        var rooms = (int)Math.Clamp((long)health.BuildingCount * Tuning.RoomsPerHospital, 0, int.MaxValue);
        health.Rooms = rooms;
        if (inRooms.Count > rooms)
        {
            queue.InsertRange(0, inRooms.GetRange(rooms, inRooms.Count - rooms));
            inRooms.RemoveRange(rooms, inRooms.Count - rooms);
        }

        // 4. The demand is drawn every month, plus the pollution's bonus (spec 047 B2); then the care of each new patient,
        // in queue order. Spec 055 C1: before the health need the draw is still made, but demand is 0 and nobody falls ill.
        var drawn = _random.Next(Tuning.HealthDemandMin, Tuning.HealthDemandMax);
        var demand = needed ? Math.Round(drawn + sicknessBonus, 9) : 0;
        health.Demand = demand;
        var room = Math.Max(0, people - queue.Count - inRooms.Count);
        var ill = !needed ? 0
            : sicknessBonus == 0
            ? RoundHalfAwayFromZero(people * drawn, 100)
            : (long)Math.Min(Whole(people * demand / Percent), long.MaxValue);
        var newPatients = Math.Min(Math.Max(0, ill), room);
        for (long index = 0; index < newPatients; index++)
        {
            queue.Add(new Patient(_random.Next(Tuning.CareNeededMin, Tuning.CareNeededMax), 0));
        }

        // 5. Free rooms are filled from the front of the queue.
        var admitted = Math.Min(rooms - inRooms.Count, queue.Count);
        if (admitted > 0)
        {
            inRooms.AddRange(queue.GetRange(0, admitted));
            queue.RemoveRange(0, admitted);
        }

        // 6. Care points in admission order; the cured leave; leftovers are lost.
        // Spec 059 A4: the budget bonus raises the care points before the one floor.
        var rate = Math.Max(0, Math.Floor(Math.Round(
            ServiceBudget.Raised(health.StaffCount * health.Capacity / Percent * Tuning.CarePerStaff, health.BudgetBonus), 9)));
        health.TreatmentRate = rate;
        var points = rate;
        for (var index = 0; index < inRooms.Count && points > 0; index++)
        {
            var patient = inRooms[index];
            var given = Math.Min(patient.CareNeeded, points);
            points -= given;
            inRooms[index] = patient with { CareNeeded = (int)(patient.CareNeeded - given) };
        }

        inRooms.RemoveAll(patient => patient.CareNeeded <= 0);

        // 7. and 8. The queue waits one month more; its length and average wait.
        long waited = 0;
        for (var index = 0; index < queue.Count; index++)
        {
            var patient = queue[index] with { MonthsWaited = queue[index].MonthsWaited + 1 };
            queue[index] = patient;
            waited += patient.MonthsWaited;
        }

        health.UnattendedPatients = queue.Count;
        health.WaitingTime = queue.Count > 0 ? (double)waited / queue.Count : 0;
    }

    /// <summary>numerator / denominator rounded to the nearest whole number, halves away from zero (docs/modules.md 1.7).</summary>
    private static long RoundHalfAwayFromZero(long numerator, long denominator)
    {
        var quotient = Math.DivRem(Math.Abs(numerator), denominator, out var remainder);
        if (remainder + remainder >= denominator)
        {
            quotient++;
        }

        return numerator < 0 ? -quotient : quotient;
    }

    /// <summary>Spec 039 C1, spec 040 C1, spec 041 F3, spec 043 D1, spec 050: everyone with a job, office workers, workers of every industry tier, police officers, firefighters and teachers included.</summary>
    internal static long Employed(CityState city)
        => (long)city.Commercial.Jobs + city.Industry.TotalJobs() + city.Health.StaffCount + city.Offices.Jobs + city.Security.StaffCount
            + city.Emergency.StaffCount + city.Education.StaffCount;

    /// <summary>
    /// Spec 040 C1, spec 061 B1: count − children − prisoners − employed, never below 0. Children and prisoners count in
    /// the population but cannot work.
    /// </summary>
    internal static long Unemployed(CityState city)
        => Math.Max(0, (long)city.Population.Count - city.Population.Children - city.Security.Inmates.Count - Employed(city));

    /// <summary>A crime index as the rules read it: 0 to 100; NaN (only a host can set it) counts as 0.</summary>
    private static double CrimeIndex(double crime) => double.IsNaN(crime) ? 0 : Math.Clamp(crime, 0, Percent);

    /// <summary>
    /// S, security (spec 040 D), after M4: sentences, room in the prisons, arrests, then the crime index eases toward its
    /// target. <paramref name="crimeBefore"/> is the crime of the previous month step, already read as an index.
    /// </summary>
    private static void Security(CityState city, long places, double crimeBefore)
    {
        var security = city.Security;
        var inmates = security.Inmates;

        // 1. Sentences: one month less; those at 0 are released, in admission order.
        var prisonersBefore = inmates.Count;
        for (var index = 0; index < inmates.Count; index++)
        {
            inmates[index] = inmates[index] with { MonthsLeft = inmates[index].MonthsLeft - 1 };
        }

        var released = inmates.RemoveAll(prisoner => prisoner.MonthsLeft <= 0);
        Release(city, places, prisonersBefore, released);

        // 2. Room: the most recently admitted go while there are more prisoners than places.
        var room = security.PrisonPlaces;
        if (inmates.Count > room)
        {
            prisonersBefore = inmates.Count;
            var over = inmates.Count - Math.Max(0, room);
            inmates.RemoveRange(inmates.Count - over, over);
            Release(city, places, prisonersBefore, over);
        }

        long people = city.Population.Count;

        // Spec 044 B1, B4: the share of people at NONE or BASIC (prisoners included), at most 1, 1 with nobody.
        // Worked out once here, after released prisoners leave; the levels were matched to the count at item D.
        // Spec 061 C1: children commit no crime, so the share is of the adults.
        long children = city.Population.Children;
        var lowEducated = Math.Max(0, (long)city.Education.Uneducated + city.Education.BasicEducated - children);
        var adults = people - children;
        var lowEducationShare = adults > 0 ? Math.Clamp((double)lowEducated / adults, 0, 1) : 1;

        // 3. Arrests, from the low-educated unemployed only (spec 044 B2: the unemployed times the share).
        var patrol = security.CarsOnDuty * security.Capacity / Percent;
        // Spec 059 A4: the budget bonus raises the arrests before the one floor.
        var possible = (long)Math.Floor(Math.Round(
            ServiceBudget.Raised(patrol * Tuning.ArrestsPerCar, security.BudgetBonus) * crimeBefore / Percent, 9));
        var lowEducatedUnemployed = (long)Math.Floor(Math.Round(Math.Max(0, Unemployed(city)) * lowEducationShare, 9));
        var arrests = Math.Max(0, Math.Min(lowEducatedUnemployed, possible));

        // 4. Prison: the jailed serve a full sentence; the others are let go.
        var jailed = Math.Max(0, Math.Min(arrests, (long)room - inmates.Count));
        for (var index = 0L; index < jailed; index++)
        {
            inmates.Add(new Prisoner(Tuning.PrisonSentence));
        }

        security.Arrests = (int)arrests;
        security.LetGo = (int)(arrests - jailed);

        if (people <= 0)
        {
            // 7. No people, no crime target.
            security.Crime = Eased(crimeBefore, 0);
            return;
        }

        // Spec 055 D1: before the security need the target is 0; whatever crime there is eases back to it.
        if (!city.Needs.Security)
        {
            security.Crime = Eased(crimeBefore, 0);
            return;
        }

        // 5. Causes, with the jailed no longer unemployed. Spec 055 D2: only happiness below the resting point adds crime.
        var unemployedShare = Percent * Unemployed(city) / people;
        var raw = Math.Clamp(
            Tuning.CrimeUnemploymentWeight * unemployedShare
                + Tuning.CrimeUnhappinessWeight * Math.Max(0, Tuning.HappinessBase - city.Population.Happiness)
                + Math.Min(Tuning.CrimeSizeMax, people / Tuning.CrimePeoplePerPoint),
            0,
            Percent);

        // 6. Police: coverage of the patrols, less effect when the arrests are let go.
        var coverage = Math.Min(1, patrol * Tuning.PeoplePerCar / people);
        var jailShare = arrests == 0 ? 1 : (double)jailed / arrests;
        var police = Tuning.PoliceEffect * coverage * (Tuning.PoliceDeterrence + (1 - Tuning.PoliceDeterrence) * jailShare);

        // 7. and 8. The target, scaled by the low-educated share, and the index eases toward it.
        security.Crime = Eased(crimeBefore, raw * lowEducationShare * (1 - police));
    }

    /// <summary>
    /// Spec 040 D steps 1 and 2 (D-130): released prisoners go home while the houses have free places
    /// (places − (count − prisoners before the release)); the others leave the city.
    /// </summary>
    private static void Release(CityState city, long places, long prisonersBefore, long released)
    {
        if (released <= 0) return;
        var free = Math.Max(0, places - (city.Population.Count - prisonersBefore));
        var leaving = Math.Max(0, released - free);
        city.Population.Count = (int)Math.Max(0, city.Population.Count - leaving);
    }

    /// <summary>
    /// Spec 039 B1, spec 044 A1: the people who may work in offices, those with advanced education.
    /// </summary>
    private static long Educated(CityState city) => Math.Max(0, city.Education.AdvancedEducated);

    /// <summary>Spec 043 A2, D-128: the levels newcomers take, one by one, counted since launch.</summary>
    private static readonly EducationLevel[] ArrivalCycle =
    [
        EducationLevel.None, EducationLevel.Basic, EducationLevel.None, EducationLevel.Middle, EducationLevel.None,
        EducationLevel.Basic, EducationLevel.None, EducationLevel.Advanced, EducationLevel.None, EducationLevel.Basic,
    ];

    /// <summary>Spec 043: the four levels, lowest first.</summary>
    private static readonly EducationLevel[] Levels = Enum.GetValues<EducationLevel>();

    /// <summary>Spec 043: the levels schools teach, lowest first.</summary>
    private static readonly EducationLevel[] TaughtLevels = Levels[1..];

    /// <summary>Spec 043 C: months a course of that level takes.</summary>
    private static int StudyMonths(EducationLevel level) => level switch
    {
        EducationLevel.Basic => Tuning.BasicStudyMonths,
        EducationLevel.Middle => Tuning.MiddleStudyMonths,
        _ => Tuning.AdvancedStudyMonths,
    };

    /// <summary>
    /// D, learning (spec 043 C), in its six steps. <paramref name="arrivals"/> is the people who arrived at this month's M1.
    /// The grid is brought up to date first, so the seats count the houses as they are now (B3).
    /// </summary>
    private static void Education(CityState city, long arrivals)
    {
        var education = city.Education;
        city.Grid.Sync(city);
        long count = Math.Max(0, city.Population.Count);
        long children = city.Population.Children;

        // 1. People. Negative host values count as 0.
        var people = Levels.Select(level => (long)Math.Max(0, education.PeopleAt(level))).ToArray();
        var total = people.Sum();
        if (count > total)
        {
            var difference = count - total;
            var cycled = Math.Min(arrivals, difference);
            var start = (int)(((long)education.ArrivalCount % ArrivalCycle.Length + ArrivalCycle.Length) % ArrivalCycle.Length);
            var rounds = cycled / ArrivalCycle.Length;
            foreach (var level in ArrivalCycle)
            {
                people[(int)level] += rounds;
            }

            for (var i = 0; i < cycled % ArrivalCycle.Length; i++)
            {
                people[(int)ArrivalCycle[(start + i) % ArrivalCycle.Length]]++;
            }

            people[(int)EducationLevel.None] += difference - cycled;
            education.ArrivalCount = (int)Math.Min(int.MaxValue, Math.Max(0, (long)education.ArrivalCount) + cycled);
        }
        else if (count < total)
        {
            // In proportion, floored; the rest one at a time from each level in turn, lowest first, skipping empty ones.
            var leaving = total - count;
            var left = 0L;
            var shares = people.Select(atLevel => (long)((Int128)leaving * atLevel / total)).ToArray();
            for (var i = 0; i < people.Length; i++)
            {
                people[i] -= shares[i];
                left += shares[i];
            }

            for (var i = 0; left < leaving; i = (i + 1) % people.Length)
            {
                if (people[i] <= 0) continue;
                people[i]--;
                left++;
            }
        }

        foreach (var level in Levels)
        {
            education.SetPeopleAt(level, (int)people[(int)level]);
        }

        // 2. Teachers above their schools' jobs leave.
        foreach (var level in TaughtLevels)
        {
            var jobs = (long)Math.Max(0, education.SchoolsOf(level)) * Tuning.TeachersPerSchool;
            education.SetTeachers(level, (int)Math.Max(0, Math.Min(education.TeachersOf(level), jobs)));
        }

        // 3. Drop-outs: students above the seats or above the people of the level below, most recently enrolled first.
        var seats = TaughtLevels.ToDictionary(level => level, education.Seats);
        foreach (var level in TaughtLevels)
        {
            var students = education.StudentsOf(level);
            var room = Math.Min(seats[level], Below(people, children, level));
            if (students.Count > room)
            {
                var room0 = (int)Math.Max(0, room);
                students.RemoveRange(room0, students.Count - room0);
            }
        }

        // 4. Progress: the first floor(students x capacity / 100) in enrolment order; those at 0 move up a level.
        var capacity = double.IsNaN(education.Capacity) ? 0 : Math.Clamp(education.Capacity, 0, Percent);
        var graduates = 0L;
        foreach (var level in TaughtLevels)
        {
            var students = education.StudentsOf(level);
            var progressing = (int)Math.Floor(students.Count * capacity / Percent);
            var graduated = 0;
            for (var i = 0; i < progressing; i++)
            {
                students[i] = students[i] with { MonthsLeft = students[i].MonthsLeft - 1 };
            }

            for (var i = progressing - 1; i >= 0; i--)
            {
                if (students[i].MonthsLeft > 0) continue;
                students.RemoveAt(i);
                graduated++;
            }

            people[(int)level - 1] -= graduated;
            people[(int)level] += graduated;
            graduates += graduated;
        }

        education.Graduates = (int)graduates;

        // 5. Enrolment, lowest level first: free seats fill from the people of the level below not yet studying for it.
        foreach (var level in TaughtLevels)
        {
            var students = education.StudentsOf(level);
            var joining = Math.Min(seats[level] - students.Count, Below(people, children, level) - students.Count);
            for (var i = 0L; i < joining; i++)
            {
                students.Add(new Student(StudyMonths(level)));
            }
        }

        foreach (var level in Levels)
        {
            education.SetPeopleAt(level, (int)people[(int)level]);
        }

        // 6. The city's education level.
        education.EducationLevelIndex = count > 0
            ? Percent * Levels.Sum(level => (long)level * people[(int)level]) / ((Levels.Length - 1) * (double)count)
            : 0;
    }

    /// <summary>
    /// Item D: the people of the level below <paramref name="level"/> who may study for it. Spec 061 A2, D1: children are
    /// counted at the lowest levels (NONE first, then BASIC) and study only at basic schools, so a high school fills from
    /// the adults at BASIC only.
    /// </summary>
    private static long Below(long[] people, long children, EducationLevel level)
    {
        var below = people[(int)level - 1];
        if (level != EducationLevel.Middle)
        {
            return below;
        }

        var childrenNone = Math.Min(children, Math.Max(0, people[(int)EducationLevel.None]));
        var childrenBasic = Math.Max(0, Math.Min(children - childrenNone, below));
        return below - childrenBasic;
    }

    /// <summary>M4, as docs/modules.md section 7 gives it, in the five steps of spec 039 C4, with the tiers of spec 050 B.</summary>
    private static void Jobs(CityState city, long people)
    {
        var industry = city.Industry;
        var commercialPositions = (long)city.Commercial.BuildingCount * Tuning.CommercialJobsPerBuilding;
        var educated = Educated(city);
        long middle = Math.Max(0, city.Education.MiddleEducated);
        var officePositions = Math.Max(0, Math.Min((long)city.Offices.BuildingCount * Tuning.OfficeJobsPerBuilding, educated));

        // 0. (spec 040 C2) No more prisoners than people: the most recently admitted go.
        var inmates = city.Security.Inmates;
        var extraPrisoners = inmates.Count - Math.Max(0, people);
        if (extraPrisoners > 0)
        {
            inmates.RemoveRange((int)(inmates.Count - extraPrisoners), (int)extraPrisoners);
        }

        // 1. Jobs above the positions are let go; office jobs also above the educated people; officers above the stations'
        // jobs. Spec 050 B1: high-tech jobs above the advanced people offices leave, intermediate jobs above the middle and
        // advanced people offices and high-tech leave.
        var officerPositions = Math.Max(0, (long)city.Security.BuildingCount * Tuning.CarsPerStation * Tuning.OfficersPerCar);
        city.Security.StaffCount = (int)Math.Max(0, Math.Min(city.Security.StaffCount, officerPositions));
        var firefighterPositions = Math.Max(0, (long)city.Emergency.BuildingCount * Tuning.TrucksPerStation * Tuning.FirefightersPerTruck);
        city.Emergency.StaffCount = (int)Math.Max(0, Math.Min(city.Emergency.StaffCount, firefighterPositions));
        city.Commercial.Jobs = (int)Math.Min(city.Commercial.Jobs, commercialPositions);
        foreach (var tier in Tiers)
        {
            industry.SetJobs(tier, (int)Math.Min(industry.JobsOf(tier), TierPositions(industry, tier)));
        }

        city.Offices.Jobs = (int)Math.Max(0, Math.Min(city.Offices.Jobs, officePositions));
        industry.HighTechJobs = (int)Math.Max(0, Math.Min(industry.HighTechJobs, educated - city.Offices.Jobs));
        industry.IntermediateJobs = (int)Math.Max(0, Math.Min(industry.IntermediateJobs, middle + educated - city.Offices.Jobs - industry.HighTechJobs));

        // 2. More workers than people free to work (prisoners cannot): commercial first, then industry (basic, intermediate,
        // high-tech), then health staff, then officers, then firefighters (spec 041 F3), then teachers, basic to advanced
        // (spec 043 D2), then offices last.
        // Spec 061 B2: children cannot work either.
        var excess = Employed(city) - (people - city.Population.Children - inmates.Count);
        if (excess > 0)
        {
            city.Commercial.Jobs = LetGo(city.Commercial.Jobs, ref excess);
            foreach (var tier in Tiers)
            {
                industry.SetJobs(tier, LetGo(industry.JobsOf(tier), ref excess));
            }

            city.Health.StaffCount = LetGo(city.Health.StaffCount, ref excess);
            city.Security.StaffCount = LetGo(city.Security.StaffCount, ref excess);
            city.Emergency.StaffCount = LetGo(city.Emergency.StaffCount, ref excess);
            city.Education.BasicTeachers = LetGo(city.Education.BasicTeachers, ref excess);
            city.Education.MiddleTeachers = LetGo(city.Education.MiddleTeachers, ref excess);
            city.Education.AdvancedTeachers = LetGo(city.Education.AdvancedTeachers, ref excess);
            city.Offices.Jobs = LetGo(city.Offices.Jobs, ref excess);
        }

        // 3. Offices hire first, then high-tech, then intermediate (D-089, spec 050 B3), each from its pool of educated
        // people: from the unemployed, then from the shops, then from the basic workshops (D-125).
        var unemployed = Unemployed(city);
        var officeHires = Hire(
            city, ref unemployed,
            Math.Min(officePositions - city.Offices.Jobs, Math.Max(0, (long)city.Offices.BuildingCount) * Tuning.OfficeHiresPerBuilding),
            educated - city.Offices.Jobs - industry.HighTechJobs);
        city.Offices.Jobs += (int)officeHires;

        industry.HighTechJobs += (int)Hire(
            city, ref unemployed,
            TierHires(industry, IndustryTier.HighTech),
            educated - city.Offices.Jobs - industry.HighTechJobs);
        industry.IntermediateJobs += (int)Hire(
            city, ref unemployed,
            TierHires(industry, IndustryTier.Intermediate),
            middle + educated - city.Offices.Jobs - industry.HighTechJobs - industry.IntermediateJobs);

        // 4. and 5. Basic workshops hire, then commercial, from the unemployed left.
        var industryHired = Math.Max(0, Math.Min(TierHires(industry, IndustryTier.Basic), unemployed));
        industry.Jobs += (int)industryHired;
        unemployed -= industryHired;

        var commercialHires = Math.Min(commercialPositions - city.Commercial.Jobs, (long)city.Commercial.BuildingCount * Tuning.CommercialHiresPerBuilding);
        city.Commercial.Jobs += (int)Math.Max(0, Math.Min(commercialHires, unemployed));
    }

    /// <summary>Spec 050 B1: the jobs of a tier's workshops, IndustryJobsPerBuilding each.</summary>
    private static long TierPositions(IndustryState industry, IndustryTier tier)
        => Math.Max(0, (long)industry.BuildingsOf(tier) * Tuning.IndustryJobsPerBuilding);

    /// <summary>Spec 050 B3: the most a tier hires this month, its free positions and IndustryHiresPerBuilding per workshop.</summary>
    private static long TierHires(IndustryState industry, IndustryTier tier)
        => Math.Min(
            TierPositions(industry, tier) - industry.JobsOf(tier),
            Math.Max(0, (long)industry.BuildingsOf(tier)) * Tuning.IndustryHiresPerBuilding);

    /// <summary>
    /// D-125: an employer of educated people hires min(<paramref name="most"/>, <paramref name="pool"/>, unemployed + shop
    /// workers + basic workers), never below 0, taking them from the unemployed first, then from the shops, then from the
    /// basic workshops. Returns the hires; the caller adds them to its jobs.
    /// </summary>
    private static long Hire(CityState city, ref long unemployed, long most, long pool)
    {
        var hires = Math.Max(0, Math.Min(Math.Min(most, pool), unemployed + city.Commercial.Jobs + city.Industry.Jobs));
        if (hires == 0)
        {
            return 0;
        }

        var fromUnemployed = Math.Min(hires, unemployed);
        unemployed -= fromUnemployed;
        var rest = hires - fromUnemployed;
        city.Commercial.Jobs = LetGo(city.Commercial.Jobs, ref rest);
        city.Industry.Jobs = LetGo(city.Industry.Jobs, ref rest);
        return hires;
    }

    private static int LetGo(int workers, ref long excess)
    {
        var gone = Math.Min(workers, excess);
        excess -= gone;
        return (int)(workers - gone);
    }
}
