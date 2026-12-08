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

    /// <summary>Spec 040 G1: a police station, placed after offices. Contract written by the qa-agent at RED.</summary>
    PoliceStation,

    /// <summary>Spec 040 G1: a prison, on one of the 8 cells around a police station (D-116). Contract written by the qa-agent at RED.</summary>
    Prison,

    /// <summary>Spec 041 G1: a fire station, placed after prisons, on the first free cell (districts ignored). Contract written by the qa-agent at RED.</summary>
    FireStation,

    /// <summary>Spec 043 E1: a school (teaches BASIC), after fire stations, on the first free cell (districts ignored). Contract written by the qa-agent at RED.</summary>
    School,

    /// <summary>Spec 043 E1: a high school (teaches MIDDLE), after schools. Contract written by the qa-agent at RED.</summary>
    HighSchool,

    /// <summary>Spec 043 E1: a university (teaches ADVANCED), after high schools. Contract written by the qa-agent at RED.</summary>
    University,

    /// <summary>Spec 046 A1: a park, on the cell the code or Leisure.expand chose. Contract written by the qa-agent at RED.</summary>
    Park,

    /// <summary>Spec 046 A1: a sports court, on its chosen cell. Contract written by the qa-agent at RED.</summary>
    SportsCourt,

    /// <summary>Spec 046 A1: a plaza, on its chosen cell. Contract written by the qa-agent at RED.</summary>
    Plaza,

    /// <summary>Spec 047 C1: a cleaning station, after universities, on the first free cell (districts ignored). Contract written by the qa-agent at RED.</summary>
    CleaningStation,

    /// <summary>Spec 048 C1: an attraction, after cleaning stations, on the first free cell (districts ignored). Contract written by the qa-agent at RED.</summary>
    Attraction,

    /// <summary>Spec 048 C1: a hotel, after attractions, on the first free cell (districts ignored). Contract written by the qa-agent at RED.</summary>
    Hotel,
}
