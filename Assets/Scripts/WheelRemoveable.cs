using UnityEngine;
using UnityEngine.Events;     // <-- for UnityEvent
using System.Collections;

[RequireComponent(typeof(Renderer))]
public class WheelRemovable : MonoBehaviour
{
    [Header("Glow")]
    public bool isReady = true;
    public Color glowColor = Color.green;
    public float pulseSpeed = 3f;
    public float minIntensity = 0.4f;
    public float maxIntensity = 2.0f;

    [Header("Remove FX")]
    public bool usePhysics = true;
    public float popForce = 4.5f;
    public float popUpBias = 0.5f;   // upward tilt for the pop
    public float spinTorque = 2.0f;

    [Header("Fly-off (non-physics mode)")]
    public float flySpeed = 6f;
    public float flySpin = 540f;     // deg/sec
    public float flyDuration = 1.0f; // seconds

    [Header("Replacement")]
    public GameObject replacementPrefab; // assign your wheel prefab here
    public Transform replacementAnchor;  // optional; if null we use our start pose
    public float replaceDelay = 0.25f;   // small pause before spawning
    public bool destroyOld = true;       // destroy or just disable old wheel

    [Header("Events")]
    public UnityEvent onWheelRemoved;    // <-- hook this to GameFlowBridge.Next()

    private Renderer rend;
    private Material matInstance;
    private bool removed = false;

    // cache start pose (where the replacement appears)
    private Vector3 startPos;
    private Quaternion startRot;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        matInstance = rend.material;   // unique instance
        EnableEmission(true);

        startPos = transform.position;
        startRot = transform.rotation;
    }

    void Update()
    {
        if (!removed && isReady)
        {
            float t = (Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f);
            float intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
            SetEmission(glowColor * intensity);
        }
    }

    void OnMouseDown()
    {
        Debug.Log($"WheelRemovable clicked on {name} (isReady={isReady}, removed={removed})");
        if (removed || !isReady) return;
        RemoveWheel();
    }

    public void RemoveWheel()
    {
        isReady = false;
        removed = true;

        // stop glow
        SetEmission(Color.black);
        EnableEmission(false);

        // ensure we won't be clicked again
        gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        if (usePhysics)
        {
            if (!TryGetComponent<Rigidbody>(out var rb))
                rb = gameObject.AddComponent<Rigidbody>();

            rb.isKinematic = false;
            rb.useGravity = true;

            var cam = Camera.main;
            Vector3 dir = Vector3.up * popUpBias;
            if (cam) dir += cam.transform.forward;
            dir.Normalize();

            rb.AddForce(dir * popForce, ForceMode.Impulse);
            rb.AddTorque(Random.onUnitSphere * spinTorque, ForceMode.Impulse);

            StartCoroutine(SpawnReplacementAfter(replaceDelay));
        }
        else
        {
            // scripted fly-off
            StartCoroutine(FlyOffAndReplace());
        }

        Debug.Log("Wheel removed!");
    }

    // ---------- Coroutines ----------
    IEnumerator FlyOffAndReplace()
    {
        var cam = Camera.main;
        Vector3 dir = (Vector3.up * popUpBias) + (cam ? cam.transform.forward : Vector3.forward);
        dir.Normalize();

        float t = 0f;
        while (t < flyDuration)
        {
            t += Time.deltaTime;
            transform.position += dir * (flySpeed * Time.deltaTime);
            transform.Rotate(Vector3.up, flySpin * Time.deltaTime, Space.World);
            yield return null;
        }

        yield return new WaitForSeconds(replaceDelay);
        DoSpawnReplacement();

        // finished this flow
        onWheelRemoved?.Invoke();

        if (destroyOld) Destroy(gameObject);
        else gameObject.SetActive(false);
    }

    IEnumerator SpawnReplacementAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        DoSpawnReplacement();

        // finished this flow
        onWheelRemoved?.Invoke();

        if (destroyOld) Destroy(gameObject, 1.0f); // give physics time to fly off
        else gameObject.SetActive(false);
    }

    void DoSpawnReplacement()
    {
        if (!replacementPrefab)
        {
            Debug.LogWarning($"[{name}] No replacementPrefab assigned.");
            return;
        }

        Vector3 targetPos = replacementAnchor ? replacementAnchor.position : startPos;
        Quaternion targetRot = replacementAnchor ? replacementAnchor.rotation : startRot;
        Transform parentForClone = replacementAnchor ? replacementAnchor.parent : transform.parent;

        // spawn off to the left in world space (adjust distance as needed)
        Vector3 startPosOffset = targetPos + Vector3.left * 5f;

        // IMPORTANT: spawn unparented, then SetParent(..., true) to preserve world scale
        var clone = Instantiate(replacementPrefab, startPosOffset, targetRot);
        clone.transform.SetParent(parentForClone, true);         // keep world pos/rot/scale
        clone.name = replacementPrefab.name + "_Clone";
        clone.layer = gameObject.layer;                          // keep visible layer

        Debug.Log($"[{name}] Spawned '{clone.name}' at {clone.transform.position}, target {targetPos}");

        // make sure it’s armed/visible if it has these scripts
        var removable = clone.GetComponent<WheelRemovable>();
        if (removable) removable.isReady = true;

        var glow = clone.GetComponent<WheelGlow>();
        if (glow) glow.EnableGlow();

        // animate slide-in ON THE CLONE so destroying this object won't cancel it
        var mover = clone.AddComponent<SlideInMover>();
        mover.Begin(targetPos, 0.75f);
    }

    // ---------- Material helpers ----------
    void EnableEmission(bool on)
    {
        if (!matInstance) return;
        if (on) matInstance.EnableKeyword("_EMISSION");
        else matInstance.DisableKeyword("_EMISSION");
    }

    void SetEmission(Color c)
    {
        if (!matInstance) return;

        if (matInstance.HasProperty("_EmissionColor"))
            matInstance.SetColor("_EmissionColor", c);
        else if (matInstance.HasProperty("_BaseColor"))
            matInstance.SetColor("_BaseColor", c);
        else if (matInstance.HasProperty("_Color"))
            matInstance.SetColor("_Color", c);
    }
}

/// <summary>
/// Runs a slide-in animation on the object it’s attached to.
/// Kept in the same file for convenience.
/// </summary>

