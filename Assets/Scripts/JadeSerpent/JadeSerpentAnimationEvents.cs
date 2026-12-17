using System;
using UnityEngine;

namespace JadeSerpentGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class JadeSerpentAnimationEvents : MonoBehaviour
    {
        private Animator animator;
        private long armedId;
        private int armedMotion;

        // AI sẽ đăng ký AnimationSignal khi khởi tạo. Không tự gây sát thương từ Animator.
        private Action<string, long, int, AnimationClip, float> signal;
        public void Bind(Action<string, long, int, AnimationClip, float> callback) => signal = callback;

        private void Awake() => animator = GetComponent<Animator>();

        public void Arm(long id, int motion)
        {
            armedId = id;
            armedMotion = motion;
        }

        private void Send(string name, AnimationEvent e)
        {
            if (e == null || !e.isFiredByAnimator) return;
            if (signal == null)
            {
                // Cho phép xem prefab riêng trước khi nối AI. Chỉ chuyển Spawn về Idle.
                if (name == nameof(AE_FinishSpawn) && animator && e.animatorStateInfo.IsName("Base Layer.Spawn")
                    && animator.GetInteger("Motion") == 9 && !animator.GetBool("IsDead"))
                    animator.SetInteger("Motion", 1);
                return;
            }
            if (armedMotion < 1 || armedMotion > 9 ||
                !e.animatorStateInfo.IsName("Base Layer." + JadeMotion.Name(armedMotion))) return;
            signal(name, armedId, armedMotion, e.animatorClipInfo.clip, e.time);
        }

        public void AE_FinishSpawn(AnimationEvent e)=>Send(nameof(AE_FinishSpawn),e);
        public void AE_StartDash(AnimationEvent e)=>Send(nameof(AE_StartDash),e);
        public void AE_StopDash(AnimationEvent e)=>Send(nameof(AE_StopDash),e);
        public void AE_FinishAction(AnimationEvent e)=>Send(nameof(AE_FinishAction),e);
        public void AE_BiteHit(AnimationEvent e)=>Send(nameof(AE_BiteHit),e);
        public void AE_FirePoison(AnimationEvent e)=>Send(nameof(AE_FirePoison),e);
        public void AE_FinishHurt(AnimationEvent e)=>Send(nameof(AE_FinishHurt),e);
        public void AE_FinishKnockback(AnimationEvent e)=>Send(nameof(AE_FinishKnockback),e);
        public void AE_FinishDeath(AnimationEvent e)=>Send(nameof(AE_FinishDeath),e);
    }
}
