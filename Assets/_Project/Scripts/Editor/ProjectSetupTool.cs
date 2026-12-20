using UnityEditor;
using UnityEngine;

// =============================================================
// ProjectSetupTool (Editor only)
// PURPOSE: One click sets up the tags, layers and physics collision matrix
//          the game needs, so nobody has to tick 49 boxes by hand.
//          Menu: Tools > OutDrift > Set Up Tags and Layers.
//          Also: Tools > OutDrift > Reset Save Data.
// ATTACH TO: nothing (editor menu). Lives in an Editor folder so it is
//            never included in a build.
// =============================================================
public static class ProjectSetupTool
{
    public static readonly string[] Layers = { "Player", "Enemy", "PlayerShot", "EnemyShot", "Obstacle", "Rock", "Pickup" };
    public const int FirstLayer = 6;

    [MenuItem("Tools/OutDrift/Set Up Tags and Layers", priority = 0)]
    public static void Run()
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        // Layers 6 to 12.
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 0; i < Layers.Length; i++) layers.GetArrayElementAtIndex(FirstLayer + i).stringValue = Layers[i];
        tagManager.ApplyModifiedPropertiesWithoutUndo();

        // "Player" is a built-in tag, so no new tags are needed.

        // Collision matrix: start with nothing touching our layers, then allow pairs.
        for (int a = 0; a < 32; a++)
            for (int i = 0; i < Layers.Length; i++)
                Physics.IgnoreLayerCollision(a, FirstLayer + i, true);

        Allow("Player", "Enemy", "PlayerShot", "EnemyShot", "Obstacle", "Rock", "Pickup");
        Allow("Enemy", "Player", "PlayerShot");
        Allow("PlayerShot", "Player", "Enemy", "Obstacle", "Rock");
        Allow("EnemyShot", "Player", "Obstacle", "Rock");
        Allow("Obstacle", "Player", "PlayerShot", "EnemyShot");
        Allow("Rock", "Player", "Rock", "PlayerShot", "EnemyShot");
        Allow("Pickup", "Player");
        // Default layer (0) still touches obstacles and rocks (scenery).
        Physics.IgnoreLayerCollision(0, LayerMask.NameToLayer("Player"), false);
        Physics.IgnoreLayerCollision(0, LayerMask.NameToLayer("Rock"), false);

        AssetDatabase.SaveAssets();
        Debug.Log("OutDrift: tags, layers and collision matrix are set up.");
    }

    static void Allow(string layer, params string[] others)
    {
        int a = LayerMask.NameToLayer(layer);
        foreach (string o in others) Physics.IgnoreLayerCollision(a, LayerMask.NameToLayer(o), false);
    }

    [MenuItem("Tools/OutDrift/Reset Save Data", priority = 50)]
    public static void ResetSave()
    {
        if (EditorUtility.DisplayDialog("Reset save data", "Delete crystals, best score and upgrades?", "Delete", "Cancel"))
        {
            SaveData.ResetAll();
            Debug.Log("OutDrift: save data reset.");
        }
    }
}
