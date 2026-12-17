using UnityEngine;

/// <summary>
/// Adapter cho Player đang có sẵn PlayerHealth/PlayerController.
/// Không tạo thêm thanh máu hoặc hệ thống HP thứ hai.
/// </summary>
[DisallowMultipleComponent]
public sealed class KunPengPlayerTarget : MonoBehaviour, IKunPengDamageReceiver
{
    private PlayerHealth health;
    private PlayerController controller;
    private Rigidbody2D body;

    public bool IsDead => !gameObject.activeInHierarchy ||
        (health ? health.IsDead : !controller || controller.IsDead);

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        controller = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();
    }

    public void ReceiveKunPengHit(KunPengHit hit)
    {
        if (IsDead) return;
        if (health) health.TakeDamage(hit.damage);
        else if (controller) controller.TakeDamageFromKunPeng(hit.damage);
        if (controller) controller.ApplyKunPengImpact(hit.impulse, hit.slowMultiplier,
            hit.slowSeconds, hit.freezeSeconds);
        else if (body && hit.impulse.sqrMagnitude > 0f)
            body.AddForce(hit.impulse, ForceMode2D.Impulse);
    }
}
