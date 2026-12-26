// =============================================================
// ProbeRefresher
// PURPOSE: Keeps a realtime reflection probe up to date without the cost of
//          rendering it every frame (this runs in a browser): it follows a
//          target and re-renders every few seconds, one face at a time, so
//          metal hulls, canopies and crystals reflect the nebula and the
//          wrecks nearby. An interval of 0 renders it once at the start.
// ATTACH TO: Atmosphere > Reflection Probe (Endless Run and Versus Arena).
// REQUIRED: ReflectionProbe set to Realtime, refresh "Via scripting".
// =============================================================
using UnityEngine;

[RequireComponent(typeof(ReflectionProbe))]
public class ProbeRefresher : MonoBehaviour
{
    [SerializeField] private Transform follow;
    [Tooltip("Seconds between updates. 0 = render once at the start.")]
    [SerializeField] private float interval = 1.5f;

    ReflectionProbe probe;
    float next;

    void Start()
    {
        probe = GetComponent<ReflectionProbe>();
        if (follow == null && Camera.main != null) follow = Camera.main.transform;
        probe.RenderProbe();
        next = Time.unscaledTime + interval;
    }

    void LateUpdate()
    {
        if (follow != null && interval > 0f) transform.position = follow.position;
        if (interval > 0f && Time.unscaledTime >= next)
        {
            probe.RenderProbe();
            next = Time.unscaledTime + interval;
        }
    }
}
