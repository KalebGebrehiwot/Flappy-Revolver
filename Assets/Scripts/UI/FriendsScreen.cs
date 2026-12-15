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
    /// Friends, opened from the menu (only for players allowed to use friends, see <see cref="FriendsAccess"/>).
    /// Two tabs: Friends (Remove, after a confirm popup) and Pending, the requests the player sent (Cancel).
    /// Opens the inbox and the Add friend popup. Reloads the lists on every entry and redraws on any change.
    /// Allow Cancel Pop on.
    /// </summary>
    public sealed class FriendsScreen : UIScreen
    {
        private enum Tab
        {
            Friends,
            Pending,
        }

        private const string LoadingText = "Loading...";
        private const string NoFriendsText = "No friends yet. Tap Add friend and enter a friend's tag.";
        private const string NoPendingText = "No pending requests.";
        private const string RemoveLabel = "Remove";
        private const string CancelLabel = "Cancel";
        private const string ConfirmRemoveText = "Remove {0} from your friends?";
        private const string InboxLabel = "Inbox";
        private const string InboxCountLabel = "Inbox ({0})";

        [SerializeField] private UIButton _backButton;
        [SerializeField] private UIButton _addFriendButton;
        [SerializeField] private UIButton _inboxButton;
        [SerializeField] private TMP_Text _inboxLabel;

        [Header("Tabs")]
        [Tooltip("The selected tab's button is not interactable, which shows it as selected.")]
        [SerializeField] private UIButton _friendsTabButton;
        [SerializeField] private UIButton _pendingTabButton;

        [Header("List")]
        [SerializeField] private FriendRow _rowPrefab;
        [Tooltip("Content of the scroll view (with a Vertical Layout Group).")]
        [SerializeField] private Transform _rowContent;
        [Tooltip("Shown over the list: loading, empty-list text or the last error.")]
        [SerializeField] private TMP_Text _statusText;

        private FriendRowList _rows;
        private Tab _tab = Tab.Friends;
        private bool _isBusy;
        private bool _isLoading;
        private string _error;

        private void Awake()
        {
            _rows = new FriendRowList(_rowPrefab, _rowContent);
            _backButton.onClick.AddListener(OnBack);
            _addFriendButton.onClick.AddListener(OnAddFriend);
            _inboxButton.onClick.AddListener(OnInbox);
            _friendsTabButton.onClick.AddListener(OnFriendsTab);
            _pendingTabButton.onClick.AddListener(OnPendingTab);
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
            _ = ReloadAsync();
        }

        // Picks up changes made on another device or while the game was closed.
        private async Task ReloadAsync()
        {
            if (_isLoading || !Services.TryGet(out IFriendsService friends))
            {
                return;
            }

            _isLoading = true;
            Redraw();

            try
            {
                FriendResult result = await friends.RefreshAsync();
                if (this == null)
                {
                    return;
                }

                _isLoading = false;
                _error = result.IsSuccess ? null : FriendsText.ErrorFor(result);
                Redraw();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this != null)
                {
                    _isLoading = false;
                    _error = FriendsText.FailedText;
                    Redraw();
                }
            }
        }

        private void Redraw()
        {
            if (!Services.TryGet(out IFriendsService friends))
            {
                return;
            }

            int inboxCount = friends.IncomingRequests.Count;
            _inboxLabel.text = inboxCount > 0 ? string.Format(InboxCountLabel, inboxCount) : InboxLabel;
            _friendsTabButton.interactable = _tab != Tab.Friends;
            _pendingTabButton.interactable = _tab != Tab.Pending;

            IReadOnlyList<FriendEntry> entries = _tab == Tab.Friends ? friends.Friends : friends.OutgoingRequests;

            _rows.Begin();
            for (int i = 0; i < entries.Count; i++)
            {
                FriendEntry entry = entries[i];
                FriendRow row = _rows.Next();
                if (_tab == Tab.Friends)
                {
                    row.Bind(FriendsText.ShortName(entry), RemoveLabel, () => OnRemove(entry));
                }
                else
                {
                    row.Bind(FriendsText.FullName(entry), CancelLabel, () => OnCancelRequest(entry));
                }
            }

            int shown = _rows.End();
            _rows.SetInteractable(!_isBusy);
            _statusText.text = StatusText(shown, friends.IsLoaded);
        }

        private string StatusText(int shown, bool loaded)
        {
            if (_error != null)
            {
                return _error;
            }

            if (shown > 0)
            {
                return string.Empty;
            }

            if (_isLoading && !loaded)
            {
                return LoadingText;
            }

            return _tab == Tab.Friends ? NoFriendsText : NoPendingText;
        }

        private void OnFriendsTab()
        {
            _tab = Tab.Friends;
            Redraw();
        }

        private void OnPendingTab()
        {
            _tab = Tab.Pending;
            Redraw();
        }

        private void OnBack()
        {
            _ = Navigation.Pop(Layer);
        }

        private void OnAddFriend()
        {
            _ = Navigation.Push<AddFriendScreen>();
        }

        private void OnInbox()
        {
            _ = Navigation.Push<InboxScreen>();
        }

        private async void OnRemove(FriendEntry entry)
        {
            if (_isBusy)
            {
                return;
            }

            try
            {
                UIResult<bool> confirm = await Navigation.PushForResult<ConfirmScreen, string, bool>(
                    string.Format(ConfirmRemoveText, FriendsText.ShortName(entry)));
                if (this == null || confirm.Cancelled || !confirm.Value)
                {
                    return;
                }

                await RunAsync(friends => friends.RemoveFriendAsync(entry.PlayerId));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private async void OnCancelRequest(FriendEntry entry)
        {
            try
            {
                await RunAsync(friends => friends.CancelRequestAsync(entry.PlayerId));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        // One call at a time; the rows are disabled meanwhile. The lists redraw through Changed.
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
