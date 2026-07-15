namespace AfterClosing.Editor.ProjectSetup
{
    internal static class AfterClosingProjectPaths
    {
        public const string GameRoot = "Assets/_Game";
        public const string DataRoot = GameRoot + "/Data";
        public const string ScenesRoot = GameRoot + "/Scenes";
        public const string SettingsRoot = GameRoot + "/Settings";
        public const string BootScene = ScenesRoot + "/Boot.unity";
        public const string VerticalSliceScene = ScenesRoot + "/VerticalSlice.unity";
        public const string InputActions = SettingsRoot + "/AfterClosingInput.inputactions";
        public const string VerticalSliceStoreSchedule =
            DataRoot + "/StoreSchedules/VerticalSliceSchedule.asset";
        public const string Battery9VItemDefinition =
            DataRoot + "/Items/Battery9VLarge.asset";
        public const string MiniCartItemDefinition =
            DataRoot + "/Items/MiniCart.asset";
        public const string Battery9VPrefab =
            GameRoot + "/Prefabs/Items/Battery9VLarge.prefab";
        public const string UnregisteredClassification =
            DataRoot + "/Classifications/Unregistered.asset";
        public const string DisplayItemClassification =
            DataRoot + "/Classifications/DisplayItem.asset";
        public const string ReturnItemClassification =
            DataRoot + "/Classifications/ReturnItem.asset";
        public const string AuditorArchetype =
            DataRoot + "/AI/AuditorBasic.asset";
        public const string VerticalSliceNavMesh =
            DataRoot + "/AI/VerticalSliceNavMesh.asset";
        public const string PlayerPackagePrefab =
            GameRoot + "/Prefabs/AI/PlayerPackage.prefab";
        public const string TemplateInputActions = "Assets/InputSystem_Actions.inputactions";
        public const string GameBootstrapScript =
            GameRoot + "/Scripts/Core/Bootstrap/GameBootstrap.cs";
        public const string StartupSceneLoaderScript =
            GameRoot + "/Scripts/Core/Bootstrap/StartupSceneLoader.cs";
        public const string StorePhaseDirectorScript =
            GameRoot + "/Scripts/Store/StorePhaseDirector.cs";
        public const string StoreScheduleEventDispatcherScript =
            GameRoot + "/Scripts/Store/StoreScheduleEventDispatcher.cs";
        public const string StoreLightingControllerScript =
            GameRoot + "/Scripts/Store/StoreLightingController.cs";
        public const string StoreAnnouncementControllerScript =
            GameRoot + "/Scripts/Store/StoreAnnouncementController.cs";
        public const string StaffDoorControllerScript =
            GameRoot + "/Scripts/Store/StaffDoorController.cs";
        public const string ScriptedStoreTrafficEventScript =
            GameRoot + "/Scripts/Store/ScriptedStoreTrafficEvent.cs";
        public const string PrototypeDebugPanelScript =
            GameRoot + "/Scripts/Debug/PrototypeDebugPanel.cs";
        public const string StorePhaseHudPresenterScript =
            GameRoot + "/Scripts/UI/StorePhaseHudPresenter.cs";
        public const string StoreSubtitlePresenterScript =
            GameRoot + "/Scripts/UI/StoreSubtitlePresenter.cs";
        public const string PlayerCarryControllerScript =
            GameRoot + "/Scripts/Player/PlayerCarryController.cs";
        public const string WorldItemScript =
            GameRoot + "/Scripts/Items/WorldItem.cs";
        public const string CarryableObjectScript =
            GameRoot + "/Scripts/Items/CarryableObject.cs";
        public const string CarryHandleScript =
            GameRoot + "/Scripts/Items/CarryHandle.cs";
        public const string MiniCartScript =
            GameRoot + "/Scripts/Vehicles/MiniCart.cs";
        public const string CartLoadAnchorScript =
            GameRoot + "/Scripts/Vehicles/CartLoadAnchor.cs";
        public const string BatteryGeneratorSocketScript =
            GameRoot + "/Scripts/Village/BatteryGeneratorSocket.cs";
        public const string CarryStatusPresenterScript =
            GameRoot + "/Scripts/UI/CarryStatusPresenter.cs";
        public const string PlayerClassificationControllerScript =
            GameRoot + "/Scripts/Classification/PlayerClassificationController.cs";
        public const string WorldItemClassificationControllerScript =
            GameRoot + "/Scripts/Classification/WorldItemClassificationController.cs";
        public const string LabelApplicatorScript =
            GameRoot + "/Scripts/Classification/LabelApplicator.cs";
        public const string DisplayZoneScript =
            GameRoot + "/Scripts/Classification/DisplayZone.cs";
        public const string ReturnRouteScript =
            GameRoot + "/Scripts/Classification/ReturnRoute.cs";
        public const string StoreZoneScript =
            GameRoot + "/Scripts/Store/StoreZone.cs";
        public const string ZoneAlertControllerScript =
            GameRoot + "/Scripts/Store/ZoneAlertController.cs";
        public const string StockLedgerScript =
            GameRoot + "/Scripts/Store/StockLedger.cs";
        public const string StockSlotScript =
            GameRoot + "/Scripts/Store/StockSlot.cs";
        public const string ClassificationHudPresenterScript =
            GameRoot + "/Scripts/UI/ClassificationHudPresenter.cs";
        public const string ZoneAlertPresenterScript =
            GameRoot + "/Scripts/UI/ZoneAlertPresenter.cs";
        public const string AIArchetypeDefinitionScript =
            GameRoot + "/Scripts/AI/AIArchetypeDefinition.cs";
        public const string AuditorBrainScript =
            GameRoot + "/Scripts/AI/AuditorBrain.cs";
        public const string AuditorPerceptionScript =
            GameRoot + "/Scripts/AI/AuditorPerception.cs";
        public const string PatrolRouteScript =
            GameRoot + "/Scripts/AI/PatrolRoute.cs";
        public const string NoiseEventSystemScript =
            GameRoot + "/Scripts/AI/NoiseEventSystem.cs";
        public const string PlayerNoiseEmitterScript =
            GameRoot + "/Scripts/AI/PlayerNoiseEmitter.cs";
        public const string StoreAiPhaseBinderScript =
            GameRoot + "/Scripts/AI/StoreAiPhaseBinder.cs";
        public const string StoreAiDebugPanelScript =
            GameRoot + "/Scripts/AI/StoreAiDebugPanel.cs";
        public const string RecoveryCartBrainScript =
            GameRoot + "/Scripts/AI/RecoveryCartBrain.cs";
        public const string PlayerCaptureControllerScript =
            GameRoot + "/Scripts/Player/PlayerCaptureController.cs";
        public const string PlayerPackageScript =
            GameRoot + "/Scripts/Player/PlayerPackage.cs";
        public const string TransportDestinationScript =
            GameRoot + "/Scripts/Player/TransportDestination.cs";
        public const string PackageRescueInteractableScript =
            GameRoot + "/Scripts/Interaction/PackageRescueInteractable.cs";
        public const string NavMeshSurfaceScript =
            "Packages/com.unity.ai.navigation/Runtime/NavMeshSurface.cs";

        public static readonly string[] RequiredFolders =
        {
            GameRoot + "/Art",
            GameRoot + "/Art/Prototype",
            GameRoot + "/Audio",
            GameRoot + "/Audio/Prototype",
            DataRoot,
            DataRoot + "/AI",
            DataRoot + "/Classifications",
            DataRoot + "/Items",
            DataRoot + "/Missions",
            DataRoot + "/StoreSchedules",
            DataRoot + "/VillageUpgrades",
            GameRoot + "/Editor",
            GameRoot + "/Materials",
            GameRoot + "/Prefabs",
            GameRoot + "/Prefabs/AI",
            GameRoot + "/Prefabs/Characters",
            GameRoot + "/Prefabs/Interactables",
            GameRoot + "/Prefabs/Items",
            GameRoot + "/Prefabs/Store",
            GameRoot + "/Prefabs/UI",
            GameRoot + "/Prefabs/Village",
            ScenesRoot,
            ScenesRoot + "/Testbeds",
            GameRoot + "/Scripts",
            GameRoot + "/Scripts/AI",
            GameRoot + "/Scripts/Audio",
            GameRoot + "/Scripts/Camera",
            GameRoot + "/Scripts/Classification",
            GameRoot + "/Scripts/Core",
            GameRoot + "/Scripts/Debug",
            GameRoot + "/Scripts/Input",
            GameRoot + "/Scripts/Interaction",
            GameRoot + "/Scripts/Items",
            GameRoot + "/Scripts/Mission",
            GameRoot + "/Scripts/Networking",
            GameRoot + "/Scripts/Player",
            GameRoot + "/Scripts/Saving",
            GameRoot + "/Scripts/Store",
            GameRoot + "/Scripts/UI",
            GameRoot + "/Scripts/Vehicles",
            GameRoot + "/Scripts/Village",
            SettingsRoot,
            GameRoot + "/Tests",
            GameRoot + "/Tests/EditMode",
            GameRoot + "/Tests/PlayMode"
        };

        public static readonly string[] RequiredAssemblyDefinitionPaths =
        {
            GameRoot + "/Scripts/Core/AfterClosing.Core.asmdef",
            GameRoot + "/Scripts/AfterClosing.Gameplay.asmdef",
            GameRoot + "/Scripts/AI/AfterClosing.AI.asmdef",
            GameRoot + "/Scripts/UI/AfterClosing.UI.asmdef",
            GameRoot + "/Scripts/Networking/AfterClosing.Networking.asmdef",
            GameRoot + "/Editor/AfterClosing.Editor.asmdef",
            GameRoot + "/Tests/EditMode/AfterClosing.Tests.EditMode.asmdef",
            GameRoot + "/Tests/PlayMode/AfterClosing.Tests.PlayMode.asmdef"
        };

        public static readonly string[] RequiredLayers =
        {
            "AC_Player",
            "AC_Interactable",
            "AC_Carryable",
            "AC_StoreAI"
        };
    }
}
