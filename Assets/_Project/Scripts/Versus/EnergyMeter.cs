using UnityEngine;

// =============================================================
// EnergyMeter
// PURPOSE: Versus energy (0 to 100). It fills when you land a hit (+8),
//          when you take damage (+0.4 per hull point lost, so the player who
//          is behind gets a comeback) and when you grab an arena crystal (+15).
//          Abilities cost 30, 60 and 100 energy.
// ATTACH TO: Player 1 and Player 2 (VersusArena, from the
//            Duel Ship Green and Duel Ship Orange prefabs).
// NEEDS: Health on the same object.
// =============================================================
public class EnergyMeter : MonoBehaviour
{
    [SerializeField] private float maxEnergy = 100f;
    [SerializeField] private float perHitDealt = 8f;
    [SerializeField] private float perDamageTaken = 0.4f;
    [SerializeField] private float perCrystal = 15f;

    public float Current { get; private set; }
    public float Max => maxEnergy;
    public float Fraction => Current / maxEnergy;
    /// <summary>The DuelManager turns gaining off between rounds.</summary>
    public bool Gaining { get; set; } = true;

    private Health health;
    private float lastHitTime;

    void Awake() => health = GetComponent<Health>();

    void OnEnable()
    {
        Health.AnyDamaged += OnAnyDamaged;
        Pickup.AnyCollected += OnPickup;
    }

    void OnDisable()
    {
        Health.AnyDamaged -= OnAnyDamaged;
        Pickup.AnyCollected -= OnPickup;
    }

    public bool CanAfford(int cost) => Current >= cost;

    public void Spend(int cost) => Current = Mathf.Max(0f, Current - cost);

    public void SetEnergy(float value) => Current = Mathf.Clamp(value, 0f, maxEnergy);

    void Add(float amount)
    {
        if (Gaining) Current = Mathf.Min(maxEnergy, Current + amount);
    }

    void OnAnyDamaged(Health victim, float amount, GameObject source)
    {
        if (victim == health)
        {
            Add(amount * perDamageTaken);
            return;
        }
        // Did this ship (or its missile, drone or laser) hit the opponent?
        bool mine = source != null && (source == gameObject || source.transform.IsChildOf(transform));
        bool opponentHit = victim.Team == Team.Player1 || victim.Team == Team.Player2;
        // Lasers deal tiny damage every frame; count them at most 4 times a second.
        if (mine && opponentHit && Time.time - lastHitTime > 0.25f)
        {
            lastHitTime = Time.time;
            Add(perHitDealt);
        }
    }

    void OnPickup(Pickup pickup, GameObject collector)
    {
        if (collector == gameObject && pickup.Type == PickupType.Crystal) Add(perCrystal * pickup.Amount);
    }
}
