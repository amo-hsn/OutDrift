using UnityEngine;

// =============================================================
// TeamColor
// PURPOSE: Paints a model's light strips in any colour without a separate
//          material, by finding material slots named "Team Accent".
//          Optional helper: the current ships already have their own green,
//          orange and pink materials, so nothing uses it by default.
//          Health calls Apply() after a hit flash if it is present.
// ATTACH TO: nothing by default. Add it to a model with "Team Accent"
//            material slots (for example the Wingman Bot) to recolour it.
// =============================================================
public class TeamColor : MonoBehaviour
{
    [SerializeField] private Color color = new Color32(0x3E, 0xE6, 0xE0, 0xFF);
    [Tooltip("How strongly the accent glows (HDR). 2 to 4 works well with the Bloom settings.")]
    [SerializeField, Min(0f)] private float glow = 3f;
    [SerializeField] private string materialNamePrefix = "Team Accent";

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    public Color Color => color;

    void Start() => Apply();

    public void SetColor(Color newColor)
    {
        color = newColor;
        Apply();
    }

    /// <summary>Re-applies the colour to every accent slot (also called after a hit flash).</summary>
    public void Apply()
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].name.StartsWith(materialNamePrefix)) continue;
                mats[i].EnableKeyword("_EMISSION");
                r.GetPropertyBlock(block, i);
                block.SetColor(BaseColorId, color);
                block.SetColor(EmissionId, color * glow);
                r.SetPropertyBlock(block, i);
            }
        }
        foreach (TrailRenderer t in GetComponentsInChildren<TrailRenderer>(true))
        {
            t.startColor = new Color(color.r, color.g, color.b, 0.8f);
            t.endColor = new Color(color.r, color.g, color.b, 0f);
        }
    }
}
