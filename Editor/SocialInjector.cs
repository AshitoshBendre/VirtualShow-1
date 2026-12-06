using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;

/// <summary>
/// For every "Stall X":
///   1. Adds (or reuses) the Socials prefab under
///      Interaction Canvas/Panel, directly after "Pdf".
///   2. Fills these InteractionHandler fields from the Socials children:
///        m_FacebookButton  -> FaceBook
///        m_InstagramButton -> Instagram
///        m_LinkedInButton  -> LinkedIn
///        m_XButton         -> X
/// </summary>
public class SocialInjector : EditorWindow
{
    private const string CanvasName = "Interaction Canvas";
    private const string PanelName = "Panel";
    private const string PdfName = "Pdf";
    private const string SocialsName = "Socials";

    [SerializeField] private GameObject socialsPrefab;
    [SerializeField] private bool resetTransform = false;
    [SerializeField] private bool applyScale = false;
    [SerializeField] private float socialsScale = 1f;

    [MenuItem("Tools/Stalls/Social Injector")]
    private static void OpenWindow()
    {
        GetWindow<SocialInjector>("Social Injector");
    }

    private void OnGUI()
    {
        GUILayout.Label("Social Injector", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "For each Stall:\n" +
            "- Adds/reuses the Socials prefab under Interaction Canvas/" +
            "Panel (right after 'Pdf'), removing duplicates.\n" +
            "- InteractionHandler: assigns the Facebook, Instagram, " +
            "LinkedIn and X buttons from the Socials children.\n\n" +
            "Safe to run repeatedly. By default the prefab's own " +
            "position/scale are kept.",
            MessageType.Info);

        socialsPrefab = (GameObject)EditorGUILayout.ObjectField(
            "Socials Prefab", socialsPrefab, typeof(GameObject), false);

        resetTransform = EditorGUILayout.Toggle(
            "Reset Position/Rotation", resetTransform);

        applyScale = EditorGUILayout.Toggle("Apply Scale", applyScale);

        if (applyScale)
            socialsScale = EditorGUILayout.FloatField("Scale", socialsScale);

        bool valid = socialsPrefab != null;

        if (valid)
        {
            List<string> missing = GetMissingButtons(socialsPrefab.transform);

            if (missing.Count > 0)
            {
                EditorGUILayout.HelpBox(
                    "Prefab is missing buttons for: " +
                    string.Join(", ", missing) +
                    ". Expected children named FaceBook, Instagram, " +
                    "LinkedIn and X, each with a Button.",
                    MessageType.Error);
                valid = false;
            }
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
            $"Social Injector: Processed '{scene.name}'. " +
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
            $"Social Injector complete. Processed {processedScenes} " +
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

        Transform panel = FindDirectChild(canvas, PanelName);
        if (panel == null)
        {
            Debug.LogWarning(
                $"Skipped {label}: no '{PanelName}' under {CanvasName}.",
                stall.gameObject);
            return false;
        }

        // ---- 1. Find / create the Socials instance ----
        Transform socials = InsertOrReuse(panel, scene, label);
        if (socials == null)
            return false;

        Transform pdf = FindDirectChild(panel, PdfName);

        if (pdf != null)
            socials.SetSiblingIndex(pdf.GetSiblingIndex() + 1);
        else
        {
            Debug.LogWarning(
                $"{label}: no '{PdfName}' under Panel, Socials sibling " +
                "order left as is.", stall.gameObject);
        }

        // ---- 2. Wire up InteractionHandler ----
        InteractionHandler handler =
            stall.GetComponentInChildren<InteractionHandler>(true);

        if (handler == null)
        {
            Debug.LogWarning(
                $"{label}: no InteractionHandler found, prefab was " +
                "inserted but buttons were not assigned.",
                stall.gameObject);
            return true;
        }

        SerializedObject so = new SerializedObject(handler);

        SetRef(so, "m_FacebookButton",
            FindSocialButton(socials, "FaceBook"), label, handler);
        SetRef(so, "m_InstagramButton",
            FindSocialButton(socials, "Instagram"), label, handler);
        SetRef(so, "m_LinkedInButton",
            FindSocialButton(socials, "LinkedIn"), label, handler);
        SetRef(so, "m_XButton",
            FindSocialButton(socials, "X"), label, handler);

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(handler);

        return true;
    }

    private Transform InsertOrReuse(Transform panel, Scene scene, string label)
    {
        List<Transform> existing = new List<Transform>();

        for (int i = 0; i < panel.childCount; i++)
        {
            Transform child = panel.GetChild(i);

            bool nameMatch =
                child.name == SocialsName ||
                child.name == socialsPrefab.name;

            bool prefabMatch =
                PrefabUtility.GetCorrespondingObjectFromSource(
                    child.gameObject) == socialsPrefab;

            if (nameMatch || prefabMatch)
                existing.Add(child);
        }

        Transform result = null;

        if (existing.Count > 0)
        {
            result = existing.Find(t => t.name == SocialsName)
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
                (GameObject)PrefabUtility.InstantiatePrefab(
                    socialsPrefab, scene);

            if (instance == null)
            {
                Debug.LogError(
                    $"Failed to instantiate Socials for {label}.");
                return null;
            }

            Undo.RegisterCreatedObjectUndo(
                instance, "Insert Socials Prefab");

            instance.transform.SetParent(panel, false);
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
            result.localScale = Vector3.one * socialsScale;

        EditorUtility.SetDirty(result.gameObject);

        return result;
    }

    // Case-insensitive direct-child lookup, then returns its Button.
    private static Button FindSocialButton(Transform socials, string name)
    {
        for (int i = 0; i < socials.childCount; i++)
        {
            Transform child = socials.GetChild(i);

            if (string.Equals(child.name, name,
                    StringComparison.OrdinalIgnoreCase))
            {
                Button b = child.GetComponent<Button>();

                return b != null
                    ? b
                    : child.GetComponentInChildren<Button>(true);
            }
        }

        return null;
    }

    private static List<string> GetMissingButtons(Transform socials)
    {
        List<string> missing = new List<string>();

        if (FindSocialButton(socials, "FaceBook") == null)
            missing.Add("FaceBook");
        if (FindSocialButton(socials, "Instagram") == null)
            missing.Add("Instagram");
        if (FindSocialButton(socials, "LinkedIn") == null)
            missing.Add("LinkedIn");
        if (FindSocialButton(socials, "X") == null)
            missing.Add("X");

        return missing;
    }

    private static void SetRef(
        SerializedObject so, string field, UnityEngine.Object value,
        string label, UnityEngine.Object context)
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