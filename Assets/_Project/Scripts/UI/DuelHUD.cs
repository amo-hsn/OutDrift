using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// =============================================================
// DuelHUD
// PURPOSE: The Versus screen overlay. Each half shows its player's hull bar,
//          energy bar with three cost marks (30 / 60 / 100), the three
//          ability names lit up when affordable, the boost-ready bar and
//          the player's own crosshair, and a rival marker (over the rival, or at
//          the screen edge with an arrow and the distance when they are out of view). The centre shows the round timer, round-win
//          pips for both players, countdown text, and the Pause and
//          Results panels.
// ATTACH TO: UI > Duel HUD Canvas (VersusArena), Screen Space - Overlay.
// SLOTS: Duel Manager, one Side block per player, and the centre elements.
// =============================================================
public class DuelHUD : MonoBehaviour
{
    [System.Serializable]
    public class Side
    {
        public Image hullFill;
        public Image energyFill;
        public TMP_Text shipNameText;
        public TMP_Text[] abilityTexts = new TMP_Text[3];
        public Image dashFill;
        public RectTransform crosshair;
        public Camera camera;
        [Tooltip("Marks where the rival is: over them when visible, at the screen edge with an arrow when not.")]
        public RectTransform rivalMarker;
        public RectTransform rivalArrow;
        public TMP_Text rivalDistance;
        public Image[] roundPips = new Image[2];
    }

    [SerializeField] private DuelManager manager;
    [SerializeField] private Side player1 = new Side();
    [SerializeField] private Side player2 = new Side();

    [Header("Centre")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text centerText;

    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject pauseFirstButton;
    [SerializeField] private GameObject resultsPanel;
    [SerializeField] private GameObject resultsFirstButton;
    [SerializeField] private TMP_Text resultsTitleText;
    [SerializeField] private TMP_Text resultsScoreText;

    [Header("Colours (palette)")]
    [SerializeField] private Color readyColor = new Color32(0xF2, 0xF4, 0xF8, 0xFF);
    [SerializeField] private Color notReadyColor = new Color32(0xA9, 0xB4, 0xD0, 0x80);
    [SerializeField] private Color pipOnColor = new Color32(0xFF, 0xD9, 0x5A, 0xFF);
    [SerializeField] private Color pipOffColor = new Color32(0xA9, 0xB4, 0xD0, 0x40);
    [SerializeField] private Color timerWarningColor = new Color32(0xFF, 0x4D, 0x5E, 0xFF);

    private float centerHideAt;

    void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (resultsPanel != null) resultsPanel.SetActive(false);
    }

    void Update()
    {
        if (manager == null) return;
        UpdateSide(player1, manager.Player1);
        UpdateSide(player2, manager.Player2);

        if (timerText != null)
        {
            float t = Mathf.Max(0f, manager.TimeLeft);
            timerText.text = Mathf.CeilToInt(t).ToString();
            timerText.color = t <= 10f || manager.SuddenDeath ? timerWarningColor : readyColor;
        }
        if (centerText != null && Time.unscaledTime > centerHideAt) centerText.text = "";
    }

    /// <summary>Places the rival marker on this player's half of the screen.</summary>
    void UpdateRivalMarker(Side ui, DuelManager.Fighter f)
    {
        if (ui.rivalMarker == null || ui.camera == null) return;
        Transform rival = f.ship.Opponent;
        bool show = rival != null && rival.gameObject.activeInHierarchy && (f.health == null || !f.health.IsDead);
        ui.rivalMarker.gameObject.SetActive(show);
        if (!show) return;

        Rect r = ui.camera.pixelRect;
        Vector3 sp = ui.camera.WorldToScreenPoint(rival.position + Vector3.up * 1.5f);
        Vector2 centre = r.center;
        Vector2 p = new Vector2(sp.x, sp.y);
        if (sp.z < 0f) p = centre - (p - centre);               // behind the camera: mirror it
        Rect inner = new Rect(r.x + 40f, r.y + 40f, r.width - 80f, r.height - 80f);
        bool onScreen = sp.z > 0f && inner.Contains(p);

        if (onScreen)
        {
            ui.rivalMarker.position = p;
            ui.rivalMarker.localRotation = Quaternion.identity;
            if (ui.rivalArrow != null) ui.rivalArrow.gameObject.SetActive(false);
        }
        else
        {
            Vector2 dir = (p - centre).sqrMagnitude > 1f ? (p - centre).normalized : Vector2.down;
            // Push the point out from the centre until it touches the inner rectangle's edge.
            float tx = Mathf.Abs(dir.x) > 0.001f ? (inner.width * 0.5f) / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = Mathf.Abs(dir.y) > 0.001f ? (inner.height * 0.5f) / Mathf.Abs(dir.y) : float.MaxValue;
            ui.rivalMarker.position = centre + dir * Mathf.Min(tx, ty);
            ui.rivalMarker.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            if (ui.rivalArrow != null) ui.rivalArrow.gameObject.SetActive(true);
        }
        if (ui.rivalDistance != null)
        {
            ui.rivalDistance.text = Mathf.RoundToInt(Vector3.Distance(f.ship.transform.position, rival.position)) + " m";
            ui.rivalDistance.rectTransform.rotation = Quaternion.identity;
        }
    }

    void UpdateSide(Side ui, DuelManager.Fighter f)
    {
        if (f.ship == null) return;
        if (ui.hullFill != null && f.health != null) ui.hullFill.fillAmount = f.health.Fraction;
        if (ui.energyFill != null && f.energy != null) ui.energyFill.fillAmount = f.energy.Fraction;
        if (ui.dashFill != null) ui.dashFill.fillAmount = f.ship.DashReadyFraction;

        // Each player's crosshair, drawn through their own camera (their half of the screen).
        if (ui.crosshair != null && ui.camera != null && f.weapon != null)
        {
            Vector3 sp = ui.camera.WorldToScreenPoint(f.weapon.AimPoint);
            bool show = sp.z > 0f && f.health != null && !f.health.IsDead;
            ui.crosshair.gameObject.SetActive(show);
            ui.crosshair.position = new Vector3(sp.x, sp.y, 0f);
        }

        UpdateRivalMarker(ui, f);

        ShipData d = f.ship.Data;
        if (d != null)
        {
            SetAbility(ui, 0, d.ability1, d.ability1Cost, f.energy);
            SetAbility(ui, 1, d.ability2, d.ability2Cost, f.energy);
            SetAbility(ui, 2, d.ultimate, d.ultimateCost, f.energy);
        }

        for (int i = 0; i < ui.roundPips.Length; i++)
            if (ui.roundPips[i] != null) ui.roundPips[i].color = i < f.roundsWon ? pipOnColor : pipOffColor;
    }

    void SetAbility(Side ui, int i, AbilityType type, int cost, EnergyMeter energy)
    {
        if (i >= ui.abilityTexts.Length || ui.abilityTexts[i] == null) return;
        ui.abilityTexts[i].text = AbilityInfo.Name(type) + "  " + cost;
        ui.abilityTexts[i].color = energy != null && energy.CanAfford(cost) ? readyColor : notReadyColor;
    }

    public void ShowCenter(string message, float seconds)
    {
        if (centerText == null) return;
        centerText.text = message;
        centerHideAt = Time.unscaledTime + seconds;
    }

    public void ShowPause(bool show)
    {
        if (pausePanel != null) pausePanel.SetActive(show);
        if (show) Select(pauseFirstButton);
    }

    public void ShowResults(int winner, int p1Rounds, int p2Rounds)
    {
        if (resultsPanel == null) return;
        resultsPanel.SetActive(true);
        if (resultsTitleText != null) resultsTitleText.text = "PLAYER " + winner + " WINS!";
        if (resultsScoreText != null) resultsScoreText.text = p1Rounds + "  -  " + p2Rounds;
        Select(resultsFirstButton);
    }

    static void Select(GameObject button)
    {
        if (button != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button);
    }
}
