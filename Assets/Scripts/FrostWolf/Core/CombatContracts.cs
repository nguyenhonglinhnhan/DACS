using UnityEngine;

namespace FrostGame.Enemies
{
    public enum ElementType { None, Ice, Fire }
    public struct DamagePacket
    {
        public float Physical, Elemental, Slow, SlowSeconds, Knockback, StunSeconds;
        public ElementType Element;
        public Vector2 Origin;
        public GameObject Source;
        public DamagePacket(float physical, float elemental, ElementType element, Vector2 origin, GameObject source,
            float slow = 0, float slowSeconds = 0, float knockback = 0, float stunSeconds = 0)
        { Physical=physical; Elemental=elemental; Element=element; Origin=origin; Source=source;
          Slow=slow; SlowSeconds=slowSeconds; Knockback=knockback; StunSeconds=stunSeconds; }
    }
    // Implement on a single MonoBehaviour at the root of each combat actor.
    public interface IDamageable
    {
        bool IsAlive { get; }
        Transform DamageTransform { get; }
        bool ReceiveDamage(DamagePacket hit);
    }
    public static class CombatQuery
    {
        public static IDamageable Find(Collider2D collider)
        {
            if (!collider) return null;
            foreach (var component in collider.GetComponentsInParent<MonoBehaviour>())
                if (component is IDamageable damageable) return damageable;
            return null;
        }
        public static float Calculate(DamagePacket hit, float armor, float resistance, float guard = 0)
        {
            float physical = Mathf.Max(0,hit.Physical) * 100f/(100f+Mathf.Max(0,armor));
            float elemental = Mathf.Max(0,hit.Elemental)*(1-Mathf.Clamp(resistance,-1,1));
            return Mathf.Max(0,(physical+elemental)*(1-Mathf.Clamp01(guard)));
        }
        public static int Away(Vector2 origin, Vector2 target, int fallback = 1)
        { return Mathf.Abs(target.x-origin.x)<.01f ? fallback : (target.x>origin.x ? 1 : -1); }
    }
    public sealed class EnemyVitals
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool Alive => Current > 0;
        public void Reset(float max) { Max=Mathf.Max(1,max); Current=Max; }
        public float Apply(float amount) { float before=Current; Current=Mathf.Max(0,Current-Mathf.Max(0,amount)); return before-Current; }
    }
    // Strongest slow wins; weaker effects resume if still active, no multiplicative stacking.
    public sealed class SlowStatus
    {
        readonly System.Collections.Generic.List<Entry> entries = new System.Collections.Generic.List<Entry>();
        struct Entry { public float amount, until; }
        public void Add(float amount,float seconds)
        {
            if(amount<=0 || seconds<=0) return;
            amount=Mathf.Clamp(amount,0,.9f);
            for(int i=0;i<entries.Count;i++) if(Mathf.Approximately(entries[i].amount,amount))
            { entries[i]=new Entry{amount=amount,until=Mathf.Max(entries[i].until,Time.time+seconds)}; return; }
            entries.Add(new Entry{amount=amount,until=Time.time+seconds});
        }
        public float Multiplier
        {
            get { float strongest=0; for(int i=entries.Count-1;i>=0;i--) { if(entries[i].until<=Time.time) entries.RemoveAt(i); else strongest=Mathf.Max(strongest,entries[i].amount); } return 1-strongest; }
        }
        public void Clear()=>entries.Clear();
    }
}
