using System;
using FlappyRevolver.Leaderboards;
using KalebGebrehiwot.MobileCore.Leaderboards;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Game over results. Set Allow Cancel Pop off.
    /// The Continue and Revive buttons keep their scene OnClick wiring.
    /// Submits the final score to the leaderboard on entry and then shows the player's global rank.
    /// </summary>
    public sealed class GameOverScreen : UIScreen
    {
        [SerializeField] private TMP_Text _finalScoreText;
        [SerializeField] private TMP_Text _highScoreText;
        [SerializeField] private TMP_Text _bottlesHitText;
        [SerializeField] private GameObject _newHighScoreBadge;
        [SerializeField] private UIButton _reviveButton;
        [Tooltip("\"Global rank #12\" once the score is submitted; empty until then and on failure.")]
        [SerializeField] private TMP_Text _rankText;

        private const string RankFormat = "Global rank #{0}";

        private int _submitVersion;

        protected override void OnBeforeEnter()
        {
            GameManager game = GameManager._GameManInstance;

            _finalScoreText.text = game.finalScore.ToString();
            _highScoreText.text = StoreOrLoadScore.GetScore(game.encryptionKey).ToString();
            _bottlesHitText.text = "x" + game.bottlesHit;
            _newHighScoreBadge.SetActive(game.newHighScore);

            AdsManager ads = AdsManager.Instance;
            _reviveButton.interactable = !game.hasRevived && ads != null && ads.RewardedAdAvailable();

            _rankText.text = string.Empty;
            SubmitScore(game.finalScore);
        }

        private async void SubmitScore(int finalScore)
        {
            // A later game over (after a revive) makes an earlier, slower submission's rank stale.
            int version = ++_submitVersion;
            try
            {
                LeaderboardEntry entry = await ScoreSubmission.SubmitAsync(finalScore);

                // The scene may have reloaded (Continue) while the score was being sent.
                if (this == null || version != _submitVersion || entry == null)
                {
                    return;
                }

                // The leaderboard keeps the best score, so this is the rank of the player's best.
                _rankText.text = string.Format(RankFormat, entry.Rank);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
