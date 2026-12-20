using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// =============================================================
// StoryIntro
// PURPOSE: The opening "transmission" of the Endless Run. Over the dark
//          nebula it shows the year in a glowing bracket, then types the story
//          one line at a time, as if it is being read, with a glowing cyan
//          cursor at the end of the text. Finished lines stay on screen,
//          separated by thin divider lines; once five lines are showing, older
//          lines slide up and fade. "TRANSMISSION IN PROGRESS..." labels and
//          sound-wave bars frame the screen and move while text is typing.
//          Controls: SPACE (or gamepad A) finishes the line being typed, or
//          moves on to the next line; Esc or Backspace (or gamepad Start) skips the story.
//          It only plays when the player chose Start on the Main Menu
//          (MenuController sets ShowNextRun), not on Restart / Play Again.
// ATTACH TO: UI > Story Canvas (EndlessRun).
// SLOTS: Panel, Canvas Group, Year Text, Lines (container), Line Template,
//        Divider Template, Cursor, Prompt, Transmission Labels, Wave Bars.
//        The lines can be edited in the Inspector.
// =============================================================
public class StoryIntro : MonoBehaviour
{
    /// <summary>Set by the Main Menu's Start button.</summary>
    public static bool ShowNextRun;

    [Header("Parts")]
    [SerializeField] private GameObject panel;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private CanvasGroup yearGroup;
    [SerializeField] private TMP_Text yearText;
    [SerializeField] private RectTransform lines;
    [SerializeField] private TMP_Text lineTemplate;
    [SerializeField] private RectTransform dividerTemplate;
    [SerializeField] private RectTransform cursor;
    [SerializeField] private TMP_Text prompt;
    [SerializeField] private TMP_Text[] transmissionLabels = new TMP_Text[0];
    [SerializeField] private RectTransform[] waveBars = new RectTransform[0];

    [Header("Story")]
    [SerializeField] private string year = "YEAR 2390.";
    [TextArea(1, 3)]
    [SerializeField] private string[] storyLines =
    {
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

    [Header("Timing and layout")]
    [SerializeField] private float charactersPerSecond = 32f;
    [SerializeField] private float pauseAfterLine = 1.3f;
    [SerializeField] private float lineSpacing = 92f;
    [SerializeField, Min(1)] private int visibleLines = 5;
    [SerializeField] private float fadeTime = 0.7f;

    public bool Playing { get; private set; }

    private readonly List<TMP_Text> shown = new List<TMP_Text>();
    private readonly List<RectTransform> dividers = new List<RectTransform>();
    private float[] barBase;
    private float energy;     // how lively the wave bars are (high while typing)
    private float baseY;      // where the lines container starts

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
        if (lines != null) baseY = lines.anchoredPosition.y;
        if (lineTemplate != null) lineTemplate.gameObject.SetActive(false);
        if (dividerTemplate != null) dividerTemplate.gameObject.SetActive(false);
        barBase = new float[waveBars.Length];
        for (int i = 0; i < waveBars.Length; i++) barBase[i] = waveBars[i] != null ? waveBars[i].sizeDelta.y : 10f;
    }

    /// <summary>Plays the whole story. The GameManager waits for it to finish.</summary>
    public IEnumerator Play()
    {
        Playing = true;
        if (panel != null) panel.SetActive(true);
        if (group != null) group.alpha = 1f;
        if (yearText != null) yearText.text = year;
        if (cursor != null) cursor.gameObject.SetActive(false);

        // The year fades in first.
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            if (yearGroup != null) yearGroup.alpha = t / 0.6f;
            Animate(0.3f);
            yield return null;
        }
        if (yearGroup != null) yearGroup.alpha = 1f;

        bool skipAll = false;
        for (int i = 0; i < storyLines.Length && !skipAll; i++)
        {
            TMP_Text line = AddLine(i);
            line.text = storyLines[i];
            line.ForceMeshUpdate();
            int total = line.textInfo.characterCount;
            line.maxVisibleCharacters = 0;
            if (cursor != null) cursor.gameObject.SetActive(true);

            // Type the line.
            float shownChars = 0f;
            while (line.maxVisibleCharacters < total)
            {
                if (SkipAllPressed()) { skipAll = true; break; }
                if (NextPressed()) { line.maxVisibleCharacters = total; break; }
                int before = line.maxVisibleCharacters;
                shownChars += charactersPerSecond * Time.unscaledDeltaTime;
                line.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shownChars));
                if (line.maxVisibleCharacters / 3 != before / 3) AudioManager.Play(Sfx.TypeTick);
                PlaceCursor(line);
                Animate(1f);
                yield return null;
            }
            if (skipAll) break;
            line.maxVisibleCharacters = total;
            PlaceCursor(line);

            // Hold, then move on (SPACE moves on at once). The last line waits longer.
            float hold = i == storyLines.Length - 1 ? 3f : pauseAfterLine;
            yield return null;
            while (hold > 0f)
            {
                if (SkipAllPressed()) { skipAll = true; break; }
                if (NextPressed()) break;
                hold -= Time.unscaledDeltaTime;
                BlinkCursor();
                Animate(0.25f);
                yield return null;
            }
        }

        if (cursor != null) cursor.gameObject.SetActive(false);
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            if (group != null) group.alpha = 1f - t / fadeTime;
            Animate(0.1f);
            yield return null;
        }
        if (panel != null) panel.SetActive(false);
        Playing = false;
    }

    TMP_Text AddLine(int index)
    {
        TMP_Text line = Instantiate(lineTemplate, lines);
        line.gameObject.SetActive(true);
        line.name = "Line " + (index + 1);
        line.rectTransform.anchoredPosition = new Vector2(0f, -index * lineSpacing);
        shown.Add(line);
        if (index > 0 && dividerTemplate != null)
        {
            RectTransform d = Instantiate(dividerTemplate, lines);
            d.gameObject.SetActive(true);
            d.anchoredPosition = new Vector2(0f, -(index - 0.5f) * lineSpacing);
            dividers.Add(d);
        }
        StartCoroutine(ScrollTo(Mathf.Max(0, index - (visibleLines - 1)) * lineSpacing));
        return line;
    }

    /// <summary>Slides the lines up so the newest one stays in view; lines above the window fade out.</summary>
    IEnumerator ScrollTo(float y)
    {
        Vector2 from = lines.anchoredPosition, to = new Vector2(from.x, baseY + y);
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            lines.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / 0.35f));
            FadeOld();
            yield return null;
        }
        lines.anchoredPosition = to;
        FadeOld();
    }

    void FadeOld()
    {
        float top = lines.anchoredPosition.y - baseY;
        for (int i = 0; i < shown.Count; i++)
        {
            float y = -i * lineSpacing + top;           // 0 = first slot
            float a = Mathf.Clamp01(1f - y / (lineSpacing * 0.9f));
            shown[i].alpha = a;
        }
        for (int i = 0; i < dividers.Count; i++)
        {
            float y = -(i + 0.5f) * lineSpacing + top;
            var g = dividers[i].GetComponent<Graphic>();
            if (g != null) g.canvasRenderer.SetAlpha(Mathf.Clamp01(1f - y / (lineSpacing * 0.5f)));
        }
    }

    void PlaceCursor(TMP_Text line)
    {
        if (cursor == null) return;
        TMP_TextInfo info = line.textInfo;
        int last = Mathf.Clamp(line.maxVisibleCharacters - 1, 0, Mathf.Max(0, info.characterCount - 1));
        Vector3 local;
        if (info.characterCount == 0 || line.maxVisibleCharacters == 0)
            local = new Vector3(-line.preferredWidth * 0.5f, 0f, 0f);
        else
        {
            TMP_CharacterInfo c = info.characterInfo[last];
            local = new Vector3(c.xAdvance + 8f, (c.baseLine + c.ascender) * 0.5f - 4f, 0f);
        }
        cursor.position = line.transform.TransformPoint(local);
        var g = cursor.GetComponent<Graphic>();
        if (g != null) g.canvasRenderer.SetAlpha(1f);
    }

    void BlinkCursor()
    {
        if (cursor == null) return;
        var g = cursor.GetComponent<Graphic>();
        if (g != null) g.canvasRenderer.SetAlpha(Mathf.Repeat(Time.unscaledTime * 1.8f, 1f) < 0.55f ? 1f : 0.1f);
    }

    /// <summary>Moves the sound-wave bars and the "TRANSMISSION IN PROGRESS" dots.</summary>
    void Animate(float liveliness)
    {
        energy = Mathf.Lerp(energy, liveliness, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
        float t = Time.unscaledTime;
        for (int i = 0; i < waveBars.Length; i++)
        {
            if (waveBars[i] == null) continue;
            float n = Mathf.PerlinNoise(i * 0.37f, t * 3.5f);
            float h = barBase[i] * (0.25f + n * (0.4f + energy * 1.4f));
            waveBars[i].sizeDelta = new Vector2(waveBars[i].sizeDelta.x, h);
        }
        int dots = 1 + (int)(t * 2.5f) % 3;
        foreach (TMP_Text l in transmissionLabels)
            if (l != null) l.text = "TRANSMISSION IN PROGRESS" + new string('.', dots);
        if (prompt != null) prompt.alpha = 0.75f + 0.25f * Mathf.Sin(t * 3f);
    }

    static bool NextPressed()
    {
        if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)) return true;
        Gamepad pad = Gamepad.current;
        return pad != null && pad.buttonSouth.wasPressedThisFrame;
    }

    static bool SkipAllPressed()
    {
        if (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.backspaceKey.wasPressedThisFrame)) return true;
        Gamepad pad = Gamepad.current;
        return pad != null && pad.startButton.wasPressedThisFrame;
    }
}
