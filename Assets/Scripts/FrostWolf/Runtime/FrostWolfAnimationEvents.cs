using UnityEngine;
namespace FrostGame.Enemies
{
    // Attach to the same child GameObject as Animator, not only to root.
    public sealed class FrostWolfAnimationEvents : MonoBehaviour
    {
        public FrostWolfController wolf;
        void Awake(){if(!wolf)wolf=GetComponentInParent<FrostWolfController>();}
        public void AttackVFX(){if(wolf)wolf.AttackVFXEvent();}
        public void AttackHit(){if(wolf)wolf.AttackHitEvent();}
        public void SkillLaunch(){if(wolf)wolf.SkillLaunchEvent();}
        public void SkillLanding(){if(wolf)wolf.SkillLandingEvent();}
        public void DeathVFX(){if(wolf)wolf.DeathVFXEvent();}
    }
}
