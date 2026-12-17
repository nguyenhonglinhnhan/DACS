using UnityEngine;
public sealed class AbyssHoundDetection : MonoBehaviour {
    public Transform target; public LayerMask obstacleMask; public string playerTag="Player";
    float nextSearch;
    public Transform Find(float range,float vertical){
        if(!target && Time.time>=nextSearch){nextSearch=Time.time+.3f; try{var obj=GameObject.FindGameObjectWithTag(playerTag); if(obj)target=obj.transform;}catch(UnityException){}}
        return Visible(target,range,vertical)?target:null;
    }
    public bool Visible(Transform t,float range,float vertical){
        if(!t||!t.gameObject.activeInHierarchy)return false;
        foreach(var m in t.GetComponentsInParent<MonoBehaviour>())if(m is IHoundDamageable d&&!d.IsAlive)return false;
        Vector2 delta=t.position-transform.position;
        if(delta.sqrMagnitude>range*range||Mathf.Abs(delta.y)>vertical)return false;
        return !Physics2D.Linecast((Vector2)transform.position+Vector2.up*.4f,(Vector2)t.position+Vector2.up*.4f,obstacleMask).collider;
    }
}
