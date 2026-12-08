using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using ETouchPhase = UnityEngine.InputSystem.TouchPhase;
#endif

/// <summary>
/// Лабораторная работа 1. Размещение виртуального объекта на обнаруженной поверхности.
/// Логика: устройство анализирует пространство -> ARPlaneManager находит плоскости ->
/// пользователь касается экрана -> ARRaycastManager определяет точку касания на плоскости ->
/// в этой точке создаётся экземпляр Prefab (или переносится уже созданный).
/// Скрипт вешается на XR Origin (там же должны быть ARRaycastManager и ARPlaneManager).
/// </summary>
[RequireComponent(typeof(ARRaycastManager))]
public class TapToPlace : MonoBehaviour
{
    [Tooltip("Prefab виртуального объекта, который размещается по касанию")]
    [SerializeField] private GameObject placeablePrefab;

    [Tooltip("false — один объект, повторное касание переносит его; true — каждое касание создаёт новый объект")]
    [SerializeField] private bool allowMultiple = false;

    [Tooltip("Поворачивать объект «лицом» к пользователю при размещении")]
    [SerializeField] private bool faceCamera = true;

    [Tooltip("Длительность анимации появления, сек")]
    [SerializeField] private float appearDuration = 0.25f;

    [Tooltip("Показывать на экране подсказки для пользователя")]
    [SerializeField] private bool showHints = true;

    private static readonly List<ARRaycastHit> s_Hits = new List<ARRaycastHit>();

    private ARRaycastManager _raycastManager;
    private ARPlaneManager _planeManager;
    private Camera _camera;
    private GameObject _spawned;
    private GUIStyle _hintStyle;

    private void Awake()
    {
        _raycastManager = GetComponent<ARRaycastManager>();
        _planeManager = GetComponent<ARPlaneManager>();
    }

    private void OnEnable()
    {
#if ENABLE_INPUT_SYSTEM
        EnhancedTouchSupport.Enable();
#endif
    }

    private void OnDisable()
    {
#if ENABLE_INPUT_SYSTEM
        EnhancedTouchSupport.Disable();
#endif
    }

    private void Start()
    {
        _camera = Camera.main;
        if (placeablePrefab == null)
            Debug.LogError("[TapToPlace] Не назначен Placeable Prefab!");
    }

    private void Update()
    {
        if (placeablePrefab == null) return;
        if (!TryGetTapPosition(out Vector2 screenPos)) return;

        // Луч из точки касания проверяется только против найденных плоскостей (внутри их контура)
        if (_raycastManager.Raycast(screenPos, s_Hits, TrackableType.PlaneWithinPolygon))
        {
            Place(s_Hits[0].pose);
        }
    }

    /// <summary>Возвращает позицию нового касания. Работает и с новой Input System, и со старым Input Manager.</summary>
    private static bool TryGetTapPosition(out Vector2 position)
    {
#if ENABLE_INPUT_SYSTEM
        foreach (ETouch touch in ETouch.activeTouches)
        {
            if (touch.phase == ETouchPhase.Began)
            {
                position = touch.screenPosition;
                return true;
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                position = touch.position;
                return true;
            }
        }
#endif
        position = default;
        return false;
    }

    private void Place(Pose hitPose)
    {
        Quaternion rotation = hitPose.rotation;
        if (faceCamera && _camera != null)
        {
            // Разворачиваем объект к пользователю, сохраняя «вертикаль» плоскости
            Vector3 up = hitPose.up;
            Vector3 toCamera = Vector3.ProjectOnPlane(_camera.transform.position - hitPose.position, up);
            if (toCamera.sqrMagnitude > 0.0001f)
                rotation = Quaternion.LookRotation(toCamera.normalized, up);
        }

        if (_spawned == null || allowMultiple)
        {
            _spawned = Instantiate(placeablePrefab, hitPose.position, rotation);
            StartCoroutine(Appear(_spawned.transform));
        }
        else
        {
            _spawned.transform.SetPositionAndRotation(hitPose.position, rotation);
        }
    }

    private IEnumerator Appear(Transform target)
    {
        Vector3 finalScale = target.localScale;
        float t = 0f;
        while (t < appearDuration && target != null)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / appearDuration);
            target.localScale = finalScale * k;
            yield return null;
        }
        if (target != null) target.localScale = finalScale;
    }

    private void OnGUI()
    {
        if (!showHints) return;

        string hint;
        bool hasPlanes = _planeManager != null && _planeManager.trackables.count > 0;
        if (!hasPlanes)
            hint = "Медленно поводите телефоном, направив камеру на пол или стол";
        else if (_spawned == null)
            hint = "Коснитесь найденной поверхности, чтобы разместить объект";
        else
            return;

        if (_hintStyle == null)
        {
            _hintStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
            };
            _hintStyle.normal.textColor = Color.white;
        }
        _hintStyle.fontSize = Mathf.Max(18, Screen.height / 24);

        float w = Screen.width * 0.8f;
        float h = _hintStyle.fontSize * 3.2f;
        GUI.Box(new Rect((Screen.width - w) / 2f, Screen.height - h - Screen.height * 0.05f, w, h), hint, _hintStyle);
    }
}
