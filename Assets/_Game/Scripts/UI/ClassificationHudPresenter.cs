using System;
using System.Text;
using AfterClosing.Gameplay.Classification;
using TMPro;
using UnityEngine;

namespace AfterClosing.UI
{
    [DisallowMultipleComponent]
    public sealed class ClassificationHudPresenter : MonoBehaviour
    {
        [SerializeField] private PlayerClassificationController _classificationController;
        [SerializeField] private LabelApplicator _labelApplicator;
        [SerializeField] private TMP_Text _label;

        private PlayerClassificationController _subscribedController;
        private LabelApplicator _subscribedApplicator;
        private int _lastDisplayedSeconds = int.MinValue;

        private void OnEnable()
        {
            Subscribe();
            Refresh(true);
        }

        private void Update()
        {
            int remainingSeconds = GetRemainingSeconds();
            if (remainingSeconds != _lastDisplayedSeconds)
            {
                Refresh();
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(
            PlayerClassificationController classificationController,
            LabelApplicator labelApplicator,
            TMP_Text label)
        {
            if (classificationController == null)
            {
                throw new ArgumentNullException(nameof(classificationController));
            }
            if (labelApplicator == null)
            {
                throw new ArgumentNullException(nameof(labelApplicator));
            }
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            Unsubscribe();
            _classificationController = classificationController;
            _labelApplicator = labelApplicator;
            _label = label;
            _lastDisplayedSeconds = int.MinValue;
            Subscribe();
            Refresh(true);
        }

        public void Refresh(bool force = false)
        {
            if (_label == null)
            {
                return;
            }

            if (_classificationController == null)
            {
                _label.text = "CLASSIFICATION: UNAVAILABLE\n" +
                    "[R] CHANGE LABEL  [F] APPLY LABEL";
                _lastDisplayedSeconds = int.MinValue;
                return;
            }

            AppliedClassification current = _classificationController.CurrentClassification;
            ClassificationScanResult scan = _classificationController.CurrentScanResult;
            int remainingSeconds = GetRemainingSeconds();
            if (!force && remainingSeconds == _lastDisplayedSeconds)
            {
                return;
            }

            _lastDisplayedSeconds = remainingSeconds;
            var builder = new StringBuilder(256);
            builder.Append("CLASSIFICATION: ")
                .Append(GetClassificationName(current))
                .Append('\n');
            builder.Append("STATUS: ")
                .Append(scan.IsValid ? "VALID" : "INVALID")
                .Append("  •  DETECTED: ")
                .Append(FormatEnumName(scan.DetectedClassification.ToString()))
                .Append('\n');
            builder.Append("REASON: ")
                .Append(scan.IsValid
                    ? "NONE"
                    : FormatFailureReasons(scan.FailureReasons))
                .Append('\n');
            builder.Append("TIME: ")
                .Append(FormatRemainingTime(remainingSeconds))
                .Append("  •  SELECTED LABEL: ")
                .Append(GetDefinitionName(_labelApplicator == null
                    ? null
                    : _labelApplicator.SelectedDefinition))
                .Append('\n');
            builder.Append("[R] CHANGE LABEL  [F] APPLY LABEL");
            _label.text = builder.ToString();
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_classificationController != null &&
                _subscribedController != _classificationController)
            {
                if (_subscribedController != null)
                {
                    UnsubscribeController(_subscribedController);
                }

                _classificationController.ClassificationChanged += HandleClassificationChanged;
                _classificationController.ClassificationExpired += HandleClassificationExpired;
                _classificationController.ScanResultChanged += HandleScanResultChanged;
                _classificationController.ZonesChanged += HandleZonesChanged;
                _subscribedController = _classificationController;
            }

            if (_labelApplicator != null && _subscribedApplicator != _labelApplicator)
            {
                if (_subscribedApplicator != null)
                {
                    UnsubscribeApplicator(_subscribedApplicator);
                }

                _labelApplicator.SelectedLabelChanged += HandleSelectedLabelChanged;
                _labelApplicator.LabelApplied += HandleLabelApplied;
                _subscribedApplicator = _labelApplicator;
            }
        }

        private void Unsubscribe()
        {
            if (_subscribedController != null)
            {
                UnsubscribeController(_subscribedController);
                _subscribedController = null;
            }

            if (_subscribedApplicator != null)
            {
                UnsubscribeApplicator(_subscribedApplicator);
                _subscribedApplicator = null;
            }
        }

        private void UnsubscribeController(PlayerClassificationController controller)
        {
            controller.ClassificationChanged -= HandleClassificationChanged;
            controller.ClassificationExpired -= HandleClassificationExpired;
            controller.ScanResultChanged -= HandleScanResultChanged;
            controller.ZonesChanged -= HandleZonesChanged;
        }

        private void UnsubscribeApplicator(LabelApplicator applicator)
        {
            applicator.SelectedLabelChanged -= HandleSelectedLabelChanged;
            applicator.LabelApplied -= HandleLabelApplied;
        }

        private void HandleClassificationChanged(
            AppliedClassification previous,
            AppliedClassification current)
        {
            Refresh(true);
        }

        private void HandleClassificationExpired(AppliedClassification expired)
        {
            Refresh(true);
        }

        private void HandleScanResultChanged(ClassificationScanResult result)
        {
            Refresh(true);
        }

        private void HandleZonesChanged()
        {
            Refresh(true);
        }

        private void HandleSelectedLabelChanged(ClassificationDefinition definition)
        {
            Refresh(true);
        }

        private void HandleLabelApplied(
            IClassificationTarget target,
            ClassificationDefinition definition,
            bool applied)
        {
            Refresh(true);
        }

        private int GetRemainingSeconds()
        {
            if (_classificationController == null)
            {
                return int.MinValue;
            }

            double remaining = _classificationController.RemainingDuration;
            if (double.IsPositiveInfinity(remaining))
            {
                return -1;
            }
            if (double.IsNaN(remaining) || remaining <= 0d)
            {
                return 0;
            }

            return Mathf.CeilToInt((float)Math.Min(remaining, int.MaxValue));
        }

        private static string GetClassificationName(AppliedClassification classification)
        {
            return classification.Definition == null
                ? FormatEnumName(classification.Type.ToString())
                : GetDefinitionName(classification.Definition);
        }

        private static string GetDefinitionName(ClassificationDefinition definition)
        {
            if (definition == null)
            {
                return "NONE";
            }

            return string.IsNullOrWhiteSpace(definition.DisplayName)
                ? FormatEnumName(definition.Type.ToString())
                : definition.DisplayName.Trim().ToUpperInvariant();
        }

        private static string FormatRemainingTime(int seconds)
        {
            if (seconds < 0)
            {
                return "NO EXPIRY";
            }

            int minutes = seconds / 60;
            int remainder = seconds % 60;
            return minutes.ToString("00") + ":" + remainder.ToString("00");
        }

        private static string FormatFailureReasons(ClassificationFailureReason reasons)
        {
            if (reasons == ClassificationFailureReason.None)
            {
                return "NONE REPORTED";
            }

            var builder = new StringBuilder(128);
            AppendFailure(builder, reasons, ClassificationFailureReason.LabelInactive,
                "LABEL INACTIVE");
            AppendFailure(builder, reasons, ClassificationFailureReason.UnregisteredAfterClosing,
                "UNREGISTERED AFTER CLOSING");
            AppendFailure(builder, reasons, ClassificationFailureReason.OutsideDisplayZone,
                "OUTSIDE DISPLAY ZONE");
            AppendFailure(builder, reasons, ClassificationFailureReason.DisplayCategoryMismatch,
                "DISPLAY CATEGORY MISMATCH");
            AppendFailure(builder, reasons, ClassificationFailureReason.MovingTooFast,
                "MOVING TOO FAST");
            AppendFailure(builder, reasons, ClassificationFailureReason.Airborne,
                "AIRBORNE");
            AppendFailure(builder, reasons, ClassificationFailureReason.Jumping,
                "JUMPING");
            AppendFailure(builder, reasons, ClassificationFailureReason.Interacting,
                "INTERACTING");
            AppendFailure(builder, reasons, ClassificationFailureReason.CarryingObject,
                "CARRYING OBJECT");
            AppendFailure(builder, reasons, ClassificationFailureReason.OutsideReturnRoute,
                "OUTSIDE RETURN ROUTE");
            AppendFailure(builder, reasons, ClassificationFailureReason.ReturnRouteRejected,
                "RETURN ROUTE REJECTED");
            AppendFailure(builder, reasons, ClassificationFailureReason.UnsupportedClassification,
                "UNSUPPORTED CLASSIFICATION");
            return builder.Length == 0
                ? reasons.ToString().ToUpperInvariant()
                : builder.ToString();
        }

        private static void AppendFailure(
            StringBuilder builder,
            ClassificationFailureReason actual,
            ClassificationFailureReason expected,
            string text)
        {
            if ((actual & expected) == 0)
            {
                return;
            }

            if (builder.Length > 0)
            {
                builder.Append(", ");
            }
            builder.Append(text);
        }

        private static string FormatEnumName(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "NONE";
            }

            var builder = new StringBuilder(value.Length + 4);
            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                if (i > 0 && char.IsUpper(character) && !char.IsUpper(value[i - 1]))
                {
                    builder.Append(' ');
                }
                builder.Append(char.ToUpperInvariant(character));
            }
            return builder.ToString();
        }
    }
}
