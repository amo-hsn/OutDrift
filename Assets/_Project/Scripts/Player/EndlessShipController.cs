using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================
// EndlessShipController
// PURPOSE: Moves the player ship in Endless Run. The ship does not fly
//          forward itself: the course moves toward it. The player steers
//          left, right, up and down inside a 24 x 14 m flight box (W A S D,
//          or the mouse: the ship steers toward the cursor, like a virtual
//          stick around the middle of the screen), holds Boost (Left Shift)
//          to fly faster and fires (Space or left click). There is no fuel:
//          flying is unlimited. The model banks and pitches so it feels alive.
// ATTACH TO: Player (EndlessRun).
// NEEDS: Rigidbody (Is Kinematic ON, Interpolate), a solid Collider,
//        PlayerInputReader, Health, WeaponSystem, AbilityEffects.
// TAG / LAYER: tag "Player", layer "Player".
// =============================================================
[RequireComponent(typeof(Rigidbody))]
public class EndlessShipController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The child that holds the ship model. It tilts; the root does not.")]
    [SerializeField] private Transform model;
    [SerializeField] private ParticleSystem[] engineFlames;

    [Header("Steering")]
    [SerializeField, Min(1f)] private float steerSpeed = 16f;
    [Tooltip("How quickly the ship reaches full steering speed. Higher = snappier.")]
    [SerializeField, Min(0.1f)] private float acceleration = 9f;
    [Tooltip("Half of the flight box: 12 = 24 m wide, 7 = 14 m high.")]
    [SerializeField] private Vector2 boxHalfSize = new Vector2(12f, 7f);
    [Tooltip("Height of the middle of the flight box.")]
    [SerializeField] private float boxCenterY = 0f;

    [Header("Mouse steering")]
    [SerializeField] private bool mouseSteering = true;
    [Tooltip("Cursor distance from the middle of the screen (fraction of screen height) for full steering.")]
    [SerializeField] private float mouseRange = 0.3f;
    [SerializeField] private float mouseDeadZone = 0.04f;
    [Tooltip("Seconds the mouse keeps control after it last moved (so a parked mouse never fights the keys).")]
    [SerializeField] private float mouseHold = 2f;

    [Header("Boost")]
    [SerializeField, Min(1f)] private float boostMultiplier = 1.5f;

    [Header("Feel")]
    [SerializeField] private float bankAngle = 35f;
    [SerializeField] private float pitchAngle = 15f;
    [SerializeField] private float tiltSmoothing = 8f;

    public bool ControlsEnabled { get; set; }
    public bool IsBoosting { get; private set; }
    /// <summary>Boost (and Overdrive) change how fast the world moves.</summary>
    public float SpeedMultiplier
    {
        get
        {
            float m = IsBoosting ? boostMultiplier : 1f;
            if (effects != null) m *= effects.SpeedMultiplier;
            return m;
        }
    }
    public Vector2 BoxHalfSize => boxHalfSize;
    public float BoxCenterY => boxCenterY;

    private Rigidbody rb;
    private PlayerInputReader input;
    private WeaponSystem weapon;
    private AbilityEffects effects;
    private Health health;
    private Vector3 velocity;
    private Vector2 steer;
    private bool wasBoosting;
    private float mouseActiveUntil;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        input = GetComponent<PlayerInputReader>();
        weapon = GetComponent<WeaponSystem>();
        effects = GetComponent<AbilityEffects>();
        health = GetComponent<Health>();
    }

    void Update()
    {
        bool alive = health == null || !health.IsDead;
        bool canAct = ControlsEnabled && alive && Time.timeScale > 0f;

        steer = canAct && input != null ? input.Move : Vector2.zero;
        if (canAct && steer.sqrMagnitude < 0.01f) steer = MouseSteer();
        IsBoosting = canAct && input != null && input.BoostHeld;
        if (IsBoosting && !wasBoosting) AudioManager.Play(Sfx.Boost);
        wasBoosting = IsBoosting;

        if (weapon != null) weapon.SetTrigger(canAct && input.FireHeld);

        UpdateVisuals();
    }

    void FixedUpdate()
    {
        Vector3 wanted = new Vector3(steer.x, steer.y, 0f) * steerSpeed;
        velocity = Vector3.Lerp(velocity, wanted, 1f - Mathf.Exp(-acceleration * Time.fixedDeltaTime));

        Vector3 next = rb.position + velocity * Time.fixedDeltaTime;
        next.x = Mathf.Clamp(next.x, -boxHalfSize.x, boxHalfSize.x);
        next.y = Mathf.Clamp(next.y, boxCenterY - boxHalfSize.y, boxCenterY + boxHalfSize.y);
        next.z = 0f;
        rb.MovePosition(next);
    }

    /// <summary>The cursor works like a virtual stick: its offset from the middle of the screen is the steering.
    /// Only used for a while after the mouse moves, so keyboard players are never pulled around.</summary>
    Vector2 MouseSteer()
    {
        Mouse mouse = Mouse.current;
        if (!mouseSteering || mouse == null) return Vector2.zero;
        if (mouse.delta.ReadValue().sqrMagnitude > 1f) mouseActiveUntil = Time.unscaledTime + mouseHold;
        if (Time.unscaledTime > mouseActiveUntil) return Vector2.zero;
        Vector2 offset = (mouse.position.ReadValue() - new Vector2(Screen.width, Screen.height) * 0.5f) / Mathf.Max(1f, Screen.height);
        if (offset.magnitude < mouseDeadZone) return Vector2.zero;
        return Vector2.ClampMagnitude(offset / Mathf.Max(0.01f, mouseRange), 1f);
    }

    void UpdateVisuals()
    {
        if (model != null)
        {
            Quaternion tilt = Quaternion.Euler(-steer.y * pitchAngle, 0f, -steer.x * bankAngle);
            model.localRotation = Quaternion.Slerp(model.localRotation, tilt, 1f - Mathf.Exp(-tiltSmoothing * Time.deltaTime));
        }

        if (engineFlames == null) return;
        float rate = ControlsEnabled ? (IsBoosting ? 120f : 50f) : 15f;
        foreach (ParticleSystem ps in engineFlames)
        {
            if (ps == null) continue;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = rate;
        }
    }

    /// <summary>Puts the ship back in the middle of the box (after losing a life).</summary>
    public void ResetPosition()
    {
        velocity = Vector3.zero;
        Vector3 start = new Vector3(0f, boxCenterY, 0f);
        rb.position = start;
        transform.position = start;
    }
}
