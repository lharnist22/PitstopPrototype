using UnityEngine;
using UnityEngine.InputSystem;

public class ClickPicker3D_NewInput : MonoBehaviour
{
    [SerializeField] private Camera cam;

    void Awake() { if (!cam) cam = Camera.main; }

    void Update()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            var ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (Physics.Raycast(ray, out var hit, 1000f))
            {
                // Find a WheelRemovable on this object or a parent
                var wheel = hit.collider.GetComponentInParent<WheelRemovable>();
                if (wheel != null)
                {
                    Debug.Log($"Raycast hit wheel: {wheel.name}");
                    // mimic click
                    wheel.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver);
                }
            }
        }
    }
}
