using UnityEngine;
using UnityEngine.UI;

namespace SharedBossHUD
{
    // Một Canvas/Prefab dùng chung. Không thay đổi Sprite khi Taotie Enrage.
    public sealed class BossHealthUI : MonoBehaviour
    {
        const float ArtW = 2172f, ArtH = 724f;
        [Header("Chọn boss đang giao chiến")]
        [SerializeField, Min(0)] float hitPrioritySeconds = 2.5f;
        [SerializeField, Min(0)] float switchDistance = .6f;
        PlayerController player;
        PlayerHealth playerHealth;
        BossHealthSource lastHit;
        float focusUntil, hpBeforeHit, nextPlayerSearch;
        bool freshHit, hadPlayer;

        [Header("Nguồn HP (thứ tự chỉ dùng khi bằng điểm)")]
        [SerializeField] BossHealthSource[] sources;
        [SerializeField] BossHealthSkin[] skins;
        [Header("Các lớp do Builder gán")]
        [SerializeField] CanvasGroup panel;
        [SerializeField] RectTransform hpMask, damageMask;
        [SerializeField] Image background, damageFill, hpFill, energyShape, energy, frame, icon, nameplate;
        [Header("Hiệu ứng (thời gian thực)")]
        [SerializeField, Min(0)] float hpSpeed = 3f, delaySeconds = .22f, delaySpeed = 1.3f;
        [SerializeField, Min(0)] float deathHold = .85f, deathFade = .25f;
        [SerializeField] bool animateEnergy = true;
        [SerializeField, Range(0, 1)] float energyOpacity = .32f;
        [SerializeField, Min(0)] float energyFrequency = .8f, energyTravel = 14f;
        BossHealthSource current;
        BossHealthSkin skin;
        float shown, trail, target, delayUntil, deadAt = -1;
        bool ready;

        // Builder gọi ở Edit Mode; Unity serialize toàn bộ tham chiếu vào prefab.
        public void Configure(BossHealthSkin[] allSkins, CanvasGroup group,
            RectTransform hp, RectTransform damage, Image bg, Image chip, Image fill,
            Image shape, Image glow, Image border, Image portrait, Image title)
        {
            skins = allSkins; panel = group; hpMask = hp; damageMask = damage;
            background = bg; damageFill = chip; hpFill = fill; energyShape = shape;
            energy = glow; frame = border; icon = portrait; nameplate = title;
        }
        void Awake()
        {
            ready = panel && hpMask && damageMask && background && damageFill && hpFill
                && energyShape && energy && frame && icon && nameplate;
            if (!ready)
            {
                Debug.LogError("BossHealthUI: missing layer references. Generate prefab again.", this);
                enabled = false; return;
            }
            panel.interactable = false; panel.blocksRaycasts = false;
            Hide();
        }
        void OnEnable() => ConnectPlayer();

        void ConnectPlayer()
        {
            // Tìm lại khi đổi Player, tránh quét toàn scene mỗi khung hình.
            nextPlayerSearch = Time.unscaledTime + .5f;
            player = FindFirstObjectByType<PlayerController>();
            if (!player) return;
            hadPlayer = true;
            playerHealth = player.GetComponent<PlayerHealth>();
            player.BossHitConfirmed += OnBossHit;
        }

        void OnDisable()
        {
            if (player) player.BossHitConfirmed -= OnBossHit;
            player = null;
            if (ready) Hide();
        }

        void OnBossHit(Transform victim, float before)
        {
            if (sources == null) return;
            foreach (var source in sources)
            {
                if (!source || source.transform != victim) continue;
                lastHit = source;
                hpBeforeHit = before;
                freshHit = true;
                focusUntil = Time.time + hitPrioritySeconds;
                return;
            }
        }

        // Gán danh sách source trong Inspector hoặc gọi từ quản lý Scene.
        public void SetSources(BossHealthSource[] list)
        {
            sources = list;
            if (ready) Hide();
        }
        public void Bind(BossHealthSource source) => SetSources(new[] { source });

        BossHealthSkin FindSkin(BossKind kind)
        {
            if (skins != null)
                foreach (var s in skins)
                    if (s != null && s.kind == kind && s.Valid) return s;
            return null;
        }
        static bool Read(BossHealthSource source, out BossHealthSnapshot data)
        {
            data = default;
            return source && source.isActiveAndEnabled && source.TryRead(out data) && data.Valid;
        }
        void Hide()
        {
            lastHit = null;
            freshHit = false;
            panel.alpha = 0; current = null; skin = null; deadAt = -1;
            panel.gameObject.SetActive(false); // Chỉ tắt Art, không tắt script trên Canvas.
        }
        void Open(BossHealthSource source, BossHealthSnapshot data, BossHealthSkin selected)
        {
            current = source; skin = selected; deadAt = -1;
            target = shown = trail = data.Ratio; delayUntil = 0;
            // Khi vừa đổi boss, vệt vàng bắt đầu từ HP trước đòn trúng của chính boss này.
            if (freshHit && source == lastHit)
            {
                trail = Mathf.Max(shown, Mathf.Clamp01(hpBeforeHit / data.Maximum));
                delayUntil = Time.unscaledTime + delaySeconds;
            }
            ApplySkin();
            panel.gameObject.SetActive(true); panel.alpha = 1;
            Paint(Time.unscaledTime);
        }

        // Đọc một lần cho mỗi nguồn, kể cả boss chưa được hiển thị.
        // Giữ mục tiêu hiện tại khi hai boss ở khoảng cách xấp xỉ nhau.
        void LateUpdate()
        {
            if (!ready) return;
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (!player && now >= nextPlayerSearch) ConnectPlayer();
            if ((hadPlayer && !player) || (player && player.IsDead) || (playerHealth && playerHealth.IsDead))
            {
                Hide();
                return;
            }

            BossHealthSource best = null;
            BossHealthSnapshot data = default;
            BossHealthSkin selected = null;
            float bestDistance = float.PositiveInfinity;
            bool currentDied = false;
            Vector2 origin = player ? (Vector2)player.transform.position : Vector2.zero;
            if (sources != null)
            {
                foreach (var source in sources)
                {
                    if (!Read(source, out var candidate)) continue;
                    if (candidate.IsDead)
                    {
                        if (source == current) currentDied = true;
                        continue;
                    }
                    if (!candidate.InEncounter) continue;
                    var style = FindSkin(candidate.Kind);
                    if (style == null) continue;

                    float distance = player ? Vector2.Distance(origin, source.transform.position) : 0f;
                    if (source == current) distance -= switchDistance;
                    if (source == lastHit && (freshHit || Time.time < focusUntil))
                        distance = float.NegativeInfinity;
                    if (distance >= bestDistance) continue;
                    best = source;
                    bestDistance = distance;
                    data = candidate;
                    selected = style;
                }
            }

            // Chạy hết hiệu ứng chết, trừ khi Player đã đánh trúng mục tiêu khác.
            if (currentDied && !(freshHit && best && best == lastHit) && ShowDeath(now, dt))
                return;
            if (!best)
            {
                if (skin != null || freshHit) Hide();
                return;
            }
            if (best != lastHit) lastHit = null;
            if (best != current || deadAt >= 0 || skin != selected)
            {
                Open(best, data, selected);
                freshHit = false;
                return;
            }
            freshHit = false;
            float next = data.Ratio;
            if (next < target - .00001f)
                delayUntil = now + delaySeconds;
            else if (next > target + .00001f)
            {
                // Hồi HP: hủy phần chip cũ, hai thanh không bao giờ đảo thứ tự.
                shown = trail = next;
                delayUntil = now;
            }
            target = next;
            shown = Mathf.MoveTowards(shown, target, Mathf.Max(.01f, hpSpeed) * dt);
            if (now >= delayUntil)
                trail = Mathf.MoveTowards(trail, shown, Mathf.Max(.01f, delaySpeed) * dt);
            trail = Mathf.Max(shown, trail);
            Paint(now);
        }

        bool ShowDeath(float now, float dt)
        {
            if (deadAt < 0)
            {
                deadAt = now; target = shown = 0; delayUntil = now;
            }
            trail = Mathf.MoveTowards(trail, 0, Mathf.Max(.01f, delaySpeed) * dt);
            Paint(now);
            float age = now - deadAt;
            panel.alpha = 1 - Mathf.Clamp01((age - deathHold) / Mathf.Max(.001f, deathFade));
            return age < deathHold + deathFade;
        }

        static void Place(RectTransform t, float x, float y, float w, float h)
        {
            t.anchorMin = t.anchorMax = new Vector2(0, 1);
            t.pivot = new Vector2(0, 1);
            t.anchoredPosition = new Vector2(x, -y);
            t.sizeDelta = new Vector2(w, h);
        }
        void ApplySkin()
        {
            background.sprite = skin.background; damageFill.sprite = skin.damageDelay;
            hpFill.sprite = skin.fill; energyShape.sprite = skin.fill; energy.sprite = skin.energy;
            frame.sprite = skin.frame; icon.sprite = skin.icon; nameplate.sprite = skin.nameplate;
            Rect r = skin.barRect;
            // Vùng clip nhỏ, ảnh con vẫn full-canvas và bù tọa độ.
            Place(hpMask, r.x, r.y, r.width, r.height);
            Place(damageMask, r.x, r.y, r.width, r.height);
            Place(hpFill.rectTransform, -r.x, -r.y, ArtW, ArtH);
            Place(damageFill.rectTransform, -r.x, -r.y, ArtW, ArtH);
            Place(energyShape.rectTransform, -r.x, -r.y, ArtW, ArtH);
            // Energy là con của EnergyShape nên dùng tọa độ local 0,0.
            Place(energy.rectTransform, 0, 0, ArtW, ArtH);
        }
        void Paint(float now)
        {
            Rect r = skin.barRect;
            // Không scale hình; chỉ thay chiều rộng cửa sổ RectMask2D.
            MaskWidth(hpMask, r, shown);
            MaskWidth(damageMask, r, trail);
            energy.gameObject.SetActive(animateEnergy && shown > 0);
            if (animateEnergy)
            {
                float wave = Mathf.Sin(now * 2 * Mathf.PI * energyFrequency);
                energy.rectTransform.anchoredPosition = new Vector2(wave * energyTravel, 0);
                energy.color = new Color(1, 1, 1, energyOpacity * (.65f + .35f * wave));
            }
        }
        static void MaskWidth(RectTransform mask, Rect r, float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            mask.sizeDelta = new Vector2(r.width * ratio, r.height);
            // 0 HP phải ẩn toàn bộ fill, kể cả khi RectMask2D có kích thước 0.
            mask.gameObject.SetActive(ratio > 0.00001f);
        }
    }
}
