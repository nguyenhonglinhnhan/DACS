using System.Collections;
using UnityEngine;

/// <summary>HP KunPeng, nhận sát thương và phản ứng với các đòn của Player.</summary>
[RequireComponent(typeof(KunPengAI))]
public sealed class KunPengHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 900;
    [SerializeField, Min(0f)] private float freezeResistanceRecovery = 0.15f;
    private int currentHealth;
    private float freezeResistance = 1f;
    private KunPengAI ai;
    private SpriteRenderer sprite;
    private Color originalColor = Color.white;
    private Coroutine flashRoutine;
    private bool dead;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => dead;

    private void Awake()
    {
        currentHealth = Mathf.Max(1, maxHealth);
        ai = GetComponent<KunPengAI>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite) originalColor = sprite.color;
    }

    private void Update()
    {
        freezeResistance = Mathf.Min(1f, freezeResistance + Time.deltaTime * freezeResistanceRecovery);
    }

    public void TakeDamage(int damage) => TakeDamage(damage, 0, false);

    public void TakeDamage(int damage, int comboStep, bool isAirAttack)
    {
        if (dead || damage <= 0) return;
        currentHealth = Mathf.Max(0, currentHealth - damage);
        Flash();
        if (currentHealth == 0)
        {
            dead = true;
            ai.Die();
            return;
        }
        ai.OnDamaged(comboStep >= 3 || isAirAttack);
    }

    public void ApplyFreeze(float duration) => ApplyStunWithResistance(duration);
    public void ApplyShock(float duration) => ApplyStunWithResistance(duration);
    public void ApplySilence(float duration) => ApplyStunWithResistance(duration);

    private void ApplyStunWithResistance(float duration)
    {
        if (dead) return;
        float finalDuration = Mathf.Max(0f, duration) * freezeResistance;
        if (finalDuration < 0.2f) return;
        freezeResistance = Mathf.Max(0.2f, freezeResistance * 0.7f);
        ai.ApplyStun(finalDuration);
    }

    private void Flash()
    {
        if (!sprite) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        sprite.color = Color.red;
        yield return new WaitForSeconds(0.07f);
        if (sprite) sprite.color = originalColor;
        flashRoutine = null;
    }
}
