// =============================================================
// SpaceDust
// PURPOSE: Layered space dust: soft, see-through cloud sheets tinted by the
//          purple-magenta nebula, drifting past at world speed. URP has no
//          volumetric fog, so this fakes it with a few dozen large, faint
//          camera-facing clouds that fade out near the camera (no popping)
//          and far away (into the scene fog). The dust thickens in the
//          Cruiser Crossing, Debris Belt and Crystal Canyon set pieces.
//          Lane mode: Endless Run (clouds stream toward the camera).
//          Shell mode: Versus Arena (clouds sit in a ring around the arena).
// ATTACH TO: Atmosphere > Space Dust (Endless Run and Versus Arena scenes).
// REQUIRED: a Dust Cloud material (URP Unlit, transparent, soft cloud texture).
// =============================================================
using UnityEngine;

public class SpaceDust : MonoBehaviour
{
    public enum Mode { Lane, Shell }

    [Header("Clouds")]
    [SerializeField] private Material cloudMaterial;
    [SerializeField] private int count = 28;
    [SerializeField] private Vector2 sizeRange = new Vector2(16f, 44f);
    [Tooltip("Nebula tints picked at random for each cloud.")]
    [SerializeField] private Color[] tints =
    {
        new Color(0.66f, 0.33f, 0.97f), new Color(0.86f, 0.27f, 0.64f), new Color(0.45f, 0.36f, 0.85f),
    };

    [Header("Area")]
    [SerializeField] private Mode mode = Mode.Lane;
    [Tooltip("Lane mode: half width, half height and depth ahead of the camera (m).")]
    [SerializeField] private Vector3 laneArea = new Vector3(60f, 28f, 260f);
    [SerializeField] private float laneCenterY = 1f;
    [Tooltip("Shell mode: inner and outer radius around this object (m).")]
    [SerializeField] private Vector2 shellRadius = new Vector2(80f, 170f);
    [SerializeField] private Vector2 shellHeight = new Vector2(-15f, 90f);

    [Header("Density")]
    [SerializeField] private float thinAlpha = 0.10f;
    [SerializeField] private float thickAlpha = 0.24f;
    [Tooltip("Clouds fade out when they come closer than this to the camera (m).")]
    [SerializeField] private float nearFade = 22f;
    [Tooltip("WaveDirector layouts with thicker dust: 0 Cruiser Crossing, 4 Debris Belt, 6 Crystal Canyon.")]
    [SerializeField] private int[] thickLayouts = { 0, 4, 6 };

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    Transform[] clouds;
    Renderer[] rends;
    Color[] colours;
    float[] rolls;
    MaterialPropertyBlock block;
    float density;
    System.Random rnd = new System.Random(11);

    float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

    void Awake()
    {
        block = new MaterialPropertyBlock();
        clouds = new Transform[count];
        rends = new Renderer[count];
        colours = new Color[count];
        rolls = new float[count];
        density = thinAlpha;
        for (int i = 0; i < count; i++)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Dust Cloud " + (i + 1);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = cloudMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            clouds[i] = q.transform;
            rends[i] = r;
            colours[i] = tints.Length > 0 ? tints[i % tints.Length] : Color.white;
            rolls[i] = R(0f, 360f);
            float size = R(sizeRange.x, sizeRange.y);
            q.transform.localScale = new Vector3(size * R(1.0f, 1.8f), size, 1f);
            Place(i, true);
        }
    }

    void Place(int i, bool anywhere)
    {
        if (mode == Mode.Lane)
        {
            float camZ = Camera.main != null ? Camera.main.transform.position.z : 0f;
            float z = anywhere ? R(camZ + nearFade, camZ + laneArea.z) : camZ + laneArea.z * R(0.85f, 1f);
            // Keep most clouds off to the sides and above/below, so the lane itself stays readable.
            float x = R(-laneArea.x, laneArea.x);
            if (Mathf.Abs(x) < 14f) x = Mathf.Sign(x == 0f ? 1f : x) * R(14f, laneArea.x);
            clouds[i].position = new Vector3(x, laneCenterY + R(-laneArea.y, laneArea.y), z);
        }
        else
        {
            float a = R(0f, Mathf.PI * 2f), d = R(shellRadius.x, shellRadius.y);
            Vector3 c = transform.position;
            clouds[i].position = c + new Vector3(Mathf.Cos(a) * d, R(shellHeight.x, shellHeight.y), Mathf.Sin(a) * d);
            // Face the arena centre once: split screen has two cameras, so no per-camera turning.
            Vector3 toCentre = c - clouds[i].position;
            toCentre.y *= 0.3f;
            clouds[i].rotation = Quaternion.LookRotation(-toCentre.normalized) * Quaternion.Euler(0f, 0f, rolls[i]);
        }
    }

    bool InThickZone()
    {
        int id = WaveDirector.CurrentLayout;
        if (id < 0) return false;
        foreach (int t in thickLayouts) if (t == id || (t == 6 && id >= 6)) return true;
        return false;
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        float target = mode == Mode.Lane && InThickZone() ? thickAlpha : thinAlpha;
        density = Mathf.MoveTowards(density, target, Time.deltaTime * 0.08f);
        float step = mode == Mode.Lane ? GameManager.WorldSpeed * Time.deltaTime : 0f;

        for (int i = 0; i < clouds.Length; i++)
        {
            Transform t = clouds[i];
            if (mode == Mode.Lane)
            {
                t.position += Vector3.back * step;
                if (cam != null && t.position.z < cam.transform.position.z - 5f) Place(i, false);
                if (cam != null)
                    t.rotation = Quaternion.LookRotation(t.position - cam.transform.position) * Quaternion.Euler(0f, 0f, rolls[i]);
            }

            float fade = 1f;
            if (cam != null)
            {
                float dist = Vector3.Distance(t.position, cam.transform.position);
                fade = Mathf.Clamp01((dist - nearFade * 0.4f) / (nearFade * 0.6f));
                if (mode == Mode.Lane) fade *= Mathf.Clamp01((laneArea.z - (t.position.z - cam.transform.position.z)) / 40f);
            }
            Color c = colours[i];
            c.a = density * fade;
            block.SetColor(BaseColorId, c);
            rends[i].SetPropertyBlock(block);
        }
    }
}
