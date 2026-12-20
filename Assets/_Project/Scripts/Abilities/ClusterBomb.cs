using UnityEngine;

// =============================================================
// ClusterBomb
// PURPOSE: The Cluster Bomb ability. A bomb flies ahead for one second,
//          then bursts into 8 bomblets that spread out in a cone and each
//          explode on contact (5 damage in a 4 m blast).
// ATTACH TO: Cluster Bomb prefab (the bomb itself).
// NEEDS: Rigidbody (Is Kinematic ON). The Bomblet prefab uses Projectile
//        with Explosion Radius 4.
// =============================================================
[RequireComponent(typeof(Rigidbody))]
public class ClusterBomb : MonoBehaviour
{
    [SerializeField] private float speed = 40f;
    [SerializeField] private float fuseTime = 1f;
    [SerializeField] private GameObject bombletPrefab;
    [SerializeField, Min(1)] private int bombletCount = 8;
    [SerializeField, Range(0f, 60f)] private float spreadAngle = 25f;
    [SerializeField] private float spinSpeed = 540f;
    [SerializeField] private Transform visual;

    private Rigidbody rb;
    private float burstAt;
    private GameObject owner;
    private Team team;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    public void Launch(GameObject shooter, Team shooterTeam)
    {
        owner = shooter;
        team = shooterTeam;
        burstAt = Time.time + fuseTime;
    }

    void FixedUpdate()
    {
        rb.MovePosition(rb.position + transform.forward * speed * Time.fixedDeltaTime);
        if (Time.time >= burstAt) Burst();
    }

    void Update()
    {
        if (visual != null) visual.Rotate(0f, 0f, spinSpeed * Time.deltaTime, Space.Self);
    }

    void Burst()
    {
        for (int i = 0; i < bombletCount; i++)
        {
            float around = i * 360f / bombletCount;
            Quaternion rot = transform.rotation * Quaternion.Euler(0f, 0f, around) * Quaternion.Euler(spreadAngle, 0f, 0f);
            GameObject go = ObjectPool.Get(bombletPrefab, transform.position, rot);
            Projectile p = go != null ? go.GetComponent<Projectile>() : null;
            if (p != null) p.Launch(owner, team);
        }
        AudioManager.Play(Sfx.ExplosionSmall);
        ObjectPool.Release(gameObject);
    }
}
