using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider))]
public class SpinToTighten : MonoBehaviour
{
    [Header("References")]
    public NutSocket socket;                    // auto-filled if null
    public NutPlacementManager manager;         // auto-found if null
    [Tooltip("Optional mesh to spin if no preview is used (e.g., a ring/indicator).")]
    public Transform visualRing;
    [Tooltip("Optional: temporary preview nut that spins & descends while tightening.")]
    public GameObject previewNutPrefab;
    [Tooltip("Optional parent for preview; defaults to this socket.")]
    public Transform previewParent;
    [Tooltip("Optional explicit camera. If null, uses Camera.main / any camera.")]
    public Camera camRef;

    [Header("Spin Settings")]
    [Tooltip("Full turns needed to complete tightening (1.0 = 360°)")]
    public float turnsRequired = 1.25f;
    [Tooltip("Minimum radius (in screen pixels) from socket center to count spin")]
    public float minRadiusPixels = 30f;
    [Tooltip("If true, only COUNTER-clockwise counts (typical tighten). If false, both directions count.")]
    public bool counterClockwiseOnly = true;
    [Tooltip("Ignore tiny jitter below this angle (deg per frame)")]
    public float minDegPerFrame = 0.5f;
    [Tooltip("Release mouse to cancel current spin attempt")]
    public bool releaseToCancel = true;

    [Header("Preview (optional)")]
    [Tooltip("Spawn height above the seat for the preview (meters)")]
    public float previewSpawnHeight = 0.15f;
    [Tooltip("How far the preview moves toward the seat during spin (meters)")]
    public float descendDistance = 0.02f;
    [Tooltip("Flip visual spin if your art appears backwards")]
    public bool invertSpin = false;

    // --- runtime state ---
    Camera cam;
    bool engaged = false;
    bool _hasCommitted = false;
    int originalLayer;

    Vector2 centerScreen;
    Vector2 lastDir;

    float accumSigned = 0f;  // +CCW, -CW
    float accumAbs = 0f;  // absolute if both dirs allowed

    // Cached seat pose (axis & pivot) for this engagement
    Vector3 seatPosCached;
    Quaternion seatRotCached;

    // Preview instance
    Transform previewNut;     // null if not used
    Vector3 previewStartPos;
    Vector3 previewEndPos;

    void Awake()
    {
        cam = camRef ? camRef : Camera.main;
        if (!socket) socket = GetComponent<NutSocket>();
        if (!manager && socket) manager = socket.manager;
        if (!previewParent) previewParent = transform;
    }

    void OnEnable()
    {
        if (!cam) cam = Camera.main;
        if (!cam)
        {
            var anyCam = FindObjectOfType<Camera>();
            if (anyCam) cam = anyCam;
        }
    }

    void OnDisable()
    {
        engaged = false;
        if (previewNut) Destroy(previewNut.gameObject);
        if (gameObject.layer == LayerMask.NameToLayer("Ignore Raycast"))
            gameObject.layer = originalLayer;
    }

    void Update()
    {
        if (!EnsureCamera()) return;

        var mouse = Mouse.current;
        if (mouse == null) return;

        // 1) Begin: press must be on this socket's collider
        if (!engaged && mouse.leftButton.wasPressedThisFrame)
        {
            if (HitThisSocket(mouse.position.ReadValue()))
            {
                engaged = true;
                _hasCommitted = false;
                accumSigned = 0f;
                accumAbs = 0f;

                // Cache seat pose & axis from the socket itself
                seatPosCached = socket ? socket.SeatPosition() : transform.position;
                seatRotCached = socket ? socket.SeatRotation() : transform.rotation;

                centerScreen = cam.WorldToScreenPoint(seatPosCached);
                lastDir = (mouse.position.ReadValue() - centerScreen);

                // Suppress other click handlers while engaged
                originalLayer = gameObject.layer;
                gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

                // Optional preview instance
                if (previewNutPrefab)
                {
                    Vector3 axis = seatRotCached * Vector3.up; // world thread axis
                    previewStartPos = seatPosCached + axis * previewSpawnHeight;
                    previewEndPos = seatPosCached + axis * Mathf.Max(0f, previewSpawnHeight - descendDistance);

                    var go = Instantiate(previewNutPrefab, previewStartPos, seatRotCached);
                    previewNut = go.transform;
                    previewNut.SetParent(previewParent, true);
                }
            }
        }

        // 2) While held: accumulate spin, spin/descend preview or ring, finish when progress >= 1
        if (engaged && mouse.leftButton.isPressed)
        {
            Vector2 curDir = (mouse.position.ReadValue() - centerScreen);

            if (curDir.magnitude >= minRadiusPixels && lastDir.magnitude >= minRadiusPixels)
            {
                float angCCW = Vector2.SignedAngle(lastDir, curDir); // +CCW, -CW
                if (Mathf.Abs(angCCW) >= minDegPerFrame)
                {
                    float turns = angCCW / 360f;

                    if (counterClockwiseOnly)
                    {
                        if (turns > 0f) accumSigned += turns;    // CCW only
                    }
                    else
                    {
                        accumSigned += turns;                     // signed
                        accumAbs += Mathf.Abs(turns);          // abs
                    }

                    // Progress 0..1
                    float progRaw = counterClockwiseOnly ? accumSigned : accumAbs;
                    float progress = Mathf.Clamp01(progRaw / Mathf.Max(0.0001f, turnsRequired));

                    // World-space axis from the seat rotation
                    Vector3 axis = seatRotCached * Vector3.up;
                    float totalDegrees = (invertSpin ? -1f : 1f) * (accumSigned * 360f);

                    // ----- Visual feedback -----
                    if (previewNut)
                    {
                        // Descend toward the seat along axis
                        previewNut.position = Vector3.Lerp(previewStartPos, previewEndPos, progress);

                        // Keep aligned to seat, add spin around axis
                        previewNut.rotation = Quaternion.AngleAxis(-totalDegrees, axis) * seatRotCached;
                    }
                    else if (visualRing)
                    {
                        // Spin an indicator mesh around the same axis
                        visualRing.rotation = Quaternion.AngleAxis(-totalDegrees, axis) * seatRotCached;
                    }
                    // ---------------------------

                    // Completion (one-shot)
                    if (!_hasCommitted && progress >= 1f)
                    {
                        _hasCommitted = true;
                        engaged = false;

                        // Kill preview BEFORE calling manager to avoid double-spawn
                        if (previewNut)
                        {
                            foreach (var r in previewNut.GetComponentsInChildren<Renderer>(true))
                                r.enabled = false;
                            Destroy(previewNut.gameObject);
                            previewNut = null;
                        }

                        gameObject.layer = originalLayer;

                        if (manager && socket)
                            manager.TryPlaceAt(socket); // your existing spawn+animate code
                    }
                }
            }

            lastDir = curDir;
        }

        // 3) Cancel attempt on release (optional)
        if (engaged && releaseToCancel && mouse.leftButton.wasReleasedThisFrame)
        {
            engaged = false;
            gameObject.layer = originalLayer;
            if (previewNut) { Destroy(previewNut.gameObject); previewNut = null; }
        }
    }

    bool HitThisSocket(Vector2 mousePos)
    {
        if (!cam) return false;
        Ray ray = cam.ScreenPointToRay(mousePos);
        if (Physics.Raycast(ray, out var hit, 1000f, ~0, QueryTriggerInteraction.Ignore))
        {
            return hit.collider && hit.collider.transform.IsChildOf(transform);
        }
        return false;
    }

    bool EnsureCamera()
    {
        if (cam) return true;
        cam = camRef ? camRef : (Camera.main ? Camera.main : FindObjectOfType<Camera>());
        return cam != null;
    }
}
