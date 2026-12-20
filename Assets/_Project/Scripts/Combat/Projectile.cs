using UnityEngine;

// =============================================================
// Projectile
// PURPOSE: A shot that flies forward, hits the first enemy it touches and
//          deals damage. Optional extras: homing (missiles), an explosion
//          radius (bomblets, missiles), and moving with the world (enemy shots
//          in Endless Run, so they approach at a fair, readable speed).
// ATTACH TO: Blaster Shot, Heavy Shot (Power Shot power-up), Shot Green, Shot Orange, Enemy Shot,
//            Missile and Bomblet prefabs (Prefabs/Projectiles).
// NEEDS: Rigidbody (Is Kinematic ON), a small Collider with Is Trigger ON.
// LAYERS: player shots on "PlayerShot", enemy shots on "EnemyShot".
// =============================================================
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [Header("Flight")]
    [SerializeField] private float speed = 90f;
    [SerializeField] private float lifetime = 2.5f;
    [Tooltip("Enemy shots: ON (they also move with the course). Player shots: OFF.")]
    [SerializeField] private bool moveWithWorld = false;

    [Header("Damage")]
    [SerializeField] private float damage = 1f;
    [Tooltip("0 = hits one target. Above 0 = explodes and damages everything in this radius.")]
    [SerializeField, Min(0f)] private float explosionRadius = 0f;
    [Tooltip("Layers that stop the shot even without Health (obstacles).")]
    [SerializeField] private LayerMask blockingLayers = 0;
    [Tooltip("Power Shot: keeps flying through enemies, hitting each one once.")]
    [SerializeField] private bool pierce = false;

    [Header("Homing (missiles)")]
    [Tooltip("Degrees per second the shot can turn toward its target. 0 = flies straight.")]
    [SerializeField, Min(0f)] private float homingTurnRate = 0f;
    [Tooltip("Missiles that lose their target find a new one within this range.")]
    [SerializeField, Min(0f)] private float retargetRange = 120f;

    [Header("Effects")]
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private Sfx hitSound = Sfx.None;

    private Rigidbody rb;
    private float dieAt;
    private Team team = Team.Player1;
    private GameObject owner;
    private Transform target;
    private float damageThisShot;
    private bool spent;
    private readonly System.Collections.Generic.HashSet<Health> alreadyHit = new System.Collections.Generic.HashSet<Health>();

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void OnEnable()
    {
        dieAt = Time.time + lifetime;
        damageThisShot = damage;
        spent = false;
        target = null;
        alreadyHit.Clear();
    }

    /// <summary>Call right after spawning. damageOverride below 0 keeps the prefab's damage.</summary>
    public void Launch(GameObject shooter, Team shooterTeam, float damageOverride = -1f, Transform homingTarget = null)
    {
        owner = shooter;
        team = shooterTeam;
        target = homingTarget;
        if (damageOverride >= 0f) damageThisShot = damageOverride;
    }

    void FixedUpdate()
    {
        if (Time.time >= dieAt)
        {
            if (explosionRadius > 0f) Detonate(rb.position);
            else ObjectPool.Release(gameObject);
            return;
        }

        if (homingTurnRate > 0f) Steer();

        Vector3 velocity = transform.forward * speed;
        if (moveWithWorld) velocity += Vector3.back * GameManager.WorldSpeed;
        rb.MovePosition(rb.position + velocity * Time.fixedDeltaTime);
    }

    void Steer()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            Health h = CombatUtil.FindNearestEnemy(team, rb.position, retargetRange, transform.forward, 70f);
            target = h != null ? h.transform : null;
            if (target == null) return;
        }
        Health th = target.GetComponentInParent<Health>();
        Vector3 aim = th != null ? th.AimPoint : target.position;
        Quaternion want = Quaternion.LookRotation(aim - rb.position);
        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, want, homingTurnRate * Time.fixedDeltaTime));
    }

    void OnTriggerEnter(Collider other)
    {
        if (spent) return;
        if (other.GetComponentInParent<Projectile>() != null || other.GetComponentInParent<Pickup>() != null) return;

        Health h = other.GetComponentInParent<Health>();
        if (h != null)
        {
            if (h.gameObject == owner || h.IsDead || !CombatUtil.AreEnemies(team, h.Team)) return;
            if (pierce)
            {
                if (!alreadyHit.Add(h)) return;
                h.TakeDamage(damageThisShot, owner);
                if (hitEffectPrefab != null) ObjectPool.Get(hitEffectPrefab, transform.position, Quaternion.identity);
                AudioManager.Play(hitSound);
                return;
            }
            Hit(h, transform.position);
            return;
        }

        bool blocked = (blockingLayers.value & (1 << other.gameObject.layer)) != 0;
        if (blocked) Hit(null, transform.position);
    }

    void Hit(Health victim, Vector3 point)
    {
        spent = true;
        if (explosionRadius > 0f)
        {
            Detonate(point);
            return;
        }
        if (victim != null) victim.TakeDamage(damageThisShot, owner);
        if (hitEffectPrefab != null) ObjectPool.Get(hitEffectPrefab, point, Quaternion.identity);
        AudioManager.Play(hitSound);
        ObjectPool.Release(gameObject);
    }

    void Detonate(Vector3 point)
    {
        spent = true;
        CombatUtil.Explode(point, explosionRadius, damageThisShot, team, owner);
        if (hitEffectPrefab != null) ObjectPool.Get(hitEffectPrefab, point, Quaternion.identity);
        AudioManager.Play(hitSound);
        ObjectPool.Release(gameObject);
    }
}
