using UnityEngine;

// =============================================================
// WeaponSystem
// PURPOSE: Fires the ship's gun while Fire is held. Every shot flies at the
//          crosshair: a point straight ahead of the ship (Aim Distance away).
//          Endless Run: the gun starts weak (slow, single shot) and grows with
//          pickups dropped by enemies:
//            Fire Rate  +1 level (2.5 -> 4 -> 5.5 -> 7 shots a second)
//            Spread     +1 level (1 -> 3 -> 5 shots in a fan)
//            Power Shot for a few seconds: big shots that kill almost anything
//                       in one hit ("one shot, one kill") and pass through.
//          Versus: fixed fire rate and damage (both ships are identical).
// ATTACH TO: Player (EndlessRun), Player 1 and Player 2 (VersusArena, from the
//            Duel Ship Green and Duel Ship Orange prefabs).
// NEEDS: Health on the same object (to know the team) and a Muzzle Nose child.
// =============================================================
public class WeaponSystem : MonoBehaviour
{
    [Header("Shots")]
    [SerializeField] private GameObject shotPrefab;
    [SerializeField] private GameObject powerShotPrefab;
    [Tooltip("Where shots leave the ship (the Muzzle Nose marker in the model).")]
    [SerializeField] private Transform muzzle;
    [SerializeField, Min(0f)] private float damage = 1f;
    [SerializeField, Min(0f)] private float powerShotDamage = 40f;

    [Header("Fire rate levels (shots per second)")]
    [SerializeField] private float[] rateLevels = { 2.5f, 4f, 5.5f, 7f };
    [Header("Spread levels (shots per volley)")]
    [SerializeField] private int[] spreadLevels = { 1, 3, 5 };
    [SerializeField] private float spreadAngle = 5f;

    [Header("Aim")]
    [Tooltip("How far ahead of the nose the crosshair (and every shot) points, in metres.")]
    [SerializeField] private float aimDistance = 60f;

    public int RateLevel { get; private set; }
    public int SpreadLevel { get; private set; }
    public int MaxRateLevel => rateLevels.Length - 1;
    public int MaxSpreadLevel => spreadLevels.Length - 1;
    public float PowerShotTimeLeft => Mathf.Max(0f, powerShotEnd - Time.time);
    public float PowerShotDuration { get; private set; } = 1f;
    public bool PowerShotActive => Time.time < powerShotEnd;
    /// <summary>Overdrive sets this to 2.</summary>
    public float FireRateMultiplier { get; set; } = 1f;
    /// <summary>Versus sets this every frame to the distance to the opponent.</summary>
    public float AimDistance { get => aimDistance; set => aimDistance = Mathf.Max(5f, value); }
    /// <summary>Versus: a light aim assist. When this target is within AssistAngle of the nose,
    /// shots fly at it instead of straight ahead.</summary>
    public Transform AssistTarget { get; set; }
    public float AssistAngle { get; set; }
    /// <summary>The point every shot flies toward. The HUD draws the crosshair here.</summary>
    public Vector3 AimPoint
    {
        get
        {
            if (AssistTarget != null && AssistAngle > 0f)
            {
                Vector3 to = AssistTarget.position - transform.position;
                if (to.sqrMagnitude > 1f && Vector3.Angle(transform.forward, to) <= AssistAngle) return AssistTarget.position;
            }
            return transform.position + transform.forward * aimDistance;
        }
    }

    private Health health;
    private bool triggerHeld;
    private float nextShotTime;
    private float powerShotEnd;
    private float fixedRate = -1f;

    void Awake() => health = GetComponent<Health>();

    /// <summary>Called every frame by the ship controller.</summary>
    public void SetTrigger(bool held) => triggerHeld = held;

    /// <summary>Start-of-run level (the Weapon upgrade in the Shop).</summary>
    public void SetStartLevel(int rateLevel)
    {
        RateLevel = Mathf.Clamp(rateLevel, 0, MaxRateLevel);
        SpreadLevel = 0;
        powerShotEnd = 0f;
    }

    /// <summary>Returns false when already at the top level.</summary>
    public bool AddRate()
    {
        if (RateLevel >= MaxRateLevel) return false;
        RateLevel++;
        return true;
    }

    public bool AddSpread()
    {
        if (SpreadLevel >= MaxSpreadLevel) return false;
        SpreadLevel++;
        return true;
    }

    public void StartPowerShot(float seconds)
    {
        PowerShotDuration = seconds;
        powerShotEnd = Time.time + seconds;
    }

    /// <summary>Versus: a fixed fire rate and damage, single shots.</summary>
    public void ConfigureFixed(float shotsPerSecond, float shotDamage)
    {
        fixedRate = Mathf.Max(0.1f, shotsPerSecond);
        damage = shotDamage;
        SpreadLevel = 0;
    }

    public string WeaponName => PowerShotActive ? "POWER SHOT" : SpreadLevel > 0 ? "SPREAD BLASTER" : "BLASTER";

    void Update()
    {
        if (!triggerHeld || Time.time < nextShotTime) return;
        if (health != null && health.IsDead) return;

        float rate = fixedRate > 0f ? fixedRate : rateLevels[RateLevel];
        nextShotTime = Time.time + 1f / (rate * FireRateMultiplier);

        bool power = PowerShotActive && powerShotPrefab != null;
        GameObject prefab = power ? powerShotPrefab : shotPrefab;
        float dmg = power ? powerShotDamage : damage;
        Transform from = muzzle != null ? muzzle : transform;
        Vector3 toAim = AimPoint - from.position;
        Quaternion baseRot = Quaternion.LookRotation(toAim.sqrMagnitude > 0.01f ? toAim : transform.forward, transform.up);

        int count = spreadLevels[SpreadLevel];
        for (int i = 0; i < count; i++)
        {
            float yaw = (i - (count - 1) * 0.5f) * spreadAngle;
            Spawn(prefab, from.position, baseRot * Quaternion.Euler(0f, yaw, 0f), dmg);
        }
        AudioManager.Play(power ? Sfx.CannonShot : Sfx.BlasterShot);
    }

    void Spawn(GameObject prefab, Vector3 pos, Quaternion rot, float dmg)
    {
        if (prefab == null) return;
        GameObject shot = ObjectPool.Get(prefab, pos, rot);
        Projectile p = shot != null ? shot.GetComponent<Projectile>() : null;
        if (p != null) p.Launch(gameObject, health != null ? health.Team : Team.Player1, dmg);
    }
}
