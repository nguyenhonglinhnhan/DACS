using System;
using System.Collections;
using UnityEngine;

/// <summary>Quản lý HP của Dengshe, phát sự kiện để thanh máu cập nhật.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class DengsheHealth : MonoBehaviour
{
    [Header("Máu của Dengshe")]
    [SerializeField, Min(1)] private int maxHealth = 1500;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead => CurrentHealth <= 0;
    public float HealthPercent => CurrentHealth / (float)Mathf.Max(1, maxHealth);

    // DengsheHealthBar lắng nghe sự kiện này để cập nhật Slider.
    public event Action<int, int> OnHealthChanged;

    private DengsheAI behavior;
    private SpriteRenderer sprite;
    private Coroutine flashRoutine;
    private Color originalColor;

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        CurrentHealth = maxHealth;
        behavior = GetComponent<DengsheAI>();
        sprite = GetComponent<SpriteRenderer>();
        originalColor = sprite.color;
    }

    /// <summary>API đơn giản cho các hệ thống chỉ gửi lượng sát thương.</summary>
    public void TakeDamage(int damage)
    {
        TakeDamage(damage, transform.position, false);
    }

    /// <summary>Nhận đòn Player; combo thứ ba hoặc đòn trên không được xem là đòn nặng.</summary>
    public void TakeDamage(int damage, int comboStep, bool isAirAttack, Vector2 attackerPosition)
    {
        bool heavyAttack = comboStep >= 3 || isAirAttack;
        TakeDamage(damage, attackerPosition, heavyAttack);
    }

    /// <summary>Áp dụng phòng thủ/né, trừ máu, rồi chuyển AI sang Hurt hoặc Knockback.</summary>
    public void TakeDamage(int damage, Vector2 attackerPosition, bool heavyAttack)
    {
        if (IsDead || damage <= 0) return;

        bool countered = false;
        int receivedDamage = damage;
        if (behavior) receivedDamage = behavior.AdjustIncomingDamage(damage, out countered);
        if (receivedDamage <= 0) return; // Né thành công: không trừ HP và không phát hit effect.

        CurrentHealth = Mathf.Max(0, CurrentHealth - receivedDamage);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        Flash();

        if (IsDead)
        {
            behavior?.OnDamaged(attackerPosition, heavyAttack, false);
            return; // Sự kiện máu = 0 đã yêu cầu AI phát animation Die.
        }

        behavior?.OnDamaged(attackerPosition, heavyAttack, countered);
        // Chỉ tính cú đánh gây sát thương thật; một lần né thành công không cộng hit.
        behavior?.RegisterHit();
    }

    /// <summary>Dùng cho bẫy hoặc hiệu ứng môi trường không có vị trí người đánh.</summary>
    public void ApplyDamage(int damage) => TakeDamage(damage);

    /// <summary>Hồi máu và thông báo thanh máu nếu Dengshe còn sống.</summary>
    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    /// <summary>Hồi một phần lượng HP đang thiếu; 0.1 tương đương 10% máu đã mất.</summary>
    public void HealMissingFraction(float fraction)
    {
        int missingHealth = maxHealth - CurrentHealth;
        Heal(Mathf.CeilToInt(missingHealth * Mathf.Clamp01(fraction)));
    }

    /// <summary>Các API trạng thái này được PlayerController gọi theo combo của người chơi.</summary>
    public void ApplyFreeze(float duration)
    {
        if (!IsDead) behavior?.ApplyStun(duration);
    }

    public void ApplyShock(float duration)
    {
        if (!IsDead) behavior?.ApplyStun(duration);
    }

    private void Flash()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine());
    }

    // Nháy đỏ nhanh để người chơi nhận biết Dengshe vừa trúng đòn.
    private IEnumerator FlashRoutine()
    {
        sprite.color = Color.red;
        yield return new WaitForSeconds(0.06f);
        if (sprite) sprite.color = originalColor;
        flashRoutine = null;
    }
}
