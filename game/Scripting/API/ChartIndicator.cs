namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 054 A: one indicator of the Charts window, its group, its label and its key (how the player's code reads it).
/// Contract of spec 054, written by the qa-agent at RED.
/// </summary>
public readonly record struct ChartIndicator(string Group, string Label, string Key);
