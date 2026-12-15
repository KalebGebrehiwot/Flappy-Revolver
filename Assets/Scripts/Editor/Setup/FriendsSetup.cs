using System;
using System.IO;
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
    /// v2.1.3 wiring: the FriendRow prefab, the menu's player handle and Friends button (with inbox badge), the Friends
    /// and Inbox screens on the Canvas layer, and the Add friend and Confirm popups, with all their references.
    /// Placeholder layout and art copied from existing UI; the look is polished by hand afterwards.
    /// Idempotent: existing objects are found by path and kept (their layout is not touched), only missing
    /// objects and wrong references are changed. Dry run logs the changes without saving.
    /// Menu: Tools > Flappy Revolver > Setup. Batch mode:
    /// -executeMethod FlappyRevolver.EditorTools.FriendsSetup.RunBatch [-dryRun] (exit code 1 on problems).
    /// </summary>
    public static class FriendsSetup
    {
        private const string ScenePath = "Assets/Scenes/GameScene.unity";
        private const string RowPrefabPath = "Assets/Prefabs/UI/FriendRow.prefab";
        private const string LogPrefix = "[FriendsSetup]";

        private const string CanvasPath = "Navigation/Canvas";
        private const string PopupsPath = "Navigation/Popups";
        private const string MenuPath = CanvasPath + "/MenuPanel";
        private const string HighScorePath = MenuPath + "/HighScoreUI";
        private const string SettingsButtonPath = MenuPath + "/SettingsButton";
        private const string LeaderboardBackPath = CanvasPath + "/LeaderBoardPanel/BackButton";
        private const string TextButtonPath = CanvasPath + "/SettingsPanel/BGImage/AdPrivacyButton";
        private const string UsernamePopupPath = PopupsPath + "/UsernamePopup";
        private const string ConsentBackgroundPath = PopupsPath + "/Consent/BGImage";

        private const string HandleName = "PlayerHandle";
        private const string FriendsButtonName = "FriendsButton";
        private const string FriendsPanelName = "FriendsPanel";
        private const string InboxPanelName = "InboxPanel";
        private const string AddFriendPopupName = "AddFriendPopup";
        private const string ConfirmPopupName = "ConfirmPopup";

        private static readonly Vector2 PanelBackgroundSize = new Vector2(800f, 900f);
        private static readonly Vector2 TitleSize = new Vector2(700f, 70f);
        private static readonly Vector2 TabSize = new Vector2(280f, 80f);
        private static readonly Vector2 RowButtonSize = new Vector2(170f, 76f);
        private static readonly Color BadgeColor = new Color(0.85f, 0.15f, 0.15f);
        private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.12f);

        [MenuItem("Tools/Flappy Revolver/Setup/Friends (Dry Run)")]
        private static void DryRunFromMenu() => RunFromMenu(apply: false);

        [MenuItem("Tools/Flappy Revolver/Setup/Friends")]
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
            ctx.Log($"{(apply ? "APPLY" : "DRY RUN")} on {ScenePath} and {RowPrefabPath}");
            Scene scene = SceneManager.GetActiveScene();

            // Required existing objects.
            MenuScreen menu = FindInScene<MenuScreen>(scene);
            UsernamePrompt usernamePrompt = FindInScene<UsernamePrompt>(scene);
            Transform canvas = FindPath(scene, CanvasPath);
            Transform popups = FindPath(scene, PopupsPath);
            Transform menuPanel = FindPath(scene, MenuPath);
            Transform settingsButton = FindPath(scene, SettingsButtonPath);
            Transform backButton = FindPath(scene, LeaderboardBackPath);
            Transform textButton = FindPath(scene, TextButtonPath);
            Transform usernamePopup = FindPath(scene, UsernamePopupPath);
            Transform panelBackground = FindPath(scene, ConsentBackgroundPath);
            Transform highScore = FindPath(scene, HighScorePath);
            TMP_Text menuFont = highScore != null ? highScore.GetComponent<TMP_Text>() : null;
            TMP_Text panelFont = Child<TMP_Text>(usernamePopup, "TitleText");

            ctx.Require(menu, "MenuScreen");
            ctx.Require(usernamePrompt, "UsernamePrompt (run the Username setup first)");
            ctx.Require(canvas, CanvasPath);
            ctx.Require(popups, PopupsPath);
            ctx.Require(menuPanel, MenuPath);
            ctx.Require(settingsButton, SettingsButtonPath);
            ctx.Require(backButton, LeaderboardBackPath);
            ctx.Require(textButton, TextButtonPath);
            ctx.Require(usernamePopup, UsernamePopupPath);
            ctx.Require(panelBackground, ConsentBackgroundPath);
            ctx.Require(menuFont, HighScorePath + " [TMP_Text]");
            ctx.Require(panelFont, UsernamePopupPath + "/TitleText [TMP_Text]");
            foreach (string child in new[] { "BGImage", "NameField", "ErrorText", "SaveButton", "SkipButton" })
            {
                ctx.Require(usernamePopup != null ? usernamePopup.Find(child) : null, UsernamePopupPath + "/" + child);
            }

            if (ctx.Problems > 0)
            {
                ctx.Log("Stopped: required objects are missing. Nothing was changed.");
                ctx.Flush();
                return ctx.Problems;
            }

            var templates = new Templates(backButton, textButton, panelBackground, panelFont);

            // 1. Row prefab (an asset, saved before the scene references it).
            FriendRow rowPrefab = BuildRowPrefab(ctx, canvas, templates);

            // 2. Menu: player handle, Friends button and inbox badge.
            PlayerHandle handle = BuildHandle(ctx, menuPanel, menuFont, textButton);
            string handlePath = MenuPath + "/" + HandleName;
            if (handle != null || !apply)
            {
                Transform root = handle != null ? handle.transform : null;
                ctx.Wire(handle, "_content", ChildObject(root, "Content"), handlePath + "/Content");
                ctx.Wire(handle, "_nameText", Child<TMP_Text>(root, "Content/NameRow/NameText"), handlePath + "/Content/NameRow/NameText");
                ctx.Wire(handle, "_editButton", Child<UIButton>(root, "Content/NameRow/EditButton"), handlePath + "/Content/NameRow/EditButton");
                ctx.Wire(handle, "_tagButton", Child<UIButton>(root, "Content/TagButton"), handlePath + "/Content/TagButton");
                ctx.Wire(handle, "_tagText", Child<TMP_Text>(root, "Content/TagButton"), handlePath + "/Content/TagButton [TMP_Text]");
                ctx.Wire(handle, "_usernamePrompt", usernamePrompt, PathOf(usernamePrompt.transform) + " [UsernamePrompt]");
            }

            Transform friendsButton = BuildFriendsButton(ctx, menuPanel, settingsButton, menuFont);
            string friendsButtonPath = MenuPath + "/" + FriendsButtonName;
            ctx.Wire(menu, "_friendsButton", friendsButton != null ? friendsButton.GetComponent<UIButton>() : null, friendsButtonPath);
            ctx.Wire(menu, "_inboxBadge", ChildObject(friendsButton, "InboxBadge"), friendsButtonPath + "/InboxBadge");
            ctx.Wire(menu, "_inboxBadgeText", Child<TMP_Text>(friendsButton, "InboxBadge/CountText"), friendsButtonPath + "/InboxBadge/CountText");

            // 3. Friends screen.
            FriendsScreen friends = BuildFriendsPanel(ctx, canvas, templates);
            string friendsPath = CanvasPath + "/" + FriendsPanelName;
            if (friends != null || !apply)
            {
                Transform root = friends != null ? friends.transform : null;
                ctx.Wire(friends, "_backButton", Child<UIButton>(root, "BackButton"), friendsPath + "/BackButton");
                ctx.Wire(friends, "_addFriendButton", Child<UIButton>(root, "AddFriendButton"), friendsPath + "/AddFriendButton");
                ctx.Wire(friends, "_inboxButton", Child<UIButton>(root, "InboxButton"), friendsPath + "/InboxButton");
                ctx.Wire(friends, "_inboxLabel", Child<TMP_Text>(root, "InboxButton/Text (TMP)"), friendsPath + "/InboxButton/Text (TMP)");
                ctx.Wire(friends, "_friendsTabButton", Child<UIButton>(root, "FriendsTabButton"), friendsPath + "/FriendsTabButton");
                ctx.Wire(friends, "_pendingTabButton", Child<UIButton>(root, "PendingTabButton"), friendsPath + "/PendingTabButton");
                ctx.Wire(friends, "_rowPrefab", rowPrefab, RowPrefabPath);
                ctx.Wire(friends, "_rowContent", Child<Transform>(root, "ScrollView/Content"), friendsPath + "/ScrollView/Content");
                ctx.Wire(friends, "_statusText", Child<TMP_Text>(root, "StatusText"), friendsPath + "/StatusText");
            }

            // 4. Inbox screen.
            InboxScreen inbox = BuildInboxPanel(ctx, canvas, templates);
            string inboxPath = CanvasPath + "/" + InboxPanelName;
            if (inbox != null || !apply)
            {
                Transform root = inbox != null ? inbox.transform : null;
                ctx.Wire(inbox, "_backButton", Child<UIButton>(root, "BackButton"), inboxPath + "/BackButton");
                ctx.Wire(inbox, "_rowPrefab", rowPrefab, RowPrefabPath);
                ctx.Wire(inbox, "_rowContent", Child<Transform>(root, "ScrollView/Content"), inboxPath + "/ScrollView/Content");
                ctx.Wire(inbox, "_statusText", Child<TMP_Text>(root, "StatusText"), inboxPath + "/StatusText");
            }

            // 5. Add friend popup.
            AddFriendScreen addFriend = BuildAddFriendPopup(ctx, popups, usernamePopup);
            string addPath = PopupsPath + "/" + AddFriendPopupName;
            if (addFriend != null || !apply)
            {
                Transform root = addFriend != null ? addFriend.transform : null;
                ctx.Wire(addFriend, "_tagField", Child<TMP_InputField>(root, "TagField"), addPath + "/TagField");
                ctx.Wire(addFriend, "_messageText", Child<TMP_Text>(root, "MessageText"), addPath + "/MessageText");
                ctx.Wire(addFriend, "_sendButton", Child<UIButton>(root, "SendButton"), addPath + "/SendButton");
                ctx.Wire(addFriend, "_closeButton", Child<UIButton>(root, "CloseButton"), addPath + "/CloseButton");
            }

            // 6. Confirm popup.
            ConfirmScreen confirm = BuildConfirmPopup(ctx, popups, usernamePopup);
            string confirmPath = PopupsPath + "/" + ConfirmPopupName;
            if (confirm != null || !apply)
            {
                Transform root = confirm != null ? confirm.transform : null;
                ctx.Wire(confirm, "_messageText", Child<TMP_Text>(root, "MessageText"), confirmPath + "/MessageText");
                ctx.Wire(confirm, "_confirmButton", Child<UIButton>(root, "ConfirmButton"), confirmPath + "/ConfirmButton");
                ctx.Wire(confirm, "_cancelButton", Child<UIButton>(root, "CancelButton"), confirmPath + "/CancelButton");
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

            ctx.Log($"Done: {ctx.Changes} change(s){(apply ? string.Empty : " planned")}, {ctx.Problems} problem(s).");
            ctx.Flush();
            return ctx.Problems;
        }

        // ---- Row prefab ----------------------------------------------------------------------------------------

        private static FriendRow BuildRowPrefab(Context ctx, Transform canvas, Templates t)
        {
            var existing = AssetDatabase.LoadAssetAtPath<FriendRow>(RowPrefabPath);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {RowPrefabPath}");
                ctx.CheckFilled(existing, "_nameText", "_primaryButton", "_primaryLabel", "_secondaryButton", "_secondaryLabel");
                return existing;
            }

            ctx.AssetChange($"CREATE  {RowPrefabPath} [FriendRow + Image {RowColor} + LayoutElement height 100]");
            ctx.AssetChange($"CREATE  {RowPrefabPath}/NameText (left, stretch, font {t.PanelFont.font.name} {t.PanelFont.fontSize * 0.6f})");
            ctx.AssetChange($"CREATE  {RowPrefabPath}/PrimaryButton: copy of {PathOf(t.TextButton)} (OnClick cleared) {RowButtonSize} at right x -95");
            ctx.AssetChange($"CREATE  {RowPrefabPath}/SecondaryButton: copy of {PathOf(t.TextButton)} (OnClick cleared) {RowButtonSize} at right x -280");
            ctx.AssetChange($"WIRE    {RowPrefabPath} FriendRow._nameText, _primaryButton, _primaryLabel, _secondaryButton, _secondaryLabel");
            if (!ctx.Apply)
            {
                return null;
            }

            string folder = Path.GetDirectoryName(RowPrefabPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
            }

            // Built in the scene (for the UI layer and fonts), saved as a prefab, then removed from the scene.
            GameObject root = NewUIObject("FriendRow", canvas);
            ((RectTransform)root.transform).sizeDelta = new Vector2(700f, 100f);
            var image = root.AddComponent<Image>();
            image.color = RowColor;
            var layout = root.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 100f;
            var row = root.AddComponent<FriendRow>();

            TMP_Text name = CreateText(root.transform, "NameText", "Player", t.PanelFont, 0f, Vector2.zero, 0.6f, t.PanelFont.color);
            var nameRect = (RectTransform)name.transform;
            nameRect.anchorMin = Vector2.zero;
            nameRect.anchorMax = Vector2.one;
            nameRect.offsetMin = new Vector2(24f, 0f);
            nameRect.offsetMax = new Vector2(-380f, 0f);
            name.alignment = TextAlignmentOptions.Left;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;

            UIButton primary = CopyRowButton(t.TextButton, root.transform, "PrimaryButton", "Remove", -95f);
            UIButton secondary = CopyRowButton(t.TextButton, root.transform, "SecondaryButton", "Reject", -280f);

            var serialized = new SerializedObject(row);
            serialized.FindProperty("_nameText").objectReferenceValue = name;
            serialized.FindProperty("_primaryButton").objectReferenceValue = primary;
            serialized.FindProperty("_primaryLabel").objectReferenceValue = primary.GetComponentInChildren<TMP_Text>(true);
            serialized.FindProperty("_secondaryButton").objectReferenceValue = secondary;
            serialized.FindProperty("_secondaryLabel").objectReferenceValue = secondary.GetComponentInChildren<TMP_Text>(true);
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
            return saved.GetComponent<FriendRow>();
        }

        private static UIButton CopyRowButton(Transform template, Transform parent, string name, string label, float x)
        {
            GameObject copy = CopyButton(template, parent, name, label, Vector2.zero, 0.7f);
            var rect = (RectTransform)copy.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = RowButtonSize;
            return copy.GetComponent<UIButton>();
        }

        // ---- Menu --------------------------------------------------------------------------------------------

        private static PlayerHandle BuildHandle(Context ctx, Transform menuPanel, TMP_Text font, Transform textButton)
        {
            Transform existing = menuPanel.Find(HandleName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return existing.GetComponent<PlayerHandle>();
            }

            string path = PathOf(menuPanel) + "/" + HandleName;
            ctx.Change($"CREATE  {path} [PlayerHandle] top center, 800x150 at y -40 (above HighScoreUI at y -208)");
            ctx.Change($"CREATE  {path}/Content (stretch)");
            ctx.Change($"CREATE  {path}/Content/NameRow [HorizontalLayoutGroup spacing 16 + ContentSizeFitter] top center");
            ctx.Change($"CREATE  {path}/Content/NameRow/NameText font {font.font.name} {font.fontSize * 1.2f}");
            ctx.Change($"CREATE  {path}/Content/NameRow/EditButton: copy of {PathOf(textButton)} (OnClick cleared), \"Edit\" 120x60");
            ctx.Change($"CREATE  {path}/Content/TagButton [TextMeshProUGUI + UIButton] \"Tag: Name#1234\" 700x45 at y -85, font {font.fontSize * 0.5f}");
            if (!ctx.Apply)
            {
                return null;
            }

            GameObject root = NewUIObject(HandleName, menuPanel);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = rootRect.anchorMax = rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -40f);
            rootRect.sizeDelta = new Vector2(800f, 150f);
            var handle = root.AddComponent<PlayerHandle>();

            GameObject content = NewUIObject("Content", root.transform);
            Stretch((RectTransform)content.transform);

            GameObject nameRow = NewUIObject("NameRow", content.transform);
            var rowRect = (RectTransform)nameRow.transform;
            rowRect.anchorMin = rowRect.anchorMax = rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.anchoredPosition = Vector2.zero;
            var group = nameRow.AddComponent<HorizontalLayoutGroup>();
            group.spacing = 16f;
            group.childAlignment = TextAnchor.MiddleCenter;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            var fitter = nameRow.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_Text name = CreateText(nameRow.transform, "NameText", "Player", font, 0f, new Vector2(400f, 80f), 1.2f, font.color);
            name.textWrappingMode = TextWrappingModes.NoWrap;

            GameObject edit = CopyButton(textButton, nameRow.transform, "EditButton", "Edit", Vector2.zero, 0.6f);
            var editLayout = Undo.AddComponent<LayoutElement>(edit);
            editLayout.preferredWidth = 120f;
            editLayout.preferredHeight = 60f;

            TMP_Text tag = CreateText(content.transform, "TagButton", "Tag: Name#1234", font, 0f, new Vector2(700f, 45f), 0.5f, font.color);
            var tagRect = (RectTransform)tag.transform;
            tagRect.anchorMin = tagRect.anchorMax = tagRect.pivot = new Vector2(0.5f, 1f);
            tagRect.anchoredPosition = new Vector2(0f, -85f);
            tag.raycastTarget = true;
            var tagButton = Undo.AddComponent<UIButton>(tag.gameObject);
            tagButton.targetGraphic = tag;

            return handle;
        }

        private static Transform BuildFriendsButton(Context ctx, Transform menuPanel, Transform template, TMP_Text font)
        {
            Transform existing = menuPanel.Find(FriendsButtonName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return existing;
            }

            string path = PathOf(menuPanel) + "/" + FriendsButtonName;
            ctx.Change($"CREATE  {path}: copy of {PathOf(template)} (OnClick cleared), label \"Friends\", top right at (-250, -100), left of ReviewButton");
            ctx.Change($"CREATE  {path}/InboxBadge [Image knob {BadgeColor}] 50x50 at (50, 50), inactive");
            ctx.Change($"CREATE  {path}/InboxBadge/CountText \"0\" white, font {font.fontSize * 0.5f}");
            if (!ctx.Apply)
            {
                return null;
            }

            GameObject button = CopyButton(template, menuPanel, FriendsButtonName, "Friends", Vector2.zero, 1f);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.anchoredPosition = new Vector2(-250f, -100f);

            GameObject badge = NewUIObject("InboxBadge", button.transform);
            var badgeRect = (RectTransform)badge.transform;
            badgeRect.anchoredPosition = new Vector2(50f, 50f);
            badgeRect.sizeDelta = new Vector2(50f, 50f);
            var badgeImage = badge.AddComponent<Image>();
            badgeImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            badgeImage.color = BadgeColor;
            badgeImage.raycastTarget = false;
            CreateText(badge.transform, "CountText", "0", font, 0f, new Vector2(50f, 50f), 0.5f, Color.white);
            badge.SetActive(false);

            return button.transform;
        }

        // ---- Canvas screens ----------------------------------------------------------------------------------

        private static FriendsScreen BuildFriendsPanel(Context ctx, Transform canvas, Templates t)
        {
            Transform existing = canvas.Find(FriendsPanelName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return existing.GetComponent<FriendsScreen>();
            }

            string path = PathOf(canvas) + "/" + FriendsPanelName;
            LogPanel(ctx, path, t, "Friends");
            ctx.Change($"CREATE  {path}/FriendsTabButton, PendingTabButton: copies of {PathOf(t.TextButton)} (OnClick cleared) {TabSize} at y 300, x -150 / 150");
            LogList(ctx, path, 520f, -20f);
            ctx.Change($"CREATE  {path}/AddFriendButton \"Add friend\" at (-180, -370), InboxButton \"Inbox\" at (180, -370): copies of {PathOf(t.TextButton)} (OnClick cleared)");
            if (!ctx.Apply)
            {
                return null;
            }

            GameObject root = NewPanel(canvas, FriendsPanelName, t, "Friends");
            var screen = root.AddComponent<FriendsScreen>();

            SetSize(CopyButton(t.TextButton, root.transform, "FriendsTabButton", "Friends", new Vector2(-150f, 300f), 0.8f), TabSize);
            SetSize(CopyButton(t.TextButton, root.transform, "PendingTabButton", "Pending", new Vector2(150f, 300f), 0.8f), TabSize);
            NewList(root.transform, t, 520f, -20f);
            CopyButton(t.TextButton, root.transform, "AddFriendButton", "Add friend", new Vector2(-180f, -370f), 1f);
            CopyButton(t.TextButton, root.transform, "InboxButton", "Inbox", new Vector2(180f, -370f), 1f);

            root.SetActive(false);
            return screen;
        }

        private static InboxScreen BuildInboxPanel(Context ctx, Transform canvas, Templates t)
        {
            Transform existing = canvas.Find(InboxPanelName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return existing.GetComponent<InboxScreen>();
            }

            string path = PathOf(canvas) + "/" + InboxPanelName;
            LogPanel(ctx, path, t, "Friend requests");
            LogList(ctx, path, 640f, -30f);
            if (!ctx.Apply)
            {
                return null;
            }

            GameObject root = NewPanel(canvas, InboxPanelName, t, "Friend requests");
            var screen = root.AddComponent<InboxScreen>();
            NewList(root.transform, t, 640f, -30f);

            root.SetActive(false);
            return screen;
        }

        private static void LogPanel(Context ctx, string path, Templates t, string title)
        {
            ctx.Change($"CREATE  {path} (full screen, inactive; the layer activates it on push)");
            ctx.Change($"CREATE  {path}/BGImage: copy of {PathOf(t.Background)}, size {PanelBackgroundSize}");
            ctx.Change($"CREATE  {path}/BackButton: copy of {PathOf(t.BackButton)} (OnClick cleared)");
            ctx.Change($"CREATE  {path}/TitleText \"{title}\" at y 390, font {t.PanelFont.font.name} {t.PanelFont.fontSize}");
        }

        private static void LogList(Context ctx, string path, float height, float y)
        {
            ctx.Change($"CREATE  {path}/ScrollView [Image clear + RectMask2D + ScrollRect vertical] 720x{height} at y {y}");
            ctx.Change($"CREATE  {path}/ScrollView/Content [VerticalLayoutGroup spacing 10 + ContentSizeFitter vertical]");
            ctx.Change($"CREATE  {path}/StatusText (over the list) at y {y}");
        }

        private static GameObject NewPanel(Transform parent, string name, Templates t, string title)
        {
            GameObject root = NewUIObject(name, parent);
            Stretch((RectTransform)root.transform);

            GameObject background = Copy(t.Background, root.transform, "BGImage", Vector2.zero);
            ((RectTransform)background.transform).sizeDelta = PanelBackgroundSize;
            CopyButton(t.BackButton, root.transform, "BackButton", null, ((RectTransform)t.BackButton).anchoredPosition, 1f);
            CreateText(root.transform, "TitleText", title, t.PanelFont, 390f, TitleSize, 1f, t.PanelFont.color);
            return root;
        }

        private static void NewList(Transform parent, Templates t, float height, float y)
        {
            GameObject view = NewUIObject("ScrollView", parent);
            var viewRect = (RectTransform)view.transform;
            viewRect.anchoredPosition = new Vector2(0f, y);
            viewRect.sizeDelta = new Vector2(720f, height);
            view.AddComponent<Image>().color = Color.clear; // Catches drags between rows.
            view.AddComponent<RectMask2D>();
            var scroll = view.AddComponent<ScrollRect>();

            GameObject content = NewUIObject("Content", view.transform);
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;
            var group = content.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(10, 10, 10, 10);
            group.spacing = 10f;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = contentRect;
            scroll.viewport = viewRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 30f;

            CreateText(parent, "StatusText", string.Empty, t.PanelFont, y, new Vector2(640f, 200f), 0.6f, t.PanelFont.color);
        }

        // ---- Popups ------------------------------------------------------------------------------------------

        private static AddFriendScreen BuildAddFriendPopup(Context ctx, Transform popups, Transform username)
        {
            Transform existing = popups.Find(AddFriendPopupName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return existing.GetComponent<AddFriendScreen>();
            }

            string path = PathOf(popups) + "/" + AddFriendPopupName;
            string from = PathOf(username);
            ctx.Change($"CREATE  {path} [AddFriendScreen] (full screen, inactive)");
            ctx.Change($"CREATE  {path}/BGImage, TitleText \"Add a friend\", TagField (placeholder \"Name#1234\", limit off), MessageText (white): copies of {from}/BGImage, TitleText, NameField, ErrorText");
            ctx.Change($"CREATE  {path}/SendButton \"Send\", CloseButton \"Close\": copies of {from}/SaveButton, SkipButton (OnClick cleared)");
            if (!ctx.Apply)
            {
                return null;
            }

            GameObject root = NewUIObject(AddFriendPopupName, popups);
            Stretch((RectTransform)root.transform);
            var screen = root.AddComponent<AddFriendScreen>();

            CopyChild(username, root.transform, "BGImage", "BGImage");
            CopyChild(username, root.transform, "TitleText", "TitleText").GetComponent<TMP_Text>().text = "Add a friend";

            GameObject field = CopyChild(username, root.transform, "NameField", "TagField");
            var input = field.GetComponent<TMP_InputField>();
            input.characterLimit = 0;
            if (input.placeholder is TMP_Text placeholder)
            {
                placeholder.text = "Name#1234";
            }

            var message = CopyChild(username, root.transform, "ErrorText", "MessageText").GetComponent<TMP_Text>();
            message.color = username.Find("TitleText").GetComponent<TMP_Text>().color;

            CopyButton(username.Find("SaveButton"), root.transform, "SendButton", "Send", ((RectTransform)username.Find("SaveButton")).anchoredPosition, 1f);
            CopyButton(username.Find("SkipButton"), root.transform, "CloseButton", "Close", ((RectTransform)username.Find("SkipButton")).anchoredPosition, 1f);

            root.SetActive(false);
            return screen;
        }

        private static ConfirmScreen BuildConfirmPopup(Context ctx, Transform popups, Transform username)
        {
            Transform existing = popups.Find(ConfirmPopupName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return existing.GetComponent<ConfirmScreen>();
            }

            string path = PathOf(popups) + "/" + ConfirmPopupName;
            string from = PathOf(username);
            ctx.Change($"CREATE  {path} [ConfirmScreen] (full screen, inactive)");
            ctx.Change($"CREATE  {path}/BGImage: copy of {from}/BGImage, size 500x440");
            ctx.Change($"CREATE  {path}/MessageText 440x140 at y 110: copy of {from}/TitleText");
            ctx.Change($"CREATE  {path}/ConfirmButton \"Yes\" at y -30, CancelButton \"No\" at y -145: copies of {from}/SaveButton, SkipButton (OnClick cleared)");
            if (!ctx.Apply)
            {
                return null;
            }

            GameObject root = NewUIObject(ConfirmPopupName, popups);
            Stretch((RectTransform)root.transform);
            var screen = root.AddComponent<ConfirmScreen>();

            GameObject background = CopyChild(username, root.transform, "BGImage", "BGImage");
            var backgroundRect = (RectTransform)background.transform;
            backgroundRect.anchoredPosition = Vector2.zero;
            backgroundRect.sizeDelta = new Vector2(500f, 440f);

            GameObject message = CopyChild(username, root.transform, "TitleText", "MessageText");
            var messageRect = (RectTransform)message.transform;
            messageRect.anchoredPosition = new Vector2(0f, 110f);
            messageRect.sizeDelta = new Vector2(440f, 140f);
            message.GetComponent<TMP_Text>().text = "Are you sure?";

            CopyButton(username.Find("SaveButton"), root.transform, "ConfirmButton", "Yes", new Vector2(0f, -30f), 1f);
            CopyButton(username.Find("SkipButton"), root.transform, "CancelButton", "No", new Vector2(0f, -145f), 1f);

            root.SetActive(false);
            return screen;
        }

        // ---- Helpers -----------------------------------------------------------------------------------------

        private static GameObject NewUIObject(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(gameObject, "Create " + name);
            gameObject.layer = parent.gameObject.layer;
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void SetSize(GameObject gameObject, Vector2 size)
        {
            ((RectTransform)gameObject.transform).sizeDelta = size;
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

        private static GameObject CopyChild(Transform source, Transform parent, string childName, string name)
        {
            Transform child = source.Find(childName);
            return Copy(child, parent, name, ((RectTransform)child).anchoredPosition);
        }

        /// <summary>Copies a button, clears its scene OnClick calls and sets its first label (unless null).</summary>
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
            if (text != null && label != null)
            {
                text.text = label;
                text.fontSize *= fontScale;
            }

            return copy;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, TMP_Text template, float y,
            Vector2 size, float fontScale, Color color)
        {
            GameObject gameObject = NewUIObject(name, parent);
            var rect = (RectTransform)gameObject.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = size;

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

        private static T Child<T>(Transform root, string path) where T : Component
        {
            Transform child = root != null ? root.Find(path) : null;
            return child != null ? child.GetComponent<T>() : null;
        }

        private static GameObject ChildObject(Transform root, string path)
        {
            Transform child = root != null ? root.Find(path) : null;
            return child != null ? child.gameObject : null;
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

        /// <summary>Existing objects the new UI is copied from, so it matches the game's look.</summary>
        private sealed class Templates
        {
            public Templates(Transform backButton, Transform textButton, Transform background, TMP_Text panelFont)
            {
                BackButton = backButton;
                TextButton = textButton;
                Background = background;
                PanelFont = panelFont;
            }

            public Transform BackButton { get; }

            public Transform TextButton { get; }

            public Transform Background { get; }

            public TMP_Text PanelFont { get; }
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

            /// <summary>Changes to the scene (the prefab is saved on its own).</summary>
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
                if (owner == null)
                {
                    // Dry run: the owner doesn't exist yet and will be created.
                    Change($"WIRE    (new) .{field} -> {valuePath}");
                    return;
                }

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
