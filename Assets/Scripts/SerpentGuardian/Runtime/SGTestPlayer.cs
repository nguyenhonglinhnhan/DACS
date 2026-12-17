using UnityEngine;
namespace SG
{
    // Optional debug controls for testing without a finished Player controller. Remove before release.
    [RequireComponent(typeof(SGPlayerBridge))]
    public sealed class SGTestPlayer : MonoBehaviour
    {
        public SerpentGuardianAI enemy;
        public float damage=35, range=3;
        private SGPlayerBridge bridge;private float windupUntil;private bool pending,ranged,unblockable;private float dodgeUntil;
        private void Awake(){bridge=GetComponent<SGPlayerBridge>();}
        private void Update(){if(!enemy)enemy=FindFirstObjectByType<SerpentGuardianAI>();if(pending&&Time.time>=windupUntil){pending=false;bridge.SetAttackWindup(false);if(!bridge.Alive)return;if(ranged)bridge.ReportRanged();else bridge.ReportMelee();if(enemy&&Vector2.Distance(transform.position,enemy.transform.position)<=(ranged?7:range))enemy.ReceiveHit(new CombatHit(damage,transform.position,unblockable?5:0,unblockable,ranged));}if(bridge.Dodging&&Time.time>=dodgeUntil)bridge.SetDodging(false);}
        private void Queue(bool r,bool u){if(pending||!bridge.Alive)return;ranged=r;unblockable=u;pending=true;windupUntil=Time.time+.45f;bridge.SetAttackWindup(true);}
        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10,10,260,340),GUI.skin.box);
            GUILayout.Label("SG test player HP: "+bridge.DemoHealth.ToString("0"));
            GUILayout.Label(enemy?"Enemy: "+enemy.State+" | HP "+enemy.Health.ToString("0"):"No enemy found");
            if(GUILayout.Button("Melee (windup 0.45s)"))Queue(false,false);
            if(GUILayout.Button("Ranged"))Queue(true,false);
            if(GUILayout.Button("Heavy / knockback"))Queue(false,true);
            if(GUILayout.Button("Toggle block"))bridge.SetBlocking(!bridge.Blocking);
            if(GUILayout.Button("Dodge 0.5s")){bridge.SetDodging(true);dodgeUntil=Time.time+.5f;}
            if(GUILayout.Button("Report jump habit"))bridge.ReportJump();
            if(GUILayout.Button("Move left 1 unit"))Move(-1);
            if(GUILayout.Button("Move right 1 unit"))Move(1);
            if(GUILayout.Button("Reset player HP"))bridge.ResetDemo();
            if(GUILayout.Button("Save learning"))PlayerBehaviorMemory.Ensure().Save();
            if(GUILayout.Button("Reset learning"))PlayerBehaviorMemory.Ensure().ResetProfile();
            GUILayout.EndArea();
        }
        private void Move(int d){var rb=GetComponent<Rigidbody2D>();if(rb)rb.position+=Vector2.right*d;else transform.position+=Vector3.right*d;}
    }
}
