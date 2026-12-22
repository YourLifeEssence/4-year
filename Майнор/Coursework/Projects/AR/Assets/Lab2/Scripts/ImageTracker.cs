using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARTrackedImageManager))]
public sealed class ImageTracker : MonoBehaviour
{
    [SerializeField] private GameObject mannequinPrefab;
    [SerializeField] private Camera arCamera;

    private readonly Dictionary<TrackableId, GameObject> instances = new();
    private ARTrackedImageManager imageManager;

    private void OnEnable()
    {
        imageManager = GetComponent<ARTrackedImageManager>();
        imageManager.trackablesChanged.AddListener(OnImagesChanged);
        foreach (var image in imageManager.trackables)
            UpdateImage(image);
    }

    private void OnDisable()
    {
        imageManager.trackablesChanged.RemoveListener(OnImagesChanged);
        foreach (var instance in instances.Values)
            Destroy(instance);
        instances.Clear();
    }

    private void OnImagesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> changes)
    {
        foreach (var image in changes.added)
            UpdateImage(image);
        foreach (var image in changes.updated)
            UpdateImage(image);
        foreach (var image in changes.removed)
        {
            if (instances.Remove(image.Key, out var instance))
                Destroy(instance);
        }
    }

    private void UpdateImage(ARTrackedImage image)
    {
        bool isTracked = image.trackingState == TrackingState.Tracking;
        if (!instances.TryGetValue(image.trackableId, out var instance))
        {
            if (!isTracked)
                return;

            instance = Instantiate(mannequinPrefab, image.transform, false);
            instance.GetComponent<MannequinHeadController>().SetCamera(arCamera.transform);
            instances.Add(image.trackableId, instance);
        }

        instance.SetActive(isTracked);
        var fitting = GetComponent<FittingAR>();
        if (isTracked && fitting) fitting.Show(instance.transform);
    }
}

