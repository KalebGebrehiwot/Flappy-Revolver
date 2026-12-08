# version 2.0.x
Order changed on 2026-12-07: the packages come first, because the legacy `AdsManager` (old `IronSource.Agent` API, removed in LevelPlay 9) stops the project from compiling, and that blocks the URP move.

## version 2.0.1 - Import+Implement com.KalebGebrehiwot.MobileCore. (Done 2026-12-07: ads go through `IAdService`; compiles.)
- Import from https://github.com/KalebGebrehiwot/Unity_Mobile_Template. Tagged: v0.2.1 (added to `Packages/manifest.json`).
- Follow the package's `docs/integration-guide.md` (section A). Ads first: rewrite the inside of `AdsManager` to call `Services.Get<IAdService>()` so the call sites keep working, and remove every `IronSource` reference.
- Create `Assets/Resources/MobileCore/LevelPlayAdSettings.asset` with the LevelPlay ad unit IDs.
- ** Done when: ** The project compiles, no legacy `IronSource` API remains, all ads go through `IAdService`, and the game runs on the MobileCore mocks in the Editor.

## version 2.0.2 - Import+Implement com.KalebGebrehiwot.UGUIExtension.
- Import from https://github.com/KalebGebrehiwot/UGUI_Extension. Tagged: 1.0.0 (added to `Packages/manifest.json`; it brings in `com.unity.inputsystem` 1.20.1).
- Active Input Handling is set to **Both** while legacy gameplay input still exists.
- Add an ad consent screen, built with UGUI_Extension. It is shown on first launch, before ads initialize, and its choice is saved so it isn't asked again. It feeds `IAdService.SetGdprConsent` / `SetCcpaDoNotSell` / `SetChildDirected`, and `AdsManager` waits for it before calling `InitializeAsync`. The player can reopen it from settings to change their choice.

### Plan (agreed 2026-12-07)
Decisions: screens own their UI (each panel gets a `UIScreen` subclass that fills its own texts); consent asks age first, then personalized ads; Claude patches `GameScene.unity` for the `Button` → `UIButton` swap and for moving the serialized references from `UIManager` to the screens (permission given for these two scene edits only).

**Hierarchy**
```
Navigation        UINavigationManager            (new GameObject)
├── HUD           UILayer  sort -100, Takes Focus off      (new Canvas)
│   └── ReserveAmmo   ReserveAmmoScreen  ← Initial (was BackupBulletHolster)
├── Canvas        UILayer  sort 0  (the existing Canvas, re-parented)
│   ├── MenuPanel        MenuScreen       ← Initial, root
│   ├── PlayPanel        HudScreen
│   ├── PausePanel       PauseScreen
│   ├── GameOverPanel    GameOverScreen
│   ├── LeaderBoardPanel LeaderboardScreen   (placeholder until 2.0.5)
│   └── SettingsPanel    SettingsScreen
└── Popups        UILayer  sort 100, Blocks Lower Layers on  (new Canvas)
    └── Consent   ConsentScreen : UIResultScreen<AdConsent>
EventSystem       InputSystemUIInputModule
```
Allow Cancel Pop is off on Menu, Hud, Pause, GameOver and Consent (Android Back must not change screens behind the game state), on for Settings and Leaderboard.

**Navigation (`UIManager` routes `EventManager` events)**

| Event | Canvas layer | HUD layer |
|---|---|---|
| Game start | Push Hud (if not on the stack) | – |
| Pause | Push Pause | Pop ReserveAmmo |
| Resume | Pop → Hud re-enters | Push ReserveAmmo |
| Game over | Push GameOver over Hud | Pop ReserveAmmo |
| Revive | Pop → Hud re-enters | Push ReserveAmmo |
| `LeaderBoardUI()` | Push Leaderboard | – |
| `MenuUI()` (Back button) | PopToRoot → Menu | – |

**Scripts**
- `Assets/Scripts/UI/` (`FlappyRevolver.UI`): `MenuScreen` (high score, tutorial text, Refill interactable, new Settings button), `HudScreen` (score/bonus without allocations, clip bullets), `ReserveAmmoScreen`, `PauseScreen`, `GameOverScreen` (results; Revive interactable if not revived and an ad is ready, replacing `RewardedAdButton`), `LeaderboardScreen`, `SettingsScreen` ("Ad privacy" + Back), `ConsentScreen`, `AdConsentPrompt` (`GetConsentAsync` returns the saved choice or shows the screen; `ChangeConsentAsync` for settings).
- `Assets/Scripts/Ads/` (`FlappyRevolver.Ads`): `AdConsent` (`IsChild`, `AllowsPersonalizedAds`; `ApplyTo(IAdService)` → `SetChildDirected(IsChild)`, `SetGdprConsent(!IsChild && AllowsPersonalizedAds)`, `SetCcpaDoNotSell(IsChild || !AllowsPersonalizedAds)`), `AdConsentStore`.
- `Assets/Scripts/Saving/PlayerPrefsKeys.cs`: `const string` per new key.
- `UIManager`: becomes the router (navigation, layer and screen references); keeps `instance`, `UpdateBulletUI` (forwards to Hud/ReserveAmmo), `MenuUI`, `LeaderBoardUI`. Its text/button fields move to the screens.
- `AdsManager`: `_consentPrompt` field; `InitializeAds` returns if already initialized, awaits consent, applies it, then calls `InitializeAsync`. New `ApplyConsent(AdConsent)` for settings (LevelPlay applies CCPA/COPPA changes fully on the next launch).
- `GameManager:97`, `PlayerControlls:38`: `IsPointerOverGameObject(touch.fingerId)` → `IsPointerOverGameObject()`. Legacy finger IDs don't match Input System touch IDs under `InputSystemUIInputModule`, so taps on UI would also shoot/start the game.
- `UIAnimator`, `RewardedAdButton`: unused; deleted by the developer in the Editor.

**Order**
1. Developer: hierarchy, layers, EventSystem module (Editor), then save the scene and close the Editor.
2. Claude: scripts, compile check.
3. Developer: add the screen components to the panels in the Editor, save, close.
4. Claude: patch `GameScene.unity` (`UIButton` swap + reference moves), then run a batch-mode check that lists every screen reference with its target path and flags null/missing ones.
5. Developer: record Entry/Exit animations, build the Consent and Settings contents, Play Mode checks (first launch shows Consent and the mock logs consent before init; second launch skips it; Settings reopens it; pause/game over/revive/restart work; UI taps don't shoot).

**Risk to check before release:** Google requires a certified TCF v2.2 CMP to serve AdMob in the EEA/UK. This custom screen covers LevelPlay's GDPR/CCPA/COPPA flags but not that requirement.

- ** Done when: ** UI screens, buttons and animations are handled through the UGUI_Extension package (`UINavigationManager`, `UIScreen`, `UIButton`, `UIElementAnimation`), `UIAnimator` no longer drives UI, and ads never initialize before the player has answered the consent screen.

## version 2.0.3 - Move to the Input System.
- Replace all `UnityEngine.Input` calls (`GameManager`, `PlayerControlls`, `CameraFollow`, `Parallax`) with Input System actions.
- ** Done when: ** No `UnityEngine.Input` usage remains and Active Input Handling is set to **Input System Package (New)** only.

## version 2.0.4 - Move to URP. (Done by the developer on 2026-12-07, ahead of order.)
- Done by the developer in the Editor with the Render Pipeline Converter (Window > Rendering > Render Pipeline Converter): it creates the pipeline assets and converts materials. Claude then reviews the result and fixes any scripts that break.
- ** Done when: ** The project relies on URP and all the warnings about Built in Render pipeline being deprecated are gone.

# Version 2.1.x (current)
## version 2.1.0 - Consent UI polish and release 
- I will manually update the UI sprites and animations to look better for the new screens. Also disable any Leaderboard or User Authenication buttons/screens until implementation in later updates.
** Done when: ** I've polished the UI and released v2.1.0 to the Google play store.

## version 2.1.1 - Setup GPGS and User Authentication. 
- I will add Google play games configuration details and claude will help in implementing authentication of user with Google play games and Unity UGS.
- ** Done when: ** Users authenticate upon initialization of the app and have the option to change sign in from the setting menu.
## version 2.1.2 - Leaderboard (proposed).
- Unity Leaderboards through MobileCore (`IPlayerAccountService` + `ILeaderboardService`), with the UI built in UGUI_Extension.
- ** Done when: ** The final score is submitted on game over and a leaderboard screen shows the top scores and the player's rank.
