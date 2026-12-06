using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// For every "Stall X":
///   1. Adds (or reuses) the Jobs Description prefab under
///      Interaction Canvas, right after the "Jobs" object.
///   2. Fills these InteractionHandler fields:
///        m_jobDisplay          -> JobDisplay on the Jobs Description prefab
///        jobDescriptionFader   -> Fader on the Jobs Description prefab
///        jobFader              -> Fader on Interaction Canvas/Jobs
/// </summary>
public class JobDescriptionInserter : EditorWindow
{
    private const string JobsName = "Jobs";
    private const string DescriptionName = "Jobs Description";

    [SerializeField] private GameObject descriptionPrefab;
    [SerializeField] private bool resetTransform = true;
    [SerializeField] private bool applyScale = false;
    [SerializeField] private float descriptionScale = 0.005f;

    [MenuItem("Tools/Stalls/Job Description Inserter")]
    private static void OpenWindow()
    {
        GetWindow<JobDescriptionInserter>("Job Description Inserter");
    }

    private void OnGUI()
    {
        GUILayout.Label("Job Description Inserter",
            EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "For each Stall:\n" +
            "- Adds/reuses the Jobs Description prefab under " +
            "Interaction Canvas (right after 'Jobs'), removing " +
            "duplicates.\n" +
            "- Sets InteractionHandler: Job Display, Job Description " +
            "Fader and Job Fader.\n\n" +
            "Safe to run repeatedly.",
            MessageType.Info);

        descriptionPrefab = (GameObject)EditorGUILayout.ObjectField(
            "Jobs Description Prefab",
            descriptionPrefab,
            typeof(GameObject),
            false);

        resetTransform = EditorGUILayout.Toggle(
            "Reset Position/Rotation", resetTransform);

        applyScale = EditorGUILayout.Toggle("Apply Scale", applyScale);

        if (applyScale)
        {
            descriptionScale = EditorGUILayout.FloatField(
                "Scale", descriptionScale);
        }

        bool prefabValid = descriptionPrefab != null;

        if (prefabValid)
        {
            if (descriptionPrefab.GetComponent<Fader>() == null)
            {
                EditorGUILayout.HelpBox(
                    "Prefab root has no Fader component.",
                    MessageType.Error);
                prefabValid = false;
            }

            if (descriptionPrefab.GetComponent<JobDisplay>() == null)
            {
                EditorGUILayout.HelpBox(
                    "Prefab root has no JobDisplay component.",
                    MessageType.Error);
                prefabValid = false;
            }
        }

        EditorGUILayout.Space(10);

        GUI.enabled = prefabValid;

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

        GUI.enabled = true;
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
            $"Job Description Inserter: Processed '{scene.name}'. " +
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
            $"Job Description Inserter complete. Processed " +
            $"{processedScenes} scenes and updated {totalUpdated} stalls.");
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
                // Objects may be destroyed mid-loop (duplicate cleanup).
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

        Transform jobs = FindDirectChild(canvas, JobsName);

        // ---- 1. Find / create the Jobs Description instance ----
        List<Transform> existing = FindDescriptionInstances(canvas);
        Transform description = null;

        if (existing.Count > 0)
        {
            description = existing.Find(t => t.name == DescriptionName)
                          ?? existing[0];

            foreach (Transform dup in existing)
            {
                if (dup != description)
                    Undo.DestroyObjectImmediate(dup.gameObject);
            }
        }

        if (description == null)
        {
            GameObject instance =
                (GameObject)PrefabUtility.InstantiatePrefab(
                    descriptionPrefab, scene);

            if (instance == null)
            {
                Debug.LogError(
                    $"Failed to instantiate prefab for {label}.",
                    stall.gameObject);
                return false;
            }

            Undo.RegisterCreatedObjectUndo(
                instance, "Insert Jobs Description Prefab");

            instance.transform.SetParent(canvas, false);
            description = instance.transform;
        }

        // ---- 2. Transform setup ----
        if (resetTransform)
        {
            RectTransform rect = description.GetComponent<RectTransform>();

            if (rect != null)
            {
                rect.anchoredPosition3D = Vector3.zero;
                rect.localRotation = Quaternion.identity;
            }
            else
            {
                description.localPosition = Vector3.zero;
                description.localRotation = Quaternion.identity;
            }
        }

        if (applyScale)
            description.localScale = Vector3.one * descriptionScale;

        // Place directly after "Jobs" if it exists.
        if (jobs != null)
            description.SetSiblingIndex(jobs.GetSiblingIndex() + 1);

        EditorUtility.SetDirty(description.gameObject);

        // ---- 3. Wire up InteractionHandler ----
        InteractionHandler handler =
            stall.GetComponentInChildren<InteractionHandler>(true);

        if (handler == null)
        {
            Debug.LogWarning(
                $"{label}: no InteractionHandler found, prefab was " +
                "inserted but fields were not assigned.",
                stall.gameObject);
            return true;
        }

        JobDisplay display = description.GetComponent<JobDisplay>();
        Fader descriptionFader = description.GetComponent<Fader>();
        Fader jobFader = jobs != null ? jobs.GetComponent<Fader>() : null;

        SerializedObject so = new SerializedObject(handler);

        SetRef(so, "m_jobDisplay", display, label, handler);
        SetRef(so, "jobDescriptionFader", descriptionFader, label, handler);
        SetRef(so, "jobFader", jobFader, label, handler);

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(handler);

        return true;
    }

    // Matches any direct child of the canvas that is an instance of the
    // chosen prefab, or is named like it. "Jobs" is never matched here.
    private List<Transform> FindDescriptionInstances(Transform canvas)
    {
        List<Transform> result = new List<Transform>();

        for (int i = 0; i < canvas.childCount; i++)
        {
            Transform child = canvas.GetChild(i);

            bool nameMatch =
                child.name == DescriptionName ||
                child.name == descriptionPrefab.name;

            bool prefabMatch =
                PrefabUtility.GetCorrespondingObjectFromSource(
                    child.gameObject) == descriptionPrefab;

            if (nameMatch || prefabMatch)
                result.Add(child);
        }

        return result;
    }

    private static void SetRef(
        SerializedObject so, string field, Object value,
        string label, Object context)
    {
        SerializedProperty p = so.FindProperty(field);

        if (p == null)
        {
            Debug.LogWarning(
                $"{label}: field '{field}' not found on " +
                "InteractionHandler.", context);
            return;
        }

        if (value == null)
        {
            Debug.LogWarning(
                $"{label}: could not find a value for '{field}', " +
                "left unchanged.", context);
            return;
        }

        p.objectReferenceValue = value;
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