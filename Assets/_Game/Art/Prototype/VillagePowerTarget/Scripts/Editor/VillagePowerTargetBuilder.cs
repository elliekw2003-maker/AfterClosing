using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AfterClosing.VillagePowerTarget.Editor
{
    public static class VillagePowerTargetBuilder
    {
        private const string RootPath = "Assets/_Game/Art/Prototype/VillagePowerTarget";
        private const string MaterialsPath = RootPath + "/Materials";
        private const string PrefabsPath = RootPath + "/Prefabs";
        private const string ScenesPath = RootPath + "/Scenes";
        private const string SettingsPath = RootPath + "/Settings";
        private const string PrefabPath = PrefabsPath + "/AC_VillagePowerTarget.prefab";
        private const string ScenePath = ScenesPath + "/VillagePowerTarget_SmokeTest.unity";
        private const string PalettePath = SettingsPath + "/VillagePowerMaterialPalette.asset";
        private const string TargetSettingsPath = SettingsPath + "/VillagePowerTargetSettings.asset";
        private const string VerticalSlicePath = "Assets/_Game/Scenes/VerticalSlice.unity";
        private const int CaptureWidth = 1280;
        private const int CaptureHeight = 720;

        private static readonly string[] RequiredRootChildren =
        {
            "Architecture",
            "Generator",
            "PowerCables",
            "Windows",
            "CentralLight",
            "Elevator",
            "Residents",
            "CameraTarget",
            "VisualBindings"
        };

        [MenuItem("Tools/After Closing/Build Village Power Visual Target")]
        public static void BuildFromMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildTarget();
        }

        [MenuItem("Tools/After Closing/Validate Village Power Visual Target")]
        public static void ValidateFromMenu()
        {
            ValidateOrThrow();
            Debug.Log("[VillagePowerTarget] Validation passed.");
        }

        public static void BuildFromCommandLine()
        {
            BuildTarget();
        }

        public static void ValidateFromCommandLine()
        {
            ValidateOrThrow();
            Debug.Log("[VillagePowerTarget] Command-line validation passed.");
        }

        public static void RenderPreviewsFromCommandLine()
        {
            RenderPreviews();
        }

        public static void BuildAndRenderFromCommandLine()
        {
            BuildTarget();
            RenderPreviews();
        }

        private static void BuildTarget()
        {
            EnsureFolders();

            PlayerMetrics playerMetrics = ReadPlayerMetrics();
            MaterialSet materials = CreateMaterials();
            VillagePowerMaterialPalette palette = LoadOrCreatePalette(materials);
            VillagePowerTargetSettings settings = LoadOrCreateSettings(playerMetrics);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RootBuildResult buildResult = BuildVisualRoot(materials, palette, settings);
            buildResult.Preview.ApplyPowerOffImmediate();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(buildResult.Root, PrefabPath);
            if (prefab == null)
            {
                throw new InvalidOperationException($"Failed to save prefab at {PrefabPath}.");
            }

            UnityEngine.Object.DestroyImmediate(buildResult.Root);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            // Unity names the prefab asset root after the prefab filename. Keep the smoke-test
            // scene hierarchy aligned with the visual-target contract without changing the asset path.
            instance.name = "AC_VillagePowerTarget_Root";
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one;

            BuildPlayerScaleReference(settings, materials.VillageMetal);
            BuildSceneLighting();
            BuildPreviewCamera(instance.transform.GetChild(7));
            ConfigureRenderSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save scene at {ScenePath}.");
            }

            EditorUtility.SetDirty(palette);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ValidateOrThrow();

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Debug.Log(
                $"[VillagePowerTarget] Built prefab and smoke-test scene. " +
                $"Player reference: {playerMetrics.Height:F2}m x radius {playerMetrics.Radius:F2}m ({playerMetrics.Source}).");
        }

        private static RootBuildResult BuildVisualRoot(
            MaterialSet materials,
            VillagePowerMaterialPalette palette,
            VillagePowerTargetSettings settings)
        {
            var root = new GameObject("AC_VillagePowerTarget_Root");
            Transform architecture = CreateGroup("Architecture", root.transform);
            Transform generator = CreateGroup("Generator", root.transform);
            Transform cables = CreateGroup("PowerCables", root.transform);
            Transform windows = CreateGroup("Windows", root.transform);
            Transform centralLight = CreateGroup("CentralLight", root.transform);
            Transform elevator = CreateGroup("Elevator", root.transform);
            Transform residents = CreateGroup("Residents", root.transform);
            Transform cameraTarget = CreateGroup("CameraTarget", root.transform);
            Transform visualBindingsRoot = CreateGroup("VisualBindings", root.transform);

            cameraTarget.localPosition = new Vector3(0f, 3.4f, 0.25f);
            BuildArchitecture(architecture, materials, settings);
            GeneratorBuildResult generatorResult = BuildGenerator(generator, materials);
            Renderer[] cableRenderers = BuildCables(cables, materials.CableOff);
            WindowBuildResult windowResult = BuildWindows(windows, materials);
            CentralLightBuildResult centralResult = BuildCentralLight(centralLight, materials);
            ElevatorBuildResult elevatorResult = BuildElevator(elevator, materials);
            ResidentBuildResult residentResult = BuildResidents(residents, visualBindingsRoot, materials);
            LightingBuildResult lightingResult = BuildPreviewLighting(visualBindingsRoot);

            VillagePowerVisualBindings bindings = visualBindingsRoot.gameObject.AddComponent<VillagePowerVisualBindings>();
            bindings.Configure(
                generatorResult.BatteryAnchor,
                generatorResult.SparkPoint,
                generatorResult.IndicatorRenderer,
                cableRenderers,
                windowResult.Renderers,
                windowResult.Lights,
                centralResult.Renderer,
                centralResult.Light,
                elevatorResult.DoorLeft,
                elevatorResult.DoorRight,
                elevatorResult.IndicatorRenderer,
                residentResult.Residents,
                residentResult.OffPositions,
                residentResult.OnPositions,
                generatorResult.BodyRenderer,
                generatorResult.IndicatorLight,
                elevatorResult.IndicatorLight,
                generatorResult.SparkRenderer,
                generatorResult.SparkLight,
                elevatorResult.Cab,
                lightingResult.CoolEnvironment,
                lightingResult.WarmEnvironment);

            VillagePowerVisualPreview preview = visualBindingsRoot.gameObject.AddComponent<VillagePowerVisualPreview>();
            preview.Configure(
                bindings,
                palette,
                generatorResult.BatteryUnlockedLocalPosition,
                generatorResult.BatteryLockedLocalPosition,
                0.72f);

            CreateGroup("Controls_1_2_Space_R", visualBindingsRoot);
            return new RootBuildResult(root, preview);
        }

        private static void BuildArchitecture(
            Transform parent,
            MaterialSet materials,
            VillagePowerTargetSettings settings)
        {
            Transform facade = CreateGroup("DollhouseFacade", parent);
            CreatePrimitive("BackWall", PrimitiveType.Cube, facade,
                new Vector3(0f, settings.FacadeHeight * 0.5f, 1.65f),
                new Vector3(settings.FacadeWidth, settings.FacadeHeight, 0.24f), materials.VillageWall);
            CreatePrimitive("Foundation", PrimitiveType.Cube, facade,
                new Vector3(0f, 0.15f, -0.2f), new Vector3(13.2f, 0.3f, 4.2f), materials.VillageWood);
            CreatePrimitive("UpperFloor", PrimitiveType.Cube, facade,
                new Vector3(0f, 3.62f, 0.15f), new Vector3(12.55f, 0.22f, 3f), materials.VillageWood);
            CreatePrimitive("LeftWall", PrimitiveType.Cube, facade,
                new Vector3(-6.28f, 3.6f, 0.15f), new Vector3(0.24f, 7.2f, 3f), materials.VillageWall);
            CreatePrimitive("RightWall", PrimitiveType.Cube, facade,
                new Vector3(6.28f, 3.6f, 0.15f), new Vector3(0.24f, 7.2f, 3f), materials.VillageWall);
            CreatePrimitive("Roof", PrimitiveType.Cube, facade,
                new Vector3(0f, 7.14f, 0.15f), new Vector3(13f, 0.3f, 3.25f), materials.VillageWood);

            CreatePrimitive("Divider_Lower", PrimitiveType.Cube, facade,
                new Vector3(-1.15f, 1.8f, 1.42f), new Vector3(0.17f, 3.45f, 0.32f), materials.VillageWood);
            CreatePrimitive("Divider_Upper_A", PrimitiveType.Cube, facade,
                new Vector3(-3f, 5.35f, 1.42f), new Vector3(0.17f, 3.35f, 0.32f), materials.VillageWood);
            CreatePrimitive("Divider_Upper_B", PrimitiveType.Cube, facade,
                new Vector3(2.2f, 5.35f, 1.42f), new Vector3(0.17f, 3.35f, 0.32f), materials.VillageWood);

            CreatePrimitive("VillageEntrance", PrimitiveType.Cube, facade,
                new Vector3(-5.05f, settings.EntranceHeight * 0.5f, 1.47f),
                new Vector3(1.25f, settings.EntranceHeight, 0.18f), materials.VillageWood);
            CreatePrimitive("EntranceArch", PrimitiveType.Cylinder, facade,
                new Vector3(-5.05f, settings.EntranceHeight, 1.45f),
                new Vector3(0.78f, 0.12f, 0.78f), materials.VillageMetal);

            CreatePrimitive("Floor", PrimitiveType.Cube, parent,
                new Vector3(0f, -0.08f, -0.2f), new Vector3(15f, 0.16f, 5.6f), materials.VillageWood);
            CreatePrimitive("Plaza", PrimitiveType.Cylinder, parent,
                new Vector3(0f, 0.03f, -0.65f), new Vector3(4.8f, 0.06f, 2.5f), materials.VillageMetal);

            Transform stairs = CreateGroup("Stairs", parent);
            for (int index = 0; index < 4; index++)
            {
                CreatePrimitive($"Step_{index + 1:00}", PrimitiveType.Cube, stairs,
                    new Vector3(2.35f, 0.1f + index * 0.16f, 0.95f - index * 0.28f),
                    new Vector3(1.7f, 0.2f + index * 0.02f, 0.55f), materials.VillageWood);
            }
        }

        private static GeneratorBuildResult BuildGenerator(Transform parent, MaterialSet materials)
        {
            parent.localPosition = new Vector3(-3.65f, 0f, -0.65f);
            GameObject body = CreatePrimitive("GeneratorBody", PrimitiveType.Cube, parent,
                new Vector3(0f, 0.8f, 0f), new Vector3(2.5f, 1.6f, 1.5f), materials.GeneratorOff);
            CreatePrimitive("Vent", PrimitiveType.Cylinder, body.transform,
                new Vector3(0f, 0f, -0.52f), new Vector3(0.55f, 0.07f, 0.55f), materials.VillageMetal,
                new Vector3(90f, 0f, 0f));

            CreatePrimitive("BatterySocket", PrimitiveType.Cube, parent,
                new Vector3(0f, 1.18f, -0.82f), new Vector3(1.15f, 0.75f, 0.15f), materials.GeneratorOff);

            Vector3 unlocked = new(0f, 1.18f, -1.38f);
            Vector3 locked = new(0f, 1.18f, -0.94f);
            Transform batteryAnchor = CreateGroup("BatteryVisualAnchor", parent);
            batteryAnchor.localPosition = unlocked;
            GameObject battery = CreatePrimitive("BatteryVisual", PrimitiveType.Cube, batteryAnchor,
                Vector3.zero, new Vector3(0.92f, 0.7f, 0.38f), materials.VillageMetal);
            CreatePrimitive("Terminal_Positive", PrimitiveType.Cylinder, battery.transform,
                new Vector3(-0.2f, 0.55f, 0f), new Vector3(0.15f, 0.12f, 0.15f), materials.VillageMetal);
            CreatePrimitive("Terminal_Negative", PrimitiveType.Cylinder, battery.transform,
                new Vector3(0.2f, 0.5f, 0f), new Vector3(0.11f, 0.08f, 0.11f), materials.VillageMetal);

            GameObject indicator = CreatePrimitive("GeneratorIndicator", PrimitiveType.Sphere, parent,
                new Vector3(0.78f, 1.28f, -0.84f), Vector3.one * 0.18f, materials.GeneratorOff);
            Light indicatorLight = CreatePointLight("IndicatorLight", indicator.transform, Vector3.zero,
                new Color(1f, 0.58f, 0.16f), 32f, 1.8f, LightShadows.None);

            GameObject spark = CreatePrimitive("SparkPoint", PrimitiveType.Sphere, parent,
                new Vector3(-0.52f, 1.18f, -0.96f), Vector3.one * 0.12f, materials.GeneratorOn);
            Light sparkLight = spark.AddComponent<Light>();
            sparkLight.type = LightType.Point;
            sparkLight.color = new Color(1f, 0.74f, 0.28f);
            sparkLight.intensity = 85f;
            sparkLight.range = 2.2f;
            sparkLight.shadows = LightShadows.None;
            spark.SetActive(false);

            return new GeneratorBuildResult(
                body.GetComponent<Renderer>(),
                batteryAnchor,
                indicator.GetComponent<Renderer>(),
                indicatorLight,
                spark.transform,
                spark.GetComponent<Renderer>(),
                sparkLight,
                unlocked,
                locked);
        }

        private static Renderer[] BuildCables(Transform parent, Material material)
        {
            Vector3[] starts =
            {
                new(-3.65f, 0.72f, -0.35f),
                new(-2.85f, 0.72f, 1.38f),
                new(-2.85f, 2.5f, 1.38f),
                new(0f, 2.5f, 1.38f),
                new(3.75f, 2.5f, 1.38f)
            };
            Vector3[] ends =
            {
                new(-2.85f, 0.72f, 1.38f),
                new(-2.85f, 2.5f, 1.38f),
                new(0f, 2.5f, 1.38f),
                new(3.75f, 2.5f, 1.38f),
                new(4.55f, 3.18f, 1.18f)
            };

            var renderers = new Renderer[VillagePowerSequenceDefinition.CableCount];
            for (int index = 0; index < renderers.Length; index++)
            {
                GameObject segment = CreateSegment(
                    $"Cable_{index + 1:00}", parent, starts[index], ends[index], 0.1f, material);
                renderers[index] = segment.GetComponent<Renderer>();
            }

            return renderers;
        }

        private static WindowBuildResult BuildWindows(Transform parent, MaterialSet materials)
        {
            Vector3[] positions =
            {
                new(-4.25f, 5.35f, 1.48f),
                new(-1.95f, 4.55f, 1.48f),
                new(0.2f, 5.55f, 1.48f),
                new(2.45f, 4.6f, 1.48f),
                new(4.45f, 5.45f, 1.48f)
            };

            var renderers = new Renderer[positions.Length];
            var lights = new Light[positions.Length];
            for (int index = 0; index < positions.Length; index++)
            {
                GameObject window = CreatePrimitive($"Window_{index + 1:00}", PrimitiveType.Cube, parent,
                    positions[index], new Vector3(1.35f, 0.96f, 0.14f), materials.WindowOff);
                renderers[index] = window.GetComponent<Renderer>();
                lights[index] = CreatePointLight("WindowLight", window.transform,
                    new Vector3(0f, 0f, -0.45f), new Color(1f, 0.56f, 0.22f), 21f, 2.35f, LightShadows.None);
                CreateWindowFrame(window.transform, materials.VillageWood);
            }

            return new WindowBuildResult(renderers, lights);
        }

        private static CentralLightBuildResult BuildCentralLight(Transform parent, MaterialSet materials)
        {
            GameObject lamp = CreatePrimitive("LampMesh", PrimitiveType.Sphere, parent,
                new Vector3(0f, 2.96f, -0.55f), new Vector3(0.58f, 0.38f, 0.58f), materials.WindowOff);
            CreatePrimitive("LampStem", PrimitiveType.Cylinder, lamp.transform,
                new Vector3(0f, 1.3f, 0f), new Vector3(0.08f, 1.35f, 0.08f), materials.VillageMetal);
            Light light = CreatePointLight("LampLight", parent, lamp.transform.localPosition,
                new Color(1f, 0.61f, 0.25f), 145f, 5.2f, LightShadows.None);
            return new CentralLightBuildResult(lamp.GetComponent<Renderer>(), light);
        }

        private static ElevatorBuildResult BuildElevator(Transform parent, MaterialSet materials)
        {
            parent.localPosition = new Vector3(4.55f, 0f, 0.25f);
            Transform frame = CreateGroup("ElevatorFrame", parent);
            CreatePrimitive("FrameTop", PrimitiveType.Cube, frame,
                new Vector3(0f, 2.3f, -0.25f), new Vector3(2.05f, 0.25f, 0.35f), materials.VillageMetal);
            CreatePrimitive("FrameLeft", PrimitiveType.Cube, frame,
                new Vector3(-0.92f, 1.15f, -0.25f), new Vector3(0.22f, 2.55f, 0.35f), materials.VillageMetal);
            CreatePrimitive("FrameRight", PrimitiveType.Cube, frame,
                new Vector3(0.92f, 1.15f, -0.25f), new Vector3(0.22f, 2.55f, 0.35f), materials.VillageMetal);

            GameObject doorLeft = CreatePrimitive("Door_Left", PrimitiveType.Cube, parent,
                new Vector3(-0.34f, 1.08f, -0.28f), new Vector3(0.66f, 2.16f, 0.16f), materials.VillageMetal);
            GameObject doorRight = CreatePrimitive("Door_Right", PrimitiveType.Cube, parent,
                new Vector3(0.34f, 1.08f, -0.28f), new Vector3(0.66f, 2.16f, 0.16f), materials.VillageMetal);
            GameObject cab = CreatePrimitive("ElevatorCab", PrimitiveType.Cube, parent,
                new Vector3(0f, 1.1f, 0.22f), new Vector3(1.55f, 2.2f, 1.25f), materials.VillageWood);
            GameObject indicator = CreatePrimitive("ElevatorIndicator", PrimitiveType.Cube, parent,
                new Vector3(0f, 2.58f, -0.32f), new Vector3(0.48f, 0.22f, 0.12f), materials.ElevatorIndicatorOff);
            Light indicatorLight = CreatePointLight("IndicatorLight", indicator.transform, Vector3.zero,
                new Color(0.72f, 1f, 0.42f), 25f, 1.6f, LightShadows.None);

            return new ElevatorBuildResult(
                doorLeft.transform,
                doorRight.transform,
                cab.transform,
                indicator.GetComponent<Renderer>(),
                indicatorLight);
        }

        private static ResidentBuildResult BuildResidents(
            Transform parent,
            Transform bindingsRoot,
            MaterialSet materials)
        {
            Vector3[] offPositions =
            {
                new(-2.55f, 0.8f, 1.22f),
                new(0.45f, 0.8f, 1.22f),
                new(2.75f, 0.8f, 1.22f)
            };
            Vector3[] onPositions =
            {
                new(-1.25f, 0.8f, -0.82f),
                new(0f, 0.8f, -1.05f),
                new(1.25f, 0.8f, -0.82f)
            };

            var residents = new Transform[VillagePowerSequenceDefinition.ResidentCount];
            Transform markerRoot = CreateGroup("ResidentPositionMarkers", bindingsRoot);
            var offMarkers = new Transform[residents.Length];
            var onMarkers = new Transform[residents.Length];

            for (int index = 0; index < residents.Length; index++)
            {
                GameObject resident = CreatePrimitive($"Resident_{index + 1:00}", PrimitiveType.Capsule, parent,
                    offPositions[index], new Vector3(0.48f, 0.8f, 0.48f),
                    index == 1 ? materials.VillageWall : materials.VillageWood);
                residents[index] = resident.transform;
                offMarkers[index] = CreateMarker($"ResidentOff_{index + 1:00}", markerRoot, offPositions[index]);
                onMarkers[index] = CreateMarker($"ResidentOn_{index + 1:00}", markerRoot, onPositions[index]);
            }

            return new ResidentBuildResult(residents, offMarkers, onMarkers);
        }

        private static LightingBuildResult BuildPreviewLighting(Transform parent)
        {
            Transform offRig = CreateGroup("OffLightingRig", parent);
            Light cool = CreateSpotLight(
                "CoolAmbient", offRig, new Vector3(0f, 6.5f, -5.5f), new Vector3(0f, 2.8f, 0f),
                new Color(0.18f, 0.48f, 0.62f), 85f, 14f, 88f, LightShadows.Soft);

            Transform onRig = CreateGroup("OnLightingRig", parent);
            Light warmLeft = CreateSpotLight(
                "WarmVillageFill_Left", onRig, new Vector3(-3.2f, 5.5f, -3.2f), new Vector3(-1.2f, 2.4f, 0f),
                new Color(1f, 0.56f, 0.23f), 52f, 9f, 78f, LightShadows.Soft);
            Light warmRight = CreateSpotLight(
                "WarmVillageFill_Right", onRig, new Vector3(3.3f, 5.2f, -2.6f), new Vector3(1.4f, 2.5f, 0f),
                new Color(1f, 0.72f, 0.38f), 44f, 9f, 75f, LightShadows.None);
            warmLeft.enabled = false;
            warmRight.enabled = false;
            return new LightingBuildResult(cool, new[] { warmLeft, warmRight });
        }

        private static void BuildPlayerScaleReference(VillagePowerTargetSettings settings, Material material)
        {
            var root = new GameObject("GameplayScaleReference");
            root.transform.position = new Vector3(-6.05f, 0f, -1.25f);
            CharacterController controller = root.AddComponent<CharacterController>();
            controller.height = settings.PlayerHeight;
            controller.radius = settings.PlayerRadius;
            controller.center = Vector3.up * settings.PlayerHeight * 0.5f;
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.03f;
            controller.enabled = false;

            GameObject capsule = CreatePrimitive("Player_CharacterController_1p6m", PrimitiveType.Capsule, root.transform,
                Vector3.up * settings.PlayerHeight * 0.5f,
                new Vector3(settings.PlayerRadius * 2f, settings.PlayerHeight * 0.5f, settings.PlayerRadius * 2f),
                material);
            VillagePowerScaleReference scaleReference = root.AddComponent<VillagePowerScaleReference>();
            scaleReference.Configure(settings, capsule.GetComponent<Renderer>());
        }

        private static void BuildSceneLighting()
        {
            var rig = new GameObject("PresentationEnvironment");
            var directionalObject = new GameObject("CoolStoreDirectional");
            directionalObject.transform.SetParent(rig.transform, false);
            directionalObject.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            Light directional = directionalObject.AddComponent<Light>();
            directional.type = LightType.Directional;
            directional.color = new Color(0.42f, 0.54f, 0.68f);
            directional.intensity = 0.28f;
            directional.shadows = LightShadows.Soft;
            directional.shadowStrength = 0.72f;
        }

        private static void BuildPreviewCamera(Transform cameraTarget)
        {
            var cameraObject = new GameObject("PreviewCamera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(2.6f, 5f, -10.5f);
            cameraObject.transform.rotation = LookAtRotation(cameraObject.transform.position, cameraTarget.position);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 65f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            camera.allowHDR = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.02f, 0.032f);
        }

        private static void ConfigureRenderSettings()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.055f, 0.08f, 0.11f);
            RenderSettings.ambientEquatorColor = new Color(0.028f, 0.038f, 0.05f);
            RenderSettings.ambientGroundColor = new Color(0.012f, 0.016f, 0.022f);
            RenderSettings.ambientIntensity = 0.85f;
            RenderSettings.fog = false;
        }

        private static MaterialSet CreateMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP/Lit shader was not found.");
            }

            return new MaterialSet
            {
                VillageWall = LoadOrCreateMaterial(shader, "VillageWall", new Color(0.46f, 0.31f, 0.25f), 0f, 0.26f),
                VillageWood = LoadOrCreateMaterial(shader, "VillageWood", new Color(0.31f, 0.16f, 0.09f), 0f, 0.3f),
                VillageMetal = LoadOrCreateMaterial(shader, "VillageMetal", new Color(0.23f, 0.27f, 0.28f), 0.62f, 0.56f),
                CableOff = LoadOrCreateMaterial(shader, "CableOff", new Color(0.075f, 0.052f, 0.035f), 0.08f, 0.34f),
                CableOn = LoadOrCreateMaterial(shader, "CableOn", new Color(0.72f, 0.31f, 0.055f), 0.08f, 0.48f,
                    new Color(1f, 0.46f, 0.07f) * 2.4f),
                WindowOff = LoadOrCreateMaterial(shader, "WindowOff", new Color(0.025f, 0.045f, 0.065f), 0.12f, 0.48f),
                WindowOn = LoadOrCreateMaterial(shader, "WindowOn", new Color(0.72f, 0.34f, 0.09f), 0.05f, 0.55f,
                    new Color(1f, 0.42f, 0.08f) * 2.8f),
                GeneratorOff = LoadOrCreateMaterial(shader, "GeneratorOff", new Color(0.075f, 0.12f, 0.13f), 0.52f, 0.44f),
                GeneratorOn = LoadOrCreateMaterial(shader, "GeneratorOn", new Color(0.22f, 0.13f, 0.06f), 0.35f, 0.58f,
                    new Color(1f, 0.5f, 0.08f) * 1.35f),
                ElevatorIndicatorOff = LoadOrCreateMaterial(shader, "ElevatorIndicatorOff", new Color(0.025f, 0.07f, 0.045f), 0.25f, 0.45f),
                ElevatorIndicatorOn = LoadOrCreateMaterial(shader, "ElevatorIndicatorOn", new Color(0.58f, 0.95f, 0.3f), 0.25f, 0.55f,
                    new Color(0.4f, 1f, 0.2f) * 3.5f)
            };
        }

        private static Material LoadOrCreateMaterial(
            Shader shader,
            string name,
            Color baseColor,
            float metallic,
            float smoothness,
            Color? emission = null)
        {
            string path = $"{MaterialsPath}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", baseColor);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static VillagePowerMaterialPalette LoadOrCreatePalette(MaterialSet materials)
        {
            VillagePowerMaterialPalette palette =
                AssetDatabase.LoadAssetAtPath<VillagePowerMaterialPalette>(PalettePath);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<VillagePowerMaterialPalette>();
                AssetDatabase.CreateAsset(palette, PalettePath);
            }

            palette.Configure(
                materials.VillageWall,
                materials.VillageWood,
                materials.VillageMetal,
                materials.CableOff,
                materials.CableOn,
                materials.WindowOff,
                materials.WindowOn,
                materials.GeneratorOff,
                materials.GeneratorOn,
                materials.ElevatorIndicatorOff,
                materials.ElevatorIndicatorOn);
            EditorUtility.SetDirty(palette);
            return palette;
        }

        private static VillagePowerTargetSettings LoadOrCreateSettings(PlayerMetrics playerMetrics)
        {
            VillagePowerTargetSettings settings =
                AssetDatabase.LoadAssetAtPath<VillagePowerTargetSettings>(TargetSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<VillagePowerTargetSettings>();
                AssetDatabase.CreateAsset(settings, TargetSettingsPath);
            }

            settings.Configure(playerMetrics.Height, playerMetrics.Radius, playerMetrics.Source);
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static PlayerMetrics ReadPlayerMetrics()
        {
            Scene scene = SceneManager.GetSceneByPath(VerticalSlicePath);
            bool openedForRead = !scene.IsValid() || !scene.isLoaded;
            if (openedForRead)
            {
                scene = EditorSceneManager.OpenScene(VerticalSlicePath, OpenSceneMode.Additive);
            }

            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    CharacterController[] controllers = root.GetComponentsInChildren<CharacterController>(true);
                    foreach (CharacterController controller in controllers)
                    {
                        if (controller.gameObject.CompareTag("Player"))
                        {
                            return new PlayerMetrics(
                                controller.height,
                                controller.radius,
                                "VerticalSlice/Player scene-authored CharacterController (no Player prefab exists)");
                        }
                    }
                }
            }
            finally
            {
                if (openedForRead)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            Debug.LogWarning("[VillagePowerTarget] Player CharacterController was not found; using locked 1.6m reference.");
            return new PlayerMetrics(1.6f, 0.3f, "Locked gameplay scale fallback");
        }

        private static void RenderPreviews()
        {
            if (!File.Exists(ScenePath))
            {
                throw new FileNotFoundException("Village Power smoke-test scene has not been built.", ScenePath);
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            VillagePowerVisualPreview preview = UnityEngine.Object.FindFirstObjectByType<VillagePowerVisualPreview>();
            Camera camera = Camera.main;
            if (preview == null || camera == null)
            {
                throw new InvalidOperationException("Smoke-test scene is missing its preview component or Main Camera.");
            }

            DirectoryInfo projectDirectory = Directory.GetParent(Application.dataPath);
            if (projectDirectory == null)
            {
                throw new InvalidOperationException("Could not resolve the Unity project directory for captures.");
            }

            string outputDirectory = Path.Combine(projectDirectory.FullName, "outputs");
            Directory.CreateDirectory(outputDirectory);

            preview.ApplyPowerOffImmediate();
            if (Mathf.Abs(preview.PlaybackSpeed - 1f) > 0.0001f)
            {
                throw new InvalidOperationException("The deliverable preview must use 1.0x playback for the locked seven-second target.");
            }
            Capture(camera, Path.Combine(outputDirectory, "VillagePowerTarget_Off.png"));

            var frames = new (string Name, VillagePowerSequenceStepId Step)[]
            {
                ("01_Battery", VillagePowerSequenceStepId.BatteryLock),
                ("02_Generator", VillagePowerSequenceStepId.GeneratorIndicator),
                ("03_Cables", VillagePowerSequenceStepId.Cable05),
                ("04_Windows", VillagePowerSequenceStepId.Window05),
                ("05_CentralLight", VillagePowerSequenceStepId.CentralLight),
                ("06_Elevator", VillagePowerSequenceStepId.ResidentsMove),
                ("07_Complete", VillagePowerSequenceStepId.Complete)
            };
            Capture(camera, Path.Combine(outputDirectory, "VillagePowerTarget_Sequence_00_Off.png"));
            for (int index = 0; index < frames.Length; index++)
            {
                preview.ApplySequenceThroughStep(frames[index].Step);
                Capture(camera, Path.Combine(outputDirectory,
                    $"VillagePowerTarget_Sequence_{index + 1:00}_{frames[index].Name}.png"));
            }

            preview.ApplyPowerOnImmediate();
            Capture(camera, Path.Combine(outputDirectory, "VillagePowerTarget_On.png"));
            preview.ApplyPowerOffImmediate();
            Debug.Log($"[VillagePowerTarget] Rendered Off, On, and sequence frames to {outputDirectory}.");

            if (scene.isDirty)
            {
                EditorSceneManager.MarkSceneDirty(scene);
            }
        }

        private static void Capture(Camera camera, string path)
        {
            var renderTexture = new RenderTexture(CaptureWidth, CaptureHeight, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 1,
                name = "VillagePowerTargetCapture"
            };
            var texture = new Texture2D(CaptureWidth, CaptureHeight, TextureFormat.RGB24, false, true);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                GL.Clear(true, true, camera.backgroundColor);
                camera.Render();
                texture.ReadPixels(new Rect(0f, 0f, CaptureWidth, CaptureHeight), 0, 0);
                texture.Apply(false, false);
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateOrThrow()
        {
            var issues = new List<string>();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                issues.Add($"Missing prefab: {PrefabPath}");
            }
            else
            {
                if (prefab.transform.localScale != Vector3.one)
                {
                    issues.Add("Prefab root scale must remain 1,1,1.");
                }

                if (prefab.transform.childCount != RequiredRootChildren.Length)
                {
                    issues.Add($"Prefab root has {prefab.transform.childCount} children; expected {RequiredRootChildren.Length}.");
                }

                int compareCount = Mathf.Min(prefab.transform.childCount, RequiredRootChildren.Length);
                for (int index = 0; index < compareCount; index++)
                {
                    if (prefab.transform.GetChild(index).name != RequiredRootChildren[index])
                    {
                        issues.Add($"Root child {index} should be {RequiredRootChildren[index]}.");
                    }
                }

                VillagePowerVisualBindings bindings = prefab.GetComponentInChildren<VillagePowerVisualBindings>(true);
                if (bindings == null)
                {
                    issues.Add("Prefab has no VillagePowerVisualBindings.");
                }
                else
                {
                    foreach (string warning in bindings.CollectConfigurationWarnings())
                    {
                        issues.Add(warning);
                    }
                }

                if (prefab.GetComponentsInChildren<VillagePowerVisualPreview>(true).Length != 1)
                {
                    issues.Add("Prefab must contain exactly one VillagePowerVisualPreview.");
                }
                else
                {
                    VillagePowerVisualPreview preview = prefab.GetComponentInChildren<VillagePowerVisualPreview>(true);
                    if (Mathf.Abs(preview.PlaybackSpeed - 1f) > 0.0001f)
                    {
                        issues.Add("Prefab playback speed must remain 1.0 for the seven-second target.");
                    }
                }
            }

            VillagePowerMaterialPalette palette =
                AssetDatabase.LoadAssetAtPath<VillagePowerMaterialPalette>(PalettePath);
            string paletteReason = string.Empty;
            if (palette == null || !palette.Validate(out paletteReason))
            {
                issues.Add(palette == null ? "Material palette asset is missing." : paletteReason);
            }

            ValidateMaterials(issues, palette);
            VillagePowerTargetSettings settings =
                AssetDatabase.LoadAssetAtPath<VillagePowerTargetSettings>(TargetSettingsPath);
            string settingsReason = string.Empty;
            if (settings == null || !settings.ValidateScaleTargets(out settingsReason))
            {
                issues.Add(settings == null ? "Target settings asset is missing." : settingsReason);
            }

            if (!VillagePowerSequenceDefinition.Validate(out string sequenceReason))
            {
                issues.Add(sequenceReason);
            }

            if (!File.Exists(ScenePath))
            {
                issues.Add($"Missing scene: {ScenePath}");
            }

            if (issues.Count > 0)
            {
                throw new InvalidOperationException(
                    "Village Power visual target validation failed:\n- " + string.Join("\n- ", issues));
            }
        }

        private static void ValidateMaterials(ICollection<string> issues, VillagePowerMaterialPalette palette)
        {
            if (palette == null)
            {
                return;
            }

            Material[] materials =
            {
                palette.VillageWall, palette.VillageWood, palette.VillageMetal,
                palette.CableOff, palette.CableOn, palette.WindowOff, palette.WindowOn,
                palette.GeneratorOff, palette.GeneratorOn,
                palette.ElevatorIndicatorOff, palette.ElevatorIndicatorOn
            };
            foreach (Material material in materials)
            {
                if (material == null || material.shader == null ||
                    material.shader.name != "Universal Render Pipeline/Lit")
                {
                    issues.Add($"Material {material?.name ?? "<null>"} must use URP/Lit.");
                }
            }

            ValidateHdrEmission(issues, palette.CableOn);
            ValidateHdrEmission(issues, palette.WindowOn);
            ValidateHdrEmission(issues, palette.GeneratorOn);
            ValidateHdrEmission(issues, palette.ElevatorIndicatorOn);
        }

        private static void ValidateHdrEmission(ICollection<string> issues, Material material)
        {
            if (material == null || !material.IsKeywordEnabled("_EMISSION") ||
                material.GetColor("_EmissionColor").maxColorComponent <= 1f)
            {
                issues.Add($"Material {material?.name ?? "<null>"} must have HDR emission enabled.");
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/_Game/Art/Prototype", "VillagePowerTarget");
            EnsureFolder(RootPath, "Materials");
            EnsureFolder(RootPath, "Prefabs");
            EnsureFolder(RootPath, "Scenes");
            EnsureFolder(RootPath, "Settings");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static Transform CreateGroup(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = Vector3.zero;
            child.transform.localRotation = Quaternion.identity;
            child.transform.localScale = Vector3.one;
            return child.transform;
        }

        private static Transform CreateMarker(string name, Transform parent, Vector3 position)
        {
            Transform marker = CreateGroup(name, parent);
            marker.position = position;
            return marker;
        }

        private static GameObject CreatePrimitive(
            string name,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            Vector3? localEulerAngles = null)
        {
            GameObject primitive = GameObject.CreatePrimitive(primitiveType);
            primitive.name = name;
            primitive.transform.SetParent(parent, false);
            primitive.transform.localPosition = localPosition;
            primitive.transform.localRotation = Quaternion.Euler(localEulerAngles ?? Vector3.zero);
            primitive.transform.localScale = localScale;
            Collider collider = primitive.GetComponent<Collider>();
            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }

            Renderer renderer = primitive.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            return primitive;
        }

        private static GameObject CreateSegment(
            string name,
            Transform parent,
            Vector3 start,
            Vector3 end,
            float thickness,
            Material material)
        {
            Vector3 delta = end - start;
            GameObject segment = CreatePrimitive(name, PrimitiveType.Cube, parent,
                (start + end) * 0.5f, new Vector3(delta.magnitude, thickness, thickness), material);
            segment.transform.localRotation = Quaternion.FromToRotation(Vector3.right, delta.normalized);
            return segment;
        }

        private static void CreateWindowFrame(Transform window, Material material)
        {
            CreatePrimitive("FrameTop", PrimitiveType.Cube, window,
                new Vector3(0f, 0.45f, -0.1f), new Vector3(1.12f, 0.08f, 0.12f), material);
            CreatePrimitive("FrameBottom", PrimitiveType.Cube, window,
                new Vector3(0f, -0.45f, -0.1f), new Vector3(1.12f, 0.08f, 0.12f), material);
            CreatePrimitive("FrameLeft", PrimitiveType.Cube, window,
                new Vector3(-0.5f, 0f, -0.1f), new Vector3(0.07f, 0.9f, 0.12f), material);
            CreatePrimitive("FrameRight", PrimitiveType.Cube, window,
                new Vector3(0.5f, 0f, -0.1f), new Vector3(0.07f, 0.9f, 0.12f), material);
        }

        private static Light CreatePointLight(
            string name,
            Transform parent,
            Vector3 localPosition,
            Color color,
            float intensity,
            float range,
            LightShadows shadows)
        {
            Transform transform = CreateGroup(name, parent);
            transform.localPosition = localPosition;
            Light light = transform.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows;
            light.shadowStrength = 0.7f;
            return light;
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
            Transform transform = CreateGroup(name, parent);
            transform.position = position;
            transform.rotation = LookAtRotation(position, target);
            Light light = transform.gameObject.AddComponent<Light>();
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

        private static Quaternion LookAtRotation(Vector3 position, Vector3 target)
        {
            Vector3 direction = target - position;
            return Quaternion.LookRotation(
                direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward,
                Vector3.up);
        }

        private readonly struct PlayerMetrics
        {
            public PlayerMetrics(float height, float radius, string source)
            {
                Height = height;
                Radius = radius;
                Source = source;
            }

            public float Height { get; }
            public float Radius { get; }
            public string Source { get; }
        }

        private sealed class MaterialSet
        {
            public Material VillageWall;
            public Material VillageWood;
            public Material VillageMetal;
            public Material CableOff;
            public Material CableOn;
            public Material WindowOff;
            public Material WindowOn;
            public Material GeneratorOff;
            public Material GeneratorOn;
            public Material ElevatorIndicatorOff;
            public Material ElevatorIndicatorOn;
        }

        private readonly struct RootBuildResult
        {
            public RootBuildResult(GameObject root, VillagePowerVisualPreview preview)
            {
                Root = root;
                Preview = preview;
            }

            public GameObject Root { get; }
            public VillagePowerVisualPreview Preview { get; }
        }

        private readonly struct GeneratorBuildResult
        {
            public GeneratorBuildResult(
                Renderer bodyRenderer,
                Transform batteryAnchor,
                Renderer indicatorRenderer,
                Light indicatorLight,
                Transform sparkPoint,
                Renderer sparkRenderer,
                Light sparkLight,
                Vector3 batteryUnlockedLocalPosition,
                Vector3 batteryLockedLocalPosition)
            {
                BodyRenderer = bodyRenderer;
                BatteryAnchor = batteryAnchor;
                IndicatorRenderer = indicatorRenderer;
                IndicatorLight = indicatorLight;
                SparkPoint = sparkPoint;
                SparkRenderer = sparkRenderer;
                SparkLight = sparkLight;
                BatteryUnlockedLocalPosition = batteryUnlockedLocalPosition;
                BatteryLockedLocalPosition = batteryLockedLocalPosition;
            }

            public Renderer BodyRenderer { get; }
            public Transform BatteryAnchor { get; }
            public Renderer IndicatorRenderer { get; }
            public Light IndicatorLight { get; }
            public Transform SparkPoint { get; }
            public Renderer SparkRenderer { get; }
            public Light SparkLight { get; }
            public Vector3 BatteryUnlockedLocalPosition { get; }
            public Vector3 BatteryLockedLocalPosition { get; }
        }

        private readonly struct WindowBuildResult
        {
            public WindowBuildResult(Renderer[] renderers, Light[] lights)
            {
                Renderers = renderers;
                Lights = lights;
            }

            public Renderer[] Renderers { get; }
            public Light[] Lights { get; }
        }

        private readonly struct CentralLightBuildResult
        {
            public CentralLightBuildResult(Renderer renderer, Light light)
            {
                Renderer = renderer;
                Light = light;
            }

            public Renderer Renderer { get; }
            public Light Light { get; }
        }

        private readonly struct ElevatorBuildResult
        {
            public ElevatorBuildResult(
                Transform doorLeft,
                Transform doorRight,
                Transform cab,
                Renderer indicatorRenderer,
                Light indicatorLight)
            {
                DoorLeft = doorLeft;
                DoorRight = doorRight;
                Cab = cab;
                IndicatorRenderer = indicatorRenderer;
                IndicatorLight = indicatorLight;
            }

            public Transform DoorLeft { get; }
            public Transform DoorRight { get; }
            public Transform Cab { get; }
            public Renderer IndicatorRenderer { get; }
            public Light IndicatorLight { get; }
        }

        private readonly struct ResidentBuildResult
        {
            public ResidentBuildResult(Transform[] residents, Transform[] offPositions, Transform[] onPositions)
            {
                Residents = residents;
                OffPositions = offPositions;
                OnPositions = onPositions;
            }

            public Transform[] Residents { get; }
            public Transform[] OffPositions { get; }
            public Transform[] OnPositions { get; }
        }

        private readonly struct LightingBuildResult
        {
            public LightingBuildResult(Light coolEnvironment, Light[] warmEnvironment)
            {
                CoolEnvironment = coolEnvironment;
                WarmEnvironment = warmEnvironment;
            }

            public Light CoolEnvironment { get; }
            public Light[] WarmEnvironment { get; }
        }
    }
}
