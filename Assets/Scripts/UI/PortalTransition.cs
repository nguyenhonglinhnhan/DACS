using UnityEngine;
using UnityEngine.SceneManagement;

public class PortalTransition : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "MapBang";
    private bool triggered;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered) return;
        if (!other.CompareTag("Player")) return;

        triggered = true;
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            PlayerPrefs.SetString("DACS_SavedMap", nextSceneName);
            PlayerPrefs.Save();
            SceneManager.LoadScene(nextSceneName);
        }
    }
}
