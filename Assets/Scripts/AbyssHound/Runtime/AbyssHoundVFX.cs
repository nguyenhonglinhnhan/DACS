using System.Collections.Generic;
using UnityEngine;

public sealed class AbyssHoundVFX : MonoBehaviour
{
    public AbyssHoundVfxLibrary library;
    public float effectScale = 1;
    public int orderOffset = 2;
    private GameObject aura, trail;
    private SpriteRenderer owner;
    private readonly List<GameObject> effects = new List<GameObject>();

    private void Awake() => owner = GetComponent<SpriteRenderer>();

    public GameObject Play(HoundVfx kind, int facing, Vector3 offset, bool follow = false)
    {
        var entry = library ? library.Find(kind) : null;
        if (entry == null || entry.frames == null || entry.frames.Length == 0 || !owner) return null;
        effects.RemoveAll(effect => !effect);
        if (kind == HoundVfx.EnrageAura) StopAura();
        if (kind == HoundVfx.BloodRushTrail) StopTrail();
        var go = new GameObject(kind.ToString());
        go.transform.position = transform.position + offset;
        go.transform.localScale = Vector3.one * effectScale;
        // The trail has a pivot on its right edge. Mirror the transform to mirror that pivot too.
        if (kind == HoundVfx.BloodRushTrail && facing < 0)
        {
            go.transform.localScale = new Vector3(-effectScale, effectScale, effectScale);
            facing = 1;
        }
        go.AddComponent<AbyssHoundVfxPlayer>().Init(entry, facing, follow ? transform : null,
            offset, owner.sortingLayerName, owner.sortingOrder + orderOffset);
        effects.Add(go);
        if (kind == HoundVfx.EnrageAura) aura = go;
        if (kind == HoundVfx.BloodRushTrail) trail = go;
        return go;
    }

    public void StopAura() { if (aura) Destroy(aura); aura = null; }
    public void StopTrail() { if (trail) Destroy(trail); trail = null; }

    private void OnDisable()
    {
        foreach (var effect in effects) if (effect) Destroy(effect);
        effects.Clear();
        aura = trail = null;
    }
}
