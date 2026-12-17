using UnityEngine;
using UnityEngine.UI;

/// <summary>Hiển thị và cập nhật Slider máu của Dengshe.</summary>
public sealed class DengsheHealthBar : MonoBehaviour
{
    [SerializeField] private DengsheHealth bossHealth;
    [SerializeField] private Slider healthSlider;
    private bool started;

    private void Start()
    {
        started = true;
        Bind();
    }

    private void OnEnable()
    {
        // OnEnable có thể chạy trước Start, nên chỉ bind tại đây sau lần Start đầu.
        if (started) Bind();
    }

    private void Bind()
    {
        if (!bossHealth || !healthSlider)
        {
            Debug.LogError("DengsheHealthBar thiếu tham chiếu DengsheHealth hoặc Slider.", this);
            return;
        }

        healthSlider.minValue = 0f;
        healthSlider.maxValue = bossHealth.MaxHealth;
        healthSlider.wholeNumbers = true;
        UpdateHealthBar(bossHealth.CurrentHealth, bossHealth.MaxHealth);

        // Gỡ đăng ký cũ trước để tránh gọi UpdateHealthBar hai lần.
        bossHealth.OnHealthChanged -= UpdateHealthBar;
        bossHealth.OnHealthChanged += UpdateHealthBar;
    }

    private void UpdateHealthBar(int currentHealth, int maxHealth)
    {
        if (!healthSlider) return;
        healthSlider.maxValue = maxHealth;
        healthSlider.value = currentHealth;
    }

    private void OnDisable()
    {
        if (bossHealth) bossHealth.OnHealthChanged -= UpdateHealthBar;
    }
}
