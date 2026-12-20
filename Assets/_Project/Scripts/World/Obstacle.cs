using UnityEngine;

// =============================================================
// Obstacle
// PURPOSE: Gets a pooled obstacle ready each time it is reused: switches
//          listed children back on, and can mirror or turn the obstacle so the
//          same prefab appears in different orientations. The WaveDirector
//          places obstacles in planned layouts, so mirroring is off by default.
// ATTACH TO: every Obstacle prefab root (Wrecked Cruiser, Broken Gate,
//            Old Mine, Defense Wall, Debris Field).
// NEEDS: Rigidbody (Is Kinematic ON), CourseMover, DamageOnContact,
//        trigger colliders on the solid parts. LAYER: Obstacle.
// =============================================================
public class Obstacle : MonoBehaviour
{
    [Tooltip("Children to switch back on when the obstacle is reused.")]
    [SerializeField] private GameObject[] resetChildren = new GameObject[0];
    [Tooltip("Randomly mirror left-right when spawned.")]
    [SerializeField] private bool randomFlipX = true;
    [Tooltip("Randomly turn around the forward axis in 90 degree steps.")]
    [SerializeField] private bool randomQuarterTurns = false;

    private Vector3 baseScale;

    void Awake() => baseScale = transform.localScale;

    void OnEnable()
    {
        foreach (GameObject child in resetChildren)
        {
            if (child != null) child.SetActive(true);
        }

        Vector3 s = baseScale;
        if (randomFlipX && Random.value < 0.5f) s.x = -s.x;
        transform.localScale = s;

        if (randomQuarterTurns)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, 90f * Random.Range(0, 4));
            transform.rotation = turn;
        }
    }
}
