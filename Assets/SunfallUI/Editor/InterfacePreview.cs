using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfallHaven.UI.Editor
{
    [InitializeOnLoad]
    internal static class InterfacePreview
    {
        const string Menu = "Tools/Sunfall Haven/UI Preview/";
        static GameObject preview;
        static string page = "Main menu";

        static InterfacePreview()
        {
            EditorApplication.delayCall += Refresh;
            EditorSceneManager.activeSceneChangedInEditMode += (a,b) => { page = "Main menu"; Refresh(); };
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorApplication.playModeStateChanged += state => {
                if (state == PlayModeStateChange.ExitingEditMode) Clear();
                if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Refresh;
            };
        }
        static void Clear()
        {
            if (preview) Object.DestroyImmediate(preview);
        }
        static void Refresh()
        {
            Clear();
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                SceneManager.GetActiveScene().path != "Assets/SunfallUI/MainMenu.unity") return;
            preview = new GameObject("UI Preview");
            preview.hideFlags = HideFlags.DontSave;
            preview.AddComponent<SunfallInterface>().DrawEditorPreview(page);
            foreach (Transform node in preview.GetComponentsInChildren<Transform>(true))
                node.gameObject.hideFlags = HideFlags.DontSave;
            Canvas.ForceUpdateCanvases();
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
        static void Show(string selected)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != "Assets/SunfallUI/MainMenu.unity") {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene("Assets/SunfallUI/MainMenu.unity");
            }
            page = selected;
            Refresh();
        }
        [MenuItem(Menu+"Main menu")] static void Title() => Show("Main menu");
        [MenuItem(Menu+"How to play")] static void Help() => Show("How to play");
        [MenuItem(Menu+"HUD")] static void Hud() => Show("HUD");
        [MenuItem(Menu+"Pause")] static void Pause() => Show("Pause");
        [MenuItem(Menu+"Victory")] static void Victory() => Show("Victory");
    }
}
