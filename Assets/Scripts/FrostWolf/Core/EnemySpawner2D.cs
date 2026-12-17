using System.Collections.Generic;
using UnityEngine;
namespace FrostGame.Enemies
{
    public sealed class EnemySpawner2D : MonoBehaviour
    {
        public GameObject prefab;
        public Transform[] spawnPoints;
        public bool respawn;
        [Min(0)] public float respawnDelay=5;
        readonly List<GameObject> instances=new List<GameObject>();
        readonly List<float> ready=new List<float>();
        void Start(){if(!prefab||spawnPoints==null)return;foreach(var point in spawnPoints){instances.Add(point?Instantiate(prefab,point.position,point.rotation):null);ready.Add(-1);}}
        void Update(){if(!respawn||!prefab)return;for(int i=0;i<instances.Count;i++){if(instances[i]||!spawnPoints[i])continue;if(ready[i]<0)ready[i]=Time.time+respawnDelay;if(Time.time>=ready[i]){instances[i]=Instantiate(prefab,spawnPoints[i].position,spawnPoints[i].rotation);ready[i]=-1;}}}
    }
}
