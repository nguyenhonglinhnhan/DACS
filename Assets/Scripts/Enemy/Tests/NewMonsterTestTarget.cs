#if UNITY_EDITOR
using FrostGame.Enemies;
using UnityEngine;

public sealed class NewMonsterTestTarget : MonoBehaviour, IDamageable, IHoundDamageable
{
    public bool IsAlive => true;
    public Transform DamageTransform => transform;
    public int Hits { get; private set; }
    public bool ReceiveDamage(DamagePacket hit) { Hits++; return true; }
    public bool TakeHit(HoundHit hit) { Hits++; return true; }
}
#endif
