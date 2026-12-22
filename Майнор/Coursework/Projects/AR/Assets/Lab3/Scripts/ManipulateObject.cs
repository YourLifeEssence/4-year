using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public sealed class ManipulateObject : MonoBehaviour
{
    [SerializeField, Min(1)] private float degreesPerScreenWidth = 250f;
    [SerializeField, Range(0.1f, 1f)] private float minScale = 0.5f;
    [SerializeField, Range(1f, 5f)] private float maxScale = 2f;

    private Vector3 initialScale;
    private float scale = 1f;
    private int previousCount;
    private int firstId;
    private int secondId;
    private Vector2 previousPosition;
    private float previousDistance;

    private void Awake() => initialScale = transform.localScale;

    private void OnEnable() => EnhancedTouchSupport.Enable();

    private void OnDisable()
    {
        EnhancedTouchSupport.Disable();
        previousCount = 0;
    }

    private void Update()
    {
        var active = Touch.activeTouches;
        Touch first = default;
        Touch second = default;
        int count = 0;
        foreach (var touch in active)
        {
            if (!touch.inProgress || (FindFirstObjectByType<FittingAR>() && touch.startScreenPosition.y <= Screen.height * FittingAR.PanelHeight))
                continue;
            if (count == 0)
                first = touch;
            if (count == 1)
                second = touch;
            count++;
        }

        if (count == 1)
        {
            Vector2 position = first.screenPosition;
            if (previousCount == 1 && first.touchId == firstId)
            {
                float angle = (position.x - previousPosition.x) / Screen.width * degreesPerScreenWidth;
                transform.Rotate(0, -angle, 0, Space.Self);
            }
            previousPosition = position;
            firstId = first.touchId;
        }
        else if (count == 2)
        {
            float distance = Vector2.Distance(first.screenPosition, second.screenPosition);
            bool samePair = (first.touchId == firstId && second.touchId == secondId)
                || (first.touchId == secondId && second.touchId == firstId);
            if (previousCount == 2 && samePair && previousDistance > 1f && distance > 1f)
            {
                scale = PinchScale(scale, previousDistance, distance, minScale, maxScale);
                transform.localScale = initialScale * scale;
            }
            previousDistance = distance;
            firstId = first.touchId;
            secondId = second.touchId;
        }

        previousCount = count;
    }

    public static float PinchScale(float scale, float previousDistance, float distance, float min, float max)
        => Mathf.Clamp(scale * (distance / previousDistance), min, max);
}

