using FlappyRevolver.Saving;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Main menu (root of the main layer). Set Allow Cancel Pop off.
    /// The Refill and Leaderboard buttons keep their scene OnClick wiring.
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

        private void Awake()
        {
            _settingsButton.onClick.AddListener(OpenSettings);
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
        }

        private void OpenSettings()
        {
            _ = Navigation.Push<SettingsScreen>();
        }
    }
}
