using UnityEngine;

public sealed class AbyssHoundVfxPlayer : MonoBehaviour
{
    private SpriteRenderer sr;
    private AbyssHoundVfxLibrary.Entry entry;
    private float elapsed;
    private Transform follow;
    private bool follows;
    private Vector3 offset;

    public void Init(AbyssHoundVfxLibrary.Entry e, int facing, Transform target,
        Vector3 localOffset, string sortingLayer, int order)
    {
        entry = e;
        follow = target;
        follows = target != null;
        offset = localOffset;
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = order;
        sr.flipX = facing < 0;
        sr.sprite = e.frames[0];
    }

    private void Update()
    {
        if (entry == null || (follows && !follow)) { Destroy(gameObject); return; }
        elapsed += Time.deltaTime;
        int index = Mathf.FloorToInt(elapsed * Mathf.Max(1, entry.fps));
        if (!entry.loop && index >= entry.frames.Length) { Destroy(gameObject); return; }
        sr.sprite = entry.frames[index % entry.frames.Length];
    }

    private void LateUpdate() { if (follow) transform.position = follow.position + offset; }
}
