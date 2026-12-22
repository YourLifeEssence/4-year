using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public sealed class HighlightOnHover : MonoBehaviour
{
    [SerializeField] private Renderer target;
    [SerializeField] private Material hoverMaterial;
    [SerializeField] private Material heldMaterial;

    private XRGrabInteractable grab;
    private Material original;

    public void Configure(Renderer item, Material hover, Material held)
    {
        target = item;
        hoverMaterial = hover;
        heldMaterial = held;
    }

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        original = target.sharedMaterial;
    }

    private void OnEnable()
    {
        grab.firstHoverEntered.AddListener(OnHoverEntered);
        grab.lastHoverExited.AddListener(OnHoverExited);
        grab.firstSelectEntered.AddListener(OnSelectEntered);
        grab.lastSelectExited.AddListener(OnSelectExited);
        UpdateMaterial();
    }

    private void OnDisable()
    {
        grab.firstHoverEntered.RemoveListener(OnHoverEntered);
        grab.lastHoverExited.RemoveListener(OnHoverExited);
        grab.firstSelectEntered.RemoveListener(OnSelectEntered);
        grab.lastSelectExited.RemoveListener(OnSelectExited);
        target.sharedMaterial = original;
    }

    private void OnHoverEntered(HoverEnterEventArgs _) => UpdateMaterial();
    private void OnHoverExited(HoverExitEventArgs _) => UpdateMaterial();
    private void OnSelectEntered(SelectEnterEventArgs _) => UpdateMaterial();
    private void OnSelectExited(SelectExitEventArgs _) => UpdateMaterial();

    private void UpdateMaterial()
    {
        target.sharedMaterial = grab.isSelected ? heldMaterial : grab.isHovered ? hoverMaterial : original;
    }
}
