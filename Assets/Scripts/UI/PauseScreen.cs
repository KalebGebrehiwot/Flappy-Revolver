using KalebGebrehiwot.UGUIExtension;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Pause menu. Set Allow Cancel Pop off: Back must not close it without resuming the game.
    /// The Continue button keeps its scene OnClick wiring (EventManager.ResumeGame).
    /// </summary>
    public sealed class PauseScreen : UIScreen
    {
    }
}
