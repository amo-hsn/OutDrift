using UnityEngine;

// =============================================================
// DroneBot
// PURPOSE: The small helper robots that abilities spawn.
//          Hunter mode (Hunter Drones): seeks the nearest enemy and explodes
//            on it for 6 damage; disappears after 8 s.
//          Wingman mode (Wingman Bot): flies beside its owner for 15 s and
//            shoots the nearest enemy 3 times per second.
// ATTACH TO: Hunter Drone prefab and Wingman Bot prefab.
// NEEDS: nothing else; it moves itself with its transform.
// =============================================================
public class DroneBot : MonoBehaviour
{
    public enum Mode { Hunter, Wingman }

    [Header("Hunter")]
    [SerializeField] private float hunterSpeed = 45f;
    [SerializeField] private float hunterTurnRate = 240f;
    [SerializeField] private float hunterDamage = 6f;
    [SerializeField] private float hunterBlastRadius = 3f;
    [SerializeField] private float hunterLifetime = 8f;

    [Header("Wingman")]
    [SerializeField] private float wingmanLifetime = 15f;
    [SerializeField] private Vector3 wingmanOffset = new Vector3(4f, 1.5f, -1f);
    [SerializeField] private float followSmoothing = 6f;
    [SerializeField] private GameObject shotPrefab;
    [SerializeField] private Transform muzzle;
    [SerializeField] private float shotsPerSecond = 3f;
    [SerializeField] private float shotDamage = 1f;
    [SerializeField] private float shootRange = 120f;

    [Header("Effects")]
    [SerializeField] private GameObject explosionPrefab;

    private Mode mode;
    private GameObject owner;
    private Team team;
    private Transform lockTarget;
    private Transform target;
    private float dieAt;
    private float nextShot;
    private int index;

    public void Launch(GameObject ownerShip, Team ownerTeam, Mode botMode, int botIndex, Transform forcedTarget)
    {
        owner = ownerShip;
        team = ownerTeam;
        mode = botMode;
        index = botIndex;
        lockTarget = forcedTarget;
        target = forcedTarget;
        dieAt = Time.time + (mode == Mode.Hunter ? hunterLifetime : wingmanLifetime);
        nextShot = Time.time + 0.5f;
    }

    void Update()
    {
        if (Time.time >= dieAt || owner == null)
        {
            Finish(false);
            return;
        }
        if (mode == Mode.Hunter) UpdateHunter();
        else UpdateWingman();
    }

    void FindTarget()
    {
        if (lockTarget != null && lockTarget.gameObject.activeInHierarchy)
        {
            target = lockTarget;
            return;
        }
        Health h = CombatUtil.FindNearestEnemy(team, transform.position, shootRange * 1.5f, Vector3.zero);
        target = h != null ? h.transform : null;
    }

    void UpdateHunter()
    {
        if (target == null || !target.gameObject.activeInHierarchy) FindTarget();

        Vector3 dir = transform.forward;
        if (target != null)
        {
            Health th = target.GetComponentInParent<Health>();
            Vector3 aim = th != null ? th.AimPoint : target.position;
            dir = aim - transform.position;
            if (dir.magnitude < 1.8f)
            {
                Finish(true);
                return;
            }
        }
        // Small weave per drone so the three do not stack on top of each other.
        dir += transform.right * Mathf.Sin(Time.time * 6f + index * 2f) * 0.3f;
        Quaternion want = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, hunterTurnRate * Time.deltaTime);
        transform.position += transform.forward * hunterSpeed * Time.deltaTime;
    }

    void UpdateWingman()
    {
        Transform o = owner.transform;
        Vector3 wanted = o.position + o.right * wingmanOffset.x + o.up * wingmanOffset.y + o.forward * wingmanOffset.z;
        transform.position = Vector3.Lerp(transform.position, wanted, 1f - Mathf.Exp(-followSmoothing * Time.deltaTime));

        if (target == null || !target.gameObject.activeInHierarchy) FindTarget();
        Vector3 look = target != null ? target.position - transform.position : o.forward;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-8f * Time.deltaTime));

        if (target == null || Time.time < nextShot) return;
        if (Vector3.Distance(transform.position, target.position) > shootRange) return;

        nextShot = Time.time + 1f / shotsPerSecond;
        Transform from = muzzle != null ? muzzle : transform;
        GameObject go = ObjectPool.Get(shotPrefab, from.position, Quaternion.LookRotation(target.position - from.position));
        Projectile p = go != null ? go.GetComponent<Projectile>() : null;
        if (p != null) p.Launch(owner, team, shotDamage);
    }

    void Finish(bool explode)
    {
        if (explode)
        {
            CombatUtil.Explode(transform.position, hunterBlastRadius, hunterDamage, team, owner);
            AudioManager.Play(Sfx.ExplosionSmall);
        }
        if (explosionPrefab != null) ObjectPool.Get(explosionPrefab, transform.position, Quaternion.identity);
        ObjectPool.Release(gameObject);
    }
}
