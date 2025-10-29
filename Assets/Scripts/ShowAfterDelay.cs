using UnityEngine;
using TMPro; // Only needed if you’re using TextMeshPro

public class ShowAfterDelay : MonoBehaviour
{
    [Tooltip("Seconds to wait before enabling this UI object")]
    public float delay = 3f;

    void Start()
    {
        // Hide immediately on start
        gameObject.SetActive(false);

        // Start the delayed reveal
        Invoke(nameof(ShowNow), delay);
    }

    void ShowNow()
    {
        gameObject.SetActive(true);
    }
}
