using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// =============================================================
// OutDriftBuilder (Editor only)  - part 2: scenes, lighting and UI
// Builds MainMenu, EndlessRun and VersusArena with the game palette
// (void black / navy / indigo environment, cyan UI, magenta-rose accents),
// the dark nebula skybox, post-processing and every menu and HUD, then
// fills the build settings.
// =============================================================
public static partial class OutDriftBuilder
{
    const string SceneDir = Root + "/Scenes";
    static readonly Color UiPanel = Hex("0B0D1C", 0.86f);
    static readonly Color UiText = Hex("F2F4F8");
    static readonly Color UiQuiet = Hex("A9B4D0");
    static readonly Color UiBarBack = Hex("1A1B3A", 0.85f);
    static readonly Color UiEdge = Hex("38BDF8", 0.55f);
    static VolumeProfile postProfile;
    static LightingSettings lighting;

    static void BuildScenes()
    {
        BuildSharedSettings();
        if (sprPanel == null) BuildUiArt();
        MakeTitleGlow();
        string menu = BuildMainMenu();
        string run = BuildEndlessRun();
        string arena = BuildVersusArena();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(menu, true), new EditorBuildSettingsScene(run, true),
            new EditorBuildSettingsScene(arena, true),
        };
        if (AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.DeleteAsset("Assets/Scenes");  // template sample
        EditorSceneManager.OpenScene(menu);
    }

    // ------------------------------------------------------------ shared
    static void BuildSharedSettings()
    {
        string profilePath = Root + "/Settings/Post Processing.asset";
        EnsureFolder(Root + "/Settings");
        AssetDatabase.DeleteAsset(profilePath);
        postProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(postProfile, profilePath);
        var tm = postProfile.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.ACES);
        var bloom = postProfile.Add<Bloom>(true);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(0.9f);
        bloom.scatter.Override(0.7f);
        var ca = postProfile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.35f);
        ca.saturation.Override(8f);
        var vig = postProfile.Add<Vignette>(true);
        vig.intensity.Override(0.25f);
        vig.smoothness.Override(0.45f);
        UpgradePost(postProfile);
        foreach (VolumeComponent c in postProfile.components) AssetDatabase.AddObjectToAsset(c, postProfile);
        EditorUtility.SetDirty(postProfile);

        string lightPath = Root + "/Settings/Lighting.lighting";
        lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>(lightPath);
        if (lighting == null)
        {
            lighting = new LightingSettings { name = "Lighting" };
            AssetDatabase.CreateAsset(lighting, lightPath);
        }
        lighting.bakedGI = false;
        lighting.realtimeGI = false;
        AssetDatabase.SaveAssets();
    }

    static Scene NewScene()
    {
        Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Lightmapping.lightingSettings = lighting;
        return s;
    }

    static string SaveScene(Scene s, string name)
    {
        EnsureFolder(SceneDir);
        string path = SceneDir + "/" + name + ".unity";
        EditorSceneManager.SaveScene(s, path);
        return path;
    }

    /// <summary>Dark space lighting from the palette: a cool white key light, a violet rim light
    /// from the front, dim navy ambient and fog that fades distant things into Obsidian Navy.</summary>
    static Light SetupLighting(float fogDensity)
    {
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Hex("F4F0FF");
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.6f;
        sunGo.transform.rotation = Quaternion.Euler(38f, -32f, 0f);

        var rimGo = new GameObject("Rim Light");
        var rim = rimGo.AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.color = Hex("B58CFF");
        rim.intensity = 0.7f;
        rim.shadows = LightShadows.None;
        rimGo.transform.rotation = Quaternion.Euler(20f, 160f, 0f);

        RenderSettings.sun = sun;
        RenderSettings.skybox = mats["Space Sky"];
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("343666");
        RenderSettings.ambientEquatorColor = Hex("23244A");
        RenderSettings.ambientGroundColor = Hex("12142C");
        RenderSettings.fog = fogDensity > 0f;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.fogColor = Hex("0E1122");
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        UpgradeLighting(sun, rim);

        var vol = new GameObject("Post Processing").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = postProfile;
        return sun;
    }

    static Camera NewCamera(string name, Vector3 pos, Vector3 lookAt, bool listener = true)
    {
        var go = new GameObject(name);
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 65f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 1500f;
        go.transform.position = pos;
        go.transform.LookAt(lookAt);
        if (listener)
        {
            go.AddComponent<AudioListener>();
            go.tag = "MainCamera";
        }
        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        return cam;
    }

    static Transform Group(string name) => new GameObject(name).transform;

    // Volumes balance the ElevenLabs effects (all levelled to the same peak): frequent sounds sit lower.
    // A second take named "<file> 2" is picked up automatically and played at random for variety.
    static readonly (Sfx id, string file, float vol)[] SoundTable =
    {
        (Sfx.BlasterShot, "Blaster Shot", 0.25f), (Sfx.CannonShot, "Cannon Shot", 0.4f),
        (Sfx.EnemyShot, "Enemy Shot", 0.3f), (Sfx.Hit, "Hit", 0.5f), (Sfx.ExplosionSmall, "Explosion Small", 0.55f),
        (Sfx.ExplosionLarge, "Explosion Large", 0.85f), (Sfx.CrystalPickup, "Crystal Pickup", 0.45f),
        (Sfx.PickupChime, "Pickup Chime", 0.55f), (Sfx.AbilityActivate, "Ability Activate", 0.6f),
        (Sfx.ShieldUp, "Shield Up", 0.6f), (Sfx.Boost, "Boost", 0.45f), (Sfx.MeteorHit, "Meteor Hit", 0.45f),
        (Sfx.CountdownBeep, "Countdown Beep", 0.6f), (Sfx.Go, "Go", 0.75f), (Sfx.UiClick, "UI Click", 0.45f),
        (Sfx.ShutterMove, "Shutter Move", 0.7f), (Sfx.ShutterSlam, "Shutter Slam", 0.8f),
        (Sfx.Warning, "Warning", 0.75f), (Sfx.VictorySting, "Victory Sting", 0.8f),
        (Sfx.WaveStart, "Wave Start", 0.6f), (Sfx.GameOver, "Game Over", 0.8f), (Sfx.RoundWin, "Round Win", 0.75f),
        (Sfx.TypeTick, "Type Tick", 0.3f), (Sfx.UiHover, "UI Hover", 0.35f),
    };

    static bool IsSting(Sfx id) =>
        id == Sfx.VictorySting || id == Sfx.WaveStart || id == Sfx.GameOver || id == Sfx.RoundWin;

    static AudioClip Clip(string folder, string name) =>
        AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + folder + "/" + name + ".wav");

    static void Managers(Transform managers, string ambience, params (string prefab, int count)[] prewarm)
    {
        var audioGo = new GameObject("Audio Manager");
        audioGo.transform.SetParent(managers, false);
        var am = audioGo.AddComponent<AudioManager>();
        var so = new SerializedObject(am);
        SerializedProperty sounds = so.FindProperty("sounds");
        sounds.arraySize = SoundTable.Length;
        for (int i = 0; i < SoundTable.Length; i++)
        {
            SerializedProperty e = sounds.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("id").intValue = (int)SoundTable[i].id;
            SerializedProperty clips = e.FindPropertyRelative("clips");
            AudioClip variant = Clip("SFX", SoundTable[i].file + " 2");
            clips.arraySize = variant != null ? 2 : 1;
            clips.GetArrayElementAtIndex(0).objectReferenceValue = Clip("SFX", SoundTable[i].file);
            if (variant != null) clips.GetArrayElementAtIndex(1).objectReferenceValue = variant;
            e.FindPropertyRelative("volume").floatValue = SoundTable[i].vol;
            e.FindPropertyRelative("pitchVariation").floatValue =
                SoundTable[i].id == Sfx.CountdownBeep || SoundTable[i].id == Sfx.Go || IsSting(SoundTable[i].id) ? 0f : 0.06f;
            e.FindPropertyRelative("minInterval").floatValue = 0.04f;
        }
        // Volumes balance the tracks: the story bed sits low under the typing clicks.
        var musicList = new[] { (Music.Menu, "Menu Theme", 0.5f), (Music.Run, "Run Theme", 0.42f),
                                (Music.Boss, "Boss Theme", 0.45f), (Music.Duel, "Duel Theme", 0.42f),
                                (Music.Story, "Story Theme", 0.35f) };
        SerializedProperty music = so.FindProperty("music");
        music.arraySize = musicList.Length;
        for (int i = 0; i < musicList.Length; i++)
        {
            SerializedProperty e = music.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("id").intValue = (int)musicList[i].Item1;
            e.FindPropertyRelative("clip").objectReferenceValue = Clip("Music", musicList[i].Item2);
            e.FindPropertyRelative("volume").floatValue = musicList[i].Item3;
        }
        if (ambience != null) so.FindProperty("ambienceLoop").objectReferenceValue = Clip("Ambience", ambience);
        so.ApplyModifiedPropertiesWithoutUndo();

        var poolGo = new GameObject("Object Pool");
        poolGo.transform.SetParent(managers, false);
        var pool = poolGo.AddComponent<ObjectPool>();
        so = new SerializedObject(pool);
        SerializedProperty list = so.FindProperty("prewarm");
        list.arraySize = prewarm.Length;
        for (int i = 0; i < prewarm.Length; i++)
        {
            list.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue = P(prewarm[i].prefab);
            list.GetArrayElementAtIndex(i).FindPropertyRelative("count").intValue = prewarm[i].count;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject Place(GameObject prefab, Transform parent, Vector3 pos, Vector3 euler, string name = null)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        if (name != null) go.name = name;
        return go;
    }

    // ------------------------------------------------------------ UI helpers
    static Sprite uiSprite;

    static Sprite UiSprite =>
        uiSprite != null ? uiSprite : uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

    static Canvas NewCanvas(string name, int order = 0)
    {
        var go = new GameObject(name, typeof(RectTransform));
        GameObject ui = GameObject.Find("UI") ?? new GameObject("UI");
        go.transform.SetParent(ui.transform, false);
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var s = go.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    static void NewEventSystem()
    {
        new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    /// <summary>anchor: (0,1) top-left, (0.5,0.5) centre, (1,0) bottom-right ... pos is offset from it.</summary>
    static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretch(Transform parent, string name, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 pos,
                                 Vector2 box, TextAlignmentOptions align, Color? color = null, bool bold = false)
    {
        RectTransform rt = Rect(parent, name, anchor, pos, box);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color ?? UiText;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    static Image Box(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        RectTransform rt = Rect(parent, name, anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = UiSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>A thin frame (four 2 px lines) around a panel or button. Lines, not the Outline
    /// effect, because Outline draws a full copy behind see-through panels and tints them.</summary>
    static void Edge(Graphic g, Color c)
    {
        Transform t = g.transform;
        void Line(string name, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            RectTransform rt = Stretch(t, name, min, max);
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
        }
        Line("Edge Top", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -2f), Vector2.zero);
        Line("Edge Bottom", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f));
        Line("Edge Left", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(2f, 0f));
        Line("Edge Right", new Vector2(1f, 0f), Vector2.one, new Vector2(-2f, 0f), Vector2.zero);
    }

    static Image Bar(Transform parent, string name, Color fill, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image back = Box(parent, name, UiBarBack, anchor, pos, size);
        RectTransform f = Stretch(back.transform, "Fill", Vector2.zero, Vector2.one);
        f.offsetMin = new Vector2(3, 3);
        f.offsetMax = new Vector2(-3, -3);
        var img = f.gameObject.AddComponent<Image>();
        img.sprite = UiSprite;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = (int)Image.OriginHorizontal.Left;
        img.fillAmount = 1f;
        img.color = fill;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>Panel button: the main menu's button (dark frame, cyan corner ticks; rose frame and pointer when selected).</summary>
    static Button Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction action,
                      bool leftText = true, float fontSize = 30) =>
        MenuBtn(parent, label, anchor, pos, size, action, leftText, fontSize);

    /// <summary>Orbitron without the rose glow (card titles, column headings).</summary>
    static void TitleFont(TMP_Text t)
    {
        if (fontTitle == null) return;
        t.font = fontTitle;
        t.fontSharedMaterial = fontTitle.material;
    }

    /// <summary>A centred title in the main menu's title frame: thin cyan lines with ticks, a cyan glow and rose
    /// accents above, the rose-glow Orbitron title, and a rose glow line below. pos is the frame's top centre.</summary>
    static TextMeshProUGUI TitleFrame(Transform parent, string text, Vector2 anchor, Vector2 pos, float width, float size = 72f)
    {
        RectTransform f = Rect(parent, text + " Title Frame", anchor, pos, new Vector2(width, 124f));
        f.pivot = new Vector2(0.5f, 1f);
        Vector2 tl = new Vector2(0f, 1f);
        Image Bit(string n, Color colr, float x, float y, float w, float h, Sprite spr = null)
        {
            Image im = Box(f, n, colr, tl, new Vector2(x, -y), new Vector2(w, h));
            if (spr != null) { im.sprite = spr; im.type = Image.Type.Simple; }
            return im;
        }
        float W = width;
        Bit("Frame Top", Hex("38BDF8", 0.35f), 0f, 0f, W, 2f);
        Bit("Frame Top Glow", Cyan, W * 0.4f, -3f, W * 0.37f, 8f, sprGlowLine);
        Bit("Frame Top Rose", Rose, W * 0.17f, -2f, 40f, 4f);
        Bit("Frame Top Tick L", Hex("38BDF8", 0.6f), 0f, 0f, 2f, 16f);
        Bit("Frame Top Tick R", Hex("38BDF8", 0.6f), W - 2f, 0f, 2f, 16f);
        var title = Label(f, "Title", text, size, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(W - 20f, 104f),
                          TextAlignmentOptions.Center, Hex("FDEFF7"), true);
        Tech(title, true);
        title.characterSpacing = 4f;
        Bit("Frame Bottom", Hex("38BDF8", 0.35f), 0f, 113f, W, 2f);
        Bit("Frame Bottom Rose", Rose, W * 0.29f, 109f, W * 0.31f, 10f, sprGlowLine);
        Bit("Frame Bottom Cyan L", Hex("38BDF8", 0.8f), W * 0.08f, 112f, 50f, 4f);
        Bit("Frame Bottom Cyan R", Hex("38BDF8", 0.8f), W * 0.67f, 112f, 40f, 4f);
        Bit("Frame Bottom Tick L", Hex("38BDF8", 0.6f), 0f, 99f, 2f, 16f);
        Bit("Frame Bottom Tick R", Hex("38BDF8", 0.6f), W - 2f, 99f, 2f, 16f);
        return title;
    }

    /// <summary>Pause / results panel: a full-screen dim with a centred full-height rail column, like the menu column.
    /// Returns the panel root (toggled on and off); col is the column to fill (children measured from its top).</summary>
    static GameObject RailColumn(Transform parent, string name, out Transform col)
    {
        RectTransform root = Stretch(parent, name, Vector2.zero, Vector2.one);
        var dim = root.gameObject.AddComponent<Image>();
        dim.color = Hex("07070C", 0.45f);
        dim.raycastTarget = true;
        Image column = Box(root, "Column", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 1080f));
        column.sprite = sprColRail;
        column.type = Image.Type.Simple;
        col = column.transform;
        return root.gameObject;
    }

    /// <summary>Full-screen panel (Shop, Controls): the menu rails down both screen edges over a dark fill.</summary>
    static GameObject WidePanel(Transform parent, string name)
    {
        RectTransform root = Stretch(parent, name, Vector2.zero, Vector2.one);
        var img = root.gameObject.AddComponent<Image>();
        img.sprite = sprWideRail;
        img.type = Image.Type.Simple;
        img.raycastTarget = true;
        return root.gameObject;
    }

    /// <summary>Card with the menu button's frame (thin cyan edge, corner ticks): Shop upgrades and HUD panels.</summary>
    static Image Card(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image r = Box(parent, name, Color.white, anchor, pos, size);
        r.sprite = sprCard;
        r.type = Image.Type.Sliced;
        return r;
    }

    static GameObject Panel(Transform parent, string name, Vector2 size, float alpha = 0.94f)
    {
        Image p = Box(parent, name, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        if (sprPanel != null)
        {
            p.sprite = sprPanel;
            p.type = Image.Type.Sliced;
        }
        else
        {
            p.color = Hex("0B0D1C", alpha);
            Edge(p, UiEdge);
        }
        p.raycastTarget = true;
        return p.gameObject;
    }

    /// <summary>Gives a label the tech font: Orbitron for titles and buttons, Rajdhani for small labels.</summary>
    static TMP_Text Tech(TMP_Text t, bool title)
    {
        TMP_FontAsset f = title ? fontTitle : fontLabel;
        if (f == null) return t;
        t.font = f;
        if (title && titleGlow != null) t.fontSharedMaterial = titleGlow;
        return t;
    }

    static Material titleGlow;

    /// <summary>A soft rose glow under the Orbitron title text.</summary>
    static void MakeTitleGlow()
    {
        if (fontTitle == null) return;
        string path = Root + "/Fonts/Orbitron Glow.mat";
        AssetDatabase.DeleteAsset(path);
        titleGlow = new Material(fontTitle.material) { name = "Orbitron Glow" };
        titleGlow.EnableKeyword("UNDERLAY_ON");
        titleGlow.SetColor("_UnderlayColor", new Color(0.96f, 0.45f, 0.71f, 0.55f));
        titleGlow.SetFloat("_UnderlaySoftness", 0.7f);
        titleGlow.SetFloat("_UnderlayDilate", 0.4f);
        AssetDatabase.CreateAsset(titleGlow, path);
    }

    /// <summary>Main Menu button: dark frame with cyan corner ticks; rose frame, bright label and a
    /// pointer (line + glowing dot) on the left while selected or hovered (MenuButtonFX).</summary>
    static Button MenuBtn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction action,
                          bool pointer = true, float fontSize = 34)
    {
        RectTransform rt = Rect(parent, label + " Button", anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprButton;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        var b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = img;
        var t = Label(rt, "Label", label.ToUpper(), fontSize, pointer ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f),
                      pointer ? new Vector2(30f, 0f) : Vector2.zero, size - new Vector2(40f, 0f),
                      pointer ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, UiText, false);
        Tech(t, false);
        if (t.font == fontLabel && fontTitle != null) t.font = fontTitle;
        t.characterSpacing = 3f;
        t.fontStyle = FontStyles.Bold;
        GameObject ptr = null;
        if (pointer)
        {
            RectTransform pr = Rect(rt, "Pointer", new Vector2(0f, 0.5f), new Vector2(-4f, 0f), new Vector2(54f, 6f));
            pr.pivot = new Vector2(1f, 0.5f);
            var line = pr.gameObject.AddComponent<Image>();
            line.sprite = sprGlowLine;
            line.color = Rose;
            line.raycastTarget = false;
            Image dot = Box(pr, "Dot", Rose, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(20f, 20f));
            dot.sprite = sprDot;
            dot.type = Image.Type.Simple;
            dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ptr = pr.gameObject;
        }
        var fx = rt.gameObject.AddComponent<MenuButtonFX>();
        Set(fx, "frame", img);
        Set(fx, "normalSprite", sprButton);
        Set(fx, "selectedSprite", sprButtonSel);
        Set(fx, "label", t);
        Set(fx, "pointer", ptr);
        if (action != null) UnityEventTools.AddPersistentListener(b.onClick, action);
        return b;
    }

    static void Flames(Transform model, string flamePrefab)
    {
        foreach (Transform t in model.GetComponentsInChildren<Transform>())
        {
            if (!t.name.EndsWith("Flame")) continue;
            var f = (GameObject)PrefabUtility.InstantiatePrefab(P(flamePrefab));
            f.transform.SetParent(t, false);
        }
    }

    // ------------------------------------------------------------ MAIN MENU
    static string BuildMainMenu()
    {
        Scene s = NewScene();
        SetupLighting(0.002f);
        Transform managers = Group("Managers");
        Managers(managers, null);

        // The player ship, large on the right of the panel, seen from above with its nose toward the
        // lower left (like the menu reference), swaying gently and hovering.
        Transform env = Group("Environment");
        var tilt = new GameObject("Menu Ship").transform;
        tilt.SetParent(env, false);
        tilt.localPosition = new Vector3(4.3f, -0.15f, 1.0f);
        tilt.localRotation = Quaternion.LookRotation(new Vector3(-0.8f, -0.35f, -0.5f), new Vector3(0.15f, 0.75f, -0.65f));
        tilt.localScale = Vector3.one * 1.5f;
        var spin = new GameObject("Turntable").transform;
        spin.SetParent(tilt, false);
        GameObject ship = AddModel(spin, "Ships", "Player Ship", "Player Ship");
        Flames(ship.transform, "Engine Flame");
        var rot = spin.gameObject.AddComponent<Rotator>();
        Set(rot, "degreesPerSecond", Vector3.zero);
        Set(rot, "swayDegrees", 5f);
        Set(rot, "swaySpeed", 0.45f);
        Set(rot, "bobHeight", 0.12f);
        Set(rot, "bobSpeed", 1.1f);

        var key = new GameObject("Ship Key Light").AddComponent<Light>();
        key.transform.SetParent(env, false);
        key.transform.position = new Vector3(2f, 5f, -5f);
        key.color = Hex("E8E4FF");
        key.range = 18f;
        key.intensity = 7f;
        var pinkRim = new GameObject("Ship Rim Light").AddComponent<Light>();
        pinkRim.transform.SetParent(env, false);
        pinkRim.transform.position = new Vector3(8f, 3.5f, 4f);
        pinkRim.color = Rose;
        pinkRim.range = 16f;
        pinkRim.intensity = 6f;

        // A crystal meteor drifting slowly in the background, behind the ship (upper right).
        GameObject meteor = Place(P("Crystal Rock"), env, new Vector3(15f, 5.6f, 10f), new Vector3(20f, -35f, 15f), "Background Crystal Meteor");
        meteor.transform.localScale = Vector3.one * 0.2f;
        // Menu scenery only: no course movement (it would fly off), no contact damage, no collider.
        Object.DestroyImmediate(meteor.GetComponent<CourseMover>());
        Object.DestroyImmediate(meteor.GetComponent<DamageOnContact>());
        foreach (Collider col0 in meteor.GetComponentsInChildren<Collider>()) col0.enabled = false;
        Set(meteor.GetComponent<Rotator>(), "degreesPerSecond", new Vector3(3f, 8f, 2f));

        Camera cam = NewCamera("Main Camera", new Vector3(0f, 0.6f, -9f), new Vector3(1.6f, 0.2f, 0f));
        cam.fieldOfView = 55f;
        NewEventSystem();

        Canvas canvas = NewCanvas("Menu Canvas");
        var menu = canvas.gameObject.AddComponent<MenuController>();
        Transform c = canvas.transform;
        Vector2 tl = new Vector2(0f, 1f), top = new Vector2(0.5f, 1f), mid = new Vector2(0.5f, 0.5f);

        // Faint grid over the left side of the screen, shooting-star streaks on the right.
        Image grid = Box(c, "Grid", Hex("38BDF8", 0.3f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1000f, 1080f));
        grid.sprite = sprGrid;
        grid.type = Image.Type.Tiled;
        RectTransform streakBox = Rect(c, "Streaks", mid, Vector2.zero, new Vector2(10f, 10f));
        var streaks = new List<Object>();
        for (int i = 0; i < 6; i++)
        {
            Image st = Box(streakBox, "Streak " + (i + 1), Color.white, mid, Vector2.zero, new Vector2(160f, 4f));
            st.sprite = sprStreak;
            st.type = Image.Type.Simple;
            st.rectTransform.pivot = new Vector2(1f, 0.5f);
            streaks.Add(st.rectTransform);
        }
        Set(streakBox.gameObject.AddComponent<MenuStreaks>(), "streaks", streaks);

        // The full-height menu column (Menu Rail sprite: stepped rails off the top and bottom of the screen).
        // Child positions below are measured from the column's top-left (screen x = 40).
        Image column = Box(c, "Menu Column", Color.white, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(720f, 1080f));
        column.sprite = sprRail;
        column.type = Image.Type.Simple;
        column.raycastTarget = true;
        Transform col = column.transform;
        Image Bit(string name, Color colr, float x, float y, float w, float h, Sprite spr = null)
        {
            Image im = Box(col, name, colr, tl, new Vector2(x, -y), new Vector2(w, h));
            if (spr != null) { im.sprite = spr; im.type = Image.Type.Simple; }
            return im;
        }
        // Ruler ticks just outside the left rail.
        for (int i = 0; i < 24; i++)
            Bit("Edge Tick " + (i + 1), Hex("38BDF8", i % 4 == 0 ? 0.65f : 0.3f), i % 4 == 0 ? 8f : 18f, 360f + i * 21f, i % 4 == 0 ? 26f : 16f, 2f);
        Bit("Edge Rule", Hex("38BDF8", 0.25f), 34f, 360f, 1f, 485f);
        // Small status lights near the top of the right rail.
        for (int i = 0; i < 4; i++) Bit("Rail Light " + (i + 1), Hex("38BDF8", 0.55f - i * 0.1f), 560f + i * 14f, 70f, 6f, 6f);

        // Title framed by accent bars above and below, left-aligned like the reference.
        Bit("Title Frame Top", Hex("38BDF8", 0.35f), 110f, 180f, 480f, 2f);
        Bit("Title Frame Top Glow", Cyan, 300f, 177f, 180f, 8f, sprGlowLine);
        Bit("Title Frame Top Rose", Rose, 190f, 178f, 40f, 4f);
        Bit("Title Frame Top Tick L", Hex("38BDF8", 0.6f), 110f, 180f, 2f, 16f);
        Bit("Title Frame Top Tick R", Hex("38BDF8", 0.6f), 588f, 180f, 2f, 16f);
        var title = Label(col, "Title", GameInfo.Title, 80, tl, new Vector2(112f, -182f), new Vector2(560f, 108f),
                          TextAlignmentOptions.Left, Hex("FDEFF7"), true);
        Tech(title, true);
        title.characterSpacing = 4f;
        Bit("Title Frame Bottom", Hex("38BDF8", 0.35f), 110f, 293f, 480f, 2f);
        Bit("Title Frame Bottom Rose", Rose, 250f, 289f, 150f, 10f, sprGlowLine);
        Bit("Title Frame Bottom Cyan L", Hex("38BDF8", 0.8f), 150f, 292f, 50f, 4f);
        Bit("Title Frame Bottom Cyan R", Hex("38BDF8", 0.8f), 430f, 292f, 40f, 4f);
        Bit("Title Frame Bottom Tick L", Hex("38BDF8", 0.6f), 110f, 279f, 2f, 16f);
        Bit("Title Frame Bottom Tick R", Hex("38BDF8", 0.6f), 588f, 279f, 2f, 16f);

        // Buttons (482 x 74, about 100 px apart, starting 392 px from the top).
        RectTransform main = Rect(col, "Main Panel", tl, new Vector2(114f, -392f), new Vector2(482f, 500f));
        Button first = MenuBtn(main, "Start", top, new Vector2(0f, 0f), new Vector2(482f, 74f), menu.PlayEndless);
        MenuBtn(main, "Multiplayer", top, new Vector2(0f, -99.5f), new Vector2(482f, 74f), menu.PlayVersus);
        MenuBtn(main, "Shop", top, new Vector2(0f, -199f), new Vector2(482f, 74f), menu.ShowShop);
        MenuBtn(main, "Controls", top, new Vector2(0f, -298.5f), new Vector2(482f, 74f), menu.ShowControls);
        MenuBtn(main, "Quit", top, new Vector2(0f, -398f), new Vector2(482f, 74f), menu.Quit);

        TextMeshProUGUI best = Label(col, "Best Score", "BEST 0", 22, tl, new Vector2(114f, -982f),
                                     new Vector2(300f, 28f), TextAlignmentOptions.Left, UiQuiet);
        Tech(best, false);
        TextMeshProUGUI bank = Label(col, "Crystal Bank", "0", 22, tl, new Vector2(114f, -1010f),
                                     new Vector2(300f, 28f), TextAlignmentOptions.Left, Cyan, true);
        Tech(bank, false);

        // Copyright line, bottom right of the menu.
        TextMeshProUGUI copyright = Label(c, "Copyright", GameInfo.Copyright, 18, new Vector2(1f, 0f), new Vector2(-110f, 28f),
                                          new Vector2(520f, 26f), TextAlignmentOptions.Right, UiQuiet);
        Tech(copyright, false);

        // Shop: full screen in the menu's style (rails down both edges, framed title, one card per upgrade).
        GameObject shopPanel = WidePanel(c, "Shop Panel");
        var shop = shopPanel.AddComponent<UpgradeShop>();
        Transform h = shopPanel.transform;
        TitleFrame(h, "SHOP", top, new Vector2(0f, -120f), 520f);
        Tech(Label(h, "Hint", "Spend the crystals you collect. Upgrades last forever.", 28, top, new Vector2(0f, -268f),
                   new Vector2(1300f, 40f), TextAlignmentOptions.Center, UiQuiet), false);
        var rows = new (UpgradeType type, string label, string detail, int[] prices, UnityAction buy)[]
        {
            (UpgradeType.Hull, "Health Plating", "+20 health per level", new[] { 50, 100, 200 }, shop.BuyHull),
            (UpgradeType.Weapon, "Weapon Core", "start every run with a faster fire rate", new[] { 60, 120, 240 }, shop.BuyWeapon),
            (UpgradeType.PowerUpTime, "Power Cells", "shields, lasers and power shots last 25% longer per level", new[] { 40, 80, 160 },
             shop.BuyPowerUpTime),
        };
        var so = new SerializedObject(shop);
        SerializedProperty rowProp = so.FindProperty("rows");
        rowProp.arraySize = rows.Length;
        Button shopFirst = null;
        for (int i = 0; i < rows.Length; i++)
        {
            Transform card = Card(h, rows[i].label + " Card", top, new Vector2((i - 1) * 560f, -330f), new Vector2(500f, 450f)).transform;
            var name = Label(card, "Name", rows[i].label.ToUpper(), 30, top, new Vector2(0f, -34f), new Vector2(460f, 40f),
                             TextAlignmentOptions.Center, UiText, true);
            TitleFont(name);
            name.characterSpacing = 3f;
            Tech(Label(card, "Detail", rows[i].detail, 25, top, new Vector2(0f, -86f), new Vector2(430f, 66f),
                       TextAlignmentOptions.Top, UiQuiet), false);
            TextMeshProUGUI lvl = Label(card, "Level", "LEVEL 0 / 3", 24, top, new Vector2(0f, -174f), new Vector2(300f, 32f),
                                        TextAlignmentOptions.Center, Cyan, true);
            Tech(lvl, false);
            var pips = new List<Image>();
            for (int k = 0; k < 3; k++)
            {
                Image pip = Box(card, "Level Pip " + (k + 1), UiBarBack, top, new Vector2((k - 1) * 40f, -216f), new Vector2(20f, 20f));
                pip.sprite = sprRoundPip;
                pip.type = Image.Type.Simple;
                pips.Add(pip);
            }
            Image gem = Box(card, "Crystal Icon", Cyan, top, new Vector2(-64f, -278f), new Vector2(20f, 20f));
            gem.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            gem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            TextMeshProUGUI price = Label(card, "Price", "50", 42, top, new Vector2(46f, -252f), new Vector2(140f, 52f),
                                          TextAlignmentOptions.Left, Cyan, true);
            Tech(price, false);
            Button buy = MenuBtn(card, "Buy", top, new Vector2(0f, -344f), new Vector2(300f, 72f), rows[i].buy, false, 28);
            buy.name = "Buy " + rows[i].type;
            if (shopFirst == null) shopFirst = buy;
            SerializedProperty r = rowProp.GetArrayElementAtIndex(i);
            r.FindPropertyRelative("type").intValue = (int)rows[i].type;
            r.FindPropertyRelative("levelText").objectReferenceValue = lvl;
            r.FindPropertyRelative("priceText").objectReferenceValue = price;
            r.FindPropertyRelative("buyButton").objectReferenceValue = buy;
            SerializedProperty pipProp = r.FindPropertyRelative("levelPips");
            pipProp.arraySize = pips.Count;
            for (int k = 0; k < pips.Count; k++) pipProp.GetArrayElementAtIndex(k).objectReferenceValue = pips[k];
            SerializedProperty pr = r.FindPropertyRelative("prices");
            pr.arraySize = 3;
            for (int k = 0; k < 3; k++) pr.GetArrayElementAtIndex(k).intValue = rows[i].prices[k];
        }
        var shopMsg = Label(h, "Message", "", 28, new Vector2(0.5f, 0f), new Vector2(0f, 176f), new Vector2(900f, 40f),
                            TextAlignmentOptions.Center, Rose, true);
        Tech(shopMsg, false);
        so.FindProperty("messageText").objectReferenceValue = shopMsg;
        var shopBank = Label(h, "Crystal Bank", "CRYSTALS 0", 26, Vector2.zero, new Vector2(130f, 74f), new Vector2(400f, 34f),
                             TextAlignmentOptions.Left, Cyan, true);
        Tech(shopBank, false);
        so.FindProperty("bankText").objectReferenceValue = shopBank;
        so.FindProperty("pipOnColor").colorValue = Cyan;
        so.ApplyModifiedPropertiesWithoutUndo();
        MenuBtn(h, "Back", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(320f, 74f), menu.ShowMain, false, 30);

        // Controls: full screen in the menu's style, one column per player, keys in small cyan-outlined caps.
        // Every binding below matches PlayerInputReader (keyboard and gamepad).
        GameObject controls = WidePanel(c, "Controls Panel");
        Transform k2 = controls.transform;
        TitleFrame(k2, "CONTROLS", top, new Vector2(0f, -120f), 640f);
        void Column(string name, float x, Color col, string title, (string keys, string desc)[] keyRows, string padTitle,
                    (string keys, string desc)[] padRows, string note)
        {
            RectTransform box = Rect(k2, name, top, new Vector2(x, -288f), new Vector2(540f, 640f));
            var head = Label(box, "Heading", title, 26, top, Vector2.zero, new Vector2(540f, 36f), TextAlignmentOptions.Center, col, true);
            TitleFont(head);
            head.characterSpacing = 3f;
            Box(box, "Heading Line", new Color(col.r, col.g, col.b, 0.6f), top, new Vector2(0f, -44f), new Vector2(540f, 2f));
            float y = -66f;
            void Row((string keys, string desc) e)
            {
                float w = Mathf.Clamp(26f + e.keys.Length * 12f, 48f, 128f);
                Image cap = Box(box, "Key " + e.keys, Color.white, new Vector2(0f, 1f), new Vector2(10f, y), new Vector2(w, 32f));
                cap.sprite = sprKeyCap;
                Tech(Label(cap.transform, "Key", e.keys, 20, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(w, 32f),
                           TextAlignmentOptions.Center, UiText, true), false);
                Tech(Label(box, "Does " + e.keys, e.desc, 25, new Vector2(0f, 1f), new Vector2(152f, y + 1f), new Vector2(386f, 34f),
                           TextAlignmentOptions.Left, UiText), false);
                y -= 36f;
            }
            foreach (var e in keyRows) Row(e);
            y -= 6f;
            Tech(Label(box, "Gamepad Title", padTitle, 21, new Vector2(0f, 1f), new Vector2(10f, y), new Vector2(520f, 28f),
                       TextAlignmentOptions.Left, new Color(col.r, col.g, col.b, 0.9f), true), false);
            y -= 34f;
            foreach (var e in padRows) Row(e);
            if (!string.IsNullOrEmpty(note))
                Tech(Label(box, "Note", note, 23, new Vector2(0f, 1f), new Vector2(10f, y - 12f), new Vector2(520f, 120f),
                           TextAlignmentOptions.TopLeft, UiQuiet), false);
        }
        Column("One Player", -590f, Cyan, "ONE PLAYER  (START)",
               new[] { ("W A S D", "fly up, down, left, right"), ("SPACE", "fire"), ("L SHIFT", "boost (fly faster)"),
                       ("P / ESC", "pause (or the top-right button)") },
               "GAMEPAD",
               new[] { ("L STICK", "fly"), ("RT", "fire"), ("A", "boost"), ("START", "pause") },
               "Collect crystals in open space. Shoot enemies to make them drop power-ups: Fire Rate, Spread, Shield, " +
               "Power Shot, Laser and Repair Kits.");
        Column("Player 1", 0f, P1Color, "PLAYER 1  (GREEN)",
               new[] { ("W / S", "fly forward / brake and reverse"), ("A / D", "turn left / right"), ("Q / E", "climb / dive"),
                       ("F", "fire"), ("G", "boost (dash that dodges shots)"), ("Z", "Homing Missiles (30 energy)"),
                       ("X", "Shield (60 energy)"), ("C", "Cluster Bomb (100 energy)") },
               "GAMEPAD  (second pad)",
               new[] { ("L STICK", "fly and turn"), ("RB / LB", "climb / dive"), ("RT", "fire"), ("A", "boost"),
                       ("X  Y  B", "missiles, shield, bomb") },
               null);
        Column("Player 2", 590f, P2Color, "PLAYER 2  (ORANGE)",
               new[] { ("I / K", "fly forward / brake and reverse"), ("J / L", "turn left / right"), ("U / O", "climb / dive"),
                       ("H", "fire"), (";", "boost (dash that dodges shots)"), ("B", "Homing Missiles (30 energy)"),
                       ("N", "Shield (60 energy)"), ("M", "Cluster Bomb (100 energy)") },
               "GAMEPAD  (first pad)",
               new[] { ("L STICK", "fly and turn"), ("RB / LB", "climb / dive"), ("RT", "fire"), ("A", "boost"),
                       ("X  Y  B", "missiles, shield, bomb") },
               null);
        Button controlsBack = MenuBtn(k2, "Back", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(320f, 74f), menu.ShowMain, false, 30);

        Set(menu, "mainPanel", column.gameObject);
        Set(menu, "mainFirstButton", first.gameObject);
        Set(menu, "shopPanel", shopPanel);
        Set(menu, "shopFirstButton", shopFirst.gameObject);
        Set(menu, "controlsPanel", controls);
        Set(menu, "controlsFirstButton", controlsBack.gameObject);
        Set(menu, "bestScoreText", best);
        Set(menu, "crystalBankText", bank);
        return SaveScene(s, "MainMenu");
    }

    // ------------------------------------------------------------ ENDLESS RUN
    static string BuildEndlessRun()
    {
        Scene s = NewScene();
        SetupLighting(0.0055f);
        Transform managers = Group("Managers");
        Managers(managers, "Engine Hum",
                 ("Blaster Shot", 60), ("Heavy Shot", 20), ("Enemy Shot", 40), ("Hit Spark", 20),
                 ("Explosion Small", 12), ("Explosion Large", 4), ("Pickup Burst", 10), ("Crystal", 40),
                 ("Meteor Small", 10), ("Meteor Medium", 6), ("Meteor Large", 3), ("Enemy Drone", 15),
                 ("Enemy Fighter", 4), ("Enemy Kamikaze", 3), ("Enemy Gunship", 2), ("Crystal Rock", 12),
                 ("Space Rock", 30));

        GameObject player = Place(P("Player"), null, Vector3.zero, Vector3.zero, "Player");

        Camera cam = NewCamera("Main Camera", new Vector3(0f, 3.6f, -13f), new Vector3(0f, 0f, 30f));
        var follow = cam.gameObject.AddComponent<CameraFollow>();
        Set(follow, "target", player.transform);
        AddAtmosphere(true, cam.transform);

        var wavesGo = new GameObject("Wave Director");
        wavesGo.transform.SetParent(managers, false);
        var waves = wavesGo.AddComponent<WaveDirector>();
        Set(waves, "player", player.GetComponent<EndlessShipController>());
        Set(waves, "dronePrefab", P("Enemy Drone"));
        Set(waves, "fighterPrefab", P("Enemy Fighter"));
        Set(waves, "kamikazePrefab", P("Enemy Kamikaze"));
        Set(waves, "gunshipPrefab", P("Enemy Gunship"));
        Set(waves, "bossPrefab", P("Enemy Boss"));
        Set(waves, "wreckedCruiserPrefab", P("Wrecked Cruiser"));
        Set(waves, "brokenGatePrefab", P("Broken Gate"));
        Set(waves, "oldMinePrefab", P("Old Mine"));
        Set(waves, "defenseWallPrefab", P("Defense Wall"));
        Set(waves, "debrisFieldPrefab", P("Debris Field"));
        Set(waves, "meteorSmallPrefab", P("Meteor Small"));
        Set(waves, "meteorMediumPrefab", P("Meteor Medium"));
        Set(waves, "meteorLargePrefab", P("Meteor Large"));
        Set(waves, "crystalPrefab", P("Crystal"));
        Set(waves, "crystalClusterPrefab", P("Crystal Cluster"));
        Set(waves, "rewardPowerUps", new Object[] { P("Power Fire Rate"), P("Power Spread"), P("Power Shield"),
                                                    P("Power Shot"), P("Power Laser"), P("Repair Kit") });
        Set(waves, "healthKitPrefab", P("Repair Kit"));
        Set(waves, "scatteredPickups", new Object[] { P("Power Fire Rate"), P("Power Spread"), P("Power Shield"),
                                                      P("Power Shot"), P("Power Laser"), P("Repair Kit"), P("Repair Kit") });
        Set(waves, "crystalRockPrefab", P("Crystal Rock"));
        Set(waves, "spaceRockPrefabs", new Object[] { P("Space Rock") });

        NewEventSystem();
        EndlessHUD hud = BuildEndlessHud(player, waves, cam, out GameManagerButtons buttons);
        StoryIntro story = BuildStoryCanvas();

        var gmGo = new GameObject("Game Manager");
        gmGo.transform.SetParent(managers, false);
        var gm = gmGo.AddComponent<GameManager>();
        Set(gm, "player", player.GetComponent<EndlessShipController>());
        Set(gm, "playerInput", player.GetComponent<PlayerInputReader>());
        Set(gm, "playerHealth", player.GetComponent<Health>());
        Set(gm, "playerWeapon", player.GetComponent<WeaponSystem>());
        Set(gm, "playerEffects", player.GetComponent<AbilityEffects>());
        Set(gm, "playerExplosionPrefab", P("Explosion Large"));
        Set(gm, "waves", waves);
        Set(gm, "hud", hud);
        Set(gm, "cameraFollow", follow);
        Set(gm, "storyIntro", story);
        UnityEventTools.AddPersistentListener(buttons.resume.onClick, gm.Resume);
        UnityEventTools.AddPersistentListener(buttons.restart.onClick, gm.Restart);
        UnityEventTools.AddPersistentListener(buttons.pauseMenu.onClick, gm.GoToMenu);
        UnityEventTools.AddPersistentListener(buttons.again.onClick, gm.Restart);
        UnityEventTools.AddPersistentListener(buttons.resultsMenu.onClick, gm.GoToMenu);
        return SaveScene(s, "EndlessRun");
    }

    struct GameManagerButtons
    {
        public Button resume, restart, pauseMenu, again, resultsMenu;
    }

    static List<Object> Pips(Transform parent, string name, int count, Vector2 anchor, Vector2 start, float step, Vector2 size)
    {
        var list = new List<Object>();
        for (int i = 0; i < count; i++)
            list.Add(Box(parent, name + " " + (i + 1), UiBarBack, anchor, start + new Vector2(step * i, 0f), size));
        return list;
    }

    static EndlessHUD BuildEndlessHud(GameObject player, WaveDirector waves, Camera cam, out GameManagerButtons buttons)
    {
        Canvas canvas = NewCanvas("HUD Canvas");
        Transform c = canvas.transform;
        var hud = canvas.gameObject.AddComponent<EndlessHUD>();
        Set(hud, "playerHealth", player.GetComponent<Health>());
        Set(hud, "playerWeapon", player.GetComponent<WeaponSystem>());
        Set(hud, "playerEffects", player.GetComponent<AbilityEffects>());
        Set(hud, "waves", waves);
        Set(hud, "worldCamera", cam);

        Vector2 tl = new Vector2(0, 1), tr = new Vector2(1, 1), bl = new Vector2(0, 0);
        Vector2 top = new Vector2(0.5f, 1), mid = new Vector2(0.5f, 0.5f);

        // Damage edge flash (under everything else).
        var flashRt = Stretch(c, "Damage Flash", Vector2.zero, Vector2.one);
        var flash = flashRt.gameObject.AddComponent<Image>();
        flash.color = new Color(1f, 0.2f, 0.4f, 0f);
        flash.raycastTarget = false;
        Set(hud, "damageFlash", flash);

        // Thin cyan rails round the screen with rose corner brackets (the menu's rails, very faint).
        foreach (var (n, min, max, oMin, oMax) in new[]
                 {
                     ("Frame Top", new Vector2(0f, 1f), Vector2.one, new Vector2(22f, -22f), new Vector2(-22f, -20f)),
                     ("Frame Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(22f, 20f), new Vector2(-22f, 22f)),
                     ("Frame Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(20f, 22f), new Vector2(22f, -22f)),
                     ("Frame Right", new Vector2(1f, 0f), Vector2.one, new Vector2(-22f, 22f), new Vector2(-20f, -22f)),
                 })
        {
            RectTransform line = Stretch(c, n, min, max);
            line.offsetMin = oMin;
            line.offsetMax = oMax;
            var li = line.gameObject.AddComponent<Image>();
            li.color = Hex("38BDF8", 0.22f);
            li.raycastTarget = false;
        }
        foreach (var (corner, sx, sy) in new[] { (tl, 1f, -1f), (tr, -1f, -1f), (bl, 1f, 1f), (new Vector2(1f, 0f), -1f, 1f) })
        {
            Box(c, "Bracket H", Rose, corner, new Vector2(sx * 16f, sy * 16f), new Vector2(46f, 3f));
            Box(c, "Bracket V", Rose, corner, new Vector2(sx * 16f, sy * 16f), new Vector2(3f, 46f));
        }

        // Top left: HEALTH in 10 slanted segments and SHIELD as five blocks that empty as it runs out.
        Transform p = Card(c, "Status Panel", tl, new Vector2(44f, -44f), new Vector2(486f, 112f)).transform;
        Tech(Label(p, "Health Label", "HEALTH", 22, tl, new Vector2(20f, -18f), new Vector2(110f, 30f), TextAlignmentOptions.Left, UiText, true), false);
        var segs = new List<Object>();
        for (int i = 0; i < 10; i++)
        {
            Image seg = Box(p, "Health Segment " + (i + 1), Cyan, tl, new Vector2(128f + i * 34f, -22f), new Vector2(32f, 22f));
            seg.sprite = sprSlant;
            seg.type = Image.Type.Simple;
            segs.Add(seg);
        }
        Set(hud, "healthSegments", segs);
        Tech(Label(p, "Shield Label", "SHIELD", 22, tl, new Vector2(20f, -66f), new Vector2(110f, 30f), TextAlignmentOptions.Left, UiText, true), false);
        Image shieldBack = Box(p, "Shield Blocks", Hex("2E3162", 0.9f), tl, new Vector2(130f, -72f), new Vector2(250f, 20f));
        shieldBack.sprite = sprShieldBlocks;
        shieldBack.type = Image.Type.Simple;
        RectTransform sf = Stretch(shieldBack.transform, "Fill", Vector2.zero, Vector2.one);
        var shieldFill = sf.gameObject.AddComponent<Image>();
        shieldFill.sprite = sprShieldBlocks;
        shieldFill.type = Image.Type.Filled;
        shieldFill.fillMethod = Image.FillMethod.Horizontal;
        shieldFill.fillAmount = 0f;
        shieldFill.raycastTarget = false;
        Set(hud, "shieldFill", shieldFill);
        Set(hud, "shieldText", Tech(Label(p, "Shield State", "OFF", 22, tl, new Vector2(394f, -66f), new Vector2(80f, 30f),
                                          TextAlignmentOptions.Left, UiQuiet, true), false));
        Set(hud, "healthColor", Cyan);
        Set(hud, "healthStartColor", Hex("2E9BDB"));
        Set(hud, "pipColor", Cyan);
        Set(hud, "shieldOnColor", Hex("7FE9FF"));

        // Top centre: wave number and banner.
        Set(hud, "waveText", Label(c, "Wave", "", 28, top, new Vector2(0f, -30f), new Vector2(400f, 40f),
                                   TextAlignmentOptions.Center, UiQuiet, true));
        Set(hud, "bannerText", Label(c, "Wave Banner", "", 52, top, new Vector2(0f, -150f), new Vector2(1200f, 70f),
                                     TextAlignmentOptions.Center, Lavender, true));

        // Top right: crystals and the pause button.
        Transform cp = Card(c, "Crystal Panel", tr, new Vector2(-124f, -44f), new Vector2(290f, 64f)).transform;
        Tech(Label(cp, "Crystals Label", "CRYSTALS", 22, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(130f, 40f),
                   TextAlignmentOptions.Left, UiQuiet, true), false);
        Image gem = Box(cp, "Crystal Icon", Cyan, new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(16f, 16f));
        gem.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        gem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Set(hud, "crystalsText", Tech(Label(cp, "Crystals", "0", 32, new Vector2(1f, 0.5f), new Vector2(-46f, 0f),
                                            new Vector2(110f, 44f), TextAlignmentOptions.Right, Cyan, true), false));
        Button pauseBtn = MenuBtn(c, "Pause", tr, new Vector2(-44f, -44f), new Vector2(64f, 64f), hud.PauseButton, false, 20);
        pauseBtn.GetComponentInChildren<TextMeshProUGUI>().text = "";
        Box(pauseBtn.transform, "Bar Left", UiText, mid, new Vector2(-7f, 0f), new Vector2(7f, 26f)).rectTransform.pivot = mid;
        Box(pauseBtn.transform, "Bar Right", UiText, mid, new Vector2(7f, 0f), new Vector2(7f, 26f)).rectTransform.pivot = mid;

        // Bottom left: weapon name (rose), round level pips and the power-up timer.
        Transform w = Card(c, "Weapon Panel", bl, new Vector2(44f, 44f), new Vector2(560f, 112f)).transform;
        Tech(Label(w, "Weapon Label", "WEAPON", 19, tl, new Vector2(20f, -12f), new Vector2(200f, 24f), TextAlignmentOptions.Left, UiQuiet, true), false);
        TextMeshProUGUI weaponName = Label(w, "Weapon Name", "BLASTER", 32, tl, new Vector2(20f, -34f), new Vector2(330f, 42f),
                                           TextAlignmentOptions.Left, Rose, true);
        weaponName.textWrappingMode = TextWrappingModes.NoWrap;   // "SPREAD BLASTER" stays on one line
        weaponName.enableAutoSizing = true;
        weaponName.fontSizeMin = 22f;
        weaponName.fontSizeMax = 32f;
        TitleFont(weaponName);
        Set(hud, "weaponText", weaponName);
        List<Object> Dots(string n, int count, float x0)
        {
            var list = new List<Object>();
            for (int i = 0; i < count; i++)
            {
                Image d = Box(w, n + " " + (i + 1), UiBarBack, bl, new Vector2(x0 + i * 24f, 16f), new Vector2(15f, 15f));
                d.sprite = sprRoundPip;
                d.type = Image.Type.Simple;
                list.Add(d);
            }
            return list;
        }
        Tech(Label(w, "Rate Label", "RATE", 19, bl, new Vector2(20f, 11f), new Vector2(60f, 24f), TextAlignmentOptions.Left, UiQuiet, true), false);
        Set(hud, "rateDots", Dots("Rate Level", 3, 80f));
        Tech(Label(w, "Spread Label", "SPREAD", 19, bl, new Vector2(170f, 11f), new Vector2(80f, 24f), TextAlignmentOptions.Left, UiQuiet, true), false);
        Set(hud, "spreadDots", Dots("Spread Level", 2, 254f));
        // Drawn ammunition icon on the right (blaster bolt, spread, power shot or twin laser), timer under it.
        Image ammo = Box(w, "Ammo Icon", Hex("7FD3FF"), new Vector2(1f, 1f), new Vector2(-24f, -12f), new Vector2(112f, 70f));
        ammo.sprite = sprAmmoBlaster;
        ammo.type = Image.Type.Simple;
        ammo.preserveAspect = true;
        Set(hud, "weaponIcon", ammo);
        Set(hud, "blasterIcon", sprAmmoBlaster);
        Set(hud, "spreadIcon", sprAmmoSpread);
        Set(hud, "powerShotIcon", sprAmmoPower);
        Set(hud, "laserIcon", sprAmmoLaser);
        Image timer = Bar(w, "Power Timer", Rose, new Vector2(1f, 0f), new Vector2(-24f, 14f), new Vector2(112f, 10f));
        Set(hud, "powerTimerFill", timer);
        Set(hud, "powerTimerText", Tech(Label(w, "Power Timer Text", "", 22, new Vector2(1f, 0f), new Vector2(-142f, 8f),
                                              new Vector2(52f, 26f), TextAlignmentOptions.Right, Rose, true), false));

        // Crosshair: a dot and four short ticks, placed on the aim point every frame.
        RectTransform cross = Rect(c, "Crosshair", mid, Vector2.zero, new Vector2(64f, 64f));
        Color cc = Hex("38BDF8", 0.9f);
        Box(cross, "Dot", cc, mid, Vector2.zero, new Vector2(6f, 6f)).rectTransform.pivot = mid;
        foreach (var (n, pos, size) in new[]
                 {
                     ("Tick Up", new Vector2(0f, 19f), new Vector2(3f, 14f)), ("Tick Down", new Vector2(0f, -19f), new Vector2(3f, 14f)),
                     ("Tick Left", new Vector2(-19f, 0f), new Vector2(14f, 3f)), ("Tick Right", new Vector2(19f, 0f), new Vector2(14f, 3f)),
                 })
            Box(cross, n, cc, mid, pos, size).rectTransform.pivot = mid;
        Set(hud, "crosshair", cross);
        var pick = Label(cross, "Pickup Message", "", 24, mid, new Vector2(0f, -52f), new Vector2(400f, 34f),
                         TextAlignmentOptions.Center, Lavender, true);
        pick.rectTransform.pivot = mid;
        Set(hud, "pickupText", pick);

        // Centre text, boss bar, hint.
        Set(hud, "centerText", Label(c, "Center Text", "", 110, mid, new Vector2(0f, 160f), new Vector2(1600f, 150f),
                                     TextAlignmentOptions.Center, UiText, true));
        Image bossBack = Box(c, "Boss Bar", UiBarBack, top, new Vector2(0f, -100f), new Vector2(600f, 36f));
        Label(bossBack.transform, "Boss Label", GameInfo.BossName, 22, top, new Vector2(0f, 30f), new Vector2(500f, 30f),
              TextAlignmentOptions.Center, Hex("FF5A36"), true);
        Image bossFill = Bar(bossBack.transform, "Boss Health", Hex("FF5A36"), mid, Vector2.zero, new Vector2(584f, 22f));
        bossFill.transform.parent.GetComponent<RectTransform>().pivot = mid;
        Set(hud, "bossBar", bossBack.gameObject);
        Set(hud, "bossFill", bossFill);

        // Pause and results.
        // Pause and results: a centred rail column like the main menu's, over a dimmed game.
        GameObject pause = RailColumn(c, "Pause Panel", out Transform pc);
        TitleFrame(pc, "PAUSED", top, new Vector2(0f, -174f), 480f);
        buttons.resume = Btn(pc, "Resume", top, new Vector2(0f, -420f), new Vector2(440f, 74f), null);
        buttons.restart = Btn(pc, "Restart", top, new Vector2(0f, -520f), new Vector2(440f, 74f), null);
        buttons.pauseMenu = Btn(pc, "Main Menu", top, new Vector2(0f, -620f), new Vector2(440f, 74f), null);
        Set(hud, "pausePanel", pause);
        Set(hud, "pauseFirstButton", buttons.resume.gameObject);

        GameObject results = RailColumn(c, "Results Panel", out Transform r);
        TitleFrame(r, "SHIP LOST", top, new Vector2(0f, -174f), 500f, 64f);
        string[] rowsText = { "Wave reached", "Distance", "Score", "Crystals" };
        string[] fields = { "resultsWaveText", "resultsDistanceText", "resultsScoreText", "resultsCrystalsText" };
        for (int i = 0; i < rowsText.Length; i++)
        {
            Tech(Label(r, rowsText[i] + " Label", rowsText[i].ToUpper(), 28, tl, new Vector2(110f, -380f - i * 58f), new Vector2(260f, 48f),
                       TextAlignmentOptions.Left, UiQuiet), false);
            Set(hud, fields[i], Tech(Label(r, rowsText[i] + " Value", "0", 36, tr, new Vector2(-110f, -380f - i * 58f),
                                           new Vector2(220f, 48f), TextAlignmentOptions.Right, i == 3 ? Cyan : UiText, true), false));
        }
        Set(hud, "resultsBestText", Tech(Label(r, "Best", "BEST 0", 32, top, new Vector2(0f, -630f), new Vector2(480f, 50f),
                                               TextAlignmentOptions.Center, Rose, true), false));
        buttons.again = Btn(r, "Play Again", top, new Vector2(0f, -720f), new Vector2(440f, 74f), null);
        buttons.resultsMenu = Btn(r, "Main Menu", top, new Vector2(0f, -820f), new Vector2(440f, 74f), null);
        Set(hud, "resultsPanel", results);
        Set(hud, "resultsFirstButton", buttons.again.gameObject);
        return hud;
    }

    /// <summary>The story "transmission" screen, laid out like the reference frames.</summary>
    static StoryIntro BuildStoryCanvas()
    {
        Canvas canvas = NewCanvas("Story Canvas", 10);
        var story = canvas.gameObject.AddComponent<StoryIntro>();
        RectTransform panel = Stretch(canvas.transform, "Story Panel", Vector2.zero, Vector2.one);
        var back = panel.gameObject.AddComponent<Image>();
        back.color = Hex("07070C", 0.72f);
        var group = panel.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        Vector2 tl = new Vector2(0f, 1f), tr = new Vector2(1f, 1f), bl = new Vector2(0f, 0f), br = new Vector2(1f, 0f);
        Vector2 mid = new Vector2(0.5f, 0.5f), bottom = new Vector2(0.5f, 0f);
        Color frameCol = Hex("38BDF8", 0.55f), labelCol = Hex("38BDF8", 0.8f);

        // Corner details (the TRANSMISSION labels were removed in the UI redesign).
        var labels = new List<Object>();
        Box(panel, "Top Left Line", frameCol, tl, new Vector2(50f, -50f), new Vector2(36f, 2f));
        Box(panel, "Top Right Line", frameCol, tr, new Vector2(-50f, -50f), new Vector2(40f, 2f));
        Box(panel, "Top Right Drop", frameCol, tr, new Vector2(-50f, -50f), new Vector2(2f, 40f));

        var bars = new List<Object>();
        var rnd = new System.Random(7);
        void Wave(string name, Vector2 anchor, float startX, float dir, int count, float maxH)
        {
            for (int i = 0; i < count; i++)
            {
                float env = Mathf.Sin(Mathf.PI * (i + 0.5f) / count);
                float h = 6f + (float)rnd.NextDouble() * maxH * (0.4f + env * 0.6f);
                Image bar = Box(panel, name + " " + (i + 1), Hex("38BDF8", 0.6f), anchor, new Vector2(startX + dir * i * 7f, 70f), new Vector2(4f, h));
                bar.rectTransform.pivot = new Vector2(0.5f, 0f);
                bars.Add(bar.rectTransform);
            }
        }
        Wave("Wave Left", bl, 60f, 1f, 36, 34f);
        Wave("Wave Right", br, -60f, -1f, 36, 34f);
        Box(panel, "Bottom Left Rail", frameCol, bl, new Vector2(56f, 60f), new Vector2(580f, 2f));
        Box(panel, "Bottom Right Rail", frameCol, br, new Vector2(-56f, 60f), new Vector2(580f, 2f));
        var prompt = Label(panel, "Prompt", "[ <color=#38BDF8>SPACE</color> TO CONTINUE / SKIP ]", 34, bottom, new Vector2(0f, 46f),
                           new Vector2(900f, 50f), TextAlignmentOptions.Center, UiText, true);
        Tech(prompt, false);

        // Year in a glowing bracket with small wave ticks on both sides.
        RectTransform yearBox = Rect(panel, "Year", mid, new Vector2(0f, 300f), new Vector2(10f, 10f));
        yearBox.pivot = mid;
        var yearGroup = yearBox.gameObject.AddComponent<CanvasGroup>();
        var yearText = Label(yearBox, "Year Text", "YEAR 2390.", 52, mid, Vector2.zero, new Vector2(560f, 80f),
                             TextAlignmentOptions.Center, Color.white, true);
        yearText.rectTransform.pivot = mid;
        TitleFont(yearText);
        yearText.characterSpacing = 4f;
        Color bracket = Hex("38BDF8", 0.9f);
        foreach (float side in new[] { -1f, 1f })
        {
            string n = side < 0 ? "Left" : "Right";
            Box(yearBox, "Bracket " + n, bracket, mid, new Vector2(side * 284f, 0f), new Vector2(3f, 74f)).rectTransform.pivot = mid;
            Box(yearBox, "Bracket " + n + " Top", bracket, mid, new Vector2(side * 276f, 36f), new Vector2(16f, 3f)).rectTransform.pivot = mid;
            Box(yearBox, "Bracket " + n + " Bottom", bracket, mid, new Vector2(side * 276f, -36f), new Vector2(16f, 3f)).rectTransform.pivot = mid;
            for (int i = 0; i < 14; i++)
            {
                float env = 1f - i / 14f;
                float h = 6f + (float)rnd.NextDouble() * 26f * env;
                Image tick = Box(yearBox, "Year Wave " + n + " " + (i + 1), Hex("38BDF8", 0.6f * env + 0.15f), mid,
                                 new Vector2(side * (304f + i * 7f), 0f), new Vector2(3f, h));
                tick.rectTransform.pivot = mid;
                bars.Add(tick.rectTransform);
            }
        }

        // Lines: a template line and divider, cloned by StoryIntro as the story types out.
        RectTransform lines = Rect(panel, "Lines", mid, new Vector2(0f, 200f), new Vector2(10f, 10f));
        lines.pivot = mid;
        var lineTemplate = Label(lines, "Line Template", "", 40, mid, Vector2.zero, new Vector2(1760f, 60f),
                                 TextAlignmentOptions.Center, Hex("F0EEF8"));
        lineTemplate.rectTransform.pivot = mid;
        lineTemplate.textWrappingMode = TextWrappingModes.NoWrap;
        lineTemplate.fontSharedMaterial = StoryGlow(lineTemplate.font);
        Image divider = Box(lines, "Divider Template", Hex("8FB4C8", 0.5f), mid, Vector2.zero, new Vector2(340f, 6f));
        divider.sprite = sprGlowLine;
        divider.type = Image.Type.Simple;
        divider.rectTransform.pivot = mid;

        // Glowing cyan cursor block.
        Image cursor = Box(panel, "Cursor", Hex("38BDF8"), mid, Vector2.zero, new Vector2(16f, 42f));
        cursor.sprite = null;
        cursor.rectTransform.pivot = mid;
        Image cursorGlow = Box(cursor.transform, "Glow", Hex("38BDF8", 0.55f), mid, Vector2.zero, new Vector2(70f, 90f));
        cursorGlow.sprite = sprDot;
        cursorGlow.type = Image.Type.Simple;
        cursorGlow.rectTransform.pivot = mid;

        Set(story, "panel", panel.gameObject);
        Set(story, "group", group);
        Set(story, "yearGroup", yearGroup);
        Set(story, "yearText", yearText);
        Set(story, "lines", lines);
        Set(story, "lineTemplate", lineTemplate);
        Set(story, "dividerTemplate", divider.rectTransform);
        Set(story, "cursor", cursor.rectTransform);
        Set(story, "prompt", prompt);
        Set(story, "transmissionLabels", labels);
        Set(story, "waveBars", bars);
        return story;
    }

    /// <summary>A faint cyan glow under the story text (a copy of the default font material).</summary>
    static Material StoryGlow(TMP_FontAsset font)
    {
        if (font == null) return null;
        string path = Root + "/Fonts/Story Glow.mat";
        AssetDatabase.DeleteAsset(path);
        var m = new Material(font.material) { name = "Story Glow" };
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", new Color(0.22f, 0.74f, 0.97f, 0.22f));
        m.SetFloat("_UnderlaySoftness", 0.55f);
        m.SetFloat("_UnderlayDilate", 0f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ------------------------------------------------------------ VERSUS ARENA
    static string BuildVersusArena()
    {
        Scene s = NewScene();
        SetupLighting(0.0018f);
        AddAtmosphere(false, null);
        Transform managers = Group("Managers");
        Managers(managers, null, ("Shot Green", 40), ("Shot Orange", 40), ("Hit Spark", 20), ("Missile", 8),
                 ("Explosion Small", 10), ("Crystal", 4));
        Transform env = Group("Environment");
        Place(P("Arena"), env, Vector3.zero, Vector3.zero);
        var rand = new System.Random(5);
        for (int i = 0; i < 14; i++)
        {
            float a = (float)rand.NextDouble() * Mathf.PI * 2f;
            float d = 20f + (float)rand.NextDouble() * 70f;
            var pos = new Vector3(Mathf.Cos(a) * d, 45f + (float)rand.NextDouble() * 35f, Mathf.Sin(a) * d);
            GameObject rock = Place(P("Space Rock"), env, pos, new Vector3(i * 37f, i * 53f, 0f), "Floating Rock " + (i + 1));
            rock.transform.localScale = Vector3.one * (0.8f + (float)rand.NextDouble() * 2f);
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f + 20f;
            var pos = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 128f, -6f + (i % 3) * 10f, Mathf.Sin(a * Mathf.Deg2Rad) * 128f);
            Place(P("Crystal Rock"), env, pos, new Vector3(0f, -a, 20f), "Wall Crystals " + (i + 1)).transform.localScale = Vector3.one * 1.5f;
        }
        var arenaLight = new GameObject("Arena Glow").AddComponent<Light>();
        arenaLight.transform.SetParent(env, false);
        arenaLight.transform.position = new Vector3(0f, 25f, 0f);
        arenaLight.color = Hex("C9A8FF");
        arenaLight.range = 140f;
        arenaLight.intensity = 5f;
        foreach (float a in new[] { 0f, 120f, 240f })
        {
            var standLight = new GameObject("Stand Light " + (int)a).AddComponent<Light>();
            standLight.transform.SetParent(env, false);
            standLight.transform.position = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 60f, 10f, Mathf.Sin(a * Mathf.Deg2Rad) * 60f);
            standLight.color = Rose;
            standLight.range = 70f;
            standLight.intensity = 3f;
        }

        Transform spawn1 = new GameObject("Player 1 Spawn").transform;
        spawn1.position = new Vector3(0f, 0f, -30f);
        Transform spawn2 = new GameObject("Player 2 Spawn").transform;
        spawn2.position = new Vector3(0f, 0f, 30f);

        GameObject p1 = Place(P("Duel Ship Green"), null, spawn1.position, Vector3.zero, "Player 1");
        GameObject p2 = Place(P("Duel Ship Orange"), null, spawn2.position, new Vector3(0f, 180f, 0f), "Player 2");

        DuelCamera Cam(string name, UnityEngine.Rect rect, GameObject ship, GameObject other, bool listener, out Camera camera)
        {
            camera = NewCamera(name, ship.transform.position + new Vector3(0f, 3.5f, ship == p1 ? -10f : 10f),
                               other.transform.position, listener);
            camera.rect = rect;
            var dc = camera.gameObject.AddComponent<DuelCamera>();
            Set(dc, "ship", ship.transform);
            Set(dc, "opponent", other.transform);
            return dc;
        }

        DuelCamera c1 = Cam("Player 1 Camera", new UnityEngine.Rect(0f, 0f, 0.5f, 1f), p1, p2, true, out Camera cam1);
        DuelCamera c2 = Cam("Player 2 Camera", new UnityEngine.Rect(0.5f, 0f, 0.5f, 1f), p2, p1, false, out Camera cam2);

        var pickupsGo = new GameObject("Arena Pickups");
        pickupsGo.transform.SetParent(managers, false);
        var pickups = pickupsGo.AddComponent<ArenaPickupSpawner>();
        Set(pickups, "crystalPrefab", P("Crystal"));

        NewEventSystem();
        var dmGo = new GameObject("Duel Manager");
        dmGo.transform.SetParent(managers, false);
        var dm = dmGo.AddComponent<DuelManager>();
        DuelHUD hud = BuildDuelHud(dm, cam1, cam2);
        Set(dm, "shipData", duelShip);
        Set(dm, "hud", hud);
        Set(dm, "pickupSpawner", pickups);
        Set(dm, "shipExplosionPrefab", P("Explosion Large"));
        void Fighter(string f, GameObject ship, Transform spawn, DuelCamera cam, Color col)
        {
            Set(dm, f + ".ship", ship.GetComponent<DuelShipController>());
            Set(dm, f + ".health", ship.GetComponent<Health>());
            Set(dm, f + ".energy", ship.GetComponent<EnergyMeter>());
            Set(dm, f + ".effects", ship.GetComponent<AbilityEffects>());
            Set(dm, f + ".weapon", ship.GetComponent<WeaponSystem>());
            Set(dm, f + ".spawnPoint", spawn);
            Set(dm, f + ".duelCamera", cam);
            Set(dm, f + ".teamColor", col);
        }
        Fighter("player1", p1, spawn1, c1, P1Color);
        Fighter("player2", p2, spawn2, c2, P2Color);
        return SaveScene(s, "VersusArena");
    }

    static DuelHUD BuildDuelHud(DuelManager dm, Camera cam1, Camera cam2)
    {
        Canvas canvas = NewCanvas("Duel HUD Canvas");
        Transform c = canvas.transform;
        var hud = canvas.gameObject.AddComponent<DuelHUD>();
        Set(hud, "manager", dm);
        Box(c, "Divider", Hex("07070C", 0.95f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 1080f)).rectTransform.pivot =
            new Vector2(0.5f, 0.5f);

        void Side(string side, float anchorX, Color col, string title, string[] keys, Camera cam)
        {
            float dir = anchorX < 0.5f ? 1f : -1f;
            var align = anchorX < 0.5f ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            Vector2 a = new Vector2(anchorX, 1), b = new Vector2(anchorX, 0);
            Set(hud, side + ".shipNameText", Label(c, side + " Title", title, 30, a, new Vector2(40f * dir, -20f),
                                                   new Vector2(400f, 40f), align, col, true));
            Set(hud, side + ".hullFill", Bar(c, side + " Health", col, a, new Vector2(40f * dir, -66f), new Vector2(440f, 26f)));
            Image energy = Bar(c, side + " Energy", Lavender, a, new Vector2(40f * dir, -100f), new Vector2(440f, 16f));
            foreach (float mark in new[] { 0.3f, 0.6f })
            {
                var tick = Box(energy.transform, "Mark " + (int)(mark * 100), UiText, new Vector2(mark, 0.5f), Vector2.zero,
                               new Vector2(3f, 20f));
                tick.rectTransform.anchorMin = tick.rectTransform.anchorMax = new Vector2(mark, 0.5f);
            }
            Set(hud, side + ".energyFill", energy);
            var pips = new List<Object>();
            for (int i = 0; i < 2; i++)
                pips.Add(Box(c, side + " Round " + (i + 1), UiQuiet, a, new Vector2((500f + i * 36f) * dir, -66f), new Vector2(26f, 26f)));
            Set(hud, side + ".roundPips", pips);
            var abilities = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                Label(c, side + " Key " + (i + 1), keys[i], 24, b, new Vector2(40f * dir, 150f - i * 40f), new Vector2(40f, 34f),
                      align, col, true);
                abilities.Add(Label(c, side + " Ability " + (i + 1), "", 24, b, new Vector2(85f * dir, 150f - i * 40f),
                                    new Vector2(420f, 34f), align));
            }
            Set(hud, side + ".abilityTexts", abilities);
            Label(c, side + " Boost Label", "BOOST", 18, b, new Vector2(40f * dir, 30f), new Vector2(80f, 24f), align, UiQuiet, true);
            Set(hud, side + ".dashFill", Bar(c, side + " Boost", col, b, new Vector2(125f * dir, 32f), new Vector2(160f, 14f)));

            RectTransform cross = Rect(c, side + " Crosshair", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            Color cc = new Color(col.r, col.g, col.b, 0.9f);
            Box(cross, "Dot", cc, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f)).rectTransform.pivot = new Vector2(0.5f, 0.5f);
            foreach (var (n, pos, size) in new[]
                     {
                         ("Tick Up", new Vector2(0f, 19f), new Vector2(3f, 14f)), ("Tick Down", new Vector2(0f, -19f), new Vector2(3f, 14f)),
                         ("Tick Left", new Vector2(-19f, 0f), new Vector2(14f, 3f)), ("Tick Right", new Vector2(19f, 0f), new Vector2(14f, 3f)),
                     })
                Box(cross, n, cc, new Vector2(0.5f, 0.5f), pos, size).rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Set(hud, side + ".crosshair", cross);
            Set(hud, side + ".camera", cam);

            // Rival marker in the rival's colour: a diamond over them, an arrow at the edge when off screen.
            Color rc = side == "player1" ? P2Color : P1Color;
            RectTransform marker = Rect(c, side + " Rival Marker", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
            marker.pivot = new Vector2(0.5f, 0.5f);
            Image diamond = Box(marker, "Diamond", new Color(rc.r, rc.g, rc.b, 0.95f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
            diamond.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image ring = Box(marker, "Ring", new Color(rc.r, rc.g, rc.b, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f));
            ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ring.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            ring.sprite = sprButton;
            ring.type = Image.Type.Sliced;
            RectTransform arrow = Rect(marker, "Arrow", new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(14f, 14f));
            arrow.pivot = new Vector2(0.5f, 0.5f);
            Image tip = Box(arrow, "Tip", rc, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
            tip.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            tip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var dist = Label(marker, "Distance", "", 20, new Vector2(0.5f, 0.5f), new Vector2(0f, -32f), new Vector2(120f, 26f),
                             TextAlignmentOptions.Center, rc, true);
            dist.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Tech(dist, false);
            Set(hud, side + ".rivalMarker", marker);
            Set(hud, side + ".rivalArrow", arrow);
            Set(hud, side + ".rivalDistance", dist);
        }

        Side("player1", 0f, P1Color, "PLAYER 1", new[] { "Z", "X", "C" }, cam1);
        Side("player2", 1f, P2Color, "PLAYER 2", new[] { "B", "N", "M" }, cam2);

        Set(hud, "timerText", Label(c, "Timer", "90", 56, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(160f, 70f),
                                    TextAlignmentOptions.Center, UiText, true));
        Set(hud, "centerText", Label(c, "Center Text", "", 90, new Vector2(0.5f, 0.5f), new Vector2(0f, 160f),
                                     new Vector2(1800f, 140f), TextAlignmentOptions.Center, UiText, true));

        Vector2 top = new Vector2(0.5f, 1f);
        GameObject pause = RailColumn(c, "Pause Panel", out Transform pc);
        TitleFrame(pc, "PAUSED", top, new Vector2(0f, -174f), 480f);
        Button resume = Btn(pc, "Resume", top, new Vector2(0f, -420f), new Vector2(440f, 74f), dm.Resume);
        Btn(pc, "Rematch", top, new Vector2(0f, -520f), new Vector2(440f, 74f), dm.Rematch);
        Btn(pc, "Main Menu", top, new Vector2(0f, -620f), new Vector2(440f, 74f), dm.GoToMenu);
        Set(hud, "pausePanel", pause);
        Set(hud, "pauseFirstButton", resume.gameObject);

        GameObject results = RailColumn(c, "Results Panel", out Transform rc);
        Set(hud, "resultsTitleText", TitleFrame(rc, "PLAYER 1 WINS!", top, new Vector2(0f, -174f), 560f, 50f));
        Set(hud, "resultsScoreText", Tech(Label(rc, "Rounds", "2 - 0", 52, top, new Vector2(0f, -380f), new Vector2(480f, 70f),
                                                TextAlignmentOptions.Center, UiText, true), false));
        Button again = Btn(rc, "Rematch", top, new Vector2(0f, -520f), new Vector2(440f, 74f), dm.Rematch);
        Btn(rc, "Main Menu", top, new Vector2(0f, -620f), new Vector2(440f, 74f), dm.GoToMenu);
        Set(hud, "resultsPanel", results);
        Set(hud, "resultsFirstButton", again.gameObject);
        return hud;
    }
}
