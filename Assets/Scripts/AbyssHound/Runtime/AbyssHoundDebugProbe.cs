using UnityEngine;
// Optional Play Mode test helper; remove from production prefab.
public sealed class AbyssHoundDebugProbe : MonoBehaviour {
    [ContextMenu("Test/Hit 25")]
    void Hit(){Apply(25,0,0);}
    [ContextMenu("Test/Knockback")]
    void Knockback(){Apply(15,6,0);}
    [ContextMenu("Test/Stun 1.5s")]
    void Stun(){Apply(5,0,1.5f);}
    [ContextMenu("Test/Lethal hit")]
    void Kill(){Apply(100000,0,0);}
    void Apply(float damage,float force,float stun){if(!Application.isPlaying)return;var health=GetComponent<AbyssHoundHealth>();if(health)health.TakeHit(new HoundHit(damage,(Vector2)transform.position+Vector2.right,force,stun));}
}
