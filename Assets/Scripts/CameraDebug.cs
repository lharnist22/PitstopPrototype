using UnityEngine;

public class ClickPicker3D : MonoBehaviour
{
    [SerializeField] private Camera cam;                // assign main camera
    [SerializeField] private NutLoosenManager manager;  // assign your manager

    void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0)) // left mouse
        {
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                var nut = hit.collider.GetComponentInParent<LugNut>();
                if (nut != null)
                {
                    if (nut.manager == null && manager != null) nut.manager = manager;
                    Debug.Log($"Raycast hit {nut.name}");
                    nut.manager?.TryLoosen(nut);
                }
            }
        }
    }
}
