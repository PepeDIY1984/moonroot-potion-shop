using UnityEngine;
using UnityEngine.InputSystem;

public class PotionShopLookInteractor : MonoBehaviour
{
    public float range = 3.2f;
    public LayerMask layers = ~0;
    private Camera viewCamera;
    private PotionShopInteractable current;

    private void Awake() { viewCamera = GetComponent<Camera>(); }

    private void Update()
    {
        if (PotionShopUI.IsOpen || viewCamera == null || Mouse.current == null || Keyboard.current == null)
        {
            if (current != null) { current = null; PotionShopUI.Instance?.SetPrompt(""); }
            return;
        }
        current = null;
        var hits = Physics.RaycastAll(viewCamera.transform.position, viewCamera.transform.forward, range, layers, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            var candidate = hit.collider.GetComponentInParent<PotionShopInteractable>();
            if (candidate == null) continue;
            current = candidate;
            break;
        }
        PotionShopUI.Instance?.SetPrompt(current == null ? "" : $"E · {current.prompt}");
        if (current != null && (Keyboard.current.eKey.wasPressedThisFrame || Mouse.current.leftButton.wasPressedThisFrame))
            current.Interact();
    }
}
