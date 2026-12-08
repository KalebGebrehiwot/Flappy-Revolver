using System;
using FlappyRevolver.Ads;
using FlappyRevolver.UI;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Ads;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

/// <summary>
/// Game-side wrapper around MobileCore's <see cref="IAdService"/>. The public methods keep their
/// legacy names and signatures because scene buttons call them through UnityEvents.
/// Stays in the global namespace for the same reason (UnityEvents store the type name).
/// </summary>
public sealed class AdsManager : MonoBehaviour
{
    private const string PlaysSinceAdKey = "PlaysSinceAd";

    private static AdsManager instance;

    [Tooltip("No longer used: the LevelPlay app key now lives in Resources/MobileCore/LevelPlayAdSettings. Copy it there; this field can then be removed.")]
    [FormerlySerializedAs("appKey_IS")]
    [SerializeField] private string _legacyAppKey;

    [Header("Rewarded Ads")]
    [FormerlySerializedAs("onRefillReward")]
    [SerializeField] private UnityEvent _onRefillReward;
    [FormerlySerializedAs("onReviveReward")]
    [SerializeField] private UnityEvent _onReviveReward;

    [Header("Consent")]
    [Tooltip("Ads initialize only after this has the player's consent answer.")]
    [SerializeField] private AdConsentPrompt _consentPrompt;

    //-------------- Getters and Setters ----------------------
    public static AdsManager Instance { get { return instance; } }
    //---------------------------------------------------------

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    private void Start()
    {
        InitializeAds();
    }

    private async void InitializeAds()
    {
        if (!TryGetAds(out IAdService ads) || ads.IsInitialized)
        {
            return;
        }

        try
        {
            // Shows the consent screen on first launch; afterwards returns the saved answer at once.
            AdConsent consent = await _consentPrompt.GetConsentAsync();

            // The scene may have reloaded while the consent screen was open.
            if (this == null)
            {
                return;
            }

            consent.ApplyTo(ads);
            bool initialized = await ads.InitializeAsync();
            if (!initialized)
            {
                Debug.LogWarning("[AdsManager] Ads failed to initialize.");
            }
        }
        catch (OperationCanceledException)
        {
            // The scene was unloaded before the player answered the consent screen.
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    /// <summary>
    /// Passes a changed consent answer (from Settings) to the ad SDK. With LevelPlay, CCPA and COPPA
    /// changes made after initialization take full effect on the next launch.
    /// </summary>
    public void ApplyConsent(AdConsent consent)
    {
        if (TryGetAds(out IAdService ads))
        {
            consent.ApplyTo(ads);
        }
    }

    private static bool TryGetAds(out IAdService ads)
    {
        if (Services.TryGet(out ads))
        {
            return true;
        }

        Debug.LogWarning("[AdsManager] No IAdService registered. Ads are disabled.");
        return false;
    }

    private static void ResetPlaysSinceAd(AdResult result)
    {
        if (result == AdResult.Completed || result == AdResult.Skipped)
        {
            PlayerPrefs.SetInt(PlaysSinceAdKey, 0);
        }
    }

    //---------- Rewarded Ads ---------------

    /// <summary>Kept for scene wiring. MobileCore loads and reloads rewarded ads automatically.</summary>
    public void LoadRewardedAd()
    {
    }

    public bool RewardedAdAvailable()
    {
        return Services.TryGet(out IAdService ads) && ads.IsRewardedReady;
    }

    /// <param name="placementindex">0 = revive, 1 = ammo refill.</param>
    public async void ShowRewardedAd(int placementindex)
    {
        if (!RewardedAdAvailable())
        {
            Debug.Log("Rewarded Ad not ready");
            return;
        }

        try
        {
            AdResult result = await Services.Get<IAdService>().ShowRewardedAsync();
            ResetPlaysSinceAd(result);

            // The scene may have reloaded while the ad was showing.
            if (this == null || result != AdResult.Completed)
            {
                return;
            }

            switch (placementindex)
            {
                case 0:
                    _onReviveReward.Invoke();
                    break;
                case 1:
                    _onRefillReward.Invoke();
                    break;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    // ---------- Interstitial Ads --------------

    public bool InterstitialAdAvailable()
    {
        return Services.TryGet(out IAdService ads) && ads.IsInterstitialReady;
    }

    /// <summary>Kept for scene wiring. MobileCore loads and reloads interstitial ads automatically.</summary>
    public void LoadInterstitial()
    {
    }

    public async void ShowInterstitialAd()
    {
        if (!InterstitialAdAvailable())
        {
            Debug.Log("Interstitial Ad not ready");
            return;
        }

        try
        {
            AdResult result = await Services.Get<IAdService>().ShowInterstitialAsync();
            ResetPlaysSinceAd(result);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    // ------------- Banner Ads -------------------

    public void LoadBannerAd()
    {
        ShowBannerAd();
    }

    public void ShowBannerAd()
    {
        if (TryGetAds(out IAdService ads))
        {
            ads.ShowBanner(BannerPosition.Bottom);
        }
    }

    public void DestroyBanner()
    {
        if (TryGetAds(out IAdService ads))
        {
            ads.HideBanner();
        }
    }
}
