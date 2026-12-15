using System;
using System.Threading.Tasks;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Accounts;
using KalebGebrehiwot.MobileCore.Auth;
using UnityEngine;

namespace FlappyRevolver.Accounts
{
    /// <summary>
    /// Signs the player in: platform sign-in (Play Games on Android, the mock in the Editor), then the
    /// UGS player account. The account is linked to the platform account, or anonymous if platform
    /// sign-in failed; MobileCore links an anonymous account once the platform signs in later.
    /// </summary>
    public static class PlayerSignIn
    {
        /// <summary>
        /// Runs both sign-in steps and returns the platform result: <see cref="AuthStatus.InteractionRequired"/>
        /// means silent sign-in failed and the player has to use the sign-in button. Never throws.
        /// </summary>
        /// <param name="interactive">False at launch (no UI); true from a sign-in button (may show platform UI).</param>
        public static async Task<AuthResult> SignInAsync(bool interactive)
        {
            AuthResult platform = AuthResult.Fail(AuthStatus.Unavailable, "No IAuthService is registered.");

            try
            {
                if (Services.TryGet(out IAuthService auth))
                {
                    platform = auth.IsSignedIn
                        ? AuthResult.Success(auth.CurrentPlayer)
                        : await auth.SignInAsync(interactive);
                }

                if (!platform.IsSuccess && platform.Status != AuthStatus.InteractionRequired)
                {
                    Debug.LogWarning($"[PlayerSignIn] Platform sign-in: {platform}");
                }

                // Safe to call repeatedly: links to the platform account if it just signed in.
                if (Services.TryGet(out IPlayerAccountService account))
                {
                    AuthResult backend = await account.SignInAsync();
                    if (!backend.IsSuccess)
                    {
                        Debug.LogWarning($"[PlayerSignIn] Account sign-in: {backend}");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (!platform.IsSuccess)
                {
                    platform = AuthResult.Fail(AuthStatus.Failed, e.Message);
                }
            }

            return platform;
        }
    }
}
