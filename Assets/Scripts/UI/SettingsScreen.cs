using System;
using FlappyRevolver.Accounts;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Auth;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Settings, opened from the menu. "Ad privacy" reopens the consent screen.
    /// The Account row shows who is signed in, or a sign-in button when silent sign-in failed.
    /// Play Games has no sign-out or account switch API, so switching accounts happens in the Play Games app.
    /// "Delete my data" opens <see cref="DeleteDataScreen"/> (shown to every player, under 13 included).
    /// </summary>
    public sealed class SettingsScreen : UIScreen
    {
        private const string NotSignedInText = "Not signed in";
        private const string SigningInText = "Signing in...";
        private const string SignInFailedText = "Couldn't sign in. Try again later.";

        [SerializeField] private AdConsentPrompt _consentPrompt;
        [SerializeField] private UIButton _adPrivacyButton;
        [SerializeField] private UIButton _backButton;

        [Header("Account")]
        [SerializeField] private TMP_Text _accountStatusText;
        [SerializeField] private UIButton _signInButton;
        [Tooltip("Shown while signed in: \"To use a different account, switch it in the Play Games app.\"")]
        [SerializeField] private GameObject _switchAccountHint;

        [Header("Username")]
        [Tooltip("Hidden for players under 13 (they can't pick a public name).")]
        [SerializeField] private UIButton _changeNameButton;
        [SerializeField] private UsernamePrompt _usernamePrompt;

        [Header("Data")]
        [SerializeField] private UIButton _deleteDataButton;

        private bool _isSigningIn;

        private void Awake()
        {
            _adPrivacyButton.onClick.AddListener(OnAdPrivacy);
            _backButton.onClick.AddListener(OnBack);
            _signInButton.onClick.AddListener(OnSignIn);
            _changeNameButton.onClick.AddListener(OnChangeName);
            _deleteDataButton.onClick.AddListener(OnDeleteData);
        }

        // The screen is active only while it is on the stack, so this subscribes only while it can be seen.
        private void OnEnable()
        {
            if (Services.TryGet(out IAuthService auth))
            {
                auth.SignedIn += OnSignedIn;
            }
        }

        private void OnDisable()
        {
            if (Services.TryGet(out IAuthService auth))
            {
                auth.SignedIn -= OnSignedIn;
            }
        }

        protected override void OnBeforeEnter()
        {
            RefreshAccount();
            RefreshChangeName();
        }

        private void RefreshChangeName()
        {
            _changeNameButton.gameObject.SetActive(UsernamePrompt.CanChooseName);
        }

        private async void OnChangeName()
        {
            try
            {
                await _usernamePrompt.ChangeNameAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void OnSignedIn(PlayerIdentity player)
        {
            RefreshAccount();
        }

        private void RefreshAccount()
        {
            if (_isSigningIn)
            {
                return;
            }

            bool signedIn = Services.TryGet(out IAuthService auth) && auth.IsSignedIn && auth.CurrentPlayer != null;

            _accountStatusText.text = signedIn ? "Signed in as " + auth.CurrentPlayer.DisplayName : NotSignedInText;
            _signInButton.gameObject.SetActive(!signedIn);
            _signInButton.interactable = true;
            _switchAccountHint.SetActive(signedIn);
        }

        private async void OnDeleteData()
        {
            try
            {
                await Navigation.Push<DeleteDataScreen>();
            }
            catch (OperationCanceledException)
            {
                // The scene was unloaded during the push.
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void OnBack()
        {
            _ = Navigation.Pop(Layer);
        }

        private async void OnSignIn()
        {
            if (_isSigningIn)
            {
                return;
            }

            _isSigningIn = true;
            _signInButton.interactable = false;
            _accountStatusText.text = SigningInText;

            try
            {
                AuthResult result = await PlayerSignIn.SignInAsync(interactive: true);

                // The scene may have reloaded while the Play Games UI was open.
                if (this == null)
                {
                    return;
                }

                _isSigningIn = false;
                RefreshAccount();

                if (!result.IsSuccess && result.Status != AuthStatus.Canceled)
                {
                    _accountStatusText.text = SignInFailedText;
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this != null)
                {
                    _isSigningIn = false;
                    RefreshAccount();
                }
            }
        }

        private async void OnAdPrivacy()
        {
            try
            {
                await _consentPrompt.ChangeConsentAsync();

                // The age answer may have changed, which decides whether a name can be chosen.
                if (this != null)
                {
                    RefreshChangeName();
                }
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
