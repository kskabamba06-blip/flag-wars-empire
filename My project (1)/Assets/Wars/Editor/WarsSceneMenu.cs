using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Wars.EditorTools
{
    /// <summary>Adds "Wars > Set Up World Map Scene" to Unity's top menu.</summary>
    public static class WarsSceneMenu
    {
        [MenuItem("Wars/Set Up World Map Scene")]
        public static void SetUpScene()
        {
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Set Up World Map Scene");

            var setup = Object.FindAnyObjectByType<WarGameSetup>();
            bool alreadySetUp = setup != null;
            GameObject go;
            if (alreadySetUp)
            {
                go = setup.gameObject;
            }
            else
            {
                go = new GameObject("War Game");
                Undo.RegisterCreatedObjectUndo(go, "Set Up World Map Scene");
                Undo.AddComponent<WarGameSetup>(go);
            }

            // Added now rather than only at Play, so their settings show in the Inspector and save with the scene.
            bool added = false;
            if (Object.FindAnyObjectByType<WorldMapBuilder>() == null) { Undo.AddComponent<WorldMapBuilder>(go); added = true; }
            if (Object.FindAnyObjectByType<WarGame>() == null) { Undo.AddComponent<WarGame>(go); added = true; }
            if (Object.FindAnyObjectByType<WarHud>() == null) { Undo.AddComponent<WarHud>(go); added = true; }
            Undo.CollapseUndoOperations(undoGroup);

            Selection.activeGameObject = go;
            if (!alreadySetUp || added) EditorSceneManager.MarkSceneDirty(go.scene);

            string message;
            if (Resources.Load<TextAsset>("Maps/countries") == null)
                message = "Scene set up, but the map file is missing.\n\nPut the countries GeoJSON at:\nAssets/Resources/Maps/countries.json";
            else if (alreadySetUp && !added)
                message = "This scene is already set up. Press Play.";
            else
                message = "Done! Save the scene (Ctrl+S) and press Play.\n\nThe game's rules are on the \"War Game\" object in the Inspector.";
            EditorUtility.DisplayDialog("Wars", message, "OK");
        }
    }
}
