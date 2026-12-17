using UnityEngine;

/// <summary>Thông tin một lần trúng đòn của KunPeng truyền sang Player.</summary>
public struct KunPengHit
{
    public float damage;
    public float slowMultiplier;
    public float slowSeconds;
    public float freezeSeconds;
    public Vector2 impulse;
    public Vector2 hitOrigin;

    public KunPengHit(float damage, Vector2 impulse, Vector2 hitOrigin,
        float slowMultiplier = 1f, float slowSeconds = 0f, float freezeSeconds = 0f)
    {
        this.damage = damage;
        this.impulse = impulse;
        this.hitOrigin = hitOrigin;
        this.slowMultiplier = slowMultiplier;
        this.slowSeconds = slowSeconds;
        this.freezeSeconds = freezeSeconds;
    }
}

/// <summary>Interface để KunPeng gây sát thương mà không phụ thuộc UI/máu cụ thể.</summary>
public interface IKunPengDamageReceiver
{
    bool IsDead { get; }
    void ReceiveKunPengHit(KunPengHit hit);
}
