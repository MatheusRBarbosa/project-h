namespace ProjectH.Scripting.API;

/// <summary>Spec 035 B1: what happens to utility left over at the month step, in the order of the script enum SurplusMode.</summary>
public enum SurplusMode
{
    Waste,
    Sell,

    /// <summary>Spec 036 A4: left-over utility is kept in storage as far as it fits. Contract written by the qa-agent at RED.</summary>
    Store,
}
