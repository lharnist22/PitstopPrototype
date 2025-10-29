using UnityEngine;
using UnityEngine.InputSystem; // works with New Input System

public class MouseHitDebugger : MonoBehaviour
{
    public Camera cam;

    void Awake() { if (!cam) cam = Camera.main; }

    void Update()
    {
        if (cam == null) return;

        Vector2 screen = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : (Vector2)Input.mousePosition; // fallback if Both input

        var ray = cam.ScreenPointToRay(screen);
        Debug.DrawRay(ray.origin, ray.direction * 100f, Color.cyan);

        if ((Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            || Input.GetMouseButtonDown(0))
        {
            if (Physics.Raycast(ray, out var hit, 1000f))
            {
                Debug.Log($"[Hit] {hit.collider.name} on layer {LayerMask.LayerToName(hit.collider.gameObject.layer)}");
                // Try to find your wheel script regardless of where it sits in the hierarchy:
                var wheel = hit.collider.GetComponentInParent<WheelRemovable>();
                if (wheel) Debug.Log($"[WheelRemovable found on] {wheel.name}");
            }
            else
            {
                Debug.Log("[Hit] nothing");
            }
        }
    }
}
