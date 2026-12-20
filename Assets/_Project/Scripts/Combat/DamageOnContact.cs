using UnityEngine;

// =============================================================
// DamageOnContact
// PURPOSE: Hurts a ship that touches this object. Used for solid obstacles
//          (25 damage), meteors (5 or 10), and enemies that ram (drones,
//          kamikazes). Works with both triggers and solid colliders.
// ATTACH TO: every Obstacle prefab root (Wrecked Cruiser, Broken Gate, Old Mine,
//            Defense Wall, Debris Field; their child colliders and the wall's
//            laser beams report to the root), the Crystal Rock prefab,
//            Meteor Small, Meteor Medium and Meteor Large, Enemy Drone, Enemy
//            Fighter, Enemy Kamikaze and Enemy Gunship, and the Hull Blocker
//            child of the Enemy Boss prefab.
// NEEDS: a Collider (trigger for obstacles and enemies, solid for meteors).
// =============================================================
public class DamageOnContact : MonoBehaviour
{
    [SerializeField, Min(0f)] private float damage = 25f;
    [SerializeField] private bool hurtsPlayers = true;
    [SerializeField] private bool hurtsEnemies = false;
    [Tooltip("Ignore weak bumps from meteors drifting into the ship (m/s). Only used for solid collisions.")]
    [SerializeField, Min(0f)] private float minimumImpactSpeed = 0f;
    [Tooltip("Seconds before the same object can hurt again.")]
    [SerializeField, Min(0f)] private float cooldown = 0.5f;
    [Tooltip("Destroy this object on a hit (drones and kamikazes explode when they ram you).")]
    [SerializeField] private bool killSelfOnHit = false;
    [Tooltip("Sound played when this hurts a ship (Meteor Hit for meteors).")]
    [SerializeField] private Sfx contactSound = Sfx.None;

    private float nextHitTime;
    private Health ownHealth;

    void Awake() => ownHealth = GetComponentInParent<Health>();

    void OnEnable() => nextHitTime = 0f;

    void OnTriggerEnter(Collider other) => TryHit(other, float.MaxValue);

    void OnTriggerStay(Collider other) => TryHit(other, float.MaxValue);

    void OnCollisionEnter(Collision collision) => TryHit(collision.collider, collision.relativeVelocity.magnitude);

    void TryHit(Collider other, float impactSpeed)
    {
        if (Time.time < nextHitTime || impactSpeed < minimumImpactSpeed) return;
        if (ownHealth != null && ownHealth.IsDead) return;

        Health target = other.GetComponentInParent<Health>();
        if (target == null || target == ownHealth || target.IsDead) return;

        bool isPlayer = target.Team == Team.Player1 || target.Team == Team.Player2;
        bool isEnemy = target.Team == Team.Enemy;
        if ((isPlayer && !hurtsPlayers) || (isEnemy && !hurtsEnemies) || (!isPlayer && !isEnemy)) return;

        if (!target.TakeDamage(damage, gameObject)) return;

        nextHitTime = Time.time + cooldown;
        AudioManager.Play(contactSound);

        if (killSelfOnHit && ownHealth != null) ownHealth.TakeDamage(ownHealth.Max * 10f, target.gameObject, false);
    }
}
