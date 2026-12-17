using UnityEngine;
namespace TaotieBoss {
    // One cast, two wave fronts, one accepted attempt per Player.
    public class TaotieShockwave : MonoBehaviour {
        ITaotieTarget target;TaotieCombat combat;
        Vector2 origin;float range,speed,height,travel;
        int damage;LayerMask walls;bool attempted,left=true,right=true;
        public void Launch(Vector2 at,ITaotieTarget t,TaotieCombat c,int dmg,float r,float s,float h,LayerMask mask){
            origin=at;target=t;combat=c;damage=dmg;range=r;speed=s;height=h;walls=mask;travel=0;
        }
        void FixedUpdate(){
            if(target==null || !target.IsAlive || !target.Hurtbox){Destroy(gameObject);return;}
            float next=Mathf.Min(range,travel+speed*Time.fixedDeltaTime);
            for(int side=-1;side<=1;side+=2){
                if(side<0?!left:!right)continue;
                Vector2 start=origin+new Vector2(side*travel,height*.5f);
                var wall=Physics2D.Raycast(start,Vector2.right*side,next-travel,walls);
                float end=wall.collider?travel+wall.distance:next;
                var b=target.Hurtbox.bounds;
                float x1=origin.x+side*travel,x2=origin.x+side*end;
                bool overlap=b.max.x>=Mathf.Min(x1,x2) && b.min.x<=Mathf.Max(x1,x2) &&
                    b.max.y>=origin.y && b.min.y<=origin.y+height;
                if(!attempted && overlap){
                    attempted=true;
                    if(target.ReceiveTaotieHit(damage,new Vector2(side*5,2)))combat.RegisterHit(target);
                }
                if(wall.collider){if(side<0)left=false;else right=false;}
            }
            travel=next;if(travel>=range||(!left&&!right))Destroy(gameObject);
        }
        public void Cancel(){enabled=false;Destroy(gameObject);}
    }
}
