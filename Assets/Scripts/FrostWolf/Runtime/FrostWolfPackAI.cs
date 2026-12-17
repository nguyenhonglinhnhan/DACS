using System.Collections.Generic;
using UnityEngine;
namespace FrostGame.Enemies
{
    public sealed class FrostWolfPackAI : MonoBehaviour
    {
        static readonly HashSet<FrostWolfPackAI> wolves=new HashSet<FrostWolfPackAI>();
        static readonly Dictionary<int,FrostWolfPackAI> owners=new Dictionary<int,FrostWolfPackAI>();
        static readonly Dictionary<int,float> next=new Dictionary<int,float>();
        int reserved;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics(){wolves.Clear();owners.Clear();next.Clear();}
        void OnEnable()=>wolves.Add(this);
        void OnDisable(){Release(0);wolves.Remove(this);}
        public bool TryReserve(Transform target)
        {
            if(!target)return false;if(next.Count>64){var expired=new List<int>();foreach(var pair in next)if(pair.Value<=Time.time)expired.Add(pair.Key);foreach(int key in expired)next.Remove(key);}int id=target.GetInstanceID();if(reserved==id)return true;
            if(reserved!=0)Release(0);
            if(owners.TryGetValue(id,out var owner)&&owner&&owner!=this)return false;
            if(next.TryGetValue(id,out float until)&&Time.time<until)return false;
            owners[id]=this;next.Remove(id);reserved=id;return true;
        }
        public void Release(float gap){if(reserved==0)return;if(owners.TryGetValue(reserved,out var owner)&&owner==this){owners.Remove(reserved);next[reserved]=Time.time+gap;}reserved=0;}
        public float SpeedFactor(float radius,float bonus)
        {
            foreach(var wolf in wolves) if(wolf&&wolf!=this&&wolf.TryGetComponent<FrostWolfController>(out var c)&&c.IsAlive&&((Vector2)(wolf.transform.position-transform.position)).sqrMagnitude<=radius*radius)return 1+bonus;
            return 1;
        }
    }
}
