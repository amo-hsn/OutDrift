using UnityEngine;

// =============================================================
// LaserFence
// PURPOSE: The old laser beams across the Defense Wall gap switch on and off
//          together (1.6 s on, 1.6 s off). Half a second before switching on
//          they flicker, so the player can time the gap (a fair, readable warning).
// ATTACH TO: Defense Wall prefab root (EndlessRun).
// SLOTS: Beams = the Laser 1 to Laser 4 children of the model. Each has a
//        trigger collider; the damage comes from DamageOnContact on the root.
// =============================================================
public class LaserFence : MonoBehaviour
{
    [SerializeField] private GameObject[] beams = new GameObject[0];
    [SerializeField] private Light beamLight;
    [SerializeField] private float onTime = 1.6f;
    [SerializeField] private float offTime = 1.6f;
    [SerializeField] private float warningTime = 0.5f;

    private Collider[] colliders;
    private Renderer[] renderers;
    private float cycleStart;

    void Awake()
    {
        colliders = new Collider[beams.Length];
        renderers = new Renderer[beams.Length];
        for (int i = 0; i < beams.Length; i++)
        {
            if (beams[i] == null) continue;
            colliders[i] = beams[i].GetComponent<Collider>();
            renderers[i] = beams[i].GetComponent<Renderer>();
        }
    }

    void OnEnable() => cycleStart = Time.time + Random.Range(0f, onTime + offTime);

    void Update()
    {
        float t = Mathf.Repeat(Time.time - cycleStart, onTime + offTime);
        bool on = t < onTime;
        bool warning = !on && t > onTime + offTime - warningTime;
        bool visible = on || (warning && Mathf.Repeat(Time.time * 16f, 1f) > 0.5f);

        for (int i = 0; i < beams.Length; i++)
        {
            if (colliders[i] != null) colliders[i].enabled = on;
            if (renderers[i] != null) renderers[i].enabled = visible;
        }
        if (beamLight != null) beamLight.enabled = visible;
    }
}
