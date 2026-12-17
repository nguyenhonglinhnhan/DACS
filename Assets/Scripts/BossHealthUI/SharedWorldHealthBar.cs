using JadeSerpentGame;
using FrostGame.Enemies;
using SG;
using UnityEngine;
using UnityEngine.UI;

namespace BossUI
{
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
    public sealed class SharedWorldHealthBar : MonoBehaviour
    {
        public const float FullWidth = 630f;
        public RectTransform hpMask, damageMask;
        public Image energy;
        [Min(0f)] public float delayHold = .2f, hideDelay = 2f;
        [Min(.01f)] public float delaySpeed = 1.3f;
        private CanvasGroup visibility;
        private JadeSerpentHealth jade;
        private JadeSerpentAI jadeAI;
        private SerpentGuardianAI guardian;
        private FrostWolfAI wolf;
        private AbyssHoundController hound;
        private float delayed = 1f, actual = 1f, holdUntil, visibleUntil, deathAt = -1f;
        private bool engaged;

        private void OnEnable()
        {
            visibility = GetComponent<CanvasGroup>();
            visibility.alpha = 0f;
            jade = GetComponentInParent<JadeSerpentHealth>();
            jadeAI = GetComponentInParent<JadeSerpentAI>();
            guardian = GetComponentInParent<SerpentGuardianAI>();
            wolf = GetComponentInParent<FrostWolfAI>();
            hound = GetComponentInParent<AbyssHoundController>();
            delayed = actual = 1f;
            deathAt = -1f;
            engaged = false;
            visibleUntil = holdUntil = 0f;
            if (jade) jade.Changed += SetHealth;
        }

        private void Start()
        {
            if (jade && jade.MaxHP > 0f) ResetHealth(jade.HP, jade.MaxHP);
        }

        private void OnDisable()
        {
            if (jade) jade.Changed -= SetHealth;
        }

        public void SetHealth(float hp, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(hp / max) : 0f;
            if (ratio < actual)
            {
                holdUntil = Time.time + delayHold;
                visibleUntil = Time.time + hideDelay;
            }
            else delayed = ratio;
            actual = ratio;
            if (hp <= 0f && deathAt < 0f) { deathAt = Time.time; delayed = 0f; }
            if (hp > 0f) deathAt = -1f;
            ApplyWidth(hpMask, actual);
            ApplyWidth(damageMask, delayed);
        }

        public void ResetHealth(float hp, float max)
        {
            delayed = actual = max > 0f ? Mathf.Clamp01(hp / max) : 0f;
            deathAt = hp <= 0f ? Time.time : -1f;
            holdUntil = visibleUntil = 0f;
            ApplyWidth(hpMask, actual);
            ApplyWidth(damageMask, delayed);
        }

        private void LateUpdate()
        {
            bool now = jadeAI ? jadeAI.Engaged : (guardian && guardian.Engaged) || (wolf && wolf.Target) || (hound && hound.Engaged);
            if (engaged && !now) visibleUntil = Time.time + hideDelay;
            engaged = now;
            if (Time.time >= holdUntil && delayed != actual)
            {
                delayed = Mathf.MoveTowards(delayed, actual, delaySpeed * Time.deltaTime);
                ApplyWidth(damageMask, delayed);
            }
            bool show = deathAt >= 0f ? Time.time < deathAt + .3f : engaged || Time.time < visibleUntil;
            visibility.alpha = Mathf.MoveTowards(visibility.alpha, show ? 1f : 0f, Time.deltaTime / (show ? .15f : .2f));
            if (energy) energy.color = new Color(1f, 1f, 1f, .6f + .2f * Mathf.Sin(Time.time * 5.03f));
        }

        private static void ApplyWidth(RectTransform mask, float ratio)
        {
            if (!mask) return;
            mask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, FullWidth * ratio);
            if (mask.gameObject.activeSelf != (ratio > 0f)) mask.gameObject.SetActive(ratio > 0f);
        }
    }
}
