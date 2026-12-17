using UnityEngine;

/// <summary>Đạn Băng Vũ bay theo hướng đã chọn và chỉ gây sát thương một lần.</summary>
public sealed class KunPengProjectile : MonoBehaviour
{
    private Vector2 direction;
    private float speed;
    private float damage;
    private float hitRadius;
    private float aliveFor;
    private float lifetime;
    private KunPengAI owner;
    private bool initialized;
    private bool impacted;

    public void Initialize(KunPengAI source, Vector2 travelDirection, float travelSpeed,
        float hitDamage, float radius, float maxLifetime)
    {
        owner = source;
        direction = travelDirection.normalized;
        speed = travelSpeed;
        damage = hitDamage;
        hitRadius = radius;
        lifetime = maxLifetime;
        initialized = true;
        transform.right = direction;
        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        // Sprite Băng Vũ gốc quay trái. Sau khi xoay trục X theo quỹ đạo,
        // lật sprite để đầu đạn luôn hướng theo vector bay.
        if (renderer) renderer.flipX = true;
    }

    private void Update()
    {
        if (!initialized || impacted) return;
        float step = speed * Time.deltaTime;
        Vector2 start = transform.position;
        Vector2 end = start + direction * step;

        // Quét đoạn bay để đạn nhanh không xuyên qua collider Player.
        int playerLayer = LayerMask.NameToLayer("Player");
        LayerMask mask = playerLayer >= 0 ? (LayerMask)(1 << playerLayer) : (LayerMask)~0;
        RaycastHit2D hit = Physics2D.CircleCast(start, hitRadius, direction, step, mask);
        if (hit.collider)
        {
            KunPengPlayerTarget receiver = hit.collider.GetComponentInParent<KunPengPlayerTarget>();
            if (receiver && !receiver.IsDead && owner)
            {
                Vector2 impulse = (direction + Vector2.up * 0.2f).normalized * 2f;
                owner.DeliverPlayerHit(receiver.transform, damage, impulse, 0.75f, 1.1f, 0f);
            }

            // Dừng quỹ đạo tại điểm chạm nhưng để chuỗi sprite VFX phát hết,
            // giúp va chạm có khoảnh khắc lóe băng thay vì biến mất ngay.
            impacted = true;
            transform.position = hit.point;
            return;
        }

        transform.position = end;
        aliveFor += Time.deltaTime;
        if (aliveFor >= lifetime) Destroy(gameObject);
    }
}
