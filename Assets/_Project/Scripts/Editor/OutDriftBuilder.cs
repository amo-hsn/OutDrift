using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// =============================================================
// OutDriftBuilder (Editor only)  - part 1: assets and prefabs
// PURPOSE: Builds the whole game from the scripts, models, textures and
//          sounds in Assets/_Project, so the project is playable right away:
//          materials, model import settings, every prefab, the Duel Ship data,
//          the three scenes, lighting, skybox, post-processing and the
//          build settings. Safe to run again: it overwrites what it made.
// MENU: Tools > OutDrift > Build Everything
// ATTACH TO: nothing (editor menu, lives in an Editor folder).
// Part 2 (OutDriftSceneBuilder.cs) builds the scenes and UI.
// =============================================================
public static partial class OutDriftBuilder
{
    const string Root = "Assets/_Project";
    const string MatDir = Root + "/Materials";
    const string PrefabDir = Root + "/Prefabs";
    const string ModelDir = Root + "/Models";

    // Same names and values as Tools/Blender/nr_lib.py PALETTE.
    static readonly (string name, string hex, float metal, float rough, float emit)[] Palette =
    {
        ("Hull Light", "C9D1DE", 0.55f, 0.32f, 0f), ("Hull Steel", "8D99AE", 0.65f, 0.38f, 0f),
        ("Gunmetal", "3A4358", 0.70f, 0.45f, 0f), ("Team Accent", "3EE6E0", 0.20f, 0.30f, 0.6f),
        ("Glass", "1E3A5F", 0.10f, 0.05f, 0f), ("Engine Glow", "7FE9FF", 0f, 0.20f, 3.0f),
        ("Nav Red", "FF4D5E", 0f, 0.30f, 2.5f), ("Nav Green", "2ED47A", 0f, 0.30f, 2.5f),
        ("Enemy Hull", "5B4E63", 0.60f, 0.40f, 0f), ("Enemy Plate", "2E2838", 0.70f, 0.50f, 0f),
        ("Enemy Glow", "FF4D5E", 0f, 0.25f, 2.5f), ("Hazard", "FFB020", 0.20f, 0.40f, 0f),
        ("Hazard Glow", "FFB020", 0f, 0.30f, 2.5f), ("Rock", "6E5F55", 0f, 0.85f, 0f),
        ("Rock Dark", "4A3F39", 0f, 0.90f, 0f), ("Crystal", "FFD95A", 0f, 0.10f, 1.4f),
        ("Crystal Base", "B8923A", 0.40f, 0.40f, 0f), ("Fuel", "2ED47A", 0f, 0.20f, 1.6f),
        ("Ability", "E056FD", 0f, 0.15f, 2.0f), ("Soft White", "F2F4F8", 0.10f, 0.40f, 0f),
        ("Station Panel", "7A8599", 0.50f, 0.50f, 0f), ("Station Dark", "33415C", 0.60f, 0.55f, 0f),
        ("Warm Light", "FFD9A0", 0f, 0.30f, 2.5f), ("Spire Crystal", "9B6BFF", 0f, 0.08f, 1.0f),
        ("Laser", "FF6A3D", 0f, 0.20f, 4.0f),
        // Version 2 (palette sheet): same names as Tools/Blender/models_v2.py.
        ("Ship Hull", "7D8596", 0.55f, 0.36f, 0f), ("Ship Panel", "5C6475", 0.60f, 0.42f, 0f),
        ("Ship Dark", "2F3440", 0.65f, 0.48f, 0f), ("Canopy", "22335A", 0.10f, 0.05f, 0f),
        ("Pink Glow", "F472B6", 0f, 0.30f, 2.2f), ("Engine Pink", "F472B6", 0f, 0.20f, 4.0f),
        ("Green Glow", "3DDC6A", 0f, 0.30f, 2.2f), ("Engine Green", "3DDC6A", 0f, 0.20f, 4.0f),
        ("Orange Glow", "FF8A3D", 0f, 0.30f, 2.2f), ("Engine Orange", "FF8A3D", 0f, 0.20f, 4.0f),
        ("Cyan Light", "38BDF8", 0f, 0.30f, 2.5f),
        ("Old Hull", "5A5055", 0.50f, 0.55f, 0f), ("Old Plate", "3A3337", 0.60f, 0.50f, 0f),
        ("Rust", "7A4E3C", 0.30f, 0.85f, 0f), ("Threat Glow", "FF5A36", 0f, 0.25f, 3.0f),
        ("Threat Amber", "FFB020", 0f, 0.30f, 2.0f),
        ("Ruin Metal", "565869", 0.55f, 0.55f, 0f), ("Ruin Dark", "2C2D3A", 0.60f, 0.60f, 0f),
        ("Ruin Rock", "2E2A35", 0f, 0.92f, 0f), ("Dead Window", "A855F7", 0f, 0.30f, 1.2f),
        ("Pod Shell", "3A4050", 0.70f, 0.40f, 0f), ("Pod Core", "38BDF8", 0f, 0.20f, 3.0f),
        ("Arena Floor", "8E8794", 0.05f, 0.85f, 0f), ("Arena Stone", "6E6878", 0.10f, 0.80f, 0f),
        ("Arena Light", "F472B6", 0f, 0.30f, 2.5f), ("Meteor Rock", "4A4250", 0f, 0.88f, 0f),
        // Version 3 (approved redesigns): same names as Tools/Blender/models_v3.py.
        ("Faction Bronze", "6B5444", 0.55f, 0.42f, 0f), ("Faction Plate", "4A3A33", 0.60f, 0.48f, 0f),
        ("Faction Dark", "241A22", 0.65f, 0.55f, 0f), ("Faction Plum", "3B1E54", 0.50f, 0.50f, 0f),
        ("Faction Glow", "FF5A36", 0f, 0.25f, 3.2f), ("Faction Engine", "FF7A4D", 0f, 0.20f, 4.0f),
        ("Navy Panel", "2A3150", 0.60f, 0.45f, 0f), ("Wreck Hull", "8A919E", 0.55f, 0.45f, 0f),
        ("Wreck Dark", "3A3F4A", 0.60f, 0.55f, 0f), ("Scorch", "2A2526", 0.20f, 0.90f, 0f),
        ("Dead Cyan", "38BDF8", 0f, 0.30f, 0.8f), ("Spark", "FFB86B", 0f, 0.20f, 4.0f),
        ("Repair Glow", "3DDC97", 0f, 0.20f, 3.0f), ("Station Hull", "5C6475", 0.55f, 0.45f, 0f),
        ("Station Deck", "3A4152", 0.50f, 0.70f, 0f), ("Station Navy", "1A1B3A", 0.55f, 0.55f, 0f),
        ("Magenta Light", "DB2777", 0f, 0.30f, 2.5f), ("Faction Glass", "1A1426", 0.10f, 0.05f, 0f),
    };

    public static readonly Color P1Color = Hex("3DDC6A");   // Versus Player 1: green
    public static readonly Color P2Color = Hex("FF8A3D");   // Versus Player 2: orange
    public static readonly Color Cyan = Hex("38BDF8");      // Cyan Starlight (HUD, player shots)
    public static readonly Color Rose = Hex("F472B6");      // Neon Rose (player ship glow)
    public static readonly Color Lavender = Hex("A855F7");  // Electric Lavender

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

    [MenuItem("Tools/OutDrift/Build Everything", priority = 1)]
    public static void BuildEverything()
    {
        if (!TmpReady) ImportTmpThen(BuildAll);
        else BuildAll();
    }

    static void BuildAll()
    {
        try
        {
            EditorUtility.DisplayProgressBar("OutDrift", "Tags and layers", 0.05f);
            ProjectSetupTool.Run();
            RemoveOldAssets();
            EditorUtility.DisplayProgressBar("OutDrift", "Materials", 0.1f);
            BuildMaterials();
            EditorUtility.DisplayProgressBar("OutDrift", "Models, textures, audio", 0.2f);
            ImportModels();
            ImportTexturesAndAudio();
            EditorUtility.DisplayProgressBar("OutDrift", "Prefabs", 0.4f);
            BuildPrefabs();
            EditorUtility.DisplayProgressBar("OutDrift", "Ship data", 0.55f);
            BuildData();
            EditorUtility.DisplayProgressBar("OutDrift", "Scenes", 0.7f);
            BuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("OutDrift: build complete. Open Assets/_Project/Scenes/MainMenu and press Play.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    /// <summary>Batch-mode entry (no -quit: it exits by itself once the TMP import and build are done):
    /// Unity -batchmode -projectPath . -executeMethod OutDriftBuilder.BatchBuild</summary>
    public static void BatchBuild()
    {
        void Finish()
        {
            BuildAll();
            EditorApplication.Exit(0);
        }
        if (!TmpReady) ImportTmpThen(Finish);
        else Finish();
    }

    // ------------------------------------------------------------ helpers
    public static Color Hex(string hex, float a = 1f)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        c.a = a;
        return c;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static T SaveAsset<T>(T asset, string path) where T : Object
    {
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(asset, existing);
            return existing;
        }
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    /// <summary>Sets a private [SerializeField] by name ("player1.ship" for nested fields).</summary>
    public static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogError("OutDrift builder: no field '" + field + "' on " + target.GetType().Name);
            return;
        }
        Assign(p, value);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Assign(SerializedProperty p, object value)
    {
        switch (value)
        {
            case null: p.objectReferenceValue = null; break;
            case float f: p.floatValue = f; break;
            case int i: if (p.propertyType == SerializedPropertyType.Float) p.floatValue = i; else p.intValue = i; break;
            case bool b: p.boolValue = b; break;
            case string s: p.stringValue = s; break;
            case Color c: p.colorValue = c; break;
            case Vector2 v2: p.vector2Value = v2; break;
            case Vector3 v3: p.vector3Value = v3; break;
            case Vector2Int v2i: p.vector2IntValue = v2i; break;
            case LayerMask lm: p.intValue = lm.value; break;
            case Enum e: p.intValue = Convert.ToInt32(e); break;
            case Object o: p.objectReferenceValue = o; break;
            case System.Collections.IList list:
                p.arraySize = list.Count;
                for (int k = 0; k < list.Count; k++) Assign(p.GetArrayElementAtIndex(k), list[k]);
                break;
            default: Debug.LogError("OutDrift builder: unsupported value for " + p.name); break;
        }
    }

    public static Transform Find(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform c in parent)
        {
            Transform t = Find(c, name);
            if (t != null) return t;
        }
        return null;
    }

    static void SetLayer(GameObject go, string layer)
    {
        int l = LayerMask.NameToLayer(layer);
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = l;
    }

    static GameObject Model(string category, string name)
    {
        GameObject m = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/" + category + "/" + name + ".fbx");
        if (m == null) Debug.LogError("OutDrift builder: missing model " + category + "/" + name);
        return m;
    }

    /// <summary>New root object with the model inside it as a child called "Model".</summary>
    static GameObject Make(string name, string category = null, string model = null, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        if (model != null) AddModel(go.transform, category, model);
        return go;
    }

    static GameObject AddModel(Transform parent, string category, string model, string childName = "Model")
    {
        GameObject src = Model(category, model);
        if (src == null) return null;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        inst.name = childName;
        inst.transform.SetParent(parent, false);
        return inst;
    }

    static GameObject SavePrefab(GameObject go, string folder)
    {
        string path = PrefabDir + "/" + folder + "/" + go.name + ".prefab";
        EnsureFolder(PrefabDir + "/" + folder);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        prefabs[saved.name] = saved;
        return saved;
    }

    public static GameObject P(string name)
    {
        if (prefabs.TryGetValue(name, out GameObject p) && p != null) return p;
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { PrefabDir }))
        {
            GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (g != null && g.name == name) return prefabs[name] = g;
        }
        Debug.LogError("OutDrift builder: missing prefab " + name);
        return null;
    }

    static Rigidbody Kinematic(GameObject go)
    {
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.None;
        return rb;
    }

    static T AddCol<T>(GameObject go, bool trigger) where T : Collider
    {
        T c = go.AddComponent<T>();
        c.isTrigger = trigger;
        return c;
    }

    // ------------------------------------------------------------ setup steps
    static bool TmpReady => AssetDatabase.IsValidFolder("Assets/TextMesh Pro");

    /// <summary>Imports TextMesh Pro's fonts and settings (needed for every UI text), then runs next.
    /// Package import finishes later, so the build continues from the completed callback.</summary>
    static void ImportTmpThen(Action next)
    {
        string pkg = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
        if (!File.Exists(pkg))
        {
            Debug.LogWarning("OutDrift: import TMP Essentials via Window > TextMeshPro > Import TMP Essential Resources, then build again.");
            next();
            return;
        }
        AssetDatabase.ImportPackageCallback done = null;
        AssetDatabase.ImportPackageFailedCallback failed = null;
        done = _ =>
        {
            AssetDatabase.importPackageCompleted -= done;
            AssetDatabase.importPackageFailed -= failed;
            AssetDatabase.Refresh();
            next();
        };
        failed = (_, error) =>
        {
            AssetDatabase.importPackageCompleted -= done;
            AssetDatabase.importPackageFailed -= failed;
            Debug.LogError("OutDrift: TMP Essentials import failed: " + error);
            next();
        };
        AssetDatabase.importPackageCompleted += done;
        AssetDatabase.importPackageFailed += failed;
        AssetDatabase.ImportPackage(pkg, false);
    }

    static Material NewLit(string name, Color color, float metal, float smooth, float emit = 0f)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", smooth);
        if (emit > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * emit);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        return m;
    }

    static Material NewUnlit(string name, Color color, float intensity, bool transparent = false)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
        Color c = color * intensity;
        c.a = color.a;
        m.SetColor("_BaseColor", c);
        if (transparent) MakeTransparent(m, additive: true);
        return m;
    }

    static void MakeTransparent(Material m, bool additive)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    static void BuildMaterials()
    {
        EnsureFolder(MatDir);
        ConfigurePipelines();
        foreach (var e in Palette)
        {
            Material m = (e.emit <= 0f ? WeatheredMaterial(e.name, Hex(e.hex), e.metal) : null)
                         ?? NewLit(e.name, Hex(e.hex), e.metal, 1f - e.rough, e.emit);
            PolishMaterial(e.name, m);
            mats[e.name] = SaveAsset(m, MatDir + "/" + e.name + ".mat");
        }

        mats["Shot Player"] = SaveAsset(NewUnlit("Shot Player", Hex("7FD3FF"), 2f), MatDir + "/Shot Player.mat");
        mats["Shot Enemy"] = SaveAsset(NewUnlit("Shot Enemy", Hex("FF6A3D"), 1.5f), MatDir + "/Shot Enemy.mat");
        mats["Laser Beam"] = SaveAsset(NewUnlit("Laser Beam", Hex("FF5CF0"), 4f), MatDir + "/Laser Beam.mat");
        mats["Trail"] = SaveAsset(NewUnlit("Trail", Hex("FFFFFF", 0.6f), 1.5f, true), MatDir + "/Trail.mat");

        // Faint and matte so the view ahead stays clear while the shield is up.
        Material shield = NewLit("Shield", Hex("A855F7", 0.07f), 0f, 0.35f, 0.25f);
        MakeTransparent(shield, additive: false);
        mats["Shield"] = SaveAsset(shield, MatDir + "/Shield.mat");

        // Particles: start from URP's own particle material so the soft dot texture is included.
        Material src = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
        Material glow = src != null ? new Material(src) : NewUnlit("Particle Glow", Color.white, 1f, true);
        glow.name = "Particle Glow";
        glow.SetColor("_BaseColor", Color.white * 2f);
        MakeTransparent(glow, additive: true);
        mats["Particle Glow"] = SaveAsset(glow, MatDir + "/Particle Glow.mat");
        Material smoke = src != null ? new Material(src) : NewUnlit("Particle Smoke", Color.gray, 1f, true);
        smoke.name = "Particle Smoke";
        MakeTransparent(smoke, additive: false);
        mats["Particle Smoke"] = SaveAsset(smoke, MatDir + "/Particle Smoke.mat");

        var crystal = new Material(Shader.Find("OutDrift/Crystal")) { name = "Crystal Glass" };
        if (VisualUpgrade) crystal.SetFloat("_Glow", 1.2f);   // facets bloom above the 1.1 threshold
        mats["Crystal Glass"] = SaveAsset(crystal, MatDir + "/Crystal Glass.mat");
        foreach (var (name, hex) in PowerCoreColours)
            mats[name] = SaveAsset(NewLit(name, Hex(hex), 0f, 0.8f, 3f), MatDir + "/" + name + ".mat");
        mats["Shot Green"] = SaveAsset(NewUnlit("Shot Green", Hex("6FF09A"), 2f), MatDir + "/Shot Green.mat");
        mats["Shot Orange"] = SaveAsset(NewUnlit("Shot Orange", Hex("FFA060"), 2f), MatDir + "/Shot Orange.mat");
        mats["Shot Power"] = SaveAsset(NewUnlit("Shot Power", Hex("FFD1EA"), 4f), MatDir + "/Shot Power.mat");

        BuildShipSkins();

        // Skybox (panorama rendered by Tools/Blender/build_sky_v2.py).
        Texture2D sky = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Space Sky.png");
        var skyMat = new Material(Shader.Find("Skybox/Panoramic")) { name = "Space Sky" };
        skyMat.SetTexture("_MainTex", sky);
        // The upgrade's higher bloom threshold no longer lifts the nebula, so the sky gets more exposure.
        skyMat.SetFloat("_Exposure", VisualUpgrade ? 1.45f : 1.0f);
        skyMat.SetFloat("_Rotation", SkyRotation);
        skyMat.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
        skyMat.SetFloat("_Mapping", 1f);
        skyMat.SetFloat("_ImageType", 0f);
        mats["Space Sky"] = SaveAsset(skyMat, MatDir + "/Space Sky.mat");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Baked "real metal" materials for the three player fighters (textures made by
    /// Tools/Blender/build_fighter.py). The FBX material "&lt;Ship&gt; Skin" is mapped to these by name.</summary>
    static void BuildShipSkins()
    {
        foreach (string ship in new[] { "Player Ship", "Duel Ship Green", "Duel Ship Orange" })
        {
            string dir = Root + "/Textures/Ships/" + ship;
            Texture2D Tex(string suffix, bool srgb, bool normal = false)
            {
                string path = dir + " " + suffix + ".png";
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) { Debug.LogWarning("OutDrift: missing ship texture " + path); return null; }
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture = srgb;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.maxTextureSize = 2048;
                ti.mipmapEnabled = true;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            Texture2D baseMap = Tex("Base", true), metal = Tex("Metal", false), normalMap = Tex("Normal", false, true),
                      emission = Tex("Emission", true);
            if (baseMap == null) continue;
            var m = ShipSkinMaterial(ship);
            m.SetTexture("_BaseMap", baseMap);
            m.SetColor("_BaseColor", Color.white);
            if (metal != null)
            {
                m.SetTexture("_MetallicGlossMap", metal);   // R = metallic, A = smoothness
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Smoothness", 1f);
                m.SetFloat("_SmoothnessTextureChannel", 0f);
            }
            if (normalMap != null)
            {
                m.SetTexture("_BumpMap", normalMap);
                m.SetFloat("_BumpScale", 1f);
                m.EnableKeyword("_NORMALMAP");
            }
            if (emission != null)
            {
                m.SetTexture("_EmissionMap", emission);
                m.SetColor("_EmissionColor", Color.white * 1.8f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            mats[ship + " Skin"] = SaveAsset(m, MatDir + "/" + ship + " Skin.mat");
        }
    }

    static void ImportModels()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { ModelDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) continue;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            // Point every Blender material at the Unity material with the same name.
            foreach (var e in mats)
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), e.Key), e.Value);
            mi.SaveAndReimport();
        }
        GameObject ship = Model("Ships", "Player Ship");
        Transform muzzle = ship != null ? Find(ship.transform, "Muzzle Nose") : null;
        if (muzzle != null && muzzle.localPosition.z < 0f)
            Debug.LogWarning("OutDrift: models face -Z after import; check the FBX axis settings.");
    }

    static void ImportTexturesAndAudio()
    {
        var ti = AssetImporter.GetAtPath(Root + "/Textures/Space Sky.png") as TextureImporter;
        if (ti != null)
        {
            ti.maxTextureSize = 4096;
            ti.mipmapEnabled = false;
            ti.wrapModeU = TextureWrapMode.Repeat;
            ti.wrapModeV = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ai = (AudioImporter)AssetImporter.GetAtPath(path);
            bool music = path.Contains("/Music/") || path.Contains("/Ambience/");
            // Musical stings keep their stereo image; other effects are mono.
            bool sting = System.Array.Exists(new[] { "Victory Sting", "Wave Start", "Game Over", "Round Win" },
                                             n => path.EndsWith("/" + n + ".wav"));
            ai.forceToMono = !music && !sting;
            AudioImporterSampleSettings s = ai.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            ai.defaultSampleSettings = s;
            ai.SaveAndReimport();
        }
    }

    // ------------------------------------------------------------ clean-up of version 1 assets
    static readonly string[] OldModels =
    {
        "Ships/Falcon", "Ships/Viper", "Ships/Titan", "Ships/Phantom", "Enemies/Boss Carrier", "Enemies/Turret",
        "Obstacles/Gate Ring", "Obstacles/Pillar", "Obstacles/Girder", "Obstacles/Laser Fence",
        "Obstacles/Station Wreck", "Obstacles/Crystal Spire", "Obstacles/Turret Tower",
        "Environment/Space Station", "Environment/Satellite", "Environment/Cargo Cluster",
        "Environment/Arena Ring", "Environment/Launch Hangar", "Pickups/Ammo Crate", "Pickups/Fuel Cell",
        "Pickups/Ability Orb", "Meteors/Meteor Small A", "Meteors/Meteor Small B", "Meteors/Meteor Small C",
        "Meteors/Meteor Large A", "Meteors/Meteor Large B",
    };

    /// <summary>Removes models, prefabs, data and scenes the new design no longer uses.</summary>
    static void RemoveOldAssets()
    {
        foreach (string m in OldModels) AssetDatabase.DeleteAsset(ModelDir + "/" + m + ".fbx");
        AssetDatabase.DeleteAsset(PrefabDir);           // every prefab is rebuilt below
        AssetDatabase.DeleteAsset(Root + "/Data/Zones");
        foreach (string s in new[] { "Falcon", "Viper", "Titan", "Phantom" })
            AssetDatabase.DeleteAsset(Root + "/Data/Ships/" + s + ".asset");
        AssetDatabase.DeleteAsset(Root + "/Scenes/ShipSelect.unity");
        AssetDatabase.Refresh();
        prefabs.Clear();
    }

    /// <summary>Skybox turn (degrees) so the nebula band crosses the Endless Run view.</summary>
    const float SkyRotation = 115f;

    static readonly (string name, string hex)[] PowerCoreColours =
    {
        ("Core Shield", "A855F7"), ("Core Laser", "F472B6"), ("Core Power Shot", "FFFFFF"),
        ("Core Fire Rate", "FFD23F"), ("Core Spread", "38BDF8"),
    };

    // ------------------------------------------------------------ prefabs
    static void BuildPrefabs()
    {
        BuildEffects();
        BuildProjectiles();
        BuildAbilityProps();
        BuildPickups();
        BuildMeteors();
        BuildEnemies();
        BuildObstacles();
        BuildEnvironment();
        BuildPlayers();
        AssetDatabase.SaveAssets();
    }

    static ParticleSystem Particles(GameObject go, Material m, Color a, Color b, int burst, float speed, float size,
                                    float life, bool loop = false, float rate = 0f, float radius = 0.3f)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = loop ? 1f : 0.5f;
        main.loop = loop;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.simulationSpace = loop ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
        main.maxParticles = 500;
        var em = ps.emission;
        em.rateOverTime = rate;
        if (burst > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
        var shape = ps.shape;
        shape.shapeType = loop ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
        shape.radius = radius;
        shape.angle = 8f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = m;
        return ps;
    }

    static void BuildEffects()
    {
        Material glow = mats["Particle Glow"], smoke = mats["Particle Smoke"];

        GameObject e = Make("Explosion Small");
        Particles(e, glow, Hex("FFD27A"), Hex("FF5A36"), 30, 12f, 1.1f, 0.6f);
        var sm = Make("Smoke", parent: e.transform);
        Particles(sm, smoke, Hex("3A3346", 0.6f), Hex("1A1B3A", 0.5f), 10, 3f, 2.4f, 1.2f);
        e.AddComponent<PooledObject>();
        Set(e.GetComponent<PooledObject>(), "lifetime", 2f);
        SavePrefab(e, "Effects");

        e = Make("Explosion Large");
        Particles(e, glow, Hex("FFF1DC"), Hex("FF5A36"), 90, 30f, 3f, 1.0f, radius: 1.5f);
        sm = Make("Smoke", parent: e.transform);
        Particles(sm, smoke, Hex("3A3346", 0.6f), Hex("1A1B3A", 0.5f), 25, 8f, 7f, 2f, radius: 2f);
        var light = new GameObject("Flash").AddComponent<Light>();
        light.transform.SetParent(e.transform, false);
        light.color = Hex("FF8A3D");
        light.range = 45f;
        light.intensity = 8f;
        e.AddComponent<PooledObject>();
        Set(e.GetComponent<PooledObject>(), "lifetime", 3f);
        SavePrefab(e, "Effects");

        e = Make("Hit Spark");
        Particles(e, glow, Hex("F2F4F8"), Hex("38BDF8"), 12, 10f, 0.4f, 0.3f, radius: 0.1f);
        e.AddComponent<PooledObject>();
        Set(e.GetComponent<PooledObject>(), "lifetime", 1f);
        SavePrefab(e, "Effects");

        e = Make("Pickup Burst");
        Particles(e, glow, Hex("38BDF8"), Hex("A855F7"), 18, 6f, 0.5f, 0.5f);
        e.AddComponent<PooledObject>();
        Set(e.GetComponent<PooledObject>(), "lifetime", 1.2f);
        SavePrefab(e, "Effects");

        foreach (var (name, a, b) in new[]
                 {
                     ("Engine Flame", Hex("FFD1EA"), Rose), ("Engine Flame Green", Hex("C8FFD6"), P1Color),
                     ("Engine Flame Orange", Hex("FFE0C2"), P2Color),
                 })
        {
            e = Make(name);
            Particles(e, glow, a, b, 0, 7f, 0.75f, 0.25f, loop: true, rate: 60f, radius: 0.18f);
            e.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);  // blows backwards
            SavePrefab(e, "Effects");
        }
    }

    static GameObject Shot(string name, Material m, float radius, float length, Color trail, string layer,
                           float speed, float damage, float life)
    {
        GameObject go = Make(name);
        var bolt = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        bolt.name = "Bolt";
        Object.DestroyImmediate(bolt.GetComponent<Collider>());
        bolt.transform.SetParent(go.transform, false);
        bolt.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        bolt.transform.localScale = new Vector3(radius * 2f, length * 0.5f, radius * 2f);
        bolt.GetComponent<MeshRenderer>().sharedMaterial = m;
        bolt.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        var tr = go.AddComponent<TrailRenderer>();
        tr.sharedMaterial = mats["Trail"];
        tr.time = 0.08f;
        tr.widthMultiplier = radius * 1.6f;
        tr.startColor = trail;
        tr.endColor = new Color(trail.r, trail.g, trail.b, 0f);
        Kinematic(go);
        AddCol<SphereCollider>(go, true).radius = Mathf.Max(0.35f, radius * 2.2f);
        var p = go.AddComponent<Projectile>();
        Set(p, "speed", speed);
        Set(p, "damage", damage);
        Set(p, "lifetime", life);
        Set(p, "blockingLayers", (LayerMask)LayerMask.GetMask("Obstacle"));
        Set(p, "hitEffectPrefab", P("Hit Spark"));
        SetLayer(go, layer);
        return go;
    }

    static void BuildProjectiles()
    {
        SavePrefab(Shot("Blaster Shot", mats["Shot Player"], 0.11f, 1.4f, Cyan, "PlayerShot", 120f, 1f, 2f), "Projectiles");
        GameObject power = Shot("Heavy Shot", mats["Shot Power"], 0.3f, 2.4f, Rose, "PlayerShot", 130f, 40f, 2f);
        Set(power.GetComponent<Projectile>(), "pierce", true);
        SavePrefab(power, "Projectiles");
        SavePrefab(Shot("Shot Green", mats["Shot Green"], 0.12f, 1.4f, P1Color, "PlayerShot", 110f, 4f, 2f), "Projectiles");
        SavePrefab(Shot("Shot Orange", mats["Shot Orange"], 0.12f, 1.4f, P2Color, "PlayerShot", 110f, 4f, 2f), "Projectiles");
        GameObject es = Shot("Enemy Shot", mats["Shot Enemy"], 0.26f, 1.0f, Hex("FF5A36"), "EnemyShot", 45f, 10f, 5f);
        Set(es.GetComponent<Projectile>(), "moveWithWorld", true);
        Set(es.GetComponent<Projectile>(), "hitSound", Sfx.Hit);
        SavePrefab(es, "Projectiles");

        GameObject missile = Make("Missile", "Abilities", "Missile");
        Kinematic(missile);
        AddCol<SphereCollider>(missile, true).radius = 0.5f;
        var mp = missile.AddComponent<Projectile>();
        Set(mp, "speed", 55f);
        Set(mp, "damage", 8f);
        Set(mp, "lifetime", 4f);
        Set(mp, "explosionRadius", 3f);
        Set(mp, "homingTurnRate", 200f);
        Set(mp, "retargetRange", 120f);
        Set(mp, "blockingLayers", (LayerMask)LayerMask.GetMask("Obstacle"));
        Set(mp, "hitEffectPrefab", P("Explosion Small"));
        Set(mp, "hitSound", Sfx.ExplosionSmall);
        var smokeTrail = missile.AddComponent<TrailRenderer>();
        smokeTrail.sharedMaterial = mats["Trail"];
        smokeTrail.time = 0.4f;
        smokeTrail.widthMultiplier = 0.25f;
        SetLayer(missile, "PlayerShot");
        SavePrefab(missile, "Projectiles");

        GameObject bomblet = Make("Bomblet", "Abilities", "Bomblet");
        Kinematic(bomblet);
        AddCol<SphereCollider>(bomblet, true).radius = 0.4f;
        var bp = bomblet.AddComponent<Projectile>();
        Set(bp, "speed", 35f);
        Set(bp, "damage", 8f);
        Set(bp, "lifetime", 1.2f);
        Set(bp, "explosionRadius", 4f);
        Set(bp, "blockingLayers", (LayerMask)LayerMask.GetMask("Obstacle"));
        Set(bp, "hitEffectPrefab", P("Explosion Small"));
        Set(bp, "hitSound", Sfx.ExplosionSmall);
        SetLayer(bomblet, "PlayerShot");
        SavePrefab(bomblet, "Projectiles");
    }

    static void BuildAbilityProps()
    {
        GameObject bomb = Make("Cluster Bomb", "Abilities", "Cluster Bomb");
        Kinematic(bomb);
        var cb = bomb.AddComponent<ClusterBomb>();
        Set(cb, "bombletPrefab", P("Bomblet"));
        Set(cb, "visual", bomb.transform.Find("Model"));
        SetLayer(bomb, "PlayerShot");
        SavePrefab(bomb, "Abilities");

        // Kept so AbilityEffects can still use them later (not used by the current design).
        GameObject mine = Make("Mine", "Abilities", "Mine");
        Kinematic(mine);
        var blink = new GameObject("Blink Light").AddComponent<Light>();
        blink.transform.SetParent(mine.transform, false);
        blink.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        blink.color = Hex("FFB020");
        blink.range = 6f;
        blink.intensity = 3f;
        var mn = mine.AddComponent<Mine>();
        Set(mn, "explosionPrefab", P("Explosion Small"));
        Set(mn, "blinkLight", blink);
        Set(mn, "visual", mine.transform.Find("Model"));
        SetLayer(mine, "PlayerShot");
        SavePrefab(mine, "Abilities");

        GameObject hunter = Make("Hunter Drone", "Abilities", "Hunter Drone");
        Kinematic(hunter);
        AddCol<SphereCollider>(hunter, true).radius = 0.6f;
        Set(hunter.AddComponent<DroneBot>(), "explosionPrefab", P("Explosion Small"));
        SetLayer(hunter, "PlayerShot");
        SavePrefab(hunter, "Abilities");

        GameObject wing = Make("Wingman Bot", "Abilities", "Wingman Bot");
        Kinematic(wing);
        var wb = wing.AddComponent<DroneBot>();
        Set(wb, "shotPrefab", P("Blaster Shot"));
        Set(wb, "muzzle", Find(wing.transform, "Muzzle"));
        Set(wb, "explosionPrefab", P("Explosion Small"));
        SetLayer(wing, "PlayerShot");
        SavePrefab(wing, "Abilities");
    }

    static Light GlowLight(Transform parent, Color c, float range, float intensity)
    {
        var l = new GameObject("Glow").AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.color = c;
        l.range = range;
        l.intensity = intensity;
        l.shadows = LightShadows.None;
        return l;
    }

    static GameObject PickupPrefab(string name, string model, PickupType type, int amount, Sfx sound, float radius,
                                   float scale, Color glow)
    {
        GameObject go = Make(name, "Pickups", model);
        go.transform.Find("Model").localScale = Vector3.one * scale;
        Kinematic(go);
        AddCol<SphereCollider>(go, true).radius = radius;
        var pk = go.AddComponent<Pickup>();
        Set(pk, "type", type);
        Set(pk, "amount", amount);
        Set(pk, "collectSound", sound);
        Set(pk, "collectEffectPrefab", P("Pickup Burst"));
        Set(pk, "visual", go.transform.Find("Model"));
        go.AddComponent<CourseMover>();
        AddPickupGlow(go, glow, radius);
        SetLayer(go, "Pickup");
        return go;
    }

    /// <summary>Makes a pickup easy to see: a brighter point light plus a soft camera-facing halo, both pulsing.</summary>
    static void AddPickupGlow(GameObject go, Color glow, float radius)
    {
        Light light = GlowLight(go.transform, glow, 12f, 5f);
        var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        halo.name = "Halo";
        Object.DestroyImmediate(halo.GetComponent<Collider>());
        halo.transform.SetParent(go.transform, false);
        var mr = halo.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.sharedMaterial = HaloMaterial(glow);
        var pg = go.AddComponent<PickupGlow>();
        Set(pg, "halo", halo.transform);
        Set(pg, "glowLight", light);
        Set(pg, "haloSize", Mathf.Max(3f, radius * 2.6f));
    }

    /// <summary>One additive halo material per glow colour (soft dot from the particle material).</summary>
    static Material HaloMaterial(Color c)
    {
        string name = "Halo " + ColorUtility.ToHtmlStringRGB(c);
        if (mats.TryGetValue(name, out Material m) && m != null) return m;
        m = new Material(mats["Particle Glow"]) { name = name };
        m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.55f));
        return mats[name] = SaveAsset(m, MatDir + "/" + name + ".mat");
    }

    static void BuildPickups()
    {
        SavePrefab(PickupPrefab("Crystal", "Crystal", PickupType.Crystal, 1, Sfx.CrystalPickup, 1.4f, 1.3f, Cyan), "Pickups");
        SavePrefab(PickupPrefab("Crystal Cluster", "Crystal Cluster", PickupType.Crystal, 5, Sfx.PickupChime, 2.2f, 0.9f,
                                Lavender), "Pickups");
        SavePrefab(PickupPrefab("Repair Kit", "Repair Kit", PickupType.Repair, 35, Sfx.PickupChime, 1.8f, 1.2f,
                                Hex("3DDC97")), "Pickups");
        var power = new (string name, PickupType type, string core)[]
        {
            ("Power Shield", PickupType.Shield, "Core Shield"), ("Power Laser", PickupType.Laser, "Core Laser"),
            ("Power Shot", PickupType.PowerShot, "Core Power Shot"), ("Power Fire Rate", PickupType.FireRate, "Core Fire Rate"),
            ("Power Spread", PickupType.Spread, "Core Spread"),
        };
        foreach (var e in power)
        {
            // Each power has its own model (its own icon shape); every part named "Core..." takes its colour.
            GameObject go = PickupPrefab(e.name, e.name, e.type, 1, Sfx.ShieldUp, 2.0f, 1.1f,
                                         mats[e.core].GetColor("_BaseColor"));
            foreach (MeshRenderer mr in go.GetComponentsInChildren<MeshRenderer>(true))
                if (mr.name.StartsWith("Core")) mr.sharedMaterial = mats[e.core];
            SavePrefab(go, "Pickups");
        }
    }

    static void BuildMeteors()
    {
        foreach (var (name, radius, hp, dmg, mass) in new[]
                 {
                     ("Meteor Small", 1.25f, 3f, 5f, 15f), ("Meteor Medium", 2.4f, 8f, 10f, 60f),
                     ("Meteor Large", 4.3f, 16f, 15f, 200f),
                 })
        {
            GameObject go = Make(name, "Meteors", name);
            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.mass = mass;
            rb.linearDamping = 0f;
            rb.angularDamping = 0.05f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            AddCol<SphereCollider>(go, false).radius = radius;
            var rock = go.AddComponent<SpaceRock>();
            Set(rock, "baseMass", mass);
            Set(rock, "scaleRange", new Vector2(0.85f, 1.15f));
            if (name == "Meteor Large")
            {
                Set(rock, "splitPrefab", P("Meteor Small"));
                Set(rock, "splitCount", 3);
            }
            var h = go.AddComponent<Health>();
            Set(h, "team", Team.Neutral);
            Set(h, "maxHealth", hp);
            Set(h, "invulnerableAfterHit", 0f);
            Set(h, "deathEffectPrefab", P(radius > 2f ? "Explosion Large" : "Explosion Small"));
            Set(h, "deathSound", Sfx.MeteorHit);
            Set(h, "scoreValue", (int)(hp * 8));
            if (name != "Meteor Small")
            {
                var loot = go.AddComponent<LootDrop>();
                Set(loot, "crystalPrefab", P("Crystal"));
                Set(loot, "crystalChance", 0.5f);
                Set(loot, "crystalCount", new Vector2Int(1, 2));
                if (name == "Meteor Large")
                {
                    Set(loot, "clusterPrefab", P("Crystal Cluster"));
                    Set(loot, "clusterChance", 0.5f);
                }
            }
            var d = go.AddComponent<DamageOnContact>();
            Set(d, "damage", dmg);
            Set(d, "hurtsEnemies", true);
            Set(d, "cooldown", 0.8f);
            Set(d, "contactSound", Sfx.MeteorHit);
            go.AddComponent<CourseMover>();
            SetLayer(go, "Rock");
            SavePrefab(go, "Meteors");
        }

        // Scenery rocks: no physics, just a slow spin as they drift past.
        GameObject sr = Make("Space Rock", "Meteors", "Meteor Small");
        Set(sr.AddComponent<Rotator>(), "degreesPerSecond", new Vector3(12f, 20f, 6f));
        Set(sr.AddComponent<CourseMover>(), "speedMultiplier", 0.85f);
        Set(sr.GetComponent<CourseMover>(), "despawnZ", -60f);
        SavePrefab(sr, "Environment");
    }

    static Health EnemyHealth(GameObject go, float hp, int score, string explosion, DeathMode mode)
    {
        var h = go.AddComponent<Health>();
        Set(h, "team", Team.Enemy);
        Set(h, "maxHealth", hp);
        Set(h, "invulnerableAfterHit", 0f);
        Set(h, "deathMode", mode);
        Set(h, "deathEffectPrefab", P(explosion));
        Set(h, "deathSound", explosion == "Explosion Large" ? Sfx.ExplosionLarge : Sfx.ExplosionSmall);
        Set(h, "hitSound", Sfx.Hit);
        Set(h, "scoreValue", score);
        Set(h, "flashColor", Hex("FFE0D0"));
        return h;
    }

    static void Loot(GameObject go, float crystalChance, Vector2Int crystals, float powerChance, float clusterChance = 0f)
    {
        var loot = go.AddComponent<LootDrop>();
        Set(loot, "crystalPrefab", P("Crystal"));
        Set(loot, "clusterPrefab", P("Crystal Cluster"));
        Set(loot, "crystalChance", crystalChance);
        Set(loot, "crystalCount", crystals);
        Set(loot, "clusterChance", clusterChance);
        Set(loot, "powerUpChance", powerChance);
        var so = new SerializedObject(loot);
        SerializedProperty list = so.FindProperty("powerUps");
        var entries = new (string prefab, float weight, bool repair)[]
        {
            ("Power Fire Rate", 30f, false), ("Power Spread", 22f, false), ("Power Shield", 18f, false),
            ("Power Shot", 14f, false), ("Power Laser", 10f, false), ("Repair Kit", 28f, true),
        };
        list.arraySize = entries.Length;
        for (int i = 0; i < entries.Length; i++)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("prefab").objectReferenceValue = P(entries[i].prefab);
            e.FindPropertyRelative("weight").floatValue = entries[i].weight;
            e.FindPropertyRelative("isRepair").boolValue = entries[i].repair;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildEnemies()
    {
        // Drone: small wave enemy, two shots kill it. Fires single shots from its nose.
        GameObject go = Make("Enemy Drone", "Enemies", "Enemy Drone");
        Kinematic(go);
        AddCol<SphereCollider>(go, true).radius = 1.9f;
        EnemyHealth(go, 2f, 50, "Explosion Small", DeathMode.ReturnToPool);
        var droneAi = go.AddComponent<EnemyAI>();
        Set(droneAi, "type", EnemyType.Drone);
        Set(droneAi, "shotPrefab", P("Enemy Shot"));
        Set(droneAi, "fireInterval", 2.4f);
        Set(droneAi, "shotDamage", 6f);
        Set(droneAi, "engageSpeed", 11f);
        Loot(go, 0.25f, new Vector2Int(1, 1), 0.04f);
        var d = go.AddComponent<DamageOnContact>();
        Set(d, "damage", 10f);
        Set(d, "killSelfOnHit", true);
        SetLayer(go, "Enemy");
        SavePrefab(go, "Enemies");

        // Fighter
        go = Make("Enemy Fighter", "Enemies", "Enemy Fighter");
        Kinematic(go);
        AddCol<SphereCollider>(go, true).radius = 3.4f;   // blade wings span ~9 m
        EnemyHealth(go, 4f, 120, "Explosion Small", DeathMode.ReturnToPool);
        var ai = go.AddComponent<EnemyAI>();
        Set(ai, "type", EnemyType.Fighter);
        Set(ai, "shotPrefab", P("Enemy Shot"));
        Set(ai, "muzzles", new Object[] { Find(go.transform, "Muzzle Left"), Find(go.transform, "Muzzle Right") });
        Set(ai, "fireInterval", 1.4f);
        Loot(go, 0.5f, new Vector2Int(1, 2), 0.3f);
        d = go.AddComponent<DamageOnContact>();
        Set(d, "damage", 20f);
        Set(d, "killSelfOnHit", true);
        SetLayer(go, "Enemy");
        SavePrefab(go, "Enemies");

        // Kamikaze
        go = Make("Enemy Kamikaze", "Enemies", "Enemy Kamikaze");
        Kinematic(go);
        AddCol<SphereCollider>(go, true).radius = 1.8f;
        EnemyHealth(go, 3f, 150, "Explosion Small", DeathMode.ReturnToPool);
        var warn = new GameObject("Warning Light").AddComponent<Light>();
        warn.transform.SetParent(go.transform, false);
        warn.color = Hex("FFB020");
        warn.range = 16f;
        warn.intensity = 8f;
        warn.enabled = false;
        ai = go.AddComponent<EnemyAI>();
        Set(ai, "type", EnemyType.Kamikaze);
        Set(ai, "warningLight", warn);
        Loot(go, 0.6f, new Vector2Int(2, 2), 0.1f);
        d = go.AddComponent<DamageOnContact>();
        Set(d, "damage", 30f);
        Set(d, "killSelfOnHit", true);
        SetLayer(go, "Enemy");
        SavePrefab(go, "Enemies");

        // Gunship: big armoured enemy, always drops a power-up.
        go = Make("Enemy Gunship", "Enemies", "Enemy Gunship");
        Kinematic(go);
        var gbox = AddCol<BoxCollider>(go, true);
        gbox.size = new Vector3(11f, 3f, 10f);   // crescent wings + side cannon pods
        EnemyHealth(go, 18f, 500, "Explosion Large", DeathMode.ReturnToPool);
        ai = go.AddComponent<EnemyAI>();
        Set(ai, "type", EnemyType.Gunship);
        Set(ai, "shotPrefab", P("Enemy Shot"));
        Set(ai, "muzzles", new Object[] { Find(go.transform, "Muzzle Top") });
        Set(ai, "fireInterval", 2.4f);
        Set(ai, "shotDamage", 7f);
        Set(ai, "engageSpeed", 6f);
        Loot(go, 1f, new Vector2Int(3, 4), 1f, 0.3f);
        d = go.AddComponent<DamageOnContact>();
        Set(d, "damage", 30f);
        Set(d, "cooldown", 1f);
        SetLayer(go, "Enemy");
        SavePrefab(go, "Enemies");

        // Boss: Flagship 2187, with three glowing weak points.
        go = Make("Enemy Boss", "Enemies", "Enemy Boss");
        go.transform.Find("Model").localScale = Vector3.one * 1.3f;
        Kinematic(go);
        var blocker = new GameObject("Hull Blocker");
        blocker.transform.SetParent(go.transform, false);
        var bc = AddCol<BoxCollider>(blocker, true);
        bc.size = new Vector3(30f, 5f, 37f);   // crescent hull, 1.3x model scale
        Set(blocker.AddComponent<DamageOnContact>(), "damage", 40f);
        var weak = new List<Object>();
        for (int i = 1; i <= 3; i++)
        {
            Transform wp = Find(go.transform, "Weak Point " + i);
            var c = wp.gameObject.AddComponent<SphereCollider>();
            c.isTrigger = true;
            c.radius = 2.8f;
            weak.Add(EnemyHealth(wp.gameObject, 15f, 500, "Explosion Large", DeathMode.Deactivate));
            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "Weak Point Glow";
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(wp, false);
            marker.transform.localScale = Vector3.one * 1.6f;
            marker.GetComponent<MeshRenderer>().sharedMaterial = mats["Threat Glow"];
        }
        var boss = go.AddComponent<BossController>();
        Set(boss, "weakPoints", weak);
        Set(boss, "shotPrefab", P("Enemy Shot"));
        Set(boss, "spreadMuzzles", new Object[]
        {
            Find(go.transform, "Cannon Muzzle Left"), Find(go.transform, "Cannon Muzzle Right"),
            Find(go.transform, "Cannon Muzzle Center")
        });
        Set(boss, "dronePrefab", P("Enemy Drone"));
        Set(boss, "droneBay", Find(go.transform, "Drone Launch"));
        Set(boss, "bigExplosionPrefab", P("Explosion Large"));
        // The blocker stays on the Enemy layer: it hurts a ship that rams the hull, but
        // shots pass through it to the weak points (an Obstacle-layer blocker would stop them).
        SetLayer(go, "Enemy");
        SavePrefab(go, "Enemies");
    }

    static GameObject Obstacle(string name, float damage = 25f)
    {
        GameObject go = Make(name, "Obstacles", name);
        Kinematic(go);
        go.AddComponent<Obstacle>();
        Set(go.GetComponent<Obstacle>(), "randomFlipX", false);
        var d = go.AddComponent<DamageOnContact>();
        Set(d, "damage", damage);
        Set(d, "hurtsEnemies", false);
        Set(d, "cooldown", 1f);
        go.AddComponent<CourseMover>();
        return go;
    }

    /// <summary>Gives every child whose name starts with one of the prefixes a trigger box that fits its mesh.</summary>
    static void BoxesOn(GameObject go, params string[] prefixes)
    {
        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            foreach (string p in prefixes)
            {
                if (!mf.name.StartsWith(p)) continue;
                AddCol<BoxCollider>(mf.gameObject, true);
                break;
            }
        }
    }

    /// <summary>A ring of trigger boxes that follows a ring-shaped mesh (the Broken Gate).</summary>
    static void RingColliders(GameObject go, Transform ring, int bins, float thickness)
    {
        Mesh mesh = ring.GetComponent<MeshFilter>().sharedMesh;
        Matrix4x4 toRoot = go.transform.worldToLocalMatrix * ring.localToWorldMatrix;
        var pts = new List<Vector3>();
        foreach (Vector3 v in mesh.vertices) pts.Add(toRoot.MultiplyPoint3x4(v));
        Vector3 centre = Vector3.zero;
        foreach (Vector3 p in pts) centre += p;
        centre /= pts.Count;
        var sums = new Vector3[bins];
        var counts = new int[bins];
        foreach (Vector3 p in pts)
        {
            Vector3 d = p - centre;
            float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            int b = Mathf.Clamp((int)(Mathf.Repeat(a, 360f) / 360f * bins), 0, bins - 1);
            sums[b] += p;
            counts[b]++;
        }
        float arc = 2f * Mathf.PI * 7.4f / bins + 0.4f;
        for (int b = 0; b < bins; b++)
        {
            if (counts[b] < 8) continue;   // the broken gap
            Vector3 c = sums[b] / counts[b];
            var col = new GameObject("Ring Collider " + (b + 1));
            col.transform.SetParent(go.transform, false);
            col.transform.localPosition = c;
            Vector3 radial = (c - centre).normalized;
            col.transform.localRotation = Quaternion.LookRotation(Vector3.forward, radial);
            AddCol<BoxCollider>(col, true).size = new Vector3(arc, thickness, thickness);
        }
    }

    static void BuildObstacles()
    {
        GameObject go = Obstacle("Wrecked Cruiser", 30f);
        AddLightShafts(go);
        BoxesOn(go, "Hull ", "Belly ", "Deck ", "Bridge ", "Rib ", "Torn Plate ");
        SetLayer(go, "Obstacle");
        SavePrefab(go, "Obstacles");

        go = Obstacle("Broken Gate", 25f);
        RingColliders(go, Find(go.transform, "Ring"), 18, 2.0f);
        SetLayer(go, "Obstacle");
        SavePrefab(go, "Obstacles");

        go = Obstacle("Old Mine", 20f);
        AddCol<SphereCollider>(go, true).radius = 1.3f;
        var mh = go.AddComponent<Health>();
        Set(mh, "team", Team.Neutral);
        Set(mh, "maxHealth", 2f);
        Set(mh, "deathEffectPrefab", P("Explosion Small"));
        Set(mh, "scoreValue", 40);
        Set(go.GetComponent<DamageOnContact>(), "killSelfOnHit", true);
        GlowLight(go.transform, Hex("FF5A36"), 6f, 2f);
        SetLayer(go, "Obstacle");
        SavePrefab(go, "Obstacles");

        go = Obstacle("Defense Wall", 25f);
        BoxesOn(go, "Panel ", "Pylon ", "Laser ");
        var beams = new List<Object>();
        for (int i = 1; i <= 4; i++) beams.Add(Find(go.transform, "Laser " + i).gameObject);
        var beamLight = GlowLight(go.transform, Hex("FF5A36"), 14f, 4f);
        var lf = go.AddComponent<LaserFence>();
        Set(lf, "beams", beams);
        Set(lf, "beamLight", beamLight);
        SetLayer(go, "Obstacle");
        SavePrefab(go, "Obstacles");

        go = Obstacle("Debris Field", 20f);
        BoxesOn(go, "Beam", "Hull Plate", "Hull", "Wing Left", "Wing Right");
        SetLayer(go, "Obstacle");
        SavePrefab(go, "Obstacles");
    }

    static void BuildEnvironment()
    {
        // Crystal-covered asteroid: lines the lane as scenery and closes in during the Crystal Canyon layout.
        GameObject go = Make("Crystal Rock", "Environment", "Crystal Rock");
        Kinematic(go);
        AddCol<SphereCollider>(go, true).radius = 8.5f;
        var d = go.AddComponent<DamageOnContact>();
        Set(d, "damage", 20f);
        Set(d, "cooldown", 1f);
        Set(go.AddComponent<Rotator>(), "degreesPerSecond", new Vector3(2f, 5f, 1f));
        Set(go.GetComponent<Rotator>(), "ignorePause", false);
        Set(go.AddComponent<CourseMover>(), "despawnZ", -80f);
        GlowLight(go.transform, Hex("7FA8FF"), 30f, 2f);
        SetLayer(go, "Obstacle");
        SavePrefab(go, "Environment");

        SavePrefab(Make("Arena", "Environment", "Arena"), "Environment");
    }

    static LineRenderer LaserLine(Transform parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = mats["Laser Beam"];
        lr.widthMultiplier = 0.35f;
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.enabled = false;
        return lr;
    }

    /// <summary>Everything both modes' ships share: hull, weapon, shield bubble, abilities, engine flames.</summary>
    static GameObject ShipBase(string name, string model, Team team, string shot, string flame, bool endless)
    {
        GameObject go = Make(name, "Ships", model);
        Transform m = go.transform.Find("Model");
        go.tag = "Player";
        Kinematic(go).interpolation = RigidbodyInterpolation.Interpolate;
        AddCol<SphereCollider>(go, false).radius = 1.4f;

        var input = go.AddComponent<PlayerInputReader>();
        Set(input, "playerIndex", team == Team.Player2 ? 1 : 0);
        Set(input, "singlePlayer", endless);

        var h = go.AddComponent<Health>();
        Set(h, "team", team);
        Set(h, "maxHealth", 100f);
        Set(h, "invulnerableAfterHit", endless ? 1.2f : 0.2f);
        Set(h, "deathMode", DeathMode.StayActive);
        Set(h, "deathEffectPrefab", P("Explosion Large"));
        Set(h, "hitSound", Sfx.Hit);
        Set(h, "blinkWhileInvulnerable", endless);

        var w = go.AddComponent<WeaponSystem>();
        Set(w, "shotPrefab", P(shot));
        Set(w, "powerShotPrefab", endless ? P("Heavy Shot") : null);
        Set(w, "muzzle", Find(m, "Muzzle Nose"));

        var shield = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shield.name = "Shield Bubble";
        Object.DestroyImmediate(shield.GetComponent<Collider>());
        shield.transform.SetParent(go.transform, false);
        shield.transform.localScale = Vector3.one * 7.5f;
        shield.GetComponent<MeshRenderer>().sharedMaterial = mats["Shield"];
        shield.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        var launch = new GameObject("Launch Point").transform;
        launch.SetParent(go.transform, false);
        launch.localPosition = new Vector3(0f, -0.6f, 2f);

        var fx = go.AddComponent<AbilityEffects>();
        Set(fx, "homingMissilePrefab", P("Missile"));
        Set(fx, "clusterBombPrefab", P("Cluster Bomb"));
        Set(fx, "hunterDronePrefab", P("Hunter Drone"));
        Set(fx, "wingmanPrefab", P("Wingman Bot"));
        Set(fx, "minePrefab", P("Mine"));
        Set(fx, "shieldBubble", shield);
        Set(fx, "laserBeams", new Object[]
        {
            LaserLine(go.transform, "Laser Left", Find(m, "Muzzle Left").localPosition),
            LaserLine(go.transform, "Laser Right", Find(m, "Muzzle Right").localPosition)
        });
        Set(fx, "launchPoint", launch);
        Set(fx, "laserDuration", endless ? 40f : 4f);

        var flames = new List<Object>();
        foreach (Transform t in m.GetComponentsInChildren<Transform>())
        {
            if (!t.name.EndsWith("Flame")) continue;
            var f = (GameObject)PrefabUtility.InstantiatePrefab(P(flame));
            f.transform.SetParent(t, false);
            flames.Add(f.GetComponent<ParticleSystem>());
        }
        if (endless)
        {
            var ctrl = go.AddComponent<EndlessShipController>();
            Set(ctrl, "model", m);
            Set(ctrl, "engineFlames", flames);
        }
        return go;
    }

    static void BuildPlayers()
    {
        GameObject go = ShipBase("Player", "Player Ship", Team.Player1, "Blaster Shot", "Engine Flame", true);
        SetLayer(go, "Player");
        SavePrefab(go, "Player");

        foreach (var (name, team, shot, flame) in new[]
                 {
                     ("Duel Ship Green", Team.Player1, "Shot Green", "Engine Flame Green"),
                     ("Duel Ship Orange", Team.Player2, "Shot Orange", "Engine Flame Orange"),
                 })
        {
            go = ShipBase(name, name, team, shot, flame, false);
            go.AddComponent<EnergyMeter>();
            Set(go.AddComponent<DuelShipController>(), "model", go.transform.Find("Model"));
            SetLayer(go, "Player");
            SavePrefab(go, "Player");
        }
    }

    // ------------------------------------------------------------ data
    static ShipData duelShip;

    static void BuildData()
    {
        var s = ScriptableObject.CreateInstance<ShipData>();
        s.shipName = "Duel Ship";
        s.role = "Identical for both players";
        s.description = "Both players fly the same ship with the same power; only the colour differs.";
        s.modelPrefab = Model("Ships", "Duel Ship Green");
        s.maxHull = 120f;
        s.moveSpeed = 20f;
        s.fireRate = 5f;
        s.shotDamage = 4f;
        s.ability1 = AbilityType.HomingMissiles;
        s.ability1Cost = 30;
        s.ability2 = AbilityType.Shield;
        s.ability2Cost = 60;
        s.ultimate = AbilityType.ClusterBomb;
        s.ultimateCost = 100;
        duelShip = SaveAsset(s, Root + "/Data/Ships/Duel Ship.asset");
        AssetDatabase.SaveAssets();
    }
}
