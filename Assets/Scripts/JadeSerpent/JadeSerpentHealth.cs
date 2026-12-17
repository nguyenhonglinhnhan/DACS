using System;
using UnityEngine;

namespace JadeSerpentGame
{
    // Chỉ component này giữ HP. AI xử lý phản ứng, UI đọc tỉ lệ HP.
    [DisallowMultipleComponent, RequireComponent(typeof(JadeSerpentRig))]
    public sealed class JadeSerpentHealth : MonoBehaviour
    {
        private JadeSerpentConfig config;
        public float HP { get; private set; }
        public float MaxHP { get; private set; }
        public bool IsAlive => HP > 0f;
        public event Action<float, float> Changed;
        public event Action<Vector2, bool> Damaged;
        public event Action Died;

        private void Awake()
        {
            config = GetComponent<JadeSerpentRig>().config;
            MaxHP = Mathf.Max(1f, config.maxHP);
            HP = MaxHP;
            Changed?.Invoke(HP, MaxHP);
        }

        // Giữ phần lẻ để đòn nhỏ (ví dụ 5) cũng được giảm đúng 5%.
        public float TakeDamage(float amount, Vector2 origin, bool knockback = false)
        {
            if (!isActiveAndEnabled || !IsAlive || !(amount > 0f) || float.IsInfinity(amount)) return 0f;
            float loss = Mathf.Min(HP, amount * (1f - Mathf.Clamp01(config.damageReduction)));
            if (loss <= 0f) return 0f;
            HP -= loss;
            Changed?.Invoke(HP, MaxHP);
            if (IsAlive) Damaged?.Invoke(origin, knockback);
            else Died?.Invoke();
            return loss;
        }
    }
}
