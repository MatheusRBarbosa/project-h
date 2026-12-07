namespace ProjectH.Scripting.World;

/// <summary>Spec 026 G3: one type per building module, in module order.</summary>
public enum BuildingType
{
    Housing,
    Commercial,
    Industry,
    Health,

    /// <summary>Spec 035 E1: the utility plant, placed after hospitals.</summary>
    UtilityPlant,

    /// <summary>Spec 037 A4: a telecom tower, on the cell the code or Telecom.expand() chose.</summary>
    TelecomTower,

    /// <summary>Spec 039 F1: an office building, placed after utility plants. Contract written by the qa-agent at RED.</summary>
    Office,
}
