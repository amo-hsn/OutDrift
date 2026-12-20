using UnityEditor;
using UnityEditor.SceneManagement;

// =============================================================
// StartFromMainMenu (Editor only)
// PURPOSE: Pressing Play in the Unity editor always starts the game from the
//          Main Menu, whichever scene is open (EndlessRun, VersusArena ...),
//          exactly like the built game. When you stop, Unity returns to the
//          scene you were editing.
//          Turn it off or on with Tools > OutDrift > Play From Main Menu.
// ATTACH TO: nothing (runs by itself when the editor loads).
// =============================================================
[InitializeOnLoad]
public static class StartFromMainMenu
{
    const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";
    const string PrefKey = "OutDrift.PlayFromMainMenu";
    const string MenuPath = "Tools/OutDrift/Play From Main Menu";

    static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    static StartFromMainMenu()
    {
        // Automated batch runs (builds, tests) open scenes themselves.
        if (UnityEngine.Application.isBatchMode) return;
        EditorApplication.delayCall += Apply;
    }

    static void Apply()
    {
        EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) : null;
    }

    [MenuItem(MenuPath)]
    static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    [MenuItem(MenuPath, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }
}
