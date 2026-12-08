using UnityEngine;

public sealed class MannequinHeadController : MonoBehaviour
{
    [SerializeField] private Transform headBone;
    [SerializeField, Range(0, 80)] private float yawLimit = 55f;
    [SerializeField, Range(0, 45)] private float pitchLimit = 25f;
    [SerializeField, Min(0.1f)] private float response = 8f;

    private Transform arCamera;
    private Quaternion neutralLocalRotation;
    private Quaternion modelAxesInParent;

    private void Awake()
    {
        neutralLocalRotation = headBone.localRotation;
        modelAxesInParent = Quaternion.Inverse(headBone.parent.rotation) * transform.rotation;
    }

    public void SetCamera(Transform cameraTransform) => arCamera = cameraTransform;

    private void LateUpdate()
    {
        if (!arCamera)
            return;

        Vector3 direction = transform.InverseTransformDirection(arCamera.position - headBone.position);
        if (direction.sqrMagnitude < 0.000001f)
            return;

        Vector2 angles = ClampLook(direction, yawLimit, pitchLimit);
        Quaternion offset = modelAxesInParent * Quaternion.Euler(angles.x, angles.y, 0)
            * Quaternion.Inverse(modelAxesInParent);
        float weight = 1f - Mathf.Exp(-response * Time.deltaTime);
        headBone.localRotation = Quaternion.Slerp(headBone.localRotation, offset * neutralLocalRotation, weight);
    }

    public static Vector2 ClampLook(Vector3 direction, float yawLimit, float pitchLimit)
    {
        float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        float horizontal = new Vector2(direction.x, direction.z).magnitude;
        float pitch = -Mathf.Atan2(direction.y, horizontal) * Mathf.Rad2Deg;
        return new Vector2(Mathf.Clamp(pitch, -pitchLimit, pitchLimit), Mathf.Clamp(yaw, -yawLimit, yawLimit));
    }
}
