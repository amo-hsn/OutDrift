// =============================================================
// OutDriftVisuals (editor)
// PURPOSE: The "visual upgrade" look, applied by Build Everything:
//          - weathered materials (procedural grime, scorch, dust, grain,
//            panel seams, bumps and dirt-driven smoothness) for metal,
//            wrecks and rock, using the OutDrift/Weathered shader
//          - clear coat on the three player ships' painted skins
//          - soft shadows and screen space ambient occlusion on the render
//            pipelines (the browser build uses the Mobile one)
//          - a low, warm starlight key light with long soft shadows and a
//            faint cool nebula fill
//          - bloom only above 1.0 (emissive parts), ACES tone mapping and
//            speed-scaled motion blur
//          - layered space dust, light shafts past the wrecked cruiser and
//            realtime reflection probes
// ATTACH TO: nothing (called from OutDriftBuilder / OutDriftSceneBuilder).
// =============================================================
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class OutDriftBuilder
{
    /// <summary>Set to false to build the original look (flat Lit materials, no dust, old lighting).</summary>
    public static bool VisualUpgrade = true;

    // ------------------------------------------------------------ materials
    struct Weather
    {
        public float smooth, dirty, grime, scorch, dust, patch, grainSize, grain, brushed, seams, panel, rivets, bump, pits;
    }

    static readonly Weather RockW = new Weather { smooth = 0.15f, dirty = 0.08f, grime = 0.45f, scorch = 0.1f, dust = 0.35f, patch = 4f,
        grainSize = 0.05f, grain = 0.28f, brushed = 0f, seams = 0f, panel = 1f, rivets = 0f, bump = 1.6f, pits = 0.75f };
    static readonly Weather StoneW = new Weather { smooth = 0.2f, dirty = 0.1f, grime = 0.35f, scorch = 0.05f, dust = 0.3f, patch = 6f,
        grainSize = 0.06f, grain = 0.1f, brushed = 0f, seams = 0.35f, panel = 4f, rivets = 0f, bump = 0.5f, pits = 0.3f };
    static readonly Weather FactionW = new Weather { smooth = 0.62f, dirty = 0.18f, grime = 0.45f, scorch = 0.3f, dust = 0f, patch = 2.5f,
        grainSize = 0.03f, grain = 0.08f, brushed = 0.5f, seams = 0.9f, panel = 1.2f, rivets = 0.5f, bump = 1f, pits = 0.15f };
    static readonly Weather CleanW = new Weather { smooth = 0.65f, dirty = 0.25f, grime = 0.3f, scorch = 0.1f, dust = 0f, patch = 2.5f,
        grainSize = 0.03f, grain = 0.07f, brushed = 0.6f, seams = 0.8f, panel = 1.4f, rivets = 0.5f, bump = 0.8f, pits = 0.05f };
    static readonly Weather WreckW = new Weather { smooth = 0.4f, dirty = 0.12f, grime = 0.6f, scorch = 0.55f, dust = 0.2f, patch = 3f,
        grainSize = 0.04f, grain = 0.12f, brushed = 0.3f, seams = 0.9f, panel = 1.6f, rivets = 0.6f, bump = 1.3f, pits = 0.45f };
    static readonly Weather ScorchW = new Weather { smooth = 0.15f, dirty = 0.08f, grime = 0.5f, scorch = 0.4f, dust = 0.1f, patch = 2f,
        grainSize = 0.04f, grain = 0.2f, brushed = 0f, seams = 0.3f, panel = 1.6f, rivets = 0.2f, bump = 1.2f, pits = 0.5f };

    static bool Has(string name, params string[] names) => names.Contains(name);

    /// <summary>The weathered version of a palette material, or null when it should stay plain Lit
    /// (glowing parts, glass and paint that must stay clean).</summary>
    static Material WeatheredMaterial(string name, Color color, float metal)
    {
        if (!VisualUpgrade) return null;
        Weather w;
        if (Has(name, "Rock", "Rock Dark", "Meteor Rock", "Ruin Rock")) w = RockW;
        else if (Has(name, "Arena Floor", "Arena Stone")) w = StoneW;
        else if (Has(name, "Faction Bronze", "Faction Plate", "Faction Dark", "Faction Plum", "Enemy Hull", "Enemy Plate")) w = FactionW;
        else if (Has(name, "Wreck Hull", "Wreck Dark", "Old Hull", "Old Plate", "Ruin Metal", "Ruin Dark")) w = WreckW;
        else if (Has(name, "Scorch", "Rust")) w = ScorchW;
        else if (Has(name, "Hull Light", "Hull Steel", "Gunmetal", "Ship Hull", "Ship Panel", "Ship Dark", "Station Panel",
                     "Station Dark", "Station Hull", "Station Deck", "Station Navy", "Navy Panel", "Pod Shell", "Crystal Base",
                     "Hazard")) w = CleanW;
        else return null;

        Shader sh = Shader.Find("OutDrift/Weathered");
        if (sh == null) { Debug.LogWarning("OutDrift: Weathered shader missing, using Lit for " + name); return null; }
        var m = new Material(sh) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", w.smooth);
        m.SetFloat("_DirtySmoothness", w.dirty);
        m.SetFloat("_Grime", w.grime);
        m.SetFloat("_Scorch", w.scorch);
        m.SetFloat("_Dust", w.dust);
        m.SetFloat("_PatchSize", w.patch);
        m.SetFloat("_GrainSize", w.grainSize);
        m.SetFloat("_Grain", w.grain);
        m.SetFloat("_Brushed", w.brushed);
        m.SetFloat("_Seams", w.seams);
        m.SetFloat("_PanelSize", w.panel);
        m.SetFloat("_Rivets", w.rivets);
        m.SetFloat("_Bump", w.bump);
        m.SetFloat("_Pits", w.pits);
        // Patch colours follow the base: grime is a darker, browner version, dust a paler one.
        Color.RGBToHSV(color, out float hh, out float ss, out float vv);
        m.SetColor("_GrimeColor", Color.HSVToRGB(Mathf.Repeat(hh + 0.02f, 1f), Mathf.Min(1f, ss + 0.15f), vv * 0.45f));
        m.SetColor("_DustColor", Color.Lerp(color, new Color(0.78f, 0.74f, 0.8f), 0.45f));
        m.SetColor("_ScorchColor", new Color(0.05f, 0.04f, 0.045f));
        return m;
    }

    /// <summary>Small finishing touches on plain Lit palette materials.</summary>
    static void PolishMaterial(string name, Material m)
    {
        if (!VisualUpgrade) return;
        if (Has(name, "Glass", "Canopy", "Faction Glass")) m.SetFloat("_Smoothness", 0.95f);   // mirror-like cockpit glass
    }

    /// <summary>The three player ships: Complex Lit with a clear coat over the painted metal.</summary>
    static Material ShipSkinMaterial(string ship)
    {
        if (!VisualUpgrade) return new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = ship + " Skin" };
        var m = new Material(Shader.Find("Universal Render Pipeline/Complex Lit")) { name = ship + " Skin" };
        m.SetFloat("_ClearCoat", 1f);
        m.SetFloat("_ClearCoatMask", 0.6f);
        m.SetFloat("_ClearCoatSmoothness", 0.95f);
        m.EnableKeyword("_CLEARCOAT");
        return m;
    }

    // ------------------------------------------------------------ render pipelines
    static void SetProp(SerializedObject so, string name, float v)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null) { Debug.LogWarning("OutDrift: pipeline setting not found: " + name); return; }
        switch (p.propertyType)
        {
            case SerializedPropertyType.Boolean: p.boolValue = v != 0f; break;
            case SerializedPropertyType.Float: p.floatValue = v; break;
            default: p.intValue = (int)v; break;
        }
    }

    /// <summary>Soft shadows, full render scale and ambient occlusion on both quality levels.
    /// The browser build uses the Mobile level, which had shadows and features switched off.</summary>
    static void ConfigurePipelines()
    {
        if (!VisualUpgrade) return;
        foreach (string path in new[] { "Assets/Settings/Mobile_RPAsset.asset", "Assets/Settings/PC_RPAsset.asset" })
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null) continue;
            var so = new SerializedObject(asset);
            SetProp(so, "m_MainLightShadowsSupported", 1f);
            SetProp(so, "m_MainLightShadowmapResolution", 2048f);
            SetProp(so, "m_SoftShadowsSupported", 1f);
            SetProp(so, "m_SoftShadowQuality", 2f);          // medium
            SetProp(so, "m_ShadowCascadeCount", 2f);
            SetProp(so, "m_ShadowDistance", 150f);
            SetProp(so, "m_RenderScale", 1f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        var pc = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        var mobile = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Mobile_Renderer.asset");
        ScreenSpaceAmbientOcclusion template = pc != null ? pc.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault() : null;
        foreach (UniversalRendererData rd in new[] { pc, mobile })
        {
            if (rd == null) continue;
            var ao = rd.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
            if (ao == null && template != null)
            {
                // A copy of the PC one keeps its blue noise textures.
                ao = Object.Instantiate(template);
                ao.name = "ScreenSpaceAmbientOcclusion";
                AssetDatabase.AddObjectToAsset(ao, rd);
                rd.rendererFeatures.Add(ao);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ao, out string _, out long id);
                var rso = new SerializedObject(rd);
                SerializedProperty map = rso.FindProperty("m_RendererFeatureMap");
                map.InsertArrayElementAtIndex(map.arraySize);
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                rso.ApplyModifiedPropertiesWithoutUndo();
            }
            if (ao == null) continue;
            ao.SetActive(true);
            var aso = new SerializedObject(ao);
            SetProp(aso, "m_Settings.Intensity", 1.1f);
            SetProp(aso, "m_Settings.Radius", 0.9f);
            SetProp(aso, "m_Settings.DirectLightingStrength", 0.3f);
            SetProp(aso, "m_Settings.Falloff", 150f);
            SetProp(aso, "m_Settings.Downsample", rd == mobile ? 1f : 0f);   // half resolution in the browser
            aso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ao);
            EditorUtility.SetDirty(rd);
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Bloom only on HDR emission (above 1.0) and motion blur ready for SpeedBlur.</summary>
    static void UpgradePost(VolumeProfile profile)
    {
        if (!VisualUpgrade) return;
        if (profile.TryGet(out Bloom bloom))
        {
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(1.0f);
        }
        var mb = profile.Add<MotionBlur>(true);
        mb.mode.Override(MotionBlurMode.CameraAndObjects);
        mb.quality.Override(MotionBlurQuality.Medium);
        mb.intensity.Override(0f);   // SpeedBlur raises it in the Endless Run; no blur elsewhere
        mb.clamp.Override(0.04f);
    }

    // ------------------------------------------------------------ lighting
    static readonly Color NebulaFog = new Color(0.11f, 0.07f, 0.19f);

    /// <summary>Low warm starlight (17 degrees above the flight plane) with long soft shadows,
    /// and a faint cool nebula fill from the other side.</summary>
    static void UpgradeLighting(Light sun, Light fill)
    {
        if (!VisualUpgrade) return;
        sun.color = Hex("FFE7CC");
        sun.intensity = 1.9f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sun.shadowNormalBias = 0.6f;
        sun.transform.rotation = Quaternion.Euler(17f, -58f, 0f);
        fill.name = "Nebula Fill";
        fill.color = Hex("8E86FF");
        fill.intensity = 0.4f;
        fill.transform.rotation = Quaternion.Euler(28f, 140f, 0f);
        RenderSettings.ambientSkyColor = Hex("4A4A86");
        RenderSettings.ambientEquatorColor = Hex("36305E");
        RenderSettings.ambientGroundColor = Hex("1C1A38");
        RenderSettings.fogColor = NebulaFog;
        RenderSettings.reflectionIntensity = 1f;
    }

    // ------------------------------------------------------------ generated textures
    static float VNoise(float x, float y, int seed)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float H(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263 + seed * 2147483647); h = (h ^ (h >> 13)) * 1274126177u; return (h & 0xFFFF) / 65535f; }
        return Mathf.Lerp(Mathf.Lerp(H(xi, yi), H(xi + 1, yi), fx), Mathf.Lerp(H(xi, yi + 1), H(xi + 1, yi + 1), fx), fy);
    }

    static float Fbm2(float x, float y, int seed)
    {
        float s = 0f, a = 0.5f;
        for (int o = 0; o < 5; o++) { s += a * VNoise(x, y, seed + o); x *= 2.03f; y *= 2.03f; a *= 0.5f; }
        return s / 0.97f;
    }

    static Texture2D SaveGeneratedTexture(string name, int w, int h, System.Func<float, float, float> alpha)
    {
        string dir = Root + "/Textures/Generated";
        EnsureFolder(dir);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((x + 0.5f) / w, (y + 0.5f) / h)));
        tex.SetPixels32(px);
        string path = dir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = true;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material dustMat, shaftMat;

    static Material DustMaterial()
    {
        if (dustMat != null) return dustMat;
        // Soft cloud: a lumpy round falloff carved by layered noise.
        Texture2D tex = SaveGeneratedTexture("Dust Cloud", 256, 256, (u, v) =>
        {
            float dx = u - 0.5f, dy = v - 0.5f;
            float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
            float n = Fbm2(u * 4f, v * 4f, 3);
            float edge = Mathf.Clamp01(1f - r * (0.75f + n * 0.5f));
            return Mathf.Pow(edge, 1.6f) * Mathf.SmoothStep(0.25f, 0.85f, n + 0.15f);
        });
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Dust Cloud" };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(0.7f, 0.4f, 0.95f, 0.15f));
        MakeTransparent(m, additive: false);
        dustMat = SaveAsset(m, MatDir + "/Dust Cloud.mat");
        return dustMat;
    }

    static Material ShaftMaterial()
    {
        if (shaftMat != null) return shaftMat;
        // A ray: bright down the middle, streaky, fading at both ends.
        Texture2D tex = SaveGeneratedTexture("Light Shaft", 64, 256, (u, v) =>
        {
            float across = Mathf.Pow(1f - Mathf.Abs(u - 0.5f) * 2f, 1.8f);
            float ends = Mathf.Sin(v * Mathf.PI);
            float streak = 0.6f + 0.4f * VNoise(u * 9f, v * 1.5f, 7);
            return across * ends * ends * streak;
        });
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Light Shaft" };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(1f, 0.86f, 0.7f, 0.16f));
        MakeTransparent(m, additive: true);
        shaftMat = SaveAsset(m, MatDir + "/Light Shaft.mat");
        return shaftMat;
    }

    // ------------------------------------------------------------ scene dressing
    /// <summary>Atmosphere group: space dust and a realtime reflection probe.</summary>
    static void AddAtmosphere(bool endless, Transform cam)
    {
        if (!VisualUpgrade) return;
        var group = Group("Atmosphere");

        var dust = new GameObject("Space Dust").AddComponent<SpaceDust>();
        dust.transform.SetParent(group, false);
        Set(dust, "cloudMaterial", DustMaterial());
        Set(dust, "mode", endless ? SpaceDust.Mode.Lane : SpaceDust.Mode.Shell);
        if (!endless)
        {
            dust.transform.position = new Vector3(0f, 20f, 0f);
            Set(dust, "count", 34);
            Set(dust, "sizeRange", new Vector2(40f, 90f));
            Set(dust, "thinAlpha", 0.13f);
        }

        var probeGo = new GameObject("Reflection Probe");
        probeGo.transform.SetParent(group, false);
        var probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.hdr = true;
        probe.clearFlags = ReflectionProbeClearFlags.Skybox;
        probe.resolution = endless ? 64 : 128;
        probe.size = endless ? new Vector3(160f, 120f, 320f) : new Vector3(320f, 180f, 320f);
        probe.importance = 1;
        probe.farClipPlane = endless ? 300f : 400f;
        var refresher = probeGo.AddComponent<ProbeRefresher>();
        if (endless) Set(refresher, "follow", cam);
        else
        {
            probeGo.transform.position = new Vector3(0f, 20f, 0f);
            Set(refresher, "interval", 0f);
        }

        if (endless)
        {
            var vol = Object.FindFirstObjectByType<Volume>();
            if (vol != null) vol.gameObject.AddComponent<SpeedBlur>();
        }
    }

    /// <summary>Three faint starlight shafts cutting past the wrecked cruiser.</summary>
    static void AddLightShafts(GameObject cruiser)
    {
        if (!VisualUpgrade) return;
        var group = new GameObject("Light Shafts").transform;
        group.SetParent(cruiser.transform, false);
        Vector3[] spots = { new Vector3(-9f, 4f, -2f), new Vector3(1.5f, 6f, 3f), new Vector3(10f, 3f, -1f) };
        for (int i = 0; i < spots.Length; i++)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Light Shaft " + (i + 1);
            q.transform.SetParent(group, false);
            q.transform.localPosition = spots[i];
            q.transform.localScale = new Vector3(3.5f + i, 48f, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = ShaftMaterial();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            q.AddComponent<LightShaft>();
        }
    }
}
