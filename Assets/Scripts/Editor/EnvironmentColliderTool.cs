using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SunfallHaven.EditorTools
{
    public static class EnvironmentColliderTool
    {
        private static readonly string[] JungleFolders =
        {
            "Assets/Jungle_Asset/Prefabs/Trees",
            "Assets/Jungle_Asset/Prefabs/Rocks",
            "Assets/Jungle_Asset/Prefabs/Tree Stumps and Trunks"
        };

        private const string LighthousePrefabsFolder = "Assets/3Island/Floating Islands - vol 1/Prefabs";

        [MenuItem("Tools/Sunfall Haven/Add Colliders to Trees & Rocks")]
        public static void AddCollidersToEnvironmentPrefabs()
        {
            var prefabPaths = new List<string>();

            foreach (string folder in JungleFolders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.EndsWith("/Coconut.prefab", StringComparison.OrdinalIgnoreCase)) continue;
                    prefabPaths.Add(path);
                }
            }

            if (AssetDatabase.IsValidFolder(LighthousePrefabsFolder))
            {
                string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { LighthousePrefabsFolder });
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                    if (IsLighthouseSolidProp(fileName))
                    {
                        prefabPaths.Add(path);
                    }
                }
            }

            int updatedPrefabs = 0;
            int addedColliders = 0;

            try
            {
                AssetDatabase.StartAssetEditing();
                for (int i = 0; i < prefabPaths.Count; i++)
                {
                    string path = prefabPaths[i];
                    EditorUtility.DisplayProgressBar(
                        "Adding Environment Colliders",
                        System.IO.Path.GetFileName(path),
                        (float)i / Mathf.Max(1, prefabPaths.Count)
                    );

                    GameObject root = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        int addedHere = AddMeshCollidersToSolidParts(root);
                        if (addedHere > 0)
                        {
                            PrefabUtility.SaveAsPrefabAsset(root, path);
                            updatedPrefabs++;
                            addedColliders += addedHere;
                        }
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(root);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log($"[EnvironmentColliderTool] Added {addedColliders} MeshColliders across {updatedPrefabs} prefabs.");
            EditorUtility.DisplayDialog(
                "Sunfall Haven",
                $"Готово!\n\nОбновлено префабов: {updatedPrefabs}\nДобавлено MeshCollider: {addedColliders}",
                "OK"
            );
        }

        [MenuItem("Tools/Sunfall Haven/Add MeshCollider to Selected Objects")]
        public static void AddCollidersToSelection()
        {
            GameObject[] selected = Selection.gameObjects;
            if (selected == null || selected.Length == 0)
            {
                EditorUtility.DisplayDialog("Sunfall Haven", "Сначала выдели объекты в Hierarchy.", "OK");
                return;
            }

            int added = 0;
            foreach (GameObject go in selected)
            {
                Undo.RegisterFullObjectHierarchyUndo(go, "Add Environment MeshColliders");
                added += AddMeshCollidersToSolidParts(go);
            }

            EditorUtility.DisplayDialog("Sunfall Haven", $"Добавлено MeshCollider: {added}", "OK");
        }

        private static int AddMeshCollidersToSolidParts(GameObject root)
        {
            int added = 0;
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter mf in filters)
            {
                if (mf == null || mf.sharedMesh == null) continue;
                if (ShouldSkipMesh(mf.gameObject.name)) continue;
                if (mf.GetComponent<Collider>() != null) continue;

                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
                added++;
            }

            return added;
        }

        private static bool ShouldSkipMesh(string objectName)
        {
            return objectName.IndexOf("Leaves", StringComparison.OrdinalIgnoreCase) >= 0
                || objectName.IndexOf("Leaf", StringComparison.OrdinalIgnoreCase) >= 0
                || objectName.IndexOf("Coconut", StringComparison.OrdinalIgnoreCase) >= 0
                || objectName.IndexOf("Snow on", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsLighthouseSolidProp(string name)
        {
            return name.IndexOf("palm", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("pine", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("tree", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("trunk", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("rock", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("house", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("tent", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
