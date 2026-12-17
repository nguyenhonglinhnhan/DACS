using UnityEngine;

namespace JadeSerpentGame
{
    /// <summary>Các mốc của Thanh Xà tính theo đơn vị thế giới khi root có scale 1.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class JadeSerpentRig : MonoBehaviour
    {
        [Header("Thông số và hình ảnh")]
        public JadeSerpentConfig config;
        public Transform facingRoot;
        public Animator animator;
        public JadeSerpentAnimationEvents relay;
        public Transform healthAnchor;

        [Header("Va chạm")]
        public BoxCollider2D body;
        public BoxCollider2D neck;
        public BoxCollider2D bite;
        public Transform biteMouth;
        public Transform poisonMouth;
        public Transform biteVFX;

        [Header("Cảm biến")]
        public Transform groundCheck;
        public Transform frontGroundCheck;
        public LayerMask groundMask;
        public LayerMask playerMask;

        public int Facing => facingRoot.localScale.x > 0f ? -1 : 1;

        // Hình gốc nhìn trái. Lật một lần để hình, miệng và vùng cắn luôn cùng hướng.
        public void Face(int direction)
        {
            if (direction == 0) return;
            var scale = facingRoot.localScale;
            scale.x = direction > 0 ? -1f : 1f;
            facingRoot.localScale = scale;
        }

        // Gốc Player trong DACS cao hơn chân. Dùng tâm collider thân để đo tầm ngang.
        public float HorizontalDistance(Collider2D target)
        {
            return Mathf.Abs(target.bounds.center.x - body.bounds.center.x);
        }

        public bool InBiteRange(float distance) => distance >= 0f && distance <= config.biteRange;
        public bool InPoisonRange(float distance) => distance >= config.poisonMinRange && distance <= config.poisonRange;

#if UNITY_EDITOR
        // Bật Gizmos và chọn root để xem các vùng, kể cả vùng cắn đang tắt.
        private void OnDrawGizmosSelected()
        {
            var old = Gizmos.color;
            var matrix = Gizmos.matrix;
            DrawBox(body, new Color(.45f, 1f, .78f));
            DrawBox(neck, new Color(.48f, .78f, 1f));
            DrawBox(bite, new Color(1f, .55f, .3f));
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = new Color(1f, .78f, .35f);
            if (biteMouth) Gizmos.DrawSphere(biteMouth.position, .035f);
            if (poisonMouth) Gizmos.DrawWireSphere(poisonMouth.position, .045f);
            Gizmos.color = Color.green;
            if (groundCheck) Gizmos.DrawWireSphere(groundCheck.position, .09f);
            if (frontGroundCheck) Gizmos.DrawWireSphere(frontGroundCheck.position, .06f);
            Gizmos.matrix = matrix;
            Gizmos.color = old;
        }

        private static void DrawBox(BoxCollider2D box, Color color)
        {
            if (!box) return;
            Gizmos.matrix = box.transform.localToWorldMatrix;
            Gizmos.color = color;
            Gizmos.DrawWireCube(box.offset, box.size);
        }
#endif
    }
}
