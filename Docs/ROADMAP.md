# v2.1.x (current)
v2.0.x (Unity 6, MobileCore, UGUI_Extension, Input System, URP) is done; its roadmap and plans are archived in `12-07-2026_Migration/`.

### v2.1.0 - Consent UI polish and release
- I will manually update the UI sprites and animations to look better for the new screens. Also disable any Leaderboard or User Authentication buttons/screens until implementation in later updates.
** Done when: ** I've polished the UI and released v2.1.0 to the Google Play Store.

### v2.1.1 - Setup GPGS and User Authentication.
- I will add Google Play Games configuration details and Claude will help in implementing authentication of users with Google Play Games and Unity UGS.
** Done when: ** Users authenticate upon initialization of the app and have the option to change sign in from the settings menu.

### v2.1.2 - Leaderboard (proposed).
- Unity Leaderboards through MobileCore (`IPlayerAccountService` + `ILeaderboardService`), with the UI built in UGUI_Extension.
** Done when: ** The final score is submitted on game over and a leaderboard screen shows the top scores and the player's rank.
