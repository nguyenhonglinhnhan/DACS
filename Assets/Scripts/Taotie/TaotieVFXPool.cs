using System.Collections.Generic;
using UnityEngine;
namespace TaotieBoss {
    public class TaotieVFXPool : MonoBehaviour {
        [SerializeField] GameObject prefab;
        [SerializeField] RuntimeAnimatorController baseController;
        [SerializeField] AnimatorOverrideController redController;
        [SerializeField,Min(0)] int prewarm=8;
        public bool Ready=>prefab && prefab.GetComponent<Animator>() && baseController && redController;
        public sealed class Lease {
            internal GameObject obj;
            internal Animator animator;
            internal Transform follow;
            internal Vector3 fixedPosition;
            internal float expires;
            internal bool active;
        }
        readonly List<Lease> all=new List<Lease>();
        public void Warm(){while(all.Count<prewarm)Create();}
        Lease Create(){
            var go=Instantiate(prefab,transform);
            go.SetActive(false);
            var l=new Lease{obj=go,animator=go.GetComponent<Animator>()};
            all.Add(l);return l;
        }
        public Lease Play(TaotieEffect fx,Vector3 position,Transform follow,int facing,bool red,float life,float speed=1){
            var l=all.Find(x=>!x.active)??Create();
            l.active=true;l.follow=follow;l.fixedPosition=position;l.expires=life>0?Time.time+life:float.PositiveInfinity;
            l.obj.transform.position=position;
            // Các sheet hiệu ứng có kích thước khác nhau, gốc xoáy hút nằm bên phải.
            float scale=fx switch {
                TaotieEffect.Bite => .66f,
                TaotieEffect.ClawSlash => .85f,
                TaotieEffect.VortexStart or TaotieEffect.VortexHold or TaotieEffect.VortexEnd => red ? .84f : .74f,
                TaotieEffect.GroundShockwave => red ? 1.93f : 1.72f,
                TaotieEffect.ChargeDash => .45f,
                TaotieEffect.Warning => .85f,
                TaotieEffect.Impact => .34f,
                _ => .65f
            };
            float height=fx==TaotieEffect.GroundShockwave ? .52f : scale;
            l.obj.transform.localScale=new Vector3(facing<0 ? scale : -scale,height,1);
            l.obj.SetActive(true);
            l.animator.runtimeAnimatorController=red?redController:baseController;
            l.animator.Rebind();l.animator.SetFloat("FxSpeed",speed);
            l.animator.SetInteger("Effect",(int)fx);
            string path="Base Layer."+fx;
            if(l.animator.HasState(0,Animator.StringToHash(path)))l.animator.Play(path,0,0);
            else Debug.LogError("Missing VFX state "+path,this);
            return l;
        }
        public void Release(Lease l){
            if(l==null||!l.active||!l.obj)return;
            l.active=false;l.follow=null;l.animator.SetInteger("Effect",0);l.obj.SetActive(false);
        }
        public void Clear(){foreach(var l in all)Release(l);}
        void LateUpdate(){
            foreach(var l in all)if(l.active){
                if(Time.time>=l.expires){Release(l);continue;}
                l.obj.transform.position=l.follow?l.follow.position:l.fixedPosition;
            }
        }
        void OnDisable()=>Clear();
    }
}
