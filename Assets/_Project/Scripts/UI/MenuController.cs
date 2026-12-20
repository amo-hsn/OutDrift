using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// =============================================================
// MenuController
// PURPOSE: The Main Menu. Buttons: Start (Endless Run, with the story intro),
//          Multiplayer (Versus Arena), Shop (upgrades), Controls and Quit.
//          Switches between the Main, Shop and Controls panels, shows the
//          best score and crystal bank, and quits.
//          Works with mouse, keyboard and gamepad (the first button of
//          each panel is selected automatically).
// ATTACH TO: UI > Menu Canvas (MainMenu).
// SLOTS: the three panels, their first buttons, and the info texts.
//        Buttons call the public methods below (set in each Button's On Click).
// =============================================================
public class MenuController : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string endlessScene = "EndlessRun";
    [SerializeField] private string versusScene = "VersusArena";

    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject mainFirstButton;
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private GameObject shopFirstButton;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private GameObject controlsFirstButton;
    [Tooltip("Decoration shown only with the main panel (the planet).")]
    [SerializeField] private GameObject[] decor = new GameObject[0];

    [Header("Info")]
    [SerializeField] private TMP_Text bestScoreText;
    [SerializeField] private TMP_Text crystalBankText;

    void Start()
    {
        Time.timeScale = 1f;
        AudioManager.PlayMusic(Music.Menu);
        ShowMain();
    }

    void Update()
    {
        if (bestScoreText != null) bestScoreText.text = "BEST  " + SaveData.BestScore.ToString("N0");
        if (crystalBankText != null) crystalBankText.text = "CRYSTALS  " + SaveData.Crystals.ToString("N0");

        // Esc / Backspace / gamepad B returns to the main panel.
        bool back = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
        if (UnityEngine.InputSystem.Gamepad.current != null && UnityEngine.InputSystem.Gamepad.current.buttonEast.wasPressedThisFrame) back = true;
        if (back && (mainPanel == null || !mainPanel.activeSelf)) ShowMain();
    }

    public void PlayEndless()
    {
        AudioManager.Play(Sfx.UiClick);
        StoryIntro.ShowNextRun = true;
        SceneManager.LoadScene(endlessScene);
    }

    public void PlayVersus()
    {
        AudioManager.Play(Sfx.UiClick);
        SceneManager.LoadScene(versusScene);
    }

    public void ShowMain() => Show(mainPanel, mainFirstButton);
    public void ShowShop() => Show(shopPanel, shopFirstButton);
    public void ShowControls() => Show(controlsPanel, controlsFirstButton);

    public void Quit()
    {
        AudioManager.Play(Sfx.UiClick);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Show(GameObject panel, GameObject firstButton)
    {
        if (mainPanel != null) mainPanel.SetActive(panel == mainPanel);
        if (shopPanel != null) shopPanel.SetActive(panel == shopPanel);
        if (controlsPanel != null) controlsPanel.SetActive(panel == controlsPanel);
        foreach (GameObject d in decor) if (d != null) d.SetActive(panel == mainPanel);
        AudioManager.Play(Sfx.UiClick);
        if (firstButton != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(firstButton);
    }
}
