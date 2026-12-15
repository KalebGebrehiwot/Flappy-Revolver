# v2.1.x (current)
v2.0.x (Unity 6, MobileCore, UGUI_Extension, Input System, URP) is done; its roadmap and plans are archived in `12-07-2026_Migration/`.

### v2.1.0 - Consent UI polish and release
- I will manually update the UI sprites and animations to look better for the new screens. Also disable any Leaderboard or User Authentication buttons/screens until implementation in later updates.
** Done when: ** I've polished the UI and released v2.1.0 to the Google Play Store.

### v2.1.1 - Setup GPGS and User Authentication.
- I will add Google Play Games configuration details and Claude will help in implementing authentication of users with Google Play Games and Unity UGS.
** Done when: ** Users authenticate upon initialization of the app and have the option to change sign in from the settings menu.

### v2.1.2 - Custom Username.
- We will create an Edit Username popup.
- When a player first Authenticates, after they have gone through the consent prompts, they are presented with the Edit Username popup which utilizes the Mobile_Core package to set their UGS username. 
- The Edit Username will also be accessible throught the settings page after.
- **Done when:** Players are prompted to enter their usernames on their first authenication and are able to change their names later.

### v2.1.3 - Friends System.
- Using the API provided by Mobile_Core we will implement a friends system.
- New Screens: 
    - Add a friend page: Players send an invite to their friends by entering their "tag"(Their full UGS username: username#......).
- **Done when:** Authenticated players are able to invite, accept, reject friendships.
### v2.1.4 - Leaderboard.
- Unity Leaderboards through MobileCore (`IPlayerAccountService` + `ILeaderboardService`), with the UI built in UGUI_Extension.
** Done when: ** The final score is submitted on game over and a leaderboard screen shows the top scores and the player's rank.