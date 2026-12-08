using KalebGebrehiwot.MobileCore.Ads;

namespace FlappyRevolver.Ads
{
    /// <summary>
    /// The player's answer on the ad consent screen. A child never gets personalized ads.
    /// </summary>
    public readonly struct AdConsent
    {
        public AdConsent(bool isChild, bool allowsPersonalizedAds)
        {
            IsChild = isChild;
            AllowsPersonalizedAds = !isChild && allowsPersonalizedAds;
        }

        /// <summary>The player said they are under 13 (COPPA).</summary>
        public bool IsChild { get; }

        /// <summary>The player allowed personalized ads. Always false for a child.</summary>
        public bool AllowsPersonalizedAds { get; }

        /// <summary>
        /// Passes the choice to the ad SDK. Call before <see cref="IAdService.InitializeAsync"/>.
        /// </summary>
        public void ApplyTo(IAdService ads)
        {
            ads.SetChildDirected(IsChild);
            ads.SetGdprConsent(AllowsPersonalizedAds);
            ads.SetCcpaDoNotSell(!AllowsPersonalizedAds);
        }
    }
}
