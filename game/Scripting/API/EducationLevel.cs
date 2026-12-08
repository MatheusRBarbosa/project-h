namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 043 A1: the four education levels, lowest first. Scripts see them as the built-in enum EducationLevel (NONE, BASIC,
/// MIDDLE, ADVANCED). Contract written by the qa-agent at RED.
/// </summary>
public enum EducationLevel
{
    None,
    Basic,
    Middle,
    Advanced,
}
