using UnityEngine;



[RequireComponent(typeof(Collider))]
public class LugNut : MonoBehaviour
{

    // --- Add near the top of LugNut.cs (inside class) ---
    [Header("Loosen FX")]
    [SerializeField] bool usePhysicsKick = false;
    [SerializeField] float riseDistance = 0.25f;   // meters straight up
    [SerializeField] float riseTime = 0.35f;       // seconds to reach peak
    [SerializeField] float spinSpeed = 540f;       // deg/sec while rising/exiting
    [SerializeField] float exitSpeed = 3.5f;       // m/s during fly-off
    [SerializeField] float exitTime = 1.0f;        // seconds of fly-off before despawn
    [SerializeField] Vector3 extraExitBias = new Vector3(0, 0.6f, 0); // tilt upward
    public bool requiresSpin = true;          // scene-wide toggle: this nut must be spun
    [HideInInspector] public bool spinComplete = false;

    bool fxRunning = false;

    // Public API the manager will call

    public void MarkSpinComplete()
    {
        spinComplete = true;
    }
    public void PlayLoosenFX()
    {
        if (fxRunning) return;
        fxRunning = true;

        // Detach from parent so it doesn't move with the wheel
        transform.SetParent(null, true);

        // If you want physics instead of manual tween, enable usePhysicsKick
        if (usePhysicsKick && TryGetComponent(out Rigidbody rb))
        {
            StartCoroutine(PhysicsKick(rb));
        }
        else
        {
            StartCoroutine(LoosenRoutine());
        }
    }

    // LugNut.cs
    public void ApplyRestoredLoosened(bool hideVisuals = true)
    {
        // mark logic
        MarkLoosened();
        SetColor(Color.gray); // or your doneColor if you prefer

        // stop any interaction
        if (TryGetComponent<Collider>(out var col)) col.enabled = false;
        gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        // hide visuals to match "already removed"
        if (hideVisuals)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
            // Or, if your runtime removal literally destroys/deactivates:
            // gameObject.SetActive(false);
        }
    }

    System.Collections.IEnumerator LoosenRoutine()
    {
        // Pick an exit direction biased by camera forward (looks nice)
        var cam = Camera.main;
        Vector3 dir = Vector3.up;
        if (cam)
        {
            // direction FROM nut TO camera (outward)
            dir = (cam.transform.position - transform.position).normalized;

            // add an upward bias so it arcs slightly up
            dir = (dir + extraExitBias).normalized;
        }
        // 1) Rise + spin
        Vector3 start = transform.position;
        Vector3 target = start + Vector3.up * riseDistance;
        float t = 0f;
        while (t < riseTime)
        {
            t += Time.deltaTime;
            float a = Mathf.Clamp01(t / riseTime);
            transform.position = Vector3.Lerp(start, target, a);
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            yield return null;
        }

        // 2) Fly off-screen + spin
        t = 0f;
        while (t < exitTime)
        {
            t += Time.deltaTime;
            transform.position += dir * (exitSpeed * Time.deltaTime);
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            yield return null;
        }

        // 3) Despawn (or set inactive if you prefer pooling)
        gameObject.SetActive(false);
        // Destroy(gameObject); // <- use this instead if you want them gone
    }

    System.Collections.IEnumerator PhysicsKick(Rigidbody rb)
    {
        // Ensure physics will move it
        rb.isKinematic = false;
        rb.useGravity = true;

        var cam = Camera.main;
        Vector3 dir = Vector3.up;
        if (cam) dir = (cam.transform.forward + extraExitBias).normalized;

        // small upward nudge, plus spin
        float force = 3.5f;
        float torque = 1.5f;

        rb.AddForce(dir * force, ForceMode.Impulse);
        rb.AddTorque(Random.onUnitSphere * torque, ForceMode.Impulse);

        // Spin continuously for a short while as a visual
        float t = 0f;
        while (t < exitTime)
        {
            t += Time.deltaTime;
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            yield return null;
        }

        gameObject.SetActive(false);
        // Destroy(gameObject); // optional
    }

    [HideInInspector] public NutLoosenManager manager;

    private Renderer rend;
    private bool isLoosened = false;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        if (manager == null) TryAssignManager();
    }

    void OnEnable()
    {
        if (manager == null) TryAssignManager();
    }

    private void TryAssignManager()
    {
#if UNITY_2023_1_OR_NEWER
        manager = FindFirstObjectByType<NutLoosenManager>();
#else
        manager = FindObjectOfType<NutLoosenManager>();
#endif
        if (manager == null)
            Debug.LogWarning($"{name}: could not find NutLoosenManager in the scene.");
    }

    public void SetColor(Color c)
    {
        if (!rend) return;
        var mat = rend.material;
        if (!mat) return;

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        else mat.color = c; // last resort
    }

    public void MarkLoosened() { isLoosened = true; }
    public void ResetLoosen() { isLoosened = false; }

    /*void OnMouseDown()
    {
        if (manager == null)
        {
            Debug.LogWarning($"{name} has no manager reference.");
            return;
        }
        manager.TryLoosen(this);
    }*/
}
