using System;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// One row of a friends list: a name and up to two buttons on the right (Remove, Cancel, or Accept and Reject).
    /// Rows are reused between redraws through <see cref="FriendRowList"/>.
    /// </summary>
    public sealed class FriendRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private UIButton _primaryButton;
        [SerializeField] private TMP_Text _primaryLabel;
        [Tooltip("Hidden when the row has only one action.")]
        [SerializeField] private UIButton _secondaryButton;
        [SerializeField] private TMP_Text _secondaryLabel;

        private Action _onPrimary;
        private Action _onSecondary;

        private void Awake()
        {
            _primaryButton.onClick.AddListener(OnPrimary);
            _secondaryButton.onClick.AddListener(OnSecondary);
        }

        /// <summary>Fills the row. Pass a null <paramref name="secondaryLabel"/> for a single button.</summary>
        public void Bind(string playerName, string primaryLabel, Action onPrimary, string secondaryLabel = null,
            Action onSecondary = null)
        {
            _nameText.text = playerName;
            _primaryLabel.text = primaryLabel;
            _onPrimary = onPrimary;

            bool hasSecondary = secondaryLabel != null;
            _secondaryButton.gameObject.SetActive(hasSecondary);
            _secondaryLabel.text = hasSecondary ? secondaryLabel : string.Empty;
            _onSecondary = onSecondary;
        }

        public void SetInteractable(bool interactable)
        {
            _primaryButton.interactable = interactable;
            _secondaryButton.interactable = interactable;
        }

        private void OnPrimary()
        {
            _onPrimary?.Invoke();
        }

        private void OnSecondary()
        {
            _onSecondary?.Invoke();
        }
    }
}
