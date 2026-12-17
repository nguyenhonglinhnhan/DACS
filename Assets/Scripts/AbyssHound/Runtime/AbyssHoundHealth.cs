using System;
using UnityEngine;
public sealed class AbyssHoundHealth : MonoBehaviour, IHoundDamageable {
    public float Current {get;private set;} public float Maximum {get;private set;}
    public bool IsAlive => Current>0; public float Ratio => Maximum>0?Current/Maximum:0;
    public bool Invulnerable {get;set;}
    public event Action<float,float> Changed;
    public event Action<HoundHit> Hit, Died;
    public void ResetHealth(float max) { Maximum=Mathf.Max(1,max); Current=Maximum; Invulnerable=false; Changed?.Invoke(Current,Maximum); }
    public bool TakeHit(HoundHit hit) {
        if (!isActiveAndEnabled || !IsAlive || Invulnerable || !(hit.Damage>0) || float.IsInfinity(hit.Damage)) return false;
        Current=Mathf.Max(0,Current-hit.Damage); Changed?.Invoke(Current,Maximum);
        if (IsAlive) Hit?.Invoke(hit); else Died?.Invoke(hit); return true;
    }
    public void Heal(float amount) { if (!IsAlive || !(amount>0)) return; Current=Mathf.Min(Maximum,Current+amount); Changed?.Invoke(Current,Maximum); }
}
