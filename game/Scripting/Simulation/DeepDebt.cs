using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Simulation;

/// <summary>
/// Spec 068 A6: the words the player sees about deep debt, so the Godot side writes no number of its own. Stubs written by
/// the qa-agent at RED.
/// </summary>
public static class DeepDebt
{
    /// <summary>
    /// Null when the city has failed, or DebtMonths is 0 or less, or DebtMonths is DebtFailMonths or more; otherwise
    /// <c>Deep debt: the city fails in N months</c> (N = DebtFailMonths - DebtMonths), <c>... in 1 month</c> when N is 1.
    /// </summary>
    public static string? WarningText(EconomyState economy) => throw new NotImplementedException();

    /// <summary>
    /// Two lines joined by one line feed: <c>The budget ended below L for M months in a row.</c> and
    /// <c>The city failed in D with a budget of B.</c> (L, B as CityHistory.ValueText writes them; D as the clock writes a month).
    /// </summary>
    public static string FailureText(EconomyState economy, int year, int month) => throw new NotImplementedException();
}
