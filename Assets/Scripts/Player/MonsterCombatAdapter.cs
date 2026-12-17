using FrostGame.Enemies;
using TaotieBoss;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent, RequireComponent(typeof(PlayerController))]
public sealed class MonsterCombatAdapter : MonoBehaviour, IDamageable, IHoundDamageable
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AttachToPlayers();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AttachToPlayers();
    private static void AttachToPlayers()
    {
        foreach (var player in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            if (!player.GetComponent<MonsterCombatAdapter>()) player.gameObject.AddComponent<MonsterCombatAdapter>();
    }
    private PlayerController controller;
    private PlayerBehaviorTracker tracker;
    private ITaotieTarget Target => controller;
    public bool IsAlive => controller && Target.IsAlive;
    public Transform DamageTransform => transform;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        tracker = GetComponent<PlayerBehaviorTracker>();
        if (!tracker) tracker = gameObject.AddComponent<PlayerBehaviorTracker>();
        if (!PlayerBehaviorProfile.Instance)
            new GameObject("Abyss Hound Behavior Profile").AddComponent<PlayerBehaviorProfile>();
    }

    private void OnEnable() => controller.CombatAction += OnAction;
    private void OnDisable() { if (controller) controller.CombatAction -= OnAction; }

    private void OnAction(TaotiePlayerAction action)
    {
        var profile = PlayerBehaviorProfile.Instance;
        switch (action)
        {
            case TaotiePlayerAction.Melee: tracker.RecordMelee(); if (profile) profile.Record(PlayerAction.Melee); break;
            case TaotiePlayerAction.Ranged: tracker.RecordRanged(); if (profile) profile.Record(PlayerAction.Ranged); break;
            case TaotiePlayerAction.Jump: tracker.RecordJump(); if (profile) profile.Record(PlayerAction.Jump); break;
            case TaotiePlayerAction.Dodge: tracker.RecordDodge(); if (profile) profile.Record(PlayerAction.Dodge); break;
        }
    }

    public bool ReceiveDamage(DamagePacket hit)
    {
        if (!IsAlive) return false;
        float amount = CombatQuery.Calculate(hit, 0, 0);
        float direction = CombatQuery.Away(hit.Origin, transform.position);
        bool accepted = Target.ReceiveTaotieHit(Mathf.CeilToInt(amount), Vector2.right * direction * hit.Knockback);
        if (accepted && IsAlive && (hit.Slow > 0 || hit.StunSeconds > 0))
            controller.ApplyKunPengImpact(Vector2.zero, 1f - Mathf.Clamp01(hit.Slow), hit.SlowSeconds, hit.StunSeconds);
        return accepted;
    }

    public bool TakeHit(HoundHit hit)
    {
        if (!IsAlive) return false;
        float direction = CombatQuery.Away(hit.Origin, transform.position);
        bool accepted = Target.ReceiveTaotieHit(Mathf.CeilToInt(hit.Damage), Vector2.right * direction * hit.Knockback);
        if (accepted && IsAlive && hit.Stun > 0) controller.ApplyKunPengImpact(Vector2.zero, 1f, 0, hit.Stun);
        return accepted;
    }
}
