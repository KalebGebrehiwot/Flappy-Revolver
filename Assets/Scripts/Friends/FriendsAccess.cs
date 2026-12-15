using System.Threading.Tasks;
using FlappyRevolver.UI;
using KalebGebrehiwot.MobileCore;
using KalebGebrehiwot.MobileCore.Friends;
using UnityEngine;

namespace FlappyRevolver.Friends
{
    /// <summary>
    /// Who may use the friends system, and the launch refresh that loads the lists (and the inbox count).
    /// Players under 13 (consent answer) get no friends features at all: no menu button, no tag, no refresh.
    /// </summary>
    public static class FriendsAccess
    {
        /// <summary>
        /// True when the friends service exists and the player may use it: the consent screen was answered
        /// and the player is not under 13 (the same rule as choosing a public name).
        /// </summary>
        public static bool IsAllowed => UsernamePrompt.CanChooseName && Services.TryGet(out IFriendsService _);

        /// <summary>
        /// Loads the friend lists once after launch sign-in, so the inbox count is known before the
        /// Friends screen is first opened. Never throws; failures are logged and the screens retry on open.
        /// </summary>
        public static async Task RefreshAtLaunchAsync()
        {
            if (!IsAllowed || !Services.TryGet(out IFriendsService friends))
            {
                return;
            }

            FriendResult result = await friends.RefreshAsync();
            if (!result.IsSuccess)
            {
                Debug.Log("[FriendsAccess] Couldn't load friends at launch: " + result);
            }
        }
    }
}
