using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    private const string SavedSceneKey = "DACS_SavedMap";

    [SerializeField] private string firstMapScene = "Map2";

    public void ContinueGame()
    {
        string target = PlayerPrefs.GetString(SavedSceneKey, firstMapScene);
        if (string.IsNullOrEmpty(target)) target = firstMapScene;
        SceneManager.LoadScene(target);
    }

    public void StartJourney()
    {
        PlayerPrefs.SetString(SavedSceneKey, firstMapScene);
        PlayerPrefs.Save();
        SceneManager.LoadScene(firstMapScene);
    }

    public void GoToMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
