# v2.1.x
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
    - Friends List Page: See a list of friends. Each entry of a friend displays their name and has a remove friend button at the right end.
    - Inbox Screen: This is where friend invites are listed. Each listing has the player name displayed and has an accept and reject button.
- I would also like to add a Username handle at the top middle of the main menu  along with the high score display. The player's Username without the #.... suffix in bigger text. There should also be an edit button next to the username. Then in a smaller subtext underneath the user's full name with the suffix: with the prefex "Tag:...". Clicking the tag copies the players full name to the clipboard.
- **Done when:** Authenticated players are able to invite, accept, reject friendships.
### v2.1.4 - Leaderboard.
- Unity Leaderboards through MobileCore (`IPlayerAccountService` + `ILeaderboardService`), with the UI built in UGUI_Extension.
- There are remenants of the legacy leaderboard that relied on Playfabs. Please remove all of those to be replaced with the new system.
- New Screen: 
    - Leaderboard Screen: Accessible throught the main menu. The screen has two tabs named Global and Friends. As their name suggests the Global displays the global leaderboard and the Friends tab shows the leaderboard among friends. 
** Done when: ** The final score is submitted on game over and a leaderboard screen shows the top scores and the player's rank besides their usernames(without the suffix #....).
# v2.2.x - (current)
### v2.2.0 - Minor UI polish.
- I will do some UI polish and wire up the third party services.
- Play test with friends.
**Done.**
### v2.2.1 - User data deletion button.
- Implement a delete data button in the settings screen. 
- Users should get a warning/confirmation page after clicking the button. Confirming will lead to the user data deletion flow.
- Claude: Reading through the integration guide implement this button and I will check it on a build.
**Done when:** Users have an in-app option to delete their data. 
### v2.2.2 - Attempt at fixing known bugs + fix wrong icon sizing.
- Known Bugs:
    - GPGS sign-in doesn't work. Fixed! Cloud Credentials weren't published.
    - UGS services aren't working. Failed project link with project ID seems to cause all other UGS services to fail including Levelplay ads. Attempted fix: Making sure the project is linked to a project ID as I build the aab file.
    - Icons look weird on android devices due to adaptive icons not being set right. Fixed! assigned the correct png files to each slot.
- **Done when:** Issues are all addressed. Test Build is released (Done)
### v2.2.3 - Update the MobileCore and UGUI_Extension packages.
-**Done!**
### v2.3.0 - Volume adjuster in pause menu and updated screenshots for the playstore front page.
- Implement a master volume slider in the pause menu.
- Have the player's volume level of choice be saved locally in playerprefs so they don't have to adjust it everytime.
- **Done when:** v2.2.4 has a functioning volume slider and is sent for review.
