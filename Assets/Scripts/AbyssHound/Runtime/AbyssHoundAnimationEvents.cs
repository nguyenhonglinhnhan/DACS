using UnityEngine;
// Optional visual marker for debugging; damage is authoritative in fixed-step Controller.
public sealed class AbyssHoundAnimationEvents : MonoBehaviour {
    public bool logCues;
    public void OnAnimationCue(string cue){if(logCues)Debug.Log(cue,this);}
}
