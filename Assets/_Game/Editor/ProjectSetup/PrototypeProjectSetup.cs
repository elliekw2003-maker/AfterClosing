using System;
using System.Collections.Generic;
using AfterClosing.Core.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AfterClosing.Editor.ProjectSetup
{
    public static class PrototypeProjectSetup
    {
        private const string MenuPath = "Tools/After Closing/Setup Project";

        [MenuItem(MenuPath, priority = 100)]
        public static void RunSetup()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[After Closing] Project setup was cancelled to preserve unsaved scenes.");
                return;
            }

            EnsureFolders();
            EnsureLayers();
            EnsureBootScene();
            EnsureEmptyScene(AfterClosingProjectPaths.VerticalSliceScene);
            EnsureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[After Closing] Project setup completed successfully.");
        }

        public static void RunFromCommandLine()
        {
            RunSetup();
        }

        private static void EnsureFolders()
        {
            for (int i = 0; i < AfterClosingProjectPaths.RequiredFolders.Length; i++)
            {
                EnsureAssetFolder(AfterClosingProjectPaths.RequiredFolders[i]);
            }
        }

        private static void EnsureAssetFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }

            string[] parts = assetPath.Split('/');
            if (parts.Length == 0 || !string.Equals(parts[0], "Assets", StringComparison.Ordinal))
            {
                throw new ArgumentException("Asset folders must be rooted under Assets.", nameof(assetPath));
            }

            string currentPath = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string nextPath = currentPath + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(nextPath))
                {
                    string guid = AssetDatabase.CreateFolder(currentPath, parts[i]);
                    string createdPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(guid) ||
                        !string.Equals(createdPath, nextPath, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException(
                            "Could not create the required folder at the exact path: " + nextPath + ".");
                    }
                }

                currentPath = nextPath;
            }
        }

        private static void EnsureLayers()
        {
            UnityEngine.Object[] tagManagerAssets =
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                throw new InvalidOperationException("ProjectSettings/TagManager.asset could not be loaded.");
            }

            var serializedTagManager = new SerializedObject(tagManagerAssets[0]);
            SerializedProperty layers = serializedTagManager.FindProperty("layers");
            if (layers == null || !layers.isArray)
            {
                throw new InvalidOperationException("The project layer array could not be found.");
            }

            for (int i = 0; i < AfterClosingProjectPaths.RequiredLayers.Length; i++)
            {
                EnsureLayer(layers, AfterClosingProjectPaths.RequiredLayers[i]);
            }

            serializedTagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureLayer(SerializedProperty layers, string layerName)
        {
            for (int i = 0; i < layers.arraySize; i++)
            {
                if (string.Equals(
                        layers.GetArrayElementAtIndex(i).stringValue,
                        layerName,
                        StringComparison.Ordinal))
                {
                    return;
                }
            }

            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue))
                {
                    continue;
                }

                layer.stringValue = layerName;
                return;
            }

            throw new InvalidOperationException("No free user layer is available for " + layerName + ".");
        }

        private static void EnsureBootScene()
        {
            SceneAsset sceneAsset =
                AssetDatabase.LoadAssetAtPath<SceneAsset>(AfterClosingProjectPaths.BootScene);
            if (sceneAsset == null)
            {
                CreateBootScene();
                return;
            }

            Scene scene = SceneManager.GetSceneByPath(AfterClosingProjectPaths.BootScene);
            bool openedForSetup = !scene.IsValid() || !scene.isLoaded;
            if (openedForSetup)
            {
                OpenSceneMode mode = Application.isBatchMode
                    ? OpenSceneMode.Single
                    : OpenSceneMode.Additive;
                scene = EditorSceneManager.OpenScene(AfterClosingProjectPaths.BootScene, mode);
            }

            try
            {
                int bootstrapCount = CountBootstraps(scene);
                if (bootstrapCount > 1)
                {
                    return;
                }

                GameBootstrap bootstrap;
                if (bootstrapCount == 0)
                {
                    var bootstrapObject = new GameObject("GameBootstrap");
                    bootstrap = bootstrapObject.AddComponent<GameBootstrap>();
                    SceneManager.MoveGameObjectToScene(bootstrapObject, scene);
                }
                else
                {
                    bootstrap = FindBootstrap(scene);
                }

                EnsureStartupSceneLoader(bootstrap);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new InvalidOperationException("The repaired Boot scene could not be saved.");
                }
            }
            finally
            {
                if (openedForSetup)
                {
                    CloseSetupScene(scene);
                }
            }
        }

        private static void CreateBootScene()
        {
            Scene scene = CreateSetupScene();
            try
            {
                var bootstrapObject = new GameObject("GameBootstrap");
                GameBootstrap bootstrap = bootstrapObject.AddComponent<GameBootstrap>();
                EnsureStartupSceneLoader(bootstrap);
                SceneManager.MoveGameObjectToScene(bootstrapObject, scene);

                if (!EditorSceneManager.SaveScene(scene, AfterClosingProjectPaths.BootScene))
                {
                    throw new InvalidOperationException("The Boot scene could not be saved.");
                }
            }
            finally
            {
                CloseSetupScene(scene);
            }
        }

        private static int CountBootstraps(Scene scene)
        {
            int count = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                count += roots[i].GetComponentsInChildren<GameBootstrap>(true).Length;
            }

            return count;
        }

        private static GameBootstrap FindBootstrap(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameBootstrap bootstrap = roots[i].GetComponentInChildren<GameBootstrap>(true);
                if (bootstrap != null)
                {
                    return bootstrap;
                }
            }

            return null;
        }

        private static void EnsureStartupSceneLoader(GameBootstrap bootstrap)
        {
            if (bootstrap == null)
            {
                throw new InvalidOperationException("The Boot scene has no GameBootstrap to configure.");
            }

            StartupSceneLoader loader = bootstrap.GetComponent<StartupSceneLoader>();
            if (loader == null)
            {
                loader = bootstrap.gameObject.AddComponent<StartupSceneLoader>();
            }

            loader.Configure(1);
        }

        private static void EnsureEmptyScene(string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null)
            {
                return;
            }

            Scene scene = CreateSetupScene();
            try
            {
                if (!EditorSceneManager.SaveScene(scene, scenePath))
                {
                    throw new InvalidOperationException("The scene could not be saved: " + scenePath);
                }
            }
            finally
            {
                CloseSetupScene(scene);
            }
        }

        private static Scene CreateSetupScene()
        {
            NewSceneMode mode = Application.isBatchMode
                ? NewSceneMode.Single
                : NewSceneMode.Additive;
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
        }

        private static void CloseSetupScene(Scene scene)
        {
            if (!Application.isBatchMode && scene.IsValid() && scene.isLoaded)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void EnsureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(AfterClosingProjectPaths.BootScene, true),
                new EditorBuildSettingsScene(AfterClosingProjectPaths.VerticalSliceScene, true)
            };

            EditorBuildSettingsScene[] existingScenes = EditorBuildSettings.scenes;
            for (int i = 0; i < existingScenes.Length; i++)
            {
                EditorBuildSettingsScene existingScene = existingScenes[i];
                if (string.Equals(
                        existingScene.path,
                        AfterClosingProjectPaths.BootScene,
                        StringComparison.Ordinal) ||
                    string.Equals(
                        existingScene.path,
                        AfterClosingProjectPaths.VerticalSliceScene,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                scenes.Add(existingScene);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
