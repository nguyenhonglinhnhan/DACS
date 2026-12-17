using System.Collections.Generic;
using UnityEngine;

public class DengsheCombat : MonoBehaviour
{
    public LayerMask playerMask;
    public Transform mouth, groundPoint, facing;
    public Vector2 biteSize = new Vector2(2.5f, 2f);
    public Vector2 tailSize = new Vector2(5f, 2f);
    public Vector2 breathSize = new Vector2(8f, 2f);
    public Vector2 projectileSize = new Vector2(1.2f, 1.2f);
    public float biteDamage = 25, wingDamage = 18, tailDamage = 45, breathTickDamage = 15;
    public float redMultiplier = 1.5f;
    public int Direction => facing && facing.localScale.x < 0 ? 1 : -1;
    public Transform TargetTransform => GetComponent<DengsheAI>()?.TargetTransform;

    public void Strike(int id, bool red)
    {
        float multiplier = red ? redMultiplier : 1f;
        if (id == 7 && mouth)
        {
            Vector2 origin = mouth.position;
            Vector2 center = origin + Vector2.right * Direction * biteSize.x * .25f;
            if (TryAlignHitboxToTarget(origin, 3.5f, 2.75f, 0f, out Vector2 aligned)) center = aligned;
            else if (TargetTransform) return;
            HitBox(center, biteSize, biteDamage * multiplier);
        }
        if (id == 9 && groundPoint)
        {
            Vector2 origin = groundPoint.position;
            Vector2 center = origin + Vector2.up * tailSize.y * .5f;
            if (TryAlignHitboxToTarget(origin, 3.5f, 2.5f, -tailSize.x * .5f, out Vector2 aligned)) center = aligned;
            else if (TargetTransform) return;
            HitBox(center, tailSize, tailDamage * multiplier);
        }
        if (id == 10 && mouth)
        {
            Vector2 origin = mouth.position;
            Vector2 center = origin + Vector2.right * Direction * breathSize.x * .5f;
            if (TryAlignHitboxToTarget(origin, 8.8f, 3f, 0f, out Vector2 aligned)) center = aligned;
            else if (TargetTransform) return;
            HitBox(center, breathSize, breathTickDamage * multiplier);
        }
    }

    /// <summary>Đặt vùng trúng giữa miệng/đuôi và Player tại đúng thời điểm Animation Event gọi đòn.</summary>
    bool TryAlignHitboxToTarget(Vector2 origin, float maxForwardRange, float maxVerticalRange, float minForwardRange, out Vector2 center)
    {
        center = origin;
        Transform target = TargetTransform;
        if (!target) return false;

        Vector2 delta = (Vector2)target.position - origin;
        float forwardDistance = delta.x * Direction;
        if (forwardDistance < minForwardRange || forwardDistance > maxForwardRange || Mathf.Abs(delta.y) > maxVerticalRange)
            return false;

        // Hitbox vẫn giữ kích thước đã đặt; chỉ dịch tâm để khớp vị trí Player khi khung hình đánh xảy ra.
        center = origin + delta * .5f;
        return true;
    }

    /// <summary>Hướng phóng chéo nhẹ theo vị trí Player, thay vì luôn bay ngang.</summary>
    public Vector2 GetWingProjectileDirection()
    {
        Vector2 forward = Vector2.right * Direction;
        Transform target = TargetTransform;
        Vector2 origin = mouth ? (Vector2)mouth.position : (Vector2)transform.position;
        if (!target) return forward;

        Vector2 delta = (Vector2)target.position - origin;
        if (delta.x * Direction <= 0f || delta.sqrMagnitude < .001f) return forward;
        return delta.normalized;
    }

    public void HitBox(Vector2 center, Vector2 size, float damage)
    {
        var seen = new HashSet<DengsheDamageable>();
        foreach (var c in Physics2D.OverlapBoxAll(center, size, 0, playerMask))
        {
            var target = c.GetComponentInParent<DengsheDamageable>();
            if (target && seen.Add(target)) target.ReceiveDamage(damage);
        }
    }
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        if (mouth) Gizmos.DrawWireCube((Vector2)mouth.position + Vector2.right * Direction * biteSize.x * .25f, biteSize);
        Gizmos.color = Color.red;
        if (groundPoint) Gizmos.DrawWireCube((Vector2)groundPoint.position + Vector2.up * tailSize.y * .5f, tailSize);
        Gizmos.color = Color.cyan;
        if (mouth) Gizmos.DrawWireCube((Vector2)mouth.position + Vector2.right * Direction * breathSize.x * .5f, breathSize);
    }
}
