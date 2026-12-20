using UnityEngine;

// =============================================================
// DuelCamera
// PURPOSE: One player's half of the split screen in Versus. It stays
//          behind its own ship on the line toward the opponent, a little
//          above, and looks past the ship at the opponent, so both ships
//          are always on screen. It shakes when its own ship is hit.
// ATTACH TO: Player 1 Camera (Viewport Rect X 0, W 0.5) and
//            Player 2 Camera (Viewport Rect X 0.5, W 0.5) in VersusArena.
// SLOTS: Ship = this player's ship, Opponent = the other ship.
// =============================================================
[RequireComponent(typeof(Camera))]
public class DuelCamera : MonoBehaviour
{
    [SerializeField] private Transform ship;
    [SerializeField] private Transform opponent;
    [SerializeField] private float distanceBehind = 10f;
    [SerializeField] private float height = 3.5f;
    [Tooltip("0 = look at own ship, 1 = look at the opponent.")]
    [SerializeField, Range(0f, 1f)] private float lookBias = 0.65f;
    [SerializeField] private float smoothing = 7f;
    [SerializeField] private float shakeDecay = 3f;

    private float shake;

    public void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void LateUpdate()
    {
        if (ship == null || opponent == null) return;

        Vector3 toOpp = opponent.position - ship.position;
        Vector3 flat = new Vector3(toOpp.x, 0f, toOpp.z);
        if (flat.sqrMagnitude < 0.01f) flat = ship.forward;
        flat.Normalize();

        Vector3 wantedPos = ship.position - flat * distanceBehind + Vector3.up * height;
        transform.position = Vector3.Lerp(transform.position, wantedPos, 1f - Mathf.Exp(-smoothing * Time.deltaTime));

        Vector3 lookAt = Vector3.Lerp(ship.position, opponent.position, lookBias * Mathf.Clamp01(18f / Mathf.Max(1f, toOpp.magnitude) + 0.4f));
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
