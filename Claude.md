# Project Overview

- **Project Name:** Flappy-Revolver
- **Genre / Core Loop:** Arcade, Endless mobile game.
- **Unity Version:** Unity 6
- **Unity Editor:** 6000.6.11f1
- **Render Pipeline:** URP 17.6 (switched by the developer on 2026-12-07).
- **Target Platform:** Android (`com.KalebGebrehiwot.FlappyRevolver`), IL2CPP scripting backend
- **Docs:** design in `docs/ARCHITECTURE.md` (start there), roadmap and current objectives in `docs/ROADMAP.md`. `docs/12-07-2026_Migration/` is the archived v2.0.x migration plan.
---

## Transition Context (Manual → AI-Assisted)

This project was originally built entirely by hand. As we transition to AI-assisted development, follow these rules strictly:

1. **No Opportunistic Refactors:** Do not refactor, reformat, or "clean up" existing legacy scripts that are outside the scope of the current task.
2. **Match Existing Patterns First:** Before introducing a new architecture pattern, check how existing systems handle it and stay consistent unless explicitly asked to modernize.
3. **No Git Writes:** Never commit, push, branch, stash or tag, even when a hand-off proposes a commit. I do all git operations myself. Reading git (`status`, `diff`, `log`) is fine.
4. **Platform Priority:** Android first. iOS is planned for later: don't spend effort on it now, but don't write Android-only code where a cross-platform API exists.

---

## Project-specific guardrails

The general Unity rules (`.meta` files, scene/prefab YAML, `FormerlySerializedAs`, third-party folders, `ProjectSettings/`) are in the global rules. On top of those:
- `Assets/UnityCipher/` is third-party too: don't modify it.
- **Exception:** `Packages/manifest.json` may be edited to add or update the package entries a roadmap milestone calls for. Say which lines changed in your response.
- `Library/PackageCache/` (the Unity packages) may be read for API reference, but never edited.
  - MobileCore and UGUI_Extension are local `file:` packages (see `docs/ARCHITECTURE.md`, Packages). Read their sources and `Documentation~/` guides freely, but don't edit them from a Flappy-Revolver task: changes go through those packages' own repos and roadmaps.

---

## Architecture

Project layout, scene singletons, game loop, events, UI, ads and consent, persistence and packages are
described in `docs/ARCHITECTURE.md`. Read it before changing a system, and update it when a change makes
it wrong.

Packages, referenced by local `file:` path in `Packages/manifest.json`:
- **MobileCore** (`com.kalebgebrehiwot.mobilecore`): `../Unity/Unity_Mobile_Core/Packages/com.kalebgebrehiwot.mobilecore` (relative to the project root). Guides: `Documentation~/API_Guide.md`, `Documentation~/Integration_Guide.md`.
- **UGUI_Extension** (`com.kalebgebrehiwot.ugui_extension`): `../Unity/Unity_UGUI_Extension/Packages/com.kalebgebrehiwot.ugui_extension`. Guide: `Documentation~/API_Guide.md`.
- Read the API guides before using either package.

---

## Code Conventions for New and Migrated Code

Legacy scripts stay as they are until a task migrates them. When code is written or migrated, use these rules so every session ends up with the same style:

- **Namespaces:** `FlappyRevolver` plus the feature, e.g. `FlappyRevolver.Ads` or `FlappyRevolver.UI`. **Exception:** existing MonoBehaviours keep their global namespace, class name and public method names even when migrated, because scene UnityEvents (button OnClick and so on) store them by name and would silently break.
- **Folders:** new scripts go in feature subfolders under `Assets/Scripts/` (e.g. `Assets/Scripts/UI/`). No assembly definition for game code yet: an asmdef couldn't reference the legacy classes in `Assembly-CSharp`. Add one once the legacy code is migrated.
- **Fields:** `[SerializeField] private` with `_camelCase` names (the same style as the KalebGebrehiwot packages). No public fields; expose read-only properties when needed.
- **Classes:** `sealed` by default.
- **Platform services:** only through `Services.Get<IAdService>()` and the other MobileCore interfaces. Game code never references an SDK (`LevelPlay`, `IronSource`, `PlayGamesPlatform`, `LeaderboardsService`, `AuthenticationService`).
- **Async:** MobileCore and UGUI_Extension return `Task`s; follow the global async rules (the scene may reload during any `await`).
- **Rewards:** grant a rewarded-ad reward only when the result is `AdResult.Completed`.
- **UI:** new and migrated UI uses UGUI_Extension (`UIScreen`, `UIButton`, `UIElementAnimation`), not DOTween or `UIAnimator`.
- **Input:** Input System actions. Never `UnityEngine.Input` in new code.
- **Events:** gameplay events keep going through `EventManager` (add new events there in its existing style) until the roadmap replaces it.
- **Spawning:** pool frequently spawned objects with `UnityEngine.Pool.ObjectPool<T>`.
- **Saving:** new `PlayerPrefs` keys go in one `const string` per key in a static class, not as string literals.

---

## Mobile and IL2CPP (in addition to the global mobile rules)

- Cache `WaitForSeconds` instances (and `Camera.main`) instead of creating or looking them up in loops.
- Keep touch targets appropriately sized and respect screen safe areas/notches in UI logic.
- Unity overrides `==` for `UnityEngine.Object`. Don't use `?.` or `??` on `MonoBehaviour` or `Component` references: they bypass Unity's destroyed-object check.

---

## Build, Verification & Testing

Use the global compile-check script. Don't ask me to paste Console errors. Project-specific notes:

- Unity Editor: `C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe`. The project has no EditMode tests yet.
- Expect 1–3 minutes, longer when packages change.
- **If the Editor is open** and a new file needs Unity to regenerate the project files: ask me to switch to the Editor so it recompiles, then read **`Logs/Editor.log` in the project** (Unity 6.6 writes there, not to `%LOCALAPPDATA%`). Search for `error CS` and for `Tundra build failed` / `Tundra build success`, and look only at the last build.
- **Text encoding:** some legacy scripts are Windows-1252, not UTF-8. Never delete a script in order to rewrite it, because the open Editor may delete its `.meta` too. Overwrite it in place.

---
