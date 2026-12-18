using System.Threading.Tasks;
using FlappyRevolver.Saving;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Accounts;
using UnityEngine;

namespace FlappyRevolver.Accounts
{
    /// <summary>
    /// In-app deletion of the player's account and data (Google Play and App Store requirement), through
    /// MobileCore's <see cref="IAccountDeletionService"/>. MobileCore deletes the server data (friends, leaderboard
    /// scores) and the UGS account; this class adds the game's own step, which clears the player's PlayerPrefs
    /// keys once the account is gone. The caller then reloads the scene, and the next launch flow (consent,
    /// sign-in with a new empty account, username popup) runs as on a fresh install.
    /// </summary>
    public static class AccountDeletion
    {
        public const string LocalDataStepName = "LocalData";

        // The player's data on this device. PlaysSinceAd stays: it only paces interstitials and is not the
        // player's data (it will be replaced by a time interval). The consent answer is deleted so the age
        // question is asked again (it decides the under-13 rules).
        private static readonly string[] PlayerKeys =
        {
            PlayerPrefsKeys.Highscore,
            PlayerPrefsKeys.BackUpAmmo,
            PlayerPrefsKeys.AdConsentAnswered,
            PlayerPrefsKeys.AdConsentIsChild,
            PlayerPrefsKeys.AdConsentPersonalizedAds,
            PlayerPrefsKeys.UsernamePromptedPlayerId,
        };

        /// <summary>True while a deletion is running.</summary>
        public static bool IsDeleting => Services.TryGet(out IAccountDeletionService deletion) && deletion.IsDeleting;

        /// <summary>
        /// Deletes the player's data and account. Never throws. If <see cref="AccountDeletionResult.AccountDeleted"/>
        /// is false, nothing was lost and calling it again continues where it failed.
        /// </summary>
        public static Task<AccountDeletionResult> DeleteAsync()
        {
            if (!Services.TryGet(out IAccountDeletionService deletion))
            {
                return Task.FromResult(AccountDeletionResult.Fail(
                    AccountDeletionStatus.StepFailed, false, null, "No IAccountDeletionService is registered."));
            }

            return deletion.DeleteAccountAsync();
        }

        // MobileCore registers the deletion service at AfterAssembliesLoaded, so it exists here. Adding a step with
        // the same name replaces it, so this is safe if it ever runs twice.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSteps()
        {
            if (!Services.TryGet(out IAccountDeletionService deletion))
            {
                Debug.LogWarning("[AccountDeletion] No IAccountDeletionService; the local data step was not added.");
                return;
            }

            deletion.AddStep(AccountDeletionPhase.AfterAccount, LocalDataStepName, ClearLocalData);
        }

        private static Task ClearLocalData()
        {
            foreach (string key in PlayerKeys)
            {
                PlayerPrefs.DeleteKey(key);
            }

            PlayerPrefs.Save();
            return Task.CompletedTask;
        }
    }
}
