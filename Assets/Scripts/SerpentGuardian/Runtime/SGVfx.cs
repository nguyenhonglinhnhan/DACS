using UnityEngine;
namespace SG
{
    public sealed class SGVfx : MonoBehaviour
    {
        public Sprite[] sweep, thrust, defense, impact, warning;
        public int sortingOrder=5;
        public float effectScale=1;
        public SGVfxPlayback Spawn(int id,Vector3 position,int facing=1,float duration=0)
        {
            Sprite[] frames=id==17?sweep:id==18?thrust:id==19?defense:id==20?impact:warning;
            if(frames==null||frames.Length==0)return null;
            var go=new GameObject("SG_VFX_"+id);go.transform.position=position;go.transform.localScale=Vector3.one*effectScale;
            var sr=go.AddComponent<SpriteRenderer>();sr.sortingOrder=sortingOrder;sr.flipX=facing<0&&id!=21;
            var playback=go.AddComponent<SGVfxPlayback>();playback.Setup(sr,frames,id==21?8:id==19?12:16,id==21,duration);return playback;
        }
    }
}
