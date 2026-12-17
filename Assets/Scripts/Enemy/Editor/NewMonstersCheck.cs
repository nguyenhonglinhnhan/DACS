using System;
using System.Collections;
using FrostGame.Enemies;
using UnityEditor;
using UnityEngine;

public static class NewMonstersCheck
{
    public static IEnumerator Run()
    {
        var ground = new GameObject("QA Ground");
        ground.layer = LayerMask.NameToLayer("Ground");
        ground.transform.position = new Vector3(1000, -.5f, 0);
        ground.AddComponent<BoxCollider2D>().size = new Vector2(40, 1);
        foreach (string path in new[] { "Assets/Enemies/FrostWolf/FrostWolf.prefab", "Assets/AbyssHound/AbyssHound.prefab" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new InvalidOperationException(path);
            var target = new GameObject("QA Target");
            target.layer = LayerMask.NameToLayer("Player");
            target.transform.position = new Vector3(1007, .02f, 0);
            var col = target.AddComponent<BoxCollider2D>(); col.size = new Vector2(.6f, 1.5f); col.offset = new Vector2(0, .75f);
            var dummy = target.AddComponent<NewMonsterTestTarget>();
            var actor = UnityEngine.Object.Instantiate(prefab, new Vector3(1000, .02f, 0), Quaternion.identity);
            var wolf = actor.GetComponent<FrostWolfAI>();
            if (wolf) wolf.explicitTarget = target.transform;
            if (wolf)
            {
                var fx = actor.GetComponent<FrostWolfController>().GetComponent<FrostWolfVFX>();
                var pool = GameObject.Find(actor.name + "_VFXPool");
                if (!pool) throw new InvalidOperationException("Frost VFX pool missing.");
                int handle = fx.Play(FrostFX.Warning, target.transform.position);
                var active = pool.GetComponentsInChildren<SpriteRenderer>();
                if (handle == 0 || active.Length != 1 || active[0].sortingOrder <= 0)
                    throw new InvalidOperationException("Frost warning is not visible above ground.");
                fx.Stop(handle);
                if (pool.GetComponentsInChildren<SpriteRenderer>().Length != 0)
                    throw new InvalidOperationException("Frost warning did not stop.");
            }
            var hound = actor.GetComponent<AbyssHoundDetection>();
            if (hound) hound.target = target.transform;
            float until = Time.time + 12;
            while (dummy.Hits == 0 && Time.time < until) yield return null;
            if (dummy.Hits == 0) throw new InvalidOperationException(path + " did not attack.");
            var bar = actor.GetComponentInChildren<BossUI.SharedWorldHealthBar>();
            var houndBar = actor.GetComponentInChildren<EnemyHealthBar>(true);
            if (wolf && !houndBar) throw new InvalidOperationException(path + " missing health UI.");
            if (!wolf && !houndBar) throw new InvalidOperationException(path + " missing hound health UI.");
            if (wolf) actor.GetComponent<FrostWolfController>().ReceiveDamage(new DamagePacket(30, 0, ElementType.None, target.transform.position, target));
            else actor.GetComponent<AbyssHoundHealth>().TakeHit(new HoundHit(30, target.transform.position));
            yield return null;
            if (wolf)
            {
                var mask = houndBar.transform.Find("HealthMask") as RectTransform;
                if (!mask || mask.sizeDelta.x >= 828f) throw new InvalidOperationException(path + " health UI did not update.");
            }
            if (!wolf)
            {
                var mask = houndBar.transform.Find("HealthMask") as RectTransform;
                if (!mask || mask.sizeDelta.x >= 785f) throw new InvalidOperationException("Hound health UI did not update.");
                var fx = actor.GetComponent<AbyssHoundVFX>();
                foreach (HoundVfx kind in System.Enum.GetValues(typeof(HoundVfx)))
                {
                    var effect = fx.Play(kind, -1, Vector3.zero, true);
                    if (!effect) throw new InvalidOperationException("Missing hound VFX: " + kind);
                }
                actor.SetActive(false);
                yield return null;
                if (GameObject.Find("EnrageAura")) throw new InvalidOperationException("Hound aura survived disable.");
            }
            UnityEngine.Object.Destroy(actor); UnityEngine.Object.Destroy(target);
            yield return null;
        }
        UnityEngine.Object.Destroy(ground);
    }
}
