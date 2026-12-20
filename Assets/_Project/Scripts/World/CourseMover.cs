using UnityEngine;

// =============================================================
// CourseMover
// PURPOSE: Moves an object toward the player at the current world speed,
//          which is what makes the ship look like it flies forward.
//          When the object passes behind the camera it goes back to the pool.
// ATTACH TO: every Endless Run prefab that is part of the course: obstacles,
//            meteors, pickups and scenery (Crystal Rock, Space Rock).
//            (Enemies and the boss move themselves with EnemyAI and BossController.)
// NOTES: Objects with a kinematic Rigidbody are moved with MovePosition.
//        Meteors (non-kinematic Rigidbody) move themselves in SpaceRock;
//        here they only get recycled.
// =============================================================
public class CourseMover : MonoBehaviour
{
    [Tooltip("1 = moves with the course. Lower for far background decor (parallax).")]
    [SerializeField, Min(0f)] private float speedMultiplier = 1f;
    [Tooltip("Recycle the object once it is this far behind the player (negative Z).")]
    [SerializeField] private float despawnZ = -40f;

    private Rigidbody rb;

    void Awake() => rb = GetComponent<Rigidbody>();

    void FixedUpdate()
    {
        float step = GameManager.WorldSpeed * speedMultiplier * Time.fixedDeltaTime;

        if (rb != null)
        {
            if (rb.isKinematic) rb.MovePosition(rb.position + Vector3.back * step);
        }
        else
        {
            transform.position += Vector3.back * step;
        }

        if (transform.position.z < despawnZ) ObjectPool.Release(gameObject);
    }
}
