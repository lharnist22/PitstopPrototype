using UnityEngine;
using UnityEngine.SceneManagement;

public class GoToManual : MonoBehaviour
{
    public string manualSceneName = "Manual";

    public void OpenManual()
    {
        // remember where we came from
        PlayerPrefs.SetString("ReturnScene", SceneManager.GetActiveScene().name);
        PlayerPrefs.Save();

        // go to manual
        SceneManager.LoadScene(manualSceneName);
    }
}
