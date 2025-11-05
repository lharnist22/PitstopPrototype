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
    public AudioClip placeSfx;
    [Range(0f, 1f)] public float sfxVolume = 0.9f;
    public bool sfxAtStart = true;
    public bool randomizePitch = false;
    [Range(0.5f, 1.5f)] public float pitchRangeMin = 0.95f;
    [Range(0.5f, 1.5f)] public float pitchRangeMax = 1.05f;
    [Range(0f, 1f)] public float minInterval = 0.1f; // seconds

    [Header("Events")]
    public UnityEvent onAllNutsPlaced;

    AudioSource _sharedSource;
    float _lastPlayTime;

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

        // Restore placed sockets and find next index
        int firstUnplacedIndex = 0;

        for (int i = 0; i < sockets.Length; i++)
        {
            var s = sockets[i];

            if (PitstopState.Instance && PitstopState.Instance.IsPlaced(s.name))
            {
                // If the socket already has a placed nut (marker), don't spawn again
                var existing = FindPlacedNutIn(s.transform);
                if (!existing && nutPrefab)
                {
                    var nut = Instantiate(nutPrefab, s.SeatPosition(), s.SeatRotation());
                    nut.transform.SetParent(s.transform, true); // keep world transform
                    nut.transform.localScale = Vector3.one * nutScaleMultiplier;
                    nut.name = nutPrefab.name + "_Placed_Restored";
                    if (!nut.GetComponent<PlacedNutMarker>()) nut.AddComponent<PlacedNutMarker>(); // <-- MARKER
                }

                s.SetDone(doneColor);
                s.DisableClickIfAvailable();
                s.isPlaced = true; // optional field on NutSocket (see note below)
                firstUnplacedIndex = i + 1;
            }
            else
            {
                s.SetIdle(idleColor);
                s.EnableClickIfAvailable();
            }
        }

        index = Mathf.Clamp(firstUnplacedIndex, 0, sockets.Length);
        if (index < sockets.Length) sockets[index].SetActive(activeColor);
        else onAllNutsPlaced?.Invoke();
    }

    public void TryPlaceAt(NutSocket socket)
    {
        // already placed? skip
        if (SocketHasPlacedNut(socket)) return;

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

        // --- If something already created a nut (e.g., preview promotion), don't spawn a second one
        var existing = FindPlacedNutIn(socket.transform);
        GameObject nut;
        if (existing)
        {
            nut = existing.gameObject;
        }
        else
        {
            // spawn above socket
            Vector3 targetPos = socket.SeatPosition();
            Quaternion targetRot = socket.SeatRotation();
            Vector3 spawnPos = targetPos + socket.transform.up * dropHeight;

            // Spawn unparented (keeps original prefab scale), then parent with world scale intact
            nut = Instantiate(nutPrefab, spawnPos, targetRot);
            nut.transform.SetParent(socket.transform, true); // keep world position/rotation/scale
            nut.name = nutPrefab.name + "_Placed";
            nut.transform.localScale = Vector3.one * nutScaleMultiplier;

            if (!nut.GetComponent<PlacedNutMarker>()) nut.AddComponent<PlacedNutMarker>(); // <-- MARKER

            // SFX at start (optional)
            if (sfxAtStart && placeSfx)
                PlayExclusive(placeSfx, sfxVolume, randomizePitch ? Random.Range(pitchRangeMin, pitchRangeMax) : 1f);

            // descend + spin
            float t = 0f;
            float totalAngle = 360f * tightenTurns;
            Vector3 targetPosLocal = socket.SeatPosition();
            while (t < screwInTime)
            {
                t += Time.deltaTime;
                float a = Mathf.SmoothStep(0f, 1f, t / screwInTime);
                nut.transform.position = Vector3.Lerp(spawnPos, targetPos, a);
                nut.transform.Rotate(socket.transform.up, -totalAngle * Time.deltaTime / screwInTime, Space.World);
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
        }

        // SFX at end (optional, only if we didn’t already play at start)
        if (!sfxAtStart && placeSfx)
            PlayExclusive(placeSfx, sfxVolume, randomizePitch ? Random.Range(pitchRangeMin, pitchRangeMax) : 1f);

        // mark done & advance
        socket.SetDone(doneColor);
        socket.isPlaced = true; // optional field on NutSocket (see note below)
        PitstopState.Instance?.MarkPlaced(socket.name);

        index++;
        busy = false;

        if (index < sockets.Length)
            sockets[index].SetActive(activeColor);
        else
            onAllNutsPlaced?.Invoke();
    }

    // ---- helper: locate existing placed nut in a socket (prevents doubles)
    PlacedNutMarker FindPlacedNutIn(Transform socketRoot)
    {
        return socketRoot.GetComponentInChildren<PlacedNutMarker>(true);
    }

    bool SocketHasPlacedNut(NutSocket socket)
    {
        return FindPlacedNutIn(socket.transform) != null || socket.isPlaced;
    }

    // ---- helper: guaranteed one-shot that isn't distance-attenuated ----
    void PlayExclusive(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (!clip) return;

        if (!_sharedSource)
        {
            _sharedSource = gameObject.AddComponent<AudioSource>();
            _sharedSource.playOnAwake = false;
            _sharedSource.loop = false;
            _sharedSource.spatialBlend = 0f; // 2D
        }

        // prevent overlapping sounds (cooldown)
        if (Time.unscaledTime - _lastPlayTime < minInterval)
            return;

        if (_sharedSource.isPlaying)
            _sharedSource.Stop(); // stop current, start new

        _sharedSource.clip = clip;
        _sharedSource.volume = Mathf.Clamp01(volume);
        _sharedSource.pitch = Mathf.Clamp(pitch, 0.1f, 3f);
        _sharedSource.Play();
        _lastPlayTime = Time.unscaledTime;
    }
}
