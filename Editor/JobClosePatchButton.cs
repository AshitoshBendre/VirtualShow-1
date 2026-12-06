using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// For every "Stall X", patches the Close button of
/// Interaction Canvas/Jobs Description so its OnClick() contains:
///   1. Fader.FadeIn   -> Jobs Description (Fader)
///   2. Fader.FadeOut  -> Jobs (Fader)
///
/// Existing identical entries are detected and skipped, so running
/// this repeatedly never adds duplicates.
/// </summary>
public class JobClosePatchButton : EditorWindow
{
    private const string CanvasName = "Interaction Canvas";
    private const string JobsName = "Jobs";
    private const string DescriptionName = "Jobs Description";
    private const string CloseName = "Close";

    [MenuItem("Tools/Stalls/Job Close Patch Button")]
    private static void OpenWindow()
    {
        GetWindow<JobClosePatchButton>("Job Close Patch");
    }

    private void OnGUI()
    {
        GUILayout.Label("Job Close Patch Button",
            EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "Adds these OnClick() entries to the Close button of " +
            "Interaction Canvas/Jobs Description in every Stall:\n\n" +
            "1. Fader.FadeIn  -> Jobs Description (Fader)\n" +
            "2. Fader.FadeOut -> Jobs (Fader)\n\n" +
            "Entries that already exist are skipped, so it is safe " +
            "to run repeatedly.",
            MessageType.Info);

        EditorGUILayout.Space(10);

        if (GUILayout.Button("Process Current Scene",
                GUILayout.Height(35)))
        {
            ProcessCurrentScene();
        }

        if (GUILayout.Button("Process ALL Scenes in Assets",
                GUILayout.Height(35)))
        {
            ProcessAllScenes();
        }
    }

    private void ProcessCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("No valid loaded scene found.");
            return;
        }

        int count = ProcessScene(scene);

        if (count > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log(
            $"Job Close Patch: Processed '{scene.name}'. " +
            $"Patched {count} stall(s).");
    }

    private void ProcessAllScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string originalScenePath = SceneManager.GetActiveScene().path;

        string[] sceneGuids = AssetDatabase.FindAssets(
            "t:Scene", new[] { "Assets" });

        int totalPatched = 0;
        int processedScenes = 0;

        try
        {
            foreach (string guid in sceneGuids)
            {
                string scenePath = AssetDatabase.GUIDToAssetPath(guid);

                Scene scene = EditorSceneManager.OpenScene(
                    scenePath, OpenSceneMode.Single);

                if (!scene.IsValid() || !scene.isLoaded)
                    continue;

                int count = ProcessScene(scene);

                if (count > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);

                    if (EditorSceneManager.SaveScene(scene))
                        totalPatched += count;
                }

                processedScenes++;
            }
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalScenePath))
            {
                EditorSceneManager.OpenScene(
                    originalScenePath, OpenSceneMode.Single);
            }
        }

        AssetDatabase.SaveAssets();

        Debug.Log(
            $"Job Close Patch complete. Processed {processedScenes} " +
            $"scenes and patched {totalPatched} stalls.");
    }

    private int ProcessScene(Scene scene)
    {
        int patched = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] all =
                root.GetComponentsInChildren<Transform>(true);

            foreach (Transform stall in all)
            {
                if (stall == null || !stall.name.StartsWith("Stall "))
                    continue;

                if (PatchStall(stall, scene))
                    patched++;
            }
        }

        return patched;
    }

    // Returns true if any change was made.
    private bool PatchStall(Transform stall, Scene scene)
    {
        string label = $"'{stall.name}' in '{scene.name}'";

        Transform canvas = FindDirectChild(stall, CanvasName);
        if (canvas == null)
            return false;

        Transform jobs = FindDirectChild(canvas, JobsName);
        Transform description = FindDirectChild(canvas, DescriptionName);

        if (jobs == null || description == null)
        {
            Debug.LogWarning(
                $"Skipped {label}: '{JobsName}' or " +
                $"'{DescriptionName}' not found under {CanvasName}.",
                stall.gameObject);
            return false;
        }

        Fader jobsFader = jobs.GetComponent<Fader>();
        Fader descriptionFader = description.GetComponent<Fader>();

        Transform closeT = FindDirectChild(description, CloseName);
        Button closeButton = closeT != null
            ? closeT.GetComponent<Button>() : null;

        if (jobsFader == null || descriptionFader == null ||
            closeButton == null)
        {
            Debug.LogWarning(
                $"Skipped {label}: missing " +
                (jobsFader == null ? "Fader on Jobs, " : "") +
                (descriptionFader == null
                    ? "Fader on Jobs Description, " : "") +
                (closeButton == null
                    ? "Close Button on Jobs Description" : "") +
                ".",
                stall.gameObject);
            return false;
        }

        bool hasFadeIn = HasListener(
            closeButton.onClick, descriptionFader, "FadeIn");

        bool hasFadeOut = HasListener(
            closeButton.onClick, jobsFader, "FadeOut");

        if (hasFadeIn && hasFadeOut)
            return false;

        Undo.RecordObject(closeButton, "Patch Job Close Button");

        if (!hasFadeIn)
        {
            UnityEventTools.AddVoidPersistentListener(
                closeButton.onClick,
                new UnityAction(descriptionFader.FadeIn));
        }

        if (!hasFadeOut)
        {
            UnityEventTools.AddVoidPersistentListener(
                closeButton.onClick,
                new UnityAction(jobsFader.FadeOut));
        }

        // Required so the change is stored as an override when the
        // Close button belongs to a prefab instance.
        PrefabUtility.RecordPrefabInstancePropertyModifications(
            closeButton);

        EditorUtility.SetDirty(closeButton);

        return true;
    }

    private static bool HasListener(
        UnityEventBase evt, Object target, string methodName)
    {
        int count = evt.GetPersistentEventCount();

        for (int i = 0; i < count; i++)
        {
            if (evt.GetPersistentTarget(i) == target &&
                evt.GetPersistentMethodName(i) == methodName)
            {
                return true;
            }
        }

        return false;
    }

    private static Transform FindDirectChild(
        Transform parent, string childName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);

            if (child.name == childName)
                return child;
        }

        return null;
    }
}