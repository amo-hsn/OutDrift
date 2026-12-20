using UnityEngine;

// =============================================================
// LootDrop
// PURPOSE: What an enemy or meteor leaves behind when it is destroyed in
//          Endless Run: crystals (sometimes a Crystal Cluster worth 5) and,
//          by chance, a power-up picked by weight (Fire Rate, Spread, Shield,
//          Power Shot, Laser, Repair). Repair Kits become more likely when the
//          player's health is low, so a struggling player gets help.
//          Drops only count when the player destroyed it (not when it flew away).
// ATTACH TO: Enemy Drone, Enemy Fighter, Enemy Kamikaze, Enemy Gunship,
//            Meteor Medium and Meteor Large prefabs (EndlessRun).
// NEEDS: Health on the same object.
// =============================================================
[RequireComponent(typeof(Health))]
public class LootDrop : MonoBehaviour
{
    [System.Serializable]
    public class PowerUpEntry
    {
        public GameObject prefab;
        [Min(0f)] public float weight = 1f;
        [Tooltip("Repair Kit: weight is multiplied by up to 3x when the player's hull is low.")]
        public bool isRepair;
    }

    [Header("Crystals")]
    [SerializeField] private GameObject crystalPrefab;
    [SerializeField] private GameObject clusterPrefab;
    [SerializeField, Range(0f, 1f)] private float crystalChance = 0.5f;
    [SerializeField] private Vector2Int crystalCount = new Vector2Int(1, 2);
    [SerializeField, Range(0f, 1f)] private float clusterChance = 0f;

    [Header("Power-ups")]
    [SerializeField, Range(0f, 1f)] private float powerUpChance = 0f;
    [SerializeField] private PowerUpEntry[] powerUps = new PowerUpEntry[0];

    private Health health;

    void Awake() => health = GetComponent<Health>();
    void OnEnable() => Health.AnyDied += OnDied;
    void OnDisable() => Health.AnyDied -= OnDied;

    void OnDied(Health victim, GameObject source)
    {
        if (victim != health) return;
        if (!CombatUtil.TryGetTeam(source, out Team team) || (team != Team.Player1 && team != Team.Player2)) return;
        Vector3 at = transform.position;

        if (Random.value < crystalChance && crystalPrefab != null)
        {
            int n = Random.Range(crystalCount.x, crystalCount.y + 1);
            for (int i = 0; i < n; i++) Spawn(crystalPrefab, at + Random.insideUnitSphere * 1.5f);
        }
        if (clusterPrefab != null && Random.value < clusterChance) Spawn(clusterPrefab, at + Vector3.up * 1.5f);
        if (powerUps.Length > 0 && Random.value < powerUpChance)
        {
            GameObject pick = PickPowerUp();
            if (pick != null) Spawn(pick, at + Vector3.down * 1.2f);
        }
    }

    GameObject PickPowerUp()
    {
        float lowHull = 1f;
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.PlayerHealth != null) lowHull = Mathf.Lerp(3f, 1f, gm.PlayerHealth.Fraction / 0.7f);
        float total = 0f;
        foreach (PowerUpEntry e in powerUps) if (e.prefab != null) total += e.weight * (e.isRepair ? lowHull : 1f);
        float roll = Random.value * total;
        foreach (PowerUpEntry e in powerUps)
        {
            if (e.prefab == null) continue;
            roll -= e.weight * (e.isRepair ? lowHull : 1f);
            if (roll <= 0f) return e.prefab;
        }
        return null;
    }

    static void Spawn(GameObject prefab, Vector3 pos)
    {
        // Keep drops inside the flight box so the player can always reach them.
        pos.x = Mathf.Clamp(pos.x, -11f, 11f);
        pos.y = Mathf.Clamp(pos.y, -6.5f, 6.5f);
        pos.z = Mathf.Max(pos.z, 25f);
        ObjectPool.Get(prefab, pos, Quaternion.identity);
    }
}
