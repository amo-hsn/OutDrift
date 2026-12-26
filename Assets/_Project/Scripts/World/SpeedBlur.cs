// =============================================================
// SpeedBlur
// PURPOSE: Scales URP motion blur with the run's speed and with Boost, so
//          meteors, wrecks and debris smear as they rush past. The player
//          ship stays sharp because the camera follows it, so its own motion
//          on screen is close to zero.
//          The HUD and reticle are screen UI, so they are never blurred.
// ATTACH TO: the Post Processing volume in the Endless Run scene.
// REQUIRED: Volume (with a profile that has Motion Blur).
// =============================================================
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Volume))]
public class SpeedBlur : MonoBehaviour
{
    [Header("Blur by speed")]
    [Tooltip("World speed (m/s) where the blur starts and where it is strongest.")]
    [SerializeField] private Vector2 speedRange = new Vector2(20f, 60f);
    [SerializeField] private float minIntensity = 0.03f;
    [SerializeField] private float maxIntensity = 0.15f;
    [Tooltip("Extra blur while boosting.")]
    [SerializeField] private float boostExtra = 0.08f;

    MotionBlur blur;
    EndlessShipController player;
    float current;

    void Start()
    {
        // .profile makes a runtime copy, so the saved settings asset is never changed.
        GetComponent<Volume>().profile.TryGet(out blur);
        player = FindFirstObjectByType<EndlessShipController>();
    }

    void Update()
    {
        if (blur == null) return;
        float t = Mathf.InverseLerp(speedRange.x, speedRange.y, GameManager.WorldSpeed);
        float wanted = Mathf.Lerp(minIntensity, maxIntensity, t) + (player != null && player.IsBoosting ? boostExtra : 0f);
        if (Time.timeScale == 0f) wanted = 0f;   // paused: no smear behind the menu
        current = Mathf.Lerp(current, wanted, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
        blur.intensity.value = current;
    }
}
