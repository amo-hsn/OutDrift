// PickupGlow.cs
// Purpose: makes a pickup easy to spot from far away. A soft additive halo always faces the
//          camera, and the halo and the pickup's point light pulse together.
// Attach to: every pickup prefab root (Crystal, Crystal Cluster, Repair Kit, Power ...), under Pickups.
//            The builder adds a child quad called "Halo" and a child Light called "Glow".
// Required: a child Renderer for the halo (additive material) and, optionally, a child Light.
// Inspector: drag "Halo" into halo and "Glow" into glowLight. Starting values: pulseSpeed 3,
//            pulseAmount 0.25, haloSize 4 (metres).
using UnityEngine;

public class PickupGlow : MonoBehaviour
{
    [Header("Parts")]
    [Tooltip("Camera-facing quad with an additive glow material.")]
    [SerializeField] private Transform halo;
    [Tooltip("Point light that lights up nearby ships and rocks.")]
    [SerializeField] private Light glowLight;

    [Header("Look")]
    [Tooltip("Halo width and height in metres at the middle of the pulse.")]
    [SerializeField] private float haloSize = 4f;
    [Tooltip("Pulses per second (radians/second of the sine wave).")]
    [SerializeField] private float pulseSpeed = 3f;
    [Tooltip("How much the halo and light grow and shrink (0.25 = plus or minus 25%).")]
    [Range(0f, 0.9f)]
    [SerializeField] private float pulseAmount = 0.25f;

    private float baseIntensity;
    private float phase;
    private Camera cam;

    private void Awake()
    {
        if (glowLight != null) baseIntensity = glowLight.intensity;
        phase = Random.Range(0f, 6.283f);   // pickups next to each other don't pulse in step
    }

    private void LateUpdate()
    {
        float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed + phase) * pulseAmount;
        if (glowLight != null) glowLight.intensity = baseIntensity * pulse;
        if (halo == null) return;

        // Split-screen has two cameras; facing whichever is rendering would need a per-camera hook,
        // so face the main (or first) camera. Pickups only exist in Endless Run, which has one camera.
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        if (cam != null) halo.rotation = Quaternion.LookRotation(halo.position - cam.transform.position, cam.transform.up);
        halo.localScale = Vector3.one * haloSize * pulse;
    }
}
