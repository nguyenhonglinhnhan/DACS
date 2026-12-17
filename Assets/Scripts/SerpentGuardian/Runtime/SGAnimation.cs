using UnityEngine;
namespace SG
{
    public sealed class SGAnimation : MonoBehaviour
    {
        public Animator animator;
        public SpriteRenderer visual;
        private static readonly int[] Counts={0,8,8,8,8,12,16,8,8,12,8,4,8,12,8,12,16};
        private static readonly int[] Rates={0,8,10,12,12,12,14,10,14,14,14,12,12,10,10,12,14};
        public static int Frames(ActionId id)=>Counts[(int)id];
        public static int Fps(ActionId id)=>Rates[(int)id];
        public static float Duration(ActionId id)=>Frames(id)/(float)Fps(id);
        public void Play(ActionId id){if(animator){animator.speed=1;animator.Play("Base Layer."+id,0,0);}}
        public void Face(int direction){if(visual)visual.flipX=direction<0;}
    }
}
