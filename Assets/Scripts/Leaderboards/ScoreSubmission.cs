using System.Threading.Tasks;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Leaderboards;
using UnityEngine;

namespace FlappyRevolver.Leaderboards
{
    /// <summary>
    /// Sends final scores to the <see cref="LeaderboardIds.HighScores"/> leaderboard. Everyone submits, including
    /// players under 13 (they appear under the name UGS generated for them). Failures are logged, never thrown or
    /// shown: the launch sync submits the local high score again later.
    /// </summary>
    public static class ScoreSubmission
    {
        /// <summary>
        /// Submits a final score. Returns the player's entry afterwards (their best score and its rank, since the
        /// leaderboard keeps the best), or null on failure or for a score of 0.
        /// </summary>
        public static async Task<LeaderboardEntry> SubmitAsync(int score)
        {
            if (score <= 0 || !Services.TryGet(out ILeaderboardService leaderboards))
            {
                return null;
            }

            LeaderboardEntry entry = await leaderboards.SubmitScoreAsync(LeaderboardIds.HighScores, score);
            if (entry == null)
            {
                Debug.Log($"[ScoreSubmission] Couldn't submit score {score}; the launch sync will retry the high score.");
            }

            return entry;
        }

        /// <summary>
        /// Submits the saved local high score if the leaderboard doesn't have it yet: for players who scored before
        /// v2.1.4, or whose game-over submission failed offline. Call after launch sign-in.
        /// </summary>
        public static async Task SyncHighScoreAsync(int localHighScore)
        {
            if (localHighScore <= 0 || !Services.TryGet(out ILeaderboardService leaderboards))
            {
                return;
            }

            // Null means no score yet, or a failure; submitting then is harmless (the leaderboard keeps the best).
            LeaderboardEntry entry = await leaderboards.GetPlayerScoreAsync(LeaderboardIds.HighScores);
            if (entry != null && entry.Score >= localHighScore)
            {
                return;
            }

            await SubmitAsync(localHighScore);
        }
    }
}
