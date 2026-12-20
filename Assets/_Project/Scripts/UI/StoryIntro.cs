using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================
// StoryIntro
// PURPOSE: The opening story of the Endless Run. The text types itself out
//          line by line, as if it is being read, over the dark nebula while
//          the ship cruises. Any key (or gamepad A / Start) skips it.
//          It only plays when the player chose Start on the Main Menu
//          (MenuController sets ShowNextRun), not on Restart / Play Again.
// ATTACH TO: UI > Story Canvas (EndlessRun).
// SLOTS: Panel (the dark backdrop that holds the text), Body Text, Hint Text,
//        Canvas Group (for the fade-out). Lines can be edited in the Inspector.
// =============================================================
public class StoryIntro : MonoBehaviour
{
    /// <summary>Set by the Main Menu's Start button.</summary>
    public static bool ShowNextRun;

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private CanvasGroup group;

    [TextArea(1, 3)]
    [SerializeField] private string[] lines =
    {
        "<b>YEAR 2390.</b>",
        "You took an unfamiliar route through the dark. Just another path between the stars.",
        "It led you here.",
        "Two hundred years ago, a war burned through this zone.",
        "The war ended. The machines that fought it were never told.",
        "Broken warships, shattered gates and forgotten minefields still drift where they fell.",
        "And the old war machines still patrol, their clocks frozen in 2187.",
        "To them, the war never ended, and you are the enemy.",
        "There is no turning back.",
        "<b>Reach the other side. Survive.</b>",
    };

    [SerializeField] private float charactersPerSecond = 34f;
    [SerializeField] private float pauseAfterLine = 0.55f;
    [SerializeField] private float holdAtEnd = 1.6f;
    [SerializeField] private float fadeTime = 0.7f;

    public bool Playing { get; private set; }

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    /// <summary>Plays the whole story. The GameManager waits for it to finish.</summary>
    public IEnumerator Play()
    {
        Playing = true;
        if (panel != null) panel.SetActive(true);
        if (group != null) group.alpha = 1f;
        if (hintText != null) hintText.text = "Press any key to skip";

        string full = string.Join("\n\n", lines);
        bodyText.text = full;
        bodyText.ForceMeshUpdate();
        bodyText.maxVisibleCharacters = 0;
        int total = bodyText.textInfo.characterCount;

        // Where each line ends (in visible characters), so we can pause there.
        int[] lineEnds = new int[lines.Length];
        int running = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            var tmp = bodyText.GetTextInfo(lines[i]);
            running += tmp.characterCount + (i < lines.Length - 1 ? 2 : 0);
            lineEnds[i] = Mathf.Min(running, total);
        }
        bodyText.text = full;
        bodyText.ForceMeshUpdate();
        bodyText.maxVisibleCharacters = 0;

        float shown = 0f;
        int line = 0;
        bool skipped = false;
        while (bodyText.maxVisibleCharacters < total)
        {
            if (SkipPressed()) { skipped = true; break; }
            int before = bodyText.maxVisibleCharacters;
            shown += charactersPerSecond * Time.unscaledDeltaTime;
            int target = Mathf.Min(lineEnds[line], Mathf.FloorToInt(shown));
            bodyText.maxVisibleCharacters = Mathf.Max(before, target);
            if (bodyText.maxVisibleCharacters / 3 != before / 3) AudioManager.Play(Sfx.UiClick);

            if (bodyText.maxVisibleCharacters >= lineEnds[line] && line < lines.Length - 1)
            {
                float wait = pauseAfterLine;
                while (wait > 0f && !skipped)
                {
                    if (SkipPressed()) skipped = true;
                    wait -= Time.unscaledDeltaTime;
                    yield return null;
                }
                if (skipped) break;
                line++;
                shown = lineEnds[line - 1];
            }
            yield return null;
        }

        if (!skipped)
        {
            bodyText.maxVisibleCharacters = total;
            float hold = holdAtEnd;
            while (hold > 0f && !SkipPressed())
            {
                hold -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            if (group != null) group.alpha = 1f - t / fadeTime;
            yield return null;
        }
        if (panel != null) panel.SetActive(false);
        Playing = false;
    }

    static bool SkipPressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        Gamepad pad = Gamepad.current;
        return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
    }
}
