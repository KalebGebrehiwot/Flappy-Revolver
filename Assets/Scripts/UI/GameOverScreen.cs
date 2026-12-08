using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Game over results. Set Allow Cancel Pop off.
    /// The Continue and Revive buttons keep their scene OnClick wiring.
    /// </summary>
    public sealed class GameOverScreen : UIScreen
    {
        [SerializeField] private TMP_Text _finalScoreText;
        [SerializeField] private TMP_Text _highScoreText;
        [SerializeField] private TMP_Text _bottlesHitText;
        [SerializeField] private GameObject _newHighScoreBadge;
        [SerializeField] private UIButton _reviveButton;

        protected override void OnBeforeEnter()
        {
            GameManager game = GameManager._GameManInstance;

            _finalScoreText.text = game.finalScore.ToString();
            _highScoreText.text = StoreOrLoadScore.GetScore(game.encryptionKey).ToString();
            _bottlesHitText.text = "x" + game.bottlesHit;
            _newHighScoreBadge.SetActive(game.newHighScore);

            AdsManager ads = AdsManager.Instance;
            _reviveButton.interactable = !game.hasRevived && ads != null && ads.RewardedAdAvailable();
        }
    }
}
