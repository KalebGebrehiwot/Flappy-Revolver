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
    /// v2.1.1 scene wiring: adds the Account object (AccountStartup) and the Account row of the Settings panel
    /// (status text, sign-in button, switch-account hint), and wires their references.
    /// Idempotent: existing objects are found by path and kept (their layout is not touched), only missing
    /// objects and wrong references are changed. Dry run logs the changes without saving.
    /// Menu: Tools > Flappy Revolver > Setup. Batch mode:
    /// -executeMethod FlappyRevolver.EditorTools.AccountSetup.RunBatch [-dryRun] (exit code 1 on problems).
    /// </summary>
    public static class AccountSetup
    {
        private const string ScenePath = "Assets/Scenes/GameScene.unity";
        private const string LogPrefix = "[AccountSetup]";

        private const string AccountObjectName = "Account";
        private const string SettingsPanelPath = "Navigation/Canvas/SettingsPanel";
        private const string BackgroundPath = SettingsPanelPath + "/BGImage";
        private const string AdPrivacyButtonPath = BackgroundPath + "/AdPrivacyButton";

        private const string StatusTextName = "AccountStatusText";
        private const string SignInButtonName = "SignInButton";
        private const string HintName = "SwitchAccountHint";

        // Layout used only when the Account row is created. The panel background grows from 500x500 to 500x600
        // and moves up 60 so the existing buttons (y 66 and -88) keep their place under the new row.
        private static readonly Vector2 BackgroundSize = new Vector2(500f, 600f);
        private static readonly Vector2 BackgroundPosition = new Vector2(0f, 60f);
        private static readonly Vector2 StatusTextPosition = new Vector2(0f, 300f);
        private static readonly Vector2 StatusTextSize = new Vector2(440f, 60f);
        private static readonly Vector2 SignInSlotPosition = new Vector2(0f, 210f);
        private static readonly Vector2 HintSize = new Vector2(440f, 100f);
        private const float HintFontScale = 0.6f;

        private const string SignInLabel = "Sign in with Google Play Games";
        private const string HintText = "To use a different account, switch it in the Play Games app.";

        [MenuItem("Tools/Flappy Revolver/Setup/Account (Dry Run)")]
        private static void DryRunFromMenu() => RunFromMenu(apply: false);

        [MenuItem("Tools/Flappy Revolver/Setup/Account")]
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
            var log = new StringBuilder();
            log.AppendLine($"{LogPrefix} {(apply ? "APPLY" : "DRY RUN")} on {ScenePath}");
            Scene scene = SceneManager.GetActiveScene();
            int problems = 0;
            int changes = 0;

            // Required existing objects.
            AdConsentPrompt consentPrompt = FindInScene<AdConsentPrompt>(scene);
            Transform background = FindPath(scene, BackgroundPath);
            Transform adPrivacyButton = FindPath(scene, AdPrivacyButtonPath);
            Transform settingsPanel = FindPath(scene, SettingsPanelPath);
            SettingsScreen settings = settingsPanel != null ? settingsPanel.GetComponent<SettingsScreen>() : null;
            TMP_Text templateText = adPrivacyButton != null ? adPrivacyButton.GetComponentInChildren<TMP_Text>(true) : null;

            problems += Require(consentPrompt, "AdConsentPrompt component", log);
            problems += Require(background, BackgroundPath, log);
            problems += Require(adPrivacyButton, AdPrivacyButtonPath, log);
            problems += Require(settings, SettingsPanelPath + " [SettingsScreen]", log);
            problems += Require(templateText, AdPrivacyButtonPath + " text [TMP_Text]", log);
            if (problems > 0)
            {
                log.AppendLine($"{LogPrefix} Stopped: required objects are missing. Nothing was changed.");
                Debug.Log(log.ToString());
                return problems;
            }

            // 1. Account object with AccountStartup.
            AccountStartup startup = FindInScene<AccountStartup>(scene);
            if (startup == null)
            {
                changes++;
                log.AppendLine($"{LogPrefix} CREATE  {AccountObjectName} (scene root) + AccountStartup");
                if (apply)
                {
                    var accountObject = new GameObject(AccountObjectName);
                    SceneManager.MoveGameObjectToScene(accountObject, scene);
                    Undo.RegisterCreatedObjectUndo(accountObject, "Create Account");
                    startup = accountObject.AddComponent<AccountStartup>();
                }
            }
            else
            {
                log.AppendLine($"{LogPrefix} EXISTS  {PathOf(startup.transform)} [AccountStartup]");
            }

            changes += Wire(startup, "_consentPrompt", consentPrompt, AccountObjectName, apply, log);

            // 2. Account row in the Settings panel. Layout is set only when the row is first created.
            bool rowIsNew = background.Find(StatusTextName) == null && background.Find(SignInButtonName) == null
                && background.Find(HintName) == null;
            if (rowIsNew)
            {
                changes++;
                log.AppendLine($"{LogPrefix} RESIZE  {BackgroundPath} size {((RectTransform)background).sizeDelta} -> {BackgroundSize}, position {((RectTransform)background).anchoredPosition} -> {BackgroundPosition}");
                if (apply)
                {
                    var rect = (RectTransform)background;
                    Undo.RecordObject(rect, "Resize Settings background");
                    rect.sizeDelta = BackgroundSize;
                    rect.anchoredPosition = BackgroundPosition;
                }
            }

            TMP_Text statusText = FindOrCreateText(background, StatusTextName, "Not signed in", templateText,
                StatusTextPosition, StatusTextSize, 1f, apply, log, ref changes);
            UIButton signInButton = FindOrCreateSignInButton(background, adPrivacyButton, apply, log, ref changes);
            TMP_Text hint = FindOrCreateText(background, HintName, HintText, templateText,
                SignInSlotPosition, HintSize, HintFontScale, apply, log, ref changes);

            // 3. SettingsScreen references.
            string settingsPath = PathOf(settings.transform);
            changes += Wire(settings, "_accountStatusText", statusText, BackgroundPath + "/" + StatusTextName, apply, log);
            changes += Wire(settings, "_signInButton", signInButton, BackgroundPath + "/" + SignInButtonName, apply, log);
            changes += Wire(settings, "_switchAccountHint", hint != null ? hint.gameObject : null,
                BackgroundPath + "/" + HintName, apply, log);

            if (apply && changes > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene);
                log.AppendLine($"{LogPrefix} {(saved ? "Saved" : "ERROR: could not save")} {ScenePath}");
                if (!saved)
                {
                    problems++;
                }
            }

            log.AppendLine($"{LogPrefix} Done: {changes} change(s){(apply ? string.Empty : " planned")}, {problems} problem(s). Settings screen: {settingsPath}");
            Debug.Log(log.ToString());
            return problems;
        }

        private static TMP_Text FindOrCreateText(Transform parent, string name, string text, TMP_Text template,
            Vector2 position, Vector2 size, float fontScale, bool apply, StringBuilder log, ref int changes)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                log.AppendLine($"{LogPrefix} EXISTS  {PathOf(existing)}");
                return existing.GetComponent<TMP_Text>();
            }

            changes++;
            log.AppendLine($"{LogPrefix} CREATE  {PathOf(parent)}/{name} [TextMeshProUGUI] \"{text}\" at {position}, size {size}, font {template.font.name} {template.fontSize * fontScale}");
            if (!apply)
            {
                return null;
            }

            var gameObject = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(gameObject, "Create " + name);
            gameObject.layer = parent.gameObject.layer;
            gameObject.transform.SetParent(parent, false);

            var rect = (RectTransform)gameObject.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var label = gameObject.AddComponent<TextMeshProUGUI>();
            label.font = template.font;
            label.fontSharedMaterial = template.fontSharedMaterial;
            label.fontSize = template.fontSize * fontScale;
            label.color = template.color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private static UIButton FindOrCreateSignInButton(Transform parent, Transform template, bool apply,
            StringBuilder log, ref int changes)
        {
            Transform existing = parent.Find(SignInButtonName);
            if (existing != null)
            {
                log.AppendLine($"{LogPrefix} EXISTS  {PathOf(existing)}");
                return existing.GetComponent<UIButton>();
            }

            changes++;
            log.AppendLine($"{LogPrefix} CREATE  {PathOf(parent)}/{SignInButtonName}: copy of {PathOf(template)} (style kept, OnClick cleared), label \"{SignInLabel}\", at {SignInSlotPosition}");
            if (!apply)
            {
                return null;
            }

            GameObject copy = Object.Instantiate(template.gameObject, parent, false);
            Undo.RegisterCreatedObjectUndo(copy, "Create " + SignInButtonName);
            copy.name = SignInButtonName;
            ((RectTransform)copy.transform).anchoredPosition = SignInSlotPosition;

            var button = copy.GetComponent<UIButton>();
            var serialized = new SerializedObject(button);
            SerializedProperty calls = serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            if (calls != null)
            {
                calls.arraySize = 0;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            TMP_Text label = copy.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = SignInLabel;
            }

            return button;
        }

        private static int Wire(Object owner, string field, Object value, string valuePath, bool apply, StringBuilder log)
        {
            if (owner == null)
            {
                // Dry run: the owner doesn't exist yet and will be created.
                log.AppendLine($"{LogPrefix} WIRE    (new) .{field} -> {valuePath}");
                return 1;
            }

            var serialized = new SerializedObject(owner);
            SerializedProperty property = serialized.FindProperty(field);
            string ownerName = $"{owner.GetType().Name} ({PathOf(((Component)owner).transform)})";
            if (property == null)
            {
                log.AppendLine($"{LogPrefix} ERROR   {ownerName} has no field {field}");
                return 0;
            }

            if (value != null && property.objectReferenceValue == value)
            {
                log.AppendLine($"{LogPrefix} OK      {ownerName}.{field} -> {valuePath}");
                return 0;
            }

            log.AppendLine($"{LogPrefix} WIRE    {ownerName}.{field} -> {valuePath}");
            if (apply)
            {
                property.objectReferenceValue = value;
                serialized.ApplyModifiedProperties();
            }

            return 1;
        }

        private static int Require(Object value, string description, StringBuilder log)
        {
            if (value != null)
            {
                return 0;
            }

            log.AppendLine($"{LogPrefix} ERROR   missing {description}");
            return 1;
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
    }
}
