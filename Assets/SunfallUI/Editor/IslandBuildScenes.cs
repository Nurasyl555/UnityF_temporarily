using System.Collections.Generic;
using UnityEditor;

namespace SunfallHaven.UI.Editor
{
    public static class IslandBuildScenes
    {
        [InitializeOnLoadMethod]
        static void FinishImport()
        {
            var art = AssetDatabase.LoadAssetAtPath<SunfallArtwork>("Assets/SunfallUI/Resources/SunfallArtwork.asset");
            if (!art || !art.island)
                EditorApplication.delayCall += Register;
        }

        [MenuItem("Tools/Sunfall Haven/Register game scenes")]
        public static void Register()
        {
            const string artworkPath = "Assets/SunfallUI/Resources/SunfallArtwork.asset";
            var art = AssetDatabase.LoadAssetAtPath<SunfallArtwork>(artworkPath);
            if (!art)
            {
                art = UnityEngine.ScriptableObject.CreateInstance<SunfallArtwork>();
                AssetDatabase.CreateAsset(art, artworkPath);
            }
            if (!art.island)
            {
                art.island = Texture("Island");
                art.treasure = Texture("Treasure");
                art.frame = Texture("Frame");
                art.machete = Texture("Machete");
                EditorUtility.SetDirty(art);
            }
            var preloaded = new List<UnityEngine.Object>(PlayerSettings.GetPreloadedAssets());
            if (!preloaded.Contains(art))
            {
                preloaded.Add(art);
                PlayerSettings.SetPreloadedAssets(preloaded.ToArray());
            }
            var scenes = new List<EditorBuildSettingsScene>();
            string[] paths = { "Assets/SunfallUI/MainMenu.unity", "Assets/Scenes/Beach.unity",
                "Assets/Scenes/Jungle_Work.unity", "Assets/Scenes/Lighthouse.unity" };
            foreach (string path in paths)
                scenes.Add(new EditorBuildSettingsScene(path,true));
            foreach (var existing in EditorBuildSettings.scenes)
                if (!scenes.Exists(scene => scene.path == existing.path)) scenes.Add(existing);
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }
        static UnityEngine.Texture2D Texture(string key)
        {
            string path = "Assets/SunfallUI/Resources/SunfallUI/" + key + ".png";
            var imported = AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path);
            if (imported) return imported;
            var tex = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
            tex.name = key;
            if (!UnityEngine.ImageConversion.LoadImage(tex, System.IO.File.ReadAllBytes(path)))
                throw new System.IO.InvalidDataException(path);
            tex.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            AssetDatabase.AddObjectToAsset(tex, "Assets/SunfallUI/Resources/SunfallArtwork.asset");
            return tex;
        }
    }
}
