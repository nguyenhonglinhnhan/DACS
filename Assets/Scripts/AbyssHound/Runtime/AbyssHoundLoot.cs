using UnityEngine;
using UnityEngine.Events;
public sealed class AbyssHoundLoot : MonoBehaviour {
    public GameObject lootPrefab; public UnityEvent<int,int> onReward; bool given;
    public void ResetLoot(){given=false;}
    public void Drop(int xp,int gold){if(given)return;given=true;if(lootPrefab)Instantiate(lootPrefab,transform.position,Quaternion.identity);onReward?.Invoke(xp,gold);}
}
