using KalebGebrehiwot.MobileCore.Accounts;
using KalebGebrehiwot.MobileCore.Friends;
using UnityEngine;

namespace FlappyRevolver.Friends
{
    /// <summary>Player-facing text shared by the friends screens.</summary>
    public static class FriendsText
    {
        public const string UnknownPlayer = "Unknown player";
        public const string FailedText = "Something went wrong. Try again later.";

        /// <summary>The name without its #1234 suffix (friends list).</summary>
        public static string ShortName(FriendEntry entry)
        {
            string name = PlayerNames.WithoutSuffix(entry.PlayerName);
            return string.IsNullOrEmpty(name) ? UnknownPlayer : name;
        }

        /// <summary>The full tag, Name#1234 (inbox and pending lists, where the player may not know the sender yet).</summary>
        public static string FullName(FriendEntry entry)
        {
            return string.IsNullOrEmpty(entry.PlayerName) ? UnknownPlayer : entry.PlayerName;
        }

        /// <summary>
        /// The error to show for a failed call. <see cref="FriendStatus.Failed"/> carries a technical backend message,
        /// so it is logged and replaced with a generic one.
        /// </summary>
        public static string ErrorFor(FriendResult result)
        {
            if (result.Status == FriendStatus.Failed || string.IsNullOrEmpty(result.Error))
            {
                Debug.LogWarning("[Friends] " + result);
                return FailedText;
            }

            return result.Error;
        }
    }
}
