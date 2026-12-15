using System;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Accounts;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>Why the username popup is open: the first-launch prompt (Skip) or a change from Settings (Cancel).</summary>
    public enum UsernameScreenMode
    {
        FirstLaunch,
        Change,
    }

    /// <summary>
    /// Popup that sets the player's public UGS name. It saves the name itself, so backend errors show inline
    /// and the popup stays open until the save works or the player skips. Result: true if a name was saved.
    /// Android Back counts as Skip/Cancel (leave Allow Cancel Pop on).
    /// </summary>
    public sealed class UsernameScreen : UIResultScreen<bool>, IUIScreenArgs<UsernameScreenMode>
    {
        /// <summary>Game limit, before the #1234 suffix. Tighter than MobileCore's PlayerNames.MaxLength (50).</summary>
        public const int MaxNameLength = 16;

        private const string TooLongText = "Name cannot be longer than 16 characters.";
        private const string SkipLabel = "Skip";
        private const string CancelLabel = "Cancel";
        private const string CurrentNamePrefix = "Current name: ";
        private const string SavingText = "Saving...";
        private const string OfflineText = "You're offline. Try again later.";
        private const string NotSignedInText = "Couldn't sign in. Try again later.";
        private const string FailedText = "Couldn't change your name. Try again later.";

        [SerializeField] private TMP_Text _currentNameText;
        [SerializeField] private TMP_InputField _nameField;
        [SerializeField] private TMP_Text _errorText;
        [SerializeField] private UIButton _saveButton;
        [SerializeField] private UIButton _skipButton;
        [SerializeField] private TMP_Text _skipButtonLabel;

        private bool _isSaving;

        private void Awake()
        {
            _nameField.characterLimit = MaxNameLength;
            _nameField.onValueChanged.AddListener(OnNameChanged);
            _saveButton.onClick.AddListener(OnSave);
            _skipButton.onClick.AddListener(OnSkip);
        }

        public void OnReceiveArgs(UsernameScreenMode mode)
        {
            _skipButtonLabel.text = mode == UsernameScreenMode.FirstLaunch ? SkipLabel : CancelLabel;
        }

        protected override void OnBeforeEnter()
        {
            _isSaving = false;

            string fullName = null;
            if (Services.TryGet(out IPlayerAccountService account) && account.CurrentPlayer != null)
            {
                fullName = account.CurrentPlayer.DisplayName;
            }

            _currentNameText.text = string.IsNullOrEmpty(fullName) ? string.Empty : CurrentNamePrefix + fullName;
            _nameField.SetTextWithoutNotify(PlayerNames.WithoutSuffix(fullName) ?? string.Empty);
            _skipButton.interactable = true;
            ShowValidation(_nameField.text);
        }

        private void OnNameChanged(string name)
        {
            ShowValidation(name);
        }

        private void ShowValidation(string name)
        {
            bool valid = IsValidName(name, out string error);

            // An empty field is the starting state, not a mistake: don't show "cannot be empty" until a save.
            _errorText.text = valid || string.IsNullOrEmpty(name) ? string.Empty : error;
            _saveButton.interactable = valid && !_isSaving;
        }

        // MobileCore's rules (not empty, no spaces or '#'), plus the game's 16-character limit. A generated UGS
        // name longer than that is shown pre-filled with this error until the player shortens it.
        private static bool IsValidName(string name, out string error)
        {
            if (!PlayerNames.IsValid(name, out error))
            {
                return false;
            }

            if (name.Length > MaxNameLength)
            {
                error = TooLongText;
                return false;
            }

            return true;
        }

        private void OnSkip()
        {
            if (!_isSaving)
            {
                Close(false);
            }
        }

        private async void OnSave()
        {
            if (_isSaving || !IsValidName(_nameField.text, out _) || !Services.TryGet(out IPlayerAccountService account))
            {
                return;
            }

            _isSaving = true;
            _saveButton.interactable = false;
            _skipButton.interactable = false;
            _nameField.interactable = false;
            _errorText.text = SavingText;

            try
            {
                PlayerNameResult result = await account.SetPlayerNameAsync(_nameField.text);

                // The scene may have reloaded while the name was being saved.
                if (this == null)
                {
                    return;
                }

                _isSaving = false;
                _nameField.interactable = true;
                _skipButton.interactable = true;

                if (result.IsSuccess)
                {
                    Close(true);
                    return;
                }

                ShowValidation(_nameField.text);
                _errorText.text = ErrorFor(result);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this != null)
                {
                    _isSaving = false;
                    _nameField.interactable = true;
                    _skipButton.interactable = true;
                    ShowValidation(_nameField.text);
                    _errorText.text = FailedText;
                }
            }
        }

        private static string ErrorFor(PlayerNameResult result)
        {
            switch (result.Status)
            {
                case PlayerNameStatus.Invalid:
                    return string.IsNullOrEmpty(result.Error) ? FailedText : result.Error;
                case PlayerNameStatus.Unavailable:
                    return OfflineText;
                case PlayerNameStatus.NotSignedIn:
                    return NotSignedInText;
                default:
                    return FailedText;
            }
        }
    }
}
