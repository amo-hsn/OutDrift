using UnityEngine;

// =============================================================
// PooledObject
// PURPOSE: Remembers which prefab a pooled object came from, and can send
//          the object back to the pool by itself after a set time
//          (used by explosions and other short effects).
// ATTACH TO: Explosion Small, Explosion Large, Hit Spark and Pickup Burst
//            prefabs (Prefabs/Effects; set Lifetime).
//            The ObjectPool also adds it automatically to anything it creates.
// =============================================================
public class PooledObject : MonoBehaviour
{
    [Tooltip("Seconds before this object returns to the pool by itself. 0 = never (another script releases it).")]
    [SerializeField, Min(0f)] private float lifetime = 0f;

    public GameObject SourcePrefab { get; set; }

    private float releaseAt;

    void OnEnable()
    {
        releaseAt = lifetime > 0f ? Time.time + lifetime : float.MaxValue;
    }

    void Update()
    {
        if (Time.time >= releaseAt) ObjectPool.Release(gameObject);
    }
}
