using UnityEngine;

// =============================================================
// AbilityInfo
// PURPOSE: Display names and colours for every ability, so the HUD,
//          and the Controls screen all show the same words.
// ATTACH TO: nothing. Static helper class.
// =============================================================
public static class AbilityInfo
{
    /// <summary>A pool of abilities (kept for future modes; not used by the current design).</summary>
    public static readonly AbilityType[] EndlessOrbPool =
    {
        AbilityType.LaserEyes,
        AbilityType.ClusterBomb,
        AbilityType.HunterDrones,
        AbilityType.Wingman,
        AbilityType.Shield,
        AbilityType.Magnet,
        AbilityType.HomingMissiles
    };

    public static string Name(AbilityType type)
    {
        switch (type)
        {
            case AbilityType.LaserEyes: return "Laser Eyes";
            case AbilityType.ClusterBomb: return "Cluster Bomb";
            case AbilityType.HunterDrones: return "Hunter Drones";
            case AbilityType.Wingman: return "Wingman Bot";
            case AbilityType.Shield: return "Shield";
            case AbilityType.Magnet: return "Crystal Magnet";
            case AbilityType.HomingMissiles: return "Homing Missiles";
            case AbilityType.Mines: return "Mines";
            case AbilityType.Overdrive: return "Overdrive";
            default: return "Empty";
        }
    }

    /// <summary>Ability Magenta #E056FD for attacks, Fuel Mint for defence, Crystal Gold for the magnet.</summary>
    public static Color Tint(AbilityType type)
    {
        switch (type)
        {
            case AbilityType.Shield: return new Color32(0x2E, 0xD4, 0x7A, 0xFF);
            case AbilityType.Magnet: return new Color32(0xFF, 0xD9, 0x5A, 0xFF);
            case AbilityType.None: return new Color32(0xA9, 0xB4, 0xD0, 0x66);
            default: return new Color32(0xE0, 0x56, 0xFD, 0xFF);
        }
    }
}
