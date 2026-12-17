using TaotieBoss;
using UnityEngine;

namespace JadeSerpentGame
{
    [DisallowMultipleComponent]
    public sealed class JadeSerpentPoison : MonoBehaviour
    {
        private ITaotieTarget target;
        private Animator aura;
        private float next, expires, interval;
        private int damage;

        public void Apply(ITaotieTarget player, JadeSerpentConfig config, Animator fx)
        {
            if (!JadeSerpentCombat.Alive(player) || config.poisonDamage <= 0 || config.poisonDuration <= 0) return;
            // Đòn mới làm mới thời hạn, không chồng nhiều lượt độc và không dời nhịp sắp tới.
            if (target == null || Time.time > expires)
            {
                interval = Mathf.Max(.05f, config.poisonInterval);
                next = Time.time + interval;
            }
            target = player;
            expires = Time.time + config.poisonDuration;
            damage = Mathf.CeilToInt(config.poisonDamage);
            if (!aura)
                aura = JadeSerpentCombat.SpawnFx(fx, 14, "PoisonStatus", player.Hurtbox.bounds.center, -1, .65f);
            enabled = true;
        }

        private void Update()
        {
            if (!JadeSerpentCombat.Alive(target)) { enabled = false; return; }
            while (next <= expires + .0001f && Time.time >= next)
            {
                next += interval;
                target.ReceiveTaotieHit(damage, Vector2.zero);
                if (!JadeSerpentCombat.Alive(target)) { enabled = false; return; }
            }
            if (Time.time >= expires) enabled = false;
        }

        private void LateUpdate()
        {
            if (aura && JadeSerpentCombat.Alive(target)) aura.transform.position = target.Hurtbox.bounds.center;
        }

        private void OnDisable()
        {
            target = null;
            if (aura) Destroy(aura.gameObject);
            aura = null;
        }
    }
}
