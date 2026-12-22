using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public sealed class WorkshopPanel : MonoBehaviour
{
    [SerializeField] private GameObject beacon;
    [SerializeField] private Renderer beaconRenderer;
    [SerializeField] private Light beaconLight;
    [SerializeField] private Material blue;
    [SerializeField] private Material amber;
    [SerializeField] private XRGrabInteractable[] items;
    [SerializeField] private Text status;

    private Vector3[] initialPositions;
    private Quaternion[] initialRotations;
    private bool amberEnabled;

    public void Configure(GameObject lightAssembly, Renderer lamp, Light pointLight, Material blueMaterial,
        Material amberMaterial, XRGrabInteractable[] props, Text label)
    {
        beacon = lightAssembly;
        beaconRenderer = lamp;
        beaconLight = pointLight;
        blue = blueMaterial;
        amber = amberMaterial;
        items = props;
        status = label;
    }

    private void Awake()
    {
        initialPositions = new Vector3[items.Length];
        initialRotations = new Quaternion[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            initialPositions[i] = items[i].transform.position;
            initialRotations[i] = items[i].transform.rotation;
        }
    }

    public void ToggleBeacon()
    {
        beacon.SetActive(!beacon.activeSelf);
        status.text = beacon.activeSelf ? "Beacon on" : "Beacon off";
    }

    public void SwitchColor()
    {
        amberEnabled = !amberEnabled;
        beaconRenderer.sharedMaterial = amberEnabled ? amber : blue;
        beaconLight.color = beaconRenderer.sharedMaterial.color;
        status.text = amberEnabled ? "Beacon color: amber" : "Beacon color: blue";
    }

    public void ResetObjects()
    {
        foreach (var item in items)
        {
            if (item.isSelected)
            {
                status.text = "Release objects before resetting";
                return;
            }
        }

        for (int i = 0; i < items.Length; i++)
        {
            var body = items[i].GetComponent<Rigidbody>();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = initialPositions[i];
            body.rotation = initialRotations[i];
            body.WakeUp();
        }
        status.text = "Objects reset";
    }
}
