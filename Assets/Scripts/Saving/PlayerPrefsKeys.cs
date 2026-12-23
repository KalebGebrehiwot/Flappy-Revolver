namespace FlappyRevolver.Saving
{
    /// <summary>
    /// PlayerPrefs keys used by new and migrated code. Legacy scripts still use their own string literals.
    /// </summary>
    public static class PlayerPrefsKeys
    {
        /// <summary>Legacy key (written by <c>StoreOrLoadScore</c> and <c>GameManager</c>): encrypted local high score.</summary>
        public const string Highscore = "Highscore";

        /// <summary>Legacy key (also written by <c>GameManager</c> and <c>PlayerControlls</c>): back-up ammo count.</summary>
        public const string BackUpAmmo = "BackUpAmmo";

        /// <summary>1 once the player has answered the ad consent screen.</summary>
        public const string AdConsentAnswered = "AdConsentAnswered";

        /// <summary>1 if the player said they are under 13.</summary>
        public const string AdConsentIsChild = "AdConsentIsChild";

        /// <summary>1 if the player allowed personalized ads.</summary>
        public const string AdConsentPersonalizedAds = "AdConsentPersonalizedAds";

        /// <summary>UGS player ID that was last offered the first-launch username popup (saved or skipped).</summary>
        public const string UsernamePromptedPlayerId = "UsernamePromptedPlayerId";

        /// <summary>Master volume, 0 to 1 (float). Missing means full volume.</summary>
        public const string MasterVolume = "MasterVolume";
    }
}
