using System.Collections.Generic;
using UnityEngine;
namespace TaotieBoss {
    public class TaotieHitbox : MonoBehaviour {
        [SerializeField] Collider2D area;
        readonly HashSet<ITaotieTarget> hit=new HashSet<ITaotieTarget>();
        public bool Ready=>area!=null;
        public void ResetCast()=>hit.Clear();
        public bool Contains(ITaotieTarget target){
            if(target==null || !target.IsAlive || !target.Hurtbox || !area)return false;
            // Areas remain enabled as trigger-only query shapes. No trigger damage callback.
            var result=area.Distance(target.Hurtbox);
            return result.isValid && result.distance<=0;
        }
        public bool TryHit(ITaotieTarget target,int amount,Vector2 knockback){
            if(!Contains(target) || !hit.Add(target))return false;
            return target.ReceiveTaotieHit(amount,knockback);
        }
    }
}
