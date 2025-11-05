using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider))]
public class SpinToLoosen : MonoBehaviour
{
    [Header("References")]
    public LugNut lugNut;
    public NutLoosenManager manager;
    public Transform visual;
    public Transform spinAxisRef;
    [Tooltip("Optional explicit camera. If null, uses Camera.main or any camera in scene.")]
    public Camera camRef;

    [Header("Spin Settings")]
    public float turnsRequired = 1.25f;
    public float minRadiusPixels = 30f;
    public bool clockwiseOnly = false;
    public float minDegPerFrame = 0.5f;

    [Header("Engagement")]
    public bool releaseToCancel = true;

    [Header("Pre-Loosen Lift")]
    public float liftDistance = 0.02f; // ~2 cm
    [Tooltip("If true, choose lift direction so it moves outward toward the camera.")]
    public bool autoLiftTowardCamera = true;   // <-- NEW
    [Tooltip("If auto choice is wrong for your setup, flip this.")]
    public bool invertLift = false;            // <-- NEW

    Camera cam;
    bool engaged = false;
    Vector2 centerScreen;
    Vector2 lastDir;
    float accumulatedTurns = 0f;
    float totalAbsTurns = 0f;
    Vector3 startWorldPos;
    Quaternion startWorldRot;
    int originalLayer;

    void Awake()
    {
        cam = camRef ? camRef : Camera.main;
        if (!lugNut) lugNut = GetComponent<LugNut>();
        if (!manager && lugNut) manager = lugNut.manager;
        if (!visual) visual = transform;

        startWorldPos = visual.position;
        startWorldRot = visual.rotation;
        originalLayer = gameObject.layer;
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
        gameObject.layer = originalLayer;
        engaged = false;
    }

    void Update()
    {
        if (!cam)
        {
            cam = camRef ? camRef : (Camera.main ? Camera.main : FindObjectOfType<Camera>());
            if (!cam) return;
        }

        var mouse = Mouse.current;
        if (mouse == null) return;

        // Begin
        if (!engaged && mouse.leftButton.wasPressedThisFrame)
        {
            if (HitThisNut(mouse.position.ReadValue()))
            {
                engaged = true;
                accumulatedTurns = 0f;
                totalAbsTurns = 0f;

                var pivotWorld = (spinAxisRef ? spinAxisRef.position : transform.position);
                centerScreen = cam.WorldToScreenPoint(pivotWorld);
                lastDir = (mouse.position.ReadValue() - centerScreen);

                startWorldPos = visual.position;
                startWorldRot = visual.rotation;

                originalLayer = gameObject.layer;
                gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            }
        }

        // Spin + lift
        if (engaged && mouse.leftButton.isPressed)
        {
            Vector2 curDir = (mouse.position.ReadValue() - centerScreen);

            if (curDir.magnitude >= minRadiusPixels && lastDir.magnitude >= minRadiusPixels)
            {
                float ang = SignedAngleDeg(lastDir, curDir);
                if (Mathf.Abs(ang) >= minDegPerFrame)
                {
                    float turns = ang / 360f;

                    if (clockwiseOnly)
                    {
                        if (turns > 0f) accumulatedTurns += turns;
                    }
                    else
                    {
                        accumulatedTurns += turns;
                        totalAbsTurns += Mathf.Abs(turns);
                    }

                    Vector3 axis = (spinAxisRef ? spinAxisRef.up : transform.up);
                    Vector3 pivot = (spinAxisRef ? spinAxisRef.position : transform.position);

                    // Stable rotation
                    visual.RotateAround(pivot, axis, ang);

                    // ---- LIFT DIRECTION FIX ----
                    // Choose an outward lift direction (toward camera) if desired
                    Vector3 liftDir = axis.normalized;
                    if (autoLiftTowardCamera && cam)
                    {
                        Vector3 viewDir = (cam.transform.position - pivot).normalized;
                        // if axis points away from camera, flip it so lift goes outward toward camera
                        if (Vector3.Dot(liftDir, viewDir) < 0f) liftDir = -liftDir;
                    }
                    if (invertLift) liftDir = -liftDir;  // manual flip if needed

                    float progressRaw = clockwiseOnly ? accumulatedTurns : totalAbsTurns;
                    float progress = Mathf.Clamp01(progressRaw / Mathf.Max(0.0001f, turnsRequired));
                    visual.position = startWorldPos + liftDir * (liftDistance * progress);
                    // ----------------------------

                    if (progress >= 1f)
                    {
                        engaged = false;

                        if (lugNut) lugNut.MarkSpinComplete();
                        gameObject.layer = originalLayer;

                        if (manager && lugNut) manager.TryLoosen(lugNut);
                    }
                }
            }

            lastDir = curDir;
        }

        // Cancel
        if (engaged && releaseToCancel && mouse.leftButton.wasReleasedThisFrame)
        {
            engaged = false;
            gameObject.layer = originalLayer;
        }
    }

    bool HitThisNut(Vector2 mousePos)
    {
        if (!cam) return false;
        Ray ray = cam.ScreenPointToRay(mousePos);
        if (Physics.Raycast(ray, out var hit, 1000f, ~0, QueryTriggerInteraction.Ignore))
        {
            return hit.collider && hit.collider.transform.IsChildOf(transform);
        }
        return false;
    }

    static float SignedAngleDeg(Vector2 a, Vector2 b)
    {
        float ang = Vector2.SignedAngle(a, b); // +CCW, -CW
        return -ang; // + = clockwise for loosening
    }
}
