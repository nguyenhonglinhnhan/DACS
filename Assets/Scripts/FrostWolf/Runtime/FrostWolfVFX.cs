using System;
using System.Collections.Generic;
using UnityEngine;
namespace FrostGame.Enemies
{
    public enum FrostFX { Attack, Skill, Impact, Defense, FrostMist, Slow, Warning, Death }
    [Serializable] public class FrostFXDefinition
    {
        public FrostFX type; public Sprite[] frames; public float fps=8; public bool loop; public float scale=1;
        public int sortingOrder=2; public float alpha=1; public bool fadeEnd;
    }
    public sealed class FrostWolfVFX : MonoBehaviour
    {
        public FrostFXDefinition[] effects;
        public int prewarm=2;
        public string sortingLayer="Default";
        public int maxPoolSize=32;
        sealed class Instance
        {
            public SpriteRenderer renderer; public FrostFXDefinition def; public Transform follow; public bool follows;
            public Vector3 offset; public float start,until; public int generation;
        }
        readonly List<Instance> pool=new List<Instance>();
        Transform host;
        void Awake(){host=new GameObject(name+"_VFXPool").transform;for(int i=0;i<Mathf.Min(prewarm,Mathf.Min(maxPoolSize,255));i++)Make();}
        Instance Make(){var go=new GameObject("PooledFrostVFX");go.transform.SetParent(host,false);var sr=go.AddComponent<SpriteRenderer>();sr.sortingLayerName=sortingLayer;go.SetActive(false);var item=new Instance{renderer=sr};pool.Add(item);return item;}
        // Handle includes generation, so a stale handle cannot stop a recycled object.
        public int Play(FrostFX type,Vector3 position,Transform follow=null,float seconds=0,int facing=1)
        {
            var def=Array.Find(effects??Array.Empty<FrostFXDefinition>(),x=>x!=null&&x.type==type);
            if(def==null||def.frames==null||def.frames.Length==0||!host)return 0;
            int i=pool.FindIndex(x=>!x.renderer.gameObject.activeSelf);
            if(i<0){if(pool.Count>=Mathf.Min(maxPoolSize,255))return 0;Make();i=pool.Count-1;}
            var item=pool[i];item.generation=item.generation%8000000+1;item.def=def;item.follow=follow;item.follows=follow!=null;item.offset=follow?position-follow.position:Vector3.zero;
            item.start=Time.time;item.until=seconds>0?Time.time+seconds:def.loop?float.PositiveInfinity:Time.time+def.frames.Length/Mathf.Max(1,def.fps);
            item.renderer.transform.position=position;item.renderer.transform.localScale=new Vector3(def.scale*(facing<0?-1:1),def.scale,1);
            item.renderer.sprite=def.frames[0];item.renderer.sortingOrder=def.sortingOrder+2;item.renderer.color=new Color(1,1,1,def.alpha);item.renderer.gameObject.SetActive(true);
            return item.generation*256+i+1;
        }
        public void Stop(int handle){if(handle<=0)return;int i=handle%256-1;if(i>=0&&i<pool.Count&&pool[i].generation==handle/256)pool[i].renderer.gameObject.SetActive(false);}
        void LateUpdate()
        {
            foreach(var item in pool)
            {
                if(!item.renderer.gameObject.activeSelf)continue;
                if(Time.time>=item.until||(item.follows&&!item.follow)){item.renderer.gameObject.SetActive(false);continue;}
                if(item.follow)item.renderer.transform.position=item.follow.position+item.offset;
                var d=item.def;float elapsed=Time.time-item.start;int frame=Mathf.FloorToInt(elapsed*Mathf.Max(1,d.fps));
                item.renderer.sprite=d.frames[d.loop?frame%d.frames.Length:Mathf.Min(frame,d.frames.Length-1)];
                float alpha=d.alpha;if(d.fadeEnd&&!float.IsInfinity(item.until))alpha*=Mathf.Clamp01((item.until-Time.time)/.25f);
                item.renderer.color=new Color(1,1,1,alpha);
            }
        }
        void OnDisable(){foreach(var item in pool)if(item.renderer)item.renderer.gameObject.SetActive(false);}
        void OnDestroy(){if(host)Destroy(host.gameObject);}
    }
}
