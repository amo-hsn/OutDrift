using System.Collections.Generic;
using UnityEngine;

// =============================================================
// ObjectPool
// PURPOSE: Reuses objects (shots, enemies, meteors, pickups, explosions)
//          instead of creating and destroying them all the time. Creating
//          objects every frame causes stutters in an endless runner.
// ATTACH TO: Managers > Object Pool (one per scene: EndlessRun and VersusArena).
// HOW TO USE FROM CODE:
//   GameObject shot = ObjectPool.Get(shotPrefab, position, rotation);
//   ObjectPool.Release(shot);   // instead of Destroy
// If no ObjectPool is in the scene, Get falls back to Instantiate and
// Release falls back to Destroy, so prefabs still work when tested alone.
// =============================================================
public class ObjectPool : MonoBehaviour
{
    [System.Serializable]
    public class PrewarmEntry
    {
        public GameObject prefab;
        [Min(0)] public int count = 10;
    }

    public static ObjectPool Instance { get; private set; }

    [Header("Create these at scene start so the first waves do not stutter")]
    [SerializeField] private List<PrewarmEntry> prewarm = new List<PrewarmEntry>();

    private readonly Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();

    void Awake()
    {
        Instance = this;
        foreach (PrewarmEntry entry in prewarm)
        {
            if (entry.prefab == null) continue;
            for (int i = 0; i < entry.count; i++)
            {
                GameObject go = Create(entry.prefab);
                go.SetActive(false);
                Queue(entry.prefab).Enqueue(go);
            }
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Takes an object out of the pool (or makes a new one) at a position and rotation.</summary>
    public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;
        if (Instance == null) return Instantiate(prefab, position, rotation);
        return Instance.Spawn(prefab, position, rotation);
    }

    /// <summary>Puts an object back into the pool. Safe to call on objects that were never pooled.</summary>
    public static void Release(GameObject go)
    {
        if (go == null || !go.activeSelf) return;
        PooledObject tag = go.GetComponent<PooledObject>();
        if (Instance == null || tag == null || tag.SourcePrefab == null)
        {
            Destroy(go);
            return;
        }
        go.SetActive(false);
        go.transform.SetParent(Instance.transform, false);
        Instance.Queue(tag.SourcePrefab).Enqueue(go);
    }

    GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        Queue<GameObject> q = Queue(prefab);
        GameObject go = null;
        while (q.Count > 0 && go == null) go = q.Dequeue();   // skip objects destroyed by scene changes
        if (go == null) go = Create(prefab);

        go.transform.SetParent(null, false);
        go.transform.SetPositionAndRotation(position, rotation);
        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.position = position;
            rb.rotation = rotation;
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
        go.SetActive(true);
        return go;
    }

    GameObject Create(GameObject prefab)
    {
        GameObject go = Instantiate(prefab, transform);
        go.name = prefab.name;
        PooledObject tag = go.GetComponent<PooledObject>();
        if (tag == null) tag = go.AddComponent<PooledObject>();
        tag.SourcePrefab = prefab;
        return go;
    }

    Queue<GameObject> Queue(GameObject prefab)
    {
        if (!pools.TryGetValue(prefab, out Queue<GameObject> q))
        {
            q = new Queue<GameObject>();
            pools.Add(prefab, q);
        }
        return q;
    }
}
