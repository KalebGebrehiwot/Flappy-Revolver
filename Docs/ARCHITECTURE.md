# Architecture

Flappy Revolver is an endless 2D arcade game for Android (iOS later). The player is a revolver: each tap
fires a shot, and the recoil moves and spins the gun through gaps between pillars. The game was built by
hand, then migrated in v2.0.x to Unity 6, URP, the Input System and two of my packages
(MobileCore and UGUI_Extension). Legacy scripts and migrated scripts live side by side, so this document
says which is which.

## Project layout

```
Assets/
  Scripts/              Game code. No asmdef: everything compiles into Assembly-CSharp.
    (root)              Legacy scripts, global namespace (managers, player, world).
    Accounts/           FlappyRevolver.Accounts  PlayerSignIn, AccountStartup, AccountDeletion
    Ads/                FlappyRevolver.Ads       AdConsent, AdConsentStore
    Audio/              FlappyRevolver.Audio     MasterVolume
    Controls/           FlappyRevolver.Controls  GameplayControls (Input System actions)
    Friends/            FlappyRevolver.Friends   FriendsAccess, FriendsText
    Leaderboards/       FlappyRevolver.Leaderboards  LeaderboardIds, ScoreSubmission
    Saving/             FlappyRevolver.Saving    PlayerPrefsKeys
    UI/                 FlappyRevolver.UI        UIScreen subclasses, AdConsentPrompt, UsernamePrompt,
                                                 PlayerHandle, FriendRow, FriendRowList, LeaderboardRow,
                                                 DeleteDataScreen
    Editor/             FlappyRevolver.EditorTools  SceneReferenceCheck; Setup/ (scene setup scripts)
  Scenes/               GameScene.unity: the only scene, reloaded on restart.
  Prefabs/              Bullet, BonusTarget2, FlappyBird, Pillars_Demo_{Bottom,Upper,Double}, ReloadPickup;
                        UI/FriendRow (friends and inbox lists), UI/LeaderboardRow (leaderboard lists)
  Resources/            DOTweenSettings.asset, MobileCore/LevelPlayAdSettings.asset
  Sprite/ Audio/ Animations/ Other/ (fonts and TMP SDF assets)
  Third-party (do not modify): Plugins/ (DOTween, Android), GooglePlayGames/, LevelPlay/,
  ExternalDependencyManager/, UnityCipher/, TextMesh Pro/, Editor/ (LevelPlay resolver installer)
docs/                   ROADMAP.md, ARCHITECTURE.md; 12-07-2026_Migration/ is the v2.0.x archive.
CloudCode/MobileCore/   MobileCore's Cloud Code module (server side of account deletion), copied from the
                        package's CloudCode~ folder. Not compiled by Unity; built and deployed with dotnet
                        and the UGS CLI (see Account deletion).
```

## Scene singletons
Everything lives in `GameScene` and talks through scene singletons set in `Awake`. Restarting the game
reloads the scene (`SceneManager.LoadScene(0)`), which recreates all of them.

| Singleton | Access | Role |
|---|---|---|
| `GameManager` | `GameManager._GameManInstance` | Game state, score, revive, restart, interstitial cadence, frame rate (60, no vSync). |
| `EventManager` | `EventManager._EventManInstance` | C# `event Action` hub for gameplay events. |
| `UIManager` | `UIManager.instance` | Routes game events to UGUI_Extension screen pushes and pops. |
| `AdsManager` | `AdsManager.Instance` | Game-side wrapper over MobileCore `IAdService`; waits for ad consent. |
| `AudioManager` | `GameManager.audioMan` | Plays `Sound`s by name (`PlaySound("Gunshot")`). |

`UIManager` and `AdsManager` stay in the global namespace with their public method names because scene
UnityEvents (button OnClick, the rewarded-ad reward events) store them by name.

## Game state and loop
`GameManager.GameState`: `MenuState`, `PlayState`, `PauseState`, `GameOverState`.

- **Menu**: the player floats (gravity 0). A tap not over UI, or Space, raises `OnGameStart` and enters
  `PlayState`. `Player` restores gravity, enables `PlayerControlls` and fires the first shot.
- **Play**: `Time.timeScale = 1`. Hitting a `Ground` or `Pillar` collider disables the player and raises
  `OnGameOver`.
- **Pause**: `Time.timeScale = 0`. Resume runs a 3-second real-time countdown before returning to `PlayState`.
- **Game over**: final score is saved if it beats the high score, and `PlaysSinceAd` is incremented.
  The player can revive once (rewarded ad), which returns to `MenuState` at the same X position with full
  ammo and clears pillars within 4 units. Restart calls `GameManager.ReloadScene`.

**Score:** `score` is the player's rounded X position. Final score = `score / 4 + BonusScore`
(`BonusScore` comes from `OnBonusHit`, raised by `BonusTarget`).

## Events (`EventManager`)
`OnGameStart`, `OnShot(float)`, `OnReload(float)`, `OnBonusHit(int)`, `OnGameOver`, `OnGamePause`,
`OnGameResume`, `OnRevive`. Each is raised by a public method (`StartGameEvent`,
`ShotEvent`, ...), some of which scene buttons call. Subscribers add handlers in `OnEnable` and remove
them in `OnDisable`. New gameplay events go here in the same style until the roadmap replaces it.

## Player
- `PlayerControlls`: reads `GameplayControls` in `Update` during `PlayState`. A shot spawns a `Bullet`,
  shows the muzzle flash, sets velocity from recoil (clamped to ±5), spins the gun, plays a sound and raises
  `OnShot`. Ammo: a 6-round clip (`ammo`), then persistent back-up ammo (`BackUpAmmo` PlayerPref).
  An empty gun plays `EmptyClip`.
- `Player`: gravity by state, ignores collisions between layers 6 and 7, game over on collision.
- `ReloadPickUp` (child of some pillars) raises `OnReload` and refreshes the ammo UI. `Spawner` removes
  the pickup from about one pillar in five, never twice in a row.

## World
- `Spawner`: `Instantiate`s a random pillar prefab ahead of the player; the gap between spawns shrinks as
  the score rises (down to 6 units). 60% chance of a bonus target between pillars; occasionally a
  background `FlappyBird`.
- `HorizontalMovement` (driven by `OnShot`), `Parallax`, `CameraFollow`, `FollowTransformOnX`.
- Cleanup: `DestroyAfter`, `Bullet` (3 s or on hit), `BonusTarget`.
- Nothing is pooled yet. New spawning code should use `UnityEngine.Pool.ObjectPool<T>`.

## Input
Input System only (Active Input Handling = Input System Package). `FlappyRevolver.Controls.GameplayControls`
builds an `InputActionMap` in code: `Tap` (`<Pointer>/press`), `ShootKey` (Space) and `RefillAmmo` (R).
Each owner (`GameManager`, `PlayerControlls`) creates an instance, enables it in `OnEnable`, disables it in
`OnDisable` and disposes it in `OnDestroy`. Taps are polled in `Update` and ignored when
`EventSystem.current.IsPointerOverGameObject()` is true. `RefillAmmo` is a development cheat, read only when
`Debug.isDebugBuild` is true.

## UI (UGUI_Extension)
`UINavigationManager` with three `UILayer`s; the EventSystem uses `InputSystemUIInputModule`.

```
Navigation        UINavigationManager
├── HUD           UILayer  sort -100, Takes Focus off
│   └── BackupBulletHolster   ReserveAmmoScreen  (initial)
├── Canvas        UILayer  sort 0
│   ├── MenuPanel        MenuScreen         (initial, root)
│   ├── PlayPanel        HudScreen
│   ├── PausePanel       PauseScreen
│   ├── GameOverPanel    GameOverScreen
│   ├── LeaderBoardPanel LeaderboardScreen  (Global and Friends tabs)
│   ├── SettingsPanel    SettingsScreen
│   ├── FriendsPanel     FriendsScreen      (pushed by MenuScreen's Friends button)
│   └── InboxPanel       InboxScreen        (pushed by FriendsScreen)
└── Popups        UILayer  sort 100, Blocks Lower Layers on
    ├── Consent          ConsentScreen : UIResultScreen<AdConsent>
    ├── UsernamePopup    UsernameScreen : UIResultScreen<bool>  (Allow Cancel Pop on: Back = Skip/Cancel)
    ├── AddFriendPopup   AddFriendScreen
    ├── ConfirmPopup     ConfirmScreen : UIResultScreen<bool>   (yes/no, message as args)
    └── DeleteDataPopup  DeleteDataScreen                       (pushed by Settings' Delete my data button)
```

- Each screen fills its own UI. `UIManager` only decides what is pushed or popped:

  | Event | Canvas layer | HUD layer |
  |---|---|---|
  | Game start | Push Hud (if not on the stack) | – |
  | Pause | Push Pause | Pop ReserveAmmo |
  | Resume | Pop Pause | Push ReserveAmmo |
  | Game over | Push GameOver over Hud | Pop ReserveAmmo |
  | Revive | Pop GameOver | Push ReserveAmmo |
  | `LeaderBoardUI()` | Push Leaderboard | – |
  | `MenuUI()` (Back) | PopToRoot (Menu) | – |

- `UIManager.UpdateBulletUI()` forwards to `HudScreen` and `ReserveAmmoScreen`.
- Allow Cancel Pop (Android Back) is off on Menu, Hud, Pause, GameOver and Consent, so Back can't change
  screens behind the game state; it is on for Settings, Leaderboard, Friends, Inbox and the popups other than Consent.
  `DeleteDataScreen` turns it off while a deletion runs and after it succeeds (only OK, which reloads the scene, leaves).
- Buttons are `UIButton`; entry and exit animations are `UIElementAnimation` recorded tweens.
- **Volume (v2.2.4):** `PauseScreen`'s slider sets `MasterVolume`, which drives `AudioListener.volume`, so it scales
  every sound on top of its own `Sound.volume`. It applies while dragging, is saved when the screen closes or the app
  goes to the background, and is restored before the first scene loads.
- `ButtonExtraFeatures` is a legacy UI helper (not used in the scene). DOTween is still installed, but no script
  calls it anymore (`CameraFollow` and `Parallax` import it, with the calls commented out).

## Ads and consent
- All ads go through `Services.Get<IAdService>()` (MobileCore; LevelPlay on device, mocks in the Editor).
  LevelPlay app key and ad unit IDs are in `Resources/MobileCore/LevelPlayAdSettings.asset`.
- **Consent first:** `AdsManager.Start` awaits `AdConsentPrompt.GetConsentAsync()`, which returns the saved
  answer or pushes `ConsentScreen` (age first, then personalized ads) and saves it through `AdConsentStore`.
  `AdConsent.ApplyTo` sets `SetChildDirected`, `SetGdprConsent` and `SetCcpaDoNotSell`, then ads initialize.
  `SettingsScreen` reopens the screen through `ChangeConsentAsync`. Callers waiting at the same time
  (`AdsManager`, `AccountStartup`) share one request, so the screen opens once.
- **Rewarded:** `ShowRewardedAd(0)` = revive, `ShowRewardedAd(1)` = ammo refill. The reward UnityEvent
  fires only on `AdResult.Completed`.
- **Interstitial:** shown on restart once `PlaysSinceAd` > 10. `PlaysSinceAd` resets when an ad completes
  or is skipped.
- **Banner:** bottom, through `ShowBannerAd` / `DestroyBanner`.
- Open risk before release: Google requires a certified TCF v2.2 CMP to serve AdMob in the EEA/UK. The
  custom consent screen covers LevelPlay's GDPR/CCPA/COPPA flags but not that requirement.

## Accounts (sign-in)
- Two layers, both through MobileCore: platform sign-in (`IAuthService`: Play Games on Android, the mock in
  the Editor) and the UGS player account (`IPlayerAccountService`), which later features (usernames,
  friends, leaderboards) are stored against.
- `PlayerSignIn.SignInAsync(interactive)` runs both: platform first, then the account, which is linked to the
  platform account or anonymous if platform sign-in failed (MobileCore links it once the platform signs in
  later). It never throws and returns the platform result.
- **Launch:** `AccountStartup` (on the `Account` scene object) waits for the consent answer, then signs in
  silently. Failures are logged and the game carries on.
- **Settings:** the Account row shows "Signed in as <Play Games name>" with a hint to switch accounts in the
  Play Games app (Play Games has no sign-out or account switch API), or a "Sign in with Google Play Games"
  button that signs in interactively.
- **Username (v2.1.2):** after launch sign-in, `UsernamePrompt` (on the `Account` object) shows `UsernameScreen`
  once per UGS player ID, with Skip. The ID is saved after a save or a skip, so linking an anonymous account to
  Play Games (same ID) doesn't ask again; a new account (fresh install, other Play Games account) does.
  Settings has a "Change name" button that opens the same popup with Cancel. The popup saves through
  `IPlayerAccountService.SetPlayerNameAsync`, checks names as the player types (`PlayerNames.IsValid` plus the
  game's 16-character limit, `UsernameScreen.MaxNameLength`) and shows backend errors inline. UGS appends `#1234` to every name.
- **Under 13:** players who answered "under 13" on the consent screen can't pick a public name (COPPA): no popup
  and no Change name button (`UsernamePrompt.CanChooseName`). They keep the name UGS generates.
- **Menu handle (v2.1.3):** `PlayerHandle` (top of `MenuPanel`) shows the UGS name without its suffix, an Edit
  button (`UsernamePrompt.ChangeNameAsync`) and "Tag: Name#1234", which copies the full name
  (`GUIUtility.systemCopyBuffer`). Hidden until the UGS account is signed in; redraws on `SignedIn` and
  `PlayerNameChanged`. Under 13: name only.
- Device requirements: the `MOBILECORE_PLAYGAMES` define, the App ID and Web Client ID in
  **Window → Google Play Games → Setup**, the project linked to a Unity Cloud project, and Google Play Games
  added as a UGS identity provider. Without them sign-in reports `Unavailable` and the game still runs.

## Account deletion (v2.2.1)
Google Play and the App Store require in-app deletion of the account and its data. It goes through MobileCore's
`IAccountDeletionService` (MobileCore v0.5.1).
- **Button:** Settings → "Delete my data" (shown to every player, under 13 included) pushes `DeleteDataScreen`
  on the Popups layer: a warning (what is deleted, can't be undone, the Play Games profile isn't affected), then
  Delete or Cancel. While it runs, buttons are disabled and Back is ignored. On failure the account is kept and
  the popup offers Try again (the deletion continues where it failed); `result.ToString()` is logged.
- **What is deleted**, in order (MobileCore runs the steps):
  1. `"Friends"` (MobileCore, UGS Friends): every friend, request and block.
  2. `"ServerData"` (MobileCore `UGS.CloudCode` module): the player's scores on every live leaderboard, through
     the Cloud Code module in `CloudCode/MobileCore`. Archived leaderboard versions can't be changed per player.
  3. The UGS account, then sign-out with credentials cleared. If a step above fails, this doesn't run.
  4. `"LocalData"` (`AccountDeletion`, added at `BeforeSceneLoad`): PlayerPrefs `Highscore` (or the launch
     high-score sync would put it back on the leaderboard), `BackUpAmmo`, the three ad consent keys (so the age
     question is asked again) and `UsernamePromptedPlayerId`. `PlaysSinceAd` is kept: it only paces interstitials
     (planned to be replaced by a time interval). `MasterVolume` is kept: it is a device preference.
- **After:** "Your data was deleted" with OK, which reloads the scene with `SceneManager.LoadScene(0)` (not
  `GameManager.ReloadScene`, which may show an interstitial). The launch flow then runs as on a fresh install:
  consent, silent sign-in (Play Games stays signed in, so UGS creates a new, empty account linked to it),
  username popup.
- **Server setup** (needed on device; the Editor uses the mocks and has no `"ServerData"` step): a UGS service
  account with only the Leaderboards Admin role, its key in the Secret Manager as
  `MOBILECORE_SERVICE_ACCOUNT_KEY_ID` / `MOBILECORE_SERVICE_ACCOUNT_SECRET` (readable by Cloud Code), and the module
  deployed as `MobileCore` to every environment builds use. Until then a deletion on device fails at
  `"ServerData"` and keeps the account. Steps: MobileCore's Integration Guide, "Server-side cleanup with Cloud Code".
- **Requests from the website** (Google Play's web link) are handled by hand: MobileCore's Integration Guide,
  "Deleting a player by hand".

## Friends (v2.1.3)
- All through MobileCore `IFriendsService` (UGS Friends 1.4.2 on device, `MockFriendsService` in the Editor with
  Alex#1111, Sam#2222, Riley#4444 findable and a pending request from Jordan#3333). Players add each other by full
  tag (`Name#1234`).
- **Who:** `FriendsAccess.IsAllowed`: consent answered, not under 13 (COPPA), and the service exists. Players who
  aren't allowed see no Friends button, no tag line, and the lists are never loaded.
- **Launch:** `AccountStartup` calls `FriendsAccess.RefreshAtLaunchAsync()` after the username popup, so the inbox
  badge on the menu's Friends button has a count. `FriendsScreen` reloads on every entry (changes from other devices).
- **Screens:** `FriendsScreen` has two tabs, Friends (Remove, after `ConfirmScreen`) and Pending (requests the
  player sent; Cancel), plus Add friend (`AddFriendScreen` popup, stays open after a send) and Inbox (n).
  `InboxScreen` lists incoming requests with Accept and Reject (the sender isn't told). Every screen redraws on
  `IFriendsService.Changed` while it is active; one call runs at a time, with the rows disabled meanwhile.
- Rows: `FriendRowList` reuses `FriendRow` instances of `Prefabs/UI/FriendRow` between redraws (hidden, never
  destroyed). Friends show the name without its suffix; inbox and pending rows show the full tag.
- Errors: `FriendResult.Error` is shown as is, except `Failed` (technical; logged, shown as a generic message).
- Dashboard: Friends must be enabled in the UGS dashboard for the project.

## Leaderboard (v2.1.4)
- All through MobileCore `ILeaderboardService` (UGS Leaderboards on device, `MockLeaderboardService` in the Editor,
  seeded with Riley 900, Jordan 700, Alex 500 and Sam 250). One leaderboard: `LeaderboardIds.HighScores`
  (`high_scores`; dashboard: highest first, keep best).
- **Submitting:** `GameOverScreen` sends `finalScore` through `ScoreSubmission.SubmitAsync` on entry (every game over;
  0 is skipped) and then shows "Global rank #N", the rank of the player's best score. Failures are only logged.
  At launch, `AccountStartup` runs `ScoreSubmission.SyncHighScoreAsync` after the friends refresh: it submits the
  saved local high score if the leaderboard has no better one (scores from before v2.1.4, offline game overs).
- **Screen:** `LeaderboardScreen` (menu `LeaderBoardButton` -> `UIManager.LeaderBoardUI`) has two tabs. Global: the
  top 50 (`GetTopScoresAsync`). Friends: the player and their friends ranked among themselves
  (`GetFriendsScoresAsync`). The `PlayerRow` under the list shows the player's rank, name and score (Global:
  `GetPlayerScoreAsync`; Friends: their entry in that list) or "No score yet". Names drop the `#1234` suffix and the
  player's own row is highlighted. Reloads on every entry and tab change; a newer load discards older results.
- **Under 13:** they submit and see the Global tab under their UGS-generated name; the Friends tab is hidden
  (`FriendsAccess.IsAllowed`).
- The PlayFab-era leaderboard leftovers (`RowPrefab`, `EventManager.OnLeaderBoardOpen`, the placeholder text) were
  removed in v2.1.4. Scores are client-submitted with no server validation.

## Persistence (`PlayerPrefs`)

| Key | Written by | Notes |
|---|---|---|
| `Highscore` | `StoreOrLoadScore` | Encrypted with UnityCipher Rijndael, key `GameManager.encryptionKey`. |
| `BackUpAmmo` | `GameManager`, `PlayerControlls` | Starts at 6; refilled by the rewarded ad. |
| `PlaysSinceAd` | `GameManager`, `AdsManager` | Interstitial cadence. Kept on account deletion; to be replaced by a time interval. |
| `AdConsentAnswered`, `AdConsentIsChild`, `AdConsentPersonalizedAds` | `AdConsentStore` | Consent answer. |
| `UsernamePromptedPlayerId` | `UsernamePrompt` | UGS player ID last offered the username popup. |
| `MasterVolume` | `MasterVolume` | Float 0 to 1, default 1. Kept on account deletion. |

New keys go in `FlappyRevolver.Saving.PlayerPrefsKeys` (one `const string` each). Legacy scripts still
use string literals.

## Packages
- **MobileCore** (`com.kalebgebrehiwot.mobilecore`): `IAdService`, `IAuthService`, `IPlayerAccountService`,
  `ILeaderboardService`, `IFriendsService`, resolved through `KalebGebrehiwot.MobileCore.Services`. SDK
  modules register themselves when their SDK is installed; mocks are used in the Editor. Installed SDKs:
  LevelPlay 9.7.1, UGS Authentication 3.9.1, UGS Leaderboards 2.4.1, UGS Friends 1.4.2, UGS Cloud Code 2.10.4
  (3.x needs Unity 6000.7), Google Play Games (in `Assets/`).
- **UGUI_Extension** (`com.kalebgebrehiwot.ugui_extension`): `UINavigationManager`, `UILayer`, `UIScreen`,
  `UIResultScreen<T>`, `UIButton`, `UIElementAnimation`. Requires the Input System.
- Both are referenced in `Packages/manifest.json` by git URL and tag (MobileCore `#v0.6.0`, UGUI_Extension
  `#v1.1.0`); their repos are in `Desktop/Unity/` (`Unity_Mobile_Core`, `Unity_UGUI_Extension`). API guides are in
  each package's `Documentation~/`.

## Editor tools
`FlappyRevolver.EditorTools.SceneReferenceCheck` (Tools > Flappy Revolver > Check Scene References, or
`-executeMethod FlappyRevolver.EditorTools.SceneReferenceCheck.RunBatch`): lists the UI and ads
components' serialized references in `GameScene` and reports empty or missing ones.

Scene setup scripts (`Assets/Scripts/Editor/Setup/`, Tools > Flappy Revolver > Setup, `RunBatch` with an
optional `-dryRun`) do a milestone's scene wiring. They are idempotent and log every change:
- `AccountSetup` (v2.1.1): the `Account` object and the Settings Account row.
- `UsernameSetup` (v2.1.2): `UsernamePrompt`, the Username popup and the Change name button. When it creates
  the button it re-spaces the Settings column (background 500×660; rows at y 240, 140, 20, -100, -220).
- `FriendsSetup` (v2.1.3): the `FriendRow` prefab, the menu's `PlayerHandle` and Friends button (with inbox badge),
  `FriendsPanel`, `InboxPanel`, `AddFriendPopup` and `ConfirmPopup`, copied from existing UI as placeholders.

- `LeaderboardSetup` (v2.1.4): the `LeaderboardRow` prefab, the Leaderboard screen's tabs, list and `PlayerRow`,
  `GameOverPanel/RankText`, and the menu `LeaderBoardButton` (turned on, moved to (250, -100)). Also removed the
  legacy placeholder text and `Scripts/RowPrefab.cs`.

- `DeleteDataSetup` (v2.2.1): `Popups/DeleteDataPopup` (copied from the Username popup's parts) and Settings'
  `DeleteDataButton` (copied from `AdPrivacyButton`). When it creates the button it re-spaces the Settings column
  (background 500×780; rows at y 300, 200, 80, -40, -160, -280).

- `VolumeSetup` (v2.2.4): `PausePanel/VolumeSlider` and `VolumeLabel`, built from `Square`, `Circle` and the Paused text
  as placeholders.

`SceneReferenceCheck` also checks the prefabs screens instantiate (`Prefabs/UI/FriendRow`, `Prefabs/UI/LeaderboardRow`).

## Known legacy debt
Left as is until a roadmap item migrates it:
- Spawned objects use `Instantiate` / `Destroy` (no pooling).
- `GameManager` and `PlayerControlls` have public fields, string-literal PlayerPrefs keys and a few
  per-frame lookups and allocations (`GetComponent` in the resume countdown, `new WaitForSeconds` in the
  muzzle flash).
- `GameManager.Revive` uses `FindGameObjectsWithTag("Pillar")`.
