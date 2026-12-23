using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// =============================================================
// EndlessHUD
// PURPOSE: The Endless Run screen, kept to four quiet corners:
//            top left:     HEALTH (10 segments, Deep Ion Blue to Cyan) and a SHIELD bar
//                          that drains while the shield is up
//            top centre:   wave number
//            top right:    crystals and the pause button
//            bottom left:  current weapon with a drawn icon of its ammunition, its level pips and power-up timer
//          plus the crosshair (where every shot will land), a short pickup
//          message under it, the boss health bar, the countdown, a red edge
//          flash when hit, and the Pause and Results panels.
//          It reads values every frame, so no other script pushes numbers to it.
// ATTACH TO: UI > HUD Canvas (EndlessRun).
// SLOTS: every Image and TextMeshPro text listed in the Inspector headers.
// =============================================================
public class EndlessHUD : MonoBehaviour
{
    [Header("Sources")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private WeaponSystem playerWeapon;
    [SerializeField] private AbilityEffects playerEffects;
    [SerializeField] private WaveDirector waves;
    [SerializeField] private Camera worldCamera;

    [Header("Top left: health and shield")]
    [SerializeField] private Image[] healthSegments = new Image[0];
    [SerializeField] private Image shieldPip;
    [Tooltip("Optional filled bar: shows how much shield time is left.")]
    [SerializeField] private Image shieldFill;
    [SerializeField] private TMP_Text shieldText;

    [Header("Top: wave and crystals")]
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text crystalsText;

    [Header("Bottom left: weapon")]
    [SerializeField] private TMP_Text weaponText;
    [Tooltip("Drawn icon of the ammunition in use; swapped to the sprite and colour below.")]
    [SerializeField] private Image weaponIcon;
    [SerializeField] private Sprite blasterIcon;
    [SerializeField] private Sprite spreadIcon;
    [SerializeField] private Sprite powerShotIcon;
    [SerializeField] private Sprite laserIcon;
    [SerializeField] private Color blasterColor = new Color32(0x7F, 0xD3, 0xFF, 0xFF);   // player shot
    [SerializeField] private Color powerShotColor = new Color32(0xFF, 0xD1, 0xEA, 0xFF); // heavy shot
    [SerializeField] private Color laserColor = new Color32(0xFF, 0x5C, 0xF0, 0xFF);     // laser beam
    [SerializeField] private Image[] rateDots = new Image[0];
    [SerializeField] private Image[] spreadDots = new Image[0];
    [SerializeField] private Image powerTimerFill;
    [SerializeField] private TMP_Text powerTimerText;

    [Header("Crosshair")]
    [SerializeField] private RectTransform crosshair;
    [SerializeField] private TMP_Text pickupText;

    [Header("Centre, banner and boss")]
    [SerializeField] private TMP_Text centerText;
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private GameObject bossBar;
    [SerializeField] private Image bossFill;
    [SerializeField] private Image damageFlash;

    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject pauseFirstButton;
    [SerializeField] private GameObject resultsPanel;
    [SerializeField] private GameObject resultsFirstButton;
    [SerializeField] private TMP_Text resultsDistanceText;
    [SerializeField] private TMP_Text resultsScoreText;
    [SerializeField] private TMP_Text resultsCrystalsText;
    [SerializeField] private TMP_Text resultsWaveText;
    [SerializeField] private TMP_Text resultsBestText;

    [Header("Colours (palette)")]
    [SerializeField] private Color healthColor = new Color32(0x38, 0xBD, 0xF8, 0xFF);   // Cyan Starlight (last segment)
    [Tooltip("First health segment; the segments shade from this to Health Color.")]
    [SerializeField] private Color healthStartColor = new Color32(0x1D, 0x4E, 0xD8, 0xFF); // Deep Ion Blue
    [Tooltip("Lit weapon level pips (Rate and Spread).")]
    [SerializeField] private Color pipColor = new Color32(0xA8, 0x55, 0xF7, 0xFF);    // Electric Lavender
    [SerializeField] private Color lowHealthColor = new Color32(0xF4, 0x72, 0xB6, 0xFF); // Neon Rose
    [SerializeField] private Color emptyColor = new Color32(0x2E, 0x31, 0x62, 0xE6);   // lighter Midnight Indigo, visible on the panel
    [SerializeField] private Color shieldOnColor = new Color32(0xA8, 0x55, 0xF7, 0xFF); // Electric Lavender
    [SerializeField] private Color powerColor = new Color32(0xF4, 0x72, 0xB6, 0xFF);

    private float centerHideAt, bannerHideAt, pickupHideAt, flashUntil;
    private BossController boss;

    void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (resultsPanel != null) resultsPanel.SetActive(false);
        if (bossBar != null) bossBar.SetActive(false);
        if (centerText != null) centerText.text = "";
        if (bannerText != null) bannerText.text = "";
        if (pickupText != null) pickupText.text = "";
        if (worldCamera == null) worldCamera = Camera.main;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        UpdateHealth();
        UpdateShield();
        UpdateWeapon();

        if (gm != null && crystalsText != null) crystalsText.text = gm.CrystalsThisRun.ToString();
        if (waves != null && waveText != null) waveText.text = waves.Wave > 0 ? "WAVE " + waves.Wave : "";

        // Crosshair: where the shots are heading.
        if (crosshair != null && playerWeapon != null && worldCamera != null)
        {
            bool show = gm == null || gm.CurrentState == GameManager.State.Playing || gm.CurrentState == GameManager.State.Paused;
            show &= playerHealth == null || !playerHealth.IsDead;
            Vector3 sp = worldCamera.WorldToScreenPoint(playerWeapon.AimPoint);
            crosshair.gameObject.SetActive(show && sp.z > 0f);
            crosshair.position = new Vector3(sp.x, sp.y, 0f);
        }

        if (bossBar != null) bossBar.SetActive(boss != null && !boss.IsDefeated);
        if (boss != null && bossFill != null) bossFill.fillAmount = boss.HealthFraction;

        float now = Time.unscaledTime;
        if (centerText != null && now > centerHideAt) centerText.text = "";
        if (bannerText != null && now > bannerHideAt) bannerText.text = "";
        if (pickupText != null && now > pickupHideAt) pickupText.text = "";
        if (damageFlash != null)
        {
            float a = Mathf.Clamp01((flashUntil - now) / 0.35f) * 0.2f;
            damageFlash.color = new Color(lowHealthColor.r, 0.15f, 0.35f, a);
        }
    }

    void UpdateHealth()
    {
        if (playerHealth == null || healthSegments.Length == 0) return;
        float f = playerHealth.Fraction;
        int lit = Mathf.CeilToInt(f * healthSegments.Length - 0.001f);
        bool low = f <= 0.3f;
        // Low health pulses (shape and motion, not only colour, so it reads for colour-blind players too).
        float pulse = low ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 1f;
        for (int i = 0; i < healthSegments.Length; i++)
        {
            if (healthSegments[i] == null) continue;
            float t = healthSegments.Length > 1 ? i / (float)(healthSegments.Length - 1) : 1f;
            Color c = i < lit ? (low ? lowHealthColor : Color.Lerp(healthStartColor, healthColor, t)) : emptyColor;
            if (i < lit) c.a *= pulse;
            healthSegments[i].color = c;
        }
    }

    void UpdateShield()
    {
        bool on = playerEffects != null && playerEffects.ShieldActive;
        if (shieldPip != null) shieldPip.color = on ? shieldOnColor : emptyColor;
        if (shieldFill != null)
        {
            float left = on ? playerEffects.ShieldTimeLeft : 0f;
            shieldFill.fillAmount = on ? left / Mathf.Max(0.01f, Mathf.Max(playerEffects.ShieldDuration, left)) : 0f;
            shieldFill.color = shieldOnColor;
        }
        if (shieldText != null)
        {
            shieldText.text = on ? "ON  " + Mathf.CeilToInt(playerEffects.ShieldTimeLeft) + "s" : "OFF";
            shieldText.color = on ? shieldOnColor : new Color32(0x8A, 0x8F, 0xB0, 0xFF);
        }
    }

    void UpdateWeapon()
    {
        if (playerWeapon == null) return;
        bool laser = playerEffects != null && playerEffects.LaserActive;
        if (weaponText != null) weaponText.text = laser ? "LASER" : playerWeapon.WeaponName;
        if (weaponIcon != null)
        {
            // Same order as the weapon name: laser, then power shot, then spread, else the plain blaster.
            Sprite icon = laser ? laserIcon : playerWeapon.PowerShotActive ? powerShotIcon
                        : playerWeapon.SpreadLevel > 0 ? spreadIcon : blasterIcon;
            if (icon != null && weaponIcon.sprite != icon) weaponIcon.sprite = icon;
            weaponIcon.color = laser ? laserColor : playerWeapon.PowerShotActive ? powerShotColor : blasterColor;
        }

        for (int i = 0; i < rateDots.Length; i++)
            if (rateDots[i] != null) rateDots[i].color = i < playerWeapon.RateLevel ? pipColor : emptyColor;
        for (int i = 0; i < spreadDots.Length; i++)
            if (spreadDots[i] != null) spreadDots[i].color = i < playerWeapon.SpreadLevel ? pipColor : emptyColor;

        float left = 0f, total = 1f;
        if (laser) { left = playerEffects.LaserTimeLeft; total = playerEffects.LaserDuration; }
        else if (playerWeapon.PowerShotActive) { left = playerWeapon.PowerShotTimeLeft; total = playerWeapon.PowerShotDuration; }
        bool timed = left > 0f;
        if (powerTimerFill != null)
        {
            powerTimerFill.transform.parent.gameObject.SetActive(timed);
            powerTimerFill.fillAmount = timed ? left / Mathf.Max(0.01f, total) : 0f;
            powerTimerFill.color = powerColor;
        }
        if (powerTimerText != null) powerTimerText.text = timed ? Mathf.CeilToInt(left) + "s" : "";
    }

    /// <summary>Big text in the middle of the screen (countdown, boss defeated).</summary>
    public void ShowCenter(string message, float seconds)
    {
        if (centerText == null) return;
        centerText.text = message;
        centerHideAt = Time.unscaledTime + seconds;
    }

    /// <summary>The wave banner under the top of the screen.</summary>
    public void ShowBanner(string message, float seconds)
    {
        if (bannerText == null) return;
        bannerText.text = message;
        bannerHideAt = Time.unscaledTime + seconds;
    }

    /// <summary>Small text under the crosshair for a pickup ("SHIELD", "SPREAD UP").</summary>
    public void ShowPickup(string message)
    {
        if (pickupText == null) return;
        pickupText.text = message;
        pickupHideAt = Time.unscaledTime + 1.4f;
    }

    public void FlashDamage() => flashUntil = Time.unscaledTime + 0.35f;

    /// <summary>Hides the whole HUD (during the story intro).</summary>
    public void SetVisible(bool visible)
    {
        Canvas c = GetComponent<Canvas>();
        if (c != null) c.enabled = visible;
    }

    public void SetBoss(BossController current) => boss = current;

    public void ShowPause(bool show)
    {
        if (pausePanel != null) pausePanel.SetActive(show);
        if (show) Select(pauseFirstButton);
    }

    /// <summary>The pause button in the top-right corner.</summary>
    public void PauseButton()
    {
        if (GameManager.Instance != null) GameManager.Instance.Pause();
    }

    public void ShowResults(int distance, int score, int crystals, int wave, int best, bool newBest)
    {
        if (resultsPanel == null) return;
        resultsPanel.SetActive(true);
        if (resultsDistanceText != null) resultsDistanceText.text = distance.ToString("N0") + " m";
        if (resultsScoreText != null) resultsScoreText.text = score.ToString("N0");
        if (resultsCrystalsText != null) resultsCrystalsText.text = "+" + crystals;
        if (resultsWaveText != null) resultsWaveText.text = wave.ToString();
        if (resultsBestText != null) resultsBestText.text = newBest ? "NEW BEST!" : "BEST  " + best.ToString("N0");
        Select(resultsFirstButton);
    }

    static void Select(GameObject button)
    {
        if (button != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button);
    }
}
