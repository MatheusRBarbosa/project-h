namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 050 A1: the three kinds of workshop, lowest first. Scripts see them as the built-in enum IndustryTier (BASIC,
/// INTERMEDIATE, HIGH_TECH). Each upper tier makes its goods from the goods of the tier below (C).
/// </summary>
public enum IndustryTier
{
    Basic,
    Intermediate,
    HighTech,
}
