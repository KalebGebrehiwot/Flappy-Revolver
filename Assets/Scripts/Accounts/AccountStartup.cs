using System;
using FlappyRevolver.Friends;
using FlappyRevolver.UI;
using KalebGebrehiwot.MobileCore.Auth;
using UnityEngine;

namespace FlappyRevolver.Accounts
{
    /// <summary>
    /// Signs the player in silently at launch, after the ad consent screen has been answered, then offers
    /// the username popup if this account hasn't been asked yet, then loads the friend lists.
    /// A failed sign-in doesn't stop the game; the player can sign in later from Settings.
    /// </summary>
    public sealed class AccountStartup : MonoBehaviour
    {
        [Tooltip("Sign-in waits for the player's consent answer, so the launch order is always consent first.")]
        [SerializeField] private AdConsentPrompt _consentPrompt;
        [SerializeField] private UsernamePrompt _usernamePrompt;

        private async void Start()
        {
            try
            {
                await _consentPrompt.GetConsentAsync();

                // The scene may have reloaded while the consent screen was open.
                if (this == null)
                {
                    return;
                }

                AuthResult result = await PlayerSignIn.SignInAsync(interactive: false);
                if (result.Status == AuthStatus.InteractionRequired)
                {
                    Debug.Log("[AccountStartup] Silent sign-in failed; the player can sign in from Settings.");
                }

                if (this == null)
                {
                    return;
                }

                // Needs only the UGS account (anonymous is fine); returns at once if it isn't signed in.
                await _usernamePrompt.PromptIfNewAccountAsync();

                if (this == null)
                {
                    return;
                }

                // After the name popup, so a new name is already set when the friend lists load.
                await FriendsAccess.RefreshAtLaunchAsync();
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
    }
}
