using System;
using System.Collections.Generic;
using System.IO;
using AfterClosing.AI;
using AfterClosing.Core.Identification;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Classification;
using AfterClosing.Gameplay.Input;
using AfterClosing.Gameplay.Interaction;
using AfterClosing.Gameplay.Items;
using AfterClosing.Gameplay.Player;
using AfterClosing.Gameplay.Store;
using AfterClosing.Editor.ProjectSetup;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace AfterClosing.Editor.Validation
{
    public static class AfterClosingProjectValidator
    {
        private const string MenuPath = "Tools/After Closing/Validate Project";

        [Serializable]
        private sealed class AssemblyDefinitionData
        {
            public string name;
            public string[] references;
            public string[] includePlatforms;
            public string[] excludePlatforms;
            public string[] optionalUnityReferences;
            public bool autoReferenced;
        }

        [MenuItem(MenuPath, priority = 101)]
        public static void ValidateFromMenu()
        {
            ProjectValidationReport report = Validate();
            LogReport(report);
        }

        public static void RunFromCommandLine()
        {
            ProjectValidationReport report = Validate();
            LogReport(report);

            if (report.HasErrors)
            {
                throw new InvalidOperationException(
                    "After Closing project validation failed with " + report.ErrorCount + " error(s).");
            }
        }

        public static ProjectValidationReport Validate()
        {
            var report = new ProjectValidationReport();

            ValidateFolders(report);
            ValidateAssemblyDefinitions(report);
            ValidateScenes(report);
            ValidateLayers(report);
            ValidateInputActions(report);
            ValidateStoreSchedule(report);
            ValidatePrototypeItems(report);
            ValidatePrototypeClassifications(report);
            ValidatePrototypeAi(report);
            ValidateVerticalSliceStoreSystems(report);
            ValidateVerticalSliceMilestoneThreeSystems(report);
            ValidateVerticalSliceMilestoneFourSystems(report);
            ValidateVerticalSliceMilestoneFiveSystems(report);
            ValidateIdentifiedAssets(report);

            if (report.Issues.Count == 0)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV000",
                    ProjectValidationSeverity.Info,
                    "All configured project checks passed."));
            }

            return report;
        }

        private static void ValidateFolders(ProjectValidationReport report)
        {
            for (int i = 0; i < AfterClosingProjectPaths.RequiredFolders.Length; i++)
            {
                string folder = AfterClosingProjectPaths.RequiredFolders[i];
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV001",
                        ProjectValidationSeverity.Error,
                        "Required folder is missing.",
                        folder));
                }
            }
        }

        private static void ValidateAssemblyDefinitions(ProjectValidationReport report)
        {
            for (int i = 0; i < AfterClosingProjectPaths.RequiredAssemblyDefinitionPaths.Length; i++)
            {
                string path = AfterClosingProjectPaths.RequiredAssemblyDefinitionPaths[i];
                if (AssetDatabase.LoadAssetAtPath<TextAsset>(path) == null)
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV002",
                        ProjectValidationSeverity.Error,
                        "Required assembly definition is missing.",
                        path));
                }
            }

            ValidateAssemblyDefinition(
                report,
                AfterClosingProjectPaths.GameRoot + "/Scripts/Core/AfterClosing.Core.asmdef",
                "AfterClosing.Core",
                Array.Empty<string>(),
                false,
                false);
            ValidateAssemblyDefinition(
                report,
                AfterClosingProjectPaths.GameRoot + "/Scripts/AfterClosing.Gameplay.asmdef",
                "AfterClosing.Gameplay",
                new[] { "AfterClosing.Core", "Unity.InputSystem" },
                false,
                false);
            ValidateAssemblyDefinition(
                report,
                AfterClosingProjectPaths.GameRoot + "/Scripts/AI/AfterClosing.AI.asmdef",
                "AfterClosing.AI",
                new[]
                {
                    "AfterClosing.Core",
                    "AfterClosing.Gameplay",
                    "Unity.AI.Navigation"
                },
                false,
                false);
            ValidateAssemblyDefinition(
                report,
                AfterClosingProjectPaths.GameRoot + "/Scripts/UI/AfterClosing.UI.asmdef",
                "AfterClosing.UI",
                new[] { "AfterClosing.Core", "AfterClosing.Gameplay", "Unity.TextMeshPro" },
                false,
                false);
            ValidateAssemblyDefinition(
                report,
                AfterClosingProjectPaths.GameRoot + "/Scripts/Networking/AfterClosing.Networking.asmdef",
                "AfterClosing.Networking",
                new[] { "AfterClosing.Core", "AfterClosing.Gameplay" },
                false,
                false);
            ValidateAssemblyDefinition(
                report,
                AfterClosingProjectPaths.GameRoot + "/Editor/AfterClosing.Editor.asmdef",
                "AfterClosing.Editor",
                new[]
                {
                    "AfterClosing.Core",
                    "AfterClosing.Gameplay",
                    "AfterClosing.AI",
                    "AfterClosing.UI",
                    "Unity.AI.Navigation",
                    "Unity.Cinemachine",
                    "Unity.InputSystem",
                    "Unity.TextMeshPro"
                },
                true,
                false);
            ValidateAssemblyDefinition(
                report,
                AfterClosingProjectPaths.GameRoot + "/Tests/EditMode/AfterClosing.Tests.EditMode.asmdef",
                "AfterClosing.Tests.EditMode",
                new[]
                {
                    "AfterClosing.Core",
                    "AfterClosing.Gameplay",
                    "AfterClosing.AI",
                    "Unity.InputSystem"
                },
                true,
                true);
            ValidateAssemblyDefinition(
                report,
                AfterClosingProjectPaths.GameRoot + "/Tests/PlayMode/AfterClosing.Tests.PlayMode.asmdef",
                "AfterClosing.Tests.PlayMode",
                new[]
                {
                    "AfterClosing.Core",
                    "AfterClosing.Gameplay",
                    "AfterClosing.AI",
                    "Unity.Cinemachine"
                },
                false,
                true);
        }

        private static void ValidateAssemblyDefinition(
            ProjectValidationReport report,
            string assetPath,
            string expectedName,
            string[] requiredReferences,
            bool editorOnly,
            bool testAssembly)
        {
            string absolutePath = ToAbsoluteProjectPath(assetPath);
            if (!File.Exists(absolutePath))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV003",
                    ProjectValidationSeverity.Error,
                    "Assembly definition exists in the Asset Database but cannot be read from disk.",
                    assetPath));
                return;
            }

            AssemblyDefinitionData definition;
            try
            {
                definition = JsonUtility.FromJson<AssemblyDefinitionData>(File.ReadAllText(absolutePath));
            }
            catch (Exception exception)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV003",
                    ProjectValidationSeverity.Error,
                    "Assembly definition JSON could not be read: " + exception.Message,
                    assetPath));
                return;
            }

            if (definition == null || !string.Equals(definition.name, expectedName, StringComparison.Ordinal))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV003",
                    ProjectValidationSeverity.Error,
                    "Assembly name must be " + expectedName + ".",
                    assetPath));
                return;
            }

            if (!SetEquals(definition.references, requiredReferences))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV003",
                    ProjectValidationSeverity.Error,
                    "Assembly references must exactly match: " + FormatValues(requiredReferences) + ".",
                    assetPath));
            }

            string[] expectedPlatforms = editorOnly ? new[] { "Editor" } : Array.Empty<string>();
            if (!SetEquals(definition.includePlatforms, expectedPlatforms))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV003",
                    ProjectValidationSeverity.Error,
                    editorOnly
                        ? "Assembly must be restricted exclusively to the Editor platform."
                        : "Runtime assembly must not be restricted to an Editor platform.",
                    assetPath));
            }

            if (!SetEquals(definition.excludePlatforms, Array.Empty<string>()))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV003",
                    ProjectValidationSeverity.Error,
                    "Assembly must not exclude runtime platforms.",
                    assetPath));
            }

            if (definition.autoReferenced)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV003",
                    ProjectValidationSeverity.Error,
                    "AfterClosing assemblies must keep autoReferenced disabled.",
                    assetPath));
            }

            string[] expectedOptionalReferences = testAssembly
                ? new[] { "TestAssemblies" }
                : Array.Empty<string>();
            if (!SetEquals(definition.optionalUnityReferences, expectedOptionalReferences))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV003",
                    ProjectValidationSeverity.Error,
                    testAssembly
                        ? "Test assembly must reference only TestAssemblies as an optional Unity reference."
                        : "Non-test assembly must not reference TestAssemblies.",
                    assetPath));
            }
        }

        private static void ValidateScenes(ProjectValidationReport report)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(AfterClosingProjectPaths.BootScene) == null)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV004",
                    ProjectValidationSeverity.Error,
                    "Boot scene is missing.",
                    AfterClosingProjectPaths.BootScene));
            }
            else
            {
                ValidateBootstrapCount(report);
                ValidateStartupSceneLoaderCount(report);
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(AfterClosingProjectPaths.VerticalSliceScene) == null)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV004",
                    ProjectValidationSeverity.Error,
                    "Vertical Slice scene is missing.",
                    AfterClosingProjectPaths.VerticalSliceScene));
            }

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0 ||
                !string.Equals(scenes[0].path, AfterClosingProjectPaths.BootScene, StringComparison.Ordinal) ||
                !scenes[0].enabled)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV004",
                    ProjectValidationSeverity.Error,
                    "Boot scene must be the first enabled scene in Build Settings.",
                    AfterClosingProjectPaths.BootScene));
            }

            if (scenes.Length < 2 ||
                !string.Equals(
                    scenes[1].path,
                    AfterClosingProjectPaths.VerticalSliceScene,
                    StringComparison.Ordinal) ||
                !scenes[1].enabled)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV004",
                    ProjectValidationSeverity.Error,
                    "Vertical Slice scene must be the second enabled scene in Build Settings.",
                    AfterClosingProjectPaths.VerticalSliceScene));
            }
        }

        private static void ValidateBootstrapCount(ProjectValidationReport report)
        {
            string bootstrapGuid =
                AssetDatabase.AssetPathToGUID(AfterClosingProjectPaths.GameBootstrapScript);
            if (string.IsNullOrEmpty(bootstrapGuid))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV004",
                    ProjectValidationSeverity.Error,
                    "GameBootstrap script GUID could not be resolved.",
                    AfterClosingProjectPaths.GameBootstrapScript));
                return;
            }

            string scenePath = ToAbsoluteProjectPath(AfterClosingProjectPaths.BootScene);
            if (!File.Exists(scenePath))
            {
                return;
            }

            string sceneText = File.ReadAllText(scenePath);
            int bootstrapCount = CountOccurrences(sceneText, "guid: " + bootstrapGuid);
            if (bootstrapCount != 1)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV004",
                    ProjectValidationSeverity.Error,
                    "Boot scene must contain exactly one GameBootstrap, but found " + bootstrapCount + ".",
                    AfterClosingProjectPaths.BootScene));
            }
        }

        private static void ValidateStartupSceneLoaderCount(ProjectValidationReport report)
        {
            string loaderGuid =
                AssetDatabase.AssetPathToGUID(AfterClosingProjectPaths.StartupSceneLoaderScript);
            if (string.IsNullOrEmpty(loaderGuid))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV004",
                    ProjectValidationSeverity.Error,
                    "StartupSceneLoader script GUID could not be resolved.",
                    AfterClosingProjectPaths.StartupSceneLoaderScript));
                return;
            }

            string scenePath = ToAbsoluteProjectPath(AfterClosingProjectPaths.BootScene);
            if (!File.Exists(scenePath))
            {
                return;
            }

            string sceneText = File.ReadAllText(scenePath);
            int loaderCount = CountOccurrences(sceneText, "guid: " + loaderGuid);
            if (loaderCount != 1)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV004",
                    ProjectValidationSeverity.Error,
                    "Boot scene must contain exactly one StartupSceneLoader, but found " +
                    loaderCount + ".",
                    AfterClosingProjectPaths.BootScene));
            }
        }

        private static void ValidateLayers(ProjectValidationReport report)
        {
            for (int i = 0; i < AfterClosingProjectPaths.RequiredLayers.Length; i++)
            {
                string layerName = AfterClosingProjectPaths.RequiredLayers[i];
                if (LayerMask.NameToLayer(layerName) < 0)
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV005",
                        ProjectValidationSeverity.Error,
                        "Required project layer is missing: " + layerName + "."));
                }
            }
        }

        private static void ValidateInputActions(ProjectValidationReport report)
        {
            InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                AfterClosingProjectPaths.InputActions);
            if (inputActions != null)
            {
                InputActionMap gameplay = inputActions.FindActionMap(
                    AfterClosingInputNames.GameplayMap,
                    false);
                if (gameplay == null)
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV006",
                        ProjectValidationSeverity.Error,
                        "The Gameplay input action map is missing.",
                        AfterClosingProjectPaths.InputActions));
                    return;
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
                    if (gameplay.FindAction(requiredActions[i], false) == null)
                    {
                        report.Add(new ProjectValidationIssue(
                            "ACV006",
                            ProjectValidationSeverity.Error,
                            "Required input action is missing: " + requiredActions[i] + ".",
                            AfterClosingProjectPaths.InputActions));
                    }
                }

                InputAction interact = gameplay.FindAction(AfterClosingInputNames.Interact, false);
                if (interact != null &&
                    !string.IsNullOrEmpty(interact.interactions) &&
                    interact.interactions.IndexOf("hold", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV006",
                        ProjectValidationSeverity.Error,
                        "Interact must be a press action without a Hold interaction.",
                        AfterClosingProjectPaths.InputActions));
                }

                return;
            }

            if (AssetDatabase.LoadMainAssetAtPath(AfterClosingProjectPaths.TemplateInputActions) != null)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV006",
                    ProjectValidationSeverity.Info,
                    "The template input actions asset is available. The project-specific asset is deferred to Milestone 1.",
                    AfterClosingProjectPaths.TemplateInputActions));
                return;
            }

            report.Add(new ProjectValidationIssue(
                "ACV006",
                ProjectValidationSeverity.Warning,
                "No input actions asset was found. Creation is deferred to Milestone 1.",
                AfterClosingProjectPaths.InputActions));
        }

        private static void ValidateStoreSchedule(ProjectValidationReport report)
        {
            StoreScheduleDefinition schedule =
                AssetDatabase.LoadAssetAtPath<StoreScheduleDefinition>(
                    AfterClosingProjectPaths.VerticalSliceStoreSchedule);
            if (schedule == null)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV009",
                    ProjectValidationSeverity.Error,
                    "The Vertical Slice store schedule is missing.",
                    AfterClosingProjectPaths.VerticalSliceStoreSchedule));
                return;
            }

            if (schedule.OpenDuration <= 0f || schedule.ClosingWarningDuration <= 0f ||
                schedule.ClosedDuration <= 0f)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV009",
                    ProjectValidationSeverity.Error,
                    "All store phase durations must be greater than zero.",
                    AfterClosingProjectPaths.VerticalSliceStoreSchedule));
            }

            StorePhase[] requiredPhases =
            {
                StorePhase.Open,
                StorePhase.ClosingWarning,
                StorePhase.Closed
            };
            for (int i = 0; i < requiredPhases.Length; i++)
            {
                StorePhase phase = requiredPhases[i];
                if (!HasAnnouncementCue(schedule, phase))
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV009",
                        ProjectValidationSeverity.Error,
                        "Store schedule requires an announcement cue for phase " + phase + ".",
                        AfterClosingProjectPaths.VerticalSliceStoreSchedule));
                }

                if (!HasLightingCue(schedule, phase))
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV009",
                        ProjectValidationSeverity.Error,
                        "Store schedule requires a lighting cue for phase " + phase + ".",
                        AfterClosingProjectPaths.VerticalSliceStoreSchedule));
                }
            }

            string[] requiredDeviceChannels =
            {
                StoreScheduleChannels.StaffDoor,
                StoreScheduleChannels.HumanFootTraffic,
                StoreScheduleChannels.ShoppingCartTraffic,
                StoreScheduleChannels.ToyDemo
            };
            for (int i = 0; i < requiredDeviceChannels.Length; i++)
            {
                if (!HasDeviceChannel(schedule, requiredDeviceChannels[i]))
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV009",
                        ProjectValidationSeverity.Error,
                        "Store schedule is missing device channel " +
                        requiredDeviceChannels[i] + ".",
                    AfterClosingProjectPaths.VerticalSliceStoreSchedule));
                }
            }

            if (!HasAiCue(schedule, StorePhase.Open, false) ||
                !HasAiCue(schedule, StorePhase.ClosingWarning, false) ||
                !HasAiCue(schedule, StorePhase.Closed, true))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV009",
                    ProjectValidationSeverity.Error,
                    "Store schedule must keep StoreAI dormant while open/warning and activate it when closed.",
                    AfterClosingProjectPaths.VerticalSliceStoreSchedule));
            }
        }

        private static void ValidatePrototypeItems(ProjectValidationReport report)
        {
            ItemDefinition battery = AssetDatabase.LoadAssetAtPath<ItemDefinition>(
                AfterClosingProjectPaths.Battery9VItemDefinition);
            if (battery == null)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV011",
                    ProjectValidationSeverity.Error,
                    "The Milestone 3 battery definition is missing.",
                    AfterClosingProjectPaths.Battery9VItemDefinition));
            }
            else
            {
                if (!string.Equals(battery.Id, "battery_9v_large", StringComparison.Ordinal) ||
                    battery.SizeClass != ItemSizeClass.Heavy ||
                    battery.Category != ItemCategory.Power ||
                    battery.CanEnterInventory ||
                    !battery.CanReceiveLabel ||
                    !battery.IsMissionItem)
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV011",
                        ProjectValidationSeverity.Error,
                        "The Milestone 3 battery definition has invalid prototype settings.",
                        AfterClosingProjectPaths.Battery9VItemDefinition));
                }

                if (battery.WorldPrefab == null ||
                    AssetDatabase.GetAssetPath(battery.WorldPrefab) !=
                    AfterClosingProjectPaths.Battery9VPrefab)
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV011",
                        ProjectValidationSeverity.Error,
                        "The battery definition must reference the generated battery prefab.",
                        AfterClosingProjectPaths.Battery9VItemDefinition));
                }
            }

            ItemDefinition cart = AssetDatabase.LoadAssetAtPath<ItemDefinition>(
                AfterClosingProjectPaths.MiniCartItemDefinition);
            if (cart == null ||
                !string.Equals(cart.Id, "mini_cart", StringComparison.Ordinal))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV011",
                    ProjectValidationSeverity.Error,
                    "The Milestone 3 mini cart definition is missing or invalid.",
                    AfterClosingProjectPaths.MiniCartItemDefinition));
            }
        }

        private static void ValidatePrototypeClassifications(ProjectValidationReport report)
        {
            ValidateClassificationDefinition(
                report,
                AfterClosingProjectPaths.UnregisteredClassification,
                "classification_unregistered",
                ClassificationType.Unregistered,
                0f,
                StoreMerchandiseCategory.Any,
                12f,
                false,
                false,
                false,
                ClassificationDestinationType.None);
            ValidateClassificationDefinition(
                report,
                AfterClosingProjectPaths.DisplayItemClassification,
                "classification_display_item",
                ClassificationType.DisplayItem,
                60f,
                StoreMerchandiseCategory.Toys,
                12f,
                false,
                false,
                true,
                ClassificationDestinationType.DisplayZone);
            ValidateClassificationDefinition(
                report,
                AfterClosingProjectPaths.ReturnItemClassification,
                "classification_return_item",
                ClassificationType.ReturnItem,
                90f,
                StoreMerchandiseCategory.Any,
                12f,
                true,
                true,
                false,
                ClassificationDestinationType.CustomerServiceReturnCage);

            string[] classificationGuids = AssetDatabase.FindAssets(
                "t:ClassificationDefinition",
                new[] { AfterClosingProjectPaths.DataRoot + "/Classifications" });
            if (classificationGuids.Length != 3)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV012",
                    ProjectValidationSeverity.Error,
                    "The prototype must contain exactly three classification definitions, but found " +
                    classificationGuids.Length + ".",
                    AfterClosingProjectPaths.DataRoot + "/Classifications"));
            }
        }

        private static void ValidatePrototypeAi(ProjectValidationReport report)
        {
            AIArchetypeDefinition archetype =
                AssetDatabase.LoadAssetAtPath<AIArchetypeDefinition>(
                    AfterClosingProjectPaths.AuditorArchetype);
            if (archetype == null ||
                !string.Equals(archetype.Id, "auditor_basic", StringComparison.Ordinal) ||
                archetype.PatrolSpeed <= 0f || archetype.ApproachSpeed <= 0f ||
                archetype.TransportSpeed <= 0f || archetype.VisionDistance <= 0f ||
                archetype.VisionAngle <= 0f || archetype.ScanDuration <= 0f ||
                archetype.CaptureDistance <= 0f || archetype.CaptureDuration <= 0f)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV013",
                    ProjectValidationSeverity.Error,
                    "The Milestone 5 auditor archetype is missing or invalid.",
                    AfterClosingProjectPaths.AuditorArchetype));
            }

            string[] archetypeGuids = AssetDatabase.FindAssets(
                "t:AIArchetypeDefinition",
                new[] { AfterClosingProjectPaths.DataRoot + "/AI" });
            if (archetypeGuids.Length != 1)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV013",
                    ProjectValidationSeverity.Error,
                    "The prototype must contain exactly one AI archetype, but found " +
                    archetypeGuids.Length + ".",
                    AfterClosingProjectPaths.DataRoot + "/AI"));
            }

            NavMeshData navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(
                AfterClosingProjectPaths.VerticalSliceNavMesh);
            if (navMeshData == null)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV013",
                    ProjectValidationSeverity.Error,
                    "The persisted Vertical Slice NavMesh asset is missing.",
                    AfterClosingProjectPaths.VerticalSliceNavMesh));
            }

            GameObject packagePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                AfterClosingProjectPaths.PlayerPackagePrefab);
            PlayerPackage package = packagePrefab == null
                ? null
                : packagePrefab.GetComponent<PlayerPackage>();
            PackageRescueInteractable rescue = packagePrefab == null
                ? null
                : packagePrefab.GetComponent<PackageRescueInteractable>();
            int expectedLayer = LayerMask.NameToLayer("AC_Interactable");
            if (packagePrefab == null || package == null || rescue == null ||
                packagePrefab.GetComponent<Collider>() == null ||
                !packagePrefab.GetComponent<Collider>().enabled ||
                !package.HasConfiguredOccupantAnchor ||
                !package.HasConfiguredReleaseAnchor ||
                package.OccupantAnchor == package.ReleaseAnchor ||
                rescue.Package != package ||
                packagePrefab.layer != expectedLayer)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV013",
                    ProjectValidationSeverity.Error,
                    "The generated player package prefab is missing required capture/rescue setup.",
                    AfterClosingProjectPaths.PlayerPackagePrefab));
            }
        }

        private static void ValidateClassificationDefinition(
            ProjectValidationReport report,
            string assetPath,
            string expectedId,
            ClassificationType expectedType,
            float expectedDuration,
            StoreMerchandiseCategory expectedCategory,
            float expectedInvalidSuspicion,
            bool expectedEmployeeArea,
            bool expectedRecoveryCart,
            bool expectedDisplay,
            ClassificationDestinationType expectedDestination)
        {
            ClassificationDefinition definition =
                AssetDatabase.LoadAssetAtPath<ClassificationDefinition>(assetPath);
            if (definition == null ||
                !string.Equals(definition.Id, expectedId, StringComparison.Ordinal) ||
                definition.Type != expectedType ||
                !Mathf.Approximately(definition.DefaultDuration, expectedDuration) ||
                definition.Category != expectedCategory ||
                !Mathf.Approximately(
                    definition.InvalidSuspicionAmount,
                    expectedInvalidSuspicion) ||
                definition.AllowsEmployeeArea != expectedEmployeeArea ||
                definition.CanBeCollectedByRecoveryCart != expectedRecoveryCart ||
                definition.CanBePlacedOnDisplay != expectedDisplay ||
                definition.Destination != expectedDestination)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV012",
                    ProjectValidationSeverity.Error,
                    "The Milestone 4 classification definition is missing or invalid.",
                    assetPath));
            }
        }

        private static void ValidateVerticalSliceStoreSystems(ProjectValidationReport report)
        {
            string scenePath = ToAbsoluteProjectPath(AfterClosingProjectPaths.VerticalSliceScene);
            if (!File.Exists(scenePath))
            {
                return;
            }

            string sceneText = File.ReadAllText(scenePath);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StorePhaseDirectorScript,
                "StorePhaseDirector",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StoreScheduleEventDispatcherScript,
                "StoreScheduleEventDispatcher",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StoreLightingControllerScript,
                "StoreLightingController",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StoreAnnouncementControllerScript,
                "StoreAnnouncementController",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StaffDoorControllerScript,
                "StaffDoorController",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.ScriptedStoreTrafficEventScript,
                "ScriptedStoreTrafficEvent",
                2);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.PrototypeDebugPanelScript,
                "PrototypeDebugPanel",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StorePhaseHudPresenterScript,
                "StorePhaseHudPresenter",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StoreSubtitlePresenterScript,
                "StoreSubtitlePresenter",
                1);
        }

        private static void ValidateVerticalSliceMilestoneThreeSystems(
            ProjectValidationReport report)
        {
            string scenePath = ToAbsoluteProjectPath(AfterClosingProjectPaths.VerticalSliceScene);
            if (!File.Exists(scenePath))
            {
                return;
            }

            string sceneText = File.ReadAllText(scenePath);
            string prefabPath = ToAbsoluteProjectPath(AfterClosingProjectPaths.Battery9VPrefab);
            string prefabText = File.Exists(prefabPath) ? File.ReadAllText(prefabPath) : string.Empty;
            string componentText = sceneText + prefabText;
            string batteryPrefabGuid = AssetDatabase.AssetPathToGUID(
                AfterClosingProjectPaths.Battery9VPrefab);
            if (string.IsNullOrEmpty(batteryPrefabGuid) ||
                CountOccurrences(sceneText, "guid: " + batteryPrefabGuid) == 0)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV010",
                    ProjectValidationSeverity.Error,
                    "VerticalSlice must contain an instance of the generated battery prefab.",
                    AfterClosingProjectPaths.VerticalSliceScene));
            }

            ValidateSceneScriptCount(
                report,
                componentText,
                AfterClosingProjectPaths.PlayerCarryControllerScript,
                "PlayerCarryController",
                1);
            ValidateSceneScriptCount(
                report,
                componentText,
                AfterClosingProjectPaths.WorldItemScript,
                "WorldItem",
                3);
            ValidateSceneScriptCount(
                report,
                componentText,
                AfterClosingProjectPaths.CarryableObjectScript,
                "CarryableObject",
                2);
            ValidateSceneScriptCount(
                report,
                componentText,
                AfterClosingProjectPaths.CarryHandleScript,
                "CarryHandle",
                3);
            ValidateSceneScriptCount(
                report,
                componentText,
                AfterClosingProjectPaths.MiniCartScript,
                "MiniCart",
                1);
            ValidateSceneScriptCount(
                report,
                componentText,
                AfterClosingProjectPaths.CartLoadAnchorScript,
                "CartLoadAnchor",
                1);
            ValidateSceneScriptCount(
                report,
                componentText,
                AfterClosingProjectPaths.BatteryGeneratorSocketScript,
                "BatteryGeneratorSocket",
                1);
            ValidateSceneScriptCount(
                report,
                componentText,
                AfterClosingProjectPaths.CarryStatusPresenterScript,
                "CarryStatusPresenter",
                1);
        }

        private static void ValidateVerticalSliceMilestoneFourSystems(
            ProjectValidationReport report)
        {
            string scenePath = ToAbsoluteProjectPath(AfterClosingProjectPaths.VerticalSliceScene);
            if (!File.Exists(scenePath))
            {
                return;
            }

            string sceneText = File.ReadAllText(scenePath);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.PlayerClassificationControllerScript,
                "PlayerClassificationController",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.WorldItemClassificationControllerScript,
                "WorldItemClassificationController",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.LabelApplicatorScript,
                "LabelApplicator",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.DisplayZoneScript,
                "DisplayZone",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.ReturnRouteScript,
                "ReturnRoute",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StoreZoneScript,
                "StoreZone",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.ZoneAlertControllerScript,
                "ZoneAlertController",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StockLedgerScript,
                "StockLedger",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StockSlotScript,
                "StockSlot",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.ClassificationHudPresenterScript,
                "ClassificationHudPresenter",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.ZoneAlertPresenterScript,
                "ZoneAlertPresenter",
                1);
        }

        private static void ValidateVerticalSliceMilestoneFiveSystems(
            ProjectValidationReport report)
        {
            string scenePath = ToAbsoluteProjectPath(AfterClosingProjectPaths.VerticalSliceScene);
            if (!File.Exists(scenePath))
            {
                return;
            }

            string sceneText = File.ReadAllText(scenePath);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.PlayerCaptureControllerScript,
                "PlayerCaptureController",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.TransportDestinationScript,
                "TransportDestination",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.AuditorBrainScript,
                "AuditorBrain",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.AuditorPerceptionScript,
                "AuditorPerception",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.RecoveryCartBrainScript,
                "RecoveryCartBrain",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.PatrolRouteScript,
                "PatrolRoute",
                2);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.NoiseEventSystemScript,
                "NoiseEventSystem",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.PlayerNoiseEmitterScript,
                "PlayerNoiseEmitter",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StoreAiPhaseBinderScript,
                "StoreAiPhaseBinder",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.StoreAiDebugPanelScript,
                "StoreAiDebugPanel",
                1);
            ValidateSceneScriptCount(
                report,
                sceneText,
                AfterClosingProjectPaths.NavMeshSurfaceScript,
                "NavMeshSurface",
                1);
        }

        private static void ValidateSceneScriptCount(
            ProjectValidationReport report,
            string sceneText,
            string scriptPath,
            string displayName,
            int expectedCount)
        {
            string guid = AssetDatabase.AssetPathToGUID(scriptPath);
            if (string.IsNullOrEmpty(guid))
            {
                report.Add(new ProjectValidationIssue(
                    "ACV010",
                    ProjectValidationSeverity.Error,
                    displayName + " script GUID could not be resolved.",
                    scriptPath));
                return;
            }

            int count = CountOccurrences(sceneText, "guid: " + guid);
            if (count != expectedCount)
            {
                report.Add(new ProjectValidationIssue(
                    "ACV010",
                    ProjectValidationSeverity.Error,
                    "VerticalSlice must contain " + expectedCount + " " + displayName +
                    " component(s), but found " + count + ".",
                    AfterClosingProjectPaths.VerticalSliceScene));
            }
        }

        private static bool HasAnnouncementCue(
            StoreScheduleDefinition schedule,
            StorePhase phase)
        {
            for (int i = 0; i < schedule.AnnouncementCues.Count; i++)
            {
                StoreAnnouncementCueDefinition cue = schedule.AnnouncementCues[i];
                if (cue != null && cue.Phase == phase)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasLightingCue(StoreScheduleDefinition schedule, StorePhase phase)
        {
            for (int i = 0; i < schedule.LightingCues.Count; i++)
            {
                StoreLightingCueDefinition cue = schedule.LightingCues[i];
                if (cue != null && cue.Phase == phase)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasDeviceChannel(
            StoreScheduleDefinition schedule,
            string channel)
        {
            for (int i = 0; i < schedule.DeviceCues.Count; i++)
            {
                StoreDeviceCueDefinition cue = schedule.DeviceCues[i];
                if (cue != null &&
                    string.Equals(cue.Channel, channel, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasAiCue(
            StoreScheduleDefinition schedule,
            StorePhase phase,
            bool active)
        {
            for (int i = 0; i < schedule.AiActivationCues.Count; i++)
            {
                StoreAiActivationCueDefinition cue = schedule.AiActivationCues[i];
                if (cue != null && cue.Phase == phase && cue.Active == active &&
                    string.Equals(
                        cue.Channel,
                        StoreScheduleChannels.StoreAi,
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static void ValidateIdentifiedAssets(ProjectValidationReport report)
        {
            if (!AssetDatabase.IsValidFolder(AfterClosingProjectPaths.DataRoot))
            {
                return;
            }

            var firstPathById = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] guids = AssetDatabase.FindAssets(
                "t:ScriptableObject",
                new[] { AfterClosingProjectPaths.DataRoot });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                var identifiedAsset = asset as IIdentifiedAsset;
                if (identifiedAsset == null)
                {
                    continue;
                }

                string id = identifiedAsset.Id == null ? string.Empty : identifiedAsset.Id.Trim();
                if (string.IsNullOrEmpty(id))
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV007",
                        ProjectValidationSeverity.Warning,
                        "Identified asset has an empty ID.",
                        path));
                    continue;
                }

                string firstPath;
                if (firstPathById.TryGetValue(id, out firstPath))
                {
                    report.Add(new ProjectValidationIssue(
                        "ACV008",
                        ProjectValidationSeverity.Error,
                        "Duplicate asset ID '" + id + "'. First used by " + firstPath + ".",
                        path));
                    continue;
                }

                firstPathById.Add(id, path);
            }
        }

        private static bool SetEquals(string[] actual, string[] expected)
        {
            int actualLength = actual == null ? 0 : actual.Length;
            int expectedLength = expected == null ? 0 : expected.Length;
            if (actualLength != expectedLength)
            {
                return false;
            }

            for (int i = 0; i < expectedLength; i++)
            {
                bool found = false;
                for (int j = 0; j < actualLength; j++)
                {
                    if (string.Equals(actual[j], expected[i], StringComparison.Ordinal))
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    return false;
                }
            }

            return true;
        }

        private static string FormatValues(string[] values)
        {
            return values == null || values.Length == 0
                ? "<none>"
                : string.Join(", ", values);
        }

        private static int CountOccurrences(string source, string value)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(value))
            {
                return 0;
            }

            int count = 0;
            int startIndex = 0;
            while ((startIndex = source.IndexOf(value, startIndex, StringComparison.Ordinal)) >= 0)
            {
                count++;
                startIndex += value.Length;
            }

            return count;
        }

        private static string ToAbsoluteProjectPath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string relativePath = assetPath.Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(projectRoot, relativePath);
        }

        private static void LogReport(ProjectValidationReport report)
        {
            for (int i = 0; i < report.Issues.Count; i++)
            {
                ProjectValidationIssue issue = report.Issues[i];
                switch (issue.Severity)
                {
                    case ProjectValidationSeverity.Error:
                        Debug.LogError("[After Closing] " + issue);
                        break;
                    case ProjectValidationSeverity.Warning:
                        Debug.LogWarning("[After Closing] " + issue);
                        break;
                    default:
                        Debug.Log("[After Closing] " + issue);
                        break;
                }
            }

            Debug.Log(
                "[After Closing] Validation complete. Errors: " + report.ErrorCount +
                ", Warnings: " + report.WarningCount + ".");
        }
    }
}
