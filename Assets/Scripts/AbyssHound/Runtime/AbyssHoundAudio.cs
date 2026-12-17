using UnityEngine;
public sealed class AbyssHoundAudio : MonoBehaviour {
    public AudioSource source; public AudioClip attack,howl,hurt,death,spawn,enrage;
    public void Play(AudioClip clip){if(source&&clip)source.PlayOneShot(clip);}
}
