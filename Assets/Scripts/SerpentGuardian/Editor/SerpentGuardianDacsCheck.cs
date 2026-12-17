using System;
using System.Collections;
using SG;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class SerpentGuardianDacsCheck
{
    public static IEnumerator RunStandalone()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/SerpentGuardian/Generated/SerpentGuardian.prefab");
        if (!prefab) throw new InvalidOperationException("Serpent Guardian prefab is missing.");
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
            "Assets/Animations/SerpentGuardian/SerpentGuardian.controller");
        if (!controller || controller.layers[0].stateMachine.states.Length != 16)
            throw new InvalidOperationException("Serpent Guardian Animator is incomplete.");

        var ground = new GameObject("Ground");
        ground.layer = LayerMask.NameToLayer("Ground");
        ground.transform.position = new Vector3(0f, -.5f, 0f);
        ground.AddComponent<BoxCollider2D>().size = new Vector2(24f, 1f);
        var actor = UnityEngine.Object.Instantiate(prefab, new Vector3(0f, .015f, 0f), Quaternion.identity);
        var ai = actor.GetComponent<SerpentGuardianAI>();
        ai.learn = false;
        float start = actor.transform.position.x;
        float until = Time.time + 2.8f;
        while (Time.time < until) yield return null;
        if (Mathf.Abs(actor.transform.position.x - start) < .5f || ai.State != ActionId.Move)
            throw new InvalidOperationException("Serpent Guardian did not patrol without a Player.");
        Debug.Log("SG QA OK | Patrol without Player");

        var playerObject = new GameObject("SG QA Player");
        playerObject.transform.position = new Vector3(actor.transform.position.x + 7f, .015f, 0f);
        var bridge = playerObject.AddComponent<SGPlayerBridge>();
        float beforeChase = actor.transform.position.x;
        until = Time.time + 1.5f;
        while (Time.time < until) yield return null;
        if (actor.transform.position.x < beforeChase + .3f)
            throw new InvalidOperationException("Serpent Guardian did not chase Player.");
        Debug.Log("SG QA OK | Chase Player");

        playerObject.transform.position = new Vector3(actor.transform.position.x + 1.8f, .015f, 0f);
        until = Time.time + 4.5f;
        while (bridge.DemoHealth >= 200f && Time.time < until) yield return null;
        if (bridge.DemoHealth >= 200f)
            throw new InvalidOperationException("Serpent Guardian did not damage Player.");
        Debug.Log("SG QA OK | Attack damages Player");

        float hp = ai.Health;
        var result = ai.ReceiveHit(new CombatHit(25f, playerObject.transform.position, 5f, true));
        if (result != HitResult.Hit || ai.Health >= hp)
            throw new InvalidOperationException("Serpent Guardian did not receive damage.");
        if (!ai.healthBar) throw new InvalidOperationException("Serpent Guardian HP bar is missing.");
        Debug.Log("SG QA OK | Receives damage and has HP bar");
        ai.ReceiveHit(new CombatHit(999999f, playerObject.transform.position, 5f, true));
        if (!ai.Dead || ai.Health != 0f)
            throw new InvalidOperationException("Serpent Guardian death is not working.");
        Debug.Log("SG QA OK | Death");
    }

    public static IEnumerator RunInTestScene()
    {
        var ai = UnityEngine.Object.FindFirstObjectByType<SerpentGuardianAI>();
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        if (!ai || !player || !player.GetComponent<SGPlayerBridge>() ||
            !player.GetComponent<SGDacsPlayerAdapter>())
            throw new InvalidOperationException("Serpent Guardian or Player bridge is missing in TestScene.");
        if (ai.GetComponent<Animator>().runtimeAnimatorController == null || !ai.healthBar)
            throw new InvalidOperationException("Serpent Guardian animation or health bar is not linked.");
        if ((ai.groundMask.value & (1 << LayerMask.NameToLayer("Ground"))) == 0)
            throw new InvalidOperationException("Serpent Guardian ground mask is not linked.");
        yield return null;
        Debug.Log("SG QA OK | Prefab and Player bridge linked in TestScene");
    }
}
