using UnityEngine;

// =============================================================
// Rotator
// PURPOSE: Slowly turns an object and can bob it up and down. Decoration only:
//          the ship on the Main Menu, crystal rocks and drifting space rocks.
// ATTACH TO: Menu Ship (MainMenu), the Crystal Rock and Space Rock prefabs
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

    private Vector3 start;
    private bool started;

    void OnEnable()
    {
        if (!started) { start = transform.localPosition; started = true; }
    }

    void Update()
    {
        float dt = ignorePause ? Time.unscaledDeltaTime : Time.deltaTime;
        transform.Rotate(degreesPerSecond * dt, space);
        if (bobHeight > 0f)
        {
            float t = ignorePause ? Time.unscaledTime : Time.time;
            transform.localPosition = start + Vector3.up * Mathf.Sin(t * bobSpeed) * bobHeight;
        }
    }
}
