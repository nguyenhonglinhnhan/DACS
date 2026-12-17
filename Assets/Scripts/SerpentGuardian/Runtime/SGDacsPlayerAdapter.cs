using TaotieBoss;
using UnityEngine;

namespace SG
{
    [RequireComponent(typeof(PlayerController), typeof(SGPlayerBridge))]
    public sealed class SGDacsPlayerAdapter : MonoBehaviour
    {
        private PlayerController controller;
        private PlayerHealth health;
        private SGPlayerBridge bridge;
        private float dodgeUntil;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            bridge = GetComponent<SGPlayerBridge>();
        }

        private void OnEnable()
        {
            controller.CombatAction += OnAction;
            bridge.Damaged += OnDamage;
        }

        private void OnDisable()
        {
            controller.CombatAction -= OnAction;
            bridge.Damaged -= OnDamage;
        }

        private void Update()
        {
            bridge.SetAlive(!controller.IsDead && (!health || !health.IsDead));
            bridge.SetDodging(Time.time < dodgeUntil);
        }

        private void OnAction(TaotiePlayerAction action)
        {
            if (action == TaotiePlayerAction.Melee) bridge.ReportMelee();
            else if (action == TaotiePlayerAction.Ranged) bridge.ReportRanged();
            else if (action == TaotiePlayerAction.Jump) bridge.ReportJump();
            else if (action == TaotiePlayerAction.Dodge)
            {
                dodgeUntil = Time.time + controller.dashDuration;
                bridge.SetDodging(true);
            }
        }

        private void OnDamage(float amount)
        {
            if (health) health.TakeDamage(amount);
            else controller.TakeDamageFromKunPeng(amount);
            bridge.SetAlive(!controller.IsDead && (!health || !health.IsDead));
        }
    }
}
