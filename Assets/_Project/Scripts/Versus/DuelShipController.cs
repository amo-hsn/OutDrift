using UnityEngine;

// =============================================================
// DuelShipController
// PURPOSE: Flies a Versus ship. Movement is relative to the opponent:
//          left / right circles around them, up / down rises and dives,
//          Close In / Back Off flies straight toward or away from them.
//          There is no fixed fighting distance: ships can close right in
//          (they only cannot pass through each other) or fly apart to the
//          edge of the arena. The nose turns toward the opponent at a limited
//          speed, so a ship that strafes hard is harder to hit, and shots go
//          where the crosshair points. Boost gives a short dash with a moment
//          of invulnerability. The three abilities spend energy.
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
    [Tooltip("Degrees per second the nose turns toward the opponent.")]
    [SerializeField] private float turnSpeed = 150f;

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
    }

    /// <summary>Puts the ship at a spawn point between rounds.</summary>
    public void ResetForRound(Vector3 position)
    {
        velocity = Vector3.zero;
        rb.position = position;
        transform.position = position;
        nextDashTime = 0f;
        FaceOpponent(true);
    }

    void Update()
    {
        bool alive = health == null || !health.IsDead;
        bool canAct = ControlsEnabled && alive && Time.timeScale > 0f && input != null;

        Vector2 m = canAct ? input.Move : Vector2.zero;
        float depth = canAct ? input.Depth : 0f;
        moveInput = new Vector3(m.x, m.y, depth);

        if (canAct && input.BoostPressed && Time.time >= nextDashTime) StartDash();
        if (weapon != null)
        {
            weapon.SetTrigger(canAct && input.FireHeld);
            if (opponent != null) weapon.AimDistance = Mathf.Clamp(Vector3.Distance(transform.position, opponent.position), 10f, 140f);
        }

        if (canAct && energy != null && effects != null && Data != null)
        {
            if (input.Ability1Pressed) TryAbility(Data.ability1, Data.ability1Cost);
            if (input.Ability2Pressed) TryAbility(Data.ability2, Data.ability2Cost);
            if (input.UltimatePressed) TryAbility(Data.ultimate, Data.ultimateCost);
        }

        if (model != null)
        {
            Quaternion tilt = Quaternion.Euler(-m.y * 12f, 0f, -m.x * bankAngle);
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
        Vector3 dir = Basis() * (moveInput.sqrMagnitude > 0.01f ? moveInput.normalized : Vector3.right);
        dashDirection = dir.normalized;
        dashEndTime = Time.time + dashTime;
        nextDashTime = Time.time + dashCooldown;
        if (health != null) health.MakeInvulnerable(dashInvulnerability);
        AudioManager.Play(Sfx.Boost);
    }

    /// <summary>Rotation whose forward points (flat) at the opponent: right = circle, up = rise.</summary>
    Quaternion Basis()
    {
        if (opponent == null) return transform.rotation;
        Vector3 fwd = opponent.position - rb.position;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = transform.forward;
        return Quaternion.LookRotation(fwd.normalized, Vector3.up);
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float speed = moveSpeed * (effects != null ? effects.SpeedMultiplier : 1f);

        Vector3 wanted = Basis() * moveInput * speed;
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
        FaceOpponent(false);
    }

    void FaceOpponent(bool instant)
    {
        if (opponent == null) return;
        Vector3 to = opponent.position - rb.position;
        if (to.sqrMagnitude < 0.01f) return;
        Quaternion want = Quaternion.LookRotation(to.normalized, Vector3.up);
        if (instant)
        {
            rb.rotation = want;
            transform.rotation = want;
            return;
        }
        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, want, turnSpeed * Time.fixedDeltaTime));
    }
}
