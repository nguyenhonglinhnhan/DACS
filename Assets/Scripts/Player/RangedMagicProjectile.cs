using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TaotieBoss;
using JadeSerpentGame;
using SG;

// Long Chưởng: phát 12 frame đúng 1 lần trong suốt quãng bay (hình thành -> lao đi -> tan).
// Có thể tự bám theo mục tiêu (quái gần nhất).
public class RangedMagicProjectile : MonoBehaviour
{
    const float Width = 3.5f; // bề rộng chưởng theo đơn vị world
    const float TurnSpeed = 6f; // càng lớn càng bám sát (3-5 mềm, 10+ như tên lửa)
    static Sprite[] frames;
    static Material unlit;

    SpriteRenderer sr;
    BoxCollider2D box;
    float facingSign, speed, life, t;
    int damage;

    Vector2 moveDir;      // hướng bay hiện tại
    Transform target;     // mục tiêu bám theo (có thể null)
    Collider2D targetCol; // để nhắm vào giữa người quái thay vì chân

    // Mỗi quái/boss chỉ bị trừ máu một lần cho mỗi viên chưởng,
    // dù viên chưởng chạm nhiều collider (cổ, thân...) của cùng một con.
    readonly HashSet<Object> alreadyHit = new HashSet<Object>();

    public static void Spawn(Vector3 pos, float dir, float speed, float range, int damage,
                             SpriteRenderer sortRef = null, Transform target = null)
    {
        if (frames == null || frames.Length == 0)
            frames = Resources.LoadAll<Sprite>("LongChuong_SpriteSheet_12F")
                .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();

        if (frames.Length == 0)
        {
            Debug.LogError("Thiếu sprite LongChuong_SpriteSheet_12F trong Assets/Resources (nhớ chạy Tools > Long Chuong > Slice Sprite Sheet).");
            return;
        }

        var go = new GameObject("Long Chuong");
        go.transform.position = pos;
        Vector2 size = frames[0].bounds.size;
        go.transform.localScale = Vector3.one * (Width / size.x);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = frames[0];
        renderer.flipX = dir < 0f;
        if (unlit == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            unlit = new Material(sh);
            Debug.Log("Long Chuong dùng shader: " + sh.name);
        }
        renderer.sharedMaterial = unlit;
        if (sortRef != null)
        {
            renderer.sortingLayerID = sortRef.sortingLayerID;
            renderer.sortingOrder = sortRef.sortingOrder + 1;
        }

        go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic; // cần để bắn trigger
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(size.x * 0.7f, size.y * 0.35f);
        box.offset = new Vector2(size.x * 0.05f * Mathf.Sign(dir), 0f);

        var p = go.AddComponent<RangedMagicProjectile>();
        p.sr = renderer;
        p.box = box;
        p.facingSign = Mathf.Sign(dir);
        p.speed = speed;
        p.life = range / speed;
        p.damage = damage;
        p.target = target;
        if (target != null) p.targetCol = FindBodyCollider(target);

        // Hướng ban đầu: nhắm thẳng vào mục tiêu nếu có, không thì bay ngang
        p.moveDir = new Vector2(p.facingSign, 0f);
        if (target != null)
        {
            Vector2 aim = p.GetAimPoint() - (Vector2)pos;
            // Chỉ nhận nếu mục tiêu nằm phía trước, tránh đạn quay ngược
            if (aim.sqrMagnitude > 0.0001f && Mathf.Sign(aim.x) == p.facingSign)
                p.moveDir = aim.normalized;
        }
        p.ApplyRotation();
    }

    // Boss thường có collider ở object con, nên tìm cả trong con (ưu tiên collider không phải trigger).
    static Collider2D FindBodyCollider(Transform t)
    {
        Collider2D fallback = null;
        foreach (Collider2D c in t.GetComponentsInChildren<Collider2D>())
        {
            if (!c.isTrigger) return c;
            if (fallback == null) fallback = c;
        }
        return fallback;
    }

    Vector2 GetAimPoint()
    {
        if (target == null) return transform.position;
        return targetCol != null ? (Vector2)targetCol.bounds.center : (Vector2)target.position;
    }

    void ApplyRotation()
    {
        // Sprite mặc định hướng phải; khi flipX (bay trái) thì phải xoay bù để không bị lật ngược
        float angle = facingSign > 0f
            ? Mathf.Atan2(moveDir.y, moveDir.x)
            : Mathf.Atan2(-moveDir.y, -moveDir.x);
        transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
    }

    void Update()
    {
        t += Time.deltaTime;

        // Bám theo mục tiêu nếu còn sống (Unity so sánh null cho object đã bị Destroy)
        if (target != null)
        {
            Vector2 want = (GetAimPoint() - (Vector2)transform.position).normalized;
            moveDir = Vector2.Lerp(moveDir, want, TurnSpeed * Time.deltaTime).normalized;
            ApplyRotation();
        }

        transform.position += (Vector3)(moveDir * speed * Time.deltaTime);

        int i = (int)(t / life * frames.Length);
        if (i >= frames.Length) { Destroy(gameObject); return; }
        sr.sprite = frames[i];
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Xử lý đủ các loại quái/boss, giống cách đòn chém thường (DealDamage) đang làm.
        Vector2 from = transform.position;

        var wolf = other.GetComponentInParent<FrostGame.Enemies.FrostWolfController>();
        if (wolf)
        {
            if (alreadyHit.Add(wolf))
                wolf.ReceiveDamage(new FrostGame.Enemies.DamagePacket(damage, 0,
                    FrostGame.Enemies.ElementType.None, from, gameObject, knockback: 0f));
            return;
        }

        var hound = other.GetComponentInParent<AbyssHoundHealth>();
        if (hound)
        {
            if (alreadyHit.Add(hound))
                hound.TakeHit(new HoundHit(damage, from, 0f));
            return;
        }

        var guardian = other.GetComponentInParent<SerpentGuardianAI>();
        if (guardian)
        {
            if (alreadyHit.Add(guardian))
                guardian.ReceiveHit(new CombatHit(damage, from, 0f));
            return;
        }

        var serpent = other.GetComponentInParent<JadeSerpentHealth>();
        if (serpent)
        {
            if (alreadyHit.Add(serpent))
                serpent.TakeDamage(damage, from, false);
            return;
        }

        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy != null)
        {
            if (alreadyHit.Add(enemy))
                enemy.TakeDamage(damage);
            return;
        }

        if (other.TryGetComponent<TaotieHealth>(out var taotie))
        {
            if (alreadyHit.Add(taotie))
                taotie.ReceivePlayerHit(damage, 0, false, from, box);
            return;
        }

        DengsheAnimatorBridge dengshe = other.GetComponentInParent<DengsheAnimatorBridge>();
        if (dengshe != null)
        {
            if (alreadyHit.Add(dengshe))
                dengshe.ReceivePlayerAttack(damage, 0, false);
            return;
        }

        KunPengHealth kunPeng = other.GetComponent<KunPengHealth>();
        if (kunPeng != null)
        {
            if (alreadyHit.Add(kunPeng))
                kunPeng.TakeDamage(damage, 0, false);
        }
    }
}