using System;
using KalebGebrehiwot.MobileCore.Accounts;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// One leaderboard line: rank, name without its #1234 suffix, and score. The player's own line is highlighted.
    /// Used for the list rows (reused between redraws) and for the "you" row under the list.
    /// </summary>
    public sealed class LeaderboardRow : MonoBehaviour
    {
        private const string UnknownPlayer = "Unknown player";
        private const string NoRank = "-";

        [SerializeField] private TMP_Text _rankText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _highlightColor = Color.cyan;

        public void Bind(int rank, string fullName, double score, bool isPlayer)
        {
            string name = PlayerNames.WithoutSuffix(fullName);
            _rankText.text = "#" + rank;
            _nameText.text = string.IsNullOrEmpty(name) ? UnknownPlayer : name;
            _scoreText.text = ((long)Math.Round(score)).ToString();
            SetColor(isPlayer ? _highlightColor : _normalColor);
        }

        /// <summary>A line with no rank or score, e.g. "No score yet" for the player.</summary>
        public void BindMessage(string message)
        {
            _rankText.text = NoRank;
            _nameText.text = message;
            _scoreText.text = string.Empty;
            SetColor(_normalColor);
        }

        private void SetColor(Color color)
        {
            _rankText.color = color;
            _nameText.color = color;
            _scoreText.color = color;
        }
    }
}
