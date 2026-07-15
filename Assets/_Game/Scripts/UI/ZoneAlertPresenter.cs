using System;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Store;
using TMPro;
using UnityEngine;

namespace AfterClosing.UI
{
    [DisallowMultipleComponent]
    public sealed class ZoneAlertPresenter : MonoBehaviour
    {
        [SerializeField] private StoreZone _zone;
        [SerializeField] private ZoneAlertController _alertController;
        [SerializeField] private StockLedger _stockLedger;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private string _zoneIdOverride = string.Empty;

        private ZoneAlertController _subscribedAlertController;
        private StockLedger _subscribedStockLedger;

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(StoreZone zone, StockLedger stockLedger, TMP_Text label)
        {
            if (zone == null)
            {
                throw new ArgumentNullException(nameof(zone));
            }

            ConfigureCore(zone, zone.AlertController, stockLedger, label, string.Empty);
        }

        public void Configure(
            ZoneAlertController alertController,
            StockLedger stockLedger,
            TMP_Text label,
            string zoneId = "")
        {
            ConfigureCore(null, alertController, stockLedger, label, zoneId);
        }

        public void Refresh()
        {
            if (_label == null)
            {
                return;
            }

            ZoneAlertController alert = ResolveAlertController();
            AlertLevel level = alert == null ? AlertLevel.Clear : alert.Level;
            float score = alert == null ? 0f : alert.Score;
            int incidentCount = alert == null ? 0 : alert.ActiveIncidentCount;
            int mismatchCount = _stockLedger == null
                ? 0
                : _stockLedger.ActiveMismatchCount;

            _label.text = "ZONE: " + ResolveZoneId().ToUpperInvariant() + "\n" +
                "ALERT: " + FormatEnumName(level.ToString()) +
                "  •  SCORE: " + score.ToString("0.0") + "\n" +
                "ACTIVE MISMATCHES: " + mismatchCount +
                "  •  OPEN INCIDENTS: " + incidentCount;
        }

        private void ConfigureCore(
            StoreZone zone,
            ZoneAlertController alertController,
            StockLedger stockLedger,
            TMP_Text label,
            string zoneIdOverride)
        {
            if (alertController == null)
            {
                throw new ArgumentNullException(nameof(alertController));
            }
            if (stockLedger == null)
            {
                throw new ArgumentNullException(nameof(stockLedger));
            }
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            Unsubscribe();
            _zone = zone;
            _alertController = alertController;
            _stockLedger = stockLedger;
            _label = label;
            _zoneIdOverride = (zoneIdOverride ?? string.Empty).Trim();
            Subscribe();
            Refresh();
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            ZoneAlertController alert = ResolveAlertController();
            if (alert != null && _subscribedAlertController != alert)
            {
                if (_subscribedAlertController != null)
                {
                    _subscribedAlertController.AlertChanged -= HandleAlertChanged;
                }

                alert.AlertChanged += HandleAlertChanged;
                _subscribedAlertController = alert;
            }

            if (_stockLedger != null && _subscribedStockLedger != _stockLedger)
            {
                if (_subscribedStockLedger != null)
                {
                    _subscribedStockLedger.MismatchCountChanged -= HandleMismatchCountChanged;
                }

                _stockLedger.MismatchCountChanged += HandleMismatchCountChanged;
                _subscribedStockLedger = _stockLedger;
            }
        }

        private void Unsubscribe()
        {
            if (_subscribedAlertController != null)
            {
                _subscribedAlertController.AlertChanged -= HandleAlertChanged;
                _subscribedAlertController = null;
            }

            if (_subscribedStockLedger != null)
            {
                _subscribedStockLedger.MismatchCountChanged -= HandleMismatchCountChanged;
                _subscribedStockLedger = null;
            }
        }

        private void HandleAlertChanged(ZoneAlertChange change)
        {
            Refresh();
        }

        private void HandleMismatchCountChanged(int mismatchCount)
        {
            Refresh();
        }

        private ZoneAlertController ResolveAlertController()
        {
            return _zone != null && _zone.AlertController != null
                ? _zone.AlertController
                : _alertController;
        }

        private string ResolveZoneId()
        {
            if (_zone != null && !string.IsNullOrWhiteSpace(_zone.ZoneId))
            {
                return _zone.ZoneId.Trim();
            }
            if (!string.IsNullOrWhiteSpace(_zoneIdOverride))
            {
                return _zoneIdOverride.Trim();
            }
            return "UNASSIGNED";
        }

        private static string FormatEnumName(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "NONE";
            }

            var result = new System.Text.StringBuilder(value.Length + 4);
            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                if (i > 0 && char.IsUpper(character) && !char.IsUpper(value[i - 1]))
                {
                    result.Append(' ');
                }
                result.Append(char.ToUpperInvariant(character));
            }
            return result.ToString();
        }
    }
}
