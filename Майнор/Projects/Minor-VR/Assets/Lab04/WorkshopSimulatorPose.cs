using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

// Keep OpenXR mock devices from competing with the desktop simulator's poses.
public sealed class WorkshopSimulatorPose : MonoBehaviour
{
    [SerializeField] private TrackedPoseDriver head;
    [SerializeField] private TrackedPoseDriver leftHand;
    [SerializeField] private TrackedPoseDriver rightHand;

    public void Configure(TrackedPoseDriver headDriver, TrackedPoseDriver leftDriver, TrackedPoseDriver rightDriver)
    {
        head = headDriver;
        leftHand = leftDriver;
        rightHand = rightDriver;
    }

    private void Awake()
    {
        Bind(head, "<XRSimulatedHMD>", "centerEyePosition", "centerEyeRotation");
        Bind(leftHand, "<XRSimulatedController>{LeftHand}", "devicePosition", "deviceRotation");
        Bind(rightHand, "<XRSimulatedController>{RightHand}", "devicePosition", "deviceRotation");
    }

    private static void Bind(TrackedPoseDriver driver, string device, string position, string rotation)
    {
        driver.positionInput = PoseAction("Simulated position", device + "/" + position, "Vector3");
        driver.rotationInput = PoseAction("Simulated rotation", device + "/" + rotation, "Quaternion");
        driver.trackingStateInput = PoseAction("Simulated tracking state", device + "/trackingState", "Integer");
    }

    private static InputActionProperty PoseAction(string name, string binding, string type)
        => new(new InputAction(name, InputActionType.PassThrough, binding, expectedControlType: type));
}
