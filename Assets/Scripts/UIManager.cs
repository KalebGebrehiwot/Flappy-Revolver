using FlappyRevolver.UI;
using KalebGebrehiwot.UGUIExtension;
using UnityEngine;

/// <summary>
/// Routes EventManager game events to UGUI_Extension screen pushes and pops. The screens fill their own UI.
/// Stays in the global namespace and keeps its public method names: scene buttons call MenuUI and
/// LeaderBoardUI through UnityEvents, and PlayerControlls / ReloadPickUp call UpdateBulletUI.
/// </summary>
public sealed class UIManager : MonoBehaviour
{
    public static UIManager instance;

    [SerializeField] private UINavigationManager _navigation;

    [Header("Layers")]
    [SerializeField] private UILayer _screensLayer;
    [SerializeField] private UILayer _hudLayer;

    [Header("Screens")]
    [SerializeField] private HudScreen _hudScreen;
    [SerializeField] private PauseScreen _pauseScreen;
    [SerializeField] private GameOverScreen _gameOverScreen;
    [SerializeField] private LeaderboardScreen _leaderboardScreen;
    [SerializeField] private ReserveAmmoScreen _reserveAmmoScreen;

    private void Awake()
    {
        instance = this;
    }

    public void UpdateBulletUI()
    {
        _hudScreen.RefreshAmmo();
        _reserveAmmoScreen.RefreshAmmo();
    }

    /// <summary>Back to the main menu (the root of the main layer).</summary>
    public void MenuUI()
    {
        _ = _navigation.PopToRoot(_screensLayer);
    }

    public void LeaderBoardUI()
    {
        if (!_leaderboardScreen.IsOnStack)
        {
            _ = _navigation.Push<LeaderboardScreen>();
        }
    }

    private void PlayUI()
    {
        // After a revive the HUD is still on the stack below Game Over, and the next tap starts the game again.
        if (!_hudScreen.IsOnStack)
        {
            _ = _navigation.Push<HudScreen>();
        }
    }

    private void PauseUI()
    {
        if (!_pauseScreen.IsOnStack)
        {
            _ = _navigation.Push<PauseScreen>();
        }
        HideReserveAmmo();
    }

    private void ResumeUI()
    {
        PopIfTop(_pauseScreen);
        ShowReserveAmmo();
    }

    private void GameOverUI()
    {
        if (!_gameOverScreen.IsOnStack)
        {
            _ = _navigation.Push<GameOverScreen>();
        }
        HideReserveAmmo();
    }

    private void ReviveUI()
    {
        PopIfTop(_gameOverScreen);
        ShowReserveAmmo();
    }

    private void PopIfTop(UIScreen screen)
    {
        if (_screensLayer.TopScreen == screen)
        {
            _ = _navigation.Pop(_screensLayer);
        }
    }

    private void ShowReserveAmmo()
    {
        if (!_reserveAmmoScreen.IsOnStack)
        {
            _ = _navigation.Push<ReserveAmmoScreen>();
        }
    }

    private void HideReserveAmmo()
    {
        if (_hudLayer.TopScreen == _reserveAmmoScreen)
        {
            _ = _navigation.Pop(_hudLayer);
        }
    }

    private void OnEnable()
    {
        EventManager._EventManInstance.OnGameOver += GameOverUI;
        EventManager._EventManInstance.OnGameStart += PlayUI;
        EventManager._EventManInstance.OnGamePause += PauseUI;
        EventManager._EventManInstance.OnGameResume += ResumeUI;
        EventManager._EventManInstance.OnRevive += ReviveUI;
        EventManager._EventManInstance.OnLeaderBoardOpen += LeaderBoardUI;
    }

    private void OnDisable()
    {
        EventManager._EventManInstance.OnGameOver -= GameOverUI;
        EventManager._EventManInstance.OnGameStart -= PlayUI;
        EventManager._EventManInstance.OnGamePause -= PauseUI;
        EventManager._EventManInstance.OnGameResume -= ResumeUI;
        EventManager._EventManInstance.OnRevive -= ReviveUI;
        EventManager._EventManInstance.OnLeaderBoardOpen -= LeaderBoardUI;
    }
}
