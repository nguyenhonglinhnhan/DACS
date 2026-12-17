using UnityEngine;
namespace TaotieBoss {
    [RequireComponent(typeof(Rigidbody2D))]
    public class TaotieMovement : MonoBehaviour {
        [SerializeField] Transform facingRoot, groundCheck;
        [SerializeField] Collider2D bodyCollider;
        [SerializeField] LayerMask groundMask, wallMask;
        [SerializeField] float groundRadius=.15f, edgeLook=.25f, groundProbe=.65f, skin=.05f;
        Rigidbody2D rb; float desired, pendingJump;
        bool allowAir;
        public int Facing {get;private set;}=-1;
        public bool BlockedWall {get;private set;}
        public bool BlockedEdge {get;private set;}
        public bool Grounded=>groundCheck && Physics2D.OverlapCircle(groundCheck.position,groundRadius,groundMask)!=null;
        public float Speed=>Mathf.Abs(rb.linearVelocity.x);
        public Collider2D Body=>bodyCollider;
        public bool Ready=>facingRoot && groundCheck && bodyCollider && groundMask.value!=0 && wallMask.value!=0;
        public void Initialize(){rb=GetComponent<Rigidbody2D>();ResetMotor();}
        public void ResetMotor(){desired=pendingJump=0;allowAir=false;rb.linearVelocity=Vector2.zero;SetFacing(-1);}
        public void SetFacing(int dir){
            Facing=dir<0?-1:1;
            var scale=facingRoot.localScale;scale.x=Mathf.Abs(scale.x)*(Facing<0?1:-1);facingRoot.localScale=scale;
        }
        public void Drive(float vx,bool air=false){desired=vx;allowAir=air;}
        public void Stop(){desired=0;allowAir=false;}
        public void Jump(float y){pendingJump=y;allowAir=true;}
        public bool WallAhead(int dir,float travel){
            if(travel<=0) return false;
            var b=bodyCollider.bounds;
            var size=new Vector2(Mathf.Max(.02f,b.size.x-2*skin),Mathf.Max(.02f,b.size.y-2*skin));
            return Physics2D.BoxCast(b.center,size,0,Vector2.right*dir,travel+skin,wallMask).collider!=null;
        }
        public bool FloorAhead(int dir,float travel){
            var b=bodyCollider.bounds;
            var start=new Vector2(b.center.x+dir*(b.extents.x+travel+edgeLook),b.min.y+.15f);
            return Physics2D.Raycast(start,Vector2.down,groundProbe,groundMask).collider!=null;
        }
        public bool Safe(int dir,float travel){
            if(WallAhead(dir,travel))return false;
            int steps=Mathf.Max(1,Mathf.CeilToInt(travel/.35f));
            for(int i=1;i<=steps;i++)if(!FloorAhead(dir,travel*i/steps))return false;
            return true;
        }
        // Dash may hit a wall later in the path, but cannot start against a wall or cross an open drop.
        public bool SafeDash(int dir,float travel){
            if(WallAhead(dir,.15f))return false;
            for(float t=.2f;t<=travel+.2f;t+=.2f){
                if(WallAhead(dir,t))return true; // controlled collision => Stun
                if(!FloorAhead(dir,t))return false;
            }
            return true;
        }
        // Conservative raised-platform check. No navigation mesh or arbitrary gap traversal.
        public bool PlanJump(int dir,float y,Vector2 targetFeet,float maxSpeed,out float vx){
            vx=0;if(!Grounded)return false;
            var b=bodyCollider.bounds;
            float g=Mathf.Max(.1f,Mathf.Abs(Physics2D.gravity.y*rb.gravityScale));
            float apex=y*y/(2*g),dy=targetFeet.y-b.min.y;
            if(dy>apex-.1f)return false;
            // Require landing footprint, not merely a point below the Player.
            foreach(float offset in new[]{0f,-b.extents.x*.8f,b.extents.x*.8f})
                if(!Physics2D.Raycast(targetFeet+new Vector2(offset,.25f),Vector2.down,.7f,groundMask).collider)return false;
            if(Physics2D.BoxCast(b.center,b.size*.9f,0,Vector2.up,apex,wallMask).collider)return false;
            if(WallAhead(dir,.25f))return false;
            float time=(y+Mathf.Sqrt(Mathf.Max(0,y*y-2*g*dy)))/g;
            vx=(targetFeet.x-b.center.x)/time;
            return Mathf.Abs(vx)<=maxSpeed && vx*dir>0;
        }
        void FixedUpdate(){
            if(rb==null)return;
            var v=rb.linearVelocity;
            BlockedWall=BlockedEdge=false;
            if(pendingJump>0){v.y=pendingJump;pendingJump=0;}
            float x=desired;
            if(Mathf.Abs(x)>.001f){
                int dir=x<0?-1:1;float travel=Mathf.Abs(x)*Time.fixedDeltaTime;
                BlockedWall=WallAhead(dir,travel);
                BlockedEdge=!allowAir && !FloorAhead(dir,travel);
                if(BlockedWall||BlockedEdge)x=0;
            }
            v.x=x;rb.linearVelocity=v;
        }
    }
}
