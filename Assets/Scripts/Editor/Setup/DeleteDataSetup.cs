using System;
using System.Text;
using FlappyRevolver.UI;
using KalebGebrehiwot.UGUIExtension;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FlappyRevolver.EditorTools
{
    /// <summary>
    /// v2.2.1 scene wiring: the Delete data popup on the Popups layer (copied from the Username popup's parts) and
    /// the "Delete my data" button in Settings, with all their references.
    /// Idempotent: existing objects are found by path and kept (their layout is not touched), only missing
    /// objects and wrong references are changed. Dry run logs the changes without saving.
    /// Menu: Tools > Flappy Revolver > Setup. Batch mode:
    /// -executeMethod FlappyRevolver.EditorTools.DeleteDataSetup.RunBatch [-dryRun] (exit code 1 on problems).
    /// </summary>
    public static class DeleteDataSetup
    {
        private const string ScenePath = "Assets/Scenes/GameScene.unity";
        private const string LogPrefix = "[DeleteDataSetup]";

        private const string PopupsPath = "Navigation/Popups";
        private const string UsernamePopupPath = PopupsPath + "/UsernamePopup";
        private const string TemplateBackgroundPath = UsernamePopupPath + "/BGImage";
        private const string TemplateTitlePath = UsernamePopupPath + "/TitleText";
        private const string TemplateTextPath = UsernamePopupPath + "/CurrentNameText";
        private const string TemplatePrimaryButtonPath = UsernamePopupPath + "/SaveButton";
        private const string TemplateSecondaryButtonPath = UsernamePopupPath + "/SkipButton";

        private const string SettingsBackgroundPath = "Navigation/Canvas/SettingsPanel/BGImage";
        private const string AdPrivacyButtonPath = SettingsBackgroundPath + "/AdPrivacyButton";

        private const string PopupName = "DeleteDataPopup";
        private const string DeleteDataButtonName = "DeleteDataButton";

        // Popup layout, the same frame as the Username popup (background 500x560 at y 5).
        private static readonly Vector2 MessageSize = new Vector2(440f, 170f);
        private static readonly Vector2 StatusSize = new Vector2(440f, 60f);

        // Settings column inside its background (500x780, centered): rows 100 high with 20 gaps.
        private static readonly Vector2 SettingsBackgroundSize = new Vector2(500f, 780f);
        private static readonly (string name, float y)[] SettingsColumn =
        {
            ("AccountStatusText", 300f),
            ("SignInButton", 200f),
            ("SwitchAccountHint", 200f),
            ("AdPrivacyButton", 80f),
            ("ChangeNameButton", -40f),
            (DeleteDataButtonName, -160f),
            ("BackButton", -280f),
        };

        [MenuItem("Tools/Flappy Revolver/Setup/Delete Data (Dry Run)")]
        private static void DryRunFromMenu() => RunFromMenu(apply: false);

        [MenuItem("Tools/Flappy Revolver/Setup/Delete Data")]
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
            ctx.Log($"{(apply ? "APPLY" : "DRY RUN")} on {ScenePath}");
            Scene scene = SceneManager.GetActiveScene();

            // Required existing objects.
            SettingsScreen settings = FindInScene<SettingsScreen>(scene);
            Transform popups = FindPath(scene, PopupsPath);
            Transform background = FindPath(scene, TemplateBackgroundPath);
            Transform title = FindPath(scene, TemplateTitlePath);
            Transform text = FindPath(scene, TemplateTextPath);
            Transform primaryButton = FindPath(scene, TemplatePrimaryButtonPath);
            Transform secondaryButton = FindPath(scene, TemplateSecondaryButtonPath);
            Transform settingsBackground = FindPath(scene, SettingsBackgroundPath);
            Transform adPrivacyButton = FindPath(scene, AdPrivacyButtonPath);

            ctx.Require(settings, "SettingsScreen");
            ctx.Require(popups, PopupsPath);
            ctx.Require(background, TemplateBackgroundPath);
            ctx.Require(title != null ? title.GetComponent<TMP_Text>() : null, TemplateTitlePath + " [TMP_Text]");
            ctx.Require(text != null ? text.GetComponent<TMP_Text>() : null, TemplateTextPath + " [TMP_Text]");
            ctx.Require(primaryButton != null ? primaryButton.GetComponent<UIButton>() : null, TemplatePrimaryButtonPath + " [UIButton]");
            ctx.Require(secondaryButton != null ? secondaryButton.GetComponent<UIButton>() : null, TemplateSecondaryButtonPath + " [UIButton]");
            ctx.Require(settingsBackground, SettingsBackgroundPath);
            ctx.Require(adPrivacyButton != null ? adPrivacyButton.GetComponent<UIButton>() : null, AdPrivacyButtonPath + " [UIButton]");
            if (ctx.Problems > 0)
            {
                ctx.Log("Stopped: required objects are missing. Nothing was changed.");
                ctx.Flush();
                return ctx.Problems;
            }

            // 1. Delete data popup.
            DeleteDataScreen screen = BuildPopup(ctx, popups, background, title, text, primaryButton, secondaryButton);
            string popupPath = PopupsPath + "/" + PopupName;
            if (screen != null || !apply)
            {
                Transform root = screen != null ? screen.transform : null;
                ctx.Wire(screen, "_messageText", Child<TMP_Text>(root, "MessageText"), popupPath + "/MessageText");
                ctx.Wire(screen, "_statusText", Child<TMP_Text>(root, "StatusText"), popupPath + "/StatusText");
                UIButton delete = Child<UIButton>(root, "DeleteButton");
                ctx.Wire(screen, "_deleteButton", delete, popupPath + "/DeleteButton");
                ctx.Wire(screen, "_deleteButtonLabel", delete != null ? delete.GetComponentInChildren<TMP_Text>(true) : null,
                    popupPath + "/DeleteButton/(label)");
                UIButton cancel = Child<UIButton>(root, "CancelButton");
                ctx.Wire(screen, "_cancelButton", cancel, popupPath + "/CancelButton");
                ctx.Wire(screen, "_cancelButtonLabel", cancel != null ? cancel.GetComponentInChildren<TMP_Text>(true) : null,
                    popupPath + "/CancelButton/(label)");
            }

            // 2. Delete data button in Settings; the column is re-spaced only when the button is created.
            UIButton deleteData = BuildDeleteDataButton(ctx, settingsBackground, adPrivacyButton);
            ctx.Wire(settings, "_deleteDataButton", deleteData, SettingsBackgroundPath + "/" + DeleteDataButtonName);

            if (apply && ctx.Changes > 0)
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

        private static DeleteDataScreen BuildPopup(Context ctx, Transform popups, Transform background, Transform title,
            Transform text, Transform primaryButton, Transform secondaryButton)
        {
            Transform existing = popups.Find(PopupName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                DeleteDataScreen found = existing.GetComponent<DeleteDataScreen>();
                ctx.Require(found, PathOf(existing) + " [DeleteDataScreen]");
                return found;
            }

            string path = PathOf(popups) + "/" + PopupName;
            float titleY = ((RectTransform)title).anchoredPosition.y;
            float primaryY = ((RectTransform)primaryButton).anchoredPosition.y;
            float secondaryY = ((RectTransform)secondaryButton).anchoredPosition.y;
            ctx.Change($"CREATE  {path} [DeleteDataScreen] (full screen, inactive; the layer activates it on push)");
            ctx.Change($"CREATE  {path}/BGImage: copy of {PathOf(background)}");
            ctx.Change($"CREATE  {path}/TitleText: copy of {PathOf(title)}, \"Delete your data?\" at y {titleY}");
            ctx.Change($"CREATE  {path}/MessageText: copy of {PathOf(text)}, size {MessageSize} at y 115, auto-size, wrapping");
            ctx.Change($"CREATE  {path}/StatusText: copy of {PathOf(text)}, size {StatusSize} at y 5, auto-size, wrapping");
            ctx.Change($"CREATE  {path}/DeleteButton: copy of {PathOf(primaryButton)} (OnClick cleared), \"Delete\" at y {primaryY}");
            ctx.Change($"CREATE  {path}/CancelButton: copy of {PathOf(secondaryButton)} (OnClick cleared), \"Cancel\" at y {secondaryY}");
            if (!ctx.Apply)
            {
                return null;
            }

            var root = new GameObject(PopupName, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(root, "Create " + PopupName);
            root.layer = popups.gameObject.layer;
            root.transform.SetParent(popups, false);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            var screen = root.AddComponent<DeleteDataScreen>();

            Copy(background, root.transform, "BGImage", ((RectTransform)background).anchoredPosition);

            GameObject titleCopy = Copy(title, root.transform, "TitleText", new Vector2(0f, titleY));
            titleCopy.GetComponent<TMP_Text>().text = "Delete your data?";

            CopyText(text, root.transform, "MessageText", 115f, MessageSize);
            CopyText(text, root.transform, "StatusText", 5f, StatusSize);

            CopyButton(primaryButton, root.transform, "DeleteButton", "Delete", primaryY);
            CopyButton(secondaryButton, root.transform, "CancelButton", "Cancel", secondaryY);

            root.SetActive(false);
            return screen;
        }

        private static UIButton BuildDeleteDataButton(Context ctx, Transform background, Transform template)
        {
            Transform existing = background.Find(DeleteDataButtonName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return existing.GetComponent<UIButton>();
            }

            var backgroundRect = (RectTransform)background;
            ctx.Change($"CREATE  {PathOf(background)}/{DeleteDataButtonName}: copy of {PathOf(template)} (OnClick cleared), \"Delete my data\"");
            ctx.Change($"RESIZE  {PathOf(background)} size {backgroundRect.sizeDelta} -> {SettingsBackgroundSize}");
            foreach ((string name, float y) in SettingsColumn)
            {
                Transform row = background.Find(name);
                string from = row != null ? ((RectTransform)row).anchoredPosition.y.ToString("0.#") : "(new)";
                ctx.Log($"MOVE    {PathOf(background)}/{name} y {from} -> {y}");
            }

            if (!ctx.Apply)
            {
                return null;
            }

            Undo.RecordObject(backgroundRect, "Resize Settings background");
            backgroundRect.sizeDelta = SettingsBackgroundSize;

            GameObject button = CopyButton(template, background, DeleteDataButtonName, "Delete my data", 0f);

            foreach ((string name, float y) in SettingsColumn)
            {
                Transform row = background.Find(name);
                if (row == null)
                {
                    ctx.Log($"SKIP    {PathOf(background)}/{name} not found; not moved");
                    continue;
                }

                var rect = (RectTransform)row;
                Undo.RecordObject(rect, "Move " + name);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            }

            return button.GetComponent<UIButton>();
        }

        private static GameObject Copy(Transform template, Transform parent, string name, Vector2 position)
        {
            GameObject copy = Object.Instantiate(template.gameObject, parent, false);
            Undo.RegisterCreatedObjectUndo(copy, "Create " + name);
            copy.name = name;
            ((RectTransform)copy.transform).anchoredPosition = position;
            return copy;
        }

        private static void CopyText(Transform template, Transform parent, string name, float y, Vector2 size)
        {
            GameObject copy = Copy(template, parent, name, new Vector2(0f, y));
            ((RectTransform)copy.transform).sizeDelta = size;

            var label = copy.GetComponent<TMP_Text>();
            label.text = string.Empty;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = TextAlignmentOptions.Center;

            // Long messages shrink to fit instead of overflowing the popup.
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = label.fontSize * 0.5f;
            label.enableAutoSizing = true;
        }

        private static GameObject CopyButton(Transform template, Transform parent, string name, string label, float y)
        {
            GameObject copy = Copy(template, parent, name, new Vector2(0f, y));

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
            }

            return copy;
        }

        private static T Child<T>(Transform root, string name) where T : Component
        {
            Transform child = root != null ? root.Find(name) : null;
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

            public int Problems { get; set; }

            public void Log(string line) => _log.AppendLine($"{LogPrefix} {line}");

            public void Change(string line)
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
