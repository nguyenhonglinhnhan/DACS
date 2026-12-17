using UnityEngine;

namespace JadeSerpentGame
{
    // Chỉ điều khiển chuyển động ngang. Trọng lực và mặt đất do Rigidbody2D xử lý.
    [DisallowMultipleComponent, RequireComponent(typeof(JadeSerpentRig))]
    public sealed class JadeSerpentMovement : MonoBehaviour
    {
        private JadeSerpentRig rig;
        private Rigidbody2D body;
        private Collider2D target;
        private int direction;
        private bool dashing;
        private bool patrolling;
        private float remaining, dashEnd;
        private float pushRemaining, pushSpeed;

        private void Awake()
        {
            rig = GetComponent<JadeSerpentRig>();
            body = GetComponent<Rigidbody2D>();
            // Player và Enemy đi xuyên nhau. Nếu quái phía sau đẩy thân rắn thì
            // miệng sẽ vượt qua Player giữa lúc cắn. Chỉ lọc va chạm vật lý
            // với đồng đội trên thân này, giữ sàn, cổ và truy vấn hitbox của Player.
            int enemy = LayerMask.NameToLayer("Enemy");
            if (enemy >= 0 && gameObject.layer == enemy)
                rig.body.excludeLayers = rig.body.excludeLayers.value | (1 << enemy);
        }

        public bool Grounded => Physics2D.OverlapCircle(rig.groundCheck.position, .09f, rig.groundMask);

        // Enemy và Player có thể đi xuyên nhau theo ma trận layer của dự án.
        // Giữ khoảng hở theo kích thước thân thực, không dùng tâm Transform của Player.
        private float Clearance(Collider2D other, int dir)
        {
            var box = rig.body.bounds;
            var player = other.bounds;
            return (player.center.x - box.center.x) * dir - player.extents.x - box.extents.x - .02f;
        }

        private bool HasFloor(float x, float y)
        {
            var hit = Physics2D.Raycast(new Vector2(x, y + .08f), Vector2.down, .30f, rig.groundMask);
            return hit.collider && hit.normal.y > .5f;
        }

        // Kiểm tra cả đường lướt trước khi chọn đòn và kiểm tra lại mỗi bước vật lý.
        private bool Safe(int dir, float distance)
        {
            if (!Grounded || distance <= .0001f) return false;
            Bounds b = rig.body.bounds;
            Vector2 size = b.size;
            size.y = Mathf.Max(.02f, size.y - .09f);
            Vector2 origin = (Vector2)b.center + Vector2.up * .045f;
            if (Physics2D.BoxCast(origin, size, 0f, Vector2.right * dir, distance + .015f, rig.groundMask).collider)
                return false;

            float front = Mathf.Abs(rig.frontGroundCheck.position.x - b.center.x);
            float start = b.center.x + dir * b.extents.x;
            float gap = Mathf.Max(.05f, front - b.extents.x);
            for (float step = gap; step < distance + gap; step += .15f)
                if (!HasFloor(start + dir * step, b.min.y)) return false;
            return HasFloor(start + dir * (distance + gap), b.min.y);
        }

        public bool CanAdvance(Collider2D other, int dir, float distance)
        {
            return other && Safe(dir, Mathf.Min(distance, Clearance(other, dir)));
        }

        public void Walk(Collider2D other, int dir)
        {
            target = other;
            direction = dir;
            dashing = false;
            patrolling = false;
        }

        public bool CanPatrol(int dir, float distance) => Safe(dir, distance);

        public void Patrol(int dir, float distance)
        {
            target = null;
            direction = dir;
            dashing = false;
            patrolling = true;
            remaining = Mathf.Max(0f, distance);
        }

        public void StartDash(Collider2D other, int dir)
        {
            if (!CanAdvance(other, dir, rig.config.dashDistance)) return;
            target = other;
            direction = dir;
            dashing = true;
            patrolling = false;
            remaining = rig.config.dashDistance;
            dashEnd = Time.time + rig.config.dashTime;
        }

        // Chỉ quét phía sau thân, tránh tính collider của chính Thanh Xà.
        public bool CanRetreat(int dir, float distance)
        {
            if (!Safe(dir, distance)) return false;
            Bounds b = rig.body.bounds;
            Vector2 center = (Vector2)b.center + Vector2.right * (dir * (b.extents.x + .02f + distance * .5f));
            Vector2 size = new Vector2(distance, b.size.y * .95f);
            var blockers = Physics2D.OverlapBoxAll(center, size, 0f, 1 << gameObject.layer);
            foreach (var collider in blockers)
                if (collider && !collider.transform.IsChildOf(transform)) return false;
            return true;
        }

        // Dùng chung chuyển động ngang cho lùi chủ động và khi bị đánh bật.
        public void MoveAway(int dir, float distance, float duration)
        {
            Stop();
            if (distance <= 0f || duration <= 0f) return;
            direction = dir;
            pushRemaining = distance;
            pushSpeed = distance / duration;
        }

        public void Stop()
        {
            pushRemaining = 0f;
            direction = 0;
            target = null;
            dashing = false;
            patrolling = false;
            if (body && body.simulated) body.linearVelocityX = 0f;
        }

        private void FixedUpdate()
        {
            if (direction == 0) return;
            if (patrolling)
            {
                float patrolStep = Mathf.Min(remaining, Mathf.Max(0f, rig.config.patrolSpeed) * Time.fixedDeltaTime);
                if (!Safe(direction, patrolStep)) { Stop(); return; }
                body.linearVelocityX = direction * patrolStep / Time.fixedDeltaTime;
                remaining -= patrolStep;
                return;
            }
            if (pushRemaining > 0f)
            {
                float push = Mathf.Min(pushRemaining, pushSpeed * Time.fixedDeltaTime);
                // Dùng cùng kiểm tra tường, sàn và mép vực với lướt.
                if (!Safe(direction, push)) { Stop(); return; }
                body.linearVelocityX = direction * push / Time.fixedDeltaTime;
                pushRemaining -= push;
                return;
            }
            if (!target || !target.isActiveAndEnabled || (dashing && (remaining <= .0001f || Time.fixedTime >= dashEnd)))
            {
                Stop();
                return;
            }
            float available = Clearance(target, direction);
            if (!dashing)
                available = Mathf.Min(available, rig.HorizontalDistance(target) - (rig.config.biteRange - .03f));
            float step = Mathf.Min(available, (dashing ? rig.config.dashSpeed : rig.config.moveSpeed) * Time.fixedDeltaTime);
            if (dashing) step = Mathf.Min(step, remaining);
            if (!Safe(direction, step))
            {
                Stop();
                return;
            }
            body.linearVelocityX = direction * step / Time.fixedDeltaTime;
            if (dashing) remaining -= step;
        }

        private void OnDisable() => Stop();
    }
}
