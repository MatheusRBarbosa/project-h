namespace ProjectH.Scripting;

/// <summary>
/// Options of a run. Contract of spec 001; <see cref="City"/> added by spec 006: the city the run reads and changes
/// (null: a fresh all-zero city, thrown away afterwards).
/// </summary>
public sealed record ScriptOptions(int MaxSteps = 1_000_000, API.CityState? City = null);
