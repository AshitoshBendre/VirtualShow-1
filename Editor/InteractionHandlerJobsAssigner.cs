using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// Auto-fills the Jobs related fields of InteractionHandler for every
/// "Stall X" in a scene, based on this hierarchy:
///
/// Stall X
///   Interaction Canvas
///     Panel                (Fader)  -> panelFader
///       Jobs / Jobs Panel  (Button) -> m_jobButton
///     Jobs                 (Fader)  -> jobFader
///       Listing                     -> jobListing (children = m_listingJobs)
///       Close              (Button) -> m_jobCloseButton
/// </summary>
public class InteractionHandlerJobsAssigner : EditorWindow
{
    [MenuItem("Tools/Stalls/Interaction Handler Jobs Assigner")]
    private static void OpenWindow()
    {
        GetWindow<InteractionHandlerJobsAssigner>("Jobs Assigner");
    }

    private void OnGUI()
    {
        GUILayout.Label("InteractionHandler Jobs Assigner",
            EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "Fills these InteractionHandler fields for each stall:\n" +
            "- Listing Jobs (all Buttons under Listing)\n" +
            "- Job Listing\n" +
            "- Job Button (Panel/Jobs)\n" +
            "- Job Close Button (Interaction Canvas/Jobs/Close)\n" +
            "- Panel Fader (Panel)\n" +
            "- Job Fader (Interaction Canvas/Jobs)\n\n" +
            "Safe to run repeatedly.",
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
            $"Jobs Assigner: Processed '{scene.name}'. " +
            $"Updated {count} stall(s).");
    }

    private void ProcessAllScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string originalScenePath = SceneManager.GetActiveScene().path;

        string[] sceneGuids = AssetDatabase.FindAssets(
            "t:Scene", new[] { "Assets" });

        int totalUpdated = 0;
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
                        totalUpdated += count;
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
            $"Jobs Assigner complete. Processed {processedScenes} " +
            $"scenes and updated {totalUpdated} stalls.");
    }

    private int ProcessScene(Scene scene)
    {
        int updated = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] all =
                root.GetComponentsInChildren<Transform>(true);

            foreach (Transform stall in all)
            {
                if (stall == null || !stall.name.StartsWith("Stall "))
                    continue;

                if (ProcessStall(stall, scene))
                    updated++;
            }
        }

        return updated;
    }

    private bool ProcessStall(Transform stall, Scene scene)
    {
        string label = $"'{stall.name}' in '{scene.name}'";

        Transform canvas = FindDirectChild(stall, "Interaction Canvas");
        if (canvas == null)
            return false;

        InteractionHandler handler =
            stall.GetComponentInChildren<InteractionHandler>(true);

        if (handler == null)
        {
            Debug.LogWarning(
                $"Skipped {label}: no InteractionHandler found.",
                stall.gameObject);
            return false;
        }

        Transform panel = FindDirectChild(canvas, "Panel");
        Transform jobsRoot = FindDirectChild(canvas, "Jobs");

        if (panel == null || jobsRoot == null)
        {
            Debug.LogWarning(
                $"Skipped {label}: Panel or Interaction Canvas/Jobs " +
                "not found.",
                stall.gameObject);
            return false;
        }

        Transform jobBtnT = FindDirectChild(panel, "Jobs")
                            ?? FindDirectChild(panel, "Jobs Panel");
        Transform listing = FindDirectChild(jobsRoot, "Listing");
        Transform closeT = FindDirectChild(jobsRoot, "Close");

        List<string> missing = new List<string>();
        if (jobBtnT == null) missing.Add("Panel/Jobs");
        if (listing == null) missing.Add("Jobs/Listing");
        if (closeT == null) missing.Add("Jobs/Close");

        Fader panelFader = panel.GetComponent<Fader>();
        Fader jobFader = jobsRoot.GetComponent<Fader>();
        if (panelFader == null) missing.Add("Fader on Panel");
        if (jobFader == null) missing.Add("Fader on Jobs");

        Button jobButton = jobBtnT != null
            ? GetButton(jobBtnT) : null;
        Button closeButton = closeT != null
            ? GetButton(closeT) : null;

        if (jobBtnT != null && jobButton == null)
            missing.Add("Button on Panel/Jobs");
        if (closeT != null && closeButton == null)
            missing.Add("Button on Jobs/Close");

        if (missing.Count > 0)
        {
            Debug.LogWarning(
                $"Skipped {label}: missing {string.Join(", ", missing)}.",
                stall.gameObject);
            return false;
        }

        // Collect listing buttons in hierarchy order.
        List<Button> listingButtons = new List<Button>();
        for (int i = 0; i < listing.childCount; i++)
        {
            Button b = listing.GetChild(i).GetComponent<Button>();
            if (b != null)
                listingButtons.Add(b);
        }

        // Write through SerializedObject so private fields, undo and
        // prefab overrides all work correctly.
        SerializedObject so = new SerializedObject(handler);

        SetRef(so, "jobListing", listing.gameObject);
        SetRef(so, "m_jobButton", jobButton);
        SetRef(so, "m_jobCloseButton", closeButton);
        SetRef(so, "panelFader", panelFader);
        SetRef(so, "jobFader", jobFader);

        SerializedProperty arr = so.FindProperty("m_listingJobs");
        if (arr != null)
        {
            arr.arraySize = listingButtons.Count;
            for (int i = 0; i < listingButtons.Count; i++)
{
                arr.GetArrayElementAtIndex(i).objectReferenceValue =
                    listingButtons[i];
            }
        }
        else
        {
            Debug.LogWarning(
                "Field 'm_listingJobs' not found on InteractionHandler.");
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(handler);

        return true;
    }

    private static void SetRef(
        SerializedObject so, string field, Object value)
    {
        SerializedProperty p = so.FindProperty(field);

        if (p == null)
        {
            Debug.LogWarning(
                $"Field '{field}' not found on InteractionHandler.");
            return;
        }

        p.objectReferenceValue = value;
    }

    private static Button GetButton(Transform t)
    {
        Button b = t.GetComponent<Button>();
        return b != null ? b : t.GetComponentInChildren<Button>(true);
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