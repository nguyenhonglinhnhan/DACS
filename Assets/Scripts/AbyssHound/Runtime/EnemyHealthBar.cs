using UnityEngine;
using UnityEngine.UI;

// Attach to a World Space Canvas. Assign the six PNG sprites in the Inspector.
// The artwork's transparent padding stays aligned; RectMask2D clips only the HP slot.
[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class EnemyHealthBar : MonoBehaviour
{
    [Header("Sprites (Single, Full Rect)")]
    [SerializeField] private Sprite frame;
    [SerializeField] private Sprite background;
    [SerializeField] private Sprite fillRed;
    [SerializeField] private Sprite fillLow;
    [SerializeField] private Sprite damageTrail;
    [SerializeField] private Sprite gem;

    [Header("Behaviour")]
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.3f;
    [SerializeField, Min(0f)] private float trailDelay = 0.25f;
    [SerializeField, Min(0.01f)] private float trailSpeed = 1.2f;
    [SerializeField] private bool startHidden = true;
    [SerializeField] private bool hideOnDeath = true;
    [SerializeField] private Transform followTarget;
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, 1.2f, 0f);

    private static readonly Vector2 CanvasSize = new Vector2(1024f, 256f);
    [Header("Layout in pixels")]
    [SerializeField] private Vector2 slotOrigin = new Vector2(136f, 79f);
    [SerializeField] private Vector2 slotSize = new Vector2(785f, 52f);
    [SerializeField] private Vector2 gemSize = new Vector2(56.41f, 56.41f);
    [SerializeField] private Vector2 gemCenterOffset = new Vector2(14f, 42f);
    private RectTransform root, hpMask, trailMask;
    private Image hpImage;
    private CanvasGroup group;
    private float hp = 1f, trailing = 1f, delayUntil;
    private float visibleUntil;
    private bool engaged;
    private bool built;

    private void Awake()
    {
        if (Build()) { engaged = !startHidden; group.alpha = engaged ? 1f : 0f; }
    }

    private bool Build()
    {
        if (built) return true;
        if (!frame || !background || !fillRed || !fillLow || !damageTrail || !gem)
        {
            Debug.LogError("EnemyHealthBar: assign all six sprites.", this);
            return false;
        }
        root = GetComponent<RectTransform>();
        if (!root) return false;
        GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        root.sizeDelta = CanvasSize;
        root.pivot = new Vector2(0.5f, 0.5f);
        group = GetComponent<CanvasGroup>();
        if (!group) group = gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;

        MakeImage("Background", root, background, CanvasSize, Vector2.zero);
        trailMask = MakeMask("DamageTrailMask");
        MakeImage("DamageTrail", trailMask, damageTrail, CanvasSize, -slotOrigin);
        hpMask = MakeMask("HealthMask");
        hpImage = MakeImage("HealthFill", hpMask, fillRed, CanvasSize, -slotOrigin);
        MakeImage("Frame", root, frame, CanvasSize, Vector2.zero);
        Vector2 gemCenter = CanvasSize * 0.5f + gemCenterOffset;
        MakeImage("Gem", root, gem, gemSize, gemCenter - gemSize * 0.5f);
        built = true;
        Refresh();
        return true;
    }

    private static Image MakeImage(string name, RectTransform parent, Sprite sprite,
                                   Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        img.raycastTarget = false;
        img.maskable = true;
        return img;
    }

    private RectTransform MakeMask(string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(RectMask2D));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(root, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = slotOrigin;
        rect.sizeDelta = slotSize;
        return rect;
    }

    private void ApplyMask(RectTransform mask, float ratio)
    {
        ratio = Mathf.Clamp01(ratio);
        mask.sizeDelta = new Vector2(slotSize.x * ratio, slotSize.y);
        mask.gameObject.SetActive(ratio > 0.0001f);
    }

    private void Refresh()
    {
        hpImage.sprite = hp <= lowThreshold ? fillLow : fillRed;
        ApplyMask(hpMask, hp);
        ApplyMask(trailMask, trailing);
    }

    // Call whenever the enemy receives damage or healing.
    public void SetHealth(float current, float maximum)
    {
        if (!Build()) return;
        float next = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
        if (next < hp)
        {
            trailing = Mathf.Max(trailing, hp);
            delayUntil = Time.time + trailDelay;
            visibleUntil = Time.time + 2f;
        }
        else if (next > hp)
        {
            trailing = next;
            visibleUntil = Time.time + 2f;
        }
        hp = next;
        Refresh();
    }

    // Call on spawn or when reusing an enemy from an object pool.
    public void ResetHealth(float current, float maximum)
    {
        if (!Build()) return;
        hp = trailing = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
        delayUntil = 0f;
        visibleUntil = 0f;
        engaged = false;
        Refresh();
        engaged = !startHidden;
        group.alpha = engaged ? 1f : 0f;
    }

    public void SetVisible(bool visible)
    {
        engaged = visible;
    }

    private void Update()
    {
        if (!built) return;
        if (trailing > hp && Time.time >= delayUntil)
        {
            trailing = Mathf.MoveTowards(trailing, hp, trailSpeed * Time.deltaTime);
            ApplyMask(trailMask, trailing);
        }
        bool show = hp <= 0f && hideOnDeath ? trailing > 0.0001f : engaged || Time.time < visibleUntil;
        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.deltaTime / .15f);
    }

    private void LateUpdate()
    {
        if (followTarget) transform.position = followTarget.position + worldOffset;
    }
}
