using UnityEngine;
using System.Linq;


[RequireComponent(typeof(Collider))]
public class NutSocket : MonoBehaviour
{
    [HideInInspector] public NutPlacementManager manager;
    Renderer[] rends;
    Material[] mats;
    bool isActive, isDone;

    [Header("Visual pulse")]
    public float pulseSpeed = 3f;
    public float minIntensity = 0.5f;
    public float maxIntensity = 2.0f;

    [HideInInspector] public bool isPlaced = false;

    public void DisableClickIfAvailable()
    {
        if (TryGetComponent<Collider>(out var c))
            c.enabled = false;
    }

    public void EnableClickIfAvailable()
    {
        if (TryGetComponent<Collider>(out var c))
            c.enabled = true;
    }


    void Awake()
    {
        rends = GetComponentsInChildren<Renderer>(true);
        mats = rends != null ? rends.SelectMany(r => r.materials).ToArray() : System.Array.Empty<Material>();
        EnableEmission(true);
    }

    void Update()
    {
        if (!isActive) return;
        float t = (Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f);
        float intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
        SetEmissionColor(_activeColor * intensity);
    }

    // seating helpers (customize if your nut needs a different offset/orient)
    public Vector3 SeatPosition() => transform.position;
    public Quaternion SeatRotation() => transform.rotation;

    // click
    void OnMouseDown()
    {
        if (isDone) return;
        if (isPlaced) return;

        // If this socket uses spin-to-tighten, let that script handle placement.
        if (GetComponent<SpinToTighten>() != null)
            return;

        // Otherwise allow click-to-place (legacy flow).
        manager?.TryPlaceAt(this);
    }


    // state + color
    Color _activeColor, _idleColor, _doneColor;

    public void SetIdle(Color c)
    {
        isActive = false; isDone = false;
        _idleColor = c;
        SetEmissionColor(Color.black); // fully off
        SetVisible(false);             // hide ring when idle
    }

    public void SetActive(Color c)
    {
        _activeColor = c;
        isActive = true;
        SetVisible(true);              // show ring only when active
    }

    public void SetDone(Color c)
    {
        isActive = false; isDone = true;
        _doneColor = c;
        SetEmissionColor(Color.black); // turn off glow
        SetVisible(false);             // hide when done
    }

    // Helper to show/hide renderers
    void SetVisible(bool visible)
    {
        if (rends == null) return;
        foreach (var r in rends)
        {
            if (r) r.enabled = visible;
        }
    }


    void EnableEmission(bool on)
    {
        foreach (var m in mats)
        {
            if (!m) continue;
            if (on) m.EnableKeyword("_EMISSION");
            else m.DisableKeyword("_EMISSION");
        }
    }

    void SetEmissionColor(Color c)
    {
        foreach (var m in mats)
        {
            if (!m) continue;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c);
            else if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }
    }
}
