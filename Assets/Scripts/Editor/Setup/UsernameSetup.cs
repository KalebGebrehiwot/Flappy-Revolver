using System;
using System.Text;
using FlappyRevolver.Accounts;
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
    /// v2.1.2 scene wiring: the Username popup on the Popups layer, UsernamePrompt on the Account object, and the
    /// Change name button in Settings, with all their references.
    /// Idempotent: existing objects are found by path and kept (their layout is not touched), only missing
    /// objects and wrong references are changed. Dry run logs the changes without saving.
    /// Menu: Tools > Flappy Revolver > Setup. Batch mode:
    /// -executeMethod FlappyRevolver.EditorTools.UsernameSetup.RunBatch [-dryRun] (exit code 1 on problems).
    /// </summary>
    public static class UsernameSetup
    {
        private const string ScenePath = "Assets/Scenes/GameScene.unity";
        private const string LogPrefix = "[UsernameSetup]";

        private const string PopupsPath = "Navigation/Popups";
        private const string ConsentPath = PopupsPath + "/Consent";
        private const string ConsentBackgroundPath = ConsentPath + "/BGImage";
        private const string ConsentTitlePath = ConsentPath + "/AgeStep";
        private const string ConsentAllowButtonPath = ConsentPath + "/AdsStep/AllowButton";
        private const string ConsentDeclineButtonPath = ConsentPath + "/AdsStep/DeclineButton";

        private const string SettingsBackgroundPath = "Navigation/Canvas/SettingsPanel/BGImage";
        private const string AdPrivacyButtonPath = SettingsBackgroundPath + "/AdPrivacyButton";

        private const string PopupName = "UsernamePopup";
        private const string ChangeNameButtonName = "ChangeNameButton";

        // Username popup layout (relative to the full-screen popup, like the Consent popup).
        private static readonly Vector2 PopupBackgroundSize = new Vector2(500f, 560f);
        private static readonly Vector2 PopupBackgroundPosition = new Vector2(0f, 5f);
        private static readonly Vector2 TextSize = new Vector2(440f, 60f);
        private static readonly Vector2 FieldSize = new Vector2(400f, 80f);

        // Settings column inside its background (500x660, centered): 60 margin, rows 100 high with 20 gaps.
        private static readonly Vector2 SettingsBackgroundSize = new Vector2(500f, 660f);
        private static readonly Vector2 SettingsBackgroundPosition = Vector2.zero;
        private static readonly (string name, float y)[] SettingsColumn =
        {
            ("AccountStatusText", 240f),
            ("SignInButton", 140f),
            ("SwitchAccountHint", 140f),
            ("AdPrivacyButton", 20f),
            (ChangeNameButtonName, -100f),
            ("BackButton", -220f),
        };

        [MenuItem("Tools/Flappy Revolver/Setup/Username (Dry Run)")]
        private static void DryRunFromMenu() => RunFromMenu(apply: false);

        [MenuItem("Tools/Flappy Revolver/Setup/Username")]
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
            UINavigationManager navigation = FindInScene<UINavigationManager>(scene);
            AccountStartup startup = FindInScene<AccountStartup>(scene);
            SettingsScreen settings = FindInScene<SettingsScreen>(scene);
            Transform popups = FindPath(scene, PopupsPath);
            Transform consentBackground = FindPath(scene, ConsentBackgroundPath);
            Transform consentTitle = FindPath(scene, ConsentTitlePath);
            Transform allowButton = FindPath(scene, ConsentAllowButtonPath);
            Transform declineButton = FindPath(scene, ConsentDeclineButtonPath);
            Transform settingsBackground = FindPath(scene, SettingsBackgroundPath);
            Transform adPrivacyButton = FindPath(scene, AdPrivacyButtonPath);
            TMP_Text template = consentTitle != null ? consentTitle.GetComponent<TMP_Text>() : null;

            ctx.Require(navigation, "UINavigationManager");
            ctx.Require(startup, "AccountStartup (run the Account setup first)");
            ctx.Require(settings, "SettingsScreen");
            ctx.Require(popups, PopupsPath);
            ctx.Require(consentBackground, ConsentBackgroundPath);
            ctx.Require(template, ConsentTitlePath + " [TMP_Text]");
            ctx.Require(allowButton, ConsentAllowButtonPath);
            ctx.Require(declineButton, ConsentDeclineButtonPath);
            ctx.Require(settingsBackground, SettingsBackgroundPath);
            ctx.Require(adPrivacyButton, AdPrivacyButtonPath);
            if (ctx.Problems > 0)
            {
                ctx.Log("Stopped: required objects are missing. Nothing was changed.");
                ctx.Flush();
                return ctx.Problems;
            }

            // 1. UsernamePrompt on the Account object.
            UsernamePrompt prompt = startup.GetComponent<UsernamePrompt>();
            if (prompt == null)
            {
                ctx.Change($"ADD     {PathOf(startup.transform)} + UsernamePrompt");
                if (apply)
                {
                    prompt = Undo.AddComponent<UsernamePrompt>(startup.gameObject);
                }
            }
            else
            {
                ctx.Log($"EXISTS  {PathOf(startup.transform)} [UsernamePrompt]");
            }

            ctx.Wire(prompt, "_navigation", navigation, PathOf(navigation.transform));
            ctx.Wire(startup, "_usernamePrompt", prompt, PathOf(startup.transform) + " [UsernamePrompt]");

            // 2. Username popup.
            UsernameScreen screen = BuildPopup(ctx, popups, consentBackground, template, allowButton, declineButton);
            string popupPath = PopupsPath + "/" + PopupName;
            if (screen != null || !apply)
            {
                Transform root = screen != null ? screen.transform : null;
                ctx.Wire(screen, "_currentNameText", Child<TMP_Text>(root, "CurrentNameText"), popupPath + "/CurrentNameText");
                ctx.Wire(screen, "_nameField", Child<TMP_InputField>(root, "NameField"), popupPath + "/NameField");
                ctx.Wire(screen, "_errorText", Child<TMP_Text>(root, "ErrorText"), popupPath + "/ErrorText");
                ctx.Wire(screen, "_saveButton", Child<UIButton>(root, "SaveButton"), popupPath + "/SaveButton");
                UIButton skip = Child<UIButton>(root, "SkipButton");
                ctx.Wire(screen, "_skipButton", skip, popupPath + "/SkipButton");
                ctx.Wire(screen, "_skipButtonLabel", skip != null ? skip.GetComponentInChildren<TMP_Text>(true) : null,
                    popupPath + "/SkipButton/Text (TMP)");
            }

            // 3. Change name button in Settings; the column is re-spaced only when the button is created.
            UIButton changeName = BuildChangeNameButton(ctx, settingsBackground, adPrivacyButton);
            ctx.Wire(settings, "_changeNameButton", changeName, SettingsBackgroundPath + "/" + ChangeNameButtonName);
            ctx.Wire(settings, "_usernamePrompt", prompt, PathOf(startup.transform) + " [UsernamePrompt]");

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

        private static UsernameScreen BuildPopup(Context ctx, Transform popups, Transform backgroundTemplate,
            TMP_Text template, Transform saveTemplate, Transform skipTemplate)
        {
            Transform existing = popups.Find(PopupName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return existing.GetComponent<UsernameScreen>();
            }

            string path = PathOf(popups) + "/" + PopupName;
            ctx.Change($"CREATE  {path} [UsernameScreen] (full screen, inactive; the layer activates it on push)");
            ctx.Change($"CREATE  {path}/BGImage: copy of {PathOf(backgroundTemplate)}, size {PopupBackgroundSize} at {PopupBackgroundPosition}");
            ctx.Change($"CREATE  {path}/TitleText \"Choose your name\" at y 230, font {template.font.name} {template.fontSize}");
            ctx.Change($"CREATE  {path}/CurrentNameText at y 165, font size {template.fontSize * 0.6f}");
            ctx.Change($"CREATE  {path}/NameField [TMP_InputField] {FieldSize} at y 80, placeholder \"Enter a name\"");
            ctx.Change($"CREATE  {path}/ErrorText at y 5, font size {template.fontSize * 0.5f}, red");
            ctx.Change($"CREATE  {path}/SaveButton: copy of {PathOf(saveTemplate)} (OnClick cleared), \"Save\" at y -85");
            ctx.Change($"CREATE  {path}/SkipButton: copy of {PathOf(skipTemplate)} (OnClick cleared), \"Skip\" at y -200");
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
            var screen = root.AddComponent<UsernameScreen>();

            GameObject background = Copy(backgroundTemplate, root.transform, "BGImage", PopupBackgroundPosition);
            ((RectTransform)background.transform).sizeDelta = PopupBackgroundSize;

            CreateText(root.transform, "TitleText", "Choose your name", template, 230f, TextSize, 1f, template.color);
            CreateText(root.transform, "CurrentNameText", string.Empty, template, 165f, TextSize, 0.6f, template.color);
            CreateInputField(root.transform, template);
            CreateText(root.transform, "ErrorText", string.Empty, template, 5f, TextSize, 0.5f, new Color(1f, 0.4f, 0.4f));
            CopyButton(saveTemplate, root.transform, "SaveButton", "Save", -85f);
            CopyButton(skipTemplate, root.transform, "SkipButton", "Skip", -200f);

            root.SetActive(false);
            return screen;
        }

        private static UIButton BuildChangeNameButton(Context ctx, Transform background, Transform template)
        {
            Transform existing = background.Find(ChangeNameButtonName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return existing.GetComponent<UIButton>();
            }

            var backgroundRect = (RectTransform)background;
            ctx.Change($"CREATE  {PathOf(background)}/{ChangeNameButtonName}: copy of {PathOf(template)} (OnClick cleared), \"Change name\"");
            ctx.Change($"RESIZE  {PathOf(background)} size {backgroundRect.sizeDelta} -> {SettingsBackgroundSize}, position {backgroundRect.anchoredPosition} -> {SettingsBackgroundPosition}");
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
            backgroundRect.anchoredPosition = SettingsBackgroundPosition;

            GameObject button = CopyButton(template, background, ChangeNameButtonName, "Change name", 0f);

            foreach ((string name, float y) in SettingsColumn)
            {
                Transform row = background.Find(name);
                if (row == null)
                {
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

        private static TMP_Text CreateText(Transform parent, string name, string text, TMP_Text template, float y,
            Vector2 size, float fontScale, Color color)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(gameObject, "Create " + name);
            gameObject.layer = parent.gameObject.layer;
            gameObject.transform.SetParent(parent, false);

            var rect = (RectTransform)gameObject.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = size;

            var label = gameObject.AddComponent<TextMeshProUGUI>();
            ApplyFont(label, template, fontScale);
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private static void CreateInputField(Transform parent, TMP_Text template)
        {
            GameObject field = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            Undo.RegisterCreatedObjectUndo(field, "Create NameField");
            field.name = "NameField";
            field.transform.SetParent(parent, false);
            foreach (Transform child in field.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = parent.gameObject.layer;
            }

            var rect = (RectTransform)field.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 80f);
            rect.sizeDelta = FieldSize;

            var input = field.GetComponent<TMP_InputField>();
            input.lineType = TMP_InputField.LineType.SingleLine;
            ApplyFont((TMP_Text)input.textComponent, template, 0.6f);
            input.textComponent.alignment = TextAlignmentOptions.Center;
            if (input.placeholder is TMP_Text placeholder)
            {
                ApplyFont(placeholder, template, 0.6f);
                placeholder.alignment = TextAlignmentOptions.Center;
                placeholder.text = "Enter a name";
            }
        }

        private static void ApplyFont(TMP_Text label, TMP_Text template, float fontScale)
        {
            label.font = template.font;
            label.fontSharedMaterial = template.fontSharedMaterial;
            label.fontSize = template.fontSize * fontScale;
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
