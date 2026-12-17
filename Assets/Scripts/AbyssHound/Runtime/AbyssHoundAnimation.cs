using UnityEngine;
[RequireComponent(typeof(Animator))]
public sealed class AbyssHoundAnimation : MonoBehaviour {
    public static readonly int[] Frames={8,8,8,8,8,8,12,8,8,4,6,8,8,12,6,6};
    public static readonly int[] Fps={8,10,18,16,16,12,20,10,20,16,12,10,10,12,12,8};
    public static bool Loop(HoundState s)=>s==HoundState.Idle||s==HoundState.Walk||s==HoundState.Run||s==HoundState.Stun;
    public static float Duration(HoundState s)=>Frames[(int)s]/(float)Fps[(int)s];
    public static float FrameTime(HoundState s,int frame)=>(frame-1)/(float)Fps[(int)s];
    Animator animator;
    void Awake(){animator=GetComponent<Animator>();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;}
    public void Play(HoundState s,float speed){animator.speed=speed;if(animator.runtimeAnimatorController){int hash=Animator.StringToHash("Base Layer."+s);if(animator.HasState(0,hash))animator.Play(hash,0,0);else Debug.LogError("Missing state: "+s,this);}}
}
