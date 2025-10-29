using System.Collections.Generic;
using UnityEngine;

public class WheelGlow : MonoBehaviour
{
    [Header("Glow")]
    public bool startGlowing = true;
    public Color glowColor = Color.green; // base color (HDR allowed)
    [Range(0f, 12f)] public float glowIntensity = 6f; // raise for stronger bloom
    public float pulseSpeed = 0f; // 0 = no pulse

    List<Renderer> renderers = new();
    List<Material> mats = new();
    bool glowing;

    void Awake()
    {
        GetComponentsInChildren(true, renderers);

        // make unique instances so we don't edit shared assets
        foreach (var r in renderers)
        {
            if (!r) continue;
            var instanced = r.materials;   // forces instances
            mats.AddRange(instanced);
            r.materials = instanced;       // reassign in case Unity duplicated the array
        }

        if (startGlowing) EnableGlow();
        else DisableGlow();
    }

    void Update()
    {
        if (!glowing || pulseSpeed <= 0f) return;

        // simple pulse 0.5..1.0
        float a = 0.75f + 0.25f * Mathf.Sin(Time.time * pulseSpeed);
        SetEmission(glowColor, glowIntensity * a);
    }

    // ---- public API ----
    public void EnableGlow()
    {
        glowing = true;
        foreach (var m in mats)
        {
            if (!m) continue;
            m.EnableKeyword("_EMISSION");
        }
        SetEmission(glowColor, glowIntensity);
    }

    public void DisableGlow()
    {
        glowing = false;
        foreach (var m in mats)
        {
            if (!m) continue;
            m.SetColor("_EmissionColor", Color.black);
            m.DisableKeyword("_EMISSION");
        }
    }

    // intensity is an HDR multiplier; higher = brighter/bloomier
    void SetEmission(Color color, float intensity)
    {
        // URP expects _EmissionColor; HDR brightness via color * intensity
        Color hdr = color * Mathf.Max(0f, intensity);
        foreach (var m in mats)
        {
            if (!m) continue;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", hdr);
            else if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", hdr); // fallback
        }
    }
}
