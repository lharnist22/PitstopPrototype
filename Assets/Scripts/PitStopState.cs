using System.Collections.Generic;
using UnityEngine;

public class PitstopState : MonoBehaviour
{
    public static PitstopState Instance { get; private set; }

    // Nuts that were loosened (RemoveScrews scene)
    private readonly HashSet<string> loosened = new();

    // Nuts that were placed/tightened (ReplaceScrews scene)
    private readonly HashSet<string> placed = new();

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // --- API: Loosen ---
    public void MarkLoosened(string nutName) { if (!string.IsNullOrEmpty(nutName)) loosened.Add(nutName); }
    public bool IsLoosened(string nutName) => !string.IsNullOrEmpty(nutName) && loosened.Contains(nutName);

    // --- API: Place/Tighten ---
    public void MarkPlaced(string nutName) { if (!string.IsNullOrEmpty(nutName)) placed.Add(nutName); }
    public bool IsPlaced(string nutName) => !string.IsNullOrEmpty(nutName) && placed.Contains(nutName);

    // Optional: reset APIs if you need to restart
    public void ClearLoosened() => loosened.Clear();
    public void ClearPlaced() => placed.Clear();
}
