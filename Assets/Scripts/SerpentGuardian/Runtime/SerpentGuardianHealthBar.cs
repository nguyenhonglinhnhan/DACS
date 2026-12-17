using UnityEngine;
using UnityEngine.UI;

// Attach to the common HP bar parent. Assign the two Image layers in Inspector.
public sealed class SerpentGuardianHealthBar : MonoBehaviour
{
    [SerializeField] private Image fill;
    [SerializeField] private Image damage;
    [SerializeField] private Image gem;
    [SerializeField, Min(0f)] private float damageDelay = 0.25f;
    [SerializeField, Min(0.01f)] private float damageDrainPerSecond = 0.7f;
    [SerializeField] private bool hideOnDeath = true;
    private const float MinX = 161f / 1282f;
    private const float MaxX = 1167f / 1282f;
    private float target = 1f, trail = 1f, wait;

    private void Awake()
    {
        Configure(fill); Configure(damage); Render();
    }
    private static void Configure(Image image)
    {
        if (!image) return;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.preserveAspect = false;
        image.useSpriteMesh = false;
        image.raycastTarget = false;
    }
    public void SetHealth(float current, float maximum)
    {
        float next = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
        if (next < target) { trail = Mathf.Max(trail, target); wait = damageDelay; }
        else if (next > target) { trail = next; wait = 0f; }
        target = next;
        Render();
        if (target > 0f && !gameObject.activeSelf) gameObject.SetActive(true);
    }
    public void ResetHealth(float current, float maximum)
    {
        target = trail = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
        wait = 0f; Render(); gameObject.SetActive(true);
    }
    private void Update()
    {
        if (wait > 0f) wait = Mathf.Max(0f, wait - Time.deltaTime);
        else trail = Mathf.MoveTowards(trail, target, damageDrainPerSecond * Time.deltaTime);
        Render();
        if (hideOnDeath && target <= 0f && trail <= 0f) gameObject.SetActive(false);
    }
    private static float Map(float value) => value <= 0f ? 0f : Mathf.Lerp(MinX, MaxX, value);
    private void Render()
    {
        if (fill) fill.fillAmount = Map(target);
        if (damage) damage.fillAmount = Map(trail);
        if (gem) gem.color = Color.Lerp(new Color(0.38f, 0.48f, 0.43f, 1f), Color.white, target);
    }
}
