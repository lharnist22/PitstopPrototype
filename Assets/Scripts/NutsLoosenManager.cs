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



    private int currentIndex;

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
    }

    public void TryLoosen(LugNut nut)
    {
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

        // Optional visual FX per nut
        nut.PlayLoosenFX();

        // ✅ Bullet-proof SFX every time (2D so distance doesn't mute it)
        if (loosenSfx != null)
            PlayOneShot2D(loosenSfx, sfxVolume);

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

    // ---- helper: guaranteed one-shot that isn't distance-attenuated ----
    void PlayOneShot2D(AudioClip clip, float volume)
    {
        if (clip == null) return;

        var go = new GameObject("OneShotSFX_Nut");
        DontDestroyOnLoad(go);                    // survive scene load momentarily if needed
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume);
        src.spatialBlend = 0f;                    // 0 = 2D (no distance falloff)
        src.playOnAwake = false;
        src.loop = false;
        src.Play();
        Destroy(go, clip.length + 0.05f);         // clean up after playing
    }



}
