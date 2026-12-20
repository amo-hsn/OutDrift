using UnityEngine;

// =============================================================
// ShipData
// PURPOSE: The stats and abilities of the Versus ship, so it can be balanced
//          without editing code. Both players use the same asset (same power).
// CREATE: Project window > Create > OutDrift > Ship Data.
//         Asset: Duel Ship (in Data/Ships).
// USED BY: DuelManager (applies the stats to both ships) and DuelHUD (ability names).
// =============================================================
[CreateAssetMenu(fileName = "Ship", menuName = "OutDrift/Ship Data")]
public class ShipData : ScriptableObject
{
    [Header("Identity")]
    public string shipName = "Duel Ship";
    public string role = "Balanced";
    [TextArea] public string description = "";
    [Tooltip("Reference model (from Models/Ships). The arena ships come from their own prefabs.")]
    public GameObject modelPrefab;

    [Header("Stats")]
    [Min(1f)] public float maxHull = 100f;
    [Min(1f)] public float moveSpeed = 18f;
    [Min(0.1f)] public float fireRate = 5f;
    [Min(0f)] public float shotDamage = 4f;

    [Header("Abilities (bought with energy)")]
    public AbilityType ability1 = AbilityType.HomingMissiles;
    [Min(0)] public int ability1Cost = 30;
    public AbilityType ability2 = AbilityType.Shield;
    [Min(0)] public int ability2Cost = 60;
    public AbilityType ultimate = AbilityType.LaserEyes;
    [Min(0)] public int ultimateCost = 100;

    // Reference maximums for stat bars (kept for a future ship-select screen).
    public const float HullForBars = 130f;
    public const float SpeedForBars = 23f;
    public const float PowerForBars = 25f;   // fire rate x damage

    public float Power => fireRate * shotDamage;
}
