using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterClosing.Gameplay.Debugging;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AfterClosing.Editor.SceneBuilding
{
    /// <summary>
    /// Creates an isolated visual comparison scene. This builder deliberately does not load,
    /// mutate, or save the gameplay scene and gameplay prefabs.
    /// </summary>
    public static class VisualTargetSmokeTestBuilder
    {
        private const string RootFolder = "Assets/_Game/Art/Prototype/VisualTarget";
        private const string MaterialsFolder = RootFolder + "/Materials";
        private const string ModelsFolder = RootFolder + "/Models";
        private const string PrefabsFolder = RootFolder + "/Prefabs";
        private const string ScenesFolder = RootFolder + "/Scenes";
        private const string SettingsFolder = RootFolder + "/Settings";
        private const string FbxPath = ModelsFolder + "/AC_VT_GameplayScale_v02.fbx";
        private const string ImportedPrefabPath = PrefabsFolder + "/AC_VT_ImportedVisualTarget.prefab";
        private const string ScenePath = ScenesFolder + "/VisualTarget_SmokeTest.unity";
        private const string DataPath = SettingsFolder + "/VisualTargetSmokeTestData.asset";
        private const string VinylNoisePath = SettingsFolder + "/CloserVinylNoise.asset";
        private const string PreviousFbxPath = ModelsFolder + "/AC_VT_GameplayScale_v01.fbx";

        private const float GameplayPlayerHeight = 1.6f;
        private const float GameplayPlayerRadius = 0.3f;
        private const float TinyfolkTargetRatio = 1f;
        private const float BatteryTargetRatio = 1.2f;
        private const float SodaCanTargetRatio = 2.5f;
        private const float CerealBoxTargetRatio = 5f;
        private const float CloserTargetRatio = 6f;

        private static readonly string[] RequiredFolders =
        {
            RootFolder,
            MaterialsFolder,
            ModelsFolder,
            PrefabsFolder,
            ScenesFolder,
            SettingsFolder
        };

        private static readonly string[] RequiredMaterialNames =
        {
            "StoreFloor",
            "ShelfMetal",
            "ProductCardboard",
            "SodaCanMetal",
            "BatteryPlastic",
            "TinyfolkFabric",
            "CloserVinyl",
            "CloserApron"
        };

        private static readonly string[] KnownSourceMaterialNames =
        {
            "AC_GAME_MAT_CanLabel",
            "AC_GAME_MAT_CanMetal",
            "AC_GAME_MAT_Cereal",
            "AC_GAME_MAT_CerealPanel",
            "AC_GAME_MAT_CerealText",
            "AC_GAME_MAT_Floor",
            "AC_GAME_MAT_Grout",
            "AC_GAME_MAT_ProductBlue",
            "AC_GAME_MAT_ProductGreen",
            "AC_GAME_MAT_ProductRed",
            "AC_GAME_MAT_ProductYellow",
            "AC_GAME_MAT_Rail",
            "AC_GAME_MAT_Shelf",
            "AC_GAME_MAT_ShelfBack",
            "AC_MAT_BatteryBody",
            "AC_MAT_BatteryCap",
            "AC_MAT_BatteryTerminal",
            "AC_MAT_BatteryYellow",
            "AC_MAT_CloserApron",
            "AC_MAT_CloserApronDark",
            "AC_MAT_CloserBadge",
            "AC_MAT_CloserBadgeText",
            "AC_MAT_CloserEye",
            "AC_MAT_CloserJointTie",
            "AC_MAT_CloserMouth",
            "AC_MAT_CloserVinyl",
            "AC_MAT_DarkPrint",
            "AC_MAT_PriceTag",
            "AC_MAT_TerminalInner",
            "AC_MAT_TinyfolkBackpack",
            "AC_MAT_TinyfolkBoots",
            "AC_MAT_TinyfolkEye",
            "AC_MAT_TinyfolkFace",
            "AC_MAT_TinyfolkGloves",
            "AC_MAT_TinyfolkHood",
            "AC_MAT_TinyfolkSuit"
        };

        [MenuItem("Tools/After Closing/Build Visual Target Smoke Test")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning(
                    "[VisualTarget] Scene build cancelled to preserve unsaved scenes.");
                return;
            }

            BuildSmokeTestScene(true);
        }

        [MenuItem("Tools/After Closing/Validate Visual Target Smoke Test")]
        public static void ValidateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning(
                    "[VisualTarget] Validation cancelled to preserve unsaved scenes.");
                return;
            }

            ValidateSmokeTest(true);
        }

        public static void BuildFromCommandLine()
        {
            BuildSmokeTestScene(false);
            ValidateSmokeTest(false);
        }

        public static void ValidateFromCommandLine()
        {
            ValidateSmokeTest(false);
        }

        public static void RenderPreviewsFromCommandLine()
        {
            ValidateSmokeTest(false);
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Unable to open smoke-test scene: {ScenePath}");
            }

            VisualTargetLightingPreview preview = Object.FindFirstObjectByType<VisualTargetLightingPreview>();
            Camera camera = Camera.main;
            if (preview == null || camera == null)
            {
                throw new InvalidOperationException("Smoke-test preview component or Main Camera is missing.");
            }

            string outputFolder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "outputs");
            Directory.CreateDirectory(outputFolder);
            RenderPreview(camera, preview, VisualTargetLightingMode.Open,
                Path.Combine(outputFolder, "VisualTarget_v02_Open.png"));
            RenderPreview(camera, preview, VisualTargetLightingMode.Closed,
                Path.Combine(outputFolder, "VisualTarget_v02_Closed.png"));
            Debug.Log($"[VisualTarget] Preview images written to {outputFolder}");
        }

        private static void BuildSmokeTestScene(bool openAfterBuild)
        {
            EnsureFolders();
            MaterialSet materials = CreateMaterials();
            MaterialRemapResult remap = ConfigureAndRemapModel(materials);

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbxAsset == null)
            {
                throw new FileNotFoundException("Visual target FBX could not be loaded.", FbxPath);
            }

            GameObject importedPrefab = BuildImportedPrefab(fbxAsset);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject root = new GameObject("VisualTargetRoot");
            GameObject imported = InstantiateImportedTarget(importedPrefab, root.transform);
            GameObject scaleReference = CreateChild("GameplayScaleReference", root.transform);
            GameObject openRig = CreateChild("OpenLightingRig", root.transform);
            GameObject closedRig = CreateChild("ClosedLightingRig", root.transform);
            GameObject debugControls = CreateChild("DebugControls", root.transform);

            Bounds overallBounds = CalculateBounds(imported.transform, null, out bool hasOverallBounds);
            if (!hasOverallBounds)
            {
                throw new InvalidOperationException("Imported FBX contains no Renderer bounds.");
            }

            Bounds tinyfolkBounds = CalculateNamedBounds(
                imported.transform,
                "AC_CHAR_Tinyfolk_Blockout",
                out bool hasTinyfolk);
            if (!hasTinyfolk)
            {
                throw new InvalidOperationException("Tinyfolk scale node was not found in the imported FBX.");
            }

            int playerLayer = LayerMask.NameToLayer("AC_Player");
            if (playerLayer < 0)
            {
                throw new InvalidOperationException("Required layer AC_Player is missing.");
            }

            Transform cameraTarget = BuildGameplayScaleReference(
                scaleReference,
                tinyfolkBounds,
                materials.TinyfolkFabric,
                playerLayer);
            Camera gameCamera = BuildGameplayCamera(
                debugControls.transform,
                cameraTarget,
                ~(1 << playerLayer));
            BuildOpenLighting(openRig.transform, overallBounds);
            BuildClosedLighting(
                closedRig.transform,
                overallBounds,
                scaleReference.transform.position,
                CalculateNamedBounds(imported.transform, "AC_AI_Closer_Blockout", out bool hasCloser),
                hasCloser);

            VisualTargetSmokeTestData data = LoadOrCreateData();
            PopulateMeasurements(data, imported.transform, gameCamera, remap);

            VisualTargetLightingPreview preview = debugControls.AddComponent<VisualTargetLightingPreview>();
            preview.Configure(
                openRig,
                closedRig,
                new Color(0.42f, 0.34f, 0.24f),
                new Color(0.24f, 0.21f, 0.17f),
                new Color(0.085f, 0.07f, 0.055f),
                1.05f,
                new Color(0.02f, 0.105f, 0.115f),
                new Color(0.012f, 0.052f, 0.06f),
                new Color(0.004f, 0.014f, 0.018f),
                0.5f,
                VisualTargetLightingMode.Open);
            VisualTargetScaleReadout readout = debugControls.AddComponent<VisualTargetScaleReadout>();
            readout.Configure(data);

            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.35f;
            preview.ShowOpen();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save smoke-test scene: {ScenePath}");
            }

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            LogMeasurements(data, remap);
            Debug.Log($"[VisualTarget] Smoke-test scene created: {ScenePath}");

            if (openAfterBuild)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                Selection.activeGameObject = GameObject.Find("VisualTargetRoot");
                SceneView.lastActiveSceneView?.FrameSelected();
            }
        }

        private static void EnsureFolders()
        {
            foreach (string folder in RequiredFolders)
            {
                Directory.CreateDirectory(folder);
            }

            AssetDatabase.Refresh();
        }

        private static MaterialSet CreateMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException(
                    "The URP/Lit shader was not found. The smoke-test cannot use a Standard fallback.");
            }

            Texture2D vinylNoise = LoadOrCreateVinylNoise();
            return new MaterialSet
            {
                StoreFloor = LoadOrCreateMaterial(shader, "StoreFloor", new Color(0.18f, 0.2f, 0.21f), 0.05f, 0.28f),
                ShelfMetal = LoadOrCreateMaterial(shader, "ShelfMetal", new Color(0.31f, 0.34f, 0.37f), 0.78f, 0.58f),
                ProductCardboard = LoadOrCreateMaterial(shader, "ProductCardboard", new Color(0.66f, 0.39f, 0.18f), 0f, 0.2f),
                SodaCanMetal = LoadOrCreateMaterial(shader, "SodaCanMetal", new Color(0.72f, 0.16f, 0.12f), 0.72f, 0.68f),
                BatteryPlastic = LoadOrCreateMaterial(shader, "BatteryPlastic", new Color(0.92f, 0.63f, 0.08f), 0.08f, 0.4f),
                TinyfolkFabric = LoadOrCreateMaterial(shader, "TinyfolkFabric", new Color(0.08f, 0.46f, 0.5f), 0f, 0.3f),
                CloserVinyl = LoadOrCreateMaterial(shader, "CloserVinyl", new Color(0.46f, 0.39f, 0.32f), 0.03f, 0.86f, vinylNoise, 0.18f),
                CloserApron = LoadOrCreateMaterial(shader, "CloserApron", new Color(0.23f, 0.105f, 0.075f), 0f, 0.34f)
            };
        }

        private static MaterialSet LoadExistingMaterials()
        {
            return new MaterialSet
            {
                StoreFloor = LoadMaterial("StoreFloor"),
                ShelfMetal = LoadMaterial("ShelfMetal"),
                ProductCardboard = LoadMaterial("ProductCardboard"),
                SodaCanMetal = LoadMaterial("SodaCanMetal"),
                BatteryPlastic = LoadMaterial("BatteryPlastic"),
                TinyfolkFabric = LoadMaterial("TinyfolkFabric"),
                CloserVinyl = LoadMaterial("CloserVinyl"),
                CloserApron = LoadMaterial("CloserApron")
            };
        }

        private static Material LoadMaterial(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{name}.mat");
        }

        private static IEnumerable<Material> EnumerateMaterials(MaterialSet materials)
        {
            yield return materials.StoreFloor;
            yield return materials.ShelfMetal;
            yield return materials.ProductCardboard;
            yield return materials.SodaCanMetal;
            yield return materials.BatteryPlastic;
            yield return materials.TinyfolkFabric;
            yield return materials.CloserVinyl;
            yield return materials.CloserApron;
        }

        private static Texture2D LoadOrCreateVinylNoise()
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(VinylNoisePath);
            if (texture != null)
            {
                return texture;
            }

            const int size = 32;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "CloserVinylNoise",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[size * size];
            var random = new System.Random(551);
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = 0.5f + (float)(random.NextDouble() - 0.5) * 0.12f;
                float y = 0.5f + (float)(random.NextDouble() - 0.5) * 0.12f;
                pixels[i] = new Color(x, y, 1f, 1f);
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            AssetDatabase.CreateAsset(texture, VinylNoisePath);
            return texture;
        }

        private static Material LoadOrCreateMaterial(
            Shader shader,
            string name,
            Color baseColor,
            float metallic,
            float smoothness,
            Texture2D normal = null,
            float normalScale = 0f)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", baseColor);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", normalScale);
                material.EnableKeyword("_NORMALMAP");
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static MaterialRemapResult ConfigureAndRemapModel(MaterialSet materials)
        {
            ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null)
            {
                throw new FileNotFoundException("Visual target ModelImporter was not found.", FbxPath);
            }

            string[] importedNames = AssetDatabase.LoadAllAssetsAtPath(FbxPath)
                .OfType<Material>()
                .Select(material => material.name)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            string[] sourceNames = importedNames.Length > 0 ? importedNames : KnownSourceMaterialNames;

            importer.globalScale = 1f;
            importer.useFileUnits = true;
            importer.bakeAxisConversion = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.importBlendShapes = false;
            importer.preserveHierarchy = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

            var unmapped = new List<string>();
            int remapped = 0;
            foreach (string sourceName in sourceNames)
            {
                Material destination = ResolveMaterial(sourceName, materials);
                if (destination == null)
                {
                    unmapped.Add(sourceName);
                    continue;
                }

                var identifier = new AssetImporter.SourceAssetIdentifier(typeof(Material), sourceName);
                importer.AddRemap(identifier, destination);
                remapped++;
            }

            importer.SaveAndReimport();
            return new MaterialRemapResult(sourceNames, remapped, unmapped.ToArray());
        }

        private static Material ResolveMaterial(string sourceName, MaterialSet materials)
        {
            string name = sourceName.ToLowerInvariant();
            if (name.Contains("floor") || name.Contains("grout"))
            {
                return materials.StoreFloor;
            }

            if (name.Contains("shelf") || name.Contains("rail"))
            {
                return materials.ShelfMetal;
            }

            if (name.Contains("canmetal") || name.Contains("canlabel"))
            {
                return materials.SodaCanMetal;
            }

            if (name.Contains("cereal") || name.Contains("product"))
            {
                return materials.ProductCardboard;
            }

            if (name.Contains("battery") || name.Contains("terminal") || name.Contains("darkprint"))
            {
                return materials.BatteryPlastic;
            }

            if (name.Contains("tinyfolk") || name.Contains("pricetag"))
            {
                return materials.TinyfolkFabric;
            }

            if (name.Contains("closerapron"))
            {
                return materials.CloserApron;
            }

            if (name.Contains("closer"))
            {
                return materials.CloserVinyl;
            }

            return null;
        }

        private static GameObject BuildImportedPrefab(GameObject fbxAsset)
        {
            GameObject wrapper = new GameObject("ImportedVisualTarget");
            GameObject fbxInstance = PrefabUtility.InstantiatePrefab(fbxAsset) as GameObject;
            if (fbxInstance == null)
            {
                Object.DestroyImmediate(wrapper);
                throw new InvalidOperationException("Could not instantiate the visual target FBX.");
            }

            fbxInstance.name = "AC_VT_GameplayScale_v02";
            fbxInstance.transform.SetParent(wrapper.transform, false);
            SetIdentity(fbxInstance.transform);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(wrapper, ImportedPrefabPath, out bool success);
            Object.DestroyImmediate(wrapper);
            if (!success || prefab == null)
            {
                throw new IOException($"Failed to create imported visual target prefab: {ImportedPrefabPath}");
            }

            return prefab;
        }

        private static GameObject InstantiateImportedTarget(GameObject prefab, Transform parent)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null)
            {
                throw new InvalidOperationException("Could not instantiate the visual target wrapper prefab.");
            }

            instance.name = "ImportedVisualTarget";
            instance.transform.SetParent(parent, false);
            SetIdentity(instance.transform);
            return instance;
        }

        private static Transform BuildGameplayScaleReference(
            GameObject reference,
            Bounds tinyfolkBounds,
            Material material,
            int playerLayer)
        {
            reference.tag = "Player";
            reference.layer = playerLayer;
            reference.transform.position = new Vector3(
                tinyfolkBounds.max.x + 0.9f,
                tinyfolkBounds.min.y,
                tinyfolkBounds.center.z);

            CharacterController controller = reference.AddComponent<CharacterController>();
            controller.height = GameplayPlayerHeight;
            controller.radius = GameplayPlayerRadius;
            controller.center = new Vector3(0f, GameplayPlayerHeight * 0.5f, 0f);
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 45f;
            controller.skinWidth = 0.03f;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "ActualPlayerCapsule_1p6m";
            visual.layer = playerLayer;
            visual.transform.SetParent(reference.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            visual.transform.localScale = new Vector3(0.6f, 0.8f, 0.6f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = material;

            GameObject target = CreateChild("PlayerCameraTarget", reference.transform);
            target.layer = playerLayer;
            target.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            target.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            return target.transform;
        }

        private static Camera BuildGameplayCamera(
            Transform parent,
            Transform target,
            int collisionMask)
        {
            GameObject mainCameraObject = CreateChild("Main Camera", parent);
            mainCameraObject.tag = "MainCamera";
            Camera camera = mainCameraObject.AddComponent<Camera>();
            mainCameraObject.AddComponent<AudioListener>();
            mainCameraObject.AddComponent<CinemachineBrain>();
            camera.fieldOfView = 65f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.02f, 0.025f);

            Vector3 cameraPosition = target.position + new Vector3(0.6f, 0.9f, -4f);
            mainCameraObject.transform.position = cameraPosition;
            mainCameraObject.transform.rotation = Quaternion.LookRotation(
                target.position + Vector3.up * 0.1f - cameraPosition,
                Vector3.up);

            GameObject cinemachineObject = CreateChild("Player Cinemachine Camera", parent);
            cinemachineObject.transform.SetPositionAndRotation(
                cameraPosition,
                mainCameraObject.transform.rotation);
            CinemachineCamera cinemachineCamera = cinemachineObject.AddComponent<CinemachineCamera>();
            cinemachineCamera.Follow = target;
            LensSettings lens = cinemachineCamera.Lens;
            lens.FieldOfView = 65f;
            lens.NearClipPlane = 0.05f;
            lens.FarClipPlane = 200f;
            cinemachineCamera.Lens = lens;

            CinemachineThirdPersonFollow follow =
                cinemachineObject.AddComponent<CinemachineThirdPersonFollow>();
            follow.Damping = new Vector3(0.08f, 0.15f, 0.12f);
            follow.ShoulderOffset = new Vector3(0.45f, -0.25f, 0f);
            follow.VerticalArmLength = 0.25f;
            follow.CameraSide = 0.65f;
            follow.CameraDistance = 4f;
            CinemachineThirdPersonFollow.ObstacleSettings obstacles = follow.AvoidObstacles;
            obstacles.Enabled = true;
            obstacles.CollisionFilter = collisionMask;
            obstacles.IgnoreTag = "Player";
            obstacles.CameraRadius = 0.2f;
            follow.AvoidObstacles = obstacles;
            return camera;
        }

        private static void BuildOpenLighting(Transform parent, Bounds bounds)
        {
            float y = Mathf.Max(bounds.max.y + 1.5f, 9f);
            float floorY = bounds.min.y + 0.5f;
            float xOffset = Mathf.Min(bounds.extents.x * 0.38f, 3.4f);
            float zOffset = Mathf.Min(bounds.extents.z * 0.55f, 8f);
            Color warm = new Color(1f, 0.79f, 0.56f);
            int index = 0;
            foreach (float x in new[] { -xOffset, xOffset })
            {
                foreach (float z in new[] { -zOffset, 0f, zOffset })
                {
                    CreateSpotLight(
                        $"Open_Ceiling_{index + 1:00}",
                        parent,
                        new Vector3(bounds.center.x + x, y, bounds.center.z + z),
                        new Vector3(bounds.center.x + x * 0.55f, floorY, bounds.center.z + z),
                        warm,
                        1100f,
                        Mathf.Max(18f, bounds.size.y + 5f),
                        104f,
                        index % 3 == 0 ? LightShadows.Soft : LightShadows.None);
                    index++;
                }
            }
        }

        private static void BuildClosedLighting(
            Transform parent,
            Bounds overall,
            Vector3 playerPosition,
            Bounds closerBounds,
            bool hasCloser)
        {
            float upperY = Mathf.Max(overall.min.y + 5.5f, 5.5f);
            float zOffset = Mathf.Min(overall.extents.z * 0.55f, 8f);
            Color teal = new Color(0.05f, 0.72f, 0.78f);
            for (int i = -1; i <= 1; i++)
            {
                CreateSpotLight(
                    $"Closed_EmergencyTeal_{i + 2:00}",
                    parent,
                    new Vector3(overall.center.x, upperY, overall.center.z + zOffset * i),
                    new Vector3(overall.center.x, overall.min.y + 0.3f, overall.center.z + zOffset * i),
                    teal,
                    90f,
                    13f,
                    78f,
                    i == 0 ? LightShadows.Soft : LightShadows.None);
            }

            Vector3 closerCenter = hasCloser
                ? closerBounds.center
                : overall.center + new Vector3(0f, 3f, overall.extents.z * 0.7f);
            Vector3 rimPosition = closerCenter + new Vector3(-2.2f, 2f, 2.4f);
            CreateSpotLight(
                "Closed_Closer_RedRim",
                parent,
                rimPosition,
                closerCenter,
                new Color(1f, 0.025f, 0.015f),
                320f,
                14f,
                52f,
                LightShadows.Soft);

            Vector3 playerTarget = playerPosition + Vector3.up * 0.9f;
            CreateSpotLight(
                "Closed_Player_RedSpot",
                parent,
                playerTarget + new Vector3(0.3f, 4.8f, -1.8f),
                playerTarget,
                new Color(1f, 0.04f, 0.025f),
                160f,
                8f,
                27f,
                LightShadows.Soft);

            CreateSpotLight(
                "Closed_Player_OrangeSafety",
                parent,
                playerTarget + new Vector3(-1f, 1.5f, -2.3f),
                playerTarget + Vector3.forward * 0.7f,
                new Color(1f, 0.32f, 0.075f),
                55f,
                7f,
                68f,
                LightShadows.None);
        }

        private static Light CreateSpotLight(
            string name,
            Transform parent,
            Vector3 position,
            Vector3 target,
            Color color,
            float intensity,
            float range,
            float angle,
            LightShadows shadows)
        {
            GameObject lightObject = CreateChild(name, parent);
            lightObject.transform.position = position;
            Vector3 direction = target - position;
            lightObject.transform.rotation = Quaternion.LookRotation(
                direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.down,
                Vector3.up);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.62f;
            light.shadows = shadows;
            light.shadowStrength = 0.72f;
            return light;
        }

        private static VisualTargetSmokeTestData LoadOrCreateData()
        {
            VisualTargetSmokeTestData data =
                AssetDatabase.LoadAssetAtPath<VisualTargetSmokeTestData>(DataPath);
            if (data != null)
            {
                return data;
            }

            data = ScriptableObject.CreateInstance<VisualTargetSmokeTestData>();
            data.name = "VisualTargetSmokeTestData";
            AssetDatabase.CreateAsset(data, DataPath);
            return data;
        }

        private static void PopulateMeasurements(
            VisualTargetSmokeTestData data,
            Transform imported,
            Camera camera,
            MaterialRemapResult remap)
        {
            float tinyfolk = GetNamedHeight(imported, "AC_CHAR_Tinyfolk_Blockout");
            float battery = GetNamedHeight(imported, "AC_PROP_Battery9V_Root");
            float soda = GetNamedHeight(imported, "AC_SCALE_Floor_SodaCan_Body");
            float cereal = GetNamedHeight(imported, "AC_SCALE_Floor_CerealBox");
            float closer = GetNamedHeight(imported, "AC_AI_Closer_Blockout");
            Bounds shelfBounds = CalculateBounds(
                imported,
                transform => GetTransformPath(transform).IndexOf("shelf", StringComparison.OrdinalIgnoreCase) >= 0,
                out bool hasShelf);
            bool shelfFits = hasShelf && AreAllBoundsCornersVisible(camera, shelfBounds);
            data.Configure(
                GameplayPlayerHeight,
                tinyfolk,
                battery,
                soda,
                cereal,
                closer,
                shelfFits,
                remap.SourceNames.Length,
                remap.RemappedCount,
                remap.UnmappedNames);
        }

        private static float GetNamedHeight(Transform root, string exactName)
        {
            Bounds bounds = CalculateNamedBounds(root, exactName, out bool found);
            return found ? bounds.size.y : 0f;
        }

        private static Bounds CalculateNamedBounds(Transform root, string exactName, out bool found)
        {
            Transform named = FindDescendant(root, exactName);
            if (named == null)
            {
                found = false;
                return default;
            }

            return CalculateBounds(named, null, out found);
        }

        private static Bounds CalculateBounds(
            Transform root,
            Func<Transform, bool> filter,
            out bool found)
        {
            found = false;
            Bounds result = default;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (filter != null && !filter(renderer.transform))
                {
                    continue;
                }

                if (!found)
                {
                    result = renderer.bounds;
                    found = true;
                }
                else
                {
                    result.Encapsulate(renderer.bounds);
                }
            }

            return result;
        }

        private static bool AreAllBoundsCornersVisible(Camera camera, Bounds bounds)
        {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            for (int x = 0; x <= 1; x++)
            {
                for (int y = 0; y <= 1; y++)
                {
                    for (int z = 0; z <= 1; z++)
                    {
                        Vector3 corner = new Vector3(
                            x == 0 ? min.x : max.x,
                            y == 0 ? min.y : max.y,
                            z == 0 ? min.z : max.z);
                        Vector3 viewport = camera.WorldToViewportPoint(corner);
                        if (viewport.z <= 0f || viewport.x < 0f || viewport.x > 1f ||
                            viewport.y < 0f || viewport.y > 1f)
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private static string GetTransformPath(Transform transform)
        {
            var names = new Stack<string>();
            Transform current = transform;
            while (current != null)
            {
                names.Push(current.name);
                current = current.parent;
            }

            return string.Join("/", names);
        }

        private static Transform FindDescendant(Transform root, string exactName)
        {
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (string.Equals(transform.name, exactName, StringComparison.Ordinal))
                {
                    return transform;
                }
            }

            return null;
        }

        private static void ValidateSmokeTest(bool showDialog)
        {
            var errors = new List<string>();
            foreach (string folder in RequiredFolders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    errors.Add($"Missing folder: {folder}");
                }
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                errors.Add($"Missing scene: {ScenePath}");
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath) == null)
            {
                errors.Add($"Missing FBX: {FbxPath}");
            }

            foreach (string materialName in RequiredMaterialNames)
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(
                    $"{MaterialsFolder}/{materialName}.mat");
                if (material == null)
                {
                    errors.Add($"Missing material: {materialName}");
                }
                else if (material.shader == null || material.shader.name != "Universal Render Pipeline/Lit")
                {
                    errors.Add($"Material does not use URP/Lit: {materialName}");
                }
            }

            if (errors.Count == 0)
            {
                Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                ValidateScene(scene, errors);
            }

            ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null)
            {
                errors.Add("ModelImporter is unavailable.");
            }
            else
            {
                if (!Mathf.Approximately(importer.globalScale, 1f) || !importer.useFileUnits)
                {
                    errors.Add("FBX import scale is not 1 with file units enabled.");
                }

                if (importer.bakeAxisConversion || !importer.preserveHierarchy ||
                    importer.animationType != ModelImporterAnimationType.None ||
                    importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard ||
                    importer.materialLocation != ModelImporterMaterialLocation.InPrefab)
                {
                    errors.Add(
                        "FBX importer axis, hierarchy, animation, or material settings drifted " +
                        "from the visual-target contract.");
                }

                if (importer.importAnimation || importer.importCameras || importer.importLights ||
                    importer.addCollider || importer.importBlendShapes)
                {
                    errors.Add(
                        "FBX imports animation, cameras, lights, blend shapes, or automatic colliders.");
                }

                var materialMappings = importer.GetExternalObjectMap()
                    .Where(pair => pair.Key.type == typeof(Material))
                    .ToArray();
                if (materialMappings.Length != KnownSourceMaterialNames.Length)
                {
                    errors.Add(
                        $"Expected exactly {KnownSourceMaterialNames.Length} FBX material remaps; " +
                        $"found {materialMappings.Length}.");
                }

                MaterialSet expectedMaterials = LoadExistingMaterials();
                foreach (string sourceName in KnownSourceMaterialNames)
                {
                    Material expected = ResolveMaterial(sourceName, expectedMaterials);
                    var matches = materialMappings
                        .Where(pair => string.Equals(
                            pair.Key.name,
                            sourceName,
                            StringComparison.Ordinal))
                        .ToArray();
                    if (matches.Length != 1 || matches[0].Value != expected)
                    {
                        string actual = matches.Length == 1 && matches[0].Value != null
                            ? matches[0].Value.name
                            : matches.Length == 0 ? "missing" : "duplicated";
                        errors.Add(
                            $"Material remap mismatch for {sourceName}: expected " +
                            $"{expected?.name ?? "<null>"}, actual {actual}.");
                    }
                }
            }

            bool isInBuild = EditorBuildSettings.scenes.Any(
                buildScene => string.Equals(buildScene.path, ScenePath, StringComparison.Ordinal));
            if (isInBuild)
            {
                errors.Add("Smoke-test scene must not be added to Build Settings.");
            }

            string[] dependencies = AssetDatabase.GetDependencies(ScenePath, true);
            if (!dependencies.Contains(FbxPath, StringComparer.Ordinal))
            {
                errors.Add("Smoke-test scene does not depend on the v02 FBX.");
            }

            if (dependencies.Contains(PreviousFbxPath, StringComparer.Ordinal))
            {
                errors.Add("Smoke-test scene still depends on the v01 FBX.");
            }

            if (errors.Count > 0)
            {
                string message = string.Join(Environment.NewLine, errors);
                Debug.LogError($"[VisualTarget] Validation failed:{Environment.NewLine}{message}");
                if (showDialog)
                {
                    EditorUtility.DisplayDialog("Visual Target Validation", message, "Close");
                }

                throw new InvalidOperationException(message);
            }

            const string success = "Visual Target smoke-test validation passed.";
            Debug.Log($"[VisualTarget] {success}");
            if (showDialog)
            {
                EditorUtility.DisplayDialog("Visual Target Validation", success, "Close");
            }
        }

        private static void ValidateScene(Scene scene, List<string> errors)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            GameObject root = roots.SingleOrDefault(gameObject => gameObject.name == "VisualTargetRoot");
            if (root == null)
            {
                errors.Add("VisualTargetRoot is missing or duplicated.");
                return;
            }

            string[] directChildren =
            {
                "ImportedVisualTarget",
                "GameplayScaleReference",
                "OpenLightingRig",
                "ClosedLightingRig",
                "DebugControls"
            };
            foreach (string childName in directChildren)
            {
                int count = Enumerable.Range(0, root.transform.childCount)
                    .Count(index => root.transform.GetChild(index).name == childName);
                if (count != 1)
                {
                    errors.Add($"Expected exactly one direct child named {childName}; found {count}.");
                }
            }

            Transform imported = root.transform.Find("ImportedVisualTarget");
            if (imported != null && !IsIdentity(imported))
            {
                errors.Add("ImportedVisualTarget is not at identity transform.");
            }

            if (imported != null)
            {
                Transform nestedFbx = imported.childCount > 0 ? imported.GetChild(0) : null;
                if (nestedFbx == null || !IsIdentity(nestedFbx))
                {
                    errors.Add("Nested FBX instance is missing or not at identity transform.");
                }
                else
                {
                    Object source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(
                        nestedFbx.gameObject);
                    string sourcePath = AssetDatabase.GetAssetPath(source);
                    if (!string.Equals(sourcePath, FbxPath, StringComparison.Ordinal))
                    {
                        errors.Add($"Nested model is not linked to the target FBX: {sourcePath}");
                    }
                }

                MaterialSet materialSet = LoadExistingMaterials();
                var allowedMaterials = new HashSet<Material>(
                    EnumerateMaterials(materialSet).Where(material => material != null));
                string[] unexpectedMaterials = imported
                    .GetComponentsInChildren<Renderer>(true)
                    .SelectMany(renderer => renderer.sharedMaterials)
                    .Where(material => material == null || !allowedMaterials.Contains(material))
                    .Select(material => material != null ? material.name : "<null>")
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray();
                if (unexpectedMaterials.Length > 0)
                {
                    errors.Add(
                        "Imported renderers use materials outside the approved eight: " +
                        string.Join(", ", unexpectedMaterials));
                }
            }

            Transform reference = root.transform.Find("GameplayScaleReference");
            CharacterController controller = reference != null
                ? reference.GetComponent<CharacterController>()
                : null;
            if (controller == null || !Mathf.Approximately(controller.height, GameplayPlayerHeight) ||
                !Mathf.Approximately(controller.radius, GameplayPlayerRadius) ||
                reference.localScale != Vector3.one)
            {
                errors.Add(
                    "GameplayScaleReference does not match the real CharacterController dimensions " +
                    "at unit Transform scale.");
            }
            else
            {
                int playerLayer = LayerMask.NameToLayer("AC_Player");
                if (!reference.CompareTag("Player") || reference.gameObject.layer != playerLayer)
                {
                    errors.Add("GameplayScaleReference does not use the real Player tag/layer.");
                }
            }

            string[] forbidden =
            {
                "PlayerMotor",
                "PlayerController",
                "CarryableObject",
                "AuditorBrain",
                "NavMeshAgent",
                "StockLedger",
                "StorePhaseDirector"
            };
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                if (component != null && forbidden.Contains(component.GetType().Name))
                {
                    errors.Add($"Forbidden gameplay component in smoke scene: {component.GetType().Name}");
                }
            }

            VisualTargetLightingPreview preview = root.GetComponentInChildren<VisualTargetLightingPreview>(true);
            if (preview == null)
            {
                errors.Add("VisualTargetLightingPreview is missing.");
            }

            Camera camera = root.GetComponentInChildren<Camera>(true);
            CinemachineThirdPersonFollow follow =
                root.GetComponentInChildren<CinemachineThirdPersonFollow>(true);
            if (camera == null || !Mathf.Approximately(camera.fieldOfView, 65f) ||
                !Mathf.Approximately(camera.nearClipPlane, 0.05f) ||
                !Mathf.Approximately(camera.farClipPlane, 200f))
            {
                errors.Add("Game camera lens does not match the real gameplay camera.");
            }

            if (follow == null || !Mathf.Approximately(follow.CameraDistance, 4f) ||
                follow.ShoulderOffset != new Vector3(0.45f, -0.25f, 0f) ||
                !Mathf.Approximately(follow.VerticalArmLength, 0.25f))
            {
                errors.Add("Cinemachine follow settings do not match the real gameplay camera.");
            }
            else
            {
                int playerLayer = LayerMask.NameToLayer("AC_Player");
                int expectedCollisionMask = ~(1 << playerLayer);
                if (follow.AvoidObstacles.CollisionFilter.value != expectedCollisionMask)
                {
                    errors.Add("Cinemachine collision mask includes the real Player layer.");
                }
            }

            if (imported != null)
            {
                float tinyfolkHeight = GetNamedHeight(imported, "AC_CHAR_Tinyfolk_Blockout");
                float batteryHeight = GetNamedHeight(imported, "AC_PROP_Battery9V_Root");
                float sodaCanHeight = GetNamedHeight(imported, "AC_SCALE_Floor_SodaCan_Body");
                float cerealBoxHeight = GetNamedHeight(imported, "AC_SCALE_Floor_CerealBox");
                float closerHeight = GetNamedHeight(imported, "AC_AI_Closer_Blockout");
                ValidateScaleTarget(
                    errors,
                    "Tinyfolk",
                    tinyfolkHeight / GameplayPlayerHeight,
                    TinyfolkTargetRatio);
                ValidateScaleTarget(
                    errors,
                    "Battery",
                    batteryHeight / GameplayPlayerHeight,
                    BatteryTargetRatio);
                ValidateScaleTarget(
                    errors,
                    "Soda Can",
                    sodaCanHeight / GameplayPlayerHeight,
                    SodaCanTargetRatio);
                ValidateScaleTarget(
                    errors,
                    "Cereal Box",
                    cerealBoxHeight / GameplayPlayerHeight,
                    CerealBoxTargetRatio);
                ValidateScaleTarget(
                    errors,
                    "Closer",
                    closerHeight / GameplayPlayerHeight,
                    CloserTargetRatio);

                Bounds shelfBounds = CalculateBounds(
                    imported,
                    transform => GetTransformPath(transform).IndexOf(
                        "shelf",
                        StringComparison.OrdinalIgnoreCase) >= 0,
                    out bool hasShelf);
                if (!hasShelf)
                {
                    errors.Add("Shelf bounds are missing from the visual target.");
                }
                else if (camera != null && AreAllBoundsCornersVisible(camera, shelfBounds))
                {
                    errors.Add("The full shelf fits inside the gameplay camera; the scale read is too wide.");
                }

                bool shelfFits = hasShelf && camera != null &&
                    AreAllBoundsCornersVisible(camera, shelfBounds);
                VisualTargetSmokeTestData data =
                    AssetDatabase.LoadAssetAtPath<VisualTargetSmokeTestData>(DataPath);
                if (data == null)
                {
                    errors.Add("Visual-target measurement data is missing.");
                }
                else
                {
                    ValidateStoredMeasurement(
                        errors,
                        "Tinyfolk",
                        data.BlenderTinyfolkHeight,
                        tinyfolkHeight);
                    ValidateStoredMeasurement(errors, "Battery", data.BatteryHeight, batteryHeight);
                    ValidateStoredMeasurement(errors, "Soda Can", data.SodaCanHeight, sodaCanHeight);
                    ValidateStoredMeasurement(
                        errors,
                        "Cereal Box",
                        data.CerealBoxHeight,
                        cerealBoxHeight);
                    ValidateStoredMeasurement(errors, "Closer", data.CloserHeight, closerHeight);
                    if (!Mathf.Approximately(data.GameplayPlayerHeight, GameplayPlayerHeight) ||
                        data.FullShelfFitsGameCamera != shelfFits ||
                        data.SourceMaterialCount != KnownSourceMaterialNames.Length ||
                        data.RemappedMaterialCount != KnownSourceMaterialNames.Length ||
                        data.UnmappedMaterialNames.Length != 0)
                    {
                        errors.Add(
                            "Serialized visual-target measurement data does not match the v02 scene.");
                    }
                }
            }

            Transform openRig = root.transform.Find("OpenLightingRig");
            Transform closedRig = root.transform.Find("ClosedLightingRig");
            if (openRig == null || openRig.GetComponentsInChildren<Light>(true).Length < 1)
            {
                errors.Add("Open lighting rig has no lights.");
            }

            if (closedRig == null || closedRig.GetComponentsInChildren<Light>(true).Length < 4)
            {
                errors.Add("Closed lighting rig is incomplete.");
            }

            if (openRig != null && !openRig.gameObject.activeSelf)
            {
                errors.Add("Open lighting rig should be active by default.");
            }

            if (closedRig != null && closedRig.gameObject.activeSelf)
            {
                errors.Add("Closed lighting rig should be inactive by default.");
            }
        }

        private static void ValidateScaleTarget(
            ICollection<string> errors,
            string label,
            float actualRatio,
            float targetRatio)
        {
            if (actualRatio <= 0f || float.IsNaN(actualRatio) || float.IsInfinity(actualRatio))
            {
                errors.Add($"{label} bounds are missing or invalid.");
                return;
            }

            float relativeError = VisualTargetScaleVerification.CalculateRelativeError(
                actualRatio,
                targetRatio);
            if (!VisualTargetScaleVerification.IsWithinTolerance(actualRatio, targetRatio))
            {
                errors.Add(
                    $"{label} ratio {actualRatio:0.####}x misses target {targetRatio:0.##}x " +
                    $"by {relativeError * 100f:0.###}% " +
                    $"(allowed ±{VisualTargetScaleVerification.DefaultTolerance * 100f:0.#}%).");
            }
        }

        private static void ValidateStoredMeasurement(
            ICollection<string> errors,
            string label,
            float storedHeight,
            float measuredHeight)
        {
            const float HeightEpsilon = 0.0001f;
            if (Mathf.Abs(storedHeight - measuredHeight) > HeightEpsilon)
            {
                errors.Add(
                    $"Stored {label} height {storedHeight:0.#####}m differs from measured " +
                    $"v02 height {measuredHeight:0.#####}m.");
            }
        }

        private static void LogMeasurements(
            VisualTargetSmokeTestData data,
            MaterialRemapResult remap)
        {
            string unmapped = remap.UnmappedNames.Length == 0
                ? "none"
                : string.Join(", ", remap.UnmappedNames);
            Debug.Log(
                "[VisualTarget] Scale measurements against actual 1.6m CharacterController:\n" +
                FormatScaleMeasurement(
                    "Tinyfolk",
                    data.BlenderTinyfolkHeight,
                    data.TinyfolkToPlayerRatio,
                    TinyfolkTargetRatio) + "\n" +
                FormatScaleMeasurement(
                    "Battery",
                    data.BatteryHeight,
                    data.BatteryToPlayerRatio,
                    BatteryTargetRatio) + "\n" +
                FormatScaleMeasurement(
                    "Soda",
                    data.SodaCanHeight,
                    data.SodaCanToPlayerRatio,
                    SodaCanTargetRatio) + "\n" +
                FormatScaleMeasurement(
                    "Cereal",
                    data.CerealBoxHeight,
                    data.CerealBoxToPlayerRatio,
                    CerealBoxTargetRatio) + "\n" +
                FormatScaleMeasurement(
                    "Closer",
                    data.CloserHeight,
                    data.CloserToPlayerRatio,
                    CloserTargetRatio) + "\n" +
                $"Full shelf fits gameplay camera: {data.FullShelfFitsGameCamera}\n" +
                $"Material remaps: {remap.RemappedCount}/{remap.SourceNames.Length}; unmapped: {unmapped}");
        }

        private static string FormatScaleMeasurement(
            string label,
            float height,
            float actualRatio,
            float targetRatio)
        {
            if (actualRatio <= 0f)
            {
                return $"{label} {height:0.###}m = missing [FAIL]";
            }

            float relativeError = VisualTargetScaleVerification.CalculateRelativeError(
                actualRatio,
                targetRatio);
            string verdict = VisualTargetScaleVerification.IsWithinTolerance(
                actualRatio,
                targetRatio)
                ? "PASS"
                : "FAIL";
            return
                $"{label} {height:0.###}m = {actualRatio:0.####}x " +
                $"(target {targetRatio:0.##}x, error {relativeError * 100f:0.###}%) [{verdict}]";
        }

        private static void RenderPreview(
            Camera camera,
            VisualTargetLightingPreview preview,
            VisualTargetLightingMode mode,
            string path)
        {
            preview.SetMode(mode);
            SynchronizePreviewLights(preview.transform.root, mode);
            DynamicGI.UpdateEnvironment();
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                RenderTexture.active = target;
                camera.Render();
                camera.Render();
                image.ReadPixels(new Rect(0f, 0f, 1280f, 720f), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(image);
            }
        }

        private static void SynchronizePreviewLights(
            Transform visualTargetRoot,
            VisualTargetLightingMode mode)
        {
            Transform openRig = visualTargetRoot.Find("OpenLightingRig");
            Transform closedRig = visualTargetRoot.Find("ClosedLightingRig");
            if (openRig == null || closedRig == null)
            {
                throw new InvalidOperationException(
                    "Visual-target lighting roots are missing during preview rendering.");
            }

            bool showOpen = mode == VisualTargetLightingMode.Open;
            openRig.gameObject.SetActive(showOpen);
            closedRig.gameObject.SetActive(!showOpen);
            foreach (Light light in openRig.GetComponentsInChildren<Light>(true))
            {
                light.enabled = showOpen;
            }

            foreach (Light light in closedRig.GetComponentsInChildren<Light>(true))
            {
                light.enabled = !showOpen;
            }
        }

        private static GameObject CreateChild(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        private static void SetIdentity(Transform transform)
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
        }

        private static bool IsIdentity(Transform transform)
        {
            return transform.localPosition == Vector3.zero &&
                   transform.localRotation == Quaternion.identity &&
                   transform.localScale == Vector3.one;
        }

        private sealed class MaterialSet
        {
            public Material StoreFloor;
            public Material ShelfMetal;
            public Material ProductCardboard;
            public Material SodaCanMetal;
            public Material BatteryPlastic;
            public Material TinyfolkFabric;
            public Material CloserVinyl;
            public Material CloserApron;
        }

        private readonly struct MaterialRemapResult
        {
            public MaterialRemapResult(string[] sourceNames, int remappedCount, string[] unmappedNames)
            {
                SourceNames = sourceNames;
                RemappedCount = remappedCount;
                UnmappedNames = unmappedNames;
            }

            public string[] SourceNames { get; }
            public int RemappedCount { get; }
            public string[] UnmappedNames { get; }
        }
    }
}
