using FlappyRevolver.Saving;
using UnityEngine;

namespace FlappyRevolver.Audio
{
    /// <summary>
    /// The player's master volume (0 to 1), applied through <see cref="AudioListener.volume"/>, so it scales every
    /// sound on top of its own volume. Saved in PlayerPrefs and restored before the first scene loads.
    /// </summary>
    public static class MasterVolume
    {
        private const float DefaultVolume = 1f;

        public static float Value => AudioListener.volume;

        /// <summary>Applies the volume at once. Call <see cref="Save"/> when the player is done adjusting it.</summary>
        public static void Set(float volume)
        {
            AudioListener.volume = Mathf.Clamp01(volume);
        }

        /// <summary>Writes the current volume to disk.</summary>
        public static void Save()
        {
            PlayerPrefs.SetFloat(PlayerPrefsKeys.MasterVolume, Value);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Restore()
        {
            Set(PlayerPrefs.GetFloat(PlayerPrefsKeys.MasterVolume, DefaultVolume));
        }
    }
}
