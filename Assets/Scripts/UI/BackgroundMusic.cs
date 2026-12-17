using UnityEngine;

public class BackgroundMusic : MonoBehaviour
{
    private static BackgroundMusic instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        var audio = GetComponent<AudioSource>();
        if (audio != null && !audio.isPlaying)
        {
            audio.loop = true;
            audio.Play();
        }
    }
}
