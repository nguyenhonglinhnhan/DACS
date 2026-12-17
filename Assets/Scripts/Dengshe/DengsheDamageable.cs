using UnityEngine;
using UnityEngine.Events;

/// <summary>Nhận sát thương cho Player; ưu tiên chuyển tiếp vào hệ HP đang dùng của DACS.</summary>
public class DengsheDamageable : MonoBehaviour
{
    [SerializeField, Min(1)] float maxHp = 200;
    [SerializeField] UnityEvent<float> onHpChanged = new UnityEvent<float>();
    [SerializeField] UnityEvent onDeath = new UnityEvent();
    PlayerHealth playerHealth;
    PlayerController playerController;

    public float Hp { get; protected set; }
    public virtual bool Alive
    {
        get
        {
            if (playerHealth) return !playerHealth.IsDead;
            if (playerController) return !playerController.IsDead;
            return Hp > 0;
        }
    }

    protected virtual void Awake()
    {
        playerHealth = GetComponentInParent<PlayerHealth>();
        playerController = GetComponentInParent<PlayerController>();
        if (playerHealth) Hp = playerHealth.CurrentHP;
        else if (playerController) Hp = playerController.CurrentHealth;
        else Hp = maxHp;
    }

    /// <summary>Chuyển sát thương vào PlayerHealth hoặc PlayerController hiện có.</summary>
    public virtual bool ReceiveDamage(float amount)
    {
        if (!Alive || amount <= 0) return false;
        if (playerHealth)
        {
            playerHealth.TakeDamage(amount);
            Hp = playerHealth.CurrentHP;
            onHpChanged.Invoke(Hp / Mathf.Max(1, playerHealth.maxHP));
        }
        else if (playerController)
        {
            playerController.TakeDamageFromKunPeng(amount);
            Hp = playerController.CurrentHealth;
            onHpChanged.Invoke(Hp / Mathf.Max(1, playerController.maxHealth));
        }
        else
        {
            Hp = Mathf.Max(0, Hp - amount);
            onHpChanged.Invoke(Hp / maxHp);
        }
        if (!Alive) onDeath.Invoke();
        return true;
    }
}