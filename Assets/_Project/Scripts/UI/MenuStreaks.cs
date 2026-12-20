using UnityEngine;

// =============================================================
// MenuStreaks
// PURPOSE: Shooting-star streaks that fly diagonally across the right side
//          of the Main Menu (down and to the left, like the reference), each
//          with a random speed, length and brightness. Purely decorative.
// ATTACH TO: UI > Menu Canvas > Streaks (MainMenu).
// SLOTS: Streaks = the Streak 1-6 images (children). They are reused forever.
// =============================================================
public class MenuStreaks : MonoBehaviour
{
    [SerializeField] private RectTransform[] streaks = new RectTransform[0];
    [Tooltip("Area the streaks fly through, in canvas units (x min, y min, x max, y max) from the centre.")]
    [SerializeField] private Vector4 area = new Vector4(-120f, -520f, 980f, 560f);
    [SerializeField] private Vector2 speedRange = new Vector2(700f, 1300f);
    [SerializeField] private float angle = -158f;

    private float[] speed, wait;
    private Vector2 dir;

    void Awake()
    {
        speed = new float[streaks.Length];
        wait = new float[streaks.Length];
        dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
        for (int i = 0; i < streaks.Length; i++)
        {
            streaks[i].localRotation = Quaternion.Euler(0f, 0f, angle);   // bright head leads
            Respawn(i, Random.Range(0f, 3f));
        }
    }

    void Respawn(int i, float delay)
    {
        wait[i] = delay;
        speed[i] = Random.Range(speedRange.x, speedRange.y);
        RectTransform s = streaks[i];
        s.anchoredPosition = new Vector2(Random.Range(area.x + 300f, area.z + 200f), area.w + Random.Range(0f, 120f));
        s.sizeDelta = new Vector2(Random.Range(90f, 220f), Random.Range(3f, 6f));
        var img = s.GetComponent<UnityEngine.UI.Image>();
        if (img != null) img.color = new Color(1f, 0.92f, 1f, Random.Range(0.35f, 0.85f));
        s.gameObject.SetActive(false);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < streaks.Length; i++)
        {
            if (wait[i] > 0f)
            {
                wait[i] -= dt;
                if (wait[i] <= 0f) streaks[i].gameObject.SetActive(true);
                continue;
            }
            streaks[i].anchoredPosition += dir * speed[i] * dt;
            Vector2 p = streaks[i].anchoredPosition;
            if (p.x < area.x || p.y < area.y) Respawn(i, Random.Range(0.8f, 4f));
        }
    }
}
