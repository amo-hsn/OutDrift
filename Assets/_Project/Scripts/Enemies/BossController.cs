using System;
using System.Collections;
using UnityEngine;

// =============================================================
// BossController
// PURPOSE: Flagship 2187, the boss warship of every 5th wave (started by the
//          WaveDirector). It flies in from far away, holds 55 m ahead and sways
//          side to side, fires a 5-shot spread every 2 s, and launches drones
//          every 6 s. It is defeated when all three glowing red weak points
//          (hangar mouth and the two front turrets) are destroyed. Each new
//          boss has 25% more hull than the last.
// ATTACH TO: Enemy Boss prefab root (EndlessRun).
// NEEDS: Rigidbody (Is Kinematic ON). Each Weak Point child has its own
//        Health (team Enemy, Death Mode: Deactivate) and a trigger collider.
// =============================================================
public class BossController : MonoBehaviour
{
    [Header("Weak points (the three engines)")]
    [SerializeField] private Health[] weakPoints = new Health[0];
    [SerializeField] private float weakPointBaseHealth = 15f;
    [SerializeField, Range(0f, 1f)] private float healthGrowthPerBoss = 0.25f;

    [Header("Movement")]
    [SerializeField] private float holdDistance = 55f;
    [SerializeField] private float entrySpeed = 40f;
    [SerializeField] private Vector2 swayAmount = new Vector2(7f, 3f);
    [SerializeField] private float swaySpeed = 0.5f;

    [Header("Attacks")]
    [SerializeField] private GameObject shotPrefab;
    [SerializeField] private Transform[] spreadMuzzles = new Transform[0];
    [SerializeField] private float spreadInterval = 2f;
    [SerializeField, Min(1)] private int shotsPerSpread = 5;
    [SerializeField] private float spreadAngle = 30f;
    [SerializeField] private float shotDamage = 10f;
    [SerializeField] private GameObject dronePrefab;
    [SerializeField] private Transform droneBay;
    [SerializeField] private float droneInterval = 6f;

    [Header("Death")]
    [SerializeField] private GameObject bigExplosionPrefab;

    public event Action<BossController> Defeated;
    public bool IsDefeated { get; private set; }
    public float HealthFraction
    {
        get
        {
            float now = 0f, max = 0f;
            foreach (Health h in weakPoints)
            {
                if (h == null) continue;
                max += h.Max;
                if (h.gameObject.activeInHierarchy && !h.IsDead) now += h.Current;
            }
            return max > 0f ? now / max : 0f;
        }
    }

    private Rigidbody rb;
    private bool arrived;
    private float nextSpread, nextDrones;
    private float swayTime;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    /// <summary>bossNumber 1 = first boss of the run, 2 = second, and so on.</summary>
    public void Begin(int bossNumber)
    {
        IsDefeated = false;
        arrived = false;
        swayTime = 0f;
        float hp = weakPointBaseHealth * (1f + healthGrowthPerBoss * Mathf.Max(0, bossNumber - 1));
        foreach (Health h in weakPoints)
        {
            if (h == null) continue;
            h.gameObject.SetActive(true);
            h.SetMaxHealth(hp);
        }
    }

    void FixedUpdate()
    {
        if (IsDefeated) return;
        float dt = Time.fixedDeltaTime;
        Vector3 pos = rb.position;

        if (!arrived)
        {
            pos.z = Mathf.MoveTowards(pos.z, holdDistance, entrySpeed * dt);
            if (Mathf.Abs(pos.z - holdDistance) < 0.5f)
            {
                arrived = true;
                nextSpread = Time.time + 1f;
                nextDrones = Time.time + 3f;
            }
        }
        else
        {
            swayTime += dt;
            pos.x = Mathf.Sin(swayTime * swaySpeed * Mathf.PI * 2f * 0.5f) * swayAmount.x;
            pos.y = Mathf.Sin(swayTime * swaySpeed * Mathf.PI * 2f) * swayAmount.y;
            if (Time.time >= nextSpread) FireSpread();
            if (Time.time >= nextDrones) LaunchDrones();
        }
        rb.MovePosition(pos);

        if (AllWeakPointsDown()) StartCoroutine(DefeatRoutine());
    }

    bool AllWeakPointsDown()
    {
        foreach (Health h in weakPoints)
        {
            if (h != null && h.gameObject.activeInHierarchy && !h.IsDead) return false;
        }
        return weakPoints.Length > 0;
    }

    void FireSpread()
    {
        nextSpread = Time.time + spreadInterval;
        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        foreach (Transform m in spreadMuzzles)
        {
            if (m == null) continue;
            Vector3 aim = player != null ? (player.position - m.position).normalized : Vector3.back;
            for (int i = 0; i < shotsPerSpread; i++)
            {
                float a = shotsPerSpread == 1 ? 0f : Mathf.Lerp(-spreadAngle * 0.5f, spreadAngle * 0.5f, i / (float)(shotsPerSpread - 1));
                Quaternion rot = Quaternion.AngleAxis(a, Vector3.up) * Quaternion.LookRotation(aim);
                GameObject go = ObjectPool.Get(shotPrefab, m.position, rot);
                Projectile p = go != null ? go.GetComponent<Projectile>() : null;
                if (p != null) p.Launch(gameObject, Team.Enemy, shotDamage);
            }
        }
        AudioManager.Play(Sfx.EnemyShot);
    }

    void LaunchDrones()
    {
        nextDrones = Time.time + droneInterval;
        Vector3 from = droneBay != null ? droneBay.position : transform.position;
        for (int i = 0; i < 3; i++)
        {
            Vector3 offset = new Vector3((i - 1) * 4f, -2f, 0f);
            ObjectPool.Get(dronePrefab, from + offset, Quaternion.Euler(0f, 180f, 0f));
        }
    }

    IEnumerator DefeatRoutine()
    {
        IsDefeated = true;
        Defeated?.Invoke(this);
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = transform.position + UnityEngine.Random.insideUnitSphere * 10f;
            if (bigExplosionPrefab != null) ObjectPool.Get(bigExplosionPrefab, p, Quaternion.identity);
            AudioManager.Play(Sfx.ExplosionLarge);
            yield return new WaitForSeconds(0.15f);
        }
        ObjectPool.Release(gameObject);
    }
}
