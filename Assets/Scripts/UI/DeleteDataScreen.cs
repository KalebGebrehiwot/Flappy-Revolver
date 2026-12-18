using System;
using FlappyRevolver.Accounts;
using KalebGebrehiwot.MobileCore.Accounts;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// "Delete my data" popup, opened from Settings. Warns first, then runs <see cref="AccountDeletion"/>.
    /// While it runs the buttons are disabled and Back is ignored. On failure the player can try again (the
    /// deletion continues where it failed); once the account is deleted, OK reloads the scene so the game starts
    /// over with a new, empty account.
    /// </summary>
    public sealed class DeleteDataScreen : UIScreen
    {
        private const string WarningText =
            "This permanently deletes your name, your leaderboard scores, your friends and the progress saved on " +
            "this device. It can't be undone.\n\nYour Google Play Games profile is not affected.";

        private const string DeletingText = "Deleting your data...";
        private const string FailedText = "Couldn't delete your data. Check your connection and try again.";
        private const string DoneText = "Your data was deleted. The game will start over.";

        private const string DeleteLabel = "Delete";
        private const string TryAgainLabel = "Try again";
        private const string CancelLabel = "Cancel";
        private const string CloseLabel = "Close";
        private const string OkLabel = "OK";

        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private UIButton _deleteButton;
        [SerializeField] private TMP_Text _deleteButtonLabel;
        [SerializeField] private UIButton _cancelButton;
        [SerializeField] private TMP_Text _cancelButtonLabel;

        private bool _isDeleting;
        private bool _isDeleted;

        private void Awake()
        {
            _deleteButton.onClick.AddListener(OnDelete);
            _cancelButton.onClick.AddListener(OnCancel);
        }

        protected override void OnBeforeEnter()
        {
            _isDeleted = false;
            _messageText.text = WarningText;

            // The screen may be reopened while a deletion started earlier is still running.
            if (AccountDeletion.IsDeleting)
            {
                ShowDeleting();
                return;
            }

            _isDeleting = false;
            _statusText.text = string.Empty;
            SetButtons(DeleteLabel, CancelLabel, interactable: true);
            AllowCancelPop = true;
        }

        private async void OnDelete()
        {
            if (_isDeleting || _isDeleted)
            {
                return;
            }

            ShowDeleting();

            try
            {
                AccountDeletionResult result = await AccountDeletion.DeleteAsync();

                // The scene may have been reloaded meanwhile.
                if (this == null)
                {
                    return;
                }

                _isDeleting = false;
                if (result.AccountDeleted)
                {
                    if (!result.IsSuccess)
                    {
                        // A step after the account failed (for example clearing local data); the account is gone anyway.
                        Debug.LogWarning("[DeleteDataScreen] Account deleted, but a later step failed: " + result);
                    }

                    ShowDone();
                }
                else
                {
                    Debug.LogWarning("[DeleteDataScreen] Deletion failed, account kept: " + result);
                    ShowFailed();
                }
            }
            catch (Exception e)
            {
                // DeleteAccountAsync never throws; this guards the screen code itself.
                Debug.LogException(e);
                if (this != null)
                {
                    _isDeleting = false;
                    ShowFailed();
                }
            }
        }

        private void OnCancel()
        {
            if (_isDeleting)
            {
                return;
            }

            if (_isDeleted)
            {
                // Start over: the next launch flow (consent, sign-in with a new account, username) runs again.
                // Not GameManager.ReloadScene, which may show an interstitial.
                SceneManager.LoadScene(0);
                return;
            }

            _ = Navigation.Pop(Layer);
        }

        private void ShowDeleting()
        {
            _isDeleting = true;
            _statusText.text = DeletingText;
            SetButtons(DeleteLabel, CancelLabel, interactable: false);
            AllowCancelPop = false;
        }

        private void ShowFailed()
        {
            _statusText.text = FailedText;
            SetButtons(TryAgainLabel, CloseLabel, interactable: true);
            AllowCancelPop = true;
        }

        private void ShowDone()
        {
            _isDeleted = true;
            _messageText.text = DoneText;
            _statusText.text = string.Empty;
            _deleteButton.gameObject.SetActive(false);
            _cancelButtonLabel.text = OkLabel;
            _cancelButton.interactable = true;

            // Only OK leaves, so the scene is always reloaded.
            AllowCancelPop = false;
        }

        private void SetButtons(string deleteLabel, string cancelLabel, bool interactable)
        {
            _deleteButton.gameObject.SetActive(true);
            _deleteButtonLabel.text = deleteLabel;
            _cancelButtonLabel.text = cancelLabel;
            _deleteButton.interactable = interactable;
            _cancelButton.interactable = interactable;
        }
    }
}
