using UnityEngine;

public class VietLabelAttribute : PropertyAttribute
{
    public string label;
    public string tooltip;
    public bool isRange;
    public float min, max;

    public VietLabelAttribute(string label, string tooltip = "")
    {
        this.label = label;
        this.tooltip = tooltip;
    }

    // Dùng cho biến cần thanh trượt (thay cho [Range])
    public VietLabelAttribute(string label, float min, float max, string tooltip = "")
    {
        this.label = label;
        this.tooltip = tooltip;
        this.isRange = true;
        this.min = min;
        this.max = max;
    }
}