using System.Collections.Generic;
using UnityEngine;

// Optional adapter: call Attack from the Player's own animation event/input action.
public class DengshePlayerAttack : MonoBehaviour
{
    public Transform hitOrigin;
    public Vector2 hitSize = new Vector2(2,2);
    public LayerMask bossMask;
    public float damage = 50;
    public int reaction = 11;
    [ContextMenu("Test/Attack")]
    public void Attack()
    {
        if (!Application.isPlaying) return;
        var seen = new HashSet<DengsheAnimatorBridge>();
        foreach(var c in Physics2D.OverlapBoxAll(hitOrigin ? hitOrigin.position : transform.position, hitSize, 0, bossMask))
        {
            var boss = c.GetComponentInParent<DengsheAnimatorBridge>();
            if (boss && seen.Add(boss)) boss.ReceiveDamage(damage,reaction);
        }
    }
}
