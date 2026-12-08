using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfallHaven.UI.Editor
{
    [InitializeOnLoad]
    internal static class InterfacePreview
    {
        const string ScenePath = "Assets/SunfallUI/MainMenu.unity";
        const string LayoutPath = "Assets/SunfallUI/Resources/SunfallLayout.prefab";
        const string Menu = "Tools/Sunfall Haven/UI Preview/";

        static InterfacePreview()
        {
            EditorApplication.delayCall += Install;
            EditorSceneManager.sceneOpened += (scene,mode) => { if(scene.path == ScenePath) EditorApplication.delayCall += Install; };
            EditorSceneManager.sceneSaving += SaveLayout;
            EditorApplication.playModeStateChanged += state => { if(state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Install; };
        }
        static SunfallInterface Layout(Scene scene)
        {
            foreach(var root in scene.GetRootGameObjects())
                if (root.TryGetComponent<SunfallInterface>(out var ui) && root.hideFlags == HideFlags.None) return ui;
            return null;
        }
        static void Install()
        {
            var scene = SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || Layout(scene)) return;
            var ui = new GameObject("Sunfall UI").AddComponent<SunfallInterface>();
            ui.CreateEditableLayout();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        static void SaveLayout(Scene scene,string path)
        {
            if(path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode) return;
            // The MainMenu scene still has an embedded legacy layout for the preview.
            // Only generate the resource when it is missing so scene saves preserve prefab edits.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(LayoutPath)) return;
            var ui = Layout(scene);
            if(ui) PrefabUtility.SaveAsPrefabAsset(ui.gameObject,LayoutPath);
        }
        static void Show(string page)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            if(SceneManager.GetActiveScene().path != ScenePath)
            {
                if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            Install();
            var ui = Layout(SceneManager.GetActiveScene());
            ui.ShowPage(page);
            Selection.activeGameObject = ui.gameObject;
            SceneView.RepaintAll();
        }
        [MenuItem(Menu+"Main menu")] static void Title()=>Show("Main menu");
        [MenuItem(Menu+"How to play")] static void Help()=>Show("How to play");
        [MenuItem(Menu+"HUD")] static void Hud()=>Show("HUD");
        [MenuItem(Menu+"Pause")] static void Pause()=>Show("Pause");
        [MenuItem(Menu+"Victory")]
        static void Victory()
        {
            var prefab = Resources.Load<GameObject>("SunfallVictory");
            if (prefab) AssetDatabase.OpenAsset(prefab);
            else Show("Victory");
        }
    }
}
