using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace JadeSerpentGame.Editor
{
    internal static class JadeSerpentPursuitCheck
    {
        public static IEnumerator Run()
        {
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var ai = UnityEngine.Object.FindFirstObjectByType<JadeSerpentAI>();
            if (!player || !ai) throw new InvalidOperationException("Missing Player or ThanhXa.");
            var rig = ai.GetComponent<JadeSerpentRig>();
            var movement = ai.GetComponent<JadeSerpentMovement>();
            var body = ai.GetComponent<Rigidbody2D>();
            var hurtbox = ((TaotieBoss.ITaotieTarget)player).Hurtbox;
            player.rb.constraints = RigidbodyConstraints2D.FreezeAll;
            var hp = player.GetComponent<PlayerHealth>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            if (hp)
            {
                hp.maxHP = 10000;
                typeof(PlayerHealth).GetField("currentHP", flags).SetValue(hp, 10000f);
            }
            typeof(PlayerController).GetField("currentHealth", flags).SetValue(player, 10000);
            float until = Time.time + 3f;
            float sample = 0;
            while (Time.time < until)
            {
                if (Time.time >= sample)
                {
                    Debug.Log($"TX INITIAL state={ai.State} engaged={ai.Engaged} x={body.position.x:F3} distance={rig.HorizontalDistance(hurtbox):F3} grounded={movement.Grounded} velocity={body.linearVelocity} response={ai.CurrentResponse}");
                    sample = Time.time + .5f;
                }
                yield return null;
            }
            bool left = false, right = false;
            foreach (int dir in new[] { -1, 1 })
            {
                float start = body.position.x;
                player.rb.position += Vector2.right * (start + dir * 6.8f - hurtbox.bounds.center.x);
                Physics2D.SyncTransforms();
                until = Time.time + 4f;
                sample = 0;
                while (Time.time < until)
                {
                    if (Time.time >= sample)
                    {
                        Debug.Log($"TX CHASE dir={dir} state={ai.State} engaged={ai.Engaged} x={body.position.x:F3} distance={rig.HorizontalDistance(hurtbox):F3} grounded={movement.Grounded} canAdvance={movement.CanAdvance(hurtbox, dir, .048f)} response={ai.CurrentResponse}");
                        sample = Time.time + .5f;
                    }
                    yield return null;
                }
                float travel = (body.position.x - start) * dir;
                Debug.Log($"TX RESULT dir={dir} travel={travel:F3}");
                if (dir < 0) left = travel > .15f;
                else right = travel > .15f;
            }
            if (!left || !right) throw new InvalidOperationException($"Thanh Xa pursuit failed. left={left}, right={right}");
        }
    }
}
