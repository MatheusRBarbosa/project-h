using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.API;

/// <summary>Spec 059 A3, A4: the budget bonus of a service and the multiplier it gives.</summary>
internal static class ServiceBudget
{
    private const double Percent = 100;

    /// <summary>
    /// min(BudgetBonusMax, BudgetBonusPerStep x floor(round(budget / buildings / BudgetStep, 9))); 0 with no building or a
    /// budget that is not a finite number of 0 or more.
    /// </summary>
    internal static double Bonus(double budget, long buildings)
    {
        if (buildings <= 0 || !double.IsFinite(budget) || budget < 0)
        {
            return 0;
        }

        var steps = Math.Floor(Math.Round(budget / buildings / Tuning.BudgetStep, 9));
        return Math.Min(Tuning.BudgetBonusMax, Tuning.BudgetBonusPerStep * steps);
    }

    /// <summary>value x (100 + bonus) / 100: care points, arrests and seats (A4).</summary>
    internal static double Raised(double value, double bonus) => value * (Percent + bonus) / Percent;

    /// <summary>time x 100 / (100 + bonus): a fire truck's trip (A4).</summary>
    internal static double Shortened(double time, double bonus) => time * Percent / (Percent + bonus);
}
