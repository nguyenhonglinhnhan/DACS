using UnityEngine;
namespace SG
{
    public sealed class SGVfxPlayback : MonoBehaviour
    {
        private SpriteRenderer visual;private Sprite[] sprites;private float elapsed,life;private int fps;private bool loop;
        public void Setup(SpriteRenderer renderer,Sprite[] frames,int rate,bool repeat,float duration)
        {visual=renderer;sprites=frames;fps=rate;loop=repeat;life=duration>0?duration:frames.Length/(float)rate;visual.sprite=frames[0];}
        private void Update(){if(sprites==null)return;elapsed+=Time.deltaTime;if(elapsed>=life){Destroy(gameObject);return;}
            int f=Mathf.FloorToInt(elapsed*fps);visual.sprite=sprites[loop?f%sprites.Length:Mathf.Min(f,sprites.Length-1)];}
        public void Stop(){Destroy(gameObject);}
    }
}
