using System;
using System.Text;
using FlappyRevolver.UI;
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
    /// v2.2.4 scene wiring: the master volume slider and its label in the pause menu, and PauseScreen's reference to
    /// the slider. Built from existing sprites and the Paused text as placeholders to restyle.
    /// Idempotent: existing objects are found by path and kept (their layout is not touched), only missing
    /// objects and wrong references are changed. Dry run logs the changes without saving.
    /// Menu: Tools > Flappy Revolver > Setup. Batch mode:
    /// -executeMethod FlappyRevolver.EditorTools.VolumeSetup.RunBatch [-dryRun] (exit code 1 on problems).
    /// </summary>
    public static class VolumeSetup
    {
        private const string ScenePath = "Assets/Scenes/GameScene.unity";
        private const string LogPrefix = "[VolumeSetup]";

        private const string PausePanelPath = "Navigation/Canvas/PausePanel";
        private const string TemplateTextPath = PausePanelPath + "/PausedBanner/Pausedtxt";
        private const string TrackSpritePath = "Assets/Sprite/Square.png";
        private const string HandleSpritePath = "Assets/Sprite/Circle.png";

        private const string SliderName = "VolumeSlider";
        private const string LabelName = "VolumeLabel";

        // Above the Paused banner (100 high at y 0). The slider's height is also the handle's size.
        private static readonly Vector2 SliderPosition = new Vector2(0f, 130f);
        private static readonly Vector2 SliderSize = new Vector2(600f, 80f);
        private static readonly Vector2 LabelPosition = new Vector2(0f, 215f);
        private static readonly Vector2 LabelSize = new Vector2(450f, 60f);
        private const float LabelFontSize = 50f;
        private const float TrackHeight = 24f;

        private static readonly Color TrackColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        private static readonly Color FillColor = new Color(1f, 0.75f, 0.2f, 1f);

        [MenuItem("Tools/Flappy Revolver/Setup/Volume (Dry Run)")]
        private static void DryRunFromMenu() => RunFromMenu(apply: false);

        [MenuItem("Tools/Flappy Revolver/Setup/Volume")]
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
            Transform panel = FindPath(scene, PausePanelPath);
            PauseScreen screen = panel != null ? panel.GetComponent<PauseScreen>() : null;
            Transform text = FindPath(scene, TemplateTextPath);
            var trackSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TrackSpritePath);
            var handleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HandleSpritePath);

            ctx.Require(screen, PausePanelPath + " [PauseScreen]");
            ctx.Require(text != null ? text.GetComponent<TMP_Text>() : null, TemplateTextPath + " [TMP_Text]");
            ctx.Require(trackSprite, TrackSpritePath + " [Sprite]");
            ctx.Require(handleSprite, HandleSpritePath + " [Sprite]");
            if (ctx.Problems > 0)
            {
                ctx.Log("Stopped: required objects are missing. Nothing was changed.");
                ctx.Flush();
                return ctx.Problems;
            }

            BuildLabel(ctx, panel, text);
            Slider slider = BuildSlider(ctx, panel, trackSprite, handleSprite);
            ctx.Wire(screen, "_volumeSlider", slider, PausePanelPath + "/" + SliderName);

            if (apply && ctx.Problems > 0)
            {
                ctx.Log("Not saved because of the problems above. Reopen the scene without saving to discard the changes.");
            }
            else if (apply && ctx.Changes > 0)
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

        private static void BuildLabel(Context ctx, Transform panel, Transform template)
        {
            Transform existing = panel.Find(LabelName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                return;
            }

            ctx.Change($"CREATE  {PausePanelPath}/{LabelName}: copy of {TemplateTextPath}, \"Volume\", font size {LabelFontSize}, size {LabelSize} at {LabelPosition}");
            if (!ctx.Apply)
            {
                return;
            }

            GameObject copy = Object.Instantiate(template.gameObject, panel, false);
            Undo.RegisterCreatedObjectUndo(copy, "Create " + LabelName);
            copy.name = LabelName;
            Place((RectTransform)copy.transform, LabelPosition, LabelSize);

            var label = copy.GetComponent<TMP_Text>();
            label.text = "Volume";
            label.fontSize = LabelFontSize;
            label.raycastTarget = false;
        }

        private static Slider BuildSlider(Context ctx, Transform panel, Sprite trackSprite, Sprite handleSprite)
        {
            string path = PausePanelPath + "/" + SliderName;
            Transform existing = panel.Find(SliderName);
            if (existing != null)
            {
                ctx.Log($"EXISTS  {PathOf(existing)}");
                var found = existing.GetComponent<Slider>();
                ctx.Require(found, path + " [Slider]");
                return found;
            }

            ctx.Change($"CREATE  {path} [Slider] range 0..1, value 1, size {SliderSize} at {SliderPosition}");
            ctx.Change($"CREATE  {path}/Background [Image] sprite {TrackSpritePath}, color {TrackColor}, height {TrackHeight}, touch area {SliderSize.y} high");
            ctx.Change($"CREATE  {path}/Fill Area/Fill [Image] sprite {TrackSpritePath}, color {FillColor}, height {TrackHeight}");
            ctx.Change($"CREATE  {path}/Handle Slide Area/Handle [Image] sprite {HandleSpritePath}, size {SliderSize.y}x{SliderSize.y}");
            if (!ctx.Apply)
            {
                return null;
            }

            GameObject root = DefaultControls.CreateSlider(new DefaultControls.Resources
            {
                standard = trackSprite,
                background = trackSprite,
                knob = handleSprite,
            });
            Undo.RegisterCreatedObjectUndo(root, "Create " + SliderName);
            root.name = SliderName;
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = panel.gameObject.layer;
            }

            root.transform.SetParent(panel, false);
            Place((RectTransform)root.transform, SliderPosition, SliderSize);

            float handleSize = SliderSize.y;
            var slider = root.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            // The track is thin; negative padding makes the slider's full height touchable.
            var track = root.transform.Find("Background").GetComponent<Image>();
            track.color = TrackColor;
            float padding = -(SliderSize.y - TrackHeight) / 2f;
            track.raycastPadding = new Vector4(0f, padding, 0f, padding);
            StretchX(track.rectTransform, 0f, TrackHeight);

            // The fill ends at the handle's center, which travels half a handle inside each end of the track.
            StretchX((RectTransform)slider.fillRect.parent, handleSize, TrackHeight);
            slider.fillRect.GetComponent<Image>().color = FillColor;
            slider.fillRect.offsetMin = new Vector2(-handleSize / 2f, 0f);
            slider.fillRect.offsetMax = Vector2.zero;

            StretchX((RectTransform)slider.handleRect.parent, handleSize, handleSize);
            slider.handleRect.sizeDelta = new Vector2(handleSize, 0f);

            return slider;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // Full width of the parent minus widthInset, vertically centered.
        private static void StretchX(RectTransform rect, float widthInset, float height)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(-widthInset, height);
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
