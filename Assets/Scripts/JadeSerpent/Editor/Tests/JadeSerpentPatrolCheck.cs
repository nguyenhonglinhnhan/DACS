using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace JadeSerpentGame.Editor
{
    internal static class JadeSerpentPatrolCheck
    {
        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Debug.Log("Thanh Xà PATROL OK | " + message);
        }

        public static IEnumerator RunTestScene()
        {
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var ai = UnityEngine.Object.FindFirstObjectByType<JadeSerpentAI>();
            Expect(player && ai, "TestScene có Player và Thanh Xà");
            var rig = ai.GetComponent<JadeSerpentRig>();
            var body = ai.GetComponent<Rigidbody2D>();
            var target = ((TaotieBoss.ITaotieTarget)player).Hurtbox;
            float origin = body.position.x;
            float initialY = body.position.y;
            player.rb.constraints = RigidbodyConstraints2D.FreezeAll;
            player.rb.position += Vector2.right * (origin + rig.config.detectRange + rig.config.patrolRange + 5f - target.bounds.center.x);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var health = player.GetComponent<PlayerHealth>();
            if (health)
            {
                health.maxHP = 10000;
                typeof(PlayerHealth).GetField("currentHP", flags).SetValue(health, 10000f);
            }
            typeof(PlayerController).GetField("currentHealth", flags).SetValue(player, 10000);
            Physics2D.SyncTransforms();

            float min = origin, max = origin;
            bool movedLeft = false, movedRight = false, animated = false;
            float until = Time.time + 9.4f;
            while (Time.time < until)
            {
                min = Mathf.Min(min, body.position.x);
                max = Mathf.Max(max, body.position.x);
                movedLeft |= body.linearVelocityX < -.5f;
                movedRight |= body.linearVelocityX > .5f;
                animated |= ai.State == JadeSerpentState.Patrol &&
                    rig.animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Crawl");
                if (ai.Engaged) throw new InvalidOperationException("Phát hiện Player ngoài tầm trong lúc tuần tra.");
                yield return null;
            }
            Expect(movedLeft && movedRight && animated, "Tuần tra hai hướng và phát hoạt ảnh Crawl khi Player ở xa");
            Expect(min >= origin - rig.config.patrolRange - .06f && max <= origin + rig.config.patrolRange + .06f &&
                   max - min > rig.config.patrolRange * 1.8f, $"Đảo chiều trong phạm vi {min:F2} đến {max:F2}");
            Expect(Mathf.Abs(body.position.y - initialY) < .08f, "Giữ Thanh Xà trên mặt sàn TestScene");

            float chaseStart = body.position.x;
            player.rb.position += Vector2.right * (chaseStart + 4f - target.bounds.center.x);
            Physics2D.SyncTransforms();
            bool detected = false, attacked = false;
            until = Time.time + 3.6f;
            while (Time.time < until)
            {
                detected |= ai.Engaged;
                attacked |= ai.State == JadeSerpentState.Bite || ai.State == JadeSerpentState.PoisonSkill;
                yield return null;
            }
            Expect(detected && attacked && body.position.x - chaseStart > .3f,
                "Chuyển từ tuần tra sang áp sát và tấn công khi Player vào tầm");
        }

        public static IEnumerator RunObstacles()
        {
            var ground = new GameObject("PatrolGround");
            ground.layer = LayerMask.NameToLayer("Ground");
            ground.transform.position = new Vector3(0f, -.5f, 0f);
            ground.AddComponent<BoxCollider2D>().size = new Vector2(12f, 1f);
            var wall = new GameObject("PatrolWall");
            wall.layer = ground.layer;
            wall.transform.position = new Vector3(-2.5f, 1f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(.25f, 2f);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(JadeSerpentCombatBuilder.Actor);
            var actor = UnityEngine.Object.Instantiate(source, new Vector3(0f, .025f, 0f), Quaternion.identity);
            var rig = actor.GetComponent<JadeSerpentRig>();
            var config = UnityEngine.Object.Instantiate(rig.config);
            config.patrolRange = 20f;
            rig.config = config;
            try
            {
                var ai = actor.GetComponent<JadeSerpentAI>();
                var body = actor.GetComponent<Rigidbody2D>();
                bool reversedAtWall = false, reversedAtEdge = false, returnedLeft = false;
                float min = 0f, max = 0f;
                float until = Time.time + 9.5f;
                while (Time.time < until)
                {
                    min = Mathf.Min(min, body.position.x);
                    max = Mathf.Max(max, body.position.x);
                    reversedAtWall |= min < -1f && body.linearVelocityX > .5f;
                    reversedAtEdge |= max > 4.4f && body.linearVelocityX < -.5f;
                    returnedLeft |= reversedAtEdge && body.position.x < max - .4f;
                    if (rig.body.bounds.min.y < -.1f || rig.body.bounds.max.x > 6.02f || rig.body.bounds.min.x < -2.4f)
                        throw new InvalidOperationException("Thanh Xà vượt tường hoặc rơi khỏi sàn.");
                    yield return null;
                }
                Expect(reversedAtWall, "Đảo chiều khi gặp tường trong lúc chưa có Player");
                Expect(reversedAtEdge && returnedLeft, "Đảo chiều trước mép vực và tiếp tục tuần tra");
                Expect(ai.State == JadeSerpentState.Patrol && !ai.Engaged, "Tiếp tục tuần tra khi scene không có Player");
            }
            finally { UnityEngine.Object.Destroy(config); }
        }
    }
}
