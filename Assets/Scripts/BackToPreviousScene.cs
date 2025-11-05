using UnityEngine;
using UnityEngine.SceneManagement;

public class BackToPreviousScene : MonoBehaviour
{
    public string fallbackScene = "Intro"; // in case no previous is saved

    public void GoBack()
    {
        string prev = PlayerPrefs.GetString("ReturnScene", fallbackScene);
        if (string.IsNullOrEmpty(prev)) prev = fallbackScene;

        // Optional: clear key so future behavior is explicit
        PlayerPrefs.DeleteKey("ReturnScene");

        SceneManager.LoadScene(prev);
    }
}
