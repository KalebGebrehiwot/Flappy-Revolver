using System;
using KalebGebrehiwot.UGUIExtension;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Settings, opened from the menu. "Ad privacy" reopens the consent screen.
    /// </summary>
    public sealed class SettingsScreen : UIScreen
    {
        [SerializeField] private AdConsentPrompt _consentPrompt;
        [SerializeField] private UIButton _adPrivacyButton;
        [SerializeField] private UIButton _backButton;

        private void Awake()
        {
            _adPrivacyButton.onClick.AddListener(OnAdPrivacy);
            _backButton.onClick.AddListener(OnBack);
        }

        private void OnBack()
        {
            _ = Navigation.Pop(Layer);
        }

        private async void OnAdPrivacy()
        {
            try
            {
                await _consentPrompt.ChangeConsentAsync();
            }
            catch (OperationCanceledException)
            {
                // The scene was unloaded while the consent screen was open.
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
