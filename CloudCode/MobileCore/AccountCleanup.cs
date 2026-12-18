using System;
using System.Net;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.Leaderboards.Admin.Api;

namespace MobileCore.CloudCode
{
    /// <summary>
    /// Server-side part of Mobile Core's account deletion. Called by the game's
    /// <c>CloudCodeDeletionStep</c> before the player's account is deleted.
    /// </summary>
    /// <remarks>
    /// Admin APIs need a service account (Cloud Code's own token does not work with them). Its key
    /// is read from the Secret Manager on every call and never leaves the server. Set up:
    /// <see cref="ServiceAccountKeyIdSecret"/> and <see cref="ServiceAccountSecretSecret"/>, both
    /// readable by Cloud Code; the service account needs the "Leaderboards Admin" project role.
    /// Errors are thrown with a message; Cloud Code logs them and returns them to the caller.
    /// </remarks>
    public class AccountCleanup
    {
        public const string ServiceAccountKeyIdSecret = "MOBILECORE_SERVICE_ACCOUNT_KEY_ID";
        public const string ServiceAccountSecretSecret = "MOBILECORE_SERVICE_ACCOUNT_SECRET";

        private readonly ISecretClient _secrets;
        private readonly ILeaderboardsApi _leaderboards;

        public AccountCleanup(ISecretClient secrets, ILeaderboardsApi leaderboards)
        {
            _secrets = secrets;
            _leaderboards = leaderboards;
        }

        /// <summary>
        /// Removes the calling player's server-side data: their scores on every live leaderboard.
        /// Archived leaderboard versions can't be changed per player (see the Integration Guide).
        /// The player is always the authenticated caller; the endpoint takes no arguments. Safe to
        /// call again: data that is already gone counts as success.
        /// </summary>
        [CloudCodeFunction("DeletePlayerData")]
        public async Task DeletePlayerData(IExecutionContext context)
        {
            var playerId = context.PlayerId;
            if (string.IsNullOrEmpty(playerId))
                throw new InvalidOperationException("DeletePlayerData must be called by a signed-in player.");

            var (keyId, secret) = await GetServiceAccount(context);

            try
            {
                await _leaderboards.DeleteLeaderboardPlayerScoreAllLiveLeaderboardsAsync(
                    context, keyId, secret,
                    Guid.Parse(context.ProjectId), Guid.Parse(context.EnvironmentId), playerId);
            }
            catch (ApiException e) when (e.Response?.StatusCode == HttpStatusCode.NotFound)
            {
                // No scores left: already deleted.
            }
            catch (ApiException e)
            {
                throw new Exception($"Deleting leaderboard scores failed ({(int?)e.Response?.StatusCode}): {e.Message}");
            }
        }

        private async Task<(string keyId, string secret)> GetServiceAccount(IExecutionContext context)
        {
            try
            {
                var keyId = await _secrets.GetSecret(context, ServiceAccountKeyIdSecret);
                var secret = await _secrets.GetSecret(context, ServiceAccountSecretSecret);
                if (string.IsNullOrEmpty(keyId?.Value) || string.IsNullOrEmpty(secret?.Value))
                    throw new InvalidOperationException("empty value");
                return (keyId.Value, secret.Value);
            }
            catch (Exception e)
            {
                throw new Exception(
                    $"Service account is not set up: add the secrets {ServiceAccountKeyIdSecret} and " +
                    $"{ServiceAccountSecretSecret} and let Cloud Code read them. ({e.Message})");
            }
        }
    }
}
