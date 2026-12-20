using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// =============================================================
// GameManager
// PURPOSE: Runs an Endless Run from start to game over:
//          the story intro (typed text, only when coming from Start on the
//          menu), the 3-2-1 countdown, world speed (28 to 55 m/s over 5
//          minutes), distance and score, the wave banners and boss music
//          (waves themselves come from the WaveDirector), pausing (Esc or
//          the pause button), the single life, and saving the results.
//          Other scripts read GameManager.WorldSpeed to move the course.
// ATTACH TO: Managers > Game Manager (EndlessRun). One per scene.
// SLOTS: the Player and its components, Wave Director, HUD (Endless HUD),
//        Main Camera (CameraFollow) and the Story Intro.
// =============================================================
public class GameManager : MonoBehaviour
{
    public enum State { Story, Countdown, Playing, Paused, GameOver }

    public static GameManager Instance { get; private set; }
    /// <summary>How fast the course moves toward the player (m/s). 0 when no run is active.</summary>
    public static float WorldSpeed { get; private set; }

    [Header("Player")]
    [SerializeField] private EndlessShipController player;
    [SerializeField] private PlayerInputReader playerInput;
    [SerializeField] private Health playerHealth;
    [SerializeField] private WeaponSystem playerWeapon;
    [SerializeField] private AbilityEffects playerEffects;
    [SerializeField] private GameObject playerExplosionPrefab;

    [Header("Scene")]
    [SerializeField] private WaveDirector waves;
    [SerializeField] private EndlessHUD hud;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private StoryIntro storyIntro;
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Speed")]
    [SerializeField] private float startSpeed = 28f;
    [SerializeField] private float maxSpeed = 55f;
    [SerializeField] private float rampTime = 300f;

    [Header("Hull and upgrades")]
    [SerializeField] private float baseHull = 100f;
    [SerializeField] private float hullPerUpgrade = 20f;
    [SerializeField] private float durationPerUpgrade = 0.25f;

    [Header("Score")]
    [SerializeField] private float pointsPerMetre = 0.1f;
    [SerializeField] private int pointsPerCrystal = 10;
    [SerializeField] private int pointsPerBoss = 2000;

    public State CurrentState { get; private set; } = State.Countdown;
    public float RunTime { get; private set; }
    public float Distance { get; private set; }
    public int Score => Mathf.FloorToInt(distanceScore) + bonusScore;
    public int CrystalsThisRun { get; private set; }
    public Transform PlayerTransform => player != null ? player.transform : null;
    public EndlessShipController Player => player;
    public Health PlayerHealth => playerHealth;
    public WaveDirector Waves => waves;

    private float distanceScore;
    private int bonusScore;
    private State stateBeforePause;

    void Awake()
    {
        Instance = this;
        WorldSpeed = 0f;
        Time.timeScale = 1f;
        ApplyUpgrades();
    }

    void OnEnable()
    {
        Health.AnyDied += OnAnythingDied;
        Pickup.AnyCollected += OnPickupCollected;
        if (playerHealth != null)
        {
            playerHealth.Damaged += OnPlayerDamaged;
            playerHealth.Died += OnPlayerDied;
        }
        if (waves != null)
        {
            waves.WaveStarted += OnWaveStarted;
            waves.BossSpawned += OnBossSpawned;
            waves.BossDefeated += OnBossDefeated;
        }
    }

    void OnDisable()
    {
        Health.AnyDied -= OnAnythingDied;
        Pickup.AnyCollected -= OnPickupCollected;
        if (playerHealth != null)
        {
            playerHealth.Damaged -= OnPlayerDamaged;
            playerHealth.Died -= OnPlayerDied;
        }
        if (waves != null)
        {
            waves.WaveStarted -= OnWaveStarted;
            waves.BossSpawned -= OnBossSpawned;
            waves.BossDefeated -= OnBossDefeated;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        WorldSpeed = 0f;
        Time.timeScale = 1f;
    }

    void Start()
    {
        StartCoroutine(StartRoutine());
    }

    void ApplyUpgrades()
    {
        if (playerHealth != null) playerHealth.SetMaxHealth(baseHull + hullPerUpgrade * SaveData.GetUpgradeLevel(UpgradeType.Hull));
        if (playerWeapon != null) playerWeapon.SetStartLevel(SaveData.GetUpgradeLevel(UpgradeType.Weapon));
        if (playerEffects != null) playerEffects.DurationMultiplier = 1f + durationPerUpgrade * SaveData.GetUpgradeLevel(UpgradeType.PowerUpTime);
    }

    IEnumerator StartRoutine()
    {
        SetControls(false);
        if (storyIntro != null && StoryIntro.ShowNextRun)
        {
            StoryIntro.ShowNextRun = false;
            CurrentState = State.Story;
            AudioManager.PlayMusic(Music.Story);
            if (hud != null) hud.SetVisible(false);
            yield return storyIntro.Play();
            if (hud != null) hud.SetVisible(true);
        }

        CurrentState = State.Countdown;
        AudioManager.PlayMusic(Music.Run);
        yield return new WaitForSeconds(0.4f);
        for (int i = 3; i >= 1; i--)
        {
            if (hud != null) hud.ShowCenter(i.ToString(), 0.9f);
            AudioManager.Play(Sfx.CountdownBeep);
            yield return new WaitForSeconds(1f);
        }
        if (hud != null) hud.ShowCenter("SURVIVE", 1.2f);
        AudioManager.Play(Sfx.Go);

        CurrentState = State.Playing;
        SetControls(true);
        if (waves != null) waves.Begin();
    }

    void SetControls(bool on)
    {
        if (player != null) player.ControlsEnabled = on;
    }

    void Update()
    {
        if (playerInput != null && playerInput.PausePressed && (CurrentState == State.Playing || CurrentState == State.Paused))
        {
            if (CurrentState == State.Paused) Resume();
            else Pause();
        }

        switch (CurrentState)
        {
            case State.Story:
            case State.Countdown:
                // A gentle cruise so the scenery already drifts past during the intro.
                WorldSpeed = Mathf.MoveTowards(WorldSpeed, startSpeed * 0.5f, 10f * Time.deltaTime);
                break;
            case State.Playing:
                UpdateRun();
                break;
            case State.GameOver:
                WorldSpeed = Mathf.MoveTowards(WorldSpeed, 0f, 25f * Time.unscaledDeltaTime);
                break;
        }
    }

    void UpdateRun()
    {
        RunTime += Time.deltaTime;
        float baseSpeed = Mathf.Lerp(startSpeed, maxSpeed, Mathf.Clamp01(RunTime / rampTime));
        float wanted = baseSpeed * (player != null ? player.SpeedMultiplier : 1f);
        WorldSpeed = Mathf.Lerp(WorldSpeed, wanted, 1f - Mathf.Exp(-2f * Time.deltaTime));
        Distance += WorldSpeed * Time.deltaTime;
        distanceScore += WorldSpeed * Time.deltaTime * pointsPerMetre;
    }

    /// <summary>Short text near the crosshair when a pickup is collected ("SHIELD", "SPREAD UP").</summary>
    public void Announce(string text)
    {
        if (hud != null) hud.ShowPickup(text);
    }

    // ---------------- Events ----------------
    void OnAnythingDied(Health victim, GameObject source)
    {
        if (victim == playerHealth || CurrentState == State.GameOver) return;
        if (CombatUtil.TryGetTeam(source, out Team team) && team == Team.Player1) bonusScore += victim.ScoreValue;
    }

    void OnPickupCollected(Pickup pickup, GameObject collector)
    {
        if (pickup.Type != PickupType.Crystal) return;
        CrystalsThisRun += pickup.Amount;
        bonusScore += pointsPerCrystal * pickup.Amount;
    }

    void OnWaveStarted(int wave, bool boss)
    {
        if (hud != null) hud.ShowBanner(boss ? "WAVE " + wave + "  ·  " + GameInfo.BossName : "WAVE " + wave, 2.2f);
        if (boss)
        {
            AudioManager.Play(Sfx.Warning);
            AudioManager.PlayMusic(Music.Boss);
        }
        else AudioManager.Play(Sfx.WaveStart);
    }

    void OnBossSpawned(BossController boss)
    {
        if (hud != null) hud.SetBoss(boss);
    }

    void OnBossDefeated(BossController boss)
    {
        bonusScore += pointsPerBoss;
        if (hud != null)
        {
            hud.SetBoss(null);
            hud.ShowCenter(GameInfo.BossName + " DOWN", 2f);
        }
        AudioManager.Play(Sfx.VictorySting);
        AudioManager.PlayMusic(Music.Run);
        if (cameraFollow != null) cameraFollow.Shake(0.6f);
        StartCoroutine(SlowMotionBeat());
    }

    IEnumerator SlowMotionBeat()
    {
        if (CurrentState != State.Playing) yield break;
        Time.timeScale = 0.3f;
        yield return new WaitForSecondsRealtime(1f);
        if (CurrentState == State.Playing) Time.timeScale = 1f;
    }

    void OnPlayerDamaged(float amount, GameObject source)
    {
        if (cameraFollow != null && amount >= 1f) cameraFollow.Shake(0.35f);
        if (hud != null) hud.FlashDamage();
    }

    void OnPlayerDied(Health h)
    {
        StartCoroutine(PlayerDiedRoutine());
    }

    IEnumerator PlayerDiedRoutine()
    {
        if (playerExplosionPrefab != null) ObjectPool.Get(playerExplosionPrefab, player.transform.position, Quaternion.identity);
        AudioManager.Play(Sfx.ExplosionLarge);
        if (cameraFollow != null) cameraFollow.Shake(0.8f);
        SetControls(false);
        if (playerEffects != null) playerEffects.StopAll();
        if (waves != null) waves.Stop();
        yield return new WaitForSeconds(1.5f);
        GameOver();
    }

    // ---------------- Game over, pause, scenes ----------------
    void GameOver()
    {
        CurrentState = State.GameOver;
        SetControls(false);
        int wave = waves != null ? waves.Wave : 0;
        bool newBest = SaveData.RecordRun(Score, Mathf.FloorToInt(Distance), CrystalsThisRun);
        AudioManager.PlayMusic(Music.None);
        AudioManager.Play(Sfx.GameOver);
        if (hud != null) hud.ShowResults(Mathf.FloorToInt(Distance), Score, CrystalsThisRun, wave, SaveData.BestScore, newBest);
    }

    public void Pause()
    {
        if (CurrentState != State.Playing) return;
        stateBeforePause = CurrentState;
        CurrentState = State.Paused;
        Time.timeScale = 0f;
        if (hud != null) hud.ShowPause(true);
    }

    public void Resume()
    {
        if (CurrentState != State.Paused) return;
        CurrentState = stateBeforePause;
        Time.timeScale = 1f;
        if (hud != null) hud.ShowPause(false);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }
}
