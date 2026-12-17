using UnityEngine;

// Swept box query: a projectile can hit once, even if the Player has multiple colliders.
public class DengsheProjectile : MonoBehaviour
{
    float damage, speed, expires;
    Vector2 direction, size;
    LayerMask mask;
    bool configured;
    public void Setup(Vector2 dir, float velocity, float amount, Vector2 boxSize, LayerMask playerMask, float lifetime)
    {
        direction = dir.normalized; speed = velocity; damage = amount; size = boxSize;
        mask = playerMask; expires = Time.time + lifetime; configured = true;
    }
    void FixedUpdate()
    {
        if (!configured) return;
        if (Time.time >= expires) { Destroy(gameObject); return; }
        Vector2 p = transform.position;
        float distance = speed * Time.fixedDeltaTime;
        foreach (var c in Physics2D.OverlapBoxAll(p, size, 0, mask))
            if (TryHit(c)) return;
        foreach (var h in Physics2D.BoxCastAll(p, size, 0, direction, distance, mask))
            if (TryHit(h.collider)) return;
        transform.position += (Vector3)(direction * distance);
    }
    bool TryHit(Collider2D c)
    {
        if (!c) return false;
        var target = c.GetComponentInParent<DengsheDamageable>();
        if (!target || !target.ReceiveDamage(damage)) return false;
        configured = false; Destroy(gameObject); return true;
    }
}
