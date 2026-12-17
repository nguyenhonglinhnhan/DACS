using UnityEngine;
namespace FrostGame.Enemies
{
    public sealed class FrostWolfAnimation : MonoBehaviour
    {
        public Animator animator;
        string last;
        public void ResetAnimation(){last=null;if(animator){animator.Rebind();animator.Update(0);}}
        public void Play(string state,bool restart=false)
        {
            if(!animator||(!restart&&state==last))return;
            int hash=Animator.StringToHash("Base Layer."+state);
            if(!animator.HasState(0,hash)){Debug.LogWarning("Missing FrostWolf Animator state: "+state,this);return;}
            last=state;animator.Play(hash,0,0);
        }
    }
}
