using UnityEngine;
using UnityEngine.UI;

namespace JadeSerpentGame
{
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
    public sealed class JadeSerpentHealthUI : MonoBehaviour
    {
        public JadeSerpentHealth health;
        public JadeSerpentAI ai;
        public RectTransform hpMask, damageMask;
        public Image energy;
        [Min(0f)] public float delayHold = .2f, hideDelay = 2f;
        [Min(.01f)] public float delaySpeed = 1.3f;
        public const float FullWidth = 630f;
        private CanvasGroup visibility;
        private float delayed, actual, holdUntil, visibleUntil, deathAt;
        private bool engaged;

        private void OnEnable()
        {
            visibility = GetComponent<CanvasGroup>();
            visibility.alpha = 0f;
            // Nếu Awake của quái chạy sau, Changed sẽ cập nhật tỉ lệ khi HP khởi tạo.
            delayed = actual = health.MaxHP > 0f ? Mathf.Clamp01(health.HP / health.MaxHP) : 1f;
            deathAt = actual <= 0f ? Time.time - 1f : -1f;
            visibleUntil = holdUntil = 0f;
            engaged = false;
            health.Changed += SetHP;
            ApplyWidth(hpMask, actual);
            ApplyWidth(damageMask, delayed);
        }

        private void OnDisable()
        {
            if (health) health.Changed -= SetHP;
        }

        private void SetHP(float hp, float max)
        {
            float ratio = Mathf.Clamp01(hp / max);
            if (ratio < actual)
            {
                // Vàng giữ mốc cũ khi bị đánh liên tiếp, xanh cập nhật ngay.
                holdUntil = Time.time + delayHold;
                visibleUntil = Time.time + hideDelay;
            }
            else delayed = ratio;
            actual = ratio;
            if (hp <= 0f)
            {
                deathAt = Time.time;
                delayed = 0f;
                ApplyWidth(damageMask, 0f);
            }
            ApplyWidth(hpMask, actual);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            bool dead = deathAt >= 0f;
            if (engaged && !ai.Engaged) visibleUntil = Time.time + hideDelay;
            engaged = ai.Engaged;
            if (Time.time >= holdUntil && delayed != actual)
            {
                delayed = Mathf.MoveTowards(delayed, actual, delaySpeed * dt);
                ApplyWidth(damageMask, delayed);
            }

            // Khi chết, để trống thanh một lát trước khi ẩn cả khung.
            bool show = dead ? Time.time < deathAt + .3f : engaged || Time.time < visibleUntil;
            visibility.alpha = Mathf.MoveTowards(visibility.alpha, show ? 1f : 0f, dt / (show ? .15f : .2f));
            if (visibility.alpha > 0f)
                energy.color = new Color(1f, 1f, 1f, .6f + .2f * Mathf.Sin(Time.time * 5.03f));
        }

        // Chỉ cắt phần màu, không co hình hoa văn hoặc lật thanh theo hướng mặt.
        private static void ApplyWidth(RectTransform mask, float ratio)
        {
            mask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, FullWidth * ratio);
            if (mask.gameObject.activeSelf != (ratio > 0f)) mask.gameObject.SetActive(ratio > 0f);
        }
    }
}
