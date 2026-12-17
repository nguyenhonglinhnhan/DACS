using TaotieBoss;
using UnityEngine;

namespace JadeSerpentGame
{
    [DisallowMultipleComponent, RequireComponent(typeof(JadeSerpentRig))]
    public sealed class JadeSerpentCombat : MonoBehaviour
    {
        [SerializeField] private Animator effectPrefab;
        private JadeSerpentRig rig;
        private readonly RaycastHit2D[] contacts = new RaycastHit2D[16];
        private ContactFilter2D filter;
        private Animator trail;
        private ITaotieTarget victim;
        private Vector2 position;
        private int direction;
        private float life;
        public Animator EffectPrefab => effectPrefab;
        public bool ProjectileActive => life > 0f;

        private void Awake()
        {
            rig = GetComponent<JadeSerpentRig>();
            filter.SetLayerMask(rig.playerMask.value | rig.groundMask.value);
            filter.useTriggers = false;
        }

        // Dùng giao diện nhận đòn sẵn có của PlayerController. Player lướt né có thể từ chối đòn.
        // Không tạo thanh máu hoặc bộ đếm HP thứ hai trên Player.
        public static bool Alive(ITaotieTarget player)
        {
            return player is Component owner && owner && player.IsAlive && player.Hurtbox &&
                   player.Hurtbox.isActiveAndEnabled && !player.Hurtbox.isTrigger;
        }

        public bool Clear(Vector2 from, Vector2 to)
        {
            return !Physics2D.Linecast(from, to, rig.groundMask).collider;
        }

        public void Bite(ITaotieTarget player, int facing)
        {
            Show(10, "Bite", rig.biteVFX.position, facing, .5f, .375f);
            if (!Alive(player)) return;
            // Hộp cắn không bật thường trực. Chỉ so với thân Player tại khung 05.
            var box = rig.bite;
            Vector2 center = box.transform.TransformPoint(box.offset);
            var scale = box.transform.lossyScale;
            Vector2 size = Vector2.Scale(box.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            var hits = Physics2D.OverlapBoxAll(center, size, box.transform.eulerAngles.z, rig.playerMask);
            foreach (var part in hits)
            {
                if (part != player.Hurtbox) continue;
                Vector2 mouth = rig.biteMouth.position;
                if (Clear(mouth, part.ClosestPoint(mouth))) Hit(player, rig.config.baseDamage);
                break;
            }
        }

        private void Hit(ITaotieTarget player, float damage)
        {
            if (!Alive(player) || damage <= 0f || !player.ReceiveTaotieHit(Mathf.CeilToInt(damage), Vector2.zero)) return;
            if (!Alive(player)) return;
            // Mỗi người chơi chỉ có một đồng hồ độc, kể cả khi nhiều Thanh Xà đánh cùng lúc.
            var root = player.TargetTransform.gameObject;
            if (!root.TryGetComponent<JadeSerpentPoison>(out var poison)) poison = root.AddComponent<JadeSerpentPoison>();
            poison.Apply(player, rig.config, effectPrefab);
        }

        public void Fire(ITaotieTarget player, int facing)
        {
            if (!Alive(player) || ProjectileActive) return;
            // Khóa hướng và vị trí phun ngay khi Animation Event chạy. Đạn không tự đuổi theo Player.
            victim = player;
            direction = facing;
            position = rig.poisonMouth.position;
            life = rig.config.projectileLifetime;
            trail = Show(11, "PoisonProjectile", TrailPosition, facing, .25f, 0f);
        }

        // Sprite của đạn có vệt sáng phía sau. Căn đầu đạn với vòng va chạm.
        private Vector2 TrailPosition => position - Vector2.right * (direction * .43f);

        private void FixedUpdate()
        {
            if (!ProjectileActive) return;
            float dt = Mathf.Min(life, Time.fixedDeltaTime);
            float step = rig.config.projectileSpeed * dt;
            Vector2 dir = Vector2.right * direction;
            // Quét hết quãng đường của một bước để không xuyên tường hoặc bỏ qua Player.
            int count = Physics2D.CircleCast(position, rig.config.projectileRadius, dir, filter, contacts, step);
            for (int i = 0; i < count; i++)
            {
                var hit = contacts[i];
                bool wall = (rig.groundMask.value & (1 << hit.collider.gameObject.layer)) != 0;
                if (!wall && (!Alive(victim) || hit.collider != victim.Hurtbox)) continue;
                if (!wall) Hit(victim, rig.config.projectileDamage);
                Show(12, "PoisonImpact", hit.point, direction, .4f, .5f);
                StopProjectile();
                return;
            }
            position += dir * step;
            if (trail) trail.transform.position = TrailPosition;
            life -= dt;
            if (life <= .00001f) StopProjectile();
        }

        internal static Animator SpawnFx(Animator prefab, int id, string state, Vector2 origin, int facing, float size)
        {
            if (!prefab) return null;
            var fx = Instantiate(prefab, origin, Quaternion.identity);
            fx.transform.localScale = new Vector3(facing > 0 ? -size : size, size, 1f);
            fx.SetFloat("FxSpeed", 1f);
            fx.SetInteger("Effect", id);
            fx.Play("Base Layer." + state, 0, 0f);
            return fx;
        }

        private Animator Show(int id, string state, Vector2 origin, int facing, float size, float seconds)
        {
            var fx = SpawnFx(effectPrefab, id, state, origin, facing, size);
            if (fx && seconds > 0f) Destroy(fx.gameObject, seconds);
            return fx;
        }

        private void StopProjectile()
        {
            if (trail) Destroy(trail.gameObject);
            trail = null;
            life = 0f;
            victim = null;
        }

        private void OnDisable() => StopProjectile();
    }
}
