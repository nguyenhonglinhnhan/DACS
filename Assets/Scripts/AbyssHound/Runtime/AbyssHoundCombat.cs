using System.Collections.Generic;
using UnityEngine;
public sealed class AbyssHoundCombat : MonoBehaviour {
    public LayerMask targetMask; public LayerMask obstacleMask;
    public float hitHeight=1.4f, hitOffsetY=.65f;
    readonly HashSet<IHoundDamageable> struck=new HashSet<IHoundDamageable>();
    readonly List<Collider2D> overlaps=new List<Collider2D>(16);
    public void BeginAttack(){struck.Clear();}
    public void Strike(int facing,float reach,float damage,float knockback=0){
        Vector2 origin=transform.position; Vector2 center=origin+new Vector2(facing*reach*.5f,hitOffsetY);
        var filter=new ContactFilter2D(); filter.SetLayerMask(targetMask); filter.useTriggers=true;
        overlaps.Clear(); Physics2D.OverlapBox(center,new Vector2(reach,hitHeight),0,filter,overlaps);
        foreach(var col in overlaps){ if(!col||col.transform==transform||col.transform.IsChildOf(transform))continue;
            if(Physics2D.Linecast(origin+Vector2.up*hitOffsetY,col.ClosestPoint(center),obstacleMask).collider)continue;
            foreach(var component in col.GetComponentsInParent<MonoBehaviour>()){
                if(component is IHoundDamageable d){if(d.IsAlive&&struck.Add(d))d.TakeHit(new HoundHit(damage,origin,knockback));break;}
            }
        }
    }
}
