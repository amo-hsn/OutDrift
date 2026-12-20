using System.Collections;
using UnityEngine;

// =============================================================
// AbilityEffects
// PURPOSE: Makes every ability actually happen: Laser beams, Shield
//          bubble, Homing Missiles and the Cluster Bomb (plus Magnet,
//          Overdrive, Hunter Drones, Wingman and Mines, kept for later use).
//          Endless Run: the Shield and Laser power-ups (Pickup) start them.
//          Versus: DuelShipController starts them when energy is spent.
// ATTACH TO: Player (EndlessRun), Player 1 and Player 2 (VersusArena, from the
//            Duel Ship Green and Duel Ship Orange prefabs).
// NEEDS: Health and WeaponSystem on the same object; a Shield Bubble child;
//        two Laser Beam children with a LineRenderer each.
// =============================================================
public class AbilityEffects : MonoBehaviour
{
    // Crystal Magnet: pickups read these to know where to fly.
    public static Transform MagnetTarget { get; private set; }
    public static float MagnetRadius { get; private set; }

    [Header("Prefabs")]
    [SerializeField] private GameObject homingMissilePrefab;
    [SerializeField] private GameObject clusterBombPrefab;
    [SerializeField] private GameObject hunterDronePrefab;
    [SerializeField] private GameObject wingmanPrefab;
    [SerializeField] private GameObject minePrefab;

    [Header("Children")]
    [SerializeField] private GameObject shieldBubble;
    [SerializeField] private LineRenderer[] laserBeams;
    [Tooltip("Where missiles and bombs leave the ship. Empty = the ship's position.")]
    [SerializeField] private Transform launchPoint;

    [Header("Laser Eyes")]
    [Tooltip("Seconds the laser lasts (Endless Run power-up: 40 s).")]
    [SerializeField] private float laserDuration = 40f;
    [SerializeField] private float laserDamagePerSecond = 8f;
    [SerializeField] private float laserRange = 120f;
    [SerializeField] private float laserRadius = 0.8f;

    [Header("Other abilities")]
    [SerializeField] private float shieldDuration = 6f;
    [SerializeField] private float magnetDuration = 10f;
    [SerializeField] private float magnetRadius = 25f;
    [SerializeField] private float overdriveDuration = 5f;
    [SerializeField] private float overdriveFireRate = 2f;
    [SerializeField] private float overdriveSpeed = 1.3f;
    [SerializeField, Min(1)] private int missileCount = 4;
    [SerializeField, Min(1)] private int droneCount = 3;
    [SerializeField, Min(1)] private int mineCount = 3;

    /// <summary>Versus: the opponent. Endless Run: empty, so the nearest enemy is used.</summary>
    public Transform LockTarget { get; set; }
    /// <summary>1, or 1.3 during Overdrive. Ship controllers multiply their speed by it.</summary>
    public float SpeedMultiplier { get; private set; } = 1f;
    public bool LaserActive { get; private set; }
    public bool ShieldActive { get; private set; }
    /// <summary>Endless Run: the Power-up Time upgrade makes shields and lasers last longer.</summary>
    public float DurationMultiplier { get; set; } = 1f;
    /// <summary>Seconds left on the shield / laser (0 when off). The HUD shows these.</summary>
    public float ShieldTimeLeft => ShieldActive ? Mathf.Max(0f, shieldEnd - Time.time) : 0f;
    public float LaserTimeLeft => LaserActive ? Mathf.Max(0f, laserEnd - Time.time) : 0f;
    public float ShieldDuration => shieldDuration * DurationMultiplier;
    public float LaserDuration => laserDuration * DurationMultiplier;

    private float shieldEnd, laserEnd;

    private Health health;
    private WeaponSystem weapon;
    private Team Team => health != null ? health.Team : Team.Player1;
    private Vector3 LaunchPosition => launchPoint != null ? launchPoint.position : transform.position;

    void Awake()
    {
        health = GetComponent<Health>();
        weapon = GetComponent<WeaponSystem>();
        if (shieldBubble != null) shieldBubble.SetActive(false);
        SetBeams(false);
    }

    void OnDisable()
    {
        if (MagnetTarget == transform) MagnetTarget = null;
    }

    /// <summary>Starts an ability. Returns false if it cannot run right now.</summary>
    public bool Activate(AbilityType type)
    {
        if (health != null && health.IsDead) return false;

        switch (type)
        {
            case AbilityType.LaserEyes:
                if (LaserActive)
                {
                    laserEnd = Time.time + LaserDuration;   // picking up another laser refreshes it
                    return true;
                }
                StartCoroutine(LaserRoutine());
                break;
            case AbilityType.Shield:
                if (ShieldActive)
                {
                    shieldEnd = Time.time + ShieldDuration;   // refresh instead of stacking
                    AudioManager.Play(Sfx.ShieldUp);
                    return true;
                }
                StartCoroutine(ShieldRoutine());
                AudioManager.Play(Sfx.ShieldUp);
                return true;
            case AbilityType.Magnet:
                StartCoroutine(MagnetRoutine());
                break;
            case AbilityType.Overdrive:
                StartCoroutine(OverdriveRoutine());
                break;
            case AbilityType.HomingMissiles:
                StartCoroutine(MissileRoutine());
                break;
            case AbilityType.ClusterBomb:
                LaunchClusterBomb();
                break;
            case AbilityType.HunterDrones:
                for (int i = 0; i < droneCount; i++) SpawnDrone(hunterDronePrefab, DroneBot.Mode.Hunter, i);
                break;
            case AbilityType.Wingman:
                SpawnDrone(wingmanPrefab, DroneBot.Mode.Wingman, 0);
                break;
            case AbilityType.Mines:
                DropMines();
                break;
            default:
                return false;
        }
        AudioManager.Play(Sfx.AbilityActivate);
        return true;
    }

    /// <summary>Stops running effects (used between Versus rounds and after losing a life).</summary>
    public void StopAll()
    {
        StopAllCoroutines();
        LaserActive = false;
        SetBeams(false);
        ShieldActive = false;
        if (shieldBubble != null) shieldBubble.SetActive(false);
        if (health != null) health.SetShield(false);
        SpeedMultiplier = 1f;
        if (weapon != null) weapon.FireRateMultiplier = 1f;
        if (MagnetTarget == transform) MagnetTarget = null;
    }

    Vector3 AimDirection(Transform from)
    {
        if (LockTarget != null) return (LockTarget.position - from.position).normalized;
        return transform.forward;
    }

    Transform PickTarget()
    {
        if (LockTarget != null) return LockTarget;
        Health h = CombatUtil.FindNearestEnemy(Team, transform.position, 200f, transform.forward, 80f);
        return h != null ? h.transform : null;
    }

    // ---------------- Laser Eyes ----------------
    IEnumerator LaserRoutine()
    {
        LaserActive = true;
        SetBeams(true);
        laserEnd = Time.time + LaserDuration;
        while (Time.time < laserEnd && !(health != null && health.IsDead))
        {
            foreach (LineRenderer beam in laserBeams)
            {
                if (beam == null) continue;
                Transform origin = beam.transform;
                Vector3 dir = AimDirection(origin);
                Vector3 endPoint = origin.position + dir * laserRange;

                RaycastHit[] hits = Physics.SphereCastAll(origin.position, laserRadius, dir, laserRange, ~0, QueryTriggerInteraction.Collide);
                float nearest = laserRange;
                Health nearestHealth = null;
                foreach (RaycastHit hit in hits)
                {
                    Health h = hit.collider.GetComponentInParent<Health>();
                    if (h == null || h == health || h.IsDead || !CombatUtil.AreEnemies(Team, h.Team)) continue;
                    if (hit.distance < nearest)
                    {
                        nearest = hit.distance;
                        nearestHealth = h;
                    }
                }
                if (nearestHealth != null)
                {
                    endPoint = origin.position + dir * nearest;
                    nearestHealth.TakeDamage(laserDamagePerSecond * Time.deltaTime, gameObject, false);
                }
                beam.SetPosition(0, origin.position);
                beam.SetPosition(1, endPoint);
            }
            yield return null;
        }
        SetBeams(false);
        LaserActive = false;
    }

    void SetBeams(bool on)
    {
        if (laserBeams == null) return;
        foreach (LineRenderer beam in laserBeams)
        {
            if (beam == null) continue;
            beam.useWorldSpace = true;
            beam.positionCount = 2;
            beam.enabled = on;
        }
    }

    // ---------------- Shield, Magnet, Overdrive ----------------
    IEnumerator ShieldRoutine()
    {
        ShieldActive = true;
        if (health != null) health.SetShield(true);
        if (shieldBubble != null) shieldBubble.SetActive(true);
        shieldEnd = Time.time + ShieldDuration;
        while (Time.time < shieldEnd) yield return null;
        if (health != null) health.SetShield(false);
        if (shieldBubble != null) shieldBubble.SetActive(false);
        ShieldActive = false;
    }

    IEnumerator MagnetRoutine()
    {
        MagnetTarget = transform;
        MagnetRadius = magnetRadius;
        yield return new WaitForSeconds(magnetDuration);
        if (MagnetTarget == transform) MagnetTarget = null;
    }

    IEnumerator OverdriveRoutine()
    {
        SpeedMultiplier = overdriveSpeed;
        if (weapon != null) weapon.FireRateMultiplier = overdriveFireRate;
        yield return new WaitForSeconds(overdriveDuration);
        SpeedMultiplier = 1f;
        if (weapon != null) weapon.FireRateMultiplier = 1f;
    }

    // ---------------- Things that leave the ship ----------------
    IEnumerator MissileRoutine()
    {
        for (int i = 0; i < missileCount; i++)
        {
            // Missiles leave at an angle (left, right, up, down) and then curve in.
            float angle = i * 360f / missileCount;
            Vector3 spread = Quaternion.AngleAxis(angle, transform.forward) * transform.up;
            Quaternion rot = Quaternion.LookRotation(transform.forward + spread * 0.6f);
            GameObject go = ObjectPool.Get(homingMissilePrefab, LaunchPosition + spread * 0.8f, rot);
            Projectile p = go != null ? go.GetComponent<Projectile>() : null;
            if (p != null) p.Launch(gameObject, Team, -1f, PickTarget());
            yield return new WaitForSeconds(0.08f);
        }
    }

    void LaunchClusterBomb()
    {
        Quaternion rot = Quaternion.LookRotation(AimDirection(transform));
        GameObject go = ObjectPool.Get(clusterBombPrefab, LaunchPosition, rot);
        ClusterBomb bomb = go != null ? go.GetComponent<ClusterBomb>() : null;
        if (bomb != null) bomb.Launch(gameObject, Team);
    }

    void SpawnDrone(GameObject prefab, DroneBot.Mode mode, int index)
    {
        Vector3 offset = transform.right * (index - 1) * 2.5f + transform.up * 1.5f;
        GameObject go = ObjectPool.Get(prefab, transform.position + offset, transform.rotation);
        DroneBot bot = go != null ? go.GetComponent<DroneBot>() : null;
        if (bot != null) bot.Launch(gameObject, Team, mode, index, LockTarget);
    }

    void DropMines()
    {
        for (int i = 0; i < mineCount; i++)
        {
            Vector3 offset = -transform.forward * 3f + transform.right * (i - (mineCount - 1) * 0.5f) * 4f;
            GameObject go = ObjectPool.Get(minePrefab, transform.position + offset, Random.rotation);
            Mine mine = go != null ? go.GetComponent<Mine>() : null;
            if (mine != null) mine.Arm(gameObject, Team);
        }
    }
}
