using UnityEngine;
using UnityEngine.SceneManagement;

public class GameFlow : MonoBehaviour
{
    [Tooltip("Exact scene names as they appear in Build Settings")]
    public string[] sequence = { "Intro", "RemoveScrews", "RemoveWheel", "ReplaceScrews", "Outro" };

    private static GameFlow _instance;
    private int currentIndex = 0;

    void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        // Sync currentIndex to whichever scene is loaded right now (useful in testing)
        var active = SceneManager.GetActiveScene().name;
        for (int i = 0; i < sequence.Length; i++)
            if (sequence[i] == active) { currentIndex = i; break; }
    }

    public void Next()
    {
        if (currentIndex + 1 < sequence.Length)
        {
            currentIndex++;
            SceneManager.LoadScene(sequence[currentIndex]);
        }
        else
        {
            Debug.Log("GameFlow: Reached end of sequence.");
        }
    }

    public void GoTo(string sceneName)
    {
        for (int i = 0; i < sequence.Length; i++)
        {
            if (sequence[i] == sceneName)
            {
                currentIndex = i;
                SceneManager.LoadScene(sceneName);
                return;
            }
        }
        Debug.LogWarning($"GameFlow: Scene '{sceneName}' not found in sequence.");
    }

    // Optional helper for UI Buttons
    public static GameFlow Instance => _instance;
}
