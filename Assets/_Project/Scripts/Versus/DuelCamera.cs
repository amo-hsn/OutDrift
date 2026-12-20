using UnityEngine;

// =============================================================
// DuelCamera
// PURPOSE: One player's half of the split screen in Versus. A chase camera
//          that stays behind and a little above its own ship and turns with
//          it (it is not locked onto the opponent; the HUD marks where the
//          rival is). It shakes when its own ship is hit.
// ATTACH TO: Player 1 Camera (Viewport Rect X 0, W 0.5) and
//            Player 2 Camera (Viewport Rect X 0.5, W 0.5) in VersusArena.
// SLOTS: Ship = this player's ship, Opponent = the other ship (kept for reference).
// =============================================================
[RequireComponent(typeof(Camera))]
public class DuelCamera : MonoBehaviour
{
    [SerializeField] private Transform ship;
    [SerializeField] private Transform opponent;
    [SerializeField] private float distanceBehind = 10f;
    [SerializeField] private float height = 3.5f;
    [Tooltip("How far ahead of the ship the camera looks.")]
    [SerializeField] private float lookAhead = 22f;
    [SerializeField] private float smoothing = 7f;
    [SerializeField] private float shakeDecay = 3f;

    private float shake;

    public void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void LateUpdate()
    {
        if (ship == null) return;

        // A chase camera behind this player's own ship: it turns when the ship turns.
        Vector3 fwd = ship.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();

        Vector3 wantedPos = ship.position - fwd * distanceBehind + Vector3.up * height;
        transform.position = Vector3.Lerp(transform.position, wantedPos, 1f - Mathf.Exp(-smoothing * Time.deltaTime));

        Vector3 lookAt = ship.position + fwd * lookAhead + Vector3.up * 1f;
        Quaternion want = Quaternion.LookRotation(lookAt - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-smoothing * 1.5f * Time.deltaTime));

        if (shake > 0f)
        {
            transform.position += Random.insideUnitSphere * shake;
            shake = Mathf.Max(0f, shake - shakeDecay * Time.deltaTime);
        }
    }

    /// <summary>Jumps straight to the right spot (round start).</summary>
    public void Snap()
    {
        shake = 0f;
        float s = smoothing;
        smoothing = 1000f;
        LateUpdate();
        smoothing = s;
    }
}
