using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FlappyRevolver.Friends;
using FlappyRevolver.Leaderboards;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Accounts;
using KalebGebrehiwot.MobileCore.Leaderboards;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Leaderboard, opened from the menu. Two tabs: Global (top scores) and Friends (the player and their friends,
    /// ranked among themselves; hidden for players who can't use friends, see <see cref="FriendsAccess"/>).
    /// The row under the list shows the player's own rank and score. Reloads on every entry and tab change.
    /// The Back button keeps its scene OnClick wiring (UIManager.MenuUI). Allow Cancel Pop on.
    /// </summary>
    public sealed class LeaderboardScreen : UIScreen
    {
        private enum Tab
        {
            Global,
            Friends,
        }

        private const int TopCount = 50;
        private const string LoadingText = "Loading...";
        private const string GlobalEmptyText = "No scores to show. Check your connection and try again.";
        private const string FriendsEmptyText = "No scores among your friends yet. Add friends from the menu.";
        private const string NoScoreText = "No score yet";

        [Header("Tabs")]
        [Tooltip("The selected tab's button is not interactable, which shows it as selected.")]
        [SerializeField] private UIButton _globalTabButton;
        [SerializeField] private UIButton _friendsTabButton;

        [Header("List")]
        [SerializeField] private LeaderboardRow _rowPrefab;
        [Tooltip("Content of the scroll view (with a Vertical Layout Group).")]
        [SerializeField] private Transform _rowContent;
        [Tooltip("Shown over the list: loading or empty-list text.")]
        [SerializeField] private TMP_Text _statusText;
        [Tooltip("The player's own rank and score, under the list.")]
        [SerializeField] private LeaderboardRow _playerRow;

        private readonly List<LeaderboardRow> _rows = new List<LeaderboardRow>();
        private Tab _tab = Tab.Global;
        private int _loadVersion;

        private void Awake()
        {
            _globalTabButton.onClick.AddListener(OnGlobalTab);
            _friendsTabButton.onClick.AddListener(OnFriendsTab);
        }

        protected override void OnBeforeEnter()
        {
            bool friendsAllowed = FriendsAccess.IsAllowed;
            _friendsTabButton.gameObject.SetActive(friendsAllowed);
            if (!friendsAllowed)
            {
                _tab = Tab.Global;
            }

            Reload();
        }

        private void OnGlobalTab()
        {
            _tab = Tab.Global;
            Reload();
        }

        private void OnFriendsTab()
        {
            _tab = Tab.Friends;
            Reload();
        }

        private async void Reload()
        {
            try
            {
                await LoadAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private async Task LoadAsync()
        {
            // A newer load (tab switch, re-entry) makes the results of older ones stale.
            int version = ++_loadVersion;
            Tab tab = _tab;

            _globalTabButton.interactable = tab != Tab.Global;
            _friendsTabButton.interactable = tab != Tab.Friends;
            ShowRows(Array.Empty<LeaderboardEntry>(), null);
            _statusText.text = LoadingText;
            _playerRow.BindMessage(LoadingText);

            if (!Services.TryGet(out ILeaderboardService leaderboards))
            {
                _statusText.text = GlobalEmptyText;
                _playerRow.BindMessage(NoScoreText);
                return;
            }

            IReadOnlyList<LeaderboardEntry> entries;
            LeaderboardEntry player;
            string playerId = Services.TryGet(out IPlayerAccountService account) && account.CurrentPlayer != null
                ? account.CurrentPlayer.PlayerId
                : null;

            if (tab == Tab.Global)
            {
                Task<IReadOnlyList<LeaderboardEntry>> top = leaderboards.GetTopScoresAsync(LeaderboardIds.HighScores, TopCount);
                Task<LeaderboardEntry> own = leaderboards.GetPlayerScoreAsync(LeaderboardIds.HighScores);
                await Task.WhenAll(top, own);
                entries = top.Result;
                player = own.Result;
            }
            else
            {
                entries = await leaderboards.GetFriendsScoresAsync(LeaderboardIds.HighScores);
                player = null;
            }

            // The scene may have reloaded, or another load started, while this one waited.
            if (this == null || version != _loadVersion)
            {
                return;
            }

            // Loading signs the account in if needed, so the player ID may only be known now.
            if (playerId == null && account != null && account.CurrentPlayer != null)
            {
                playerId = account.CurrentPlayer.PlayerId;
            }

            if (tab == Tab.Friends)
            {
                player = Find(entries, playerId);
            }

            ShowRows(entries, playerId);
            _statusText.text = entries.Count > 0 ? string.Empty : tab == Tab.Global ? GlobalEmptyText : FriendsEmptyText;

            if (player != null)
            {
                _playerRow.Bind(player.Rank, player.PlayerName, player.Score, isPlayer: true);
            }
            else
            {
                _playerRow.BindMessage(NoScoreText);
            }
        }

        private void ShowRows(IReadOnlyList<LeaderboardEntry> entries, string playerId)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (i == _rows.Count)
                {
                    _rows.Add(Instantiate(_rowPrefab, _rowContent));
                }

                LeaderboardEntry entry = entries[i];
                LeaderboardRow row = _rows[i];
                row.gameObject.SetActive(true);
                row.Bind(entry.Rank, entry.PlayerName, entry.Score, playerId != null && entry.PlayerId == playerId);
            }

            for (int i = entries.Count; i < _rows.Count; i++)
            {
                _rows[i].gameObject.SetActive(false);
            }
        }

        private static LeaderboardEntry Find(IReadOnlyList<LeaderboardEntry> entries, string playerId)
        {
            if (playerId == null)
            {
                return null;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].PlayerId == playerId)
                {
                    return entries[i];
                }
            }

            return null;
        }
    }
}
