using System.Collections.Generic;
using UnityEngine;

// =============================================================
// ArenaPickupSpawner
// PURPOSE: Places an energy crystal somewhere in the Versus arena every
//          8 seconds (up to 3 at once), always toward the middle so both
//          players can race for it. Grabbing one gives +15 energy.
// ATTACH TO: Managers > Arena Pickups (VersusArena).
// SLOTS: Crystal Prefab = the Crystal pickup prefab (Prefabs/Pickups).
// =============================================================
public class ArenaPickupSpawner : MonoBehaviour
{
    [SerializeField] private GameObject crystalPrefab;
    [SerializeField] private float interval = 8f;
    [SerializeField, Min(1)] private int maxAtOnce = 3;
    [SerializeField] private float spawnRadius = 35f;
    [SerializeField] private float heightRange = 12f;

    private readonly List<GameObject> active = new List<GameObject>();
    private float timer;

    /// <summary>Turned on by the DuelManager while a round is being fought.</summary>
    public bool Running { get; set; }

    void Update()
    {
        if (!Running) return;
        active.RemoveAll(go => go == null || !go.activeInHierarchy);
        timer += Time.deltaTime;
        if (timer < interval || active.Count >= maxAtOnce) return;
        timer = 0f;

        Vector2 c = Random.insideUnitCircle * spawnRadius;
        Vector3 pos = transform.position + new Vector3(c.x, Random.Range(-heightRange, heightRange), c.y);
        GameObject go = ObjectPool.Get(crystalPrefab, pos, Quaternion.identity);
        if (go != null) active.Add(go);
    }

    /// <summary>Removes every crystal (between rounds).</summary>
    public void Clear()
    {
        foreach (GameObject go in active) if (go != null && go.activeInHierarchy) ObjectPool.Release(go);
        active.Clear();
        timer = 0f;
    }
}
