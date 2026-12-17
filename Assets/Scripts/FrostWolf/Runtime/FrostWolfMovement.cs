using UnityEngine;
namespace FrostGame.Enemies
{
    [RequireComponent(typeof(Rigidbody2D),typeof(Collider2D))]
    public sealed class FrostWolfMovement : MonoBehaviour
    {
        public LayerMask groundMask;
        public Transform visual;
        public Vector2 groundOffset=new Vector2(0,-.04f), groundSize=new Vector2(.65f,.14f);
        public float wallHeight=.5f,wallDistance=.85f,edgeDistance=.9f,edgeDepth=.55f;
        public Rigidbody2D Body {get;private set;}
        public int Facing {get;private set;}=1;
        Vector3 originalVisualScale;
        void Awake(){Body=GetComponent<Rigidbody2D>();if(visual)originalVisualScale=visual.localScale;}
        public void Face(int dir){if(dir==0)return;Facing=dir>0?1:-1;if(visual){var scale=originalVisualScale;scale.x=Mathf.Abs(scale.x)*Facing;visual.localScale=scale;}}
        public bool Grounded=>Physics2D.OverlapBox(Body.position+groundOffset,groundSize,0,groundMask)!=null;
        public bool Wall(int dir)=>Physics2D.Raycast(Body.position+Vector2.up*wallHeight,Vector2.right*dir,wallDistance,groundMask).collider!=null;
        public bool HasFloor(int dir)=>Physics2D.Raycast(Body.position+new Vector2(dir*edgeDistance,.12f),Vector2.down,edgeDepth,groundMask).collider!=null;
        public bool CanWalk(int dir)=>!Wall(dir)&&HasFloor(dir);
        public void Move(float x,bool avoidEdge=true){int dir=x>0?1:-1;if(Mathf.Abs(x)>.001f&&(Wall(dir)||(avoidEdge&&!HasFloor(dir))))x=0;Body.linearVelocity=new Vector2(x,Body.linearVelocity.y);}
        public void Stop()=>Body.linearVelocity=new Vector2(0,Body.linearVelocity.y);
        public bool ClearLine(Vector2 point)=>!Physics2D.Linecast(Body.position+Vector2.up*.6f,point,groundMask).collider;
        public bool FindLanding(Vector2 target,out Vector2 floor)
        {
            var hit=Physics2D.Raycast(new Vector2(target.x,Mathf.Max(target.y,Body.position.y)+.9f),Vector2.down,3f,groundMask);
            floor=hit.point;return hit.collider&&hit.normal.y>.6f&&Mathf.Abs(floor.y-Body.position.y)<=1.0f;
        }
        public void Launch(Vector2 velocity){Body.linearVelocity=velocity;}
    }
}
