using UnityEngine;
// One profile per save slot; no personal data, only in-game action counts.
public sealed class PlayerBehaviorProfile : MonoBehaviour {
    [System.Serializable] class Data { public float melee,ranged,dodge,jump,retreat; public int samples; }
    public static PlayerBehaviorProfile Instance {get;private set;}
    [SerializeField] string saveKey="AbyssHound.Behavior.v1";
    Data past=new Data(), current=new Data();
    public int Samples=>past.samples;
    void Awake(){if(Instance&&Instance!=this){Destroy(gameObject);return;} Instance=this; DontDestroyOnLoad(gameObject); Load();}
    void OnDestroy(){if(Instance==this)Instance=null;}
    public void Record(PlayerAction action){if(current.samples>=10000)return; current.samples++; switch(action){case PlayerAction.Melee:current.melee++;break;case PlayerAction.Ranged:current.ranged++;break;case PlayerAction.Dodge:current.dodge++;break;case PlayerAction.Jump:current.jump++;break;case PlayerAction.Retreat:current.retreat++;break;}}
    public float Rate(PlayerAction action){float total=past.melee+past.ranged+past.dodge+past.jump+past.retreat; if(total<=0)return 0; switch(action){case PlayerAction.Melee:return past.melee/total;case PlayerAction.Ranged:return past.ranged/total;case PlayerAction.Dodge:return past.dodge/total;case PlayerAction.Jump:return past.jump/total;default:return past.retreat/total;}}
    // Call ONCE when a level is completed; pending counts clear so repeated calls do not duplicate.
    public void CommitLevel(){if(current.samples==0)return; const float retain=.8f; past.melee=past.melee*retain+current.melee; past.ranged=past.ranged*retain+current.ranged; past.dodge=past.dodge*retain+current.dodge; past.jump=past.jump*retain+current.jump; past.retreat=past.retreat*retain+current.retreat; past.samples=Mathf.Min(10000,Mathf.RoundToInt(past.samples*retain)+current.samples); current=new Data(); PlayerPrefs.SetString(saveKey,JsonUtility.ToJson(past));PlayerPrefs.Save();}
    public void DiscardLevel(){current=new Data();}
    public void ClearProfile(){past=new Data();current=new Data();PlayerPrefs.DeleteKey(saveKey);PlayerPrefs.Save();}
    void Load(){try{past=JsonUtility.FromJson<Data>(PlayerPrefs.GetString(saveKey,"{}"))??new Data();}catch(System.Exception){past=new Data();}}
}
