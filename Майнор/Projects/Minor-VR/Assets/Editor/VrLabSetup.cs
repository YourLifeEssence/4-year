using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

public static class VrLabSetup
{
    private const string SampleRoot = "Assets/Samples/XR Interaction Toolkit/3.1.2/";
    private const string StarterActions = SampleRoot + "Starter Assets/XRI Default Input Actions.inputactions";
    private const string Simulator = SampleRoot + "XR Device Simulator/XRDeviceSimulator/XR Device Simulator.prefab";
    private const int TeleportMask = 1;
    private const int GrabMask = 2;

    [MenuItem("Labs/VR/Create missing scenes")]
    private static void GenerateFromMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            Generate();
    }

    public static void Generate()
    {
        ConfigureOpenXR();

        for (int lab = 4; lab <= 6; lab++)
            CreateScene(lab);

        EditorBuildSettings.scenes = Enumerable.Range(4, 3)
            .Select(lab => new EditorBuildSettingsScene(ScenePath(lab), true)).ToArray();
        AssetDatabase.SaveAssets();
        Verify();
        EditorSceneManager.OpenScene(ScenePath(4));
    }

    public static string ScenePath(int lab)
    {
        string title = lab == 4 ? "TeleportWorkshop" : lab == 5 ? "GrabWorkshop" : "ControlWorkshop";
        return $"Assets/Lab0{lab}/Scenes/{title}.unity";
    }

    private static void ConfigureOpenXR()
    {
        const BuildTargetGroup group = BuildTargetGroup.Standalone;
        const string path = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
        var target = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
        if (!target)
        {
            Directory.CreateDirectory("Assets/XR");
            target = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(target, path);
        }

        EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, target, true);
        if (!target.SettingsForBuildTarget(group))
            target.CreateDefaultSettingsForBuildTarget(group);
        if (!target.ManagerSettingsForBuildTarget(group))
            target.CreateDefaultManagerSettingsForBuildTarget(group);

        var general = target.SettingsForBuildTarget(group);
        general.InitManagerOnStart = true;
        var manager = target.ManagerSettingsForBuildTarget(group);
        if (!manager.activeLoaders.Any(loader => loader is OpenXRLoader)
            && !XRPackageMetadataStore.AssignLoader(manager, typeof(OpenXRLoader).FullName, group))
            throw new InvalidOperationException("Could not enable the Standalone OpenXR loader.");

        FeatureHelpers.RefreshFeatures(group);
        var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        var mock = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, "com.unity.openxr.feature.mockruntime");
        var controllers = settings.GetFeature<OculusTouchControllerProfile>();
        if (!mock || !controllers)
            throw new InvalidOperationException("OpenXR mock runtime or controller profile could not be found.");
        mock.enabled = true;
        controllers.enabled = true;
        EditorUtility.SetDirty(mock);
        EditorUtility.SetDirty(controllers);
        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(general);
        AssetDatabase.SaveAssets();
    }

    private static void CreateScene(int lab)
    {
        string path = ScenePath(lab);
        if (File.Exists(path))
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var manager = new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        var origin = new GameObject("XR Origin (VR)").AddComponent<XROrigin>();
        var offset = new GameObject("Camera Offset").transform;
        offset.SetParent(origin.transform, false);
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.SetParent(offset, false);
        camera.nearClipPlane = 0.05f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.10f, 0.17f, 0.22f);
        origin.Camera = camera;
        origin.CameraFloorOffsetObject = offset.gameObject;
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
        origin.CameraYOffset = 1.62f;
        offset.localPosition = Vector3.up * origin.CameraYOffset;

        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(StarterActions);
        BindPose(camera.gameObject, actions, "XRI Head");
        origin.gameObject.AddComponent<InputActionManager>().actionAssets = new List<InputActionAsset> { actions };
        origin.gameObject.AddComponent<XRBodyTransformer>().xrOrigin = origin;
        var mediator = origin.gameObject.AddComponent<LocomotionMediator>();
        var teleport = origin.gameObject.AddComponent<TeleportationProvider>();
        teleport.mediator = mediator;

        var rayMaterial = MaterialAsset("Ray", Color.white, true);
        CreateController(offset, actions, manager, rayMaterial, true, lab);
        CreateController(offset, actions, manager, rayMaterial, false, lab);
        var simulator = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Simulator));
        simulator.GetComponent<XRDeviceSimulator>().cameraTransform = camera.transform;
        AddSimulatorPoseBindings(simulator, scene.GetRootGameObjects());

        if (lab == 6)
        {
            var input = new GameObject("Event System", typeof(EventSystem), typeof(XRUIInputModule))
                .GetComponent<XRUIInputModule>();
            input.enableMouseInput = false;
            input.enableTouchInput = false;
            input.enableXRInput = true;
        }

        CreateWorkshop(lab, manager, teleport, camera);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if (!EditorSceneManager.SaveScene(scene, path))
            throw new InvalidOperationException($"Could not save {path}.");
    }

    [MenuItem("Labs/VR/Apply simulator pose bindings")]
    private static void UpdateSimulatorPoseBindings()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        for (int lab = 4; lab <= 6; lab++)
        {
            string path = ScenePath(lab);
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            var roots = scene.GetRootGameObjects();
            var simulator = roots.Select(root => root.GetComponent<XRDeviceSimulator>()).First(value => value);
            if (AddSimulatorPoseBindings(simulator.gameObject, roots))
                EditorSceneManager.SaveScene(scene);

            if (!wasOpen)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static bool AddSimulatorPoseBindings(GameObject simulator, IEnumerable<GameObject> roots)
    {
        if (simulator.GetComponent<WorkshopSimulatorPose>())
            return false;

        var drivers = roots.SelectMany(root => root.GetComponentsInChildren<TrackedPoseDriver>(true)).ToArray();
        var pose = simulator.AddComponent<WorkshopSimulatorPose>();
        pose.Configure(
            drivers.Single(driver => driver.GetComponent<Camera>()),
            drivers.Single(driver => driver.name == "Left Controller"),
            drivers.Single(driver => driver.name == "Right Controller"));
        return true;
    }


    private static void BindPose(GameObject item, InputActionAsset actions, string map)
    {
        var driver = item.AddComponent<TrackedPoseDriver>();
        driver.positionInput = new InputActionProperty(ActionReference(actions, map + "/Position"));
        driver.rotationInput = new InputActionProperty(ActionReference(actions, map + "/Rotation"));
        driver.trackingStateInput = new InputActionProperty(ActionReference(actions, map + "/Tracking State"));
    }

    private static InputActionReference ActionReference(InputActionAsset actions, string path)
    {
        InputAction action = actions.FindAction(path, true);
        return AssetDatabase.LoadAllAssetsAtPath(StarterActions).OfType<InputActionReference>()
            .First(reference => reference.action?.id == action.id);
    }

    private static void CreateController(Transform offset, InputActionAsset actions, XRInteractionManager manager,
        Material rayMaterial, bool left, int lab)
    {
        string side = left ? "Left" : "Right";
        var hand = new GameObject(side + " Controller");
        hand.transform.SetParent(offset, false);
        hand.transform.localPosition = new Vector3(left ? -0.23f : 0.23f, -0.25f, 0.35f);
        BindPose(hand, actions, "XRI " + side);

        var controller = Primitive(PrimitiveType.Sphere, "Controller Visual", Vector3.zero,
            new Vector3(0.075f, 0.075f, 0.125f),
            MaterialAsset(left ? "Turquoise" : "Amber", left ? Hex("#26B7B0") : Hex("#F9A74E")));
        controller.transform.SetParent(hand.transform, false);
        UnityEngine.Object.DestroyImmediate(controller.GetComponent<Collider>());

        var rayObject = new GameObject("Ray", typeof(LineRenderer));
        rayObject.transform.SetParent(hand.transform, false);
        rayObject.GetComponent<LineRenderer>().sharedMaterial = rayMaterial;
        var ray = rayObject.AddComponent<XRRayInteractor>();
        ray.interactionManager = manager;
        ray.interactionLayers = TeleportMask;
        ray.maxRaycastDistance = 16f;
        ray.enableUIInteraction = lab == 6;
        ray.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction;
        var select = new InputAction("Teleport Select", InputActionType.Button, $"<XRController>{{{side}Hand}}/primaryButton");
        if (!left)
            select.AddBinding("<Keyboard>/f");
        ray.selectInput.inputActionPerformed = select;
        if (lab == 6)
        {
            ray.uiPressInput.inputActionReferencePerformed = ActionReference(actions, $"XRI {side} Interaction/UI Press");
            ray.uiPressInput.inputActionReferenceValue = ActionReference(actions, $"XRI {side} Interaction/UI Press Value");
        }

        var line = rayObject.AddComponent<XRInteractorLineVisual>();
        line.lineWidth = 0.012f;
        line.overrideInteractorLineLength = true;
        line.lineLength = 12f;
        line.stopLineAtFirstRaycastHit = true;
        line.validColorGradient = Gradient(Hex("#5BF5C9"), 0.95f);
        line.invalidColorGradient = Gradient(Hex("#F9A74E"), 0.55f);

        if (lab >= 5)
        {
            var grip = new GameObject("Direct Grip", typeof(SphereCollider), typeof(Rigidbody));
            grip.transform.SetParent(hand.transform, false);
            grip.transform.localPosition = Vector3.forward * 0.045f;
            grip.GetComponent<SphereCollider>().isTrigger = true;
            grip.GetComponent<SphereCollider>().radius = 0.105f;
            grip.GetComponent<Rigidbody>().isKinematic = true;
            var direct = grip.AddComponent<XRDirectInteractor>();
            direct.interactionManager = manager;
            direct.interactionLayers = GrabMask;
            direct.selectInput.inputActionReferencePerformed = ActionReference(actions, $"XRI {side} Interaction/Select");
            direct.selectInput.inputActionReferenceValue = ActionReference(actions, $"XRI {side} Interaction/Select Value");
        }
    }

    private static void CreateWorkshop(int lab, XRInteractionManager manager, TeleportationProvider teleport, Camera camera)
    {
        var floorMat = MaterialAsset("Slate", Hex("#314552"));
        var wallMat = MaterialAsset("Deep Blue", Hex("#263B47"));
        var deckMat = MaterialAsset("Deck", Hex("#28736D"));
        var trimMat = MaterialAsset("Ice", Hex("#9BC8C6"));
        var light = new GameObject("Workshop Sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.35f;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(54, -31, 0);
        RenderSettings.ambientLight = Hex("#849AA2");

        Surface("Floor", new Vector3(0, -0.14f, 3), new Vector3(10, 0.28f, 10), floorMat, manager, teleport);
        Surface("West Platform", new Vector3(-2.6f, 0.17f, 3.2f), new Vector3(2.6f, 0.34f, 2.4f), deckMat, manager, teleport);
        Surface("East Platform", new Vector3(2.7f, 0.36f, 4.2f), new Vector3(2.5f, 0.72f, 2.4f), deckMat, manager, teleport);
        Surface("Far Platform", new Vector3(0, 0.27f, 6), new Vector3(2.2f, 0.54f, 1.7f), deckMat, manager, teleport);
        Primitive(PrimitiveType.Cube, "End Wall", new Vector3(0, 1.3f, 7.7f), new Vector3(10, 2.6f, 0.3f), wallMat);
        Primitive(PrimitiveType.Cube, "West Wall", new Vector3(-5f, 1.3f, 3), new Vector3(0.3f, 2.6f, 9.5f), wallMat);
        Primitive(PrimitiveType.Cube, "East Wall", new Vector3(5f, 1.3f, 3), new Vector3(0.3f, 2.6f, 9.5f), wallMat);
        Primitive(PrimitiveType.Cube, "Wall Stripe", new Vector3(0, 2.15f, 7.53f), new Vector3(9.2f, 0.045f, 0.02f), trimMat);

        if (lab < 6)
        {
            var sign = WorldCanvas("Workshop Instructions", new Vector3(-0.15f, 1.72f, 4.1f), 640, 205, 0.0039f);
            AddText(sign.transform, "NORTHLIGHT XR", new Vector2(0, 53), new Vector2(630, 67), 54, FontStyle.Bold);
            string instructions = lab == 4 ? "Aim at a platform. Press F to teleport."
                : "Press 3, then move with WASD / Q E.\nWhen an object glows, hold G to grab.";
            AddText(sign.transform, instructions, new Vector2(0, -26), new Vector2(620, lab == 5 ? 72 : 55), 27);
        }

        if (lab < 5)
            return;

        Primitive(PrimitiveType.Cube, "Workbench Top", new Vector3(0, 0.97f, 0.9f), new Vector3(1.35f, 0.13f, 0.58f), trimMat);
        Primitive(PrimitiveType.Cube, "Workbench Base", new Vector3(0, 0.45f, 0.9f), new Vector3(1.15f, 0.90f, 0.47f), wallMat);
        var cube = Grabbable(PrimitiveType.Cube, "Cube", new Vector3(-0.29f, 1.145f, 0.80f), deckMat, manager);
        var sphere = Grabbable(PrimitiveType.Sphere, "Sphere", new Vector3(0.29f, 1.145f, 0.80f),
            MaterialAsset("Amber", Hex("#F9A74E")), manager);
        if (lab == 6)
            CreatePanel(camera, cube, sphere);
    }

    private static void Surface(string name, Vector3 position, Vector3 scale, Material material,
        XRInteractionManager manager, TeleportationProvider teleport)
    {
        var surface = Primitive(PrimitiveType.Cube, name, position, scale, material);
        var area = surface.AddComponent<TeleportationArea>();
        area.interactionManager = manager;
        area.interactionLayers = TeleportMask;
        area.teleportationProvider = teleport;
        area.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectEntered;
        area.matchOrientation = MatchOrientation.WorldSpaceUp;
        area.filterSelectionByHitNormal = true;
        area.upNormalToleranceDegrees = 25f;
    }

    private static XRGrabInteractable Grabbable(PrimitiveType type, string name, Vector3 position,
        Material material, XRInteractionManager manager)
    {
        var prop = Primitive(type, name, position, Vector3.one * 0.22f, material);
        var body = prop.AddComponent<Rigidbody>();
        body.mass = 0.35f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var grab = prop.AddComponent<XRGrabInteractable>();
        grab.interactionManager = manager;
        grab.interactionLayers = GrabMask;
        grab.useDynamicAttach = true;
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        prop.AddComponent<HighlightOnHover>().Configure(prop.GetComponent<Renderer>(),
            MaterialAsset("Hovered", Hex("#69F4CF")), MaterialAsset("Held", Hex("#F6DD69")));
        return grab;
    }

    private static void CreatePanel(Camera camera, params XRGrabInteractable[] items)
    {
        var blue = MaterialAsset("Beacon Blue", Hex("#24BFED"), true);
        var amber = MaterialAsset("Beacon Amber", Hex("#F6A44C"), true);
        var beacon = Primitive(PrimitiveType.Sphere, "Beacon", new Vector3(-0.95f, 1.60f, 2.4f),
            Vector3.one * 0.29f, blue);
        UnityEngine.Object.DestroyImmediate(beacon.GetComponent<Collider>());
        var light = beacon.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = blue.color;
        light.intensity = 0.8f;
        light.range = 2.45f;

        var panel = WorldCanvas("Workshop Controls", new Vector3(0.68f, 1.52f, 2.60f), 610, 455, 0.003f);
        panel.worldCamera = camera;
        panel.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
        panel.gameObject.AddComponent<Image>().color = Hex("#122935");
        var status = AddText(panel.transform, "Beacon on", new Vector2(0, -179), new Vector2(540, 47), 27);
        AddText(panel.transform, "WORKSHOP CONTROLS", new Vector2(0, 165), new Vector2(560, 60), 38, FontStyle.Bold);

        var controls = panel.gameObject.AddComponent<WorkshopPanel>();
        controls.Configure(beacon, beacon.GetComponent<Renderer>(), light, blue, amber, items, status);
        AddButton(panel.transform, "Toggle beacon", 76, controls.ToggleBeacon);
        AddButton(panel.transform, "Switch beacon color", -9, controls.SwitchColor);
        AddButton(panel.transform, "Reset objects", -94, controls.ResetObjects);
    }

    private static Canvas WorldCanvas(string name, Vector3 position, int width, int height, float scale)
    {
        var canvas = new GameObject(name, typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.transform.position = position;
        canvas.transform.localScale = Vector3.one * scale;
        ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
        return canvas;
    }

    private static Text AddText(Transform parent, string label, Vector2 position, Vector2 size, int fontSize,
        FontStyle style = FontStyle.Normal)
    {
        var rect = Rect(label, parent, position, size);
        var text = rect.gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = label;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Hex("#EDF9F8");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.raycastTarget = false;
        return text;
    }

    private static void AddButton(Transform parent, string label, int y, UnityEngine.Events.UnityAction action)
    {
        var rect = Rect(label, parent, new Vector2(0, y), new Vector2(504, 64));
        var image = rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Hex("#235463");
        colors.highlightedColor = Hex("#327E89");
        colors.pressedColor = Hex("#126475");
        colors.selectedColor = Hex("#327E89");
        button.colors = colors;
        AddText(rect, label, Vector2.zero, rect.sizeDelta, 30, FontStyle.Bold);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static GameObject Primitive(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material)
    {
        var item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        item.GetComponent<Renderer>().sharedMaterial = material;
        return item;
    }

    private static Material MaterialAsset(string name, Color color, bool unlit = false)
    {
        string path = $"Assets/Lab04/Materials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material)
            return material;

        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string shader = unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit";
        material = new Material(Shader.Find(shader));
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    private static Gradient Gradient(Color color, float alpha)
    {
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) },
            new[] { new GradientAlphaKey(alpha, 0), new GradientAlphaKey(alpha, 1) });
        return gradient;
    }

    private static void Verify()
    {
        for (int lab = 4; lab <= 6; lab++)
        {
            EditorSceneManager.OpenScene(ScenePath(lab));
            if (UnityEngine.Object.FindObjectsByType<TeleportationArea>(FindObjectsSortMode.None).Length != 4
                || UnityEngine.Object.FindObjectsByType<XRRayInteractor>(FindObjectsSortMode.None).Length != 2
                || !UnityEngine.Object.FindFirstObjectByType<XRDeviceSimulator>())
                throw new InvalidOperationException($"Missing teleport setup in Lab {lab}.");

            if (lab >= 5 && (UnityEngine.Object.FindObjectsByType<XRDirectInteractor>(FindObjectsSortMode.None).Length != 2
                || UnityEngine.Object.FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None).Length != 2))
                throw new InvalidOperationException($"Missing grab setup in Lab {lab}.");

            if (lab == 6 && (UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Count(button => button.onClick.GetPersistentEventCount() == 1) != 3
                || !UnityEngine.Object.FindFirstObjectByType<TrackedDeviceGraphicRaycaster>()))
                throw new InvalidOperationException("Missing Lab 6 UI actions.");
        }
        Debug.Log("[VR Labs] Verified teleport areas, ray interactors, direct grab and UI wiring.");
    }
}
