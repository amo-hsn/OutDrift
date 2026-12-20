using UnityEngine;

// =============================================================
// EnemyAI
// PURPOSE: Behaviour for the four normal enemies (pick one in Type):
//   Drone:    flies straight at the player in a group, 1.2x world speed, with a weave.
//   Fighter:  holds 60 m ahead, slides toward the player and fires slow
//             shots every 1.2 s; flies away after 10 s.
//   Kamikaze: stops 80 m ahead, glows red for 1 s (the warning), then dives
//             at the player's last position at 2x speed.
//   Gunship:  big and slow; holds 85 m ahead, sways side to side and fires
//             a fan of 5 shots every 2 s; flies away after 16 s.
//   Each enemy flies in its formation offset, so waves keep their V or line shape.
// ATTACH TO: Enemy Drone, Enemy Fighter, Enemy Kamikaze and Enemy Gunship prefab roots.
// NEEDS: Health (team Enemy), a trigger Collider, Rigidbody (Is Kinematic ON),
//        LootDrop (what it leaves behind). LAYER: Enemy.
// =============================================================
public class EnemyAI : MonoBehaviour
{
    [SerializeField] private EnemyType type = EnemyType.Drone;

    [Header("Shooting (Fighter, Gunship)")]
    [SerializeField] private GameObject shotPrefab;
    [SerializeField] private Transform[] muzzles = new Transform[0];
    [SerializeField] private float fireInterval = 1.2f;
    [SerializeField] private float shotDamage = 10f;

    [Header("Drone")]
    [SerializeField] private float droneSpeedMultiplier = 1.2f;
    [SerializeField] private float droneMinSpeed = 25f;
    [SerializeField] private float weaveAmount = 1.5f;

    [Header("Fighter")]
    [SerializeField] private float holdDistance = 60f;
    [SerializeField] private float slideSpeed = 6f;
    [SerializeField] private float stayTime = 10f;

    [Header("Kamikaze")]
    [SerializeField] private float stopDistance = 80f;
    [SerializeField] private float chargeTime = 1f;
    [SerializeField] private float diveSpeedMultiplier = 2f;
    [SerializeField] private Light warningLight;

    [Header("Gunship")]
    [SerializeField] private float gunshipHold = 85f;
    [SerializeField] private float gunshipStay = 16f;
    [SerializeField, Min(1)] private int fanShots = 5;
    [SerializeField] private float fanAngle = 32f;

    [Header("Recycling")]
    [SerializeField] private float despawnZ = -40f;

    private enum State { Approach, Hold, Charge, Dive, Leave }

    private Rigidbody rb;
    private Health health;
    private State state;
    private float stateTimer;
    private float nextShot;
    private float weaveSeed;
    private Vector3 diveDirection;
    private Vector3 basePos;

    private Transform Player => GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;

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
        nextShot = Time.time + Random.Range(0.5f, fireInterval);
        weaveSeed = Random.Range(0f, 10f);
        if (warningLight != null) warningLight.enabled = false;
    }

    /// <summary>The WaveDirector gives every member of a formation the same seed so they weave together.</summary>
    public void SetGroupSeed(float seed) => weaveSeed = seed;

    void FixedUpdate()
    {
        if (health != null && health.IsDead) return;
        float dt = Time.fixedDeltaTime;
        Vector3 pos = rb != null ? rb.position : transform.position;
        float world = GameManager.WorldSpeed;

        switch (type)
        {
            case EnemyType.Drone: pos = UpdateDrone(pos, world, dt); break;
            case EnemyType.Fighter: pos = UpdateFighter(pos, world, dt); break;
            case EnemyType.Kamikaze: pos = UpdateKamikaze(pos, world, dt); break;
            case EnemyType.Gunship: pos = UpdateGunship(pos, world, dt); break;
        }

        if (rb != null) rb.MovePosition(pos);
        else transform.position = pos;

        if (pos.z < despawnZ || Mathf.Abs(pos.y) > 80f || Mathf.Abs(pos.x) > 120f) ObjectPool.Release(gameObject);
    }

    Vector3 UpdateDrone(Vector3 pos, float world, float dt)
    {
        float speed = Mathf.Max(droneMinSpeed, world * droneSpeedMultiplier);
        pos.z -= speed * dt;
        pos.x += Mathf.Sin((Time.time + weaveSeed) * 2f) * weaveAmount * dt;
        return pos;
    }

    Vector3 UpdateFighter(Vector3 pos, float world, float dt)
    {
        Transform p = Player;
        switch (state)
        {
            case State.Approach:
                pos.z -= Mathf.Max(world, 20f) * 1.5f * dt;
                if (pos.z <= holdDistance) { state = State.Hold; stateTimer = stayTime; }
                break;
            case State.Hold:
                pos.z = Mathf.MoveTowards(pos.z, holdDistance, 20f * dt);
                if (p != null)
                {
                    pos.x = Mathf.MoveTowards(pos.x, p.position.x, slideSpeed * dt);
                    pos.y = Mathf.MoveTowards(pos.y, p.position.y, slideSpeed * 0.7f * dt);
                }
                TryShoot(p);
                stateTimer -= dt;
                if (stateTimer <= 0f) state = State.Leave;
                break;
            case State.Leave:
                pos += new Vector3(Mathf.Sign(pos.x + 0.01f) * 25f, 18f, 15f) * dt;
                if (pos.z > 300f || Mathf.Abs(pos.x) > 100f) ObjectPool.Release(gameObject);
                break;
        }
        FaceDirection(p != null ? p.position - pos : Vector3.back);
        return pos;
    }

    Vector3 UpdateKamikaze(Vector3 pos, float world, float dt)
    {
        Transform p = Player;
        switch (state)
        {
            case State.Approach:
                pos.z -= Mathf.Max(world, 20f) * 1.4f * dt;
                if (pos.z <= stopDistance) { state = State.Charge; stateTimer = chargeTime; }
                FaceDirection(Vector3.back);
                break;
            case State.Charge:
                // Keep pace with the course while glowing: this is the player's warning.
                stateTimer -= dt;
                if (warningLight != null) warningLight.enabled = Mathf.Repeat(Time.time * 10f, 1f) > 0.4f;
                if (p != null) FaceDirection(p.position - pos);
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

    Vector3 UpdateGunship(Vector3 pos, float world, float dt)
    {
        Transform p = Player;
        switch (state)
        {
            case State.Approach:
                pos.z -= Mathf.Max(world, 20f) * 1.2f * dt;
                if (pos.z <= gunshipHold) { state = State.Hold; stateTimer = gunshipStay; basePos = pos; }
                break;
            case State.Hold:
                pos.z = Mathf.MoveTowards(pos.z, gunshipHold, 15f * dt);
                pos.x = basePos.x + Mathf.Sin((Time.time + weaveSeed) * 0.6f) * 6f;
                pos.y = basePos.y + Mathf.Sin((Time.time + weaveSeed) * 0.9f) * 2f;
                TryShootFan(p);
                stateTimer -= dt;
                if (stateTimer <= 0f) state = State.Leave;
                break;
            case State.Leave:
                pos += new Vector3(0f, 10f, 20f) * dt;
                if (pos.z > 320f) ObjectPool.Release(gameObject);
                break;
        }
        FaceDirection(Vector3.back);
        return pos;
    }

    void TryShootFan(Transform target)
    {
        if (target == null || shotPrefab == null || Time.time < nextShot) return;
        nextShot = Time.time + fireInterval;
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

    void TryShoot(Transform target)
    {
        if (target == null || shotPrefab == null || Time.time < nextShot) return;
        nextShot = Time.time + fireInterval;
        foreach (Transform m in muzzles)
        {
            if (m == null) continue;
            GameObject go = ObjectPool.Get(shotPrefab, m.position, Quaternion.LookRotation(target.position - m.position));
            Projectile shot = go != null ? go.GetComponent<Projectile>() : null;
            if (shot != null) shot.Launch(gameObject, Team.Enemy, shotDamage);
        }
        AudioManager.Play(Sfx.EnemyShot);
    }

    void FaceDirection(Vector3 dir)
    {
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion want = Quaternion.LookRotation(dir);
        Quaternion now = rb != null ? rb.rotation : transform.rotation;
        Quaternion next = Quaternion.Slerp(now, want, 1f - Mathf.Exp(-4f * Time.fixedDeltaTime));
        if (rb != null) rb.MoveRotation(next);
        else transform.rotation = next;
    }
}
