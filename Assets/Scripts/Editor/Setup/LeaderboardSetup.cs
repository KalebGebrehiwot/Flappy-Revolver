using System;
using System.Text;
using FlappyRevolver.UI;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FlappyRevolver.EditorTools
{
    /// <summary>
    /// v2.1.4 wiring: the LeaderboardRow prefab, the Leaderboard screen's contents (tabs, list, the player's row),
    /// the Game Over rank text, and the menu's Leaderboard button (turned on and moved next to Settings). Removes the
    /// legacy leaderboard leftovers: the placeholder text on LeaderBoardPanel and the unused RowPrefab script.
    /// Placeholder layout and art copied from existing UI; the look is polished by hand afterwards.
    /// Idempotent: existing objects are found by path and kept (their layout is not touched), only missing
    /// objects, wrong references and leftovers are changed. Dry run logs the changes without saving.
    /// Menu: Tools > Flappy Revolver > Setup. Batch mode:
    /// -executeMethod FlappyRevolver.EditorTools.LeaderboardSetup.RunBatch [-dryRun] (exit code 1 on problems).
    /// </summary>
    public static class LeaderboardSetup
    {
        private const string ScenePath = "Assets/Scenes/GameScene.unity";
        private const string RowPrefabPath = "Assets/Prefabs/UI/LeaderboardRow.prefab";
        private const string LegacyRowScriptPath = "Assets/Scripts/RowPrefab.cs";
        private const string LogPrefix = "[LeaderboardSetup]";

        private const string CanvasPath = "Navigation/Canvas";
        private const string PanelPath = CanvasPath + "/LeaderBoardPanel";
        private const string PlaceholderPath = PanelPath + "/txtBGImage";
        private const string MenuButtonPath = CanvasPath + "/MenuPanel/LeaderBoardButton";
        private const string GameOverPath = CanvasPath + "/GameOverPanel";
        private const string GameOverFontPath = GameOverPath + "/GameOverBG/GOScoreTxt";
        private const string TextButtonPath = CanvasPath + "/SettingsPanel/BGImage/AdPrivacyButton";
        private const string BackgroundPath = "Navigation/Popups/Consent/BGImage";
        private const string PanelFontPath = "Navigation/Popups/UsernamePopup/TitleText";

        private const string RankTextName = "RankText";

        private static readonly Vector2 MenuButtonPosition = new Vector2(250f, -100f);
        private static readonly Vector2 PanelBackgroundSize = new Vector2(800f, 900f);
        private static readonly Vector2 TabSize = new Vector2(280f, 80f);
        private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.12f);
        private static readonly Color PlayerRowColor = new Color(0f, 1f, 1f, 0.15f);
        // Dark teal: readable on the light panel background, unlike the script's default cyan.
        private static readonly Color HighlightColor = new Color(0f, 0.5f, 0.6f);

        [MenuItem("Tools/Flappy Revolver/Setup/Leaderboard (Dry Run)")]
        private static void DryRunFromMenu() => RunFromMenu(apply: false);

        [MenuItem("Tools/Flappy Revolver/Setup/Leaderboard")]
        private static void ApplyFromMenu() => RunFromMenu(apply: true);

        public static void RunBatch()
        {
            bool apply = Array.IndexOf(Environment.GetCommandLineArgs(), "-dryRun") < 0;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int problems = Run(apply);
            EditorApplication.Exit(problems == 0 ? 0 : 1);
        }

        private static void RunFromMenu(bool apply)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Run(apply);
        }

        private static int Run(bool apply)
        {
            var ctx = new Context(apply);
            ctx.Log($"{(apply ? "APPLY" : "DRY RUN")} on {ScenePath}, {RowPrefabPath} and {LegacyRowScriptPath}");
            Scene scene = SceneManager.GetActiveScene();

            // Required existing objects.
            LeaderboardScreen screen = FindInScene<LeaderboardScreen>(scene);
            GameOverScreen gameOver = FindInScene<GameOverScreen>(scene);
            Transform canvas = FindPath(scene, CanvasPath);
            Transform panel = FindPath(scene, PanelPath);
            Transform menuButton = FindPath(scene, MenuButtonPath);
            Transform gameOverPanel = FindPath(scene, GameOverPath);
            Transform textButton = FindPath(scene, TextButtonPath);
            Transform background = FindPath(scene, BackgroundPath);
            TMP_Text panelFont = Text(FindPath(scene, PanelFontPath));
            TMP_Text gameOverFont = Text(FindPath(scene, GameOverFontPath));

            ctx.Require(screen, "LeaderboardScreen");
            ctx.Require(gameOver, "GameOverScreen");
            ctx.Require(canvas, CanvasPath);
            ctx.Require(panel, PanelPath);
            ctx.Require(menuButton, MenuButtonPath);
            ctx.Require(gameOverPanel, GameOverPath);
            ctx.Require(textButton, TextButtonPath);
            ctx.Require(background, BackgroundPath);
            ctx.Require(panelFont, PanelFontPath + " [TMP_Text]");
            ctx.Require(gameOverFont, GameOverFontPath + " [TMP_Text]");
            if (screen != null && panel != null && screen.transform != panel)
            {
                ctx.Problems++;
                ctx.Log($"ERROR   LeaderboardScreen is on {PathOf(screen.transform)}, expected {PanelPath}");
            }

            if (ctx.Problems > 0)
            {
                ctx.Log("Stopped: required objects are missing. Nothing was changed.");
                ctx.Flush();
                return ctx.Problems;
            }

            // 1. Row prefab (an asset, saved before the scene references it).
            LeaderboardRow rowPrefab = BuildRowPrefab(ctx, canvas, panelFont);

            // 2. Leaderboard screen: remove the legacy placeholder, then add the new contents.
            Transform placeholder = panel.Find("txtBGImage");
            if (placeholder != null)
            {
                ctx.Change($"DELETE  {PlaceholderPath} (legacy \"Leaderboard only available on the android version\")");
                if (apply)
                {
                    Undo.DestroyObjectImmediate(placeholder.gameObject);
                }
            }

            BuildPanelContents(ctx, panel, rowPrefab, textButton, background, panelFont);
            ctx.Wire(screen, "_globalTabButton", Child<UIButton>(panel, "GlobalTabButton"), PanelPath + "/GlobalTabButton");
            ctx.Wire(screen, "_friendsTabButton", Child<UIButton>(panel, "FriendsTabButton"), PanelPath + "/FriendsTabButton");
            ctx.Wire(screen, "_rowPrefab", rowPrefab, RowPrefabPath);
            ctx.Wire(screen, "_rowContent", Child<Transform>(panel, "ScrollView/Content"), PanelPath + "/ScrollView/Content");
            ctx.Wire(screen, "_statusText", Child<TMP_Text>(panel, "StatusText"), PanelPath + "/StatusText");
            ctx.Wire(screen, "_playerRow", Child<LeaderboardRow>(panel, "PlayerRow"), PanelPath + "/PlayerRow");

            // 3. Game Over rank text.
            TMP_Text rank = BuildRankText(ctx, gameOverPanel, gameOverFont);
            ctx.Wire(gameOver, "_rankText", rank, GameOverPath + "/" + RankTextName);

            // 4. Menu button: on, next to Settings (it was hidden at Settings' position since v2.1.0).
            if (!menuButton.gameObject.activeSelf)
            {
                ctx.Change($"ENABLE  {MenuButtonPath} (OnClick UIManager.LeaderBoardUI kept)");
                if (apply)
                {
                    Undo.RecordObject(menuButton.gameObject, "Enable Leaderboard button");
                    menuButton.gameObject.SetActive(true);
                }
            }
            else
            {
                ctx.Log($"OK      {MenuButtonPath} is active");
            }

            var menuRect = (RectTransform)menuButton;
            if (menuRect.anchoredPosition == Vector2.zero || menuRect.anchoredPosition == new Vector2(100f, -100f))
            {
                // Only moved off Settings' spot; a position set by hand later is kept.
                ctx.Change($"MOVE    {MenuButtonPath} {menuRect.anchoredPosition} -> {MenuButtonPosition}");
                if (apply)
                {
                    Undo.RecordObject(menuRect, "Move Leaderboard button");
                    menuRect.anchoredPosition = MenuButtonPosition;
                }
            }
            else
            {
                ctx.Log($"OK      {MenuButtonPath} at {menuRect.anchoredPosition}");
            }

            if (apply && ctx.SceneChanges > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene);
                ctx.Log($"{(saved ? "Saved" : "ERROR: could not save")} {ScenePath}");
                if (!saved)
                {
                    ctx.Problems++;
                }
            }

            // 5. Legacy leaderboard row script (unused by any scene or prefab). Last, as deleting it recompiles.
            if (AssetDatabase.LoadAssetAtPath<MonoScript>(LegacyRowScriptPath) != null)
            {
                ctx.AssetChange($"DELETE  {LegacyRowScriptPath} (+ .meta; legacy PlayFab leaderboard row, unused)");
                if (apply && !AssetDatabase.DeleteAsset(LegacyRowScriptPath))
                {
                    ctx.Problems++;
                    ctx.Log($"ERROR   could not delete {LegacyRowScriptPath}");
                }
            }
            else
            {
                ctx.Log($"OK      {LegacyRowScriptPath} already removed");
            }

            ctx.Log($"Done: {ctx.Changes} change(s){(apply ? string.Empty : " planned")}, {ctx.Problems} problem(s).");
            ctx.Flush();
            return ctx.Problems;
        }

        // ---- Row prefab ----------------------------------------------------------------------------------------

        private static LeaderboardRow BuildRowPrefab(Context ctx, Transform canvas, TMP_Text font)
        {
            var existing = AssetDatabase.LoadAssetAtPath<LeaderboardRow>(RowPrefabPath);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {RowPrefabPath}");
                ctx.CheckFilled(existing, "_rankText", "_nameText", "_scoreText");
                return existing;
            }

            ctx.AssetChange($"CREATE  {RowPrefabPath} [LeaderboardRow + Image {RowColor} + LayoutElement height 80], normal color {font.color}, highlight {HighlightColor}");
            ctx.AssetChange($"CREATE  {RowPrefabPath}/RankText (left, 130 wide), NameText (stretch, ellipsis), ScoreText (right, 170 wide); font {font.font.name} {font.fontSize * 0.6f}");
            ctx.AssetChange($"WIRE    {RowPrefabPath} LeaderboardRow._rankText, _nameText, _scoreText");
            if (!ctx.Apply)
            {
                return null;
            }

            const string folder = "Assets/Prefabs/UI";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            }

            // Built in the scene (for the UI layer and fonts), saved as a prefab, then removed from the scene.
            GameObject root = NewUIObject("LeaderboardRow", canvas, undo: false);
            ((RectTransform)root.transform).sizeDelta = new Vector2(700f, 80f);
            root.AddComponent<Image>().color = RowColor;
            var layout = root.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 80f;
            var row = root.AddComponent<LeaderboardRow>();

            TMP_Text rank = CreateText(root.transform, "RankText", "#1", font, 0.6f, font.color, undo: false);
            SetHorizontal(rank, new Vector2(0f, 0f), new Vector2(0f, 1f), 20f, 150f, TextAlignmentOptions.Left);

            TMP_Text name = CreateText(root.transform, "NameText", "Player", font, 0.6f, font.color, undo: false);
            SetHorizontal(name, Vector2.zero, Vector2.one, 160f, -200f, TextAlignmentOptions.Left);
            name.overflowMode = TextOverflowModes.Ellipsis;

            TMP_Text score = CreateText(root.transform, "ScoreText", "0", font, 0.6f, font.color, undo: false);
            SetHorizontal(score, new Vector2(1f, 0f), Vector2.one, -190f, -20f, TextAlignmentOptions.Right);

            var serialized = new SerializedObject(row);
            serialized.FindProperty("_rankText").objectReferenceValue = rank;
            serialized.FindProperty("_nameText").objectReferenceValue = name;
            serialized.FindProperty("_scoreText").objectReferenceValue = score;
            serialized.FindProperty("_normalColor").colorValue = font.color;
            serialized.FindProperty("_highlightColor").colorValue = HighlightColor;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, RowPrefabPath, out bool success);
            Object.DestroyImmediate(root);
            if (!success || saved == null)
            {
                ctx.Problems++;
                ctx.Log($"ERROR   could not save {RowPrefabPath}");
                return null;
            }

            ctx.Log($"Saved {RowPrefabPath}");
            return saved.GetComponent<LeaderboardRow>();
        }

        // Anchors a text between two horizontal offsets, full height of its parent.
        private static void SetHorizontal(TMP_Text text, Vector2 anchorMin, Vector2 anchorMax, float left, float right,
            TextAlignmentOptions alignment)
        {
            var rect = (RectTransform)text.transform;
            rect.anchorMin = new Vector2(anchorMin.x, 0f);
            rect.anchorMax = new Vector2(anchorMax.x, 1f);
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(right, 0f);
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // ---- Leaderboard screen ------------------------------------------------------------------------------

        private static void BuildPanelContents(Context ctx, Transform panel, LeaderboardRow rowPrefab, Transform textButton,
            Transform background, TMP_Text font)
        {
            string path = PathOf(panel);

            if (panel.Find("BGImage") == null)
            {
                ctx.Change($"CREATE  {path}/BGImage: copy of {PathOf(background)}, size {PanelBackgroundSize}, behind the Back button");
                if (ctx.Apply)
                {
                    GameObject copy = Copy(background, panel, "BGImage", Vector2.zero);
                    ((RectTransform)copy.transform).sizeDelta = PanelBackgroundSize;
                    copy.transform.SetAsFirstSibling();
                }
            }

            if (panel.Find("TitleText") == null)
            {
                ctx.Change($"CREATE  {path}/TitleText \"Leaderboard\" at y 390, font {font.font.name} {font.fontSize}");
                if (ctx.Apply)
                {
                    TMP_Text title = CreateText(panel, "TitleText", "Leaderboard", font, 1f, font.color, undo: true);
                    Place(title.transform, new Vector2(0f, 390f), new Vector2(700f, 70f));
                }
            }

            BuildTab(ctx, panel, textButton, "GlobalTabButton", "Global", -150f);
            BuildTab(ctx, panel, textButton, "FriendsTabButton", "Friends", 150f);

            if (panel.Find("ScrollView") == null)
            {
                ctx.Change($"CREATE  {path}/ScrollView [Image clear + RectMask2D + ScrollRect vertical] 720x520 at y -10");
                ctx.Change($"CREATE  {path}/ScrollView/Content [VerticalLayoutGroup spacing 8 + ContentSizeFitter vertical]");
                if (ctx.Apply)
                {
                    NewList(panel, -10f, 520f);
                }
            }

            if (panel.Find("StatusText") == null)
            {
                ctx.Change($"CREATE  {path}/StatusText (over the list) 640x200 at y -10");
                if (ctx.Apply)
                {
                    TMP_Text status = CreateText(panel, "StatusText", string.Empty, font, 0.6f, font.color, undo: true);
                    Place(status.transform, new Vector2(0f, -10f), new Vector2(640f, 200f));
                }
            }

            if (panel.Find("PlayerRow") == null)
            {
                ctx.Change($"CREATE  {path}/PlayerRow: instance of {RowPrefabPath} 720x80 at y -340, background {PlayerRowColor}");
                if (ctx.Apply && rowPrefab != null)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(rowPrefab.gameObject, panel);
                    Undo.RegisterCreatedObjectUndo(instance, "Create PlayerRow");
                    instance.name = "PlayerRow";
                    Place(instance.transform, new Vector2(0f, -340f), new Vector2(720f, 80f));
                    instance.GetComponent<Image>().color = PlayerRowColor;
                }
            }
        }

        private static void BuildTab(Context ctx, Transform panel, Transform template, string name, string label, float x)
        {
            if (panel.Find(name) != null)
            {
                ctx.Log($"EXISTS  {PathOf(panel)}/{name}");
                return;
            }

            ctx.Change($"CREATE  {PathOf(panel)}/{name}: copy of {PathOf(template)} (OnClick cleared), \"{label}\" {TabSize} at ({x}, 300)");
            if (ctx.Apply)
            {
                GameObject tab = CopyButton(template, panel, name, label, new Vector2(x, 300f), 0.8f);
                ((RectTransform)tab.transform).sizeDelta = TabSize;
            }
        }

        private static void NewList(Transform parent, float y, float height)
        {
            GameObject view = NewUIObject("ScrollView", parent, undo: true);
            Place(view.transform, new Vector2(0f, y), new Vector2(720f, height));
            view.AddComponent<Image>().color = Color.clear; // Catches drags between rows.
            view.AddComponent<RectMask2D>();
            var scroll = view.AddComponent<ScrollRect>();

            GameObject content = NewUIObject("Content", view.transform, undo: true);
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;
            var group = content.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(10, 10, 10, 10);
            group.spacing = 8f;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = contentRect;
            scroll.viewport = (RectTransform)view.transform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 30f;
        }

        // ---- Game Over ---------------------------------------------------------------------------------------

        private static TMP_Text BuildRankText(Context ctx, Transform gameOverPanel, TMP_Text font)
        {
            Transform existing = gameOverPanel.Find(RankTextName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return existing.GetComponent<TMP_Text>();
            }

            ctx.Change($"CREATE  {PathOf(gameOverPanel)}/{RankTextName} 600x45 at y -275 (between the results box and the buttons), font {font.font.name} {font.fontSize * 0.6f}");
            if (!ctx.Apply)
            {
                return null;
            }

            TMP_Text rank = CreateText(gameOverPanel, RankTextName, string.Empty, font, 0.6f, font.color, undo: true);
            Place(rank.transform, new Vector2(0f, -275f), new Vector2(600f, 45f));
            return rank;
        }

        // ---- Helpers -----------------------------------------------------------------------------------------

        private static GameObject NewUIObject(string name, Transform parent, bool undo)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            if (undo)
            {
                Undo.RegisterCreatedObjectUndo(gameObject, "Create " + name);
            }

            gameObject.layer = parent.gameObject.layer;
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        private static void Place(Transform transform, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static GameObject Copy(Transform template, Transform parent, string name, Vector2 position)
        {
            GameObject copy = Object.Instantiate(template.gameObject, parent, false);
            Undo.RegisterCreatedObjectUndo(copy, "Create " + name);
            copy.name = name;
            copy.SetActive(true);
            ((RectTransform)copy.transform).anchoredPosition = position;
            return copy;
        }

        /// <summary>Copies a button, clears its scene OnClick calls and sets its first label.</summary>
        private static GameObject CopyButton(Transform template, Transform parent, string name, string label,
            Vector2 position, float fontScale)
        {
            GameObject copy = Copy(template, parent, name, position);

            var serialized = new SerializedObject(copy.GetComponent<UIButton>());
            SerializedProperty calls = serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            if (calls != null)
            {
                calls.arraySize = 0;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            TMP_Text text = copy.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.text = label;
                text.fontSize *= fontScale;
            }

            return copy;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, TMP_Text template, float fontScale,
            Color color, bool undo)
        {
            GameObject gameObject = NewUIObject(name, parent, undo);
            var label = gameObject.AddComponent<TextMeshProUGUI>();
            label.font = template.font;
            label.fontSharedMaterial = template.fontSharedMaterial;
            label.fontSize = template.fontSize * fontScale;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private static TMP_Text Text(Transform transform)
        {
            return transform != null ? transform.GetComponent<TMP_Text>() : null;
        }

        private static T Child<T>(Transform root, string path) where T : Component
        {
            Transform child = root != null ? root.Find(path) : null;
            return child != null ? child.GetComponent<T>() : null;
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static Transform FindPath(Scene scene, string path)
        {
            int slash = path.IndexOf('/');
            string rootName = slash < 0 ? path : path.Substring(0, slash);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == rootName)
                {
                    return slash < 0 ? root.transform : root.transform.Find(path.Substring(slash + 1));
                }
            }

            return null;
        }

        private static string PathOf(Transform transform)
        {
            string path = transform.name;
            for (Transform parent = transform.parent; parent != null; parent = parent.parent)
            {
                path = parent.name + "/" + path;
            }

            return path;
        }

        /// <summary>Run state: dry run or apply, the log, and the change and problem counts.</summary>
        private sealed class Context
        {
            private readonly StringBuilder _log = new StringBuilder();

            public Context(bool apply)
            {
                Apply = apply;
            }

            public bool Apply { get; }

            public int Changes { get; private set; }

            /// <summary>Changes to the scene (the prefab and the deleted script are assets).</summary>
            public int SceneChanges { get; private set; }

            public int Problems { get; set; }

            public void Log(string line) => _log.AppendLine($"{LogPrefix} {line}");

            public void Change(string line)
            {
                Changes++;
                SceneChanges++;
                Log(line);
            }

            public void AssetChange(string line)
            {
                Changes++;
                Log(line);
            }

            public void Require(Object value, string description)
            {
                if (value == null)
                {
                    Problems++;
                    Log($"ERROR   missing {description}");
                }
            }

            /// <summary>Checks an existing asset's references without changing it.</summary>
            public void CheckFilled(Object owner, params string[] fields)
            {
                var serialized = new SerializedObject(owner);
                foreach (string field in fields)
                {
                    SerializedProperty property = serialized.FindProperty(field);
                    if (property == null || property.objectReferenceValue == null)
                    {
                        Problems++;
                        Log($"ERROR   {owner.name}.{field} is empty");
                    }
                    else
                    {
                        Log($"OK      {owner.name}.{field} -> {property.objectReferenceValue.name}");
                    }
                }
            }

            public void Wire(Object owner, string field, Object value, string valuePath)
            {
                var serialized = new SerializedObject(owner);
                SerializedProperty property = serialized.FindProperty(field);
                string ownerName = $"{owner.GetType().Name} ({PathOf(((Component)owner).transform)})";
                if (property == null)
                {
                    Problems++;
                    Log($"ERROR   {ownerName} has no field {field}");
                    return;
                }

                if (value != null && property.objectReferenceValue == value)
                {
                    Log($"OK      {ownerName}.{field} -> {valuePath}");
                    return;
                }

                if (Apply && value == null)
                {
                    Problems++;
                    Log($"ERROR   {ownerName}.{field}: {valuePath} not found");
                    return;
                }

                Change($"WIRE    {ownerName}.{field} -> {valuePath}");
                if (Apply)
                {
                    property.objectReferenceValue = value;
                    serialized.ApplyModifiedProperties();
                }
            }

            public void Flush() => Debug.Log(_log.ToString());
        }
    }
}
