namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 047: the quality of the city's air and ground water (A2, A3) and its cleaning stations. The month step (item N,
/// M0) sets the emissions, cleaning, capacity and sickness bonus; the script methods of the Environment module change the
/// station count; the host may set the count and the pollution. new CityState(): no station, 0 pollution, every value 0.
/// Contract written by the qa-agent at RED: plain values where the spec's Contract names a value, stubs where a rule lives.
/// </summary>
public sealed class EnvironmentState
{
    /// <summary>Cleaning stations (building_count).</summary>
    public int BuildingCount { get; set; }

    /// <summary>A2: air pollution, a whole number from 0 (clean) to 100.</summary>
    public int AirPollution { get; set; }

    /// <summary>A2: water pollution, a whole number from 0 (clean) to 100.</summary>
    public int WaterPollution { get; set; }

    /// <summary>A2: 100 - air pollution (air_quality).</summary>
    public int AirQuality => throw new NotImplementedException();

    /// <summary>A2: 100 - water pollution (water_quality).</summary>
    public int WaterQuality => throw new NotImplementedException();

    /// <summary>A3: air pollution the city made this month (air_emissions).</summary>
    public double AirEmissions { get; set; }

    /// <summary>A3: water pollution the city made this month (water_emissions).</summary>
    public double WaterEmissions { get; set; }

    /// <summary>A3: points the cleaning stations took out this month, from the air and from the water alike (cleaning).</summary>
    public double Cleaning { get; set; }

    /// <summary>A3, D-121: points the leisure places took out of the air this month (leisure_cleaning).</summary>
    public double LeisureCleaning { get; set; }

    /// <summary>A3, B3: how hard the stations work, Capacity x Utilities.supply / 100 (capacity).</summary>
    public double Capacity { get; set; }

    /// <summary>A3: percentage points added to Health.demand this month (sickness_bonus).</summary>
    public double SicknessBonus { get; set; }
}
