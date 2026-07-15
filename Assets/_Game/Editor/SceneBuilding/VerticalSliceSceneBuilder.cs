using System;
using System.Collections.Generic;
using System.IO;
using AfterClosing.AI;
using AfterClosing.Gameplay.Cameras;
using AfterClosing.Gameplay.Classification;
using AfterClosing.Gameplay.Debugging;
using AfterClosing.Gameplay.Input;
using AfterClosing.Gameplay.Interaction;
using AfterClosing.Gameplay.Items;
using AfterClosing.Gameplay.Player;
using AfterClosing.Gameplay.Store;
using AfterClosing.Gameplay.Vehicles;
using AfterClosing.Gameplay.Village;
using AfterClosing.UI;
using TMPro;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AfterClosing.Editor.SceneBuilding
{
    public static class VerticalSliceSceneBuilder
    {
        private const string MenuPath = "Tools/After Closing/Build Vertical Slice Scene";
        private const string GeneratedRootName = "__GeneratedVerticalSlice";
        private const string MaterialRoot = "Assets/_Game/Materials/Prototype";
        private const string StoreScheduleAssetPath =
            "Assets/_Game/Data/StoreSchedules/VerticalSliceSchedule.asset";
        private const string BatteryDefinitionAssetPath =
            "Assets/_Game/Data/Items/Battery9VLarge.asset";
        private const string MiniCartDefinitionAssetPath =
            "Assets/_Game/Data/Items/MiniCart.asset";
        private const string BatteryPrefabAssetPath =
            "Assets/_Game/Prefabs/Items/Battery9VLarge.prefab";
        private const string UnregisteredClassificationAssetPath =
            "Assets/_Game/Data/Classifications/Unregistered.asset";
        private const string DisplayItemClassificationAssetPath =
            "Assets/_Game/Data/Classifications/DisplayItem.asset";
        private const string ReturnItemClassificationAssetPath =
            "Assets/_Game/Data/Classifications/ReturnItem.asset";
        private const string AuditorArchetypeAssetPath =
            "Assets/_Game/Data/AI/AuditorBasic.asset";
        private const string VerticalSliceNavMeshAssetPath =
            "Assets/_Game/Data/AI/VerticalSliceNavMesh.asset";
        private const string PlayerPackagePrefabAssetPath =
            "Assets/_Game/Prefabs/AI/PlayerPackage.prefab";
        private const string GeneratedAssetMarker =
            "afterclosing.generated=vertical-slice;schema=5";

        [MenuItem(MenuPath, priority = 110)]
        public static void BuildFromMenu()
        {
            Build();
        }

        public static void RunFromCommandLine()
        {
            Build();
        }

        public static void Build()
        {
            if (!Application.isBatchMode &&
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[After Closing] Scene build cancelled to preserve unsaved scenes.");
                return;
            }

            InputActionAsset inputActions = LoadAndValidateInputActions();
            EnsureTmpEssentials();
            EnsureMaterialFolder();
            EnsureVerticalSliceSchedule();

            SceneSetup[] previousSetup = Application.isBatchMode
                ? null
                : EditorSceneManager.GetSceneManagerSetup();

            try
            {
                Scene scene = EditorSceneManager.OpenScene(
                    ProjectSetup.AfterClosingProjectPaths.VerticalSliceScene,
                    OpenSceneMode.Single);
                StoreScheduleDefinition storeSchedule =
                    AssetDatabase.LoadAssetAtPath<StoreScheduleDefinition>(StoreScheduleAssetPath);
                if (storeSchedule == null)
                {
                    throw new InvalidOperationException(
                        "Vertical Slice store schedule could not be loaded after opening the scene.");
                }

                BuildSceneContents(scene, inputActions, storeSchedule);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new InvalidOperationException("VerticalSlice scene could not be saved.");
                }

                AssetDatabase.SaveAssets();
                Debug.Log("[After Closing] Vertical Slice scene built successfully.");
            }
            finally
            {
                if (!Application.isBatchMode && previousSetup != null)
                {
                    EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
                }
            }
        }

        private static InputActionAsset LoadAndValidateInputActions()
        {
            AssetDatabase.ImportAsset(
                ProjectSetup.AfterClosingProjectPaths.InputActions,
                ImportAssetOptions.ForceSynchronousImport);
            InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                ProjectSetup.AfterClosingProjectPaths.InputActions);
            if (asset == null)
            {
                throw new InvalidOperationException(
                    "AfterClosingInput.inputactions is missing or could not be imported.");
            }

            InputActionMap map = asset.FindActionMap(AfterClosingInputNames.GameplayMap, false);
            if (map == null)
            {
                throw new InvalidOperationException("The Gameplay action map is missing.");
            }

            string[] requiredActions =
            {
                AfterClosingInputNames.Move,
                AfterClosingInputNames.Look,
                AfterClosingInputNames.Jump,
                AfterClosingInputNames.Sprint,
                AfterClosingInputNames.Crouch,
                AfterClosingInputNames.Interact,
                AfterClosingInputNames.Drop,
                AfterClosingInputNames.CycleLabel,
                AfterClosingInputNames.ApplyLabel
            };
            for (int i = 0; i < requiredActions.Length; i++)
            {
                if (map.FindAction(requiredActions[i], false) == null)
                {
                    throw new InvalidOperationException(
                        "Required input action is missing: " + requiredActions[i] + ".");
                }
            }

            return asset;
        }

        private static void EnsureTmpEssentials()
        {
            const string settingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(settingsPath) != null)
            {
                return;
            }

            UnityEditor.PackageManager.PackageInfo packageInfo =
                UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly);
            if (packageInfo == null || string.IsNullOrEmpty(packageInfo.resolvedPath))
            {
                throw new InvalidOperationException(
                    "The package containing TextMesh Pro could not be resolved.");
            }

            string packagePath = Path.Combine(
                packageInfo.resolvedPath,
                "Package Resources",
                "TMP Essential Resources.unitypackage");
            if (!File.Exists(packagePath))
            {
                throw new FileNotFoundException(
                    "TMP Essential Resources package was not found.",
                    packagePath);
            }

            AssetDatabase.ImportPackage(packagePath, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(settingsPath) == null)
            {
                throw new InvalidOperationException("TMP Essential Resources could not be imported.");
            }
        }

        private static void EnsureMaterialFolder()
        {
            if (AssetDatabase.IsValidFolder(MaterialRoot))
            {
                return;
            }

            string guid = AssetDatabase.CreateFolder("Assets/_Game/Materials", "Prototype");
            string createdPath = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.Equals(createdPath, MaterialRoot, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Prototype material folder could not be created.");
            }
        }

        private static StoreScheduleDefinition EnsureVerticalSliceSchedule()
        {
            StoreScheduleDefinition existing =
                AssetDatabase.LoadAssetAtPath<StoreScheduleDefinition>(StoreScheduleAssetPath);
            if (existing != null)
            {
                return existing;
            }

            var schedule = ScriptableObject.CreateInstance<StoreScheduleDefinition>();
            schedule.name = "VerticalSliceSchedule";
            schedule.ConfigurePrototypeDefaults();
            AssetDatabase.CreateAsset(schedule, StoreScheduleAssetPath);
            EditorUtility.SetDirty(schedule);
            AssetDatabase.SaveAssets();
            StoreScheduleDefinition imported =
                AssetDatabase.LoadAssetAtPath<StoreScheduleDefinition>(StoreScheduleAssetPath);
            if (imported == null)
            {
                throw new InvalidOperationException(
                    "Vertical Slice store schedule could not be imported after creation.");
            }

            return imported;
        }

        private static ItemDefinition EnsureItemDefinition(
            string assetPath,
            string id,
            string displayName,
            ItemSizeClass sizeClass,
            float visualMass,
            ItemCategory category,
            bool canEnterInventory,
            bool canReceiveLabel,
            bool isMissionItem)
        {
            ItemDefinition existing = AssetDatabase.LoadAssetAtPath<ItemDefinition>(assetPath);
            if (existing != null)
            {
                if (!string.Equals(existing.Id, id, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "Prototype item ID mismatch at " + assetPath + ". Expected " + id + ".");
                }

                existing.Configure(
                    id,
                    displayName,
                    sizeClass,
                    visualMass,
                    category,
                    canEnterInventory,
                    canReceiveLabel,
                    isMissionItem,
                    existing.WorldPrefab);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }

            var definition = ScriptableObject.CreateInstance<ItemDefinition>();
            definition.name = Path.GetFileNameWithoutExtension(assetPath);
            definition.Configure(
                id,
                displayName,
                sizeClass,
                visualMass,
                category,
                canEnterInventory,
                canReceiveLabel,
                isMissionItem);
            AssetDatabase.CreateAsset(definition, assetPath);
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            ItemDefinition imported = AssetDatabase.LoadAssetAtPath<ItemDefinition>(assetPath);
            if (imported == null)
            {
                throw new InvalidOperationException(
                    "Prototype item definition could not be imported: " + assetPath + ".");
            }

            return imported;
        }

        private static ClassificationDefinition EnsureClassificationDefinition(
            string assetPath,
            string id,
            AfterClosing.Core.State.ClassificationType type,
            string displayName,
            float defaultDuration,
            StoreMerchandiseCategory category,
            bool allowsEmployeeArea,
            bool canBeCollectedByRecoveryCart,
            bool canBePlacedOnDisplay,
            float invalidSuspicionAmount,
            ClassificationDestinationType destination)
        {
            ClassificationDefinition existing =
                AssetDatabase.LoadAssetAtPath<ClassificationDefinition>(assetPath);
            if (existing != null)
            {
                if (!string.Equals(existing.Id, id, StringComparison.Ordinal) ||
                    existing.Type != type)
                {
                    throw new InvalidOperationException(
                        "Prototype classification mismatch at " + assetPath + ".");
                }

                existing.Configure(
                    id,
                    type,
                    displayName,
                    defaultDuration,
                    category,
                    allowsEmployeeArea,
                    canBeCollectedByRecoveryCart,
                    canBePlacedOnDisplay,
                    invalidSuspicionAmount,
                    destination,
                    existing.Icon);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }

            var definition = ScriptableObject.CreateInstance<ClassificationDefinition>();
            definition.name = Path.GetFileNameWithoutExtension(assetPath);
            definition.Configure(
                id,
                type,
                displayName,
                defaultDuration,
                category,
                allowsEmployeeArea,
                canBeCollectedByRecoveryCart,
                canBePlacedOnDisplay,
                invalidSuspicionAmount,
                destination);
            AssetDatabase.CreateAsset(definition, assetPath);
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            ClassificationDefinition imported =
                AssetDatabase.LoadAssetAtPath<ClassificationDefinition>(assetPath);
            if (imported == null)
            {
                throw new InvalidOperationException(
                    "Prototype classification could not be imported: " + assetPath + ".");
            }

            return imported;
        }

        private static AIArchetypeDefinition EnsureAuditorArchetype()
        {
            AIArchetypeDefinition definition =
                AssetDatabase.LoadAssetAtPath<AIArchetypeDefinition>(AuditorArchetypeAssetPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<AIArchetypeDefinition>();
                definition.name = "AuditorBasic";
                AssetDatabase.CreateAsset(definition, AuditorArchetypeAssetPath);
                definition.Configure(
                    "auditor_basic",
                    patrolSpeed: 2.25f,
                    approachSpeed: 3.5f,
                    transportSpeed: 1.75f,
                    visionDistance: 12f,
                    visionAngle: 100f,
                    hearingSensitivity: 1f,
                    perceptionInterval: 0.1f,
                    noiseMemoryDuration: 5f,
                    scanDuration: 1.25f,
                    captureDistance: 1.25f,
                    captureDuration: 0.8f,
                    investigateDuration: 4f,
                    inspectMismatchDuration: 3f,
                    searchDuration: 6f,
                    returnToRouteTimeout: 8f);
                EditorUtility.SetDirty(definition);
                AssetDatabase.SaveAssets();
                MarkGeneratedAsset(AuditorArchetypeAssetPath);
            }

            if (!string.Equals(definition.Id, "auditor_basic", StringComparison.Ordinal) ||
                definition.PatrolSpeed <= 0f || definition.ApproachSpeed <= 0f ||
                definition.TransportSpeed <= 0f || definition.VisionDistance <= 0f ||
                definition.ScanDuration <= 0f || definition.CaptureDistance <= 0f)
            {
                throw new InvalidOperationException(
                    "Prototype auditor definition is invalid at " +
                    AuditorArchetypeAssetPath +
                    ". Existing designer tuning is never overwritten by the scene builder.");
            }

            return definition;
        }

        private static GameObject EnsureBatteryPrefab(
            ItemDefinition definition,
            int carryableLayer,
            int interactableLayer,
            Material bodyMaterial,
            Material handleMaterial)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(
                BatteryPrefabAssetPath);
            if (existing != null)
            {
                WorldItem worldItem = existing.GetComponent<WorldItem>();
                CarryableObject carryable = existing.GetComponent<CarryableObject>();
                if (worldItem == null || carryable == null ||
                    carryable.Body == null || carryable.Handles.Count < 2 ||
                    worldItem.Definition != definition)
                {
                    throw new InvalidOperationException(
                        "Existing battery prefab is not a valid prototype asset and will not be overwritten: " +
                        BatteryPrefabAssetPath + ".");
                }

                definition.AssignWorldPrefab(existing);
                EditorUtility.SetDirty(definition);
                AssetDatabase.SaveAssets();
                return existing;
            }

            GameObject temporary = CreateBatteryObject(
                "Battery9VLarge",
                null,
                definition,
                carryableLayer,
                interactableLayer,
                bodyMaterial,
                handleMaterial);
            temporary.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                temporary,
                BatteryPrefabAssetPath);
            UnityEngine.Object.DestroyImmediate(temporary);
            if (prefab == null)
            {
                throw new InvalidOperationException("Battery prefab could not be generated.");
            }

            definition.AssignWorldPrefab(prefab);
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            MarkGeneratedAsset(BatteryPrefabAssetPath);
            return AssetDatabase.LoadAssetAtPath<GameObject>(BatteryPrefabAssetPath);
        }

        private static GameObject EnsurePlayerPackagePrefab(
            int interactableLayer,
            Material packageMaterial)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(
                PlayerPackagePrefabAssetPath);
            if (existing != null && IsCurrentPlayerPackagePrefab(existing))
            {
                return existing;
            }

            if (existing != null && !IsLegacyGeneratedPlayerPackagePrefab(existing))
            {
                throw new InvalidOperationException(
                    "Existing player package prefab is not an AfterClosing legacy generated asset and will not be overwritten: " +
                    PlayerPackagePrefabAssetPath + ".");
            }

            var temporary = new GameObject("PlayerPackage");
            temporary.layer = interactableLayer;
            var collider = temporary.AddComponent<BoxCollider>();
            collider.size = new Vector3(1.05f, 1.65f, 0.9f);
            collider.center = new Vector3(0f, 0.825f, 0f);

            var occupantAnchorObject = new GameObject("Occupant Anchor");
            occupantAnchorObject.transform.SetParent(temporary.transform, false);
            occupantAnchorObject.transform.localPosition = Vector3.zero;

            var releaseAnchorObject = new GameObject("Release Anchor");
            releaseAnchorObject.transform.SetParent(temporary.transform, false);
            releaseAnchorObject.transform.localPosition = new Vector3(1.15f, 0f, 0f);

            GameObject visual = CreatePrimitive(
                "Transparent Package Visual",
                PrimitiveType.Cube,
                temporary.transform,
                new Vector3(0f, 0.825f, 0f),
                new Vector3(1.05f, 1.65f, 0.9f),
                Quaternion.identity,
                packageMaterial);
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());

            PlayerPackage package = temporary.AddComponent<PlayerPackage>();
            package.Configure(
                occupantAnchorObject.transform,
                releaseAnchorObject.transform);
            PackageRescueInteractable rescue =
                temporary.AddComponent<PackageRescueInteractable>();
            rescue.Configure(package, rescueDuration: 1.25f);
            SetLayerRecursively(temporary, interactableLayer);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                temporary,
                PlayerPackagePrefabAssetPath);
            UnityEngine.Object.DestroyImmediate(temporary);
            if (prefab == null)
            {
                throw new InvalidOperationException("Player package prefab could not be generated.");
            }

            AssetDatabase.SaveAssets();
            MarkGeneratedAsset(PlayerPackagePrefabAssetPath);
            return AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPackagePrefabAssetPath);
        }

        private static bool IsCurrentPlayerPackagePrefab(GameObject prefab)
        {
            PlayerPackage package = prefab.GetComponent<PlayerPackage>();
            PackageRescueInteractable rescue =
                prefab.GetComponent<PackageRescueInteractable>();
            Collider collider = prefab.GetComponent<Collider>();
            return package != null && rescue != null && collider != null &&
                collider.enabled && package.HasConfiguredOccupantAnchor &&
                package.HasConfiguredReleaseAnchor &&
                package.OccupantAnchor != package.ReleaseAnchor &&
                rescue.Package == package;
        }

        private static bool IsLegacyGeneratedPlayerPackagePrefab(GameObject prefab)
        {
            return prefab.name == "PlayerPackage" &&
                prefab.GetComponent<PlayerPackage>() != null &&
                prefab.GetComponent<PackageRescueInteractable>() != null &&
                prefab.transform.Find("Occupant Anchor") != null &&
                prefab.transform.Find("Transparent Package Visual") != null &&
                prefab.GetComponent<PlayerPackage>().HasConfiguredOccupantAnchor &&
                !prefab.GetComponent<PlayerPackage>().HasConfiguredReleaseAnchor;
        }

        private static void BuildSceneContents(
            Scene scene,
            InputActionAsset inputActions,
            StoreScheduleDefinition storeSchedule)
        {
            GeneratedPrototypeRoot previousRoot = FindGeneratedRoot(scene);
            ValidateNoUserCamera(scene, previousRoot);
            if (previousRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(previousRoot.gameObject);
            }

            int playerLayer = RequireLayer("AC_Player");
            int interactableLayer = RequireLayer("AC_Interactable");
            int carryableLayer = RequireLayer("AC_Carryable");
            int storeAiLayer = RequireLayer("AC_StoreAI");
            int environmentMask = ~(1 << playerLayer);
            int interactableMask = 1 << interactableLayer;

            Material floorMaterial = EnsureMaterial(
                MaterialRoot + "/Floor.mat",
                new Color(0.16f, 0.2f, 0.25f));
            Material environmentMaterial = EnsureMaterial(
                MaterialRoot + "/Environment.mat",
                new Color(0.48f, 0.56f, 0.64f));
            Material playerMaterial = EnsureMaterial(
                MaterialRoot + "/Player.mat",
                new Color(0.95f, 0.68f, 0.18f));
            Material interactableMaterial = EnsureMaterial(
                MaterialRoot + "/Interactable.mat",
                new Color(0.1f, 0.7f, 0.95f));
            Material hazardMaterial = EnsureMaterial(
                MaterialRoot + "/TrafficHazard.mat",
                new Color(0.78f, 0.18f, 0.12f));
            Material emergencyMaterial = EnsureMaterial(
                MaterialRoot + "/Emergency.mat",
                new Color(0.8f, 0.08f, 0.04f));
            Material batteryMaterial = EnsureMaterial(
                MaterialRoot + "/Battery.mat",
                new Color(0.88f, 0.7f, 0.16f));
            Material cartMaterial = EnsureMaterial(
                MaterialRoot + "/MiniCart.mat",
                new Color(0.14f, 0.58f, 0.72f));

            ItemDefinition batteryDefinition = EnsureItemDefinition(
                BatteryDefinitionAssetPath,
                "battery_9v_large",
                "Large 9V Battery",
                ItemSizeClass.Heavy,
                18f,
                ItemCategory.Power,
                false,
                true,
                true);
            ItemDefinition cartDefinition = EnsureItemDefinition(
                MiniCartDefinitionAssetPath,
                "mini_cart",
                "Mini Cart",
                ItemSizeClass.Heavy,
                12f,
                ItemCategory.Vehicle,
                false,
                false,
                false);
            ClassificationDefinition unregisteredDefinition = EnsureClassificationDefinition(
                UnregisteredClassificationAssetPath,
                "classification_unregistered",
                AfterClosing.Core.State.ClassificationType.Unregistered,
                "Unregistered",
                0f,
                StoreMerchandiseCategory.Any,
                false,
                false,
                false,
                12f,
                ClassificationDestinationType.None);
            ClassificationDefinition displayItemDefinition = EnsureClassificationDefinition(
                DisplayItemClassificationAssetPath,
                "classification_display_item",
                AfterClosing.Core.State.ClassificationType.DisplayItem,
                "Display Item",
                60f,
                StoreMerchandiseCategory.Toys,
                false,
                false,
                true,
                12f,
                ClassificationDestinationType.DisplayZone);
            ClassificationDefinition returnItemDefinition = EnsureClassificationDefinition(
                ReturnItemClassificationAssetPath,
                "classification_return_item",
                AfterClosing.Core.State.ClassificationType.ReturnItem,
                "Return Item",
                90f,
                StoreMerchandiseCategory.Any,
                true,
                true,
                false,
                12f,
                ClassificationDestinationType.CustomerServiceReturnCage);
            AIArchetypeDefinition auditorArchetype = EnsureAuditorArchetype();
            GameObject batteryPrefab = EnsureBatteryPrefab(
                batteryDefinition,
                carryableLayer,
                interactableLayer,
                batteryMaterial,
                interactableMaterial);
            GameObject playerPackagePrefab = EnsurePlayerPackagePrefab(
                interactableLayer,
                emergencyMaterial);

            var generatedRoot = new GameObject(GeneratedRootName);
            generatedRoot.AddComponent<GeneratedPrototypeRoot>();
            SceneManager.MoveGameObjectToScene(generatedRoot, scene);

            Transform environmentRoot = CreateGroup("Environment", generatedRoot.transform);
            Transform gameplayRoot = CreateGroup("Gameplay", generatedRoot.transform);
            Transform camerasRoot = CreateGroup("Cameras", generatedRoot.transform);
            Transform interactablesRoot = CreateGroup("Interactables", generatedRoot.transform);
            Transform storeRoot = CreateGroup("Store Systems", generatedRoot.transform);
            Transform lightingRoot = CreateGroup("Lighting", generatedRoot.transform);
            Transform trafficRoot = CreateGroup("Traffic", generatedRoot.transform);
            Transform itemsRoot = CreateGroup("Items", generatedRoot.transform);
            Transform vehiclesRoot = CreateGroup("Vehicles", generatedRoot.transform);
            Transform villageRoot = CreateGroup("Village", generatedRoot.transform);
            Transform aiRoot = CreateGroup("AI", generatedRoot.transform);
            Transform navigationRoot = CreateGroup("Navigation", generatedRoot.transform);
            Transform uiRoot = CreateGroup("UI", generatedRoot.transform);

            BuildEnvironment(
                environmentRoot,
                interactableLayer,
                floorMaterial,
                environmentMaterial,
                interactableMaterial);
            PlayerSpawnPoint spawnPoint = BuildSpawnPoint(gameplayRoot);
            Camera mainCamera = BuildMainCamera(camerasRoot);
            PlayerBuildResult player = BuildPlayer(
                gameplayRoot,
                inputActions,
                mainCamera.transform,
                spawnPoint,
                playerLayer,
                interactableMask,
                environmentMask,
                playerMaterial);
            BuildCinemachineCamera(
                camerasRoot,
                player.CameraTarget,
                environmentMask);
            BuildInteractables(
                interactablesRoot,
                interactableLayer,
                interactableMaterial);
            BuildPromptUi(uiRoot, player.Interactor);
            MilestoneThreeBuildResult milestoneThree = BuildMilestoneThreeGameplay(
                itemsRoot,
                vehiclesRoot,
                villageRoot,
                environmentRoot,
                batteryDefinition,
                cartDefinition,
                batteryPrefab,
                carryableLayer,
                interactableLayer,
                environmentMaterial,
                cartMaterial,
                interactableMaterial,
                emergencyMaterial);
            BuildCarryUi(uiRoot, player.CarryController);
            StoreBuildResult store = BuildStoreSystems(storeRoot, storeSchedule);
            MilestoneFourBuildResult milestoneFour = BuildMilestoneFourRules(
                storeRoot,
                environmentRoot,
                player,
                milestoneThree,
                store,
                unregisteredDefinition,
                displayItemDefinition,
                returnItemDefinition,
                interactableMaterial,
                emergencyMaterial);
            BuildLighting(lightingRoot, store.Dispatcher, emergencyMaterial);
            BuildStaffDoor(
                environmentRoot,
                store.Dispatcher,
                environmentMaterial,
                emergencyMaterial);
            BuildTraffic(
                trafficRoot,
                store.Director,
                store.Dispatcher,
                hazardMaterial);
            BuildToyDemoDevice(
                interactablesRoot,
                store.Dispatcher,
                interactableMaterial);
            MilestoneFiveBuildResult milestoneFive = BuildMilestoneFiveAi(
                aiRoot,
                player,
                store,
                milestoneFour,
                auditorArchetype,
                playerPackagePrefab,
                storeAiLayer,
                playerMaterial,
                cartMaterial,
                emergencyMaterial);
            NavMeshSurface navMeshSurface = BuildAndPersistNavigation(
                navigationRoot,
                1 << 0);
            SnapAndValidateMilestoneFiveNavigation(milestoneFive, navMeshSurface);
            BuildStoreUi(
                uiRoot,
                store.Director,
                store.AnnouncementController);
            BuildMilestoneFourUi(uiRoot, milestoneFour);
            BuildDebugPanel(
                storeRoot,
                store.Director,
                store.AnnouncementController,
                milestoneFour);
            ValidateBuiltScene(scene);
        }

        private static MilestoneFiveBuildResult BuildMilestoneFiveAi(
            Transform aiRoot,
            PlayerBuildResult player,
            StoreBuildResult store,
            MilestoneFourBuildResult milestoneFour,
            AIArchetypeDefinition archetype,
            GameObject playerPackagePrefab,
            int storeAiLayer,
            Material auditorMaterial,
            Material cartMaterial,
            Material markerMaterial)
        {
            PlayerPackage packagePrototype = playerPackagePrefab == null
                ? null
                : playerPackagePrefab.GetComponent<PlayerPackage>();
            if (packagePrototype == null)
            {
                throw new InvalidOperationException(
                    "The generated player package prefab has no PlayerPackage component.");
            }

            Transform systemsRoot = CreateGroup("Store AI Runtime", aiRoot);
            Transform routesRoot = CreateGroup("Routes", aiRoot);
            Transform actorsRoot = CreateGroup("Actors", aiRoot);

            var noiseObject = new GameObject("Noise Event System");
            noiseObject.transform.SetParent(systemsRoot, false);
            NoiseEventSystem noiseSystem = noiseObject.AddComponent<NoiseEventSystem>();
            noiseSystem.Configure(64, 8f);

            PlayerNoiseEmitter noiseEmitter =
                player.PlayerObject.AddComponent<PlayerNoiseEmitter>();
            noiseEmitter.Configure(player.Motor, player.Interactor, noiseSystem);

            GameObject destinationObject = milestoneFour.ReturnRoute.Destination.gameObject;
            var arrivalAnchorObject = new GameObject("Package Arrival Anchor");
            arrivalAnchorObject.transform.SetParent(destinationObject.transform, false);
            arrivalAnchorObject.transform.localPosition = new Vector3(0f, -0.8f, 0f);
            TransportDestination returnDestination =
                destinationObject.AddComponent<TransportDestination>();
            returnDestination.Configure(
                milestoneFour.ReturnRoute.DestinationId,
                arrivalAnchorObject.transform);

            Vector3[] auditorRoutePositions =
            {
                new Vector3(-8f, 0f, 10f),
                new Vector3(-4f, 0f, 7f),
                new Vector3(3f, 0f, 8f),
                new Vector3(8f, 0f, 10f),
                new Vector3(4f, 0f, 5f),
                new Vector3(-5f, 0f, 5f)
            };
            PatrolRoute auditorRoute = CreatePatrolRoute(
                "Auditor Patrol Route",
                routesRoot,
                auditorRoutePositions,
                true,
                out Transform[] auditorWaypoints);

            Vector3[] cartRoutePositions =
            {
                new Vector3(-7f, 0f, 8f),
                new Vector3(-1f, 0f, 8f),
                new Vector3(5f, 0f, 8f),
                new Vector3(8f, 0f, 8.5f)
            };
            PatrolRoute cartRoute = CreatePatrolRoute(
                "Recovery Cart Route",
                routesRoot,
                cartRoutePositions,
                true,
                out Transform[] cartWaypoints);

            GameObject cartObject = new GameObject("Recovery Cart");
            cartObject.layer = storeAiLayer;
            cartObject.transform.SetParent(actorsRoot, false);
            cartObject.transform.position = cartRoutePositions[0];
            GameObject cartVisual = CreatePrimitive(
                "Recovery Cart Visual",
                PrimitiveType.Cube,
                cartObject.transform,
                cartObject.transform.position + new Vector3(0f, 0.45f, 0f),
                new Vector3(1.25f, 0.7f, 1.65f),
                Quaternion.identity,
                cartMaterial);
            UnityEngine.Object.DestroyImmediate(cartVisual.GetComponent<Collider>());
            SetLayerRecursively(cartObject, storeAiLayer);
            var cartCargoObject = new GameObject("Cargo Anchor");
            cartCargoObject.layer = storeAiLayer;
            cartCargoObject.transform.SetParent(cartObject.transform, false);
            cartCargoObject.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            NavMeshAgent cartAgent = cartObject.AddComponent<NavMeshAgent>();
            ConfigureAgent(cartAgent, 0.42f, 1.2f, archetype.TransportSpeed, 45);
            RecoveryCartBrain recoveryCart = cartObject.AddComponent<RecoveryCartBrain>();
            recoveryCart.Configure(
                archetype,
                cartAgent,
                cartRoute,
                cartCargoObject.transform,
                returnDestination,
                automaticTick: true,
                allowFallbackMovement: false,
                returnItemTargets: new[] { milestoneFour.ItemClassification });

            GameObject auditorObject = new GameObject("Auditor");
            auditorObject.layer = storeAiLayer;
            auditorObject.transform.SetParent(actorsRoot, false);
            auditorObject.transform.position = auditorRoutePositions[0];
            GameObject auditorVisual = CreatePrimitive(
                "Auditor Visual",
                PrimitiveType.Capsule,
                auditorObject.transform,
                auditorObject.transform.position + new Vector3(0f, 0.85f, 0f),
                new Vector3(0.7f, 0.85f, 0.7f),
                Quaternion.identity,
                auditorMaterial);
            UnityEngine.Object.DestroyImmediate(auditorVisual.GetComponent<Collider>());
            SetLayerRecursively(auditorObject, storeAiLayer);
            var eyeObject = new GameObject("Scanner Eye");
            eyeObject.layer = storeAiLayer;
            eyeObject.transform.SetParent(auditorObject.transform, false);
            eyeObject.transform.localPosition = new Vector3(0f, 1.42f, 0.22f);
            var transportAnchorObject = new GameObject("Transport Anchor");
            transportAnchorObject.layer = storeAiLayer;
            transportAnchorObject.transform.SetParent(auditorObject.transform, false);
            transportAnchorObject.transform.localPosition = new Vector3(0f, 0.55f, -0.65f);
            NavMeshAgent auditorAgent = auditorObject.AddComponent<NavMeshAgent>();
            ConfigureAgent(auditorAgent, 0.35f, 1.7f, archetype.PatrolSpeed, 35);
            AuditorPerception perception = auditorObject.AddComponent<AuditorPerception>();
            perception.Configure(
                archetype,
                eyeObject.transform,
                noiseSystem,
                1 << 0,
                QueryTriggerInteraction.Ignore);
            AuditorBrain auditor = auditorObject.AddComponent<AuditorBrain>();
            auditor.Configure(
                archetype,
                auditorAgent,
                perception,
                auditorRoute,
                milestoneFour.AlertController,
                new[] { milestoneFour.StockSlot },
                new[] { milestoneFour.PlayerClassification },
                packagePrototype,
                transportAnchorObject.transform,
                returnDestination,
                recoveryCart,
                automaticTick: true,
                allowFallbackMovement: false);

            var binderObject = new GameObject("Store AI Phase Binder");
            binderObject.transform.SetParent(systemsRoot, false);
            StoreAiPhaseBinder phaseBinder = binderObject.AddComponent<StoreAiPhaseBinder>();
            phaseBinder.Configure(
                store.Dispatcher,
                store.Director,
                new MonoBehaviour[] { auditor, recoveryCart });

            var debugObject = new GameObject("Store AI Debug Panel");
            debugObject.transform.SetParent(systemsRoot, false);
            StoreAiDebugPanel debugPanel = debugObject.AddComponent<StoreAiDebugPanel>();
            debugPanel.Configure(
                new MonoBehaviour[] { phaseBinder, auditor, recoveryCart },
                true);

            var routeMarker = CreatePrimitive(
                "AI Route Legend",
                PrimitiveType.Sphere,
                routesRoot,
                new Vector3(10.5f, 0.15f, -7.5f),
                new Vector3(0.3f, 0.3f, 0.3f),
                Quaternion.identity,
                markerMaterial);
            UnityEngine.Object.DestroyImmediate(routeMarker.GetComponent<Collider>());
            SetLayerRecursively(routeMarker, storeAiLayer);

            Transform[] navigationPoints = new Transform[
                auditorWaypoints.Length + cartWaypoints.Length + 3];
            int writeIndex = 0;
            Array.Copy(
                auditorWaypoints,
                0,
                navigationPoints,
                writeIndex,
                auditorWaypoints.Length);
            writeIndex += auditorWaypoints.Length;
            Array.Copy(
                cartWaypoints,
                0,
                navigationPoints,
                writeIndex,
                cartWaypoints.Length);
            writeIndex += cartWaypoints.Length;
            navigationPoints[writeIndex++] = auditorObject.transform;
            navigationPoints[writeIndex++] = cartObject.transform;
            navigationPoints[writeIndex] = arrivalAnchorObject.transform;

            return new MilestoneFiveBuildResult(
                auditor,
                recoveryCart,
                phaseBinder,
                debugPanel,
                noiseSystem,
                noiseEmitter,
                returnDestination,
                auditorRoute,
                cartRoute,
                auditorAgent,
                cartAgent,
                navigationPoints);
        }

        private static PatrolRoute CreatePatrolRoute(
            string name,
            Transform parent,
            Vector3[] positions,
            bool loop,
            out Transform[] waypoints)
        {
            var routeObject = new GameObject(name);
            routeObject.transform.SetParent(parent, false);
            PatrolRoute route = routeObject.AddComponent<PatrolRoute>();
            waypoints = new Transform[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var waypointObject = new GameObject("Waypoint " + (i + 1));
                waypointObject.transform.SetParent(routeObject.transform, false);
                waypointObject.transform.position = positions[i];
                waypoints[i] = waypointObject.transform;
            }

            route.Configure(waypoints, loop);
            return route;
        }

        private static void ConfigureAgent(
            NavMeshAgent agent,
            float radius,
            float height,
            float speed,
            int avoidancePriority)
        {
            agent.radius = radius;
            agent.height = height;
            agent.baseOffset = 0f;
            agent.speed = speed;
            agent.angularSpeed = 360f;
            agent.acceleration = 12f;
            agent.stoppingDistance = 0.35f;
            agent.autoBraking = true;
            agent.avoidancePriority = avoidancePriority;
        }

        private static void SnapAndValidateMilestoneFiveNavigation(
            MilestoneFiveBuildResult milestoneFive,
            NavMeshSurface surface)
        {
            if (surface == null || surface.navMeshData == null)
            {
                throw new InvalidOperationException(
                    "Milestone 5 navigation requires a persisted NavMeshSurface.");
            }

            Transform[] points = milestoneFive.NavigationPoints;
            for (int i = 0; i < points.Length; i++)
            {
                Transform point = points[i];
                if (point == null || !NavMesh.SamplePosition(
                        point.position,
                        out NavMeshHit hit,
                        2.5f,
                        NavMesh.AllAreas))
                {
                    throw new InvalidOperationException(
                        "AI navigation point could not be sampled onto the NavMesh: " +
                        (point == null ? "<null>" : point.name) + ".");
                }

                point.position = hit.position;
            }

            ValidateCompletePath(
                milestoneFive.AuditorAgent.transform.position,
                milestoneFive.ReturnDestination.ArrivalAnchor.position,
                "Auditor to return cage");
            ValidateCompletePath(
                milestoneFive.RecoveryCartAgent.transform.position,
                milestoneFive.ReturnDestination.ArrivalAnchor.position,
                "Recovery cart to return cage");
            ValidatePatrolRoutePaths(
                milestoneFive.AuditorRoute,
                milestoneFive.AuditorAgent.transform.position,
                milestoneFive.ReturnDestination.ArrivalAnchor.position,
                "Auditor patrol");
            ValidatePatrolRoutePaths(
                milestoneFive.RecoveryCartRoute,
                milestoneFive.RecoveryCartAgent.transform.position,
                milestoneFive.ReturnDestination.ArrivalAnchor.position,
                "Recovery cart patrol");
        }

        private static void ValidatePatrolRoutePaths(
            PatrolRoute route,
            Vector3 actorPosition,
            Vector3 returnDestination,
            string label)
        {
            if (route == null || route.Count == 0 ||
                !route.TryGetWaypoint(0, out Transform first) ||
                !route.TryGetWaypoint(route.Count - 1, out Transform last))
            {
                throw new InvalidOperationException(label + " has no complete waypoint set.");
            }

            ValidateCompletePath(actorPosition, first.position, label + " spawn to first");
            for (int i = 0; i < route.Count - 1; i++)
            {
                if (!route.TryGetWaypoint(i, out Transform from) ||
                    !route.TryGetWaypoint(i + 1, out Transform to))
                {
                    throw new InvalidOperationException(label + " contains a null waypoint.");
                }
                ValidateCompletePath(from.position, to.position, label + " segment " + i);
            }

            if (route.Loop && route.Count > 1)
            {
                ValidateCompletePath(last.position, first.position, label + " loop closure");
            }
            ValidateCompletePath(first.position, returnDestination, label + " first to return");
            ValidateCompletePath(last.position, returnDestination, label + " last to return");
        }

        private static void ValidateCompletePath(
            Vector3 start,
            Vector3 destination,
            string label)
        {
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(start, destination, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete)
            {
                throw new InvalidOperationException(
                    label + " does not have a complete NavMesh path.");
            }
        }

        private static NavMeshSurface BuildAndPersistNavigation(
            Transform navigationRoot,
            LayerMask navigationLayers)
        {
            var surfaceObject = new GameObject("Vertical Slice NavMesh");
            surfaceObject.transform.SetParent(navigationRoot, false);
            var surface = surfaceObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.center = new Vector3(0f, 2f, 2f);
            surface.size = new Vector3(24f, 6f, 24f);
            surface.layerMask = navigationLayers;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            surface.BuildNavMesh();
            NavMeshData builtData = surface.navMeshData;
            if (builtData == null)
            {
                throw new InvalidOperationException(
                    "Vertical Slice NavMesh could not be generated.");
            }

            NavMeshData existingData = AssetDatabase.LoadAssetAtPath<NavMeshData>(
                VerticalSliceNavMeshAssetPath);
            if (existingData == null)
            {
                builtData.name = "VerticalSliceNavMesh";
                AssetDatabase.CreateAsset(builtData, VerticalSliceNavMeshAssetPath);
                surface.navMeshData = builtData;
                MarkGeneratedAsset(VerticalSliceNavMeshAssetPath);
            }
            else
            {
                surface.RemoveData();
                EditorUtility.CopySerialized(builtData, existingData);
                UnityEngine.Object.DestroyImmediate(builtData);
                existingData.name = "VerticalSliceNavMesh";
                surface.navMeshData = existingData;
                EditorUtility.SetDirty(existingData);
                surface.AddData();
            }
            EditorUtility.SetDirty(surface);
            AssetDatabase.SaveAssets();
            return surface;
        }

        private static void MarkGeneratedAsset(string assetPath)
        {
            AssetImporter importer = AssetImporter.GetAtPath(assetPath);
            if (importer == null ||
                string.Equals(importer.userData, GeneratedAssetMarker, StringComparison.Ordinal))
            {
                return;
            }

            importer.userData = GeneratedAssetMarker;
            AssetDatabase.WriteImportSettingsIfDirty(assetPath);
        }

        private static void BuildEnvironment(
            Transform root,
            int mantleLayer,
            Material floorMaterial,
            Material environmentMaterial,
            Material markerMaterial)
        {
            CreatePrimitive(
                "Floor",
                PrimitiveType.Cube,
                root,
                new Vector3(0f, -0.5f, 2f),
                new Vector3(24f, 1f, 24f),
                Quaternion.identity,
                floorMaterial);
            CreatePrimitive(
                "BackWallLeft",
                PrimitiveType.Cube,
                root,
                new Vector3(-3f, 3f, 13.5f),
                new Vector3(18f, 7f, 1f),
                Quaternion.identity,
                environmentMaterial);
            CreatePrimitive(
                "BackWallRight",
                PrimitiveType.Cube,
                root,
                new Vector3(10f, 3f, 13.5f),
                new Vector3(4f, 7f, 1f),
                Quaternion.identity,
                environmentMaterial);
            CreatePrimitive(
                "BackWallDoorHeader",
                PrimitiveType.Cube,
                root,
                new Vector3(7f, 4.75f, 13.5f),
                new Vector3(2f, 3.5f, 1f),
                Quaternion.identity,
                environmentMaterial);
            CreatePrimitive(
                "CameraCollisionWall",
                PrimitiveType.Cube,
                root,
                new Vector3(0f, 1.5f, -8f),
                new Vector3(12f, 3f, 0.5f),
                Quaternion.identity,
                environmentMaterial);
            CreatePrimitive(
                "LowStep",
                PrimitiveType.Cube,
                root,
                new Vector3(-3.5f, 0.18f, 1.5f),
                new Vector3(1.5f, 0.36f, 1.5f),
                Quaternion.identity,
                environmentMaterial);
            CreatePrimitive(
                "MantleBox",
                PrimitiveType.Cube,
                root,
                new Vector3(0f, 0.55f, 3.8f),
                new Vector3(2.4f, 1.1f, 2.2f),
                Quaternion.identity,
                environmentMaterial);
            CreatePrimitive(
                "Ramp",
                PrimitiveType.Cube,
                root,
                new Vector3(4.2f, 0.65f, 3f),
                new Vector3(3f, 0.3f, 5f),
                Quaternion.Euler(-14f, 0f, 0f),
                environmentMaterial);

            var anchorObject = new GameObject("MantleAnchor");
            anchorObject.layer = mantleLayer;
            anchorObject.transform.SetParent(root, false);
            anchorObject.transform.position = new Vector3(0f, 0.75f, 2.35f);
            var trigger = anchorObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.7f, 1.4f, 1.2f);
            var anchor = anchorObject.AddComponent<MantleAnchor>();

            var destinationObject = new GameObject("Destination");
            destinationObject.transform.SetParent(anchorObject.transform, false);
            destinationObject.transform.position = new Vector3(0f, 1.13f, 3.35f);
            anchor.Configure(destinationObject.transform);

            GameObject marker = CreatePrimitive(
                "AnchorMarker",
                PrimitiveType.Cube,
                anchorObject.transform,
                destinationObject.transform.position,
                new Vector3(0.22f, 0.06f, 0.22f),
                Quaternion.identity,
                markerMaterial);
            UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
        }

        private static PlayerSpawnPoint BuildSpawnPoint(Transform root)
        {
            var spawnObject = new GameObject("PlayerSpawnPoint");
            spawnObject.transform.SetParent(root, false);
            spawnObject.transform.SetPositionAndRotation(
                new Vector3(0f, 0.05f, -4.5f),
                Quaternion.identity);
            return spawnObject.AddComponent<PlayerSpawnPoint>();
        }

        private static Camera BuildMainCamera(Transform root)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(root, false);
            cameraObject.transform.SetPositionAndRotation(
                new Vector3(0f, 2.5f, -8f),
                Quaternion.Euler(10f, 0f, 0f));
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 65f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            cameraObject.AddComponent<AudioListener>();
            CinemachineBrain brain = cameraObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.SmartUpdate;
            brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;
            return camera;
        }

        private static PlayerBuildResult BuildPlayer(
            Transform root,
            InputActionAsset inputActions,
            Transform movementReference,
            PlayerSpawnPoint spawnPoint,
            int playerLayer,
            int interactableMask,
            int environmentMask,
            Material playerMaterial)
        {
            var playerObject = new GameObject("Player");
            playerObject.layer = playerLayer;
            playerObject.tag = "Player";
            playerObject.transform.SetParent(root, false);
            playerObject.transform.SetPositionAndRotation(
                spawnPoint.Position,
                spawnPoint.Rotation);

            var characterController = playerObject.AddComponent<CharacterController>();
            characterController.height = 1.6f;
            characterController.radius = 0.3f;
            characterController.center = new Vector3(0f, 0.8f, 0f);
            characterController.stepOffset = 0.3f;
            characterController.slopeLimit = 45f;
            characterController.skinWidth = 0.03f;

            GameObject visual = CreatePrimitive(
                "Visual",
                PrimitiveType.Capsule,
                playerObject.transform,
                playerObject.transform.position + Vector3.up * 0.8f,
                new Vector3(0.6f, 0.8f, 0.6f),
                Quaternion.identity,
                playerMaterial);
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.layer = playerLayer;

            var cameraTargetObject = new GameObject("CameraTarget");
            cameraTargetObject.layer = playerLayer;
            cameraTargetObject.transform.SetParent(playerObject.transform, false);
            cameraTargetObject.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            cameraTargetObject.transform.rotation = Quaternion.Euler(12f, 0f, 0f);

            var carryAnchorObject = new GameObject("CarryAnchor");
            carryAnchorObject.layer = playerLayer;
            carryAnchorObject.transform.SetParent(playerObject.transform, false);
            carryAnchorObject.transform.localPosition = new Vector3(0f, 0.9f, 1.15f);
            carryAnchorObject.transform.localRotation = Quaternion.identity;

            var playerInput = playerObject.AddComponent<PlayerInput>();
            playerInput.actions = inputActions;
            playerInput.defaultActionMap = AfterClosingInputNames.GameplayMap;
            playerInput.defaultControlScheme = "Keyboard&Mouse";
            playerInput.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;

            var inputReader = playerObject.AddComponent<PlayerInputReader>();
            inputReader.Configure(playerInput);
            var motor = playerObject.AddComponent<PlayerMotor>();
            motor.Configure(
                characterController,
                visual.transform,
                environmentMask,
                interactableMask);
            var cameraController = playerObject.AddComponent<PlayerCameraController>();
            cameraController.Configure(
                playerObject.transform,
                cameraTargetObject.transform,
                movementReference,
                true);
            var interactor = playerObject.AddComponent<PlayerInteractor>();
            interactor.Configure(
                cameraTargetObject.transform,
                2.75f,
                interactableMask,
                environmentMask,
                0.35f);
            var carryController = playerObject.AddComponent<PlayerCarryController>();
            carryController.Configure(motor, carryAnchorObject.transform, 3.25f);
            var controller = playerObject.AddComponent<PlayerController>();
            controller.Configure(
                inputReader,
                motor,
                cameraController,
                interactor,
                carryController);
            var captureController = playerObject.AddComponent<PlayerCaptureController>();
            captureController.Configure(
                controller,
                motor,
                interactor,
                carryController);
            var respawn = playerObject.AddComponent<FallRespawnController>();
            respawn.Configure(motor, spawnPoint, -4f);

            return new PlayerBuildResult(
                playerObject,
                controller,
                motor,
                cameraTargetObject.transform,
                interactor,
                carryController,
                captureController);
        }

        private static void BuildCinemachineCamera(
            Transform root,
            Transform cameraTarget,
            int collisionMask)
        {
            var cameraObject = new GameObject("Player Cinemachine Camera");
            cameraObject.transform.SetParent(root, false);
            cameraObject.transform.SetPositionAndRotation(
                new Vector3(0f, 2.5f, -8f),
                Quaternion.Euler(12f, 0f, 0f));

            var cinemachineCamera = cameraObject.AddComponent<CinemachineCamera>();
            cinemachineCamera.Follow = cameraTarget;
            cinemachineCamera.LookAt = null;
            LensSettings lens = cinemachineCamera.Lens;
            lens.FieldOfView = 65f;
            lens.NearClipPlane = 0.05f;
            lens.FarClipPlane = 200f;
            cinemachineCamera.Lens = lens;

            var follow = cameraObject.AddComponent<CinemachineThirdPersonFollow>();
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
            obstacles.DampingIntoCollision = 0.05f;
            obstacles.DampingFromCollision = 0.25f;
            follow.AvoidObstacles = obstacles;
        }

        private static void BuildInteractables(
            Transform root,
            int interactableLayer,
            Material material)
        {
            GameObject button = CreatePrimitive(
                "TestButton",
                PrimitiveType.Cube,
                root,
                new Vector3(-2.2f, 0.65f, -0.5f),
                new Vector3(0.65f, 1.3f, 0.45f),
                Quaternion.identity,
                material);
            SetLayerRecursively(button, interactableLayer);
            var buttonInteractable = button.AddComponent<PrototypeButtonInteractable>();
            buttonInteractable.Configure(button.GetComponent<Renderer>());

            GameObject pickup = CreatePrimitive(
                "PrototypePickupCube",
                PrimitiveType.Cube,
                root,
                new Vector3(2f, 0.25f, -0.5f),
                Vector3.one * 0.5f,
                Quaternion.identity,
                material);
            SetLayerRecursively(pickup, interactableLayer);
            var pickupInteractable = pickup.AddComponent<PrototypePickupInteractable>();
            pickupInteractable.Configure(
                pickup.GetComponent<Renderer>(),
                pickup.GetComponentsInChildren<Collider>());
        }

        private static MilestoneThreeBuildResult BuildMilestoneThreeGameplay(
            Transform itemsRoot,
            Transform vehiclesRoot,
            Transform villageRoot,
            Transform environmentRoot,
            ItemDefinition batteryDefinition,
            ItemDefinition cartDefinition,
            GameObject batteryPrefab,
            int carryableLayer,
            int interactableLayer,
            Material environmentMaterial,
            Material cartMaterial,
            Material interactableMaterial,
            Material generatorMaterial)
        {
            CreatePrimitive(
                "Battery Display Plinth",
                PrimitiveType.Cube,
                environmentRoot,
                new Vector3(-5f, 0.3f, 9f),
                new Vector3(3f, 0.6f, 2f),
                Quaternion.identity,
                environmentMaterial);

            GameObject battery = (GameObject)PrefabUtility.InstantiatePrefab(
                batteryPrefab,
                itemsRoot);
            battery.name = "Mission Battery 9V";
            battery.transform.SetPositionAndRotation(
                new Vector3(-5f, 1.22f, 9f),
                Quaternion.identity);
            WorldItem batteryWorldItem = battery.GetComponent<WorldItem>();
            batteryWorldItem.AssignInstanceId("mission_battery_9v");

            BuildMiniCart(
                vehiclesRoot,
                cartDefinition,
                carryableLayer,
                interactableLayer,
                cartMaterial,
                interactableMaterial);
            BuildGeneratorSocket(
                villageRoot,
                batteryDefinition,
                interactableLayer,
                environmentMaterial,
                generatorMaterial);
            return new MilestoneThreeBuildResult(
                battery,
                batteryWorldItem,
                battery.GetComponent<CarryableObject>());
        }

        private static GameObject CreateBatteryObject(
            string name,
            Transform parent,
            ItemDefinition definition,
            int carryableLayer,
            int interactableLayer,
            Material bodyMaterial,
            Material handleMaterial)
        {
            var root = new GameObject(name);
            root.layer = carryableLayer;
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            var body = root.AddComponent<Rigidbody>();
            body.mass = 14f;
            body.useGravity = true;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var worldItem = root.AddComponent<WorldItem>();
            worldItem.Configure(definition, AfterClosing.Core.State.ItemLifecycleState.OnShelf, "toy_aisle_battery_slot");
            var carryable = root.AddComponent<CarryableObject>();

            GameObject visual = CreatePrimitive(
                "Battery Body",
                PrimitiveType.Cube,
                root.transform,
                root.transform.position,
                new Vector3(1.8f, 1.2f, 0.9f),
                Quaternion.identity,
                bodyMaterial);
            SetLayerRecursively(visual, carryableLayer);

            var handles = new CarryHandle[2];
            float[] handleX = { -0.68f, 0.68f };
            for (int i = 0; i < handles.Length; i++)
            {
                Vector3 localPosition = new Vector3(handleX[i], 0f, -0.58f);
                GameObject handleObject = CreatePrimitive(
                    "Carry Handle " + (i + 1),
                    PrimitiveType.Sphere,
                    root.transform,
                    root.transform.TransformPoint(localPosition),
                    Vector3.one * 0.34f,
                    Quaternion.identity,
                    handleMaterial);
                handleObject.layer = interactableLayer;
                Collider collider = handleObject.GetComponent<Collider>();
                collider.isTrigger = true;
                CarryHandle handle = handleObject.AddComponent<CarryHandle>();
                handle.Configure(carryable, i, handleObject.transform);
                handles[i] = handle;
            }

            GameObject smallTerminal = CreatePrimitive(
                "Small Terminal",
                PrimitiveType.Cylinder,
                root.transform,
                root.transform.TransformPoint(new Vector3(-0.34f, 0.7f, 0f)),
                new Vector3(0.2f, 0.12f, 0.2f),
                Quaternion.identity,
                handleMaterial);
            GameObject largeTerminal = CreatePrimitive(
                "Large Terminal",
                PrimitiveType.Cylinder,
                root.transform,
                root.transform.TransformPoint(new Vector3(0.34f, 0.7f, 0f)),
                new Vector3(0.28f, 0.12f, 0.28f),
                Quaternion.identity,
                handleMaterial);
            UnityEngine.Object.DestroyImmediate(smallTerminal.GetComponent<Collider>());
            UnityEngine.Object.DestroyImmediate(largeTerminal.GetComponent<Collider>());
            smallTerminal.layer = carryableLayer;
            largeTerminal.layer = carryableLayer;

            carryable.Configure(worldItem, body, handles, 0.35f, 0.9f);
            return root;
        }

        private static void BuildMiniCart(
            Transform root,
            ItemDefinition definition,
            int carryableLayer,
            int interactableLayer,
            Material bodyMaterial,
            Material interactionMaterial)
        {
            var cartObject = new GameObject("Mini Cart");
            cartObject.layer = carryableLayer;
            cartObject.transform.SetParent(root, false);
            cartObject.transform.SetPositionAndRotation(
                new Vector3(-2.5f, 0.05f, 8.25f),
                Quaternion.identity);

            var body = cartObject.AddComponent<Rigidbody>();
            body.mass = 10f;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var worldItem = cartObject.AddComponent<WorldItem>();
            worldItem.Configure(
                definition,
                AfterClosing.Core.State.ItemLifecycleState.Loose,
                "toy_aisle_cart_bay");
            var carryable = cartObject.AddComponent<CarryableObject>();

            GameObject bed = CreatePrimitive(
                "Cart Bed",
                PrimitiveType.Cube,
                cartObject.transform,
                cartObject.transform.position + new Vector3(0f, 0.45f, 0f),
                new Vector3(2.45f, 0.42f, 1.75f),
                Quaternion.identity,
                bodyMaterial);
            SetLayerRecursively(bed, carryableLayer);

            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.85f : 0.85f;
                float z = i < 2 ? -0.58f : 0.58f;
                GameObject wheel = CreatePrimitive(
                    "Cart Wheel " + (i + 1),
                    PrimitiveType.Cylinder,
                    cartObject.transform,
                    cartObject.transform.position + new Vector3(x, 0.18f, z),
                    new Vector3(0.28f, 0.14f, 0.28f),
                    Quaternion.Euler(0f, 0f, 90f),
                    bodyMaterial);
                UnityEngine.Object.DestroyImmediate(wheel.GetComponent<Collider>());
                wheel.layer = carryableLayer;
            }

            GameObject pushHandleObject = CreatePrimitive(
                "Cart Push Handle",
                PrimitiveType.Cube,
                cartObject.transform,
                cartObject.transform.position + new Vector3(0f, 0.9f, -1.15f),
                new Vector3(0.75f, 0.22f, 0.28f),
                Quaternion.identity,
                interactionMaterial);
            pushHandleObject.layer = interactableLayer;
            pushHandleObject.GetComponent<Collider>().isTrigger = true;
            CarryHandle pushHandle = pushHandleObject.AddComponent<CarryHandle>();

            var loadPoseObject = new GameObject("Cart Load Pose");
            loadPoseObject.transform.SetParent(cartObject.transform, false);
            loadPoseObject.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            var unloadPointObject = new GameObject("Cart Unload Point");
            unloadPointObject.transform.SetParent(cartObject.transform, false);
            unloadPointObject.transform.localPosition = new Vector3(2.1f, 0.65f, 0f);

            var miniCart = cartObject.AddComponent<MiniCart>();
            miniCart.Configure(
                carryable,
                body,
                loadPoseObject.transform,
                unloadPointObject.transform);
            carryable.Configure(worldItem, body, new[] { pushHandle }, 0.76f, 0.86f);
            pushHandle.Configure(carryable, 0, pushHandleObject.transform);

            var loadAnchorObject = new GameObject("Cart Load Interaction");
            loadAnchorObject.layer = interactableLayer;
            loadAnchorObject.transform.SetParent(cartObject.transform, false);
            loadAnchorObject.transform.localPosition = new Vector3(0f, 1.05f, -0.35f);
            var loadTrigger = loadAnchorObject.AddComponent<SphereCollider>();
            loadTrigger.radius = 0.42f;
            loadTrigger.isTrigger = true;
            var loadAnchor = loadAnchorObject.AddComponent<CartLoadAnchor>();
            loadAnchor.Configure(miniCart, loadAnchorObject.transform);
        }

        private static void BuildGeneratorSocket(
            Transform root,
            ItemDefinition batteryDefinition,
            int interactableLayer,
            Material baseMaterial,
            Material socketMaterial)
        {
            var generatorObject = new GameObject("Village Battery Generator");
            generatorObject.transform.SetParent(root, false);
            generatorObject.transform.position = new Vector3(-6f, 0f, -4.5f);

            CreatePrimitive(
                "Generator Base",
                PrimitiveType.Cube,
                generatorObject.transform,
                generatorObject.transform.position + new Vector3(0f, 0.6f, 0f),
                new Vector3(2.6f, 1.2f, 1.8f),
                Quaternion.identity,
                baseMaterial);

            var installationPoseObject = new GameObject("Battery Installation Pose");
            installationPoseObject.transform.SetParent(generatorObject.transform, false);
            installationPoseObject.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            installationPoseObject.transform.localRotation = Quaternion.identity;

            GameObject socketObject = CreatePrimitive(
                "Generator Socket",
                PrimitiveType.Cube,
                generatorObject.transform,
                generatorObject.transform.position + new Vector3(0f, 1.25f, -1.05f),
                new Vector3(1.4f, 0.5f, 0.35f),
                Quaternion.identity,
                socketMaterial);
            socketObject.layer = interactableLayer;
            socketObject.GetComponent<Collider>().isTrigger = true;
            var socket = socketObject.AddComponent<BatteryGeneratorSocket>();
            socket.Configure(
                batteryDefinition,
                installationPoseObject.transform,
                "village_generator",
                socketObject.transform);
        }

        private static void BuildCarryUi(
            Transform root,
            PlayerCarryController carryController)
        {
            var canvasObject = new GameObject("CarryStatusCanvas");
            canvasObject.transform.SetParent(root, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9;

            TextMeshProUGUI label = CreateUiLabel(
                "CarryStatusLabel",
                canvasObject.transform,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, -24f),
                new Vector2(720f, 48f),
                24f,
                TextAlignmentOptions.TopRight,
                string.Empty);
            label.gameObject.SetActive(false);
            var presenter = canvasObject.AddComponent<CarryStatusPresenter>();
            presenter.Configure(carryController, label);
        }

        private static void BuildPromptUi(Transform root, PlayerInteractor interactor)
        {
            var canvasObject = new GameObject("InteractionPromptCanvas");
            canvasObject.transform.SetParent(root, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var labelObject = new GameObject("PromptLabel", typeof(RectTransform));
            labelObject.transform.SetParent(canvasObject.transform, false);
            var rect = (RectTransform)labelObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.18f);
            rect.anchorMax = new Vector2(0.5f, 0.18f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(700f, 80f);

            var label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = string.Empty;
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = 28f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            labelObject.SetActive(false);

            var presenter = canvasObject.AddComponent<InteractionPromptPresenter>();
            presenter.Configure(interactor, label);
        }

        private static MilestoneFourBuildResult BuildMilestoneFourRules(
            Transform storeRoot,
            Transform environmentRoot,
            PlayerBuildResult player,
            MilestoneThreeBuildResult milestoneThree,
            StoreBuildResult store,
            ClassificationDefinition unregisteredDefinition,
            ClassificationDefinition displayItemDefinition,
            ClassificationDefinition returnItemDefinition,
            Material markerMaterial,
            Material alertMaterial)
        {
            Transform classificationRoot = CreateGroup("Classification Runtime", storeRoot);
            Transform rulesRoot = CreateGroup("Toy Aisle Rules", storeRoot);

            WorldItemClassificationController itemClassification =
                milestoneThree.Battery.GetComponent<WorldItemClassificationController>();
            if (itemClassification == null)
            {
                itemClassification = milestoneThree.Battery.AddComponent<
                    WorldItemClassificationController>();
            }
            itemClassification.Configure(
                milestoneThree.BatteryWorldItem,
                unregisteredDefinition);

            PlayerClassificationController playerClassification =
                player.PlayerObject.AddComponent<PlayerClassificationController>();
            playerClassification.Configure(
                unregisteredDefinition,
                player.Motor,
                player.CarryController,
                player.Interactor,
                store.Director);
            LabelApplicator labelApplicator =
                player.PlayerObject.AddComponent<LabelApplicator>();
            labelApplicator.Configure(
                playerClassification,
                player.CarryController,
                new[] { displayItemDefinition, returnItemDefinition });
            player.Controller.SetLabelApplicator(labelApplicator);

            var storeZoneObject = new GameObject("Toy Aisle Store Zone");
            storeZoneObject.transform.SetParent(rulesRoot, false);
            storeZoneObject.transform.position = new Vector3(0f, 1.5f, 8.75f);
            BoxCollider storeZoneTrigger = storeZoneObject.AddComponent<BoxCollider>();
            storeZoneTrigger.isTrigger = true;
            storeZoneTrigger.size = new Vector3(23f, 3f, 8f);
            ZoneAlertController alertController =
                storeZoneObject.AddComponent<ZoneAlertController>();
            alertController.Configure(10f, 25f, 50f, 100f, 2f, 120f, 0.35f);
            StoreZone storeZone = storeZoneObject.AddComponent<StoreZone>();
            storeZone.Configure(
                "toy_aisle",
                StoreMerchandiseCategory.Toys,
                10,
                storeZoneTrigger,
                alertController);

            var displayZoneObject = new GameObject("Toy Display Zone");
            displayZoneObject.transform.SetParent(rulesRoot, false);
            displayZoneObject.transform.position = new Vector3(-9f, 1.1f, 11f);
            BoxCollider displayTrigger = displayZoneObject.AddComponent<BoxCollider>();
            displayTrigger.isTrigger = true;
            displayTrigger.size = new Vector3(2.5f, 2.2f, 2f);
            DisplayZone displayZone = displayZoneObject.AddComponent<DisplayZone>();
            displayZone.Configure(
                "toy_display_demo",
                StoreMerchandiseCategory.Toys,
                0.08f,
                10,
                displayTrigger);
            GameObject displayMarker = CreatePrimitive(
                "Display Zone Marker",
                PrimitiveType.Cube,
                environmentRoot,
                new Vector3(-9f, 0.025f, 11f),
                new Vector3(2.5f, 0.05f, 2f),
                Quaternion.identity,
                markerMaterial);
            UnityEngine.Object.DestroyImmediate(displayMarker.GetComponent<Collider>());

            var returnDestinationObject = new GameObject("Customer Service Return Cage");
            returnDestinationObject.transform.SetParent(rulesRoot, false);
            returnDestinationObject.transform.position = new Vector3(9f, 0.8f, 8.5f);
            GameObject cageMarker = CreatePrimitive(
                "Return Cage Marker",
                PrimitiveType.Cube,
                environmentRoot,
                returnDestinationObject.transform.position,
                new Vector3(1.6f, 1.6f, 1.6f),
                Quaternion.identity,
                alertMaterial);
            UnityEngine.Object.DestroyImmediate(cageMarker.GetComponent<Collider>());

            var returnRouteObject = new GameObject("Return Route");
            returnRouteObject.transform.SetParent(rulesRoot, false);
            returnRouteObject.transform.position = new Vector3(1.5f, 1.3f, 8.35f);
            BoxCollider returnTrigger = returnRouteObject.AddComponent<BoxCollider>();
            returnTrigger.isTrigger = true;
            returnTrigger.size = new Vector3(15f, 2.6f, 3f);
            ReturnRoute returnRoute = returnRouteObject.AddComponent<ReturnRoute>();
            returnRoute.Configure(
                "toy_to_customer_service",
                "customer_service_returns_cage",
                returnDestinationObject.transform,
                StoreMerchandiseCategory.Any,
                10,
                returnTrigger);

            var stockSlotObject = new GameObject("Battery Stock Slot");
            stockSlotObject.transform.SetParent(rulesRoot, false);
            stockSlotObject.transform.position = new Vector3(-5f, 1.2f, 9f);
            BoxCollider stockSlotTrigger = stockSlotObject.AddComponent<BoxCollider>();
            stockSlotTrigger.isTrigger = true;
            stockSlotTrigger.size = new Vector3(2.3f, 1.9f, 1.5f);
            StockSlot stockSlot = stockSlotObject.AddComponent<StockSlot>();
            stockSlot.Configure(
                "toy_aisle_battery",
                milestoneThree.BatteryWorldItem.Definition,
                milestoneThree.BatteryWorldItem,
                itemClassification,
                stockSlotTrigger,
                10f,
                50f,
                alertController);

            var ledgerObject = new GameObject("Stock Ledger");
            ledgerObject.transform.SetParent(classificationRoot, false);
            StockLedger stockLedger = ledgerObject.AddComponent<StockLedger>();
            stockLedger.Configure(
                new[] { stockSlot },
                phaseDirector: store.Director);

            return new MilestoneFourBuildResult(
                playerClassification,
                labelApplicator,
                itemClassification,
                displayZone,
                returnRoute,
                storeZone,
                alertController,
                stockSlot,
                stockLedger);
        }

        private static StoreBuildResult BuildStoreSystems(
            Transform root,
            StoreScheduleDefinition schedule)
        {
            var directorObject = new GameObject("StorePhaseDirector");
            directorObject.transform.SetParent(root, false);
            var director = directorObject.AddComponent<StorePhaseDirector>();
            director.Configure(schedule);

            var dispatcher = directorObject.AddComponent<StoreScheduleEventDispatcher>();
            dispatcher.Configure(director, schedule);

            var announcementObject = new GameObject("StoreAnnouncements");
            announcementObject.transform.SetParent(root, false);
            var audioSource = announcementObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            var announcements = announcementObject.AddComponent<StoreAnnouncementController>();
            announcements.Configure(dispatcher, audioSource, true);

            return new StoreBuildResult(director, dispatcher, announcements);
        }

        private static void BuildLighting(
            Transform root,
            StoreScheduleEventDispatcher dispatcher,
            Material emergencyMaterial)
        {
            var lightObject = new GameObject("Directional Light");
            lightObject.transform.SetParent(root, false);
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.shadows = LightShadows.Soft;

            var aisleLights = new Light[4];
            float[] aislePositions = { 9f, 5f, 1f, -3f };
            for (int i = 0; i < aisleLights.Length; i++)
            {
                var aisleObject = new GameObject("Aisle Light " + (i + 1));
                aisleObject.transform.SetParent(root, false);
                aisleObject.transform.position = new Vector3(0f, 5.2f, aislePositions[i]);
                aisleObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                Light aisle = aisleObject.AddComponent<Light>();
                aisle.type = LightType.Spot;
                aisle.intensity = 4.2f;
                aisle.range = 11f;
                aisle.spotAngle = 95f;
                aisle.color = new Color(0.82f, 0.9f, 1f);
                aisle.shadows = LightShadows.None;
                aisleLights[i] = aisle;
            }

            var emergencyLights = new Light[2];
            for (int i = 0; i < emergencyLights.Length; i++)
            {
                float x = i == 0 ? -8f : 8f;
                GameObject fixture = CreatePrimitive(
                    "Emergency Fixture " + (i + 1),
                    PrimitiveType.Cube,
                    root,
                    new Vector3(x, 2.6f, 7.5f),
                    new Vector3(0.5f, 0.25f, 0.2f),
                    Quaternion.identity,
                    emergencyMaterial);
                UnityEngine.Object.DestroyImmediate(fixture.GetComponent<Collider>());
                Light emergency = fixture.AddComponent<Light>();
                emergency.type = LightType.Point;
                emergency.intensity = 1.8f;
                emergency.range = 9f;
                emergency.color = new Color(1f, 0.08f, 0.035f);
                emergency.shadows = LightShadows.None;
                emergencyLights[i] = emergency;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.25f, 0.32f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.16f, 0.18f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.09f, 0.11f);

            var controller = root.gameObject.AddComponent<StoreLightingController>();
            controller.Configure(dispatcher, light, aisleLights, emergencyLights);
        }

        private static void BuildStaffDoor(
            Transform root,
            StoreScheduleEventDispatcher dispatcher,
            Material doorMaterial,
            Material markerMaterial)
        {
            var doorRoot = new GameObject("Staff Door");
            doorRoot.transform.SetParent(root, false);

            Vector3 closedPosition = new Vector3(7f, 1.5f, 13f);
            Vector3 openPosition = new Vector3(7f, 4.85f, 13f);
            GameObject panel = CreatePrimitive(
                "Door Panel",
                PrimitiveType.Cube,
                doorRoot.transform,
                closedPosition,
                new Vector3(1.9f, 3f, 0.32f),
                Quaternion.identity,
                doorMaterial);

            GameObject marker = CreatePrimitive(
                "Employees Only Marker",
                PrimitiveType.Cube,
                panel.transform,
                closedPosition + new Vector3(0f, 0.25f, -0.18f),
                new Vector3(0.8f, 0.35f, 0.05f),
                Quaternion.identity,
                markerMaterial);
            UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());

            var controller = doorRoot.AddComponent<StaffDoorController>();
            controller.Configure(
                dispatcher,
                panel.transform,
                closedPosition,
                openPosition,
                1.25f);
            controller.ApplyImmediate(false);
        }

        private static void BuildTraffic(
            Transform root,
            StorePhaseDirector director,
            StoreScheduleEventDispatcher dispatcher,
            Material material)
        {
            BuildTrafficEvent(
                "Human Foot Traffic",
                root,
                director,
                dispatcher,
                StoreScheduleChannels.HumanFootTraffic,
                new Vector3(-10f, 1.2f, 1f),
                new Vector3(10f, 1.2f, 1f),
                4.5f,
                2.4f,
                7f,
                13f,
                material,
                true);
            BuildTrafficEvent(
                "Shopping Cart Traffic",
                root,
                director,
                dispatcher,
                StoreScheduleChannels.ShoppingCartTraffic,
                new Vector3(10f, 0.85f, 6f),
                new Vector3(-10f, 0.85f, 6f),
                7f,
                3.2f,
                10f,
                17f,
                material,
                false);
        }

        private static void BuildTrafficEvent(
            string name,
            Transform root,
            StorePhaseDirector director,
            StoreScheduleEventDispatcher dispatcher,
            string channel,
            Vector3 start,
            Vector3 end,
            float initialDelay,
            float travelDuration,
            float openDelay,
            float warningDelay,
            Material material,
            bool humanFoot)
        {
            var controllerObject = new GameObject(name);
            controllerObject.transform.SetParent(root, false);

            var payload = new GameObject("Payload");
            payload.transform.SetParent(controllerObject.transform, false);
            payload.transform.position = start;
            var rigidbody = payload.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            if (humanFoot)
            {
                CreatePrimitive(
                    "Giant Shoe",
                    PrimitiveType.Capsule,
                    payload.transform,
                    start,
                    new Vector3(1.8f, 1.2f, 2.8f),
                    Quaternion.Euler(0f, 0f, 90f),
                    material);
            }
            else
            {
                CreatePrimitive(
                    "Cart Basket",
                    PrimitiveType.Cube,
                    payload.transform,
                    start + Vector3.up * 0.45f,
                    new Vector3(3.2f, 1.2f, 2f),
                    Quaternion.identity,
                    material);
                CreatePrimitive(
                    "Cart Wheel Left",
                    PrimitiveType.Cylinder,
                    payload.transform,
                    start + new Vector3(-1.1f, -0.55f, 0f),
                    new Vector3(0.42f, 0.25f, 0.42f),
                    Quaternion.Euler(90f, 0f, 0f),
                    material);
                CreatePrimitive(
                    "Cart Wheel Right",
                    PrimitiveType.Cylinder,
                    payload.transform,
                    start + new Vector3(1.1f, -0.55f, 0f),
                    new Vector3(0.42f, 0.25f, 0.42f),
                    Quaternion.Euler(90f, 0f, 0f),
                    material);
            }

            var trafficEvent = controllerObject.AddComponent<ScriptedStoreTrafficEvent>();
            trafficEvent.Configure(
                dispatcher,
                director,
                channel,
                payload.transform,
                start,
                end,
                initialDelay,
                travelDuration,
                openDelay,
                warningDelay);
            payload.SetActive(false);
        }

        private static void BuildToyDemoDevice(
            Transform root,
            StoreScheduleEventDispatcher dispatcher,
            Material material)
        {
            var controllerObject = new GameObject("Toy Demo Device");
            controllerObject.transform.SetParent(root, false);
            GameObject payload = CreatePrimitive(
                "Toy Demo Beacon",
                PrimitiveType.Sphere,
                controllerObject.transform,
                new Vector3(5.5f, 0.55f, -1.5f),
                Vector3.one * 0.65f,
                Quaternion.identity,
                material);
            UnityEngine.Object.DestroyImmediate(payload.GetComponent<Collider>());
            var binding = controllerObject.AddComponent<StoreDevicePhaseBinding>();
            binding.Configure(dispatcher, StoreScheduleChannels.ToyDemo, payload);
        }

        private static void BuildStoreUi(
            Transform root,
            StorePhaseDirector director,
            StoreAnnouncementController announcements)
        {
            var canvasObject = new GameObject("StoreHudCanvas");
            canvasObject.transform.SetParent(root, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 8;

            TextMeshProUGUI phaseLabel = CreateUiLabel(
                "PhaseLabel",
                canvasObject.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(24f, -24f),
                new Vector2(340f, 44f),
                27f,
                TextAlignmentOptions.TopLeft,
                "STORE OPEN");
            TextMeshProUGUI timerLabel = CreateUiLabel(
                "TimerLabel",
                canvasObject.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(24f, -68f),
                new Vector2(260f, 46f),
                30f,
                TextAlignmentOptions.TopLeft,
                "06:00");
            TextMeshProUGUI subtitleLabel = CreateUiLabel(
                "AnnouncementSubtitle",
                canvasObject.transform,
                new Vector2(0.5f, 0.08f),
                new Vector2(0.5f, 0.08f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(1000f, 100f),
                30f,
                TextAlignmentOptions.Center,
                string.Empty);
            subtitleLabel.textWrappingMode = TextWrappingModes.Normal;
            subtitleLabel.gameObject.SetActive(false);

            var hud = canvasObject.AddComponent<StorePhaseHudPresenter>();
            hud.Configure(director, phaseLabel, timerLabel);
            var subtitles = canvasObject.AddComponent<StoreSubtitlePresenter>();
            subtitles.Configure(announcements, subtitleLabel);
        }

        private static void BuildMilestoneFourUi(
            Transform root,
            MilestoneFourBuildResult milestoneFour)
        {
            var classificationCanvasObject = new GameObject("ClassificationHudCanvas");
            classificationCanvasObject.transform.SetParent(root, false);
            var classificationCanvas = classificationCanvasObject.AddComponent<Canvas>();
            classificationCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            classificationCanvas.sortingOrder = 8;
            TextMeshProUGUI classificationLabel = CreateUiLabel(
                "ClassificationStatusLabel",
                classificationCanvasObject.transform,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, -84f),
                new Vector2(720f, 145f),
                18f,
                TextAlignmentOptions.TopRight,
                string.Empty);
            classificationLabel.textWrappingMode = TextWrappingModes.Normal;
            var classificationPresenter =
                classificationCanvasObject.AddComponent<ClassificationHudPresenter>();
            classificationPresenter.Configure(
                milestoneFour.PlayerClassification,
                milestoneFour.LabelApplicator,
                classificationLabel);

            var alertCanvasObject = new GameObject("ZoneAlertCanvas");
            alertCanvasObject.transform.SetParent(root, false);
            var alertCanvas = alertCanvasObject.AddComponent<Canvas>();
            alertCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            alertCanvas.sortingOrder = 8;
            TextMeshProUGUI alertLabel = CreateUiLabel(
                "ZoneAlertLabel",
                alertCanvasObject.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(24f, -122f),
                new Vector2(520f, 100f),
                19f,
                TextAlignmentOptions.TopLeft,
                string.Empty);
            var alertPresenter = alertCanvasObject.AddComponent<ZoneAlertPresenter>();
            alertPresenter.Configure(
                milestoneFour.StoreZone,
                milestoneFour.StockLedger,
                alertLabel);
        }

        private static TextMeshProUGUI CreateUiLabel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 size,
            float fontSize,
            TextAlignmentOptions alignment,
            string text)
        {
            var labelObject = new GameObject(name, typeof(RectTransform));
            labelObject.transform.SetParent(parent, false);
            var rect = (RectTransform)labelObject.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = Color.white;
            label.text = text;
            return label;
        }

        private static void BuildDebugPanel(
            Transform root,
            StorePhaseDirector director,
            StoreAnnouncementController announcements,
            MilestoneFourBuildResult milestoneFour)
        {
            var debugObject = new GameObject("PrototypeDebugPanel");
            debugObject.transform.SetParent(root, false);
            var panel = debugObject.AddComponent<PrototypeDebugPanel>();
            panel.Configure(director, announcements);
            panel.ConfigureRules(
                milestoneFour.PlayerClassification,
                milestoneFour.LabelApplicator,
                milestoneFour.AlertController,
                milestoneFour.StockLedger);
        }

        private static GeneratedPrototypeRoot FindGeneratedRoot(Scene scene)
        {
            GeneratedPrototypeRoot found = null;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GeneratedPrototypeRoot candidate = roots[i].GetComponent<GeneratedPrototypeRoot>();
                if (candidate == null)
                {
                    continue;
                }

                if (found != null)
                {
                    throw new InvalidOperationException(
                        "VerticalSlice contains more than one generated root.");
                }

                found = candidate;
            }

            return found;
        }

        private static void ValidateNoUserCamera(Scene scene, GeneratedPrototypeRoot generatedRoot)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (generatedRoot != null && root == generatedRoot.gameObject)
                {
                    continue;
                }

                if (root.GetComponentInChildren<Camera>(true) != null)
                {
                    throw new InvalidOperationException(
                        "A user-owned Camera exists outside the generated root. " +
                        "Resolve the camera conflict before rebuilding the scene.");
                }
            }
        }

        private static void ValidateBuiltScene(Scene scene)
        {
            int cameraCount = 0;
            int listenerCount = 0;
            int brainCount = 0;
            int playerCount = 0;
            int directorCount = 0;
            int dispatcherCount = 0;
            int lightingCount = 0;
            int announcementCount = 0;
            int staffDoorCount = 0;
            int trafficCount = 0;
            int phaseHudCount = 0;
            int subtitleCount = 0;
            int debugPanelCount = 0;
            int carryControllerCount = 0;
            int worldItemCount = 0;
            int carryableCount = 0;
            int carryHandleCount = 0;
            int miniCartCount = 0;
            int cartLoadAnchorCount = 0;
            int generatorSocketCount = 0;
            int carryStatusCount = 0;
            int playerClassificationCount = 0;
            int itemClassificationCount = 0;
            int labelApplicatorCount = 0;
            int displayZoneCount = 0;
            int returnRouteCount = 0;
            int storeZoneCount = 0;
            int alertControllerCount = 0;
            int stockLedgerCount = 0;
            int stockSlotCount = 0;
            int classificationHudCount = 0;
            int zoneAlertHudCount = 0;
            int navMeshSurfaceCount = 0;
            int playerCaptureCount = 0;
            int transportDestinationCount = 0;
            int auditorCount = 0;
            int perceptionCount = 0;
            int recoveryCartCount = 0;
            int patrolRouteCount = 0;
            int noiseSystemCount = 0;
            int noiseEmitterCount = 0;
            int phaseBinderCount = 0;
            int aiDebugPanelCount = 0;
            int navMeshAgentCount = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                cameraCount += roots[i].GetComponentsInChildren<Camera>(true).Length;
                listenerCount += roots[i].GetComponentsInChildren<AudioListener>(true).Length;
                brainCount += roots[i].GetComponentsInChildren<CinemachineBrain>(true).Length;
                playerCount += roots[i].GetComponentsInChildren<PlayerController>(true).Length;
                directorCount += roots[i].GetComponentsInChildren<StorePhaseDirector>(true).Length;
                dispatcherCount += roots[i]
                    .GetComponentsInChildren<StoreScheduleEventDispatcher>(true).Length;
                lightingCount += roots[i]
                    .GetComponentsInChildren<StoreLightingController>(true).Length;
                announcementCount += roots[i]
                    .GetComponentsInChildren<StoreAnnouncementController>(true).Length;
                staffDoorCount += roots[i]
                    .GetComponentsInChildren<StaffDoorController>(true).Length;
                trafficCount += roots[i]
                    .GetComponentsInChildren<ScriptedStoreTrafficEvent>(true).Length;
                phaseHudCount += roots[i]
                    .GetComponentsInChildren<StorePhaseHudPresenter>(true).Length;
                subtitleCount += roots[i]
                    .GetComponentsInChildren<StoreSubtitlePresenter>(true).Length;
                debugPanelCount += roots[i]
                    .GetComponentsInChildren<PrototypeDebugPanel>(true).Length;
                carryControllerCount += roots[i]
                    .GetComponentsInChildren<PlayerCarryController>(true).Length;
                worldItemCount += roots[i]
                    .GetComponentsInChildren<WorldItem>(true).Length;
                carryableCount += roots[i]
                    .GetComponentsInChildren<CarryableObject>(true).Length;
                carryHandleCount += roots[i]
                    .GetComponentsInChildren<CarryHandle>(true).Length;
                miniCartCount += roots[i]
                    .GetComponentsInChildren<MiniCart>(true).Length;
                cartLoadAnchorCount += roots[i]
                    .GetComponentsInChildren<CartLoadAnchor>(true).Length;
                generatorSocketCount += roots[i]
                    .GetComponentsInChildren<BatteryGeneratorSocket>(true).Length;
                carryStatusCount += roots[i]
                    .GetComponentsInChildren<CarryStatusPresenter>(true).Length;
                playerClassificationCount += roots[i]
                    .GetComponentsInChildren<PlayerClassificationController>(true).Length;
                itemClassificationCount += roots[i]
                    .GetComponentsInChildren<WorldItemClassificationController>(true).Length;
                labelApplicatorCount += roots[i]
                    .GetComponentsInChildren<LabelApplicator>(true).Length;
                displayZoneCount += roots[i]
                    .GetComponentsInChildren<DisplayZone>(true).Length;
                returnRouteCount += roots[i]
                    .GetComponentsInChildren<ReturnRoute>(true).Length;
                storeZoneCount += roots[i]
                    .GetComponentsInChildren<StoreZone>(true).Length;
                alertControllerCount += roots[i]
                    .GetComponentsInChildren<ZoneAlertController>(true).Length;
                stockLedgerCount += roots[i]
                    .GetComponentsInChildren<StockLedger>(true).Length;
                stockSlotCount += roots[i]
                    .GetComponentsInChildren<StockSlot>(true).Length;
                classificationHudCount += roots[i]
                    .GetComponentsInChildren<ClassificationHudPresenter>(true).Length;
                zoneAlertHudCount += roots[i]
                    .GetComponentsInChildren<ZoneAlertPresenter>(true).Length;
                navMeshSurfaceCount += roots[i]
                    .GetComponentsInChildren<NavMeshSurface>(true).Length;
                playerCaptureCount += roots[i]
                    .GetComponentsInChildren<PlayerCaptureController>(true).Length;
                transportDestinationCount += roots[i]
                    .GetComponentsInChildren<TransportDestination>(true).Length;
                auditorCount += roots[i]
                    .GetComponentsInChildren<AuditorBrain>(true).Length;
                perceptionCount += roots[i]
                    .GetComponentsInChildren<AuditorPerception>(true).Length;
                recoveryCartCount += roots[i]
                    .GetComponentsInChildren<RecoveryCartBrain>(true).Length;
                patrolRouteCount += roots[i]
                    .GetComponentsInChildren<PatrolRoute>(true).Length;
                noiseSystemCount += roots[i]
                    .GetComponentsInChildren<NoiseEventSystem>(true).Length;
                noiseEmitterCount += roots[i]
                    .GetComponentsInChildren<PlayerNoiseEmitter>(true).Length;
                phaseBinderCount += roots[i]
                    .GetComponentsInChildren<StoreAiPhaseBinder>(true).Length;
                aiDebugPanelCount += roots[i]
                    .GetComponentsInChildren<StoreAiDebugPanel>(true).Length;
                navMeshAgentCount += roots[i]
                    .GetComponentsInChildren<NavMeshAgent>(true).Length;
            }

            if (cameraCount != 1 || listenerCount != 1 || brainCount != 1 || playerCount != 1 ||
                directorCount != 1 || dispatcherCount != 1 || lightingCount != 1 ||
                announcementCount != 1 || staffDoorCount != 1 || trafficCount != 2 ||
                phaseHudCount != 1 || subtitleCount != 1 || debugPanelCount != 1 ||
                carryControllerCount != 1 || worldItemCount != 2 || carryableCount != 2 ||
                carryHandleCount != 3 || miniCartCount != 1 || cartLoadAnchorCount != 1 ||
                generatorSocketCount != 1 || carryStatusCount != 1 ||
                playerClassificationCount != 1 || itemClassificationCount != 1 ||
                labelApplicatorCount != 1 || displayZoneCount != 1 ||
                returnRouteCount != 1 || storeZoneCount != 1 ||
                alertControllerCount != 1 || stockLedgerCount != 1 || stockSlotCount != 1 ||
                classificationHudCount != 1 || zoneAlertHudCount != 1 ||
                navMeshSurfaceCount != 1 || playerCaptureCount != 1 ||
                transportDestinationCount != 1 || auditorCount != 1 ||
                perceptionCount != 1 || recoveryCartCount != 1 || patrolRouteCount != 2 ||
                noiseSystemCount != 1 || noiseEmitterCount != 1 || phaseBinderCount != 1 ||
                aiDebugPanelCount != 1 || navMeshAgentCount != 2)
            {
                throw new InvalidOperationException(
                    "Generated scene validation failed. Camera=" + cameraCount +
                    ", AudioListener=" + listenerCount +
                    ", CinemachineBrain=" + brainCount +
                    ", Player=" + playerCount +
                    ", StorePhaseDirector=" + directorCount +
                    ", Dispatcher=" + dispatcherCount +
                    ", Lighting=" + lightingCount +
                    ", Announcement=" + announcementCount +
                    ", StaffDoor=" + staffDoorCount +
                    ", Traffic=" + trafficCount +
                    ", PhaseHud=" + phaseHudCount +
                    ", Subtitle=" + subtitleCount +
                    ", DebugPanel=" + debugPanelCount +
                    ", PlayerCarryController=" + carryControllerCount +
                    ", WorldItem=" + worldItemCount +
                    ", CarryableObject=" + carryableCount +
                    ", CarryHandle=" + carryHandleCount +
                    ", MiniCart=" + miniCartCount +
                    ", CartLoadAnchor=" + cartLoadAnchorCount +
                    ", BatteryGeneratorSocket=" + generatorSocketCount +
                    ", CarryStatusPresenter=" + carryStatusCount +
                    ", PlayerClassification=" + playerClassificationCount +
                    ", ItemClassification=" + itemClassificationCount +
                    ", LabelApplicator=" + labelApplicatorCount +
                    ", DisplayZone=" + displayZoneCount +
                    ", ReturnRoute=" + returnRouteCount +
                    ", StoreZone=" + storeZoneCount +
                    ", ZoneAlertController=" + alertControllerCount +
                    ", StockLedger=" + stockLedgerCount +
                    ", StockSlot=" + stockSlotCount +
                    ", ClassificationHud=" + classificationHudCount +
                    ", ZoneAlertHud=" + zoneAlertHudCount +
                    ", NavMeshSurface=" + navMeshSurfaceCount +
                    ", PlayerCaptureController=" + playerCaptureCount +
                    ", TransportDestination=" + transportDestinationCount +
                    ", AuditorBrain=" + auditorCount +
                    ", AuditorPerception=" + perceptionCount +
                    ", RecoveryCartBrain=" + recoveryCartCount +
                    ", PatrolRoute=" + patrolRouteCount +
                    ", NoiseEventSystem=" + noiseSystemCount +
                    ", PlayerNoiseEmitter=" + noiseEmitterCount +
                    ", StoreAiPhaseBinder=" + phaseBinderCount +
                    ", StoreAiDebugPanel=" + aiDebugPanelCount +
                    ", NavMeshAgent=" + navMeshAgentCount + ".");
            }

            DisplayZone displayZone = FindInScene<DisplayZone>(roots);
            ReturnRoute returnRoute = FindInScene<ReturnRoute>(roots);
            StoreZone storeZone = FindInScene<StoreZone>(roots);
            StockSlot stockSlot = FindInScene<StockSlot>(roots);
            NavMeshSurface navMeshSurface = FindInScene<NavMeshSurface>(roots);
            PlayerCaptureController captureController =
                FindInScene<PlayerCaptureController>(roots);
            TransportDestination transportDestination =
                FindInScene<TransportDestination>(roots);
            AuditorBrain auditor = FindInScene<AuditorBrain>(roots);
            RecoveryCartBrain recoveryCart = FindInScene<RecoveryCartBrain>(roots);
            StoreAiPhaseBinder phaseBinder = FindInScene<StoreAiPhaseBinder>(roots);
            NoiseEventSystem noiseSystem = FindInScene<NoiseEventSystem>(roots);
            PlayerNoiseEmitter noiseEmitter = FindInScene<PlayerNoiseEmitter>(roots);
            if (displayZone == null || displayZone.Trigger == null || !displayZone.Trigger.isTrigger ||
                returnRoute == null || returnRoute.Trigger == null || !returnRoute.Trigger.isTrigger ||
                returnRoute.Destination == null || storeZone == null || storeZone.Trigger == null ||
                !storeZone.Trigger.isTrigger || storeZone.AlertController == null ||
                stockSlot == null || stockSlot.Trigger == null || !stockSlot.Trigger.isTrigger ||
                stockSlot.TrackedItem == null || stockSlot.ExpectedDefinition == null ||
                !ReferenceEquals(stockSlot.TrackedItem.Definition, stockSlot.ExpectedDefinition) ||
                navMeshSurface == null || navMeshSurface.navMeshData == null ||
                !string.Equals(
                    AssetDatabase.GetAssetPath(navMeshSurface.navMeshData),
                    VerticalSliceNavMeshAssetPath,
                    StringComparison.Ordinal) ||
                captureController == null || transportDestination == null ||
                !string.Equals(
                    transportDestination.DestinationId,
                    returnRoute.DestinationId,
                    StringComparison.Ordinal) ||
                transportDestination.transform != returnRoute.Destination ||
                auditor == null || auditor.Archetype == null || auditor.Agent == null ||
                auditor.Perception == null || auditor.PatrolRoute == null ||
                auditor.PackagePrototype == null || auditor.ReturnDestination != transportDestination ||
                auditor.RecoveryCart == null || auditor.TargetCount != 1 ||
                recoveryCart == null || recoveryCart.Archetype == null ||
                recoveryCart.Agent == null || recoveryCart.PatrolRoute == null ||
                recoveryCart.DefaultDestination != transportDestination ||
                recoveryCart.ReturnItemTargetCount != 1 ||
                phaseBinder == null || phaseBinder.AgentCount != 2 ||
                noiseSystem == null || noiseEmitter == null ||
                noiseEmitter.NoiseEventSystem != noiseSystem)
            {
                throw new InvalidOperationException(
                    "Generated Milestone 4/5 references, navigation, or trigger volumes are invalid.");
            }
        }

        private static TComponent FindInScene<TComponent>(GameObject[] roots)
            where TComponent : Component
        {
            for (int i = 0; i < roots.Length; i++)
            {
                TComponent component = roots[i].GetComponentInChildren<TComponent>(true);
                if (component != null)
                {
                    return component;
                }
            }

            return null;
        }

        private static Transform CreateGroup(string name, Transform parent)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        private static GameObject CreatePrimitive(
            string name,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 position,
            Vector3 scale,
            Quaternion rotation,
            Material material)
        {
            GameObject result = GameObject.CreatePrimitive(primitiveType);
            result.name = name;
            result.transform.SetParent(parent, false);
            result.transform.SetPositionAndRotation(position, rotation);
            result.transform.localScale = scale;
            Renderer renderer = result.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            return result;
        }

        private static Material EnsureMaterial(string assetPath, Color color)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                if (shader == null)
                {
                    throw new InvalidOperationException("No compatible prototype shader was found.");
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, assetPath);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static int RequireLayer(string layerName)
        {
            int layer = LayerMask.NameToLayer(layerName);
            if (layer < 0)
            {
                throw new InvalidOperationException("Required layer is missing: " + layerName + ".");
            }

            return layer;
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                SetLayerRecursively(root.transform.GetChild(i).gameObject, layer);
            }
        }

        private readonly struct PlayerBuildResult
        {
            public PlayerBuildResult(
                GameObject playerObject,
                PlayerController controller,
                PlayerMotor motor,
                Transform cameraTarget,
                PlayerInteractor interactor,
                PlayerCarryController carryController,
                PlayerCaptureController captureController)
            {
                PlayerObject = playerObject;
                Controller = controller;
                Motor = motor;
                CameraTarget = cameraTarget;
                Interactor = interactor;
                CarryController = carryController;
                CaptureController = captureController;
            }

            public GameObject PlayerObject { get; }
            public PlayerController Controller { get; }
            public PlayerMotor Motor { get; }
            public Transform CameraTarget { get; }
            public PlayerInteractor Interactor { get; }
            public PlayerCarryController CarryController { get; }
            public PlayerCaptureController CaptureController { get; }
        }

        private readonly struct MilestoneThreeBuildResult
        {
            public MilestoneThreeBuildResult(
                GameObject battery,
                WorldItem batteryWorldItem,
                CarryableObject batteryCarryable)
            {
                Battery = battery;
                BatteryWorldItem = batteryWorldItem;
                BatteryCarryable = batteryCarryable;
            }

            public GameObject Battery { get; }
            public WorldItem BatteryWorldItem { get; }
            public CarryableObject BatteryCarryable { get; }
        }

        private readonly struct MilestoneFourBuildResult
        {
            public MilestoneFourBuildResult(
                PlayerClassificationController playerClassification,
                LabelApplicator labelApplicator,
                WorldItemClassificationController itemClassification,
                DisplayZone displayZone,
                ReturnRoute returnRoute,
                StoreZone storeZone,
                ZoneAlertController alertController,
                StockSlot stockSlot,
                StockLedger stockLedger)
            {
                PlayerClassification = playerClassification;
                LabelApplicator = labelApplicator;
                ItemClassification = itemClassification;
                DisplayZone = displayZone;
                ReturnRoute = returnRoute;
                StoreZone = storeZone;
                AlertController = alertController;
                StockSlot = stockSlot;
                StockLedger = stockLedger;
            }

            public PlayerClassificationController PlayerClassification { get; }
            public LabelApplicator LabelApplicator { get; }
            public WorldItemClassificationController ItemClassification { get; }
            public DisplayZone DisplayZone { get; }
            public ReturnRoute ReturnRoute { get; }
            public StoreZone StoreZone { get; }
            public ZoneAlertController AlertController { get; }
            public StockSlot StockSlot { get; }
            public StockLedger StockLedger { get; }
        }

        private readonly struct MilestoneFiveBuildResult
        {
            public MilestoneFiveBuildResult(
                AuditorBrain auditor,
                RecoveryCartBrain recoveryCart,
                StoreAiPhaseBinder phaseBinder,
                StoreAiDebugPanel debugPanel,
                NoiseEventSystem noiseSystem,
                PlayerNoiseEmitter noiseEmitter,
                TransportDestination returnDestination,
                PatrolRoute auditorRoute,
                PatrolRoute recoveryCartRoute,
                NavMeshAgent auditorAgent,
                NavMeshAgent recoveryCartAgent,
                Transform[] navigationPoints)
            {
                Auditor = auditor;
                RecoveryCart = recoveryCart;
                PhaseBinder = phaseBinder;
                DebugPanel = debugPanel;
                NoiseSystem = noiseSystem;
                NoiseEmitter = noiseEmitter;
                ReturnDestination = returnDestination;
                AuditorRoute = auditorRoute;
                RecoveryCartRoute = recoveryCartRoute;
                AuditorAgent = auditorAgent;
                RecoveryCartAgent = recoveryCartAgent;
                NavigationPoints = navigationPoints ?? Array.Empty<Transform>();
            }

            public AuditorBrain Auditor { get; }
            public RecoveryCartBrain RecoveryCart { get; }
            public StoreAiPhaseBinder PhaseBinder { get; }
            public StoreAiDebugPanel DebugPanel { get; }
            public NoiseEventSystem NoiseSystem { get; }
            public PlayerNoiseEmitter NoiseEmitter { get; }
            public TransportDestination ReturnDestination { get; }
            public PatrolRoute AuditorRoute { get; }
            public PatrolRoute RecoveryCartRoute { get; }
            public NavMeshAgent AuditorAgent { get; }
            public NavMeshAgent RecoveryCartAgent { get; }
            public Transform[] NavigationPoints { get; }
        }

        private readonly struct StoreBuildResult
        {
            public StoreBuildResult(
                StorePhaseDirector director,
                StoreScheduleEventDispatcher dispatcher,
                StoreAnnouncementController announcementController)
            {
                Director = director;
                Dispatcher = dispatcher;
                AnnouncementController = announcementController;
            }

            public StorePhaseDirector Director { get; }
            public StoreScheduleEventDispatcher Dispatcher { get; }
            public StoreAnnouncementController AnnouncementController { get; }
        }
    }
}
