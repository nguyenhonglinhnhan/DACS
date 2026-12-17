using System;
using System.Collections;
using UnityEditor;
using UnityEngine;

public static class KunPengCheck
{
    private static bool GroundHitboxTouches(PlayerController player, Collider2D expected)
    {
        Physics2D.SyncTransforms();
        foreach (var hit in Physics2D.OverlapBoxAll(player.hitBox.bounds.center,
                     player.hitBox.bounds.size, 0f, player.enemyLayer))
            if (hit == expected) return true;
        return false;
    }

    public static IEnumerator Run()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/KunPeng/Prefabs/KunPeng.prefab");
        if (!prefab) throw new InvalidOperationException("KunPeng prefab missing.");
        var ground = new GameObject("KunPeng QA Ground");
        ground.layer = LayerMask.NameToLayer("Ground");
        ground.transform.position = new Vector3(1000f, -.5f, 0f);
        ground.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f);
        var player = new GameObject("KunPeng QA Player");
        player.SetActive(false);
        player.tag = "Player";
        player.layer = LayerMask.NameToLayer("Player");
        player.transform.position = new Vector3(994f, 1.25f, 0f);
        var playerBody = player.AddComponent<Rigidbody2D>();
        playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
        var playerCollider = player.AddComponent<BoxCollider2D>();
        playerCollider.size = new Vector2(.5f, .95f);
        playerCollider.offset = new Vector2(0f, -.77322185f);
        var playerSprite = player.AddComponent<SpriteRenderer>();
        var playerAnimator = player.AddComponent<Animator>();
        playerAnimator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            AssetDatabase.GUIDToAssetPath("1cae1f606b127e34691a1c948761d6b4"));
        var hitboxObject = new GameObject("HitBox");
        hitboxObject.layer = player.layer;
        hitboxObject.transform.SetParent(player.transform, false);
        hitboxObject.transform.localPosition = new Vector3(.62f, -.34f, 0f);
        var hitbox = hitboxObject.AddComponent<BoxCollider2D>();
        hitbox.isTrigger = true;
        hitbox.size = Vector2.one;
        var groundCheck = new GameObject("GroundCheck").transform;
        groundCheck.SetParent(player.transform, false);
        groundCheck.localPosition = Vector3.down * 1.25f;
        var playerController = player.AddComponent<PlayerController>();
        playerController.hitBox = hitbox;
        playerController.groundCheck = groundCheck;
        playerController.groundLayer = LayerMask.GetMask("Ground");
        playerController.enemyLayer = 1 << LayerMask.NameToLayer("Enemy");
        player.SetActive(true);
        var actor = UnityEngine.Object.Instantiate(prefab, new Vector3(1000f, 2.44f, 0f), Quaternion.identity);
        var ai = actor.GetComponent<KunPengAI>();
        var body = actor.GetComponent<Rigidbody2D>();
        var bodyCollider = actor.GetComponent<Collider2D>();
        var health = actor.GetComponent<KunPengHealth>();
        try
        {
            Physics2D.SyncTransforms();
            float until = Time.time + 7f;
            while ((!ai.IsAlerted || !GroundHitboxTouches(playerController, bodyCollider)) && Time.time < until) yield return null;
            if (!ai.IsAlerted || !GroundHitboxTouches(playerController, bodyCollider))
                throw new InvalidOperationException($"Player ground attack box did not overlap KunPeng. Alert={ai.IsAlerted}, body={bodyCollider.bounds}, hitbox={hitbox.bounds}, root={body.position}");

            int hpBefore = health.CurrentHealth;
            typeof(PlayerController).GetMethod("StartAttack", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(playerController, null);
            until = Time.time + 1.2f;
            while (health.CurrentHealth >= hpBefore && Time.time < until) yield return null;
            if (health.CurrentHealth >= hpBefore)
                throw new InvalidOperationException($"Player ground attack did not damage KunPeng. HP={health.CurrentHealth}, body={bodyCollider.bounds}, hitbox={hitbox.bounds}, overlaps={GroundHitboxTouches(playerController, bodyCollider)}");

            player.transform.position = new Vector3(1030f, 0f, 0f);
            until = Time.time + 3f;
            while ((ai.IsAlerted || body.position.y > .15f) && Time.time < until) yield return null;
            if (ai.IsAlerted || body.position.y > .15f)
                throw new InvalidOperationException($"KunPeng did not complete landing after losing the player. Alert={ai.IsAlerted}, position={body.position}, velocity={body.linearVelocity}");

            body.position = new Vector2(1020f, body.position.y);
            player.transform.position = new Vector3(1023f, 0f, 0f);
            Physics2D.SyncTransforms();
            until = Time.time + 1f;
            while (!ai.IsAlerted && Time.time < until) yield return null;
            if (!ai.IsAlerted)
                throw new InvalidOperationException("KunPeng did not reacquire the player near its current position.");
        }
        finally
        {
            UnityEngine.Object.Destroy(actor);
            UnityEngine.Object.Destroy(player);
            UnityEngine.Object.Destroy(ground);
        }
    }
}
