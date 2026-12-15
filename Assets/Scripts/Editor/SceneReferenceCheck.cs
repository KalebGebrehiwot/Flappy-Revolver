using System.Text;
using KalebGebrehiwot.UGUIExtension;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FlappyRevolver.EditorTools
{
    /// <summary>
    /// Checks the serialized references of the game's UI and ads components in GameScene:
    /// lists every reference with the scene path it points to, and reports empty or missing ones,
    /// screens whose CanvasGroup alpha is not 1, and plain Buttons left inside the navigation root.
    /// Also checks the game's UI prefabs that screens instantiate (<see cref="CheckedPrefabs"/>).
    /// Menu: Tools > Flappy Revolver > Check Scene References. Batch mode:
    /// -executeMethod FlappyRevolver.EditorTools.SceneReferenceCheck.RunBatch (exit code 1 on problems).
    /// </summary>
    public static class SceneReferenceCheck
    {
        private const string ScenePath = "Assets/Scenes/GameScene.unity";
        private const string LogPrefix = "[RefCheck]";

        // Prefabs instantiated at runtime, so not in the scene.
        private static readonly string[] CheckedPrefabs = { "Assets/Prefabs/UI/FriendRow.prefab", "Assets/Prefabs/UI/LeaderboardRow.prefab" };

        [MenuItem("Tools/Flappy Revolver/Check Scene References")]
        private static void RunFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int problems = Check();
            Debug.Log($"{LogPrefix} Done: {problems} problem(s).");
        }

        public static void RunBatch()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int problems = Check();
            Debug.Log($"{LogPrefix} Done: {problems} problem(s).");
            EditorApplication.Exit(problems == 0 ? 0 : 1);
        }

        private static int Check()
        {
            int problems = 0;
            Scene scene = SceneManager.GetActiveScene();
            var report = new StringBuilder();

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null)
                    {
                        continue; // Missing script; Unity reports these itself.
                    }

                    if (IsChecked(behaviour))
                    {
                        problems += CheckReferences(behaviour, report);
                    }

                    if (behaviour is UIScreen screen)
                    {
                        problems += CheckScreen(screen, report);
                    }
                }

                foreach (Button button in root.GetComponentsInChildren<Button>(true))
                {
                    if (!(button is UIButton) && button.GetComponentInParent<UINavigationManager>(true) != null)
                    {
                        report.AppendLine($"{LogPrefix} ERROR plain Button (not UIButton): {PathOf(button.transform)}");
                        problems++;
                    }
                }
            }

            foreach (string prefabPath in CheckedPrefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    report.AppendLine($"{LogPrefix} ERROR   prefab {prefabPath} not found");
                    problems++;
                    continue;
                }

                foreach (MonoBehaviour behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour != null && IsChecked(behaviour))
                    {
                        problems += CheckReferences(behaviour, report);
                    }
                }
            }

            Debug.Log(report.ToString());
            return problems;
        }

        private static bool IsChecked(MonoBehaviour behaviour)
        {
            System.Type type = behaviour.GetType();
            return (type.Namespace != null && type.Namespace.StartsWith("FlappyRevolver"))
                || type == typeof(UIManager)
                || type == typeof(AdsManager);
        }

        private static int CheckReferences(MonoBehaviour behaviour, StringBuilder report)
        {
            int problems = 0;
            string owner = $"{behaviour.GetType().Name} ({PathOf(behaviour.transform)})";
            var serialized = new SerializedObject(behaviour);
            SerializedProperty property = serialized.GetIterator();
            bool enterChildren = true;

            while (property.NextVisible(enterChildren))
            {
                enterChildren = property.propertyType != SerializedPropertyType.String;
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script")
                {
                    continue;
                }

                // Skip UnityEvent internals (targets of scene OnClick-style events) and optional package fields.
                if (property.propertyPath.Contains("m_PersistentCalls") || IsOptional(property.propertyPath))
                {
                    continue;
                }

                Object value = property.objectReferenceValue;
                if (value != null)
                {
                    report.AppendLine($"{LogPrefix} OK      {owner}.{property.propertyPath} -> {Describe(value)}");
                }
                else if (property.objectReferenceEntityIdValue.IsValid())
                {
                    report.AppendLine($"{LogPrefix} ERROR   {owner}.{property.propertyPath} -> MISSING or wrong type");
                    problems++;
                }
                else
                {
                    report.AppendLine($"{LogPrefix} ERROR   {owner}.{property.propertyPath} -> empty");
                    problems++;
                }
            }

            return problems;
        }

        // Fields that may stay empty: UIScreen's Default Selected (gamepad/keyboard focus only).
        private static bool IsOptional(string propertyPath)
        {
            return propertyPath == "_defaultSelected";
        }

        private static int CheckScreen(UIScreen screen, StringBuilder report)
        {
            CanvasGroup group = screen.GetComponent<CanvasGroup>();
            if (group != null && !Mathf.Approximately(group.alpha, 1f))
            {
                report.AppendLine($"{LogPrefix} ERROR   screen {PathOf(screen.transform)} has CanvasGroup alpha {group.alpha} (should be 1)");
                return 1;
            }

            if (group != null && (!group.interactable || !group.blocksRaycasts))
            {
                report.AppendLine($"{LogPrefix} ERROR   screen {PathOf(screen.transform)} has CanvasGroup Interactable/Blocks Raycasts off (should be on)");
                return 1;
            }

            return 0;
        }

        private static string Describe(Object value)
        {
            if (value is Component component)
            {
                return $"{PathOf(component.transform)} [{value.GetType().Name}]";
            }

            if (value is GameObject gameObject)
            {
                return $"{PathOf(gameObject.transform)} [GameObject]";
            }

            return $"{value.name} [{value.GetType().Name}]";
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
