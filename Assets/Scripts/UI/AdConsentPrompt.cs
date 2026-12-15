using System;
using System.Threading.Tasks;
using FlappyRevolver.Ads;
using KalebGebrehiwot.UGUIExtension;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Gets the player's ad consent: the saved answer, or the <see cref="ConsentScreen"/> answer, which is then saved.
    /// </summary>
    public sealed class AdConsentPrompt : MonoBehaviour
    {
        [SerializeField] private UINavigationManager _navigation;

        private Task<AdConsent> _pendingConsent;

        /// <summary>
        /// Returns the saved consent, or shows the consent screen and saves the answer.
        /// Callers waiting at the same time (AdsManager, AccountStartup) share one request, so the screen opens once.
        /// Throws <see cref="OperationCanceledException"/> if the screen closed without an answer (scene unloaded).
        /// </summary>
        public Task<AdConsent> GetConsentAsync()
        {
            // A request that failed or was cancelled is not reused.
            if (_pendingConsent == null || _pendingConsent.IsFaulted || _pendingConsent.IsCanceled)
            {
                _pendingConsent = LoadOrAskConsentAsync();
            }

            return _pendingConsent;
        }

        private async Task<AdConsent> LoadOrAskConsentAsync()
        {
            if (AdConsentStore.TryLoad(out AdConsent saved))
            {
                return saved;
            }

            UIResult<AdConsent> result = await _navigation.PushForResult<ConsentScreen, AdConsent>();
            if (result.Cancelled)
            {
                throw new OperationCanceledException("The ad consent screen closed without an answer.");
            }

            AdConsentStore.Save(result.Value);
            return result.Value;
        }

        /// <summary>
        /// Shows the consent screen again (from Settings), saves the new answer and passes it to the ad SDK.
        /// Returns false if the screen closed without an answer.
        /// </summary>
        public async Task<bool> ChangeConsentAsync()
        {
            UIResult<AdConsent> result = await _navigation.PushForResult<ConsentScreen, AdConsent>();
            if (result.Cancelled)
            {
                return false;
            }

            AdConsentStore.Save(result.Value);
            _pendingConsent = Task.FromResult(result.Value);

            AdsManager ads = AdsManager.Instance;
            if (ads != null)
            {
                ads.ApplyConsent(result.Value);
            }

            return true;
        }
    }
}
