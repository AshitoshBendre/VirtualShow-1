using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class JobsPrefabInserter : EditorWindow
{
    [SerializeField] private GameObject jobsPrefab;
    [SerializeField] private float jobsScale = 0.005f;

    [MenuItem("Tools/Stalls/Jobs Prefab Inserter")]
    private static void OpenWindow()
    {
        GetWindow<JobsPrefabInserter>("Jobs Inserter");
    }

    private void OnGUI()
    {
        GUILayout.Label("Stall Jobs Prefab Inserter",
            EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "Adds or updates Jobs under:\n" +
            "Stall -> Interaction Canvas -> Panel\n\n" +
            "Finds existing Jobs instances (named 'Jobs', 'Jobs Panel' " +
            "or any instance of the prefab), reuses one, removes " +
            "duplicates, places it between Pdf and Close, resets its " +
            "RectTransform position, and applies the chosen scale.",
            MessageType.Info);

        jobsPrefab = (GameObject)EditorGUILayout.ObjectField(
            "Jobs Prefab",
            jobsPrefab,
            typeof(GameObject),
            false);

        jobsScale = EditorGUILayout.FloatField(
            "Jobs Scale",
            jobsScale);

        EditorGUILayout.Space(10);

        GUI.enabled = jobsPrefab != null;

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
        if (jobsPrefab == null)
            return;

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
            $"Jobs Inserter: Processed scene '{scene.name}'. " +
            $"Updated {count} stall(s).");
    }

    private void ProcessAllScenes()
    {
        if (jobsPrefab == null)
            return;

        if (!EditorSceneManager
                .SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string originalScenePath =
            SceneManager.GetActiveScene().path;

        string[] sceneGuids = AssetDatabase.FindAssets(
            "t:Scene",
            new[] { "Assets" });

        List<string> scenePaths = new List<string>();

        foreach (string guid in sceneGuids)
        {
            scenePaths.Add(
                AssetDatabase.GUIDToAssetPath(guid));
        }

        int totalUpdated = 0;
        int processedScenes = 0;

        try
        {
            foreach (string scenePath in scenePaths)
            {
                Scene scene = EditorSceneManager.OpenScene(
                    scenePath,
                    OpenSceneMode.Single);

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
                    originalScenePath,
                    OpenSceneMode.Single);
            }
        }

        AssetDatabase.SaveAssets();

        Debug.Log(
            $"Jobs Inserter complete. Processed " +
            $"{processedScenes} scenes and updated " +
            $"{totalUpdated} stalls.");
    }

    private int ProcessScene(Scene scene)
    {
        int updated = 0;

        GameObject[] roots = scene.GetRootGameObjects();

        foreach (GameObject root in roots)
        {
            Transform[] allTransforms =
                root.GetComponentsInChildren<Transform>(true);

            foreach (Transform stall in allTransforms)
            {
                // Duplicates may be destroyed mid-loop.
                if (stall == null)
                    continue;

                if (!stall.name.StartsWith("Stall "))
                    continue;

                Transform canvas =
                    FindDirectChild(stall, "Interaction Canvas");

                if (canvas == null)
                    continue;

                Transform panel =
                    FindDirectChild(canvas, "Panel");

                if (panel == null)
                    continue;

                Transform pdf = FindDirectChild(panel, "Pdf");
                Transform close = FindDirectChild(panel, "Close");

                if (pdf == null || close == null)
                {
                    Debug.LogWarning(
                        $"Skipped '{stall.name}' in '{scene.name}': " +
                        "Pdf or Close was not found under Panel.",
                        stall.gameObject);

                    continue;
                }

                // Find any existing Jobs instance(s), however named.
                List<Transform> existing = FindJobsInstances(panel);
                Transform jobs = null;

                if (existing.Count > 0)
                {
                    // Keep the original "Jobs Panel" if present,
                    // otherwise keep the first one found.
                    jobs = existing.Find(t => t.name == "Jobs Panel")
                           ?? existing[0];

                    // Remove duplicates left over from earlier runs.
                    foreach (Transform dup in existing)
                    {
                        if (dup != jobs)
                        {
                            Undo.DestroyObjectImmediate(
                                dup.gameObject);
                        }
                    }
                }

                // Create Jobs only if none exists.
                if (jobs == null)
                {
                    GameObject instance =
                        (GameObject)PrefabUtility.InstantiatePrefab(
                            jobsPrefab, scene);

                    if (instance == null)
                    {
                        Debug.LogError(
                            $"Failed to instantiate Jobs for " +
                            $"{stall.name}.");

                        continue;
                    }

                    Undo.RegisterCreatedObjectUndo(
                        instance, "Insert Jobs Prefab");

                    instance.transform.SetParent(panel, false);

                    jobs = instance.transform;
                }

                // Consistent name so future runs always match.
                jobs.name = "Jobs";

                // Apply the chosen scale.
                jobs.localScale = Vector3.one * jobsScale;

                // Reset RectTransform position and rotation.
                RectTransform rect =
                    jobs.GetComponent<RectTransform>();

                if (rect != null)
                {
                    rect.anchoredPosition3D = Vector3.zero;
                    rect.localRotation = Quaternion.identity;
                }
                else
                {
                    jobs.localPosition = Vector3.zero;
                    jobs.localRotation = Quaternion.identity;

                    Debug.LogWarning(
                        $"Jobs under '{stall.name}' has no " +
                        "RectTransform.",
                        jobs.gameObject);
                }

                // Place Jobs directly after Pdf and before Close.
                jobs.SetSiblingIndex(pdf.GetSiblingIndex() + 1);

                EditorUtility.SetDirty(jobs.gameObject);

                updated++;
            }
        }

        return updated;
    }

    // Finds every direct child of Panel that is a Jobs instance:
    // named "Jobs" / "Jobs Panel" / prefab name, or a prefab instance
    // whose source is the chosen prefab.
    private List<Transform> FindJobsInstances(Transform panel)
    {
        List<Transform> result = new List<Transform>();

        for (int i = 0; i < panel.childCount; i++)
        {
            Transform child = panel.GetChild(i);

            bool nameMatch =
                child.name == "Jobs" ||
                child.name == "Jobs Panel" ||
                child.name == jobsPrefab.name;

            bool prefabMatch =
                PrefabUtility.GetCorrespondingObjectFromSource(
                    child.gameObject) == jobsPrefab;

            if (nameMatch || prefabMatch)
                result.Add(child);
        }

        return result;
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