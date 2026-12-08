using FlappyRevolver.Saving;
using UnityEngine;

namespace FlappyRevolver.Ads
{
    /// <summary>
    /// Saves the player's ad consent answer in PlayerPrefs so the consent screen is only shown once.
    /// </summary>
    public static class AdConsentStore
    {
        public static bool TryLoad(out AdConsent consent)
        {
            if (PlayerPrefs.GetInt(PlayerPrefsKeys.AdConsentAnswered, 0) != 1)
            {
                consent = default;
                return false;
            }

            consent = new AdConsent(
                PlayerPrefs.GetInt(PlayerPrefsKeys.AdConsentIsChild, 0) == 1,
                PlayerPrefs.GetInt(PlayerPrefsKeys.AdConsentPersonalizedAds, 0) == 1);
            return true;
        }

        public static void Save(AdConsent consent)
        {
            PlayerPrefs.SetInt(PlayerPrefsKeys.AdConsentIsChild, consent.IsChild ? 1 : 0);
            PlayerPrefs.SetInt(PlayerPrefsKeys.AdConsentPersonalizedAds, consent.AllowsPersonalizedAds ? 1 : 0);
            PlayerPrefs.SetInt(PlayerPrefsKeys.AdConsentAnswered, 1);
            PlayerPrefs.Save();
        }
    }
}
