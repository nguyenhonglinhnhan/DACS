using System.Collections;
using UnityEngine;

/// <summary>Phát chuỗi sprite VFX theo coroutine-free frame timing, không cần Animator riêng.</summary>
public sealed class KunPengSpriteSequence : MonoBehaviour
{
    [SerializeField] private Sprite[] frames = new Sprite[0];
    [SerializeField, Min(1f)] private float framesPerSecond = 16f;
    [SerializeField] private bool loop;

    private SpriteRenderer spriteRenderer;
    private int frameIndex;
    private Coroutine playback;

    public void Configure(Sprite[] sprites, float fps, bool shouldLoop)
    {
        frames = sprites ?? new Sprite[0];
        framesPerSecond = Mathf.Max(1f, fps);
        loop = shouldLoop;
        frameIndex = 0;
        if (playback != null) StopCoroutine(playback);
        if (spriteRenderer && frames.Length > 0) spriteRenderer.sprite = frames[0];
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer && frames.Length > 0) spriteRenderer.sprite = frames[0];
        if (frames.Length > 1) playback = StartCoroutine(PlayFrames());
    }

    private IEnumerator PlayFrames()
    {
        float frameDuration = 1f / Mathf.Max(1f, framesPerSecond);
        while (frames.Length > 1 && spriteRenderer)
        {
            yield return new WaitForSeconds(frameDuration);
            frameIndex++;
            if (frameIndex >= frames.Length)
            {
                if (loop) frameIndex = 0;
                else yield break;
            }
            spriteRenderer.sprite = frames[frameIndex];
        }
    }
}
