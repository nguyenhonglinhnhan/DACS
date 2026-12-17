using System.Collections.Generic;
using UnityEngine;
namespace TaotieBoss {
    public class TaotieVFX : MonoBehaviour {
        [SerializeField] TaotieVFXPool pool;
        [SerializeField] Transform mouthPoint,chestPoint,clawPoint,groundImpactPoint,dashPoint,centerPoint;
        TaotieHealth health;TaotieMovement movement;
        readonly Dictionary<TaotieEffect,TaotieVFXPool.Lease> continuous=new Dictionary<TaotieEffect,TaotieVFXPool.Lease>();
        public Transform Chest=>chestPoint;
        public Transform Ground=>groundImpactPoint;
        public bool Ready=>pool && pool.Ready && mouthPoint && chestPoint && clawPoint && groundImpactPoint && dashPoint && centerPoint;
        public void Initialize(TaotieHealth h,TaotieMovement m){health=h;movement=m;pool.Warm();}
        Transform Socket(TaotieEffect f){
            switch(f){
                case TaotieEffect.Bite:return mouthPoint;
                case TaotieEffect.ClawSlash:return clawPoint;
                case TaotieEffect.VortexStart:case TaotieEffect.VortexHold:case TaotieEffect.VortexEnd:
                case TaotieEffect.AbsorbEnergy:case TaotieEffect.Healing:return chestPoint;
                case TaotieEffect.GroundShockwave:return groundImpactPoint;
                case TaotieEffect.ChargeDash:return dashPoint;
                default:return centerPoint;
            }
        }
        public void One(TaotieEffect fx,float life,bool follow=false,float speed=1){
            var p=Socket(fx);pool.Play(fx,p.position,follow?p:null,movement.Facing,health.Red,life,speed);
        }
        public void Impact(Vector3 p)=>pool.Play(TaotieEffect.Impact,p,null,movement.Facing,health.Red,.5f);
        public void StartFx(TaotieEffect fx){
            StopFx(fx);var p=Socket(fx);
            continuous[fx]=pool.Play(fx,p.position,p,movement.Facing,health.Red,0);
        }
        public void Warning(Vector3 p,float life){
            StopFx(TaotieEffect.Warning);
            continuous[TaotieEffect.Warning]=pool.Play(TaotieEffect.Warning,p,null,movement.Facing,health.Red,life);
        }
        public void StopFx(TaotieEffect fx){
            if(continuous.TryGetValue(fx,out var l)){pool.Release(l);continuous.Remove(fx);}
        }
        public void StopContinuous(){
            foreach(var l in continuous.Values)pool.Release(l);continuous.Clear();
        }
        public void ClearAll(){StopContinuous();pool.Clear();}
    }
}
