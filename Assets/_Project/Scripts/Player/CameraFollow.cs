using UnityEngine;

// =============================================================
// CameraFollow
// PURPOSE: The Endless Run chase camera. It is locked behind and above the
//          ship and follows every sideways and up-down move, so the ship stays
//          in the same spot on screen and the world moves around it. It leans
//          a little into turns, widens the field of view as the world speeds
//          up, and can shake on hits and explosions.
// ATTACH TO: Main Camera (EndlessRun).
// SLOTS: Target = Player.
// =============================================================
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 3.6f, -13f);
    [Tooltip("0 = camera stays in the middle, 1 = camera follows the ship completely.")]
    [SerializeField, Range(0f, 1f)] private float followAmount = 1f;
    [SerializeField] private float lookAhead = 30f;
    [Tooltip("How tightly the camera sticks to the ship. Higher = tighter.")]
    [SerializeField] private float smoothing = 14f;
    [Tooltip("Degrees the camera leans when the ship slides sideways at full speed.")]
    [SerializeField] private float leanAngle = 6f;

    [Header("Speed feel")]
    [SerializeField] private float baseFov = 65f;
    [SerializeField] private float fastFov = 78f;
    [SerializeField] private float fovSpeedLow = 30f;
    [SerializeField] private float fovSpeedHigh = 90f;

    [Header("Shake")]
    [SerializeField] private float shakeDecay = 3f;

    private Camera cam;
    private float shake;
    private Vector3 smoothedCenter;
    private Vector3 lastCenter;
    private float lean;

    public Transform Target { get => target; set => target = value; }

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (target != null) lastCenter = smoothedCenter = Center();
    }

    Vector3 Center() => new Vector3(target.position.x * followAmount, target.position.y * followAmount, target.position.z);

    /// <summary>Adds screen shake. 0.3 for a hit, 0.6 for a big explosion.</summary>
    public void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void LateUpdate()
    {
        if (target == null) return;

        smoothedCenter = Vector3.Lerp(smoothedCenter, Center(), 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        // Lean into sideways movement (about 16 m/s is full steering speed).
        float side = Time.deltaTime > 0f ? (smoothedCenter.x - lastCenter.x) / Time.deltaTime : 0f;
        lastCenter = smoothedCenter;
        lean = Mathf.Lerp(lean, Mathf.Clamp(-side / 16f, -1f, 1f) * leanAngle, 1f - Mathf.Exp(-5f * Time.deltaTime));
        Vector3 pos = smoothedCenter + offset;
        Vector3 lookAt = smoothedCenter + Vector3.forward * lookAhead + Vector3.up * offset.y * 0.3f;

        if (shake > 0f)
        {
            pos += Random.insideUnitSphere * shake;
            shake = Mathf.Max(0f, shake - shakeDecay * Time.deltaTime);
        }

        transform.position = pos;
        transform.rotation = Quaternion.LookRotation(lookAt - pos, Vector3.up) * Quaternion.Euler(0f, 0f, lean);

        float t = Mathf.InverseLerp(fovSpeedLow, fovSpeedHigh, GameManager.WorldSpeed);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(baseFov, fastFov, t), 1f - Mathf.Exp(-3f * Time.deltaTime));
    }
}
