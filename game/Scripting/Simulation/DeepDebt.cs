using System.Globalization;
using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Simulation;

/// <summary>
/// Spec 068 A6: the words the player sees about deep debt, so the Godot side writes no number of its own.
/// </summary>
public static class DeepDebt
{
    /// <summary>
    /// Null when the city has failed, or DebtMonths is 0 or less, or DebtMonths is DebtFailMonths or more; otherwise
    /// <c>Deep debt: the city fails in N months</c> (N = DebtFailMonths - DebtMonths), <c>... in 1 month</c> when N is 1.
    /// </summary>
    public static string? WarningText(EconomyState economy)
    {
        ArgumentNullException.ThrowIfNull(economy);
        if (economy.Failed || economy.DebtMonths <= 0 || economy.DebtMonths >= Tuning.DebtFailMonths)
        {
            return null;
        }

        var left = Tuning.DebtFailMonths - economy.DebtMonths;
        return "Deep debt: the city fails in " + left.ToString(CultureInfo.InvariantCulture) + (left == 1 ? " month" : " months");
    }

    /// <summary>
    /// Two lines joined by one line feed: <c>The budget ended below L for M months in a row.</c> and
    /// <c>The city failed in D with a budget of B.</c> (L, B as CityHistory.ValueText writes them; D as the clock writes a month).
    /// </summary>
    public static string FailureText(EconomyState economy, int year, int month)
    {
        ArgumentNullException.ThrowIfNull(economy);
        return "The budget ended below " + CityHistory.ValueText(Tuning.DebtLimit) + " for "
            + Tuning.DebtFailMonths.ToString(CultureInfo.InvariantCulture) + " months in a row.\n"
            + "The city failed in " + GameClock.MonthText(year, month) + " with a budget of "
            + CityHistory.ValueText(economy.Budget) + ".";
    }
}
