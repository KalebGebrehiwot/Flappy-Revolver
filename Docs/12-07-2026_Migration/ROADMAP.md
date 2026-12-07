# version 2.0.0 (current)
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
- ** Done when: ** UI screens, buttons and animations are handled through the UGUI_Extension package (`UINavigationManager`, `UIScreen`, `UIButton`, `UIElementAnimation`), `UIAnimator` no longer drives UI, and ads never initialize before the player has answered the consent screen.

## version 2.0.3 - Move to the Input System.
- Replace all `UnityEngine.Input` calls (`GameManager`, `PlayerControlls`, `CameraFollow`, `Parallax`) with Input System actions.
- ** Done when: ** No `UnityEngine.Input` usage remains and Active Input Handling is set to **Input System Package (New)** only.

## version 2.0.4 - Move to URP. (Done by the developer on 2026-12-07, ahead of order.)
- Done by the developer in the Editor with the Render Pipeline Converter (Window > Rendering > Render Pipeline Converter): it creates the pipeline assets and converts materials. Claude then reviews the result and fixes any scripts that break.
- ** Done when: ** The project relies on URP and all the warnings about Built in Render pipeline being deprecated are gone.

## version 2.0.5 - Leaderboard (proposed).
- Unity Leaderboards through MobileCore (`IPlayerAccountService` + `ILeaderboardService`), with the UI built in UGUI_Extension.
- ** Done when: ** The final score is submitted on game over and a leaderboard screen shows the top scores and the player's rank.
