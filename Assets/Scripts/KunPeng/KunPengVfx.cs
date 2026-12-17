using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Điều phối ba đòn VFX của KunPeng. Các prefab hoạt ảnh sprite hiện tại vẫn được dùng;
/// script này bổ sung quỹ đạo, cảnh báo, nhịp sát thương và truy vấn va chạm.
/// </summary>
public sealed class KunPengVfx : MonoBehaviour
{
    private KunPengAI owner;
    private GameObject featherPrefab;
    private GameObject pillarPrefab;
    private GameObject breathPrefab;
    private Sprite warningSprite;
    private LayerMask playerMask;
    private LayerMask groundMask;
    private Transform mouth;
    private readonly List<GameObject> activeEffects = new List<GameObject>();

    public void CancelEffects()
    {
        StopAllCoroutines();
        for (int i = activeEffects.Count - 1; i >= 0; i--)
            if (activeEffects[i]) Destroy(activeEffects[i]);
        activeEffects.Clear();
    }

    public void Configure(KunPengAI boss, GameObject feather, GameObject pillars, GameObject breath,
        Sprite warning, LayerMask players, LayerMask ground, Transform mouthPoint)
    {
        owner = boss;
        featherPrefab = feather;
        pillarPrefab = pillars;
        breathPrefab = breath;
        warningSprite = warning;
        playerMask = players;
        groundMask = ground;
        mouth = mouthPoint;
    }

    public void PlayIceFeather(Transform target, int facing, float damage)
    {
        if (target) StartCoroutine(FireFeathers(target, facing, damage));
    }

    public void PlayIcePillars(Transform target, int facing, float damage)
    {
        StartCoroutine(RaisePillars(target, facing, damage));
    }

    public void PlayFrostBreath(Transform target, int facing, float damage)
    {
        if (target) StartCoroutine(Breathe(target, facing, damage));
    }

    private IEnumerator FireFeathers(Transform target, int facing, float damage)
    {
        if (!featherPrefab || !target) yield break;

        // Tạo một luồng băng cho mỗi nhịp đánh, giống chuỗi Băng Vũ trong GIF mẫu.
        Vector3 origin = mouth ? mouth.position + Vector3.up * 0.4f + Vector3.right * (facing * 1.1f)
            : transform.position + Vector3.up * 0.5f + Vector3.right * facing;
        Collider2D targetCollider = target.GetComponentInChildren<Collider2D>();
        Vector2 aimPoint = targetCollider ? targetCollider.bounds.center : target.position;
        Vector2 direction = (aimPoint - (Vector2)origin).normalized;
        if (direction.sqrMagnitude < 0.001f) direction = Vector2.right * facing;

        GameObject projectile = Instantiate(featherPrefab, origin, Quaternion.identity);
        activeEffects.Add(projectile);
        KunPengProjectile flight = projectile.GetComponent<KunPengProjectile>();
        if (!flight) flight = projectile.AddComponent<KunPengProjectile>();
        flight.Initialize(owner, direction, 12f, damage, 0.18f, 1.2f);
        yield return null;
    }

    private IEnumerator RaisePillars(Transform target, int facing, float damage)
    {
        if (!pillarPrefab || !target) yield break;
        LayerMask floorMask = ResolveGroundMask();
        // Chốt vị trí theo hướng nhìn lúc bắt đầu; từng trụ không bám theo Player.
        float firstX = transform.position.x + facing * 1.1f;
        for (int i = 0; i < 7; i++)
        {
            float startTime = Time.time;
            float x = firstX + facing * (i * 1.2f);
            RaycastHit2D floor = Physics2D.Raycast(new Vector2(x, transform.position.y + 6f),
                Vector2.down, 18f, floorMask);
            if (floor.collider)
            {
                Vector3 point = floor.point;
                ShowWarning(point);
                yield return new WaitForSeconds(0.25f);
                GameObject pillarEffect = Instantiate(pillarPrefab, point, Quaternion.identity);
                activeEffects.Add(pillarEffect);
                DamageInArea(point + Vector3.up * 1.15f, new Vector2(1.15f, 2.5f),
                    damage, new Vector2(facing * 1.5f, 7f), 1f, 0f);
            }
            else
            {
                // Tọa độ không có nền hợp lệ thì bỏ qua trụ, tránh gây sát thương trên không.
                yield return new WaitForSeconds(0.25f);
            }
            float remainingInterval = 0.28f - (Time.time - startTime);
            if (remainingInterval > 0f) yield return new WaitForSeconds(remainingInterval);
        }
    }

    private IEnumerator Breathe(Transform target, int facing, float damage)
    {
        if (!breathPrefab || !target) yield break;
        Vector3 origin = mouth ? mouth.position + Vector3.up * 0.4f + Vector3.right * (facing * 1.1f)
            : transform.position + Vector3.up * 0.45f + Vector3.right * facing;

        // Khi KunPeng đang bay, hạ đường phun xuống ngang thân Player để hiệu ứng
        // và vùng gây sát thương cùng chạm mục tiêu thay vì lướt phía trên đầu.
        Collider2D targetCollider = target.GetComponentInChildren<Collider2D>();
        if (targetCollider) origin.y = targetCollider.bounds.center.y;
        else origin.y = target.position.y + 0.5f;

        float targetEdgeX = targetCollider
            ? (facing > 0 ? targetCollider.bounds.max.x : targetCollider.bounds.min.x)
            : target.position.x;
        float distanceToTarget = (targetEdgeX - origin.x) * facing;
        float range = Mathf.Clamp(distanceToTarget + 0.35f, 1.5f, 8f);

        // Đặt tâm sprite giữa miệng và mục tiêu; mép sáng của sheet gốc nằm ở phía phải.
        Vector3 breathCenter = origin + Vector3.right * (facing * range * 0.5f);
        GameObject breath = Instantiate(breathPrefab, breathCenter, Quaternion.identity);
        activeEffects.Add(breath);
        SpriteRenderer renderer = breath.GetComponent<SpriteRenderer>();
        // Sprite Hàn Băng Thổ Tức gốc phun sang trái, nên chỉ lật khi phun sang phải.
        if (renderer) renderer.flipX = facing > 0;

        // Prefab có bề rộng mặc định theo sprite; co giãn theo khoảng cách thực tế.
        if (renderer && renderer.bounds.size.x > 0.01f)
        {
            Vector3 scale = breath.transform.localScale;
            scale.x *= range / renderer.bounds.size.x;
            scale.y *= 0.55f; // Giữ luồng băng ngang, mảnh như hiệu ứng tham khảo.
            breath.transform.localScale = scale;
        }

        // Đòn phun duy trì 1.05 giây, kiểm tra lại mỗi 0.25 giây như cấu hình trong hướng dẫn.
        const float width = 1.25f;
        const float tick = 0.25f;
        float elapsed = 0f;
        while (elapsed < 1.05f && target && target.gameObject.activeInHierarchy)
        {
            Vector2 center = (Vector2)origin + Vector2.right * (facing * range * 0.5f);
            LayerMask mask = ResolvePlayerMask();
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, new Vector2(range, width), 0f, mask);
            HashSet<int> hitThisTick = new HashSet<int>();
            foreach (Collider2D hit in hits)
            {
                KunPengPlayerTarget receiver = hit.GetComponentInParent<KunPengPlayerTarget>();
                if (!receiver || receiver.IsDead || !hitThisTick.Add(receiver.GetInstanceID())) continue;
                if (IsBlockedByGround(origin, hit.bounds.center, ResolveGroundMask())) continue;
                Vector2 impulse = new Vector2(facing * 2.2f, 1.2f);
                owner.DeliverPlayerHit(receiver.transform, damage, impulse, 0.6f, 1.1f, 0f);
            }
            yield return new WaitForSeconds(tick);
            elapsed += tick;
        }
    }

    private void DamageInArea(Vector2 center, Vector2 size, float damage, Vector2 impulse,
        float slowMultiplier, float slowSeconds)
    {
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f, ResolvePlayerMask()))
        {
            KunPengPlayerTarget receiver = hit.GetComponentInParent<KunPengPlayerTarget>();
            if (!receiver || receiver.IsDead) continue;
            owner.DeliverPlayerHit(receiver.transform, damage, impulse, slowMultiplier, slowSeconds, 0f);
        }
    }

    private void ShowWarning(Vector2 point)
    {
        if (!warningSprite) return;
        GameObject warning = new GameObject("KunPeng_IcePillar_Warning");
        activeEffects.Add(warning);
        warning.transform.position = point + Vector2.up * 0.04f;
        SpriteRenderer renderer = warning.AddComponent<SpriteRenderer>();
        renderer.sprite = warningSprite;
        renderer.sortingOrder = 11;
        renderer.color = new Color(0.65f, 0.9f, 1f, 0.75f);
        Destroy(warning, 0.25f);
    }

    private bool IsBlockedByGround(Vector2 from, Vector2 to, LayerMask mask)
    {
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < 0.01f) return false;
        RaycastHit2D obstruction = Physics2D.Raycast(from, delta.normalized, delta.magnitude, mask);
        return obstruction.collider && obstruction.distance < delta.magnitude - 0.15f;
    }

    private LayerMask ResolvePlayerMask()
    {
        if (playerMask.value != 0) return playerMask;
        int layer = LayerMask.NameToLayer("Player");
        return layer >= 0 ? (LayerMask)(1 << layer) : (LayerMask)~0;
    }

    private LayerMask ResolveGroundMask()
    {
        if (groundMask.value != 0) return groundMask;
        int layer = LayerMask.NameToLayer("Ground");
        if (layer >= 0) return (LayerMask)(1 << layer);
        int enemy = LayerMask.NameToLayer("Enemy");
        return enemy >= 0 ? (LayerMask)~(1 << enemy) : (LayerMask)~0;
    }
}
