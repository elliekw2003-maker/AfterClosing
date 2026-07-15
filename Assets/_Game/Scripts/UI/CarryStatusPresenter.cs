using AfterClosing.Gameplay.Items;
using AfterClosing.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace AfterClosing.UI
{
    [DisallowMultipleComponent]
    public sealed class CarryStatusPresenter : MonoBehaviour
    {
        [SerializeField] private PlayerCarryController _carryController;
        [SerializeField] private TMP_Text _label;

        private void OnEnable()
        {
            Subscribe();
            Refresh(_carryController == null ? null : _carryController.CurrentHandle);
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(PlayerCarryController carryController, TMP_Text label)
        {
            Unsubscribe();
            _carryController = carryController;
            _label = label;
            if (isActiveAndEnabled)
            {
                Subscribe();
            }
            Refresh(_carryController == null ? null : _carryController.CurrentHandle);
        }

        private void Subscribe()
        {
            if (_carryController != null)
            {
                _carryController.CarryStateChanged -= Refresh;
                _carryController.CarryStateChanged += Refresh;
            }
        }

        private void Unsubscribe()
        {
            if (_carryController != null)
            {
                _carryController.CarryStateChanged -= Refresh;
            }
        }

        private void Refresh(CarryHandle handle)
        {
            if (_label == null)
            {
                return;
            }

            CarryableObject carryable = handle == null ? null : handle.Owner;
            bool visible = carryable != null;
            _label.gameObject.SetActive(visible);
            if (!visible)
            {
                _label.text = string.Empty;
                return;
            }

            _label.text = "CARRYING: " + carryable.DisplayName.ToUpperInvariant() +
                "  •  HANDLES " + carryable.ActiveCarrierCount + "/" +
                carryable.Handles.Count + "  •  MASS " +
                carryable.TotalVisualMass.ToString("0.#") + "  •  [Q] DROP";
        }
    }
}
