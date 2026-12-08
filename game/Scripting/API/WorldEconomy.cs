namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 051 A2: the phase of the world economy. The built-in enum WorldEconomy (BOOM, NORMAL, RECESSION) shows it to
/// scripts. GDScript passes the integer value, so the order stays Boom 0, Normal 1, Recession 2 (Contract). Contract
/// written by the qa-agent at RED.
/// </summary>
public enum WorldEconomy
{
    Boom,
    Normal,
    Recession,
}
