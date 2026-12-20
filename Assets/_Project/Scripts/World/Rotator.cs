using UnityEngine;

// =============================================================
// Rotator
// PURPOSE: Slowly turns an object, or sways it gently around its starting
//          angle, and can bob it up and down. Decoration only: the ship on the
//          Main Menu (sway + hover), crystal rocks and drifting space rocks (spin).
// ATTACH TO: Menu Ship > Turntable (MainMenu), the Crystal Rock and Space Rock prefabs
//            (EndlessRun and VersusArena).
// =============================================================
public class Rotator : MonoBehaviour
{
    [SerializeField] private Vector3 degreesPerSecond = new Vector3(0f, 20f, 0f);
    [SerializeField] private Space space = Space.Self;
    [Tooltip("Keep turning while the game is paused (menus).")]
    [SerializeField] private bool ignorePause = true;
    [Tooltip("Up-and-down hover in metres. 0 = no hover.")]
    [SerializeField] private float bobHeight = 0f;
    [SerializeField] private float bobSpeed = 1f;
    [Tooltip("Gentle back-and-forth turn (degrees, yaw and roll) around the starting angle. 0 = off.")]
    [SerializeField] private float swayDegrees = 0f;
    [SerializeField] private float swaySpeed = 0.5f;

    private Vector3 start;
    private Quaternion startRotation;
    private bool started;

    void OnEnable()
    {
        if (!started) { start = transform.localPosition; startRotation = transform.localRotation; started = true; }
    }

    void Update()
    {
        float dt = ignorePause ? Time.unscaledDeltaTime : Time.deltaTime;
        transform.Rotate(degreesPerSecond * dt, space);
        if (swayDegrees > 0f)
        {
            float t0 = ignorePause ? Time.unscaledTime : Time.time;
            transform.localRotation = startRotation * Quaternion.Euler(Mathf.Sin(t0 * swaySpeed * 0.6f) * swayDegrees * 0.3f,
                Mathf.Sin(t0 * swaySpeed) * swayDegrees, Mathf.Sin(t0 * swaySpeed * 0.8f + 1f) * swayDegrees * 0.5f);
        }
        if (bobHeight > 0f)
        {
            float t = ignorePause ? Time.unscaledTime : Time.time;
            transform.localPosition = start + Vector3.up * Mathf.Sin(t * bobSpeed) * bobHeight;
        }
    }
}
