using System;
using System.Collections.Generic;
using UnityEngine;

// =============================================================
// Health
// PURPOSE: Hull points for anything that can be damaged: player ships,
//          enemies, boss weak points, old mines and meteors. Handles damage,
//          healing, short invulnerability after a hit, shields,
//          a white hit flash, the death explosion and crystal drops.
// ATTACH TO: Player (EndlessRun), Player 1 and Player 2 (VersusArena, from the
//            Duel Ship Green and Duel Ship Orange prefabs), every enemy prefab,
//            every meteor prefab, the Old Mine prefab and each boss Weak Point.
// NEEDS: a Collider on this object or a child, so shots can hit it.
// =============================================================
public class Health : MonoBehaviour
{
    /// <summary>Every living Health in the scene. Used for targeting.</summary>
    public static readonly List<Health> All = new List<Health>();

    /// <summary>Raised whenever anything takes damage: (victim, amount, source).</summary>
    public static event Action<Health, float, GameObject> AnyDamaged;
    /// <summary>Raised whenever anything dies: (victim, last damage source).</summary>
    public static event Action<Health, GameObject> AnyDied;

    [Header("Team and hull")]
    [SerializeField] private Team team = Team.Enemy;
    [SerializeField, Min(1f)] private float maxHealth = 3f;
    [Tooltip("Seconds this object cannot be hurt after a hit. Players: 1.5. Enemies: 0.")]
    [SerializeField, Min(0f)] private float invulnerableAfterHit = 0f;
    [Tooltip("Can homing missiles, drones and lasers aim at this?")]
    [SerializeField] private bool targetable = true;
    [Tooltip("Optional point that weapons aim at (for example the cockpit). Empty = this object.")]
    [SerializeField] private Transform aimPoint;

    [Header("Death")]
    [SerializeField] private DeathMode deathMode = DeathMode.ReturnToPool;
    [SerializeField] private GameObject deathEffectPrefab;
    [SerializeField] private Sfx deathSound = Sfx.ExplosionSmall;
    [Tooltip("Points added to the Endless Run score when the player destroys this.")]
    [SerializeField, Min(0)] private int scoreValue = 100;
    [SerializeField] private GameObject crystalPrefab;
    [SerializeField, Min(0)] private int crystalDropMin = 0;
    [SerializeField, Min(0)] private int crystalDropMax = 0;

    [Header("Feedback")]
    [SerializeField] private bool flashOnHit = true;
    [SerializeField] private Color flashColor = new Color(1f, 1f, 1f);
    [SerializeField, Min(0f)] private float flashTime = 0.08f;
    [Tooltip("Blink the model while invulnerable (players).")]
    [SerializeField] private bool blinkWhileInvulnerable = false;
    [SerializeField] private Sfx hitSound = Sfx.None;

    public event Action<float, GameObject> Damaged;
    public event Action<Health> Died;
    public event Action Healed;

    public Team Team { get => team; set => team = value; }
    public float Current { get; private set; }
    public float Max => maxHealth;
    /// <summary>The prefab's own maximum, before any wave scaling or upgrades.</summary>
    public float BaseMax { get; private set; }
    public float Fraction => maxHealth > 0f ? Current / maxHealth : 0f;
    public bool IsDead { get; private set; }
    public bool IsTargetable => targetable && gameObject.activeInHierarchy;
    public int ScoreValue => scoreValue;
    public Vector3 AimPoint => aimPoint != null ? aimPoint.position : transform.position;
    public bool IsInvulnerable => shieldActive || Time.time < invulnerableUntil;

    /// <summary>1 = full damage. Blocking in Versus sets this to 0.3.</summary>
    public float DamageMultiplier { get; set; } = 1f;

    private bool shieldActive;
    private float invulnerableUntil;
    private float flashUntil;
    private GameObject lastSource;
    private Renderer[] renderers;
    private MaterialPropertyBlock block;
    private bool flashing;
    private bool hidden;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        block = new MaterialPropertyBlock();
        BaseMax = maxHealth;
        Current = maxHealth;
    }

    void OnEnable()
    {
        Current = maxHealth;
        IsDead = false;
        shieldActive = false;
        invulnerableUntil = 0f;
        DamageMultiplier = 1f;
        lastSource = null;
        SetVisible(true);
        ClearFlash();
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Update()
    {
        if (flashing && Time.time >= flashUntil) ClearFlash();

        if (blinkWhileInvulnerable && !IsDead)
        {
            bool blink = !shieldActive && Time.time < invulnerableUntil;
            SetVisible(!blink || Mathf.Repeat(Time.time * 12f, 1f) > 0.5f);
        }
    }

    /// <summary>
    /// Deals damage. Returns true if any damage was done.
    /// useInvulnerability = false for damage over time (lasers)
    /// so it neither waits for nor starts the post-hit invulnerability.
    /// </summary>
    public bool TakeDamage(float amount, GameObject source, bool useInvulnerability = true)
    {
        if (IsDead || amount <= 0f || !isActiveAndEnabled) return false;
        if (shieldActive) return false;
        if (useInvulnerability && Time.time < invulnerableUntil) return false;

        float dealt = Mathf.Min(Current, amount * DamageMultiplier);
        Current -= dealt;
        lastSource = source;

        if (useInvulnerability && invulnerableAfterHit > 0f) invulnerableUntil = Time.time + invulnerableAfterHit;
        if (flashOnHit) StartFlash();
        if (useInvulnerability) AudioManager.Play(hitSound);

        Damaged?.Invoke(dealt, source);
        AnyDamaged?.Invoke(this, dealt, source);

        if (Current <= 0f) Die();
        return true;
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        Healed?.Invoke();
    }

    /// <summary>Sets a new maximum (upgrades, ship choice) and fills the hull.</summary>
    public void SetMaxHealth(float value)
    {
        maxHealth = Mathf.Max(1f, value);
        Current = maxHealth;
    }

    /// <summary>Brings a dead player back with full hull and a few seconds of invulnerability.</summary>
    public void Revive(float invulnerableSeconds)
    {
        IsDead = false;
        Current = maxHealth;
        invulnerableUntil = Time.time + invulnerableSeconds;
        SetVisible(true);
    }

    public void SetShield(bool on) => shieldActive = on;

    /// <summary>Call after swapping the ship model so flashing and blinking use the new renderers.</summary>
    public void RefreshRenderers()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        hidden = false;
    }

    public void MakeInvulnerable(float seconds)
    {
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }

    /// <summary>Shows or hides every renderer (used for blinking and when a player explodes).</summary>
    public void SetVisible(bool visible)
    {
        if (hidden == !visible || renderers == null) return;
        hidden = !visible;
        foreach (Renderer r in renderers)
        {
            // Laser lines are switched on and off by AbilityEffects only; touching them here
            // left frozen beams on screen after a hit or a laser ended.
            if (r != null && !(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer)) r.enabled = visible;
        }
    }

    void Die()
    {
        IsDead = true;
        Current = 0f;

        if (deathEffectPrefab != null) ObjectPool.Get(deathEffectPrefab, transform.position, Quaternion.identity);
        AudioManager.Play(deathSound);
        DropCrystals();

        Died?.Invoke(this);
        AnyDied?.Invoke(this, lastSource);

        switch (deathMode)
        {
            case DeathMode.ReturnToPool:
                ObjectPool.Release(gameObject);
                break;
            case DeathMode.Deactivate:
                gameObject.SetActive(false);
                break;
            case DeathMode.StayActive:
                SetVisible(false);
                break;
        }
    }

    void DropCrystals()
    {
        if (crystalPrefab == null || crystalDropMax <= 0) return;
        int count = UnityEngine.Random.Range(crystalDropMin, crystalDropMax + 1);
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = UnityEngine.Random.insideUnitSphere * 1.5f;
            ObjectPool.Get(crystalPrefab, transform.position + offset, Quaternion.identity);
        }
    }

    void StartFlash()
    {
        if (renderers == null) return;
        block.Clear();
        block.SetColor(BaseColorId, flashColor);
        foreach (Renderer r in renderers)
        {
            if (r != null && !(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer)) r.SetPropertyBlock(block);
        }
        flashing = true;
        flashUntil = Time.time + flashTime;
    }

    void ClearFlash()
    {
        flashing = false;
        if (renderers == null) return;
        foreach (Renderer r in renderers)
        {
            if (r != null && !(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer)) r.SetPropertyBlock(null);
        }
        // TeamColor re-applies its colours after a flash.
        TeamColor tint = GetComponent<TeamColor>();
        if (tint != null) tint.Apply();
    }
}
