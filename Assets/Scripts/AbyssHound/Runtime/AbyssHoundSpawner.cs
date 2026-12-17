using UnityEngine;
public sealed class AbyssHoundSpawner : MonoBehaviour {
    public AbyssHoundController prefab; public Transform[] spawnPoints;
    public void SpawnAll(){if(!prefab||spawnPoints==null)return;foreach(var point in spawnPoints)if(point)Instantiate(prefab,point.position,Quaternion.identity);}
}
