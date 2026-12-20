using UnityEngine;

// =============================================================
// Mine
// PURPOSE: The Mines ability (Versus). A mine floats where it was dropped,
//          arms after 0.5 s (its light starts blinking faster), and explodes
//          when an enemy ship comes within 5 m: 12 damage in a 5 m blast.
//          Mines disappear after 20 s.
// ATTACH TO: Mine prefab.
// =============================================================
public class Mine : MonoBehaviour
{
    [SerializeField] private float armDelay = 0.5f;
    [SerializeField] private float triggerRadius = 5f;
    [SerializeField] private float blastRadius = 5f;
    [SerializeField] private float damage = 12f;
    [SerializeField] private float lifetime = 20f;
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private Light blinkLight;
    [SerializeField] private Transform visual;

    private GameObject owner;
    private Team team;
    private float armedAt;
    private float dieAt;
    private float nextCheck;

    public void Arm(GameObject dropper, Team dropperTeam)
    {
        owner = dropper;
        team = dropperTeam;
        armedAt = Time.time + armDelay;
        dieAt = Time.time + lifetime;
    }

    void OnEnable()
    {
        armedAt = Time.time + armDelay;
        dieAt = Time.time + lifetime;
    }

    void Update()
    {
        if (visual != null) visual.Rotate(20f * Time.deltaTime, 35f * Time.deltaTime, 0f);

        bool armed = Time.time >= armedAt;
        if (blinkLight != null)
        {
            float speed = armed ? 6f : 1.5f;
            blinkLight.enabled = Mathf.Repeat(Time.time * speed, 1f) > 0.5f;
        }

        if (Time.time >= dieAt)
        {
            ObjectPool.Release(gameObject);
            return;
        }
        if (!armed || Time.time < nextCheck) return;
        nextCheck = Time.time + 0.1f;

        Health h = CombatUtil.FindNearestEnemy(team, transform.position, triggerRadius, Vector3.zero);
        if (h != null) Explode();
    }

    void Explode()
    {
        CombatUtil.Explode(transform.position, blastRadius, damage, team, owner);
        if (explosionPrefab != null) ObjectPool.Get(explosionPrefab, transform.position, Quaternion.identity);
        AudioManager.Play(Sfx.ExplosionSmall);
        ObjectPool.Release(gameObject);
    }
}
