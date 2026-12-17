using UnityEngine;
[RequireComponent(typeof(Rigidbody2D),typeof(SpriteRenderer))]
public sealed class AbyssHoundMovement : MonoBehaviour {
    public Transform groundCheck; public LayerMask groundMask; public float groundRadius=.15f, ledgeAhead=.65f, ledgeDepth=.6f;
    public bool avoidLedges=true;
    public int Facing {get;private set;}=1;
    Rigidbody2D body; SpriteRenderer sprite;
    public bool Grounded => groundCheck && Physics2D.OverlapCircle(groundCheck.position,groundRadius,groundMask)!=null;
    public Vector2 Velocity => body.linearVelocity;
    void Awake(){ body=GetComponent<Rigidbody2D>(); sprite=GetComponent<SpriteRenderer>(); }
    public void Face(float direction){ if(Mathf.Abs(direction)>.01f) Facing=direction>0?1:-1; sprite.flipX=Facing<0; }
    public bool Safe(int direction){ if(!avoidLedges||!groundCheck||!Grounded)return true;
        Vector2 at=(Vector2)groundCheck.position+Vector2.right*direction*ledgeAhead;
        return Physics2D.Raycast(at,Vector2.down,ledgeDepth,groundMask).collider!=null; }
    public void Move(float x,bool guard=true){ if(guard&&Mathf.Abs(x)>.01f&&!Safe(x>0?1:-1))x=0; body.linearVelocity=new Vector2(x,body.linearVelocity.y); }
    public void Stop(){Move(0,false);}
    public void Launch(float x,float y){body.linearVelocity=new Vector2(x,y);}
    public void ResetMotion(){body.linearVelocity=Vector2.zero; Face(1);}
}
