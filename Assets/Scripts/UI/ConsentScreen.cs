using FlappyRevolver.Ads;
using KalebGebrehiwot.UGUIExtension;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Ad consent popup. Step 1 asks the player's age; under 13 closes at once with child-directed ads.
    /// Step 2 asks whether personalized ads are allowed. Set Allow Cancel Pop off: the player must answer.
    /// </summary>
    public sealed class ConsentScreen : UIResultScreen<AdConsent>
    {
        [Header("Step 1: age")]
        [SerializeField] private GameObject _ageStep;
        [SerializeField] private UIButton _adultButton;
        [SerializeField] private UIButton _childButton;

        [Header("Step 2: personalized ads")]
        [SerializeField] private GameObject _adsStep;
        [SerializeField] private UIButton _allowButton;
        [SerializeField] private UIButton _declineButton;

        private void Awake()
        {
            _adultButton.onClick.AddListener(ShowAdsStep);
            _childButton.onClick.AddListener(OnChild);
            _allowButton.onClick.AddListener(OnAllow);
            _declineButton.onClick.AddListener(OnDecline);
        }

        protected override void OnBeforeEnter()
        {
            _ageStep.SetActive(true);
            _adsStep.SetActive(false);
        }

        private void ShowAdsStep()
        {
            _ageStep.SetActive(false);
            _adsStep.SetActive(true);
        }

        private void OnChild()
        {
            Close(new AdConsent(isChild: true, allowsPersonalizedAds: false));
        }

        private void OnAllow()
        {
            Close(new AdConsent(isChild: false, allowsPersonalizedAds: true));
        }

        private void OnDecline()
        {
            Close(new AdConsent(isChild: false, allowsPersonalizedAds: false));
        }
    }
}
