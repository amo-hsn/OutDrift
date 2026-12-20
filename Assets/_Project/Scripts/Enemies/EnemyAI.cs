using UnityEngine;

// =============================================================
// EnemyAI
// PURPOSE: Behaviour for the four normal enemies (pick one in Type).
//   Enemies that ENGAGE fly in, take up a spot in front of the player and
//   stay in the fight until they are destroyed: they keep moving between
//   new spots around the player (so they are not sitting targets), turn to
//   face the player and shoot at them. They never fly away.
//   Drone:    small and fast. Most drones of a wave sweep through in
//             formation and fire once on the way; 2 or 3 per wave are picked
//             by the WaveDirector to stay and engage.
//   Fighter:  engages at 40-65 m, darts between spots, fires twin shots.
//   Kamikaze: stops 80 m ahead, glows (the warning), then dives at the
//             player's last position at 2x speed.
//   Gunship:  big and slow; engages further back (70-85 m) and fires a fan of shots.
//   Shots aim at the player with a little scatter, so moving dodges them.
// ATTACH TO: Enemy Drone, Enemy Fighter, Enemy Kamikaze and Enemy Gunship prefab roots.
// NEEDS: Health (team Enemy), a trigger Collider, Rigidbody (Is Kinematic ON),
//        LootDrop (what it leaves behind). LAYER: Enemy.
// =============================================================
public class EnemyAI : MonoBehaviour
{
    [SerializeField] private EnemyType type = EnemyType.Drone;

    [Header("Shooting")]
    [SerializeField] private GameObject shotPrefab;
    [Tooltip("Where shots leave the ship. Empty = from the ship's nose.")]
    [SerializeField] private Transform[] muzzles = new Transform[0];
    [SerializeField] private float fireInterval = 1.4f;
    [SerializeField] private float shotDamage = 10f;
    [Tooltip("Metres of random scatter around the player's position, so shots can be dodged.")]
    [SerializeField] private float aimScatter = 1.6f;

    [Header("Drone")]
    [SerializeField] private float droneSpeedMultiplier = 1.2f;
    [SerializeField] private float droneMinSpeed = 25f;
    [SerializeField] private float weaveAmount = 1.5f;

    [Header("Engage (staying enemies)")]
    [Tooltip("Distance ahead of the player that engaging enemies keep (random between x and y).")]
    [SerializeField] private Vector2 engageRange = new Vector2(40f, 65f);
    [SerializeField] private float engageSpeed = 14f;
    [Tooltip("Seconds before an engaging enemy picks a new spot (random between x and y).")]
    [SerializeField] private Vector2 repositionTime = new Vector2(1.8f, 3.5f);
    [Tooltip("How far beyond the player's flight box an engaging enemy may roam.")]
    [SerializeField] private Vector2 roamMargin = new Vector2(2f, 1.5f);

    [Header("Kamikaze")]
    [SerializeField] private float stopDistance = 80f;
    [SerializeField] private float chargeTime = 1f;
    [SerializeField] private float diveSpeedMultiplier = 2f;
    [SerializeField] private Light warningLight;

    [Header("Gunship")]
    [SerializeField, Min(1)] private int fanShots = 5;
    [SerializeField] private float fanAngle = 32f;

    [Header("Recycling")]
    [SerializeField] private float despawnZ = -40f;

    private enum State { Approach, Engage, Charge, Dive }

    private Rigidbody rb;
    private Health health;
    private State state;
    private float stateTimer;
    private float nextShot;
    private float weaveSeed;
    private bool stays;
    private bool firedPass;
    private Vector3 diveDirection;
    private Vector3 spot;
    private Vector3 velocity;

    private Transform Player => GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
    private EndlessShipController PlayerShip => GameManager.Instance != null ? GameManager.Instance.Player : null;

    /// <summary>True for enemies that stay in the fight (the WaveDirector waits for these).</summary>
    public bool Stays => stays;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        health = GetComponent<Health>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    void OnEnable()
    {
        state = State.Approach;
        stateTimer = 0f;
        velocity = Vector3.zero;
        firedPass = false;
        nextShot = Time.time + Random.Range(0.8f, fireInterval + 0.8f);
        weaveSeed = Random.Range(0f, 10f);
        // Fighters and Gunships always stay; drones only when the WaveDirector says so.
        stays = type == EnemyType.Fighter || type == EnemyType.Gunship;
        if (type == EnemyType.Gunship) engageRange = new Vector2(70f, 85f);
        if (warningLight != null) warningLight.enabled = false;
    }

    /// <summary>The WaveDirector gives every member of a formation the same seed so they weave together.</summary>
    public void SetGroupSeed(float seed) => weaveSeed = seed;

    /// <summary>Makes a drone stay and fight instead of sweeping through.</summary>
    public void SetStays(bool value)
    {
        if (type == EnemyType.Drone) stays = value;
    }

    void FixedUpdate()
    {
        if (health != null && health.IsDead) return;
        float dt = Time.fixedDeltaTime;
        Vector3 pos = rb != null ? rb.position : transform.position;
        float world = GameManager.WorldSpeed;

        switch (type)
        {
            case EnemyType.Kamikaze: pos = UpdateKamikaze(pos, world, dt); break;
            default: pos = stays ? UpdateEngager(pos, world, dt) : UpdateSweeper(pos, world, dt); break;
        }

        if (rb != null) rb.MovePosition(pos);
        else transform.position = pos;

        if (pos.z < despawnZ || Mathf.Abs(pos.y) > 80f || Mathf.Abs(pos.x) > 120f) ObjectPool.Release(gameObject);
    }

    // ---------------- sweeping drones: fly through in formation, fire once ----------------
    Vector3 UpdateSweeper(Vector3 pos, float world, float dt)
    {
        float speed = Mathf.Max(droneMinSpeed, world * droneSpeedMultiplier);
        pos.z -= speed * dt;
        pos.x += Mathf.Sin((Time.time + weaveSeed) * 2f) * weaveAmount * dt;
        Transform p = Player;
        if (!firedPass && p != null && pos.z < 110f && pos.z > 45f && Time.time >= nextShot)
        {
            firedPass = true;
            Shoot(p);
        }
        FaceDirection(Vector3.back, 4f);
        return pos;
    }

    // ---------------- engaging enemies: take a spot ahead of the player and fight ----------------
    Vector3 UpdateEngager(Vector3 pos, float world, float dt)
    {
        Transform p = Player;
        switch (state)
        {
            case State.Approach:
            {
                pos.z -= Mathf.Max(world, 20f) * 1.4f * dt;
                if (type == EnemyType.Drone) pos.x += Mathf.Sin((Time.time + weaveSeed) * 2f) * weaveAmount * dt;
                if (pos.z <= engageRange.y)
                {
                    state = State.Engage;
                    PickSpot(pos);
                }
                FaceDirection(p != null ? p.position - pos : Vector3.back, 4f);
                break;
            }
            case State.Engage:
            {
                stateTimer -= dt;
                if (stateTimer <= 0f || (spot - pos).sqrMagnitude < 1f) PickSpot(pos);
                Vector3 wanted = Vector3.ClampMagnitude(spot - pos, 1f) * engageSpeed;
                velocity = Vector3.Lerp(velocity, wanted, 1f - Mathf.Exp(-3f * dt));
                pos += velocity * dt;
                pos.z = Mathf.Max(pos.z, 25f);      // never ram into the player's face
                if (p != null)
                {
                    FaceDirection(p.position - pos, 5f);
                    if (type == EnemyType.Gunship) TryShootFan(p);
                    else TryShoot(p);
                }
                break;
            }
        }
        return pos;
    }

    void PickSpot(Vector3 from)
    {
        EndlessShipController ship = PlayerShip;
        Vector2 box = ship != null ? ship.BoxHalfSize : new Vector2(12f, 7f);
        float cy = ship != null ? ship.BoxCenterY : 0f;
        Transform p = Player;
        // Mostly near the player's current line, so the enemy stays in frame and in the way.
        float px = p != null ? p.position.x : 0f, py = p != null ? p.position.y : cy;
        float x = Mathf.Lerp(Random.Range(-box.x, box.x), px, 0.45f);
        float y = Mathf.Lerp(Random.Range(cy - box.y, cy + box.y), py, 0.45f);
        x = Mathf.Clamp(x, -box.x - roamMargin.x, box.x + roamMargin.x);
        y = Mathf.Clamp(y, cy - box.y - roamMargin.y, cy + box.y + roamMargin.y);
        spot = new Vector3(x, y, Random.Range(engageRange.x, engageRange.y));
        stateTimer = Random.Range(repositionTime.x, repositionTime.y);
        if (type == EnemyType.Gunship) stateTimer *= 1.6f;
    }

    // ---------------- kamikaze ----------------
    Vector3 UpdateKamikaze(Vector3 pos, float world, float dt)
    {
        Transform p = Player;
        switch (state)
        {
            case State.Approach:
                pos.z -= Mathf.Max(world, 20f) * 1.4f * dt;
                if (pos.z <= stopDistance) { state = State.Charge; stateTimer = chargeTime; }
                FaceDirection(Vector3.back, 4f);
                break;
            case State.Charge:
                stateTimer -= dt;
                if (warningLight != null) warningLight.enabled = Mathf.Repeat(Time.time * 10f, 1f) > 0.4f;
                if (p != null) FaceDirection(p.position - pos, 6f);
                if (stateTimer <= 0f)
                {
                    diveDirection = p != null ? (p.position - pos).normalized : Vector3.back;
                    state = State.Dive;
                    if (warningLight != null) warningLight.enabled = true;
                }
                break;
            case State.Dive:
                pos += diveDirection * Mathf.Max(world, 25f) * diveSpeedMultiplier * dt;
                break;
        }
        return pos;
    }

    // ---------------- shooting ----------------
    void TryShoot(Transform target)
    {
        if (target == null || shotPrefab == null || Time.time < nextShot) return;
        nextShot = Time.time + fireInterval * Random.Range(0.85f, 1.2f);
        Shoot(target);
    }

    void Shoot(Transform target)
    {
        if (shotPrefab == null) return;
        Vector3 aimAt = target.position + Random.insideUnitSphere * aimScatter;
        if (muzzles == null || muzzles.Length == 0) Fire(transform.position + transform.forward * 2f, aimAt);
        else foreach (Transform m in muzzles) if (m != null) Fire(m.position, aimAt);
        AudioManager.Play(Sfx.EnemyShot);
    }

    void Fire(Vector3 from, Vector3 aimAt)
    {
        Vector3 dir = aimAt - from;
        if (dir.sqrMagnitude < 0.01f) return;
        GameObject go = ObjectPool.Get(shotPrefab, from, Quaternion.LookRotation(dir));
        Projectile shot = go != null ? go.GetComponent<Projectile>() : null;
        if (shot != null) shot.Launch(gameObject, Team.Enemy, shotDamage);
    }

    void TryShootFan(Transform target)
    {
        if (target == null || shotPrefab == null || Time.time < nextShot) return;
        nextShot = Time.time + fireInterval * Random.Range(0.9f, 1.15f);
        foreach (Transform m in muzzles)
        {
            if (m == null) continue;
            Quaternion aim = Quaternion.LookRotation(target.position - m.position);
            for (int i = 0; i < fanShots; i++)
            {
                float yaw = fanShots > 1 ? Mathf.Lerp(-fanAngle * 0.5f, fanAngle * 0.5f, i / (float)(fanShots - 1)) : 0f;
                GameObject go = ObjectPool.Get(shotPrefab, m.position, aim * Quaternion.Euler(0f, yaw, 0f));
                Projectile shot = go != null ? go.GetComponent<Projectile>() : null;
                if (shot != null) shot.Launch(gameObject, Team.Enemy, shotDamage);
            }
        }
        AudioManager.Play(Sfx.EnemyShot);
    }

    void FaceDirection(Vector3 dir, float rate)
    {
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion want = Quaternion.LookRotation(dir);
        Quaternion now = rb != null ? rb.rotation : transform.rotation;
        Quaternion next = Quaternion.Slerp(now, want, 1f - Mathf.Exp(-rate * Time.fixedDeltaTime));
        if (rb != null) rb.MoveRotation(next);
        else transform.rotation = next;
    }
}
