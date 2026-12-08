using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using TrackedPoseDriver = UnityEngine.InputSystem.XR.TrackedPoseDriver;

/// <summary>
/// Лабораторная работа 1 — автоматическая настройка проекта Unity 6 под Android + ARCore.
/// Меню в Unity: Lab1 → 1 / 2 / 3.
/// </summary>
public static class Lab1Setup
{
    private const string Root = "Assets/Lab1";
    private const string MatDir = Root + "/Materials";
    private const string PrefabDir = Root + "/Prefabs";
    private const string SceneDir = Root + "/Scenes";
    private const string ScenePath = SceneDir + "/ARScene.unity";
    private const string ObjectPrefabPath = PrefabDir + "/Pavilion.prefab";
    private const string PlanePrefabPath = PrefabDir + "/ARPlaneVisual.prefab";
    private const string ApkPath = "Builds/Lab1AR.apk";

    // ------------------------------------------------------------------
    // 1. Настройки проекта
    // ------------------------------------------------------------------
    [MenuItem("Lab1/1. Настроить проект (Android + ARCore)", priority = 1)]
    public static void ConfigureProject()
    {
        // Переключение платформы на Android
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        NamedBuildTarget android = NamedBuildTarget.Android;

        PlayerSettings.companyName = "Minor";
        PlayerSettings.productName = "Lab1 AR";
        PlayerSettings.SetApplicationIdentifier(android, "com.minor.lab1ar");

        // Minimum API Level 24 (Android 7.0) — минимум для ARCore
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        // IL2CPP + ARM64
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        // Убираем Vulkan, оставляем только OpenGL ES 3
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        // Альбомная ориентация
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        // Классическая Activity вместо GameActivity — самый проверенный вариант для ARCore
        TrySetActivityEntryPoint();

        bool xrOk = TryEnableArCoreLoader();
        int urpCount = AddArBackgroundFeatureToUrp();

        AssetDatabase.SaveAssets();

        string msg = "Настройки Player применены (API 24, IL2CPP, ARM64, OpenGLES3, Landscape Left).\n\n" +
                     (xrOk
                         ? "ARCore включён в XR Plug-in Management (Android).\n"
                         : "ВНИМАНИЕ: ARCore не удалось включить автоматически. Открылось окно Project Settings → XR Plug-in Management: на вкладке Android поставь галочку ARCore.\n") +
                     $"\nAR Background Renderer Feature добавлен в URP-рендереры: {urpCount} шт.\n\n" +
                     "Дальше: Lab1 → 2. Создать AR-сцену.";
        Debug.Log("[Lab1] " + msg);
        EditorUtility.DisplayDialog("Lab1 — шаг 1", msg, "OK");
    }

    // ------------------------------------------------------------------
    // 2. Сцена и префабы
    // ------------------------------------------------------------------
    [MenuItem("Lab1/2. Создать AR-сцену и префабы", priority = 2)]
    public static void CreateScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(MatDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(SceneDir);

        GameObject objectPrefab = CreatePavilionPrefab();
        GameObject planePrefab = CreatePlanePrefab();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateDirectionalLight();
        CreateArSession();
        XROrigin origin = CreateXrOrigin();

        GameObject originGo = origin.gameObject;
        GetOrAdd<ARRaycastManager>(originGo);
        ARPlaneManager planeManager = GetOrAdd<ARPlaneManager>(originGo);
        SetPlanePrefab(planeManager, planePrefab);
        planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;

        TapToPlace tap = GetOrAdd<TapToPlace>(originGo);
        var so = new SerializedObject(tap);
        so.FindProperty("placeablePrefab").objectReferenceValue = objectPrefab;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = originGo;
        string msg = "Сцена создана: " + ScenePath + "\n" +
                     "Объект для размещения: " + ObjectPrefabPath + "\n\n" +
                     "Иерархия: Directional Light, AR Session, XR Origin (AR Plane Manager, AR Raycast Manager, TapToPlace) → Camera Offset → Main Camera (AR Camera Manager, AR Camera Background, Tracked Pose Driver).\n\n" +
                     "Дальше: Lab1 → 3. Собрать APK (или File → Build Profiles → Build).";
        Debug.Log("[Lab1] " + msg);
        EditorUtility.DisplayDialog("Lab1 — шаг 2", msg, "OK");
    }

    // ------------------------------------------------------------------
    // 3. Сборка
    // ------------------------------------------------------------------
    [MenuItem("Lab1/3. Собрать APK", priority = 3)]
    public static void BuildApk()
    {
        if (!File.Exists(ScenePath))
        {
            EditorUtility.DisplayDialog("Lab1", "Сначала выполни Lab1 → 2. Создать AR-сцену.", "OK");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
        EditorUserBuildSettings.buildAppBundle = false;

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);

        if (report.summary.result == BuildResult.Succeeded)
        {
            string full = Path.GetFullPath(ApkPath);
            Debug.Log($"[Lab1] APK собран: {full} ({report.summary.totalSize / (1024 * 1024)} МБ)");
            EditorUtility.RevealInFinder(full);
        }
        else
        {
            Debug.LogError($"[Lab1] Сборка не удалась: {report.summary.result}. Смотри ошибки в Console.");
        }
    }

    // ==================================================================
    // Вспомогательное: настройки
    // ==================================================================
    private static void TrySetActivityEntryPoint()
    {
        try
        {
            PropertyInfo prop = typeof(PlayerSettings.Android).GetProperty("applicationEntry", BindingFlags.Public | BindingFlags.Static);
            if (prop == null) return;
            object activity = Enum.Parse(prop.PropertyType, "Activity");
            prop.SetValue(null, activity);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Lab1] Не удалось выставить Application Entry Point = Activity: " + e.Message);
        }
    }

    /// <summary>Включает ARCore в XR Plug-in Management (через reflection, чтобы не зависеть от версии пакета).</summary>
    private static bool TryEnableArCoreLoader()
    {
        try
        {
            Type perBuildTarget = FindType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
            Type metadataStore = FindType("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore");
            if (perBuildTarget == null || metadataStore == null) return FailXr();

            MethodInfo forTarget = perBuildTarget.GetMethod("XRGeneralSettingsForBuildTarget", BindingFlags.Public | BindingFlags.Static);
            object general = forTarget?.Invoke(null, new object[] { BuildTargetGroup.Android });
            if (general == null) return FailXr();

            object manager = general.GetType().GetProperty("Manager")?.GetValue(general)
                             ?? general.GetType().GetProperty("AssignedSettings")?.GetValue(general);
            if (manager == null) return FailXr();

            MethodInfo assign = metadataStore.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == "AssignLoader" && m.GetParameters().Length == 3);
            if (assign == null) return FailXr();

            object result = assign.Invoke(null, new object[] { manager, "UnityEngine.XR.ARCore.ARCoreLoader", BuildTargetGroup.Android });

            // initManagerOnStart = true
            PropertyInfo initOnStart = general.GetType().GetProperty("InitManagerOnStart");
            if (initOnStart != null && initOnStart.CanWrite) initOnStart.SetValue(general, true);

            EditorUtility.SetDirty((UnityEngine.Object)general);
            EditorUtility.SetDirty((UnityEngine.Object)manager);
            return result is bool ok ? ok || IsArCoreAssigned(manager) : IsArCoreAssigned(manager);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Lab1] XR Plug-in Management: " + e);
            return FailXr();
        }
    }

    private static bool IsArCoreAssigned(object manager)
    {
        var loaders = manager.GetType().GetProperty("activeLoaders")?.GetValue(manager) as System.Collections.IEnumerable;
        if (loaders == null) return false;
        foreach (object l in loaders)
            if (l != null && l.GetType().Name == "ARCoreLoader") return true;
        return false;
    }

    private static bool FailXr()
    {
        SettingsService.OpenProjectSettings("Project/XR Plug-in Management");
        return false;
    }

    /// <summary>Без AR Background Renderer Feature в URP вместо видео с камеры будет чёрный экран.</summary>
    private static int AddArBackgroundFeatureToUrp()
    {
        Type featureType = FindType("UnityEngine.XR.ARFoundation.ARBackgroundRendererFeature");
        if (featureType == null)
        {
            Debug.LogWarning("[Lab1] ARBackgroundRendererFeature не найден — проверь, что установлен AR Foundation и проект на URP.");
            return 0;
        }

        FieldInfo mapField = typeof(ScriptableRendererData).GetField("m_RendererFeatureMap", BindingFlags.NonPublic | BindingFlags.Instance);
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (data == null) continue;
            if (data.rendererFeatures.Any(f => f != null && f.GetType() == featureType)) { count++; continue; }

            var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(featureType);
            feature.name = "ARBackgroundRendererFeature";
            AssetDatabase.AddObjectToAsset(feature, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);

            data.rendererFeatures.Add(feature);
            (mapField?.GetValue(data) as List<long>)?.Add(localId);
            data.SetDirty();
            EditorUtility.SetDirty(data);
            count++;
        }
        return count;
    }

    // ==================================================================
    // Вспомогательное: сцена
    // ==================================================================
    private static void CreateDirectionalLight()
    {
        var go = new GameObject("Directional Light");
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1f;
        light.color = new Color(1f, 0.97f, 0.92f);
        light.shadows = LightShadows.Hard; // для мобильного AR — жёсткие тени
        go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void CreateArSession()
    {
        var go = new GameObject("AR Session");
        go.AddComponent<ARSession>();
        go.AddComponent<ARInputManager>();
    }

    private static XROrigin CreateXrOrigin()
    {
        var originGo = new GameObject("XR Origin (Mobile AR)");
        var origin = originGo.AddComponent<XROrigin>();

        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(originGo.transform, false);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.transform.SetParent(offset.transform, false);

        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 20f;
        camGo.AddComponent<AudioListener>();

        camGo.AddComponent<ARCameraManager>();   // настройки камеры устройства, оценка освещения
        camGo.AddComponent<ARCameraBackground>(); // видеопоток камеры как фон

        var tpd = camGo.AddComponent<TrackedPoseDriver>(); // положение/поворот камеры по данным трекинга
        tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        tpd.positionInput = new InputActionProperty(MakeAction("Position", "Vector3",
            "<HandheldARInputDevice>/devicePosition", "<XRHMD>/centerEyePosition"));
        tpd.rotationInput = new InputActionProperty(MakeAction("Rotation", "Quaternion",
            "<HandheldARInputDevice>/deviceRotation", "<XRHMD>/centerEyeRotation"));
        tpd.trackingStateInput = new InputActionProperty(MakeAction("Tracking State", "Integer",
            "<HandheldARInputDevice>/trackingState", "<XRHMD>/trackingState"));

        origin.Camera = cam;
        origin.CameraFloorOffsetObject = offset;
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
        origin.CameraYOffset = 0f;
        return origin;
    }

    private static InputAction MakeAction(string name, string controlType, params string[] bindings)
    {
        var action = new InputAction(name, InputActionType.Value, expectedControlType: controlType);
        foreach (string b in bindings) action.AddBinding(b);
        return action;
    }

    // ==================================================================
    // Вспомогательное: префабы и материалы
    // ==================================================================

    /// <summary>
    /// Миниатюрный архитектурный объект — павильон-ротонда (~30 см в диаметре, ~34 см высотой).
    /// Pivot внизу, поэтому объект «стоит» на плоскости.
    /// </summary>
    private static GameObject CreatePavilionPrefab()
    {
        Material stone = LitMaterial("Pavilion_Stone", new Color(0.82f, 0.78f, 0.71f), 0f, 0.25f);
        Material marble = LitMaterial("Pavilion_Marble", new Color(0.96f, 0.95f, 0.93f), 0f, 0.55f);
        Material accent = LitMaterial("Pavilion_Roof", new Color(0.16f, 0.42f, 0.47f), 0.1f, 0.45f);
        Material gold = LitMaterial("Pavilion_Gold", new Color(0.95f, 0.74f, 0.32f), 0.85f, 0.7f);
        Material shadow = BlobShadowMaterial();

        var root = new GameObject("Pavilion");

        // Контактная тень — чтобы объект визуально «лежал» на реальной поверхности
        GameObject sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
        sh.name = "ContactShadow";
        StripCollider(sh);
        sh.transform.SetParent(root.transform, false);
        sh.transform.localPosition = new Vector3(0f, 0.001f, 0f);
        sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        sh.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
        var shR = sh.GetComponent<MeshRenderer>();
        shR.sharedMaterial = shadow;
        shR.shadowCastingMode = ShadowCastingMode.Off;
        shR.receiveShadows = false;

        // Ступенчатое основание (у Cylinder высота = 2 * scale.y)
        Part(root, PrimitiveType.Cylinder, "Base_Lower", new Vector3(0f, 0.01f, 0f), new Vector3(0.30f, 0.01f, 0.30f), stone);
        Part(root, PrimitiveType.Cylinder, "Base_Upper", new Vector3(0f, 0.03f, 0f), new Vector3(0.26f, 0.01f, 0.26f), stone);

        // Колоннада: 8 колонн с капителями
        const int columns = 8;
        const float radius = 0.105f;
        for (int i = 0; i < columns; i++)
        {
            float a = i * Mathf.PI * 2f / columns;
            var p = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            Part(root, PrimitiveType.Cylinder, $"Column_{i}", p + new Vector3(0f, 0.12f, 0f), new Vector3(0.018f, 0.08f, 0.018f), marble);
            Part(root, PrimitiveType.Cube, $"Capital_{i}", p + new Vector3(0f, 0.205f, 0f), new Vector3(0.03f, 0.01f, 0.03f), marble);
        }

        // Перекрытие, барабан, купол, шпиль
        Part(root, PrimitiveType.Cylinder, "Roof_Slab", new Vector3(0f, 0.22f, 0f), new Vector3(0.28f, 0.01f, 0.28f), stone);
        Part(root, PrimitiveType.Cylinder, "Roof_Drum", new Vector3(0f, 0.24f, 0f), new Vector3(0.21f, 0.01f, 0.21f), marble);
        Part(root, PrimitiveType.Sphere, "Dome", new Vector3(0f, 0.25f, 0f), new Vector3(0.19f, 0.08f, 0.19f), accent);
        Part(root, PrimitiveType.Cylinder, "Spire", new Vector3(0f, 0.31f, 0f), new Vector3(0.006f, 0.02f, 0.006f), gold);
        Part(root, PrimitiveType.Sphere, "Spire_Ball", new Vector3(0f, 0.335f, 0f), Vector3.one * 0.015f, gold);

        // Центральный элемент — постамент со сферой
        Part(root, PrimitiveType.Cube, "Pedestal", new Vector3(0f, 0.06f, 0f), new Vector3(0.04f, 0.04f, 0.04f), marble);
        Part(root, PrimitiveType.Sphere, "Orb", new Vector3(0f, 0.095f, 0f), Vector3.one * 0.03f, gold);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ObjectPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    /// <summary>Назначает префаб плоскости (имя свойства отличается в разных версиях AR Foundation).</summary>
    private static void SetPlanePrefab(ARPlaneManager manager, GameObject prefab)
    {
        foreach (string propName in new[] { "planePrefab", "trackablePrefab" })
        {
            PropertyInfo p = manager.GetType().GetProperty(propName, BindingFlags.Public | BindingFlags.Instance);
            if (p != null && p.CanWrite && p.PropertyType == typeof(GameObject))
            {
                p.SetValue(manager, prefab);
                return;
            }
        }
        var so = new SerializedObject(manager);
        foreach (string field in new[] { "m_PlanePrefab", "m_TrackablePrefab" })
        {
            SerializedProperty sp = so.FindProperty(field);
            if (sp != null)
            {
                sp.objectReferenceValue = prefab;
                so.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
        }
        Debug.LogWarning("[Lab1] Не удалось назначить Plane Prefab — перетащи ARPlaneVisual в поле AR Plane Manager вручную.");
    }

    private static GameObject CreatePlanePrefab()
    {
        Material fill = UnlitMaterial("ARPlane_Fill", new Color(1f, 1f, 1f, 0.18f), transparent: true);
        Material line = UnlitMaterial("ARPlane_Line", new Color(1f, 1f, 1f, 0.9f), transparent: true);

        var go = new GameObject("ARPlaneVisual");
        go.AddComponent<ARPlane>();
        go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = fill;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;

        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.widthMultiplier = 0.004f;
        lr.positionCount = 0;
        lr.sharedMaterial = line;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;

        go.AddComponent<ARPlaneMeshVisualizer>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PlanePrefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    private static void Part(GameObject parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        StripCollider(go);
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void StripCollider(GameObject go)
    {
        Collider c = go.GetComponent<Collider>();
        if (c != null) UnityEngine.Object.DestroyImmediate(c);
    }

    private static Material LitMaterial(string name, Color color, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material m = LoadOrCreateMaterial(name, shader);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material UnlitMaterial(string name, Color color, bool transparent, Texture2D tex = null)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
        Material m = LoadOrCreateMaterial(name, shader);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (tex != null)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }
        if (transparent) MakeTransparent(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void MakeTransparent(Material m)
    {
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // Transparent
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);     // Alpha
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    private static Material BlobShadowMaterial()
    {
        const string texPath = MatDir + "/BlobShadow.png";
        if (!File.Exists(texPath))
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * 0.55f;
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            if (AssetImporter.GetAtPath(texPath) is TextureImporter ti)
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
        }
        var shadowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        return UnlitMaterial("Pavilion_ContactShadow", Color.white, transparent: true, tex: shadowTex);
    }

    private static Material LoadOrCreateMaterial(string name, Shader shader)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        else if (m.shader != shader)
        {
            m.shader = shader;
        }
        return m;
    }

    // ==================================================================
    // Общие утилиты
    // ==================================================================
    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static Type FindType(string fullName)
    {
        foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = asm.GetType(fullName, false);
            if (t != null) return t;
        }
        return null;
    }
}
