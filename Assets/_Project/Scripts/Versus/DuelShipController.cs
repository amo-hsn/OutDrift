using UnityEngine;

// =============================================================
// DuelShipController
// PURPOSE: Flies a Versus ship freely, like a plane: nothing is locked to
//          the opponent. Forward (W / I) flies the ship forward along its
//          nose (this is how you close the distance to your rival), back
//          (S / K) brakes and reverses slowly, left / right (A D / J L) turn
//          the ship, and Q E / U O climb and dive. Shots go where the nose
//          points; a light aim assist bends them onto the rival only when the
//          rival is almost in the crosshair. Ships cannot pass through each
//          other and stay inside the arena. Boost gives a short dash forward
//          with a moment of invulnerability. The three abilities spend energy.
//          Player 1: W A S D, Q / E, G boost, F fire, Z X C abilities.
//          Player 2: I J K L, U / O, ; boost, H fire, B N M abilities.
// ATTACH TO: Player 1 and Player 2 (VersusArena, from the Duel Ship Green and
//            Duel Ship Orange prefabs).
// NEEDS: Rigidbody (Is Kinematic ON), a solid SphereCollider,
//        PlayerInputReader, Health, WeaponSystem, AbilityEffects, EnergyMeter.
// TAG / LAYER: tag "Player", layer "Player".
// =============================================================
[RequireComponent(typeof(Rigidbody))]
public class DuelShipController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform opponent;
    [Tooltip("The ship model child. It banks; the root does not.")]
    [SerializeField] private Transform model;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 20f;
    [SerializeField] private float acceleration = 7f;
    [Tooltip("Ships cannot get closer than this (they would overlap).")]
    [SerializeField] private float minDistance = 10f;
    [SerializeField] private float arenaRadius = 62f;
    [SerializeField] private Vector2 heightLimits = new Vector2(-14f, 28f);
    [Tooltip("Degrees per second the ship turns at full left / right.")]
    [SerializeField] private float turnSpeed = 120f;
    [Tooltip("Reverse speed as a fraction of forward speed.")]
    [SerializeField, Range(0f, 1f)] private float reverseFactor = 0.45f;
    [Tooltip("Climb / dive speed as a fraction of forward speed.")]
    [SerializeField, Range(0f, 1f)] private float climbFactor = 0.6f;
    [Tooltip("Shots bend onto the rival when they are within this many degrees of the nose.")]
    [SerializeField] private float aimAssistAngle = 7f;

    [Header("Boost (dash)")]
    [SerializeField] private float dashMultiplier = 3f;
    [SerializeField] private float dashTime = 0.25f;
    [SerializeField] private float dashCooldown = 1.5f;
    [SerializeField] private float dashInvulnerability = 0.15f;

    [Header("Feel")]
    [SerializeField] private float bankAngle = 35f;

    public bool ControlsEnabled { get; set; }
    public ShipData Data { get; private set; }
    public float DashReadyFraction => Mathf.Clamp01(1f - (nextDashTime - Time.time) / dashCooldown);
    public Transform Opponent => opponent;
    public WeaponSystem Weapon => weapon;

    private Rigidbody rb;
    private PlayerInputReader input;
    private Health health;
    private WeaponSystem weapon;
    private AbilityEffects effects;
    private EnergyMeter energy;
    private Vector3 velocity;
    private Vector3 moveInput;
    private float dashEndTime;
    private float nextDashTime;
    private Vector3 dashDirection;
    private float yaw;
    private float turnInput;

    void Awake() => Cache();

    /// <summary>Finds the sibling components (also called from Configure, which can run before Awake).</summary>
    void Cache()
    {
        if (rb != null) return;
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        input = GetComponent<PlayerInputReader>();
        health = GetComponent<Health>();
        weapon = GetComponent<WeaponSystem>();
        effects = GetComponent<AbilityEffects>();
        energy = GetComponent<EnergyMeter>();
    }

    /// <summary>Applies the (shared) ship stats and the opponent. Called by DuelManager.</summary>
    public void Configure(ShipData data, Transform opponentShip)
    {
        Cache();
        Data = data;
        opponent = opponentShip;
        moveSpeed = data.moveSpeed;
        if (health != null) health.SetMaxHealth(data.maxHull);
        if (weapon != null) weapon.ConfigureFixed(data.fireRate, data.shotDamage);
        if (effects != null) effects.LockTarget = opponentShip;   // homing missiles chase the opponent
        if (weapon != null)
        {
            weapon.AssistTarget = opponentShip;
            weapon.AssistAngle = aimAssistAngle;
        }
    }

    /// <summary>Puts the ship at a spawn point between rounds.</summary>
    public void ResetForRound(Vector3 position)
    {
        velocity = Vector3.zero;
        rb.position = position;
        transform.position = position;
        nextDashTime = 0f;
        // Start each round facing the rival; after that the players steer freely.
        Vector3 to = opponent != null ? opponent.position - position : Vector3.forward;
        to.y = 0f;
        yaw = to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to).eulerAngles.y : 0f;
        rb.rotation = transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    void Update()
    {
        bool alive = health == null || !health.IsDead;
        bool canAct = ControlsEnabled && alive && Time.timeScale > 0f && input != null;

        Vector2 m = canAct ? input.Move : Vector2.zero;
        float depth = canAct ? input.Depth : 0f;
        turnInput = m.x;
        // x unused, y = climb / dive (Q E, U O), z = forward / back (W S, I K).
        moveInput = new Vector3(0f, depth, m.y);

        if (canAct && input.BoostPressed && Time.time >= nextDashTime) StartDash();
        if (weapon != null)
        {
            weapon.SetTrigger(canAct && input.FireHeld);
            weapon.AimDistance = opponent != null ? Mathf.Clamp(Vector3.Distance(transform.position, opponent.position), 25f, 140f) : 80f;
        }

        if (canAct && energy != null && effects != null && Data != null)
        {
            if (input.Ability1Pressed) TryAbility(Data.ability1, Data.ability1Cost);
            if (input.Ability2Pressed) TryAbility(Data.ability2, Data.ability2Cost);
            if (input.UltimatePressed) TryAbility(Data.ultimate, Data.ultimateCost);
        }

        if (model != null)
        {
            Quaternion tilt = Quaternion.Euler(-depth * 14f, 0f, -m.x * bankAngle);
            model.localRotation = Quaternion.Slerp(model.localRotation, tilt, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
    }

    void TryAbility(AbilityType type, int cost)
    {
        if (!energy.CanAfford(cost)) return;
        if (effects.Activate(type)) energy.Spend(cost);
    }

    void StartDash()
    {
        // Dash along the stick (forward / back / climb / dive); with no input, dash forward.
        Vector3 local = new Vector3(turnInput, moveInput.y, moveInput.z);
        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * (local.sqrMagnitude > 0.01f ? local.normalized : Vector3.forward);
        dashDirection = dir.normalized;
        dashEndTime = Time.time + dashTime;
        nextDashTime = Time.time + dashCooldown;
        if (health != null) health.MakeInvulnerable(dashInvulnerability);
        AudioManager.Play(Sfx.Boost);
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float speed = moveSpeed * (effects != null ? effects.SpeedMultiplier : 1f);

        // Turn freely: left / right changes the heading. Nothing points the ship at the opponent.
        yaw += turnInput * turnSpeed * dt;
        Quaternion heading = Quaternion.Euler(0f, yaw, 0f);

        float forward = moveInput.z >= 0f ? moveInput.z : moveInput.z * reverseFactor;
        Vector3 wanted = heading * new Vector3(0f, moveInput.y * climbFactor, forward) * speed;
        velocity = Vector3.Lerp(velocity, wanted, 1f - Mathf.Exp(-acceleration * dt));
        Vector3 step = velocity;
        if (Time.time < dashEndTime) step += dashDirection * moveSpeed * dashMultiplier;

        Vector3 next = rb.position + step * dt;

        if (opponent != null)
        {
            // Only stop the ships from overlapping; any other distance is allowed.
            Vector3 fromOpp = next - opponent.position;
            if (fromOpp.magnitude < minDistance) next = opponent.position + fromOpp.normalized * minDistance;
        }
        Vector3 flat = new Vector3(next.x, 0f, next.z);
        if (flat.magnitude > arenaRadius) flat = flat.normalized * arenaRadius;
        next = new Vector3(flat.x, Mathf.Clamp(next.y, heightLimits.x, heightLimits.y), flat.z);

        rb.MovePosition(next);
        rb.MoveRotation(heading);
    }
}
