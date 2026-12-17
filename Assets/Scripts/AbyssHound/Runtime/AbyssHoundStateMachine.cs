using UnityEngine;
public sealed class AbyssHoundStateMachine {
    public HoundState Current {get;private set;} = HoundState.Idle;
    public float Elapsed {get;private set;} public float Previous {get;private set;}
    public void Enter(HoundState state) { Current=state; Elapsed=Previous=0; }
    public void Tick(float dt) { Previous=Elapsed; Elapsed+=Mathf.Max(0,dt); }
    public bool Reached(float time) => Elapsed>=time && Previous<time;
    public bool IsFree => Current==HoundState.Idle || Current==HoundState.Walk || Current==HoundState.Run;
}
