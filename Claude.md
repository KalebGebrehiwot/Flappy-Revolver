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
3. **Explain Editor Steps:** Since you cannot interact with the Unity Editor directly, **always** end your response with a clear checklist of any manual Inspector/Editor steps I need to perform (e.g., attaching scripts, assigning prefabs, creating ScriptableObject assets).
4. **Instructions to Plan First:** I may, for some Roadmap milestones, instruct you to help with planning first if instructions aren't layed out clearly. 
5. **No Git Writes:** Never commit, push, branch, stash or tag. I do all git operations myself. Reading git (`status`, `diff`, `log`) is fine.
6. **Platform Priority:** Android first. iOS is planned for later: don't spend effort on it now, but don't write Android-only code where a cross-platform API exists.

---

## Critical Unity Guardrails (DO NOT VIOLATE)

- **NEVER edit `.meta` files.** Do not create, delete, or modify `.meta` files. If a script needs to be moved or deleted, tell me to do it inside the Unity Editor so GUIDs remain intact.
- **NEVER edit `.unity` (Scene) or `.prefab` YAML files directly** unless I explicitly ask you to inspect or patch them.
- **Protect Serialized Data:** Never rename a `public` or `[SerializeField]` field without adding `[UnityEngine.Serialization.FormerlySerializedAs("oldFieldName")]`. Renaming serialized fields without this attribute wipes data configured in Unity Prefabs and Scenes.
- **Do not touch third-party assets or packages:** Never modify files inside `Assets/Plugins/`, `Assets/GooglePlayGames/`, `Assets/LevelPlay/`, `Assets/ExternalDependencyManager/`, `Assets/UnityCipher/`, `Assets/TextMesh Pro/`, `Packages/`, or `ProjectSettings/` without explicit permission.
  - **Exception:** `Packages/manifest.json` may be edited to add or update the package entries a roadmap milestone calls for. Say which lines changed in your response.
  - Never edit anything under `Library/PackageCache/` (the Unity packages live there). Read it freely for API reference.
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
- **Async:** MobileCore and UGUI_Extension return `Task`s. Use `async void` only at an event boundary (a button handler or a Unity message), wrap it in `try/catch` that logs, and after each `await` check `this == null` before touching the object, since the scene may have reloaded.
- **Rewards:** grant a rewarded-ad reward only when the result is `AdResult.Completed`.
- **UI:** new and migrated UI uses UGUI_Extension (`UIScreen`, `UIButton`, `UIElementAnimation`), not DOTween or `UIAnimator`.
- **Input:** Input System actions. Never `UnityEngine.Input` in new code.
- **Events:** gameplay events keep going through `EventManager` (add new events there in its existing style) until the roadmap replaces it.
- **Spawning:** pool frequently spawned objects with `UnityEngine.Pool.ObjectPool<T>`.
- **Saving:** new `PlayerPrefs` keys go in one `const string` per key in a static class, not as string literals.

---

## Mobile Performance & IL2CPP Rules

Because this is a mobile project running on IL2CPP, all generated code must adhere to these constraints:

- **Zero Allocations in Hot Paths:** Never allocate memory in `Update()`, `FixedUpdate()`, or `LateUpdate()`.
  - Avoid LINQ (`System.Linq`) in gameplay loops.
  - Cache `WaitForSeconds` instances or use timers instead of `new WaitForSeconds()` in loops.
  - Cache component references (`GetComponent`, `Camera.main`) in `Awake()` or `Start()`.
  - Use Object Pooling for frequently spawned objects (projectiles, VFX, enemies, UI items).
- **IL2CPP / AOT Safety:** Avoid heavy C# Reflection or dynamic code generation (`System.Reflection.Emit`). Keep serialization AOT-friendly.
- **Mobile UI & Safe Area:** Keep touch targets appropriately sized and respect screen safe areas/notches when building UI logic.
- **Null Checks:** Remember that Unity overrides `==` for `UnityEngine.Object`. Avoid C# null-conditional (`?.`) and null-coalescing (`??`) operators on `MonoBehaviour` or `Component` references, as they bypass Unity's destroyed-object check.

---


## Build, Verification & Testing

Check that the project compiles after every code change. Don't ask me to paste Console errors.

- **Editor:** `C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe`
- **Is the Editor open on this project?** It is if `Temp/UnityLockfile` exists and a `Unity.exe` process has `-projectpath` pointing here. Batch mode can't run while it is open.
- **Compile check (Editor closed):**
  ```
  "C:/Program Files/Unity/Hub/Editor/6000.6.11f1/Editor/Unity.exe" -batchmode -nographics -quit -projectPath "C:/Users/Kaleb Dev Env/Desktop/Flappy-Revolver" -logFile <scratchpad>/unity-batch.log
  ```
  Then search the log for `error CS` and `Compilation failed`. Exit code 0 means the import and compile succeeded. Expect 1–3 minutes, longer when packages change.
- **Edit Mode tests (Editor closed):** the same command with `-runTests -testPlatform EditMode -testResults <scratchpad>/results.xml` and **without** `-quit`.
- **If the Editor is open:** ask me to switch to the Editor so it recompiles, then read the compile errors from **`Logs/Editor.log` in the project**. Unity 6.6 writes there, not to `%LOCALAPPDATA%`. Search for `error CS` and for `Tundra build failed` / `Tundra build success`, and look only at the last build.
- **Text encoding:** some legacy scripts are Windows-1252, not UTF-8. Never delete a script in order to rewrite it, because the open Editor may delete its `.meta` too. Overwrite it in place.
- **Manual checks** that can't be automated go in the Editor checklist at the end of the response: Play Mode behaviour, device builds, ads in test mode.

---
