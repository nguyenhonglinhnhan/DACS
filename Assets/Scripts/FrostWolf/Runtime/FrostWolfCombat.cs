using System.Collections.Generic;
using UnityEngine;
namespace FrostGame.Enemies
{
    public sealed class FrostWolfCombat : MonoBehaviour
    {
        public LayerMask targetMask;
        public Transform bitePoint;
        readonly HashSet<IDamageable> hitTargets=new HashSet<IDamageable>();
        readonly List<Collider2D> contacts=new List<Collider2D>(16);
        public int HitBox(Vector2 center,Vector2 size,DamagePacket packet,FrostWolfController wolf)
        {
            hitTargets.Clear();contacts.Clear();var filter=new ContactFilter2D();filter.SetLayerMask(targetMask);filter.useTriggers=true;
            Physics2D.OverlapBox(center,size,0,filter,contacts);int hits=0;
            foreach(var col in contacts)
            {
                var target=CombatQuery.Find(col);
                if(target==null||!target.IsAlive||ReferenceEquals(target,wolf)||!target.DamageTransform||!hitTargets.Add(target))continue;
                Vector2 contact=col.ClosestPoint(center);
                if(!wolf.Movement.ClearLine((Vector2)col.bounds.center))continue;
                if(!target.ReceiveDamage(packet))continue;hits++;
                wolf.VFX.Play(FrostFX.Impact,contact);
                if(target.IsAlive&&packet.Slow>0)wolf.VFX.Play(FrostFX.Slow,target.DamageTransform.position,target.DamageTransform,packet.SlowSeconds);
            }
            return hits;
        }
        public Vector2 BitePosition(FrostWolfController wolf)=>bitePoint?(Vector2)bitePoint.position:(Vector2)transform.position+new Vector2(wolf.Movement.Facing*wolf.Data.attackRange*.75f,.55f);
        public void Bite(FrostWolfController wolf)
        {
            var d=wolf.Data;var center=(Vector2)transform.position+new Vector2(wolf.Movement.Facing*d.attackRange*.5f,d.attackHeight*.5f);
            float crit=Random.value<d.criticalRate?d.criticalMultiplier:1;
            HitBox(center,new Vector2(d.attackRange,d.attackHeight),new DamagePacket(d.attackPhysical*crit,d.attackIce*crit,ElementType.Ice,transform.position,gameObject,d.attackSlow,d.attackSlowSeconds),wolf);
        }
        public void Pounce(FrostWolfController wolf,Vector2 landing)
        {
            var d=wolf.Data;var center=landing+Vector2.up*d.skillHitHeight*.5f;
            float crit=Random.value<d.criticalRate?d.criticalMultiplier:1;
            HitBox(center,new Vector2(d.skillRadius*2,d.skillHitHeight),new DamagePacket(d.skillPhysical*crit,d.skillIce*crit,ElementType.Ice,landing,gameObject,d.skillSlow,d.skillSlowSeconds,d.skillKnockback),wolf);
        }
        void OnDrawGizmosSelected(){var c=GetComponent<FrostWolfController>();var m=GetComponent<FrostWolfMovement>();if(!c||!c.data)return;var d=c.data;Gizmos.color=Color.red;Gizmos.DrawWireCube(transform.position+new Vector3((m?m.Facing:1)*d.attackRange*.5f,d.attackHeight*.5f),new Vector3(d.attackRange,d.attackHeight));}
    }
}
