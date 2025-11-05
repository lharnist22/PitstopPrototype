using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(-1000)] // ensure this Awake runs very early
public class NutLoosenManager : MonoBehaviour
{
    [Header("Auto-collect all LugNuts in the scene (recommended)")]
    public bool autoCollectAll = true;

    [Header("Optional: manual list (ignored if autoCollectAll = true)")]
    public LugNut[] nuts;

    [Header("Colors")]
    public Color defaultColor = new Color(0.6f, 0.6f, 0.6f);
    public Color activeColor = Color.red;
    public Color doneColor = new Color(0.3f, 0.3f, 0.3f);

    [Header("Events")]
    public UnityEvent onAllNutsLoosened;
    // NutsLoosenManager.cs (top of the class)
    [Header("Audio")]
    public AudioSource sfxSource;      // drag your AudioSource here (on this object)
    public AudioClip loosenSfx;        // drag your .wav/.mp3 here
    [Range(0f, 1f)] public float sfxVolume = 0.9f;
    [Tooltip("Ignore retriggers while a sound is still playing")]
    public bool exclusivePlayback = true;
    [Tooltip("Minimum time between SFX plays (seconds)")]
    public float minInterval = 0.12f;

    float _lastPlayTime;



    private int currentIndex;

    void PlayExclusive(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (!clip) return;
        if (!sfxSource)
        {
            // build a safe 2D source on first use
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f; // 2D
        }

        // throttle
        if (Time.unscaledTime - _lastPlayTime < minInterval) return;

        if (exclusivePlayback && sfxSource.isPlaying)
            return; // ignore retrigger while current plays

        sfxSource.pitch = Mathf.Clamp(pitch, 0.1f, 3f);
        sfxSource.volume = Mathf.Clamp01(volume);
        sfxSource.clip = clip;
        sfxSource.Play();
        _lastPlayTime = Time.unscaledTime;
    }

    void Awake()
    {
        // Collect nuts
        if (autoCollectAll || nuts == null || nuts.Length == 0)
        {
#if UNITY_2023_1_OR_NEWER
            nuts = FindObjectsByType<LugNut>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            nuts = FindObjectsOfType<LugNut>(true);
#endif
        }

        if (nuts == null || nuts.Length == 0)
        {
            Debug.LogError("NutLoosenManager: No LugNut components found in the scene.");
            return;
        }

        // (Optional) deterministic order by name (rename as Nut1, Nut2, etc.)
        nuts = nuts.Where(n => n != null).OrderBy(n => n.name, StringComparer.Ordinal).ToArray();

        // Link manager + reset visuals
        foreach (var nut in nuts)
        {
            nut.manager = this;          // <-- critical
            nut.ResetLoosen();
            nut.SetColor(defaultColor);
        }

        currentIndex = 0;
    }

    void Start()
    {
        // Highlight the first nut after all Awakes have run
        if (nuts != null && nuts.Length > 0)
        {
            nuts[0].SetColor(activeColor);
            Debug.Log($"NutLoosenManager: initialized {nuts.Length} nuts. First is {nuts[0].name}");
        }

        int firstUnloosenedIndex = 0;

        for (int i = 0; i < nuts.Length; i++)
        {
            var n = nuts[i];

            if (PitstopState.Instance && PitstopState.Instance.IsLoosened(n.name))
            {
                // 👇 NEW: finalize to the same end state as if they were removed in-game
                n.ApplyRestoredLoosened(hideVisuals: true);
                firstUnloosenedIndex = i + 1;
            }
            else
            {
                n.ResetLoosen();       // if you have it
                n.SetColor(defaultColor);
                // make sure they’re visible & clickable if they were hidden before
                foreach (var r in n.GetComponentsInChildren<Renderer>(true))
                    r.enabled = true;
                if (n.TryGetComponent<Collider>(out var col)) col.enabled = true;
                n.gameObject.layer = LayerMask.NameToLayer("Default");
            }
        }

        currentIndex = Mathf.Clamp(firstUnloosenedIndex, 0, nuts.Length);
        if (currentIndex < nuts.Length) nuts[currentIndex].SetColor(activeColor);
        else onAllNutsLoosened?.Invoke();

    }

    public void TryLoosen(LugNut nut)
    {

        // Block any calls until the spin finishes (if required)
        if (nut.requiresSpin && !nut.spinComplete)
        {
            // Optional: play a "nope" sound or shake
            Debug.Log("Wrong nut!");
            return;
        }

        if (nuts == null || nuts.Length == 0) return;
        if (currentIndex >= nuts.Length) return;

        var expected = nuts[currentIndex];
        if (nut != expected)
        {
            Debug.Log($"Clicked {nut.name}, but expected {expected.name}");
            return;
        }

        // Loosen current
        nut.MarkLoosened();
        nut.SetColor(doneColor);
        // already have: nut.MarkLoosened(); nut.SetColor(doneColor);
        PitstopState.Instance?.MarkLoosened(nut.name);


        // Optional visual FX per nut
        nut.PlayLoosenFX();

        // ✅ Bullet-proof SFX every time (2D so distance doesn't mute it)
        if (loosenSfx != null)
            PlayExclusive(loosenSfx, sfxVolume);

        // Advance
        currentIndex++;
        if (currentIndex < nuts.Length)
        {
            nuts[currentIndex].SetColor(activeColor);
        }
        else
        {
            Debug.Log("All lug nuts loosened.");
            onAllNutsLoosened?.Invoke();
        }
    }
}
