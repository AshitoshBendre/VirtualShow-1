using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// For every "Stall X":
///   1. Adds (or reuses) the "Successfully Applied" and "Already Applied"
///      prefabs under Interaction Canvas, after "Jobs Description".
///   2. JobDisplay (on Jobs Description):
///        SuccessfullyAppliedFader -> Fader on Successfully Applied
///   3. InteractionHandler:
///        JobAlreadyAppliedFader   -> Fader on Already Applied
/// </summary>
public class AppliedPopupsSetup : EditorWindow
{
    private const string CanvasName = "Interaction Canvas";
    private const string JobsName = "Jobs";
    private const string DescriptionName = "Jobs Description";
    private const string SuccessName = "Successfully Applied";
    private const string AlreadyName = "Already Applied";

    [SerializeField] private GameObject successPrefab;
    [SerializeField] private GameObject alreadyAppliedPrefab;
    [SerializeField] private bool resetTransform = true;
    [SerializeField] private bool applyScale = false;
    [SerializeField] private float popupScale = 0.005f;

    [MenuItem("Tools/Stalls/Applied Popups Setup")]
    private static void OpenWindow()
    {
        GetWindow<AppliedPopupsSetup>("Applied Popups Setup");
    }

    private void OnGUI()
    {
        GUILayout.Label("Applied Popups Setup", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "For each Stall:\n" +
            "- Adds/reuses 'Successfully Applied' and 'Already Applied' " +
            "under Interaction Canvas (after 'Jobs Description'), " +
            "removing duplicates.\n" +
            "- JobDisplay: assigns Successfully Applied Fader.\n" +
            "- InteractionHandler: assigns Job Already Applied Fader.\n\n" +
            "Safe to run repeatedly.",
            MessageType.Info);

        successPrefab = (GameObject)EditorGUILayout.ObjectField(
            "Successfully Applied Prefab",
            successPrefab, typeof(GameObject), false);

        alreadyAppliedPrefab = (GameObject)EditorGUILayout.ObjectField(
            "Already Applied Prefab",
            alreadyAppliedPrefab, typeof(GameObject), false);

        resetTransform = EditorGUILayout.Toggle(
            "Reset Position/Rotation", resetTransform);

        applyScale = EditorGUILayout.Toggle("Apply Scale", applyScale);

        if (applyScale)
            popupScale = EditorGUILayout.FloatField("Scale", popupScale);

        bool valid = successPrefab != null && alreadyAppliedPrefab != null;

        if (valid && successPrefab == alreadyAppliedPrefab)
        {
            EditorGUILayout.HelpBox(
                "Both slots use the same prefab.", MessageType.Error);
            valid = false;
        }

        if (successPrefab != null &&
            successPrefab.GetComponent<Fader>() == null)
        {
            EditorGUILayout.HelpBox(
                "Successfully Applied prefab root has no Fader.",
                MessageType.Error);
            valid = false;
        }

        if (alreadyAppliedPrefab != null &&
            alreadyAppliedPrefab.GetComponent<Fader>() == null)
        {
            EditorGUILayout.HelpBox(
                "Already Applied prefab root has no Fader.",
                MessageType.Error);
            valid = false;
        }

        EditorGUILayout.Space(10);

        GUI.enabled = valid;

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
            $"Applied Popups Setup: Processed '{scene.name}'. " +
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
            $"Applied Popups Setup complete. Processed " +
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

        Transform canvas = FindDirectChild(stall, CanvasName);
        if (canvas == null)
            return false;

        Transform description = FindDirectChild(canvas, DescriptionName);
        Transform jobs = FindDirectChild(canvas, JobsName);

        // ---- 1. Insert / reuse both popups ----
        Transform success = InsertOrReuse(
            canvas, successPrefab, SuccessName, scene, label);

        Transform already = InsertOrReuse(
            canvas, alreadyAppliedPrefab, AlreadyName, scene, label);

        if (success == null || already == null)
            return false;

        // Order: Jobs, Jobs Description, Successfully Applied,
        //        Already Applied
        Transform anchor = description != null ? description : jobs;

        if (anchor != null)
        {
            success.SetSiblingIndex(anchor.GetSiblingIndex() + 1);
            already.SetSiblingIndex(success.GetSiblingIndex() + 1);
        }

        // ---- 2. JobDisplay.SuccessfullyAppliedFader ----
        Fader successFader = success.GetComponent<Fader>();
        Fader alreadyFader = already.GetComponent<Fader>();

        JobDisplay display = null;

        if (description != null)
        {
            display = description.GetComponent<JobDisplay>();

            if (display == null)
                display = description.GetComponentInChildren<JobDisplay>(true);
        }

        if (display != null)
        {
            SerializedObject soDisplay = new SerializedObject(display);

            SetRef(soDisplay, "SuccessfullyAppliedFader",
                successFader, label, display);

            soDisplay.ApplyModifiedProperties();
            EditorUtility.SetDirty(display);
        }
        else
        {
            Debug.LogWarning(
                $"{label}: no JobDisplay found under '{DescriptionName}', " +
                "Successfully Applied Fader was not assigned.",
                stall.gameObject);
        }

        // ---- 3. InteractionHandler.JobAlreadyAppliedFader ----
        InteractionHandler handler =
            stall.GetComponentInChildren<InteractionHandler>(true);

        if (handler != null)
        {
            SerializedObject soHandler = new SerializedObject(handler);

            SetRef(soHandler, "JobAlreadyAppliedFader",
                alreadyFader, label, handler);

            soHandler.ApplyModifiedProperties();
            EditorUtility.SetDirty(handler);
        }
        else
        {
            Debug.LogWarning(
                $"{label}: no InteractionHandler found, Job Already " +
                "Applied Fader was not assigned.",
                stall.gameObject);
        }

        return true;
    }

    // Finds an existing instance (by prefab source or name), removes
    // duplicates, or instantiates a new one under the canvas.
    private Transform InsertOrReuse(
        Transform canvas, GameObject prefab, string expectedName,
        Scene scene, string label)
    {
        List<Transform> existing = new List<Transform>();

        for (int i = 0; i < canvas.childCount; i++)
        {
            Transform child = canvas.GetChild(i);

            bool nameMatch =
                child.name == expectedName || child.name == prefab.name;

            bool prefabMatch =
                PrefabUtility.GetCorrespondingObjectFromSource(
                    child.gameObject) == prefab;

            if (nameMatch || prefabMatch)
                existing.Add(child);
        }

        Transform result = null;

        if (existing.Count > 0)
        {
            result = existing.Find(t => t.name == expectedName)
                     ?? existing[0];

            foreach (Transform dup in existing)
            {
                if (dup != result)
                    Undo.DestroyObjectImmediate(dup.gameObject);
            }
        }

        if (result == null)
        {
            GameObject instance =
                (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);

            if (instance == null)
            {
                Debug.LogError(
                    $"Failed to instantiate '{prefab.name}' for {label}.");
                return null;
            }

            Undo.RegisterCreatedObjectUndo(
                instance, "Insert " + expectedName + " Prefab");

            instance.transform.SetParent(canvas, false);
            result = instance.transform;
        }

        if (resetTransform)
        {
            RectTransform rect = result.GetComponent<RectTransform>();

            if (rect != null)
            {
                rect.anchoredPosition3D = Vector3.zero;
                rect.localRotation = Quaternion.identity;
            }
            else
            {
                result.localPosition = Vector3.zero;
                result.localRotation = Quaternion.identity;
            }
        }

        if (applyScale)
            result.localScale = Vector3.one * popupScale;

        EditorUtility.SetDirty(result.gameObject);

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
                $"{so.targetObject.GetType().Name}.", context);
            return;
        }

        if (value == null)
        {
            Debug.LogWarning(
                $"{label}: no value found for '{field}', left unchanged.",
                context);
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