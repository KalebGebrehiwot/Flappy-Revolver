using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// In-game HUD: distance score, bonus score and the bullets left in the clip.
    /// Set Allow Cancel Pop off. The Pause button keeps its scene OnClick wiring.
    /// </summary>
    public sealed class HudScreen : UIScreen
    {
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private TMP_Text _bonusText;
        [SerializeField] private GameObject[] _clipBullets;

        private int _shownScore = -1;
        private int _shownBonus = -1;

        protected override void OnBeforeEnter()
        {
            _shownScore = -1;
            _shownBonus = -1;
            RefreshAmmo();
        }

        private void Update()
        {
            GameManager game = GameManager._GameManInstance;
            if (game.gameState != GameManager.GameState.PlayState)
            {
                return;
            }

            // Only rebuild the text when the value changes; SetText with a number doesn't allocate.
            int score = game.score / 4;
            if (score != _shownScore)
            {
                _shownScore = score;
                _scoreText.SetText("{0}m", score);
            }

            int bonus = game.BonusScore;
            if (bonus != _shownBonus)
            {
                _shownBonus = bonus;
                _bonusText.SetText("Bonus : {0}", bonus);
            }
        }

        public void RefreshAmmo()
        {
            int ammo = GameManager._GameManInstance.playerControlls.ammo;
            for (int i = 0; i < _clipBullets.Length; i++)
            {
                _clipBullets[i].SetActive(i < ammo);
            }
        }
    }
}
