using FlappyRevolver.Friends;
using FlappyRevolver.Saving;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Friends;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Main menu (root of the main layer). Set Allow Cancel Pop off.
    /// The Refill and Leaderboard buttons keep their scene OnClick wiring.
    /// The Friends button is hidden for players who can't use friends (<see cref="FriendsAccess"/>); its badge
    /// shows how many friend requests are waiting.
    /// </summary>
    public sealed class MenuScreen : UIScreen
    {
        // Same as the refill amount in GameManager.RefillBackUpAmmo.
        private const int MaxBackUpAmmo = 6;
        // Same odds as the legacy UIManager: Random.Range(0, 101) > 80.
        private const int TutorialThreshold = 80;

        [SerializeField] private TMP_Text _highScoreText;
        [SerializeField] private GameObject _tutorialText;
        [SerializeField] private UIButton _refillButton;
        [SerializeField] private UIButton _settingsButton;

        [Header("Friends")]
        [SerializeField] private UIButton _friendsButton;
        [Tooltip("Shown while friend requests are waiting.")]
        [SerializeField] private GameObject _inboxBadge;
        [SerializeField] private TMP_Text _inboxBadgeText;

        private void Awake()
        {
            _settingsButton.onClick.AddListener(OpenSettings);
            _friendsButton.onClick.AddListener(OpenFriends);
        }

        // The screen is active only while it is on the stack, so this subscribes only while it can be seen.
        private void OnEnable()
        {
            if (Services.TryGet(out IFriendsService friends))
            {
                friends.Changed += RefreshFriends;
            }
        }

        private void OnDisable()
        {
            if (Services.TryGet(out IFriendsService friends))
            {
                friends.Changed -= RefreshFriends;
            }
        }

        protected override void OnBeforeEnter()
        {
            GameManager game = GameManager._GameManInstance;

            // Read from PlayerPrefs, not GameManager.HighScore / PlayerControlls.backUpAmmo:
            // the first entry runs at the navigation manager's Start, which may come before theirs.
            _highScoreText.text = StoreOrLoadScore.GetScore(game.encryptionKey).ToString();

            AdsManager ads = AdsManager.Instance;
            _refillButton.interactable = PlayerPrefs.GetInt(PlayerPrefsKeys.BackUpAmmo, MaxBackUpAmmo) < MaxBackUpAmmo
                && ads != null && ads.RewardedAdAvailable();

            _tutorialText.SetActive(Random.Range(0, 101) > TutorialThreshold);
            RefreshFriends();
        }

        private void RefreshFriends()
        {
            bool allowed = FriendsAccess.IsAllowed;
            _friendsButton.gameObject.SetActive(allowed);

            int requests = allowed && Services.TryGet(out IFriendsService friends) ? friends.IncomingRequests.Count : 0;
            _inboxBadge.SetActive(requests > 0);
            _inboxBadgeText.text = requests.ToString();
        }

        private void OpenFriends()
        {
            if (FriendsAccess.IsAllowed)
            {
                _ = Navigation.Push<FriendsScreen>();
            }
        }

        private void OpenSettings()
        {
            _ = Navigation.Push<SettingsScreen>();
        }
    }
}
