using System;
using UnityEngine;

// =============================================================
// Pickup
// PURPOSE: One script for every collectable: Crystal (worth 1), Crystal
//          Cluster (worth 5), Repair Kit and the five power-ups (Shield,
//          Laser, Power Shot, Fire Rate, Spread). It spins and bobs and applies
//          its effect when a player ship touches it. Crystals are counted by
//          GameManager (Endless) or turned into energy by EnergyMeter (Versus).
// ATTACH TO: Crystal, Crystal Cluster, Repair Kit, Power Shield, Power Laser,
//            Power Shot, Power Fire Rate and Power Spread prefabs
//            (Prefabs/Pickups). Versus uses the same Crystal prefab.
// NEEDS: a Collider with Is Trigger ON on this object.
//        A Rigidbody (Is Kinematic ON) so triggers fire reliably.
//        CourseMover too in Endless Run.
// LAYER: Pickup.
// =============================================================
public class Pickup : MonoBehaviour
{
    /// <summary>Raised when any pickup is collected: (pickup, ship that collected it).</summary>
    public static event Action<Pickup, GameObject> AnyCollected;

    [SerializeField] private PickupType type = PickupType.Crystal;
    [Tooltip("Crystals: count. Repair: health points. Power-ups: not used.")]
    [SerializeField] private int amount = 1;
    [SerializeField] private Sfx collectSound = Sfx.CrystalPickup;
    [SerializeField] private GameObject collectEffectPrefab;

    [Header("Motion")]
    [Tooltip("The child that spins and bobs (so the root can move with the course).")]
    [SerializeField] private Transform visual;
    [SerializeField] private float spinSpeed = 90f;
    [SerializeField] private float bobHeight = 0.3f;
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float magnetPullSpeed = 45f;

    public PickupType Type => type;
    public int Amount => amount;

    private Vector3 visualStart;
    private float bobOffset;
    private bool collected;

    void Awake()
    {
        if (visual != null) visualStart = visual.localPosition;
    }

    void OnEnable()
    {
        collected = false;
        bobOffset = UnityEngine.Random.Range(0f, 10f);
    }

    void Update()
    {
        if (visual != null)
        {
            visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
            visual.localPosition = visualStart + Vector3.up * Mathf.Sin((Time.time + bobOffset) * bobSpeed) * bobHeight;
        }

        Transform magnet = AbilityEffects.MagnetTarget;
        if (magnet != null)
        {
            Vector3 to = magnet.position - transform.position;
            if (to.magnitude < AbilityEffects.MagnetRadius)
                transform.position += to.normalized * magnetPullSpeed * Time.deltaTime;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected) return;
        Health ship = other.GetComponentInParent<Health>();
        if (ship == null || ship.IsDead || (ship.Team != Team.Player1 && ship.Team != Team.Player2)) return;

        if (!Apply(ship.gameObject)) return;   // e.g. both ability slots full: leave it
        collected = true;

        AudioManager.Play(collectSound);
        if (collectEffectPrefab != null) ObjectPool.Get(collectEffectPrefab, transform.position, Quaternion.identity);
        AnyCollected?.Invoke(this, ship.gameObject);
        ObjectPool.Release(gameObject);
    }

    bool Apply(GameObject ship)
    {
        WeaponSystem weapon = ship.GetComponent<WeaponSystem>();
        AbilityEffects effects = ship.GetComponent<AbilityEffects>();
        switch (type)
        {
            case PickupType.Repair:
                Health health = ship.GetComponent<Health>();
                if (health != null) health.Heal(amount);
                Announce("HEALTH +" + amount);
                return true;
            case PickupType.Shield:
                if (effects != null) effects.Activate(AbilityType.Shield);
                Announce("SHIELD");
                return true;
            case PickupType.Laser:
                if (effects != null) effects.Activate(AbilityType.LaserEyes);
                Announce("LASER");
                return true;
            case PickupType.PowerShot:
                if (weapon != null) weapon.StartPowerShot(PowerShotSeconds * (effects != null ? effects.DurationMultiplier : 1f));
                Announce("POWER SHOT");
                return true;
            case PickupType.FireRate:
                Announce(weapon != null && weapon.AddRate() ? "FIRE RATE UP" : "FIRE RATE MAX");
                return true;
            case PickupType.Spread:
                Announce(weapon != null && weapon.AddSpread() ? "SPREAD UP" : "SPREAD MAX");
                return true;
            default:
                return true; // crystals are counted by whoever listens to AnyCollected
        }
    }

    /// <summary>Seconds a Power Shot lasts (before the Power-up Time upgrade).</summary>
    public const float PowerShotSeconds = 10f;

    static void Announce(string text)
    {
        if (GameManager.Instance != null) GameManager.Instance.Announce(text);
    }
}
