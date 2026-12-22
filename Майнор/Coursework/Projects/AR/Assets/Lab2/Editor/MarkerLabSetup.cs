using System;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public static class MarkerLabSetup
{
    private const string Lab1Scene = "Assets/Lab1/Scenes/ARScene.unity";
    private const string Lab2Scene = "Assets/Lab2/Scenes/MarkerAR.unity";
    private const string Lab3Scene = "Assets/Lab3/Scenes/GestureAR.unity";
    private const string Marker = "Assets/Lab2/Marker/Northlight.png";
    private const string Library = "Assets/Lab2/Marker/NorthlightLibrary.asset";
    private const string Model = "Assets/Lab2/Models/YBot.fbx";
    private const string Mannequin = "Assets/Lab2/Prefabs/Mannequin.prefab";
    private const string Interactive = "Assets/Lab3/Prefabs/InteractiveMannequin.prefab";
    private const string MaterialPath = "Assets/Lab2/Models/Mannequin.mat";

    [MenuItem("Labs/AR/Create missing Lab 2 and Lab 3 scenes")]
    public static void GenerateFromMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            Generate();
    }

    public static void Generate()
    {
        var library = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(Library);
        if (!library)
        {
            var marker = AssetDatabase.LoadAssetAtPath<Texture2D>(Marker);
            if (!marker)
                throw new InvalidOperationException("The Northlight marker is missing.");

            library = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
            library.Add();
            library.SetName(0, "Northlight");
            library.SetTexture(0, marker, false);
            library.SetSpecifySize(0, true);
            library.SetSize(0, Vector2.one * 0.15f);
            AssetDatabase.CreateAsset(library, Library);
        }

        GameObject mannequin = AssetDatabase.LoadAssetAtPath<GameObject>(Mannequin);
        if (!mannequin)
            mannequin = CreateMannequin();

        CreateScene(Lab2Scene, library, mannequin);

        GameObject interactive = AssetDatabase.LoadAssetAtPath<GameObject>(Interactive);
        if (!interactive)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(mannequin);
            instance.name = "Interactive Mannequin";
            instance.AddComponent<ManipulateObject>();
            interactive = SavePrefab(instance, Interactive);
        }
        CreateScene(Lab3Scene, library, interactive);
        AssetDatabase.SaveAssets();
        Verify();
    }

    private static GameObject CreateMannequin()
    {
        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if (!modelAsset)
            throw new InvalidOperationException("YBot.fbx is missing.");

        var root = new GameObject("Mannequin");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
        var rig = model.GetComponentsInChildren<Transform>();
        var head = rig.FirstOrDefault(bone => bone.name.EndsWith("Head", StringComparison.OrdinalIgnoreCase));
        if (!head)
            throw new InvalidOperationException("YBot head bone could not be located.");

        var left = rig.FirstOrDefault(bone => bone.name.EndsWith("LeftShoulder", StringComparison.OrdinalIgnoreCase));
        var right = rig.FirstOrDefault(bone => bone.name.EndsWith("RightShoulder", StringComparison.OrdinalIgnoreCase));
        if (left && right)
        {
            Vector3 face = Vector3.Cross(right.position - left.position, Vector3.up);
            face.y = 0;
            if (face.sqrMagnitude > 0.000001f)
                model.transform.rotation = Quaternion.Inverse(Quaternion.LookRotation(face));
        }

        var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (renderers.Length == 0)
            throw new InvalidOperationException("YBot has no skinned mesh.");

        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        ApplyMannequinMaterials(renderers);
        float factor = 0.24f / bounds.size.y;
        model.transform.localScale *= factor;
        model.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * factor;

        var controller = root.AddComponent<MannequinHeadController>();
        var serialized = new SerializedObject(controller);
        serialized.FindProperty("headBone").objectReferenceValue = head;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return SavePrefab(root, Mannequin);
    }

    internal static void ApplyMannequinMaterials(SkinnedMeshRenderer[] renderers)
    {
        var body = CreateMaterial(MaterialPath, new Color(0.72f, 0.82f, 0.89f), 0.2f, 0.42f);
        body.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Lab2/Models/Satin.png"));
        body.SetTextureScale("_BaseMap", Vector2.one * 3);
        EditorUtility.SetDirty(body);
        var joints = CreateMaterial("Assets/Lab2/Models/Joints.mat", new Color(0.15f, 0.23f, 0.28f), 0.35f, 0.46f);
        foreach (var renderer in renderers)
        {
            var material = renderer.name == "Alpha_Joints" ? joints : body;
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
        }
    }

    private static Material CreateMaterial(string path, Color color, float metallic, float smoothness)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject SavePrefab(GameObject instance, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
        UnityEngine.Object.DestroyImmediate(instance);
        return prefab ? prefab : throw new InvalidOperationException($"Could not save {path}.");
    }

    private static void CreateScene(string path, XRReferenceImageLibrary library, GameObject prefab)
    {
        if (File.Exists(path))
            return;

        Scene scene = EditorSceneManager.OpenScene(Lab1Scene);
        var origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
        UnityEngine.Object.DestroyImmediate(origin.GetComponent<TapToPlace>());
        UnityEngine.Object.DestroyImmediate(origin.GetComponent<ARRaycastManager>());
        UnityEngine.Object.DestroyImmediate(origin.GetComponent<ARPlaneManager>());

        var manager = origin.gameObject.AddComponent<ARTrackedImageManager>();
        manager.referenceLibrary = library;
        manager.requestedMaxNumberOfMovingImages = 1;
        var tracker = origin.gameObject.AddComponent<ImageTracker>();
        var serialized = new SerializedObject(tracker);
        serialized.FindProperty("mannequinPrefab").objectReferenceValue = prefab;
        serialized.FindProperty("arCamera").objectReferenceValue = origin.Camera;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if (!EditorSceneManager.SaveScene(scene, path, true))
            throw new InvalidOperationException($"Could not save {path}.");
        EditorSceneManager.OpenScene(path);
    }

    [MenuItem("Labs/AR/Build Lab 2 APK")]
    public static void BuildLab2() => Build(Lab2Scene, "Marker AR", "com.minor.lab2ar", "Builds/Lab2AR.apk");

    [MenuItem("Labs/AR/Build Lab 3 APK")]
    public static void BuildLab3() => Build(Lab3Scene, "Gesture AR", "com.minor.lab3ar", "Builds/Lab3AR.apk");

    public static void BuildBoth()
    {
        BuildLab2();
        BuildLab3();
    }

    private static void Build(string scene, string title, string identifier, string path)
    {
        if (!File.Exists(scene) || EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Generate the lab scenes and switch the active build target to Android first.");

        string previousTitle = PlayerSettings.productName;
        string previousIdentifier = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
        bool previousBundle = EditorUserBuildSettings.buildAppBundle;
        try
        {
            PlayerSettings.productName = title;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, identifier);
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene }, target = BuildTarget.Android, locationPathName = path
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Build failed for {path}: {report.summary.result}");
        }
        finally
        {
            PlayerSettings.productName = previousTitle;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, previousIdentifier);
            EditorUserBuildSettings.buildAppBundle = previousBundle;
        }
    }

    private static void Verify()
    {
        Vector2 angles = MannequinHeadController.ClampLook(new Vector3(1, 2, 0), 55f, 25f);
        if (angles != new Vector2(-25f, 55f)
            || !Mathf.Approximately(ManipulateObject.PinchScale(1f, 100, 140, 0.5f, 2f), 1.4f)
            || ManipulateObject.PinchScale(1f, 100, 300, 0.5f, 2f) != 2f
            || ManipulateObject.PinchScale(1f, 100, 10, 0.5f, 2f) != 0.5f)
            throw new InvalidOperationException("Head or gesture math verification failed.");

        foreach (string path in new[] { Lab2Scene, Lab3Scene })
        {
            EditorSceneManager.OpenScene(path);
            var manager = UnityEngine.Object.FindFirstObjectByType<ARTrackedImageManager>();
            var library = manager?.referenceLibrary as XRReferenceImageLibrary;
            var tracker = UnityEngine.Object.FindFirstObjectByType<ImageTracker>();
            if (!library || library.count != 1 || library[0].size != Vector2.one * 0.15f || !tracker)
                throw new InvalidOperationException($"Invalid tracking configuration in {path}.");

            var serialized = new SerializedObject(tracker);
            var prefab = (GameObject)serialized.FindProperty("mannequinPrefab").objectReferenceValue;
            var camera = serialized.FindProperty("arCamera").objectReferenceValue;
            if (!camera || !prefab || !prefab.GetComponent<MannequinHeadController>()
                || (prefab.GetComponent<ManipulateObject>() != null) != (path == Lab3Scene))
                throw new InvalidOperationException($"Invalid camera or prefab in {path}.");
        }
        Debug.Log("[Marker Labs] Scenes, marker dimensions, head limits and pinch math verified.");
    }
}
