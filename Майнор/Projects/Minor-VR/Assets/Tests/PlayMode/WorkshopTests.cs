using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

public sealed class WorkshopTests
{
    private Keyboard keyboard;
    private Mouse mouse;
    private InputSettings.BackgroundBehavior previousBackgroundBehavior;
    private InputSettings.EditorInputBehaviorInPlayMode previousEditorInputBehavior;

    [SetUp]
    public void SetUp()
    {
        previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
        previousEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard = InputSystem.AddDevice<Keyboard>();
        mouse = InputSystem.AddDevice<Mouse>();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Press();
        InputSystem.QueueStateEvent(mouse, new MouseState());
        yield return null;
        yield return null;
        InputSystem.RemoveDevice(keyboard);
        InputSystem.RemoveDevice(mouse);
        InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
        InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInputBehavior;
    }

    [UnityTest]
    public IEnumerator FTeleportsToPlatformAndBack()
    {
        yield return Open("TeleportWorkshop");
        var origin = Object.FindFirstObjectByType<XROrigin>();
        Transform trackedHand = GameObject.Find("Right Controller").transform;
        Press(Key.Space, Key.Digit3);
        var simulator = Object.FindFirstObjectByType<XRDeviceSimulator>();
        yield return WaitFor(() => simulator.axis2DTargets == XRDeviceSimulator.Axis2DTargets.Position,
            "3 selects controller position control in the simulator");
        Press(Key.Space);
        yield return null;
        yield return null;
        Vector3 initialPosition = trackedHand.localPosition;
        Press(Key.Space, Key.W);
        yield return WaitFor(() => Vector3.Distance(trackedHand.localPosition, initialPosition) > 0.04f,
            "The simulated right controller moves through its tracked pose binding");
        Quaternion initialRotation = trackedHand.localRotation;
        InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(30f, 20f));
        yield return WaitFor(() => Quaternion.Angle(trackedHand.localRotation, initialRotation) > 2f,
            "The simulated right controller turns in response to mouse movement");
        Press();
        yield return null;

        Transform hand = RightHand();
        GameObject platform = GameObject.Find("West Platform");
        Aim(hand, platform.transform.position + Vector3.up * 0.17f);

        var ray = hand.GetComponentInChildren<XRRayInteractor>();
        yield return WaitFor(() => ray.interactablesHovered.Count > 0
            && ray.interactablesHovered[0].transform.gameObject == platform, "Ray hovers West Platform");
        Press(Key.F);
        yield return WaitFor(() => keyboard.fKey.isPressed, "Input System receives the simulated F key");
        yield return WaitFor(() => Mathf.Abs(origin.transform.position.y - 0.34f) < 0.04f,
            "F teleports to the raised platform");
        Press();
        yield return null;

        Aim(hand, new Vector3(-0.2f, 0, 1));
        yield return WaitFor(() => ray.interactablesHovered.Count > 0
            && ray.interactablesHovered[0].transform.name == "Floor", "Ray hovers floor after teleport");
        Press(Key.F);
        yield return WaitFor(() => Mathf.Abs(origin.transform.position.y) < 0.04f, "F returns the user to the floor");
    }

    [UnityTest]
    public IEnumerator BothObjectsHighlightGrabMoveAndRelease()
    {
        yield return Open("GrabWorkshop");
        Transform hand = RightHand();
        Press(Key.Space);
        yield return null;
        yield return null;

        foreach (string name in new[] { "Cube", "Sphere" })
        {
            var item = GameObject.Find(name).GetComponent<XRGrabInteractable>();
            var renderer = item.GetComponent<Renderer>();
            Material original = renderer.sharedMaterial;
            hand.position = item.transform.position - hand.forward * 0.045f;
            yield return WaitFor(() => item.isHovered, name + " is hovered by the direct interactor");
            Material hover = renderer.sharedMaterial;
            Assert.AreNotSame(original, hover);

            Press(Key.Space, Key.G);
            yield return WaitFor(() => keyboard.gKey.isPressed, "Input System receives the simulated G key");
            yield return WaitFor(() => item.isSelected, name + " is grabbed using simulated grip");
            Assert.AreNotSame(hover, renderer.sharedMaterial);
            var body = item.GetComponent<Rigidbody>();
            float startY = item.transform.position.y;
            hand.position += Vector3.up * 0.38f;
            yield return WaitFor(() => item.transform.position.y > startY + 0.2f, name + " follows the controller");
            yield return WaitFor(() => body.linearVelocity.sqrMagnitude < 0.01f, name + " settles in the stationary hand");
            yield return new WaitForSeconds(0.35f);

            float releasedY = item.transform.position.y;
            Press(Key.Space);
            yield return WaitFor(() => !item.isSelected, name + " releases on grip up");
            hand.position = new Vector3(1, 2, 0);
            yield return WaitFor(() => !item.isHovered && renderer.sharedMaterial == original,
                name + " returns to its original material");
            yield return WaitFor(() => body.useGravity && item.transform.position.y < releasedY - 0.1f,
                name + " falls after release");
        }
    }

    [UnityTest]
    public IEnumerator ControllerRayClicksAllThreeButtons()
    {
        yield return Open("ControlWorkshop");
        Transform hand = RightHand();
        var ray = hand.GetComponentInChildren<XRRayInteractor>();
        var beacon = GameObject.Find("Beacon");
        var lamp = beacon.GetComponent<Renderer>();
        var cube = GameObject.Find("Cube").GetComponent<Rigidbody>();
        Vector3 start = cube.position;
        Material initialMaterial = lamp.sharedMaterial;
        Press(Key.Space);
        yield return null;

        yield return Click("Toggle beacon", hand, ray);
        Assert.IsFalse(beacon.activeSelf);
        yield return Click("Switch beacon color", hand, ray);
        Assert.AreNotSame(initialMaterial, lamp.sharedMaterial);

        cube.position += Vector3.right * 0.25f;
        yield return Click("Reset objects", hand, ray);
        Assert.That(cube.position.x, Is.EqualTo(start.x).Within(0.035f));
    }

    private static IEnumerator Open(string scene)
    {
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
        Assert.IsNotNull(Object.FindFirstObjectByType<XRDeviceSimulator>());
        yield return WaitFor(() => InputSystem.devices.Any(device => device.layout == "XRSimulatedHMD"),
            "The XR Device Simulator creates a simulated HMD");
    }

    // Keep the aim deterministic. The XR Device Simulator still supplies the grip and trigger state.
    private static Transform RightHand()
    {
        var hand = GameObject.Find("Right Controller").transform;
        hand.GetComponent<TrackedPoseDriver>().enabled = false;
        hand.localPosition = new Vector3(0.23f, -0.25f, 0.35f);
        return hand;
    }

    private IEnumerator Click(string label, Transform hand, XRRayInteractor ray)
    {
        var panel = Object.FindFirstObjectByType<TrackedDeviceGraphicRaycaster>();
        var button = panel.GetComponentsInChildren<Button>().Single(candidate => candidate.name == label);
        Aim(hand, button.transform.position);
        yield return WaitFor(() => ray.TryGetCurrentUIRaycastResult(out var hit)
            && hit.gameObject == button.gameObject, label + " receives the tracked device ray");
        InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState());
        yield return null;
        yield return null;
    }

    private void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

    private static void Aim(Transform hand, Vector3 target) => hand.rotation = Quaternion.LookRotation(target - hand.position);

    private static IEnumerator WaitFor(Func<bool> condition, string message)
    {
        for (int frame = 0; frame < 100 && !condition(); frame++)
            yield return new WaitForFixedUpdate();
        Assert.IsTrue(condition(), message);
    }
}
