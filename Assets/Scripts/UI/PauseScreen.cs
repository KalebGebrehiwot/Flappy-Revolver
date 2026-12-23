using FlappyRevolver.Audio;
using KalebGebrehiwot.UGUIExtension;
using UnityEngine;
using UnityEngine.UI;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Pause menu. Set Allow Cancel Pop off: Back must not close it without resuming the game.
    /// The Continue button keeps its scene OnClick wiring (EventManager.ResumeGame).
    /// The volume slider applies the master volume while it is dragged; it is saved when the screen closes or
    /// the app goes to the background.
    /// </summary>
    public sealed class PauseScreen : UIScreen
    {
        [SerializeField] private Slider _volumeSlider;

        private void OnEnable()
        {
            _volumeSlider.SetValueWithoutNotify(MasterVolume.Value);
            _volumeSlider.onValueChanged.AddListener(MasterVolume.Set);
        }

        private void OnDisable()
        {
            _volumeSlider.onValueChanged.RemoveListener(MasterVolume.Set);
            MasterVolume.Save();
        }

        // Android can kill a backgrounded app without disabling its objects first.
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                MasterVolume.Save();
            }
        }
    }
}
