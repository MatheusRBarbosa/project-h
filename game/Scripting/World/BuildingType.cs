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
}
