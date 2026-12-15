using System.Threading.Tasks;
using FlappyRevolver.Ads;
using FlappyRevolver.Saving;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Accounts;
using KalebGebrehiwot.UGUIExtension;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Opens the <see cref="UsernameScreen"/>: once per UGS account after the first sign-in, and from Settings.
    /// Players who said they are under 13 on the consent screen can't pick a public name (COPPA): they keep
    /// the name UGS generates and never see the popup.
    /// </summary>
    public sealed class UsernamePrompt : MonoBehaviour
    {
        [SerializeField] private UINavigationManager _navigation;

        /// <summary>
        /// False for players under 13, and before the consent screen has been answered.
        /// </summary>
        public static bool CanChooseName => AdConsentStore.TryLoad(out AdConsent consent) && !consent.IsChild;

        /// <summary>
        /// Shows the popup (with Skip) if this UGS account hasn't been offered it yet. Call after account sign-in.
        /// An answer (saved or skipped) is remembered per player ID, so linking an anonymous account to
        /// Play Games (same ID) doesn't ask again, while a different account does.
        /// </summary>
        public async Task PromptIfNewAccountAsync()
        {
            if (!CanChooseName || !Services.TryGet(out IPlayerAccountService account) || !account.IsSignedIn
                || account.CurrentPlayer == null)
            {
                return;
            }

            string playerId = account.CurrentPlayer.PlayerId;
            if (string.IsNullOrEmpty(playerId)
                || PlayerPrefs.GetString(PlayerPrefsKeys.UsernamePromptedPlayerId, string.Empty) == playerId)
            {
                return;
            }

            await _navigation.PushForResult<UsernameScreen, UsernameScreenMode, bool>(UsernameScreenMode.FirstLaunch);

            // Not remembered if the scene unloaded while the popup was open: it is offered again next launch.
            if (this == null)
            {
                return;
            }

            PlayerPrefs.SetString(PlayerPrefsKeys.UsernamePromptedPlayerId, playerId);
            PlayerPrefs.Save();
        }

        /// <summary>Opens the popup from Settings (with Cancel). Returns true if a new name was saved.</summary>
        public async Task<bool> ChangeNameAsync()
        {
            if (!CanChooseName)
            {
                return false;
            }

            UIResult<bool> result =
                await _navigation.PushForResult<UsernameScreen, UsernameScreenMode, bool>(UsernameScreenMode.Change);
            return !result.Cancelled && result.Value;
        }
    }
}
