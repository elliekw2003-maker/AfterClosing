using System;
using System.Linq;
using AfterClosing.Gameplay.Input;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace AfterClosing.Tests.EditMode
{
    public sealed class AfterClosingInputContractTests
    {
        private const string InputAssetPath = "Assets/_Game/Settings/AfterClosingInput.inputactions";

        [Test]
        public void GameplayMap_ContainsRequiredActionsWithExpectedTypes()
        {
            InputActionMap gameplay = LoadAsset().FindActionMap(
                AfterClosingInputNames.GameplayMap,
                true);

            AssertAction(gameplay, AfterClosingInputNames.Move, InputActionType.Value, "Vector2");
            AssertAction(gameplay, AfterClosingInputNames.Look, InputActionType.Value, "Vector2");
            AssertAction(gameplay, AfterClosingInputNames.Jump, InputActionType.Button, "Button");
            AssertAction(gameplay, AfterClosingInputNames.Sprint, InputActionType.Button, "Button");
            AssertAction(gameplay, AfterClosingInputNames.Crouch, InputActionType.Button, "Button");
            AssertAction(gameplay, AfterClosingInputNames.Interact, InputActionType.Button, "Button");
            AssertAction(gameplay, AfterClosingInputNames.Drop, InputActionType.Button, "Button");
            AssertAction(gameplay, AfterClosingInputNames.CycleLabel, InputActionType.Button, "Button");
            AssertAction(gameplay, AfterClosingInputNames.ApplyLabel, InputActionType.Button, "Button");
        }

        [Test]
        public void GameplayMap_ContainsRequiredKeyboardAndMouseBindings()
        {
            InputActionMap gameplay = LoadAsset().FindActionMap(
                AfterClosingInputNames.GameplayMap,
                true);

            AssertHasBindings(
                gameplay.FindAction(AfterClosingInputNames.Move, true),
                "<Keyboard>/w",
                "<Keyboard>/a",
                "<Keyboard>/s",
                "<Keyboard>/d");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Look, true), "<Mouse>/delta");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Jump, true), "<Keyboard>/space");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Sprint, true), "<Keyboard>/leftShift");
            AssertHasBindings(
                gameplay.FindAction(AfterClosingInputNames.Crouch, true),
                "<Keyboard>/leftCtrl",
                "<Keyboard>/c");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Interact, true), "<Keyboard>/e");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Drop, true), "<Keyboard>/q");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.CycleLabel, true), "<Keyboard>/r");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.ApplyLabel, true), "<Keyboard>/f");
        }

        [Test]
        public void GameplayMap_ContainsRequiredGamepadBindings()
        {
            InputActionMap gameplay = LoadAsset().FindActionMap(
                AfterClosingInputNames.GameplayMap,
                true);

            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Move, true), "<Gamepad>/leftStick");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Look, true), "<Gamepad>/rightStick");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Jump, true), "<Gamepad>/buttonSouth");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Sprint, true), "<Gamepad>/leftStickPress");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Crouch, true), "<Gamepad>/buttonEast");
            AssertHasBindings(gameplay.FindAction(AfterClosingInputNames.Interact, true), "<Gamepad>/buttonWest");
            AssertHasBindings(
                gameplay.FindAction(AfterClosingInputNames.Drop, true),
                "<Gamepad>/rightShoulder");
            AssertHasBindings(
                gameplay.FindAction(AfterClosingInputNames.CycleLabel, true),
                "<Gamepad>/dpad/right");
            AssertHasBindings(
                gameplay.FindAction(AfterClosingInputNames.ApplyLabel, true),
                "<Gamepad>/leftTrigger");
        }

        [Test]
        public void InputAsset_DefinesKeyboardMouseAndGamepadControlSchemes()
        {
            InputActionAsset asset = LoadAsset();
            string[] schemeNames = asset.controlSchemes.Select(scheme => scheme.name).ToArray();

            CollectionAssert.Contains(schemeNames, "Keyboard&Mouse");
            CollectionAssert.Contains(schemeNames, "Gamepad");
        }

        private static InputActionAsset LoadAsset()
        {
            InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);
            Assert.That(asset, Is.Not.Null, "Input action asset is missing at " + InputAssetPath + ".");
            return asset;
        }

        private static void AssertAction(
            InputActionMap map,
            string actionName,
            InputActionType expectedType,
            string expectedControlType)
        {
            InputAction action = map.FindAction(actionName, true);
            Assert.That(action.type, Is.EqualTo(expectedType), actionName + " has an unexpected action type.");
            Assert.That(
                action.expectedControlType,
                Is.EqualTo(expectedControlType),
                actionName + " has an unexpected control type.");
        }

        private static void AssertHasBindings(InputAction action, params string[] expectedPaths)
        {
            string[] actualPaths = action.bindings.Select(binding => binding.path).ToArray();
            for (int i = 0; i < expectedPaths.Length; i++)
            {
                Assert.That(
                    actualPaths.Contains(expectedPaths[i], StringComparer.Ordinal),
                    Is.True,
                    action.name + " is missing binding " + expectedPaths[i] + ".");
            }
        }
    }
}
