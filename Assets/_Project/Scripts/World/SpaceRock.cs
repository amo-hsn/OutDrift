using UnityEngine;

// =============================================================
// SpaceRock
// PURPOSE: A drifting, tumbling meteor with real physics. Meteors bump into
//          each other, and ramming one knocks it away with a spin while the
//          ship loses a little hull (DamageOnContact: small 5, medium 10,
//          large 15). Shooting a Large meteor apart splits it into Small ones;
//          Medium and Large can drop crystals (LootDrop). Each meteor gets a
//          random size, so no two look the same. It flows toward the player
//          with the course (Endless Run).
// ATTACH TO: Meteor Small, Meteor Medium and Meteor Large prefabs (Prefabs/Meteors).
// NEEDS: Rigidbody (NOT kinematic, no gravity), a solid Collider,
//        Health (team Neutral), DamageOnContact, CourseMover.
// LAYER: Rock.
// =============================================================
[RequireComponent(typeof(Rigidbody))]
public class SpaceRock : MonoBehaviour
{
    [Header("Variety")]
    [SerializeField] private Vector2 scaleRange = new Vector2(0.8f, 1.3f);
    [SerializeField] private float baseMass = 20f;

    [Header("Idle motion")]
    [SerializeField] private float maxSpin = 30f;          // degrees per second
    [SerializeField] private float maxDrift = 1.5f;        // metres per second sideways

    [Header("Getting hit")]
    [Tooltip("Extra shove when a ship rams it. Bigger rocks move less.")]
    [SerializeField] private float knockStrength = 0.5f;
    [SerializeField] private float spinOnHit = 0.2f;
    [SerializeField] private float minImpactSpeed = 2f;

    [Header("Mode")]
    [Tooltip("ON in Endless Run: the rock flows toward the player with the course.")]
    [SerializeField] private bool moveWithWorld = true;
    [Tooltip("Versus only: rocks are gently pushed back inside this radius. 0 = off.")]
    [SerializeField] private float arenaRadius = 0f;

    [Header("Breaking apart")]
    [Tooltip("Large meteors: the smaller meteor they split into when shot apart.")]
    [SerializeField] private GameObject splitPrefab;
    [SerializeField, Min(0)] private int splitCount = 0;

    private Rigidbody rb;
    private Vector3 baseScale;
    private Vector3 drift;
    private float size = 1f;

    private Health health;

    void Awake()
    {
        health = GetComponent<Health>();
        if (health != null) health.Died += OnDied;
        rb = GetComponent<Rigidbody>();
        baseScale = transform.localScale;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 0.05f;
    }

    void OnEnable()
    {
        size = Random.Range(scaleRange.x, scaleRange.y);
        transform.localScale = baseScale * size;
        transform.rotation = Random.rotation;
        rb.mass = baseMass * size * size * size;

        drift = new Vector3(Random.Range(-maxDrift, maxDrift), Random.Range(-maxDrift, maxDrift) * 0.5f, 0f);
        if (!moveWithWorld) drift.z = Random.Range(-maxDrift, maxDrift);
        rb.linearVelocity = drift + (moveWithWorld ? Vector3.back * GameManager.WorldSpeed : Vector3.zero);
        rb.angularVelocity = Random.insideUnitSphere * maxSpin * Mathf.Deg2Rad;
    }

    /// <summary>Extra sideways drift (the WaveDirector uses it for meteor showers).</summary>
    public void Push(Vector3 velocityChange) => rb.linearVelocity += velocityChange;

    void OnDied(Health h)
    {
        if (splitPrefab == null || splitCount <= 0) return;
        for (int i = 0; i < splitCount; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            dir.z = Mathf.Abs(dir.z) * 0.3f;
            GameObject go = ObjectPool.Get(splitPrefab, rb.position + dir * 1.5f * size, Random.rotation);
            SpaceRock piece = go != null ? go.GetComponent<SpaceRock>() : null;
            if (piece != null) piece.Push(dir * 6f);
        }
    }

    void FixedUpdate()
    {
        Vector3 v = rb.linearVelocity;
        if (moveWithWorld)
        {
            // Keep flowing with the course; sideways knocks fade out slowly.
            float targetZ = -GameManager.WorldSpeed;
            v.z = Mathf.Lerp(v.z, targetZ, 1f - Mathf.Exp(-2f * Time.fixedDeltaTime));
        }
        if (arenaRadius > 0f && rb.position.magnitude > arenaRadius)
        {
            v += -rb.position.normalized * 4f * Time.fixedDeltaTime;
        }
        rb.linearVelocity = v;
    }

    void OnCollisionEnter(Collision collision)
    {
        float impact = collision.relativeVelocity.magnitude;
        if (impact < minImpactSpeed) return;

        Health other = collision.collider.GetComponentInParent<Health>();
        bool hitByShip = other != null && (other.Team == Team.Player1 || other.Team == Team.Player2);
        if (!hitByShip) return;

        Vector3 away = (rb.position - collision.GetContact(0).point).normalized;
        float push = Mathf.Max(impact, 12f) * knockStrength / Mathf.Max(1f, size);
        rb.AddForce(away * push, ForceMode.VelocityChange);
        rb.AddTorque(Random.onUnitSphere * impact * spinOnHit, ForceMode.VelocityChange);
        AudioManager.Play(Sfx.MeteorHit);
    }
}
