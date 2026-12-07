namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 039: the city's office buildings. Plain values the host sets and reads; the script methods of the Offices module
/// and the month step (M0, M4, M7, M11) change them. new CityState(): every value 0.
/// Contract written by the qa-agent at RED: plain values only (no rule lives here), as the spec's Contract states them
/// ("getters and setters for the host").
/// </summary>
public sealed class OfficesState
{
    public double Demand { get; set; }

    public double Capacity { get; set; }

    public int BuildingCount { get; set; }

    public int Jobs { get; set; }

    public double Revenue { get; set; }
}
