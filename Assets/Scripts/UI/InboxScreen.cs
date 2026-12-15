using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FlappyRevolver.Friends;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Friends;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Friend requests other players sent, opened from <see cref="FriendsScreen"/>: one row each, with Accept and Reject.
    /// Rejecting doesn't tell the sender. Redraws on any change, including requests arriving while it is open.
    /// Allow Cancel Pop on.
    /// </summary>
    public sealed class InboxScreen : UIScreen
    {
        private const string EmptyText = "No friend requests.";
        private const string AcceptLabel = "Accept";
        private const string RejectLabel = "Reject";

        [SerializeField] private UIButton _backButton;
        [SerializeField] private FriendRow _rowPrefab;
        [Tooltip("Content of the scroll view (with a Vertical Layout Group).")]
        [SerializeField] private Transform _rowContent;
        [Tooltip("Shown over the list: empty-list text or the last error.")]
        [SerializeField] private TMP_Text _statusText;

        private FriendRowList _rows;
        private bool _isBusy;
        private string _error;

        private void Awake()
        {
            _rows = new FriendRowList(_rowPrefab, _rowContent);
            _backButton.onClick.AddListener(OnBack);
        }

        // The screen is active only while it is on the stack, so this subscribes only while it can be seen.
        private void OnEnable()
        {
            if (Services.TryGet(out IFriendsService friends))
            {
                friends.Changed += Redraw;
            }
        }

        private void OnDisable()
        {
            if (Services.TryGet(out IFriendsService friends))
            {
                friends.Changed -= Redraw;
            }
        }

        protected override void OnBeforeEnter()
        {
            _error = null;
            Redraw();
        }

        private void Redraw()
        {
            if (!Services.TryGet(out IFriendsService friends))
            {
                return;
            }

            IReadOnlyList<FriendEntry> requests = friends.IncomingRequests;

            _rows.Begin();
            for (int i = 0; i < requests.Count; i++)
            {
                FriendEntry entry = requests[i];
                _rows.Next().Bind(FriendsText.FullName(entry),
                    AcceptLabel, () => OnAccept(entry),
                    RejectLabel, () => OnReject(entry));
            }

            int shown = _rows.End();
            _rows.SetInteractable(!_isBusy);
            _statusText.text = _error ?? (shown > 0 ? string.Empty : EmptyText);
        }

        private void OnBack()
        {
            _ = Navigation.Pop(Layer);
        }

        private async void OnAccept(FriendEntry entry)
        {
            try
            {
                await RunAsync(friends => friends.AcceptRequestAsync(entry.PlayerId));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private async void OnReject(FriendEntry entry)
        {
            try
            {
                await RunAsync(friends => friends.DeclineRequestAsync(entry.PlayerId));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        // One call at a time; the rows are disabled meanwhile. The list redraws through Changed.
        private async Task RunAsync(Func<IFriendsService, Task<FriendResult>> call)
        {
            if (_isBusy || !Services.TryGet(out IFriendsService friends))
            {
                return;
            }

            _isBusy = true;
            _error = null;
            _rows.SetInteractable(false);

            try
            {
                FriendResult result = await call(friends);
                if (this == null)
                {
                    return;
                }

                _error = result.IsSuccess ? null : FriendsText.ErrorFor(result);
            }
            finally
            {
                if (this != null)
                {
                    _isBusy = false;
                    Redraw();
                }
            }
        }
    }
}
