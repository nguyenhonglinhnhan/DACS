using System;
using UnityEngine;
namespace TaotieBoss {
    // Attach to Visual, the same GameObject as Animator.
    public class TaotieAnimationEvents : MonoBehaviour {
        public event Action<string,int> Fired;
        void Emit(string name,AnimationEvent e){
            if(e==null || !e.isFiredByAnimator)return;
            Fired?.Invoke(name,e.animatorStateInfo.fullPathHash);
        }
        public void AE_BiteHit(AnimationEvent e)=>Emit(nameof(AE_BiteHit),e);
        public void AE_ClawHit(AnimationEvent e)=>Emit(nameof(AE_ClawHit),e);
        public void AE_StartPull(AnimationEvent e)=>Emit(nameof(AE_StartPull),e);
        public void AE_StopPull(AnimationEvent e)=>Emit(nameof(AE_StopPull),e);
        public void AE_DevourHit(AnimationEvent e)=>Emit(nameof(AE_DevourHit),e);
        public void AE_PlayShockwave(AnimationEvent e)=>Emit(nameof(AE_PlayShockwave),e);
        public void AE_StartDash(AnimationEvent e)=>Emit(nameof(AE_StartDash),e);
        public void AE_StopDash(AnimationEvent e)=>Emit(nameof(AE_StopDash),e);
        public void AE_StartAbsorbVFX(AnimationEvent e)=>Emit(nameof(AE_StartAbsorbVFX),e);
        public void AE_Heal(AnimationEvent e)=>Emit(nameof(AE_Heal),e);
        public void AE_EnableDefense(AnimationEvent e)=>Emit(nameof(AE_EnableDefense),e);
        public void AE_DisableDefense(AnimationEvent e)=>Emit(nameof(AE_DisableDefense),e);
        public void AE_EnableInvincibility(AnimationEvent e)=>Emit(nameof(AE_EnableInvincibility),e);
        public void AE_DisableInvincibility(AnimationEvent e)=>Emit(nameof(AE_DisableInvincibility),e);
        public void AE_FinishTurn(AnimationEvent e)=>Emit(nameof(AE_FinishTurn),e);
        public void AE_Jump(AnimationEvent e)=>Emit(nameof(AE_Jump),e);
        public void AE_FinishLanding(AnimationEvent e)=>Emit(nameof(AE_FinishLanding),e);
        public void AE_ApplyEnrage(AnimationEvent e)=>Emit(nameof(AE_ApplyEnrage),e);
        public void AE_FinishDeath(AnimationEvent e)=>Emit(nameof(AE_FinishDeath),e);
        public void AE_FinishSpawn(AnimationEvent e)=>Emit(nameof(AE_FinishSpawn),e);
        public void AE_FinishAction(AnimationEvent e)=>Emit(nameof(AE_FinishAction),e);
    }
}
