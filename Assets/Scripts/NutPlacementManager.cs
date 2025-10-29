using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class NutPlacementManager : MonoBehaviour
{
    [Header("Order of sockets (click order)")]
    public NutSocket[] sockets;

    [Header("Nut prefab to place (your screw/bolt)")]
    public GameObject nutPrefab;

    [Header("Animation")]
    public float dropHeight = 0.35f;   // spawn this far above socket
    public float screwInTime = 0.6f;   // time to descend
    public float tightenTurns = 2.5f;  // how many spins while tightening (in full turns)
    public float finalPressTime = 0.2f;// small press at end

    [Header("Scaling")]
    public float nutScaleMultiplier = 1.0f; // 1 = original size, 2 = double, 0.5 = half

    [Header("Colors")]
    public Color idleColor = new(0.6f, 0.6f, 0.6f);
    public Color activeColor = Color.red;
    public Color doneColor = new(0.3f, 0.3f, 0.3f);

    [Header("Audio")]
    public AudioClip placeSfx;                 // drag your "ratchet/tighten" clip here
    [Range(0f, 1f)] public float sfxVolume = 0.9f;
    public bool sfxAtStart = true;            // true = play when the nut starts dropping; false = when fully seated
    public bool randomizePitch = false;
    [Range(0.5f, 1.5f)] public float pitchRangeMin = 0.95f;
    [Range(0.5f, 1.5f)] public float pitchRangeMax = 1.05f;

    [Header("Events")]
    public UnityEvent onAllNutsPlaced;

    int index = 0;
    bool busy = false;

    void Start()
    {
        if (sockets == null || sockets.Length == 0)
        {
            sockets = GetComponentsInChildren<NutSocket>(true);
        }
        sockets = sockets.Where(s => s != null).ToArray();

        foreach (var s in sockets)
        {
            s.manager = this;
            s.SetIdle(idleColor);
        }
        if (sockets.Length > 0)
            sockets[0].SetActive(activeColor);
    }

    public void TryPlaceAt(NutSocket socket)
    {
        if (busy) return;
        if (index >= sockets.Length) return;
        var expected = sockets[index];
        if (socket != expected) return;

        if (!nutPrefab) { Debug.LogWarning("NutPlacementManager: nutPrefab not assigned."); return; }
        StartCoroutine(PlaceRoutine(socket));
    }

    IEnumerator PlaceRoutine(NutSocket socket)
    {
        busy = true;

        // spawn above socket
        Vector3 targetPos = socket.SeatPosition();
        Quaternion targetRot = socket.SeatRotation();
        Vector3 spawnPos = targetPos + socket.transform.up * dropHeight;

        // Spawn unparented (keeps original prefab scale), then parent with world scale intact
        var nut = Instantiate(nutPrefab, spawnPos, targetRot);
        nut.transform.SetParent(socket.transform, true); // keep world position/rotation/scale
        nut.name = nutPrefab.name + "_Placed";
        // Apply manual scaling
        nut.transform.localScale = Vector3.one * nutScaleMultiplier;

        // SFX at start (optional)
        if (sfxAtStart && placeSfx)
            PlayOneShot2D(placeSfx, sfxVolume, randomizePitch ? Random.Range(pitchRangeMin, pitchRangeMax) : 1f);

        // descend + spin
        float t = 0f;
        float totalAngle = 360f * tightenTurns;
        while (t < screwInTime)
        {
            t += Time.deltaTime;
            float a = Mathf.SmoothStep(0f, 1f, t / screwInTime);
            nut.transform.position = Vector3.Lerp(spawnPos, targetPos, a);
            nut.transform.Rotate(socket.transform.up, totalAngle * Time.deltaTime / screwInTime, Space.World);
            yield return null;
        }
        nut.transform.position = targetPos;

        // small final press
        t = 0f;
        Vector3 pressStart = targetPos + socket.transform.up * 0.02f;
        nut.transform.position = pressStart;
        while (t < finalPressTime)
        {
            t += Time.deltaTime;
            float a = Mathf.SmoothStep(0f, 1f, t / finalPressTime);
            nut.transform.position = Vector3.Lerp(pressStart, targetPos, a);
            yield return null;
        }

        // SFX at end (optional)
        if (!sfxAtStart && placeSfx)
            PlayOneShot2D(placeSfx, sfxVolume, randomizePitch ? Random.Range(pitchRangeMin, pitchRangeMax) : 1f);

        // mark done & advance
        socket.SetDone(doneColor);
        index++;
        busy = false;

        if (index < sockets.Length)
            sockets[index].SetActive(activeColor);
        else
            onAllNutsPlaced?.Invoke();
    }

    // ---- helper: guaranteed one-shot that isn't distance-attenuated ----
    void PlayOneShot2D(AudioClip clip, float volume, float pitch = 1f)
    {
        if (!clip) return;
        var go = new GameObject("OneShotSFX_Place");
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume);
        src.pitch = Mathf.Clamp(pitch, 0.1f, 3f);
        src.spatialBlend = 0f;    // 0 = 2D (no distance falloff). Set to 1f for 3D if you prefer.
        src.playOnAwake = false;
        src.loop = false;
        src.Play();
        Destroy(go, clip.length + 0.05f);
    }
}
