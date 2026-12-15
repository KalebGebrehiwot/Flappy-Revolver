using System;
using FlappyRevolver.Friends;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Accounts;
using KalebGebrehiwot.MobileCore.Friends;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Popup that sends a friend request to a full tag (Name#1234). It stays open after a send, so several
    /// friends can be added in a row. Close and Android Back close it (leave Allow Cancel Pop on).
    /// </summary>
    public sealed class AddFriendScreen : UIScreen
    {
        private const string HintText = "Enter your friend's tag, like Name#1234.";
        private const string SendingText = "Sending...";
        private const string SentText = "Request sent to {0}.";
        private const string NowFriendsText = "You are now friends with {0}!";

        [SerializeField] private TMP_InputField _tagField;
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private UIButton _sendButton;
        [SerializeField] private UIButton _closeButton;

        private bool _isSending;

        private void Awake()
        {
            _tagField.onValueChanged.AddListener(OnTagChanged);
            _tagField.onSubmit.AddListener(OnSubmit);
            _sendButton.onClick.AddListener(OnSend);
            _closeButton.onClick.AddListener(OnClose);
        }

        protected override void OnBeforeEnter()
        {
            _isSending = false;
            _tagField.SetTextWithoutNotify(string.Empty);
            _tagField.interactable = true;
            _closeButton.interactable = true;
            _messageText.text = HintText;
            RefreshSendButton();
        }

        private void OnTagChanged(string tag)
        {
            RefreshSendButton();
        }

        private void RefreshSendButton()
        {
            _sendButton.interactable = !_isSending && PlayerNames.HasSuffix(_tagField.text.Trim());
        }

        private void OnClose()
        {
            if (!_isSending)
            {
                _ = Navigation.Pop(Layer);
            }
        }

        private void OnSubmit(string tag)
        {
            OnSend();
        }

        private async void OnSend()
        {
            string tag = _tagField.text.Trim();
            if (_isSending || !PlayerNames.HasSuffix(tag) || !Services.TryGet(out IFriendsService friends))
            {
                return;
            }

            SetSending(true);
            _messageText.text = SendingText;

            try
            {
                FriendResult result = await friends.SendRequestByNameAsync(tag);

                // The scene may have reloaded while the request was being sent.
                if (this == null)
                {
                    return;
                }

                SetSending(false);

                if (result.IsSuccess)
                {
                    string format = result.Relation == FriendRelation.Friend ? NowFriendsText : SentText;
                    _messageText.text = string.Format(format, tag);
                    _tagField.SetTextWithoutNotify(string.Empty);
                    RefreshSendButton();
                    return;
                }

                _messageText.text = FriendsText.ErrorFor(result);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this != null)
                {
                    SetSending(false);
                    _messageText.text = FriendsText.FailedText;
                }
            }
        }

        private void SetSending(bool sending)
        {
            _isSending = sending;
            _tagField.interactable = !sending;
            _closeButton.interactable = !sending;
            RefreshSendButton();
        }
    }
}
