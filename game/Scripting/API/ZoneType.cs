namespace ProjectH.Scripting.API;

/// <summary>Spec 033 B1: the building types a district can allow, in the order of the script enum ZoneType.</summary>
public enum ZoneType
{
    Housing,
    Commercial,
    Industry,

    /// <summary>Spec 039 E2: office buildings. Contract written by the qa-agent at RED.</summary>
    Office,
}
